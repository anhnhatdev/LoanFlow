using FluentAssertions;
using LoanFlow.Application.Features.Auth.Commands.Login;
using Xunit;

namespace LoanFlow.Application.Tests.Auth;

public class LoginCommandHandlerTests
{
    [Theory]
    [InlineData("", "password")]
    [InlineData("invalid-email", "password")]
    [InlineData("test@example.com", "")]
    public void Validator_ShouldFail_WhenInputsAreInvalid(string email, string password)
    {
        // Arrange
        var validator = new LoginCommandValidator();
        var command = new LoginCommand(email, password);

        // Act
        var result = validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
    }
}
