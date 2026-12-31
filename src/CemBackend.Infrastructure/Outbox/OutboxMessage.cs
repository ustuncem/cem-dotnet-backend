using System.Text.Json;
using CemBackend.Domain.Notes;
using CemBackend.SharedKernel;

namespace CemBackend.Infrastructure.Outbox;

internal sealed class OutboxMessage
{
    // Only deserialize event types shipped with the application.
    private static readonly Dictionary<string, Type> EventTypes = new[] { typeof(Note).Assembly, typeof(Entity).Assembly }
        .SelectMany(assembly => assembly.GetTypes())
        .Where(type => !type.IsAbstract && !type.ContainsGenericParameters && typeof(IDomainEvent).IsAssignableFrom(type))
        .ToDictionary(type => type.FullName!, StringComparer.Ordinal);

    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required DateTime OccurredOnUtc { get; init; }
    public required string EventType { get; init; }
    public required string Content { get; init; }
    public DateTime? ProcessedOnUtc { get; private set; }
    public DateTime? NextAttemptUtc { get; private set; }
    public int Attempts { get; private set; }
    public string? Error { get; private set; }

    public static OutboxMessage Create(IDomainEvent domainEvent, DateTime now) => new()
    {
        OccurredOnUtc = now,
        NextAttemptUtc = now,
        EventType = domainEvent.GetType().FullName!,
        Content = JsonSerializer.Serialize(domainEvent, domainEvent.GetType())
    };

    public IDomainEvent ReadEvent() =>
        JsonSerializer.Deserialize(Content, EventTypes[EventType]) as IDomainEvent
            ?? throw new JsonException("Missing domain event.");

    public void Complete(DateTime now)
    {
        Attempts++;
        ProcessedOnUtc = now;
        Error = null;
        NextAttemptUtc = null;
    }

    public void Fail(Exception exception, DateTime now, OutboxOptions options)
    {
        Attempts++;
        Error = exception.GetType().Name;
        NextAttemptUtc = Attempts < options.MaxAttempts ? now.AddSeconds(options.RetryDelaySeconds) : null;
    }
}
