namespace SIA.DocumentsService.Domain.Entities;

/// <summary>
/// Lo necesario para regenerar una versión del documento igual a como se emitió (ADR-04, sección 2): la foto de
/// datos, la versión de plantilla y el membrete que se usó. El PDF no se guarda.
/// </summary>
public sealed record DocumentContent
{
    public DocumentContent(string dataSnapshot, int templateVersion, Guid letterheadId)
    {
        if (string.IsNullOrWhiteSpace(dataSnapshot))
        {
            throw new ArgumentException("La foto de datos del documento es obligatoria.", nameof(dataSnapshot));
        }

        if (templateVersion < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(templateVersion), "La versión de plantilla debe ser mayor o igual a 1.");
        }

        if (letterheadId == Guid.Empty)
        {
            throw new ArgumentException("El membrete del documento es obligatorio.", nameof(letterheadId));
        }

        DataSnapshot = dataSnapshot;
        TemplateVersion = templateVersion;
        LetterheadId = letterheadId;
    }

    /// <summary>
    /// Foto de datos serializada (JSON con versión de esquema).
    /// </summary>
    public string DataSnapshot { get; }

    public int TemplateVersion { get; }

    /// <summary>
    /// Membrete vigente en la fecha de emisión. Se fija aquí para que registrar después otro membrete con una
    /// vigencia anterior no cambie un documento ya emitido.
    /// </summary>
    public Guid LetterheadId { get; }
}
