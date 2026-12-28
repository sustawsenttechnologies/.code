// What passwords, keys and tokens look like. Everything runs on this computer; a value that was found is never shown whole.
const RULES = [
    ['private-key', /-----BEGIN (?:(?:RSA|EC|DSA|OPENSSH|ENCRYPTED|PGP) )?PRIVATE KEY(?: BLOCK)?-----/g],
    ['aws', /\b((?:AKIA|ASIA)[A-Z0-9]{16})\b/g],
    ['github', /\b(gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{60,})\b/g],
    ['gitlab', /\b(glpat-[A-Za-z0-9_-]{20,})/g],
    ['slack', /\b(xox[abeprs]-[A-Za-z0-9-]{10,})|https:\/\/hooks\.slack\.com\/services\/([A-Za-z0-9/]{20,})/g],
    ['stripe', /\b((?:sk|rk)_live_[A-Za-z0-9]{20,})\b/g],
    ['google', /\b(AIza[A-Za-z0-9_-]{35})\b/g],
    ['npm', /\b(npm_[A-Za-z0-9]{36})\b/g],
    ['azure', /\bAccountKey=([A-Za-z0-9+/]{60,}={0,2})/g],
    ['sendgrid', /\b(SG\.[A-Za-z0-9_-]{16,}\.[A-Za-z0-9_-]{30,})/g],
    ['ai', /\b(sk-(?:ant-|proj-)?[A-Za-z0-9_-]{32,})\b/g],
    ['jwt', /\b(eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,})/g],
    ['url', /\b[a-z][a-z0-9+.-]*:\/\/[^\s:/@"'<>]+:([^\s:/@"'<>]{3,})@[^\s"'<>]+/gi],
    ['connection', /\b(?:Password|Pwd)\s*=\s*([^;"'\s<>]{4,})\s*;/gi],
    ['assigned', /(?:^|[^A-Za-z])(?:[\w.-]*?(?:password|passwd|secret|token|api[_-]?key|access[_-]?key|client[_-]?secret|auth[_-]?key))["']?\s*(?::|=>|:?=)\s*["'`]([^"'`\s]{8,})["'`]/gim],
    // KEY=value lines of .env files have no quotes.
    ['env', /^\s*(?:export\s+)?[A-Z0-9_]*(?:PASSWORD|PASSWD|SECRET|TOKEN|API_?KEY|ACCESS_?KEY|PRIVATE_?KEY)[A-Z0-9_]*\s*=\s*([^\s#"']{6,})\s*$/gm, /(^|\/)\.env[\w.-]*$|\.(env|properties|ini|cfg|conf)$/i],
];

/** Placeholders, variables and references are not secrets. */
const PLACEHOLDER = /^(?:\$|%|\{|<|\[|#|@|\*+|\.{3}|x{4,})|\$\{|\{\{|%\(|process\.env|os\.environ|getenv|example|sample|placeholder|change[_-]?me|your[_-]?|dummy|test(?:ing)?[_-]?(?:password|secret|token|key)?$|^(?:password|passwd|secret|token|undefined|null|none|true|false|localhost)$|^[a-z]+(?:[._-][a-z]+)*$/i;
const SKIP = /\.(png|jpe?g|gif|ico|bmp|webp|svg|pdf|zip|7z|gz|tar|rar|jar|war|exe|dll|pdb|so|dylib|class|o|obj|lib|a|wasm|ttf|otf|woff2?|mp[34]|wav|avi|mov|db|sqlite|bin|dat|code|code18|code18ext|map)$|(^|\/)(package-lock|npm-shrinkwrap|packages\.lock|composer)\.(json|lock)$|\.lock$|(^|\/)(node_modules|vendor|\.venv|venv|obj|target|dist)\/|\.min\.(js|css)$|(^|\/)(go\.sum|pnpm-lock\.yaml)$/i;

export const skipped = (path) => SKIP.test(path);

/** The start of the value, so it can be recognised, and its length. */
export const mask = (value) => (value.length <= 8 ? '*'.repeat(value.length) : `${value.slice(0, 4)}${'*'.repeat(8)} (${value.length})`);

/** A short fingerprint for the list of allowed values: the value itself is never stored. */
export async function fingerprint(rule, value) {
    const hash = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(`${rule}\n${value}`));
    return [...new Uint8Array(hash)].slice(0, 12).map((b) => b.toString(16).padStart(2, '0')).join('');
}

export function find(path, text) {
    const hits = [], taken = [];
    for (const [rule, pattern, only] of RULES) {
        if (only && !only.test(path)) continue;
        pattern.lastIndex = 0;
        for (let m; (m = pattern.exec(text));) {
            const value = m.slice(1).find((g) => g !== undefined) ?? m[0];
            if (rule !== 'private-key' && PLACEHOLDER.test(value)) continue;
            const at = m.index + Math.max(0, m[0].lastIndexOf(value));
            // The same place can match a general rule too: the exact one, which comes first, stays.
            if (taken.some(([from, to]) => at < to && at + value.length > from)) continue;
            taken.push([at, at + value.length]);
            const before = text.slice(0, at), line = before.split('\n').length;
            hits.push({ rule, value, line, column: at - before.lastIndexOf('\n') });
        }
    }
    return hits.sort((a, b) => a.line - b.line || a.column - b.column);
}

/** Files a .gitignore in the project root keeps out of Git; only plain names and simple patterns are understood. */
export function ignoredBy(gitignore) {
    const rules = gitignore.split(/\r?\n/).map((l) => l.trim()).filter((l) => l && !/^[#!]/.test(l)).map((l) => {
        const folder = l.endsWith('/'), rooted = l.replace(/\/$/, '').includes('/'), body = l.replace(/^\//, '').replace(/\/$/, '');
        const glob = body.replace(/[.+^${}()|[\]\\]/g, '\\$&').replace(/\*\*\/?/g, '\u0001').replace(/\*/g, '[^/]*').replace(/\?/g, '[^/]').replace(/\u0001/g, '(?:.*/)?');
        return new RegExp((rooted ? '^' : '(^|/)') + glob + (folder ? '/' : '($|/)'));
    });
    return (path) => rules.some((r) => r.test(path));
}
