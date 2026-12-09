using SIA.AcademicStaffService.Domain.Entities;

namespace SIA.AcademicStaffService.Tests.Domain;

public sealed class PersonTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateActivePerson()
    {
        var tenantId = Guid.NewGuid();

        var person = new Person(
            tenantId,
            " EMP-0001 ",
            " Ana ",
            " García ",
            " López ",
            " Maestría ",
            " ana.garcia@example.com ",
            " 7821234567 ");

        Assert.NotEqual(Guid.Empty, person.Id);
        Assert.Equal(tenantId, person.TenantId);
        Assert.Null(person.UserId);
        Assert.Equal("EMP-0001", person.EmployeeNumber);
        Assert.Equal("Ana", person.FirstName);
        Assert.Equal("García", person.PaternalLastName);
        Assert.Equal("López", person.MaternalLastName);
        Assert.Equal("Maestría", person.AcademicDegree);
        Assert.Equal("ana.garcia@example.com", person.Email);
        Assert.Equal("7821234567", person.Phone);
        Assert.True(person.Status);
        Assert.Null(person.UpdatedAtUtc);
    }

    [Fact]
    public void Constructor_WithEmptyTenantId_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.Empty, "EMP-0001", "Ana", "García", "López", "Maestría", "ana@example.com", "7821234567"));
    }

    [Fact]
    public void Constructor_WithEmptyEmployeeNumber_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.NewGuid(), "", "Ana", "García", "López", "Maestría", "ana@example.com", "7821234567"));
    }

    [Fact]
    public void Constructor_WithEmptyFirstName_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.NewGuid(), "EMP-0001", "", "García", "López", "Maestría", "ana@example.com", "7821234567"));
    }

    [Fact]
    public void Constructor_WithEmptyPaternalLastName_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.NewGuid(), "EMP-0001", "Ana", "", "López", "Maestría", "ana@example.com", "7821234567"));
    }

    [Fact]
    public void Constructor_WithEmptyMaternalLastName_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.NewGuid(), "EMP-0001", "Ana", "García", "", "Maestría", "ana@example.com", "7821234567"));
    }

    [Fact]
    public void Constructor_WithEmptyAcademicDegree_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.NewGuid(), "EMP-0001", "Ana", "García", "López", "", "ana@example.com", "7821234567"));
    }

    [Fact]
    public void Constructor_WithEmptyEmail_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.NewGuid(), "EMP-0001", "Ana", "García", "López", "Maestría", "", "7821234567"));
    }

    [Fact]
    public void Constructor_WithEmptyPhone_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Person(
            Guid.NewGuid(), "EMP-0001", "Ana", "García", "López", "Maestría", "ana@example.com", ""));
    }

    [Fact]
    public void LinkUser_WithValidUserId_ShouldLinkUser()
    {
        var person = CreateValidPerson();
        var userId = Guid.NewGuid();

        var changed = person.LinkUser(userId);

        Assert.True(changed);
        Assert.Equal(userId, person.UserId);
        Assert.NotNull(person.UpdatedAtUtc);
    }

    [Fact]
    public void LinkUser_WithEmptyUserId_ShouldThrowArgumentException()
    {
        var person = CreateValidPerson();

        Assert.Throws<ArgumentException>(() => person.LinkUser(Guid.Empty));
    }

    [Fact]
    public void LinkUser_WithSameUserId_ShouldBeIdempotent()
    {
        var person = CreateValidPerson();
        var userId = Guid.NewGuid();

        person.LinkUser(userId);
        var updatedAtUtc = person.UpdatedAtUtc;

        var changed = person.LinkUser(userId);

        Assert.False(changed);
        Assert.Equal(userId, person.UserId);
        Assert.Equal(updatedAtUtc, person.UpdatedAtUtc);
    }

    [Fact]
    public void LinkUser_WithDifferentUserId_ShouldThrowInvalidOperationException()
    {
        var person = CreateValidPerson();
        var originalUserId = Guid.NewGuid();

        person.LinkUser(originalUserId);

        var exception = Assert.Throws<InvalidOperationException>(() => person.LinkUser(Guid.NewGuid()));

        Assert.Equal("La persona ya está vinculada con otra cuenta.", exception.Message);
        Assert.Equal(originalUserId, person.UserId);
    }

    [Fact]
    public void UnlinkUser_WithLinkedUser_ShouldRemoveLink()
    {
        var person = CreateValidPerson();
        var userId = Guid.NewGuid();
        person.LinkUser(userId);

        var changed = person.UnlinkUser(userId);

        Assert.True(changed);
        Assert.Null(person.UserId);
        Assert.NotNull(person.UpdatedAtUtc);
    }

    [Fact]
    public void UnlinkUser_WithoutLink_ShouldReturnFalse()
    {
        var person = CreateValidPerson();

        Assert.False(person.UnlinkUser(Guid.NewGuid()));
        Assert.Null(person.UpdatedAtUtc);
    }

    [Fact]
    public void UnlinkUser_WithAnotherUser_ShouldThrowAndKeepLink()
    {
        var person = CreateValidPerson();
        var userId = Guid.NewGuid();
        person.LinkUser(userId);

        Assert.Throws<InvalidOperationException>(() => person.UnlinkUser(Guid.NewGuid()));
        Assert.Equal(userId, person.UserId);
    }

    [Fact]
    public void UnlinkUser_WithEmptyUserId_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => CreateValidPerson().UnlinkUser(Guid.Empty));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("otra@example.com", false)]
    public void EmailMatches_WithMissingOrDifferentEmail_ShouldReturnFalse(string? email, bool expected)
    {
        Assert.Equal(expected, CreateValidPerson().EmailMatches(email));
    }

    [Fact]
    public void EmailMatches_ShouldIgnoreCaseAndSurroundingSpaces()
    {
        var person = CreateValidPerson();

        Assert.True(person.EmailMatches($"  {person.Email.ToUpperInvariant()}  "));
    }

    [Fact]
    public void Update_WithValidData_ShouldUpdateFields()
    {
        var person = CreateValidPerson();

        person.Update("Ana María", "García", "López", "Doctorado", "nueva@example.com", "7820000000");

        Assert.Equal("Ana María", person.FirstName);
        Assert.Equal("Doctorado", person.AcademicDegree);
        Assert.Equal("nueva@example.com", person.Email);
        Assert.NotNull(person.UpdatedAtUtc);
    }

    [Fact]
    public void Update_WithEmptyFirstName_ShouldThrowArgumentException()
    {
        var person = CreateValidPerson();

        Assert.Throws<ArgumentException>(() => person.Update("", "García", "López", "Doctorado", "nueva@example.com", "7820000000"));
    }

    [Fact]
    public void Deactivate_ShouldSetStatusFalse()
    {
        var person = CreateValidPerson();

        person.Deactivate();

        Assert.False(person.Status);
        Assert.NotNull(person.UpdatedAtUtc);
    }

    [Fact]
    public void Activate_ShouldSetStatusTrue()
    {
        var person = CreateValidPerson();
        person.Deactivate();

        person.Activate();

        Assert.True(person.Status);
        Assert.NotNull(person.UpdatedAtUtc);
    }

    private static Person CreateValidPerson()
    {
        return new Person(
            Guid.NewGuid(), "EMP-0001", "Ana", "García", "López", "Maestría", "ana@example.com", "7821234567");
    }
}