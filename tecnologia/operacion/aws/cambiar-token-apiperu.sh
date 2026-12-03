#!/bin/bash
# Cambia el token de APIPERU en el servidor. Lo prueba con un DNI de formato inválido (no consulta a nadie) y solo
# lo guarda si APIPERU lo acepta. El token no se muestra ni queda en el historial.
#   sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/aws/cambiar-token-apiperu.sh
set -euo pipefail
env=/opt/sigh/.env
read -rsp "Token de APIPERU (no se ve al pegarlo): " token; echo
token=$(tr -d '[:space:]' <<<"$token")
[[ $token =~ ^[A-Za-z0-9._-]{20,200}$ ]] || { echo "El token está vacío o tiene caracteres extraños. No se cambió nada."; exit 1; }

# La cabecera va por la entrada estándar para que el token no aparezca en la lista de procesos.
estado=$(printf 'header = "Authorization: Bearer %s"\n' "$token" | curl -s -m 15 -K - -o /dev/null -w '%{http_code}' \
    -H 'Accept: application/json' -H 'Content-Type: application/json' -d '{"dni":"1"}' https://apiperu.dev/api/dni || true)
[[ $estado == 400 || $estado == 422 ]] || { echo "APIPERU no aceptó el token (respuesta $estado). No se cambió nada."; exit 1; }

umask 077
nuevo=$(mktemp "$env.XXXX")
grep -v '^ApiPeru__Token=' "$env" >"$nuevo"
printf 'ApiPeru__Token=%s\n' "$token" >>"$nuevo"
mv "$nuevo" "$env"
cd /opt/sigh/tecnologia
docker compose -f docker-compose.yml -f docker-compose.produccion.yml --env-file ../.env up -d api
echo "Listo: APIPERU aceptó el token y la API se reinició."
