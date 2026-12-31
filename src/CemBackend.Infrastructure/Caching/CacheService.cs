using System.Text.Json;
using CemBackend.Application.Abstractions.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace CemBackend.Infrastructure.Caching;

internal sealed partial class CacheService(IDistributedCache cache, ILogger<CacheService> logger) : ICacheService
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var data = await cache.GetAsync(key, cancellationToken);
            return data is null ? null : JsonSerializer.Deserialize<T>(data);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException or JsonException)
        {
            var failure = ex.GetType().Name;
            LogUnavailable(logger, failure);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken)
        where T : class
    {
        var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiration };
        try
        {
            await cache.SetAsync(key, JsonSerializer.SerializeToUtf8Bytes(value), options, cancellationToken);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            var failure = ex.GetType().Name;
            LogUnavailable(logger, failure);
        }
    }

    // Invalidation failures must reach the outbox so delivery can be retried.
    public Task RemoveAsync(string key, CancellationToken cancellationToken) => cache.RemoveAsync(key, cancellationToken);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bypassing query cache due to {Failure}")]
    private static partial void LogUnavailable(ILogger logger, string failure);
}
