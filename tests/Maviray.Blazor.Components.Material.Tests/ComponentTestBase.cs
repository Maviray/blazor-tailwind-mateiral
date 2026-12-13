using Maviray.Blazor.Components.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Blazor.Components.Material.Tests;

/// <summary>
///     Base class for all component tests that provides common setup and services.
/// </summary>
public abstract class ComponentTestBase : BunitContext
{
    protected ComponentTestBase()
    {
        // Register required services for all Maviray components
        Services.AddMaviComponents();

        Services.AddLogging();
    }

    /// <summary>
    ///     Runs <paramref name="assertion" /> until it passes, for up to two seconds, then lets its failure through.
    ///     bUnit's own <c>WaitForAssertion</c> checks again only after a render, and work that ends off the renderer, such
    ///     as a toast's timer calling <c>OnClose</c>, may not render anything.
    /// </summary>
    protected static void WaitForAssertion(Action assertion)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);

        while (true)
        {
            try
            {
                assertion();
                return;
            }
            catch when (DateTime.UtcNow < deadline)
            {
                Thread.Sleep(10);
            }
        }
    }
}