using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Pointery.Core.Abstractions;
using Pointery.Core.Models;

namespace Pointery.Core.Services;

/// <summary>
/// Imports cursor packs from .zip or a folder.
/// Understands classic Windows <c>install.inf</c> ([Wreg] + [Strings]).
/// </summary>
public sealed class ZipPackImporter : IPackImporter
{
    private static readonly HashSet<string> KnownRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No",
        "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand",
    };

    private readonly string _root;

    public ZipPackImporter(string libraryRoot)
    {
        _root = libraryRoot;
        Directory.CreateDirectory(_root);
    }

    public Task<CursorScheme> ImportZipAsync(string zipPath, CancellationToken ct = default)
    {
        if (!File.Exists(zipPath))
            throw new FileNotFoundException("Zip not found.", zipPath);

        var id = Guid.NewGuid().ToString("N");
        var packDir = Path.Combine(_root, id);
        Directory.CreateDirectory(packDir);
        ZipFile.ExtractToDirectory(zipPath, packDir, overwriteFiles: true);

        var fallbackName = Path.GetFileNameWithoutExtension(zipPath);
        return Task.FromResult(BuildSchemeFromDirectory(id, packDir, fallbackName, ct));
    }

    public Task<CursorScheme> ImportFolderAsync(string folderPath, CancellationToken ct = default)
    {
        if (!Directory.Exists(folderPath))
            throw new DirectoryNotFoundException($"Folder not found: {folderPath}");

        var id = Guid.NewGuid().ToString("N");
        var packDir = Path.Combine(_root, id);
        CopyDirectory(folderPath, packDir);

        var fallbackName = new DirectoryInfo(folderPath).Name;
        return Task.FromResult(BuildSchemeFromDirectory(id, packDir, fallbackName, ct));
    }

    /// <summary>
    /// Re-map an already extracted pack folder (fixes old imports that only kept Help/Hand).
    /// </summary>
    public CursorScheme? TryRepairExisting(string packId, string currentName, PackOrigin origin, DateTimeOffset createdAt)
    {
        var packDir = Path.Combine(_root, packId);
        if (!Directory.Exists(packDir))
            return null;

        var cursorFiles = ListCursorFiles(packDir);
        if (cursorFiles.Count < 3)
            return null;

        try
        {
            var scheme = BuildSchemeFromDirectory(packId, packDir, currentName, CancellationToken.None, origin);
            return new CursorScheme
            {
                Id = scheme.Id,
                Name = scheme.Name,
                Origin = scheme.Origin,
                SourceUrl = scheme.SourceUrl,
                CreatedAt = createdAt,
                Pointers = scheme.Pointers,
            };
        }
        catch
        {
            return null;
        }
    }

    private CursorScheme BuildSchemeFromDirectory(
        string id,
        string packDir,
        string fallbackName,
        CancellationToken ct,
        PackOrigin origin = PackOrigin.Imported)
    {
        var cursorFiles = ListCursorFiles(packDir);
        if (cursorFiles.Count == 0)
        {
            // Only delete brand-new import dirs, not repairs of existing ids still referenced by JSON.
            throw new InvalidOperationException("No .cur / .ani files found.");
        }

        // Prefer files outside assets/ as sources (original names like Normal.ani).
        var sourceFiles = cursorFiles
            .Where(p => !IsUnderAssets(packDir, p))
            .ToList();
        if (sourceFiles.Count == 0)
            sourceFiles = cursorFiles;

        var byFileName = BuildUniqueFileMap(sourceFiles);
        var pointers = MapFromInf(packDir, byFileName);
        foreach (var (role, path) in MapByFileName(sourceFiles))
            pointers.TryAdd(role, path);

        if (pointers.Count == 0)
            throw new InvalidOperationException("Could not map any cursor files to pointer roles.");

        var assetsDir = Path.Combine(packDir, "assets");
        Directory.CreateDirectory(assetsDir);
        var stored = new Dictionary<CursorRole, string>();
        foreach (var (role, source) in pointers)
        {
            ct.ThrowIfCancellationRequested();
            var dest = Path.Combine(assetsDir, $"{role}{Path.GetExtension(source)}");
            File.Copy(source, dest, overwrite: true);
            stored[role] = dest;
        }

        var name = ResolveSchemeName(packDir) ?? fallbackName;
        return new CursorScheme
        {
            Id = id,
            Name = string.IsNullOrWhiteSpace(name) ? "Imported pack" : name.Trim(),
            Origin = origin,
            CreatedAt = DateTimeOffset.UtcNow,
            Pointers = stored,
        };
    }

    private static bool IsUnderAssets(string packDir, string filePath)
    {
        var assets = Path.Combine(packDir, "assets");
        return filePath.StartsWith(assets, StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> ListCursorFiles(string packDir)
        => Directory
            .EnumerateFiles(packDir, "*.*", SearchOption.AllDirectories)
            .Where(p =>
            {
                var ext = Path.GetExtension(p);
                return ext.Equals(".cur", StringComparison.OrdinalIgnoreCase)
                       || ext.Equals(".ani", StringComparison.OrdinalIgnoreCase);
            })
            .ToList();

    private static Dictionary<string, string> BuildUniqueFileMap(List<string> files)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in files)
        {
            var name = Path.GetFileName(path);
            // First wins — keep original Normal.ani over assets/Arrow.ani duplicates of different names.
            map.TryAdd(name, path);
        }

        return map;
    }

    private static void CopyDirectory(string source, string dest)
    {
        Directory.CreateDirectory(dest);
        foreach (var dir in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(source, dir);
            Directory.CreateDirectory(Path.Combine(dest, rel));
        }

        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(source, file);
            File.Copy(file, Path.Combine(dest, rel), overwrite: true);
        }
    }

    private static string? FindInfFile(string packDir)
    {
        // install.inf, Install.INF, or extensionless "install" (Telegram sometimes strips .inf)
        foreach (var path in Directory.EnumerateFiles(packDir, "*", SearchOption.AllDirectories))
        {
            var name = Path.GetFileName(path);
            var ext = Path.GetExtension(path);
            if (ext.Equals(".inf", StringComparison.OrdinalIgnoreCase))
                return path;
            if (name.Equals("install", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(ext))
                return path;
        }

        return null;
    }

    private static string? ResolveSchemeName(string packDir)
    {
        var inf = FindInfFile(packDir);
        if (inf is null)
            return null;

        var strings = ParseStringsSection(ReadInfText(inf));
        if (strings.TryGetValue("SCHEME_NAME", out var name) && !string.IsNullOrWhiteSpace(name))
            return name;
        return null;
    }

    private static Dictionary<CursorRole, string> MapFromInf(
        string packDir,
        Dictionary<string, string> byFileName)
    {
        var map = new Dictionary<CursorRole, string>();
        var inf = FindInfFile(packDir);
        if (inf is null)
            return map;

        var text = ReadInfText(inf);
        var strings = ParseStringsSection(text);

        // HKCU,"Control Panel\Cursors",Arrow,0x00020000,"%10%\%CUR_DIR%\%pointer%"
        // Do NOT parse [Strings] hand=/help= as roles — those are aliases, not OCR roles.
        var wreg = new Regex(
            @"HKCU\s*,\s*""Control Panel\\Cursors""\s*,\s*(?<role>[A-Za-z]+)\s*,\s*[^,]+\s*,\s*""(?<path>[^""]+)""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        foreach (Match match in wreg.Matches(text))
        {
            var roleName = match.Groups["role"].Value;
            if (!KnownRoles.Contains(roleName))
                continue;
            if (!Enum.TryParse<CursorRole>(roleName, ignoreCase: true, out var role))
                continue;

            var resolved = ResolveInfPath(match.Groups["path"].Value, strings);
            if (resolved is null)
                continue;

            if (byFileName.TryGetValue(resolved, out var full))
                map[role] = full;
        }

        return map;
    }

    private static string ReadInfText(string path)
    {
        // Cursor .inf files are usually ANSI/Windows-1252 from old pack tools.
        try
        {
            return File.ReadAllText(path, Encoding.Default);
        }
        catch
        {
            return File.ReadAllText(path);
        }
    }

    private static string? ResolveInfPath(string raw, Dictionary<string, string> strings)
    {
        var tokenRegex = new Regex(@"%(?<t>[^%]+)%", RegexOptions.CultureInvariant);
        var resolved = tokenRegex.Replace(raw, m =>
        {
            var t = m.Groups["t"].Value;
            if (t is "10" or "11" or "12" or "16422" or "16426" or "16427")
                return "";
            return strings.TryGetValue(t, out var v) ? v : m.Value;
        });

        var fileName = Path.GetFileName(resolved.Replace('/', '\\').Trim().Trim('"'));
        return string.IsNullOrWhiteSpace(fileName) ? null : fileName;
    }

    private static Dictionary<string, string> ParseStringsSection(string infText)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var inStrings = false;
        foreach (var rawLine in infText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                inStrings = line.Equals("[Strings]", StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!inStrings || line.StartsWith(';'))
                continue;

            var eq = line.IndexOf('=');
            if (eq <= 0)
                continue;

            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim().Trim('"');
            if (key.Length > 0)
                result[key] = value;
        }

        return result;
    }

    private static Dictionary<CursorRole, string> MapByFileName(List<string> cursorFiles)
    {
        var map = new Dictionary<CursorRole, string>();

        foreach (var path in cursorFiles)
        {
            var stem = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            var role = GuessRole(stem);
            if (role is null)
                continue;
            map.TryAdd(role.Value, path);
        }

        if (map.Count == 0 && cursorFiles.Count == 1)
            map[CursorRole.Arrow] = cursorFiles[0];

        return map;
    }

    private static CursorRole? GuessRole(string stem)
    {
        if (stem is "normal" or "arrow" or "default" or "cursor")
            return CursorRole.Arrow;
        if (stem is "help" or "question")
            return CursorRole.Help;
        if (stem is "working" or "appstarting" or "progress")
            return CursorRole.AppStarting;
        if (stem is "busy" or "wait" or "hourglass")
            return CursorRole.Wait;
        if (stem is "precision" or "cross" or "crosshair")
            return CursorRole.Crosshair;
        if (stem is "text" or "ibeam" or "beam" or "caret")
            return CursorRole.IBeam;
        if (stem is "handwriting" or "nwpen" or "pen")
            return CursorRole.NWPen;
        if (stem is "unavailable" or "no" or "forbidden" or "notallowed")
            return CursorRole.No;
        if (stem is "vertical" or "sizens" or "updown")
            return CursorRole.SizeNS;
        if (stem is "horizontal" or "sizewe" or "leftright")
            return CursorRole.SizeWE;
        if (stem is "diagonal1" or "sizenwse" or "nwse")
            return CursorRole.SizeNWSE;
        if (stem is "diagonal2" or "sizenesw" or "nesw")
            return CursorRole.SizeNESW;
        if (stem is "move" or "sizeall" or "all")
            return CursorRole.SizeAll;
        if (stem is "alternate" or "uparrow")
            return CursorRole.UpArrow;
        if (stem is "link" or "hand" or "pointer")
            return CursorRole.Hand;

        if (ContainsAny(stem, "appstarting", "working"))
            return CursorRole.AppStarting;
        if (ContainsAny(stem, "sizenwse", "diagonal1"))
            return CursorRole.SizeNWSE;
        if (ContainsAny(stem, "sizenesw", "diagonal2"))
            return CursorRole.SizeNESW;
        if (ContainsAny(stem, "sizens", "vertical"))
            return CursorRole.SizeNS;
        if (ContainsAny(stem, "sizewe", "horizontal"))
            return CursorRole.SizeWE;
        if (ContainsAny(stem, "sizeall", "move"))
            return CursorRole.SizeAll;
        if (ContainsAny(stem, "uparrow", "alternate"))
            return CursorRole.UpArrow;
        if (ContainsAny(stem, "crosshair", "precision"))
            return CursorRole.Crosshair;
        if (ContainsAny(stem, "ibeam", "text"))
            return CursorRole.IBeam;
        if (ContainsAny(stem, "handwriting", "nwpen"))
            return CursorRole.NWPen;
        if (ContainsAny(stem, "unavailable", "forbidden"))
            return CursorRole.No;
        if (ContainsAny(stem, "help", "question"))
            return CursorRole.Help;
        if (ContainsAny(stem, "wait", "busy"))
            return CursorRole.Wait;
        if (ContainsAny(stem, "link") || stem == "hand")
            return CursorRole.Hand;
        if (ContainsAny(stem, "arrow", "normal", "default"))
            return CursorRole.Arrow;

        return null;
    }

    private static bool ContainsAny(string stem, params string[] needles)
        => needles.Any(n => stem.Contains(n, StringComparison.Ordinal));
}
