"""Alerta epidemiológica temprana (RF18, RF19, ADR-005, spec 007).

Compara los casos de los últimos 7 días de cada diagnóstico y distrito con las 8 semanas anteriores. Solo lee el
datamart y escribe en dw.alertas; después avisa a la API por su endpoint interno.
"""
import json
import logging
import math
import os
import sys
import urllib.request
from datetime import date, timedelta

import psycopg

SEMANAS_HISTORIA = 8
MINIMO_CASOS = 5
DESVIACIONES = 3
MINIMO_DIAS_HISTORIA = 28
ZONA = "America/Lima"


def umbral(historia: list[int]) -> tuple[float, float]:
    """Promedio y umbral de una serie semanal. La desviación nunca baja de la esperable en un conteo (plan, D5)."""
    promedio = sum(historia) / len(historia)
    desviacion = math.sqrt(sum((x - promedio) ** 2 for x in historia) / len(historia))
    return promedio, promedio + DESVIACIONES * max(desviacion, math.sqrt(promedio), 1.0)


def es_inusual(actual: int, historia: list[int]) -> bool:
    return actual >= MINIMO_CASOS and actual > umbral(historia)[1]


def detectar(olap: psycopg.Connection, hoy: date) -> list:
    """Registra las alertas nuevas y devuelve sus identificadores."""
    primera = olap.execute("SELECT min(fecha) FROM dw.hecho_diagnostico").fetchone()[0]
    if primera is None or (hoy - primera).days < MINIMO_DIAS_HISTORIA:
        return []

    series: dict[tuple[str, str], list[int]] = {}
    filas = olap.execute(
        """SELECT codigo_cie10, distrito, (%(hoy)s - fecha) / 7 AS semana, sum(casos)::int
           FROM dw.hecho_diagnostico WHERE fecha > %(hoy)s - %(dias)s::int AND fecha <= %(hoy)s GROUP BY 1, 2, 3""",
        {"hoy": hoy, "dias": 7 * (SEMANAS_HISTORIA + 1)})
    for codigo, distrito, semana, casos in filas:
        series.setdefault((codigo, distrito), [0] * (SEMANAS_HISTORIA + 1))[semana] = casos

    # Con menos de 8 semanas de datos solo cuentan las semanas completas que existen.
    semanas = min(SEMANAS_HISTORIA, ((hoy - primera).days + 1) // 7 - 1)
    semana_inicio = hoy - timedelta(days=hoy.weekday())
    nuevas = []
    for (codigo, distrito), (actual, *historia) in series.items():
        historia = historia[:semanas]
        if not es_inusual(actual, historia):
            continue
        promedio, limite = umbral(historia)
        fila = olap.execute(
            """INSERT INTO dw.alertas (codigo_cie10, distrito, semana_inicio, casos, promedio, umbral)
               VALUES (%s, %s, %s, %s, %s, %s) ON CONFLICT DO NOTHING RETURNING id""",
            (codigo, distrito, semana_inicio, actual, round(promedio, 2), round(limite, 2))).fetchone()
        if fila:
            nuevas.append(fila[0])
    return nuevas


def notificar(olap: psycopg.Connection, avisar) -> int:
    """Avisa las alertas pendientes. Si la API no responde, quedan para la siguiente ejecución."""
    enviadas = 0
    for (alerta_id,) in olap.execute("SELECT id FROM dw.alertas WHERE notificada_en IS NULL ORDER BY detectada_en").fetchall():
        avisar(str(alerta_id))
        olap.execute("UPDATE dw.alertas SET notificada_en = now() WHERE id = %s", (alerta_id,))
        enviadas += 1
    return enviadas


def avisar_api(alerta_id: str) -> None:
    peticion = urllib.request.Request(
        os.environ["ALERTA_URL_API"].rstrip("/") + "/interno/v1/alertas-epidemiologicas",
        data=json.dumps({"alertaId": alerta_id}).encode(),
        headers={"Content-Type": "application/json", "X-Token-Interno": os.environ["Interno__Token"]}, method="POST")
    with urllib.request.urlopen(peticion, timeout=10):
        pass


def main() -> int:
    logging.basicConfig(level=logging.INFO, format="%(asctime)s alerta %(levelname)s %(message)s", stream=sys.stdout)
    try:
        with psycopg.connect(os.environ["ALERTA_DATAMART"], autocommit=True, connect_timeout=10) as olap:
            hoy = olap.execute(f"SELECT (now() AT TIME ZONE '{ZONA}')::date").fetchone()[0]
            logging.info("Alertas nuevas: %s", len(detectar(olap, hoy)))
            logging.info("Alertas avisadas: %s", notificar(olap, avisar_api))
        return 0
    except Exception as e:
        logging.error("El análisis falló: %s", type(e).__name__ + ": " + str(e).splitlines()[0])
        return 1


if __name__ == "__main__":
    sys.exit(main())
