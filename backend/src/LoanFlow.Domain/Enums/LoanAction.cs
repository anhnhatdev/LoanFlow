namespace LoanFlow.Domain.Enums;

public enum LoanAction
{
    Submit = 1,
    AssignReviewer = 2,
    RequestMoreDocs = 3,
    ResubmitDocs = 4,
    ProposeApprove = 5,
    ProposeReject = 6,
    Approve = 7,
    Reject = 8,
    Disburse = 9,
    Cancel = 10,
    AutoCancel = 11
}
