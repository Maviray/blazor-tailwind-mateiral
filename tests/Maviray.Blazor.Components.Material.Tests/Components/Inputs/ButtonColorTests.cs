using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Buttons;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>The button family takes its colors from the role tokens (spec section 2).</summary>
public class ButtonColorTests : ComponentTestBase
{
    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    public static TheoryData<ThemeColorScheme, ElementVariant> SchemesAndVariants
    {
        get
        {
            var data = new TheoryData<ThemeColorScheme, ElementVariant>();
            foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
            {
                foreach (var variant in Enum.GetValues<ElementVariant>())
                {
                    data.Add(scheme, variant);
                }
            }

            return data;
        }
    }

    private IRenderedComponent<MaviButton> RenderButton(ThemeColorScheme scheme, ElementVariant variant) =>
        Render<MaviButton>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.Title, "Go"));

    private IRenderedComponent<MaviButtonGroup> RenderGroup(ThemeColorScheme scheme, ElementVariant variant) =>
        Render<MaviButtonGroup>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.Buttons, [new ButtonModel { Title = "One" }, new ButtonModel { Title = "Two" }]));

    private IRenderedComponent<MaviButtonIcon> RenderIcon(ThemeColorScheme scheme, ElementVariant variant) =>
        Render<MaviButtonIcon>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.Icon, "fa fa-star"));

    private IRenderedComponent<MaviLink> RenderLink(ThemeColorScheme scheme, ElementVariant variant) =>
        Render<MaviLink>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.Href, "/")
            .Add(x => x.Label, "Go"));

    [Theory]
    [MemberData(nameof(Schemes))]
    public void FilledButton_UsesFillAndOn(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var classes = RenderButton(scheme, ElementVariant.Filled).Find("button").ClassList;

        classes.Should().Contain([set.Fill, set.FillHover, set.OnFill]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void OutlinedButton_UsesRoleText(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var classes = RenderButton(scheme, ElementVariant.Outlined).Find("button").ClassList;

        classes.Should().Contain([set.Text, set.Border, set.TonalHover]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void TextButton_UsesRoleText(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var classes = RenderButton(scheme, ElementVariant.Text).Find("button").ClassList;

        classes.Should().Contain([set.Text, set.TonalHover]);
    }

    [Theory]
    [MemberData(nameof(SchemesAndVariants))]
    public void ButtonGroup_UsesRoleClasses(ThemeColorScheme scheme, ElementVariant variant)
    {
        var set = ThemeRoleClasses.For(scheme);

        var classes = RenderGroup(scheme, variant).Find("button").ClassList;

        switch (variant)
        {
            case ElementVariant.Filled:
                classes.Should().Contain([set.Fill, set.FillHover, set.OnFill]);
                break;
            case ElementVariant.Outlined:
                classes.Should().Contain([set.Text, set.Border, set.TonalHover]);
                break;
            default:
                classes.Should().Contain([set.Text, set.TonalHover]);
                break;
        }
    }

    [Theory]
    [MemberData(nameof(SchemesAndVariants))]
    public void ButtonIcon_UsesRoleClasses(ThemeColorScheme scheme, ElementVariant variant)
    {
        var set = ThemeRoleClasses.For(scheme);

        var classes = RenderIcon(scheme, variant).Find("button").ClassList;

        switch (variant)
        {
            case ElementVariant.Filled:
                classes.Should().Contain([set.Fill, set.FillHover, set.OnFill]);
                break;
            case ElementVariant.Outlined:
                classes.Should().Contain([set.Text, set.Border, set.TonalHover]);
                break;
            default:
                classes.Should().Contain([set.Text, set.TonalHover]);
                break;
        }
    }

    [Theory]
    [MemberData(nameof(SchemesAndVariants))]
    public void Link_UsesRoleText(ThemeColorScheme scheme, ElementVariant variant)
    {
        var set = ThemeRoleClasses.For(scheme);

        var classes = RenderLink(scheme, variant).Find("a").ClassList;

        classes.Should().Contain(set.Text);
    }

    [Theory]
    [MemberData(nameof(SchemesAndVariants))]
    public void ButtonFamily_UsesRoleTokensOnly(ThemeColorScheme scheme, ElementVariant variant)
    {
        RoleShadeGuard.ShouldUseRoleTokensOnly(RenderButton(scheme, variant).Markup);
        RoleShadeGuard.ShouldUseRoleTokensOnly(RenderGroup(scheme, variant).Markup);
        RoleShadeGuard.ShouldUseRoleTokensOnly(RenderIcon(scheme, variant).Markup);
        RoleShadeGuard.ShouldUseRoleTokensOnly(RenderLink(scheme, variant).Markup);
    }

    [Fact]
    public void ButtonRecipes_UseRoleTokens()
    {
        Tailwind.Theme.Button.BUTTON_FILLED_PRIMARY.Should().Contain("bg-(--theme-primary-fill)").And.Contain("text-(--theme-on-primary)");
        Tailwind.Theme.Button.BUTTON_FILLED_WARNING.Should().Contain("text-(--theme-on-warning)");
    }

    // MaviButton has twelve roles, so the public recipes have a filled, outlined and text recipe for each.
    [Theory]
    [MemberData(nameof(Schemes))]
    public void ButtonRecipes_CoverEveryRole_WithItsRoleTokens(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        Recipe("FILLED", set).Should().Contain([set.Fill, set.FillHover, set.OnFill]);
        Recipe("OUTLINED", set).Should().Contain([set.Border, set.Text, set.TonalHover]);
        Recipe("TEXT", set).Should().Contain([set.Text, set.TonalHover]);

        var css = LibraryStylesheet.Minified();
        foreach (var className in new[] { "FILLED", "OUTLINED", "TEXT" }.SelectMany(variant => Recipe(variant, set)))
        {
            css.Should().Contain(LibraryStylesheet.ClassSelector(className), className);
        }
    }

    private static string[] Recipe(string variant, ThemeRoleClassSet set)
    {
        var name = $"BUTTON_{variant}_{set.RoleName.ToUpperInvariant()}";
        var field = typeof(Tailwind.Theme.Button).GetField(name);
        field.Should().NotBeNull($"Tailwind.Theme.Button should have {name}");

        return ((string)field!.GetRawConstantValue()!).Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
