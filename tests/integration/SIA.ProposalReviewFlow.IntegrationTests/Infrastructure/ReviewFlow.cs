using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SIA.BuildingBlocks.Messaging.Outbox;
using SIA.SchedulingService.Domain.Enums;
using SIA.WorkflowService.Domain.Enums;

namespace SIA.ProposalReviewFlow.IntegrationTests.Infrastructure;

/// <summary>
/// Datos y pasos de una propuesta de carga académica en el segundo tramo de PR-001. El Jefe de División y la
/// Coordinación actúan por AdminBff, como lo hace el frontend.
/// </summary>
public sealed class ReviewFlow
{
    private const string CorrelationHeader = "X-Correlation-Id";

    private readonly ReviewFlowEnvironment _environment;
    private readonly HttpClient _divisionHead;
    private readonly HttpClient _coordinator;

    private ReviewFlow(ReviewFlowEnvironment environment)
    {
        _environment = environment;
        _divisionHead = environment.CreateAdminBffClient(ReviewFlowEnvironment.CreateToken(TenantId, DivisionHeadId, "DivisionHead"));
        _coordinator = environment.CreateAdminBffClient(ReviewFlowEnvironment.CreateToken(TenantId, CoordinatorId, "Coordinator"));
    }

    public Guid TenantId { get; } = Guid.NewGuid();
    public Guid DivisionHeadId { get; } = Guid.NewGuid();
    public Guid CoordinatorId { get; } = Guid.NewGuid();
    public Guid EducationalProgramId { get; } = Guid.NewGuid();
    public Guid AcademicPeriodId { get; } = Guid.NewGuid();
    public Guid ProposalId { get; private set; }
    public Guid LoadId { get; private set; }

    /// <summary>
    /// Primer tramo, como precondición: propuesta en borrador con una carga académica activa.
    /// </summary>
    public static async Task<ReviewFlow> StartAsync(ReviewFlowEnvironment environment)
    {
        var flow = new ReviewFlow(environment);

        var proposal = await SendAsync<ProposalBody>(flow._divisionHead, HttpMethod.Post, "api/academic-planning/proposals", new
        {
            flow.EducationalProgramId,
            flow.AcademicPeriodId,
            flow.DivisionHeadId
        }, HttpStatusCode.Created);

        flow.ProposalId = proposal.Id;

        // AdminBff no envía ClassHours ni SupportHours al crear la carga y Scheduling los exige (defecto del primer
        // tramo, fuera de este alcance): la carga se registra directamente en SchedulingService con el mismo token.
        using var scheduling = environment.CreateSchedulingClient(ReviewFlowEnvironment.CreateToken(flow.TenantId, flow.DivisionHeadId, "DivisionHead"));
        var load = await SendAsync<IdBody>(scheduling, HttpMethod.Post, "api/AcademicLoad", new
        {
            ProposalId = flow.ProposalId,
            TeacherId = Guid.NewGuid(),
            flow.DivisionHeadId,
            flow.AcademicPeriodId,
            OfficialLetterNumber = "OF-2027-001",
            ProposedDate = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            ClassHours = 18,
            SupportHours = 2,
            AssignmentDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        }, HttpStatusCode.Created);

        flow.LoadId = load.Id;

        return flow;
    }

    public async Task SubmitAsync(Guid correlationId)
    {
        var proposal = await SendAsync<ProposalBody>(_divisionHead, HttpMethod.Post, $"api/academic-planning/proposals/{ProposalId}/submit-for-review", null, HttpStatusCode.OK, correlationId);

        Assert.Equal(correlationId, proposal.CorrelationId);
    }

    public async Task EditLoadAsync(string officialLetterNumber)
    {
        await SendAsync<IdBody>(_divisionHead, HttpMethod.Put, $"api/academic-planning/loads/{LoadId}", new
        {
            OfficialLetterNumber = officialLetterNumber,
            ProposedDate = new DateTime(2027, 1, 12, 0, 0, 0, DateTimeKind.Utc),
            AssignmentDate = new DateTime(2027, 1, 16, 0, 0, 0, DateTimeKind.Utc)
        }, HttpStatusCode.OK);
    }

    public async Task<IReadOnlyList<PendingReview>> GetPendingReviewsAsync()
    {
        return (await _coordinator.GetFromJsonAsync<List<PendingReview>>("api/review-processes"))!;
    }

    public async Task ReturnAsync(Guid processId, string observation, Guid correlationId)
    {
        await SendAsync<object>(_coordinator, HttpMethod.Post, $"api/review-processes/{processId}/return", new
        {
            Observations = new[]
            {
                new { TargetType = "Proposal", TargetId = ProposalId, Description = observation }
            }
        }, HttpStatusCode.NoContent, correlationId);
    }

    public async Task ApproveAsync(Guid processId, Guid correlationId)
    {
        await SendAsync<object>(_coordinator, HttpMethod.Post, $"api/review-processes/{processId}/approve", null, HttpStatusCode.NoContent, correlationId);
    }

    public Task<(ProposalStatus Status, int ReviewVersion)> GetProposalStateAsync()
    {
        return _environment.WithSchedulingDbAsync(async db =>
        {
            var proposal = await db.AcademicLoadProposals.AsNoTracking().SingleAsync(proposal => proposal.Id == ProposalId);
            Assert.Equal(TenantId, proposal.TenantId);
            return (proposal.ProposalStatus, proposal.ReviewVersion);
        });
    }

    public Task<List<OutboxMessage>> GetOutboxAsync(string eventType)
    {
        return _environment.WithSchedulingDbAsync(db => db.OutboxMessages.AsNoTracking().Where(message => message.EventType == eventType).ToListAsync());
    }

    public Task<List<ReviewSnapshot>> GetReviewProcessesAsync()
    {
        return _environment.WithWorkflowDbAsync(async db =>
        {
            var processes = await db.ReviewProcesses.AsNoTracking()
                .Include(process => process.Observations)
                .Where(process => process.TenantId == TenantId && process.AcademicLoadProposalId == ProposalId)
                .OrderBy(process => process.Version)
                .ToListAsync();

            return processes
                .Select(process => new ReviewSnapshot(
                    process.Version,
                    process.Status,
                    process.CorrelationId,
                    process.DecisionCorrelationId,
                    process.Observations.Select(observation => new ObservationSnapshot(observation.Description, observation.CorrelationId)).ToList()))
                .ToList();
        });
    }

    public static string ForgedToken(Guid tenantId)
    {
        var otherKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("llave-ajena-que-ningun-servicio-acepta-0123"));
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
            new Claim("tenant_id", tenantId.ToString()),
            new Claim("role", "Coordinator")
        };
        var token = new JwtSecurityToken("SIA.IdentityService", "SIA.Platform", claims, expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(otherKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task<T> SendAsync<T>(HttpClient client, HttpMethod method, string uri, object? body, HttpStatusCode expected, Guid? correlationId = null)
    {
        using var request = new HttpRequestMessage(method, uri);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (correlationId is not null)
        {
            request.Headers.Add(CorrelationHeader, correlationId.Value.ToString());
        }

        using var response = await client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == expected, $"{method} {uri}: se esperaba {(int)expected} y llegó {(int)response.StatusCode}. {content}");

        if (correlationId is not null)
        {
            Assert.Equal(correlationId.Value.ToString(), response.Headers.GetValues(CorrelationHeader).Single());
        }

        return expected == HttpStatusCode.NoContent
            ? default!
            : (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private sealed record ProposalBody(Guid Id, string ProposalStatus, Guid CorrelationId);

    private sealed record IdBody(Guid Id);
}

public sealed record PendingReview(Guid Id, Guid AcademicLoadProposalId, Guid DivisionHeadId, int Version);

public sealed record ReviewSnapshot(int Version, ReviewStatus Status, Guid CorrelationId, Guid? DecisionCorrelationId, IReadOnlyList<ObservationSnapshot> Observations);

public sealed record ObservationSnapshot(string Description, Guid CorrelationId);
