#!/bin/bash
# Crea /opt/sigh/.env en el servidor. Pide solo lo que usted debe decidir y genera lo demás sin mostrarlo.
#   sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/aws/configurar-env.sh
set -euo pipefail
cd /opt/sigh
[ -f .env ] && { echo "Ya existe /opt/sigh/.env: no se cambió. Edítelo con nano si necesita corregirlo."; exit 1; }

# El bucket y la región los escribió la pila de CloudFormation.
. /etc/sigh-pila
read -rp "Dominio del sistema (por ejemplo sigh.midominio.com): " DOMINIO
read -rp "Correo para los avisos de los certificados: " CORREO_TLS
read -rp "Usuario del primer administrador [admin]: " usuario
read -rp "Nombre completo del administrador: " nombre
while true; do
    read -rsp "Contraseña temporal (8 o más, con letras y números; no se ve al escribir): " clave; echo
    [[ ${#clave} -ge 8 && $clave =~ [A-Za-z] && $clave =~ [0-9] ]] && break
    echo "No cumple: use 8 o más caracteres, con letras y números."
done
read -rsp "Token de APIPERU (no se ve; Enter para dejarlo vacío): " apiperu; echo

umask 077
cp .env.example .env
export DOMINIO CORREO_TLS S3_BUCKET AWS_REGION ApiPeru__Token="$apiperu" AdminInicial__Contrasena="$clave" \
    AdminInicial__Usuario="${usuario:-admin}" AdminInicial__NombreCompleto="$nombre" WebPush__Subject="mailto:$CORREO_TLS"
node tecnologia/scripts/generar-secretos.mjs --servidor
echo "Listo. Siguiente paso: bash /opt/sigh/tecnologia/operacion/aws/desplegar.sh"
