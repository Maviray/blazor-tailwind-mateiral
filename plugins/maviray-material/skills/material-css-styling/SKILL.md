---
name: material-css-styling
description: >-
  Use when styling, laying out, or building UI in a .NET/Blazor app that
  consumes the Maviray.Blazor.Components.Material library (Mavi* components) —
  writing Tailwind classes, choosing colors/typography/spacing/elevation,
  picking or extending Mavi* components, or implementing a design. Keeps work on
  Tailwind 4 theme tokens and Material Design patterns instead of raw hex or
  stock palette colors. Self-contained; the library ships as a NuGet package.
---

# Material CSS Styling (Maviray Blazor — consumer)

## Overview

This app's UI is built on **Maviray.Blazor.Components.Material** (referenced as a
NuGet package). It styles with **Tailwind 4** driven by a **Material Design**
token system: colors, type, and elevation are CSS variables the library defines;
`Mavi*` components consume them through typed constants.

**Core principle:** Never invent a value the theme already defines. Reach for a
component first, then Tailwind utilities bound to theme tokens — never hardcoded
hex or stock Tailwind palette colors (`blue-500`, `gray-200`, …).

Because the library is a NuGet package, its C# source (`Tailwind.cs` constants,
component internals) is **not readable on disk** — rely on the tables below and
IDE IntelliSense. If a local checkout of `blazor-ui-kit` is available as an added
directory (see Pointers), read it for exhaustive detail.

## When to Use

- Building or laying out any screen, `.razor` component, or fragment
- Choosing a color, font size, spacing, border, shadow, or state style
- Deciding whether to reuse a `Mavi*` component or write custom markup
- Extending an existing component's appearance

## The Styling Decision Order

Work top-down. Only drop a level when the current one can't express it.

1. **Use an existing `Mavi*` component** if one fits (`MaviButton`, `MaviCard`,
   `MaviChip`, `MaviAlert`, `MaviBadge`, inputs, tabs, menus, …). Configure it
   with its enum parameters; don't rebuild it.
2. **No component fits → compose Tailwind 4 utilities** in the markup.
3. **For any themeable property (color, typography, elevation, z-index) → use a
   theme token** — a `Tailwind.Theme.*` constant in C#, or the `(--theme-*)` var
   syntax in a class string. Never a raw hex or stock palette color.
4. **Shape it with Material Design patterns** — type scale, elevation shadows,
   variant × color × size structure, hover/focus/active states.

**Violating the letter of this order ("just this one `#1976D2`") violates its
spirit — the point is runtime-themeable, consistent UI.**

## The Theme System

The library defines these as CSS variables (a Tailwind 4 `@theme` block) that are
loaded at runtime with the library's stylesheet. Reference them; don't redefine.

**Colors — 12 roles × 10 shades** (120 variables), named
`--theme-{role}-{one..ten}`, `one` = lightest tint, `ten` = darkest.

| Group | Roles |
|-------|-------|
| Brand / action | `primary` (blue), `secondary` (teal), `tertiary` (deep purple), `accent` (amber), `highlight` (pink) |
| Status | `success` (green), `info` (light blue), `warning` (orange), `alert` (red) |
| Neutral | `default` (gray), `light`, `dark` |

**Role tokens — reach for these first.** Each role also has six semantic
tokens that point at the right shades; the components take their colors from
them (except the `MaviSpinner*` spinners, which keep their pre-1.0 six shade),
and a unit test checks that every pair meets WCAG AA contrast (text 4.5:1):

| Token | Use |
|-------|-----|
| `--theme-{role}-fill` | Background of filled elements |
| `--theme-{role}-fill-hover` | That background on hover/active |
| `--theme-on-{role}` | Text and icons on the fill |
| `--theme-{role}-text` | Role-colored text, icons and borders on white |
| `--theme-{role}-tonal` | Subtle background (tonal badges, alerts, hover tints) |
| `--theme-on-{role}-tonal` | Text on the tonal background |

The on colors are white, except dark text (`dark-nine`) on the accent, warning
and light fills. The accent and warning text tokens are two added darker colors
(`#7A4F00`, `#8A3A00`) rather than shades of their ramps.

**How the components use them** (follow the same rules in custom markup):

| Usage | Tokens |
|-------|--------|
| Filled (buttons, chips, filled alerts/cards/toasts, `MaviBadge` pills) | `fill` + `on`; `fill-hover` on hover |
| Outlined | `text` for text and border; `tonal` background on hover |
| Text variant, links, selected tab and its indicator | `text`; `tonal` background on hover (buttons) |
| Subtle (tonal badges, `Text`-variant alerts and toasts) | `tonal` + `on-…-tonal`; card, panel and accordion borders use `tonal` alone |
| Checkbox, radio, switch | unchecked: 2px `default-eight` border; checked: the role's `fill`, with the tick and the switch thumb in `on` (`dark-seven` for Warning, Accent and Light) |
| Text fields | rest 1px `default-eight`, hover `default-ten`, focus 2px in the role's `text` token; error `alert-text` |

Use the raw shades (`--theme-{role}-{one..ten}`) for neutral surfaces, borders
and decorative tints; check contrast yourself when you pair them.

**Table tokens:** `--theme-table-header` (`#F7F7F5`) is the background of the
header and footer of `MaviInMemoryTable` and `MaviCssGridTable`, and
`--theme-on-table-header` (`#59636E`) the text on it. The pair meets 4.5:1.
`--theme-table-border` (`#D8DEE4`) colors their outline and the lines between
rows. Override the three to restyle the two tables.

**Other tokens:** fonts `--font-ui` (Inter, body/UI), `--font-heading`
(Montserrat, titles), `--font-display` (Oswald, hero), `--font-serif` (Roboto
Serif); `--font-sans`, the fallback stack for text without one of those fonts
(the library pins Tailwind 4.1's system stack); elevation `--mui-shadows-2/4/8`;
custom breakpoints `3xl`–`7xl`. The font files themselves aren't bundled: the
host page loads them (see the `maviray-blazor-components` setup).

**Tailwind 4 var syntax** — reference a theme var as an arbitrary value; add
state variants as normal prefixes:

```
bg-(--theme-primary-fill)           text-(--theme-on-primary)
hover:bg-(--theme-primary-fill-hover)
text-(--theme-alert-text)           border-(--theme-primary-text)
bg-(--theme-success-tonal)          text-(--theme-on-success-tonal)
border-(--theme-default-three)      bg-(--theme-default-one)
font-ui  font-heading               (font tokens work as utilities)
```

**Focus outline.** The library's stylesheet draws one keyboard focus indicator
for every focusable element on the page, your own markup included:

```css
:focus:focus-visible {
    outline: 2px solid var(--mavi-focus-color, var(--mavi-focus-default));
    outline-offset: 2px;
}
```

The rule sits in the stylesheet's base layer, so any utility and any
component-layer rule overrides it; that is why your own `outline-none` would
remove it. The extra `:focus` outranks the Firefox rule (`:-moz-focusring`)
that your own Tailwind build adds to the same layer, whatever the order of the
stylesheets. A heading that `FocusOnNavigate` focuses shows no outline. The
library's text fields use `outline-none` on purpose: the field's 2px border in
the role's text color is their one focus indicator. A native `input`, `select`
or `textarea` outside a text field gets the outline in place of the
`@tailwindcss/forms` ring.

`--mavi-focus-default` is `primary-ten` (set on `:root`). On a dark surface, set
`--mavi-focus-color` on the container so the outline stays visible there:
`[--mavi-focus-color:var(--theme-light-one)]` (`MaviMenuVertical` does this in
`DarkMode`). Don't add `outline-none`/`focus:outline-none`, and don't replace
the outline with a per-role `focus:ring-*`. A custom control that hides its
native input (`sr-only peer`) draws the outline on its visible part with
`peer-focus-visible:outline-2 peer-focus-visible:outline-offset-2
peer-focus-visible:outline-(--mavi-focus-color,var(--mavi-focus-default))`.

**Reduced motion.** Under `prefers-reduced-motion: reduce` the stylesheet cuts
every animation and transition on the page to 0.01ms (one iteration) and makes
scrolling instant. An element whose motion carries meaning (the progress
indicators, the `MaviSpinner*` spinners, a field's busy spinner) opts out with
`data-mavi-motion="essential"` and slows down with a `motion-reduce:` variant instead. Add `motion-reduce:transition-none` to your
own transitions too.

## The Tailwind Constants (`Tailwind.Theme.*`)

In C# (`.razor` / code-behind), **prefer a `Tailwind.Theme.*` constant over a raw
class string** for themeable properties. Namespace:
`Maviray.Blazor.Components.Material.Constants`. Construct names by this pattern
(confirm exact spelling with IntelliSense):

| Namespace | Naming pattern → value |
|-----------|------------------------|
| `Theme.Colors.{Background,Border,Text,Outline,Ring,Divide}` | `THEME_{ROLE}_{SHADE}_{BG\|BORDER\|TEXT\|OUTLINE\|RING\|DIVIDE}` — e.g. `THEME_PRIMARY_SIX_BG` → `bg-(--theme-primary-six)` |
| …`.{Hover,Focus,Active}` (nested) | append state, e.g. `THEME_PRIMARY_SIX_BG_HOVER` → `hover:bg-(--theme-primary-six)` |
| `Theme.Typography.*` | Material type scale (below) |
| `Theme.Button` `.Badge` `.Dialog` `.ZIndex` | pre-composed recipes / z-index steps |

The color constants cover the raw shades only; there are no constants for the
role tokens, so write those as `(--theme-…)` class strings. The `Button` and
`Badge` recipes are built on the role tokens: `BUTTON_{FILLED,OUTLINED,TEXT}_{ROLE}`
for the nine original roles, and `Badge.{ROLE}` (tonal) and `Badge.{ROLE}_DARK`
(fill) for all twelve. Button sizes: `BUTTON_SMALL` `h-8`, `BUTTON_REGULAR`
`h-10`, `BUTTON_LARGE` `h-12`.

`{SHADE}` is the word form: `ONE`…`TEN`. `{ROLE}` is `DEFAULT`, `PRIMARY`,
`SECONDARY`, `TERTIARY`, `ACCENT`, `HIGHLIGHT`, `SUCCESS`, `INFO`, `WARNING`,
`ALERT`, `LIGHT`, `DARK`.

**Constants vs. raw utilities:** constants for color, typography, state. Layout/
spacing utilities (`flex`, `gap-2`, `p-4`, `rounded-sm`, `w-96`) stay plain — no
constants exist for them, by design.

## Typography — Material Type Scale

Use `Tailwind.Theme.Typography.*` for semantic text instead of ad-hoc `text-*`;
each token bundles size + weight + tracking + leading + the right font.

| Tier | Tokens | Font |
|------|--------|------|
| Display | `DISPLAY_LARGE/MEDIUM/SMALL` | display |
| Headline | `HEADLINE_LARGE/MEDIUM/SMALL` | heading |
| Title | `TITLE_LARGE/MEDIUM/SMALL` | heading |
| Body | `BODY_LARGE/MEDIUM/SMALL` | ui |
| Label (buttons, chips) | `LABEL_LARGE/MEDIUM/SMALL` (+`LABEL_XL`), semibold | ui |

## Component Usage Patterns

Most `Mavi*` components take some subset of these enums (namespace
`Maviray.Blazor.Components.Core.Enums`):

- **`ThemeColorScheme`**: Default, Primary, Secondary, Success, Alert, Warning,
  Info, Dark, Light, Tertiary, Accent, Highlight — all twelve CSS roles, and
  every component that takes a scheme accepts all twelve.
- **`ElementVariant`**: Filled, Outlined, Text.
- **`ElementSize`**: Regular, Large, Small.
- **`TextTransform`**: Normal, UpperCase, LowerCase, Capitalize (default
  `Normal`: button labels keep the case you write).

**Extension seam:** `MaviComponentBase` gives every component `Id`, `Class`,
`Style`, `Title`. Pass extra utilities via **`Class`** — components append it to
their computed classes, so you extend rather than fight the base. (A few
components, e.g. `MaviChip`, expose `CssClass` instead — check the component's
parameters / IntelliSense.)

```razor
@* Configure via enums; extend via Class — don't hand-roll a button *@
<MaviButton Title="Save"
            ThemeColorScheme="ThemeColorScheme.Primary"
            ElementVariant="ElementVariant.Filled"
            ElementSize="ElementSize.Regular"
            Class="w-full mt-4" />
```

## Building Custom Markup (no component fits)

Compose in this order so the result matches the library:

1. **Structure/layout** — `inline-flex items-center gap-2 rounded-sm …`
2. **Color** via role tokens — `bg-(--theme-primary-fill) text-(--theme-on-primary)`
3. **States** — `hover:bg-(--theme-primary-fill-hover)` (filled) or
   `hover:bg-(--theme-primary-tonal)` (outlined/text), `disabled:opacity-40`,
   `transition-colors motion-reduce:transition-none`
4. **Typography** — a Material label/body token
5. **Elevation** — `shadow-lg` / a `--mui-shadows-*` var for raised surfaces

Use real `<button>`/`<a>` elements so the keyboard reaches them, and leave the
library's focus outline alone (see Focus outline above). If the markup is
reusable in your app, promote it to your own component driven by the enums
above, mapping each `ThemeColorScheme` to role-token class strings with a
`switch` (write each class literally so Tailwind finds it).

## Setup in a Consuming App (Tailwind 4 + NuGet RCL)

- **Load the library stylesheet** in your host page, served from the RCL at
  `_content/Maviray.Blazor.Components.Material/css/maviray.material.min.css`
  (the full `<head>` wiring, fonts included, is in the
  `maviray-blazor-components` setup). It defines all the `--theme-*` vars and
  ships the `Mavi*` component classes **and every class a `Tailwind.Theme.*`
  constant produces** — so constants work without any Tailwind build of your own.
  Link it **first**, and your app's own build (below) after it, so the
  utilities you pass through `Class` win. The focus outline doesn't depend on
  the order.
- **Raw class strings you write** (`gap-4`, `bg-(--theme-primary-fill)` typed in
  your markup) need **your own Tailwind 4 build** over *your* app's markup, using
  Tailwind 4.3 or later (the library CSS is built with 4.3.5). A source CSS:
  ```css
  @import "tailwindcss";

  @theme {
      /* Match the library's fallback font stack (Tailwind 4.3 changed the default). */
      --font-sans: ui-sans-serif, system-ui, sans-serif, "Apple Color Emoji", "Segoe UI Emoji", "Segoe UI Symbol", "Noto Color Emoji";
      /* Only if you use 3xl:–7xl: variants. */
      --breakpoint-3xl: 112rem;
      --breakpoint-4xl: 128rem;
      --breakpoint-5xl: 144rem;
      --breakpoint-6xl: 160rem;
      --breakpoint-7xl: 176rem;
  }
  ```
  Compile with the Tailwind CLI (e.g. `npx @tailwindcss/cli -i in.css -o
  out.min.css --minify`) and link the output after the library stylesheet, so
  your utilities win where they set the same property as the library's.
- The `(--theme-*)` vars resolve **at runtime** from the loaded library CSS, so
  your `bg-(--theme-primary-fill)` classes work without redefining the palette
  in your build.

## Do / Don't

| Do | Don't |
|----|-------|
| `bg-(--theme-primary-fill)` + `text-(--theme-on-primary)` (or a shade / `THEME_PRIMARY_EIGHT_BG`) | `bg-blue-700`, `bg-[#1976D2]`, inline `style="color:#…"` |
| Role-token pairs (`fill`/`on`, `tonal`/`on-…-tonal`, `text` on white) | hand-picked shade pairs for text you haven't contrast-checked |
| The shared focus outline; `--mavi-focus-color` on dark surfaces | `outline-none`, `focus:outline-none`, per-role `focus:ring-*` |
| Material type tokens (`BODY_MEDIUM`, `TITLE_LARGE`) | ad-hoc `text-sm font-semibold` piles for headings/body |
| Reuse/configure a `Mavi*` component; extend via `Class` | rebuild an existing component from scratch |
| Neutral roles (`default`/`light`/`dark`) for surfaces & text | stock `gray-*`/`slate-*` for themed surfaces |
| `shadow-lg` or `--mui-shadows-*` for elevation | bespoke `box-shadow` values |
| Layout utilities (`flex`, `gap-*`, `p-*`) as plain classes | inventing constants for pure spacing/layout |

## Pointers

- **Installed version:** check the app's `.csproj`
  `<PackageReference Include="Maviray.Blazor.Components.Material" Version="…" />`.
- **Exhaustive constant/token/component lookups:** if a local checkout of the
  `blazor-ui-kit` repo is available as an added directory, the sources of truth
  are `src/Maviray.Blazor.Components.Material/wwwroot/css/maviray.material.theme.css`
  (tokens), `src/Maviray.Blazor.Components.Material/Constants/Tailwind.cs`
  (constants), `.../Components/**`, `src/Maviray.Blazor.Components.Core/Enums/**`,
  and `samples/**/Pages/**` (living examples). ⚠️ The checkout may be a different
  version than the installed package — verify against the `<PackageReference>`.
- **Otherwise:** rely on the tables above and IDE IntelliSense over the
  referenced assembly.
