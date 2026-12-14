using SIA.SchedulingService.Application.Common.Exceptions.AcademicOffering;
using SIA.SchedulingService.Application.UseCases.AcademicOfferings;
using SIA.SchedulingService.Domain.Entities.Academics;
using SIA.SchedulingService.Domain.Entities;
using SIA.SchedulingService.Tests.Common.Fakes;
using SIA.SchedulingService.Application.Common.Services.AcademicLoads;
using SIA.SchedulingService.Application.Common.Services.AcademicLoadProposals;

namespace SIA.SchedulingService.Tests.Application.UseCases.AcademicOfferings;

public sealed class ActivateAcademicOfferingUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidOffering_ShouldActivateAndPublishEvent()
    {
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(tenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 6, 0, DateTime.UtcNow);

        var offering = new AcademicOffering(tenantId, Guid.NewGuid(), Guid.NewGuid(), academicLoad.Id, "OFERTADA");

        offering.AssignClassHours(4);
        offering.Deactivate();

        var dataStore = new FakeAcademicOfferingDataStore(offering);
        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);

        var subjectDataStore = new FakeSubjectDataStore
        {
            TenantId = tenantId,
            SubjectId = offering.SubjectId,
            Credits = 4
        };

        var offeringQueries = new FakeAcademicOfferingQueries
        {
            TotalClassHoursByAcademicLoad = 6
        };

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new ActivateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        await useCase.ExecuteAsync(tenantId, offering.Id, correlationId, CancellationToken.None);

        Assert.True(offering.Status);
        Assert.NotNull(offering.UpdatedAtUtc);
        Assert.Equal(4, offering.ClassHours);

        Assert.NotNull(dataStore.AddedActivatedEvent);
        Assert.Equal(correlationId, dataStore.AddedActivatedEvent.CorrelationId);
        Assert.Equal(tenantId, dataStore.AddedActivatedEvent.TenantId);
        Assert.Equal(offering.Id, dataStore.AddedActivatedEvent.OfferingId);
        Assert.True(dataStore.AddedActivatedEvent.Status);

        Assert.Equal(10, academicLoad.ClassHours);
        Assert.Equal(0, academicLoad.SupportHours);
        Assert.Same(academicLoad, dataStore.SavedAcademicLoad);
    }

    [Fact]
    public async Task ExecuteAsync_WhenTenantIdDoesNotMatchOffering_ShouldThrowAcademicOfferingNotFoundException()
    {
        var offeringTenantId = Guid.NewGuid();
        var differentTenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var proposal = new Proposal(offeringTenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(offeringTenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 6, 0, DateTime.UtcNow);

        var offering = new AcademicOffering(offeringTenantId, Guid.NewGuid(), Guid.NewGuid(), academicLoad.Id, "OFERTADA");

        offering.AssignClassHours(4);
        offering.Deactivate();

        var dataStore = new FakeAcademicOfferingDataStore(offering);
        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);
        var subjectDataStore = new FakeSubjectDataStore();

        var offeringQueries = new FakeAcademicOfferingQueries
        {
            TotalClassHoursByAcademicLoad = 6
        };

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new ActivateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        await Assert.ThrowsAsync<AcademicOfferingNotFoundException>(() =>
          useCase.ExecuteAsync(differentTenantId, offering.Id, correlationId, CancellationToken.None));

        Assert.False(offering.Status);
        Assert.Equal(6, academicLoad.ClassHours);
        Assert.Null(dataStore.AddedActivatedEvent);
        Assert.Null(dataStore.SavedAcademicLoad);
    }

    [Fact]
    public async Task ExecuteAsync_WhenOfferingDoesNotExist_ShouldThrowAcademicOfferingNotFoundException()
    {
        var dataStore = new FakeAcademicOfferingDataStore(null);
        var academicLoadDataStore = new FakeAcademicLoadDataStore();
        var subjectDataStore = new FakeSubjectDataStore();

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(new FakeAcademicOfferingQueries());

        var proposal = new Proposal(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new ActivateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        await Assert.ThrowsAsync<AcademicOfferingNotFoundException>(() =>
          useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));

        Assert.Null(dataStore.AddedActivatedEvent);
        Assert.Null(dataStore.SavedAcademicLoad);
    }

    [Theory]
    [InlineData(null, true, true)]
    [InlineData(4, false, true)]
    [InlineData(4, true, false)]
    public async Task ExecuteAsync_WhenSubjectIsNotAvailable_ShouldThrowSubjectNotAvailableException(int? credits, bool status, bool sameTenant)
    {
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(tenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 6, 0, DateTime.UtcNow);

        var offering = new AcademicOffering(tenantId, Guid.NewGuid(), Guid.NewGuid(), academicLoad.Id, "OFERTADA");

        offering.AssignClassHours(4);
        offering.Deactivate();

        var dataStore = new FakeAcademicOfferingDataStore(offering);
        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);

        var subjectDataStore = new FakeSubjectDataStore
        {
            TenantId = sameTenant ? tenantId : Guid.NewGuid(),
            SubjectId = offering.SubjectId,
            Credits = credits,
            Status = status
        };

        var offeringQueries = new FakeAcademicOfferingQueries
        {
            TotalClassHoursByAcademicLoad = 6
        };

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new ActivateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        await Assert.ThrowsAsync<SubjectNotAvailableException>(() =>
          useCase.ExecuteAsync(tenantId, offering.Id, correlationId, CancellationToken.None));

        Assert.False(offering.Status);
        Assert.Equal(4, offering.ClassHours);
        Assert.Equal(6, academicLoad.ClassHours);
        Assert.Null(dataStore.AddedActivatedEvent);
        Assert.Null(dataStore.SavedAcademicLoad);
    }

    [Fact]
    public async Task ExecuteAsync_WhenOfferingHasZeroClassHours_ShouldAssignCreditsAndRecalculateAcademicLoad()
    {
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(tenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 6, 2, DateTime.UtcNow);

        var offering = new AcademicOffering(tenantId, Guid.NewGuid(), Guid.NewGuid(), academicLoad.Id, "OFERTADA");

        offering.Deactivate();

        var dataStore = new FakeAcademicOfferingDataStore(offering);
        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);

        var subjectDataStore = new FakeSubjectDataStore
        {
            TenantId = tenantId,
            SubjectId = offering.SubjectId,
            Credits = 4
        };

        var offeringQueries = new FakeAcademicOfferingQueries
        {
            TotalClassHoursByAcademicLoad = 6
        };

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new ActivateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        Assert.Equal(0, offering.ClassHours);

        await useCase.ExecuteAsync(tenantId, offering.Id, correlationId, CancellationToken.None);

        Assert.True(offering.Status);
        Assert.Equal(4, offering.ClassHours);
        Assert.Equal(10, academicLoad.ClassHours);
        Assert.Equal(2, academicLoad.SupportHours);

        Assert.NotNull(dataStore.AddedActivatedEvent);
        Assert.True(dataStore.AddedActivatedEvent.Status);
        Assert.Equal(correlationId, dataStore.AddedActivatedEvent.CorrelationId);
        Assert.Same(academicLoad, dataStore.SavedAcademicLoad);
    }
}
