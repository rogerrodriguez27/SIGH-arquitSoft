# Monitoreo y logs (EQ-08)

| Pieza | Qué hace |
|---|---|
| Prometheus | Cada 15 s lee las métricas de la API (`/metrics`) y del servidor, y guarda 15 días |
| blackbox-exporter | Comprueba por HTTP la API (con su base de datos), la web y Metabase |
| Grafana Alloy y Loki | Reúnen los logs de todos los contenedores durante 7 días |
| Grafana | Tablero **SIGH – Operación**: estado de los servicios, alertas, peticiones, p95, CPU, memoria y errores |

En local: `http://localhost:3001`, usuario `admin` y la contraseña `GRAFANA_ADMIN_PASSWORD` de tu `.env`. En AWS:
`https://grafana.<dominio>`.

**Alertas** ([alertas.yml](../../tecnologia/operacion/prometheus/alertas.yml)): servicio caído, API lenta (p95 sobre 2 s),
errores 5xx y disco casi lleno. Se ven en el tablero; no se envían por correo.

**Rastrear una falla:** el tablero muestra qué servicio cayó y desde cuándo. En *Explore → Loki*, la consulta
`{servicio="api"}` da sus logs. Cada error de la API incluye un `traceId` que también ve el usuario en la respuesta.

Las métricas agrupan por ruta y los logs no llevan datos clínicos, DNI ni tokens; hay pruebas automáticas que lo
comprueban.

**Simulacro:** `bash tecnologia/operacion/simulacros/deteccion.sh` detiene la base de datos en un proyecto aislado y mide
cuánto tarda en verse.
