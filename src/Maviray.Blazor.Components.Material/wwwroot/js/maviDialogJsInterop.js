// Opens a native dialog as a modal dialog. The browser then keeps focus inside it, makes the rest of the page inert,
// sends Escape as a cancel event and, when the dialog closes, returns focus to the element that opened it. A dialog
// that is modal already stays as it is; one opened without being modal makes showModal throw, and .NET falls back.
export function showModal(dialog) {
    if (!dialog || dialog.matches(':modal')) return;

    keepOpenOnCancel(dialog);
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
