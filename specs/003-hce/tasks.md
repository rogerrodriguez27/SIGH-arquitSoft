# Tareas: Historias Clínicas Electrónicas

**Entrada**: [spec.md](./spec.md) y [plan.md](./plan.md). Rutas bajo `tecnologia/backend/src/Modulos/Hce/`,
salvo que se indique otra.

## Fase 1: Base

- [ ] T001 Crear `src/Compartido/Sigh.Compartido.Persistencia` con `ContextoModulo`, pasar `AdministracionDbContext` a esa base y documentarlo en `docs/03`
- [ ] T002 Crear los cuatro proyectos del módulo y los de pruebas, con sus referencias, en `Sigh.slnx`

## Fase 2: Historias 1 y 3 — Atenciones, recetas y órdenes (P1)

- [ ] T003 [US1] Pruebas de RN-01 a RN-05 en `tests/Sigh.Hce.Dominio.Tests/`
- [ ] T004 [US1] Entidades y puertos en `Sigh.Hce.Dominio/`
- [ ] T005 [US1] Casos de uso `RegistrarAtencion`, `AgregarNotaCorreccion` y `AgregarAntecedente` en `Sigh.Hce.Aplicacion/`, con pruebas
- [ ] T006 [US3] Casos de uso `EmitirReceta` y `SolicitarExamenes` en `Sigh.Hce.Aplicacion/`, con pruebas
- [ ] T007 [US1] `HceDbContext`, repositorios, migración con triggers, adaptadores y decoradores en `Sigh.Hce.Infraestructura/`

## Fase 3: Historia 2 — Consulta (P1)

- [ ] T008 [US2] `ConsultarHistoria`, controladores y registro de rechazos en `Sigh.Hce.Aplicacion/` y `Sigh.Hce.Api/`, con pruebas en `tests/Sigh.Api.Tests/Hce/`
- [ ] T009 [US2] Pantalla de historia clínica y atención en `tecnologia/frontend/src/pages/`, con pruebas

## Fase 4: Historia 4 — Fachada (P1)

- [ ] T010 [US4] `IHceFachada` y `HceFachada` en `Sigh.Hce.Aplicacion/Fachada/`, con pruebas
- [ ] T011 [US4] Pruebas con PostgreSQL real: inmutabilidad (EQ-05), transacción con la bitácora y concurrencia, en `tests/Sigh.Hce.Integracion.Tests/`

## Fase 5: Cierre

- [ ] T012 Ejecutar todas las pruebas y validar con Docker Compose
