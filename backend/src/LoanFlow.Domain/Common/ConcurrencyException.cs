namespace LoanFlow.Domain.Common;

public class ConcurrencyException : DomainException
{
    public ConcurrencyException(string message = "The record was modified or reviewed by another user concurrently. Please reload and try again.")
        : base(message, "CONCURRENCY_CONFLICT")
    {
    }
}
