# ADR-02 - Vínculo entre cuenta institucional y perfil de personal, y autenticación entre servicios con X-Service-Key

* Estado: Propuesto
* Fecha: 28 de noviembre de 2026
* Versión: 1.0
* Ámbito: `SIA.IdentityService` y `SIA.AcademicStaffService`
* Ticket: SIA-158

## 1. Contexto

`UserId` (IdentityService) y `PersonId` / `TeacherId` (AcademicStaffService) son identificadores independientes. Sin un vínculo explícito, `TeacherBff` no puede determinar qué perfil corresponde al usuario autenticado.

El vínculo debe respetar estas condiciones:

* Ningún servicio accede a la base de datos de otro ni usa sus entidades de dominio.
* No existen relaciones entre tenants distintos.
* Solo IdentityService sabe si una cuenta existe, a qué tenant pertenece, en qué estado está y qué roles tiene.

La operación interna de vinculación en AcademicStaffService recibe un `UserId` que ese servicio no puede verificar. El prefijo de ruta `/api/internal` no restringe el acceso: cualquier administrador con el permiso `Users.Manage` podría llamarla directamente y saltarse las validaciones de IdentityService.

La clave de firma JWT es simétrica y compartida entre servicios, por lo que no sirve para demostrar qué servicio origina una llamada.

## 2. Decisiones

### 2.1. AcademicStaffService es propietario del vínculo

El vínculo se guarda en `Person.UserId`, opcional y uno a uno. La unicidad es `(TenantId, UserId)`. IdentityService no guarda `PersonId` ni identificadores de perfil.

### 2.2. IdentityService orquesta por HTTP síncrono

La dirección es `administrador → IdentityService → AcademicStaffService`. IdentityService valida la cuenta antes de llamar; AcademicStaffService valida la persona antes de persistir.

El correo de la cuenta debe coincidir con el correo institucional de la persona (`Person.Email`), sin distinguir mayúsculas ni espacios en los extremos. IdentityService envía el correo de la cuenta en la llamada interna y AcademicStaffService compara; si no coincide, responde `409`. El correo no se incluye en logs, mensajes de error ni eventos.

La unicidad `(TenantId, UserId)` no basta para impedir vínculos entre tenants. Esa garantía depende de la validación de IdentityService y de que la operación interna solo acepte llamadas de IdentityService (2.3).

### 2.3. Las operaciones internas de vinculación exigen X-Service-Key

Las operaciones que crean o eliminan el vínculo exigen dos credenciales:

| Credencial | Qué demuestra |
|---|---|
| `Authorization: Bearer <token del administrador>` | Quién actúa, en qué tenant y con qué permiso (`Users.Manage`) |
| `X-Service-Key: <secreto>` | Que la llamada proviene de IdentityService |

Reglas:

* La clave es un secreto dedicado a la relación IdentityService → AcademicStaffService. No se reutiliza la clave JWT ni la clave de otra integración.
* La clave se guarda en User Secrets, variables de entorno o Key Vault. Nunca en `appsettings` ni en el repositorio.
* La clave tiene al menos 256 bits generados aleatoriamente.
* AcademicStaffService compara en tiempo constante.
* AcademicStaffService acepta dos claves vigentes a la vez para rotarlas sin interrupción, configuradas en `ServiceAuthentication:IdentityService:Keys`.
* Falla cerrado: sin clave configurada, las operaciones de vinculación se rechazan.
* Una clave ausente o incorrecta produce `403 Forbidden`.
* La clave nunca se registra en logs ni se devuelve en respuestas.
* IdentityService solo la envía en el cliente HTTP de AcademicStaffService, igual que el token propagado. Ese cliente no sigue redirecciones y usa HTTPS fuera del entorno de desarrollo.
* La clave no se exige en `GET /api/internal/staff-profiles/me`, que se autoriza con el token del propio usuario.

Este ADR autoriza el patrón únicamente para esta integración. Usarlo en otra requiere revisar esta decisión.

### 2.4. El vínculo se puede eliminar

Existe una operación de desvinculación con las mismas credenciales que la vinculación.

### 2.5. Los cambios del vínculo publican eventos

AcademicStaffService publica mediante Outbox, en la misma transacción que el cambio:

* `PersonAccountLinkedIntegrationEvent.v1`
* `PersonAccountUnlinkedIntegrationEvent.v1`

Ambos llevan `EventId`, `CorrelationId`, `OccurredAtUtc`, `TenantId`, `Version`, `PersonId` y `UserId`, además de `LinkedByUserId` o `UnlinkedByUserId`. Una repetición idempotente no publica eventos.

### 2.6. Los fallos de AcademicStaffService se responden con 503 o 502

| Situación | Respuesta de IdentityService |
|---|---|
| Timeout o AcademicStaffService inalcanzable | `503 Service Unavailable` |
| AcademicStaffService responde `401`, `403` o `5xx` | `502 Bad Gateway`, con log de error |
| AcademicStaffService responde `400` o un estado no previsto | `502 Bad Gateway`, con log de error |
| AcademicStaffService responde `200` con un cuerpo inválido | `502 Bad Gateway`, con log de error |
| AcademicStaffService responde `404` | Se propaga como `404 Not Found` |
| AcademicStaffService responde `409` | Se propaga como `409 Conflict` |

La llamada tiene un timeout de 5 segundos y no se reintenta automáticamente.

Las respuestas `503` y `502` se producen mediante un manejador de excepciones propio del servicio, registrado antes del global. No se modifica `SIA.BuildingBlocks`.

## 3. Alternativas consideradas

### 3.1. Proyección local de cuentas en AcademicStaffService

AcademicStaffService consumiría eventos de IdentityService y validaría el vínculo contra una copia local. Elimina la llamada síncrona y el secreto, pero exige proyección, consumidores con Inbox, carga inicial y eventos de bloqueo y desactivación que hoy no existen. Para un alta administrativa de bajo volumen, el costo supera el beneficio.

Conviene reconsiderarla si AcademicStaffService necesita reaccionar a cambios de cuentas para otros procesos.

### 3.2. IdentityService como propietario del vínculo

IdentityService tendría que guardar `PersonId` y validar información de otro dominio. Se descarta.

### 3.3. Otros mecanismos de autenticación entre servicios

| Mecanismo | Motivo para no adoptarlo ahora |
|---|---|
| Token de servicio o aserción firmada | Requiere emisión, validación y claves que la plataforma no tiene |
| mTLS | Depende de infraestructura de certificados no definida |
| Restricción solo por red o gateway | No es verificable desde la aplicación ni en desarrollo local |

## 4. Consecuencias

### 4.1. Positivas

* Respuesta inmediata y validación contra datos actuales de la cuenta.
* Un administrador no puede saltarse las validaciones llamando directamente a AcademicStaffService.
* No requiere infraestructura nueva.

### 4.2. Compromisos

* La vinculación depende de que ambos servicios estén disponibles.
* Hay un secreto más que provisionar y rotar en cada entorno.
* La clave identifica al servicio, no a la petición: quien la obtenga y tenga además un token con `Users.Manage` puede saltarse la validación de IdentityService.
* AcademicStaffService confía en la validación de IdentityService; no puede comprobar el tenant de la cuenta.
* El vínculo no se elimina al bloquear una cuenta o revocar un rol. Los consumidores deben exigir el rol del token además del identificador de perfil.
* Desactivar una persona no elimina el vínculo; solo deja de resolverse.
* El correo de la cuenta viaja en la llamada interna. La coincidencia se comprueba al vincular; un cambio posterior de correo no elimina el vínculo.
* El evento es el registro de auditoría del vínculo; no se agrega una bitácora aparte.
* Las cuentas existentes las vincula manualmente el administrador.
* La exposición mediante `AdminBff` queda fuera de este alcance.

### 4.3. Riesgos aceptados

* Bloquear una cuenta o revocar un rol no elimina el vínculo, y un access token emitido antes del cambio sigue siendo válido hasta que expira. Durante ese intervalo, una cuenta bloqueada puede seguir resolviendo su perfil, y un rol revocado sigue presente en el token. Una cuenta bloqueada conserva acceso como máximo 5 minutos (`Token:ExpirationMinutes`), más el `ClockSkew` configurado en el servicio que valida el token, porque `RefreshUseCase` rechaza cuentas inactivas: el refresh token, vigente 7 días (`RefreshTokenExpirationDays`), no permite extender ese acceso. El `ClockSkew` es de 30 segundos en `AcademicStaffService` y `TeacherBff`; `AcademicService` y `ReportingService` no lo configuran, por lo que en ellos rige el valor por defecto de 5 minutos. Alargar la duración del access token amplía el riesgo.

## 5. Condiciones para liberar

Los controllers de personal de AcademicStaffService exigen solo autenticación, sin rol ni política. Con el vínculo, un usuario autenticado podría crearse un perfil y obtenerlo como propio. Además, mientras cualquier usuario autenticado pueda modificar `Person.Email`, la comprobación de correo no es una garantía. Se corrige en un ticket aparte que bloquea la liberación de SIA-158.

## 6. Estado de la decisión

Propuesto. La implementación es parcial y no cumple todavía las secciones 2.1 (unicidad por tenant), 2.3, 2.4, 2.5 y 2.6.
