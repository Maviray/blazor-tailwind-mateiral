using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Material.Components.Interop;
using Microsoft.AspNetCore.Components;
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
    protected IJSObjectReference? _jsModule;
    protected string? _rawInputValue;
    private readonly OutsideClickListener _outsideClick = new();

    #region Protected Properties

    protected CultureInfo CurrentCulture => FormatCulture ?? CultureInfo.CurrentCulture;

    /// <summary>
    ///     The calendar opens only on a field the user can edit, so a disabled or read-only field offers no way to
    ///     pick a new date.
    /// </summary>
    protected bool CanOpenCalendar => UseCalendarPicker && !Disabled && !Readonly;

    /// <summary>
    ///     Classes for the calendar button, styled as disabled when the calendar cannot open.
    /// </summary>
    protected string GetCalendarButtonClass() => BuildEndIconClass(!CanOpenCalendar);

    #endregion

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        await base.OnAfterRenderAsync(firstRender);

        if (firstRender && UseCalendarPicker)
        {
            if (JsRuntime == null)
            {
                throw new InvalidOperationException("IJSRuntime is not available. Ensure it is properly injected.");
            }

            _jsModule = await JsRuntime.InvokeAsync<IJSObjectReference>("import", "./_content/Maviray.Blazor.Components.Material/js/maviDatePickerJsInterop.js");
        }

        if (_jsModule != null)
        {
            var module = _jsModule;

            await _outsideClick.SyncAsync(
                () => _isCalendarOpen,
                () => module.InvokeVoidAsync("initializeDatePicker", _containerRef, _dotNetRef),
                () => module.InvokeVoidAsync("disposeDatePicker", _containerRef));
        }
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
    ///     Culture info used for parsing and formatting date values. Defaults to current UI culture.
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

    [JSInvokable]
    public void CloseCalendar()
    {
        _isCalendarOpen = false;
        StateHasChanged();
    }

    protected override async ValueTask DisposeAsyncCore()
    {
        if (_jsModule != null)
        {
            try
            {
                if (_outsideClick.IsAttached)
                {
                    await _jsModule.InvokeVoidAsync("disposeDatePicker", _containerRef);
                }

                await _jsModule.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The circuit is gone, so the browser has already discarded the listeners.
            }
        }

        _dotNetRef?.Dispose();

        await base.DisposeAsyncCore();
    }

    #endregion

    #region Input Handling

    protected void HandleInputClick()
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        if (CanOpenCalendar)
        {
            _isCalendarOpen = !_isCalendarOpen;
        }
    }

    protected void ToggleCalendar()
    {
        if (CanOpenCalendar)
        {
            _isCalendarOpen = !_isCalendarOpen;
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