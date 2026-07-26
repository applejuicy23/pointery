namespace Pointery.Core.Models;

public enum PackOrigin
{
    Snapshot,
    Imported,
}

/// <summary>A full mouse pointer scheme: name + path per role.</summary>
public sealed class CursorScheme
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public PackOrigin Origin { get; init; } = PackOrigin.Snapshot;
    public string? SourceUrl { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyDictionary<CursorRole, string> Pointers { get; init; }
        = new Dictionary<CursorRole, string>();

    public string OriginLabel => Origin switch
    {
        PackOrigin.Imported => "imported",
        _ => "snapshot",
    };
}
