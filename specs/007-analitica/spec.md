# Especificación de funcionalidad: Analítica, reportes y alerta epidemiológica

**Rama**: `007-analitica` | **Creada**: 2026-12-02 | **Estado**: Lista para planificar

**Trazabilidad**: HU11, HU12, HU13 · RF16 a RF20 · RC06, RC08, RC14, RC15 · ADR-004, ADR-005, ADR-011 ·
EQ-06, EQ-09 · Constitución v1.0.1, principios I a III, VI, VIII a X.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia de usuario 1 - Datamart y reportes (Prioridad: P1)

1. **Dadas** las operaciones del hospital, **cuando** se ejecuta el ETL, **entonces** el datamart tiene los casos
   por diagnóstico, zona y fecha, sin ningún dato que identifique a un paciente (RF17).
2. **Dado** el epidemiólogo, **cuando** consulta los casos por periodo, **entonces** los ve agrupados por
   diagnóstico, zona y periodo, y puede exportarlos (RF16).
3. **Dado** un ETL que falla, **entonces** el datamart conserva la última carga completa.

### Historia de usuario 2 - Alerta temprana (Prioridad: P1)

1. **Dado** un aumento inusual de un diagnóstico en un distrito frente a su historia, **cuando** se ejecuta el
   análisis, **entonces** se registra una alerta y se avisa al epidemiólogo (RF18, RF19).
2. **Dada** la misma situación en otra ejecución de la misma semana, **entonces** no se duplica.
3. **Dado** el epidemiólogo, **cuando** revisa una alerta, **entonces** registra si está en revisión, descartada o
   confirmada, con un comentario, y se conserva el historial.

### Historia de usuario 3 - Dashboards (Prioridad: P2)

1. **Dado** un directivo, **cuando** abre Metabase, **entonces** ve indicadores de atención, diagnósticos y uso de
   recursos, con navegación por detalle (RF20).

### Casos límite

- El proceso de alerta apagado no afecta al resto del sistema (EQ-09).
- La API sin datamart responde un error controlado en los reportes y lo demás sigue funcionando.
- Si la API no responde al aviso, la alerta queda registrada y se avisa en la siguiente ejecución.

## Requisitos *(obligatorio)*

- **FR-001**: El datamart DEBE estar en una instancia de PostgreSQL separada (ADR-004).
- **FR-002**: El ETL DEBE leer solo las columnas que necesita; NUNCA nombres, documentos ni texto clínico.
- **FR-003**: La API y Metabase DEBEN usar un usuario de solo lectura en el datamart.
- **FR-004**: Cada carga DEBE ser una transacción y poder repetirse sin duplicar datos.
- **FR-005**: La alerta DEBE comparar los últimos 7 días con las 8 semanas anteriores.
- **FR-006**: Las revisiones de alertas NO DEBEN modificarse: cada cambio es un registro nuevo.

## Criterios de éxito *(obligatorio)*

- **SC-001**: Las operaciones clínicas mantienen su tiempo de respuesta durante el ETL (EQ-06).
- **SC-002**: Un brote simulado genera exactamente una alerta. Con actividad normal, las falsas alarmas no superan
  el 1,5 % por cada diagnóstico y distrito a la semana; por eso toda alerta la revisa una persona (RF19).

## Supuestos

- `docs/` define a Reportes como solo lectura sobre `sigh_olap`. Las revisiones se guardan en el esquema
  `reportes` de `sigh_oltp`, del que el módulo es dueño.
- La zona geográfica es el distrito del paciente.
