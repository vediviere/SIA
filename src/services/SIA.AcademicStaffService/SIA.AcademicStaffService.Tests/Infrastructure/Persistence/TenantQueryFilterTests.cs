using Microsoft.EntityFrameworkCore;
using SIA.AcademicStaffService.Domain.Entities;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;
using SIA.AcademicStaffService.Infrastructure.Persistence.DataStores;
using SIA.AcademicStaffService.Tests.Common.Fakes;
using SIA.BuildingBlocks.Infrastructure.Tenancy;

namespace SIA.AcademicStaffService.Tests.Infrastructure.Persistence;

/// <summary>
/// Piloto del filtro global de tenant (ADR-03, SIA-135): consultas sin Where explícito, sin tenant,
/// escrituras de otro tenant y excepciones documentadas.
/// </summary>
public sealed class TenantQueryFilterTests
{
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();

    [Fact]
    public async Task Query_WithoutExplicitTenantWhere_ShouldReturnOnlyCurrentTenantRows()
    {
        var database = await SeedTwoTenantsAsync();

        await using var dbContext = CreateContext(database, TenantA);

        var persons = await dbContext.Persons.ToListAsync();
        var teachers = await dbContext.Teachers.ToListAsync();

        Assert.All(persons, person => Assert.Equal(TenantA, person.TenantId));
        Assert.Single(persons);
        Assert.All(teachers, teacher => Assert.Equal(TenantA, teacher.TenantId));
        Assert.Single(teachers);
    }

    [Fact]
    public async Task Query_ById_FromAnotherTenant_ShouldReturnNothing()
    {
        var database = await SeedTwoTenantsAsync();
        Guid personOfTenantB;

        await using (var tenantBContext = CreateContext(database, TenantB))
        {
            personOfTenantB = (await tenantBContext.Persons.SingleAsync()).Id;
        }

        await using var dbContext = CreateContext(database, TenantA);

        var person = await dbContext.Persons.FirstOrDefaultAsync(candidate => candidate.Id == personOfTenantB);

        Assert.Null(person);
    }

    [Fact]
    public async Task Query_WithoutCurrentTenant_ShouldReturnNothing()
    {
        var database = await SeedTwoTenantsAsync();

        await using var dbContext = CreateContext(database, tenantId: null);

        Assert.Empty(await dbContext.Persons.ToListAsync());
        Assert.Empty(await dbContext.Teachers.ToListAsync());
    }

    [Fact]
    public async Task Query_IgnoringTenantFilter_ShouldReturnAllTenants()
    {
        var database = await SeedTwoTenantsAsync();

        await using var dbContext = CreateContext(database, TenantA);

        var persons = await dbContext.Persons
            .IgnoreQueryFilters([TenantQueryFilterExtensions.FilterName])
            .ToListAsync();

        Assert.Equal(2, persons.Count);
    }

    [Fact]
    public async Task Save_EntityOfAnotherTenant_ShouldBeRejectedWithoutSavingAnything()
    {
        var database = Guid.NewGuid().ToString();

        await using (var dbContext = CreateContext(database, TenantA))
        {
            dbContext.Persons.Add(CreatePerson(TenantA, "EMP-A-2"));
            dbContext.Persons.Add(CreatePerson(TenantB, "EMP-B-2"));

            await Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync());
        }

        await using var verification = CreateContext(database, TenantA);
        Assert.Empty(await verification.Persons.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Save_WithoutCurrentTenant_ShouldBeRejected()
    {
        await using var dbContext = CreateContext(Guid.NewGuid().ToString(), tenantId: null);
        dbContext.Persons.Add(CreatePerson(TenantA, "EMP-A-3"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task EmployeeNumberExistsAsync_ShouldStillCheckAcrossTenants()
    {
        var database = await SeedTwoTenantsAsync();

        await using var dbContext = CreateContext(database, TenantA);
        var dataStore = new PersonDataStore(dbContext);

        Assert.True(await dataStore.EmployeeNumberExistsAsync("EMP-B-1", CancellationToken.None));
    }

    private static async Task<string> SeedTwoTenantsAsync()
    {
        var database = Guid.NewGuid().ToString();

        await SeedTenantAsync(database, TenantA, "EMP-A-1");
        await SeedTenantAsync(database, TenantB, "EMP-B-1");

        return database;
    }

    private static async Task SeedTenantAsync(string database, Guid tenantId, string employeeNumber)
    {
        await using var dbContext = CreateContext(database, tenantId);
        var person = CreatePerson(tenantId, employeeNumber);

        dbContext.Persons.Add(person);
        dbContext.Teachers.Add(new Teacher(tenantId, person.Id, "Perfil", "Tiempo completo", 40));
        await dbContext.SaveChangesAsync();
    }

    private static AcademicStaffDbContext CreateContext(string database, Guid? tenantId)
    {
        var options = new DbContextOptionsBuilder<AcademicStaffDbContext>()
            .UseInMemoryDatabase(database)
            .AddInterceptors(new TenantWriteGuardInterceptor())
            .Options;

        return new AcademicStaffDbContext(options, new FakeCurrentTenant(tenantId));
    }

    private static Person CreatePerson(Guid tenantId, string employeeNumber)
    {
        return new Person(tenantId, employeeNumber, "Ana", "García", "López", "Maestría", "ana@example.com", "7821234567");
    }
}
