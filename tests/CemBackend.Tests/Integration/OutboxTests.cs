using CemBackend.Application;
using CemBackend.Application.Notes.CreateNote;
using CemBackend.Domain.Notes.Events;
using CemBackend.Infrastructure;
using CemBackend.Infrastructure.Outbox;
using CemBackend.SharedKernel;
using Dapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace CemBackend.Tests.Integration;

public sealed class OutboxTests
{
    private readonly Clock clock = new();
    private readonly Handler handler = new();

    [PostgresFact]
    public async Task RollbackDiscardsBothTheWriteAndTheEvent()
    {
        await using var database = new TestDatabase();
        await using var services = await StartAsync(database);
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CreateNoteCommand("Rollback"));
        Assert.Equal(0, handler.Calls);
        await transaction.RollbackAsync();

        await using var connection = new NpgsqlConnection(database.ConnectionString);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM notes"));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM outbox_messages"));
    }

    [PostgresFact]
    public async Task RetryingAFailedSavePersistsExactlyOneEvent()
    {
        await using var database = new TestDatabase();
        await using var services = await StartAsync(database);
        await using var scope = services.CreateAsyncScope();
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.ExecuteAsync("ALTER TABLE notes ADD CONSTRAINT reject_write CHECK (false)");
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        await Assert.ThrowsAsync<DbUpdateException>(() => sender.Send(new CreateNoteCommand("Retry")));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM outbox_messages"));

        await connection.ExecuteAsync("ALTER TABLE notes DROP CONSTRAINT reject_write");
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().SaveChangesAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM notes"));
        Assert.Equal(1, await services.GetRequiredService<OutboxProcessor>().ProcessBatchAsync(default));
        Assert.Equal(1, handler.Calls);
    }

    [PostgresFact]
    public async Task FailedDeliveryIsRetriedAfterDelayAndSuccessIsFinal()
    {
        await using var database = new TestDatabase();
        await using var services = await StartAsync(database);
        var processor = services.GetRequiredService<OutboxProcessor>();
        var id = await CreateAsync(services);
        Assert.Equal(0, handler.Calls);
        handler.Fail = true;
        Assert.Equal(1, await processor.ProcessBatchAsync(default));
        Assert.Equal(0, await processor.ProcessBatchAsync(default));
        handler.Fail = false;
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        Assert.Equal(1, await processor.ProcessBatchAsync(default));
        Assert.Equal(0, await processor.ProcessBatchAsync(default));
        Assert.Equal(id, handler.NoteId);
        Assert.Equal(2, handler.Calls);
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        Assert.Equal(2, await connection.QuerySingleAsync<int>(
            "SELECT attempts FROM outbox_messages WHERE processed_on_utc IS NOT NULL AND error IS NULL"));
    }

    [PostgresFact]
    public async Task LockedMessagesAreSkippedAndExhaustedFailuresAreRetained()
    {
        await using var database = new TestDatabase();
        await using var services = await StartAsync(database);
        var processor = services.GetRequiredService<OutboxProcessor>();
        await CreateAsync(services);
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync("SELECT * FROM outbox_messages FOR UPDATE", transaction: transaction);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        Assert.Equal(0, await processor.ProcessBatchAsync(timeout.Token));
        await transaction.RollbackAsync();

        handler.Fail = true;
        Assert.Equal(1, await processor.ProcessBatchAsync(default));
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        Assert.Equal(1, await processor.ProcessBatchAsync(default));
        clock.UtcNow = clock.UtcNow.AddDays(1);
        Assert.Equal(0, await processor.ProcessBatchAsync(default));
        Assert.Equal(2, await connection.QuerySingleAsync<int>(
            "SELECT attempts FROM outbox_messages WHERE processed_on_utc IS NULL AND error IS NOT NULL"));
    }

    private async Task<ServiceProvider> StartAsync(TestDatabase database)
    {
        var configuration = new ConfigurationManager
        {
            ["ConnectionStrings:Database"] = database.ConnectionString,
            ["Outbox:MaxAttempts"] = "2"
        };
        var services = new ServiceCollection().AddLogging().AddApplication().AddInfrastructure(configuration)
            .AddSingleton<IDateTimeProvider>(clock)
            .AddSingleton<INotificationHandler<NoteCreatedDomainEvent>>(handler)
            .BuildServiceProvider(validateScopes: true);
        await database.InitializeAsync(services);
        return services;
    }

    private static async Task<Guid> CreateAsync(IServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        return (await sender.Send(new CreateNoteCommand("Committed"))).Id;
    }

    private sealed class Clock : IDateTimeProvider
    {
        public DateTime UtcNow { get; set; } = DateTime.UnixEpoch;
    }

    private sealed class Handler : INotificationHandler<NoteCreatedDomainEvent>
    {
        public bool Fail { get; set; }
        public int Calls { get; private set; }
        public Guid NoteId { get; private set; }

        public Task Handle(NoteCreatedDomainEvent notification, CancellationToken cancellationToken)
        {
            Calls++;
            NoteId = notification.NoteId;
            return Fail ? Task.FromException(new InvalidOperationException()) : Task.CompletedTask;
        }
    }
}
