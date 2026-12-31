using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Abstractions.Messaging;
using CemBackend.Domain.Notes;
using CemBackend.SharedKernel;

namespace CemBackend.Application.Notes.CreateNote;

internal sealed class CreateNoteCommandHandler(INoteRepository notes, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    : ICommandHandler<CreateNoteCommand, CreateNoteResponse>
{
    public async Task<CreateNoteResponse> Handle(CreateNoteCommand request, CancellationToken cancellationToken)
    {
        var note = Note.Create(NoteTitle.Create(request.Title).Value, request.DueOn, clock.UtcNow);
        notes.Add(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CreateNoteResponse(note.Id);
    }
}
