namespace CemBackend.SharedKernel.Events;

public sealed record EntityDeletedDomainEvent(Guid EntityId, string EntityType) : IDomainEvent;
