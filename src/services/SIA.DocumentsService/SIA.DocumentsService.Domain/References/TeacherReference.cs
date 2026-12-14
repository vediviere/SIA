namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Relación docente → persona de AcademicStaffService y su tipo de contratación, que aparece en el oficio individual.
/// El nombre se obtiene de <see cref="PersonReference"/>.
/// </summary>
public sealed class TeacherReference : ReferenceData
{
    public const int ContractTypeMaxLength = 100;

    private TeacherReference()
    {
    }

    private TeacherReference(Guid teacherId, Guid tenantId, Guid personId, string contractType, bool isActive, DateTime occurredAtUtc)
        : base(teacherId, tenantId, isActive, occurredAtUtc)
    {
        SetData(personId, contractType);
    }

    public Guid PersonId { get; private set; }

    /// <summary>
    /// Vacío en las copias guardadas antes de que existiera este dato, hasta que llegue otro evento del docente.
    /// </summary>
    public string ContractType { get; private set; } = string.Empty;

    public static TeacherReference Create(
        Guid teacherId,
        Guid tenantId,
        Guid personId,
        string contractType,
        bool isActive,
        DateTime occurredAtUtc)
    {
        return new TeacherReference(teacherId, tenantId, personId, contractType, isActive, occurredAtUtc);
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(Guid personId, string contractType, bool isActive, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        SetData(personId, contractType);

        return TryApply(isActive, occurredAtUtc);
    }

    private void SetData(Guid personId, string contractType)
    {
        // Se valida todo antes de asignar para no dejar la entidad a medias.
        var validPersonId = RequiredId(personId, nameof(personId), "La persona del docente");
        var validContractType = RequiredText(contractType, ContractTypeMaxLength, nameof(contractType), "El tipo de contratación");

        PersonId = validPersonId;
        ContractType = validContractType;
    }
}
