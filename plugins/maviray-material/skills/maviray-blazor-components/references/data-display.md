# Data Display: Badge, Chip, Icon

---

## MaviBadge  (`…Components.DataDisplay`, `MaviComponentBase`)

A small icon with an optional count pill (e.g. a notification count over an
icon). It renders a `<button type="button">` when it has an `OnClick` handler,
and a `<span>` otherwise. Its accessible name is the `Title`, visually hidden,
followed by the count, which is visible text.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Icon` | `string?` | — | Main icon CSS class (your own icon font). |
| `Text` | `string?` | — | Count pill text, top-right: 12px semibold on a pill at least 20px high. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | The pill's fill and on colors. |
| `ElementSize` | `ElementSize` | `Regular` | Icon size. |
| `OnClick` | `EventCallback<MouseClickEventArgs>` | — | Click handler; makes the badge a button. |
| `Title` | `string?` | — | Accessible name (visually hidden). Set it whenever the icon alone carries meaning. |
| `Class`, `Style`, `Id` | | | As base. |

```razor
<MaviBadge Icon="lni lni-bell-1" Text="3" Title="Notifications"
           ThemeColorScheme="ThemeColorScheme.Alert" OnClick="OpenNotifications" />
```

---

## MaviChip  (`…Components.Display`, `MaviComponentBase`)

A compact rounded tag/label with optional start/end icons. Text is 13, 14 or
16px semibold (Small, Regular, Large) with normal letter spacing. `Filled` uses
the role's fill with its on color; `Outlined` the role's text token for text
and border.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Text` | `string` | `""` | Chip label. |
| `StartIcon` / `EndIcon` | `string?` | — | Icon CSS classes. |
| `ElementSize` | `ElementSize` | `Regular` | Small/Regular/Large. |
| `ElementVariant` | `ElementVariant` | `Filled` | `Filled` or `Outlined` (Text renders without colors). |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color. |
| `CssClass` | `string?` | — | **Extra classes** — note this component uses `CssClass`, not `Class`. |

```razor
<MaviChip Text="Active" ThemeColorScheme="ThemeColorScheme.Success"
          StartIcon="lni lni-check-circle-1" />
```

> Gotcha: `MaviChip` exposes `CssClass` for extra utilities (the base `Class`
> parameter exists but isn't applied to the chip markup).

---

## MaviIcon  (`…Components.DataDisplay.Icons`, `MaviComponentBase`)

One inline-SVG icon component for the bundled Heroicons set, in three variants.
Paths are compiled into the library — no external icon font needed. The library
draws its own icons (alerts, the dialog's close button, field chevrons and
calendars, menus, tables, toasts) with it.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Name` | `IconName` | — (always set it) | The icon (287 Heroicons names: `ChevronDown`, `XMark`, `Bell`, `Bars3`, …). |
| `Variant` | `IconVariant` | `Outline` | `Outline` (1.5 stroke, 24×24), `Solid` (filled, 24×24) or `Mini` (filled, 20×20). `Save` exists only as a Mini glyph and draws it in every variant. |
| `Size` | `IconSize` | `Small` | `ExtraSmall` (16px), `Small` (24px), `Medium` (32px), `Standard` (40px), `Large` (48px), `ExtraLarge` (56px), `Giant` (64px). |
| `Title` | `string?` | — | Without it the icon is decorative: `aria-hidden="true"`, `focusable="false"`. With it the SVG has `role="img"` and a `<title>`. |
| `Class`, `Style`, `Id` | | | As base. |

- **Color:** it draws in `currentColor` (stroke for Outline, fill for Solid and
  Mini), so color it with a text class in `Class`:
  `Class="text-(--theme-primary-text)"`. There is no color parameter.
- **Clicks:** it has no click handler; put a clickable icon in
  `MaviButtonIcon` (`Name="IconName.…"`).
- **Tests:** it renders `data-icon="{Name}"`.

```razor
<MaviIcon Name="IconName.ChevronDown" Variant="IconVariant.Mini"
          Size="IconSize.ExtraSmall" Class="text-(--theme-default-text)" />

<MaviIcon Name="IconName.Bell" Title="Notifications" />
```

> To browse the full icon list, use IntelliSense on `IconName`
> (`Maviray.Blazor.Components.Core.Enums`); every value renders in every
> variant. For icon **fonts** (LineIcons `lni …`, `material-symbols:…`) used by
> other components' `StartIcon`/`EndIcon`/`Icon` string parameters, pass the
> icon's CSS class string directly, and load that icon font's stylesheet in the
> host page.
