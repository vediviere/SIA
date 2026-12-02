using System.IdentityModel.Tokens.Jwt;

namespace SIA.DocumentsService.Api.Http;

/// <summary>
/// Utilidades de solicitud para los controllers de DocumentsService. Se centralizan aquí para no copiar
/// <c>ResolveCorrelationId</c> en cada controller (deuda conocida); se reemplaza por el middleware de
/// correlación de BuildingBlocks cuando esté en <c>develop</c>.
/// </summary>
internal static class HttpContextExtensions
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

    public static Guid? GetUserId(this HttpContext httpContext)
    {
        var value = httpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        return Guid.TryParse(value, out var userId) && userId != Guid.Empty ? userId : null;
    }
}
