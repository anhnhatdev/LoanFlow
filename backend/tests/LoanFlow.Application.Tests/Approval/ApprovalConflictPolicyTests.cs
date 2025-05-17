using FluentAssertions;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Approval.Commands.ApproveLoan;
using LoanFlow.Application.Features.Approval.Commands.RejectLoan;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace LoanFlow.Application.Tests.Approval;

public class ApprovalConflictPolicyTests
{
    private readonly Mock<ILoanFlowDbContext> _mockContext;

    public ApprovalConflictPolicyTests()
    {
        _mockContext = new Mock<ILoanFlowDbContext>();
    }

    [Fact]
    public void RejectLoanValidator_ShouldFail_WhenRejectionReasonIsEmpty()
    {
        // Arrange
        var validator = new RejectLoanCommandValidator();
        var command = new RejectLoanCommand(Guid.NewGuid(), Guid.NewGuid(), "");

        // Act
        var result = validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "RejectionReason");
    }

    [Fact]
    public void RejectLoanValidator_ShouldPass_WhenRejectionReasonIsProvided()
    {
        // Arrange
        var validator = new RejectLoanCommandValidator();
        var command = new RejectLoanCommand(Guid.NewGuid(), Guid.NewGuid(), "Debt to income ratio is too high for this product.");

        // Act
        var result = validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
