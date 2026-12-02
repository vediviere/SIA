using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Contracts.Responses.Letterheads;
using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Application.UseCases.Letterheads;

/// <summary>
/// Registra un membrete nuevo para el tenant con su fecha de vigencia. No hay un evento de integración:
/// el membrete solo lo usa DocumentsService y ningún otro servicio reacciona a él.
/// </summary>
public sealed class CreateLetterheadUseCase
{
    private readonly ILetterheadDataStore _dataStore;
    private readonly TimeProvider _timeProvider;

    public CreateLetterheadUseCase(ILetterheadDataStore dataStore, TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _timeProvider = timeProvider;
    }

    public async Task<LetterheadResponse> ExecuteAsync(CreateLetterheadCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (await _dataStore.ExistsWithValidFromAsync(command.ValidFrom, cancellationToken))
        {
            throw new DuplicateLetterheadException(command.ValidFrom);
        }

        var letterhead = Letterhead.Create(
            command.TenantId,
            command.ValidFrom,
            command.InstitutionName,
            command.Place,
            command.HeaderImage,
            command.FooterImage,
            command.UploadedByUserId,
            _timeProvider.GetUtcNow().UtcDateTime);

        await _dataStore.AddAsync(letterhead, cancellationToken);

        return new LetterheadResponse(
            letterhead.Id,
            letterhead.ValidFrom,
            letterhead.InstitutionName,
            letterhead.Place,
            letterhead.HeaderImage.ContentType,
            letterhead.FooterImage is not null,
            letterhead.UploadedByUserId,
            letterhead.CreatedAtUtc);
    }
}
