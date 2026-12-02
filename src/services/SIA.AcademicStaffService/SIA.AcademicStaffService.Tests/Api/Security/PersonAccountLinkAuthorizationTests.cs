using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using SIA.AcademicStaffService.Api.Security.ServiceKeys;
using SIA.AcademicStaffService.Application.Interfaces.DataStores;
using SIA.AcademicStaffService.Tests.Common.Fakes;

namespace SIA.AcademicStaffService.Tests.Api.Security;

/// <summary>
/// Autorización de los endpoints internos de vinculación (PLAN-11, reglas 25 a 27): token del administrador
/// con <c>Users.Manage</c> más <c>X-Service-Key</c> vigente. La persona no existe en el fake, así que una
/// solicitud que pasa la autorización termina en 404.
/// </summary>
public sealed class PersonAccountLinkAuthorizationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string CurrentKey = "clave-servicio-actual";
    private const string PreviousKey = "clave-servicio-anterior";
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";

    private static readonly string SigningKey = Convert.ToBase64String(Encoding.UTF8.GetBytes("llave-de-prueba-academicstaff-1234567890"));

    private readonly WebApplicationFactory<Program> _factory;

    public PersonAccountLinkAuthorizationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Link_WithoutToken_ShouldReturn401()
    {
        var response = await SendLinkAsync(CreateClient(CurrentKey, PreviousKey), token: null, serviceKey: CurrentKey);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Link_WithoutUsersManagePermission_ShouldReturn403()
    {
        var response = await SendLinkAsync(CreateClient(CurrentKey, PreviousKey), CreateToken(withPermission: false), CurrentKey);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Link_WithoutServiceKey_ShouldReturn403()
    {
        var response = await SendLinkAsync(CreateClient(CurrentKey, PreviousKey), CreateToken(withPermission: true), serviceKey: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Link_WithWrongServiceKey_ShouldReturn403()
    {
        var response = await SendLinkAsync(CreateClient(CurrentKey, PreviousKey), CreateToken(withPermission: true), "clave-incorrecta");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(CurrentKey)]
    [InlineData(PreviousKey)]
    public async Task Link_WithPermissionAndAnyValidServiceKey_ShouldPassAuthorization(string serviceKey)
    {
        var response = await SendLinkAsync(CreateClient(CurrentKey, PreviousKey), CreateToken(withPermission: true), serviceKey);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Link_WhenNoServiceKeysAreConfigured_ShouldReturn403()
    {
        var response = await SendLinkAsync(CreateClient(), CreateToken(withPermission: true), CurrentKey);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Forbidden)]
    [InlineData("clave-incorrecta", HttpStatusCode.Forbidden)]
    [InlineData(CurrentKey, HttpStatusCode.NotFound)]
    public async Task Unlink_ShouldRequireServiceKey(string? serviceKey, HttpStatusCode expected)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/internal/persons/{Guid.NewGuid()}/account-link/{Guid.NewGuid()}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(withPermission: true));

        if (serviceKey is not null)
        {
            request.Headers.Add(IdentityServiceKeyHandler.HeaderName, serviceKey);
        }

        var response = await CreateClient(CurrentKey, PreviousKey).SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }

    private HttpClient CreateClient(params string[] serviceKeys)
    {
        return _factory.WithWebHostBuilder(builder =>
        {
            // "Testing" no carga User Secrets; UseSetting llega antes de que Program.cs lea la configuración.
            builder.UseEnvironment("Testing");
            builder.UseSetting("Token:Issuer", Issuer);
            builder.UseSetting("Token:Audience", Audience);
            builder.UseSetting("Token:SigningKey", SigningKey);
            builder.UseSetting("RabbitMq:Host", "localhost");
            builder.UseSetting("RabbitMq:VirtualHost", "/");
            builder.UseSetting("RabbitMq:Username", "test");
            builder.UseSetting("RabbitMq:Password", "test");

            for (var index = 0; index < serviceKeys.Length; index++)
            {
                builder.UseSetting($"{ServiceKeyOptions.SectionName}:Keys:{index}", serviceKeys[index]);
            }

            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<IPersonDataStore>(_ => new FakePersonDataStore());
            });
        }).CreateClient();
    }

    private static async Task<HttpResponseMessage> SendLinkAsync(HttpClient client, string? token, string? serviceKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/internal/persons/{Guid.NewGuid()}/account-link")
        {
            Content = JsonContent.Create(new { userId = Guid.NewGuid(), email = "persona@institucion.edu" })
        };

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (serviceKey is not null)
        {
            request.Headers.Add(IdentityServiceKeyHandler.HeaderName, serviceKey);
        }

        return await client.SendAsync(request);
    }

    private static string CreateToken(bool withPermission)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
            new("tenant_id", Guid.NewGuid().ToString())
        };

        if (withPermission)
        {
            claims.Add(new Claim("permission", "Users.Manage"));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Convert.FromBase64String(SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(Issuer, Audience, claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
