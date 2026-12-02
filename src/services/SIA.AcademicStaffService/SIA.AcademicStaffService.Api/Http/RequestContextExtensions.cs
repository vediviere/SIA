using System.IdentityModel.Tokens.Jwt;

namespace SIA.AcademicStaffService.Api.Http;

/// <summary>
/// Correlación y actor de la solicitud para los controllers nuevos del servicio. Evita copiar
/// <c>ResolveCorrelationId</c> otra vez (deuda conocida); se reemplaza por el <c>CorrelationIdMiddleware</c> de
/// BuildingBlocks cuando esté en <c>develop</c> (SIA-158, parte B).
/// </summary>
internal static class RequestContextExtensions
{
    public const string CorrelationHeaderName = "X-Correlation-Id";

    /// <summary>
    /// Toma el <c>X-Correlation-Id</c> de la solicitud (o genera uno) y lo devuelve en la respuesta.
    /// </summary>
    public static Guid UseCorrelationId(this HttpContext httpContext)
    {
        var correlationId = httpContext.Request.Headers.TryGetValue(CorrelationHeaderName, out var value)
            && Guid.TryParse(value.FirstOrDefault(), out var parsed)
            && parsed != Guid.Empty
                ? parsed
                : Guid.NewGuid();

        httpContext.Response.Headers[CorrelationHeaderName] = correlationId.ToString();

        return correlationId;
    }

    /// <summary>
    /// Usuario del token (<c>sub</c>). Sin un identificador válido la sesión no es válida.
    /// </summary>
    public static Guid GetRequiredUserId(this HttpContext httpContext)
    {
        var value = httpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        return Guid.TryParse(value, out var userId) && userId != Guid.Empty
            ? userId
            : throw new UnauthorizedAccessException();
    }
}
