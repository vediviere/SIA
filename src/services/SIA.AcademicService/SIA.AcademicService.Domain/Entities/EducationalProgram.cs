namespace SIA.AcademicService.Domain.Entities;

public sealed class EducationalProgram
{
    private EducationalProgram()
    {
    }

    public EducationalProgram(
        Guid tenantId,
        string code,
        string name,
        string level,
        DateTime createdAtUtc)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "El tenant es obligatorio.",
                nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException(
                "El código del programa educacional es obligatorio.",
                nameof(code));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "El nombre del programa educacional es obligatorio.",
                nameof(name));
        }

        if (string.IsNullOrWhiteSpace(level))
        {
            throw new ArgumentException(
                "Debe de asignar un nivel educativo.",
                nameof(level));
        }

        Id = Guid.NewGuid();
        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Level = level.Trim();
        Status = true;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Level { get; private set; } = string.Empty;
    public bool Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    public void Desactivate(DateTime updatedAtUtc)
    {
        Status = false;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void Activate(DateTime updatedAtUtc)
    {
        Status = true;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void UpdateDetails(string code, string name, string level, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("El código del programa educacional es obligatorio.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del programa educacional es obligatorio.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(level))
        {
            throw new ArgumentException("Debe de asignar un nivel educativo.", nameof(level));
        }

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Level = level.Trim();
        UpdatedAtUtc = updatedAtUtc;
    }
}
