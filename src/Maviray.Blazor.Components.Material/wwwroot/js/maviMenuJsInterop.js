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

// The room between the button and the menu, as the mt-1 and mb-1 of the menu's own classes.
const MENU_GAP = 4;

// Places the open menu of a menu button from its button, with fixed coordinates, so a container that scrolls or hides
// its overflow, such as a table's region, can't clip it. The menu opens below the button, or above it when the room
// below is smaller than the menu and the room above is larger. A menu taller than that room is cut to it and scrolls
// inside, since a fixed menu can't be scrolled into view with the page. It lines up with the button's left edge, right
// edge or centre, as alignment ('left', 'right' or 'center') says. It follows the button while the page or any container
// scrolls, and when the window resizes, until releaseMenu. Without this script the menu's classes place it under or
// over the button, inside its container.
export function placeMenu(container, alignment) {
    if (!container) return;

    releaseMenu(container);

    const trigger = container.querySelector('[aria-haspopup="menu"]');
    const menu = container.querySelector('[role="menu"]');

    if (!trigger || !menu) return;

    // Keeps the width the menu's classes give it inside the container, such as w-full, once it is placed in the viewport.
    menu.style.width = `${menu.getBoundingClientRect().width}px`;

    const place = () => {
        // The menu left the page without its release, as when it was disposed after the element was already gone. The
        // listeners release themselves instead of measuring a detached menu on every scroll.
        if (!menu.isConnected) {
            releaseMenu(container);
            return;
        }

        positionMenu(trigger, menu, alignment);
    };

    place();

    // Scroll events don't bubble, so a listener that captures them hears every scrolling container, the table's too. It
    // also hears the menu's own scrolling once the menu is cut to its room, which doesn't move the button; placing the
    // menu then would only fight the wheel, the scrollbar and the scroll that brings a focused item into view.
    const placeOnScroll = (event) => {
        if (event.target === menu || menu.contains(event.target)) return;

        place();
    };

    window.addEventListener('scroll', placeOnScroll, { capture: true, passive: true });
    window.addEventListener('resize', place, { passive: true });

    container._maviMenuPlacementCleanup = () => {
        window.removeEventListener('scroll', placeOnScroll, { capture: true });
        window.removeEventListener('resize', place);
    };
}

// Stops following the button. The menu itself goes when .NET closes it.
export function releaseMenu(container) {
    if (container && container._maviMenuPlacementCleanup) {
        container._maviMenuPlacementCleanup();
        delete container._maviMenuPlacementCleanup;
    }
}

function positionMenu(trigger, menu, alignment) {
    // Measuring the menu at its full height scrolls it back to the top, so the scroll it had, from the user or from
    // bringing a focused item into view, is put back once it is cut to its room again.
    const scrollTop = menu.scrollTop;

    // A focused item that was fully in view stays in view when the room shrinks. One the user scrolled away from is left
    // where it is, so the menu doesn't fight the wheel.
    const focused = menu.contains(document.activeElement) && document.activeElement !== menu ? document.activeElement : null;
    const wasInView = focused !== null && isFullyInView(focused, menu);

    // At 0, 0, and without the height an earlier placement cut it to, the menu shows its size, and where its frame
    // starts: the viewport, or a transformed ancestor that takes the viewport's place for fixed elements. The
    // coordinates below are measured from that frame.
    Object.assign(menu.style, {
        position: 'fixed',
        top: '0px',
        left: '0px',
        right: 'auto',
        bottom: 'auto',
        margin: '0px',
        translate: 'none',
        maxHeight: 'none'
    });

    const frame = menu.getBoundingClientRect();
    const button = trigger.getBoundingClientRect();
    const viewportHeight = document.documentElement.clientHeight;

    const roomBelow = viewportHeight - button.bottom - MENU_GAP;
    const roomAbove = button.top - MENU_GAP;
    const opensUpward = roomBelow < frame.height && roomAbove > roomBelow;
    const room = Math.max(opensUpward ? roomAbove : roomBelow, 0);
    const height = Math.min(frame.height, room);

    const top = opensUpward ? button.top - MENU_GAP - height : button.bottom + MENU_GAP;
    const left = alignment === 'right'
        ? button.right - frame.width
        : alignment === 'center'
            ? button.left + (button.width - frame.width) / 2
            : button.left;

    menu.style.top = `${top - frame.top}px`;
    menu.style.left = `${left - frame.left}px`;
    menu.style.maxHeight = `${room}px`;
    menu.style.overflowY = 'auto';
    // A wheel at the menu's end stays in the menu instead of scrolling the page behind it.
    menu.style.overscrollBehaviorY = 'contain';
    menu.scrollTop = scrollTop;

    if (wasInView) {
        scrollIntoView(focused, menu);
    }
}

// Whether the item lies fully inside the menu's visible box, its padding box without the scrollbar.
function isFullyInView(item, menu) {
    const box = menu.getBoundingClientRect();
    const itemBox = item.getBoundingClientRect();
    const top = box.top + menu.clientTop;

    return itemBox.top >= top - 0.5 && itemBox.bottom <= top + menu.clientHeight + 0.5;
}

// Scrolls the menu, and nothing else, by the least that brings the item fully into its visible box.
function scrollIntoView(item, menu) {
    const box = menu.getBoundingClientRect();
    const itemBox = item.getBoundingClientRect();
    const top = box.top + menu.clientTop;
    const bottom = top + menu.clientHeight;

    if (itemBox.top < top) {
        menu.scrollTop -= top - itemBox.top;
    } else if (itemBox.bottom > bottom) {
        menu.scrollTop += itemBox.bottom - bottom;
    }
}
