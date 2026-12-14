using SIA.SchedulingService.Application.Common.Exceptions;
using SIA.SchedulingService.Application.Common.Exceptions.AcademicOffering;
using SIA.SchedulingService.Application.Common.Services.AcademicLoads;
using SIA.SchedulingService.Application.Common.Services.AcademicLoadProposals;
using SIA.SchedulingService.Application.Interfaces.DataStores;
using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicOffering;
using SIA.SchedulingService.Contracts.Requests.AcademicOffering;
using SIA.SchedulingService.Contracts.Responses.AcademicOffering;
using SIA.SchedulingService.Domain.Entities.Academics;

namespace SIA.SchedulingService.Application.UseCases.AcademicOfferings;

public sealed class CreateAcademicOfferingUseCase
{
  private readonly IAcademicOfferingDataStore _dataStore;
  private readonly IAcademicLoadDataStore _academicLoadDataStore;
  private readonly ISubjectDataStore _subjectDataStore;
  private readonly AcademicLoadClassHoursCalculator _classHoursCalculator;
  private readonly ProposalValidator _proposalValidator;

  public CreateAcademicOfferingUseCase(IAcademicOfferingDataStore dataStore, IAcademicLoadDataStore academicLoadDataStore, ISubjectDataStore subjectDataStore, AcademicLoadClassHoursCalculator classHoursCalculator, ProposalValidator proposalValidator)
  {
    _dataStore = dataStore;
    _academicLoadDataStore = academicLoadDataStore;
    _subjectDataStore = subjectDataStore;
    _classHoursCalculator = classHoursCalculator;
    _proposalValidator = proposalValidator;
  }

  public async Task<CreateAcademicOfferingResponse> ExecuteAsync(Guid tenantId, CreateAcademicOfferingRequest request, Guid correlationId, CancellationToken cancellationToken)
  {
    var academicLoad = await _academicLoadDataStore.GetByIdAsync(tenantId, request.AcademicLoadId, cancellationToken);

    if (academicLoad is null)
    {
      throw new AcademicLoadNotFoundException(request.AcademicLoadId);
    }

    await _proposalValidator.EnsureEditableAsync(academicLoad, cancellationToken);

    var offeringExists = await _dataStore.ExistsByGroupAndSubjectAsync(tenantId, request.GroupId, request.SubjectId, cancellationToken);

    if (offeringExists)
    {
      throw new AcademicOfferingAlreadyExistsException(request.GroupId, request.SubjectId);
    }

    var credits = await _subjectDataStore.GetCreditsAsync(tenantId, request.SubjectId, cancellationToken);

    if (credits is null)
    {
      throw new SubjectNotAvailableException(request.SubjectId);
    }

    var academicOffering = new AcademicOffering(tenantId, request.GroupId, request.SubjectId, request.AcademicLoadId, request.OfferingStatus);
    academicOffering.AssignClassHours(credits.Value);
    await _classHoursCalculator.RecalculateAsync(academicLoad, academicOffering, cancellationToken);

    var integrationEvent = new AcademicOfferingCreatedIntegrationEvent
    {
      EventId = Guid.NewGuid(),
      CorrelationId = correlationId,
      OccurredAtUtc = academicOffering.CreatedAtUtc,
      TenantId = academicOffering.TenantId,
      OfferingId = academicOffering.Id,
      GroupId = academicOffering.GroupId,
      SubjectId = academicOffering.SubjectId,
      AcademicLoadId = academicOffering.AcademicLoadId,
      OfferingStatus = academicOffering.OfferingStatus,
      ClassHours = academicOffering.ClassHours,
      Status = academicOffering.Status,
      Version = 1
    };

    await _dataStore.AddAcademicOfferingWithOutboxAsync(academicOffering, academicLoad, integrationEvent, cancellationToken);

    return new CreateAcademicOfferingResponse
    {
      Id = academicOffering.Id,
      TenantId = academicOffering.TenantId,
      GroupId = academicOffering.GroupId,
      SubjectId = academicOffering.SubjectId,
      AcademicLoadId = academicOffering.AcademicLoadId,
      OfferingStatus = academicOffering.OfferingStatus,
      ClassHours = academicOffering.ClassHours,
      Status = academicOffering.Status,
      CreatedAtUtc = academicOffering.CreatedAtUtc,
      CorrelationId = correlationId
    };
  }
}
