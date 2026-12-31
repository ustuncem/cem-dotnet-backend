using CemBackend.Domain.Notes;
using FluentValidation;

namespace CemBackend.Application.Notes.CreateNote;

internal sealed class CreateNoteCommandValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteCommandValidator() =>
        RuleFor(command => command.Title).Must(title => NoteTitle.Create(title).IsSuccess)
            .WithErrorCode(NoteErrors.InvalidTitle.Code).WithMessage(NoteErrors.InvalidTitle.Description);
}
