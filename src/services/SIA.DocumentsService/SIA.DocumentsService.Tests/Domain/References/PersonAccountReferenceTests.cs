using SIA.DocumentsService.Domain.References;

namespace SIA.DocumentsService.Tests.Domain.References;

public sealed class PersonAccountReferenceTests
{
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WithLink_ShouldBeActive()
    {
        var personId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var account = PersonAccountReference.Create(personId, tenantId, userId, isLinked: true, Earlier);

        Assert.Equal(personId, account.Id);
        Assert.Equal(tenantId, account.TenantId);
        Assert.Equal(userId, account.UserId);
        Assert.True(account.IsActive);
    }

    [Fact]
    public void Apply_Unlink_ShouldDeactivate()
    {
        var account = PersonAccountReference.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), isLinked: true, Earlier);

        var applied = account.Apply(account.UserId, isLinked: false, Later);

        Assert.True(applied);
        Assert.False(account.IsActive);
        Assert.Equal(Later, account.SourceOccurredAtUtc);
    }

    [Fact]
    public void Apply_OlderEvent_ShouldBeIgnored()
    {
        var userId = Guid.NewGuid();
        var account = PersonAccountReference.Create(Guid.NewGuid(), Guid.NewGuid(), userId, isLinked: false, Later);

        var applied = account.Apply(Guid.NewGuid(), isLinked: true, Earlier);

        Assert.False(applied);
        Assert.False(account.IsActive);
        Assert.Equal(userId, account.UserId);
    }

    [Fact]
    public void Create_WithEmptyUser_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            PersonAccountReference.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, isLinked: true, Earlier));
    }
}
