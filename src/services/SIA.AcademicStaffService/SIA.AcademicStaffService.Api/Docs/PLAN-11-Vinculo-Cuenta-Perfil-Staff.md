# PLAN-11 Vínculo entre cuenta institucional y perfil de staff

* Ticket: SIA-158
* Servicio propietario: `AcademicStaffService`
* Servicio que orquesta: `IdentityService`
* Decisión de arquitectura: `docs/architecture/ADR-02-staff-account-link.md` (Propuesto)
* Estado: implementado (pasos 0 a 7). La liberación sigue condicionada a SIA-183 (sección 13)

## 1. Objetivo

Relacionar de forma segura una cuenta institucional (`UserId`) con la persona del personal académico (`PersonId`), para que un usuario autenticado pueda resolver sus perfiles de docente, coordinador o responsable de división.

```text
JWT → UserId → Person → TeacherId / CoordinatorId / DivisionHeadIds → TeacherBff
```

## 2. Alcance

### Incluye

* Vincular una cuenta con una persona.
* Desvincularlas.
* Resolver los perfiles del usuario autenticado.
* Validaciones de cuenta, rol, persona, tenant y coincidencia de correo.
* Vinculación manual, por el administrador, de las cuentas existentes.
* Autenticación entre servicios con `X-Service-Key`.
* Eventos de vinculación y desvinculación.
* Migración de `Person.UserId`.

### No incluye

* La integración en `TeacherBff`.
* La exposición mediante `AdminBff`, que va en un ticket aparte.
* Pantallas de administración.
* Vinculación de cuentas de alumnos.
* Desvinculación automática al bloquear una cuenta, revocar un rol o desactivar una persona.
* Carga masiva de vínculos.
* La corrección de permisos de los controllers de staff, que va en un ticket aparte (sección 13).

## 3. Conceptos funcionales

| Concepto | Significado | Propietario |
|---|---|---|
| Cuenta (`UserId`) | Acceso al sistema, con estado y roles | `IdentityService` |
| Persona (`PersonId`) | Integrante del personal académico | `AcademicStaffService` |
| Perfil | `Teacher`, `Coordinator` o `DivisionHead` de una persona | `AcademicStaffService` |
| Vínculo | `Person.UserId`, opcional y uno a uno dentro del tenant | `AcademicStaffService` |
| Rol de staff | `Teacher`, `Coordinator` o `DivisionHead` asignado y no revocado | `IdentityService` |

`UserId`, `PersonId` y `TeacherId` son identificadores distintos. Un rol no es un perfil.

## 4. Reglas de negocio

### Vincular

1. Solo puede vincular un usuario con el permiso `Users.Manage`.
2. `TenantId` y el actor se toman del token, nunca del cuerpo ni de la ruta.
3. La cuenta debe existir y pertenecer al tenant del administrador; en caso contrario, `404`.
4. La cuenta debe estar en estado `Active`; si está `Locked` o `Inactive`, `409`.
5. La cuenta debe tener al menos un rol de staff; en caso contrario, `409`.
6. La persona debe existir en el tenant; en caso contrario, `404`.
7. La persona debe estar activa; en caso contrario, `409`, incluso si el vínculo ya existe.
8. El correo de la cuenta debe coincidir con `Person.Email`, sin distinguir mayúsculas ni espacios en los extremos; si no coincide, `409`, incluso si el vínculo ya existe.
9. Una persona solo puede tener una cuenta; intentar vincular otra produce `409`.
10. Dentro de un tenant, una cuenta solo puede estar en una persona; la unicidad es `(TenantId, UserId)`.
11. Repetir un vínculo existente que cumple las validaciones responde `200` con `linked: false`, sin modificar datos ni publicar eventos.
12. Dos solicitudes concurrentes no producen `500`: la que pierde recibe `200` si pedía el mismo vínculo, o `409` si pedía otro.
13. Vincular solo modifica `UserId` y `UpdatedAtUtc`; no puede revertir cambios concurrentes de otros datos de la persona.
14. Actualizar, activar o desactivar una persona en conflicto concurrente con una vinculación responde `409`, no `500`.

### Desvincular

15. Exige el permiso `Users.Manage` y que la cuenta exista en el tenant. No exige cuenta activa, rol de staff, persona activa ni coincidencia de correo.
16. Si la persona no existe en el tenant, `404`.
17. Si la persona está vinculada con la cuenta indicada, se elimina el vínculo y se responde `204`.
18. Si la persona no tiene vínculo, se responde `204` sin publicar eventos.
19. Si la persona está vinculada con otra cuenta, `409` y no se modifica nada.

### Resolver el perfil propio

20. Solo se resuelve el perfil de la cuenta del token (`sub`) dentro de su tenant (`tenant_id`).
21. Sin vínculo o con la persona inactiva, `404`.
22. Solo se devuelven perfiles activos.
23. El consumidor debe exigir el rol del token además del identificador de perfil.
24. Desactivar una persona o cambiar su correo no elimina el vínculo.

### Autenticación y comunicación entre servicios

25. Las operaciones internas de vinculación y desvinculación exigen el token del administrador y `X-Service-Key`.
26. Clave ausente o incorrecta: `403`. Sin clave configurada, las operaciones se rechazan.
27. Se aceptan dos claves vigentes para rotarlas.
28. La clave, el token y el correo no se registran en logs ni se devuelven en mensajes de error.
29. La llamada de `IdentityService` tiene un timeout de 5 segundos y no se reintenta automáticamente.

## 5. Estados y transiciones

| Estado actual | Operación | Quién | Estado resultante | Evento |
|---|---|---|---|---|
| Sin vínculo | Vincular | Administrador | Vinculada | `PersonAccountLinked` |
| Vinculada con la cuenta A | Vincular A | Administrador | Sin cambio | Ninguno |
| Vinculada con la cuenta A | Vincular B | Administrador | Sin cambio (`409`) | Ninguno |
| Vinculada con la cuenta A | Desvincular A | Administrador | Sin vínculo | `PersonAccountUnlinked` |
| Vinculada con la cuenta A | Desvincular B | Administrador | Sin cambio (`409`) | Ninguno |
| Sin vínculo | Desvincular | Administrador | Sin cambio | Ninguno |

Bloquear la cuenta, revocar un rol o desactivar la persona no cambia el estado del vínculo. Ver el riesgo aceptado en el ADR-02, sección 4.3.

## 6. Flujos

### 6.1 Vincular

```text
Administrador
   │ PUT /api/users/{userId}/staff-profile { personId }
   ▼
IdentityService ── valida cuenta, tenant, estado y rol
   │ PUT /api/internal/persons/{personId}/account-link { userId, email }
   ▼
AcademicStaffService ── valida clave, permiso, persona, correo y unicidad
   │ guarda vínculo + Outbox en la misma transacción
   ▼
200 { userId, personId, linked: true }
```

Ejemplo: la administradora del tenant A vincula la cuenta activa con rol `Teacher` con la persona del empleado `D-102`. A partir de ese momento, `staff-profiles/me` le devuelve su `PersonId` y su `TeacherId`.

### 6.2 Desvincular

`Administrador → DELETE /api/users/{userId}/staff-profile/{personId} → IdentityService → DELETE /api/internal/persons/{personId}/account-link/{userId} → 204`

### 6.3 Corregir un vínculo equivocado

1. Desvincular la cuenta de la persona incorrecta.
2. Vincularla con la persona correcta.

No existe una operación de reemplazo. Entre ambos pasos la cuenta queda sin perfil.

### 6.4 Alternos

| Situación | Resultado |
|---|---|
| Cuenta de otro tenant | `404`, sin llamar a `AcademicStaffService` |
| Cuenta bloqueada o sin rol de staff | `409`, sin llamar a `AcademicStaffService` |
| Persona de otro tenant | `404` |
| El correo de la cuenta no coincide con el de la persona | `409` |
| `AcademicStaffService` inalcanzable o sin respuesta en 5 segundos | `503`, sin reintento |
| Clave mal configurada | `AcademicStaffService` responde `403`; `IdentityService` responde `502` y registra el error |

Tras un `503` por timeout el cambio pudo haberse aplicado. Reintentar es seguro porque ambas operaciones son idempotentes.

## 7. Responsabilidad entre servicios

| Responsabilidad | Servicio |
|---|---|
| Validar cuenta, tenant de la cuenta, estado y roles | `IdentityService` |
| Iniciar la vinculación y desvinculación | `IdentityService` |
| Guardar el vínculo, garantizar unicidad y publicar eventos | `AcademicStaffService` |
| Validar persona y su tenant | `AcademicStaffService` |
| Comparar el correo de la cuenta (enviado por Identity) con `Person.Email` | `AcademicStaffService` |
| Resolver perfiles del usuario | `AcademicStaffService` |

* La comunicación es HTTP síncrona `IdentityService → AcademicStaffService`.
* `IdentityService` no guarda `PersonId` y define sus propios DTOs; no referencia proyectos de `AcademicStaffService`.
* `AcademicStaffService` no llama a `IdentityService`.

### Configuración

| Servicio | Clave | Contenido |
|---|---|---|
| Identity | `Services:AcademicStaffService:BaseUrl` | URL del servicio |
| Identity | `Services:AcademicStaffService:ServiceKey` | Secreto vigente |
| AcademicStaff | `ServiceAuthentication:IdentityService:Keys` | Hasta dos secretos |

Los secretos van en User Secrets, variables de entorno o Key Vault.

### Migración de `Person.UserId`

Migración `AddPersonUserId` en `AcademicStaffService`:

* columna `UserId`, `uniqueidentifier`, nullable, en la tabla de personas;
* índice único filtrado `(TenantId, UserId)` donde `UserId IS NOT NULL`;
* sin carga inicial: las personas existentes quedan sin vínculo;
* cambio aditivo, sin pérdida de datos.

```bash
dotnet ef migrations add AddPersonUserId \
  -p src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Infrastructure \
  -s src/services/SIA.AcademicStaffService/SIA.AcademicStaffService.Api
```

La migración debe aplicarse antes de desplegar el código que usa la columna.

Implementada en SIA-187 como `20261201204624_AddPersonUserId`. La migración excluye a mano la FK sombra `TeacherCompetencies.TeacherId1`, que EF genera por la configuración de `TeacherCompetency` y es ajena a esta feature; mientras esa configuración no se corrija, `dotnet ef migrations has-pending-model-changes` reporta cambios pendientes y cualquier migración nueva del servicio volverá a incluirla.

`UserId` es token de concurrencia. Las operaciones existentes sobre `Person` (actualizar, activar, desactivar) pueden detectar un conflicto si coinciden con una vinculación; deben responder `409` y no `500`.

Implementado en SIA-187: `PersonDataStore` convierte `DbUpdateConcurrencyException` en `PersonConcurrencyConflictException` (`409`) al actualizar, activar, desactivar o vincular. La violación del índice único por dos vinculaciones simultáneas (`DbUpdateException`) se resuelve en el paso 2 (regla 12).

Implementado en el paso 2 (SIA-158, parte A):

* Vincular y desvincular escriben solo `UserId` y `UpdatedAtUtc` (regla 13): la persona viene rastreada desde la consulta y no se llama a `Update()`, que marcaría todas las columnas.
* El vínculo y su evento (`PersonAccountLinked` o `PersonAccountUnlinked`) se guardan en el mismo `SaveChangesAsync`. Si falla, el mensaje del Outbox se retira del contexto.
* Regla 12: si otra solicitud cambió la persona primero (`DbUpdateConcurrencyException`), el caso de uso vuelve a leerla; si quedó con el mismo vínculo responde `200` con `linked: false`, y si quedó con otro, `409`. Si otra persona del tenant tomó la misma cuenta (índice único, errores 2601/2627 de SQL Server), responde `409` (`UserAlreadyLinkedException`).
* Desvincular simultáneamente: quien pierde recibe `204` si la persona ya quedó sin vínculo.

## 8. Contratos HTTP

Los errores usan `ProblemDetails`. Todas las operaciones aceptan y devuelven `X-Correlation-Id`.

### 8.1 IdentityService (público, política `Users.Manage`)

**`PUT /api/users/{userId:guid}/staff-profile`**

```json
// Request
{ "personId": "00000000-0000-0000-0000-000000000000" }

// 200
{ "userId": "…", "personId": "…", "linked": true }
```

**`DELETE /api/users/{userId:guid}/staff-profile/{personId:guid}`** → `204`

| Estado | Caso |
|---|---|
| `400` | Identificadores no válidos |
| `401` / `403` | Sin autenticación o sin permiso |
| `404` | Cuenta inexistente en el tenant, o `404` de `AcademicStaffService` |
| `409` | Cuenta no activa o sin rol de staff (al vincular), o `409` de `AcademicStaffService`, incluido el correo que no coincide |
| `502` | `AcademicStaffService` responde `400`, `401`, `403`, `5xx`, un estado no previsto o un `200` con cuerpo inválido; se registra un error |
| `503` | Timeout o `AcademicStaffService` inalcanzable |

### 8.2 AcademicStaffService (interno, `Users.Manage` + `X-Service-Key`)

**`PUT /api/internal/persons/{personId:guid}/account-link`**

```json
// Request
{ "userId": "00000000-0000-0000-0000-000000000000", "email": "persona@institucion.edu" }

// 200
{ "personId": "…", "userId": "…", "linked": true }
```

**`DELETE /api/internal/persons/{personId:guid}/account-link/{userId:guid}`** → `204`

| Estado | Caso |
|---|---|
| `400` | Identificadores no válidos |
| `401` | Sin token o token no válido |
| `403` | Sin permiso, o clave ausente o incorrecta |
| `404` | Persona inexistente en el tenant |
| `409` | Persona inactiva o correo que no coincide (al vincular), o conflicto de vínculo |

### 8.3 Perfil propio (AcademicStaffService, usuario autenticado)

**`GET /api/internal/staff-profiles/me`**

```json
// 200
{
  "userId": "…",
  "personId": "…",
  "teacherId": "…",
  "coordinatorId": null,
  "divisionHeadIds": []
}
```

| Estado | Caso |
|---|---|
| `401` | Sin token o token no válido |
| `404` | Sin vínculo o persona inactiva |

No exige `X-Service-Key`.

## 9. Eventos de integración

Publicados por `AcademicStaffService` mediante Outbox, en la misma transacción que el cambio, y registrados en su `OutboxEventRegistry`. Actualmente ningún servicio los consume.

| Constante | Nombre | Cuándo |
|---|---|---|
| `PersonAccountLinkedV1` | `PersonAccountLinkedIntegrationEvent.v1` | Se crea un vínculo |
| `PersonAccountUnlinkedV1` | `PersonAccountUnlinkedIntegrationEvent.v1` | Se elimina un vínculo |

| Campo | Linked | Unlinked |
|---|---|---|
| `EventId`, `CorrelationId`, `OccurredAtUtc`, `TenantId`, `Version` | Sí | Sí |
| `PersonId`, `UserId` | Sí | Sí |
| `LinkedByUserId` | Sí | No |
| `UnlinkedByUserId` | No | Sí |

## 10. Validación y trazabilidad

* **Quién:** el `sub` del token del administrador, publicado en el evento.
* **Cuándo:** `OccurredAtUtc` del evento y `UpdatedAtUtc` de la persona.
* **Auditoría:** el evento es suficiente; no se agrega una bitácora aparte.
* **Correlación:** `IdentityService` toma `X-Correlation-Id` o genera uno, lo envía a `AcademicStaffService` y este lo incluye en el evento.
* **Errores:** los `502` se registran como error con el estado remoto y la correlación, sin token, clave ni cuerpo.

### Pruebas requeridas

| Ámbito | Casos mínimos |
|---|---|
| Dominio `Person` | Vincular, repetir, vincular otra cuenta, desvincular, desvincular sin vínculo, desvincular otra cuenta |
| Casos de uso AcademicStaff | Reglas 6 a 19, incluido correo con distinta capitalización y correo distinto; evento con `TenantId`, `CorrelationId` y actor; ausencia de evento en repeticiones |
| Casos de uso Identity | Reglas 3 a 5 y 15; que no se llame al cliente cuando la validación falla; que envíe el correo de la cuenta |
| Cliente HTTP | `404`, `409`, `400`, `401`, `403`, `500`, estado no previsto, cuerpo inválido, timeout de 5 segundos sin reintento, servicio inalcanzable y headers enviados |
| Autorización (`WebApplicationFactory`) | Sin token, sin permiso, sin clave, clave incorrecta, segunda clave válida, sin clave configurada |
| Persistencia | Unicidad por tenant, concurrencia, Outbox en la misma transacción |
| `staff-profiles/me` | Aislamiento por tenant, persona inactiva, perfiles inactivos, varios `DivisionHead` |

Los fakes deben respetar `TenantId` y `UserId`. `FakePersonDataStore` ya lo hace (SIA-187); los fakes que agreguen los pasos siguientes deben cumplirlo también.

## 11. Criterios de aceptación

Entre corchetes, el criterio de SIA-158 que cubre.

1. **Vinculación** [1]
   Dado un administrador, una cuenta activa con rol de staff y una persona activa sin vínculo de su tenant, cuando vincula, entonces recibe `200` con `linked: true` y se publica `PersonAccountLinked`.
2. **Tenant** [2, 3]
   Dado una cuenta o una persona de otro tenant, cuando se intenta vincular, entonces se responde `404` y no se guarda nada.
3. **Sin atajo** [3]
   Dado un administrador que llama directamente a `AcademicStaffService` sin la clave, cuando intenta vincular o desvincular, entonces recibe `403`.
4. **Resolución** [4]
   Dado un usuario vinculado con perfil docente activo, cuando consulta `staff-profiles/me`, entonces recibe su `TeacherId` sin que ningún consumidor acceda a bases de datos.
5. **Roles** [5]
   Dado un vínculo creado o eliminado, cuando termina la operación, entonces los roles de la cuenta no cambian.
6. **Cuenta no elegible**
   Dado una cuenta bloqueada, inactiva o sin rol de staff, cuando se intenta vincular, entonces se responde `409`.
7. **Persona inactiva**
   Dado una persona inactiva, cuando se intenta vincular, entonces se responde `409`.
8. **Idempotencia**
   Dado un vínculo existente, cuando se repite, entonces se responde `200` con `linked: false` y no se publica evento.
9. **Desvinculación**
   Dado un vínculo existente, cuando se desvincula, entonces se responde `204`, se publica `PersonAccountUnlinked` y la cuenta puede vincularse de nuevo.
10. **Servicio caído**
    Dado `AcademicStaffService` inalcanzable, cuando se intenta vincular, entonces `IdentityService` responde `503`.
11. **Pruebas** [6]
    Dada la implementación terminada, cuando se ejecutan las pruebas afectadas y las de arquitectura, entonces pasan sin warnings nuevos.
12. **Correo distinto**
    Dado una cuenta cuyo correo no coincide con el de la persona, cuando se intenta vincular, entonces se responde `409` y no se guarda nada.

El criterio 7 de SIA-158 (definir dirección y contrato antes de implementar) se cubre con el ADR-02 y este documento. Ya existe código previo a la decisión, que debe ajustarse a ella.

## 12. Preguntas abiertas

Ninguna. Las planteadas se resolvieron así:

| Tema | Decisión |
|---|---|
| Identidad cuenta–persona | El correo debe coincidir; si no, `409` |
| Desactivar una persona | No elimina el vínculo; solo deja de resolverse |
| Timeout y reintentos | 5 segundos, sin reintentos automáticos |
| `AdminBff` | Fuera de alcance; ticket aparte |
| Cuentas existentes | Las vincula manualmente el administrador |
| Auditoría | El evento es suficiente |
| Claves de servicio | `ServiceAuthentication:IdentityService:Keys` |
| Concurrencia sobre `Person` | `409` |
| Migración | Sin carga inicial |

### Tensiones con las reglas de arquitectura

| Tema | Tensión | Tratamiento |
|---|---|---|
| Llamada síncrona | Acopla la disponibilidad de ambos servicios | Aceptada en ADR-02; `503` explícito |
| `X-Service-Key` | Patrón nuevo de seguridad entre servicios | ADR-02, limitado a esta integración; requiere revisión de senior |
| Confianza entre servicios | `AcademicStaffService` no puede verificar el tenant ni el correo de la cuenta | Depende de `IdentityService` y de la clave |
| Rol y perfil | La comprobación conjunta queda en cada consumidor | Debe ser autorización, sin reglas institucionales en el BFF (Regla 7) |
| Pruebas de arquitectura | Hoy falla una regla por `IndicatorService`, ajena a esta feature | Ticket aparte; necesario para cumplir la Definition of Done |

## 13. Condición de liberación: ticket de permisos

**SIA-158 no se libera mientras este ticket esté abierto.** Registrado en Jira como SIA-183.

* **Título:** Restringir por rol los endpoints de personal en `AcademicStaffService`.
* **Problema:** los controllers de `Persons`, `Teachers`, `Coordinators`, `DivisionHeads` y `TeacherCompetencies` exigen solo autenticación, también en escrituras. Con el vínculo, un usuario podría crearse un perfil y obtenerlo como propio, o cambiar `Person.Email` y anular la comprobación de correo. La deuda es anterior a esta feature.
* **Alcance:** definir qué rol o permiso exige cada operación, incluidas las lecturas con datos personales, y revisar los consumidores que hoy propagan el token del usuario.
* **Criterio de aceptación:** dado un usuario autenticado sin el permiso requerido, cuando escribe o consulta datos personales, entonces recibe `403`.
* **Relación:** bloquea a SIA-158.

## 14. Plan de trabajo

### Pasos dentro de SIA-158

| Paso | Contenido | Servicio | Tamaño | `junior-friendly` | Depende de |
|---|---|---|---|---|---|
| 0 | Retirar la reindentación y el BOM ajenos a la feature (**cumplido**: las ramas nuevas parten de `develop` sin ese ruido) | AcademicStaff | S | Sí | — |
| 1 | Persistencia del vínculo: dominio, unicidad por tenant, concurrencia y migración (**hecho en SIA-187**) | AcademicStaff | M | No | 0 |
| 2 | Vincular y desvincular con validación de correo, eventos y Outbox (**hecho**, parte A) | AcademicStaff | M | No | 1 |
| 3 | Endpoints internos protegidos con `X-Service-Key` (**hecho**, parte A) | AcademicStaff | M | No | 2 |
| 4 | `staff-profiles/me`: solo activos y errores `ProblemDetails` (**hecho**, parte A) | AcademicStaff | S | Sí | 1 |
| 5 | Cliente HTTP, timeout, registro en DI, errores `502`/`503` y warning `NU1510` (**hecho**, parte B) | Identity | M | No | Contratos de 3 |
| 6 | Endpoints y casos de uso de vinculación y desvinculación (**hecho**, parte B) | Identity | M | No | 5 |
| 7 | Pruebas de integración y autorización de extremo a extremo (**hecho**: `tests/integration/SIA.StaffAccountLink.IntegrationTests`) | Ambos | M | No | 3, 4, 6 |

Tamaños: S hasta un día; M de dos a tres días. Cada paso incluye sus pruebas unitarias.

### Tickets aparte

| Ticket | Relación con SIA-158 |
|---|---|
| SIA-183: Permisos de los endpoints de personal | La bloquea |
| SIA-184: Exposición de la vinculación en `AdminBff` | Posterior |
| SIA-187: Migración `AddPersonUserId` con unicidad por tenant | Cubre el paso 1 |
| `.editorconfig` del repositorio | Independiente |
| Prueba de arquitectura que falla por `IndicatorService` | Independiente; afecta la Definition of Done |
