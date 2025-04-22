namespace LoanFlow.Domain.Enums;

public enum LoanStatus
{
    Draft = 1,
    Submitted = 2,
    UnderReview = 3,
    PendingDocuments = 4,
    WaitingApproval = 5,
    Approved = 6,
    Rejected = 7,
    Disbursed = 8,
    Cancelled = 9
}
