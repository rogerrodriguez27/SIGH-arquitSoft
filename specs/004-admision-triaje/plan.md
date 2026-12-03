# Plan de implementación: Admisión y Triaje

**Rama**: `004-admision-triaje` | **Fecha**: 2026-12-02 | **Spec**: [spec.md](./spec.md)

## Decisiones

- **D1.** Módulo `src/Modulos/Admision` (C4 nivel 3) con la estructura común y esquema `admision`.
- **D2. Identidad:** puerto `IServicioIdentidad.ValidarDniAsync`; `AdaptadorApiPeru` (`POST {BaseUrl}/dni`
  con token Bearer, según docs.apiperu.dev) y `AdaptadorIdentidadSimulado`, que se usa en las pruebas.
  Microsoft.Extensions.Http.Resilience: intento de 2 s, un reintento, total de 5 s y Circuit Breaker de 30 s.
- **D3. Una sola consulta por admisión:** el decorador `IdentidadEnMemoria` recuerda 10 minutos la
  respuesta positiva dentro del proceso, para que el registro no consuma otra consulta del plan. No se
  guarda en Redis porque son datos personales.
- **D4.** El registro y `IHceFachada.AbrirHistoriaAsync` van en la misma transacción compartida.
- **D5.** Índice único por documento e índice único parcial del ingreso abierto; `triajes` es inmutable por trigger.
- **D6.** `IPacientesFachada` en `Sigh.Admision.Aplicacion/Publico` entrega a Farmacia y Laboratorio la
  identificación del paciente. Se agrega esa relación al C4 nivel 3.

## Contrato REST

| Método y ruta | Permiso |
|---|---|
| `POST /api/v1/pacientes/consulta-identidad` | `pacientes.registrar` |
| `POST /api/v1/pacientes` | `pacientes.registrar` |
| `POST /api/v1/pacientes/buscar` | `pacientes.registrar` o `hce.consultar` |
| `GET /api/v1/pacientes/{id}` | `pacientes.registrar` o `hce.consultar` |
| `GET /api/v1/pacientes/{id}/triajes` | `hce.consultar` |
| `POST /api/v1/pacientes/{id}/ingresos` | `pacientes.registrar` |
| `GET /api/v1/ingresos/pendientes-triaje` | `pacientes.registrar` |
| `POST /api/v1/ingresos/{id}/retirar` | `pacientes.registrar` |
| `POST /api/v1/ingresos/{id}/triaje` | `triaje.registrar` |
| `GET /api/v1/ingresos/cola` | `triaje.registrar` o `hce.consultar` |
| `POST /api/v1/ingresos/{id}/atender` | `hce.registrar_atencion` |

## Verificación de la constitución

| Principio | Cómo se cumple | Estado |
|---|---|---|
| I, II | Clean Architecture; HCE y Administración solo por sus contratos públicos | ✅ |
| III, VI | Permisos por operación, bitácora, token solo por variable de entorno | ✅ |
| VII | Adaptador, tiempo de espera, reintento limitado, Circuit Breaker y registro manual | ✅ |
| IX, X | Datos ficticios; pruebas por capa y con PostgreSQL real | ✅ |
