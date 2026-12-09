using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace SIA.BuildingBlocks.WebApi.Correlation;

public static class CorrelationIdExtensions
{
  /// <summary>
  /// Registra <see cref="CorrelationIdMiddleware"/>. Debe ir antes del manejo de excepciones para que
  /// los <c>ProblemDetails</c> lleven la misma correlación.
  /// </summary>
  public static IApplicationBuilder UseSiaCorrelationId(this IApplicationBuilder app)
  {
    return app.UseMiddleware<CorrelationIdMiddleware>();
  }

  /// <summary>
  /// Devuelve la correlación de la solicitud. Si el middleware no está registrado, la resuelve del header
  /// o genera una y la conserva para el resto de la solicitud.
  /// </summary>
  public static Guid GetCorrelationId(this HttpContext httpContext)
  {
    if (httpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var value) && value is Guid correlationId)
    {
      return correlationId;
    }

    var resolved = CorrelationIdMiddleware.Resolve(httpContext.Request);
    httpContext.Items[CorrelationIdMiddleware.ItemKey] = resolved;

    return resolved;
  }
}
