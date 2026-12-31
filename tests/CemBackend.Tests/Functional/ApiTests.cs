using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CemBackend.Application.Notes.GetNote;
using CemBackend.Application.Notes.ListNotes;
using CemBackend.Tests.Integration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CemBackend.Tests.Functional;

public sealed class ApiTests
{
    [Theory]
    [InlineData("{", "invalid_request")]
    [InlineData("{\"title\":\"a\\u0000b\"}", "validation_failed")]
    [InlineData("{\"title\":\"   \"}", "validation_failed")]
    public async Task InvalidRequestsUseTheSameProblemContract(string json, string code)
    {
        await using var app = Host("Host=127.0.0.1;Port=1;Database=unused");
        using var client = app.CreateClient();
        using var body = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/notes", body);
        await AssertProblem(response, HttpStatusCode.BadRequest, code);
    }

    [PostgresFact]
    public async Task CommittedNoteCanBeReadThroughItsLocation()
    {
        await using var database = new TestDatabase();
        await using var app = Host(database.ConnectionString);
        await database.InitializeAsync(app.Services);

        using var client = app.CreateClient();
        using var missing = await client.GetAsync($"/notes/{Guid.NewGuid()}");
        await AssertProblem(missing, HttpStatusCode.NotFound, "not_found");

        using var created = await client.PostAsJsonAsync("/notes", new { title = "  First note  " });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = Assert.Single(body.EnumerateObject());
        Assert.Equal("id", id.Name);
        Assert.NotEqual(Guid.Empty, id.Value.GetGuid());

        Assert.NotNull(created.Headers.Location);
        var note = await client.GetFromJsonAsync<JsonElement>(created.Headers.Location);
        Assert.Equal(id.Value.GetGuid(), note.GetProperty("id").GetGuid());
        Assert.Equal("First note", note.GetProperty("title").GetString());
        Assert.Equal(2, note.EnumerateObject().Count());

        var dueOn = new DateOnly(2032, 2, 29);
        using var scheduled = await client.PostAsJsonAsync("/notes", new { title = "Scheduled", dueOn });
        Assert.Equal(HttpStatusCode.Created, scheduled.StatusCode);
        var scheduledNote = await client.GetFromJsonAsync<JsonElement>(scheduled.Headers.Location);
        Assert.Equal("2032-02-29", scheduledNote.GetProperty("dueOn").GetString());
    }

    [Theory]
    [InlineData("/notes?page=0")]
    [InlineData("/notes?pageSize=101")]
    [InlineData("/notes?search=a%00b")]
    public async Task InvalidFiltersAreRejectedBeforeQuerying(string path)
    {
        await using var app = Host("Host=127.0.0.1;Port=1;Database=unused");
        using var client = app.CreateClient();
        using var response = await client.GetAsync(path);
        await AssertProblem(response, HttpStatusCode.BadRequest, "validation_failed");
    }

    [PostgresFact]
    public async Task EditedNotesCanBeFilteredPagedAndDeleted()
    {
        await using var database = new TestDatabase();
        await using var app = Host(database.ConnectionString);
        await database.InitializeAsync(app.Services);
        using var client = app.CreateClient();
        using var first = await client.PostAsJsonAsync("/notes", new { title = "Old" });
        var location = first.Headers.Location;
        var dueOn = new DateOnly(2032, 2, 29);
        using var second = await client.PostAsJsonAsync("/notes", new { title = "Other", dueOn });
        using var updated = await client.PutAsJsonAsync(location, new { title = "  50% complete ", dueOn });
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        var note = await client.GetFromJsonAsync<NoteResponse>(location);
        Assert.Equal("50% complete", note!.Title);
        Assert.Equal(dueOn, note.DueOn);

        var filtered = await client.GetFromJsonAsync<NotePage>("/notes?search=%25%20COMP&dueOn=2032-02-29");
        Assert.Equal(note, Assert.Single(filtered!.Items));
        var page = await client.GetFromJsonAsync<NotePage>("/notes?pageSize=1");
        Assert.True(page!.HasMore);
        var last = await client.GetFromJsonAsync<NotePage>("/notes?pageSize=1&page=2");
        Assert.False(last!.HasMore);
        Assert.NotEqual(Assert.Single(page.Items).Id, Assert.Single(last.Items).Id);

        using var deleted = await client.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var missing = await client.GetAsync(location);
        await AssertProblem(missing, HttpStatusCode.NotFound, "not_found");
        using var retry = await client.PutAsJsonAsync(location, new { title = "Late" });
        await AssertProblem(retry, HttpStatusCode.NotFound, "not_found");
        var remaining = await client.GetFromJsonAsync<NotePage>("/notes");
        Assert.Equal("Other", Assert.Single(remaining!.Items).Title);
    }

    private static WebApplicationFactory<Program> Host(string connection) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:Database", connection));

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)status, error.GetProperty("status").GetInt32());
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(error.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrEmpty(error.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrEmpty(error.GetProperty("type").GetString()));
    }
}
