import { mountDemo, unmountDemo, mountSandbox, unmountSandbox } from './demo-harness.js';

let lastFocusBeforeModal = null;
let lastFocusBeforeNavPopup = null;
let globalListenersAttached = false;
let activeNavGroup = null;

const NAV_POPUP_GROUPS = {
    overview: {
        title: 'Overview',
        subtitle: 'Jump to the dashboard hub or run multi-attribute search queries.'
    },
    learn: {
        title: 'Learn',
        subtitle: 'Deep technical guides for programming languages, engines, graphics, math, and architecture.'
    },
    build: {
        title: 'Build',
        subtitle: 'Hands-on code sandbox, game mechanics, scene hierarchies, and live 60Hz simulations.'
    },
    resources: {
        title: 'Resources',
        subtitle: 'Starter .ZIP archives, reusable code snippets, design patterns, and diagnostic tables.'
    },
    personal: {
        title: 'Personal',
        subtitle: 'Your saved bookmarks and recently inspected documentation across sessions.'
    }
};

function openNavPopup(group) {
    const popup = document.getElementById('grail-nav-popup');
    if (!popup || !NAV_POPUP_GROUPS[group]) return;

    if (!popup.classList.contains('open')) {
        lastFocusBeforeNavPopup = document.activeElement;
    }

    activeNavGroup = group;
    const meta = NAV_POPUP_GROUPS[group];
    const titleEl = document.getElementById('grail-nav-popup-title');
    const subEl = document.getElementById('grail-nav-popup-subtitle');
    if (titleEl) titleEl.textContent = meta.title;
    if (subEl) subEl.textContent = meta.subtitle;

    document.querySelectorAll('[data-nav-trigger]').forEach((btn) => {
        btn.setAttribute('aria-expanded', String(btn.getAttribute('data-nav-trigger') === group));
    });

    popup.querySelectorAll('[data-nav-popup-tab]').forEach((tab) => {
        const active = tab.getAttribute('data-nav-popup-tab') === group;
        tab.classList.toggle('active', active);
        tab.setAttribute('aria-selected', String(active));
    });

    popup.querySelectorAll('[data-nav-popup-panel]').forEach((panel) => {
        const show = panel.getAttribute('data-nav-popup-panel') === group;
        panel.classList.toggle('grail-tab-pane-hidden', !show);
    });

    popup.classList.add('open');
    document.body.classList.add('grail-nav-popup-open');
}

function closeNavPopup() {
    const popup = document.getElementById('grail-nav-popup');
    activeNavGroup = null;
    document.querySelectorAll('[data-nav-trigger]').forEach((btn) => {
        btn.setAttribute('aria-expanded', 'false');
    });
    if (!popup || !popup.classList.contains('open')) return;

    popup.classList.remove('open');
    document.body.classList.remove('grail-nav-popup-open');
    if (lastFocusBeforeNavPopup instanceof HTMLElement) {
        lastFocusBeforeNavPopup.focus();
    }
}

function initGlobalListeners() {
    if (globalListenersAttached) return;
    globalListenersAttached = true;

    document.addEventListener('keydown', (e) => {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
            e.preventDefault();
            closeNavPopup();
            openSearchModal();
        } else if (e.key === 'Escape') {
            closeSearchModal();
            closeNavPopup();
            const sb = document.getElementById('grail-sidebar');
            if (sb?.classList.contains('open')) {
                sb.classList.remove('open');
                document.body.classList.remove('grail-drawer-open');
            }
        }
    });

    document.addEventListener('click', async (e) => {
        const target = e.target;
        if (!(target instanceof Element)) return;

        const navTrigger = target.closest('[data-nav-trigger]');
        if (navTrigger instanceof HTMLElement) {
            const group = navTrigger.dataset.navTrigger;
            if (group) {
                if (activeNavGroup === group && document.getElementById('grail-nav-popup')?.classList.contains('open')) {
                    closeNavPopup();
                } else {
                    closeSearchModal();
                    openNavPopup(group);
                }
            }
            return;
        }

        const navPopupTab = target.closest('[data-nav-popup-tab]');
        if (navPopupTab instanceof HTMLElement) {
            const group = navPopupTab.dataset.navPopupTab;
            if (group) openNavPopup(group);
            return;
        }

        if (target.closest('[data-nav-popup-close]') || target.id === 'grail-nav-popup' || target.closest('.grail-nav-popup-card')) {
            closeNavPopup();
            if (!target.closest('.grail-nav-popup-card')) return;
        }

        if (target.closest('[data-sidebar-toggle]')) {
            const sb = document.getElementById('grail-sidebar');
            if (sb) {
                const open = sb.classList.toggle('open');
                document.body.classList.toggle('grail-drawer-open', open);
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
        if (copyBtn) {
            const codeEl = copyBtn.closest('.grail-codeblock')?.querySelector('pre code');
            if (codeEl) {
                await navigator.clipboard.writeText(codeEl.textContent || '');
                const orig = copyBtn.textContent;
                copyBtn.textContent = '✓ Copied';
                setTimeout(() => { copyBtn.textContent = orig; }, 1400);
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

    lastFocusBeforeModal = document.activeElement;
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
        return;
    }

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
    applyTheme(getCurrentTheme() === 'light' ? 'dark' : 'light');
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

function initPageModules() {
    initGlobalListeners();
    syncThemeToggle();
    initSearchInput();
    closeNavPopup();
    document.getElementById('grail-sidebar')?.classList.remove('open');
    document.body.classList.remove('grail-drawer-open');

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
