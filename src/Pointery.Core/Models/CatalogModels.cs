namespace Pointery.Core.Models;

/// <summary>One page of remote catalog results.</summary>
public sealed class CatalogPage
{
    public required IReadOnlyList<CatalogEntry> Items { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public bool HasMore { get; init; }
}

public sealed class CatalogEntry
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? Author { get; init; }
    public string? PreviewUrl { get; init; }
    public required string DetailUrl { get; init; }
    public string? SourceName { get; init; }
}
