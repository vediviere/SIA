using SIA.SchedulingService.Application.Common.Exceptions;
using SIA.SchedulingService.Application.Common.Exceptions.AcademicOffering;
using SIA.SchedulingService.Application.Common.Services.AcademicLoadProposals;
using SIA.SchedulingService.Application.Common.Services.AcademicLoads;
using SIA.SchedulingService.Application.UseCases.AcademicOfferings;
using SIA.SchedulingService.Contracts.Requests.AcademicOffering;
using SIA.SchedulingService.Domain.Entities.Academics;
using SIA.SchedulingService.Domain.Entities;
using SIA.SchedulingService.Tests.Common.Fakes;

namespace SIA.SchedulingService.Tests.Application.UseCases.AcademicOfferings;

public sealed class CreateAcademicOfferingUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidData_ShouldCreateAcademicOffering()
    {
        var tenantId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(tenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 8, 4, DateTime.UtcNow);

        var dataStore = new FakeAcademicOfferingDataStore();
        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);

        var subjectDataStore = new FakeSubjectDataStore
        {
            TenantId = tenantId,
            SubjectId = subjectId,
            Credits = 4
        };

        var offeringQueries = new FakeAcademicOfferingQueries
        {
            TotalClassHoursByAcademicLoad = 8
        };

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new CreateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        var request = new CreateAcademicOfferingRequest
        {
            GroupId = groupId,
            SubjectId = subjectId,
            AcademicLoadId = academicLoad.Id,
            OfferingStatus = "  ACEPTADA  "
        };

        var response = await useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None);

        Assert.Equal(tenantId, response.TenantId);
        Assert.Equal(groupId, response.GroupId);
        Assert.Equal(subjectId, response.SubjectId);
        Assert.Equal(academicLoad.Id, response.AcademicLoadId);
        Assert.Equal("ACEPTADA", response.OfferingStatus);
        Assert.True(response.Status);
        Assert.Equal(correlationId, response.CorrelationId);
        Assert.Equal(4, response.ClassHours);

        Assert.NotNull(dataStore.AddedAcademicOffering);
        Assert.Equal(tenantId, dataStore.AddedAcademicOffering.TenantId);
        Assert.Equal("ACEPTADA", dataStore.AddedAcademicOffering.OfferingStatus);
        Assert.Equal(4, dataStore.AddedAcademicOffering.ClassHours);

        Assert.NotNull(dataStore.AddedCreatedEvent);
        Assert.Equal(correlationId, dataStore.AddedCreatedEvent.CorrelationId);
        Assert.Equal(tenantId, dataStore.AddedCreatedEvent.TenantId);
        Assert.Equal(1, dataStore.AddedCreatedEvent.Version);
        Assert.Equal(4, dataStore.AddedCreatedEvent.ClassHours);

        Assert.Equal(12, academicLoad.ClassHours);
        Assert.Equal(4, academicLoad.SupportHours);
        Assert.Same(academicLoad, dataStore.SavedAcademicLoad);
    }

    [Fact]
    public async Task ExecuteAsync_WhenTenantIdDoesNotMatchAcademicLoad_ShouldThrowAcademicLoadNotFoundException()
    {
        var academicLoadTenantId = Guid.NewGuid();
        var differentTenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var proposal = new Proposal(academicLoadTenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(academicLoadTenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 6, 3, DateTime.UtcNow);

        var dataStore = new FakeAcademicOfferingDataStore();
        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);
        var subjectDataStore = new FakeSubjectDataStore();
        var offeringQueries = new FakeAcademicOfferingQueries();

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new CreateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        var request = new CreateAcademicOfferingRequest
        {
            GroupId = Guid.NewGuid(),
            SubjectId = Guid.NewGuid(),
            AcademicLoadId = academicLoad.Id,
            OfferingStatus = "ACEPTADA"
        };

        await Assert.ThrowsAsync<AcademicLoadNotFoundException>(() =>
          useCase.ExecuteAsync(differentTenantId, request, correlationId, CancellationToken.None));

        Assert.Null(dataStore.AddedAcademicOffering);
        Assert.Null(dataStore.AddedCreatedEvent);
        Assert.Null(dataStore.SavedAcademicLoad);
        Assert.Equal(6, academicLoad.ClassHours);
    }

    [Fact]
    public async Task ExecuteAsync_WhenOfferingAlreadyExists_ShouldThrowAcademicOfferingAlreadyExistsException()
    {
        var tenantId = Guid.NewGuid();

        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(tenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 5, 0, DateTime.UtcNow);

        var dataStore = new FakeAcademicOfferingDataStore
        {
            ExistsResult = true
        };

        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);
        var subjectDataStore = new FakeSubjectDataStore();
        var offeringQueries = new FakeAcademicOfferingQueries();

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new CreateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        var request = new CreateAcademicOfferingRequest
        {
            GroupId = Guid.NewGuid(),
            SubjectId = Guid.NewGuid(),
            AcademicLoadId = academicLoad.Id,
            OfferingStatus = "ACEPTADA"
        };

        await Assert.ThrowsAsync<AcademicOfferingAlreadyExistsException>(() =>
          useCase.ExecuteAsync(tenantId, request, Guid.NewGuid(), CancellationToken.None));

        Assert.Null(dataStore.AddedAcademicOffering);
        Assert.Null(dataStore.AddedCreatedEvent);
        Assert.Null(dataStore.SavedAcademicLoad);
        Assert.Equal(5, academicLoad.ClassHours);
    }

    [Theory]
    [InlineData(null, true, true)]
    [InlineData(4, false, true)]
    [InlineData(4, true, false)]
    public async Task ExecuteAsync_WhenSubjectIsNotAvailable_ShouldThrowSubjectNotAvailableException(int? credits, bool status, bool sameTenant)
    {
        var tenantId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();

        var proposal = new Proposal(tenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var academicLoad = new AcademicLoad(tenantId, proposal.Id, Guid.NewGuid(), Guid.NewGuid(), proposal.AcademicPeriodId, "OF-2026-001", DateTime.UtcNow, 8, 4, DateTime.UtcNow);

        var dataStore = new FakeAcademicOfferingDataStore();
        var academicLoadDataStore = new FakeAcademicLoadDataStore(academicLoad);

        var subjectDataStore = new FakeSubjectDataStore
        {
            TenantId = sameTenant ? tenantId : Guid.NewGuid(),
            SubjectId = subjectId,
            Credits = credits,
            Status = status
        };

        var offeringQueries = new FakeAcademicOfferingQueries
        {
            TotalClassHoursByAcademicLoad = 8
        };

        var classHoursCalculator = new AcademicLoadClassHoursCalculator(offeringQueries);
        var proposalValidator = new ProposalValidator(new FakeProposalDataStore(proposal));

        var useCase = new CreateAcademicOfferingUseCase(dataStore, academicLoadDataStore, subjectDataStore, classHoursCalculator, proposalValidator);

        var request = new CreateAcademicOfferingRequest
        {
            GroupId = Guid.NewGuid(),
            SubjectId = subjectId,
            AcademicLoadId = academicLoad.Id,
            OfferingStatus = "ACEPTADA"
        };

        await Assert.ThrowsAsync<SubjectNotAvailableException>(() =>
          useCase.ExecuteAsync(tenantId, request, Guid.NewGuid(), CancellationToken.None));

        Assert.Null(dataStore.AddedAcademicOffering);
        Assert.Null(dataStore.AddedCreatedEvent);
        Assert.Null(dataStore.SavedAcademicLoad);
        Assert.Equal(8, academicLoad.ClassHours);
        Assert.Equal(4, academicLoad.SupportHours);
    }
}
