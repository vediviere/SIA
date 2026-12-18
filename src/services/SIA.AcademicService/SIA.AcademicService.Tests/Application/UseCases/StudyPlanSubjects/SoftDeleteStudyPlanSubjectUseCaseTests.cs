using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.StudyPlanSubjects;
using SIA.AcademicService.Contracts.IntegrationEvents.StudyPlanSubjects;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.StudyPlanSubjects;

public class SoftDeleteStudyPlanSubjectUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedDeletedAtUtc = new(2026, 8, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldSoftDelete()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var studyPlanSubject = new StudyPlanSubject(tenantId, studyPlanId, subjectId, 3, 6, false, FixedCreatedAtUtc, null);

        var studyPlanSubjectId = studyPlanSubject.Id;

        var dataStore = new Mock<IStudyPlanSubjectDataStore>();

        dataStore.Setup(x => x.GetStudyPlanSubjectByIdAsync(
                tenantId,
                studyPlanSubjectId,
                It.IsAny<CancellationToken>())).ReturnsAsync(studyPlanSubject);

        dataStore.Setup(x => x.SoftDeleteStudyPlanSubjectWithOutboxAsync(
                It.IsAny<StudyPlanSubject>(),
                It.IsAny<StudyPlanSubjectDeletedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedDeletedAtUtc);
        var useCase = new SoftDeleteStudyPlanSubjectUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, studyPlanSubjectId, correlationId, CancellationToken.None);

        // Assert
        Assert.False(studyPlanSubject.Status);
        Assert.Equal(FixedDeletedAtUtc, studyPlanSubject.UpdatedAtUtc);

        dataStore.Verify(
            x => x.SoftDeleteStudyPlanSubjectWithOutboxAsync(
                studyPlanSubject,
                It.Is<StudyPlanSubjectDeletedIntegrationEvent>(e => e.OccurredAtUtc == FixedDeletedAtUtc),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEntityDoesNotExist_ShouldThrowNotFoundException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanSubjectId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStore = new Mock<IStudyPlanSubjectDataStore>();

        dataStore.Setup(x => x.GetStudyPlanSubjectByIdAsync(
                tenantId,
                studyPlanSubjectId,
                It.IsAny<CancellationToken>())).ReturnsAsync((StudyPlanSubject?)null);

        var timeProvider = new FakeTimeProvider(FixedDeletedAtUtc);
        var useCase = new SoftDeleteStudyPlanSubjectUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<StudyPlanSubjectNotFoundException>(() =>
            useCase.ExecuteAsync(tenantId, studyPlanSubjectId, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.SoftDeleteStudyPlanSubjectWithOutboxAsync(
                It.IsAny<StudyPlanSubject>(),
                It.IsAny<StudyPlanSubjectDeletedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldSaveOutboxEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var studyPlanSubject = new StudyPlanSubject(tenantId, studyPlanId, subjectId, 3, 6, false, FixedCreatedAtUtc, null);

        var studyPlanSubjectId = studyPlanSubject.Id;

        var dataStore = new Mock<IStudyPlanSubjectDataStore>();

        dataStore.Setup(x => x.GetStudyPlanSubjectByIdAsync(
                tenantId,
                studyPlanSubjectId,
                It.IsAny<CancellationToken>())).ReturnsAsync(studyPlanSubject);

        dataStore
            .Setup(x => x.SoftDeleteStudyPlanSubjectWithOutboxAsync(
                It.IsAny<StudyPlanSubject>(),
                It.IsAny<StudyPlanSubjectDeletedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedDeletedAtUtc);
        var useCase = new SoftDeleteStudyPlanSubjectUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, studyPlanSubjectId, correlationId, CancellationToken.None);

        // Assert
        dataStore.Verify(
            x => x.SoftDeleteStudyPlanSubjectWithOutboxAsync(
                studyPlanSubject,
                It.Is<StudyPlanSubjectDeletedIntegrationEvent>(integrationEvent =>
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.OccurredAtUtc == FixedDeletedAtUtc &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.StudyPlanSubjectId == studyPlanSubjectId &&
                    integrationEvent.StudyPlanId == studyPlanId &&
                    integrationEvent.SubjectId == subjectId &&
                    !integrationEvent.Status &&
                    integrationEvent.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
