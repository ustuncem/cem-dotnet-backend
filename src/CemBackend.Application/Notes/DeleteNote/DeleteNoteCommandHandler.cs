using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Abstractions.Messaging;
using CemBackend.Domain.Notes;
using CemBackend.SharedKernel;

namespace CemBackend.Application.Notes.DeleteNote;

internal sealed class DeleteNoteCommandHandler(INoteRepository notes, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    : ICommandHandler<DeleteNoteCommand, Result>
{
    public async Task<Result> Handle(DeleteNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await notes.GetByIdAsync(request.Id, cancellationToken);
        if (note is null)
            return Result.Failure(NoteErrors.NotFound);

        notes.Delete(note, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
