namespace SIA.DocumentsService.Api.Models;

/// <summary>
/// Formulario multipart para registrar un membrete. Vive en Api porque depende de <see cref="IFormFile"/>.
/// </summary>
public sealed class CreateLetterheadForm
{
    public DateOnly ValidFrom { get; init; }

    public string InstitutionName { get; init; } = string.Empty;

    public string Place { get; init; } = string.Empty;

    public IFormFile? HeaderImage { get; init; }

    public IFormFile? FooterImage { get; init; }
}
