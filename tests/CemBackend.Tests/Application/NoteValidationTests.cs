using CemBackend.Application;
using CemBackend.Application.Notes.CreateNote;
using CemBackend.Application.Notes.DeleteNote;
using CemBackend.Application.Notes.UpdateNote;
using CemBackend.Domain.Notes;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CemBackend.Tests.Application;

public sealed class NoteValidationTests
{
    [Fact]
    public async Task InvalidCommandsFailBeforeResolvingPersistence()
    {
        await using var provider = new ServiceCollection().AddApplication().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<ValidationException>(() => sender.Send(new CreateNoteCommand("  ")));
        await Assert.ThrowsAsync<ValidationException>(() => sender.Send(new CreateNoteCommand("a\0b")));
        await Assert.ThrowsAsync<ValidationException>(() =>
            sender.Send(new CreateNoteCommand(new string('a', NoteTitle.MaxLength + 1))));
        await Assert.ThrowsAsync<ValidationException>(() =>
            sender.Send(new UpdateNoteCommand(Guid.NewGuid(), " ", null)));
        await Assert.ThrowsAsync<ValidationException>(() => sender.Send(new DeleteNoteCommand(Guid.Empty)));
    }
}
