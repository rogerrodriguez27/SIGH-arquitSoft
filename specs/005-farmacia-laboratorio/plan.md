# Plan de implementación: Farmacia y Laboratorio

**Rama**: `005-farmacia-laboratorio` | **Fecha**: 2026-12-02 | **Spec**: [spec.md](./spec.md)

## Decisiones

- **D1.** Dos módulos (constitución): `Farmacia` (cuatro capas, esquema `farmacia`) y `Laboratorio`
  (aplicación y API; sin dominio ni tablas propias, porque delega en `IHceFachada`).
- **D2. Eventos (ADR-014, Observer):** `Sigh.Compartido.Eventos` define `IEventoDominio`,
  `IManejadorEvento<T>` e `IPublicadorEventos`. Se publican dentro de la transacción de la operación: así la
  spec 006 guarda el aviso en la bandeja junto con el registro clínico y envía el push después, en segundo plano.
- **D3. Dueño de cada evento:** Admisión `PacientePrioridadUno`; HCE `RecetaEmitida` y `OrdenLaboratorioEmitida`;
  Laboratorio `ResultadoLaboratorioRegistrado`; Farmacia `StockBajo` y `MedicamentoPorVencer`.
- **D4. Concurrencia:** columna `version` en los lotes; el conflicto revierte toda la dispensación.
- **D5. Vencimientos:** `RevisionVencimientos` (BackgroundService) revisa al arrancar y cada 6 horas, y avisa
  una sola vez por lote.

## Contrato REST

| Método y ruta | Permiso |
|---|---|
| `GET /api/v1/farmacia/inventario` | `farmacia.inventario` |
| `POST /api/v1/farmacia/inventario/lotes` | `farmacia.inventario` |
| `PUT /api/v1/farmacia/inventario/{codigo}/stock-minimo` | `farmacia.inventario` |
| `GET /api/v1/farmacia/recetas` y `GET /api/v1/farmacia/recetas/{id}` | `farmacia.dispensar` |
| `POST /api/v1/farmacia/recetas/{id}/dispensar` | `farmacia.dispensar` |
| `GET /api/v1/laboratorio/ordenes` y `GET /api/v1/laboratorio/ordenes/{id}` | `laboratorio.resultados` |
| `POST /api/v1/laboratorio/ordenes/{id}/resultados` | `laboratorio.resultados` |

## Verificación de la constitución

| Principio | Cómo se cumple | Estado |
|---|---|---|
| I, II | Clean Architecture; HCE y Admisión solo por sus fachadas | ✅ |
| IV | Catálogo de medicamentos con decorador de caché | ✅ |
| VIII | Eventos de dominio sin datos clínicos | ✅ |
| IX, X | Datos ficticios; pruebas por capa y con PostgreSQL real | ✅ |
