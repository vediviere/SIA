# PLAT-06 — Estandarizar versionado y pruebas de contratos entre servicios

## 1. Objetivo

Establecer el estándar de SIA para definir, versionar, evolucionar y validar los contratos públicos utilizados en la comunicación entre microservicios, evitando cambios incompatibles que afecten a los consumidores existentes.

El estándar busca:

- Mantener la compatibilidad entre productores y consumidores.
- Establecer reglas uniformes para evolucionar contratos públicos.
- Definir el versionado independiente de cada contrato.
- Estandarizar la estructura y evolución de los eventos de integración.
- Incorporar pruebas automatizadas que detecten cambios incompatibles.
- Facilitar la adopción del estándar por todos los servicios actuales y futuros de SIA.

## 2. Alcance

Este estándar aplica transversalmente a todos los microservicios de SIA que publiquen o consuman contratos públicos.

Incluye:

- Contratos de integración entre servicios.
- Eventos de integración.
- Estructuras de datos intercambiadas entre productores y consumidores.
- Esquemas utilizados para validar los mensajes.
- Pruebas automatizadas de compatibilidad.

La aplicación inicial del estándar se realizará sobre los contratos existentes entre WorkflowService y SchedulingService.

Esta aplicación inicial servirá como referencia para extender el estándar al resto de los servicios de SIA.

## 3. Principios generales

Los contratos públicos de SIA deberán cumplir los siguientes principios:

1. **Propiedad del productor:** el servicio que publica un contrato es responsable de su definición, mantenimiento y evolución.
2. **Versionado independiente:** cada contrato público administra su propio ciclo de versiones.
3. **Compatibilidad:** los cambios compatibles conservan la versión principal del contrato.
4. **Inmutabilidad:** las versiones y revisiones publicadas se conservan como referencia histórica.
5. **Trazabilidad:** debe ser posible identificar qué servicios consumen cada contrato y versión.
6. **Validación automatizada:** los cambios deberán someterse a pruebas antes de integrarse.
7. **Desacoplamiento:** los consumidores no deberán depender de implementaciones internas del productor.

Ningún servicio podrá modificar unilateralmente un contrato cuya propiedad corresponda a otro servicio.

## 4. Propiedad y responsabilidades

### 4.1 Servicio productor

El productor es propietario del contrato público que publica.

Sus responsabilidades son:

- Definir y mantener el contrato.
- Administrar sus versiones.
- Documentar los cambios realizados.
- Conservar las versiones y revisiones publicadas.
- Mantener las pruebas de compatibilidad.
- Validar los cambios antes de publicar una nueva versión.
- Notificar a los consumidores cuando existan cambios que requieran migración.
- Administrar el ciclo de vida de sus contratos.

### 4.2 Servicio consumidor

El consumidor es responsable de implementar correctamente la integración con los contratos publicados.

Sus responsabilidades son:

- Utilizar las versiones publicadas por el productor.
- Mantener pruebas que validen su capacidad para interpretar los contratos consumidos.
- Adaptarse a las nuevas versiones cuando corresponda.
- Tolerar cambios compatibles.
- Manejar de manera segura valores desconocidos cuando el contrato permita extensiones.
- Mantener actualizada su dependencia respecto a los contratos utilizados.

### 4.3 Responsabilidad compartida

Productores y consumidores deberán mantener identificadas sus dependencias para facilitar la evolución de los contratos y evitar retiros que afecten integraciones activas.

## 5. Estrategia de versionado

SIA utilizará versionado por versión principal (*Major Version*) para los contratos públicos.

El identificador tendrá el siguiente formato:

- `v1`: primera versión del contrato.
- `v2`: primera evolución incompatible respecto a v1.
- `v3`: siguiente evolución incompatible.

No se utilizarán versiones menores ni de parche para identificar cambios funcionales del contrato.

### 5.1 Versionado independiente

Cada contrato tendrá su propio ciclo de versionado.

Un cambio en un contrato no obligará a incrementar la versión de otros contratos, aunque pertenezcan al mismo servicio productor.

**Ejemplo:**

```text
Contracts/
├── AcademicLoadApproved/
│   └── v1/
└── AcademicLoadRejected/
    └── v1/
```

Si `AcademicLoadApproved` requiere una evolución incompatible, podrá publicarse `v2` sin modificar la versión de `AcademicLoadRejected`.

### 5.2 Identificación de la versión

La versión deberá identificarse explícitamente en los contratos y mensajes correspondientes.

Para los eventos de integración se utilizará el campo `ContractVersion`, que identifica la versión del contenido específico del evento.

## 6. Clasificación de cambios

Los cambios en contratos públicos deberán clasificarse antes de su integración.

### 6.1 Cambios compatibles

Son cambios que permiten conservar la versión principal sin romper a los consumidores existentes.

| Cambio | Clasificación |
|---|---|
| Agregar un campo opcional | Compatible |
| Corregir documentación sin modificar el comportamiento | Compatible |
| Agregar un valor a un campo extensible | Compatible, si los consumidores toleran valores desconocidos |
| Agregar propiedades que los consumidores existentes puedan ignorar | Compatible |

### 6.2 Cambios incompatibles

Son modificaciones que pueden impedir que los consumidores existentes interpreten correctamente el contrato.

| Cambio | Clasificación |
|---|---|
| Agregar un campo obligatorio | Incompatible |
| Eliminar un campo existente | Incompatible |
| Renombrar un campo | Incompatible |
| Cambiar el tipo de un campo | Incompatible |
| Modificar el significado de un campo | Incompatible |
| Agregar un valor a un enum cerrado cuando los consumidores no pueden tolerarlo | Incompatible |

Los cambios incompatibles requieren publicar una nueva versión principal.

### 6.3 Ejemplo de evolución

Contrato original:

```json
{
  "academicLoadId": "uuid",
  "status": "Approved"
}
```

Evolución compatible:

```json
{
  "academicLoadId": "uuid",
  "status": "Approved",
  "approvedAt": "2026-12-16T12:00:00Z"
}
```

Si `approvedAt` es opcional, puede incorporarse conservando `v1`.

En cambio, eliminar `academicLoadId` o cambiar su tipo requiere publicar `v2`.

### 6.4 Tolerancia a valores desconocidos

Los consumidores deberán evitar fallar automáticamente cuando reciban valores no reconocidos en campos definidos como extensibles.

Cuando se utilicen enumeraciones, deberá evaluarse si su definición permite incorporar nuevos valores sin romper a los consumidores.

Si la extensión no puede garantizarse, el cambio deberá tratarse como incompatible.

## 7. Estándar para eventos de integración

Todos los eventos de integración de SIA deberán utilizar un sobre común (`EventEnvelope`) que proporcione metadatos uniformes para identificar, rastrear y procesar los mensajes.

### 7.1 Estructura del sobre común

El sobre común contendrá:

| Campo | Descripción |
|---|---|
| `EventId` | Identificador único del evento. |
| `EventType` | Identifica el tipo lógico de evento. |
| `EnvelopeVersion` | Identifica la versión del sobre común. |
| `ContractVersion` | Identifica la versión del contenido específico del evento. |
| `TenantId` | Identifica la institución o tenant al que pertenece el evento. |
| `OccurredAt` | Fecha y hora UTC en que ocurrió el evento. |
| `CorrelationId` | Identificador para relacionar operaciones y mensajes. |
| `Data` | Contenido específico del evento. |

### 7.2 Ejemplo de evento

```json
{
  "EventId": "c0b8a9d2-1234-4567-8901-123456789abc",
  "EventType": "AcademicLoadApproved",
  "EnvelopeVersion": "v1",
  "ContractVersion": "v1",
  "TenantId": "tenant-001",
  "OccurredAt": "2026-12-16T12:00:00Z",
  "CorrelationId": "a1b2c3d4-1234-4567-8901-123456789abc",
  "Data": {
    "academicLoadId": "load-001",
    "academicPeriodId": "period-001"
  }
}
```

### 7.3 Identificación del evento y sus versiones

`EventType` identifica el tipo lógico de evento y deberá permanecer estable entre sus versiones.

`EnvelopeVersion` y `ContractVersion` son independientes:

- `EnvelopeVersion` controla la evolución de los metadatos comunes.
- `ContractVersion` controla la evolución de los datos específicos del evento.

Por ejemplo, el sobre común puede evolucionar a `v2` mientras `AcademicLoadApproved` continúa utilizando `v1`.

### 7.4 Versionado independiente del sobre común

`EventEnvelope` será tratado como un contrato público con su propio ciclo de vida.

Un cambio incompatible en el sobre común requerirá una nueva versión de `EventEnvelope`, sin incrementar automáticamente las versiones de todos los eventos.

La compatibilidad entre el sobre común y los contratos específicos deberá validarse antes de publicar los cambios correspondientes.

## 8. Definición y organización de esquemas

SIA utilizará **JSON Schema** como formato estándar para definir y validar la estructura de los contratos de eventos de integración.

Los esquemas deberán identificar:

- Propiedades.
- Tipos de datos.
- Campos obligatorios y opcionales.
- Objetos anidados.
- Restricciones y valores permitidos.
- Referencias a estructuras compartidas.

### 8.1 Separación entre sobre y contenido

Los esquemas deberán separar la definición del sobre común de la definición específica de cada evento.

El sobre común podrá reutilizarse mediante referencias de JSON Schema.

### 8.2 Organización lógica

Se propone la siguiente organización:

```text
Contracts/
├── Common/
│   └── EventEnvelope/
│       └── v1/
│           └── schema.json
│
└── Events/
    └── AcademicLoadApproved/
        └── v1/
            └── schema.json
```

Esta estructura es una referencia organizativa para mantener separados los contratos comunes y los específicos.

### 8.3 Inmutabilidad y revisiones

Una versión publicada no deberá modificarse retroactivamente.

Se distinguirán dos conceptos:

- **Versión principal:** identifica la generación del contrato (`v1`, `v2`, etc.).
- **Revisión del esquema:** identifica una modificación compatible realizada dentro de una misma versión principal.

Los cambios compatibles podrán generar nuevas revisiones sin incrementar la versión principal.

Cada revisión publicada deberá conservarse como referencia histórica. El historial podrá administrarse mediante Git.

Ejemplo:

```text
AcademicLoadApproved/
└── v1/
    ├── schema.json
    └── history/
        ├── revision-001.json
        └── revision-002.json
```

La revisión vigente representará la definición actual de `v1`, mientras que las revisiones anteriores permanecerán disponibles para trazabilidad y validación.

## 9. Pruebas automatizadas

SIA establecerá tres niveles de validación para los contratos públicos.

### 9.1 Pruebas de esquema

Verifican que los mensajes cumplan la estructura definida en su JSON Schema.

Deberán comprobar, entre otros aspectos:

- Presencia de campos obligatorios.
- Tipos de datos.
- Estructuras anidadas.
- Restricciones establecidas en el esquema.

### 9.2 Pruebas de compatibilidad

Verifican que los cambios realizados no introduzcan modificaciones incompatibles respecto a las versiones y revisiones publicadas.

Deberán detectar, cuando corresponda:

- Eliminación de propiedades.
- Incorporación de propiedades obligatorias.
- Cambios de tipos de datos.
- Modificaciones de restricciones.
- Cambios en enumeraciones cerradas.
- Otras modificaciones estructurales incompatibles.

Los cambios semánticos, como modificar el significado de un campo sin cambiar su estructura, deberán revisarse mediante criterios funcionales y revisión del contrato, ya que no siempre pueden detectarse automáticamente.

Si se detecta un cambio incompatible bajo la misma versión principal, la validación deberá impedir su integración hasta que se corrija o se publique una nueva versión.

### 9.3 Pruebas de contratos entre productor y consumidor

Verifican que los mensajes publicados por el productor puedan ser interpretados correctamente por los consumidores correspondientes.

El productor mantendrá las pruebas de sus contratos y el consumidor mantendrá las pruebas de su integración.

### 9.4 Integración con CI/CD

Las validaciones deberán ejecutarse automáticamente en los procesos de integración y publicación.

El pipeline deberá comprobar:

1. Validez de los JSON Schema.
2. Cumplimiento de los mensajes respecto a sus esquemas.
3. Compatibilidad respecto a las definiciones publicadas.
4. Pruebas correspondientes de los contratos productor-consumidor.

Un cambio incompatible no podrá publicarse bajo una versión principal existente.

## 10. Compatibilidad hacia atrás y hacia adelante

SIA buscará mantener ambas formas de compatibilidad cuando sea técnicamente posible.

- **Compatibilidad hacia atrás:** los consumidores existentes pueden continuar procesando los mensajes después de una evolución compatible del productor.
- **Compatibilidad hacia adelante:** los consumidores nuevos pueden interpretar mensajes generados con versiones anteriores del contrato.

La protección de los consumidores existentes será un requisito obligatorio.

Los consumidores deberán estar preparados para ignorar propiedades adicionales que no utilicen, siempre que el contrato permita extensiones.

## 11. Ciclo de vida de las versiones

Las versiones de los contratos públicos tendrán los siguientes estados:

| Estado | Descripción |
|---|---|
| Activa | Versión disponible para nuevos consumidores. |
| En transición | Coexiste con una nueva versión mientras los consumidores realizan la migración. |
| Obsoleta (deprecated) | Se anuncia su retiro y deja de recomendarse para nuevas integraciones. |
| Retirada | Deja de publicarse después de verificar que no existen consumidores autorizados dependientes. |

### 11.1 Coexistencia de versiones

Cuando se publique una nueva versión incompatible, la anterior deberá permanecer disponible durante el periodo de transición.

Los consumidores podrán migrar independientemente, evitando exigir una actualización simultánea de todos los servicios.

### 11.2 Retiro de versiones

Antes de retirar una versión será necesario:

- Identificar a los consumidores registrados.
- Confirmar que los consumidores hayan migrado.
- Notificar previamente a los equipos afectados.
- Documentar la fecha y el motivo del retiro.

No deberá retirarse una versión mientras existan consumidores autorizados que dependan de ella.

## 12. Registro de dependencias de contratos

SIA mantendrá un registro de dependencias que permita conocer las relaciones entre productores, consumidores y contratos públicos.

El registro deberá contemplar:

| Dato | Descripción |
|---|---|
| Contrato | Nombre del contrato público. |
| Productor | Servicio propietario. |
| Consumidor | Servicio que utiliza el contrato. |
| Versión consumida | Versión utilizada por el consumidor. |
| Estado | Situación actual de la integración. |
| Migración | Nueva versión a la que se encuentra migrando, cuando corresponda. |

Este registro podrá mantenerse como documentación o metadatos del repositorio.

No implica crear un microservicio, base de datos o infraestructura adicional.

Su finalidad es facilitar la trazabilidad y permitir retiros seguros de versiones.

## 13. Aplicación inicial: WorkflowService y SchedulingService

La adopción inicial de PLAT-06 se realizará sobre los contratos públicos existentes entre WorkflowService y SchedulingService.

El procedimiento será:

1. Identificar los contratos y eventos que actualmente intercambian ambos servicios.
2. Identificar a sus productores y consumidores.
3. Revisar las estructuras existentes y sus mecanismos de versionado.
4. Determinar la versión inicial que corresponde a cada contrato, respetando cualquier versionado previo.
5. Crear los JSON Schema correspondientes.
6. Establecer las revisiones y referencias históricas necesarias.
7. Incorporar las pruebas de esquema y compatibilidad.
8. Registrar las dependencias entre los servicios.
9. Validar el estándar mediante la integración inicial.

No deberán modificarse ni renombrarse contratos existentes únicamente para adaptarlos al nuevo estándar.

La adopción deberá considerar la implementación real y las dependencias actuales antes de realizar cambios.

### 13.1 Reutilización

Una vez validado el estándar con WorkflowService y SchedulingService, deberá poder aplicarse a los demás servicios productores y consumidores de SIA sin modificar los principios generales de la arquitectura.

## 14. Recomendaciones técnicas de implementación

Las siguientes propuestas son mecanismos técnicos recomendados y no requisitos obligatorios del estándar.

### 14.1 Distribución mediante NuGet

Se recomienda evaluar paquetes NuGet privados mediante GitHub Packages para distribuir contratos y modelos .NET entre los servicios consumidores.

Se propone un paquete por servicio productor que agrupe sus contratos públicos.

### 14.2 Versionado de paquetes

Se recomienda utilizar SemVer para los paquetes NuGet.

Este versionado es independiente del versionado funcional de cada contrato.

Por ejemplo:

- Contrato: `AcademicLoadApproved/v1`.
- Paquete: `SIA.SchedulingService.Contracts 1.0.0`.

Una actualización del paquete no implica necesariamente un cambio en la versión principal de todos los contratos que contiene.

### 14.3 Generación de DTO

Se recomienda evaluar la generación automática de DTO .NET a partir de JSON Schema para reducir la duplicación de definiciones.

El JSON Schema deberá conservarse como referencia contractual principal y los DTO generados deberán mantenerse sincronizados con él.

### 14.4 Automatización con GitHub Actions

Se recomienda utilizar GitHub Actions para automatizar las validaciones, generación y publicación de paquetes.

Se pueden manejar paquetes preliminares en `develop` y versiones estables mediante liberaciones formales.

Estas decisiones podrán detallarse posteriormente en tareas técnicas específicas, sin ampliar el alcance obligatorio de PLAT-06.

## 15. Criterios de aceptación

PLAT-06 se considerará cumplida cuando:

- [ ] Existe un estándar oficial de versionado independiente por contrato público.
- [ ] Se encuentran documentadas las reglas para distinguir cambios compatibles e incompatibles.
- [ ] Se establece la responsabilidad del productor y del consumidor.
- [ ] Los eventos utilizan un sobre común con identificación explícita de sus versiones.
- [ ] Se establece el uso de JSON Schema para los contratos de eventos.
- [ ] Se define la conservación de versiones y revisiones publicadas.
- [ ] Se establecen pruebas automatizadas de esquema y compatibilidad.
- [ ] Se contempla la validación de contratos entre productores y consumidores.
- [ ] Se establece el ciclo de vida y retiro controlado de versiones.
- [ ] Existe un registro de dependencias entre productores y consumidores.
- [ ] El estándar se aplica inicialmente a los contratos entre WorkflowService y SchedulingService.
- [ ] La documentación permite reutilizar el estándar en los demás servicios de SIA.

## 16. Resultado esperado

SIA contará con un estándar transversal para evolucionar contratos públicos y eventos de integración de manera controlada.

Los servicios podrán evolucionar independientemente, conservando la compatibilidad con sus consumidores y evitando que los cambios en un contrato afecten innecesariamente a otros servicios.

El estándar proporcionará reglas comunes de versionado, validación, trazabilidad y retiro de contratos, facilitando el crecimiento de la arquitectura de microservicios de SIA.
