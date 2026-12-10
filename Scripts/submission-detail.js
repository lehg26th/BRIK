(function (window, document) {
    'use strict';

    function getCodeMirrorMode(lang) {
        var normalized = (lang || '').trim().toLowerCase();
        if (normalized === 'python' || normalized === 'python 3' || normalized === 'py') return 'python';
        if (normalized === 'cpp' || normalized === 'c++') return 'text/x-c++src';
        if (normalized === 'csharp' || normalized === 'c#') return 'text/x-csharp';
        return 'python';
    }

    function renderHighlightedCode(codeEl, text, modeSpec) {
        if (!window.CodeMirror || !window.CodeMirror.getMode || !window.CodeMirror.StringStream) {
            return;
        }

        var mode = window.CodeMirror.getMode({ indentUnit: 4, tabSize: 4 }, modeSpec);
        var state = window.CodeMirror.startState ? window.CodeMirror.startState(mode) : (mode.startState ? mode.startState() : null);
        var lines = text.split(/\r?\n/);
        var frag = document.createDocumentFragment();

        for (var i = 0; i < lines.length; i++) {
            var line = lines[i];
            if (line === '') {
                if (mode.blankLine && state) {
                    mode.blankLine(state);
                }
            } else {
                var stream = new window.CodeMirror.StringStream(line, 4);
                while (!stream.eol()) {
                    var style = mode.token(stream, state);
                    if (stream.pos === stream.start) {
                        frag.appendChild(document.createTextNode(stream.next() || ''));
                    } else {
                        var tokenText = stream.current();
                        if (style) {
                            var span = document.createElement('span');
                            span.className = style.trim().split(/\s+/).map(function (s) { return 'cm-' + s; }).join(' ');
                            span.textContent = tokenText;
                            frag.appendChild(span);
                        } else {
                            frag.appendChild(document.createTextNode(tokenText));
                        }
                    }
                    stream.start = stream.pos;
                }
            }

            if (i < lines.length - 1) {
                frag.appendChild(document.createTextNode('\n'));
            }
        }

        codeEl.textContent = '';
        codeEl.appendChild(frag);
    }

    function setupCodeViewer() {
        var codeEl = document.getElementById('codeSnippet');
        var gutterEl = document.getElementById('codeGutter');
        var badgeEl = document.getElementById('lineCountBadge');
        var langEl = document.getElementById('metaLanguage');
        if (!codeEl || !gutterEl) return;

        var rawText = codeEl.textContent || '';
        var lines = rawText.split(/\r?\n/);
        if (lines.length > 0 && lines[lines.length - 1] === '') {
            lines.pop();
        }
        var lineCount = Math.max(1, lines.length);

        if (badgeEl) {
            badgeEl.textContent = lineCount + ' dòng';
        }

        var gutterFrag = document.createDocumentFragment();
        for (var i = 1; i <= lineCount; i++) {
            var numEl = document.createElement('span');
            numEl.className = 'gutter-num';
            numEl.textContent = String(i);
            gutterFrag.appendChild(numEl);
        }
        gutterEl.textContent = '';
        gutterEl.appendChild(gutterFrag);

        codeEl.setAttribute('data-raw-code', rawText);
        var langValue = langEl ? (langEl.getAttribute('data-lang') || langEl.textContent) : '';
        renderHighlightedCode(codeEl, rawText, getCodeMirrorMode(langValue));
    }

    function copyTextFallback(text) {
        var area = document.createElement('textarea');
        area.value = text;
        area.setAttribute('readonly', '');
        area.style.position = 'fixed';
        area.style.opacity = '0';
        document.body.appendChild(area);
        area.select();
        var copied = false;
        try {
            copied = document.execCommand('copy');
        } finally {
            document.body.removeChild(area);
        }
        return copied;
    }

    function setupCopyButton() {
        var btn = document.getElementById('btnCopyCode');
        var codeEl = document.getElementById('codeSnippet');
        if (!btn || !codeEl) return;

        var resetTimer = null;
        function markCopied() {
            btn.classList.add('btn-copied');
            btn.setAttribute('title', 'Đã sao chép mã nguồn');
            btn.setAttribute('aria-label', 'Đã sao chép mã nguồn');
            if (resetTimer) window.clearTimeout(resetTimer);
            resetTimer = window.setTimeout(function () {
                btn.classList.remove('btn-copied');
                btn.setAttribute('title', 'Sao chép mã nguồn');
                btn.setAttribute('aria-label', 'Sao chép mã nguồn');
            }, 1800);
        }

        btn.addEventListener('click', function () {
            var text = codeEl.getAttribute('data-raw-code');
            if (text === null) {
                text = codeEl.textContent || '';
            }

            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(text).then(markCopied, function () {
                    if (copyTextFallback(text)) markCopied();
                });
            } else if (copyTextFallback(text)) {
                markCopied();
            }
        });
    }

    function bindUpdatePanelIcons() {
        if (!window.Sys || !window.Sys.WebForms || !window.Sys.WebForms.PageRequestManager) {
            return;
        }
        window.Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
            if (window.BRIK && window.BRIK.renderIcons) {
                window.BRIK.renderIcons();
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        setupCodeViewer();
        setupCopyButton();
        bindUpdatePanelIcons();
    });
})(window, document);
