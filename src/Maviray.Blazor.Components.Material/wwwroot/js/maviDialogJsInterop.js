// Opens a native dialog as a modal dialog. The browser then keeps focus inside it, makes the rest of the page inert,
// sends Escape as a cancel event and, when the dialog closes, returns focus to the element that opened it. A dialog
// that is modal already stays as it is; one opened without being modal makes showModal throw, and .NET falls back.
export function showModal(dialog) {
    if (!dialog || dialog.matches(':modal')) return;

    keepOpenOnCancel(dialog);
    commitFieldOnEscape(dialog);
    closeOnBackdropClick(dialog);
    dialog.showModal();
}

// Closes the dialog. The browser fires its close event, and returns focus to the element that opened it.
export function close(dialog) {
    if (dialog && dialog.open) {
        dialog.close();
    }
}

// Whether the dialog is open now. A close event can arrive after the dialog was opened again: this tells .NET which.
export function isOpen(dialog) {
    return !!dialog && dialog.open;
}

// Escape sends the open dialog a cancel event, whose default closes it. Cancelling the default leaves the decision to
// .NET, which closes the dialog as its close button does, or keeps it open while it is busy. Razor can't write
// @oncancel:preventDefault, so the script does it. A widget inside the dialog that handles Escape itself cancels the
// keydown, and then no cancel event comes at all.
function keepOpenOnCancel(dialog) {
    if (dialog._maviKeepsOpenOnCancel) return;

    dialog.addEventListener('cancel', (event) => event.preventDefault());
    dialog._maviKeepsOpenOnCancel = true;
}

// A field bound on change, such as a text or date field that isn't Immediate, sends what was typed only when it loses
// focus. Escape doesn't move the focus, so the cancel event that follows the keydown would reach .NET before the typed
// value, and a drawer's CanClose would see the value from before the typing. Blurring the field sends its change
// first, as a press on the × does, and focusing it again leaves the person where they were if the dialog stays open.
// An Escape a widget inside has handled, such as an open list's, is cancelled and brings no cancel event, so the field
// keeps its focus. A field in a dialog shown inside this one's content belongs to that dialog, whose listener commits it.
function commitFieldOnEscape(dialog) {
    if (dialog._maviCommitsFieldOnEscape) return;

    dialog.addEventListener('keydown', (event) => {
        if (event.key !== 'Escape' || event.defaultPrevented) return;

        const field = document.activeElement;
        if ((field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement) && field.closest('dialog') === dialog) {
            field.blur();
            field.focus({ preventScroll: true });
        }
    });
    dialog._maviCommitsFieldOnEscape = true;
}

// A click on the backdrop sends the dialog the cancel event that Escape sends, so .NET closes it the same way (and
// ignores it while the dialog is busy). The dialog fills the viewport, so the backdrop is what the wrapper div shows
// around the content: the dialog itself or its own element marked data-mavi-backdrop. A dialog shown inside this one's
// content is its descendant, so that dialog's events bubble here too, and its wrapper is not this dialog's backdrop.
// A click counts only when the press and the release both land on it. When they land on different elements, such as a
// text selection dragged out of the content, the browser targets the click at their common ancestor, which is the
// wrapper, so the click target alone can't tell a backdrop click from a drag. The flag is read at click time from
// data-close-on-backdrop, which .NET renders.
function closeOnBackdropClick(dialog) {
    if (dialog._maviClosesOnBackdrop) return;

    const isBackdrop = (target) => target === dialog
        || (target instanceof Element && target.hasAttribute('data-mavi-backdrop') && target.closest('dialog') === dialog);
    let pressedOnBackdrop = false;
    let releasedOnBackdrop = false;

    dialog.addEventListener('pointerdown', (event) => {
        pressedOnBackdrop = isBackdrop(event.target);
        releasedOnBackdrop = false;
    });
    dialog.addEventListener('pointerup', (event) => {
        releasedOnBackdrop = isBackdrop(event.target);
    });
    dialog.addEventListener('click', (event) => {
        if (dialog.dataset.closeOnBackdrop === 'true' && pressedOnBackdrop && releasedOnBackdrop && isBackdrop(event.target)) {
            dialog.dispatchEvent(new Event('cancel', { cancelable: true }));
        }

        pressedOnBackdrop = false;
        releasedOnBackdrop = false;
    });
    dialog._maviClosesOnBackdrop = true;
}
