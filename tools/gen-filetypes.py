"""Writes src/Code18.Branding/DevFileTypes.g.cs from GitHub Linguist's languages.yml.

    python tools/gen-filetypes.py <path to languages.yml>

languages.yml: https://github.com/github-linguist/linguist/blob/main/lib/linguist/languages.yml (MIT licence).
Every extension of a programming, markup, data or prose language becomes a file type that .code 18 offers in
"Open with" and in the "Open in .code 18" menu, with the editor language used to colour it.
"""
import os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'src', 'Code18.Branding', 'DevFileTypes.g.cs')

# Never offered: programs, shortcuts, documents and media that share an extension with a language.
EXCLUDE = set('''
.exe .dll .com .scr .pif .cpl .msc .msi .msp .lnk .url .sys .drv .ocx .lib .obj .o .a .so .dylib .bin .dat .pdb
.pdf .rtf .doc .docx .xls .xlsx .ppt .pptx .odt .ods .odp .epub .chm .hlp .eml .msg .mbox .ics .vcf
.png .jpg .jpeg .gif .bmp .ico .svgz .ttf .otf .woff .woff2 .mp3 .mp4 .wav .ogg .zip .7z .rar .gz .tar .jar .apk
.code .code18
'''.split())

# Extensions claimed by several languages: the one most people mean.
PREFER = {
    '.h': 'C', '.m': 'Objective-C', '.pl': 'Perl', '.pm': 'Perl', '.t': 'Perl', '.ts': 'TypeScript', '.md': 'Markdown',
    '.v': 'Verilog', '.d': 'D', '.fs': 'F#', '.cs': 'C#', '.r': 'R', '.sql': 'SQL', '.inc': 'PHP', '.cls': 'Apex',
    '.b': 'Brainfuck', '.l': 'Lex', '.y': 'Yacc', '.ms': 'MAXScript', '.mod': 'Modula-2', '.pro': 'QMake',
    '.sc': 'Scala', '.st': 'Smalltalk', '.asm': 'Assembly', '.s': 'Assembly', '.as': 'ActionScript', '.ml': 'OCaml',
    '.json': 'JSON', '.yml': 'YAML', '.yaml': 'YAML', '.xml': 'XML', '.html': 'HTML', '.txt': 'Text', '.ini': 'INI',
    '.cfg': 'INI', '.conf': 'INI', '.toml': 'TOML', '.php': 'PHP', '.rs': 'Rust', '.cl': 'Common Lisp', '.lisp': 'Common Lisp',
    '.sh': 'Shell', '.bash': 'Shell', '.zsh': 'Shell', '.e': 'Eiffel', '.n': 'Nemerle', '.x': 'Logos', '.re': 'Reason',
    '.rst': 'reStructuredText', '.tex': 'TeX', '.bas': 'BASIC', '.frm': 'VBA', '.prg': 'xBase', '.ps1': 'PowerShell',
    '.gd': 'GDScript', '.ex': 'Elixir', '.nb': 'Mathematica', '.cake': 'C#', '.fx': 'HLSL', '.rpy': "Ren'Py",
    '.ice': 'Slice', '.odin': 'Odin', '.mojo': 'Mojo', '.bf': 'Brainfuck', '.ecl': 'ECL', '.pp': 'Pascal', '.ncl': 'NCL', '.sol': 'Solidity', '.ftl': 'FreeMarker',
}

# Linguist ace/codemirror modes and names -> editor (Monaco) languages bundled with .code 18.
MONACO = set('''abap apex azcli bat bicep cameligo clojure coffee cpp csharp csp css cypher dart dockerfile ecl elixir
flow9 freemarker2 fsharp go graphql handlebars hcl html ini java javascript julia kotlin less lexon liquid lua m3
markdown mdx mips msdax mysql objective-c pascal pascaligo perl pgsql php pla postiats powerquery powershell protobuf
pug python qsharp r razor redis redshift restructuredtext ruby rust sb scala scheme scss shell solidity sophia sparql
sql st swift systemverilog tcl twig typescript typespec vb wgsl xml yaml json c plaintext'''.split())
MODE = {
    'c_cpp': 'cpp', 'golang': 'go', 'graphqlschema': 'graphql', 'objectivec': 'objective-c', 'sh': 'shell',
    'batchfile': 'bat', 'vbscript': 'vb', 'verilog': 'systemverilog', 'jade': 'pug', 'terraform': 'hcl', 'text': 'plaintext',
    'toml': 'ini', 'properties': 'ini', 'jsx': 'javascript', 'tsx': 'typescript', 'coffee': 'coffee', 'mysql': 'mysql',
    'pgsql': 'pgsql', 'latex': 'plaintext', 'rst': 'restructuredtext', 'cobol': 'plaintext', 'tcl': 'tcl', 'svg': 'xml',
    'smarty': 'html', 'ejs': 'html', 'django': 'html', 'twig': 'twig', 'nunjucks': 'html', 'velocity': 'html',
    'scheme': 'scheme', 'clojure': 'clojure', 'lisp': 'scheme', 'ocaml': 'fsharp', 'haskell': 'plaintext',
    'javascript': 'javascript', 'typescript': 'typescript', 'json5': 'json', 'jsonc': 'json', 'json': 'json',
    'dockerfile': 'dockerfile', 'protobuf': 'protobuf', 'powershell': 'powershell', 'markdown': 'markdown',
    'html_ruby': 'html', 'razor': 'razor', 'csp': 'csp', 'gcode': 'plaintext', 'assembly_x86': 'mips',
}


# Explorer icon (a .code 18 page with the logo, like .py) for languages with a logo in assets/logos.
LOGO = {
    'Markdown': 'markdown', 'MDX': 'markdown', 'RMarkdown': 'r', 'JSON': 'json', 'JSON with Comments': 'json', 'JSON5': 'json',
    'JSONLD': 'json', 'YAML': 'yaml', 'XML': 'xml', 'XML Property List': 'xml', 'XSLT': 'xml', 'HTML': 'html', 'CSS': 'css',
    'SCSS': 'sass', 'Sass': 'sass', 'Less': 'less', 'Shell': 'bash', 'PowerShell': 'powershell', 'Lua': 'lua', 'Swift': 'swift',
    'Scala': 'scala', 'Haskell': 'haskell', 'Elixir': 'elixir', 'Erlang': 'erlang', 'Julia': 'julia', 'R': 'r', 'Perl': 'perl',
    'Clojure': 'clojure', 'OCaml': 'ocaml', 'Nim': 'nim', 'Crystal': 'crystal', 'Groovy': 'groovy', 'Objective-C': 'objectivec',
    'Objective-C++': 'objectivec', 'Solidity': 'solidity', 'GraphQL': 'graphql', 'Dockerfile': 'docker', 'HCL': 'terraform',
    'Terraform Template': 'terraform', 'Vue': 'vue', 'Svelte': 'svelte', 'Astro': 'astro', 'TeX': 'latex', 'BibTeX': 'latex',
    'Fortran': 'fortran', 'Fortran Free Form': 'fortran', 'Haxe': 'haxe', 'CoffeeScript': 'coffeescript', 'Elm': 'elm',
    'PureScript': 'purescript', 'Prolog': 'prolog', 'Gradle': 'gradle', 'Gradle Kotlin DSL': 'gradle', 'CMake': 'cmake',
    'Nix': 'nix', 'Vim script': 'vim', 'Vim9 Script': 'vim', 'Jupyter Notebook': 'jupyter', 'Processing': 'processing', 'GDScript': 'godot',
    'Godot Resource': 'godot', 'WebAssembly': 'wasm', 'WebAssembly Interface Type': 'wasm', 'Handlebars': 'handlebars',
    'Ignore List': 'git', 'Git Config': 'git', 'Git Attributes': 'git', 'MATLAB': 'matlab', 'Ballerina': 'ballerina',
    'APL': 'apl', 'QML': 'qt', 'Qt Script': 'qt', 'ApacheConf': 'apache', 'Nginx': 'nginx', 'Bicep': 'azure',
'Unity3D Asset': 'unity', 'UnrealScript': 'unrealengine', 'PLpgSQL': 'postgresql',
}
LOGO_EXT = {'.ino': 'arduino', '.jsx': 'react', '.nuspec': 'nuget', '.bicep': 'azure', '.ps1': 'powershell', '.psm1': 'powershell', '.psd1': 'powershell'}


def parse(path):
    langs, cur, key = [], None, None
    for line in open(path, encoding='utf-8'):
        line = line.rstrip('\n')
        if not line or line.startswith('#') or line == '---':
            continue
        m = re.match(r'^(\S.*):\s*$', line)
        if m:
            cur = {'name': m.group(1).strip().strip('"').strip("'"), 'extensions': []}
            langs.append(cur)
            key = None
            continue
        m = re.match(r'^  (\w+):\s*(.*)$', line)
        if m and cur is not None:
            key, val = m.group(1), m.group(2).strip()
            if val:
                cur[key] = val.strip('"').strip("'")
                key = None
            continue
        m = re.match(r'^  - (.*)$', line)
        if m and cur is not None and key:
            cur.setdefault(key, []).append(m.group(1).strip().strip('"').strip("'"))
    return langs


def editor(lang):
    for cand in (lang['name'].lower(), lang.get('ace_mode', ''), lang.get('codemirror_mode', '')):
        c = cand.lower()
        if c in MODE:
            return MODE[c]
        if c in MONACO:
            return c
    return 'plaintext'


def main():
    langs = [l for l in parse(sys.argv[1]) if l.get('type') in ('programming', 'markup', 'data', 'prose')]
    owner = {}
    for l in langs:
        for i, ext in enumerate(l['extensions']):
            e = ext.lower()
            if e.count('.') != 1 or not re.fullmatch(r'\.[a-z0-9_+\-]{1,16}', e) or e[1:].isdigit() or e in EXCLUDE:
                continue
            if e in PREFER:
                if l['name'] == PREFER[e]:
                    owner[e] = (l, 0)
                elif e not in owner:
                    owner[e] = (l, 9)
                continue
            rank = 0 if i == 0 else 1   # the language's first extension is its primary one
            if e not in owner or rank < owner[e][1]:
                owner[e] = (l, rank)
    rows = sorted((e, l['name'], editor(l), l['type']) for e, (l, _) in owner.items())
    logos = sorted((e, LOGO_EXT.get(e) or LOGO.get(n)) for e, n, _, _ in rows if LOGO_EXT.get(e) or LOGO.get(n))
    names = {l['name'] for l in langs}
    unknown = sorted(k for k in LOGO if k not in names)
    if unknown:
        print('logo languages not in Linguist:', ', '.join(unknown))

    def q(s):
        return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'
    out = [
        '// <auto-generated>',
        '// Written by tools/gen-filetypes.py from GitHub Linguist languages.yml (MIT licence). Do not edit by hand.',
        '// </auto-generated>',
        'namespace Code18.Branding;',
        '',
        'public static partial class DevFileTypes',
        '{',
        f'    /// <summary>{len(rows)} file types: extension, language, editor language, kind (programming, markup, data, prose).</summary>',
        '    public static readonly (string Ext, string Language, string Editor, string Kind)[] All =',
        '    [',
    ]
    out += [f'        ({q(e)}, {q(n)}, {q(m)}, {q(t)}),' for e, n, m, t in rows]
    out += ['    ];', '',
             f'    /// <summary>{len(logos)} extensions with a logo for their Explorer icon (assets/logos/&lt;key&gt;.png).</summary>',
             '    public static readonly (string Ext, string Logo)[] Logos =',
             '    [']
    out += [f'        ({q(e)}, {q(k)}),' for e, k in logos]
    out += ['    ];', '}', '']
    with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(out))
    print(f'{len(rows)} file types -> {os.path.relpath(OUT, ROOT)}')


if __name__ == '__main__':
    main()
