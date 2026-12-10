(function (window, document) {
    'use strict';

    function refreshEditor() {
        var host = document.querySelector('[data-brik-editor]');
        if (host && host.brikEditor && typeof host.brikEditor.refresh === 'function') {
            host.brikEditor.refresh();
        }
    }

    function setHidden(el, hide) {
        if (!el) return;
        if (hide) {
            el.setAttribute('hidden', 'hidden');
        } else {
            el.removeAttribute('hidden');
        }
    }

    function initDrawer() {
        var btnOpen = document.getElementById('btnOpenProblemDrawer');
        var btnClose = document.getElementById('btnCloseProblemDrawer');
        var drawer = document.getElementById('wsProblemDrawer');
        var backdrop = document.getElementById('wsProblemBackdrop');
        var inpSearch = document.getElementById('wsDrawerSearch');
        var selDiff = document.getElementById('wsDrawerDiff');
        var selStatus = document.getElementById('wsDrawerStatus');
        var diffWrap = document.getElementById('wsDrawerDiffWrap');
        var statusWrap = document.getElementById('wsDrawerStatusWrap');
        var listEl = document.getElementById('wsDrawerList');
        var emptyEl = document.getElementById('wsDrawerEmpty');
        var countEl = document.getElementById('wsDrawerCount');
        var btnReset = document.getElementById('btnResetDrawerFilter');

        if (!drawer || !btnOpen) return;

        var items = listEl ? Array.prototype.slice.call(listEl.querySelectorAll('.ws-drawer__item')) : [];

        function filterDrawer() {
            var q = inpSearch ? (inpSearch.value || '').trim().toLowerCase() : '';
            var d = selDiff ? (selDiff.value || '').toLowerCase() : '';
            var s = selStatus ? (selStatus.value || '').toLowerCase() : '';
            var visible = 0;

            items.forEach(function (item) {
                var text = (item.getAttribute('data-search') || '').toLowerCase();
                var diff = (item.getAttribute('data-diff') || '').toLowerCase();
                var status = (item.getAttribute('data-status') || '').toLowerCase();

                var match = (!q || text.indexOf(q) !== -1)
                    && (!d || diff === d)
                    && (!s || status === s);

                item.style.display = match ? '' : 'none';
                if (match) visible++;
            });

            if (countEl) {
                countEl.textContent = items.length ? '(' + visible + '/' + items.length + ')' : '';
            }
            if (emptyEl) {
                setHidden(emptyEl, !(visible === 0 && items.length > 0));
            }
            if (diffWrap) diffWrap.classList.toggle('is-active', !!d);
            if (statusWrap) statusWrap.classList.toggle('is-active', !!s);
        }

        function openDrawer(event) {
            if (event) event.preventDefault();
            drawer.classList.add('is-open');
            drawer.setAttribute('aria-hidden', 'false');
            btnOpen.setAttribute('aria-expanded', 'true');
            if (backdrop) {
                backdrop.classList.add('is-open');
                backdrop.setAttribute('aria-hidden', 'false');
            }
            filterDrawer();
        }

        function closeDrawer(restoreFocus) {
            if (!drawer.classList.contains('is-open')) return;
            drawer.classList.remove('is-open');
            drawer.setAttribute('aria-hidden', 'true');
            btnOpen.setAttribute('aria-expanded', 'false');
            if (backdrop) {
                backdrop.classList.remove('is-open');
                backdrop.setAttribute('aria-hidden', 'true');
            }
            if (restoreFocus) {
                btnOpen.focus();
            }
        }

        btnOpen.addEventListener('click', openDrawer);
        if (btnClose) btnClose.addEventListener('click', function () { closeDrawer(true); });
        if (backdrop) backdrop.addEventListener('click', function () { closeDrawer(false); });

        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape' && !event.defaultPrevented && drawer.classList.contains('is-open')) {
                event.preventDefault();
                closeDrawer(true);
            }
        });

        function dispatchChange(el) {
            if (!el) return;
            var ev;
            if (typeof window.Event === 'function') {
                ev = new window.Event('change', { bubbles: true });
            } else {
                ev = document.createEvent('HTMLEvents');
                ev.initEvent('change', true, false);
            }
            el.dispatchEvent(ev);
        }

        if (inpSearch) inpSearch.addEventListener('input', filterDrawer);
        if (selDiff) selDiff.addEventListener('change', filterDrawer);
        if (selStatus) selStatus.addEventListener('change', filterDrawer);
        if (btnReset) {
            btnReset.addEventListener('click', function () {
                if (inpSearch) inpSearch.value = '';
                if (selDiff) {
                    selDiff.value = '';
                    dispatchChange(selDiff);
                }
                if (selStatus) {
                    selStatus.value = '';
                    dispatchChange(selStatus);
                }
                filterDrawer();
                if (window.BRIK && typeof window.BRIK.toast === 'function') {
                    window.BRIK.toast('Đã làm mới danh sách bài tập.', 'success');
                }
            });
        }

        filterDrawer();
    }

    function initTimer() {
        var btnOpen = document.getElementById('wsTimerOpen');
        var box = document.getElementById('wsTimer');
        var btnClose = document.getElementById('wsTimerClose');
        var btnToggle = document.getElementById('wsTimerToggle');
        var btnReset = document.getElementById('wsTimerReset');
        var timeEl = document.getElementById('wsTimerTime');
        var iconPlay = document.getElementById('wsTimerIcoPlay');
        var iconPause = document.getElementById('wsTimerIcoPause');
        var wsRoot = document.querySelector('.ws');

        if (!btnOpen || !box || !btnToggle || !timeEl) return;

        var slug = wsRoot ? (wsRoot.getAttribute('data-ws-slug') || '') : '';
        var storageKey = 'brik-ws-timer:' + (slug || window.location.pathname).toLowerCase();
        var state = { open: false, accMs: 0, startedAt: 0 };
        var tickHandle = null;

        function load() {
            try {
                var raw = window.localStorage.getItem(storageKey);
                if (!raw) return;
                var parsed = JSON.parse(raw);
                state.open = !!parsed.open;
                state.accMs = Math.max(0, Number(parsed.accMs) || 0);
                state.startedAt = Math.max(0, Number(parsed.startedAt) || 0);
            } catch (e) {
            }
        }

        function save() {
            try {
                if (!state.open && state.accMs === 0 && !state.startedAt) {
                    window.localStorage.removeItem(storageKey);
                } else {
                    window.localStorage.setItem(storageKey, JSON.stringify(state));
                }
            } catch (e) {
            }
        }

        function elapsed() {
            return state.accMs + (state.startedAt ? Math.max(0, Date.now() - state.startedAt) : 0);
        }

        function pad(n) {
            return (n < 10 ? '0' : '') + n;
        }

        function renderTime() {
            var total = Math.floor(elapsed() / 1000);
            var h = Math.floor(total / 3600);
            var m = Math.floor((total % 3600) / 60);
            var sec = total % 60;
            timeEl.textContent = pad(h) + ':' + pad(m) + ':' + pad(sec);
        }

        function render() {
            var running = !!state.startedAt;
            setHidden(box, !state.open);
            setHidden(btnOpen, state.open);
            btnOpen.setAttribute('aria-expanded', state.open ? 'true' : 'false');
            box.classList.toggle('is-running', running);

            setHidden(iconPlay, running);
            setHidden(iconPause, !running);

            var label = running
                ? btnToggle.getAttribute('data-label-pause')
                : btnToggle.getAttribute('data-label-start');
            if (label) {
                btnToggle.setAttribute('title', label);
                btnToggle.setAttribute('aria-label', label);
            }
            btnToggle.setAttribute('aria-pressed', running ? 'true' : 'false');

            renderTime();

            if (running && !tickHandle) {
                tickHandle = window.setInterval(renderTime, 500);
            } else if (!running && tickHandle) {
                window.clearInterval(tickHandle);
                tickHandle = null;
            }
        }

        function start() {
            if (!state.startedAt) state.startedAt = Date.now();
        }

        function pause() {
            if (state.startedAt) {
                state.accMs = elapsed();
                state.startedAt = 0;
            }
        }

        btnOpen.addEventListener('click', function () {
            state.open = true;
            start();
            save();
            render();
            btnToggle.focus();
        });

        btnToggle.addEventListener('click', function () {
            if (state.startedAt) {
                pause();
            } else {
                start();
            }
            save();
            render();
        });

        if (btnReset) {
            btnReset.addEventListener('click', function () {
                state.accMs = 0;
                state.startedAt = 0;
                save();
                render();
            });
        }

        if (btnClose) {
            btnClose.addEventListener('click', function () {
                state.open = false;
                state.accMs = 0;
                state.startedAt = 0;
                save();
                render();
                btnOpen.focus();
            });
        }

        load();
        render();
    }

    function wireTablistKeyboard(tablist) {
        if (!tablist) return;
        tablist.addEventListener('keydown', function (event) {
            if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
            var tabs = Array.prototype.slice.call(tablist.querySelectorAll('[role="tab"]'));
            if (tabs.length < 2) return;
            var idx = tabs.indexOf(document.activeElement);
            if (idx === -1) return;
            event.preventDefault();
            var next = event.key === 'ArrowRight'
                ? (idx + 1) % tabs.length
                : (idx - 1 + tabs.length) % tabs.length;
            tabs[next].focus();
            tabs[next].click();
        });
    }

    function initLeftTabs() {
        var tabDesc = document.getElementById('tabProblemDesc');
        var tabDisc = document.getElementById('tabProblemDiscussions');
        var paneDesc = document.getElementById('paneProblemDesc');
        var paneDisc = document.getElementById('paneProblemDiscussions');
        var hfTab = document.querySelector('input[id$="hfActiveLeftTab"]');
        if (!tabDesc || !tabDisc || !paneDesc || !paneDisc) return;

        function activate(key) {
            var isDisc = key === 'discussion';
            tabDesc.classList.toggle('is-active', !isDisc);
            tabDesc.setAttribute('aria-selected', isDisc ? 'false' : 'true');
            tabDisc.classList.toggle('is-active', isDisc);
            tabDisc.setAttribute('aria-selected', isDisc ? 'true' : 'false');
            setHidden(paneDesc, isDisc);
            setHidden(paneDisc, !isDisc);
            if (hfTab) {
                hfTab.value = isDisc ? 'discussion' : 'desc';
            }
        }

        tabDesc.addEventListener('click', function () { activate('desc'); });
        tabDisc.addEventListener('click', function () { activate('discussion'); });
        wireTablistKeyboard(tabDesc.parentElement);

        var hash = window.location.hash || '';
        var anchor = hash === '#discussion' || /^#comment-\d+$/.test(hash)
            ? document.getElementById(hash.slice(1))
            : null;
        var initialKey = anchor
            ? 'discussion'
            : (hfTab && hfTab.value === 'discussion' ? 'discussion' : 'desc');
        activate(initialKey);

        if (anchor && paneDisc.contains(anchor)) {
            window.setTimeout(function () {
                anchor.scrollIntoView({ block: anchor.id === 'discussion' ? 'start' : 'center' });
            }, 0);
        }
    }

    function initRightTabs() {
        var panelPane = document.getElementById('pdPanelPane');
        if (!panelPane) return;

        var caseTabs = Array.prototype.slice.call(panelPane.querySelectorAll('[data-pd-case-tab]'));
        var casePanes = Array.prototype.slice.call(panelPane.querySelectorAll('[data-pd-case-pane]'));
        var resultTab = document.getElementById('tabPanelResult');
        var paneCases = document.getElementById('paneSampleCases');
        var paneResult = document.getElementById('paneRunResult');
        var hfTab = document.querySelector('input[id$="hfActiveRightTab"]');
        var hasResultBanner = !!panelPane.querySelector('.pd-result-box');

        function activateCase(index) {
            caseTabs.forEach(function (tab) {
                var active = tab.getAttribute('data-pd-case-tab') === String(index);
                tab.classList.toggle('is-active', active);
                tab.setAttribute('aria-selected', active ? 'true' : 'false');
            });
            casePanes.forEach(function (pane) {
                var active = pane.getAttribute('data-pd-case-pane') === String(index);
                setHidden(pane, !active);
            });
            if (resultTab) {
                resultTab.classList.remove('is-active');
                resultTab.setAttribute('aria-selected', 'false');
            }
            setHidden(paneCases, false);
            setHidden(paneResult, true);
            if (hfTab) hfTab.value = 'case';
        }

        function activateResult() {
            caseTabs.forEach(function (tab) {
                tab.classList.remove('is-active');
                tab.setAttribute('aria-selected', 'false');
            });
            if (resultTab) {
                resultTab.classList.add('is-active');
                resultTab.setAttribute('aria-selected', 'true');
            }
            setHidden(paneCases, true);
            setHidden(paneResult, false);
            if (hfTab) hfTab.value = 'result';
        }

        caseTabs.forEach(function (tab) {
            tab.addEventListener('click', function () {
                activateCase(tab.getAttribute('data-pd-case-tab'));
            });
        });

        if (resultTab) {
            resultTab.addEventListener('click', activateResult);
            wireTablistKeyboard(resultTab.parentElement);
        }

        if (hasResultBanner || (hfTab && hfTab.value === 'result') || caseTabs.length === 0) {
            activateResult();
        } else {
            activateCase(0);
        }

        if (hasResultBanner) {
            announceResult(panelPane.querySelector('.pd-result-box'));
        }
    }

    function announceResult(box) {
        if (!box || !window.BRIK || typeof window.BRIK.toast !== 'function') return;
        var msg = box.querySelector('.pd-result-box__msg');
        var text = (msg ? msg.textContent : box.textContent).replace(/\s+/g, ' ').trim();
        if (!text) return;

        var link = box.querySelector('a[href]');
        var key = link ? link.getAttribute('href') : text;
        try {
            if (window.sessionStorage.getItem('brik-pd-last-toast') === key) return;
            window.sessionStorage.setItem('brik-pd-last-toast', key);
        } catch (e) {
        }

        window.BRIK.toast(text, box.classList.contains('pd-result-box--error') ? 'error' : 'success');
    }

    function initSplitResizers() {
        var pdRoot = document.querySelector('.pd');
        var leftPane = document.querySelector('.pd-problem');
        var rightPane = document.getElementById('pdWorkPane');
        var editorPane = document.getElementById('pdEditorPane');
        var panelPane = document.getElementById('pdPanelPane');
        var resizerH = document.getElementById('pdResizerH');
        var resizerV = document.getElementById('pdResizerV');

        var KEY_X = 'brik-pd-split-x';
        var KEY_Y = 'brik-pd-split-y';

        function isDesktop() {
            return window.innerWidth >= 1100;
        }

        function applySizeX(pct) {
            if (!leftPane || !rightPane) return;
            leftPane.style.flex = '0 0 ' + pct.toFixed(2) + '%';
            rightPane.style.flex = '1 1 0%';
        }

        function applySizeY(pct) {
            if (!editorPane || !panelPane) return;
            editorPane.style.flex = '0 0 ' + pct.toFixed(2) + '%';
            panelPane.style.flex = '1 1 0%';
        }

        function applySavedSizes() {
            if (!isDesktop()) {
                if (leftPane) leftPane.style.flex = '';
                if (rightPane) rightPane.style.flex = '';
                if (editorPane) editorPane.style.flex = '';
                if (panelPane) panelPane.style.flex = '';
                refreshEditor();
                return;
            }
            try {
                var sx = parseFloat(window.localStorage.getItem(KEY_X));
                if (sx >= 28 && sx <= 72) applySizeX(sx);
                var sy = parseFloat(window.localStorage.getItem(KEY_Y));
                if (sy >= 28 && sy <= 78) applySizeY(sy);
            } catch (e) {
            }
            refreshEditor();
        }

        applySavedSizes();
        window.addEventListener('resize', applySavedSizes);

        if (resizerH && pdRoot && leftPane && rightPane) {
            resizerH.addEventListener('mousedown', function (event) {
                if (!isDesktop()) return;
                event.preventDefault();
                resizerH.classList.add('is-dragging');
                document.body.style.cursor = 'col-resize';
                document.body.style.userSelect = 'none';

                function onMove(ev) {
                    var rect = pdRoot.getBoundingClientRect();
                    if (rect.width <= 0) return;
                    var pct = Math.max(28, Math.min(72, ((ev.clientX - rect.left) / rect.width) * 100));
                    applySizeX(pct);
                    try { window.localStorage.setItem(KEY_X, pct.toFixed(2)); } catch (e) {}
                    refreshEditor();
                }

                function onUp() {
                    resizerH.classList.remove('is-dragging');
                    document.body.style.cursor = '';
                    document.body.style.userSelect = '';
                    document.removeEventListener('mousemove', onMove);
                    document.removeEventListener('mouseup', onUp);
                    refreshEditor();
                }

                document.addEventListener('mousemove', onMove);
                document.addEventListener('mouseup', onUp);
            });

            resizerH.addEventListener('dblclick', function () {
                leftPane.style.flex = '';
                rightPane.style.flex = '';
                try { window.localStorage.removeItem(KEY_X); } catch (e) {}
                refreshEditor();
            });
        }

        if (resizerV && rightPane && editorPane && panelPane) {
            resizerV.addEventListener('mousedown', function (event) {
                if (!isDesktop()) return;
                event.preventDefault();
                resizerV.classList.add('is-dragging');
                document.body.style.cursor = 'row-resize';
                document.body.style.userSelect = 'none';

                function onMove(ev) {
                    var rect = rightPane.getBoundingClientRect();
                    if (rect.height <= 0) return;
                    var pct = Math.max(28, Math.min(78, ((ev.clientY - rect.top) / rect.height) * 100));
                    applySizeY(pct);
                    try { window.localStorage.setItem(KEY_Y, pct.toFixed(2)); } catch (e) {}
                    refreshEditor();
                }

                function onUp() {
                    resizerV.classList.remove('is-dragging');
                    document.body.style.cursor = '';
                    document.body.style.userSelect = '';
                    document.removeEventListener('mousemove', onMove);
                    document.removeEventListener('mouseup', onUp);
                    refreshEditor();
                }

                document.addEventListener('mousemove', onMove);
                document.addEventListener('mouseup', onUp);
            });

            resizerV.addEventListener('dblclick', function () {
                editorPane.style.flex = '';
                panelPane.style.flex = '';
                try { window.localStorage.removeItem(KEY_Y); } catch (e) {}
                refreshEditor();
            });
        }
    }

    function initShortcuts() {
        document.addEventListener('keydown', function (event) {
            if (!(event.ctrlKey || event.metaKey) || event.key !== 'Enter') return;
            var target = event.target;
            if (target && target.closest && target.closest('#discussion')) return;

            var btn = event.shiftKey
                ? document.querySelector('.ws-btn-submit')
                : document.querySelector('.ws-btn-run');

            if (!btn || btn.classList.contains('disabled')) return;
            event.preventDefault();
            event.stopPropagation();
            btn.click();
        }, true);
    }

    function initEditorTheme() {
        var host = document.querySelector('[data-brik-editor]');
        if (!host || !host.brikEditor) return;

        function applyTheme() {
            var cm = host.brikEditor;
            if (cm && cm.getOption('theme') !== 'dracula') {
                cm.setOption('theme', 'dracula');
            }
        }

        applyTheme();

        if (typeof window.MutationObserver === 'function') {
            var observer = new window.MutationObserver(function () {
                window.setTimeout(applyTheme, 0);
            });
            observer.observe(document.documentElement, {
                attributes: true,
                attributeFilter: ['data-bs-theme']
            });
        }
    }

    function markEditorSelectMenus() {
        var triggers = document.querySelectorAll('.pd-editor .brik-select__trigger');
        Array.prototype.forEach.call(triggers, function (trigger) {
            var menu = document.getElementById(trigger.getAttribute('aria-controls') || '');
            if (menu) menu.classList.add('pd-editor-menu');
        });
    }

    function initEditorSelectMenu() {
        markEditorSelectMenus();
        window.setTimeout(markEditorSelectMenus, 0);
        var editor = document.querySelector('.pd-editor');
        if (editor) editor.addEventListener('pointerdown', markEditorSelectMenus, true);
    }

    function initAll() {
        initEditorSelectMenu();
        initDrawer();
        initTimer();
        initLeftTabs();
        initRightTabs();
        initSplitResizers();
        initShortcuts();
        initEditorTheme();
        window.setTimeout(refreshEditor, 60);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initAll);
    } else {
        initAll();
    }
})(window, document);
