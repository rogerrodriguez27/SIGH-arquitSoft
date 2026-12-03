// Genera las claves VAPID, el token interno y las contraseñas de la analítica, y los agrega a .env solo si están vacíos (ADR-012).
//   node tecnologia/scripts/generar-secretos.mjs
// No muestra los valores: quedan únicamente en .env, que Git ignora.
import { createECDH, randomBytes } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';

const archivo = new URL('../../.env', import.meta.url);
let contenido = readFileSync(archivo, 'utf8');

const ecdh = createECDH('prime256v1');
ecdh.generateKeys();
const privada = Buffer.alloc(32);
const bytes = ecdh.getPrivateKey();
bytes.copy(privada, 32 - bytes.length);

const valorDe = (nombre) => new RegExp(`^${nombre}=(.*)$`, 'm').exec(contenido)?.[1]?.trim();
const definir = (nombre, valor) => {
  if (valorDe(nombre)) return console.log(`${nombre}: ya tenía valor, no se cambió.`);
  const linea = new RegExp(`^${nombre}=.*$`, 'm');
  contenido = linea.test(contenido) ? contenido.replace(linea, `${nombre}=${valor}`) : `${contenido.trimEnd()}\n${nombre}=${valor}\n`;
  console.log(`${nombre}: generado.`);
};

// Las dos claves VAPID forman un par: si falta una, se generan ambas.
if (!valorDe('WebPush__PublicKey') !== !valorDe('WebPush__PrivateKey')) {
  console.error('Solo una de las claves WebPush tiene valor. Deje ambas vacías en .env y vuelva a ejecutar.');
  process.exit(1);
}
definir('WebPush__PublicKey', ecdh.getPublicKey().toString('base64url'));
definir('WebPush__PrivateKey', privada.toString('base64url'));
for (const nombre of ['Interno__Token', 'OLAP_ADMIN_PASSWORD', 'ETL_PASSWORD', 'CARGA_PASSWORD', 'ALERTA_PASSWORD',
  'LECTURA_PASSWORD', 'METABASE_DB_PASSWORD', 'METABASE_ADMIN_PASSWORD', 'GRAFANA_ADMIN_PASSWORD']) {
  definir(nombre, randomBytes(32).toString('base64url'));
}
writeFileSync(archivo, contenido);
