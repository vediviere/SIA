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
using SIA.DocumentsService.Contracts.Responses.Letterheads;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;
using SIA.DocumentsService.Tests.Common;

namespace SIA.DocumentsService.Tests.Api;

/// <summary>
/// Endpoints de membretes: autorización por rol, carga multipart, validación de imágenes y aislamiento por tenant.
/// </summary>
public sealed class LetterheadsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";

    // Llave exclusiva de pruebas; no corresponde a ningún entorno.
    private static readonly string SigningKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("llave-de-prueba-documents-1234567890"));

    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _database = Guid.NewGuid().ToString();

    public LetterheadsEndpointTests(WebApplicationFactory<Program> factory)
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
        var response = await _factory.CreateClient().GetAsync("/api/letterheads");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithTeacherRole_ShouldReturnForbidden()
    {
        var client = CreateClient(Guid.NewGuid(), "Teacher");

        var response = await client.PostAsync("/api/letterheads", CreateForm("2026-08-10", TestImages.Png));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_ThenListAndDownload_ShouldReturnLetterheadOfTenant()
    {
        var client = CreateClient(Guid.NewGuid(), "Administrator");
        var correlationId = Guid.NewGuid();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/letterheads") { Content = CreateForm("2026-08-10", TestImages.Png) };
        request.Headers.Add("X-Correlation-Id", correlationId.ToString());

        var createResponse = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal(correlationId.ToString(), createResponse.Headers.GetValues("X-Correlation-Id").Single());
        var created = await createResponse.Content.ReadFromJsonAsync<LetterheadResponse>();
        Assert.Equal(new DateOnly(2026, 8, 10), created!.ValidFrom);

        var list = await client.GetFromJsonAsync<List<LetterheadResponse>>("/api/letterheads");
        Assert.Equal(created.LetterheadId, Assert.Single(list!).LetterheadId);

        var image = await client.GetAsync($"/api/letterheads/{created.LetterheadId}/header-image");
        Assert.Equal(HttpStatusCode.OK, image.StatusCode);
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
        Assert.Equal(TestImages.Png, await image.Content.ReadAsByteArrayAsync());

        var footer = await client.GetAsync($"/api/letterheads/{created.LetterheadId}/footer-image");
        Assert.Equal(HttpStatusCode.NotFound, footer.StatusCode);
    }

    [Fact]
    public async Task Create_WithNonImageFile_ShouldReturnBadRequest()
    {
        var client = CreateClient(Guid.NewGuid(), "Administrator");

        var response = await client.PostAsync("/api/letterheads", CreateForm("2026-08-10", TestImages.Text));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_SameValidFromTwice_ShouldReturnConflict()
    {
        var client = CreateClient(Guid.NewGuid(), "Administrator");
        await client.PostAsync("/api/letterheads", CreateForm("2026-08-10", TestImages.Png));

        var response = await client.PostAsync("/api/letterheads", CreateForm("2026-08-10", TestImages.Png));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task LetterheadOfAnotherTenant_ShouldNotBeVisible()
    {
        var tenantA = CreateClient(Guid.NewGuid(), "Administrator");
        var tenantB = CreateClient(Guid.NewGuid(), "Administrator");
        var created = await (await tenantA.PostAsync("/api/letterheads", CreateForm("2026-08-10", TestImages.Png)))
            .Content.ReadFromJsonAsync<LetterheadResponse>();

        var list = await tenantB.GetFromJsonAsync<List<LetterheadResponse>>("/api/letterheads");
        var image = await tenantB.GetAsync($"/api/letterheads/{created!.LetterheadId}/header-image");

        Assert.Empty(list!);
        Assert.Equal(HttpStatusCode.NotFound, image.StatusCode);
    }

    [Fact]
    public async Task Status_WithoutLetterhead_ShouldRequireUpdate()
    {
        var client = CreateClient(Guid.NewGuid(), "Administrator");

        var status = await client.GetFromJsonAsync<LetterheadStatusResponse>("/api/letterheads/status");

        Assert.True(status!.RequiresUpdate);
    }

    private HttpClient CreateClient(Guid tenantId, string role)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(tenantId, role));
        return client;
    }

    private static MultipartFormDataContent CreateForm(string validFrom, byte[] headerImage)
    {
        var image = new ByteArrayContent(headerImage);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");

        return new MultipartFormDataContent
        {
            { new StringContent(validFrom), "ValidFrom" },
            { new StringContent("Instituto Tecnológico de Ejemplo"), "InstitutionName" },
            { new StringContent("Ciudad de México"), "Place" },
            { image, "HeaderImage", "membrete.png" }
        };
    }

    private static string CreateToken(Guid tenantId, string role)
    {
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Convert.FromBase64String(SigningKey)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            Issuer,
            Audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new Claim("tenant_id", tenantId.ToString()),
                new Claim("role", role)
            ],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
