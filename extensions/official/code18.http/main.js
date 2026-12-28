// HTTP Client for .code 18: requests from the panel or from .http files.
const { t, icon } = code18;
const METHODS = ['GET', 'POST', 'PUT', 'PATCH', 'DELETE', 'HEAD', 'OPTIONS'];
const SECRET = /^(authorization|proxy-authorization|cookie|x-api-key|api-key)$/i;
const app = { saved: [], history: [], tab: 'headers', answerTab: 'body', answer: null, busy: false, error: '' };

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

// ---------------------------------------------------------------- .http files

/** Requests of a .http file: blocks separated by ###, "@name = value" variables, "METHOD address", headers, body. */
function parse(text) {
    const lines = text.replace(/\r\n/g, '\n').split('\n');
    const variables = {}, requests = [];
    for (const line of lines) {
        const m = /^@([\w-]+)\s*=\s*(.*)$/.exec(line);
        if (m) variables[m[1]] = m[2].trim();
    }
    const fill = (s, depth = 0) => (depth > 9 ? s : s.replace(/\{\{\s*([\w-]+)\s*\}\}/g, (all, name) => (name in variables ? fill(variables[name], depth + 1) : all)));
    let start = 0;
    const blocks = [];
    lines.forEach((line, i) => { if (/^###/.test(line)) { blocks.push([start, i]); start = i; } });
    blocks.push([start, lines.length]);
    for (const [from, to] of blocks) {
        let i = from, name = '';
        if (/^###/.test(lines[i] || '')) name = lines[i++].replace(/^#+/, '').trim();
        while (i < to && (/^\s*$/.test(lines[i]) || /^\s*(#|\/\/)/.test(lines[i]) || /^@[\w-]+\s*=/.test(lines[i]))) i++;
        if (i >= to) continue;
        const first = /^(?:([A-Z]+)\s+)?(\S+)(?:\s+HTTP\/[\d.]+)?\s*$/.exec(lines[i].trim());
        if (!first) continue;
        const r = { name, method: first[1] || 'GET', url: fill(first[2]), headers: [], body: '', from: from + 1, to };
        // The address may go on in indented lines that start with ? or &.
        for (i++; i < to && /^\s+[?&]/.test(lines[i]); i++) r.url += fill(lines[i].trim());
        for (; i < to && lines[i].trim(); i++) {
            if (/^\s*(#|\/\/)/.test(lines[i])) continue;
            const h = /^([^:\s]+)\s*:\s*(.*)$/.exec(lines[i]);
            if (h) r.headers.push([h[1], fill(h[2])]);
        }
        r.body = fill(lines.slice(i + 1, to).join('\n').trim());
        requests.push(r);
    }
    return requests;
}

// ---------------------------------------------------------------- request

const ui = {
    method: el('select', {}, ...METHODS.map((m) => el('option', { textContent: m, value: m }))),
    url: el('input', { placeholder: 'https://', spellcheck: false, onkeydown: (e) => { if (e.key === 'Enter') send(); } }),
    headers: el('textarea', { className: 'mono', placeholder: 'Accept: application/json', spellcheck: false }),
    body: el('textarea', { className: 'mono', placeholder: '{ }', spellcheck: false }),
    list: el('div', { className: 'scroll' }),
    answer: el('div', { className: 'scroll' }),
    info: el('span', { className: 'text' }),
};
ui.send = el('button', { className: 'accent', textContent: t('send'), onclick: () => send() });

const current = () => ({
    method: ui.method.value, url: ui.url.value.trim(), body: ui.body.value,
    headers: ui.headers.value.split('\n').map((l) => /^\s*([^:\s]+)\s*:\s*(.*)$/.exec(l)).filter(Boolean).map((m) => [m[1], m[2].trim()]),
});

function fill(r) {
    if (!METHODS.includes(r.method)) ui.method.append(el('option', { textContent: r.method, value: r.method }));
    ui.method.value = r.method;
    ui.url.value = r.url;
    ui.headers.value = r.headers.map((h) => h.join(': ')).join('\n');
    ui.body.value = r.body || '';
}

async function send() {
    if (app.busy) return;
    const r = current();
    if (!r.url) { ui.url.focus(); return; }
    if (!/^[a-z]+:\/\//i.test(r.url)) ui.url.value = r.url = (/^(localhost|127\.|\[::1\])/.test(r.url) ? 'http://' : 'https://') + r.url;
    app.busy = true;
    app.error = '';
    render();
    try {
        const headers = Object.fromEntries(r.headers);
        if (r.body && !r.headers.some((h) => /^content-type$/i.test(h[0]))) headers['Content-Type'] = /^\s*[[{]/.test(r.body) ? 'application/json' : 'text/plain; charset=utf-8';
        app.answer = await code18.http.request({ method: r.method, url: r.url, headers, body: r.method === 'GET' || r.method === 'HEAD' ? '' : r.body });
        app.answerTab = 'body';
    } catch (e) { app.answer = null; app.error = e.message; }
    app.busy = false;
    // Passwords and tokens are not kept in the history; a request saved by hand keeps everything.
    const kept = { ...r, headers: r.headers.map((h) => (SECRET.test(h[0]) ? [h[0], ''] : h)) };
    app.history = [kept, ...app.history.filter((h) => h.url !== r.url || h.method !== r.method)].slice(0, 30);
    code18.storage.set('history', app.history);
    render();
}

function save() {
    const r = current();
    if (!r.url) return;
    app.saved = [r, ...app.saved.filter((s) => s.url !== r.url || s.method !== r.method)];
    code18.storage.set('saved', app.saved);
    render();
}

function asFile() {
    const r = current();
    code18.editor.openText([`### ${r.method}`, `${r.method} ${r.url}`, ...r.headers.map((h) => h.join(': ')), ...(r.body ? ['', r.body] : []), ''].join('\n'), 'http');
}

// ---------------------------------------------------------------- answer

const type = (a) => (a.headers.find((h) => /^content-type$/i.test(h[0])) || ['', ''])[1];
function pretty(a) {
    if (a.binary) return t('binary', size(a.size));
    if (/json/i.test(type(a)) || /^\s*[[{]/.test(a.body)) { try { return JSON.stringify(JSON.parse(a.body), null, 2); } catch { /* shown as it came */ } }
    return a.body;
}
const size = (n) => (n < 1024 ? `${n} B` : n < 1048576 ? `${(n / 1024).toFixed(1)} KB` : `${(n / 1048576).toFixed(1)} MB`);

function renderAnswer() {
    const a = app.answer;
    ui.info.replaceChildren();
    if (app.busy) { ui.answer.replaceChildren(el('div', { className: 'empty', textContent: t('sending') })); return; }
    if (app.error) { ui.answer.replaceChildren(el('div', { className: 'pad bad text-select', textContent: app.error })); return; }
    if (!a) { ui.answer.replaceChildren(el('div', { className: 'empty', textContent: t('nothing') })); return; }
    ui.info.append(el('b', { className: a.status < 300 ? 'good' : a.status < 400 ? 'warn' : 'bad', textContent: `${a.status} ${a.statusText}` }), `   ${a.ms} ms   ${size(a.size)}`);
    if (app.answerTab === 'headers') {
        ui.answer.replaceChildren(el('table', { className: 'mono text-select', style: 'border-spacing:10px 3px' },
            ...a.headers.map((h) => el('tr', {}, el('td', { textContent: h[0], style: 'font-weight:600;vertical-align:top;white-space:nowrap' }), el('td', { textContent: h[1], style: 'word-break:break-all' })))));
        return;
    }
    const text = pretty(a);
    const cut = text.length > 400000;
    ui.answer.replaceChildren(el('pre', { className: 'mono pad text-select', style: 'margin:0;white-space:pre-wrap;word-break:break-word', textContent: cut ? text.slice(0, 400000) : text }),
        ...(cut ? [el('div', { className: 'empty', textContent: t('cut') })] : []));
}

function renderList() {
    const rows = [];
    const add = (name, list, remove) => {
        if (!list.length) return;
        rows.push(el('div', { className: 'group' }, t(name), el('span', { className: 'count', textContent: list.length })));
        for (const r of list) {
            const row = el('div', { className: 'row', title: `${r.method} ${r.url}`, tabIndex: 0 },
                el('b', { textContent: r.method, className: r.method === 'GET' ? 'good' : r.method === 'DELETE' ? 'bad' : 'warn', style: 'font-size:10px;width:44px;flex:none' }),
                el('span', { className: 'name', style: 'flex:1', textContent: r.url.replace(/^https?:\/\//, '') }),
                el('span', { className: 'actions' }, tool('Close', t('remove'), () => remove(r))));
            row.onclick = () => fill(r);
            row.ondblclick = () => { fill(r); send(); };
            row.onkeydown = (e) => { if (e.key === 'Enter' && e.target === row) fill(r); };
            rows.push(row);
        }
    };
    add('saved', app.saved, (r) => { app.saved = app.saved.filter((x) => x !== r); code18.storage.set('saved', app.saved); render(); });
    add('history', app.history, (r) => { app.history = app.history.filter((x) => x !== r); code18.storage.set('history', app.history); render(); });
    if (!rows.length) rows.push(el('div', { className: 'empty', textContent: t('list.empty') }));
    ui.list.replaceChildren(...rows);
}

function render() {
    ui.send.disabled = app.busy;
    for (const tab of ['headers', 'body']) {
        ui['tab-' + tab].classList.toggle('selected', app.tab === tab);
        ui[tab].hidden = app.tab !== tab;
        ui['answer-' + tab].classList.toggle('selected', app.answerTab === tab);
    }
    renderList();
    renderAnswer();
}

// ---------------------------------------------------------------- layout

ui.url.style.flex = '1';
for (const area of [ui.headers, ui.body]) area.style.cssText = 'flex:1;border:0;min-height:40px;padding:6px 8px';
const tabs = (prefix, set, ...rest) => el('div', { className: 'tabs' }, ...['headers', 'body'].map((tab) => (ui[prefix + tab] = el('button', { textContent: t('tab.' + tab), onclick: () => { set(tab); render(); } }))), el('span', { style: 'flex:1' }), ...rest);
const column = 'display:flex;flex-direction:column;min-width:0;min-height:0;';
const answerTabs = tabs('answer-', (tab) => { app.answerTab = tab; }, ui.info,
    tool('Copy', t('copy'), () => app.answer && !app.answer.binary && code18.clipboard.writeText(pretty(app.answer)).then(() => code18.ui.status(t('copied')))),
    tool('NewFile', t('open.editor'), () => app.answer && !app.answer.binary && code18.editor.openText(pretty(app.answer), /json/i.test(type(app.answer)) ? 'json' : /html/i.test(type(app.answer)) ? 'html' : /xml/i.test(type(app.answer)) ? 'xml' : 'plaintext')));
document.head.append(el('style', { textContent: `
    #main { display: grid; grid-template-columns: minmax(150px, 230px) minmax(180px, 1fr) minmax(200px, 1.3fr); flex: 1; min-height: 0; }
    #main > * + * { border-left: 1px solid var(--rule); }
    @media (max-width: 620px) { #main { grid-template-columns: 1fr; grid-template-rows: 90px 1fr 1.4fr; } #main > * + * { border-left: 0; border-top: 1px solid var(--rule); } }` }));
document.body.append(
    el('div', { className: 'bar', style: 'gap:5px' }, ui.method, ui.url, ui.send, tool('Save', t('save'), save), tool('TextFile', t('as.file'), asFile)),
    el('div', { id: 'main' }, el('div', { style: column }, ui.list), el('div', { style: column }, tabs('tab-', (tab) => { app.tab = tab; }), ui.headers, ui.body), el('div', { style: column }, answerTabs, ui.answer)));

code18.commands.register('send', async () => {
    const doc = await code18.editor.getDocument();
    const requests = doc ? parse(doc.text) : [];
    const r = requests.find((x) => doc.line >= x.from && doc.line <= x.to) || requests[0];
    if (!r) throw new Error(t('no.request'));
    const open = [...new Set((JSON.stringify([r.url, r.headers, r.body]).match(/\{\{\s*[\w-]+\s*\}\}/g) || []))];
    if (open.length) throw new Error(t('no.variable', open.join(', ')));
    fill(r);
    if (r.body) app.tab = 'body';
    await code18.panel.show();
    await send();
});
code18.commands.register('sample', () => code18.editor.openText(`@host = https://httpbin.org

### GET
GET {{host}}/get?name=code18
Accept: application/json

### POST
POST {{host}}/post
Content-Type: application/json

{
  "name": ".code 18",
  "year": 2018
}
`, 'http'));

render();
app.saved = await code18.storage.get('saved', []);
app.history = await code18.storage.get('history', []);
if (app.history[0]) fill(app.history[0]);
render();
