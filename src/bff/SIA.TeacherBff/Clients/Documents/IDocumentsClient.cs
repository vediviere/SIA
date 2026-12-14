namespace SIA.TeacherBff.Clients.Documents;

/// <summary>
/// Cliente de DocumentsService. El usuario y el tenant viajan en el Bearer que propaga
/// <c>RequestContextHandler</c>; DocumentsService resuelve con ellos los oficios individuales del docente.
/// </summary>
public interface IDocumentsClient
{
    Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(Guid? academicPeriodId, bool includeSuperseded, CancellationToken cancellationToken);

    /// <summary>
    /// Devuelve <c>null</c> si el oficio no existe o si no es del docente.
    /// </summary>
    Task<DocumentFileDto?> DownloadAsync(Guid documentId, CancellationToken cancellationToken);
}
