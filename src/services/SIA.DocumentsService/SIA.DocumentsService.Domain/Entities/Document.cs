using SIA.BuildingBlocks.Domain.Tenancy;
using SIA.DocumentsService.Domain.Enums;

namespace SIA.DocumentsService.Domain.Entities;

/// <summary>
/// Documento oficial generado por un proceso de SIA. Guarda los metadatos, la referencia al recurso de negocio
/// que lo originó y lo necesario para regenerar el PDF (ADR-04): foto de datos, versión de plantilla y membrete.
/// Las versiones anteriores no se sobrescriben.
/// </summary>
public sealed class Document : ITenantOwned
{
    public const int SourceTypeMaxLength = 100;

    private Document()
    {
    }

    private Document(
        Guid tenantId,
        DocumentType documentType,
        string sourceType,
        Guid sourceId,
        int version,
        DocumentContent content,
        Guid correlationId,
        DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("El tenant es obligatorio.", nameof(tenantId));
        }

        if (!Enum.IsDefined(documentType))
        {
            throw new ArgumentException("El tipo de documento no es válido.", nameof(documentType));
        }

        if (string.IsNullOrWhiteSpace(sourceType))
        {
            throw new ArgumentException("El tipo de recurso de origen es obligatorio.", nameof(sourceType));
        }

        if (sourceType.Trim().Length > SourceTypeMaxLength)
        {
            throw new ArgumentException($"El tipo de recurso de origen no puede exceder {SourceTypeMaxLength} caracteres.", nameof(sourceType));
        }

        if (sourceId == Guid.Empty)
        {
            throw new ArgumentException("El recurso de origen es obligatorio.", nameof(sourceId));
        }

        if (version < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "La versión debe ser mayor o igual a 1.");
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de correlación es obligatorio.", nameof(correlationId));
        }

        Id = Guid.NewGuid();
        TenantId = tenantId;
        DocumentType = documentType;
        SourceType = sourceType.Trim();
        SourceId = sourceId;
        Version = version;
        DataSnapshot = content.DataSnapshot;
        TemplateVersion = content.TemplateVersion;
        LetterheadId = content.LetterheadId;
        Status = DocumentStatus.Current;
        CorrelationId = correlationId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public DocumentType DocumentType { get; private set; }
    public string SourceType { get; private set; } = string.Empty;
    public Guid SourceId { get; private set; }
    public int Version { get; private set; }

    /// <summary>
    /// Foto de datos de esta versión (JSON). Es lo único que se usa para regenerar el PDF.
    /// </summary>
    public string DataSnapshot { get; private set; } = string.Empty;

    public int TemplateVersion { get; private set; }
    public Guid LetterheadId { get; private set; }
    public DocumentStatus Status { get; private set; }
    public Guid CorrelationId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? SupersededAtUtc { get; private set; }

    /// <summary>
    /// Primera versión de un documento para un recurso de origen.
    /// </summary>
    public static Document CreateFirstVersion(
        Guid tenantId,
        DocumentType documentType,
        string sourceType,
        Guid sourceId,
        DocumentContent content,
        Guid correlationId,
        DateTime createdAtUtc)
    {
        return new Document(tenantId, documentType, sourceType, sourceId, 1, content, correlationId, createdAtUtc);
    }

    /// <summary>
    /// Nueva versión del mismo documento con sus propios datos. La versión vigente pasa a histórico y no se
    /// modifica su contenido.
    /// </summary>
    public Document CreateNextVersion(DocumentContent content, Guid correlationId, DateTime createdAtUtc)
    {
        if (Status != DocumentStatus.Current)
        {
            throw new InvalidOperationException("Solo se puede generar una nueva versión a partir de la versión vigente.");
        }

        var next = new Document(TenantId, DocumentType, SourceType, SourceId, Version + 1, content, correlationId, createdAtUtc);

        Status = DocumentStatus.Superseded;
        SupersededAtUtc = createdAtUtc;

        return next;
    }
}
