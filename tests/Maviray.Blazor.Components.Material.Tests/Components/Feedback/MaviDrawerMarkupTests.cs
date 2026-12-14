using AngleSharp.Dom;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     The drawer is a native &lt;dialog&gt; that fills the viewport, with a panel pinned to one side: a header with the
///     heading and the ×, a body that scrolls on its own, and an optional footer. The panel slides in from its side.
/// </summary>
public class MaviDrawerMarkupTests : ComponentTestBase
{
    public MaviDrawerMarkupTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData(DrawerSide.Right, "justify-end", "border-l", "translate-x-full")]
    [InlineData(DrawerSide.Left, "justify-start", "border-r", "-translate-x-full")]
    public async Task Side_PinsThePanel_BordersItsInnerEdge_AndSlidesFromThatSide(DrawerSide side, string justify, string border, string offScreen)
    {
        var cut = await DisplayDrawer(p => p.Add(x => x.Side, side));

        Wrapper(cut).ClassList.Should().Contain(["flex", "size-full", justify]);
        Panel(cut).ClassList.Should().Contain([border, "border-(--theme-default-three)", "starting:" + offScreen, "group-not-open/drawer:" + offScreen]);
        cut.Find("dialog").ClassList.Should().Contain("group/drawer");
    }

    [Fact]
    public async Task Width_DefaultsToMaxWMd_AndFillsNarrowScreens()
    {
        var cut = await DisplayDrawer();

        Panel(cut).ClassList.Should().Contain(["w-full", "max-w-md", "h-full"]);
    }

    [Fact]
    public async Task Width_IsTheGivenClass()
    {
        var cut = await DisplayDrawer(p => p.Add(x => x.Width, "max-w-lg"));

        Panel(cut).ClassList.Should().Contain("max-w-lg").And.NotContain("max-w-md");
    }

    [Fact]
    public async Task Heading_NamesTheDrawer()
    {
        var cut = await DisplayDrawer();

        var heading = cut.Find("dialog h2");
        heading.Id.Should().Be("drw-heading");
        heading.TextContent.Trim().Should().Be("Settings");
        cut.Find("dialog").GetAttribute("aria-labelledby").Should().Be("drw-heading");
    }

    [Fact]
    public async Task Description_DescribesTheDrawer_OnlyWhenGiven()
    {
        var cut = await DisplayDrawer();

        cut.FindAll("#drw-description").Should().BeEmpty();
        cut.Find("dialog").HasAttribute("aria-describedby").Should().BeFalse("a description that isn't there would describe nothing");

        cut.Render(p => p.Add(x => x.Description, "Group settings"));

        var description = cut.Find("dialog p#drw-description");
        description.TextContent.Trim().Should().Be("Group settings");
        cut.Find("dialog").GetAttribute("aria-describedby").Should().Be("drw-description");
    }

    [Fact]
    public async Task Footer_RendersOnlyWithFooterContent()
    {
        var cut = await DisplayDrawer();

        Panel(cut).Children.Should().HaveCount(2, "the header and the body");

        cut.Render(p => p.Add(x => x.FooterContent, "<button>Save</button>"));

        Panel(cut).Children.Should().HaveCount(3);
        Panel(cut).LastElementChild!.TextContent.Should().Contain("Save");
    }

    [Fact]
    public async Task NoShadow_ByDefault()
    {
        var cut = await DisplayDrawer();

        Panel(cut).ClassList.Should().NotContain(name => name.StartsWith("shadow"));
    }

    [Fact]
    public async Task Panel_DoesNotSlide_UnderReducedMotion()
    {
        var cut = await DisplayDrawer();

        Panel(cut).ClassList.Should().Contain(["transition-transform", "duration-500", "ease-in-out", "motion-reduce:transition-none"]);
    }

    [Fact]
    public async Task ClassAndStyle_GoOnThePanel_IdOnTheDialog()
    {
        var cut = await DisplayDrawer(p => p
            .Add(x => x.Class, "shadow-xl")
            .Add(x => x.Style, "color: red"));

        Panel(cut).ClassList.Should().Contain("shadow-xl");
        Panel(cut).GetAttribute("style").Should().Be("color: red");
        cut.Find("dialog").Id.Should().Be("drw");
        cut.Find("dialog").ClassList.Should().NotContain("shadow-xl");
    }

    [Fact]
    public async Task ZIndex_DefaultsToForty()
    {
        var cut = await DisplayDrawer();

        cut.Find("dialog").ClassList.Should().Contain(ZIndex.Forty.ToTailwindZIndexClass());

        cut.Render(p => p.Add(x => x.ZIndex, ZIndex.Fifty));

        cut.Find("dialog").ClassList.Should().Contain(ZIndex.Fifty.ToTailwindZIndexClass())
            .And.NotContain(ZIndex.Forty.ToTailwindZIndexClass());
    }

    [Fact]
    public async Task CloseButton_IsTitledClose_ByDefault()
    {
        var cut = await DisplayDrawer();

        cut.FindAll("dialog button[title=Close]").Should().ContainSingle();

        cut.Render(p => p.Add(x => x.CloseButtonTitle, "Schließen"));

        cut.FindAll("dialog button[title=Schließen]").Should().ContainSingle();
    }

    [Theory]
    [InlineData(BackdropOpacity.None, "backdrop:bg-transparent")]
    [InlineData(BackdropOpacity.Lighten, "backdrop:bg-(--color-white)/70")]
    [InlineData(BackdropOpacity.Darken, "backdrop:bg-(--color-black)/30")]
    public async Task Backdrop_TakesTheOpacityTint(BackdropOpacity opacity, string backdropClass)
    {
        var cut = await DisplayDrawer(p => p.Add(x => x.BackdropOpacity, opacity));

        cut.Find("dialog").ClassList.Should().Contain(backdropClass);
    }

    // The <dialog> is always rendered. A display class in Class would sit on the panel, but the dialog itself keeps
    // not-open:hidden, so a closed drawer never covers the page.
    [Fact]
    public void ClosedDrawer_WithADisplayClass_StaysHidden()
    {
        var cut = RenderDrawer(p => p.Add(x => x.Class, "flex"));

        var dialog = cut.Find("dialog");
        dialog.HasAttribute("open").Should().BeFalse();
        dialog.ClassList.Should().Contain(["not-open:hidden", "fixed", "inset-0"]);
    }

    // showModal focuses the ×, and the browser scrolls whatever it can to show it. A panel that starts off-screen on the
    // right overflows the dialog to the right, so a dialog with overflow: hidden, which can still be scrolled, would be
    // scrolled to the panel and the panel wouldn't slide in. overflow: clip can't be scrolled at all.
    [Fact]
    public async Task Dialog_ClipsInsteadOfScrolling_SoFocusCanNotSkipTheSlide()
    {
        var cut = await DisplayDrawer();

        cut.Find("dialog").ClassList.Should().Contain("overflow-clip").And.NotContain("overflow-hidden");
        LibraryStylesheet.Minified().Should().Contain(LibraryStylesheet.ClassSelector("overflow-clip") + "{overflow:clip}");
    }

    [Fact]
    public async Task CloseOnBackdropClick_RendersTheFlag_OnlyWhenOn()
    {
        var cut = await DisplayDrawer();

        cut.Find("dialog").HasAttribute("data-close-on-backdrop").Should().BeFalse();

        cut.Render(p => p.Add(x => x.CloseOnBackdropClick, true));

        cut.Find("dialog").GetAttribute("data-close-on-backdrop").Should().Be("true");
    }

    [Fact]
    public async Task Wrapper_IsMarkedAsTheBackdrop()
    {
        var cut = await DisplayDrawer();

        cut.Find("dialog").FirstElementChild!.HasAttribute("data-mavi-backdrop").Should().BeTrue();
    }

    [Fact]
    public async Task Busy_ShowsTheSpinnerOverTheBody_OutsideTheScrollBox()
    {
        var cut = await DisplayDrawer(p => p.Add(x => x.Busy, true));

        var body = Panel(cut).Children[1];
        body.ClassList.Should().Contain(["relative", "min-h-0", "flex-1"]);

        var backdrop = body.Children[0];
        backdrop.ClassList.Should().Contain(["absolute", "inset-0"]).And.NotContain("hidden");
        backdrop.QuerySelector("svg").Should().NotBeNull("the spinner shows while busy");

        var scrollBox = body.Children[1];
        scrollBox.ClassList.Should().Contain(["h-full", "overflow-y-auto"]);
        scrollBox.TextContent.Should().Contain("Body text");
    }

    [Fact]
    public void Stylesheet_HasTheSlideClasses()
    {
        var css = LibraryStylesheet.Minified();

        css.Should().Contain(LibraryStylesheet.ClassSelector("starting:translate-x-full"));
        css.Should().Contain(LibraryStylesheet.ClassSelector("starting:-translate-x-full"));
        css.Should().Contain(LibraryStylesheet.ClassSelector("group-not-open/drawer:translate-x-full"));
        css.Should().Contain(LibraryStylesheet.ClassSelector("group-not-open/drawer:-translate-x-full"));
        css.Should().Contain(LibraryStylesheet.ClassSelector("transition-discrete"));
        css.Should().Contain(LibraryStylesheet.ClassSelector("motion-reduce:transition-none"));
    }

    private static IElement Wrapper(IRenderedComponent<MaviDrawer> cut) => cut.Find("dialog").FirstElementChild!;

    private static IElement Panel(IRenderedComponent<MaviDrawer> cut) => Wrapper(cut).FirstElementChild!;

    private IRenderedComponent<MaviDrawer> RenderDrawer(Action<ComponentParameterCollectionBuilder<MaviDrawer>>? extra = null) =>
        Render<MaviDrawer>(p =>
        {
            p.Add(x => x.Id, "drw")
                .Add(x => x.Heading, "Settings")
                .AddChildContent("<p>Body text</p>");
            extra?.Invoke(p);
        });

    private async Task<IRenderedComponent<MaviDrawer>> DisplayDrawer(Action<ComponentParameterCollectionBuilder<MaviDrawer>>? extra = null)
    {
        var cut = RenderDrawer(extra);
        await cut.InvokeAsync(() => cut.Instance.Display());
        return cut;
    }
}
