# UX Audit Follow-ups Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close #138. Remove the code kept for the old behaviour, wire up or remove the parameters that did nothing, show toasts inside an open dialog, and finish the #136 review's small fixes.

**Architecture:**
- **Removals and renames.** These are mechanical, and reflection tests pin them.
- **Table changes.** They stay inside the two tables, `MaviTablePagination` and `TableParameters`.
- **Backdrop clicks.** The dialog's existing script turns a backdrop click into the `cancel` event that `.NET` already handles.
- **Toasts.** A scoped `MaviToastLayer` in Core tracks the open dialogs. Blazor Sections move the toastr's markup into the topmost one.

**Tech Stack:** .NET 10 Razor class libraries, Tailwind CSS 4, bUnit 2 / xUnit v3 / AwesomeAssertions, `Microsoft.AspNetCore.Components.Sections`, and headless Chrome over CDP for the script checks.

**Spec:** `docs/superpowers/specs/2026-12-12-ux-audit-follow-ups-design.md`. Section numbers below (§1–§5) refer to it.

## Global Constraints

- **Branch.** Work on `feature/138-ux-audit-follow-ups`.
  - Tasks don't commit. The controller makes one local commit at the end of each phase.
  - Nothing is pushed.
- **Commits.**
  - The subject is `#138 <imperative summary>`, and the message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  - Never write GitVersion's semver bump token in a commit message.
  - Stage explicit paths, never `git add -A`.
- **Encoding.**
  - `.cs`, `.razor`, `.css` and `.js` files are UTF-8 with BOM and LF line endings, new files included.
  - `OutsideClickListener.cs` has no BOM; keep it that way.
  - Markdown is LF without a BOM.
  - Check with `git diff --numstat` before each phase commit.
- **Test command:** `dotnet test --project tests/Maviray.Blazor.Components.Material.Tests/Maviray.Blazor.Components.Material.Tests.csproj`, optionally followed by `-- --filter-class "*<Class>"`. The full suite must pass at the end of every task. It has 2,244 tests at the start.
- **Test-driven development.** Write each test first and watch it fail for the expected reason. When bUnit can't observe a script's result, a headless Chrome check proves it instead:
  - Model the check on `C:/Users/yan/AppData/Local/Temp/claude/s/220656515567/scratchpad/rereview-m5/`. That folder has `cdp.mjs`, `run-m5.mjs` and `sync-menu.sh`, which loads the real script into a page as a classic script.
  - Keep the check in the plan's SDD workspace.
  - Run it red, before the change, and green, after it.
  - Paste both outputs into the report.
- **Code conventions.**
  - One type per file, and no `partial`.
  - Tailwind utilities first.
  - No raw hex values or stock Tailwind colors in components.
  - No raw role shades (`--theme-<role>-<one..ten>`) for the nine colour roles; neutrals (`default`, `light`, `dark`) are allowed.
  - Every class string is written out literally in source, never built by interpolation.
- **Namespaces.** A new file takes its folder's namespace. Only Task 1 moves existing namespaces.
- **No legacy.** No `[Obsolete]` members, no shims and no fallback to the old behaviour. Removed is removed, and consuming apps adjust.
- **Script failures.** A JS interop failure never ends the circuit: log it and carry on. `OperationCanceledException` is fatal only on `DisposeAsync` paths.
- **Migration guide.** Every visible or API change gets a line in `docs/migration-1.0.md` under the matching heading.
- **Samples and skills.** Every changed parameter or behaviour is reflected:
  - in its sample page under `samples/`;
  - in `plugins/maviray-material/skills/**`.
- **Owner checklist.** What only a browser can confirm goes in the task report as a checklist line. The controller collects these lines for the owner's review.
- **Untouched files.** Don't touch `README.md` or `CHANGELOG.md`.
- **Built CSS.** The build rebuilds `wwwroot/css/maviray.material.min.css`, and the file is committed with each phase.

## Phases

| Phase | Tasks | Commit subject |
| --- | --- | --- |
| 1 | the spec and this plan (the controller) | `#138 Add the design and plan for the UX audit follow-ups` |
| 2 | 1, 2 | `#138 Remove the obsolete API and let the slider own its dragged value` |
| 3 | 3, 4 | `#138 Wire up the table parameters that did nothing` |
| 4 | 5, 6 | `#138 Close dialogs on a backdrop click and show toasts inside an open dialog` |
| 5 | 7, 8, 9, 10 | `#138 Finish the menu, date picker, editor focus, review leftovers, and alert and editor state` |

## Review Focus

1. **A dialog closes while the pointer rests on a toast.** The toast's elements are re-created on the move and never get `mouseleave`, so the toast must not stay paused for good. Pinned in Task 6 (`DialogCloses_WhileToastHovered_TimerRuns`).
2. **Nested dialogs close out of order.** A lower dialog that closes first must leave the toasts in the top one, and closing the top one moves them down a level. Pinned in Task 6 (`LowerDialogClosesFirst_ToastsStayInTopDialog`, `TopDialogCloses_ToastsMoveToNextDialog`).
3. **A drag that starts inside the dialog and ends on the backdrop.** It must not close the dialog, and a busy dialog ignores a backdrop click. Pinned in Task 5 (Chrome check `drag from content to backdrop` and bUnit `Cancel_WhileBusy_StaysOpen`).
4. **Pagination texts that are null or blank.** The page buttons must still have a name. Pinned in Task 3 (`BlankText_FallsBackToDefaultName`).
5. **A slider under a comma-decimal culture.** Under de-DE, "0.5" must stay 0.5 both ways. Pinned in Task 2 (`InputUnderGermanCulture_ParsesInvariant`, `ValueUnderGermanCulture_RendersInvariant`).

---

### Task 1: Remove the obsolete API (§1, §5)

**Files:**
- Modify:
  - `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviMaterialInputBase.cs`: `SetThemeColors()` at :164, its call at :309, and the five fields at :228-232.
  - `src/Maviray.Blazor.Components.Material/Constants/Tailwind.cs`: the `NavLink` colour recipes, lines 3858-3968.
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDialogBaseParameters.cs:12,52`
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDialog.razor:53`
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviToastr.razor:1`
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviToastNotification.cs:3`
- Modify the callers of the toast namespace:
  - `samples/Maviray.Blazor.Components.Samples.Material.Client/Pages/Feedback/PageMaviToastr.razor:3`
  - `samples/Maviray.Blazor.Components.Samples.Material.Client/Services/SampleCircuitStateService.cs`
  - `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviToastrTests.cs`
  - `tests/Maviray.Blazor.Components.Material.Tests/Components/LoggingTests.cs`
  - `tests/Maviray.Blazor.Components.Material.Tests/Components/RoleColorTests.cs`
  - every test that sets `SpinnerSize`
- Modify the docs:
  - `docs/migration-1.0.md`
  - `plugins/maviray-material/skills/maviray-blazor-components/references/feedback-overlays.md:5,42,44,122`
  - `plugins/maviray-material/skills/maviray-blazor-components/SKILL.md:187`
  - `plugins/maviray-material/skills/material-css-styling/SKILL.md:162`
- Create: `tests/Maviray.Blazor.Components.Material.Tests/ApiSurfaceTests.cs`

**Interfaces:**
- Produces:
  - `MaviDialogBaseParameters.ProgressSize` (`ElementSize`), which replaces `SpinnerSize`.
  - `MaviToastr` and `MaviToastNotification` in namespace `Maviray.Blazor.Components.Material.Components.Feedback`. Task 6 builds on this.

- [ ] **Step 1: Write the failing tests** in `ApiSurfaceTests`:

```csharp
private const BindingFlags ALL = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

[Theory]
[InlineData("SetThemeColors")] [InlineData("ThemeTextLightColor")] [InlineData("ThemeTextDarkColor")]
[InlineData("ThemeBorderLightColor")] [InlineData("ThemeBorderDarkColor")] [InlineData("ThemeBorderHoverColor")]
public void InputBase_HasNoThemeColorMember(string name) =>
    typeof(MaviMaterialInputBase<>).GetMember(name, ALL).Should().BeEmpty();

[Fact]
public void NavLink_KeepsOnlyItsUsedRecipes() =>
    typeof(Tailwind.Theme.NavLink).GetFields().Select(f => f.Name).Should().BeEquivalentTo(
        "ICON_CONTAINER", "BASE", "SURROUND", "DISABLED", "LINK_UNDERLINE", "LINK_TEXT");

[Fact]
public void DialogParameters_NameTheProgressSize()
{
    typeof(MaviDialogBaseParameters).GetProperty("ProgressSize").Should().NotBeNull();
    typeof(MaviDialogBaseParameters).GetProperty("SpinnerSize").Should().BeNull();
}

[Theory]
[InlineData(typeof(MaviToastr))] [InlineData(typeof(MaviToastNotification))]
public void ToastTypes_LiveInTheFeedbackNamespace(Type type) =>
    type.Namespace.Should().Be("Maviray.Blazor.Components.Material.Components.Feedback");
```

If the base class has a different generic arity, adapt only the `typeof`.

Also add a behaviour test next to the existing busy-progress size tests. `ProgressSize = ElementSize.Large` on a busy dialog gives its `[role=progressbar]` the same size class that `SpinnerSize = Large` gives today.

- [ ] **Step 2: Run the tests and confirm they fail.** Command: the test command with `-- --filter-class "*ApiSurfaceTests"`. Expected: the build fails, or every test fails. `MaviToastr` doesn't resolve from the new namespace, and the members exist.

- [ ] **Step 3: Remove and rename.**
  - Delete the method, its call and the five fields.
  - Delete the 27 `*_FILLED`, `*_UNDERLINE` and `*_TEXT` NavLink constants.
  - Rename `SpinnerSize` to `ProgressSize`, including in the copy constructor at :52 and in its XML doc.
  - Change both toast namespaces, and update every `using` and `@using` that named the old ones.

- [ ] **Step 4: Update the docs.** Add one migration line each:
  - the theme fields, telling subclasses to use `ThemeRoleClasses` or the role tokens;
  - the NavLink recipes, telling apps to use the role tokens;
  - `SpinnerSize` → `ProgressSize`;
  - the toast namespace, giving the new `@using`.

  In the plugin docs, fix the namespace, the parameter-table row and the material-css-styling recipe line, which should no longer list `.NavLink` colour recipes.

- [ ] **Step 5: Run the full suite and the build.** Expected: everything passes, with 0 errors and only the NU1903 warnings.

### Task 2: The slider owns its dragged value, reads it invariantly, and lightens two tracks (§4, §5)

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviSlider.razor` (`HandleInput` :80, `HandleChange` :89, the render at :22-38, `GetTrackClass`)
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Inputs/MaviSliderTests.cs`. Replace `Slider_InactiveTrack_IsDefaultSeven` at :67.
- Modify:
  - `docs/migration-1.0.md`
  - `plugins/maviray-material/skills/maviray-blazor-components/references/inputs-forms.md`, if it names the inactive track colour

**Interfaces:** none new. `Value`, `ValueChanged` and `ValueText` keep their signatures.

- [ ] **Step 1: Write the failing tests.**
  - `Input_DoesNotWriteValueParameter`:
    - Render with `Value = 10` and no `ValueChanged`.
    - Raise `input` with `"30"`.
    - `cut.Instance.Value.Should().Be(10)`, and the range input's `aria-valuenow` is `"30"`.
  - `ParentChangesValue_ReplacesDraggedValue`: input `"30"`, then re-render with `Value = 70`. `aria-valuenow` is `"70"`.
  - `Input_RaisesValueChangedWithNewValue`: input `"30"`, and `ValueChanged` receives `30`.
  - `InputUnderGermanCulture_ParsesInvariant`: inside `CultureScope("de-DE")`, with `Max = 1` and `Step = 0.1`, input `"0.5"`. `ValueChanged` receives `0.5`.
  - `ValueUnderGermanCulture_RendersInvariant`: inside `CultureScope("de-DE")`, with `Value = 0.5`, the input's `value` and `aria-valuenow` are both `"0.5"`.
  - `InactiveTrack_DefaultAndDark_IsDefaultFive`, a Theory over Default and Dark: the inactive track has `bg-(--theme-default-five)`.
  - `InactiveTrack_OtherRoles_IsDefaultSeven`, a Theory over Primary, Secondary, Tertiary, Accent, Highlight, Success, Info, Warning, Alert and Light: the inactive track has `bg-(--theme-default-seven)`.
  - `InactiveTrack_DefaultAndDark_HasThreeToOneAgainstFill`: `ContrastRatio.Between(ThemeVariables.ResolveHex("--theme-default-five"), ThemeVariables.ResolveHex(fill))` is `≥ 3.0`, where `fill` is `--theme-default-fill` or `--theme-dark-fill`.

- [ ] **Step 2: Run the tests and confirm they fail.** Command: `-- --filter-class "*MaviSliderTests"`. Expected: the parameter test fails because `Value` is 30. The de-DE parse test receives 5. The Default and Dark track tests fail. The contrast test passes already; it guards the token choice.

- [ ] **Step 3: Implement.**
  - Follow `MaviRadioGroup`'s `_selected`/`_lastValue` pattern at `MaviRadioGroup.razor:70-86`:
    - `private double _current;` and `private double? _lastValue;`;
    - in `OnParametersSet`, set `_current` to `Value` when `Value` differs from `_lastValue`.
  - Both handlers set `_current` and invoke `ValueChanged`. They never assign `Value`.
  - Parse with `double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out …)`.
  - Render `value` and `aria-valuenow` with `_current.ToString(CultureInfo.InvariantCulture)`.
  - `ValueText` and `GetPercentage` read `_current`.
  - In `GetTrackClass`, use `"bg-(--theme-default-five)"` for Default and Dark, and `"bg-(--theme-default-seven)"` otherwise, as two literal strings.

- [ ] **Step 4: Run the suite and confirm it passes.**

- [ ] **Step 5: Update the docs.** Add migration lines:
  - "MaviSlider no longer writes its `Value` parameter; bind with `@bind-Value` to keep the parent in step";
  - the lighter inactive track on Default and Dark.

### Task 3: Pagination names and icons, and the removed table parameters (§2, §4)

**Files:**
- Modify:
  - `src/Maviray.Blazor.Components.Core/Models/Tables/TableParameters.cs:11-24`
  - `src/Maviray.Blazor.Components.Material/Components/Tables/MaviTablePagination.razor`. The aria-labels are at :5/14/23/32, and the inline svgs become `MaviIcon`.
  - `src/Maviray.Blazor.Components.Material/Components/Tables/MaviCssGridTable.razor` and `MaviInMemoryTable.razor`, where each renders `MaviTablePagination`.
  - `samples/Maviray.Blazor.Components.Samples.Material.Client/Pages/TablesAndGrids/PageMaviInMemoryTable.razor:255,476,669`. The emoji texts become plain names, because they are now the accessible names.
  - the CssGrid sample page, if it sets these texts
  - `plugins/maviray-material/skills/maviray-blazor-components/references/tables.md:54,59,64`. `SKILL.md:293` lists the `SortOrder` enum, which stays.
  - `docs/migration-1.0.md`
- Create: `tests/Maviray.Blazor.Components.Material.Tests/Components/Tables/MaviTablePaginationTests.cs`
- Test:
  - `tests/Maviray.Blazor.Components.Material.Tests/Components/Tables/MaviCssGridTableTests.cs`
  - `tests/Maviray.Blazor.Components.Material.Tests/Components/Tables/MaviInMemoryTableTests.cs`

**Interfaces:**
- Produces:
  - `MaviTablePagination` parameters `string? FirstPageText`, `PreviousPageText`, `NextPageText` and `LastPageText`. A null or whitespace value falls back to "First page", "Previous page", "Next page" or "Last page".
  - `TableParameters.GoToFirstPageText = "First page"`, `GoToPreviousPageText = "Previous page"`, `GoToNextPageText = "Next page"` and `GoToLastPageText = "Last page"`.
  - `DisplaySelectColumn` and `SortOrder` are gone. `TableDataCollection.SortOrder` stays.

- [ ] **Step 1: Write the failing tests.**
  - `PageButtons_UseGivenTexts`: with "Erste Seite", "Vorherige Seite", "Nächste Seite" and "Letzte Seite", the four buttons' `aria-label`s equal those texts, in that order.
  - `BlankText_FallsBackToDefaultName`, a Theory over `null`, `""` and `"  "`, setting all four: the labels are "First page", "Previous page", "Next page" and "Last page".
  - `Arrows_AreMaviIcons`: the four `MaviIcon` components' icon parameter equals `IconName.ChevronDoubleLeft`, `ChevronLeft`, `ChevronRight` and `ChevronDoubleRight`, in order. Each sits inside its button and is `aria-hidden`.
  - In both table test classes, `Table_PassesPaginationTexts`: `Parameters = new() { GoToNextPageText = "Weiter", … }` renders a button labelled "Weiter". Do the same for the other three.
  - `TableParameters_Defaults_AreTheButtonNames` checks all four defaults.
  - `TableParameters_HasNoSelectColumnOrSortOrder`: both `GetProperty` calls return null.

- [ ] **Step 2: Run the tests and confirm they fail.** Expected: the custom text isn't used, the arrows are `<svg>`, and the properties exist.

- [ ] **Step 3: Implement.** Add the parameters and defaults, the fallback and the icons. The tables pass `Parameters?.GoTo…Text`. Delete the two properties.

- [ ] **Step 4: Run the suite and confirm it passes.** Then update the sample, the skill docs and the migration lines. The migration lines cover:
  - the new default texts and the two added texts;
  - the pagination arrows are `MaviIcon` chevrons;
  - the removal of `DisplaySelectColumn`;
  - the removal of `SortOrder`, pointing to `TableDataCollection.SortOrder`.

### Task 4: Table overlay, Striped and Condensed, theme neutrals, the select focus ring, and the tables' own parameter default (§2, §4, §5)

**Files:**
- Modify:
  - `src/Maviray.Blazor.Components.Core/Models/Tables/TableParameters.cs:19`. The `ZIndex` default becomes `ZIndex.Fifty`.
  - `src/Maviray.Blazor.Components.Material/Components/Tables/MaviInMemoryTableBase.cs`. Changes:
    - `Parameters ??= new()` at :79 goes;
    - the `?? BackdropOpacity.Lighten` and `?? ZIndex.Forty` fallbacks at :51-52 go;
    - add `EffectiveParameters`.
    - Every `Parameters?.` and `Parameters.` read in the base and both tables, including the ones Task 3 added, goes through `EffectiveParameters`.
  - `src/Maviray.Blazor.Components.Material/Components/Tables/MaviCssGridTable.razor`. The changes are at:
    - the backdrop, :10-17;
    - `border-zinc-200`, :9;
    - the filter cells, :70 and :80;
    - `text-zinc-800` and the `group-hover:bg-zinc-*`, :237 and :241;
    - `GetRowBackground`, :243;
    - the rows-per-page select, :162.
  - `src/Maviray.Blazor.Components.Material/Components/Tables/MaviInMemoryTable.razor`. The changes are the backdrop at :10-17, the row and cell classes, and the rows-per-page select at :183.
  - the InMemory sample page: add a Striped and Condensed demo
  - `plugins/maviray-material/skills/maviray-blazor-components/references/tables.md`
  - `docs/migration-1.0.md`
- Test: `MaviCssGridTableTests.cs` and `MaviInMemoryTableTests.cs`

**Interfaces:**
- Consumes `TableParameters.BackdropOpacity` (`BackdropOpacity`), `ZIndex` (`ZIndex`), `Striped` (`bool`) and `Condensed` (`bool`).
- Produces `protected TableParameters EffectiveParameters => Parameters ?? _defaultParameters;`, where `_defaultParameters` is a private `TableParameters` created once.

- [ ] **Step 1: Write the failing tests.** Each one is a Theory over both tables where it applies.
  - `NullParameters_LeavesTheParameterNull`: render without `Parameters`. `cut.Instance.Parameters.Should().BeNull()`, and the pagination buttons carry the default names.
  - `NullParameters_OverlayUsesTheDefaultZIndex`: without `Parameters`, while loading, the backdrop's `ZIndex` is `ZIndex.Fifty`. It comes from `TableParameters`, not from a second default in the base.
  - `LoadingOverlay_UsesParametersOpacityAndZIndex`: set `BackdropOpacity = BackdropOpacity.Darken` (or any non-default value) and `ZIndex = ZIndex.Sixty` while loading. `FindComponent<MaviBackdrop>()` has those `Opacity` and `ZIndex` values.
  - `TableParameters_DefaultZIndex_IsFifty`.
  - `InMemory_Striped_OddRowsUseDefaultOne`: rows at index 1 and 3 have `bg-(--theme-default-one)`, and rows 0 and 2 don't.
  - `InMemory_Condensed_UsesCompactSpacingAndSmallText`: the cells carry `px-2 py-1.5` and `Tailwind.Theme.Typography.BODY_SMALL`, which are CssGrid's values at :283 and :293. With `Condensed = false` they carry CssGrid's regular values.
  - `CssGrid_Striped_OddRowsUseDefaultOne`, the same check for CssGrid.
  - `Markup_HasNoStockZinc`: with `Striped`, filters and the footer on, `cut.Markup.Should().NotContain("zinc")`.
  - `CellText_KeepsFourPointFiveToOne`: `--theme-default-nine` against `--theme-default-one` and against `#FFFFFF` is `≥ 4.5`.
  - `RowsPerPageSelect_HasNoFocusRing`: the select's `ClassList` contains `focus:ring-0`.

- [ ] **Step 2: Run the tests and confirm they fail.**

- [ ] **Step 3: Implement.** The colour changes:

  | From | To |
  | --- | --- |
  | `bg-zinc-50` | `bg-(--theme-default-one)` |
  | `text-zinc-800` | `text-(--theme-default-nine)` |
  | `border-zinc-200` | `border-(--theme-default-two)` |
  | `group-hover:bg-zinc-50` | `group-hover:bg-(--theme-default-one)` |
  | `group-hover:bg-zinc-100` | `group-hover:bg-(--theme-default-two)` |

  - Any other zinc shade maps to the `default` shade nearest in lightness.
  - `bg-white` stays.
  - Write the same literal class strings in both tables.
  - Add `EffectiveParameters` and route every read through it. The base's derived properties, such as `BackdropOpacity`, `ZIndex` and `TableRowContextMenuDisplayStyle`, read it with no `??` fallback of their own.

- [ ] **Step 4: Run the suite and confirm it passes.** Then add migration lines:
  - "`Parameters` stays null when the app passes none; derived tables read `EffectiveParameters`";
  - the `ZIndex` default changes from Forty to Fifty;
  - the overlay honours `BackdropOpacity` and `ZIndex`;
  - InMemory honours `Striped` and `Condensed`;
  - the neutral colours.

### Task 5: Close a dialog on a backdrop click (§2)

**Files:**
- Modify:
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDialog.razor:20-27`:
    - the `<dialog>` gets `data-close-on-backdrop="@(MaviDialogBaseParameters.CloseOnBackdropClick ? "true" : null)"`;
    - the wrapper `div` gets `data-mavi-backdrop`.
  - `src/Maviray.Blazor.Components.Material/wwwroot/js/maviDialogJsInterop.js`
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDialogBaseParameters.cs:14`. Its XML doc says what counts as a backdrop click.
  - the dialog sample page: a "Close on backdrop click" example
  - `plugins/maviray-material/skills/maviray-blazor-components/references/feedback-overlays.md`
  - `docs/migration-1.0.md`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviDialogTests.cs`, plus a Chrome check in the SDD workspace

**Interfaces:**
- Consumes `MaviDialogBase.HandleCancel()`, which the `cancel` event reaches through the existing `@oncancel`. It returns while the dialog is busy.

- [ ] **Step 1: Write the failing tests.**
  - bUnit `CloseOnBackdropClick_Default_RendersNoFlag`: an open dialog's `<dialog>` has no `data-close-on-backdrop`.
  - bUnit `CloseOnBackdropClick_True_RendersFlag`: the attribute is `"true"`.
  - bUnit `Wrapper_IsMarkedAsTheBackdrop`: the `<dialog>`'s first element child has `data-mavi-backdrop`.
  - Keep the existing `Cancel_WhileBusy_StaysOpen` and the Escape tests as they are. They cover the `.NET` side of the path.
  - Write a Chrome check page that loads the real `maviDialogJsInterop.js`, with an `<h2>`, text and a button inside the container, and counts `cancel` events. It has these cases:
    1. Press and release on the backdrop with the flag set: one `cancel`.
    2. The same without the flag: none.
    3. Press inside the content and release on the backdrop (a drag): none.
    4. Press on the backdrop and release inside the content: none.
    5. A click inside the content: none.
    6. A click on the button: none.

- [ ] **Step 2: Run the tests and confirm they fail.** Expected: the attributes are missing, and Chrome case 1 counts 0 cancels.

- [ ] **Step 3: Implement.** In `showModal`, next to `keepOpenOnCancel`, install a listener once per dialog, guarded by `dialog._maviClosesOnBackdrop`:
  - On `pointerdown`, record whether the target is the backdrop. The target is the backdrop when it is the dialog itself or carries `data-mavi-backdrop`.
  - On `click`:
    - When `dialog.dataset.closeOnBackdrop === 'true'` and both the recorded press and the click target are the backdrop, call `dialog.dispatchEvent(new Event('cancel', { cancelable: true }))`.
    - Then clear the record.

  The flag is read at click time, so the rendered attribute stays the only source of truth.

- [ ] **Step 4: Run the bUnit suite and the Chrome check, and confirm both pass.** Then update the sample and docs, and add the migration line "`CloseOnBackdropClick` now works (off by default)".

### Task 6: Toasts inside an open dialog (§3, §4 icons)

**Files:**
- Create:
  - `src/Maviray.Blazor.Components.Core/Services/MaviToastLayer.cs`
  - `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviToastLayerTests.cs`
  - `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/ToastsInDialogTests.cs`
- Modify:
  - `src/Maviray.Blazor.Components.Core/Extensions/ServiceCollectionExtensions.cs`: `services.AddScoped<MaviToastLayer>()` in `AddMaviComponents(Action<…>)`.
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDialog.razor`: the outlet, plus the layer sync in `OnAfterRenderAsync` and `DisposeAsync`.
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviToastr.razor`. The layer and the Section are added, the pause is reset on a move, and the `✕` at :40 becomes a `MaviIcon`.
  - `docs/migration-1.0.md:196`, rewritten
  - `plugins/maviray-material/skills/maviray-blazor-components/references/feedback-overlays.md:75`
- Test: `MaviToastrTests.cs` for the close icon.

**Interfaces:**
- Produces, in namespace `Maviray.Blazor.Components.Core.Services`:

```csharp
public sealed class MaviToastLayer
{
    public object? Top { get; }          // section id of the topmost open dialog; null when none is open
    public event Action? Changed;        // raised after every Push or Remove that changes Top
    public void Push(object sectionId);  // a dialog opened
    public void Remove(object sectionId);// a dialog closed or was disposed; removes it wherever it is in the stack
}
```

- [ ] **Step 1: Write the failing tests.**
  - `MaviToastLayerTests`:
    - `Push_MakesItTop`.
    - `Remove_Top_RevealsTheOneBelow`.
    - `Remove_Lower_KeepsTopAndRaisesNoChange`.
    - `Remove_Unknown_DoesNothing`.
    - `Changed_RaisedOnlyWhenTopChanges`.
    - `AddMaviComponents_RegistersItScoped`: two scopes give different instances, and one scope gives the same instance twice.
  - `ToastsInDialogTests` render a host fragment with a `MaviToastr` holding one toast and one or two `MaviDialog`s.
    - Use the `MaviDialogTests` loose JSInterop setup, with the dialog module set up.
    - Register a `FakeTimeProvider` as `MaviToastrTests` does.
    - `NoDialogOpen_ToastsRenderInPlace`: the `role=region` container is not inside a `<dialog>`.
    - `DialogOpen_ToastsRenderInsideIt`: after `Display()`, the container is a descendant of that `<dialog>`, after its wrapper. There is exactly one container in the markup.
    - `DialogCloses_ToastsReturnInPlace`.
    - `TopDialogCloses_ToastsMoveToNextDialog`: open A, then B. The toasts are in B. Hide B, and they are in A.
    - `LowerDialogClosesFirst_ToastsStayInTopDialog`: open A, then B. Hide A, and the toasts are still in B.
    - `DialogDisposed_ToastsReturnInPlace`.
    - `DialogCloses_WhileToastHovered_TimerRuns`:
      - Hover the toast while it is in the dialog, then hide the dialog.
      - Advance the `FakeTimeProvider` by the toast's duration.
      - The toast is gone and `OnClose` was called.
    - `ToastInDialog_CloseButtonWorks`: clicking the close button inside the dialog removes the toast.
  - `MaviToastrTests.CloseButton_UsesXMarkIcon`: the button holds a `MaviIcon` with `IconName.XMark` and no `✕` text, and its accessible name is unchanged.

- [ ] **Step 2: Run the tests and confirm they fail.** Expected: the type is missing, the toasts are outside the dialog, and the glyph is present.

- [ ] **Step 3: Implement.**
  - `MaviToastLayer` is a list used as a stack, with no UI and no locking; the renderer serialises access.
  - **`MaviDialog`:**
    - Inject the layer with `[Inject]`, as required.
    - Keep `private readonly object _toastSection = new();`.
    - While `Visible`, render `<SectionOutlet SectionId="_toastSection" />` as the last child of `<dialog>`, after the wrapper.
    - In `OnAfterRenderAsync`, call `Push` when visible and not yet pushed, and `Remove` when hidden and still pushed.
    - Call `Remove` in `DisposeAsync`.
  - **`MaviToastr`:**
    - Inject the layer as required.
    - Subscribe to `Changed` in `OnInitialized`, handling it with `InvokeAsync(StateHasChanged)`, and unsubscribe on dispose.
    - Render the container through one `RenderFragment`:
      - directly when `Top` is null;
      - otherwise inside `<SectionContent SectionId="@top" @key="top">`.
    - On every `Changed`, clear each timer's hover and focus flags and resume the timers.

- [ ] **Step 4: Run the suite and confirm it passes.** Then:
  - Replace migration line 196 with the new behaviour.
  - Add the line "MaviDialog and MaviToastr need `AddMaviComponents()`".
  - Add the line "the toast close button draws the `XMark` icon instead of a ✕ glyph".
  - Update the skill doc.
  - Add an owner checklist line: a toast raised from inside an open dialog is visible, clickable, pauses on hover, and is announced by a screen reader.

### Task 7: Menu re-scroll, menu overscroll, and the date picker's listener (§4)

**Files:**
- Modify:
  - `src/Maviray.Blazor.Components.Material/wwwroot/js/maviMenuJsInterop.js`
  - `src/Maviray.Blazor.Components.Material/wwwroot/js/maviDatePickerJsInterop.js`
  - `docs/migration-1.0.md`, only if a line describes the old scroll behaviour
- Test: Chrome checks in the SDD workspace. The menu check extends `run-m5.mjs`'s page.

**Interfaces:** none new. The script exports keep their names and arguments.

- [ ] **Step 1: Write the failing Chrome checks.**
  - Menu:
    - `focused item fully visible, viewport shrinks`: the item is scrolled back into view after re-placement.
    - `user wheeled the focused item out of view, viewport shrinks`: `scrollTop` is unchanged.
    - `open menu`: the computed `overscroll-behavior-y` is `contain`.
    - Keep the existing M5 cases, so wheeling a clamped long menu still doesn't snap back.
  - Date picker, modelled on the dropdown's `isConnected` self-release in `maviDropDownJsInterop.js`:
    - Attach the document click listener.
    - Remove the input element from the document without calling the release export.
    - Click the document.
    - The listener has removed itself, and no `.NET` call or console error happens.

- [ ] **Step 2: Run the checks and confirm they fail.**

- [ ] **Step 3: Implement.**
  - Record whether the focused item was fully inside the menu's visible box before the re-placement measured it. Afterwards, re-scroll only if it was.
  - Set `overscroll-behavior-y: contain` on the open menu, as an inline style next to the existing `max-height`.
  - Mirror the dropdown's `isConnected` check at the top of the date picker's document listener.

- [ ] **Step 4: Run the checks and the suite, and confirm they pass.** Add owner checklist lines for the menu on a short viewport and for wheel scrolling at the menu's end.

### Task 8: Editor focus styling and role tokens; the table select (§4)

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/Components/Editors/Wysiwyg/WysiwygEditor.razor`. This covers the code-view textarea and the four raw `--theme-primary-*` shades, such as :167.
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Editors/Wysiwyg/WysiwygEditorTests.cs`

**Interfaces:** none new. The rows-per-page `focus:ring-0` is Task 4's.

- [ ] **Step 1: Write the failing tests.**
  - `CodeView_TextareaUsesFieldBorderTokens`: switch to code view. The textarea's `ClassList` contains the same border classes as the editor surface (`border` and `border-(--theme-light-six)`), plus `focus:border-(--theme-light-six)` and `focus:ring-0`. It must not keep the forms plugin's focus border; check the built CSS if unsure.
  - `Editor_UsesRoleTokensOnly`: `RoleShadeGuard.ShouldUseRoleTokensOnly(cut.Markup)` holds with every popover opened that renders a raw shade today, including the link popover's Apply button.

- [ ] **Step 2: Run the tests and confirm they fail.**

- [ ] **Step 3: Implement.**
  - Give the textarea the field border tokens.
  - Its focus indicator is the shared outline. #136 added a base-layer rule that beats the forms plugin's transparent outline for raw inputs outside the field shell. Check in the built CSS that it reaches this textarea, and don't add an `outline-none`.
  - Replace each raw primary shade with its `ThemeRoleClasses.For(ThemeColorScheme.Primary)` equivalent:
    - `bg-(--theme-primary-seven)` becomes `Fill`;
    - `hover:bg-(--theme-primary-eight)` becomes `FillHover`;
    - `text-white` becomes `OnFill`;
    - any other shade maps to the role token with the same job.

- [ ] **Step 4: Run the suite and confirm it passes.** Add an owner checklist line: the code view shows the library focus outline and no blue border.

### Task 9: Review leftovers and docs (§4)

**Files:**
- Modify:
  - `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviMaterialInputBase.cs:628-632`, the `DiscardRejectedInput` XML doc
  - `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviAutoComplete.razor:330`, and any other Escape comment that says the script stops the event
  - `src/Maviray.Blazor.Components.Material/wwwroot/css/maviray.material.theme.css`:
    - `--animate-mavi-swing-rotate` at :240;
    - the keyframes `mavi-spinner-pulse` :243, `mavi-loader-equalizer` :253, `mavi-loader-grid` :265, `mavi-spinner-start-rotate` :275, `mavi-spinner-roller` :285 and `mavi-swing-rotate` :301.
    - Keep `mavi-skeleton-wave`.
  - `src/Maviray.Blazor.Components.Material/wwwroot/css/maviray.material.index.css:43` (`--font-lato`)
  - `docs/migration-1.0.md`: the focused-heading line and a Firefox note
  - `plugins/maviray-material/skills/material-css-styling/SKILL.md`: the Firefox note
- Test:
  - `tests/Maviray.Blazor.Components.Material.Tests/Theme/StylesheetTests.cs`
  - the input test class that holds the `ClearError` tests

**Interfaces:** none.

- [ ] **Step 1: Write the failing tests.**
  - `ClearError_NullableFieldAlreadyNull_ClearsTheError`. Take a nullable field, for example a `MaviInputNumber<int?>` bound to `null`, that shows an error, such as rejected text. After `ClearError()`:
    - the error text is gone;
    - `aria-invalid` is absent;
    - the bound value is still `null`.
  - `BuiltCss_HasNoDeadAnimations`. The built stylesheet, read through `LibraryStylesheet`, contains:
    - none of the six removed keyframe names;
    - not `--animate-mavi-swing-rotate`;
    - not `--font-lato`;
    - `mavi-skeleton-wave`.

- [ ] **Step 2: Run the tests and confirm they fail.** The `ClearError` test may pass at once. It is a gap test, so record that in the report and keep it.

- [ ] **Step 3: Implement.**
  - **`DiscardRejectedInput` doc:** it drops the rejected text and the error it caused, so the field shows its bound value again, and it does nothing when no text was rejected. Delete "Does nothing by default".
  - **AutoComplete comments:** the script cancels the browser default of Escape and Enter. A cancelled Escape keydown means the dialog sends no `cancel` event, so the dialog stays open. The event still propagates.
  - Delete the dead CSS.
  - **Migration guide:**
    - Correct the heading line: a heading that `FocusOnNavigate` focuses shows no outline, and both utilities and component-layer rules override the base-layer outline.
    - Add the Firefox note: link the library stylesheet after the app's.
  - Add the same Firefox note to the styling skill.

- [ ] **Step 4: Run the suite and the build, and confirm both pass.** Expected: 0 errors, only the NU1903 warnings, and the encoding unchanged.

### Task 10: The alert and the editor keep their own state (§5)

**Files:**
- Modify:
  - `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviAlert.razor`:
    - the markup at :3-50;
    - `HandleDismiss` :78;
    - `Display` :127 and :138;
    - `Hide` :148.
  - `src/Maviray.Blazor.Components.Material/Components/Editors/Wysiwyg/WysiwygEditor.razor.cs`:
    - the start-up loop :138-145;
    - `GetContentAsync` :184;
    - `RaiseContentChangedAsync` :234-246;
    - a new `OnParametersSet`.
  - `docs/migration-1.0.md`
  - `plugins/maviray-material/skills/maviray-blazor-components/references/feedback-overlays.md` (MaviAlert)
  - `plugins/maviray-material/skills/maviray-blazor-components/references/editors.md`
- Create: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviAlertTests.cs`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Editors/Wysiwyg/WysiwygEditorTests.cs`

**Interfaces:** none new. `Display`, `Hide`, `Content`, `ContentChanged`, `SetContentAsync` and `GetContentAsync` keep their signatures.

- [ ] **Step 1: Write the failing tests.**
  - `MaviAlertTests`:
    - `Display_DoesNotWriteParameters`:
      - Render with `Text = "p"`, `ThemeColorScheme = Info` and `ElementVariant = Outlined`.
      - Call `Display("T", "shown", ElementVariant.Filled, ThemeColorScheme.Alert)`.
      - The markup shows "T" and "shown" with Alert Filled classes.
      - `cut.Instance.Text` is still `"p"`, `ThemeColorScheme` is still `Info` and `Title` is still null.
    - `ParentRerenderWithSameParameters_KeepsDisplayedValues`: after that `Display`, re-render the parent with the same parameters. "shown" and the Alert classes stay.
    - `ParentChangesText_ReplacesShownText`: after `Display`, set `Text = "new"`. The alert shows "new".
    - `Hide_ThenParentRerender_StaysHidden`: `Hide()` and then a same-parameter re-render show nothing.
    - `Dismiss_ClearsShownTextNotParameters`: with `Dismissible`, click the close button. `OnDismiss` receives the id, the alert renders nothing, and `cut.Instance.Text` is still `"p"`.
  - `WysiwygEditorTests` use the existing module setup. Start-up is complete once `setHtml` has run.
    - `Edit_DoesNotWriteContentParameter`: with `Content = "<p>a</p>"`, call `OnEditorBlurAsync("<p>b</p>")`. `ContentChanged` receives `"<p>b</p>"`, and `cut.Instance.Content` is still `"<p>a</p>"`.
    - `SameEditTwice_RaisesContentChangedOnce`.
    - `ParentChangesContent_WritesItToTheSurface`: after start-up, set `Content = "<p>c</p>"`. `setHtml` is invoked with `"<p>c</p>"`, sanitized, and `ContentChanged` isn't raised.
    - `BoundEcho_WritesNothing`: blur `"<p>b</p>"`, then re-render with `Content = "<p>b</p>"`. No further `setHtml` call happens.
    - `UnboundRerender_KeepsTheEdit`: blur `"<p>b</p>"` without a binding, then re-render with the unchanged `Content = "<p>a</p>"`. No `setHtml` with `"<p>a</p>"` happens after start-up.

- [ ] **Step 2: Run the tests and confirm they fail.** Expected: `Text`/`Content` are overwritten, the parent change isn't written, and the echo dedupe compares against the parameter.

- [ ] **Step 3: Implement.**
  - **`MaviAlert`:**
    - Add private `_title`, `_text`, `_scheme` and `_variant`, plus one last-seen copy per parameter.
    - In `OnParametersSet`, each parameter replaces its shown value when it differs from its last-seen copy. The first render seeds all four.
    - The markup, the classes and the default icon read the shown values.
    - `Display`, `Hide` and `HandleDismiss` set only the private fields and `IsVisible`.
  - **`WysiwygEditor`:**
    - Add private `_html` (the editor's current sanitized HTML) and `_lastContent` (the last `Content` parameter seen).
    - `OnParametersSet` acts when `Content` differs from `_lastContent`:
      - record it;
      - if it also differs from `_html`, set `_html` to it, sanitized, and write it with `setHtml` once start-up is done. Before that, the start-up loop writes `_html`.
    - The start-up loop, `GetContentAsync` and the dedupe in `RaiseContentChangedAsync` read `_html`.
    - Nothing assigns `Content`.

- [ ] **Step 4: Run the suite and confirm it passes.** Then add migration lines:
  - "MaviAlert's `Display`/`Hide` no longer write `Title`, `Text`, `ThemeColorScheme` or `ElementVariant`; a parameter the parent changes still wins";
  - "WysiwygEditor no longer writes `Content`; a changed `Content` now replaces the editor's HTML".

  Update both skill docs.
