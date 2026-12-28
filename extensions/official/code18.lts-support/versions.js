// Finds the versions of languages, runtimes, frameworks and container images a project is made for. A reader returns
// [{ product, version, line }]; product is the name endoflife.date uses.
const lineAt = (text, index) => text.slice(0, index).split('\n').length;
const first = (text, pattern) => { const m = pattern.exec(text); return m ? { version: m[1], line: lineAt(text, m.index) } : null; };
const number = (v) => /(\d+(?:\.\d+)*)/.exec(String(v || ''))?.[1] || '';
const one = (product, hit) => (hit && hit.version ? [{ product, ...hit }] : []);

const NPM = { electron: 'electron', '@angular/core': 'angular', angular: 'angularjs', react: 'react', vue: 'vue', next: 'nextjs', nuxt: 'nuxt', express: 'express', jquery: 'jquery', bootstrap: 'bootstrap', svelte: 'svelte' };
const PYPI = { django: 'django', numpy: 'numpy' };
const COMPOSER = { 'laravel/framework': 'laravel', 'symfony/symfony': 'symfony', 'symfony/framework-bundle': 'symfony', 'drupal/core': 'drupal' };
const IMAGES = { node: 'nodejs', python: 'python', golang: 'go', php: 'php', ruby: 'ruby', 'eclipse-temurin': 'eclipse-temurin', debian: 'debian', ubuntu: 'ubuntu', alpine: 'alpine-linux', nginx: 'nginx', postgres: 'postgresql', mysql: 'mysql', mariadb: 'mariadb', redis: 'redis', mongo: 'mongodb', rabbitmq: 'rabbitmq', tomcat: 'tomcat', elasticsearch: 'elasticsearch', bun: 'bun', deno: 'deno',
    'dotnet/sdk': 'dotnet', 'dotnet/runtime': 'dotnet', 'dotnet/aspnet': 'dotnet' };

function packageJson(text) {
    const p = JSON.parse(text), out = [];
    const at = (name) => lineAt(text, Math.max(0, text.indexOf(`"${name}"`)));
    if (number(p.engines?.node)) out.push({ product: 'nodejs', version: number(p.engines.node), line: at('engines') });
    for (const [name, v] of Object.entries({ ...p.dependencies, ...p.devDependencies, ...p.peerDependencies }))
        if (NPM[name] && number(v)) out.push({ product: NPM[name], version: number(v), line: at(name) });
    return out;
}

/** net8.0, netcoreapp3.1 and net48 of a project file. */
function msbuild(text) {
    const out = [], tag = /<(?:TargetFrameworks?|TargetFrameworkVersion)>([^<]+)</gi;
    for (let m; (m = tag.exec(text));)
        for (const part of m[1].split(';').map((s) => s.trim().toLowerCase())) {
            const line = lineAt(text, m.index);
            let v;
            if ((v = /^net(?:coreapp)?(\d+\.\d+)/.exec(part))) out.push({ product: 'dotnet', version: v[1], line });
            else if ((v = /^net(\d)(\d)(\d)?$/.exec(part))) out.push({ product: 'dotnetfx', version: v.slice(1).filter(Boolean).join('.'), line });
            else if ((v = /^v(\d+(?:\.\d+)+)$/.exec(part))) out.push({ product: 'dotnetfx', version: v[1], line });
        }
    return out;
}

function dockerfile(text) {
    const out = [], from = /^\s*(?:FROM\s+(?:--platform=\S+\s+)?|image:\s*["']?)([^\s"'@]+)/gim;
    for (let m; (m = from.exec(text));) {
        const at = m[1].lastIndexOf(':');
        if (at < 0) continue;
        const image = m[1].slice(0, at).replace(/^(docker\.io\/)?(library\/)?/, '').replace(/^mcr\.microsoft\.com\//, '').replace(/^(oven|denoland)\//, ''), version = /^v?(\d+(?:\.\d+)*)/.exec(m[1].slice(at + 1))?.[1];
        if (IMAGES[image] && version) out.push({ product: IMAGES[image], version, line: lineAt(text, m.index + m[0].length - 1) });
    }
    return out;
}

function pom(text) {
    const out = one('eclipse-temurin', first(text, /<(?:maven\.compiler\.(?:release|source)|java\.version|release)>\s*(?:1\.)?(\d+)/));
    const boot = /<artifactId>spring-boot-starter-parent<\/artifactId>\s*<version>(\d+\.\d+)/.exec(text);
    return boot ? [...out, { product: 'spring-boot', version: boot[1], line: lineAt(text, boot.index) }] : out;
}

function gradle(text) {
    return [...one('eclipse-temurin', first(text, /(?:JavaLanguageVersion\.of\(|JavaVersion\.VERSION_(?:1_)?|(?:source|target)Compatibility\s*=\s*["']?(?:1\.)?)(\d+)/)),
        ...one('spring-boot', first(text, /org\.springframework\.boot["')]*\s*version\s*["'](\d+\.\d+)/)), ...one('kotlin', first(text, /(?:kotlin\(["'][\w.-]+["']\)|org\.jetbrains\.kotlin[\w.-]*["')]*)\s*version\s*["'](\d+\.\d+)/))];
}

function pyproject(text) {
    const out = one('python', first(text, /^\s*(?:requires-python|python)\s*=\s*["'][^"'\d]*(\d+\.\d+)/m));
    return [...out, ...one('django', first(text, /["'\s]django\s*(?:[=<>~^]=?|["']\s*:|\s*=\s*["'][^\d]?)\s*["']?(\d+\.\d+)/i))];
}
const requirements = (text) => Object.entries(PYPI).flatMap(([name, product]) => one(product, first(text, new RegExp(`^\\s*${name}\\s*(?:\\[[^\\]]*\\])?\\s*[=~>]=\\s*(\\d+\\.\\d+)`, 'im'))));

function composer(text) {
    const p = JSON.parse(text), all = { ...p.require, ...p['require-dev'] }, at = (name) => lineAt(text, Math.max(0, text.indexOf(`"${name}"`))), out = [];
    if (number(all.php)) out.push({ product: 'php', version: number(all.php), line: at('php') });
    for (const [name, product] of Object.entries(COMPOSER)) if (number(all[name])) out.push({ product, version: number(all[name]), line: at(name) });
    return out;
}
const gemfile = (text) => [...one('ruby', first(text, /^\s*ruby\s+["'][^\d"']*(\d+\.\d+)/m)), ...one('rails', first(text, /^\s*gem\s+["']rails["']\s*,\s*["'][^\d"']*(\d+\.\d+)/m))];
const plain = (product) => (text) => one(product, first(text, /^\s*(?:v|python-|ruby-)?(\d+(?:\.\d+)*)/m));

const KINDS = [
    [/^package\.json$/, packageJson], [/^\.(nvmrc|node-version)$/, plain('nodejs')], [/\.(cs|fs|vb)proj$|^Directory\.Build\.props$/i, msbuild],
    [/^global\.json$/, (text) => one('dotnet', first(text, /"version"\s*:\s*"(\d+\.\d+)/))],
    [/^\.python-version$|^runtime\.txt$/, plain('python')], [/^pyproject\.toml$/, pyproject], [/^requirements[\w.-]*\.txt$/i, requirements],
    [/^go\.mod$/, (text) => one('go', first(text, /^go\s+(\d+\.\d+)/m))], [/^composer\.json$/, composer], [/^\.ruby-version$/, plain('ruby')], [/^Gemfile$/, gemfile],
    [/^pom\.xml$/, pom], [/^build\.gradle(\.kts)?$/, gradle], [/^\.java-version$/, plain('eclipse-temurin')],
    [/^(Dockerfile|Containerfile)([.\w-]*)$|\.dockerfile$|^(docker-)?compose[\w.-]*\.ya?ml$/i, dockerfile],
];

export async function readVersions(files, read) {
    const found = new Map(), failed = [];
    const name = (p) => p.slice(p.lastIndexOf('/') + 1);
    for (const file of files) {
        if (/(^|\/)(node_modules|vendor|\.venv|venv|obj|target|dist)\//.test(file)) continue;
        const kind = KINDS.find((k) => k[0].test(name(file)));
        if (!kind) continue;
        try {
            for (const v of kind[1]((await read(file)).replace(/\r\n/g, '\n').replace(/^\uFEFF/, ''))) {
                const key = `${v.product}|${v.version}`;
                if (!found.has(key)) found.set(key, { product: v.product, version: v.version, places: [] });
                found.get(key).places.push({ file, line: v.line });
            }
        } catch (e) { failed.push(`${file}: ${e.message}`); }
    }
    return { versions: [...found.values()], failed };
}

/** The release a version belongs to: 18.19.1 belongs to 18, 3.9.2 to 3.9; "4" of a product with 4.1 and 4.2 to the newest 4.x. */
export function releaseOf(releases, version) {
    const parts = version.split('.');
    for (let n = parts.length; n > 0; n--) {
        const hit = releases.find((r) => r.name === parts.slice(0, n).join('.'));
        if (hit) return hit;
    }
    return releases.find((r) => (r.name + '.').startsWith(version + '.')) || releases.find((r) => r.name === parts[0] + '.0') || null;
}
