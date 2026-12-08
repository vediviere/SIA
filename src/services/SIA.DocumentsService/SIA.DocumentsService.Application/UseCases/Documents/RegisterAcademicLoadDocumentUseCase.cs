using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Domain.Entities;

namespace SIA.DocumentsService.Application.UseCases.Documents;

/// <summary>
/// Registra una versión de un oficio de carga académica: guarda su foto de datos, la versión de plantilla vigente y
/// el membrete vigente en la fecha de emisión (ADR-04). El PDF no se guarda; se genera al descargar.
/// Si la foto, el membrete y la plantilla son los mismos que los de la versión vigente, no crea otra versión.
/// </summary>
public sealed class RegisterAcademicLoadDocumentUseCase
{
    private readonly IDocumentDataStore _dataStore;
    private readonly ILetterheadQueries _letterheadQueries;
    private readonly IDocumentDataSerializer _serializer;
    private readonly IAcademicLoadDocumentRenderer _renderer;
    private readonly TimeProvider _timeProvider;

    public RegisterAcademicLoadDocumentUseCase(
        IDocumentDataStore dataStore,
        ILetterheadQueries letterheadQueries,
        IDocumentDataSerializer serializer,
        IAcademicLoadDocumentRenderer renderer,
        TimeProvider timeProvider)
    {
        _dataStore = dataStore;
        _letterheadQueries = letterheadQueries;
        _serializer = serializer;
        _renderer = renderer;
        _timeProvider = timeProvider;
    }

    public async Task<RegisteredDocumentDto> ExecuteAsync(RegisterAcademicLoadDocumentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Data);
        ArgumentNullException.ThrowIfNull(command.Scope);

        var letterhead = await _letterheadQueries.GetEffectiveAsync(command.Data.IssuedOn, cancellationToken)
            ?? throw new LetterheadNotAvailableException(command.Data.IssuedOn);

        var content = new DocumentContent(
            _serializer.Serialize(command.Data),
            _renderer.CurrentTemplateVersion,
            letterhead.LetterheadId);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var current = await _dataStore.GetCurrentAsync(command.Data.DocumentType, command.SourceType, command.SourceId, cancellationToken);

        if (current is not null && HasSameContent(current, content))
        {
            return new RegisteredDocumentDto(current.Id, current.Version, IsNewVersion: false);
        }

        var document = current is null
            ? Document.CreateFirstVersion(
                command.TenantId,
                command.Data.DocumentType,
                command.SourceType,
                command.SourceId,
                command.Scope,
                content,
                command.CorrelationId,
                now)
            : current.CreateNextVersion(content, command.CorrelationId, now);

        await _dataStore.AddAsync(document, cancellationToken);
        await _dataStore.SaveChangesAsync(cancellationToken);

        return new RegisteredDocumentDto(document.Id, document.Version, IsNewVersion: true);
    }

    private static bool HasSameContent(Document current, DocumentContent content)
    {
        return current.DataSnapshot == content.DataSnapshot
            && current.TemplateVersion == content.TemplateVersion
            && current.LetterheadId == content.LetterheadId;
    }
}
