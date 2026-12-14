# TBFF-04 — Consultar documento de carga académica aprobada

## 1. Objetivo

Permitir que el docente autenticado consulte y descargue desde TeacherBff los oficios individuales de su carga académica aprobada.

**Tarea relacionada:** `SIA-182 — TBFF-04`. Depende de `DOC-02` (SIA-181), que expone la consulta y la descarga en DocumentsService, y de `GW-03`, que enruta `/api/teacher/{**}` hacia TeacherBff.

## 2. Recorrido

```text
Frontend docente
  → PublicGateway       /api/teacher/documents...   (JWT, CorrelationId; quita el prefijo /api/teacher)
  → TeacherBff          /documents...               (JWT, rol Teacher, CorrelationId)
  → DocumentsService    /api/documents/me...        (solo los oficios del docente de la cuenta y el tenant del token)
```

## 3. Endpoints

| Ruta pública | Ruta en TeacherBff | Respuesta |
|---|---|---|
| `GET /api/teacher/documents?academicPeriodId=&includeSuperseded=` | `GET /documents` | `200` con `TeacherDocumentResponse[]` |
| `GET /api/teacher/documents/{documentId}/pdf` | `GET /documents/{documentId:guid}/pdf` | `200` con el PDF (`application/pdf`) |

Ambos endpoints exigen un JWT válido con `tenant_id` y el rol `Teacher`.

`TeacherDocumentResponse`: `DocumentId`, `Version`, `Status` (`Current` o `Superseded`), `EducationalProgramId`, `AcademicPeriodId`, `CreatedAtUtc` y `SupersededAtUtc`.

Por omisión, la consulta devuelve solo la versión vigente de cada oficio. Con `includeSuperseded=true` se agregan las versiones históricas, que siguen disponibles (PLAN-09, RF-14 y RF-21).

## 4. Seguridad y reglas

- **Quién decide el acceso:** DocumentsService. Resuelve la cuenta (`sub`) y el tenant (`tenant_id`) del token y, en las rutas `api/documents/me`, solo entrega los oficios individuales del docente vinculado a esa cuenta (PLAN-09, RF-11). TeacherBff no recibe ni envía `TeacherId`, `UserId` ni `TenantId` por la ruta o por la query.
- **Propagación:** `RequestContextHandler` reenvía el mismo `Authorization: Bearer` y `X-Correlation-Id`. El `TenantId` viaja dentro del token: no se usa un encabezado de tenant aparte, porque nadie lo validaría y el token ya está firmado.
- **Sin acceso entre tenants:** el token determina el tenant y DocumentsService filtra por él. Un oficio de otro tenant responde igual que uno inexistente.
- **Solo oficios propios:** un docente que además es Jefe de División no ve en este portal el concentrado ni los oficios de otros docentes de sus programas, ni puede descargarlos: responden 404. `api/documents` sí los incluye, así que TeacherBff no debe usar esa ruta.
- **Solo cargas válidas:** DocumentsService solo registra oficios de cargas oficializadas (ADR-04). La versión vigente refleja la última carga aprobada.

## 5. Errores

| Caso | Estado | Código |
|---|---|---|
| Sin token o token sin `tenant_id` | 401 | `UNAUTHORIZED` |
| Token sin rol `Teacher` | 403 | `FORBIDDEN` |
| El oficio no existe, es de otro docente o de otro tenant | 404 | `RESOURCE_NOT_FOUND` |
| Falta el membrete con que se emitió el oficio | 409 | `CONFLICT` |
| DocumentsService responde con un error interno | 502 | `INTERNAL_SERVICE_ERROR` |
| DocumentsService no responde | 503 | `SERVICE_UNAVAILABLE` |

Todas las respuestas de error usan `ErrorResponse` con el `CorrelationId` de la solicitud.

## 6. Configuración

`Services:DocumentsService:BaseUrl`. En Development es `https://localhost:7281/` (`LOCAL_PORTS.md`). Para otros ambientes debe darse por configuración.

## 7. Archivos

| Archivo | Cambio |
|---|---|
| `Configuration/ServiceConfig.cs` | Constante `Documents` |
| `Extensions/ClientExtensions.cs` | Cliente tipado `IDocumentsClient` con `RequestContextHandler` |
| `Clients/Documents/*` | `IDocumentsClient`, `DocumentsClient` y DTOs de DocumentsService |
| `Contracts/Documents/TeacherDocumentResponse.cs` | Respuesta del BFF |
| `Controllers/Documents/TeacherDocumentsController.cs` | Endpoints de consulta y descarga |
| `appsettings.Development.json` | URL local de DocumentsService |

## 8. Pruebas

`tests/Bff/SIA.TeacherBff.Tests/Controllers/Documents/TeacherDocumentsControllerTests.cs` usa un DocumentsService simulado (`Support/FakeDocumentsService.cs`) en el pipeline real del cliente.

| Escenario | Resultado esperado |
|---|---|
| Consulta o descarga sin token | 401, sin llamar a DocumentsService |
| Token sin rol `Teacher` | 403, sin llamar a DocumentsService |
| Consulta con filtros | Llama a `api/documents/me` con la query, el Bearer y el CorrelationId |
| Consulta sin filtros | Llama a `api/documents/me` sin query |
| Descarga | Llama a `api/documents/me/{documentId}/pdf` y devuelve el PDF con su tipo y nombre de archivo |
| Oficio inexistente o ajeno | 404 `RESOURCE_NOT_FOUND` con el CorrelationId |
| DocumentsService responde 409 | 409 `CONFLICT` |
| DocumentsService con error 500 | 502 `INTERNAL_SERVICE_ERROR` |
| DocumentsService sin conexión | 503 `SERVICE_UNAVAILABLE` |

El caso de un docente que también es Jefe de División se prueba en DocumentsService (`DocumentsEndpointTests`), que es quien aplica la regla.

## 9. Pendiente para la validación de punta a punta

La prueba manual Gateway → TeacherBff → DocumentsService requiere que DocumentsService tenga oficios registrados, lo cual depende del evento de carga oficializada (SIA-204).
