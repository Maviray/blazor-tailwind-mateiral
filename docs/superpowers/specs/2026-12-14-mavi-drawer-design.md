# MaviDrawer — Design

**Date:** 2026-12-14 · **Status:** draft for review · **Follows:** issue #173

## Intent

An app built on the library has a page whose settings and actions keep growing. Today it has a Settings dialog with 13
fields and a small Actions menu, with more actions to come. The app wants one panel in their place. The panel slides in
from the right when Settings is pressed, holds the settings in groups along with the action buttons, and lets an action
open a `MaviDialog` of its own over the panel. Until a release ships the drawer, the app keeps its dialog and its menu.

The library has `MaviDialog` but no drawer. This design adds `MaviDrawer`, a modal side panel that behaves like
`MaviDialog` and shares its machinery. The look to follow is the "Empty" drawer of Tailwind Plus's Drawers page, plus
the footer that stays put in that page's form drawers.

## Goals

- A modal drawer that keeps focus inside itself, makes the page behind it inert and returns focus when it closes, as
  `MaviDialog` does, with the same fallback when its script can't load.
- The app can refuse a close request (×, Escape, backdrop click), for example to keep unsaved changes or to ask before
  dropping them. `Hide()` always closes.
- A `MaviDialog` opened from inside the drawer shows above it, and closing that dialog leaves the drawer open with focus
  back inside it.
- Toasts show inside the drawer while it is the topmost open overlay.
- One copy of the code that opens and closes a native dialog, shared by `MaviDialog` and `MaviDrawer`.

## Non-goals

- A non-modal drawer, a drawer from the top or bottom, swipe gestures, or a drawer that pushes the page aside.
- A drawer opened from inside another drawer. It may work, but it is not designed or tested.
- A `ThemeColorScheme` parameter. The issue doesn't ask for one; the × and the spinner use the default role.
- Changing `MaviDialog`'s API or behaviour.
- A `Visible` parameter or `@bind-Visible`. The drawer opens and closes through `Display()` and `Hide()`, as the
  dialog does.
- Keeping the popups of `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete` and `MaviDatePicker` in view inside the
  drawer's body (D7). That is issue #174, in its own PR.

## Anti-goals

These would make the work a failure even if it technically works:

- `MaviDialog` behaves differently after the shared code is extracted. Its tests and the toast tests must pass
  unchanged.
- A drawer the user can't leave: Escape and the × must always ask to close, unless the drawer is busy or the app says
  no.
- Markup copied from Tailwind Plus. Its license, as we understand it, doesn't allow redistributing its code in a
  component library. The drawer matches the look with its own markup.
- Motion for users who asked for less of it.

## Constraints

- **Codebase.**
  - `MaviDialog` (`Components/Feedback/MaviDialog.razor`) renders a native `<dialog>` that `DialogScript`
    (`maviDialogJsInterop.js`) opens with `showModal()`. If the script fails, the dialog renders with the `open`
    attribute: on screen and usable, not modal.
  - The open-state sync, the fallback, the check that tells the dialog's own close from one the browser made, the
    toast section and its place on `MaviToastLayer`, and disposal all live as private members of `MaviDialog.razor`.
  - `MaviDialogBase` carries `MaviDialogBaseParameters`, `DialogButtonClick` and the `Display(...)` overloads with
    callbacks. The drawer doesn't use any of them.
  - The script cancels the `cancel` event's default, so .NET decides whether to close. A backdrop click sends the
    same `cancel` event, but only when the dialog carries `data-close-on-backdrop="true"` and the press and release
    both land on the dialog itself or on its own element marked `data-mavi-backdrop`.
  - `MaviToastr` renders its toasts into `MaviToastLayer.Top`, the section of the topmost open dialog.
  - The library's stylesheet sets every transition to 0.01ms under `prefers-reduced-motion: reduce`, except for
    elements marked `data-mavi-motion="essential"`.
  - Nothing in the library uses `@starting-style` or discrete transitions yet. Tailwind 4.3 has the `starting:` variant
    and the `transition-discrete` utility.
  - The three comboboxes (`ComboboxClasses.POPUP`) and `MaviDatePicker` open their popup with plain `absolute`
    positioning below the field. A container that scrolls cuts off a popup that reaches past its bottom edge. Only
    `MaviMenuPopup` places itself with fixed coordinates (`maviMenuJsInterop.js`).
- **Packages.** The Tailwind package has no components, so the drawer is Material only.
- **Release.** A new public component makes the next release a minor one, 1.2.0. The release PR needs the minor-bump
  keyword that `GitVersion.yml` documents; a plain develop-to-main merge computes a patch.

## Approaches

- **A. Extract the shared dialog machinery into one internal class used by both components (chosen).** It changes
  `MaviDialog`'s insides but not its behaviour, which its 25 tests and the 13 toast-in-dialog tests guard. There is
  then one copy of the timing-sensitive code: Blazor Server disposal during awaits, a close event arriving after the
  dialog opened again on WebAssembly, and the toast hand-off.
- **B. Copy that code into `MaviDrawer`.** It leaves `MaviDialog` untouched and is quicker. But two copies of subtle
  code have to stay in step, and a fix to one is easy to miss in the other.
- **C. Make the drawer a variant of `MaviDialog`.** It brings back `MaviDialogBaseParameters`, with its Confirm and
  Cancel buttons and `DialogButtonClick`, which the drawer's API leaves out. Ruled out.

The owner chose A on 2026-12-14.

## Decisions

### D1. A shared internal class for native modal dialogs

- A new `internal sealed` class in `Components/Feedback`, `ModalDialogController` (the name is the builder's call),
  takes over everything `MaviDialog` does to keep a native `<dialog>` in step with the component:
  - the `DialogScript` and its failure logging, through a callback the component supplies;
  - `showModal` after a render that made the component visible, and `close` after one that hid it, one sync at a time,
    reading the state again after each await;
  - the fallback: when `showModal` fails, the component renders the `open` attribute until it is hidden, and the next
    display tries the script again;
  - the `close` event check: a close the component made needs nothing; a close the browser made by itself while the
    component is visible is reported to the component, after `isOpen` confirms the dialog is really closed;
  - the toast section: its id, pushing it on `MaviToastLayer` once the dialog is on screen and removing it once it
    isn't;
  - disposal: remove the toast section, close a dialog that `showModal` opened, then dispose the module.
- The component keeps the decisions: whether it is visible, whether it is busy, and what a close request does.
- `MaviDialog` delegates to the controller. Its markup, parameters, public methods and behaviour don't change, and its
  existing tests pass without edits.
- `maviDialogJsInterop.js` is reused unchanged.

### D2. Public API

`MaviDrawer : MaviComponentBase`, in `Maviray.Blazor.Components.Material.Components.Feedback` next to `MaviDialog`, so
one `@using` covers both.

| Parameter | Type | Default | Purpose |
|---|---|---|---|
| `Heading` *(EditorRequired)* | `string` | — | The heading. It names the drawer through `aria-labelledby`. Not `Title`, which `MaviComponentBase` already has. |
| `Description` | `string?` | — | A line under the heading. It describes the drawer through `aria-describedby`. |
| `Side` | `DrawerSide` | `Right` | The edge the drawer is pinned to: `Right` or `Left`. |
| `Width` | `string` | `"max-w-md"` | A Tailwind max-width class. The drawer is full width up to it, so it fills narrow screens. |
| `BackgroundColor` | `string` | `"bg-white"` | The panel's background class, as on `MaviDialog`. |
| `BackdropOpacity` | `BackdropOpacity` | `None` | The `::backdrop` tint, as on `MaviDialog`; transparent by default. |
| `CloseOnBackdropClick` | `bool` | `false` | A click on the backdrop asks to close. |
| `ZIndex` | `ZIndex` | `Forty` | The stacking order. It matters only without the script: an open modal dialog is in the top layer. |
| `CloseButtonTitle` | `string` | `"Close"` | The ×'s title and accessible name. |
| `Busy` | `bool` | `false` | Shows a spinner over the body, and ignores close requests. |
| `CanClose` | `Func<Task<bool>>?` | — | Answers a close request. No callback means every request closes. |
| `OnClosed` | `EventCallback` | — | Raised once each time the drawer closes. |
| `ChildContent` | `RenderFragment?` | — | The body. |
| `FooterContent` | `RenderFragment?` | — | The footer. Without it there is no footer. |

Plus `Id`, `Class` and `Style` from `MaviComponentBase`. Methods: `Task Display()` and `Task Hide()`.

- `DrawerSide` is a new enum in `Maviray.Blazor.Components.Core.Enums`, with `Right = 0` and `Left = 1`.
  `HorizontalPosition` has a `Center` that a drawer can't use.
- `Heading` is `[EditorRequired]` because a dialog without a name is announced as a bare "dialog". A missing heading is
  then a compiler warning in the app.
- `Id` goes on the `<dialog>`. `Class` and `Style` go on the panel, so a consumer can add a shadow through `Class`, as
  the issue asks.

### D3. Closing

- **Close requests** come from the ×, from Escape (the dialog's `cancel` event), from a backdrop click when
  `CloseOnBackdropClick` is on, and from a close the browser made by itself (D1), such as Chrome's second Escape.
- A request is ignored while `Busy` is on, or while an earlier request still waits for `CanClose`.
- Otherwise, with no `CanClose` the drawer closes. With `CanClose`, the drawer awaits it and closes only when it
  answers `true`.
- **While `CanClose` runs, the drawer is not busy** and shows no spinner, because the app may open a confirmation
  `MaviDialog` from it.
- An answer counts only for the opening it was asked in. If `Hide()` closed the drawer meanwhile, or it closed and
  opened again, a late answer does nothing.
- If the browser closed the dialog by itself and the request is refused or ignored, the drawer opens again after the
  next render, as `MaviDialog` does while it is busy.
- **`Hide()` always closes**, without asking `CanClose`. `Display()` on an open drawer and `Hide()` on a closed one do
  nothing.
- **`OnClosed`** is raised once per close, whatever closed it, in the step that hides the drawer. It is not raised when
  the drawer is disposed while open.
- An exception from `CanClose` or `OnClosed` is logged and the drawer stays usable; a failed `CanClose` counts as no.

### D4. Layout

```text
<dialog id=Id aria-labelledby=Id-heading aria-describedby=Id-description (only with Description)
        data-close-on-backdrop (only when CloseOnBackdropClick)>   fills the viewport, transparent
  <div data-mavi-backdrop>                                          fills the dialog; the panel sits at Side
    <div panel: full height, w-full + Width, BackgroundColor, 1px border on the inner edge, Class, Style>
      header   h2#Id-heading (Heading), p#Id-description (Description), × (MaviButtonIcon XMark, CloseButtonTitle)
      body     ChildContent; scrolls on its own; the busy spinner covers its visible area, also when scrolled
      footer   FooterContent, only when given; stays at the bottom
    </div>
  </div>
  <SectionOutlet> for toasts, after the wrapper, as in MaviDialog
</dialog>
```

- The panel is a column. The header and footer keep their height; the body takes the rest and scrolls.
- The inner edge is the panel's left edge for `Right` and its right edge for `Left`. Its border is 1px of
  `--theme-default-three` (`Tailwind.Theme.Colors.Border.THEME_DEFAULT_THREE_BORDER`). There is no shadow class.
- The area beside the panel is the wrapper, marked `data-mavi-backdrop`, so the script's backdrop click works as in
  `MaviDialog`.
- A closed drawer stays hidden even when `Class` sets a display (`not-open:hidden`, as on `MaviDialog`).
- Spacing and type follow the existing dialog and the theme tokens. The exact paddings are the builder's call, matched
  to the reference by eye.

### D5. Motion

- The panel slides in from its edge when the drawer opens and back out when it closes: `transform`, about 500 ms,
  ease-in-out.
- In: the panel's `@starting-style` (`starting:`) is off-screen on its side, so it slides in when `showModal`, or the
  fallback's `open` attribute, displays the dialog.
- Out: the closed state places the panel off-screen on its side. The dialog transitions `display` and `overlay`
  discretely (`transition-discrete`) for as long as the slide, so it stays on screen until the panel has left.
- Browsers without discrete transitions, or without `overlay`, may drop the dialog sooner. The drawer then closes
  without the slide or the backdrop, and still works.
- Under `prefers-reduced-motion: reduce` it doesn't slide: `motion-reduce:transition-none` on the panel, on top of the
  stylesheet's own rule.
- Focus returns, and `OnClosed` is raised, when the drawer closes, not when the slide ends.

### D6. Toasts, and a dialog over the drawer

- The drawer pushes its toast section on `MaviToastLayer` through the controller (D1), exactly as `MaviDialog` does.
- A `MaviDialog` inside the drawer's content is a descendant of the drawer's `<dialog>`. `showModal` puts it above the
  drawer in the top layer, and its section goes on the layer above the drawer's.
- When it closes, the browser returns focus to the control in the drawer that opened it. The toasts move back into
  the drawer.
- Its Escape and backdrop clicks must not count as the drawer's. The script's backdrop check already tells the two
  apart. The `isOpen` check (D1) stops a stray `close` event from closing the drawer. A browser test confirms both
  (Acceptance).

### D7. Popups inside the body (owner, 2026-12-14)

- The drawer ships as designed: its body scrolls on its own, between a fixed header and footer.
- A combobox or date picker near the bottom of the body opens its popup cut off at the body's bottom edge, just above
  the footer. The user scrolls the body to reach the rest of the popup.
- The drawer doesn't work around this. Keeping those popups in view everywhere is issue #174, in its own PR, which can
  land before the app moves to the drawer.
- The skill's `feedback-overlays.md` section on the drawer states the limitation and links #174 until that issue ships.
- The sample's settings drawer includes a `MaviDropdown` near the bottom of the body, so the browser check sees it.

## Samples and docs

- **Sample page:** `samples/…Samples.Material.Client/Pages/Surfaces/PageMaviDrawer.razor`, next to `PageMaviDialog`,
  linked from the menu in `SampleCircuitStateService.cs`. It shows:
  - a settings drawer with grouped fields, a Cancel/Save footer and a `CanClose` that asks before dropping changes;
  - an action that opens a `MaviDialog` over the drawer, and one that raises a toast;
  - a left drawer, a busy state, and a drawer with a shadow added through `Class`.
- **README.md:** a `MaviDrawer` row in the component table.
- **Skill** (`plugins/maviray-material/skills/maviray-blazor-components/`):
  - a row in `SKILL.md`'s index;
  - `MaviDrawer` in its namespace table;
  - a section in `references/feedback-overlays.md` with the parameters, methods, closing rules and the popup
    limitation (D7).
- **CHANGELOG.md:** an "Added" entry in the 1.2.0 release, written with the release, as usual.
- `docs/migration-1.0.md` is not changed. It covers moving to 1.0, not later additions.

## Acceptance

- **Refactor.** `MaviDialogTests` and `ToastsInDialogTests` pass without edits. `MaviDialog`'s rendered markup is
  unchanged.
- **Markup tests** (bUnit):
  - the side and width classes, and the inner-edge border for each side;
  - the heading's id matches `aria-labelledby`, and the description's matches `aria-describedby` only when there is
    one;
  - the footer renders only with `FooterContent`;
  - no shadow class by default, and the `--theme-default-three` border;
  - `motion-reduce:transition-none` on the panel;
  - `Class` and `Style` on the panel, and `Id` on the dialog.
- **Behaviour tests** (bUnit, with the dialog module set up as in `MaviDialogTests`):
  - `Display()` calls `showModal` and `Hide()` calls `close`;
  - the ×, `cancel` and a close the browser made ask `CanClose`, and the drawer stays open on no;
  - all three are ignored while `Busy`, and while a request is pending;
  - a late `CanClose` answer after `Hide()` does nothing;
  - `OnClosed` is raised once per close, and not on disposal;
  - the script's failure falls back to the `open` attribute;
  - toasts move into the drawer while it is open, and to a `MaviDialog` opened over it.
- **Nested dialog** (bUnit): a `MaviDialog` inside the drawer opens and closes, and the drawer stays open.
- **Browser check** in Chrome, Edge and Firefox, on the sample page:
  - slides in and out from each side, and doesn't slide under reduced motion;
  - focus stays inside and returns to the opener;
  - Escape and a backdrop click in a dialog over the drawer close only that dialog;
  - the body scrolls with the header and footer fixed;
  - the drawer is full width on a narrow window;
  - a `MaviDropdown` near the bottom of the body opens, and scrolling the body reaches every option (D7).
- The solution builds with no warnings, and the full test suite passes.

## Left to the builder

- The controller's name and exact members, as long as D1's responsibilities hold.
- Paddings, gaps and type sizes, matched to the reference and the existing dialog.
- The exact Tailwind classes for the slide and the discrete transitions.
- How the tests are split across files, one type per file.
