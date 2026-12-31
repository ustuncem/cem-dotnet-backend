using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CemBackend.Tests.Functional;

public sealed class HostTests
{
    [Fact]
    public async Task DevelopmentDocumentsTheRoutesAndServesSwagger()
    {
        await using var app = Host("Development");
        using var client = app.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");
        AssertResponse("/notes", "post", "201");
        AssertResponse("/notes", "get", "200");
        AssertResponse("/notes/summary", "get", "200");
        AssertResponse("/notes/{id}", "get", "200");
        AssertResponse("/notes/{id}", "put", "204");
        AssertResponse("/notes/{id}", "put", "409");
        AssertResponse("/notes/{id}", "delete", "204");
        Assert.Contains("Swagger UI", await client.GetStringAsync("/swagger/index.html"), StringComparison.Ordinal);

        void AssertResponse(string path, string verb, string status)
        {
            var responses = paths.GetProperty(path).GetProperty(verb).GetProperty("responses");
            Assert.True(responses.TryGetProperty(status, out _), $"{verb} {path} should document {status}.");
        }
    }

    [Fact]
    public async Task ProductionHidesDocumentationAndReportsDatabaseFailure()
    {
        await using var app = Host("Production");
        using var client = app.CreateClient();
        using var document = await client.GetAsync("/openapi/v1.json");
        using var ui = await client.GetAsync("/swagger/index.html");
        using var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.NotFound, document.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ui.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);

        using var failure = await client.GetAsync("/notes");
        Assert.Equal(HttpStatusCode.InternalServerError, failure.StatusCode);
        var body = await failure.Content.ReadAsStringAsync();
        Assert.Contains("internal_error", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Npgsql", body, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("request_27.example-1", true)]
    [InlineData("untrusted value", false)]
    public async Task ErrorsCarryASafeCorrelationId(string supplied, bool accepted)
    {
        await using var app = Host("Production");
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", supplied);
        using var response = await client.GetAsync("/notes?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var returned = Assert.Single(response.Headers.GetValues("X-Correlation-Id"));
        Assert.NotEmpty(returned);
        Assert.Equal(accepted, supplied == returned);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("Page", out _));
    }

    private static WebApplicationFactory<Program> Host(string environment) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment(environment)
            .UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1;Database=unused;Timeout=1"));
}
