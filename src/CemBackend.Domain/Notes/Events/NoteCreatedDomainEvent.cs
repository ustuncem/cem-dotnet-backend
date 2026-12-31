using CemBackend.SharedKernel;

namespace CemBackend.Domain.Notes.Events;

public sealed record NoteCreatedDomainEvent(Guid NoteId) : IDomainEvent;
