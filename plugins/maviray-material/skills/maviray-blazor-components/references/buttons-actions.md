# Buttons & Actions

Namespace `Maviray.Blazor.Components.Material.Components.Inputs`. Buttons derive
from `MaviButtonBase` → `MaviAttributesComponent`, so they carry `Id`, `Class`,
`Style`, `Title`, and splat unmatched HTML attributes via `AdditionalAttributes`.

---

## MaviButton

Standard button. Renders `Title` as its visible label, supports start/end icons,
and shows a spinner while an async `OnClick` runs. Small, Regular and Large are
32, 40 and 48px high with 13, 14 and 16px semibold labels. Filled buttons use
the role's fill with its on color (warning and accent take dark text; the
default filled button is dark grey with white text); outlined and text buttons
take their text and border from the role's text token, with the tonal color on
hover.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Button text (rendered inside a `<span>`). |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color (all twelve roles). |
| `ElementVariant` | `ElementVariant` | `Filled` | `Filled, Outlined, Text`. |
| `ElementSize` | `ElementSize` | `Regular` | `Small, Regular, Large`. |
| `TextTransform` | `TextTransform` | `Normal` | Casing (`Normal, UpperCase, LowerCase, Capitalize`). `Normal` shows the label as typed. |
| `ButtonRole` | `ButtonRole` | `Button` | `Button, Submit, Reset` → HTML `type`/`role`. |
| `Disabled` | `bool` | `false` | |
| `StartIcon` / `EndIcon` | `string?` | — | Icon CSS classes flanking the label. |
| `ShowSpinner` | `bool` | `false` | Show a spinner while the async `OnClick` runs. |
| `SpinnerText` | `string?` | — | Text shown beside the spinner. |
| `Width` | `string` | `"min-w-16"` | Width utility class. |
| `OnClick` | `EventCallback<MouseClickEventArgs>` | — | Click handler; the button self-disables (loading) while awaiting to prevent double-submit. |

```razor
<MaviButton Title="Save"
            ThemeColorScheme="ThemeColorScheme.Primary"
            ElementVariant="ElementVariant.Filled"
            ShowSpinner="true" SpinnerText="Saving…"
            OnClick="SaveAsync" />

<MaviButton Title="Submit" ButtonRole="ButtonRole.Submit"
            ThemeColorScheme="ThemeColorScheme.Primary" />
```

Use `ButtonRole.Submit` inside an `EditForm` to trigger `OnValidSubmit`.

---

## MaviButtonIcon

Circular icon-only button. `Title` is its tooltip and accessible name, so always
set it. It is also the place for a clickable icon: `MaviIcon` has no click
handler.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Icon` | `string?` | — | Your own icon font class (e.g. `"lni lni-xmark"`). |
| `Name` | `IconName?` | — | A bundled `MaviIcon`, drawn when `Icon` is empty (16, 24 or 32px for Small, Regular, Large). |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color. |
| `ElementVariant` | `ElementVariant` | `Filled` | `Filled, Outlined, Text`. |
| `ElementSize` | `ElementSize` | `Regular` | Small (w-8), Regular (w-10), Large (w-14). |
| `Disabled` | `bool` | `false` | |
| `ButtonRole` | `ButtonRole` | `Button` | |
| `OnClick` | `EventCallback<MouseClickEventArgs>` | — | Click handler. |

```razor
<MaviButtonIcon Name="IconName.Trash"
                ElementVariant="ElementVariant.Text"
                ThemeColorScheme="ThemeColorScheme.Alert"
                OnClick="DeleteAsync" Title="Delete" />
```

---

## MaviButtonGroup

A segmented row of buttons, either data-driven (`Buttons`) or `ChildContent`.
Inherits `MaviAttributesComponent`. Heights and label sizes match `MaviButton`
(32, 40 and 48px; 13, 14 and 16px semibold).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Buttons` | `List<ButtonModel>?` | — | Data-driven buttons (id, title, start/end icon, disabled). |
| `ChildContent` | `RenderFragment?` | — | Alternative to `Buttons`. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Shared color. |
| `ElementVariant` | `ElementVariant` | `Filled` | `Filled, Outlined, Text`; controls joined-corner styling. |
| `ElementSize` | `ElementSize` | `Regular` | |
| `TextTransform` | `TextTransform` | `Normal` | |
| `Disabled` | `bool` | `false` | Disables the whole group. |
| `OnClick` | `EventCallback<MouseGroupClickEventArgs>` | — | Fires with the group id + clicked button id. |

`ButtonModel` (`…Core.Models.Buttons`): `Id`, `Title`, `StartIcon`, `EndIcon`,
`Disabled`.

```razor
<MaviButtonGroup ElementVariant="ElementVariant.Outlined"
                 Buttons="_viewModes"
                 OnClick="OnViewModeClick" />
```

---

## MaviLink

A themed navigation link — inherits Blazor's `NavLink` (so active-route matching
works) and styles it like a button/link. Every variant takes its text color
from the role's text token (`Filled` adds button padding and a tonal hover); it
shows the shared focus outline.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Href` | `string` | `""` | Target URL. |
| `Label` | `string?` | — | Link text. |
| `LeftIcon` / `RightIcon` | `RenderFragment?` | — | Icon slots. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color. |
| `ElementVariant` | `ElementVariant` | `Text` (default branch) | `Filled` = button-like; `Outlined` = underlined link; `Text` = plain colored link. |
| `ElementSize` | `ElementSize` | `Regular` | |
| `Badge` | `string?` | — | `data-badge` value (badge decoration). |
| `Width` | `string` | `"min-w-16"` | |
| `Disabled` | `bool` | `false` | Prevents navigation. |
| `OnClick` | `EventCallback<MouseClickEventArgs>` | — | Click handler. |
| `Title`, `Class`, `Style`, `Id` | | | As base. |

```razor
<MaviLink Href="/reports" Label="Reports"
          ElementVariant="ElementVariant.Text"
          ThemeColorScheme="ThemeColorScheme.Primary">
    <LeftIcon><i class="lni lni-bar-chart-4"></i></LeftIcon>
</MaviLink>
```
