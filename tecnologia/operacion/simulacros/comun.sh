# Proyecto Docker propio para los simulacros. Se elimina al terminar, con sus volúmenes.
set -eu
cd "$(dirname "$0")/../.."
export COMPOSE_PROJECT_NAME=sighsimulacro
dc() { docker compose -f docker-compose.yml -f operacion/simulacros/aislado.yml --env-file ../.env "$@"; }
limpiar() { dc --profile demo down -v --remove-orphans >/dev/null 2>&1 || true; }
trap limpiar EXIT
limpiar
