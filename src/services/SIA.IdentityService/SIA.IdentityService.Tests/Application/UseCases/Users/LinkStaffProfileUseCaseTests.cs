using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.UseCases.Users;
using SIA.IdentityService.Contracts.Enums;
using SIA.IdentityService.Contracts.Requests.Users;
using SIA.IdentityService.Domain.Entities;
using SIA.IdentityService.Tests.Common.Fakes;

namespace SIA.IdentityService.Tests.Application.UseCases.Users;

public sealed class LinkStaffProfileUseCaseTests
{
    [Theory]
    [InlineData(RoleCode.Teacher)]
    [InlineData(RoleCode.Coordinator)]
    [InlineData(RoleCode.DivisionHead)]
    public async Task ExecuteAsync_WithActiveStaffAccount_ShouldLinkSendingAccountEmail(RoleCode roleCode)
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        var client = new FakeAcademicStaffClient();
        var useCase = CreateUseCase(user, client, roleCode);
        var personId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var response = await useCase.ExecuteAsync(
            user.Id,
            new LinkStaffProfileRequest { PersonId = personId },
            user.TenantId,
            correlationId,
            CancellationToken.None);

        Assert.True(response.Linked);
        Assert.Equal(1, client.LinkCallCount);
        Assert.Equal(personId, client.LastPersonId);
        Assert.Equal(user.Id, client.LastUserId);
        Assert.Equal(user.Email, client.LastEmail);
        Assert.Equal(correlationId, client.LastCorrelationId);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserBelongsToAnotherTenant_ShouldThrowNotFoundWithoutCallingAcademicStaff()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        var client = new FakeAcademicStaffClient();
        var useCase = CreateUseCase(user, client, RoleCode.Teacher);

        await Assert.ThrowsAsync<UserNotFoundException>(() => ExecuteAsync(useCase, user.Id, Guid.NewGuid()));

        Assert.Equal(0, client.LinkCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserDoesNotExist_ShouldThrowNotFoundWithoutCallingAcademicStaff()
    {
        var client = new FakeAcademicStaffClient();
        var useCase = new LinkStaffProfileUseCase(new FakeUserDataStore(), new FakeRoleDataStore(), client);

        await Assert.ThrowsAsync<UserNotFoundException>(() => ExecuteAsync(useCase, Guid.NewGuid(), Guid.NewGuid()));

        Assert.Equal(0, client.LinkCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAccountIsLocked_ShouldThrowConflictWithoutCallingAcademicStaff()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        user.Lock();
        var client = new FakeAcademicStaffClient();
        var useCase = CreateUseCase(user, client, RoleCode.Teacher);

        await Assert.ThrowsAsync<StaffLinkAccountNotActiveException>(() => ExecuteAsync(useCase, user.Id, user.TenantId));

        Assert.Equal(0, client.LinkCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAccountIsInactive_ShouldThrowConflictWithoutCallingAcademicStaff()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        user.Deactivate();
        var client = new FakeAcademicStaffClient();
        var useCase = CreateUseCase(user, client, RoleCode.Teacher);

        await Assert.ThrowsAsync<StaffLinkAccountNotActiveException>(() => ExecuteAsync(useCase, user.Id, user.TenantId));

        Assert.Equal(0, client.LinkCallCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(RoleCode.Student)]
    public async Task ExecuteAsync_WhenAccountHasNoStaffRole_ShouldThrowConflictWithoutCallingAcademicStaff(RoleCode? roleCode)
    {
        var user = new User(Guid.NewGuid(), "persona@institucion.edu.mx", "hash");
        var client = new FakeAcademicStaffClient();
        var useCase = CreateUseCase(user, client, roleCode);

        await Assert.ThrowsAsync<StaffRoleRequiredException>(() => ExecuteAsync(useCase, user.Id, user.TenantId));

        Assert.Equal(0, client.LinkCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WithEmptyPersonId_ShouldThrowArgumentException()
    {
        var user = new User(Guid.NewGuid(), "docente@institucion.edu.mx", "hash");
        var useCase = CreateUseCase(user, new FakeAcademicStaffClient(), RoleCode.Teacher);

        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            user.Id,
            new LinkStaffProfileRequest { PersonId = Guid.Empty },
            user.TenantId,
            Guid.NewGuid(),
            CancellationToken.None));
    }

    private static LinkStaffProfileUseCase CreateUseCase(User user, FakeAcademicStaffClient client, RoleCode? roleCode)
    {
        var roleDataStore = new FakeRoleDataStore();

        if (roleCode is not null)
        {
            roleDataStore.ActiveRoles.Add(new Role(roleCode.Value.ToString(), "Rol"));
        }

        return new LinkStaffProfileUseCase(new FakeUserDataStore(user), roleDataStore, client);
    }

    private static Task ExecuteAsync(LinkStaffProfileUseCase useCase, Guid userId, Guid tenantId)
    {
        return useCase.ExecuteAsync(
            userId,
            new LinkStaffProfileRequest { PersonId = Guid.NewGuid() },
            tenantId,
            Guid.NewGuid(),
            CancellationToken.None);
    }
}
