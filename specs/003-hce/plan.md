# Plan de implementación: Historias Clínicas Electrónicas

**Rama**: `003-hce` | **Fecha**: 2026-12-02 | **Spec**: [spec.md](./spec.md)

## Resumen

Módulo `Hce` con la estructura de `docs/03` (`Sigh.Hce.Dominio`, `.Aplicacion`, `.Infraestructura` y
`.Api`), esquema `hce` y fachada `IHceFachada`.

## Decisiones

- **D1. Base común de persistencia:** nuevo proyecto `Sigh.Compartido.Persistencia` con
  `ContextoModulo` (unión a la transacción compartida, snake_case y versión) y las funciones SQL de
  inmutabilidad. Evita repetirlos en cada módulo. EF Core no entra en `Sigh.Compartido`, que el dominio
  referencia (principio I). Se documenta en `docs/03`.
- **D2. Inmutabilidad en la base:** trigger por sentencia en `atenciones`, `atencion_diagnosticos`,
  `notas_correccion`, `antecedentes`, `receta_items`, `orden_examenes` y `resultados`. `recetas` y
  `ordenes` solo permiten pasar una vez de pendiente a su estado final, sin cambiar nada más.
- **D3. Puertos de la HCE:** `ICatalogoCie10`, `ICatalogoMedicamentos`, `ICatalogoExamenes` e
  `IBitacoraAuditoria`, con adaptadores que delegan en Administración y decoradores de caché.
- **D4. Accesos denegados:** cada endpoint de la HCE declara su acción con `AccesoHistoriaAttribute`, y
  el manejador de autorización de la API registra el rechazo en la bitácora (EQ-04). Un filtro MVC no
  serviría: la autorización responde 403 antes. El evento `ACCESO_DENEGADO` general se mantiene.
- **D5. Número de historia** con una secuencia de PostgreSQL.
- **D6. Acciones de la bitácora:** la lista cerrada de la spec 001 se amplía con las de recetas, órdenes,
  antecedentes y apertura de historia. Las listas de pendientes de Farmacia y Laboratorio no llevan
  contenido clínico; abrir una receta u orden sí queda en la bitácora.

## Contrato REST

| Método y ruta | Permiso |
|---|---|
| `GET /api/v1/pacientes/{pacienteId}/historia` | `hce.consultar` |
| `POST /api/v1/pacientes/{pacienteId}/antecedentes` | `hce.registrar_atencion` |
| `POST /api/v1/pacientes/{pacienteId}/atenciones` | `hce.registrar_atencion` |
| `POST /api/v1/atenciones/{atencionId}/notas` | `hce.registrar_atencion` |
| `POST /api/v1/atenciones/{atencionId}/recetas` | `hce.recetas_examenes` |
| `POST /api/v1/atenciones/{atencionId}/ordenes` | `hce.recetas_examenes` |

## Contrato para otros módulos (`IHceFachada`)

`AbrirHistoriaAsync`, `ObtenerRecetasPendientesAsync`, `ObtenerRecetaAsync`, `MarcarRecetaDispensadaAsync`,
`ObtenerOrdenesPendientesAsync`, `ObtenerOrdenAsync` y `VincularResultadosAsync`. Las escrituras exigen
una transacción activa de `IUnidadDeTrabajo` y registran el acceso en la bitácora.

## Verificación de la constitución

| Principio | Cómo se cumple | Estado |
|---|---|---|
| I, II | Clean Architecture; otros módulos solo ven `IHceFachada` | ✅ |
| III | `/api/v1`, JWT, permiso por operación, accesos y rechazos en la bitácora | ✅ |
| IV | Decorador de caché tolerante a fallos | ✅ |
| V | RN-01 a RN-06 en el dominio y triggers de inmutabilidad | ✅ |
| IX, X | Datos ficticios; pruebas por capa y con PostgreSQL real | ✅ |
