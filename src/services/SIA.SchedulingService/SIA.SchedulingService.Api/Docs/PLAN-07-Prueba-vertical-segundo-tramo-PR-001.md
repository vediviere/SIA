# PLAN-07 — Prueba vertical del segundo tramo de PR-001

Ticket: SIA-154 · Dependencias: WORK-05, BFF-03, BFF-04, SCHED-19, SCHED-20

## Objetivo

Demostrar de extremo a extremo que una propuesta de carga académica enviada a revisión recorre AdminBff, SchedulingService, RabbitMQ y WorkflowService, que la Coordinación puede devolverla o aprobarla, y que SchedulingService aplica la decisión final:

```
Versión 1 → RequiresCorrection → edición y reenvío
Versión 2 → Approved → propuesta formalizada → AcademicLoadApprovedV1 en el Outbox
```

## Prueba automatizada

Proyecto: `tests/integration/SIA.ProposalReviewFlow.IntegrationTests`.

```bash
dotnet test tests/integration/SIA.ProposalReviewFlow.IntegrationTests
```

Levanta AdminBff, SchedulingService y WorkflowService en memoria con `WebApplicationFactory`. No requiere SQL Server ni RabbitMQ:

* El Jefe de División y la Coordinación actúan por AdminBff con su token; AdminBff llama a los dos servicios de prueba por HTTP y propaga token y `X-Correlation-Id`.
* Cada servicio tiene su propia base: Workflow en SQLite en memoria (aplica el índice único por propuesta y versión); Scheduling en EF InMemory, porque su configuración usa `nvarchar(max)`.
* RabbitMQ se sustituye por el bus en memoria de MassTransit. Los eventos se leen del Outbox del servicio que los emite y se entregan al consumidor real del servicio que los recibe, igual que el publicador del Outbox; cada entrega espera a que el consumidor termine.

### Datos de prueba

Cada prueba crea un tenant nuevo y, en él:

| Dato | Valor |
|---|---|
| Usuarios | Jefe de División (`role = DivisionHead`) y Coordinador (`role = Coordinator`) |
| Propuesta | Programa educativo y periodo académico nuevos, creada por AdminBff |
| Carga académica | Oficio `OF-2027-001`, 18 horas frente a grupo y 2 de apoyo |
| Edición tras la devolución | Oficio `OF-2027-002` con nuevas fechas |
| Observación | Sobre la propuesta: «El oficio no corresponde al periodo.» |

### Criterios de aceptación cubiertos

| Criterio | Prueba |
|---|---|
| Envío a revisión, creación del proceso, consulta por Coordinación, devolución con observaciones, recepción de `RequiresCorrection`, edición, reenvío, incremento de `ReviewVersion`, nueva revisión, aprobación, formalización y evento publicado | `Flow_Version1ReturnedAndVersion2Approved_ShouldFormalizeLoadAndPublishEvent` |
| `TenantId` y `CorrelationId` en cada evento y en las respuestas | La misma prueba: cada paso usa su propio `X-Correlation-Id` y se verifica en la respuesta, en el evento y en el proceso |
| La revisión anterior conserva su historial | La misma prueba: la versión 1 conserva estado, observación y correlaciones de envío y decisión |
| No se generan procesos duplicados | `DuplicateSubmittedEvent_ShouldNotCreateSecondReviewProcess` |
| Eventos duplicados no modifican nuevamente el resultado | `DuplicateDecisionEvents_ShouldNotApplyDecisionAgain` |
| No existe modificación cross-tenant | `UsersOfAnotherTenant_ShouldNotSeeOrChangeTheFlow` |
| Seguridad JWT | `Requests_WithoutTokenOrWithoutCoordinatorRole_ShouldBeRejected` (sin token, firma ajena y rol sin permiso) |
| Reenvío mientras está en revisión | `Resubmit_WhileInReview_ShouldBeRejectedWithoutNewVersion` |

Verificación de la prueba: al quitar temporalmente la validación de idempotencia de `ApplyApprovedUseCase`, falla exactamente `DuplicateDecisionEvents_ShouldNotApplyDecisionAgain`.

## Ejecución manual con RabbitMQ

Repite el mismo recorrido contra la infraestructura local para observar las colas reales.

1. Levantar SQL Server y RabbitMQ: `docker compose -f deploy/compose/docker-compose.yml up -d`.
2. Aplicar migraciones de SchedulingService y WorkflowService y ejecutar ambos servicios y AdminBff (puertos en `docs/onboarding/LOCAL_PORTS.md`: AdminBff 7100/7101, Scheduling 7240/7241, Workflow 7270/7271).
3. Obtener de IdentityService un token de un usuario con rol `DivisionHead` y otro con rol `Coordinator` del mismo tenant.
4. Como Jefe de División, por AdminBff:
   * `POST /api/academic-planning/proposals` con programa, periodo y jefe de división.
   * `POST /api/academic-planning/proposals/{id}/loads` con al menos una carga, incluidas `classHours` y `supportHours`.
   * `POST /api/academic-planning/proposals/{id}/submit-for-review` con `X-Correlation-Id`.
5. En RabbitMQ Management (puerto 15672), la cola `sia-workflow-proposal-submitted-v1` recibe y consume el mensaje.
6. Como Coordinador, por AdminBff:
   * `GET /api/review-processes` muestra el proceso con `version = 1`.
   * `POST /api/review-processes/{processId}/return` con al menos una observación.
7. La cola `sia-scheduling-proposal-correction-required-v1` consume la decisión; la propuesta queda en `RequiresCorrection`.
8. Editar la carga (`PUT /api/academic-planning/loads/{loadId}`) y reenviar; el nuevo proceso tiene `version = 2`.
9. Aprobar (`POST /api/review-processes/{processId}/approve`); la cola `sia-scheduling-proposal-approved-v1` consume la decisión y la propuesta queda `Approved`.
10. En la base de Scheduling, `OutboxMessages` contiene `AcademicLoadApprovedV1` con el `CorrelationId` de la aprobación y queda procesado.

## Hallazgos

1. **Resuelto: SchedulingService no arrancaba.** `AcademicLoadGroupsController` declaraba la ruta `api/[AcademicLoadGroups]`, que ASP.NET no resuelve. El PR #172 (SIA-173) la corrigió a `api/AcademicLoadGroups`; la prueba ya levanta SchedulingService completo, sin excluir controllers, y la ejecución manual ya no está bloqueada.
2. **Resuelto: AdminBff no podía registrar cargas.** `POST /api/academic-planning/proposals/{id}/loads` no enviaba `ClassHours` ni `SupportHours`, que SchedulingService exige desde el PR #153 (SIA-166), y respondía 400. AdminBff ya los recibe y los reenvía; la prueba registra la carga por AdminBff, como el frontend.
3. **El evento verificado es el de SCHED-20 (SIA-148).** `AcademicLoadApprovedV1` llegó a `develop` con el PR #126 de SIA-148, que ya está finalizada. La prueba verifica ese contrato; si cambia en una versión posterior, esta prueba debe revisarse.
