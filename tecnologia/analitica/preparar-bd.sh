#!/bin/sh
# Crea o actualiza los usuarios de base de datos y el esquema del datamart (spec 007, D4). Se puede repetir.
# Los usuarios se conectan solo a lo que necesitan; las contraseñas llegan por variables de entorno.
set -eu

rol() {  # uso: rol <nombre>; lee la contraseña de la variable CLAVE
    cat <<SQL
SELECT 'CREATE ROLE $1 LOGIN' WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = '$1') \gexec
\getenv clave CLAVE_$1
ALTER ROLE $1 PASSWORD :'clave';
SQL
}

echo "Preparando sigh_oltp"
export PGHOST=postgres PGUSER="$POSTGRES_USER" PGPASSWORD="$POSTGRES_PASSWORD" PGDATABASE="$POSTGRES_DB"
{
    rol sigh_etl
    echo "REVOKE CONNECT ON DATABASE \"$POSTGRES_DB\" FROM PUBLIC;"
    echo "GRANT CONNECT ON DATABASE \"$POSTGRES_DB\" TO sigh_etl;"
    cat /sql/permisos-oltp.sql
} | psql -q -v ON_ERROR_STOP=1

echo "Preparando sigh_olap"
export PGHOST=olap PGUSER=sigh_admin PGPASSWORD="$OLAP_ADMIN_PASSWORD" PGDATABASE=sigh_olap
{
    rol sigh_carga
    rol sigh_alerta
    rol sigh_lectura
    rol sigh_metabase
    echo "ALTER ROLE sigh_lectura SET default_transaction_read_only = on;"
    echo "GRANT CREATE ON DATABASE sigh_olap TO sigh_carga;"
    echo "SELECT 'CREATE DATABASE metabase OWNER sigh_metabase' WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'metabase') \gexec"
} | psql -q -v ON_ERROR_STOP=1

PGUSER=sigh_carga PGPASSWORD="$CLAVE_sigh_carga" psql -q -v ON_ERROR_STOP=1 -f /sql/datamart.sql
echo "Bases listas"
