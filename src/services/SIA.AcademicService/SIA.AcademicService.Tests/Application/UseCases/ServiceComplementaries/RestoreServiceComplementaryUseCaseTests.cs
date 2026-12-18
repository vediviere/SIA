using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.ServiceComplementaries;
using SIA.AcademicService.Contracts.IntegrationEvents.ServiceComplementaries;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.ServiceComplementaries;

public class RestoreServiceComplementaryUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedDeletedAtUtc = new(2026, 8, 2, 11, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedRestoredAtUtc = new(2026, 8, 3, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldRestoreServiceComplementary()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var serviceComplementary = new ServiceComplementary(tenantId, studyPlanId, true, 4, FixedCreatedAtUtc);

        // Dejamos la entidad desactivada para representar
        // el estado previo a la restauración.
        serviceComplementary.SoftDelete(FixedDeletedAtUtc);

        var serviceComplementaryId = serviceComplementary.Id;

        var dataStore = new Mock<IServiceComplementaryDataStore>();

        dataStore.Setup(x => x.GetServiceComplementaryByIdAsync(
                tenantId,
                serviceComplementaryId,
                It.IsAny<CancellationToken>())).ReturnsAsync(serviceComplementary);

        dataStore.Setup(x => x.RestoreServiceComplementaryWithOutboxAsync(
                It.IsAny<ServiceComplementary>(),
                It.IsAny<ServiceComplementaryRestoredIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedRestoredAtUtc);
        var useCase = new RestoreServiceComplementaryUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, serviceComplementaryId, correlationId, CancellationToken.None);

        // Assert
        Assert.True(serviceComplementary.Status);
        Assert.Equal(FixedRestoredAtUtc, serviceComplementary.UpdatedAtUtc);

        dataStore.Verify(
            x => x.RestoreServiceComplementaryWithOutboxAsync(
                serviceComplementary,
                It.Is<ServiceComplementaryRestoredIntegrationEvent>(e => e.OccurredAtUtc == FixedRestoredAtUtc),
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

        var timeProvider = new FakeTimeProvider(FixedRestoredAtUtc);
        var useCase = new RestoreServiceComplementaryUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<ServiceComplementaryNotFoundException>(() =>
            useCase.ExecuteAsync(tenantId, serviceComplementaryId, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.RestoreServiceComplementaryWithOutboxAsync(
                It.IsAny<ServiceComplementary>(),
                It.IsAny<ServiceComplementaryRestoredIntegrationEvent>(),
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

        serviceComplementary.SoftDelete(FixedDeletedAtUtc);

        var serviceComplementaryId = serviceComplementary.Id;

        var dataStore = new Mock<IServiceComplementaryDataStore>();

        dataStore.Setup(x => x.GetServiceComplementaryByIdAsync(
                tenantId,
                serviceComplementaryId,
                It.IsAny<CancellationToken>())).ReturnsAsync(serviceComplementary);

        dataStore.Setup(x => x.RestoreServiceComplementaryWithOutboxAsync(
                It.IsAny<ServiceComplementary>(),
                It.IsAny<ServiceComplementaryRestoredIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedRestoredAtUtc);
        var useCase = new RestoreServiceComplementaryUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, serviceComplementaryId, correlationId, CancellationToken.None);

        // Assert
        dataStore.Verify(
            x => x.RestoreServiceComplementaryWithOutboxAsync(
                serviceComplementary,
                It.Is<ServiceComplementaryRestoredIntegrationEvent>(integrationEvent =>
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.OccurredAtUtc == FixedRestoredAtUtc &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.ServiceComplementaryId == serviceComplementaryId &&
                    integrationEvent.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
