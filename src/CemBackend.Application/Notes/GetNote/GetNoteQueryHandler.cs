using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Abstractions.Messaging;
using Dapper;

namespace CemBackend.Application.Notes.GetNote;

internal sealed class GetNoteQueryHandler(IDbConnectionFactory factory)
    : IQueryHandler<GetNoteQuery, NoteResponse?>
{
    public async Task<NoteResponse?> Handle(GetNoteQuery request, CancellationToken cancellationToken)
    {
        await using var connection = await factory.OpenAsync(cancellationToken);
        var command = new CommandDefinition(
            "SELECT id, title, due_on AS DueOn FROM notes WHERE id = @Id AND deleted_at_utc IS NULL",
            new { request.Id }, cancellationToken: cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<NoteResponse>(command);
    }
}
