namespace LoanFlow.Application.Features.Loans.DTOs;

public class LoanApplicationDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public int TermMonths { get; set; }
    public decimal MonthlyIncome { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid? ReviewerId { get; set; }
    public string? ReviewerName { get; set; }
    public Guid? ApproverId { get; set; }
    public string? ApproverName { get; set; }
    public string? ReviewerNotes { get; set; }
    public string? ApproverNotes { get; set; }
    public string? RejectionReason { get; set; }
    public string? AdditionalDocsRequestedNote { get; set; }
    public string RowVersion { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    public DateTime? DisbursedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}
