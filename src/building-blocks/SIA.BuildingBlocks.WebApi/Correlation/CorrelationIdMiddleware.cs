using Microsoft.AspNetCore.Http;

namespace SIA.BuildingBlocks.WebApi.Correlation;

/// <summary>
/// Toma el header <c>X-Correlation-Id</c> de la solicitud (o genera uno si falta o no es válido),
/// lo deja disponible con <see cref="CorrelationIdExtensions.GetCorrelationId"/> y lo devuelve en la respuesta.
/// </summary>
public sealed class CorrelationIdMiddleware
{
  public const string HeaderName = "X-Correlation-Id";
  internal const string ItemKey = "SIA.CorrelationId";

  private readonly RequestDelegate _next;

  public CorrelationIdMiddleware(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context)
  {
    var correlationId = Resolve(context.Request);
    context.Items[ItemKey] = correlationId;
    context.TraceIdentifier = correlationId.ToString();

    context.Response.OnStarting(() =>
    {
      context.Response.Headers[HeaderName] = correlationId.ToString();
      return Task.CompletedTask;
    });

    await _next(context);
  }

  internal static Guid Resolve(HttpRequest request)
  {
    if (request.Headers.TryGetValue(HeaderName, out var headerValue) &&
        Guid.TryParse(headerValue.FirstOrDefault(), out var correlationId) &&
        correlationId != Guid.Empty)
    {
      return correlationId;
    }

    return Guid.NewGuid();
  }
}
