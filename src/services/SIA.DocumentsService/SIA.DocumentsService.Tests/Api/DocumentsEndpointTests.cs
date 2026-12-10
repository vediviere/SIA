using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using SIA.DocumentsService.Contracts.Responses.Documents;
using SIA.DocumentsService.Domain.Entities;
using SIA.DocumentsService.Domain.Enums;
using SIA.DocumentsService.Domain.References;
using SIA.DocumentsService.Infrastructure.Documents;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Api;

/// <summary>
/// Endpoints de oficios: autorización por rol, alcance resuelto con la cuenta del token, 404 para documentos
/// ajenos y aislamiento por tenant (PLAN-09, sección 7).
/// </summary>
public sealed class DocumentsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";

    // Llave exclusiva de pruebas; no corresponde a ningún entorno.
    private static readonly string SigningKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("llave-de-prueba-documents-1234567890"));
    private static readonly DateTime Now = new(2026, 8, 5, 15, 0, 0, DateTimeKind.Utc);

    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _database = Guid.NewGuid().ToString();

    public DocumentsEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Token:Issuer", Issuer);
            builder.UseSetting("Token:Audience", Audience);
            builder.UseSetting("Token:SigningKey", SigningKey);
            builder.UseSetting("RabbitMq:Username", "test");
            builder.UseSetting("RabbitMq:Password", "test");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<DocumentsDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<DocumentsDbContext>>();
                services.AddDbContext<DocumentsDbContext>(options => options.UseInMemoryDatabase(_database));
            });
        });
    }

    [Fact]
    public async Task GetAll_WithoutToken_ShouldReturnUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync("/api/documents");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithAdministratorRole_ShouldReturnForbidden()
    {
        var response = await CreateClient(Guid.NewGuid(), Guid.NewGuid(), "Administrator").GetAsync("/api/documents");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_ShouldListAndDownloadOwnDocument_AndGetNotFoundForAnother()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var seeded = await SeedAsync(tenantId, userId);
        var client = CreateClient(tenantId, userId, "Teacher");
        var correlationId = Guid.NewGuid();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/documents");
        request.Headers.Add("X-Correlation-Id", correlationId.ToString());
        var listResponse = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Equal(correlationId.ToString(), listResponse.Headers.GetValues("X-Correlation-Id").Single());
        var list = await listResponse.Content.ReadFromJsonAsync<List<DocumentResponse>>();
        Assert.Equal(seeded.OwnDocumentId, Assert.Single(list!).DocumentId);

        var pdf = await client.GetAsync($"/api/documents/{seeded.OwnDocumentId}/pdf");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        Assert.Equal("%PDF", Encoding.ASCII.GetString((await pdf.Content.ReadAsByteArrayAsync())[..4]));

        var foreign = await client.GetAsync($"/api/documents/{seeded.OtherDocumentId}/pdf");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
    }

    [Fact]
    public async Task DocumentOfAnotherTenant_ShouldNotBeVisible()
    {
        var userId = Guid.NewGuid();
        var seeded = await SeedAsync(Guid.NewGuid(), userId);
        var client = CreateClient(Guid.NewGuid(), userId, "Teacher");

        var list = await client.GetFromJsonAsync<List<DocumentResponse>>("/api/documents");
        var pdf = await client.GetAsync($"/api/documents/{seeded.OwnDocumentId}/pdf");

        Assert.Empty(list!);
        Assert.Equal(HttpStatusCode.NotFound, pdf.StatusCode);
    }

    private async Task<(Guid OwnDocumentId, Guid OtherDocumentId)> SeedAsync(Guid tenantId, Guid userId)
    {
        var personId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var serializer = new DocumentDataJsonSerializer();
        var letterhead = Letterhead.Create(tenantId, new DateOnly(2026, 8, 1), "Instituto", "CDMX", TestImages.Png, null, Guid.NewGuid(), Now);

        Document CreateDocument(Guid ownerTeacherId)
        {
            return Document.CreateFirstVersion(
                tenantId,
                DocumentType.AcademicLoadIndividual,
                "AcademicLoad",
                Guid.NewGuid(),
                new DocumentScope(Guid.NewGuid(), Guid.NewGuid(), ownerTeacherId),
                new DocumentContent(serializer.Serialize(SampleDocumentData.Individual()), 1, letterhead.Id),
                Guid.NewGuid(),
                Now);
        }

        var own = CreateDocument(teacherId);
        var other = CreateDocument(Guid.NewGuid());

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DocumentsDbContext>();
        dbContext.Letterheads.Add(letterhead);
        dbContext.PersonAccountReferences.Add(PersonAccountReference.Create(personId, tenantId, userId, isLinked: true, Now));
        dbContext.TeacherReferences.Add(TeacherReference.Create(teacherId, tenantId, personId, isActive: true, Now));
        dbContext.Documents.AddRange(own, other);
        await dbContext.SaveChangesAsync();

        return (own.Id, other.Id);
    }

    private HttpClient CreateClient(Guid tenantId, Guid userId, string role)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(tenantId, userId, role));
        return client;
    }

    private static string CreateToken(Guid tenantId, Guid userId, string role)
    {
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Convert.FromBase64String(SigningKey)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            Issuer,
            Audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim("tenant_id", tenantId.ToString()),
                new Claim("role", role)
            ],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
