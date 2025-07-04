using FluentValidation;
using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Reviewer.Commands.ProposeReject;

public record ProposeRejectCommand(
    Guid LoanApplicationId,
    Guid ReviewerId,
    string RejectionReason
) : IRequest<Result<LoanApplicationDto>>;

public class ProposeRejectCommandHandler : IRequestHandler<ProposeRejectCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;

    public ProposeRejectCommandHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<LoanApplicationDto>> Handle(ProposeRejectCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanApplicationDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        var reviewer = await _context.Users.FindAsync(new object[] { request.ReviewerId }, cancellationToken);
        if (reviewer is null)
        {
            return Result<LoanApplicationDto>.Failure("Reviewer not found.", "REVIEWER_NOT_FOUND");
        }

        if (loan.ReviewerId.HasValue && loan.ReviewerId != request.ReviewerId && reviewer.Role != UserRole.Admin)
        {
            return Result<LoanApplicationDto>.Failure("You are not the designated reviewer for this application.", "UNAUTHORIZED_REVIEWER");
        }

        if (!loan.ReviewerId.HasValue)
        {
            loan.AssignReviewer(request.ReviewerId);
        }

        var currentStatus = loan.Status;
        // DD-01: ProposeReject goes to WaitingApproval for final Approver decision
        var nextStatus = LoanStateMachine.GetNextStatus(currentStatus, LoanAction.ProposeReject);

        loan.SetStatus(nextStatus);
        loan.SetReviewerRemarks($"[Rejection Recommended] {request.RejectionReason.Trim()}");

        var history = new LoanStatusHistory(
            loan.Id,
            currentStatus,
            nextStatus,
            LoanAction.ProposeReject,
            reviewer.Id,
            reviewer.FullName,
            $"Recommended for Rejection: {request.RejectionReason.Trim()}"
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
            ReviewerName = reviewer.FullName,
            ReviewerNotes = loan.ReviewerNotes,
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
