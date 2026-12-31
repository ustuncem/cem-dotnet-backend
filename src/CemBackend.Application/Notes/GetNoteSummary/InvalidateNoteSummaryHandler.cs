using CemBackend.Application.Abstractions.Caching;
using CemBackend.Domain.Notes;
using CemBackend.Domain.Notes.Events;
using CemBackend.SharedKernel.Events;
using MediatR;

namespace CemBackend.Application.Notes.GetNoteSummary;

internal sealed class InvalidateNoteSummaryHandler(ICacheService cache) :
    INotificationHandler<NoteCreatedDomainEvent>,
    INotificationHandler<NoteUpdatedDomainEvent>,
    INotificationHandler<EntityDeletedDomainEvent>
{
    public Task Handle(NoteCreatedDomainEvent notification, CancellationToken cancellationToken) =>
        InvalidateAsync(cancellationToken);

    public Task Handle(NoteUpdatedDomainEvent notification, CancellationToken cancellationToken) =>
        InvalidateAsync(cancellationToken);

    public Task Handle(EntityDeletedDomainEvent notification, CancellationToken cancellationToken) =>
        notification.EntityType == nameof(Note) ? InvalidateAsync(cancellationToken) : Task.CompletedTask;

    private Task InvalidateAsync(CancellationToken token) => cache.RemoveAsync(GetNoteSummaryQuery.Key, token);
}
