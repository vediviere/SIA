using SIA.SchedulingService.Application.Common.Exceptions;
using SIA.SchedulingService.Application.Common.Exceptions.AcademicOffering;
using SIA.SchedulingService.Application.Common.Services.AcademicLoads;
using SIA.SchedulingService.Application.Common.Services.AcademicLoadProposals;
using SIA.SchedulingService.Application.Interfaces.DataStores;
using SIA.SchedulingService.Contracts.IntegrationEvents;

namespace SIA.SchedulingService.Application.UseCases.AcademicOfferings;

public sealed class ActivateAcademicOfferingUseCase
{

  private readonly IAcademicOfferingDataStore _dataStore;
  private readonly IAcademicLoadDataStore _academicLoadDataStore;
  private readonly ISubjectDataStore _subjectDataStore;
  private readonly AcademicLoadClassHoursCalculator _classHoursCalculator;
  private readonly ProposalValidator _proposalValidator;

  public ActivateAcademicOfferingUseCase(IAcademicOfferingDataStore dataStore, IAcademicLoadDataStore academicLoadDataStore, ISubjectDataStore subjectDataStore,  AcademicLoadClassHoursCalculator classHoursCalculator, ProposalValidator proposalValidator)
  {
    _dataStore = dataStore;
    _academicLoadDataStore = academicLoadDataStore;
    _subjectDataStore = subjectDataStore;
    _classHoursCalculator = classHoursCalculator;
    _proposalValidator = proposalValidator;
  }

  public async Task ExecuteAsync(Guid tenantId, Guid id, Guid correlationId, CancellationToken cancellationToken)
  {
    var academicOffering = await _dataStore.GetByIdAsync(tenantId, id, cancellationToken);

    if (academicOffering is null)
    {
      throw new AcademicOfferingNotFoundException(id);
    }

    var academicLoad = await _academicLoadDataStore.GetByIdAsync(tenantId, academicOffering.AcademicLoadId, cancellationToken);

    if (academicLoad is null)
    {
      throw new AcademicLoadNotFoundException(academicOffering.AcademicLoadId);
    }

    await _proposalValidator.EnsureEditableAsync(academicLoad, cancellationToken);

    var credits = await _subjectDataStore.GetCreditsAsync(tenantId, academicOffering.SubjectId, cancellationToken);

    if (credits is null)
    {
       throw new SubjectNotAvailableException(academicOffering.SubjectId);
    }

    if (academicOffering.ClassHours == 0)
    {
       academicOffering.AssignClassHours(credits.Value);
    }
    academicOffering.Activate();
    await _classHoursCalculator.RecalculateAsync(academicLoad, academicOffering, cancellationToken);

    var integrationEvent = new AcademicOfferingActivatedIntegrationEvent
    {
      EventId = Guid.NewGuid(),
      CorrelationId = correlationId,
      OccurredAtUtc = academicOffering.UpdatedAtUtc!.Value,
      TenantId = academicOffering.TenantId,
      OfferingId = academicOffering.Id,
      Status = academicOffering.Status,
      Version = 1
    };

    await _dataStore.ActivateAcademicOfferingWithOutboxAsync(academicOffering, academicLoad, integrationEvent, cancellationToken);
  }
}
