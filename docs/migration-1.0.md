# Migrating to 1.0

## App setup

- Load the Inter font. `--font-ui` is now Inter; Lato is no longer used.

## Removed and merged components

## Renamed and changed parameters

- `MaviSlider`: `Size` is now `ElementSize` and `Color` is now `ThemeColorScheme`. `SliderValueChanged` is removed; use `@bind-Value` or `ValueChanged`.
- `MaviSlider` has a new `Label` (rendered as a label for the range input) and `ValueText` (a `Func<double, string>` that sets `aria-valuetext`). Unmatched attributes are passed to the range input.

## Visual changes

- Every focusable control shows a 2px outline in primary-ten when focused from the keyboard. Set `--mavi-focus-color` on a dark container to change its color.
- Buttons have new heights and label sizes: small is 32px high with 13px text, regular 40px high with 14px text, large 48px high with 16px text. Labels are semibold.
- Chip text is 13px (small), 14px (regular) and 16px (large), semibold, with no letter spacing. Badge and menu count-pill text is 12px semibold.
- Dialog and ErrorHandler buttons are no longer uppercase.
- The `LABEL_SMALL`, `LABEL_MEDIUM`, `LABEL_LARGE` and `LABEL_XL` recipes are semibold with `leading-5`, and no longer use `tracking-wide`.

## Behavior changes

- Badge renders a button when it has a click handler, and a span otherwise. Its count is read by screen readers.
- Table pagination is one shared component with four named buttons (first, previous, next, last page); the buttons are disabled at the ends.
- Table sortable headers carry `aria-sort` (`none`, `ascending`, `descending`) and hold a button with the column title. The sort arrow is an up arrow that turns for descending.
- When `OnRowClick` is set, each table cell's content is a button.
- Toasts pause their auto-dismiss timer on hover and keyboard focus and resume with the remaining time. A toast's time starts only when it becomes visible (beyond `MaxVisible` it waits). The timer uses `TimeProvider` from DI when registered.
- `MaviCssGridTable` has table, row group, row, column header and cell roles, and scrolls sideways inside a focusable region labeled by `Title` (default "Table"). Row dividers are now cell borders.
