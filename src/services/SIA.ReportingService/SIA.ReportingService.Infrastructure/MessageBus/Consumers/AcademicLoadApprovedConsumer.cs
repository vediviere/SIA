using MassTransit;
using SIA.ReportingService.Application.UseCases.AcademicLoads;
using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;

namespace SIA.ReportingService.Infrastructure.MessageBus.Consumers;

public sealed class AcademicLoadApprovedConsumer : IConsumer<AcademicLoadApprovedIntegrationEvent>
{
    private readonly ProjectApprovedAcademicLoadUseCase _useCase;

    public AcademicLoadApprovedConsumer(ProjectApprovedAcademicLoadUseCase useCase)
    {
        _useCase = useCase ?? throw new ArgumentNullException(nameof(useCase));
    }

    public async Task Consume(ConsumeContext<AcademicLoadApprovedIntegrationEvent> context)
    {
        var message = context.Message;

        if (message.TenantId == Guid.Empty)
        {
            throw new InvalidOperationException("El evento AcademicLoadApprovedIntegrationEvent requiere un TenantId válido.");
        }

        var correlationId = message.CorrelationId != Guid.Empty
          ? message.CorrelationId
          : context.CorrelationId ?? context.MessageId ?? Guid.NewGuid();

        foreach (var load in message.AcademicLoads)
        {
            var command = new ProjectApprovedAcademicLoadCommand(
              TenantId: message.TenantId,
              CorrelationId: correlationId,
              AcademicLoadId: load.AcademicLoadId,
              ProposalId: message.ProposalId,
              EducationalProgramId: message.EducationalProgramId,
              AcademicPeriodId: message.AcademicPeriodId,
              TeacherId: load.TeacherId,
              DivisionHeadId: message.DivisionHeadId,
              ClassHours: load.ClassHours,
              SupportHours: load.SupportHours,
              IsOfficialized: load.Status,
              Version: message.Version,
              ApprovedAtUtc: message.OccurredAtUtc);

            await _useCase.ExecuteAsync(command, context.CancellationToken);
        }
    }
}