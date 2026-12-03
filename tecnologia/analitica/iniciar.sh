#!/bin/sh
# Ejecuta el proceso al arrancar y luego con cron. Uso: iniciar.sh etl.py "*/15 * * * *"
set -eu
proceso="$1"
horario="$2"
echo "$horario cd /app && python $proceso > /proc/1/fd/1 2>&1" > /etc/crontabs/root
python "$proceso" || true        # si falla, el cron vuelve a intentarlo
exec crond -f -l 8
