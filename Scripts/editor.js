// @ts-nocheck
// CodeMirror 5 glue for Controls/CodeEditor.ascx (F-14). Every setting comes from data-* on the host element
// (no inline script, CSP friendly):
//   data-brik-editor       marks the host
//   data-language          initial language: CSharp | Python | Cpp (values of BRIK.Domain.Enums.Language)
//   data-readonly          "true" for read-only views
//   data-target            ClientID of the HiddenField that posts the code
//   data-language-select   ClientID of the language dropdown
//   data-templates         JSON { "CSharp": "...", "Python": "...", "Cpp": "..." } (HTML-encoded attribute)
// Switching language replaces the code with the starter code of the new language, after a confirm() when the
// user has edited the code (GĐ-30).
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

    // Lookups are scoped to the control's own root so several editors can share a page (T28).
    function findInRoot(host, selector) {
        var root = host.closest('[data-brik-editor-root]');
        return root ? root.querySelector(selector) : null;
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

        var isDark = document.documentElement.getAttribute('data-bs-theme') === 'dark';

        var cm = window.CodeMirror.fromTextArea(textarea, {
            mode: MODES[currentLang] || 'text/plain',
            theme: isDark ? 'monokai' : 'default',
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
            }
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
            var dark = document.documentElement.getAttribute('data-bs-theme') === 'dark';
            cm.setOption('theme', dark ? 'monokai' : 'default');
        });
        observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-bs-theme'] });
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
