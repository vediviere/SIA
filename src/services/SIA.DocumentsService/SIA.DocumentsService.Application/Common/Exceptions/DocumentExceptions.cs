using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.DocumentsService.Application.Common.Exceptions;

public sealed class DocumentNotFoundException : NotFoundException
{
    public DocumentNotFoundException(Guid documentId)
        : base($"No se encontró el documento con Id {documentId}.")
    {
    }
}

/// <summary>
/// No hay membrete vigente en la fecha de emisión: el oficio no se genera incompleto (ADR-04, sección 6.2).
/// </summary>
public sealed class LetterheadNotAvailableException : ConflictException
{
    public LetterheadNotAvailableException(DateOnly issuedOn)
        : base($"No hay un membrete vigente al {issuedOn:dd/MM/yyyy}. Registra el membrete antes de emitir el oficio.")
    {
    }
}

/// <summary>
/// El membrete con el que se emitió una versión ya no existe; no se regenera con otro distinto.
/// </summary>
public sealed class DocumentLetterheadMissingException : ConflictException
{
    public DocumentLetterheadMissingException(Guid documentId, Guid letterheadId)
        : base($"El membrete {letterheadId} del documento {documentId} no está disponible; el documento no se puede regenerar.")
    {
    }
}
