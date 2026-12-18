using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using SIA.TeacherBff.Clients.Scheduling;

namespace SIA.TeacherBff.Tests.Support;

public sealed record RecordedOutboundRequest(
    Uri RequestUri,
    string? AuthorizationHeader,
    string? CorrelationIdHeader);

public sealed class FakeStaffAndSchedulingService
{
    private readonly Dictionary<(Guid TenantId, string Sub), Guid> _teacherProfiles = [];
    private readonly Dictionary<(Guid TenantId, Guid AcademicPeriodId), List<ApprovedAcademicLoadDto>> _approvedLoads = [];

    public ConcurrentBag<RecordedOutboundRequest> Requests { get; } = [];

    public void Reset()
    {
        _teacherProfiles.Clear();
        _approvedLoads.Clear();
        Requests.Clear();
    }

    public void SetTeacherProfile(Guid tenantId, string sub, Guid teacherId)
    {
        _teacherProfiles[(tenantId, sub)] = teacherId;
    }

    public void SetApprovedLoads(Guid tenantId, Guid academicPeriodId, IEnumerable<ApprovedAcademicLoadDto> items)
    {
        _approvedLoads[(tenantId, academicPeriodId)] = items.ToList();
    }

    public bool TryGetTeacherId(Guid tenantId, string sub, out Guid teacherId)
    {
        return _teacherProfiles.TryGetValue((tenantId, sub), out teacherId);
    }

    public bool TryGetApprovedLoads(Guid tenantId, Guid academicPeriodId, out List<ApprovedAcademicLoadDto> items)
    {
        return _approvedLoads.TryGetValue((tenantId, academicPeriodId), out items!);
    }
}

public sealed class FakeStaffAndSchedulingHandler(FakeStaffAndSchedulingService service) : DelegatingHandler
{
    private static readonly JwtSecurityTokenHandler JwtHandler = new();

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var auth = request.Headers.Authorization?.ToString();
        var correlationId = request.Headers.TryGetValues("X-Correlation-Id", out var values)
            ? values.FirstOrDefault()
            : null;

        if (request.RequestUri is not null)
        {
            service.Requests.Add(new RecordedOutboundRequest(request.RequestUri, auth, correlationId));
        }

        var (tenantId, sub) = ExtractTenantAndSub(request);
        var path = request.RequestUri?.AbsolutePath.Trim('/') ?? string.Empty;

        if (string.Equals(path, "api/internal/staff-profiles/me", StringComparison.OrdinalIgnoreCase))
        {
            if (tenantId is null || string.IsNullOrWhiteSpace(sub))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            }

            if (service.TryGetTeacherId(tenantId.Value, sub, out var teacherId))
            {
                var payload = new { TeacherId = teacherId };
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(payload)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        const string approvedPrefix = "api/AcademicLoad/Approved/Me/";
        if (path.StartsWith(approvedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var periodSegment = path[approvedPrefix.Length..];
            if (!Guid.TryParse(periodSegment, out var academicPeriodId) || tenantId is null)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest));
            }

            if (service.TryGetApprovedLoads(tenantId.Value, academicPeriodId, out var items))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(items)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static (Guid? TenantId, string? Sub) ExtractTenantAndSub(HttpRequestMessage request)
    {
        Guid? tenantId = null;
        string? sub = null;

        if (request.Headers.Authorization is { Scheme: "Bearer", Parameter: { Length: > 0 } rawToken } &&
            JwtHandler.CanReadToken(rawToken))
        {
            var jwt = JwtHandler.ReadJwtToken(rawToken);
            var tenantClaim = jwt.Claims.FirstOrDefault(c => c.Type == "tenant_id")?.Value;
            if (Guid.TryParse(tenantClaim, out var parsedTenant))
            {
                tenantId = parsedTenant;
            }

            sub = jwt.Claims.FirstOrDefault(c =>
                c.Type == JwtRegisteredClaimNames.Sub || c.Type == ClaimTypes.NameIdentifier)?.Value;
        }

        if (tenantId is null &&
            request.Headers.TryGetValues("X-Tenant-Id", out var tenantValues) &&
            Guid.TryParse(tenantValues.FirstOrDefault(), out var headerTenant))
        {
            tenantId = headerTenant;
        }

        if (string.IsNullOrWhiteSpace(sub) &&
            request.Headers.TryGetValues("X-User-Id", out var subValues))
        {
            sub = subValues.FirstOrDefault();
        }

        return (tenantId, sub);
    }
}
