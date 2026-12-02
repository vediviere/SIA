namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Jefe de División de un programa (AcademicStaffService). Firma los oficios (PLAN-09).
/// </summary>
public sealed class DivisionHeadReference : ReferenceData
{
    private DivisionHeadReference()
    {
    }

    private DivisionHeadReference(Guid divisionHeadId, Guid tenantId, bool isActive, DateTime occurredAtUtc)
        : base(divisionHeadId, tenantId, isActive, occurredAtUtc)
    {
    }

    public Guid EducationalProgramId { get; private set; }

    public Guid PersonId { get; private set; }

    public static DivisionHeadReference Create(
        Guid divisionHeadId,
        Guid tenantId,
        Guid educationalProgramId,
        Guid personId,
        bool isActive,
        DateTime occurredAtUtc)
    {
        var divisionHead = new DivisionHeadReference(divisionHeadId, tenantId, isActive, occurredAtUtc);
        divisionHead.SetData(educationalProgramId, personId);

        return divisionHead;
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(Guid educationalProgramId, Guid personId, bool isActive, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        SetData(educationalProgramId, personId);

        return TryApply(isActive, occurredAtUtc);
    }

    private void SetData(Guid educationalProgramId, Guid personId)
    {
        var validProgramId = RequiredId(educationalProgramId, nameof(educationalProgramId), "El programa del Jefe de División");
        var validPersonId = RequiredId(personId, nameof(personId), "La persona del Jefe de División");

        EducationalProgramId = validProgramId;
        PersonId = validPersonId;
    }
}
