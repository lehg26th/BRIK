// @ts-nocheck
(function (window, document) {
    'use strict';

    var MODES = {
        csharp: 'text/x-csharp',
        cpp: 'text/x-c++src',
        python: 'python'
    };

    function initEditor(host) {
        if (!host || host.brikEditor) return;

        var textarea = host.querySelector('textarea');
        var targetId = host.getAttribute('data-target');
        var hiddenInput = targetId ? document.getElementById(targetId) : null;
        var initialLang = host.getAttribute('data-language') || 'csharp';
        var isReadOnly = host.getAttribute('data-readonly') === 'true';

        var initialTemplateCode = textarea ? textarea.value : '';

        var isDark = document.documentElement.getAttribute('data-bs-theme') === 'dark';
        var theme = isDark ? 'dracula' : 'default';

        var cm = window.CodeMirror.fromTextArea(textarea, {
            mode: MODES[initialLang] || 'text/x-csharp',
            theme: theme,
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
        host.brikDirty = false;
        window.brikDetailEditor = cm;

        cm.on('change', function () {
            host.brikDirty = true;
            if (hiddenInput) {
                hiddenInput.value = cm.getValue();
            }
        });

        // Xử lý hiển thị dòng và cột con trỏ
        var statusEl = document.getElementById('editorStatus');
        if (statusEl) {
            cm.on('cursorActivity', function (instance) {
                var cursor = instance.getCursor();
                statusEl.innerText = 'Dòng ' + (cursor.line + 1) + ', Cột ' + (cursor.ch + 1);
            });
        }

        // Xử lý nút khôi phục mã nguồn ban đầu
        var btnReset = document.getElementById('btnResetCode');
        if (btnReset) {
            btnReset.addEventListener('click', function () {
                if (window.confirm('Bạn có chắc muốn khôi phục lại mã nguồn mẫu ban đầu không?')) {
                    cm.setValue(initialTemplateCode);
                    if (hiddenInput) {
                        hiddenInput.value = initialTemplateCode;
                    }
                }
            });
        }

        // Đồng bộ khi submit form
        var form = host.closest('form');
        if (form) {
            form.addEventListener('submit', function () {
                if (hiddenInput) {
                    hiddenInput.value = cm.getValue();
                }
            }, true);
        }

        // Hook vào __doPostBack của Web Forms để giữ code khi postback
        if (window.__doPostBack && !window.__brikEditorPatched) {
            window.__brikEditorPatched = true;
            var originalPostBack = window.__doPostBack;
            window.__doPostBack = function (eventTarget, eventArgument) {
                document.querySelectorAll('[data-brik-editor]').forEach(function (el) {
                    var target = el.getAttribute('data-target');
                    var hf = target ? document.getElementById(target) : null;
                    if (hf && el.brikEditor) {
                        hf.value = el.brikEditor.getValue();
                    }
                });
                return originalPostBack(eventTarget, eventArgument);
            };
        }

        // Tự động cập nhật theme sáng/tối
        var observer = new MutationObserver(function () {
            var dark = document.documentElement.getAttribute('data-bs-theme') === 'dark';
            cm.setOption('theme', dark ? 'dracula' : 'default');
        });
        observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-bs-theme'] });
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('[data-brik-editor]').forEach(initEditor);
    });

    window.BRIK_EDITOR = {
        init: initEditor,
        setMode: function (host, lang) {
            if (host && host.brikEditor) {
                host.brikEditor.setOption('mode', MODES[lang] || 'text/plain');
            }
        }
    };
})(window, document);
