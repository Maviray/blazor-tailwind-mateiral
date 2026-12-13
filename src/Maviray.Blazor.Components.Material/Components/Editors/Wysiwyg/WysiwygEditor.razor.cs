using Maviray.Blazor.Components.Core.Constants;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Core.Extensions;
using Ganss.Xss;
using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Editors.Wysiwyg;

public partial class WysiwygEditor : IAsyncDisposable
{
    private const string JsModulePath =
        "./_content/Maviray.Blazor.Components.Material/js/maviWysiwygJsInterop.js";

    private ElementReference _surfaceRef;

    // Set only once start-up has written the HTML to the surface, so every "_jsModule is null" check also covers
    // start-up: reads return the HTML and commands do nothing. _importedModule is kept for disposal.
    private IJSObjectReference? _jsModule;
    private IJSObjectReference? _importedModule;
    private bool _disposed;
    private DotNetObjectReference<WysiwygEditor>? _dotNetRef;
    private readonly OutsideClickListener _outsideClick = new();
    private IHtmlSanitizer _sanitizer = WysiwygHtmlSanitizer.Default;
    private static readonly ThemeRoleClassSet _primary = ThemeRoleClasses.For(ThemeColorScheme.Primary);
    private string? _openPopover;
    private string _linkUrl = string.Empty;
    private string _linkText = string.Empty;

    // The editor's current sanitized HTML, and the last Content parameter seen. The editor never writes Content: a
    // parent re-render re-sends it and would reset the write. A Content the parent changes replaces _html.
    private string? _html;
    private string? _lastContent;

    private const int TableGridMax = 8;
    private int _tableHoverRows;
    private int _tableHoverCols;

    [Inject] private IJSRuntime? JsRuntime { get; set; }

    [Inject] private IServiceProvider ServiceProvider { get; set; } = default!;

    #region Content parameters

    [Parameter] public string? Content { get; set; }
    [Parameter] public EventCallback<string?> ContentChanged { get; set; }
    [Parameter] public string? Placeholder { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public string MinHeight { get; set; } = "240px";

    #endregion

    #region Save / Refresh parameters

    [Parameter] public bool ShowSaveButton { get; set; }
    [Parameter] public EventCallback<string> OnSave { get; set; }
    [Parameter] public bool ShowRefreshButton { get; set; }
    [Parameter] public Func<Task<string?>>? RefreshContentProvider { get; set; }

    #endregion

    #region Code view / fullscreen parameters

    [Parameter] public bool ShowCodeViewButton { get; set; } = true;
    [Parameter] public bool ShowFullscreenButton { get; set; } = true;

    private bool _codeView;
    private bool _fullscreen;
    private string _codeHtml = string.Empty;

    #endregion

    #region Font / color parameters

    [Parameter] public IEnumerable<string>? FontFamilies { get; set; }
    [Parameter] public IEnumerable<string>? ColorPalette { get; set; }
    [Parameter] public IEnumerable<int>? FontSizes { get; set; }

    private IEnumerable<string> EffectiveFonts => FontFamilies ?? WysiwygDefaults.Fonts;
    private IEnumerable<string> EffectiveColors => ColorPalette ?? WysiwygDefaults.Colors;
    private IEnumerable<int> EffectiveSizes => FontSizes ?? WysiwygDefaults.Sizes;
    private string _currentFont = "Helvetica";
    private int _currentFontSize = 16;

    #endregion

    #region Image parameters

    [Parameter] public long MaxImageBytes { get; set; } = 5 * 1024 * 1024;

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();

        // An app can register its own IHtmlSanitizer to change what content is allowed.
        _sanitizer = ServiceProvider.GetService<IHtmlSanitizer>() ?? WysiwygHtmlSanitizer.Default;
    }

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();

        if (string.Equals(Content, _lastContent, StringComparison.Ordinal))
        {
            return;
        }

        _lastContent = Content;

        // A Content that is already the editor's HTML (the parent echoing a ContentChanged value) writes nothing.
        if (string.Equals(Content, _html, StringComparison.Ordinal))
        {
            return;
        }

        _html = Sanitize(Content);

        // Before start-up completes, the start-up loop writes _html.
        if (_jsModule is not null)
        {
            try
            {
                await _jsModule.InvokeVoidAsync("setHtml", _surfaceRef, _html ?? string.Empty);
            }
            catch (JSException ex)
            {
                Logger?.Error(ex, ex.Message);
            }
            catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException)
            {
                // The circuit or the module is gone, so there is no surface left to write to.
            }
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (JsRuntime is null)
        {
            return;
        }

        if (firstRender)
        {
            await StartEditorAsync(JsRuntime);
        }

        var jsRuntime = JsRuntime;

        // Popovers close on outside clicks, so listen only while one is open.
        await _outsideClick.SyncAsync(
            () => _openPopover is not null,
            () => jsRuntime.InvokeVoidAsync(JsInteropConstants.REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER, Id, _dotNetRef, nameof(HandleOutsideClick)),
            () => jsRuntime.InvokeVoidAsync(JsInteropConstants.UN_REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER, Id));
    }

    /// <summary>
    ///     Imports the script, connects the surface and writes the editor's HTML to it. The surface renders empty, so the module is
    ///     published to <see cref="_jsModule" /> only at the end, once the surface holds the HTML.
    /// </summary>
    private async Task StartEditorAsync(IJSRuntime jsRuntime)
    {
        var module = await jsRuntime.InvokeAsync<IJSObjectReference>("import", JsModulePath);

        if (_disposed)
        {
            return;
        }

        _importedModule = module;
        _dotNetRef = DotNetObjectReference.Create(this);
        await module.InvokeVoidAsync("initialize", _surfaceRef, _dotNetRef);

        // SetContentAsync or the parent can change the HTML while a call is in flight, so write until the surface holds the latest.
        var written = string.Empty;

        while (!_disposed && !string.Equals(written, _html ?? string.Empty, StringComparison.Ordinal))
        {
            written = _html ?? string.Empty;
            await module.InvokeVoidAsync("setHtml", _surfaceRef, written);
        }

        if (!_disposed)
        {
            _jsModule = module;
        }
    }

    private bool IsInteractive => !ReadOnly && !Disabled;

    private void TogglePopover(string name)
    {
        _openPopover = _openPopover == name ? null : name;
    }

    private bool IsPopoverOpen(string name) => _openPopover == name;

    [JSInvokable]
    public void HandleOutsideClick(string clickedId)
    {
        try
        {
            if (clickedId != Id)
            {
                _openPopover = null;
                StateHasChanged();
            }
        }
        catch (Exception ex)
        {
            Logger?.Error(ex, ex.Message);
        }
    }

    #region Public API

    /// <summary>Returns the editor's current HTML, sanitized.</summary>
    public async Task<string> GetContentAsync()
    {
        if (_jsModule is null) return _html ?? string.Empty;
        return Sanitize(await _jsModule.InvokeAsync<string>("getHtml", _surfaceRef)) ?? string.Empty;
    }

    public async Task<string> GetTextAsync()
    {
        if (_jsModule is null) return string.Empty;
        return await _jsModule.InvokeAsync<string>("getText", _surfaceRef);
    }

    /// <summary>Replaces the editor's content. The HTML is sanitized before it reaches the page.</summary>
    public async Task SetContentAsync(string? html)
    {
        var safeHtml = Sanitize(html) ?? string.Empty;

        if (_jsModule is not null)
        {
            await _jsModule.InvokeVoidAsync("setHtml", _surfaceRef, safeHtml);
        }
        await RaiseContentChangedAsync(safeHtml);
    }

    public Task ClearAsync() => SetContentAsync(string.Empty);

    public async Task FocusAsync()
    {
        if (_jsModule is not null)
        {
            await _jsModule.InvokeVoidAsync("focus", _surfaceRef);
        }
    }

    public async Task RefreshAsync()
    {
        var html = RefreshContentProvider is null
            ? string.Empty
            : await RefreshContentProvider.Invoke() ?? string.Empty;

        await SetContentAsync(html);
    }

    #endregion

    #region Internal helpers

    // Content read back from the page is sanitized too, so the app never receives unsafe HTML to store.
    private Task UpdateContentAsync(string? html) => RaiseContentChangedAsync(Sanitize(html));

    private string? Sanitize(string? html) => string.IsNullOrEmpty(html) ? html : _sanitizer.Sanitize(html);

    private async Task RaiseContentChangedAsync(string? html)
    {
        if (string.Equals(_html, html, StringComparison.Ordinal))
        {
            return;
        }

        _html = html;
        if (ContentChanged.HasDelegate)
        {
            await ContentChanged.InvokeAsync(html);
        }
    }

    [JSInvokable]
    public async Task OnEditorBlurAsync(string html)
    {
        // Until start-up has written the HTML, the surface is empty and does not hold the content.
        if (_jsModule is null)
        {
            return;
        }

        await UpdateContentAsync(html);
    }

    private async Task HandleSaveClickAsync()
    {
        if (!IsInteractive) return;

        var html = await GetContentAsync();
        await RaiseContentChangedAsync(html);
        if (OnSave.HasDelegate)
        {
            await OnSave.InvokeAsync(html);
        }
    }

    // Guards the toolbar button only; the public RefreshAsync stays host-callable.
    private Task HandleRefreshClickAsync() => IsInteractive ? RefreshAsync() : Task.CompletedTask;

    private void CloseLinkPopover()
    {
        _linkUrl = string.Empty;
        _linkText = string.Empty;
        _openPopover = null;
    }

    // Reset the grid highlight each time the table popover is opened or closed.
    private void ToggleTablePopover()
    {
        _tableHoverRows = 0;
        _tableHoverCols = 0;
        TogglePopover("table");
    }

    private async Task ToggleCodeViewAsync()
    {
        if (!IsInteractive) return;

        if (!_codeView)
        {
            _codeHtml = await GetContentAsync();
            _codeView = true;
        }
        else
        {
            _codeView = false;
            await SetContentAsync(_codeHtml);
        }
    }

    private async Task ToggleFullscreenAsync()
    {
        if (!IsInteractive) return;

        _fullscreen = !_fullscreen;
        if (_jsModule is not null)
        {
            await _jsModule.InvokeVoidAsync("toggleFullscreen", _surfaceRef, _fullscreen);
        }
    }

    private async Task ExecAsync(string command, string? value = null)
    {
        if (_jsModule is null || !IsInteractive) return;
        var html = await _jsModule.InvokeAsync<string>("exec", _surfaceRef, command, value);
        await UpdateContentAsync(html);
    }

    private async Task ApplyBlockStyleAsync(string tag)
    {
        _openPopover = null;
        if (_jsModule is null || !IsInteractive) return;
        var html = await _jsModule.InvokeAsync<string>("formatBlock", _surfaceRef, tag);
        await UpdateContentAsync(html);
    }

    private async Task ExecFromPopoverAsync(string command)
    {
        _openPopover = null;
        await ExecAsync(command);
    }

    private async Task ApplyFontAsync(string font)
    {
        _openPopover = null;
        _currentFont = font;
        if (_jsModule is null || !IsInteractive) return;
        var html = await _jsModule.InvokeAsync<string>("setFontName", _surfaceRef, font);
        await UpdateContentAsync(html);
    }

    private async Task ApplyFontSizeAsync(int px)
    {
        _openPopover = null;
        _currentFontSize = px;
        if (_jsModule is null || !IsInteractive) return;
        var html = await _jsModule.InvokeAsync<string>("setFontSize", _surfaceRef, $"{px}px");
        await UpdateContentAsync(html);
    }

    private async Task ApplyForeColorAsync(string color)
    {
        _openPopover = null;
        if (_jsModule is null || !IsInteractive) return;
        var html = await _jsModule.InvokeAsync<string>("setForeColor", _surfaceRef, color);
        await UpdateContentAsync(html);
    }

    private async Task ApplyBackColorAsync(string color)
    {
        _openPopover = null;
        if (_jsModule is null || !IsInteractive) return;
        var html = await _jsModule.InvokeAsync<string>("setBackColor", _surfaceRef, color);
        await UpdateContentAsync(html);
    }

    private async Task InsertLinkAsync()
    {
        _openPopover = null;
        if (_jsModule is null || !IsInteractive || string.IsNullOrWhiteSpace(_linkUrl) || !IsSafeLinkUrl(_linkUrl)) return;
        var html = await _jsModule.InvokeAsync<string>("insertLink", _surfaceRef, _linkUrl, _linkText);
        await UpdateContentAsync(html);
        _linkUrl = string.Empty;
        _linkText = string.Empty;
    }

    private static readonly string[] AllowedLinkSchemes = ["http", "https", "mailto", "tel"];

    /// <summary>
    ///     Allows http(s), mailto and tel links plus scheme-less (relative) URLs, and refuses script schemes
    ///     such as <c>javascript:</c>. Browsers ignore whitespace and control characters inside a scheme
    ///     ("java\tscript:"), so those are removed before the scheme is read.
    /// </summary>
    private static bool IsSafeLinkUrl(string url)
    {
        var compact = string.Concat(url.Where(c => c > ' '));
        var colon = compact.IndexOf(':');

        if (colon < 0)
        {
            return true;
        }

        // A colon after a path, query or fragment starts ("/a:b", "#x:y") is not a scheme.
        var pathStart = compact.IndexOfAny(['/', '?', '#']);

        if (pathStart >= 0 && pathStart < colon)
        {
            return true;
        }

        return AllowedLinkSchemes.Contains(compact[..colon], StringComparer.OrdinalIgnoreCase);
    }

    private void HoverTableCell(int rows, int cols)
    {
        _tableHoverRows = rows;
        _tableHoverCols = cols;
    }

    private async Task InsertTableAsync(int rows, int cols)
    {
        _openPopover = null;
        if (_jsModule is null || !IsInteractive) return;
        var html = await _jsModule.InvokeAsync<string>("insertTable", _surfaceRef, rows, cols);
        await UpdateContentAsync(html);
    }

    private async Task HandleImageSelectedAsync(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file is null || _jsModule is null || !IsInteractive) return;
        if (file.Size > MaxImageBytes) return;

        try
        {
            await using var stream = file.OpenReadStream(MaxImageBytes);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var base64 = Convert.ToBase64String(ms.ToArray());
            var dataUrl = $"data:{file.ContentType};base64,{base64}";

            var html = await _jsModule.InvokeAsync<string>("insertImage", _surfaceRef, dataUrl);
            await UpdateContentAsync(html);
        }
        catch (IOException ex)
        {
            Logger?.Error(ex, "WysiwygEditor: failed to read selected image.");
        }
    }

    #endregion

    public async ValueTask DisposeAsync()
    {
        _disposed = true;

        try
        {
            if (JsRuntime is not null && _outsideClick.IsAttached)
            {
                await JsRuntime.InvokeVoidAsync(JsInteropConstants.UN_REGISTER_OUT_OF_FOCUS_CALLBACK_LISTENER, Id);
            }
        }
        catch (JSDisconnectedException) { /* circuit gone */ }

        // Also when start-up was cut short and never published the module.
        if (_importedModule is not null)
        {
            try
            {
                await _importedModule.InvokeVoidAsync("dispose", _surfaceRef);
                await _importedModule.DisposeAsync();
            }
            catch (JSDisconnectedException) { /* circuit gone */ }
        }

        _dotNetRef?.Dispose();
    }
}
