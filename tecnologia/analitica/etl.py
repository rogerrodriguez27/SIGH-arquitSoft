"""ETL: lee sigh_oltp, agrega y carga el datamart sigh_olap (RF17, ADR-004, spec 007).

La primera carga es completa y se repite hasta que traiga datos; las siguientes reemplazan los últimos DIAS_RECARGA días en una transacción,
así que repetirla no duplica datos y una falla deja la última carga completa.
"""
import logging
import os
import sys
from datetime import date, datetime, timedelta, timezone

import psycopg

ZONA = "America/Lima"
DIAS_RECARGA = 35
INICIO_HISTORIA = date(2000, 1, 1)

# Cada hecho: consulta en sigh_oltp y columnas de destino. Todas reciben la fecha desde la que se recarga.
DIA = "(({} AT TIME ZONE '" + ZONA + "')::date)"

EXTRACCIONES = {
    "hecho_diagnostico": (
        ("fecha", "codigo_cie10", "distrito", "sexo", "grupo_edad", "casos"),
        f"""
        SELECT fecha, codigo_cie10, distrito, sexo,
               CASE WHEN edad IS NULL THEN 'Sin dato' WHEN edad < 5 THEN '0-4' WHEN edad < 12 THEN '5-11'
                    WHEN edad < 18 THEN '12-17' WHEN edad < 30 THEN '18-29' WHEN edad < 60 THEN '30-59' ELSE '60+' END,
               count(*)
        FROM (
            SELECT {DIA.format('a.registrada_en')} AS fecha, d.codigo_cie10, p.distrito, p.sexo,
                   date_part('year', age({DIA.format('a.registrada_en')}, p.fecha_nacimiento)) AS edad
            FROM hce.atencion_diagnosticos d
            JOIN hce.atenciones a ON a.id = d.atencion_id
            JOIN hce.historias_clinicas h ON h.id = a.historia_clinica_id
            JOIN admision.pacientes p ON p.id = h.paciente_id
            WHERE {DIA.format('a.registrada_en')} >= %(desde)s
        ) casos
        GROUP BY 1, 2, 3, 4, 5
        """,
    ),
    "hecho_ingreso": (
        ("fecha", "tipo", "prioridad", "ingresos", "atendidos", "retirados", "minutos_espera"),
        f"""
        SELECT {DIA.format('registrado_en')}, tipo, coalesce(prioridad, 0), count(*),
               count(*) FILTER (WHERE estado = 'Atendido'), count(*) FILTER (WHERE estado = 'Retirado'),
               coalesce(sum(extract(epoch FROM cerrado_en - registrado_en) / 60) FILTER (WHERE estado = 'Atendido'), 0)::int
        FROM admision.ingresos WHERE {DIA.format('registrado_en')} >= %(desde)s
        GROUP BY 1, 2, 3
        """,
    ),
    "hecho_medicamento": (
        ("fecha", "codigo", "descripcion", "unidades"),
        f"""
        SELECT {DIA.format('d.registrada_en')}, m.codigo, m.descripcion, sum(s.cantidad)
        FROM farmacia.dispensacion_salidas s
        JOIN farmacia.dispensaciones d ON d.id = s.dispensacion_id
        JOIN farmacia.medicamentos m ON m.codigo = s.codigo_medicamento
        WHERE {DIA.format('d.registrada_en')} >= %(desde)s
        GROUP BY 1, 2, 3
        """,
    ),
    "hecho_examen": (
        ("fecha", "codigo", "descripcion", "solicitados"),
        f"""
        SELECT {DIA.format('o.emitida_en')}, e.codigo_examen, max(e.descripcion), count(*)
        FROM hce.orden_examenes e JOIN hce.ordenes o ON o.id = e.orden_id
        WHERE {DIA.format('o.emitida_en')} >= %(desde)s
        GROUP BY 1, 2
        """,
    ),
}

DIAGNOSTICOS = f"""
    SELECT DISTINCT ON (d.codigo_cie10) d.codigo_cie10, d.descripcion, left(d.codigo_cie10, 3)
    FROM hce.atencion_diagnosticos d JOIN hce.atenciones a ON a.id = d.atencion_id
    WHERE {DIA.format('a.registrada_en')} >= %(desde)s
    ORDER BY d.codigo_cie10, a.registrada_en DESC
"""


def ejecutar(oltp: psycopg.Connection, olap: psycopg.Connection, hoy: date) -> int:
    """Extrae y carga. Devuelve las filas de hechos cargadas."""
    inicio = datetime.now(timezone.utc)
    with olap.transaction():
        # Solo una carga a la vez, aunque el cron lance otra antes de que termine.
        olap.execute("SELECT pg_advisory_xact_lock(720070)")
        primera = olap.execute("SELECT NOT EXISTS (SELECT 1 FROM dw.control_etl WHERE filas > 0)").fetchone()[0]
        desde = INICIO_HISTORIA if primera else hoy - timedelta(days=DIAS_RECARGA)

        # Toda la extracción ve el mismo estado de la base transaccional.
        with oltp.transaction():
            oltp.execute("SET TRANSACTION ISOLATION LEVEL REPEATABLE READ, READ ONLY")
            diagnosticos = oltp.execute(DIAGNOSTICOS, {"desde": desde}).fetchall()
            hechos = {t: oltp.execute(sql, {"desde": desde}).fetchall() for t, (_, sql) in EXTRACCIONES.items()}

        with olap.cursor() as c:
            fechas = sorted({f[0] for filas in hechos.values() for f in filas})
            c.executemany(
                """INSERT INTO dw.dim_tiempo VALUES (%(f)s, extract(year FROM %(f)s::date), extract(quarter FROM %(f)s::date),
                   extract(month FROM %(f)s::date), date_trunc('week', %(f)s::date)) ON CONFLICT DO NOTHING""",
                [{"f": f} for f in fechas])
            c.executemany(
                """INSERT INTO dw.dim_diagnostico VALUES (%s, %s, %s)
                   ON CONFLICT (codigo_cie10) DO UPDATE SET descripcion = EXCLUDED.descripcion""", diagnosticos)
            c.executemany("INSERT INTO dw.dim_zona VALUES (%s) ON CONFLICT DO NOTHING",
                          [(z,) for z in sorted({f[2] for f in hechos["hecho_diagnostico"]})])
            for tabla, (columnas, _) in EXTRACCIONES.items():
                c.execute(f"DELETE FROM dw.{tabla} WHERE fecha >= %s", (desde,))
                with c.copy(f"COPY dw.{tabla} ({', '.join(columnas)}) FROM STDIN") as copia:
                    for fila in hechos[tabla]:
                        copia.write_row(fila)
            filas = sum(len(f) for f in hechos.values())
            c.execute("INSERT INTO dw.control_etl (desde, inicio, filas) VALUES (%s, %s, %s)", (desde, inicio, filas))
    return filas


def main() -> int:
    logging.basicConfig(level=logging.INFO, format="%(asctime)s etl %(levelname)s %(message)s", stream=sys.stdout)
    try:
        with psycopg.connect(os.environ["ETL_ORIGEN"], autocommit=True, connect_timeout=10) as oltp, \
             psycopg.connect(os.environ["ETL_DESTINO"], autocommit=True, connect_timeout=10) as olap:
            hoy = olap.execute(f"SELECT (now() AT TIME ZONE '{ZONA}')::date").fetchone()[0]
            logging.info("Carga completada: %s filas de hechos", ejecutar(oltp, olap, hoy))
        return 0
    except Exception as e:  # el cron vuelve a intentarlo; el datamart conserva la última carga
        logging.error("La carga falló: %s", type(e).__name__ + ": " + str(e).splitlines()[0])
        return 1


if __name__ == "__main__":
    sys.exit(main())
