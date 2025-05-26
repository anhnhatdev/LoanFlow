namespace LoanFlow.Domain.Enums;

public enum NotificationType
{
    LoanSubmitted = 1,
    DocumentsRequested = 2,
    DocumentsResubmitted = 3,
    LoanApproved = 4,
    LoanRejected = 5,
    LoanDisbursed = 6,
    LoanAutoCancelled = 7
}

public enum NotificationStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3
}
