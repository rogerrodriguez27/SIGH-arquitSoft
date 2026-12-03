# Evidencias del Sprint 3

Resultados medidos el 02/12/2026 con el sistema completo en Docker Compose (Windows 11, Docker Desktop con 16 CPU y
7,4 GiB). Son mediciones **locales**; las de AWS están en la sección siguiente a este resumen. Solo se usaron datos ficticios.

## Resumen

| Escenario | Medida esperada | Resultado | Estado | Cómo repetirlo |
|---|---|---|---|---|
| EQ-01 Rendimiento clínico | p95 <= 2 s y < 1 % de errores con 100 usuarios | p95 = **36 ms** y **0 %** de errores (búsqueda 14 ms, historia 55 ms, atención 23 ms, receta 19 ms) | ✅ | `carga-clinica.sh` |
| SC-007 Inicio de sesión masivo | p95 <= 10 s con 100 inicios a la vez (antes 2 s) | Local: 615 a 952 ms. **GitHub Actions: 2,0 a 4,9 s** | ✅ Con el límite de 10 s. Ver nota | Prueba de integración |
| EQ-03 APIPERU caído | 100 % de admisiones completas; cada consulta fallida en 5 s o menos | 100 % con registro manual; menos de 5,2 s por consulta; con el circuito abierto, menos de 1 s | ✅ | `dotnet test` (servicio simulado) |
| EQ-04 Accesos no autorizados | 100 % rechazados y registrados | Todos los rechazos de la HCE en la bitácora, además de `ACCESO_DENEGADO` | ✅ | `dotnet test` |
| EQ-05 Integridad | 100 % de los cambios a registros firmados rechazados | 10 tablas x UPDATE, DELETE y TRUNCATE con SQL directo: todos rechazados | ✅ | `dotnet test` |
| EQ-06 Aislamiento | p95 bajo 2 s y sin subir más de 20 % con cargas analíticas | Siempre bajo 2 s. Sin aumento en local ni en AWS con una carga por minuto; **+39 % en AWS con el ETL sin parar** | ✅ Parcial. Ver la sección EQ-06 | `aislamiento.sh` |
| EQ-07 Recuperabilidad | RPO <= 15 min y RTO <= 4 h | RPO = **110 s**, RTO = **25 s**; 508 de 508 atenciones | ✅ | `restauracion.sh` |
| EQ-08 Observabilidad | Falla visible en 2 min o menos | En el panel a los **9 s**; alerta a los 57 s; causa encontrada en los logs | ✅ | `deteccion.sh` |
| EQ-09 Mantenibilidad | Cambios aislados; alerta desactivable | Con `alerta` detenida, la API responde con normalidad. Identidad real y simulada intercambiables | ✅ | `docker compose stop alerta` |
| EQ-10 Notificaciones | 100 % en bandeja; 95 % entregado en 10 s; 0 % de fallas clínicas | **813 de 813** en la bandeja; p95 = **1,99 s** hasta tomarlas para enviar; 0 errores clínicos | ✅ Parcial | `carga-clinica.sh` |
| EQ-11 Credenciales | 0 en el repositorio | Búsqueda automática en cada cambio, en verde | ✅ | CI |
| EQ-02 Escalabilidad | 200 usuarios: p95 < 3 s y < 1 % de errores; mejora al agregar una instancia | Con media CPU por instancia, el p95 baja de **200 a 60 ms** con la segunda; 0 % de errores en todos los casos | ✅ | `escalabilidad.sh` |

Los guiones están en [tecnologia/operacion/simulacros](../../tecnologia/operacion/simulacros). Crean un proyecto Docker
propio y lo eliminan al terminar. Salida de k6: [resultados/eq01-eq06-eq10-clinico.txt](resultados/eq01-eq06-eq10-clinico.txt).

## Mediciones en AWS (03/12/2026)

En la instancia `m7i-flex.large` (2 vCPU, 8 GB), en un proyecto Docker aislado, **con el sistema público encendido, el ETL
sin parar y k6 en la misma máquina**: es un caso más exigente que el uso real.

| Escenario | Límite | Resultado | Estado |
|---|---|---|---|
| EQ-01, 100 médicos con operaciones clínicas | p95 <= 2 s y < 1 % de errores | p95 = **303 ms** y 0 % de errores (búsqueda 306 ms, historia 338 ms, receta 146 ms, atención 190 ms) | ✅ |
| EQ-01, 100 usuarios con operaciones de Administración | p95 <= 2 s | p95 = **90 ms** y 0 % de errores | ✅ |
| SC-007, 100 inicios de sesión en el mismo instante | p95 <= 10 s (antes 2 s) | p95 = **9,4 s** | ✅ Con poco margen; no cumplía el límite original de 2 s |
| EQ-06, ETL durante la operación | p95 bajo 2 s y sin subir más de 20 % | Una carga por minuto: 273 ms sin ETL y 232 ms con ETL. ETL sin parar: 248 y 345 ms (**+39 %**) | ✅ Parcial. Ver la sección EQ-06 |
| EQ-10, avisos | 100 % en bandeja y 95 % en 10 s | 777 de 777; p95 = 1,91 s hasta tomarlos para enviar | ✅ Parcial |
| EQ-07, restauración desde S3 | RTO <= 4 h | Base recuperada en **40 s** (36 s de descarga). Coinciden 151 pacientes, 509 atenciones, 305 recetas, 377 elementos de catálogo y 8 usuarios | ✅ RTO; el RPO se midió solo en local (`restauracion-s3.sh`) |
| TLS y exposición | Solo HTTPS público | Let's Encrypt válido, HTTP redirige, `/interno` y `/metrics` dan 404, y los puertos 22, 3000, 3001, 3100, 5432, 6379, 8080 y 9090 están cerrados | ✅ |

**SC-007: cambio del límite de 2 a 10 s (decisión del autor, 03/12/2026).** PBKDF2 es lento a propósito y con 2
procesadores los 100 cálculos hacen cola: todos entran, pero el 95 % tarda hasta 9,4 s. Cumplir 2 s pide más procesadores,
por encima del presupuesto (RC05), o debilitar el cifrado de las contraseñas, que se descarta. El margen es de solo 0,6 s,
medido con el ETL y k6 en la misma máquina. Los 2 s de EQ-01 siguen vigentes para las operaciones clínicas, que cumplen.

## EQ-02: una y dos instancias de la API (local, 03/12/2026)

Carga progresiva hasta 200 usuarios simultáneos, con el mismo código y una base nueva en cada caso. Caddy, el proxy de la
arquitectura, reparte las peticiones entre las instancias. Cada instancia abre hasta 60 conexiones a PostgreSQL.

| CPU por instancia | Instancias | Peticiones | p95 | Errores | CPU de cada API con 200 usuarios |
|---|---|---|---|---|---|
| Sin límite | 1 | 77 541 | 10,6 ms | 0 % | 72 % |
| Sin límite | 2 | 77 610 | 8,0 ms | 0 % | 45 % y 45 % |
| 0,5 | 1 | 72 345 | 200 ms | 0 % | 44 % |
| 0,5 | 2 | 76 302 | 60 ms | 0 % | 42 % y 46 % |

- Sin límite, una instancia atiende a los 200 usuarios con holgura, así que la segunda casi no cambia el tiempo: reparte la
  CPU. El límite de 0,5 se puso a propósito para acercar la API a la saturación y ver el efecto de agregar capacidad.
- Es una sola pasada por caso y con operaciones de Administración. Las 1000 sesiones del escenario no se midieron.
- **Producción sigue con una instancia.** El servidor tiene 2 procesadores compartidos con todo el sistema: duplicar la API
  allí no agrega procesadores, y no se midió. Para hacerlo en un servidor mayor se usa la configuración de `escalabilidad.yml`.

Salida: [resultados/eq02-dos-instancias.txt](resultados/eq02-dos-instancias.txt).

## EQ-06: sin y con cargas analíticas (03/12/2026)

100 médicos durante 2 minutos por pasada. Tras un calentamiento se alternan sin, con, con, sin. Se compara el promedio de los
p95 de cada caso. En todas las pasadas hubo 0 % de errores y el p95 quedó bajo 2 s.

| Dónde | Cargas del ETL | p95 sin ETL (ms) | p95 con ETL (ms) | Promedios y diferencia |
|---|---|---|---|---|
| Local | Sin parar (unas 600 por pasada) | 22 y 26 | 18 y 28 | 24 y 23 ms: **-1 %** |
| AWS | Sin parar (unas 500 por pasada) | 102 y 394 | 500 y 191 | 248 y 345 ms: **+39 %** |
| AWS | Una por minuto | 72, 245, 240 y 535 | 157, 344, 160 y 267 | 273 y 232 ms: **-15 %** |

- **Conclusión:** el ETL programado corre cada 15 minutos. Con cargas 15 veces más frecuentes no se midió un aumento. Con el
  ETL sin parar, que no es el uso previsto, AWS **no cumplió** el límite de 20 %.
- **Precisión:** en AWS hay mucho ruido. Pasadas iguales difieren hasta 7 veces, más que el efecto buscado, así que el -15 % no
  significa que el ETL mejore los tiempos. El servidor tiene 2 procesadores y compartía k6 y el sistema público.
- La segunda medición de AWS se decidió después de ver la primera, con el criterio fijado antes de ejecutarla. Se publican las dos.
- Solo se probó el ETL: la alerta y Metabase leen el datamart, no la base transaccional.

Salidas: [local](resultados/eq06-local-etl-continuo.txt), [AWS sin parar](resultados/eq06-aws-etl-continuo.txt) y
[AWS, una carga por minuto](resultados/eq06-aws-una-carga-por-minuto.txt).

## Notas

**SC-007 en GitHub Actions.** Con el límite original de 2 s, la prueba fallaba en los servidores de GitHub (4 CPU
compartidas), también en `main` sin ningún cambio: entre 2,0 y 4,9 s. Cumple el límite de 10 s.

**EQ-10, qué falta.** Se midió hasta que el aviso se toma para enviarlo. La entrega a un navegador real necesita HTTPS y
se comprueba en el despliegue. El cifrado y la firma VAPID se prueban contra un servicio simulado.

**EQ-07, RPO.** Se apagó PostgreSQL sin aviso. El peor caso es el `archive_timeout` de 5 minutos. El RTO crece con el
tamaño de la base y con la descarga desde S3. En AWS (03/12/2026) se restauró la última copia de S3 en un contenedor
aislado del mismo servidor, sin interrumpir producción. La copia completa era de las 05:17 UTC y el último cambio
recuperado, de las 09:32 UTC: la diferencia salió del WAL archivado. Ese simulacro no incluye crear un servidor nuevo.

**APIPERU real.** Las pruebas usan un servidor falso con el formato de su documentación. La consulta con el token real
se hizo a mano en AWS el 03/12/2026: los logs registran 3 respuestas 200. Las pruebas automáticas no usan el plan real
(constitución, IX).

## Problemas encontrados al medir, y corregidos

| Problema | Cómo se encontró | Corrección |
|---|---|---|
| La API ocupaba las 100 conexiones de PostgreSQL con carga | `carga-clinica.sh`: `too many clients already` | PostgreSQL acepta 150: quedan unas 50 libres y el ETL pasó de 69 a 433 cargas. Antes se probó limitar el pool de la API a 60, pero el inicio de sesión masivo empeoraba (de unos 900 a unos 1200 ms) y se descartó |
| Falsas alarmas de la alerta epidemiológica | Prueba con datos de demostración | Umbral de 3 desviaciones, elegido con 20 000 simulaciones por caso |
| Si el ETL arrancaba con la base vacía, no cargaba la historia anterior a 35 días | Revisión del tablero de Metabase | La primera carga se repite hasta que traiga datos |
| El contenedor `web` figuraba como *unhealthy* | `docker ps` | Su verificación usaba IPv6 |

## Pruebas automatizadas

| Conjunto | Pruebas | Cobertura de líneas |
|---|---|---|
| Backend (.NET, con PostgreSQL y Redis reales) | 494 | 96,5 % (ramas: 81,5 %) |
| Frontend (Vitest y Testing Library) | 53 | 88,0 % |
| Analítica (pytest, con PostgreSQL real) | 22 | — |
