#!/bin/bash
# EQ-01, EQ-06 y EQ-10: carga clínica con el ETL en marcha y avisos por cada receta, en un proyecto aislado.
#   bash tecnologia/operacion/simulacros/carga-clinica.sh
# Con PRUEBA=eq01-rendimiento mide los 100 inicios de sesión simultáneos (SC-007).
# Las credenciales son aleatorias y solo existen durante la prueba.
. "$(dirname "$0")/comun.sh"
export MSYS_NO_PATHCONV=1
export AdminInicial__Usuario=k6admin AdminInicial__NombreCompleto="Administrador Ficticio"
inicial="K6$(openssl rand -hex 8)a1"; final="K6$(openssl rand -hex 8)b2"
export AdminInicial__Contrasena="$inicial"
api=http://localhost:18080/api/v1/autenticacion

dc up -d --build --wait api etl >/tmp/carga.log 2>&1 || { tail -5 /tmp/carga.log; exit 1; }
token=$(curl -s "$api/iniciar-sesion" -H 'Content-Type: application/json' -d "{\"nombreUsuario\":\"k6admin\",\"contrasena\":\"$inicial\"}" | sed 's/.*"token":"\([^"]*\)".*/\1/')
curl -sf "$api/cambiar-contrasena" -H 'Content-Type: application/json' -H "Authorization: Bearer $token" \
    -d "{\"contrasenaActual\":\"$inicial\",\"contrasenaNueva\":\"$final\"}" >/dev/null
dc --profile demo run --rm semilla-demo | tail -1

dc exec -T etl sh -c 'fin=$(($(date +%s) + 400)); n=0; while [ $(date +%s) -lt $fin ]; do python etl.py >/dev/null && n=$((n+1)); echo $n > /tmp/cargas; done' >/dev/null 2>&1 &
scripts="$(pwd -W 2>/dev/null || pwd)/pruebas-calidad/k6"
ADMIN_USUARIO=k6admin ADMIN_CONTRASENA="$final" docker run --rm --network "${COMPOSE_PROJECT_NAME}_default" -v "$scripts:/scripts:ro" \
    -e API=http://api:8080 -e ADMIN_USUARIO -e ADMIN_CONTRASENA grafana/k6:latest run --quiet --no-color "/scripts/${PRUEBA:-eq01-clinico}.js" 2>&1 | grep -v '^$' || true
echo "Cargas del ETL completadas durante la prueba: $(dc exec -T etl cat /tmp/cargas)"
sleep 8
echo "Conexiones abiertas a sigh_oltp (límite de PostgreSQL: 150): $(dc exec -T postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Atc "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database()"')"
echo "Avisos | recetas emitidas por k6 | p95 en segundos desde el evento hasta el envío push | sin procesar"
dc exec -T postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Atc "SELECT count(*), (SELECT count(*) FROM hce.recetas WHERE estado = '"'Pendiente'"'), round(percentile_cont(0.95) WITHIN GROUP (ORDER BY extract(epoch FROM push_procesada_en - creada_en))::numeric, 2), count(*) FILTER (WHERE push_procesada_en IS NULL) FROM notificaciones.notificaciones WHERE tipo = '"'RecetaEmitida'"'"'
