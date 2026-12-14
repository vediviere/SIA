using MassTransit;
using SIA.AcademicService.Contracts.IntegrationEvents;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.SchedulingService.Application.UseCases.Subjects;

namespace SIA.SchedulingService.Infrastructure.MessageBus.Consumers.Subjects;

public sealed class SubjectDeletedConsumer : IConsumer<SubjectDeletedIntegrationEvent>
{
    private const string SourceService = "SIA.AcademicService";
    private readonly ApplySubjectDeletedUseCase _useCase;

    public SubjectDeletedConsumer(ApplySubjectDeletedUseCase useCase)
    {
        _useCase = useCase;
    }

    public async Task Consume(ConsumeContext<SubjectDeletedIntegrationEvent> context)
    {
        var integrationEvent = context.Message;

        await _useCase.ExecuteAsync(
          integrationEvent.TenantId,
          integrationEvent.SubjectId,
          integrationEvent.OccurredAtUtc,
          integrationEvent.EventId,
          AcademicIntegrationEventTypes.SubjectDeletedV1,
          SourceService,
          integrationEvent.CorrelationId,
          context.CancellationToken);
    }
}
