#!/usr/bin/env python3
"""Draws every Inkleap sprite with the concept's ink brush kit at 256 px per world unit (1 unit = 1 beat) into Assets/_Project/Art."""
import argparse
import json
import math
import os
import random
import sys
from collections import OrderedDict, namedtuple

from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ink  # noqa: E402
from ink import INK, INK2, INK3, PAPER, RED, mix  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART_DIR = os.path.join(ROOT, "Assets", "_Project", "Art")
PPU = 256
BEAT = PPU
SS = 2
OPAQUE = 255
WASH_WHITE = mix(PAPER, (255, 255, 255), 0.3)

Spec = namedtuple("Spec", "group w h pivot tile border ss solid draw")
SPECS = OrderedDict()


def sprite(name, group, w, h, pivot=(0.5, 0.5), tile="", border=(0, 0, 0, 0), ss=SS, solid=False):
    def deco(fn):
        SPECS[name] = Spec(group, w, h, pivot, tile, border, ss, solid, fn)
        return fn
    return deco


def render(name):
    """The sprite as an RGBA image: drawn on black and on white, so translucency is recovered exactly."""
    s = SPECS[name]
    offsets = {"": [(0, 0)], "x": [(-s.w, 0), (0, 0), (s.w, 0)], "y": [(0, -s.h), (0, 0), (0, s.h)],
               "xy": [(ox, oy) for ox in (-s.w, 0, s.w) for oy in (-s.h, 0, s.h)]}[s.tile]

    def draw_on(bg):
        im = Image.new("RGB", (s.w * s.ss, s.h * s.ss), s.solid or (bg, bg, bg))
        for ox, oy in offsets:
            s.draw(im, s.ss, ox, oy)
        return im.resize((s.w, s.h), Image.LANCZOS) if s.ss != 1 else im

    if s.solid:
        return draw_on(0).convert("RGBA")
    black, white = draw_on(0), draw_on(OPAQUE)
    alpha = ImageChops.invert(ImageChops.subtract(white, black).convert("L"))
    bd, ad = black.tobytes(), alpha.tobytes()
    out = bytearray(len(ad) * 4)
    for i, a in enumerate(ad):
        if a:
            f = OPAQUE / a
            out[4 * i] = min(OPAQUE, int(bd[3 * i] * f + 0.5))
            out[4 * i + 1] = min(OPAQUE, int(bd[3 * i + 1] * f + 0.5))
            out[4 * i + 2] = min(OPAQUE, int(bd[3 * i + 2] * f + 0.5))
            out[4 * i + 3] = a
    return Image.frombytes("RGBA", (s.w, s.h), bytes(out))


def D(img):
    return ImageDraw.Draw(img, "RGBA")


def x_stroke(d, k, w, y, thick, seed, ox, color=INK, alpha=OPAQUE, amp=5, step=8, flecks=0):
    """A horizontal brush stroke made of dabs on a period-w grid, so it repeats with no seam."""
    rnd = random.Random(seed)
    n = w // step
    vals = [rnd.uniform(-amp, amp) for _ in range(n)]
    spots = [[(rnd.uniform(-1, 1), rnd.uniform(0.45, 1.1), rnd.uniform(0.04, 0.1)) for _ in range(flecks)] for _ in range(n)]
    for i in range(n):
        x = (i * step + ox) * k
        r = thick / 2 * k * (1 + 0.04 * math.sin(2 * math.pi * 3 * i / n))
        yy = (y + vals[i]) * k
        d.ellipse([x - r, yy - r, x + r, yy + r], fill=color + (alpha,))
        for dx, dy, rr in spots[i]:
            sr = rr * thick * k
            d.ellipse([x + dx * step * k - sr, yy + dy * r - sr, x + dx * step * k + sr, yy + dy * r + sr], fill=color + (alpha,))


def x_brush(d, k, w, y, thick, seed, ox, amp, step, color=INK, alpha=OPAQUE):
    """Concept ink.brush_line over ink.jag on a period-w grid: wavy points joined by straight runs of dense dabs, so the stroke repeats with no seam."""
    rnd = random.Random(seed)
    n = max(1, round(w / step))
    vals = [rnd.uniform(-amp, amp) for _ in range(n)]
    dab = max(1.0, thick * 0.06)
    for i in range(int(w / dab)):
        x = i * dab
        f = x / w * n
        j = int(f)
        yy = y + vals[j % n] + (vals[(j + 1) % n] - vals[j % n]) * (f - j)
        r = thick / 2 * (1 + 0.03 * math.sin(2 * math.pi * 3 * x / w))
        d.ellipse([(x + ox - r) * k, (yy - r) * k, (x + ox + r) * k, (yy + r) * k], fill=color + (alpha,))


def wrap_lines(d, k, lines, ox, oy, color, width):
    for x0, y0, x1, y1 in lines:
        d.line([((x0 + ox) * k, (y0 + oy) * k), ((x1 + ox) * k, (y1 + oy) * k)], fill=color, width=max(1, int(width * k)))


# ---------------------------------------------------------------- world: ground
# Concept scene.py: a 0.2 beat brush through points 0.3 beat apart that wander 0.02 beat.
@sprite("ground_stroke", "World", 4 * BEAT, 96, tile="x")
def _(img, k, ox, oy):
    x_brush(D(img), k, 4 * BEAT, 40, 0.2 * BEAT, 1, ox, amp=0.02 * BEAT, step=0.3 * BEAT)


@sprite("ground_fill", "World", 256, 256, (0.5, 1.0), tile="xy", solid=mix(PAPER, INK3, 0.18))
def _(img, k, ox, oy):
    d = D(img)
    rnd = random.Random(2)
    lines = []
    for _ in range(40):
        x, y = rnd.uniform(0, 256), rnd.uniform(0, 256)
        lines.append((x, y, x + rnd.uniform(10, 40), y + rnd.uniform(-2, 2)))
    wrap_lines(d, k, lines, ox, oy, mix(PAPER, INK3, 0.32) + (120,), 2)


@sprite("ground_ticks", "World", 4 * BEAT, 96, (0.0, 1.0), tile="x")
def _(img, k, ox, oy):
    d = D(img)
    for b in range(4):
        length = 72 if b == 0 else 36
        x = (b * BEAT + ox) * k
        d.line([(x, 10 * k), (x, (10 + length) * k)], fill=INK2 + (150,), width=7 * k)


@sprite("gap_wash", "World", 256, 768, (0.5, 1.0))
def _(img, k, ox, oy):
    ink.wash(img, [(24 * k, 0), (232 * k, 0), (232 * k, 768 * k), (24 * k, 768 * k)], INK2, 150, 30 * k)
    ink.wash(img, [(60 * k, 190 * k), (196 * k, 190 * k), (196 * k, 768 * k), (60 * k, 768 * k)], INK, 160, 100 * k)


def crack(img, k, flip):
    rnd = random.Random(7)
    pts = [(32 + rnd.uniform(-6, 3), i * 28) for i in range(10)]
    if flip:
        pts = [(64 - x, y) for x, y in pts]
    ink.brush_line(D(img), [(x * k, y * k) for x, y in pts], 18 * k, INK2, 200, seed=5, dry=0.5)


@sprite("gap_edge_l", "World", 64, 256, (0.5, 1.0))
def _(img, k, ox, oy):
    crack(img, k, False)


@sprite("gap_edge_r", "World", 64, 256, (0.5, 1.0))
def _(img, k, ox, oy):
    crack(img, k, True)


# ---------------------------------------------------------------- world: obstacles
@sprite("stone_tile", "World", 256, 256, tile="xy", solid=INK)
def _(img, k, ox, oy):
    d = D(img)
    rnd = random.Random(5)
    lines = []
    for _ in range(36):
        x, y = rnd.uniform(0, 256), rnd.uniform(0, 256)
        lines.append((x, y, x + rnd.uniform(50, 170), y + rnd.uniform(-6, 6)))
    wrap_lines(d, k, lines, ox, oy, INK2 + (170,), 5)


@sprite("stone_cap", "World", 4 * BEAT, 64, (0.5, 0.5), tile="x")
def _(img, k, ox, oy):
    x_stroke(D(img), k, 4 * BEAT, 32, 30, 3, ox, amp=4)


@sprite("beam", "World", 4 * BEAT, 64, (0.5, 0.5), tile="x")
def _(img, k, ox, oy):
    x_stroke(D(img), k, 4 * BEAT, 32, 40, 5, ox, amp=4)


def thorn_sprite(name, seed, down):
    @sprite(name, "World", 128, 160, (0.5, 0.05) if not down else (0.5, 0.95))
    def _(img, k, ox, oy):
        ink.thorn(D(img), 4 * k, (8 if down else 152) * k, 120 * k, 141 * k, INK, seed=seed, down=down)


for _i in range(3):
    thorn_sprite("thorn_%d" % _i, _i * 3 + 1, False)
for _i in range(2):
    thorn_sprite("thorn_down_%d" % _i, _i * 3 + 20, True)


@sprite("lotus", "World", 320, 192, (0.5, 0.14))
def _(img, k, ox, oy):
    d = D(img)
    cx, cy = 160 * k, 150 * k
    d.ellipse([cx - 153 * k, cy - 25 * k, cx + 153 * k, cy + 25 * k], fill=INK2 + (OPAQUE,))
    for ang in (-50, -25, 0, 25, 50):
        a = math.radians(ang)
        length, wd = (141 if ang == 0 else 123) * k, 33 * k
        tip = (cx + length * math.sin(a), cy - length * math.cos(a))
        nx, ny = math.cos(a) * wd, math.sin(a) * wd
        mid = (cx + length * 0.5 * math.sin(a), cy - length * 0.5 * math.cos(a))
        d.polygon([(cx, cy), (mid[0] - nx, mid[1] - ny), tip, (mid[0] + nx, mid[1] + ny)],
                  fill=mix(PAPER, INK3, 0.12) + (OPAQUE,), outline=INK + (OPAQUE,), width=8 * k)
    d.ellipse([cx - 18 * k, cy - 51 * k, cx + 18 * k, cy - 15 * k], fill=RED + (OPAQUE,))


def plank(img, k, hollow, crackled):
    d = D(img)
    box = [6 * k, 16 * k, 250 * k, 48 * k]
    if hollow:
        d.rounded_rectangle(box, radius=12 * k, outline=INK2 + (OPAQUE,), width=6 * k)
        return
    d.rounded_rectangle(box, radius=12 * k, fill=INK2 + (OPAQUE,))
    d.line([(128 * k, 14 * k), (128 * k, 50 * k)], fill=INK + (OPAQUE,), width=8 * k)
    if crackled:
        d.line([(40 * k, 30 * k), (96 * k, 36 * k), (110 * k, 26 * k)], fill=PAPER + (160,), width=4 * k)
        d.line([(160 * k, 24 * k), (210 * k, 38 * k)], fill=PAPER + (160,), width=4 * k)


@sprite("plank_solid", "World", 256, 64, border=(28, 0, 28, 0))
def _(img, k, ox, oy):
    plank(img, k, False, False)


@sprite("plank_hollow", "World", 256, 64, border=(28, 0, 28, 0))
def _(img, k, ox, oy):
    plank(img, k, True, False)


@sprite("plank_crack", "World", 256, 64, border=(28, 0, 28, 0))
def _(img, k, ox, oy):
    plank(img, k, False, True)


@sprite("stamp_body", "World", 256, 448, (0.5, 0.01))
def _(img, k, ox, oy):
    d = D(img)
    top, bot = 4, 444
    d.rounded_rectangle([0, top * k, 256 * k, bot * k], radius=15 * k, fill=INK + (OPAQUE,))
    d.rectangle([15 * k, (bot - 31) * k, 241 * k, bot * k], fill=RED + (OPAQUE,))
    d.rounded_rectangle([46 * k, (top + 77) * k, 210 * k, (top + 230) * k], radius=12 * k, outline=INK3 + (OPAQUE,), width=8 * k)


@sprite("stamp_rope", "World", 32, 512, (0.5, 1.0), tile="y")
def _(img, k, ox, oy):
    D(img).line([(16 * k, 0), (16 * k, img.height)], fill=INK2 + (OPAQUE,), width=15 * k)


@sprite("stamp_shadow", "World", 320, 64)
def _(img, k, ox, oy):
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).ellipse([20 * k, 18 * k, 300 * k, 46 * k], fill=OPAQUE)
    m = m.filter(ImageFilter.GaussianBlur(4 * k))
    img.paste(Image.new("RGB", img.size, INK), (0, 0), m)


@sprite("kite", "World", 192, 320, (0.5, 0.7))
def _(img, k, ox, oy):
    d = D(img)
    kx, ky, s = 96 * k, 96 * k, 90 * k
    d.polygon([(kx, ky - s), (kx + 0.7 * s, ky), (kx, ky + 1.1 * s), (kx - 0.7 * s, ky)], fill=INK2 + (200,))
    d.line([(kx, ky + 1.1 * s), (kx - 40 * k, ky + 170 * k), (kx - 20 * k, ky + 220 * k)], fill=INK3 + (140,), width=5 * k)


def gust(img, k, seed):
    d = D(img)
    rnd = random.Random(seed)
    for row in range(2):
        y0 = (36 + 56 * row) * k
        pts = [((24 + s * 50) * k, y0 + 14 * k * math.sin(s * 0.9 + rnd.uniform(0, 2))) for s in range(7)]
        ink.brush_line(d, pts, 13 * k, INK3, 120, seed=seed + row, dry=0.4)
        cx, cy = pts[-1]
        d.arc([cx - 60 * k, cy - 60 * k, cx + 26 * k, cy + 26 * k], 270, 120, fill=INK3 + (120,), width=9 * k)


for _i in range(3):
    sprite("gust_%d" % _i, "World", 448, 160)(lambda img, k, ox, oy, s=_i * 5 + 1: gust(img, k, s))


@sprite("fog", "World", 512, 640, (0.5, 0.0), border=(160, 120, 160, 120))
def _(img, k, ox, oy):
    # Clear at the sprite's edge and solid inside its 9-slice border, so a wide fog hides what it covers and only its edges are soft.
    ink.wash(img, [(80 * k, 60 * k), (432 * k, 60 * k), (432 * k, 580 * k), (80 * k, 580 * k)], WASH_WHITE, 240, 24 * k)


@sprite("ripple", "World", 384, 96)
def _(img, k, ox, oy):
    d = D(img)
    for i in range(3):
        rr = (40 + 56 * i) * k
        d.arc([192 * k - rr, 48 * k - rr * 0.35, 192 * k + rr, 48 * k + rr * 0.35], 180, 360, fill=INK2 + (200 - 60 * i,), width=8 * k)


@sprite("ring_land", "World", 384, 64)
def _(img, k, ox, oy):
    D(img).ellipse([12 * k, 16 * k, 372 * k, 48 * k], outline=INK + (200,), width=8 * k)


@sprite("enso_gate", "World", 896, 896)
def _(img, k, ox, oy):
    ink.enso(D(img), 448 * k, 448 * k, 384 * k, 56 * k, INK, OPAQUE, gap=0.08, seed=9, start=1.2)


@sprite("blossom", "World", 160, 160)
def _(img, k, ox, oy):
    ink.blossom(D(img), 80 * k, 80 * k, 72 * k, filled=True)


@sprite("blossom_empty", "World", 160, 160)
def _(img, k, ox, oy):
    ink.blossom(D(img), 80 * k, 80 * k, 72 * k, filled=False)


# ---------------------------------------------------------------- Pip and effects
PIP_R = 67


def pip_sprite(img, k, blink):
    ink.pip(img, 96 * k, (180 - PIP_R) * k, PIP_R * k, blink=blink)


@sprite("pip", "Fx", 192, 192, (0.5, 0.0625))
def _(img, k, ox, oy):
    pip_sprite(img, k, False)


@sprite("pip_blink", "Fx", 192, 192, (0.5, 0.0625))
def _(img, k, ox, oy):
    pip_sprite(img, k, True)


@sprite("droplet", "Fx", 40, 40)
def _(img, k, ox, oy):
    D(img).ellipse([4 * k, 4 * k, 36 * k, 36 * k], fill=RED + (OPAQUE,))


@sprite("splat", "Fx", 640, 448)
def _(img, k, ox, oy):
    ink.splat(img, 320 * k, 224 * k, 62 * k, seed=3, t=1.0)


# White so the run tints it: Pip red at the head fading into the chosen trail's ink.
@sprite("trail_dot", "Fx", 48, 48)
def _(img, k, ox, oy):
    D(img).ellipse([8 * k, 8 * k, 40 * k, 40 * k], fill=(OPAQUE, OPAQUE, OPAQUE, OPAQUE))


@sprite("trail_dot_grey", "Fx", 48, 48)
def _(img, k, ox, oy):
    D(img).ellipse([8 * k, 8 * k, 40 * k, 40 * k], fill=INK3 + (OPAQUE,))


@sprite("seal_clear", "Fx", 384, 384)
def _(img, k, ox, oy):
    ink.seal(img, 192 * k, 192 * k, 256 * k, "CLEAR", alpha=OPAQUE)


# ---------------------------------------------------------------- backgrounds
@sprite("paper", "Bg", 1024, 1024, tile="xy", ss=1, solid=PAPER)
def _(img, k, ox, oy):
    d = D(img)
    rnd = random.Random(1)
    for _ in range(1100):
        x, y = rnd.uniform(0, 1024), rnd.uniform(0, 1024)
        length, a = rnd.uniform(4, 22), rnd.uniform(0, math.pi)
        c = (120, 105, 80, rnd.randint(6, 16)) if rnd.random() < 0.6 else (255, 255, 250, rnd.randint(10, 30))
        d.line([(x + ox, y + oy), (x + ox + length * math.cos(a), y + oy + length * math.sin(a))], fill=c, width=1)


@sprite("vignette", "Bg", 1024, 512, ss=1)
def _(img, k, ox, oy):
    w, h = img.size
    v = Image.new("L", img.size, 0)
    ImageDraw.Draw(v).ellipse([-w * 0.1, -h * 0.2, w * 1.1, h * 1.2], fill=OPAQUE)
    v = ImageChops.invert(v.filter(ImageFilter.GaussianBlur(w / 10)))
    img.paste(Image.new("RGB", img.size, mix(PAPER, (150, 130, 100), 0.35)), (0, 0), v)


@sprite("enso_moon", "Bg", 512, 512)
def _(img, k, ox, oy):
    ink.enso(D(img), 256 * k, 256 * k, 180 * k, 14 * k, INK3, 110, seed=4)


MOUNTAIN_W, MOUNTAIN_H = 2048, 640
MOUNTAIN_LAYERS = {"far": (0, (1, 1, 3), 24), "mid": (1, (1, 3, 5), 18), "near": (2, (2, 5, 7), 12)}


def mountain(img, ox, oy, layer):
    li, (fa, fb, fc), blur = MOUNTAIN_LAYERS[layer]
    rnd = random.Random(3 + li)
    ph = [rnd.uniform(0, 6.28) for _ in range(3)]
    amp = MOUNTAIN_H * (0.16 + 0.05 * li)
    base = MOUNTAIN_H * (0.62 - 0.03 * (2 - li))
    w = MOUNTAIN_W
    pts = []
    for x in range(-w, 2 * w + 1, 8):
        u = 2 * math.pi * x / w
        y = base - amp * (0.55 * abs(math.sin(fa * u / 2 + ph[0])) + 0.3 * math.sin(fb * u / 2 + ph[1]) ** 2 + 0.15 * math.sin(fc * u + ph[2]))
        pts.append((x + w, y))
    pts += [(3 * w, MOUNTAIN_H + 60), (0, MOUNTAIN_H + 60)]
    big = Image.new("RGB", (3 * w, MOUNTAIN_H), img.getpixel((0, 0)))
    ink.wash(big, pts, mix(PAPER, INK3, 0.25 + 0.18 * li), 150 + 30 * li, blur)
    img.paste(big.crop((w, 0, 2 * w, MOUNTAIN_H)), (0, 0))


for _n in MOUNTAIN_LAYERS:
    sprite("mountains_" + _n, "Bg", MOUNTAIN_W, MOUNTAIN_H, (0.5, 0.0), tile="x", ss=1)(lambda img, k, ox, oy, n=_n: mountain(img, ox, oy, n) if ox == 0 else None)


@sprite("mist", "Bg", 2048, 256, tile="x", ss=1)
def _(img, k, ox, oy):
    if ox == 0:
        big = Image.new("RGB", (6144, 256), img.getpixel((0, 0)))
        ink.wash(big, [(0, 70), (6144, 70), (6144, 190), (0, 190)], PAPER, 120, 40)
        img.paste(big.crop((2048, 0, 4096, 256)), (0, 0))


# Concept mockups.py menu(): the gameplay hills washed over the whole page, cropped to the rows they cover; UiLayout.Menu places it there.
MENU_W, MENU_H, MENU_HORIZON = 1560, 720, 0.78
MENU_HILLS_TOP, MENU_HILLS_BOTTOM = 224, 584


@sprite("menu_hills", "Bg", MENU_W, MENU_HILLS_BOTTOM - MENU_HILLS_TOP)
def _(img, k, ox, oy):
    page = Image.new("RGB", (MENU_W * k, MENU_H * k), img.getpixel((0, 0)))
    ink.mountains(page, MENU_H * k * MENU_HORIZON, seed=5)
    img.paste(page.crop((0, MENU_HILLS_TOP * k, MENU_W * k, MENU_HILLS_BOTTOM * k)), (0, 0))


# ---------------------------------------------------------------- UI
@sprite("btn_stroke", "Ui", 512, 48, border=(24, 0, 24, 0))
def _(img, k, ox, oy):
    ink.brush_line(D(img), [(16 * k, 30 * k), (496 * k, 26 * k)], 12 * k, INK, OPAQUE, seed=3, dry=0.4)


@sprite("btn_red", "Ui", 512, 128, border=(56, 0, 56, 0))
def _(img, k, ox, oy):
    ink.brush_line(D(img), [(40 * k, 64 * k), (472 * k, 64 * k)], 112 * k, RED, OPAQUE, seed=1, dry=0.25)


@sprite("btn_grey", "Ui", 512, 128, border=(56, 0, 56, 0))
def _(img, k, ox, oy):
    ink.brush_line(D(img), [(40 * k, 64 * k), (472 * k, 64 * k)], 112 * k, INK3, OPAQUE, seed=1, dry=0.25)


@sprite("progress_bg", "Ui", 256, 32, border=(16, 0, 16, 0))
def _(img, k, ox, oy):
    D(img).rounded_rectangle([0, 2 * k, 256 * k, 30 * k], radius=14 * k, fill=mix(PAPER, INK3, 0.35) + (OPAQUE,))


@sprite("progress_fill", "Ui", 256, 32, border=(16, 0, 16, 0))
def _(img, k, ox, oy):
    D(img).rounded_rectangle([0, 2 * k, 256 * k, 30 * k], radius=14 * k, fill=RED + (OPAQUE,))


@sprite("best_marker", "Ui", 16, 64)
def _(img, k, ox, oy):
    D(img).line([(8 * k, 4 * k), (8 * k, 60 * k)], fill=INK + (200,), width=6 * k)


def node(img, k, color, seed):
    d = D(img)
    d.ellipse([14 * k, 14 * k, 210 * k, 210 * k], fill=PAPER + (OPAQUE,))
    ink.enso(d, 112 * k, 112 * k, 90 * k, 20 * k, color, OPAQUE, seed=seed)


@sprite("node", "Ui", 224, 224)
def _(img, k, ox, oy):
    node(img, k, INK, 2)


@sprite("node_locked", "Ui", 224, 224)
def _(img, k, ox, oy):
    node(img, k, INK3, 2)


@sprite("path", "Ui", 256, 32, tile="x")
def _(img, k, ox, oy):
    x_stroke(D(img), k, 256, 16, 10, 4, ox, color=INK3, alpha=160, amp=2, step=4)


@sprite("card", "Ui", 512, 512, border=(72, 72, 72, 72))
def _(img, k, ox, oy):
    D(img).rounded_rectangle([6 * k, 6 * k, 506 * k, 506 * k], radius=40 * k, fill=PAPER + (OPAQUE,), outline=INK3 + (OPAQUE,), width=6 * k)


def stroke(img, k, pts, width, color=INK, **kw):
    ink.brush_line(D(img), [(x * k, y * k) for x, y in pts], width * k, color, OPAQUE, taper=False, **kw)


# Concept draw_hud: two tapered 9 x 30 px strokes 16 px apart, drawn here at the 96 / 72 the HUD scales the icon by.
@sprite("icon_pause", "Ui", 96, 96)
def _(img, k, ox, oy):
    for i, x in enumerate((37.33, 58.67)):
        ink.brush_line(D(img), [(x * k, 28 * k), (x * k, 68 * k)], 12 * k, INK, OPAQUE, seed=int(i * 16))


@sprite("icon_back", "Ui", 96, 96)
def _(img, k, ox, oy):
    stroke(img, k, [(62, 20), (30, 48), (62, 76)], 13)


@sprite("icon_lock", "Ui", 96, 96)
def _(img, k, ox, oy):
    d = D(img)
    d.arc([30 * k, 12 * k, 66 * k, 56 * k], 180, 360, fill=INK3 + (OPAQUE,), width=8 * k)
    d.rounded_rectangle([22 * k, 44 * k, 74 * k, 84 * k], radius=8 * k, fill=INK3 + (OPAQUE,))


@sprite("icon_check", "Ui", 96, 96)
def _(img, k, ox, oy):
    stroke(img, k, [(20, 52), (40, 72), (78, 26)], 13)


@sprite("icon_restart", "Ui", 96, 96)
def _(img, k, ox, oy):
    d = D(img)
    d.arc([20 * k, 20 * k, 76 * k, 76 * k], 30, 320, fill=INK + (OPAQUE,), width=10 * k)
    d.polygon([(72 * k, 14 * k), (84 * k, 40 * k), (56 * k, 38 * k)], fill=INK + (OPAQUE,))


@sprite("icon_home", "Ui", 96, 96)
def _(img, k, ox, oy):
    stroke(img, k, [(16, 48), (48, 18), (80, 48)], 11)
    stroke(img, k, [(26, 46), (26, 78), (70, 78), (70, 46)], 11)


@sprite("icon_sound", "Ui", 96, 96)
def _(img, k, ox, oy):
    d = D(img)
    d.polygon([(18 * k, 38 * k), (36 * k, 38 * k), (56 * k, 20 * k), (56 * k, 76 * k), (36 * k, 58 * k), (18 * k, 58 * k)], fill=INK + (OPAQUE,))
    d.arc([46 * k, 30 * k, 74 * k, 66 * k], 300, 60, fill=INK + (OPAQUE,), width=7 * k)
    d.arc([46 * k, 20 * k, 86 * k, 76 * k], 305, 55, fill=INK + (OPAQUE,), width=7 * k)


@sprite("icon_music", "Ui", 96, 96)
def _(img, k, ox, oy):
    d = D(img)
    d.ellipse([20 * k, 54 * k, 48 * k, 76 * k], fill=INK + (OPAQUE,))
    d.line([(45 * k, 64 * k), (45 * k, 18 * k)], fill=INK + (OPAQUE,), width=8 * k)
    d.polygon([(45 * k, 18 * k), (74 * k, 30 * k), (74 * k, 46 * k), (45 * k, 36 * k)], fill=INK + (OPAQUE,))


@sprite("icon_vibrate", "Ui", 96, 96)
def _(img, k, ox, oy):
    d = D(img)
    d.rounded_rectangle([34 * k, 14 * k, 62 * k, 82 * k], radius=8 * k, outline=INK + (OPAQUE,), width=7 * k)
    for x in (16, 80):
        d.line([(x * k, 34 * k), (x * k, 62 * k)], fill=INK + (OPAQUE,), width=7 * k)


@sprite("icon_ads", "Ui", 96, 96)
def _(img, k, ox, oy):
    d = D(img)
    d.rounded_rectangle([10 * k, 24 * k, 86 * k, 72 * k], radius=10 * k, outline=INK + (OPAQUE,), width=6 * k)
    ink.text_c(d, 48 * k, 32 * k, "Ad", ink.font(30 * k, "sansb"), INK)
    d.line([(14 * k, 80 * k), (82 * k, 16 * k)], fill=INK + (OPAQUE,), width=7 * k)


@sprite("icon_app", "Ui", 512, 512, solid=PAPER)
def _(img, k, ox, oy):
    d = D(img)
    ink.enso(d, 380 * k, 130 * k, 90 * k, 12 * k, INK3, 110, seed=2)
    ink.brush_line(d, [(-20 * k, 420 * k)] + [(x * k, 420 * k + 4 * k * math.sin(x * 0.07)) for x in range(0, 521, 20)], 60 * k, INK, OPAQUE, seed=1, taper=False)
    for i, x in enumerate((60, 120)):
        ink.thorn(d, x * k, 396 * k, 44 * k, 56 * k, INK, seed=i)
    ink.pip(img, 280 * k, 250 * k, 100 * k)


# ---------------------------------------------------------------- output
def entry(name):
    s = SPECS[name]
    return {"name": name, "path": "%s/%s.png" % (s.group, name), "width": s.w, "height": s.h,
            "pivot": list(s.pivot), "tile": s.tile, "border": list(s.border)}


def write_all(only=None):
    names = [n for n in SPECS if not only or n in only]
    for name in names:
        path = os.path.join(ART_DIR, entry(name)["path"])
        os.makedirs(os.path.dirname(path), exist_ok=True)
        render(name).save(path, optimize=True)
    with open(os.path.join(ART_DIR, "art-manifest.json"), "w") as f:
        json.dump({"ppu": PPU, "sprites": [entry(n) for n in SPECS]}, f, indent=1)
        f.write("\n")
    return names


SHEETS = {
    "sheet-1-world": ["ground_stroke", "ground_fill", "ground_ticks", "gap_wash", "gap_edge_l", "gap_edge_r", "stone_tile", "stone_cap", "beam",
                      "thorn_0", "thorn_1", "thorn_2", "thorn_down_0", "thorn_down_1", "lotus", "plank_solid", "plank_hollow", "plank_crack",
                      "stamp_body", "stamp_rope", "stamp_shadow", "kite", "gust_0", "gust_1", "gust_2", "fog", "ripple", "ring_land", "blossom", "blossom_empty"],
    "sheet-2-pip-fx": ["pip", "pip_blink", "droplet", "splat", "trail_dot", "trail_dot_grey", "seal_clear", "enso_gate", "enso_moon"],
    "sheet-3-ui": ["btn_stroke", "btn_red", "btn_grey", "progress_bg", "progress_fill", "best_marker", "node", "node_locked", "path", "card",
                   "icon_pause", "icon_back", "icon_lock", "icon_check", "icon_restart", "icon_home", "icon_sound", "icon_music", "icon_vibrate", "icon_ads", "icon_app"],
    "sheet-4-backgrounds": ["paper", "vignette", "mountains_far", "mountains_mid", "mountains_near", "mist", "menu_hills"],
}


def contact_sheet(names, path, width=2400, scale=0.5, pad=24):
    """Sprites on rice paper with their names, for comparing against the concept images."""
    label = ink.font(18, "sans")
    items = []
    for n in names:
        im = Image.open(os.path.join(ART_DIR, entry(n)["path"])).convert("RGBA")
        f = min(scale, (width - 2 * pad) / im.width)
        items.append((n, im.resize((max(1, int(im.width * f)), max(1, int(im.height * f))), Image.LANCZOS)))
    rows, row, x = [], [], pad
    for n, im in items:
        if x + im.width + pad > width and row:
            rows.append(row)
            row, x = [], pad
        row.append((n, im, x))
        x += im.width + pad
    rows.append(row)
    height = pad + sum(max(im.height for _, im, _ in r) + 40 + pad for r in rows)
    sheet = Image.new("RGB", (width, height), PAPER)
    d = ImageDraw.Draw(sheet)
    y = pad
    for r in rows:
        rh = max(im.height for _, im, _ in r)
        for n, im, x in r:
            d.rectangle([x - 1, y - 1, x + im.width, y + im.height], outline=mix(PAPER, INK3, 0.3))
            sheet.paste(im, (x, y), im)
            d.text((x, y + rh + 6), n, font=label, fill=INK2)
        y += rh + 40 + pad
    sheet.save(path)


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--only", nargs="*", help="draw just these sprites")
    ap.add_argument("--sheets", help="also write contact sheets into this directory")
    args = ap.parse_args()
    for n in write_all(args.only):
        print(n)
    if args.sheets:
        os.makedirs(args.sheets, exist_ok=True)
        for name, names in SHEETS.items():
            contact_sheet(names, os.path.join(args.sheets, name + ".png"))


if __name__ == "__main__":
    main()
