# Evidencias del Sprint 3

Resultados medidos el 02/12/2026 con el sistema completo en Docker Compose (Windows 11, Docker Desktop con 16 CPU y
7,4 GiB). Son mediciones **locales**: en la instancia de AWS (2 vCPU) hay que repetirlas. Solo se usaron datos ficticios.

## Resumen

| Escenario | Medida esperada | Resultado | Estado | Cómo repetirlo |
|---|---|---|---|---|
| EQ-01 Rendimiento clínico | p95 <= 2 s y < 1 % de errores con 100 usuarios | p95 = **36 ms** y **0 %** de errores (búsqueda 14 ms, historia 55 ms, atención 23 ms, receta 19 ms) | ✅ | `carga-clinica.sh` |
| EQ-01 Inicio de sesión (SC-007) | p95 <= 2 s con 100 inicios a la vez | Local: 615 a 952 ms. **GitHub Actions: 2,0 a 4,9 s** | ⚠️ Ver nota | Prueba de integración |
| EQ-03 APIPERU caído | 100 % de admisiones completas; cada consulta fallida en 5 s o menos | 100 % con registro manual; menos de 5,2 s por consulta; con el circuito abierto, menos de 1 s | ✅ | `dotnet test` (servicio simulado) |
| EQ-04 Accesos no autorizados | 100 % rechazados y registrados | Todos los rechazos de la HCE en la bitácora, además de `ACCESO_DENEGADO` | ✅ | `dotnet test` |
| EQ-05 Integridad | 100 % de los cambios a registros firmados rechazados | 10 tablas x UPDATE, DELETE y TRUNCATE con SQL directo: todos rechazados | ✅ | `dotnet test` |
| EQ-06 Aislamiento | La operación clínica mantiene su tiempo | El p95 anterior (36 ms) se midió con **433 cargas del ETL** durante la prueba | ✅ | `carga-clinica.sh` |
| EQ-07 Recuperabilidad | RPO <= 15 min y RTO <= 4 h | RPO = **110 s**, RTO = **25 s**; 508 de 508 atenciones | ✅ | `restauracion.sh` |
| EQ-08 Observabilidad | Falla visible en 2 min o menos | En el panel a los **9 s**; alerta a los 57 s; causa encontrada en los logs | ✅ | `deteccion.sh` |
| EQ-09 Mantenibilidad | Cambios aislados; alerta desactivable | Con `alerta` detenida, la API responde con normalidad. Identidad real y simulada intercambiables | ✅ | `docker compose stop alerta` |
| EQ-10 Notificaciones | 100 % en bandeja; 95 % entregado en 10 s; 0 % de fallas clínicas | **813 de 813** en la bandeja; p95 = **1,99 s** hasta tomarlas para enviar; 0 errores clínicos | ✅ Parcial | `carga-clinica.sh` |
| EQ-11 Credenciales | 0 en el repositorio | Búsqueda automática en cada cambio, en verde | ✅ | CI |
| EQ-02 Escalabilidad | Comparar 1 y 2 instancias | No medido: `docs/` no define un balanceador | ⏳ Pendiente | — |

Los guiones están en [tecnologia/operacion/simulacros](../../tecnologia/operacion/simulacros). Crean un proyecto Docker
propio y lo eliminan al terminar. Salida de k6: [resultados/eq01-eq06-eq10-clinico.txt](resultados/eq01-eq06-eq10-clinico.txt).

## Notas

**SC-007 en GitHub Actions.** La prueba de 100 inicios de sesión simultáneos falla en los servidores de GitHub (4 CPU
compartidas), también en `main` sin ningún cambio: 1425 ms el 26/11 y 2726 ms el 02/12. En local, `main` y la versión con
catálogos miden lo mismo. El tiempo lo domina PBKDF2, que es lento a propósito. No se cambió el límite ni se quitó la
prueba, así que la CI del backend está en rojo por ella. **Consecuencia para AWS:** con 2 vCPU no se espera cumplir esos
2 s si 100 personas entran en el mismo instante; las operaciones normales no se ven afectadas.

**EQ-10, qué falta.** Se midió hasta que el aviso se toma para enviarlo. La entrega a un navegador real necesita HTTPS y
se comprueba en el despliegue. El cifrado y la firma VAPID se prueban contra un servicio simulado.

**EQ-07, RPO.** Se apagó PostgreSQL sin aviso. El peor caso es el `archive_timeout` de 5 minutos. El RTO crece con el
tamaño de la base y con la descarga desde S3; se midió con el repositorio local.

**APIPERU real.** Las pruebas usan un servidor falso con el formato de su documentación. La consulta con el token real
todavía no se ha hecho (constitución, IX).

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
| Frontend (Vitest y Testing Library) | 51 | 88,0 % |
| Analítica (pytest, con PostgreSQL real) | 22 | — |
