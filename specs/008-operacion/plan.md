# Plan de implementación: Operación y despliegue

**Rama**: `008-operacion` | **Fecha**: 2026-12-02 | **Spec**: [spec.md](./spec.md)

## Decisiones

- **D1. Métricas:** la API publica `/metrics` (prometheus-net) solo en la red interna. Prometheus la consulta cada
  15 s y, con blackbox-exporter, comprueba por HTTP la API, la web y Metabase. node-exporter mide el servidor.
- **D2. Logs centralizados:** Grafana Alloy lee los logs de los contenedores y los envía a Loki; Grafana los muestra
  junto a las métricas. Retención de 7 días.
- **D3. Backups:** imagen de PostgreSQL con pgBackRest. WAL continuo con `archive_timeout` de 5 minutos, copia
  completa diaria y retención de 7. En local, el repositorio es un volumen; en AWS, un bucket S3 con el rol de la EC2.
- **D4. Producción:** `docker-compose.produccion.yml` agrega Caddy (TLS automático, un solo origen para la web y la
  API) y quita los puertos publicados.
- **D5. Infraestructura:** CloudFormation (`tecnologia/operacion/aws/sigh.yaml`): EC2, IP fija, Security Group, rol y
  bucket. Presupuesto: 1,85 GB de memoria medidos sin monitoreo; con monitoreo, unos 3 GB. Se usa
  m7i-flex.large (8 GB), admitida en el plan gratuito. Se administra por Session Manager, sin SSH.
- **D6. AWS WAF:** solo se asocia a CloudFront, un balanceador o API Gateway, y cuesta desde US$ 6 al mes. Queda como
  opción del despliegue, por decidir con el presupuesto (RC05). Fail2ban y Security Groups se aplican siempre.

## Verificación de la constitución

| Principio | Cómo se cumple | Estado |
|---|---|---|
| III | TLS obligatorio y CORS del mismo origen | ✅ |
| VI | Secretos en `.env` del servidor; S3 con rol, sin claves | ✅ |
| XI | Un solo `docker compose up`, con healthchecks y `restart: always` | ✅ |
