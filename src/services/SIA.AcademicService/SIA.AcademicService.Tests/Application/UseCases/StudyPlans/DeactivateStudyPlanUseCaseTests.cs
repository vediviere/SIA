using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.StudyPlans;
using SIA.AcademicService.Contracts.IntegrationEvents.StudyPlans;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.StudyPlans;

public class DeactivateStudyPlanUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedDeactivatedAtUtc = new(2026, 8, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldDeactivateStudyPlan()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var educationalProgramId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var studyPlan = new StudyPlan(
            tenantId,
            educationalProgramId,
            " SP-001 ",
            "Plan de estudios",
            "1.0",
            new DateOnly(2026, 1, 1),
            FixedCreatedAtUtc);

        var studyPlanId = studyPlan.Id;

        var dataStore = new Mock<IStudyPlanDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                studyPlanId,
                It.IsAny<CancellationToken>())).ReturnsAsync(studyPlan);

        dataStore.Setup(x => x.DeactivateStudyPlanWithOutboxAsync(
                It.IsAny<StudyPlan>(),
                It.IsAny<StudyPlanDeactivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedDeactivatedAtUtc);
        var useCase = new DeactivateStudyPlanUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, studyPlanId, correlationId, CancellationToken.None);

        // Assert
        Assert.False(studyPlan.Status);
        Assert.Equal(FixedDeactivatedAtUtc, studyPlan.UpdatedAtUtc);

        dataStore.Verify(
            x => x.DeactivateStudyPlanWithOutboxAsync(
                studyPlan,
                It.Is<StudyPlanDeactivatedIntegrationEvent>(e => e.OccurredAtUtc == FixedDeactivatedAtUtc),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenStudyPlanDoesNotExist_ShouldThrowStudyPlanNotFoundException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStore = new Mock<IStudyPlanDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                studyPlanId,
                It.IsAny<CancellationToken>())).ReturnsAsync((StudyPlan?)null);

        var timeProvider = new FakeTimeProvider(FixedDeactivatedAtUtc);
        var useCase = new DeactivateStudyPlanUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<StudyPlanNotFoundException>(() =>
            useCase.ExecuteAsync(tenantId, studyPlanId, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.DeactivateStudyPlanWithOutboxAsync(
                It.IsAny<StudyPlan>(),
                It.IsAny<StudyPlanDeactivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldSaveOutboxEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var educationalProgramId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var studyPlan = new StudyPlan(
            tenantId,
            educationalProgramId,
            "SP-001",
            "Plan de estudios",
            "1.0",
            new DateOnly(2026, 1, 1),
            FixedCreatedAtUtc);

        var studyPlanId = studyPlan.Id;

        var dataStore = new Mock<IStudyPlanDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                studyPlanId,
                It.IsAny<CancellationToken>())).ReturnsAsync(studyPlan);

        dataStore.Setup(x => x.DeactivateStudyPlanWithOutboxAsync(
                It.IsAny<StudyPlan>(),
                It.IsAny<StudyPlanDeactivatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedDeactivatedAtUtc);
        var useCase = new DeactivateStudyPlanUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, studyPlanId, correlationId, CancellationToken.None);

        // Assert
        dataStore.Verify(
            x => x.DeactivateStudyPlanWithOutboxAsync(
                studyPlan,
                It.Is<StudyPlanDeactivatedIntegrationEvent>(integrationEvent =>
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.StudyPlanId == studyPlanId &&
                    integrationEvent.ContractVersion == 1 &&
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.OccurredAtUtc == FixedDeactivatedAtUtc),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
