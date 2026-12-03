# Especificación de funcionalidad: Notificaciones push

**Rama**: `006-notificaciones` | **Creada**: 2026-12-02 | **Estado**: Lista para planificar

**Trazabilidad**: HU17, HU18 · RF25 a RF27 · RC15, RC18 a RC20 · ADR-012 a ADR-014 · EQ-10 ·
Constitución v1.0.1, principios I a III, VI, VIII, IX y X.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia de usuario 1 - Recibir avisos (Prioridad: P1)

1. **Dado** un evento de RF25, **cuando** se confirma la operación que lo originó, **entonces** el aviso queda
   en la bandeja de sus destinatarios y se envía por push en segundo plano.
2. **Dado** el servicio push caído, **cuando** ocurre un evento, **entonces** la operación clínica no falla ni se
   demora, y el aviso está en la bandeja.
3. **Dada** una operación que se revierte, **entonces** no queda ningún aviso.

| Evento | Destinatario | Enlace |
|---|---|---|
| Paciente con prioridad I en triaje | Médicos | `/cola` |
| Nueva orden de laboratorio | Personal de laboratorio | `/laboratorio` |
| Resultado de laboratorio registrado | Médico tratante | Historia del paciente |
| Receta emitida | Farmacéuticos | `/recetas` |
| Stock bajo o medicamento por vencer | Farmacéuticos | `/inventario` |
| Nueva alerta epidemiológica | Epidemiólogos | `/alertas` |

### Historia de usuario 2 - Gestionar mis notificaciones (Prioridad: P1)

1. **Dado** un usuario, **cuando** activa las notificaciones y da permiso en su navegador, **entonces** recibe
   solo las de su rol; puede desactivarlas cuando quiera.
2. **Dado** un usuario, **cuando** abre su bandeja, **entonces** ve sus avisos, los abre y quedan como leídos.
3. **Dado** un usuario desactivado o que perdió el rol, **entonces** deja de recibir avisos.

### Casos límite

- La suscripción venció o el navegador la anuló: se elimina sola.
- Sin claves VAPID, la bandeja funciona igual y no se ofrece activar el push.
- Varias instancias de la API: cada aviso se envía una sola vez.

## Requisitos *(obligatorio)*

- **FR-001**: El aviso NO DEBE llevar datos clínicos ni personales: solo el tipo de evento y un enlace interno.
- **FR-002**: El aviso DEBE guardarse en la misma transacción que el evento; el push DEBE ir aparte.
- **FR-003**: Una suscripción solo DEBE aceptar direcciones HTTPS de servicios push conocidos, para que la API
  no pueda usarse para llamar a otros servidores.
- **FR-004**: El endpoint interno de la alerta DEBE exigir un token propio.
- **FR-005**: Las claves VAPID y el token interno DEBEN leerse solo de variables de entorno.

## Criterios de éxito *(obligatorio)*

- **SC-001**: El 95 % de los avisos llega al servicio push en 10 s o menos.
- **SC-002**: El 100 % de los avisos queda en la bandeja y el 0 % de las operaciones falla por el push.

## Supuestos

- "Médico de emergencia" es el rol Médico: la matriz no distingue especialidades.
- La bandeja muestra los últimos 30 días.
