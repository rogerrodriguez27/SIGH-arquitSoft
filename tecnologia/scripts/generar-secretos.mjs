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
  contenido = linea.test(contenido) ? contenido.replace(linea, () => `${nombre}=${valor}`) : `${contenido.trimEnd()}\n${nombre}=${valor}\n`;
  console.log(`${nombre}: generado.`);
};

// En el servidor (--servidor) también define los datos que pidió configurar-env.sh, que llegan por variables de
// entorno, y genera los de la base de datos y el JWT.
if (process.argv.includes('--servidor')) {
  for (const nombre of ['DOMINIO', 'CORREO_TLS', 'S3_BUCKET', 'AWS_REGION', 'ApiPeru__Token', 'AdminInicial__Usuario',
    'AdminInicial__NombreCompleto', 'AdminInicial__Contrasena', 'WebPush__Subject']) {
    const valor = process.env[nombre] ?? '';
    if (/['\r\n\\]/.test(valor)) {
      console.error(`${nombre}: no puede llevar comillas simples, barras invertidas ni saltos de línea.`);
      process.exit(1);
    }
    // Entre comillas simples, Docker Compose toma el texto tal cual (con $, # o espacios).
    contenido = contenido.replace(new RegExp(`^${nombre}=.*$`, 'm'), () => `${nombre}='${valor}'`);
  }
  if (!valorDe('POSTGRES_PASSWORD')) {
    const clave = randomBytes(32).toString('base64url');
    definir('POSTGRES_USER', 'sigh');
    definir('POSTGRES_PASSWORD', clave);
    definir('ConnectionStrings__SighOltp', `Host=postgres;Database=sigh_oltp;Username=sigh;Password=${clave}`);
  }
  definir('Jwt__ClaveFirma', randomBytes(48).toString('base64'));
}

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
