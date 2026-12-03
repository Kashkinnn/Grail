(function () {
    const STORAGE_KEY = 'grail-theme';
    const root = document.documentElement;
    let theme = 'dark';

    try {
        const stored = window.localStorage.getItem(STORAGE_KEY);
        if (stored === 'light' || stored === 'dark') {
            theme = stored;
        } else if (window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches) {
            theme = 'light';
        }
    } catch {
        // Fallback to default dark theme if storage is unavailable
    }

    root.classList.toggle('light', theme === 'light');
    root.classList.toggle('dark', theme !== 'light');

    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) {
        meta.setAttribute('content', theme === 'light' ? '#F7F6F2' : '#0B0D10');
    }
})();
