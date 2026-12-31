using CemBackend.Application.Abstractions.Messaging;
using CemBackend.SharedKernel;

namespace CemBackend.Application.Notes.GetNote;

public sealed record GetNoteQuery(Guid Id) : IQuery<Result<NoteResponse>>;
