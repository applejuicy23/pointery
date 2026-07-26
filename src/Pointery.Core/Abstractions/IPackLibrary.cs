using Pointery.Core.Models;

namespace Pointery.Core.Abstractions;

/// <summary>Local shelf of saved packs (files on disk, no WinAPI).</summary>
public interface IPackLibrary
{
    Task<IReadOnlyList<CursorScheme>> ListAsync(CancellationToken ct = default);
    Task SaveAsync(CursorScheme scheme, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
}
