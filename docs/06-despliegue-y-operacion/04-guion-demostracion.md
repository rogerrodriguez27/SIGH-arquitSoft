# Guion de la demostración (5 minutos)

Antes de empezar: el sistema desplegado con los datos ficticios, un usuario por rol ya creado **y con su contraseña
cambiada**, y las pestañas abiertas. Para ver un aviso push en vivo, activa las notificaciones del farmacéutico.

| Tiempo | Qué mostrar | Cómo |
|---|---|---|
| 0:00 – 0:40 | **Dónde está alojado** | Consola de AWS: pila `sigh`, instancia EC2 y bucket S3. Abrir `https://<dominio>` y el candado TLS |
| 0:40 – 1:20 | **Admisión** (Admisión → APIPERU → HCE) | Registrar un paciente ficticio con registro manual e ingresarlo a emergencia |
| 1:20 – 1:50 | **Triaje** | Signos vitales, motivo y prioridad I. Llega el aviso al médico |
| 1:50 – 2:50 | **Médico** (HCE → catálogos con Redis) | *Cola de atención* → *Atender* → registrar y firmar con un CIE-10 → receta y examen |
| 2:50 – 3:30 | **Farmacia** | Llega el push. Abrir la receta, dispensar y ver que el stock baja |
| 3:30 – 4:00 | **Epidemiología** | *Alertas*: el brote simulado. *Dashboards*: Metabase |
| 4:00 – 4:30 | **Operación** | Grafana con todos los servicios activos. *Bitácora* con los accesos a la historia |
| 4:30 – 5:00 | **Repositorio** | GitHub: `tecnologia/`, `specs/`, `docs/` y la CI en verde |

**Usa solo datos ficticios.** No escribas el DNI de una persona real ante el público: la consulta a APIPERU mostraría sus
datos.

**Si algo falla en vivo:** Grafana muestra qué servicio cayó, y
`bash /opt/sigh/tecnologia/operacion/aws/desplegar.sh` lo vuelve a levantar.
