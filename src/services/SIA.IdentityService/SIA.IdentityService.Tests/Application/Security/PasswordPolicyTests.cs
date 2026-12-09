using SIA.IdentityService.Application.Common.Exceptions;
using SIA.IdentityService.Application.Common.Security;

namespace SIA.IdentityService.Tests.Application.Security;

public sealed class PasswordPolicyTests
{
    [Theory]
    [InlineData("Abcdef1!")]
    [InlineData("NewPassword123!")]
    [InlineData("Contraseña 2026#")]
    [InlineData("Ñandú-Azul9")]
    public void EnsureIsValid_WithCompliantPassword_ShouldNotThrow(string password)
    {
        var exception = Record.Exception(() => PasswordPolicy.EnsureIsValid(password, "password"));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("Abcde1!", "al menos 8 caracteres")]
    [InlineData("abcdefg1!", "letra mayúscula")]
    [InlineData("ABCDEFG1!", "letra minúscula")]
    [InlineData("Abcdefgh!", "dígito")]
    [InlineData("Abcdefgh1", "símbolo")]
    [InlineData("Abcdefg1 ", "símbolo")]
    public void EnsureIsValid_WhenRuleIsNotMet_ShouldThrowWithRule(string password, string expectedRule)
    {
        var exception = Assert.Throws<InvalidPasswordException>(() => PasswordPolicy.EnsureIsValid(password, "password"));

        Assert.Contains(expectedRule, exception.Message);
        Assert.Equal("password", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("        ")]
    public void EnsureIsValid_WhenPasswordIsMissing_ShouldThrow(string? password)
    {
        var exception = Assert.Throws<InvalidPasswordException>(() => PasswordPolicy.EnsureIsValid(password, "password"));

        Assert.Contains("es obligatoria", exception.Message);
    }

    [Fact]
    public void EnsureIsValid_WhenPasswordExceedsMaximumLength_ShouldThrow()
    {
        var password = "Aa1!" + new string('x', PasswordPolicy.MaximumLength - 3);

        var exception = Assert.Throws<InvalidPasswordException>(() => PasswordPolicy.EnsureIsValid(password, "password"));

        Assert.Contains($"como máximo {PasswordPolicy.MaximumLength} caracteres", exception.Message);
    }

    [Fact]
    public void EnsureIsValid_WithMaximumLength_ShouldNotThrow()
    {
        var password = "Aa1!" + new string('x', PasswordPolicy.MaximumLength - 4);

        var exception = Record.Exception(() => PasswordPolicy.EnsureIsValid(password, "password"));

        Assert.Null(exception);
    }

    [Fact]
    public void EnsureIsValid_WithSeveralViolations_ShouldReportAllAndNeverThePassword()
    {
        const string password = "secreto";

        var exception = Assert.Throws<InvalidPasswordException>(() => PasswordPolicy.EnsureIsValid(password, "password"));

        Assert.Contains("al menos 8 caracteres", exception.Message);
        Assert.Contains("letra mayúscula", exception.Message);
        Assert.Contains("dígito", exception.Message);
        Assert.Contains("símbolo", exception.Message);
        Assert.DoesNotContain(password, exception.Message);
    }

    [Fact]
    public void InvalidPasswordException_ShouldBeArgumentException_SoItMapsTo400()
    {
        var exception = Assert.Throws<InvalidPasswordException>(() => PasswordPolicy.EnsureIsValid("x", "password"));

        Assert.IsAssignableFrom<ArgumentException>(exception);
    }
}
