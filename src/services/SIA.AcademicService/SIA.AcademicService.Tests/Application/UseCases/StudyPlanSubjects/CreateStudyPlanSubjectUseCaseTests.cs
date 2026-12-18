using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.StudyPlanSubjects;
using SIA.AcademicService.Contracts.IntegrationEvents.StudyPlanSubjects;
using SIA.AcademicService.Contracts.Requests.StudyPlanSubjects;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.StudyPlanSubjects;

public class CreateStudyPlanSubjectUseCaseTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 8, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldCreate()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var prerequisiteId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var request = new CreateStudyPlanSubjectRequest
        {
            StudyPlanId = studyPlanId,
            SubjectId = subjectId,
            Semester = 3,
            Credits = 6,
            IsRequired = true,
            PrerequisiteSubjectId = prerequisiteId
        };

        var dataStore = new Mock<IStudyPlanSubjectDataStore>();

        dataStore.Setup(x => x.StudyPlanSubjectExistsAsync(
                tenantId, studyPlanId, subjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        dataStore.Setup(x => x.StudyPlanSubjectExistsAsync(
                tenantId, studyPlanId, prerequisiteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        dataStore.Setup(x => x.AddStudyPlanSubjectWithOutboxAsync(
                It.IsAny<StudyPlanSubject>(),
                It.IsAny<StudyPlanSubjectCreatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedUtcNow);
        var useCase = new CreateStudyPlanSubjectUseCase(dataStore.Object, timeProvider);

        // Act
        var response = await useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(tenantId, response.TenantId);
        Assert.Equal(studyPlanId, response.StudyPlanId);
        Assert.Equal(subjectId, response.SubjectId);
        Assert.Equal(prerequisiteId, response.PrerequisiteSubjectId);
        Assert.Equal(3, response.Semester);
        Assert.Equal(6, response.Credits);
        Assert.True(response.IsRequired);
        Assert.True(response.Status);
        Assert.Equal(FixedUtcNow, response.CreatedAtUtc);
        Assert.Equal(correlationId, response.CorrelationId);

        dataStore.Verify(
            x => x.AddStudyPlanSubjectWithOutboxAsync(
                It.Is<StudyPlanSubject>(e => e.CreatedAtUtc == FixedUtcNow),
                It.Is<StudyPlanSubjectCreatedIntegrationEvent>(e => e.OccurredAtUtc == FixedUtcNow),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRelationAlreadyExists_ShouldThrowDuplicateException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var request = new CreateStudyPlanSubjectRequest
        {
            StudyPlanId = studyPlanId,
            SubjectId = subjectId,
            Semester = 3,
            Credits = 6,
            IsRequired = false
        };

        var dataStore = new Mock<IStudyPlanSubjectDataStore>();

        dataStore.Setup(x => x.StudyPlanSubjectExistsAsync(
                tenantId, studyPlanId, subjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var timeProvider = new FakeTimeProvider(FixedUtcNow);
        var useCase = new CreateStudyPlanSubjectUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<DuplicateStudyPlanSubjectException>(() =>
            useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.AddStudyPlanSubjectWithOutboxAsync(
                It.IsAny<StudyPlanSubject>(),
                It.IsAny<StudyPlanSubjectCreatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPrerequisiteDoesNotExistInPlan_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var prerequisiteId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var request = new CreateStudyPlanSubjectRequest
        {
            StudyPlanId = studyPlanId,
            SubjectId = subjectId,
            Semester = 3,
            Credits = 6,
            IsRequired = true,
            PrerequisiteSubjectId = prerequisiteId
        };

        var dataStore = new Mock<IStudyPlanSubjectDataStore>();

        dataStore.Setup(x => x.StudyPlanSubjectExistsAsync(
                tenantId, studyPlanId, subjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        dataStore.Setup(x => x.StudyPlanSubjectExistsAsync(
                tenantId, studyPlanId, prerequisiteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var timeProvider = new FakeTimeProvider(FixedUtcNow);
        var useCase = new CreateStudyPlanSubjectUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None)
        );
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldSaveWithOutboxEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var studyPlanId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var prerequisiteId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var request = new CreateStudyPlanSubjectRequest
        {
            StudyPlanId = studyPlanId,
            SubjectId = subjectId,
            Semester = 3,
            Credits = 6,
            IsRequired = true,
            PrerequisiteSubjectId = prerequisiteId
        };

        var dataStore = new Mock<IStudyPlanSubjectDataStore>();

        dataStore.Setup(x => x.StudyPlanSubjectExistsAsync(
                tenantId, studyPlanId, subjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        dataStore.Setup(x => x.StudyPlanSubjectExistsAsync(
                tenantId, studyPlanId, prerequisiteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        dataStore.Setup(x => x.AddStudyPlanSubjectWithOutboxAsync(
                It.IsAny<StudyPlanSubject>(),
                It.IsAny<StudyPlanSubjectCreatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedUtcNow);
        var useCase = new CreateStudyPlanSubjectUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None);

        // Assert
        dataStore.Verify(
            x => x.AddStudyPlanSubjectWithOutboxAsync(
                It.Is<StudyPlanSubject>(entity =>
                    entity.TenantId == tenantId &&
                    entity.StudyPlanId == studyPlanId &&
                    entity.SubjectId == subjectId &&
                    entity.PrerequisiteSubjectId == prerequisiteId &&
                    entity.Semester == 3 &&
                    entity.Credits == 6 &&
                    entity.IsRequired &&
                    entity.Status &&
                    entity.Id != Guid.Empty &&
                    entity.CreatedAtUtc == FixedUtcNow),
                It.Is<StudyPlanSubjectCreatedIntegrationEvent>(integrationEvent =>
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.OccurredAtUtc == FixedUtcNow &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.StudyPlanSubjectId != Guid.Empty &&
                    integrationEvent.StudyPlanId == studyPlanId &&
                    integrationEvent.SubjectId == subjectId &&
                    integrationEvent.PrerequisiteSubjectId == prerequisiteId &&
                    integrationEvent.Semester == 3 &&
                    integrationEvent.Credits == 6 &&
                    integrationEvent.IsRequired &&
                    integrationEvent.Status &&
                    integrationEvent.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
