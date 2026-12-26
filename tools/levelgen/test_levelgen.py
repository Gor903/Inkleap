import json
import os
import sys
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import generate  # noqa: E402
import levels  # noqa: E402

CONCEPT = os.path.expanduser("~/Desktop/games/game-artifacts/Inkleap/docs/concept/levels.json")


def tiny(phrases, rest=()):
    lv = levels.Level(0, "t", 100, "", phrases)
    lv.blossom_rest = list(rest)
    return levels.build(lv)


def blossoms(lv):
    return [e for e in lv.els if e[0] == "blossom"]


class PhraseEdits(unittest.TestCase):
    def test_l3_uses_bgs_at_indices_9_and_14_only(self):
        ph = levels.LEVELS[2].phrases
        self.assertEqual("bgs", ph[9])
        self.assertEqual("bgs", ph[14])
        self.assertEqual(2, ph.count("bgs"))
        self.assertNotIn("bg", ph)

    def test_bgs_shape(self):
        self.assertEqual([("block", 1.5, 2, 1), ("gap", 3.5, 1.5), ("block", 5.0, 3, 1)], levels.P("bgs"))

    def test_other_levels_keep_bg(self):
        self.assertIn("bg", levels.LEVELS[3].phrases)
        self.assertIn("bg", levels.LEVELS[9].phrases)


class Blossoms(unittest.TestCase):
    def test_phrase_blossoms_trimmed_to_three_in_x_order(self):
        lv = tiny(["rest", "wind"] * 5)
        self.assertEqual(3, len(blossoms(lv)))
        self.assertEqual([8 + 4.5, 24 + 4.5, 40 + 4.5], [b[1] for b in blossoms(lv)])

    def test_rest_blossom_placed_mid_phrase_at_1_75(self):
        lv = tiny(["rest", "rest", "rest"], rest=[2])
        self.assertEqual([("blossom", 20.0, 1.75)], blossoms(lv))

    def test_simulate_collects_blossom_when_pip_passes_within_reach(self):
        lv = tiny(["rest", "rest", "rest"], rest=[1])
        out = []
        self.assertTrue(levels.simulate(lv, [11.0], mask_out=out)[0])
        self.assertEqual([1], out)

    def test_simulate_misses_blossom_without_a_tap(self):
        lv = tiny(["rest", "rest", "rest"], rest=[1])
        out = []
        levels.simulate(lv, [], mask_out=out)
        self.assertEqual([0], out)

    def test_blossom_pick_radius(self):
        self.assertEqual(0.5, levels.BLOSSOM_PICK)


class ElementJson(unittest.TestCase):
    def test_field_mapping_per_kind(self):
        cases = {
            ("thorn", 4.0, 1.0): dict(kind="thorn", x=4.0, a=1.0, b=0.0),
            ("gap", 4.0, 2.0): dict(kind="gap", x=4.0, a=2.0, b=0.0),
            ("block", 1.0, 2, 3): dict(kind="block", x=1.0, a=2.0, b=3.0),
            ("ceil", 2.0, 1.5, 1.6): dict(kind="ceil", x=2.0, a=1.5, b=1.6),
            ("plank", 1.0, 1.0, 4.5): dict(kind="plank", x=1.0, a=1.0, b=4.5),
            ("lotus", 2.0): dict(kind="lotus", x=2.0, a=0.0, b=0.0),
            ("wind", 0.0, 8): dict(kind="wind", x=0.0, a=8.0, b=0.0),
            ("stamp", 3.0, 1.0, 3.0): dict(kind="stamp", x=3.0, a=1.0, b=3.0),
            ("fog", 0.0, 8): dict(kind="fog", x=0.0, a=8.0, b=0.0),
            ("blossom", 4.0, 1.75): dict(kind="blossom", x=4.0, a=1.75, b=0.0),
        }
        for e, want in cases.items():
            self.assertEqual(want, generate.element_json(e), e)


class GeneratedLevel(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.level, cls.cases = generate.gen_level(1)

    def test_table_numbers_match_concept(self):
        lv = self.level
        self.assertEqual((15, 262, 562), (len(lv["solutionTaps"]), lv["tightestWindowMs"], lv["medianWindowMs"]))

    def test_json_shape(self):
        keys = {"num", "name", "bpm", "adds", "beats", "seconds", "tempo", "phrases", "elements", "solutionTaps",
                "playTaps", "blossomTaps", "tightestWindowMs", "medianWindowMs"}
        self.assertEqual(keys, set(self.level))
        self.assertEqual({"beat": 0.0, "bpm": 100.0}, self.level["tempo"][0])
        self.assertEqual({"kind", "x", "a", "b"}, set(self.level["elements"][0]))

    def test_exactly_three_blossoms(self):
        self.assertEqual(3, sum(1 for e in self.level["elements"] if e["kind"] == "blossom"))

    def test_play_and_blossom_taps_behave(self):
        lv = levels.LEVELS[0]
        self.assertTrue(levels.simulate(lv, self.level["playTaps"])[0])
        out = []
        self.assertTrue(levels.simulate(lv, self.level["blossomTaps"], mask_out=out)[0])
        self.assertEqual([7], out)

    def test_blossom_taps_add_at_most_one_eighth_grid_tap_per_blossom(self):
        taps = list(self.level["blossomTaps"])
        base = self.level["playTaps"] if all(t in taps for t in self.level["playTaps"]) else self.level["solutionTaps"]
        extra = [t for t in taps if t not in base] if all(t in taps for t in base) else None
        self.assertIsNotNone(extra)
        self.assertLessEqual(len(extra), 3)
        self.assertTrue(all(abs(t * 8 - round(t * 8)) < 1e-9 for t in extra))

    def test_parity_cases(self):
        self.assertTrue(150 <= len(self.cases) <= 200, len(self.cases))
        labels = [c["label"] for c in self.cases]
        self.assertEqual(24, sum(1 for s in labels if s.startswith("random")))
        for need in ("solution", "centred", "blossom", "none"):
            self.assertIn(need, labels)
        self.assertTrue(any(s.startswith("last-pass") for s in labels))
        self.assertTrue(any(s.startswith("first-fail") for s in labels))
        self.assertEqual({"level", "label", "taps", "alive", "cause", "x", "mask"}, set(self.cases[0]))
        sol = next(c for c in self.cases if c["label"] == "solution")
        self.assertTrue(sol["alive"])
        self.assertEqual(self.level["beats"], sol["x"])

    def test_cases_record_the_simulation(self):
        lv = levels.LEVELS[0]
        for c in self.cases[::17]:
            out = []
            ok, x, cause, _ = levels.simulate(lv, c["taps"], mask_out=out)
            self.assertEqual((ok, cause, x, out[0]), (c["alive"], c["cause"], c["x"], c["mask"]))


class RandomTaps(unittest.TestCase):
    def test_seeded_by_level_and_index(self):
        lv = levels.LEVELS[0]
        a = generate.random_taps(lv, [4.0, 12.0], 1, 5)
        self.assertEqual(a, generate.random_taps(lv, [4.0, 12.0], 1, 5))
        self.assertNotEqual(a, generate.random_taps(lv, [4.0, 12.0], 1, 6))


class ConceptCheck(unittest.TestCase):
    @unittest.skipUnless(os.path.exists(CONCEPT), "concept not present")
    def test_l1_equals_concept(self):
        level, _ = generate.gen_level(1)
        with open(CONCEPT) as f:
            concept = json.load(f)
        generate.check_concept(level, concept[0])
        level["solutionTaps"] = level["solutionTaps"][:-1]
        with self.assertRaises(AssertionError):
            generate.check_concept(level, concept[0])


if __name__ == "__main__":
    unittest.main()
