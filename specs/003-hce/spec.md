# Especificación de funcionalidad: Historias Clínicas Electrónicas (núcleo)

**Rama de la funcionalidad**: `003-hce` | **Creada**: 2026-12-02 | **Estado**: Lista para planificar

**Trazabilidad**: HU04, HU05, HU06, HU07 · RF07 a RF11 · RN-01 a RN-06 · RC01, RC15, RC16, RC17 ·
ADR-006, ADR-008 · EQ-01, EQ-04, EQ-05 · Constitución v1.0.1, principios I a VI, IX y X.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia de usuario 1 - Registrar y firmar una atención (Prioridad: P1)

El médico registra la evolución, los diagnósticos CIE-10 y el tratamiento, y firma la atención (HU05).

**Por qué esta prioridad**: es el corazón del sistema (RC01).

**Prueba independiente**: con una historia ficticia abierta, registrar una atención y comprobar que
queda firmada y que no puede modificarse.

1. **Dada** una historia existente, **cuando** un médico registra evolución, tratamiento y al menos un
   diagnóstico CIE-10 válido, **entonces** la atención queda firmada y registrada en la bitácora.
2. **Dado** un paciente sin historia, **cuando** se intenta registrar, **entonces** se rechaza (RN-01).
3. **Dada** una atención sin diagnóstico o con un código no válido, **cuando** se registra,
   **entonces** no se guarda nada (RN-02).
4. **Dado** un usuario que no es médico, **cuando** lo intenta, **entonces** se rechaza y el intento
   queda en la bitácora (RN-03, RN-06).
5. **Dada** una atención firmada, **cuando** cualquiera intenta modificarla o eliminarla por cualquier
   vía, **entonces** se rechaza y el original queda intacto (RN-04, EQ-05).
6. **Dado** un error en una atención firmada, **cuando** un médico agrega una nota de corrección,
   **entonces** queda vinculada, con autor y fecha, y el original no cambia (RN-05).

### Historia de usuario 2 - Consultar la historia completa (Prioridad: P1)

El médico ve antecedentes, atenciones, diagnósticos, recetas, órdenes y resultados en orden
cronológico (HU04, RF07).

**Prueba independiente**: con una historia con varias atenciones, consultarla y comprobar su orden y la
entrada en la bitácora.

1. **Dado** un médico, **cuando** consulta, **entonces** obtiene la historia completa, de lo más
   reciente a lo más antiguo, y la consulta queda en la bitácora.
2. **Dado** un farmacéutico, **cuando** lo intenta, **entonces** se rechaza sin exponer información y
   queda en la bitácora como denegado (EQ-04).
3. **Dado** un médico, **cuando** agrega un antecedente, **entonces** queda en la historia con autor y
   fecha, y no puede modificarse.

### Historia de usuario 3 - Emitir recetas y pedir exámenes (Prioridad: P1)

Desde una atención, el médico emite una receta (HU06) y solicita exámenes (HU07).

**Prueba independiente**: emitir una receta y una orden, y comprobar que quedan pendientes.

1. **Dada** una atención del médico, **cuando** emite una receta con medicamentos activos del catálogo,
   dosis, frecuencia, duración y cantidad, **entonces** queda pendiente de dispensar.
2. **Dada** una atención del médico, **cuando** solicita exámenes activos del catálogo, **entonces** la
   orden queda pendiente de resultados.
3. **Dado** un código inexistente o desactivado, **cuando** se usa, **entonces** se rechaza.

### Historia de usuario 4 - Integrar los demás módulos (Prioridad: P1)

Admisión abre historias; Farmacia lee y atiende recetas; Laboratorio lee órdenes y vincula resultados,
siempre mediante la fachada de la HCE.

1. **Dado** un paciente nuevo, **cuando** Admisión abre su historia, **entonces** recibe un número único;
   si ya existía, recibe el mismo.
2. **Dada** una receta pendiente, **cuando** Farmacia la marca dispensada, **entonces** no puede
   dispensarse otra vez.
3. **Dada** una orden pendiente, **cuando** Laboratorio vincula los resultados, **entonces** aparecen en
   la historia.

### Casos límite

- Si la bitácora no puede guardarse, la atención tampoco se guarda (FR-022 de la spec 001).
- Dos farmacéuticos atienden la misma receta a la vez: solo uno lo logra.
- Diagnósticos, medicamentos o exámenes repetidos en la misma petición: se rechazan.

## Requisitos *(obligatorio)*

- **FR-001**: Cada paciente DEBE tener como máximo una historia, con número único `HC-00000001`.
- **FR-002**: Solo un médico DEBE poder registrar atenciones, y solo su autor firmarlas (RN-03).
- **FR-003**: Una atención DEBE firmarse solo con uno o más diagnósticos CIE-10 activos (RN-02), y
  guarda la descripción vigente al firmar.
- **FR-004**: Atenciones firmadas, diagnósticos, notas, antecedentes, recetas emitidas y resultados NO
  DEBEN poder modificarse ni eliminarse, tampoco con SQL directo (RN-04, ADR-008).
- **FR-005**: Las correcciones DEBEN ser notas vinculadas, con autor y fecha (RN-05).
- **FR-006**: Todo acceso, permitido o denegado, DEBE quedar en la bitácora (RN-06).
- **FR-007**: Las recetas y órdenes DEBEN pertenecer a una atención y emitirlas el médico autor.
- **FR-008**: Los códigos DEBEN validarse con los catálogos, con caché y sin depender de ella.
- **FR-009**: La HCE DEBE ofrecer a los demás módulos solo lo que necesitan; Farmacia no recibe la
  evolución ni los diagnósticos.

### Entidades clave

Historia clínica, Antecedente, Atención, Diagnóstico, Nota de corrección, Receta (con sus ítems) y
Orden de examen (con sus exámenes y resultados).

## Criterios de éxito *(obligatorio)*

- **SC-001**: El 100 % de los intentos de modificar o eliminar registros firmados es rechazado (EQ-05).
- **SC-002**: El 100 % de los accesos, permitidos y denegados, queda en la bitácora (EQ-04).
- **SC-003**: El 95 % de las consultas y registros responde en 2 s o menos con 100 usuarios (EQ-01).
- **SC-004**: Un médico registra una atención completa en menos de 3 minutos.

## Supuestos

- El flujo de `docs/03` registra y firma en una sola operación; no hay borradores guardados.
- Los datos de identificación del paciente son de Admisión; la HCE guarda solo su identificador.
- Los datos personales y clínicos de pruebas y demostraciones son ficticios (RC14).
