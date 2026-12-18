using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;

namespace Performeter.Desktop.Shell;

public abstract partial class TableScreen<T> : Screen where T : class
{
    private readonly List<T> rows = [];
    [ObservableProperty] private T? selectedRow;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private string filter;
    [ObservableProperty] private bool live = true;

    protected TableScreen(string title, string icon, ILogger logger, string[] filters,
        string initialSort, ListSortDirection order = ListSortDirection.Ascending) : base(title, icon, logger)
    {
        Filters = filters;
        filter = filters[0];
        View = new ListCollectionView(rows);
        View.SortDescriptions.Add(new SortDescription(initialSort, order));
        View.Filter = item => Matches((T)item, Search.Trim(), Filter);
    }

    public ListCollectionView View { get; }
    public string[] Filters { get; }
    public override bool AutoRefresh => Live;
    protected abstract bool Matches(T row, string search, string filter);
    protected abstract object Key(T row);
    protected abstract List<T> Read(CancellationToken token);

    partial void OnSearchChanged(string value) => View.Refresh();
    partial void OnFilterChanged(string value) => View.Refresh();

    [RelayCommand]
    public override Task RefreshAsync() => RunAsync(LoadAsync, false);

    protected async Task LoadAsync(CancellationToken token)
    {
        var result = await Task.Run(() => Read(token), token);
        var previousKey = SelectedRow is null ? null : Key(SelectedRow);
        rows.Clear();
        rows.AddRange(result);
        View.Refresh();
        if (previousKey != null)
        {
            SelectedRow = rows.FirstOrDefault(row => Key(row).Equals(previousKey) && View.Contains(row));
        }
    }
}
