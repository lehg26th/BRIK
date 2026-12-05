(function () {
    'use strict';
    var root = document.documentElement;
    root.classList.add('brik-js');
    try {
        if (window.localStorage.getItem('brik-adm-sidebar') === 'collapsed') {
            root.classList.add('adm-sidebar-collapsed');
        }
    } catch (e) {
    }
    if (root.hasAttribute('data-theme-lock')) {
        return;
    }
    var theme = null;
    try {
        theme = window.localStorage.getItem('brik-theme');
    } catch (e) {
    }
    if (theme === 'light' || theme === 'dark') {
        root.setAttribute('data-theme', theme);
        root.setAttribute('data-bs-theme', theme);
    } else {
        theme = window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
        root.setAttribute('data-theme', theme);
        root.setAttribute('data-bs-theme', theme);
    }
})();
