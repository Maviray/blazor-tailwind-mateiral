# Popup placement in scrolling containers — Design

**Date:** 2026-12-14 · **Status:** approved · **Follows:** issue #174

## Intent

The lists of `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`, and the calendar of `MaviDatePicker`, open
below their field with plain `absolute` placement. Inside a box that scrolls or hides its overflow, a popup opened near
the box's bottom edge is cut off there. `MaviDrawer` (1.2.0) has such a box: its body scrolls between a fixed header
and footer, and its docs list the cut-off popups as a known limitation. `MaviMenuPopup` already solves the same problem
for menus, in `maviMenuJsInterop.js`. This change gives the four inputs the same placement.

## Goals

- An open popup shows whole inside a scrolling box, the drawer's body included. It is placed from its field with fixed
  coordinates, so the box can't clip it.
- It opens above the field when the room below is smaller than the popup and the room above is larger. A popup taller
  than its room is cut to that room and scrolls inside.
- It follows the field while the page or any box scrolls, and when the window resizes, until it closes.
- When the script can't load, the popup keeps today's `absolute` placement, and the failure is logged.
- One copy of the placement code, shared by the menu and the four inputs.

## Non-goals

- Closing or hiding a popup when its field scrolls out of its box's view. It keeps following the field, as the menu
  does.
- A parameter to choose the side, or to turn the placement off.
- Changing the public API of the menu or of the four inputs.

## Anti-goals

These would make the work a failure even if it technically works:

- A combobox list with two scroll areas, one inside the other, or a highlighted option the keyboard moves out of view.
- A popup that ends up out of reach where today the page can be scrolled to it: a calendar past the window's right
  edge, or a list running below the window's bottom.
- A popup shown above its field that drifts away from it when its content changes size.

## Constraints

- Blazor Server and WebAssembly. The scripts load through the existing `ScriptModule`, whose failures are logged and
  never thrown.
- A popup inside a modal `<dialog>` (`MaviDialog`, `MaviDrawer`) is in the top layer with it. A transformed ancestor,
  such as the drawer's panel while it slides, takes the viewport's place for fixed elements; the menu's code already
  allows for that.
- The cleanup is sent before the render that removes the popup reaches the browser, as the menu does, so no window
  listener outlives its popup.

## Approaches

1. **One shared placement script (chosen).** The menu's placement code moves into a new module that
   `maviMenuJsInterop.js`, `maviDropDownJsInterop.js` and `maviDatePickerJsInterop.js` import. A small C# helper runs
   the place and release steps for each input. One copy of the geometry; the menu's exported functions, and its tests,
   stay as they are.
2. **Copy `placeMenu` into the two other scripts.** Quicker to start, but three copies of the geometry to keep in step,
   and each copy still needs the additions in D2.
3. **CSS only** (fixed placement without measuring, or CSS anchor positioning). Fixed placement alone can't flip or
   follow scrolls. Anchor positioning would be a second mechanism beside the menu's tested script, with browser
   support to check and a fallback to keep.

The user chose approach 1.

## Design

**D1. A shared module.** `wwwroot/js/maviPopupPlacement.js` holds the geometry of today's `positionMenu`, generalised
to an anchor element, a popup element and options. It has no `JsInterop` suffix because .NET never calls it: the three
interop scripts import it. `placeMenu` and `releaseMenu` keep their names and arguments and call it.

**D2. Additions over the menu's placement**, each an option its caller sets:

- *Stays inside the window sideways.* A popup that would run past the window's right edge shifts left, never past the
  left edge. On for every popup, the menu included: a menu that runs off the edge is cut off today. (Our call.)
- *Matches the anchor's width* on every placement: the combobox lists, which today span the field. The menu and the
  calendar keep the width their classes give them, measured once, as the menu does today.
- *Cuts a scrolling element inside the popup.* A combobox cuts its options list, to the room less the popup's border
  and padding, and `MaxDropdownHeight` (or the autocomplete's `max-h-60`) stays the upper limit. The menu and the
  calendar cut the popup itself, as the menu does today.
- *Places again when the popup's size changes,* as when the autocomplete's list is filtered or its results arrive, so
  a popup above its field stays attached to it. The side is chosen again at each placement, as the menu already does
  on every scroll.

**D3. The gap** between the field and the popup is the popup's own top margin from its classes (`mt-1`, 4px, for the
lists; `mt-2`, 8px, for the calendar), so the script and the fallback agree. (Our call.)

**D4. Anchors.** A combobox list lines up with its field's outlined box, left and right edges, as today. The calendar
of `MaviInputDate` lines up with the left edge of the field's outlined box. A `MaviDatePicker` used on its own lines
up with its own wrapper, where it opens today.

**D5. A C# helper** beside `OutsideClickListener` runs the steps for each input:

- place once per opening, after the render that shows the popup;
- release on close;
- release in `DisposeAsync`, sent with the other cleanups before anything is awaited;
- a placement still on its way when the popup closes, or the component goes, is released after it, as
  `MaviMenuPopup` does;
- a failed placement is logged, and tried again at the next opening.

**D6. Docs.** The drawer's known-limitation note in
`plugins/maviray-material/skills/maviray-blazor-components/references/feedback-overlays.md` goes, and the inputs'
docs say how their popups are placed. The changelog entry is written at release time.

**D7. Sample.** The drawer page's form gets a `MaviMultiSelect`, a `MaviAutoComplete` and a `MaviInputDate` near the
bottom of its body, beside the existing dropdown, so all four inputs can be checked there.

## Tests

- bUnit, for `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete` and `MaviInputDate` (with its `MaviDatePicker`):
  - a closed popup is not placed, and opening places it once;
  - closing releases it, and opening again places it again;
  - disposing an open input releases it before anything else is awaited;
  - a placement in flight when the popup closes is released after it;
  - a script failure leaves the `absolute` classes in place and is logged.
- The menu's existing tests keep passing unchanged.
- A browser check in Chrome, Edge and Firefox, in the drawer's body and in a dialog:
  - a popup opened near the bottom shows whole, above its field when there is more room there;
  - it follows its field while the body scrolls;
  - the autocomplete's list, shown above its field, stays attached as typing shrinks it;
  - the keyboard keeps the active option in view in a list cut to its room;
  - the calendar stays inside a 360px-wide window.

## Left to the builder

- How the script finds the anchor and the popup: element references from .NET, or found from the control.
- The names of the module's functions and options, and of the C# helper.
- Whether `MaviMenuPopup` moves to the C# helper. Its tests must keep passing either way.
- The wording of the log messages.
- Whether the release is a patch or a minor version, decided at release time.
