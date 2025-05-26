using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;

namespace LoanFlow.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid LoanApplicationId { get; private set; }
    public NotificationType Type { get; private set; }
    public string RecipientEmail { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; } = NotificationStatus.Pending;
    public DateTime? SentAtUtc { get; private set; }
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }

    // Navigation
    public LoanApplication? LoanApplication { get; private set; }

    private Notification() { } // For EF Core

    public Notification(Guid loanApplicationId, NotificationType type, string recipientEmail, string subject, string body)
    {
        LoanApplicationId = loanApplicationId;
        Type = type;
        RecipientEmail = recipientEmail.Trim().ToLowerInvariant();
        Subject = subject.Trim();
        Body = body;
        Status = NotificationStatus.Pending;
        RetryCount = 0;
    }

    public void MarkAsSent()
    {
        Status = NotificationStatus.Sent;
        SentAtUtc = DateTime.UtcNow;
        LastError = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecordFailure(string error)
    {
        RetryCount++;
        LastError = error;
        Status = NotificationStatus.Failed;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
