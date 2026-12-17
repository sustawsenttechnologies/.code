// .code 18 — Monaco Editor host (runs inside WebView2).
// Host -> page: window.code18.*  (called through ExecuteScriptAsync)
// Page -> host: chrome.webview.postMessage({ type, ... })
(function () {
    'use strict';

    const MONACO_VERSION = '0.52.2';
    const params = new URLSearchParams(location.search);
    const useCdn = params.get('cdn') === '1';
    // ?diff=1: a read-only side-by-side comparison (Local History) instead of the editor.
    const diffMode = params.get('diff') === '1';
    const base = useCdn ? `https://cdn.jsdelivr.net/npm/monaco-editor@${MONACO_VERSION}/min` : './monaco';
    const host = window.chrome && window.chrome.webview;
    const post = (msg) => host && host.postMessage(msg);

    let editor = null;
    let diffEditor = null;
    let savedVersion = 0;
    let lastDirty = false;
    const pending = [];

    window.code18 = {
        setText(text, language) {
            if (!editor) { pending.push(() => window.code18.setText(text, language)); return; }
            const model = editor.getModel();
            if (language) monaco.editor.setModelLanguage(model, language);
            model.setValue(text);
            model.setEOL(monaco.editor.EndOfLineSequence.LF);
            savedVersion = model.getAlternativeVersionId();
            reportDirty();
            editor.setScrollTop(0);
        },
        getText() { return editor ? editor.getModel().getValue() : ''; },
        // Replaces the whole text as one edit, so Ctrl+Z brings the previous text back (Local History > Restore).
        replaceAll(text) {
            if (!editor) return;
            const model = editor.getModel();
            editor.pushUndoStop();
            editor.executeEdits('code18', [{ range: model.getFullModelRange(), text }]);
            editor.pushUndoStop();
        },
        // Diff mode: original (left) and modified (right) text.
        setDiff(original, modified, language) {
            if (!diffEditor) { pending.push(() => window.code18.setDiff(original, modified, language)); return; }
            const old = diffEditor.getModel();
            diffEditor.setModel({
                original: monaco.editor.createModel(original, language || 'plaintext'),
                modified: monaco.editor.createModel(modified, language || 'plaintext'),
            });
            if (old) { old.original.dispose(); old.modified.dispose(); }
        },
        setDiffOptions(o) {
            if (!diffEditor) { pending.push(() => window.code18.setDiffOptions(o)); return; }
            diffEditor.updateOptions({
                renderSideBySide: !!o.sideBySide,
                hideUnchangedRegions: { enabled: !!o.onlyChanges, contextLineCount: 3, minimumLineCount: 3, revealLineCount: 20 },
            });
        },
        goToDiff(next) { if (diffEditor) { diffEditor.goToDiff(next ? 'next' : 'previous'); } },
        getSelection() { return editor ? editor.getModel().getValueInRange(editor.getSelection()) : ''; },
        markSaved() { if (editor) { savedVersion = editor.getModel().getAlternativeVersionId(); reportDirty(); } },
        setLanguage(language) { if (editor) monaco.editor.setModelLanguage(editor.getModel(), language); },
        setTheme(theme) {
            document.body.classList.toggle('light', theme === 'light');
            if (editor) monaco.editor.setTheme(theme === 'light' ? 'code18-light' : 'code18-dark');
            else pending.push(() => window.code18.setTheme(theme));
        },
        setReadOnly(value) { if (editor) editor.updateOptions({ readOnly: !!value }); },
        revealLine(line, column) {
            if (!editor) { pending.push(() => window.code18.revealLine(line, column)); return; }
            editor.revealLineInCenter(line);
            editor.setPosition({ lineNumber: line, column: column || 1 });
            editor.focus();
        },
        action(id) {
            if (!editor) return;
            editor.focus();
            if (id === 'undo') editor.trigger('code18', 'undo', null);
            else if (id === 'redo') editor.trigger('code18', 'redo', null);
            else { const a = editor.getAction(id); if (a) a.run(); }
        },
        // Cut and copy from the menus: the selection, or the whole line when nothing is selected (as Ctrl+C does).
        takeSelection(cut) {
            if (!editor) return '';
            const model = editor.getModel();
            let range = editor.getSelection();
            let text;
            if (range.isEmpty()) {
                const line = range.startLineNumber, last = model.getLineCount();
                text = model.getLineContent(line) + model.getEOL();
                range = line < last
                    ? new monaco.Range(line, 1, line + 1, 1)
                    : new monaco.Range(line, 1, line, model.getLineMaxColumn(line));
            } else text = model.getValueInRange(range);
            if (cut) { editor.executeEdits('code18', [{ range, text: '' }]); editor.pushUndoStop(); }
            editor.focus();
            return text;
        },
        paste(text) {
            if (!editor) return;
            editor.focus();
            editor.trigger('keyboard', 'paste', { text });
        },
        focus() { if (editor) editor.focus(); },
        // A click outside the editor (in the window around it) closes the editor's context menu and hovers.
        dismiss() { window.dispatchEvent(new Event('blur')); },
        setFontSize(size) { if (editor) editor.updateOptions({ fontSize: size }); },
        // View options from the IDE: word wrap, minimap and font size (zoom).
        setOptions(o) {
            if (!editor) { pending.push(() => window.code18.setOptions(o)); return; }
            editor.updateOptions({
                wordWrap: o.wordWrap ? 'on' : 'off',
                minimap: { enabled: !!o.minimap, renderCharacters: false },
                fontSize: o.fontSize || 14,
            });
        },
    };

    function reportDirty() {
        const dirty = editor.getModel().getAlternativeVersionId() !== savedVersion;
        if (dirty !== lastDirty) { lastDirty = dirty; post({ type: 'dirty', value: dirty }); }
    }

    // Workers must be same-origin; when Monaco comes from the CDN wrap them in a data: URL.
    window.MonacoEnvironment = {
        getWorkerUrl: function () {
            if (!useCdn) return `${base}/vs/base/worker/workerMain.js`;
            const src = `self.MonacoEnvironment={baseUrl:'${base}/'};importScripts('${base}/vs/base/worker/workerMain.js');`;
            return 'data:text/javascript;charset=utf-8,' + encodeURIComponent(src);
        }
    };

    const loader = document.createElement('script');
    loader.src = `${base}/vs/loader.js`;
    loader.onerror = () => {
        document.getElementById('loading').textContent =
            'Monaco Editor could not be loaded. Run tools\\fetch-monaco.ps1 (offline copy) or check the internet connection.';
        post({ type: 'error', message: 'monaco-load-failed' });
    };
    loader.onload = () => {
        require.config({ paths: { vs: `${base}/vs` } });
        require(['vs/editor/editor.main'], init);
    };
    document.head.appendChild(loader);

    function init() {
        defineThemes();
        registerPython();
        if (diffMode) { initDiff(); return; }

        editor = monaco.editor.create(document.getElementById('editor'), {
            value: '',
            language: 'plaintext',
            theme: document.body.classList.contains('light') ? 'code18-light' : 'code18-dark',
            automaticLayout: true,
            fontFamily: "'Cascadia Mono', Consolas, 'Courier New', monospace",
            fontSize: 14,
            fontLigatures: false,
            minimap: { enabled: true, renderCharacters: false },
            smoothScrolling: true,
            cursorBlinking: 'smooth',
            cursorSmoothCaretAnimation: 'on',
            renderWhitespace: 'selection',
            bracketPairColorization: { enabled: true },
            guides: { bracketPairs: true, indentation: true },
            tabSize: 4,
            insertSpaces: true,
            detectIndentation: true,
            wordBasedSuggestions: 'currentDocument',
            quickSuggestions: { other: true, comments: false, strings: false },
            suggestOnTriggerCharacters: true,
            scrollBeyondLastLine: false,
            mouseWheelZoom: true,
            fixedOverflowWidgets: true,
            stickyScroll: { enabled: true },
            linkedEditing: true,
            folding: true,
            showFoldingControls: 'mouseover',
            // The right-click menu is the one of .code 18 (glass, in the display language); see 'contextmenu' below.
            contextmenu: false,
        });

        const K = monaco.KeyCode, M = monaco.KeyMod;
        const command = (name) => () => post({ type: 'command', name });
        editor.addCommand(K.F5, command('run'));
        editor.addCommand(K.F6, command('build'));
        editor.addCommand(M.CtrlCmd | M.Shift | K.KeyB, command('build'));
        editor.addCommand(M.Shift | K.F5, command('stop'));
        editor.addCommand(M.CtrlCmd | K.KeyS, command('save'));
        editor.addCommand(M.CtrlCmd | M.Shift | K.KeyS, command('saveAll'));
        editor.addCommand(M.CtrlCmd | K.KeyN, command('new'));
        editor.addCommand(M.CtrlCmd | M.Shift | K.KeyN, command('newProject'));
        editor.addCommand(M.CtrlCmd | K.F1, command('instructions'));
        editor.addCommand(M.CtrlCmd | K.KeyO, command('open'));
        editor.addCommand(M.CtrlCmd | M.Shift | K.KeyO, command('openFolder'));
        editor.addCommand(M.CtrlCmd | K.KeyW, command('close'));
        editor.addCommand(M.CtrlCmd | K.F4, command('close'));
        editor.addCommand(M.CtrlCmd | K.KeyQ, command('quickLaunch'));
        editor.addCommand(M.CtrlCmd | M.Shift | K.KeyF, command('findInFiles'));
        editor.addCommand(M.Alt | K.KeyZ, command('wordWrap'));
        editor.addCommand(M.CtrlCmd | K.Equal, command('zoomIn'));
        editor.addCommand(M.CtrlCmd | K.NumpadAdd, command('zoomIn'));
        editor.addCommand(M.CtrlCmd | K.Minus, command('zoomOut'));
        editor.addCommand(M.CtrlCmd | K.NumpadSubtract, command('zoomOut'));
        editor.addCommand(M.CtrlCmd | K.Digit0, command('zoomReset'));
        editor.onDidChangeModelContent(reportDirty);
        editor.onDidChangeCursorPosition((e) => post({ type: 'cursor', line: e.position.lineNumber, column: e.position.column }));
        editor.onDidFocusEditorText(() => post({ type: 'focus' }));
        editor.onContextMenu((e) => {
            const pos = e.target && e.target.position;
            const sel = editor.getSelection();
            if (pos && (!sel || !sel.containsPosition(pos))) editor.setPosition(pos);
            post({ type: 'contextmenu' });
        });

        document.getElementById('loading').remove();
        pending.splice(0).forEach((f) => f());
        post({ type: 'ready', cdn: useCdn, version: MONACO_VERSION });
    }

    function initDiff() {
        diffEditor = monaco.editor.createDiffEditor(document.getElementById('editor'), {
            theme: document.body.classList.contains('light') ? 'code18-light' : 'code18-dark',
            automaticLayout: true,
            readOnly: true,
            originalEditable: false,
            renderSideBySide: true,
            enableSplitViewResizing: true,
            ignoreTrimWhitespace: false,
            renderIndicators: true,
            renderOverviewRuler: true,
            fontFamily: "'Cascadia Mono', Consolas, 'Courier New', monospace",
            fontSize: 13,
            fontLigatures: false,
            minimap: { enabled: false },
            scrollBeyondLastLine: false,
            smoothScrolling: true,
            contextmenu: false,
            renderLineHighlight: 'none',
            stickyScroll: { enabled: false },
        });
        // Theme calls and other helpers work on the right (newer) side.
        editor = diffEditor.getModifiedEditor();
        diffEditor.onDidUpdateDiff(() => {
            const changes = diffEditor.getLineChanges() || [];
            post({ type: 'diff', changes: changes.length });
        });
        document.getElementById('loading').remove();
        pending.splice(0).forEach((f) => f());
        post({ type: 'ready', cdn: useCdn, version: MONACO_VERSION });
    }

    function defineThemes() {
        monaco.editor.defineTheme('code18-dark', {
            base: 'vs-dark', inherit: true,
            rules: [
                { token: 'keyword', foreground: '569CD6' },
                { token: 'string', foreground: 'D69D85' },
                { token: 'comment', foreground: '57A64A', fontStyle: 'italic' },
                { token: 'number', foreground: 'B5CEA8' },
                { token: 'type', foreground: '4EC9B0' },
                { token: 'identifier.builtin', foreground: 'DCDCAA' },
            ],
            colors: {
                'editor.background': '#1E1E1E',
                'editor.lineHighlightBackground': '#2A2D2E',
                'editorLineNumber.foreground': '#2B91AF',
                'editorCursor.foreground': '#AEAFAD',
                'editor.selectionBackground': '#264F78',
            }
        });
        monaco.editor.defineTheme('code18-light', {
            base: 'vs', inherit: true,
            rules: [
                { token: 'keyword', foreground: '0000FF' },
                { token: 'string', foreground: 'A31515' },
                { token: 'comment', foreground: '008000', fontStyle: 'italic' },
                { token: 'type', foreground: '2B91AF' },
                { token: 'identifier.builtin', foreground: '795E26' },
            ],
            colors: {
                'editor.background': '#FFFFFF',
                'editorLineNumber.foreground': '#2B91AF',
                'editor.lineHighlightBackground': '#EEF5FD',
            }
        });
    }

    // Python IntelliSense: keywords, builtins, snippets and names from the current document.
    function registerPython() {
        const keywords = ['False', 'None', 'True', 'and', 'as', 'assert', 'async', 'await', 'break', 'class', 'continue',
            'def', 'del', 'elif', 'else', 'except', 'finally', 'for', 'from', 'global', 'if', 'import', 'in', 'is',
            'lambda', 'match', 'case', 'nonlocal', 'not', 'or', 'pass', 'raise', 'return', 'try', 'while', 'with', 'yield'];
        const builtins = ['abs', 'all', 'any', 'ascii', 'bin', 'bool', 'breakpoint', 'bytearray', 'bytes', 'callable', 'chr',
            'classmethod', 'compile', 'complex', 'delattr', 'dict', 'dir', 'divmod', 'enumerate', 'eval', 'exec', 'filter',
            'float', 'format', 'frozenset', 'getattr', 'globals', 'hasattr', 'hash', 'help', 'hex', 'id', 'input', 'int',
            'isinstance', 'issubclass', 'iter', 'len', 'list', 'locals', 'map', 'max', 'memoryview', 'min', 'next', 'object',
            'oct', 'open', 'ord', 'pow', 'print', 'property', 'range', 'repr', 'reversed', 'round', 'set', 'setattr', 'slice',
            'sorted', 'staticmethod', 'str', 'sum', 'super', 'tuple', 'type', 'vars', 'zip', 'Exception', 'ValueError',
            'TypeError', 'KeyError', 'IndexError', 'RuntimeError', 'StopIteration', 'OSError', 'FileNotFoundError'];
        const snippets = [
            ['def', 'def ${1:name}(${2:args}):\n\t${0:pass}', 'Function definition'],
            ['class', 'class ${1:Name}:\n\tdef __init__(self${2}):\n\t\t${0:pass}', 'Class definition'],
            ['ifmain', 'if __name__ == "__main__":\n\t${0:main()}', 'Entry point guard'],
            ['for', 'for ${1:item} in ${2:items}:\n\t${0:pass}', 'for loop'],
            ['while', 'while ${1:condition}:\n\t${0:pass}', 'while loop'],
            ['try', 'try:\n\t${1:pass}\nexcept ${2:Exception} as ${3:e}:\n\t${0:raise}', 'try / except'],
            ['with', 'with ${1:open(path)} as ${2:f}:\n\t${0:pass}', 'with statement'],
            ['print', 'print(${0})', 'print()'],
        ];
        monaco.languages.registerCompletionItemProvider('python', {
            provideCompletionItems(model, position) {
                const word = model.getWordUntilPosition(position);
                const range = { startLineNumber: position.lineNumber, endLineNumber: position.lineNumber,
                                startColumn: word.startColumn, endColumn: word.endColumn };
                const K = monaco.languages.CompletionItemKind;
                const items = [];
                keywords.forEach((k) => items.push({ label: k, kind: K.Keyword, insertText: k, range }));
                builtins.forEach((b) => items.push({ label: b, kind: K.Function, insertText: b, range, detail: 'builtin' }));
                snippets.forEach(([label, body, doc]) => items.push({
                    label, kind: K.Snippet, insertText: body, documentation: doc, range,
                    insertTextRules: monaco.languages.CompletionItemInsertTextRule.InsertAsSnippet }));
                const seen = new Set(items.map((i) => i.label));
                const text = model.getValue();
                const re = /\b(?:def|class)\s+([A-Za-z_]\w*)|^([A-Za-z_]\w*)\s*=/gm;
                let m;
                while ((m = re.exec(text)) !== null) {
                    const name = m[1] || m[2];
                    if (!seen.has(name)) { seen.add(name); items.push({ label: name, kind: K.Variable, insertText: name, range, detail: 'document' }); }
                }
                return { suggestions: items };
            }
        });
    }
})();
