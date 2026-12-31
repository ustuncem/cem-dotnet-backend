namespace CemBackend.Infrastructure.Outbox;

public sealed class OutboxOptions
{
    public int IntervalInSeconds { get; init; } = 5;
    public int BatchSize { get; init; } = 20;
    public int MaxAttempts { get; init; } = 5;
    public int RetryDelaySeconds { get; init; } = 30;
}
