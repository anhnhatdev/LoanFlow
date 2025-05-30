using LoanFlow.Application.Common.Interfaces;
using LoanFlow.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LoanFlow.Application.Common.Behaviors;

public class CacheInvalidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<CacheInvalidationBehavior<TRequest, TResponse>> _logger;

    public CacheInvalidationBehavior(ICacheService cacheService, ILogger<CacheInvalidationBehavior<TRequest, TResponse>> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();

        if (request is IInvalidatesCache invalidator)
        {
            var isSuccess = response switch
            {
                Result result => result.IsSuccess,
                _ => true
            };

            if (isSuccess)
            {
                foreach (var key in invalidator.CacheKeysToInvalidate)
                {
                    _logger.LogInformation("Invalidating cache key '{Key}' following command execution.", key);
                    await _cacheService.RemoveAsync(key, cancellationToken);
                }
            }
        }

        return response;
    }
}
