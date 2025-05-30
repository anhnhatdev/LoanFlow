namespace LoanFlow.Application.Common.Interfaces;

public interface IInvalidatesCache
{
    IEnumerable<string> CacheKeysToInvalidate { get; }
}
