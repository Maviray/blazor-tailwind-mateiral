using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Core.Components;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Material.Constants;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace Maviray.Blazor.Components.Material.Components.Inputs;

/// <summary>
///     Abstract base class for all Mavi input components.
///     Contains all shared C# logic for validation, theming, event handling, and CSS class building.
/// </summary>
/// <typeparam name="TValue">The type of the input value</typeparam>
public abstract class MaviMaterialInputBase<TValue> : MaviInputBase<TValue>, IAsyncDisposable
{
    #region Protected Properties

    /// <summary>
    ///     When true the label floats regardless of focus and content. Otherwise CSS floats it while the
    ///     input is focused or (see <see cref="FloatsLabelOnValue" />) not empty.
    /// </summary>
    protected virtual bool ForceLabelFloating => Disabled || Readonly;

    /// <summary>
    ///     A server-known "active" look (accent label, 2px accent outline), for states CSS focus cannot see,
    ///     such as an open option list. A disabled field never shows it, whatever this returns.
    /// </summary>
    protected virtual bool ShowActiveState => false;

    // The one place the classes read the active look, so a disabled field that still received focus keeps its
    // disabled colors.
    private bool IsActive => !Disabled && ShowActiveState;

    /// <summary>
    ///     Whether CSS floats the label once the input has content. Requires an input or textarea with
    ///     <c>placeholder=" "</c>, since emptiness is read from <c>:placeholder-shown</c>.
    /// </summary>
    protected virtual bool FloatsLabelOnValue => true;

    /// <summary>
    ///     Inline style for the field container: the field colors as CSS custom properties, read by the
    ///     label, icon, outline and control classes so those classes stay the same for every theme. The
    ///     outline rests neutral and takes the role's text color on focus; an errored field uses the error
    ///     color instead. The typed text stays neutral either way.
    /// </summary>
    protected internal string FieldThemeStyle =>
        HasError
            ? ERROR_FIELD_STYLE
            : FieldStyleByScheme.TryGetValue(ThemeColorScheme, out var style)
                ? style
                : FieldStyleByScheme[ThemeColorScheme.Primary];

    /// <summary>
    ///     The label the field shows: <see cref="MaviInputBase{TValue}.Label" /> when set, otherwise the one
    ///     inferred from the model property. The field never writes <see cref="MaviInputBase{TValue}.Label" />.
    /// </summary>
    internal string EffectiveLabel => string.IsNullOrEmpty(Label) ? _inferredLabel : Label;

    /// <summary>
    ///     Whether the field is required: <see cref="MaviInputBase{TValue}.Required" />, or a
    ///     <see cref="RequiredAttribute" /> on the model property. The field never writes
    ///     <see cref="MaviInputBase{TValue}.Required" />.
    /// </summary>
    internal bool EffectiveRequired => Required || _inferredRequired;

    /// <summary>
    ///     The accessible name of the end icon button: <see cref="ButtonLabel" /> when set, otherwise the
    ///     field's default. The field never writes <see cref="ButtonLabel" />.
    /// </summary>
    internal virtual string EffectiveButtonLabel => string.IsNullOrEmpty(ButtonLabel) ? DEFAULT_BUTTON_LABEL : ButtonLabel;

    /// <summary>
    ///     The helper text the field would show without an error. Inputs that supply a default override this.
    /// </summary>
    internal virtual string? EffectiveHelperText => HelperText;

    /// <summary>
    ///     The end icon currently shown: <see cref="EndIconAlternative" /> once a click swapped them,
    ///     otherwise <see cref="EndIcon" />. The swap is the field's own state, never written to the parameters.
    /// </summary>
    internal string? EffectiveEndIcon =>
        _showAlternativeEndIcon && !string.IsNullOrWhiteSpace(EndIconAlternative) ? EndIconAlternative : EndIcon;

    /// <summary>
    ///     The click handler of the end icon button, bound to this field so the field renders again afterwards.
    /// </summary>
    internal EventCallback<MouseEventArgs> EndIconClickCallback =>
        _endIconClickCallback ??= EventCallback.Factory.Create<MouseEventArgs>(this, HandleEndIconClick);

    /// <summary>
    ///     Whether the error text shows: the field has validation messages and <see cref="ShowErrorText" /> is on.
    /// </summary>
    internal bool ShowsErrorText => ShowErrorText && HasError;

    /// <summary>
    ///     The messages the error text shows, empty when it doesn't show.
    /// </summary>
    internal IReadOnlyList<string> ShownErrorMessages =>
        ShowsErrorText ? EditContext.GetValidationMessages(FieldIdentifier).ToList() : [];

    /// <summary>
    ///     The helper text that shows: none while the error text replaces it, or when it is turned off or empty.
    /// </summary>
    internal string? ShownHelperText =>
        !ShowsErrorText && DisplayHelperText && !string.IsNullOrEmpty(EffectiveHelperText) ? EffectiveHelperText : null;

    internal string ErrorTextId => $"{Id}-error";

    internal string HelperTextId => $"{Id}-helper";

    internal string LabelId => $"{Id}-label";

    /// <summary>
    ///     Whether the control is an element a <c>label</c>'s <c>for</c> can point at, such as an input. A field
    ///     whose control is a div names it through <c>aria-labelledby</c> instead, and its label has no <c>for</c>.
    /// </summary>
    internal virtual bool ControlIsLabelable => true;

    /// <summary>
    ///     The control's <c>aria-describedby</c>: the id of the error text or helper text the shell renders,
    ///     or null, which leaves the attribute out, when it renders neither.
    /// </summary>
    protected string? FieldDescribedBy =>
        ShowsErrorText ? ErrorTextId : ShownHelperText is not null ? HelperTextId : null;

    #endregion

    #region Accessibility Helpers

    private const string DEFAULT_BUTTON_LABEL = "Action";

    protected virtual string? GetTitle() => !string.IsNullOrEmpty(Title) ? Title : HelperText;

    #endregion

    #region Theming

    private const string ERROR_FIELD_STYLE =
        "--mavi-field-border:var(--theme-alert-text);--mavi-field-border-hover:var(--theme-alert-text);" +
        "--mavi-field-border-focus:var(--theme-alert-text);--mavi-field-text:var(--theme-default-nine);" +
        "--mavi-field-text-focus:var(--theme-alert-text);";

    // One style per scheme, built once: neutral at rest and on hover, the role's text color on focus.
    private static readonly Dictionary<ThemeColorScheme, string> FieldStyleByScheme =
        Enum.GetValues<ThemeColorScheme>().ToDictionary(scheme => scheme, scheme => BuildFieldStyle(ThemeRoleClasses.For(scheme).RoleName));

    private static string BuildFieldStyle(string role) =>
        "--mavi-field-border:var(--theme-default-eight);--mavi-field-border-hover:var(--theme-default-ten);" +
        $"--mavi-field-border-focus:var(--theme-{role}-text);--mavi-field-text:var(--theme-default-nine);" +
        $"--mavi-field-text-focus:var(--theme-{role}-text);";

    /// <summary>
    ///     Sets the role colors of the option lists. The field itself takes its colors from <see cref="FieldThemeStyle" />.
    /// </summary>
    protected virtual void SetThemeColors()
    {
        var colorName = ThemeColorScheme switch
        {
            ThemeColorScheme.Default => "default",
            ThemeColorScheme.Primary => "primary",
            ThemeColorScheme.Secondary => "secondary",
            ThemeColorScheme.Success => "success",
            ThemeColorScheme.Alert => "alert",
            ThemeColorScheme.Warning => "warning",
            ThemeColorScheme.Info => "info",
            ThemeColorScheme.Dark => "dark",
            ThemeColorScheme.Light => "light",
            _ => "primary"
        };

        ThemeTextLightColor = $"text-(--theme-{colorName}-eight)";
        ThemeTextDarkColor = $"text-(--theme-{colorName}-nine)";
        ThemeBorderLightColor = $"border-(--theme-{colorName}-eight)";
        ThemeBorderDarkColor = $"border-(--theme-{colorName}-nine)";
        ThemeBorderHoverColor = $"hover:border-(--theme-{colorName}-nine)";

        // Light scheme: the shared eight/nine formula makes the border read as a solid
        // mid-gray, too close to the Dark variant. Shift only the border ramp lighter
        // (resting < hover < focus), leaving label/icon text on the eight/nine text
        // shades above so it stays legible.
        if (ThemeColorScheme == ThemeColorScheme.Light)
        {
            ThemeBorderLightColor = Tailwind.Theme.Colors.Border.THEME_LIGHT_THREE_BORDER;
            ThemeBorderDarkColor = Tailwind.Theme.Colors.Border.THEME_LIGHT_SEVEN_BORDER;
            ThemeBorderHoverColor = Tailwind.Theme.Colors.Border.Hover.THEME_LIGHT_FIVE_BORDER_HOVER;
        }
    }

    #endregion

    #region Private Helpers

    protected virtual void DetachValidationStateChangedListener()
    {
        if (PreviousEditContext != null)
        {
            PreviousEditContext.OnValidationStateChanged -= OnValidationStateChanged;
            PreviousEditContext.OnFieldChanged -= OnFieldChangedClearManualError;
        }
    }

    #endregion

    #region Protected Fields

    protected bool IsFocused;
    protected bool AttributesInferred;
    protected bool IsEndIconLoading;
    private bool _hasManualError;
    private bool _showAlternativeEndIcon;
    private EventCallback<MouseEventArgs>? _endIconClickCallback;

    // Inferred once from the model property's attributes.
    private string _inferredLabel = string.Empty;
    private bool _inferredRequired;

    protected readonly string BorderAlertColor = Tailwind.Theme.Colors.Border.THEME_ALERT_EIGHT_BORDER;

    protected string ThemeTextLightColor = Tailwind.Theme.Colors.Text.THEME_PRIMARY_EIGHT_TEXT;
    protected string ThemeTextDarkColor = Tailwind.Theme.Colors.Text.THEME_PRIMARY_NINE_TEXT;
    protected string ThemeBorderLightColor = Tailwind.Theme.Colors.Border.THEME_PRIMARY_EIGHT_BORDER;
    protected string ThemeBorderDarkColor = Tailwind.Theme.Colors.Border.THEME_PRIMARY_NINE_BORDER;
    protected string ThemeBorderHoverColor = Tailwind.Theme.Colors.Border.Hover.THEME_PRIMARY_NINE_BORDER_HOVER;

    #endregion

    #region Common Parameters

    [Parameter]
    public string? StartIcon { get; set; }

    /// <summary>
    ///     Icon displayed at the end (right side) of the input field. This icon is clickable.
    /// </summary>
    [Parameter]
    public string? EndIcon { get; set; }

    /// <summary>
    ///     Icon displayed at the end (right side) of the input field. This icon is toggled on-click.
    /// </summary>
    [Parameter]
    public string? EndIconAlternative { get; set; }

    /// <summary>
    ///     Callback invoked when the end icon is clicked.
    /// </summary>
    [Parameter]
    public EventCallback<MouseClickEventArgs> OnEndIconClick { get; set; }

    /// <summary>
    ///     Disables the end icon button independently of the input field.
    /// </summary>
    [Parameter]
    public bool EndIconDisabled { get; set; }

    /// <summary>
    ///     Aria label for the end icon button for accessibility. When unset the button is labelled
    ///     "Action", or "Search" in <c>MaviAutoComplete</c>.
    /// </summary>
    [Parameter]
    public string? ButtonLabel { get; set; }

    /// <summary>
    ///     When true, automatically infers Label, Required, and HelperText from model property attributes.
    ///     Default is true. Set to false in order to disable automatic inference.
    /// </summary>
    [Parameter]
    public bool InferFromModelAttributes { get; set; } = true;

    /// <summary>
    ///     For text, number, date and textarea inputs: when true, the bound value updates on every keystroke
    ///     instead of when the user commits it (leaves the field, or presses Enter in a single-line input).
    ///     Each keystroke is then a server call in Blazor Server. Validation still waits for the commit.
    ///     Default is false. Selection-driven inputs (dropdowns, multi-selects) ignore it.
    /// </summary>
    [Parameter]
    public bool Immediate { get; set; }

    /// <summary>
    ///     When true, the field shows its validation messages below itself, in place of its helper text, and links
    ///     them with <c>aria-describedby</c>. Set to false when the app renders the messages itself; the field
    ///     still shows its error colors and sets <c>aria-invalid</c>. Default is true.
    /// </summary>
    [Parameter]
    public bool ShowErrorText { get; set; } = true;

    #endregion

    #region Lifecycle Methods

    protected override void OnParametersSet()
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        base.OnParametersSet();

        SetThemeColors();

        // Only infer once and only if enabled
        if (InferFromModelAttributes && !AttributesInferred)
        {
            InferValuesFromAttributes();
            AttributesInferred = true;
        }

        // Subscribe to EditContext validation state changes
        if (EditContext != PreviousEditContext)
        {
            DetachValidationStateChangedListener();

            // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
            if (EditContext != null)
            {
                EditContext.OnValidationStateChanged += OnValidationStateChanged;
                EditContext.OnFieldChanged += OnFieldChangedClearManualError;
                ValidationMessageStore = new(EditContext);
            }

            PreviousEditContext = EditContext;
        }

        // Clear validation messages for disabled/readonly fields
        if ((Disabled || Readonly) && EditContext != null && ValidationMessageStore != null)
        {
            ValidationMessageStore.Clear(FieldIdentifier);
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        base.OnAfterRender(firstRender);

        if (firstRender)
        {
            HasRendered = true;
        }
    }

    /// <summary>
    ///     The single disposal entry point. Blazor calls only <see cref="DisposeAsync" /> when a component
    ///     implements both disposal interfaces, so this also runs <see cref="InputBase{TValue}" />'s own
    ///     <see cref="IDisposable.Dispose" />, which detaches its EditContext handler and then calls
    ///     <see cref="Dispose(bool)" />.
    ///     Override <see cref="DisposeAsyncCore" /> for JS cleanup and <see cref="Dispose(bool)" /> for the rest.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore();

        ((IDisposable)this).Dispose();
        GC.SuppressFinalize(this);
    }

    protected virtual ValueTask DisposeAsyncCore() => ValueTask.CompletedTask;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (EnableLifeCycleLogging)
            {
                Logger?.LogDebugLifeCycle(Id, GetType());
            }

            DetachValidationStateChangedListener();

            // A removed field must not leave its message blocking the form, as InputBase does for its own.
            _rejectionMessages?.Clear();
        }

        base.Dispose(disposing);
    }

    #endregion

    #region Event Handlers

    /// <summary>
    ///     Called when the EditContext's validation state changes (e.g., on form submit)
    /// </summary>
    protected void OnValidationStateChanged(object? sender, ValidationStateChangedEventArgs e)
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        // Clear validation for disabled/readonly fields
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        if ((Disabled || Readonly) && EditContext != null && ValidationMessageStore != null)
        {
            ValidationMessageStore.Clear(FieldIdentifier);
        }

        // Re-render the component to reflect the new validation state
        InvokeAsync(StateHasChanged);
    }

    /// <summary>
    ///     Handles input event - updates value for UI purposes (label float) without triggering validation
    /// </summary>
    protected abstract Task HandleInput(ChangeEventArgs e);

    /// <summary>
    ///     Whether keystrokes reach the component (and the bound value) before the value is committed.
    /// </summary>
    protected virtual bool BindOnInput => Immediate;

    /// <summary>
    ///     The attributes splatted onto the input element: <see cref="InputBase{TValue}.AdditionalAttributes" />,
    ///     plus the <c>oninput</c> handler when <see cref="BindOnInput" />. Leaving the handler out entirely is what
    ///     stops the browser sending keystrokes; a null delegate would still be wired up.
    /// </summary>
    protected IReadOnlyDictionary<string, object>? InputAttributes
    {
        get
        {
            if (!BindOnInput)
            {
                return AdditionalAttributes;
            }

            var attributes = AdditionalAttributes is null
                ? new Dictionary<string, object>()
                : new Dictionary<string, object>(AdditionalAttributes);

            // An app-supplied oninput wins, as it did when the handler was declared before the splat.
            attributes.TryAdd("oninput", EventCallback.Factory.Create<ChangeEventArgs>(this, HandleInput));

            return attributes;
        }
    }

    /// <summary>
    ///     Commits a value from the change event and validates the field exactly once. Setting
    ///     <c>CurrentValue</c> notifies the EditContext only when the value changes, so this notifies
    ///     itself when typing (<see cref="Immediate" />) already applied the value.
    /// </summary>
    protected void CommitValue(TValue? value)
    {
        if (EqualityComparer<TValue>.Default.Equals(value, Value))
        {
            EditContext?.NotifyFieldChanged(FieldIdentifier);
            return;
        }

        CurrentValue = value;
    }

    /// <summary>
    ///     <see cref="CommitValue" /> for text that still needs parsing, so InputBase records parse errors.
    /// </summary>
    protected void CommitValueAsString(string? text)
    {
        var before = Value;
        CurrentValueAsString = text;

        // InputBase already notified, unless the text parsed to the value that was bound before.
        if (EqualityComparer<TValue>.Default.Equals(before, Value) && TryParseValueFromString(text, out _, out _))
        {
            EditContext?.NotifyFieldChanged(FieldIdentifier);
        }
    }

    /// <summary>
    ///     Updates the bound value while the user is typing. Setting <c>CurrentValue</c> would also
    ///     notify the EditContext and validate on every keystroke; validation instead waits for
    ///     <see cref="HandleChange" />.
    /// </summary>
    protected void SetValueWhileTyping(TValue? value)
    {
        if (EqualityComparer<TValue>.Default.Equals(value, Value))
        {
            return;
        }

        Value = value;
        _ = ValueChanged.InvokeAsync(value);
    }

    /// <summary>
    ///     Handles change event - triggers validation when user is done editing
    /// </summary>
    protected abstract Task HandleChange(ChangeEventArgs e);

    /// <summary>
    ///     Handles the end icon click event
    /// </summary>
    protected virtual async Task HandleEndIconClick(MouseEventArgs args)
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        if (Disabled || EndIconDisabled || IsEndIconLoading)
        {
            return;
        }

        try
        {
            // Show loading state
            IsEndIconLoading = true;
            StateHasChanged();

            ToggleEndIcon();

            // Invoke custom callback
            if (OnEndIconClick.HasDelegate)
            {
                var customArgs = new MouseClickEventArgs(Id, args);

                await OnEndIconClick.InvokeAsync(customArgs);
            }
        }
        finally
        {
            // Hide loading state
            IsEndIconLoading = false;
            StateHasChanged();
        }
    }

    /// <summary>
    ///     The field's own response to an end icon click, before <see cref="OnEndIconClick" /> runs: the
    ///     alternative icon takes the end icon's place, and back on the next click. The swap is private state,
    ///     so a parent that renders again with the same parameters keeps it.
    /// </summary>
    private protected virtual void ToggleEndIcon()
    {
        if (!string.IsNullOrEmpty(EndIcon) && !string.IsNullOrWhiteSpace(EndIconAlternative))
        {
            _showAlternativeEndIcon = !_showAlternativeEndIcon;
        }
    }

    protected void OnFocus()
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        IsFocused = true;
        StateHasChanged();
    }

    protected virtual void OnBlur()
    {
        if (EnableLifeCycleLogging)
        {
            Logger?.LogDebugLifeCycle(Id, GetType());
        }

        IsFocused = false;
        StateHasChanged();
    }

    #endregion

    #region Programmatic Validation

    /// <summary>
    ///     Programmatically marks this field as invalid, applying the same red/alert visual
    ///     state used by built-in validation. Intended for validation performed manually
    ///     (e.g. inside an <c>OnValidSubmit</c> handler) rather than via the EditContext.
    ///     Hold an <c>@ref</c> to the component and call this once the check fails.
    ///     The error is automatically cleared the next time the field value changes
    ///     (see <see cref="ClearError" /> to clear it explicitly).
    /// </summary>
    /// <param name="message">
    ///     The validation message stored against this field. It drives the invalid visual
    ///     state and is surfaced through the EditContext (e.g. to a ValidationSummary).
    /// </param>
    public void SetError(string message)
    {
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        if (EditContext == null || ValidationMessageStore == null)
        {
            return;
        }

        ValidationMessageStore.Clear(FieldIdentifier);
        ValidationMessageStore.Add(FieldIdentifier, message);
        _hasManualError = true;

        EditContext.NotifyValidationStateChanged();
    }

    /// <summary>
    ///     Clears a programmatically-set error for this field (see <see cref="SetError" />)
    ///     and removes the invalid visual state.
    /// </summary>
    public void ClearError()
    {
        DiscardRejectedInput();

        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        if (EditContext == null || ValidationMessageStore == null || !_hasManualError)
        {
            return;
        }

        _hasManualError = false;
        ValidationMessageStore.Clear(FieldIdentifier);

        EditContext.NotifyValidationStateChanged();
    }

    /// <summary>
    ///     Drops the error an input keeps for text it could not accept, so the field shows its bound value
    ///     again. <see cref="ClearError" /> calls it, which lets an app reset a field even when it sets the
    ///     value the field already had. Does nothing by default.
    /// </summary>
    protected virtual void DiscardRejectedInput()
    {
        if (!InputRejected)
        {
            return;
        }

        ClearRejection();

        if (EditContext is not null)
        {
            // Re-renders this field (see OnValidationStateChanged) and any validation message.
            EditContext.NotifyValidationStateChanged();
        }
        else
        {
            _ = InvokeAsync(StateHasChanged);
        }
    }

    // Text the field rejected on commit stays on screen with its message until the next commit, an outside
    // value change or ClearError. The message lives in this component's own store, so the component can
    // always take it back (InputBase never clears its parsing messages on those events).
    private ValidationMessageStore? _rejectionMessages;

    // The last value the component bound or was given; a different incoming Value was set from outside.
    private TValue? _knownValue;

    /// <summary>
    ///     True while the field keeps text it rejected. Only this assembly's inputs that keep the user's text
    ///     use it, hence private protected: the public base surface does not grow.
    /// </summary>
    private protected bool InputRejected { get; private set; }

    /// <summary>
    ///     Records the message once, the way InputBase records a parse failure, and marks the field rejected.
    /// </summary>
    private protected void RejectInput(string message)
    {
        InputRejected = true;

        if (EditContext is null)
        {
            return;
        }

        _rejectionMessages ??= new ValidationMessageStore(EditContext);
        _rejectionMessages.Clear(FieldIdentifier);
        _rejectionMessages.Add(FieldIdentifier, message);

        EditContext.NotifyFieldChanged(FieldIdentifier);
        EditContext.NotifyValidationStateChanged();
    }

    /// <summary>
    ///     Takes back the rejection and its message. Returns whether there was one.
    /// </summary>
    private protected bool ClearRejection()
    {
        if (!InputRejected)
        {
            return false;
        }

        InputRejected = false;
        _rejectionMessages?.Clear(FieldIdentifier);

        return true;
    }

    /// <summary>
    ///     Remembers the current <see cref="InputBase{TValue}.Value" /> as the one the component itself bound.
    /// </summary>
    private protected void RememberValue() => _knownValue = Value;

    /// <summary>
    ///     True, once, when <see cref="InputBase{TValue}.Value" /> differs from the remembered one: it was set from
    ///     outside, so the input shows it and drops what the user had typed.
    /// </summary>
    private protected bool ValueChangedFromOutside()
    {
        if (EqualityComparer<TValue>.Default.Equals(Value, _knownValue))
        {
            return false;
        }

        _knownValue = Value;

        return true;
    }

    /// <summary>
    ///     Clears a manually-set error as soon as the user edits the field, so the
    ///     programmatic error behaves like built-in validation (which re-validates on change).
    /// </summary>
    private void OnFieldChangedClearManualError(object? sender, FieldChangedEventArgs e)
    {
        if (!_hasManualError || ValidationMessageStore == null)
        {
            return;
        }

        if (!e.FieldIdentifier.Equals(FieldIdentifier))
        {
            return;
        }

        _hasManualError = false;
        ValidationMessageStore.Clear(FieldIdentifier);

        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        EditContext?.NotifyValidationStateChanged();
    }

    #endregion

    #region Attribute Inference

    protected virtual void InferValuesFromAttributes()
    {
        try
        {
            if (ValueExpression == null)
            {
                return;
            }

            var propertyInfo = GetPropertyInfo();

            if (propertyInfo == null)
            {
                return;
            }

            // Kept apart from Label and Required: the parameters always win, and the field never writes them.
            _inferredLabel = InferLabel(propertyInfo);
            _inferredRequired = propertyInfo.GetCustomAttribute<RequiredAttribute>() != null;

            // Allow derived classes to infer type-specific attributes
            InferTypeSpecificAttributes(propertyInfo);
        }
        catch (Exception ex)
        {
            Logger?.LogWarning(ex, "Failed to infer values from model attributes for property '{PropertyName}'",
                GetPropertyInfo()?.Name ?? "Unknown");
        }
    }

    /// <summary>
    ///     The label a model property asks for: its <see cref="DisplayAttribute" /> name, else its
    ///     <see cref="DisplayNameAttribute" />, else the property name split into words.
    /// </summary>
    protected static string InferLabel(PropertyInfo propertyInfo)
    {
        var displayAttr = propertyInfo.GetCustomAttribute<DisplayAttribute>();
        var displayNameAttr = propertyInfo.GetCustomAttribute<DisplayNameAttribute>();

        return displayAttr?.Name
               ?? displayAttr?.GetName()
               ?? displayNameAttr?.DisplayName
               ?? SplitCamelCase(propertyInfo.Name);
    }

    /// <summary>
    ///     The length limit a model property asks for: its <see cref="MaxLengthAttribute" />, else its
    ///     <see cref="StringLengthAttribute" /> maximum, else none.
    /// </summary>
    protected static int? InferMaxLength(PropertyInfo propertyInfo) =>
        propertyInfo.GetCustomAttribute<MaxLengthAttribute>()?.Length
        ?? propertyInfo.GetCustomAttribute<StringLengthAttribute>()?.MaximumLength;

    /// <summary>
    ///     Override in derived classes to infer type-specific attributes (e.g., Range, MaxLength, etc.)
    ///     into the component's own fields; never write a parameter.
    /// </summary>
    protected virtual void InferTypeSpecificAttributes(PropertyInfo propertyInfo)
    {
        // Default: no type-specific inference
    }

    protected PropertyInfo? GetPropertyInfo()
    {
        if (ValueExpression == null)
        {
            return null;
        }

        var expression = ValueExpression.Body;

        return expression switch
        {
            // Handle member access (e.g., () => model.Property)
            MemberExpression memberExpression => memberExpression.Member as PropertyInfo,
            // Handle converted expressions (e.g., () => (object)model.Property)
            UnaryExpression { Operand: MemberExpression operandMember } => operandMember.Member as PropertyInfo,
            _ => null
        };
    }

    protected static string SplitCamelCase(string input) => string.IsNullOrEmpty(input) ? input : Regex.Replace(input, "([a-z])([A-Z])", "$1 $2");

    #endregion

    #region CSS Class Builders (Shared Across All Components)

    // Tailwind only generates classes it finds written out in full, so the CSS-driven states below are
    // literal strings. "peer" is the control; the label, icons and outline that follow it read its state.
    // Colors come from the --mavi-field-* variables of FieldThemeStyle and from the default ramp.

    private const string LABEL_FLOATED = "top-[4px] left-[11px] px-1 text-xs";
    private const string LABEL_FLOAT_ON_FOCUS = "peer-focus:top-[4px] peer-focus:left-[11px] peer-focus:px-1 peer-focus:text-xs";

    private const string LABEL_FLOAT_ON_VALUE =
        "peer-not-placeholder-shown:top-[4px] peer-not-placeholder-shown:left-[11px] peer-not-placeholder-shown:px-1 peer-not-placeholder-shown:text-xs";

    private const string LEGEND_OPEN_ON_FOCUS = "[.peer:focus~fieldset_&]:max-w-full";
    private const string LEGEND_OPEN_ON_VALUE = "[.peer:not(:placeholder-shown)~fieldset_&]:max-w-full";

    private const string FIELD_TEXT = "text-(--mavi-field-text) peer-focus:text-(--mavi-field-text-focus)";
    private const string FIELD_TEXT_ACTIVE = "text-(--mavi-field-text-focus)";
    private const string ERROR_TEXT = "text-(--theme-alert-text)";

    // Disabled controls are exempt from the contrast minimum, so their text is lighter than the 4.5:1 of the rest.
    private const string DISABLED_TEXT = "text-(--theme-default-six)";

    // The outline lets the pointer through, so its hover color follows the control's hover (peer-hover).
    // An errored field uses the same classes: FieldThemeStyle turns the variables to the error color.
    private const string FIELD_BORDER =
        "border-(--mavi-field-border) peer-hover:border-(--mavi-field-border-hover) peer-focus:border-2 peer-focus:border-(--mavi-field-border-focus)";

    private const string FIELD_BORDER_ACTIVE = "!border-2 border-(--mavi-field-border-focus)";

    // Read-only fields can take keyboard focus, so they keep showing it: the role's color and a 2px outline.
    private const string READONLY_TEXT = "text-(--theme-default-eight) peer-focus:text-(--mavi-field-text-focus)";

    private const string READONLY_BORDER =
        "border-(--mavi-field-border) peer-focus:border-2 peer-focus:border-(--mavi-field-border-focus)";

    private const string DISABLED_BORDER = "border-(--theme-default-three)";

    protected internal virtual string GetContainerClass()
    {
        var heightClass = ElementSize switch
        {
            ElementSize.Small => "h-10", // 40px
            ElementSize.Large => "h-14", // 56px
            _ => "h-12" // 48px (Regular)
        };

        return $"relative mt-[2px] {heightClass}";
    }

    /// <summary>
    ///     Text classes for a control: the field's neutral text color, lighter and with the not-allowed cursor
    ///     while disabled.
    /// </summary>
    protected string GetControlTextClass() =>
        Disabled
            ? "cursor-not-allowed text-(--theme-default-six)"
            : Readonly
                ? "cursor-default text-(--mavi-field-text)"
                : "text-(--mavi-field-text)";

    protected virtual string BuildInputClass()
    {
        // "peer" lets the label, icons and outline that follow react to this element's focus and content.
        const string baseClass = "peer block w-full h-full bg-transparent border-0 outline-none rounded transition-all duration-200";

        var (padding, fontSize, lineHeight) = ElementSize switch
        {
            ElementSize.Small => GetSizePadding("px-3 pt-4 pb-2", "pl-[36px] pr-3 pt-[12px] pb-2", "pr-[36px]", "pl-[36px] pr-[36px] pt-4 pb-2", "text-sm", "leading-normal"),
            ElementSize.Large => GetSizePadding("px-4 pt-5 pb-3", "pl-[38px] pr-4 pt-[14px] pb-3", "pr-[44px]", "pl-[38px] pr-[44px] pt-5 pb-3", "text-lg", "leading-normal"),
            _ => GetSizePadding("px-3.5 pt-4.5 pb-2.5", "pl-[36px] pr-3.5 pt-[12px] pb-2.5", "pr-[40px]", "pl-[36px] pr-[40px] pt-4.5 pb-2.5", "text-base", "leading-normal")
        };

        // The placeholder stays transparent: the floating label takes its place.
        return $"{baseClass} {GetControlTextClass()} placeholder:text-transparent focus:outline-none focus:ring-0 {padding} {fontSize} {lineHeight}";
    }

    protected (string padding, string fontSize, string lineHeight) GetSizePadding(
        string defaultPadding,
        string iconPadding,
        string endIconPadding,
        string bothIconsPadding,
        string fontSize,
        string lineHeight)
    {
        var padding = (HasStartIcon, HasEndIcon) switch
        {
            (true, true) => bothIconsPadding,
            (true, false) => iconPadding,
            (false, true) => $"px-3.5 pt-4.5 pb-2.5 {endIconPadding}",
            _ => defaultPadding
        };

        return (padding, fontSize, lineHeight);
    }

    /// <summary>
    ///     Whether the field reserves room for, and draws, a button at its end.
    /// </summary>
    protected internal virtual bool HasEndIcon => !string.IsNullOrEmpty(EndIcon);

    /// <summary>
    ///     Whether the field reserves room for, and draws, <see cref="StartIcon" />.
    /// </summary>
    internal virtual bool HasStartIcon => !string.IsNullOrEmpty(StartIcon);

    /// <summary>
    ///     Whether the end icon shows a spinner instead of its button.
    /// </summary>
    internal virtual bool IsEndIconBusy => IsEndIconLoading;

    protected internal virtual string BuildLabelClass()
    {
        const string baseClass = "absolute transition-all duration-200 pointer-events-none leading-none -translate-y-1/2";

        string position;

        if (ForceLabelFloating)
        {
            position = LABEL_FLOATED;
        }
        else
        {
            // At rest the label sits inside the field like a placeholder; CSS floats it on focus or content.
            var (left, fontSize) = ElementSize switch
            {
                ElementSize.Small => (HasStartIcon ? "left-[37px]" : "left-3", "text-sm"),
                ElementSize.Large => (HasStartIcon ? "left-[38px]" : "left-4", "text-base"),
                _ => (HasStartIcon ? "left-[37px]" : "left-3.5", "text-base")
            };

            position = FloatsLabelOnValue
                ? $"{GetLabelAsPlaceholderTopOffset()} {left} {fontSize} {LABEL_FLOAT_ON_FOCUS} {LABEL_FLOAT_ON_VALUE}"
                : $"{GetLabelAsPlaceholderTopOffset()} {left} {fontSize} {LABEL_FLOAT_ON_FOCUS}";
        }

        var color = HasError
            ? ERROR_TEXT
            : IsActive
                ? FIELD_TEXT_ACTIVE
                : Disabled
                    ? DISABLED_TEXT
                    : Readonly
                        ? READONLY_TEXT
                        : FIELD_TEXT;

        return $"{baseClass} {position} {color}";
    }

    protected virtual string GetLabelAsPlaceholderTopOffset()
    {
        var topOffset = ElementSize switch
        {
            ElementSize.Small => "top-[22px]",
            ElementSize.Large => "top-[30px]",
            _ => "top-[25px]"
        };

        return topOffset;
    }

    protected internal virtual string BuildFieldsetClass()
    {
        const string baseClass = "absolute inset-0 pointer-events-none rounded border border-solid m-0 p-0 transition-all duration-200";

        // HasError is never set for disabled or readonly fields; an errored field draws FIELD_BORDER in the error color.
        var state = IsActive
            ? FIELD_BORDER_ACTIVE
            : Disabled
                ? DISABLED_BORDER
                : Readonly
                    ? READONLY_BORDER
                    : FIELD_BORDER;

        return $"{baseClass} {state}";
    }

    protected internal virtual string BuildLegendClass()
    {
        // The invisible legend widens to cut the outline where the floating label sits.
        const string baseClass = "ml-1.5 px-0 text-xs transition-all duration-200 invisible whitespace-nowrap leading-none";

        var width = ForceLabelFloating
            ? "max-w-full"
            : FloatsLabelOnValue
                ? $"max-w-0 {LEGEND_OPEN_ON_FOCUS} {LEGEND_OPEN_ON_VALUE}"
                : $"max-w-0 {LEGEND_OPEN_ON_FOCUS}";

        return $"{baseClass} {width}";
    }

    protected internal virtual string BuildRequiredAsteriskClass() => $"ml-0.5 {ERROR_TEXT}";

    protected internal virtual string GetStartIconClass() =>
        $"absolute flex {GetIconTopOffset()} -translate-y-1/2 left-3 pointer-events-none transition-colors duration-200 z-10 {GetAdornmentTextColor()}";

    /// <summary>
    ///     Classes for an icon at the field's end that is not a button, such as a dropdown's arrow. It lets the
    ///     pointer through to the control beneath it.
    /// </summary>
    protected string GetEndAdornmentClass() =>
        $"absolute flex {GetIconTopOffset()} -translate-y-1/2 right-2 pointer-events-none transition-colors duration-200 z-10 {GetAdornmentTextColor()}";

    protected internal virtual string GetEndIconClass() => BuildEndIconClass(Disabled || EndIconDisabled);

    /// <summary>
    ///     Classes for a button at the end of the field. A disabled button is gray and shows the not-allowed cursor.
    /// </summary>
    protected string BuildEndIconClass(bool isDisabled)
    {
        var state = isDisabled
            ? $"cursor-not-allowed {DISABLED_TEXT}"
            : $"cursor-pointer hover:bg-(--theme-default-two) active:bg-(--theme-default-three) {GetAccentTextColor()}";

        var buttonSize = ElementSize switch
        {
            ElementSize.Small => "w-6 h-6",
            ElementSize.Large => "w-8 h-8",
            _ => "w-7 h-7"
        };

        return $"absolute {GetIconTopOffset()} -translate-y-1/2 right-[8px] transition-colors duration-200 z-10 flex items-center justify-center rounded-full {state} {buttonSize}";
    }

    protected internal virtual string GetEndIconLoadingClass() =>
        $"absolute {GetIconTopOffset()} -translate-y-1/2 right-[8px] z-10 flex items-center justify-center pointer-events-none {GetAccentTextColor()}";

    /// <summary>
    ///     Text color for the field's label-colored parts: the error color with an error, the role's color
    ///     while active (from CSS focus, or from the server for open lists), otherwise the neutral field color.
    /// </summary>
    protected string GetAccentTextColor() =>
        HasError
            ? ERROR_TEXT
            : IsActive
                ? FIELD_TEXT_ACTIVE
                : FIELD_TEXT;

    // Icons that are not buttons: lighter while disabled, the read-only color while read-only.
    private string GetAdornmentTextColor() =>
        Disabled
            ? DISABLED_TEXT
            : Readonly
                ? READONLY_TEXT
                : GetAccentTextColor();

    protected internal virtual string GetLoadingSpinnerSize()
    {
        var size = ElementSize switch
        {
            ElementSize.Small => "width: 16px; height: 16px;",
            ElementSize.Large => "width: 20px; height: 20px;",
            _ => "width: 18px; height: 18px;"
        };

        return size;
    }

    protected virtual string GetIconTopOffset()
    {
        var topOffset = ElementSize switch
        {
            ElementSize.Small => "top-[23px]",
            ElementSize.Large => "top-[31px]",
            _ => "top-[27px]"
        };

        return topOffset;
    }

    #endregion
}
