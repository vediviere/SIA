using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.EducationalProgramsUseCase;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.EducationalPrograms;

public class DeactivateEducationalProgramsUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedDeactivatedAtUtc = new(2026, 8, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithExistingEducationalProgram_ShouldDeactivateAndSaveOutboxEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var educationalProgram = new EducationalProgram(tenantId, "ING001", "Ingeniería en Sistemas", "Licenciatura", FixedCreatedAtUtc);

        var educationalProgramId = educationalProgram.Id;

        // La entidad inicia activa.
        Assert.True(educationalProgram.Status);

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                educationalProgramId,
                It.IsAny<CancellationToken>())).ReturnsAsync(educationalProgram);

        dataStore.Setup(x => x.DeactivateEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramDeactivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedDeactivatedAtUtc);
        var useCase = new DeactivateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, educationalProgramId, correlationId, CancellationToken.None);

        // Assert
        Assert.False(educationalProgram.Status);
        Assert.Equal(FixedDeactivatedAtUtc, educationalProgram.UpdatedAtUtc);

        dataStore.Verify(
            x => x.DeactivateEducationalProgramWithOutboxAsync(
                educationalProgram,
                It.Is<EducationalProgramDeactivatedIntegrationEvent>(integrationEvent =>
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.OccurredAtUtc == FixedDeactivatedAtUtc &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.EducationalProgramId == educationalProgramId &&
                    integrationEvent.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEducationalProgramDoesNotExist_ShouldThrowEducationalProgramNotFoundException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var educationalProgramId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                educationalProgramId,
                It.IsAny<CancellationToken>())).ReturnsAsync((EducationalProgram?)null);

        var timeProvider = new FakeTimeProvider(FixedDeactivatedAtUtc);
        var useCase = new DeactivateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<EducationalProgramNotFoundException>(() =>
            useCase.ExecuteAsync(tenantId, educationalProgramId, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.DeactivateEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramDeactivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
