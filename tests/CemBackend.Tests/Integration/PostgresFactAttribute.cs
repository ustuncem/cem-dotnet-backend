using Xunit;

namespace CemBackend.Tests.Integration;

internal sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_DATABASE")))
            Skip = "Set TEST_DATABASE to a disposable PostgreSQL database.";
    }
}
