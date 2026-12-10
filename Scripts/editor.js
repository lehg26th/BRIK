// @ts-nocheck
// CodeMirror 5 glue for Controls/CodeEditor.ascx. Every setting comes from data-* on the host element
// (no inline script, CSP friendly):
//   data-brik-editor       marks the host
//   data-language          initial language: CSharp | Python | Cpp (values of BRIK.Domain.Enums.Language)
//   data-readonly          "true" for read-only views
//   data-target            ClientID of the HiddenField that posts the code
//   data-language-select   ClientID of the language dropdown
//   data-templates         JSON { "CSharp": "...", "Python": "...", "Cpp": "..." } (HTML-encoded attribute)
// Switching language replaces the code with the starter code of the new language, after a confirm() when the
// user has edited the code.
(function (window, document) {
    'use strict';

    var MODES = {
        CSharp: 'text/x-csharp',
        Python: 'python',
        Cpp: 'text/x-c++src'
    };

    var CONFIRM_SWITCH = 'Đổi ngôn ngữ sẽ thay code đang soạn bằng hàm mẫu của ngôn ngữ mới. Tiếp tục?';
    var CONFIRM_RESET = 'Khôi phục hàm mẫu của ngôn ngữ đang chọn? Code đang soạn sẽ bị thay thế.';

    function parseTemplates(raw) {
        if (!raw) return {};
        try {
            var parsed = JSON.parse(raw);
            if (!parsed || typeof parsed !== 'object') return {};
            // CodeMirror returns "\n" line breaks: normalize so the dirty check compares like with like.
            Object.keys(parsed).forEach(function (key) {
                if (typeof parsed[key] === 'string') parsed[key] = parsed[key].replace(/\r\n?/g, '\n');
            });
            return parsed;
        } catch (e) {
            return {};
        }
    }

    function hasTemplate(templates, lang) {
        return Object.prototype.hasOwnProperty.call(templates, lang) && typeof templates[lang] === 'string';
    }

    // Lookups are scoped to the control's own root so several editors can share a page.
    function findInRoot(host, selector) {
        var root = host.closest('[data-brik-editor-root]');
        return root ? root.querySelector(selector) : null;
    }

    function stripTrailingComment(text, isPython) {
        var inSingle = false;
        var inDouble = false;
        for (var i = 0; i < text.length; i++) {
            var ch = text.charAt(i);
            if ((inSingle || inDouble) && ch === '\\') {
                i++;
                continue;
            }
            if (!inDouble && ch === '\'') {
                inSingle = !inSingle;
            } else if (!inSingle && ch === '"') {
                inDouble = !inDouble;
            } else if (!inSingle && !inDouble) {
                if (isPython && ch === '#') {
                    return text.slice(0, i);
                }
                if (!isPython && ch === '/' && text.charAt(i + 1) === '/') {
                    return text.slice(0, i);
                }
            }
        }
        return isPython ? text : text.replace(/\/\*[\s\S]*?\*\/\s*$/, '');
    }

    function attachIndentGuides(cm) {
        var linePreMap = typeof window.WeakMap === 'function' ? new window.WeakMap() : null;
        var cachedLines = [];
        var activeRange = { level: -1, from: -1, to: -1 };
        var linesDirty = true;
        var activeDirty = true;

        function isPythonMode() {
            return cm.getOption('mode') === 'python';
        }

        function measureLeadingCols(text, tabSize) {
            var cols = 0;
            var firstNonWs = -1;
            for (var i = 0; i < text.length; i++) {
                var code = text.charCodeAt(i);
                if (code === 32) {
                    cols += 1;
                } else if (code === 9) {
                    cols += tabSize - (cols % tabSize);
                } else {
                    firstNonWs = i;
                    break;
                }
            }
            return { cols: cols, firstNonWs: firstNonWs };
        }

        function recomputeLines() {
            var count = cm.lineCount();
            var tabSize = cm.getOption('tabSize') || 4;
            var indentUnit = cm.getOption('indentUnit') || 4;
            var isPy = isPythonMode();
            var info = new Array(count);

            for (var i = 0; i < count; i++) {
                var text = cm.getLine(i) || '';
                var lead = measureLeadingCols(text, tabSize);
                var rawLevel = Math.floor(lead.cols / indentUnit);

                if (lead.firstNonWs === -1) {
                    info[i] = {
                        isEmpty: true,
                        level: rawLevel,
                        firstNonWs: -1,
                        opens: false,
                        closes: false,
                        guideCount: 0
                    };
                    continue;
                }

                var firstChar = text.charAt(lead.firstNonWs);
                var stripped = stripTrailingComment(text, isPy).replace(/\s+$/, '');
                var lastChar = stripped ? stripped.charAt(stripped.length - 1) : '';
                var opens = isPy
                    ? lastChar === ':'
                    : (lastChar === '{' || lastChar === '(' || lastChar === '[');
                var closes = !isPy && (firstChar === '}' || firstChar === ')' || firstChar === ']');

                info[i] = {
                    isEmpty: false,
                    level: rawLevel,
                    firstNonWs: lead.firstNonWs,
                    opens: opens,
                    closes: closes,
                    guideCount: rawLevel
                };
            }

            // Propagate guides cleanly across blank lines inside blocks.
            for (var j = 0; j < count; j++) {
                if (!info[j].isEmpty) continue;

                var prevEff = 0;
                for (var p = j - 1; p >= 0; p--) {
                    if (!info[p].isEmpty) {
                        prevEff = info[p].opens ? info[p].level + 1 : info[p].level;
                        break;
                    }
                }

                var nextEff = 0;
                for (var n = j + 1; n < count; n++) {
                    if (!info[n].isEmpty) {
                        nextEff = info[n].closes ? info[n].level + 1 : info[n].level;
                        break;
                    }
                }

                var between = Math.min(prevEff, nextEff);
                var typed = Math.min(prevEff, info[j].level);
                info[j].guideCount = Math.max(between, typed);
            }

            cachedLines = info;
            linesDirty = false;
        }

        function recomputeActive() {
            var count = cachedLines.length;
            var cursor = cm.getCursor('head');
            var lineNo = cursor ? cursor.line : 0;
            if (lineNo < 0 || lineNo >= count) {
                activeRange = { level: -1, from: -1, to: -1 };
                activeDirty = false;
                return;
            }

            var cur = cachedLines[lineNo];
            var targetLevel = 0;
            var seedLine = lineNo;

            if (!cur.isEmpty && cur.opens && cur.closes) {
                if (cursor.ch <= cur.firstNonWs + 1 && lineNo - 1 >= 0 && cachedLines[lineNo - 1].guideCount > cur.level) {
                    targetLevel = cur.level + 1;
                    seedLine = lineNo - 1;
                } else if (lineNo + 1 < count && cachedLines[lineNo + 1].guideCount > cur.level) {
                    targetLevel = cur.level + 1;
                    seedLine = lineNo + 1;
                } else {
                    targetLevel = cur.guideCount;
                }
            } else if (!cur.isEmpty && cur.opens && lineNo + 1 < count && cachedLines[lineNo + 1].guideCount > cur.level) {
                targetLevel = cur.level + 1;
                seedLine = lineNo + 1;
            } else if (!cur.isEmpty && cur.closes && lineNo - 1 >= 0 && cachedLines[lineNo - 1].guideCount > cur.level) {
                targetLevel = cur.level + 1;
                seedLine = lineNo - 1;
            } else {
                targetLevel = cur.guideCount;
            }

            if (targetLevel < 1) {
                activeRange = { level: -1, from: -1, to: -1 };
                activeDirty = false;
                return;
            }

            var from = seedLine;
            while (from > 0 && cachedLines[from - 1].guideCount >= targetLevel) {
                from--;
            }

            var to = seedLine;
            while (to + 1 < count && cachedLines[to + 1].guideCount >= targetLevel) {
                to++;
            }

            activeRange = { level: targetLevel - 1, from: from, to: to };
            activeDirty = false;
        }

        function ensureState() {
            if (linesDirty) recomputeLines();
            if (activeDirty) recomputeActive();
        }

        function paintElement(el, lineNo) {
            var entry = cachedLines[lineNo];
            var guideCount = entry ? Math.min(entry.guideCount, 32) : 0;
            if (guideCount <= 0) {
                if (el.style.backgroundImage) {
                    el.style.backgroundImage = '';
                    el.style.backgroundSize = '';
                    el.style.backgroundPosition = '';
                    el.style.backgroundRepeat = '';
                }
                return;
            }

            var indentUnit = cm.getOption('indentUnit') || 4;
            var activeIdx = (lineNo >= activeRange.from && lineNo <= activeRange.to)
                ? activeRange.level
                : -1;

            var imgs = [];
            var sizes = [];
            var positions = [];
            for (var k = 0; k < guideCount; k++) {
                var color = k === activeIdx
                    ? 'var(--brik-indent-guide-active, rgba(17, 24, 39, 0.28))'
                    : 'var(--brik-indent-guide, rgba(17, 24, 39, 0.10))';
                imgs.push('linear-gradient(' + color + ', ' + color + ')');
                sizes.push('1px 100%');
                positions.push((k === 0 ? '4px' : 'calc(4px + ' + (k * indentUnit) + 'ch)') + ' 0');
            }

            el.style.backgroundImage = imgs.join(', ');
            el.style.backgroundSize = sizes.join(', ');
            el.style.backgroundPosition = positions.join(', ');
            el.style.backgroundRepeat = 'no-repeat';
        }

        function refreshRange(fromLine, toLine) {
            if (!linePreMap) return;
            var vp = cm.getViewport();
            var start = Math.max(vp.from, fromLine);
            var end = Math.min(vp.to - 1, toLine);
            for (var i = start; i <= end; i++) {
                var handle = cm.getLineHandle(i);
                var el = handle ? linePreMap.get(handle) : null;
                if (el && el.parentNode) {
                    paintElement(el, i);
                }
            }
        }

        cm.on('renderLine', function (instance, lineHandle, el) {
            ensureState();
            if (linePreMap) linePreMap.set(lineHandle, el);
            var lineNo = instance.getLineNumber(lineHandle);
            if (typeof lineNo === 'number') {
                paintElement(el, lineNo);
            }
        });

        cm.on('change', function () {
            linesDirty = true;
            activeDirty = true;
        });

        cm.on('changes', function () {
            ensureState();
            refreshRange(0, cm.lineCount() - 1);
        });

        cm.on('cursorActivity', function () {
            var prev = activeRange;
            activeDirty = true;
            ensureState();
            if (prev.level === activeRange.level && prev.from === activeRange.from && prev.to === activeRange.to) {
                return;
            }
            if (prev.from !== -1) refreshRange(prev.from, prev.to);
            if (activeRange.from !== -1) refreshRange(activeRange.from, activeRange.to);
        });

        cm.on('optionChange', function (_instance, option) {
            if (option === 'mode' || option === 'indentUnit' || option === 'tabSize') {
                linesDirty = true;
                activeDirty = true;
                ensureState();
                refreshRange(0, cm.lineCount() - 1);
            }
        });
    }

    function initEditor(host) {
        if (!host || host.brikEditor || !window.CodeMirror) return;

        var textarea = host.querySelector('textarea');
        if (!textarea) return;

        var targetId = host.getAttribute('data-target');
        var hiddenInput = targetId ? document.getElementById(targetId) : null;
        var selectId = host.getAttribute('data-language-select');
        var languageSelect = selectId ? document.getElementById(selectId) : null;
        var isReadOnly = host.getAttribute('data-readonly') === 'true';
        var templates = parseTemplates(host.getAttribute('data-templates'));
        var notice = findInRoot(host, '[data-editor-notice]');
        var currentLang = host.getAttribute('data-language') || 'CSharp';

        var darkTheme = host.getAttribute('data-dark-theme') || 'monokai';
        var isDark = document.documentElement.getAttribute('data-theme') === 'dark'
            || document.documentElement.getAttribute('data-bs-theme') === 'dark';

        var cm = window.CodeMirror.fromTextArea(textarea, {
            mode: MODES[currentLang] || 'text/plain',
            theme: isDark ? darkTheme : 'default',
            lineNumbers: true,
            indentUnit: 4,
            tabSize: 4,
            indentWithTabs: false,
            readOnly: isReadOnly,
            lineWrapping: false,
            extraKeys: {
                'Tab': function (instance) {
                    instance.replaceSelection('    ');
                }
            },
            finishInit: attachIndentGuides
        });

        host.brikEditor = cm;

        // Dirty = the code differs from the starter code of the current language.
        function isDirty() {
            var template = hasTemplate(templates, currentLang) ? templates[currentLang] : '';
            return cm.getValue() !== template;
        }

        function syncHidden() {
            if (hiddenInput) hiddenInput.value = cm.getValue();
        }

        function showNotice(lang) {
            if (notice) notice.hidden = isReadOnly || hasTemplate(templates, lang);
        }

        function loadTemplate(lang) {
            cm.setOption('mode', MODES[lang] || 'text/plain');
            cm.setValue(hasTemplate(templates, lang) ? templates[lang] : '');
            cm.clearHistory();
            syncHidden();
            showNotice(lang);
        }

        cm.on('change', syncHidden);
        syncHidden();

        var statusEl = findInRoot(host, '[data-editor-status]');
        if (statusEl) {
            cm.on('cursorActivity', function (instance) {
                var cursor = instance.getCursor();
                statusEl.textContent = 'Dòng ' + (cursor.line + 1) + ', Cột ' + (cursor.ch + 1);
            });
        }

        function applyLanguage(nextLang) {
            currentLang = nextLang;
            host.setAttribute('data-language', nextLang);
            loadTemplate(nextLang);
        }

        function askConfirm(options, onConfirm) {
            if (window.BRIK && typeof window.BRIK.confirm === 'function') {
                window.BRIK.confirm({
                    title: options.title,
                    message: options.message,
                    confirmText: options.confirmText,
                    icon: options.icon,
                    tone: 'danger',
                    returnFocus: options.returnFocus,
                    onConfirm: onConfirm
                });
                return;
            }
            if (window.confirm(options.message)) {
                onConfirm();
            }
        }

        if (languageSelect && !isReadOnly) {
            var suppressingLangChange = false;

            function setLanguageSelectValue(lang) {
                suppressingLangChange = true;
                languageSelect.value = lang;
                var ev;
                if (typeof window.Event === 'function') {
                    ev = new window.Event('change', { bubbles: true });
                } else {
                    ev = document.createEvent('HTMLEvents');
                    ev.initEvent('change', true, false);
                }
                languageSelect.dispatchEvent(ev);
                suppressingLangChange = false;
            }

            function languageFocusTarget() {
                var wrap = languageSelect.closest ? languageSelect.closest('.brik-select') : null;
                return (wrap && wrap.querySelector('.brik-select__trigger')) || languageSelect;
            }

            languageSelect.addEventListener('change', function () {
                if (suppressingLangChange) return;
                var nextLang = languageSelect.value;
                if (nextLang === currentLang) return;

                if (!isDirty()) {
                    applyLanguage(nextLang);
                    return;
                }

                // Revert UI immediately while waiting for confirmation; commit only if accepted.
                setLanguageSelectValue(currentLang);
                askConfirm(
                    {
                        title: 'Đổi ngôn ngữ?',
                        message: CONFIRM_SWITCH,
                        confirmText: 'Đổi ngôn ngữ',
                        icon: 'code-2',
                        returnFocus: languageFocusTarget()
                    },
                    function () {
                        setLanguageSelectValue(nextLang);
                        applyLanguage(nextLang);
                        cm.focus();
                    }
                );
            });
        }

        var copyButton = findInRoot(host, '[data-editor-copy]');
        if (copyButton) {
            var copyTimer = null;
            function markCopied() {
                copyButton.classList.add('is-copied');
                copyButton.setAttribute('title', 'Đã sao chép mã nguồn');
                if (copyTimer) window.clearTimeout(copyTimer);
                copyTimer = window.setTimeout(function () {
                    copyButton.classList.remove('is-copied');
                    copyButton.setAttribute('title', 'Sao chép mã nguồn');
                }, 1800);
            }

            function copyFallback(text) {
                var area = document.createElement('textarea');
                area.value = text;
                area.setAttribute('readonly', '');
                area.style.position = 'fixed';
                area.style.opacity = '0';
                document.body.appendChild(area);
                area.select();
                var ok = false;
                try {
                    ok = document.execCommand('copy');
                } finally {
                    document.body.removeChild(area);
                }
                return ok;
            }

            copyButton.addEventListener('click', function () {
                var code = cm.getValue();
                if (navigator.clipboard && typeof navigator.clipboard.writeText === 'function') {
                    navigator.clipboard.writeText(code).then(markCopied, function () {
                        if (copyFallback(code)) markCopied();
                    });
                } else if (copyFallback(code)) {
                    markCopied();
                }
            });
        }

        var resetButton = findInRoot(host, '[data-editor-reset]');
        if (resetButton && !isReadOnly) {
            resetButton.addEventListener('click', function () {
                if (!isDirty()) {
                    loadTemplate(currentLang);
                    return;
                }
                askConfirm(
                    {
                        title: 'Khôi phục hàm mẫu?',
                        message: CONFIRM_RESET,
                        confirmText: 'Khôi phục',
                        icon: 'rotate-ccw',
                        returnFocus: resetButton
                    },
                    function () {
                        loadTemplate(currentLang);
                        cm.focus();
                    }
                );
            });
        }

        // Copy the code into the HiddenField before any submit / __doPostBack.
        var form = host.closest('form');
        if (form) {
            form.addEventListener('submit', syncHidden, true);
        }

        if (window.__doPostBack && !window.__brikEditorPatched) {
            window.__brikEditorPatched = true;
            var originalPostBack = window.__doPostBack;
            window.__doPostBack = function (eventTarget, eventArgument) {
                document.querySelectorAll('[data-brik-editor]').forEach(function (el) {
                    var target = el.getAttribute('data-target');
                    var hf = target ? document.getElementById(target) : null;
                    if (hf && el.brikEditor) hf.value = el.brikEditor.getValue();
                });
                return originalPostBack(eventTarget, eventArgument);
            };
        }

        // Follow the light/dark theme switch.
        var observer = new MutationObserver(function () {
            var dark = document.documentElement.getAttribute('data-theme') === 'dark'
                || document.documentElement.getAttribute('data-bs-theme') === 'dark';
            var nextDark = host.getAttribute('data-dark-theme') || 'monokai';
            cm.setOption('theme', dark ? nextDark : 'default');
        });
        observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme', 'data-bs-theme'] });
    }

    function initAll() {
        document.querySelectorAll('[data-brik-editor]').forEach(initEditor);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initAll);
    } else {
        initAll();
    }

    window.BRIK_EDITOR = { init: initEditor };
})(window, document);
