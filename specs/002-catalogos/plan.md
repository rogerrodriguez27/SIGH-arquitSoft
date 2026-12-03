# Plan de implementación: Catálogos clínicos

**Rama**: `002-catalogos` | **Fecha**: 2026-12-02 | **Spec**: [spec.md](./spec.md)

## Resumen

El módulo Administración suma los catálogos CIE-10, medicamentos y exámenes, con un servicio público
(`IServicioCatalogos`) para los demás módulos. `Sigh.Compartido` suma la caché compartida en Redis.

## Contexto técnico

Igual que en la [spec 001](../001-admin-auth-rbac/plan.md), más **StackExchange.Redis** y el contenedor
`redis` (ADR-006). Variable nueva: `ConnectionStrings__Redis`.

## Decisiones

- **D1. Una entidad `ElementoCatalogo` con `TipoCatalogo`**, en la tabla
  `administracion.catalogo_elementos`. Los tres catálogos comparten reglas y casos de uso; solo cambian
  atributos opcionales. *Alternativa descartada:* tres entidades, tres tablas y código repetido.
- **D2. Caché con Decorator en cada módulo consumidor** (docs/03 y C4 nivel 3), sobre el puerto
  `ICacheCompartida` de `Sigh.Compartido`. Las claves salen de `ClavesCache`, para que Administración
  pueda borrar la clave exacta cuando cambia un elemento (FR-010).
- **D3. Redis nunca detiene una operación:** `CacheRedis` captura el fallo, lo registra en el log y
  actúa como si el dato no estuviera en la caché (principio IV, SC-003).
- **D4. Búsqueda sin tildes:** el dominio guarda `TextoBusqueda` (código y descripción en minúsculas y
  sin tildes) y la consulta usa `LIKE` escapado. El volumen del catálogo no exige un motor de búsqueda.
- **D5. Carga inicial** desde un archivo de texto embebido, solo si la tabla está vacía (FR-011).

## Modelo de datos

`catalogo_elementos`: PK `(tipo, codigo)`; `descripcion` (3–200); `presentacion` (≤ 100) y
`concentracion` (≤ 60), obligatorias solo en medicamentos; `unidad` (≤ 30) y `valores_referencia`
(≤ 200), opcionales solo en exámenes; `activo`; `texto_busqueda`; `version` (concurrencia optimista).

`ElementoCatalogo.Codigo`: se normaliza a mayúsculas y sin espacios en los extremos. CIE-10:
`^[A-Z][0-9]{2}(\.[0-9A-Z]{1,2})?$`. Otros: `^[A-Z0-9-]{2,20}$`.

## Contrato REST (`/api/v1/catalogos/{tipo}`, con tipo `cie10`, `medicamentos` o `examenes`)

| Método y ruta | Permiso | Respuestas |
|---|---|---|
| `GET /` con `busqueda`, `incluirInactivos`, `pagina`, `tamano` | Sesión; `incluirInactivos` solo tiene efecto con `catalogos.gestionar` | 200, 400, 401 |
| `POST /` | `catalogos.gestionar` | 201, 400, 403, 409, 422 |
| `PUT /{codigo}` | `catalogos.gestionar` | 200, 403, 404, 409, 422 |
| `POST /{codigo}/desactivar` y `/reactivar` | `catalogos.gestionar` | 204, 403, 404 |

## Contrato para otros módulos

```csharp
public interface IServicioCatalogos
{
    /// Devuelve el elemento si existe y está activo; si no, null.
    Task<ElementoCatalogoPublico?> ObtenerActivoAsync(TipoCatalogoPublico tipo, string codigo, CancellationToken ct = default);
}
```

## Verificación de la constitución

| Principio | Cómo se cumple | Estado |
|---|---|---|
| I, II | Clean Architecture; los demás módulos solo ven `IServicioCatalogos` | ✅ |
| III | `/api/v1`, JWT, permiso por operación, 403 registrado | ✅ |
| IV | Redis como caché con Decorator, nunca fuente de verdad | ✅ |
| VI | `ConnectionStrings__Redis` solo en variables de entorno | ✅ |
| IX | Catálogos estándar, sin datos de pacientes | ✅ |
| X | Dominio, casos de uso, API e integración, incluida la caída de Redis | ✅ |
| XII | Las dos contradicciones quedan resueltas en `docs/` en esta misma rama | ✅ |
