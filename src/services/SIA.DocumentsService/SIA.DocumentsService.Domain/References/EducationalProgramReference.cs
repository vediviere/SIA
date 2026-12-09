namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Carrera o programa educativo de AcademicService.
/// </summary>
public sealed class EducationalProgramReference : ReferenceData
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 100;
    public const int LevelMaxLength = 50;

    private EducationalProgramReference()
    {
    }

    private EducationalProgramReference(Guid educationalProgramId, Guid tenantId, bool isActive, DateTime occurredAtUtc)
        : base(educationalProgramId, tenantId, isActive, occurredAtUtc)
    {
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Level { get; private set; } = string.Empty;

    public static EducationalProgramReference Create(
        Guid educationalProgramId,
        Guid tenantId,
        string code,
        string name,
        string level,
        bool isActive,
        DateTime occurredAtUtc)
    {
        var program = new EducationalProgramReference(educationalProgramId, tenantId, isActive, occurredAtUtc);
        program.SetData(code, name, level);

        return program;
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(string code, string name, string level, bool isActive, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        SetData(code, name, level);

        return TryApply(isActive, occurredAtUtc);
    }

    private void SetData(string code, string name, string level)
    {
        var validCode = RequiredText(code, CodeMaxLength, nameof(code), "La clave del programa");
        var validName = RequiredText(name, NameMaxLength, nameof(name), "El nombre del programa");
        var validLevel = OptionalText(level, LevelMaxLength, nameof(level), "El nivel del programa");

        Code = validCode;
        Name = validName;
        Level = validLevel;
    }
}
