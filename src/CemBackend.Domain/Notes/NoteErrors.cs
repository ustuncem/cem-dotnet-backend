using CemBackend.SharedKernel;

namespace CemBackend.Domain.Notes;

public static class NoteErrors
{
    public static readonly DomainError InvalidTitle = DomainError.Validation("Notes.InvalidTitle",
        $"A title must contain text, have at most {NoteTitle.MaxLength} characters and contain no null characters.");

    public static readonly DomainError NotFound = DomainError.NotFound("not_found", "The note was not found.");
}
