using Pointery.Core.Abstractions;
using Pointery.Core.Models;

namespace Pointery.Catalog.Adapters;

/// <summary>
/// rw-designer.com adapter stub. Real HTTP/HTML parsing lands in a later pass —
/// keep this file only about that one site.
/// </summary>
public sealed class RwDesignerAdapter : ICatalogAdapter
{
    public string Name => "RW Designer";

    public Task<CatalogPage> SearchAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        // Stub so UI can bind without network yet.
        var items = new List<CatalogEntry>
        {
            new()
            {
                Id = "stub-1",
                Title = string.IsNullOrWhiteSpace(query) ? "Sample pack (stub)" : $"“{query}” (stub)",
                Author = "placeholder",
                DetailUrl = "https://www.rw-designer.com/",
                SourceName = Name,
            },
        };

        return Task.FromResult(new CatalogPage
        {
            Items = items,
            Page = Math.Max(1, page),
            PageSize = pageSize,
            HasMore = false,
        });
    }
}
