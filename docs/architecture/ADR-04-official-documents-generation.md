# ADR-04 - Generación de documentos oficiales al descargar, con foto de datos y membretes por vigencia

* Estado: Aceptado
* Fecha: 2 de diciembre de 2026
* Versión: 1.0
* Ámbito: `SIA.DocumentsService`
* Tickets: SIA-180 (DOC-01), SIA-181 (DOC-02); funcional en PLAN-09 (SIA-171)

## 1. Contexto

DocumentsService genera los oficios de carga académica del PLAN-09 (individual por docente y general por programa). Condiciones:

* El membrete y el encabezado **cambian cada semestre** y son **distintos para cada tenant**.
* Al descargar un documento de un periodo anterior debe salir con el membrete, el encabezado y los datos **de su fecha**.
* No se quiere guardar el PDF en la base: crecería demasiado.
* DocumentsService no puede consultar bases de otros servicios, y la descarga no debe depender de que estén disponibles.

## 2. Decisión

El PDF **no se almacena**: se genera cada vez que se descarga y se entrega al usuario. Para que un documento pasado salga igual que cuando se emitió, se guardan tres cosas pequeñas:

### 2.1. Foto de datos por versión

Cada versión de `Document` guarda los datos con los que se generó (docente, programa, periodo y sus fechas, asignaturas, actividades de apoyo, horas y créditos) en formato JSON. Ocupa unos KB, frente a cientos de KB de un PDF. La descarga solo lee esa foto: no consulta otros servicios ni datos actuales.

### 2.2. Membretes por tenant y vigencia

DocumentsService administra las imágenes del membrete y del encabezado de cada tenant, con su periodo de vigencia. Al generar un documento se usa el membrete vigente en la fecha del documento, no el actual.

* Las **imágenes** las sube un administrador. El frontend mostrará un recordatorio cuando el periodo actual no tenga membrete propio.
* Los **textos del periodo** (por ejemplo, "agosto-diciembre 2026" y las fechas académicas) **no se capturan a mano**: salen de los datos del periodo académico (AcademicService) guardados en la foto de datos.

### 2.3. Versión de plantilla

Cada documento guarda la versión de la plantilla (diseño) con que se generó. Cuando el diseño cambie, la versión anterior se conserva para seguir generando los documentos que la usan.

## 3. Consecuencias

* **Positivas:** la base crece muy poco; los documentos históricos conservan su membrete, datos y diseño; la descarga no depende de otros servicios.
* **Negativas:** el PDF regenerado tiene el mismo contenido y aspecto, pero no es idéntico byte a byte. Si en el futuro se requiere firma electrónica o sello digital, el PDF firmado sí tendrá que guardarse. Hoy la firma es física (PLAN-09).
* **Disciplina:** al cambiar el diseño del oficio se crea una versión nueva de la plantilla y no se modifica la anterior.

## 4. Alternativas descartadas

| Alternativa | Motivo |
|---|---|
| Guardar el PDF en la base | Crecimiento de la base (decisión del líder técnico) |
| Guardar el PDF en un almacenamiento de archivos | Pieza adicional de infraestructura y riesgo de fichas sin archivo; innecesario si el documento se puede regenerar fielmente |
| Generar al descargar con los datos actuales | Un documento pasado saldría con datos o membrete distintos a los emitidos, y la descarga dependería de otros servicios |

## 5. Pendiente para DOC-02

1. **Librería para generar el PDF** en .NET 10: revisar licencia (muchas librerías de reportes son de pago o tienen licencia con condiciones), soporte de plantillas e imágenes, y funcionamiento sin interfaz gráfica.
2. **Origen de la foto de datos — decidido (2 de diciembre de 2026): solo eventos, sin llamadas HTTP.** Ver sección 6.
3. **Endpoint de membretes** (subir y consultar vigencias) y el estado que usará el frontend para el recordatorio.

## 6. Origen de la foto de datos

### 6.1. Decisión

DocumentsService arma la foto de datos **únicamente con eventos de integración**; no llama por HTTP a otros servicios. Es el mismo patrón que el PLAN-10 (RF-10 a RF-13) define para ReportingService.

* **La carga oficializada** llega en un evento de SchedulingService con su **representación completa** (el que exige el PLAN-10, RF-13). DocumentsService y ReportingService consumen el mismo evento.
* **Los datos de referencia** (nombres y textos) se mantienen en **copias locales mínimas** dentro de `SIA_DocumentsDb`, alimentadas por eventos que ya existen:

| Dato del oficio (PLAN-09) | Evento de origen |
|---|---|
| Nombre completo y grado del docente | `PersonCreated/Updated` (AcademicStaff) + `TeacherCreated/Updated` (relación `TeacherId` → `PersonId`) |
| Jefe de División que firma | `DivisionHeadCreated/Updated` (AcademicStaff) + `PersonCreated/Updated` |
| Nombre, clave y fechas del periodo (instrumentación, parciales, actas) | `AcademicPeriodCreated/Updated` (AcademicService) |
| Nombre de la carrera o programa | `EducationalProgramCreated/Updated` (AcademicService) |
| Nombre, clave, horas teóricas y prácticas y créditos de la asignatura | `SubjectCreated/Updated` (AcademicService) |
| Nombre de la institución y lugar | Se capturan en DocumentsService junto con el membrete (sección 2.2); TenancyService no publica eventos |

Al recibir la carga oficializada, el consumidor combina el evento con las copias locales, guarda la foto (sección 2.1) y no vuelve a consultarlas: un cambio posterior en un nombre no altera los documentos emitidos.

### 6.2. Consecuencias

* **Positivas:** no hace falta autenticación entre servicios; la generación no depende de que otros servicios estén disponibles; se cumplen las reglas 2 y 4 sin contratos nuevos de consulta.
* **Negativas:** DocumentsService replica datos de referencia (pocos KB por tenant) y debe consumir eventos de varios servicios con idempotencia (Inbox).
* **Carga inicial:** las personas, periodos, programas y asignaturas creados antes de que DocumentsService escuchara sus eventos requieren una sincronización inicial única, igual que el PLAN-10 (RF-17) para ReportingService. Su mecanismo se define en DOC-02.
* **Si falta un dato de referencia** al llegar la carga (evento aún no procesado), el consumidor reintenta y, si persiste, el documento queda sin generar y se registra el error con su `CorrelationId`; nunca se emite un oficio con datos incompletos.

### 6.3. Dependencia con SchedulingService

Hoy `AcademicLoadApprovedIntegrationEvent` solo trae identificadores (`ProposalId`, `EducationalProgramId`, `AcademicPeriodId`, `DivisionHeadId`). Para DOC-02 se necesita el evento de carga oficializada completa del PLAN-10 (RF-13), que también requiere REPORT-02. Su diseño corresponde al responsable de SchedulingService y debe acordarse una sola vez para ReportingService y DocumentsService. Campos que necesita DocumentsService, por cada carga individual:

* `TenantId`, `CorrelationId`, `EventId`, `OccurredAtUtc`, `Version` del contrato.
* `AcademicLoadId`, `ProposalId`, versión de la carga (para RF-15 y las versiones del documento), `TeacherId`, `EducationalProgramId`, `AcademicPeriodId`, `DivisionHeadId`.
* Asignaturas: `SubjectId`, nombre del grupo, horas teóricas y prácticas y créditos **asignados en la carga**.
* Actividades de apoyo: identificador, nombre, horas por semana y observaciones.

### 6.4. Alternativas descartadas

| Alternativa | Motivo |
|---|---|
| Consultar por HTTP las APIs de Scheduling, AcademicStaff y AcademicService al recibir el evento | Requiere autenticación entre servicios, que no existe; la generación dependería de la disponibilidad de tres servicios |
| Leer los datos de ReportingService | Su modelo es para indicadores y solo guarda identificadores (PLAN-10, RF-11); encadenaría dos consumidores y también requeriría autenticación entre servicios |
| Que el evento de Scheduling traiga también los nombres de docentes, periodo y programa | Scheduling tendría que publicar datos que no le pertenecen |
