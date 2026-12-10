namespace SIA.TeacherBff.Clients.Documents;

/// <summary>
/// Cliente de DocumentsService. El usuario y el tenant viajan en el Bearer que propaga
/// <c>RequestContextHandler</c>; DocumentsService resuelve con ellos qué oficios puede ver la cuenta.
/// </summary>
public interface IDocumentsClient
{
    Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(Guid? academicPeriodId, bool includeSuperseded, CancellationToken cancellationToken);

    /// <summary>
    /// Devuelve <c>null</c> si el oficio no existe o si la cuenta no puede consultarlo.
    /// </summary>
    Task<DocumentFileDto?> DownloadAsync(Guid documentId, CancellationToken cancellationToken);
}
