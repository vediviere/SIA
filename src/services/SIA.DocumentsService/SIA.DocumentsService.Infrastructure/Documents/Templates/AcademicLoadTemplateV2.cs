using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using PdfSharp.Drawing;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Infrastructure.Documents.Fonts;

namespace SIA.DocumentsService.Infrastructure.Documents.Templates;

/// <summary>
/// Plantilla v2: formato institucional de referencia (PLAN-09, secciones 5 y 9). Conserva el orden y los textos del
/// oficio en papel, y muestra el periodo y las horas separadas de los créditos, como pide el PLAN-09.
/// Los logos, la dirección y la leyenda del año van en las imágenes del membrete.
/// </summary>
internal sealed class AcademicLoadTemplateV2 : IAcademicLoadTemplate
{
    private const double ContentWidthCm = 17.6;
    private const string LetterheadStyle = "LetterheadText";
    private const string SectionStyle = "SectionTitle";

    private static readonly Color Ink = new(0x1A, 0x1A, 0x1A);
    private static readonly Color HeaderFill = new(0xE6, 0xE6, 0xE6);
    private static readonly Color TotalFill = new(0xF3, 0xF3, 0xF3);

    public int Version => 2;

    public Document Compose(AcademicLoadDocumentData data, DocumentLetterhead letterhead)
    {
        var isIndividual = data.DocumentType == DocumentType.AcademicLoadIndividual;
        var document = new Document();
        document.Info.Title = isIndividual ? "Asignación de carga académica" : "Carga académica del programa";
        ApplyStyles(document);

        var section = document.AddSection();
        section.PageSetup = document.DefaultPageSetup.Clone();
        // El tamaño clonado es A4 y tiene prioridad sobre PageFormat; para carta hay que fijar ancho y alto.
        section.PageSetup.PageFormat = PageFormat.Letter;
        section.PageSetup.PageWidth = Unit.FromInch(8.5);
        section.PageSetup.PageHeight = Unit.FromInch(11);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        section.PageSetup.HeaderDistance = Unit.FromCentimeter(0.8);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(0.6);

        AddLetterhead(section, letterhead);
        AddReferenceBlock(section, data, isIndividual);

        if (isIndividual)
        {
            ComposeIndividual(section, data);
        }
        else
        {
            ComposeGeneral(section, data);
        }

        AddSignature(section, data);

        return document;
    }

    private static void ApplyStyles(Document document)
    {
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = DocumentFontResolver.FamilyName;
        normal.Font.Size = 9;
        normal.Font.Color = Ink;

        var letterheadText = document.Styles.AddStyle(LetterheadStyle, StyleNames.Normal);
        letterheadText.ParagraphFormat.Alignment = ParagraphAlignment.Right;
        letterheadText.ParagraphFormat.SpaceAfter = Unit.FromPoint(0.5);

        var sectionTitle = document.Styles.AddStyle(SectionStyle, StyleNames.Normal);
        sectionTitle.Font.Bold = true;
        sectionTitle.ParagraphFormat.SpaceBefore = Unit.FromPoint(10);
        sectionTitle.ParagraphFormat.SpaceAfter = Unit.FromPoint(4);
        sectionTitle.ParagraphFormat.KeepWithNext = true;
    }

    private static void AddLetterhead(Section section, DocumentLetterhead letterhead)
    {
        // Los márgenes salen del alto de las imágenes para que el membrete nunca tape el texto.
        var headerHeight = AddFittedImage(section.Headers.Primary, letterhead.HeaderImage, maxHeightCm: 3.5);
        section.PageSetup.TopMargin = Unit.FromCentimeter(0.8 + headerHeight + 0.4);

        var page = section.Footers.Primary.AddParagraph();
        page.Format.Font.Size = 7;
        page.Format.Alignment = ParagraphAlignment.Right;
        page.Format.SpaceAfter = Unit.FromPoint(4);
        page.AddText("Página ");
        page.AddPageField();
        page.AddText(" de ");
        page.AddNumPagesField();

        var footerHeight = letterhead.FooterImage is null
            ? 0
            : AddFittedImage(section.Footers.Primary, letterhead.FooterImage, maxHeightCm: 2.5);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(0.6 + footerHeight + 0.7);
    }

    /// <summary>
    /// Ajusta la imagen al ancho del texto sin pasar del alto máximo ni deformarla. Devuelve su alto en centímetros.
    /// </summary>
    private static double AddFittedImage(HeaderFooter area, byte[] content, double maxHeightCm)
    {
        var height = ContentWidthCm * HeightToWidthRatio(content);
        var image = area.AddParagraph().AddImage(ToImageSource(content));
        image.LockAspectRatio = true;

        if (height <= maxHeightCm)
        {
            image.Width = Unit.FromCentimeter(ContentWidthCm);

            return height;
        }

        image.Height = Unit.FromCentimeter(maxHeightCm);
        ((Paragraph)area.Elements.LastObject!).Format.Alignment = ParagraphAlignment.Center;

        return maxHeightCm;
    }

    // Si la imagen está dañada, MigraDoc dibuja un recuadro de error y sigue; un oficio no puede salir así.
    private static double HeightToWidthRatio(byte[] content)
    {
        try
        {
            using var stream = new MemoryStream(content, 0, content.Length, writable: false, publiclyVisible: true);
            using var image = XImage.FromStream(stream);

            return (double)image.PixelHeight / image.PixelWidth;
        }
        catch (InvalidOperationException exception)
        {
            throw new InvalidOperationException("La imagen del membrete está dañada o su formato no se puede usar en el oficio.", exception);
        }
    }

    // Áreas, lugar y fecha, número, asunto y periodo, alineados a la derecha como en el formato de referencia.
    private static void AddReferenceBlock(Section section, AcademicLoadDocumentData data, bool isIndividual)
    {
        section.AddParagraph(data.Institution.Name, LetterheadStyle).Format.Font.Bold = true;
        section.AddParagraph("Dirección General", LetterheadStyle);
        section.AddParagraph("Subdirección Académica", LetterheadStyle);
        section.AddParagraph($"Jefatura de División de {data.Program.Name}", LetterheadStyle).Format.SpaceAfter = Unit.FromPoint(6);

        section.AddParagraph($"{data.Institution.Place}, a {TemplateStyles.LongDate(data.IssuedOn)}", LetterheadStyle);

        if (isIndividual)
        {
            AddLabeledLine(section, "OFICIO: ", data.OfficialLetterNumber!);
        }

        AddLabeledLine(section, "ASUNTO: ", isIndividual ? "ASIGNACIÓN DE CARGA ACADÉMICA" : "CARGA ACADÉMICA DEL PROGRAMA");
        AddLabeledLine(section, "PERIODO: ", data.Period.Name);
    }

    private static void AddLabeledLine(Section section, string label, string value)
    {
        var line = section.AddParagraph(string.Empty, LetterheadStyle);
        line.AddFormattedText(label, TextFormat.Bold);
        line.AddText(value);
    }

    // PLAN-09, 5.2: oficio individual dirigido al docente.
    private static void ComposeIndividual(Section section, AcademicLoadDocumentData data)
    {
        var totals = data.CalculateTotals();

        AddAddressee(section, data);

        if (data.Subjects.Count > 0)
        {
            AddBody(
                section,
                "A través de este medio hago de su conocimiento que acorde a su perfil profesional y experiencia docente, " +
                "le informo que usted está considerado para impartir las siguientes asignaturas:");
            AddTeacherSubjects(section, data, totals);
        }

        var period = data.Period;
        AddBody(
            section,
            "Así mismo le notifico que por instrucciones de la Subdirección Académica se tiene que entregar la instrumentación " +
            $"didáctica a más tardar el día {Date(period.PlanningSubmissionDate)} en el formato correspondiente. Los reportes " +
            $"parciales serán: {Partial(1, period.FirstPartialGradeReportDate)}, {Partial(2, period.SecondPartialGradeReportDate)}, " +
            $"{Partial(3, period.ThirdPartialGradeReportDate)}, entrega de actas finales: {Date(period.FinalMinutesSubmissionDate)}.");

        if (data.SupportActivities.Count > 0)
        {
            // La fecha límite del programa de trabajo es la misma que la de la instrumentación didáctica.
            AddBody(
                section,
                "Con respecto a las horas de apoyo a la docencia para complementar su carga de trabajo académico, le comunico que " +
                "para validar la propuesta que a continuación se indica, deberá de presentar su anteproyecto, propuesta o programa " +
                "de trabajo por cada actividad con el visto bueno del departamento de desarrollo académico para su posterior " +
                $"autorización a más tardar el día {Date(period.PlanningSubmissionDate)}.");
            AddTeacherActivities(section, data, totals);
        }

        AddBody(
            section,
            $"Finalmente, le hago conocer que le fueron asignadas {totals.TotalHours} horas, tipo '{data.TeacherContractType}', " +
            "conforme a la distribución anterior. Sin otro particular, quedo a sus órdenes para atender cualquier duda o aclaración.",
            keepWithNext: true);
    }

    private static void AddAddressee(Section section, AcademicLoadDocumentData data)
    {
        var name = section.AddParagraph(Upper(data.Teacher!.DisplayName));
        name.Format.Font.Bold = true;
        name.Format.SpaceBefore = Unit.FromPoint(10);

        section.AddParagraph($"DOCENTE DE {Upper(data.Program.Name)}").Format.Font.Bold = true;
        section.AddParagraph("PRESENTE").Format.Font.Bold = true;
    }

    private static void AddTeacherSubjects(Section section, AcademicLoadDocumentData data, AcademicLoadTotals totals)
    {
        var table = AddTable(section, 0.9, 7.3, 2.1, 1.8, 1.8, 1.7, 2.0);
        AddHeaderRow(table, "NO.", "ASIGNATURA", "CLAVE", "HORAS TEÓRICAS", "HORAS PRÁCTICAS", "CRÉDITOS", "GRUPO");

        for (var i = 0; i < data.Subjects.Count; i++)
        {
            var item = data.Subjects[i];
            var row = table.AddRow();
            AddCell(row, 0, (i + 1).ToString(), ParagraphAlignment.Center);
            AddCell(row, 1, Upper(item.SubjectName));
            AddCell(row, 2, item.SubjectCode, ParagraphAlignment.Center);
            AddCell(row, 3, item.TheoryHours.ToString(), ParagraphAlignment.Center);
            AddCell(row, 4, item.PracticeHours.ToString(), ParagraphAlignment.Center);
            AddCell(row, 5, item.Credits.ToString(), ParagraphAlignment.Center);
            AddCell(row, 6, item.GroupName, ParagraphAlignment.Center);
        }

        var subtotal = AddTotalRow(table, "TOTALES", mergeRight: 2);
        AddCell(subtotal, 3, totals.TheoryHours.ToString(), ParagraphAlignment.Center);
        AddCell(subtotal, 4, totals.PracticeHours.ToString(), ParagraphAlignment.Center);
        AddCell(subtotal, 5, totals.Credits.ToString(), ParagraphAlignment.Center);

        var total = AddTotalRow(table, "TOTAL DE HORAS FRENTE A GRUPO", mergeRight: 5);
        AddCell(total, 6, totals.FaceToFaceHours.ToString(), ParagraphAlignment.Center);

        KeepTotalsWithLastRow(table, totalRows: 2);
    }

    private static void AddTeacherActivities(Section section, AcademicLoadDocumentData data, AcademicLoadTotals totals)
    {
        var table = AddTable(section, 5.4, 2.4, 9.8);
        AddHeaderRow(table, "ACTIVIDADES", "HORAS POR SEMANA", "OBSERVACIONES");

        foreach (var item in data.SupportActivities)
        {
            var row = table.AddRow();
            AddCell(row, 0, Upper(item.ActivityName));
            AddCell(row, 1, item.HoursPerWeek.ToString(), ParagraphAlignment.Center);
            AddCell(row, 2, item.Observations);
        }

        var total = AddTotalRow(table, "TOTAL DE HORAS", mergeRight: 0);
        AddCell(total, 1, totals.SupportHours.ToString(), ParagraphAlignment.Center);

        KeepTotalsWithLastRow(table, totalRows: 1);
    }

    // PLAN-09, 5.1: oficio general del programa, organizado por grupo y dirigido al Jefe de División. No lleva número.
    private static void ComposeGeneral(Section section, AcademicLoadDocumentData data)
    {
        var groups = data.Subjects
            .GroupBy(subject => subject.GroupName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            section.AddParagraph($"GRUPO {Upper(group.Key)}", SectionStyle);
            AddGroupSubjects(section, group.ToList());
        }

        var totals = data.CalculateTotals();

        if (data.SupportActivities.Count > 0)
        {
            section.AddParagraph("ACTIVIDADES DE APOYO POR DOCENTE", SectionStyle);
            AddProgramActivities(section, data, totals);
        }

        section.AddParagraph("RESUMEN GENERAL DE LA CARGA ACADÉMICA", SectionStyle);
        AddGeneralSummary(section, totals);
    }

    private static void AddGroupSubjects(Section section, List<SubjectAssignmentData> items)
    {
        var table = AddTable(section, 1.0, 5.0, 2.2, 4.2, 1.8, 1.8, 1.6);
        AddHeaderRow(table, "NO.", "ASIGNATURA", "CLAVE", "DOCENTE", "HORAS TEÓRICAS", "HORAS PRÁCTICAS", "CRÉDITOS");

        for (var i = 0; i < items.Count; i++)
        {
            var row = table.AddRow();
            AddCell(row, 0, (i + 1).ToString(), ParagraphAlignment.Center);
            AddCell(row, 1, Upper(items[i].SubjectName));
            AddCell(row, 2, items[i].SubjectCode, ParagraphAlignment.Center);
            AddCell(row, 3, items[i].TeacherName);
            AddCell(row, 4, items[i].TheoryHours.ToString(), ParagraphAlignment.Center);
            AddCell(row, 5, items[i].PracticeHours.ToString(), ParagraphAlignment.Center);
            AddCell(row, 6, items[i].Credits.ToString(), ParagraphAlignment.Center);
        }

        var totals = AcademicLoadTotals.From(items, []);
        var total = AddTotalRow(table, "TOTALES DEL GRUPO", mergeRight: 3);
        AddCell(total, 4, totals.TheoryHours.ToString(), ParagraphAlignment.Center);
        AddCell(total, 5, totals.PracticeHours.ToString(), ParagraphAlignment.Center);
        AddCell(total, 6, totals.Credits.ToString(), ParagraphAlignment.Center);

        KeepTotalsWithLastRow(table, totalRows: 1);
    }

    private static void AddProgramActivities(Section section, AcademicLoadDocumentData data, AcademicLoadTotals totals)
    {
        var table = AddTable(section, 4.6, 4.6, 2.4, 6.0);
        AddHeaderRow(table, "DOCENTE", "ACTIVIDAD", "HORAS POR SEMANA", "OBSERVACIONES");

        foreach (var item in data.SupportActivities.OrderBy(activity => activity.TeacherName, StringComparer.OrdinalIgnoreCase))
        {
            var row = table.AddRow();
            AddCell(row, 0, item.TeacherName);
            AddCell(row, 1, Upper(item.ActivityName));
            AddCell(row, 2, item.HoursPerWeek.ToString(), ParagraphAlignment.Center);
            AddCell(row, 3, item.Observations);
        }

        var total = AddTotalRow(table, "TOTAL DE HORAS", mergeRight: 1);
        AddCell(total, 2, totals.SupportHours.ToString(), ParagraphAlignment.Center);

        KeepTotalsWithLastRow(table, totalRows: 1);
    }

    private static void AddGeneralSummary(Section section, AcademicLoadTotals totals)
    {
        (string Label, int Value)[] items =
        [
            ("Grupos atendidos", totals.Groups),
            ("Asignaturas asignadas", totals.Subjects),
            ("Docentes participantes", totals.Teachers),
            ("Horas teóricas", totals.TheoryHours),
            ("Horas prácticas", totals.PracticeHours),
            ("Horas frente a grupo", totals.FaceToFaceHours),
            ("Horas de apoyo", totals.SupportHours),
            ("Total general de horas asignadas", totals.TotalHours),
            ("Créditos de las asignaturas", totals.Credits)
        ];

        var table = AddTable(section, 8, 2.4);

        foreach (var (label, value) in items)
        {
            var row = table.AddRow();
            AddCell(row, 0, label);
            AddCell(row, 1, value.ToString(), ParagraphAlignment.Center).Format.Font.Bold = true;
        }

        // El resumen no se parte entre páginas.
        table.Rows[0].KeepWith = items.Length - 1;
    }

    // Solo firma el Jefe de División (PLAN-09, 5.1.1 E y 5.2.1 G). El bloque completo queda en la misma página.
    private static void AddSignature(Section section, AcademicLoadDocumentData data)
    {
        var closing = section.AddParagraph("ATENTAMENTE");
        closing.Format.Font.Bold = true;
        closing.Format.SpaceBefore = Unit.FromPoint(10);
        closing.Format.KeepWithNext = true;

        foreach (var text in new[]
        {
            "Excelencia en Educación Tecnológica®",
            "\"Calidad, Ciencia e Innovación para el Desarrollo y Crecimiento de la Nación\""
        })
        {
            var motto = section.AddParagraph(text);
            motto.Format.Font.Bold = true;
            motto.Format.Font.Italic = true;
            motto.Format.KeepWithNext = true;
        }

        var name = section.AddParagraph(Upper(data.DivisionHead.DisplayName));
        name.Format.Font.Bold = true;
        name.Format.SpaceBefore = Unit.FromCentimeter(1.8);
        name.Format.KeepWithNext = true;

        var role = section.AddParagraph($"JEFE(A) DE DIVISIÓN DE {Upper(data.Program.Name)}");
        role.Format.Font.Bold = true;
        role.Format.KeepWithNext = true;

        section.AddParagraph(Upper(data.Institution.Name)).Format.Font.Bold = true;
    }

    // keepWithNext evita que la firma quede sola en otra página.
    private static void AddBody(Section section, string text, bool keepWithNext = false)
    {
        var paragraph = section.AddParagraph(text);
        paragraph.Format.KeepWithNext = keepWithNext;
        paragraph.Format.Alignment = ParagraphAlignment.Justify;
        paragraph.Format.SpaceBefore = Unit.FromPoint(6);
        paragraph.Format.SpaceAfter = Unit.FromPoint(4);
    }

    private static Table AddTable(Section section, params double[] widthsCm)
    {
        var table = section.AddTable();
        table.Borders.Width = 0.5;
        table.Borders.Color = Ink;
        table.TopPadding = Unit.FromPoint(1.2);
        table.BottomPadding = Unit.FromPoint(1.2);
        table.LeftPadding = Unit.FromPoint(4);
        table.RightPadding = Unit.FromPoint(4);
        table.Format.Font.Size = 8;
        // Por omisión MigraDoc saca la tabla del margen lo que mide el relleno izquierdo.
        table.Rows.LeftIndent = 0;

        foreach (var width in widthsCm)
        {
            table.AddColumn(Unit.FromCentimeter(width));
        }

        return table;
    }

    private static void AddHeaderRow(Table table, params string[] titles)
    {
        var row = table.AddRow();
        row.HeadingFormat = true;
        row.Shading.Color = HeaderFill;
        row.Format.Font.Bold = true;
        row.Format.Font.Size = 7;

        for (var i = 0; i < titles.Length; i++)
        {
            AddCell(row, i, titles[i], ParagraphAlignment.Center);
        }
    }

    private static Row AddTotalRow(Table table, string label, int mergeRight)
    {
        var row = table.AddRow();
        row.Shading.Color = TotalFill;
        row.Format.Font.Bold = true;
        row.Cells[0].MergeRight = mergeRight;
        AddCell(row, 0, label, ParagraphAlignment.Right);

        return row;
    }

    private static void KeepTotalsWithLastRow(Table table, int totalRows)
    {
        table.Rows[table.Rows.Count - 1 - totalRows].KeepWith = totalRows;
    }

    private static Paragraph AddCell(Row row, int index, string text, ParagraphAlignment alignment = ParagraphAlignment.Left)
    {
        var cell = row.Cells[index];
        cell.VerticalAlignment = VerticalAlignment.Center;
        var paragraph = cell.AddParagraph(text);
        paragraph.Format.Alignment = alignment;

        return paragraph;
    }

    private static string Date(DateOnly date) => TemplateStyles.ShortDate(date);

    // Con espacios de no separación y guion corto (con el guion normal sí corta la línea), para que el número del parcial y su fecha queden en la misma línea.
    private static string Partial(int number, DateOnly date) => $"{number}°\u00A0\u2013\u00A0{Date(date)}";

    private static string Upper(string text) => text.ToUpperInvariant();

    private static string ToImageSource(byte[] image) => "base64:" + Convert.ToBase64String(image);
}
