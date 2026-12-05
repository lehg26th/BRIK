(function (window, document) {
    'use strict';

    function createIcon(name, className) {
        var icon = document.createElement('i');
        icon.setAttribute('data-lucide', name);
        icon.setAttribute('aria-hidden', 'true');
        if (className) {
            icon.className = className;
        }
        return icon;
    }

    function initWidget(root) {
        if (!root || root.dataset.subsReady === '1') {
            return;
        }
        root.dataset.subsReady = '1';

        var rows = Array.prototype.slice.call(root.querySelectorAll('[data-subs-row]'));
        var searchEl = root.querySelector('[data-subs-search]');
        var verdictEl = root.querySelector('[data-subs-verdict]');
        var langEl = root.querySelector('[data-subs-lang]');
        var kindEl = root.querySelector('[data-subs-kind]');
        var countEl = root.querySelector('[data-subs-count]');
        var tableWrap = root.querySelector('[data-subs-table-wrap]');
        var noMatchEl = root.querySelector('[data-subs-no-match]');
        var pagerWrap = root.querySelector('[data-subs-pager]');
        var rangeEl = root.querySelector('[data-subs-range]');
        var totalEl = root.querySelector('[data-subs-total]');
        var sizeEl = root.querySelector('[data-subs-size]');
        var buttonsEl = root.querySelector('[data-subs-buttons]');

        if (rows.length === 0) {
            if (pagerWrap) pagerWrap.hidden = true;
            return;
        }

        var defaultCountText = countEl ? countEl.textContent : '';
        var pageSize = sizeEl ? (parseInt(sizeEl.value, 10) || 10) : 10;
        var currentPage = 1;

        function hasActiveFilter() {
            return Boolean(
                (searchEl && searchEl.value.trim()) ||
                (verdictEl && verdictEl.value) ||
                (langEl && langEl.value) ||
                (kindEl && kindEl.value)
            );
        }

        function matchRow(row) {
            var q = searchEl ? searchEl.value.trim().toLowerCase() : '';
            var v = verdictEl ? verdictEl.value : '';
            var l = langEl ? langEl.value : '';
            var k = kindEl ? kindEl.value : '';

            if (q && (row.getAttribute('data-title') || '').indexOf(q) === -1) return false;
            if (v && row.getAttribute('data-verdict') !== v) return false;
            if (l && row.getAttribute('data-lang') !== l) return false;
            if (k && row.getAttribute('data-kind') !== k) return false;
            return true;
        }

        function renderButtons(totalPages) {
            if (!buttonsEl) return;
            buttonsEl.textContent = '';

            var btnPrev = document.createElement('button');
            btnPrev.type = 'button';
            btnPrev.className = 'pg__nav';
            btnPrev.disabled = currentPage <= 1;
            btnPrev.appendChild(createIcon('chevron-left', 'pg__icon'));
            btnPrev.appendChild(document.createTextNode(' Trước'));
            btnPrev.addEventListener('click', function () {
                if (currentPage > 1) {
                    currentPage--;
                    render(false);
                }
            });
            buttonsEl.appendChild(btnPrev);

            function addNum(p) {
                var btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'pg__num' + (p === currentPage ? ' is-current' : '');
                btn.textContent = String(p);
                if (p === currentPage) {
                    btn.setAttribute('aria-current', 'page');
                } else {
                    btn.addEventListener('click', function () {
                        currentPage = p;
                        render(false);
                    });
                }
                buttonsEl.appendChild(btn);
            }

            function addDots() {
                var span = document.createElement('span');
                span.className = 'pg__ellipsis';
                span.setAttribute('aria-hidden', 'true');
                span.textContent = '…';
                buttonsEl.appendChild(span);
            }

            if (totalPages <= 7) {
                for (var p = 1; p <= totalPages; p++) addNum(p);
            } else {
                addNum(1);
                if (currentPage > 3) addDots();
                var sp = Math.max(2, currentPage - 1);
                var ep = Math.min(totalPages - 1, currentPage + 1);
                for (var i = sp; i <= ep; i++) addNum(i);
                if (currentPage < totalPages - 2) addDots();
                addNum(totalPages);
            }

            var btnNext = document.createElement('button');
            btnNext.type = 'button';
            btnNext.className = 'pg__nav';
            btnNext.disabled = currentPage >= totalPages;
            btnNext.appendChild(document.createTextNode('Sau '));
            btnNext.appendChild(createIcon('chevron-right', 'pg__icon'));
            btnNext.addEventListener('click', function () {
                if (currentPage < totalPages) {
                    currentPage++;
                    render(false);
                }
            });
            buttonsEl.appendChild(btnNext);
        }

        function render(resetPage) {
            if (resetPage) {
                currentPage = 1;
            }

            var matched = [];
            rows.forEach(function (row) {
                if (matchRow(row)) {
                    matched.push(row);
                } else {
                    row.style.display = 'none';
                }
            });

            var filtering = hasActiveFilter();
            if (countEl) {
                countEl.textContent = filtering
                    ? matched.length + ' / ' + rows.length + ' lượt nộp'
                    : defaultCountText;
            }

            var total = matched.length;
            var emptyMatch = total === 0;
            if (tableWrap) tableWrap.hidden = emptyMatch;
            if (noMatchEl) noMatchEl.hidden = !emptyMatch;
            if (pagerWrap) pagerWrap.hidden = emptyMatch;

            if (!emptyMatch) {
                var totalPages = Math.max(1, Math.ceil(total / pageSize));
                if (currentPage > totalPages) currentPage = totalPages;
                var start = (currentPage - 1) * pageSize;
                var end = Math.min(start + pageSize, total);

                matched.forEach(function (row, idx) {
                    row.style.display = (idx >= start && idx < end) ? '' : 'none';
                });

                if (rangeEl) rangeEl.textContent = (start + 1) + '–' + end;
                if (totalEl) totalEl.textContent = String(total);
                renderButtons(totalPages);
            }

            if (window.BRIK && typeof window.BRIK.renderIcons === 'function') {
                window.BRIK.renderIcons();
            }
        }

        if (searchEl) {
            searchEl.addEventListener('input', function () { render(true); });
            searchEl.addEventListener('keydown', function (event) {
                if (event.key === 'Enter' || event.keyCode === 13) {
                    event.preventDefault();
                }
            });
        }
        if (verdictEl) verdictEl.addEventListener('change', function () { render(true); });
        if (langEl) langEl.addEventListener('change', function () { render(true); });
        if (kindEl) kindEl.addEventListener('change', function () { render(true); });
        if (sizeEl) {
            sizeEl.addEventListener('change', function () {
                pageSize = parseInt(sizeEl.value, 10) || 10;
                render(true);
            });
        }

        render(true);
    }

    var pendingRefreshToast = false;
    var prmBound = false;

    function bindPageRequestManager() {
        if (prmBound || !window.Sys || !window.Sys.WebForms || !window.Sys.WebForms.PageRequestManager) {
            return;
        }
        prmBound = true;
        var prm = window.Sys.WebForms.PageRequestManager.getInstance();

        prm.add_beginRequest(function (sender, args) {
            var el = args && args.get_postBackElement ? args.get_postBackElement() : null;
            var btn = el && el.closest ? el.closest('[data-subs-refresh]') : null;
            if (!btn && el && el.getAttribute && el.getAttribute('data-subs-refresh') === 'true') {
                btn = el;
            }
            if (!btn) {
                return;
            }
            pendingRefreshToast = true;
            btn.classList.add('is-loading');
            btn.setAttribute('aria-busy', 'true');
            btn.disabled = true;
        });

        prm.add_endRequest(function (sender, args) {
            Array.prototype.forEach.call(document.querySelectorAll('[data-subs-refresh]'), function (btn) {
                btn.classList.remove('is-loading');
                btn.removeAttribute('aria-busy');
                btn.disabled = false;
            });
            initAll();
            if (!pendingRefreshToast) {
                return;
            }
            pendingRefreshToast = false;
            if (window.BRIK && typeof window.BRIK.toast === 'function') {
                if (args && args.get_error && args.get_error()) {
                    window.BRIK.toast('Không thể làm mới lịch sử nộp bài.', 'error');
                } else {
                    window.BRIK.toast('Đã làm mới lịch sử nộp bài.', 'success');
                }
            }
        });
    }

    function initAll() {
        var widgets = document.querySelectorAll('.js-subs-widget');
        Array.prototype.forEach.call(widgets, initWidget);
        bindPageRequestManager();
    }

    if (window.BRIK && typeof window.BRIK.onReady === 'function') {
        window.BRIK.onReady(initAll);
    } else {
        document.addEventListener('DOMContentLoaded', initAll);
    }
})(window, document);
