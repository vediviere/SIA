namespace SIA.DocumentsService.Tests.Common;

internal static class TestImages
{
    // PNG válido de 1x1.
    public static byte[] Png => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAAAAAA6fptVAAAACklEQVR4nGNgAAAAAgABSK+kcQAAAABJRU5ErkJggg==");

    // Cabecera y pie ficticios con las proporciones de un membrete real, para revisar los PDF de ejemplo.
    public static byte[] LetterheadHeader => ReadResource("header.png");

    public static byte[] LetterheadFooter => ReadResource("footer.png");

    // Encabezado JPEG (SOI + APP0); suficiente para la detección por firma.
    public static byte[] Jpeg => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00];

    public static byte[] Gif => "GIF89a"u8.ToArray();

    public static byte[] Text => "<svg onload=alert(1)>"u8.ToArray();

    public static byte[] OversizedPng()
    {
        var content = new byte[1024 * 1024 + 1];
        Png.CopyTo(content, 0);
        return content;
    }

    private static byte[] ReadResource(string fileName)
    {
        var name = $"SIA.DocumentsService.Tests.Images.{fileName}";
        using var stream = typeof(TestImages).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"No se encontró la imagen de prueba {name}.");
        using var content = new MemoryStream();
        stream.CopyTo(content);

        return content.ToArray();
    }
}
