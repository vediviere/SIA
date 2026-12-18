using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.AcademicPeriods;
using SIA.AcademicService.Contracts.IntegrationEvents.AcademicPeriods;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.AcademicPeriods;

public class ActivateAcademicPeriodUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedDeactivatedAtUtc = new(2026, 8, 2, 11, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedActivatedAtUtc = new(2026, 8, 3, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidAcademicPeriod_ShouldActivateAcademicPeriod()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var academicPeriod = CreateInactiveAcademicPeriod(tenantId);

        var dataStore = new Mock<IAcademicPeriodsDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                academicPeriod.Id,
                It.IsAny<CancellationToken>())).ReturnsAsync(academicPeriod);

        dataStore.Setup(x => x.ActivateAcademicPeriodWithOutboxAsync(
                It.IsAny<AcademicPeriod>(),
                It.IsAny<AcademicPeriodActivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedActivatedAtUtc);
        var useCase = new ActivateAcademicPeriodUseCase(dataStore.Object, timeProvider);

        // Act
        var response = await useCase.ExecuteAsync(tenantId, academicPeriod.Id, correlationId, CancellationToken.None);

        // Assert
        Assert.True(academicPeriod.Status);
        Assert.True(response.Status);
        Assert.Equal(academicPeriod.Id, response.Id);
        Assert.Equal(correlationId, response.CorrelationId);
        Assert.Equal(FixedActivatedAtUtc, response.UpdatedAtUtc);

        dataStore.Verify(
            x => x.GetByIdAsync(
                academicPeriod.Id,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAcademicPeriodDoesNotExist_ShouldThrowAcademicPeriodNotFoundException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var academicPeriodId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStore = new Mock<IAcademicPeriodsDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                academicPeriodId,
                It.IsAny<CancellationToken>())).ReturnsAsync((AcademicPeriod?)null);

        var timeProvider = new FakeTimeProvider(FixedActivatedAtUtc);
        var useCase = new ActivateAcademicPeriodUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<AcademicPeriodNotFoundException>(
            () => useCase.ExecuteAsync(tenantId, academicPeriodId, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.ActivateAcademicPeriodWithOutboxAsync(
                It.IsAny<AcademicPeriod>(),
                It.IsAny<AcademicPeriodActivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidAcademicPeriod_ShouldActivateAndSaveOutboxEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var academicPeriod = CreateInactiveAcademicPeriod(tenantId);

        var dataStore = new Mock<IAcademicPeriodsDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                academicPeriod.Id,
                It.IsAny<CancellationToken>())).ReturnsAsync(academicPeriod);

        dataStore.Setup(x => x.ActivateAcademicPeriodWithOutboxAsync(
                It.IsAny<AcademicPeriod>(),
                It.IsAny<AcademicPeriodActivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedActivatedAtUtc);
        var useCase = new ActivateAcademicPeriodUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, academicPeriod.Id, correlationId, CancellationToken.None);

        // Assert
        Assert.True(academicPeriod.Status);
        Assert.Equal(FixedActivatedAtUtc, academicPeriod.UpdatedAtUtc);

        dataStore.Verify(
            x => x.ActivateAcademicPeriodWithOutboxAsync(
                It.Is<AcademicPeriod>(x =>
                    x.Id == academicPeriod.Id &&
                    x.TenantId == tenantId &&
                    x.Status &&
                    x.UpdatedAtUtc == FixedActivatedAtUtc),
                It.Is<AcademicPeriodActivatedIntegrationEvent>(e =>
                    e.EventId != Guid.Empty &&
                    e.CorrelationId == correlationId &&
                    e.TenantId == tenantId &&
                    e.AcademicPeriodId == academicPeriod.Id &&
                    e.Status &&
                    e.OccurredAtUtc == FixedActivatedAtUtc &&
                    e.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static AcademicPeriod CreateInactiveAcademicPeriod(Guid tenantId)
    {
        var academicPeriod = new AcademicPeriod(
            tenantId,
            "2026-1",
            "Periodo Enero-Junio 2026",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 6, 30),
            new DateOnly(2025, 11, 1),
            new DateOnly(2025, 12, 15),
            new DateOnly(2025, 12, 1),
            new DateOnly(2026, 1, 15),
            new DateOnly(2025, 11, 15),
            new DateOnly(2026, 3, 15),
            new DateOnly(2026, 4, 15),
            new DateOnly(2026, 5, 15),
            new DateOnly(2026, 7, 15),
            FixedCreatedAtUtc);

        academicPeriod.Deactivate(FixedDeactivatedAtUtc);

        return academicPeriod;
    }
}
