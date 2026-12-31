using CemBackend.Application.Abstractions.Messaging;

namespace CemBackend.Application.Abstractions.Caching;

public interface ICachedQuery<out TResponse> : IQuery<TResponse> where TResponse : class
{
    string CacheKey { get; }
    TimeSpan Expiration { get; }
}
