# Especificación de funcionalidad: Farmacia y Laboratorio

**Rama**: `005-farmacia-laboratorio` | **Creada**: 2026-12-02 | **Estado**: Lista para planificar

**Trazabilidad**: HU08, HU09, HU10 · RF12 a RF15, RF25 · RC14, RC15 · ADR-006, ADR-014 · EQ-01, EQ-04 ·
Constitución v1.0.1, principios I a V y VIII a X.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia de usuario 1 - Inventario de medicamentos (Prioridad: P1)

1. **Dado** un medicamento del catálogo, **cuando** el farmacéutico registra un lote con vencimiento y
   cantidad, **entonces** aumenta su stock disponible (RF12).
2. **Dado** un lote vencido, **cuando** se intenta registrar, **entonces** se rechaza.
3. **Dado** un stock por debajo del mínimo o un lote que vence en 30 días o menos, **cuando** se consulta el
   inventario, **entonces** se señala, y se publica un aviso (RF13).

### Historia de usuario 2 - Dispensar recetas (Prioridad: P1)

1. **Dadas** recetas pendientes, **cuando** el farmacéutico abre una, **entonces** ve al paciente, los
   medicamentos y las indicaciones, sin la evolución ni los diagnósticos, y queda en la bitácora.
2. **Dado** stock suficiente, **cuando** dispensa, **entonces** se descuenta primero el lote que vence antes
   y la receta queda dispensada, todo junto (RF14).
3. **Dado** stock insuficiente de algún medicamento, **cuando** dispensa, **entonces** no cambia nada.

### Historia de usuario 3 - Resultados de laboratorio (Prioridad: P1)

1. **Dada** una orden pendiente, **cuando** se registra un resultado por cada examen, **entonces** quedan
   vinculados a la historia (RF15) y se avisa al médico tratante.
2. **Dada** una orden ya atendida, **cuando** se registra otra vez, **entonces** se rechaza.

### Casos límite

- Dos dispensaciones simultáneas no pueden dejar el stock negativo ni dispensar dos veces.
- Los lotes vencidos no cuentan como stock ni se dispensan.

## Requisitos *(obligatorio)*

- **FR-001**: El stock disponible DEBE ser la suma de los lotes vigentes.
- **FR-002**: La dispensación DEBE descontar por orden de vencimiento y guardar de qué lote salió cada cantidad.
- **FR-003**: El descuento, la dispensación y el estado de la receta en la HCE DEBEN confirmarse juntos.
- **FR-004**: Cada medicamento DEBE tener un stock mínimo configurable.
- **FR-005**: Farmacia y Laboratorio DEBEN acceder a la HCE solo con `IHceFachada`.
- **FR-006**: Los avisos DEBEN publicarse como eventos, sin conocer a sus receptores (ADR-014).

## Criterios de éxito *(obligatorio)*

- **SC-001**: Con dispensaciones simultáneas, el stock nunca es negativo y ninguna receta se dispensa dos veces.
- **SC-002**: El 95 % de las operaciones responde en 2 s o menos (EQ-01).

## Supuestos

- Una receta se dispensa completa; no hay dispensación parcial.
- Laboratorio no guarda tablas propias: los resultados pertenecen a la historia clínica (RF15).
