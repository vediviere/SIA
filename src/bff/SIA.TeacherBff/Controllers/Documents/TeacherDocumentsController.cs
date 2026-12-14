using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIA.TeacherBff.Clients.Documents;
using SIA.TeacherBff.Configuration;
using SIA.TeacherBff.Contracts.Documents;
using SIA.TeacherBff.Infrastructure.Errors;

namespace SIA.TeacherBff.Controllers.Documents;

/// <summary>
/// Oficios de carga académica del docente autenticado (TBFF-04). La autorización por documento la decide
/// DocumentsService con la cuenta y el tenant del token (PLAN-09, RF-11); el BFF solo adapta la respuesta.
/// Ruta pública: <c>/api/teacher/documents</c> a través de PublicGateway (GW-03).
/// </summary>
[Authorize(Roles = TeacherRole)]
[ApiController]
[Route("documents")]
public sealed class TeacherDocumentsController : ControllerBase
{
    private const string TeacherRole = "Teacher";

    private readonly IDocumentsClient _documentsClient;

    public TeacherDocumentsController(IDocumentsClient documentsClient)
    {
        _documentsClient = documentsClient;
    }

    /// <summary>
    /// Oficios individuales del docente, del más reciente al más antiguo. Por omisión solo la versión vigente;
    /// <c>includeSuperseded=true</c> agrega las versiones históricas.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TeacherDocumentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<TeacherDocumentResponse>>> GetAllAsync(
        [FromQuery] Guid? academicPeriodId,
        [FromQuery] bool includeSuperseded,
        CancellationToken cancellationToken)
    {
        var documents = await _documentsClient.GetDocumentsAsync(academicPeriodId, includeSuperseded, cancellationToken);

        return Ok(documents
            .Select(document => new TeacherDocumentResponse(
                document.DocumentId,
                document.Version,
                document.Status,
                document.EducationalProgramId,
                document.AcademicPeriodId,
                document.CreatedAtUtc,
                document.SupersededAtUtc))
            .ToList());
    }

    /// <summary>
    /// PDF de una versión del oficio. Responde 404 si no existe o si no pertenece al docente.
    /// </summary>
    [HttpGet("{documentId:guid}/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> DownloadAsync([FromRoute] Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _documentsClient.DownloadAsync(documentId, cancellationToken)
            ?? throw new InternalException(ServiceConfig.Documents, HttpStatusCode.NotFound);

        return File(document.Content, document.ContentType, document.FileName);
    }
}
