"""Bake the Reaper's cut and smoke into one 8x4 RGBA particle flipbook."""
import math
import struct
import zlib
from pathlib import Path

WIDTH, HEIGHT, COLUMNS, ROWS = 192, 96, 8, 4

def smooth(lo, hi, value):
    t = max(0, min(1, (value - lo) / (hi - lo)))
    return t * t * (3 - 2 * t)

def srgb(value):
    value = max(0, min(1, value))
    return int(255 * (12.92 * value if value < .0031308 else 1.055 * value ** (1 / 2.4) - .055))

def cut(u, v, age, grain, phase):
    lag = age - .18 * u
    if lag < -.019 or lag > 1.03:
        return (0, 0, 0, 0)
    fade = smooth(-.019, .012, lag) * (1 - smooth(.16, .81, lag))
    taper = smooth(0, .11, u) * (1 - smooth(.88, 1, u))
    distance = v - .65 + .045 * math.sin(u * 29 + v * 3) + .025 * math.sin(phase)
    ribbon_width = 1.15 - .80 * smooth(0, .31, lag)
    width = abs(distance) / max(.05, taper * ribbon_width)
    ink = (1 - smooth(.12, .59, width + .137 * grain)) * (0.7 + .29 * math.sin(phase * 1.6) ** 2)
    red = (1 - smooth(.048, .24, width)) * (.45 + .55 * grain)
    heat = (1 - smooth(.013, .083, width)) * (1 - smooth(.035, .29, lag))
    wisps = (1 - smooth(.008, .039, abs(distance + .30 * taper + .076 * math.sin(u * 27 + v * 7)))) * (1 - smooth(.40, .7, lag))
    fragments = smooth(.70, .97, grain) * smooth(.07, .47, width) * (1 - smooth(.43, .61, width))
    a = max(ink * .99, red) * fade * taper
    r = (.023 * ink + .91 * red + 1.55 * heat + .46 * wisps + .86 * fragments) * fade * taper
    g = (.002 * ink + .027 * red + .95 * heat + .085 * wisps + .15 * fragments) * fade * taper
    b = (.012 * ink + .044 * red + .52 * heat + .09 * wisps + .08 * fragments) * fade * taper
    return (srgb(r), srgb(g), srgb(b), int(a * 255))

def chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

def bake():
    scanlines = []
    for row in range(ROWS):
        for y in range(HEIGHT):
            scanline = bytearray([0])
            v = 1 - y / (HEIGHT - 1)
            profile = []
            for x in range(WIDTH):
                u = x / (WIDTH - 1)
                phase = 71 * v + 22 * u + 3 * math.sin(u * 47)
                grain = .5 + .5 * math.sin(phase) * math.sin(127 * u - 33 * v)
                profile.append((u, grain, phase))
            for col in range(COLUMNS):
                age = (row * COLUMNS + col) / (ROWS * COLUMNS - 1) * 1.28
                for u, grain, phase in profile:
                    scanline.extend(cut(u, v, age, grain, phase))
            scanlines.append(scanline)
    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", WIDTH * COLUMNS, HEIGHT * ROWS, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(b"".join(scanlines), 9)) + chunk(b"IEND", b"")
    target = Path(__file__).resolve().parents[2] / "Game/Assets/Resources/FX/Tex/reaper_sweep_flipbook.png"
    target.write_bytes(png)
    print(target)

if __name__ == "__main__":
    bake()
