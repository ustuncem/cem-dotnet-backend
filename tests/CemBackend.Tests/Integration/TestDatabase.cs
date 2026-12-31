using CemBackend.Infrastructure;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CemBackend.Tests.Integration;

internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly string schema = $"test_{Guid.NewGuid():N}";

    public string ConnectionString => new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("TEST_DATABASE"))
    {
        SearchPath = schema,
        Pooling = false
    }.ConnectionString;

    public async Task InitializeAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.ExecuteAsync($"CREATE SCHEMA {schema}");
        await connection.ExecuteAsync(db.Database.GenerateCreateScript());
    }

    public async ValueTask DisposeAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.ExecuteAsync($"DROP SCHEMA IF EXISTS {schema} CASCADE");
    }
}
