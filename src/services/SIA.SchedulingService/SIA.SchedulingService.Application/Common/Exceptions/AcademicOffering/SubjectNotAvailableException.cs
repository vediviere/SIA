namespace SIA.SchedulingService.Application.Common.Exceptions.AcademicOffering;

public sealed class SubjectNotAvailableException : Exception
{
    public SubjectNotAvailableException(Guid subjectId)
      : base($"La materia {subjectId} no se encuentra disponible para su asignación.")
    {
    }
}
