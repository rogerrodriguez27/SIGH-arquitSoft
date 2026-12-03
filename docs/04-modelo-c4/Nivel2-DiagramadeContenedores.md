# Nivel 2 · Diagrama de contenedores

> **Proyecto:** SIGH – Sistema Integral de Gestión Hospitalaria  
> **Modelo:** C4 · Nivel 2 de 4 · **Versión:** 1.0

---

## 1. Objetivo

Abrir la caja «SIGH» del nivel 1 y mostrar los **contenedores** que la forman: las aplicaciones, procesos y almacenes de datos que se ejecutan por separado, la tecnología de cada uno y cómo se comunican.

| Aspecto | Descripción |
|---|---|
| Pregunta que responde | ¿De qué piezas ejecutables se compone el sistema y con qué tecnología? |
| Audiencia | Arquitectura, desarrollo y operaciones |
| Qué es un contenedor | Algo que se ejecuta o almacena datos de forma independiente: una aplicación web, una API, una base de datos o un proceso programado (no es lo mismo que un contenedor Docker, aunque en el SIGH cada uno se despliega en su propio contenedor Docker) |
| Nivel anterior | `Nivel1-DiagramadeContextodelSistema.md` |
| Siguiente nivel | `Nivel3-Diagrama-de-Componentes.md` |

---

## 2. Diagrama

![Diagrama de contenedores del SIGH](../../img/nivel2-contenedores.png)

> Archivo editable: `img/fuentes-svg/nivel2-contenedores.drawio`
>
> **Cambio del Sprint 3 (v1.2):** la imagen incluye el proxy, las copias de seguridad en AWS S3 y el aviso de la alerta a la API.

---

## 3. Contenedores

| Contenedor | Tecnología | Responsabilidad | Datos que maneja |
|---|---|---|---|
| **Aplicación web** | SPA · React | Interfaz para el personal clínico, el epidemiólogo y el administrador. Se ejecuta en el navegador e incluye un Service Worker que recibe las notificaciones push | Ninguno persistente; solo el estado de la pantalla, el token de sesión y la suscripción push |
| **API SIGH** | C# / .NET – ASP.NET Core | Expone la API REST, aplica las reglas clínicas, la autenticación JWT, la autorización por rol y la auditoría. Es un **monolito modular**: un solo proceso con los módulos Admisión y Triaje, HCE, Farmacia, Laboratorio, Administración, Reportes y Alertas, y Notificaciones, que envía los avisos push en segundo plano | Ninguno propio; usa la base transaccional, la caché y el datamart |
| **Base transaccional** | PostgreSQL (`sigh_oltp`) | Almacena de forma permanente la operación clínica diaria | Pacientes, historias clínicas, atenciones, recetas, inventario, exámenes, usuarios, bitácora de accesos, suscripciones push y bandeja de notificaciones |
| **Caché** | Redis | Guarda en memoria los catálogos y datos más consultados para responder más rápido | Copia temporal de catálogos CIE-10, medicamentos y exámenes |
| **ETL** | Python + cron | Extrae periódicamente los datos de la base transaccional, los transforma y los carga en el datamart | Ninguno propio; datos en tránsito |
| **Datamart analítico** | PostgreSQL (`sigh_olap`) | Almacena la información agregada para el análisis, separada físicamente de la operación clínica | Hechos y dimensiones (diagnóstico, zona, periodo) y alertas epidemiológicas |
| **Alerta epidemiológica** | Python + cron | Analiza el datamart para detectar aumentos inusuales de diagnósticos y registra las alertas | Ninguno propio; lee y escribe en el datamart |
| **Metabase** | Metabase (BI) | Muestra dashboards e indicadores para directivos y epidemiología | Ninguno propio; consulta el datamart |
| **Monitoreo** | Prometheus + Grafana (con Loki y Alloy para los logs, y blackbox y node-exporter) | Recolecta métricas y logs de los contenedores para detectar fallas | Métricas y logs técnicos |
| **Copias de seguridad** | pgBackRest | Copia la base transaccional a S3: completa cada día y su WAL de forma continua | Copias cifradas de `sigh_oltp` |
| **Proxy** | Caddy | Único punto de entrada: TLS automático y reparto entre la web, la API, Metabase y Grafana | Certificados y log de acceso |

---

## 4. Relaciones

| Origen | Destino | Descripción | Protocolo |
|---|---|---|---|
| Personal clínico, Epidemiólogo, Administrador | Aplicación web | Usan la aplicación desde el navegador | HTTPS |
| Directivo (y Epidemiólogo) | Metabase | Consultan dashboards e indicadores | HTTPS |
| Aplicación web | API SIGH | Llama a la API con el token JWT | HTTPS/JSON |
| API SIGH | Base transaccional | Lee y escribe la información clínica | SQL sobre TCP (5432) |
| API SIGH | Caché | Lee y escribe catálogos en memoria | TCP |
| API SIGH | Datamart analítico | Consulta reportes y alertas (solo lectura) | SQL sobre TCP |
| API SIGH | Servicio APIPERU | Valida el DNI de los pacientes | HTTPS/JSON + token |
| API SIGH | Servicio Web Push | Envía las notificaciones push | HTTPS + VAPID |
| Alerta epidemiológica | API SIGH | Avisa las nuevas alertas para notificarlas (endpoint interno) | HTTP en la red interna de Docker |
| ETL | Base transaccional | Extrae los datos del periodo | SQL sobre TCP |
| ETL | Datamart analítico | Carga los datos transformados | SQL sobre TCP |
| Alerta epidemiológica | Datamart analítico | Lee los datos agregados y registra las alertas | SQL sobre TCP |
| Metabase | Datamart analítico | Consulta los datos para los dashboards | SQL sobre TCP |
| Monitoreo | API SIGH y demás contenedores | Recolecta métricas | HTTP |
| Proxy | Aplicación web, API SIGH, Metabase y Monitoreo | Entrega las peticiones del navegador | HTTP en la red interna de Docker |
| Copias de seguridad | Base transaccional y AWS S3 | Copia y restaura `sigh_oltp` | Archivos y HTTPS (rol de la instancia) |

---

## Diagrama de despliegue (Sprint 3)

Cómo quedan los contenedores en AWS. La imagen de la sección 2 es la vista lógica; este diagrama es la vista física.

```mermaid
flowchart TB
    U["Navegador del personal<br/>(SPA + Service Worker)"]
    subgraph AWS["AWS"]
        subgraph EC2["EC2 m7i-flex.large · Ubuntu 24.04 · Security Group 80/443 · Fail2ban"]
            subgraph D["Docker Compose (red interna)"]
                CADDY["caddy<br/>TLS y proxy"]
                WEB["web<br/>nginx + React"]
                API["api<br/>ASP.NET Core 10"]
                REDIS[("redis")]
                OLTP[("postgres<br/>sigh_oltp")]
                COP["copias<br/>pgBackRest"]
                ETL["etl<br/>Python + cron"]
                ALE["alerta<br/>Python + cron"]
                OLAP[("olap<br/>sigh_olap")]
                MB["metabase"]
                MON["prometheus · loki · alloy<br/>blackbox · node-exporter"]
                GRA["grafana"]
            end
        end
        S3[("S3<br/>copias cifradas")]
    end
    PERU["APIPERU"]
    PUSH["Servicio Web Push"]

    U -->|HTTPS| CADDY
    CADDY --> WEB & API & MB & GRA
    API --> OLTP & REDIS
    API -->|solo lectura| OLAP
    API -->|HTTPS + token| PERU
    API -->|HTTPS + VAPID| PUSH
    PUSH -.-> U
    ETL -->|lee columnas permitidas| OLTP
    ETL -->|carga| OLAP
    ALE --> OLAP
    ALE -->|endpoint interno| API
    MB -->|solo lectura| OLAP
    OLTP --- COP
    COP -->|rol de la instancia| S3
    MON -->|métricas y logs| API
    GRA --> MON
```

---

## 5. Decisiones arquitectónicas reflejadas

| Decisión | Alternativa descartada | Motivo |
|---|---|---|
| Un único contenedor de backend (monolito modular) | Microservicios | Desarrollo individual y bajo presupuesto; los módulos permiten separar servicios en el futuro (ADR-001) |
| Frontend separado del backend (SPA en React + API REST) | Páginas generadas en el servidor | El frontend y el backend evolucionan y se despliegan de forma independiente (ADR-003) |
| Base transaccional y datamart separados | Ejecutar reportes sobre la base transaccional | Las cargas analíticas no deben afectar la operación clínica (ADR-004, AC05) |
| Alerta epidemiológica como proceso independiente | Implementarla dentro de la API | Si falla o se desactiva, la operación clínica no se afecta (ADR-005) |
| Redis como caché de catálogos | Consultar siempre la base de datos | Los catálogos se consultan en casi todas las operaciones clínicas (ADR-006) |
| Metabase como herramienta de BI | Power BI o Apache Superset | Gratuito, liviano y fácil de configurar para una sola persona (ADR-011) |
| Solo la API se comunica con APIPERU | Llamar a APIPERU desde el navegador | El token quedaría expuesto en el navegador; en el servidor se guarda como variable de entorno (ADR-012) |
| Web Push estándar con envío desde el backend | Firebase Cloud Messaging o solo WebSockets | Gratuito, sin proveedor externo y avisa aunque la aplicación esté cerrada (ADR-013) |

---

## 6. Seguridad entre contenedores

| Comunicación | Medida |
|---|---|
| Navegador → Aplicación web, API y Metabase | Tráfico cifrado con HTTPS (TLS obligatorio) |
| Aplicación web → API | Autenticación con token JWT en cada petición y autorización por rol |
| API → Base transaccional, caché y datamart | Acceso solo desde la red interna de Docker; credenciales en variables de entorno |
| Metabase y procesos analíticos → Datamart | Usuario de base de datos con permisos limitados al datamart; sin acceso a la base transaccional, excepto el ETL en modo lectura |
| API → Servicio APIPERU | Token en la variable de entorno `ApiPeru__Token`, nunca en el repositorio ni en el navegador (ADR-012) |
| API → Servicio Web Push | Mensajes firmados con las claves VAPID (secretos) y sin datos clínicos (RC19) |
| Acceso externo a la instancia EC2 | Security Groups y Fail2ban como IDS ligero. AWS WAF en capa básica es opcional: exige CloudFront o un balanceador delante de la instancia ([despliegue](../06-despliegue-y-operacion/01-despliegue-aws.md#4-seguridad-del-despliegue)) |

---
