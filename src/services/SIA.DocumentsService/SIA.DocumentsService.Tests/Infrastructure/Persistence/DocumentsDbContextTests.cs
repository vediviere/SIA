using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;
using SIA.DocumentsService.Tests.Common;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Infrastructure.Persistence;

public sealed class DocumentsDbContextTests
{
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DocumentContent Content = new("{\"schemaVersion\":1}", 1, Guid.NewGuid());

    [Fact]
    public async Task Documents_ShouldBeFilteredByCurrentTenant()
    {
        var database = Guid.NewGuid().ToString();
        await SeedAsync(database, TenantA);
        await SeedAsync(database, TenantB);

        await using var dbContext = CreateContext(database, TenantA);

        var document = Assert.Single(await dbContext.Documents.ToListAsync());
        Assert.Equal(TenantA, document.TenantId);
    }

    [Fact]
    public async Task Documents_WithoutCurrentTenant_ShouldReturnNothing()
    {
        var database = Guid.NewGuid().ToString();
        await SeedAsync(database, TenantA);

        await using var dbContext = CreateContext(database, tenantId: null);

        Assert.Empty(await dbContext.Documents.ToListAsync());
    }

    [Fact]
    public async Task SaveChanges_DocumentOfAnotherTenant_ShouldBeRejected()
    {
        await using var dbContext = CreateContext(Guid.NewGuid().ToString(), TenantA);
        dbContext.Documents.Add(CreateDocument(TenantB));

        await Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task NextVersion_ShouldKeepPreviousVersionAsHistory()
    {
        var database = Guid.NewGuid().ToString();
        var first = CreateDocument(TenantA);

        await using (var dbContext = CreateContext(database, TenantA))
        {
            dbContext.Documents.Add(first);
            dbContext.Documents.Add(first.CreateNextVersion(Content, Guid.NewGuid(), Now.AddDays(1)));
            await dbContext.SaveChangesAsync();
        }

        await using var verification = CreateContext(database, TenantA);
        var versions = await verification.Documents.OrderBy(document => document.Version).ToListAsync();

        Assert.Equal(2, versions.Count);
        Assert.Equal(DocumentStatus.Superseded, versions[0].Status);
        Assert.Equal(DocumentStatus.Current, versions[1].Status);
    }

    [Fact]
    public void Model_ShouldHaveUniqueVersionPerSourceAndStoreEnumsAsText()
    {
        var options = new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Trusted_Connection=True;")
            .Options;

        using var dbContext = new DocumentsDbContext(options, new FakeCurrentTenant(TenantA));
        var documentType = dbContext.Model.FindEntityType(typeof(Document))!;

        var uniqueIndex = Assert.Single(documentType.GetIndexes(), index => index.IsUnique);
        Assert.Equal(
            [nameof(Document.TenantId), nameof(Document.DocumentType), nameof(Document.SourceType), nameof(Document.SourceId), nameof(Document.Version)],
            uniqueIndex.Properties.Select(property => property.Name));

        Assert.Equal(typeof(string), documentType.FindProperty(nameof(Document.DocumentType))!.GetProviderClrType());
        Assert.Equal(typeof(string), documentType.FindProperty(nameof(Document.Status))!.GetProviderClrType());
    }

    private static async Task SeedAsync(string database, Guid tenantId)
    {
        await using var dbContext = CreateContext(database, tenantId);
        dbContext.Documents.Add(CreateDocument(tenantId));
        await dbContext.SaveChangesAsync();
    }

    private static DocumentsDbContext CreateContext(string database, Guid? tenantId)
    {
        var options = new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseInMemoryDatabase(database)
            .AddInterceptors(new TenantWriteGuardInterceptor())
            .Options;

        return new DocumentsDbContext(options, new FakeCurrentTenant(tenantId));
    }

    private static Document CreateDocument(Guid tenantId)
    {
        return Document.CreateFirstVersion(tenantId, DocumentType.AcademicLoadIndividual, "AcademicLoad", Guid.NewGuid(), SampleDocumentData.ScopeFor(DocumentType.AcademicLoadIndividual), Content, Guid.NewGuid(), Now);
    }
}
