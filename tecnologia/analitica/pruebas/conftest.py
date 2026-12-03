"""PostgreSQL real con el esquema de las migraciones de la API, los permisos y el datamart (constitución, X)."""
import os
import subprocess
import sys
from pathlib import Path

import psycopg
import pytest
from testcontainers.community.postgres import PostgresContainer

RAIZ = Path(__file__).resolve().parent.parent
BACKEND = RAIZ.parent / "backend"
sys.path.insert(0, str(RAIZ))

MODULOS = [("Administracion", "AdministracionDbContext"), ("Hce", "HceDbContext"), ("Admision", "AdmisionDbContext"), ("Farmacia", "FarmaciaDbContext")]


def _script_migraciones(modulo: str, contexto: str, carpeta: Path) -> str:
    proyecto = f"src/Modulos/{modulo}/Sigh.{modulo}.Infraestructura"
    salida = carpeta / f"{modulo}.sql"
    subprocess.run(["dotnet", "ef", "migrations", "script", "--project", proyecto, "--startup-project", proyecto,
                    "--context", contexto, "--output", str(salida)], cwd=BACKEND, check=True, capture_output=True)
    return salida.read_text(encoding="utf-8-sig")


@pytest.fixture(scope="session")
def servidor(tmp_path_factory):
    carpeta = tmp_path_factory.mktemp("sql")
    scripts = [_script_migraciones(m, c, carpeta) for m, c in MODULOS]
    with PostgresContainer("postgres:17", dbname="sigh_oltp", driver=None) as pg:
        url = pg.get_connection_url()
        with psycopg.connect(url, autocommit=True) as c:
            for script in scripts:
                c.execute(script)
            for rol in ("sigh_etl", "sigh_carga", "sigh_alerta", "sigh_lectura"):
                c.execute(f"CREATE ROLE {rol} LOGIN PASSWORD 'ficticia'")
            c.execute((RAIZ / "sql/permisos-oltp.sql").read_text(encoding="utf-8"))
            c.execute("CREATE DATABASE plantilla_olap OWNER sigh_carga")
        base = url.rsplit("/", 1)[0]
        como = lambda rol, bd: base.replace(base.split("//")[1].split("@")[0], f"{rol}:ficticia") + f"/{bd}"  # noqa: E731
        with psycopg.connect(como("sigh_carga", "plantilla_olap"), autocommit=True) as c:
            c.execute((RAIZ / "sql/datamart.sql").read_text(encoding="utf-8"))
            c.execute((RAIZ / "sql/datamart.sql").read_text(encoding="utf-8"))      # se puede repetir
        yield {"admin": url, "como": como}


@pytest.fixture
def datamart(servidor):
    """Datamart vacío para cada prueba. Devuelve una función que abre conexiones con cada rol."""
    with psycopg.connect(servidor["admin"], autocommit=True) as c:
        c.execute("DROP DATABASE IF EXISTS olap_prueba WITH (FORCE)")
        c.execute("CREATE DATABASE olap_prueba TEMPLATE plantilla_olap OWNER sigh_carga")
    abiertas = []

    def abrir(rol):
        abiertas.append(psycopg.connect(servidor["como"](rol, "olap_prueba"), autocommit=True))
        return abiertas[-1]

    yield abrir
    for c in abiertas:
        c.close()
