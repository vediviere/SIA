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
| `EducationalProgramId`, `AcademicPeriodId`, `TeacherId` | Alcance para los permisos de consulta (PLAN-09, sección 7). `TeacherId` solo en el oficio individual. Es el mismo en todas las versiones |
| `DataSnapshot` | Foto de datos de esa versión en JSON (ADR-04, sección 2.1) |
| `TemplateVersion` | Versión de plantilla con la que se emitió (ADR-04, sección 2.3) |
| `LetterheadId` | Membrete vigente en la fecha de emisión; no se puede borrar mientras un documento lo use |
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

## Generación del PDF (DOC-02, SIA-181)

El PDF se genera al descargar a partir de la **foto de datos** y del membrete vigente en la fecha del documento (ADR-04). Piezas:

| Pieza | Capa | Detalle |
|---|---|---|
| `AcademicLoadDocumentData` | Domain | Foto de datos del oficio (PLAN-09, sección 5): institución, periodo y sus fechas, programa, Jefe de División, docente, número de oficio y tipo de contratación (solo individual), asignaturas y actividades de apoyo. Valida que el oficio no salga incompleto. El formato 2 de la foto agregó el número y el tipo de contratación; las de formato 1 se siguen leyendo. |
| `AcademicLoadTotals` | Domain | Totales del PLAN-09: frente a grupo = teóricas + prácticas; total = frente a grupo + apoyo; los créditos van aparte y no se suman a las horas. |
| `IAcademicLoadDocumentRenderer` | Application | Genera el PDF con una versión de plantilla concreta. |
| `IDocumentDataSerializer` | Application | Guarda y lee la foto en JSON (`schemaVersion`, enums como texto). Al leer, se vuelven a validar los datos. |
| `MigraDocAcademicLoadRenderer` | Infrastructure | PDFsharp-MigraDoc 6.2.4 (MIT, versión fijada; ADR-04, sección 7). |
| `AcademicLoadTemplateV1` | Infrastructure | Diseño provisional del oficio individual y del general. Se conserva para regenerar lo que se emitió con ella; no se modifica. |
| `AcademicLoadTemplateV2` | Infrastructure | Plantilla vigente, basada en el formato institucional de referencia. Ver "Plantilla v2". |
| `DocumentFontResolver` | Infrastructure | Liberation Sans (SIL OFL 1.1, licencia en `Documents/Fonts`) incrustada en el ensamblado; no depende de las fuentes del servidor. |

Casos de uso:

* `RegisterAcademicLoadDocumentUseCase`: guarda una versión con su foto, la plantilla vigente y el membrete vigente en la fecha de emisión. Sin membrete vigente no se registra nada (`409`). Si la foto, el membrete y la plantilla son iguales a los de la versión vigente, no crea otra versión; si cambian, crea la siguiente y la anterior queda como histórico. Lo invocará el consumidor del evento de carga oficializada.
* `RenderDocumentUseCase`: regenera el PDF de una versión solo con lo guardado (su foto, su plantilla y su membrete). No usa datos actuales; si el membrete de esa versión no existe, no lo sustituye por otro. No autoriza: lo usa `DownloadDocumentUseCase` después de comprobar el permiso.

### Plantilla v2

* Conserva el orden y los textos del oficio en papel. Se aparta de él donde el PLAN-09 lo pide: muestra el periodo, y las horas teóricas, las prácticas y los créditos van en columnas separadas.
* **Oficio individual:** lleva el número de oficio capturado en la carga y el tipo de contratación del docente. La fecha límite del programa de trabajo es la misma que la de la instrumentación didáctica.
* **Oficio general:** usa el mismo estilo y no lleva número.
* No incluye copias (c.c.p.): los oficios son solo para el docente y el Jefe de División.
* **Membrete:** los logos, la dirección y la leyenda del año van en las imágenes. La cabecera se ajusta a 17.6 cm de ancho y 3.5 cm de alto como máximo; el pie, a 2.5 cm de alto. Si la imagen está dañada, el PDF no se genera.
* **Limitación:** las áreas (Dirección General, Subdirección Académica) y el lema son texto fijo de la plantilla. Antes de dar de alta otra institución deben pasar a ser datos del tenant.

## Consulta y descarga de oficios (DOC-02, SIA-181)

| Endpoint | Uso |
|---|---|
| `GET api/documents` | Oficios que el usuario puede consultar, del más reciente al más antiguo. Filtros opcionales: `academicPeriodId` e `includeSuperseded` (por omisión solo la versión vigente; con `true` agrega las históricas, RF-14 y RF-21) |
| `GET api/documents/{documentId}/pdf` | PDF de una versión, generado al momento (ADR-04). `404` si no existe o si el usuario no puede consultarla; `409` si falta el membrete con que se emitió |
| `GET api/documents/me` | Solo los oficios individuales del docente autenticado, con los mismos filtros. Requiere el rol `Teacher` |
| `GET api/documents/me/{documentId}/pdf` | PDF de un oficio individual propio. Responde `404` si no es suyo, aunque la cuenta pueda verlo como Jefe de División. Requiere el rol `Teacher` |

Permisos (PLAN-09, sección 7):

| Rol del token | Puede consultar |
|---|---|
| `Teacher` | Solo los oficios **individuales** cuyo docente es él (RF-11) |
| `DivisionHead` | Los oficios individuales y generales de los programas que tiene asociados (RF-09, RF-10 y RF-12) |
| Cualquier otro (incluido `Administrator`) | Nada: `403` |

Cómo se sabe quién es el usuario, sin llamar a otros servicios:

1. El `sub` del token se busca en `PersonAccountReferences` (vínculo cuenta → persona de PLAN-11, alimentado por `PersonAccountLinked` / `PersonAccountUnlinked` de AcademicStaff). Solo cuenta el vínculo vigente.
2. De esa persona salen sus docentes activos (`TeacherReferences`) y los programas donde es Jefe de División activo (`DivisionHeadReferences`).
3. Cada parte se usa solo si el token trae el rol correspondiente: una persona que es docente pero entra sin el rol `Teacher` no ve sus oficios por esa vía.

Reglas:

* **Docente que también es Jefe de División:** `api/documents` suma los dos alcances, así que incluye oficios de otros docentes de sus programas. Las rutas `api/documents/me` usan solo el alcance de docente; son las que debe usar el portal docente.
* No se reciben identificadores de docente ni de programa por la ruta: el alcance sale siempre de la cuenta del token.
* Un documento ajeno responde `404`, igual que uno inexistente, para no revelar que existe.
* El permiso del Jefe de División se evalúa con sus programas **actuales**: si deja de serlo, deja de ver los oficios de ese programa, incluidos los históricos.
* Todo se limita al tenant del token (filtro global del ADR-03).
* El frontend llega a estos endpoints por los BFF (TeacherBff usa las rutas `me` en TBFF-04, SIA-182; AdminBff pendiente).

Para revisar el diseño a mano, define `SIA_DOCUMENTS_SAMPLE_DIR` al correr las pruebas y se guardan en esa carpeta `oficio-individual.pdf`, `oficio-individual-carga-grande.pdf` y `oficio-general.pdf`, con datos ficticios.

## Membretes por tenant y vigencia (DOC-02, SIA-181)

Cada tenant registra su membrete con una **fecha de vigencia** (ADR-04, sección 2.2). Un documento usa el membrete con la vigencia más reciente que no sea posterior a su fecha, así un documento pasado conserva el suyo. Un membrete no se modifica: para cambiarlo se registra otro con una fecha nueva.

| Endpoint | Uso |
|---|---|
| `POST api/letterheads` | Registra un membrete (`multipart/form-data`): `ValidFrom`, `InstitutionName`, `Place`, `HeaderImage` (obligatoria) y `FooterImage` (opcional). `201`, `400` si los datos o la imagen no son válidos, `409` si ya existe esa fecha de vigencia |
| `GET api/letterheads` | Membretes del tenant, del más reciente al más antiguo (sin imágenes) |
| `GET api/letterheads/status` | Indica si el periodo vigente necesita membrete nuevo (`RequiresUpdate`); lo usa el frontend para el recordatorio |
| `GET api/letterheads/{id}/header-image`, `.../footer-image` | Descarga la imagen para revisarla |

Reglas:

* Todos los endpoints requieren el rol `Administrator` (provisional hasta la matriz de permisos, SIA-183) y operan solo sobre el tenant del token.
* **Imágenes:** PNG o JPEG de hasta 1 MB. El tipo se detecta por el contenido del archivo, no por la extensión ni por el tipo que declare el cliente; cualquier otro formato (incluido SVG) se rechaza.
* **Recordatorio:** `RequiresUpdate` es `true` si no hay membrete para hoy o si el membrete en uso empezó antes que el periodo académico vigente (tomado de las copias locales de AcademicService). Sin periodo vigente no se pide cambio.
* **Almacenamiento:** las imágenes se guardan en la tabla `Letterheads` (son pocas por tenant y semestre). Los listados no leen los bytes.
* El nombre de la institución y el lugar se capturan aquí porque TenancyService no publica eventos (ADR-04, sección 6.1).
* No se publica evento de integración: ningún otro servicio usa el membrete.
* El frontend debe llegar a estos endpoints a través del BFF administrativo (pendiente).

## Copias locales de datos de referencia (DOC-02, SIA-181)

Para armar la foto de datos sin llamar a otros servicios, DocumentsService guarda una copia mínima de los nombres y textos que usa el oficio (ADR-04, sección 6). DocumentsService **no es dueño** de estos datos; solo los lee al generar un documento.

| Tabla | Eventos que la alimentan | Datos |
|---|---|---|
| `PersonReferences` | `PersonCreated` / `PersonUpdated` (AcademicStaff) | Nombre, apellidos y grado académico. No se copian correo, teléfono ni número de empleado |
| `PersonAccountReferences` | `PersonAccountLinked` / `PersonAccountUnlinked` (AcademicStaff, PLAN-11) | Persona → cuenta (`UserId`); `IsActive` indica si el vínculo está vigente. Solo se usa para los permisos de consulta |
| `TeacherReferences` | `TeacherCreated` / `TeacherUpdated` (AcademicStaff) | Docente → persona y tipo de contratación. Las copias anteriores a esta columna la tienen vacía hasta el siguiente evento del docente |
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
