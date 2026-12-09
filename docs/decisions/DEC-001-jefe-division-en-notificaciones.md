# DEC-001 — NotificationsService obtiene `DivisionHeadId → PersonId` del evento de alta de AcademicStaff

- **Fecha:** 2026-12-06
- **Decidió:** líder técnico
- **Estado:** Vigente
- **Fuente:** SIA-188 (NOTIF-05), sección "Decisión (2026-12-06)"
- **Tareas relacionadas:** SIA-188 (NOTIF-05), SIA-160 (NOTIF-02), SIA-159 (NOTIF-01), SIA-158 (IDENT-21)

## Contexto
`AcademicLoadApprovedIntegrationEvent` (SchedulingService) trae `DivisionHeadId`, pero no la cuenta (`UserId`) que debe recibir la notificación. El vínculo cuenta ↔ persona pertenece a AcademicStaffService (ADR-02, PLAN-11) y se publica con `PersonAccountLinkedV1` y `PersonAccountUnlinkedV1`.

## Decisión
NotificationsService resuelve el destinatario en dos saltos, cada uno con una proyección local alimentada por eventos del dueño del dato a través de Inbox:

1. `DivisionHeadId → PersonId` con `DivisionHeadCreatedIntegrationEvent` (`DivisionHeadCreatedV1`). `DivisionHead.PersonId` no cambia después de crearse, así que basta con el evento de alta.
2. `PersonId → UserId` con `PersonAccountLinkedV1` y `PersonAccountUnlinkedV1`.

Las proyecciones siguen el ADR-03 (`ITenantOwned` y `TenantScope` en los consumidores) y el control de orden por `SourceOccurredAtUtc` de las copias locales de DocumentsService. Patrón de referencia: `DivisionHeadReferenceConsumer` de DocumentsService.

## Alternativas descartadas
- **Que el evento de Scheduling traiga la persona o la cuenta:** obligaría a cambiar un contrato publicado y a que Scheduling cargue datos de los que no es dueño.

## Consecuencias
- No cambia ningún contrato publicado.
- **Sincronización inicial:** los Jefes de División y los vínculos creados antes de que Notifications escuche los eventos no llegan a las proyecciones. Es el mismo pendiente que tienen DocumentsService (ADR-04 §6.2) y ReportingService (PLAN-10, RF-17); mientras se resuelve, esas notificaciones quedan pendientes.
- El estado activo/inactivo del Jefe de División no se considera.
- No se usa `DivisionHeadUpdatedIntegrationEvent` ([DEC-003](DEC-003-evento-division-head-updated.md)).

## Referencias
- `docs/architecture/ADR-02-staff-account-link.md`
- `docs/architecture/ADR-03-tenant-query-filters.md`
- `src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api/Docs/PLAN-11-Vinculo-Cuenta-Perfil-Staff.md` § 9
- `src/services/SIA.DocumentsService/SIA.DocumentsService.Api/Docs/README.md` (copias locales)
- `src/services/SIA.DocumentsService/SIA.DocumentsService.Infrastructure/MessageBus/Consumers/References/DivisionHeadReferenceConsumer.cs`
