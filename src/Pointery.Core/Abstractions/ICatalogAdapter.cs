using Pointery.Core.Models;

namespace Pointery.Core.Abstractions;

/// <summary>Search a remote cursor source (one adapter = one site).</summary>
public interface ICatalogAdapter
{
    string Name { get; }
    Task<CatalogPage> SearchAsync(string query, int page, int pageSize, CancellationToken ct = default);
}
