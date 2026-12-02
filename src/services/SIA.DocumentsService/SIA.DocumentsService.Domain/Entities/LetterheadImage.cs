namespace SIA.DocumentsService.Domain.Entities;

/// <summary>
/// Imagen del membrete (encabezado o pie). El tipo se determina por el contenido del archivo,
/// no por la extensión ni por el tipo que declare el cliente.
/// </summary>
public sealed class LetterheadImage
{
    public const int MaxSizeInBytes = 1024 * 1024;
    public const string PngContentType = "image/png";
    public const string JpegContentType = "image/jpeg";

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    private LetterheadImage()
    {
    }

    private LetterheadImage(byte[] content, string contentType)
    {
        Content = content;
        ContentType = contentType;
    }

    public byte[] Content { get; private set; } = [];

    public string ContentType { get; private set; } = string.Empty;

    public static LetterheadImage Create(byte[]? content, string paramName)
    {
        if (content is null || content.Length == 0)
        {
            throw new ArgumentException("La imagen del membrete es obligatoria.", paramName);
        }

        if (content.Length > MaxSizeInBytes)
        {
            throw new ArgumentException($"La imagen del membrete no puede exceder {MaxSizeInBytes / 1024} KB.", paramName);
        }

        var contentType = DetectContentType(content)
            ?? throw new ArgumentException("La imagen del membrete debe ser PNG o JPEG.", paramName);

        return new LetterheadImage(content.ToArray(), contentType);
    }

    private static string? DetectContentType(byte[] content)
    {
        if (content.AsSpan().StartsWith(PngSignature))
        {
            return PngContentType;
        }

        if (content.AsSpan().StartsWith(JpegSignature))
        {
            return JpegContentType;
        }

        return null;
    }
}
