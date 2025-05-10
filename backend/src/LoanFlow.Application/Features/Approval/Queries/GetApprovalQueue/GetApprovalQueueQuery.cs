using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Approval.Queries.GetApprovalQueue;

public record GetApprovalQueueQuery(
    Guid ApproverUserId,
    bool HideConflicts = false,
    int PageIndex = 1,
    int PageSize = 10
) : IRequest<Result<PaginatedList<ApprovalQueueItemDto>>>;

public class ApprovalQueueItemDto : LoanApplicationDto
{
    public bool HasConflictOfInterest { get; set; }
}

public class GetApprovalQueueQueryHandler : IRequestHandler<GetApprovalQueueQuery, Result<PaginatedList<ApprovalQueueItemDto>>>
{
    private readonly ILoanFlowDbContext _context;

    public GetApprovalQueueQueryHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PaginatedList<ApprovalQueueItemDto>>> Handle(GetApprovalQueueQuery request, CancellationToken cancellationToken)
    {
        var approver = await _context.Users.FindAsync(new object[] { request.ApproverUserId }, cancellationToken);
        if (approver is null)
        {
            return Result<PaginatedList<ApprovalQueueItemDto>>.Failure("Approver user not found.", "USER_NOT_FOUND");
        }

        var query = _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .Where(l => l.Status == LoanStatus.WaitingApproval)
            .AsNoTracking();

        if (request.HideConflicts)
        {
            // Strict 4-eyes rule: hide applications reviewed by this approver
            query = query.Where(l => l.ReviewerId != request.ApproverUserId);
        }

        query = query.OrderByDescending(l => l.UpdatedAtUtc ?? l.CreatedAtUtc);

        var projected = query.Select(l => new ApprovalQueueItemDto
        {
            Id = l.Id,
            CustomerId = l.CustomerId,
            CustomerName = l.Customer != null ? l.Customer.FullName : string.Empty,
            CustomerEmail = l.Customer != null ? l.Customer.Email : string.Empty,
            Amount = l.Amount,
            Purpose = l.Purpose,
            TermMonths = l.TermMonths,
            MonthlyIncome = l.MonthlyIncome,
            Status = l.Status.ToString(),
            ReviewerId = l.ReviewerId,
            ReviewerName = l.Reviewer != null ? l.Reviewer.FullName : null,
            ReviewerNotes = l.ReviewerNotes,
            RowVersion = Convert.ToBase64String(l.RowVersion),
            CreatedAtUtc = l.CreatedAtUtc,
            SubmittedAtUtc = l.SubmittedAtUtc,
            HasConflictOfInterest = l.ReviewerId == request.ApproverUserId
        });

        var result = await PaginatedList<ApprovalQueueItemDto>.CreateAsync(
            projected,
            request.PageIndex,
            request.PageSize,
            cancellationToken);

        return Result<PaginatedList<ApprovalQueueItemDto>>.Success(result);
    }
}
