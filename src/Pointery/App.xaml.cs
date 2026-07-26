using System.IO;
using System.Windows;
using Pointery.Catalog.Adapters;
using Pointery.Core.Services;
using Pointery.ViewModels;
using Pointery.Windows;

namespace Pointery;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var libraryRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Pointery",
            "packs");

        var packLibrary = new FilePackLibrary(libraryRoot);
        var importer = new ZipPackImporter(libraryRoot);
        var cursors = new WinCursorSchemeService();
        var catalog = new RwDesignerAdapter();

        var shell = new ShellViewModel(
            new LibraryViewModel(packLibrary, cursors, importer, packLibrary.Assets),
            new BrowseViewModel(catalog),
            new ScheduleViewModel());

        var window = new MainWindow(shell);
        window.Show();
    }
}
