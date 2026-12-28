import json
import os
import sys
import unittest

from PIL import Image, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_art  # noqa: E402
import ink  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(HERE))
ART_DIR = os.path.join(ROOT, "Assets", "_Project", "Art")
FONT_DIR = os.path.join(ROOT, "Assets", "_Project", "Fonts")
AUDIO_DIR = os.path.join(ROOT, "Assets", "_Project", "Audio")
PPU = 256
BEAT = PPU
RED_HUE_MIN = 50
SIZE_BUDGET_MB = 25

REQUIRED = """
ground_stroke ground_fill ground_ticks gap_wash gap_edge_l gap_edge_r stone_tile stone_cap beam
thorn_0 thorn_1 thorn_2 thorn_down_0 thorn_down_1 lotus plank_solid plank_hollow plank_crack
stamp_body stamp_rope stamp_shadow kite gust_0 gust_1 gust_2 fog ripple enso_gate blossom blossom_empty
pip pip_blink droplet splat trail_dot trail_dot_grey seal_clear ring_land
paper vignette enso_moon mountains_far mountains_mid mountains_near mist menu_hills
btn_stroke btn_red btn_grey progress_bg progress_fill best_marker node node_locked path card
icon_pause icon_back icon_lock icon_check icon_restart icon_home icon_sound icon_music icon_vibrate icon_ads icon_app
""".split()

RED_ALLOWED = {"pip", "pip_blink", "droplet", "splat", "seal_clear", "lotus", "stamp_body", "blossom",
               "btn_red", "progress_fill", "icon_app"}


def manifest():
    with open(os.path.join(ART_DIR, "art-manifest.json")) as f:
        return json.load(f)


def entries():
    return {e["name"]: e for e in manifest()["sprites"]}


def load(name):
    return Image.open(os.path.join(ART_DIR, entries()[name]["path"])).convert("RGBA")


def col_diff(a, b):
    return sum(abs(x - y) for p, q in zip(a, b) for x, y in zip(p, q)) / (4.0 * len(a))


def edge_gap(img, axis):
    """Mean difference between the two opposite edges, and between neighbouring lines in the middle."""
    w, h = img.size
    lines = (lambda i: [img.getpixel((i, y)) for y in range(h)], w) if axis == "x" else (lambda i: [img.getpixel((x, i)) for x in range(w)], h)
    line, n = lines
    samples = [col_diff(line(i), line(i + 1)) for i in range(1, n - 2, max(1, n // 24))]
    return col_diff(line(0), line(n - 1)), sum(samples) / len(samples)


class Manifest(unittest.TestCase):
    def test_every_planned_sprite_is_listed_and_on_disk(self):
        got = entries()
        self.assertEqual([], sorted(set(REQUIRED) - set(got)))
        for name in REQUIRED:
            self.assertTrue(os.path.isfile(os.path.join(ART_DIR, got[name]["path"])), name)

    def test_all_sprites_are_256_pixels_per_unit_and_match_their_png(self):
        m = manifest()
        self.assertEqual(PPU, m["ppu"])
        for e in m["sprites"]:
            img = load(e["name"])
            self.assertEqual((e["width"], e["height"]), img.size, e["name"])
            self.assertTrue(0 <= e["pivot"][0] <= 1 and 0 <= e["pivot"][1] <= 1, e["name"])
            self.assertLessEqual(max(img.size), 2048, e["name"])

    def test_every_png_equals_what_the_generator_renders(self):
        for name in ("thorn_0", "pip", "lotus", "stamp_body", "mountains_mid", "paper", "btn_red", "icon_app"):
            self.assertIsNone(ImageChops.difference(load(name), gen_art.render(name).convert("RGBA")).getbbox(), name)

    def test_rendering_is_deterministic(self):
        for name in ("thorn_1", "splat", "gust_2"):
            self.assertEqual(gen_art.render(name).tobytes(), gen_art.render(name).tobytes(), name)

    def test_art_and_audio_stay_inside_the_repo_budget(self):
        total = 0
        for base in (ART_DIR, AUDIO_DIR):
            for dp, _, fs in os.walk(base):
                total += sum(os.path.getsize(os.path.join(dp, f)) for f in fs)
        self.assertLess(total / 1e6, SIZE_BUDGET_MB)


class Palette(unittest.TestCase):
    def test_red_appears_only_in_pip_seals_blossoms_and_the_lotus_heart_family(self):
        for name in REQUIRED:
            img = load(name)
            reds = sum(1 for r, g, b, a in img.getdata() if a >= 16 and r - g >= RED_HUE_MIN and r - b >= RED_HUE_MIN)
            if name in RED_ALLOWED:
                self.assertGreater(reds, 0, name)
            else:
                self.assertEqual(0, reds, name)

    def test_the_red_is_exactly_the_palette_red(self):
        for name in ("pip", "seal_clear", "btn_red", "progress_fill", "lotus", "stamp_body", "icon_app"):
            img = load(name)
            self.assertGreater(sum(1 for p in img.getdata() if p == ink.RED + (255,)), 20, name)

    def test_blossoms_use_the_concepts_softened_red(self):
        soft = ink.mix(ink.RED, ink.PAPER, 0.25) + (255,)
        self.assertGreater(sum(1 for p in load("blossom").getdata() if p == soft), 500)

    def test_ink_sprites_are_solid_palette_ink(self):
        for name in ("thorn_0", "stone_tile", "beam", "ground_stroke", "stone_cap"):
            solid = [p for p in load(name).getdata() if p[3] == 255]
            self.assertGreater(len(solid), 100, name)
            share = sum(1 for p in solid if p[:3] == ink.INK) / len(solid)
            self.assertGreater(share, 0.5, name)

    def test_paper_is_the_page_colour_family(self):
        px = list(load("paper").getdata())
        r = sum(p[0] for p in px) / len(px)
        g = sum(p[1] for p in px) / len(px)
        b = sum(p[2] for p in px) / len(px)
        for got, want in zip((r, g, b), ink.PAPER):
            self.assertAlmostEqual(want, got, delta=6)
        self.assertTrue(all(p[3] == 255 for p in px))


class Tiling(unittest.TestCase):
    def test_tiles_are_seamless_across_the_repeat_edge(self):
        e = entries()
        tiled = [n for n in REQUIRED if e[n]["tile"]]
        self.assertGreaterEqual(len(tiled), 10)
        for name in tiled:
            img = load(name)
            axes = ["x"] if e[name]["tile"] == "x" else ["x", "y"] if e[name]["tile"] == "xy" else ["y"]
            for axis in axes:
                edge, inner = edge_gap(img, axis)
                self.assertLessEqual(edge, max(2.0, 2.5 * inner), (name, axis, edge, inner))

    def test_ground_ticks_sit_on_beats_with_a_long_tick_on_the_bar(self):
        img = load("ground_ticks")
        self.assertEqual(4 * BEAT, img.width)

        def height_at(x):
            return max(sum(1 for y in range(img.height) if img.getpixel((xx, y))[3] > 40) for xx in range(x - 2, x + 3))
        self.assertGreater(height_at(0 + 2), height_at(BEAT) * 1.4)
        for k in (1, 2, 3):
            self.assertGreater(height_at(k * BEAT), 6)
        self.assertEqual(0, max(sum(1 for y in range(img.height) if img.getpixel((x, y))[3] > 40) for x in (BEAT // 2, BEAT + BEAT // 2)))


class Scale(unittest.TestCase):
    def bbox(self, name):
        return load(name).getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()

    def test_thorn_is_about_half_a_beat_wide_and_taller_than_wide(self):
        l, t, r, b = self.bbox("thorn_0")
        self.assertTrue(0.4 * BEAT < r - l < 0.6 * BEAT, r - l)
        self.assertTrue(0.45 * BEAT < b - t < 0.65 * BEAT, b - t)

    def test_pip_is_a_ball_of_about_half_a_beat(self):
        l, t, r, b = self.bbox("pip")
        self.assertTrue(0.45 * BEAT < r - l < 0.62 * BEAT, r - l)
        self.assertTrue(0.45 * BEAT < b - t < 0.62 * BEAT, b - t)

    def test_pip_stands_on_its_pivot_and_blinks(self):
        e = entries()["pip"]
        l, t, r, b = self.bbox("pip")
        self.assertLess(abs(e["pivot"][1] - (1 - b / e["height"])), 0.08)
        self.assertIsNotNone(ImageChops.difference(load("pip"), load("pip_blink")).getbbox(alpha_only=False))

    def test_mountain_layers_differ_and_are_translucent(self):
        a, b, c = (load(n) for n in ("mountains_far", "mountains_mid", "mountains_near"))
        self.assertNotEqual(a.tobytes(), b.tobytes())
        self.assertNotEqual(b.tobytes(), c.tobytes())
        for img in (a, b, c):
            self.assertTrue(any(0 < p[3] < 255 for p in img.getdata()))


    def test_ground_stroke_is_a_smooth_brush_a_fifth_of_a_beat_thick(self):
        img = load("ground_stroke").getchannel("A")
        w, h = img.size
        cols = [[y for y in range(h) if img.getpixel((x, y)) > 128] for x in range(w)]
        thick = sum(len(c) for c in cols) / w
        self.assertTrue(0.17 * BEAT < thick < 0.23 * BEAT, thick)
        for edge in ([c[0] for c in cols], [c[-1] for c in cols]):
            self.assertLessEqual(max(abs(edge[x] - edge[x - 1]) for x in range(1, w)), 2, "no bristles on either edge")
            self.assertLess(max(edge) - min(edge), 0.06 * BEAT, "gentle waviness, as jag amp 0.02 beat")
        # The concept joins a point every 0.3 beat with straight runs, so each edge turns only a few times a beat; ink above and below the centre line is its sub-pixel height.
        mid = 40
        for half in (range(0, mid), range(mid, h)):
            ink_in = [sum(img.getpixel((x, y)) for y in half) / 255 for x in range(0, w, 8)]
            turns = sum(1 for i in range(2, len(ink_in))
                        if (ink_in[i] - ink_in[i - 1]) * (ink_in[i - 1] - ink_in[i - 2]) < 0 and abs(ink_in[i] - ink_in[i - 1]) > 0.3)
            self.assertLess(turns, 4 * 4, turns)

    def test_pause_is_two_slim_tapered_strokes_of_the_concept_size(self):
        img = load("icon_pause").getchannel("A")
        # Drawn at 72 of its 96 px in the HUD, so the concept's 9 x 30 px strokes are 12 x 40 here.
        row = [x for x in range(img.width) if img.getpixel((x, img.height // 2)) > 128]
        runs = [r for r in "".join("#" if x in row else "." for x in range(img.width)).split(".") if r]
        self.assertEqual(2, len(runs))
        for r in runs:
            self.assertTrue(9 <= len(r) <= 14, len(r))
        col = [y for y in range(img.height) if img.getpixel((row[0] + 2, y)) > 128]
        self.assertTrue(34 <= len(col) <= 44, len(col))

    def test_menu_hills_are_the_concepts_layered_translucent_wash(self):
        img = load("menu_hills")
        self.assertEqual(1560, img.width)
        alpha = img.getchannel("A")
        self.assertTrue(any(0 < a < 255 for a in alpha.getdata()))
        top = [alpha.getpixel((x, 4)) for x in range(0, 1560, 20)]
        self.assertLess(max(top), 8, "clear above the far ridge")
        self.assertGreater(alpha.getpixel((780, img.height - 4)), 100, "solid wash down at the ground")


class Overlays(unittest.TestCase):
    def test_vignette_darkens_the_corners_and_leaves_the_middle_clear(self):
        img = load("vignette")
        self.assertGreater(img.getpixel((2, 2))[3], 20)
        self.assertLess(img.getpixel((img.width // 2, img.height // 2))[3], 5)


class Fonts(unittest.TestCase):
    def test_four_noto_fonts_and_the_licence_are_committed(self):
        for f in ("NotoSerifDisplay-Black.ttf", "NotoSerifDisplay-Regular.ttf", "NotoSans-Medium.ttf", "NotoSans-Bold.ttf", "OFL.txt"):
            self.assertGreater(os.path.getsize(os.path.join(FONT_DIR, f)), 1000, f)
        text = open(os.path.join(FONT_DIR, "OFL.txt")).read()
        self.assertIn("Open Font License", text)
        self.assertIn("PREAMBLE", text)


if __name__ == "__main__":
    unittest.main()
