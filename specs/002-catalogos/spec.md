# Especificación de funcionalidad: Catálogos clínicos (CIE-10, medicamentos y exámenes)

**Rama de la funcionalidad**: `002-catalogos`

**Creada**: 2026-12-02

**Estado**: Lista para planificar

**Entrada**: Descripción del usuario: "Terminar el SIGH con todo lo definido en la arquitectura". Esta
funcionalidad cubre HU15 y RF23, que la spec 001 dejó para después.

**Trazabilidad**: HU15 · RF23 · RC14, RC17 · RN-02 · ADR-006 · AC01 · EQ-01, EQ-04 · Constitución
v1.0.1, principios II, III, IV, IX, X y XII.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia de usuario 1 - Gestionar los catálogos (Prioridad: P1)

El administrador registra, edita, desactiva y reactiva diagnósticos CIE-10, medicamentos y exámenes
de laboratorio, para mantener estandarizada la información clínica (HU15, RF23).

**Por qué esta prioridad**: sin catálogos no se puede firmar una atención (RN-02), recetar ni pedir
exámenes.

**Prueba independiente**: el administrador agrega un medicamento, lo busca, lo desactiva y comprueba
que deja de ofrecerse a los demás usuarios.

**Escenarios de aceptación**:

1. **Dado** un administrador, **cuando** registra un elemento con un código nuevo, **entonces** queda
   activo y se puede buscar.
2. **Dado** un código que ya existe en ese catálogo, **cuando** se intenta registrar de nuevo,
   **entonces** el sistema lo rechaza, sin distinguir mayúsculas ni espacios en los extremos.
3. **Dado** un diagnóstico con un código que no tiene el formato CIE-10, **cuando** se intenta
   registrar, **entonces** el sistema lo rechaza.
4. **Dado** un elemento activo, **cuando** el administrador lo desactiva, **entonces** deja de ser
   válido para registros nuevos y conserva su información para los registros anteriores.
5. **Dado** un usuario sin el permiso de gestionar catálogos, **cuando** intenta modificarlos,
   **entonces** el sistema lo rechaza y registra el intento.

---

### Historia de usuario 2 - Buscar en los catálogos (Prioridad: P1)

Cualquier usuario con sesión busca por código o descripción un diagnóstico, medicamento o examen
activo, para elegirlo al atender, dispensar o pedir un examen.

**Por qué esta prioridad**: es lo que usan a diario el médico, la farmacia y el laboratorio.

**Prueba independiente**: con la carga inicial, buscar "diabetes" y obtener los códigos E10 y E11.

**Escenarios de aceptación**:

1. **Dado** un texto de búsqueda, **cuando** un usuario busca, **entonces** obtiene los elementos
   activos cuyo código o descripción lo contienen, sin distinguir mayúsculas ni tildes, paginados.
2. **Dado** un usuario sin sesión, **cuando** busca, **entonces** el sistema lo rechaza.

---

### Historia de usuario 3 - Usar los catálogos desde otros módulos (Prioridad: P1)

La HCE, Farmacia y Laboratorio comprueban que un código existe y está activo y obtienen su
descripción, sin acceder a los datos internos de Administración.

**Por qué esta prioridad**: RN-02 exige validar el CIE-10 antes de firmar una atención.

**Prueba independiente**: consultar un código válido, uno inexistente y uno desactivado, con la caché
funcionando y con la caché caída.

**Escenarios de aceptación**:

1. **Dado** un código activo, **cuando** un módulo lo consulta, **entonces** obtiene su descripción.
2. **Dado** un código inexistente o desactivado, **cuando** un módulo lo consulta, **entonces** recibe
   que no es válido.
3. **Dado** que la caché no está disponible, **cuando** un módulo consulta, **entonces** obtiene la
   misma respuesta, tomada de la base de datos.
4. **Dado** un elemento que el administrador acaba de modificar, **cuando** un módulo lo consulta,
   **entonces** obtiene el dato actualizado.

### Casos límite

- Desactivar un elemento ya usado en atenciones, recetas u órdenes: se permite; los registros
  anteriores no cambian.
- Editar no permite cambiar el código: el código identifica al elemento en los registros clínicos.
- Búsqueda vacía: devuelve la primera página del catálogo.
- Primer arranque con los catálogos vacíos: se cargan los datos iniciales una sola vez; los cambios
  del administrador no se sobrescriben en los arranques siguientes.
- Dos administradores editan el mismo elemento a la vez: el segundo recibe un aviso de conflicto.

## Requisitos *(obligatorio)*

### Requisitos funcionales

- **FR-001**: El sistema DEBE mantener tres catálogos: diagnósticos CIE-10, medicamentos y exámenes
  de laboratorio (RF23).
- **FR-002**: Cada elemento DEBE tener código único en su catálogo, descripción y estado (activo o
  desactivado). Un medicamento DEBE tener además presentación y concentración. Un examen DEBE tener
  además unidad y valores de referencia, opcionales.
- **FR-003**: El código de un diagnóstico DEBE cumplir el formato CIE-10: una letra, dos dígitos y,
  opcionalmente, un punto y uno o dos dígitos o letras (RC17).
- **FR-004**: El administrador DEBE poder registrar, editar (sin cambiar el código), desactivar y
  reactivar elementos. NO DEBE existir la eliminación.
- **FR-005**: Solo quien tenga el permiso "Gestionar catálogos" DEBE poder modificarlos. Se agrega a
  la matriz fija de la spec 001 y lo tiene solo el rol Administrador.
- **FR-006**: Cualquier usuario con sesión DEBE poder buscar elementos activos. Solo quien gestiona
  catálogos ve también los desactivados.
- **FR-007**: Cada cambio DEBE registrarse como evento de seguridad, con quién, cuándo y qué elemento.
- **FR-008**: Administración DEBE ofrecer a los demás módulos un servicio público para validar y
  describir códigos. Ningún módulo lee sus tablas (constitución, principio II).
- **FR-009**: Las consultas frecuentes DEBEN responderse desde una caché compartida. La caché no es
  fuente de verdad: si falla, el sistema sigue funcionando (ADR-006, principio IV).
- **FR-010**: Un cambio en un catálogo DEBE reflejarse en las consultas siguientes, sin esperar a que
  venza la caché.
- **FR-011**: El sistema DEBE cargar un conjunto inicial representativo: al menos 300 diagnósticos
  CIE-10 frecuentes, 30 medicamentos y 25 exámenes. Al arrancar agrega solo los que falten y NO DEBE
  cambiar los existentes.

### Entidades clave

- **Diagnóstico CIE-10**: código y descripción estándar de una enfermedad.
- **Medicamento**: código, nombre genérico, presentación y concentración.
- **Examen de laboratorio**: código, nombre, unidad y valores de referencia.

## Criterios de éxito *(obligatorio)*

- **SC-001**: Un médico encuentra un diagnóstico por palabra clave en menos de 10 segundos.
- **SC-002**: El 95 % de las búsquedas y validaciones responde en 2 segundos o menos con 100 usuarios
  simultáneos (EQ-01).
- **SC-003**: El 100 % de las validaciones responde igual con la caché disponible y con la caché caída.
- **SC-004**: El 100 % de los intentos de modificar catálogos sin permiso es rechazado y registrado.
- **SC-005**: Un cambio del administrador se ve en la consulta siguiente en el 100 % de los casos.

## Aclaraciones

### Sesión 2026-12-02 (contradicciones de docs/ resueltas según el principio XII)

- El nivel 3 de C4 asigna los catálogos a Administración, pero el diseño interno de la HCE los leía
  con su propio `CatalogoCie10EfCore`. → Administración es la dueña; la HCE conserva su puerto
  `ICatalogoCie10` y el decorador de caché, y su adaptador delega en el servicio público. Es el mismo
  criterio aplicado a la bitácora (commit cdfb459).
- La matriz de la spec 001 no tenía un permiso para HU15. → Se agrega `catalogos.gestionar`.

### Sesión 2026-12-03 (decisión del autor tras el ensayo)

- El médico no encontraba diagnósticos comunes. → La carga inicial pasa de 60 a 300 diagnósticos como
  mínimo (antes se cargaba una sola vez) y la búsqueda encuentra todas las palabras en cualquier orden.

## Supuestos

- La carga inicial es representativa, no el CIE-10 completo (más de 14 000 códigos); el administrador
  puede agregar los que falten. No hay importación masiva en esta funcionalidad.
- El stock, los lotes y los precios de los medicamentos pertenecen a Farmacia, no al catálogo.
- Los catálogos no contienen datos de pacientes, por lo que consultarlos no genera entradas en la
  bitácora de accesos a la HCE.
