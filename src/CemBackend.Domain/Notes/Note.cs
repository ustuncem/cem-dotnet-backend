using CemBackend.Domain.Notes.Events;
using CemBackend.SharedKernel;

namespace CemBackend.Domain.Notes;

public sealed class Note : Entity
{
    private Note(NoteTitle title, DateOnly? dueOn, DateTime createdAtUtc)
    {
        Title = title;
        DueOn = dueOn;
        CreatedAtUtc = createdAtUtc;
    }

    public NoteTitle Title { get; private set; }
    public DateOnly? DueOn { get; private set; }

    public static Note Create(NoteTitle title, DateOnly? dueOn, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(title);
        var note = new Note(title, dueOn, utcNow);
        note.RaiseDomainEvent(new NoteCreatedDomainEvent(note.Id));
        return note;
    }

    public Result Update(NoteTitle title, DateOnly? dueOn, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (DeletedAtUtc.HasValue)
            return Result.Failure(NoteErrors.NotFound);

        if (Title != title || DueOn != dueOn)
        {
            Title = title;
            DueOn = dueOn;
            UpdatedAtUtc = utcNow;
            RaiseDomainEvent(new NoteUpdatedDomainEvent(Id));
        }

        return Result.Success();
    }
}
