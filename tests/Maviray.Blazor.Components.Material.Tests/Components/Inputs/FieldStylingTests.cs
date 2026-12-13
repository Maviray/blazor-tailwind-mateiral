using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The floating label and focus colors come from CSS (Tailwind peer variants and per-theme custom
///     properties), so focusing a text field needs no server round-trip. States only the server knows
///     (disabled, readonly, errors, an open list) still set the classes directly.
/// </summary>
public class FieldStylingTests : ComponentTestBase
{
    public FieldStylingTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("string")]
    [InlineData("nullable-string")]
    [InlineData("textarea")]
    public void TextInputs_DoNotRoundTripOnFocus(string kind)
    {
        var field = kind switch
        {
            "string" => RenderString().Find("input"),
            "nullable-string" => Render<MaviInputString>(p => p.Bind(x => x.Value, (string?)null, _ => { }).Add(x => x.ConvertEmptyToNull, true)).Find("input"),
            _ => Render<MaviTextArea>(p => p.Bind(x => x.Value, string.Empty, _ => { })).Find("textarea")
        };

        var focusing = () => field.Focus();

        focusing.Should().Throw<MissingEventHandlerException>();
    }

    [Theory]
    [InlineData("string")]
    [InlineData("number")]
    public void Label_FloatsThroughCss(string kind)
    {
        IRenderedComponent<IComponent> cut = kind == "string"
            ? RenderString(p => p.Add(x => x.Label, "Name"))
            : Render<MaviInputNumber<int>>(p => p.Bind(x => x.Value, 0, _ => { }).Add(x => x.Label, "Count"));

        var input = cut.Find("input");
        input.ClassList.Should().Contain("peer");
        input.GetAttribute("placeholder").Should().Be(" ");
        cut.Find("label").ClassList.Should().Contain(["peer-focus:top-[4px]", "peer-not-placeholder-shown:top-[4px]"]);
    }

    [Fact]
    public void DisabledLabel_AlwaysFloats()
    {
        var cut = RenderString(p => p.Add(x => x.Label, "Name").Add(x => x.Disabled, true));

        // A disabled label floats at the same place as a focused one: it no longer draws its own outlined box.
        var label = cut.Find("label");
        label.ClassList.Should().Contain("top-[4px]");
        label.ClassList.Should().NotContain("peer-focus:top-[4px]");
        label.ClassList.Should().NotContain("border");
    }

    [Fact]
    public void ReadonlyField_StillShowsFocus()
    {
        // A read-only field can be focused with the keyboard; it must still look focused (WCAG 2.4.7).
        var cut = RenderString(p => p
            .Add(x => x.Label, "Name")
            .Add(x => x.Readonly, true)
            .Add(x => x.StartIcon, "lni lni-user"));

        // The outline carries no gray fill any more, so there is no fill to drop on focus.
        cut.Find("label").ClassList.Should().Contain("peer-focus:text-(--mavi-field-text-focus)");
        cut.Find("fieldset").ClassList.Should().Contain(
            ["peer-focus:border-2", "peer-focus:border-(--mavi-field-border-focus)"]);
        cut.Find("fieldset").GetAttribute("class").Should().NotContain("bg-");
        cut.Find("i.lni-user").ParentElement!.ClassList.Should().Contain("peer-focus:text-(--mavi-field-text-focus)");
    }

    [Fact]
    public async Task ErrorColor_IsNotOverriddenByFocus()
    {
        var model = new Model();
        var cut = Render<MaviInputString>(p => p
            .AddCascadingValue(new EditContext(model))
            .Add(x => x.Value, model.Name)
            .Add(x => x.ValueExpression, () => model.Name)
            .Add(x => x.Label, "Name"));

        await cut.InvokeAsync(() => cut.Instance.SetError("Required"));

        var label = cut.Find("label");
        label.ClassList.Should().Contain("text-(--theme-alert-text)");
        label.ClassList.Should().NotContain("peer-focus:text-(--mavi-field-text-focus)");
    }

    [Fact]
    public void OpenDropdown_FloatsLabelWithoutValue()
    {
        string? value = null;
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"])
            .Add(x => x.Label, "Fruit"));

        cut.Find("[role=combobox]").Click();

        cut.Find("label").ClassList.Should().Contain("top-[4px]");
    }

    [Fact]
    public void DropdownLabel_DoesNotUseThePlaceholderRule()
    {
        // The trigger is a div, which never matches :placeholder-shown, so that rule would float the label for good.
        string? value = null;
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"])
            .Add(x => x.Label, "Fruit"));

        cut.Find("label").GetAttribute("class").Should().NotContain("placeholder-shown");
        cut.Find("label").ClassList.Should().NotContain("top-[4px]", "an empty, closed dropdown shows its label in the field");

        value = "apple";
        cut.Render(p => p.Add(x => x.Value, value));

        cut.Find("label").ClassList.Should().Contain("top-[4px]", "a value floats the label");
    }

    [Fact]
    public void MultiSelectLabel_DoesNotUseThePlaceholderRule()
    {
        List<string>? value = [];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"])
            .Add(x => x.Label, "Fruit"));

        cut.Find("label").GetAttribute("class").Should().NotContain("placeholder-shown");
    }

    [Fact]
    public void DisabledMultiSelect_FocusAndClick_ShowNoActiveState()
    {
        // MultiSelect keeps its own focus handler, so this proves the base never draws the active look while disabled.
        List<string>? value = [];
        var cut = Render<MaviMultiSelect<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"])
            .Add(x => x.Label, "Fruit")
            .Add(x => x.Disabled, true));

        cut.Find("[role=combobox]").Focus();
        cut.Find("[role=combobox]").Click();

        cut.Find("fieldset").ClassList.Should().Contain("border-(--theme-default-three)")
            .And.NotContain(["!border-2", "border-(--mavi-field-border-focus)"]);
        cut.Find("label").ClassList.Should().Contain("text-(--theme-default-six)")
            .And.NotContain("text-(--mavi-field-text-focus)");
        cut.Find("[role=combobox]").GetAttribute("aria-expanded").Should().Be("false");
        cut.FindAll("[role=listbox]").Should().BeEmpty();
    }

    [Theory]
    [InlineData(ThemeColorScheme.Success, "--mavi-field-text-focus:var(--theme-success-text)")]
    [InlineData(ThemeColorScheme.Light, "--mavi-field-border-focus:var(--theme-light-text)")]
    public void ThemeColors_AreCssVariables(ThemeColorScheme scheme, string expectedDeclaration)
    {
        var cut = RenderString(p => p.Add(x => x.ThemeColorScheme, scheme));

        cut.Find("input").ParentElement!.GetAttribute("style").Should().Contain(expectedDeclaration);
    }

    private IRenderedComponent<MaviInputString> RenderString(Action<ComponentParameterCollectionBuilder<MaviInputString>>? configure = null) =>
        Render<MaviInputString>(p =>
        {
            p.Bind(x => x.Value, string.Empty, _ => { });
            configure?.Invoke(p);
        });

    private sealed class Model
    {
        public string Name { get; } = string.Empty;
    }
}
