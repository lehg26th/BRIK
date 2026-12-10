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
        var resultCard = panelPane.querySelector('.pd-result-card');
        var hasResultBanner = !!resultCard;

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

        if (resultCard) {
            initSubmissionResultCard(panelPane, resultCard, caseTabs);
        }
    }

    function shortVerdictCode(verdict) {
        switch (verdict) {
            case 'Accepted': return 'AC';
            case 'WrongAnswer': return 'WA';
            case 'TimeLimitExceeded': return 'TLE';
            case 'MemoryLimitExceeded': return 'MLE';
            case 'RuntimeError': return 'RE';
            case 'CompilationError': return 'CE';
            case 'InternalError': return 'IE';
            default: return '';
        }
    }

    function toastOnce(key, message, type) {
        if (!message || !window.BRIK || typeof window.BRIK.toast !== 'function') return;
        try {
            if (window.sessionStorage.getItem(key) === '1') return;
            window.sessionStorage.setItem(key, '1');
        } catch (e) {
        }
        window.BRIK.toast(message, type);
    }

    function initSubmissionResultCard(panelPane, card, caseTabs) {
        if (!card) return;

        var submissionId = card.getAttribute('data-pd-submission-id');
        var statusUrl = card.getAttribute('data-pd-status-url');
        var msgEl = card.querySelector('[data-pd-result-msg]');

        if (card.classList.contains('pd-result-card--static-error') || !submissionId || !statusUrl) {
            var errText = msgEl ? msgEl.textContent.replace(/\s+/g, ' ').trim() : '';
            if (errText) {
                toastOnce('brik-pd-err:' + errText, errText, 'error');
            }
            return;
        }

        var verdictBadge = card.querySelector('[data-pd-verdict-badge]');
        var metaEl = card.querySelector('[data-pd-result-meta]');
        var runtimeHead = document.getElementById('pdResultRuntimeChip');
        var submitStats = document.getElementById('pdSubmitStats');
        var testsChip = document.getElementById('pdResultTestsChip');
        var submitRuntimeMetric = document.getElementById('pdSubmitRuntimeMetric');
        var submitRuntimeVal = document.getElementById('pdSubmitRuntimeVal');
        var perfChip = document.getElementById('pdResultPerfChip');
        var casesHost = document.getElementById('pdResultCases');
        var caseDetailBox = document.getElementById('pdResultCaseDetail');
        var caseTitleEl = document.getElementById('pdResultCaseTitle');
        var caseVerdictEl = document.getElementById('pdResultCaseVerdict');
        var caseInputEl = document.getElementById('pdResultCaseInput');
        var caseExpectedEl = document.getElementById('pdResultCaseExpected');
        var diagBox = document.getElementById('pdResultDiag');
        var diagPre = document.getElementById('pdResultDiagPre');
        var tabBadge = document.getElementById('pdResultTabBadge');

        wireTablistKeyboard(casesHost);

        var sampleEntries = caseTabs.map(function (tab, idx) {
            var tabIdx = tab.getAttribute('data-pd-case-tab');
            var pane = panelPane.querySelector('[data-pd-case-pane="' + tabIdx + '"]');
            var ios = pane ? pane.querySelectorAll('.pd-io') : [];
            return {
                index: tabIdx,
                order: parseInt(tab.getAttribute('data-pd-case-order') || '', 10),
                displayNum: idx + 1,
                input: ios.length > 0 ? ios[0].textContent : '',
                expected: ios.length > 1 ? ios[1].textContent : ''
            };
        });

        function findSampleByOrder(order) {
            if (order == null || isNaN(order)) return null;
            for (var i = 0; i < sampleEntries.length; i++) {
                if (sampleEntries[i].order === order) return sampleEntries[i];
            }
            return null;
        }

        function setCardTone(tone) {
            card.classList.remove('pd-result-card--pending', 'pd-result-card--ac', 'pd-result-card--warn', 'pd-result-card--fail');
            card.classList.add('pd-result-card--' + tone);
        }

        function updateTabBadge(text, tone) {
            if (!tabBadge) return;
            tabBadge.textContent = text;
            tabBadge.className = 'pd-tab-badge is-' + tone;
            setHidden(tabBadge, !text);
        }

        var currentCaseButtons = [];

        function selectInlineCase(caseState) {
            currentCaseButtons.forEach(function (pair) {
                var active = pair.item === caseState;
                pair.button.classList.toggle('is-selected', active);
                pair.button.setAttribute('aria-selected', active ? 'true' : 'false');
            });

            if (!caseDetailBox || !caseState) {
                setHidden(caseDetailBox, true);
                return;
            }

            if (caseTitleEl) {
                caseTitleEl.textContent = caseState.label;
            }
            if (caseVerdictEl) {
                var hasStatusLabel = !!caseState.statusLabel;
                caseVerdictEl.textContent = caseState.statusLabel || '';
                caseVerdictEl.className = 'pd-lc-case-badge ' + caseState.stateClass;
                setHidden(caseVerdictEl, !hasStatusLabel);
            }
            if (caseInputEl) {
                caseInputEl.textContent = caseState.entry.input;
            }
            if (caseExpectedEl) {
                caseExpectedEl.textContent = caseState.entry.expected;
            }
            setHidden(caseDetailBox, false);
        }

        function createCaseButton(caseState) {
            var btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'pd-lc-case-btn ' + caseState.stateClass;
            btn.setAttribute('role', 'tab');
            btn.setAttribute('aria-selected', 'false');

            var iconName = caseState.stateClass === 'is-pass'
                ? 'square-check'
                : (caseState.stateClass === 'is-fail' ? 'square-x' : 'square-minus');

            var icon = document.createElement('i');
            icon.className = 'pd-lc-case-icon';
            icon.setAttribute('data-lucide', iconName);
            icon.setAttribute('aria-hidden', 'true');

            var label = document.createElement('span');
            label.textContent = caseState.label;

            btn.appendChild(icon);
            btn.appendChild(label);
            btn.addEventListener('click', function () {
                selectInlineCase(caseState);
            });
            return btn;
        }

        function refreshCaseIcons() {
            if (window.lucide && typeof window.lucide.createIcons === 'function') {
                window.lucide.createIcons();
            }
        }

        function renderCaseResults(data) {
            currentCaseButtons = [];
            if (!casesHost) return;
            casesHost.textContent = '';

            if (!data.completed || sampleEntries.length === 0
                || data.verdict === 'CompilationError' || data.verdict === 'InternalError') {
                setHidden(casesHost, true);
                setHidden(caseDetailBox, true);
                return;
            }

            if (data.kind === 'Run') {
                var failIdx = -1;
                if (data.verdict !== 'Accepted') {
                    var failedEntry = findSampleByOrder(data.failedSampleOrder);
                    if (failedEntry) {
                        failIdx = failedEntry.displayNum - 1;
                    } else if (typeof data.passedTests === 'number') {
                        failIdx = Math.min(sampleEntries.length - 1, Math.max(0, data.passedTests));
                    }
                }

                var items = [];
                for (var i = 0; i < sampleEntries.length; i++) {
                    var entry = sampleEntries[i];
                    var stateClass;
                    var statusLabel;
                    if (failIdx === -1 || i < failIdx) {
                        stateClass = 'is-pass';
                        statusLabel = '';
                    } else if (i === failIdx) {
                        stateClass = 'is-fail';
                        statusLabel = data.verdictLabel || 'Thất bại';
                    } else {
                        stateClass = 'is-skipped';
                        statusLabel = 'Chưa chạy';
                    }

                    var item = {
                        entry: entry,
                        label: 'Case ' + entry.displayNum,
                        stateClass: stateClass,
                        statusLabel: statusLabel
                    };
                    items.push(item);
                    var btn = createCaseButton(item);
                    casesHost.appendChild(btn);
                    currentCaseButtons.push({ item: item, button: btn });
                }

                setHidden(casesHost, false);
                refreshCaseIcons();
                var defaultIdx = failIdx >= 0 ? failIdx : 0;
                selectInlineCase(items[defaultIdx]);
                return;
            }

            if (data.kind === 'Submit' && data.failedSampleOrder != null) {
                var sampleHit = findSampleByOrder(data.failedSampleOrder);
                if (sampleHit) {
                    var hitItem = {
                        entry: sampleHit,
                        label: 'Case ' + sampleHit.displayNum + ' (Test mẫu)',
                        stateClass: 'is-fail',
                        statusLabel: data.verdictLabel || 'Thất bại'
                    };
                    var hitBtn = createCaseButton(hitItem);
                    casesHost.appendChild(hitBtn);
                    currentCaseButtons.push({ item: hitItem, button: hitBtn });
                    setHidden(casesHost, false);
                    refreshCaseIcons();
                    selectInlineCase(hitItem);
                    return;
                }
            }

            setHidden(casesHost, true);
            setHidden(caseDetailBox, true);
        }

        function markHeaderSolved() {
            var liveSolved = document.getElementById('pdLiveSolvedBadge');
            var existingSolved = document.querySelector('.pd-meta .pd-status--solved:not([hidden])');
            var attempted = document.querySelector('[data-pd-header-attempted]');
            if (attempted) setHidden(attempted, true);
            if (!existingSolved && liveSolved) setHidden(liveSolved, false);

            var currentDrawerIcon = document.querySelector('.ws-drawer__item.is-current .ws-drawer__status');
            if (currentDrawerIcon) {
                currentDrawerIcon.classList.remove('ws-drawer__status--attempted', 'ws-drawer__status--none');
                currentDrawerIcon.classList.add('ws-drawer__status--solved');
            }
        }

        function buildMessage(data) {
            if (!data.completed) {
                return data.status === 'Running'
                    ? 'Đang biên dịch và chấm bài của bạn...'
                    : 'Đang trong hàng đợi chấm bài...';
            }

            if (data.verdict === 'Accepted') {
                return data.kind === 'Run'
                    ? data.passedTests + '/' + data.totalTests + ' test case mẫu đã vượt qua.'
                    : 'Vượt qua toàn bộ ' + data.passedTests + '/' + data.totalTests + ' bộ kiểm thử.';
            }

            if (data.verdict === 'CompilationError') {
                return 'Lỗi biên dịch, xem thông báo chi tiết bên dưới.';
            }

            if (data.verdict === 'InternalError') {
                return 'Lỗi hệ thống khi chấm bài. Vui lòng thử lại sau.';
            }

            if (data.failedSampleOrder != null) {
                var sampleEntry = findSampleByOrder(data.failedSampleOrder);
                var label = sampleEntry ? 'Case ' + sampleEntry.displayNum : 'test mẫu #' + data.failedSampleOrder;
                return 'Dừng tại ' + label + ', ' + data.passedTests + '/' + data.totalTests + ' test đạt.';
            }

            if (data.kind === 'Submit' && data.totalTests > 0) {
                return 'Thất bại tại test ẩn, ' + data.passedTests + '/' + data.totalTests + ' test đạt.';
            }

            return '';
        }

        function applyStatus(data) {
            var tone = data.verdictTone || 'pending';
            setCardTone(tone);

            if (verdictBadge) {
                verdictBadge.textContent = data.verdictLabel || data.statusLabel || '';
            }
            if (metaEl) {
                metaEl.textContent = data.kindLabel
                    ? (data.kindLabel + ' #' + data.id)
                    : ('#' + data.id);
            }
            if (msgEl) {
                var text = buildMessage(data);
                msgEl.textContent = text;
                setHidden(msgEl, !text);
            }

            if (!data.completed) {
                setHidden(runtimeHead, true);
                setHidden(submitStats, true);
                updateTabBadge('...', 'pending');
                return false;
            }

            if (runtimeHead) {
                if (data.kind === 'Run' && data.runtimeMs !== null && data.runtimeMs !== undefined) {
                    runtimeHead.textContent = 'Runtime: ' + data.runtimeText;
                    setHidden(runtimeHead, false);
                } else {
                    setHidden(runtimeHead, true);
                }
            }

            if (submitStats) {
                if (data.kind === 'Submit') {
                    if (testsChip) {
                        testsChip.textContent = data.totalTests > 0
                            ? (data.passedTests + ' / ' + data.totalTests + ' passed')
                            : '—';
                    }
                    if (submitRuntimeMetric && submitRuntimeVal) {
                        var hasRuntime = data.runtimeMs !== null && data.runtimeMs !== undefined;
                        submitRuntimeVal.textContent = data.runtimeText;
                        setHidden(submitRuntimeMetric, !hasRuntime);
                    }
                    if (perfChip) {
                        perfChip.textContent = data.runtimeComparison || '';
                        setHidden(perfChip, !data.runtimeComparison);
                    }
                    setHidden(submitStats, false);
                } else {
                    setHidden(submitStats, true);
                }
            }

            var badgeText = data.totalTests > 0
                ? (data.passedTests + '/' + data.totalTests)
                : (shortVerdictCode(data.verdict) || '');
            updateTabBadge(badgeText, tone);

            renderCaseResults(data);

            if (diagBox && diagPre) {
                if (data.compileOutput) {
                    diagPre.textContent = data.compileOutput;
                    setHidden(diagBox, false);
                } else {
                    diagPre.textContent = '';
                    setHidden(diagBox, true);
                }
            }

            if (data.kind === 'Submit' && data.verdict === 'Accepted') {
                markHeaderSolved();
            }

            var toastMsg = data.verdictLabel + (data.totalTests > 0 ? ' (' + data.passedTests + '/' + data.totalTests + ' test)' : '');
            toastOnce('brik-pd-done:' + data.id, toastMsg, data.verdict === 'Accepted' ? 'success' : 'error');
            return true;
        }

        var pollUrl = statusUrl + (statusUrl.indexOf('?') === -1 ? '?' : '&') + 'id=' + encodeURIComponent(submissionId);
        var attempts = 0;
        var maxAttempts = 90;

        function scheduleNext() {
            attempts++;
            if (attempts >= maxAttempts) {
                if (msgEl) {
                    msgEl.textContent = 'Hệ thống đang xử lý lâu hơn dự kiến, bấm Chi tiết để theo dõi tiếp.';
                    setHidden(msgEl, false);
                }
                return;
            }
            window.setTimeout(pollOnce, 1000);
        }

        function pollOnce() {
            if (typeof window.fetch !== 'function') return;

            window.fetch(pollUrl, {
                method: 'GET',
                credentials: 'same-origin',
                headers: { 'Accept': 'application/json' },
                cache: 'no-store'
            }).then(function (resp) {
                var ct = resp.headers.get('content-type') || '';
                if (!resp.ok || ct.indexOf('application/json') === -1) {
                    throw new Error('HTTP ' + resp.status);
                }
                return resp.json();
            }).then(function (data) {
                if (!data || typeof data !== 'object') throw new Error('Invalid payload');
                var done = applyStatus(data);
                if (!done) {
                    scheduleNext();
                }
            }).catch(function () {
                if (attempts < 3) {
                    scheduleNext();
                } else if (msgEl && card.classList.contains('pd-result-card--pending')) {
                    msgEl.textContent = 'Chưa cập nhật được trạng thái trực tiếp, bấm Chi tiết để kiểm tra.';
                    setHidden(msgEl, false);
                }
            });
        }

        updateTabBadge('...', 'pending');
        pollOnce();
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

        host.setAttribute('data-dark-theme', 'dracula');

        function applyTheme() {
            var cm = host.brikEditor;
            if (!cm) return;
            var dark = document.documentElement.getAttribute('data-theme') === 'dark'
                || document.documentElement.getAttribute('data-bs-theme') === 'dark';
            var targetTheme = dark ? 'dracula' : 'default';
            if (cm.getOption('theme') !== targetTheme) {
                cm.setOption('theme', targetTheme);
            }
        }

        applyTheme();

        if (typeof window.MutationObserver === 'function') {
            var observer = new window.MutationObserver(function () {
                window.setTimeout(applyTheme, 0);
            });
            observer.observe(document.documentElement, {
                attributes: true,
                attributeFilter: ['data-theme', 'data-bs-theme']
            });
        }
    }

    function initEditorPaneControls() {
        var pdRoot = document.querySelector('.pd');
        var workPane = document.getElementById('pdWorkPane');
        var editorPane = document.getElementById('pdEditorPane');
        var btnMax = document.getElementById('btnEditorMaximize');
        var btnCollapse = document.getElementById('btnEditorCollapse');

        if (!editorPane) return;

        function setMaximized(on) {
            if (!pdRoot || !btnMax) return;
            if (on && editorPane.classList.contains('is-collapsed')) {
                setCollapsed(false);
            }
            editorPane.classList.toggle('is-maximized', on);
            pdRoot.classList.toggle('has-editor-maximized', on);
            btnMax.setAttribute('aria-pressed', on ? 'true' : 'false');
            var label = on ? 'Thu nhỏ vùng code' : 'Phóng to vùng code';
            btnMax.setAttribute('title', label);
            btnMax.setAttribute('aria-label', label);
            refreshEditor();
        }

        function setCollapsed(on) {
            if (!workPane || !btnCollapse) return;
            if (on && editorPane.classList.contains('is-maximized')) {
                setMaximized(false);
            }
            editorPane.classList.toggle('is-collapsed', on);
            workPane.classList.toggle('has-editor-collapsed', on);
            btnCollapse.setAttribute('aria-expanded', on ? 'false' : 'true');
            var label = on ? 'Mở rộng vùng code' : 'Thu gọn vùng code';
            btnCollapse.setAttribute('title', label);
            btnCollapse.setAttribute('aria-label', label);
            if (!on) refreshEditor();
        }

        if (btnMax) {
            btnMax.addEventListener('click', function () {
                setMaximized(!editorPane.classList.contains('is-maximized'));
            });
        }

        if (btnCollapse) {
            btnCollapse.addEventListener('click', function () {
                setCollapsed(!editorPane.classList.contains('is-collapsed'));
            });
        }

        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape' && !event.defaultPrevented && editorPane.classList.contains('is-maximized')) {
                var drawer = document.getElementById('wsProblemDrawer');
                if (drawer && drawer.classList.contains('is-open')) return;
                setMaximized(false);
            }
        });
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

    function initPickOne() {
        var btn = document.querySelector('[data-ws-pick-one]');
        if (!btn) return;

        btn.addEventListener('click', function (event) {
            if (btn.classList.contains('is-disabled') || btn.classList.contains('is-loading')) {
                event.preventDefault();
                return;
            }
            if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey || event.button !== 0) {
                return;
            }
            btn.classList.add('is-loading');
            btn.setAttribute('aria-busy', 'true');
            if (window.BRIK && typeof window.BRIK.toast === 'function') {
                window.BRIK.toast('Đang chọn ngẫu nhiên một bài…', 'info');
            }
        });

        window.addEventListener('pageshow', function (event) {
            btn.classList.remove('is-loading');
            btn.removeAttribute('aria-busy');
            if (event.persisted && window.BRIK && typeof window.BRIK.dismissToasts === 'function') {
                window.BRIK.dismissToasts();
            }
        });
    }

    function initAll() {
        initEditorSelectMenu();
        initDrawer();
        initPickOne();
        initTimer();
        initLeftTabs();
        initRightTabs();
        initSplitResizers();
        initShortcuts();
        initEditorTheme();
        initEditorPaneControls();
        window.setTimeout(refreshEditor, 60);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initAll);
    } else {
        initAll();
    }
})(window, document);
