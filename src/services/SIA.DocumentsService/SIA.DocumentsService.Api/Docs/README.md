# SIA.DocumentsService

## Responsabilidad

Genera y administra los documentos oficiales que producen los procesos de SIA. Es propietario del documento generado y de sus versiones; **no** es propietario de la información de negocio que contiene (la carga académica pertenece a SchedulingService, el periodo a AcademicService y el personal a AcademicStaffService).

Primer caso de uso: documentos oficiales de carga académica aprobada (PLAN-09, documentado hoy en `SIA.ReportingService.Api/Docs`).

## Lo que no hace

* No consulta bases de datos de otros servicios ni llama a sus APIs: recibe la información solo por eventos (ADR-04, sección 6).
* No decide cuándo una carga queda aprobada ni la modifica (PLAN-09, RF-08).
* No guarda el PDF: lo genera al descargar a partir de la foto de datos (ADR-04).

## Base operativa (DOC-01)

| Pieza | Detalle |
|---|---|
| Puerto local | `7280` (HTTP) / `7281` (HTTPS), según `docs/onboarding/LOCAL_PORTS.md` |
| Base de datos | `SIA_DocumentsDb` (propia), `ConnectionStrings:DocumentsDatabase` |
| Tenant | `Document` implementa `ITenantOwned`; filtro global y guarda de escritura del ADR-03 |
| Eventos | MassTransit + RabbitMQ con `InboxConsumeFilter`: cada evento se registra con `TenantId` y `CorrelationId` y no se procesa dos veces |
| Health | `GET /health` (anónimo) comprueba la conexión a la base; `503` si no conecta |
| Errores | `ProblemDetails` con el manejador global de BuildingBlocks |

### Modelo `Document`

| Campo | Significado |
|---|---|
| `DocumentId` | Identificador propio del documento |
| `TenantId` | Institución dueña |
| `DocumentType` | `AcademicLoadIndividual` o `AcademicLoadGeneral` (PLAN-09) |
| `SourceType`, `SourceId` | Recurso de negocio que originó el documento (p. ej. `AcademicLoad` y su Id) |
| `Version`, `Status` | Versión del documento; `Current` o `Superseded` |
| `CorrelationId` | Correlación del evento que lo generó |
| `CreatedAtUtc`, `SupersededAtUtc` | Fechas de generación y de reemplazo |

Reglas:

* La primera versión es `1`; `CreateNextVersion` genera la siguiente y marca la anterior como `Superseded`. Las versiones anteriores se conservan como histórico (PLAN-09, RF-17).
* Índice único `(TenantId, DocumentType, SourceType, SourceId, Version)`: un mismo evento procesado dos veces no puede duplicar una versión.

### Consumidores de eventos

Se registran en `AddMassTransit` de `Program.cs`. Como no hay `HttpContext`, cada consumidor fija el tenant del evento antes de usar la base:

```csharp
using (tenantScope.Begin(context.Message.TenantId))
{
    // consultas y escrituras del tenant del evento
}
```

## Copias locales de datos de referencia (DOC-02, SIA-181)

Para armar la foto de datos sin llamar a otros servicios, DocumentsService guarda una copia mínima de los nombres y textos que usa el oficio (ADR-04, sección 6). DocumentsService **no es dueño** de estos datos; solo los lee al generar un documento.

| Tabla | Eventos que la alimentan | Datos |
|---|---|---|
| `PersonReferences` | `PersonCreated` / `PersonUpdated` (AcademicStaff) | Nombre, apellidos y grado académico. No se copian correo, teléfono ni número de empleado |
| `TeacherReferences` | `TeacherCreated` / `TeacherUpdated` (AcademicStaff) | Docente → persona |
| `DivisionHeadReferences` | `DivisionHeadCreated` / `DivisionHeadUpdated` (AcademicStaff) | Jefe de División → programa y persona |
| `AcademicPeriodReferences` | `AcademicPeriodCreated` / `AcademicPeriodUpdated` (Academic) | Clave, nombre, inicio, fin y fechas del oficio (instrumentación, parciales y actas) |
| `EducationalProgramReferences` | `EducationalProgramCreated` / `EducationalProgramUpdated` (Academic) | Clave, nombre y nivel |
| `SubjectReferences` | `SubjectCreated` / `SubjectUpdated` (Academic) | Clave, nombre, horas teóricas y prácticas y créditos |

Reglas:

* El identificador es el mismo del servicio de origen; cada copia pertenece al tenant del evento (filtro y guarda del ADR-03).
* **Orden de llegada:** cada copia guarda `SourceOccurredAtUtc`. Un evento más antiguo que el último aplicado se ignora, así que un `Updated` que llega antes que su `Created` no se pierde.
* **Duplicados:** los descarta el filtro de Inbox.
* **Fallos:** si un evento trae datos inválidos, el consumidor falla, el Inbox lo registra como fallido y la copia no cambia.
* Los eventos de activación, desactivación, borrado y restauración no se consumen todavía: `IsActive` refleja el último `Created`/`Updated`. El oficio no depende de ese estado.

Pendiente: sincronización inicial de los datos creados antes de que DocumentsService escuchara estos eventos (ADR-04, sección 6.2).

## Configuración

| Clave | Dónde |
|---|---|
| `ConnectionStrings:DocumentsDatabase` | `appsettings.json` (local) |
| `RabbitMq:Host`, `RabbitMq:VirtualHost` | `appsettings.json` |
| `RabbitMq:Username`, `RabbitMq:Password` | User Secrets o variables de entorno |
| `Token:SigningKey`, `Token:Issuer`, `Token:Audience` | User Secrets o variables de entorno (los mismos valores que el resto de servicios) |

## Migraciones

`DocumentsDbContextDesignTimeFactory` permite generarlas sin arrancar la Api ni tener secretos:

```bash
dotnet ef migrations add <Nombre> \
  -p src/services/SIA.DocumentsService/SIA.DocumentsService.Infrastructure \
  -s src/services/SIA.DocumentsService/SIA.DocumentsService.Infrastructure \
  -o Persistence/Migrations
```
