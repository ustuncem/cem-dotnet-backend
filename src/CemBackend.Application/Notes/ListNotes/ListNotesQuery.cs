using CemBackend.Application.Abstractions.Messaging;
using CemBackend.Application.Notes.GetNote;
using CemBackend.Domain.Notes;
using FluentValidation;

namespace CemBackend.Application.Notes.ListNotes;

public sealed record ListNotesQuery(string? Search, DateOnly? DueOn, int Page, int PageSize) : IQuery<NotePage>;

public sealed record NotePage(IReadOnlyList<NoteResponse> Items, int Page, bool HasMore);

internal sealed class ListNotesQueryValidator : AbstractValidator<ListNotesQuery>
{
    public ListNotesQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.Search).MaximumLength(NoteTitle.MaxLength)
            .Must(value => value?.Contains('\0') != true);
    }
}
