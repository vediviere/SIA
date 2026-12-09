using MassTransit;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;

namespace SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;

/// <summary>
/// Mantiene la copia local de personas (AcademicStaffService). Los duplicados los descarta el filtro de Inbox.
/// </summary>
public sealed class PersonReferenceConsumer
    : IConsumer<PersonCreatedIntegrationEvent>,
      IConsumer<PersonUpdatedIntegrationEvent>
{
    private readonly TenantScope _tenantScope;
    private readonly SyncPersonReferenceUseCase _useCase;

    public PersonReferenceConsumer(TenantScope tenantScope, SyncPersonReferenceUseCase useCase)
    {
        _tenantScope = tenantScope;
        _useCase = useCase;
    }

    public Task Consume(ConsumeContext<PersonCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncPersonReferenceCommand(
                message.TenantId,
                message.PersonId,
                message.FirstName,
                message.PaternalLastName,
                message.MaternalLastName,
                message.AcademicDegree,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<PersonUpdatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncPersonReferenceCommand(
                message.TenantId,
                message.PersonId,
                message.FirstName,
                message.PaternalLastName,
                message.MaternalLastName,
                message.AcademicDegree,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    private async Task SyncAsync(SyncPersonReferenceCommand command, CancellationToken cancellationToken)
    {
        using (_tenantScope.Begin(command.TenantId))
        {
            await _useCase.ExecuteAsync(command, cancellationToken);
        }
    }
}
