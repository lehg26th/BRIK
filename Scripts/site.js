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
        document.addEventListener('submit', function (event) {
            if (event.defaultPrevented) {
                return;
            }
            var button = event.submitter || document.activeElement;
            if (button && button.getAttribute && button.getAttribute('data-brik-once') === 'true') {
                window.setTimeout(function () {
                    button.disabled = true;
                    button.classList.add('disabled');
                }, 0);
            }
        });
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

    function initInfoTocScrollSpy() {
        var tocs = document.querySelectorAll('.info-toc');
        if (!tocs.length) {
            return;
        }

        var entries = [];
        Array.prototype.forEach.call(tocs, function (toc) {
            var links = toc.querySelectorAll('.info-toc__link[href^="#"]');
            var items = [];
            Array.prototype.forEach.call(links, function (link) {
                var hash = link.getAttribute('href');
                if (!hash || hash.length < 2) {
                    return;
                }
                var section = document.getElementById(hash.slice(1));
                if (section) {
                    items.push({ link: link, section: section, id: section.id });
                }
            });
            if (items.length) {
                entries.push({ toc: toc, items: items, activeId: null });
            }
        });

        if (!entries.length) {
            return;
        }

        function setActive(entry, nextId) {
            if (entry.activeId === nextId) {
                return;
            }
            entry.activeId = nextId;
            var activeLink = null;
            entry.items.forEach(function (item) {
                var isMatch = item.id === nextId;
                item.link.classList.toggle('is-active', isMatch);
                if (isMatch) {
                    item.link.setAttribute('aria-current', 'location');
                    activeLink = item.link;
                } else {
                    item.link.removeAttribute('aria-current');
                }
            });

            if (activeLink && entry.toc.scrollHeight > entry.toc.clientHeight) {
                var tocRect = entry.toc.getBoundingClientRect();
                var linkRect = activeLink.getBoundingClientRect();
                if (linkRect.top < tocRect.top + 8) {
                    entry.toc.scrollTop -= (tocRect.top + 8) - linkRect.top;
                } else if (linkRect.bottom > tocRect.bottom - 8) {
                    entry.toc.scrollTop += linkRect.bottom - (tocRect.bottom - 8);
                }
            }
        }

        function update() {
            var docEl = document.documentElement;
            var viewportH = window.innerHeight || docEl.clientHeight || 0;
            var scrollY = currentScrollY();
            var docHeight = Math.max(docEl.scrollHeight, document.body ? document.body.scrollHeight : 0);
            var atBottom = scrollY > 0 && (scrollY + viewportH >= docHeight - 2);
            var triggerLine = Math.min(130, Math.max(96, viewportH * 0.2));

            entries.forEach(function (entry) {
                var items = entry.items;
                var nextId = items[0].id;

                if (atBottom && items[items.length - 1].section.getBoundingClientRect().top < viewportH) {
                    nextId = items[items.length - 1].id;
                } else if (scrollY > 4) {
                    for (var i = 0; i < items.length; i++) {
                        if (items[i].section.getBoundingClientRect().top <= triggerLine) {
                            nextId = items[i].id;
                        } else {
                            break;
                        }
                    }
                }

                setActive(entry, nextId);
            });
        }

        onScrollFrame(update);
        window.addEventListener('resize', update, { passive: true });
        window.addEventListener('hashchange', function () {
            window.requestAnimationFrame(update);
        });
        update();
    }

    var REVEAL_DURATION_MS = 560;
    var REVEAL_STAGGER_MS = 70;
    var REVEAL_MAX_DELAY_MS = 350;

    function initScrollReveal() {
        var elements = document.querySelectorAll('[data-reveal]');
        if (!elements.length || prefersReducedMotion() || typeof window.IntersectionObserver !== 'function') {
            return;
        }

        var viewportH = window.innerHeight || root.clientHeight || 0;
        var pending = [];
        Array.prototype.forEach.call(elements, function (el) {
            if (el.getBoundingClientRect().top < viewportH) {
                el.classList.add('is-revealed');
            } else {
                pending.push(el);
            }
        });

        if (!pending.length) {
            return;
        }

        var observer = null;

        function finishReveal(el) {
            if (el._brikRevealTimer) {
                window.clearTimeout(el._brikRevealTimer);
                el._brikRevealTimer = 0;
            }
            el.classList.remove('is-revealing');
            el.style.removeProperty('--reveal-delay');
        }

        function showNow(el) {
            observer.unobserve(el);
            finishReveal(el);
            el.classList.add('is-revealed');
        }

        function reveal(el, delay) {
            observer.unobserve(el);
            if (el.classList.contains('is-revealed')) {
                return;
            }
            if (delay > 0) {
                el.style.setProperty('--reveal-delay', delay + 'ms');
            }
            el.classList.add('is-revealing', 'is-revealed');
            el._brikRevealTimer = window.setTimeout(function () {
                el._brikRevealTimer = 0;
                finishReveal(el);
            }, REVEAL_DURATION_MS + delay + 80);
        }

        function revealGroup(el) {
            var parent = el.parentElement;
            return parent && parent.closest ? parent.closest('[data-reveal-group]') : null;
        }

        observer = new window.IntersectionObserver(function (entries) {
            var batch = [];
            entries.forEach(function (entry) {
                var el = entry.target;
                if (entry.isIntersecting) {
                    var group = revealGroup(el);
                    var index = 0;
                    if (group) {
                        for (var i = 0; i < batch.length; i++) {
                            if (batch[i] === group) {
                                index++;
                            }
                        }
                        batch.push(group);
                    }
                    reveal(el, Math.min(index * REVEAL_STAGGER_MS, REVEAL_MAX_DELAY_MS));
                } else if (entry.boundingClientRect.bottom <= 0) {
                    showNow(el);
                }
            });
        }, { threshold: 0.15, rootMargin: '0px 0px -8% 0px' });

        pending.forEach(function (el) {
            observer.observe(el);
        });

        document.addEventListener('focusin', function (event) {
            var target = event.target;
            var el = target && target.closest ? target.closest('[data-reveal]') : null;
            if (el && !el.classList.contains('is-revealed')) {
                showNow(el);
            }
        });

        root.classList.add('js-reveal');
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

    var TOAST_ICONS = {
        success: 'circle-check',
        info: 'info',
        warning: 'triangle-alert',
        error: 'circle-x'
    };
    var TOAST_MAX = 3;
    var TOAST_DEFAULT_MS = 4500;
    var TOAST_LEAVE_MS = 200;
    var TOAST_CLOSE_LABEL = 'Đóng thông báo';
    var toastHost = null;

    function toastType(type) {
        var value = String(type || '').toLowerCase();
        if (value === 'danger') {
            return 'error';
        }
        return Object.prototype.hasOwnProperty.call(TOAST_ICONS, value) ? value : 'info';
    }

    function ensureToastHost() {
        if (toastHost && toastHost.parentNode) {
            return toastHost;
        }
        toastHost = document.getElementById('brikToasts');
        if (!toastHost) {
            toastHost = document.createElement('div');
            toastHost.id = 'brikToasts';
            toastHost.className = 'brik-toasts';
            toastHost.setAttribute('aria-live', 'polite');
            document.body.appendChild(toastHost);
        }
        return toastHost;
    }

    function createLucideIcon(name, className) {
        var icon = document.createElement('i');
        icon.setAttribute('data-lucide', name);
        icon.setAttribute('aria-hidden', 'true');
        icon.className = className;
        return icon;
    }

    function activeToasts() {
        if (!toastHost) {
            return [];
        }
        return Array.prototype.filter.call(toastHost.children, function (el) {
            return el.classList.contains('brik-toast') && !el._brikToastClosing;
        });
    }

    function stopToastTimer(el) {
        if (el._brikToastTimer) {
            window.clearTimeout(el._brikToastTimer);
            el._brikToastTimer = null;
            el._brikToastRemaining -= Date.now() - el._brikToastStarted;
        }
    }

    function startToastTimer(el) {
        if (el._brikToastTimer || el._brikToastClosing || el._brikToastRemaining === null) {
            return;
        }
        if (el._brikToastHover || el._brikToastFocus) {
            return;
        }
        el._brikToastStarted = Date.now();
        el._brikToastTimer = window.setTimeout(function () {
            el._brikToastTimer = null;
            removeToast(el, false);
        }, Math.max(el._brikToastRemaining, 0));
    }

    function removeToast(el, immediate) {
        if (!el || el._brikToastClosing) {
            return;
        }
        el._brikToastClosing = true;
        if (el._brikToastTimer) {
            window.clearTimeout(el._brikToastTimer);
            el._brikToastTimer = null;
        }

        function detach() {
            if (el.parentNode) {
                el.parentNode.removeChild(el);
            }
        }

        if (immediate || prefersReducedMotion()) {
            detach();
            return;
        }
        el.classList.remove('is-visible');
        window.setTimeout(detach, TOAST_LEAVE_MS);
    }

    function restartToast(el, duration) {
        if (el._brikToastTimer) {
            window.clearTimeout(el._brikToastTimer);
            el._brikToastTimer = null;
        }
        el._brikToastRemaining = duration > 0 ? duration : null;
        startToastTimer(el);
    }

    function bindToastPause(el) {
        el.addEventListener('mouseenter', function () {
            el._brikToastHover = true;
            stopToastTimer(el);
        });
        el.addEventListener('mouseleave', function () {
            el._brikToastHover = false;
            startToastTimer(el);
        });
        el.addEventListener('focusin', function () {
            el._brikToastFocus = true;
            stopToastTimer(el);
        });
        el.addEventListener('focusout', function (event) {
            if (event.relatedTarget && el.contains(event.relatedTarget)) {
                return;
            }
            el._brikToastFocus = false;
            startToastTimer(el);
        });
    }

    function buildToast(message, type) {
        var el = document.createElement('div');
        el.className = 'brik-toast brik-toast--' + type;
        el.setAttribute('role', type === 'error' || type === 'warning' ? 'alert' : 'status');
        el.setAttribute('aria-atomic', 'true');

        var iconWrap = document.createElement('span');
        iconWrap.className = 'brik-toast__icon';
        iconWrap.setAttribute('aria-hidden', 'true');
        iconWrap.appendChild(createLucideIcon(TOAST_ICONS[type], 'brik-toast__svg'));

        var text = document.createElement('span');
        text.className = 'brik-toast__msg';
        text.textContent = message;

        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'brik-toast__close';
        close.setAttribute('aria-label', TOAST_CLOSE_LABEL);
        close.setAttribute('title', TOAST_CLOSE_LABEL);
        close.appendChild(createLucideIcon('x', 'brik-toast__svg'));
        close.addEventListener('click', function () {
            removeToast(el, false);
        });

        el.appendChild(iconWrap);
        el.appendChild(text);
        el.appendChild(close);
        el._brikToastMessage = message;
        el._brikToastType = type;
        bindToastPause(el);
        return el;
    }

    function toast(message, type, options) {
        var text = String(message === null || message === undefined ? '' : message).trim();
        if (!text) {
            return null;
        }
        if (!document.body) {
            onReady(function () {
                toast(text, type, options);
            });
            return null;
        }

        var kind = toastType(type);
        var duration = options && typeof options.duration === 'number' ? options.duration : TOAST_DEFAULT_MS;
        var host = ensureToastHost();
        var current = activeToasts();

        for (var i = 0; i < current.length; i++) {
            if (current[i]._brikToastMessage === text && current[i]._brikToastType === kind) {
                restartToast(current[i], duration);
                return current[i];
            }
        }

        while (current.length >= TOAST_MAX) {
            removeToast(current.shift(), true);
        }

        var el = buildToast(text, kind);
        host.appendChild(el);
        renderIcons();

        if (prefersReducedMotion()) {
            el.classList.add('is-visible');
        } else {
            window.requestAnimationFrame(function () {
                window.requestAnimationFrame(function () {
                    el.classList.add('is-visible');
                });
            });
        }

        restartToast(el, duration);
        return el;
    }

    function dismissToasts() {
        activeToasts().forEach(function (el) {
            removeToast(el, true);
        });
    }

    function initServerToasts() {
        var notices = document.querySelectorAll('[data-brik-toast]');
        var count = notices.length;
        Array.prototype.forEach.call(notices, function (el) {
            var textEl = el.querySelector('.brik-flash__text') || el;
            var message = (textEl.textContent || '').trim();
            var type = el.getAttribute('data-brik-toast');
            if (el.parentNode) {
                el.parentNode.removeChild(el);
            }
            toast(message, type);
        });
        return count > 0;
    }

    function initValidationHighlight() {
        if (typeof window.ValidatorUpdateDisplay !== 'function' || !window.Page_Validators) {
            return;
        }

        var originalUpdateDisplay = window.ValidatorUpdateDisplay;

        function hasFailedValidator(controlId) {
            var validators = window.Page_Validators || [];
            for (var i = 0; i < validators.length; i++) {
                if (validators[i].controltovalidate === controlId && validators[i].isvalid === false) {
                    return true;
                }
            }
            return false;
        }

        function syncInput(controlId) {
            var input = controlId ? document.getElementById(controlId) : null;
            if (!input) {
                return;
            }
            var invalid = hasFailedValidator(controlId);
            input.classList.toggle('is-invalid', invalid);
            if (invalid) {
                input.setAttribute('aria-invalid', 'true');
            } else {
                input.removeAttribute('aria-invalid');
            }
        }

        window.ValidatorUpdateDisplay = function (val) {
            originalUpdateDisplay.apply(this, arguments);
            if (val && typeof val.controltovalidate === 'string') {
                syncInput(val.controltovalidate);
            }
        };
    }

    function decorateValidationSummaryIcons() {
        var lists = document.querySelectorAll('.brik-auth-alert ul');
        var added = false;
        Array.prototype.forEach.call(lists, function (ul) {
            var items = ul.children;
            for (var i = 0; i < items.length; i++) {
                var li = items[i];
                if (li.tagName !== 'LI' || li.querySelector('.brik-auth-alert__icon')) {
                    continue;
                }
                var icon = document.createElement('i');
                icon.setAttribute('data-lucide', 'circle-alert');
                icon.className = 'brik-auth-alert__icon';
                icon.setAttribute('aria-hidden', 'true');
                li.insertBefore(icon, li.firstChild);
                added = true;
            }
        });
        if (added) {
            renderIcons();
        }
    }

    function initValidationSummaryIcons() {
        decorateValidationSummaryIcons();
        if (typeof window.ValidationSummaryOnSubmit !== 'function') {
            return;
        }
        var originalSummaryOnSubmit = window.ValidationSummaryOnSubmit;
        window.ValidationSummaryOnSubmit = function () {
            var result = originalSummaryOnSubmit.apply(this, arguments);
            decorateValidationSummaryIcons();
            return result;
        };
    }

    var NON_TYPING_INPUT_TYPES = ['checkbox', 'radio', 'submit', 'button', 'image', 'reset', 'file', 'hidden', 'range', 'color'];

    function isTypingField(el) {
        if (!el || !el.tagName) {
            return false;
        }
        if (el.tagName === 'TEXTAREA') {
            return true;
        }
        if (el.tagName !== 'INPUT') {
            return false;
        }
        return NON_TYPING_INPUT_TYPES.indexOf((el.type || 'text').toLowerCase()) === -1;
    }

    function normalizeText(text) {
        return (text || '').replace(/\s+/g, ' ').trim();
    }

    function messageText(html) {
        if (!document.implementation || !document.implementation.createHTMLDocument) {
            return normalizeText(html);
        }
        var holder = document.implementation.createHTMLDocument('').createElement('div');
        holder.innerHTML = html;
        return normalizeText(holder.textContent);
    }

    function validatorsFor(controlId) {
        var result = [];
        var validators = window.Page_Validators || [];
        if (!controlId) {
            return result;
        }
        for (var i = 0; i < validators.length; i++) {
            if (validators[i].controltovalidate === controlId) {
                result.push(validators[i]);
            }
        }
        return result;
    }

    function sameValidationGroup(a, b) {
        return (a.validationGroup || '') === (b.validationGroup || '');
    }

    function isValidationSummary(el) {
        var summaries = window.Page_ValidationSummaries || [];
        for (var i = 0; i < summaries.length; i++) {
            if (summaries[i] === el) {
                return true;
            }
        }
        return false;
    }

    function removeSummaryItems(validators) {
        var summaries = window.Page_ValidationSummaries || [];
        for (var i = 0; i < summaries.length; i++) {
            var summary = summaries[i];
            var messages = [];
            validators.forEach(function (val) {
                if (sameValidationGroup(summary, val) && typeof val.errormessage === 'string' && val.errormessage) {
                    messages.push(messageText(val.errormessage));
                }
            });
            if (!messages.length) {
                continue;
            }
            var removed = false;
            Array.prototype.forEach.call(summary.querySelectorAll('li'), function (li) {
                if (messages.indexOf(normalizeText(li.textContent)) !== -1) {
                    li.parentNode.removeChild(li);
                    removed = true;
                }
            });
            if (removed && !summary.querySelector('li')) {
                summary.style.display = 'none';
            }
        }
    }

    function clearFieldError(input) {
        input.classList.remove('is-invalid');
        input.removeAttribute('aria-invalid');
        input._brikRevalidate = true;

        var validators = validatorsFor(input.id);
        if (!validators.length) {
            return;
        }
        var failed = validators.filter(function (val) {
            return val.isvalid === false;
        });
        removeSummaryItems(failed.length ? failed : validators);
        validators.forEach(function (val) {
            val.isvalid = true;
            if (typeof window.ValidatorUpdateDisplay === 'function') {
                window.ValidatorUpdateDisplay(val);
            }
        });
        if (typeof window.ValidatorUpdateIsValid === 'function') {
            window.ValidatorUpdateIsValid();
        }
    }

    var SERVER_ERROR_SCOPES = [
        { hostSelector: '.brik-auth-form-host', alertSelector: '.brik-auth-alert.alert-danger' },
        { hostSelector: '.adm-form-page', alertSelector: '.adm-alert--danger' }
    ];

    function hideServerErrors(input) {
        if (!input || !input.closest) {
            return;
        }
        SERVER_ERROR_SCOPES.forEach(function (scope) {
            var host = input.closest(scope.hostSelector);
            if (!host) {
                return;
            }
            Array.prototype.forEach.call(host.querySelectorAll(scope.alertSelector), function (panel) {
                if (!isValidationSummary(panel) && panel.style.display !== 'none') {
                    panel.style.display = 'none';
                }
            });
        });
    }

    function revalidateField(input) {
        var validators = validatorsFor(input.id);
        if (!validators.length || typeof window.ValidatorValidate !== 'function') {
            return;
        }
        validators.forEach(function (val) {
            window.ValidatorValidate(val, null, null);
        });
        if (typeof window.ValidatorUpdateIsValid === 'function') {
            window.ValidatorUpdateIsValid();
        }
    }

    function initClearErrorsOnInput() {
        document.addEventListener('input', function (event) {
            var input = event.target;
            if (!isTypingField(input)) {
                return;
            }
            hideServerErrors(input);
            if (input.classList.contains('is-invalid')) {
                clearFieldError(input);
            }
        });

        document.addEventListener('change', function (event) {
            var target = event.target;
            if (!target || !target.closest || !target.closest('.adm-form-page')) {
                return;
            }
            var tag = target.tagName;
            var isCheckbox = tag === 'INPUT' && (target.type || '').toLowerCase() === 'checkbox';
            if (tag !== 'SELECT' && !isCheckbox) {
                return;
            }
            hideServerErrors(target);
            if (target.classList.contains('is-invalid')) {
                clearFieldError(target);
            }
        });

        document.addEventListener('focusout', function (event) {
            var input = event.target;
            if (!input || input._brikRevalidate !== true) {
                return;
            }
            input._brikRevalidate = false;
            revalidateField(input);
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

    var SVG_NS = 'http://www.w3.org/2000/svg';
    var selectRegistry = [];
    var activeSelect = null;
    var selectListenersBound = false;
    var selectUidCounter = 0;
    var selectScrollRaf = 0;

    function createSelectIcon(pathD, className) {
        var svg = document.createElementNS(SVG_NS, 'svg');
        svg.setAttribute('viewBox', '0 0 24 24');
        svg.setAttribute('fill', 'none');
        svg.setAttribute('stroke', 'currentColor');
        svg.setAttribute('stroke-width', '2.2');
        svg.setAttribute('stroke-linecap', 'round');
        svg.setAttribute('stroke-linejoin', 'round');
        svg.setAttribute('aria-hidden', 'true');
        svg.setAttribute('class', className);

        var path = document.createElementNS(SVG_NS, 'path');
        path.setAttribute('d', pathD);
        svg.appendChild(path);
        return svg;
    }

    function cleanupDisconnectedSelects() {
        for (var i = selectRegistry.length - 1; i >= 0; i--) {
            var entry = selectRegistry[i];
            if (!document.body.contains(entry.select)) {
                if (activeSelect === entry) {
                    activeSelect = null;
                }
                if (entry.observer) {
                    entry.observer.disconnect();
                }
                if (entry.menu && entry.menu.parentNode) {
                    entry.menu.parentNode.removeChild(entry.menu);
                }
                selectRegistry.splice(i, 1);
            }
        }
    }

    function findAssociatedLabel(select) {
        if (!select.id) {
            return null;
        }
        var labels = document.querySelectorAll('label[for]');
        for (var i = 0; i < labels.length; i++) {
            if (labels[i].getAttribute('for') === select.id) {
                return labels[i];
            }
        }
        return null;
    }

    function positionSelectMenu(entry) {
        var triggerRect = entry.trigger.getBoundingClientRect();
        var vw = window.innerWidth || root.clientWidth;
        var vh = window.innerHeight || root.clientHeight;
        var gap = 6;
        var edgeMargin = 8;

        entry.menu.style.minWidth = Math.max(Math.round(triggerRect.width), 96) + 'px';
        entry.menu.style.maxHeight = '280px';

        var menuRect = entry.menu.getBoundingClientRect();
        var naturalHeight = entry.menu.scrollHeight || menuRect.height;
        var spaceBelow = Math.max(0, vh - triggerRect.bottom - gap - edgeMargin);
        var spaceAbove = Math.max(0, triggerRect.top - gap - edgeMargin);
        var placeTop = spaceBelow < naturalHeight && spaceAbove > spaceBelow;
        var availableHeight = placeTop ? spaceAbove : spaceBelow;
        var maxHeight = Math.max(110, Math.min(280, availableHeight));

        entry.menu.style.maxHeight = maxHeight + 'px';
        var renderedHeight = Math.min(naturalHeight, maxHeight);
        var top = placeTop
            ? Math.max(edgeMargin, triggerRect.top - renderedHeight - gap)
            : Math.min(vh - edgeMargin - renderedHeight, triggerRect.bottom + gap);

        var menuWidth = entry.menu.offsetWidth || menuRect.width || triggerRect.width;
        var left = triggerRect.left;
        if (left + menuWidth > vw - edgeMargin) {
            left = triggerRect.right - menuWidth;
        }
        left = Math.max(edgeMargin, Math.min(left, vw - edgeMargin - menuWidth));

        entry.menu.style.top = Math.round(top) + 'px';
        entry.menu.style.left = Math.round(left) + 'px';
        entry.menu.setAttribute('data-placement', placeTop ? 'top' : 'bottom');
    }

    function setHighlightedOption(entry, itemIndex) {
        var items = entry.optionItems;
        for (var i = 0; i < items.length; i++) {
            items[i].classList.toggle('is-highlighted', i === itemIndex);
        }
        entry.highlightedIndex = itemIndex;
        if (itemIndex >= 0 && items[itemIndex]) {
            entry.trigger.setAttribute('aria-activedescendant', items[itemIndex].id);
            if (items[itemIndex].scrollIntoView) {
                items[itemIndex].scrollIntoView({ block: 'nearest' });
            }
        } else {
            entry.trigger.removeAttribute('aria-activedescendant');
        }
    }

    function moveHighlightedOption(entry, step) {
        var items = entry.optionItems;
        if (!items.length) {
            return;
        }
        var count = items.length;
        var idx = entry.highlightedIndex;
        if (idx < 0 || idx >= count) {
            idx = step > 0 ? -1 : 0;
        }
        for (var attempts = 0; attempts < count; attempts++) {
            idx = (idx + step + count) % count;
            if (!items[idx].disabled) {
                setHighlightedOption(entry, idx);
                return;
            }
        }
    }

    function highlightEdgeOption(entry, fromStart) {
        var items = entry.optionItems;
        var start = fromStart ? 0 : items.length - 1;
        var step = fromStart ? 1 : -1;
        for (var i = start; i >= 0 && i < items.length; i += step) {
            if (!items[i].disabled) {
                setHighlightedOption(entry, i);
                return;
            }
        }
    }

    function syncSelectUI(entry) {
        var select = entry.select;
        entry.trigger.disabled = !!select.disabled;
        var isInvalid = select.classList.contains('is-invalid') || select.getAttribute('aria-invalid') === 'true';
        entry.wrapper.classList.toggle('is-invalid', isInvalid);

        var selectedIdx = select.selectedIndex;
        var selectedOption = selectedIdx >= 0 ? select.options[selectedIdx] : select.options[0];
        entry.valueEl.textContent = selectedOption ? selectedOption.text : '';

        var items = entry.optionItems;
        for (var i = 0; i < items.length; i++) {
            var item = items[i];
            var optIdx = parseInt(item.getAttribute('data-option-index'), 10);
            var isSelected = optIdx === selectedIdx;
            item.classList.toggle('is-selected', isSelected);
            item.setAttribute('aria-selected', isSelected ? 'true' : 'false');
        }
    }

    function closeSelectMenu(entry, restoreFocus) {
        if (!entry || !entry.isOpen) {
            return;
        }
        entry.isOpen = false;
        entry.wrapper.classList.remove('is-open');
        entry.menu.classList.remove('is-open');
        entry.menu.hidden = true;
        entry.trigger.setAttribute('aria-expanded', 'false');
        entry.trigger.removeAttribute('aria-activedescendant');
        entry.highlightedIndex = -1;
        if (activeSelect === entry) {
            activeSelect = null;
        }
        if (restoreFocus && entry.trigger && document.body.contains(entry.trigger)) {
            try {
                entry.trigger.focus({ preventScroll: true });
            } catch (e) {
                entry.trigger.focus();
            }
        }
    }

    function openSelectMenu(entry) {
        if (entry.select.disabled || entry.isOpen) {
            return;
        }
        if (activeSelect && activeSelect !== entry) {
            closeSelectMenu(activeSelect, false);
        }

        syncSelectUI(entry);
        if (!entry.menu.parentNode) {
            document.body.appendChild(entry.menu);
        }
        entry.menu.hidden = false;
        entry.menu.classList.remove('is-open');
        positionSelectMenu(entry);

        entry.isOpen = true;
        activeSelect = entry;
        entry.wrapper.classList.add('is-open');
        entry.trigger.setAttribute('aria-expanded', 'true');

        var selectedItemIdx = -1;
        for (var i = 0; i < entry.optionItems.length; i++) {
            if (entry.optionItems[i].classList.contains('is-selected') && !entry.optionItems[i].disabled) {
                selectedItemIdx = i;
                break;
            }
        }
        if (selectedItemIdx >= 0) {
            setHighlightedOption(entry, selectedItemIdx);
        } else {
            highlightEdgeOption(entry, true);
        }

        window.requestAnimationFrame(function () {
            if (entry.isOpen) {
                entry.menu.classList.add('is-open');
            }
        });
    }

    function chooseSelectOption(entry, optionIndex) {
        var select = entry.select;
        var opt = select.options[optionIndex];
        if (!opt || opt.disabled) {
            return;
        }
        var changed = select.selectedIndex !== optionIndex;
        select.selectedIndex = optionIndex;
        syncSelectUI(entry);
        closeSelectMenu(entry, true);

        if (changed) {
            var changeEvent;
            if (typeof window.Event === 'function') {
                changeEvent = new window.Event('change', { bubbles: true });
            } else {
                changeEvent = document.createEvent('HTMLEvents');
                changeEvent.initEvent('change', true, false);
            }
            select.dispatchEvent(changeEvent);
        }
    }

    function appendOptionItem(entry, option, optionIndex, groupDisabled) {
        var item = document.createElement('button');
        item.type = 'button';
        item.className = 'brik-select__option';
        item.id = entry.menuId + '-opt-' + optionIndex;
        item.setAttribute('role', 'option');
        item.setAttribute('tabindex', '-1');
        item.setAttribute('data-option-index', String(optionIndex));
        item.setAttribute('aria-selected', 'false');
        item.disabled = !!(option.disabled || groupDisabled);

        var textSpan = document.createElement('span');
        textSpan.className = 'brik-select__option-text';
        textSpan.textContent = option.text;
        item.appendChild(textSpan);
        item.appendChild(createSelectIcon('M20 6L9 17l-5-5', 'brik-select__check'));

        var itemIdx = entry.optionItems.length;
        item.addEventListener('mouseenter', function () {
            if (!item.disabled) {
                setHighlightedOption(entry, itemIdx);
            }
        });
        item.addEventListener('click', function (event) {
            event.preventDefault();
            event.stopPropagation();
            chooseSelectOption(entry, optionIndex);
        });

        entry.optionItems.push(item);
        entry.menu.appendChild(item);
    }

    function rebuildSelectOptions(entry) {
        entry.menu.innerHTML = '';
        entry.optionItems = [];

        var select = entry.select;
        var optionCounter = 0;
        var children = select.children;
        for (var i = 0; i < children.length; i++) {
            var child = children[i];
            if (child.tagName === 'OPTGROUP') {
                if (child.label) {
                    var groupLabel = document.createElement('div');
                    groupLabel.className = 'brik-select__group-label';
                    groupLabel.setAttribute('role', 'presentation');
                    groupLabel.textContent = child.label;
                    entry.menu.appendChild(groupLabel);
                }
                var groupOptions = child.children;
                for (var j = 0; j < groupOptions.length; j++) {
                    if (groupOptions[j].tagName === 'OPTION') {
                        appendOptionItem(entry, groupOptions[j], optionCounter++, !!child.disabled);
                    }
                }
            } else if (child.tagName === 'OPTION') {
                appendOptionItem(entry, child, optionCounter++, false);
            }
        }

        syncSelectUI(entry);
    }

    function handleSelectTypeahead(entry, ch) {
        var now = Date.now();
        if (now - entry.lastTypeTime > 550) {
            entry.typeBuffer = '';
        }
        entry.lastTypeTime = now;
        entry.typeBuffer += ch.toLowerCase();

        var items = entry.optionItems;
        var count = items.length;
        if (!count) {
            return;
        }
        var startIdx = entry.highlightedIndex >= 0 ? (entry.highlightedIndex + 1) % count : 0;
        for (var offset = 0; offset < count; offset++) {
            var idx = (startIdx + offset) % count;
            var item = items[idx];
            if (item.disabled) {
                continue;
            }
            var label = (item.textContent || '').trim().toLowerCase();
            if (label.indexOf(entry.typeBuffer) === 0) {
                if (!entry.isOpen) {
                    openSelectMenu(entry);
                }
                setHighlightedOption(entry, idx);
                return;
            }
        }
    }

    function bindGlobalSelectListeners() {
        if (selectListenersBound) {
            return;
        }
        selectListenersBound = true;

        document.addEventListener('pointerdown', function (event) {
            if (!activeSelect) {
                return;
            }
            var target = event.target;
            if (activeSelect.wrapper.contains(target) || activeSelect.menu.contains(target)) {
                return;
            }
            closeSelectMenu(activeSelect, false);
        });

        window.addEventListener('resize', function () {
            if (activeSelect) {
                positionSelectMenu(activeSelect);
            }
        });

        window.addEventListener('scroll', function (event) {
            if (!activeSelect) {
                return;
            }
            if (event && event.target && (event.target === activeSelect.menu || (activeSelect.menu.contains && activeSelect.menu.contains(event.target)))) {
                return;
            }
            if (selectScrollRaf) {
                return;
            }
            selectScrollRaf = window.requestAnimationFrame(function () {
                selectScrollRaf = 0;
                if (!activeSelect) {
                    return;
                }
                var rect = activeSelect.trigger.getBoundingClientRect();
                var vh = window.innerHeight || root.clientHeight;
                if (rect.bottom < 0 || rect.top > vh) {
                    closeSelectMenu(activeSelect, false);
                    return;
                }
                positionSelectMenu(activeSelect);
            });
        }, true);

        window.addEventListener('pageshow', function () {
            cleanupDisconnectedSelects();
            for (var i = 0; i < selectRegistry.length; i++) {
                syncSelectUI(selectRegistry[i]);
            }
        });
    }

    function enhanceSelect(select) {
        if (!select || select.dataset.brikSelectReady === '1') {
            return;
        }
        if (select.multiple || select.size > 1 || select.hasAttribute('data-native-select')) {
            return;
        }

        select.dataset.brikSelectReady = '1';
        var uid = ++selectUidCounter;

        var wrapper = document.createElement('div');
        wrapper.className = 'brik-select';

        var isSoft = select.classList.contains('pl-select') || select.classList.contains('pg__size-select');
        if (isSoft) {
            wrapper.classList.add('brik-select--soft');
        } else if (select.classList.contains('form-select-sm')) {
            wrapper.classList.add('brik-select--sm');
        }
        if (select.classList.contains('brik-auth-input')) {
            wrapper.classList.add('brik-select--auth');
        }

        var explicitWidth = select.style.width;
        if (explicitWidth) {
            wrapper.style.width = explicitWidth;
        } else if (select.classList.contains('form-select') && !isSoft && !select.classList.contains('w-auto')) {
            wrapper.classList.add('brik-select--block');
        }

        var parent = select.parentNode;
        if (!parent) {
            return;
        }
        parent.insertBefore(wrapper, select);
        wrapper.appendChild(select);
        select.classList.add('brik-select__native');
        select.setAttribute('tabindex', '-1');
        select.setAttribute('aria-hidden', 'true');

        var trigger = document.createElement('button');
        trigger.type = 'button';
        trigger.className = 'brik-select__trigger';
        trigger.setAttribute('role', 'combobox');
        trigger.setAttribute('aria-haspopup', 'listbox');
        trigger.setAttribute('aria-expanded', 'false');

        var menuId = 'brik-select-menu-' + uid;
        trigger.setAttribute('aria-controls', menuId);

        var valueEl = document.createElement('span');
        valueEl.className = 'brik-select__value';
        valueEl.id = 'brik-select-val-' + uid;
        trigger.appendChild(valueEl);
        trigger.appendChild(createSelectIcon('M6 9l6 6 6-6', 'brik-select__chevron'));

        var ariaLabel = select.getAttribute('aria-label');
        var ariaLabelledBy = select.getAttribute('aria-labelledby');
        if (ariaLabel) {
            trigger.setAttribute('aria-label', ariaLabel);
        } else if (ariaLabelledBy) {
            trigger.setAttribute('aria-labelledby', ariaLabelledBy + ' ' + valueEl.id);
        } else {
            var assocLabel = findAssociatedLabel(select);
            if (assocLabel) {
                if (!assocLabel.id) {
                    assocLabel.id = 'brik-select-lbl-' + uid;
                }
                trigger.setAttribute('aria-labelledby', assocLabel.id + ' ' + valueEl.id);
            }
        }

        var menu = document.createElement('div');
        menu.className = 'brik-select__menu';
        menu.id = menuId;
        menu.setAttribute('role', 'listbox');
        menu.hidden = true;
        if (ariaLabel) {
            menu.setAttribute('aria-label', ariaLabel);
        }

        wrapper.appendChild(trigger);
        document.body.appendChild(menu);

        var entry = {
            select: select,
            wrapper: wrapper,
            trigger: trigger,
            valueEl: valueEl,
            menu: menu,
            menuId: menuId,
            optionItems: [],
            highlightedIndex: -1,
            isOpen: false,
            typeBuffer: '',
            lastTypeTime: 0,
            observer: null
        };

        rebuildSelectOptions(entry);

        trigger.addEventListener('click', function (event) {
            event.preventDefault();
            if (entry.isOpen) {
                closeSelectMenu(entry, false);
            } else {
                openSelectMenu(entry);
            }
        });

        trigger.addEventListener('keydown', function (event) {
            var key = event.key;
            if (key === 'ArrowDown') {
                event.preventDefault();
                if (!entry.isOpen) {
                    openSelectMenu(entry);
                } else {
                    moveHighlightedOption(entry, 1);
                }
            } else if (key === 'ArrowUp') {
                event.preventDefault();
                if (!entry.isOpen) {
                    openSelectMenu(entry);
                } else {
                    moveHighlightedOption(entry, -1);
                }
            } else if (key === 'Home' && entry.isOpen) {
                event.preventDefault();
                highlightEdgeOption(entry, true);
            } else if (key === 'End' && entry.isOpen) {
                event.preventDefault();
                highlightEdgeOption(entry, false);
            } else if (key === 'Enter' || key === ' ') {
                event.preventDefault();
                if (!entry.isOpen) {
                    openSelectMenu(entry);
                } else if (entry.highlightedIndex >= 0 && entry.optionItems[entry.highlightedIndex]) {
                    var optIdx = parseInt(entry.optionItems[entry.highlightedIndex].getAttribute('data-option-index'), 10);
                    chooseSelectOption(entry, optIdx);
                }
            } else if (key === 'Escape' && entry.isOpen) {
                event.preventDefault();
                closeSelectMenu(entry, true);
            } else if (key === 'Tab' && entry.isOpen) {
                closeSelectMenu(entry, false);
            } else if (key && key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey) {
                handleSelectTypeahead(entry, key);
            }
        });

        select.addEventListener('focus', function () {
            if (document.body.contains(trigger)) {
                trigger.focus();
            }
        });

        select.addEventListener('change', function () {
            syncSelectUI(entry);
        });

        if (typeof window.MutationObserver === 'function') {
            entry.observer = new window.MutationObserver(function (mutations) {
                var needsRebuild = false;
                for (var i = 0; i < mutations.length; i++) {
                    if (mutations[i].type === 'childList') {
                        needsRebuild = true;
                        break;
                    }
                }
                if (needsRebuild) {
                    rebuildSelectOptions(entry);
                } else {
                    syncSelectUI(entry);
                }
            });
            entry.observer.observe(select, { childList: true, subtree: true, attributes: true, attributeFilter: ['disabled', 'class', 'aria-invalid'] });
        }

        selectRegistry.push(entry);
    }

    function initCustomSelects(container) {
        cleanupDisconnectedSelects();
        bindGlobalSelectListeners();

        var scope = container && container.querySelectorAll ? container : document;
        var selects = scope.querySelectorAll('select');
        for (var i = 0; i < selects.length; i++) {
            enhanceSelect(selects[i]);
        }

        if (!container && window.Sys && window.Sys.WebForms && window.Sys.WebForms.PageRequestManager && !window._brikSelectPrmBound) {
            window._brikSelectPrmBound = true;
            window.Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                initCustomSelects();
                renderIcons();
            });
        }
    }

    var FOCUSABLE_SELECTOR = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

    function isRendered(el) {
        return !!(el.offsetWidth || el.offsetHeight || el.getClientRects().length);
    }

    function focusElement(el) {
        if (!el || !el.focus) {
            return;
        }
        try {
            el.focus({ preventScroll: true });
        } catch (e) {
            el.focus();
        }
    }

    function initEnterSubmit() {
        document.addEventListener('keydown', function (event) {
            if (event.key !== 'Enter' || event.defaultPrevented || event.isComposing) {
                return;
            }
            var target = event.target;
            if (!target || target.tagName !== 'INPUT' || !target.closest) {
                return;
            }
            var type = (target.type || '').toLowerCase();
            if (type === 'submit' || type === 'button' || type === 'image' || type === 'reset' || type === 'file') {
                return;
            }
            var host = target.closest('[data-enter-submit]');
            var button = host ? host.querySelector('.brik-auth-submit') : null;
            if (!button) {
                return;
            }
            event.preventDefault();
            button.click();
        });
    }

    function trapModalTab(dialog, event) {
        var items = Array.prototype.filter.call(dialog.querySelectorAll(FOCUSABLE_SELECTOR), isRendered);
        if (!items.length) {
            event.preventDefault();
            focusElement(dialog);
            return;
        }
        var first = items[0];
        var last = items[items.length - 1];
        var active = document.activeElement;
        if (!dialog.contains(active)) {
            event.preventDefault();
            focusElement(event.shiftKey ? last : first);
        } else if (event.shiftKey && (active === first || active === dialog)) {
            event.preventDefault();
            focusElement(last);
        } else if (!event.shiftKey && active === last) {
            event.preventDefault();
            focusElement(first);
        }
    }

    function setModalInert(targets, on) {
        Array.prototype.forEach.call(targets, function (el) {
            if (on) {
                el.setAttribute('inert', '');
                el.setAttribute('aria-hidden', 'true');
            } else {
                el.removeAttribute('inert');
                el.removeAttribute('aria-hidden');
            }
        });
    }

    var AREA_STORAGE_KEY = 'brik-nav-area';

    function currentWorkspaceArea() {
        return root.classList.contains('brik-admin-shell') ? 'admin' : 'public';
    }

    function clearWorkspaceArea() {
        try {
            window.sessionStorage.removeItem(AREA_STORAGE_KEY);
        } catch (e) {
        }
    }

    function initAreaTransitionToast(hadServerToast) {
        var area = currentWorkspaceArea();
        var isAuthOrError = !!document.querySelector('.brik-error-page')
            || /\/Account\/(Login|Register|Logout)\.aspx$/i.test(window.location.pathname || '');

        function isAdminReferrer() {
            if (!document.referrer) {
                return false;
            }
            try {
                var refUrl = new window.URL(document.referrer, window.location.href);
                return refUrl.origin === window.location.origin && /^\/Admin(\/|$)/i.test(refUrl.pathname);
            } catch (e) {
                return false;
            }
        }

        var prevArea = null;
        try {
            prevArea = window.sessionStorage.getItem(AREA_STORAGE_KEY);
            if (!isAuthOrError) {
                window.sessionStorage.setItem(AREA_STORAGE_KEY, area);
            }
        } catch (e) {
            return;
        }

        if (isAuthOrError) {
            return;
        }

        if (area === 'admin') {
            if (!hadServerToast && (prevArea === 'public' || (!prevArea && !isAdminReferrer()))) {
                toast('Đã chuyển sang trang quản trị.', 'info');
            }
        } else if (prevArea === 'admin' && !hadServerToast) {
            toast('Đã quay lại trang chủ BRIK.', 'info');
        }

        window.addEventListener('pageshow', function (event) {
            if (!event.persisted) {
                return;
            }
            try {
                window.sessionStorage.setItem(AREA_STORAGE_KEY, currentWorkspaceArea());
            } catch (e) {
            }
        });
    }

    var openConfirm = (function () {
        var modal = null;
        var dialog = null;
        var iconBox = null;
        var titleEl = null;
        var subEl = null;
        var cancelBtn = null;
        var confirmBtn = null;
        var opened = false;
        var hideTimer = 0;
        var pressedOnBackdrop = false;
        var activeInertTargets = null;
        var currentOptions = null;

        function ensureModal() {
            if (modal) {
                return modal;
            }

            modal = document.createElement('div');
            modal.id = 'brikConfirmModal';
            modal.className = 'brik-modal';
            modal.hidden = true;

            dialog = document.createElement('div');
            dialog.className = 'brik-modal__dialog brik-confirm-dialog';
            dialog.setAttribute('role', 'dialog');
            dialog.setAttribute('aria-modal', 'true');
            dialog.setAttribute('aria-labelledby', 'brikConfirmModalTitle');
            dialog.setAttribute('aria-describedby', 'brikConfirmModalSub');
            dialog.setAttribute('tabindex', '-1');

            var closeBtn = document.createElement('button');
            closeBtn.type = 'button';
            closeBtn.className = 'brik-modal__close';
            closeBtn.setAttribute('data-brik-confirm-close', 'true');
            closeBtn.setAttribute('aria-label', 'Đóng');
            closeBtn.setAttribute('title', 'Đóng');
            closeBtn.appendChild(createLucideIcon('x', ''));

            iconBox = document.createElement('div');
            iconBox.className = 'brik-confirm-icon';
            iconBox.setAttribute('aria-hidden', 'true');

            titleEl = document.createElement('h2');
            titleEl.id = 'brikConfirmModalTitle';
            titleEl.className = 'brik-auth-title';

            subEl = document.createElement('p');
            subEl.id = 'brikConfirmModalSub';
            subEl.className = 'brik-auth-sub';

            var actions = document.createElement('div');
            actions.className = 'brik-confirm-actions';

            cancelBtn = document.createElement('button');
            cancelBtn.type = 'button';
            cancelBtn.className = 'brik-confirm-btn brik-confirm-btn--cancel';
            cancelBtn.setAttribute('data-brik-confirm-close', 'true');

            confirmBtn = document.createElement('button');
            confirmBtn.type = 'button';
            confirmBtn.className = 'brik-confirm-btn brik-confirm-btn--danger';
            confirmBtn.setAttribute('data-brik-confirm-ok', 'true');

            actions.appendChild(cancelBtn);
            actions.appendChild(confirmBtn);

            dialog.appendChild(closeBtn);
            dialog.appendChild(iconBox);
            dialog.appendChild(titleEl);
            dialog.appendChild(subEl);
            dialog.appendChild(actions);
            modal.appendChild(dialog);
            document.body.appendChild(modal);

            modal.addEventListener('mousedown', function (event) {
                pressedOnBackdrop = event.target === modal;
            });

            modal.addEventListener('click', function (event) {
                if (event.target === modal) {
                    if (pressedOnBackdrop) {
                        close(false);
                    }
                    pressedOnBackdrop = false;
                    return;
                }
                if (event.target.closest && event.target.closest('[data-brik-confirm-close]')) {
                    close(false);
                    return;
                }
                if (event.target.closest && event.target.closest('[data-brik-confirm-ok]')) {
                    confirmSelection();
                }
            });

            document.addEventListener('keydown', function (event) {
                if (!opened) {
                    return;
                }
                if (event.key === 'Escape' || event.key === 'Esc') {
                    event.preventDefault();
                    close(false);
                } else if (event.key === 'Tab') {
                    trapModalTab(dialog, event);
                }
            });

            return modal;
        }

        function close(confirmed) {
            if (!opened) {
                return;
            }
            var opts = currentOptions;
            currentOptions = null;
            opened = false;
            modal.classList.remove('is-open');
            root.classList.remove('brik-modal-open');
            if (activeInertTargets) {
                setModalInert(activeInertTargets, false);
                activeInertTargets = null;
            }

            if (prefersReducedMotion()) {
                modal.hidden = true;
            } else {
                hideTimer = window.setTimeout(function () {
                    if (!opened) {
                        modal.hidden = true;
                    }
                }, 220);
            }

            if (!confirmed && opts) {
                var target = opts.returnFocus && document.body.contains(opts.returnFocus)
                    ? opts.returnFocus
                    : null;
                if (target) {
                    focusElement(target);
                }
                if (typeof opts.onCancel === 'function') {
                    opts.onCancel();
                }
            }
        }

        function confirmSelection() {
            var opts = currentOptions;
            if (!opts) {
                close(false);
                return;
            }
            if (confirmBtn && opts.disableOnConfirm) {
                confirmBtn.disabled = true;
            }
            close(true);
            if (typeof opts.onConfirm === 'function') {
                opts.onConfirm();
            }
        }

        return function (options) {
            ensureModal();
            window.clearTimeout(hideTimer);

            var opts = options || {};
            currentOptions = opts;

            var isPrimary = opts.tone === 'primary';
            iconBox.className = isPrimary ? 'brik-confirm-icon brik-confirm-icon--primary' : 'brik-confirm-icon';
            while (iconBox.firstChild) {
                iconBox.removeChild(iconBox.firstChild);
            }
            iconBox.appendChild(createLucideIcon(opts.icon || 'alert-triangle', ''));

            titleEl.textContent = opts.title || 'Xác nhận thao tác?';
            subEl.textContent = opts.message || 'Bạn có chắc chắn muốn thực hiện thao tác này?';
            cancelBtn.textContent = opts.cancelText || 'Hủy';
            confirmBtn.textContent = opts.confirmText || 'Xác nhận';
            confirmBtn.className = isPrimary
                ? 'brik-confirm-btn brik-confirm-btn--primary'
                : 'brik-confirm-btn brik-confirm-btn--danger';
            confirmBtn.disabled = false;

            renderIcons();

            activeInertTargets = document.querySelectorAll('.brik-skip, .app-header, .app-main, .app-footer, .back-to-top');
            if (!opened) {
                opened = true;
                modal.hidden = false;
                root.classList.add('brik-modal-open');
                setModalInert(activeInertTargets, true);
                void modal.offsetWidth;
                modal.classList.add('is-open');
            }

            focusElement(cancelBtn || dialog);
        };
    })();

    function triggerAction(trigger) {
        if (!trigger) {
            return;
        }
        var href = trigger.getAttribute('href') || '';
        var postBackMatch = href.match(/^javascript:\s*__doPostBack\(\s*'([^']+)'\s*,\s*'([^']*)'\s*\)\s*;?$/);
        if (postBackMatch && typeof window.__doPostBack === 'function') {
            window.__doPostBack(postBackMatch[1], postBackMatch[2]);
            return;
        }

        trigger._brikConfirmBypass = true;
        trigger.click();
    }

    function initLogoutConfirm() {
        function hideDropdown(trigger) {
            var wrap = trigger && trigger.closest ? trigger.closest('.brik-user') : null;
            var toggle = wrap ? wrap.querySelector('[data-bs-toggle="dropdown"]') : null;
            if (toggle && window.bootstrap && window.bootstrap.Dropdown) {
                var instance = window.bootstrap.Dropdown.getOrCreateInstance(toggle);
                if (instance && typeof instance.hide === 'function') {
                    instance.hide();
                }
            }
            return toggle;
        }

        document.addEventListener('click', function (event) {
            var switchLink = event.target && event.target.closest ? event.target.closest('.brik-user-menu__switch') : null;
            if (switchLink) {
                clearWorkspaceArea();
                return;
            }
            var logoutLink = event.target && event.target.closest ? event.target.closest('.brik-user-menu__logout') : null;
            if (!logoutLink) {
                return;
            }
            if (logoutLink._brikConfirmBypass) {
                delete logoutLink._brikConfirmBypass;
                return;
            }
            if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey || event.button !== 0) {
                return;
            }

            event.preventDefault();
            event.stopPropagation();
            var toggle = hideDropdown(logoutLink);
            openConfirm({
                icon: 'log-out',
                title: 'Đăng xuất?',
                message: 'Bạn có chắc chắn muốn đăng xuất khỏi tài khoản BRIK không?',
                confirmText: 'Đăng xuất',
                tone: 'danger',
                disableOnConfirm: true,
                returnFocus: (toggle && isRendered(toggle)) ? toggle : logoutLink,
                onConfirm: function () {
                    clearWorkspaceArea();
                    triggerAction(logoutLink);
                }
            });
        });
    }

    function initConfirmLinks() {
        document.addEventListener('click', function (event) {
            var trigger = event.target && event.target.closest ? event.target.closest('[data-brik-confirm]') : null;
            if (!trigger) {
                return;
            }
            if (trigger._brikConfirmBypass) {
                delete trigger._brikConfirmBypass;
                return;
            }
            if (trigger.disabled || trigger.getAttribute('aria-disabled') === 'true' || trigger.classList.contains('disabled')) {
                event.preventDefault();
                event.stopPropagation();
                return;
            }
            if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey || event.button !== 0) {
                return;
            }

            event.preventDefault();
            event.stopPropagation();
            openConfirm({
                icon: trigger.getAttribute('data-brik-confirm-icon') || 'alert-triangle',
                title: trigger.getAttribute('data-brik-confirm-title') || 'Xác nhận thao tác?',
                message: trigger.getAttribute('data-brik-confirm') || 'Bạn có chắc chắn muốn thực hiện thao tác này?',
                confirmText: trigger.getAttribute('data-brik-confirm-ok') || 'Xác nhận',
                tone: trigger.getAttribute('data-brik-confirm-tone') || 'danger',
                disableOnConfirm: true,
                returnFocus: trigger,
                onConfirm: function () {
                    triggerAction(trigger);
                }
            });
        });
    }

    function initAuthModal() {
        var modal = document.getElementById('brikAuthModal');
        var dialog = modal ? modal.querySelector('.brik-modal__dialog') : null;
        if (!dialog) {
            return;
        }

        var title = document.getElementById('brikAuthModalTitle');
        var subtitle = document.getElementById('brikAuthModalSub');
        var tabs = modal.querySelectorAll('[role="tab"][data-auth-tab]');
        var panels = modal.querySelectorAll('[data-auth-panel]');
        var inertTargets = document.querySelectorAll('.brik-skip, .app-header, .app-main, .app-footer, .back-to-top');
        var currentTab = 'login';
        var opened = false;
        var returnFocus = null;
        var hideTimer = 0;
        var pressedOnBackdrop = false;

        function setText(el) {
            var text = el ? el.getAttribute('data-text-' + currentTab) : null;
            if (text) {
                el.textContent = text;
            }
        }

        function activePanel() {
            return modal.querySelector('[data-auth-panel="' + currentTab + '"]');
        }

        function focusFirstField() {
            var panel = activePanel();
            var target = panel
                ? panel.querySelector('input.is-invalid') || panel.querySelector('input:not([type="hidden"]):not([type="checkbox"])')
                : null;
            focusElement(target || dialog);
        }

        function setTab(name) {
            currentTab = name === 'register' ? 'register' : 'login';
            Array.prototype.forEach.call(tabs, function (tab) {
                var active = tab.getAttribute('data-auth-tab') === currentTab;
                tab.classList.toggle('is-active', active);
                tab.setAttribute('aria-selected', active ? 'true' : 'false');
                tab.setAttribute('tabindex', active ? '0' : '-1');
            });
            Array.prototype.forEach.call(panels, function (panel) {
                panel.hidden = panel.getAttribute('data-auth-panel') !== currentTab;
            });
            setText(title);
            setText(subtitle);
        }

        function open(tab, trigger) {
            window.clearTimeout(hideTimer);
            setTab(tab);
            if (!opened) {
                returnFocus = trigger || null;
                opened = true;
                modal.hidden = false;
                root.classList.add('brik-modal-open');
                setModalInert(inertTargets, true);
                void modal.offsetWidth;
                modal.classList.add('is-open');
            }
            focusFirstField();
        }

        function close() {
            if (!opened) {
                return;
            }
            opened = false;
            modal.classList.remove('is-open');
            root.classList.remove('brik-modal-open');
            setModalInert(inertTargets, false);
            if (prefersReducedMotion()) {
                modal.hidden = true;
            } else {
                hideTimer = window.setTimeout(function () {
                    if (!opened) {
                        modal.hidden = true;
                    }
                }, 220);
            }
            var target = returnFocus && document.body.contains(returnFocus)
                ? returnFocus
                : document.querySelector('.app-header [data-auth-modal="login"]');
            returnFocus = null;
            focusElement(target);
        }

        function moveTab(event) {
            var keys = { ArrowLeft: -1, ArrowRight: 1, Home: 0, End: 0 };
            if (!keys.hasOwnProperty(event.key)) {
                return;
            }
            event.preventDefault();
            var list = Array.prototype.slice.call(tabs);
            var index = list.indexOf(event.target);
            var next;
            if (event.key === 'Home') {
                next = 0;
            } else if (event.key === 'End') {
                next = list.length - 1;
            } else {
                next = (index + keys[event.key] + list.length) % list.length;
            }
            setTab(list[next].getAttribute('data-auth-tab'));
            focusElement(list[next]);
        }

        document.addEventListener('click', function (event) {
            if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
                return;
            }
            var link = event.target && event.target.closest ? event.target.closest('[data-auth-modal]') : null;
            if (!link) {
                return;
            }
            event.preventDefault();
            open(link.getAttribute('data-auth-modal'), link);
        });

        modal.addEventListener('mousedown', function (event) {
            pressedOnBackdrop = event.target === modal;
        });

        modal.addEventListener('click', function (event) {
            if (event.target === modal) {
                if (pressedOnBackdrop) {
                    close();
                }
                pressedOnBackdrop = false;
                return;
            }
            var closer = event.target.closest('[data-auth-modal-close]');
            if (closer) {
                close();
                return;
            }
            var switcher = event.target.closest('[data-auth-tab]');
            if (switcher) {
                setTab(switcher.getAttribute('data-auth-tab'));
                if (switcher.getAttribute('role') === 'tab') {
                    focusElement(switcher);
                } else {
                    focusFirstField();
                }
            }
        });

        Array.prototype.forEach.call(tabs, function (tab) {
            tab.addEventListener('keydown', moveTab);
        });

        document.addEventListener('keydown', function (event) {
            if (!opened) {
                return;
            }
            if (event.key === 'Escape' || event.key === 'Esc') {
                event.preventDefault();
                close();
            } else if (event.key === 'Tab') {
                trapModalTab(dialog, event);
            }
        });

        var autoOpen = modal.getAttribute('data-auto-open');
        if (autoOpen) {
            open(autoOpen, null);
        }
    }

    var hasServerToast = initServerToasts();
    onReady(renderIcons);
    onReady(initScrollReveal);
    onReady(initTheme);
    onReady(initSmartHeader);
    onReady(initBackToTop);
    onReady(initInfoTocScrollSpy);
    onReady(initAutoHideAlerts);
    onReady(initValidationHighlight);
    onReady(initValidationSummaryIcons);
    onReady(initCustomSelects);
    onReady(initAuthModal);
    onReady(initLogoutConfirm);
    onReady(initConfirmLinks);
    onReady(function () {
        initAreaTransitionToast(hasServerToast);
    });
    initPasswordToggles();
    initEnterSubmit();
    initClearErrorsOnInput();
    initSubmitOnce();

    window.BRIK = {
        onReady: onReady,
        prefersReducedMotion: prefersReducedMotion,
        renderIcons: renderIcons,
        initSelects: initCustomSelects,
        focusElement: focusElement,
        trapModalTab: trapModalTab,
        setModalInert: setModalInert,
        confirm: openConfirm,
        triggerAction: triggerAction,
        toast: toast,
        dismissToasts: dismissToasts
    };
})(window, document);
