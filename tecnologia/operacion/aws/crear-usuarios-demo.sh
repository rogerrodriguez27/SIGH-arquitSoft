#!/bin/bash
# Crea un usuario ficticio por rol, listo para la demostración (docs/06, guion). Se ejecuta en el servidor:
#   sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/aws/crear-usuarios-demo.sh
# Pide la contraseña del administrador (no se ve al escribir). Las contraseñas nuevas son aleatorias y quedan solo en
# ~/usuarios-demo.txt, con permisos para su dueño. Si un usuario ya existe, no lo cambia.
set -euo pipefail
dominio=$(sed -n "s/^DOMINIO='\{0,1\}\([^']*\)'\{0,1\}$/\1/p" /opt/sigh/.env)
read -rp "Usuario administrador [admin]: " usuario
read -rsp "Contraseña actual del administrador (la nueva, no la temporal): " clave; echo
umask 077
API="${API_SIGH:-https://$dominio}/api/v1" ADMIN="${usuario:-admin}" CLAVE="$clave" SALIDA="$HOME/usuarios-demo.txt" node - <<'JS'
const { randomInt } = require('node:crypto');
const { appendFileSync } = require('node:fs');
const { API, ADMIN, CLAVE, SALIDA } = process.env;

const USUARIOS = [
  ['admision', 'Demo Admisión', 'PersonalAdmision'],
  ['triaje', 'Demo Enfermería de Triaje', 'EnfermeroTriaje'],
  ['medico', 'Demo Médico', 'Medico'],
  ['farmacia', 'Demo Farmacia', 'Farmaceutico'],
  ['laboratorio', 'Demo Laboratorio', 'PersonalLaboratorio'],
  ['epidemiologo', 'Demo Epidemiología', 'Epidemiologo'],
  ['directivo', 'Demo Dirección', 'Directivo'],
];
const letras = 'abcdefghjkmnpqrstuvwxyz';
const aleatoria = () => 'Sigh-' + Array.from({ length: 8 }, () => letras[randomInt(letras.length)]).join('') + randomInt(10, 100);

async function pedir(ruta, cuerpo, token) {
  const r = await fetch(`${API}/${ruta}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...(token && { Authorization: `Bearer ${token}` }) },
    body: JSON.stringify(cuerpo),
  });
  return { estado: r.status, datos: await r.json().catch(() => ({})) };
}

(async () => {
  const entrada = await pedir('autenticacion/iniciar-sesion', { nombreUsuario: ADMIN, contrasena: CLAVE });
  if (entrada.estado !== 200) throw new Error('No se pudo entrar como administrador: revise el usuario y la contraseña.');
  if (entrada.datos.usuario.cambioContrasenaPendiente) throw new Error('Primero entre en la web y cambie la contraseña temporal del administrador.');

  for (const [nombreUsuario, nombreCompleto, rol] of USUARIOS) {
    const inicial = aleatoria();
    const final = aleatoria();
    const alta = await pedir('usuarios', { nombreUsuario, nombreCompleto, contrasenaInicial: inicial, roles: [rol] }, entrada.datos.token);
    if (alta.estado === 409) { console.log(`${nombreUsuario}: ya existía, no se cambió.`); continue; }
    if (alta.estado !== 201) throw new Error(`${nombreUsuario}: ${alta.estado} ${alta.datos.detail ?? ''}`);
    const primera = await pedir('autenticacion/iniciar-sesion', { nombreUsuario, contrasena: inicial });
    const cambio = await pedir('autenticacion/cambiar-contrasena', { contrasenaActual: inicial, contrasenaNueva: final }, primera.datos.token);
    if (cambio.estado !== 200) throw new Error(`${nombreUsuario}: no se pudo dejar lista la contraseña (${cambio.estado}).`);
    appendFileSync(SALIDA, `${nombreUsuario.padEnd(14)} ${final.padEnd(18)} ${rol}\n`, { mode: 0o600 });
    console.log(`${nombreUsuario}: creado (${rol}).`);
  }
  console.log(`Listo. Vea las contraseñas con: sudo cat ${SALIDA}`);
})().catch((e) => { console.error('Error:', e.message); process.exit(1); });
JS
