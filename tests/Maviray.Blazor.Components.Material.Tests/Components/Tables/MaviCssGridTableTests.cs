using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.Tables;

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

    private IRenderedComponent<MaviCssGridTable> RenderGrid() =>
        Render<MaviCssGridTable>(p => p.Add(x => x.FetchData, Load));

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
