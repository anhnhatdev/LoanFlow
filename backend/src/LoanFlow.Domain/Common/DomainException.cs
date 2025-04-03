namespace LoanFlow.Domain.Common;

public class DomainException : Exception
{
    public string ErrorCode { get; }

    public DomainException(string message, string errorCode = "DOMAIN_ERROR") : base(message)
    {
        ErrorCode = errorCode;
    }
}

public class InvalidStateTransitionException : DomainException
{
    public string FromState { get; }
    public string Action { get; }

    public InvalidStateTransitionException(string fromState, string action)
        : base($"Cannot execute action '{action}' on loan in status '{fromState}'.", "INVALID_STATE_TRANSITION")
    {
        FromState = fromState;
        Action = action;
    }
}
