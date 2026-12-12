using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The seven text-style fields draw their label, outline, icons, helper text and error text through
///     one shell. A field shows its own validation messages in place of its helper text, links what it
///     renders through <c>aria-describedby</c>, rests on a neutral outline and widens it to 2px on focus,
///     errored or not. Its overlays let the pointer through, so hovering anywhere on the field reaches it.
/// </summary>
public class FieldShellTests : ComponentTestBase
{
    private const string FIELD_ID = "field";
    private const string REQUIRED = "Fill this in";

    private readonly FormModel _model = new();
    private readonly EditContext _editContext;

    public FieldShellTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _editContext = new(_model);
    }

    public static TheoryData<string> FieldKinds => ["string", "textarea", "number", "date", "dropdown", "multiselect", "autocomplete"];

    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    // Every field but the textarea has a fixed-height box, with icons and a label over its control.
    public static TheoryData<string> FixedHeightKinds => ["string", "number", "date", "dropdown", "multiselect", "autocomplete"];

    public static TheoryData<ElementSize, int> MultiSelectSizesAndChips => new()
    {
        { ElementSize.Small, 0 }, { ElementSize.Small, 1 }, { ElementSize.Small, 3 },
        { ElementSize.Regular, 0 }, { ElementSize.Regular, 1 }, { ElementSize.Regular, 3 },
        { ElementSize.Large, 0 }, { ElementSize.Large, 1 }, { ElementSize.Large, 3 }
    };

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public async Task ErrorText_IsRenderedAndLinked(string kind)
    {
        var field = RenderField(kind);

        await ValidateAsync(field);

        field.Cut.Find($"#{FIELD_ID}-error").TextContent.Should().Contain(REQUIRED);
        Control(field).GetAttribute("aria-describedby").Should().Be($"{FIELD_ID}-error");
        Control(field).GetAttribute("aria-invalid").Should().Be("true");
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public async Task HelperText_IsReplacedByError(string kind)
    {
        var field = RenderField(kind, new FieldOptions { HelperText = "Use your work details" });

        field.Cut.Find($"#{FIELD_ID}-helper").TextContent.Trim().Should().Be("Use your work details");
        Control(field).GetAttribute("aria-describedby").Should().Be($"{FIELD_ID}-helper");

        await ValidateAsync(field);

        field.Cut.FindAll($"#{FIELD_ID}-helper").Should().BeEmpty();
        field.Cut.Find($"#{FIELD_ID}-error").TextContent.Should().Contain(REQUIRED);
        Control(field).GetAttribute("aria-describedby").Should().Be($"{FIELD_ID}-error");
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public void DescribedBy_IsAbsentWhenNothingIsRendered(string kind)
    {
        // Hidden helper text is not rendered, so nothing may point at it.
        var field = RenderField(kind, new FieldOptions { HelperText = "Hidden", DisplayHelperText = false });

        field.Cut.FindAll($"#{FIELD_ID}-helper, #{FIELD_ID}-error").Should().BeEmpty();
        Control(field).HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public async Task ManualError_IsRendered(string kind)
    {
        var field = RenderField(kind);

        await field.Cut.InvokeAsync(() => field.SetError("Taken"));

        field.Cut.Find($"#{FIELD_ID}-error").TextContent.Should().Contain("Taken");
        Control(field).GetAttribute("aria-describedby").Should().Be($"{FIELD_ID}-error");
        Control(field).GetAttribute("aria-invalid").Should().Be("true");
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public async Task ShowErrorTextFalse_RendersNoErrorText(string kind)
    {
        var field = RenderField(kind, new FieldOptions { ShowErrorText = false });

        await ValidateAsync(field);

        field.Cut.FindAll($"#{FIELD_ID}-error").Should().BeEmpty();
        Control(field).GetAttribute("aria-invalid").Should().Be("true");
        (Control(field).GetAttribute("aria-describedby") ?? string.Empty).Should().NotContain("-error");
    }

    [Fact]
    public async Task TwoFields_HaveDistinctErrorIds()
    {
        var cut = Render<CascadingValue<EditContext>>(p => p
            .Add(x => x.Value, _editContext)
            .AddChildContent<MaviInputString>(f => f
                .Add(x => x.Value, _model.Name)
                .Add(x => x.ValueExpression, () => _model.Name!))
            .AddChildContent<MaviInputString>(f => f
                .Add(x => x.Value, _model.Notes)
                .Add(x => x.ValueExpression, () => _model.Notes!)));

        _editContext.EnableDataAnnotationsValidation(Services);
        await cut.InvokeAsync(() => _editContext.Validate());

        var errorIds = cut.FindAll("[id$='-error']").Select(e => e.Id).ToList();
        errorIds.Should().HaveCount(2).And.OnlyHaveUniqueItems();
        cut.FindAll("input").Select(i => i.GetAttribute("aria-describedby"))
            .Should().Equal(cut.FindAll("input").Select(i => $"{i.Id}-error"));
    }

    [Fact]
    public void RejectedNumber_ShowsItsMessageInTheErrorText()
    {
        var cut = Render<MaviInputNumber<int>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Id, FIELD_ID)
            .Add(x => x.Value, _model.Quantity)
            .Add(x => x.ValueExpression, () => _model.Quantity)
            .Add(x => x.Max, 10m));

        cut.Find("input").Change("11");

        cut.Find($"#{FIELD_ID}-error").TextContent.Should().Contain("must not exceed 10");
        cut.Find("input").GetAttribute("aria-describedby").Should().Be($"{FIELD_ID}-error");
        cut.Find("input").GetAttribute("aria-invalid").Should().Be("true");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void RestingOutline_IsNeutral(ThemeColorScheme scheme)
    {
        var role = scheme.ToString().ToLowerInvariant();
        var cut = Render<MaviInputString>(p => p
            .Bind(x => x.Value, string.Empty, _ => { })
            .Add(x => x.Id, FIELD_ID)
            .Add(x => x.ThemeColorScheme, scheme));

        cut.Find($"#{FIELD_ID}").ParentElement!.GetAttribute("style").Should()
            .Contain("--mavi-field-border:var(--theme-default-eight)")
            .And.Contain("--mavi-field-border-hover:var(--theme-default-ten)")
            .And.Contain($"--mavi-field-border-focus:var(--theme-{role}-text)")
            .And.Contain("--mavi-field-text:var(--theme-default-nine)")
            .And.Contain($"--mavi-field-text-focus:var(--theme-{role}-text)");
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public async Task ErroredField_WidensOnFocus(string kind)
    {
        var field = RenderField(kind);

        await ValidateAsync(field);

        // An errored outline rests at 1px in the error color and still widens to 2px on focus.
        field.Cut.Find("fieldset").ClassList.Should()
            .Contain(["border", "border-(--mavi-field-border)", "peer-focus:border-2", "peer-focus:border-(--mavi-field-border-focus)"])
            .And.NotContain("!border-2");
        Control(field).ParentElement!.GetAttribute("style").Should()
            .Contain("--mavi-field-border:var(--theme-alert-text)")
            .And.Contain("--mavi-field-border-focus:var(--theme-alert-text)");
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public void Overlays_DoNotBlockHover(string kind)
    {
        var field = RenderField(kind, new FieldOptions { StartIcon = "app-icon" });
        var container = Control(field).ParentElement!;

        var overlays = container.Children
            .Where(e => e.Id != FIELD_ID && e.TagName != "BUTTON" && e.ClassList.Contains("absolute"))
            .ToList();

        overlays.Select(e => e.TagName).Should().Contain(["LABEL", "FIELDSET"]);
        overlays.Should().AllSatisfy(e => e.ClassList.Should().Contain("pointer-events-none", e.OuterHtml));

        // The outline never receives the pointer itself, so its hover color follows the control's hover.
        field.Cut.Find("fieldset").ClassList.Should()
            .Contain("peer-hover:border-(--mavi-field-border-hover)")
            .And.NotContain("hover:border-(--mavi-field-border-hover)");
    }

    [Theory]
    [MemberData(nameof(FixedHeightKinds))]
    public void Control_FillsTheFieldBox(string kind)
    {
        // The label, icons and end adornment let the pointer through, so the control has to lie under all of them.
        var field = RenderField(kind, new FieldOptions { StartIcon = "app-icon" });

        Control(field).ClassList.Should().Contain("h-full");
        FieldHeight(Control(field).ParentElement!).Should().BePositive();
    }

    [Theory]
    [MemberData(nameof(MultiSelectSizesAndChips))]
    public void MultiSelectTrigger_FillsTheFieldWithAnyChips(ElementSize size, int chipCount)
    {
        List<string>? value = [.. new[] { "apple", "banana", "cherry" }.Take(chipCount)];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Id, FIELD_ID)
            .Add(x => x.Items, ["apple", "banana", "cherry"])
            .Add(x => x.ElementSize, size));

        var trigger = cut.Find($"#{FIELD_ID}");
        var container = trigger.ParentElement!;
        var arrow = container.Children.Single(e => e.ClassList.Contains("right-2"));

        trigger.QuerySelectorAll("button[aria-label^='Remove']").Should().HaveCount(chipCount);

        // The box has a fixed height and the trigger fills it, so the arrow's centre lies on the trigger.
        trigger.ClassList.Should().Contain("h-full").And.NotContain(["h-auto", "min-h-full"]);
        TopOffset(arrow).Should().BeInRange(1, FieldHeight(container) - 1);
    }

    [Fact]
    public void RequiredAsterisk_IsHiddenFromTheLabelsAccessibleName()
    {
        string? text = null;
        var cut = Render<MaviInputString>(p => p
            .Bind(x => x.Value, text, v => text = v)
            .Add(x => x.Id, FIELD_ID)
            .Add(x => x.Label, "Fruit")
            .Add(x => x.Required, true));

        var asterisk = cut.Find($"#{FIELD_ID}-label span");
        asterisk.TextContent.Should().Be("*");
        asterisk.GetAttribute("aria-hidden").Should().Be("true");
        cut.Find($"#{FIELD_ID}").GetAttribute("aria-required").Should().Be("true");
    }

    [Fact]
    public void MultiSelectArrowArea_OpensTheList()
    {
        List<string>? value = [];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Id, FIELD_ID)
            .Add(x => x.Items, ["apple", "banana"]));

        var trigger = cut.Find($"#{FIELD_ID}");
        var arrow = trigger.ParentElement!.Children.Single(e => e.ClassList.Contains("right-2"));

        // The arrow has no handler of its own: a click on it lands on the trigger, which spans the whole box.
        arrow.ClassList.Should().Contain("pointer-events-none");
        arrow.HasAttribute("blazor:onclick").Should().BeFalse();
        trigger.ClassList.Should().Contain("h-full");

        trigger.Click();

        cut.Find($"#{FIELD_ID}").GetAttribute("aria-expanded").Should().Be("true");
        cut.FindAll("[role=listbox] [role=option]").Should().HaveCount(2);
    }

    [Theory]
    [MemberData(nameof(FieldKinds))]
    public async Task FieldChrome_UsesThemeTokens(string kind)
    {
        var field = RenderField(kind, new FieldOptions { HelperText = "Help", StartIcon = "app-icon" });
        var resting = field.Cut.Markup;

        await ValidateAsync(field);

        var markup = resting + field.Cut.Markup;
        markup.Should().NotMatchRegex(@"\b(text|bg|border)-(black|white|gray-\d+)\b");
        RoleShadeGuard.ShouldUseRoleTokensOnly(markup);
    }

    [Fact]
    public async Task ErrorText_HasTheErrorIconAndColor()
    {
        var field = RenderField("string");

        await field.Cut.InvokeAsync(() => field.SetError("Taken"));

        var error = field.Cut.Find($"#{FIELD_ID}-error");
        error.ClassList.Should().Contain("text-(--theme-alert-text)");
        error.QuerySelector("svg[data-icon=ExclamationCircle]").Should().NotBeNull();
    }

    [Fact]
    public void EndIconSwap_SurvivesAParentRerender()
    {
        var cut = Render<MaviInputString>(p => p
            .Bind(x => x.Value, string.Empty, _ => { })
            .Add(x => x.EndIcon, "icon-show")
            .Add(x => x.EndIconAlternative, "icon-hide"));

        cut.Find("button i").ClassList.Should().Contain("icon-show");

        cut.Find("button").Click();
        cut.Find("button i").ClassList.Should().Contain("icon-hide");

        // The parent renders again with the same parameters; the field never wrote them, so the swap stays.
        cut.Render(p => p
            .Add(x => x.EndIcon, "icon-show")
            .Add(x => x.EndIconAlternative, "icon-hide"));

        cut.Find("button i").ClassList.Should().Contain("icon-hide");
        cut.Instance.EndIcon.Should().Be("icon-show");
        cut.Instance.EndIconAlternative.Should().Be("icon-hide");
    }

    // The busy spinner carries meaning in its motion, so reduced motion slows it instead of freezing it.
    [Fact]
    public async Task BusyEndIcon_KeepsSpinningUnderReducedMotion()
    {
        var release = new TaskCompletionSource();
        var cut = Render<MaviInputString>(p => p
            .Bind(x => x.Value, string.Empty, _ => { })
            .Add(x => x.EndIcon, "icon-search")
            .Add(x => x.OnEndIconClick, _ => release.Task));

        var click = cut.Find("button").ClickAsync(new());

        var spinner = cut.Find("[role=status] > .animate-spin");
        spinner.GetAttribute("data-mavi-motion").Should().Be("essential");
        spinner.ClassList.Should().Contain("motion-reduce:[animation-duration:3s]");
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("motion-reduce:[animation-duration:3s]"));

        release.SetResult();
        await click;
    }

    [Fact]
    public void PasswordToggle_ShowsAndHidesThePassword()
    {
        var cut = Render<MaviInputString>(p => p
            .Bind(x => x.Value, "secret", _ => { })
            .Add(x => x.StringInputType, StringInputType.Password)
            .Add(x => x.TogglePasswordOnClick, true)
            .Add(x => x.EndIcon, "icon-show"));

        cut.Find("input").GetAttribute("type").Should().Be("password");

        cut.Find("button").Click();
        cut.Find("input").GetAttribute("type").Should().Be("text");

        cut.Find("button").Click();
        cut.Find("input").GetAttribute("type").Should().Be("password");
    }

    [Fact]
    public void MultiSelectChips_UseRoleTokens()
    {
        List<string>? value = ["apple"];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple", "banana"])
            .Add(x => x.ThemeColorScheme, ThemeColorScheme.Success));

        cut.Find("[role=combobox]").InnerHtml.Should().Contain("apple")
            .And.NotMatchRegex(@"\b(text|bg|border)-(black|white|gray-\d+)\b");
        RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Find("[role=combobox]").OuterHtml);
    }

    private async Task ValidateAsync(RenderedField field)
    {
        _editContext.EnableDataAnnotationsValidation(Services);
        await field.Cut.InvokeAsync(() => _editContext.Validate());
    }

    private static AngleSharp.Dom.IElement Control(RenderedField field) => field.Cut.Find($"#{FIELD_ID}");

    // The field box's fixed height in pixels, from its h-10, h-12 or h-14 class.
    private static int FieldHeight(AngleSharp.Dom.IElement container) =>
        container.ClassList.Select(c => c switch { "h-10" => 40, "h-12" => 48, "h-14" => 56, _ => 0 }).Max();

    // An absolutely placed element's top-[Npx] offset in pixels.
    private static int TopOffset(AngleSharp.Dom.IElement element) =>
        element.ClassList.Select(c => Regex.Match(c, @"^top-\[(\d+)px\]$")).Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).Single();

    private RenderedField RenderField(string kind, FieldOptions? options = null)
    {
        var o = options ?? new FieldOptions();

        switch (kind)
        {
            case "string":
                var text = Render<MaviInputString>(p => Configure(p, o)
                    .Add(x => x.Value, _model.Name)
                    .Add(x => x.ValueExpression, () => _model.Name!));
                return new(text, text.Instance.SetError);
            case "textarea":
                var area = Render<MaviTextArea>(p => Configure(p, o)
                    .Add(x => x.Value, _model.Notes)
                    .Add(x => x.ValueExpression, () => _model.Notes!));
                return new(area, area.Instance.SetError);
            case "number":
                var number = Render<MaviInputNumber<int?>>(p => Configure(p, o)
                    .Add(x => x.Value, _model.Count)
                    .Add(x => x.ValueExpression, () => _model.Count));
                return new(number, number.Instance.SetError);
            case "date":
                var date = Render<MaviInputDate<DateTime?>>(p => Configure(p, o)
                    .Add(x => x.Value, _model.Due)
                    .Add(x => x.ValueExpression, () => _model.Due));
                return new(date, date.Instance.SetError);
            case "dropdown":
                var dropdown = Render<MaviDropdown<string, string>>(p => Configure(p, o)
                    .Add(x => x.Value, _model.Fruit)
                    .Add(x => x.ValueExpression, () => _model.Fruit!)
                    .Add(x => x.Items, ["apple", "banana"]));
                return new(dropdown, dropdown.Instance.SetError);
            case "multiselect":
                var multiSelect = Render<MaviMultiSelect<string, string>>(p => Configure(p, o)
                    .Add(x => x.Value, _model.Tags)
                    .Add(x => x.ValueExpression, () => _model.Tags!)
                    .Add(x => x.Items, ["apple", "banana"]));
                return new(multiSelect, multiSelect.Instance.SetError);
            case "autocomplete":
                var autoComplete = Render<MaviAutoComplete<string>>(p => Configure(p, o)
                    .Add(x => x.Value, _model.City)
                    .Add(x => x.ValueExpression, () => _model.City!)
                    .Add(x => x.OnSearch, _ => Task.FromResult<IEnumerable<string>>([])));
                return new(autoComplete, autoComplete.Instance.SetError);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }

    private ComponentParameterCollectionBuilder<TField> Configure<TField>(ComponentParameterCollectionBuilder<TField> parameters, FieldOptions options)
        where TField : IComponent
    {
        parameters.AddCascadingValue(_editContext);
        parameters.TryAdd(nameof(MaviInputString.Id), FIELD_ID);
        parameters.TryAdd(nameof(MaviInputString.HelperText), options.HelperText);
        parameters.TryAdd(nameof(MaviInputString.DisplayHelperText), options.DisplayHelperText);
        parameters.TryAdd(nameof(MaviInputString.ShowErrorText), options.ShowErrorText);
        parameters.TryAdd(nameof(MaviInputString.StartIcon), options.StartIcon);

        return parameters;
    }

    private sealed record RenderedField(IRenderedComponent<IComponent> Cut, Action<string> SetError);

    private sealed record FieldOptions
    {
        public string? HelperText { get; init; }
        public bool DisplayHelperText { get; init; } = true;
        public bool ShowErrorText { get; init; } = true;
        public string? StartIcon { get; init; }
    }

    private sealed class FormModel
    {
        [Required(ErrorMessage = REQUIRED)]
        public string? Name { get; }

        [Required(ErrorMessage = REQUIRED)]
        public string? Notes { get; }

        [Required(ErrorMessage = REQUIRED)]
        public int? Count { get; }

        [Required(ErrorMessage = REQUIRED)]
        public DateTime? Due { get; }

        [Required(ErrorMessage = REQUIRED)]
        public string? Fruit { get; }

        [Required(ErrorMessage = REQUIRED)]
        public List<string>? Tags { get; }

        [Required(ErrorMessage = REQUIRED)]
        public string? City { get; }

        public int Quantity { get; }
    }
}
