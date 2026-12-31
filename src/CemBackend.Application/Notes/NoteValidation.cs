using CemBackend.Domain.Notes;
using FluentValidation;

namespace CemBackend.Application.Notes;

internal static class NoteValidation
{
    public static void ValidTitle<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(title => NoteTitle.Create(title).IsSuccess)
            .WithErrorCode(NoteErrors.InvalidTitle.Code).WithMessage(NoteErrors.InvalidTitle.Description);
}
