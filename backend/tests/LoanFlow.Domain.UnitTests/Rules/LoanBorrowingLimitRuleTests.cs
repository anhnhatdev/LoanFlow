using FluentAssertions;
using LoanFlow.Domain.Rules;
using Xunit;

namespace LoanFlow.Domain.UnitTests.Rules;

public class LoanBorrowingLimitRuleTests
{
    [Theory]
    [InlineData(10_000_000, 12, 120_000_000)]
    [InlineData(25_000_000, 12, 300_000_000)]
    [InlineData(0, 12, 0)]
    [InlineData(-5_000_000, 12, 0)]
    public void CalculateMaxAllowedAmount_ShouldReturnCorrectLimit(
        decimal monthlyIncome, decimal multiplier, decimal expectedLimit)
    {
        // Act
        var result = LoanBorrowingLimitRule.CalculateMaxAllowedAmount(monthlyIncome, multiplier);

        // Assert
        result.Should().Be(expectedLimit);
    }

    [Fact]
    public void ValidateLoanAmount_ShouldPass_WhenRequestedAmountIsWithinLimit()
    {
        // Arrange
        var monthlyIncome = 20_000_000m; // Limit = 240,000,000
        var requestedAmount = 150_000_000m;

        // Act
        var result = LoanBorrowingLimitRule.ValidateLoanAmount(requestedAmount, monthlyIncome);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ValidateLoanAmount_ShouldFail_WhenRequestedAmountExceedsLimit()
    {
        // Arrange
        var monthlyIncome = 10_000_000m; // Limit = 120,000,000
        var requestedAmount = 200_000_000m;

        // Act
        var result = LoanBorrowingLimitRule.ValidateLoanAmount(requestedAmount, monthlyIncome);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("EXCEEDS_MAX_BORROWING_CAPACITY");
    }

    [Fact]
    public void ValidateLoanAmount_ShouldFail_WhenIncomeIsBelowMinimum()
    {
        // Arrange
        var monthlyIncome = 500_000m; // Minimum is 1,000,000
        var requestedAmount = 5_000_000m;

        // Act
        var result = LoanBorrowingLimitRule.ValidateLoanAmount(requestedAmount, monthlyIncome);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("INSUFFICIENT_INCOME");
    }
}
