(function (window, document) {
    'use strict';

    function normalizeTab(tabName) {
        if (tabName === 'submissions' || tabName === '#submissions') {
            return 'submissions';
        }
        if (tabName === 'settings' || tabName === '#settings') {
            return 'settings';
        }
        return 'overview';
    }

    function initProfileTabs() {
        var wrapper = document.querySelector('.profile-page-wrapper[data-active-tab]');
        if (!wrapper) {
            return;
        }

        var navButtons = wrapper.querySelectorAll('.profile-segmented-btn[data-profile-tab]');
        var panes = wrapper.querySelectorAll('.profile-tab-pane[data-profile-pane]');
        var triggers = wrapper.querySelectorAll('.js-profile-tab-link[data-profile-tab]');

        function activateTab(tabName, hashMode) {
            var target = normalizeTab(tabName);
            wrapper.setAttribute('data-active-tab', target);

            Array.prototype.forEach.call(navButtons, function (btn) {
                var active = btn.getAttribute('data-profile-tab') === target;
                btn.classList.toggle('is-active', active);
                if (active) {
                    btn.setAttribute('aria-current', 'page');
                } else {
                    btn.removeAttribute('aria-current');
                }
            });

            Array.prototype.forEach.call(panes, function (pane) {
                pane.classList.toggle('is-active', pane.getAttribute('data-profile-pane') === target);
            });

            if (hashMode) {
                var nextHash = '#' + target;
                if (window.location.hash !== nextHash) {
                    if (hashMode === 'replace' && window.history && window.history.replaceState) {
                        window.history.replaceState(null, '', nextHash);
                    } else if (window.history && window.history.pushState) {
                        window.history.pushState(null, '', nextHash);
                    } else {
                        window.location.hash = nextHash;
                    }
                }
            }

            if (window.BRIK && typeof window.BRIK.renderIcons === 'function') {
                window.BRIK.renderIcons();
            }
        }

        Array.prototype.forEach.call(triggers, function (el) {
            el.addEventListener('click', function (event) {
                if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
                    return;
                }
                event.preventDefault();
                activateTab(el.getAttribute('data-profile-tab'), 'push');
            });
        });

        window.addEventListener('hashchange', function () {
            activateTab(window.location.hash, false);
        });

        var serverTab = wrapper.getAttribute('data-active-tab');
        if (serverTab === 'settings' || serverTab === 'submissions') {
            activateTab(serverTab, 'replace');
        } else if (window.location.hash === '#settings' || window.location.hash === '#submissions') {
            activateTab(window.location.hash, false);
        }
    }

    if (window.BRIK && typeof window.BRIK.onReady === 'function') {
        window.BRIK.onReady(initProfileTabs);
    } else {
        document.addEventListener('DOMContentLoaded', initProfileTabs);
    }
})(window, document);
