using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Infrastructure.Documents.Templates;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Infrastructure.Documents;

public sealed class AcademicLoadTemplateV2Tests
{
    private static readonly DocumentLetterhead Letterhead = new(TestImages.Png, TestImages.Png);

    [Fact]
    public void Compose_Individual_ShouldShowReferenceData()
    {
        var lines = Lines(SampleDocumentData.Individual());

        Assert.Contains("Jefatura de División de Ingeniería en Sistemas Computacionales", lines);
        Assert.Contains("Ciudad de México, a 5 de agosto de 2026", lines);
        Assert.Contains("OFICIO: JDISC/001/2026", lines);
        Assert.Contains("ASUNTO: ASIGNACIÓN DE CARGA ACADÉMICA", lines);
        Assert.Contains("PERIODO: Agosto-Diciembre 2026", lines);
        Assert.Contains("MTRA. ANA MARÍA NÚÑEZ LÓPEZ", lines);
        Assert.Contains("DR. JOSÉ ÍÑIGUEZ PEÑA", lines);
    }

    [Fact]
    public void Compose_Individual_ShouldShowHoursAndContractType()
    {
        var lines = Lines(SampleDocumentData.Individual());

        Assert.Contains(lines, line => line.Contains("fueron asignadas 18 horas, tipo 'Profesor de Asignatura B'"));
        // Horas teóricas, prácticas y créditos en columnas separadas (PLAN-09, 5.2.1 C).
        Assert.Contains("1|PROGRAMACIÓN ORIENTADA A OBJETOS|SCD-1020|3|2|5|3A", lines);
        Assert.Contains(lines, line => line.StartsWith("TOTAL DE HORAS FRENTE A GRUPO|") && line.EndsWith("|14"));
        Assert.Contains("TOTAL DE HORAS|4|", lines);
    }

    [Fact]
    public void Compose_Individual_ShouldUsePlanningDateForWorkProgram()
    {
        var lines = Lines(SampleDocumentData.Individual());

        Assert.Contains(lines, line => line.Contains("instrumentación didáctica a más tardar el día 28/08/2026"));
        Assert.Contains(lines, line => line.Contains("posterior autorización a más tardar el día 28/08/2026"));
        Assert.Contains(lines, line => line.Contains("1° - 25/09/2026, 2° - 30/10/2026, 3° - 27/11/2026, entrega de actas finales: 11/12/2026"));
    }

    [Fact]
    public void Compose_IndividualWithoutActivities_ShouldOmitTheirSection()
    {
        var lines = Lines(SampleDocumentData.Individual() with { SupportActivities = [] });

        Assert.DoesNotContain(lines, line => line.Contains("horas de apoyo a la docencia"));
        Assert.DoesNotContain(lines, line => line.StartsWith("ACTIVIDADES|"));
    }

    [Fact]
    public void Compose_General_ShouldGroupSubjectsAndOmitLetterNumber()
    {
        var lines = Lines(SampleDocumentData.General());

        Assert.Contains("ASUNTO: CARGA ACADÉMICA DEL PROGRAMA", lines);
        Assert.Contains("PERIODO: Agosto-Diciembre 2026", lines);
        Assert.Contains("GRUPO 3A", lines);
        Assert.Contains("GRUPO 3B", lines);
        Assert.Contains("Docentes participantes|2", lines);
        Assert.Contains("Total general de horas asignadas|21", lines);
        Assert.DoesNotContain(lines, line => line.StartsWith("OFICIO:"));
    }

    [Fact]
    public void Compose_ShouldUseLetterPageAndLeaveRoomForLetterhead()
    {
        var wide = new AcademicLoadTemplateV2().Compose(
            SampleDocumentData.Individual(),
            new DocumentLetterhead(TestImages.LetterheadHeader, TestImages.LetterheadFooter));
        // La imagen de 1x1 ocuparía 17.6 cm de alto; se limita para que el oficio siga cabiendo.
        var square = new AcademicLoadTemplateV2().Compose(SampleDocumentData.Individual(), Letterhead);

        Assert.Equal(8.5, wide.LastSection.PageSetup.PageWidth.Inch, 2);
        Assert.Equal(11, wide.LastSection.PageSetup.PageHeight.Inch, 2);
        Assert.Equal(3.4, wide.LastSection.PageSetup.TopMargin.Centimeter, 2);
        Assert.Equal(4.7, square.LastSection.PageSetup.TopMargin.Centimeter, 2);
    }

    [Fact]
    public void Compose_WithDamagedLetterhead_ShouldThrow()
    {
        // Pasa la detección por firma, pero no es una imagen completa.
        var damaged = new DocumentLetterhead(TestImages.Jpeg, null);

        Assert.Throws<InvalidOperationException>(() =>
            new AcademicLoadTemplateV2().Compose(SampleDocumentData.Individual(), damaged));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Compose_ShouldNotAddCopies(bool individual)
    {
        var lines = Lines(individual ? SampleDocumentData.Individual() : SampleDocumentData.General());

        Assert.DoesNotContain(lines, line => line.Contains("c.c.p", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Texto del documento: un párrafo por línea y las celdas de cada fila separadas con "|".
    /// </summary>
    private static List<string> Lines(AcademicLoadDocumentData data)
    {
        var document = new AcademicLoadTemplateV2().Compose(data, Letterhead);
        var lines = new List<string>();

        foreach (var element in document.LastSection.Elements)
        {
            if (element is Paragraph paragraph)
            {
                lines.Add(TextOf(paragraph.Elements));
            }
            else if (element is Table table)
            {
                for (var row = 0; row < table.Rows.Count; row++)
                {
                    lines.Add(string.Join('|', Enumerable.Range(0, table.Columns.Count).Select(column => CellText(table[row, column]))));
                }
            }
        }

        return lines;
    }

    private static string CellText(Cell cell) =>
        string.Concat(cell.Elements.OfType<Paragraph>().Select(paragraph => TextOf(paragraph.Elements)));

    private static string TextOf(ParagraphElements elements)
    {
        return string.Concat(elements.Select(element => element switch
        {
            Text text => text.Content.Replace('\u00A0', ' ').Replace('\u2013', '-'),
            FormattedText formatted => TextOf(formatted.Elements),
            Character => " ",
            _ => string.Empty
        }));
    }
}
