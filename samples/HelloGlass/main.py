# -*- coding: utf-8 -*-
"""HelloGlass — sample program for .code 18.

Build with F5 in the IDE (or `dotcode build main.py`) and run the resulting
main.code18 with the .code 18 Redistributable.
"""
import sys
from geometry import Vec, area_of_circle   # project module (bundled)
import textutils                           # project package (bundled)
# `legacy` is never imported, so tree shaking drops it from the container.


def banner(title):
    """Draw a glass-like banner."""
    line = "═" * (len(title) + 4)
    print(f"╔{line}╗")
    print(f"║  {title}  ║")
    print(f"╚{line}╝")


def never_called(x):
    # Unreferenced function: removed by tree shaking.
    return x * 42


def fib(n):
    a, b = 0, 1
    for _ in range(n):
        a, b = b, a + b
    return a


def main(argv):
    banner("Hello from .code 18")
    v = Vec(3, 4)
    print("Vec:", v, "| length =", v.length())
    print(f"Circle area r=2: {area_of_circle(2):.3f}")
    print("Fibonacci:", [fib(i) for i in range(12)])
    print(textutils.shout("lazy sections load on first call"))
    print(f"Python {sys.version.split()[0]} | args: {argv}")
    if "--ask" in argv:
        name = input("Your name: ")
        print(f"Nice to meet you, {name}!")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
