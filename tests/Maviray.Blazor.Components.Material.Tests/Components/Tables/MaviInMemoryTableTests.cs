using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Tables;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Web;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

public class MaviInMemoryTableTests : ComponentTestBase
{
    private const string MENU_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviMenuJsInterop.js";

    public MaviInMemoryTableTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void NewParametersFromParent_AreRendered()
    {
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, LoadEmptyAsync)
            .Add(x => x.NoDataContent, "<p>Loading soon</p>"));
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Loading soon"));

        cut.Render(p => p.Add(x => x.NoDataContent, "<p>Nothing here yet</p>"));

        cut.Markup.Should().Contain("Nothing here yet");
    }

    [Fact]
    public void RowContextMenu_RendersItemsOnlyWhenOpen()
    {
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource([new Item { Name = "Report" }]))));

        DeleteButtons(cut).Should().BeEmpty();

        cut.Find("tbody [data-context-menu-id] > button").Click();

        DeleteButtons(cut).Should().HaveCount(1);
    }

    [Fact]
    public void RowMenu_IsMenuButton()
    {
        var cut = RenderPagedTable();

        var trigger = RowMenuTrigger(cut, 0);
        var popupId = trigger.ParentElement!.GetAttribute("data-context-menu-id");
        trigger.GetAttribute("type").Should().Be("button");
        trigger.GetAttribute("aria-haspopup").Should().Be("menu");
        trigger.GetAttribute("aria-expanded").Should().Be("false");
        trigger.GetAttribute("aria-controls").Should().Be($"{popupId}-menu");
        trigger.GetAttribute("aria-label").Should().Be("Actions");

        trigger.Click();

        RowMenuTrigger(cut, 0).GetAttribute("aria-expanded").Should().Be("true");
        var menu = cut.Find($"#{popupId}-menu");
        menu.GetAttribute("role").Should().Be("menu");
        menu.Children.Select(item => (item.GetAttribute("role"), item.TextContent.Trim()))
            .Should().Equal(("menuitem", "Delete"), ("menuitem", "Archive"));
        menu.Children[1].GetAttribute("aria-disabled").Should().Be("true");
    }

    [Fact]
    public void RowMenu_AnchorsToTrigger()
    {
        var cut = RenderPagedTable();

        RowMenuTrigger(cut, 0).Click();
        var firstRowMenu = cut.Find("tbody [role=menu]");
        firstRowMenu.ClassList.Should().Contain(["absolute", "right-0", "top-full"]);
        firstRowMenu.HasAttribute("style").Should().BeFalse("the menu is placed by its button, not by the mouse");
        RowMenuTrigger(cut, 0).Click();

        RowMenuTrigger(cut, 9).Click();
        var lastRowMenu = cut.Find("tbody [role=menu]");
        lastRowMenu.ClassList.Should().Contain(["absolute", "right-0", "bottom-full"], "the last rows open their menu upwards");
        lastRowMenu.ClassList.Should().NotContain("top-full");
        lastRowMenu.HasAttribute("style").Should().BeFalse();
    }

    // The table's wrapper hides what overflows it, so the menu script places the open menu from its button, where
    // nothing clips it, even on a table of one row.
    [Fact]
    public void RowMenu_OnAOneRowTable_IsPlacedByTheMenuScript()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource([new Item { Name = "Report" }]))));

        RowMenuTrigger(cut, 0).Click();

        cut.WaitForAssertion(() => module.Invocations["placeMenu"].Should().ContainSingle());
        module.Invocations["placeMenu"][0].Arguments[1].Should().Be("right", "a row's menu lines up with its button's right edge");
    }

    [Fact]
    public void RowMenu_EscapeReturnsFocus()
    {
        var cut = RenderPagedTable();
        var references = ElementReferenceNames.Track(cut);

        RowMenuTrigger(cut, 0).KeyDown(Key.Down);
        references.LastFocused(JSInterop).Should().Be("Delete");

        cut.FindAll("tbody [role=menuitem]").Single(item => item.TextContent.Trim() == "Delete").KeyDown(Key.Escape);

        cut.FindAll("tbody [role=menu]").Should().BeEmpty();
        references.LastFocused(JSInterop).Should().Be(RowMenuTrigger(cut, 0).Id);
    }

    [Fact]
    public void RowMenu_ChosenItemRaisesRowContextMenuClick()
    {
        MaviTableRowContextMenuItem? chosen = null;
        var cut = RenderPagedTable(p => p.Add(x => x.OnRowContextMenuClick, item => chosen = item));

        RowMenuTrigger(cut, 1).Click();
        cut.FindAll("tbody [role=menuitem]").Single(item => item.TextContent.Trim() == "Archive").Click();
        chosen.Should().BeNull("a disabled item does nothing");

        cut.FindAll("tbody [role=menuitem]").Single(item => item.TextContent.Trim() == "Delete").Click();

        chosen.Should().NotBeNull();
        chosen!.Key.Should().Be("delete");
        cut.FindAll("tbody [role=menu]").Should().BeEmpty();
    }

    [Fact]
    public void MainMenu_IsMenuButton_AndChosenItemRaisesMainContextMenuClick()
    {
        MaviTableContextMenuItem? chosen = null;
        var cut = RenderPagedTable(p => p
            .Add(x => x.ConstructContextMenu, () => Task.FromResult<IEnumerable<MaviTableContextMenuItem>>(
            [
                new MaviTableContextMenuItem { Id = "export", Title = "Export" },
                new MaviTableContextMenuItem { Id = "import", Title = "Import", Disabled = true }
            ]))
            .Add(x => x.OnMainContextMenuClick, item => chosen = item));

        var trigger = cut.Find($"thead #{cut.Instance.ContextMenuId}-button");
        trigger.GetAttribute("aria-haspopup").Should().Be("menu");

        trigger.KeyDown(Key.Up);

        var menu = cut.Find($"#{cut.Instance.ContextMenuId}-menu");
        menu.GetAttribute("role").Should().Be("menu");
        menu.ClassList.Should().Contain(["absolute", "right-0", "top-full"]);
        menu.Children[1].GetAttribute("aria-disabled").Should().Be("true");

        menu.Children[0].Click();

        chosen.Should().NotBeNull();
        chosen!.Id.Should().Be("export");
        cut.FindAll($"#{cut.Instance.ContextMenuId}-menu").Should().BeEmpty();
    }

    [Fact]
    public void Pagination_IsNamedButtons()
    {
        var cut = RenderPagedTable();

        PaginationLabels(cut).Should().Equal("First page", "Previous page", "Next page", "Last page");
    }

    [Fact]
    public void Pagination_DisabledAtEnds()
    {
        var cut = RenderPagedTable();

        PaginationButton(cut, "First page").HasAttribute("disabled").Should().BeTrue();
        PaginationButton(cut, "Previous page").HasAttribute("disabled").Should().BeTrue();
        PaginationButton(cut, "Next page").HasAttribute("disabled").Should().BeFalse();
        PaginationButton(cut, "Last page").HasAttribute("disabled").Should().BeFalse();

        PaginationButton(cut, "Last page").Click();

        PaginationButton(cut, "First page").HasAttribute("disabled").Should().BeFalse();
        PaginationButton(cut, "Previous page").HasAttribute("disabled").Should().BeFalse();
        PaginationButton(cut, "Next page").HasAttribute("disabled").Should().BeTrue();
        PaginationButton(cut, "Last page").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void SortableHeader_HasAriaSort()
    {
        var cut = RenderPagedTable();

        cut.Find("thead th[aria-sort]").GetAttribute("aria-sort").Should().Be("none");

        cut.Find("thead th[aria-sort] button[type=button]").Click();
        cut.Find("thead th[aria-sort]").GetAttribute("aria-sort").Should().Be("ascending");

        cut.Find("thead th[aria-sort] button[type=button]").Click();
        cut.Find("thead th[aria-sort]").GetAttribute("aria-sort").Should().Be("descending");
    }

    [Fact]
    public void AscendingArrow_PointsUp()
    {
        var cut = RenderPagedTable();

        cut.Find("thead th[aria-sort] button").Click();
        cut.Find("thead th[aria-sort] svg").ClassList.Should().NotContain("rotate-180");

        cut.Find("thead th[aria-sort] button").Click();
        cut.Find("thead th[aria-sort] svg").ClassList.Should().Contain("rotate-180");
    }

    [Fact]
    public void UnsortableHeader_HasNoAriaSort()
    {
        var cut = RenderPagedTable();

        var headers = cut.FindAll("thead tr:first-child th");

        headers.Last().HasAttribute("aria-sort").Should().BeFalse();
        headers.Count(h => h.HasAttribute("aria-sort")).Should().Be(1);
    }

    [Fact]
    public void RowClick_RendersButtonCells()
    {
        TableClickData? clicked = null;
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource([new Item { Name = "Report" }])))
            .Add(x => x.OnRowClick, data => clicked = data));

        var button = cut.Find("tbody td button[type=button]");
        button.ClassList.Should().Contain(["w-full", "text-left"]);

        button.Click();

        clicked.Should().NotBeNull();
    }

    // Each filter names its column, since the shared placeholder can't tell them apart, and draws the global focus outline.
    [Fact]
    public void Filters_AreNamedByTheirColumn_AndKeepTheFocusOutline()
    {
        var cut = Render<MaviInMemoryTable>(p => p
            .Add(x => x.Parameters, new TableParameters { EnableFilters = true })
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource([new Contact { Name = "Ada", City = "London" }]))));

        var filters = cut.FindAll("input[type=text][placeholder]");

        filters.Select(f => f.GetAttribute("aria-label")).Should().Equal("Filter Name", "Filter Home city");
        filters.Should().AllSatisfy(f =>
        {
            f.ClassList.Should().NotContain(c => c.Contains("outline-none"));
            f.ClassList.Should().NotContain(c => c.StartsWith("focus:ring"));
        });
    }

    [Fact]
    public void WithoutRowClick_CellsAreNotButtons()
    {
        var cut = RenderPagedTable();

        cut.FindAll("tbody td button[type=button].w-full").Should().BeEmpty();
    }

    [Fact]
    public void Table_PassesPaginationTexts()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters
        {
            GoToFirstPageText = "Anfang",
            GoToPreviousPageText = "Zurück",
            GoToNextPageText = "Weiter",
            GoToLastPageText = "Ende"
        }));

        cut.FindAll("nav[aria-label=Pagination] button[type=button]")
            .Select(b => b.GetAttribute("aria-label"))
            .Should().Equal("Anfang", "Zurück", "Weiter", "Ende");
    }

    [Fact]
    public void NullParameters_LeavesTheParameterNull()
    {
        var cut = RenderPagedTable();

        cut.Instance.Parameters.Should().BeNull();
        PaginationLabels(cut).Should().Equal("First page", "Previous page", "Next page", "Last page");
    }

    [Fact]
    public void NullParameters_OverlayUsesTheDefaultZIndex()
    {
        var cut = RenderPagedTable();

        cut.FindComponent<MaviBackdrop>().Instance.ZIndex.Should().Be(ZIndex.Fifty);
    }

    [Fact]
    public void LoadingOverlay_UsesParametersOpacityAndZIndex()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { BackdropOpacity = BackdropOpacity.Darken, ZIndex = ZIndex.Sixty }));

        var backdrop = cut.FindComponent<MaviBackdrop>().Instance;
        backdrop.Opacity.Should().Be(BackdropOpacity.Darken);
        backdrop.ZIndex.Should().Be(ZIndex.Sixty);
    }

    [Fact]
    public void Striped_OddRowsUseDefaultOne()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { Striped = true }));

        var rows = cut.FindAll("tbody tr");
        rows[0].ClassList.Should().NotContain("bg-(--theme-default-one)");
        rows[1].ClassList.Should().Contain("bg-(--theme-default-one)");
        rows[2].ClassList.Should().NotContain("bg-(--theme-default-one)");
        rows[3].ClassList.Should().Contain("bg-(--theme-default-one)");
    }

    [Fact]
    public void Striped_RowsHoverToADifferentColourThanTheStripe()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { Striped = true }));

        var row = cut.FindAll("tbody tr")[1];
        row.ClassList.Should().Contain("hover:bg-(--theme-default-two)");
        row.ClassList.Should().NotContain("hover:bg-(--theme-default-one)");
    }

    [Fact]
    public void Condensed_UsesCompactSpacingAndSmallText()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { Condensed = true }));

        var cell = cut.Find("tbody tr td");
        cell.ClassList.Should().Contain(["px-2", "py-1.5"]);
        cell.ClassList.Should().NotContain(["px-6", "py-4"]);
        cell.QuerySelector("div")!.ClassList.Should().Contain(Tailwind.Theme.Typography.BODY_SMALL.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void NotCondensed_UsesRegularSpacingAndText()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { Condensed = false }));

        var cell = cut.Find("tbody tr td");
        cell.ClassList.Should().Contain(["px-6", "py-4"]);
        cell.ClassList.Should().NotContain(["px-2", "py-1.5"]);
        cell.QuerySelector("div")!.ClassList.Should().Contain(Tailwind.Theme.Typography.BODY_MEDIUM.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void Markup_HasNoStockZinc()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { Striped = true, EnableFilters = true }));

        cut.Markup.Should().NotContain("zinc");
    }

    [Fact]
    public void RowsPerPageSelect_HasNoFocusRing()
    {
        var cut = RenderPagedTable();

        var select = cut.Find("select");
        select.ClassList.Where(c => c.StartsWith("focus:ring")).Should().Equal("focus:ring-0");
        RoleShadeGuard.ShouldUseRoleTokensOnly(select.OuterHtml);
    }

    [Fact]
    public void Header_UsesTableHeaderColoursAndSmallUppercaseLabels()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { EnableFilters = true }));

        cut.Find("thead").ClassList.Should().Contain("bg-(--theme-table-header)");
        var label = cut.Find("thead th button");
        label.ParentElement!.ClassList.Should().Contain("text-(--theme-on-table-header)");
        label.ClassList.Should().Contain(["text-xs", "font-semibold", "uppercase", "tracking-wider"]);
    }

    [Fact]
    public void Footer_UsesTableHeaderColours()
    {
        var cut = RenderPagedTable();

        cut.Find("[id^=pagination-]").ClassList.Should().Contain("bg-(--theme-table-header)");
        var texts = cut.FindAll("[id^=pagination-] span");
        texts.Should().HaveCount(2, "the rows-per-page label and the range of shown rows");
        foreach (var text in texts)
        {
            text.ClassList.Should().Contain("text-(--theme-on-table-header)");
        }
    }

    [Fact]
    public void Borders_UseTableBorderColour()
    {
        var cut = RenderPagedTable();

        cut.Find("div:has(> table)").ClassList.Should().Contain("outline-(--theme-table-border)");
        cut.Find("table").ClassList.Should().Contain("divide-(--theme-table-border)");
        foreach (var row in cut.FindAll("tbody tr"))
        {
            row.ClassList.Should().Contain(["border-b", "border-(--theme-table-border)"]);
        }
    }

    [Fact]
    public void Filters_LineSeparatesTitlesFromFilters()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.Parameters, new TableParameters { EnableFilters = true }));

        cut.FindAll("thead tr").Should().HaveCount(2);
        cut.Find("thead tr").ClassList.Should().Contain(["border-b", "border-(--theme-table-border)"]);
    }

    // The menu buttons sit on the header band and on rows that turn grey on hover; a lighter hover would read as no feedback.
    [Fact]
    public void MenuButtons_DarkenOnHover()
    {
        var cut = RenderPagedTable(p => p.Add(x => x.ConstructContextMenu, () => Task.FromResult<IEnumerable<MaviTableContextMenuItem>>(
            [new MaviTableContextMenuItem { Id = "export", Title = "Export" }])));

        var band = Luminance(ThemeVariables.InClass(cut.Find("thead").ClassList, "bg"));
        var hoveredRow = Luminance(ThemeVariables.InClass(cut.Find("tbody tr").ClassList, "hover:bg"));
        var triggers = cut.FindAll("[aria-haspopup=menu]");
        triggers.Should().HaveCount(11, "the header's menu and ten rows' menus");
        foreach (var trigger in triggers)
        {
            var hover = Luminance(ThemeVariables.InClass(trigger.ClassList, "hover:bg"));
            hover.Should().BeLessThan(band);
            hover.Should().BeLessThan(hoveredRow);
        }
    }

    private static double Luminance(string variable) => ContrastRatio.Luminance(ThemeVariables.ResolveHex(variable));

    private IRenderedComponent<MaviInMemoryTable> RenderPagedTable(Action<ComponentParameterCollectionBuilder<MaviInMemoryTable>>? configure = null) =>
        Render<MaviInMemoryTable>(p =>
        {
            p.Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource(
                Enumerable.Range(1, 25).Select(i => new Item { Name = $"Item {i:00}" }).ToList())));
            configure?.Invoke(p);
        });

    // The button that opens a row's menu, by the row's place on the page.
    private static AngleSharp.Dom.IElement RowMenuTrigger(IRenderedComponent<MaviInMemoryTable> cut, int rowIndex) =>
        cut.FindAll("tbody tr")[rowIndex].QuerySelector("[aria-haspopup=menu]")!;

    private static IEnumerable<string?> PaginationLabels(IRenderedComponent<MaviInMemoryTable> cut) =>
        cut.FindAll("nav[aria-label=Pagination] button[type=button]").Select(b => b.GetAttribute("aria-label"));

    private static AngleSharp.Dom.IElement PaginationButton(IRenderedComponent<MaviInMemoryTable> cut, string label) =>
        cut.Find($"nav[aria-label=Pagination] button[aria-label='{label}']");

    private static IEnumerable<AngleSharp.Dom.IElement> DeleteButtons(IRenderedComponent<MaviInMemoryTable> cut) =>
        cut.FindAll("button").Where(b => b.TextContent.Trim() == "Delete");

    private static async Task<TableDataCollection> LoadEmptyAsync()
    {
        await Task.Yield();
        return new();
    }

    private sealed class Item : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu =>
            [new() { Key = "delete", Title = "Delete" }, new() { Key = "archive", Title = "Archive", Disabled = true }];

        [Maviray.Blazor.Components.Core.Attributes.TableColumn(1)]
        public string Name { get; init; } = string.Empty;
    }

    private sealed class Contact : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu => [];

        [Maviray.Blazor.Components.Core.Attributes.TableColumn(1)]
        public string Name { get; init; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Display(Name = "Home city")]
        [Maviray.Blazor.Components.Core.Attributes.TableColumn(2)]
        public string City { get; init; } = string.Empty;
    }
}
