// Secret Scan for .code 18 LTS: finds passwords, keys and tokens in the files of a project before they reach a repository.
// Works without the internet; a file is looked at again when it is saved.
import { find, mask, fingerprint, skipped, ignoredBy } from './rules.js';
const { t } = code18;
const app = { busy: '', error: '', done: false, hits: new Map(), checked: 0, allowed: [], ignored: () => false };

const el = (tag, props, ...children) => {
    const e = Object.assign(document.createElement(tag), props || {});
    e.append(...children.filter((c) => c !== null && c !== undefined && c !== false));
    return e;
};

async function look(path, text) {
    const hits = [];
    for (const h of find(path, text)) {
        const id = await fingerprint(h.rule, h.value);
        if (!app.allowed.includes(id)) hits.push({ rule: h.rule, line: h.line, column: h.column, shown: h.rule === 'private-key' ? t('rule.private-key') : mask(h.value), id });
    }
    if (hits.length) app.hits.set(path, hits); else app.hits.delete(path);
    return hits.length;
}

const total = () => [...app.hits.values()].reduce((n, h) => n + h.length, 0);
function badge() { code18.ui.statusBar(total() ? t('bar', total()) : '', t('name'), 'scan'); }

async function readIgnored() {
    try { app.ignored = ignoredBy(await code18.project.readText('.gitignore')); } catch { app.ignored = () => false; }
}

async function scan() {
    if (app.busy) return;
    if (!code18.project.root) { code18.ui.message(t('no.project'), 'info'); return; }
    app.error = '';
    app.hits.clear();
    app.checked = 0;
    app.busy = t('reading');
    render();
    try {
        await readIgnored();
        const files = (await code18.project.files()).filter((f) => !skipped(f)), queue = [...files];
        await Promise.all(Array.from({ length: 8 }, async () => {
            while (queue.length) {
                const file = queue.shift();
                try {
                    const text = await code18.project.readText(file);
                    if (text.length <= 1500000 && !text.slice(0, 4000).includes('\0')) await look(file, text);
                } catch { /* too large, or gone meanwhile */ }
                if (++app.checked % 50 === 0) { app.busy = t('progress', app.checked, files.length); render(); }
            }
        }));
        app.done = true;
        code18.ui.status(total() ? t('result.bad', total(), app.hits.size) : t('result.good', app.checked));
    } catch (e) { app.error = e.message; }
    app.busy = '';
    badge();
    render();
}

async function allow(id) {
    app.allowed = [...new Set([...app.allowed, id])];
    await code18.storage.set('allowed', app.allowed);
    for (const [path, hits] of app.hits) {
        const left = hits.filter((h) => h.id !== id);
        if (left.length) app.hits.set(path, left); else app.hits.delete(path);
    }
    badge();
    render();
}

async function forget() {
    if (!(await code18.ui.confirm(t('forget.ask', app.allowed.length)))) return;
    app.allowed = [];
    await code18.storage.set('allowed', []);
    if (app.done) await scan(); else render();
}

// ---------------------------------------------------------------- panel

const ui = {
    scan: el('button', { className: 'accent', textContent: t('scan'), onclick: scan }),
    forget: el('button', { onclick: forget }),
    info: el('span', { className: 'text' }),
    list: el('div', { className: 'scroll' }),
};

function render() {
    ui.scan.disabled = ui.forget.disabled = !!app.busy;
    ui.forget.hidden = !app.allowed.length;
    ui.forget.textContent = t('forget', app.allowed.length);
    ui.info.textContent = app.busy || (app.done ? (total() ? t('result.bad', total(), app.hits.size) : t('result.good', app.checked)) : '');
    const rows = [];
    if (app.error) rows.push(el('div', { className: 'pad bad text-select', textContent: app.error }));
    if (!app.busy && !app.done && !app.hits.size && !app.error) rows.push(el('div', { className: 'empty' }, el('div', { textContent: code18.project.root ? t('start') : t('no.project') }), el('div', { textContent: t('privacy'), style: 'margin-top:6px' })));
    if (!app.busy && app.done && !app.hits.size) rows.push(el('div', { className: 'empty good', textContent: t('result.good', app.checked) }));
    if (!app.busy && app.hits.size) rows.push(el('div', { className: 'pad muted', textContent: t('advice') }));
    for (const [path, hits] of app.busy ? [] : [...app.hits].sort((a, b) => Number(app.ignored(a[0])) - Number(app.ignored(b[0])) || a[0].localeCompare(b[0]))) {
        const quiet = app.ignored(path);
        rows.push(el('div', { className: 'group' }, path, el('span', { className: 'count', textContent: hits.length }), el('span', { className: 'space' }), quiet ? el('span', { className: 'muted', style: 'font-weight:400', textContent: t('ignored') }) : null));
        for (const h of hits) {
            const go = () => code18.editor.open(path, h.line, h.column);
            const keep = el('button', { textContent: t('allow'), title: t('allow.tip'), onclick: (e) => { e.stopPropagation(); allow(h.id); } });
            const row = el('div', { className: 'row', tabIndex: 0, title: t('open'), onclick: go },
                el('span', { className: 'muted', style: 'width:52px;flex:none;text-align:right', textContent: h.line }),
                el('b', { className: quiet ? 'muted' : 'bad', style: 'width:190px;flex:none;font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap', textContent: t('rule.' + h.rule) }),
                el('span', { className: 'name mono', style: 'flex:1', textContent: h.shown }), el('span', { className: 'actions' }, keep));
            row.onkeydown = (e) => { if (e.key === 'Enter' && e.target === row) go(); };
            rows.push(row);
        }
    }
    ui.list.replaceChildren(...rows);
}

document.body.append(el('div', { className: 'bar', style: 'gap:5px' }, ui.scan, ui.forget, ui.info), ui.list);
code18.commands.register('scan', async () => { await code18.panel.show(); await scan(); });
code18.editor.onDidSave(async ({ path }) => {
    const root = (code18.project.root || '').replace(/[\\/]+$/, '');
    if (!root || !path.toLowerCase().startsWith(root.toLowerCase() + '\\')) return;
    const file = path.slice(root.length + 1).replace(/\\/g, '/');
    if (skipped(file)) return;
    const before = (app.hits.get(file) || []).length, now = await look(file, await code18.project.readText(file));
    badge();
    if (now > before) code18.ui.status(t('saved', now, file));
    render();
});
code18.project.onDidOpen(async () => { Object.assign(app, { error: '', done: false, checked: 0 }); app.hits.clear(); badge(); await readIgnored(); render(); });
app.allowed = await code18.storage.get('allowed', []);
if (code18.project.root) await readIgnored();
render();
