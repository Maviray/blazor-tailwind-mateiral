using Maviray.Blazor.Components.Material.Components.Inputs;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     The comboboxes share one loader for their script. The script only improves them, so a failure is reported
///     and never thrown, and a failed import is not kept: the next use imports again.
/// </summary>
public class ComboboxScriptTests : ComponentTestBase
{
    private const string MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDropDownJsInterop.js";

    private readonly List<JSException> _failures = [];

    [Fact]
    public async Task Module_IsImportedOnce()
    {
        var module = JSInterop.SetupModule(MODULE);
        module.Mode = JSRuntimeMode.Loose;
        var script = new ComboboxScript(JSInterop.JSRuntime, _failures.Add);

        (await script.TryRunAsync(m => m.InvokeVoidAsync("initializeCombobox"))).Should().BeTrue();
        (await script.TryRunAsync(m => m.InvokeVoidAsync("initializeCombobox"))).Should().BeTrue();

        JSInterop.Invocations["import"].Should().ContainSingle();
        module.Invocations["initializeCombobox"].Should().HaveCount(2);
        _failures.Should().BeEmpty();
    }

    [Fact]
    public async Task FailedImport_IsReported_AndTheNextUseImportsAgain()
    {
        var runtime = new ImportFailingJsRuntime();
        var script = new ComboboxScript(runtime, _failures.Add);

        (await script.TryRunAsync(_ => ValueTask.CompletedTask)).Should().BeFalse();
        (await script.TryRunAsync(_ => ValueTask.CompletedTask)).Should().BeFalse();

        runtime.ImportAttempts.Should().Be(2);
        _failures.Should().HaveCount(2);

        var dispose = async () => await script.DisposeAsync(_ => ValueTask.CompletedTask);
        await dispose.Should().NotThrowAsync("a script that never loaded has nothing to clean up");
        _failures.Should().HaveCount(2);
    }

    // A module can be disposed while a call to it is still on its way, as when its component goes. A later call
    // finds it gone, as after a closed circuit: it neither throws, which would end a Blazor Server circuit, nor is it
    // reported as a script failure.
    [Fact]
    public async Task DisposedModule_IsIgnored_NeitherThrownNorReported()
    {
        var module = new DisposableJsModule();
        var script = new ComboboxScript(new ModuleJsRuntime(module), _failures.Add);
        (await script.TryRunAsync(m => m.InvokeVoidAsync("initializeCombobox"))).Should().BeTrue();
        await script.DisposeAsync(m => m.InvokeVoidAsync("disposeCombobox"));
        module.IsDisposed.Should().BeTrue();

        var ran = true;
        var run = async () => ran = await script.TryRunAsync(m => m.InvokeVoidAsync("initializeCombobox"));
        await run.Should().NotThrowAsync();
        ran.Should().BeFalse("nothing ran");

        var disposeAgain = async () => await script.DisposeAsync(m => m.InvokeVoidAsync("disposeCombobox"));
        await disposeAgain.Should().NotThrowAsync();

        module.CallsAfterDispose.Should().Equal("initializeCombobox", "disposeCombobox");
        _failures.Should().BeEmpty();
    }

    // On Blazor Server a call made while the client is away times out after a minute, and its task ends canceled. The
    // client may still come back, so the timeout is treated like a circuit that is gone: neither thrown, which out of
    // a component's DisposeAsync would end the circuit, nor reported as a script failure.
    [Fact]
    public async Task TimedOutCalls_AreNeitherThrownNorReported()
    {
        var runtime = new ThrowingJsRuntime(new TaskCanceledException());
        var script = new ComboboxScript(runtime, _failures.Add);

        var ran = true;
        var run = async () => ran = await script.TryRunAsync(m => m.InvokeVoidAsync("initializeCombobox"));
        await run.Should().NotThrowAsync();
        ran.Should().BeFalse("nothing ran");

        var dispose = async () => await script.DisposeAsync(m => m.InvokeVoidAsync("disposeCombobox"));
        await dispose.Should().NotThrowAsync();

        runtime.Calls.Should().Equal("initializeCombobox", "disposeCombobox", "dispose module");
        _failures.Should().BeEmpty();
    }

    [Fact]
    public async Task TimedOutImport_IsNeitherThrownNorReported_AndTheNextUseImportsAgain()
    {
        var runtime = new ThrowingJsRuntime(new TaskCanceledException()) { FailsImports = true };
        var script = new ComboboxScript(runtime, _failures.Add);

        var run = async () => (await script.TryRunAsync(_ => ValueTask.CompletedTask)).Should().BeFalse();
        await run.Should().NotThrowAsync();
        await run.Should().NotThrowAsync();

        runtime.Calls.Should().Equal("import", "import");
        _failures.Should().BeEmpty();
    }

    [Fact]
    public async Task FailingCleanup_IsReported_NotThrown()
    {
        var module = JSInterop.SetupModule(MODULE);
        module.Mode = JSRuntimeMode.Loose;
        module.SetupVoid("disposeCombobox", _ => true).SetException(new JSException("the script failed"));
        var script = new ComboboxScript(JSInterop.JSRuntime, _failures.Add);
        await script.TryRunAsync(_ => ValueTask.CompletedTask);

        var dispose = async () => await script.DisposeAsync(m => m.InvokeVoidAsync("disposeCombobox"));

        await dispose.Should().NotThrowAsync();
        _failures.Should().ContainSingle().Which.Message.Should().Be("the script failed");
    }
}
