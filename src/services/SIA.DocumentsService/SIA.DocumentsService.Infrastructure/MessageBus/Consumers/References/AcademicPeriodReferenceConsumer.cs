using MassTransit;
using SIA.AcademicService.Contracts.IntegrationEvents.AcademicPeriods;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Application.DTOs.References;
using SIA.DocumentsService.Application.UseCases.References;
using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;

/// <summary>
/// Mantiene la copia local de periodos académicos (AcademicService). Los duplicados los descarta el filtro de Inbox.
/// </summary>
public sealed class AcademicPeriodReferenceConsumer
    : IConsumer<AcademicPeriodCreatedIntegrationEvent>,
      IConsumer<AcademicPeriodUpdatedIntegrationEvent>
{
    private readonly TenantScope _tenantScope;
    private readonly SyncAcademicPeriodReferenceUseCase _useCase;

    public AcademicPeriodReferenceConsumer(TenantScope tenantScope, SyncAcademicPeriodReferenceUseCase useCase)
    {
        _tenantScope = tenantScope;
        _useCase = useCase;
    }

    public Task Consume(ConsumeContext<AcademicPeriodCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        var data = new AcademicPeriodData(
            message.Code,
            message.Name,
            message.StartDate,
            message.EndDate,
            message.PlanningSubmissionDate,
            message.FirstPartialGradeReportDate,
            message.SecondPartialGradeReportDate,
            message.ThirdPartialGradeReportDate,
            message.FinalMinutesSubmissionDate);

        return SyncAsync(
            new SyncAcademicPeriodReferenceCommand(message.TenantId, message.AcademicPeriodId, data, message.Status, message.OccurredAtUtc),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<AcademicPeriodUpdatedIntegrationEvent> context)
    {
        var message = context.Message;

        var data = new AcademicPeriodData(
            message.Code,
            message.Name,
            message.StartDate,
            message.EndDate,
            message.PlanningSubmissionDate,
            message.FirstPartialGradeReportDate,
            message.SecondPartialGradeReportDate,
            message.ThirdPartialGradeReportDate,
            message.FinalMinutesSubmissionDate);

        return SyncAsync(
            new SyncAcademicPeriodReferenceCommand(message.TenantId, message.AcademicPeriodId, data, message.Status, message.OccurredAtUtc),
            context.CancellationToken);
    }

    private async Task SyncAsync(SyncAcademicPeriodReferenceCommand command, CancellationToken cancellationToken)
    {
        using (_tenantScope.Begin(command.TenantId))
        {
            await _useCase.ExecuteAsync(command, cancellationToken);
        }
    }
}
