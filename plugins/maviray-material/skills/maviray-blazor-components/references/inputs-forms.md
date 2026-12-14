# Inputs & Forms

All components here live in `Maviray.Blazor.Components.Material.Components.Inputs`
(except `MaviSwitch` → `…Components`). The text fields share the form-input
base surface documented in `SKILL.md` (`Label`, `HelperText`, `DisplayHelperText`,
`Required`, `Disabled`, `Readonly`, `ThemeColorScheme`, `ElementSize`, `Width`,
`StartIcon`, `EndIcon`, `EndIconAlternative`, `OnEndIconClick`, `EndIconDisabled`,
`ButtonLabel`, `ShowErrorText`, `InferFromModelAttributes`, `Immediate`, `Class`,
`Style`, `Title`, `Id`), the `SetError`/`ClearError` methods, and `@bind-Value` +
`EditForm` validation. Only the **component-specific** additions are listed below.
The keys each widget handles are in `SKILL.md` ("Keyboard behavior").

**When the bound value updates.** Text, number, date and textarea inputs update
`@bind-Value` when the user commits the value: when they leave the field, or
press Enter in a single-line input. This matches Blazor's built-in inputs and
sends no server call per keystroke. Validation also runs once per commit. For
live updates (search-as-you-type, previews), set `Immediate="true"`; each
keystroke is then a server call in Blazor Server, still without validating.
`MaviTextArea` updates live while `ShowCharacterCount` is on. `MaviAutoComplete`
always searches as the user types. Dropdowns, multi-selects, checkboxes and
other click-driven inputs update on selection and ignore `Immediate`.

All render a Material floating-label outlined text field, drawn by the shared
`MaviFieldShell`: the label floats on focus / when it has a value; helper text
below; an asterisk when required. The outline rests at 1px default-eight,
darkens on hover and turns 2px in the role's text color on focus. On a
validation error the outline turns alert-colored and the messages replace the
helper text, with an error icon (`{Id}-error`); the field sets `aria-invalid`.
Hovering anywhere on the field reaches the control. `Small`/`Regular`/`Large`
map to heights 40/48/56px.

---

## Text inputs

### MaviInputString  (`TValue = string`)

Single-line text field.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `MaxLength` | `int` | 3000 (`FormatConstants.DEFAULT_MAX_STRING_INPUT_LIMIT`) | Max characters. Inferred from `[MaxLength]`/`[StringLength]`. |
| `StringInputType` | `StringInputType` | `Text` | `Text, Password, Email, Tel, Url, Search` → HTML input type. Inferred from `[DataType]`. |
| `TogglePasswordOnClick` | `bool` | `false` | With `Password`, the end icon toggles visibility (pair with `EndIcon`/`EndIconAlternative`). |
| `ConvertEmptyToNull` | `bool` | `false` | Empty or whitespace-only text binds `null` instead of `""`. Use it for a `string?` property. |

```razor
<MaviInputString @bind-Value="_model.Email"
                 StringInputType="StringInputType.Email"
                 Label="Email" StartIcon="lni lni-envelope-1" Width="w-96" />

<MaviInputString @bind-Value="_model.Password"
                 StringInputType="StringInputType.Password"
                 TogglePasswordOnClick="true"
                 EndIcon="lni lni-eye" EndIconAlternative="lni lni-eye-crossed" />
```

### MaviTextArea  (`TValue = string`)

Multi-line text.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Rows` | `int` | 3 | Visible rows / initial height. |
| `MaxLength` | `int` | 3000 | Max characters (inferred from annotations). |
| `Resizable` | `bool` | `true` | Allow vertical resize (off for disabled/readonly). |
| `ShowCharacterCount` | `bool` | `false` | Show a `current/max` counter below the field. |

**Method:** `string GetCurrentText()` — read the current value via `@ref` without binding. It reflects typing only with `Immediate="true"` or `ShowCharacterCount="true"`; otherwise it holds the last committed text.

---

## Numeric input

### MaviInputNumber  (`@typeparam TValue`, inferred from `@bind-Value`)

One floating-label numeric field for `short`, `int`, `long`, `float`, `double`
and `decimal`, and their nullables. Any other `TValue` throws
`InvalidOperationException` on first render.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Min` / `Max` | `decimal?` | — | Bounds for every type; a model property's `[Range]` supplies the ones left unset. Write fractions with the m suffix: `Min="0.5m"`. |
| `Step` | `decimal?` | `1` for the integer types | Increment of the native number field; the fractional types ignore it. |
| `FormatCulture` | `CultureInfo?` | `CultureInfo.CurrentCulture` | Parse/format culture (decimal separator, grouping, `FormatMask` output, the bounds in messages). |
| `FormatMask` | `string?` | — | .NET numeric format (e.g. `"N2"`, `"C"`, `"F4"`, `"X"`). |
| `ShowFormattedWhileFocused` | `bool` | `false` | Show formatted value even while editing (default shows raw number when focused). |
| `DecimalPlaces` | `int?` | — | `float`, `double`, `decimal`: rounding and display places. The integer types ignore it. |
| `AllowScientificNotation` | `bool` | `false` | `float`, `double`, `decimal`: accept `1.5e3`. Without it, very small or large values show every digit. |

**Field type.** The integer types render a native number field
(`type="number"`) unless `FormatMask` needs text; the browser shows and sends
that value culture-invariant (`-12`, no grouping), so a negative number
displays in every culture. `float`, `double` and `decimal` are text fields that
parse and format with `FormatCulture` (e.g. `1 234,5` in `sv-SE`).

**Values and validation.** A non-nullable number shows `0` for 0; a nullable
one shows an empty field for `null`. A value outside `Min`/`Max`, or text that
isn't a number, fails validation when committed ("The Price field must not
exceed 100."): the text stays in the field with its error after blur, and the
model keeps its last valid value until a valid value is committed, `Value`
changes from outside, or `ClearError()` is called.

```razor
<MaviInputNumber @bind-Value="_model.Price"
                 Label="Price" FormatMask="C" DecimalPlaces="2"
                 Min="0" Width="w-64" />
```

---

## Boolean inputs

`MaviCheckbox` and `MaviSwitch` derive from `MaviInputBase<bool>`: they take
`Label`, `HelperText`, `DisplayHelperText`, `Required`, `Disabled`, `Readonly`,
`ThemeColorScheme` (default `Primary`), `ElementSize`, `Width`, and bind with
`@bind-Value`. `ValueChanged` (`EventCallback<bool>`) is their only change
callback; run code after a change with `@bind-Value:after`. Each is one native
input (one tab stop; Space toggles), visually hidden behind a drawn box or
track that shows the focus outline. Validation messages replace the helper
text (`{Id}-error`), and `aria-describedby` names whichever is shown.

### MaviCheckbox  (`TValue = bool`)

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Indeterminate` | `bool` | `false` | Show the indeterminate dash state. |

Unchecked: a 2px default-eight border. Checked: the role's fill with its on
color for the check mark and the dash, or dark grey (dark-seven) for Warning,
Accent and Light, whose on color is near-black.

### MaviSwitch  (`TValue = bool`, namespace `…Components`)

Material 3 switch: one `<input type="checkbox" role="switch">` with a
`<label for>`. Off is a white track with a 2px default-eight border; on is the
role's fill with a thumb in its on color, or dark grey (dark-seven) for Warning,
Accent and Light, whose on color is near-black. Tracks are `w-9 h-5` (Small), `w-11 h-6` (Regular) and `w-14 h-8`
(Large). Enter doesn't toggle it, as for any checkbox.

```razor
<MaviSwitch @bind-Value="_model.Notifications"
            @bind-Value:after="SaveSettingsAsync"
            Label="Email notifications" />
```

---

## Radio group (single choice from a set) — generic `TValue`

Compose `MaviRadioGroup` (cascades context) with `MaviRadioGroupItem` children.
`MaviRadioGroupItem` inherits size/scheme/disabled/value from the group, or can
run standalone. Each item is a native radio input sharing the group's `name`,
so the group is one tab stop and the arrow keys move the selection. An
unselected ring is a 2px default-eight border; the selected ring and dot take
the role's fill.

**`MaviRadioGroup<TValue>`** (`MaviComponentBase`, not a form input):

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Value` / `@bind-Value` | `TValue?` | — | Selected value. The group never writes it: it shows the clicked item, and follows `Value` again only when the parent passes a different one. |
| `ValueChanged` | `EventCallback<TValue?>` | — | The new value; `@bind-Value` uses it (`@bind-Value:after` to run code after a change). |
| `Disabled`, `Readonly` | `bool` | | Group state (cascaded). |
| `ElementSize` | `ElementSize` | `Regular` | Cascaded. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Cascaded. |
| `Width`, `HelperText`, `DisplayHelperText` | | | Layout/helper. |
| `ChildContent` | `RenderFragment?` | | The `MaviRadioGroupItem`s. |

**`MaviRadioGroupItem<TValue>`**: `Label`, `OptionValue` (the item's value),
plus standalone `Value`/`ValueChanged`/`Disabled`/`ElementSize`/`ThemeColorScheme`
when used outside a group.

```razor
<MaviRadioGroup TValue="string" @bind-Value="_model.Plan" ThemeColorScheme="ThemeColorScheme.Primary">
    <MaviRadioGroupItem TValue="string" OptionValue="@("free")" Label="Free" />
    <MaviRadioGroupItem TValue="string" OptionValue="@("pro")"  Label="Pro" />
</MaviRadioGroup>
```

---

## Selection inputs

A small script places the open list of a `MaviDropdown`, `MaviMultiSelect` or
`MaviAutoComplete` from its field, where a scrolling container, such as a
drawer's body or a table's region, can't clip it: below the field, or above it
when there's more room there. A list taller than its room is cut to that room
and scrolls inside. Without the script, the list opens below the field, inside
its container.

Each of them is named by its label. Where the label alone is ambiguous, as in a
table with a field per row, pass an `aria-label` or `aria-labelledby` with the
fuller name, such as "Row 2, Kind": it names the field instead of the label, and
the field's option list gets the same name.

### MaviDropdown  (`@typeparam TItem, TValue`, `TValue = @bind-Value` type)

Select-only combobox (WAI-ARIA APG): a focusable trigger `div` with
`role="combobox"`, named by the label (`aria-labelledby`), and a `role="listbox"`
of options `{Id}-option-{index}`. A click outside closes the list. Enum `TValue` auto-populates `Items` from the enum's
values (and honors `[Display]` names). `AdditionalAttributes` land on the
trigger `div`, so input-only attributes (`name`, `placeholder`) have no effect.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Items` | `IEnumerable<TItem>?` | — | Options (auto-filled for enums). |
| `ValueSelector` | `Func<TItem, TValue>?` | — | Extract value from an item. |
| `TextSelector` | `Func<TItem, string>?` | — | Extract display text (else `ToString()` / enum `[Display]`). |
| `PlaceholderText` | `string` | `"Select an option..."` | Empty-state text. |
| `ShowPlaceholderOption` | `bool` | `true` | Render a placeholder row (unless `Required`). |
| `EmptyText` | `string` | `"No options"` | Row an open list with no items shows; not selectable. |
| `DropdownIcon` | `string?` | `null` | Your own icon font classes for the arrow; unset draws the bundled chevron. |
| `MaxDropdownHeight` | `string` | `"max-h-60"` | Options list max height; longer lists scroll with a thin scrollbar. |
| `OnSelectionChanged` | `EventCallback<ValueChangedCallbackParameters<TValue>>` | — | Selection change with source id. |

### MaviMultiSelect  (`@typeparam TItem, TValue`; `@bind-Value` is `List<TValue>`)

Multi-select combobox with chips + Select-All/Clear-All (`aria-multiselectable`
on the listbox). Same `Items`/`ValueSelector`/`TextSelector`/`EmptyText`/
`DropdownIcon`/`MaxDropdownHeight` as dropdown, plus:

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `ShowSelectAllOption` | `bool` | `true` | Show Select-All/Clear-All (pointer shortcuts) and enable Control+A in the open list. |
| `MaxVisibleChips` | `int` | 3 | Chips shown before overflow (0 = unlimited). |
| `OnSelectionChanged` | `EventCallback<ValueChangedCallbackParameters<List<TValue>>>` | — | Selection change. |

```razor
<MaviDropdown TItem="Country" TValue="int"
              @bind-Value="_model.CountryId"
              Items="_countries"
              ValueSelector="c => c.Id" TextSelector="c => c.Name"
              Label="Country" />

<MaviMultiSelect TItem="Role" TValue="Role"
                 @bind-Value="_model.Roles" Items="_allRoles"
                 Label="Roles" />
```

### MaviAutoComplete  (`@typeparam TItem`; `@bind-Value` is `TItem`)

Editable combobox with list autocomplete (WAI-ARIA APG): async type-ahead with
debounce, keyboard navigation, loading state, and a templated dropdown. A
visually hidden `role="status"` region announces "{n} results", "1 result" or
"No results" after each search.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `OnSearch` *(required)* | `Func<string, Task<IEnumerable<TItem>>>` | — | Fetch matches for the typed text. |
| `ItemTextSelector` | `Func<TItem, string>?` | — | Display text for an item. |
| `ItemTemplate` | `RenderFragment<TItem>?` | — | Custom option rendering. |
| `OnValueSelected` | `EventCallback<TItem>` | — | Fires when an option is chosen. |
| `OnReSet` | `EventCallback` | — | Fires when the input is cleared. |
| `MinSearchLength` | `int` | 1 | Chars before searching. |
| `EmptyText` | `string` | `"No results"` | Row the open list shows when a search finds nothing; not selectable. |
| `DebounceDelay` | `int` | 300 | Debounce (ms). |
| `MaxLength` | `int` | 3000 | Input max length. |
| `ClearOnSelect` | `bool` | `false` | Clear the box after selecting. |
| `MaxDisplayItems` | `int` | 0 | Cap options shown (0 = all). |

**Methods (via `@ref`):**
- `string GetCurrentText()` — the raw typed text (for "create new" flows).
- `TItem? GetSelectedItem()` — the item actually selected (null if free text).
- `void SetSelection(TItem? item, string? displayText = null)` — imperatively set
  selection/display (edit scenarios loaded after render).
- `void Reset()` — clear selection, text, and bound value (cascading resets).

With no `EndIcon`, the end button draws the bundled search icon, and a clear
(✕) icon while there is text; its name is "Search" or "Clear" unless
`ButtonLabel` is set. An `EndIcon` string of your own renders as
`<i class="…">`.

---

## Date & time

### MaviInputDate  (`@typeparam TValue`: `DateTime` or `DateTime?`, inferred from `@bind-Value`)

Floating-label date field that by default opens a custom calendar picker. Any
other `TValue` throws `InvalidOperationException` on first render.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `DateInputType` | `DateInputType` | `Date` | `Date, DateTime, Time, Month, Week`. Inferred from `[DataType]` while left at `Date`. |
| `Min` / `Max` | `DateTime?` | — | Selectable range (inferred from `[Range]` while unset). |
| `DisplayFormat` | `string?` | culture default | e.g. `"dd/MM/yyyy"`, `"yyyy-MM-dd"`. |
| `FormatCulture` | `CultureInfo?` | `CultureInfo.CurrentCulture` | The one culture for parsing, display and the calendar. Dates are Gregorian in the culture's language, also when its default calendar is another one (ar-SA, th-TH, fa-IR). |
| `UseCalendarPicker` | `bool` | `true` | Use the custom calendar; `false` = plain text input with parsing. |
| `ShowClearButton` | `bool` | `true` | A `DateTime?` field with a value shows a clear button (never for `DateTime`). |

A field that accepts typed text shows its expected format as helper text
(`Format: dd.MM.yyyy`) when `HelperText` is empty. Text that isn't a date stays
in the field with its error after blur; the model keeps its last valid value.

Parses many common date formats (the culture's short format first); shows a calendar button
("Choose date", in the tab order, with `aria-expanded`) that toggles the picker. A click in the
field is for typing and closes an open calendar; only a field whose own `EndIcon` replaces the
calendar button opens it on a click. Because the calendar is modal and takes focus, a mouse
user then types in such a field after Escape or a second click in the field. On a `Disabled`
or `Readonly` field the button is disabled and the calendar does not open (a field that turns
locked closes it). When the calendar closes itself, focus goes back to the calendar button (or
the field). The script loads on first open; if it fails, a warning is logged and the calendar
keeps working. The script places the open calendar from the field's left edge, where a
scrolling container can't clip it: below the field, or above it when there's more room there,
moved sideways to stay inside the window, and cut to its room, scrolling inside, when it is
taller. Without the script, the calendar opens below the field, inside its container.

### MaviDatePicker  (standalone calendar; `MaviComponentBase`)

The calendar popup used by the date inputs; usable on its own.

| Parameter | Type | Purpose |
|-----------|------|---------|
| `Value` / `@bind-Value` | `DateTime?` | Selected date. |
| `Min` / `Max` | `DateTime?` | Selectable range (year list spans ±100y otherwise). |
| `Culture` | `CultureInfo?` | Month/day names, first day of week. Defaults to `CultureInfo.CurrentUICulture` (the UI language). |
| `IsOpen` / `@bind-IsOpen` | `bool` | Open state. `IsOpenChanged(false)` fires when it closes itself (day chosen, Escape, OK): move focus back to the opener then. |

A date picker dialog (WAI-ARIA APG): `role="dialog"`, `aria-modal="true"`, a polite live
heading with the month shown, "Previous month"/"Next month" buttons, labelled month/year
selects, and a `role="grid"` of day buttons named by full date (`aria-selected` on the chosen
day's cell, `aria-current="date"` on today). Opening focuses the chosen day (or today); one
day is in the tab order. Arrows move a day/week, Home/End the week's ends, PageUp/PageDown a
month (Shift: a year), Enter/Space choose and close, Escape closes; Tab wraps inside the
dialog. Moves stop at `Min`/`Max`. Today comes from `TimeProvider` in DI when registered.
Also renders Today/Clear/OK actions. A small script places the open calendar where a
scrolling container can't clip it, lined up with the date field it belongs to, or, on its
own, with the picker's place: below, or above when there's more room there, moved sideways
to stay inside the window, and cut to its room, scrolling inside, when it is taller. Without
the script, the calendar opens below, inside its container.

---

## MaviSlider  (`MaviComponentBase`)

Range slider (a native `<input type="range">` with a drawn track and thumb),
themed by color: the inactive track is default-seven (default-five for Default and Dark), the active track and
thumb the role's fill. Unmatched attributes (`name`, `aria-describedby`, …) are
passed to the range input.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Value` / `@bind-Value` | `double` | 0 | Current value. The slider never writes it; it shows the dragged value until the parent passes a new one. |
| `Min` / `Max` | `double` | 0 / 100 | Range. |
| `Step` | `double` | 1 | Increment. |
| `ElementSize` | `ElementSize` | `Regular` | Track/thumb size. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Primary` | Track/thumb color. |
| `Label` | `string?` | — | Visible label and accessible name (a `<label for>`). |
| `ValueText` | `Func<double, string>?` | — | Sets `aria-valuetext`, e.g. `v => $"{v} %"`. |
| `Disabled` | `bool` | `false` | |
| `ValueChanged` | `EventCallback<double>` | — | The only change callback; `@bind-Value` uses it. |

> Note: `MaviSlider` is **not** an `EditForm` input — it binds via `@bind-Value` only.

---

## MaviValidationMessage  (`MaviComponentBase`)

A standalone, imperatively-driven alert-colored message line (independent of the
`EditContext`), for ad-hoc field errors.

**Methods (via `@ref`):** `void Show(string message)`, `void Hide()`.
Renders nothing until `Show` is called.
