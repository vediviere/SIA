using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using SIA.DocumentsService.Infrastructure.Documents.Fonts;

namespace SIA.DocumentsService.Infrastructure.Documents.Templates;

/// <summary>
/// Estilos y piezas comunes de la plantilla v1. Al cambiar el diseño se crea una plantilla nueva en lugar de
/// modificar estos valores (ADR-04, sección 2.3).
/// </summary>
internal static class TemplateStyles
{
    public const double ContentWidthCm = 17.6;

    public static readonly Color Primary = new(0x1F, 0x3A, 0x5F);
    public static readonly Color Accent = new(0xE8, 0xEE, 0xF5);
    public static readonly Color Zebra = new(0xF7, 0xF9, 0xFB);
    public static readonly Color Line = new(0xC9, 0xD3, 0xDF);
    public static readonly Color Muted = new(0x5B, 0x67, 0x75);
    public static readonly Color Text = new(0x22, 0x2B, 0x36);

    private static readonly string[] Months =
    [
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    ];

    public static void Apply(Document document)
    {
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = DocumentFontResolver.FamilyName;
        normal.Font.Size = 9.5;
        normal.Font.Color = Text;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(2);

        var title = document.Styles.AddStyle("Title", StyleNames.Normal);
        title.Font.Size = 14;
        title.Font.Bold = true;
        title.Font.Color = Primary;
        title.ParagraphFormat.SpaceAfter = Unit.FromPoint(6);

        var label = document.Styles.AddStyle("Label", StyleNames.Normal);
        label.Font.Size = 7.5;
        label.Font.Color = Muted;
        label.ParagraphFormat.SpaceAfter = 0;

        var sectionTitle = document.Styles.AddStyle("SectionTitle", StyleNames.Normal);
        sectionTitle.Font.Size = 10.5;
        sectionTitle.Font.Bold = true;
        sectionTitle.Font.Color = Primary;
        sectionTitle.ParagraphFormat.SpaceBefore = Unit.FromPoint(12);
        sectionTitle.ParagraphFormat.SpaceAfter = Unit.FromPoint(5);
        sectionTitle.ParagraphFormat.KeepWithNext = true;
        sectionTitle.ParagraphFormat.Borders.Bottom.Width = 1;
        sectionTitle.ParagraphFormat.Borders.Bottom.Color = Primary;
        sectionTitle.ParagraphFormat.Borders.DistanceFromBottom = Unit.FromPoint(3);
    }

    /// <summary>
    /// Fecha en español sin depender de la cultura del servidor (los contenedores pueden no traer datos de ICU).
    /// </summary>
    public static string LongDate(DateOnly date) => $"{date.Day} de {Months[date.Month - 1]} de {date.Year}";

    public static string ShortDate(DateOnly date) => date.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);

    public static Table AddTable(Section section, params double[] widthsCm)
    {
        var table = section.AddTable();
        table.Borders.Width = 0;
        table.TopPadding = Unit.FromPoint(4);
        table.BottomPadding = Unit.FromPoint(4);
        table.LeftPadding = Unit.FromPoint(5);
        table.RightPadding = Unit.FromPoint(5);

        foreach (var width in widthsCm)
        {
            table.AddColumn(Unit.FromCentimeter(width));
        }

        return table;
    }

    public static void AddHeaderRow(Table table, params (string Text, ParagraphAlignment Alignment)[] cells)
    {
        var row = table.AddRow();
        row.HeadingFormat = true;
        row.Shading.Color = Primary;
        row.Format.Font.Bold = true;
        row.Format.Font.Color = Colors.White;
        row.Format.Font.Size = 8.5;

        for (var i = 0; i < cells.Length; i++)
        {
            AddCell(row, i, cells[i].Text, cells[i].Alignment);
        }
    }

    public static Row AddBodyRow(Table table, int index)
    {
        var row = table.AddRow();
        row.Borders.Bottom.Width = 0.5;
        row.Borders.Bottom.Color = Line;

        if (index % 2 == 1)
        {
            row.Shading.Color = Zebra;
        }

        return row;
    }

    public static Paragraph AddCell(Row row, int index, string text, ParagraphAlignment alignment = ParagraphAlignment.Left)
    {
        var cell = row.Cells[index];
        cell.VerticalAlignment = VerticalAlignment.Center;
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Alignment = alignment;

        return paragraph;
    }

    public static void AddInfoBlock(Section section, params (string Label, string Value)[] items)
    {
        var table = section.AddTable();
        table.Shading.Color = Accent;
        table.LeftPadding = Unit.FromPoint(8);
        table.RightPadding = Unit.FromPoint(8);
        table.TopPadding = Unit.FromPoint(5);
        table.BottomPadding = Unit.FromPoint(5);
        table.AddColumn(Unit.FromCentimeter(ContentWidthCm / 2));
        table.AddColumn(Unit.FromCentimeter(ContentWidthCm / 2));

        for (var i = 0; i < items.Length; i += 2)
        {
            var row = table.AddRow();

            for (var column = 0; column < 2 && i + column < items.Length; column++)
            {
                var (label, value) = items[i + column];
                row.Cells[column].AddParagraph(label.ToUpperInvariant()).Style = "Label";
                row.Cells[column].AddParagraph(value).Format.Font.Bold = true;
            }
        }
    }

    public static void AddSummary(Section section, params (string Label, string Value)[] items)
    {
        var table = section.AddTable();
        table.Shading.Color = Accent;
        table.TopPadding = Unit.FromPoint(5);
        table.BottomPadding = Unit.FromPoint(5);

        foreach (var _ in items)
        {
            table.AddColumn(Unit.FromCentimeter(ContentWidthCm / items.Length));
        }

        var labels = table.AddRow();
        var values = table.AddRow();

        for (var i = 0; i < items.Length; i++)
        {
            var label = labels.Cells[i].AddParagraph(items[i].Label);
            label.Style = "Label";
            label.Format.Alignment = ParagraphAlignment.Center;

            var value = values.Cells[i].AddParagraph(items[i].Value);
            value.Format.Alignment = ParagraphAlignment.Center;
            value.Format.Font.Size = 13;
            value.Format.Font.Bold = true;
            value.Format.Font.Color = Primary;
        }
    }

    /// <summary>
    /// Solo el espacio de firma del Jefe de División (PLAN-09, 5.1.1 E y 5.2.1 G). No se separa en otra página.
    /// </summary>
    public static void AddSignature(Section section, string name)
    {
        var spacer = section.AddParagraph();
        spacer.Format.SpaceBefore = Unit.FromCentimeter(1.5);
        spacer.Format.KeepWithNext = true;

        var signature = section.AddParagraph(name);
        signature.Format.Alignment = ParagraphAlignment.Center;
        signature.Format.Font.Bold = true;
        signature.Format.KeepWithNext = true;
        signature.Format.LeftIndent = Unit.FromCentimeter(4.5);
        signature.Format.RightIndent = Unit.FromCentimeter(4.5);
        signature.Format.Borders.Top.Width = 0.75;
        signature.Format.Borders.Top.Color = Text;
        signature.Format.Borders.DistanceFromTop = Unit.FromPoint(4);

        var role = section.AddParagraph("Jefe(a) de División");
        role.Style = "Label";
        role.Format.Alignment = ParagraphAlignment.Center;
    }
}
