using System.Text;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Infrastructure.Documents;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Infrastructure.Documents;

public sealed class MigraDocAcademicLoadRendererTests
{
    // Si se define, las pruebas guardan los PDF para revisarlos a mano.
    private const string SampleDirectoryVariable = "SIA_DOCUMENTS_SAMPLE_DIR";

    private readonly MigraDocAcademicLoadRenderer _renderer = new();

    [Fact]
    public void Render_Individual_ShouldProducePdfWithEmbeddedFont()
    {
        var pdf = _renderer.Render(SampleDocumentData.Individual(), Letterhead(withFooter: true), _renderer.CurrentTemplateVersion);

        SaveSample(pdf, "oficio-individual.pdf");
        AssertIsPdf(pdf);
        // Subconjunto incrustado de la fuente propia, p. ej. "/BaseFont/ABCDEF+Liberation#20Sans".
        Assert.Contains("+Liberation", Encoding.Latin1.GetString(pdf));
    }

    [Fact]
    public void Render_General_ShouldProducePdf()
    {
        var pdf = _renderer.Render(SampleDocumentData.General(), Letterhead(withFooter: false), _renderer.CurrentTemplateVersion);

        AssertIsPdf(pdf);
        SaveSample(pdf, "oficio-general.pdf");
    }

    [Fact]
    public void Render_SameDataTwice_ShouldWork()
    {
        var data = SampleDocumentData.Individual();

        AssertIsPdf(_renderer.Render(data, Letterhead(withFooter: false), 1));
        AssertIsPdf(_renderer.Render(data, Letterhead(withFooter: false), 1));
    }

    [Fact]
    public void Render_WithUnknownTemplateVersion_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(SampleDocumentData.Individual(), Letterhead(withFooter: false), 99));
    }

    [Fact]
    public void CurrentTemplateVersion_ShouldBeOne()
    {
        Assert.Equal(1, _renderer.CurrentTemplateVersion);
    }

    private static DocumentLetterhead Letterhead(bool withFooter)
    {
        return new DocumentLetterhead(TestImages.Png, withFooter ? TestImages.Png : null);
    }

    private static void AssertIsPdf(byte[] pdf)
    {
        Assert.True(pdf.Length > 1000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    private static void SaveSample(byte[] pdf, string fileName)
    {
        var directory = Environment.GetEnvironmentVariable(SampleDirectoryVariable);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, fileName), pdf);
        }
    }
}
