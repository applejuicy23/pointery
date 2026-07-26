using System.Windows;
using Pointery.ViewModels;

namespace Pointery;

public partial class MainWindow : Window
{
    public MainWindow(ShellViewModel shell)
    {
        InitializeComponent();
        DataContext = shell;
        Loaded += async (_, _) => await shell.Library.RefreshAsync();
    }
}
