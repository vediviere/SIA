using SIA.IdentityService.Application.Common.Exceptions;

namespace SIA.IdentityService.Application.Common.Security;

/// <summary>
/// Política única de contraseñas de IdentityService (IDENT-19, DEC-004).
/// La usan todos los flujos que crean o cambian una contraseña: autorregistro, contraseña inicial,
/// cambio de contraseña, alta de personal y aprovisionamiento inicial. El inicio de sesión no la aplica.
/// </summary>
public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    /// <summary>Límite superior para acotar el costo del hash.</summary>
    public const int MaximumLength = 128;

    /// <summary>
    /// Valida la contraseña y lanza <see cref="InvalidPasswordException"/> con todas las reglas incumplidas.
    /// </summary>
    public static void EnsureIsValid(string? password, string paramName)
    {
        var violations = GetViolations(password);

        if (violations.Count > 0)
        {
            throw new InvalidPasswordException(
                $"La contraseña no cumple la política: {string.Join("; ", violations)}.",
                paramName);
        }
    }

    public static IReadOnlyList<string> GetViolations(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return ["es obligatoria"];
        }

        var violations = new List<string>();

        if (password.Length < MinimumLength)
        {
            violations.Add($"debe tener al menos {MinimumLength} caracteres");
        }

        if (password.Length > MaximumLength)
        {
            violations.Add($"debe tener como máximo {MaximumLength} caracteres");
        }

        if (!password.Any(char.IsUpper))
        {
            violations.Add("debe incluir al menos una letra mayúscula");
        }

        if (!password.Any(char.IsLower))
        {
            violations.Add("debe incluir al menos una letra minúscula");
        }

        if (!password.Any(char.IsDigit))
        {
            violations.Add("debe incluir al menos un dígito");
        }

        if (!password.Any(IsSymbol))
        {
            violations.Add("debe incluir al menos un símbolo");
        }

        return violations;
    }

    private static bool IsSymbol(char character) =>
        !char.IsLetterOrDigit(character) && !char.IsWhiteSpace(character) && !char.IsControl(character);
}
