"""Inkleap concept: level data in beat-space, a physics model, and a bot that proves every level clears with single taps.

Units: x is measured in beats (the runner covers 1 unit per beat), y in the same units. Pip is a disc of radius R.
"""
import json, math, sys
from dataclasses import dataclass, field

R = 0.25            # Pip radius
G = 3.0             # gravity, units/beat^2
V_JUMP = 3.0        # tap jump: airtime 2 beats, peak 1.5
V_LOTUS = 5.4       # lotus bounce: airtime 3.6 beats, peak ~4.9
WIND_G = 1.5        # gravity inside a wind zone: tap jump airtime 4 beats, peak 3
THORN_W, THORN_H = 0.5, 0.5
THORN_INSET, THORN_KILL_H = 0.12, 0.34
DT = 1 / 32
TAP_GRID = 1 / 8    # bot may tap on every eighth of a beat
BUFFER = 0.25       # a tap this early before landing fires on landing
BLOSSOM_PICK = 0.5  # levelgen: Pip picks a blossom when its centre is this close
BLOSSOMS_PER_LEVEL = 3
PHRASE_BEATS = 8   # every phrase is two bars of four beats
REST_BLOSSOM_BEAT = 4  # a blossom added to a rest phrase sits mid-phrase
REST_BLOSSOM_HEIGHT = 1.75


@dataclass
class Level:
    num: int
    name: str
    bpm: float
    adds: str
    phrases: list
    tempo: list = field(default_factory=list)   # (beat, bpm) changes
    els: list = field(default_factory=list)
    length: float = 0
    blossom_rest: list = field(default_factory=list)   # levelgen: rest-phrase indices that carry a blossom


# ---------- phrase library: 8-beat phrases, start and end on the ground at y=0 ----------
def thorn(x, n=1, y=0.0): return [("thorn", x + i * THORN_W, y) for i in range(n)]
def gap(x, w): return [("gap", x, w)]
def block(x, w, h): return [("block", x, w, h)]
def ceil(x, w, y): return [("ceil", x, w, y)]
def lotus(x): return [("lotus", x)]
def plank(x, fall): return [("plank", x, 1.0, fall)]          # a bridge plank over a gap, gone from beat `fall`
def wind(x, w): return [("wind", x, w)]
def stamp(x, down): return [("stamp", x, 1.0, down)]           # presses low during beats [down, down+1)
def fog(x, w): return [("fog", x, w)]
def blossom(x, y): return [("blossom", x, y)]


def P(name):
    """Phrase by name -> list of elements with x relative to phrase start."""
    L = {
        "rest": [],
        "t": thorn(4),
        "tt": thorn(2) + thorn(6),
        "t2": thorn(4, 2),
        "tq": thorn(1.2) + thorn(3.2) + thorn(5.2) + thorn(7.2),
        "t2t": thorn(2, 2) + thorn(6),
        "t3": block(1, 2, 1) + thorn(3, 3),        # triple thorn only clears from a step
        "g": gap(4, 1.0),
        "g2": gap(3.5, 1.5),
        "gt": gap(2, 1.0) + thorn(6),
        "tg": thorn(2) + gap(5.5, 1.5),
        "b": block(3, 3, 1),
        "bt": block(2, 4, 1) + thorn(4, 1, 1.0),
        "stairs": block(2, 2, 1) + block(4, 2, 2) + gap(6, 2) ,
        "bg": block(1.5, 2, 1) + gap(3.5, 2.0) + block(5.5, 2.5, 1),
        "bgs": block(1.5, 2, 1) + gap(3.5, 1.5) + block(5.0, 3, 1),   # levelgen: wider landing than bg, used by L3
        "lotus": lotus(2) + block(4, 3, 3) + blossom(5.5, 4.5),
        "lotusg": lotus(1.5) + gap(2.2, 2.6),
        "lotust": lotus(2) + thorn(3.2, 3),
        "ceil": block(2, 5, 1) + ceil(2.5, 4.5, 3.2) + thorn(4.5, 1, 1.0),
        "ceilt": ceil(2.0, 1.5, 1.6) + thorn(4.5) + ceil(5.6, 1.6, 1.6),
        "bridge": gap(1, 6) + plank(1, 99) + plank(2, 1.5) + plank(3, 99) + plank(4, 99) + plank(5, 4.5) + plank(6, 99),
        "bridge2": gap(0.5, 7) + plank(0.5, 99) + plank(1.5, 1.0) + plank(2.5, 99) + plank(3.5, 3.0) + plank(4.5, 99) + plank(5.5, 5.0) + plank(6.5, 99),
        "wind": wind(0, 8) + thorn(2, 3) + blossom(4.5, 3.0),
        "windg": wind(0, 8) + gap(2, 3.0) + thorn(7),
        "stamp": stamp(3, 3.0) + thorn(5.2),
        "stamp2": stamp(2, 2.0) + stamp(4, 4.0) + thorn(6.2),
        "fog": fog(0, 8) + thorn(2) + thorn(5.2),
        "fogg": fog(0, 8) + gap(2, 1.0) + thorn(5.5, 2),
    }
    return L[name]


LEVELS = [
    Level(1, "First Stroke", 100, "single taps over thorns",
          ["rest", "t", "rest", "t", "t", "rest", "tt", "t", "rest", "tt", "t2", "tt", "rest", "t2", "tt", "t2"]),
    Level(2, "Torn Page", 104, "gaps in the paper",
          ["rest", "g", "t", "g", "rest", "gt", "g2", "tt", "rest", "tg", "g2", "gt", "t2", "g2", "tg", "rest"]),
    Level(3, "Stone Steps", 108, "stone blocks to land on and drop from",
          ["rest", "b", "t", "b", "g", "bt", "rest", "stairs", "tt", "bgs", "b", "t3", "rest", "stairs", "bgs", "t3", "gt", "rest"]),
    Level(4, "Lotus Pond", 112, "lotus pads: an automatic high bounce",
          ["rest", "lotus", "t2t", "lotusg", "bt", "lotus", "tt", "lotust", "g2", "lotusg", "bg", "lotus", "t3", "lotust", "stairs", "lotusg", "tt", "rest"]),
    Level(5, "Hanging Ink", 116, "thorns hanging from above cap the jump",
          ["rest", "ceilt", "t", "ceil", "rest", "ceilt", "b", "ceil", "g2", "ceilt", "lotus", "ceil", "tq", "ceilt", "bt", "ceil", "rest", "rest"]),
    Level(6, "Paper Bridge", 120, "bridge planks that fall on the beat",
          ["rest", "bridge", "t", "bridge2", "rest", "bridge", "g2", "bridge2", "ceilt", "bridge", "lotus", "bridge2", "tq", "bridge", "bt", "bridge2", "rest", "rest"]),
    Level(7, "Kite Wind", 124, "wind zones: lighter gravity, long floating jumps",
          ["rest", "wind", "t", "windg", "t2t", "wind", "bridge", "windg", "tt", "wind", "lotus", "windg", "ceilt", "wind", "t3", "windg", "rest", "rest"]),
    Level(8, "Seal Press", 128, "seal stamps press down on the beat: don't jump under them",
          ["rest", "stamp", "t", "stamp2", "tq", "stamp", "g2", "stamp2", "bridge", "stamp", "wind", "stamp2", "tq", "stamp", "lotus", "stamp2", "ceil", "rest", "rest"]),
    Level(9, "Ink Fog", 132, "fog washes hide the path; play by ear and the ground ripples",
          ["rest", "fog", "t", "fogg", "rest", "fog", "stamp", "fogg", "bridge2", "fog", "lotusg", "fogg", "tq", "fog", "windg", "fogg", "stamp2", "fog", "rest", "rest"]),
    Level(10, "Last Seal", 136, "everything, and the tempo rises twice",
          ["rest", "tq", "bg", "lotusg", "ceil", "bridge2", "rest", "stamp2", "windg", "fogg", "t3", "rest", "lotust", "bridge", "stamp", "ceilt", "tq", "fog", "stairs", "windg", "rest", "rest"],
          tempo=[(0, 136), (48, 144), (112, 152)]),
]


def build(lv):
    x = 0.0
    els = []
    kept = [i for i, n in enumerate(lv.phrases) if any(e[0] == "blossom" for e in P(n))][:BLOSSOMS_PER_LEVEL]
    for i, name in enumerate(lv.phrases):
        if i in lv.blossom_rest:
            els.append(("blossom", x + REST_BLOSSOM_BEAT, REST_BLOSSOM_HEIGHT))
        for e in P(name):
            if e[0] == "blossom" and i not in kept:
                continue
            if e[0] in ("plank", "stamp"):
                e = e[:3] + (e[3] + x,)   # their beat times are phrase-relative too
            els.append((e[0], e[1] + x) + tuple(e[2:]))
        x += PHRASE_BEATS
    lv.els = els
    lv.length = x
    if not lv.tempo:
        lv.tempo = [(0, lv.bpm)]
    return lv


# ---------- world queries ----------
class World:
    def __init__(self, lv):
        self.lv = lv
        e = lv.els
        self.gaps = [(a[1], a[1] + a[2]) for a in e if a[0] == "gap"]
        self.planks = [(a[1], a[1] + a[2], a[3]) for a in e if a[0] == "plank"]
        self.blocks = [(a[1], a[1] + a[2], a[3]) for a in e if a[0] == "block"]
        self.thorns = [(a[1], a[2]) for a in e if a[0] == "thorn"]
        self.ceils = [(a[1], a[1] + a[2], a[3]) for a in e if a[0] == "ceil"]
        self.lotus = [a[1] for a in e if a[0] == "lotus"]
        self.winds = [(a[1], a[1] + a[2]) for a in e if a[0] == "wind"]
        self.stamps = [(a[1], a[1] + a[2], a[3]) for a in e if a[0] == "stamp"]
        self.blossoms = [(a[1], a[2]) for a in e if a[0] == "blossom"]

    def floor_at(self, x, t):
        """Highest surface whose span contains x (Pip's centre), or None over a hole."""
        best = None
        in_gap = any(a < x < b for a, b in self.gaps)
        if in_gap:
            for a, b, f in self.planks:
                if a <= x <= b and t < f:
                    best = 0.0
        else:
            best = 0.0
        for a, b, h in self.blocks:
            if a - R * 0.5 <= x <= b + R * 0.5:
                best = h if best is None else max(best, h)
        return best

    def gravity(self, x):
        return WIND_G if any(a <= x <= b for a, b in self.winds) else G

    def dead(self, x, y, t):
        # Pip occupies [x-R, x+R] x [y, y+2R]
        for tx, ty in self.thorns:
            if x + R > tx + THORN_INSET and x - R < tx + THORN_W - THORN_INSET and y < ty + THORN_KILL_H and y + 2 * R > ty:
                return "thorn"
        for a, b, h in self.blocks:
            if a < x + R * 0.6 < b and y < h - 0.08 and y + 2 * R > 0 and x < a + 0.4:
                return "block side"
        for a, b, cy in self.ceils:
            if x + R > a and x - R < b and y + 2 * R > cy:
                return "hanging thorn"
        for a, b, d in self.stamps:
            if x + R > a and x - R < b and d <= t < d + 1 and y + 2 * R > 1.0:
                return "stamp"
        if y < -1.5:
            return "fell"
        return None


_WORLDS = {}


def world(lv):
    w = _WORLDS.get(id(lv))
    if w is None or w.lv is not lv:
        w = _WORLDS[id(lv)] = World(lv)
    return w


def simulate(lv, taps, record=False, start=None, snaps=None, mask_out=None):
    """Run with the given tap times (beats). Returns (alive, x_reached, cause, trace).
    start: a snapshot (step, x, y, vy, grounded, pending, ti) to resume from; snaps: list to append snapshots to.
    mask_out: a list that receives the collected-blossom bitmask (bit i = i-th blossom in x order)."""
    w = world(lv)
    taps = sorted(taps)
    if start:
        step, x, y, vy, grounded, pending, ti = start
    else:
        step, x, y, vy, grounded, pending, ti = 0, 0.0, 0.0, 0.0, True, None, 0
    trace = []
    mask = 0
    n_end = int(round(lv.length / DT))
    while step < n_end:
        t = step * DT
        if snaps is not None:
            snaps.append((step, x, y, vy, grounded, pending, ti))
        while ti < len(taps) and taps[ti] <= t + 1e-9:
            pending = taps[ti]
            ti += 1
        if grounded and pending is not None and t - pending <= BUFFER + 1e-9:
            vy, grounded = V_JUMP, False
            pending = None
        if grounded and any(abs(x - lx) < 0.3 for lx in w.lotus):
            vy, grounded = V_LOTUS, False
        g = w.gravity(x)
        nx = x + DT
        if not grounded:
            vy -= g * DT
            ny = y + vy * DT
            f = w.floor_at(nx, t + DT)
            if vy <= 0 and f is not None and ny <= f <= y + 1e-9:
                ny, vy, grounded = f, 0.0, True
        else:
            f = w.floor_at(nx, t + DT)
            if f is None or f < y - 1e-6:
                grounded, vy = False, 0.0
                ny = y
            else:
                ny = f if f <= y + 1e-6 else y
        x, y, step = nx, ny, step + 1
        if record:
            trace.append((step * DT, x, y, grounded))
        c = w.dead(x, y, step * DT)
        if c:
            if mask_out is not None:
                mask_out.append(mask)
            return False, x, c, trace
        for i, (bx, by) in enumerate(w.blossoms):
            if math.hypot(x - bx, y + R - by) <= BLOSSOM_PICK:
                mask |= 1 << i
    if mask_out is not None:
        mask_out.append(mask)
    return True, x, None, trace


def _try(lv, base_snaps, taps):
    """Simulate taps whose last element is new, resuming from the base run's snapshot at that tap's step."""
    c = taps[-1]
    k = int(math.floor(c / DT + 1e-9))
    if base_snaps and k < len(base_snaps):
        s = base_snaps[k]
        s = s[:6] + (len(taps) - 1,)
        return simulate(lv, taps, start=s)
    return simulate(lv, taps)


def solve(lv, budget=60000):
    """Backtracking best-first search over tap times; undo a tap when nothing after it helps."""
    stack = []
    taps = []
    sims = 0
    while sims < budget:
        snaps = []
        ok, xr, cause, _ = simulate(lv, taps, snaps=snaps); sims += 1
        if ok:
            return taps
        start = math.floor((xr - 0.001) / TAP_GRID) * TAP_GRID
        floor = taps[-1] if taps else -1
        scored = []
        c = start
        while c > floor and c > xr - 5:
            ok2, xr2, _, _ = _try(lv, snaps, taps + [c]); sims += 1
            if ok2:
                return taps + [c]
            if xr2 > xr + 0.5:
                scored.append((xr2, c))
            c -= TAP_GRID
        scored.sort(reverse=True)
        stack.append((list(taps), [c for _, c in scored]))
        while True:
            if not stack:
                return None
            base, cs = stack[-1]
            if cs:
                taps = base + [cs.pop(0)]
                break
            stack.pop()
    return None


def windows(lv, taps):
    """For each tap, the range of shifts (in beats) that still clears the level with the other taps fixed."""
    out = []
    for i, tp in enumerate(taps):
        lo = hi = 0.0
        step = 1 / 16
        s = step
        while s < 1.0 and simulate(lv, taps[:i] + [tp - s] + taps[i + 1:])[0]:
            lo = s; s += step
        s = step
        while s < 1.0 and simulate(lv, taps[:i] + [tp + s] + taps[i + 1:])[0]:
            hi = s; s += step
        out.append((tp, lo, hi))
    return out


def bpm_at(lv, b):
    cur = lv.tempo[0][1]
    for tb, bpm in lv.tempo:
        if b >= tb:
            cur = bpm
    return cur


def seconds(lv, beats):
    s, b = 0.0, 0.0
    step = 0.25
    while b < beats:
        s += step * 60 / bpm_at(lv, b); b += step
    return s


def main():
    report = []
    for lv in LEVELS:
        build(lv)
        taps = solve(lv)
        if taps is None:
            ok, xr, cause, _ = simulate(lv, [])
            print(f"L{lv.num} UNSOLVABLE")
            sys.exit(1)
        win = windows(lv, taps)
        ms = [((lo + hi) * 60000 / bpm_at(lv, tp)) for tp, lo, hi in win]
        report.append({
            "num": lv.num, "name": lv.name, "bpm": lv.bpm, "adds": lv.adds,
            "beats": lv.length, "seconds": round(seconds(lv, lv.length), 1),
            "taps": len(taps), "taps_per_bar": round(len(taps) / (lv.length / 4), 2),
            "tightest_window_ms": round(min(ms)), "median_window_ms": round(sorted(ms)[len(ms) // 2]),
            "tempo": lv.tempo, "phrases": lv.phrases,
            "elements": [list(e) for e in lv.els], "solution_taps": taps,
        })
        print(f"L{lv.num:2} {lv.name:13} {lv.bpm:>4} bpm {report[-1]['seconds']:>5}s taps {len(taps):3} "
              f"({report[-1]['taps_per_bar']}/bar) window min {report[-1]['tightest_window_ms']}ms median {report[-1]['median_window_ms']}ms")
    with open(sys.argv[1] if len(sys.argv) > 1 else "levels.json", "w") as f:
        json.dump(report, f, indent=1)


if __name__ == "__main__":
    main()
