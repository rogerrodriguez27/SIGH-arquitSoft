# Carga con k6 (se incluye después de comun.sh). Las credenciales son aleatorias y solo existen durante la prueba.
export MSYS_NO_PATHCONV=1
export AdminInicial__Usuario=k6admin AdminInicial__NombreCompleto="Administrador Ficticio"
inicial="K6$(openssl rand -hex 8)a1"; final="K6$(openssl rand -hex 8)b2"
export AdminInicial__Contrasena="$inicial"
# Cambia la contraseña inicial del administrador de prueba.
preparar_admin() {
    api=http://localhost:18080/api/v1/autenticacion
    token=$(curl -s "$api/iniciar-sesion" -H 'Content-Type: application/json' -d "{\"nombreUsuario\":\"k6admin\",\"contrasena\":\"$inicial\"}" | sed 's/.*"token":"\([^"]*\)".*/\1/')
    curl -sf "$api/cambiar-contrasena" -H 'Content-Type: application/json' -H "Authorization: Bearer $token" \
        -d "{\"contrasenaActual\":\"$inicial\",\"contrasenaNueva\":\"$final\"}" >/dev/null
}
# ejecutar_k6 <guion> <url de la API>
ejecutar_k6() {
    scripts="$(pwd -W 2>/dev/null || pwd)/pruebas-calidad/k6"
    ADMIN_USUARIO=k6admin ADMIN_CONTRASENA="$final" docker run --rm --network "${COMPOSE_PROJECT_NAME}_default" -v "$scripts:/scripts:ro" \
        -e API="$2" -e ADMIN_USUARIO -e ADMIN_CONTRASENA grafana/k6:latest run --quiet --no-color "/scripts/$1.js" 2>&1 | grep -v '^$' || true
}
