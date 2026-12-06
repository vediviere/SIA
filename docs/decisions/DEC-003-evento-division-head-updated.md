# DEC-003 — No usar `DivisionHeadUpdated` ni `CoordinatorUpdated` en consumidores nuevos: no se publican

- **Fecha:** 2026-12-06
- **Decidió:** líder técnico, al corregir SIA-188
- **Estado:** Vigente
- **Fuente:** SIA-188 (NOTIF-05), nota de la sección "Decisión (2026-12-06)"
- **Tareas relacionadas:** SIA-188 (NOTIF-05)

## Contexto
`DivisionHeadUpdatedIntegrationEvent` y `CoordinatorUpdatedIntegrationEvent` existen en `SIA.AcademicStaffService.Contracts`, y el README del servicio los lista como eventos publicados. Sin embargo:
- `Program.cs` de AcademicStaffService no los registra en el Outbox: solo registra Created, Activated y Deactivated de DivisionHead y Coordinator.
- Ningún caso de uso los emite.
- `DivisionHead.Update(academicDegree)` solo actualiza `UpdatedAtUtc` y no guarda el grado.

SIA-188 se diseñó al principio apoyándose en `DivisionHeadUpdated` y hubo que corregirla.

## Decisión
Ningún consumidor nuevo depende de `DivisionHeadUpdatedIntegrationEvent` ni de `CoordinatorUpdatedIntegrationEvent` mientras no exista un caso de uso que los publique. Para el Jefe de División basta con el evento de alta, porque `ProgramId` y `PersonId` no cambian después de crearse ([DEC-001](DEC-001-jefe-division-en-notificaciones.md)).

El caso de `CoordinatorUpdated` se agregó al registrar la decisión, porque tiene la misma situación en el código. Se confirma en la revisión del PR.

## Alternativas descartadas
- **Implementar ahora la publicación de Updated:** no se eligió. No hay un caso de negocio que modifique un Jefe de División o un Coordinador, y `DivisionHead.Update` no guarda datos. Queda como pendiente (ver Consecuencias).

## Consecuencias
- `DivisionHeadReferenceConsumer` de DocumentsService consume `DivisionHeadUpdated`, pero nunca lo recibe. No causa errores, porque los datos que replica no cambian.
- **Pendiente:**
  - corregir el README de AcademicStaffService, que lista ambos eventos como publicados;
  - decidir si se retiran los contratos o se implementa su publicación.

  Ambos son cambios de contrato y de documentación compartida; requieren revisión del líder técnico.

## Referencias
- `src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Program.cs` (registro de eventos, líneas 151–170)
- `src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Docs/README.md` (lista de eventos publicados, DivisionHead y Coordinator)
- `src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Domain/Entities/DivisionHead.cs`
- `src/services/SIA.DocumentsService/SIA.DocumentsService.Infrastructure/MessageBus/Consumers/References/DivisionHeadReferenceConsumer.cs`
