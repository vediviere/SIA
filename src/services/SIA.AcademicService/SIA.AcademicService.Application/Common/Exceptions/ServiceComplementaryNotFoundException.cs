using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.AcademicService.Application.Common.Exceptions;

public sealed class ServiceComplementaryNotFoundException : NotFoundException
{
    public ServiceComplementaryNotFoundException(Guid id)
        : base($"No se encontró la actividad complementaria con el identificador {id}.")
    {
    }
}
