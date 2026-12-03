"""Configura Metabase por su API (RF20, ADR-011): administrador, conexión de solo lectura y tablero.

Se puede repetir: si el tablero ya existe, no cambia nada. Las preguntas usan el constructor de consultas, que es lo
que permite navegar por detalle (drill-down) y agrupar (roll-up).
"""
import json
import os
import sys
import time
import urllib.error
import urllib.request

URL = os.environ.get("METABASE_URL_INTERNA", "http://metabase:3000")
TABLERO = "Indicadores del hospital"
HECHOS = ["hecho_diagnostico", "hecho_ingreso", "hecho_medicamento", "hecho_examen"]
_sesion: dict[str, str] = {}


def api(metodo: str, ruta: str, cuerpo=None):
    peticion = urllib.request.Request(f"{URL}/api/{ruta}", method=metodo,
                                      data=None if cuerpo is None else json.dumps(cuerpo).encode(),
                                      headers={"Content-Type": "application/json", **_sesion})
    with urllib.request.urlopen(peticion, timeout=60) as r:
        texto = r.read()
        return json.loads(texto) if texto else None


def esperar(condicion, que: str, segundos: int = 300):
    limite = time.monotonic() + segundos
    while time.monotonic() < limite:
        try:
            if resultado := condicion():
                return resultado
        except (urllib.error.URLError, OSError):
            pass
        time.sleep(3)
    sys.exit(f"Metabase: se agotó la espera de {que}.")


def entrar() -> None:
    propiedades = esperar(lambda: api("GET", "session/properties"), "el arranque")
    correo, clave = os.environ["METABASE_ADMIN_EMAIL"], os.environ["METABASE_ADMIN_PASSWORD"]
    if propiedades.get("has-user-setup"):
        sesion = api("POST", "session", {"username": correo, "password": clave})
    else:
        sesion = api("POST", "setup", {
            "token": propiedades["setup-token"],
            "user": {"first_name": "Administrador", "last_name": "SIGH", "email": correo, "password": clave, "site_name": "SIGH"},
            "prefs": {"site_name": "SIGH", "site_locale": "es", "allow_tracking": False}})
    _sesion["X-Metabase-Session"] = sesion["id"]


def conectar() -> int:
    for base in api("GET", "database")["data"]:
        if base["name"] == "SIGH datamart":
            return base["id"]
    return api("POST", "database", {
        "engine": "postgres", "name": "SIGH datamart",
        "details": {"host": "olap", "port": 5432, "dbname": "sigh_olap", "user": "sigh_lectura", "password": os.environ["CLAVE_sigh_lectura"],
                    "ssl": False, "schema-filters-type": "inclusion", "schema-filters-patterns": "dw"}})["id"]


def campos(base: int) -> dict[str, dict[str, int]]:
    api("POST", f"database/{base}/sync_schema")

    def leer():
        tablas = {t["name"]: (t["id"], {c["name"]: c["id"] for c in t["fields"]}) for t in api("GET", f"database/{base}/metadata")["tables"]}
        return tablas if all(h in tablas and tablas[h][1] for h in HECHOS) else None
    return esperar(leer, "la sincronización del datamart")


def main() -> None:
    entrar()
    if any(t["name"] == TABLERO for t in api("GET", "dashboard")):
        print("Metabase ya estaba configurado.")
        return
    base = conectar()
    tablas = campos(base)

    def pregunta(nombre, vista, tabla, medidas, grupos, limite=None):
        tabla_id, c = tablas[tabla]
        desglose = [["field", c[g.split(":")[0]], {"temporal-unit": g.split(":")[1]} if ":" in g else None] for g in grupos]
        consulta = {"source-table": tabla_id, "aggregation": [["sum", ["field", c[m], None]] for m in medidas], "breakout": desglose}
        if limite:
            consulta |= {"order-by": [["desc", ["aggregation", 0]]], "limit": limite}
        return api("POST", "card", {"name": nombre, "display": vista, "visualization_settings": {},
                                    "dataset_query": {"type": "query", "database": base, "query": consulta}})["id"]

    preguntas = [
        pregunta("Casos por semana", "line", "hecho_diagnostico", ["casos"], ["fecha:week"]),
        pregunta("Diagnósticos más frecuentes", "row", "hecho_diagnostico", ["casos"], ["codigo_cie10"], 10),
        pregunta("Casos por distrito", "bar", "hecho_diagnostico", ["casos"], ["distrito"]),
        pregunta("Casos por grupo de edad y sexo", "bar", "hecho_diagnostico", ["casos"], ["grupo_edad", "sexo"]),
        pregunta("Ingresos por semana y tipo", "bar", "hecho_ingreso", ["ingresos"], ["fecha:week", "tipo"]),
        pregunta("Ingresos, atendidos y minutos de espera por prioridad", "table", "hecho_ingreso", ["ingresos", "atendidos", "minutos_espera"], ["prioridad"]),
        pregunta("Medicamentos más dispensados", "row", "hecho_medicamento", ["unidades"], ["descripcion"], 10),
        pregunta("Exámenes más solicitados", "row", "hecho_examen", ["solicitados"], ["descripcion"], 10),
    ]
    tablero = api("POST", "dashboard", {"name": TABLERO, "description": "Atención, diagnósticos y uso de recursos (RF20)"})["id"]
    api("PUT", f"dashboard/{tablero}", {"dashcards": [
        {"id": -(i + 1), "card_id": p, "row": (i // 2) * 7, "col": (i % 2) * 12, "size_x": 12, "size_y": 7} for i, p in enumerate(preguntas)]})
    print(f"Tablero creado: /dashboard/{tablero}")


if __name__ == "__main__":
    main()
