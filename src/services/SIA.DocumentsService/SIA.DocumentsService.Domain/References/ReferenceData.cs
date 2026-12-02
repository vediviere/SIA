using SIA.BuildingBlocks.Domain.Tenancy;

namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Copia local mínima de un dato que pertenece a otro servicio y llega por eventos de integración (ADR-04, sección 6).
/// DocumentsService no es dueño de estos datos: solo los usa para armar la foto de datos de un documento.
/// </summary>
public abstract class ReferenceData : ITenantOwned
{
    protected ReferenceData()
    {
    }

    protected ReferenceData(Guid id, Guid tenantId, bool isActive, DateTime sourceOccurredAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("El identificador del dato de referencia es obligatorio.", nameof(id));
        }

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenant es obligatorio.", nameof(tenantId));
        }

        Id = id;
        TenantId = tenantId;
        IsActive = isActive;
        SourceOccurredAtUtc = sourceOccurredAtUtc;
    }

    /// <summary>
    /// Mismo identificador que en el servicio de origen.
    /// </summary>
    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>
    /// Fecha del último evento aplicado. Los eventos pueden llegar desordenados; uno más antiguo se ignora.
    /// </summary>
    public DateTime SourceOccurredAtUtc { get; private set; }

    /// <summary>
    /// Indica si un evento con esa fecha debe aplicarse y, si es así, registra la fecha y el estado.
    /// </summary>
    protected bool TryApply(bool isActive, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        IsActive = isActive;
        SourceOccurredAtUtc = occurredAtUtc;

        return true;
    }

    protected static string RequiredText(string? value, int maxLength, string paramName, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{label} es obligatorio.", paramName);
        }

        var trimmed = value.Trim();

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{label} no puede exceder {maxLength} caracteres.", paramName);
        }

        return trimmed;
    }

    protected static string OptionalText(string? value, int maxLength, string paramName, string label)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{label} no puede exceder {maxLength} caracteres.", paramName);
        }

        return trimmed;
    }

    protected static Guid RequiredId(Guid value, string paramName, string label)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException($"{label} es obligatorio.", paramName);
        }

        return value;
    }

    protected static int NonNegative(int value, string paramName, string label)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(paramName, $"{label} no puede ser negativo.");
        }

        return value;
    }
}
