// Dependency Security for .code 18 LTS: known vulnerabilities of the packages a project uses, from the open OSV database
// (api.osv.dev), and a list of all packages (SBOM). The check runs only when it is asked for; it sends the names and
// versions of the packages, nothing else.
import { readPackages, purl, compare } from './manifests.js';
const { t, icon } = code18;
const API = 'https://api.osv.dev/v1/';
const LEVELS = ['critical', 'high', 'moderate', 'low', 'unknown'];
const app = { busy: '', error: '', scanned: null, found: [], packages: [], files: [], failed: [], closed: new Set() };

const el = (tag, props, ...children) => {
    const e = Object.assign(document.createElement(tag), props || {});
    e.append(...children.filter((c) => c !== null && c !== undefined && c !== false));
    return e;
};
const tool = (name, title, run) => {
    const b = el('button', { className: 'tool', title, onclick: (e) => { e.stopPropagation(); run(); } }, icon(name));
    b.setAttribute('aria-label', title);
    return b;
};

// ---------------------------------------------------------------- the check

async function ask(path, body) {
    const r = await code18.http.request({ method: body ? 'POST' : 'GET', url: API + path, headers: body ? { 'Content-Type': 'application/json' } : {}, body: body ? JSON.stringify(body) : '', timeout: 60 });
    if (r.status !== 200) throw new Error(t('service', r.status));
    return JSON.parse(r.body);
}

function level(v) {
    const name = String(v.database_specific?.severity || '').toLowerCase();
    if (LEVELS.includes(name)) return name;
    if (name === 'medium') return 'moderate';
    const vector = (v.severity || []).find((s) => /^CVSS_V3/.test(s.type))?.score || '';
    const high = (vector.match(/\/[CIA]:H/g) || []).length;
    return !vector ? 'unknown' : /AV:N\/AC:L\/PR:N\/UI:N/.test(vector) && high === 3 ? 'critical' : high ? 'high' : 'moderate';
}

/** The first fixed version after the one in use, in the same line of versions when there is one. */
function fixed(v, p) {
    const same = (a) => a.package && a.package.ecosystem.split(':')[0] === p.ecosystem && a.package.name.toLowerCase() === p.name.toLowerCase();
    const all = (v.affected || []).filter(same).flatMap((a) => a.ranges || []).filter((r) => r.type !== 'GIT').flatMap((r) => r.events || []).map((e) => e.fixed).filter((f) => f && compare(f, p.version) > 0);
    return all.sort(compare)[0] || '';
}

async function inParallel(items, count, work) {
    const queue = [...items];
    await Promise.all(Array.from({ length: count }, async () => { while (queue.length) await work(queue.shift()); }));
}

async function check() {
    if (app.busy) return;
    if (!code18.project.root) { code18.ui.message(t('no.project'), 'info'); return; }
    app.error = '';
    app.busy = t('reading');
    render();
    try {
        const read = await readPackages(await code18.project.files(), code18.project.readText);
        app.packages = read.packages; app.files = read.files; app.failed = read.failed; app.found = [];
        const hits = new Map();
        let open = app.packages.map((p) => ({ p, token: '' }));
        while (open.length) {
            const part = open.splice(0, 500);
            app.busy = t('asking', app.packages.length);
            render();
            const answer = await ask('querybatch', { queries: part.map(({ p, token }) => ({ package: { name: p.name, ecosystem: p.ecosystem }, version: p.version, ...(token ? { page_token: token } : {}) })) });
            answer.results.forEach((r, i) => {
                for (const v of r.vulns || []) (hits.get(part[i].p) || hits.set(part[i].p, new Set()).get(part[i].p)).add(v.id);
                if (r.next_page_token) open.push({ p: part[i].p, token: r.next_page_token });
            });
        }
        const details = new Map(), ids = [...new Set([...hits.values()].flatMap((s) => [...s]))];
        await inParallel(ids, 8, async (id) => {
            details.set(id, await ask('vulns/' + encodeURIComponent(id)));
            app.busy = t('details', details.size, ids.length);
            render();
        });
        for (const [p, set] of hits) {
            // One entry per problem: the same one can be listed under several names (GHSA, PYSEC, CVE).
            const seen = new Set(), problems = [];
            for (const id of [...set].sort()) {
                const v = details.get(id), names = [id, ...(v.aliases || [])];
                if (v.withdrawn || names.some((n) => seen.has(n))) continue;
                names.forEach((n) => seen.add(n));
                problems.push({ id, cve: names.find((n) => n.startsWith('CVE-')) || '', level: level(v), summary: v.summary || (v.details || '').split('\n').find((l) => l.trim()) || id, fixed: fixed(v, p) });
            }
            if (!problems.length) continue;
            problems.sort((a, b) => LEVELS.indexOf(a.level) - LEVELS.indexOf(b.level));
            // The version that fixes everything that can be fixed.
            app.found.push({ p, problems, update: problems.map((x) => x.fixed).filter(Boolean).sort(compare).pop() || '' });
        }
        app.found.sort((a, b) => LEVELS.indexOf(a.problems[0].level) - LEVELS.indexOf(b.problems[0].level) || a.p.name.localeCompare(b.p.name));
        app.scanned = new Date();
        code18.ui.status(app.found.length ? t('result.bad', app.found.length, app.packages.length) : t('result.good', app.packages.length));
    } catch (e) { app.error = e.message; }
    app.busy = '';
    render();
}

// ---------------------------------------------------------------- reports

/** CycloneDX 1.5, the format most tools for software bills of materials read. */
async function sbom() {
    if (app.busy) return;
    if (!code18.project.root) { code18.ui.message(t('no.project'), 'info'); return; }
    let packages = app.packages;
    if (!app.scanned) packages = (await readPackages(await code18.project.files(), code18.project.readText)).packages;
    if (!packages.length) { code18.ui.message(t('no.packages'), 'info'); return; }
    const ref = new Map(packages.map((p) => [p, purl(p)]));
    const list = {
        bomFormat: 'CycloneDX', specVersion: '1.5', serialNumber: `urn:uuid:${crypto.randomUUID()}`, version: 1,
        metadata: { timestamp: new Date().toISOString(), component: { type: 'application', name: code18.project.root.split(/[\\/]/).filter(Boolean).pop() } },
        components: packages.map((p) => ({ type: 'library', 'bom-ref': ref.get(p), name: p.name, version: p.version, purl: ref.get(p) })),
    };
    if (app.scanned) list.vulnerabilities = app.found.flatMap(({ p, problems }) => problems.map((x) => ({ id: x.id, source: { name: 'OSV', url: `https://osv.dev/vulnerability/${x.id}` }, ratings: [{ severity: x.level === 'moderate' ? 'medium' : x.level }], description: x.summary, affects: [{ ref: ref.get(p) }] })));
    await code18.editor.openText(JSON.stringify(list, null, 2) + '\n', 'json');
}

function report() {
    const lines = [`# ${t('name')}`, '', `${app.scanned.toLocaleString(code18.language)} - ${app.found.length ? t('result.bad', app.found.length, app.packages.length) : t('result.good', app.packages.length)}`, ''];
    for (const { p, problems, update } of app.found) {
        lines.push(`## ${p.name} ${p.version}`, '', update ? t('update', update) : t('no.fix'), '', ...problems.map((x) => `- **${t('level.' + x.level)}** ${x.summary.replace(/[<>]/g, '')} ([${x.cve || x.id}](https://osv.dev/vulnerability/${x.id}))`), '', ...p.places.map((f) => `- \`${f.file}\``), '');
    }
    code18.editor.openText(lines.join('\n'), 'markdown');
}

// ---------------------------------------------------------------- panel

const ui = {
    check: el('button', { className: 'accent', textContent: t('check'), onclick: check }),
    info: el('span', { className: 'text' }),
    list: el('div', { className: 'scroll' }),
};
const tone = { critical: 'bad', high: 'bad', moderate: 'warn', low: 'muted', unknown: 'muted' };

function render() {
    ui.check.disabled = !!app.busy;
    ui.sbom.disabled = !!app.busy;
    ui.report.disabled = !!app.busy || !app.scanned;
    ui.info.textContent = app.busy || (app.scanned ? `${app.found.length ? t('result.bad', app.found.length, app.packages.length) : t('result.good', app.packages.length)}   ${app.scanned.toLocaleTimeString(code18.language, { hour: '2-digit', minute: '2-digit' })}` : '');
    const rows = [];
    if (app.error) rows.push(el('div', { className: 'pad bad text-select', textContent: app.error }));
    if (!app.scanned && !app.busy && !app.error) rows.push(el('div', { className: 'empty' }, el('div', { textContent: code18.project.root ? t('start') : t('no.project') }), el('div', { textContent: t('privacy'), style: 'margin-top:6px' })));
    if (app.scanned && !app.busy) {
        for (const f of app.failed) rows.push(el('div', { className: 'pad warn text-select', textContent: t('unreadable', f) }));
        if (!app.packages.length) rows.push(el('div', { className: 'empty', textContent: t('no.packages') }));
        else if (!app.found.length) rows.push(el('div', { className: 'empty good', textContent: t('result.good', app.packages.length) }));
    }
    for (const entry of app.busy ? [] : app.found) {
        const { p, problems, update } = entry, key = `${p.ecosystem}|${p.name}|${p.version}`, closed = app.closed.has(key), place = p.places[0];
        const head = el('div', { className: 'group', tabIndex: 0, title: p.places.map((f) => f.file).join('\n') },
            el('span', { textContent: closed ? '+' : '-', style: 'width:10px;flex:none;color:var(--muted)' }), `${p.name} ${p.version}`,
            el('span', { className: 'count', textContent: `${p.ecosystem}   ${problems.length}` }), el('span', { className: 'space' }),
            el('span', { className: update ? 'good' : 'muted', style: 'font-weight:400', textContent: update ? t('update', update) : t('no.fix') }),
            tool('OpenFolder', t('open.file', place.file), () => code18.editor.open(place.file, place.line || 1, 1)));
        head.onclick = () => { if (closed) app.closed.delete(key); else app.closed.add(key); render(); };
        head.onkeydown = (e) => { if (e.key === 'Enter' && e.target === head) head.onclick(); };
        rows.push(head);
        if (closed) continue;
        for (const x of problems) {
            const row = el('div', { className: 'row', tabIndex: 0, title: x.summary },
                el('b', { className: tone[x.level], textContent: t('level.' + x.level), style: 'width:76px;flex:none;font-size:11px' }),
                el('span', { className: 'name', style: 'flex:1', textContent: x.summary }),
                el('span', { className: 'muted', style: 'flex:none', textContent: x.fixed ? t('fixed.in', x.fixed) : '' }),
                el('a', { href: `https://osv.dev/vulnerability/${encodeURIComponent(x.id)}`, textContent: x.cve || x.id, style: 'flex:none' }));
            rows.push(row);
        }
    }
    ui.list.replaceChildren(...rows);
}

ui.sbom = el('button', { textContent: t('sbom'), title: t('sbom.tip'), onclick: () => sbom().catch((e) => { app.error = e.message; render(); }) });
ui.report = el('button', { textContent: t('report'), onclick: report });
document.body.append(el('div', { className: 'bar', style: 'gap:5px' }, ui.check, ui.sbom, ui.report, ui.info), ui.list);

code18.commands.register('check', async () => { await code18.panel.show(); await check(); });
code18.commands.register('sbom', sbom);
code18.project.onDidOpen(() => { Object.assign(app, { error: '', scanned: null, found: [], packages: [], files: [], failed: [] }); render(); });
render();
