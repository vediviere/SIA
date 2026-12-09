using SIA.ReportingService.Application.Interfaces.DataStores;
using SIA.ReportingService.Domain.Entities;

namespace SIA.ReportingService.Application.UseCases.AcademicLoads;

public sealed class ProjectApprovedAcademicLoadUseCase
{
    private readonly IApprovedAcademicLoadStore _store;

    public ProjectApprovedAcademicLoadUseCase(IApprovedAcademicLoadStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public async Task<ProjectApprovedAcademicLoadResult> ExecuteAsync(
      ProjectApprovedAcademicLoadCommand command,
      CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var existing = await _store.GetByLoadReferenceAsync(
          command.TenantId,
          command.AcademicLoadId,
          cancellationToken);

        if (existing is null)
        {
            var projection = new ApprovedAcademicLoad(
              command.TenantId,
              command.AcademicLoadId,
              command.ProposalId,
              command.EducationalProgramId,
              command.AcademicPeriodId,
              command.TeacherId,
              command.DivisionHeadId,
              command.ClassHours,
              command.SupportHours,
              command.IsOfficialized,
              command.Version,
              command.ApprovedAtUtc);

            await _store.AddAsync(projection, cancellationToken);
            await _store.SaveChangesAsync(cancellationToken);

            return new ProjectApprovedAcademicLoadResult(
              projection.Id,
              projection.TenantId,
              projection.AcademicLoadId,
              command.CorrelationId,
              WasCreated: true,
              WasUpdated: false);
        }

        var wasUpdated = existing.ApplyProjection(
          command.ProposalId,
          command.EducationalProgramId,
          command.AcademicPeriodId,
          command.TeacherId,
          command.DivisionHeadId,
          command.ClassHours,
          command.SupportHours,
          command.IsOfficialized,
          command.Version,
          command.ApprovedAtUtc);

        if (wasUpdated)
        {
            await _store.SaveChangesAsync(cancellationToken);
        }

        return new ProjectApprovedAcademicLoadResult(
          existing.Id,
          existing.TenantId,
          existing.AcademicLoadId,
          command.CorrelationId,
          WasCreated: false,
          WasUpdated: wasUpdated);
    }
}

public sealed record ProjectApprovedAcademicLoadCommand(
  Guid TenantId,
  Guid CorrelationId,
  Guid AcademicLoadId,
  Guid ProposalId,
  Guid EducationalProgramId,
  Guid AcademicPeriodId,
  Guid TeacherId,
  Guid? DivisionHeadId,
  int ClassHours,
  int SupportHours,
  bool IsOfficialized,
  int Version,
  DateTime ApprovedAtUtc);

public sealed record ProjectApprovedAcademicLoadResult(
  Guid ProjectionId,
  Guid TenantId,
  Guid AcademicLoadId,
  Guid CorrelationId,
  bool WasCreated,
  bool WasUpdated);