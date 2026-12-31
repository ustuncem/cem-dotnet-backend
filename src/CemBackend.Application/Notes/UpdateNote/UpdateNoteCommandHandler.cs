using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Abstractions.Messaging;
using CemBackend.Domain.Notes;
using CemBackend.SharedKernel;

namespace CemBackend.Application.Notes.UpdateNote;

internal sealed class UpdateNoteCommandHandler(INoteRepository notes, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    : ICommandHandler<UpdateNoteCommand, Result>
{
    public async Task<Result> Handle(UpdateNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await notes.GetByIdAsync(request.Id, cancellationToken);
        if (note is null)
            return Result.Failure(NoteErrors.NotFound);

        var result = note.Update(NoteTitle.Create(request.Title).Value, request.DueOn, clock.UtcNow);
        if (result.IsSuccess)
            await unitOfWork.SaveChangesAsync(cancellationToken);
        return result;
    }
}
