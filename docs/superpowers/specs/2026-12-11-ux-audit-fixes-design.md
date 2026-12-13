# UX Audit Fixes — Design

**Date:** 2026-12-11 · **Status:** draft for review · **Follows:** UX/UI audit of the Material library (2026-12-11), issue #136, Phase 3 reorganization design (`docs/superpowers/specs/2026-11-11-phase3-reorganization-design.md`)

## Intent

The audit of the Material library found 68 problems: 21 high, 34 medium and 13 low. Most come from a few shared causes:

- the library hides the browser's focus ring;
- it pairs white text with mid shades;
- it builds widgets from divs without keyboard support;
- it copies the field markup into 16 components;
- it sets labels in 12px type that renders at weight 400.

This work fixes those causes, plus four standalone problems. Afterwards, keyboard and screen-reader users can operate every component, text and controls meet WCAG 2.2 AA contrast, and labels are easier to read.

## Context

- **The audit.** Its register gives each finding an ID by group:
  - B: buttons and choice controls
  - F: fields and pickers
  - O: feedback and overlays
  - N: navigation
  - D: data display
  - S: system and tokens

  The register is on a design canvas that only the owner can open, so this design restates each finding it fixes.
- **Consumers.** The consuming apps are the owner's own projects. As in Phase 3, breaking changes are acceptable, and there are no compatibility shims or `[Obsolete]` aliases *(call: the audit suggested `[Obsolete]` wrappers for one release; the Phase 3 decision wins)*. Every breaking or visible change gets a line in `docs/migration-1.0.md`, the guide Phase 3 planned.
- **Relation to Phase 3.** Project 1 shipped as 0.3.0. Projects 2–5 are designed but not started. This work:
  - takes over from Project 2 the shared field markup, the merged inputs and the unified numeric behavior, with Project 2's names and rules;
  - leaves Project 2's "no component writes its own parameters" and the Phase 2 follow-ups to Project 2, but the new code written here follows that rule;
  - adds an internal role-class table that Project 5's CSS-variable work can build on;
  - leaves namespaces, services, registration, JavaScript loading and logging to Projects 3 and 4.
- **Release.** The change is breaking, so it ships in the 1.0.0 line together with the rest of Phase 3.
- **Codebase.**
  - .NET 10 Razor class libraries.
  - Tailwind CSS 4, built into the committed `wwwroot/css/maviray.material.min.css`.
  - A bUnit/xUnit v3 suite of 1,030 tests, all passing at `bd4485c`.
  - The sample app already loads Inter from Google Fonts.
- **Owner's choices (2026-12-11).**
  - The scope is the fix list below.
  - The UI font becomes Inter.
  - The work happens on `feature/136-ux-audit-fixes`, with one local commit per phase.
  - Nothing is pushed or merged until the owner has reviewed it.

## Goals

1. Every focusable element shows a visible focus indicator. (S1, B1, F4, F6, N6)
2. Text reaches 4.5:1, and component boundaries and states reach 3:1, through tokens that a unit test checks. (S3, S4, B5, B6, F7, F9, O2, D4, N5)
3. Composite widgets follow the WAI-ARIA Authoring Practices (APG) patterns, keyboard included. (F1, F2, F5, F8, N1, N3, O1, D7)
4. Every text field shows its error text and links it. The field markup exists once, and there is one numeric input, one date input and one string input. (F3, F11, F12, F13, B11)
5. Native elements do native jobs. (B2, B3, D1, D2, D3, D5, N2)
6. The API is smaller and consistent: one icon component, two progress indicators, no third-party icon CDN, and aligned names and callbacks. (D13, O7, S5, B15)
7. Labels are readable. (B16, D15)
8. Four standalone problems are fixed: the slider's name (B4), the editor's inserts (D6), reduced motion (S2) and toast timing (O3).

That is 44 of the 68 findings, including all 21 high ones.

## Non-goals

- **The other 24 findings:**
  - B7, B8, B9, B10, B12, B13, B14 (B8's binding problem is fixed by Goal 6; its fieldset and legend are not)
  - F10
  - O4, O5, O6, O8, O9
  - N4
  - D8, D9, D10, D11, D12, D14
  - S6, S7, S8, S9
- **Phase 3's other work** (see Context).
- **Dark mode** (S6).
- **One neutral grey ramp, the second half of S4** *(call)*. Merging the default, light and dark ramps would remove `Tailwind.Theme` constants, which the owner decided to keep. Components use the default ramp for neutral text and borders, and light and dark stay as surface schemes.
- **README and CHANGELOG.** The repo updates them at release time. The migration guide records what they must say, for example the Inter font and that the library no longer needs LineIcons.

## Anti-goals (failure even if it "works")

- A visible or API change that is missing from the migration guide.
- Losing a capability:
  - format masks, attribute inference, the character counter, culture handling and validation timing;
  - the dialog's busy-then-close flow;
  - the toast progress bar.
- An ARIA role without the keyboard behavior it promises.
- Focus that moves on render, or that is trapped anywhere other than in an open modal dialog.
- Raw hex values or stock Tailwind colors in components.

---

## 1. Focus

- **One indicator everywhere.** A base-layer rule draws it:
  `:focus-visible { outline: 2px solid var(--mavi-focus-color, var(--theme-primary-ten)); outline-offset: 2px }`.
  Primary-ten is 8.63:1 on white.
- **Dark surfaces.** The dark TopNavBar and MenuVertical in dark mode set `--mavi-focus-color` to `--theme-light-one`, which is 12.63:1 on dark-eight.
- *(call)* **One outline, not per-role rings.** One indicator is easier to learn and to test. A per-role ring adds nothing that a 2px high-contrast outline lacks.
- **Components stop suppressing the outline.**
  - The `outline-none` and `focus:outline-none` classes, and `focus:ring-*` classes without a width, go from buttons, links, chips, badges, tabs and menu items.
  - A control may suppress the outline only where it draws a replacement that is at least 2px wide and 3:1. That applies to two cases:
    - text fields, which use their outline border;
    - custom tracks whose native input is visually hidden. The track draws the outline through `peer-focus-visible:`.
- **Text fields** (F4, F6):
  - At rest, the outline is 1px default-eight (#737373, 4.74:1).
  - On hover, it darkens to default-ten.
  - On focus, it is 2px in the role's text token.
  - An errored field rests at 1px in `--theme-alert-text` and also widens to 2px on focus, so focus stays visible.
  - Labels follow the same colors.
- **DropDownMenu** (N6):
  - The outline is on the trigger button, not on its icon.
  - Hover changes the color only, not the weight, so the text doesn't reflow.
  - The chevron points down when the menu is closed and up when it is open.

## 2. Color tokens

**Six tokens per role.** Each role R gets six tokens in `maviray.material.theme.css`. This applies to all twelve roles: default, primary, secondary, tertiary, accent, highlight, success, info, warning, alert, light and dark.

| Token | Use |
|---|---|
| `--theme-R-fill` | Background of filled elements. |
| `--theme-R-fill-hover` | That background on hover. |
| `--theme-on-R` | Text and icons on the fill. |
| `--theme-R-text` | Role-colored text, icons and borders on white. |
| `--theme-R-tonal` | Subtle background, for tonal badges, chips and alerts. |
| `--theme-on-R-tonal` | Text on the tonal background. |

**Values.** Each cell gives the shade the token points to and the contrast ratio of its pair.

| Role | fill / hover | on | text (on white) | tonal / on-tonal |
|---|---|---|---|---|
| primary | eight / nine | white, 4.60 | eight, 4.60 | one / ten, 7.56 |
| secondary | eight / nine | white, 5.32 | eight, 5.32 | one / ten, 8.49 |
| tertiary | six / seven | white, 7.33 | six, 7.33 | one / ten, 10.20 |
| accent | eight / nine | dark-nine, 8.52 | #7A4F00, 7.13 | one / accent text, 6.71 |
| highlight | eight / nine | white, 5.87 | eight, 5.87 | one / ten, 7.85 |
| success | nine / ten | white, 5.13 | nine, 5.13 | one / ten, 7.00 |
| info | nine / ten | white, 4.80 | nine, 4.80 | one / ten, 6.59 |
| warning | six / seven | dark-nine, 8.08 | #8A3A00, 7.82 | one / warning text, 7.13 |
| alert | eight / nine | white, 4.98 | nine, 5.62 | one / ten, 5.75 |
| default | nine / ten | white, 6.69 | nine, 6.69 | one / ten, 9.93 |
| dark | eight / nine | white, 12.63 | nine, 17.40 | one / nine, 13.82 |
| light | three / four | dark-nine, 14.34 | default-nine, 6.69 | one / ten, 6.72 |

- "white" is `#FFFFFF` and dark-nine is `#1A1A1A`.
- A shade refers to the same role's ramp unless another role is named.
- The only two colors added are #7A4F00 and #8A3A00.
- The default filled button changes from light grey with dark text to default-nine with white text (migration note).

**Contrast test.** A unit test reads the theme file, resolves the `var()` chains and checks every pair:

- on vs fill, and on vs fill-hover: at least 4.5:1;
- text vs white: at least 4.5:1;
- on-tonal vs tonal: at least 4.5:1;
- default-eight vs white: at least 3:1;
- the focus colors from section 1: at least 3:1.

A theme edit that breaks a pair fails the build.

**More roles in the enum** (S4). `ThemeColorScheme` gains `Tertiary`, `Accent` and `Highlight`. They go at the end, so the existing numeric values stay the same.

**One role-class table** *(call)*.

- An internal `ThemeRoleClasses` maps each `ThemeColorScheme` value to the literal class strings for the six tokens, in the forms that components need (`bg-`, `text-`, `border-`, `hover:` and so on).
- Components take their colors from the table instead of from their own switch blocks. As a result, every component supports the three new roles, and Tailwind sees every class literally.
- It is a first step toward Project 5's per-scheme CSS variables.

**Components converted.** Every component that has a `ThemeColorScheme` switch is converted:

- Button and the `Tailwind.Theme.Button` recipes, ButtonGroup, ButtonIcon and Link
- Chip, Card, Badge and the `Tailwind.Theme.Badge` recipes
- Toastr, Alert and Dialog
- Accordion and Panel
- Tab and MenuVertical
- Checkbox, RadioGroupItem, Switch and Slider
- the field theme (`FieldThemeStyle`) and the date picker

Components that this work removes (the spinners, Toggle and RadioButton) aren't converted.

**Mapping rules.**

- **Filled variants:** fill and on; fill-hover on hover.
- **Outlined variants:** text color and border from the text token; the tonal background on hover.
- **Text variants:** the text token; the tonal background on hover.
- **Tonal (subtle) uses:** tonal and on-tonal.
- **Choice controls** (B6):
  - The unchecked box, the radio ring and the switch track's border are 2px default-eight.
  - Checked states use the fill.
  - The slider's inactive track is default-seven (3.36:1), and its active track and thumb use the fill.
    - 2026-12-12: replaced for Default and Dark by `2026-12-12-ux-audit-follow-ups-design.md` §4 "Slider track".
- **Date picker** (F9):
  - Day numbers are default-nine.
  - The selected day uses fill and on.
  - Today's ring uses the text token.
- **Tabs** (N5): the selected tab's text and indicator use the text token, and the tab bar scrolls horizontally (`overflow-x-auto`).
- **Fields** (F7): labels and borders follow section 1, and read-only text is default-nine.

**`Tailwind.Theme` constants.** They stay as they are, shades included. Only the `Button` and `Badge` recipes change value, because components and apps use them as the library's button and badge colors *(call)*.

## 3. Keyboard patterns

Each widget follows the APG pattern named. This section lists only the choices and the parts that the codebase needs to know.

### Comboboxes (F1, F2, F8)

Dropdown and MultiSelect follow the select-only combobox pattern. AutoComplete follows the editable combobox with list autocomplete.

- **The combobox element** has `role="combobox"`, `aria-expanded`, `aria-controls` (the listbox id), `aria-activedescendant` (the active option's id, while the list is open), and `aria-labelledby` (the field label). For Dropdown and MultiSelect, this is the focusable trigger. For AutoComplete, it is the input.
- **The listbox** has `role="listbox"`. In MultiSelect it also has `aria-multiselectable="true"`.
- **Options** have the ids `{Id}-option-{index}` and `aria-selected`.
- **Keys:**
  - Down and Up open the list, or move the active option.
  - Home and End move to the first and last option.
  - Enter selects the active option. Dropdown and AutoComplete then close. MultiSelect toggles the option and stays open.
  - Space works like Enter in the select-only comboboxes.
  - Escape closes the list. In AutoComplete, a second Escape clears the text.
  - Tab commits the active option and closes in Dropdown. In MultiSelect and AutoComplete it closes without a change *(call)*.
  - Printable characters do type-ahead in the select-only comboboxes, with a 500 ms buffer. Typing on a closed Dropdown opens it.
- **Shared logic.** One internal `ListboxNavigator` holds the active index, the movement and the type-ahead for all three widgets.
- **AutoComplete announcements.** It announces its result count in a polite `role="status"` region, for example "3 results" or "No results". Its button uses real labels, "Search" and "Clear", instead of "Action".
- **Empty lists** (F13). An empty list shows a "No options" row, which can't be selected. The text is configurable through `EmptyText`.

### Date picker (F5)

The date picker follows the date picker dialog pattern.

- **Calendar button.** It is in the tab order (its `tabindex="-1"` goes) and is named "Choose date".
- **Popup.** It has `role="dialog"`, `aria-modal="true"` and `aria-label="Choose date"`. The month and year heading is a polite live region.
- **Navigation.** The previous-month and next-month buttons are named, and the month and year selects have labels.
- **Day grid:**
  - The days form a `role="grid"` with weekday column headers.
  - Each day is a button named with the full date, for example "Friday, 11 December 2026", in the field's culture.
  - The chosen day has `aria-selected="true"`, and today has `aria-current="date"`.
  - Exactly one day is in the tab order (a roving tabindex).
- **Keys:**
  - The arrows move by one day (left and right) or one week (up and down).
  - Home and End move to the start and end of the week.
  - PageUp and PageDown move by one month; with Shift, by one year.
  - Enter and Space select the day and close the picker.
  - Escape closes the picker.
- **Focus.** It moves to the selected day, or to today, when the picker opens. It returns to the calendar button when the picker closes.
- **"Today"** comes from `TimeProvider`.
- **Date maths.** An internal pure function computes the next date for each key, so the date maths is unit-tested apart from the markup.

### Menu button (N1, D7)

- **Trigger.** DropDownMenu's trigger is a `<button type="button">` with `aria-haspopup="menu"`, `aria-expanded` and `aria-controls`.
- **Menu and items.** The menu has `role="menu"`, and its items have `role="menuitem"`. Items are buttons, or links when they have an `Href`. Disabled items have `aria-disabled="true"`.
- **Keys:**
  - Enter, Space or Down on the trigger opens the menu and focuses the first item. Up opens it and focuses the last item.
  - Down and Up cycle through the items.
  - Home and End move to the first and last item.
  - Escape closes the menu and returns focus to the trigger.
  - Tab closes the menu.
  - A printable character moves to the next item that starts with it.
- **Shared component** *(call)*. One component renders the menu and handles its keys, for DropDownMenu and for the tables' main and row context menus.
- **Table row menus** anchor to their trigger button, not to the mouse position. They open above the button on the last rows, as today.

### Tabs (N3)

- **Roles:**
  - `MaviTabNavBar` renders `role="tablist"`.
  - Each `MaviTab` is a `<button type="button" role="tab">` with `aria-selected`, `aria-controls` and a roving tabindex.
  - `MaviTabContent` has `role="tabpanel"` and `aria-labelledby`.
- **Keys:**
  - Left and Right move to a tab and activate it (automatic activation) *(call: the panels are already rendered, so activating on focus costs nothing)*. The movement wraps at both ends.
  - Home and End move to the first and last tab.
  - Disabled tabs are skipped.
- **Forms.** `type="button"` stops tabs from submitting a surrounding form.

### Dialog (O1)

- **Native element.** `MaviDialog` renders a native `<dialog>` and opens it with `showModal()`, through a small JS module that is imported lazily, like the dropdown module. The browser provides the focus trap, Escape, inert page content and the return of focus.
- **Name.** The title is an `<h2>` that names the dialog through `aria-labelledby`.
- **Escape.** Escape (the `cancel` event) acts like the close button. While the dialog is busy, Escape is ignored.
- **Scrolling.** The page doesn't scroll behind an open dialog: `body:has(dialog[open]) { overflow: hidden }`.
- **Backdrop.** The `::backdrop` pseudo-element replaces the overlay div, and the backdrop opacity option still applies.

## 4. Field shell and merged inputs

### One shell

- **What it renders.** A `MaviFieldShell` component renders, once for every text-style field:
  - the container;
  - the label and the required asterisk;
  - the start icon;
  - the end icon or spinner;
  - the outline (fieldset and legend);
  - the helper text and the error text.
- **The control.** Each input passes its control element (input, textarea or trigger) as child content. That keeps the `peer` sibling order that the CSS relies on.
- **Visibility.** Razor components are public, so the shell is public too. It is documented as part of the library's own infrastructure.
- **How the shell gets the field's state.** Parameters or an interface: the builder decides.
- **Fields that use it:** InputString, TextArea, InputNumber, InputDate, Dropdown, MultiSelect and AutoComplete.

### Error text (F3)

- **Rendering.** When the field has validation messages, or an error set with `SetError`, the shell renders them in `<div id="{Id}-error">` with an error icon, in `--theme-alert-text`.
- **Helper text.** The error text replaces the helper text while it shows *(call: this is Material's convention, and two lines of grey and red under one field compete for attention)*.
- **Linking.** `aria-describedby` lists the ids of what is rendered (the helper text or the error text), and nothing that isn't rendered. `aria-invalid="true"` is set while the field has an error.
- **Opt-out.** `ShowErrorText`, true by default, lets an app that renders its own messages turn the error text off (migration note).
- **Switch and Checkbox** (B11) follow the same `aria-describedby` rule.

### Merged inputs (F12, F11)

These follow Phase 3 Project 2's table and rules, unchanged:

- `MaviInputNumber<TValue>` replaces `MaviInputShort`, `…Integer`, `…IntegerNullable`, `…Long`, `…Float`, `…Double`, `…DoubleNullable`, `…Decimal` and `MaviNumericInputBase`. It supports `short`, `int`, `long`, `float`, `double` and `decimal`, and their nullables.
- `MaviInputDate<TValue>` replaces `MaviInputDate` and `MaviInputDateNullable`. It supports `DateTime` and `DateTime?`.
- `MaviInputString` gains `ConvertEmptyToNull` and replaces `MaviInputStringNullable`.
- **Numeric behavior** is Project 2's:
  - `Min`, `Max` and `Step` are `decimal?`;
  - out-of-range values produce a validation error for every type, and `[Range]` is inferred for every type;
  - `DecimalPlaces` and scientific notation apply to the fractional types;
  - a non-nullable number shows `0` when its value is 0 (F11);
  - the input element and culture rules are unchanged from Project 2.

### Smaller field fixes (F13)

- **Hover reaches the field.** The overlays (the label, the outline, and icons that aren't buttons) are `pointer-events-none`.
- **Date format hint.** A date field that accepts typed text shows its expected format as helper text when the app gives none, for example "Format: dd.MM.yyyy".
- **One culture.** Date fields parse and display in one culture: `FormatCulture`, otherwise `CurrentCulture`.
- **Empty lists:** see section 3.

## 5. Native elements

- **Switch** (B2).
  - `MaviToggle` and `MaviSwitch` merge into `MaviSwitch`, with Toggle's inset look, which is Material 3's switch.
  - It renders one `<input type="checkbox" role="switch">` with a `<label for>`. The input is visually hidden but focusable, and it has a change handler.
  - The track is `aria-hidden` and draws the focus outline.
  - There is one tab stop.
- **RadioButton** (B3). `MaviRadioButton` is removed. `MaviRadioGroup` with `MaviRadioGroupItem` replaces it.
- **Pagination** (D1).
  - It is a `<nav aria-label="Pagination">` with `<button type="button">` elements named "First page", "Previous page", "Next page" and "Last page".
  - The buttons are disabled at the ends.
  - The current page text stays visible.
  - One internal pagination component serves both tables.
- **Sorting** (D2).
  - Sortable headers carry `aria-sort` (ascending, descending, or none) and contain a `<button type="button">` with the column title. Headers that can't be sorted have no `aria-sort`.
  - The ascending arrow points up.
  - When a row click handler is set, clickable cells render a button.
- **CssGridTable** (D3).
  - Its divs carry `role="table"`, `rowgroup`, `row`, `columnheader` and `cell`.
  - It sits in a horizontally scrolling wrapper with `role="region"`, an `aria-label` and `tabindex="0"`.
- **Badge** (D5).
  - It is a `<button type="button">` when it has a click handler, and a `<span>` otherwise.
  - Its name is the `Title`, visually hidden, followed by the count. The count is visible text and isn't `aria-hidden`.
  - For the count pill, see section 7.
- **MenuVertical** (N2).
  - The markup is `<nav aria-label>` (default "Main"), then `<ul>`, then `<li>`.
  - Items with an `Href` are links, with `aria-current="page"` when active. Other items are buttons.
  - Groups are buttons with `aria-expanded`.
  - When the menu is collapsed, the item text stays in the DOM, visually hidden, so items keep their names. The `title` remains as a tooltip.

## 6. API surface

### One icon (D13)

- **Parameters.** `MaviIcon` has:
  - `Name` (`IconName`);
  - `Variant` (`IconVariant`: Outline, Solid or Mini; Outline by default);
  - `Size` (`IconSize`);
  - `Title` and `Class`.
- **Accessibility.**
  - Without a `Title`, it renders `aria-hidden="true"` and `focusable="false"`.
  - With a `Title`, it renders `role="img"` and a `<title>`.
- **Clicks.** It has no click handler. Clickable icons go in `MaviButtonIcon`.
- **Color.** It draws in `currentColor`, and apps color it through `Class` *(call: the old `IconColor` took CSS named colors, which are outside the theme)*.
- **Test hook.** It renders `data-icon="{Name}"`.
- **Names.** `IconName` has the 286 names without the style suffix. `Save` exists only in Mini, and it renders that path in every variant.
- **Removed.** `MaviIconOnline`, `MaviIconSolid` and `MaviIconMini`, and their three enums.

### Bundled icons (S5)

- Every icon that the library itself draws is a `MaviIcon`: alerts, the dialog's close button, field and picker chevrons and calendars, menus, tables and toasts.
- Icon parameters stay strings, so an app's own LineIcons classes still work. When an app gives none, the library draws its built-in `MaviIcon` instead of a LineIcons default.
- The library no longer needs LineIcons.

### Progress (O7)

- **Replaces.** `MaviProgressCircular` and `MaviProgressLinear` replace the six spinners (`MaviSpinner`, `…Equalizer`, `…Grid`, `…Roller`, `…Star` and `…StarRotate`) and `MaviSpinnerBase`.
- **Semantics.** Both have `role="progressbar"` and an `aria-label` from `Label` ("Loading" by default).
  - With `Value` (0–100), the indicator is determinate and sets `aria-valuenow`.
  - Without it, the indicator is indeterminate.
- **Look.**
  - The indicator uses the role's text token, and the track is default-three.
  - The circular sizes are 20, 32 and 48px for Small, Regular and Large.
- **Use.** The dialog's busy state and the tables' loading state use the circular indicator.

### Aligned names and callbacks (B15)

- **Slider:** `Size` becomes `ElementSize`, and `Color` becomes `ThemeColorScheme`.
- **Switch, Checkbox and Slider:** the `…StatusChange` and `SliderValueChanged` callbacks go. `ValueChanged`, with `@bind-Value`, is the one change callback.
- **RadioGroup:** `ValueChanged` becomes `EventCallback<TValue?>`, so `@bind-Value` works. This fixes B8's binding part.
- **Namespaces** stay for Project 4.

## 7. Readable labels

- **Font.** `--font-ui` becomes `"Inter", system-ui, -apple-system, "Segoe UI", sans-serif`. Apps load Inter; the sample app already does.
- **`LABEL_*` recipes:** `font-medium` becomes `font-semibold`, `leading-none` becomes `leading-5`, and `tracking-wide` goes.
- **Buttons and ButtonGroup:**

| Size | Height | Label |
|---|---|---|
| Small | 32px (`h-8`) | 13px, semibold |
| Regular | 40px (`h-10`) | 14px, semibold (`LABEL_LARGE`) |
| Large | 48px (`h-12`) | 16px, semibold |

- **No forced uppercase.** Dialog and ErrorHandler stop setting `TextTransform.UpperCase`.
- **Chips:** 13, 14 and 16px, semibold, with normal tracking, for Small, Regular and Large.
- **Badge counts:** 12px semibold, on a pill at least 20px high (`min-w-5 h-5 px-1.5`), in the fill and on colors of the badge's role.
- **Menu and `Tailwind.Theme.Badge` count pills:**
  - 12px semibold, with normal tracking;
  - the tonal pair, or fill and on in dark mode.

## 8. Standalone fixes

- **Slider name** (B4).
  - `Label` renders a `<label for>`.
  - Unmatched attributes are passed to the range input.
  - `ValueText` (`Func<double, string>?`) sets `aria-valuetext`.
- **Editor inserts** (D6).
  - The image file input is visually hidden (`sr-only`) instead of `display:none`, and it has a label.
  - The table-size picker's cells are buttons named "{rows} × {columns} table".
  - The link dialog's fields have a `<label for>`.
- **Reduced motion** (S2).
  - A `prefers-reduced-motion: reduce` block in the base layer cuts transitions and animations to almost nothing.
  - Recipes with transitions add `motion-reduce:transition-none`.
  - Progress indicators are exempt through `data-mavi-motion="essential"` and spin more slowly instead, because a frozen spinner looks like a hang *(call)*.
- **Toast timing** (O3).
  - Each toast has its own timer and `CancellationTokenSource`.
  - Hovering over a toast, or focusing an element inside it, pauses its timer and its progress bar. Leaving resumes the timer with the time that was left.
  - A toast's timer starts only when the toast is shown, so toasts that wait beyond `MaxVisible` don't expire unseen.
  - The timers use `TimeProvider`: the registered one, otherwise `TimeProvider.System`. That lets tests control time.

---

## Testing and verification

- **Tests first.** Every behavior change gets a failing bUnit test first. The tests cover:
  - roles and ARIA attributes;
  - keyboard handling, by sending the key;
  - focus moves, through bUnit's `VerifyFocusAsyncInvoke`;
  - callbacks.
- **Merges keep their behavior.** The existing input tests move to the merged components and keep passing. Each of Project 2's numeric rules gets a test.
- **Stylesheet checks.** A test reads the built `min.css` and checks for the focus rule, the reduced-motion block, the dialog's scroll lock and every class in the role-class table.
- **Contrast test:** see section 2.
- **The full suite passes** after every task.
- **Owner's visual check.** The plan ends with a checklist for the sample app. It covers the focus outline, the colors per scheme, the new font and sizes, and each keyboard pattern. The author can't see a browser in these sessions.

## Left to the builder

- The markup inside the shell and the widgets, beyond the roles, attributes and keys this design gives.
- Internal type names other than the ones this design names.
- How the field shell receives the field's state, and the shape of the shared menu's item model.
- Test names.

## Calls made by the author (for review)

1. There are no `[Obsolete]` shims. Breaking changes go in `docs/migration-1.0.md`.
2. One global focus outline instead of per-role rings.
3. Six tokens per role and an internal role-class table. The new roles go at the end of the enum.
4. The three grey ramps stay, because the owner decided to keep the constants.
5. In `Tailwind.Theme`, only the `Button` and `Badge` recipes change value.
6. Tab commits the active option in a select-only combobox, and doesn't in MultiSelect or AutoComplete.
7. One shared menu component serves DropDownMenu and the table menus.
8. Tabs activate when the arrow keys reach them.
9. The error text replaces the helper text while it shows, and `ShowErrorText` lets an app turn it off.
10. Toggle merges into Switch, with Toggle's inset look.
11. `MaviIcon` has no named-color parameter and no click handler.
12. Progress indicators keep spinning, more slowly, under reduced motion.
