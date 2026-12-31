using CemBackend.Application;
using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Notes.CreateNote;
using CemBackend.Application.Notes.DeleteNote;
using CemBackend.Application.Notes.UpdateNote;
using CemBackend.Domain.Notes;
using CemBackend.Infrastructure;
using Dapper;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace CemBackend.Tests.Integration;

public sealed class NoteCommandTests
{
    [PostgresFact]
    public async Task StaleEditCannotOverwriteADeletionOrCommitAnExtraEvent()
    {
        await using var database = new TestDatabase();
        var configuration = new ConfigurationManager { ["ConnectionStrings:Database"] = database.ConnectionString };
        await using var provider = new ServiceCollection().AddApplication().AddInfrastructure(configuration)
            .BuildServiceProvider(validateScopes: true);
        await database.InitializeAsync(provider);
        await using var writer = provider.CreateAsyncScope();
        var sender = writer.ServiceProvider.GetRequiredService<ISender>();
        var id = (await sender.Send(new CreateNoteCommand("Original"))).Id;

        await using var other = provider.CreateAsyncScope();
        var notes = other.ServiceProvider.GetRequiredService<INoteRepository>();
        var title = NoteTitle.Create("Original").Value;
        Assert.Equal(id, await notes.FindIdAsync(note => note.Title == title));
        var stale = await notes.GetByIdAsync(id);
        Assert.NotNull(stale);
        Assert.True((await sender.Send(new UpdateNoteCommand(id, "Revision", null))).IsSuccess);
        Assert.True((await sender.Send(new DeleteNoteCommand(id))).IsSuccess);
        Assert.Equal(NoteErrors.NotFound, (await sender.Send(new DeleteNoteCommand(id))).Error);

        stale.Update(NoteTitle.Create("Late").Value, null, DateTime.UtcNow);
        var unitOfWork = other.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await Assert.ThrowsAsync<ConcurrencyException>(() => unitOfWork.SaveChangesAsync());

        await using var connection = new NpgsqlConnection(database.ConnectionString);
        Assert.Equal("Revision", await connection.QuerySingleAsync<string>(
            "SELECT title FROM notes WHERE deleted_at_utc IS NOT NULL"));
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>("SELECT count(*) FROM outbox_messages"));
    }
}
