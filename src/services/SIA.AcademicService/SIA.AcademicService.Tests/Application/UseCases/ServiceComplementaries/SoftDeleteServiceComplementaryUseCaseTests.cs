using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.ServiceComplementaries;
using SIA.AcademicService.Contracts.IntegrationEvents.ServiceComplementaries;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.ServiceComplementaries;

public class SoftDeleteServiceComplementaryUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedDeletedAtUtc = new(2026, 8, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldSoftDeleteServiceComplementary()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var serviceComplementary = new ServiceComplementary(tenantId, studyPlanId, true, 4, FixedCreatedAtUtc);

        var serviceComplementaryId = serviceComplementary.Id;

        var dataStore = new Mock<IServiceComplementaryDataStore>();

        dataStore.Setup(x => x.GetServiceComplementaryByIdAsync(
                tenantId,
                serviceComplementaryId,
                It.IsAny<CancellationToken>())).ReturnsAsync(serviceComplementary);

        dataStore.Setup(x => x.SoftDeleteServiceComplementaryWithOutboxAsync(
                It.IsAny<ServiceComplementary>(),
                It.IsAny<ServiceComplementaryDeletedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedDeletedAtUtc);
        var useCase = new SoftDeleteServiceComplementaryUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, serviceComplementaryId, correlationId, CancellationToken.None);

        // Assert
        Assert.False(serviceComplementary.Status);
        Assert.Equal(FixedDeletedAtUtc, serviceComplementary.UpdatedAtUtc);

        dataStore.Verify(
            x => x.SoftDeleteServiceComplementaryWithOutboxAsync(
                serviceComplementary,
                It.Is<ServiceComplementaryDeletedIntegrationEvent>(e => e.OccurredAtUtc == FixedDeletedAtUtc),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenServiceComplementaryDoesNotExist_ShouldThrowServiceComplementaryNotFoundException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var serviceComplementaryId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStore = new Mock<IServiceComplementaryDataStore>();

        dataStore.Setup(x => x.GetServiceComplementaryByIdAsync(
                tenantId,
                serviceComplementaryId,
                It.IsAny<CancellationToken>())).ReturnsAsync((ServiceComplementary?)null);

        var timeProvider = new FakeTimeProvider(FixedDeletedAtUtc);
        var useCase = new SoftDeleteServiceComplementaryUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<ServiceComplementaryNotFoundException>(() =>
            useCase.ExecuteAsync(tenantId, serviceComplementaryId, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.SoftDeleteServiceComplementaryWithOutboxAsync(
                It.IsAny<ServiceComplementary>(),
                It.IsAny<ServiceComplementaryDeletedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldSaveOutboxEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var serviceComplementary = new ServiceComplementary(tenantId, studyPlanId, true, 4, FixedCreatedAtUtc);

        var serviceComplementaryId = serviceComplementary.Id;

        var dataStore = new Mock<IServiceComplementaryDataStore>();

        dataStore.Setup(x => x.GetServiceComplementaryByIdAsync(
                tenantId,
                serviceComplementaryId,
                It.IsAny<CancellationToken>())).ReturnsAsync(serviceComplementary);

        dataStore.Setup(x => x.SoftDeleteServiceComplementaryWithOutboxAsync(
                It.IsAny<ServiceComplementary>(),
                It.IsAny<ServiceComplementaryDeletedIntegrationEvent>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedDeletedAtUtc);
        var useCase = new SoftDeleteServiceComplementaryUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, serviceComplementaryId, correlationId, CancellationToken.None);

        // Assert
        dataStore.Verify(
            x => x.SoftDeleteServiceComplementaryWithOutboxAsync(
                serviceComplementary,
                It.Is<ServiceComplementaryDeletedIntegrationEvent>(integrationEvent =>
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.OccurredAtUtc == FixedDeletedAtUtc &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.ServiceComplementaryId == serviceComplementaryId &&
                    integrationEvent.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
