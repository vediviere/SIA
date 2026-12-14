using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Api.Http;
using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Documents;
using SIA.DocumentsService.Application.UseCases.Documents;
using SIA.DocumentsService.Contracts.Responses.Documents;

namespace SIA.DocumentsService.Api.Controllers.Documents;

/// <summary>
/// Consulta y descarga de oficios de carga académica (PLAN-09, sección 7). El docente ve sus oficios
/// individuales y el Jefe de División los de los programas que tiene asociados. El alcance se resuelve con la
/// cuenta del token y las copias locales; no se reciben identificadores de docente ni de programa por la ruta.
/// </summary>
[Authorize(Roles = TeacherRole + "," + DivisionHeadRole)]
[ApiController]
[Route("api/documents")]
public sealed class DocumentsController : ControllerBase
{
    private const string TeacherRole = "Teacher";
    private const string DivisionHeadRole = "DivisionHead";

    private readonly GetDocumentsUseCase _getDocumentsUseCase;
    private readonly DownloadDocumentUseCase _downloadUseCase;
    private readonly ICurrentTenant _currentTenant;

    public DocumentsController(
        GetDocumentsUseCase getDocumentsUseCase,
        DownloadDocumentUseCase downloadUseCase,
        ICurrentTenant currentTenant)
    {
        _getDocumentsUseCase = getDocumentsUseCase;
        _downloadUseCase = downloadUseCase;
        _currentTenant = currentTenant;
    }

    /// <summary>
    /// Oficios que el usuario puede consultar, del más reciente al más antiguo. Por omisión solo la versión
    /// vigente de cada uno; <c>includeSuperseded=true</c> agrega las versiones históricas.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DocumentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetAllAsync(
        [FromQuery] Guid? academicPeriodId,
        [FromQuery] bool includeSuperseded,
        CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        RequireTenant();

        return Ok(await _getDocumentsUseCase.ExecuteAsync(GetViewer(), academicPeriodId, includeSuperseded, cancellationToken));
    }

    /// <summary>
    /// PDF de una versión, generado con su foto de datos, su plantilla y su membrete (ADR-04). Responde 404 si el
    /// documento no existe o si el usuario no puede consultarlo.
    /// </summary>
    [HttpGet("{documentId:guid}/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DownloadAsync([FromRoute] Guid documentId, CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        RequireTenant();

        var document = await _downloadUseCase.ExecuteAsync(GetViewer(), documentId, cancellationToken);

        return File(document.Content, RenderedDocumentDto.ContentType, document.FileName);
    }

    /// <summary>
    /// Oficios individuales del docente autenticado, aunque la cuenta también sea Jefe de División (PLAN-09,
    /// RF-11). Mismos filtros y orden que la consulta general.
    /// </summary>
    [Authorize(Roles = TeacherRole)]
    [HttpGet("me")]
    [ProducesResponseType(typeof(IReadOnlyList<DocumentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> GetMineAsync(
        [FromQuery] Guid? academicPeriodId,
        [FromQuery] bool includeSuperseded,
        CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        RequireTenant();

        return Ok(await _getDocumentsUseCase.ExecuteAsync(GetTeacherViewer(), academicPeriodId, includeSuperseded, cancellationToken));
    }

    /// <summary>
    /// PDF de un oficio individual del docente autenticado. Responde 404 si no existe o si no es suyo, aunque la
    /// cuenta pueda consultarlo como Jefe de División.
    /// </summary>
    [Authorize(Roles = TeacherRole)]
    [HttpGet("me/{documentId:guid}/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DownloadMineAsync([FromRoute] Guid documentId, CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        RequireTenant();

        var document = await _downloadUseCase.ExecuteAsync(GetTeacherViewer(), documentId, cancellationToken);

        return File(document.Content, RenderedDocumentDto.ContentType, document.FileName);
    }

    private DocumentViewer GetViewer()
    {
        return new DocumentViewer(GetUserId(), User.IsInRole(TeacherRole), User.IsInRole(DivisionHeadRole));
    }

    /// <summary>
    /// Limita el alcance al de docente: ignora el rol de Jefe de División que pueda traer el token.
    /// </summary>
    private DocumentViewer GetTeacherViewer()
    {
        return new DocumentViewer(GetUserId(), IsTeacher: true, IsDivisionHead: false);
    }

    private Guid GetUserId()
    {
        return HttpContext.GetUserId() ?? throw new UnauthorizedAccessException();
    }

    private Guid RequireTenant()
    {
        return _currentTenant.TenantId ?? throw new MissingTenantException();
    }
}
