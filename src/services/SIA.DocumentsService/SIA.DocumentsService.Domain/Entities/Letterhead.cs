using SIA.BuildingBlocks.Domain.Tenancy;

namespace SIA.DocumentsService.Domain.Entities;

/// <summary>
/// Membrete de un tenant vigente desde una fecha (ADR-04, sección 2.2). Un documento usa el membrete con la
/// fecha de vigencia más reciente que no sea posterior a su fecha; así un documento pasado conserva el suyo.
/// No se modifica después de creado: para cambiarlo se registra uno nuevo con otra fecha de vigencia.
/// </summary>
public sealed class Letterhead : ITenantOwned
{
    public const int InstitutionNameMaxLength = 200;
    public const int PlaceMaxLength = 100;

    private Letterhead()
    {
    }

    private Letterhead(
        Guid tenantId,
        DateOnly validFrom,
        string institutionName,
        string place,
        LetterheadImage headerImage,
        LetterheadImage? footerImage,
        Guid uploadedByUserId,
        DateTime createdAtUtc)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenant es obligatorio.", nameof(tenantId));
        }

        if (validFrom == DateOnly.MinValue)
        {
            throw new ArgumentException("La fecha de vigencia es obligatoria.", nameof(validFrom));
        }

        if (uploadedByUserId == Guid.Empty)
        {
            throw new ArgumentException("El usuario que registra el membrete es obligatorio.", nameof(uploadedByUserId));
        }

        Id = Guid.NewGuid();
        TenantId = tenantId;
        ValidFrom = validFrom;
        InstitutionName = RequiredText(institutionName, InstitutionNameMaxLength, nameof(institutionName), "El nombre de la institución");
        Place = RequiredText(place, PlaceMaxLength, nameof(place), "El lugar de expedición");
        HeaderImage = headerImage ?? throw new ArgumentNullException(nameof(headerImage));
        FooterImage = footerImage;
        UploadedByUserId = uploadedByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }

    /// <summary>
    /// Primer día en que se usa este membrete.
    /// </summary>
    public DateOnly ValidFrom { get; private set; }

    /// <summary>
    /// Nombre de la institución que aparece en el oficio (TenancyService no publica eventos; ADR-04, sección 6.1).
    /// </summary>
    public string InstitutionName { get; private set; } = string.Empty;

    /// <summary>
    /// Lugar de expedición, por ejemplo "Ciudad de México".
    /// </summary>
    public string Place { get; private set; } = string.Empty;

    public LetterheadImage HeaderImage { get; private set; } = null!;
    public LetterheadImage? FooterImage { get; private set; }
    public Guid UploadedByUserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static Letterhead Create(
        Guid tenantId,
        DateOnly validFrom,
        string institutionName,
        string place,
        byte[] headerImage,
        byte[]? footerImage,
        Guid uploadedByUserId,
        DateTime createdAtUtc)
    {
        var header = LetterheadImage.Create(headerImage, nameof(headerImage));
        var footer = footerImage is null ? null : LetterheadImage.Create(footerImage, nameof(footerImage));

        return new Letterhead(tenantId, validFrom, institutionName, place, header, footer, uploadedByUserId, createdAtUtc);
    }

    private static string RequiredText(string? value, int maxLength, string paramName, string label)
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
}
