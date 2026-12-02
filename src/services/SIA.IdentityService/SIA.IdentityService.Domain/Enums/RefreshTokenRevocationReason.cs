namespace SIA.IdentityService.Domain.Enums;

public enum RefreshTokenRevocationReason
{
    Rotated = 1,
    Logout = 2,
    AccountChanged = 3,
    ReuseDetected = 4
}
