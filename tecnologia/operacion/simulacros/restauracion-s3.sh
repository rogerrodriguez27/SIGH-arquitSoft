#!/bin/bash
# Simulacro de EQ-07 en el servidor: restaura la última copia de S3 en un contenedor temporal y la compara con la base real.
#   sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/simulacros/restauracion-s3.sh
# No toca producción: el contenedor no usa sus volúmenes ni su red, no archiva WAL (no escribe en el bucket) y se borra al final.
set -euo pipefail
NOMBRE=sigh-restauracion
COPIAS=tecnologia-copias-1
variables=$(mktemp)
limpiar() { docker rm -fv "$NOMBRE" >/dev/null 2>&1 || true; rm -f "$variables"; }
trap limpiar EXIT

# Solo la configuración de pgBackRest y el nombre de la base. El acceso a S3 es el rol de la instancia, sin claves.
docker exec "$COPIAS" env | grep -E '^(PGBACKREST_|PGUSER=|PGDATABASE=)' >"$variables"
grep -q '^PGBACKREST_REPO1_TYPE=s3$' "$variables" || { echo "Las copias no están en S3: use restauracion.sh"; exit 1; }

# Tablas que deben recuperarse, con su cantidad de filas
CONSULTA="SELECT 'pacientes ' || count(*) FROM admision.pacientes UNION ALL SELECT 'atenciones ' || count(*) FROM hce.atenciones
UNION ALL SELECT 'recetas ' || count(*) FROM hce.recetas UNION ALL SELECT 'catalogo ' || count(*) FROM administracion.catalogo_elementos
UNION ALL SELECT 'usuarios ' || count(*) FROM administracion.usuarios"
real=$(docker exec "$COPIAS" psql -Atc "$CONSULTA")

inicio=$(date +%s)
docker run -d --rm --name "$NOMBRE" --user postgres --memory 1g --env-file "$variables" --entrypoint sleep sigh-postgres 3600 >/dev/null
docker exec "$NOMBRE" pgbackrest --archive-mode=off --log-level-console=warn restore
descarga=$(date +%s)
docker exec "$NOMBRE" pg_ctl -D /var/lib/postgresql/data -w -t 600 -l /tmp/postgres.log \
    -o "-c archive_mode=off -c listen_addresses='' -c max_connections=150" start >/dev/null
until [ "$(docker exec "$NOMBRE" psql -Atc 'SELECT pg_is_in_recovery()')" = f ]; do sleep 1; done
fin=$(date +%s)

restaurada=$(docker exec "$NOMBRE" psql -Atc "$CONSULTA")
echo "Base real:";       tr '\n' ';' <<<"$real"; echo
echo "Base restaurada:"; tr '\n' ';' <<<"$restaurada"; echo
echo "Último cambio recuperado: $(docker exec "$NOMBRE" psql -Atc 'SELECT pg_last_xact_replay_timestamp()')"
echo "Archivado en la restaurada: $(docker exec "$NOMBRE" psql -Atc 'SHOW archive_mode')"
echo "Descarga: $((descarga - inicio)) s | RTO: $((fin - inicio)) s (límite 14400)"
[ "$real" = "$restaurada" ] && echo "RESTAURACIÓN DESDE S3 CORRECTA" || { echo "HAY DIFERENCIAS"; exit 1; }
