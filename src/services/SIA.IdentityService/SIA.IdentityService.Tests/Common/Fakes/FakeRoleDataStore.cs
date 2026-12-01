using SIA.IdentityService.Application.Interfaces.DataStores;
using SIA.IdentityService.Domain.Entities;

namespace SIA.IdentityService.Tests.Common.Fakes;

public sealed class FakeRoleDataStore : IRoleDataStore
{
    public List<Role> ActiveRoles { get; } = [];

    public Task<Role?> GetRoleByCodeAsync(string code, CancellationToken cancellationToken)
        => Task.FromResult(ActiveRoles.FirstOrDefault(role => role.Code == code));

    public Task<IReadOnlyList<Role>> GetActiveRolesAsync(Guid userId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<Role>>(ActiveRoles);
}
