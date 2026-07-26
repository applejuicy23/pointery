using Pointery.Core.Models;

namespace Pointery.Core.Abstractions;

/// <summary>Turn a downloaded cursor pack into a library scheme.</summary>
public interface IPackImporter
{
    Task<CursorScheme> ImportZipAsync(string zipPath, CancellationToken ct = default);
    Task<CursorScheme> ImportFolderAsync(string folderPath, CancellationToken ct = default);

    /// <summary>Fix an old import that only mapped 1–2 roles but still has the files on disk.</summary>
    CursorScheme? TryRepairExisting(string packId, string currentName, PackOrigin origin, DateTimeOffset createdAt);
}
