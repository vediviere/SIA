using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIA.BuildingBlocks.Application.Tenancy;
using SIA.DocumentsService.Api.Http;
using SIA.DocumentsService.Api.Models;
using SIA.DocumentsService.Application.Common.Exceptions;
using SIA.DocumentsService.Application.DTOs.Letterheads;
using SIA.DocumentsService.Application.UseCases.Letterheads;
using SIA.DocumentsService.Contracts.Responses.Letterheads;

namespace SIA.DocumentsService.Api.Controllers.Letterheads;

/// <summary>
/// Membretes por tenant y vigencia (ADR-04, sección 2.2). Solo el administrador de la institución los gestiona;
/// el rol es provisional hasta la matriz de permisos (SIA-183).
/// </summary>
[Authorize(Roles = AdministratorRole)]
[ApiController]
[Route("api/letterheads")]
public sealed class LetterheadsController : ControllerBase
{
    private const string AdministratorRole = "Administrator";

    // Dos imágenes de hasta 1 MB más los campos del formulario.
    private const long MaxRequestSizeInBytes = 3 * 1024 * 1024;

    private readonly CreateLetterheadUseCase _createUseCase;
    private readonly GetLetterheadsUseCase _getLetterheadsUseCase;
    private readonly GetLetterheadImageUseCase _getImageUseCase;
    private readonly GetLetterheadStatusUseCase _getStatusUseCase;
    private readonly ICurrentTenant _currentTenant;

    public LetterheadsController(
        CreateLetterheadUseCase createUseCase,
        GetLetterheadsUseCase getLetterheadsUseCase,
        GetLetterheadImageUseCase getImageUseCase,
        GetLetterheadStatusUseCase getStatusUseCase,
        ICurrentTenant currentTenant)
    {
        _createUseCase = createUseCase;
        _getLetterheadsUseCase = getLetterheadsUseCase;
        _getImageUseCase = getImageUseCase;
        _getStatusUseCase = getStatusUseCase;
        _currentTenant = currentTenant;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestSizeInBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSizeInBytes)]
    [ProducesResponseType(typeof(LetterheadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LetterheadResponse>> CreateAsync([FromForm] CreateLetterheadForm form, CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        var tenantId = RequireTenant();
        var userId = HttpContext.GetUserId() ?? throw new UnauthorizedAccessException();

        var command = new CreateLetterheadCommand(
            tenantId,
            form.ValidFrom,
            form.InstitutionName,
            form.Place,
            await ReadImageAsync(form.HeaderImage, nameof(form.HeaderImage), cancellationToken)
                ?? throw new ArgumentException("La imagen del encabezado es obligatoria.", nameof(form.HeaderImage)),
            await ReadImageAsync(form.FooterImage, nameof(form.FooterImage), cancellationToken),
            userId);

        var response = await _createUseCase.ExecuteAsync(command, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LetterheadResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<LetterheadResponse>>> GetAllAsync(CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        RequireTenant();

        return Ok(await _getLetterheadsUseCase.ExecuteAsync(cancellationToken));
    }

    /// <summary>
    /// Indica si el periodo vigente necesita un membrete nuevo; lo usa el frontend para el recordatorio.
    /// </summary>
    [HttpGet("status")]
    [ProducesResponseType(typeof(LetterheadStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LetterheadStatusResponse>> GetStatusAsync(CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        RequireTenant();

        return Ok(await _getStatusUseCase.ExecuteAsync(cancellationToken));
    }

    [HttpGet("{letterheadId:guid}/header-image")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetHeaderImageAsync([FromRoute] Guid letterheadId, CancellationToken cancellationToken)
    {
        return GetImageAsync(letterheadId, LetterheadImageKind.Header, cancellationToken);
    }

    [HttpGet("{letterheadId:guid}/footer-image")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetFooterImageAsync([FromRoute] Guid letterheadId, CancellationToken cancellationToken)
    {
        return GetImageAsync(letterheadId, LetterheadImageKind.Footer, cancellationToken);
    }

    private async Task<IActionResult> GetImageAsync(Guid letterheadId, LetterheadImageKind kind, CancellationToken cancellationToken)
    {
        HttpContext.UseCorrelationId();
        RequireTenant();

        var image = await _getImageUseCase.ExecuteAsync(letterheadId, kind, cancellationToken);

        return File(image.Content, image.ContentType);
    }

    private Guid RequireTenant()
    {
        return _currentTenant.TenantId ?? throw new MissingTenantException();
    }

    private static async Task<byte[]?> ReadImageAsync(IFormFile? file, string fieldName, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return null;
        }

        // Se rechaza antes de leer el archivo completo; el dominio valida tamaño y formato de nuevo.
        if (file.Length > CreateLetterheadCommand.MaxImageSizeInBytes)
        {
            throw new ArgumentException($"La imagen no puede exceder {CreateLetterheadCommand.MaxImageSizeInBytes / 1024} KB.", fieldName);
        }

        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, cancellationToken);

        return buffer.ToArray();
    }
}
