import { placePopup, releasePopup } from './maviPopupPlacement.js';

export function initializeDatePicker(container, dotNetRef) {
    if (!container || !dotNetRef) return;

    // Close calendar when clicking outside
    const clickHandler = (e) => {
        // The picker left the page without its cleanup, as when it was disposed after the element was already gone. The
        // listener releases itself instead of calling a .NET object that no longer exists.
        if (!container.isConnected) {
            disposeDatePicker(container);
            return;
        }

        if (!container.contains(e.target)) {
            dotNetRef.invokeMethodAsync('CloseCalendar');
        }
    };

    document.addEventListener('click', clickHandler);

    // Store handler for cleanup
    container._clickHandler = clickHandler;
    container._dotNetRef = dotNetRef;
}

export function clearInputValue(container) {
    if (!container) return;
    const input = container.querySelector('input[type="text"]');
    if (input) {
        input.value = '';
    }
}

// Places the open calendar from the date field's outlined box, or from its own wrapper when the picker is used on its
// own, so a scrolling container such as a drawer's body can't clip it, and keeps it there until releaseCalendar. The
// wrapper stays in the page while the calendar is closed, so the release finds the same anchor.
export function placeCalendar(wrapper) {
    placePopup(calendarAnchor(wrapper), wrapper?.querySelector('[role="dialog"]'));
}

export function releaseCalendar(wrapper) {
    releasePopup(calendarAnchor(wrapper));
}

function calendarAnchor(wrapper) {
    return wrapper ? wrapper.closest('[data-mavi-field]') ?? wrapper : null;
}

export function disposeDatePicker(container) {
    if (container && container._clickHandler) {
        document.removeEventListener('click', container._clickHandler);
        delete container._clickHandler;
        delete container._dotNetRef;
    }
}

// Keys the calendar's day grid handles in .NET. Their browser default would scroll the page.
const GRID_KEYS = ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End', 'PageUp', 'PageDown', ' '];

// Cancels the browser default of the keys the open calendar handles: the grid keys on a day, so the page doesn't
// scroll, and Escape anywhere in the calendar, so an enclosing <dialog> doesn't close too. Tab keeps its default,
// and so does Enter, which activates the focused day button. Shortcuts with Alt, Control or Meta, such as Alt+Left
// for the browser's Back, keep theirs too: the grid doesn't handle them.
export function initializeCalendarKeys(dialog) {
    if (!dialog || dialog._maviCalendarKeysCleanup) return;

    const handleKeyDown = (event) => {
        const onDay = event.target instanceof Element && event.target.closest('[role="grid"]') !== null;
        const shortcut = event.altKey || event.ctrlKey || event.metaKey;

        if (event.key === 'Escape' || (onDay && !shortcut && GRID_KEYS.includes(event.key))) {
            event.preventDefault();
        }
    };

    dialog.addEventListener('keydown', handleKeyDown);

    dialog._maviCalendarKeysCleanup = () => dialog.removeEventListener('keydown', handleKeyDown);
}

export function disposeCalendarKeys(dialog) {
    if (dialog && dialog._maviCalendarKeysCleanup) {
        dialog._maviCalendarKeysCleanup();
        delete dialog._maviCalendarKeysCleanup;
    }
}