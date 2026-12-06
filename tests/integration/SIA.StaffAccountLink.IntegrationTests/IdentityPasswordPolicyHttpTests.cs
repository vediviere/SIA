using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SIA.StaffAccountLink.IntegrationTests.Infrastructure;

namespace SIA.StaffAccountLink.IntegrationTests;

/// <summary>
/// IDENT-19 (SIA-134): una contraseña que no cumple la política llega al cliente como 400 con ProblemDetails,
/// sin repetir la contraseña. Se usa este entorno porque ya levanta la API real de IdentityService.
/// </summary>
public sealed class IdentityPasswordPolicyHttpTests
{
    [Fact]
    public async Task Register_WithPasswordThatViolatesPolicy_ShouldReturn400WithoutEchoingPassword()
    {
        const string weakPassword = "debil123";
        await using var environment = await StaffLinkEnvironment.StartAsync();
        using var client = environment.CreateIdentityClient("anonymous");

        var response = await client.PostAsJsonAsync("/api/users/register", new
        {
            instituteCode = "INSTITUTION",
            email = "alumno@institucion.edu",
            password = weakPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        using var problem = JsonDocument.Parse(body);
        Assert.Equal(400, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Contains("no cumple la política", problem.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain(weakPassword, body);
    }
}
