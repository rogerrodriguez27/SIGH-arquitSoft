# Sistema Integral de Gestión Hospitalaria (SIGH)

## Nombre
Roger Eduardo Rodriguez Delgadillo

## Descripción
Sistema académico de gestión hospitalaria cuyo módulo núcleo son las **Historias Clínicas Electrónicas (HCE)**, alrededor del cual se articulan admisión y triaje, farmacia, laboratorio, reportes epidemiológicos, explotación analítica (OLAP / BI) y, como valor agregado, un módulo de **alerta epidemiológica temprana**. La identidad de los pacientes se valida con **APIPERU** y los eventos que requieren atención inmediata se avisan con **notificaciones push**.

Es un proyecto individual desarrollado bajo el estándar **Spec-Driven Development (SDD)**: primero se redactan especificaciones detalladas de cada módulo y, a partir de ellas, se genera el código con apoyo de inteligencia artificial (Claude Code).

La arquitectura está diseñada para escalar a nivel empresarial, pero se despliega como prueba de concepto a escala reducida y de bajo costo, sin eliminar ningún módulo funcional ni requisito no funcional.

## Caso de estudio
Hospital regional como referencia funcional. Sistemas HCE de referencia: OpenMRS y OpenEMR.

## Curso
Arquitectura de Software

## Docente
Jaico Quispe, Lizbeth 

## Universidad
Universidad Nacional de San Cristóbal de Huamanga (UNSCH) - Escuela Profesional de Ingeniería de Sistemas

---

## Módulos funcionales
1. **Admisión y Triaje**: registro de pacientes y clasificación de urgencia.
2. **Historias Clínicas Electrónicas (HCE)**: módulo núcleo; registro, consulta y actualización del historial médico con control de acceso por rol.
3. **Farmacia y Laboratorio**: inventario de medicamentos, órdenes y resultados de exámenes vinculados a la HCE.
4. **Reportes Epidemiológicos**: reportes agregados por diagnóstico, zona y periodo.
5. **Explotación OLAP / Business Intelligence**: cubos analíticos y dashboards, separados físicamente de la base transaccional.
6. **Alerta Epidemiológica Temprana (valor agregado)**: proceso automatizado que analiza el datamart OLAP para detectar aumentos inusuales de un diagnóstico en una zona o periodo y notificar al área de epidemiología. Es un módulo independiente y de solo lectura, que no afecta la operación transaccional.
7. **Notificaciones push**: avisos en el navegador del personal ante eventos que requieren atención (paciente con prioridad I, orden y resultado de laboratorio, receta, stock bajo y alerta epidemiológica), sin datos clínicos y con bandeja interna.

## Tecnologías previstas
| Capa | Tecnología |
|---|---|
| Frontend | React (SPA) |
| Backend | C# / .NET – ASP.NET Core (monolito modular con Clean Architecture) |
| Base de datos transaccional (OLTP) | PostgreSQL |
| Caché | Redis |
| ETL | Scripts Python programados (cron) |
| Analítica (OLAP / BI) | PostgreSQL (vistas materializadas / datamart) + Metabase |
| Validación de DNI | APIPERU (API externa con datos de RENIEC) |
| Notificaciones | Web Push estándar (claves VAPID) + Service Worker |
| Seguridad | JWT, TLS, AWS WAF (capa básica), Fail2ban, secretos en variables de entorno |
| Observabilidad | Grafana / Prometheus |
| Contenedores | Docker Compose |
| Nube | AWS (EC2, EBS, S3) |

---

## Configuración de secretos
Las credenciales (token de APIPERU, claves VAPID, etc.) **nunca se suben al repositorio**.
1. Copia `.env.example` con el nombre `.env`.
2. Completa los valores reales en `.env`. Este archivo está en `.gitignore` y solo existe en tu computadora o en el servidor.
3. Antes de cada commit, verifica con `git check-ignore -v .env` que Git lo ignora.

---

## Estructura del repositorio

### 01 - Análisis del sistema
- [Actores](docs/01-analisis-de-sistema/01-actores.md)
- [Historias de usuario](docs/01-analisis-de-sistema/02-historias-del-usuario.md)
- [Requisitos funcionales](docs/01-analisis-de-sistema/03-requisitos-funcionales.md)
- [Atributos de calidad](docs/01-analisis-de-sistema/04-atributos-de-calidad.md)
- [Restricciones](docs/01-analisis-de-sistema/05-restricciones.md)
- [Drivers arquitectónicos](docs/01-analisis-de-sistema/06-driver-arquitectonicos.md)
- [Decisiones arquitectónicas](docs/01-analisis-de-sistema/07-decisiones-arquitectonicas.md)
- [Escenarios de atributos de calidad](docs/01-analisis-de-sistema/08-escenarios-atributos-calidad.md)

### 02 - Arquitectura de software
- [Enfoque arquitectónico](docs/02-arquitectura-software/enfoque-arquitectonico.md)
- [Estilo arquitectónico](docs/02-arquitectura-software/estilo-arquitectonico.md)
- [Arquitectura inicial](docs/02-arquitectura-software/arquitectura-inicial.md)
- [Componentes arquitectónicos](docs/02-arquitectura-software/componentes-arquitectonicos.md)

### 03 - Diseño de software
- [Diseño interno de módulos](docs/03-diseño-de-software/diseño-interno/diseño-interno-de-modulos.md)
- [Patrones de diseño](docs/03-diseño-de-software/diseño-interno/patrones-de-diseño.md)
- [Principios de diseño](docs/03-diseño-de-software/diseño-interno/principios-de-diseño.md)

### 04 - Modelo C4
- [Nivel 1 - Diagrama de contexto](docs/04-modelo-c4/Nivel1-DiagramadeContextodelSistema.md)
- [Nivel 2 - Diagrama de contenedores](docs/04-modelo-c4/Nivel2-DiagramadeContenedores.md)
- [Nivel 3 - Diagrama de componentes](docs/04-modelo-c4/Nivel3-Diagrama-de-Componentes.md)
- [Nivel 4 - Diagrama de código](docs/04-modelo-c4/Nivel4-DiagramadeCodigo.md)

### 05 - Validación y evidencias (Sprint 2)
- [Índice de entregables y actividades del Sprint 2](docs/05-validacion-y-evidencias/README.md)
- [Evidencias de los atributos de calidad](docs/05-validacion-y-evidencias/01-evidencias-atributos-calidad.md)
- [Análisis de la base de datos y estrategia de caché](docs/05-validacion-y-evidencias/02-analisis-base-de-datos-y-cache.md)
- [SOLID, Clean Architecture y patrones en el código](docs/05-validacion-y-evidencias/03-solid-y-patrones-implementados.md)
- [Pruebas automatizadas y cobertura](docs/05-validacion-y-evidencias/04-pruebas-y-cobertura.md)

### Especificaciones SDD
- [001 · Administración: autenticación, usuarios, roles y bitácora](specs/001-admin-auth-rbac/spec.md) ([plan](specs/001-admin-auth-rbac/plan.md), [tareas](specs/001-admin-auth-rbac/tasks.md), [quickstart](specs/001-admin-auth-rbac/quickstart.md))
- [002 · Catálogos clínicos](specs/002-catalogos/spec.md) ([plan](specs/002-catalogos/plan.md), [tareas](specs/002-catalogos/tasks.md))
- [003 · Historias clínicas](specs/003-hce/spec.md) ([plan](specs/003-hce/plan.md), [tareas](specs/003-hce/tasks.md))
- [004 · Admisión y Triaje](specs/004-admision-triaje/spec.md) ([plan](specs/004-admision-triaje/plan.md), [tareas](specs/004-admision-triaje/tasks.md))
- [005 · Farmacia y Laboratorio](specs/005-farmacia-laboratorio/spec.md) ([plan](specs/005-farmacia-laboratorio/plan.md), [tareas](specs/005-farmacia-laboratorio/tasks.md))
- [006 · Notificaciones](specs/006-notificaciones/spec.md) ([plan](specs/006-notificaciones/plan.md), [tareas](specs/006-notificaciones/tasks.md))
- [007 · Analítica, reportes y alerta](specs/007-analitica/spec.md) ([plan](specs/007-analitica/plan.md), [tareas](specs/007-analitica/tasks.md))

### Otras carpetas
- `img/`: diagramas exportados (PNG) y sus fuentes editables en `img/fuentes-svg/`.
- `tecnologia/`: código del sistema (backend .NET, frontend React, `docker-compose.yml` y pruebas de calidad).
- `.github/workflows/`: integración continua con GitHub Actions.

---

## Estado del proyecto
- [x] Estructura del repositorio
- [x] Sprint 1: análisis, arquitectura, diseño y modelo C4
- [x] Correcciones del Sprint 1: validación de DNI con APIPERU, notificaciones push y gestión de secretos
- [x] Sprint 2: especificación SDD e implementación del módulo Administración, API documentada con OpenAPI/Swagger, pruebas con cobertura, CI con GitHub Actions y evidencias de los atributos de calidad
- [ ] Sprints siguientes: catálogos, Admisión y Triaje, HCE y demás módulos
