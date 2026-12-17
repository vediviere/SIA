Evento de integración publicado por SchedulingService cuando una propuesta de carga académica es aprobada y sus cargas quedan oficializadas.

Se genera un evento independiente por cada carga académica activa de la propuesta, incluyendo sus asignaturas y actividades de apoyo.
Información del contrato

Concepto	                Valor
Evento	                    AcademicLoadOfficializedIntegrationEvent
Tipo	                    AcademicLoadOfficializedIntegrationEvent.v1
Servicio productor	        SchedulingService
Consumidores previstos	    DocumentsService y ReportingService
Versión del contrato	    1
Caso de uso	                ApplyApprovedUseCase
Mecanismo de publicación	Outbox


Estructura del evento
Propiedad	            Tipo	            Descripción
EventId	                Guid	            Identificador único del evento.
CorrelationId	        Guid	            Identificador de correlación de la aprobación.
OccurredAtUtc	        DateTime	        Fecha de oficialización.
TenantId	            Guid	            Identificador de la institución.
AcademicLoadId	        Guid	            Identificador de la carga académica.
ProposalId	            Guid	            Identificador de la propuesta aprobada.
TeacherId	            Guid	            Identificador del docente.
EducationalProgramId	Guid	            Identificador del programa educativo.
AcademicPeriodId	    Guid	            Identificador del periodo académico.
DivisionHeadId	        Guid	            Identificador del Jefe de División.
ClassHours	            int	                Total de horas clase registradas en la carga.
SupportHours	        int	                Total de horas de apoyo registradas.
Status	                bool	            Estado de activación de la carga.
AcademicLoadVersion	    int	                Versión correspondiente a Proposal.ReviewVersion.
Version	                int	                Versión del contrato de integración.
AcademicOfferings	    Colección	        Asignaturas activas asignadas.
TeachingSupportHours	Colección	        Actividades de apoyo activas asignadas.


AcademicOfferings
Propiedad	Tipo
SubjectId	Guid
GroupName	string
ClassHours	int


TeachingSupportHours
Propiedad	    Tipo
ActivityId	    Guid
Activity	    string
AssignedHours	int
Observation	    string




Reglas de publicación
- Se publica un evento por cada carga académica activa.
- Cada evento representa únicamente la carga correspondiente a un docente.
- Las horas publicadas corresponden a los valores registrados en SchedulingService.
- Se conserva el TenantId y el CorrelationId de la aprobación.
- Los eventos se almacenan en Outbox dentro de la misma transacción que la aprobación de la propuesta y el registro en Inbox.
- Se mantiene el contrato existente de AcademicLoadApprovedIntegrationEvent.
- Los nombres de personas y materias, créditos y horas teóricas y prácticas deberán ser obtenidos por los consumidores desde los servicios propietarios de dicha información.
