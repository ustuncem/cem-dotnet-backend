using CemBackend.Application.Abstractions.Data;
using CemBackend.Application.Abstractions.Messaging;
using Dapper;

namespace CemBackend.Application.Notes.GetNoteSummary;

internal sealed class GetNoteSummaryQueryHandler(IDbConnectionFactory factory)
    : IQueryHandler<GetNoteSummaryQuery, NoteSummary>
{
    public async Task<NoteSummary> Handle(GetNoteSummaryQuery request, CancellationToken cancellationToken)
    {
        await using var connection = await factory.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<NoteSummary>(new CommandDefinition(
            "SELECT count(*) AS total, count(due_on) AS scheduled FROM notes WHERE deleted_at_utc IS NULL",
            cancellationToken: cancellationToken));
    }
}
