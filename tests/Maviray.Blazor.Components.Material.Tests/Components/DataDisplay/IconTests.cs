using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Models.Tables;
using Maviray.Blazor.Components.Material.Components.DataDisplay.Icons;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Components.Menus;
using Maviray.Blazor.Components.Material.Components.Tables;

namespace Maviray.Blazor.Components.Material.Tests.Components.DataDisplay;

public class IconTests : ComponentTestBase
{
    public IconTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public static TheoryData<IconName, IconVariant> EveryNameInEveryVariant
    {
        get
        {
            var data = new TheoryData<IconName, IconVariant>();
            foreach (var name in Enum.GetValues<IconName>())
            {
                foreach (var variant in Enum.GetValues<IconVariant>())
                {
                    data.Add(name, variant);
                }
            }

            return data;
        }
    }

    public static TheoryData<string> DefaultIconComponents =>
    [
        "Alert", "AlertDismissible", "Dialog", "AutoComplete", "AutoCompleteWithText", "Dropdown", "InputDate",
        "InputDateNullable", "MultiSelect", "DropDownMenu", "CssGridTable", "InMemoryTable"
    ];

    [Fact]
    public void IconName_HasTheNamesOfAllThreeSets()
    {
        // 286 names are shared by the three old sets, plus Save, which only the Mini set has.
        Enum.GetValues<IconName>().Should().HaveCount(287);
    }

    [Theory]
    [MemberData(nameof(EveryNameInEveryVariant))]
    public void Icon_RendersEveryNameInEveryVariant(IconName name, IconVariant variant)
    {
        var cut = Render<MaviIcon>(p => p
            .Add(x => x.Name, name)
            .Add(x => x.Variant, variant));

        cut.FindAll("svg path").Should().NotBeEmpty();
    }

    [Fact]
    public void Icon_IsHiddenWithoutTitle()
    {
        var cut = Render<MaviIcon>(p => p.Add(x => x.Name, IconName.AcademicCap));

        var svg = cut.Find("svg");
        svg.GetAttribute("aria-hidden").Should().Be("true");
        svg.GetAttribute("focusable").Should().Be("false");
        svg.HasAttribute("role").Should().BeFalse();
        cut.FindAll("title").Should().BeEmpty();
    }

    [Fact]
    public void Icon_WithTitle_IsNamedImage()
    {
        var cut = Render<MaviIcon>(p => p
            .Add(x => x.Name, IconName.AcademicCap)
            .Add(x => x.Title, "Graduate"));

        var svg = cut.Find("svg");
        svg.GetAttribute("role").Should().Be("img");
        svg.HasAttribute("aria-hidden").Should().BeFalse();
        cut.Find("svg > title").TextContent.Should().Be("Graduate");
    }

    [Fact]
    public void Icon_HasNoClickHandler()
    {
        typeof(MaviIcon).GetProperty("OnClick").Should().BeNull();
        typeof(MaviIcon).GetProperty("IconColor").Should().BeNull();
    }

    [Fact]
    public void Icon_ExposesItsName()
    {
        var cut = Render<MaviIcon>(p => p.Add(x => x.Name, IconName.ChevronDown));

        cut.Find("svg").GetAttribute("data-icon").Should().Be("ChevronDown");
    }

    [Fact]
    public void Icon_DrawsInCurrentColor_AndIsNotAClickTarget()
    {
        var outline = Render<MaviIcon>(p => p.Add(x => x.Name, IconName.ChevronDown));
        var solid = Render<MaviIcon>(p => p
            .Add(x => x.Name, IconName.ChevronDown)
            .Add(x => x.Variant, IconVariant.Solid));

        outline.Find("svg").GetAttribute("stroke").Should().Be("currentColor");
        solid.Find("svg").GetAttribute("fill").Should().Be("currentColor");
        outline.Find("svg").ClassList.Should().Contain(["w-6", "h-6"]).And.NotContain("cursor-pointer");
    }

    [Theory]
    [InlineData(IconVariant.Outline)]
    [InlineData(IconVariant.Solid)]
    [InlineData(IconVariant.Mini)]
    public void Save_UsesTheMiniPath_InEveryVariant(IconVariant variant)
    {
        var cut = Render<MaviIcon>(p => p
            .Add(x => x.Name, IconName.Save)
            .Add(x => x.Variant, variant));

        cut.Find("svg").GetAttribute("viewBox").Should().Be("0 0 30 30");
        cut.Markup.Should().Contain(string.Concat(MaviIconMiniPaths.GetIconPaths(IconName.Save)));
    }

    [Fact]
    public void IconPaths_AreSharedBetweenLookups()
    {
        ReferenceEquals(
                MaviIconMiniPaths.GetIconPaths(IconName.AcademicCap),
                MaviIconMiniPaths.GetIconPaths(IconName.AcademicCap))
            .Should().BeTrue("a lookup must not build a new path list on every render");
    }

    [Theory]
    [MemberData(nameof(DefaultIconComponents))]
    public async Task LibraryDefaults_HaveNoLineIcons(string component)
    {
        var markup = await RenderWithDefaults(component);

        markup.Should().NotContain("lni");
        markup.Should().Contain("data-icon=", "the component draws a bundled icon");
    }

    [Fact]
    public void AppIconString_StillRenders()
    {
        string? value = null;
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"])
            .Add(x => x.StartIcon, "lni lni-user"));

        cut.FindAll("i.lni-user").Should().HaveCount(1);
    }

    [Fact]
    public void AppDropdownIcon_ReplacesTheBuiltInChevron()
    {
        string? value = null;
        var cut = Render<MaviDropdown<string, string>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Items, ["apple"])
            .Add(x => x.DropdownIcon, "lni lni-angle-down"));

        cut.FindAll("i.lni-angle-down").Should().HaveCount(1);
        cut.FindAll("svg[data-icon=ChevronDown]").Should().BeEmpty();
    }

    [Fact]
    public void AutoComplete_AppEndIcon_RendersAsIconFontClass_NotBundledIcon()
    {
        string? text = null;
        var cut = Render<MaviAutoComplete<string>>(p => p
            .Bind(x => x.Value, text, v => text = v)
            .Add(x => x.EndIcon, "lni lni-search"));

        cut.FindAll("button i.lni-search").Should().HaveCount(1);
        cut.FindAll("button svg[data-icon]").Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("lni lni-search")]
    public void AutoComplete_KeepsItsEndIconPadding(string? endIcon)
    {
        string? text = null;
        var cut = Render<MaviAutoComplete<string>>(p => p
            .Bind(x => x.Value, text, v => text = v)
            .Add(x => x.EndIcon, endIcon));

        cut.Find("input").ClassList.Should().Contain("pr-[40px]");
    }

    private static readonly string[] RenamedIconNames = ["ArchiveBoxArrowDown", "ArrowsRightLeft", "Backspace", "Bars4", "Bars3", "Bars3BottomLeft", "Bars3BottomRight", "Bars3CenterLeft", "Bars2", "Battery100", "Battery50", "Battery0", "Beaker", "BugAnt", "BuildingOffice2", "ChatBubbleBottomCenter", "ChatBubbleBottomCenterText", "ChatBubbleLeft", "ChatBubbleLeftEllipsis", "ChatBubbleLeftRight", "ChatBubbleOvalLeft", "ChatBubbleOvalLeftEllipsis", "ClipboardDocument", "Cog8Tooth", "Cog6Tooth", "CursorArrowRays", "CursorArrowRipple", "EllipsisHorizontalCircle", "EllipsisVertical", "Envelope", "FaceFrown", "InformationCircle", "Lifebuoy", "MagnifyingGlassCircle", "MagnifyingGlassMinus", "MagnifyingGlassPlus", "MapPin", "Sparkles", "Square3Stack3d", "Square2Stack", "ViewfinderCircle", "EllipsisHorizontal", "MagnifyingGlass", "ChevronDoubleDown", "ChevronDoubleLeft", "ChevronDoubleRight", "ChevronDoubleUp", "Squares2x2", "SquaresPlus", "DocumentDuplicate"];

    private static readonly string[] MisspelledIconNames = ["ArchiveBoxArrow", "ArrowRightLeft", "BackSpace", "BarsFour", "BarsThree", "BarsThreeBottomLeft", "BarsThreeBottomRight", "BarsThreeCenterLeft", "BarsTwo", "BatteryFull", "BatteryHalf", "BatteryZero", "Breaker", "Bugant", "BuildingOfficeTwo", "ChartBubbleBottom", "ChartBubbleBottomCenterText", "ChartBubbleLeft", "ChartBubbleLeftElispis", "ChartBubbleLeftRight", "ChartBubbleOvalLeft", "ChartBubbleOvalLeftElipsis", "ClipBoardDocument", "CogEightTooth", "CogSixTooth", "CoursorArrowRays", "CoursorArrowRipple", "ElipsisHorizontalCircle", "ElipsisVertical", "Envelop", "FaceDown", "InfoCircle", "LifeBuoy", "MagniGlassCircle", "MagniGlassMinus", "MagniGlassPlus", "MapIn", "Sparks", "SqureThreeStack", "SqureTwoStack", "ViewFinderCircle", "ElipsisHorizontal", "MagniGlass", "CheckDoubleDown", "CheckDoubleLeft", "CheckDoubleRight", "CheckDoubleUp", "SquareCube", "SquarePlus", "DocumentCheckDuplicate"];

    [Fact]
    public void IconNames_UseTheHeroiconsSpelling()
    {
        var names = Enum.GetNames<IconName>();

        names.Should().Contain(RenamedIconNames);
        names.Should().NotContain(MisspelledIconNames);
    }

    private async Task<string> RenderWithDefaults(string component)
    {
        switch (component)
        {
            case "Alert":
                var markups = new List<string>();
                foreach (var scheme in Enum.GetValues<ThemeColorScheme>())
                {
                    var alert = Render<MaviAlert>(p => p.Add(x => x.ThemeColorScheme, scheme));
                    await alert.InvokeAsync(() => alert.Instance.Display("Title", "Text"));
                    markups.Add(alert.Markup);
                }

                return string.Join(Environment.NewLine, markups);
            case "AlertDismissible":
                var dismissible = Render<MaviAlert>(p => p.Add(x => x.Dismissible, true));
                await dismissible.InvokeAsync(() => dismissible.Instance.Display("Title", "Text"));
                return dismissible.Markup;
            case "Dialog":
                var dialog = Render<MaviDialog>();
                await dialog.InvokeAsync(() => dialog.Instance.Display("Title"));
                return dialog.Markup;
            case "AutoComplete":
                string? text = null;
                return Render<MaviAutoComplete<string>>(p => p.Bind(x => x.Value, text, v => text = v)).Markup;
            case "AutoCompleteWithText":
                string? typed = null;
                var autoComplete = Render<MaviAutoComplete<string>>(p => p.Bind(x => x.Value, typed, v => typed = v));
                await autoComplete.InvokeAsync(() => autoComplete.Instance.SetSelection("apple"));
                return autoComplete.Markup;
            case "Dropdown":
                string? chosen = "apple";
                var dropdown = Render<MaviDropdown<string, string>>(p => p
                    .Bind(x => x.Value, chosen, v => chosen = v)
                    .Add(x => x.Items, ["apple", "banana"]));
                dropdown.Find("[role=combobox]").Click();
                return dropdown.Markup;
            case "InputDate":
                return Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, new DateTime(2026, 3, 9), _ => { })).Markup;
            case "InputDateNullable":
                return Render<MaviInputDate<DateTime?>>(p => p.Bind(x => x.Value, new DateTime?(new DateTime(2026, 3, 9)), _ => { })).Markup;
            case "MultiSelect":
                List<string>? picked = ["apple"];
                var multiSelect = Render<MaviMultiSelect<string, string>>(p => p
                    .Bind(x => x.Value, picked, v => picked = v)
                    .Add(x => x.Items, ["apple", "banana"]));
                multiSelect.Find("[role=combobox]").Click();
                return multiSelect.Markup;
            case "DropDownMenu":
                var menu = Render<MaviDropDownMenu>(p => p
                    .Add(x => x.DisplayIcons, true)
                    .Add(x => x.MenuItems, Array.Empty<MenuItem>()));
                var collapsed = menu.Markup;
                menu.Find("button").Click();
                return collapsed + menu.Markup;
            case "CssGridTable":
                return await RenderTable<MaviCssGridTable>();
            case "InMemoryTable":
                return await RenderTable<MaviInMemoryTable>();
            default:
                throw new ArgumentOutOfRangeException(nameof(component), component, null);
        }
    }

    private Task<string> RenderTable<TTable>() where TTable : MaviInMemoryTableBase
    {
        var cut = Render<TTable>(p => p
            .Add(x => x.FetchData, () => Task.FromResult(TableDataCollectionFactory.FromDataSource(
                new List<Row> { new() { Name = "One" }, new() { Name = "Two" } })))
            .Add(x => x.ConstructContextMenu, () => Task.FromResult<IEnumerable<MaviTableContextMenuItem>>(
                [new MaviTableContextMenuItem { Id = "export", Title = "Export" }])));

        return Task.FromResult(cut.Markup);
    }

    private sealed class Row : ITableDataItem
    {
        public int Id { get; init; }
        public string? Guid { get; init; }

        public IEnumerable<MaviTableRowContextMenuItem> ContextMenu =>
            [new MaviTableRowContextMenuItem { Key = "edit", Title = "Edit" }];

        [Maviray.Blazor.Components.Core.Attributes.TableColumn(1)]
        public string Name { get; init; } = string.Empty;
    }
}
