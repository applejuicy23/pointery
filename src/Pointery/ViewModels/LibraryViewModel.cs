using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Win32;
using Pointery.Core.Abstractions;
using Pointery.Core.Models;
using Pointery.Core.Services;

namespace Pointery.ViewModels;

public sealed class LibraryViewModel : ViewModelBase
{
    private readonly IPackLibrary _library;
    private readonly ICursorSchemeService _cursors;
    private readonly IPackImporter _importer;
    private readonly PackAssetStore _assets;
    private string _status = "Save your current setup, or import a .zip / folder. Click a pack to apply.";
    private CursorScheme? _selected;
    private bool _suppressApply;

    public LibraryViewModel(
        IPackLibrary library,
        ICursorSchemeService cursors,
        IPackImporter importer,
        PackAssetStore assets)
    {
        _library = library;
        _cursors = cursors;
        _importer = importer;
        _assets = assets;
        SnapshotCommand = new RelayCommand(_ => Snapshot());
        ImportZipCommand = new RelayCommand(async _ => await ImportZipAsync());
        ImportFolderCommand = new RelayCommand(async _ => await ImportFolderAsync());
        DeleteCommand = new RelayCommand(async _ => await DeleteAsync(), _ => Selected is not null);
    }

    public ObservableCollection<CursorScheme> Packs { get; } = new();

    public CursorScheme? Selected
    {
        get => _selected;
        set
        {
            if (!SetField(ref _selected, value))
                return;

            if (!_suppressApply && value is not null)
                Apply(value);
        }
    }

    public string Status
    {
        get => _status;
        private set => SetField(ref _status, value);
    }

    public RelayCommand SnapshotCommand { get; }
    public RelayCommand ImportZipCommand { get; }
    public RelayCommand ImportFolderCommand { get; }
    public RelayCommand DeleteCommand { get; }

    public async Task RefreshAsync()
    {
        _suppressApply = true;
        try
        {
            var repaired = 0;
            var listed = await _library.ListAsync();
            foreach (var pack in listed)
            {
                if (pack.Pointers.Count >= 3)
                    continue;

                var fixedPack = _importer.TryRepairExisting(pack.Id, pack.Name, pack.Origin, pack.CreatedAt);
                if (fixedPack is null || fixedPack.Pointers.Count <= pack.Pointers.Count)
                    continue;

                await _library.SaveAsync(fixedPack);
                repaired++;
            }

            Packs.Clear();
            foreach (var pack in await _library.ListAsync())
                Packs.Add(pack);
            Selected = null;

            Status = Packs.Count == 0
                ? "Shelf is empty — snapshot your setup or import a pack."
                : repaired > 0
                    ? $"Repaired {repaired} pack(s). {Packs.Count} total — click to apply."
                    : $"{Packs.Count} pack(s). Click one to apply.";
        }
        finally
        {
            _suppressApply = false;
        }
    }

    private async void Snapshot()
    {
        try
        {
            var raw = _cursors.SnapshotCurrent($"Setup {DateTime.Now:yyyy-MM-dd HH:mm}");
            var scheme = _assets.Materialize(new CursorScheme
            {
                Id = raw.Id,
                Name = raw.Name,
                Origin = PackOrigin.Snapshot,
                CreatedAt = raw.CreatedAt,
                Pointers = raw.Pointers,
            });

            if (scheme.Pointers.Count == 0)
            {
                Status = "Snapshot found no cursor files on disk.";
                return;
            }

            await _library.SaveAsync(scheme);
            await RefreshAsync();

            _suppressApply = true;
            Selected = Packs.FirstOrDefault(p => p.Id == scheme.Id);
            _suppressApply = false;

            Status = $"Saved “{scheme.Name}” ({scheme.Pointers.Count} pointers).";
        }
        catch (Exception ex)
        {
            Status = $"Snapshot failed: {ex.Message}";
        }
    }

    private async Task ImportZipAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import cursor pack (.zip)",
            Filter = "Cursor pack (*.zip)|*.zip",
            CheckFileExists = true,
        };

        if (dialog.ShowDialog() != true)
            return;

        await ImportCore(() => _importer.ImportZipAsync(dialog.FileName));
    }

    private async Task ImportFolderAsync()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Import cursor pack folder (with .ani/.cur and install.inf)",
        };

        if (dialog.ShowDialog() != true)
            return;

        await ImportCore(() => _importer.ImportFolderAsync(dialog.FolderName));
    }

    private async Task ImportCore(Func<Task<CursorScheme>> import)
    {
        try
        {
            var scheme = await import();
            await _library.SaveAsync(scheme);
            await RefreshAsync();
            Selected = Packs.FirstOrDefault(p => p.Id == scheme.Id);
            Status = $"Imported “{scheme.Name}” ({scheme.Pointers.Count} pointers) and applied.";
        }
        catch (Exception ex)
        {
            Status = $"Import failed: {ex.Message}";
            MessageBox.Show(ex.Message, "Pointery — import", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task DeleteAsync()
    {
        if (Selected is null)
            return;

        var id = Selected.Id;
        var name = Selected.Name;
        await _library.DeleteAsync(id);
        await RefreshAsync();
        Status = $"Deleted “{name}”.";
    }

    private void Apply(CursorScheme scheme)
    {
        try
        {
            _cursors.Apply(scheme);
            Status = $"Applied “{scheme.Name}” ({scheme.Pointers.Count} pointers).";
        }
        catch (Exception ex)
        {
            Status = $"Apply failed: {ex.Message}";
        }
    }
}
