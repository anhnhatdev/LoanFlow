using FluentValidation;

namespace LoanFlow.Application.Features.Approval.Commands.RejectLoan;

public class RejectLoanCommandValidator : AbstractValidator<RejectLoanCommand>
{
    public RejectLoanCommandValidator()
    {
        RuleFor(x => x.LoanApplicationId)
            .NotEmpty().WithMessage("LoanApplicationId is required.");

        RuleFor(x => x.ApproverId)
            .NotEmpty().WithMessage("ApproverId is required.");

        RuleFor(x => x.RejectionReason)
            .NotEmpty().WithMessage("Rejection reason is mandatory.")
            .MaximumLength(1000).WithMessage("Rejection reason cannot exceed 1000 characters.");
    }
}
