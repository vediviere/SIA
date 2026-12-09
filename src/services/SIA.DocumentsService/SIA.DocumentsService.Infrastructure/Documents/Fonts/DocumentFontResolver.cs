using System.Collections.Concurrent;
using PdfSharp.Fonts;

namespace SIA.DocumentsService.Infrastructure.Documents.Fonts;

/// <summary>
/// Entrega a PDFsharp las fuentes incluidas en el ensamblado (Liberation Sans, SIL OFL 1.1). No depende de las
/// fuentes instaladas en el servidor, así que el PDF se ve igual en Windows y en contenedores Linux.
/// Cualquier familia solicitada se resuelve con Liberation Sans, que tiene la misma métrica que Arial.
/// </summary>
public sealed class DocumentFontResolver : IFontResolver
{
    public const string FamilyName = "Liberation Sans";

    private const string ResourcePrefix = "SIA.DocumentsService.Fonts.";
    private static readonly ConcurrentDictionary<string, byte[]> Cache = new();

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        var faceName = (isBold, isItalic) switch
        {
            (true, true) => "LiberationSans-BoldItalic",
            (true, false) => "LiberationSans-Bold",
            (false, true) => "LiberationSans-Italic",
            _ => "LiberationSans-Regular"
        };

        return new FontResolverInfo(faceName);
    }

    public byte[] GetFont(string faceName)
    {
        return Cache.GetOrAdd(faceName, LoadFont);
    }

    private static byte[] LoadFont(string faceName)
    {
        var resourceName = $"{ResourcePrefix}{faceName}.ttf";
        using var stream = typeof(DocumentFontResolver).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"No se encontró la fuente incrustada '{resourceName}'.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);

        return buffer.ToArray();
    }
}

/// <summary>
/// PDFsharp guarda el resolutor de fuentes en una propiedad global; se fija una sola vez por proceso.
/// </summary>
public static class DocumentFonts
{
    private static readonly Lock Gate = new();

    public static void EnsureConfigured()
    {
        if (GlobalFontSettings.FontResolver is DocumentFontResolver)
        {
            return;
        }

        lock (Gate)
        {
            if (GlobalFontSettings.FontResolver is null)
            {
                GlobalFontSettings.FontResolver = new DocumentFontResolver();
            }
            else if (GlobalFontSettings.FontResolver is not DocumentFontResolver)
            {
                throw new InvalidOperationException("Ya hay otro resolutor de fuentes configurado para PDFsharp.");
            }
        }
    }
}
