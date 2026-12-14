// The placement the library's popups share: the menu of a menu button, the list of a combobox and the calendar of a
// date field. .NET never calls this module; the interop scripts import it.

// Places an open popup from its anchor, the button or field it belongs to, with fixed coordinates, so a container that
// scrolls or hides its overflow, such as a table's region or a drawer's body, can't clip it. The popup opens below the
// anchor, or above it when the room below is smaller than the popup and the room above is larger. A popup taller than
// that room is cut to it and scrolls inside, since a fixed popup can't be scrolled into view with the page. It stays
// inside the window sideways. It follows the anchor while the page or any container scrolls, when the window resizes,
// when the anchor or the popup changes size, and when a transition moves them, such as a drawer's panel sliding, until
// releasePopup. Without this script the popup's classes place it next to the anchor, inside its container.
//
// options:
// - alignment: the anchor's edge the popup lines up with: 'left' (the default), 'right' or 'center'.
// - matchWidth: the popup takes the anchor's width at every placement. Otherwise it keeps the width its classes give
//   it, measured once.
// - scroller: an element inside the popup that scrolls, such as a list under a bar of actions. A popup taller than its
//   room cuts the scroller, so the popup's frame and its bar keep their size. Without one, the popup itself is cut and
//   scrolls.
// - activeItem: a function that returns the item to keep in view, such as the option a combobox points at. By
//   default, the focused element inside the popup.
export function placePopup(anchor, popup, options = {}) {
    if (!anchor || !popup) return;

    releasePopup(anchor);

    const { alignment = 'left', matchWidth = false, scroller = null, activeItem = null } = options;

    // The room between the anchor and the popup is the margin the popup's classes give it, mt-1 below or mb-1 above,
    // so the script and the classes agree. A placement sets the margin to 0, so the classes' margin is read without it.
    popup.style.margin = '';
    const classes = getComputedStyle(popup);
    const gap = Math.max(parseFloat(classes.marginTop) || 0, parseFloat(classes.marginBottom) || 0);

    // Keeps the width the popup's classes give it inside its container, such as w-full, once it is placed in the
    // viewport.
    if (!matchWidth) {
        popup.style.width = `${popup.getBoundingClientRect().width}px`;
    }

    const itemToKeep = activeItem
        ?? (() => popup.contains(document.activeElement) && document.activeElement !== popup ? document.activeElement : null);

    const place = () => {
        // The popup or its anchor left the page without the release, as when the popup was disposed after the element
        // was already gone. The listeners release themselves instead of measuring detached elements on every scroll.
        if (!anchor.isConnected || !popup.isConnected) {
            releasePopup(anchor);
            return;
        }

        positionPopup(anchor, popup, { alignment, matchWidth, scroller, gap, itemToKeep });
    };

    place();

    // Scroll events don't bubble, so a listener that captures them hears every scrolling container. It also hears the
    // popup's own scrolling once it is cut to its room, which doesn't move the anchor; placing the popup then would only
    // fight the wheel, the scrollbar and the scroll that brings an item into view.
    const placeOnScroll = (event) => {
        if (event.target === popup || popup.contains(event.target)) return;

        place();
    };

    // A list that is filtered, results that arrive, or a field that grows change a size without a scroll. The popup is
    // placed again in the next frame: placed at once, a placement that changes the popup's size would make the
    // browser report a ResizeObserver loop.
    let frame = 0;
    const placeNextFrame = () => {
        if (frame) return;

        frame = requestAnimationFrame(() => {
            frame = 0;
            place();
        });
    };

    const observer = new ResizeObserver(placeNextFrame);
    observer.observe(anchor);
    observer.observe(popup);

    // A transition on an element that holds the anchor or the popup, such as a drawer's panel sliding in or out, moves
    // them without a scroll or a resize. While it runs, that element stands in for the window as the frame of the
    // popup's coordinates, and it stops when the transition ends. The popup is placed again in the next frame at either
    // end. Transitions inside the popup, such as an option's colors, don't move it.
    const placeOnTransition = (event) => {
        const target = event.target;
        if (!(target instanceof Element) || popup.contains(target)) return;

        if (target.contains(anchor) || target.contains(popup)) {
            placeNextFrame();
        }
    };

    window.addEventListener('scroll', placeOnScroll, { capture: true, passive: true });
    window.addEventListener('resize', place, { passive: true });
    window.addEventListener('transitionrun', placeOnTransition, { capture: true, passive: true });
    window.addEventListener('transitionend', placeOnTransition, { capture: true, passive: true });

    anchor._maviPopupPlacementCleanup = () => {
        window.removeEventListener('scroll', placeOnScroll, { capture: true });
        window.removeEventListener('resize', place);
        window.removeEventListener('transitionrun', placeOnTransition, { capture: true });
        window.removeEventListener('transitionend', placeOnTransition, { capture: true });
        observer.disconnect();

        if (frame) {
            cancelAnimationFrame(frame);
        }
    };
}

// Stops following the anchor. The popup itself goes when .NET closes it.
export function releasePopup(anchor) {
    if (anchor && anchor._maviPopupPlacementCleanup) {
        anchor._maviPopupPlacementCleanup();
        delete anchor._maviPopupPlacementCleanup;
    }
}

function positionPopup(anchor, popup, { alignment, matchWidth, scroller, gap, itemToKeep }) {
    const scrolling = scroller ?? popup;

    // Measuring the popup at its full height scrolls it back to the top, so the scroll it had, from the user or from
    // bringing an item into view, is put back once it is cut to its room again.
    const scrollTop = scrolling.scrollTop;

    // An item that was fully in view stays in view when the room shrinks. One the user scrolled away from is left where
    // it is, so the popup doesn't fight the wheel.
    const item = itemToKeep();
    const wasInView = item !== null && scrolling.contains(item) && isFullyInView(item, scrolling);

    if (matchWidth) {
        popup.style.width = `${anchor.getBoundingClientRect().width}px`;
    }

    const viewportHeight = document.documentElement.clientHeight;
    const viewportWidth = document.documentElement.clientWidth;

    // At 0, 0, and without the height an earlier placement cut it to, the popup shows its size, and where its frame
    // starts: the viewport, or a transformed ancestor, such as a drawer's sliding panel, that takes the viewport's place
    // for fixed elements. The coordinates below are measured from that frame. A popup wider than the window, such as the
    // calendar on a narrow phone or at a high zoom, is narrowed to it, its classes' minimum width included, and scrolls
    // sideways inside, so none of it is past the window's edge, out of reach.
    Object.assign(popup.style, {
        position: 'fixed',
        top: '0px',
        left: '0px',
        right: 'auto',
        bottom: 'auto',
        margin: '0px',
        translate: 'none',
        maxHeight: 'none',
        minWidth: '0px',
        maxWidth: `${viewportWidth}px`
    });

    if (scroller) {
        scroller.style.maxHeight = '';
    }

    const frame = popup.getBoundingClientRect();
    const field = anchor.getBoundingClientRect();

    const roomBelow = viewportHeight - field.bottom - gap;
    const roomAbove = field.top - gap;
    const opensUpward = roomBelow < frame.height && roomAbove > roomBelow;
    const room = Math.max(opensUpward ? roomAbove : roomBelow, 0);

    const aligned = alignment === 'right'
        ? field.right - frame.width
        : alignment === 'center'
            ? field.left + (field.width - frame.width) / 2
            : field.left;

    // Shifted left where it would run past the window's right edge, but never past its left edge.
    const left = Math.max(Math.min(aligned, viewportWidth - frame.width), 0);

    // A popup above its field hangs from the field's top edge, moved up by its own height, so its bottom edge stays on
    // the field while its size changes, as when a filtered list shrinks, until the next placement.
    if (opensUpward) {
        popup.style.top = `${field.top - gap - frame.top}px`;
        popup.style.translate = '0 -100%';
    } else {
        popup.style.top = `${field.bottom + gap - frame.top}px`;
    }

    popup.style.left = `${left - frame.left}px`;

    if (scroller) {
        // The scroller takes the whole cut, so the popup's border and any bar above the list keep their size.
        if (frame.height > room) {
            const scrollerHeight = scroller.getBoundingClientRect().height;
            scroller.style.maxHeight = `${Math.max(scrollerHeight - (frame.height - room), 0)}px`;
        }

        // A wheel at the list's end stays in the list instead of scrolling the page behind it.
        scroller.style.overscrollBehaviorY = 'contain';
    } else {
        popup.style.maxHeight = `${room}px`;
        popup.style.overflowY = 'auto';
        popup.style.overscrollBehaviorY = 'contain';
    }

    scrolling.scrollTop = scrollTop;

    if (wasInView) {
        scrollIntoView(item, scrolling);
    }
}

// Whether the item lies fully inside the scrolling element's visible box, its padding box without the scrollbar.
function isFullyInView(item, scrolling) {
    const box = scrolling.getBoundingClientRect();
    const itemBox = item.getBoundingClientRect();
    const top = box.top + scrolling.clientTop;

    return itemBox.top >= top - 0.5 && itemBox.bottom <= top + scrolling.clientHeight + 0.5;
}

// Scrolls the scrolling element, and nothing else, by the least that brings the item fully into its visible box.
function scrollIntoView(item, scrolling) {
    const box = scrolling.getBoundingClientRect();
    const itemBox = item.getBoundingClientRect();
    const top = box.top + scrolling.clientTop;
    const bottom = top + scrolling.clientHeight;

    if (itemBox.top < top) {
        scrolling.scrollTop -= top - itemBox.top;
    } else if (itemBox.bottom > bottom) {
        scrolling.scrollTop += itemBox.bottom - bottom;
    }
}
