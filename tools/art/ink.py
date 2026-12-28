"""Inkleap art kit: the Sumie palette and ink-brush drawing primitives, copied from the frozen concept kit."""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

# Sumie theme from unity/_shared/THEMES.md
PAPER = (0xF1, 0xEA, 0xD9)
INK = (0x1B, 0x1B, 0x1B)
INK2 = (0x4A, 0x4A, 0x4A)
INK3 = (0x6B, 0x6B, 0x6B)
RED = (0xD7, 0x38, 0x1F)
TEXT = INK
FONTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Fonts") + os.sep


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def font(size, kind="serif"):
    f = {"serif": "NotoSerifDisplay-Black.ttf", "serifb": "NotoSerifDisplay-Black.ttf",
         "sans": "NotoSans-Medium.ttf", "sansb": "NotoSans-Bold.ttf", "serifr": "NotoSerifDisplay-Regular.ttf"}[kind]
    return ImageFont.truetype(FONTS + f, size)


def paper(W, H, seed=1):
    rnd = random.Random(seed)
    img = Image.new("RGB", (W, H), PAPER)
    d = ImageDraw.Draw(img, "RGBA")
    for _ in range(int(W * H / 900)):
        x, y = rnd.uniform(0, W), rnd.uniform(0, H)
        L = rnd.uniform(4, 22)
        a = rnd.uniform(0, math.pi)
        c = (120, 105, 80, rnd.randint(6, 16)) if rnd.random() < 0.6 else (255, 255, 250, rnd.randint(10, 30))
        d.line([(x, y), (x + L * math.cos(a), y + L * math.sin(a))], fill=c, width=1)
    # soft vignette
    v = Image.new("L", (W, H), 0)
    vd = ImageDraw.Draw(v)
    vd.ellipse([-W * 0.25, -H * 0.4, W * 1.25, H * 1.4], fill=255)
    v = v.filter(ImageFilter.GaussianBlur(W / 12))
    dark = Image.new("RGB", (W, H), mix(PAPER, (150, 130, 100), 0.35))
    return Image.composite(img, dark, v)


def wash(img, poly, color, alpha, blur):
    """Ink-wash: a blurred, translucent fill."""
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).polygon(poly, fill=alpha)
    if blur:
        m = m.filter(ImageFilter.GaussianBlur(blur))
    img.paste(Image.new("RGB", img.size, color), (0, 0), m)


def mountains(img, horizon, offset=0.0, seed=3, layers=3):
    W, H = img.size
    rnd = random.Random(seed)
    for li in range(layers):
        far = layers - li
        amp = H * (0.08 + 0.05 * li)
        base = horizon - H * (0.05 + 0.10 * far)
        ph = [rnd.uniform(0, 6.28) for _ in range(4)]
        pts = []
        par = offset * (0.15 + 0.2 * li)
        for xi in range(0, W + 20, 12):
            x = xi + par
            y = base - amp * (0.55 * abs(math.sin(x / (W * 0.21) + ph[0])) + 0.3 * math.sin(x / (W * 0.09) + ph[1]) ** 2
                              + 0.15 * math.sin(x / (W * 0.037) + ph[2]))
            pts.append((xi, y))
        pts += [(W + 20, horizon + 40), (0, horizon + 40)]
        wash(img, pts, mix(PAPER, INK3, 0.25 + 0.18 * li), 150 + 30 * li, 6 + 6 * far)
    # mist band at the horizon
    wash(img, [(0, horizon - H * 0.10), (W, horizon - H * 0.12), (W, horizon + 10), (0, horizon + 10)], PAPER, 120, H * 0.05)


def brush_line(d, pts, width, color, alpha=255, seed=0, dry=0.0, taper=True):
    """A brush stroke along pts: overlapping dabs whose radius tapers at both ends; dry>0 breaks it into bristles."""
    rnd = random.Random(seed)
    n = len(pts)
    seg = []
    for i in range(n - 1):
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]
        L = math.hypot(x1 - x0, y1 - y0)
        k = max(1, int(L / max(1.0, width * 0.06)))
        for j in range(k):
            seg.append((x0 + (x1 - x0) * j / k, y0 + (y1 - y0) * j / k))
    seg.append(pts[-1])
    m = len(seg)
    bristles = [rnd.uniform(-0.45, 0.45) for _ in range(9)] if dry else None
    for i, (x, y) in enumerate(seg):
        u = i / max(1, m - 1)
        w = width * (math.sin(math.pi * min(1, max(0, u))) ** 0.35 if taper else 1.0)
        w *= 1 + 0.03 * math.sin(i * 0.05 + seed)
        if dry and u > 0.25:
            for b in bristles:
                if rnd.random() < dry * u:
                    continue
                r = max(1, w * 0.09)
                d.ellipse([x - r, y + b * w - r, x + r, y + b * w + r], fill=color + (alpha,))
        else:
            r = w / 2
            d.ellipse([x - r, y - r, x + r, y + r], fill=color + (alpha,))


def jag(x0, x1, y, rnd, amp, step=10):
    pts = []
    x = x0
    while x < x1:
        pts.append((x, y + rnd.uniform(-amp, amp)))
        x += step
    pts.append((x1, y + rnd.uniform(-amp, amp)))
    return pts


def thorn(d, x, y, w, h, color=INK, seed=0, down=False):
    """A curved ink thorn with its base at (x..x+w, y); down=True hangs it from y."""
    rnd = random.Random(seed)
    s = -1 if down else 1
    tipx = x + w * (0.5 + rnd.uniform(-0.06, 0.06))
    pts = []
    for i in range(9):
        u = i / 8
        pts.append((x + (tipx - x) * u + w * 0.08 * math.sin(u * math.pi), y - s * h * (u ** 0.9)))
    for i in range(9):
        u = 1 - i / 8
        pts.append((x + w - (x + w - tipx) * u - w * 0.05 * math.sin(u * math.pi), y - s * h * (u ** 1.1)))
    d.polygon(pts, fill=color + (255,))


def enso(d, cx, cy, r, width, color=INK, alpha=255, gap=0.12, seed=0, start=-1.9):
    pts = []
    n = 60
    for i in range(n + 1):
        a = start + (2 * math.pi * (1 - gap)) * i / n
        rr = r * (1 + 0.015 * math.sin(i * 0.9 + seed))
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    brush_line(d, pts, width, color, alpha, seed=seed, dry=0.35)


def pip(img, cx, cy, r, sx=1.0, sy=1.0, look=1.0, blink=False, shadow_y=None):
    """Pip, the red ink drop. sx/sy squash and stretch, anchored at the bottom."""
    d = ImageDraw.Draw(img, "RGBA")
    if shadow_y is not None:
        sw = r * 1.1 * (1 - min(0.6, (shadow_y - (cy + r)) / (r * 10)))
        d.ellipse([cx - sw, shadow_y - r * 0.16, cx + sw, shadow_y + r * 0.12], fill=INK + (50,))
    rx, ry = r * sx, r * sy
    by = cy + r
    ccy = by - ry
    pts = []
    for i in range(48):
        a = 2 * math.pi * i / 48
        k = 1 + 0.025 * math.sin(a * 5 + 1.3)
        pts.append((cx + rx * k * math.cos(a), ccy + ry * k * math.sin(a)))
    d.polygon([(px, py + r * 0.05) for px, py in pts], fill=mix(RED, INK, 0.35) + (255,))
    d.polygon(pts, fill=RED + (255,))
    d.ellipse([cx - rx * 0.55, ccy - ry * 0.72, cx - rx * 0.05, ccy - ry * 0.38], fill=(255, 235, 220, 90))
    ex = cx + rx * 0.28 * look
    for dx in (-0.2, 0.2):
        x = ex + dx * rx
        if blink:
            d.line([(x - rx * 0.09, ccy - ry * 0.05), (x + rx * 0.09, ccy - ry * 0.05)], fill=INK + (255,), width=max(2, int(r * 0.08)))
        else:
            d.ellipse([x - rx * 0.075, ccy - ry * 0.2, x + rx * 0.075, ccy + ry * 0.08], fill=INK + (255,))


def trail(img, pts, r, seed=0):
    """Dry-brush trail from old (first) to new (last) positions: red ink fading into grey bristles."""
    d = ImageDraw.Draw(img, "RGBA")
    rnd = random.Random(seed)
    n = len(pts)
    for i, (x, y) in enumerate(pts):
        u = (i + 1) / n
        c = mix(INK3, RED, u ** 1.5)
        rad = r * (0.25 + 0.6 * u)
        for b in (-0.55, -0.25, 0.0, 0.25, 0.55):
            if rnd.random() > 0.35 + 0.65 * u:
                continue
            rr = max(1.0, rad * 0.32)
            d.ellipse([x - rr, y + b * rad - rr, x + rr, y + b * rad + rr], fill=c + (int(60 + 170 * u),))


def splat(img, cx, cy, r, seed=0, t=1.0, color=RED):
    """Death splatter; t in 0..1 grows it."""
    d = ImageDraw.Draw(img, "RGBA")
    rnd = random.Random(seed)
    d.ellipse([cx - r * 0.9 * t, cy - r * 0.6 * t, cx + r * 0.9 * t, cy + r * 0.6 * t], fill=color + (230,))
    for i in range(22):
        a = rnd.uniform(0, 2 * math.pi)
        dist = r * rnd.uniform(0.8, 3.2) * t
        rr = r * rnd.uniform(0.07, 0.28) * (1.2 - 0.4 * t)
        x, y = cx + dist * math.cos(a), cy + dist * math.sin(a) * 0.8
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=color + (220,))
        if i % 3 == 0:
            d.line([(cx + dist * 0.5 * math.cos(a), cy + dist * 0.4 * math.sin(a)), (x, y)], fill=color + (150,), width=max(1, int(rr * 0.6)))


def blossom(d, cx, cy, r, filled=True, alpha=255):
    for k in range(5):
        a = -math.pi / 2 + k * 2 * math.pi / 5
        px, py = cx + r * 0.55 * math.cos(a), cy + r * 0.55 * math.sin(a)
        pr = r * 0.45
        if filled:
            d.ellipse([px - pr, py - pr, px + pr, py + pr], fill=mix(RED, PAPER, 0.25) + (alpha,))
        else:
            d.ellipse([px - pr, py - pr, px + pr, py + pr], outline=INK3 + (alpha,), width=max(1, int(r * 0.12)))
    d.ellipse([cx - r * 0.18, cy - r * 0.18, cx + r * 0.18, cy + r * 0.18], fill=(INK if filled else INK3) + (alpha,))


def seal(img, cx, cy, s, text="CLEAR", alpha=235, rot=-6):
    """Square red seal stamp with Pip's leap mark and a word."""
    tile = Image.new("RGBA", (int(s * 1.5), int(s * 1.5)), (0, 0, 0, 0))
    d = ImageDraw.Draw(tile, "RGBA")
    o = s * 0.25
    rnd = random.Random(7)
    d.rounded_rectangle([o, o, o + s, o + s], radius=s * 0.08, fill=RED + (alpha,))
    d.rounded_rectangle([o + s * 0.07, o + s * 0.07, o + s * 0.93, o + s * 0.93], radius=s * 0.05, outline=PAPER + (255,), width=max(2, int(s * 0.035)))
    d.arc([o + s * 0.2, o + s * 0.18, o + s * 0.8, o + s * 0.75], 200, 340, fill=PAPER + (255,), width=max(2, int(s * 0.05)))
    d.ellipse([o + s * 0.62, o + s * 0.2, o + s * 0.74, o + s * 0.32], fill=PAPER + (255,))
    f = font(int(s * 0.2), "sansb")
    tw = d.textlength(text, font=f)
    d.text((o + s / 2 - tw / 2, o + s * 0.58), text, font=f, fill=PAPER + (255,))
    for _ in range(int(s * 1.2)):  # worn stamp speckle
        x, y = rnd.uniform(o, o + s), rnd.uniform(o, o + s)
        rr = rnd.uniform(0.5, s * 0.012)
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(0, 0, 0, 0))
    tile = tile.rotate(rot, resample=Image.BICUBIC)
    img.paste(tile, (int(cx - tile.width / 2), int(cy - tile.height / 2)), tile)


def text_c(d, cx, y, s, f, fill=TEXT):
    w = d.textlength(s, font=f)
    d.text((cx - w / 2, y), s, font=f, fill=fill)
