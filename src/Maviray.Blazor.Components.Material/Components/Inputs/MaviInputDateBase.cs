using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     Abstract base class for date input components (both nullable and non-nullable).
///     Contains all shared logic for date parsing, formatting, and calendar picker functionality.
/// </summary>
/// <typeparam name="TValue">Either DateTime or DateTime?</typeparam>
/// <typeparam name="TComponent">
///     Deriving Type. Its public methods are kept when trimming, because JavaScript calls its [JSInvokable] methods
///     through <see cref="DotNetObjectReference{TValue}" />.
/// </typeparam>
public abstract class MaviInputDateBase<TValue,
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] TComponent>
    : MaviMaterialInputBase<TValue> where TComponent : MaviInputDateBase<TValue, TComponent>
{
    protected ElementReference _containerRef;
    protected DotNetObjectReference<TComponent>? _dotNetRef;
    protected bool _isCalendarOpen;
    protected string? _rawInputValue;

    // The calendar button and the input, set by the derived markup: focus goes back to one of them when the
    // calendar closes itself.
    private protected ElementReference CalendarButtonRef;
    private protected ElementReference InputRef;

    private readonly OutsideClickListener _outsideClick = new();
    private readonly GregorianDateFormat _gregorianFormat = new();
    private DatePickerScript? _script;
    private bool _returnFocusAfterRender;
    private bool _disposed;

    #region Protected Properties

    protected CultureInfo CurrentCulture => FormatCulture ?? CultureInfo.CurrentCulture;

    /// <summary>
    ///     The format the field writes and reads its text with: <see cref="CurrentCulture" /> in the Gregorian calendar,
    ///     like the date picker, also for a culture whose default calendar is another one (ar-SA, th-TH, fa-IR).
    /// </summary>
    protected DateTimeFormatInfo TextFormat => _gregorianFormat.For(CurrentCulture);

    /// <summary>
    ///     The calendar opens only on a field the user can edit, so a disabled or read-only field offers no way to
    ///     pick a new date.
    /// </summary>
    protected bool CanOpenCalendar => UseCalendarPicker && !Disabled && !Readonly;

    /// <summary>
    ///     The calendar button takes the end icon's place unless the app sets its own end icon.
    /// </summary>
    private protected bool ShowsCalendarButton => UseCalendarPicker && string.IsNullOrEmpty(EndIcon);

    /// <summary>
    ///     Classes for the calendar button, styled as disabled when the calendar cannot open.
    /// </summary>
    protected string GetCalendarButtonClass() => BuildEndIconClass(!CanOpenCalendar);

    #endregion

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // A field that turns disabled or read-only closes its calendar, so no grid is left to take keys.
        if (!CanOpenCalendar)
        {
            _isCalendarOpen = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        await base.OnAfterRenderAsync(firstRender);

        if (_returnFocusAfterRender)
        {
            _returnFocusAfterRender = false;
            await ElementFocus.TryFocusAsync(ShowsCalendarButton ? CalendarButtonRef : InputRef);
        }

        // The script loads when the calendar first opens. Without it the calendar still works, but a click outside
        // the field no longer closes it; the failure is logged and the next render tries again.
        await _outsideClick.SyncAsync(() => _isCalendarOpen && !_disposed, AttachOutsideClickAsync, DetachOutsideClickAsync, LogScriptFailure);
    }

    private DatePickerScript Script => _script ??= new(JsRuntime!, LogScriptFailure);

    private void LogScriptFailure(JSException ex) =>
        Logger?.LogWarning(ex, "The script of date input {Id} failed; a click outside the field no longer closes its calendar", Id);

    // On Blazor Server the component can be disposed during any await here. After that nothing is attached or
    // detached: the module and the .NET reference are disposed, and disposal detached what was attached.
    private async ValueTask AttachOutsideClickAsync()
    {
        var module = await Script.GetModuleAsync();

        if (_disposed)
            return;

        _dotNetRef ??= DotNetObjectReference.Create((TComponent)this);
        await module.InvokeVoidAsync("initializeDatePicker", _containerRef, _dotNetRef);
    }

    private async ValueTask DetachOutsideClickAsync()
    {
        var module = await Script.GetModuleAsync();

        if (_disposed)
            return;

        await module.InvokeVoidAsync("disposeDatePicker", _containerRef);
    }

    #region Attribute Inference

    // Inferred from the model property's attributes. Parameters always win, and the component never writes them.
    protected DateTime? InferredMin;
    protected DateTime? InferredMax;
    protected DateInputType? InferredDateInputType;

    protected DateTime? EffectiveMin => Min ?? InferredMin;

    protected DateTime? EffectiveMax => Max ?? InferredMax;

    // The parameter's default is Date, so only that value yields to an inferred type.
    protected DateInputType EffectiveDateInputType =>
        DateInputType == DateInputType.Date ? InferredDateInputType ?? DateInputType.Date : DateInputType;

    protected void InferDateAttributes(PropertyInfo propertyInfo)
    {
        var range = propertyInfo.GetCustomAttribute<RangeAttribute>();

        InferredMin = range?.Minimum as DateTime?;
        InferredMax = range?.Maximum as DateTime?;

        InferredDateInputType = propertyInfo.GetCustomAttribute<DataTypeAttribute>()?.DataType switch
        {
            null => null,
            DataType.DateTime => DateInputType.DateTime,
            DataType.Time => DateInputType.Time,
            _ => DateInputType.Date
        };
    }

    #endregion

    #region Date-Specific Parameters

    /// <summary>
    ///     Type of date input control to render.
    /// </summary>
    [Parameter]
    public DateInputType DateInputType { get; set; } = DateInputType.Date;

    /// <summary>
    ///     Minimum allowed date value.
    /// </summary>
    [Parameter]
    public DateTime? Min { get; set; }

    /// <summary>
    ///     Maximum allowed date value.
    /// </summary>
    [Parameter]
    public DateTime? Max { get; set; }

    /// <summary>
    ///     Format string for displaying the date.
    ///     Common formats:
    ///     - "dd/MM/yyyy" (European: 25/12/2024)
    ///     - "MM/dd/yyyy" (US: 12/25/2024)
    ///     - "dd.MM.yyyy" (German: 25.12.2024)
    ///     - "yyyy-MM-dd" (ISO: 2024-12-25)
    /// </summary>
    [Parameter]
    public string? DisplayFormat { get; set; }

    /// <summary>
    ///     Culture info used for parsing and formatting date values. Defaults to <see cref="CultureInfo.CurrentCulture" />.
    /// </summary>
    [Parameter]
    public CultureInfo? FormatCulture { get; set; }

    /// <summary>
    ///     When true, shows a custom calendar picker instead of native browser input.
    ///     Default is true.
    /// </summary>
    [Parameter]
    public bool UseCalendarPicker { get; set; } = true;

    [Inject]
    private IJSRuntime? JsRuntime { get; set; }

    #endregion

    #region Lifecycle Methods

    /// <summary>
    ///     Closes the calendar after a click outside the field. Focus stays where the user clicked.
    /// </summary>
    [JSInvokable]
    public void CloseCalendar()
    {
        _isCalendarOpen = false;
        StateHasChanged();
    }

    protected override async ValueTask DisposeAsyncCore()
    {
        _disposed = true;

        if (_script is not null)
        {
            await _script.DisposeAsync(module =>
                _outsideClick.IsAttached ? module.InvokeVoidAsync("disposeDatePicker", _containerRef) : ValueTask.CompletedTask);
        }

        _dotNetRef?.Dispose();

        await base.DisposeAsyncCore();
    }

    #endregion

    #region Input Handling

    /// <summary>
    ///     A click in the field is for typing: it closes an open calendar and leaves focus in the field. Only a field
    ///     whose own end icon took the calendar button's place opens the calendar this way.
    /// </summary>
    protected void HandleInputClick()
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        if (_isCalendarOpen)
        {
            _isCalendarOpen = false;
        }
        else if (CanOpenCalendar && !ShowsCalendarButton)
        {
            _isCalendarOpen = true;
        }
    }

    protected void ToggleCalendar()
    {
        if (CanOpenCalendar)
        {
            _isCalendarOpen = !_isCalendarOpen;
        }
    }

    /// <summary>
    ///     The calendar reports that it opened or closed. When it closed itself (a day was chosen, or Escape or OK
    ///     was pressed), focus goes back to the calendar button, or to the field when there is no button.
    /// </summary>
    private protected void OnCalendarOpenChanged(bool isOpen)
    {
        _isCalendarOpen = isOpen;

        if (!isOpen)
        {
            _returnFocusAfterRender = true;
        }
    }

    #endregion

    #region Date Formatting and Parsing

    /// <summary>
    ///     Gets the display format based on DateInputType and DisplayFormat parameter.
    /// </summary>
    protected string GetDisplayFormat()
    {
        if (!string.IsNullOrEmpty(DisplayFormat))
        {
            return DisplayFormat;
        }

        return EffectiveDateInputType switch
        {
            DateInputType.Date => "d", // Short date pattern from culture
            DateInputType.DateTime => "g", // Short date/time pattern
            DateInputType.Time => "t", // Short time pattern
            DateInputType.Month => "Y", // Year month pattern
            DateInputType.Week => "yyyy-'W'ww",
            _ => "d"
        };
    }

    /// <summary>
    ///     Gets all possible parse formats for the current DateInputType.
    /// </summary>
    protected string[] GetParseFormats()
    {
        // If custom DisplayFormat is set, prioritize it
        if (!string.IsNullOrEmpty(DisplayFormat))
        {
            var formats = new List<string> { DisplayFormat };

            // Add common variations and fallback formats
            formats.AddRange(GetCommonFormatsForType());

            return formats.ToArray();
        }

        return GetCommonFormatsForType();
    }

    /// <summary>
    ///     Gets common parse formats based on the DateInputType
    /// </summary>
    protected string[] GetCommonFormatsForType()
    {
        return EffectiveDateInputType switch
        {
            DateInputType.Date =>
            [
                "d", // Culture short date, first so an ambiguous 11/12/2026 reads the way the field shows it
                "yyyy-MM-dd", // ISO 8601
                "dd/MM/yyyy", // Common format
                "MM/dd/yyyy", // US format
                "dd.MM.yyyy", // European format
                "d/M/yyyy", // Short format
                "d.M.yyyy", // Short European
                "M/d/yyyy", // Short US
                "yyyy/MM/dd", // Asian format
                "dd-MM-yyyy", // Dashed format
                "MM-dd-yyyy", // Dashed US
                "yyyyMMdd", // Compact format
                "D" // Culture long date
            ],
            DateInputType.DateTime =>
            [
                "g", // Culture general date/time, first so an ambiguous date reads the way the field shows it
                "G", // Culture general date/time with seconds
                "yyyy-MM-ddTHH:mm", // ISO 8601
                "yyyy-MM-ddTHH:mm:ss", // ISO 8601 with seconds
                "yyyy-MM-dd HH:mm", // Space separated
                "yyyy-MM-dd HH:mm:ss", // Space separated with seconds
                "dd/MM/yyyy HH:mm",
                "MM/dd/yyyy HH:mm",
                "dd.MM.yyyy HH:mm:ss",
                "dd/MM/yyyy HH:mm:ss",
                "MM/dd/yyyy HH:mm:ss"
            ],
            DateInputType.Time =>
            [
                "t", // Culture short time
                "HH:mm", // 24-hour
                "HH:mm:ss", // 24-hour with seconds
                "h:mm tt", // 12-hour with AM/PM
                "h:mm:ss tt", // 12-hour with seconds
                "hh:mm tt",
                "T" // Culture long time
            ],
            DateInputType.Month =>
            [
                "yyyy-MM", // ISO
                "MM/yyyy",
                "MM-yyyy",
                "yyyy/MM",
                "Y" // Culture year month
            ],
            DateInputType.Week =>
            [
                "yyyy-'W'ww", // ISO week format
                "yyyy-Www"
            ],
            _ => ["d"]
        };
    }

    #endregion

    #region Abstract Methods - To be implemented by derived classes

    /// <summary>
    ///     Parses the input string into the appropriate date type (DateTime or DateTime?)
    /// </summary>
    protected abstract override bool TryParseValueFromString(
        string? value,
        [MaybeNullWhen(false)]
        out TValue result,
        [NotNullWhen(false)]
        out string? validationErrorMessage);

    /// <summary>
    ///     Gets the display value for the input field
    /// </summary>
    protected abstract string? GetDisplayValue();

    /// <summary>
    ///     Handles change events (blur)
    /// </summary>
    protected abstract override Task HandleChange(ChangeEventArgs e);

    #endregion
}