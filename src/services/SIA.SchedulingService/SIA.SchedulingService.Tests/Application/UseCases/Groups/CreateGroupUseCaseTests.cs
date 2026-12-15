using SIA.SchedulingService.Application.Common.Exceptions;
using SIA.SchedulingService.Application.UseCases.Groups;
using SIA.SchedulingService.Contracts.Requests.Group;
using SIA.SchedulingService.Tests.Common.Fakes;

namespace SIA.SchedulingService.Tests.Application.UseCases.Groups;

public sealed class CreateGroupUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidData_ShouldCreateGroup()
    {
        var tenantId = Guid.NewGuid();
        var educationalProgramId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStore = new FakeGroupDataStore();
        var useCase = new CreateGroupUseCase(dataStore);

        var request = new CreateGroupRequest
        {
            EducationalProgramId = educationalProgramId,
            GroupName = "  grupo a-isic  ",
            Shift = "  vespertino  ",
            Capacity = 9
        };
        var response = await useCase.ExecuteAsync(tenantId, request, correlationId, CancellationToken.None);

        Assert.Equal(tenantId, response.TenantId);
        Assert.Equal(educationalProgramId, response.EducationalProgramId);
        Assert.Equal("GRUPO A-ISIC", response.GroupName);
        Assert.Equal("VESPERTINO", response.Shift);
        Assert.Equal(9, response.Capacity);
        Assert.True(response.Status);
        Assert.Equal(correlationId, response.CorrelationId);

        Assert.NotNull(dataStore.AddedGroup);
        Assert.Equal(tenantId, dataStore.AddedGroup.TenantId);
        Assert.Equal("GRUPO A-ISIC", dataStore.AddedGroup.GroupName);
        Assert.Equal("VESPERTINO", dataStore.AddedGroup.Shift);

        Assert.NotNull(dataStore.AddedCreatedEvent);
        Assert.Equal(correlationId, dataStore.AddedCreatedEvent.CorrelationId);
        Assert.Equal(tenantId, dataStore.AddedCreatedEvent.TenantId);
        Assert.Equal(1, dataStore.AddedCreatedEvent.Version);
    }

    [Fact]
    public async Task ExecuteAsync_WhenTenantIdIsDifferent_ShouldHandleContextProperly()
    {
        var tenantId = Guid.NewGuid();
        var differentTenantId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var dataStore = new FakeGroupDataStore();
        var useCase = new CreateGroupUseCase(dataStore);

        var request = new CreateGroupRequest
        {
            EducationalProgramId = Guid.NewGuid(),
            GroupName = "GRUPO A-ISIC",
            Shift = "VESPERTINO",
            Capacity = 9
        };
        var response = await useCase.ExecuteAsync(differentTenantId, request, correlationId, CancellationToken.None);

        Assert.Equal(differentTenantId, response.TenantId);
        Assert.Equal(differentTenantId, dataStore.AddedGroup?.TenantId);
        Assert.Equal(differentTenantId, dataStore.AddedCreatedEvent?.TenantId);
    }

    [Fact]
    public async Task ExecuteAsync_WhenGroupAlreadyExists_ShouldThrowDuplicateGroupException()
    {
        var dataStore = new FakeGroupDataStore { GroupExistsResult = true };
        var useCase = new CreateGroupUseCase(dataStore);

        var request = new CreateGroupRequest
        {
            EducationalProgramId = Guid.NewGuid(),
            GroupName = "Grupo A-ISIC",
            Shift = "Vespertino",
            Capacity = 9
        };
        await Assert.ThrowsAsync<DuplicateGroupException>(() => useCase.ExecuteAsync(Guid.NewGuid(), request, Guid.NewGuid(), CancellationToken.None));

        Assert.Null(dataStore.AddedGroup);
        Assert.Null(dataStore.AddedCreatedEvent);
    }
}
