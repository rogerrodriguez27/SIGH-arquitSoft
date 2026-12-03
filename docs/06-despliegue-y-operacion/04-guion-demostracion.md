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

## Diagnósticos para la prueba

Busca una parte de la palabra y **haz clic en el resultado**. No importan las tildes, las mayúsculas ni el orden de las
palabras. El catálogo tiene 315 diagnósticos frecuentes, no el CIE-10 completo (más de 14 000 códigos).

| Caso | Escribe | Elige |
|---|---|---|
| Tos, fiebre y dificultad para respirar (prioridad I o II) | `neumon` | J18.9 Neumonía, no especificada |
| Gripe | `gripe` | J10.1 Influenza [gripe]… virus identificado |
| Resfriado | `resfriado` | J00 Rinofaringitis aguda (resfriado común) |
| Diarrea | `diarrea` | A09 Diarrea y gastroenteritis… |
| Dolor abdominal | `apendicitis` | K35.8 Otras apendicitis agudas… |
| Presión alta | `hipertension` | I10 Hipertensión esencial (primaria) |
| Azúcar alta | `diabetes` | E11.9 Diabetes mellitus no insulinodependiente… |
| Malestar por la altura | `altitud` | T70.2 Otros efectos… de la gran altitud |
| Ardor al orinar | `vias urinarias` | N39.0 Infección de vías urinarias… |
| Fiebre por dengue | `dengue` | A90 Fiebre del dengue |
| Ansiedad | `ansiedad` | F41.1 Trastorno de ansiedad generalizada |
| Esguince | `esguince` | S93.4 Esguinces y torceduras del tobillo |

**Usa solo datos ficticios.** No escribas el DNI de una persona real ante el público: la consulta a APIPERU mostraría sus
datos.

**Si algo falla en vivo:** Grafana muestra qué servicio cayó, y
`bash /opt/sigh/tecnologia/operacion/aws/desplegar.sh` lo vuelve a levantar.
