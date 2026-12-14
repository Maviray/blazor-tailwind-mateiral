import { placePopup, releasePopup } from './maviPopupPlacement.js';

export function initializeDropdown(dotNetRef, containerElement) {
    if (!containerElement) return;

    // A second attach replaces the first, so a field never has two listeners.
    disposeDropdown(containerElement);

    const handleClickOutside = (event) => {
        // The field left the page without its cleanup, as when it was disposed after the element was already gone. The
        // listener releases itself instead of calling a .NET object that no longer exists.
        if (!containerElement.isConnected) {
            release();
            return;
        }

        const target = event?.target;

        if (!(target instanceof HTMLElement)) {
            return;
        }

        if (target.tagName === 'SELECT' || target.tagName === 'OPTION') {
            return;
        }

        if (!containerElement.contains(target)) {
            dotNetRef.invokeMethodAsync('CloseFromJs');
        }
    };

    const release = () => document.removeEventListener('click', handleClickOutside, true);

    document.addEventListener('click', handleClickOutside, true);

    containerElement._maviDropdownCleanup = release;
}

export function disposeDropdown(containerElement) {
    if (containerElement && containerElement._maviDropdownCleanup) {
        containerElement._maviDropdownCleanup();
        delete containerElement._maviDropdownCleanup;
    }
}

// Places a combobox's open list from the field's outlined box, as wide as the box, so a scrolling container such as a
// drawer's body can't clip it, and keeps it there until releaseListbox. The control is the element with
// aria-controls: the dropdown's trigger, or the multi-select's or the autocomplete's input. aria-controls names the
// list, which is the popup itself or, under the multi-select's Select All bar, the popup's scrolling part.
export function placeListbox(control) {
    const anchor = control?.closest('[data-mavi-field]');
    const listbox = document.getElementById(control?.getAttribute('aria-controls'));
    const popup = listbox?.closest('[data-mavi-popup]');

    if (!anchor || !popup) return;

    placePopup(anchor, popup, {
        matchWidth: true,
        scroller: popup.querySelector('[data-mavi-popup-scroller]'),
        activeItem: () => {
            const id = control.getAttribute('aria-activedescendant');
            return id ? document.getElementById(id) : null;
        }
    });
}

export function releaseListbox(control) {
    releasePopup(control?.closest('[data-mavi-field]'));
}

// Keys a select-only combobox handles in .NET. Their browser default would scroll the page.
const COMBOBOX_KEYS = ['ArrowDown', 'ArrowUp', 'Home', 'End', ' '];

// Scrolls the option list, and only the list, so that the trigger's active option is visible.
function scrollActiveOptionIntoView(trigger) {
    const id = trigger.getAttribute('aria-activedescendant');
    const option = id ? document.getElementById(id) : null;
    const list = option?.parentElement;

    if (!list) return;

    const optionBox = option.getBoundingClientRect();
    const listBox = list.getBoundingClientRect();

    if (optionBox.top < listBox.top) {
        list.scrollTop -= listBox.top - optionBox.top;
    } else if (optionBox.bottom > listBox.bottom) {
        list.scrollTop += optionBox.bottom - listBox.bottom;
    }
}

// Scrolls the list so the option named by the input's aria-activedescendant is visible. The autocomplete's
// input keeps its own keys, so this runs after a render instead of watching the attribute.
export function scrollActiveOption(input) {
    if (input) scrollActiveOptionIntoView(input);
}

// Cancels the page scroll of the keys the combobox handles, and Escape while its list is open so an
// enclosing dialog stays open. Tab is never cancelled. Keeps the active option scrolled into view.
export function initializeCombobox(trigger) {
    if (!trigger || trigger._maviComboboxCleanup) return;

    const handleKeyDown = (event) => {
        // A control inside the trigger, such as a chip's remove button, keeps its own keys.
        if (event.target !== trigger) {
            return;
        }

        if (trigger.getAttribute('aria-disabled') === 'true' || trigger.getAttribute('aria-readonly') === 'true') {
            return;
        }

        const isOpen = trigger.getAttribute('aria-expanded') === 'true';

        // Control+A selects all options (a field that declares the shortcut), not the page's text.
        if (isOpen && trigger.hasAttribute('aria-keyshortcuts') && (event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'a') {
            event.preventDefault();
            return;
        }

        if (COMBOBOX_KEYS.includes(event.key) || (isOpen && event.key === 'Escape')) {
            event.preventDefault();
        }
    };

    const observer = new MutationObserver(() => scrollActiveOptionIntoView(trigger));

    trigger.addEventListener('keydown', handleKeyDown);
    observer.observe(trigger, { attributes: true, attributeFilter: ['aria-activedescendant'] });
    scrollActiveOptionIntoView(trigger);

    trigger._maviComboboxCleanup = () => {
        trigger.removeEventListener('keydown', handleKeyDown);
        observer.disconnect();
    };
}

export function disposeCombobox(trigger) {
    if (trigger && trigger._maviComboboxCleanup) {
        trigger._maviComboboxCleanup();
        delete trigger._maviComboboxCleanup;
    }
}

// The autocomplete's input keeps every text-editing key: characters, Space, Home, End, Backspace and the arrows.
// Only two keys are cancelled: Enter while an option is highlighted, which selects it and would also submit an
// enclosing form, and Escape while the list is open, so an enclosing dialog stays open. Enter on a closed list
// keeps its default.
export function initializeAutocompleteInput(input) {
    if (!input || input._maviAutocompleteCleanup) return;

    const handleKeyDown = (event) => {
        const selectsOption = event.key === 'Enter' && !!input.getAttribute('aria-activedescendant');
        const closesList = event.key === 'Escape' && input.getAttribute('aria-expanded') === 'true';

        if (selectsOption || closesList) {
            event.preventDefault();
        }
    };

    input.addEventListener('keydown', handleKeyDown);

    input._maviAutocompleteCleanup = () => input.removeEventListener('keydown', handleKeyDown);
}

export function disposeAutocompleteInput(input) {
    if (input && input._maviAutocompleteCleanup) {
        input._maviAutocompleteCleanup();
        delete input._maviAutocompleteCleanup;
    }
}
