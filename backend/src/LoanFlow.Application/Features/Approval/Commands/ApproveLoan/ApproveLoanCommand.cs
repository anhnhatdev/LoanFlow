using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Approval.Commands.ApproveLoan;

public record ApproveLoanCommand(
    Guid LoanApplicationId,
    Guid ApproverId,
    string? ApprovalNotes = null
) : IRequest<Result<LoanApplicationDto>>, IInvalidatesCache
{
    public IEnumerable<string> CacheKeysToInvalidate => new[] { $"loans:detail:{LoanApplicationId}" };
}

public class ApproveLoanCommandHandler : IRequestHandler<ApproveLoanCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;

    public ApproveLoanCommandHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoanApplicationDto>> Handle(ApproveLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanApplicationDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        var approver = await _context.Users.FindAsync(new object[] { request.ApproverId }, cancellationToken);
        if (approver is null)
        {
            return Result<LoanApplicationDto>.Failure("Approver not found.", "APPROVER_NOT_FOUND");
        }

        // Section 2 & 3: Anti-Conflict-of-Interest Rule: Approver cannot approve a loan they reviewed
        if (loan.ReviewerId == request.ApproverId && approver.Role != UserRole.Admin)
        {
            return Result<LoanApplicationDto>.Failure(
                "Conflict of Interest: An Approver cannot approve a loan application that they previously reviewed.",
                "CONFLICT_OF_INTEREST_SELF_APPROVAL");
        }

        var currentStatus = loan.Status;
        var nextStatus = LoanStateMachine.GetNextStatus(currentStatus, LoanAction.Approve);

        loan.SetStatus(nextStatus);
        loan.SetApproverDecision(request.ApproverId, request.ApprovalNotes);

        var history = new LoanStatusHistory(
            loan.Id,
            currentStatus,
            nextStatus,
            LoanAction.Approve,
            approver.Id,
            approver.FullName,
            string.IsNullOrWhiteSpace(request.ApprovalNotes)
                ? "Loan application formally approved."
                : $"Loan approved with remarks: {request.ApprovalNotes.Trim()}"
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
            ReviewerId = loan.ReviewerId,
            ReviewerName = loan.Reviewer?.FullName,
            ApproverId = loan.ApproverId,
            ApproverName = approver.FullName,
            ReviewerNotes = loan.ReviewerNotes,
            ApproverNotes = loan.ApproverNotes,
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc,
            ApprovedAtUtc = loan.ApprovedAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
