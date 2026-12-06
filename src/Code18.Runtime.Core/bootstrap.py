# .code 18 runtime bootstrap (container format v1)
# Copyright (c) 2026 .code 18 Authors. MIT License.
#
# Maps a .code / .code18 container into memory, executes the entry section immediately and loads every
# other module / function section straight from the mapped file at the moment it is first imported/called.
# Nothing is read ahead of time and nothing is unpacked to disk.
import sys, os, mmap, struct, zlib, types
from importlib.machinery import ModuleSpec  # imported before the finder is installed (no recursion)

_H = struct.Struct('<4sHBBIIQQIIQIIQ')
_E = struct.Struct('<IHBBQIIII')
_MAGIC = b'C18\x1a'
_MOD, _PKG, _FUNC, _RES, _MANIFEST = 0, 1, 2, 3, 4


class Container(object):
    __slots__ = ('path', 'base', 'mm', 'view', 'entries', 'index', 'names', 'entry', 'profile', 'flags', 'root')

    def __init__(self, path):
        self.path = os.path.abspath(path)
        self.base = os.path.dirname(self.path)
        with open(self.path, 'rb') as f:
            self.mm = mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ)
        self.view = memoryview(self.mm)
        h = _H.unpack_from(self.mm, 0)
        if h[0] != _MAGIC:
            raise RuntimeError('not a .code/.code18 container: %s' % self.path)
        if h[1] != 1:
            raise RuntimeError('unsupported container version %d (runtime reads v1)' % h[1])
        self.profile, self.flags, count, self.entry, table, strings = h[2], h[3], h[4], h[5], h[6], h[7]
        mm = self.mm
        unpack = _E.unpack_from
        entries, index, names = [], {}, []
        for i in range(count):
            e = unpack(mm, table + i * 32)
            o = strings + e[0]
            name = mm[o:o + e[1]].decode('utf-8')
            entries.append(e)
            names.append(name)
            index[name] = i
        self.entries, self.index, self.names = entries, index, names
        self.root = None
        r = index.get('$root')
        if r is not None:
            root = self.read(r).decode('utf-8')
            if os.path.isdir(root):
                self.root = root

    def read(self, i):
        e = self.entries[i]
        off, stored = e[4], e[5]
        data = self.view[off:off + stored]
        if e[3] == 1:
            data = zlib.decompress(data)
        elif e[3] == 0:
            data = bytes(data)
        else:
            raise RuntimeError('section %r uses an unknown codec %d' % (self.names[i], e[3]))
        if zlib.crc32(data) & 0xffffffff != e[8]:
            raise RuntimeError('section %r is corrupted (CRC mismatch)' % self.names[i])
        return data

    def origin(self, name):
        i = self.index[name]
        rel = name.split('.')
        if self.entries[i][2] == _PKG:
            rel.append('__init__')
        rel[-1] += '.py'
        return os.path.join(self.root or self.base, *rel)


_C = None


class _Lazy(object):
    """Jump-table stub: the real function body is decoded and defined on the first call."""
    __slots__ = ('_g', '_k', '_n', '_f')

    def __init__(self, g, key, name):
        self._g, self._k, self._n, self._f = g, key, name, None

    def _load(self):
        f = self._f
        if f is None:
            g = self._g
            n = self._n
            prev = g.get(n)
            code = compile(_C.read(_C.index[self._k]), g.get('__file__') or '<code18>', 'exec', dont_inherit=True)
            exec(code, g)
            f = g[n]
            if prev is not self:
                g[n] = prev  # the module rebound the name (e.g. wrapped it); keep the user's binding
            self._f = f
        return f

    def __call__(self, *a, **k):
        return self._load()(*a, **k)

    def __get__(self, obj, typ=None):
        return self._load().__get__(obj, typ)

    def __getattr__(self, attr):
        return getattr(self._load(), attr)

    def __repr__(self):
        return repr(self._load())


def _install_lazy(g, module_name):
    prefix = module_name + ':'
    g['__c18_lazy__'] = lambda n: _Lazy(g, prefix + n, n)


class _Finder(object):
    """sys.meta_path importer serving modules straight from the mapped container."""

    def __init__(self, c):
        self.c = c
        self.mods = {}
        self.ns = set()
        for i, name in enumerate(c.names):
            kind = c.entries[i][2]
            if kind == _MOD or kind == _PKG:
                self.mods[name] = i
                parts = name.split('.')
                for k in range(1, len(parts)):
                    self.ns.add('.'.join(parts[:k]))
        self.ns.difference_update(self.mods)

    def find_spec(self, fullname, path=None, target=None):
        i = self.mods.get(fullname)
        if i is None:
            if fullname in self.ns:
                spec = ModuleSpec(fullname, self, is_package=True)
                return spec
            return None
        is_pkg = self.c.entries[i][2] == _PKG
        spec = ModuleSpec(fullname, self, origin=self.c.origin(fullname), is_package=is_pkg)
        spec.has_location = True
        return spec

    def create_module(self, spec):
        return None

    def exec_module(self, module):
        name = module.__spec__.name
        i = self.mods.get(name)
        if i is None:
            return  # namespace package
        g = module.__dict__
        g['__file__'] = module.__spec__.origin
        _install_lazy(g, name)
        exec(compile(self.c.read(i), module.__spec__.origin, 'exec', dont_inherit=True), g)

    # Optional loader API used by linecache / inspect.
    def get_source(self, name):
        i = self.mods.get(name)
        return None if i is None else self.c.read(i).decode('utf-8')

    def is_package(self, name):
        i = self.mods.get(name)
        return i is None or self.c.entries[i][2] == _PKG


def _run(path, args):
    global _C
    c = _C = Container(path)
    finder = _Finder(c)
    sys.meta_path.insert(0, finder)
    sys.argv = [c.path] + list(args)
    if sys.path and os.path.abspath(sys.path[0]) == os.path.dirname(os.path.abspath(__file__)):
        sys.path[0] = c.base
    else:
        sys.path.insert(0, c.base)

    entry_name = c.names[c.entry]
    main = types.ModuleType('__main__')
    g = main.__dict__
    g['__file__'] = c.origin(entry_name)
    g['__builtins__'] = __builtins__
    g['__loader__'] = finder
    g['__spec__'] = None
    g['__code18__'] = c.path
    sys.modules['__main__'] = main
    _install_lazy(g, entry_name)
    code = compile(c.read(c.entry), g['__file__'], 'exec', dont_inherit=True)
    exec(code, g)


def main():
    if len(sys.argv) < 2:
        sys.stderr.write('usage: python bootstrap.py <program.code|program.code18> [args...]\n')
        return 2
    try:
        _run(sys.argv[1], sys.argv[2:])
    except SystemExit:
        raise
    except KeyboardInterrupt:
        return 130
    except BaseException:
        import traceback
        et, ev, tb = sys.exc_info()
        # Hide the bootstrap's own frames from the user's traceback.
        while tb is not None and tb.tb_frame.f_code.co_filename == __file__:
            tb = tb.tb_next
        traceback.print_exception(et, ev, tb)
        return 1
    return 0


if __name__ == '__main__':
    _rc = main()
    try:
        sys.stdout.flush()
        sys.stderr.flush()
    except Exception:
        pass
    sys.exit(_rc)
