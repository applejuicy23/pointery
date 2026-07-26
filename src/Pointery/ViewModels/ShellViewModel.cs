namespace Pointery.ViewModels;

public sealed class ShellViewModel : ViewModelBase
{
    private AppSection _section = AppSection.Library;

    public ShellViewModel(
        LibraryViewModel library,
        BrowseViewModel browse,
        ScheduleViewModel schedule)
    {
        Library = library;
        Browse = browse;
        Schedule = schedule;

        GoLibraryCommand = new RelayCommand(_ => Section = AppSection.Library);
        GoBrowseCommand = new RelayCommand(_ => Section = AppSection.Browse);
        GoScheduleCommand = new RelayCommand(_ => Section = AppSection.Schedule);
    }

    public LibraryViewModel Library { get; }
    public BrowseViewModel Browse { get; }
    public ScheduleViewModel Schedule { get; }

    public AppSection Section
    {
        get => _section;
        set
        {
            SetField(ref _section, value);
            Raise(nameof(IsLibrary));
            Raise(nameof(IsBrowse));
            Raise(nameof(IsSchedule));
        }
    }

    public bool IsLibrary => Section == AppSection.Library;
    public bool IsBrowse => Section == AppSection.Browse;
    public bool IsSchedule => Section == AppSection.Schedule;

    public RelayCommand GoLibraryCommand { get; }
    public RelayCommand GoBrowseCommand { get; }
    public RelayCommand GoScheduleCommand { get; }
}
