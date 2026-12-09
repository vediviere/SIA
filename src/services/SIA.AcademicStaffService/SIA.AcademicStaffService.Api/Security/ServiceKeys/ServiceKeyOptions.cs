namespace SIA.AcademicStaffService.Api.Security.ServiceKeys;

/// <summary>
/// Claves vigentes con las que IdentityService llama a las operaciones internas de vinculación.
/// Se admiten hasta dos para rotarlas sin interrupción. Se configuran fuera de appsettings
/// (User Secrets, variables de entorno o Key Vault).
/// </summary>
public sealed class ServiceKeyOptions
{
    public const string SectionName = "ServiceAuthentication:IdentityService";
    public const int MaxKeys = 2;

    public string[] Keys { get; set; } = [];

    public IReadOnlyList<string> GetActiveKeys()
    {
        var keys = Keys
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Select(key => key.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (keys.Length > MaxKeys)
        {
            throw new InvalidOperationException(
                $"{SectionName}:Keys admite como máximo {MaxKeys} claves vigentes.");
        }

        return keys;
    }
}
