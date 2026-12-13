# UX Audit Fixes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix the shared causes behind 44 of the UX audit's 68 findings (all 21 high): focus, color contrast, keyboard patterns, field errors and markup, native elements, a smaller API, readable labels, and four standalone problems.

**Architecture:**
- **CSS base layer.** It carries one global focus outline, the reduced-motion block and the dialog scroll lock.
- **Theme tokens.** Six tokens per role live in the theme file, and an internal `ThemeRoleClasses` table hands components literal Tailwind classes for them.
- **Shared widget pieces.** These take the logic that each widget copies today:
  - `MaviFieldShell`
  - `ListboxNavigator`
  - `CalendarKeyboard`
  - a shared menu component
  - `MaviTablePagination`
- **Merges.** Inputs, icons, spinners, Toggle and RadioButton merge into fewer components.

**Tech Stack:** .NET 10 Razor class libraries, Tailwind CSS 4, bUnit 2 / xUnit v3 / AwesomeAssertions, and `Microsoft.Extensions.TimeProvider.Testing` (added in Task 6).

**Spec:** `docs/superpowers/specs/2026-12-11-ux-audit-fixes-design.md`. Section numbers below (§1–§8) refer to it.

## Global Constraints

- **Branch.** Work on `feature/136-ux-audit-fixes`.
  - Tasks don't commit. The controller makes one local commit at the end of each phase.
  - Nothing is pushed.
- **Commits.**
  - The subject is `#136 <imperative summary>`, and the message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  - Never write GitVersion's semver bump token in a commit message.
  - Stage explicit paths, never `git add -A`.
- **Encoding.**
  - `.cs`, `.razor` and `.css` files are UTF-8 with BOM and LF line endings, new files included.
  - Markdown is LF without a BOM.
  - Check with `git diff --numstat` before each phase commit.
- **Test command:** `dotnet test --project tests/Maviray.Blazor.Components.Material.Tests/Maviray.Blazor.Components.Material.Tests.csproj`, optionally followed by `-- --filter-class "*<Class>"`. The full suite must pass at the end of every task. It has 1,030 tests at the start.
- **Test-driven development.** Write each test first and watch it fail for the expected reason.
- **Code conventions.**
  - One type per file, and no `partial`.
  - Tailwind utilities first.
  - No raw hex values or stock Tailwind colors in components; hex values appear only in `maviray.material.theme.css`.
  - Every class string is written out literally in source, never built by interpolation, so that Tailwind generates it.
- **Namespaces.** A new file takes the namespace of its folder's neighbors. Don't move namespaces; that is Phase 3 Project 4.
- **No compatibility shims.** No `[Obsolete]` members and no compatibility shims: removed is removed.
- **Migration guide.** Every visible or API change gets a line in `docs/migration-1.0.md`, created in Task 1, under the matching heading.
- **Samples.** Every changed or removed component gets its sample page updated, and its entry in the sample's navigation menu if the page is renamed or removed.
- **Untouched files.** Don't touch `README.md` or `CHANGELOG.md`.
- **Built CSS.** `wwwroot/css/maviray.material.min.css` is rebuilt by every build and committed with each phase.

## Review Focus

1. **A list changes while it is open.** When a parent re-renders an open Dropdown with fewer items, the active option must clamp, not throw. Pinned in Task 15 (`ItemsShrinkWhileOpen_ClampsActiveOption`).
2. **Disabled and read-only widgets ignore keys.** Comboboxes, the date picker, tabs and the switch must ignore keys in these states. Pinned in Tasks 15, 18, 20 and 23 (`Disabled_IgnoresKeys`).
3. **Several instances on one page.** Option, error, panel and title ids must not collide. Pinned in Task 15 (`TwoDropdowns_HaveDistinctOptionIds`) and Task 14 (`TwoFields_HaveDistinctErrorIds`).
4. **A toast closed or disposed while its timer is paused.** It must not throw, and it must not call `OnClose` after disposal. Pinned in Task 6 (`Dispose_WhilePaused_DoesNotCallOnClose`).
5. **A dialog hidden before its first render, or cancelled while busy.** It must not call `showModal`, and it must stay open while busy. Pinned in Task 21 (`HideBeforeFirstRender_DoesNotCallShowModal`, `Cancel_WhileBusy_StaysOpen`).

## Shared test helpers

Tasks 1 and 8 create these. Later tasks use them.

- `TestUtilities/LibraryStylesheet.cs` (Task 1):
  - `static string Minified()` reads the built `maviray.material.min.css` copied to the test output.
  - `static string Theme()` reads `maviray.material.theme.css`.
  - `static string ClassSelector(string className)` returns `"."` plus the class name escaped the way Tailwind escapes it. It backslash-escapes `: ( ) [ ] / . % # , = '`.
- `TestUtilities/ContrastRatio.cs` (Task 8): `static double Between(string hexA, string hexB)`, using the WCAG 2 relative-luminance formula.
- `TestUtilities/ThemeVariables.cs` (Task 8): `static string ResolveHex(string variableName)` follows `var()` chains in the theme file down to a hex value.
- `TestUtilities/RoleShadeGuard.cs` (Task 9): `static void ShouldUseRoleTokensOnly(string markup)`. It fails when the markup contains `--theme-(primary|secondary|tertiary|accent|highlight|success|info|warning|alert)-(one|two|three|four|five|six|seven|eight|nine|ten)`.

---

## Phase 2: Quick wins

### Task 1: Focus outline, reduced motion, stylesheet tests and migration guide (S1, B1, S2)

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/wwwroot/css/maviray.material.index.css` (base layer)
- Modify: `src/Maviray.Blazor.Components.Material/Constants/Tailwind.cs`:
  - In `BUTTON_BASE` and every `Button` and `NavLink` recipe, remove `outline-none` and every `focus:ring-*` that has no ring width.
  - Add `motion-reduce:transition-none` to every recipe that has `transition`.
- Modify: every component that puts `outline-none` or `focus:outline-none` on a focusable element that isn't a text-field input. Find them with `grep -rn "outline-none" src/Maviray.Blazor.Components.Material/Components`. Text-field inputs keep theirs (§1).
- Modify: `Components/NavBars/TopNavBar.razor` (dark variant) and `Components/Menus/MaviMenuVertical.razor` (`DarkMode`). Add `[--mavi-focus-color:var(--theme-light-one)]` to the root.
- Modify: `tests/Maviray.Blazor.Components.Material.Tests/Maviray.Blazor.Components.Material.Tests.csproj`. Add `<None Include=…>` links that copy `maviray.material.theme.css` and `maviray.material.min.css` to `Assets/` in the output (`CopyToOutputDirectory="PreserveNewest"`).
- Create: `tests/…/TestUtilities/LibraryStylesheet.cs`
- Create: `tests/…/Theme/StylesheetTests.cs`
- Create: `tests/…/Theme/FocusIndicatorTests.cs`
- Create: `docs/migration-1.0.md`, with the headings `# Migrating to 1.0`, `## App setup`, `## Removed and merged components`, `## Renamed and changed parameters`, `## Visual changes` and `## Behavior changes`.

**Interfaces:**
- Produces: `LibraryStylesheet` (see Shared test helpers).
- Produces: the CSS variable `--mavi-focus-color`.
- Produces: the attribute `data-mavi-motion="essential"`, which exempts an element from the reduced-motion block. Task 25 uses it.

- [ ] **Step 1: Write the failing tests**

```csharp
// StylesheetTests
[Fact] public void FocusVisible_DrawsTwoPixelOutline()
{
    var css = LibraryStylesheet.Minified();
    css.Should().Contain(":focus-visible");
    css.Should().Contain("outline:2px solid var(--mavi-focus-color,var(--theme-primary-ten))");
    css.Should().Contain("outline-offset:2px");
}
[Fact] public void ReducedMotion_StopsNonEssentialAnimation()
{
    var css = LibraryStylesheet.Minified();
    css.Should().Contain("prefers-reduced-motion:reduce");
    css.Should().Contain("[data-mavi-motion=essential]");
}
// FocusIndicatorTests: theory over a filled, outlined and text MaviButton, MaviButtonIcon,
// MaviLink, a clickable MaviChip and MaviTab. The focusable element's classes contain
// neither "outline-none" nor "focus:outline-none".
[Theory, MemberData(nameof(FocusableControls))]
public void Controls_DoNotSuppressFocusOutline(string name, Func<BunitContext, IElement> renderFocusable) { … }
[Fact] public void DarkMenu_SetsLightFocusColor()
    // MaviMenuVertical with DarkMode=true: the root's classes contain "[--mavi-focus-color:var(--theme-light-one)]".
```

- [ ] **Step 2: Run the tests and watch them fail.** Run `-- --filter-class "*StylesheetTests"` and `"*FocusIndicatorTests"`. Expected: FAIL, because the rules are missing and the classes contain `outline-none`.

- [ ] **Step 3: Implement.**
  - Add the base-layer rules to `maviray.material.index.css`:
    - `:focus-visible { outline: 2px solid var(--mavi-focus-color, var(--theme-primary-ten)); outline-offset: 2px; }`
    - `@media (prefers-reduced-motion: reduce)`, applied to `*:not([data-mavi-motion="essential"])` and its `::before` and `::after`: `animation-duration: 0.01ms !important; animation-iteration-count: 1 !important; transition-duration: 0.01ms !important; scroll-behavior: auto !important`.
  - Make the recipe and component edits listed in Files.

- [ ] **Step 4: Run the tests and see them pass.** Then run the full suite. Expected: PASS. A test that asserted `outline-none` on a button is updated to the new rule, not deleted.

- [ ] **Step 5: Add to the migration guide.** Under Visual changes: "Every focusable control shows a 2px outline in primary-ten when focused from the keyboard. Set `--mavi-focus-color` on a dark container to change its color."

### Task 2: Readable labels (B16, D15)

**Files:**
- Modify: `wwwroot/css/maviray.material.theme.css`: `--font-ui: "Inter", system-ui, -apple-system, "Segoe UI", sans-serif;`
- Modify: `Constants/Tailwind.cs`:
  - `LABEL_SMALL`, `LABEL_MEDIUM`, `LABEL_LARGE` and `LABEL_XL`: `font-medium` becomes `font-semibold`, `leading-none` becomes `leading-5`, and `tracking-wide` goes.
  - `BUTTON_SMALL = "h-8 px-3 gap-1.5"`, `BUTTON_REGULAR = "h-10 px-4 gap-2"`, `BUTTON_LARGE = "h-12 px-6 gap-2"`.
  - The `Badge` recipes: `px-2 py-0.5 text-xs font-semibold leading-4`, without `tracking-wide`. Their colors are Task 10's.
- Modify: `Components/Inputs/MaviButton.razor` (`GetButtonSizeClass`):
  - Small: `BUTTON_SMALL` plus `"text-[13px] font-semibold leading-5 font-ui"`.
  - Regular: `BUTTON_REGULAR` plus `LABEL_LARGE`.
  - Large: `BUTTON_LARGE` plus `"text-base font-semibold leading-6 font-ui"`.
- Modify: `Components/Inputs/MaviButtonGroup.razor`, with the same size mapping.
- Modify: `Components/DataDisplay/MaviChip.razor`:
  - Small `h-6 px-2 text-[13px]`, Regular `h-8 px-3 text-sm`, Large `h-10 px-4 text-base`.
  - All sizes `font-semibold`, without `tracking-wide`.
- Modify: `Components/Menus/MaviMenuVertical.razor` (`GetBadgeCss`): every size is `text-xs font-semibold`, without `tracking-wide`.
- Modify: `Components/Feedback/MaviDialog.razor` and `Components/ErrorHandlers/MaviErrorHandler.razor`: remove `TextTransform="TextTransform.UpperCase"`.
- Create: `tests/…/Components/ReadableLabelTests.cs`
- Modify: `tests/…/Theme/StylesheetTests.cs`

- [ ] **Step 1: Write the failing tests**

```csharp
[Theory]
[InlineData(ElementSize.Small, "h-8", "text-[13px]")]
[InlineData(ElementSize.Regular, "h-10", "text-sm")]
[InlineData(ElementSize.Large, "h-12", "text-base")]
public void Button_SizeSetsHeightAndLabel(ElementSize size, string height, string text)
    // MaviButton with Title "Save": classes contain height, text and "font-semibold".
// ButtonGroup_SizeMatchesButton: the same theory on a MaviButtonGroup's buttons.
// Chip_LabelSizes: Small "text-[13px]", Regular "text-sm", Large "text-base", each "font-semibold", none "tracking-wide".
// MenuCountPill_IsTwelvePixelSemibold: the pill has "text-xs" and "font-semibold", and no "tracking-wide".
[Fact] public void LabelRecipes_AreSemibold()
    // Each LABEL_* contains "font-semibold" and "leading-5", and contains neither "font-medium" nor "tracking-wide".
[Fact] public void BadgeRecipes_AreTwelvePixelSemibold()   // Tailwind.Theme.Badge.PRIMARY contains "text-xs font-semibold"
[Fact] public void DialogButtons_KeepTheirCase()
    // Display("Title") with confirm and cancel buttons: no button has "uppercase".
[Fact] public void ErrorHandlerButton_KeepsItsCase()
// StylesheetTests
[Fact] public void FontUi_IsInter() => LibraryStylesheet.Theme().Should().Contain("--font-ui: \"Inter\"");
```

- [ ] **Step 2: Run the tests and watch them fail.** Run `"*ReadableLabelTests"` and `"*StylesheetTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the edits listed in Files.
- [ ] **Step 4: Run the tests and see them pass.** Then run the full suite. Expected: PASS.
- [ ] **Step 5: Add to the migration guide.**
  - Under App setup: "Load the Inter font. `--font-ui` is now Inter; Lato is no longer used."
  - Under Visual changes:
    - The new button heights and label sizes.
    - Chip, badge and count-pill text sizes.
    - Dialog and ErrorHandler buttons are no longer uppercase.
    - The new `LABEL_*` values.

### Task 3: Badge as a button or a span (D5)

**Files:**
- Modify: `Components/DataDisplay/MaviBadge.razor`
- Create: `tests/…/Components/DataDisplay/MaviBadgeTests.cs`

**Interfaces:**
- The parameters stay `Icon`, `Text`, `ElementSize`, `OnClick` and the inherited `Title`.
- The root is a `<button type="button">` when `OnClick.HasDelegate`, and a `<span>` otherwise.
- The children, in order:
  - `<span class="sr-only">@Title</span>`;
  - the icon with `aria-hidden="true"`;
  - the count pill `<span>@Text</span>` with `min-w-5 h-5 px-1.5 rounded-full text-xs font-semibold leading-5`. Its colors stay as they are today; Task 10 moves them to the role tokens.

- [ ] **Step 1: Write the failing tests:**
  - `Badge_WithClickHandler_IsButton`: `Find("button[type=button]")`, and a click invokes `OnClick`.
  - `Badge_WithoutClickHandler_IsSpan`: no `button`, and the root is a `span`.
  - `Badge_NameIncludesCount`: with Title "Notifications" and Text "3", the root's whitespace-normalized `TextContent` is `"Notifications 3"`, and no element contains "3" inside `[aria-hidden=true]`.
  - `BadgeCount_IsTwelvePixelPill`: the pill's classes contain `text-xs`, `font-semibold`, `min-w-5`, `h-5` and `rounded-full`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviBadgeTests"`. Expected: FAIL, because the root is a `div`.
- [ ] **Step 3: Implement** the markup described in Interfaces.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Behavior changes: "Badge renders a button when it has a click handler, and a span otherwise. Its count is read by screen readers."

### Task 4: Table pagination, sort headers and CssGridTable roles (D1, D2, D3)

**Files:**
- Create: `Components/Tables/MaviTablePagination.razor`. Both tables use it. Its parameters: `int CurrentPage`, `int PageCount`, `EventCallback<int> PageChanged`.
- Modify: `Components/Tables/MaviInMemoryTable.razor`, `MaviInMemoryTableBase.cs` and `MaviCssGridTable.razor`
- Modify: `tests/…/Components/Tables/MaviInMemoryTableTests.cs`
- Create: `tests/…/Components/Tables/MaviCssGridTableTests.cs`

**Interfaces:**
- **Pagination.** `<nav aria-label="Pagination">` with four `<button type="button">` elements: "First page", "Previous page", "Next page" and "Last page" (as `aria-label`, with a visible icon). The first two are `disabled` on page 1, and the last two on the last page.
- **Sort headers.**
  - A sortable header has `aria-sort` set to `none`, `ascending` or `descending`, and contains a `<button type="button">` with the column title.
  - Headers that can't be sorted have no `aria-sort`.
  - The sort arrow is one up-arrow SVG. For descending it gets `rotate-180`.
- **Clickable cells.** When a row click handler is set, each cell's content is a `<button type="button">` with `w-full text-left`.
- **CssGridTable roles.** `role="table"` on the grid, `role="rowgroup"` on the header and body, `role="row"`, `role="columnheader"` and `role="cell"`.
- **CssGridTable wrapper.** `<div role="region" aria-label="@(Title ?? "Table")" tabindex="0" class="overflow-x-auto">`.

- [ ] **Step 1: Write the failing tests:**
  - `Pagination_IsNamedButtons`: the labels of `nav[aria-label=Pagination] button[type=button]` equal `["First page", "Previous page", "Next page", "Last page"]`, for both tables.
  - `Pagination_DisabledAtEnds`: page 1 disables first and previous. After clicking "Last page", next and last are disabled.
  - `SortableHeader_HasAriaSort`: the header starts at `"none"`. Clicking its button gives `"ascending"`, and clicking again gives `"descending"`.
  - `AscendingArrow_PointsUp`: the ascending arrow has no `rotate-180`, and the descending arrow has it.
  - `UnsortableHeader_HasNoAriaSort`.
  - `RowClick_RendersButtonCells`: with a row click handler, `[role=cell] button[type=button]` exists, and a click raises the row click.
  - `GridTable_HasTableRoles`: one `[role=table]`, two `[role=rowgroup]`, one `[role=columnheader]` per column, and `[role=cell]` in every row.
  - `GridTable_ScrollsInARegion`: the wrapper is `[role=region][tabindex='0'][aria-label]` with `overflow-x-auto`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviInMemoryTableTests"` and `"*MaviCssGridTableTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** `MaviTablePagination` and the markup changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Behavior changes: the table pagination, sort header and CssGridTable semantics.

### Task 5: Slider name and aligned parameters (B4, B15 for Slider)

**Files:**
- Modify: `Components/Inputs/MaviSlider.razor` and `MaviSlider.razor.css`, if it targets the old size classes
- Modify: `samples/…Client/Pages/Inputs/PageMaviSlider.razor`
- Create: `tests/…/Components/Inputs/MaviSliderTests.cs`

**Interfaces:**
- **Renamed:** `Size` becomes `ElementSize ElementSize`, and `Color` becomes `ThemeColorScheme ThemeColorScheme`. The defaults stay Regular and Primary.
- **Removed:** `SliderValueChanged`.
- **Added:**
  - `string? Label`, rendered as `<label for="@Id">`.
  - `[Parameter(CaptureUnmatchedValues = true)] IReadOnlyDictionary<string, object>? AdditionalAttributes`, splatted on the `<input type="range">`.
  - `Func<double, string>? ValueText`, which sets `aria-valuetext` when given.

- [ ] **Step 1: Write the failing tests:**
  - `Label_NamesTheInput`: `label[for=<Id>]` has the text "Volume", and `input#<Id>` has `type="range"`.
  - `UnmatchedAttributes_ReachTheInput`: `aria-describedby="hint"` and `data-test="x"` appear on the input.
  - `ValueText_SetsAriaValueText`: with `ValueText = v => $"{v} %"` and Value 40, the input has `aria-valuetext="40 %"`.
  - `UsesElementSizeAndThemeColorScheme`: it renders with `ElementSize.Large` and `ThemeColorScheme.Success`.
  - `HasNoSliderValueChanged`: `typeof(MaviSlider).GetProperty("SliderValueChanged").Should().BeNull()`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviSliderTests"`. Expected: a compile failure, then FAIL.
- [ ] **Step 3: Implement,** and update the sample page.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Renamed and changed parameters: Slider's `Size`, `Color` and `SliderValueChanged`, and the new `Label` and `ValueText`.

### Task 6: Toast timers that pause and start when shown (O3)

**Files:**
- Modify: `Directory.Packages.props`. Add `Microsoft.Extensions.TimeProvider.Testing`, pinned to the newest 10.x on nuget.org.
- Modify: the test csproj, adding a reference to that package.
- Modify: `Components/Feedback/MaviToastr.razor` and `MaviToastr.razor.css`, if the progress bar animation lives there
- Modify: `tests/…/Components/Feedback/MaviToastrTests.cs`

**Interfaces:**
- **Time source.** The component resolves `TimeProvider` from `IServiceProvider.GetService<TimeProvider>() ?? TimeProvider.System`.
- **Per-toast state.** Each scheduled toast keeps its own `CancellationTokenSource`, its remaining `TimeSpan` and the `DateTimeOffset` its current run started. Waiting uses `Task.Delay(remaining, timeProvider, cts.Token)`.
- **Pausing.**
  - Each toast element carries `data-toast-id="@toast.Id"`.
  - `@onmouseenter` and `@onfocusin` pause the toast. `@onmouseleave` and `@onfocusout` resume it.
  - While a toast is paused, its progress bar has `[animation-play-state:paused]`.
- **Visibility.** Only the visible toasts (the first `MaxVisible` after ordering) are scheduled.
- **Disposal.** Disposing cancels every toast's CTS. After disposal, no `OnClose` is called.

- [ ] **Step 1: Write the failing tests.** Each uses a `FakeTimeProvider` registered as `TimeProvider` and 5-second toasts.
  - `Toast_ClosesAfterItsDuration`: `Advance(5s)` calls `OnClose("t1")`.
  - `Hover_PausesTimer`: advance 3s, then `onmouseenter`, then advance 10s: `OnClose` isn't called. Then `onmouseleave`, then advance 2s: `OnClose` is called.
  - `FocusInside_PausesTimer`: the same, with `onfocusin` and `onfocusout`.
  - `PausedToast_PausesProgressBar`: the progress element's classes contain `[animation-play-state:paused]` after `onmouseenter`.
  - `HiddenToast_StartsTimerWhenShown`: `MaxVisible = 1` with two toasts. After 5s only the first closes. The test re-renders with the second toast alone, advances 4s (not closed), then 1s (closed).
  - `Dispose_WhilePaused_DoesNotCallOnClose`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviToastrTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the scheduling described in Interfaces.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Behavior changes: toasts pause on hover and focus, and a toast's time starts only when it becomes visible.

### Task 7: Editor inserts by keyboard and screen reader (D6)

**Files:**
- Modify: the WYSIWYG toolbar and dialogs under `Components/Editors/Wysiwyg/`: the image file input, the table-size picker and the link dialog.
- Modify or create: tests under `tests/…/Components/Editors/Wysiwyg/`, in a new `WysiwygInsertAccessibilityTests.cs`.

**Interfaces:**
- **Image input.** `<input type="file" class="sr-only" aria-label="Insert image">`, without `display:none` or `hidden`.
- **Table picker.** Each cell is `<button type="button" aria-label="{rows} × {columns} table">`, using U+00D7.
- **Link dialog.** Each field's `<input id>` has a matching `<label for>`.

- [ ] **Step 1: Write the failing tests:**
  - `ImageInput_IsVisuallyHiddenNotRemoved`
  - `TablePickerCells_AreNamedButtons`: after opening the picker, `button[aria-label='3 × 4 table']` exists, and clicking it inserts a 3-by-4 table through the same path as today.
  - `LinkFields_HaveLabels`: every `input` in the open link dialog has `label[for=<its id>]`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*WysiwygInsertAccessibilityTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes described in Interfaces.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Nothing; there is no visible or API change.

### Phase 2 gate

- [ ] Run the full suite: PASS.
- [ ] Run `git status`, check the current branch, then `git diff --numstat` (for a BOM or line-ending rewrite).
- [ ] Stage the changed paths explicitly, including `min.css`, and commit:
  `#136 Show focus, honor reduced motion, enlarge labels, fix badge, table, slider, toast and editor semantics`

---

## Phase 3: Foundations

### Task 8: Role tokens, contrast test, new roles and the role-class table (S3, S4)

**Files:**
- Modify: `wwwroot/css/maviray.material.theme.css`. Add the 72 tokens of §2, six per role, written as `var(--theme-<role>-<shade>)` except `#7A4F00` and `#8A3A00`.
- Modify: `src/Maviray.Blazor.Components.Core/Enums/ThemeColorScheme.cs`. Append `Tertiary`, `Accent` and `Highlight`.
- Create: `src/Maviray.Blazor.Components.Material/Constants/ThemeRoleClasses.cs` (internal static)
- Create: `src/Maviray.Blazor.Components.Material/Constants/ThemeRoleClassSet.cs` (internal sealed record)
- Modify: `src/Maviray.Blazor.Components.Material/Extensions/EnumExtensions.cs`, whose scheme switch gets the new roles.
- Create: `tests/…/TestUtilities/ContrastRatio.cs` and `ThemeVariables.cs`
- Create: `tests/…/Theme/ThemeContrastTests.cs` and `ThemeRoleClassesTests.cs`
- Modify: `tests/…/Theme/StylesheetTests.cs`

**Interfaces:**
- Produces: `internal static ThemeRoleClassSet ThemeRoleClasses.For(ThemeColorScheme scheme)`.
- Produces: `ThemeRoleClassSet` with string properties. Each is the literal class for that role; the values below are for primary.

| Property | Value |
|---|---|
| `RoleName` | `primary` |
| `Fill` | `bg-(--theme-primary-fill)` |
| `FillHover` | `hover:bg-(--theme-primary-fill-hover)` |
| `OnFill` | `text-(--theme-on-primary)` |
| `Text` | `text-(--theme-primary-text)` |
| `Border` | `border-(--theme-primary-text)` |
| `Tonal` | `bg-(--theme-primary-tonal)` |
| `TonalHover` | `hover:bg-(--theme-primary-tonal)` |
| `OnTonal` | `text-(--theme-on-primary-tonal)` |

  - A later task that needs another literal form adds a property here, filled for all twelve roles, with a row in `ThemeRoleClassesTests`. Examples: `PeerCheckedFill`, `Stroke`, `DecorationText`.
- The role names are the lower-case enum names: `Alert` → `alert`, `Default` → `default`, and so on.

- [ ] **Step 1: Write the failing tests:**
  - `ContrastRatio_MatchesWcagExamples`: `Between("#000000", "#FFFFFF")` is 21, and `Between("#767676", "#FFFFFF")` is 4.54 ± 0.01.
  - `FillAndOn_MeetTextContrast` (theory over the 12 roles): on vs fill ≥ 4.5, and on vs fill-hover ≥ 4.5.
  - `RoleText_MeetsTextContrastOnWhite` (theory): ≥ 4.5.
  - `OnTonal_MeetsTextContrast` (theory): ≥ 4.5.
  - `FieldBorder_MeetsNonTextContrast`: default-eight vs white ≥ 3.
  - `FocusColors_MeetNonTextContrast`: primary-ten vs white ≥ 3, and light-one vs dark-eight ≥ 3.
  - `ThemeColorScheme_AppendsThreeRoles`: there are 12 values. `(int)Light == 8`, `(int)Tertiary == 9`, `(int)Accent == 10`, `(int)Highlight == 11`.
  - `EveryScheme_HasItsRoleClasses` (theory over all `ThemeColorScheme` values): each property equals its expected literal for that role name.
  - `RoleClasses_AreGenerated` (in `StylesheetTests`): for every scheme and every property except `RoleName`, `LibraryStylesheet.Minified()` contains `LibraryStylesheet.ClassSelector(value)`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*ThemeContrastTests"`, `"*ThemeRoleClassesTests"` and `"*StylesheetTests"`. Expected: a compile failure, then FAIL.
- [ ] **Step 3: Implement** the tokens, the enum values, `ThemeRoleClasses` (a switch with literal strings) and the `EnumExtensions` arms.
- [ ] **Step 4: Run them and see them pass,** then run the full suite. Expected: PASS. Every other `ThemeColorScheme` switch still compiles; the new values reach their default arm until Tasks 9, 10, 23 and 24.
- [ ] **Step 5: Add to the migration guide.** Under App setup: the six token names per role, which apps can use. Under Renamed and changed parameters: the three new `ThemeColorScheme` values.

### Task 9: Buttons on role tokens (B5)

**Files:**
- Modify: `Constants/Tailwind.cs`. Each `BUTTON_FILLED_*`, `BUTTON_OUTLINED_*` and `BUTTON_TEXT_*` recipe uses its role's token classes (§2 mapping rules) instead of shade classes, `text-white` or `text-neutral-900`.
- Modify: `Components/Inputs/MaviButton.razor`, `MaviButtonGroup.razor`, `MaviButtonIcon.razor` and `MaviLink.razor`. Their color comes from `ThemeRoleClasses.For(ThemeColorScheme)` plus the variant rule, not from per-scheme switches.
- Create: `tests/…/TestUtilities/RoleShadeGuard.cs`
- Create: `tests/…/Components/Inputs/ButtonColorTests.cs`

- [ ] **Step 1: Write the failing tests.** Each runs as a theory over all 12 schemes.
  - `FilledButton_UsesFillAndOn`: the classes contain `set.Fill`, `set.FillHover` and `set.OnFill`.
  - `OutlinedButton_UsesRoleText`: they contain `set.Text`, `set.Border` and `set.TonalHover`.
  - `TextButton_UsesRoleText`: they contain `set.Text` and `set.TonalHover`.
  - `ButtonGroup_UsesRoleClasses`, `ButtonIcon_UsesRoleClasses` and `Link_UsesRoleText`.
  - `ButtonFamily_UsesRoleTokensOnly`: `RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup)` for each component, variant and scheme.
  - `ButtonRecipes_UseRoleTokens`: `Tailwind.Theme.Button.BUTTON_FILLED_PRIMARY` contains `"bg-(--theme-primary-fill)"` and `"text-(--theme-on-primary)"`, and `BUTTON_FILLED_WARNING` contains `"text-(--theme-on-warning)"`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*ButtonColorTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the recipe and component changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Visual changes: filled buttons use darker shades with white text; warning and accent use dark text; the default filled button is dark grey; the `Button` recipe values change.

### Task 10: Feedback, surfaces, tabs and menu counts on role tokens (O2, D4, N5)

**Files:**
- Modify: `Components/Feedback/MaviToastr.razor`, `MaviAlert.razor` and `MaviDialog.razor`
- Modify: `Components/DataDisplay/MaviChip.razor` and `MaviBadge.razor` (the pill uses `set.Fill` and `set.OnFill`)
- Modify: `Components/Surfaces/MaviCard.razor`, `MaviAccordion.razor`, `MaviAccordionItem.razor` and `MaviPanel.razor`
- Modify: `Components/Tabs/MaviTab.razor` and `MaviTabNavBar.razor`. The selected text and indicator use `set.Text` and `set.Border` or an indicator background; the bar has `overflow-x-auto`.
- Modify: `Components/Menus/MaviMenuVertical.razor`. Its count pills use `set.Tonal` and `set.OnTonal`, or `set.Fill` and `set.OnFill` in `DarkMode`.
- Modify: `Constants/Tailwind.cs`. The `Badge` recipes use `bg-(--theme-X-tonal) text-(--theme-on-X-tonal)`; the `*_DARK` recipes use `bg-(--theme-X-fill) text-(--theme-on-X)`.
- Create: `tests/…/Components/RoleColorTests.cs`

- [ ] **Step 1: Write the failing tests.** Each runs as a theory over all 12 schemes, plus variants where the component has them.
  - `Toast_Filled_UsesFillAndOn` and `Toast_Outlined_UsesRoleText`
  - `Alert_Filled_UsesFillAndOn` and `Alert_Outlined_UsesRoleText`
  - `Chip_Filled_UsesFillAndOn` and `Chip_Outlined_UsesRoleText`
  - `BadgePill_UsesFillAndOn`
  - `SelectedTab_UsesRoleText` and `TabBar_Scrolls` (`overflow-x-auto`)
  - `MenuCountPill_UsesTonalPair` and `DarkMenuCountPill_UsesFillPair`
  - `BadgeRecipes_UseTonalAndFillPairs`
  - `Components_UseRoleTokensOnly`: `RoleShadeGuard` over the rendered markup of every component this task lists, for every scheme.
- [ ] **Step 2: Run them and watch them fail.** Run `"*RoleColorTests"`. Expected: FAIL.
- [ ] **Step 3: Implement.** Apply the §2 mapping rules component by component.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Visual changes: toast, alert, chip, card, badge, tab and menu-count colors, the tab bar scrolling, and the changed `Badge` recipe values.

### Task 11: One icon component and bundled icons (D13, S5)

**Files:**
- Create: `src/Maviray.Blazor.Components.Core/Enums/IconName.cs`. It has the 286 names from the three old enums without the `Online`, `Solid` or `Mini` suffix. Generate it with a script and check the count.
- Create: `src/Maviray.Blazor.Components.Core/Enums/IconVariant.cs`, with `Outline`, `Solid` and `Mini`.
- Create: `Components/DataDisplay/Icons/MaviIcon.razor`
- Modify: the three path classes in `Components/DataDisplay/Icons/` (`MaviIconOnlinePaths.cs`, `MaviIconSolidPaths.cs` and `MaviIconMiniPaths.cs`):
  - Rename `MaviIconOnlinePaths` to `MaviIconOutlinePaths`. Each class keeps its own file.
  - Key each class by `IconName`, and make them `internal`.
- Delete:
  - `MaviIconOnline.razor`, `MaviIconSolid.razor` and `MaviIconMini.razor`
  - `IconOnlineType.cs`, `IconSolidType.cs` and `IconMiniType.cs`
- Modify: every library component that renders `lni`, as listed by `grep -rln "lni" src/Maviray.Blazor.Components.Material/Components`:
  - Alert, Dialog, AutoComplete, Dropdown, InputDate, InputDateNullable, MultiSelect and DropDownMenu
  - both tables, and Toastr if it is listed
- Modify: the samples. Replace `PageIconsOnline`, `PageIconsSolid` and `PageIconsMini` with `Pages/Base/PageMaviIcon.razor`, which has a variant picker. Update or remove `PageIconColors` and the navigation entries.
- Modify: `tests/…/Components/DataDisplay/IconTests.cs`

**Interfaces:**
- **`MaviIcon` parameters:**
  - `[Parameter] IconName Name`
  - `[Parameter] IconVariant Variant = IconVariant.Outline`
  - `[Parameter] IconSize Size = IconSize.Small`
  - the inherited `Title` and `Class`
- **Rendering:**
  - It renders `<svg data-icon="@Name" …>` with `stroke` or `fill` set to `currentColor`.
  - Without `Title`: `aria-hidden="true" focusable="false"`.
  - With `Title`: `role="img"` and a `<title>`.
  - The size classes are today's, without `cursor-pointer`.
  - `IconName.Save` uses the Mini path in every variant.
- **Library default icons.** An icon string parameter defaults to `null`, and the component then draws its built-in `MaviIcon`. A non-null string still renders `<i class="@value">`.

- [ ] **Step 1: Write the failing tests:**
  - `Icon_IsHiddenWithoutTitle`
  - `Icon_WithTitle_IsNamedImage`
  - `Icon_RendersEveryNameInEveryVariant`: a theory over `Enum.GetValues<IconName>()` × `IconVariant`, asserting at least one `path` child.
  - `Icon_HasNoClickHandler`: there is no `OnClick` property.
  - `Icon_ExposesItsName`: the `data-icon` attribute.
  - `LibraryDefaults_HaveNoLineIcons`: a theory over the components listed in Files, rendered with their defaults (and opened where that is needed), asserting that the markup doesn't contain `"lni"`.
  - `AppIconString_StillRenders`: a Dropdown with `EndIcon="lni lni-user"` renders `i.lni-user`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*IconTests"`. Expected: a compile failure, then FAIL.
- [ ] **Step 3: Implement.** Do the enum generation, `MaviIcon`, the path re-keying, the component replacements and the samples.
- [ ] **Step 4: Run them and see them pass,** then run the full suite. Then run `grep -rn "lni" src/Maviray.Blazor.Components.Material/Components`. It may find only parameter documentation comments.
- [ ] **Step 5: Add to the migration guide:**
  - Under Removed and merged components: the three icon components and their enums become `MaviIcon` (`IconOnlineType.XOnline` becomes `Name="IconName.X"`, Outline).
  - Under Renamed and changed parameters: `IconColor` goes, and `Class` colors the icon. `OnClick` goes; use `MaviButtonIcon`.
  - Under App setup: the library no longer needs the LineIcons stylesheet; only the app's own icon strings do.

### Task 12: `MaviInputNumber<TValue>` (F12, F11)

**Files:**
- Create: `Components/Inputs/MaviInputNumber.razor` (`@typeparam TValue`), inheriting from `MaviMaterialInputBase<TValue>`.
- Create: `Components/Inputs/NumericValueConverter.cs`, an internal static class that parses and formats per type without reflection. It switches on `typeof(TValue)` once per component, or uses generic math.
- Delete:
  - `MaviInputShort.razor`, `MaviInputInteger.razor`, `MaviInputIntegerNullable.razor` and `MaviInputLong.razor`
  - `MaviInputFloat.razor`, `MaviInputDouble.razor`, `MaviInputDoubleNullable.razor` and `MaviInputDecimal.razor`
  - `MaviNumericInputBase.cs`
- Modify: the tests that use the deleted components. Rename `MaviInputIntegerTests.cs` to `MaviInputNumberTests.cs`, and update `InputBindingTests`, `InputCultureTests`, `InputValidationTimingTests`, `InputDisposalTests` and `FieldStylingTests`.
- Modify: the samples. The eight numeric pages become `Pages/Inputs/PageMaviInputNumber.razor`, which has a section per type, and the navigation entries change to match.

**Interfaces:**
- **Parameters.** Every parameter that today's numeric components have, with these changes:
  - `decimal? Min`, `decimal? Max` and `decimal? Step`.
  - `int? DecimalPlaces` and `bool AllowScientificNotation`, for the fractional types.
  - The rendered markup keeps today's field markup until Task 14.
- **Unsupported types.** A `TValue` other than `short`, `int`, `long`, `float`, `double` or `decimal`, or their nullables, throws `InvalidOperationException` on first render. The message names `MaviInputNumber` and the type.
- **Rules.** All of Project 2's "Unified numeric behavior" (spec §4) apply. New code reads inferred values through private `Effective*` fields and never writes its own parameters.

- [ ] **Step 1: Write the failing tests.** Move the existing integer tests to `MaviInputNumber<int>` first and keep them passing.
  - `Binds_EveryNumericType`: a theory with rows for short "12", int "12", long "12", float "1.5", double "1.5" and decimal "1.5", and each nullable. A change event sets the bound value.
  - `NonNullableZero_ShowsZero`: an int with value 0 shows `value="0"`.
  - `NullableNull_ShowsEmpty`
  - `OutOfRange_FailsValidation`: a theory per type with Min 1, Max 10 and input "11". The `EditContext` then has a message for the field.
  - `RangeAttribute_IsInferred`: a theory per integer type with `[Range(1, 10)]`, giving `min="1"` and `max="10"`.
  - `DecimalPlaces_RoundsAwayFromZero`: a decimal with `DecimalPlaces = 2` and input "1.005" binds 1.01.
  - `IntegerTypes_UseNumberInput` and `FractionalTypes_UseTextInputWithDecimalMode` (`type="text"`, `inputmode="decimal"`).
  - `Step_DefaultsToOneForIntegers`
  - `UnsupportedType_Throws`: `MaviInputNumber<string>`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviInputNumberTests"`. Expected: a compile failure, then FAIL.
- [ ] **Step 3: Implement** the component and the converter, delete the old files, and update the samples.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:**
  - Under Removed and merged components: the eight components become `MaviInputNumber`. Show `<MaviInputInteger @bind-Value=…>` before and `<MaviInputNumber @bind-Value=…>` after.
  - Under Renamed and changed parameters: `Min`, `Max` and `Step` are `decimal?`.
  - Under Behavior changes: 0 shows as "0", and out-of-range values fail validation for every type.

### Task 13: `MaviInputDate<TValue>` and `MaviInputString.ConvertEmptyToNull` (F12, F13 for dates)

**Files:**
- Modify: `Components/Inputs/MaviInputDate.razor`. It becomes `@typeparam TValue` (`DateTime` or `DateTime?`).
- Modify: `MaviInputDateBase.cs`, as far as the generic change needs.
- Delete: `MaviInputDateNullable.razor` and `MaviInputStringNullable.razor`
- Modify: `Components/Inputs/MaviInputString.razor`. Add `[Parameter] bool ConvertEmptyToNull`; when true, empty or whitespace text binds `null`.
- Modify: the tests that use the deleted components, including `DateInputCalendarButtonTests`.
- Modify: the samples. Merge the date pages and the string pages, and update the navigation.

**Interfaces:**
- **Unsupported types.** `MaviInputDate<TValue>` throws `InvalidOperationException` on first render for any other `TValue`.
- **Format hint.** A date field that accepts typed text shows `Format: {pattern}` as helper text when `HelperText` is empty. The pattern is the effective culture's short date pattern.
- **One culture.** Parsing and display both use `FormatCulture ?? CurrentCulture`.

- [ ] **Step 1: Write the failing tests:**
  - `InputDate_BindsDateTimeAndNullable`
  - `InputDate_UnsupportedType_Throws`
  - `ConvertEmptyToNull_TurnsWhitespaceIntoNull`, and the opposite case without the parameter: `""` stays `""`.
  - `TypedDateField_ShowsFormatHint`: under `CultureScope("de-DE")`, the helper text is "Format: dd.MM.yyyy".
  - `DateField_ParsesAndDisplaysInOneCulture`: with `FormatCulture` en-GB, typing "11/12/2026" binds 11 December 2026 and displays "11/12/2026".
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviInputDate*"` and `"*InputBindingTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:**
  - The removed `MaviInputDateNullable` and `MaviInputStringNullable`, and what replaces them.
  - The format hint.

### Task 14: Field shell, error text and field states (F3, F4, F6, F7, F13 hover, B11 for fields)

**Files:**
- Create: `Components/Inputs/MaviFieldShell.razor`
- Modify: `Components/Inputs/MaviMaterialInputBase.cs`:
  - the state that the shell needs;
  - `ShowErrorText`;
  - the error and helper ids;
  - `aria-describedby`;
  - the `FieldThemeStyle` variables.
- Modify: `MaviInputString.razor`, `MaviTextArea.razor`, `MaviInputNumber.razor`, `MaviInputDate.razor`, `MaviDropdown.razor`, `MaviMultiSelect.razor` and `MaviAutoComplete.razor`. Each keeps only its control element inside `<MaviFieldShell>`.
- Create: `tests/…/Components/Inputs/FieldShellTests.cs`
- Modify: `tests/…/Components/Inputs/FieldStylingTests.cs`, where the old classes change.

**Interfaces:**
- **Shell content.** `MaviFieldShell` renders, in order:
  - the container `div` with `FieldThemeStyle`;
  - `@ChildContent`, which is the control;
  - the label;
  - the start icon;
  - the end icon or spinner;
  - the fieldset and legend;
  - after the container, the helper `div#{Id}-helper` or the error `div#{Id}-error`.
- **Error element.** It holds a `MaviIcon Name="IconName.ExclamationCircle" Variant="IconVariant.Mini"` and the messages, in `text-(--theme-alert-text)`. If `ExclamationCircle` isn't in `IconName`, use the closest exclamation icon.
- **Overlays.** The label, the fieldset and any non-button icon have `pointer-events-none`.
- **`[Parameter] bool ShowErrorText = true`** goes on `MaviMaterialInputBase`.
- **`aria-describedby`** on the control is built from what is rendered: `{Id}-helper` or `{Id}-error`, or the attribute is absent. `aria-invalid="true"` is set when the field has an error.
- **`FieldThemeStyle`** sets these variables:
  - `--mavi-field-border:var(--theme-default-eight)`
  - `--mavi-field-border-hover:var(--theme-default-ten)`
  - `--mavi-field-border-focus:var(--theme-{role}-text)`
  - `--mavi-field-text:var(--theme-default-nine)`
  - `--mavi-field-text-focus:var(--theme-{role}-text)`

  On error, the border and text use `var(--theme-alert-text)`, and the fieldset keeps `peer-focus:border-2`.

- [ ] **Step 1: Write the failing tests.** They run as a theory over the seven field kinds where a test applies.
  - `ErrorText_IsRenderedAndLinked`: a `[Required]` model, then `editContext.Validate()`. `#{Id}-error` holds the message, and the control has `aria-describedby="{Id}-error"` and `aria-invalid="true"`.
  - `HelperText_IsReplacedByError`
  - `DescribedBy_IsAbsentWhenNothingIsRendered`
  - `ManualError_IsRendered`: `SetError("Taken")`.
  - `ShowErrorTextFalse_RendersNoErrorText`: `aria-invalid` is still `"true"`, and there is no describedby id pointing at an error.
  - `TwoFields_HaveDistinctErrorIds`
  - `RestingOutline_IsNeutral`: a theory over the schemes. `FieldThemeStyle` contains `--mavi-field-border:var(--theme-default-eight)` and `--mavi-field-border-focus:var(--theme-{role}-text)`.
  - `ErroredField_WidensOnFocus`
  - `Overlays_DoNotBlockHover`
- [ ] **Step 2: Run them and watch them fail.** Run `"*FieldShellTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the shell and move the seven fields onto it.
- [ ] **Step 4: Run them and see them pass,** then run the full suite. Then run `grep -ln "<fieldset" src/Maviray.Blazor.Components.Material/Components/Inputs/*.razor`. It must list only `MaviFieldShell.razor`.
- [ ] **Step 5: Add to the migration guide:**
  - Under Behavior changes: fields render their own error text. Remove separate validation messages for these fields, or set `ShowErrorText="false"`.
  - Under Visual changes: the neutral resting outline and the 2px focus.

### Phase 3 gate

- [ ] Run the full suite, `git status`, the branch check and `git diff --numstat`. Stage explicitly and commit:
  `#136 Add role color tokens, one icon, merged inputs and a shared field shell`

---

## Phase 4: Widgets

### Task 15: `ListboxNavigator` and the Dropdown combobox (F1, F13 for empty lists)

**Files:**
- Create: `Components/Inputs/ListboxNavigator.cs` (internal sealed)
- Modify: `Components/Inputs/MaviDropdown.razor`
- Create: `tests/…/Components/Inputs/ListboxNavigatorTests.cs` and `MaviDropdownKeyboardTests.cs`

**Interfaces:**
- **`ListboxNavigator(TimeProvider timeProvider)`:**
  - `int ActiveIndex { get; }` is -1 when no option is active.
  - `void Reset(int count, int activeIndex, Func<int, bool>? isDisabled = null)`
  - `void MoveNext()` and `void MovePrevious()` stop at the ends and skip disabled options.
  - `void MoveFirst()` and `void MoveLast()`
  - `bool TypeAhead(char character, IReadOnlyList<string> labels)` buffers characters for 500 ms and searches from the option after the active one, wrapping around.
  - `void Clamp(int count)`
- **Dropdown parameters:** `[Parameter] string EmptyText = "No options"`.
- **Ids:**
  - the listbox: `{Id}-listbox`
  - the options: `{Id}-option-{index}`
  - the label: `{Id}-label`
- **Combobox element.** The trigger element gets `role="combobox"`, `tabindex="0"` (-1 when disabled), `aria-expanded`, `aria-controls`, `aria-activedescendant` (while open) and `aria-labelledby`, plus `@onkeydown` with the keys of spec §3.

- [ ] **Step 1: Write the failing tests:**
  - **Navigator:**
    - `MoveNext_StopsAtLast` and `MovePrevious_StopsAtFirst`
    - `Moves_SkipDisabledOptions`
    - `TypeAhead_JumpsToNextMatch`: the labels Apple, Banana and Blueberry, with Banana active; "b" moves to Blueberry.
    - `TypeAhead_BuffersWithinHalfSecond`: "b" then "l" within 500 ms gives Blueberry. After 600 ms, "a" gives Apple.
    - `Clamp_KeepsIndexInRange`
  - **Dropdown:**
    - `Trigger_IsCombobox`
    - `ArrowDown_OpensAndActivatesSelectedOption`
    - `Arrows_MoveActiveOption` and `HomeEnd_MoveToEnds`
    - `Enter_SelectsAndCloses` (`ValueChanged` fires, and `aria-expanded` is "false")
    - `Space_SelectsAndCloses`
    - `Escape_ClosesWithoutChange`
    - `Tab_CommitsActiveOption`
    - `TypeAhead_OpensAndMovesActiveOption`
    - `Options_HaveIdsAndAriaSelected`
    - `EmptyItems_ShowEmptyText`: a non-option row with "No options".
    - `Disabled_IgnoresKeys`
    - `ItemsShrinkWhileOpen_ClampsActiveOption`
    - `TwoDropdowns_HaveDistinctOptionIds`
- [ ] **Step 2: Run them and watch them fail.** Run `"*ListboxNavigatorTests"` and `"*MaviDropdownKeyboardTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the navigator and the Dropdown changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Behavior changes: Dropdown keyboard support and `EmptyText`.

### Task 16: MultiSelect combobox (F2)

**Files:**
- Modify: `Components/Inputs/MaviMultiSelect.razor`
- Create: `tests/…/Components/Inputs/MaviMultiSelectKeyboardTests.cs`

**Interfaces:**
- Consumes `ListboxNavigator`, and uses the same ids as Task 15.
- `aria-multiselectable="true"` goes on the listbox only.
- The label has `id="{Id}-label"`, and the combobox element has `aria-labelledby` pointing at it. The label's `for` no longer points at a div.
- `EmptyText` works as in Task 15.

- [ ] **Step 1: Write the failing tests:**
  - `Listbox_IsMultiselectable`, which also checks that the trigger has no `aria-multiselectable`
  - `Label_NamesCombobox`
  - `Enter_TogglesAndStaysOpen` and `Space_Toggles`
  - `Tab_ClosesWithoutChange` and `Escape_Closes`
  - `Arrows_MoveActiveOption`
  - `EmptyItems_ShowEmptyText`
  - `Disabled_IgnoresKeys`
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviMultiSelectKeyboardTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:** a Behavior changes line.

### Task 17: AutoComplete combobox (F8)

**Files:**
- Modify: `Components/Inputs/MaviAutoComplete.razor`
- Modify: `tests/…/Components/Inputs/MaviAutoCompleteTests.cs`

**Interfaces:**
- **The input** has `role="combobox"`, `aria-autocomplete="list"`, `aria-expanded`, `aria-controls="{Id}-listbox"` and `aria-activedescendant`.
- **Status region.** `<div role="status" aria-live="polite" class="sr-only">` holds "{n} results", "1 result" or "No results" after each search.
- **Button label.** The end button's label is "Search", or "Clear" when it clears. No element is labeled "Action".
- **Keys.** Escape closes the list; a second Escape clears the text. Tab closes without a change.

- [ ] **Step 1: Write the failing tests:**
  - `Input_IsCombobox`
  - `ArrowDown_MovesActiveOption`
  - `Enter_SelectsActiveOption`
  - `Escape_ClosesThenClears`
  - `Status_AnnouncesResultCount`, for 3 results, 1 result and none
  - `Button_HasRealLabel`
  - `Disabled_IgnoresKeys`
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviAutoCompleteTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Renamed and changed parameters: the `ButtonLabel` default. Add a Behavior changes line.

### Task 18: Date picker dialog (F5, F9)

**Files:**
- Create: `Components/Inputs/CalendarKeyboard.cs` (internal static)
- Modify: `Components/Inputs/MaviDatePicker.razor`, `MaviInputDateBase.cs` and `MaviInputDate.razor` (the calendar button)
- Create: `tests/…/Components/Inputs/CalendarKeyboardTests.cs` and `MaviDatePickerTests.cs`

**Interfaces:**
- **`CalendarKeyboard.Move`:** `static DateTime? Move(DateTime current, string key, bool shiftKey, DayOfWeek firstDayOfWeek)`. It returns null for keys it doesn't handle.
  - Moving by a month or a year clamps the day: 31 January plus a month gives 28 February.
- **Today** comes from `TimeProvider`, resolved as in Task 6.
- **Calendar button:** `aria-label="Choose date"`, no `tabindex="-1"` and `aria-expanded`.
- **Popup:** `role="dialog" aria-modal="true" aria-label="Choose date"`.
- **Month and year heading:** `aria-live="polite"`.
- **Navigation buttons:** "Previous month" and "Next month".
- **Grid:** `role="grid"`, seven `role="columnheader"` cells, and `role="gridcell"` cells, each with a `<button type="button" aria-label="@date.ToString("dddd, d MMMM yyyy", culture)">`.
- **Day buttons:**
  - `aria-selected="true"` on the selected day, and `aria-current="date"` on today;
  - `tabindex="0"` on exactly one day, and -1 on the others;
  - day numbers in `text-(--theme-default-nine)`, and the selected day in the primary `Fill` and `OnFill`.
- **Focus.** On open, `FocusAsync` moves to the selected day, or to today. On close, it moves to the calendar button.

- [ ] **Step 1: Write the failing tests:**
  - **Keyboard maths:**
    - `ArrowKeys_MoveByDayAndWeek`
    - `HomeEnd_MoveToWeekEdges`, with Monday as the first day
    - `PageKeys_MoveByMonthAndClampDay`
    - `ShiftPageKeys_MoveByYear`: 29 February 2028 gives 28 February 2029.
    - `UnknownKey_ReturnsNull`
  - **Picker:**
    - `CalendarButton_IsInTabOrderAndNamed`
    - `Popup_IsModalDialog`
    - `MonthButtons_AreNamed` and `MonthYearSelects_HaveLabels`
    - `Days_FormAGridWithFullDateNames`: under `CultureScope("en-GB")`, the 11 December 2026 button is named "Friday, 11 December 2026".
    - `SelectedDay_HasAriaSelected`
    - `Today_HasAriaCurrentDate`, with a `FakeTimeProvider`
    - `OneDay_IsInTabOrder`
    - `ArrowRight_MovesFocusToNextDay` (`JSInterop.VerifyFocusAsyncInvoke()`)
    - `Enter_SelectsAndCloses`
    - `Escape_ClosesAndFocusesCalendarButton`
    - `DayNumbers_UseDefaultNine` and `SelectedDay_UsesFill`
    - `Disabled_IgnoresKeys`
- [ ] **Step 2: Run them and watch them fail.** Run `"*CalendarKeyboardTests"` and `"*MaviDatePickerTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:** Behavior and Visual lines.

### Task 19: Menu button for DropDownMenu and the table menus (N1, N6, D7)

**Files:**
- Create: `Components/Menus/MaviMenuPopup.razor`, the shared component. It renders `role="menu"` and its items, and handles the keys and focus. Its item model is the builder's choice, in its own file.
- Modify: `Components/Menus/MaviDropDownMenu.razor`
- Modify: `Components/Tables/MaviInMemoryTable.razor`, `MaviInMemoryTableBase.cs` and `MaviCssGridTable.razor` (the main and row context menus in the dropdown style)
- Create: `tests/…/Components/Menus/MaviDropDownMenuTests.cs`
- Modify: `tests/…/Components/Tables/MaviInMemoryTableTests.cs`

**Interfaces:**
- **Trigger:** `<button type="button" aria-haspopup="menu" aria-expanded aria-controls="{Id}-menu">`.
- **Items:**
  - `role="menuitem"` and `tabindex="-1"`;
  - `<a>` when there is an `Href`, `<button type="button">` otherwise;
  - `aria-disabled="true"` when disabled.
- **Focus.** Focus moves with `FocusAsync`. Escape returns focus to the trigger.
- **Hover.** Item hover classes change color only (no `hover:font-*`).
- **Chevron.** `IconName.ChevronDown` when closed, and `ChevronUp` when open.
- **Row menus.** The popup is placed with `absolute right-0 top-full`, or `bottom-full` on the last rows as today. There is no position from mouse coordinates.

- [ ] **Step 1: Write the failing tests:**
  - **DropDownMenu:**
    - `Trigger_IsMenuButton`
    - `Enter_OpensAndFocusesFirstItem` (`VerifyFocusAsyncInvoke`) and `ArrowUp_OpensAndFocusesLastItem`
    - `Items_HaveMenuRoles`, including that `Href` items are links and disabled items have `aria-disabled`
    - `ArrowDown_WrapsAround` and `HomeEnd_MoveToEnds`
    - `Escape_ClosesAndFocusesTrigger` and `Tab_Closes`
    - `TypeAhead_FocusesMatchingItem`
    - `Hover_DoesNotChangeWeight`
    - `Chevron_PointsDownWhenClosed` (`data-icon`)
    - `FocusOutline_IsOnTriggerButton`: the icon has no `focus:` classes, and the button has no `outline-none`.
  - **Tables:**
    - `RowMenu_IsMenuButton`
    - `RowMenu_AnchorsToTrigger`: the popup has `top-full` or `bottom-full`, and no inline `left` or `top` style.
    - `RowMenu_EscapeReturnsFocus`
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviDropDownMenuTests"` and `"*MaviInMemoryTableTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:** Behavior and Visual lines.

### Task 20: Tabs (N3)

**Files:**
- Modify: `Components/Tabs/MaviTabNavBar.razor`, `MaviTab.razor`, `MaviTabContent.razor` and `MaviTabContext.cs`, as needed for the ids
- Modify: `tests/…/Components/Tabs/MaviTabNavBarTests.cs`

**Interfaces:**
- **Tab list:** `role="tablist"`.
- **Each tab:** `<button type="button" role="tab" id="{tabId}" aria-selected aria-controls="{panelId}" tabindex="0 or -1">`.
- **Panel:** `role="tabpanel" id="{panelId}" aria-labelledby="{tabId}"`.
- **Keys** live on the tab list: Left and Right wrap and activate, Home and End move to the ends, and disabled tabs are skipped. Focus moves with `FocusAsync`.

- [ ] **Step 1: Write the failing tests:**
  - `TabList_HasRoles`
  - `OnlySelectedTab_IsInTabOrder`
  - `ArrowRight_MovesAndActivates`, which wraps from last to first, and `ArrowLeft_MovesAndActivates`
  - `HomeEnd_MoveToEnds`
  - `DisabledTab_IsSkipped`
  - `Tab_IsTypeButton`
  - `Disabled_IgnoresKeys`
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviTabNavBarTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:** a Behavior changes line.

### Task 21: Native dialog (O1)

**Files:**
- Create: `src/Maviray.Blazor.Components.Material/wwwroot/js/maviDialogJsInterop.js`, an ES module exporting `showModal(element)` and `close(element)`.
- Modify: `Components/Feedback/MaviDialog.razor` and `MaviDialogBase.cs`
- Modify: `wwwroot/css/maviray.material.index.css`. Add `body:has(dialog[open]) { overflow: hidden; }` in the base layer.
- Create: `tests/…/Components/Feedback/MaviDialogTests.cs`
- Modify: `tests/…/Theme/StylesheetTests.cs`

**Interfaces:**
- **Module loading.** The module is imported lazily from `./_content/Maviray.Blazor.Components.Material/js/maviDialogJsInterop.js`, the same way `MaviDropdown` imports its module.
- **Markup:**
  - `<dialog @ref aria-labelledby="{Id}-title" @oncancel="HandleCancel" @oncancel:preventDefault>`
  - the title in `<h2 id="{Id}-title">`
  - the backdrop styled with `backdrop:` utilities, using `BackdropOpacity`
- **Opening and closing.**
  - `showModal` runs in `OnAfterRenderAsync` after the dialog becomes visible.
  - `Hide` and the close paths call `close`.
  - A dialog hidden before its first render calls neither.
- **Cancel.** `HandleCancel` acts like the close button (`DialogButtonClick.Close`). It is ignored while `Busy`.
- **Unchanged.** The public `Display(…)` overloads, `Hide`, `SetBusy` and `SetIdle` keep their signatures.

- [ ] **Step 1: Write the failing tests:**
  - `Display_RendersNativeDialogAndCallsShowModal`: set up the module with `JSInterop.SetupModule(path)`, and verify the `showModal` invocation.
  - `Title_NamesDialog`
  - `Cancel_ActsAsCloseButton`
  - `Cancel_WhileBusy_StaysOpen`
  - `Hide_CallsClose`
  - `HideBeforeFirstRender_DoesNotCallShowModal`
  - `OpenDialog_LocksBodyScroll` (in `StylesheetTests`): `min.css` contains `body:has(dialog[open])`.
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviDialogTests"` and `"*StylesheetTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide.** Under Behavior changes: a native modal dialog, Escape closes it, the page doesn't scroll behind it, and focus returns.

### Task 22: MenuVertical as navigation (N2)

**Files:**
- Modify: `Components/Menus/MaviMenuVertical.razor`, and `MenuItemBase.cs` if it needs an active-state member
- Create: `tests/…/Components/Menus/MaviMenuVerticalTests.cs`

**Interfaces:**
- **Parameter:** `[Parameter] string AriaLabel = "Main"`.
- **Markup:**
  - `<nav aria-label="@AriaLabel"><ul><li>…`
  - items with an `Href` are `<a href>`, with `aria-current="page"` when the item is active (by the existing active rule, or by `NavigationManager` matching);
  - groups are `<button type="button" aria-expanded aria-controls>`.
- **Collapsed state.** The text is in `<span class="sr-only">`, and `title` stays.

- [ ] **Step 1: Write the failing tests:**
  - `Menu_IsNavigationList`
  - `HrefItems_AreLinks`
  - `ActiveItem_HasAriaCurrentPage`
  - `Groups_AreButtonsWithExpanded`
  - `CollapsedItems_KeepTheirNames`
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviMenuVerticalTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the changes.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:** a Behavior changes line.

### Phase 4 gate

- [ ] Run the full suite, `git status`, the branch check and `git diff --numstat`. Stage explicitly and commit:
  `#136 Add keyboard patterns to comboboxes, date picker, menus, tabs, dialog and vertical menu`

---

## Phase 5: Consolidation

### Task 23: Switch with one input; Toggle merged (B2, B6, B11, B15)

**Files:**
- Modify: `Components/Inputs/MaviSwitch.razor`, rewritten with Toggle's inset sizes.
- Delete: `Components/Inputs/MaviToggle.razor`
- Modify: the samples. Remove `PageMaviToggle`, update `PageMaviSwitch`, and update the navigation.
- Create: `tests/…/Components/Inputs/MaviSwitchTests.cs`

**Interfaces:**
- **The input:** `<input type="checkbox" role="switch" id="@Id" class="peer sr-only" checked @onchange aria-describedby aria-invalid>`, with `<label for="@Id">`.
- **The track:**
  - `aria-hidden="true"`, with no `tabindex` and no handlers;
  - `peer-focus-visible:outline-2 peer-focus-visible:outline-offset-2 peer-focus-visible:outline-(--mavi-focus-color,var(--theme-primary-ten))`, or an equivalent literal;
  - off: `border-2 border-(--theme-default-eight)`, a white track and a default-eight thumb;
  - on: the role's fill, with an `OnFill` thumb.
- **Removed:** `SwitchStatusChange`. `ValueChanged` and `@bind-Value` remain.
- **`aria-describedby`** follows the Task 14 rule.

- [ ] **Step 1: Write the failing tests:**
  - `Switch_IsOneCheckboxWithSwitchRole`: exactly one element is focusable, and the track has `aria-hidden`.
  - `Label_IsForInput`
  - `Change_UpdatesBoundValue`
  - `DescribedBy_ListsRenderedParts`
  - `OffTrack_HasNeutralBorder` and `On_UsesFill` (a theory over the schemes)
  - `Track_DrawsFocusOutline`
  - `HasNoStatusChangeCallback`
  - `UsesRoleTokensOnly`
  - `Disabled_IgnoresKeys`
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviSwitchTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** the switch, delete Toggle, and update the samples.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:**
  - `MaviToggle` becomes `MaviSwitch`.
  - `SwitchStatusChange` and `ToggleStatusChange` become `ValueChanged`.
  - The switch's new look.

### Task 24: Checkbox, RadioGroup and Slider aligned; RadioButton removed (B3, B6, B8 binding, B11, B15)

**Files:**
- Modify: `Components/Inputs/MaviCheckbox.razor`, `MaviRadioGroup.razor`, `MaviRadioGroupItem.razor` and `MaviSlider.razor` (colors only; Task 5 did its name and parameters)
- Delete: `Components/Inputs/MaviRadioButton.razor`
- Modify: the samples. Remove `PageRadioButton`, update `PageMaviCheckbox` and `PageMaviRadioGroup`, and update the navigation.
- Create: `tests/…/Components/Inputs/MaviCheckboxTests.cs` and `MaviRadioGroupTests.cs`

**Interfaces:**
- **Checkbox:** removes `CheckBoxStatusChange`, keeps `ValueChanged`, follows the Task 14 `aria-describedby` rule, uses a 2px default-eight border when unchecked, and uses the role's fill when checked.
- **RadioGroup:** `ValueChanged` is `EventCallback<TValue?>`.
- **RadioGroupItem:** a 2px default-eight ring, with the role's fill when selected.
- **Slider:** the inactive track is `default-seven`, and the active track and the thumb use the role's fill.

- [ ] **Step 1: Write the failing tests:**
  - **Checkbox:**
    - `Checkbox_DescribedBy_ListsRenderedParts`
    - `Checkbox_Unchecked_HasNeutralBorder` and `Checkbox_Checked_UsesFill` (a theory over the schemes)
    - `Checkbox_HasNoStatusChangeCallback`
  - **RadioGroup:**
    - `RadioGroup_BindValue_Works`: `p.Bind(x => x.Value, "a", v => bound = v)`; clicking item "b" sets `bound` to "b".
    - `RadioItem_Ring_HasNeutralBorder` and `RadioItem_Selected_UsesFill`
  - **Slider** (in `MaviSliderTests`): `Slider_InactiveTrack_IsDefaultSeven` and `Slider_ActiveTrackAndThumb_UseFill` (a theory over the schemes)
  - **All three:** `UsesRoleTokensOnly`
- [ ] **Step 2: Run them and watch them fail.** Run `"*MaviCheckboxTests"`, `"*MaviRadioGroupTests"` and `"*MaviSliderTests"`. Expected: a compile failure, then FAIL.
- [ ] **Step 3: Implement** the changes, delete RadioButton, and update the samples.
- [ ] **Step 4: Run them and see them pass,** then run the full suite.
- [ ] **Step 5: Add to the migration guide:**
  - `MaviRadioButton` becomes `MaviRadioGroup` with `MaviRadioGroupItem`.
  - `CheckBoxStatusChange` goes.
  - The RadioGroup `ValueChanged` type changes.
  - The visual changes.

### Task 25: Progress indicators (O7)

**Files:**
- Create: `Components/Feedback/MaviProgressCircular.razor` and `MaviProgressLinear.razor`
- Delete: `Components/Spinner/`, the whole folder:
  - `MaviSpinner.razor`, `MaviSpinnerBase.cs`
  - `MaviSpinnerEqualizer.razor` and its `.css`
  - `MaviSpinnerGrid.razor`, `MaviSpinnerRoller.razor`, `MaviSpinnerStar.razor` and `MaviSpinnerStarRotate.razor`
- Modify: `Components/Feedback/MaviDialog.razor` (the busy state), and the loading state in `Components/Tables/MaviInMemoryTable.razor` and `MaviCssGridTable.razor`
- Modify: the samples. `PageMaviSpinners` becomes `Pages/Base/PageMaviProgress.razor`, and the navigation changes to match.
- Create: `tests/…/Components/Feedback/ProgressTests.cs`

**Interfaces:**
- **Parameters** for both: `ElementSize ElementSize`, `ThemeColorScheme ThemeColorScheme = Primary`, `string Label = "Loading"`, `double? Value`.
- **Semantics:** `role="progressbar"` and `aria-label="@Label"`. When `Value` is set: `aria-valuemin="0" aria-valuemax="100" aria-valuenow="@Value"`.
- **Circular sizes:** Small `size-5`, Regular `size-8`, Large `size-12`.
- **Colors:** the stroke or bar uses the role's text token (add a `Stroke` property, or the matching form, to `ThemeRoleClassSet` if needed). The track is `default-three`.
- **Motion.** The animated element has `data-mavi-motion="essential"` and `motion-reduce:` with a slower duration.

- [ ] **Step 1: Write the failing tests:**
  - `Circular_IsNamedProgressbar` and `Linear_IsNamedProgressbar`
  - `Determinate_HasValueNow`, for both
  - `Indeterminate_HasNoValueNow`
  - `Circular_Sizes` (a theory)
  - `UsesRoleText` (a theory over the schemes)
  - `KeepsEssentialMotion`
  - `Dialog_BusyShowsCircularProgress`
  - `Table_LoadingShowsCircularProgress`
- [ ] **Step 2: Run them and watch them fail.** Run `"*ProgressTests"`. Expected: a compile failure, then FAIL.
- [ ] **Step 3: Implement** the indicators, replace the spinners, delete the folder, and update the samples.
- [ ] **Step 4: Run them and see them pass,** then run the full suite. Then run `grep -rn "MaviSpinner" src samples tests`, which must find nothing.
- [ ] **Step 5: Add to the migration guide:** the six spinners become `MaviProgressCircular` or `MaviProgressLinear`.

### Task 26: Consumer docs, sample navigation and final verification

**Files:**
- Modify: `plugins/maviray-material/skills/maviray-blazor-components/SKILL.md` and its `references/`:
  - the component list and parameters changed by this plan;
  - `MaviIcon`, the progress indicators, the merged inputs and `MaviSwitch`;
  - the keyboard behavior consumers can rely on.
- Modify: `plugins/maviray-material/skills/material-css-styling/SKILL.md`:
  - the role tokens and the mapping rules;
  - Inter;
  - the focus outline and `--mavi-focus-color`;
  - the three new `ThemeColorScheme` values;
  - that buttons no longer default to uppercase.
- Modify: `docs/migration-1.0.md`. A final pass checks it against spec §1–§8.

- [ ] **Step 1: Run the source checks.** Each must return nothing:
  - `grep -rn "MaviToggle\|MaviRadioButton\|MaviIconOnline\|MaviIconSolid\|MaviIconMini\|MaviSpinner\|MaviInputInteger\|MaviInputDecimal\|MaviInputStringNullable\|MaviInputDateNullable" src samples tests plugins`
  - `grep -rln "<fieldset" src/Maviray.Blazor.Components.Material/Components/Inputs/*.razor`, apart from `MaviFieldShell.razor`
- [ ] **Step 2: Build the solution.** Run `dotnet build Maviray.Blazor.Components.slnx`. Expected: success with zero warnings in `src/`, where warnings are errors.
- [ ] **Step 3: Run the full suite.** Expected: PASS, and the new test count is reported.
- [ ] **Step 4: Update the docs** listed in Files.
- [ ] **Step 5: Hand the owner's visual checklist** (below) to the owner in the final report.

### Phase 5 gate

- [ ] Run the full suite, `git status`, the branch check and `git diff --numstat`. Stage explicitly and commit:
  `#136 Merge switch, radio, icon and spinner components and update the consumer docs`

---

## Owner's visual checklist (sample app)

1. **Focus.** Tab through the Button, Link, Chip and Badge pages. Every control shows a 2px dark-blue outline with a 2px gap. On the dark menu, the outline is white.
2. **Buttons.**
   - The heights are 32, 40 and 48px.
   - Labels are semibold Inter, in the case they are typed.
   - Every filled scheme is readable, and warning and accent have dark text.
3. **Fields.**
   - At rest, the outline is grey.
   - On focus, it is 2px in the role color.
   - When the field is invalid, the outline turns red and the message replaces the helper text.
   - A focused invalid field is still visibly focused.
4. **Comboboxes.** Use Dropdown, MultiSelect and AutoComplete with the keyboard only: open, arrows, type-ahead, Enter and Escape. An empty list shows "No options".
5. **Date input.**
   - Tab reaches the calendar button.
   - Open the picker and try the arrows, PageUp and PageDown.
   - Enter picks a date, and Escape returns focus to the button.
   - Day numbers are dark grey.
6. **Menus.** DropDownMenu and a table row menu open under their button and work with the keyboard. Hovering doesn't shift the text.
7. **Tabs.** The arrows move between tabs and switch them. On a narrow window, the bar scrolls.
8. **Dialog.**
   - Focus moves into the dialog, and Tab stays inside it.
   - Escape closes it, and focus returns to the button that opened it.
   - The page doesn't scroll behind it.
9. **Toasts.** Hovering stops the timer and the progress bar, and moving away resumes them.
10. **Switch, Checkbox and Radio.** Each takes one Tab stop, has visible borders when off, and shows the focus outline on the track or box.
11. **Badges, chips and menu counts** are readable. Remove the LineIcons `<link>` from `App.razor` temporarily: every library icon still draws.
12. **Reduced motion.** Turn on the OS setting. Transitions stop, and progress indicators still turn, slowly.
13. **Tables.**
    - The pagination buttons are disabled at the ends.
    - The sort arrow points up for ascending.
    - CssGridTable scrolls sideways on a narrow screen.
14. **Slider.** It shows its label.
15. **Editor.** Insert an image, a table and a link with the keyboard only.
