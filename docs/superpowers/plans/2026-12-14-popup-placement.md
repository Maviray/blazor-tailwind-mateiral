# Popup Placement Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close #174. The lists of `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`, and the calendar of
`MaviDatePicker`, are placed by a script from their field with fixed coordinates, so a scrolling box can't clip them.

**Architecture:**
- **One placement script.** A new module, `maviPopupPlacement.js`, holds the geometry of today's `positionMenu` plus
  the additions in D2. The three interop scripts import it and export thin wrappers: `placeMenu`/`releaseMenu` (same
  signatures as today), `placeListbox`/`releaseListbox` and `placeCalendar`/`releaseCalendar`.
- **One C# helper.** `PopupPlacement`, beside `OutsideClickListener`, runs the place and release steps once per
  showing. `MaviMenuPopup` and the four inputs use it.
- **Checked in a browser.** The drawer sample gets all four inputs, and a scratch script checks them in Chrome, Edge
  and Firefox, before the fix and after it.

**Tech Stack:** .NET 10 Razor class libraries, Tailwind CSS 4.3, bUnit 2, xUnit v3, AwesomeAssertions, ES modules,
and headless browsers for the browser check.

**Spec:** `docs/superpowers/specs/2026-12-14-popup-placement-design.md`. D1–D7 below refer to its decisions.

## Global Constraints

- **Branch.** Work on `feature/174-popup-placement`, which holds the spec.
  - Tasks don't commit, and nothing is pushed.
  - At the end, the controller proposes the commits in Task 6 and makes them only when the owner says so.
- **Commits.**
  - The subject is `#174 <imperative summary>`, and the message ends with
    `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  - Never write GitVersion's semver bump token in a commit message.
  - Stage explicit paths, never `git add -A`.
- **Encoding.** Each file keeps its own BOM and line endings; they vary in this repo. A new file copies its nearest
  sibling:
  - `PopupPlacement.cs` copies `OutsideClickListener.cs` (no BOM, CRLF);
  - `maviPopupPlacement.js` copies `maviMenuJsInterop.js` (BOM);
  - new test files copy `OutsideClickListenerTests.cs` (BOM).
  
  Check with `file`, and check `git diff --numstat` before committing: a count near a file's length means its line
  endings changed.
- **Commands.**
  - Tests: `dotnet test --project tests/Maviray.Blazor.Components.Material.Tests/Maviray.Blazor.Components.Material.Tests.csproj`,
    with `--filter-class "*<ClassName>"` for one class.
  - Build: `dotnet build Maviray.Blazor.Components.slnx --artifacts-path <scratch>/sln-artifacts --no-incremental`.
    Visual Studio may lock the samples' `bin` folders, so build to a scratch folder, and run the sample the same way.
- **The library's stylesheet.** A build regenerates `wwwroot/css/maviray.material.min.css` from the classes in the
  `.razor` and `.cs` files. It gets committed with the class change in Task 3.
- **Scripts fail softly.** Every call goes through `ScriptModule.TryRunAsync`. A failure is logged, never thrown, and
  the popup keeps the `absolute` placement its classes give it.
- **Unchanged.**
  - The public parameters of `MaviMenuPopup` and of the four inputs.
  - The signatures of `placeMenu(container, alignment)` and `releaseMenu(container)`.
  - `MaviDropDownMenuTests`, `MaviCssGridTableTests` and `MaviInMemoryTableTests` pass without edits.
- **Out of this plan.** The changelog entry and the release PR, after the merge as usual.

## Review Focus

These are the inputs the spec implies but its test list doesn't name, the ones most likely to bite an app. Each has a
test in its owning task.

1. **The calendar's day takes focus before the calendar is placed.** Focusing an element scrolls its scrolling box to
   it, so the drawer's body would jump to the calendar still placed by its classes. The placement goes first, as it
   does for the menu. (Task 5)
2. **The autocomplete opens before its results arrive.** Its list is in the markup only once results exist, so it is
   placed at the render that shows it, not at the keystroke that opened it. (Task 4)
3. **Options are chosen in an open multi-select.** The list stays open and re-renders. It is placed once per opening;
   later changes in size are the script's work. (Task 4)
4. **The popup's own transition animates the placement.** `ComboboxClasses.POPUP` has `transition-all`, which would
   fly the list in from the corner where it is measured, and lag it on every scroll. The list transitions colours
   only. (Task 3, and line 9 of the browser check)
5. **Typing in the autocomplete while its list is above the field.** Each change in the list's size places it again,
   without the browser's "ResizeObserver loop" error. (Line 4 of the browser check)

---

### Task 1: The sample's fields, and the browser check before the fix

**Files:**
- Modify: `samples/Maviray.Blazor.Components.Samples.Material.Client/Pages/Surfaces/PageMaviDrawer.razor`
- Modify: `samples/Maviray.Blazor.Components.Samples.Material.Client/Pages/Surfaces/PageMaviDialog.razor`
- Scratch, not in the repo: `<scratch>/popup-check.mjs`

**Interfaces:**
- Produces: the element ids the browser check uses: `drawer-visibility`, `drawer-topics`, `drawer-owner` and
  `drawer-review` on the drawer page, and `dialog-priority` in the dialog page's sample dialog.

- [ ] **Step 1: Add the fields to the drawer sample (D7)**

In the drawer's last section, "Privacy":
- Give the existing `MaviDropdown` `Id="drawer-visibility"`.
- After it, add three fields, each with `ElementSize.Small` and `Width="w-full"`:
  - a `MaviMultiSelect TItem="string" TValue="string"` with `Id="drawer-topics"` and `Label="Topics"`, bound to
    `Topics`, over 12 topics;
  - a `MaviAutoComplete TItem="string"` with `Id="drawer-owner"` and `Label="Owner"`, bound to `Owner`. Its `OnSearch`
    filters about 15 member names, case-insensitively, after `await Task.Delay(150)`, so the results arrive late, as
    from a server;
  - a `MaviInputDate TValue="DateTime?"` with `Id="drawer-review"` and `Label="Next review"`, bound to `ReviewDate`.
- Add to `GroupSettings`: `List<string> Topics { get; set; } = []`, `string? Owner` and `DateTime? ReviewDate`.
- Replace the comment above the section with one that says what happens now: the last fields' popups open above them
  when there is more room there, and the body doesn't cut them off.

In `PageMaviDialog.razor`'s sample dialog, after its button, add a `MaviDropdown TItem="string" TValue="string"` with
`Id="dialog-priority"`, `Label="Priority"`, `Items` `Low`, `Normal`, `High` and `Urgent`, bound to a page field
`_priority`.

- [ ] **Step 2: Write the browser check**

Copy the drivers from `<scratch>/drawer-check.mjs`: `cdpDriver`, `bidiDriver`, `waitFor`, `center` and `clickEl`. The
usage is the same: `node popup-check.mjs <chrome|edge|firefox> <browserPath> <outDir> <baseUrl>`.

Each line prints PASS or FAIL with its numbers. "Gap" is 4px for the lists and the menu, and 8px for the calendar.
Allow ±1px everywhere.

1. **Whole.** Open `/PageMaviDrawer` and its settings drawer, and scroll its body to the end. Then, for each of the four
   fields, open its popup (in Owner, by typing `a`) and check:
   - the popup's rectangle is inside the window;
   - `document.elementFromPoint`, 4px inside the popup's top and bottom edges, returns an element inside the popup.
2. **Side.** For each popup in line 1 whose room below is smaller than its height and whose room above is larger, the
   popup's bottom equals the field's outlined box top minus the gap.
3. **Follows.** With each popup open, scroll the body by 60px with `scrollBy`. Two animation frames later, the
   distance between the field and the popup is what it was.
4. **Autocomplete.** In the Owner field, type `a`, wait for the list, then type `n`.
   - The list shrinks, and its bottom stays at the field's top minus the gap.
   - No `error` event whose message mentions `ResizeObserver` reaches `window` while typing.
5. **Keyboard.** Make the window 1400×520 and open Topics, then press End.
   - The list is no taller than the room on its side.
   - The option named by `aria-activedescendant` lies fully inside the options list's visible box.
6. **Calendar at 360px.** Make the window 360px wide (CDP `Emulation.setDeviceMetricsOverride`, or the Firefox
   driver's width) and open Next review's calendar. Its rectangle lies within 0–360px across.
7. **Dialog.** On `/PageMaviDialog`, open the sample dialog, then Priority. The list passes line 1's two checks.
8. **Menu.** On `/PageMaviDropDownMenu`, open the first menu.
   - Its top equals its button's bottom plus 4px.
   - Its left edge equals the button's left edge.
9. **No fly-in.** Open the drawer's Visibility dropdown. Its rectangle in the first animation frame equals its
   rectangle two frames later.

Headless Firefox fires no focus events. Where a line depends on focus, dispatch it as `drawer-check.mjs`'s SYNTH_FOCUS
mode does.

- [ ] **Step 3: Run the check on the unchanged library**

Run the sample:
`dotnet run --project samples/Maviray.Blazor.Components.Samples.Material/Maviray.Blazor.Components.Samples.Material.csproj --launch-profile http --no-launch-browser --artifacts-path <scratch>/sample-artifacts`.
It listens on `http://localhost:5089`. Then run the check in Chrome.

Expected:
- lines 1–3 FAIL for the fields nearest the body's bottom, at least Owner and Next review, cut off at the body's
  bottom edge;
- line 8 PASSES;
- record the rest as the baseline in `<scratch>/popup-check-before.txt`.

Stop the sample by its own process.

---

### Task 2: Shared placement, and the menu moved onto it

**Files:**
- Create: `src/Maviray.Blazor.Components.Material/Components/Interop/PopupPlacement.cs`
- Create: `src/Maviray.Blazor.Components.Material/wwwroot/js/maviPopupPlacement.js`
- Modify: `src/Maviray.Blazor.Components.Material/Components/Menus/MaviMenuPopup.razor`
- Modify: `src/Maviray.Blazor.Components.Material/wwwroot/js/maviMenuJsInterop.js`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/PopupPlacementTests.cs`
- Test, unchanged: `MaviDropDownMenuTests.cs`, `MaviCssGridTableTests.cs`, `MaviInMemoryTableTests.cs`

**Interfaces:**
- Produces, in C#:

```csharp
namespace Maviray.Blazor.Components.Material.Components.Interop;

internal sealed class PopupPlacement
{
    // True from the moment a placement is sent until its release is sent. An owner's DisposeAsync sends the release
    // while this is true, with its other cleanups, before it awaits anything.
    public bool IsPlaced { get; }

    // Call after every render, with whether the popup is in the markup now.
    public Task SyncAsync(bool isShown, Func<Task<bool>> place, Func<Task> release);
}
```

- `SyncAsync` works as follows:
  - **Shown, and not yet tried in this showing:** sets `IsPlaced` to true, then awaits `place()`. A `false` result
    sets `IsPlaced` back to false, unless a later call has meanwhile sent a release or another placement. Keep a
    counter of calls to tell.
  - **Shown, and already tried:** does nothing. The popup is placed once per showing.
  - **Not shown:** the showing ends. If `IsPlaced`, it sets it to false, then awaits `release()`.

- Produces, in JavaScript (`maviPopupPlacement.js`):

```js
// options: { alignment = 'left', matchWidth = false, scroller = null, activeItem = null }
export function placePopup(anchor, popup, options = {})
export function releasePopup(anchor)
```

- `placePopup` takes over the work of today's `placeMenu` and `positionMenu`. It releases first, then places the popup
  at once, and keeps the cleanup on `anchor`, which outlives the popup. The options:
  - `alignment`: the anchor edge the popup lines up with: `'left'`, `'right'` or `'center'`.
  - `matchWidth`: the popup takes the anchor's width at every placement. Otherwise its width is measured once, from
    its classes, as `placeMenu` does today.
  - `scroller`: an element inside the popup that scrolls. See the cut below.
  - `activeItem`: a function that returns the item to keep in view. By default, the focused element inside the popup.
- **The gap.** Read once, in `placePopup`, with the popup's inline margin cleared: the larger of its computed top and
  bottom margins. That is 4px for the menu (`mt-1` or `mb-1`) and the lists (`mt-1`), and 8px for the calendar
  (`mt-2`) (D3).
- **Each placement** is today's `positionMenu`, with these changes:
  - Before measuring, it clears `scroller.style.maxHeight` along with the popup's. With `matchWidth`, it sets the
    width from the anchor.
  - **Sideways:** `left = Math.max(Math.min(left, viewportWidth - width), 0)`, where `viewportWidth` is
    `document.documentElement.clientWidth`. It is measured in the frame's coordinates, as `top` is (D2).
  - **The cut:** with a `scroller`, a popup taller than its room cuts the scroller by the excess:
    `scroller.style.maxHeight = max(scrollerHeight - (height - room), 0)px`. The scroller gets
    `overscrollBehaviorY = 'contain'`, and the popup gets no `maxHeight`. Without one, the popup is cut to its room as
    today.
  - **What scrolls** keeps its `scrollTop`, and its active item stays in view. The scroller does, or the popup when
    there is none, as `positionMenu` does for the menu today.
- **When it places again:**
  - on a window `scroll`, captured, ignoring scrolls inside the popup, as today;
  - on a window `resize`;
  - on a `ResizeObserver` that watches the anchor and the popup. Its callback schedules one placement with
    `requestAnimationFrame`, with at most one pending. A placement that changes the popup's size then doesn't raise
    the browser's "ResizeObserver loop" error.
  
  Every placement first checks that the anchor and the popup are both still connected. If either is gone, it releases
  instead.
- `releasePopup(anchor)` removes the listeners, disconnects the observer and cancels a pending frame.
- In `maviMenuJsInterop.js`:
  - `import { placePopup, releasePopup } from './maviPopupPlacement.js';`
  - `placeMenu(container, alignment)` finds the trigger and the menu as today and calls
    `placePopup(trigger, menu, { alignment })`.
  - `releaseMenu(container)` calls `releasePopup` on the same trigger.
  - `positionMenu`, `isFullyInView`, `scrollIntoView` and `MENU_GAP` move to the new module.

- [ ] **Step 1: Write the failing tests**

`PopupPlacementTests` is a plain xUnit class, with no renderer. Its `place` and `release` delegates record `"place"` and
`"release"` in a list. Tests, with what each asserts:

```csharp
NotShown_PlacesNothing                  // SyncAsync(false) → calls empty, IsPlaced false
Shown_PlacesOncePerShowing              // true, true → ["place"], IsPlaced true
Hidden_ReleasesWhatWasPlaced_AndShownAgainPlacesAgain
                                        // true, false, false, true → ["place", "release", "place"]
FailedPlacement_IsNotReleased_AndIsTriedAtTheNextShowing
                                        // place returns false: true, true, false, true → ["place", "place"], IsPlaced false
HiddenWhilePlacing_ReleasesAfterThePlacementWasSent
                                        // place pending (TaskCompletionSource): true, then false → ["place", "release"];
                                        // then place completes true → IsPlaced false
EarlierPlacementFailingLate_DoesNotForgetALaterOne
                                        // place #1 pending; false; true (place #2 → true); then #1 completes false →
                                        // IsPlaced true; false → ["place", "release", "place", "release"]
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test --project … --filter-class "*PopupPlacementTests"`
Expected: the build fails, because `PopupPlacement` doesn't exist.

- [ ] **Step 3: Implement `PopupPlacement`**

- [ ] **Step 4: Run them to see them pass**

Same command. Expected: 6 passed.

- [ ] **Step 5: Move `MaviMenuPopup` onto the helper**

- Replace `_placementTriedThisOpening`, `_placementSent`, `SyncPlacementAsync` and `ReleasePlacementAsync` with a
  `PopupPlacement` field.
- `OnAfterRenderAsync` calls `_placement.SyncAsync(_isOpen, …)` where it calls `SyncPlacementAsync` today.
  - The place delegate is today's `TryRunAsync` call, with its `_disposed` check inside the lambda.
  - The release delegate calls `releaseMenu` the same way, and also sends nothing once `_disposed`.
- `DisposeAsync` reads `_placement.IsPlaced` where it reads `_placementSent`.

- [ ] **Step 6: Run the menu's tests, unchanged**

Run: `dotnet test --project … --filter-class "*MaviDropDownMenuTests" --filter-class "*MaviCssGridTableTests" --filter-class "*MaviInMemoryTableTests"`
Expected: all pass, with no edits to the tests.

- [ ] **Step 7: Write `maviPopupPlacement.js`, and the menu script's wrappers**

- [ ] **Step 8: Check the menu in a browser**

Build the solution, run the sample, and run line 8 of the browser check in Chrome. Also collect the page's console
errors (CDP `Runtime.exceptionThrown` and `Log.entryAdded`).
Expected: line 8 passes, as in the baseline, and no module failed to import.

---

### Task 3: `MaviDropdown` placed by the script

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviFieldShell.razor` (the outlined box)
- Modify: `src/Maviray.Blazor.Components.Material/Components/Inputs/ComboboxClasses.cs` (`POPUP`)
- Modify: `src/Maviray.Blazor.Components.Material/wwwroot/js/maviDropDownJsInterop.js`
- Modify: `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviDropdown.razor`
- Modify: `src/Maviray.Blazor.Components.Material/wwwroot/css/maviray.material.min.css` (regenerated by the build)
- Modify: `tests/Maviray.Blazor.Components.Material.Tests/TestUtilities/ElementReferenceNames.cs`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Inputs/MaviDropdownPlacementTests.cs`

**Interfaces:**
- Consumes: `PopupPlacement`, `placePopup` and `releasePopup` (Task 2).
- Produces:
  - `MaviFieldShell`'s outlined box, the `div` with `Field.GetContainerClass()`, carries a `data-mavi-field`
    attribute (D4).
  - In `maviDropDownJsInterop.js`, after `import { placePopup, releasePopup } from './maviPopupPlacement.js';`:
    - `placeListbox(control)`:
      - the anchor is `control.closest('[data-mavi-field]')`;
      - the listbox is `document.getElementById(control.getAttribute('aria-controls'))`;
      - it returns if either is missing;
      - otherwise it calls `placePopup(anchor, listbox, { matchWidth: true, scroller: listbox.firstElementChild, activeItem })`,
        where `activeItem` returns the element named by the control's `aria-activedescendant`.
    - `releaseListbox(control)` calls `releasePopup(control.closest('[data-mavi-field]'))`.
  - `ComboboxClasses.POPUP` is
    `"absolute left-0 right-0 z-50 mt-1 rounded-md shadow-lg bg-(--color-white) border-2 transition-colors duration-200"`.
    `transform`, `transition-all`, `ease-out` and `origin-top` go (Review Focus 4).
  - The dropdown's list is shown when `_isOpen && !Disabled && !Readonly`, the markup's condition. Name it
    `IsListShown` and use it in the markup too. `MaviMultiSelect` has the same condition (Task 4).
  - `ElementReferenceNames` gains `public string NameOf(object? reference)`: the name, as the class already gives it,
    of the element a reference refers to. Tasks 4 and 5 use it too.

- [ ] **Step 1: Write the failing tests**

`MaviDropdownPlacementTests` uses `JSRuntimeMode.Loose` and `JSInterop.SetupModule(DROPDOWN_MODULE)`, and renders the
dropdown as `MaviDropdownKeyboardTests.RenderDropdown` does. It names references with `ElementReferenceNames.Track`
and `NameOf`; the trigger's name is its id. Tests:

```csharp
ClosedList_IsNotPlaced_AndOpeningPlacesItOnce
    // placeListbox empty; click the trigger → one call, one ElementReference argument naming the trigger;
    // cut.Render() while open → still one call
Closing_ReleasesIt_AndOpeningAgainPlacesItAgain
    // Escape → releaseListbox once, naming the trigger; open again → placeListbox twice
ClosedWhileTheScriptPlacesIt_IsReleased
    // placeListbox held (SetupVoid(..., _ => true)); open; Escape; complete → releaseListbox once
DisposedWhileOpen_SendsTheReleaseBeforeAwaitingAnything
    // releaseListbox and disposeDropdown held; open; DisposeComponentsAsync() not awaited →
    // releaseListbox already has one call; complete both; await
DisposedAfterClosingWhileTheScriptPlacesIt_NothingReachesTheDisposedModule
    // DisposableJsModule with placeListbox held, through ModuleJsRuntime; open; Escape; dispose; complete →
    // CallsAfterDispose empty; Renderer.UnhandledException not completed;
    // the placeListbox and releaseListbox calls, in order, are ["placeListbox", "releaseListbox"]
FailingPlacement_LeavesTheListPlacedByItsClasses_IsLogged_AndIsTriedAtTheNextOpening
    // placeListbox throws JSException; open → the listbox's ClassList contains "absolute"; a Warning is logged;
    // Escape → releaseListbox empty ("nothing was placed"); open → placeListbox twice
FieldBox_IsMarkedForTheScript
    // exactly one [data-mavi-field] in the markup, and it is the trigger's parent
List_TransitionsItsColoursOnly
    // open; the listbox's ClassList contains "transition-colors" and not "transition-all"
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test --project … --filter-class "*MaviDropdownPlacementTests"`
Expected: the build fails until `NameOf` exists; then every test fails, because nothing calls `placeListbox`, the box
carries no marker, and the list still has `transition-all`.

- [ ] **Step 3: Implement it**

- Make the class, marker and script changes in Interfaces.
- In `MaviDropdown.razor`, add a `PopupPlacement` field.
- `OnAfterRenderAsync` syncs it before the outside-click listener:
  `await _placement.SyncAsync(IsListShown, PlaceListAsync, ReleaseListAsync)`.
  - Both delegates go through `Script.TryRunAsync`, sending nothing once `_disposed`.
  - They pass `_triggerRef`.
- `DisposeAsyncCore` adds `releaseListbox` to its `Task.WhenAll` while `_placement.IsPlaced`.

- [ ] **Step 4: Run them to see them pass, then the suite**

Run the class, then the whole test project.
Expected: all pass. A test elsewhere that opens a dropdown in `Strict` mode would now fail on the unplanned
`placeListbox`. Set the call up there, as the test already does for `initializeDropdown`, and note it in the ledger.

- [ ] **Step 5: Check it in a browser**

Build, run the sample, and run the browser check's lines 1–3 for Visibility, and line 9, in Chrome.
Expected: they pass.

---

### Task 4: `MaviMultiSelect` and `MaviAutoComplete` placed by the script

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviMultiSelect.razor`
- Modify: `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviAutoComplete.razor`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Inputs/MaviMultiSelectPlacementTests.cs`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Inputs/MaviAutoCompletePlacementTests.cs`

**Interfaces:**
- Consumes: `PopupPlacement` (Task 2); `placeListbox(control)` and `releaseListbox(control)` (Task 3).
- The multi-select passes `_triggerRef`, and its list is shown when `_isOpen && !Disabled && !Readonly`.
- The autocomplete passes `_inputRef`. Its list is shown when `_isDropdownOpen && _options != null && !Disabled &&
  !Readonly`, the markup's condition.
- The autocomplete gains a `_disposed` flag, set first in `DisposeAsyncCore`. Its cleanup sends
  `disposeAutocompleteInput` and `releaseListbox` together with `Task.WhenAll`, before awaiting either. Today it awaits
  one call.

- [ ] **Step 1: Write the failing tests**

`MaviMultiSelectPlacementTests` copies the dropdown's setup:

```csharp
ClosedList_IsNotPlaced_AndOpeningPlacesItOnce        // as in Task 3, naming the trigger
Closing_ReleasesIt_AndOpeningAgainPlacesItAgain       // as in Task 3
ChoosingOptionsWhileOpen_DoesNotPlaceItAgain          // open; click two options → the list is still open,
                                                      // and placeListbox has one call (Review Focus 3)
DisposedWhileOpen_SendsTheReleaseBeforeAwaitingAnything
                                                      // as in Task 3
FailingPlacement_LeavesTheListPlacedByItsClasses_AndIsLogged
                                                      // placeListbox throws; open → the listbox's ClassList contains
                                                      // "absolute"; a Warning is logged
```

`MaviAutoCompletePlacementTests` opens the list as `MaviAutoCompleteTests` does, with its `FakeTimeProvider` and
debounce. Its `OnSearch` returns a `TaskCompletionSource`'s task:

```csharp
List_IsPlacedAtTheRenderThatShowsIt_NotBefore
    // type; advance past the debounce → placeListbox empty while the search is pending;
    // complete it with results → one call, naming the input (Review Focus 2)
NewResultsWhileOpen_DoNotPlaceItAgain
    // type again and complete a second search → still one call
Closing_ReleasesIt                                     // Escape → releaseListbox once, naming the input
DisposedWhileOpen_SendsBothCleanupsBeforeAwaitingAnything
    // focus (attaches initializeAutocompleteInput), open; hold releaseListbox and disposeAutocompleteInput;
    // dispose, not awaited → each has one call; complete both; await
FailingPlacement_LeavesTheListPlacedByItsClasses_AndIsLogged
    // placeListbox throws; open → the listbox's ClassList contains "absolute"; a Warning is logged
```

The spec's other two cases are not repeated here, nor in Task 5: a placement in flight when the popup closes, and a
call reaching a disposed module. Both belong to `PopupPlacement` and the `_disposed` check inside each delegate.
`PopupPlacementTests` pins the first, and the dropdown pins both through a component. These inputs pass the helper the
same delegates.

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test --project … --filter-class "*MaviMultiSelectPlacementTests" --filter-class "*MaviAutoCompletePlacementTests"`
Expected: they fail, because nothing calls `placeListbox`.

- [ ] **Step 3: Implement both, as Task 3 does for the dropdown**

- [ ] **Step 4: Run them to see them pass, then the suite**

Expected: all pass. Handle `Strict` tests as in Task 3, step 4.

- [ ] **Step 5: Check them in a browser**

Build, run the sample, and run lines 1–5 for Topics and Owner in Chrome.
Expected: they pass.

---

### Task 5: `MaviDatePicker` placed by the script

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/Components/Inputs/MaviDatePicker.razor`
- Modify: `src/Maviray.Blazor.Components.Material/wwwroot/js/maviDatePickerJsInterop.js`
- Modify: `tests/Maviray.Blazor.Components.Material.Tests/TestUtilities/ElementReferenceNames.cs`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Inputs/MaviDatePickerPlacementTests.cs`

**Interfaces:**
- Consumes: `PopupPlacement` and `placePopup`/`releasePopup` (Task 2); the `data-mavi-field` marker (Task 3).
- Produces:
  - The calendar's wrapper, `<div class="relative inline-block">`, gets `@ref="_wrapperRef"`. It stays in the markup
    while the calendar is closed, so the release can find it.
  - In `maviDatePickerJsInterop.js`, after the import:
    - `placeCalendar(wrapper)`:
      - the calendar is `wrapper.querySelector('[role="dialog"]')`;
      - the anchor is `wrapper.closest('[data-mavi-field]') ?? wrapper`. That is the date field's outlined box, or,
        for a `MaviDatePicker` used on its own, the wrapper itself (D4);
      - it calls `placePopup(anchor, calendar)`.
    - `releaseCalendar(wrapper)` calls `releasePopup` on the same anchor.
  - In `ElementReferenceNames`, an element without an id is named by its `role`, or else by its tag and `class`, for
    example `DIV relative inline-block`. Today such an element is named by its tag alone. No test relies on that
    (checked: the expected names are menu item texts and ids).
- `MaviDatePicker` gains a `_disposed` flag, set first in `DisposeAsync`.
- `OnAfterRenderAsync` syncs the placement first, before it focuses the day (Review Focus 1):
  `_placement.SyncAsync(_isOpen, …)`. The key script and the rest come after.
- `DisposeAsync` sends `releaseCalendar` with `disposeCalendarKeys` through `Task.WhenAll`.

- [ ] **Step 1: Write the failing tests**

`MaviDatePickerPlacementTests` renders `MaviInputDate<DateTime?>` as `MaviDatePickerTests.RenderDateInput` does, with
`JSRuntimeMode.Loose` and the date picker's module set up:

```csharp
OpeningPlacesTheCalendarOnce_BeforeItsDayTakesFocus
    // hold placeCalendar; click the calendar button → placeCalendar has one call, whose argument
    // NameOf(...) is "DIV relative inline-block"; no focus call yet;
    // complete it → the selected day gets the focus call
Closing_ReleasesIt_AndOpeningAgainPlacesItAgain
    // Escape on the day → releaseCalendar once; open → placeCalendar twice
DisposedWhileOpen_SendsTheReleaseBeforeAwaitingAnything
    // hold releaseCalendar and disposeCalendarKeys; open; dispose, not awaited → each has one call
FailingPlacement_LeavesTheCalendarPlacedByItsClasses_FocusesTheDay_AndIsLogged
    // placeCalendar throws; open → the dialog's ClassList contains "absolute"; the day still gets focus;
    // a Warning is logged; close and open → placeCalendar twice
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test --project … --filter-class "*MaviDatePickerPlacementTests"`
Expected: they fail, because nothing calls `placeCalendar`, and the wrapper is named `DIV`.

- [ ] **Step 3: Implement it**

- [ ] **Step 4: Run them to see them pass, then the suite**

Expected: all pass, including `MaviDatePickerTests` and every test that uses `ElementReferenceNames`.

- [ ] **Step 5: Check it in a browser**

Build, run the sample, and run lines 1–3 for Next review, and line 6, in Chrome.
Expected: they pass.

---

### Task 6: Docs, the full browser check, and final verification

**Files:**
- Modify: `plugins/maviray-material/skills/maviray-blazor-components/references/feedback-overlays.md`
- Modify: `plugins/maviray-material/skills/maviray-blazor-components/references/inputs-forms.md`
- Modify: `plugins/maviray-material/skills/maviray-blazor-components/references/layout-navigation.md`
- Modify: `plugins/maviray-material/skills/maviray-blazor-components/references/tables.md`

- [ ] **Step 1: Update the docs (D6)**

- **`feedback-overlays.md`.** Replace the "Limitation: popups near the bottom of the body" paragraph with one
  sentence: a `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete` or `MaviDatePicker` near the body's bottom opens
  its popup above the field when there is more room there, and the body never cuts it off.
- **`inputs-forms.md`.** Under "Selection inputs", before the first component, add one paragraph, worded like the
  menu's sentence in `layout-navigation.md`:
  - a small script places the open list from its field, where a scrolling container can't clip it;
  - the list opens below the field, or above it when there's more room there;
  - a list taller than its room is cut to that room and scrolls inside;
  - without the script, the list opens below the field, inside its container.
  
  Add the same, for the calendar, to `MaviInputDate` and `MaviDatePicker`.
- **`layout-navigation.md` and `tables.md`.** Their menu placement sentences also say that the menu is kept inside
  the window sideways.

- [ ] **Step 2: Run the browser check in all three browsers**

Run the sample, then `popup-check.mjs` in Chrome, Edge and Firefox. Keep each output in
`<scratch>/popup-check-after-<browser>.txt`.
Expected: all nine lines pass in each browser. Stop the sample by its own process.

- [ ] **Step 3: Final verification**

- Run the full test suite: all pass.
- Run the build: no warnings.
- `git status` lists only the planned paths and `maviray.material.min.css`.
- `git diff --numstat` shows no line-ending rewrites.

- [ ] **Step 4: Propose the commits**

1. `#174 Share one popup placement between the menu and the inputs`: `PopupPlacement.cs`, `PopupPlacementTests.cs`,
   `maviPopupPlacement.js`, `maviMenuJsInterop.js`, `MaviMenuPopup.razor`, the spec and this plan.
2. `#174 Place the inputs' popups where a scrolling box can't clip them`:
   - `MaviFieldShell.razor`, `ComboboxClasses.cs`, `MaviDropdown.razor`, `MaviMultiSelect.razor`,
     `MaviAutoComplete.razor` and `MaviDatePicker.razor`;
   - `maviDropDownJsInterop.js` and `maviDatePickerJsInterop.js`;
   - `ElementReferenceNames.cs`, the four placement test files and `maviray.material.min.css`;
   - any `Strict` test that needed the new call set up.
3. `#174 Add the inputs to the drawer sample and update the docs`: the two sample pages and the four reference docs.

Commit on the owner's go-ahead. Push and open the PR only when asked.
