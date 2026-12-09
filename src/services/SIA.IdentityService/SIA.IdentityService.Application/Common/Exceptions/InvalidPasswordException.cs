namespace SIA.IdentityService.Application.Common.Exceptions;

/// <summary>
/// La contraseña no cumple la política de SIA (IDENT-19). El mensaje describe las reglas
/// incumplidas y nunca incluye la contraseña. <see cref="ArgumentException"/> se traduce a 400.
/// </summary>
public sealed class InvalidPasswordException : ArgumentException
{
    public InvalidPasswordException(string message, string paramName)
        : base(message, paramName)
    {
    }
}
