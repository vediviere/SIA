# ADR-03 - Filtro global de tenant en persistencia y evaluación de Row-Level Security

* Estado: Aceptado (piloto en AcademicStaffService)
* Fecha: 1 de diciembre de 2026
* Versión: 1.1
* Ámbito: `SIA.BuildingBlocks` y servicios con datos por tenant
* Ticket: SIA-135 (SEC-07)

## 1. Contexto

El aislamiento entre tenants depende hoy de que **cada consulta** filtre por `TenantId` a mano. No existe ningún `HasQueryFilter` en el repositorio. Un solo `Where` olvidado basta para devolver datos de otro tenant; el riesgo crece con cada servicio y cada desarrollador nuevo.

Inventario al 1 de diciembre de 2026:

| Servicio | Entidades con `TenantId` | Contexto de tenant actual |
|---|---|---|
| SchedulingService | 12 | `ITenantContext` propio |
| AcademicService | 6 | Claim leído en cada controller |
| AcademicStaffService | 5 | `ITenantContext` propio |
| SchoolControlService | 2 | Claim leído en cada controller |
| WorkflowService | 2 | `ITenantContext` propio |
| IdentityService | 1 (`User`) | Claim leído en el controller |

Además, hay consultas que **no tienen `HttpContext`** y obtienen el tenant de otra fuente:

* Consumidores de MassTransit: `SubmittedConsumer` (Workflow), `ApprovedConsumer` y `CorrectionRequiredConsumer` (Scheduling), `SubjectCreatedConsumer` (SchoolControl) y los de Reporting. El tenant viene en el evento.
* `OutboxPublisherService` (BuildingBlocks.Messaging): procesa mensajes de todos los tenants.

Y consultas **cross-tenant por diseño**:

* IdentityService resuelve la cuenta por correo en el login y en la contraseña inicial, antes de conocer el tenant.
* TenancyService administra los propios tenants.

## 2. Decisión propuesta

### 2.1. Marca de entidad

`SIA.BuildingBlocks.Domain` define:

```csharp
public interface ITenantOwned
{
    Guid TenantId { get; }
}
```

Las entidades con datos de un tenant la implementan. Es una marca: no agrega comportamiento ni dependencias al dominio.

### 2.2. Proveedor del tenant actual

`SIA.BuildingBlocks.Application` define un contrato único:

```csharp
public interface ICurrentTenant
{
    Guid? TenantId { get; }
}
```

Implementaciones en `SIA.BuildingBlocks.Infrastructure`:

* **Solicitud HTTP:** toma el claim `tenant_id` del token. Sin claim válido, `TenantId` es `null`.
* **Consumidor o proceso en segundo plano:** un `TenantScope` que el consumidor fija con el `TenantId` del evento antes de consultar (`using (tenantScope.Begin(message.TenantId)) { ... }`).

Los `ITenantContext` de cada servicio se mantienen como adaptadores sobre `ICurrentTenant` y se retiran en una tarea aparte.

### 2.3. Filtro global en el DbContext

Una extensión de `SIA.BuildingBlocks.Infrastructure` aplica el filtro a **todas** las entidades `ITenantOwned` del modelo:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ApplyConfigurationsFromAssembly(...);
    modelBuilder.ApplyTenantQueryFilters(this);   // usa CurrentTenantId del DbContext
}
```

* El filtro referencia una propiedad del `DbContext` (`CurrentTenantId`), no una constante, para que EF lo evalúe por solicitud sin reconstruir el modelo.
* **Falla cerrado:** si no hay tenant, el filtro no devuelve filas. Olvidar fijar el tenant produce "no encontrado", nunca datos de otro tenant.
* Se usa un **filtro con nombre** (`"Tenant"`), que EF Core 10 soporta, para poder combinarlo con otros filtros (borrado lógico, por ejemplo) e ignorar solo este cuando haga falta.

### 2.4. Guardas de escritura

Un interceptor de `SaveChanges` verifica que toda entidad `ITenantOwned` agregada o modificada tenga el `TenantId` del contexto actual. Si no coincide, lanza una excepción y no guarda nada. Esto cubre el lado de escritura, que el filtro de consulta no protege.

### 2.5. Ignorar el filtro solo de forma explícita

Se permite `IgnoreQueryFilters(["Tenant"])` únicamente en estos casos, cada uno documentado en el código:

| Caso | Motivo |
|---|---|
| IdentityService: buscar cuenta por correo (login, contraseña inicial) | El tenant se conoce después de encontrar la cuenta |
| Procesos de sistema sobre varios tenants (Outbox, tareas programadas) | `OutboxMessage` no es `ITenantOwned`; cualquier otra entidad se consulta con `TenantScope` |
| Migraciones y carga inicial | Se ejecutan fuera de una solicitud |

Una prueba de arquitectura revisará que `IgnoreQueryFilters` solo aparezca en la capa `Infrastructure` y con un comentario que indique el caso.

### 2.6. Lo que no cambia

* Las consultas existentes conservan su `Where TenantId == ...`. El filtro es una **segunda barrera**, no un reemplazo; quitar los filtros manuales es una limpieza posterior y opcional.
* Los contratos HTTP y los eventos no cambian.

## 3. Piloto

Implementar primero en un servicio y medir antes de extenderlo. **Servicio piloto: AcademicStaffService** (decidido al aprobar este ADR).

### 3.1. Implementación

| Pieza | Ubicación |
|---|---|
| `ITenantOwned` | `SIA.BuildingBlocks.Domain/Tenancy` |
| `ICurrentTenant`, `TenantScope` | `SIA.BuildingBlocks.Application/Tenancy` (sin dependencia de EF, para usarlo también en consumidores) |
| `ITenantFilteredDbContext`, `ApplyTenantQueryFilters`, `TenantWriteGuardInterceptor` | `SIA.BuildingBlocks.Infrastructure/Tenancy` |
| `HttpCurrentTenant`, `AddSiaCurrentTenant()` | `SIA.BuildingBlocks.WebApi/Tenancy` |
| Regla de arquitectura de `IgnoreQueryFilters` | `tests/architecture/SIA.ArchitectureTests/TenantFilterRulesTests.cs` |

Para adoptarlo en otro servicio:

1. Las entidades con `TenantId` implementan `ITenantOwned` (el proyecto `Domain` referencia `SIA.BuildingBlocks.Domain`).
2. El `DbContext` implementa `ITenantFilteredDbContext`, recibe `ICurrentTenant` en el constructor y llama a `modelBuilder.ApplyTenantQueryFilters(this)` al final de `OnModelCreating`.
3. En `Program.cs`: `builder.Services.AddSiaCurrentTenant()` y `options.AddInterceptors(new TenantWriteGuardInterceptor())` en `AddDbContext`.
4. Los consumidores envuelven su trabajo en `tenantScope.Begin(message.TenantId)`.
5. Cada `IgnoreQueryFilters([TenantQueryFilterExtensions.FilterName])` va en `Infrastructure` con un comentario `// ... ADR-03 ...` que explique el caso.

### 3.2. Resultado del piloto

* Las 5 entidades (`Person`, `Teacher`, `Coordinator`, `DivisionHead`, `TeacherCompetency`) quedan filtradas.
* Excepción documentada: `PersonDataStore.EmployeeNumberExistsAsync` ignora el filtro porque el índice único de `EmployeeNumber` es global; validarlo solo en el tenant actual cambiaría un `409` por un error del índice. Si el número de empleado debe ser único por tenant, se cambia el índice y se retira la excepción (decisión funcional pendiente).
* Contra SQL Server, EF agrega `[TenantId] = @ef_filter__CurrentTenantId` como parámetro en cada consulta; la misma persona responde `200` con un token de su tenant y `404` con el de otro tenant.
* AcademicStaffService no tiene consumidores, así que `TenantScope` se valida con pruebas unitarias; el primer uso real será al adoptarlo en un servicio con consumidores (Workflow o Scheduling).

Criterios de aceptación del piloto:

* Todas sus entidades con `TenantId` implementan `ITenantOwned` y quedan filtradas automáticamente.
* Pruebas cross-tenant: una consulta sin `Where` explícito no devuelve datos de otro tenant; sin tenant no devuelve nada; una escritura con `TenantId` ajeno se rechaza.
* Sus consumidores fijan el tenant con `TenantScope`.
* Las pruebas existentes siguen verdes.

## 4. Evaluación de Row-Level Security (RLS) de SQL Server

### 4.1. Ventajas

* La barrera vive en la base de datos: también protege consultas SQL directas, reportes y herramientas fuera de EF.
* No depende de que cada `DbContext` aplique el filtro.

### 4.2. Costos y riesgos

* **Contexto por conexión:** cada conexión debe fijar el tenant con `sp_set_session_context` antes de consultar. Con el pool de conexiones de ADO.NET hace falta un interceptor que lo fije al abrir la conexión y garantice que no se filtre a la siguiente solicitud que reutilice esa conexión.
* **Migraciones:** las políticas y funciones de predicado no las genera EF; se mantienen con SQL manual en cada migración.
* **Procesos de sistema:** Outbox, consumidores y migraciones necesitan un usuario o contexto que eluda la política, lo que crea una segunda vía de acceso a vigilar.
* **Rendimiento:** el predicado se agrega a cada consulta; requiere índices que empiecen por `TenantId` en todas las tablas.
* **Diagnóstico:** una política mal configurada devuelve vacío sin error, lo que dificulta depurar.
* **Pruebas:** InMemory y SQLite no ejecutan RLS; las pruebas de aislamiento tendrían que correr contra SQL Server.

### 4.3. Conclusión

**No implementar RLS en esta fase.** Hoy solo EF Core accede a las bases, cada servicio es dueño de la suya y no hay acceso externo ni reportes con SQL directo; el filtro global con fallo cerrado y las guardas de escritura cubren el riesgo principal con mucho menos costo.

Reevaluar RLS cuando ocurra alguno de estos casos:

* Una base de un servicio sea consultada por herramientas externas o reportes con SQL directo.
* Se requiera certificación o auditoría que exija aislamiento a nivel de base de datos.
* Se consoliden tenants de distintas instituciones con requisitos contractuales de aislamiento.

## 5. Consecuencias

* **Positivas:** una consulta sin `Where TenantId` deja de ser una fuga de datos; el patrón es uniforme y verificable con pruebas de arquitectura; los consumidores tienen una forma explícita de fijar el tenant.
* **Negativas:** el `DbContext` depende del proveedor de tenant; las consultas cross-tenant legítimas exigen `IgnoreQueryFilters` explícito; los fakes y pruebas deben fijar el tenant.
* **Riesgo:** olvidar `TenantScope` en un consumidor produce "no encontrado" en lugar de un error evidente; se mitiga con logs de advertencia cuando una consulta se ejecuta sin tenant.

## 6. Alternativas descartadas

* **Solo revisión de código:** es la situación actual y no escala.
* **Repositorio base que agrega el `Where`:** contradice el patrón `DataStore`/`Queries` del repositorio y no protege las consultas LINQ escritas fuera de él.
* **RLS desde ahora:** ver la sección 4.

## 7. Decisiones

1. Patrón (secciones 2.1 a 2.5): **aprobado** por el líder técnico el 1 de diciembre de 2026.
2. Servicio piloto: **AcademicStaffService**. Opciones que se evaluaron:
   * **IdentityService:** es del líder técnico, pero tiene una sola entidad y el caso cross-tenant del login; es poco representativo.
   * **AcademicStaffService:** 5 entidades, `ITenantContext` y consultas típicas; es representativo, pero el módulo lo trabaja Javi.
   * **SchedulingService:** el más grande (12 entidades y 2 consumidores), pero lo trabaja Víctor y hoy tiene 27 pruebas fallando (SIA-189).
