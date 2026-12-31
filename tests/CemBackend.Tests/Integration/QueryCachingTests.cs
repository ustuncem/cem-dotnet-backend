using CemBackend.Application;
using CemBackend.Application.Notes.CreateNote;
using CemBackend.Application.Notes.GetNoteSummary;
using CemBackend.Infrastructure;
using CemBackend.Infrastructure.Outbox;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CemBackend.Tests.Integration;

public sealed class QueryCachingTests
{
    [PostgresFact]
    public async Task SummaryIsCachedUntilTheCommittedEventIsDelivered()
    {
        await using var database = new TestDatabase();
        await using var provider = Services(database, Environment.GetEnvironmentVariable("TEST_REDIS"));
        await database.InitializeAsync(provider);
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var query = new GetNoteSummaryQuery();
        var cache = provider.GetRequiredService<IDistributedCache>();
        await cache.SetStringAsync(query.CacheKey, "corrupt");
        Assert.Equal(new NoteSummary(0, 0), await sender.Send(query));
        await sender.Send(new CreateNoteCommand("Scheduled", new DateOnly(2032, 2, 29)));
        Assert.Equal(new NoteSummary(0, 0), await sender.Send(query));

        Assert.Equal(1, await provider.GetRequiredService<OutboxProcessor>().ProcessBatchAsync(default));
        Assert.Null(await cache.GetAsync(query.CacheKey));
        Assert.Equal(new NoteSummary(1, 1), await sender.Send(query));
    }

    [PostgresFact]
    public async Task UnavailableRedisDoesNotBreakDatabaseReads()
    {
        await using var database = new TestDatabase();
        await using var provider = Services(database,
            "127.0.0.1:1,connectTimeout=150,syncTimeout=150,asyncTimeout=150,connectRetry=1,abortConnect=true");
        await database.InitializeAsync(provider);
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        Assert.Equal(new NoteSummary(0, 0), await sender.Send(new GetNoteSummaryQuery()));
    }

    private static ServiceProvider Services(TestDatabase database, string? redis)
    {
        var configuration = new ConfigurationManager
        {
            ["ConnectionStrings:Database"] = database.ConnectionString,
            ["ConnectionStrings:Redis"] = redis
        };
        var prefix = $"tests:{Guid.NewGuid():N}:";
        return new ServiceCollection().AddApplication().AddInfrastructure(configuration)
            .PostConfigure<RedisCacheOptions>(options => options.InstanceName = prefix)
            .BuildServiceProvider(validateScopes: true);
    }
}
