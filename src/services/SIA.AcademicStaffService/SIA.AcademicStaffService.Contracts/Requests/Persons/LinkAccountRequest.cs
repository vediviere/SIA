namespace SIA.AcademicStaffService.Contracts.Requests.Persons;

public sealed record LinkAccountRequest
{
    public required Guid UserId { get; init; }

    /// <summary>
    /// Correo de la cuenta, enviado por IdentityService; debe coincidir con el de la persona (PLAN-11, regla 8).
    /// </summary>
    public required string Email { get; init; }
}
