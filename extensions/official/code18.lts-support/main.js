// Support Dates for .code 18 LTS: until when the languages, runtimes, frameworks and container images of a project get
// security fixes, from endoflife.date. Runs only when it is asked for; it asks for the products by name (for example
// "nodejs"), nothing about the project is sent.
import { readVersions, releaseOf } from './versions.js';
const { t } = code18;
const SOON = 183;
const app = { busy: '', error: '', rows: null, failed: [] };
const cache = new Map();

const el = (tag, props, ...children) => {
    const e = Object.assign(document.createElement(tag), props || {});
    e.append(...children.filter((c) => c !== null && c !== undefined && c !== false));
    return e;
};
const day = (d) => new Date(d + 'T00:00:00').toLocaleDateString(code18.language, { year: 'numeric', month: 'long', day: 'numeric' });
const daysTo = (d) => Math.round((new Date(d + 'T00:00:00') - new Date()) / 86400000);

async function product(name) {
    if (!cache.has(name)) {
        const r = await code18.http.request({ url: `https://endoflife.date/api/v1/products/${name}`, timeout: 40 });
        if (r.status !== 200) throw new Error(t('service', r.status));
        cache.set(name, JSON.parse(r.body).result);
    }
    return cache.get(name);
}

function judge(v, p) {
    const release = releaseOf(p.releases, v.version);
    const row = { name: p.label, version: v.version, places: v.places, link: p.links?.html || `https://endoflife.date/${p.name}`, state: 'unknown', until: '', latest: '', next: '' };
    // What to move to: the newest release with long-term support, else the newest one that still gets fixes.
    const alive = p.releases.filter((r) => r.isMaintained && !r.isEol), next = alive.find((r) => r.isLts) || alive[0];
    if (next && (!release || next.name !== release.name)) row.next = next.label || next.name;
    if (!release) return row;
    row.until = release.eolFrom || '';
    row.latest = release.latest?.name || '';
    row.state = release.isEol ? 'ended' : row.until && daysTo(row.until) <= SOON ? 'soon' : 'good';
    if (row.state === 'good') row.next = '';
    return row;
}

async function check() {
    if (app.busy) return;
    if (!code18.project.root) { code18.ui.message(t('no.project'), 'info'); return; }
    app.error = '';
    app.busy = t('reading');
    render();
    try {
        const read = await readVersions(await code18.project.files(), code18.project.readText);
        app.failed = read.failed;
        const names = [...new Set(read.versions.map((v) => v.product))];
        app.busy = t('asking', names.length);
        render();
        const results = await Promise.allSettled(names.map(product));
        const bad = results.find((r) => r.status === 'rejected');
        if (bad && results.every((r) => r.status === 'rejected')) throw bad.reason;
        app.failed.push(...results.map((r, i) => (r.status === 'rejected' ? `${names[i]}: ${r.reason.message}` : '')).filter(Boolean));
        const order = { ended: 0, soon: 1, good: 2, unknown: 3 };
        app.rows = read.versions.filter((v) => cache.has(v.product)).map((v) => judge(v, cache.get(v.product))).sort((a, b) => order[a.state] - order[b.state] || (a.until || '9').localeCompare(b.until || '9') || a.name.localeCompare(b.name));
        const ended = app.rows.filter((r) => r.state === 'ended').length;
        code18.ui.status(ended ? t('result.bad', ended) : t('result.good'));
    } catch (e) { app.error = e.message; }
    app.busy = '';
    render();
}

const stateText = (r) => (r.state === 'unknown' ? t('state.unknown') : r.state === 'ended' ? (r.until ? t('state.ended', day(r.until)) : t('state.ended.plain')) : r.until ? t('state.until', day(r.until)) : t('state.open'));

function report() {
    const cell = (s) => String(s).replace(/\|/g, '\\|');
    code18.editor.openText([`# ${t('name')}`, '', new Date().toLocaleDateString(code18.language), '', `| ${t('col.product')} | ${t('col.version')} | ${t('col.support')} | ${t('col.next')} | ${t('col.file')} |`, '|---|---|---|---|---|',
        ...app.rows.map((r) => `| ${cell(r.name)} | ${cell(r.version)} | ${cell(stateText(r))} | ${cell(r.next)} | ${r.places.map((f) => '`' + f.file + '`').join(', ')} |`), ''].join('\n'), 'markdown');
}

// ---------------------------------------------------------------- panel

const ui = {
    check: el('button', { className: 'accent', textContent: t('check'), onclick: check }),
    report: el('button', { textContent: t('report'), onclick: report }),
    info: el('span', { className: 'text' }),
    list: el('div', { className: 'scroll' }),
};
document.head.append(el('style', { textContent: `
    table { border-collapse: collapse; width: 100%; }
    th { text-align: left; font-weight: 600; color: var(--heading); padding: 6px 10px 4px; position: sticky; top: 0; background: var(--panel); border-bottom: 1px solid var(--rule); white-space: nowrap; }
    td { padding: 4px 10px; border-bottom: 1px solid var(--rule); vertical-align: top; }
    tbody tr:hover { background: var(--row-hover); }` }));

function render() {
    ui.check.disabled = !!app.busy;
    ui.report.disabled = !!app.busy || !app.rows?.length;
    const ended = (app.rows || []).filter((r) => r.state === 'ended').length;
    ui.info.textContent = app.busy || (app.rows?.length ? (ended ? t('result.bad', ended) : t('result.good')) : '');
    const parts = [];
    if (app.error) parts.push(el('div', { className: 'pad bad text-select', textContent: app.error }));
    if (!app.busy && app.rows) for (const f of app.failed) parts.push(el('div', { className: 'pad warn text-select', textContent: t('unreadable', f) }));
    if (!app.busy && !app.rows && !app.error) parts.push(el('div', { className: 'empty' }, el('div', { textContent: code18.project.root ? t('start') : t('no.project') }), el('div', { textContent: t('privacy'), style: 'margin-top:6px' })));
    if (!app.busy && app.rows && !app.rows.length) parts.push(el('div', { className: 'empty', textContent: t('nothing') }));
    if (!app.busy && app.rows?.length) {
        const tone = { ended: 'bad', soon: 'warn', good: 'good', unknown: 'muted' };
        parts.push(el('table', {}, el('thead', {}, el('tr', {}, ...['product', 'version', 'support', 'next', 'file'].map((c) => el('th', { textContent: t('col.' + c) })))),
            el('tbody', {}, ...app.rows.map((r) => el('tr', {},
                el('td', {}, el('a', { href: r.link, textContent: r.name })),
                el('td', { textContent: r.version, title: r.latest ? t('latest', r.latest) : '' }),
                el('td', {}, el('b', { className: tone[r.state], style: 'font-weight:600', textContent: stateText(r) })),
                el('td', { textContent: r.next }),
                el('td', {}, ...r.places.slice(0, 4).map((f) => el('div', {}, el('a', { href: '#', textContent: f.file, onclick: (e) => { e.preventDefault(); code18.editor.open(f.file, f.line || 1, 1); } }))), r.places.length > 4 ? el('span', { className: 'muted', textContent: `+${r.places.length - 4}` }) : null))))));
    }
    ui.list.replaceChildren(...parts);
}

document.body.append(el('div', { className: 'bar', style: 'gap:5px' }, ui.check, ui.report, ui.info), ui.list);
code18.commands.register('check', async () => { await code18.panel.show(); await check(); });
code18.project.onDidOpen(() => { Object.assign(app, { error: '', rows: null, failed: [] }); render(); });
render();
