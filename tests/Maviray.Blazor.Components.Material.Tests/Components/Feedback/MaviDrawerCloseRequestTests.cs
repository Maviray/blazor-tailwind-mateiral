using Maviray.Blazor.Components.Material.Components.Feedback;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     The ×, Escape, a click on the backdrop and a close the browser made by itself ask to close. CanClose answers; a
///     busy drawer, or one that is still waiting for an answer, ignores the request. An answer counts only for the
///     opening it was asked in, and Hide always closes.
/// </summary>
public class MaviDrawerCloseRequestTests : ComponentTestBase
{
    private const string DRAWER_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js";

    // One per call of CanClose, answered by the test.
    private readonly List<TaskCompletionSource<bool>> _answers = [];

    private readonly BunitJSModuleInterop _module;

    private int _closed;

    public MaviDrawerCloseRequestTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule(DRAWER_MODULE);
    }

    [Fact]
    public async Task CanCloseNo_StaysOpen_NoOnClosed()
    {
        var cut = await DisplayDrawer();

        await ClickClose(cut);
        _answers.Should().ContainSingle();
        await Answer(cut, 0, false);

        _closed.Should().Be(0);
        _module.Invocations["close"].Should().BeEmpty();
    }

    [Fact]
    public async Task CanCloseYes_Closes_OnClosedOnce()
    {
        var cut = await DisplayDrawer();

        await ClickClose(cut);
        await Answer(cut, 0, true);

        cut.WaitForAssertion(() => _module.Invocations["close"].Should().ContainSingle());
        _closed.Should().Be(1);
    }

    [Fact]
    public async Task EveryRequestKind_AsksCanClose()
    {
        var asked = 0;
        var cut = RenderDrawer(canClose: () =>
        {
            asked++;
            return Task.FromResult(true);
        });

        await Display(cut, 1);
        await ClickClose(cut);
        await Display(cut, 2);
        await SendEvent(cut, "oncancel");
        await Display(cut, 3);
        await SendEvent(cut, "onclose");

        asked.Should().Be(3);
        _closed.Should().Be(3);
    }

    [Fact]
    public async Task Busy_IgnoresEveryRequest_WithoutAsking()
    {
        var cut = RenderDrawer(busy: true);
        await Display(cut, 1);

        await ClickClose(cut);
        await SendEvent(cut, "oncancel");

        _answers.Should().BeEmpty();
        _module.Invocations["close"].Should().BeEmpty();

        cut.Render(p => p.Add(x => x.Busy, false));
        await ClickClose(cut);

        _answers.Should().ContainSingle();
    }

    [Fact]
    public async Task SecondRequest_WhileTheFirstIsPending_IsIgnored()
    {
        var cut = await DisplayDrawer();

        await ClickClose(cut);
        await ClickClose(cut);
        await SendEvent(cut, "oncancel");

        _answers.Should().ContainSingle();
    }

    [Fact]
    public async Task NoSpinner_WhileCanCloseRuns()
    {
        var cut = await DisplayDrawer();

        await ClickClose(cut);

        _answers.Should().ContainSingle();
        var busyBackdrop = cut.Find("dialog").FirstElementChild!.FirstElementChild!.Children[1].Children[0];
        busyBackdrop.ClassList.Should().Contain("hidden", "the app may open a confirmation dialog from CanClose");
    }

    [Fact]
    public async Task CanCloseThrows_CountsAsNo_AndTheNextRequestAsksAgain()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        var cut = await DisplayDrawer();

        await ClickClose(cut);
        await cut.InvokeAsync(() => _answers[0].SetException(new InvalidOperationException("app failed")));

        _closed.Should().Be(0);
        _module.Invocations["close"].Should().BeEmpty();
        logs.Entries.Should().Contain(entry => entry.Level >= LogLevel.Warning && entry.Message.Contains("drw"));

        await ClickClose(cut);

        _answers.Should().HaveCount(2);
    }

    [Fact]
    public async Task HideWhilePending_ThenYes_OnClosedOnce()
    {
        var cut = await DisplayDrawer();
        await ClickClose(cut);

        await cut.InvokeAsync(() => cut.Instance.Hide());
        await Answer(cut, 0, true);

        cut.WaitForAssertion(() => _module.Invocations["close"].Should().ContainSingle());
        _closed.Should().Be(1, "Hide closed it, and the late answer closes nothing");

        await Display(cut, 2);

        _module.Invocations["close"].Should().ContainSingle();
        _closed.Should().Be(1);
    }

    [Fact]
    public async Task HideAndDisplayWhilePending_OldAnswerDoesNothing_NewRequestAsks()
    {
        var cut = await DisplayDrawer();
        await ClickClose(cut);

        await cut.InvokeAsync(() => cut.Instance.Hide());
        await Display(cut, 2);
        await ClickClose(cut);

        _answers.Should().HaveCount(2, "the old request doesn't block the new opening's");

        await Answer(cut, 0, true);

        _closed.Should().Be(1, "only Hide closed it");
        _module.Invocations["close"].Should().ContainSingle();

        await ClickClose(cut);

        _answers.Should().HaveCount(2, "the new opening's request is still pending");

        await Answer(cut, 1, true);

        cut.WaitForAssertion(() => _module.Invocations["close"].Should().HaveCount(2));
        _closed.Should().Be(2);
    }

    [Fact]
    public async Task BrowserClosedIt_Refused_ShowsModalAgain()
    {
        var cut = await DisplayDrawer();

        await SendEvent(cut, "onclose");
        _answers.Should().ContainSingle();
        await Answer(cut, 0, false);

        cut.WaitForAssertion(() => _module.Invocations["showModal"].Should().HaveCount(2, "the drawer stays open"));
        _closed.Should().Be(0);
    }

    [Fact]
    public async Task BrowserClosedIt_ShowsModalAgain_WhileCanCloseDecides()
    {
        var isOpen = _module.Setup<bool>("isOpen", _ => true);
        var cut = await DisplayDrawer();

        // The script answers after the event, as it does in a browser, so the render that follows the event's first
        // await comes before the drawer knows the browser closed it.
        await SendEvent(cut, "onclose");
        await cut.InvokeAsync(() => isOpen.SetResult(false));

        cut.WaitForAssertion(() => _answers.Should().ContainSingle());
        cut.WaitForAssertion(() => _module.Invocations["showModal"].Should().HaveCount(2,
            "a dialog that CanClose opens in the drawer is on screen only when the drawer is"));
    }

    [Fact]
    public async Task DisposedWhilePending_ThenYes_RaisesNoOnClosed()
    {
        var cut = await DisplayDrawer();
        await ClickClose(cut);

        await DisposeComponentsAsync();
        await Answer(cut, 0, true);

        _closed.Should().Be(0, "disposal is not a close, and the late answer closes nothing");
    }

    [Fact]
    public async Task Hide_DoesNotAskCanClose()
    {
        var cut = await DisplayDrawer();

        await cut.InvokeAsync(() => cut.Instance.Hide());

        _answers.Should().BeEmpty();
        _closed.Should().Be(1);
        cut.WaitForAssertion(() => _module.Invocations["close"].Should().ContainSingle());
    }

    private Task<bool> AskCanClose()
    {
        var answer = new TaskCompletionSource<bool>();
        _answers.Add(answer);
        return answer.Task;
    }

    // A request that asks CanClose finishes only once the test answers, so the test doesn't await it. The round trip
    // through the renderer's dispatcher lets the request run up to CanClose.
    private static async Task ClickClose(IRenderedComponent<MaviDrawer> cut)
    {
        _ = cut.Find("dialog button[title=Close]").ClickAsync(new MouseEventArgs());
        await cut.InvokeAsync(() => { });
    }

    private static async Task SendEvent(IRenderedComponent<MaviDrawer> cut, string eventName)
    {
        _ = cut.Find("dialog").TriggerEventAsync(eventName, EventArgs.Empty);
        await cut.InvokeAsync(() => { });
    }

    // Answers on the renderer's dispatcher, where the drawer awaits CanClose, so the drawer goes on at once.
    private Task Answer(IRenderedComponent<MaviDrawer> cut, int index, bool canClose) =>
        cut.InvokeAsync(() => _answers[index].SetResult(canClose));

    private async Task Display(IRenderedComponent<MaviDrawer> cut, int showModalCalls)
    {
        await cut.InvokeAsync(() => cut.Instance.Display());
        cut.WaitForAssertion(() => _module.Invocations["showModal"].Should().HaveCount(showModalCalls));
    }

    private async Task<IRenderedComponent<MaviDrawer>> DisplayDrawer()
    {
        var cut = RenderDrawer();
        await Display(cut, 1);
        return cut;
    }

    private IRenderedComponent<MaviDrawer> RenderDrawer(Func<Task<bool>>? canClose = null, bool busy = false) =>
        Render<MaviDrawer>(p => p
            .Add(x => x.Id, "drw")
            .Add(x => x.Heading, "Settings")
            .Add(x => x.Busy, busy)
            .Add(x => x.CanClose, canClose ?? AskCanClose)
            .Add(x => x.OnClosed, () => _closed++)
            .AddChildContent("<p>Body text</p>"));
}
