using SIA.BuildingBlocks.Application.Exceptions;

namespace SIA.SchedulingService.Application.Common.Exceptions.AcademicLoadProposal;

public sealed class ProposalClassHoursAndSupportHoursCeroException : ConflictException
{
    public ProposalClassHoursAndSupportHoursCeroException(Guid proposalId)
        : base($"Tanto ClassHours como SupportHours NO pueden estar en 0 antes de mandarse a revisión (Propuesta: {proposalId}).")
    {
    }
}
