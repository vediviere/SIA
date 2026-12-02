using MassTransit;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.DivisionHeads;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;

namespace SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;

/// <summary>
/// Mantiene la copia local de Jefes de División (AcademicStaffService). Los duplicados los descarta el filtro de Inbox.
/// </summary>
public sealed class DivisionHeadReferenceConsumer
    : IConsumer<DivisionHeadCreatedIntegrationEvent>,
      IConsumer<DivisionHeadUpdatedIntegrationEvent>
{
    private readonly TenantScope _tenantScope;
    private readonly SyncDivisionHeadReferenceUseCase _useCase;

    public DivisionHeadReferenceConsumer(TenantScope tenantScope, SyncDivisionHeadReferenceUseCase useCase)
    {
        _tenantScope = tenantScope;
        _useCase = useCase;
    }

    public Task Consume(ConsumeContext<DivisionHeadCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncDivisionHeadReferenceCommand(
                message.TenantId,
                message.DivisionHeadId,
                message.ProgramId,
                message.PersonId,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<DivisionHeadUpdatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncDivisionHeadReferenceCommand(
                message.TenantId,
                message.DivisionHeadId,
                message.ProgramId,
                message.PersonId,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    private async Task SyncAsync(SyncDivisionHeadReferenceCommand command, CancellationToken cancellationToken)
    {
        using (_tenantScope.Begin(command.TenantId))
        {
            await _useCase.ExecuteAsync(command, cancellationToken);
        }
    }
}
