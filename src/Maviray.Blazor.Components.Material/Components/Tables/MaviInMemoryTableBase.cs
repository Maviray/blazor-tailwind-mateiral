using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Constants;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Tables;

public abstract class MaviInMemoryTableBase : MaviComponentBase, IAsyncDisposable
{
    private const string HANDLE_OUTSIDE_CLICK_METHOD_TITLE = "HandleOutsideClick";

    private DotNetObjectReference<MaviInMemoryTableBase>? _dotNetRef;
    private readonly OutsideClickListener _outsideClick = new();

    private Timer? _filterDebounceTimer;

    private bool _needsRender = true;
    private List<MaviTableColumn>? _visibleColumnsCache;

    protected TableDataCollection? Collection;
    protected bool ContextMenuVisible;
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

    [Inject]
    protected IJSRuntime? JsRuntime { get; set; }

    public TableRowContextMenuDisplayStyle TableRowContextMenuDisplayStyle => Parameters?.TableRowContextMenuDisplayStyle ?? TableRowContextMenuDisplayStyle.DropDown;
    public string ContextMenuId => $"context-menu-{Id}";

    protected IReadOnlyList<MaviTableColumn> VisibleColumns =>
        _visibleColumnsCache ??= Collection?.Columns
            .Where(c => c.Visible)
            .OrderBy(c => c.Sequence)
            .ToList() ?? [];

    protected BackdropOpacity BackdropOpacity => Parameters?.BackdropOpacity ?? BackdropOpacity.Lighten;
    protected ZIndex ZIndex => Parameters?.ZIndex ?? ZIndex.Forty;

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

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await _outsideClick.SyncAsync(() => IsAnyContextMenuOpen, SubscribeElementsAsync, UnsubscribeElementsAsync);

        await base.OnAfterRenderAsync(firstRender);
    }

    private bool IsAnyContextMenuOpen =>
        ContextMenuVisible || (Collection?.GetCurrentPageRows().Any(row => row.ContextMenuVisible) ?? false);

    private async ValueTask SubscribeElementsAsync() => await SubscribeElements();

    private async ValueTask UnsubscribeElementsAsync()
    {
        try
        {
            if (JsRuntime != null)
            {
                await JsRuntime.InvokeVoidAsync(JsInteropConstants.UN_REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER, Id);
            }
        }
        catch (JSException ex)
        {
            Logger?.Error(ex, ex.Message);
        }
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        Parameters ??= new();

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

    protected virtual void ToggleMainContextMenuDropDown(MouseClickEventArgs mouseEventArgs)
    {
        ContextMenuVisible = !ContextMenuVisible;
        _needsRender = true;
    }

    protected virtual void ToggleRowContextMenuDropDown(MaviTableRow row, MouseClickEventArgs mouseEventArgs)
    {
        row.ContextMenuVisible = !row.ContextMenuVisible;
        _needsRender = true;
    }

    protected virtual async Task ContextMenuClick(MaviTableContextMenuItem? item)
    {
        ContextMenuVisible = false;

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
        row.ContextMenuVisible = false;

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

        return Parameters?.MaxCellCharsToDisplay > 0 ? cell.Value.TrimToLengthWithDots(Parameters.MaxCellCharsToDisplay) : cell.Value;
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

    #region handle outside click

    protected async Task SubscribeElements()
    {
        try
        {
            _dotNetRef ??= DotNetObjectReference.Create(this);

            if (JsRuntime != null)
            {
                await JsRuntime.InvokeVoidAsync(
                    JsInteropConstants.REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER,
                    Id,
                    _dotNetRef,
                    HANDLE_OUTSIDE_CLICK_METHOD_TITLE);
            }
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, ex.Message);
        }
    }

    [JSInvokable]
    public void HandleOutsideClick(string clickedMenuId)
    {
        try
        {
            // Close main menu if the click was NOT inside it
            if (clickedMenuId != ContextMenuId)
            {
                ContextMenuVisible = false;
            }

            // Close all row menus that were NOT clicked
            if (Collection != null)
            {
                foreach (var row in Collection.GetCurrentPageRows())
                {
                    if (clickedMenuId != row.ContextMenuId)
                    {
                        row.ContextMenuVisible = false;
                    }
                }
            }

            _needsRender = true;
            StateHasChanged();
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, ex.Message);
        }
    }

    private bool _disposed;

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_disposed)
            {
                return;
            }

            if (_outsideClick.IsAttached && JsRuntime != null)
            {
                await JsRuntime.InvokeVoidAsync(
                    JsInteropConstants.UN_REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER,
                    Id);
            }

            _dotNetRef?.Dispose();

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