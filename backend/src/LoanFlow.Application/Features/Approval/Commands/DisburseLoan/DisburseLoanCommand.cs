using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Approval.Commands.DisburseLoan;

public record DisburseLoanCommand(
    Guid LoanApplicationId,
    Guid ActorUserId,
    string? DisbursementReference = null
) : IRequest<Result<LoanApplicationDto>>;

public class DisburseLoanCommandHandler : IRequestHandler<DisburseLoanCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;

    public DisburseLoanCommandHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoanApplicationDto>> Handle(DisburseLoanCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .Include(l => l.Approver)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanApplicationDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        var actor = await _context.Users.FindAsync(new object[] { request.ActorUserId }, cancellationToken);
        if (actor is null)
        {
            return Result<LoanApplicationDto>.Failure("Actor not found.", "USER_NOT_FOUND");
        }

        if (actor.Role != UserRole.Admin && actor.Role != UserRole.Approver)
        {
            return Result<LoanApplicationDto>.Failure("Only Approvers or Admins can disburse funds.", "UNAUTHORIZED_ACTION");
        }

        var currentStatus = loan.Status;
        var nextStatus = LoanStateMachine.GetNextStatus(currentStatus, LoanAction.Disburse);

        loan.SetStatus(nextStatus);

        var refNote = string.IsNullOrWhiteSpace(request.DisbursementReference)
            ? $"Funds of {loan.Amount:N0} successfully disbursed."
            : $"Funds disbursed. Ref: {request.DisbursementReference.Trim()}";

        var history = new LoanStatusHistory(
            loan.Id,
            currentStatus,
            nextStatus,
            LoanAction.Disburse,
            actor.Id,
            actor.FullName,
            refNote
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
            ApproverName = loan.Approver?.FullName,
            ReviewerNotes = loan.ReviewerNotes,
            ApproverNotes = loan.ApproverNotes,
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc,
            DisbursedAtUtc = loan.DisbursedAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
