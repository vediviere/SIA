using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.Interfaces.Queries;

namespace SIA.DocumentsService.Application.UseCases.Letterheads;

/// <summary>
/// Imagen de encabezado o de pie de un membrete del tenant, para que el administrador la revise.
/// </summary>
public sealed class GetLetterheadImageUseCase
{
    private readonly ILetterheadQueries _queries;

    public GetLetterheadImageUseCase(ILetterheadQueries queries)
    {
        _queries = queries;
    }

    public async Task<LetterheadImageDto> ExecuteAsync(Guid letterheadId, LetterheadImageKind kind, CancellationToken cancellationToken)
    {
        var image = await _queries.GetImageAsync(letterheadId, kind, cancellationToken);

        if (image is not null)
        {
            return image;
        }

        // El membrete existe pero no tiene pie: se distingue para que el mensaje sea claro.
        if (kind == LetterheadImageKind.Footer
            && await _queries.GetImageAsync(letterheadId, LetterheadImageKind.Header, cancellationToken) is not null)
        {
            throw new LetterheadImageNotFoundException(letterheadId);
        }

        throw new LetterheadNotFoundException(letterheadId);
    }
}
