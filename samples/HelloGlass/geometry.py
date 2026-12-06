"""Tiny geometry helpers."""
import math

PI2 = math.pi * 2


class Vec:
    """2D vector."""

    def __init__(self, x, y):
        self.x = x
        self.y = y

    def length(self):
        return math.hypot(self.x, self.y)

    def __repr__(self):
        return f"Vec({self.x}, {self.y})"


def area_of_circle(r):
    """Area of a circle with radius r."""
    return math.pi * r ** 2


def circumference(r):
    return PI2 * r
