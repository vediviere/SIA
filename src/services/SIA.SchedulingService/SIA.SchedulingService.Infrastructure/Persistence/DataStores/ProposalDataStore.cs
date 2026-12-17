using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Messaging.Outbox;
using OutboxMessage = SIA.BuildingBlocks.Messaging.Outbox.OutboxMessage;
using SIA.SchedulingService.Application.Interfaces.DataStores;
using SIA.SchedulingService.Contracts.IntegrationEvents;
using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;
using SIA.SchedulingService.Domain.Entities;
using SIA.SchedulingService.Infrastructure.Persistence.Contexts;
using SIA.SchedulingService.Infrastructure.Persistence.Entities;
using SIA.SchedulingService.Application.DTOs.AcademicLoad;

namespace SIA.SchedulingService.Infrastructure.Persistence.DataStores;

public sealed class ProposalDataStore : IProposalDataStore
{
  private readonly SchedulingDbContext _dbContext;

  public ProposalDataStore(SchedulingDbContext dbContext)
  {
    _dbContext = dbContext;
  }

  public Task<Proposal?> GetByIdAsync(Guid tenantId, Guid proposalId, CancellationToken cancellationToken)
  {
    return _dbContext.AcademicLoadProposals.FirstOrDefaultAsync(proposal => proposal.TenantId == tenantId && proposal.Id == proposalId, cancellationToken);
  }

  public Task<bool> ExistsAsync(Guid tenantId, Guid educationalProgramId, Guid academicPeriodId, CancellationToken cancellationToken)
  {
    return _dbContext.AcademicLoadProposals.AnyAsync(proposal =>
      proposal.TenantId == tenantId &&
      proposal.EducationalProgramId == educationalProgramId &&
      proposal.AcademicPeriodId == academicPeriodId &&
      proposal.Status, cancellationToken);
  }

  public async Task AddWithOutboxAsync(Proposal proposal, ProposalCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken)
  {
    var payload = JsonSerializer.Serialize(integrationEvent);
    var eventType = SchedulingIntegrationEventTypes.ProposalCreatedV1;
    var outboxMessage = new OutboxMessage(eventType, payload, integrationEvent.CorrelationId);

    await _dbContext.AcademicLoadProposals.AddAsync(proposal, cancellationToken);
    await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
    await _dbContext.SaveChangesAsync(cancellationToken);
  }

  public Task<bool> HasAcademicLoadsAsync(Guid tenantId, Guid proposalId, CancellationToken cancellationToken)
  {
    return _dbContext.AcademicLoad.AnyAsync(load => load.TenantId == tenantId && load.ProposalId == proposalId && load.Status,cancellationToken);
  }

  public async Task<bool> HasInvalidActiveAcademicLoadsAsync(Guid tenantId, Guid proposalId, CancellationToken cancellationToken)
  {
     return await _dbContext.AcademicLoad.AnyAsync(load => load.TenantId == tenantId && load.ProposalId == proposalId && load.Status && load.ClassHours == 0 && load.SupportHours == 0, cancellationToken);
  }
  public async Task SubmitForReviewWithOutboxAsync(Proposal proposal,ProposalSubmittedForReviewIntegrationEvent integrationEvent,CancellationToken cancellationToken)
  {
    var payload = JsonSerializer.Serialize(integrationEvent);
    var eventType = SchedulingIntegrationEventTypes.ProposalSubmittedForReviewV1;
    var outboxMessage = new OutboxMessage(eventType, payload, integrationEvent.CorrelationId);

    _dbContext.AcademicLoadProposals.Update(proposal);
    await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
    await _dbContext.SaveChangesAsync(cancellationToken);
  }

  public async Task<IReadOnlyList<AcademicLoadDetailsDto>> GetActiveAcademicLoadsAsync(Guid tenantId, Guid proposalId, CancellationToken cancellationToken)
  {
      var academicLoads = await _dbContext.AcademicLoad.AsNoTracking().Where(load => load.TenantId == tenantId && load.ProposalId == proposalId && load.Status).ToListAsync(cancellationToken);
      if (academicLoads.Count == 0)
      {
            return [];
      }
      var academicLoadIds = academicLoads.Select(load => load.Id).ToList();

      var academicOfferings = await _dbContext.AcademicOfferings.AsNoTracking().Where(offering => offering.TenantId == tenantId && academicLoadIds.Contains(offering.AcademicLoadId) && offering.Status).Join(_dbContext.Groups.AsNoTracking(),
          offering => new { offering.TenantId, offering.GroupId },
          academicGroup => new { academicGroup.TenantId, GroupId = academicGroup.Id },
          (offering, academicGroup) => new
          {
              offering.AcademicLoadId,
              Item = new OfficializedAcademicOfferingItem
              {
                  SubjectId = offering.SubjectId,
                  GroupName = academicGroup.GroupName,
                  ClassHours = offering.ClassHours
              }
          }).ToListAsync(cancellationToken);
      var teachingSupportHours = await _dbContext.TeachingSupportHours.AsNoTracking().Where(support => support.TenantId == tenantId && academicLoadIds.Contains(support.AcademicLoadId) && support.Status).Join(_dbContext.SupportActivities.AsNoTracking(),
          support => new { support.TenantId, support.ActivityId },
          activity => new { activity.TenantId, ActivityId = activity.Id },
          (support, activity) => new
          {
              support.AcademicLoadId,
              Item = new OfficializedTeachingSupportItem
              {
                  ActivityId = support.ActivityId,
                  Activity = activity.Activity,
                  AssignedHours = support.Hours,
                  Observation = activity.Observation
              }
          }).ToListAsync(cancellationToken);
      var offeringsByLoad = academicOfferings.ToLookup(offering => offering.AcademicLoadId, offering => offering.Item);
      var supportHoursByLoad = teachingSupportHours.ToLookup(support => support.AcademicLoadId, support => support.Item);
      return academicLoads.Select(load => new AcademicLoadDetailsDto
      {
          AcademicLoadId = load.Id,
          TeacherId = load.TeacherId,
          ClassHours = load.ClassHours,
          SupportHours = load.SupportHours,
          Status = load.Status,
          AcademicOfferings = offeringsByLoad[load.Id].ToList(),
          TeachingSupportHours = supportHoursByLoad[load.Id].ToList()
      }).ToList();
  }

  public Task<bool> WasProposalDecisionProcessedAsync(Guid eventId, CancellationToken cancellationToken)
  {
    return _dbContext.InboxMessages.AsNoTracking().AnyAsync(message => message.Id == eventId, cancellationToken);
  }

  public async Task ApplyDecisionAsync(Proposal proposal, Guid eventId, string eventType, string sourceService, Guid correlationId, CancellationToken cancellationToken)
  {
    var inboxMessage = new InboxMessage(eventId, eventType, sourceService, correlationId);
    inboxMessage.MarkAsProcessed();

    _dbContext.AcademicLoadProposals.Update(proposal);
    await _dbContext.InboxMessages.AddAsync(inboxMessage, cancellationToken);
    await _dbContext.SaveChangesAsync(cancellationToken);
  }

  public async Task ProposalApprovalWithOutboxAsync(Proposal proposal, Guid eventId, string eventType, string sourceService, Guid correlationId, AcademicLoadApprovedIntegrationEvent integrationEvent, IReadOnlyList<AcademicLoadOfficializedIntegrationEvent> officializedEvents, CancellationToken cancellationToken)
  {
    var payload = JsonSerializer.Serialize(integrationEvent);
    var outboxEventType = SchedulingIntegrationEventTypes.AcademicLoadApprovedV1;
    var outboxMessage = new OutboxMessage(outboxEventType, payload, integrationEvent.CorrelationId);

    var inboxMessage = new InboxMessage(eventId, eventType, sourceService, correlationId);
    inboxMessage.MarkAsProcessed();

    _dbContext.AcademicLoadProposals.Update(proposal);
    await _dbContext.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
    foreach (var officializedEvent in officializedEvents)
    {
        var officializedPayload = JsonSerializer.Serialize(officializedEvent);
        var officializedEventType = SchedulingIntegrationEventTypes.AcademicLoadOfficializedV1;
        var officializedOutboxMessage = new OutboxMessage(officializedEventType, officializedPayload, officializedEvent.CorrelationId);
        await _dbContext.OutboxMessages.AddAsync(officializedOutboxMessage, cancellationToken);
    }
    await _dbContext.InboxMessages.AddAsync(inboxMessage, cancellationToken);
    await _dbContext.SaveChangesAsync(cancellationToken);
  }
}
