using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Components.DataDisplay.Icons;
using Maviray.Blazor.Components.Material.Components.Feedback;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Toastr = Maviray.Blazor.Components.Material.Components.Feedback.MaviToastr;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

public class MaviToastrTests : ComponentTestBase
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(5);

    private readonly List<string> _closed = [];
    private readonly FakeTimeProvider _time = new();

    public MaviToastrTests()
    {
        Services.AddSingleton<TimeProvider>(_time);
    }

    [Fact]
    public void Toast_ClosesAfterItsDuration()
    {
        RenderToastr(Toast("t1"));

        _time.Advance(Duration);

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void Toast_WithoutDuration_NeverCloses()
    {
        RenderToastr(new MaviToastNotification("t1", "Saved", "All good"));

        _time.Advance(TimeSpan.FromHours(1));

        _closed.Should().BeEmpty();
    }

    [Fact]
    public void Hover_PausesTimer()
    {
        var cut = RenderToastr(Toast("t1"));

        _time.Advance(TimeSpan.FromSeconds(3));
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));
        _closed.Should().BeEmpty();

        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(2));

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void FocusInside_PausesTimer()
    {
        var cut = RenderToastr(Toast("t1"));

        _time.Advance(TimeSpan.FromSeconds(3));
        ToastElement(cut, "t1").TriggerEvent("onfocusin", new FocusEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));
        _closed.Should().BeEmpty();

        ToastElement(cut, "t1").TriggerEvent("onfocusout", new FocusEventArgs());
        _time.Advance(TimeSpan.FromSeconds(2));

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void FocusThenHoverEnds_StaysPausedWhileFocused()
    {
        var cut = RenderToastr(Toast("t1"));

        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onfocusin", new FocusEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));

        _closed.Should().BeEmpty();
        cut.Find(".mavi-toast-progress").ClassList.Should().Contain("[animation-play-state:paused]");
    }

    [Fact]
    public void HoverThenFocusEnds_StaysPausedWhileHovered()
    {
        var cut = RenderToastr(Toast("t1"));

        ToastElement(cut, "t1").TriggerEvent("onfocusin", new FocusEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onfocusout", new FocusEventArgs());
        _time.Advance(TimeSpan.FromSeconds(10));

        _closed.Should().BeEmpty();

        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(Duration);

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void Resumed_ToastKeepsOnlyItsRemainingTime()
    {
        var cut = RenderToastr(Toast("t1"));

        _time.Advance(TimeSpan.FromSeconds(3));
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());
        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());
        _time.Advance(TimeSpan.FromSeconds(1));
        _closed.Should().BeEmpty();

        _time.Advance(TimeSpan.FromSeconds(1));

        WaitForAssertion(() => _closed.Should().Equal("t1"));
    }

    [Fact]
    public void PausedToast_PausesProgressBar()
    {
        var cut = RenderToastr(Toast("t1"));
        cut.Find(".mavi-toast-progress").ClassList.Should().NotContain("[animation-play-state:paused]");

        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());

        cut.Find(".mavi-toast-progress").ClassList.Should().Contain("[animation-play-state:paused]");

        ToastElement(cut, "t1").TriggerEvent("onmouseleave", new MouseEventArgs());

        cut.Find(".mavi-toast-progress").ClassList.Should().NotContain("[animation-play-state:paused]");
    }

    [Fact]
    public void HiddenToast_StartsTimerWhenShown()
    {
        var first = Toast("t1") with { CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 1, TimeSpan.Zero) };
        var second = Toast("t2") with { CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) };
        var cut = RenderToastr(maxVisible: 1, first, second);

        _time.Advance(Duration);
        WaitForAssertion(() => _closed.Should().Equal("t1"));

        cut.Render(p => p.Add(x => x.Notifications, [second]));
        _time.Advance(TimeSpan.FromSeconds(4));
        _closed.Should().Equal("t1");

        _time.Advance(TimeSpan.FromSeconds(1));

        WaitForAssertion(() => _closed.Should().Equal("t1", "t2"));
    }

    [Fact]
    public void CloseButton_UsesXMarkIcon()
    {
        var cut = RenderToastr(Toast("t1"));

        var button = cut.Find("[data-toast-id='t1'] button");
        cut.FindComponents<MaviIcon>().Should().ContainSingle().Which.Instance.Name.Should().Be(IconName.XMark);
        button.QuerySelector("svg[data-icon='XMark']")!.GetAttribute("aria-hidden").Should().Be("true", "the icon adds nothing to the button's name");
        button.TextContent.Should().NotContain("✕");
        button.GetAttribute("aria-label").Should().Be("Close notification");
    }

    [Fact]
    public async Task Dispose_WhilePaused_DoesNotCallOnClose()
    {
        var cut = RenderToastr(Toast("t1"));
        ToastElement(cut, "t1").TriggerEvent("onmouseenter", new MouseEventArgs());

        await DisposeComponentsAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        _closed.Should().BeEmpty();
    }

    [Fact]
    public async Task Dispose_WhileRunning_DoesNotCallOnClose()
    {
        RenderToastr(Toast("t1"));

        await DisposeComponentsAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        _closed.Should().BeEmpty();
    }

    private static MaviToastNotification Toast(string id) =>
        new(id, "Saved", "All good", Duration: Duration, ShowProgress: true);

    private static AngleSharp.Dom.IElement ToastElement(IRenderedComponent<Toastr> cut, string id) =>
        cut.Find($"[data-toast-id='{id}']");

    private IRenderedComponent<Toastr> RenderToastr(params MaviToastNotification[] toasts) =>
        RenderToastr(5, toasts);

    private IRenderedComponent<Toastr> RenderToastr(int maxVisible, params MaviToastNotification[] toasts) =>
        Render<Toastr>(p => p
            .Add(x => x.Notifications, toasts)
            .Add(x => x.MaxVisible, maxVisible)
            .Add(x => x.OnClose, EventCallback.Factory.Create<string>(this, id => _closed.Add(id))));
}
