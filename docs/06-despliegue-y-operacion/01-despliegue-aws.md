# Despliegue en AWS

## 1. Plataforma

| Elemento | Detalle |
|---|---|
| Proveedor | Amazon Web Services (AWS) |
| Servicios | **EC2** (una instancia con Docker Compose), **EBS** (disco cifrado de 30 GB), **Elastic IP**, **S3** (copias de seguridad), **IAM** (rol de la instancia) y **CloudFormation** (infraestructura como código) |
| Instancia | `t3.medium` (2 vCPU, 4 GB), Ubuntu 24.04 |
| TLS | Let's Encrypt, con renovación automática de Caddy |
| Código de la infraestructura | [tecnologia/operacion/aws/sigh.yaml](../../tecnologia/operacion/aws/sigh.yaml) |

## 2. Componentes desplegados

Todos son contenedores de una misma red interna. **Solo Caddy publica puertos** (80 y 443).

| Contenedor | Función | Acceso desde Internet |
|---|---|---|
| `caddy` | TLS y proxy: `/` → web; `/api`, `/swagger`, `/openapi` y `/salud` → API | Sí (80 y 443) |
| `web` | SPA de React con Service Worker | Por Caddy |
| `api` | Monolito modular .NET 10 | Por Caddy, salvo `/interno` y `/metrics` (404) |
| `postgres` | `sigh_oltp` | No |
| `copias` | Copias con pgBackRest hacia S3 | No |
| `redis` | Caché de catálogos | No |
| `olap` | `sigh_olap` y la base de Metabase | No |
| `preparar-bd`, `configurar-metabase` | Preparan usuarios, datamart y tablero, y terminan | No |
| `etl`, `alerta` | Procesos Python con cron | No |
| `metabase` | Dashboards | `metabase.<dominio>` |
| `prometheus`, `blackbox`, `node-exporter`, `loki`, `alloy` | Métricas y logs | No |
| `grafana` | Panel de operación | `grafana.<dominio>` |

## 3. Procedimiento

### 3.1 Antes de empezar

1. Una cuenta de AWS con un usuario que pueda usar CloudFormation, EC2, S3 e IAM. **No uses la cuenta raíz.**
2. Un **par de claves** de EC2 en la región elegida.
3. Tu dirección IP pública, para permitir SSH solo desde ella.
4. Un dominio, si tienes. Si no, se usa un nombre de [sslip.io](https://sslip.io), que apunta solo a la IP.

### 3.2 Crear la infraestructura

Desde la consola: **CloudFormation → Crear pila → Cargar un archivo** → `tecnologia/operacion/aws/sigh.yaml`. O con la
CLI de AWS, con tus credenciales ya configuradas:

```powershell
aws cloudformation deploy --stack-name sigh --template-file tecnologia/operacion/aws/sigh.yaml --capabilities CAPABILITY_IAM --parameter-overrides ParClaves=<par> DireccionAdministrador=<tu-ip>/32 Rama=main
```

```powershell
aws cloudformation describe-stacks --stack-name sigh --query "Stacks[0].Outputs"
```

La salida da la **IP**, el **bucket** y la **región**. La instancia instala sola Docker, Fail2ban y el repositorio en
`/opt/sigh` (unos 5 minutos).

### 3.3 Configurar los secretos en el servidor

```powershell
ssh -i <par>.pem ubuntu@<IP>
```

Ya en el servidor:

```bash
cp /opt/sigh/.env.example /opt/sigh/.env && chmod 600 /opt/sigh/.env && nano /opt/sigh/.env
```

| Variable | Valor |
|---|---|
| `DOMINIO` | Tu dominio, o la IP con guiones y `.sslip.io` (por ejemplo `203-0-113-10.sslip.io`) |
| `CORREO_TLS` | Correo para los avisos de Let's Encrypt |
| `AWS_REGION`, `S3_BUCKET` | Los de la salida de la pila |
| `POSTGRES_USER`, `POSTGRES_PASSWORD`, `ConnectionStrings__SighOltp` | Nuevos, distintos a los de tu computadora |
| `Jwt__ClaveFirma` | Una clave nueva de 32 bytes o más |
| `AdminInicial__*` | El primer administrador; la contraseña se cambia al entrar |
| `ApiPeru__Token` | El token de APIPERU |

Las claves VAPID, el token interno y las contraseñas de la analítica y Grafana las genera solo el guion de despliegue.

Con dominio propio, crea antes tres registros **A** hacia la IP: `<dominio>`, `metabase.<dominio>` y `grafana.<dominio>`.

### 3.4 Desplegar o actualizar

```bash
bash /opt/sigh/tecnologia/operacion/aws/desplegar.sh
```

El mismo comando sirve para actualizar: trae la rama, compila y reinicia solo lo que cambió. Las migraciones de la base
se aplican al arrancar la API.

### 3.5 Comprobar

| Prueba | Resultado esperado |
|---|---|
| `https://<dominio>/salud` | `Healthy` |
| `http://<dominio>` | Redirige a HTTPS |
| `https://<dominio>/interno/v1/alertas-epidemiologicas` y `/metrics` | 404 |
| `https://grafana.<dominio>` | Todos los servicios activos |

### 3.6 Datos de demostración (ficticios)

Crea 150 pacientes, unas 500 atenciones y un brote simulado. Solo funciona si todavía no hay pacientes, porque los
registros clínicos no pueden eliminarse.

```bash
cd /opt/sigh/tecnologia && docker compose -f docker-compose.yml -f docker-compose.produccion.yml --env-file ../.env --profile demo run --rm semilla-demo
```

## 4. Seguridad del despliegue

- **Security Group:** 80 y 443 abiertos; 22 solo desde la IP del administrador.
- **Fail2ban:** bloquea una hora a quien acumula 30 inicios de sesión rechazados en 10 minutos, y los ataques a SSH.
- **Secretos:** solo en `/opt/sigh/.env`. El acceso a S3 usa el rol de la instancia, sin claves.
- **IMDSv2 obligatorio**, disco cifrado y bucket privado, cifrado y solo con TLS.
- **AWS WAF:** solo se puede asociar a CloudFront, un balanceador o API Gateway, y cuesta desde US$ 6 al mes
  aproximadamente. Es opcional según el presupuesto (RC05): se agrega poniendo CloudFront delante de la instancia.

## 5. Integración continua

Cada pull request compila el backend, ejecuta todas las pruebas con PostgreSQL y Redis reales, prueba el frontend y los
procesos de Python, y busca secretos en el historial ([ci.yml](../../.github/workflows/ci.yml)). El despliegue es manual
con `desplegar.sh`: una persona decide cuándo se actualiza el hospital.

## 6. Apagar y evitar costos

Detener la instancia conserva los datos; el disco y la IP fija siguen teniendo un costo pequeño. Para eliminar todo:

```powershell
aws cloudformation delete-stack --stack-name sigh
```

El bucket de copias **se conserva a propósito**; elimínalo a mano si ya no lo necesitas.
