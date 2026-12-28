// The API of .code 18 for extensions: window.code18. The page of an extension is isolated (an origin of its own, no
// network, no access to the computer); everything goes through messages to the editor, which checks the permissions of
// the extension for each call. Page -> editor: { id, m, p }. Editor -> page: { id, ok, r | error } or { event, data }.
(function () {
    'use strict';
    const host = window.chrome.webview;
    const boot = window.__code18;
    delete window.__code18;
    const waiting = new Map();
    const handlers = new Map();
    const commands = new Map();
    let next = 1;
    let willSave = null;

    const call = (m, p) => new Promise((resolve, reject) => {
        const id = next++;
        waiting.set(id, { resolve, reject });
        host.postMessage({ id, m, p: p || {} });
    });
    const on = (event, fn) => {
        if (!handlers.has(event)) handlers.set(event, new Set());
        handlers.get(event).add(fn);
        return () => handlers.get(event).delete(fn);
    };
    const report = (e) => call('log', { level: 'error', text: String((e && (e.stack || e.message)) || e) }).catch(() => { });

    async function answer(req, fn) {
        let value = null, error = null;
        try { value = (await fn()) ?? null; } catch (e) { error = String((e && e.message) || e); report(e); }
        call('answer', { req, value, error }).catch(() => { });
    }

    host.addEventListener('message', (e) => {
        const msg = e.data;
        if (msg.id) {
            const w = waiting.get(msg.id);
            waiting.delete(msg.id);
            if (w) { if (msg.ok) w.resolve(msg.r); else w.reject(new Error(msg.error)); }
            return;
        }
        if (msg.event === 'command') {
            const fn = commands.get(msg.data.name);
            answer(msg.data.req, () => {
                if (!fn) throw new Error(`the command '${msg.data.name}' is not registered`);
                return fn(msg.data.args || {});
            });
            return;
        }
        if (msg.event === 'willSave') {
            answer(msg.data.req, () => (willSave ? willSave(msg.data.document) : null));
            return;
        }
        if (msg.event === 'theme') applyTheme(msg.data);
        for (const fn of handlers.get(msg.event) || []) {
            try { const r = fn(msg.data); if (r && r.catch) r.catch(report); } catch (err) { report(err); }
        }
    });

    let theme = boot.theme;
    function applyTheme(t) {
        theme = t;
        document.documentElement.classList.toggle('dark', t.window === 'dark');
        document.documentElement.classList.toggle('code-dark', t.editor === 'dark');
    }

    const t = (key, ...args) => {
        const text = Object.prototype.hasOwnProperty.call(boot.texts, key) ? boot.texts[key] : key;
        return text.replace(/\{(\d+)\}/g, (all, i) => (i < args.length ? String(args[i]) : all));
    };

    const api = {
        id: boot.id, version: boot.version, language: boot.language, t,
        /** { window: 'light' | 'dark', editor: 'light' | 'dark' } */
        get theme() { return theme; },
        /** <img> of an icon from the editor's own set: Save, Run, Refresh, Folder ... */
        icon(name, size) {
            const img = document.createElement('img');
            img.src = `/@code18/icon/${encodeURIComponent(name)}.png`;
            img.width = img.height = size || 16;
            img.alt = '';
            img.draggable = false;
            return img;
        },
        commands: {
            register(id, fn) { commands.set(id, fn); return () => commands.delete(id); },
            run: (id, args) => { const fn = commands.get(id); return fn ? Promise.resolve(fn(args || {})) : Promise.reject(new Error(`no command '${id}'`)); },
        },
        editor: {
            getDocument: () => call('editor.get'),
            setText: (text) => call('editor.setText', { text }),
            replaceSelection: (text) => call('editor.replaceSelection', { text }),
            open: (path, line, column) => call('editor.open', { path, line: line || 0, column: column || 1 }),
            openText: (text, language) => call('editor.openText', { text, language: language || 'plaintext' }),
            showDiff: (o) => call('editor.diff', o),
            reload: () => call('editor.reload'),
            onDidChange: (fn) => on('editor.changed', fn),
            onDidActivate: (fn) => on('editor.activated', fn),
            onDidSave: (fn) => on('editor.saved', fn),
            /** fn(document) may return the text to save instead (a formatter); the editor waits up to 5 seconds. */
            onWillSave(fn) { willSave = fn; return call('editor.willSave', { on: true }); },
        },
        project: {
            get root() { return boot.root; },
            files: () => call('project.files'),
            readText: (path) => call('project.read', { path, as: 'text' }),
            readBase64: (path) => call('project.read', { path, as: 'base64' }),
            writeText: (path, text) => call('project.write', { path, text }),
            onDidOpen: (fn) => on('project.opened', fn),
            onDidChange(fn) { call('project.watch').catch(report); return on('project.changed', fn); },
        },
        process: { run: (program, args, options) => call('process.run', Object.assign({ program, args: args || [] }, options || {})) },
        http: { request: (o) => call('http.request', o) },
        storage: {
            get: (key, fallback) => call('storage.get', { key }).then((v) => (v === null || v === undefined ? fallback : v)),
            set: (key, value) => call('storage.set', { key, value: value === undefined ? null : value }),
        },
        clipboard: { writeText: (text) => call('clipboard.write', { text }) },
        ui: {
            message: (text, kind) => call('ui.message', { text, kind: kind || 'info' }),
            confirm: (text) => call('ui.confirm', { text }),
            status: (text) => call('ui.status', { text }),
            statusBar: (text, tooltip, command) => call('ui.statusBar', { text: text || '', tooltip: tooltip || '', command: command || '' }),
            output: (text) => call('ui.output', { text }),
            openLink: (url) => call('ui.openLink', { url }),
        },
        panel: { show: () => call('panel.show'), onDidShow: (fn) => on('panel.shown', fn) },
        onThemeChange: (fn) => on('theme', fn),
        log: (text) => call('log', { level: 'info', text: String(text) }),
    };
    // The root is current before the handlers of the extension run.
    on('project.opened', (p) => { boot.root = p.root; });
    window.code18 = Object.freeze(api);
    applyTheme(boot.theme);
    document.documentElement.lang = boot.language;

    window.addEventListener('error', (e) => report(e.error || e.message));
    window.addEventListener('unhandledrejection', (e) => report(e.reason));
    // Links open in the browser, after the editor asked; files dropped on the page do not replace it.
    document.addEventListener('click', (e) => {
        const a = e.target.closest && e.target.closest('a[href]');
        if (!a || e.defaultPrevented) return;
        const href = a.getAttribute('href');
        if (href.startsWith('#')) return;
        e.preventDefault();
        if (/^https?:/i.test(href)) call('ui.openLink', { url: href }).catch(report);
    });
    for (const type of ['dragover', 'drop']) document.addEventListener(type, (e) => e.preventDefault());
    window.addEventListener('load', () => host.postMessage({ id: next++, m: 'ready', p: {} }));
})();
