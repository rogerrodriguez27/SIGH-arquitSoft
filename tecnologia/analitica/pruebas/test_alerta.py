"""Regla de alerta y su registro en el datamart (spec 007, SC-002)."""
from datetime import date, timedelta

import psycopg
import pytest

import alerta

HOY = date(2026, 12, 2)


@pytest.mark.parametrize("actual, historia, esperado", [
    (4, [0] * 8, False),            # pocos casos: nunca alerta
    (5, [0] * 8, True),             # diagnóstico nuevo en la zona
    (10, [8, 9, 10, 7, 9, 8, 10, 9], False),    # variación normal
    (20, [8, 9, 10, 7, 9, 8, 10, 9], True),     # aumento inusual
    (20, [0, 30, 0, 30, 0, 30, 0, 30], False),  # historia muy variable
])
def test_regla(actual, historia, esperado):
    assert alerta.es_inusual(actual, historia) is esperado


def cargar(c, casos):
    """casos: lista de (días atrás, código, distrito, cantidad)."""
    for dias, codigo, distrito, cantidad in casos:
        f = HOY - timedelta(days=dias)
        c.execute("INSERT INTO dw.dim_tiempo VALUES (%s, 2026, 4, 12, %s) ON CONFLICT DO NOTHING", (f, f))
        c.execute("INSERT INTO dw.dim_diagnostico VALUES (%s, %s, left(%s, 3)) ON CONFLICT DO NOTHING", (codigo, codigo, codigo))
        c.execute("INSERT INTO dw.dim_zona VALUES (%s) ON CONFLICT DO NOTHING", (distrito,))
        c.execute("INSERT INTO dw.hecho_diagnostico VALUES (%s, %s, %s, 'Femenino', '18-29', %s)", (f, codigo, distrito, cantidad))


NORMAL = [(7 * s + 1, "J00", "AYACUCHO", 8) for s in range(9)]


def test_un_brote_genera_una_sola_alerta_y_la_actividad_normal_ninguna(datamart):
    cargar(datamart("sigh_carga"), NORMAL + [(2, "A90", "JESUS NAZARENO", 9), (30, "A90", "AYACUCHO", 1)])
    c = datamart("sigh_alerta")

    assert len(alerta.detectar(c, HOY)) == 1
    assert alerta.detectar(c, HOY) == []        # la misma semana no se duplica
    assert c.execute("SELECT codigo_cie10, distrito, casos, semana_inicio FROM dw.alertas").fetchall() == \
        [("A90", "JESUS NAZARENO", 9, date(2026, 11, 30))]


def test_sin_historia_suficiente_no_evalua(datamart):
    cargar(datamart("sigh_carga"), [(2, "A90", "AYACUCHO", 50)])
    assert alerta.detectar(datamart("sigh_alerta"), HOY) == []


def test_si_la_api_no_responde_se_avisa_en_la_siguiente_ejecucion(datamart):
    cargar(datamart("sigh_carga"), NORMAL + [(2, "A90", "AYACUCHO", 9)])
    c = datamart("sigh_alerta")
    (nueva,) = alerta.detectar(c, HOY)

    def caida(_):
        raise OSError("sin respuesta")
    with pytest.raises(OSError):
        alerta.notificar(c, caida)

    avisadas = []
    assert alerta.notificar(c, avisadas.append) == 1
    assert avisadas == [str(nueva)]
    assert alerta.notificar(c, avisadas.append) == 0


@pytest.mark.parametrize("rol, sql", [
    ("sigh_alerta", "DELETE FROM dw.hecho_diagnostico"),
    ("sigh_alerta", "UPDATE dw.alertas SET casos = 0"),
    ("sigh_lectura", "INSERT INTO dw.dim_zona VALUES ('X')"),
])
def test_cada_usuario_solo_hace_lo_suyo(datamart, rol, sql):
    with pytest.raises(psycopg.errors.InsufficientPrivilege):
        datamart(rol).execute(sql)
