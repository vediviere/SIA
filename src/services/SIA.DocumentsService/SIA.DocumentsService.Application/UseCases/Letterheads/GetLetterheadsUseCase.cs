using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Contracts.Responses.Letterheads;

namespace SIA.DocumentsService.Application.UseCases.Letterheads;

/// <summary>
/// Membretes del tenant, del más reciente al más antiguo.
/// </summary>
public sealed class GetLetterheadsUseCase
{
    private readonly ILetterheadQueries _queries;

    public GetLetterheadsUseCase(ILetterheadQueries queries)
    {
        _queries = queries;
    }

    public Task<IReadOnlyList<LetterheadResponse>> ExecuteAsync(CancellationToken cancellationToken)
    {
        return _queries.ListAsync(cancellationToken);
    }
}
