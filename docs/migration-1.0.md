# Migrating to 1.0

## App setup

- The library no longer needs the LineIcons stylesheet. Load it only if your own icon strings use it.

- Load the Inter font. `--font-ui` is now Inter; Lato is no longer used.
- Every color role has six tokens that apps can use directly: `--theme-<role>-fill`, `--theme-<role>-fill-hover`, `--theme-on-<role>` (text on the fill), `--theme-<role>-text` (role-colored text and borders on white), `--theme-<role>-tonal` and `--theme-on-<role>-tonal` (text on the tonal background). The roles are default, primary, secondary, tertiary, accent, highlight, success, info, warning, alert, light and dark.

## Removed and merged components

- `MaviIconOnline`, `MaviIconSolid` and `MaviIconMini`, and the enums `IconOnlineType`, `IconSolidType` and `IconMiniType`, are replaced by `MaviIcon` with `IconName` and `IconVariant` (`Outline`, `Solid` or `Mini`). `IconOnlineType.XOnline` becomes `Name="IconName.X"` (Outline), except the names in "Renamed icon names" below; `IconSolidType.XSolid` becomes `Name="IconName.X" Variant="IconVariant.Solid"`; `IconMiniType.XMini` becomes `Name="IconName.X" Variant="IconVariant.Mini"`. `Save` exists only as a Mini glyph and draws that in every variant.
- `MaviInputShort`, `MaviInputInteger`, `MaviInputIntegerNullable`, `MaviInputLong`, `MaviInputFloat`, `MaviInputDouble`, `MaviInputDoubleNullable` and `MaviInputDecimal`, and their base `MaviNumericInputBase`, are replaced by `MaviInputNumber<TValue>`. It takes `short`, `int`, `long`, `float`, `double` and `decimal` and their nullables; `TValue` comes from `@bind-Value`, so `<MaviInputInteger @bind-Value="_model.Age" />` becomes `<MaviInputNumber @bind-Value="_model.Age" />`, and `<MaviInputDoubleNullable @bind-Value="_model.Weight" />` becomes `<MaviInputNumber @bind-Value="_model.Weight" />`. Any other type throws `InvalidOperationException` on first render.
- `MaviInputDateNullable` is replaced by `MaviInputDate<TValue>`, which takes `DateTime` or `DateTime?`; `TValue` comes from `@bind-Value`, so `<MaviInputDateNullable @bind-Value="_model.Due" />` becomes `<MaviInputDate @bind-Value="_model.Due" />`. Its clear button (`ShowClearButton`) shows only for a `DateTime?` field. Any other type throws `InvalidOperationException` on first render.
- `MaviInputStringNullable` is replaced by `MaviInputString` with `ConvertEmptyToNull="true"`: empty or whitespace-only text binds `null`. Without it (the default), emptied text binds `""`, as `MaviInputString` always did.

## Renamed and changed parameters

- `MaviIcon` has no `IconColor`: it draws in `currentColor`, so color it with a text class in `Class`. It has no `OnClick`; put clickable icons in `MaviButtonIcon`. Its size parameter is `Size` (was `IconSize`).
- The library's own default icons are bundled `MaviIcon`s. These string parameters now default to `null` (they were LineIcons classes): `MaviDropdown.DropdownIcon`, `MaviMultiSelect.DropdownIcon`, `MaviDropDownMenu.IconCollapsed` and `IconExpanded`. A non-empty string still renders `<i class="...">`, so an app's own icon font classes keep working.
- `MaviAutoComplete.EndIcon` no longer defaults (it was the unusable `material-symbols:search`). When it is empty the bundled search icon is drawn, and the clear icon still shows while there is text. An app's own `EndIcon` string still renders as `<i class="...">`.
- `MaviButtonIcon` gains `Name` (`IconName?`), drawn when `Icon` is empty.
- `MaviInputNumber`'s `Min`, `Max` and `Step` are `decimal?` for every type (they were the component's own type). Whole numbers need no change; write fractions with the m suffix: `Min="0.5m"`. `Step` defaults to 1 for the integer types; the fractional types use a text input and ignore it (they defaulted to 0.01 and rendered it).
- `MaviInputNumber`'s `DecimalPlaces` and `AllowScientificNotation` apply to `float`, `double` and `decimal` (`MaviInputDecimal` had no `AllowScientificNotation`); the integer types ignore them.

- `ThemeColorScheme` has three new values after `Light`: `Tertiary`, `Accent` and `Highlight`. Existing values keep their numbers.
- `MaviBadge` gains `ThemeColorScheme` (default `Default`). Its count pill is now a colored pill in the role's fill and on colors.
- `MaviSlider`: `Size` is now `ElementSize` and `Color` is now `ThemeColorScheme`. `SliderValueChanged` is removed; use `@bind-Value` or `ValueChanged`.
- `MaviSlider` has a new `Label` (rendered as a label for the range input) and `ValueText` (a `Func<double, string>` that sets `aria-valuetext`). Unmatched attributes are passed to the range input.
- The text fields (`MaviInputString`, `MaviTextArea`, `MaviInputNumber`, `MaviInputDate`, `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete`) have a new `ShowErrorText` (default `true`); see "Behavior changes".
- For apps that derive their own field from `MaviMaterialInputBase`: `TextAlertColor` is removed (use `text-(--theme-alert-text)`), `FieldThemeStyle` is computed from the scheme and the error state, and `SetThemeColors` no longer sets it. The label, outline, icons, helper text and error text are drawn by the public `MaviFieldShell`: put the control inside `<MaviFieldShell Field="this">`. `InferValuesFromAttributes` no longer sets `Label` and `Required`, and an `InferTypeSpecificAttributes` override should keep what it infers in the component's own fields; `InferMaxLength` reads `[MaxLength]` or `[StringLength]`.
- `ButtonLabel` on the text fields defaults to `null` (it was `"Action"`). An unset label still reads "Action", and `MaviAutoComplete`'s end button now reads "Search" (it read "Action", because the default was never empty).

## Renamed icon names

`IconName` uses the Heroicons spelling. Every other old name only loses its `Online`, `Solid` or `Mini` suffix. The old enum member without its suffix becomes:

| Old name | New name |
|---|---|
| `ArchiveBoxArrow` | `IconName.ArchiveBoxArrowDown` |
| `ArrowRightLeft` | `IconName.ArrowsRightLeft` |
| `BackSpace` | `IconName.Backspace` |
| `BarsFour` | `IconName.Bars4` |
| `BarsThree` | `IconName.Bars3` |
| `BarsThreeBottomLeft` | `IconName.Bars3BottomLeft` |
| `BarsThreeBottomRight` | `IconName.Bars3BottomRight` |
| `BarsThreeCenterLeft` | `IconName.Bars3CenterLeft` |
| `BarsTwo` | `IconName.Bars2` |
| `BatteryFull` | `IconName.Battery100` |
| `BatteryHalf` | `IconName.Battery50` |
| `BatteryZero` | `IconName.Battery0` |
| `Breaker` | `IconName.Beaker` |
| `Bugant` | `IconName.BugAnt` |
| `BuildingOfficeTwo` | `IconName.BuildingOffice2` |
| `ChartBubbleBottom` | `IconName.ChatBubbleBottomCenter` |
| `ChartBubbleBottomCenterText` | `IconName.ChatBubbleBottomCenterText` |
| `ChartBubbleLeft` | `IconName.ChatBubbleLeft` |
| `ChartBubbleLeftElispis` | `IconName.ChatBubbleLeftEllipsis` |
| `ChartBubbleLeftRight` | `IconName.ChatBubbleLeftRight` |
| `ChartBubbleOvalLeft` | `IconName.ChatBubbleOvalLeft` |
| `ChartBubbleOvalLeftElipsis` | `IconName.ChatBubbleOvalLeftEllipsis` |
| `CheckDoubleDown` | `IconName.ChevronDoubleDown` |
| `CheckDoubleLeft` | `IconName.ChevronDoubleLeft` |
| `CheckDoubleRight` | `IconName.ChevronDoubleRight` |
| `CheckDoubleUp` | `IconName.ChevronDoubleUp` |
| `ClipBoardDocument` | `IconName.ClipboardDocument` |
| `CogEightTooth` | `IconName.Cog8Tooth` |
| `CogSixTooth` | `IconName.Cog6Tooth` |
| `CoursorArrowRays` | `IconName.CursorArrowRays` |
| `CoursorArrowRipple` | `IconName.CursorArrowRipple` |
| `DocumentCheckDuplicate` | `IconName.DocumentDuplicate` |
| `ElipsisHorizontal` | `IconName.EllipsisHorizontal` |
| `ElipsisHorizontalCircle` | `IconName.EllipsisHorizontalCircle` |
| `ElipsisVertical` | `IconName.EllipsisVertical` |
| `Envelop` | `IconName.Envelope` |
| `FaceDown` | `IconName.FaceFrown` |
| `InfoCircle` | `IconName.InformationCircle` |
| `LifeBuoy` | `IconName.Lifebuoy` |
| `MagniGlass` | `IconName.MagnifyingGlass` |
| `MagniGlassCircle` | `IconName.MagnifyingGlassCircle` |
| `MagniGlassMinus` | `IconName.MagnifyingGlassMinus` |
| `MagniGlassPlus` | `IconName.MagnifyingGlassPlus` |
| `MapIn` | `IconName.MapPin` |
| `Sparks` | `IconName.Sparkles` |
| `SquareCube` | `IconName.Squares2x2` |
| `SquarePlus` | `IconName.SquaresPlus` |
| `SqureThreeStack` | `IconName.Square3Stack3d` |
| `SqureTwoStack` | `IconName.Square2Stack` |
| `ViewFinderCircle` | `IconName.ViewfinderCircle` |

## Visual changes

- Every focusable control shows a 2px outline in primary-ten when focused from the keyboard. Set `--mavi-focus-color` on a dark container to change its color.
- Buttons have new heights and label sizes: small is 32px high with 13px text, regular 40px high with 14px text, large 48px high with 16px text. Labels are semibold.
- Chip text is 13px (small), 14px (regular) and 16px (large), semibold, with no letter spacing. Badge and menu count-pill text is 12px semibold.
- Dialog and ErrorHandler buttons are no longer uppercase.
- The `LABEL_SMALL`, `LABEL_MEDIUM`, `LABEL_LARGE` and `LABEL_XL` recipes are semibold with `leading-5`, and no longer use `tracking-wide`.
- Filled buttons (Button, ButtonGroup, ButtonIcon) use darker shades with white text. Warning and accent buttons use dark text. The default filled button is dark grey (default-nine) with white text instead of light grey. Outlined and text buttons and Link take their text and border from the role's text token.
- The `Tailwind.Theme.Button` recipe values (`BUTTON_FILLED_*`, `BUTTON_OUTLINED_*`, `BUTTON_TEXT_*`) now use the role tokens instead of shade classes. The constant names are unchanged.
- Buttons accept the new tertiary, accent and highlight roles.
- Toast, Alert, Chip and Card take their colors from the role tokens: filled variants use the fill with its on color, outlined variants use the text token for text and border, and subtle variants use the tonal pair. They accept the new tertiary, accent and highlight roles. Dialog borders and dividers, Panel borders and Accordion use the role's tonal color.
- Tabs: the selected tab's text and its 2px indicator use the role's text token, and the tab bar scrolls sideways (`overflow-x-auto`) when its tabs do not fit.
- Menu count pills use the role's tonal pair, or the fill pair in `DarkMode`.
- The `Tailwind.Theme.Badge` recipe values now use the role tokens: `bg-(--theme-<role>-tonal) text-(--theme-on-<role>-tonal)`, and `bg-(--theme-<role>-fill) text-(--theme-on-<role>)` for the `*_DARK` recipes. New recipes `TERTIARY`, `ACCENT`, `HIGHLIGHT` and their `*_DARK` forms exist, and `GetBadgeCss` maps the three new roles.
- Text fields (`MaviInputString`, `MaviTextArea`, `MaviInputNumber`, `MaviInputDate`, `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete`) rest on a neutral 1px outline (default-eight) that darkens to default-ten on hover and turns 2px in the role's text color on focus. An errored field rests at 1px in `--theme-alert-text` and also widens to 2px on focus (it was always 2px). Labels and icons are default-nine at rest and take the role's text color on focus; typed text is default-nine. The `--mavi-field-*` variables follow: `--mavi-field-border` is default-eight, `--mavi-field-border-hover` default-ten, `--mavi-field-border-focus` and `--mavi-field-text-focus` the role's text token, `--mavi-field-text` default-nine.
- Text fields: helper text uses `--theme-default-text`, and the required asterisk and error text use `--theme-alert-text`. Disabled fields have a default-three outline and default-six text. Disabled and read-only fields no longer have a gray fill, and their floating label no longer draws its own outlined white box; a read-only field keeps the neutral outline without the hover change.
- `MaviMultiSelect` chips use the role's tonal pair (`--theme-<role>-tonal` with `--theme-on-<role>-tonal`).
- `MaviAutoComplete`'s search spinner sits where its end button is and uses the field's colors.

## Behavior changes

- Badge renders a button when it has a click handler, and a span otherwise. Its count is read by screen readers.
- Badge renders its hidden title text only when `Title` is set.
- Table pagination is one shared component with four named buttons (first, previous, next, last page); the buttons are disabled at the ends.
- Table sortable headers carry `aria-sort` (`none`, `ascending`, `descending`) and hold a button with the column title. The sort arrow is an up arrow that turns for descending.
- When `OnRowClick` is set, each table cell's content is a button.
- Toasts pause their auto-dismiss timer on hover and keyboard focus and resume with the remaining time. A toast's time starts only when it becomes visible (beyond `MaxVisible` it waits). The timer uses `TimeProvider` from DI when registered.
- `MaviCssGridTable` has table, row group, row, column header and cell roles, and scrolls sideways inside a focusable region labeled by `Title` (default "Table"). Row dividers are now cell borders.
- `MaviInputNumber`: a non-nullable number shows `0` when its value is 0 (the old components showed an empty field). A nullable number shows an empty field for `null`.
- `MaviInputNumber`: a value outside `Min`/`Max` fails validation when committed, for every type (`MaviInputInteger` and `MaviInputIntegerNullable` didn't check), and a model property's `[Range]` supplies the bounds `Min` and `Max` leave unset, for every type (`MaviInputInteger` and `MaviInputIntegerNullable` read only whole-number limits).
- `MaviInputNumber`: `short` and `long` fields use the native number input whenever there's no `FormatMask`, like `int` (they switched to a text input when not focused).
- `MaviInputNumber`: `float` and `double` accept scientific notation such as `1.5e3` only with `AllowScientificNotation` (they always accepted it); `decimal` accepts it with `AllowScientificNotation` too.
- `MaviInputNumber`: without `AllowScientificNotation`, a very small or very large `float` or `double` shows every digit (`0.00001`, not `1E-05`), so the shown text commits as it is.
- `MaviInputNumber`: text that fails validation when committed (out of range or not a number) stays in the field with its error after blur, and the model keeps its last valid value. The text and error go when a valid value is committed, when `Value` changes from outside, or when `ClearError()` is called. Call `ClearError()` after resetting a field to the value it already had, because the field can't tell that apart from no change.
- `MaviInputDate`: a field that accepts typed text (not disabled or read-only) shows `Format: dd.MM.yyyy` as helper text when `HelperText` is empty. The pattern is `DisplayFormat`, else the formatting culture's short date pattern (the short date and time pattern for `DateInputType.DateTime`, and so on). It sets `aria-describedby`; give the field a `HelperText` to replace it.
- `MaviInputDate`: parsing and display use one culture, `FormatCulture ?? CultureInfo.CurrentCulture`, and the calendar popup gets the same culture (it used the UI culture). The culture's own short format is tried first, so `11/12/2026` is 11 December in en-GB and 12 November in en-US.
- `MaviInputDate`: text that is not a date stays in the field with its error after blur, and the model keeps its last valid value (a `DateTime?` field used to empty itself and clear the browser text). The text and error go when a valid date is committed, when `Value` changes from outside, or when `ClearError()` is called. Call `ClearError()` after resetting a field to the value it already had.
- `MaviInputDate`: `Min`, `Max` and `DateInputType` are no longer overwritten from `[Range]` and `[DataType]` attributes; the attributes supply them only when the parameters are unset (a `DateInputType` left at `Date` takes the `[DataType]` value).
- Text fields render their own error text: the field's validation messages (DataAnnotations, `SetError`, and text the field rejected) show below it with an error icon in `--theme-alert-text`, in place of the helper text, in `<div id="{Id}-error">`. Remove a separate `<ValidationMessage>` for these fields, or set `ShowErrorText="false"` to keep rendering your own; the field still shows its error colors and sets `aria-invalid="true"`.
- Text fields set `aria-describedby` only to what they render, `{Id}-helper` or `{Id}-error`, and leave it out when they render neither (it was `""`, or pointed at helper text hidden by `DisplayHelperText="false"`). The label has `id="{Id}-label"`.
- Clicking a field's end icon swaps `EndIcon` and `EndIconAlternative` as the field's own state: the parameters keep the values the app set, so a parent re-render no longer undoes the swap. `MaviInputString`'s `TogglePasswordOnClick` works the same way.
- The label, outline and icons that aren't buttons let the pointer through to the control, which fills the field's box, so hovering anywhere on a text field reaches it. The `MaviDropdown` and `MaviMultiSelect` arrow has no click handler of its own; a click on it lands on the field and opens the list. The `MaviMultiSelect` trigger now fills the field's box at every size, with or without chips (it was only as tall as its content).
- The text fields no longer write their own parameters from model attributes. `Label` (from `[Display]`, `[DisplayName]` or the property name), `Required` (`[Required]`), `MaxLength` (`[MaxLength]` or `[StringLength]`), `MaviInputString`'s `StringInputType` (`[DataType]`) and the enum `Items` of `MaviDropdown` and `MaviMultiSelect` keep the values the app set; the field uses the attribute while the parameter is unset. What the field shows is unchanged, and it now survives a parent render that passes the parameter again (an explicit `Required="false"` no longer removes the `[Required]` asterisk after a re-render). Code that read the inferred value back through `@ref` gets the app's value instead.
