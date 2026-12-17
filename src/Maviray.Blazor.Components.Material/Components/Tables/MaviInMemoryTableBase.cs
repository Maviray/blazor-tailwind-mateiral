using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Menus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Maviray.Blazor.Components.Material.Components.Tables;

public abstract class MaviInMemoryTableBase : MaviComponentBase, IAsyncDisposable
{
    // The header and the footer share one background and one text color, the theme's table roles.
    private protected const string HEADER_BACKGROUND_CLASS = "bg-(--theme-table-header)";
    private protected const string HEADER_TEXT_CLASS = "text-(--theme-on-table-header)";

    // The color of the table's outline and of the lines between its rows.
    private protected const string BORDER_COLOR_CLASS = "border-(--theme-table-border)";

    // A column's title in the header: small, uppercase and letter-spaced.
    private protected const string COLUMN_TITLE_CLASS = "text-xs font-semibold uppercase tracking-wider leading-5 font-ui";

    private Timer? _filterDebounceTimer;

    private bool _needsRender = true;
    private List<MaviTableColumn>? _visibleColumnsCache;

    private readonly TableParameters _defaultParameters = new();

    protected TableDataCollection? Collection;
    protected IEnumerable<MaviTableContextMenuItem>? MainMenuItems;

    [Parameter]
    public Func<Task<TableDataCollection>>? FetchData { get; set; }

    [Parameter]
    public Func<Task<IEnumerable<MaviTableContextMenuItem>>>? ConstructContextMenu { get; set; }

    [Parameter]
    public TableParameters? Parameters { get; set; }

    [Parameter]
    public EventCallback<MaviTableContextMenuItem> OnMainContextMenuClick { get; set; }

    [Parameter]
    public EventCallback<TableClickData> OnRowClick { get; set; }

    [Parameter]
    public EventCallback<MaviTableRowContextMenuItem> OnRowContextMenuClick { get; set; }

    [Parameter]
    public RenderFragment? NoDataContent { get; set; }

    // The parameters the app passed, or the defaults when it passed none. Parameters itself stays as the app set it.
    protected TableParameters EffectiveParameters => Parameters ?? _defaultParameters;

    public TableRowContextMenuDisplayStyle TableRowContextMenuDisplayStyle => EffectiveParameters.TableRowContextMenuDisplayStyle;
    public string ContextMenuId => $"context-menu-{Id}";

    protected IReadOnlyList<MaviTableColumn> VisibleColumns =>
        _visibleColumnsCache ??= Collection?.Columns
            .Where(c => c.Visible)
            .OrderBy(c => c.Sequence)
            .ToList() ?? [];

    protected BackdropOpacity BackdropOpacity => EffectiveParameters.BackdropOpacity;
    protected ZIndex ZIndex => EffectiveParameters.ZIndex;

    public virtual int TotalEffectiveColumnsNumber
    {
        get
        {
            var collectionColumns = Collection?.Columns.Count(c => c.Visible) ?? 0;
            return collectionColumns + 1; // +1 for action column
        }
    }

    // public List<MaviTableRow> Rows => DataCollection?.Rows;

    protected override async Task OnInitializedAsync()
    {
        await RefreshTable();

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // New parameters from the parent must reach the screen; ShouldRender only skips no-op event re-renders.
        _needsRender = true;

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    public virtual async Task Refresh()
    {
        await RefreshTable();

        _needsRender = true;
        StateHasChanged();
    }

    protected virtual async Task RefreshTable()
    {
        await BuildCollection();
        await BuildContextMenu();

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual async Task BuildCollection()
    {
        try
        {
            if (FetchData != null)
            {
                Collection = await FetchData.Invoke();
                _needsRender = true;
            }

            _visibleColumnsCache = null;
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, "Failed to fetch data for grid");
        }
    }

    protected virtual async Task BuildContextMenu()
    {
        if (ConstructContextMenu != null)
        {
            try
            {
                MainMenuItems = await ConstructContextMenu.Invoke();
            }
            catch (Exception ex)
            {
                Logger?.Error(ex, "Failed to construct main context menu.");
            }
        }
    }

    protected virtual string GetRowCss(MaviTableRow row) => string.Empty;

    protected virtual string GetCellTextCss(MaviTableColumn column) => string.Empty;

    protected virtual void SortByColumn(string columnKey)
    {
        Collection?.SortByColumn(columnKey);
        _needsRender = true;
    }

    protected virtual void GoToPage(int page)
    {
        if (Collection is null)
        {
            return;
        }

        var target = Math.Clamp(page, 1, Math.Max(Collection.TotalPages, 1));

        if (target != Collection.CurrentPage)
        {
            Collection.CurrentPage = target;
            _needsRender = true;
        }
    }

    protected virtual async Task UpdatePageSize(ChangeEventArgs e)
    {
        if (Collection == null)
        {
            return;
        }

        if (!int.TryParse(e?.Value?.ToString(), out var newSize))
        {
            return;
        }

        Collection.PageSize = newSize;
        Collection.CurrentPage = 1;
        _needsRender = true;
    }

    protected virtual async Task ContextMenuClick(MaviTableContextMenuItem? item)
    {
        if (OnMainContextMenuClick.HasDelegate)
        {
            await OnMainContextMenuClick.InvokeAsync(item);
        }

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual async Task RowClick(MaviTableRow row, MaviTableColumn column)
    {
        if (OnRowClick.HasDelegate)
        {
            await OnRowClick.InvokeAsync(new(row, column));
        }

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual async Task RowContextMenuItemClick(MouseEventArgs args, MaviTableRow row, MaviTableRowContextMenuItem? action)
    {
        if (OnRowContextMenuClick.HasDelegate)
        {
            await OnRowContextMenuClick.InvokeAsync(action);
        }

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected virtual void UpdateColumnFilter(string columnKey, ChangeEventArgs args)
    {
        _filterDebounceTimer?.Dispose();

        _filterDebounceTimer = new(_ =>
        {
            InvokeAsync(() =>
            {
                var filterText = args.Value?.ToString() ?? string.Empty;

                Collection?.SetColumnFilter(columnKey, filterText);

                _needsRender = true;
                StateHasChanged();
            });
        }, null, 300, Timeout.Infinite);

        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }
    }

    protected string TrimCellValue(MaviTableCell? cell)
    {
        if (cell is null)
        {
            return string.Empty;
        }

        return EffectiveParameters.MaxCellCharsToDisplay > 0 ? cell.Value.TrimToLengthWithDots(EffectiveParameters.MaxCellCharsToDisplay) : cell.Value;
    }

    protected override bool ShouldRender()
    {
        if (_needsRender)
        {
            _needsRender = false;
            return true;
        }

        return false;
    }

    #region context menus

    // The main menu's items as its menu shows them.
    private protected static IReadOnlyList<MenuPopupItem> ToMenuItems(IEnumerable<MaviTableContextMenuItem> items) =>
        items.Select(item => new MenuPopupItem(item.Title ?? string.Empty) { Disabled = item.Disabled == true }).ToList();

    // A row's actions as its menu shows them.
    private protected static IReadOnlyList<MenuPopupItem> ToMenuItems(MaviTableRow row) =>
        row.ContextActions.Select(action => new MenuPopupItem(action.Title) { Disabled = action.Disabled }).ToList();

    // The main menu reports the item at that place in its list.
    private protected Task MainMenuItemChosen(int index) => ContextMenuClick(MainMenuItems?.ElementAtOrDefault(index));

    // A row's menu reports the action at that place in its list. A keyboard choice has no mouse, so the arguments are empty.
    private protected Task RowMenuItemChosen(MaviTableRow row, int index) =>
        RowContextMenuItemClick(new MouseEventArgs(), row, index < row.ContextActions.Count ? row.ContextActions[index] : null);

    // A row's menu opens above its button on the last rows of the page, where it would run past the table's bottom
    // edge: rows in the lower half of the page that have fewer rows below them than the menu has items.
    private protected static bool OpensRowMenuUpward(int rowIndex, int pageRowCount, int itemCount) =>
        rowIndex > pageRowCount / 2 && rowIndex >= pageRowCount - itemCount;

    #endregion

    #region dispose

    private bool _disposed;

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_disposed)
            {
                return;
            }

            if (_filterDebounceTimer != null)
            {
                await _filterDebounceTimer.DisposeAsync();
            }

            _disposed = true;
            GC.SuppressFinalize(this);

            if (EnableLifeCycleLogging)
            {
                Logger?.LogDebugLifeCycle(Id, GetType());
            }
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, ex.Message);
        }
    }

    #endregion
}