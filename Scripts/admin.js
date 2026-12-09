(function () {
    'use strict';

    var SIGNATURE_TEMPLATES = {
        twoSum: '{"name":"twoSum","params":[{"name":"nums","type":"int[]"},{"name":"target","type":"int"}],"returns":"int[]"}',
        isPalindrome: '{"name":"isPalindrome","params":[{"name":"s","type":"string"}],"returns":"bool"}',
        maxSubArray: '{"name":"maxSubArray","params":[{"name":"nums","type":"int[]"}],"returns":"int"}'
    };

    function createLucideIcons() {
        if (window.lucide && typeof window.lucide.createIcons === 'function') {
            window.lucide.createIcons();
        }
    }

    function focusElement(el) {
        if (!el || typeof el.focus !== 'function') {
            return;
        }
        try {
            el.focus({ preventScroll: true });
        } catch (e) {
            el.focus();
        }
    }

    function initSidebarToggle() {
        var layout = document.getElementById('admLayout');
        var btn = document.getElementById('admSidebarToggle');
        if (!layout || !btn) {
            return;
        }

        var root = document.documentElement;
        if (root.classList.contains('adm-sidebar-collapsed')) {
            layout.classList.add('is-sidebar-collapsed');
        }

        function sync() {
            var collapsed = layout.classList.contains('is-sidebar-collapsed');
            var label = collapsed ? btn.getAttribute('data-label-expand') : btn.getAttribute('data-label-collapse');
            btn.setAttribute('aria-expanded', collapsed ? 'false' : 'true');
            if (label) {
                btn.setAttribute('aria-label', label);
                btn.setAttribute('title', label);
            }
        }

        btn.addEventListener('click', function () {
            var collapsed = layout.classList.toggle('is-sidebar-collapsed');
            root.classList.toggle('adm-sidebar-collapsed', collapsed);
            try {
                if (collapsed) {
                    window.localStorage.setItem('brik-adm-sidebar', 'collapsed');
                } else {
                    window.localStorage.removeItem('brik-adm-sidebar');
                }
            } catch (e) {
            }
            sync();
        });

        sync();
    }

    function initMobileSidebar() {
        var layout = document.getElementById('admLayout');
        var sidebar = document.getElementById('admSidebar');
        var openBtn = document.getElementById('admSidebarMobileOpen');
        var closeBtn = document.getElementById('admSidebarMobileClose');
        var backdrop = document.getElementById('admSidebarBackdrop');
        if (!layout || !sidebar || !openBtn || !closeBtn || !backdrop) {
            return;
        }

        var root = document.documentElement;
        var mq = window.matchMedia ? window.matchMedia('(max-width: 768px)') : null;

        function isMobile() {
            return mq ? mq.matches : window.innerWidth <= 768;
        }

        function syncAccessibility(isOpen) {
            openBtn.setAttribute('aria-expanded', isOpen ? 'true' : 'false');
            if (isMobile()) {
                sidebar.setAttribute('aria-hidden', isOpen ? 'false' : 'true');
            } else {
                sidebar.removeAttribute('aria-hidden');
            }
        }

        function setOpen(open, restoreFocus) {
            var next = Boolean(open) && isMobile();
            layout.classList.toggle('is-mobile-sidebar-open', next);
            root.classList.toggle('adm-mobile-nav-open', next);
            syncAccessibility(next);

            if (next) {
                focusElement(closeBtn);
            } else if (restoreFocus) {
                focusElement(openBtn);
            }
        }

        openBtn.addEventListener('click', function () {
            setOpen(true, false);
        });

        closeBtn.addEventListener('click', function () {
            setOpen(false, true);
        });

        backdrop.addEventListener('click', function () {
            setOpen(false, false);
        });

        sidebar.addEventListener('click', function (e) {
            var link = e.target && e.target.closest ? e.target.closest('a[href]') : null;
            if (link && isMobile()) {
                setOpen(false, false);
            }
        });

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && layout.classList.contains('is-mobile-sidebar-open')) {
                e.preventDefault();
                setOpen(false, true);
            }
        });

        window.addEventListener('pageshow', function () {
            setOpen(false, false);
        });

        if (mq) {
            var onViewportChange = function () {
                if (!mq.matches) {
                    setOpen(false, false);
                } else {
                    syncAccessibility(layout.classList.contains('is-mobile-sidebar-open'));
                }
            };
            if (typeof mq.addEventListener === 'function') {
                mq.addEventListener('change', onViewportChange);
            } else if (typeof mq.addListener === 'function') {
                mq.addListener(onViewportChange);
            }
        }

        syncAccessibility(false);
    }

    var REFRESH_TOAST_KEY = 'brik-adm-refresh-toast';
    var REFRESH_TOAST_MAX_AGE_MS = 15000;

    function markPendingRefreshToast(url) {
        try {
            window.sessionStorage.setItem(REFRESH_TOAST_KEY, JSON.stringify({
                url: url,
                at: Date.now()
            }));
        } catch (e) {
        }
    }

    function consumeRefreshToast() {
        var raw;
        try {
            raw = window.sessionStorage.getItem(REFRESH_TOAST_KEY);
            if (raw) {
                window.sessionStorage.removeItem(REFRESH_TOAST_KEY);
            }
        } catch (e) {
            return;
        }
        if (!raw || !window.BRIK || typeof window.BRIK.toast !== 'function') {
            return;
        }

        var payload;
        try {
            payload = JSON.parse(raw);
        } catch (e) {
            return;
        }

        var currentUrl = window.location.pathname + window.location.search;
        if (!payload || payload.url !== currentUrl || typeof payload.at !== 'number' || (Date.now() - payload.at) > REFRESH_TOAST_MAX_AGE_MS) {
            return;
        }

        if (document.querySelector('.adm-alert--danger')) {
            window.BRIK.toast('Kh\u00f4ng th\u1ec3 l\u00e0m m\u1edbi d\u1eef li\u1ec7u.', 'error');
            return;
        }

        window.BRIK.toast('\u0110\u00e3 l\u00e0m m\u1edbi d\u1eef li\u1ec7u.', 'success');
    }

    function initRefreshButtons() {
        consumeRefreshToast();

        document.addEventListener('click', function (e) {
            var btn = e.target && e.target.closest ? e.target.closest('[data-adm-refresh]') : null;
            if (!btn || btn.disabled) {
                return;
            }
            var targetUrl = window.location.pathname + window.location.search;
            btn.disabled = true;
            btn.classList.add('is-loading');
            btn.setAttribute('aria-busy', 'true');
            markPendingRefreshToast(targetUrl);
            window.location.assign(targetUrl);
        });

        window.addEventListener('pageshow', function (event) {
            if (!event.persisted) {
                return;
            }
            Array.prototype.forEach.call(document.querySelectorAll('[data-adm-refresh]'), function (btn) {
                btn.disabled = false;
                btn.classList.remove('is-loading');
                btn.removeAttribute('aria-busy');
            });
            if (window.BRIK && typeof window.BRIK.dismissToasts === 'function') {
                window.BRIK.dismissToasts();
            }
        });
    }

    function createPager(cfg) {
        var currentPage = 1;
        var pageSize = cfg.defaultPageSize || 10;
        var pagerEl = document.getElementById(cfg.pagerId);
        var tableEl = document.getElementById(cfg.tableId);
        var noMatchEl = cfg.noMatchId ? document.getElementById(cfg.noMatchId) : null;
        var countBadgeEl = cfg.countBadgeId ? document.getElementById(cfg.countBadgeId) : null;

        function buildSummary(startNum, endNum, total) {
            var summary = document.createElement('span');
            summary.className = 'adm-pager__summary';
            summary.appendChild(document.createTextNode('Hi\u1ec3n th\u1ecb '));

            var rangeBold = document.createElement('b');
            rangeBold.textContent = startNum + ' - ' + endNum;
            summary.appendChild(rangeBold);

            summary.appendChild(document.createTextNode(' trong t\u1ed5ng s\u1ed1 '));

            var totalBold = document.createElement('b');
            totalBold.textContent = String(total);
            summary.appendChild(totalBold);
            return summary;
        }

        function buildSizeSelector() {
            var wrap = document.createElement('span');
            wrap.className = 'adm-pager__size';

            var label = document.createElement('label');
            label.className = 'adm-pager__size-label';
            label.textContent = 'M\u1ed7i trang';

            var select = document.createElement('select');
            select.className = 'adm-pager__size-select';
            select.setAttribute('aria-label', 'S\u1ed1 d\u00f2ng m\u1ed7i trang');

            [5, 10, 20, 50].forEach(function (size) {
                var option = document.createElement('option');
                option.value = String(size);
                option.textContent = String(size);
                if (size === pageSize) {
                    option.selected = true;
                }
                select.appendChild(option);
            });

            select.addEventListener('change', function () {
                pageSize = parseInt(this.value, 10) || 10;
                currentPage = 1;
                render(false);
            });

            wrap.appendChild(label);
            wrap.appendChild(select);
            return wrap;
        }

        function render(resetPage) {
            if (resetPage) {
                currentPage = 1;
            }

            var allRows = Array.prototype.slice.call(document.querySelectorAll(cfg.rowSelector));
            var matched = [];

            allRows.forEach(function (row) {
                var ok = typeof cfg.matchFn === 'function' ? cfg.matchFn(row) : true;
                if (ok) {
                    matched.push(row);
                } else {
                    row.style.display = 'none';
                }
            });

            var total = matched.length;
            if (countBadgeEl) {
                countBadgeEl.textContent = total + '/' + allRows.length;
            }
            if (noMatchEl) {
                noMatchEl.style.display = (total === 0 && allRows.length > 0) ? 'block' : 'none';
            }
            if (tableEl) {
                tableEl.style.display = (total === 0 && allRows.length > 0) ? 'none' : '';
            }

            if (!pagerEl) {
                matched.forEach(function (r) { r.style.display = ''; });
                return;
            }

            if (total === 0) {
                pagerEl.style.display = 'none';
                return;
            }

            pagerEl.style.display = 'flex';

            var totalPages = Math.max(1, Math.ceil(total / pageSize));
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;

            var startIdx = (currentPage - 1) * pageSize;
            var endIdx = Math.min(startIdx + pageSize, total);

            matched.forEach(function (row, idx) {
                row.style.display = (idx >= startIdx && idx < endIdx) ? '' : 'none';
            });

            while (pagerEl.firstChild) {
                pagerEl.removeChild(pagerEl.firstChild);
            }

            pagerEl.appendChild(buildSummary(startIdx + 1, endIdx, total));

            var controls = document.createElement('div');
            controls.className = 'adm-pager__controls';
            controls.appendChild(buildSizeSelector());

            var btnWrap = document.createElement('span');
            btnWrap.className = 'adm-pager__buttons';

            var btnPrev = document.createElement('button');
            btnPrev.type = 'button';
            btnPrev.className = 'adm-pager__btn';
            btnPrev.disabled = currentPage <= 1;
            btnPrev.textContent = 'Tr\u01b0\u1edbc';
            btnPrev.addEventListener('click', function () {
                if (currentPage > 1) {
                    currentPage--;
                    render(false);
                }
            });
            btnWrap.appendChild(btnPrev);

            function addNum(p) {
                var b = document.createElement('button');
                b.type = 'button';
                b.className = 'adm-pager__num' + (p === currentPage ? ' is-current' : '');
                b.textContent = String(p);
                if (p !== currentPage) {
                    b.addEventListener('click', function () {
                        currentPage = p;
                        render(false);
                    });
                }
                btnWrap.appendChild(b);
            }

            function addDots() {
                var s = document.createElement('span');
                s.className = 'adm-pager__ellipsis';
                s.textContent = '\u2026';
                btnWrap.appendChild(s);
            }

            var p;
            if (totalPages <= 7) {
                for (p = 1; p <= totalPages; p++) {
                    addNum(p);
                }
            } else {
                addNum(1);
                if (currentPage > 3) addDots();
                var sp = Math.max(2, currentPage - 1);
                var ep = Math.min(totalPages - 1, currentPage + 1);
                for (p = sp; p <= ep; p++) {
                    addNum(p);
                }
                if (currentPage < totalPages - 2) addDots();
                addNum(totalPages);
            }

            var btnNext = document.createElement('button');
            btnNext.type = 'button';
            btnNext.className = 'adm-pager__btn';
            btnNext.disabled = currentPage >= totalPages;
            btnNext.textContent = 'Sau';
            btnNext.addEventListener('click', function () {
                if (currentPage < totalPages) {
                    currentPage++;
                    render(false);
                }
            });
            btnWrap.appendChild(btnNext);

            controls.appendChild(btnWrap);
            pagerEl.appendChild(controls);

            if (window.BRIK && typeof window.BRIK.initSelects === 'function') {
                window.BRIK.initSelects(pagerEl);
            }
        }

        render(true);

        return {
            refresh: function (resetPage) {
                render(resetPage !== false);
            }
        };
    }

    function initProblemsPage() {
        var pageHost = document.querySelector('[data-adm-page="problems"]');
        if (!pageHost) {
            return;
        }

        var searchEl = document.getElementById('txtSearchProblems');
        var diffEl = document.getElementById('selDifficulty');
        var statusEl = document.getElementById('selStatus');

        var pager = createPager({
            tableId: 'tblProblems',
            rowSelector: '.adm-prob-row',
            pagerId: 'probPager',
            noMatchId: 'probNoMatch',
            countBadgeId: 'probCountBadge',
            defaultPageSize: 10,
            matchFn: function (row) {
                var search = searchEl ? searchEl.value.trim().toLowerCase() : '';
                var diff = diffEl ? diffEl.value : '';
                var status = statusEl ? statusEl.value : '';

                var rowId = (row.getAttribute('data-id') || '').toLowerCase();
                var rowTitle = (row.getAttribute('data-title') || '').toLowerCase();
                var rowSlug = (row.getAttribute('data-slug') || '').toLowerCase();
                var rowDiff = row.getAttribute('data-diff') || '';
                var rowStatus = row.getAttribute('data-status') || '';

                var matchSearch = !search
                    || rowId.indexOf(search) !== -1
                    || rowTitle.indexOf(search) !== -1
                    || rowSlug.indexOf(search) !== -1;
                var matchDiff = !diff || rowDiff.toLowerCase() === diff.toLowerCase();
                var matchStatus = !status || rowStatus.toLowerCase() === status.toLowerCase();
                return matchSearch && matchDiff && matchStatus;
            }
        });

        if (searchEl) {
            searchEl.addEventListener('input', function () { pager.refresh(true); });
            searchEl.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.keyCode === 13) {
                    e.preventDefault();
                }
            });
        }
        if (diffEl) {
            diffEl.addEventListener('change', function () { pager.refresh(true); });
        }
        if (statusEl) {
            statusEl.addEventListener('change', function () { pager.refresh(true); });
        }
    }

    function slugify(text) {
        return text.toString().toLowerCase()
            .normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '')
            .replace(/[\u0110\u0111]/g, 'd')
            .replace(/[^a-z0-9]+/g, '-')
            .replace(/^-+|-+$/g, '')
            .slice(0, 100)
            .replace(/-+$/g, '');
    }

    function dispatchInputEvent(el) {
        if (!el) {
            return;
        }
        var ev;
        if (typeof window.Event === 'function') {
            ev = new window.Event('input', { bubbles: true });
        } else {
            ev = document.createEvent('HTMLEvents');
            ev.initEvent('input', true, false);
        }
        el.dispatchEvent(ev);
    }

    function initAlertDismiss() {
        document.addEventListener('click', function (e) {
            var btn = e.target && e.target.closest ? e.target.closest('[data-adm-alert-close]') : null;
            if (!btn) {
                return;
            }
            var alertEl = btn.closest('.adm-alert');
            if (alertEl) {
                alertEl.style.display = 'none';
            }
        });
    }

    function initFormValidationToast() {
        if (!document.querySelector('.adm-form-page')) {
            return;
        }

        var validationToastShown = false;

        function notifyInvalid() {
            validationToastShown = true;
            window.setTimeout(function () {
                validationToastShown = false;
            }, 0);
            if (window.BRIK && typeof window.BRIK.toast === 'function') {
                window.BRIK.toast('Vui l\u00f2ng ki\u1ec3m tra l\u1ea1i c\u00e1c tr\u01b0\u1eddng \u0111\u00e1nh d\u1ea5u \u0111\u1ecf.', 'error');
            }
        }

        if (typeof window.Page_ClientValidate === 'function') {
            var originalClientValidate = window.Page_ClientValidate;
            window.Page_ClientValidate = function () {
                var ok = originalClientValidate.apply(this, arguments);
                if (!ok) {
                    notifyInvalid();
                }
                return ok;
            };
        }

        document.addEventListener('submit', function (e) {
            var form = e.target;
            if (!form || !form.querySelector || !form.querySelector('.adm-form-page')) {
                return;
            }
            if (!validationToastShown && e.defaultPrevented && window.Page_ValidationActive !== false && window.Page_IsValid === false) {
                notifyInvalid();
            }
        });
    }

    function initProblemEditPage() {
        var pageHost = document.querySelector('[data-adm-page="problem-edit"]');
        if (!pageHost) {
            return;
        }

        var titleInput = pageHost.querySelector('[data-adm-role="title"]');
        var slugInput = pageHost.querySelector('[data-adm-role="slug"]');
        var descInput = pageHost.querySelector('[data-adm-role="description"]');
        var sigInput = pageHost.querySelector('[data-adm-role="signature"]');

        pageHost.addEventListener('click', function (e) {
            var slugBtn = e.target && e.target.closest ? e.target.closest('[data-adm-slugify]') : null;
            if (slugBtn) {
                if (titleInput && slugInput) {
                    slugInput.value = slugify(titleInput.value);
                    dispatchInputEvent(slugInput);
                    slugInput.focus();
                }
                return;
            }

            var mdBtn = e.target && e.target.closest ? e.target.closest('[data-adm-md]') : null;
            if (mdBtn && descInput) {
                var snippet = mdBtn.getAttribute('data-adm-md') || '';
                snippet = snippet.replace(/\\n/g, '\n');
                var start = typeof descInput.selectionStart === 'number' ? descInput.selectionStart : descInput.value.length;
                var end = typeof descInput.selectionEnd === 'number' ? descInput.selectionEnd : descInput.value.length;
                var val = descInput.value;
                descInput.value = val.substring(0, start) + snippet + val.substring(end);
                dispatchInputEvent(descInput);
                descInput.focus();
                if (typeof descInput.setSelectionRange === 'function') {
                    descInput.setSelectionRange(start + snippet.length, start + snippet.length);
                }
                return;
            }

            var sigBtn = e.target && e.target.closest ? e.target.closest('[data-adm-sig-key]') : null;
            if (sigBtn && sigInput) {
                var key = sigBtn.getAttribute('data-adm-sig-key');
                var template = SIGNATURE_TEMPLATES[key];
                if (template) {
                    sigInput.value = template;
                    dispatchInputEvent(sigInput);
                    sigInput.focus();
                }
            }
        });
    }

    function initConfirmActions() {
        var host = document.querySelector('.adm-content');
        if (!host) {
            return;
        }

        host.addEventListener('click', function (e) {
            var confirmBtn = e.target && e.target.closest ? e.target.closest('[data-adm-confirm]') : null;
            if (!confirmBtn) {
                return;
            }

            if (confirmBtn._brikConfirmBypass) {
                delete confirmBtn._brikConfirmBypass;
                return;
            }

            if (confirmBtn.disabled || confirmBtn.getAttribute('aria-disabled') === 'true' || confirmBtn.classList.contains('disabled')) {
                e.preventDefault();
                e.stopPropagation();
                return;
            }

            var message = confirmBtn.getAttribute('data-adm-confirm') || 'Bạn có chắc chắn muốn thực hiện thao tác này?';
            if (window.BRIK && typeof window.BRIK.confirm === 'function') {
                e.preventDefault();
                var dropdown = confirmBtn.closest ? confirmBtn.closest('.adm-action-dropdown') : null;
                var focusTarget = (dropdown && dropdown.querySelector('.adm-action-dropdown__trigger')) || confirmBtn;

                window.BRIK.confirm({
                    title: confirmBtn.getAttribute('data-adm-confirm-title') || 'Xác nhận thao tác?',
                    message: message,
                    confirmText: confirmBtn.getAttribute('data-adm-confirm-ok') || 'Xác nhận',
                    icon: confirmBtn.getAttribute('data-adm-confirm-icon') || 'alert-triangle',
                    tone: confirmBtn.getAttribute('data-adm-confirm-tone') || 'danger',
                    returnFocus: focusTarget,
                    disableOnConfirm: true,
                    onConfirm: function () {
                        if (typeof window.BRIK.triggerAction === 'function') {
                            window.BRIK.triggerAction(confirmBtn);
                            return;
                        }
                        confirmBtn._brikConfirmBypass = true;
                        confirmBtn.click();
                    }
                });
                return;
            }

            if (!window.confirm(message)) {
                e.preventDefault();
                e.stopPropagation();
            }
        });
    }

    function initTestCasesPage() {
        var pageHost = document.querySelector('[data-adm-page="test-cases"]');
        if (!pageHost) {
            return;
        }

        if (document.getElementById('tblTestCases')) {
            createPager({
                tableId: 'tblTestCases',
                rowSelector: '.adm-tc-row',
                pagerId: 'tcPager',
                defaultPageSize: 10
            });
        }
    }

    function createAdminModal(cfg) {
        var modal = document.getElementById(cfg.modalId);
        var dialog = modal ? modal.querySelector('.brik-modal__dialog') : null;
        if (!modal || !dialog) {
            return;
        }

        var mainForm = document.getElementById('MainForm');
        if (mainForm && modal.parentNode !== mainForm) {
            mainForm.appendChild(modal);
        }

        var root = document.documentElement;
        var inertTargets = mainForm && modal.parentNode === mainForm
            ? document.querySelectorAll('.brik-skip, .app-header, .app-main, .app-footer, .back-to-top')
            : document.querySelectorAll('.brik-skip, .adm-sidebar, .adm-topbar, .adm-form-page');
        var confirmBtn = cfg.confirmBtnSuffix
            ? modal.querySelector('[id$="' + cfg.confirmBtnSuffix + '"]')
            : null;
        var opened = false;
        var hideTimer = 0;
        var pressedOnBackdrop = false;
        var returnFocus = null;

        if (confirmBtn) {
            confirmBtn.disabled = true;
        }

        function setInert(on) {
            if (window.BRIK && typeof window.BRIK.setModalInert === 'function') {
                window.BRIK.setModalInert(inertTargets, on);
                return;
            }
            Array.prototype.forEach.call(inertTargets, function (el) {
                if (on) {
                    el.setAttribute('inert', '');
                    el.setAttribute('aria-hidden', 'true');
                } else {
                    el.removeAttribute('inert');
                    el.removeAttribute('aria-hidden');
                }
            });
        }

        function focusTarget(el) {
            if (window.BRIK && typeof window.BRIK.focusElement === 'function') {
                window.BRIK.focusElement(el);
                return;
            }
            if (el && el.focus) {
                el.focus();
            }
        }

        var ctx = {
            modal: modal,
            dialog: dialog,
            confirmBtn: confirmBtn
        };

        function open(trigger) {
            var openResult = null;
            if (typeof cfg.onOpen === 'function') {
                openResult = cfg.onOpen(trigger, ctx);
                if (openResult === false) {
                    return;
                }
            }

            window.clearTimeout(hideTimer);
            returnFocus = (openResult && openResult.returnFocus) || trigger;

            if (confirmBtn) {
                confirmBtn.disabled = false;
                confirmBtn.classList.remove('disabled');
            }

            if (!opened) {
                opened = true;
                modal.hidden = false;
                root.classList.add('brik-modal-open');
                setInert(true);
                void modal.offsetWidth;
                modal.classList.add('is-open');
            }

            var focusEl = (openResult && openResult.focusEl) || dialog;
            focusTarget(focusEl);
        }

        function close(skipRestoreFocus) {
            if (!opened) {
                return;
            }
            opened = false;
            modal.classList.remove('is-open');
            root.classList.remove('brik-modal-open');
            setInert(false);

            if (typeof cfg.onClose === 'function') {
                cfg.onClose(ctx);
            }
            if (confirmBtn) {
                confirmBtn.disabled = true;
            }

            var reducedMotion = window.BRIK && typeof window.BRIK.prefersReducedMotion === 'function'
                ? window.BRIK.prefersReducedMotion()
                : false;
            if (reducedMotion) {
                modal.hidden = true;
            } else {
                hideTimer = window.setTimeout(function () {
                    if (!opened) {
                        modal.hidden = true;
                    }
                }, 220);
            }

            var target = !skipRestoreFocus && returnFocus && document.body.contains(returnFocus)
                ? returnFocus
                : null;
            returnFocus = null;
            if (target) {
                focusTarget(target);
            }
        }

        document.addEventListener('click', function (e) {
            var openBtn = e.target && e.target.closest ? e.target.closest('[' + cfg.openAttr + '="true"]') : null;
            if (!openBtn) {
                return;
            }
            if (openBtn.disabled || openBtn.getAttribute('aria-disabled') === 'true' || openBtn.classList.contains('disabled')) {
                return;
            }
            e.preventDefault();
            open(openBtn);
        });

        modal.addEventListener('mousedown', function (e) {
            pressedOnBackdrop = e.target === modal;
        });

        modal.addEventListener('click', function (e) {
            if (e.target === modal) {
                if (pressedOnBackdrop) {
                    close(false);
                }
                pressedOnBackdrop = false;
                return;
            }
            if (cfg.closeSelector && e.target && e.target.closest && e.target.closest(cfg.closeSelector)) {
                close(false);
            }
        });

        if (typeof cfg.onKeyDown === 'function') {
            modal.addEventListener('keydown', function (e) {
                cfg.onKeyDown(e, ctx);
            });
        }

        document.addEventListener('keydown', function (e) {
            if (!opened) {
                return;
            }
            if (e.key === 'Escape' || e.key === 'Esc') {
                e.preventDefault();
                close(false);
            } else if (e.key === 'Tab' && window.BRIK && typeof window.BRIK.trapModalTab === 'function') {
                window.BRIK.trapModalTab(dialog, e);
            }
        });

        window.addEventListener('pageshow', function (event) {
            if (!event.persisted) {
                return;
            }
            if (opened) {
                close(true);
            }
            if (confirmBtn) {
                confirmBtn.disabled = true;
                confirmBtn.classList.remove('disabled');
            }
        });
    }

    function initTempLockModal() {
        var modal = document.getElementById('admTempLockModal');
        if (!modal) {
            return;
        }

        var userIdInput = modal.querySelector('input[type="hidden"][id$="hdnTempLockUserId"]');
        var targetEl = document.getElementById('admTempLockTarget');
        var radioInputs = Array.prototype.slice.call(modal.querySelectorAll('.adm-templock-options input[type="radio"]'));

        function findDefaultRadio() {
            for (var i = 0; i < radioInputs.length; i++) {
                if (radioInputs[i].value === '1440') {
                    return radioInputs[i];
                }
            }
            return radioInputs[0] || null;
        }

        createAdminModal({
            modalId: 'admTempLockModal',
            openAttr: 'data-adm-templock-open',
            closeSelector: '[data-adm-templock-close="true"]',
            confirmBtnSuffix: 'btnConfirmTempLock',
            onOpen: function (trigger) {
                var userId = trigger.getAttribute('data-user-id') || '';
                if (!userId) {
                    return false;
                }
                var userName = trigger.getAttribute('data-user-name') || '';
                if (userIdInput) {
                    userIdInput.value = userId;
                }
                if (targetEl) {
                    targetEl.textContent = userName ? (userName + ' (#' + userId + ')') : ('#' + userId);
                }

                var defaultRadio = findDefaultRadio();
                radioInputs.forEach(function (radio) {
                    radio.checked = radio === defaultRadio;
                });

                var dropdown = trigger.closest ? trigger.closest('.adm-action-dropdown') : null;
                var dropdownTrigger = dropdown ? dropdown.querySelector('.adm-action-dropdown__trigger') : null;

                return { focusEl: defaultRadio, returnFocus: dropdownTrigger || trigger };
            },
            onClose: function () {
                if (userIdInput) {
                    userIdInput.value = '';
                }
            },
            onKeyDown: function (e, ctx) {
                if (e.key === 'Enter' && e.target && e.target.tagName === 'INPUT' && (e.target.type || '').toLowerCase() === 'radio') {
                    e.preventDefault();
                    if (ctx.confirmBtn && !ctx.confirmBtn.disabled) {
                        ctx.confirmBtn.click();
                    }
                }
            }
        });
    }

    function initDeleteTagModal() {
        var modal = document.getElementById('admDeleteTagModal');
        if (!modal) {
            return;
        }

        var tagIdInput = modal.querySelector('input[type="hidden"][id$="hdnDeleteTagId"]');
        var targetEl = document.getElementById('admDeleteTagTarget');
        var warningBox = document.getElementById('admDeleteTagWarning');
        var warningText = document.getElementById('admDeleteTagWarningText');
        var problemList = document.getElementById('admDeleteTagProblemList');
        var cancelBtn = modal.querySelector('[data-adm-deletetag-close="true"].adm-btn-secondary');

        function clearProblemList() {
            if (!problemList) {
                return;
            }
            while (problemList.firstChild) {
                problemList.removeChild(problemList.firstChild);
            }
        }

        function parseProblemTitles(raw) {
            if (!raw) {
                return [];
            }
            try {
                var parsed = JSON.parse(raw);
                return Array.isArray(parsed) ? parsed : [];
            } catch (e) {
                return [];
            }
        }

        createAdminModal({
            modalId: 'admDeleteTagModal',
            openAttr: 'data-adm-deletetag-open',
            closeSelector: '[data-adm-deletetag-close="true"]',
            confirmBtnSuffix: 'btnConfirmDeleteTag',
            onOpen: function (trigger) {
                var tagId = trigger.getAttribute('data-tag-id') || '';
                if (!tagId) {
                    return false;
                }
                var tagName = trigger.getAttribute('data-tag-name') || '';
                var problemCount = parseInt(trigger.getAttribute('data-tag-problem-count') || '0', 10) || 0;
                var titles = parseProblemTitles(trigger.getAttribute('data-tag-problems'));

                if (tagIdInput) {
                    tagIdInput.value = tagId;
                }
                if (targetEl) {
                    targetEl.textContent = tagName ? ('"' + tagName + '"') : ('#' + tagId);
                }

                clearProblemList();
                if (warningBox) {
                    if (problemCount > 0) {
                        warningBox.hidden = false;
                        if (warningText) {
                            warningText.textContent = 'Tag này đang gắn cho ' + problemCount + ' bài toán và sẽ bị gỡ khỏi các bài đó:';
                        }
                        if (problemList) {
                            titles.forEach(function (title) {
                                var li = document.createElement('li');
                                li.textContent = title;
                                problemList.appendChild(li);
                            });
                            if (problemCount > titles.length) {
                                var moreLi = document.createElement('li');
                                moreLi.className = 'adm-deletetag-warning__more';
                                moreLi.textContent = '... và ' + (problemCount - titles.length) + ' bài toán khác';
                                problemList.appendChild(moreLi);
                            }
                            problemList.hidden = problemList.childNodes.length === 0;
                        }
                    } else {
                        warningBox.hidden = true;
                        if (warningText) {
                            warningText.textContent = '';
                        }
                    }
                }

                return { focusEl: cancelBtn };
            },
            onClose: function () {
                if (tagIdInput) {
                    tagIdInput.value = '';
                }
                clearProblemList();
            }
        });
    }

    function initUsersPage() {
        var pageHost = document.querySelector('[data-adm-page="users"]');
        if (!pageHost) {
            return;
        }

        initTempLockModal();

        var searchEl = document.getElementById('txtSearchUsers');
        var roleEl = document.getElementById('selUserRole');
        var statusEl = document.getElementById('selUserStatus');

        var pager = createPager({
            tableId: 'tblUsers',
            rowSelector: '.adm-user-row',
            pagerId: 'userPager',
            noMatchId: 'userNoMatch',
            countBadgeId: 'userCountBadge',
            defaultPageSize: 10,
            matchFn: function (row) {
                var search = searchEl ? searchEl.value.trim().toLowerCase() : '';
                var role = roleEl ? roleEl.value : '';
                var status = statusEl ? statusEl.value : '';

                var rowId = (row.getAttribute('data-id') || '').toLowerCase();
                var rowUsername = (row.getAttribute('data-username') || '').toLowerCase();
                var rowEmail = (row.getAttribute('data-email') || '').toLowerCase();
                var rowRole = row.getAttribute('data-role') || '';
                var rowStatus = row.getAttribute('data-status') || '';

                var matchSearch = !search
                    || rowId.indexOf(search) !== -1
                    || ('#' + rowId).indexOf(search) !== -1
                    || rowUsername.indexOf(search) !== -1
                    || rowEmail.indexOf(search) !== -1;
                var matchRole = !role || rowRole.toLowerCase() === role.toLowerCase();
                var matchStatus = !status || rowStatus.toLowerCase() === status.toLowerCase();
                return matchSearch && matchRole && matchStatus;
            }
        });

        if (searchEl) {
            searchEl.addEventListener('input', function () { pager.refresh(true); });
            searchEl.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.keyCode === 13) {
                    e.preventDefault();
                }
            });
        }
        if (roleEl) {
            roleEl.addEventListener('change', function () { pager.refresh(true); });
        }
        if (statusEl) {
            statusEl.addEventListener('change', function () { pager.refresh(true); });
        }
    }

    function initTagsPage() {
        var pageHost = document.querySelector('[data-adm-page="tags"]');
        if (!pageHost) {
            return;
        }

        initDeleteTagModal();

        var searchEl = document.getElementById('txtSearchTags');

        var pager = createPager({
            tableId: 'tblTags',
            rowSelector: '.adm-tag-row',
            pagerId: 'tagPager',
            noMatchId: 'tagNoMatch',
            countBadgeId: 'tagCountBadge',
            defaultPageSize: 10,
            matchFn: function (row) {
                var search = searchEl ? searchEl.value.trim().toLowerCase() : '';
                var rowId = (row.getAttribute('data-id') || '').toLowerCase();
                var rowName = (row.getAttribute('data-name') || '').toLowerCase();

                return !search
                    || rowId.indexOf(search) !== -1
                    || ('#' + rowId).indexOf(search) !== -1
                    || rowName.indexOf(search) !== -1;
            }
        });

        if (searchEl) {
            searchEl.addEventListener('input', function () { pager.refresh(true); });
            searchEl.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.keyCode === 13) {
                    e.preventDefault();
                }
            });
        }
    }

    function initSubmissionsPage() {
        var pageHost = document.querySelector('[data-adm-page="submissions"]');
        if (!pageHost) {
            return;
        }

        var searchEl = document.getElementById('txtSearchSubs');
        var langEl = document.getElementById('selSubLang');
        var verdictEl = document.getElementById('selSubVerdict');
        var kindEl = document.getElementById('selSubKind');

        var pager = createPager({
            tableId: 'tblSubmissions',
            rowSelector: '.adm-sub-row',
            pagerId: 'subPager',
            noMatchId: 'subNoMatch',
            countBadgeId: 'subCountBadge',
            defaultPageSize: 10,
            matchFn: function (row) {
                var search = searchEl ? searchEl.value.trim().toLowerCase() : '';
                var lang = langEl ? langEl.value : '';
                var verdict = verdictEl ? verdictEl.value : '';
                var kind = kindEl ? kindEl.value : '';

                var rowId = (row.getAttribute('data-id') || '').toLowerCase();
                var rowTitle = (row.getAttribute('data-title') || '').toLowerCase();
                var rowUser = (row.getAttribute('data-user') || '').toLowerCase();
                var rowLang = row.getAttribute('data-lang') || '';
                var rowVerdict = row.getAttribute('data-verdict') || '';
                var rowKind = row.getAttribute('data-kind') || '';

                var matchSearch = !search
                    || rowId.indexOf(search) !== -1
                    || ('#' + rowId).indexOf(search) !== -1
                    || rowTitle.indexOf(search) !== -1
                    || rowUser.indexOf(search) !== -1;
                var matchLang = !lang || rowLang.toLowerCase() === lang.toLowerCase();
                var matchVerdict = !verdict || rowVerdict.toLowerCase() === verdict.toLowerCase();
                var matchKind = !kind || rowKind.toLowerCase() === kind.toLowerCase();

                return matchSearch && matchLang && matchVerdict && matchKind;
            }
        });

        if (searchEl) {
            searchEl.addEventListener('input', function () { pager.refresh(true); });
            searchEl.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.keyCode === 13) {
                    e.preventDefault();
                }
            });
        }
        if (langEl) {
            langEl.addEventListener('change', function () { pager.refresh(true); });
        }
        if (verdictEl) {
            verdictEl.addEventListener('change', function () { pager.refresh(true); });
        }
        if (kindEl) {
            kindEl.addEventListener('change', function () { pager.refresh(true); });
        }
    }

    function initEditingFormFocus() {
        var card = document.querySelector('.adm-form-card[data-adm-editing="true"]');
        if (!card) {
            return;
        }

        var reducedMotion = window.BRIK && typeof window.BRIK.prefersReducedMotion === 'function'
            ? window.BRIK.prefersReducedMotion()
            : false;

        if (typeof card.scrollIntoView === 'function') {
            try {
                card.scrollIntoView({
                    behavior: reducedMotion ? 'auto' : 'smooth',
                    block: 'center'
                });
            } catch (e) {
                card.scrollIntoView(true);
            }
        }

        var textInput = card.querySelector('input[type="text"]:not(:disabled), input:not([type]):not(:disabled), textarea:not(:disabled)');
        var focusTarget = textInput
            || card.querySelector('.brik-select__trigger:not(:disabled)')
            || card.querySelector('select:not(:disabled)');
        if (focusTarget && typeof focusTarget.focus === 'function') {
            focusElement(focusTarget);
            if (textInput && typeof textInput.select === 'function') {
                textInput.select();
            }
        }
    }

    function initActionDropdowns() {
        var host = document.querySelector('.adm-content');
        if (!host) {
            return;
        }

        var activeDropdown = null;

        function isReducedMotion() {
            return !!(window.BRIK
                && typeof window.BRIK.prefersReducedMotion === 'function'
                && window.BRIK.prefersReducedMotion());
        }

        function isControlDisabled(el) {
            return !el
                || el.disabled
                || el.getAttribute('aria-disabled') === 'true'
                || el.classList.contains('disabled');
        }

        function getParts(dropdown) {
            if (!dropdown) {
                return null;
            }
            var trigger = dropdown.querySelector('.adm-action-dropdown__trigger');
            var menu = dropdown.querySelector('.adm-action-menu');
            if (!trigger || !menu) {
                return null;
            }
            return { dropdown: dropdown, trigger: trigger, menu: menu };
        }

        function getMenuItems(menu) {
            if (!menu) {
                return [];
            }
            return Array.prototype.slice.call(menu.querySelectorAll('[role="menuitem"]')).filter(function (item) {
                return !isControlDisabled(item);
            });
        }

        function positionMenu(trigger, menu) {
            var rect = trigger.getBoundingClientRect();
            var margin = 8;
            var gap = 6;

            menu.style.top = '0px';
            menu.style.left = '0px';
            var menuW = menu.offsetWidth || 168;
            var menuH = menu.offsetHeight || 88;

            var vw = window.innerWidth || document.documentElement.clientWidth || 1024;
            var vh = window.innerHeight || document.documentElement.clientHeight || 768;

            var left = rect.right - menuW;
            if (left + menuW > vw - margin) {
                left = vw - margin - menuW;
            }
            if (left < margin) {
                left = margin;
            }

            var openUp = (rect.bottom + gap + menuH > vh - margin) && (rect.top - gap - menuH >= margin);
            var top = openUp ? (rect.top - gap - menuH) : (rect.bottom + gap);
            if (top < margin) {
                top = margin;
            }

            menu.setAttribute('data-placement', openUp ? 'top' : 'bottom');
            menu.style.left = Math.round(left) + 'px';
            menu.style.top = Math.round(top) + 'px';
        }

        function closeDropdown(dropdown, immediate, restoreFocus) {
            var parts = getParts(dropdown);
            if (!parts) {
                return;
            }

            window.clearTimeout(parts.menu._admHideTimer);
            parts.dropdown.classList.remove('is-open');
            parts.menu.classList.remove('is-open');
            parts.trigger.setAttribute('aria-expanded', 'false');

            if (activeDropdown === parts.dropdown) {
                activeDropdown = null;
            }

            if (immediate || isReducedMotion()) {
                parts.menu.hidden = true;
            } else {
                parts.menu._admHideTimer = window.setTimeout(function () {
                    if (!parts.menu.classList.contains('is-open')) {
                        parts.menu.hidden = true;
                    }
                }, 140);
            }

            if (restoreFocus) {
                focusElement(parts.trigger);
            }
        }

        function closeActiveImmediate() {
            if (activeDropdown) {
                closeDropdown(activeDropdown, true, false);
            }
        }

        function openDropdown(dropdown, focusMode) {
            var parts = getParts(dropdown);
            if (!parts || isControlDisabled(parts.trigger)) {
                return;
            }

            if (activeDropdown && activeDropdown !== parts.dropdown) {
                closeDropdown(activeDropdown, true, false);
            }

            window.clearTimeout(parts.menu._admHideTimer);
            parts.menu.hidden = false;
            positionMenu(parts.trigger, parts.menu);
            void parts.menu.offsetWidth;
            parts.dropdown.classList.add('is-open');
            parts.menu.classList.add('is-open');
            parts.trigger.setAttribute('aria-expanded', 'true');
            activeDropdown = parts.dropdown;

            if (focusMode === 'first' || focusMode === 'last') {
                var items = getMenuItems(parts.menu);
                if (items.length > 0) {
                    focusElement(focusMode === 'last' ? items[items.length - 1] : items[0]);
                }
            }
        }

        document.addEventListener('click', function (e) {
            var target = e.target;
            var trigger = target && target.closest ? target.closest('.adm-action-dropdown__trigger') : null;
            if (trigger) {
                if (isControlDisabled(trigger)) {
                    return;
                }
                e.preventDefault();
                var dropdown = trigger.closest('.adm-action-dropdown');
                if (activeDropdown === dropdown) {
                    closeDropdown(dropdown, false, false);
                } else {
                    openDropdown(dropdown, e.detail === 0 ? 'first' : null);
                }
                return;
            }

            var menu = target && target.closest ? target.closest('.adm-action-menu') : null;
            if (menu) {
                var item = target.closest('[role="menuitem"]');
                if (!item) {
                    return;
                }
                if (isControlDisabled(item)) {
                    e.preventDefault();
                    return;
                }
                if (activeDropdown) {
                    closeDropdown(activeDropdown, false, false);
                }
                return;
            }

            if (activeDropdown) {
                closeDropdown(activeDropdown, false, false);
            }
        });

        document.addEventListener('keydown', function (e) {
            var target = e.target;
            var trigger = target && target.closest ? target.closest('.adm-action-dropdown__trigger') : null;
            if (trigger && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) {
                if (!isControlDisabled(trigger)) {
                    e.preventDefault();
                    openDropdown(trigger.closest('.adm-action-dropdown'), e.key === 'ArrowUp' ? 'last' : 'first');
                }
                return;
            }

            if (!activeDropdown) {
                return;
            }

            if (e.key === 'Escape' || e.key === 'Esc') {
                e.preventDefault();
                closeDropdown(activeDropdown, false, true);
                return;
            }

            if (e.key === 'Tab') {
                closeDropdown(activeDropdown, true, false);
                return;
            }

            var parts = getParts(activeDropdown);
            if (!parts || !parts.menu.contains(target)) {
                return;
            }

            var items = getMenuItems(parts.menu);
            if (items.length === 0) {
                return;
            }

            var idx = items.indexOf(target.closest('[role="menuitem"]'));
            if (e.key === 'ArrowDown') {
                e.preventDefault();
                focusElement(items[(idx + 1) % items.length]);
            } else if (e.key === 'ArrowUp') {
                e.preventDefault();
                focusElement(items[(idx - 1 + items.length) % items.length]);
            } else if (e.key === 'Home') {
                e.preventDefault();
                focusElement(items[0]);
            } else if (e.key === 'End') {
                e.preventDefault();
                focusElement(items[items.length - 1]);
            }
        });

        window.addEventListener('resize', closeActiveImmediate);
        document.addEventListener('scroll', function (e) {
            if (!activeDropdown) {
                return;
            }
            if (e.target && e.target.closest && e.target.closest('.adm-action-menu')) {
                return;
            }
            closeActiveImmediate();
        }, true);
        window.addEventListener('pageshow', closeActiveImmediate);
    }

    document.addEventListener('DOMContentLoaded', function () {
        createLucideIcons();
        initSidebarToggle();
        initMobileSidebar();
        initRefreshButtons();
        initAlertDismiss();
        initConfirmActions();
        initProblemsPage();
        initProblemEditPage();
        initTestCasesPage();
        initUsersPage();
        initActionDropdowns();
        initTagsPage();
        initSubmissionsPage();
        initEditingFormFocus();
        initFormValidationToast();
    });

    if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_pageLoaded(function () {
            createLucideIcons();
        });
    }
})();
