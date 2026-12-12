using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Core.EventArgs;

namespace Maviray.Blazor.Components.Material.Components.Tabs;

public class MaviTabContext
{
    private readonly List<MaviTab> _tabs = [];
    private bool _allTabsRendered;

    public string? NavBarId { get; set; }
    public string? SelectedTabId { get; set; }
    public ElementSize ElementSize { get; set; }
    public ThemeColorScheme ThemeColorScheme { get; set; }

    public event EventHandler<TabClickEventArgs>? OnTabClicked;

    /// <summary>Raised once the tabs of the nav bar have rendered, so each can tell whether it is the one in the tab order.</summary>
    internal event Action? TabsRendered;

    public void OnTabClick(MouseClickEventArgs args)
    {
        SelectedTabId = args.ButtonId;
        OnTabClicked?.Invoke(this, new(NavBarId, args.ButtonId, args));
    }

    /// <summary>
    ///     The id of the panel of a tab. It follows from the nav bar and the tab's own id, so the tab and its panel agree
    ///     on it, it is the same in every render, and two nav bars never share one.
    /// </summary>
    internal string PanelId(string? tabId) => $"{NavBarId}-panel-{tabId}";

    /// <summary>
    ///     The id of a tab's button in the page. It follows from the nav bar and the tab's own id, which is the key that
    ///     <see cref="OnTabClicked" /> reports, so two nav bars that use the same tab ids never share an element id.
    /// </summary>
    internal string TabDomId(string? tabId) => $"{NavBarId}-tab-{tabId}";

    /// <summary>
    ///     Puts the tabs in the order of <paramref name="domIds" />, the element ids of the tab buttons as the page lists
    ///     them. A tab the list doesn't name keeps its place after the others.
    /// </summary>
    internal void ApplyOrder(IReadOnlyList<string> domIds)
    {
        var position = new Dictionary<string, int>();

        for (var index = 0; index < domIds.Count; index++)
        {
            position.TryAdd(domIds[index], index);
        }

        var ordered = _tabs.OrderBy(tab => position.GetValueOrDefault(TabDomId(tab.Id), int.MaxValue)).ToList();

        _tabs.Clear();
        _tabs.AddRange(ordered);

        TabsRendered?.Invoke();
    }

    internal void Register(MaviTab tab) => _tabs.Add(tab);

    internal void Unregister(MaviTab tab)
    {
        _tabs.Remove(tab);

        if (_allTabsRendered)
        {
            TabsRendered?.Invoke();
        }
    }

    internal void NotifyTabsRendered()
    {
        _allTabsRendered = true;
        TabsRendered?.Invoke();
    }

    /// <summary>
    ///     Whether the tab is in the tab order: the selected tab, or the first enabled tab while none that can be
    ///     reached is selected. Every other tab is reached with the arrow keys. While the tabs render one after the
    ///     other, a selected tab that isn't registered yet is assumed to be a later one.
    /// </summary>
    internal bool IsInTabOrder(MaviTab tab)
    {
        var selected = _tabs.FirstOrDefault(candidate => candidate.Id == SelectedTabId);

        if (selected is null && !_allTabsRendered && !string.IsNullOrWhiteSpace(SelectedTabId))
            return false;
        var anchor = selected is { Disabled: false } ? selected : _tabs.FirstOrDefault(candidate => !candidate.Disabled);

        return ReferenceEquals(anchor, tab);
    }

    /// <summary>
    ///     The tab a key moves to from the selected tab: the next or previous enabled tab, wrapping at the ends, or the
    ///     first or last enabled tab. Null when the key isn't one of these or no tab is enabled.
    /// </summary>
    internal MaviTab? TabFor(string key)
    {
        var count = _tabs.Count;

        switch (key)
        {
            case "Home":
                return _tabs.FirstOrDefault(tab => !tab.Disabled);
            case "End":
                return _tabs.LastOrDefault(tab => !tab.Disabled);
            case "ArrowRight" or "ArrowLeft":
                var step = key == "ArrowRight" ? 1 : -1;
                var index = _tabs.FindIndex(tab => tab.Id == SelectedTabId);

                if (index < 0)
                {
                    index = step > 0 ? -1 : count;
                }

                for (var moved = 0; moved < count; moved++)
                {
                    index = (((index + step) % count) + count) % count;

                    if (!_tabs[index].Disabled)
                        return _tabs[index];
                }

                return null;
            default:
                return null;
        }
    }
}
