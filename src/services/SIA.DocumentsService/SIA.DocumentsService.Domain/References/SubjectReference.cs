namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Asignatura de AcademicService: nombre, clave, horas y créditos del catálogo.
/// </summary>
public sealed class SubjectReference : ReferenceData
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 200;

    private SubjectReference()
    {
    }

    private SubjectReference(Guid subjectId, Guid tenantId, bool isActive, DateTime occurredAtUtc)
        : base(subjectId, tenantId, isActive, occurredAtUtc)
    {
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int TheoryHours { get; private set; }
    public int PracticeHours { get; private set; }
    public int Credits { get; private set; }

    public static SubjectReference Create(
        Guid subjectId,
        Guid tenantId,
        string code,
        string name,
        int theoryHours,
        int practiceHours,
        int credits,
        bool isActive,
        DateTime occurredAtUtc)
    {
        var subject = new SubjectReference(subjectId, tenantId, isActive, occurredAtUtc);
        subject.SetData(code, name, theoryHours, practiceHours, credits);

        return subject;
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(string code, string name, int theoryHours, int practiceHours, int credits, bool isActive, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        SetData(code, name, theoryHours, practiceHours, credits);

        return TryApply(isActive, occurredAtUtc);
    }

    private void SetData(string code, string name, int theoryHours, int practiceHours, int credits)
    {
        var validCode = RequiredText(code, CodeMaxLength, nameof(code), "La clave de la asignatura");
        var validName = RequiredText(name, NameMaxLength, nameof(name), "El nombre de la asignatura");
        var validTheoryHours = NonNegative(theoryHours, nameof(theoryHours), "Las horas teóricas");
        var validPracticeHours = NonNegative(practiceHours, nameof(practiceHours), "Las horas prácticas");
        var validCredits = NonNegative(credits, nameof(credits), "Los créditos");

        Code = validCode;
        Name = validName;
        TheoryHours = validTheoryHours;
        PracticeHours = validPracticeHours;
        Credits = validCredits;
    }
}
