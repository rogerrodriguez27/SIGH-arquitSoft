"""ETL con el esquema real de la API y los datos de demostración (spec 007, FR-002 a FR-004)."""
import random
from datetime import datetime, timedelta, timezone

import psycopg
import pytest

import alerta
import etl
import semilla_demo

AHORA = datetime(2026, 12, 2, 18, 0, tzinfo=timezone.utc)
HOY = AHORA.date()


@pytest.fixture(scope="module")
def con_datos(servidor):
    with psycopg.connect(servidor["admin"]) as c, c.cursor() as cur:
        cur.execute("""INSERT INTO administracion.catalogo_elementos (tipo, codigo, descripcion, presentacion, concentracion, activo, texto_busqueda)
                       SELECT t, t || '-' || n, 'Elemento ' || n, CASE WHEN t = 'Medicamento' THEN 'Tableta' END, CASE WHEN t = 'Medicamento' THEN '1 g' END, true, 'x'
                       FROM unnest(ARRAY['Medicamento', 'Examen']) t, generate_series(1, 4) n
                       UNION ALL SELECT 'Cie10', c, 'Diagnóstico ' || c, NULL, NULL, true, 'x' FROM unnest(ARRAY['A90', 'J00', 'J18.9', 'I10', 'E11.9', 'K29']) c""")
        semilla_demo.sembrar(cur, random.Random(1), AHORA)
    return servidor


def conectar_etl(servidor):
    return psycopg.connect(servidor["como"]("sigh_etl", "sigh_oltp"), autocommit=True)


def test_carga_repetible_que_coincide_con_la_base_transaccional(con_datos, datamart):
    destino = datamart("sigh_carga")
    with conectar_etl(con_datos) as origen:
        primera = etl.ejecutar(origen, destino, HOY)
        resumen = "SELECT (SELECT sum(casos) FROM dw.hecho_diagnostico), (SELECT sum(ingresos) FROM dw.hecho_ingreso), (SELECT sum(unidades) FROM dw.hecho_medicamento)"
        antes = destino.execute(resumen).fetchone()
        segunda = etl.ejecutar(origen, destino, HOY)
    assert destino.execute(resumen).fetchone() == antes
    assert primera > segunda > 0                # la segunda solo recarga la ventana reciente
    with psycopg.connect(con_datos["admin"]) as c:
        assert antes == c.execute("""SELECT (SELECT count(*) FROM hce.atencion_diagnosticos), (SELECT count(*) FROM admision.ingresos),
                                            (SELECT sum(cantidad) FROM farmacia.dispensacion_salidas)""").fetchone()


def test_una_primera_carga_vacia_no_cuenta_como_carga_completa(con_datos, datamart):
    destino = datamart("sigh_carga")
    destino.execute("INSERT INTO dw.control_etl (desde, inicio, filas) VALUES ('2000-01-01', now(), 0)")
    with conectar_etl(con_datos) as origen:
        etl.ejecutar(origen, destino, HOY)
    assert destino.execute("SELECT min(fecha) FROM dw.hecho_diagnostico").fetchone()[0] < HOY - timedelta(days=60)


def test_el_brote_de_demostracion_genera_una_alerta(con_datos, datamart):
    with conectar_etl(con_datos) as origen:
        etl.ejecutar(origen, datamart("sigh_carga"), HOY)
    c = datamart("sigh_alerta")
    alerta.detectar(c, HOY)
    assert c.execute("SELECT codigo_cie10, distrito FROM dw.alertas").fetchall() == [("A90", semilla_demo.BROTE_DISTRITO)]


def test_si_la_carga_falla_queda_la_anterior(con_datos, datamart):
    destino = datamart("sigh_carga")
    with conectar_etl(con_datos) as origen:
        etl.ejecutar(origen, destino, HOY)
        antes = destino.execute("SELECT count(*), sum(casos) FROM dw.hecho_diagnostico").fetchone()
        destino.execute("ALTER TABLE dw.hecho_examen ADD CONSTRAINT falla CHECK (solicitados < 0) NOT VALID")
        with pytest.raises(psycopg.errors.CheckViolation):
            etl.ejecutar(origen, destino, HOY + timedelta(days=1))
    assert destino.execute("SELECT count(*), sum(casos) FROM dw.hecho_diagnostico").fetchone() == antes


@pytest.mark.parametrize("sql", [
    "SELECT nombres FROM admision.pacientes", "SELECT numero_documento FROM admision.pacientes", "SELECT * FROM admision.pacientes",
    "SELECT evolucion FROM hce.atenciones", "SELECT valor FROM hce.resultados", "SELECT motivo FROM admision.triajes",
    "SELECT hash_contrasena FROM administracion.usuarios",
])
def test_el_etl_no_puede_leer_datos_personales_ni_clinicos(con_datos, sql):
    with conectar_etl(con_datos) as c, pytest.raises(psycopg.errors.InsufficientPrivilege):
        c.execute(sql)
