using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.DocumentsService.Application.Common.Exceptions;

public sealed class DuplicateLetterheadException : ConflictException
{
    public DuplicateLetterheadException(DateOnly validFrom)
        : base($"Ya existe un membrete vigente a partir del {validFrom:dd/MM/yyyy}. Registra uno con otra fecha de vigencia.")
    {
    }
}

public sealed class LetterheadNotFoundException : NotFoundException
{
    public LetterheadNotFoundException(Guid letterheadId)
        : base($"No se encontró el membrete con Id {letterheadId}.")
    {
    }
}

public sealed class LetterheadImageNotFoundException : NotFoundException
{
    public LetterheadImageNotFoundException(Guid letterheadId)
        : base($"El membrete con Id {letterheadId} no tiene imagen de pie de página.")
    {
    }
}

public sealed class MissingTenantException : UnauthorizedException
{
    public MissingTenantException()
        : base("La sesión no tiene una institución asociada.")
    {
    }
}
