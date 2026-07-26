using Pointery.Core.Models;

namespace Pointery.Core.Services;

/// <summary>Copy pointer files into a pack folder so paths stay valid.</summary>
public sealed class PackAssetStore
{
    private readonly string _root;

    public PackAssetStore(string libraryRoot)
    {
        _root = libraryRoot;
        Directory.CreateDirectory(_root);
    }

    public CursorScheme Materialize(CursorScheme scheme)
    {
        var assetsDir = Path.Combine(_root, scheme.Id, "assets");
        Directory.CreateDirectory(assetsDir);

        var stored = new Dictionary<CursorRole, string>();
        foreach (var (role, path) in scheme.Pointers)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                continue;

            var dest = Path.Combine(assetsDir, $"{role}{Path.GetExtension(path)}");
            File.Copy(path, dest, overwrite: true);
            stored[role] = dest;
        }

        return new CursorScheme
        {
            Id = scheme.Id,
            Name = scheme.Name,
            Origin = scheme.Origin,
            SourceUrl = scheme.SourceUrl,
            CreatedAt = scheme.CreatedAt,
            Pointers = stored,
        };
    }

    public void DeleteAssets(string id)
    {
        var dir = Path.Combine(_root, id);
        if (Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
    }
}
