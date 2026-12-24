# NOTIF-02 — Notificar a Jefatura cuando la carga académica quede aprobada

## Objetivo y alcance

NOTIF-02 implementa el paso de PR-001 en el que NotificationsService registra una notificación para la Jefatura de División cuando SchedulingService publica `AcademicLoadApprovedIntegrationEvent.v1` (constante `SchedulingIntegrationEventTypes.AcademicLoadApprovedV1`). El aviso informa que las cargas están disponibles para iniciar la generación de horarios. NotificationsService persiste el registro; este incremento no implementa envío por correo, push ni otro canal de entrega.

El evento aprobado pertenece a SCHED-20. SchedulingService lo publica después de formalizar la aprobación de la propuesta. NOTIF-02 no cambia ese contrato ni vuelve a validar la decisión académica. Para contexto del flujo, véanse [Paso 26 de PR-001](Paso-26-Actualizar-estatus-propuesta-aprobada.md) y [PLAN-07, prueba vertical del segundo tramo](../../../SIA.SchedulingService/SIA.SchedulingService.Api/Docs/PLAN-07-Prueba-vertical-segundo-tramo-PR-001.md).

La implementación depende de:

- **NOTIF-01:** NotificationsService, `NotificationsDbContext`, `InboxMessages` y la persistencia base de notificaciones.
- **SCHED-20:** contrato y publicación de `AcademicLoadApprovedIntegrationEvent` desde SchedulingService.
- **AcademicStaffService:** eventos de alta de jefatura y de vinculación/desvinculación de cuenta, usados para mantener las referencias locales.

### Definición original de NOTIF-02

**Descripción:**

Consumir el evento generado por Scheduling cuando la carga académica queda oficialmente aprobada y generar la notificación correspondiente para la Jefatura de División.

Esto ya está definido en la documentación de PR-001: una vez oficializada la carga, la Jefatura debe conocer que puede continuar con la generación de horarios.

**Flujo:**

```text
SchedulingService
↓ AcademicLoadApproved.v1
↓ NotificationsService
↓ Notificación
↓ DivisionHead
```

**Alcance:**

- Consumir el evento publicado por SCHED-20.
- Registrar el mensaje mediante Inbox.
- Generar una notificación interna.
- Asociarla al `DivisionHeadId`.
- Mantener `TenantId`.
- Mantener `CorrelationId`.
- Evitar duplicados.
- Registrar fecha de generación.
- Agregar pruebas.

**Contenido mínimo:**

La notificación deberá comunicar que:

- La carga académica fue aprobada.
- Las cargas ya están disponibles.
- Puede iniciarse el proceso de generación de horarios.

**Criterios de aceptación originales:**

1. El evento aprobado genera una notificación.
2. Un evento repetido no genera otra.
3. La notificación pertenece al tenant correcto.
4. Queda asociada a la Jefatura correspondiente.
5. Se conserva CorrelationId.
6. Existen pruebas de consumidor e idempotencia.

## Arquitectura y recorrido del evento

```text
SchedulingService
  └─ Outbox: AcademicLoadApprovedIntegrationEvent.v1
       └─ RabbitMQ
            └─ sia-notifications-academic-load-approved-v1
                 └─ AcademicLoadApprovedConsumer
                      └─ NotificationStore.SaveAsync
                           ├─ InboxMessages
                           └─ NotificationRecords
```

`AcademicLoadApprovedConsumer` mapea `EventId`, `TenantId`, `CorrelationId`, `OccurredAtUtc`, `ProposalId`, `EducationalProgramId`, `AcademicPeriodId`, `DivisionHeadId` y `Version` a `NotificationEventData`. El evento incluye `AcademicLoads`, pero el consumidor de NOTIF-02 no los persiste. El mensaje guardado es:

> La carga académica fue aprobada. Las cargas están disponibles para iniciar la generación de horarios.

`Program.cs` registra cuatro consumers y sus endpoints RabbitMQ: aprobación académica, alta de jefatura, vínculo de cuenta y desvínculo de cuenta. El host requiere las claves `RabbitMq:Host`, `RabbitMq:VirtualHost`, `RabbitMq:Username` y `RabbitMq:Password` en configuración externa. Este documento no contiene sus valores.

## Proyecciones locales de identidad

El evento de aprobación trae `DivisionHeadId`, pero no `PersonId` ni el usuario de Identity que recibirá el registro. NotificationsService mantiene dos proyecciones, cada una alimentada por eventos de AcademicStaffService:

```text
TenantId + DivisionHeadId → PersonId → UserId activo
```

Las claves incluyen `TenantId`. La resolución consulta ambas referencias con el tenant del evento, por lo que una referencia de otra institución no completa el destinatario.

### Jefatura

`DivisionHeadCreatedConsumer` convierte `DivisionHeadCreatedIntegrationEvent` a `DivisionHeadReferenceEventData` y llama a `DivisionHeadReferenceStore.SaveAsync`. La proyección guarda `TenantId`, `DivisionHeadId`, `PersonId` y `SourceOccurredAtUtc`. DEC-001 documenta que `PersonId` no cambia después del alta y que no se consume un evento de actualización para esta relación. El store registra el evento en Inbox y vuelve a intentar resolver notificaciones pendientes de esa jefatura.

### Cuenta institucional

`PersonAccountLinkedConsumer` y `PersonAccountUnlinkedConsumer` convierten sus contratos a `PersonAccountReferenceEventData` y llaman a `PersonAccountReferenceStore.SaveAsync`. La proyección contiene `TenantId`, `PersonId`, `UserId`, `IsActive` y `SourceOccurredAtUtc`.

Los eventos anteriores a la referencia conservada no hacen retroceder `SourceOccurredAtUtc`; el store registra el Inbox y continúa resolviendo con la proyección que quedó persistida. Un vínculo activa la referencia y puede resolver notificaciones. Un desvínculo la marca inactiva y no genera destinatario. Un nuevo vínculo puede activar la referencia con el usuario indicado por el evento.

Estas referencias son proyecciones locales; NotificationsService no consulta las bases de AcademicStaffService ni IdentityService. La decisión relacionada está en [DEC-001](../../../../../docs/decisions/DEC-001-jefe-division-en-notificaciones.md).

## Generación y resolución

`NotificationStore.SaveAsync` primero comprueba si ya conoce el `EventId` en `InboxMessages` o `NotificationRecords`. Si no lo conoce, busca el `PersonId` por `(TenantId, DivisionHeadId)` y luego un `UserId` activo por `(TenantId, PersonId)`.

- **Referencias disponibles:** guarda `NotificationRecord` con `RecipientUserId` y `GeneratedAtUtc` asignados, junto con el `InboxMessage` procesado.
- **Falta la jefatura o no hay cuenta activa:** guarda el `NotificationRecord` pendiente (`RecipientUserId` y `GeneratedAtUtc` nulos) y el Inbox procesado. El evento no se vuelve a publicar para resolverlo.
- **Llega primero la jefatura:** `DivisionHeadReferenceStore` persiste su referencia y pide a `NotificationStore` resolver las pendientes de esa jefatura. Solo puede completarlas si ya existe una cuenta activa para la persona.
- **Llega primero la cuenta:** `PersonAccountReferenceStore` persiste el vínculo y pide resolver las notificaciones pendientes cuya referencia de jefatura apunta a esa persona y tenant.
- **Llega un desvínculo:** la cuenta queda inactiva y `ResolvePendingForPersonAsync` retorna sin asignar destinatario.

Al resolver, `RecipientUserId` recibe el `UserId` de la proyección activa y `GeneratedAtUtc` recibe `DateTime.UtcNow`. `NotificationRecord.MarkAsGenerated` solo modifica registros pendientes.

## Persistencia y migraciones

`NotificationsDbContext` expone `InboxMessages`, `NotificationRecords`, `DivisionHeadReferences` y `PersonAccountReferences`. Las tres tablas añadidas o ampliadas por NOTIF-02 son:

| Tabla | Datos relevantes | Claves e índices/restricciones |
| --- | --- | --- |
| `NotificationRecords` | `NotificationRecordId`, `SourceEventId`, `SourceEventType`, `TenantId`, `CorrelationId`, `OccurredAtUtc`, `ReceivedAtUtc`, `RecipientUserId`, `Message`, `GeneratedAtUtc`, `ProposalId`, `EducationalProgramId`, `AcademicPeriodId`, `DivisionHeadId`, `Version` | PK `NotificationRecordId`; índice único en `SourceEventId`; índices en `TenantId`, `CorrelationId` y `(TenantId, DivisionHeadId, GeneratedAtUtc)`; checks `CK_NotificationRecords_Version_Positive` y `CK_NotificationRecords_GenerationState`. |
| `DivisionHeadReferences` | `TenantId`, `DivisionHeadId`, `PersonId`, `SourceOccurredAtUtc` | PK compuesta `(TenantId, DivisionHeadId)`. |
| `PersonAccountReferences` | `TenantId`, `PersonId`, `UserId`, `IsActive`, `SourceOccurredAtUtc` | PK compuesta `(TenantId, PersonId)`. |

`InboxMessages` registra `InboxMessageId` (el `EventId`), `EventType`, `SourceService`, `TenantId`, `CorrelationId`, `ReceivedAtUtc`, `ProcessedAtUtc`, `RetryCount` y `Error`. Su PK es `InboxMessageId`; hay índices no únicos en `TenantId`, `CorrelationId` y `ProcessedAtUtc`.

En orden, el historial del contexto contiene estas migraciones:

1. [`20261130032437_InitialNotifications`](../../SIA.NotificationsService.Infrastructure/Persistence/Migrations/20261130032437_InitialNotifications.cs) — base de NOTIF-01.
2. [`20261217214825_AddDivisionHeadReference`](../../SIA.NotificationsService.Infrastructure/Persistence/Migrations/20261217214825_AddDivisionHeadReference.cs) — crea `DivisionHeadReferences`.
3. [`20261218002908_AddPersonAccountReference`](../../SIA.NotificationsService.Infrastructure/Persistence/Migrations/20261218002908_AddPersonAccountReference.cs) — crea `PersonAccountReferences`.
4. [`20261218162738_AddAcademicLoadNotification`](../../SIA.NotificationsService.Infrastructure/Persistence/Migrations/20261218162738_AddAcademicLoadNotification.cs) — añade `Message`, `RecipientUserId`, `GeneratedAtUtc`, índice y check de estado a `NotificationRecords`; completa `Message` existente antes de volverlo requerido.

Para aplicar las migraciones pendientes en el entorno ya configurado, desde la raíz del repositorio:

```powershell
dotnet ef database update `
  --project src/services/SIA.NotificationsService/SIA.NotificationsService.Infrastructure/SIA.NotificationsService.Infrastructure.csproj `
  --startup-project src/services/SIA.NotificationsService/SIA.NotificationsService.Api/SIA.NotificationsService.Api.csproj `
  --context NotificationsDbContext
```

El comando usa la configuración externa que consume Notifications API. No se proporciona una cadena de conexión en este documento. En una instalación nueva, EF aplica el historial pendiente en el orden anterior; una base que ya tiene NOTIF-01 solo recibe las migraciones posteriores que aún no estén registradas.

## Idempotencia y consistencia

`NotificationStore` trata como ya procesado un evento cuyo ID existe en Inbox o cuyo `SourceEventId` ya existe en `NotificationRecords`. `InboxMessages` tiene PK por `InboxMessageId`; `NotificationRecords.SourceEventId` tiene índice único. Los reference stores también consultan el Inbox por ID antes de modificar su proyección. Los duplicados no insertan un segundo Inbox ni una segunda notificación.

Los stores implementan estrategia de ejecución. Para SQL Server abren transacción `Serializable` por operación y guardan la proyección/notificación junto con el Inbox usando `SaveChangesAsync`. Ante una violación de unicidad, comprueban si el Inbox ya quedó persistido y, en ese caso, tratan la entrega como duplicada. Esto respalda la idempotencia por evento; no documenta una garantía distribuida entre todos los servicios o entre varias operaciones de proyección independientes.

## Pruebas permanentes

Las pruebas unitarias no demuestran por sí solas el recorrido completo por RabbitMQ.

| Grupo | Clases y métodos representativos | Evidencia que comprueba |
| --- | --- | --- |
| Consumer de aprobación | `AcademicLoadApprovedConsumerTests.Consume_WithApprovedAcademicLoad_ShouldPersistNotificationAndInbox`; `Consume_WithDuplicateEventId_ShouldPersistOnlyOneNotificationAndInbox`; `Consume_ShouldPassContextCancellationTokenToStore` | Mapeo del evento, persistencia delegada, duplicado y propagación de cancelación. |
| Consumer de jefatura | `DivisionHeadCreatedConsumerTests.Consume_WithCreatedEvent_ShouldPersistReferenceAndInboxUsingContractEventId` | Mapeo del contrato y uso de su ID de evento. La clase también cubre entregas repetidas, timestamps, tenant y fallos de guardado. |
| Consumers de cuenta | `PersonAccountConsumersTests.PersonAccountLinkedConsumer_ShouldMapEventAndPassCancellationToken`; `PersonAccountUnlinkedConsumer_ShouldMapEventAndPassCancellationToken` | Mapeo de vínculo/desvínculo y token de cancelación. |
| Referencias de jefatura | `DivisionHeadReferenceStoreIntegrationTests` | Inserción, eventos antiguos/duplicados, aislamiento por tenant y resolución al llegar la referencia. |
| Referencias de cuenta | `PersonAccountReferenceStoreIntegrationTests` | Alta, desvínculo, orden temporal, duplicados, aislamiento por tenant y resolución con vínculo activo. |
| Registro de notificación | `NotificationStoreIntegrationTests.SaveAsync_WithBothReferences_ShouldPersistGeneratedNotificationAndInbox`; `SaveAsync_WithoutDivisionHeadReference_ShouldPersistPendingNotificationAndInbox`; `SaveAsync_WithoutActiveAccountReference_ShouldPersistPendingNotification`; `SaveAsync_WithDuplicateEventId_ShouldPersistOnlyOneNotificationAndInbox`; `SaveAsync_WithRelatedReferencesFromOtherTenants_ShouldNotResolveAcrossTenants` | Generación inmediata, estado pendiente, duplicado y aislamiento por tenant. |
| Resolución pendiente en unit tests | `PendingNotificationResolutionTests.DivisionHeadReferenceArrival_ShouldResolvePendingNotification`; `PersonAccountLinkedArrival_ShouldResolvePendingNotification`; `PersonAccountUnlinkedArrival_ShouldKeepNotificationPendingInsteadOfUsingInactiveUser`; `RepeatedDivisionHeadEvent_ShouldRetryPendingNotificationWithoutDuplicateInbox` | Resolución tardía, cuenta inactiva, repetición y rollback ante fallo. |
| Registro MassTransit | `NotificationsMassTransitHarnessTests.Factory_UsesInMemoryTransportAndRetainsAllRegisteredConsumers` | La factory de IntegrationTests usa transporte en memoria y conserva registrados los consumers. No prueba RabbitMQ externo. |

El proyecto de IntegrationTests usa `NotificationsApiFactory`: SQLite en memoria cuando no hay conexión configurada, o SQL Server únicamente si el catálogo es `SIA_Notifications_IntegrationTests`. No apuntar esa factory a una base de producción.

## Fuentes de implementación

- [Registro de servicios, consumers y endpoints RabbitMQ](../Program.cs).
- Consumers: [aprobación](../../SIA.NotificationsService.Infrastructure/MessageBus/Consumers/AcademicLoadApprovedConsumer.cs), [alta de jefatura](../../SIA.NotificationsService.Infrastructure/MessageBus/Consumers/DivisionHeadCreatedConsumer.cs), [vínculo](../../SIA.NotificationsService.Infrastructure/MessageBus/Consumers/PersonAccountLinkedConsumer.cs) y [desvínculo](../../SIA.NotificationsService.Infrastructure/MessageBus/Consumers/PersonAccountUnlinkedConsumer.cs).
- Persistencia: [NotificationStore](../../SIA.NotificationsService.Infrastructure/Persistence/DataStores/NotificationStore.cs), [DivisionHeadReferenceStore](../../SIA.NotificationsService.Infrastructure/Persistence/DataStores/DivisionHeadReferenceStore.cs), [PersonAccountReferenceStore](../../SIA.NotificationsService.Infrastructure/Persistence/DataStores/PersonAccountReferenceStore.cs) y [NotificationsDbContext](../../SIA.NotificationsService.Infrastructure/Persistence/NotificationsDbContext.cs).
- Modelo y configuración: [NotificationRecord](../../SIA.NotificationsService.Infrastructure/Persistence/Entities/NotificationRecord.cs), [DivisionHeadReference](../../SIA.NotificationsService.Domain/References/DivisionHeadReference.cs), [PersonAccountReference](../../SIA.NotificationsService.Domain/References/PersonAccountReference.cs), [NotificationRecordConfiguration](../../SIA.NotificationsService.Infrastructure/Persistence/Configurations/NotificationRecordConfiguration.cs), [DivisionHeadReferenceConfiguration](../../SIA.NotificationsService.Infrastructure/Persistence/Configurations/DivisionHeadReferenceConfiguration.cs), [PersonAccountReferenceConfiguration](../../SIA.NotificationsService.Infrastructure/Persistence/Configurations/PersonAccountReferenceConfiguration.cs) e [InboxMessageConfiguration](../../SIA.NotificationsService.Infrastructure/Persistence/Configurations/InboxMessageConfiguration.cs).
- Contrato de aprobación: [AcademicLoadApprovedIntegrationEvent](../../../SIA.SchedulingService/SIA.SchedulingService.Contracts/IntegrationEvents/AcademicLoadProposal/AcademicLoadApprovedIntegrationEvent.cs). Contratos de AcademicStaffService: [DivisionHeadCreatedIntegrationEvent](../../../SIA.AcademicStaffService/SIA.AcademicStaffService.Contracts/IntegrationEvents/DivisionHead/DivisionHeadCreatedIntegrationEvent.cs), [PersonAccountLinkedIntegrationEvent](../../../SIA.AcademicStaffService/SIA.AcademicStaffService.Contracts/IntegrationEvents/Persons/PersonAccountLinkedIntegrationEvent.cs) y [PersonAccountUnlinkedIntegrationEvent](../../../SIA.AcademicStaffService/SIA.AcademicStaffService.Contracts/IntegrationEvents/Persons/PersonAccountUnlinkedIntegrationEvent.cs).
- Pruebas permanentes: [consumer de aprobación](../../../../../src/services/SIA.NotificationsService/SIA.NotificationsService.Tests/Infrastructure/Consumers/AcademicLoadApprovedConsumerTests.cs), [consumer de jefatura](../../../../../src/services/SIA.NotificationsService/SIA.NotificationsService.Tests/Infrastructure/Consumers/DivisionHeadCreatedConsumerTests.cs), [consumers de cuenta](../../../../../src/services/SIA.NotificationsService/SIA.NotificationsService.Tests/Infrastructure/Consumers/PersonAccountConsumersTests.cs), [resolución pendiente](../../../../../src/services/SIA.NotificationsService/SIA.NotificationsService.Tests/Infrastructure/Persistence/DataStores/PendingNotificationResolutionTests.cs), y las tres clases `*IntegrationTests` enumeradas arriba bajo `tests/integration/SIA.NotificationsService.IntegrationTests/Persistence/`.

Comandos de pruebas automatizadas permanentes:

```powershell
dotnet test src/services/SIA.NotificationsService/SIA.NotificationsService.Tests/SIA.NotificationsService.Tests.csproj
dotnet test tests/integration/SIA.NotificationsService.IntegrationTests/SIA.NotificationsService.IntegrationTests.csproj
```

En esta tarea de documentación no se ejecutaron pruebas. La siguiente validación puntual se registra según lo informado para NOTIF-02, no como una prueba automatizada del repositorio: `NOTIF02LateResolutionTemporaryIntegrationTest` se ejecutó satisfactoriamente contra `SIA_NotificationsDB` y luego se eliminó. Invocó directamente `DivisionHeadReferenceStore.SaveAsync` y `PersonAccountReferenceStore.SaveAsync` con eventos sintéticos para resolver el registro pendiente. No inició RabbitMQ ni ejecutó los consumers de referencias. Ese resultado no demuestra el transporte real entre SchedulingService, AcademicStaffService y NotificationsService.

## Validación reproducible

Para una validación controlada en un entorno de pruebas:

1. Aplicar las migraciones pendientes con el procedimiento anterior y verificar que SchedulingService y AcademicStaffService publiquen los contratos esperados.
2. Disponer de una referencia de jefatura y una cuenta institucional activa para el mismo tenant, o dejar una de ellas ausente para observar el estado pendiente.
3. Provocar una aprobación por el flujo dueño en SchedulingService. No insertar directamente en `NotificationRecords` para simular el consumo.
4. Consultar Inbox, notificación y proyecciones con las consultas de abajo. Para el caso tardío, recibir el evento faltante de referencia y volver a consultar.
5. Repetir la entrega del mismo evento solo en un entorno de pruebas para comprobar que no aparece otro `NotificationRecord` con ese `SourceEventId`.

Usar parámetros del entorno para los GUID; los ejemplos no incluyen identificadores personales ni credenciales.

```sql
DECLARE @TenantId uniqueidentifier = '00000000-0000-0000-0000-000000000000';
DECLARE @DivisionHeadId uniqueidentifier = '00000000-0000-0000-0000-000000000000';

SELECT InboxMessageId, EventType, SourceService, TenantId, CorrelationId,
       ReceivedAtUtc, ProcessedAtUtc, RetryCount, Error
FROM dbo.InboxMessages
WHERE TenantId = @TenantId
ORDER BY ReceivedAtUtc DESC;

SELECT NotificationRecordId, SourceEventId, SourceEventType, TenantId,
       CorrelationId, OccurredAtUtc, ReceivedAtUtc, RecipientUserId,
       Message, GeneratedAtUtc, ProposalId, EducationalProgramId,
       AcademicPeriodId, DivisionHeadId, Version
FROM dbo.NotificationRecords
WHERE TenantId = @TenantId
  AND DivisionHeadId = @DivisionHeadId
ORDER BY ReceivedAtUtc DESC;

SELECT TenantId, DivisionHeadId, PersonId, SourceOccurredAtUtc
FROM dbo.DivisionHeadReferences
WHERE TenantId = @TenantId
  AND DivisionHeadId = @DivisionHeadId;

SELECT TenantId, PersonId, UserId, IsActive, SourceOccurredAtUtc
FROM dbo.PersonAccountReferences
WHERE TenantId = @TenantId;
```

Una notificación pendiente tiene `RecipientUserId IS NULL` y `GeneratedAtUtc IS NULL`. Una resuelta tiene ambos valores. El check `CK_NotificationRecords_GenerationState` impide persistir solo uno de los dos. Validar que `RecipientUserId` corresponde a la referencia activa de la persona resuelta para la jefatura y tenant consultados.

## Criterios de aceptación y evidencia

| Criterio original | Implementación | Evidencia permanente | Validación temporal |
| --- | --- | --- |
| 1. El evento aprobado genera una notificación. | `AcademicLoadApprovedConsumer.Consume` mapea el contrato a `NotificationEventData` y llama a `NotificationStore.SaveAsync`, que crea `NotificationRecord`. | `AcademicLoadApprovedConsumerTests.Consume_WithApprovedAcademicLoad_ShouldPersistNotificationAndInbox`; `NotificationStoreIntegrationTests.SaveAsync_WithBothReferences_ShouldPersistGeneratedNotificationAndInbox`. | La validación temporal se centró en resolver una notificación pendiente ya existente; no volvió a publicar el evento aprobado. |
| 2. Un evento repetido no genera otra. | `NotificationStore.SaveAsync` consulta Inbox y `SourceEventId`; Inbox tiene PK en `InboxMessageId` y `NotificationRecords.SourceEventId` tiene índice único. | `AcademicLoadApprovedConsumerTests.Consume_WithDuplicateEventId_ShouldPersistOnlyOneNotificationAndInbox`; `NotificationStoreTests.SaveAsync_WithDuplicateEvent_ShouldReturnFalseWithoutCreatingDuplicates`; `NotificationStoreIntegrationTests.SaveAsync_WithDuplicateEventId_ShouldPersistOnlyOneNotificationAndInbox`. | No se usó la prueba temporal para reentregar ni duplicar el evento de aprobación. |
| 3. La notificación pertenece al tenant correcto. | `NotificationStore` copia `TenantId` del evento al Inbox y al `NotificationRecord`; las búsquedas de referencias filtran por tenant. | `NotificationStoreTests.SaveAsync_WithNewEvent_ShouldPersistNotificationAndProcessedInbox`; `NotificationStoreIntegrationTests.SaveAsync_WithRelatedReferencesFromOtherTenants_ShouldNotResolveAcrossTenants`. | La validación reportada usó los identificadores de tenant de la notificación pendiente y las referencias sintéticas correspondientes. |
| 4. Queda asociada a la Jefatura correspondiente. | `NotificationStore` copia `DivisionHeadId` del evento; las referencias resuelven `DivisionHeadId → PersonId → UserId` dentro del mismo tenant. | `NotificationStoreTests.SaveAsync_WithNewEvent_ShouldPersistNotificationAndProcessedInbox` verifica `DivisionHeadId`; `NotificationStoreIntegrationTests.SaveAsync_WithBothReferences_ShouldPersistGeneratedNotificationAndInbox` cubre la generación con ambas referencias. | La prueba temporal guardó la referencia real de jefatura para el tenant/persona indicados y resolvió el registro pendiente mediante la referencia activa. |
| 5. Se conserva `CorrelationId`. | `NotificationStore` copia la correlación del evento al `NotificationRecord` y `InboxMessage`. | `NotificationStoreTests.SaveAsync_WithNewEvent_ShouldPersistNotificationAndProcessedInbox`; `NotificationStoreIntegrationTests.SaveAsync_WithBothReferences_ShouldPersistGeneratedNotificationAndInbox`. | La validación temporal no reejecutó el evento académico; los DataStores de referencias recibieron correlaciones sintéticas propias. |
| 6. Existen pruebas de consumidor e idempotencia. | Hay pruebas permanentes del consumer de aprobación y de duplicados en consumer y store. | `AcademicLoadApprovedConsumerTests.Consume_WithApprovedAcademicLoad_ShouldPersistNotificationAndInbox`; `AcademicLoadApprovedConsumerTests.Consume_WithDuplicateEventId_ShouldPersistOnlyOneNotificationAndInbox`; `NotificationStoreTests.SaveAsync_WithDuplicateEvent_ShouldReturnFalseWithoutCreatingDuplicates`. | La prueba temporal no sustituye estas pruebas automatizadas; validó por separado la resolución tardía con DataStores reales. |

Las pruebas automatizadas permanentes comprueban el consumer, la persistencia, los criterios de idempotencia, tenant, asociación y correlación, además de la resolución tardía con bases aisladas. La validación reportada contra `SIA_NotificationsDB` cubrió los dos DataStores reales y la resolución tardía, sin reejecutar `AcademicLoadApprovedIntegrationEvent` ni procesar eventos por RabbitMQ. No se afirma una prueba end-to-end con RabbitMQ real.
