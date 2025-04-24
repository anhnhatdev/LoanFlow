using FluentValidation;

namespace LoanFlow.Application.Features.Loans.Commands.CreateLoan;

public class CreateLoanCommandValidator : AbstractValidator<CreateLoanCommand>
{
    public CreateLoanCommandValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("CustomerId is required.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Loan amount must be greater than zero.");

        RuleFor(x => x.Purpose)
            .NotEmpty().WithMessage("Loan purpose is required.")
            .MaximumLength(500).WithMessage("Purpose cannot exceed 500 characters.");

        RuleFor(x => x.TermMonths)
            .InclusiveBetween(1, 120).WithMessage("Loan term must be between 1 and 120 months.");

        RuleFor(x => x.MonthlyIncome)
            .GreaterThan(0).WithMessage("Monthly income must be greater than zero.");
    }
}
