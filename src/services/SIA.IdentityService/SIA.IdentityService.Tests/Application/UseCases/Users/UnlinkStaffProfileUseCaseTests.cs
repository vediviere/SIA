using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.UseCases.Users;
using SIA.IdentityService.Domain.Entities;
using SIA.IdentityService.Tests.Common.Fakes;

namespace SIA.IdentityService.Tests.Application.UseCases.Users;

public sealed class UnlinkStaffProfileUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithAccountInTenant_ShouldUnlink()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        var client = new FakeAcademicStaffClient();
        var useCase = new UnlinkStaffProfileUseCase(new FakeUserDataStore(user), client);
        var personId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        await useCase.ExecuteAsync(user.Id, personId, user.TenantId, correlationId, CancellationToken.None);

        Assert.Equal(1, client.UnlinkCallCount);
        Assert.Equal(personId, client.LastPersonId);
        Assert.Equal(user.Id, client.LastUserId);
        Assert.Equal(correlationId, client.LastCorrelationId);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAccountIsInactive_ShouldStillUnlink()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        user.Deactivate();
        var client = new FakeAcademicStaffClient();
        var useCase = new UnlinkStaffProfileUseCase(new FakeUserDataStore(user), client);

        await useCase.ExecuteAsync(user.Id, Guid.NewGuid(), user.TenantId, Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(1, client.UnlinkCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserBelongsToAnotherTenant_ShouldThrowNotFoundWithoutCallingAcademicStaff()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        var client = new FakeAcademicStaffClient();
        var useCase = new UnlinkStaffProfileUseCase(new FakeUserDataStore(user), client);

        await Assert.ThrowsAsync<UserNotFoundException>(() => useCase.ExecuteAsync(
            user.Id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            CancellationToken.None));

        Assert.Equal(0, client.UnlinkCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyPersonId_ShouldThrowArgumentException()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        var useCase = new UnlinkStaffProfileUseCase(new FakeUserDataStore(user), new FakeAcademicStaffClient());

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            user.Id,
            Guid.Empty,
            user.TenantId,
            Guid.NewGuid(),
            CancellationToken.None));
    }
}
