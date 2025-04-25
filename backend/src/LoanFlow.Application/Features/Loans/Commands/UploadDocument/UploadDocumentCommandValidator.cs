using FluentValidation;

namespace LoanFlow.Application.Features.Loans.Commands.UploadDocument;

public class UploadDocumentCommandValidator : AbstractValidator<UploadDocumentCommand>
{
    public UploadDocumentCommandValidator()
    {
        RuleFor(x => x.LoanApplicationId)
            .NotEmpty().WithMessage("LoanApplicationId is required.");

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required.");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("FileName is required.")
            .MaximumLength(256).WithMessage("FileName cannot exceed 256 characters.");

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File stream cannot be null.");
    }
}
