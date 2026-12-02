using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Application.DTOs.Letterheads;

public sealed record CreateLetterheadCommand(
    Guid TenantId,
    DateOnly ValidFrom,
    string InstitutionName,
    string Place,
    byte[] HeaderImage,
    byte[]? FooterImage,
    Guid UploadedByUserId)
{
    /// <summary>
    /// Tamaño máximo por imagen; la Api lo usa para rechazar el archivo antes de leerlo.
    /// </summary>
    public const int MaxImageSizeInBytes = LetterheadImage.MaxSizeInBytes;
}

public enum LetterheadImageKind
{
    Header = 1,
    Footer = 2
}

public sealed record LetterheadImageDto(byte[] Content, string ContentType);
