using System.Text.Json;
using System.Text.Json.Serialization;
using Pointery.Core.Abstractions;
using Pointery.Core.Models;

namespace Pointery.Core.Services;

/// <summary>JSON metadata + asset folders under the library root.</summary>
public sealed class FilePackLibrary : IPackLibrary
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _root;
    private readonly PackAssetStore _assets;

    public FilePackLibrary(string rootDirectory)
    {
        _root = rootDirectory;
        _assets = new PackAssetStore(rootDirectory);
        Directory.CreateDirectory(_root);
    }

    public PackAssetStore Assets => _assets;

    public async Task<IReadOnlyList<CursorScheme>> ListAsync(CancellationToken ct = default)
    {
        var list = new List<CursorScheme>();
        foreach (var path in Directory.EnumerateFiles(_root, "*.json"))
        {
            ct.ThrowIfCancellationRequested();
            await using var stream = File.OpenRead(path);
            var scheme = await JsonSerializer.DeserializeAsync<CursorScheme>(stream, JsonOptions, ct);
            if (scheme is not null)
                list.Add(scheme);
        }

        return list
            .OrderByDescending(s => s.CreatedAt)
            .ToList();
    }

    public async Task SaveAsync(CursorScheme scheme, CancellationToken ct = default)
    {
        var path = Path.Combine(_root, $"{scheme.Id}.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, scheme, JsonOptions, ct);
    }

    public Task DeleteAsync(string id, CancellationToken ct = default)
    {
        var path = Path.Combine(_root, $"{id}.json");
        if (File.Exists(path))
            File.Delete(path);
        _assets.DeleteAssets(id);
        return Task.CompletedTask;
    }
}
