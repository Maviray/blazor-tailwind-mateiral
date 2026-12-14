# Layout & Navigation

Surfaces (accordion, card, panel), tabs, menus, top nav bar, error handler.

---

## Surfaces  (`…Components.Surfaces`)

### MaviCard  (`MaviComponentBase`)

Titled container card.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Header text (base `Title`). |
| `ChildContent` | `RenderFragment?` | — | Body (padded). |
| `Width` | `string?` | `"w-96"` | Width class. |
| `ElementVariant` | `ElementVariant` | `Filled` | `Filled` (the role's fill with its on color, a darker title band), `Outlined` (light body, the role's tonal border and text token), `Text` (bordered light). |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color role (any of the twelve). |

### MaviPanel  (`MaviComponentBase`)

Bordered panel with a floating "fieldset-legend" style title.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Floating label at the top-left. |
| `ChildContent` | `RenderFragment?` | — | Body. |
| `ChildContentContainerCss` | `string?` | — | Classes for the body wrapper. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Border (the role's tonal color) and label (its text token). |

### MaviAccordion + MaviAccordionItem

`MaviAccordion` owns expand/collapse state and cascades itself to its items.
`MaviAccordionItem` must be nested inside a `MaviAccordion`. Each item's header is
an `<h3>` holding a button with `aria-expanded` and `aria-controls`; the open
body is a `role="region"` labelled by it. Borders and dividers use the role's
tonal color.

**`MaviAccordion`** (`MaviComponentBase`):

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `ChildContent` | `RenderFragment?` | — | The items. |
| `AllowMultiple` | `bool` | `false` | Allow several items open at once (default: single). |
| `Dividers` | `bool` | `true` | Thin dividers between items. |
| `ColorScheme` | `ThemeColorScheme` | `Default` | Header/detail tones (note: named `ColorScheme`, not `ThemeColorScheme`). |

**`MaviAccordionItem`** (`MaviComponentBase`):

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Summary title (base `Title`). |
| `SubTitle` | `string?` | — | Secondary summary line. |
| `Summary` | `RenderFragment?` | — | Custom summary markup instead of Title/SubTitle. |
| `ChildContent` | `RenderFragment?` | — | Expanded body. |
| `Disabled` | `bool` | `false` | |
| `DefaultExpanded` | `bool` | `false` | Start open. |
| `ExpandedChanged` | `EventCallback<bool>` | — | Fires after toggle. |
| `IsFirst` / `IsLast` | `bool` | `false` | Position hints for rounded-stack styling. |

```razor
<MaviAccordion ColorScheme="ThemeColorScheme.Primary" AllowMultiple="false">
    <MaviAccordionItem Title="Shipping" DefaultExpanded="true">
        Shipping details…
    </MaviAccordionItem>
    <MaviAccordionItem Title="Billing" SubTitle="Card on file">
        Billing details…
    </MaviAccordionItem>
</MaviAccordion>
```

---

## Tabs  (`…Components.Tabs`)

Compose `MaviTabNavBar` (owns the shared `MaviTabContext`, cascaded) with
`MaviTab` buttons, and pair each tab with a `MaviTabContent` panel keyed by tab id.

The tabs follow the WAI-ARIA APG tabs pattern with automatic activation:
`MaviTabNavBar` is a `role="tablist"`, each `MaviTab` a
`<button type="button" role="tab">` (so it never submits a form) with
`aria-selected`, `aria-controls` and a roving `tabindex`, and `MaviTabContent`
a `role="tabpanel"` labelled by its tab. The list is one tab stop; Left/Right
move to and select the previous/next enabled tab (wrapping), Home/End the
first/last; disabled tabs are skipped. The selected tab's text and its 2px
indicator use the role's text token, and the bar scrolls sideways when its
tabs don't fit. Element ids: the tab button is `{NavBarId}-tab-{Id}` and the
panel `{NavBarId}-panel-{Id}`; the tab's `Id` stays its key.

The tab bar's `Id`, `Class` and `Style` go on the tab list, `Class` after the
bar's own classes, so `Class` spaces or restyles the bar. The tabs sit in a
`div` inside the tab list that draws the bar's line, so a CSS rule for the tabs
selects `[role="tablist"] [role="tab"]`, not `[role="tablist"] > [role="tab"]`.

**`MaviTabNavBar`** (`MaviComponentBase`):

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `ChildContent` *(required)* | `RenderFragment` | — | The `MaviTab`s (and optionally content). |
| `InitialActiveTabId` | `string?` | — | Tab selected on first render. |
| `ElementSize` | `ElementSize` | `Regular` | Cascaded to tabs. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Cascaded accent. |
| `OnTabClick` | `EventCallback<TabClickEventArgs>` | — | Fires once per tab click or arrow-key move with the selected tab id (parent re-renders don't add duplicate calls). |

**`MaviTab`** (`MaviComponentBase`): a tab button.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Tab label. |
| `Icon` | `string?` | — | Leading icon CSS class. |
| `Disabled` | `bool` | `false` | |
| `ShowTitleOnBreakpoint` | `ScreenSizeBreakpoint` | (always) | Hide the title below this breakpoint (icon-only on small screens). |
| `Id` | `string?` | GUID | The tab's key — reference it from `MaviTabContent.BoundToTabId` and `InitialActiveTabId`. The button's element id is `{NavBarId}-tab-{Id}`. |

**`MaviTabContent`** (`MaviComponentBase`): shows its `ChildContent` only when its
tab is active.

| Parameter | Type | Purpose |
|-----------|------|---------|
| `BoundToTabId` | `string?` | The `MaviTab.Id` this panel belongs to. |
| `Context` | `MaviTabContext?` | The nav bar's context (cascade or pass explicitly). |
| `ChildContent` | `RenderFragment?` | Panel content. |

```razor
<MaviTabNavBar InitialActiveTabId="tab-a" ThemeColorScheme="ThemeColorScheme.Primary">
    <MaviTab Id="tab-a" Title="Overview" Icon="lni lni-home-2" />
    <MaviTab Id="tab-b" Title="Details" />
</MaviTabNavBar>

<MaviTabContent BoundToTabId="tab-a" Context="_navBar.Context">Overview…</MaviTabContent>
```

> `MaviTabContext` (cascaded) carries `SelectedTabId`, `ElementSize`,
> `ThemeColorScheme`; clicking a tab sets `SelectedTabId` and raises `OnTabClicked`.

---

## Menus  (`…Components.Menus`)

### MaviMenuVertical  (`MenuBase` : `MaviComponentBase`)

Collapsible vertical sidebar menu. Items are pulled from a delegate and may be
flat items or expandable groups. Collapses/expands in response to a
`CircuitStateService` button event (`ElementConstants.Button.TOGGLE_SIDE_NAV_BAR`).

It is navigation: a `<nav id="{Id}" aria-label="{AriaLabel}">` holding a list.
An item with `NavigateTo` is a real link (`<a href>`) that navigates by itself;
any other item is a `<button type="button">`, and a group is a button with
`aria-expanded` and `aria-controls` naming its sub-list. The active link
carries `aria-current="page"`: the item with `Selected` set, or, while none is,
the link whose path matches the current page (it follows
`NavigationManager.LocationChanged`). Items are ordinary tab stops (no arrow
keys). When collapsed, each item's text stays in the DOM as `sr-only`, so
items keep their names. In `DarkMode` it sets `--mavi-focus-color` to
light-one, so the focus outline stays visible on its dark surface.

It injects `ICircuitStateService` (`Maviray.Blazor.Components.Core.Services`),
which `AddMaviComponents()` does **not** register; without it rendering throws
`Cannot provide a value for property 'CircuitStateService'`. Register it in each
project that renders the menu:

```csharp
builder.Services.AddScoped<ICircuitStateService, CircuitStateService>();
```

To toggle the menu from a button elsewhere (e.g. a hamburger in `TopNavBar`),
inject the same service and call
`ReportClick(ElementConstants.Button.TOGGLE_SIDE_NAV_BAR)` (`ElementConstants` is in
`Maviray.Blazor.Components.Core.Constants`).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `PullMenuItems` | `Func<Task<IEnumerable<IMenuItem>>>?` | — | Async source of menu items. |
| `ElementSize` | `ElementSize` | `Regular` | Icon/label sizing. |
| `DarkMode` | `bool` | `false` | Dark palette (and a light focus outline). |
| `AriaLabel` | `string` | `"Main"` | Names the `<nav>`; give each menu on a page its own. |
| `HighLightColorHex` | `string?` | — | Highlight color for the selected item (hex). |
| `ItemClicked` | `EventCallback<MenuItem>` | — | Fires when a (non-group) item is clicked, links included. A link navigates by itself, so the handler must not call `NavigationManager.NavigateTo` for an item with `NavigateTo` (it would navigate twice). |

**Method:** `Task Refresh()` — re-pull items and re-render.

Item model (`…Components.Menus`): `MenuItem : MenuItemBase : IMenuItem` with
`Title, Icon, Key, Guid, Disabled, Selected, NavigateTo, RequireFullPageReload,
BadgeText, BadgeColor (ThemeColorScheme), Hidden`. `MenuItemGroup : MenuItemBase`
adds `Expanded` and `List<MenuItem> Items` for nested groups. A link with
`RequireFullPageReload` has `target="_top"`, so Blazor's router leaves it to
the browser, which loads the page. Clicking a link
doesn't set `Selected` (the address decides which link is current); items
without `NavigateTo` are marked `Selected` when clicked. Count pills
(`BadgeText`) use the role's tonal pair, or the fill pair in `DarkMode`.

### MaviDropDownMenu  (`MenuBase` : `MaviComponentBase`)

A menu button (WAI-ARIA APG) that opens a menu of `MenuItem`s. An item with
`NavigateTo` is a real link that navigates by itself, so an `ItemClicked`
handler must not call `NavigationManager.NavigateTo` for it (it would navigate
twice); with `RequireFullPageReload` the link has `target="_top"` and the
browser loads the page. A `Disabled` item can be focused but does nothing.
Enter, Space, Down or a click opens the menu on its first item, Up on its last;
Down/Up cycle through the items, Home/End go to the ends, and typed letters jump
to the next match. Choosing an item closes the menu and refocuses the button;
Escape does too, and Tab or an outside click closes it. A small script places
the open menu from its button, where a scrolling container can't clip it; a menu
taller than the room on its side is cut to that room and scrolls inside, and the
menu moves sideways to stay inside the window. The
button is `{Id}-button` and the menu `{Id}-menu`. It is drawn by `MaviMenuPopup`, which
apps can use directly with a list of `MenuPopupItem` (`Text`, `Href`,
`RequireFullPageReload`, `Disabled`, `Title`) and `OnItemSelected` (the chosen
index).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `MenuItems` *(required)* | `IEnumerable<MenuItem>?` | — | The items. |
| `Title` | `string?` | — | Trigger button text (base `Title`). |
| `Width` | `string` | `"w-48"` | Trigger width. |
| `DropDownWidth` | `string` | `"w-64"` | Menu width. |
| `DisplayIcons` | `bool` | `false` | Show a chevron: down while closed, up while open. |
| `IconCollapsed` / `IconExpanded` | `string?` | `null` | An app's own icon font classes in place of the bundled chevrons. |
| `ShowIconAsTitle` | `bool` | `false` | Render a round icon-only button, named by `Title`. |
| `IconCss` | `string?` | — | Icon font classes of the icon in the round button. |
| `TrimToLength` | `int` | 30 | Truncate item titles (with "…"). |
| `DropDownHorizontalAlightment` | `ElementHorizontalAlignment` | `Left` | Menu alignment. |
| `ItemClicked` | `EventCallback<MenuItem>` | — | Fires with the chosen item (never a disabled one), links included. A link navigates by itself, so don't navigate here for an item with `NavigateTo`. |

```razor
<MaviDropDownMenu Title="Actions" MenuItems="_actions" ItemClicked="OnAction" />
```

---

## TopNavBar  (`…Components.NavBars`, `NavBarBase` : `MaviComponentBase`)

A three-slot top app bar (left / center / right). It has no background of its
own: give it one with `Class`. On a dark bar, also set
`[--mavi-focus-color:var(--theme-light-one)]` so the shared focus outline stays
visible on it.

| Parameter | Type | Purpose |
|-----------|------|---------|
| `LeftContent` / `CenterContent` / `RightContent` | `RenderFragment?` | The three regions (space-between layout). |
| `Class`, `Style`, `Id` | | As base. |

```razor
<TopNavBar Class="h-14 px-4 bg-(--theme-dark-nine) text-(--theme-light-one) [--mavi-focus-color:var(--theme-light-one)]">
    <LeftContent><span class="font-heading">MyApp</span></LeftContent>
    <RightContent><MaviButtonIcon Icon="lni lni-user-4" /></RightContent>
</TopNavBar>
```

---

## MaviErrorHandler  (`…Components.ErrorHandlers`, inherits `ErrorBoundary`)

A root error boundary. Wrap the app's routed content in it: on an unhandled
exception it logs the error and shows a friendly message plus a primary **Home**
button that recovers and navigates to `/`. Use in the layout/`Routes` around
`@Body`/`RouteView`.

| Member | Purpose |
|--------|---------|
| `ChildContent` | Content to guard (inherited from `ErrorBoundary`). |
| `RecoverAndRedirectToHome()` | Recovers the boundary and navigates home (wired to the Home button). |

```razor
<MaviErrorHandler>
    <Router AppAssembly="typeof(Program).Assembly">…</Router>
</MaviErrorHandler>
```
