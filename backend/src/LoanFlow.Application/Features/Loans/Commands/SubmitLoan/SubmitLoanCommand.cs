using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Loans.Commands.SubmitLoan;

public record SubmitLoanCommand(Guid LoanApplicationId, Guid CustomerId) : IRequest<Result<LoanApplicationDto>>;

public class SubmitLoanCommandHandler : IRequestHandler<SubmitLoanCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;

    public SubmitLoanCommandHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoanApplicationDto>> Handle(SubmitLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Documents)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanApplicationDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        if (loan.CustomerId != request.CustomerId)
        {
            return Result<LoanApplicationDto>.Failure("You do not have permission to submit this loan.", "UNAUTHORIZED_ACCESS");
        }

        if (!loan.Documents.Any())
        {
            return Result<LoanApplicationDto>.Failure("At least one supporting document (e.g., ID card or proof of income) must be uploaded before submission.", "DOCUMENTS_REQUIRED");
        }

        var currentStatus = loan.Status;
        var nextStatus = LoanStateMachine.GetNextStatus(currentStatus, LoanAction.Submit);

        loan.SetStatus(nextStatus);

        var history = new LoanStatusHistory(
            loan.Id,
            currentStatus,
            nextStatus,
            LoanAction.Submit,
            loan.CustomerId,
            loan.Customer?.FullName ?? "Customer",
            "Loan application formally submitted by customer."
        );

        _context.LoanStatusHistories.Add(history);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new LoanApplicationDto
        {
            Id = loan.Id,
            CustomerId = loan.CustomerId,
            CustomerName = loan.Customer?.FullName ?? string.Empty,
            CustomerEmail = loan.Customer?.Email ?? string.Empty,
            Amount = loan.Amount,
            Purpose = loan.Purpose,
            TermMonths = loan.TermMonths,
            MonthlyIncome = loan.MonthlyIncome,
            Status = loan.Status.ToString(),
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc,
            SubmittedAtUtc = loan.SubmittedAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
