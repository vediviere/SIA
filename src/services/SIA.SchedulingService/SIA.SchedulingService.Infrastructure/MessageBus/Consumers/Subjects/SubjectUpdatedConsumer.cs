using MassTransit;
using SIA.AcademicService.Contracts.IntegrationEvents;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.SchedulingService.Application.UseCases.Subjects;

namespace SIA.SchedulingService.Infrastructure.MessageBus.Consumers.Subjects;

public sealed class SubjectUpdatedConsumer : IConsumer<SubjectUpdatedIntegrationEvent>
{
    private const string SourceService = "SIA.AcademicService";
    private readonly ApplySubjectUpdatedUseCase _useCase;

    public SubjectUpdatedConsumer(ApplySubjectUpdatedUseCase useCase)
    {
        _useCase = useCase;
    }

    public async Task Consume(ConsumeContext<SubjectUpdatedIntegrationEvent> context)
    {
        var integrationEvent = context.Message;

        await _useCase.ExecuteAsync(
          integrationEvent.TenantId,
          integrationEvent.SubjectId,
          integrationEvent.TheoryHours,
          integrationEvent.PracticeHours,
          integrationEvent.Credits,
          integrationEvent.Status,
          integrationEvent.OccurredAtUtc,
          integrationEvent.EventId,
          AcademicIntegrationEventTypes.SubjectUpdatedV1,
          SourceService,
          integrationEvent.CorrelationId,
          context.CancellationToken);
    }
}
