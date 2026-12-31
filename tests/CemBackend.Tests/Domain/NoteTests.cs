using CemBackend.Domain.Notes;
using CemBackend.Domain.Notes.Events;
using CemBackend.SharedKernel.Events;
using Xunit;

namespace CemBackend.Tests.Domain;

public sealed class NoteTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("a\0b")]
    public void InvalidTitlesCannotBeConstructed(string? title) =>
        Assert.Equal(NoteErrors.InvalidTitle, NoteTitle.Create(title).Error);

    [Fact]
    public void ChangesRaiseOneEventAndDeletionIsFinal()
    {
        var start = DateTime.UnixEpoch;
        var title = NoteTitle.Create("  First note  ").Value;
        var note = Note.Create(title, null, start);
        Assert.Equal("First note", note.Title.Value);
        Assert.Equal(start, note.CreatedAtUtc);
        Assert.Equal(new NoteCreatedDomainEvent(note.Id), Assert.Single(note.GetDomainEvents()));
        note.ClearDomainEvents();

        Assert.True(note.Update(NoteTitle.Create("First note").Value, null, start).IsSuccess);
        Assert.Empty(note.GetDomainEvents());
        var due = new DateOnly(2030, 1, 2);
        Assert.True(note.Update(title, due, start.AddMinutes(1)).IsSuccess);
        Assert.Equal(due, note.DueOn);
        Assert.Equal(start.AddMinutes(1), note.UpdatedAtUtc);
        Assert.Equal(new NoteUpdatedDomainEvent(note.Id), Assert.Single(note.GetDomainEvents()));
        note.ClearDomainEvents();

        note.Delete(start.AddMinutes(2));
        note.Delete(start.AddMinutes(3));
        Assert.Equal(start.AddMinutes(2), note.DeletedAtUtc);
        Assert.Equal(NoteErrors.NotFound, note.Update(title, null, start.AddMinutes(4)).Error);
        Assert.Equal(new EntityDeletedDomainEvent(note.Id, nameof(Note)), Assert.Single(note.GetDomainEvents()));
    }
}
