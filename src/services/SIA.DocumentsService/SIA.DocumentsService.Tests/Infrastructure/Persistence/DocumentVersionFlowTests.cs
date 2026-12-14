using System.Text;
using Microsoft.EntityFrameworkCore;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.DocumentsService.Application.UseCases.Documents;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Infrastructure.Documents;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;
using SIA.DocumentsService.Infrastructure.Persistence.DataStores;
using SIA.DocumentsService.Infrastructure.Persistence.Queries;
using SIA.DocumentsService.Tests.Common;
using SIA.DocumentsService.Tests.Common.Fakes;

namespace SIA.DocumentsService.Tests.Infrastructure.Persistence;

/// <summary>
/// Flujo completo con EF: registrar la versión con su foto y regenerar el PDF real solo con lo guardado.
/// </summary>
public sealed class DocumentVersionFlowTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 8, 5, 15, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task RegisterThenRender_ShouldRegeneratePdfFromStoredSnapshot()
    {
        var database = Guid.NewGuid().ToString();

        await using (var setup = CreateContext(database, TenantId))
        {
            setup.Letterheads.Add(Letterhead.Create(TenantId, new DateOnly(2026, 8, 1), "Instituto", "CDMX", TestImages.Png, null, Guid.NewGuid(), Clock.GetUtcNow().UtcDateTime));
            await setup.SaveChangesAsync();
        }

        RegisteredDocumentDto registered;
        await using (var context = CreateContext(database, TenantId))
        {
            var useCase = new RegisterAcademicLoadDocumentUseCase(
                new DocumentDataStore(context),
                new LetterheadQueries(context),
                new DocumentDataJsonSerializer(),
                new MigraDocAcademicLoadRenderer(),
                Clock);

            registered = await useCase.ExecuteAsync(
                new RegisterAcademicLoadDocumentCommand(TenantId, "AcademicLoad", Guid.NewGuid(), SampleDocumentData.ScopeFor(DocumentType.AcademicLoadIndividual), SampleDocumentData.Individual(), Guid.NewGuid()),
                CancellationToken.None);
        }

        await using var renderContext = CreateContext(database, TenantId);
        var rendered = await new RenderDocumentUseCase(
                new DocumentQueries(renderContext),
                new LetterheadQueries(renderContext),
                new DocumentDataJsonSerializer(),
                new MigraDocAcademicLoadRenderer())
            .ExecuteAsync(registered.DocumentId, CancellationToken.None);

        Assert.Equal("%PDF", Encoding.ASCII.GetString(rendered.Content, 0, 4));
        Assert.Equal("oficio-carga-academica-individual-v1.pdf", rendered.FileName);
    }

    [Fact]
    public async Task DocumentOfAnotherTenant_ShouldNotBeRendered()
    {
        var database = Guid.NewGuid().ToString();
        var otherTenant = Guid.NewGuid();
        var document = Document.CreateFirstVersion(otherTenant, SIA.DocumentsService.Domain.Enums.DocumentType.AcademicLoadIndividual, "AcademicLoad", Guid.NewGuid(), SampleDocumentData.ScopeFor(SIA.DocumentsService.Domain.Enums.DocumentType.AcademicLoadIndividual), new DocumentContent("{}", 1, Guid.NewGuid()), Guid.NewGuid(), Clock.GetUtcNow().UtcDateTime);

        await using (var setup = CreateContext(database, otherTenant))
        {
            setup.Documents.Add(document);
            await setup.SaveChangesAsync();
        }

        await using var context = CreateContext(database, TenantId);
        var useCase = new RenderDocumentUseCase(new DocumentQueries(context), new LetterheadQueries(context), new DocumentDataJsonSerializer(), new MigraDocAcademicLoadRenderer());

        await Assert.ThrowsAsync<SIA.DocumentsService.Application.Common.Exceptions.DocumentNotFoundException>(() =>
            useCase.ExecuteAsync(document.Id, CancellationToken.None));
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
