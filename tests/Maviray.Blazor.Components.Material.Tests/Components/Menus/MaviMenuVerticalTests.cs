using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Maviray.Blazor.Components.Core.Constants;
using Maviray.Blazor.Components.Core.Interfaces;
using Maviray.Blazor.Components.Core.Services;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests.Components.Menus;

/// <summary>
///     The vertical menu is navigation: a <c>nav</c> with a list, links for items with an address, buttons for the
///     other items, and disclosure buttons for groups. The active item carries <c>aria-current="page"</c>.
/// </summary>
public class MaviMenuVerticalTests : ComponentTestBase
{
    private const string ID = "menu";
    private const int LIGHT_PAIRS = 34;
    private const int DARK_PAIRS = 28;

    public MaviMenuVerticalTests()
    {
        Services.AddScoped<ICircuitStateService, CircuitStateService>();
    }

    private static MenuItem[] Items() =>
    [
        new() { Title = "Home", Icon = "lni lni-home", NavigateTo = "/home" },
        new() { Title = "Reports", Icon = "lni lni-chart", NavigateTo = "/reports" },
        new() { Title = "Help", Icon = "lni lni-help" }
    ];

    private IRenderedComponent<MaviMenuVertical> RenderMenu(IEnumerable<IMenuItem> items, bool darkMode = false, string? id = ID) =>
        Render<MaviMenuVertical>(p =>
        {
            p.Add(m => m.PullMenuItems, () => Task.FromResult(items));
            p.Add(m => m.DarkMode, darkMode);
            if (id != null) p.Add(m => m.Id, id);
        });

    private static MenuItemGroup Group(string title, bool expanded = false, bool selected = false, params MenuItem[] children) =>
        new() { Title = title, Icon = "lni lni-folder", Expanded = expanded, Selected = selected, Items = [.. children] };

    private void GoTo(string uri) => Services.GetRequiredService<NavigationManager>().NavigateTo(uri);

    private static string? Current(IRenderedComponent<MaviMenuVertical> cut) =>
        cut.FindAll("[aria-current]").SingleOrDefault()?.TextContent.Trim();

    [Fact]
    public void Menu_IsNavigationList()
    {
        var cut = RenderMenu(Items());

        var nav = cut.Find("nav");
        nav.GetAttribute("aria-label").Should().Be("Main");
        nav.Id.Should().Be(ID);
        nav.QuerySelectorAll("> ul > li").Should().HaveCount(3);
        cut.FindAll("div[onclick], [role=button]").Should().BeEmpty();
    }

    // The library's base layer gives every ul and ol their bullets and a 20px indent back, for rich text. The menu's
    // lists are navigation, so they reset both.
    [Fact]
    public void Lists_ShowNoBulletsAndNoIndent()
    {
        var cut = RenderMenu([Group("Admin", expanded: true, children: new MenuItem { Title = "Users", NavigateTo = "/users" }), .. Items()]);

        var lists = cut.FindAll("ul");
        lists.Should().HaveCount(2, "the menu's list and the expanded group's");
        foreach (var list in lists)
            list.ClassList.Should().Contain(["list-none", "m-0", "p-0"]);

        var css = LibraryStylesheet.Minified();
        foreach (var className in new[] { "list-none", "m-0", "p-0" })
            css.Should().Contain(LibraryStylesheet.ClassSelector(className) + "{", className);
    }

    [Fact]
    public void AriaLabel_NamesTheNavigation()
    {
        var cut = Render<MaviMenuVertical>(p => p.Add(m => m.AriaLabel, "Admin"));

        cut.Find("nav").GetAttribute("aria-label").Should().Be("Admin");
    }

    [Fact]
    public void HrefItems_AreLinks()
    {
        var cut = RenderMenu(Items());

        var links = cut.FindAll("li > a");
        links.Select(a => a.GetAttribute("href")).Should().Equal("/home", "/reports");
        links.Select(a => a.TextContent.Trim()).Should().Equal("Home", "Reports");

        var button = cut.Find("li > button");
        button.GetAttribute("type").Should().Be("button");
        button.TextContent.Trim().Should().Be("Help");
    }

    [Fact]
    public void Items_UseNativeTabOrderOnly()
    {
        var cut = RenderMenu([.. Items(), Group("More", true, false, new MenuItem { Title = "Sub", NavigateTo = "/sub" })]);

        cut.FindAll("[tabindex]").Should().BeEmpty();
        cut.FindAll("[onkeydown]").Should().BeEmpty();
    }

    [Fact]
    public void ActiveItem_HasAriaCurrentPage()
    {
        var items = Items();
        items[1].Selected = true;

        var cut = RenderMenu(items);

        cut.FindAll("[aria-current]").Should().ContainSingle().Which.TextContent.Trim().Should().Be("Reports");
        cut.Find("[aria-current]").GetAttribute("aria-current").Should().Be("page");
        cut.Find("[aria-current] span.font-semibold").Should().NotBeNull("selection needs a cue besides color");
    }

    [Fact]
    public void WithoutSelectedItem_TheUrlMarksTheActiveLink()
    {
        GoTo("/reports");

        var cut = RenderMenu(Items());

        Current(cut).Should().Be("Reports");
        cut.Find("a[aria-current] span.font-semibold").Should().NotBeNull();
    }

    [Theory]
    [InlineData("/Reports/")]
    [InlineData("/reports?tab=2")]
    [InlineData("/reports#top")]
    [InlineData("/REPORTS/?a=1#b")]
    public void UrlMatch_IgnoresQueryFragmentSlashAndCase(string uri)
    {
        GoTo(uri);

        Current(RenderMenu(Items())).Should().Be("Reports");
    }

    [Fact]
    public void UrlMatch_NeedsTheWholePath()
    {
        GoTo("/reports/2024");

        Current(RenderMenu(Items())).Should().BeNull();
    }

    [Fact]
    public void SelectedItem_WinsOverTheUrl()
    {
        GoTo("/reports");
        var items = Items();
        items[0].Selected = true;

        Current(RenderMenu(items)).Should().Be("Home");
    }

    [Fact]
    public void Navigating_MovesTheCurrentMarker()
    {
        var cut = RenderMenu(Items());
        Current(cut).Should().BeNull();

        GoTo("/home");
        cut.WaitForAssertion(() => Current(cut).Should().Be("Home"));

        GoTo("/reports");
        cut.WaitForAssertion(() => Current(cut).Should().Be("Reports"));
    }

    private IRenderedComponent<MaviMenuVertical> RenderClickable(IEnumerable<IMenuItem> items, List<MenuItem> clicked) =>
        Render<MaviMenuVertical>(p => p
            .Add(m => m.PullMenuItems, () => Task.FromResult(items))
            .Add(m => m.ItemClicked, EventCallback.Factory.Create<MenuItem>(this, clicked.Add)));

    [Fact]
    public void ClickingLink_LeavesTheCurrentMarkerToTheUrl()
    {
        var cut = RenderClickable(Items(), []);

        cut.Find("li > a[href='/home']").Click();
        GoTo("/reports");
        cut.WaitForAssertion(() => Current(cut).Should().Be("Reports"));

        GoTo("/home");
        cut.WaitForAssertion(() => Current(cut).Should().Be("Home"));
    }

    [Fact]
    public void AppSelectedItem_StillWinsAfterNavigation()
    {
        var items = Items();
        items[0].Selected = true;
        var cut = RenderMenu(items);

        GoTo("/reports");

        cut.WaitForAssertion(() => Current(cut).Should().Be("Home"));
    }

    [Fact]
    public void ClickingButtonItem_StillMarksItActive()
    {
        var cut = RenderClickable(Items(), []);

        cut.Find("li > button").Click();

        cut.Find("li > button span.font-semibold").Should().NotBeNull();
    }

    [Fact]
    public void ClickingLink_RaisesItemClickedAndLeavesNavigationToTheAnchor()
    {
        var clicked = new List<MenuItem>();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = RenderClickable(Items(), clicked);
        var before = navigation.Uri;

        cut.Find("li > a[href='/home']").Click();

        clicked.Select(i => i.Title).Should().Equal("Home");
        navigation.Uri.Should().Be(before, "the browser follows the link, not the component");
    }

    // A link with RequireFullPageReload has target="_top": Blazor's router leaves it to the browser, which loads the
    // page, and Ctrl or a middle click still opens it in a new tab, which a prevented click and a forced NavigateTo
    // didn't allow.
    [Fact]
    public void ClickingFullReloadLink_LeavesItToTheBrowserAndRaisesItemClicked()
    {
        var clicked = new List<MenuItem>();
        var items = Items();
        items[1].RequireFullPageReload = true;
        var cut = RenderClickable(items, clicked);

        var link = cut.Find("li > a[href='/reports']");
        link.GetAttribute("target").Should().Be("_top");
        link.Attributes.Select(a => a.Name).Should().NotContain(name => name.Contains("preventdefault"), "the browser follows the click");
        cut.Find("li > a[href='/home']").HasAttribute("target").Should().BeFalse("the router follows an ordinary link");

        link.Click();

        clicked.Select(i => i.Title).Should().Equal("Reports");
        var history = ((Bunit.TestDoubles.BunitNavigationManager)Services.GetRequiredService<NavigationManager>()).History;
        history.Should().BeEmpty("the browser follows the link, not the component");
    }

    [Fact]
    public void Dispose_UnsubscribesFromLocationChanges()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = RenderMenu(Items());
        EventSubscriptions.Count(navigation, "_locationChanged").Should().Be(1);

        cut.Instance.Dispose();

        EventSubscriptions.Count(navigation, "_locationChanged").Should().Be(0);
    }

    [Fact]
    public void Groups_AreButtonsWithExpanded()
    {
        var group = Group("More", false, false, new MenuItem { Title = "Sub", NavigateTo = "/sub" });
        var cut = RenderMenu([group]);

        var button = cut.Find("li > button");
        button.GetAttribute("type").Should().Be("button");
        button.GetAttribute("aria-expanded").Should().Be("false");
        var controlled = button.GetAttribute("aria-controls");
        controlled.Should().Be($"{ID}-group-0");
        cut.FindAll("a").Should().BeEmpty();

        button.Click();

        cut.Find("li > button").GetAttribute("aria-expanded").Should().Be("true");
        var list = cut.Find($"ul[id='{controlled}']");
        list.QuerySelectorAll("> li > a").Should().ContainSingle().Which.GetAttribute("href").Should().Be("/sub");
    }

    [Fact]
    public void GroupIds_AreUniquePerMenu()
    {
        var first = RenderMenu([Group("A"), Group("B")], id: "one");
        var second = RenderMenu([Group("A")], id: "two");

        var ids = first.FindAll("li > button").Concat(second.FindAll("li > button")).Select(b => b.GetAttribute("aria-controls"));
        ids.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void GroupIds_DifferBetweenMenusWithoutAnExplicitId()
    {
        var first = RenderMenu([Group("A")], id: null);
        var second = RenderMenu([Group("A")], id: null);

        first.Find("li > button").GetAttribute("aria-controls")
            .Should().NotBe(second.Find("li > button").GetAttribute("aria-controls"));
    }

    [Fact]
    public void Icons_AreHiddenFromAssistiveTechnology()
    {
        var cut = RenderMenu(Items());

        cut.FindAll("i").Should().OnlyContain(i => i.GetAttribute("aria-hidden") == "true");
    }

    [Fact]
    public void ExpandedItems_ShowTheirTextAndTitle()
    {
        var cut = RenderMenu(Items());

        var link = cut.Find("li > a");
        link.GetAttribute("title").Should().Be("Home");
        link.QuerySelector(".sr-only").Should().BeNull();
        link.TextContent.Trim().Should().Be("Home");
    }

    [Fact]
    public void CollapsedItems_KeepTheirNames()
    {
        var cut = RenderMenu([.. Items(), Group("More")]);

        cut.InvokeAsync(() => Services.GetRequiredService<ICircuitStateService>().ReportClick(ElementConstants.Button.TOGGLE_SIDE_NAV_BAR));

        foreach (var control in cut.FindAll("li > a, li > button"))
        {
            var name = control.QuerySelector("span.sr-only");
            name.Should().NotBeNull();
            name!.TextContent.Should().Be(control.GetAttribute("title"));
        }

        cut.Find("li > a").GetAttribute("title").Should().Be("Home");
        cut.Find("li > a span.sr-only").TextContent.Should().Be("Home");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Markup_UsesRoleTokensOnly(bool darkMode)
    {
        var items = Items();
        items[0].Selected = true;
        items[0].BadgeText = "3";
        var cut = RenderMenu([.. items, Group("More", true, true, new MenuItem { Title = "Sub", NavigateTo = "/sub" })], darkMode);

        RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
        cut.Markup.Should().NotContain("outline-none").And.NotContain("ring-0");
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ItemText_ReachesFourPointFiveToOne(bool darkMode, bool selected)
    {
        var sub = new MenuItem { Title = "Sub", Icon = "x", NavigateTo = "/sub", Selected = selected, BadgeText = "3" };
        var items = new List<IMenuItem>
        {
            new MenuItem { Title = "Home", Icon = "x", NavigateTo = "/home", Selected = selected, BadgeText = "3" },
            new MenuItem { Title = "Help", Icon = "x" },
            Group("More", true, selected, sub)
        };
        var cut = RenderMenu(items, darkMode);
        var pageSurfaces = darkMode ? Array.Empty<string>() : new[] { "--color-white", "--theme-light-one" };

        var checkedPairs = 0;
        foreach (var element in cut.FindAll("nav *"))
        {
            var text = ColorClasses(element, "text-").SingleOrDefault();
            if (text == null) continue;

            foreach (var surface in Surfaces(element, pageSurfaces))
            {
                var ratio = ContrastRatio.Between(ThemeVariables.ResolveHex(text), ThemeVariables.ResolveHex(surface));
                ratio.Should().BeGreaterThanOrEqualTo(4.5, $"{text} on {surface} ({element.TagName} '{element.ClassName}')");
                checkedPairs++;
            }
        }

        checkedPairs.Should().Be(darkMode ? DARK_PAIRS : LIGHT_PAIRS, "a surface that is skipped must fail the test");
    }

    private static IEnumerable<string> ColorClasses(IElement element, string prefix)
    {
        foreach (var match in Regex.Matches(element.ClassName ?? "", $@"(?<![\w:-]){Regex.Escape(prefix)}\((--[\w-]+)\)").Cast<Match>())
            yield return match.Groups[1].Value;
    }

    /// <summary>The backgrounds a text color can sit on: the nearest resting one, plus every hover and active one on the way up.</summary>
    private static IEnumerable<string> Surfaces(IElement element, string[] pageSurfaces)
    {
        string? resting = null;
        var states = new List<string>();
        for (var current = element; current != null && current.TagName != "BODY"; current = current.ParentElement)
        {
            resting ??= ColorClasses(current, "bg-").FirstOrDefault();
            foreach (var state in new[] { "hover:bg-", "active:bg-" })
                states.AddRange(ColorClasses(current, state));
        }

        if (resting != null) return [resting, .. states];
        return [.. pageSurfaces, .. states];
    }
}
