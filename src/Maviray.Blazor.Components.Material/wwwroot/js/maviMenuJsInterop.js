import { placePopup, releasePopup } from './maviPopupPlacement.js';

// Keys a menu button handles on its button, open or closed, and on its items. Their browser default would scroll the
// page.
const ARROW_KEYS = ['ArrowDown', 'ArrowUp'];

// Keys that move through an open menu. A closed menu's button keeps their default, so the page still scrolls with them.
const MENU_KEYS = ['Home', 'End', 'PageUp', 'PageDown'];

// Cancels the browser default of the keys a menu button handles in .NET, so the page doesn't scroll: the arrows on its
// button or an item; Home, End and the page keys on an item or while the menu is open; Space on a link item, which
// .NET follows and the browser would scroll the page for; and Escape while the menu is open, so an enclosing dialog
// stays open. Tab keeps its default, and so do Enter, and Space on a button, which are the button's click. Shortcuts
// with Alt, Control or Meta keep theirs too: the menu doesn't handle them.
export function initializeMenuKeys(container) {
    if (!container || container._maviMenuKeysCleanup) return;

    const handleKeyDown = (event) => {
        if (event.altKey || event.ctrlKey || event.metaKey) return;

        const target = event.target;

        if (!(target instanceof Element)) return;

        const onItem = target.getAttribute('role') === 'menuitem';
        const onLinkItem = onItem && target.tagName === 'A';
        const isOpen = container.querySelector('[aria-haspopup="menu"]')?.getAttribute('aria-expanded') === 'true';

        if (ARROW_KEYS.includes(event.key)
            || (MENU_KEYS.includes(event.key) && (onItem || isOpen))
            || (event.key === ' ' && onLinkItem)
            || (event.key === 'Escape' && isOpen)) {
            event.preventDefault();
        }
    };

    container.addEventListener('keydown', handleKeyDown);

    container._maviMenuKeysCleanup = () => container.removeEventListener('keydown', handleKeyDown);
}

export function disposeMenuKeys(container) {
    if (container && container._maviMenuKeysCleanup) {
        container._maviMenuKeysCleanup();
        delete container._maviMenuKeysCleanup;
    }
}

// Places the open menu of a menu button from its button, so a container that scrolls or hides its overflow, such as a
// table's region, can't clip it: below the button, or above it when there's more room there, lined up with the
// button's left edge, right edge or centre, as alignment ('left', 'right' or 'center') says. It follows the button
// until releaseMenu. Without this script the menu's classes place it under or over the button.
export function placeMenu(container, alignment) {
    if (!container) return;

    releaseMenu(container);

    const trigger = container.querySelector('[aria-haspopup="menu"]');
    const menu = container.querySelector('[role="menu"]');

    if (!trigger || !menu) return;

    placePopup(trigger, menu, { alignment });
}

// Stops following the button. The menu itself goes when .NET closes it.
export function releaseMenu(container) {
    if (container) {
        releasePopup(container.querySelector('[aria-haspopup="menu"]'));
    }
}
