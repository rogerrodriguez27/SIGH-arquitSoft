#!/bin/bash
# Simulacro de EQ-07: pierde la base, la restaura desde las copias y mide el RPO y el RTO.
#   bash tecnologia/operacion/simulacros/restauracion.sh
. "$(dirname "$0")/comun.sh"
sql() { dc exec -T postgres sh -c "psql -U \"\$POSTGRES_USER\" -d \"\$POSTGRES_DB\" -Atc \"$1\""; }

dc up -d --build --wait api copias >/dev/null 2>&1
echo "Esperando la primera copia completa"
until dc exec -T copias pgbackrest info 2>/dev/null | grep -q "full backup"; do sleep 2; done
dc --profile demo build etl >/dev/null 2>&1
dc --profile demo run --rm --no-deps semilla-demo | tail -1

# Un registro por segundo: el último recuperado indica cuánta información se perdió.
sql "CREATE TABLE marca (momento timestamptz)" >/dev/null
sql "DO \\$\\$ BEGIN FOR i IN 1..${SEGUNDOS:-400} LOOP INSERT INTO marca VALUES (clock_timestamp()); COMMIT; PERFORM pg_sleep(1); END LOOP; END \\$\\$" >/dev/null
antes=$(sql "SELECT count(*) FROM hce.atenciones")

echo "Falla: se detiene PostgreSQL de golpe y se borran sus datos"
falla=$(date -u +%s)
dc kill postgres >/dev/null 2>&1; dc stop copias api >/dev/null 2>&1
dc run --rm --no-deps --user root --entrypoint sh copias -c 'find /var/lib/postgresql/data -mindepth 1 -delete' 2>/dev/null

echo "Restauración (procedimiento de docs/06)"
dc run --rm --no-deps --entrypoint pgbackrest copias --log-level-console=warn restore 2>/dev/null
dc up -d --wait api >/dev/null 2>&1
fin=$(date -u +%s)

despues=$(sql "SELECT count(*) FROM hce.atenciones")
ultima=$(sql "SELECT extract(epoch FROM max(momento))::bigint FROM marca")
rpo=$((falla - ultima)); rto=$((fin - falla))
echo "Atenciones antes: $antes; después: $despues"
echo "RPO: $rpo s (límite 900) | RTO: $rto s (límite 14400)"
[ "$antes" = "$despues" ] && [ $rpo -le 900 ] && [ $rto -le 14400 ] && echo "EQ-07 CUMPLE"
