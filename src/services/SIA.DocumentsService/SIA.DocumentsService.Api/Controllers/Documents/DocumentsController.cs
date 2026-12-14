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

    private DocumentViewer GetViewer()
    {
        var userId = HttpContext.GetUserId() ?? throw new UnauthorizedAccessException();

        return new DocumentViewer(userId, User.IsInRole(TeacherRole), User.IsInRole(DivisionHeadRole));
    }

    private Guid RequireTenant()
    {
        return _currentTenant.TenantId ?? throw new MissingTenantException();
    }
}
