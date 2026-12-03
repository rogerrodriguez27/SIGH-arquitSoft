# Especificación de funcionalidad: Admisión y Triaje

**Rama**: `004-admision-triaje` | **Creada**: 2026-12-02 | **Estado**: Lista para planificar

**Trazabilidad**: HU01, HU02, HU03 · RF01 a RF06 · RC13, RC14, RC15, RC18 · ADR-009, ADR-012 · EQ-01,
EQ-03, EQ-09 · Constitución v1.0.1, principios I a III, VI, VII, IX y X.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia de usuario 1 - Registrar pacientes (Prioridad: P1)

El personal de admisión registra a un paciente validando su DNI, o de forma manual (HU01).

**Prueba independiente**: registrar un paciente ficticio con el servicio de identidad simulado, y otro
con el servicio caído.

1. **Dado** un DNI ya registrado, **cuando** se consulta, **entonces** se muestra el paciente existente
   y no se llama al servicio externo.
2. **Dado** un DNI nuevo, **cuando** el servicio lo encuentra, **entonces** el paciente se registra con
   los nombres oficiales y la identidad verificada.
3. **Dado** el servicio caído, sin cuota o sin token, **cuando** se consulta, **entonces** se informa en
   5 s o menos y se ofrece el registro manual, con la identidad sin verificar.
4. **Dado** un paciente extranjero o no identificado, **cuando** se registra, **entonces** no se exige DNI.
5. **Dado** un paciente nuevo, **cuando** se registra, **entonces** se abre su historia clínica.

### Historia de usuario 2 - Buscar e ingresar (Prioridad: P1)

1. **Dado** un paciente, **cuando** se busca por documento, nombres y apellidos o número de historia,
   **entonces** aparece.
2. **Dado** un paciente, **cuando** se registra su ingreso a consulta externa o emergencia, **entonces**
   queda pendiente de triaje y en la bitácora. No puede tener dos ingresos abiertos.
3. **Dado** un paciente que se va sin atenderse, **cuando** se marca como retirado, **entonces** sale de la lista.

### Historia de usuario 3 - Triaje y cola de atención (Prioridad: P1)

1. **Dado** un ingreso pendiente, **cuando** el enfermero registra signos vitales, motivo y prioridad
   I a IV, **entonces** entra en la cola y el triaje no puede modificarse.
2. **Dada** la cola, **cuando** se consulta, **entonces** se ordena por prioridad y después por llegada.
3. **Dado** un médico, **cuando** atiende a un paciente de la cola, **entonces** sale de ella y se abre
   su historia, con los datos del triaje.

### Casos límite

- Dos médicos atienden al mismo paciente de la cola a la vez: solo uno lo logra.
- El servicio responde con un formato inesperado: se trata como no disponible.
- Dos registros simultáneos del mismo documento: queda uno solo.

## Requisitos *(obligatorio)*

- **FR-001**: Antes de consultar el servicio de identidad se DEBE buscar al paciente en el sistema.
- **FR-002**: La identidad verificada la DEBE decidir el servidor con la respuesta del servicio, nunca el cliente.
- **FR-003**: El 100 % de las admisiones DEBE poder completarse sin el servicio externo (EQ-03).
- **FR-004**: No DEBE haber dos pacientes con el mismo tipo y número de documento.
- **FR-005**: El registro del paciente y la apertura de su historia DEBEN confirmarse juntos.
- **FR-006**: El paciente DEBE tener distrito de procedencia, sexo y, si se conoce, fecha de nacimiento
  (RF16 agrupa por zona geográfica).
- **FR-007**: El triaje DEBE tener motivo, prioridad y al menos un signo vital dentro de rangos posibles.
- **FR-008**: El ingreso, el triaje y la consulta del triaje DEBEN quedar en la bitácora (RN-06).
- **FR-009**: El DNI NO DEBE viajar en la URL ni quedar en los logs.

### Entidades clave

Paciente, Ingreso y Triaje.

## Criterios de éxito *(obligatorio)*

- **SC-001**: El 100 % de las admisiones se completa con el servicio de identidad caído (EQ-03).
- **SC-002**: Cada consulta fallida de identidad termina en 5 s o menos.
- **SC-003**: El 95 % de las búsquedas responde en 2 s o menos (EQ-01).

## Supuestos

- La prioridad la decide el enfermero. Las reglas automáticas (Strategy) son una evolución futura en `docs/03`.
- El médico puede buscar pacientes (EQ-01) y ver la cola. No se crea un permiso nuevo: la búsqueda acepta
  `pacientes.registrar` o `hce.consultar`, y la cola `triaje.registrar` o `hce.consultar`.
- Los datos de las pruebas son ficticios y nunca consumen el plan real de APIPERU.
