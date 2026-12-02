namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Nombre y grado de una persona de AcademicStaffService. No se copian datos de contacto: el oficio no los usa.
/// </summary>
public sealed class PersonReference : ReferenceData
{
    public const int NameMaxLength = 100;
    public const int AcademicDegreeMaxLength = 200;

    private PersonReference()
    {
    }

    private PersonReference(Guid personId, Guid tenantId, bool isActive, DateTime occurredAtUtc)
        : base(personId, tenantId, isActive, occurredAtUtc)
    {
    }

    public string FirstName { get; private set; } = string.Empty;
    public string PaternalLastName { get; private set; } = string.Empty;
    public string MaternalLastName { get; private set; } = string.Empty;
    public string AcademicDegree { get; private set; } = string.Empty;

    public string FullName => string.Join(' ', new[] { FirstName, PaternalLastName, MaternalLastName }.Where(part => part.Length > 0));

    public static PersonReference Create(
        Guid personId,
        Guid tenantId,
        string firstName,
        string paternalLastName,
        string maternalLastName,
        string academicDegree,
        bool isActive,
        DateTime occurredAtUtc)
    {
        var person = new PersonReference(personId, tenantId, isActive, occurredAtUtc);
        person.SetData(firstName, paternalLastName, maternalLastName, academicDegree);

        return person;
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(
        string firstName,
        string paternalLastName,
        string maternalLastName,
        string academicDegree,
        bool isActive,
        DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        SetData(firstName, paternalLastName, maternalLastName, academicDegree);

        return TryApply(isActive, occurredAtUtc);
    }

    private void SetData(string firstName, string paternalLastName, string maternalLastName, string academicDegree)
    {
        // Se valida todo antes de asignar para no dejar la entidad a medias.
        var validFirstName = RequiredText(firstName, NameMaxLength, nameof(firstName), "El nombre");
        var validPaternalLastName = RequiredText(paternalLastName, NameMaxLength, nameof(paternalLastName), "El apellido paterno");
        var validMaternalLastName = OptionalText(maternalLastName, NameMaxLength, nameof(maternalLastName), "El apellido materno");
        var validAcademicDegree = OptionalText(academicDegree, AcademicDegreeMaxLength, nameof(academicDegree), "El grado académico");

        FirstName = validFirstName;
        PaternalLastName = validPaternalLastName;
        MaternalLastName = validMaternalLastName;
        AcademicDegree = validAcademicDegree;
    }
}
