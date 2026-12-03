#!/bin/bash
# Despliega o actualiza el SIGH en el servidor. Requiere /opt/sigh/.env completo.
#   sudo -u ubuntu bash /opt/sigh/tecnologia/operacion/aws/desplegar.sh
set -euo pipefail
cd /opt/sigh
git pull --ff-only
node tecnologia/scripts/generar-secretos.mjs | grep -v "ya tenía" || true
cd tecnologia
docker compose -f docker-compose.yml -f docker-compose.produccion.yml --env-file ../.env up -d --build --remove-orphans
docker image prune -f >/dev/null
docker compose -f docker-compose.yml -f docker-compose.produccion.yml --env-file ../.env ps --format "table {{.Service}}\t{{.Status}}"
