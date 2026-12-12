// Keys a tab list handles. Their browser default would scroll the page (Home and End) or a scrolling container.
const TAB_KEYS = ['ArrowLeft', 'ArrowRight', 'Home', 'End'];

// Cancels the browser default of the keys a tab list handles in .NET. Tab, Enter and Space keep theirs, and so do
// shortcuts with Alt, Control or Meta, such as Alt+Left, which goes back: the tab list doesn't handle them.
export function initializeTabKeys(tabList) {
    if (!tabList || tabList._maviTabKeysCleanup) return;

    const handleKeyDown = (event) => {
        if (event.altKey || event.ctrlKey || event.metaKey) return;

        if (TAB_KEYS.includes(event.key)) {
            event.preventDefault();
        }
    };

    tabList.addEventListener('keydown', handleKeyDown);

    tabList._maviTabKeysCleanup = () => tabList.removeEventListener('keydown', handleKeyDown);
}

export function disposeTabKeys(tabList) {
    if (tabList && tabList._maviTabKeysCleanup) {
        tabList._maviTabKeysCleanup();
        delete tabList._maviTabKeysCleanup;
    }
}

// The element ids of the tab buttons, in the order the page lists them. Tabs that were inserted, removed or moved after
// the first render are in their place here, where .NET only knows the order they were created in.
export function getTabOrder(tabList) {
    return tabList ? Array.from(tabList.querySelectorAll('[role="tab"]'), (tab) => tab.id) : [];
}
