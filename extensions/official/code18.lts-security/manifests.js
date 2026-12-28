// Reads which packages, in which versions, a project uses. Lock files give exact versions; where there is none, the
// version written in the project file is taken. Every reader returns [{ name, version, line }].
const lineAt = (text, index) => text.slice(0, index).split('\n').length;
const exact = (v) => /^[\^~=v\s]*(\d+(?:\.\d+)*(?:[-+.][0-9A-Za-z.-]+)?)$/.exec(String(v || '').trim())?.[1] || '';

function npmLock(text) {
    const lock = JSON.parse(text), out = [];
    const add = (name, version) => { if (name && /^\d/.test(version || '')) out.push({ name, version, line: 0 }); };
    if (lock.packages) {
        for (const [path, p] of Object.entries(lock.packages)) {
            if (!path || p.link) continue;
            const at = path.lastIndexOf('node_modules/');
            if (at >= 0) add(p.name || path.slice(at + 13), p.version);
        }
    } else {
        const walk = (deps) => { for (const [name, d] of Object.entries(deps || {})) { add(name, d.version); walk(d.dependencies); } };
        walk(lock.dependencies);
    }
    return out;
}

function yarnLock(text) {
    const out = [];
    const block = /^"?((?:@[^@/\s"]+\/)?[^@\s"]+)@[^\n]*:\n((?:[ \t]+[^\n]*\n?)+)/gm;
    for (let m; (m = block.exec(text));) {
        const v = /^\s+version:?\s+"?([^"\s]+)"?/m.exec(m[2]);
        if (v && !/@workspace:|@link:|@portal:/.test(m[0].split('\n')[0])) out.push({ name: m[1], version: v[1], line: lineAt(text, m.index) });
    }
    return out;
}

function pnpmLock(text) {
    const out = [], from = text.search(/^packages:/m);
    if (from < 0) return out;
    const part = text.slice(from), end = part.slice(9).search(/^\S/m);
    const body = end < 0 ? part : part.slice(0, end + 9);
    const row = /^ {2}['"]?\/?((?:@[^/@\s'"]+\/)?[^/@\s'"]+)[@/](\d[^:('"\s]*)[^\n]*:\s*(?:\{.*)?$/gm;
    for (let m; (m = row.exec(body));) out.push({ name: m[1], version: m[2], line: lineAt(text, from + m.index) });
    return out;
}

function packageJson(text) {
    const p = JSON.parse(text), out = [];
    for (const [name, v] of Object.entries({ ...p.dependencies, ...p.devDependencies, ...p.optionalDependencies })) {
        const version = exact(v);
        if (version) out.push({ name, version, line: lineAt(text, Math.max(0, text.indexOf(`"${name}"`))) });
    }
    return out;
}

/** [[package]] tables of Cargo.lock, poetry.lock, uv.lock and pdm.lock. */
function tomlPackages(text, registryOnly) {
    const out = [], block = /^\[\[package\]\]\s*\n([\s\S]*?)(?=^\[|(?![\s\S]))/gm;
    for (let m; (m = block.exec(text));) {
        const name = /^name\s*=\s*"([^"]+)"/m.exec(m[1]), version = /^version\s*=\s*"([^"]+)"/m.exec(m[1]);
        if (!name || !version || (registryOnly && !/^source\s*=\s*"(registry|sparse)\+/m.test(m[1]))) continue;
        out.push({ name: name[1], version: version[1], line: lineAt(text, m.index) + 1 });
    }
    return out;
}

function requirements(text) {
    return text.split('\n').map((l, i) => { const m = /^\s*([A-Za-z0-9][\w.-]*)\s*(?:\[[^\]]*\])?\s*===?\s*([0-9][\w.!+-]*)/.exec(l); return m && { name: m[1], version: m[2], line: i + 1 }; }).filter(Boolean);
}

function pipfileLock(text) {
    const lock = JSON.parse(text), out = [];
    for (const part of [lock.default, lock.develop]) for (const [name, p] of Object.entries(part || {})) { const v = exact(p.version); if (v) out.push({ name, version: v, line: lineAt(text, Math.max(0, text.indexOf(`"${name}"`))) }); }
    return out;
}

/** PackageReference, PackageVersion (Directory.Packages.props) and packages.config. */
function msbuild(text) {
    const out = [], tag = /<(?:PackageReference|PackageVersion|package)\s[^>]*>/gi;
    for (let m; (m = tag.exec(text));) {
        const name = /\b(?:Include|Update|id)\s*=\s*"([^"]+)"/i.exec(m[0]);
        let version = /\bVersion\s*=\s*"([^"]+)"/i.exec(m[0]);
        if (!version && !m[0].endsWith('/>')) version = /^\s*<Version>([^<]+)<\/Version>/i.exec(text.slice(m.index + m[0].length, m.index + m[0].length + 200));
        const v = version && exact(version[1].replace(/^\[([^,\]]+)\]$/, '$1'));
        if (name && v) out.push({ name: name[1], version: v, line: lineAt(text, m.index) });
    }
    return out;
}

function nugetLock(text) {
    const lock = JSON.parse(text), out = [];
    for (const target of Object.values(lock.dependencies || {})) for (const [name, d] of Object.entries(target)) if (d.resolved && d.type !== 'Project') out.push({ name, version: d.resolved, line: lineAt(text, Math.max(0, text.indexOf(`"${name}"`))) });
    return out;
}

function goMod(text) {
    const out = [];
    let block = false;
    text.split('\n').forEach((l, i) => {
        if (/^\s*require\s*\(/.test(l)) { block = true; return; }
        if (block && /^\s*\)/.test(l)) { block = false; return; }
        const m = (block ? /^\s*([^\s/][^\s]*)\s+v(\S+)/ : /^\s*require\s+(\S+)\s+v(\S+)/).exec(l);
        if (m && !m[1].startsWith('//')) out.push({ name: m[1], version: m[2], line: i + 1 });
    });
    return out;
}

function composerLock(text) {
    const lock = JSON.parse(text);
    return [...(lock.packages || []), ...(lock['packages-dev'] || [])].map((p) => ({ name: p.name, version: String(p.version || '').replace(/^v/, ''), line: lineAt(text, Math.max(0, text.indexOf(`"${p.name}"`))) })).filter((p) => /^\d/.test(p.version));
}

function gemfileLock(text) {
    const out = [];
    let gems = false;
    text.split('\n').forEach((l, i) => {
        if (/^\S/.test(l)) gems = l.trim() === 'GEM';
        const m = gems && /^ {4}([\w.-]+) \(([0-9][^)]*)\)\s*$/.exec(l);
        if (m) out.push({ name: m[1], version: m[2].replace(/-(x86|x64|arm|aarch64|java|universal).*$/, ''), line: i + 1 });
    });
    return out;
}

function pubspecLock(text) {
    const out = [], row = /^ {2}"?([\w]+)"?:\n((?: {4,}[^\n]*\n?)+)/gm;
    for (let m; (m = row.exec(text));) {
        const version = /^ {4}version:\s*"?([^"\s]+)"?/m.exec(m[2]);
        if (version && /^ {4}source:\s*hosted/m.test(m[2])) out.push({ name: m[1], version: version[1], line: lineAt(text, m.index) });
    }
    return out;
}

function pom(text) {
    const clean = text.replace(/<!--[\s\S]*?-->/g, (c) => c.replace(/[^\n]/g, ' ')), props = {}, out = [];
    for (const m of clean.matchAll(/<properties>([\s\S]*?)<\/properties>/g)) for (const p of m[1].matchAll(/<([\w.-]+)>([^<]*)<\/\1>/g)) props[p[1]] = p[2].trim();
    const dep = /<(dependency|plugin)>([\s\S]*?)<\/\1>/g;
    for (let m; (m = dep.exec(clean));) {
        const value = (tag) => { const v = new RegExp(`<${tag}>\\s*([^<]+?)\\s*</${tag}>`).exec(m[2]); return v ? v[1].replace(/\$\{([^}]+)\}/g, (all, k) => props[k] ?? all) : ''; };
        const version = exact(value('version'));
        if (value('groupId') && value('artifactId') && version) out.push({ name: `${value('groupId')}:${value('artifactId')}`, version, line: lineAt(text, m.index) });
    }
    return out;
}

function gradle(text) {
    const out = [], row = /["']([\w.-]+):([\w.-]+):(\d[\w.-]*)(?:@\w+)?["']/g;
    for (let m; (m = row.exec(text));) out.push({ name: `${m[1]}:${m[2]}`, version: m[3], line: lineAt(text, m.index) });
    return out;
}
const gradleLock = (text) => text.split('\n').map((l, i) => { const m = /^([\w.-]+:[\w.-]+):([^=\s]+)=/.exec(l); return m && { name: m[1], version: m[2], line: i + 1 }; }).filter(Boolean);

/** By file name: ecosystem of OSV and package URL, reader, and whether the file holds the exact installed versions. */
const KINDS = [
    [/^(package-lock|npm-shrinkwrap)\.json$/, 'npm', npmLock, true], [/^yarn\.lock$/, 'npm', yarnLock, true], [/^pnpm-lock\.yaml$/, 'npm', pnpmLock, true], [/^package\.json$/, 'npm', packageJson, false],
    [/^(poetry|uv|pdm)\.lock$/, 'PyPI', (t) => tomlPackages(t, false), true], [/^Pipfile\.lock$/, 'PyPI', pipfileLock, true], [/^requirements[\w.-]*\.txt$/i, 'PyPI', requirements, true],
    [/^packages\.lock\.json$/, 'NuGet', nugetLock, true], [/\.(cs|fs|vb)proj$|^(Directory\.(Packages|Build)\.props|packages\.config)$/i, 'NuGet', msbuild, false],
    [/^Cargo\.lock$/, 'crates.io', (t) => tomlPackages(t, true), true], [/^go\.mod$/, 'Go', goMod, false], [/^composer\.lock$/, 'Packagist', composerLock, true],
    [/^Gemfile\.lock$/, 'RubyGems', gemfileLock, true], [/^pubspec\.lock$/, 'Pub', pubspecLock, true],
    [/^gradle\.lockfile$/, 'Maven', gradleLock, true], [/^pom\.xml$/, 'Maven', pom, false], [/^build\.gradle(\.kts)?$/, 'Maven', gradle, false],
];

/** Reads every package file of the project; package.json and project files only where no lock file lies next to them. */
export async function readPackages(files, read) {
    const found = [], failed = [], used = [];
    const folder = (p) => p.slice(0, p.lastIndexOf('/') + 1), name = (p) => p.slice(p.lastIndexOf('/') + 1);
    const known = files.filter((f) => !/(^|\/)(node_modules|vendor|\.venv|venv|obj|target|dist)\//.test(f)).map((f) => ({ file: f, kind: KINDS.find((k) => k[0].test(name(f))) })).filter((f) => f.kind);
    const locked = new Set(known.filter((k) => k.kind[3]).map((k) => folder(k.file) + '|' + k.kind[1]));
    for (const { file, kind } of known) {
        if (!kind[3] && locked.has(folder(file) + '|' + kind[1])) continue;
        try {
            for (const p of kind[2]((await read(file)).replace(/\r\n/g, '\n').replace(/^\uFEFF/, ''))) found.push({ ...p, ecosystem: kind[1], file });
            used.push(file);
        } catch (e) { failed.push(`${file}: ${e.message}`); }
    }
    const packages = new Map();
    for (const p of found) {
        const key = `${p.ecosystem}|${p.name}|${p.version}`;
        if (packages.has(key)) packages.get(key).places.push({ file: p.file, line: p.line });
        else packages.set(key, { ecosystem: p.ecosystem, name: p.name, version: p.version, places: [{ file: p.file, line: p.line }] });
    }
    return { packages: [...packages.values()], files: used, failed };
}

const PURL = { npm: 'npm', PyPI: 'pypi', NuGet: 'nuget', 'crates.io': 'cargo', Go: 'golang', Packagist: 'composer', RubyGems: 'gem', Pub: 'pub', Maven: 'maven' };
export function purl(p) {
    const name = p.ecosystem === 'PyPI' ? p.name.toLowerCase().replace(/[-_.]+/g, '-') : p.name.replace(':', '/');
    return `pkg:${PURL[p.ecosystem]}/${name.split('/').map(encodeURIComponent).join('/')}@${encodeURIComponent(p.version)}`;
}

/** Compares versions by their numbers; a pre-release (1.0.0-rc1) comes before its release. */
export function compare(a, b) {
    const split = (v) => { const [main, pre] = String(v).replace(/^v/, '').split(/-(.*)/s); return [main.split(/[.+]/).map((x) => parseInt(x, 10) || 0), pre]; };
    const [x, xp] = split(a), [y, yp] = split(b);
    for (let i = 0; i < Math.max(x.length, y.length); i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) - (y[i] || 0);
    return xp && !yp ? -1 : !xp && yp ? 1 : 0;
}
