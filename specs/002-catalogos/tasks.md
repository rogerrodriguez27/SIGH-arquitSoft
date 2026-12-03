# Tareas: Catálogos clínicos

**Entrada**: [spec.md](./spec.md) y [plan.md](./plan.md). Se usan las abreviaturas de rutas de
[tasks.md de la spec 001](../001-admin-auth-rbac/tasks.md). Las pruebas acompañan a cada historia.

## Fase 1: Base

- [X] T001 Corregir `docs/` (adaptador `CatalogoCie10Administracion`) y agregar `catalogos.gestionar` a la matriz de la spec 001 y a `Dom/Permisos/CodigoPermiso.cs` y `Dom/Permisos/MatrizPermisos.cs`, con sus pruebas
- [X] T002 Crear `ICacheCompartida`, `CacheRedis` y `ClavesCache` en `Comp/Cache/`, y el servicio `redis` en `tecnologia/docker-compose.yml` y `.env.example`

## Fase 2: Historia 1 — Gestionar los catálogos (P1)

- [X] T003 [P] [US1] Pruebas de `ElementoCatalogo` (plan.md, Modelo de datos) en `TDom/Catalogos/ElementoCatalogoTests.cs`
- [X] T004 [US1] Crear `ElementoCatalogo`, `TipoCatalogo` e `IRepositorioCatalogos` en `Dom/Catalogos/` y `Dom/Contratos/`
- [X] T005 [US1] Casos de uso de gestión en `Apl/Catalogos/`, con evento de seguridad e invalidación de caché, y sus pruebas en `TApl/Catalogos/`
- [X] T006 [US1] Persistencia EF Core, doble en memoria, migración y carga inicial en `Inf/Persistencia/` e `Inf/Catalogos/`

## Fase 3: Historia 2 — Buscar (P1)

- [X] T007 [US2] Caso de uso `BuscarCatalogo` en `Apl/Catalogos/` y `CatalogosController` en `AdmApi/Controladores/`, con pruebas en `TApi/Catalogos/`
- [X] T008 [US2] Pantalla de catálogos en `front/src/pages/Catalogos.tsx`, con su prueba

## Fase 4: Historia 3 — Servicio para otros módulos (P1)

- [X] T009 [US3] `IServicioCatalogos` en `Apl/Publico/` y su implementación, con pruebas
- [X] T010 [US3] Pruebas de integración con PostgreSQL y Redis reales, incluida la caída de Redis, en `TInt/Catalogos/`

## Fase 5: Cierre

- [X] T011 Ejecutar todas las pruebas y validar con Docker Compose
