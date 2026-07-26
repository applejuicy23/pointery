using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Pointery.Core.Abstractions;
using Pointery.Core.Models;
using Pointery.Windows.Native;

namespace Pointery.Windows;

/// <summary>
/// Snapshot / apply via registry + SetSystemCursor.
/// SPI_SETCURSORS alone is unreliable on modern Windows — we still call it as a nudge.
/// </summary>
public sealed class WinCursorSchemeService : ICursorSchemeService
{
    private static readonly IReadOnlyDictionary<CursorRole, string> RoleToValue =
        new Dictionary<CursorRole, string>
        {
            [CursorRole.Arrow] = "Arrow",
            [CursorRole.Help] = "Help",
            [CursorRole.AppStarting] = "AppStarting",
            [CursorRole.Wait] = "Wait",
            [CursorRole.Crosshair] = "Crosshair",
            [CursorRole.IBeam] = "IBeam",
            [CursorRole.NWPen] = "NWPen",
            [CursorRole.No] = "No",
            [CursorRole.SizeNS] = "SizeNS",
            [CursorRole.SizeWE] = "SizeWE",
            [CursorRole.SizeNWSE] = "SizeNWSE",
            [CursorRole.SizeNESW] = "SizeNESW",
            [CursorRole.SizeAll] = "SizeAll",
            [CursorRole.UpArrow] = "UpArrow",
            [CursorRole.Hand] = "Hand",
        };

    private static readonly IReadOnlyDictionary<CursorRole, uint> RoleToOcr =
        new Dictionary<CursorRole, uint>
        {
            [CursorRole.Arrow] = User32.OcrNormal,
            [CursorRole.IBeam] = User32.OcrIBeam,
            [CursorRole.Wait] = User32.OcrWait,
            [CursorRole.Crosshair] = User32.OcrCross,
            [CursorRole.UpArrow] = User32.OcrUp,
            [CursorRole.SizeNWSE] = User32.OcrSizeNwse,
            [CursorRole.SizeNESW] = User32.OcrSizeNesw,
            [CursorRole.SizeWE] = User32.OcrSizeWe,
            [CursorRole.SizeNS] = User32.OcrSizeNs,
            [CursorRole.SizeAll] = User32.OcrSizeAll,
            [CursorRole.No] = User32.OcrNo,
            [CursorRole.Hand] = User32.OcrHand,
            [CursorRole.AppStarting] = User32.OcrAppStarting,
            [CursorRole.Help] = User32.OcrHelp,
            // NWPen has no OCR_* id — registry persistence is enough.
        };

    public CursorScheme SnapshotCurrent(string name = "Current setup")
    {
        var pointers = new Dictionary<CursorRole, string>();

        using var key = Registry.CurrentUser.OpenSubKey(CursorRegistry.CursorsKey, writable: false)
            ?? throw new InvalidOperationException("Cannot open HKCU\\Control Panel\\Cursors.");

        foreach (var (role, valueName) in RoleToValue)
        {
            // Expand %SystemRoot% etc. so we can copy real files into the library.
            if (key.GetValue(valueName) is string path && !string.IsNullOrWhiteSpace(path))
            {
                var expanded = Environment.ExpandEnvironmentVariables(path);
                if (File.Exists(expanded))
                    pointers[role] = expanded;
            }
        }

        return new CursorScheme
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow,
            Pointers = pointers,
        };
    }

    public void Apply(CursorScheme scheme)
    {
        if (scheme.Pointers.Count == 0)
            throw new InvalidOperationException("This pack has no cursor files mapped.");

        var missing = scheme.Pointers
            .Where(kv => !File.Exists(kv.Value))
            .Select(kv => kv.Key.ToString())
            .ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Cursor files missing: {string.Join(", ", missing)}");

        using (var key = Registry.CurrentUser.OpenSubKey(CursorRegistry.CursorsKey, writable: true)
               ?? throw new InvalidOperationException("Cannot open HKCU\\Control Panel\\Cursors for write."))
        {
            key.SetValue(null, scheme.Name); // default = scheme display name

            foreach (var (role, valueName) in RoleToValue)
            {
                if (scheme.Pointers.TryGetValue(role, out var path) && !string.IsNullOrWhiteSpace(path))
                    key.SetValue(valueName, path, RegistryValueKind.String);
            }
        }

        var applied = 0;
        var errors = new List<string>();
        foreach (var (role, path) in scheme.Pointers)
        {
            if (!RoleToOcr.TryGetValue(role, out var ocr))
                continue;

            try
            {
                ApplySystemCursor(path, ocr);
                applied++;
            }
            catch (Exception ex)
            {
                errors.Add($"{role}: {ex.Message}");
            }
        }

        // Best-effort broadcast; do not treat failure as fatal (common on Win11).
        User32.SystemParametersInfo(
            User32.SpiSetCursors,
            0,
            IntPtr.Zero,
            User32.SpifUpdateIniFile | User32.SpifSendChange);

        if (applied == 0)
        {
            var detail = errors.Count > 0 ? string.Join("; ", errors) : "unknown error";
            throw new InvalidOperationException($"Could not apply any cursors. {detail}");
        }
    }

    private static void ApplySystemCursor(string path, uint ocrId)
    {
        var loaded = User32.LoadCursorFromFile(path);
        if (loaded == IntPtr.Zero)
        {
            var err = Marshal.GetLastWin32Error();
            throw new Win32Exception(err, $"LoadCursorFromFile failed for “{path}”");
        }

        try
        {
            // SetSystemCursor destroys the handle it receives — pass a copy.
            var copy = User32.CopyIcon(loaded);
            if (copy == IntPtr.Zero)
            {
                var err = Marshal.GetLastWin32Error();
                throw new Win32Exception(err, "CopyIcon failed");
            }

            if (!User32.SetSystemCursor(copy, ocrId))
            {
                var err = Marshal.GetLastWin32Error();
                User32.DestroyCursor(copy);
                throw new Win32Exception(err, "SetSystemCursor failed");
            }
        }
        finally
        {
            User32.DestroyCursor(loaded);
        }
    }
}
