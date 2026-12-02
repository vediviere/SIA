using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;

namespace SIA.AcademicStaffService.Api.Security.ServiceKeys;

/// <summary>
/// Valida <c>X-Service-Key</c> contra las claves vigentes con comparación de tiempo constante.
/// Clave ausente, incorrecta o sin claves configuradas: la política no se cumple (403).
/// Nunca registra la clave recibida ni las configuradas.
/// </summary>
public sealed class IdentityServiceKeyHandler : AuthorizationHandler<IdentityServiceKeyRequirement>
{
    public const string HeaderName = "X-Service-Key";

    private readonly byte[][] _keyHashes;
    private readonly ILogger<IdentityServiceKeyHandler> _logger;

    public IdentityServiceKeyHandler(ServiceKeyOptions options, ILogger<IdentityServiceKeyHandler> logger)
    {
        _keyHashes = options.GetActiveKeys().Select(Hash).ToArray();
        _logger = logger;
    }

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, IdentityServiceKeyRequirement requirement)
    {
        if (context.Resource is not HttpContext httpContext)
        {
            return Task.CompletedTask;
        }

        if (_keyHashes.Length == 0)
        {
            _logger.LogError("Se rechazó una llamada interna porque no hay claves de servicio configuradas para IdentityService.");
            return Task.CompletedTask;
        }

        var providedKey = httpContext.Request.Headers[HeaderName].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(providedKey))
        {
            _logger.LogWarning("Se rechazó una llamada interna sin {HeaderName}.", HeaderName);
            return Task.CompletedTask;
        }

        var providedHash = Hash(providedKey.Trim());
        var matches = false;

        foreach (var keyHash in _keyHashes)
        {
            matches |= CryptographicOperations.FixedTimeEquals(providedHash, keyHash);
        }

        if (matches)
        {
            context.Succeed(requirement);
        }
        else
        {
            _logger.LogWarning("Se rechazó una llamada interna con {HeaderName} incorrecta.", HeaderName);
        }

        return Task.CompletedTask;
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
