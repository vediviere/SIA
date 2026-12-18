
using MassTransit;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Application.Models.Notifications;

namespace SIA.NotificationsService.Infrastructure.MessageBus.Consumers;

public sealed class PersonAccountUnlinkedConsumer
    : IConsumer<PersonAccountUnlinkedIntegrationEvent>
{
    private readonly IPersonAccountReferenceStore _store;

    public PersonAccountUnlinkedConsumer(IPersonAccountReferenceStore store)
    {
        _store = store;
    }

    public async Task Consume(
        ConsumeContext<PersonAccountUnlinkedIntegrationEvent> context)
    {
        var integrationEvent = context.Message;

        var eventData = new PersonAccountReferenceEventData(
            integrationEvent.EventId,
            integrationEvent.CorrelationId,
            integrationEvent.TenantId,
            integrationEvent.PersonId,
            integrationEvent.UserId,
            integrationEvent.OccurredAtUtc,
            "PersonAccountUnlinkedIntegrationEvent.v1",
            "SIA.AcademicStaffService",
            false);

        await _store.SaveAsync(eventData, context.CancellationToken);
    }
}
