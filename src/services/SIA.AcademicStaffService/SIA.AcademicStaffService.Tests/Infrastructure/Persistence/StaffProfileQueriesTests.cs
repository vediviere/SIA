using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;
using SIA.AcademicStaffService.Infrastructure.Persistence.Queries;

namespace SIA.AcademicStaffService.Tests.Infrastructure.Persistence;

public sealed class StaffProfileQueriesTests
{
    [Fact]
    public async Task GetByUserIdAsync_WithActiveProfiles_ShouldReturnAllActiveProfileIds()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var dbContext = CreateContext();
        var person = AddLinkedPerson(dbContext, tenantId, userId);
        var teacher = new Teacher(tenantId, person.Id, "Perfil", "Tiempo completo", 40);
        var coordinator = new Coordinator(tenantId, person.Id);
        var firstDivisionHead = new DivisionHead(tenantId, Guid.NewGuid(), person.Id);
        var secondDivisionHead = new DivisionHead(tenantId, Guid.NewGuid(), person.Id);
        dbContext.AddRange(teacher, coordinator, firstDivisionHead, secondDivisionHead);
        await dbContext.SaveChangesAsync();

        var profile = await new StaffProfileQueries(dbContext).GetByUserIdAsync(tenantId, userId, CancellationToken.None);

        Assert.NotNull(profile);
        Assert.Equal(userId, profile.UserId);
        Assert.Equal(person.Id, profile.PersonId);
        Assert.Equal(teacher.Id, profile.TeacherId);
        Assert.Equal(coordinator.Id, profile.CoordinatorId);
        Assert.Equal(
            new[] { firstDivisionHead.Id, secondDivisionHead.Id }.Order(),
            profile.DivisionHeadIds.Order());
    }

    [Fact]
    public async Task GetByUserIdAsync_WithInactiveProfiles_ShouldExcludeThem()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var dbContext = CreateContext();
        var person = AddLinkedPerson(dbContext, tenantId, userId);
        var teacher = new Teacher(tenantId, person.Id, "Perfil", "Tiempo completo", 40);
        teacher.Deactivate();
        var coordinator = new Coordinator(tenantId, person.Id);
        coordinator.Deactivate();
        var activeDivisionHead = new DivisionHead(tenantId, Guid.NewGuid(), person.Id);
        var inactiveDivisionHead = new DivisionHead(tenantId, Guid.NewGuid(), person.Id);
        inactiveDivisionHead.Deactivate();
        dbContext.AddRange(teacher, coordinator, activeDivisionHead, inactiveDivisionHead);
        await dbContext.SaveChangesAsync();

        var profile = await new StaffProfileQueries(dbContext).GetByUserIdAsync(tenantId, userId, CancellationToken.None);

        Assert.NotNull(profile);
        Assert.Null(profile.TeacherId);
        Assert.Null(profile.CoordinatorId);
        Assert.Equal(activeDivisionHead.Id, Assert.Single(profile.DivisionHeadIds));
    }

    [Fact]
    public async Task GetByUserIdAsync_WhenPersonIsInactive_ShouldReturnNull()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var dbContext = CreateContext();
        var person = AddLinkedPerson(dbContext, tenantId, userId);
        person.Deactivate();
        dbContext.Add(new Teacher(tenantId, person.Id, "Perfil", "Tiempo completo", 40));
        await dbContext.SaveChangesAsync();

        var profile = await new StaffProfileQueries(dbContext).GetByUserIdAsync(tenantId, userId, CancellationToken.None);

        Assert.Null(profile);
    }

    [Fact]
    public async Task GetByUserIdAsync_WhenAccountIsLinkedInAnotherTenant_ShouldReturnNull()
    {
        var userId = Guid.NewGuid();
        await using var dbContext = CreateContext();
        AddLinkedPerson(dbContext, Guid.NewGuid(), userId);
        await dbContext.SaveChangesAsync();

        var profile = await new StaffProfileQueries(dbContext).GetByUserIdAsync(Guid.NewGuid(), userId, CancellationToken.None);

        Assert.Null(profile);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldIgnoreProfilesFromAnotherTenant()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await using var dbContext = CreateContext();
        var person = AddLinkedPerson(dbContext, tenantId, userId);
        dbContext.Add(new Teacher(Guid.NewGuid(), person.Id, "Perfil", "Tiempo completo", 40));
        await dbContext.SaveChangesAsync();

        var profile = await new StaffProfileQueries(dbContext).GetByUserIdAsync(tenantId, userId, CancellationToken.None);

        Assert.NotNull(profile);
        Assert.Null(profile.TeacherId);
    }

    private static AcademicStaffDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AcademicStaffDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AcademicStaffDbContext(options);
    }

    private static Person AddLinkedPerson(AcademicStaffDbContext dbContext, Guid tenantId, Guid userId)
    {
        var person = new Person(
            tenantId,
            $"EMP-{Guid.NewGuid():N}"[..20],
            "Ana",
            "García",
            "López",
            "Maestría",
            "ana@example.com",
            "7821234567");
        person.LinkUser(userId);
        dbContext.Persons.Add(person);

        return person;
    }
}
