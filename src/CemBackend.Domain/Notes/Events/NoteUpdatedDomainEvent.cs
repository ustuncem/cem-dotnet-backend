using CemBackend.SharedKernel;

namespace CemBackend.Domain.Notes.Events;

public sealed record NoteUpdatedDomainEvent(Guid NoteId) : IDomainEvent;
