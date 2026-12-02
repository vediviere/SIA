namespace SIA.DocumentsService.Contracts.Responses.Letterheads;

/// <summary>
/// Datos de un membrete. Las imágenes se descargan por separado.
/// </summary>
public sealed record LetterheadResponse(
    Guid LetterheadId,
    DateOnly ValidFrom,
    string InstitutionName,
    string Place,
    string HeaderImageContentType,
    bool HasFooterImage,
    Guid UploadedByUserId,
    DateTime CreatedAtUtc);
