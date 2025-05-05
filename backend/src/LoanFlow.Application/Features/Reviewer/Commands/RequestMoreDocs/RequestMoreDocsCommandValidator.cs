using FluentValidation;

namespace LoanFlow.Application.Features.Reviewer.Commands.RequestMoreDocs;

public class RequestMoreDocsCommandValidator : AbstractValidator<RequestMoreDocsCommand>
{
    public RequestMoreDocsCommandValidator()
    {
        RuleFor(x => x.LoanApplicationId)
            .NotEmpty().WithMessage("LoanApplicationId is required.");

        RuleFor(x => x.ReviewerId)
            .NotEmpty().WithMessage("ReviewerId is required.");

        RuleFor(x => x.RequestedDocumentsNote)
            .NotEmpty().WithMessage("Requested documents note is mandatory.")
            .MaximumLength(1000).WithMessage("Note cannot exceed 1000 characters.");
    }
}
