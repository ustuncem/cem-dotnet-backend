using CemBackend.Application.Abstractions.Caching;

namespace CemBackend.Application.Notes.GetNoteSummary;

public sealed record GetNoteSummaryQuery : ICachedQuery<NoteSummary>
{
    internal const string Key = "notes:summary:v1";
    public string CacheKey => Key;
    public TimeSpan Expiration => TimeSpan.FromSeconds(30);
}

public sealed record NoteSummary(long Total, long Scheduled);
