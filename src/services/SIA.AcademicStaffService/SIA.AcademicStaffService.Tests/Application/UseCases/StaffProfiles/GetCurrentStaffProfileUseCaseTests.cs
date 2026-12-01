using SIA.AcademicStaffService.Application.Common.Exceptions;
using SIA.AcademicStaffService.Application.UseCases.StaffProfiles;
using SIA.AcademicStaffService.Contracts.Responses.StaffProfiles;
using SIA.AcademicStaffService.Tests.Common.Fakes;

namespace SIA.AcademicStaffService.Tests.Application.UseCases.StaffProfiles;

public sealed class GetCurrentStaffProfileUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WhenProfileExists_ShouldReturnProfile()
    {
        var tenantId = Guid.NewGuid();
        var profile = CreateProfile(Guid.NewGuid());
        var queries = new FakeStaffProfileQueries();
        queries.AddProfile(tenantId, profile);
        var useCase = new GetCurrentStaffProfileUseCase(queries);

        var response = await useCase.ExecuteAsync(tenantId, profile.UserId, CancellationToken.None);

        Assert.Same(profile, response);
        Assert.Equal(1, queries.CallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenProfileDoesNotExist_ShouldThrowNotFound()
    {
        var useCase = new GetCurrentStaffProfileUseCase(new FakeStaffProfileQueries());

        await Assert.ThrowsAsync<StaffProfileNotFoundException>(() => useCase.ExecuteAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WhenProfileBelongsToAnotherTenant_ShouldThrowNotFound()
    {
        var profile = CreateProfile(Guid.NewGuid());
        var queries = new FakeStaffProfileQueries();
        queries.AddProfile(Guid.NewGuid(), profile);
        var useCase = new GetCurrentStaffProfileUseCase(queries);

        await Assert.ThrowsAsync<StaffProfileNotFoundException>(() => useCase.ExecuteAsync(
            Guid.NewGuid(),
            profile.UserId,
            CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyTenantId_ShouldThrowArgumentException()
    {
        var queries = new FakeStaffProfileQueries();
        var useCase = new GetCurrentStaffProfileUseCase(queries);

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            Guid.Empty,
            Guid.NewGuid(),
            CancellationToken.None));

        Assert.Equal(0, queries.CallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyUserId_ShouldThrowArgumentException()
    {
        var queries = new FakeStaffProfileQueries();
        var useCase = new GetCurrentStaffProfileUseCase(queries);

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            Guid.NewGuid(),
            Guid.Empty,
            CancellationToken.None));

        Assert.Equal(0, queries.CallCount);
    }

    private static StaffProfileResponse CreateProfile(Guid userId)
    {
        return new StaffProfileResponse
        {
            UserId = userId,
            PersonId = Guid.NewGuid(),
            TeacherId = Guid.NewGuid(),
            DivisionHeadIds = []
        };
    }
}
