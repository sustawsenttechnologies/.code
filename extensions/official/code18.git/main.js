// Git for .code 18: the changes of the open project, commits, branches and history, with the git of this computer.
const { t, icon } = code18;
const app = { top: '', branch: '', upstream: '', ahead: 0, behind: 0, files: [], tab: 'changes', busy: false, selected: '', log: [], logFile: '', open: '' };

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
/** A flat button with a sign instead of an icon: + and - for staging, arrows for pull and push. */
const sign = (text, title, run) => {
    const b = el('button', { className: 'tool sign', title, textContent: text, onclick: (e) => { e.stopPropagation(); run(); } });
    b.setAttribute('aria-label', title);
    return b;
};
document.head.append(el('style', { textContent: '.sign { font-size: 15px; line-height: 1; font-weight: 600; color: var(--heading); } .bar .sign { font-size: 13px; padding: 2px 6px; }' }));

// ---------------------------------------------------------------- git

class GitError extends Error { }

/** Paths are taken literally, optional locks and the file system monitor of the repository are off. */
async function git(args, options) {
    const base = ['--no-optional-locks', '--literal-pathspecs', '-c', 'core.fsmonitor=false', '-c', 'core.quotepath=false', '-c', 'color.ui=false'];
    const r = await code18.process.run('git', base.concat(app.top ? ['-C', app.top] : [], args), options);
    if (r.found === false) { app.missing = true; throw new GitError(t('git.missing')); }
    if (r.code !== 0) throw new GitError((r.stderr || r.stdout).trim() || `git: ${r.code}`);
    return r.stdout;
}

async function findRepository() {
    app.top = '';
    app.missing = false;
    if (!code18.project.root) return;
    try { app.top = (await git(['rev-parse', '--show-toplevel'])).trim(); }
    catch (e) { if (!(e instanceof GitError)) throw e; }
}

function parseStatus(out) {
    const files = [];
    const parts = out.split('\0');
    app.branch = app.upstream = '';
    app.ahead = app.behind = 0;
    app.empty = false;
    for (let i = 0; i < parts.length; i++) {
        const line = parts[i];
        if (line.startsWith('# branch.head ')) app.branch = line.slice(14);
        else if (line.startsWith('# branch.oid ')) app.empty = line.endsWith('(initial)');
        else if (line.startsWith('# branch.upstream ')) app.upstream = line.slice(18);
        else if (line.startsWith('# branch.ab ')) {
            const m = /\+(\d+) -(\d+)/.exec(line);
            if (m) { app.ahead = +m[1]; app.behind = +m[2]; }
        } else if (line[0] === '1' || line[0] === '2') {
            const fields = line.split(' ');
            const path = fields.slice(line[0] === '1' ? 8 : 9).join(' ');
            const from = line[0] === '2' ? parts[++i] : path;
            const [x, y] = fields[1];
            if (x !== '.') files.push({ path, from, state: x, group: 'staged' });
            if (y !== '.') files.push({ path, from: path, state: y, group: 'changes' });
        } else if (line[0] === 'u') files.push({ path: line.split(' ').slice(10).join(' '), state: '!', group: 'conflicts' });
        else if (line[0] === '?') files.push({ path: line.slice(2), state: '?', group: 'changes' });
    }
    return files;
}

let refreshing = null, again = false;
/** One status at a time; changes that arrive meanwhile lead to one more. */
function refresh() {
    if (refreshing) { again = true; return refreshing; }
    refreshing = (async () => {
        do {
            again = false;
            try {
                if (!app.top) await findRepository();
                if (app.top) app.files = parseStatus(await git(['status', '--porcelain=v2', '--branch', '-z', '--untracked-files=all']));
            } catch (e) {
                if (!(e instanceof GitError)) throw e;
                app.top = '';
                app.files = [];
            }
        } while (again);
        if (app.tab === 'history' && app.top) await loadLog();
        render();
    })().finally(() => { refreshing = null; });
    return refreshing;
}

/** An action of the user: the panel waits for it, and what Git says when it fails is shown in the panel. */
async function act(work, done) {
    if (app.busy) return false;
    app.busy = true;
    app.error = '';
    render();
    let ok = true;
    try {
        await work();
        if (done) code18.ui.status(done);
    } catch (e) {
        ok = false;
        app.error = e.message;
        await code18.panel.show();
    } finally { app.busy = false; }
    await code18.editor.reload();
    await refresh();
    return ok;
}

// ---------------------------------------------------------------- texts to compare

const show = (what) => git(['show', what]).catch((e) => { if (e instanceof GitError) return ''; throw e; });

/** The path in the open project of a path in the repository (the project can be a folder inside it), or null. */
function inProject(path) {
    const full = (app.top + '/' + path).replace(/\\/g, '/');
    const root = code18.project.root.replace(/\\/g, '/').replace(/\/$/, '') + '/';
    return full.toLowerCase().startsWith(root.toLowerCase()) ? full.slice(root.length) : null;
}
const inRepository = (path) => {
    const top = app.top.replace(/\\/g, '/').replace(/\/$/, '') + '/';
    const full = path.replace(/\\/g, '/');
    return full.toLowerCase().startsWith(top.toLowerCase()) ? full.slice(top.length) : null;
};

async function diff(title, left, right, path) {
    if (left.includes('\0') || right.includes('\0')) { await code18.ui.message(t('binary', path)); return; }
    await code18.editor.showDiff({ key: 'diff', title, left, right, language: path });
}

async function compareFile(f) {
    const name = f.path.split('/').pop();
    if (f.group === 'staged') {
        await diff(`${name} - ${t('group.staged')}`, f.state === 'A' ? '' : await show('HEAD:' + f.from), f.state === 'D' ? '' : await show(':' + f.path), f.path);
        return;
    }
    const local = inProject(f.path);
    if (local === null) { await code18.ui.message(t('outside')); return; }
    const right = f.state === 'D' ? '' : await code18.project.readText(local);
    const left = f.state === '?' ? '' : await show((f.group === 'conflicts' ? ':2:' : ':') + f.path);
    await diff(`${name} - ${t('group.changes')}`, left, right, f.path);
}

// ---------------------------------------------------------------- actions

const stage = (paths) => act(() => git(['add', '-A', '--'].concat(paths)));
const unstage = (paths) => act(() => (app.empty ? git(['rm', '--cached', '-r', '-q', '--'].concat(paths)) : git(['reset', '-q', 'HEAD', '--'].concat(paths))));
async function discard(files) {
    if (!await code18.ui.confirm(files.length === 1 ? t('discard.one', files[0].path) : t('discard.many', files.length))) return;
    const fresh = files.filter((f) => f.state === '?').map((f) => f.path), known = files.filter((f) => f.state !== '?').map((f) => f.path);
    await act(async () => {
        if (known.length) await git(['restore', '--worktree', '--'].concat(known));
        if (fresh.length) await git(['clean', '-f', '-q', '--'].concat(fresh));
    });
}

async function commit() {
    const message = ui.message.value.trim();
    if (!message) { ui.message.focus(); return; }
    if (app.files.some((f) => f.group === 'conflicts')) { app.error = t('conflicts.first'); render(); return; }
    const all = !app.files.some((f) => f.group === 'staged') && !ui.amend.checked;
    const ok = await act(async () => {
        if (all) await git(['add', '-A']);
        await git(['commit', '-F', '-'].concat(ui.amend.checked ? ['--amend'] : []), { input: message, timeout: 300 });
    }, t('committed'));
    if (!ok) return;
    ui.message.value = '';
    ui.amend.checked = false;
    render();
}

const pull = () => act(() => git(['pull', '--no-edit'], { timeout: 600 }), t('done'));
const push = () => act(async () => {
    if (app.upstream) { await git(['push'], { timeout: 600 }); return; }
    const remotes = (await git(['remote'])).split('\n').filter(Boolean);
    if (!remotes.length) throw new GitError(t('no.remote'));
    await git(['push', '-u', remotes.includes('origin') ? 'origin' : remotes[0], app.branch], { timeout: 600 });
}, t('done'));

async function loadBranches() {
    const list = (await git(['for-each-ref', '--sort=-committerdate', '--format=%(refname:short)', 'refs/heads'])).split('\n').filter(Boolean);
    if (!list.includes(app.branch)) list.unshift(app.branch);
    ui.branch.replaceChildren(...list.map((b) => el('option', { value: b, textContent: b, selected: b === app.branch })), el('option', { value: '\0new', textContent: t('branch.new') }));
}

async function switchBranch() {
    const name = ui.branch.value;
    if (name === '\0new') {
        ui.branch.value = app.branch;
        ui.newBranch.hidden = false;
        ui.newName.focus();
        return;
    }
    if (name !== app.branch) await act(() => git(['switch', name], { timeout: 300 }), t('done'));
}

async function createBranch() {
    const name = ui.newName.value.trim().replace(/\s+/g, '-');
    if (!name || name.startsWith('-')) return;
    if (await act(() => git(['switch', '-c', name]), t('done'))) { ui.newName.value = ''; ui.newBranch.hidden = true; }
}

// ---------------------------------------------------------------- history

async function loadLog() {
    if (app.empty) { app.log = []; return; }
    const out = await git(['log', '-n', '200', '--date=iso-strict', '--pretty=format:%H%x1f%an%x1f%ad%x1f%s%x1f%D%x1e'].concat(app.logFile ? ['--follow', '--', app.logFile] : []));
    app.log = out.split('\x1e').map((r) => r.trim()).filter(Boolean).map((r) => {
        const [id, author, date, subject, refs] = r.split('\x1f');
        return { id, author, date: new Date(date), subject, refs };
    });
}

async function openCommit(c) {
    app.open = app.open === c.id ? '' : c.id;
    if (app.open && !c.files) {
        const out = await git(['diff-tree', '--root', '--no-commit-id', '-r', '-M', '-m', '--first-parent', '--name-status', '-z', c.id]);
        const parts = out.split('\0');
        c.files = [];
        for (let i = 0; i < parts.length - 1;) {
            const state = parts[i++][0], from = parts[i++];
            c.files.push({ state, from, path: state === 'R' || state === 'C' ? parts[i++] : from });
        }
    }
    render();
}

async function compareCommit(c, f) {
    await diff(`${f.path.split('/').pop()} (${c.id.slice(0, 7)})`, f.state === 'A' ? '' : await show(`${c.id}^:${f.from}`), f.state === 'D' ? '' : await show(`${c.id}:${f.path}`), f.path);
}

async function showHistory(file) {
    app.logFile = file || '';
    app.tab = 'history';
    await loadLog();
    render();
}

// ---------------------------------------------------------------- panel

const ui = {
    branch: el('select', { title: t('branch'), onfocus: () => loadBranches().catch(fail), onchange: () => switchBranch() }),
    newBranch: el('div', { className: 'bar', hidden: true }),
    newName: el('input', { placeholder: t('branch.name'), onkeydown: (e) => { if (e.key === 'Enter') createBranch(); if (e.key === 'Escape') ui.newBranch.hidden = true; } }),
    message: el('textarea', { rows: 3, placeholder: t('message'), onkeydown: (e) => { if (e.key === 'Enter' && e.ctrlKey) { e.preventDefault(); commit(); } } }),
    amend: el('input', { type: 'checkbox', onchange: async () => {
        if (ui.amend.checked && !ui.message.value.trim()) ui.message.value = (await git(['log', '-1', '--pretty=%B']).catch(() => '')).trim();
        render();
    } }),
    commit: el('button', { className: 'accent', onclick: commit }),
    bar: el('div', { className: 'bar' }),
    tabs: el('div', { className: 'tabs' }),
    box: el('div', { className: 'pad' }),
    error: el('div', { className: 'pad bad text-select', style: 'white-space:pre-wrap;max-height:160px;overflow:auto;flex:none' }),
    list: el('div', { className: 'scroll' }),
};
const fail = (e) => { app.error = e.message; render(); };
ui.pull = sign('\u2193', t('pull'), pull);
ui.push = sign('\u2191', t('push'), push);
ui.newName.style.flex = '1';
ui.branch.style.cssText = 'flex:1;margin:0 3px';
ui.bar.append(ui.branch, ui.pull, ui.push, tool('Refresh', t('refresh'), () => { app.error = ''; app.top = ''; refresh(); }));
ui.newBranch.append(ui.newName, el('button', { textContent: t('create'), onclick: createBranch }));
ui.box.append(ui.message, el('div', { style: 'display:flex;align-items:center;gap:8px;margin-top:6px' }, ui.commit, el('label', { style: 'display:flex;gap:4px;align-items:center' }, ui.amend, t('amend'))));
for (const tab of ['changes', 'history'])
    ui.tabs.append(ui['tab-' + tab] = el('button', { textContent: t('tab.' + tab), onclick: () => { app.tab = tab; app.logFile = ''; (tab === 'history' ? loadLog() : Promise.resolve()).then(render, fail); } }));
document.body.append(ui.bar, ui.newBranch, ui.tabs, ui.box, ui.error, ui.list);

const letters = { M: ['M', 'warn'], T: ['M', 'warn'], A: ['A', 'good'], D: ['D', 'bad'], R: ['R', 'good'], C: ['C', 'good'], '?': ['U', 'good'], '!': ['!', 'bad'] };

function row(f, key, click, open, actions) {
    const slash = f.path.lastIndexOf('/');
    const [letter, colour] = letters[f.state] || [f.state, 'muted'];
    const r = el('div', { className: 'row' + (app.selected === key ? ' selected' : ''), title: f.from && f.from !== f.path ? `${f.from} -> ${f.path}` : f.path, tabIndex: 0 },
        el('span', { className: colour, textContent: letter, style: 'width:12px;font-weight:600;text-align:center;flex:none' }),
        el('span', { className: 'name', textContent: f.path.slice(slash + 1) }),
        el('span', { className: 'detail', textContent: slash > 0 ? f.path.slice(0, slash) : '' }),
        actions && el('span', { className: 'actions' }, ...actions));
    const run = () => { app.selected = key; render(); click().catch(fail); };
    r.onclick = run;
    r.onkeydown = (e) => { if (e.key === 'Enter' && e.target === r) run(); };
    if (open) r.ondblclick = open;
    return r;
}

const openFile = (f) => {
    const path = inProject(f.path);
    if (path !== null && f.state !== 'D') code18.editor.open(path).catch(fail);
};

function group(name, files, actions) {
    return el('div', { className: 'group' }, t('group.' + name), el('span', { className: 'count', textContent: files.length }), el('span', { className: 'space' }), ...actions);
}

function renderChanges() {
    const by = (g) => app.files.filter((f) => f.group === g);
    const staged = by('staged'), changes = by('changes'), conflicts = by('conflicts');
    const rows = [];
    if (conflicts.length) rows.push(group('conflicts', conflicts, []),
        ...conflicts.map((f) => row(f, 'c' + f.path, async () => openFile(f), null, [sign('+', t('stage'), () => stage([f.path]))])));
    if (staged.length) rows.push(group('staged', staged, [sign('\u2212', t('unstage'), () => unstage(staged.map((f) => f.path)))]),
        ...staged.map((f) => row(f, 's' + f.path, () => compareFile(f), () => openFile(f), [sign('\u2212', t('unstage'), () => unstage([f.path].concat(f.from !== f.path ? [f.from] : [])))])));
    if (changes.length) rows.push(group('changes', changes, [tool('Undo', t('discard'), () => discard(changes)), sign('+', t('stage'), () => stage(changes.map((f) => f.path)))]),
        ...changes.map((f) => row(f, 'w' + f.path, () => compareFile(f), () => openFile(f), [tool('Undo', t('discard'), () => discard([f])), sign('+', t('stage'), () => stage([f.path]))])));
    if (!rows.length) rows.push(el('div', { className: 'empty', textContent: t('clean') }));
    ui.list.replaceChildren(...rows);
}

function renderHistory() {
    const when = new Intl.DateTimeFormat(code18.language, { dateStyle: 'medium', timeStyle: 'short' });
    const rows = [];
    if (app.logFile) rows.push(el('div', { className: 'group' }, app.logFile.split('/').pop(), el('span', { className: 'space' }), tool('Close', t('tab.history'), () => showHistory('').catch(fail))));
    for (const c of app.log) {
        const r = el('div', { className: 'row' + (app.open === c.id ? ' selected' : ''), title: `${c.id}\n${c.author}\n${when.format(c.date)}\n\n${c.subject}`, tabIndex: 0, style: 'flex-direction:column;align-items:stretch;gap:0;padding:4px 10px' },
            el('div', { className: 'name', textContent: c.subject }),
            el('div', { className: 'detail', textContent: `${c.id.slice(0, 7)}  ${c.author}  ${when.format(c.date)}${c.refs ? '  ' + c.refs : ''}` }));
        r.onclick = () => openCommit(c).catch(fail);
        r.onkeydown = (e) => { if (e.key === 'Enter') openCommit(c).catch(fail); };
        rows.push(r);
        if (app.open === c.id) for (const f of c.files || []) {
            const line = row(f, c.id + f.path, () => compareCommit(c, f));
            line.style.paddingLeft = '24px';
            rows.push(line);
        }
    }
    if (!app.log.length) rows.push(el('div', { className: 'empty', textContent: t('history.empty') }));
    ui.list.replaceChildren(...rows);
}

function render() {
    const scroll = ui.list.scrollTop;
    const repo = !!app.top;
    for (const part of [ui.bar, ui.tabs]) part.hidden = !repo;
    ui.box.hidden = !repo || app.tab !== 'changes';
    if (!repo) ui.newBranch.hidden = true;
    ui.error.hidden = !app.error;
    ui.error.textContent = app.error || '';
    for (const tab of ['changes', 'history']) ui['tab-' + tab].classList.toggle('selected', app.tab === tab);
    if (!repo) {
        const missing = app.missing, folder = code18.project.root;
        ui.list.replaceChildren(el('div', { className: 'empty' }, el('p', { textContent: t(missing ? 'git.missing' : folder ? 'no.repository' : 'no.folder') }),
            !missing && folder && el('button', { className: 'accent', textContent: t('init'), disabled: app.busy, onclick: () => act(() => git(['init', '-b', 'main']), t('done')) }),
            missing && el('a', { href: 'https://git-scm.com/downloads/win', textContent: 'git-scm.com' })));
        code18.ui.statusBar('');
        return;
    }
    if (document.activeElement !== ui.branch) ui.branch.replaceChildren(el('option', { textContent: app.branch, value: app.branch }));
    ui.pull.textContent = '\u2193' + (app.behind || '');
    ui.push.textContent = '\u2191' + (app.ahead || '');
    const sync = [app.behind ? '\u2193' + app.behind : '', app.ahead ? '\u2191' + app.ahead : ''].join(' ').trim();
    const staged = app.files.some((f) => f.group === 'staged');
    ui.commit.textContent = staged || ui.amend.checked ? t('commit') : t('commit.all');
    ui.commit.disabled = app.busy || (!app.files.length && !ui.amend.checked);
    ui.pull.disabled = ui.push.disabled = ui.branch.disabled = app.busy;
    ui.list.style.opacity = app.busy ? .6 : 1;
    if (app.tab === 'history') renderHistory(); else renderChanges();
    ui.list.scrollTop = scroll;
    const files = new Set(app.files.map((f) => f.path)).size;
    code18.ui.statusBar(app.branch + (files ? `  \u00B1${files}` : '') + (sync ? '  ' + sync : ''), 'Git', 'commit');
}

// ---------------------------------------------------------------- editor

/** The file a right-click menu was opened on, else the one in the editor, as a path in the repository. */
async function target(args) {
    if (!app.top) await refresh();
    if (!app.top) throw new Error(t('no.repository'));
    const path = args.path || (await code18.editor.getDocument())?.path;
    const inside = path && inRepository(path);
    if (!inside) throw new Error(t('outside'));
    return inside;
}

code18.commands.register('commit', async () => { app.tab = 'changes'; render(); await code18.panel.show(); ui.message.focus(); await refresh(); });
code18.commands.register('pull', async () => { await refresh(); await pull(); });
code18.commands.register('push', async () => { await refresh(); await push(); });
code18.commands.register('compare', async (args) => {
    const path = await target(args), local = inProject(path);
    if (args.isFolder || local === null) throw new Error(t('outside'));
    await diff(`${path.split('/').pop()} - HEAD`, await show('HEAD:' + path), await code18.project.readText(local), path);
});
code18.commands.register('history', async (args) => { const path = await target(args); await code18.panel.show(); await showHistory(path); });
code18.project.onDidOpen(() => { app.top = ''; app.error = ''; app.log = []; app.logFile = ''; refresh(); });
code18.project.onDidChange(() => refresh());
code18.editor.onDidSave(() => refresh());
render();
refresh();
