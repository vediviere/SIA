using MigraDoc.DocumentObjectModel;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Domain.Documents;
using SIA.DocumentsService.Domain.Enums;
using static SIA.DocumentsService.Infrastructure.Documents.Templates.TemplateStyles;

namespace SIA.DocumentsService.Infrastructure.Documents.Templates;

/// <summary>
/// Plantilla v1 de los oficios de carga académica (PLAN-09, sección 5). Diseño provisional hasta recibir el
/// formato institucional de referencia; ese diseño será la versión 2.
/// </summary>
internal sealed class AcademicLoadTemplateV1 : IAcademicLoadTemplate
{
    public int Version => 1;

    public Document Compose(AcademicLoadDocumentData data, DocumentLetterhead letterhead)
    {
        var document = new Document();
        document.Info.Title = data.DocumentType == DocumentType.AcademicLoadIndividual
            ? "Asignación de carga académica"
            : "Carga académica del programa";
        Apply(document);

        var section = document.AddSection();
        section.PageSetup = document.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.Letter;
        section.PageSetup.TopMargin = Unit.FromCentimeter(4);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2.5);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        section.PageSetup.HeaderDistance = Unit.FromCentimeter(0.8);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(0.8);

        AddLetterhead(section, letterhead, data);

        var place = section.AddParagraph($"{data.Institution.Place}, a {LongDate(data.IssuedOn)}");
        place.Format.Alignment = ParagraphAlignment.Right;
        place.Format.Font.Color = Muted;
        place.Format.SpaceAfter = Unit.FromPoint(8);

        if (data.DocumentType == DocumentType.AcademicLoadIndividual)
        {
            ComposeIndividual(section, data);
        }
        else
        {
            ComposeGeneral(section, data);
        }

        AddSignature(section, data.DivisionHead.DisplayName);

        return document;
    }

    private static void AddLetterhead(Section section, DocumentLetterhead letterhead, AcademicLoadDocumentData data)
    {
        var header = section.Headers.Primary.AddImage(ToImageSource(letterhead.HeaderImage));
        header.Width = Unit.FromCentimeter(ContentWidthCm);
        header.LockAspectRatio = true;

        if (letterhead.FooterImage is not null)
        {
            var footerImage = section.Footers.Primary.AddImage(ToImageSource(letterhead.FooterImage));
            footerImage.Width = Unit.FromCentimeter(ContentWidthCm);
            footerImage.LockAspectRatio = true;
        }

        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font.Size = 7.5;
        footer.Format.Font.Color = Muted;
        footer.Format.TabStops.AddTabStop(Unit.FromCentimeter(ContentWidthCm), TabAlignment.Right);
        footer.AddText($"{data.Institution.Name} · {data.Period.Name}");
        footer.AddTab();
        footer.AddText("Página ");
        footer.AddPageField();
        footer.AddText(" de ");
        footer.AddNumPagesField();
    }

    // PLAN-09, 5.2: oficio individual dirigido al docente.
    private static void ComposeIndividual(Section section, AcademicLoadDocumentData data)
    {
        var subject = section.AddParagraph("ASUNTO: Asignación de carga académica");
        subject.Format.Font.Bold = true;
        subject.Format.Alignment = ParagraphAlignment.Right;
        subject.Format.SpaceAfter = Unit.FromPoint(10);

        section.AddParagraph("Asignación de carga académica", "Title");
        AddInfoBlock(
            section,
            ("Docente", data.Teacher!.DisplayName),
            ("Periodo académico", data.Period.Name),
            ("Carrera o programa", data.Program.Name),
            ("Institución", data.Institution.Name));

        var totals = data.CalculateTotals();

        if (data.Subjects.Count > 0)
        {
            section.AddParagraph("Asignaturas asignadas", "SectionTitle");
            var table = AddTable(section, 0.9, 6.2, 2.3, 1.9, 1.9, 1.9, 2.5);
            AddHeaderRow(
                table,
                ("No.", ParagraphAlignment.Center),
                ("Asignatura", ParagraphAlignment.Left),
                ("Clave", ParagraphAlignment.Left),
                ("H. teóricas", ParagraphAlignment.Center),
                ("H. prácticas", ParagraphAlignment.Center),
                ("Créditos", ParagraphAlignment.Center),
                ("Grupo", ParagraphAlignment.Left));

            for (var i = 0; i < data.Subjects.Count; i++)
            {
                var item = data.Subjects[i];
                var row = AddBodyRow(table, i);
                AddCell(row, 0, (i + 1).ToString(), ParagraphAlignment.Center);
                AddCell(row, 1, item.SubjectName);
                AddCell(row, 2, item.SubjectCode);
                AddCell(row, 3, item.TheoryHours.ToString(), ParagraphAlignment.Center);
                AddCell(row, 4, item.PracticeHours.ToString(), ParagraphAlignment.Center);
                AddCell(row, 5, item.Credits.ToString(), ParagraphAlignment.Center);
                AddCell(row, 6, item.GroupName);
            }

            var totalRow = table.AddRow();
            totalRow.Shading.Color = Accent;
            totalRow.Format.Font.Bold = true;
            totalRow.Cells[0].MergeRight = 2;
            AddCell(totalRow, 0, "Totales", ParagraphAlignment.Right);
            AddCell(totalRow, 3, totals.TheoryHours.ToString(), ParagraphAlignment.Center);
            AddCell(totalRow, 4, totals.PracticeHours.ToString(), ParagraphAlignment.Center);
            AddCell(totalRow, 5, totals.Credits.ToString(), ParagraphAlignment.Center);
        }

        if (data.SupportActivities.Count > 0)
        {
            section.AddParagraph("Actividades de apoyo a la docencia", "SectionTitle");
            var table = AddTable(section, 6.6, 2.4, 8.6);
            AddHeaderRow(
                table,
                ("Actividad", ParagraphAlignment.Left),
                ("Horas por semana", ParagraphAlignment.Center),
                ("Observaciones", ParagraphAlignment.Left));

            for (var i = 0; i < data.SupportActivities.Count; i++)
            {
                var item = data.SupportActivities[i];
                var row = AddBodyRow(table, i);
                AddCell(row, 0, item.ActivityName);
                AddCell(row, 1, item.HoursPerWeek.ToString(), ParagraphAlignment.Center);
                AddCell(row, 2, item.Observations);
            }
        }

        section.AddParagraph("Resumen de horas", "SectionTitle");
        AddSummary(
            section,
            ("Frente a grupo", $"{totals.FaceToFaceHours} h"),
            ("Apoyo", $"{totals.SupportHours} h"),
            ("Total asignado", $"{totals.TotalHours} h"),
            ("Créditos", totals.Credits.ToString()));

        section.AddParagraph("Fechas académicas del periodo", "SectionTitle");
        var dates = AddTable(section, 12, 5.6);
        (string Label, DateOnly Date)[] items =
        [
            ("Entrega de instrumentación didáctica", data.Period.PlanningSubmissionDate),
            ("Primer reporte parcial", data.Period.FirstPartialGradeReportDate),
            ("Segundo reporte parcial", data.Period.SecondPartialGradeReportDate),
            ("Tercer reporte parcial", data.Period.ThirdPartialGradeReportDate),
            ("Entrega de actas finales", data.Period.FinalMinutesSubmissionDate)
        ];

        for (var i = 0; i < items.Length; i++)
        {
            var row = AddBodyRow(dates, i);
            AddCell(row, 0, items[i].Label);
            AddCell(row, 1, ShortDate(items[i].Date), ParagraphAlignment.Right).Format.Font.Bold = true;
        }
    }

    // PLAN-09, 5.1: oficio general del programa, organizado por grupo y dirigido al Jefe de División.
    private static void ComposeGeneral(Section section, AcademicLoadDocumentData data)
    {
        section.AddParagraph("Carga académica del programa", "Title");
        AddInfoBlock(
            section,
            ("Carrera o programa", data.Program.Name),
            ("Periodo académico", data.Period.Name),
            ("Institución", data.Institution.Name),
            ("Fecha de generación", LongDate(data.IssuedOn)));

        var groups = data.Subjects
            .GroupBy(subject => subject.GroupName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            section.AddParagraph($"Grupo {group.Key}", "SectionTitle");
            var table = AddTable(section, 0.9, 5.4, 2.2, 4.1, 1.7, 1.7, 1.6);
            AddHeaderRow(
                table,
                ("No.", ParagraphAlignment.Center),
                ("Asignatura", ParagraphAlignment.Left),
                ("Clave", ParagraphAlignment.Left),
                ("Docente", ParagraphAlignment.Left),
                ("H. teóricas", ParagraphAlignment.Center),
                ("H. prácticas", ParagraphAlignment.Center),
                ("Créditos", ParagraphAlignment.Center));

            var items = group.ToList();

            for (var i = 0; i < items.Count; i++)
            {
                var row = AddBodyRow(table, i);
                AddCell(row, 0, (i + 1).ToString(), ParagraphAlignment.Center);
                AddCell(row, 1, items[i].SubjectName);
                AddCell(row, 2, items[i].SubjectCode);
                AddCell(row, 3, items[i].TeacherName);
                AddCell(row, 4, items[i].TheoryHours.ToString(), ParagraphAlignment.Center);
                AddCell(row, 5, items[i].PracticeHours.ToString(), ParagraphAlignment.Center);
                AddCell(row, 6, items[i].Credits.ToString(), ParagraphAlignment.Center);
            }

            var groupTotals = AcademicLoadTotals.From(items, []);
            var totalRow = table.AddRow();
            totalRow.Shading.Color = Accent;
            totalRow.Format.Font.Bold = true;
            totalRow.Cells[0].MergeRight = 3;
            AddCell(totalRow, 0, "Totales del grupo", ParagraphAlignment.Right);
            AddCell(totalRow, 4, groupTotals.TheoryHours.ToString(), ParagraphAlignment.Center);
            AddCell(totalRow, 5, groupTotals.PracticeHours.ToString(), ParagraphAlignment.Center);
            AddCell(totalRow, 6, groupTotals.Credits.ToString(), ParagraphAlignment.Center);
        }

        if (data.SupportActivities.Count > 0)
        {
            section.AddParagraph("Actividades de apoyo por docente", "SectionTitle");
            var table = AddTable(section, 4.6, 4.8, 2.2, 6.0);
            AddHeaderRow(
                table,
                ("Docente", ParagraphAlignment.Left),
                ("Actividad", ParagraphAlignment.Left),
                ("Horas por semana", ParagraphAlignment.Center),
                ("Observaciones", ParagraphAlignment.Left));

            var activities = data.SupportActivities
                .OrderBy(activity => activity.TeacherName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            for (var i = 0; i < activities.Count; i++)
            {
                var row = AddBodyRow(table, i);
                AddCell(row, 0, activities[i].TeacherName);
                AddCell(row, 1, activities[i].ActivityName);
                AddCell(row, 2, activities[i].HoursPerWeek.ToString(), ParagraphAlignment.Center);
                AddCell(row, 3, activities[i].Observations);
            }
        }

        var totals = data.CalculateTotals();
        section.AddParagraph("Resumen general", "SectionTitle");
        AddSummary(
            section,
            ("Grupos", totals.Groups.ToString()),
            ("Asignaturas", totals.Subjects.ToString()),
            ("Docentes", totals.Teachers.ToString()));
        section.AddParagraph().Format.SpaceAfter = Unit.FromPoint(4);
        AddSummary(
            section,
            ("H. teóricas", totals.TheoryHours.ToString()),
            ("H. prácticas", totals.PracticeHours.ToString()),
            ("Frente a grupo", totals.FaceToFaceHours.ToString()),
            ("Apoyo", totals.SupportHours.ToString()),
            ("Total", totals.TotalHours.ToString()),
            ("Créditos", totals.Credits.ToString()));
    }

    private static string ToImageSource(byte[] image) => "base64:" + Convert.ToBase64String(image);
}
