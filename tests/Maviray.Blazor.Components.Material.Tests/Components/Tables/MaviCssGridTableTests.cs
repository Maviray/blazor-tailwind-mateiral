using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Tables;
using Maviray.Blazor.Components.Material.Constants;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tables;

public class MaviCssGridTableTests : ComponentTestBase
{
    private const string MENU_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviMenuJsInterop.js";

    public MaviCssGridTableTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Pagination_IsNamedButtons()
    {
        var cut = RenderGrid();

        cut.FindAll("nav[aria-label=Pagination] button[type=button]")
            .Select(b => b.GetAttribute("aria-label"))
            .Should().Equal("First page", "Previous page", "Next page", "Last page");
    }

    [Fact]
    public void Pagination_DisabledAtEnds()
    {
        var cut = RenderGrid();

        Button(cut, "First page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Previous page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Next page").HasAttribute("disabled").Should().BeFalse();

        Button(cut, "Last page").Click();

        Button(cut, "Next page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Last page").HasAttribute("disabled").Should().BeTrue();
        Button(cut, "Previous page").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void SortableHeader_HasAriaSort()
    {
        var cut = RenderGrid();

        cut.Find("[role=columnheader]").GetAttribute("aria-sort").Should().Be("none");

        cut.Find("[role=columnheader] button[type=button]").Click();
        cut.Find("[role=columnheader]").GetAttribute("aria-sort").Should().Be("ascending");
        cut.Find("[role=columnheader] svg").ClassList.Should().NotContain("rotate-180");

        cut.Find("[role=columnheader] button[type=button]").Click();
        cut.Find("[role=columnheader]").GetAttribute("aria-sort").Should().Be("descending");
        cut.Find("[role=columnheader] svg").ClassList.Should().Contain("rotate-180");
    }

    [Fact]
    public void RowClick_RendersButtonCells()
    {
        TableClickData? clicked = null;
        var cut = Render<MaviCssGridTable>(p => p
            .Add(x => x.FetchData, Load)
            .Add(x => x.OnRowClick, data => clicked = data));

        var button = cut.Find("[role=cell] button[type=button]");
        button.ClassList.Should().Contain(["w-full", "text-left"]);

        button.Click();

        clicked.Should().NotBeNull();
    }

    [Fact]
    public void GridTable_HasTableRoles()
    {
        var cut = RenderGrid();

        cut.FindAll("[role=table]").Should().HaveCount(1);
        cut.FindAll("[role=rowgroup]").Should().HaveCount(2);
        cut.FindAll("[role=columnheader]").Should().HaveCount(1);
        cut.FindAll("[role=rowgroup]")[1].QuerySelectorAll("[role=row]").Should().NotBeEmpty()
            .And.OnlyContain(row => row.QuerySelectorAll("[role=cell]").Length > 0);
    }

    [Fact]
    public void GridTable_ScrollsInARegion()
    {
        var cut = RenderGrid();

        var region = cut.Find("[role=region][tabindex='0'][aria-label]");

        region.ClassList.Should().Contain("overflow-x-auto");
        region.GetAttribute("aria-label").Should().Be("Table");
    }

    [Fact]
    public void RowMenu_AnchorsToTrigger()
    {
        var cut = Render<MaviCssGridTable>(p => p.Add(x => x.FetchData, LoadWithActions));

        RowMenuTriggers(cut)[0].Click();
        var firstRowMenu = cut.Find("[role=menu]");
        firstRowMenu.ClassList.Should().Contain(["absolute", "right-0", "top-full"]);
        firstRowMenu.HasAttribute("style").Should().BeFalse("the menu is placed by its button, not by the mouse");
        RowMenuTriggers(cut)[0].Click();

        RowMenuTriggers(cut)[9].Click();
        var lastRowMenu = cut.Find("[role=menu]");
        lastRowMenu.ClassList.Should().Contain(["absolute", "right-0", "bottom-full"], "the last rows open their menu upwards");
        lastRowMenu.HasAttribute("style").Should().BeFalse();
    }

    // The grid's region scrolls, so the menu script places the open menu from its button, where the region can't
    // clip it, even on a grid of one row.
    [Fact]
    public void RowMenu_OnAOneRowGrid_IsPlacedByTheMenuScript()
    {
        var module = JSInterop.SetupModule(MENU_MODULE);
        var cut = Render<MaviCssGridTable>(p => p.Add(x => x.FetchData, () =>
            Task.FromResult(TableDataCollectionFactory.FromDataSource([new ItemWithActions { Name = "Report" }]))));

        RowMenuTriggers(cut)[0].Click();

        cut.WaitForAssertion(() => module.Invocations["placeMenu"].Should().ContainSingle());
        module.Invocations["placeMenu"][0].Arguments[1].Should().Be("right", "a row's menu lines up with its button's right edge");
    }

    [Fact]
    public void MainMenu_AnchorsToTrigger()
    {
        var cut = Render<MaviCssGridTable>(p => p
            .Add(x => x.FetchData, Load)
            .Add(x => x.ConstructContextMenu, () => Task.FromResult<IEnumerable<MaviTableContextMenuItem>>(
                [new MaviTableContextMenuItem { Id = "export", Title = "Export" }])));

        var trigger = cut.Find($"#{cut.Instance.ContextMenuId}-button");
        trigger.GetAttribute("aria-haspopup").Should().Be("menu");
        trigger.Click();

        var menu = cut.Find($"#{cut.Instance.ContextMenuId}-menu");
        menu.ClassList.Should().Contain(["absolute", "right-0", "top-full"]);
        menu.HasAttribute("style").Should().BeFalse();
    }

    [Fact]
    public void MenuCells_DoNotClipTheMenu()
    {
        var cut = Render<MaviCssGridTable>(p => p
            .Add(x => x.FetchData, LoadWithActions)
            .Add(x => x.ConstructContextMenu, () => Task.FromResult<IEnumerable<MaviTableContextMenuItem>>(
                [new MaviTableContextMenuItem { Id = "export", Title = "Export" }])));

        var menuCells = cut.FindAll("[role=cell]").Where(cell => cell.QuerySelector("[aria-haspopup=menu]") != null).ToList();

        menuCells.Should().HaveCount(11, "the header's menu and ten rows' menus");
        menuCells.Should().OnlyContain(cell => !cell.ClassList.Contains("truncate") && !cell.ClassList.Contains("overflow-hidden"));
    }

    // Each filter names its column, since the shared placeholder can't tell them apart, and draws the global focus outline.
    [Fact]
    public void Filters_AreNamedByTheirColumn_AndKeepTheFocusOutline()
    {
        var cut = Render<MaviCssGridTable>(p => p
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
    public void Table_PassesPaginationTexts()
    {
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, new TableParameters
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
        var cut = RenderGrid();

        cut.Instance.Parameters.Should().BeNull();
        cut.FindAll("nav[aria-label=Pagination] button[type=button]").Select(b => b.GetAttribute("aria-label")).Should().Equal("First page", "Previous page", "Next page", "Last page");
    }

    [Fact]
    public void NullParameters_OverlayUsesTheDefaultZIndex()
    {
        var cut = RenderGrid();

        cut.FindComponent<MaviBackdrop>().Instance.ZIndex.Should().Be(ZIndex.Fifty);
    }

    [Fact]
    public void LoadingOverlay_UsesParametersOpacityAndZIndex()
    {
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, new TableParameters { BackdropOpacity = BackdropOpacity.Darken, ZIndex = ZIndex.Sixty }));

        var backdrop = cut.FindComponent<MaviBackdrop>().Instance;
        backdrop.Opacity.Should().Be(BackdropOpacity.Darken);
        backdrop.ZIndex.Should().Be(ZIndex.Sixty);
    }

    [Fact]
    public void Markup_HasNoStockZinc()
    {
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, new TableParameters { Striped = true, EnableFilters = true }));

        cut.Markup.Should().NotContain("zinc");
    }

    [Fact]
    public void RowsPerPageSelect_HasNoFocusRing()
    {
        var cut = RenderGrid();

        var select = cut.Find("select");
        select.ClassList.Where(c => c.StartsWith("focus:ring")).Should().Equal("focus:ring-0");
        RoleShadeGuard.ShouldUseRoleTokensOnly(select.OuterHtml);
    }

    [Fact]
    public void Striped_OddRowsUseDefaultOne()
    {
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, new TableParameters { Striped = true }));

        var rows = cut.FindAll("[role=rowgroup]")[1].QuerySelectorAll("[role=row]");
        rows[0].QuerySelector("[role=cell]")!.ClassList.Should().NotContain("bg-(--theme-default-one)");
        rows[1].QuerySelector("[role=cell]")!.ClassList.Should().Contain("bg-(--theme-default-one)");
        rows[2].QuerySelector("[role=cell]")!.ClassList.Should().NotContain("bg-(--theme-default-one)");
        rows[3].QuerySelector("[role=cell]")!.ClassList.Should().Contain("bg-(--theme-default-one)");
    }

    [Fact]
    public void Condensed_SetAfterTheFirstRender_CompactsCellsAndText()
    {
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, new TableParameters()));

        cut.Render(p => p.Add(x => x.Parameters, new TableParameters { Condensed = true }));

        ShouldUseSpacingAndText(cut, ["px-2", "py-1.5"], Tailwind.Theme.Typography.BODY_SMALL);
    }

    [Fact]
    public void Condensed_ClearedOnTheSameParameters_RestoresRegularCellsAndText()
    {
        var parameters = new TableParameters { Condensed = true };
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, parameters));

        parameters.Condensed = false;
        cut.Render(p => p.Add(x => x.Parameters, parameters));

        ShouldUseSpacingAndText(cut, ["px-4", "py-3"], Tailwind.Theme.Typography.BODY_MEDIUM);
    }

    [Fact]
    public void TableParameters_DefaultZIndex_IsFifty()
    {
        new TableParameters().ZIndex.Should().Be(ZIndex.Fifty);
    }

    [Fact]
    public void CellText_KeepsFourPointFiveToOne()
    {
        var text = ThemeVariables.ResolveHex("--theme-default-nine");

        ContrastRatio.Between(text, ThemeVariables.ResolveHex("--theme-default-one")).Should().BeGreaterThanOrEqualTo(4.5);
        ContrastRatio.Between(text, "#FFFFFF").Should().BeGreaterThanOrEqualTo(4.5);
    }

    [Fact]
    public void Header_UsesTableHeaderColoursAndSmallUppercaseLabels()
    {
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, new TableParameters { EnableFilters = true }));

        // The column headers, the cell of the table's menu and the filter cells.
        var headerCells = cut.FindAll("[role=rowgroup]")[0].QuerySelectorAll("[role=columnheader], [role=cell]");
        headerCells.Should().HaveCount(4, "one column header, the menu cell, one filter cell and the filter row's last cell");
        foreach (var cell in headerCells)
        {
            cell.ClassList.Should().Contain("bg-(--theme-table-header)");
        }

        var label = cut.Find("[role=columnheader] button");
        label.ParentElement!.ClassList.Should().Contain("text-(--theme-on-table-header)");
        label.ClassList.Should().Contain(["text-xs", "font-semibold", "uppercase", "tracking-wider"]);
    }

    [Fact]
    public void Footer_UsesTableHeaderColours()
    {
        var cut = RenderGrid();

        cut.Find("[id^=pagination-] > div").ClassList.Should().Contain("bg-(--theme-table-header)");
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
        var cut = RenderGrid();

        cut.Find("[role=region]").ParentElement!.ClassList.Should().Contain(["border", "border-(--theme-table-border)"]);
        var cells = cut.FindAll("[role=columnheader], [role=cell]");
        foreach (var cell in cells)
        {
            cell.ClassList.Should().Contain(["border-b", "border-(--theme-table-border)"]);
        }

        cut.Find("[id^=pagination-]").ClassList.Should().Contain(["border-t", "border-(--theme-table-border)"]);
    }

    [Fact]
    public void Footer_OverlapsTheLineAboveIt()
    {
        var cut = RenderGrid();

        cut.Find("[id^=pagination-]").ClassList.Should().Contain("-mt-px", "its top line covers the last row's bottom line instead of doubling it");
    }

    [Fact]
    public void Filters_LineSeparatesTitlesFromFilters()
    {
        var cut = RenderGridWith(p => p.Add(x => x.Parameters, new TableParameters { EnableFilters = true }));

        var headerRows = cut.FindAll("[role=rowgroup]")[0].QuerySelectorAll("[role=row]");
        foreach (var row in headerRows)
        {
            foreach (var cell in row.QuerySelectorAll("[role=columnheader], [role=cell]"))
            {
                cell.ClassList.Should().Contain(["border-b", "border-(--theme-table-border)"]);
            }
        }
    }

    // The menu buttons sit on the header band and on rows that turn grey on hover; a lighter hover would read as no feedback.
    [Fact]
    public void MenuButtons_DarkenOnHover()
    {
        var cut = Render<MaviCssGridTable>(p => p
            .Add(x => x.FetchData, LoadWithActions)
            .Add(x => x.ConstructContextMenu, () => Task.FromResult<IEnumerable<MaviTableContextMenuItem>>(
                [new MaviTableContextMenuItem { Id = "export", Title = "Export" }])));

        var band = Luminance(ThemeVariables.InClass(cut.Find("[role=columnheader]").ClassList, "bg"));
        var dataCell = cut.FindAll("[role=rowgroup]")[1].QuerySelector("[role=cell]")!;
        var hoveredRow = Luminance(ThemeVariables.InClass(dataCell.ClassList, "group-hover:bg"));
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

    [Fact]
    public void TableHeaderText_KeepsFourPointFiveToOne()
    {
        var text = ThemeVariables.ResolveHex("--theme-on-table-header");

        ContrastRatio.Between(text, ThemeVariables.ResolveHex("--theme-table-header")).Should().BeGreaterThanOrEqualTo(4.5);
    }

    // The header, body and menu cells and the footer row take the spacing; the footer's text and select take the text size.
    private static void ShouldUseSpacingAndText(IRenderedComponent<MaviCssGridTable> cut, string[] spacing, string textSize)
    {
        var spacedElements = cut.FindAll("[role=columnheader], [role=cell]").Append(cut.Find("[id^=pagination-] > div"));
        foreach (var element in spacedElements)
        {
            element.ClassList.Should().Contain(spacing);
        }

        var textClasses = textSize.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        cut.Find("[id^=pagination-] span").ClassList.Should().Contain(textClasses);
        cut.Find("select").ClassList.Should().Contain(textClasses);
    }

    private IRenderedComponent<MaviCssGridTable> RenderGrid() => RenderGridWith(_ => { });

    private IRenderedComponent<MaviCssGridTable> RenderGridWith(Action<ComponentParameterCollectionBuilder<MaviCssGridTable>> configure) =>
        Render<MaviCssGridTable>(p =>
        {
            p.Add(x => x.FetchData, Load);
            configure(p);
        });

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<MaviCssGridTable> cut, string label) =>
        cut.Find($"nav[aria-label=Pagination] button[aria-label='{label}']");

    private static IReadOnlyList<AngleSharp.Dom.IElement> RowMenuTriggers(IRenderedComponent<MaviCssGridTable> cut) =>
        cut.FindAll("[role=rowgroup]")[1].QuerySelectorAll("[aria-haspopup=menu]").ToList();

    private static Task<TableDataCollection> LoadWithActions() =>
        Task.FromResult(TableDataCollectionFactory.FromDataSource(
            Enumerable.Range(1, 25).Select(i => new ItemWithActions { Name = $"Item {i:00}" }).ToList()));

    private static Task<TableDataCollection> Load() =>
        Task.FromResult(TableDataCollectionFactory.FromDataSource(
            Enumerable.Range(1, 25).Select(i => new Item { Name = $"Item {i:00}" }).ToList()));

    private sealed class Item : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }
        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu => [];

        [Maviray.Blazor.Components.Core.Attributes.TableColumn(1)]
        public string Name { get; init; } = string.Empty;
    }

    private sealed class ItemWithActions : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }

        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu =>
            [new() { Key = "edit", Title = "Edit" }, new() { Key = "delete", Title = "Delete" }];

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
