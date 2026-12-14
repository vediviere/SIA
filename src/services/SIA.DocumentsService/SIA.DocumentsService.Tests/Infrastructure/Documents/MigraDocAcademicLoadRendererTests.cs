using System.Text;
using PdfSharp.Pdf.IO;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Domain.Documents;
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
    public void Render_IndividualWithFullLoad_ShouldFitInOnePage()
    {
        // Carga grande: cinco asignaturas y cinco actividades, una con observaciones de dos líneas.
        var sample = SampleDocumentData.Individual();
        const string teacher = "Ana María Núñez López";
        var data = sample with
        {
            Subjects =
            [
                .. sample.Subjects,
                new SubjectAssignmentData(teacher, "SCD-1018", "Principios Eléctricos y Aplicaciones Digitales", "4A", 2, 3, 5),
                new SubjectAssignmentData(teacher, "AEC-1034", "Fundamentos de Telecomunicaciones", "4B", 2, 2, 4)
            ],
            SupportActivities =
            [
                .. sample.SupportActivities,
                new SupportActivityData(teacher, "Investigación", 8, "Desarrollar un proyecto de investigación y presentarlo al comité interno"),
                new SupportActivityData(teacher, "Asesoría académica", 2, "Proporcionar asesorías a estudiantes con bajo rendimiento"),
                new SupportActivityData(teacher, "SGI", 2, "Desempeñar las actividades encomendadas en el Sistema de Gestión"),
                new SupportActivityData(teacher, "Academia", 2, "Desarrollar las actividades y recomendaciones del programa, como atender los cursos que se ofrecen a estudiantes")
            ]
        };

        var pdf = _renderer.Render(data, Letterhead(withFooter: true), _renderer.CurrentTemplateVersion);

        SaveSample(pdf, "oficio-individual-carga-grande.pdf");
        using var stream = new MemoryStream(pdf);
        using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Equal(1, document.PageCount);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Render_SameDataTwice_ShouldWork(int templateVersion)
    {
        var data = SampleDocumentData.Individual();

        AssertIsPdf(_renderer.Render(data, Letterhead(withFooter: false), templateVersion));
        AssertIsPdf(_renderer.Render(data, Letterhead(withFooter: false), templateVersion));
    }

    [Fact]
    public void Render_GeneralWithFirstTemplate_ShouldStillWork()
    {
        AssertIsPdf(_renderer.Render(SampleDocumentData.General(), Letterhead(withFooter: true), 1));
    }

    [Fact]
    public void Render_WithUnknownTemplateVersion_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(SampleDocumentData.Individual(), Letterhead(withFooter: false), 99));
    }

    [Fact]
    public void CurrentTemplateVersion_ShouldBeTwo()
    {
        Assert.Equal(2, _renderer.CurrentTemplateVersion);
    }

    private static DocumentLetterhead Letterhead(bool withFooter)
    {
        return new DocumentLetterhead(TestImages.LetterheadHeader, withFooter ? TestImages.LetterheadFooter : null);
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
