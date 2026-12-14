using MassTransit;
using SIA.AcademicService.Contracts.IntegrationEvents;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.SchedulingService.Application.UseCases.Subjects;

namespace SIA.SchedulingService.Infrastructure.MessageBus.Consumers.Subjects;

public sealed class SubjectCreatedConsumer : IConsumer<SubjectCreatedIntegrationEvent>
{
    private const string SourceService = "SIA.AcademicService";
    private readonly ApplySubjectCreatedUseCase _useCase;

    public SubjectCreatedConsumer(ApplySubjectCreatedUseCase useCase)
    {
        _useCase = useCase;
    }

    public async Task Consume(ConsumeContext<SubjectCreatedIntegrationEvent> context)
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
          AcademicIntegrationEventTypes.SubjectCreatedV1,
          SourceService,
          integrationEvent.CorrelationId,
          context.CancellationToken);
    }
}
