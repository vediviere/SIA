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
2. **Origen de la foto de datos — decidido (2 de diciembre de 2026):** el evento `AcademicLoadApprovedIntegrationEvent` (SchedulingService) solo trae identificadores (`ProposalId`, `EducationalProgramId`, `AcademicPeriodId`, `DivisionHeadId`). **DocumentsService obtiene los datos una sola vez, al recibir el evento,** mediante las APIs públicas de Scheduling, AcademicStaff y AcademicService, y guarda la foto. El evento sigue siendo ligero y Scheduling no depende del formato del documento. Se descartó enriquecer el evento.

   Bloqueos detectados para implementarlo:

   * **Autenticación entre servicios:** las APIs solo aceptan el JWT de un usuario y un consumidor de eventos no tiene uno. Hace falta definir cómo se autentica un servicio que llama a otro en segundo plano.
   * **Consulta en Scheduling:** existe `GET api/AcademicLoad/{id}`, pero falta obtener las cargas aprobadas de una propuesta (el evento trae `ProposalId`). Existen `GET api/academic-periods/{id}` (AcademicService) y `GET api/teachers/{id}` (AcademicStaff).
3. **Endpoint de membretes** (subir y consultar vigencias) y el estado que usará el frontend para el recordatorio.
