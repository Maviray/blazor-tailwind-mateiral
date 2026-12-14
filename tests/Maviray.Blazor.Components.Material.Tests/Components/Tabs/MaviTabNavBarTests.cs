using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;
using Maviray.Blazor.Components.Material.Components.Tabs;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Tabs;

/// <summary>
///     The tabs follow the WAI-ARIA APG tabs pattern with automatic activation: a tab list of tabs that name their panels,
///     only the selected tab in the tab order, and Left, Right, Home and End that move to a tab, select it and focus it.
/// </summary>
public class MaviTabNavBarTests : ComponentTestBase
{
    private const string TABS_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviTabsJsInterop.js";

    private readonly List<string?> _clicked = [];
    private ElementReferenceNames _references = null!;

    public MaviTabNavBarTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static RenderFragment SingleTab => builder =>
    {
        builder.OpenComponent<MaviTab>(0);
        builder.AddAttribute(1, nameof(MaviTab.Id), "tab-a");
        builder.AddAttribute(2, nameof(MaviTab.Title), "A");
        builder.CloseComponent();
    };

    [Fact]
    public void TabClick_RaisesOnTabClick_Once_AfterParentReRenders()
    {
        var clicks = 0;
        var cut = Render<MaviTabNavBar>(p => p
            .Add(x => x.OnTabClick, EventCallback.Factory.Create<TabClickEventArgs>(this, _ => clicks++))
            .Add(x => x.ChildContent, SingleTab));

        // Any parent re-render re-applies the nav bar's parameters.
        cut.Render(p => p.Add(x => x.ElementSize, ElementSize.Small));
        cut.Render(p => p.Add(x => x.ElementSize, ElementSize.Large));

        cut.Find("[role=tab]").Click();

        clicks.Should().Be(1);
    }

    [Fact]
    public void ParentReRenders_DoNotStackTabClickSubscriptions()
    {
        var cut = Render<MaviTabNavBar>(p => p.Add(x => x.ChildContent, SingleTab));

        cut.Render(p => p.Add(x => x.ElementSize, ElementSize.Small));
        cut.Render(p => p.Add(x => x.ElementSize, ElementSize.Large));

        // One handler for the nav bar and one for its single tab.
        EventSubscriptions.Count(cut.Instance.Context, nameof(MaviTabContext.OnTabClicked)).Should().Be(2);
    }

    [Fact]
    public void TabList_HasRoles()
    {
        var cut = RenderTabs();
        var panel = Render<MaviTabContent>(p => p
            .Add(x => x.BoundToTabId, "t2")
            .Add(x => x.Context, cut.Instance.Context));

        cut.Find("#nav").GetAttribute("role").Should().Be("tablist");
        cut.FindAll("[role=tab]").Select(tab => tab.Id).Should().Equal("nav-tab-t1", "nav-tab-t2", "nav-tab-t3");

        var tab = cut.Find("#nav-tab-t2");
        tab.GetAttribute("aria-controls").Should().NotBeNullOrEmpty();
        panel.Find("[role=tabpanel]").Id.Should().Be(tab.GetAttribute("aria-controls"));
        panel.Find("[role=tabpanel]").GetAttribute("aria-labelledby").Should().Be("nav-tab-t2");
    }

    // Each tab hangs 1px below the box that holds it, so the selected tab's underline covers the box's line. When that
    // line was on the tab list, which scrolls sideways, the pixel hung outside it: the browser let the bar scroll up and
    // down by 1px and drew a vertical scrollbar at its end (#165).
    [Fact]
    public void Line_IsOnTheBoxOfTabs_InsideTheBoxThatScrolls()
    {
        var cut = RenderTabs();

        var scrollBox = cut.Find("#nav");
        scrollBox.ClassList.Should().Contain("overflow-x-auto").And.NotContain("border-b");
        // A block, not a flex box: as a flex item the box of tabs could shrink to the bar's width, and its line would
        // stop short of the tabs scrolled out of view.
        scrollBox.ClassList.Should().NotContain("flex");

        var tabBox = scrollBox.Children.Should().ContainSingle().Subject;
        tabBox.ClassList.Should().Contain(["flex", "w-max", "min-w-full", "border-b"]);
        tabBox.Children.Select(tab => tab.Id).Should().Equal("nav-tab-t1", "nav-tab-t2", "nav-tab-t3");
    }

    // Like Id and Style, Class goes on the tab list, the bar's outer element, so an app can space or size the bar.
    [Fact]
    public void Class_IsAddedToTheTabList()
    {
        var cut = Render<MaviTabNavBar>(p => p
            .Add(x => x.Id, "nav")
            .Add(x => x.Class, "my-tabs mb-4")
            .Add(x => x.ChildContent, SingleTab));

        var tabList = cut.Find("#nav");
        tabList.ClassList.Should().Contain(["overflow-x-auto", "my-tabs", "mb-4"]);
        tabList.Children.Should().ContainSingle().Which.ClassList.Should().NotContain("my-tabs");
    }

    [Fact]
    public void TabIdsAndPanelIds_AreStableAcrossRenders()
    {
        var cut = RenderTabs();
        var before = cut.FindAll("[role=tab]").Select(tab => tab.GetAttribute("aria-controls")).ToList();

        cut.Render(p => p.Add(x => x.ElementSize, ElementSize.Large));
        cut.Find("#nav-tab-t2").Click();

        cut.FindAll("[role=tab]").Select(tab => tab.GetAttribute("aria-controls")).Should().Equal(before);
    }

    [Fact]
    public void TwoNavBarsOnOnePage_UsingTheSameTabIds_HaveNoDuplicateIds()
    {
        var first = Render<MaviTabNavBar>(p => p.Add(x => x.ChildContent, Tabs(false)).Add(x => x.Id, "nav-one"));
        var second = Render<MaviTabNavBar>(p => p.Add(x => x.ChildContent, Tabs(false)).Add(x => x.Id, "nav-two"));
        var panels = new[] { first, second }
            .SelectMany(nav => new[] { "t1", "t2", "t3" }.Select(tab => Render<MaviTabContent>(p => p
                .Add(x => x.BoundToTabId, tab)
                .Add(x => x.Context, nav.Instance.Context))))
            .ToList();

        var tabs = first.FindAll("[role=tab]").Concat(second.FindAll("[role=tab]")).ToList();
        var allIds = tabs.Select(tab => tab.Id)
            .Concat(panels.Select(panel => panel.Find("[role=tabpanel]").Id))
            .Concat([first.Find("#nav-one").Id, second.Find("#nav-two").Id])
            .ToList();

        allIds.Should().OnlyHaveUniqueItems("no id may repeat on the page");
        tabs.Select(tab => tab.GetAttribute("aria-controls")).Should().BeEquivalentTo(panels.Select(panel => panel.Find("[role=tabpanel]").Id));
        panels.Select(panel => panel.Find("[role=tabpanel]").GetAttribute("aria-labelledby")).Should().BeEquivalentTo(tabs.Select(tab => tab.Id),
            "each panel names its own nav bar's tab");
    }

    [Fact]
    public void TabClick_ReportsTheTabsOwnId_NotItsElementId()
    {
        var cut = RenderTabs();

        cut.Find("#nav-tab-t2").Click();

        _clicked.Should().Equal("t2");
    }

    [Fact]
    public void OnlySelectedTab_IsInTabOrder()
    {
        var cut = RenderTabs(initial: "t2");

        Tabbables(cut).Should().Equal("t2");
        cut.Find("#nav-tab-t2").GetAttribute("aria-selected").Should().Be("true");
        cut.Find("#nav-tab-t1").GetAttribute("aria-selected").Should().Be("false");

        cut.Find("#nav-tab-t3").Click();

        Tabbables(cut).Should().Equal("t3");
    }

    [Fact]
    public void NoTabSelected_FirstEnabledTab_IsInTabOrder()
    {
        var cut = RenderTabs(disabledMiddle: false, disabledFirst: true);

        Tabbables(cut).Should().Equal("t2");
    }

    [Fact]
    public void SelectedTabThatDoesNotExist_StillLeavesOneTabInTheTabOrder()
    {
        var cut = RenderTabs(initial: "missing");

        Tabbables(cut).Should().Equal("t1");
    }

    [Fact]
    public void ArrowRight_MovesAndActivates_WrappingFromLastToFirst()
    {
        var cut = RenderTabs(initial: "t2");

        cut.Find("#nav-tab-t2").KeyDown(Key.Right);
        _clicked.Should().Equal("t3");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t3");
        Tabbables(cut).Should().Equal("t3");

        cut.Find("#nav-tab-t3").KeyDown(Key.Right);
        _clicked.Should().Equal("t3", "t1");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t1");
        Tabbables(cut).Should().Equal("t1");
    }

    [Fact]
    public void ArrowLeft_MovesAndActivates_WrappingFromFirstToLast()
    {
        var cut = RenderTabs(initial: "t2");

        cut.Find("#nav-tab-t2").KeyDown(Key.Left);
        _clicked.Should().Equal("t1");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t1");

        cut.Find("#nav-tab-t1").KeyDown(Key.Left);
        _clicked.Should().Equal("t1", "t3");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t3");
        Tabbables(cut).Should().Equal("t3");
    }

    [Fact]
    public void HomeEnd_MoveToEnds()
    {
        var cut = RenderTabs(initial: "t2");

        cut.Find("#nav-tab-t2").KeyDown(Key.End);
        _clicked.Should().Equal("t3");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t3");

        cut.Find("#nav-tab-t3").KeyDown(Key.Home);
        _clicked.Should().Equal("t3", "t1");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t1");
        Tabbables(cut).Should().Equal("t1");
    }

    [Fact]
    public void KeyOnTheTabAlreadyActive_FocusesItWithoutRaisingTheCallbackAgain()
    {
        var cut = RenderTabs(initial: "t1");

        cut.Find("#nav-tab-t1").KeyDown(Key.Home);

        _clicked.Should().BeEmpty();
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t1");
    }

    [Fact]
    public void DisabledTab_IsSkipped_AndHomeEndGoToEnabledEnds()
    {
        var cut = RenderTabs(initial: "t1", disabledMiddle: true, disabledLast: true);

        cut.Find("#nav-tab-t1").KeyDown(Key.Right);
        _clicked.Should().BeEmpty("t2 and t3 are disabled, so the arrow wraps back to t1, which is active");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-t1");
    }

    [Fact]
    public void DisabledMiddleTab_IsSkippedByArrowsAndNeverActivated()
    {
        var cut = RenderTabs(initial: "t1", disabledMiddle: true);

        cut.Find("#nav-tab-t1").KeyDown(Key.Right);
        _clicked.Should().Equal("t3");

        cut.Find("#nav-tab-t3").KeyDown(Key.Left);
        _clicked.Should().Equal("t3", "t1");

        cut.Find("#nav-tab-t1").KeyDown(Key.End);
        _clicked.Should().Equal("t3", "t1", "t3");
    }

    [Fact]
    public void Tab_IsTypeButton_SoItDoesNotSubmitAForm()
    {
        var cut = RenderTabs();

        cut.FindAll("[role=tab]").Should().OnlyContain(tab => tab.TagName == "BUTTON" && tab.GetAttribute("type") == "button");
    }

    [Fact]
    public void Disabled_IgnoresKeys()
    {
        var cut = RenderTabs(disabledFirst: true, disabledMiddle: true, disabledLast: true);
        var focusCalls = JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Count;

        foreach (var key in new[] { Key.Right, Key.Left, Key.Home, Key.End })
        {
            cut.Find("#nav").KeyDown(key);
        }

        _clicked.Should().BeEmpty();
        JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Should().HaveCount(focusCalls);
        Tabbables(cut).Should().BeEmpty();
    }

    [Fact]
    public void EnterAndSpace_AreTheButtonsOwnClick_NotTheTabLists()
    {
        var cut = RenderTabs(initial: "t1");

        cut.Find("#nav-tab-t1").KeyDown(Key.Enter);
        cut.Find("#nav-tab-t1").KeyDown(Key.Space);
        cut.Find("#nav-tab-t1").KeyDown(Key.Tab);
        cut.Find("#nav-tab-t1").KeyDown(new KeyboardEventArgs { Key = "ArrowRight", CtrlKey = true });

        _clicked.Should().BeEmpty();
    }

    [Fact]
    public async Task KeyScript_AttachesOnFirstFocus_AndIsDisposedOnDispose()
    {
        var module = JSInterop.SetupModule(TABS_MODULE);
        var cut = RenderTabs();

        module.Invocations["initializeTabKeys"].Should().BeEmpty("tabs nobody uses cost no interop");

        cut.Find("#nav-tab-t1").FocusIn();
        cut.WaitForAssertion(() => module.Invocations["initializeTabKeys"].Should().HaveCount(1));
        module.Invocations["initializeTabKeys"][0].Arguments.Should().ContainSingle().Which.Should().BeOfType<ElementReference>();

        cut.Find("#nav-tab-t2").FocusIn();
        module.Invocations["initializeTabKeys"].Should().HaveCount(1, "the keys stay attached");
        module.Invocations["disposeTabKeys"].Should().BeEmpty();

        await DisposeComponentsAsync();

        module.Invocations["disposeTabKeys"].Should().HaveCount(1);
    }

    [Fact]
    public async Task DisposedWhileTheKeyScriptLoads_NothingReachesTheDisposedModule()
    {
        var module = new DisposableJsModule();
        var complete = module.Hold("initializeTabKeys");
        Services.AddSingleton<IJSRuntime>(new ModuleJsRuntime(module));
        var cut = RenderTabs();

        cut.Find("#nav-tab-t1").FocusIn();
        await DisposeComponentsAsync();
        await Renderer.Dispatcher.InvokeAsync(complete);
        await Renderer.Dispatcher.InvokeAsync(() => { });

        module.CallsAfterDispose.Should().BeEmpty();
        Renderer.UnhandledException.IsCompleted.Should().BeFalse("an exception after disposal would end a Blazor Server circuit");
    }

    [Fact]
    public async Task FailingScriptImport_KeysStillMoveAndActivate_AndTheFailureIsLoggedAndRetried()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var runtime = new ImportFailingJsRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var cut = RenderTabs(initial: "t1");

        cut.Find("#nav-tab-t1").FocusIn();
        cut.WaitForAssertion(() => runtime.ImportAttempts.Should().Be(1));
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("tab list"));

        cut.Find("#nav-tab-t1").KeyDown(Key.Right);
        cut.Find("#nav-tab-t2").KeyDown(Key.End);
        cut.Find("#nav-tab-t3").KeyDown(Key.Right);

        _clicked.Should().Equal("t2", "t3", "t1");

        cut.Find("#nav-tab-t1").FocusIn();
        cut.WaitForAssertion(() => runtime.ImportAttempts.Should().Be(2, "a failure is not remembered"));

        var dispose = async () => await DisposeComponentsAsync();
        await dispose.Should().NotThrowAsync();
    }

    // The tabs of a nav bar that renders them from a list, as an app's own @foreach does, with each keyed by its id.
    private IRenderedComponent<MaviTabNavBar> RenderDynamicTabs(List<string> ids, string initial)
    {
        var cut = Render<MaviTabNavBar>(p => p
            .Add(x => x.Id, "nav")
            .Add(x => x.InitialActiveTabId, initial)
            .Add(x => x.OnTabClick, EventCallback.Factory.Create<TabClickEventArgs>(this, args => _clicked.Add(args.ButtonId)))
            .Add(x => x.ChildContent, ListedTabs(ids)));
        _references = ElementReferenceNames.Track(cut);
        return cut;
    }

    private static RenderFragment ListedTabs(IEnumerable<string> ids) => builder =>
    {
        foreach (var id in ids.ToList())
        {
            builder.OpenComponent<MaviTab>(0);
            builder.SetKey(id);
            builder.AddAttribute(1, nameof(MaviTab.Id), id);
            builder.AddAttribute(2, nameof(MaviTab.Title), id);
            builder.CloseComponent();
        }
    };

    // What the page's script reports: the element ids of the tab buttons in the order the page lists them.
    private static void PageListsTabs(BunitJSModuleInterop module, params string[] ids) =>
        module.Setup<string[]>("getTabOrder", _ => true).SetResult(ids.Select(id => $"nav-tab-{id}").ToArray());

    [Fact]
    public void TabInsertedInTheMiddleAfterTheFirstRender_KeysFollowThePageOrder()
    {
        var module = JSInterop.SetupModule(TABS_MODULE);
        var ids = new List<string> { "a", "b", "c" };
        var cut = RenderDynamicTabs(ids, "a");

        ids.Insert(1, "new");
        cut.Render(p => p.Add(x => x.ChildContent, ListedTabs(ids)));
        PageListsTabs(module, "a", "new", "b", "c");

        cut.Find("#nav-tab-a").KeyDown(Key.Right);
        _clicked.Should().Equal("new");

        cut.Find("#nav-tab-new").KeyDown(Key.End);
        _clicked.Should().Equal("new", "c");
        _references.LastFocused(JSInterop).Should().Be("nav-tab-c");

        cut.Find("#nav-tab-c").KeyDown(Key.Left);
        _clicked.Should().Equal("new", "c", "b");
    }

    [Fact]
    public void TabRemovedAfterTheFirstRender_KeysSkipIt()
    {
        var module = JSInterop.SetupModule(TABS_MODULE);
        var ids = new List<string> { "a", "b", "c" };
        var cut = RenderDynamicTabs(ids, "a");

        ids.Remove("b");
        cut.Render(p => p.Add(x => x.ChildContent, ListedTabs(ids)));
        PageListsTabs(module, "a", "c");

        cut.Find("#nav-tab-a").KeyDown(Key.Right);

        _clicked.Should().Equal("c");
        cut.FindAll("[role=tab]").Should().HaveCount(2);
    }

    [Fact]
    public void TabsReorderedAfterTheFirstRender_KeysFollowTheNewOrder()
    {
        var module = JSInterop.SetupModule(TABS_MODULE);
        var ids = new List<string> { "a", "b", "c" };
        var cut = RenderDynamicTabs(ids, "a");

        ids.Reverse();
        cut.Render(p => p.Add(x => x.ChildContent, ListedTabs(ids)));
        PageListsTabs(module, "c", "b", "a");

        cut.Find("#nav-tab-a").KeyDown(Key.Right);
        _clicked.Should().Equal("c");

        cut.Find("#nav-tab-c").KeyDown(Key.End);
        _clicked.Should().Equal("c", "a");
    }

    [Fact]
    public void TabOrderIsReadFromThePageOnlyWhenTheParentRendered()
    {
        var module = JSInterop.SetupModule(TABS_MODULE);
        var cut = RenderTabs(initial: "t1");
        PageListsTabs(module, "t1", "t2", "t3");

        cut.Find("#nav-tab-t1").KeyDown(Key.Right);
        cut.Find("#nav-tab-t2").KeyDown(Key.Right);

        module.Invocations["getTabOrder"].Should().BeEmpty("tabs register in page order until the parent renders again");

        cut.Render(p => p.Add(x => x.ElementSize, ElementSize.Large));
        cut.Find("#nav-tab-t3").KeyDown(Key.Right);
        cut.Find("#nav-tab-t1").KeyDown(Key.Right);

        module.Invocations["getTabOrder"].Should().HaveCount(1, "once after the parent rendered, not at every key");
    }

    [Fact]
    public void WithoutTheScript_InsertedTabKeepsRegistrationOrder_AndKeysStillWork()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        Services.AddSingleton<IJSRuntime>(new ImportFailingJsRuntime());
        var ids = new List<string> { "a", "b" };
        var cut = RenderDynamicTabs(ids, "a");

        ids.Add("c");
        cut.Render(p => p.Add(x => x.ChildContent, ListedTabs(ids)));

        cut.Find("#nav-tab-a").KeyDown(Key.End);

        _clicked.Should().Equal("c");
        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains("tab list"));
    }

    private static IEnumerable<string> Tabbables(IRenderedComponent<MaviTabNavBar> cut) =>
        cut.FindAll("[role=tab]").Where(tab => tab.GetAttribute("tabindex") == "0").Select(tab => tab.Id!.Replace("nav-tab-", ""));

    private IRenderedComponent<MaviTabNavBar> RenderTabs(
        string? initial = null,
        bool disabledFirst = false,
        bool disabledMiddle = false,
        bool disabledLast = false)
    {
        var cut = Render<MaviTabNavBar>(p => p
            .Add(x => x.Id, "nav")
            .Add(x => x.InitialActiveTabId, initial)
            .Add(x => x.OnTabClick, EventCallback.Factory.Create<TabClickEventArgs>(this, args => _clicked.Add(args.ButtonId)))
            .Add(x => x.ChildContent, Tabs(disabledMiddle, disabledFirst, disabledLast)));
        _references = ElementReferenceNames.Track(cut);
        return cut;
    }

    private static RenderFragment Tabs(bool disabledMiddle, bool disabledFirst = false, bool disabledLast = false, string prefix = "") => builder =>
    {
        var sequence = 0;

        foreach (var (id, disabled) in new[] { ("t1", disabledFirst), ("t2", disabledMiddle), ("t3", disabledLast) })
        {
            builder.OpenComponent<MaviTab>(sequence++);
            builder.AddAttribute(sequence++, nameof(MaviTab.Id), prefix + id);
            builder.AddAttribute(sequence++, nameof(MaviTab.Title), id.ToUpperInvariant());
            builder.AddAttribute(sequence++, nameof(MaviTab.Disabled), disabled);
            builder.CloseComponent();
        }
    };
}
