using LoanFlow.Domain.Common;
using LoanFlow.Domain.Enums;

namespace LoanFlow.Domain.StateMachine;

public static class LoanStateMachine
{
    private static readonly Dictionary<(LoanStatus Current, LoanAction Action), LoanStatus> Transitions = new()
    {
        // From Draft
        { (LoanStatus.Draft, LoanAction.Submit), LoanStatus.Submitted },
        { (LoanStatus.Draft, LoanAction.Cancel), LoanStatus.Cancelled },

        // From Submitted
        { (LoanStatus.Submitted, LoanAction.AssignReviewer), LoanStatus.UnderReview },
        { (LoanStatus.Submitted, LoanAction.Cancel), LoanStatus.Cancelled },

        // From UnderReview
        { (LoanStatus.UnderReview, LoanAction.RequestMoreDocs), LoanStatus.PendingDocuments },
        { (LoanStatus.UnderReview, LoanAction.ProposeApprove), LoanStatus.WaitingApproval },
        { (LoanStatus.UnderReview, LoanAction.ProposeReject), LoanStatus.WaitingApproval }, // DD-01: ProposeReject goes to WaitingApproval
        { (LoanStatus.UnderReview, LoanAction.Cancel), LoanStatus.Cancelled },

        // From PendingDocuments
        { (LoanStatus.PendingDocuments, LoanAction.ResubmitDocs), LoanStatus.UnderReview },
        { (LoanStatus.PendingDocuments, LoanAction.AutoCancel), LoanStatus.Cancelled }, // DD-04: AutoCancel for overdue docs
        { (LoanStatus.PendingDocuments, LoanAction.Cancel), LoanStatus.Cancelled },

        // From WaitingApproval
        { (LoanStatus.WaitingApproval, LoanAction.Approve), LoanStatus.Approved },
        { (LoanStatus.WaitingApproval, LoanAction.Reject), LoanStatus.Rejected },
        { (LoanStatus.WaitingApproval, LoanAction.Cancel), LoanStatus.Cancelled },

        // From Approved
        { (LoanStatus.Approved, LoanAction.Disburse), LoanStatus.Disbursed }
    };

    public static bool CanTransition(LoanStatus currentStatus, LoanAction action)
    {
        return Transitions.ContainsKey((currentStatus, action));
    }

    public static LoanStatus GetNextStatus(LoanStatus currentStatus, LoanAction action)
    {
        if (Transitions.TryGetValue((currentStatus, action), out var nextStatus))
        {
            return nextStatus;
        }

        throw new InvalidStateTransitionException(currentStatus.ToString(), action.ToString());
    }

    public static IReadOnlyCollection<LoanAction> GetAllowedActions(LoanStatus currentStatus)
    {
        return Transitions
            .Where(t => t.Key.Current == currentStatus)
            .Select(t => t.Key.Action)
            .ToList()
            .AsReadOnly();
    }
}
