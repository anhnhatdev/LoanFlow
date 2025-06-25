using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Application.Features.Admin.DTOs;
using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LoanFlow.Application.Features.Admin.Queries.GetDashboardMetrics;

public record GetDashboardMetricsQuery : IRequest<Result<AdminDashboardDto>>;

public class GetDashboardMetricsQueryHandler : IRequestHandler<GetDashboardMetricsQuery, Result<AdminDashboardDto>>
{
    private readonly ILoanFlowDbContext _context;

    public GetDashboardMetricsQueryHandler(ILoanFlowDbContext context)
    {
        _context = context;
    }

    public async Task<Result<AdminDashboardDto>> Handle(GetDashboardMetricsQuery request, CancellationToken cancellationToken)
    {
        var loans = await _context.LoanApplications
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var totalApps = loans.Count;
        var totalRequested = loans.Sum(l => l.Amount);
        var totalDisbursed = loans.Where(l => l.Status == LoanStatus.Disbursed).Sum(l => l.Amount);

        var statusDistribution = Enum.GetValues<LoanStatus>()
            .ToDictionary(
                s => s.ToString(),
                s => loans.Count(l => l.Status == s)
            );

        var activeReviewerStatuses = new[] { LoanStatus.UnderReview, LoanStatus.PendingDocuments };
        var reviewers = await _context.Users
            .Where(u => u.Role == UserRole.Reviewer)
            .AsNoTracking()
            .Select(u => new ReviewerWorkloadDto
            {
                ReviewerId = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                ActiveLoansCount = _context.LoanApplications.Count(l => l.ReviewerId == u.Id && activeReviewerStatuses.Contains(l.Status))
            })
            .ToListAsync(cancellationToken);

        var dto = new AdminDashboardDto
        {
            TotalApplications = totalApps,
            TotalRequestedVolume = totalRequested,
            TotalDisbursedVolume = totalDisbursed,
            PendingReviewsCount = statusDistribution.GetValueOrDefault(LoanStatus.UnderReview.ToString(), 0) + statusDistribution.GetValueOrDefault(LoanStatus.Submitted.ToString(), 0),
            WaitingApprovalsCount = statusDistribution.GetValueOrDefault(LoanStatus.WaitingApproval.ToString(), 0),
            ApprovedCount = statusDistribution.GetValueOrDefault(LoanStatus.Approved.ToString(), 0),
            RejectedCount = statusDistribution.GetValueOrDefault(LoanStatus.Rejected.ToString(), 0),
            DisbursedCount = statusDistribution.GetValueOrDefault(LoanStatus.Disbursed.ToString(), 0),
            AutoCancelledCount = statusDistribution.GetValueOrDefault(LoanStatus.Cancelled.ToString(), 0),
            StatusDistribution = statusDistribution,
            ReviewerWorkloads = reviewers
        };

        return Result<AdminDashboardDto>.Success(dto);
    }
}
