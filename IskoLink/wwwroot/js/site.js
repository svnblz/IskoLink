// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(function () {
    var buttons = document.querySelectorAll('.admin-password-toggle');
    buttons.forEach(function (btn) {
        var wrapper = btn.closest('.admin-password-wrap');
        var input = wrapper && wrapper.querySelector('input');
        if (!input) return;

        btn.addEventListener('click', function () {
            var show = input.getAttribute('type') === 'password';
            input.setAttribute('type', show ? 'text' : 'password');
            btn.classList.toggle('is-visible', show);
            btn.setAttribute('aria-pressed', show ? 'true' : 'false');
            btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
            btn.setAttribute('title', show ? 'Hide password' : 'Show password');
        });
    });
})();

(function () {
    var key = 'iskolink-theme';
    var root = document.documentElement;
    var btn = document.getElementById('themeToggle');

    function apply(theme) {
        if (theme === 'dark') root.setAttribute('data-theme', 'dark');
        else root.removeAttribute('data-theme');

        if (btn) {
            var dark = theme === 'dark';
            btn.setAttribute('aria-label', dark ? 'Switch to light mode' : 'Switch to dark mode');
            btn.setAttribute('title', dark ? 'Switch to light mode' : 'Switch to dark mode');
        }
    }

    var saved = localStorage.getItem(key);
    if (saved !== 'dark' && saved !== 'light') {
        saved = (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches) ? 'dark' : 'light';
        // default to light to respect existing design unless user chose
        saved = 'light';
    }
    // if user never chose, keep light (no class) unless they explicitly saved
    if (localStorage.getItem(key) === 'dark') apply('dark');
    else apply('light');

    if (btn) {
        btn.addEventListener('click', function () {
            var isDark = root.getAttribute('data-theme') === 'dark';
            var next = isDark ? 'light' : 'dark';
            localStorage.setItem(key, next);
            apply(next);
        });
    }
})();
