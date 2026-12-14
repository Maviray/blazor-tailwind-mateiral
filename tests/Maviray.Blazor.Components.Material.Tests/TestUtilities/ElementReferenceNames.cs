using AngleSharp.Dom;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     Names the elements a component captured with <c>@ref</c>, so a test can tell which element a <c>FocusAsync</c>
///     call or a script call went to. bUnit prints an element's reference id only in the render that inserts the
///     element, so the names are noted after every render. A menu item is named by its text; any other element by its
///     id, else its <c>aria-label</c>, else its role, else its tag and classes, such as <c>DIV relative inline-block</c>.
/// </summary>
internal sealed class ElementReferenceNames
{
    private const string FOCUS = "Blazor._internal.domWrapper.focus";

    private readonly Dictionary<string, string> _names = [];

    private ElementReferenceNames()
    {
    }

    public static ElementReferenceNames Track<TComponent>(IRenderedComponent<TComponent> cut) where TComponent : IComponent
    {
        var names = new ElementReferenceNames();
        names.Note(cut.FindAll("[blazor\\:elementreference]"));
        cut.OnMarkupUpdated += (_, _) => names.Note(cut.FindAll("[blazor\\:elementreference]"));
        return names;
    }

    /// <summary>The name of the element the last <c>FocusAsync</c> call went to.</summary>
    public string LastFocused(BunitJSInterop jsInterop)
    {
        var focusCalls = jsInterop.Invocations[FOCUS];
        focusCalls.Should().NotBeEmpty("an element should have been focused");

        return NameOf(focusCalls[^1].Arguments[0]);
    }

    /// <summary>The name of the element <paramref name="reference" /> refers to, such as a script call's argument.</summary>
    public string NameOf(object? reference)
    {
        var id = reference.Should().BeOfType<ElementReference>().Subject.Id;

        return _names.Should().ContainKey(id).WhoseValue;
    }

    /// <summary>How many <c>FocusAsync</c> calls were made.</summary>
    public static int FocusCalls(BunitJSInterop jsInterop) => jsInterop.Invocations[FOCUS].Count;

    /// <summary>
    ///     Whether the <c>FocusAsync</c> call at <paramref name="index" /> asked the browser not to scroll the element into
    ///     view. A negative index counts from the last call, so -1 is the last.
    /// </summary>
    public static bool PreventedScroll(BunitJSInterop jsInterop, int index = -1)
    {
        var focusCalls = jsInterop.Invocations[FOCUS];
        var call = focusCalls[index < 0 ? focusCalls.Count + index : index];

        return call.Arguments.Count > 1 && call.Arguments[1] is true;
    }

    private void Note(IEnumerable<IElement> elements)
    {
        foreach (var element in elements)
        {
            var id = element.GetAttribute("blazor:elementreference");

            if (!string.IsNullOrEmpty(id))
            {
                _names[id] = element.GetAttribute("role") == "menuitem" ? element.TextContent.Trim() : Describe(element);
            }
        }
    }

    private static string Describe(IElement element)
    {
        if (!string.IsNullOrEmpty(element.Id))
            return element.Id;

        return element.GetAttribute("aria-label")
               ?? element.GetAttribute("role")
               ?? $"{element.TagName} {element.GetAttribute("class")}".Trim();
    }
}
