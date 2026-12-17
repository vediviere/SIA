using MassTransit;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.DivisionHeads;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;

namespace SIA.NotificationsService.Infrastructure.MessageBus.Consumers;

public sealed class DivisionHeadCreatedConsumer : IConsumer<DivisionHeadCreatedIntegrationEvent>
{
    private readonly IDivisionHeadReferenceStore _referenceStore;

    public DivisionHeadCreatedConsumer(IDivisionHeadReferenceStore referenceStore)
    {
        _referenceStore = referenceStore;
    }

    public Task Consume(ConsumeContext<DivisionHeadCreatedIntegrationEvent> context)
    {
        var message = context.Message;
        var eventData = new DivisionHeadReferenceEventData(
            message.EventId,
            AcademicStaffIntegrationEventTypes.DivisionHeadCreatedV1,
            "SIA.AcademicStaffService",
            message.TenantId,
            message.CorrelationId,
            message.DivisionHeadId,
            message.PersonId,
            message.OccurredAtUtc);

        return _referenceStore.SaveAsync(eventData, context.CancellationToken);
    }
}
