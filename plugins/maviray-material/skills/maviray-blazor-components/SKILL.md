---
name: maviray-blazor-components
description: >-
  Use when building or changing UI in a .NET/Blazor app that consumes the
  Maviray.Blazor.Components.Material library (the Mavi* components) — whenever
  you need a form field, button, dialog, drawer / side panel, data table, tabs,
  menu, accordion, card, panel, alert, toast, progress indicator / loading spinner, badge, chip,
  icon, dropdown, multi-select, autocomplete, date picker, checkbox, switch
  (on/off toggle), radio group, slider, rich-text / WYSIWYG / HTML editor, or
  any interactive UI element. Consult this BEFORE writing custom HTML or
  hand-rolled Blazor markup for a UI element: this library is the standard solution and
  almost always already ships the component, fully themed and accessible. Covers
  every component's parameters, exposed methods, data models, events, and usage
  patterns. Pair with `material-css-styling` for theming/Tailwind decisions.
---

# Maviray Blazor Material Components

## Overview

`Maviray.Blazor.Components.Material` is a Blazor component library (Mavi*
components) providing themed, accessible, Material-Design UI building blocks. It
targets .NET 10 (`net10.0`) and ships as a NuGet package with its own CSS + JS
assets; it brings `Maviray.Blazor.Components.Core` (base classes, enums, models)
and HtmlSanitizer with it.

In a consuming project the library's source is **not on disk**: rely on this
skill and IntelliSense. The installed version is in the app's `.csproj`
(`<PackageReference Include="Maviray.Blazor.Components.Material" Version="…" />`).

**Core principle for consuming projects:** reach for a `Mavi*` component first.
Almost every common UI need — inputs, buttons, dialogs, tables, menus, tabs,
cards, alerts, toasts, progress indicators — already exists here, wired for
theming, validation, keyboard use and accessibility. Do **not** hand-roll
`<input>`, `<button>`, `<table>`, `<dialog>`, dropdown, or modal markup when a
component covers it.
Configure the component through its strongly-typed parameters instead.

This skill documents the components' **API surface** (parameters, methods,
events, data models). For color/typography/spacing/Tailwind decisions, use the
companion **`material-css-styling`** skill.

## When to use

- Adding or editing any screen, form, list, dialog, or interactive element
- Choosing which `Mavi*` component fits a need ("is there a component for X?")
- Configuring a component's parameters, wiring its events, or calling its methods
- Feeding data into the table, menu, autocomplete, dropdown, or toast components
- Reviewing whether existing custom markup should be replaced by a component

## "I need X" → component quick lookup

| Need | Component(s) | Reference |
|------|--------------|-----------|
| Text field | `MaviInputString` (`ConvertEmptyToNull` for `string?`) | inputs-forms |
| Number field | `MaviInputNumber<TValue>` (`short`, `int`, `long`, `float`, `double`, `decimal` and their nullables) | inputs-forms |
| Multi-line text | `MaviTextArea` | inputs-forms |
| Checkbox / on-off toggle | `MaviCheckbox`, `MaviSwitch` | inputs-forms |
| Single choice from a set | `MaviRadioGroup` + `MaviRadioGroupItem`, or `MaviDropdown` | inputs-forms |
| Multiple choice | `MaviMultiSelect` | inputs-forms |
| Type-ahead / async search | `MaviAutoComplete` | inputs-forms |
| Date / time picker | `MaviInputDate<TValue>` (`DateTime` or `DateTime?`; calendar: `MaviDatePicker`) | inputs-forms |
| Range slider | `MaviSlider` | inputs-forms |
| Manual field error message | `MaviValidationMessage` | inputs-forms |
| Button / icon button / segmented group | `MaviButton`, `MaviButtonIcon`, `MaviButtonGroup` | buttons-actions |
| Navigation link (styled `NavLink`) | `MaviLink` | buttons-actions |
| Status badge / chip / tag | `MaviBadge`, `MaviChip` | data-display |
| SVG icon | `MaviIcon` (`IconName` + `IconVariant`) | data-display |
| Inline alert banner | `MaviAlert` | feedback-overlays |
| Toast notifications | `MaviToastr` (+ `MaviToastNotification`) | feedback-overlays |
| Modal dialog / confirm | `MaviDialog` | feedback-overlays |
| Side panel / drawer | `MaviDrawer` | feedback-overlays |
| Loading overlay | `MaviBackdrop` + `MaviProgressCircular` | feedback-overlays |
| Loading placeholder | `MaviSkeleton` | feedback-overlays |
| Loading spinner / progress bar | `MaviProgressCircular`, `MaviProgressLinear` | feedback-overlays |
| Decorative loading spinner (star, equalizer, grid, roller, dot ring) | `MaviSpinner`, `MaviSpinnerEqualizer`, `MaviSpinnerGrid`, `MaviSpinnerRoller`, `MaviSpinnerStar`, `MaviSpinnerStarRotate` | feedback-overlays |
| Card / titled panel | `MaviCard`, `MaviPanel` | layout-navigation |
| Expandable sections | `MaviAccordion` + `MaviAccordionItem` | layout-navigation |
| Tabs | `MaviTabNavBar` + `MaviTab` + `MaviTabContent` | layout-navigation |
| Sidebar / vertical menu | `MaviMenuVertical` | layout-navigation |
| Dropdown action menu | `MaviDropDownMenu` (or `MaviMenuPopup` with your own button content) | layout-navigation |
| Top app bar | `TopNavBar` | layout-navigation |
| Root error boundary | `MaviErrorHandler` | layout-navigation |
| Data grid (sort/filter/page/context menus) | `MaviInMemoryTable`, `MaviCssGridTable` | tables |
| Rich text / WYSIWYG / HTML editor | `WysiwygEditor` | editors |

> **Replaced in 1.0.** Code written for earlier versions may use components
> that 1.0 replaced by the ones above: `MaviInputShort`, `MaviInputInteger`,
> `MaviInputIntegerNullable`, `MaviInputLong`, `MaviInputFloat`,
> `MaviInputDouble`, `MaviInputDoubleNullable` and `MaviInputDecimal` by
> `MaviInputNumber<TValue>`; `MaviInputDateNullable` by `MaviInputDate<TValue>`;
> `MaviInputStringNullable` by `MaviInputString` with `ConvertEmptyToNull`;
> `MaviToggle` by `MaviSwitch`; `MaviRadioButton` by `MaviRadioGroup` +
> `MaviRadioGroupItem`; `MaviIconOnline`, `MaviIconSolid` and `MaviIconMini` by
> `MaviIcon`; the `MaviSpinner*` components by `MaviProgressCircular` and
> `MaviProgressLinear`. The library repository's `docs/migration-1.0.md` lists
> every change. 1.1.0 brings the six `MaviSpinner*` components back, with their
> pre-1.0 look and parameters.

## Setup (consuming project)

1. **Register services** — in `Program.cs` (in a Blazor Web App with
   WebAssembly interactivity, in both the server and the client project):
   ```csharp
   using Maviray.Blazor.Components.Core.Extensions;
   using Maviray.Blazor.Components.Core.Services;

   builder.Services.AddMaviComponents();
   // or: builder.Services.AddMaviComponents(o => o.EnableLifecycleLogging = true);

   // Only if you use MaviMenuVertical (it injects this; AddMaviComponents doesn't register it):
   builder.Services.AddScoped<ICircuitStateService, CircuitStateService>();
   ```
   `AddMaviComponents` is **required**: every component injects
   `IMaviComponentOptions`, and without it rendering throws
   `InvalidOperationException: Cannot provide a value for property 'ComponentOptions'`.
   It also registers the scoped `MaviToastLayer` that `MaviDialog`, `MaviDrawer`
   and `MaviToastr` inject, so toasts show inside an open dialog or drawer.
   `MaviMenuVertical` throws the same way without an `ICircuitStateService`.
   To build app-wide menu items, subclass `CircuitStateService` and override
   `GetMenuItems()`; `ReportClick(buttonId)` raises `ButtonClicked` (see the
   menu section of `references/layout-navigation.md`).

   **Logging:** with `EnableLifecycleLogging = true`, components write lifecycle
   traces at **Debug** level, under categories that start with `Maviray`. Show
   them with `"Logging": { "LogLevel": { "Maviray": "Debug" } }`. Warnings and
   errors (failed data fetches, invalid format masks, …) are logged regardless.
   The `ComponentLogLevel` and `EnablePerformanceTracking` options currently have
   no effect on components.

2. **Host page `<head>`** (`App.razor` / `index.html`): the library stylesheet,
   the scoped-CSS bundle (styles of `WysiwygEditor`, `MaviToastr`, `MaviSlider`,
   `MaviSkeleton`), the outside-click script, plus the fonts the theme expects:
   ```html
   <link rel="stylesheet" href="_content/Maviray.Blazor.Components.Material/css/maviray.material.min.css" />
   <link rel="stylesheet" href="_content/Maviray.Blazor.Components.Material/Maviray.Blazor.Components.Material.bundle.scp.css" />
   <!-- Your app's own Tailwind build, if it has one, after the library stylesheet. -->
   <link rel="stylesheet" href="css/app.min.css" />
   <script src="_content/Maviray.Blazor.Components.Material/js/maviJsInterop.js"></script>
   ```
   - Link the library stylesheet first and the app's own Tailwind build (see
     the `material-css-styling` skill) after it, so the utilities the app passes
     through `Class` win. The library's focus outline doesn't depend on the order.
   - The `.bundle.scp.css` link can be skipped when the page already links the
     app's own `<AppName>.styles.css`, which imports it.
   - `maviJsInterop.js` is a plain script (not a module): `MaviDropDownMenu`,
     `WysiwygEditor` and the tables' menus need it to close on outside clicks.
     Other components lazy-load their own ES modules from
     `_content/Maviray.Blazor.Components.Material/js/` on first use
     (`MaviDropdown`/`MaviMultiSelect`/`MaviAutoComplete`, `MaviInputDate`,
     `MaviDropDownMenu` and the tables' menus, the tabs, `MaviDialog`,
     `MaviDrawer`, `WysiwygEditor`); nothing to add. If one fails to load (a 404
     or a content security policy), the component logs a warning and keeps
     working with less: the keys still work but may scroll the page, a click
     outside may not close a popup, a popup (a menu, an input's list or
     calendar) opens inside its container, where a scrolling container can clip
     it, and `MaviDialog` or `MaviDrawer` opens without being modal.
   - **Fonts are not bundled.** The theme uses Inter (UI text: weights 400–700),
     Montserrat (headings), Oswald (display) and Roboto Serif; load them (e.g.
     Google Fonts) or text falls back to system fonts.
   - **Icons:** the library draws its own icons (chevrons, calendar, close,
     alert and menu icons) as bundled SVGs (`MaviIcon`), so it needs no icon
     font. The `StartIcon`/`EndIcon`/`Icon` string parameters still take
     icon-font classes (rendered as `<i class="…">`); load an icon font such as
     LineIcons only if your own strings use it.

   `maviray.material.min.css` is the compiled Tailwind 4 build of the theme +
   component styles; see `material-css-styling` for the token system and for
   building your own app's Tailwind CSS.

3. **Render mode** — the components need an interactive render mode (they use
   events and JS interop); under static SSR they render but don't respond. Set
   it app-wide (e.g. `<Routes @rendermode="InteractiveWebAssembly" />` and the
   same on `<HeadOutlet>`) or per page.

4. **Trimming** — the libraries are marked trimmable, so a Blazor WebAssembly
   Release publish trims them. They're trim-analyzer clean; nothing to
   configure. After upgrading, click through a Release publish once.

5. **`@using` namespaces** — components live under
   `Maviray.Blazor.Components.Material.Components.*` (see below). Add the
   namespaces you use to the consuming project's `_Imports.razor`, e.g.:
   ```razor
   @using Maviray.Blazor.Components.Material.Components.Inputs
   @using Maviray.Blazor.Components.Material.Components.Feedback
   @using Maviray.Blazor.Components.Core.Enums
   @using Maviray.Blazor.Components.Core.Models
   ```

## Namespaces

| Area | Namespace |
|------|-----------|
| Text/number/select/date inputs, checkbox, radio group, buttons, link, slider, `MaviFieldShell` | `Maviray.Blazor.Components.Material.Components.Inputs` |
| `MaviSwitch` | `Maviray.Blazor.Components.Material.Components` |
| `MaviBadge`, `MaviIcon` | `…Components.DataDisplay`, `…Components.DataDisplay.Icons` |
| `MaviChip` | `…Components.Display` |
| `MaviAlert`, `MaviBackdrop`, `MaviDialog`, `MaviDrawer`, `MaviSkeleton`, `MaviProgressCircular`, `MaviProgressLinear` | `…Components.Feedback` |
| `MaviToastr` | `…Components.Feedback` |
| `MaviToastNotification` | `…Components.Feedback` |
| `MaviSpinner`, `MaviSpinnerEqualizer`, `MaviSpinnerGrid`, `MaviSpinnerRoller`, `MaviSpinnerStar`, `MaviSpinnerStarRotate` | `…Components.Spinner` |
| `MaviErrorHandler` | `…Components.ErrorHandlers` |
| `MaviAccordion`, `MaviCard`, `MaviPanel` | `…Components.Surfaces` |
| Tabs | `…Components.Tabs` |
| Menus (`MaviMenuVertical`, `MaviDropDownMenu`, `MaviMenuPopup`, item models) | `…Components.Menus` |
| `TopNavBar` | `…Components.NavBars` |
| Tables | `…Components.Tables` |
| `WysiwygEditor` | `…Components.Editors.Wysiwyg` |
| Enums, models, event args, attributes | `Maviray.Blazor.Components.Core.*` |
| `AddMaviComponents`, `ICircuitStateService` / `CircuitStateService` | `Maviray.Blazor.Components.Core.Extensions`, `…Core.Services` |

## Shared conventions (read once — they apply to most components)

### Base parameters every component has

All components derive from **`MaviComponentBase`**, which provides:

| Parameter | Type | Notes |
|-----------|------|-------|
| `Id` | `string?` | Auto-assigned GUID if unset; rendered as the element `id`. |
| `Class` | `string?` | Extra CSS classes appended to the component's computed classes — the extension seam. |
| `Style` | `string?` | Inline style. |
| `Title` | `string?` | Tooltip / accessible title (some components also render it as visible text — see `MaviButton`). |

Components deriving from **`MaviAttributesComponent`** (buttons, button group)
additionally capture unmatched attributes into `AdditionalAttributes`
(`@attributes` splat) so you can pass arbitrary HTML attributes.

### Form-input base surface

Form inputs derive from `MaviInputBase<TValue>` (which extends Blazor's
`InputBase<TValue>`, so `@bind-Value` and `EditForm`/`EditContext` validation
work) → `MaviMaterialInputBase<TValue>`. Common parameters shared by every text,
numeric, select, and date input:

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Value` / `@bind-Value` | `TValue` | — | Two-way bound value (standard Blazor input binding). |
| `Label` | `string` | `""` | Floating label. Auto-inferred from `[Display]`/`[DisplayName]` or the property name when unset. |
| `HelperText` | `string?` | — | Hint text below the field. |
| `DisplayHelperText` | `bool` | `true` | Suppress helper text without clearing it. |
| `Required` | `bool` | `false` | Shows the asterisk; auto-inferred from `[Required]`. |
| `Disabled` | `bool` | `false` | Disables and clears validation for the field. |
| `Readonly` | `bool` | `false` | Read-only, non-editable. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Primary` | Accent color (label/border/icon). |
| `ElementSize` | `ElementSize` | `Regular` | `Small` (h-10), `Regular` (h-12), `Large` (h-14). |
| `Width` | `string` | `"w-auto"` | Width utility class (e.g. `"w-96"`, `"w-full"`). |
| `StartIcon` | `string?` | — | Leading icon CSS class (an icon font class of your own, e.g. a LineIcons `"lni lni-user"`). |
| `EndIcon` | `string?` | — | Trailing clickable icon. |
| `EndIconAlternative` | `string?` | — | Icon swapped in on end-icon click (toggle icons). |
| `OnEndIconClick` | `EventCallback<MouseClickEventArgs>` | — | Fires on end-icon click; shows a spinner while awaiting. |
| `EndIconDisabled` | `bool` | `false` | Disable the end-icon button only. |
| `ButtonLabel` | `string?` | `null` | Accessible name of the end-icon button. Unset, it reads "Action" (`MaviAutoComplete`: "Search", or "Clear" while it clears). |
| `ShowErrorText` | `bool` | `true` | The field shows its own validation messages below itself; set `false` when you render them yourself. |
| `InferFromModelAttributes` | `bool` | `true` | Infer Label/Required/type-specific attrs from the bound property's data annotations. Set `false` to disable. |
| `Immediate` | `bool` | `false` | Text/number/date/textarea inputs: update `@bind-Value` on every keystroke instead of when the user commits (leaves the field / presses Enter). Each keystroke is a server call in Blazor Server. |
| `Class`, `Style`, `Title`, `Id` | | — | As base. |

**Attribute inference** (when `InferFromModelAttributes` is true) reads the bound
property's annotations: `[Display]`/`[DisplayName]` (else the property name,
split into words) → label, `[Required]` → required, plus per-type inference
(`[MaxLength]`/`[StringLength]` → `MaxLength`; `[DataType]` →
`StringInputType`/`DateInputType`; `[Range]` → `Min`/`Max`). An inferred value
applies while the parameter is unset; the field never writes it back into the
parameter, so reading `Label` through `@ref` gives what the app set.

**Error text.** A text field (`MaviInputString`, `MaviTextArea`,
`MaviInputNumber`, `MaviInputDate`, `MaviDropdown`, `MaviMultiSelect`,
`MaviAutoComplete`) shows its validation messages below itself with an error
icon, in `<div id="{Id}-error">`, in place of the helper text (`{Id}-helper`).
`aria-describedby` names whichever of the two is rendered, and `aria-invalid` is
set while there is an error. Don't add a `<ValidationMessage>` next to these
fields; set `ShowErrorText="false"` if you render your own. `MaviCheckbox` and
`MaviSwitch` show their messages the same way.

**Programmatic validation** (on any Material input, via `@ref`):
- `void SetError(string message)` — mark the field invalid with the standard
  red/alert visual state and register the message on the `EditContext` (it shows
  as the field's error text and in a `ValidationSummary`). Auto-clears on the
  next value change.
- `void ClearError()` — clear a programmatic error explicitly. On
  `MaviInputNumber` and `MaviInputDate` it also drops text the field rejected
  (kept on screen with its error after blur), so call it after resetting such a
  field to the value it already had.

Use these inside an `OnValidSubmit` handler when a check can't be expressed as a
data annotation.

### Shared enums (`Maviray.Blazor.Components.Core.Enums`)

| Enum | Values |
|------|--------|
| `ThemeColorScheme` | `Default, Primary, Secondary, Success, Alert, Warning, Info, Dark, Light, Tertiary, Accent, Highlight` |
| `ElementVariant` | `Filled, Outlined, Text` |
| `ElementSize` | `Regular, Large, Small` |
| `TextTransform` | `Normal, UpperCase, LowerCase, Capitalize` |
| `ButtonRole` | `Button, Submit, Reset` (maps to `type=`) |
| `IconName` | 287 Heroicons names (`ChevronDown`, `XMark`, `MagnifyingGlass`, `Bars3`, …) — `MaviIcon.Name`, `MaviButtonIcon.Name` |
| `IconVariant` | `Outline, Solid, Mini` |
| `IconSize` | `ExtraSmall, Small, Medium, Standard, Large, ExtraLarge, Giant` (16, 24, 32, 40, 48, 56, 64px) |
| `ElementColor` | 140 named CSS colors (`Red`, `DodgerBlue`, `Transparent`, …) — no component uses it now (`MaviIcon` draws in `currentColor`) |
| `StringInputType` | `Text, Password, Email, Tel, Url, Search` |
| `DateInputType` | `Date, DateTime, Time, Month, Week` |
| `SkeletonVariant` | `Text, Rectangular, Rounded, Circular` |
| `SkeletonAnimation` | `None, Pulse, Wave` |
| `SortOrder` | `Ascending, Descending` |
| `BackdropOpacity` | `None, Lighten, Darken` |
| `DialogButtonClick` | `Confirm, Cancel, Close` |
| `ZIndex` | `Zero, Five, Ten, Twenty, Thirty, Forty, Fifty, Sixty, Seventy, Eighty, Ninety, OneHundred, TwoHundred … Thousand` |
| `ScreenSizeBreakpoint` | `Small … SevenExtraLarge` (Tailwind `sm`…`7xl`) |
| `ElementRelativePosition` | `CenterTop, CenterBottom, TopLeft, TopRight, BottomLeft, BottomRight` (toast position) |
| `ComponentRelativePosition` | above + `Center` (dialog position) |
| `ElementHorizontalAlignment` | `Left, Center, Right` |
| `HorizontalPosition` | `Center, Left, Right` (table cell alignment) |
| `TableColumnDataType` | `String, Boolean, Integer, Decimal, Double, Enum, DateTime, Other` |
| `TableRowContextMenuDisplayStyle` | `DropDown, Icons` |

> `ThemeColorScheme` covers all twelve CSS theme roles. `Tertiary`, `Accent`
> and `Highlight` come last, so the older values keep their numbers. Every
> component that takes a scheme accepts all twelve. See `material-css-styling`.

### Common event payloads (`Maviray.Blazor.Components.Core`)

- `ValueChangedCallbackParameters<T>` — `{ string? ElementId; T? Value; }`.
  Only `MaviDropdown` and `MaviMultiSelect` still raise it, from their secondary
  `OnSelectionChanged` callback, which carries the source `Id`. `MaviSwitch`,
  `MaviCheckbox`, `MaviSlider` and `MaviRadioGroup` have one change callback,
  `ValueChanged` with the new value, which `@bind-Value` uses (run code after a
  change with `@bind-Value:after`).
- `MouseClickEventArgs` — extends `MouseEventArgs` with `ButtonId`. Emitted by
  `OnClick` on buttons, links, badges, etc.
- `MouseGroupClickEventArgs` — adds the clicked child button id (button group).
- `TabClickEventArgs`, `DialogButtonClickEventArgs`, `ButtonClickEventArgs` —
  used by tabs, dialog, and the circuit-state service respectively.

### Keyboard behavior consumers can rely on

Every focusable control shows the library's focus outline (2px, offset 2px; see
`material-css-styling`). The composite widgets follow the WAI-ARIA Authoring
Practices patterns, so don't add your own key handling around them:

| Component | Keys |
|-----------|------|
| `MaviDropdown` (select-only combobox) | Down, Up, Enter or Space open the list on the selected option; Home/End open it on the first/last. In the list: Down/Up move (stopping at the ends), Home/End jump, Enter, Space or Tab select and close (Tab then moves on), Escape closes without a change. Typed letters open the list and jump to the next match (500 ms forms one search). |
| `MaviMultiSelect` | As the dropdown, but Enter and Space toggle the active option and keep the list open; Tab and Escape close without a change. Control+A (Command+A) selects or clears all when `ShowSelectAllOption` is on. |
| `MaviAutoComplete` (editable combobox) | Typing searches. Down/Up open a list that has results (Alt+Down with no option active) and move the active option; Enter selects it; Escape closes the list, and Escape on a closed list clears the field; Tab closes without a change. Home/End stay with the text caret. Results are announced ("3 results", "No results"). |
| `MaviInputDate` calendar (date picker dialog) | The calendar button is a tab stop named "Choose date". Opening focuses the chosen day (or today). Arrows move a day/week, Home/End the week's ends, PageUp/PageDown a month, Shift+PageUp/PageDown a year; Enter/Space choose and close; Escape closes; Tab stays inside. Focus returns to the calendar button when it closes itself. |
| `MaviDropDownMenu`, the tables' menus, `MaviMenuPopup` (menu button) | Enter, Space, Down or a click opens on the first item, Up on the last. Down/Up cycle (wrapping), Home/End jump, typed letters jump to the next match. Enter/Space choose (focus returns to the button; a link item navigates by itself, so `ItemClicked` must not navigate for it); Escape closes and refocuses the button; Tab or a click outside closes. |
| `MaviTabNavBar` + `MaviTab` (tabs) | The tab list is one tab stop. Left/Right move to and select the previous/next enabled tab (wrapping), Home/End the first/last; disabled tabs are skipped. Enter/Space click the focused tab. |
| `MaviDialog` (native modal `<dialog>`) | Focus moves in and Tab stays inside while it is open; the page behind is inert. Escape acts like the close button, except while busy. Focus returns to the control that opened it. |
| `MaviDrawer` (native modal `<dialog>`) | As `MaviDialog`. Escape, the × and, with `CloseOnBackdropClick`, a click beside the panel ask to close: `CanClose` may refuse, and the drawer ignores them while busy. |
| `MaviMenuVertical` (navigation) | Items are ordinary links and buttons in the tab order (no arrow keys). Groups are buttons with `aria-expanded`. An item with `NavigateTo` is a real link that navigates by itself, so an `ItemClicked` handler must not call `NavigationManager.NavigateTo` for it. |
| `MaviSwitch`, `MaviCheckbox`, `MaviRadioGroupItem` | Native inputs: one tab stop each (a radio group is one tab stop, and the arrows move the selection). Space toggles a switch or checkbox; Enter does not. |

## Reference files (read the one for the component you're using)

Each file lists the components in that area with their **specific** parameters,
public methods, events, data models, and a usage snippet. The shared surface
above is not repeated there.

- **`references/inputs-forms.md`** — text, numeric, textarea, checkbox, switch,
  radio group, dropdown, multi-select, autocomplete, date, slider, validation
  message.
- **`references/buttons-actions.md`** — `MaviButton`, `MaviButtonIcon`,
  `MaviButtonGroup`, `MaviLink`.
- **`references/data-display.md`** — `MaviBadge`, `MaviChip`, `MaviIcon`.
- **`references/feedback-overlays.md`** — `MaviAlert`, `MaviToastr`,
  `MaviDialog`, `MaviDrawer`, `MaviBackdrop`, `MaviSkeleton`, progress indicators.
- **`references/layout-navigation.md`** — surfaces (accordion, card, panel),
  tabs, menus, top nav bar, error handler.
- **`references/tables.md`** — `MaviInMemoryTable`, `MaviCssGridTable`, and the
  table data model (`ITableDataItem`, `[TableColumn]`, `TableDataCollection`,
  `TableParameters`, context menus, events).
- **`references/editors.md`** — `WysiwygEditor` (rich-text / HTML editor):
  toolbar, parameters, `@bind-Content`, public methods, and gotchas.

## Component usage pattern (the shape of almost every component)

```razor
@* Configure with strongly-typed enum parameters; extend look via Class *@
<MaviButton Title="Save"
            ThemeColorScheme="ThemeColorScheme.Primary"
            ElementVariant="ElementVariant.Filled"
            ElementSize="ElementSize.Regular"
            OnClick="HandleSaveAsync"
            Class="w-full mt-4" />

@* Inputs bind with @bind-Value and live in an EditForm for validation *@
<EditForm Model="_model" OnValidSubmit="SubmitAsync">
    <DataAnnotationsValidator />
    <MaviInputString @bind-Value="_model.Name" Width="w-96" />
    <MaviInputNumber @bind-Value="_model.Age" Min="0" Max="120" />
    <MaviButton ButtonRole="ButtonRole.Submit" Title="Submit"
                ThemeColorScheme="ThemeColorScheme.Primary" />
</EditForm>
```

**Rules of thumb**
- Configure via enum parameters; never rebuild a component's internals.
- Extend appearance via `Class` (appended to computed classes), not by forking.
- Bind data inputs with `@bind-Value`; place them in an `EditForm` for
  validation and let attribute inference fill Label/Required. The fields show
  their own messages, so they need no `<ValidationMessage>`.
- Keep the library's keyboard support: don't add `outline-none` to a
  component through `Class`, and don't wrap one in your own `onkeydown`
  handling (see "Keyboard behavior" below).
- Hold an `@ref` to call imperative methods (`Display`/`Hide` on dialogs,
  backdrops, alerts; `SetError`/`ClearError` on inputs; `Refresh` on tables;
  `Reset`/`SetSelection` on autocomplete). Toasts are driven by the list you
  pass to `MaviToastr`, not by methods.
- Exhaustive lookups: rely on the reference files and IntelliSense over the
  installed package. If a local checkout of the `blazor-ui-kit` repo is
  available as an added directory, components live in
  `src/Maviray.Blazor.Components.Material/Components/**`, enums/models in
  `src/Maviray.Blazor.Components.Core/**`, living examples in
  `samples/Maviray.Blazor.Components.Samples.Material.Client/Pages/**`; the
  checkout may be a different version than the installed package.
