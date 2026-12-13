using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The dropdown is a select-only combobox (WAI-ARIA APG): its trigger takes focus and carries the combobox
///     state, the arrows, Home, End and typed text open the list and move its active option, Enter, Space and
///     Tab select the active option and close the list, and Escape closes it without a change.
/// </summary>
public class MaviDropdownKeyboardTests : ComponentTestBase
{
    private const string ID = "fruit";
    private const string DROPDOWN_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";

    private static readonly string[] Fruits = ["Apple", "Banana", "Blueberry", "Cherry"];

    private readonly FakeTimeProvider _time = new();
    private readonly List<string?> _changes = [];
    private string? _value;

    public MaviDropdownKeyboardTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    [Fact]
    public void Trigger_IsCombobox()
    {
        var cut = RenderDropdown(p => p.Add(x => x.Label, "Fruit"));

        var trigger = Trigger(cut);
        trigger.GetAttribute("role").Should().Be("combobox");
        trigger.GetAttribute("tabindex").Should().Be("0");
        trigger.GetAttribute("aria-expanded").Should().Be("false");
        trigger.GetAttribute("aria-controls").Should().Be($"{ID}-listbox");
        trigger.GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
        trigger.HasAttribute("aria-activedescendant").Should().BeFalse();

        // The trigger is a div, which a label's for cannot point at; aria-labelledby names it instead.
        var label = cut.Find($"#{ID}-label");
        label.TextContent.Should().Contain("Fruit");
        label.HasAttribute("for").Should().BeFalse();

        Trigger(cut).KeyDown(Key.Down);

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        cut.Find($"#{ID}-listbox").GetAttribute("role").Should().Be("listbox");
        cut.Find($"#{ID}-listbox").GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
    }

    // An app can give a field a fuller name than its visible label, such as "Row 2, Fruit" in a table. The label's
    // aria-labelledby would outrank an aria-label, so only the app's name is left, on the trigger and its list.
    [Theory]
    [InlineData("aria-label", "Row 2, Fruit")]
    [InlineData("aria-labelledby", "row-2-heading")]
    public void AppName_NamesTriggerAndListbox(string attribute, string value)
    {
        var cut = RenderDropdown(p => p.Add(x => x.Label, "Fruit").AddUnmatched(attribute, value));

        Trigger(cut).KeyDown(Key.Down);

        Naming(Trigger(cut)).Should().Equal($"{attribute}={value}");
        Naming(cut.Find($"#{ID}-listbox")).Should().Equal($"{attribute}={value}");
    }

    // A blank aria-label names nothing, so the label still does.
    [Fact]
    public void BlankAppAriaLabel_LeavesLabelAsName()
    {
        var cut = RenderDropdown(p => p.Add(x => x.Label, "Fruit").AddUnmatched("aria-label", " "));

        Trigger(cut).KeyDown(Key.Down);

        Trigger(cut).GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
        cut.Find($"#{ID}-listbox").GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
    }

    [Fact]
    public void ArrowDown_OpensAndActivatesSelectedOption()
    {
        _value = "Banana";
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Down);

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        ActiveDescendant(cut).Should().Be($"{ID}-option-1");
        _changes.Should().BeEmpty("opening the list does not change the value");
    }

    [Fact]
    public void ArrowUp_OpensWithTheFirstOptionActiveWhenNothingIsSelected()
    {
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Up);

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        ActiveDescendant(cut).Should().Be($"{ID}-option-0");
    }

    [Fact]
    public void Arrows_MoveActiveOption()
    {
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Down);
        ActiveDescendant(cut).Should().Be($"{ID}-option-0");

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);
        ActiveDescendant(cut).Should().Be($"{ID}-option-2");

        Trigger(cut).KeyDown(Key.Up);
        ActiveDescendant(cut).Should().Be($"{ID}-option-1");

        _changes.Should().BeEmpty("moving the active option does not change the value");
    }

    [Fact]
    public void HomeEnd_MoveToEnds()
    {
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.End);
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");

        Trigger(cut).KeyDown(Key.Home);
        ActiveDescendant(cut).Should().Be($"{ID}-option-0");

        Trigger(cut).KeyDown(Key.End);
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");
    }

    [Fact]
    public void Enter_SelectsAndCloses()
    {
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Enter);
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true", "Enter opens a closed list");

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Enter);

        _changes.Should().Equal("Banana");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
        Trigger(cut).HasAttribute("aria-activedescendant").Should().BeFalse();
        cut.FindAll("[role=listbox]").Should().BeEmpty();
        Trigger(cut).TextContent.Trim().Should().Be("Banana");
    }

    [Fact]
    public void Space_SelectsAndCloses()
    {
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Space);
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true", "Space opens a closed list");

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Space);

        _changes.Should().Equal("Banana");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public void Escape_ClosesWithoutChange()
    {
        _value = "Apple";
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Escape);

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
        _changes.Should().BeEmpty();
        Trigger(cut).TextContent.Trim().Should().Be("Apple");
    }

    [Fact]
    public void Tab_CommitsActiveOption()
    {
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Tab);

        _changes.Should().Equal("Banana");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public void Tab_OnAClosedList_ChangesNothing()
    {
        _value = "Apple";
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Tab);

        _changes.Should().BeEmpty();
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public void TypeAhead_OpensAndMovesActiveOption()
    {
        _value = "Banana";
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Get('b'));

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        ActiveDescendant(cut).Should().Be($"{ID}-option-2", "the search starts after the selected Banana");

        _time.Advance(TimeSpan.FromMilliseconds(600));
        Trigger(cut).KeyDown(Key.Get('c'));
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");

        _changes.Should().BeEmpty("typing moves the active option without selecting it");
    }

    [Fact]
    public void Options_HaveIdsAndAriaSelected()
    {
        _value = "Banana";
        var cut = RenderDropdown(showPlaceholder: true);

        Trigger(cut).KeyDown(Key.Down);

        var options = cut.FindAll($"#{ID}-listbox [role=option]");
        options.Select(o => o.Id).Should().Equal(Enumerable.Range(0, 5).Select(i => $"{ID}-option-{i}"));
        options.Select(o => o.TextContent.Trim()).Should().Equal("Select an option...", "Apple", "Banana", "Blueberry", "Cherry");
        options.Select(o => o.GetAttribute("aria-selected")).Should().Equal("false", "false", "true", "false", "false");
        ActiveDescendant(cut).Should().Be($"{ID}-option-2", "the placeholder option takes index 0");
    }

    [Fact]
    public void PlaceholderOption_ClearsTheValue_AndIsSelectedWhileEmpty()
    {
        _value = "Banana";
        var cut = RenderDropdown(showPlaceholder: true);

        Trigger(cut).KeyDown(Key.Home);
        ActiveDescendant(cut).Should().Be($"{ID}-option-0");
        Trigger(cut).KeyDown(Key.Enter);

        _changes.Should().ContainSingle().Which.Should().BeNull();

        Trigger(cut).KeyDown(Key.Down);
        ActiveDescendant(cut).Should().Be($"{ID}-option-0", "the placeholder option is the selected one while the value is empty");
        cut.Find($"#{ID}-option-0").GetAttribute("aria-selected").Should().Be("true");
    }

    [Fact]
    public void ActiveAndSelectedOptions_AreMarkedBeyondColor()
    {
        _value = "Banana";
        var cut = RenderDropdown();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);

        // The active option is the keyboard focus inside the list, so it draws an outline as well as a background.
        var active = cut.Find($"#{ID}-option-2");
        active.ClassList.Should().Contain(["outline-2", "-outline-offset-2", "outline-current", "bg-(--theme-primary-tonal)"]);
        cut.FindAll("[role=option]").Where(o => o.Id != active.Id)
            .Should().AllSatisfy(o => o.ClassList.Should().NotContain("outline-2"));

        // The selected option carries a check and heavier text, not only a color.
        var selected = cut.Find($"#{ID}-option-1");
        selected.ClassList.Should().Contain("font-semibold");
        selected.QuerySelector("svg[data-icon=Check]").Should().NotBeNull();
        cut.Find($"#{ID}-option-0").QuerySelector("svg[data-icon=Check]").Should().BeNull();
    }

    // The outline is the keyboard's focus indicator. A list opened with the mouse marks its active option with the
    // background alone, so no outline runs alongside the popup's border.
    [Theory]
    [InlineData("Banana", 1)]
    [InlineData(null, 0)]
    public void MouseOpen_ActiveOptionHasNoOutline(string? value, int activeIndex)
    {
        _value = value;
        var cut = RenderDropdown();

        Trigger(cut).Click();

        ActiveDescendant(cut).Should().Be($"{ID}-option-{activeIndex}");
        cut.Find($"#{ID}-option-{activeIndex}").ClassList.Should().Contain("bg-(--theme-primary-tonal)");
        cut.FindAll("[role=option]").Should().AllSatisfy(o => o.ClassList.Should().NotContain("outline-2"));
    }

    // Once a key moves the active option, the keyboard is in the list, so the outline shows.
    [Theory]
    [InlineData("ArrowDown", 2)]
    [InlineData("ArrowUp", 0)]
    [InlineData("Home", 0)]
    [InlineData("End", 3)]
    [InlineData("c", 3)]
    public void KeyAfterMouseOpen_ShowsOutline(string key, int activeIndex)
    {
        _value = "Banana";
        var cut = RenderDropdown();
        Trigger(cut).Click();

        Trigger(cut).KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = key });

        ActiveDescendant(cut).Should().Be($"{ID}-option-{activeIndex}");
        cut.Find($"#{ID}-option-{activeIndex}").ClassList.Should().Contain(["outline-2", "-outline-offset-2", "outline-current"]);
    }

    // Each opening starts over: the list the keys opened shows the outline, and the same list reopened with the
    // mouse doesn't.
    [Fact]
    public void MouseReopen_AfterKeys_HasNoOutline()
    {
        var cut = RenderDropdown();
        Trigger(cut).KeyDown(Key.Down);
        cut.Find($"#{ID}-option-0").ClassList.Should().Contain("outline-2", "a key opened the list");
        Trigger(cut).KeyDown(Key.Escape);

        Trigger(cut).Click();

        cut.Find($"#{ID}-option-0").ClassList.Should().NotContain("outline-2");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Listbox_UsesThemeTokens(ThemeColorScheme scheme)
    {
        _value = "Banana";
        var cut = RenderDropdown(p => p.Add(x => x.ThemeColorScheme, scheme), showPlaceholder: true);

        Trigger(cut).KeyDown(Key.Down);

        var listbox = cut.Find($"#{ID}-listbox").OuterHtml;
        listbox.Should().Contain("bg-(--color-white)")
            .And.NotMatchRegex(@"\b(bg-white|text-black|black/|gray-\d+)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(listbox);
    }

    [Fact]
    public void ListboxClasses_AreInTheStylesheet()
    {
        var css = LibraryStylesheet.Minified();

        string[] classes =
        [
            "bg-(--color-white)", "outline-2", "-outline-offset-2", "outline-current", "hover:bg-(--theme-default-two)",
            "text-(--theme-default-ten)", "scrollbar-thin", "scrollbar-thumb-(--theme-default-seven)", "scrollbar-track-transparent"
        ];

        foreach (var className in classes)
        {
            css.Should().Contain(LibraryStylesheet.ClassSelector(className), className);
        }
    }

    [Fact]
    public void EmptyItems_ShowEmptyText()
    {
        var cut = RenderDropdown(items: [], showPlaceholder: true);

        Trigger(cut).KeyDown(Key.Down);

        var listbox = cut.Find($"#{ID}-listbox");
        listbox.TextContent.Trim().Should().Be("No options");
        listbox.QuerySelectorAll("[role=option]").Should().BeEmpty("the row can't be selected, so it is not an option");
        Trigger(cut).HasAttribute("aria-activedescendant").Should().BeFalse();

        Trigger(cut).KeyDown(Key.Enter);

        _changes.Should().BeEmpty();
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
    }

    [Fact]
    public void EmptyText_IsConfigurable()
    {
        var cut = RenderDropdown(p => p.Add(x => x.EmptyText, "Nothing to pick"), items: []);

        Trigger(cut).Click();

        cut.Find($"#{ID}-listbox").TextContent.Trim().Should().Be("Nothing to pick");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Disabled_IgnoresKeys(bool disabled, bool readOnly)
    {
        _value = "Apple";
        var cut = RenderDropdown(p => p.Add(x => x.Disabled, disabled).Add(x => x.Readonly, readOnly));

        foreach (var key in new[] { Key.Down, Key.Up, Key.Home, Key.End, Key.Enter, Key.Space, Key.Get('b') })
        {
            Trigger(cut).KeyDown(key);
        }

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
        _changes.Should().BeEmpty();

        // A disabled trigger has no tabindex, so neither Tab nor the mouse can focus it; a read-only one stays
        // in the tab order and says it can't change.
        Trigger(cut).GetAttribute("tabindex").Should().Be(disabled ? null : "0");
        Trigger(cut).GetAttribute("aria-disabled").Should().Be(disabled ? "true" : null);
        Trigger(cut).GetAttribute("aria-readonly").Should().Be(readOnly ? "true" : null);
    }

    [Fact]
    public void Disabled_FocusAndClick_ShowNoActiveState()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var cut = RenderDropdown(p => p.Add(x => x.Label, "Fruit").Add(x => x.Disabled, true));

        Trigger(cut).Focus();
        Trigger(cut).Click();

        // The disabled outline and label stay; the 2px role-colored active look never appears.
        var fieldset = cut.Find("fieldset");
        fieldset.ClassList.Should().Contain("border-(--theme-default-three)").And.NotContain(["!border-2", "border-(--mavi-field-border-focus)"]);
        var label = cut.Find("label");
        label.ClassList.Should().Contain("text-(--theme-default-six)").And.NotContain("text-(--mavi-field-text-focus)");

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
        module.Invocations["initializeCombobox"].Should().BeEmpty("a disabled dropdown takes no focus and handles no keys");
    }

    [Fact]
    public void ItemsShrinkWhileOpen_ClampsActiveOption()
    {
        var cut = RenderDropdown();
        Trigger(cut).KeyDown(Key.End);
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");

        cut.Render(p => p.Add(x => x.Items, ["Apple", "Banana"]));

        ActiveDescendant(cut).Should().Be($"{ID}-option-1");
        cut.FindAll($"#{ID}-option-1").Should().ContainSingle();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Enter);
        _changes.Should().Equal("Banana");
    }

    [Fact]
    public void TwoDropdowns_HaveDistinctOptionIds()
    {
        var first = Render<MaviDropdown<string, string>>(p => p.Bind(x => x.Value, null, _ => { }).Add(x => x.Items, Fruits));
        var second = Render<MaviDropdown<string, string>>(p => p.Bind(x => x.Value, null, _ => { }).Add(x => x.Items, Fruits));

        first.Find("[role=combobox]").KeyDown(Key.Down);
        second.Find("[role=combobox]").KeyDown(Key.Down);

        var ids = first.FindAll("[role=listbox], [role=option]").Concat(second.FindAll("[role=listbox], [role=option]"))
            .Select(e => e.Id).ToList();
        ids.Should().OnlyHaveUniqueItems().And.HaveCount(12);

        foreach (var cut in new[] { first, second })
        {
            var trigger = cut.Find("[role=combobox]");
            cut.Find("[role=listbox]").Id.Should().Be(trigger.GetAttribute("aria-controls"));
            cut.FindAll($"#{trigger.GetAttribute("aria-activedescendant")}").Should().ContainSingle();
        }
    }

    [Fact]
    public async Task Focus_AttachesKeyHandlingOnce()
    {
        // The browser scrolls the page on the arrows and Space unless the trigger cancels them; a small
        // module does that and keeps the active option scrolled into view.
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        var cut = RenderDropdown();

        module.Invocations["initializeCombobox"].Should().BeEmpty("a field nobody focuses costs no interop");

        Trigger(cut).Focus();
        Trigger(cut).Blur();
        Trigger(cut).Focus();

        cut.WaitForAssertion(() => module.Invocations["initializeCombobox"].Should().HaveCount(1));

        await DisposeComponentsAsync();

        module.Invocations["disposeCombobox"].Should().HaveCount(1);
    }

    [Fact]
    public void TextSelectorReturningNull_DoesNotBreakKeys()
    {
        var cut = RenderDropdown(p => p.Add(x => x.TextSelector, s => s == "Banana" ? null! : s));

        Trigger(cut).KeyDown(Key.Down);
        var act = () => Trigger(cut).KeyDown(Key.Get('c'));

        act.Should().NotThrow();
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");
    }

    [Fact]
    public async Task FailingScriptImport_DoesNotBreakFocusOrOpening()
    {
        var runtime = new ImportFailingJsRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderDropdown();

        Trigger(cut).Focus();
        Trigger(cut).KeyDown(Key.Down);

        cut.WaitForAssertion(() => runtime.ImportAttempts.Should().BeGreaterThanOrEqualTo(2));
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true", "the list works without the script");
        cut.Render();

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    [Fact]
    public async Task FailingKeyScript_DoesNotBreakFocus_AndIsRetried()
    {
        var module = JSInterop.SetupModule(DROPDOWN_MODULE);
        module.SetupVoid("initializeCombobox", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderDropdown();

        var act = () =>
        {
            Trigger(cut).Focus();
            Trigger(cut).Blur();
            Trigger(cut).Focus();
        };

        act.Should().NotThrow();
        cut.WaitForAssertion(() => module.Invocations["initializeCombobox"].Should().HaveCount(2, "a failure is not remembered"));

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true", "the keys work without the script");

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    [Fact]
    public void ClickOpen_ActivatesSelectedOption()
    {
        _value = "Cherry";
        var cut = RenderDropdown();

        Trigger(cut).Click();

        ActiveDescendant(cut).Should().Be($"{ID}-option-3");
        cut.Find($"#{ID}-listbox").OuterHtml.Should()
            .ContainEquivalentOf("blazor:onmousedown:preventdefault", "pressing an option keeps focus on the trigger");
    }

    // Without the placeholder option, an option's index is its item's index.
    private IRenderedComponent<MaviDropdown<string, string>> RenderDropdown(
        Action<ComponentParameterCollectionBuilder<MaviDropdown<string, string>>>? configure = null,
        IEnumerable<string>? items = null,
        bool showPlaceholder = false) =>
        Render<MaviDropdown<string, string>>(p =>
        {
            p.Add(x => x.Id, ID)
                .Bind(x => x.Value, _value, v =>
                {
                    _value = v;
                    _changes.Add(v);
                })
                .Add(x => x.Items, items ?? Fruits)
                .Add(x => x.ShowPlaceholderOption, showPlaceholder);
            configure?.Invoke(p);
        });

    private static AngleSharp.Dom.IElement Trigger(IRenderedComponent<MaviDropdown<string, string>> cut) => cut.Find($"#{ID}");

    // The attributes that name an element, as name=value.
    private static IEnumerable<string> Naming(AngleSharp.Dom.IElement element) =>
        element.Attributes.Where(a => a.Name is "aria-label" or "aria-labelledby").Select(a => $"{a.Name}={a.Value}");

    private static string? ActiveDescendant(IRenderedComponent<MaviDropdown<string, string>> cut) =>
        Trigger(cut).GetAttribute("aria-activedescendant");
}
