using Maviray.Blazor.Components.Material.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     A disposed input must not stay attached to the form's EditContext: the form outlives
///     conditionally rendered fields, so every leaked handler keeps a dead component alive
///     and is invoked on each later validation.
/// </summary>
public class InputDisposalTests : ComponentTestBase
{
    private const string DATE_PICKER_MODULE = "./_content/Maviray.Blazor.Components.Material/js/maviDatePickerJsInterop.js";

    private readonly Model _model = new();
    private readonly EditContext _editContext;

    public InputDisposalTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _editContext = new(_model);
    }

    [Fact]
    public async Task StringInput_DetachesFromEditContext_WhenDisposed()
    {
        Render<MaviInputString>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Value, _model.Name)
            .Add(x => x.ValueExpression, () => _model.Name));

        await DisposeComponentsAsync();

        AssertNoEditContextHandlers();
    }

    [Fact]
    public async Task NumberInput_DetachesFromEditContext_WhenDisposed()
    {
        Render<MaviInputNumber<int>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Value, _model.Count)
            .Add(x => x.ValueExpression, () => _model.Count));

        await DisposeComponentsAsync();

        AssertNoEditContextHandlers();
    }

    [Fact]
    public async Task Dropdown_DetachesFromEditContext_WhenDisposed()
    {
        Render<MaviDropdown<string, string>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Items, ["a", "b"])
            .Add(x => x.Value, _model.Name)
            .Add(x => x.ValueExpression, () => _model.Name));

        await DisposeComponentsAsync();

        AssertNoEditContextHandlers();
    }

    [Fact]
    public async Task DateInput_DetachesFromEditContext_WhenDisposed()
    {
        Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Value, _model.Date)
            .Add(x => x.ValueExpression, () => _model.Date));

        await DisposeComponentsAsync();

        AssertNoEditContextHandlers();
    }

    [Fact]
    public async Task DateInput_Dispose_ToleratesDisconnectedCircuit()
    {
        var module = JSInterop.SetupModule(DATE_PICKER_MODULE);
        module.SetupVoid("disposeDatePicker", _ => true).SetException(new JSDisconnectedException("Circuit is gone."));

        var cut = Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Value, _model.Date)
            .Add(x => x.ValueExpression, () => _model.Date));

        // Open the calendar so there is a click listener to detach at disposal.
        cut.Find("button[aria-label='Choose date']").Click();
        cut.WaitForAssertion(() => module.Invocations["initializeDatePicker"].Should().HaveCount(1));

        await DisposeComponentsAsync();

        // The renderer reports disposal failures here instead of throwing them.
        module.Invocations["disposeDatePicker"].Should().HaveCount(1);
        Renderer.UnhandledException.IsCompleted.Should().BeFalse();
    }

    // On Blazor Server a call made while the client is away times out after a minute, and its task ends canceled. The
    // renderer ignores that on render and event paths, but out of DisposeAsync it ends the circuit the user is about
    // to reconnect to; here it would also skip detaching the field from the form.
    [Fact]
    public async Task DateInput_DisposedWhileTheClientIsAway_DoesNotEndTheCircuit_AndDetachesFromEditContext()
    {
        var runtime = new ThrowingJsRuntime(new TaskCanceledException());
        Services.AddSingleton<IJSRuntime>(runtime);

        var cut = Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(_editContext)
            .Add(x => x.Value, _model.Date)
            .Add(x => x.ValueExpression, () => _model.Date));

        // Opening the calendar loads the script, whose calls then time out.
        cut.Find("button[aria-label='Choose date']").Click();
        runtime.Calls.Should().Contain("initializeDatePicker");

        await DisposeComponentsAsync();

        Renderer.UnhandledException.IsCompleted.Should().BeFalse("a cancellation out of DisposeAsync would end a Blazor Server circuit");
        runtime.Calls.Should().Contain("dispose module");
        AssertNoEditContextHandlers();
    }

    private void AssertNoEditContextHandlers()
    {
        EventSubscriptions.Count(_editContext, nameof(EditContext.OnValidationStateChanged)).Should().Be(0);
        EventSubscriptions.Count(_editContext, nameof(EditContext.OnFieldChanged)).Should().Be(0);
    }

    private sealed class Model
    {
        public string Name { get; } = string.Empty;
        public DateTime Date { get; }
        public int Count { get; }
    }
}
