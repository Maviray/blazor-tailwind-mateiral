using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Theme;

public class StylesheetTests
{
    private const string FOCUS_OUTLINE = "outline:2px solid var(--mavi-focus-color,var(--mavi-focus-default))";

    [Fact]
    public void FocusVisible_DrawsTwoPixelOutline()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain(":focus-visible");
        css.Should().Contain(FOCUS_OUTLINE);
        css.Should().Contain("outline-offset:2px");
    }

    // Tailwind puts utilities in a later layer than base, so a component's or an app's utility, such as outline-none
    // on a field-shell input, overrides the rule. An unlayered rule would beat every layered one: the field would draw
    // the outline beside its own border, and no app could restyle or remove it.
    [Fact]
    public void FocusVisible_IsInTheBaseLayer()
    {
        var rules = LibraryStylesheet.RulesDeclaring(FOCUS_OUTLINE);

        rules.Should().Contain(rule => rule.Selector == ":focus:focus-visible");
        rules.Should().AllSatisfy(rule => rule.AtRules.Should().Equal(["@layer base"], $"{rule.Selector} must not outrank the utilities"));
    }

    // An app's own Tailwind build is linked after the library stylesheet, so its utilities win, and its preflight
    // carries Firefox's ":-moz-focusring:where(:not(iframe)){outline:auto}" (0,1,0) into the same base layer. The
    // global rule's extra :focus (0,2,0) outranks it whatever the link order, so Firefox draws the library outline,
    // not its native ring.
    [Fact]
    public void FocusVisible_OutranksTheFirefoxPreflightRule_WhateverTheLinkOrder()
    {
        LibraryStylesheet.RulesDeclaring("outline:auto").Should().Contain(
            rule => rule.Selector == ":-moz-focusring:where(:not(iframe))" && rule.AtRules.SequenceEqual(new[] { "@layer base" }),
            "this is the preflight rule it must outrank");

        LibraryStylesheet.RulesDeclaring(FOCUS_OUTLINE).Should().Contain(rule => rule.Selector == ":focus:focus-visible")
            .And.NotContain(rule => rule.Selector == ":focus-visible", "a lone :focus-visible ties with the preflight rule, and the later stylesheet wins");
    }

    // @tailwindcss/forms gives a focused input, select or textarea a transparent outline and a ring of its own, with
    // ":is(input…,textarea,select):focus" (0,1,1), later in the same layer. A field outside the field shell, such as a
    // table filter, gets the library's outline instead, and only that: the extra :focus (0,2,1) outranks the plugin,
    // and the plugin's ring is cleared.
    [Fact]
    public void FocusVisible_OnFormFields_OutranksTheFormsPlugin_AndClearsItsRing()
    {
        var rule = LibraryStylesheet.RulesDeclaring(FOCUS_OUTLINE).Should().ContainSingle(r => r.Selector != ":focus:focus-visible").Subject;

        rule.Selector.Should().Be(":is(input,select,textarea):focus:focus-visible");
        rule.Declarations.Should().Contain("--tw-ring-offset-shadow:0 0 #0000").And.Contain("--tw-ring-shadow:0 0 #0000");
        LibraryStylesheet.RulesDeclaring("outline:2px solid #0000").Should().Contain(
            r => r.Selector.StartsWith(":is(input:where([type=text])") && r.Selector.EndsWith(",textarea,select):focus"),
            "this is the plugin rule it must outrank");
    }

    [Fact]
    public void FocusDefault_IsPrimaryTen_AndTheGlobalRuleFallsBackToIt()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain("--mavi-focus-default:var(--theme-primary-ten)");
        css.Should().Contain("var(--mavi-focus-color,var(--mavi-focus-default))");
    }

    [Fact]
    public void ReducedMotion_StopsNonEssentialAnimation()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain("prefers-reduced-motion:reduce");
        css.Should().Contain("[data-mavi-motion=essential]");
    }

    // Blazor's own ValidationMessage renders class="validation-message"; it takes the alert text token, as the fields'
    // error text does.
    [Fact]
    public void ValidationMessage_UsesTheAlertTextToken()
    {
        var rule = LibraryStylesheet.RulesDeclaring("color:").Should().ContainSingle(r => r.Selector == ".validation-message").Subject;

        rule.Declarations.Should().Contain("color:var(--theme-alert-text)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(rule.Declarations);
    }

    [Fact]
    public void OpenDialog_LocksBodyScroll()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain("body:has(dialog[open])");
        css.Should().Contain("body:has(dialog[open]){overflow:hidden}");
    }

    [Theory]
    [InlineData("backdrop:bg-(--color-black)/30")]
    [InlineData("backdrop:bg-(--color-white)/70")]
    [InlineData("backdrop:bg-transparent")]
    public void DialogBackdropClasses_AreGenerated(string className) =>
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector(className) + "::backdrop");

    [Fact]
    public void FontUi_IsInter() => LibraryStylesheet.Theme().Should().Contain("--font-ui: \"Inter\"");

    [Fact]
    public void RoleClasses_AreGenerated()
    {
        var css = LibraryStylesheet.Minified();

        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var classes = ThemeRoleClasses.For(scheme);
            var values = new[]
            {
                classes.Fill, classes.FillBorder, classes.FillHover, classes.OnFill, classes.MarkBg, classes.MarkText, classes.Text,
                classes.Stroke, classes.TextBg,
                classes.Border, classes.Tonal, classes.TonalBorder, classes.TonalDivide, classes.TonalHover, classes.OnTonal
            };
            foreach (var value in values)
                css.Should().Contain(LibraryStylesheet.ClassSelector(value), $"{scheme} uses {value}");
        }
    }

    [Fact]
    public void RoleTokens_AreDefinedInStylesheet()
    {
        var css = LibraryStylesheet.Minified();

        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var role = scheme.ToString().ToLowerInvariant();
            var tokens = new[]
            {
                $"--theme-{role}-fill:", $"--theme-{role}-fill-hover:", $"--theme-on-{role}:",
                $"--theme-{role}-text:", $"--theme-{role}-tonal:", $"--theme-on-{role}-tonal:"
            };
            foreach (var token in tokens)
                css.Should().Contain(token);
        }
    }

    [Fact]
    public void BuiltCss_HasNoDeadAnimations()
    {
        var css = LibraryStylesheet.Minified();

        foreach (var removed in new[] { "--animate-mavi-swing-rotate", "--font-lato" })
            css.Should().NotContain(removed);

        css.Should().Contain("mavi-skeleton-wave");
    }

    [Theory]
    [InlineData("mavi-spinner-pulse")]
    [InlineData("mavi-loader-equalizer")]
    [InlineData("mavi-loader-grid")]
    [InlineData("mavi-spinner-start-rotate")]
    [InlineData("mavi-spinner-roller")]
    [InlineData("mavi-swing-rotate")]
    public void BuiltCss_HasTheSpinnerKeyframes(string keyframes) =>
        LibraryStylesheet.Minified().Should().Contain($"@keyframes {keyframes}{{");
}
