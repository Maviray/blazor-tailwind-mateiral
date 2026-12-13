using Bunit;
using Maviray.Blazor.Components.Material.Components.Editors.Wysiwyg;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Editors.Wysiwyg;

public class WysiwygEditorTests : ComponentTestBase
{
    private const string STORED_HTML = "<p>stored</p>";

    public WysiwygEditorTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void Renders_Toolbar_And_EditableSurface()
    {
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-wysiwyg-toolbar]").Count.Should().Be(1);

        var surface = cut.Find("[data-mavi-wysiwyg-surface]");
        surface.GetAttribute("contenteditable").Should().Be("true");
        surface.GetAttribute("role").Should().Be("textbox");
    }

    [Fact]
    public async Task GetContentAsync_ReturnsHtml_FromModule()
    {
        JSInterop.Setup<string>("getHtml", _ => true).SetResult("<p>hello</p>");

        var cut = Render<WysiwygEditor>();
        var html = await cut.Instance.GetContentAsync();

        html.Should().Be("<p>hello</p>");
    }

    [Fact]
    public async Task SetContentAsync_CallsModule_And_RaisesContentChanged()
    {
        JSInterop.SetupVoid("setHtml", _ => true).SetVoidResult();
        string? changed = null;

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, v => changed = v)));

        await cut.Instance.SetContentAsync("<p>abc</p>");

        changed.Should().Be("<p>abc</p>");
        JSInterop.VerifyInvoke("setHtml");
    }

    [Fact]
    public async Task Save_Invokes_OnSave_WithCurrentHtml()
    {
        JSInterop.Setup<string>("getHtml", _ => true).SetResult("<p>saved</p>");
        string? saved = null;

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.OnSave, EventCallback.Factory.Create<string>(this, v => saved = v)));

        await cut.Find("[data-mavi-wysiwyg-save]").ClickAsync(new());

        saved.Should().Be("<p>saved</p>");
    }

    [Fact]
    public async Task Refresh_WithProvider_LoadsReturnedHtml()
    {
        JSInterop.SetupVoid("setHtml", _ => true);

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.ShowRefreshButton, true)
            .Add(x => x.RefreshContentProvider, () => Task.FromResult<string?>("<p>fresh</p>")));

        await cut.Find("[data-mavi-wysiwyg-refresh]").ClickAsync(new());

        JSInterop.VerifyInvoke("setHtml");
        var invocation = JSInterop.Invocations["setHtml"].Last();
        invocation.Arguments[1].Should().Be("<p>fresh</p>");
    }

    [Fact]
    public async Task Refresh_WithNullProvider_ClearsSurface()
    {
        JSInterop.SetupVoid("setHtml", _ => true);

        var cut = Render<WysiwygEditor>(p => p.Add(x => x.ShowRefreshButton, true));

        await cut.Find("[data-mavi-wysiwyg-refresh]").ClickAsync(new());

        var invocation = JSInterop.Invocations["setHtml"].Last();
        invocation.Arguments[1].Should().Be(string.Empty);
    }

    [Fact]
    public async Task BoldButton_Invokes_Exec_Bold()
    {
        JSInterop.Setup<string>("exec", _ => true).SetResult("<b>x</b>");

        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-cmd='bold']").ClickAsync(new());

        var invocation = JSInterop.Invocations["exec"].Last();
        invocation.Arguments[1].Should().Be("bold");
    }

    [Fact]
    public void InlineGroup_Renders_AllFiveButtons()
    {
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-cmd='bold']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='italic']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='underline']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='strikeThrough']").Count.Should().Be(1);
        cut.FindAll("[data-mavi-cmd='removeFormat']").Count.Should().Be(1);
    }

    [Fact]
    public async Task StylePopover_Toggles_Open_And_Closed()
    {
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-popover='style']").Count.Should().Be(0);

        await cut.Find("[data-mavi-popover-toggle='style']").ClickAsync(new());
        cut.FindAll("[data-mavi-popover='style']").Count.Should().Be(1);

        await cut.Find("[data-mavi-popover-toggle='style']").ClickAsync(new());
        cut.FindAll("[data-mavi-popover='style']").Count.Should().Be(0);
    }

    [Theory]
    [InlineData("insertUnorderedList")]
    [InlineData("insertOrderedList")]
    public async Task ListButtons_Invoke_Exec(string command)
    {
        JSInterop.Setup<string>("exec", _ => true).SetResult("<ul></ul>");
        var cut = Render<WysiwygEditor>();

        await cut.Find($"[data-mavi-cmd='{command}']").ClickAsync(new());

        JSInterop.Invocations["exec"].Last().Arguments[1].Should().Be(command);
    }

    [Fact]
    public async Task AlignCenter_Invokes_Exec_justifyCenter()
    {
        JSInterop.Setup<string>("exec", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='paragraph']").ClickAsync(new());
        await cut.Find("[data-mavi-cmd='justifyCenter']").ClickAsync(new());

        JSInterop.Invocations["exec"].Last().Arguments[1].Should().Be("justifyCenter");
    }

    [Fact]
    public async Task FontFamily_Selection_Invokes_setFontName()
    {
        JSInterop.Setup<string>("setFontName", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='font']").ClickAsync(new());
        await cut.Find("[data-mavi-font='Georgia']").ClickAsync(new());

        JSInterop.Invocations["setFontName"].Last().Arguments[1].Should().Be("Georgia");
    }

    [Fact]
    public async Task ForeColor_Selection_Invokes_setForeColor()
    {
        JSInterop.Setup<string>("setForeColor", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='color']").ClickAsync(new());
        await cut.Find("[data-mavi-forecolor='#e03131']").ClickAsync(new());

        JSInterop.Invocations["setForeColor"].Last().Arguments[1].Should().Be("#e03131");
    }

    [Fact]
    public async Task LinkDialog_Insert_Invokes_insertLink()
    {
        JSInterop.Setup<string>("insertLink", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());
        cut.Find("[data-mavi-link-url]").Input("https://example.com");
        cut.Find("[data-mavi-link-text]").Input("Example");
        await cut.Find("[data-mavi-link-insert]").ClickAsync(new());

        var inv = JSInterop.Invocations["insertLink"].Last();
        inv.Arguments[1].Should().Be("https://example.com");
        inv.Arguments[2].Should().Be("Example");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JavaScript:alert(1)")]
    [InlineData(" javascript:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    public async Task LinkDialog_RefusesScriptUrls(string url)
    {
        JSInterop.Setup<string>("insertLink", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());
        cut.Find("[data-mavi-link-url]").Input(url);
        await cut.Find("[data-mavi-link-insert]").ClickAsync(new());

        JSInterop.Invocations.Identifiers.Should().NotContain("insertLink");
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("mailto:someone@example.com")]
    [InlineData("/docs/page")]
    [InlineData("#section")]
    public async Task LinkDialog_InsertsSafeUrls(string url)
    {
        JSInterop.Setup<string>("insertLink", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='link']").ClickAsync(new());
        cut.Find("[data-mavi-link-url]").Input(url);
        await cut.Find("[data-mavi-link-insert]").ClickAsync(new());

        JSInterop.Invocations["insertLink"].Last().Arguments[1].Should().Be(url);
    }

    [Fact]
    public async Task PickingImage_Embeds_Base64_Via_insertImage()
    {
        JSInterop.Setup<string>("insertImage", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        var file = InputFileContent.CreateFromText("PNGDATA", "pic.png", contentType: "image/png");
        cut.FindComponent<InputFile>().UploadFiles(file);

        cut.WaitForAssertion(() => JSInterop.Invocations.Identifiers.Should().Contain("insertImage"));

        JSInterop.Invocations["insertImage"].Last().Arguments[1]!.ToString()
            .Should().Be("data:image/png;base64,UE5HREFUQQ==");
    }

    [Fact]
    public async Task TableGrid_Insert_Invokes_insertTable_WithDimensions()
    {
        JSInterop.Setup<string>("insertTable", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='table']").ClickAsync(new());
        await cut.Find("[data-mavi-table-cell='3x4']").ClickAsync(new());

        var inv = JSInterop.Invocations["insertTable"].Last();
        inv.Arguments[1].Should().Be(3); // rows
        inv.Arguments[2].Should().Be(4); // cols
    }

    [Fact]
    public async Task CodeView_Toggle_Shows_RawHtml_Textarea()
    {
        JSInterop.Setup<string>("getHtml", _ => true).SetResult("<p>raw</p>");
        JSInterop.SetupVoid("setHtml", _ => true);
        var cut = Render<WysiwygEditor>();

        cut.FindAll("[data-mavi-wysiwyg-codearea]").Count.Should().Be(0);

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        var textarea = cut.Find("[data-mavi-wysiwyg-codearea]");
        textarea.GetAttribute("value").Should().Contain("<p>raw</p>");

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        JSInterop.VerifyInvoke("setHtml");
    }

    [Fact]
    public async Task Fullscreen_Toggle_Adds_FixedInset_Class()
    {
        JSInterop.SetupVoid("toggleFullscreen", _ => true);
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-wysiwyg-fullscreen]").ClickAsync(new());

        cut.Find("[data-mavi-wysiwyg-root]").GetAttribute("class").Should().Contain("fixed");
    }

    [Fact]
    public void ReadOnly_Hides_Toolbar_And_Locks_Surface()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.ReadOnly, true));

        cut.Find("[data-mavi-wysiwyg-toolbar]").HasAttribute("hidden").Should().BeTrue();
        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("contenteditable").Should().Be("false");
    }

    [Fact]
    public async Task Disabled_Prevents_Exec()
    {
        JSInterop.Setup<string>("exec", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Disabled, true));

        // When Disabled the toolbar still renders (only ReadOnly hides it), but every
        // command handler guards on IsInteractive, so clicking Bold must not call exec.
        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("contenteditable").Should().Be("false");
        await cut.Find("[data-mavi-cmd='bold']").ClickAsync(new());
        JSInterop.Invocations.Identifiers.Should().NotContain("exec");
    }

    [Fact]
    public async Task Disabled_Prevents_Save()
    {
        JSInterop.Setup<string>("getHtml", _ => true).SetResult("<p>x</p>");
        var saved = false;

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Disabled, true)
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.OnSave, EventCallback.Factory.Create<string>(this, _ => saved = true)));

        await cut.Find("[data-mavi-wysiwyg-save]").ClickAsync(new());

        saved.Should().BeFalse();
    }

    [Fact]
    public void FontSize_Toggle_ShowsDefaultSize()
    {
        var cut = Render<WysiwygEditor>();

        cut.Find("[data-mavi-popover-toggle='fontsize']").TextContent.Should().Contain("16px");
    }

    [Fact]
    public async Task FontSize_Selection_Invokes_setFontSize()
    {
        JSInterop.Setup<string>("setFontSize", _ => true).SetResult("");
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-popover-toggle='fontsize']").ClickAsync(new());
        await cut.Find("[data-mavi-fontsize='24']").ClickAsync(new());

        JSInterop.Invocations["setFontSize"].Last().Arguments[1].Should().Be("24px");
    }

    [Fact]
    public void Surface_HasDefaultAccessibleName_WhenNoTitle()
    {
        var cut = Render<WysiwygEditor>();

        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("aria-label").Should().Be("Rich text editor");
    }

    [Fact]
    public void Surface_UsesTitle_AsAccessibleName_WhenProvided()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Title, "Bio editor"));

        cut.Find("[data-mavi-wysiwyg-surface]").GetAttribute("aria-label").Should().Be("Bio editor");
    }

    // Start-up: the surface renders empty and receives Content only after "initialize" and "setHtml".
    // A planned JS call without a result stays pending, which holds the editor in that window.

    [Fact]
    public async Task GetContentAsync_WhileEditorStarts_ReturnsContent()
    {
        JSInterop.SetupVoid("initialize", _ => true);
        JSInterop.Setup<string>("getHtml", _ => true).SetResult(string.Empty);

        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);
    }

    [Fact]
    public async Task Save_WhileEditorStarts_SavesContent_AndKeepsTheBoundValue()
    {
        JSInterop.SetupVoid("initialize", _ => true);
        JSInterop.Setup<string>("getHtml", _ => true).SetResult(string.Empty);
        string? saved = null;
        var changes = new List<string?>();

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add))
            .Add(x => x.ShowSaveButton, true)
            .Add(x => x.OnSave, EventCallback.Factory.Create<string>(this, v => saved = v)));

        await cut.Find("[data-mavi-wysiwyg-save]").ClickAsync(new());

        saved.Should().Be(STORED_HTML);
        changes.Should().BeEmpty();
    }

    [Fact]
    public async Task CodeView_WhileEditorStarts_ShowsContent_AndSwitchingBackKeepsIt()
    {
        JSInterop.SetupVoid("initialize", _ => true);
        JSInterop.Setup<string>("getHtml", _ => true).SetResult(string.Empty);
        var changes = new List<string?>();

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());
        cut.Find("[data-mavi-wysiwyg-codearea]").GetAttribute("value").Should().Be(STORED_HTML);

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        changes.Should().BeEmpty();
        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);
    }

    [Fact]
    public async Task GetContentAsync_ReadsTheSurface_OnceStartupHasWrittenContent()
    {
        var writeStored = JSInterop.SetupVoid("setHtml", _ => true);
        JSInterop.Setup<string>("getHtml", _ => true).SetResult("<p>typed</p>");

        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);

        writeStored.SetVoidResult();
        string? html = null;
        await cut.InvokeAsync(async () => html = await cut.Instance.GetContentAsync());

        html.Should().Be("<p>typed</p>");
    }

    [Fact]
    public async Task Blur_WhileStartupWritesContent_KeepsTheBoundValue()
    {
        JSInterop.SetupVoid("setHtml", _ => true);
        var changes = new List<string?>();

        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, STORED_HTML)
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        // The browser reports the still-empty surface when it loses focus.
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync(string.Empty));

        changes.Should().BeEmpty();
        (await cut.Instance.GetContentAsync()).Should().Be(STORED_HTML);
    }

    [Fact]
    public async Task SetContentAsync_WhileStartupWritesContent_LeavesTheNewContentOnTheSurface()
    {
        var writeStored = JSInterop.SetupVoid("setHtml", call => Equals(call.Arguments[1], STORED_HTML));
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        await cut.InvokeAsync(() => cut.Instance.SetContentAsync("<p>new</p>"));
        writeStored.SetVoidResult();
        await cut.InvokeAsync(() => { });

        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>new</p>");
    }

    [Fact]
    public async Task Dispose_WhileEditorStarts_DisposesTheModule_AndStopsStartup()
    {
        var initialize = JSInterop.SetupVoid("initialize", _ => true);
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, STORED_HTML));

        await DisposeComponentsAsync();
        initialize.SetVoidResult();
        await cut.InvokeAsync(() => { });

        JSInterop.Invocations.Identifiers.Should().Contain("dispose").And.NotContain("setHtml");
    }

    [Fact]
    public async Task CodeView_TextareaUsesFieldBorderTokens()
    {
        JSInterop.Setup<string>("getHtml", _ => true).SetResult("<p>raw</p>");
        JSInterop.SetupVoid("setHtml", _ => true);
        var cut = Render<WysiwygEditor>();

        await cut.Find("[data-mavi-wysiwyg-codeview]").ClickAsync(new());

        var classes = cut.Find("[data-mavi-wysiwyg-codearea]").ClassList;
        classes.Should().Contain(new[] { "border", "border-(--theme-light-six)", "focus:border-(--theme-light-six)", "focus:ring-0" });
        classes.Should().NotContain("outline-none");
    }

    [Fact]
    public async Task Editor_UsesRoleTokensOnly()
    {
        var cut = Render<WysiwygEditor>();

        foreach (var popover in new[] { "style", "paragraph", "font", "fontsize", "color", "link", "table" })
        {
            var toggle = cut.FindAll($"[data-mavi-popover-toggle='{popover}']");
            if (toggle.Count == 0) continue;
            await toggle[0].ClickAsync(new());
            RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
        }

        cut.Find("[data-mavi-table-cell='2x2']").MouseOver();
        RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup);
    }

    // The editor never writes its Content parameter: a parent re-render re-sends it and would reset the write.
    // It keeps the HTML it holds privately, and a Content the parent changes replaces that HTML.

    private static int SetHtmlCalls(BunitJSInterop js, string html) =>
        js.Invocations["setHtml"].Count(i => Equals(i.Arguments[1], html));

    [Fact]
    public async Task Edit_DoesNotWriteContentParameter()
    {
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, "<p>a</p>")
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));

        changes.Should().Equal("<p>b</p>");
        cut.Instance.Content.Should().Be("<p>a</p>");
    }

    [Fact]
    public async Task SameEditTwice_RaisesContentChangedOnce()
    {
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, "<p>a</p>")
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));

        changes.Should().Equal("<p>b</p>");
    }

    [Fact]
    public void ParentChangesContent_WritesItToTheSurface()
    {
        var changes = new List<string?>();
        var cut = Render<WysiwygEditor>(p => p
            .Add(x => x.Content, "<p>a</p>")
            .Add(x => x.ContentChanged, EventCallback.Factory.Create<string?>(this, changes.Add)));

        cut.Render(p => p.Add(x => x.Content, "<p>c</p>"));

        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>c</p>");
        changes.Should().BeEmpty();
    }

    // Links in the content take the primary text token, which keeps 4.5:1 on white; the numbered shades don't all do.
    [Fact]
    public void Stylesheet_ColorsLinksWithThePrimaryTextToken()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src",
            "Maviray.Blazor.Components.Material", "Components", "Editors", "Wysiwyg", "WysiwygEditor.razor.css"));

        css.Should().Contain("color: var(--theme-primary-text)");
        RoleShadeGuard.ShouldUseRoleTokensOnly(css);
    }

    [Fact]
    public void ParentChangesContent_WritesItSanitized()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>x</p><script>alert(1)</script>"));

        JSInterop.Invocations["setHtml"].Last().Arguments[1].Should().Be("<p>x</p>");
    }

    [Theory]
    [InlineData(nameof(JSDisconnectedException))]
    [InlineData(nameof(ObjectDisposedException))]
    public void ParentChangesContent_WhenTheCircuitIsGone_LogsNothing(string failure)
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        Exception gone = failure == nameof(JSDisconnectedException)
            ? new JSDisconnectedException("gone")
            : new ObjectDisposedException("module");
        JSInterop.SetupVoid("setHtml", call => Equals(call.Arguments[1], "<p>c</p>")).SetException(gone);
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>c</p>"));

        logs.Entries.Should().NotContain(entry => entry.Level >= LogLevel.Warning);
    }

    [Fact]
    public void ParentChangesContent_WhenTheScriptFails_LogsTheError()
    {
        var logs = new CapturingLoggerProvider();
        Services.AddSingleton<ILoggerProvider>(logs);
        JSInterop.SetupVoid("setHtml", call => Equals(call.Arguments[1], "<p>c</p>")).SetException(new JSException("broken"));
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>c</p>"));

        logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Error && entry.Message.Contains("broken"));
    }

    [Fact]
    public async Task BoundEcho_WritesNothing()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));
        var before = JSInterop.Invocations["setHtml"].Count;

        cut.Render(p => p.Add(x => x.Content, "<p>b</p>"));

        JSInterop.Invocations["setHtml"].Count.Should().Be(before);
    }

    [Fact]
    public async Task UnboundRerender_KeepsTheEdit()
    {
        var cut = Render<WysiwygEditor>(p => p.Add(x => x.Content, "<p>a</p>"));
        var startup = SetHtmlCalls(JSInterop, "<p>a</p>");
        await cut.InvokeAsync(() => cut.Instance.OnEditorBlurAsync("<p>b</p>"));

        cut.Render(p => p.Add(x => x.Content, "<p>a</p>"));

        SetHtmlCalls(JSInterop, "<p>a</p>").Should().Be(startup);
    }
}
