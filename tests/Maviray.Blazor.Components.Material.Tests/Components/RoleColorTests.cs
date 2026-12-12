using System.Text.RegularExpressions;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Interfaces;
using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Material.Components.DataDisplay;
using Maviray.Blazor.Components.Material.Components.Display;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Components.Surfaces;
using Maviray.Blazor.Components.Material.Components.Tabs;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Extensions;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Toastr = Maviray.Blazor.Components.Material.Components.DataDisplay.MaviToastr.MaviToastr;

namespace Maviray.Blazor.Components.Material.Tests.Components;

/// <summary>Feedback, data-display, surface, tab and menu-count colors come from the role tokens (spec section 2).</summary>
public class RoleColorTests : ComponentTestBase
{
    public RoleColorTests()
    {
        Services.AddScoped<ICircuitStateService, CircuitStateService>();
    }

    public static TheoryData<ThemeColorScheme> Schemes => new(Enum.GetValues<ThemeColorScheme>());

    private IRenderedComponent<Toastr> RenderToast(ThemeColorScheme scheme, ElementVariant variant) =>
        Render<Toastr>(p => p.Add(x => x.Notifications,
        [
            new MaviToastNotification("t1", "Saved", "All good", scheme, variant, Duration: TimeSpan.FromSeconds(5))
        ]));

    private IRenderedComponent<MaviAlert> RenderAlert(ThemeColorScheme scheme, ElementVariant variant)
    {
        var cut = Render<MaviAlert>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.Dismissible, true));
        cut.InvokeAsync(() => cut.Instance.Display("Heads up", "Something happened"));

        return cut;
    }

    private IRenderedComponent<MaviChip> RenderChip(ThemeColorScheme scheme, ElementVariant variant) =>
        Render<MaviChip>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.ElementVariant, variant)
            .Add(x => x.Text, "Chip"));

    private IRenderedComponent<MaviTabNavBar> RenderTabs(ThemeColorScheme scheme) =>
        Render<MaviTabNavBar>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.InitialActiveTabId, "tab-a")
            .Add(x => x.ChildContent, builder =>
            {
                builder.OpenComponent<MaviTab>(0);
                builder.AddAttribute(1, nameof(MaviTab.Id), "tab-a");
                builder.AddAttribute(2, nameof(MaviTab.Title), "A");
                builder.CloseComponent();
                builder.OpenComponent<MaviTab>(3);
                builder.AddAttribute(4, nameof(MaviTab.Id), "tab-b");
                builder.AddAttribute(5, nameof(MaviTab.Title), "B");
                builder.CloseComponent();
            }));

    private IRenderedComponent<MaviMenuVertical> RenderMenu(ThemeColorScheme scheme, bool darkMode)
    {
        var item = new MenuItem { Title = "Inbox", Icon = "fa fa-inbox", BadgeText = "3", BadgeColor = scheme };

        return Render<MaviMenuVertical>(p => p
            .Add(m => m.DarkMode, darkMode)
            .Add(m => m.PullMenuItems, () => Task.FromResult<IEnumerable<IMenuItem>>([item])));
    }

    private static AngleSharp.Dom.IElement MenuPill(IRenderedComponent<MaviMenuVertical> cut) =>
        cut.FindAll("nav span").Single(d => d.TextContent == "3" && d.ChildElementCount == 0);

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Toast_Filled_UsesFillAndOn(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var toast = RenderToast(scheme, ElementVariant.Filled).Find("[data-toast-id='t1']");

        toast.ClassList.Should().Contain([set.Fill, set.OnFill]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Toast_Outlined_UsesRoleText(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var toast = RenderToast(scheme, ElementVariant.Outlined).Find("[data-toast-id='t1']");

        toast.ClassList.Should().Contain([set.Text, set.Border]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Alert_Filled_UsesFillAndOn(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var alert = RenderAlert(scheme, ElementVariant.Filled).Find("[role=alert]");

        alert.ClassList.Should().Contain([set.Fill, set.OnFill]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Alert_Outlined_UsesRoleText(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var alert = RenderAlert(scheme, ElementVariant.Outlined).Find("[role=alert]");

        alert.ClassList.Should().Contain([set.Text, set.Border]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Chip_Filled_UsesFillAndOn(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var chip = RenderChip(scheme, ElementVariant.Filled).Find("div");

        chip.ClassList.Should().Contain([set.Fill, set.OnFill]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Chip_Outlined_UsesRoleText(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var chip = RenderChip(scheme, ElementVariant.Outlined).Find("div");

        chip.ClassList.Should().Contain([set.Text, set.Border]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void BadgePill_UsesFillAndOn(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var cut = Render<MaviBadge>(p => p
            .Add(x => x.Text, "3")
            .Add(x => x.ThemeColorScheme, scheme));

        cut.Find("span > span").ClassList.Should().Contain([set.Fill, set.OnFill]);
    }

    [Fact]
    public void Badge_WithoutTitle_RendersNoEmptyScreenReaderSpan()
    {
        var cut = Render<MaviBadge>(p => p.Add(x => x.Text, "3"));

        cut.FindAll(".sr-only").Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void SelectedTab_UsesRoleText(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        var cut = RenderTabs(scheme);

        cut.FindAll("[role=tab]")[0].ClassList.Should().Contain([set.Text, set.Border]);
        cut.FindAll("[role=tab]")[1].ClassList.Should().NotContain(set.Text);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void TabBar_Scrolls(ThemeColorScheme scheme)
    {
        var cut = RenderTabs(scheme);

        cut.Find("div").ClassList.Should().Contain("overflow-x-auto");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void MenuCountPill_UsesTonalPair(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        MenuPill(RenderMenu(scheme, darkMode: false)).ClassList.Should().Contain([set.Tonal, set.OnTonal]);
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void DarkMenuCountPill_UsesFillPair(ThemeColorScheme scheme)
    {
        var set = ThemeRoleClasses.For(scheme);

        MenuPill(RenderMenu(scheme, darkMode: true)).ClassList.Should().Contain([set.Fill, set.OnFill]);
    }

    [Fact]
    public void BadgeRecipes_UseTonalAndFillPairs()
    {
        foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
        {
            var role = scheme.ToString().ToLowerInvariant();
            var plain = BadgeRecipe(role, dark: false);
            var dark = BadgeRecipe(role, dark: true);

            plain.Should().Contain($"bg-(--theme-{role}-tonal)").And.Contain($"text-(--theme-on-{role}-tonal)");
            dark.Should().Contain($"bg-(--theme-{role}-fill)").And.Contain($"text-(--theme-on-{role})");
        }
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void GetBadgeCss_MapsEveryScheme(ThemeColorScheme scheme)
    {
        var role = scheme.ToString().ToLowerInvariant();

        var css = scheme.GetBadgeCss();

        css.Should().Contain($"bg-(--theme-{role}-tonal)").And.Contain($"text-(--theme-on-{role}-tonal)");
    }

    [Theory]
    [MemberData(nameof(Schemes))]
    public void Components_UseRoleTokensOnly(ThemeColorScheme scheme)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        foreach (var variant in Enum.GetValues<ElementVariant>())
        {
            RoleShadeGuard.ShouldUseRoleTokensOnly(RenderToast(scheme, variant).Markup);
            RoleShadeGuard.ShouldUseRoleTokensOnly(RenderAlert(scheme, variant).Markup);
            RoleShadeGuard.ShouldUseRoleTokensOnly(RenderChip(scheme, variant).Markup);
            RoleShadeGuard.ShouldUseRoleTokensOnly(Render<MaviCard>(p => p
                .Add(x => x.ThemeColorScheme, scheme)
                .Add(x => x.ElementVariant, variant)
                .Add(x => x.Title, "Card")).Markup);
        }

        RoleShadeGuard.ShouldUseRoleTokensOnly(Render<MaviPanel>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.Title, "Panel")).Markup);
        RoleShadeGuard.ShouldUseRoleTokensOnly(Render<MaviAccordion>(p => p
            .Add(x => x.ColorScheme, scheme)
            .Add(x => x.ChildContent, builder =>
            {
                builder.OpenComponent<MaviAccordionItem>(0);
                builder.AddAttribute(1, nameof(MaviAccordionItem.Title), "Item");
                builder.CloseComponent();
            })).Markup);
        RoleShadeGuard.ShouldUseRoleTokensOnly(RenderTabs(scheme).Markup);
        RoleShadeGuard.ShouldUseRoleTokensOnly(RenderMenu(scheme, darkMode: false).Markup);
        RoleShadeGuard.ShouldUseRoleTokensOnly(Render<MaviBadge>(p => p
            .Add(x => x.Text, "3")
            .Add(x => x.ThemeColorScheme, scheme)).Markup);

        var dialog = Render<MaviDialog>();
        dialog.InvokeAsync(() => dialog.Instance.Display(new MaviDialogBaseParameters { Title = "Dialog", ThemeColorScheme = scheme }));

        RoleShadeGuard.ShouldUseRoleTokensOnly(dialog.Markup);
    }

    // Black and white come from the theme's --color-black and --color-white, as in bg-(--color-black)/10, never from
    // Tailwind's stock palette. The toast's progress track, the card's title band, the accordion's chevron hover and
    // the alert's dismiss hover each used one.
    [Theory]
    [MemberData(nameof(Schemes))]
    public void SurfacesAndFeedback_UseNoStockWhiteOrBlack(ThemeColorScheme scheme)
    {
        var markups = new List<string>();

        foreach (var variant in Enum.GetValues<ElementVariant>())
        {
            markups.Add(RenderToast(scheme, variant).Markup);
            markups.Add(RenderAlert(scheme, variant).Markup);
            markups.Add(Render<MaviCard>(p => p
                .Add(x => x.ThemeColorScheme, scheme)
                .Add(x => x.ElementVariant, variant)
                .Add(x => x.Title, "Card")).Markup);
        }

        markups.Add(Render<MaviPanel>(p => p
            .Add(x => x.ThemeColorScheme, scheme)
            .Add(x => x.Title, "Panel")).Markup);
        markups.Add(Render<MaviAccordion>(p => p
            .Add(x => x.ColorScheme, scheme)
            .Add(x => x.ChildContent, builder =>
            {
                builder.OpenComponent<MaviAccordionItem>(0);
                builder.AddAttribute(1, nameof(MaviAccordionItem.Title), "Item");
                builder.CloseComponent();
            })).Markup);

        foreach (var markup in markups)
        {
            markup.Should().NotMatchRegex(@"\b(bg|text|border)-(white|black)\b");
        }
    }

    private static string BadgeRecipe(string role, bool dark)
    {
        var name = role.ToUpperInvariant() + (dark ? "_DARK" : string.Empty);
        var field = typeof(Tailwind.Theme.Badge).GetField(name);
        field.Should().NotBeNull($"Tailwind.Theme.Badge.{name} must exist");

        return (string)field!.GetRawConstantValue()!;
    }
}
