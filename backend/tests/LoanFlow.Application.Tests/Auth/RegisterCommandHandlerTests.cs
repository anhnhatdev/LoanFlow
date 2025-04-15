using FluentAssertions;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Auth.Commands.Register;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace LoanFlow.Application.Tests.Auth;

public class RegisterCommandHandlerTests
{
    private readonly Mock<ILoanFlowDbContext> _mockContext;
    private readonly Mock<IPasswordHasher> _mockPasswordHasher;
    private readonly Mock<IJwtTokenGenerator> _mockJwtGenerator;

    public RegisterCommandHandlerTests()
    {
        _mockContext = new Mock<ILoanFlowDbContext>();
        _mockPasswordHasher = new Mock<IPasswordHasher>();
        _mockJwtGenerator = new Mock<IJwtTokenGenerator>();
    }

    [Fact]
    public void Validator_ShouldHaveError_WhenPasswordIsTooShort()
    {
        // Arrange
        var validator = new RegisterCommandValidator();
        var command = new RegisterCommand("test@example.com", "short", "John Doe", "+1234567890", UserRole.Customer);

        // Act
        var result = validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password");
    }

    [Fact]
    public void Validator_ShouldPass_WhenAllFieldsAreValid()
    {
        // Arrange
        var validator = new RegisterCommandValidator();
        var command = new RegisterCommand("john.doe@example.com", "P@ssword123", "John Doe", "+84901234567", UserRole.Customer);

        // Act
        var result = validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
