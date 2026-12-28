// Markdown Preview for .code 18: the Markdown file in the editor, rendered while it is typed.
import { render } from './markdown.js';
const { t, icon } = code18;

const el = (tag, props, ...children) => {
    const e = Object.assign(document.createElement(tag), props || {});
    e.append(...children);
    return e;
};
const title = el('span', { className: 'text' });
const page = el('div', { className: 'scroll text-select', id: 'page' });
document.head.append(el('link', { rel: 'stylesheet', href: '/preview.css' }));
document.body.append(el('div', { className: 'bar' }, title, el('span', { className: 'space' }),
    el('button', { className: 'tool', title: t('html'), onclick: () => html() }, icon('CodeFile'))), page);

let shown = null;
const images = new Map();

const folderOf = (path) => (path && path.includes('/') ? path.slice(0, path.lastIndexOf('/') + 1) : '');
/** "../img/a.png" next to docs/readme.md is img/a.png; null when it leaves the project. */
function join(folder, path) {
    const parts = path.startsWith('/') ? [] : folder.split('/').filter(Boolean);
    for (const p of path.split('/')) {
        if (p === '..') { if (!parts.length) return null; parts.pop(); } else if (p && p !== '.') parts.push(p);
    }
    return parts.join('/');
}

async function image(img, folder) {
    const source = img.dataset.src;
    const missing = () => img.replaceWith(el('span', { className: 'image', textContent: img.alt || source, title: source }));
    if (/^[a-z]+:/i.test(source)) { missing(); return; }       // the extension has no access to the internet
    const path = join(folder, decodeURIComponent(source.split(/[?#]/)[0]));
    const type = { png: 'image/png', jpg: 'image/jpeg', jpeg: 'image/jpeg', gif: 'image/gif', svg: 'image/svg+xml', webp: 'image/webp', bmp: 'image/bmp', ico: 'image/x-icon' }[(path || '').split('.').pop().toLowerCase()];
    if (!path || !type) { missing(); return; }
    try {
        if (!images.has(path)) images.set(path, code18.project.readBase64(path).then((data) => `data:${type};base64,${data}`));
        img.src = await images.get(path);
    } catch { images.delete(path); missing(); }
}

function update(doc, follow) {
    const same = shown && shown.path === doc.path && shown.name === doc.name;
    shown = { path: doc.path, name: doc.name, relative: doc.relative };
    title.textContent = doc.name;
    title.title = doc.relative || doc.name;
    const top = page.scrollTop;
    page.replaceChildren(render(doc.text));
    for (const img of page.querySelectorAll('img[data-src]')) image(img, folderOf(doc.relative));
    for (const pre of page.querySelectorAll('pre')) pre.append(el('button', { textContent: t('copy'), onclick: (e) => {
        code18.clipboard.writeText(pre.querySelector('code').textContent);
        e.target.textContent = t('copied');
        setTimeout(() => { e.target.textContent = t('copy'); }, 1500);
    } }));
    page.scrollTop = same ? top : 0;
    if (!same || !follow) return;
    // While typing, the part being written stays in view.
    let near = null;
    for (const e of page.querySelectorAll('[data-line]')) if (+e.dataset.line <= doc.line) near = e;
    if (!near) return;
    const box = near.getBoundingClientRect(), view = page.getBoundingClientRect();
    if (box.bottom < view.top || box.top > view.bottom - 24) near.scrollIntoView({ block: 'center' });
}

function empty() {
    title.textContent = '';
    page.replaceChildren(el('div', { className: 'empty', textContent: t('empty') }));
}

async function refresh(follow) {
    const doc = await code18.editor.getDocument();
    if (doc && doc.language === 'markdown') update(doc, follow);
    else if (!shown) empty();
}

async function html() {
    const doc = await code18.editor.getDocument();
    if (!doc || doc.language !== 'markdown') { code18.ui.status(t('empty')); return; }
    const box = el('div', {}, render(doc.text));
    for (const e of box.querySelectorAll('[data-line]')) e.removeAttribute('data-line');
    for (const img of box.querySelectorAll('img[data-src]')) { img.setAttribute('src', img.dataset.src); img.removeAttribute('data-src'); }
    const name = doc.name.replace(/\.[^.]+$/, '').replace(/[&<>]/g, '');
    await code18.editor.openText(`<!DOCTYPE html>\n<html>\n<head>\n<meta charset="utf-8">\n<title>${name}</title>\n<style>\nbody { font: 16px/1.6 "Segoe UI", sans-serif; max-width: 860px; margin: 32px auto; padding: 0 20px; color: #1e2a36; }\npre, code { font-family: Consolas, monospace; background: #f0f3f7; }\npre { padding: 12px; overflow: auto; }\ntable { border-collapse: collapse; }\nth, td { border: 1px solid #dde3ea; padding: 5px 10px; }\nblockquote { margin-left: 0; padding-left: 14px; border-left: 4px solid #2b7cd3; }\nimg { max-width: 100%; }\n</style>\n</head>\n<body>\n${box.innerHTML}\n</body>\n</html>\n`, 'html');
}

// Links to headings scroll, links to files of the project open them; web links are asked about by the editor.
page.addEventListener('click', (e) => {
    const a = e.target.closest('a[href]');
    if (!a) return;
    const href = a.getAttribute('href');
    if (href.startsWith('#')) {
        e.preventDefault();
        const id = decodeURIComponent(href.slice(1)).toLowerCase();
        [...page.querySelectorAll('[id]')].find((x) => x.id === id)?.scrollIntoView();
    } else if (!/^[a-z]+:/i.test(href)) {
        e.preventDefault();
        const path = join(folderOf(shown.relative), decodeURIComponent(href.split('#')[0]));
        if (path) code18.editor.open(path).catch((err) => code18.ui.status(err.message));
    }
});

code18.commands.register('preview', async (args) => {
    if (args.path && args.isFolder === false && code18.project.root) {
        const root = code18.project.root.replace(/[\\/]$/, '');
        if (args.path.toLowerCase().startsWith(root.toLowerCase())) await code18.editor.open(args.path.slice(root.length + 1));
    }
    await code18.panel.show();
    await refresh();
});
code18.commands.register('html', html);
code18.editor.onDidChange(() => refresh(true));
code18.editor.onDidActivate(() => refresh());
code18.editor.onDidSave(() => { images.clear(); refresh(); });
code18.panel.onDidShow(() => refresh());
empty();
refresh();
