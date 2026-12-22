using MassTransit;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;
using SIA.SchedulingService.Contracts.IntegrationEvents;
using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;

namespace SIA.NotificationsService.Infrastructure.MessageBus.Consumers;

public sealed class AcademicLoadApprovedConsumer : IConsumer<AcademicLoadApprovedIntegrationEvent>
{
    private const string ApprovalMessage =
        "La carga académica fue aprobada. Las cargas están disponibles para iniciar la generación de horarios.";

    private readonly INotificationStore _notificationStore;

    public AcademicLoadApprovedConsumer(INotificationStore notificationStore)
    {
        _notificationStore = notificationStore;
    }

    public Task Consume(ConsumeContext<AcademicLoadApprovedIntegrationEvent> context)
    {
        var integrationEvent = context.Message;
        var eventData = new NotificationEventData(
            integrationEvent.EventId,
            SchedulingIntegrationEventTypes.AcademicLoadApprovedV1,
            "SIA.SchedulingService",
            integrationEvent.TenantId,
            integrationEvent.CorrelationId,
            integrationEvent.OccurredAtUtc,
            integrationEvent.ProposalId,
            integrationEvent.EducationalProgramId,
            integrationEvent.AcademicPeriodId,
            integrationEvent.DivisionHeadId,
            integrationEvent.Version,
            ApprovalMessage);

        return _notificationStore.SaveAsync(eventData, context.CancellationToken);
    }
}
