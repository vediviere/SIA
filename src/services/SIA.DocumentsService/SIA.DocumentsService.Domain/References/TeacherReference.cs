namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Relación docente → persona de AcademicStaffService. El nombre se obtiene de <see cref="PersonReference"/>.
/// </summary>
public sealed class TeacherReference : ReferenceData
{
    private TeacherReference()
    {
    }

    private TeacherReference(Guid teacherId, Guid tenantId, Guid personId, bool isActive, DateTime occurredAtUtc)
        : base(teacherId, tenantId, isActive, occurredAtUtc)
    {
        PersonId = RequiredId(personId, nameof(personId), "La persona del docente");
    }

    public Guid PersonId { get; private set; }

    public static TeacherReference Create(Guid teacherId, Guid tenantId, Guid personId, bool isActive, DateTime occurredAtUtc)
    {
        return new TeacherReference(teacherId, tenantId, personId, isActive, occurredAtUtc);
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(Guid personId, bool isActive, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        PersonId = RequiredId(personId, nameof(personId), "La persona del docente");

        return TryApply(isActive, occurredAtUtc);
    }
}
