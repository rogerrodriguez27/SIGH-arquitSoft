"""Datos FICTICIOS para la demostración (RC14, principio IX). Se ejecuta solo a pedido:

    docker compose --env-file ../.env --profile demo run --rm semilla-demo

Crea pacientes, atenciones, recetas y exámenes de los últimos 70 días y un brote simulado en un distrito. Se niega
a continuar si ya hay pacientes, para no mezclarse con otros datos: los registros clínicos no pueden eliminarse.
"""
import os
import random
import sys
from datetime import datetime, timedelta, timezone
from uuid import UUID

import psycopg

DIAS = 70
PACIENTES = 150
DISTRITOS = ["AYACUCHO", "CARMEN ALTO", "SAN JUAN BAUTISTA", "JESUS NAZARENO", "ANDRES AVELINO CACERES DORREGARAY"]
NOMBRES = ["ANA", "LUIS", "ROSA", "JUAN", "MARIA", "PEDRO", "ELENA", "CARLOS", "LUCIA", "MIGUEL", "SOFIA", "JORGE"]
APELLIDOS = ["FICTICIA", "DEMOSTRACION", "EJEMPLO", "PRUEBA", "SIMULADO", "MUESTRA", "ENSAYO", "MODELO"]
BROTE_DISTRITO = "JESUS NAZARENO"
BROTE_PREFERIDO = "A90"          # dengue


def sembrar(c: psycopg.Cursor, azar: random.Random, ahora: datetime) -> dict[str, int]:
    nuevo = lambda: UUID(int=azar.getrandbits(128), version=4)  # noqa: E731
    catalogo = lambda tipo: c.execute(  # noqa: E731
        """SELECT codigo, descripcion, presentacion, concentracion, unidad, valores_referencia
           FROM administracion.catalogo_elementos WHERE tipo = %s AND activo ORDER BY codigo""", (tipo,)).fetchall()
    cie10, medicamentos, examenes = catalogo("Cie10"), catalogo("Medicamento"), catalogo("Examen")
    if not (cie10 and medicamentos and examenes):
        sys.exit("Los catálogos están vacíos: arranque primero la API.")
    brote = next((x for x in cie10 if x[0].startswith(BROTE_PREFERIDO)), cie10[0])
    habituales = [x for x in azar.sample(cie10, min(15, len(cie10))) if x != brote]
    medico, enfermero, farmaceutico, laboratorista = (nuevo() for _ in range(4))
    desde = ahora - timedelta(days=DIAS)

    pacientes = []
    for i in range(PACIENTES):
        pid, hid = nuevo(), nuevo()
        numero = f"HC-{c.execute('SELECT nextval($$hce.numero_historia$$)').fetchone()[0]:08d}"
        nombre, paterno, materno = azar.choice(NOMBRES), azar.choice(APELLIDOS), azar.choice(APELLIDOS)
        distrito, documento = DISTRITOS[i % len(DISTRITOS)], f"{i + 1:08d}"
        c.execute("INSERT INTO hce.historias_clinicas (id, paciente_id, numero, abierta_en) VALUES (%s, %s, %s, %s)",
                  (hid, pid, numero, desde))
        c.execute(
            """INSERT INTO admision.pacientes (id, tipo_documento, numero_documento, nombres, apellido_paterno, apellido_materno,
                 sexo, fecha_nacimiento, distrito, telefono, identidad_verificada, numero_historia, historia_id, registrado_en, texto_busqueda)
               VALUES (%s, 'Dni', %s, %s, %s, %s, %s, %s, %s, NULL, false, %s, %s, %s, %s)""",
            (pid, documento, nombre, paterno, materno, azar.choice(["Femenino", "Masculino"]),
             (ahora - timedelta(days=azar.randint(300, 30000))).date(), distrito, numero, hid, desde,
             f"{paterno} {materno} {nombre} {documento} {numero}".lower()))
        pacientes.append((pid, hid, distrito))

    lotes = {}
    for m in medicamentos:
        descripcion = " ".join(x for x in (m[1], m[3], m[2]) if x)
        c.execute("INSERT INTO farmacia.medicamentos (codigo, descripcion, stock_minimo) VALUES (%s, %s, 20) ON CONFLICT DO NOTHING",
                  (m[0], descripcion))
        lote = nuevo()
        c.execute(
            """INSERT INTO farmacia.lotes (id, codigo_medicamento, numero, vencimiento, recibido, disponible, recibido_en, recibido_por)
               VALUES (%s, %s, %s, %s, 2000, 2000, %s, %s)""",
            (lote, m[0], f"DEMO-{m[0]}"[:40], (ahora + timedelta(days=azar.randint(120, 700))).date(), desde, farmaceutico))
        lotes[m[0]] = (lote, descripcion)

    total = 0

    def atencion(momento: datetime, paciente, diagnostico) -> None:
        nonlocal total
        total += 1
        pid, hid, _ = paciente
        ingreso, aid, prioridad = nuevo(), nuevo(), azar.choices([1, 2, 3, 4], [3, 12, 45, 40])[0]
        llegada = momento - timedelta(minutes=azar.randint(5, 15) * prioridad)
        c.execute(
            """INSERT INTO admision.ingresos (id, paciente_id, historia_id, tipo, estado, prioridad, registrado_en, registrado_por, cerrado_en, cerrado_por)
               VALUES (%s, %s, %s, %s, 'Atendido', %s, %s, %s, %s, %s)""",
            (ingreso, pid, hid, "Emergencia" if prioridad < 3 else "ConsultaExterna", prioridad, llegada, enfermero, momento, medico))
        c.execute(
            """INSERT INTO admision.triajes (ingreso_id, enfermero_id, enfermero_nombre, motivo, prioridad, registrado_en, temperatura, frecuencia_cardiaca)
               VALUES (%s, %s, 'enf.demo', 'Motivo ficticio de demostración', %s, %s, %s, %s)""",
            (ingreso, enfermero, prioridad, llegada + timedelta(minutes=3), round(azar.uniform(36, 39.5), 1), azar.randint(60, 120)))
        c.execute(
            """INSERT INTO hce.atenciones (id, historia_clinica_id, medico_id, medico_nombre, evolucion, tratamiento, estado, registrada_en, fecha_firma)
               VALUES (%s, %s, %s, 'med.demo', 'Evolución ficticia de demostración', 'Tratamiento ficticio', 'Firmada', %s, %s)""",
            (aid, hid, medico, momento, momento))
        c.execute("INSERT INTO hce.atencion_diagnosticos (atencion_id, codigo_cie10, descripcion) VALUES (%s, %s, %s)",
                  (aid, diagnostico[0], diagnostico[1]))
        if azar.random() < 0.6:
            receta, dispensacion, m, cantidad = nuevo(), nuevo(), azar.choice(medicamentos), azar.randint(3, 15)
            lote, descripcion = lotes[m[0]]
            entrega = momento + timedelta(minutes=20)
            c.execute(
                """INSERT INTO hce.recetas (id, historia_clinica_id, atencion_id, medico_id, medico_nombre, estado, emitida_en, dispensada_en, dispensada_por)
                   VALUES (%s, %s, %s, %s, 'med.demo', 'Dispensada', %s, %s, %s)""", (receta, hid, aid, medico, momento, entrega, farmaceutico))
            c.execute(
                """INSERT INTO hce.receta_items (receta_id, codigo_medicamento, descripcion, dosis, frecuencia, duracion_dias, cantidad)
                   VALUES (%s, %s, %s, '1 unidad', 'Cada 8 horas', 3, %s)""", (receta, m[0], descripcion, cantidad))
            c.execute("INSERT INTO farmacia.dispensaciones (id, receta_id, farmaceutico_id, registrada_en) VALUES (%s, %s, %s, %s)",
                      (dispensacion, receta, farmaceutico, entrega))
            c.execute("INSERT INTO farmacia.dispensacion_salidas (dispensacion_id, lote_id, codigo_medicamento, cantidad) VALUES (%s, %s, %s, %s)",
                      (dispensacion, lote, m[0], cantidad))
            c.execute("UPDATE farmacia.lotes SET disponible = disponible - %s WHERE id = %s", (cantidad, lote))
        if azar.random() < 0.3:
            orden, e = nuevo(), azar.choice(examenes)
            c.execute(
                """INSERT INTO hce.ordenes (id, historia_clinica_id, atencion_id, medico_id, medico_nombre, estado, emitida_en, atendida_en, atendida_por)
                   VALUES (%s, %s, %s, %s, 'med.demo', 'Atendida', %s, %s, %s)""",
                (orden, hid, aid, medico, momento, momento + timedelta(hours=2), laboratorista))
            c.execute("INSERT INTO hce.orden_examenes (orden_id, codigo_examen, descripcion, unidad, valores_referencia) VALUES (%s, %s, %s, %s, %s)",
                      (orden, e[0], e[1], e[4], e[5]))
            c.execute("INSERT INTO hce.resultados (orden_id, codigo_examen, valor) VALUES (%s, %s, 'Valor ficticio')", (orden, e[0]))

    for dia in range(DIAS, 0, -1):
        for _ in range(azar.randint(5, 9)):
            atencion(ahora - timedelta(days=dia, minutes=-azar.randint(0, 480)), azar.choice(pacientes), azar.choice(habituales))
    afectados = [p for p in pacientes if p[2] == BROTE_DISTRITO]
    for i in range(18):
        atencion(ahora - timedelta(days=i % 6, hours=1, minutes=i), azar.choice(afectados), brote)
    return {"pacientes": PACIENTES, "atenciones": total, "casos del brote": 18}


def main() -> None:
    with psycopg.connect(os.environ["SEMILLA_DESTINO"], connect_timeout=10) as conexion, conexion.cursor() as c:
        if c.execute("SELECT EXISTS (SELECT 1 FROM admision.pacientes)").fetchone()[0]:
            sys.exit("Ya hay pacientes registrados: no se crearon datos de demostración.")
        resumen = sembrar(c, random.Random(2026), datetime.now(timezone.utc))
    print("Datos ficticios creados:", resumen)


if __name__ == "__main__":
    main()
