using SIA.ReportingService.Domain.Entities;

namespace SIA.ReportingService.Tests.Domain;

public sealed class ApprovedAcademicLoadTests
{
    private static readonly DateTime FixedApprovedAtUtc = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_WithValidData_ShouldCreateProjectionAndCalculateTotalHours()
    {
        var tenantId = Guid.NewGuid();
        var loadId = Guid.NewGuid();
        var proposalId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var divisionHeadId = Guid.NewGuid();

        var projection = new ApprovedAcademicLoad(
          tenantId,
          loadId,
          proposalId,
          programId,
          periodId,
          teacherId,
          divisionHeadId,
          classHours: 12,
          supportHours: 6,
          isOfficialized: true,
          version: 1,
          approvedAtUtc: FixedApprovedAtUtc);

        Assert.NotEqual(Guid.Empty, projection.Id);
        Assert.Equal(tenantId, projection.TenantId);
        Assert.Equal(loadId, projection.AcademicLoadId);
        Assert.Equal(18, projection.TotalHours);
        Assert.True(projection.IsOfficialized);
        Assert.Equal(1, projection.Version);
    }

    [Fact]
    public void Constructor_WithZeroClassAndSupportHours_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new ApprovedAcademicLoad(
          Guid.NewGuid(),
          Guid.NewGuid(),
          Guid.NewGuid(),
          Guid.NewGuid(),
          Guid.NewGuid(),
          Guid.NewGuid(),
          divisionHeadId: null,
          classHours: 0,
          supportHours: 0,
          isOfficialized: true,
          version: 1,
          approvedAtUtc: FixedApprovedAtUtc));
    }

    [Fact]
    public void ApplyProjection_WhenDuplicateSameVersion_ShouldReturnFalseWithoutUpdating()
    {
        var proposalId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var projection = new ApprovedAcademicLoad(
          Guid.NewGuid(),
          Guid.NewGuid(),
          proposalId,
          programId,
          periodId,
          teacherId,
          divisionHeadId: null,
          classHours: 10,
          supportHours: 4,
          isOfficialized: true,
          version: 1,
          approvedAtUtc: FixedApprovedAtUtc);

        var changed = projection.ApplyProjection(
          proposalId,
          programId,
          periodId,
          teacherId,
          divisionHeadId: null,
          classHours: 10,
          supportHours: 4,
          isOfficialized: true,
          version: 1,
          approvedAtUtc: FixedApprovedAtUtc);

        Assert.False(changed);
        Assert.Null(projection.UpdatedAtUtc);
    }

    [Fact]
    public void ApplyProjection_WithHigherVersion_ShouldUpdateHoursAndVersion()
    {
        var proposalId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var projection = new ApprovedAcademicLoad(
          Guid.NewGuid(),
          Guid.NewGuid(),
          proposalId,
          programId,
          periodId,
          teacherId,
          divisionHeadId: null,
          classHours: 10,
          supportHours: 4,
          isOfficialized: true,
          version: 1,
          approvedAtUtc: FixedApprovedAtUtc);

        var changed = projection.ApplyProjection(
          proposalId,
          programId,
          periodId,
          teacherId,
          divisionHeadId: null,
          classHours: 14,
          supportHours: 6,
          isOfficialized: true,
          version: 2,
          approvedAtUtc: FixedApprovedAtUtc.AddHours(1));

        Assert.True(changed);
        Assert.Equal(2, projection.Version);
        Assert.Equal(20, projection.TotalHours);
        Assert.NotNull(projection.UpdatedAtUtc);
    }
}