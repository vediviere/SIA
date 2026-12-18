using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.Subjects;
using SIA.AcademicService.Contracts.IntegrationEvents.Subjects;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.Subjects;

public class RestoreSubjectUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedDeletedAtUtc = new(2026, 8, 2, 11, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedRestoredAtUtc = new(2026, 8, 3, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidSubject_ShouldRestoreSubject()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var subject = new Subject(tenantId, "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

        subject.SoftDelete(FixedDeletedAtUtc);

        var dataStoreMock = new Mock<ISubjectDataStore>();

        dataStoreMock.Setup(x => x.GetSubjectByIdAsync(
                tenantId,
                subject.Id,
                It.IsAny<CancellationToken>())).ReturnsAsync(subject);

        dataStoreMock.Setup(x => x.RestoreSubjectWithOutboxAsync(
                It.IsAny<Subject>(),
                It.IsAny<SubjectRestoredIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedRestoredAtUtc);
        var useCase = new RestoreSubjectUseCase(dataStoreMock.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, subject.Id, correlationId, CancellationToken.None);

        // Assert
        Assert.True(subject.Status);
        Assert.Equal(FixedRestoredAtUtc, subject.UpdatedAtUtc);
    }

    [Fact]
    public async Task ExecuteAsync_WithNonExistingSubject_ShouldThrowSubjectNotFoundException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStoreMock = new Mock<ISubjectDataStore>();

        dataStoreMock
            .Setup(x => x.GetSubjectByIdAsync(
                tenantId,
                subjectId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Subject?)null);

        var timeProvider = new FakeTimeProvider(FixedRestoredAtUtc);
        var useCase = new RestoreSubjectUseCase(dataStoreMock.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<SubjectNotFoundException>(() =>
            useCase.ExecuteAsync(tenantId, subjectId, correlationId, CancellationToken.None)
        );

        // Verify
        dataStoreMock.Verify(
            x => x.RestoreSubjectWithOutboxAsync(
                It.IsAny<Subject>(),
                It.IsAny<SubjectRestoredIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidSubject_ShouldCreateCorrectIntegrationEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var subject = new Subject(tenantId, "MAT-001", "Matemáticas", 1, 4, 2, 6, FixedCreatedAtUtc);

        subject.SoftDelete(FixedDeletedAtUtc);

        var dataStoreMock = new Mock<ISubjectDataStore>();

        dataStoreMock
            .Setup(x => x.GetSubjectByIdAsync(
                tenantId,
                subject.Id,
                It.IsAny<CancellationToken>())).ReturnsAsync(subject);

        SubjectRestoredIntegrationEvent? capturedEvent = null;

        dataStoreMock.Setup(x => x.RestoreSubjectWithOutboxAsync(
                It.IsAny<Subject>(),
                It.IsAny<SubjectRestoredIntegrationEvent>(),
                It.IsAny<CancellationToken>()))
            .Callback<Subject, SubjectRestoredIntegrationEvent, CancellationToken>(
                (_, integrationEvent, _) =>
                {
                    capturedEvent = integrationEvent;
                })
            .Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedRestoredAtUtc);
        var useCase = new RestoreSubjectUseCase(dataStoreMock.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, subject.Id, correlationId, CancellationToken.None);

        // Assert
        Assert.NotNull(capturedEvent);

        Assert.NotEqual(Guid.Empty, capturedEvent.EventId);
        Assert.Equal(correlationId, capturedEvent.CorrelationId);
        Assert.Equal(tenantId, capturedEvent.TenantId);
        Assert.Equal(subject.Id, capturedEvent.SubjectId);
        Assert.Equal(1, capturedEvent.Version);
        Assert.Equal(FixedRestoredAtUtc, capturedEvent.OccurredAtUtc);
    }
}
