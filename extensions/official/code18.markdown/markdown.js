// Markdown (CommonMark basics and the additions of GitHub: tables, task lists, strikethrough, bare links, alerts) as DOM
// elements. Text is never put into the page as HTML; the HTML a file contains goes through a list of allowed elements.
const ALLOWED = new Set(['A', 'ABBR', 'B', 'BLOCKQUOTE', 'BR', 'CENTER', 'CODE', 'DD', 'DEL', 'DETAILS', 'DIV', 'DL', 'DT', 'EM', 'FIGCAPTION', 'FIGURE', 'H1', 'H2', 'H3', 'H4', 'H5', 'H6',
    'HR', 'I', 'IMG', 'INS', 'KBD', 'LI', 'MARK', 'OL', 'P', 'PICTURE', 'PRE', 'Q', 'S', 'SAMP', 'SMALL', 'SPAN', 'STRONG', 'SUB', 'SUMMARY', 'SUP', 'TABLE', 'TBODY', 'TD', 'TFOOT', 'TH', 'THEAD', 'TR', 'U', 'UL', 'VAR']);
const ATTRIBUTES = new Set(['align', 'alt', 'colspan', 'height', 'href', 'id', 'open', 'rowspan', 'start', 'title', 'width']);
const DROPPED = new Set(['SCRIPT', 'STYLE', 'IFRAME', 'OBJECT', 'EMBED', 'TEMPLATE', 'NOSCRIPT', 'SVG', 'MATH', 'FORM', 'TITLE', 'TEXTAREA']);

const make = (tag, line) => {
    const e = document.createElement(tag);
    if (line !== undefined) e.dataset.line = line + 1;
    return e;
};
const safe = (href) => (/^(https?:|mailto:|#|\/|\.)/i.test(href) || !/^[a-z][a-z0-9+.-]*:/i.test(href) ? href : '#');

function clean(node, into) {
    for (const child of node.childNodes) {
        if (child.nodeType === 3) { into.append(child.data); continue; }
        if (child.nodeType !== 1 || DROPPED.has(child.tagName.toUpperCase())) continue;
        const tag = child.tagName.toUpperCase();
        if (!ALLOWED.has(tag)) { clean(child, into); continue; }
        const e = document.createElement(tag);
        for (const a of child.attributes) {
            if (tag === 'IMG' && a.name === 'src') e.dataset.src = a.value;
            else if (ATTRIBUTES.has(a.name)) e.setAttribute(a.name, a.name === 'href' ? safe(a.value) : a.value);
        }
        clean(child, e);
        into.append(e);
    }
}
function html(text, into) { clean(new DOMParser().parseFromString(text, 'text/html').body, into); }

// ---------------------------------------------------------------- text in a line

const PUNCTUATION = /[!-/:-@[-`{-~]/;

function inline(text, into, refs) {
    let plain = '';
    const flush = () => { if (plain) { into.append(plain); plain = ''; } };
    const add = (e) => { flush(); into.append(e); };
    const wrap = (tag, inner) => { const e = make(tag); inline(inner, e, refs); add(e); };
    let i = 0;
    while (i < text.length) {
        const c = text[i], rest = text.slice(i);
        let m;
        if (c === '\\' && PUNCTUATION.test(text[i + 1] || '')) { plain += text[i + 1]; i += 2; continue; }
        if (c === '\\' && text[i + 1] === '\n') { add(make('br')); i += 2; continue; }
        if (c === '`' && (m = /^(`+)([\s\S]*?[^`])\1(?!`)/.exec(rest))) {
            const e = make('code');
            e.textContent = m[2].replace(/\n/g, ' ').replace(/^ (.*[^ ].*) $/, '$1');
            add(e); i += m[0].length; continue;
        }
        if (c === '&' && (m = /^&(?:#\d{1,7}|#x[\da-f]{1,6}|[a-z][a-z\d]{1,31});/i.exec(rest))) {
            plain += new DOMParser().parseFromString(m[0], 'text/html').body.textContent; i += m[0].length; continue;
        }
        if (c === '!' && (m = /^!\[((?:[^\]\\]|\\.)*)\]\(\s*<?((?:[^\s()<>]|\([^\s()]*\))*)>?(?:\s+["'(]([^"')]*)["')])?\s*\)/.exec(rest))) {
            const e = make('img'); e.alt = m[1]; e.dataset.src = m[2]; if (m[3]) e.title = m[3];
            add(e); i += m[0].length; continue;
        }
        if (c === '[') {
            const label = bracket(rest);
            if (label !== null) {
                const after = rest.slice(label.length + 2);
                let href = null, title = '', length = label.length + 2;
                if ((m = /^\(\s*<?((?:[^\s()<>]|\([^\s()]*\))*)>?(?:\s+["'(]([^"')]*)["')])?\s*\)/.exec(after))) { href = m[1]; title = m[2] || ''; length += m[0].length; }
                else if ((m = /^\[([^\]]*)\]/.exec(after)) && refs[(m[1] || label).toLowerCase()]) { [href, title] = refs[(m[1] || label).toLowerCase()]; length += m[0].length; }
                else if (refs[label.toLowerCase()]) [href, title] = refs[label.toLowerCase()];
                if (href !== null) {
                    const e = make('a'); e.setAttribute('href', safe(href)); if (title) e.title = title;
                    inline(label, e, refs); add(e); i += length; continue;
                }
            }
        }
        if (c === '<') {
            if ((m = /^<((?:https?:\/\/|mailto:)[^\s<>]+)>/i.exec(rest))) { link(m[1], m[1]); i += m[0].length; continue; }
            if ((m = /^<!--[\s\S]*?-->/.exec(rest))) { flush(); i += m[0].length; continue; }
            if ((m = /^<(img|br|hr)\b[^>]*>/i.exec(rest))) { flush(); html(m[0], into); i += m[0].length; continue; }
            if ((m = /^<([a-z][a-z0-9]*)\b[^>]*>([\s\S]*?)<\/\1>/i.exec(rest))) {
                flush();
                const box = make('div');
                html(m[0].slice(0, m[0].indexOf('>') + 1) + '</' + m[1] + '>', box);
                if (box.firstElementChild) { inline(m[2], box.firstElementChild, refs); into.append(box.firstElementChild); }
                i += m[0].length; continue;
            }
        }
        if ((c === '*' || c === '_') && (c === '*' || !/\w/.test(text[i - 1] || ''))) {
            const word = c === '_' ? '(?!\\w)' : '';
            if ((m = new RegExp(`^\\${c}{3}(?=\\S)([\\s\\S]*?\\S)\\${c}{3}${word}`).exec(rest))) { const e = make('strong'); const em = make('em'); inline(m[1], em, refs); e.append(em); add(e); i += m[0].length; continue; }
            if ((m = new RegExp(`^\\${c}{2}(?=\\S)([\\s\\S]*?\\S\\${c}?)\\${c}{2}${word}`).exec(rest))) { wrap('strong', m[1]); i += m[0].length; continue; }
            if ((m = new RegExp(`^\\${c}(?=[^\\s\\${c}])((?:\\${c}{2}[\\s\\S]*?\\${c}{2}|[^\\${c}])*?[^\\s\\${c}]|[^\\s\\${c}])\\${c}${word}`).exec(rest))) { wrap('em', m[1]); i += m[0].length; continue; }
        }
        if (c === '~' && (m = /^~~(?=\S)([\s\S]*?\S)~~/.exec(rest))) { wrap('del', m[1]); i += m[0].length; continue; }
        if (c === 'h' && !/\w/.test(text[i - 1] || '') && (m = /^https?:\/\/[^\s<]+[^\s<.,:;"'!?)\]*_~]/i.exec(rest))) { link(m[0], m[0]); i += m[0].length; continue; }
        if (c === '\n') { if (/ {2,}$/.test(plain)) { plain = plain.trimEnd(); add(make('br')); } else plain += ' '; i++; continue; }
        plain += c;
        i++;
    }
    flush();
    function link(href, label) { const e = make('a'); e.setAttribute('href', safe(href)); e.textContent = label; add(e); }
}

/** The text between a [ and its matching ], or null. */
function bracket(s) {
    let depth = 0;
    for (let i = 0; i < s.length; i++) {
        if (s[i] === '\\') i++;
        else if (s[i] === '[') depth++;
        else if (s[i] === ']' && --depth === 0) return s.slice(1, i);
    }
    return null;
}

// ---------------------------------------------------------------- blocks

const LIST = /^( {0,3})([-*+]|\d{1,9}[.)])(\s+|$)/;
const RULE = /^ {0,3}([-*_])(?:\s*\1){2,}\s*$/;
const TABLE = /^\s*\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?\s*$/;
const cells = (line) => {
    const out = [];
    let cell = '', code = false;
    const s = line.trim().replace(/^\|/, '');
    for (let i = 0; i < s.length; i++) {
        if (s[i] === '\\' && s[i + 1] === '|') { cell += '|'; i++; } else if (s[i] === '|' && !code) { out.push(cell.trim()); cell = ''; } else { if (s[i] === '`') code = !code; cell += s[i]; }
    }
    if (cell.trim()) out.push(cell.trim());
    return out;
};

function blocks(lines, base, into, refs, ids, tight) {
    let i = 0;
    const startsBlock = (l) => /^ {0,3}(#{1,6}\s|>|```|~~~)/.test(l) || RULE.test(l) || (LIST.test(l) && !/^ {0,3}\d/.test(l)) || /^ {0,3}1[.)]\s/.test(l);
    while (i < lines.length) {
        const line = lines[i];
        let m;
        if (!line.trim()) { i++; continue; }
        if ((m = /^( {0,3})(`{3,}|~{3,})\s*([^`]*)$/.exec(line))) {
            const start = i++, code = [];
            while (i < lines.length && !new RegExp(`^ {0,3}\\${m[2][0]}{${m[2].length},}\\s*$`).test(lines[i])) code.push(lines[i++].replace(new RegExp(`^ {0,${m[1].length}}`), ''));
            i++;
            const pre = make('pre', base + start), c = make('code');
            c.textContent = code.join('\n');
            pre.append(c); into.append(pre); continue;
        }
        if (/^ {4}/.test(line)) {
            const start = i, code = [];
            while (i < lines.length && (/^ {4}/.test(lines[i]) || !lines[i].trim())) code.push(lines[i++].slice(4));
            const pre = make('pre', base + start), c = make('code');
            c.textContent = code.join('\n').trimEnd();
            pre.append(c); into.append(pre); continue;
        }
        if ((m = /^ {0,3}(#{1,6})\s+(.*?)\s*#*\s*$/.exec(line))) { heading(m[1].length, m[2], i); i++; continue; }
        if (RULE.test(line)) { into.append(make('hr', base + i)); i++; continue; }
        if (/^ {0,3}>/.test(line)) {
            const start = i, inner = [];
            while (i < lines.length && lines[i].trim() && (/^ {0,3}>/.test(lines[i]) || !startsBlock(lines[i]))) inner.push(lines[i++].replace(/^ {0,3}> ?/, ''));
            const quote = make('blockquote', base + start);
            const alert = /^\[!(NOTE|TIP|IMPORTANT|WARNING|CAUTION)\]\s*$/i.exec(inner[0]);
            if (alert) { quote.className = alert[1].toLowerCase(); inner[0] = ''; }
            blocks(inner, base + start, quote, refs, ids); into.append(quote); continue;
        }
        if ((m = LIST.exec(line))) { i = list(m, i); continue; }
        if (line.includes('|') && TABLE.test(lines[i + 1] || '') && cells(line).length === cells(lines[i + 1]).length) { i = table(i); continue; }
        if (/^ {0,3}<(?:!--|\/?(?:address|article|aside|blockquote|center|details|div|dl|dt|dd|figure|figcaption|h[1-6]|hr|img|li|ol|p|picture|pre|section|summary|table|tbody|td|th|thead|tr|ul)\b)/i.test(line)) { i = markup(i); continue; }
        const start = i, text = [];
        while (i < lines.length && lines[i].trim() && (i === start || !startsBlock(lines[i]))) {
            if (i > start && (m = /^ {0,3}(=+|-+)\s*$/.exec(lines[i]))) { heading(m[1][0] === '=' ? 1 : 2, text.join('\n'), start); text.length = 0; i++; break; }
            text.push(lines[i++].replace(/^\s+/, ''));
        }
        if (!text.length) continue;
        const p = tight ? document.createDocumentFragment() : make('p', base + start);
        inline(text.join('\n').trimEnd(), p, refs);
        into.append(p);
    }

    function heading(level, text, at) {
        const h = make('h' + level, base + at);
        inline(text, h, refs);
        let id = h.textContent.toLowerCase().replace(/[^\p{L}\p{N}\s_-]/gu, '').trim().replace(/\s/g, '-');
        const n = ids.get(id) || 0;
        ids.set(id, n + 1);
        if (n) id += '-' + n;
        h.id = id;
        into.append(h);
    }

    function list(first, at) {
        const ordered = /\d/.test(first[2]), kind = first[2].slice(-1);
        const e = make(ordered ? 'ol' : 'ul', base + at);
        if (ordered && parseInt(first[2], 10) !== 1) e.start = parseInt(first[2], 10);
        const items = [];
        let loose = false, n = at;
        while (n < lines.length) {
            const m = LIST.exec(lines[n]);
            if (!m || /\d/.test(m[2]) !== ordered || m[2].slice(-1) !== kind || RULE.test(lines[n])) break;
            const indent = m[1].length + m[2].length + (m[3].length > 4 || !m[3].length ? 1 : m[3].length);
            const item = { at: n, lines: [lines[n].slice(indent)] };
            n++;
            while (n < lines.length) {
                const l = lines[n];
                if (!l.trim()) {
                    let next = n;
                    while (next < lines.length && !lines[next].trim()) next++;
                    if (next >= lines.length || !(/^\s*/.exec(lines[next])[0].length >= indent)) { if (next < lines.length && LIST.test(lines[next])) loose = true; break; }
                    loose = true;
                    item.lines.push('');
                    n++;
                } else if (/^\s*/.exec(l)[0].length >= indent) { item.lines.push(l.slice(indent)); n++; } else if (!startsBlock(l) && item.lines[item.lines.length - 1].trim()) { item.lines.push(l.trim()); n++; } else break;
            }
            items.push(item);
            while (n < lines.length && !lines[n].trim() && LIST.test(lines[n + 1] || '')) n++;
        }
        for (const item of items) {
            const li = make('li', base + item.at);
            const task = /^\[([ xX])\]\s+/.exec(item.lines[0]);
            if (task) {
                item.lines[0] = item.lines[0].slice(task[0].length);
                li.className = 'task';
                const box = make('input'); box.type = 'checkbox'; box.disabled = true; box.checked = task[1] !== ' ';
                if (box.checked) box.setAttribute('checked', '');
                li.append(box, ' ');
            }
            blocks(item.lines, base + item.at, li, refs, ids, !loose);
            e.append(li);
        }
        into.append(e);
        return n;
    }

    function table(at) {
        const e = make('table', base + at), head = make('thead'), body = make('tbody'), row = make('tr');
        const align = cells(lines[at + 1]).map((c) => (/^:-+:$/.test(c) ? 'center' : /-:$/.test(c) ? 'right' : ''));
        const fill = (tr, tag, line) => {
            const values = cells(line);
            align.forEach((a, k) => { const c = make(tag); if (a) c.align = a; inline(values[k] || '', c, refs); tr.append(c); });
        };
        fill(row, 'th', lines[at]);
        head.append(row); e.append(head, body);
        let n = at + 2;
        for (; n < lines.length && lines[n].includes('|') && lines[n].trim(); n++) { const tr = make('tr', base + n); fill(tr, 'td', lines[n]); body.append(tr); }
        into.append(e);
        return n;
    }

    /** HTML up to the next empty line, or to the end of its element when Markdown with empty lines is inside. */
    function markup(at) {
        const open = /^ {0,3}<([a-z][a-z0-9]*)/i.exec(lines[at]);
        let n = at;
        if (/^ {0,3}<!--/.test(lines[at])) { while (n < lines.length && !lines[n].includes('-->')) n++; return n + 1; }
        while (n < lines.length && lines[n].trim()) n++;
        const text = lines.slice(at, n).join('\n');
        if (!open || /^(img|hr|br)$/i.test(open[1])) { html(text, into); return n; }
        const count = (s, re) => (s.match(re) || []).length;
        const opened = new RegExp(`<${open[1]}\\b`, 'gi'), closed = new RegExp(`</${open[1]}>`, 'gi');
        let depth = count(text, opened) - count(text, closed);
        if (depth <= 0) { html(text, into); return n; }
        const from = n;
        while (n < lines.length && depth > 0) { depth += count(lines[n], opened) - count(lines[n], closed); n++; }
        const box = make('div');
        html(text, box);
        const outer = box.querySelector(open[1]) || box;
        const inner = lines.slice(from, n);
        if (inner.length) inner[inner.length - 1] = inner[inner.length - 1].replace(new RegExp(`</${open[1]}>\\s*$`, 'i'), '');
        blocks(inner, base + from, outer, refs, ids);
        into.append(...box.childNodes);
        return n;
    }
}

export function render(text) {
    const lines = text.replace(/\r\n?/g, '\n').replace(/^\uFEFF/, '').split('\n').map((l) => l.replace(/^[ \t]+/, (s) => s.replace(/\t/g, '    ')));
    const refs = Object.create(null);
    let from = 0;
    // Front matter (--- at the very start) is data, not text.
    if (lines[0] === '---') { const end = lines.indexOf('---', 1); if (end > 0) from = end + 1; }
    let fence = false;
    for (let i = from; i < lines.length; i++) {
        if (/^ {0,3}(```|~~~)/.test(lines[i])) fence = !fence;
        const m = !fence && /^ {0,3}\[([^\]]+)\]:\s*<?([^\s>]+)>?(?:\s+["'(](.*)["')])?\s*$/.exec(lines[i]);
        if (m) { refs[m[1].toLowerCase()] = [m[2], m[3] || '']; lines[i] = ''; }
    }
    const out = document.createDocumentFragment();
    blocks(lines.slice(from), from, out, refs, new Map());
    return out;
}
