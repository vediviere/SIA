# SIA Platform

Plataforma académica institucional multi-tenant. Arquitectura SOA con microservicios por dominio, DDD y eventos.
Rama principal de integración: `develop`.

## Documentos que mandan (léelos antes de cambios de diseño)
@docs/architecture/ARCHITECTURE_RULES.md
@docs/onboarding/DEFINITION_OF_DONE.md
- Mapa de servicios: `docs/architecture/SERVICE_MAP.md`
- Reglas de trabajo y niveles de riesgo: `docs/onboarding/TEAM_WORK_RULES.md`
- Puertos locales: `docs/onboarding/LOCAL_PORTS.md` (gateways 70xx, BFFs 71xx, servicios 72xx–73xx)
- ADRs: `docs/architecture/ADR-*.md`
- Documentación funcional por feature: `src/services/<Servicio>/<Servicio>.Api/Docs/PLAN-XX-*.md`
- Índice por tema: `docs/README.md`. Decisiones registradas: `docs/decisions/DEC-*.md`

## Consulta obligatoria a yacatecuhtli (antes de afirmar o de tocar Jira)
Consulta al subagente `yacatecuhtli-el-guia` **antes** de:
- crear una tarea de Jira, o cambiar o comentar lo que pide una existente;
- decir que algo "falta", "no existe" o "no está decidido";
- proponer un diseño u opciones que crucen servicios.

Esta regla **es la autorización permanente** para lanzarlo: no esperes a que el usuario lo pida ni le preguntes si puedes.
- Nombra en la consulta la clave (`SIA-NNN`) o el prefijo (`SCHED-29`) de cada tarea. Una sola consulta puede cubrir varias.
- Espera su respuesta antes de escribir y comprueba en la fuente las citas de las que dependa el cambio.
- Una consulta anterior sobre otro tema no cuenta.
- Las reglas de negocio las define la Product Owner en la documentación. Si falta una, repórtalo; no la inventes.

No aplica a cambios de estado, responsable, prioridad, etiquetas o sprint.

## Mapa
```
src/gateways/        SIA.PublicGateway, SIA.IntegrationGateway (YARP; sin lógica de negocio)
src/bff/             AdminBff, TeacherBff, StudentBff, MobileBff (adaptan datos; sin reglas institucionales)
src/services/        Identity, Tenancy, Academic, AcademicStaff, Scheduling, SchoolControl, Evaluation,
                     Workflow, Documents, Notifications, Reporting, Indicator
src/building-blocks/ Domain, Application, Infrastructure, Contracts, Messaging (Outbox), WebApi (errores), Observability
tests/               architecture/, integration/, contract/, Bff/, building-blocks/
deploy/compose/      SQL Server + RabbitMQ para desarrollo local
```

Cada servicio: `Api` / `Application` / `Domain` / `Infrastructure` / `Contracts` / `Tests`.
**Servicio de referencia para copiar patrones:** `src/services/SIA.AcademicStaffService` (TeacherCompetencies es el flujo más completo).

## Comandos
```bash
docker compose -f deploy/compose/docker-compose.yml up -d     # SQL Server + RabbitMQ
dotnet build SIA.Platform.slnx
dotnet test SIA.Platform.slnx
dotnet test tests/architecture/SIA.ArchitectureTests          # SIEMPRE después de tocar referencias entre proyectos
dotnet test src/services/<Servicio>/<Servicio>.Tests
dotnet ef migrations add <Nombre> -p src/services/<S>/<S>.Infrastructure -s src/services/<S>/<S>.Api
```

## Patrón obligatorio dentro de un servicio
- Controller `sealed` + `[Authorize]` → `XxxUseCase.ExecuteAsync(tenantId, ..., correlationId, cancellationToken)`.
- Escritura: `IXxxDataStore`. Lectura: `IXxxQueries`. Siempre filtrando por `TenantId` (de `ITenantContext`, claim `tenant_id`).
- Cambio de estado relevante → evento en `Contracts/IntegrationEvents/<Agregado>/` + constante `...V1` en `<Servicio>IntegrationEventTypes`
  → guardado con `...WithOutboxAsync` en la misma transacción. Publicación vía MassTransit/RabbitMQ.
- Header `X-Correlation-Id` en request y response.
- Las entidades de dominio nunca salen en respuestas HTTP (ver STAFF-12).
- Errores con excepciones de aplicación → `GlobalExceptionHandler` (BuildingBlocks.WebApi) → `ProblemDetails`.
- Pruebas: xUnit + fakes escritos a mano en `Tests/Common/Fakes/`.

## Zonas de alto impacto (plan + confirmación antes de tocar)
Contratos compartidos, eventos de integración, Outbox/Inbox, BuildingBlocks, gateways, BFFs críticos, seguridad/JWT,
multi-tenancy, WorkflowService, migraciones destructivas, pipelines, pruebas de arquitectura.
Si una tarea requiere cambiar otro servicio, **detente y repórtalo** en lugar de crear la dependencia.

## Deuda técnica conocida (no la amplíes; corrígela si la tarea lo toca)
- La configuración de JWT está duplicada en los `Program.cs` → objetivo: extensión en `SIA.BuildingBlocks.WebApi`.
- `ResolveCorrelationId()` está copiado en cada controller → objetivo: middleware en BuildingBlocks.
- Namespaces e indentación mezclados → en archivos nuevos, namespace file-scoped y 4 espacios.
- `DateTime.UtcNow` directo → preferir `TimeProvider` en código nuevo.
- `TeacherCompetency` no valida Level/Stage contra `Domain/Enums/TeacherCompetency{Level,Stage}.cs`.
- Activate/Deactivate de competencias no validan el `teacherId` de la ruta.

## Commits y ramas
- `feat(STAFF-11): ...`, `fix(SIA-116): ...`, `refactor(staff): ... [STAFF-12]`, `docs(gateway): ...`
- Ramas: `feature/SIA-<n>-<descripcion>`, `bugfix/...`, `refactor/...` desde `develop`.
