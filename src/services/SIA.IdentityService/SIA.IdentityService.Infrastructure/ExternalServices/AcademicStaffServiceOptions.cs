namespace SIA.IdentityService.Infrastructure.ExternalServices;

public sealed class AcademicStaffServiceOptions
{
    public const string SectionName = "Services:AcademicStaffService";

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Clave de servicio vigente para las operaciones internas de vinculación.
    /// Se configura con User Secrets, variables de entorno o Key Vault; nunca en appsettings.
    /// </summary>
    public string ServiceKey { get; set; } = string.Empty;
}
