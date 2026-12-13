using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The multi-select is a combobox over a multiselectable listbox (WAI-ARIA APG): its trigger takes focus and
///     carries the combobox state, the arrows, Home, End and typed text move the active option, Enter and Space
///     toggle it and leave the list open, and Tab and Escape close the list without a change.
/// </summary>
public class MaviMultiSelectKeyboardTests : ComponentTestBase
{
    private const string ID = "fruit";
    private const string MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";

    private static readonly string[] Fruits = ["Apple", "Banana", "Blueberry", "Cherry"];

    private static readonly Microsoft.AspNetCore.Components.Web.KeyboardEventArgs CtrlA = new() { Key = "a", CtrlKey = true };

    private readonly FakeTimeProvider _time = new();
    private readonly List<string> _changes = [];
    private List<string>? _value = [];

    public MaviMultiSelectKeyboardTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void Listbox_IsMultiselectable()
    {
        var cut = RenderMultiSelect(p => p.Add(x => x.Label, "Fruit"));

        Trigger(cut).KeyDown(Key.Down);

        var listbox = cut.Find($"#{ID}-listbox");
        listbox.GetAttribute("role").Should().Be("listbox");
        listbox.GetAttribute("aria-multiselectable").Should().Be("true");
        listbox.GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
        Trigger(cut).HasAttribute("aria-multiselectable").Should().BeFalse("only the listbox is multiselectable");
        Trigger(cut).GetAttribute("aria-controls").Should().Be($"{ID}-listbox");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        Trigger(cut).GetAttribute("tabindex").Should().Be("0");
        cut.FindAll("[aria-multiselectable]").Should().ContainSingle();
    }

    [Fact]
    public void Label_NamesCombobox()
    {
        var cut = RenderMultiSelect(p => p.Add(x => x.Label, "Fruit").Add(x => x.Required, true));

        Trigger(cut).GetAttribute("aria-labelledby").Should().Be($"{ID}-label");
        Trigger(cut).HasAttribute("aria-label").Should().BeFalse();

        // The trigger is a div, which a label's for cannot point at.
        var label = cut.Find($"#{ID}-label");
        label.TextContent.Should().Contain("Fruit");
        label.HasAttribute("for").Should().BeFalse();
    }

    // An app can give a field a fuller name than its visible label, such as "Row 2, Fruit" in a table. The label's
    // aria-labelledby would outrank an aria-label, so only the app's name is left, on the trigger and its list.
    [Theory]
    [InlineData("aria-label", "Row 2, Fruit")]
    [InlineData("aria-labelledby", "row-2-heading")]
    public void AppName_NamesTriggerAndListbox(string attribute, string value)
    {
        var cut = RenderMultiSelect(p => p.Add(x => x.Label, "Fruit").AddUnmatched(attribute, value));

        Trigger(cut).KeyDown(Key.Down);

        Naming(Trigger(cut)).Should().Equal($"{attribute}={value}");
        Naming(cut.Find($"#{ID}-listbox")).Should().Equal($"{attribute}={value}");
    }

    [Fact]
    public void Enter_TogglesAndStaysOpen()
    {
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Enter);
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true", "Enter opens a closed list");
        _changes.Should().BeEmpty();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Enter);

        _value.Should().Equal("Banana");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        ActiveDescendant(cut).Should().Be($"{ID}-option-1");
        cut.Find($"#{ID}-option-1").GetAttribute("aria-selected").Should().Be("true");

        Trigger(cut).KeyDown(Key.Enter);

        _value.Should().BeEmpty("a second Enter removes the option again");
        cut.Find($"#{ID}-option-1").GetAttribute("aria-selected").Should().Be("false");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void Space_Toggles()
    {
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Space);
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true", "Space opens a closed list");

        Trigger(cut).KeyDown(Key.End);
        Trigger(cut).KeyDown(Key.Space);
        Trigger(cut).KeyDown(Key.Up);
        Trigger(cut).KeyDown(Key.Space);

        _value.Should().Equal("Cherry", "Blueberry");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void Tab_ClosesWithoutChange()
    {
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Tab);

        _value.Should().BeEmpty();
        _changes.Should().BeEmpty();
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
    }

    [Fact]
    public void Escape_Closes()
    {
        _value = ["Apple"];
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Escape);

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
        _value.Should().Equal("Apple");
        _changes.Should().BeEmpty();
    }

    [Fact]
    public void Arrows_MoveActiveOption()
    {
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);
        ActiveDescendant(cut).Should().Be($"{ID}-option-0");

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);
        ActiveDescendant(cut).Should().Be($"{ID}-option-2");

        Trigger(cut).KeyDown(Key.Up);
        ActiveDescendant(cut).Should().Be($"{ID}-option-1");

        Trigger(cut).KeyDown(Key.End);
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");

        Trigger(cut).KeyDown(Key.Home);
        ActiveDescendant(cut).Should().Be($"{ID}-option-0");

        _changes.Should().BeEmpty("moving the active option does not change the selection");
    }

    [Fact]
    public void Open_ActivatesFirstSelectedOption()
    {
        _value = ["Cherry", "Banana"];
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);

        ActiveDescendant(cut).Should().Be($"{ID}-option-1");
    }

    [Fact]
    public void TypeAhead_OpensAndMovesActiveOption()
    {
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Get('c'));

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");
        _changes.Should().BeEmpty("typing moves the active option without selecting it");
    }

    [Fact]
    public void Options_HaveIdsAndAriaSelected()
    {
        _value = ["Banana"];
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);

        var options = cut.FindAll($"#{ID}-listbox [role=option]");
        options.Select(o => o.Id).Should().Equal(Enumerable.Range(0, 4).Select(i => $"{ID}-option-{i}"));
        options.Select(o => o.GetAttribute("aria-selected")).Should().Equal("false", "true", "false", "false");
    }

    [Fact]
    public void ClickingAnOption_MakesItActive()
    {
        var cut = RenderMultiSelect();
        Trigger(cut).Click();

        cut.Find($"#{ID}-option-2").Click();

        _value.Should().Equal("Blueberry");
        ActiveDescendant(cut).Should().Be($"{ID}-option-2");
        cut.Find($"#{ID}-listbox").ParentElement!.OuterHtml.Should()
            .ContainEquivalentOf("blazor:onmousedown:preventdefault", "pressing an option keeps focus on the trigger");
    }

    [Fact]
    public void EmptyItems_ShowEmptyText()
    {
        var cut = RenderMultiSelect(items: []);

        Trigger(cut).KeyDown(Key.Down);

        var listbox = cut.Find($"#{ID}-listbox");
        listbox.TextContent.Trim().Should().Be("No options");
        listbox.QuerySelectorAll("[role=option]").Should().BeEmpty("the row can't be selected, so it is not an option");
        Trigger(cut).HasAttribute("aria-activedescendant").Should().BeFalse();

        Trigger(cut).KeyDown(Key.Enter);

        _changes.Should().BeEmpty();
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void EmptyText_IsConfigurable()
    {
        var cut = RenderMultiSelect(p => p.Add(x => x.EmptyText, "Nothing to pick"), items: []);

        Trigger(cut).Click();

        cut.Find($"#{ID}-listbox").TextContent.Trim().Should().Be("Nothing to pick");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Disabled_IgnoresKeys(bool disabled, bool readOnly)
    {
        _value = ["Apple"];
        var cut = RenderMultiSelect(p => p.Add(x => x.Disabled, disabled).Add(x => x.Readonly, readOnly));

        foreach (var key in new[] { Key.Down, Key.Up, Key.Home, Key.End, Key.Enter, Key.Space, Key.Get('b') })
        {
            Trigger(cut).KeyDown(key);
        }

        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
        _changes.Should().BeEmpty();
        _value.Should().Equal("Apple");

        // A disabled trigger has no tabindex; a read-only one stays in the tab order and says it can't change.
        Trigger(cut).GetAttribute("tabindex").Should().Be(disabled ? null : "0");
        Trigger(cut).GetAttribute("aria-disabled").Should().Be(disabled ? "true" : null);
        Trigger(cut).GetAttribute("aria-readonly").Should().Be(readOnly ? "true" : null);
    }

    [Fact]
    public void Disabled_Focus_AttachesNoKeyHandling()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderMultiSelect(p => p.Add(x => x.Disabled, true));

        Trigger(cut).Focus();

        module.Invocations["initializeCombobox"].Should().BeEmpty();
    }

    [Fact]
    public void Listbox_UsesThemeTokens()
    {
        _value = ["Banana"];
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);

        var popup = cut.Find($"#{ID}-listbox").ParentElement!.OuterHtml;
        popup.Should().Contain("bg-(--color-white)")
            .And.NotMatchRegex(@"\b(bg-white|text-black|border-black|black/|gray-\d+)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(popup);
    }

    [Fact]
    public void PopupClasses_AreInTheStylesheet()
    {
        var css = LibraryStylesheet.Minified();

        string[] classes =
        [
            "bg-(--color-white)", "border-(--theme-default-three)", "border-(--theme-default-seven)", "outline-2",
            "-outline-offset-2", "outline-current", "scrollbar-thumb-(--theme-default-seven)", "select-none"
        ];

        foreach (var className in classes)
        {
            css.Should().Contain(LibraryStylesheet.ClassSelector(className), className);
        }
    }

    [Fact]
    public void TriggerClasses_HaveNoNoOpRing()
    {
        var cut = RenderMultiSelect();

        Trigger(cut).ClassList.Should().NotContain(["focus:ring-0", "focus:outline-none"]).And.Contain("outline-none");
    }

    [Fact]
    public void ActiveAndSelectedOptions_AreMarkedBeyondColor()
    {
        _value = ["Banana"];
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);

        var active = cut.Find($"#{ID}-option-2");
        active.ClassList.Should().Contain(["outline-2", "-outline-offset-2", "outline-current", "bg-(--theme-primary-tonal)"]);
        cut.FindAll("[role=option]").Where(o => o.Id != active.Id)
            .Should().AllSatisfy(o => o.ClassList.Should().NotContain("outline-2"));

        var selected = cut.Find($"#{ID}-option-1");
        selected.ClassList.Should().Contain("font-semibold");
        selected.QuerySelector("svg[data-icon=Check]").Should().NotBeNull();
    }

    // The outline is the keyboard's focus indicator. A list opened with the mouse marks its active option with the
    // background alone, so no outline runs alongside the popup's border.
    [Theory]
    [InlineData("Banana", 1)]
    [InlineData(null, 0)]
    public void MouseOpen_ActiveOptionHasNoOutline(string? selected, int activeIndex)
    {
        _value = selected is null ? [] : [selected];
        var cut = RenderMultiSelect();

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
        _value = ["Banana"];
        var cut = RenderMultiSelect();
        Trigger(cut).Click();

        Trigger(cut).KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = key });

        ActiveDescendant(cut).Should().Be($"{ID}-option-{activeIndex}");
        cut.Find($"#{ID}-option-{activeIndex}").ClassList.Should().Contain(["outline-2", "-outline-offset-2", "outline-current"]);
    }

    // Clicking an option makes it active by the mouse, so the outline the keys showed goes.
    [Fact]
    public void ClickAfterKeys_HasNoOutline()
    {
        var cut = RenderMultiSelect();
        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(Key.Down);
        cut.Find($"#{ID}-option-1").ClassList.Should().Contain("outline-2", "the keys moved the active option");

        cut.Find($"#{ID}-option-3").Click();

        ActiveDescendant(cut).Should().Be($"{ID}-option-3");
        cut.FindAll("[role=option]").Should().AllSatisfy(o => o.ClassList.Should().NotContain("outline-2"));
    }

    // Each opening starts over: the list the keys opened shows the outline, and the same list reopened with the
    // mouse doesn't.
    [Fact]
    public void MouseReopen_AfterKeys_HasNoOutline()
    {
        var cut = RenderMultiSelect();
        Trigger(cut).KeyDown(Key.Down);
        cut.Find($"#{ID}-option-0").ClassList.Should().Contain("outline-2", "a key opened the list");
        Trigger(cut).KeyDown(Key.Escape);

        Trigger(cut).Click();

        cut.Find($"#{ID}-option-0").ClassList.Should().NotContain("outline-2");
    }

    [Fact]
    public void TextSelectorReturningNull_DoesNotBreakKeys()
    {
        var cut = RenderMultiSelect(p => p.Add(x => x.TextSelector, s => s == "Banana" ? null! : s));

        Trigger(cut).KeyDown(Key.Down);
        var act = () => Trigger(cut).KeyDown(Key.Get('c'));

        act.Should().NotThrow();
        ActiveDescendant(cut).Should().Be($"{ID}-option-3");
    }

    [Fact]
    public void ChipRemoveButton_KeepsItsKeys_AndRemovesOnlyItsChip()
    {
        _value = ["Apple", "Banana"];
        var cut = RenderMultiSelect();
        var button = cut.Find("button[aria-label='Remove Apple']");

        // Enter and Space on the button must not bubble to the combobox, which would open the list; the key
        // script ignores them too (it only acts on events whose target is the trigger).
        button.OuterHtml.Should().ContainEquivalentOf("blazor:onkeydown:stoppropagation");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("false");

        // The click the browser makes for Enter and Space removes only that chip.
        button.Click();
        _value.Should().Equal("Banana");
    }

    [Fact]
    public void CtrlA_SelectsAllThenClears_AndStaysOpen()
    {
        var cut = RenderMultiSelect();
        Trigger(cut).GetAttribute("aria-keyshortcuts").Should().Be("Control+A");

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(CtrlA);

        _value.Should().BeEquivalentTo(Fruits);
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");

        Trigger(cut).KeyDown(CtrlA);

        _value.Should().BeEmpty("when everything is selected, Control+A clears");
        Trigger(cut).GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public void SelectAllButtons_AreOutOfTheTabOrder()
    {
        _value = ["Apple"];
        var cut = RenderMultiSelect();

        Trigger(cut).KeyDown(Key.Down);

        cut.FindAll($"#{ID}-listbox").Single().ParentElement!.QuerySelectorAll("button")
            .Should().HaveCount(2).And.AllSatisfy(b => b.GetAttribute("tabindex").Should().Be("-1"));
    }

    [Fact]
    public void WithoutSelectAll_CtrlAIsNotHandled()
    {
        var cut = RenderMultiSelect(p => p.Add(x => x.ShowSelectAllOption, false));
        Trigger(cut).HasAttribute("aria-keyshortcuts").Should().BeFalse();

        Trigger(cut).KeyDown(Key.Down);
        Trigger(cut).KeyDown(CtrlA);

        _value.Should().BeEmpty();
    }

    [Fact]
    public async Task FailingScriptImport_DoesNotBreakFocusOrOpening()
    {
        var runtime = new ImportFailingJsRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderMultiSelect();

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
        var module = JSInterop.SetupModule(MODULE);
        module.SetupVoid("initializeCombobox", _ => true).SetException(new JSException("the script failed"));
        var cut = RenderMultiSelect();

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
    public async Task Focus_AttachesKeyHandlingOnce()
    {
        var module = JSInterop.SetupModule(MODULE);
        var cut = RenderMultiSelect();

        Trigger(cut).Focus();
        Trigger(cut).Blur();
        Trigger(cut).Focus();

        cut.WaitForAssertion(() => module.Invocations["initializeCombobox"].Should().HaveCount(1));

        await DisposeComponentsAsync();

        module.Invocations["disposeCombobox"].Should().HaveCount(1);
    }

    private IRenderedComponent<MaviMultiSelect<string, string>> RenderMultiSelect(
        Action<ComponentParameterCollectionBuilder<MaviMultiSelect<string, string>>>? configure = null,
        IEnumerable<string>? items = null) =>
        Render<MaviMultiSelect<string, string>>(p =>
        {
            p.Add(x => x.Id, ID)
                .Bind(x => x.Value, _value, v =>
                {
                    _value = v;
                    _changes.AddRange(v ?? []);
                })
                .Add(x => x.Items, items ?? Fruits);
            configure?.Invoke(p);
        });

    private static AngleSharp.Dom.IElement Trigger(IRenderedComponent<MaviMultiSelect<string, string>> cut) => cut.Find($"#{ID}");

    // The attributes that name an element, as name=value.
    private static IEnumerable<string> Naming(AngleSharp.Dom.IElement element) =>
        element.Attributes.Where(a => a.Name is "aria-label" or "aria-labelledby").Select(a => $"{a.Name}={a.Value}");

    private static string? ActiveDescendant(IRenderedComponent<MaviMultiSelect<string, string>> cut) =>
        Trigger(cut).GetAttribute("aria-activedescendant");
}
