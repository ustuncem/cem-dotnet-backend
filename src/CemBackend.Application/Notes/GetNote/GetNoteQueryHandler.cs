using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Abstractions.Messaging;
using CemBackend.Domain.Notes;
using CemBackend.SharedKernel;
using Dapper;

namespace CemBackend.Application.Notes.GetNote;

internal sealed class GetNoteQueryHandler(IDbConnectionFactory factory)
    : IQueryHandler<GetNoteQuery, Result<NoteResponse>>
{
    public async Task<Result<NoteResponse>> Handle(GetNoteQuery request, CancellationToken cancellationToken)
    {
        await using var connection = await factory.OpenAsync(cancellationToken);
        var command = new CommandDefinition(
            "SELECT id, title, due_on AS DueOn FROM notes WHERE id = @Id AND deleted_at_utc IS NULL",
            new { request.Id }, cancellationToken: cancellationToken);
        var note = await connection.QuerySingleOrDefaultAsync<NoteResponse>(command);
        return note is null ? Result.Failure<NoteResponse>(NoteErrors.NotFound) : Result.Success(note);
    }
}
