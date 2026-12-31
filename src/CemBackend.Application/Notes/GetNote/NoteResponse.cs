using System.Text.Json.Serialization;

namespace CemBackend.Application.Notes.GetNote;

public sealed record NoteResponse(Guid Id, string Title,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? DueOn);
