using CemBackend.Api.Extensions;
using CemBackend.Application.Notes.CreateNote;
using CemBackend.Application.Notes.DeleteNote;
using CemBackend.Application.Notes.GetNote;
using CemBackend.Application.Notes.GetNoteSummary;
using CemBackend.Application.Notes.ListNotes;
using CemBackend.Application.Notes.UpdateNote;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CemBackend.Api.Controllers.Notes;

public sealed record SaveNoteRequest(string Title, DateOnly? DueOn = null);

[ApiController]
[Route("notes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class NotesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<NotePage>(StatusCodes.Status200OK)]
    public Task<NotePage> List(CancellationToken token, [FromQuery] string? search = null,
        [FromQuery] DateOnly? dueOn = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        sender.Send(new ListNotesQuery(search, dueOn, page, pageSize), token);

    [HttpGet("summary")]
    [ProducesResponseType<NoteSummary>(StatusCodes.Status200OK)]
    public Task<NoteSummary> Summary(CancellationToken token) => sender.Send(new GetNoteSummaryQuery(), token);

    [HttpPost]
    [ProducesResponseType<CreateNoteResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CreateNoteResponse>> Create(SaveNoteRequest request, CancellationToken token)
    {
        var created = await sender.Send(new CreateNoteCommand(request.Title, request.DueOn), token);
        return CreatedAtAction(nameof(Get), new { created.Id }, created);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<NoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteResponse>> Get(Guid id, CancellationToken token)
    {
        var result = await sender.Send(new GetNoteQuery(id), token);
        return result.IsSuccess ? Ok(result.Value) : this.ProblemFor(result.Error);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, SaveNoteRequest request, CancellationToken token)
    {
        var result = await sender.Send(new UpdateNoteCommand(id, request.Title, request.DueOn), token);
        return result.IsSuccess ? NoContent() : this.ProblemFor(result.Error);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken token)
    {
        var result = await sender.Send(new DeleteNoteCommand(id), token);
        return result.IsSuccess ? NoContent() : this.ProblemFor(result.Error);
    }
}
