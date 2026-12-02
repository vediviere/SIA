namespace SIA.DocumentsService.Domain.References;

/// <summary>
/// Periodo académico de AcademicService con las fechas que el oficio individual muestra (PLAN-09, 5.2.1 F).
/// </summary>
public sealed class AcademicPeriodReference : ReferenceData
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 100;

    private AcademicPeriodReference()
    {
    }

    private AcademicPeriodReference(Guid academicPeriodId, Guid tenantId, bool isActive, DateTime occurredAtUtc)
        : base(academicPeriodId, tenantId, isActive, occurredAtUtc)
    {
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }

    /// <summary>
    /// Fecha límite de entrega de instrumentación didáctica.
    /// </summary>
    public DateOnly PlanningSubmissionDate { get; private set; }

    public DateOnly FirstPartialGradeReportDate { get; private set; }
    public DateOnly SecondPartialGradeReportDate { get; private set; }
    public DateOnly ThirdPartialGradeReportDate { get; private set; }
    public DateOnly FinalMinutesSubmissionDate { get; private set; }

    public static AcademicPeriodReference Create(
        Guid academicPeriodId,
        Guid tenantId,
        AcademicPeriodData data,
        bool isActive,
        DateTime occurredAtUtc)
    {
        var period = new AcademicPeriodReference(academicPeriodId, tenantId, isActive, occurredAtUtc);
        period.SetData(data);

        return period;
    }

    /// <returns><c>false</c> si el evento es más antiguo que el último aplicado.</returns>
    public bool Apply(AcademicPeriodData data, bool isActive, DateTime occurredAtUtc)
    {
        if (occurredAtUtc < SourceOccurredAtUtc)
        {
            return false;
        }

        SetData(data);

        return TryApply(isActive, occurredAtUtc);
    }

    private void SetData(AcademicPeriodData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var validCode = RequiredText(data.Code, CodeMaxLength, nameof(data.Code), "La clave del periodo");
        var validName = RequiredText(data.Name, NameMaxLength, nameof(data.Name), "El nombre del periodo");

        if (data.EndDate < data.StartDate)
        {
            throw new ArgumentException("La fecha de fin del periodo no puede ser anterior a la de inicio.", nameof(data));
        }

        Code = validCode;
        Name = validName;
        StartDate = data.StartDate;
        EndDate = data.EndDate;
        PlanningSubmissionDate = data.PlanningSubmissionDate;
        FirstPartialGradeReportDate = data.FirstPartialGradeReportDate;
        SecondPartialGradeReportDate = data.SecondPartialGradeReportDate;
        ThirdPartialGradeReportDate = data.ThirdPartialGradeReportDate;
        FinalMinutesSubmissionDate = data.FinalMinutesSubmissionDate;
    }
}

/// <summary>
/// Datos del periodo que se copian; agrupa las fechas para no pasar diez parámetros sueltos.
/// </summary>
public sealed record AcademicPeriodData(
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly PlanningSubmissionDate,
    DateOnly FirstPartialGradeReportDate,
    DateOnly SecondPartialGradeReportDate,
    DateOnly ThirdPartialGradeReportDate,
    DateOnly FinalMinutesSubmissionDate);
