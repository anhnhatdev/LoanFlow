using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Domain.Entities;
using LoanFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Infrastructure.Services;

public class ReviewerAssignmentService : IReviewerAssignmentService
{
    private readonly ILoanFlowDbContext _context;

    public ReviewerAssignmentService(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetNextAvailableReviewerAsync(CancellationToken cancellationToken = default)
    {
        // DD-03: Active workload includes loans currently in UnderReview or PendingDocuments
        var activeStatuses = new[] { LoanStatus.UnderReview, LoanStatus.PendingDocuments };

        var reviewers = await _context.Users
            .Where(u => u.Role == UserRole.Reviewer && u.IsActive)
            .Select(u => new
            {
                Reviewer = u,
                ActiveLoanCount = _context.LoanApplications
                    .Count(l => l.ReviewerId == u.Id && activeStatuses.Contains(l.Status))
            })
            .OrderBy(r => r.ActiveLoanCount)
            .ThenBy(r => r.Reviewer.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return reviewers.FirstOrDefault()?.Reviewer;
    }
}
