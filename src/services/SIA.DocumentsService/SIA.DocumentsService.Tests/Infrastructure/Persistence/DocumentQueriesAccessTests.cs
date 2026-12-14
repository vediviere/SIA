using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Domain.References;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;
using SIA.DocumentsService.Infrastructure.Persistence.Queries;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Infrastructure.Persistence;

/// <summary>
/// Resolución del alcance con EF (cuenta → persona → docente o Jefe de División) y listado filtrado por alcance,
/// siempre dentro del tenant actual.
/// </summary>
public sealed class DocumentQueriesAccessTests
{
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 8, 5, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetAccessScope_ShouldResolveTeacherAndProgramsOfLinkedPerson()
    {
        var database = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var programId = Guid.NewGuid();

        await using (var setup = CreateContext(database, TenantA))
        {
            setup.PersonAccountReferences.Add(PersonAccountReference.Create(personId, TenantA, userId, isLinked: true, Now));
            setup.TeacherReferences.Add(TeacherReference.Create(teacherId, TenantA, personId, "Base", isActive: true, Now));
            setup.TeacherReferences.Add(TeacherReference.Create(Guid.NewGuid(), TenantA, personId, "Base", isActive: false, Now));
            setup.DivisionHeadReferences.Add(DivisionHeadReference.Create(Guid.NewGuid(), TenantA, programId, personId, isActive: true, Now));
            setup.DivisionHeadReferences.Add(DivisionHeadReference.Create(Guid.NewGuid(), TenantA, Guid.NewGuid(), Guid.NewGuid(), isActive: true, Now));
            await setup.SaveChangesAsync();
        }

        await using var context = CreateContext(database, TenantA);
        var scope = await new DocumentQueries(context).GetAccessScopeAsync(userId, CancellationToken.None);

        Assert.Equal(teacherId, Assert.Single(scope.TeacherIds));
        Assert.Equal(programId, Assert.Single(scope.EducationalProgramIds));
    }

    [Fact]
    public async Task GetAccessScope_WithUnlinkedAccount_ShouldBeEmpty()
    {
        var database = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();
        var personId = Guid.NewGuid();

        await using (var setup = CreateContext(database, TenantA))
        {
            setup.PersonAccountReferences.Add(PersonAccountReference.Create(personId, TenantA, userId, isLinked: false, Now));
            setup.TeacherReferences.Add(TeacherReference.Create(Guid.NewGuid(), TenantA, personId, "Base", isActive: true, Now));
            await setup.SaveChangesAsync();
        }

        await using var context = CreateContext(database, TenantA);
        var scope = await new DocumentQueries(context).GetAccessScopeAsync(userId, CancellationToken.None);

        Assert.True(scope.IsEmpty);
    }

    [Fact]
    public async Task GetAccessScope_WithLinkInAnotherTenant_ShouldBeEmpty()
    {
        var database = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();
        var personId = Guid.NewGuid();

        await using (var setup = CreateContext(database, TenantB))
        {
            setup.PersonAccountReferences.Add(PersonAccountReference.Create(personId, TenantB, userId, isLinked: true, Now));
            setup.TeacherReferences.Add(TeacherReference.Create(Guid.NewGuid(), TenantB, personId, "Base", isActive: true, Now));
            await setup.SaveChangesAsync();
        }

        await using var context = CreateContext(database, TenantA);
        var scope = await new DocumentQueries(context).GetAccessScopeAsync(userId, CancellationToken.None);

        Assert.True(scope.IsEmpty);
    }

    [Fact]
    public async Task List_ShouldReturnOnlyDocumentsInScopeAndTenant()
    {
        var database = Guid.NewGuid().ToString();
        var programId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var letterheadId = Guid.NewGuid();

        var own = CreateDocument(TenantA, DocumentType.AcademicLoadIndividual, new DocumentScope(Guid.NewGuid(), periodId, teacherId), letterheadId);
        var other = CreateDocument(TenantA, DocumentType.AcademicLoadIndividual, new DocumentScope(Guid.NewGuid(), periodId, Guid.NewGuid()), letterheadId);
        var general = CreateDocument(TenantA, DocumentType.AcademicLoadGeneral, new DocumentScope(programId, periodId, null), letterheadId);
        var otherTenant = CreateDocument(TenantB, DocumentType.AcademicLoadIndividual, new DocumentScope(programId, periodId, teacherId), letterheadId);

        await using (var setupA = CreateContext(database, TenantA))
        {
            setupA.Documents.AddRange(own, other, general);
            await setupA.SaveChangesAsync();
        }

        await using (var setupB = CreateContext(database, TenantB))
        {
            setupB.Documents.Add(otherTenant);
            await setupB.SaveChangesAsync();
        }

        await using var context = CreateContext(database, TenantA);
        var queries = new DocumentQueries(context);

        var asTeacher = await queries.ListAsync(new([teacherId], []), null, false, CancellationToken.None);
        var asDivisionHead = await queries.ListAsync(new([], [programId]), periodId, false, CancellationToken.None);

        Assert.Equal(own.Id, Assert.Single(asTeacher).DocumentId);
        Assert.Equal(general.Id, Assert.Single(asDivisionHead).DocumentId);
        Assert.Equal("AcademicLoadGeneral", asDivisionHead[0].DocumentType);
        Assert.Equal("Current", asDivisionHead[0].Status);
    }

    private static Document CreateDocument(Guid tenantId, DocumentType documentType, DocumentScope scope, Guid letterheadId)
    {
        return Document.CreateFirstVersion(tenantId, documentType, "AcademicLoad", Guid.NewGuid(), scope, new DocumentContent("{}", 1, letterheadId), Guid.NewGuid(), Now);
    }

    private static DocumentsDbContext CreateContext(string database, Guid tenantId)
    {
        var options = new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseInMemoryDatabase(database)
            .AddInterceptors(new TenantWriteGuardInterceptor())
            .Options;

        return new DocumentsDbContext(options, new FakeCurrentTenant(tenantId));
    }
}
