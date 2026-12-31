using CemBackend.SharedKernel;

namespace CemBackend.Domain.Notes;

public sealed record NoteTitle
{
    public const int MaxLength = 200;

    private NoteTitle(string value) => Value = value;

    public string Value { get; }

    public static Result<NoteTitle> Create(string? title) =>
        string.IsNullOrWhiteSpace(title) || title.Length > MaxLength || title.Contains('\0')
            ? Result.Failure<NoteTitle>(NoteErrors.InvalidTitle)
            : Result.Success(new NoteTitle(title.Trim()));
}
