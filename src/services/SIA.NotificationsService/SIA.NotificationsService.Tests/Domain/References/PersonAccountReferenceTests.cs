using SIA.NotificationsService.Domain.References;

namespace SIA.NotificationsService.Tests.Domain.References;

public sealed class PersonAccountReferenceTests
{
    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_WithActiveReference_ShouldInitializeState()
    {
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var reference = new PersonAccountReference(tenantId, personId, userId, true, Earlier);

        Assert.Equal(tenantId, reference.TenantId);
        Assert.Equal(personId, reference.PersonId);
        Assert.Equal(userId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Earlier, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public void Constructor_WithInactiveReference_ShouldInitializeState()
    {
        var reference = new PersonAccountReference(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, Earlier);

        Assert.False(reference.IsActive);
        Assert.Equal(Earlier, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public void Constructor_WithEmptyTenantId_ShouldThrowArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new PersonAccountReference(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), true, Earlier));

        Assert.Equal("tenantId", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithEmptyPersonId_ShouldThrowArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new PersonAccountReference(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), true, Earlier));

        Assert.Equal("personId", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithEmptyUserId_ShouldThrowArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new PersonAccountReference(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, true, Earlier));

        Assert.Equal("userId", exception.ParamName);
    }

    [Fact]
    public void Apply_WithNewerEvent_ShouldUpdateReference()
    {
        var originalUserId = Guid.NewGuid();
        var newUserId = Guid.NewGuid();
        var reference = CreateReference(originalUserId, isActive: false);

        var applied = reference.Apply(newUserId, isActive: true, Later);

        Assert.True(applied);
        Assert.Equal(newUserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public void Apply_WithOlderEvent_ShouldLeaveReferenceUnchanged()
    {
        var userId = Guid.NewGuid();
        var reference = CreateReference(userId);

        var applied = reference.Apply(Guid.NewGuid(), isActive: false, Earlier);

        Assert.False(applied);
        Assert.Equal(userId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public void Apply_WithEqualTimestamp_ShouldApplyEvent()
    {
        var newUserId = Guid.NewGuid();
        var reference = CreateReference(Guid.NewGuid());

        var applied = reference.Apply(newUserId, isActive: false, Later);

        Assert.True(applied);
        Assert.Equal(newUserId, reference.UserId);
        Assert.False(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public void Apply_WithUnlinkedEvent_ShouldRetainUserIdAndDeactivateReference()
    {
        var userId = Guid.NewGuid();
        var reference = CreateReference(userId);

        var applied = reference.Apply(userId, isActive: false, Later);

        Assert.True(applied);
        Assert.Equal(userId, reference.UserId);
        Assert.False(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
    }

    [Fact]
    public void Apply_WithRelinkedEvent_ShouldReactivateWithNewUserId()
    {
        var newUserId = Guid.NewGuid();
        var reference = CreateReference(Guid.NewGuid(), isActive: false);

        var applied = reference.Apply(newUserId, isActive: true, Later);

        Assert.True(applied);
        Assert.Equal(newUserId, reference.UserId);
        Assert.True(reference.IsActive);
        Assert.Equal(Later, reference.SourceOccurredAtUtc);
    }

    private static PersonAccountReference CreateReference(Guid userId, bool isActive = true) =>
        new(Guid.NewGuid(), Guid.NewGuid(), userId, isActive, Later);
}
