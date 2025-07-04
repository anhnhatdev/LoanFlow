using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;

namespace LoanFlow.Domain.Entities;

public class LoanApplication : BaseEntity
{
    public Guid CustomerId { get; private set; }
    public decimal Amount { get; private set; }
    public string Purpose { get; private set; } = string.Empty;
    public int TermMonths { get; private set; }
    public decimal MonthlyIncome { get; private set; }

    public LoanStatus Status { get; private set; } = LoanStatus.Draft;

    public Guid? ReviewerId { get; private set; }
    public Guid? ApproverId { get; private set; }

    public string? ReviewerNotes { get; private set; }
    public string? ApproverNotes { get; private set; }
    public string? RejectionReason { get; private set; }
    public string? AdditionalDocsRequestedNote { get; private set; }

    public DateTime? SubmittedAtUtc { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }
    public DateTime? RejectedAtUtc { get; private set; }
    public DateTime? DisbursedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }

    // Concurrency Token
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();

    // Navigation properties
    public User? Customer { get; private set; }
    public User? Reviewer { get; private set; }
    public User? Approver { get; private set; }

    public ICollection<LoanDocument> Documents { get; private set; } = new List<LoanDocument>();
    public ICollection<LoanStatusHistory> StatusHistories { get; private set; } = new List<LoanStatusHistory>();

    private LoanApplication() { } // For EF Core

    public LoanApplication(Guid customerId, decimal amount, string purpose, int termMonths, decimal monthlyIncome)
    {
        if (amount <= 0)
            throw new DomainException("Loan amount must be greater than zero.", "INVALID_AMOUNT");

        if (termMonths <= 0 || termMonths > 120)
            throw new DomainException("Loan term must be between 1 and 120 months.", "INVALID_TERM");

        if (monthlyIncome <= 0)
            throw new DomainException("Monthly income must be greater than zero.", "INVALID_INCOME");

        CustomerId = customerId;
        Amount = amount;
        Purpose = purpose.Trim();
        TermMonths = termMonths;
        MonthlyIncome = monthlyIncome;
        Status = LoanStatus.Draft;
    }

    public void AddDocument(LoanDocument document)
    {
        if (Documents.Count >= 10)
            throw new DomainException("A loan application cannot have more than 10 attached documents.", "MAX_DOCUMENTS_REACHED");

        Documents.Add(document);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateDraft(decimal amount, string purpose, int termMonths, decimal monthlyIncome)
    {
        if (Status != LoanStatus.Draft)
            throw new DomainException("Only draft applications can be modified.", "CANNOT_MODIFY_NON_DRAFT");

        if (amount <= 0)
            throw new DomainException("Loan amount must be greater than zero.", "INVALID_AMOUNT");

        Amount = amount;
        Purpose = purpose.Trim();
        TermMonths = termMonths;
        MonthlyIncome = monthlyIncome;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetStatus(LoanStatus newStatus)
    {
        Status = newStatus;
        UpdatedAtUtc = DateTime.UtcNow;

        switch (newStatus)
        {
            case LoanStatus.Submitted:
                SubmittedAtUtc = DateTime.UtcNow;
                break;
            case LoanStatus.Approved:
                ApprovedAtUtc = DateTime.UtcNow;
                break;
            case LoanStatus.Rejected:
                RejectedAtUtc = DateTime.UtcNow;
                break;
            case LoanStatus.Disbursed:
                DisbursedAtUtc = DateTime.UtcNow;
                break;
            case LoanStatus.Cancelled:
                CancelledAtUtc = DateTime.UtcNow;
                break;
        }
    }

    public void AssignReviewer(Guid reviewerId)
    {
        ReviewerId = reviewerId;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetReviewerRemarks(string notes, string? additionalDocsNote = null)
    {
        ReviewerNotes = notes?.Trim();
        if (additionalDocsNote != null)
        {
            AdditionalDocsRequestedNote = additionalDocsNote.Trim();
        }
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public bool IsFinalState => Status is LoanStatus.Rejected or LoanStatus.Disbursed or LoanStatus.Cancelled;
    public bool CanBeCancelledByCustomer => Status is LoanStatus.Draft or LoanStatus.Submitted or LoanStatus.UnderReview or LoanStatus.PendingDocuments or LoanStatus.WaitingApproval;

    public void SetApproverDecision(Guid approverId, string? notes, string? rejectionReason = null)
    {
        ApproverId = approverId;
        ApproverNotes = notes?.Trim();
        if (!string.IsNullOrWhiteSpace(rejectionReason))
        {
            RejectionReason = rejectionReason.Trim();
        }
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
