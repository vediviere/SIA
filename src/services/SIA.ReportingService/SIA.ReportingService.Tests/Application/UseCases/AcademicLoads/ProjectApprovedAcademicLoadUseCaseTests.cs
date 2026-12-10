using SIA.ReportingService.Application.UseCases.AcademicLoads;
using SIA.ReportingService.Tests.Common.Fakes;
using System;
using System.Collections.Generic;
using System.Text;

namespace SIA.ReportingService.Tests.Application.UseCases.AcademicLoads;

public sealed class ProjectApprovedAcademicLoadUseCaseTests
{
    private static readonly DateTime FixedApprovedAtUtc = new(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidCommand_ShouldCreateProjectionAndPreserveFields()
    {
        var store = new FakeApprovedAcademicLoadStore();
        var useCase = new ProjectApprovedAcademicLoadUseCase(store);

        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();
        var academicLoadId = Guid.NewGuid();
        var proposalId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();

        var command = new ProjectApprovedAcademicLoadCommand(
          TenantId: tenantId,
          CorrelationId: correlationId,
          AcademicLoadId: academicLoadId,
          ProposalId: proposalId,
          EducationalProgramId: programId,
          AcademicPeriodId: periodId,
          TeacherId: teacherId,
          DivisionHeadId: divisionHeadId,
          ClassHours: 10,
          SupportHours: 6,
          IsOfficialized: true,
          Version: 1,
          ApprovedAtUtc: FixedApprovedAtUtc);

        var result = await useCase.ExecuteAsync(command, CancellationToken.None);

        Assert.True(result.WasCreated);
        Assert.False(result.WasUpdated);
        Assert.Equal(1, store.AddCalls);
        Assert.Equal(1, store.SaveChangesCalls);
        Assert.Single(store.Items);

        var stored = store.Items[0];
        Assert.Equal(tenantId, stored.TenantId);
        Assert.Equal(academicLoadId, stored.AcademicLoadId);
        Assert.Equal(proposalId, stored.ProposalId);
        Assert.Equal(programId, stored.EducationalProgramId);
        Assert.Equal(periodId, stored.AcademicPeriodId);
        Assert.Equal(teacherId, stored.TeacherId);
        Assert.Equal(divisionHeadId, stored.DivisionHeadId);
        Assert.Equal(10, stored.ClassHours);
        Assert.Equal(6, stored.SupportHours);
        Assert.Equal(16, stored.TotalHours);
        Assert.True(stored.IsOfficialized);
        Assert.Equal(1, stored.Version);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDuplicateEventArrives_ShouldNotDuplicateProjection()
    {
        var store = new FakeApprovedAcademicLoadStore();
        var useCase = new ProjectApprovedAcademicLoadUseCase(store);

        var tenantId = Guid.NewGuid();
        var academicLoadId = Guid.NewGuid();
        var proposalId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();

        var command = new ProjectApprovedAcademicLoadCommand(
          TenantId: tenantId,
          CorrelationId: Guid.NewGuid(),
          AcademicLoadId: academicLoadId,
          ProposalId: proposalId,
          EducationalProgramId: programId,
          AcademicPeriodId: periodId,
          TeacherId: teacherId,
          DivisionHeadId: null,
          ClassHours: 8,
          SupportHours: 4,
          IsOfficialized: true,
          Version: 1,
          ApprovedAtUtc: FixedApprovedAtUtc);

        await useCase.ExecuteAsync(command, CancellationToken.None);
        var secondResult = await useCase.ExecuteAsync(command, CancellationToken.None);

        Assert.False(secondResult.WasCreated);
        Assert.False(secondResult.WasUpdated);
        Assert.Equal(1, store.AddCalls);
        Assert.Equal(1, store.SaveChangesCalls);
        Assert.Single(store.Items);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUpdatedVersionArrives_ShouldReplaceHoursWithoutDuplicating()
    {
        var store = new FakeApprovedAcademicLoadStore();
        var useCase = new ProjectApprovedAcademicLoadUseCase(store);

        var tenantId = Guid.NewGuid();
        var academicLoadId = Guid.NewGuid();
        var proposalId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();

        var initialCommand = new ProjectApprovedAcademicLoadCommand(
          TenantId: tenantId,
          CorrelationId: Guid.NewGuid(),
          AcademicLoadId: academicLoadId,
          ProposalId: proposalId,
          EducationalProgramId: programId,
          AcademicPeriodId: periodId,
          TeacherId: teacherId,
          DivisionHeadId: null,
          ClassHours: 8,
          SupportHours: 4,
          IsOfficialized: true,
          Version: 1,
          ApprovedAtUtc: FixedApprovedAtUtc);

        var updatedCommand = initialCommand with
        {
            CorrelationId = Guid.NewGuid(),
            ClassHours = 12,
            SupportHours = 5,
            Version = 2,
            ApprovedAtUtc = FixedApprovedAtUtc.AddHours(2)
        };

        await useCase.ExecuteAsync(initialCommand, CancellationToken.None);
        var updateResult = await useCase.ExecuteAsync(updatedCommand, CancellationToken.None);

        Assert.False(updateResult.WasCreated);
        Assert.True(updateResult.WasUpdated);
        Assert.Equal(1, store.AddCalls);
        Assert.Equal(2, store.SaveChangesCalls);
        Assert.Single(store.Items);

        var stored = store.Items[0];
        Assert.Equal(2, stored.Version);
        Assert.Equal(12, stored.ClassHours);
        Assert.Equal(5, stored.SupportHours);
        Assert.Equal(17, stored.TotalHours);
    }

    [Fact]
    public async Task ExecuteAsync_WhenSameLoadIdInDifferentTenants_ShouldIsolateProjectionsByTenantId()
    {
        var store = new FakeApprovedAcademicLoadStore();
        var useCase = new ProjectApprovedAcademicLoadUseCase(store);

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var sharedAcademicLoadId = Guid.NewGuid();
        var proposalId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();

        var commandTenantA = new ProjectApprovedAcademicLoadCommand(
          TenantId: tenantA,
          CorrelationId: Guid.NewGuid(),
          AcademicLoadId: sharedAcademicLoadId,
          ProposalId: proposalId,
          EducationalProgramId: programId,
          AcademicPeriodId: periodId,
          TeacherId: teacherId,
          DivisionHeadId: null,
          ClassHours: 10,
          SupportHours: 2,
          IsOfficialized: true,
          Version: 1,
          ApprovedAtUtc: FixedApprovedAtUtc);

        var commandTenantB = commandTenantA with
        {
            TenantId = tenantB,
            CorrelationId = Guid.NewGuid(),
            ClassHours = 6,
            SupportHours = 8
        };

        var resultA = await useCase.ExecuteAsync(commandTenantA, CancellationToken.None);
        var resultB = await useCase.ExecuteAsync(commandTenantB, CancellationToken.None);

        Assert.True(resultA.WasCreated);
        Assert.True(resultB.WasCreated);
        Assert.Equal(2, store.Items.Count);

        var projectionA = store.Items.Single(x => x.TenantId == tenantA);
        var projectionB = store.Items.Single(x => x.TenantId == tenantB);

        Assert.Equal(12, projectionA.TotalHours);
        Assert.Equal(14, projectionB.TotalHours);
        Assert.NotEqual(projectionA.Id, projectionB.Id);
    }
}