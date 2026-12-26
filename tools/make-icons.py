#!/usr/bin/env python3
"""Draws the status icons in src/BackSync/Assets: .ico for the icon beside the clock, .png for the window.

Each status has its own shape as well as its own colour (UXR-GEN-002). Standard library only.
"""
import math
import pathlib
import struct
import zlib

OUT = pathlib.Path(__file__).resolve().parent.parent / "src" / "BackSync" / "Assets"
ICO_SIZES = (16, 20, 24, 32, 48)
PNG_SIZE = 64
SAMPLES = 5  # per axis and pixel


def segment(x, y, ax, ay, bx, by):
    """The distance of (x, y) from the line between a and b."""
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(x - ax - t * dx, y - ay - t * dy)


def triangle(x, y, a, b, c):
    def side(p, q):
        return (q[0] - p[0]) * (y - p[1]) - (q[1] - p[1]) * (x - p[0])
    sides = side(a, b), side(b, c), side(c, a)
    return min(sides) >= 0 or max(sides) <= 0


def disc(x, y):
    return math.hypot(x - .5, y - .5) <= .48


def tick(x, y):
    return min(segment(x, y, .27, .52, .44, .68), segment(x, y, .44, .68, .74, .35)) <= .065


def cross(x, y):
    return min(segment(x, y, .33, .33, .67, .67), segment(x, y, .67, .33, .33, .67)) <= .065


def arrows(x, y):
    dx, dy = x - .5, y - .5
    if dx * dx + dy * dy and dx < 0:  # the second arrow is the first turned by half a circle
        dx, dy = -dx, -dy
    angle = math.degrees(math.atan2(dy, dx))  # -90 is up, 90 is down
    ring = abs(math.hypot(dx, dy) - .26) <= .055 and -75 <= angle <= 35
    head = triangle(dx, dy, (.10, .16), (.38, .16), (.20, .36))
    return ring or head


def moon(x, y):
    return math.hypot(x - .47, y - .5) <= .28 and math.hypot(x - .60, y - .42) > .24


def bars(x, y):
    return min(segment(x, y, .39, .34, .39, .66), segment(x, y, .61, .34, .61, .66)) <= .06


def warning_shape(x, y):
    return triangle(x, y, (.5, .10), (.93, .88), (.07, .88)) or min(
        segment(x, y, .5, .10, .93, .88), segment(x, y, .93, .88, .07, .88), segment(x, y, .07, .88, .5, .10)) <= .05


def exclamation(x, y):
    return segment(x, y, .5, .36, .5, .60) <= .055 or math.hypot(x - .5, y - .76) <= .06


def question(x, y):
    dx, dy = x - .5, y - .38
    bow = abs(math.hypot(dx, dy) - .15) <= .05 and not (dx < 0 and dy > 0)
    return bow or segment(x, y, .5, .53, .5, .60) <= .05 or math.hypot(x - .5, y - .76) <= .06


ICONS = {
    "ok": ((0x0F, 0x7B, 0x0F), disc, tick),
    "busy": ((0x00, 0x5F, 0xB8), disc, arrows),
    "attention": ((0x9D, 0x5D, 0x00), warning_shape, exclamation),
    "question": ((0x00, 0x5F, 0xB8), disc, question),
    "away": ((0x5C, 0x5C, 0x5C), disc, moon),
    "paused": ((0x5C, 0x5C, 0x5C), disc, bars),
    "problem": ((0xC4, 0x2B, 0x1C), disc, cross),
}


def draw(size, colour, shape, glyph):
    """Rows of (r, g, b, a)."""
    rows = []
    for py in range(size):
        row = []
        for px in range(size):
            inside = white = 0
            for sy in range(SAMPLES):
                for sx in range(SAMPLES):
                    x, y = (px + (sx + .5) / SAMPLES) / size, (py + (sy + .5) / SAMPLES) / size
                    if shape(x, y):
                        inside += 1
                        white += glyph(x, y)
            mix = white / inside if inside else 0
            row.append(tuple(round(c + (255 - c) * mix) for c in colour) + (round(255 * inside / SAMPLES ** 2),))
        rows.append(row)
    return rows


def png(rows):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    raw = b"".join(b"\0" + b"".join(bytes(p) for p in row) for row in rows)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", len(rows), len(rows), 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def bitmap(rows):
    """A 32-bit icon image: header, colours from the bottom up, and an empty mask (the alpha channel decides)."""
    size = len(rows)
    colours = b"".join(bytes((b, g, r, a)) for row in reversed(rows) for r, g, b, a in row)
    mask = bytes((size + 31) // 32 * 4 * size)
    return struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, len(colours) + len(mask), 0, 0, 0, 0) + colours + mask


def ico(images):
    offset = 6 + 16 * len(images)
    entries, data = b"", b""
    for size, image in images:
        entries += struct.pack("<BBBBHHII", size, size, 0, 0, 1, 32, len(image), offset + len(data))
        data += image
    return struct.pack("<HHH", 0, 1, len(images)) + entries + data


OUT.mkdir(parents=True, exist_ok=True)
for name, parts in ICONS.items():
    (OUT / f"{name}.png").write_bytes(png(draw(PNG_SIZE, *parts)))
    (OUT / f"{name}.ico").write_bytes(ico([(s, bitmap(draw(s, *parts))) for s in ICO_SIZES]))
