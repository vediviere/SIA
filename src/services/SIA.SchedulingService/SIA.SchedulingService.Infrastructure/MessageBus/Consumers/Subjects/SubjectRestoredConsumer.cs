using MassTransit;
using SIA.AcademicService.Contracts.IntegrationEvents;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.SchedulingService.Application.UseCases.Subjects;

namespace SIA.SchedulingService.Infrastructure.MessageBus.Consumers.Subjects;

public sealed class SubjectRestoredConsumer : IConsumer<SubjectRestoredIntegrationEvent>
{
    private const string SourceService = "SIA.AcademicService";
    private readonly ApplySubjectRestoredUseCase _useCase;

    public SubjectRestoredConsumer(ApplySubjectRestoredUseCase useCase)
    {
        _useCase = useCase;
    }

    public async Task Consume(ConsumeContext<SubjectRestoredIntegrationEvent> context)
    {
        var integrationEvent = context.Message;

        await _useCase.ExecuteAsync(
          integrationEvent.TenantId,
          integrationEvent.SubjectId,
          integrationEvent.OccurredAtUtc,
          integrationEvent.EventId,
          AcademicIntegrationEventTypes.SubjectRestoredV1,
          SourceService,
          integrationEvent.CorrelationId,
          context.CancellationToken);
    }
}
