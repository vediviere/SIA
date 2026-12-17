using Microsoft.Extensions.Logging.Abstractions;
using SIA.SchedulingService.Application.Common.Exceptions.AcademicLoadProposal;
using SIA.SchedulingService.Application.DTOs.AcademicLoad;
using SIA.SchedulingService.Application.UseCases.AcademicLoadProposals;
using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;
using SIA.SchedulingService.Domain.Entities;
using SIA.SchedulingService.Domain.Enums;
using SIA.SchedulingService.Tests.Common.Fakes;

namespace SIA.SchedulingService.Tests.Application.UseCases.AcademicLoadProposals;

public sealed class ApplyApprovedUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidEvent_ShouldApproveProposalAndPublishIntegrationEvent()
    {
        var tenantId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);
        var academicLoad = CreateAcademicLoad();

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [academicLoad]
        };

        var correlationId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            1,
            eventId,
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            correlationId,
            CancellationToken.None);

        Assert.Equal(ProposalStatus.Approved, proposal.ProposalStatus);
        Assert.Same(proposal, dataStore.AppliedDecisionProposal);
        Assert.Equal(1, dataStore.AppliedDecisionCount);

        var approvedEvent = Assert.IsType<AcademicLoadApprovedIntegrationEvent>(dataStore.PublishedApprovedEvent);

        Assert.Equal(1, dataStore.PublishedApprovedEventCount);
        Assert.Equal(tenantId, approvedEvent.TenantId);
        Assert.Equal(correlationId, approvedEvent.CorrelationId);
        Assert.Equal(proposal.Id, approvedEvent.ProposalId);
        Assert.Equal(proposal.EducationalProgramId, approvedEvent.EducationalProgramId);
        Assert.Equal(proposal.AcademicPeriodId, approvedEvent.AcademicPeriodId);
        Assert.Equal(proposal.DivisionHeadId, approvedEvent.DivisionHeadId);
        Assert.Equal(1, approvedEvent.Version);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidEvent_ShouldApproveProposal()
    {
        var tenantId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [CreateAcademicLoad()]
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            1,
            Guid.NewGuid(),
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.Equal(ProposalStatus.Approved, proposal.ProposalStatus);
        Assert.Same(proposal, dataStore.AppliedDecisionProposal);
        Assert.Equal(1, dataStore.AppliedDecisionCount);
        Assert.Equal(1, dataStore.PublishedOfficializedEventCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenProposalDoesNotExist_ShouldThrowProposalNotFoundException()
    {
        var dataStore = new FakeProposalDataStore();
        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await Assert.ThrowsAsync<ProposalNotFoundException>(() =>
            useCase.ExecuteAsync(
                Guid.NewGuid(),
                Guid.NewGuid(),
                1,
                Guid.NewGuid(),
                "ProposalApprovedIntegrationEvent.v1",
                "SIA.WorkflowService",
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Null(dataStore.AppliedDecisionProposal);
        Assert.Equal(0, dataStore.AppliedDecisionCount);
        Assert.Null(dataStore.PublishedApprovedEvent);
        Assert.Empty(dataStore.PublishedOfficializedEvents);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEventAlreadyProcessed_ShouldNotApplyDecisionTwice()
    {
        var tenantId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [CreateAcademicLoad(), CreateAcademicLoad()]
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            1,
            eventId,
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            correlationId,
            CancellationToken.None);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            1,
            eventId,
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            correlationId,
            CancellationToken.None);

        Assert.Equal(ProposalStatus.Approved, proposal.ProposalStatus);
        Assert.Equal(1, dataStore.AppliedDecisionCount);
        Assert.Equal(1, dataStore.PublishedApprovedEventCount);
        Assert.Equal(2, dataStore.PublishedOfficializedEventCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithOlderVersion_ShouldDiscardWithoutModifyingProposal()
    {
        var tenantId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [CreateAcademicLoad()]
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            0,
            Guid.NewGuid(),
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.Equal(ProposalStatus.SubmittedForReview, proposal.ProposalStatus);
        Assert.Null(dataStore.AppliedDecisionProposal);
        Assert.Equal(0, dataStore.AppliedDecisionCount);
        Assert.Null(dataStore.PublishedApprovedEvent);
        Assert.Empty(dataStore.PublishedOfficializedEvents);
    }

    [Fact]
    public async Task ExecuteAsync_WithFutureVersion_ShouldThrowProposalReviewVersionAheadException()
    {
        var tenantId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [CreateAcademicLoad()]
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await Assert.ThrowsAsync<ProposalReviewVersionAheadException>(() =>
            useCase.ExecuteAsync(
                tenantId,
                proposal.Id,
                2,
                Guid.NewGuid(),
                "ProposalApprovedIntegrationEvent.v1",
                "SIA.WorkflowService",
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Equal(ProposalStatus.SubmittedForReview, proposal.ProposalStatus);
        Assert.Null(dataStore.AppliedDecisionProposal);
        Assert.Equal(0, dataStore.AppliedDecisionCount);
        Assert.Null(dataStore.PublishedApprovedEvent);
        Assert.Empty(dataStore.PublishedOfficializedEvents);
    }

    [Fact]
    public async Task ExecuteAsync_WithOutOfOrderDelivery_ShouldKeepLatestVersionDecision()
    {
        var tenantId = Guid.NewGuid();
        var proposal = CreateResubmittedProposal(tenantId);

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [CreateAcademicLoad()]
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            2,
            Guid.NewGuid(),
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            Guid.NewGuid(),
            CancellationToken.None);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            1,
            Guid.NewGuid(),
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.Equal(ProposalStatus.Approved, proposal.ProposalStatus);
        Assert.Equal(1, dataStore.AppliedDecisionCount);
        Assert.Equal(1, dataStore.PublishedApprovedEventCount);

        var officializedEvent = Assert.Single(dataStore.PublishedOfficializedEvents);

        Assert.Equal(2, officializedEvent.AcademicLoadVersion);
        Assert.Equal(1, officializedEvent.Version);
    }

    [Fact]
    public async Task ExecuteAsync_WhenProposalHasNoActiveAcademicLoads_ShouldThrowProposalNotValidForApprovalException()
    {
        var tenantId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = []
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await Assert.ThrowsAsync<ProposalNotValidForApprovalException>(() =>
            useCase.ExecuteAsync(
                tenantId,
                proposal.Id,
                1,
                Guid.NewGuid(),
                "ProposalApprovedIntegrationEvent.v1",
                "SIA.WorkflowService",
                Guid.NewGuid(),
                CancellationToken.None));

        Assert.Equal(ProposalStatus.SubmittedForReview, proposal.ProposalStatus);
        Assert.Equal(0, dataStore.AppliedDecisionCount);
        Assert.Null(dataStore.PublishedApprovedEvent);
        Assert.Empty(dataStore.PublishedOfficializedEvents);
    }

    [Fact]
    public async Task ExecuteAsync_WithMultipleAcademicLoads_ShouldPublishOneOfficializedEventPerActiveLoad()
    {
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);

        var firstLoad = CreateAcademicLoad();
        var secondLoad = CreateAcademicLoad();
        var inactiveLoad = CreateAcademicLoad(false);

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [firstLoad, secondLoad, inactiveLoad]
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            1,
            Guid.NewGuid(),
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            correlationId,
            CancellationToken.None);

        Assert.Equal(ProposalStatus.Approved, proposal.ProposalStatus);
        Assert.Equal(1, dataStore.AppliedDecisionCount);
        Assert.Equal(1, dataStore.PublishedApprovedEventCount);
        Assert.Equal(2, dataStore.PublishedOfficializedEventCount);

        Assert.Contains(dataStore.PublishedOfficializedEvents, integrationEvent =>
            integrationEvent.AcademicLoadId == firstLoad.AcademicLoadId &&
            integrationEvent.TeacherId == firstLoad.TeacherId);

        Assert.Contains(dataStore.PublishedOfficializedEvents, integrationEvent =>
            integrationEvent.AcademicLoadId == secondLoad.AcademicLoadId &&
            integrationEvent.TeacherId == secondLoad.TeacherId);

        Assert.DoesNotContain(dataStore.PublishedOfficializedEvents, integrationEvent =>
            integrationEvent.AcademicLoadId == inactiveLoad.AcademicLoadId);

        Assert.All(dataStore.PublishedOfficializedEvents, integrationEvent =>
        {
            Assert.Equal(tenantId, integrationEvent.TenantId);
            Assert.Equal(correlationId, integrationEvent.CorrelationId);
            Assert.Equal(proposal.Id, integrationEvent.ProposalId);
            Assert.Equal(proposal.ReviewVersion, integrationEvent.AcademicLoadVersion);
            Assert.True(integrationEvent.Status);
        });

        Assert.Equal(2, dataStore.PublishedOfficializedEvents.Select(integrationEvent => integrationEvent.EventId).Distinct().Count());
    }

    [Fact]
    public async Task ExecuteAsync_WithValidAcademicLoad_ShouldPublishCompleteOfficializedEvent()
    {
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var proposal = CreateSubmittedProposal(tenantId);
        var academicLoad = CreateAcademicLoad();

        var dataStore = new FakeProposalDataStore(proposal)
        {
            ActiveAcademicLoads = [academicLoad]
        };

        var useCase = new ApplyApprovedUseCase(dataStore, NullLogger<ApplyApprovedUseCase>.Instance);

        await useCase.ExecuteAsync(
            tenantId,
            proposal.Id,
            1,
            Guid.NewGuid(),
            "ProposalApprovedIntegrationEvent.v1",
            "SIA.WorkflowService",
            correlationId,
            CancellationToken.None);

        var officializedEvent = Assert.Single(dataStore.PublishedOfficializedEvents);

        Assert.NotEqual(Guid.Empty, officializedEvent.EventId);
        Assert.Equal(tenantId, officializedEvent.TenantId);
        Assert.Equal(correlationId, officializedEvent.CorrelationId);
        Assert.Equal(proposal.Id, officializedEvent.ProposalId);
        Assert.Equal(academicLoad.AcademicLoadId, officializedEvent.AcademicLoadId);
        Assert.Equal(academicLoad.TeacherId, officializedEvent.TeacherId);
        Assert.Equal(proposal.EducationalProgramId, officializedEvent.EducationalProgramId);
        Assert.Equal(proposal.AcademicPeriodId, officializedEvent.AcademicPeriodId);
        Assert.Equal(proposal.DivisionHeadId, officializedEvent.DivisionHeadId);
        Assert.Equal(proposal.UpdatedAtUtc, officializedEvent.OccurredAtUtc);
        Assert.Equal(proposal.ReviewVersion, officializedEvent.AcademicLoadVersion);
        Assert.Equal(1, officializedEvent.Version);
        Assert.True(officializedEvent.Status);

        Assert.Equal(8, officializedEvent.ClassHours);
        Assert.Equal(3, officializedEvent.SupportHours);

        Assert.Equal(academicLoad.ClassHours, officializedEvent.ClassHours);
        Assert.Equal(academicLoad.SupportHours, officializedEvent.SupportHours);

        Assert.Equal(officializedEvent.ClassHours, officializedEvent.AcademicOfferings.Sum(offering => offering.ClassHours));
        Assert.Equal(officializedEvent.SupportHours, officializedEvent.TeachingSupportHours.Sum(support => support.AssignedHours));

        Assert.Equal<OfficializedAcademicOfferingItem>(academicLoad.AcademicOfferings, officializedEvent.AcademicOfferings);
        Assert.Equal<OfficializedTeachingSupportItem>(academicLoad.TeachingSupportHours, officializedEvent.TeachingSupportHours);
    }

    private static Proposal CreateSubmittedProposal(Guid tenantId)
    {
        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        proposal.SubmitForReview();

        return proposal;
    }

    private static Proposal CreateResubmittedProposal(Guid tenantId)
    {
        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        proposal.SubmitForReview();
        proposal.RequireCorrection();
        proposal.SubmitForReview();

        return proposal;
    }

    private static AcademicLoadDetailsDto CreateAcademicLoad(bool status = true)
    {
        return new AcademicLoadDetailsDto
        {
            AcademicLoadId = Guid.NewGuid(),
            TeacherId = Guid.NewGuid(),
            ClassHours = 8,
            SupportHours = 3,
            Status = status,

            AcademicOfferings =
            [
                new OfficializedAcademicOfferingItem
                {
                    SubjectId = Guid.NewGuid(),
                    GroupName = "5A",
                    ClassHours = 4
                },
                new OfficializedAcademicOfferingItem
                {
                    SubjectId = Guid.NewGuid(),
                    GroupName = "5B",
                    ClassHours = 4
                }
            ],

            TeachingSupportHours =
            [
                new OfficializedTeachingSupportItem
                {
                    ActivityId = Guid.NewGuid(),
                    Activity = "Tutoría",
                    AssignedHours = 3,
                    Observation = "Atención a estudiantes"
                }
            ]
        };
    }
}
