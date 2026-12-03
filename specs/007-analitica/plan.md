# Plan de implementación: Analítica, reportes y alerta epidemiológica

**Rama**: `007-analitica` | **Fecha**: 2026-12-02 | **Spec**: [spec.md](./spec.md)

## Decisiones

- **D1.** `tecnologia/analitica`: Python 3.13 con psycopg 3 y cron. Dos servicios de Docker Compose con la misma
  imagen, `etl` y `alerta`, para poder apagar la alerta por separado (EQ-09).
- **D2. Modelo estrella en el esquema `dw`:** dimensiones `dim_tiempo`, `dim_diagnostico` y `dim_zona`; hechos
  `hecho_diagnostico`, `hecho_ingreso`, `hecho_medicamento` y `hecho_examen`, ya agregados por día.
- **D3. Carga:** la primera es completa; las siguientes reemplazan los últimos 35 días en una transacción.
- **D4. Usuarios de base de datos** (los crea el servicio `preparar-bd`, idempotente): `sigh_etl` lee de
  `sigh_oltp` solo columnas concretas; `sigh_carga` es dueño de `dw`; `sigh_alerta` lee `dw` y escribe
  `dw.alertas`; `sigh_lectura` es de solo lectura, para la API y Metabase.
- **D5. Regla de alerta:** casos de 7 días >= 5 y mayores que media + 3 desviaciones de las 8 semanas anteriores.
  El 3 se eligió con 20 000 simulaciones por caso: con 2 había hasta 4 % de falsas alarmas; con 3, 1,1 % como
  máximo, y se detecta entre el 82 % y el 100 % de los brotes de 3,5 veces la media (o 8 casos más).
  La desviación usada nunca es menor que la raíz de la media (variación esperable en conteos) ni que 1. Con menos
  de 28 días de historia no se evalúa.
- **D6.** Módulo `src/Modulos/Reportes` con `IConsultasDatamart` y `ConsultasDatamartPostgres` (docs/03).
- **D7. Metabase** con su propia base en la instancia analítica. `configurar_metabase.py` crea la conexión y el
  tablero con el constructor de consultas, para que funcione el drill-down.
- **D8. Datos de demostración ficticios:** `semilla_demo.py`, que se ejecuta solo a pedido.

## Contrato REST (permiso `epidemiologia.reportes`)

| Método y ruta | Uso |
|---|---|
| `GET /api/v1/reportes/casos?desde&hasta&periodo&codigo&distrito` | Casos agrupados |
| `GET /api/v1/reportes/casos/exportar` | Lo mismo en CSV |
| `GET /api/v1/alertas` | Alertas con su estado |
| `POST /api/v1/alertas/{id}/revisiones` | Registrar la revisión |

## Verificación de la constitución

| Principio | Cómo se cumple | Estado |
|---|---|---|
| II | Solo Reportes consulta el datamart; las revisiones son su única tabla | ✅ |
| VI | Contraseñas solo en variables de entorno | ✅ |
| IX | Datamart agregado y sin identificación; datos ficticios | ✅ |
| X | pytest con PostgreSQL real, xUnit y Vitest | ✅ |
