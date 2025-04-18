using LoanFlow.Domain.Common;

namespace LoanFlow.Domain.Rules;

public static class LoanBorrowingLimitRule
{
    public const decimal DefaultIncomeMultiplier = 12.0m;
    public const decimal MinimumMonthlyIncome = 1_000_000m; // 1M VND or equivalent
    public const decimal MaximumLoanAmount = 5_000_000_000m; // 5B VND

    public static decimal CalculateMaxAllowedAmount(decimal monthlyIncome, decimal multiplier = DefaultIncomeMultiplier)
    {
        if (monthlyIncome <= 0) return 0;
        var limit = monthlyIncome * multiplier;
        return Math.Min(limit, MaximumLoanAmount);
    }

    public static Result ValidateLoanAmount(decimal requestedAmount, decimal monthlyIncome, decimal multiplier = DefaultIncomeMultiplier)
    {
        if (requestedAmount <= 0)
        {
            return Result.Failure("Requested loan amount must be greater than zero.", "INVALID_LOAN_AMOUNT");
        }

        if (monthlyIncome < MinimumMonthlyIncome)
        {
            return Result.Failure($"Monthly income must be at least {MinimumMonthlyIncome:N0} to apply for a loan.", "INSUFFICIENT_INCOME");
        }

        var maxAllowed = CalculateMaxAllowedAmount(monthlyIncome, multiplier);
        if (requestedAmount > maxAllowed)
        {
            return Result.Failure(
                $"Requested loan amount ({requestedAmount:N0}) exceeds maximum allowed borrowing capacity ({maxAllowed:N0}) based on monthly income.",
                "EXCEEDS_MAX_BORROWING_CAPACITY"
            );
        }

        return Result.Success();
    }
}
