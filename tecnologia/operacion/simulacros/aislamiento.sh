#!/bin/bash
# EQ-06: compara el p95 de las operaciones clínicas sin y con el ETL en marcha, en un proyecto aislado (unos 15 minutos).
#   bash tecnologia/operacion/simulacros/aislamiento.sh
# PAUSA_ETL: segundos entre cargas (0, sin parar). RONDAS: cuántas veces se repite la secuencia (1).
# El ETL programado corre cada 15 minutos.
# Tras un calentamiento alterna sin, con, con, sin: el crecimiento de los datos afecta por igual a los dos casos.
carpeta="$(cd "$(dirname "$0")" && pwd)"
. "$carpeta/comun.sh"
. "$carpeta/comun-k6.sh"
dc up -d --build --wait api etl >/tmp/aislamiento.log 2>&1 || { tail -5 /tmp/aislamiento.log; exit 1; }
preparar_admin
dc --profile demo run --rm semilla-demo | tail -1
dc stop etl >/dev/null 2>&1                    # el ETL programado no interfiere en las pasadas "sin"

casos=calentamiento
for _ in $(seq "${RONDAS:-1}"); do casos="$casos sin con con sin"; done
for caso in $casos; do
    if [ "$caso" = con ]; then
        dc run -d --no-deps -e PAUSA="${PAUSA_ETL:-0}" --name sigh-etl-continuo --entrypoint sh etl -c 'n=0; while python etl.py >/dev/null; do n=$((n+1)); echo $n > /tmp/cargas; sleep $PAUSA; done' >/dev/null 2>&1
    fi
    salida=$(ejecutar_k6 eq01-clinico http://api:8080)
    cargas=0
    if [ "$caso" = con ]; then
        cargas=$(docker exec sigh-etl-continuo cat /tmp/cargas)
        docker rm -f sigh-etl-continuo >/dev/null
    fi
    [ "$caso" = calentamiento ] && continue
    echo "== $caso ETL (cargas completadas: $cargas)"
    echo "$salida" | grep -E '(\{ (fase|operacion):.*(avg=|out of))|http_reqs|checks_failed'
done
