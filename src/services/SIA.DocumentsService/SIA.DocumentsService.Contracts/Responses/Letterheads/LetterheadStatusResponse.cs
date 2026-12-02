namespace SIA.DocumentsService.Contracts.Responses.Letterheads;

/// <summary>
/// Estado del membrete para el periodo académico vigente. El frontend muestra el recordatorio de cambiar el
/// membrete cuando <see cref="RequiresUpdate"/> es <c>true</c> (ADR-04, sección 2.2).
/// </summary>
public sealed record LetterheadStatusResponse(
    bool RequiresUpdate,
    string Reason,
    CurrentAcademicPeriodResponse? CurrentAcademicPeriod,
    LetterheadResponse? EffectiveLetterhead);

public sealed record CurrentAcademicPeriodResponse(
    Guid AcademicPeriodId,
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate);
