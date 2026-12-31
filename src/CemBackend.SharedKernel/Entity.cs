using CemBackend.SharedKernel.Events;

namespace CemBackend.SharedKernel;

public abstract class Entity
{
    private readonly List<IDomainEvent> events = [];

    public Guid Id { get; protected init; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; protected init; }
    public DateTime? UpdatedAtUtc { get; protected set; }
    public DateTime? DeletedAtUtc { get; private set; }

    public void Delete(DateTime utcNow)
    {
        if (DeletedAtUtc.HasValue)
            return;

        DeletedAtUtc = utcNow;
        RaiseDomainEvent(new EntityDeletedDomainEvent(Id, GetType().Name));
    }

    protected void RaiseDomainEvent(IDomainEvent domainEvent) => events.Add(domainEvent);

    public IReadOnlyList<IDomainEvent> GetDomainEvents() => events.AsReadOnly();

    public void ClearDomainEvents() => events.Clear();

    public IDomainEvent[] DequeueDomainEvents()
    {
        var pending = events.ToArray();
        events.Clear();
        return pending;
    }
}
