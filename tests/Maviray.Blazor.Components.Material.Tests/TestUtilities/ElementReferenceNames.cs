using AngleSharp.Dom;

namespace Maviray.Blazor.Components.Material.Tests.TestUtilities;

/// <summary>
///     Names the elements a component captured with <c>@ref</c>, so a test can tell which element a <c>FocusAsync</c>
///     call went to. bUnit prints an element's reference id only in the render that inserts the element, so the names
///     are noted after every render. A menu item is named by its text; any other element by its id.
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

        var id = focusCalls[^1].Arguments[0].Should().BeOfType<ElementReference>().Subject.Id;

        return _names.Should().ContainKey(id).WhoseValue;
    }

    /// <summary>How many <c>FocusAsync</c> calls were made.</summary>
    public static int FocusCalls(BunitJSInterop jsInterop) => jsInterop.Invocations[FOCUS].Count;

    private void Note(IEnumerable<IElement> elements)
    {
        foreach (var element in elements)
        {
            var id = element.GetAttribute("blazor:elementreference");

            if (!string.IsNullOrEmpty(id))
            {
                _names[id] = element.GetAttribute("role") == "menuitem" ? element.TextContent.Trim() : element.Id ?? element.TagName;
            }
        }
    }
}
