// Shared interactions for the admin shell and standalone account pages.
(() => {
    const themeToggle = document.querySelector('#themeToggle');
    const themeKey = 'iskolink-theme';

    function setTheme(theme) {
        if (theme === 'dark') document.documentElement.dataset.theme = 'dark';
        else delete document.documentElement.dataset.theme;
        try { localStorage.setItem(themeKey, theme); } catch { }
        if (themeToggle) {
            const nextLabel = theme === 'dark' ? 'Switch to light mode' : 'Switch to dark mode';
            themeToggle.setAttribute('aria-label', nextLabel);
            themeToggle.title = nextLabel;
        }
    }

    if (themeToggle) {
        let current = document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light';
        const label = current === 'dark' ? 'Switch to light mode' : 'Switch to dark mode';
        themeToggle.setAttribute('aria-label', label);
        themeToggle.title = label;
        themeToggle.addEventListener('click', () => {
            current = current === 'dark' ? 'light' : 'dark';
            setTheme(current);
        });
    }

    document.querySelectorAll('.admin-password-toggle').forEach(toggle => {
        toggle.addEventListener('click', () => {
            const input = toggle.parentElement.querySelector('input');
            if (!input) return;
            const visible = input.type === 'password';
            input.type = visible ? 'text' : 'password';
            toggle.classList.toggle('is-visible', visible);
            toggle.setAttribute('aria-pressed', String(visible));
            const label = visible ? 'Hide password' : 'Show password';
            toggle.setAttribute('aria-label', label);
            toggle.title = label;
        });
    });
})();
