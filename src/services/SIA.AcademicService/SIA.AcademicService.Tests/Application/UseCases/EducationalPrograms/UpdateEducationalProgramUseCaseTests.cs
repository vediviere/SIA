using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.EducationalProgramsUseCase;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;
using SIA.AcademicService.Contracts.Requests.EducationalProgramsRequest;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.EducationalPrograms;

public class UpdateEducationalProgramsUseCaseTests
{
    private static readonly DateTime FixedCreatedAtUtc = new(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FixedUpdatedAtUtc = new(2026, 8, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldUpdateEducationalProgram()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var educationalProgram = new EducationalProgram(tenantId, "ING001", "Ingeniería en Sistemas", "Licenciatura", FixedCreatedAtUtc);

        var educationalProgramId = educationalProgram.Id;

        var request = new UpdateEducationalProgramsRequest
        {
            Code = "ING002",
            Name = "Ingeniería de Software",
            Level = "Licenciatura"
        };

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                educationalProgramId,
                It.IsAny<CancellationToken>())).ReturnsAsync(educationalProgram);

        dataStore.Setup(x => x.UpdateEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramUpdatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedUpdatedAtUtc);
        var useCase = new UpdateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act
        var response = await useCase.ExecuteAsync(tenantId, educationalProgramId, request, correlationId, CancellationToken.None);

        // Assert
        Assert.Equal("ING002", educationalProgram.Code);
        Assert.Equal("Ingeniería de Software", educationalProgram.Name);
        Assert.Equal("Licenciatura", educationalProgram.Level);
        Assert.True(educationalProgram.Status);
        Assert.Equal(FixedUpdatedAtUtc, educationalProgram.UpdatedAtUtc);

        Assert.Equal(educationalProgramId, response.Id);
        Assert.Equal(tenantId, response.TenantId);
        Assert.Equal("ING002", response.Code);
        Assert.Equal("Ingeniería de Software", response.Name);
        Assert.Equal("Licenciatura", response.Level);
        Assert.True(response.Status);
        Assert.Equal(FixedUpdatedAtUtc, response.UpdatedAtUtc);

        dataStore.Verify(
            x => x.UpdateEducationalProgramWithOutboxAsync(
                educationalProgram,
                It.Is<EducationalProgramUpdatedIntegrationEvent>(e => e.OccurredAtUtc == FixedUpdatedAtUtc),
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

        var request = new UpdateEducationalProgramsRequest
        {
            Code = "ING002",
            Name = "Ingeniería de Software",
            Level = "Licenciatura"
        };

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                educationalProgramId,
                It.IsAny<CancellationToken>())).ReturnsAsync((EducationalProgram?)null);

        var timeProvider = new FakeTimeProvider(FixedUpdatedAtUtc);
        var useCase = new UpdateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<EducationalProgramNotFoundException>(() =>
            useCase.ExecuteAsync(tenantId, educationalProgramId, request, correlationId, CancellationToken.None));

        dataStore.Verify(
            x => x.UpdateEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramUpdatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldUpdateEducationalProgramAndSaveOutboxEvent()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var educationalProgram = new EducationalProgram(tenantId, "ING001", "Ingeniería en Sistemas", "Licenciatura", FixedCreatedAtUtc);

        var educationalProgramId = educationalProgram.Id;

        var request = new UpdateEducationalProgramsRequest
        {
            Code = "ING002",
            Name = "Ingeniería de Software",
            Level = "Maestría"
        };

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.GetByIdAsync(
                tenantId,
                educationalProgramId,
                It.IsAny<CancellationToken>())).ReturnsAsync(educationalProgram);

        dataStore.Setup(x => x.UpdateEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramUpdatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedUpdatedAtUtc);
        var useCase = new UpdateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act
        await useCase.ExecuteAsync(tenantId, educationalProgramId, request, correlationId, CancellationToken.None);

        // Assert
        dataStore.Verify(
            x => x.UpdateEducationalProgramWithOutboxAsync(
                It.Is<EducationalProgram>(entity =>
                    entity.Id == educationalProgramId &&
                    entity.TenantId == tenantId &&
                    entity.Code == "ING002" &&
                    entity.Name == "Ingeniería de Software" &&
                    entity.Level == "Maestría" &&
                    entity.Status &&
                    entity.UpdatedAtUtc == FixedUpdatedAtUtc),
                It.Is<EducationalProgramUpdatedIntegrationEvent>(integrationEvent =>
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.OccurredAtUtc == FixedUpdatedAtUtc &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.EducationalProgramId == educationalProgramId &&
                    integrationEvent.Code == "ING002" &&
                    integrationEvent.Name == "Ingeniería de Software" &&
                    integrationEvent.Level == "Maestría" &&
                    integrationEvent.Status &&
                    integrationEvent.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
