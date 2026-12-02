using MassTransit;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;

namespace SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;

/// <summary>
/// Mantiene la copia local de programas educativos (AcademicService). Los duplicados los descarta el filtro de Inbox.
/// </summary>
public sealed class EducationalProgramReferenceConsumer
    : IConsumer<EducationalProgramCreatedIntegrationEvent>,
      IConsumer<EducationalProgramUpdatedIntegrationEvent>
{
    private readonly TenantScope _tenantScope;
    private readonly SyncEducationalProgramReferenceUseCase _useCase;

    public EducationalProgramReferenceConsumer(TenantScope tenantScope, SyncEducationalProgramReferenceUseCase useCase)
    {
        _tenantScope = tenantScope;
        _useCase = useCase;
    }

    public Task Consume(ConsumeContext<EducationalProgramCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncEducationalProgramReferenceCommand(
                message.TenantId,
                message.EducationalProgramId,
                message.Code,
                message.Name,
                message.Level,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<EducationalProgramUpdatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncEducationalProgramReferenceCommand(
                message.TenantId,
                message.EducationalProgramId,
                message.Code,
                message.Name,
                message.Level,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    private async Task SyncAsync(SyncEducationalProgramReferenceCommand command, CancellationToken cancellationToken)
    {
        using (_tenantScope.Begin(command.TenantId))
        {
            await _useCase.ExecuteAsync(command, cancellationToken);
        }
    }
}
