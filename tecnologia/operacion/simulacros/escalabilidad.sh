#!/bin/bash
# EQ-02: hasta 200 usuarios simultáneos con una y con dos instancias de la API, en un proyecto aislado (unos 25 minutos).
#   bash tecnologia/operacion/simulacros/escalabilidad.sh
# Cada caso empieza con una base nueva. Se mide sin límite de CPU y con media CPU por instancia: así una sola
# instancia se satura con 200 usuarios y se ve si la segunda aumenta la capacidad.
carpeta="$(cd "$(dirname "$0")" && pwd)"
. "$carpeta/comun.sh"
. "$carpeta/comun-k6.sh"
dc() { docker compose -f docker-compose.yml -f operacion/simulacros/aislado.yml -f operacion/simulacros/escalabilidad.yml --env-file ../.env "$@"; }
uso=$(mktemp)

for cpus in 0 0.5; do for instancias in 1 2; do
    export CPUS_API=$cpus
    limpiar
    # La primera instancia crea las tablas; la segunda se agrega después.
    dc up -d --build --wait api proxy >/tmp/escalabilidad.log 2>&1 || { tail -5 /tmp/escalabilidad.log; exit 1; }
    preparar_admin
    dc up -d --wait --scale api=$instancias api >/tmp/escalabilidad.log 2>&1 || { tail -5 /tmp/escalabilidad.log; exit 1; }
    : > "$uso"
    while :; do docker stats --no-stream --format "$(date +%s) {{.Name}} {{.CPUPerc}} {{.MemUsage}}" | grep "$COMPOSE_PROJECT_NAME" >> "$uso" || true; done &
    muestreo=$!
    salida=$(ejecutar_k6 eq02-escalabilidad http://proxy)
    fin=$(date +%s)
    kill $muestreo; wait $muestreo 2>/dev/null || true
    echo "== $instancias instancia(s), CPU por instancia: $([ "$cpus" = 0 ] && echo 'sin límite' || echo "$cpus")"
    echo "$salida" | grep -E '(\{ fase:.*(avg=|out of))|http_reqs|checks_failed|rate<|p\(95\)<'
    echo "Uso medio con 200 usuarios (CPU, memoria):"
    awk -v fin="$fin" '$1 >= fin - 80 && $1 <= fin - 25 { c[$2] += $3; n[$2]++; m[$2] = $4 } END { for (i in c) printf "  %s %.0f%% %s\n", i, c[i] / n[i], m[i] }' "$uso" | grep -E 'api|postgres|proxy' | sort
done; done
rm -f "$uso"
