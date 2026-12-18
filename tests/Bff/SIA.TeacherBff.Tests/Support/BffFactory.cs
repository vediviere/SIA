using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using SIA.TeacherBff.Clients.Documents;
using SIA.TeacherBff.Clients.Scheduling;
using SIA.TeacherBff.Clients.Staff;

namespace SIA.TeacherBff.Tests.Support;

public sealed class BffFactory : WebApplicationFactory<Program>
{
  private const string Issuer = "teacher-bff-tests";
  private const string Audience = "sia-tests";
  private const string PlainKey = "teacher-bff-tests-signing-key-with-more-than-32-bytes";
  private readonly string _signingKey = Convert.ToBase64String(Encoding.UTF8.GetBytes(PlainKey));

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    builder.UseSetting("Token:Issuer", Issuer);
    builder.UseSetting("Token:Audience", Audience);
    builder.UseSetting("Token:SigningKey", _signingKey);
    builder.UseSetting("Services:AcademicService:BaseUrl", "https://academic.test/");
    builder.UseSetting("Services:AcademicStaffService:BaseUrl", "https://staff.test/");
    builder.UseSetting("Services:SchedulingService:BaseUrl", "https://scheduling.test/");
    builder.UseSetting("Services:DocumentsService:BaseUrl", "https://documents.test/");

    builder.ConfigureServices(services =>
    {
      services.AddControllers().AddApplicationPart(typeof(ProbeController).Assembly);
      services.AddHttpClient<IDocumentsClient, DocumentsClient>()
        .ConfigurePrimaryHttpMessageHandler(() => new FakeDocumentsHandler(DocumentsService));
      services.AddHttpClient<IStaffProfileClient, StaffProfileClient>()
        .ConfigurePrimaryHttpMessageHandler(() => new FakeStaffAndSchedulingHandler(StaffAndSchedulingService));
      services.AddHttpClient<ISchedulingClient, SchedulingClient>()
        .ConfigurePrimaryHttpMessageHandler(() => new FakeStaffAndSchedulingHandler(StaffAndSchedulingService));
    });
  }

  public FakeDocumentsService DocumentsService { get; } = new();
  public FakeStaffAndSchedulingService StaffAndSchedulingService { get; } = new();

    public string CreateToken(Guid tenantId, params string[] roles)
  {
    var claims = new List<Claim>
    {
      new(JwtRegisteredClaimNames.Sub, "teacher-test-user"),
      new("tenant_id", tenantId.ToString())
    };

    claims.AddRange(roles.Select(role => new Claim("role", role)));

    return CreateToken(claims);
  }

  public string CreateTokenWithoutTenant()
  {
    return CreateToken(
    [
      new Claim(JwtRegisteredClaimNames.Sub, "teacher-test-user")
    ]);
  }

  private string CreateToken(IEnumerable<Claim> claims)
  {
    var key = new SymmetricSecurityKey(Convert.FromBase64String(_signingKey));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(Issuer, Audience, claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: credentials);

    return new JwtSecurityTokenHandler().WriteToken(token);
  }
}
