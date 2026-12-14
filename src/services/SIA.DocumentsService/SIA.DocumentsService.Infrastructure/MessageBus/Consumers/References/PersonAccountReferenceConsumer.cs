using MassTransit;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;

namespace SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;

/// <summary>
/// Mantiene el vínculo persona → cuenta (AcademicStaffService, PLAN-11) para resolver quién es el usuario del
/// token. Los duplicados los descarta el filtro de Inbox.
/// </summary>
public sealed class PersonAccountReferenceConsumer
    : IConsumer<PersonAccountLinkedIntegrationEvent>,
      IConsumer<PersonAccountUnlinkedIntegrationEvent>
{
    private readonly TenantScope _tenantScope;
    private readonly SyncPersonAccountReferenceUseCase _useCase;

    public PersonAccountReferenceConsumer(TenantScope tenantScope, SyncPersonAccountReferenceUseCase useCase)
    {
        _tenantScope = tenantScope;
        _useCase = useCase;
    }

    public Task Consume(ConsumeContext<PersonAccountLinkedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncPersonAccountReferenceCommand(message.TenantId, message.PersonId, message.UserId, IsLinked: true, message.OccurredAtUtc),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<PersonAccountUnlinkedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncPersonAccountReferenceCommand(message.TenantId, message.PersonId, message.UserId, IsLinked: false, message.OccurredAtUtc),
            context.CancellationToken);
    }

    private async Task SyncAsync(SyncPersonAccountReferenceCommand command, CancellationToken cancellationToken)
    {
        using (_tenantScope.Begin(command.TenantId))
        {
            await _useCase.ExecuteAsync(command, cancellationToken);
        }
    }
}
