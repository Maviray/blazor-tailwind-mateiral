# Feedback & Overlays

Alerts, toasts, dialogs, drawers, backdrops, skeletons, progress indicators, spinners. Namespace:
`…Components.Feedback` (`MaviAlert`, `MaviBackdrop`, `MaviDialog`, `MaviDrawer`, `MaviSkeleton`,
`MaviProgressCircular`, `MaviProgressLinear`, `MaviToastr`, `MaviToastNotification`);
the spinners are in `…Components.Spinner`.

Several of these are **imperatively driven** — hold an `@ref` and call methods.

---

## MaviAlert  (`MaviComponentBase`)

Inline alert banner with icon, title, body, and optional dismiss button. Hidden
until shown via a method (or after `Display`).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Bold heading (base `Title`). |
| `Text` | `string?` | — | Body text. |
| `Icon` | `string?` | — | Your own icon font class; unset draws a bundled icon for the scheme. |
| `Dismissible` | `bool` | `false` | Show the close (✕) button. |
| `OnDismiss` | `EventCallback<string>` | — | Fires with the alert `Id` on dismiss. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color; Success/Info/Warning/Alert pick their own default icons. |
| `ElementVariant` | `ElementVariant` | `Filled` | `Filled` (role fill + on color), `Outlined` (text token for text and border), `Text` (tonal pair). |

**Methods (via `@ref`):**
- `Task Display(string? title, string? text)`
- `Task Display(string? title, string? text, ElementVariant variant, ThemeColorScheme colorScheme)`
- `Task Hide()`

`Display`, `Hide` and the dismiss button change only what the alert shows; they never write
`Title`, `Text`, `ThemeColorScheme` or `ElementVariant`, so a parent re-render keeps what
`Display` showed. A parameter the parent changes replaces the matching shown value.
`Display(title, text)` shows the alert's configured `ThemeColorScheme` and
`ElementVariant`, whatever an earlier four-argument `Display` showed.

```razor
<MaviAlert @ref="_alert" ThemeColorScheme="ThemeColorScheme.Success" Dismissible="true" />
@code {
    private MaviAlert _alert = default!;
    async Task Saved() => await _alert.Display("Saved", "Your changes were saved.");
}
```

---

## MaviToastr  (`…Components.Feedback`, `MaviComponentBase`)

Needs `@using Maviray.Blazor.Components.Material.Components.Feedback`
(the component and the `MaviToastNotification` record).

Renders a fixed-position stack of toast notifications from a list the parent
owns. It handles auto-dismiss timing and raises `OnClose`; **the parent removes
the item from its list**. Toasts are described by the immutable record
`MaviToastNotification`.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Notifications` *(required)* | `IReadOnlyList<MaviToastNotification>` | empty | The toasts to show (parent-owned). |
| `Position` | `ElementRelativePosition` | `CenterTop` | `CenterTop/CenterBottom/TopLeft/TopRight/BottomLeft/BottomRight`. |
| `AutoDismiss` | `bool` | `true` | Schedule dismissal for toasts with a `Duration`. |
| `NewestOnTop` | `bool` | `true` | Ordering. |
| `MaxVisible` | `int` | 5 | Max shown at once (0 = unlimited). |
| `OnClose` | `EventCallback<string>` | — | Fires with the toast `Id` on close/timeout — parent must remove it. |

`MaviToastNotification` (record):
`Id, Title, Message, ThemeColorScheme = Default, ElementVariant = Filled,
ElementSize = Regular, CreatedAt = default, TimeSpan? Duration = null,
Closable = true, ShowProgress = true`. A `Duration` enables the timed progress
bar and auto-dismiss.

**Timing.** Each toast has its own timer, which starts only when the toast is
shown (toasts waiting beyond `MaxVisible` don't expire unseen). Hovering over a
toast, or focusing something inside it, pauses its timer and progress bar;
leaving resumes them with the time that was left. The timers use the
`TimeProvider` registered in DI, else `TimeProvider.System`.

**Inside a dialog.** An open `MaviDialog` or `MaviDrawer` sits in the browser's
top layer and makes the page inert, so while one is open the toasts render
inside the topmost open dialog (after its box, keeping their corner of the
viewport): they can be seen, clicked, hovered and heard there. When it closes
they move to the next open dialog down, or back to the page. A move ends every hover or focus pause,
and each timer starts again with the toast's full `Duration`, as its progress
bar does. These components inject the scoped `MaviToastLayer` that
`AddMaviComponents()` registers. The close button draws the `XMark` icon.

Render **one `MaviToastr` per app**, in the layout. While a dialog is open, a
second toastr's toasts render nowhere, and their timers still run, so they
expire unseen.

```razor
<MaviToastr Notifications="_toasts" Position="ElementRelativePosition.TopRight"
            OnClose="RemoveToast" />
@code {
    private List<MaviToastNotification> _toasts = new();
    void Notify() => _toasts.Add(new(Guid.NewGuid().ToString(), "Done", "Saved.",
        ThemeColorScheme.Success, Duration: TimeSpan.FromSeconds(4)));
    void RemoveToast(string id) => _toasts.RemoveAll(t => t.Id == id);
}
```

---

## MaviDialog  (`MaviDialogBase` : `MaviComponentBase`)

Modal dialog with header (title + close), body (`ChildContent`), and a footer of
Confirm/Cancel buttons. Includes a built-in busy overlay (a
`MaviProgressCircular`) that shows while a button handler runs. Configured
through a `MaviDialogBaseParameters` object and driven imperatively.

It renders a native `<dialog id="{Id}">` opened with `showModal()` (a small
script loads the first time it is displayed): the browser keeps focus inside,
makes the page behind it inert and returns focus to the opener when it closes,
and the page doesn't scroll behind it. Escape acts like the close button
(`DialogButtonClick.Close`), except while the dialog is busy. Escape in a
field that binds on change, such as a text or date field without `Immediate`,
first sends what was typed, as leaving the field does, so the handler sees
it. The title is an
`<h2 id="{Id}-title">` that names the dialog. If the script can't load, the
dialog opens without being modal and logs a warning. While it is open, the
app's `MaviToastr` shows its toasts inside it (see MaviToastr).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `MaviDialogBaseParameters` | `MaviDialogBaseParameters` | `new()` | All appearance/behavior config (below). |
| `ChildContent` | `RenderFragment?` | — | Dialog body. |
| `DialogButtonClick` | `EventCallback<DialogButtonClickEventArgs>` | — | Fires on any footer/close button with which button was clicked. |

**`MaviDialogBaseParameters`** (mutable config; has fluent `SetTitle`/`SetWidth`/
`SetBackgroundColor`/`SetModalCss` helpers and `Update(other)`):

| Property | Default | Purpose |
|----------|---------|---------|
| `Title` | — | Header title (the dialog's accessible name). |
| `ThemeColorScheme` | `Default` | Buttons color; borders and dividers use the role's tonal color. |
| `ZIndex` | `Forty` | Stacking, only when the script can't load (an open modal dialog is above the whole page). |
| `BackdropOpacity` | `Lighten` | Tint of the `::backdrop` and the busy overlay (`None`, `Lighten` white/70, `Darken` black/30). |
| `ComponentRelativePosition` | `Center` | Placement of the box in the viewport. |
| `ProgressSize` | `Regular` | Size of the busy `MaviProgressCircular` (20, 32 or 48px). |
| `CloseOnBackdropClick` | `false` | A click on the backdrop closes the dialog as Escape does (not while it is busy). The press and the release must both land outside the box, so a text selection dragged out of it keeps the dialog open. Only its own backdrop counts: a click on the backdrop of a dialog shown inside its content leaves it open. |
| `CloseOnUserAction` | `true` | Auto-close after Confirm/Cancel. |
| `DisplayConfirmButton` / `DisplayCancelButton` / `DisplayCloseButton` | `true` | Which buttons render. |
| `ConfirmButtonTitle` / `CancelButtonTitle` / `CloseButtonTitle` | `"Confirm"/"Cancel"/"Close"` | Labels. |
| `HideOverflow` | `false` | `overflow-hidden` on the box. |
| `Width` | `"w-full"` | Box width class. |
| `BackgroundColor` | `"bg-white"` | Box background class. |
| `DialogBoxCss` / `ContainerOverrideCss` | — | Extra box classes / classes that replace the `<dialog>`'s `fixed inset-0`. |

**Methods (via `@ref`):**
- `Task Display()` / `Display(string title)` / `Display(MaviDialogBaseParameters parameters)`
- `Task Display(Func<DialogButtonClick, Task> onButtonClick)` — and overloads
  taking a title or parameters — register a per-open callback invoked with the
  clicked button (`Confirm`/`Cancel`/`Close`); latest `Display` wins.
- `Task Hide()`
- `Task SetBusy()` / `Task SetIdle()` — toggle the in-dialog busy spinner.

```razor
<MaviDialog @ref="_dialog" ChildContent="@_body" DialogButtonClick="OnDialogButton" />
@code {
    private MaviDialog _dialog = default!;
    async Task Confirm() =>
        await _dialog.Display(
            new MaviDialogBaseParameters { ThemeColorScheme = ThemeColorScheme.Alert }
                .SetTitle("Delete item?"),
            async click =>
            {
                if (click == DialogButtonClick.Confirm) await DeleteAsync();
            });
}
```

---

## MaviDrawer  (`…Components.Feedback`, `MaviComponentBase`)

A modal side panel that slides in from the right or the left: a header with the
heading, an optional description and a ×, a body (`ChildContent`) that scrolls
on its own, and an optional footer (`FooterContent`) that stays at the bottom.
It is driven imperatively and built on the same native `<dialog>` and script as
`MaviDialog`: focus stays inside, the page behind it is inert, and focus returns
to the opener when it closes. If the script can't load, the drawer opens without
being modal and logs a warning.

The `<dialog id="{Id}">` fills the viewport. The panel is full height and full
width up to `Width`, so it fills a narrow screen; it has a 1px
`--theme-default-three` border on its inner edge and no shadow. `Class` and
`Style` go on the panel, so `Class="shadow-xl"` adds a shadow. The heading is an
`<h2 id="{Id}-heading">` that names the drawer, and the description a
`<p id="{Id}-description">` that describes it.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Heading` *(EditorRequired)* | `string` | — | The heading; the drawer's accessible name. |
| `Description` | `string?` | — | A line under the heading. |
| `Side` | `DrawerSide` | `Right` | The edge it is pinned to and slides in from: `Right` or `Left`. |
| `Width` | `string` | `"max-w-md"` | A max-width class; the panel is `w-full` up to it. |
| `BackgroundColor` | `string` | `"bg-white"` | The panel's background class. |
| `BackdropOpacity` | `BackdropOpacity` | `None` | Tint of the `::backdrop` beside the panel (`Lighten` white/70, `Darken` black/30). |
| `CloseOnBackdropClick` | `bool` | `false` | A click beside the panel asks to close. The press and the release must both land there. |
| `ZIndex` | `ZIndex` | `Forty` | Stacking, only when the script can't load. |
| `CloseButtonTitle` | `string` | `"Close"` | The ×'s title and accessible name. |
| `Busy` | `bool` | `false` | Shows a spinner over the body, and ignores close requests. |
| `CanClose` | `Func<Task<bool>>?` | — | Answers a close request; `false` keeps the drawer open. Without it, every request closes. |
| `OnClosed` | `EventCallback` | — | Raised once each time the drawer closes. |
| `ChildContent` | `RenderFragment?` | — | The body. |
| `FooterContent` | `RenderFragment?` | — | The footer; without it there is none. |

**Methods (via `@ref`):**
- `Task Display()` — opens the drawer; does nothing when it is open.
- `Task Hide()` — closes it **without asking `CanClose`**; does nothing when it
  is closed.

**Closing.**
- The ×, Escape, a click beside the panel (with `CloseOnBackdropClick`) and a
  close the browser makes by itself (Chrome's second Escape) ask to close.
- Escape in a field that binds on change, such as a text or date field without
  `Immediate`, first sends what was typed, as leaving the field does, so
  `CanClose` sees it. When the drawer stays open, focus is still in the field.
- A request is ignored while `Busy` is on, and while an earlier request of the
  same opening still waits for `CanClose`.
- Without `CanClose` the drawer closes. With it, the drawer closes only when it
  answers `true`; an exception counts as `false` and is logged. The drawer is
  not busy while `CanClose` runs, so `CanClose` can open a `MaviDialog` inside
  the drawer to ask the user.
- An answer counts only for the opening it was asked in: after `Hide()`, or
  `Hide()` and `Display()`, a late answer does nothing.
- `OnClosed` is raised once per close, whatever closed it, and not when the
  drawer is disposed while open. An exception from it is logged.

**Dialogs and toasts.** A `MaviDialog` in the drawer's content opens above the
drawer. Its Escape, × and backdrop click close only that dialog, and focus goes
back into the drawer. While the drawer is the topmost open overlay, the app's
`MaviToastr` shows its toasts inside it.

**Motion.** The panel slides in from its side and back out (transform, 500 ms,
ease-in-out). The dialog stays on screen until the panel has left, where the
browser supports discrete transitions of `display` and `overlay`; elsewhere it
closes without the slide out. Under `prefers-reduced-motion: reduce` the panel
doesn't slide. Focus returns, and `OnClosed` is raised, when the drawer closes,
not when the slide ends.

**Popups in the body.** A `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete`
or `MaviDatePicker` near the body's bottom opens its popup above the field when
there is more room there, and the body never cuts it off.

```razor
<MaviDrawer @ref="_drawer" Heading="Group settings" CanClose="ConfirmDiscardAsync">
    <ChildContent>@* the fields; a MaviDialog here opens above the drawer *@</ChildContent>
    <FooterContent>
        <MaviButton Title="Save" OnClick="SaveAsync" />
    </FooterContent>
</MaviDrawer>
@code {
    private MaviDrawer _drawer = default!;
    Task Open() => _drawer.Display();
    async Task SaveAsync() { await SaveSettingsAsync(); await _drawer.Hide(); }
    Task<bool> ConfirmDiscardAsync() => Task.FromResult(!_isDirty);
}
```

---

## MaviBackdrop  (`MaviComponentBase`)

Overlay that centers content over its container — used for loading/busy states
and simple modals.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `ChildContent` | `RenderFragment?` | — | Centered content (e.g. a `MaviProgressCircular`). |
| `Opacity` | `BackdropOpacity` | `Darken` | `None` (no overlay), `Darken` (theme black/30), `Lighten` (theme white/70). |
| `CloseOnBackdropClick` | `bool` | `false` | Backdrop click hides it. |
| `OnBackdropClick` | `EventCallback` | — | Fires on backdrop click. |
| `CenterContent` | `bool` | `true` | Grid-center the content. |
| `ZIndex` | `ZIndex` | `Zero` | Stacking (`z-*`). |
| `Visible` | `bool` | `false` | Bind to show/hide declaratively. |
| `InitiallyActive` | `bool` | `false` | Start active on first render. |

`bool Active { get; }` and **methods** `Task Display()` / `Task Hide()` control
it imperatively. It positions `absolute inset-0`, so place it in a `relative`
parent to scope the overlay.

```razor
<div class="relative">
    <MaviBackdrop Visible="_loading" Opacity="BackdropOpacity.Lighten">
        <MaviProgressCircular Label="Loading orders" />
    </MaviBackdrop>
    @* content *@
</div>
```

---

## MaviSkeleton

Loading placeholder (Material-style shimmer). Standalone (no base component).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Variant` | `SkeletonVariant` | `Text` | `Text, Rectangular, Rounded, Circular`. |
| `Animation` | `SkeletonAnimation` | `Pulse` | `None, Pulse, Wave`. |
| `Width` / `Height` | `string?` | — | e.g. `"240px"`, `"100%"`, `"3rem"`. |
| `MinWidth` / `MinHeight` / `MaxWidth` / `MaxHeight` | `string?` | — | Constraints. |
| `Lines` | `int` | 1 | For `Text`: number of shimmer lines. |
| `LineHeight` / `LineGap` | `string` | `"0.9rem"` / `"0.5rem"` | Multiline metrics. |
| `LastLineWidth` | `string?` | `"60%"` | Last line width when `Lines > 1`. |
| `BorderRadius` | `string?` | — | Override default per variant. |
| `FullWidth` | `bool` | `false` | Quick `100%` width. |
| `Class` / `Style` | `string?` | — | |

```razor
<MaviSkeleton Variant="SkeletonVariant.Text" Lines="3" FullWidth="true" />
<MaviSkeleton Variant="SkeletonVariant.Circular" Width="48px" />
```

---

## Progress indicators  (`…Components.Feedback`, `MaviComponentBase`)

`MaviProgressCircular` (a spinner) and `MaviProgressLinear` (a bar), same API.
Both have `role="progressbar"` and an `aria-label` from `Label`. With `Value`
they are determinate and set `aria-valuenow` (and `aria-valuemin` 0,
`aria-valuemax` 100); without it they are indeterminate and keep moving. The
indicator is drawn in the role's text token on a default-three track. Under the
reduced-motion setting they keep turning, more slowly
(`data-mavi-motion="essential"`).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Value` | `double?` | — | Progress from 0 to 100 (clamped); leave unset for indeterminate. |
| `Label` | `string` | `"Loading"` | Accessible name. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Primary` | Indicator color. |
| `ElementSize` | `ElementSize` | `Regular` | Circular: 20, 32, 48px (Small, Regular, Large). Linear: 4, 6, 8px high, full width. |
| `Class`, `Style`, `Title`, `Id` | | | As base. |

```razor
<MaviProgressCircular ElementSize="ElementSize.Large" />

<MaviProgressLinear Value="@_uploadPercent" Label="Upload progress"
                    ThemeColorScheme="ThemeColorScheme.Success" />
```

---

## Spinners  (`…Components.Spinner`, `MaviSpinnerBase`)

Six decorative loading spinners, each with its own shape and motion. They show
that something is loading; for a wait with a known length use a progress
indicator. Each draws in the role's six shade (`--theme-<role>-six`), as before
1.0, so it is brighter than the progress indicators' role text token. The root
has `role="progressbar"` and an `aria-label` from `AriaLabel`, and takes `Id`,
`Class`, `Style`, `Title` and any other attribute. Under the reduced-motion
setting every spinner keeps moving, three times slower
(`data-mavi-motion="essential"`).

| Component | What it draws | Drawing |
|-----------|---------------|---------|
| `MaviSpinner` | A ring of twelve dots that turns | 80px, scaled |
| `MaviSpinnerStarRotate` | Twelve bars that fade in turn, so the star seems to turn | 80px, scaled |
| `MaviSpinnerRoller` | Eight dots that roll around the centre | 80px, scaled |
| `MaviSpinnerGrid` | A 3×3 grid of dots that pulse corner to corner | 80px, scaled |
| `MaviSpinnerStar` | Eight star rays that pulse in turn | 48px, scaled |
| `MaviSpinnerEqualizer` | Bars that rise and fall, with an optional label | Sized bars, not scaled |

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `ElementSize` | `ElementSize` | `Regular` | Scales the drawing: Small 0.5, Regular 0.75, Large 1. The equalizer sizes its bars instead. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | The role whose six shade draws the spinner. |
| `Scale` | `double` | `0` | A scale from 0 to 1 that replaces `ElementSize`'s. Not used by the equalizer. |
| `AriaLabel` | `string` | `"Loading"` | Accessible name. |
| `Lines` | `int` | `7` | Equalizer only: the number of bars. |
| `Label` | `string?` | — | Equalizer only: text shown below the bars. |

The scale is a CSS transform, so a scaled spinner still takes its full drawing
size (80 or 48px) in the layout.

```razor
<MaviSpinnerStar ThemeColorScheme="ThemeColorScheme.Primary" ElementSize="ElementSize.Small" />
<MaviSpinnerRoller AriaLabel="Loading orders" />
<MaviSpinnerEqualizer Lines="9" Label="Loading..." ThemeColorScheme="ThemeColorScheme.Info" />
```
