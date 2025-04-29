using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Common.Models;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Loans.Queries.GetLoans;

public record GetLoansQuery(
    Guid CurrentUserId,
    LoanStatus? Status = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string? SearchTerm = null,
    string? SortBy = null,
    bool SortDescending = true,
    int PageIndex = 1,
    int PageSize = 10
) : IRequest<Result<PaginatedList<LoanApplicationDto>>>;

public class GetLoansQueryHandler : IRequestHandler<GetLoansQuery, Result<PaginatedList<LoanApplicationDto>>>
{
    private readonly ILoanFlowDbContext _context;

    public GetLoansQueryHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PaginatedList<LoanApplicationDto>>> Handle(GetLoansQuery request, CancellationToken cancellationToken)
    {
        var currentUser = await _context.Users.FindAsync(new object[] { request.CurrentUserId }, cancellationToken);
        if (currentUser is null)
        {
            return Result<PaginatedList<LoanApplicationDto>>.Failure("User not found.", "USER_NOT_FOUND");
        }

        var query = _context.LoanApplications
            .Include(l => l.Customer)
            .Include(l => l.Reviewer)
            .Include(l => l.Approver)
            .AsNoTracking();

        // Role-based visibility
        if (currentUser.Role == UserRole.Customer)
        {
            query = query.Where(l => l.CustomerId == currentUser.Id);
        }
        else if (currentUser.Role == UserRole.Reviewer)
        {
            // Reviewers see assigned or unassigned submitted applications
            query = query.Where(l => l.ReviewerId == currentUser.Id || (l.Status == LoanStatus.Submitted && l.ReviewerId == null));
        }

        // Filters
        if (request.Status.HasValue)
        {
            query = query.Where(l => l.Status == request.Status.Value);
        }

        if (request.MinAmount.HasValue)
        {
            query = query.Where(l => l.Amount >= request.MinAmount.Value);
        }

        if (request.MaxAmount.HasValue)
        {
            query = query.Where(l => l.Amount <= request.MaxAmount.Value);
        }

        if (request.FromDate.HasValue)
        {
            query = query.Where(l => l.CreatedAtUtc >= request.FromDate.Value);
        }

        if (request.ToDate.HasValue)
        {
            query = query.Where(l => l.CreatedAtUtc <= request.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(l => (l.Customer != null && l.Customer.FullName.ToLower().Contains(term))
                                  || l.Purpose.ToLower().Contains(term));
        }

        // Sorting
        query = request.SortBy?.ToLower() switch
        {
            "amount" => request.SortDescending ? query.OrderByDescending(l => l.Amount) : query.OrderBy(l => l.Amount),
            "status" => request.SortDescending ? query.OrderByDescending(l => l.Status) : query.OrderBy(l => l.Status),
            _ => request.SortDescending ? query.OrderByDescending(l => l.CreatedAtUtc) : query.OrderBy(l => l.CreatedAtUtc)
        };

        var projected = query.Select(l => new LoanApplicationDto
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
            ApproverId = l.ApproverId,
            ApproverName = l.Approver != null ? l.Approver.FullName : null,
            ReviewerNotes = l.ReviewerNotes,
            ApproverNotes = l.ApproverNotes,
            RejectionReason = l.RejectionReason,
            AdditionalDocsRequestedNote = l.AdditionalDocsRequestedNote,
            RowVersion = Convert.ToBase64String(l.RowVersion),
            CreatedAtUtc = l.CreatedAtUtc,
            SubmittedAtUtc = l.SubmittedAtUtc,
            ApprovedAtUtc = l.ApprovedAtUtc,
            RejectedAtUtc = l.RejectedAtUtc,
            DisbursedAtUtc = l.DisbursedAtUtc,
            CancelledAtUtc = l.CancelledAtUtc
        });

        var result = await PaginatedList<LoanApplicationDto>.CreateAsync(
            projected,
            request.PageIndex,
            request.PageSize,
            cancellationToken);

        return Result<PaginatedList<LoanApplicationDto>>.Success(result);
    }
}
