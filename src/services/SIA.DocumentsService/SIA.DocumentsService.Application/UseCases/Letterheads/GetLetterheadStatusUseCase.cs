using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Contracts.Responses.Letterheads;

namespace SIA.DocumentsService.Application.UseCases.Letterheads;

/// <summary>
/// Indica si el periodo académico vigente ya tiene un membrete propio. El membrete cambia cada semestre:
/// si el membrete en uso empezó antes que el periodo vigente, el frontend recuerda subir uno nuevo.
/// </summary>
public sealed class GetLetterheadStatusUseCase
{
    private readonly ILetterheadQueries _queries;
    private readonly TimeProvider _timeProvider;

    public GetLetterheadStatusUseCase(ILetterheadQueries queries, TimeProvider timeProvider)
    {
        _queries = queries;
        _timeProvider = timeProvider;
    }

    public async Task<LetterheadStatusResponse> ExecuteAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        var period = await _queries.GetCurrentAcademicPeriodAsync(today, cancellationToken);
        var effective = await _queries.GetEffectiveAsync(today, cancellationToken);

        if (effective is null)
        {
            return new LetterheadStatusResponse(true, "No hay un membrete registrado para la fecha actual.", period, null);
        }

        if (period is null)
        {
            return new LetterheadStatusResponse(false, "No hay un periodo académico vigente.", null, effective);
        }

        return effective.ValidFrom < period.StartDate
            ? new LetterheadStatusResponse(true, $"El periodo {period.Name} aún no tiene un membrete propio.", period, effective)
            : new LetterheadStatusResponse(false, $"El periodo {period.Name} ya tiene membrete.", period, effective);
    }
}
