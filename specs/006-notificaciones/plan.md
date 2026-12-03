# Plan de implementación: Notificaciones push

**Rama**: `006-notificaciones` | **Fecha**: 2026-12-02 | **Spec**: [spec.md](./spec.md)

## Decisiones

- **D1.** Módulo `src/Modulos/Notificaciones`, esquema `notificaciones`. `ManejadorEventos` implementa
  `IManejadorEvento<T>` para cada evento; los demás módulos no lo conocen (Observer, ADR-014).
- **D2. Bandeja como cola de envío:** una fila por evento, dirigida a un rol o a un usuario, y una tabla de
  lecturas. `EnvioPush` (BackgroundService) toma cada 2 s las filas sin procesar con `FOR UPDATE SKIP LOCKED`,
  así que dos instancias no envían lo mismo.
- **D3. Destinatarios:** Administración ofrece `IServicioUsuarios` con los usuarios activos de un rol.
- **D4. Envío:** `IEnviadorPush` con la librería Lib.Net.Http.WebPush (ADR-013) y 10 s de espera como máximo.
- **D5. Alerta epidemiológica:** `POST /interno/v1/alertas-epidemiologicas` con el encabezado `X-Token-Interno`
  (`Interno__Token`). El proxy público no expone `/interno` (spec 008).
- **D6. Frontend:** `sw.js`, `manifest.webmanifest` e iconos (RC20).

## Contrato REST (permiso `notificaciones.recibir`)

| Método y ruta | Uso |
|---|---|
| `GET /api/v1/notificaciones` | Bandeja |
| `POST /api/v1/notificaciones/{id}/leer` | Marcar como leída |
| `GET /api/v1/notificaciones/clave-publica` | Clave VAPID pública, o vacío si el push no está configurado |
| `POST /api/v1/notificaciones/suscripciones` | Activar en este navegador |
| `POST /api/v1/notificaciones/suscripciones/baja` | Desactivar en este navegador |

## Verificación de la constitución

| Principio | Cómo se cumple | Estado |
|---|---|---|
| II | Solo contratos públicos y eventos | ✅ |
| VI | Claves VAPID y token interno por variables de entorno | ✅ |
| VIII | Eventos, bandeja, envío en segundo plano y mensajes sin datos clínicos | ✅ |
| IX, X | Datos ficticios; pruebas sin servicio push real | ✅ |
