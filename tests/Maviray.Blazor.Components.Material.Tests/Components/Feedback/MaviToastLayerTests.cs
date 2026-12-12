using Maviray.Blazor.Components.Core.Extensions;
using Maviray.Blazor.Components.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests.Components.Feedback;

/// <summary>
///     The toast layer is the stack of open dialogs. The toastr renders its toasts into the top one, so the toasts sit in
///     the browser's top layer with the dialog instead of beneath it.
/// </summary>
public class MaviToastLayerTests
{
    private readonly MaviToastLayer _layer = new();
    private readonly object _lower = new();
    private readonly object _upper = new();

    [Fact]
    public void Push_MakesItTop()
    {
        _layer.Top.Should().BeNull("no dialog is open");

        _layer.Push(_lower);

        _layer.Top.Should().BeSameAs(_lower);

        _layer.Push(_upper);

        _layer.Top.Should().BeSameAs(_upper);
    }

    [Fact]
    public void Remove_Top_RevealsTheOneBelow()
    {
        _layer.Push(_lower);
        _layer.Push(_upper);

        _layer.Remove(_upper);

        _layer.Top.Should().BeSameAs(_lower);

        _layer.Remove(_lower);

        _layer.Top.Should().BeNull();
    }

    [Fact]
    public void Remove_Lower_KeepsTopAndRaisesNoChange()
    {
        _layer.Push(_lower);
        _layer.Push(_upper);
        var changes = 0;
        _layer.Changed += () => changes++;

        _layer.Remove(_lower);

        _layer.Top.Should().BeSameAs(_upper);
        changes.Should().Be(0);

        _layer.Remove(_upper);

        _layer.Top.Should().BeNull("the lower dialog left the stack when it closed");
        changes.Should().Be(1);
    }

    [Fact]
    public void Remove_Unknown_DoesNothing()
    {
        _layer.Push(_lower);
        var changes = 0;
        _layer.Changed += () => changes++;

        _layer.Remove(new object());

        _layer.Top.Should().BeSameAs(_lower);
        changes.Should().Be(0);
    }

    [Fact]
    public void Changed_RaisedOnlyWhenTopChanges()
    {
        var tops = new List<object?>();
        _layer.Changed += () => tops.Add(_layer.Top);

        _layer.Push(_lower);
        _layer.Push(_upper);
        _layer.Remove(_lower);
        _layer.Remove(_lower);
        _layer.Remove(_upper);
        _layer.Remove(_upper);

        tops.Should().Equal(_lower, _upper, null);
    }

    [Fact]
    public void AddMaviComponents_RegistersItScoped()
    {
        using var provider = new ServiceCollection().AddMaviComponents().BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var layer = first.ServiceProvider.GetRequiredService<MaviToastLayer>();

        first.ServiceProvider.GetRequiredService<MaviToastLayer>().Should().BeSameAs(layer);
        second.ServiceProvider.GetRequiredService<MaviToastLayer>().Should().NotBeSameAs(layer, "each circuit has its own dialogs");
    }
}
