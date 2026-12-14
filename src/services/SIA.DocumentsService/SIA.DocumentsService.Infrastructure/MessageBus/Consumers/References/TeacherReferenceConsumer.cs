using MassTransit;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Teacher;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;

namespace SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;

/// <summary>
/// Mantiene la copia local de docentes (AcademicStaffService). Los duplicados los descarta el filtro de Inbox.
/// </summary>
public sealed class TeacherReferenceConsumer
    : IConsumer<TeacherCreatedIntegrationEvent>,
      IConsumer<TeacherUpdatedIntegrationEvent>
{
    private readonly TenantScope _tenantScope;
    private readonly SyncTeacherReferenceUseCase _useCase;

    public TeacherReferenceConsumer(TenantScope tenantScope, SyncTeacherReferenceUseCase useCase)
    {
        _tenantScope = tenantScope;
        _useCase = useCase;
    }

    public Task Consume(ConsumeContext<TeacherCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncTeacherReferenceCommand(message.TenantId, message.TeacherId, message.PersonId, message.ContractType, message.Status, message.OccurredAtUtc),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<TeacherUpdatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncTeacherReferenceCommand(message.TenantId, message.TeacherId, message.PersonId, message.ContractType, message.Status, message.OccurredAtUtc),
            context.CancellationToken);
    }

    private async Task SyncAsync(SyncTeacherReferenceCommand command, CancellationToken cancellationToken)
    {
        using (_tenantScope.Begin(command.TenantId))
        {
            await _useCase.ExecuteAsync(command, cancellationToken);
        }
    }
}
