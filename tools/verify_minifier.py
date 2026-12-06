"""Compares original and minified Python trees AST-for-AST.

usage: python verify_minifier.py <original_dir> <minified_dir> [--strip-docs]

With --strip-docs the bare string statements (docstrings) are removed from the original AST before comparing,
and empty bodies are filled with the placeholder `0` exactly like the .code 18 compiler does.
"""
import ast
import os
import sys
import warnings


class _StripStrings(ast.NodeTransformer):
    def _fix(self, body):
        out = [s for s in body if not (isinstance(s, ast.Expr) and isinstance(s.value, ast.Constant)
                                       and isinstance(s.value.value, (str, bytes)))]
        return out or [ast.Expr(ast.Constant(0))]

    def generic_visit(self, node):
        super().generic_visit(node)
        for field in ("body", "orelse", "finalbody"):
            b = getattr(node, field, None)
            if isinstance(b, list) and b and isinstance(b[0], ast.stmt):
                fixed = self._fix(b)
                if isinstance(node, ast.Module) and len(fixed) == 1 and isinstance(fixed[0], ast.Expr) \
                        and isinstance(fixed[0].value, ast.Constant) and fixed[0].value.value == 0:
                    fixed = []  # an empty module needs no placeholder
                setattr(node, field, fixed)
        return node


def dump(src, strip):
    tree = ast.parse(src)
    if strip:
        tree = _StripStrings().visit(tree)
    return ast.dump(tree, include_attributes=False)


def main():
    orig_root, min_root = sys.argv[1], sys.argv[2]
    strip = "--strip-docs" in sys.argv
    warnings.simplefilter("ignore")
    checked = same = 0
    bad = []
    for d, _, files in os.walk(min_root):
        for f in files:
            if not f.endswith(".py"):
                continue
            m = os.path.join(d, f)
            o = os.path.join(orig_root, os.path.relpath(m, min_root))
            try:
                with open(o, "rb") as fh:
                    a = dump(fh.read(), strip)
            except (SyntaxError, ValueError):
                continue  # original itself is not valid for this Python (test fixtures etc.)
            checked += 1
            try:
                with open(m, "rb") as fh:
                    b = dump(fh.read(), strip)
            except SyntaxError as e:
                bad.append("%s: minified output does not parse: %s (line %s)" % (o, e.msg, e.lineno))
                continue
            if a == b:
                same += 1
            else:
                bad.append("%s: AST differs" % o)
    for line in bad[:40]:
        print(line)
    print("checked %d file(s): %d identical, %d different" % (checked, same, len(bad)))
    return 0 if not bad else 1


if __name__ == "__main__":
    sys.exit(main())
