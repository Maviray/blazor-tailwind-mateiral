# MaviDrawer Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close #173. Add `MaviDrawer`, a modal side panel that behaves like `MaviDialog`, sharing one copy of the
code that opens and closes a native `<dialog>`.

**Architecture:**
- **Phase 1, refactor.** `ModalDialogController`, a new internal class, takes over the native-dialog handling that is
  private to `MaviDialog.razor` today. `MaviDialog` delegates to it, and nothing it renders or does changes.
- **Phase 2, the drawer.** `MaviDrawer` renders its own `<dialog>`, with a panel pinned to one side. It uses the
  controller and adds the close requests, `CanClose`, `Busy` and `OnClosed`. It reuses `maviDialogJsInterop.js`
  unchanged.
- **Phase 3, the rest.** A sample page, the docs and the skill, then a browser check in Chrome, Edge and Firefox.

**Tech Stack:** .NET 10 Razor class libraries, Tailwind CSS 4.3 (`starting:`, `transition-discrete`), bUnit 2,
xUnit v3, AwesomeAssertions, and headless browsers for the final check.

**Spec:** `docs/superpowers/specs/2026-12-14-mavi-drawer-design.md`. D1–D7 below refer to its decisions.

## Global Constraints

- **Branch.** Work on `feature/173-mavi-drawer`, which holds the spec.
  - Tasks don't commit, and nothing is pushed.
  - At the end, the controller proposes three commits and makes them only when the owner says so: the refactor, the
    drawer, and the sample with the docs. The design and this plan go in the first commit.
- **Commits.**
  - The subject is `#173 <imperative summary>`, and the message ends with
    `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  - Never write GitVersion's semver bump token in a commit message.
  - Stage explicit paths, never `git add -A`.
- **Encoding.** New `.cs` and `.razor` files are UTF-8 with a BOM, like their neighbours. Markdown has no BOM. Check
  `git diff --numstat` before committing: a count near a file's length means its line endings changed.
- **Commands.**
  - Tests: `dotnet test --project tests/Maviray.Blazor.Components.Material.Tests/Maviray.Blazor.Components.Material.Tests.csproj`,
    with `--filter-class "*<ClassName>"` for one class.
  - Build: `dotnet build Maviray.Blazor.Components.slnx --artifacts-path <scratch>/sln-artifacts --no-incremental`.
    Visual Studio may lock the samples' `bin` folders, so build to a scratch folder, and run the sample the same way.
- **The library's stylesheet.** A build regenerates `wwwroot/css/maviray.material.min.css` from the classes in the
  `.razor` and `.cs` files. The new classes have to reach it, and it gets committed with the drawer.
- **Unchanged.** `MaviDialog`'s parameters, methods, markup and behaviour; `maviDialogJsInterop.js`;
  `MaviToastLayer`; `docs/migration-1.0.md`.
- **Out of this plan.** The 1.2.0 changelog entry and the release PR, which needs the minor-bump keyword in its title.
  Both come after the merge, as usual.

## Review Focus

These are the inputs the spec implies but its acceptance list doesn't name, the ones most likely to bite an app.
Each has a test in its owning task.

1. **`CanClose` throws.** The drawer counts it as no, stays open, and the next request asks again. (Task 4)
2. **`Hide()` while `CanClose` is still deciding, then the answer `true` arrives.** `OnClosed` is raised once, not
   twice, and the drawer doesn't close a later opening. (Task 4)
3. **`Hide()`, then `Display()`, while an old request is still pending.** The new opening's own close requests are not
   blocked by the old one, and the old answer does nothing. (Task 4)
4. **A `MaviDialog` inside the drawer closes, or gets Escape.** The drawer doesn't ask `CanClose` and stays open. (Task
   5, and the browser check in Task 7)
5. **`Display()` straight after `Hide()`, while the panel is still sliding out.** The drawer opens again, modal,
   and slides in. (Task 7)

---

## Phase 1: Share the native-dialog handling

### Task 1: Extract `ModalDialogController` from `MaviDialog`

**Files:**
- Create: `src/Maviray.Blazor.Components.Material/Components/Feedback/ModalDialogController.cs`
- Modify: `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDialog.razor`
- Test, unchanged: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviDialogTests.cs`,
  `ToastsInDialogTests.cs` and `MaviToastLayerTests.cs`

**Interfaces:**
- Produces:

```csharp
internal sealed class ModalDialogController : IAsyncDisposable
{
    public ModalDialogController(
        IJSRuntime jsRuntime,
        MaviToastLayer toastLayer,
        Func<bool> isVisible,                  // the owner's visible state
        Func<ElementReference> dialog,         // the owner's @ref to its <dialog>
        Action requestRender,                  // the owner's StateHasChanged
        Action<JSException> onScriptFailure);  // the owner's log line

    public object ToastSection { get; }        // SectionId for the owner's <SectionOutlet>
    public bool OpenWithoutScript { get; }     // isVisible() and showModal failed: render open="open"
    public Task SyncAsync();                   // call at the end of OnAfterRenderAsync, every render
    public Task<bool> BrowserClosedAsync();    // call from @onclose; true = the browser closed a visible dialog by itself
    public ValueTask DisposeAsync();
}
```

- `BrowserClosedAsync` returns `false` when the controller is disposed, when the owner is hidden, when the dialog was
  never on screen, and when `isOpen` says the dialog is open again. Otherwise it marks the dialog off screen, removes
  the toast section from the layer, and returns `true`.
- The owner decides what a `true` means. `MaviDialog` runs its close button path when it isn't busy. When it is busy,
  the next render's `SyncAsync` calls `showModal` again, as today.

- [ ] **Step 1: Run the dialog's tests on the unchanged code, and record its markup**

Run: `dotnet test --project … --filter-class "*MaviDialogTests" --filter-class "*ToastsInDialogTests" --filter-class "*MaviToastLayerTests"`
Expected: all pass. This is the baseline.

Also record the markup. A throwaway test, which is not committed, writes `cut.Markup` to a scratch file for two
dialogs, each rendered as `MaviDialogTests.RenderDialog()` does:
- one opened with `Display("Delete item?")`;
- one opened after `showModal` failed.

- [ ] **Step 2: Move the code into `ModalDialogController`**

These members of `MaviDialog.razor` move into the controller, with their comments, and keep their logic:
- `_script` and `Script`;
- `_shownModal`, `_openWithoutScript`, `_syncing` and `_disposed`;
- `_toastSection` and `_toastSectionPushed`;
- `SyncToastLayer`, `SyncOpenStateAsync`, the check at the top of `HandleCloseAsync`, and `DisposeAsync`.

Two substitutions:
- `Visible` becomes `isVisible()`.
- `StateHasChanged()` in the fallback becomes `requestRender()`.

- [ ] **Step 3: Make `MaviDialog` delegate**

- `MaviDialog` creates the controller once, in `OnInitialized`, passing:
  - `() => Visible` and `() => _dialogRef`;
  - `StateHasChanged`;
  - its existing `LogScriptFailure`, with the same message.
- In the markup, `open="@(Visible && _openWithoutScript)"` becomes `open="@(_modal.OpenWithoutScript)"`.
  `<SectionOutlet SectionId="_toastSection" />` takes `_modal.ToastSection`.
- `OnAfterRenderAsync` calls `await _modal.SyncAsync()`.
- `HandleCloseAsync` becomes: if `await _modal.BrowserClosedAsync()` returns true and `!Busy`, run
  `HandleButtonClick(new MouseClickEventArgs(null) { Type = "close" }, DialogButtonClick.Close)`.
- `DisposeAsync` delegates to the controller.

- [ ] **Step 4: Run the same tests, unedited**

Run: the command from Step 1, and the throwaway test again.
Expected:
- all pass, with no test file changed (`git diff --name-only tests/` is empty);
- both markups are identical to Step 1's, apart from Blazor's generated ids.

Then delete the throwaway test.

- [ ] **Step 5: Run the full suite**

Run: the full test command.
Expected: all pass (2512 or more).

---

## Phase 2: The drawer

### Task 2: `DrawerSide` and the drawer's markup

**Files:**
- Create: `src/Maviray.Blazor.Components.Core/Enums/DrawerSide.cs`
- Create: `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDrawer.razor`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviDrawerMarkupTests.cs`

**Interfaces:**
- Produces:
  - `public enum DrawerSide { Right = 0, Left = 1 }` in `Maviray.Blazor.Components.Core.Enums`.
  - `MaviDrawer : MaviComponentBase, IAsyncDisposable` in `Maviray.Blazor.Components.Material.Components.Feedback`,
    with the parameters of spec D2, typed and defaulted exactly as its table says.
  - `Heading` is `[EditorRequired] string`. `Width` defaults to `"max-w-md"`, `BackgroundColor` to `"bg-white"`,
    `BackdropOpacity` to `BackdropOpacity.None`, `ZIndex` to `ZIndex.Forty`, and `CloseButtonTitle` to `"Close"`.
  - `public Task Display()` and `public Task Hide()`, which only set the visible state and render in this task. Task 3
    finishes them.
  - A `ModalDialogController _modal`, created in `OnInitialized` as `MaviDialog` creates its own (Task 1), with
    `() => _visible`, `() => _dialogRef`, `StateHasChanged` and `LogScriptFailure`. Task 2 uses only
    `_modal.ToastSection` and `_modal.OpenWithoutScript`. Task 3 adds the calls.
- Markup, per D4. Tests locate parts by this structure, so keep it:
  - `<dialog id="@Id">`, then one wrapper `<div data-mavi-backdrop>`, then one panel `<div>`, then the
    `<SectionOutlet>` after the wrapper.
  - The panel's children, in order: the header `<div>`, the body `<div>`, and the footer `<div>` only when
    `FooterContent` is set.
  - In the header: `<h2 id="{Id}-heading">` and, only with a non-blank `Description`,
    `<p id="{Id}-description">`, then the × as a
    `MaviButtonIcon Name="IconName.XMark" ElementVariant="ElementVariant.Text" Title="@CloseButtonTitle"`.
  - The body is `<div class="relative min-h-0 flex-1">`, holding two siblings. The first is the busy
    `MaviBackdrop`, with `Visible="Busy"`, `Opacity="BackdropOpacity.Lighten"`, `CenterContent="true"` and
    `ZIndex="ZIndex.BringOnTop()"`, holding a `MaviProgressCircular`. The second is the scroll box,
    `<div class="h-full overflow-y-auto …">@ChildContent</div>`. Because the backdrop sits outside the scroll box, it
    covers the visible body however far that box is scrolled.
- Classes, the exact values the tests pin:
  - **Dialog:**
    - always: `fixed inset-0 size-full max-h-none max-w-none overflow-hidden bg-transparent text-inherit
      not-open:hidden group/drawer`;
    - for the slide-out: `transition-[display,overlay] transition-discrete duration-500`;
    - `ZIndex.ToTailwindZIndexClass()`;
    - the `BackdropOpacity` tint: the same three classes as `MaviDialog.BackdropClass`.
  - **Wrapper:** `flex size-full`, plus `justify-end` for `Right` or `justify-start` for `Left`.
  - **Panel:**
    - always: `flex h-full w-full flex-col`, `Width`, `BackgroundColor`, `Class`, and the `Style` attribute;
    - the inner-edge border: `border-l` for `Right` or `border-r` for `Left`, plus
      `Tailwind.Theme.Colors.Border.THEME_DEFAULT_THREE_BORDER`;
    - the motion: `transition-transform duration-500 ease-in-out motion-reduce:transition-none`;
    - off-screen for `Right`: `starting:translate-x-full group-not-open/drawer:translate-x-full`;
    - off-screen for `Left`: `starting:-translate-x-full group-not-open/drawer:-translate-x-full`.
  - Combine with `CssManager.Combine`. Paddings, gaps and type sizes are the implementer's call (spec, "Left to the
    builder"), using `Tailwind.Theme.Typography`.
- Dialog attributes:
  - `aria-labelledby="{Id}-heading"`, and `aria-describedby="{Id}-description"` only with a description;
  - `data-close-on-backdrop="true"` only when `CloseOnBackdropClick` is on;
  - `open="@(_modal.OpenWithoutScript)"`;
  - `@oncancel` and `@onclose` handlers, empty until Task 3.

- [ ] **Step 1: Write the failing markup tests**

Use `RenderDrawer(Action<ComponentParameterCollectionBuilder<MaviDrawer>>? extra = null)`, which renders `Id = "drw"`,
`Heading = "Settings"` and `ChildContent` `<p>Body text</p>`. Then display the drawer.

```csharp
[Theory]
[InlineData(DrawerSide.Right, "justify-end", "border-l", "translate-x-full")]
[InlineData(DrawerSide.Left, "justify-start", "border-r", "-translate-x-full")]
public async Task Side_PinsThePanel_BordersItsInnerEdge_AndSlidesFromThatSide(DrawerSide side, string justify, string border, string offScreen)
// wrapper.ClassList contains justify; panel.ClassList contains [border, "border-(--theme-default-three)",
// "starting:" + offScreen, "group-not-open/drawer:" + offScreen]

[Fact] public async Task Width_DefaultsToMaxWMd_AndFillsNarrowScreens()       // panel has "w-full", "max-w-md"
[Fact] public async Task Width_IsTheGivenClass()                              // Width = "max-w-lg" -> "max-w-lg", no "max-w-md"
[Fact] public async Task Heading_NamesTheDrawer()                             // h2#drw-heading text "Settings"; dialog aria-labelledby "drw-heading"
[Fact] public async Task Description_DescribesTheDrawer_OnlyWhenGiven()       // without: no p#drw-description, no aria-describedby; with "Group settings": both, matching
[Fact] public async Task Footer_RendersOnlyWithFooterContent()                // panel.Children.Length == 2 without; == 3 with, last child contains the footer text
[Fact] public async Task NoShadow_ByDefault()                                 // no class on the panel starts with "shadow"
[Fact] public async Task Panel_DoesNotSlide_UnderReducedMotion()              // panel has "motion-reduce:transition-none"
[Fact] public async Task ClassAndStyle_GoOnThePanel_IdOnTheDialog()           // Class "shadow-xl", Style "color: red" on the panel; dialog.Id == "drw"
[Fact] public async Task ZIndex_DefaultsToForty()                             // dialog has ZIndex.Forty.ToTailwindZIndexClass(); ZIndex.Fifty -> its class instead
[Fact] public async Task CloseButton_IsTitledClose_ByDefault()                // dialog button[title=Close]; CloseButtonTitle "Schließen" -> button[title=Schließen]
[Theory] // the MaviDialog tints
[InlineData(BackdropOpacity.None, "backdrop:bg-transparent")]
[InlineData(BackdropOpacity.Lighten, "backdrop:bg-(--color-white)/70")]
[InlineData(BackdropOpacity.Darken, "backdrop:bg-(--color-black)/30")]
public async Task Backdrop_TakesTheOpacityTint(BackdropOpacity opacity, string backdropClass)
[Fact] public void ClosedDrawer_WithADisplayClass_StaysHidden()                // not displayed; Class "flex" -> dialog has "not-open:hidden"
[Fact] public async Task CloseOnBackdropClick_RendersTheFlag_OnlyWhenOn()     // data-close-on-backdrop absent by default, "true" when on
[Fact] public async Task Wrapper_IsMarkedAsTheBackdrop()                      // dialog.FirstElementChild has data-mavi-backdrop
[Fact] public async Task Busy_ShowsTheSpinnerOverTheBody_OutsideTheScrollBox() // Busy: body's first child is the backdrop and holds the spinner; ChildContent is in the second child, which has "overflow-y-auto"
[Fact] public void Stylesheet_HasTheSlideClasses()
// LibraryStylesheet.Minified() contains ClassSelector(...) for "starting:translate-x-full",
// "group-not-open/drawer:translate-x-full", "transition-discrete" and "motion-reduce:transition-none"
```

- [ ] **Step 2: Run them to verify they fail**

Run: `… --filter-class "*MaviDrawerMarkupTests"`
Expected: a compile failure, because `MaviDrawer` and `DrawerSide` don't exist yet.

- [ ] **Step 3: Add `DrawerSide` and `MaviDrawer`'s markup and parameters**

Follow the Interfaces block above.

- [ ] **Step 4: Run them to verify they pass**

Run: the same filter.
Expected: all pass. `Stylesheet_HasTheSlideClasses` needs the build to have regenerated `maviray.material.min.css`:
check that `git status` shows it modified.

---

### Task 3: Opening, closing and the script fallback

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDrawer.razor`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviDrawerTests.cs`

**Interfaces:**
- Consumes: `ModalDialogController` (Task 1) and the markup from Task 2.
- Produces, in `MaviDrawer`:
  - `Display()`, which does nothing when the drawer is open. Otherwise it sets visible, counts a new opening
    (`_opening++`) and renders.
  - `Hide()`, which does nothing when the drawer is closed. Otherwise it closes (below).
  - `private async Task CloseAsync()`, which sets not visible, renders, then invokes `OnClosed`. An exception from
    `OnClosed` is logged and doesn't escape.
  - `private Task RequestCloseAsync()`, which closes straight away in this task. Task 4 adds the rules.
  - `@oncancel` runs `RequestCloseAsync`.
  - The × runs `RequestCloseAsync`.
  - `@onclose` runs `RequestCloseAsync` when `BrowserClosedAsync()` returns true.
  - `OnAfterRenderAsync` calls `_modal.SyncAsync()`, and `DisposeAsync` delegates to it.
  - The `LogScriptFailure` message reads "The script of drawer {Id} failed; the drawer opens with the open attribute
    instead, on screen but not modal, so Tab can leave it and Escape doesn't close it".

- [ ] **Step 1: Write the failing tests**

Set up `DRAWER_MODULE` as `MaviDialogTests` sets up `DIALOG_MODULE`: same path, `JSInterop.SetupModule`. Record each
`OnClosed` call in a list.

```csharp
[Fact] public async Task Display_CallsShowModal_Once()                        // as MaviDialogTests.Display_RendersNativeDialogAndCallsShowModal
[Fact] public async Task Hide_CallsClose_AndRaisesOnClosedOnce()              // close invoked with the showModal element; OnClosed count 1
[Fact] public async Task DisplayOnOpen_AndHideOnClosed_DoNothing()            // showModal 1, close 0 after Display x2; Hide on closed -> OnClosed 0
[Fact] public async Task CloseButton_Closes_AndRaisesOnClosed()
[Fact] public async Task Cancel_Closes_AndRaisesOnClosed()                    // TriggerEventAsync("oncancel")
[Fact] public async Task BrowserClosedIt_Closes_AndRaisesOnClosed()           // TriggerEventAsync("onclose") with isOpen false
[Fact] public async Task OwnHide_ItsCloseEvent_RaisesNoSecondOnClosed()       // Hide then onclose -> OnClosed count 1
[Fact] public async Task FailingScriptImport_OpensWithTheOpenAttribute_AndLogs() // ImportFailingJsRuntime: open attr, Warning containing "drawer"
[Fact] public async Task DisposedWhileOpen_ClosesTheDialog_AndRaisesNoOnClosed() // DisposableJsModule: Calls "showModal","close"; OnClosed 0
[Fact] public async Task OnClosedThrows_IsLogged_AndTheDrawerOpensAgain()     // OnClosed throws: Hide doesn't throw, Error/Warning logged; Display -> showModal 2 calls
[Fact] public void Drawer_RendersNoRazorDirectiveAsAPlainAttribute()          // as the MaviDialog test: blazor:oncancel and blazor:onclose present
```

- [ ] **Step 2: Run them to verify they fail**

Run: `… --filter-class "*MaviDrawerTests"`
Expected: FAIL, because nothing calls `showModal` and `OnClosed` is never raised.

- [ ] **Step 3: Wire the drawer to the controller**

Follow the Interfaces block above.

- [ ] **Step 4: Run them, and the markup tests, to verify they pass**

Run: `… --filter-class "*MaviDrawerTests" --filter-class "*MaviDrawerMarkupTests"`
Expected: all pass.

---

### Task 4: Close requests: `CanClose` and `Busy`

**Files:**
- Modify: `src/Maviray.Blazor.Components.Material/Components/Feedback/MaviDrawer.razor`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/MaviDrawerCloseRequestTests.cs`

**Interfaces:**
- Consumes: `RequestCloseAsync`, `CloseAsync` and `_opening` from Task 3.
- Produces `RequestCloseAsync` with the rules of D3:
  - It returns at once when the drawer is not visible, when `Busy` is on, or when a request from this opening is
    pending (`_pendingOpening == _opening`).
  - With no `CanClose`, it closes.
  - Otherwise it records `_pendingOpening = _opening` and awaits `CanClose()`. An exception is logged and counts as
    `false`.
  - Afterwards it clears `_pendingOpening`, but only if it still equals the recorded opening. It closes only when the
    answer is `true`, the drawer is still visible and `_opening` is unchanged.
  - The drawer is not busy while `CanClose` runs.
- A browser-made close that is refused or ignored needs no code of its own: the drawer is still visible, so the next
  render's `SyncAsync` calls `showModal` again.

- [ ] **Step 1: Write the failing tests**

`CanClose` is a `TaskCompletionSource<bool>`-backed callback that counts its calls.

```csharp
[Fact] public async Task CanCloseNo_StaysOpen_NoOnClosed()                    // × -> CanClose 1 call, answer false; close 0, OnClosed 0
[Fact] public async Task CanCloseYes_Closes_OnClosedOnce()
[Fact] public async Task EveryRequestKind_AsksCanClose()                       // ×, oncancel, onclose (isOpen false): 3 calls over 3 openings
[Fact] public async Task Busy_IgnoresEveryRequest_WithoutAsking()             // Busy = true: ×, oncancel -> CanClose 0, close 0; Busy = false then × -> asks
[Fact] public async Task SecondRequest_WhileTheFirstIsPending_IsIgnored()     // × twice before answering -> CanClose 1 call
[Fact] public async Task NoSpinner_WhileCanCloseRuns()                        // during the pending request the busy backdrop isn't visible
[Fact] public async Task CanCloseThrows_CountsAsNo_AndTheNextRequestAsksAgain() // Review Focus 1: open, Warning logged, second × -> 2 calls
[Fact] public async Task HideWhilePending_ThenYes_OnClosedOnce()              // Review Focus 2: Hide, then answer true -> OnClosed 1, close 1
[Fact] public async Task HideAndDisplayWhilePending_OldAnswerDoesNothing_NewRequestAsks() // Review Focus 3: old answer true -> still open; × -> CanClose 2 calls
[Fact] public async Task BrowserClosedIt_Refused_ShowsModalAgain()            // onclose (isOpen false), answer false -> showModal 2 calls
[Fact] public async Task Hide_DoesNotAskCanClose()
```

- [ ] **Step 2: Run them to verify they fail**

Run: `… --filter-class "*MaviDrawerCloseRequestTests"`
Expected: FAIL, because `CanClose` is never asked and `Busy` is ignored.

- [ ] **Step 3: Implement the rules in `RequestCloseAsync`**

- [ ] **Step 4: Run every drawer test to verify they pass**

Run: `… --filter-class "*MaviDrawer*"`
Expected: all pass.

---

### Task 5: Toasts, and a dialog inside the drawer

**Files:**
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/ToastsInDrawerTests.cs`
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/Feedback/DialogInDrawerTests.cs`
- Modify `MaviDrawer.razor` only if a test fails.

**Interfaces:**
- Consumes: the drawer's `<SectionOutlet SectionId="@_modal.ToastSection">` from Tasks 2 and 3.
- The host is set up as in `ToastsInDialogTests`: a `CascadingValue<string>` holding the toastr and then the page's
  content. Here the content is a drawer, `Id = "drw"`, whose `ChildContent` holds a `MaviDialog` with `Id = "dlg"`.

- [ ] **Step 1: Write the tests**

```csharp
// ToastsInDrawerTests
[Fact] public async Task DrawerOpen_ToastsRenderInsideIt()                    // the region's closest dialog is "drw"; dialog#drw's last child is the region
[Fact] public async Task DrawerCloses_ToastsReturnInPlace()
[Fact] public async Task DialogOpenedOverTheDrawer_TakesTheToasts_AndGivesThemBack() // "dlg", then after its Hide "drw"
// DialogInDrawerTests
[Fact] public async Task DialogInsideTheDrawer_OpensAndCloses_DrawerStaysOpen() // dlg Display/Hide: drawer's close not invoked, drawer OnClosed 0, drawer CanClose 0
[Fact] public async Task DialogInsideTheDrawer_ItsCloseEvent_DoesNotCloseTheDrawer() // Review Focus 4: onclose on dialog#dlg, with isOpen true for the drawer -> drawer stays open, CanClose 0
```

- [ ] **Step 2: Run them**

Run: `… --filter-class "*ToastsInDrawerTests" --filter-class "*DialogInDrawerTests"`
Expected: all pass with the code from Tasks 1–4. If one fails, find the cause before changing code. The controller's
`isOpen` check is the guard for the close event.

- [ ] **Step 3: Run the full suite**

Run: the full test command.
Expected: all pass.

---

## Phase 3: Sample, docs and the browser check

### Task 6: Sample page, README and skill

**Files:**
- Create: `samples/Maviray.Blazor.Components.Samples.Material.Client/Pages/Surfaces/PageMaviDrawer.razor`
- Modify: `samples/Maviray.Blazor.Components.Samples.Material.Client/Services/SampleCircuitStateService.cs`, adding a
  menu entry after "Dialog": `Title = "Drawer"`, `Icon = "lni lni-sports"`, `NavigateTo = "PageMaviDrawer"`
- Modify: `README.md`, adding a row after `MaviDialog`:
  `` | `MaviDrawer` | Modal side panel that slides in from an edge, with a fixed header and footer | ``
- Modify: `plugins/maviray-material/skills/maviray-blazor-components/SKILL.md`:
  - an index row `` | Side panel / drawer | `MaviDrawer` | feedback-overlays | `` after the `MaviDialog` row;
  - `MaviDrawer` in the `…Components.Feedback` namespace row;
  - `MaviDrawer` next to `MaviDialog` wherever a sentence is true of both, such as the `MaviToastLayer` and script
    notes (`grep -n MaviDialog` lists them).
- Modify: `plugins/maviray-material/skills/maviray-blazor-components/references/feedback-overlays.md`, adding a section
  `## MaviDrawer  (`…Components.Feedback`, `MaviComponentBase`)` after `MaviDialog`'s. It covers:
  - the parameter table from D2, and `Display()`/`Hide()`;
  - the closing rules from D3;
  - toasts and dialogs over the drawer (D6);
  - the slide and reduced motion (D5);
  - the popup limitation (D7), with a link to #174.

**Sample content (spec, "Samples and docs"), modelled on `PageMaviDialog.razor`:**
- **A settings drawer:**
  - grouped fields, with a `MaviDropdown` as the last field of the body, for D7;
  - a Cancel/Save footer;
  - a `CanClose` that, while the form is dirty, asks through a `MaviDialog` inside the drawer whether to drop the
    changes.
- **Actions** in the drawer: one opens a `MaviDialog` over it, and one raises a toast. The page holds a `MaviToastr`
  if the layout doesn't.
- **Three variants:** a left drawer, a "Busy for 2 s" button, and a drawer with `Class="shadow-xl"`.

- [ ] **Step 1: Write the page, the menu entry and the docs**

- [ ] **Step 2: Build the solution**

Run: the build command.
Expected: `0 Warning(s)`, `0 Error(s)`.

---

### Task 7: Browser check

**Files:** none in the repo. Scripts go in the session's scratchpad.

- [ ] **Step 1: Run the sample app from a scratch output folder**

Run:
`dotnet run --project samples/Maviray.Blazor.Components.Samples.Material/Maviray.Blazor.Components.Samples.Material.csproj --launch-profile http --no-launch-browser --artifacts-path <scratch>/sample-artifacts`
Expected: it listens on `http://localhost:5089`. Open `/PageMaviDrawer`.

- [ ] **Step 2: Check in headless Chrome and Edge over CDP, and in Firefox over WebDriver BiDi**

Firefox no longer speaks CDP. Start it with `--remote-debugging-port` and use its BiDi session. For each browser,
record pass or fail for each line:

1. **Slide.** The panel slides in from the right, and from the left for the left drawer: its computed `translate`
   changes over about 500 ms. It slides back out on close, and the dialog stays displayed until the slide ends. Where
   a browser drops the slide-out, note it; D5 allows that.
2. **Reduced motion.** With `Emulation.setEmulatedMedia` `prefers-reduced-motion: reduce` (in Firefox, its pref), the
   panel doesn't slide.
3. **Focus.** Tab stays inside the drawer. Closing returns focus to the button that opened it.
4. **A dialog over the drawer.** Escape in it, and a backdrop click on it, close only that dialog. The drawer stays
   open and focus is back inside it.
5. **Layout.** The body scrolls while the header and footer stay put. At 360 px wide, the panel is as wide as the
   window.
6. **The dropdown.** The last-field `MaviDropdown` opens, and scrolling the body reaches every option (D7).
7. **Toasts.** A toast raised from the drawer shows inside it.
8. **Reopening.** `Display()` straight after `Hide()`, during the slide-out (Review Focus 5), leaves the drawer open,
   modal (`dialog.matches(':modal')`) and on screen.

Expected: every line passes, except a slide-out a browser drops. Stop the sample app afterwards, by its own process.

- [ ] **Step 3: Final verification**

- Run the full test suite: all pass.
- Run the build: no warnings.
- `git status` lists only the planned paths and `maviray.material.min.css`.
- `git diff --numstat` shows no line-ending rewrites.

- [ ] **Step 4: Propose the commits**

1. `#173 Share the native dialog handling between dialogs`: `ModalDialogController.cs`, `MaviDialog.razor`, the spec
   and this plan.
2. `#173 Add MaviDrawer, a modal side panel`: `DrawerSide.cs`, `MaviDrawer.razor`, the four drawer test files and
   `maviray.material.min.css`.
3. `#173 Add the drawer's sample page and docs`: the sample page, the menu, `README.md`, `SKILL.md` and
   `feedback-overlays.md`.

Commit on the owner's go-ahead. Push and open the PR only when asked.
