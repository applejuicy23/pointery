using System.Collections.ObjectModel;
using Pointery.Core.Abstractions;
using Pointery.Core.Models;

namespace Pointery.ViewModels;

public sealed class BrowseViewModel : ViewModelBase
{
    private readonly ICatalogAdapter _adapter;
    private string _query = string.Empty;
    private string _status = "Search is stubbed — adapter wiring comes next.";
    private int _page = 1;

    public BrowseViewModel(ICatalogAdapter adapter)
    {
        _adapter = adapter;
        SearchCommand = new RelayCommand(async _ => await SearchAsync());
        NextPageCommand = new RelayCommand(async _ =>
        {
            _page++;
            await SearchAsync();
        });
        PrevPageCommand = new RelayCommand(async _ =>
        {
            if (_page > 1) _page--;
            await SearchAsync();
        }, _ => _page > 1);
    }

    public string Query
    {
        get => _query;
        set => SetField(ref _query, value);
    }

    public string Status
    {
        get => _status;
        private set => SetField(ref _status, value);
    }

    public int Page
    {
        get => _page;
        private set => SetField(ref _page, value);
    }

    public ObservableCollection<CatalogEntry> Results { get; } = new();

    public RelayCommand SearchCommand { get; }
    public RelayCommand NextPageCommand { get; }
    public RelayCommand PrevPageCommand { get; }

    public string SourceName => _adapter.Name;

    private async Task SearchAsync()
    {
        try
        {
            var page = await _adapter.SearchAsync(Query, Page, pageSize: 10);
            Results.Clear();
            foreach (var item in page.Items)
                Results.Add(item);
            Page = page.Page;
            Status = $"{page.Items.Count} result(s) · {_adapter.Name} · page {page.Page}";
        }
        catch (Exception ex)
        {
            Status = $"Search failed: {ex.Message}";
        }
    }
}
