namespace LoanFlow.Application.Features.Admin.DTOs;

public class AdminDashboardDto
{
    public int TotalApplications { get; set; }
    public decimal TotalRequestedVolume { get; set; }
    public decimal TotalDisbursedVolume { get; set; }
    public int PendingReviewsCount { get; set; }
    public int WaitingApprovalsCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public int DisbursedCount { get; set; }
    public int AutoCancelledCount { get; set; }
    public IDictionary<string, int> StatusDistribution { get; set; } = new Dictionary<string, int>();
    public ICollection<ReviewerWorkloadDto> ReviewerWorkloads { get; set; } = new List<ReviewerWorkloadDto>();
}

public class ReviewerWorkloadDto
{
    public Guid ReviewerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int ActiveLoansCount { get; set; }
}
