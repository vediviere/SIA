using Moq;
using SIA.AcademicService.Application.Common.Exceptions;
using SIA.AcademicService.Application.Interfaces.DataStores;
using SIA.AcademicService.Application.UseCases.EducationalProgramsUseCase;
using SIA.AcademicService.Contracts.IntegrationEvents.EducationalPrograms;
using SIA.AcademicService.Contracts.Requests.EducationalProgramsRequest;
using SIA.AcademicService.Domain.Entities;
using SIA.AcademicService.Tests.Common.Fakes;

namespace SIA.AcademicService.Tests.Application.UseCases.EducationalPrograms;

public class CreateEducationalProgramsUseCaseTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 8, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_ShouldCreateEducationalProgram()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var request = new CreateEducationalProgramsRequest
        {
            Code = "  ing001  ",
            Name = " Ingeniería en Sistemas ",
            Level = " Licenciatura "
        };

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.EducationalProgramCodeExistsAsync(
                tenantId,
                "ING001",
                It.IsAny<CancellationToken>())).ReturnsAsync(false);

        dataStore.Setup(x => x.AddEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramCreatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedUtcNow);
        var useCase = new CreateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act
        var response = await useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(tenantId, response.TenantId);
        Assert.Equal("ING001", response.Code);
        Assert.Equal("Ingeniería en Sistemas", response.Name);
        Assert.Equal("Licenciatura", response.Level);
        Assert.True(response.Status);
        Assert.Equal(FixedUtcNow, response.CreatedAtUtc);

        dataStore.Verify(
            x => x.EducationalProgramCodeExistsAsync(
                tenantId,
                "ING001",
                It.IsAny<CancellationToken>()),
            Times.Once);

        dataStore.Verify(
            x => x.AddEducationalProgramWithOutboxAsync(
                It.Is<EducationalProgram>(entity =>
                    entity.Id == response.Id &&
                    entity.TenantId == tenantId &&
                    entity.Code == "ING001" &&
                    entity.Name == "Ingeniería en Sistemas" &&
                    entity.Level == "Licenciatura" &&
                    entity.Status &&
                    entity.CreatedAtUtc == FixedUtcNow),
                It.Is<EducationalProgramCreatedIntegrationEvent>(integrationEvent =>
                    integrationEvent.EventId != Guid.Empty &&
                    integrationEvent.CorrelationId == correlationId &&
                    integrationEvent.OccurredAtUtc == FixedUtcNow &&
                    integrationEvent.TenantId == tenantId &&
                    integrationEvent.EducationalProgramId == response.Id &&
                    integrationEvent.Code == "ING001" &&
                    integrationEvent.Name == "Ingeniería en Sistemas" &&
                    integrationEvent.Level == "Licenciatura" &&
                    integrationEvent.Status &&
                    integrationEvent.Version == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithCodeContainingSpacesAndLowercase_ShouldNormalizeCode()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var request = new CreateEducationalProgramsRequest
        {
            Code = "  ing-2026  ",
            Name = "Ingeniería",
            Level = "Licenciatura"
        };

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.EducationalProgramCodeExistsAsync(
                tenantId,
                "ING-2026",
                It.IsAny<CancellationToken>())).ReturnsAsync(false);

        dataStore.Setup(x => x.AddEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramCreatedIntegrationEvent>(),
                It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var timeProvider = new FakeTimeProvider(FixedUtcNow);
        var useCase = new CreateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act
        var response = await useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None);

        // Assert
        Assert.Equal("ING-2026", response.Code);
        Assert.Equal(FixedUtcNow, response.CreatedAtUtc);

        dataStore.Verify(
            x => x.EducationalProgramCodeExistsAsync(
                tenantId,
                "ING-2026",
                It.IsAny<CancellationToken>()),
            Times.Once);

        dataStore.Verify(
            x => x.AddEducationalProgramWithOutboxAsync(
                It.Is<EducationalProgram>(entity =>
                    entity.Code == "ING-2026" &&
                    entity.CreatedAtUtc == FixedUtcNow),
                It.Is<EducationalProgramCreatedIntegrationEvent>(integrationEvent =>
                    integrationEvent.Code == "ING-2026" &&
                    integrationEvent.OccurredAtUtc == FixedUtcNow),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCodeAlreadyExists_ShouldThrowDuplicateEducationalProgramCodeException()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var request = new CreateEducationalProgramsRequest
        {
            Code = "  ing001  ",
            Name = "Ingeniería en Sistemas",
            Level = "Licenciatura"
        };

        var dataStore = new Mock<IEducationalProgramDataStore>();

        dataStore.Setup(x => x.EducationalProgramCodeExistsAsync(
                tenantId,
                "ING001",
                It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var timeProvider = new FakeTimeProvider(FixedUtcNow);
        var useCase = new CreateEducationalProgramsUseCase(dataStore.Object, timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<DuplicateEducationalProgramCodeException>(() =>
            useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None)
        );

        dataStore.Verify(
            x => x.EducationalProgramCodeExistsAsync(
                tenantId,
                "ING001",
                It.IsAny<CancellationToken>()),
            Times.Once);

        dataStore.Verify(
            x => x.AddEducationalProgramWithOutboxAsync(
                It.IsAny<EducationalProgram>(),
                It.IsAny<EducationalProgramCreatedIntegrationEvent>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
