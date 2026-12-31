using CemBackend.Application.Abstractions.Caching;
using CemBackend.SharedKernel;
using MediatR;

namespace CemBackend.Application.Abstractions.Behaviors;

internal sealed class QueryCachingPipelineBehavior<TRequest, TResponse>(ICacheService cache)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICachedQuery<TResponse>
    where TResponse : class
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var cached = await cache.GetAsync<TResponse>(request.CacheKey, cancellationToken);
        if (cached is not null)
            return cached;

        var response = await next(cancellationToken);
        if (response is not null and not Result)
            await cache.SetAsync(request.CacheKey, response, request.Expiration, cancellationToken);
        return response!;
    }
}
