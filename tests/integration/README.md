# Pruebas de integración

Levantan las APIs reales en memoria con `WebApplicationFactory` y ejercitan el flujo completo por HTTP (autenticación, autorización, validaciones, persistencia y Outbox). No requieren SQL Server ni RabbitMQ: la persistencia se reemplaza por bases en memoria y los publicadores del Outbox se desactivan, así que los eventos se verifican en la tabla del Outbox.

| Proyecto | Qué cubre |
|---|---|
| `SIA.WorkflowService.IntegrationTests` | Procesos de revisión de WorkflowService (SQLite en memoria) |
| `SIA.ProposalReviewFlow.IntegrationTests` | Segundo tramo de PR-001 de extremo a extremo (PLAN-07, SIA-154): AdminBff, SchedulingService y WorkflowService; los eventos pasan del Outbox del emisor al consumidor real del receptor por el bus en memoria de MassTransit. Detalle en `PLAN-07-Prueba-vertical-segundo-tramo-PR-001.md` de SchedulingService |
| `SIA.StaffAccountLink.IntegrationTests` | Vínculo cuenta–perfil de staff de extremo a extremo (PLAN-11, paso 7): IdentityService llama al AcademicStaffService de prueba con `X-Service-Key`, y cada prueba corresponde a un criterio de aceptación del PLAN-11 (sección 11) |

## Notas

* Las APIs de IdentityService y AcademicStaffService declaran `Program` en el espacio de nombres global; el proyecto las referencia con alias (`IdentityApi`, `AcademicStaffApi`).
* Las bases EF InMemory no aplican índices únicos ni transacciones: esos casos se prueban dentro de cada servicio y, cuando aplica, contra SQL Server.
* Los tokens se firman con una llave exclusiva de pruebas; no corresponden a ningún entorno.

```bash
dotnet test tests/integration/SIA.StaffAccountLink.IntegrationTests
```
