#!/bin/bash
# Simulacro de EQ-08: detiene la base de datos y mide cuánto tarda en verse en el monitoreo y en los logs.
#   bash tecnologia/operacion/simulacros/deteccion.sh
. "$(dirname "$0")/comun.sh"
consulta() { dc exec -T prometheus wget -qO- "http://127.0.0.1:9090/api/v1/query?query=$1"; }

dc up -d --build --wait api prometheus blackbox loki alloy grafana >/dev/null 2>&1
until consulta 'probe_success%7Bservicio=%22api%22%7D' | grep -q '"1"\]'; do sleep 2; done

echo "Falla: se detiene PostgreSQL"
inicio=$(date +%s)
dc stop postgres >/dev/null 2>&1
until consulta 'probe_success%7Bservicio=%22api%22%7D' | grep -q '"0"\]'; do sleep 1; done
panel=$(($(date +%s) - inicio))
until consulta 'ALERTS%7Balertname=%22ServicioCaido%22,alertstate=%22firing%22,servicio=%22api%22%7D' | grep -q ServicioCaido; do sleep 1; done
alerta=$(($(date +%s) - inicio))
logs=$(dc exec -T prometheus wget -qO- 'http://loki:3100/loki/api/v1/query_range?query=%7Bservicio=%22postgres%22%7D%20%7C=%20%22shut%20down%22' | grep -c "shut down" || true)

echo "Visible en el panel a los $panel s; alerta activa a los $alerta s; logs de la causa encontrados: $logs"
[ $panel -le 120 ] && [ "$logs" -gt 0 ] && echo "EQ-08 CUMPLE"
