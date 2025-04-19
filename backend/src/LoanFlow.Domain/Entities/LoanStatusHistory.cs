using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;

namespace LoanFlow.Domain.Entities;

public class LoanStatusHistory : BaseEntity
{
    public Guid LoanApplicationId { get; private set; }
    public LoanStatus FromStatus { get; private set; }
    public LoanStatus ToStatus { get; private set; }
    public LoanAction Action { get; private set; }
    public Guid? ChangedByUserId { get; private set; }
    public string ChangedByActor { get; private set; } = "SYSTEM";
    public DateTime ChangedAtUtc { get; private set; } = DateTime.UtcNow;
    public string Note { get; private set; } = string.Empty;

    // Navigation
    public LoanApplication? LoanApplication { get; private set; }
    public User? ChangedByUser { get; private set; }

    private LoanStatusHistory() { } // For EF Core

    public LoanStatusHistory(
        Guid loanApplicationId,
        LoanStatus fromStatus,
        LoanStatus toStatus,
        LoanAction action,
        Guid? changedByUserId,
        string changedByActor,
        string note)
    {
        LoanApplicationId = loanApplicationId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Action = action;
        ChangedByUserId = changedByUserId;
        ChangedByActor = string.IsNullOrWhiteSpace(changedByActor) ? "SYSTEM" : changedByActor.Trim();
        ChangedAtUtc = DateTime.UtcNow;
        Note = note?.Trim() ?? string.Empty;
    }
}
