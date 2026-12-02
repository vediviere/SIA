using MassTransit;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;

namespace SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;

/// <summary>
/// Mantiene la copia local de asignaturas (AcademicService). Los duplicados los descarta el filtro de Inbox.
/// </summary>
public sealed class SubjectReferenceConsumer
    : IConsumer<SubjectCreatedIntegrationEvent>,
      IConsumer<SubjectUpdatedIntegrationEvent>
{
    private readonly TenantScope _tenantScope;
    private readonly SyncSubjectReferenceUseCase _useCase;

    public SubjectReferenceConsumer(TenantScope tenantScope, SyncSubjectReferenceUseCase useCase)
    {
        _tenantScope = tenantScope;
        _useCase = useCase;
    }

    public Task Consume(ConsumeContext<SubjectCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncSubjectReferenceCommand(
                message.TenantId,
                message.SubjectId,
                message.Code,
                message.Name,
                message.TheoryHours,
                message.PracticeHours,
                message.Credits,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<SubjectUpdatedIntegrationEvent> context)
    {
        var message = context.Message;

        return SyncAsync(
            new SyncSubjectReferenceCommand(
                message.TenantId,
                message.SubjectId,
                message.Code,
                message.Name,
                message.TheoryHours,
                message.PracticeHours,
                message.Credits,
                message.Status,
                message.OccurredAtUtc),
            context.CancellationToken);
    }

    private async Task SyncAsync(SyncSubjectReferenceCommand command, CancellationToken cancellationToken)
    {
        using (_tenantScope.Begin(command.TenantId))
        {
            await _useCase.ExecuteAsync(command, cancellationToken);
        }
    }
}
