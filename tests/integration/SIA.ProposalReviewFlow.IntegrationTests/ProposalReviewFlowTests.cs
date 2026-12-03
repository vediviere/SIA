using System.Net;
using System.Net.Http.Json;
using SIA.ProposalReviewFlow.IntegrationTests.Infrastructure;
using SIA.SchedulingService.Contracts.IntegrationEvents;
using SIA.SchedulingService.Contracts.IntegrationEvents.AcademicLoadProposal;
using SIA.SchedulingService.Domain.Enums;
using SIA.WorkflowService.Contracts.IntegrationEvents.ReviewProcesses;
using SIA.WorkflowService.Domain.Enums;

namespace SIA.ProposalReviewFlow.IntegrationTests;

/// <summary>
/// PLAN-07 (SIA-154): prueba vertical del segundo tramo de PR-001, desde que el Jefe de División envía la propuesta a
/// revisión por AdminBff hasta que SchedulingService aplica la decisión de la Coordinación. Cada evento pasa por el
/// Outbox del servicio que lo emite y por el consumidor real del servicio que lo recibe.
/// </summary>
public sealed class ProposalReviewFlowTests
{
    private const string DivisionHeadRole = "DivisionHead";
    private const string CoordinatorRole = "Coordinator";

    [Fact]
    public async Task Flow_Version1ReturnedAndVersion2Approved_ShouldFormalizeLoadAndPublishEvent()
    {
        await using var environment = await ReviewFlowEnvironment.StartAsync();
        var flow = await ReviewFlow.StartAsync(environment);

        // Versión 1: envío a revisión → proceso en Workflow → devolución con observaciones.
        var submitCorrelationV1 = Guid.NewGuid();
        await flow.SubmitAsync(submitCorrelationV1);
        Assert.Equal((ProposalStatus.SubmittedForReview, 1), await flow.GetProposalStateAsync());

        var submittedV1 = Assert.Single(await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow));
        Assert.Equal((flow.TenantId, submitCorrelationV1, 1), (submittedV1.TenantId, submittedV1.CorrelationId, submittedV1.Version));

        var pendingV1 = Assert.Single(await flow.GetPendingReviewsAsync());
        Assert.Equal((flow.ProposalId, 1), (pendingV1.AcademicLoadProposalId, pendingV1.Version));

        var returnCorrelation = Guid.NewGuid();
        await flow.ReturnAsync(pendingV1.Id, "El oficio no corresponde al periodo.", returnCorrelation);
        Assert.Empty(await flow.GetPendingReviewsAsync());

        var correction = Assert.Single(await environment.RelayAsync<CorrectionRequiredEvent>(Service.Workflow, Service.Scheduling));
        Assert.Equal((flow.TenantId, returnCorrelation, 1), (correction.TenantId, correction.CorrelationId, correction.Version));
        Assert.Equal((ProposalStatus.RequiresCorrection, 1), await flow.GetProposalStateAsync());

        // Edición y reenvío: la versión de revisión sube a 2.
        await flow.EditLoadAsync("OF-2027-002");

        var submitCorrelationV2 = Guid.NewGuid();
        await flow.SubmitAsync(submitCorrelationV2);
        Assert.Equal((ProposalStatus.SubmittedForReview, 2), await flow.GetProposalStateAsync());

        var submittedV2 = Assert.Single(await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow));
        Assert.Equal((submitCorrelationV2, 2), (submittedV2.CorrelationId, submittedV2.Version));

        var pendingV2 = Assert.Single(await flow.GetPendingReviewsAsync());
        Assert.Equal((flow.ProposalId, 2), (pendingV2.AcademicLoadProposalId, pendingV2.Version));
        Assert.NotEqual(pendingV1.Id, pendingV2.Id);

        // Aprobación → Scheduling formaliza la carga y publica AcademicLoadApproved.
        var approveCorrelation = Guid.NewGuid();
        await flow.ApproveAsync(pendingV2.Id, approveCorrelation);

        var approved = Assert.Single(await environment.RelayAsync<ApprovedEvent>(Service.Workflow, Service.Scheduling));
        Assert.Equal((flow.TenantId, approveCorrelation, 2), (approved.TenantId, approved.CorrelationId, approved.Version));
        Assert.Equal((ProposalStatus.Approved, 2), await flow.GetProposalStateAsync());

        var loadApproved = Assert.Single(await flow.GetOutboxAsync(SchedulingIntegrationEventTypes.AcademicLoadApprovedV1));
        Assert.Equal(approveCorrelation, loadApproved.CorrelationId);
        Assert.Contains(flow.TenantId.ToString(), loadApproved.Payload);
        Assert.Contains(flow.ProposalId.ToString(), loadApproved.Payload);

        // La revisión anterior conserva su historial: decisión, observaciones y correlaciones.
        var history = await flow.GetReviewProcessesAsync();
        Assert.Collection(
            history,
            v1 =>
            {
                Assert.Equal((1, ReviewStatus.RequiresCorrection, submitCorrelationV1, returnCorrelation), (v1.Version, v1.Status, v1.CorrelationId, v1.DecisionCorrelationId));
                Assert.Equal("El oficio no corresponde al periodo.", Assert.Single(v1.Observations).Description);
            },
            v2 =>
            {
                Assert.Equal((2, ReviewStatus.Approved, submitCorrelationV2, approveCorrelation), (v2.Version, v2.Status, v2.CorrelationId, v2.DecisionCorrelationId));
                Assert.Empty(v2.Observations);
            });
    }

    [Fact]
    public async Task DuplicateSubmittedEvent_ShouldNotCreateSecondReviewProcess()
    {
        await using var environment = await ReviewFlowEnvironment.StartAsync();
        var flow = await ReviewFlow.StartAsync(environment);
        await flow.SubmitAsync(Guid.NewGuid());

        var submitted = Assert.Single(await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow));
        await environment.DeliverAsync(submitted, Service.Workflow);

        Assert.Single(await flow.GetReviewProcessesAsync());
    }

    [Fact]
    public async Task DuplicateDecisionEvents_ShouldNotApplyDecisionAgain()
    {
        await using var environment = await ReviewFlowEnvironment.StartAsync();
        var flow = await ReviewFlow.StartAsync(environment);

        await flow.SubmitAsync(Guid.NewGuid());
        await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow);
        await flow.ReturnAsync((await flow.GetPendingReviewsAsync()).Single().Id, "Falta una asignatura.", Guid.NewGuid());
        var correction = Assert.Single(await environment.RelayAsync<CorrectionRequiredEvent>(Service.Workflow, Service.Scheduling));

        await flow.SubmitAsync(Guid.NewGuid());
        await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow);
        await flow.ApproveAsync((await flow.GetPendingReviewsAsync()).Single().Id, Guid.NewGuid());
        var approved = Assert.Single(await environment.RelayAsync<ApprovedEvent>(Service.Workflow, Service.Scheduling));

        // RabbitMQ entrega de nuevo ambas decisiones: la propuesta sigue aprobada y no se publica otra aprobación.
        await environment.DeliverAsync(correction, Service.Scheduling);
        await environment.DeliverAsync(approved, Service.Scheduling);

        Assert.Equal((ProposalStatus.Approved, 2), await flow.GetProposalStateAsync());
        Assert.Single(await flow.GetOutboxAsync(SchedulingIntegrationEventTypes.AcademicLoadApprovedV1));
    }

    [Fact]
    public async Task UsersOfAnotherTenant_ShouldNotSeeOrChangeTheFlow()
    {
        await using var environment = await ReviewFlowEnvironment.StartAsync();
        var flow = await ReviewFlow.StartAsync(environment);
        await flow.SubmitAsync(Guid.NewGuid());
        await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow);
        var processId = (await flow.GetPendingReviewsAsync()).Single().Id;

        var otherTenantId = Guid.NewGuid();
        using var otherCoordinator = environment.CreateAdminBffClient(ReviewFlowEnvironment.CreateToken(otherTenantId, Guid.NewGuid(), CoordinatorRole));
        using var otherDivisionHead = environment.CreateAdminBffClient(ReviewFlowEnvironment.CreateToken(otherTenantId, Guid.NewGuid(), DivisionHeadRole));

        Assert.Empty((await otherCoordinator.GetFromJsonAsync<List<PendingReview>>("api/review-processes"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await otherCoordinator.GetAsync($"api/review-processes/{processId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherCoordinator.PostAsync($"api/review-processes/{processId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherDivisionHead.PostAsync($"api/academic-planning/proposals/{flow.ProposalId}/submit-for-review", null)).StatusCode);

        // Nada cambió en el tenant original.
        Assert.Equal((ProposalStatus.SubmittedForReview, 1), await flow.GetProposalStateAsync());
        Assert.Equal(ReviewStatus.InReview, (await flow.GetReviewProcessesAsync()).Single().Status);
        Assert.Empty(await environment.RelayAsync<ApprovedEvent>(Service.Workflow, Service.Scheduling));
    }

    [Fact]
    public async Task Requests_WithoutTokenOrWithoutCoordinatorRole_ShouldBeRejected()
    {
        await using var environment = await ReviewFlowEnvironment.StartAsync();
        var flow = await ReviewFlow.StartAsync(environment);
        await flow.SubmitAsync(Guid.NewGuid());
        await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow);
        var processId = (await flow.GetPendingReviewsAsync()).Single().Id;

        using var anonymous = environment.CreateAdminBffClient(token: null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("api/review-processes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"api/academic-planning/proposals/{flow.ProposalId}/submit-for-review", null)).StatusCode);

        // Un token firmado con otra llave no se acepta en el BFF ni directamente en los servicios.
        using var forgedBff = environment.CreateAdminBffClient(ReviewFlow.ForgedToken(flow.TenantId));
        using var forgedWorkflow = environment.CreateWorkflowClient(ReviewFlow.ForgedToken(flow.TenantId));
        using var forgedScheduling = environment.CreateSchedulingClient(ReviewFlow.ForgedToken(flow.TenantId));
        Assert.Equal(HttpStatusCode.Unauthorized, (await forgedBff.GetAsync("api/review-processes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await forgedWorkflow.GetAsync("api/review-processes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await forgedScheduling.PostAsync($"api/academic-load-proposals/{flow.ProposalId}/submit-for-review", null)).StatusCode);

        // El Jefe de División no puede decidir su propia propuesta: Workflow exige el rol de Coordinador.
        using var divisionHead = environment.CreateAdminBffClient(ReviewFlowEnvironment.CreateToken(flow.TenantId, flow.DivisionHeadId, DivisionHeadRole));
        Assert.Equal(HttpStatusCode.Forbidden, (await divisionHead.PostAsync($"api/review-processes/{processId}/approve", null)).StatusCode);

        Assert.Equal(ReviewStatus.InReview, (await flow.GetReviewProcessesAsync()).Single().Status);
    }

    [Fact]
    public async Task Resubmit_WhileInReview_ShouldBeRejectedWithoutNewVersion()
    {
        await using var environment = await ReviewFlowEnvironment.StartAsync();
        var flow = await ReviewFlow.StartAsync(environment);
        await flow.SubmitAsync(Guid.NewGuid());

        using var divisionHead = environment.CreateAdminBffClient(ReviewFlowEnvironment.CreateToken(flow.TenantId, flow.DivisionHeadId, DivisionHeadRole));
        var response = await divisionHead.PostAsync($"api/academic-planning/proposals/{flow.ProposalId}/submit-for-review", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal((ProposalStatus.SubmittedForReview, 1), await flow.GetProposalStateAsync());
        Assert.Single(await environment.RelayAsync<ProposalSubmittedForReviewIntegrationEvent>(Service.Scheduling, Service.Workflow));
    }

}
