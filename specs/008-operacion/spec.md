# Especificación de funcionalidad: Operación y despliegue

**Rama**: `008-operacion` | **Creada**: 2026-12-02 | **Estado**: Lista para planificar

**Trazabilidad**: RC05, RC06, RC09, RC18 · AC03, AC04, AC06, AC07 · ADR-010, ADR-012 · EQ-03, EQ-04, EQ-07,
EQ-08, EQ-11 · Constitución v1.0.1, principios III, VI y XI.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia de usuario 1 - Monitoreo (Prioridad: P1)

1. **Dado** un servicio caído o lento, **cuando** se abre el panel, **entonces** la falla se ve en 2 minutos o
   menos y sus logs se pueden consultar (EQ-08).

### Historia de usuario 2 - Backups y restauración (Prioridad: P1)

1. **Dada** la base transaccional, **entonces** se copia completa cada día y sus cambios cada 5 minutos como
   máximo, con retención.
2. **Dada** su pérdida total, **cuando** se sigue el procedimiento, **entonces** se recupera con una pérdida máxima
   de 15 minutos y en 4 horas o menos (EQ-07).

### Historia de usuario 3 - Despliegue en AWS (Prioridad: P1)

1. **Dada** una cuenta de AWS, **cuando** se crea la pila y se completa `.env`, **entonces** el sistema queda
   accesible por una URL pública con HTTPS.
2. **Dado** un tercero en Internet, **entonces** solo alcanza los puertos 80 y 443; las bases, Redis, Prometheus y
   los endpoints internos no son accesibles.

## Requisitos *(obligatorio)*

- **FR-001**: TLS DEBE ser obligatorio; HTTP solo redirige.
- **FR-002**: El proxy NO DEBE exponer `/interno` ni `/metrics`.
- **FR-003**: Las copias DEBEN ir a S3 cifradas, en un bucket privado, con un rol de la instancia y sin claves guardadas.
- **FR-004**: La infraestructura DEBE poder recrearse desde el repositorio.
- **FR-005**: Los intentos repetidos de inicio de sesión fallidos desde una dirección DEBEN bloquearse (Fail2ban).
- **FR-006**: Las métricas y los logs NO DEBEN contener datos clínicos ni personales.

## Criterios de éxito *(obligatorio)*

- **SC-001**: Una caída provocada se ve en el panel en 2 minutos o menos.
- **SC-002**: El simulacro de restauración recupera los datos con RPO <= 15 min y RTO <= 4 h.

## Supuestos

- Una instancia EC2 (ADR-010). El datamart no se copia: se reconstruye con el ETL.
- Sin dominio propio se usa un nombre de sslip.io, que permite un certificado válido y gratuito.
