# Changelog

Changes to the Maviray.Blazor.Components packages (Core, Material, Tailwind).

## 1.3.0 (2026-12-17)

### Added

- Three theme tokens for the tables, in `maviray.material.theme.css`, which an app can override like any other theme
  color (#194): `--theme-table-header` (#F7F7F5) is the background of a table's header and footer,
  `--theme-on-table-header` (#59636E) is the text on it, at 5.7:1, and `--theme-table-border` (#D8DEE4) is the table's
  outline and its lines.

### Changed

- `MaviInMemoryTable` and `MaviCssGridTable` have a header and a footer that stand apart from the rows (#194). The
  header, its filter row included, and the footer have the `--theme-table-header` background. Column titles are small,
  semibold, uppercase and letter-spaced, and they and the footer's text are in `--theme-on-table-header`.
- The tables' outline and the lines under the titles, under the filters and between rows are `--theme-table-border`,
  darker than the #F0F0F0 and #E3E3E3 lines before. `MaviCssGridTable` no longer draws a 2px line above its footer.
- The tables' menu buttons, the table's and each row's, darken on hover (`--theme-default-three`) and more while
  pressed (`--theme-default-four`). Their hover was lighter than the header and than a hovered row, so it didn't show.

## 1.2.3 (2026-12-14)

### Fixed

- Pressing Escape in a field of a `MaviDrawer` or `MaviDialog` no longer loses what was just typed (#188). A text,
  number or date field, or a `MaviTextArea`, that isn't `Immediate` sends its value when it loses focus, but Escape
  closed the drawer or dialog first: the drawer's `CanClose`, or the dialog's button handler, saw the value from before
  the typing. Escape now sends the field's value first, as a click on the × does, and focus stays in the field when the
  drawer stays open. An Escape that closes an open list still closes only the list.

## 1.2.2 (2026-12-14)

### Fixed

- A scrolling container, such as `MaviDrawer`'s body or a scrolling table, no longer cuts off the popup of a
  `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete` or `MaviDatePicker`, `MaviInputDate`'s included (#174). Each
  places its popup from its field with fixed coordinates, as `MaviDropDownMenu` and the tables' menus do: below the
  field, or above it when the room below is smaller than the popup and the room above is larger.
- A popup taller than the room on its side is cut to that room and scrolls inside, so its last items stay reachable. An
  open popup follows its field while the page or a container scrolls, when the window resizes and when the popup's own
  size changes, such as an autocomplete's list while you type.
- A list keeps its field's width. The calendar keeps its own width, lines up with the field's left edge, and moves left
  where it would pass the window's right edge. In a window narrower than the calendar, it is narrowed to the window and
  scrolls sideways.
- If an input's script fails, the input logs a warning and keeps working, with its popup inside its container as
  before, where a scrolling container can cut it off. As with the menus, an ancestor with a `transform`, `filter` or
  `contain` that hides its overflow can still cut a popup off.
- Known limitation: on Blazor Server, a popup shows for about one round trip where it used to, below its field inside
  its container, before it moves into place. The menus do the same.

## 1.2.1 (2026-12-14)

### Changed

- The packages' code is the same as in 1.2.0. This release updates only how they are built and tested: the publish
  workflow uses newer versions of its GitHub Actions, and the tests use `Microsoft.Extensions.TimeProvider.Testing`
  11.1.0.

## 1.2.0 (2026-12-14)

### Added

- `MaviDrawer`, a modal side panel, in `Maviray.Blazor.Components.Material.Components.Feedback`. It slides in from the
  right edge, or from the left with `Side="DrawerSide.Left"`, where `DrawerSide` is in
  `Maviray.Blazor.Components.Core.Enums`. It has a fixed header with the heading and a close button, a body that
  scrolls, and an optional fixed footer (`FooterContent`). Like `MaviDialog`, it is a native `<dialog>` opened as a
  modal dialog: focus stays inside it, and goes back to where it was when the drawer closes.
- The close button, Escape, a click on the backdrop (with `CloseOnBackdropClick`) and a close the browser makes by
  itself ask `CanClose`, so an app can ask before it discards changes. `Hide()` always closes, and `OnClosed` is raised
  once per close. While `Busy`, a spinner covers the body and the drawer ignores those requests.
- Dialogs and toasts opened inside the drawer show above it. With reduced motion the drawer doesn't slide. The sample
  app has a Drawer page.
- Known limitation: a dropdown or date picker near the bottom of the drawer's body opens cut off until the body is
  scrolled (#174).

## 1.1.3 (2026-12-14)

### Fixed

- `MaviTabNavBar` applies `Class` to its tab list, the element that already takes `Id` and `Style`, after its own
  classes. Before, it ignored `Class`, so an app couldn't space or restyle the bar through it.

## 1.1.2 (2026-12-14)

### Fixed

- `MaviTabNavBar`: the tab bar no longer shows a vertical scrollbar a pixel tall at its right end. Since 0.4.0 every
  tab bar had one, even when all its tabs fit. The tabs hang 1px below the bar, so the selected tab's underline covers
  the bar's line, and the bar, which scrolls sideways, could also scroll up and down by that pixel. The bar keeps its
  height and look, and when the tabs don't fit, the line runs under every tab as the bar scrolls.
- The tabs now sit in a `div` inside the tab list, and that `div` draws the line. An app rule that selects the tabs as
  direct children of the tab list (`[role="tablist"] > [role="tab"]`) needs updating, and a workaround such as
  `[role="tablist"] { padding-bottom: 1px; }` is no longer needed.

## 1.1.1 (2026-12-13)

### Fixed

- `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`: the active option in an open list shows its 2px outline only
  after a key opens the list or moves the option, the way `:focus-visible` works for focus. Before, mouse users saw it
  too: opening a list, or getting autocomplete results, outlined an option right against the popup's border, so the
  list looked double-bordered. With the mouse, no option has an outline, as in 0.3.x, and the active option shows only
  its background color.

## 1.1.0 (2026-12-13)

### Added

- The six spinners are back: `MaviSpinner`, `MaviSpinnerEqualizer`, `MaviSpinnerGrid`, `MaviSpinnerRoller`,
  `MaviSpinnerStar` and `MaviSpinnerStarRotate`, in `Maviray.Blazor.Components.Material.Components.Spinner`. They have
  their pre-1.0 look, names and parameters, so markup written for 0.x works unchanged. `MaviProgressCircular` and
  `MaviProgressLinear` stay as they are, and the dialog and table overlays still use them. The sample app has a
  Spinners page again.
- Compared with 0.x, the spinners:
  - have an accessible name, "Loading" by default, which `AriaLabel` changes;
  - pass `Id`, `Class`, `Style` and other attributes to their root element;
  - keep moving at a third of the speed when the user asks for reduced motion;
  - show Tertiary, Accent and Highlight in their own colors instead of grey;
  - apply `Scale` in every culture (a decimal comma used to leave them at full size);
  - start the equalizer's bars out of step, as intended, and draw a Large equalizer's label at 14px.

## 1.0.3 (2026-12-13)

### Fixed

- `MaviInputDate`: picking a date in the calendar after typing a date the field couldn't read now also clears the error
  shown by `ValidationMessage` and `ValidationSummary`. Before, the message stayed until something else updated the
  form.

## 1.0.2 (2026-12-13)

### Fixed

- `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`: an `aria-label` or `aria-labelledby` the app passes names
  the field again, as it did before 1.0. Since 1.0 the field's visible label named it instead, so in a table a screen
  reader read the same short label in every row. The field's option list now has the same name as the field.

## 1.0.1 (2026-12-13)

### Fixed

- `MaviCheckbox`, `MaviSwitch` and `MaviRadioGroupItem`: in a layout that scrolls an inner element, clicking one of
  these controls low on the page scrolled the whole page out of view and left it blank. The control's hidden input now
  stays inside its label.

## 1.0.0 (2026-12-13)

The first stable release. It makes the components usable with the keyboard and screen readers, merges near-duplicate
components, and takes every color from role tokens. It has breaking changes: the
[migration guide](docs/migration-1.0.md) lists every API, visual and behavior change.

### Upgrade notes

Check these when you update an app:

- **Merged components.**
  - `MaviIcon` replaces `MaviIconOnline`, `MaviIconSolid` and `MaviIconMini`. Its `IconName` uses the Heroicons names.
  - `MaviInputNumber<TValue>` replaces the eight number inputs.
  - `MaviInputDate<TValue>` replaces `MaviInputDateNullable`.
  - `MaviInputString` with `ConvertEmptyToNull` replaces `MaviInputStringNullable`.
  - `MaviSwitch` replaces `MaviToggle`, and `MaviRadioGroup` replaces `MaviRadioButton`.
  - `MaviProgressCircular` and `MaviProgressLinear` replace the six spinners.
- **Change callbacks.** `ValueChanged` and `@bind-Value` replace `SwitchStatusChange`, `ToggleStatusChange`,
  `CheckBoxStatusChange` and `SliderValueChanged`. `MaviRadioGroup.ValueChanged` receives the value itself.
- **App setup.**
  - Load the Inter font (weights 400 to 700): it replaces Lato as the UI font.
  - The LineIcons stylesheet is no longer needed.
  - Link the library stylesheet first and your app's own Tailwind build after it.
- **Components keep their own state.** These components no longer write their own parameters, so a parent re-render no
  longer resets what they show:
  - the text fields;
  - `MaviRadioGroup`, `MaviSlider` and `MaviDatePicker`;
  - `MaviAlert` and `WysiwygEditor`.

  Code that read a shown value back through `@ref` now gets the parameter the app set.
- **Text fields show their own error text.** Remove a separate `<ValidationMessage>` for them, or set
  `ShowErrorText="false"`.
- **Menu items with `NavigateTo` are links.** In `MaviDropDownMenu` and `MaviMenuVertical` they navigate by themselves,
  so an `ItemClicked` handler must not navigate for them too.
- **Removed and renamed API.**
  - `MaviMaterialInputBase.SetThemeColors()` and its color fields are removed.
  - The `Tailwind.Theme.NavLink` color recipes are removed.
  - `TableParameters.DisplaySelectColumn` and `TableParameters.SortOrder` are removed.
  - `MaviDialogBaseParameters.SpinnerSize` is renamed `ProgressSize`.
  - `MaviToastr` and `MaviToastNotification` move to `Maviray.Blazor.Components.Material.Components.Feedback`.

### Accessibility

- Every focusable control shows the same 2px focus outline. Text fields show focus with their own 2px border.
- These components follow the WAI-ARIA Authoring Practices and work with the keyboard:
  - `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete` are comboboxes.
  - The date picker is a dialog with a grid of days.
  - `MaviDropDownMenu` and the tables' menus are menu buttons.
  - The tabs move with the arrow keys.
  - `MaviDialog` is a native modal `<dialog>`. It keeps focus inside while open and returns focus to the control that
    opened it.
- `MaviMenuVertical` is a navigation landmark made of real links and buttons.
- The stylesheet honors the reduced-motion setting.

### Look and feel

- Every color role has six tokens: fill, fill hover, on, text, tonal and on tonal. Their contrast is checked, and the
  components take their colors from them.
- `ThemeColorScheme` gains Tertiary, Accent and Highlight.
- Inter is the UI font. Button labels are semibold, and buttons are 32, 40 and 48px high.
- Toasts show above an open dialog, where they can be clicked and screen readers announce them.

### Fixed

- These parameters had no effect and now work:
  - `MaviDialog.CloseOnBackdropClick`;
  - the tables' pagination texts;
  - `MaviInMemoryTable`'s `Striped` and `Condensed`;
  - the tables' loading overlay settings.
- `MaviCssGridTable` now applies a `Condensed` change made after its first render.
- `MaviSlider` works under cultures that use a decimal comma.
- A script that fails to load, times out or is called after dispose no longer ends a Blazor Server circuit. The
  component logs it or ignores it.

### Dependencies

- The packages depend on ASP.NET Core 10.0.16. It fixes a high-severity denial-of-service advisory in
  `Microsoft.Extensions.Validation` (GHSA-rqwp-67g9-2w53).
- HtmlSanitizer moves to 11.0.88.

## 0.4.0 (2026-12-13)

No code changes: the same code as 1.0.0. The 1.0.0 release was published as 0.4.0 by mistake, minutes before it was
published again as 1.0.0. Use 1.0.0.

## 0.3.2 (2026-12-10)

### Fixed

- WysiwygEditor: while the editor starts, `GetContentAsync()`, the toolbar's Save and code view use the `Content` the
  editor was given. They read the still-empty editing area, so a save in that moment stored empty content and cleared
  the bound value. Leaving the editing area in that moment no longer clears it either.

## 0.3.0 (2026-12-08)

No code changes: the same code as 0.2.12. This release was meant to be 0.2.13 and got a new minor version by mistake.

## 0.2.12 (2026-12-08)

### Fixed

- Date inputs: a read-only field's calendar button is disabled and gray, as on a disabled field. It opened the calendar
  and let the user pick a new date.

## 0.2.11 (2026-11-14)

No code changes.

- The packages declare their license with the `MIT` license expression, so package feeds show it. `LICENSE.txt` still
  ships in each package, and the copyright reads 2025-2026.
- The package README describes the components and how to install the packages from GitHub Packages.
- The Claude Code skills for using these libraries ship as the `maviray-material` plugin.

## 0.2.10 (2026-11-11)

### Upgrade notes

Check these when you update an app:

- **Text, number and date inputs update their bound value on change, not on every keystroke.** The value is applied when
  the user leaves the field or presses Enter, like Blazor's built-in inputs. Set `Immediate="true"` on an input that
  must update while typing. `MaviTextArea` keeps live updates while `ShowCharacterCount` is on.
- **Validation runs once per change** instead of on every keystroke.
- **Lifecycle traces log at Debug** (they logged at Information). With `EnableLifecycleLogging` on, set the `Maviray`
  log category to Debug to see them.
- **`WysiwygEditor` sanitizes HTML** going into and out of the editor with HtmlSanitizer. Links it inserts must be
  http(s), mailto, tel or relative URLs. To change the sanitizer policy, register your own `Ganss.Xss.IHtmlSanitizer`
  in DI.
- **Blazor WebAssembly Release builds now trim these libraries** (they are marked trimmable). Run a Release publish of
  your WebAssembly app once and click through it.
- **`IconSolidType.DocumentCheckSolid` renders an icon** (it rendered nothing).

### Look and feel

- Dropdown and MultiSelect option lists have a thin gray scrollbar. The components already used these scrollbar classes,
  but Tailwind didn't generate them until 4.3.
- Icon buttons center their icon.
- A focused read-only field shows the accent label, icon and 2px outline again.
- Floating labels and focus styling come from CSS, so text inputs and AutoComplete no longer make a server round-trip
  on focus and blur.
- The default sans-serif font stack is unchanged: Tailwind 4.3 changed its default, and the stylesheets keep the 4.1
  one.

### Fixed

- Tabs: `OnTabClick` fired once per earlier re-render of the parent; it now fires once per click.
- Inputs: removed inputs detach from the `EditContext` (each input leaked a handler; date inputs leaked two).
- Numeric and date inputs format with `CurrentCulture` instead of `CurrentUICulture`; negative numbers no longer render
  blank in cultures such as sv-SE.
- AutoComplete: stale search results are dropped, and an endless render loop in hidden containers is gone.
- Toastr: auto-dismiss timers are cancelled when the component is disposed.
- Tables: enum columns show `[Display]` names; the global search refilters; filtering returns to page 1; the table
  re-renders when the parent passes new parameters; `long` values beyond the `int` range sort correctly; missing cells
  and null values sort after all values when ascending (first when descending, which reverses the order).
- Popups listen for outside clicks only while open.
- Date inputs: trimming reports no warnings for their JavaScript callbacks.

### Performance

- Inputs send far fewer events to the server (change-based binding, CSS focus styling).
- `CssManager.Combine` gains a `params ReadOnlySpan<string?>` overload that allocates only its result; the array
  overload uses it.
- Icons are looked up with a switch instead of reflection, and their path lists are built once.
- Tables look cells up by column key (`MaviTableRow.GetCell`), compute sort keys once per row, and render row menus only
  while open.

### Dependencies

- Microsoft.AspNetCore.Components, Components.Forms, Components.Web, Microsoft.JSInterop and
  Microsoft.Extensions.Logging.Abstractions 10.0.15.
- HtmlSanitizer 11.0.26.
- The stylesheets are built with Tailwind CSS 4.3.5 and @tailwindcss/typography 0.5.20. They ship prebuilt in the
  packages, so apps install nothing.

### Building this repository

- Shared library settings live in `src/Directory.Build.props`, and package versions in `Directory.Packages.props`.
- The .NET analyzers run at level 10.0, and warnings fail the build.
- The Tailwind CSS builds only when its inputs change, including in Visual Studio. `-p:SkipTailwindBuild=true` builds
  without Node.js and uses the committed CSS.
