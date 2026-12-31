using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Abstractions.Messaging;
using CemBackend.Application.Notes.GetNote;
using Dapper;

namespace CemBackend.Application.Notes.ListNotes;

internal sealed class ListNotesQueryHandler(IDbConnectionFactory factory) : IQueryHandler<ListNotesQuery, NotePage>
{
    public async Task<NotePage> Handle(ListNotesQuery request, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id, title, due_on AS DueOn
            FROM notes
            WHERE deleted_at_utc IS NULL
              AND (@Search::text IS NULL OR strpos(lower(title), lower(@Search)) > 0)
              AND (@DueOn::date IS NULL OR due_on = @DueOn)
            ORDER BY created_at_utc DESC, id
            LIMIT @Take OFFSET @Skip
            """;
        var parameters = new
        {
            Search = request.Search?.Trim(),
            request.DueOn,
            Take = request.PageSize + 1,
            Skip = (request.Page - 1L) * request.PageSize
        };
        await using var connection = await factory.OpenAsync(cancellationToken);
        var rows = (await connection.QueryAsync<NoteResponse>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).AsList();
        var hasMore = rows.Count > request.PageSize;
        if (hasMore)
            rows.RemoveAt(request.PageSize);
        return new NotePage(rows, request.Page, hasMore);
    }
}
