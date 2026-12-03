(function (window, document) {
    'use strict';

    var readyCallbacks = [];

    function onReady(callback) {
        if (document.readyState !== 'loading') {
            callback();
            return;
        }
        readyCallbacks.push(callback);
    }

    document.addEventListener('DOMContentLoaded', function () {
        readyCallbacks.forEach(function (callback) {
            callback();
        });
        readyCallbacks = [];
    });

    function prefersReducedMotion() {
        return !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
    }

    function renderIcons() {
        if (window.lucide && window.lucide.createIcons) {
            window.lucide.createIcons();
        }
    }

    var THEME_KEY = 'brik-theme';
    var root = document.documentElement;

    function storeTheme(value) {
        try {
            window.localStorage.setItem(THEME_KEY, value);
        } catch (e) {
        }
    }

    function currentTheme() {
        return root.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
    }

    function initTheme() {
        if (root.hasAttribute('data-theme-lock')) {
            return;
        }

        var buttons = document.querySelectorAll('.js-theme-toggle');

        function sync() {
            var dark = currentTheme() === 'dark';
            Array.prototype.forEach.call(buttons, function (button) {
                var label = dark ? button.getAttribute('data-label-to-light') : button.getAttribute('data-label-to-dark');
                if (label) {
                    button.setAttribute('aria-label', label);
                    button.setAttribute('title', label);
                }
                button.setAttribute('aria-pressed', dark ? 'true' : 'false');
            });
        }

        Array.prototype.forEach.call(buttons, function (button) {
            button.addEventListener('click', function () {
                var next = currentTheme() === 'dark' ? 'light' : 'dark';
                root.setAttribute('data-theme', next);
                root.setAttribute('data-bs-theme', next);
                storeTheme(next);
                sync();
            });
        });

        sync();
    }

    function initSubmitOnce() {
        document.addEventListener('submit', function () {
            if (typeof window.Page_IsValid !== 'undefined' && !window.Page_IsValid) {
                return;
            }
            var button = document.activeElement;
            if (button && button.getAttribute && button.getAttribute('data-brik-once') === 'true') {
                window.setTimeout(function () {
                    button.disabled = true;
                    button.classList.add('disabled');
                }, 0);
            }
        }, true);
    }

    var scrollCallbacks = [];
    var scrollTicking = false;

    function currentScrollY() {
        return window.scrollY || window.pageYOffset || root.scrollTop || 0;
    }

    function onScrollFrame(callback) {
        scrollCallbacks.push(callback);
        if (scrollCallbacks.length > 1) {
            return;
        }
        window.addEventListener('scroll', function () {
            if (scrollTicking) {
                return;
            }
            scrollTicking = true;
            window.requestAnimationFrame(function () {
                scrollTicking = false;
                scrollCallbacks.forEach(function (cb) {
                    cb();
                });
            });
        }, { passive: true });
    }

    function initSmartHeader() {
        var header = document.querySelector('.app-header');
        if (!header) {
            return;
        }

        var lastScrollY = currentScrollY();
        var scrollUpDistance = 0;
        var threshold = 8;
        var pinThreshold = 50;

        function menuOpen() {
            return !!header.querySelector('.collapse.show, .collapsing, .dropdown-menu.show');
        }

        function updateHeader() {
            var y = currentScrollY();

            if (y <= pinThreshold || menuOpen()) {
                header.classList.remove('is-hidden');
                header.classList.toggle('is-pinned', y > pinThreshold);
                lastScrollY = y;
                scrollUpDistance = 0;
                return;
            }

            var delta = y - lastScrollY;
            if (delta > 0) {
                scrollUpDistance = 0;
                header.classList.add('is-hidden', 'is-pinned');
            } else {
                scrollUpDistance += Math.abs(delta);
                if (scrollUpDistance >= threshold) {
                    header.classList.remove('is-hidden');
                    header.classList.add('is-pinned');
                }
            }
            lastScrollY = y;
        }

        onScrollFrame(updateHeader);
    }

    function initBackToTop() {
        var button = document.querySelector('.back-to-top');
        if (!button) {
            return;
        }

        button.removeAttribute('hidden');

        function update() {
            var visible = currentScrollY() > Math.max(400, window.innerHeight * 0.6);
            button.classList.toggle('is-visible', visible);
        }

        button.addEventListener('click', function () {
            var header = document.querySelector('.app-header');
            if (header) {
                header.classList.remove('is-hidden');
            }

            window.scrollTo({ top: 0, behavior: prefersReducedMotion() ? 'auto' : 'smooth' });

            var target = document.querySelector('.app-logo');
            if (target && target.focus) {
                try {
                    target.focus({ preventScroll: true });
                } catch (e) {
                    target.focus();
                }
            }
        });

        onScrollFrame(update);
        update();
    }

    function initAutoHideAlerts() {
        var elements = document.querySelectorAll('[data-autohide-ms]');
        if (!elements.length) {
            return;
        }

        function scheduleHide(el) {
            var delay = parseInt(el.getAttribute('data-autohide-ms'), 10);
            if (!delay || delay <= 0 || el.style.display === 'none') {
                return;
            }
            if (el._brikHideTimer) {
                window.clearTimeout(el._brikHideTimer);
            }
            el._brikHideTimer = window.setTimeout(function () {
                el.style.display = 'none';
            }, delay);
        }

        Array.prototype.forEach.call(elements, function (el) {
            scheduleHide(el);
            if (typeof window.MutationObserver === 'function') {
                new window.MutationObserver(function () {
                    if (el.style.display !== 'none') {
                        scheduleHide(el);
                    }
                }).observe(el, { attributes: true, attributeFilter: ['style'] });
            }
        });
    }

    function initPasswordToggles() {
        document.addEventListener('click', function (event) {
            var button = event.target && event.target.closest ? event.target.closest('.js-pw-toggle') : null;
            if (!button) {
                return;
            }
            var wrapper = button.closest('.brik-auth-password');
            var input = wrapper ? wrapper.querySelector('input') : null;
            if (!input) {
                return;
            }
            var showing = input.type === 'password';
            input.type = showing ? 'text' : 'password';
            button.setAttribute('aria-pressed', showing ? 'true' : 'false');
            var label = showing ? button.getAttribute('data-label-hide') : button.getAttribute('data-label-show');
            if (label) {
                button.setAttribute('aria-label', label);
                button.setAttribute('title', label);
            }
        });
    }

    onReady(renderIcons);
    onReady(initTheme);
    onReady(initSmartHeader);
    onReady(initBackToTop);
    onReady(initAutoHideAlerts);
    initPasswordToggles();
    initSubmitOnce();

    window.BRIK = {
        onReady: onReady,
        prefersReducedMotion: prefersReducedMotion,
        renderIcons: renderIcons
    };
})(window, document);
