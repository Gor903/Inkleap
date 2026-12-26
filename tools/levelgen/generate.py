"""Writes the per-level JSON and the parity fixture the C# Core is tested against.

    python3 tools/levelgen/generate.py [--concept <levels.json>] [--levels 1,2] [--jobs N] [--out <project root>]
"""
import argparse
import json
import os
import random
import sys
from concurrent.futures import ProcessPoolExecutor

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import levels  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LEVEL_DIR = os.path.join("Assets", "_Project", "Levels")
FIXTURE = os.path.join("Assets", "_Project", "Tests", "EditMode", "Fixtures", "parity.json")

BLOSSOMS_PER_LEVEL = 3
BLOSSOM_TAP_GRID = 1 / 8      # extra taps stay on the bot's eighth-of-a-beat grid
BLOSSOM_TAP_REACH = 5.0       # how far before a blossom an extra tap is tried, in beats
WINDOW_STEP = 1 / 16          # the step levels.windows() probes in
RANDOM_CASES = 24
MIN_CASES, MAX_CASES = 150, 200
JITTER_STEPS = 16             # random cases move taps by up to this many DT steps
CASE_MODES = 3
DROP_CHANCE = 0.1
EXTRA_TAP_CHANCE = 0.5
MAX_RANDOM_TAPS = 40
MIN_RANDOM_TAPS = 3
SEED_PER_LEVEL = 1000
CONCEPT_EDITED_PHRASES = (9, 14)   # L3 phrase indices that use bgs instead of bg


def element_json(e):
    return {"kind": e[0], "x": float(e[1]), "a": float(e[2]) if len(e) > 2 else 0.0,
            "b": float(e[3]) if len(e) > 3 else 0.0}


def _run(lv, taps):
    out = []
    ok, x, cause, _ = levels.simulate(lv, taps, mask_out=out)
    return ok, x, cause, out[0]


def _rebuild(lv):
    levels.build(lv)
    levels._WORLDS.clear()


def _grid(lo, hi, step):
    k = int(-(-lo // step))
    while k * step <= hi + 1e-9:
        yield k * step
        k += 1


def extra_options(lv, taps, bit):
    """Eighth-grid extra taps that keep Pip alive and pick up blossom `bit`."""
    bx = levels.world(lv).blossoms[bit][0]
    found = []
    for c in _grid(max(0.0, bx - BLOSSOM_TAP_REACH), bx, BLOSSOM_TAP_GRID):
        ok, _, _, mask = _run(lv, taps + [c])
        if ok and mask >> bit & 1:
            found.append(c)
    return found


def choose_rest_blossoms(lv, play):
    """Rest phrases (not the first) that can host a reachable blossom, spread over the level."""
    kept = sum(1 for i, n in enumerate(lv.phrases) if any(e[0] == "blossom" for e in levels.P(n)))
    need = BLOSSOMS_PER_LEVEL - min(kept, BLOSSOMS_PER_LEVEL)
    if need <= 0:
        return []
    reachable = []
    for i, n in enumerate(lv.phrases):
        if i == 0 or n != "rest":
            continue
        lv.blossom_rest = [i]
        _rebuild(lv)
        bit = [b[0] for b in levels.world(lv).blossoms].index(8 * i + 4)
        if extra_options(lv, play, bit):
            reachable.append(i)
    if len(reachable) < need:
        raise AssertionError(f"L{lv.num}: only {len(reachable)} reachable rest blossoms, need {need}")
    return [reachable[int((j + 0.5) * len(reachable) / need)] for j in range(need)]


def _with_extras(lv, base):
    extras = []
    for bit in range(len(levels.world(lv).blossoms)):
        if _run(lv, base + extras)[3] >> bit & 1:
            continue
        options = extra_options(lv, base + extras, bit)
        if not options:
            return None
        extras.append(options[len(options) // 2])
    taps = sorted(base + extras)
    ok, _, _, mask = _run(lv, taps)
    return taps if ok and mask == (1 << BLOSSOMS_PER_LEVEL) - 1 else None


def blossom_taps(lv, play, solution):
    """A clearing tap list that picks all blossoms: a base list plus at most one eighth-grid tap per blossom.
    The centred taps are tried first; the solution taps are the fallback where centring costs a pickup."""
    for base in (play, solution):
        taps = _with_extras(lv, list(base))
        if taps is not None:
            return taps
    raise AssertionError(f"L{lv.num}: no tap list picks all blossoms with one extra tap each")


def random_taps(lv, solution, num, k):
    rng = random.Random(num * SEED_PER_LEVEL + k)
    steps = int(lv.length / levels.DT)
    if k % CASE_MODES == 0:
        n = rng.randint(MIN_RANDOM_TAPS, MAX_RANDOM_TAPS)
        return sorted(rng.randrange(steps) * levels.DT for _ in range(n))
    taps = []
    for t in solution:
        if rng.random() >= DROP_CHANCE:
            taps.append(max(0.0, t + rng.randint(-JITTER_STEPS, JITTER_STEPS) * levels.DT))
    if rng.random() < EXTRA_TAP_CHANCE:
        taps.append(rng.randrange(steps) * levels.DT)
    return sorted(taps)


def parity_cases(lv, solution, play, blossom, win):
    core = [("solution", solution), ("centred", play), ("blossom", blossom), ("none", [])]
    for i, (tp, lo, hi) in enumerate(win):
        for label, shift in (("last-pass-early", -lo), ("first-fail-early", -lo - WINDOW_STEP),
                             ("last-pass-late", hi), ("first-fail-late", hi + WINDOW_STEP)):
            core.append((f"{label}-{i}", sorted(solution[:i] + [max(0.0, tp + shift)] + solution[i + 1:])))
    seen, picked = set(), []

    def add(label, taps):
        key = tuple(taps)
        if key not in seen:
            seen.add(key)
            picked.append((label, taps))

    for label, taps in core:
        add(label, taps)
    for k in range(RANDOM_CASES):
        add(f"random-{k}", random_taps(lv, solution, lv.num, k))
    k = RANDOM_CASES
    while len(picked) < MIN_CASES:
        add(f"filler-{k}", random_taps(lv, solution, lv.num, k))
        k += 1
    cases = []
    for label, taps in picked[:MAX_CASES]:
        ok, x, cause, mask = _run(lv, taps)
        cases.append({"level": lv.num, "label": label, "taps": taps, "alive": ok, "cause": cause, "x": x, "mask": mask})
    return cases


def gen_level(num):
    lv = levels.LEVELS[num - 1]
    lv.blossom_rest = []
    _rebuild(lv)
    solution = levels.solve(lv)
    if solution is None:
        raise AssertionError(f"L{num} UNSOLVABLE")
    win = levels.windows(lv, solution)
    ms = [(lo + hi) * 60000 / levels.bpm_at(lv, tp) for tp, lo, hi in win]
    centred = sorted(tp + (hi - lo) / 2 for tp, lo, hi in win)
    play = centred if _run(lv, centred)[0] else list(solution)
    lv.blossom_rest = choose_rest_blossoms(lv, play)
    _rebuild(lv)
    blossom = blossom_taps(lv, play, solution)
    level = {
        "num": lv.num, "name": lv.name, "bpm": float(lv.bpm), "adds": lv.adds,
        "beats": float(lv.length), "seconds": round(levels.seconds(lv, lv.length), 1),
        "tempo": [{"beat": float(b), "bpm": float(p)} for b, p in lv.tempo],
        "phrases": list(lv.phrases), "elements": [element_json(e) for e in lv.els],
        "solutionTaps": solution, "playTaps": play, "blossomTaps": blossom,
        "tightestWindowMs": round(min(ms)), "medianWindowMs": round(sorted(ms)[len(ms) // 2]),
    }
    return level, parity_cases(lv, solution, play, blossom, win)


def _concept_tuple(e):
    e = list(e) + [0.0] * (4 - len(e))
    return (e[0], float(e[1]), float(e[2]), float(e[3]))


def check_concept(level, concept):
    """Everything but blossoms (and, on the edited L3, the bgs phrases and its solution) equals the concept."""
    edited = level["num"] == 3
    span = [(8 * i, 8 * i + 8) for i in CONCEPT_EDITED_PHRASES] if edited else []
    inside = lambda x: any(a <= x < b for a, b in span)  # noqa: E731
    ours = [(e["kind"], e["x"], e["a"], e["b"]) for e in level["elements"] if e["kind"] != "blossom" and not inside(e["x"])]
    theirs = [_concept_tuple(e) for e in concept["elements"] if e[0] != "blossom" and not inside(e[1])]
    assert ours == theirs, f"L{level['num']}: elements differ from the concept"
    same = [("name", "name"), ("bpm", "bpm"), ("adds", "adds"), ("beats", "beats"), ("seconds", "seconds")]
    for mine, theirs_key in same:
        assert level[mine] == concept[theirs_key], f"L{level['num']}: {mine} differs from the concept"
    assert [(t["beat"], t["bpm"]) for t in level["tempo"]] == [tuple(map(float, t)) for t in concept["tempo"]]
    assert len(level["phrases"]) == len(concept["phrases"])
    for i, (a, b) in enumerate(zip(level["phrases"], concept["phrases"])):
        assert a == b or (edited and i in CONCEPT_EDITED_PHRASES), f"L{level['num']}: phrase {i} differs"
    if not edited:
        assert level["solutionTaps"] == concept["solution_taps"], f"L{level['num']}: solution differs"
        assert len(level["solutionTaps"]) == concept["taps"]
        assert level["tightestWindowMs"] == concept["tightest_window_ms"]
        assert level["medianWindowMs"] == concept["median_window_ms"]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--concept", help="concept levels.json to compare against")
    ap.add_argument("--levels", default=",".join(str(i + 1) for i in range(len(levels.LEVELS))))
    ap.add_argument("--jobs", type=int, default=os.cpu_count())
    ap.add_argument("--out", default=ROOT)
    args = ap.parse_args()
    nums = [int(n) for n in args.levels.split(",")]
    with ProcessPoolExecutor(args.jobs) as pool:
        results = list(pool.map(gen_level, nums))
    concept = None
    if args.concept:
        with open(args.concept) as f:
            concept = {c["num"]: c for c in json.load(f)}
    os.makedirs(os.path.join(args.out, LEVEL_DIR), exist_ok=True)
    cases = []
    for level, level_cases in results:
        if concept:
            check_concept(level, concept[level["num"]])
        with open(os.path.join(args.out, LEVEL_DIR, f"L{level['num']:02d}.json"), "w") as f:
            json.dump(level, f, indent=1)
            f.write("\n")
        cases += level_cases
        print(f"L{level['num']:2} {level['name']:13} {level['bpm']:>5.0f} bpm {level['seconds']:>5}s "
              f"taps {len(level['solutionTaps']):3} window min {level['tightestWindowMs']}ms "
              f"median {level['medianWindowMs']}ms blossomTaps {len(level['blossomTaps'])} cases {len(level_cases)}")
    fixture = os.path.join(args.out, FIXTURE)
    os.makedirs(os.path.dirname(fixture), exist_ok=True)
    with open(fixture, "w") as f:
        f.write('{"cases":[\n' + ",\n".join(json.dumps(c, separators=(",", ":")) for c in cases) + "\n]}\n")


if __name__ == "__main__":
    main()
