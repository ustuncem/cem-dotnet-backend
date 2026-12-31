using CemBackend.SharedKernel;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CemBackend.Infrastructure.Outbox;

public sealed partial class OutboxProcessor(IServiceScopeFactory scopes, IDateTimeProvider clock,
    IOptions<OutboxOptions> options, ILogger<OutboxProcessor> logger)
{
    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        var count = 0;
        while (count < options.Value.BatchSize && await ProcessNextAsync(cancellationToken))
            count++;
        return count;
    }

    private async Task<bool> ProcessNextAsync(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var messages = await db.Set<OutboxMessage>().FromSql($"""
            SELECT * FROM outbox_messages
            WHERE next_attempt_utc <= {clock.UtcNow} AND processed_on_utc IS NULL
            ORDER BY next_attempt_utc, id
            LIMIT 1 FOR UPDATE SKIP LOCKED
            """).ToListAsync(token);
        if (messages.Count == 0)
            return false;

        var message = messages[0];
        try
        {
            // A failed handler must not leave changes in the context that records the failure.
            await using (var handlers = scopes.CreateAsyncScope())
            {
                var publisher = handlers.ServiceProvider.GetRequiredService<IPublisher>();
                await publisher.Publish(message.ReadEvent(), token);
            }
            message.Complete(clock.UtcNow);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            message.Fail(exception, clock.UtcNow, options.Value);
            LogFailure(logger, message.Id, message.Attempts, exception);
        }

        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox message {Id} failed on attempt {Attempt}")]
    private static partial void LogFailure(ILogger logger, Guid id, int attempt, Exception exception);
}
