using CemBackend.Application.Abstractions.Messaging;
using CemBackend.SharedKernel;
using FluentValidation;

namespace CemBackend.Application.Notes.UpdateNote;

public sealed record UpdateNoteCommand(Guid Id, string Title, DateOnly? DueOn) : ICommand<Result>;

internal sealed class UpdateNoteCommandValidator : AbstractValidator<UpdateNoteCommand>
{
    public UpdateNoteCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Title).ValidTitle();
    }
}
