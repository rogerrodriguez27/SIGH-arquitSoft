# Despliegue en AWS

## 1. Plataforma

| Elemento | Detalle |
|---|---|
| Proveedor | Amazon Web Services (AWS), región Ohio (us-east-2) |
| Dirección pública | https://sigh.4red4dj.me (desplegado el 03/12/2026) |
| Servicios | **EC2** (una instancia con Docker Compose), **EBS** (disco cifrado de 30 GB), **Elastic IP**, **S3** (copias de seguridad), **IAM** (rol de la instancia) y **CloudFormation** (infraestructura como código) |
| Instancia | `m7i-flex.large` (2 vCPU, 8 GB), Ubuntu 24.04. El plan gratuito de AWS no admite `t3.medium` |
| Administración | Session Manager, desde el navegador y con la identidad de AWS |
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

1. Una cuenta de AWS. En el **plan gratuito con créditos**, la cuenta se cierra al acabarse los créditos o a los seis
   meses; se puede pasar al plan de pago conservándolos
   ([planes](https://docs.aws.amazon.com/awsaccountbilling/latest/aboutv2/free-tier-plans.html)).
2. Un usuario de IAM con MFA para el trabajo diario; la cuenta raíz solo para la facturación.
3. Un dominio. Sin dominio, se usa un nombre de [sslip.io](https://sslip.io), que apunta solo a la IP.

No hacen falta claves SSH ni claves de acceso: el servidor se administra desde el navegador con Session Manager.

### 3.2 Crear la infraestructura

En la consola, con la región que permita la cuenta (el proyecto del SIGH solo admite **Ohio, us-east-2**): **CloudFormation → Crear pila → Con recursos nuevos →
Cargar un archivo de plantilla** → `tecnologia/operacion/aws/sigh.yaml`.

| Campo | Valor |
|---|---|
| Nombre de la pila | `sigh` |
| `CorreoPresupuesto` | Correo para los avisos al 50 % y al 90 % del límite mensual |
| `LimiteMensual` | `80`. Solo avisa; no apaga el servidor |
| `Rama` | `main`, o la rama que se quiera desplegar |
| `TipoInstancia` | `m7i-flex.large` |

Al final, marca que aceptas crear recursos de IAM. En unos 5 minutos la pila queda en `CREATE_COMPLETE` y la pestaña
**Salidas** muestra la **IP** y la **instancia**. La instancia tarda otros 5 minutos en instalar Docker y el proyecto.

### 3.3 DNS y secretos

1. **DNS** (en Namecheap: *Domain List → Manage → Advanced DNS → Add New Record*). Tres registros **A** hacia la IP (el
   dominio debe usar *Namecheap BasicDNS*):

   | Type | Host | Value |
   |---|---|---|
   | A Record | `sigh` | la IP |
   | A Record | `metabase.sigh` | la IP |
   | A Record | `grafana.sigh` | la IP |

   El dominio del sistema es entonces `sigh.<tu-dominio>`. Los registros que ya existen no se tocan.

2. **Secretos.** En la consola: **EC2 → Instancias → sigh → Conectar → Session Manager → Conectar**. En la terminal:

   ```bash
   sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/aws/configurar-env.sh
   ```

   Pide el dominio, un correo, el primer administrador y el token de APIPERU. La contraseña y el token no se ven al
   escribir. Las demás claves se generan en el servidor, en `/opt/sigh/.env`, y no se muestran.

   Si después cambia el token de APIPERU, este programa lo prueba, lo guarda y reinicia la API:

   ```bash
   sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/aws/cambiar-token-apiperu.sh
   ```

### 3.4 Desplegar o actualizar

```bash
sudo -iu ubuntu bash /opt/sigh/tecnologia/operacion/aws/desplegar.sh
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

- **Security Group:** solo 80 y 443. El puerto 22 está cerrado: se entra por Session Manager.
- **Fail2ban:** bloquea una hora a quien acumula 30 inicios de sesión rechazados en 10 minutos.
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
