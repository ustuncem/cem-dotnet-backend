using CemBackend.Application.Abstractions.Messaging;
using CemBackend.SharedKernel;
using FluentValidation;

namespace CemBackend.Application.Notes.DeleteNote;

public sealed record DeleteNoteCommand(Guid Id) : ICommand<Result>;

internal sealed class DeleteNoteCommandValidator : AbstractValidator<DeleteNoteCommand>
{
    public DeleteNoteCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}
