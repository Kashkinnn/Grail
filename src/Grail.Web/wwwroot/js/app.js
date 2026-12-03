import { mountDemo, unmountDemo, mountSandbox, unmountSandbox } from './demo-harness.js';

let lastFocusBeforeModal = null;
let lastFocusBeforeDrawer = null;
let globalListenersAttached = false;
let activeNavGroup = null;

function announce(message) {
    const region = document.getElementById('grail-live-region');
    if (!region) return;
    region.textContent = '';
    requestAnimationFrame(() => {
        region.textContent = message;
    });
}

function setSidebarOpen(open, restoreFocus = false) {
    const sb = document.getElementById('grail-sidebar');
    if (!sb) return;

    if (open && !sb.classList.contains('open')) {
        lastFocusBeforeDrawer = document.activeElement;
    }

    sb.classList.toggle('open', open);
    document.body.classList.toggle('grail-drawer-open', open);
    document.querySelectorAll('button[data-sidebar-toggle]').forEach((btn) => {
        btn.setAttribute('aria-expanded', String(open));
    });

    if (open) {
        const firstFocusable = sb.querySelector('a[href], button:not([disabled])');
        if (firstFocusable instanceof HTMLElement) {
            firstFocusable.focus();
        }
    } else if (restoreFocus && lastFocusBeforeDrawer instanceof HTMLElement) {
        lastFocusBeforeDrawer.focus();
    }
}

function trapContainerFocus(e, container) {
    if (!container || !container.classList.contains('open') || e.key !== 'Tab') return;

    const focusables = Array.from(
        container.querySelectorAll('a[href], button:not([disabled]), input:not([disabled]), [tabindex]:not([tabindex="-1"])')
    ).filter((el) => el instanceof HTMLElement && el.offsetParent !== null);

    if (focusables.length === 0) return;

    const first = focusables[0];
    const last = focusables[focusables.length - 1];
    if (!container.contains(document.activeElement)) {
        e.preventDefault();
        (e.shiftKey ? last : first).focus();
        return;
    }

    if (e.shiftKey && document.activeElement === first) {
        e.preventDefault();
        last.focus();
    } else if (!e.shiftKey && document.activeElement === last) {
        e.preventDefault();
        first.focus();
    }
}

function trapActiveOverlayFocus(e) {
    const modal = document.getElementById('grail-search-modal');
    if (modal?.classList.contains('open')) {
        trapContainerFocus(e, modal);
        return;
    }
    const sidebar = document.getElementById('grail-sidebar');
    if (sidebar?.classList.contains('open')) {
        trapContainerFocus(e, sidebar);
    }
}

function openNavDropdown(group) {
    closeAllNavDropdowns(false);
    const item = document.querySelector(`.grail-nav-item[data-nav-group="${group}"]`);
    const trigger = item?.querySelector('[data-nav-trigger]');
    if (!item || !trigger) return;

    activeNavGroup = group;
    item.classList.add('open');
    trigger.setAttribute('aria-expanded', 'true');
}

function closeAllNavDropdowns(restoreFocus = false) {
    const prevGroup = activeNavGroup;
    activeNavGroup = null;
    document.querySelectorAll('.grail-nav-item.open').forEach((item) => {
        item.classList.remove('open');
    });
    document.querySelectorAll('[data-nav-trigger]').forEach((btn) => {
        btn.setAttribute('aria-expanded', 'false');
    });
    if (restoreFocus && prevGroup) {
        const trigger = document.querySelector(`[data-nav-trigger="${prevGroup}"]`);
        if (trigger instanceof HTMLElement) {
            trigger.focus();
        }
    }
}

function initGlobalListeners() {
    if (globalListenersAttached) return;
    globalListenersAttached = true;

    document.addEventListener('keydown', (e) => {
        trapActiveOverlayFocus(e);
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
            e.preventDefault();
            closeAllNavDropdowns(false);
            openSearchModal();
        } else if (e.key === 'Escape') {
            const modal = document.getElementById('grail-search-modal');
            const sb = document.getElementById('grail-sidebar');
            if (modal?.classList.contains('open')) {
                closeSearchModal();
            } else if (activeNavGroup) {
                closeAllNavDropdowns(true);
            } else if (sb?.classList.contains('open')) {
                setSidebarOpen(false, true);
            }
        }
    });

    document.addEventListener('focusin', (e) => {
        if (!activeNavGroup) return;
        const activeItem = document.querySelector(`.grail-nav-item[data-nav-group="${activeNavGroup}"]`);
        if (activeItem && e.target instanceof Node && !activeItem.contains(e.target)) {
            closeAllNavDropdowns(false);
        }
    });

    document.addEventListener('click', async (e) => {
        const target = e.target;
        if (!(target instanceof Element)) return;

        const navTrigger = target.closest('[data-nav-trigger]');
        if (navTrigger instanceof HTMLElement) {
            const group = navTrigger.dataset.navTrigger;
            if (group) {
                if (activeNavGroup === group) {
                    closeAllNavDropdowns(false);
                } else {
                    closeSearchModal();
                    openNavDropdown(group);
                }
            }
            return;
        }

        if (target.closest('.grail-nav-dropdown-link')) {
            closeAllNavDropdowns(false);
        } else if (activeNavGroup && !target.closest('.grail-nav-item')) {
            closeAllNavDropdowns(false);
        }

        if (target.closest('[data-sidebar-close]')) {
            setSidebarOpen(false, true);
            return;
        }

        if (target.closest('[data-sidebar-toggle]')) {
            const sb = document.getElementById('grail-sidebar');
            if (sb) {
                const opening = !sb.classList.contains('open');
                setSidebarOpen(opening, !opening);
            }
            return;
        }

        const resFilter = target.closest('[data-res-filter]');
        if (resFilter instanceof HTMLElement) {
            handleResourceFilter(resFilter);
            return;
        }

        if (target.closest('[data-theme-toggle]')) {
            toggleTheme();
            return;
        }

        if (target.closest('[data-search-open]')) {
            openSearchModal();
            return;
        }

        if (target.closest('[data-search-close]') || target.id === 'grail-search-modal') {
            closeSearchModal();
            return;
        }

        const copyBtn = target.closest('[data-copy-code]');
        if (copyBtn instanceof HTMLElement) {
            const codeEl = copyBtn.closest('.grail-codeblock')?.querySelector('pre code');
            if (codeEl) {
                if (!copyBtn.dataset.origLabel) {
                    copyBtn.dataset.origLabel = copyBtn.textContent || 'Copy Code';
                }
                if (copyBtn.dataset.copyTimer) {
                    clearTimeout(Number(copyBtn.dataset.copyTimer));
                }
                try {
                    await navigator.clipboard.writeText(codeEl.textContent || '');
                    copyBtn.textContent = '✓ Copied';
                    announce('Code copied to clipboard.');
                } catch {
                    copyBtn.textContent = 'Copy failed';
                    announce('Unable to copy code to clipboard.');
                }
                const timerId = setTimeout(() => {
                    copyBtn.textContent = copyBtn.dataset.origLabel || 'Copy Code';
                    delete copyBtn.dataset.copyTimer;
                }, 1400);
                copyBtn.dataset.copyTimer = String(timerId);
            }
            return;
        }

        const engineTab = target.closest('[data-engine-tab]');
        if (engineTab instanceof HTMLElement) {
            const paneId = engineTab.dataset.engineTab;
            const section = engineTab.closest('section') || document;
            section.querySelectorAll('[data-engine-tab]').forEach((btn) => {
                const isSelected = btn === engineTab;
                btn.classList.toggle('active', isSelected);
                btn.setAttribute('aria-selected', String(isSelected));
            });
            section.querySelectorAll('[data-engine-pane]').forEach((pane) => {
                if (pane instanceof HTMLElement) {
                    const show = pane.dataset.enginePane === paneId;
                    pane.classList.toggle('grail-tab-pane-hidden', !show);
                    pane.style.display = show ? '' : 'none';
                }
            });
            return;
        }

        const bookmarkBtn = target.closest('[data-bookmark-btn]');
        if (bookmarkBtn instanceof HTMLElement) {
            await handleBookmarkToggle(bookmarkBtn);
            return;
        }

        if (target.closest('[data-tree-expand-all]')) {
            document.querySelectorAll('[data-tree-children]').forEach(el => el.classList.remove('collapsed'));
            document.querySelectorAll('[data-tree-toggle]').forEach(btn => {
                btn.textContent = '▾';
                btn.setAttribute('aria-expanded', 'true');
            });
            return;
        }

        if (target.closest('[data-tree-collapse-all]')) {
            document.querySelectorAll('[data-tree-children]').forEach((el, idx) => {
                if (idx > 0) el.classList.add('collapsed');
            });
            document.querySelectorAll('[data-tree-toggle]').forEach((btn, idx) => {
                if (idx > 0) {
                    btn.textContent = '▸';
                    btn.setAttribute('aria-expanded', 'false');
                }
            });
            return;
        }

        const treeToggle = target.closest('[data-tree-toggle]');
        if (treeToggle instanceof HTMLElement) {
            const id = treeToggle.dataset.treeToggle;
            const children = document.querySelector(`[data-tree-children="${id}"]`);
            if (children) {
                const collapsed = children.classList.toggle('collapsed');
                treeToggle.textContent = collapsed ? '▸' : '▾';
                treeToggle.setAttribute('aria-expanded', String(!collapsed));
            }
            return;
        }

        const treeSelect = target.closest('[data-tree-select]');
        if (treeSelect instanceof HTMLElement) {
            selectBlueprintNode(treeSelect);
        }
    });
}

function openSearchModal() {
    const modal = document.getElementById('grail-search-modal');
    const input = document.getElementById('grail-search-input');
    if (!modal || !input) return;

    if (!modal.classList.contains('open')) {
        lastFocusBeforeModal = document.activeElement;
    }
    modal.classList.add('open');
    input.focus();
    input.select();
}

function closeSearchModal() {
    const modal = document.getElementById('grail-search-modal');
    if (!modal || !modal.classList.contains('open')) return;

    modal.classList.remove('open');
    if (lastFocusBeforeModal instanceof HTMLElement) {
        lastFocusBeforeModal.focus();
    }
}

let searchDebounce = null;
function initSearchInput() {
    const input = document.getElementById('grail-search-input');
    const resultsBox = document.getElementById('grail-search-results');
    if (!input || !resultsBox || input.dataset.bound === '1') return;

    input.dataset.bound = '1';
    input.addEventListener('input', () => {
        clearTimeout(searchDebounce);
        const q = input.value.trim();
        if (!q) {
            resultsBox.replaceChildren();
            const hint = document.createElement('div');
            hint.className = 'grail-state-panel';
            hint.style.border = 'none';
            hint.textContent = 'Search across 7 programming languages, 4 game engines, 10 mechanics, scene blueprints, interactive demos, and starter archives.';
            resultsBox.appendChild(hint);
            return;
        }

        searchDebounce = setTimeout(async () => {
            try {
                const resp = await fetch(`/api/search?q=${encodeURIComponent(q)}&limit=12`);
                if (!resp.ok) return;
                const items = await resp.json();
                renderSearchResults(resultsBox, items);
            } catch {
                // Ignore transient abort
            }
        }, 120);
    });
}

function renderSearchResults(container, items) {
    container.replaceChildren();
    if (!Array.isArray(items) || items.length === 0) {
        const empty = document.createElement('div');
        empty.className = 'grail-state-panel';
        empty.style.border = 'none';
        empty.textContent = 'No matching entries found in The Grail.';
        container.appendChild(empty);
        announce('No matching entries found.');
        return;
    }

    announce(`${items.length} search ${items.length === 1 ? 'result' : 'results'} found.`);

    for (const item of items) {
        const a = document.createElement('a');
        a.className = 'grail-search-item';
        a.href = item.url;
        if (typeof item.url === 'string' && /^https?:\/\//i.test(item.url)) {
            a.target = '_blank';
            a.rel = 'noopener noreferrer';
        }
        a.addEventListener('click', () => closeSearchModal());

        const top = document.createElement('div');
        top.style.display = 'flex';
        top.style.justifyContent = 'space-between';
        top.style.gap = '8px';

        const title = document.createElement('strong');
        title.textContent = item.title;
        title.style.color = 'var(--text-primary)';

        const badge = document.createElement('span');
        badge.className = 'grail-badge grail-badge-gold';
        badge.textContent = item.category || item.entityKind;

        top.append(title, badge);

        const sub = document.createElement('div');
        sub.style.fontSize = '12.5px';
        sub.style.color = 'var(--text-secondary)';
        sub.textContent = item.subtitle;

        a.append(top, sub);
        container.appendChild(a);
    }
}

async function handleBookmarkToggle(btn) {
    const payload = {
        entityKind: btn.dataset.kind,
        slug: btn.dataset.slug,
        title: btn.dataset.title,
        subtitle: btn.dataset.subtitle || '',
        url: btn.dataset.url
    };

    try {
        const resp = await fetch('/api/bookmarks/toggle', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (resp.ok) {
            const data = await resp.json();
            const active = Boolean(data.bookmarked);
            btn.textContent = active ? '★ Bookmarked' : '☆ Bookmark';
            btn.setAttribute('aria-pressed', String(active));
            btn.classList.toggle('grail-btn-primary', active);
            announce(active ? 'Added to bookmarks.' : 'Removed from bookmarks.');
        }
    } catch {
        announce('Unable to update bookmark right now.');
    }
}

function selectBlueprintNode(btn) {
    document.querySelectorAll('.grail-tree-row.selected').forEach(el => el.classList.remove('selected'));
    btn.classList.add('selected');

    const inspector = document.getElementById('grail-blueprint-inspector');
    if (!inspector || !btn.dataset.nodeJson) return;

    const node = JSON.parse(btn.dataset.nodeJson);
    inspector.replaceChildren();

    const header = document.createElement('div');
    header.style.marginBottom = '12px';
    const num = document.createElement('div');
    num.className = 'grail-section-num';
    num.textContent = 'NODE INSPECTOR';
    const title = document.createElement('h3');
    title.style.margin = '2px 0 6px';
    title.textContent = node.Name;
    const typeBadge = document.createElement('span');
    typeBadge.className = 'grail-badge grail-badge-gold';
    typeBadge.textContent = node.NodeType;
    header.append(num, title, typeBadge);

    const desc = document.createElement('p');
    desc.style.color = 'var(--text-secondary)';
    desc.style.fontSize = 'var(--text-sm)';
    desc.textContent = node.Description || '';
    inspector.append(header, desc);

    if (node.ScriptRef) {
        const scriptBox = document.createElement('div');
        scriptBox.className = 'grail-callout';
        scriptBox.style.padding = '8px 12px';
        const lbl = document.createElement('strong');
        lbl.textContent = 'Attached Script: ';
        const code = document.createElement('code');
        code.style.fontFamily = 'var(--font-mono)';
        code.style.color = 'var(--accent)';
        code.textContent = node.ScriptRef;
        scriptBox.append(lbl, code);
        inspector.appendChild(scriptBox);
    }

    if (Array.isArray(node.Components) && node.Components.length > 0) {
        const compTitle = document.createElement('h4');
        compTitle.textContent = 'Components & Properties';
        compTitle.style.margin = '16px 0 8px';
        inspector.appendChild(compTitle);

        for (const c of node.Components) {
            const card = document.createElement('div');
            card.className = 'grail-card';
            card.style.padding = '12px 14px';
            card.style.marginBottom = '8px';

            const cname = document.createElement('strong');
            cname.style.color = 'var(--accent)';
            cname.textContent = c.Name;

            const cpurpose = document.createElement('div');
            cpurpose.style.fontSize = '13px';
            cpurpose.style.color = 'var(--text-secondary)';
            cpurpose.textContent = c.Purpose;
            card.append(cname, cpurpose);

            if (c.KeyProperties && Object.keys(c.KeyProperties).length > 0) {
                const props = document.createElement('div');
                props.style.fontSize = '12px';
                props.style.fontFamily = 'var(--font-mono)';
                props.style.color = 'var(--text-muted)';
                props.textContent = Object.entries(c.KeyProperties).map(([k, v]) => `${k}: ${v}`).join(' · ');
                card.appendChild(props);
            }
            inspector.appendChild(card);
        }
    }

    if (node.Configuration && Object.keys(node.Configuration).length > 0) {
        const cfgTitle = document.createElement('h4');
        cfgTitle.textContent = 'Node Configuration';
        cfgTitle.style.margin = '16px 0 8px';
        inspector.appendChild(cfgTitle);

        const list = document.createElement('ul');
        list.style.margin = '0';
        list.style.paddingLeft = '18px';
        list.style.fontSize = 'var(--text-sm)';
        for (const [k, v] of Object.entries(node.Configuration)) {
            const li = document.createElement('li');
            li.style.color = 'var(--text-secondary)';
            li.textContent = `${k}: ${v}`;
            list.appendChild(li);
        }
        inspector.appendChild(list);
    }
}

function handleResourceFilter(btn) {
    const section = btn.closest('[data-res-section]');
    if (!section) return;

    const group = btn.dataset.filterGroup || 'type';
    const value = btn.dataset.filterValue || 'all';

    if (group === 'level') {
        section.dataset.filterLevel = value;
    } else if (group === 'cost') {
        section.dataset.filterCost = value;
    } else {
        section.dataset.filterType = value;
    }

    section.querySelectorAll(`[data-res-filter][data-filter-group="${group}"]`).forEach((chip) => {
        const isSelected = chip === btn;
        chip.classList.toggle('active', isSelected);
        chip.setAttribute('aria-pressed', String(isSelected));
    });

    const activeType = section.dataset.filterType || 'all';
    const activeLevel = section.dataset.filterLevel || 'all';
    const activeCost = section.dataset.filterCost || 'all';

    let visibleCount = 0;
    section.querySelectorAll('[data-res-item]').forEach((card) => {
        if (!(card instanceof HTMLElement)) return;
        const matchType = activeType === 'all' || card.dataset.resType === activeType;
        const matchLevel = activeLevel === 'all' || card.dataset.resLevel === activeLevel;
        const matchCost = activeCost === 'all' || card.dataset.resCost === activeCost;
        const match = matchType && matchLevel && matchCost;
        card.classList.toggle('grail-res-hidden', !match);
        if (match) visibleCount++;
    });

    const countEl = section.querySelector('[data-res-count]');
    if (countEl) {
        countEl.textContent = String(visibleCount);
    }

    const emptyEl = section.querySelector('[data-res-empty]');
    if (emptyEl instanceof HTMLElement) {
        emptyEl.classList.toggle('grail-res-hidden', visibleCount > 0);
    }
}

const THEME_STORAGE_KEY = 'grail-theme';

function getCurrentTheme() {
    return document.documentElement.classList.contains('light') ? 'light' : 'dark';
}

function applyTheme(theme) {
    const isLight = theme === 'light';
    document.documentElement.classList.toggle('light', isLight);
    document.documentElement.classList.toggle('dark', !isLight);

    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) {
        meta.setAttribute('content', isLight ? '#F7F6F2' : '#0B0D10');
    }

    try {
        window.localStorage.setItem(THEME_STORAGE_KEY, isLight ? 'light' : 'dark');
    } catch {
        // Ignore storage errors in private browsing
    }

    syncThemeToggle();
}

function toggleTheme() {
    const next = getCurrentTheme() === 'light' ? 'dark' : 'light';
    applyTheme(next);
    announce(`Switched to ${next} theme.`);
}

function syncThemeToggle() {
    const isLight = getCurrentTheme() === 'light';
    document.querySelectorAll('[data-theme-toggle]').forEach((btn) => {
        btn.setAttribute('aria-pressed', String(isLight));
        btn.setAttribute('aria-label', isLight ? 'Switch to dark theme' : 'Switch to light theme');
        const label = btn.querySelector('[data-theme-label]');
        if (label) {
            label.textContent = isLight ? 'Dark' : 'Light';
        }
    });
}

function syncThemeFromStorage() {
    let theme = getCurrentTheme();
    try {
        const stored = window.localStorage.getItem(THEME_STORAGE_KEY);
        if (stored === 'light' || stored === 'dark') {
            theme = stored;
        } else if (window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches) {
            theme = 'light';
        }
    } catch {
        // Keep current DOM theme
    }

    const isLight = theme === 'light';
    document.documentElement.classList.toggle('light', isLight);
    document.documentElement.classList.toggle('dark', !isLight);
    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) {
        meta.setAttribute('content', isLight ? '#F7F6F2' : '#0B0D10');
    }
    syncThemeToggle();
}

function initPageModules() {
    initGlobalListeners();
    syncThemeFromStorage();
    initSearchInput();
    closeAllNavDropdowns(false);
    setSidebarOpen(false, false);

    const rootNode = document.querySelector('[data-tree-select].selected');
    if (rootNode instanceof HTMLElement) {
        selectBlueprintNode(rootNode);
    }

    unmountDemo();
    const demoHost = document.getElementById('grail-demo-host');
    if (demoHost instanceof HTMLElement) {
        mountDemo(demoHost);
    }

    unmountSandbox();
    const sandboxHost = document.getElementById('grail-sandbox-host');
    if (sandboxHost instanceof HTMLElement) {
        mountSandbox(sandboxHost);
    }
}

document.addEventListener('DOMContentLoaded', initPageModules);
if (window.Blazor) {
    window.Blazor.addEventListener('enhancedload', initPageModules);
}
