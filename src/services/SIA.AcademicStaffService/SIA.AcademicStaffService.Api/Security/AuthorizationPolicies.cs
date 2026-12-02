namespace SIA.AcademicStaffService.Api.Security;

public static class AuthorizationPolicies
{
    public const string UsersManage = "Users.Manage";

    /// <summary>
    /// Llamadas internas de IdentityService: exige un <c>X-Service-Key</c> vigente (ADR-02).
    /// Se combina con <see cref="UsersManage"/>, que valida el token del administrador.
    /// </summary>
    public const string IdentityServiceKey = "ServiceKey.IdentityService";
}
