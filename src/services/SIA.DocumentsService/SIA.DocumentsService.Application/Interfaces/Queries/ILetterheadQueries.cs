using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Contracts.Responses.Letterheads;

namespace SIA.DocumentsService.Application.Interfaces.Queries;

/// <summary>
/// Lecturas de membretes y del periodo vigente del tenant actual (ADR-03).
/// </summary>
public interface ILetterheadQueries
{
    Task<IReadOnlyList<LetterheadResponse>> ListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Membrete con la fecha de vigencia más reciente que no sea posterior a <paramref name="date"/>.
    /// </summary>
    Task<LetterheadResponse?> GetEffectiveAsync(DateOnly date, CancellationToken cancellationToken);

    Task<LetterheadImageDto?> GetImageAsync(Guid letterheadId, LetterheadImageKind kind, CancellationToken cancellationToken);

    /// <summary>
    /// Periodo activo que contiene <paramref name="date"/> según las copias locales (ADR-04, sección 6).
    /// </summary>
    Task<CurrentAcademicPeriodResponse?> GetCurrentAcademicPeriodAsync(DateOnly date, CancellationToken cancellationToken);
}
