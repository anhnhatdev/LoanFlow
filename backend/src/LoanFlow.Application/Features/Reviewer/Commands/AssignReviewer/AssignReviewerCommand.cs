using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using LoanFlow.Domain.StateMachine;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Reviewer.Commands.AssignReviewer;

public record AssignReviewerCommand(
    Guid LoanApplicationId,
    Guid AdminOrSystemUserId,
    Guid? ReviewerId = null // If null, auto-assign via least workload
) : IRequest<Result<LoanApplicationDto>>;

public class AssignReviewerCommandHandler : IRequestHandler<AssignReviewerCommand, Result<LoanApplicationDto>>
{
    private readonly ILoanFlowDbContext _context;
    private readonly IReviewerAssignmentService _assignmentService;

    public AssignReviewerCommandHandler(ILoanFlowDbContext context, IReviewerAssignmentService assignmentService)
    {
        _context = context;
        _assignmentService = assignmentService;
    }

    public async Task<Result<LoanApplicationDto>> Handle(AssignReviewerCommand request, CancellationToken cancellationToken)
    {
        var loan = await _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .FirstOrDefaultAsync(l => l.Id == request.LoanApplicationId, cancellationToken);

        if (loan is null)
        {
            return Result<LoanApplicationDto>.Failure("Loan application not found.", "LOAN_NOT_FOUND");
        }

        User? targetReviewer;
        if (request.ReviewerId.HasValue)
        {
            targetReviewer = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == request.ReviewerId.Value && u.Role == UserRole.Reviewer && u.IsActive, cancellationToken);

            if (targetReviewer is null)
            {
                return Result<LoanApplicationDto>.Failure("Selected reviewer is not found or inactive.", "REVIEWER_NOT_FOUND");
            }
        }
        else
        {
            targetReviewer = await _assignmentService.GetNextAvailableReviewerAsync(cancellationToken);
            if (targetReviewer is null)
            {
                return Result<LoanApplicationDto>.Failure("No active reviewers are currently available for assignment.", "NO_REVIEWERS_AVAILABLE");
            }
        }

        var actor = await _context.Users.FindAsync(new object[] { request.AdminOrSystemUserId }, cancellationToken);
        var actorName = actor?.FullName ?? "SYSTEM";

        var previousStatus = loan.Status;
        loan.AssignReviewer(targetReviewer.Id);

        // If currently in Submitted, advance to UnderReview
        if (loan.Status == LoanStatus.Submitted)
        {
            var nextStatus = LoanStateMachine.GetNextStatus(loan.Status, LoanAction.AssignReviewer);
            loan.SetStatus(nextStatus);
        }

        var history = new LoanStatusHistory(
            loan.Id,
            previousStatus,
            loan.Status,
            LoanAction.AssignReviewer,
            request.AdminOrSystemUserId,
            actorName,
            $"Assigned reviewer {targetReviewer.FullName} ({targetReviewer.Email})."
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
            ReviewerId = targetReviewer.Id,
            ReviewerName = targetReviewer.FullName,
            RowVersion = Convert.ToBase64String(loan.RowVersion),
            CreatedAtUtc = loan.CreatedAtUtc,
            SubmittedAtUtc = loan.SubmittedAtUtc
        };

        return Result<LoanApplicationDto>.Success(dto);
    }
}
