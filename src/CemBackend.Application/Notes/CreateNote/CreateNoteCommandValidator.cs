using FluentValidation;

namespace CemBackend.Application.Notes.CreateNote;

internal sealed class CreateNoteCommandValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteCommandValidator() =>
        RuleFor(command => command.Title).ValidTitle();
}
