import json
import math
import os
import subprocess
import sys
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_music  # noqa: E402
import gen_sfx  # noqa: E402
import synth  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(HERE))
MUSIC_DIR = os.path.join(ROOT, "Assets", "_Project", "Audio", "Music")
SFX_DIR = os.path.join(ROOT, "Assets", "_Project", "Audio", "Sfx")
RATE = synth.RATE
LEVELS = list(range(1, 11))


def tiny(num=1, bpm=120.0, beats=16.0, taps=(9.5, 12.25)):
    return {"num": num, "bpm": bpm, "beats": beats, "seconds": beats * 60.0 / bpm,
            "tempo": [{"beat": 0.0, "bpm": bpm}], "playTaps": list(taps)}


def probe(path):
    out = subprocess.run(
        ["ffprobe", "-v", "error", "-show_entries", "stream=codec_name,channels,sample_rate:format=duration",
         "-of", "json", path], capture_output=True, text=True, check=True).stdout
    data = json.loads(out)
    return data["streams"][0], float(data["format"]["duration"])


def rms(samples, a, b):
    seg = samples[max(0, a):b]
    return math.sqrt(sum(s * s for s in seg) / max(1, len(seg)))


class Grid(unittest.TestCase):
    def test_beat_k_lands_on_the_rounded_sample_of_its_second_for_every_level(self):
        for n in LEVELS:
            lv = gen_music.load_level(n)
            events = gen_music.plan(lv)
            beats = {e.beat: e.sample for e in events if e.voice == "taiko"}
            self.assertTrue(beats, n)
            for beat, sample in beats.items():
                self.assertEqual(round(gen_music.seconds_at(lv["tempo"], beat) * RATE), sample, (n, beat))

    def test_tempo_change_moves_beats_off_the_constant_tempo_grid(self):
        lv = gen_music.load_level(10)
        self.assertGreater(len(lv["tempo"]), 1)
        late = lv["tempo"][-1]["beat"] + 4
        constant = round(late * 60.0 / lv["bpm"] * RATE)
        self.assertNotEqual(constant, gen_music.beat_sample(lv["tempo"], late))

    def test_length_is_level_seconds_plus_two_second_tail(self):
        for n in LEVELS:
            lv = gen_music.load_level(n)
            self.assertEqual(round((lv["seconds"] + 2.0) * RATE), gen_music.total_samples(lv), n)


class Arrangement(unittest.TestCase):
    def test_a_cue_note_sounds_on_every_play_tap(self):
        for n in LEVELS:
            lv = gen_music.load_level(n)
            cues = sorted(e.sample for e in gen_music.plan(lv) if e.voice == "cue")
            want = sorted(round(gen_music.seconds_at(lv["tempo"], t) * RATE) for t in lv["playTaps"])
            self.assertEqual(want, cues, n)

    def test_first_eight_beats_are_percussion_only(self):
        for n in LEVELS:
            lv = gen_music.load_level(n)
            early = [e for e in gen_music.plan(lv) if e.beat < 8 and e.voice not in ("cue",)]
            self.assertIn("taiko", {e.voice for e in early}, n)
            self.assertFalse({e.voice for e in early} - {"taiko", "shaker"}, n)

    def test_taiko_on_beats_one_and_three_of_every_bar(self):
        lv = gen_music.load_level(3)
        hits = sorted(e.beat for e in gen_music.plan(lv) if e.voice == "taiko")
        self.assertEqual([b for b in range(int(lv["beats"])) if b % 4 in (0, 2)], hits)

    def test_shaker_is_eighths_early_and_sixteenths_from_level_six(self):
        def shakers(n):
            lv = gen_music.load_level(n)
            return [e.beat for e in gen_music.plan(lv) if e.voice == "shaker" and 8 <= e.beat < 9]
        self.assertEqual([8.5], [b for b in shakers(5) if b % 1])
        self.assertEqual([8.25, 8.5, 8.75], [b for b in shakers(6) if b % 1])

    def test_melody_uses_only_the_yo_pentatonic(self):
        for n in LEVELS:
            lv = gen_music.load_level(n)
            key = gen_music.key_of(n)
            for e in gen_music.plan(lv):
                if e.voice in ("melody", "cue", "bass"):
                    self.assertIn((e.midi - key) % 12, gen_music.YO_STEPS, (n, e))

    def test_plan_is_deterministic_and_levels_differ(self):
        a = gen_music.plan(gen_music.load_level(2))
        self.assertEqual(a, gen_music.plan(gen_music.load_level(2)))
        melody = lambda n: [e.midi for e in gen_music.plan(gen_music.load_level(n)) if e.voice == "melody"][:16]
        self.assertNotEqual(melody(2), melody(3))


class Render(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.lv = tiny()
        cls.audio = gen_music.render(cls.lv)

    def test_length_matches_seconds_plus_tail(self):
        self.assertEqual(round((self.lv["seconds"] + 2.0) * RATE), len(self.audio))

    def test_render_is_deterministic(self):
        self.assertEqual(self.audio, gen_music.render(self.lv))

    def test_peak_is_below_clipping_and_not_silent(self):
        peak = max(abs(s) for s in self.audio)
        self.assertLessEqual(peak, 0.9)
        self.assertGreater(peak, 0.3)

    def test_the_tail_fades_to_silence(self):
        self.assertLess(max(abs(s) for s in self.audio[-RATE // 10:]), 0.01)

    def test_a_taiko_onset_is_louder_than_the_moment_before_it(self):
        win = RATE // 60
        for beat in (2, 4, 6):
            at = gen_music.beat_sample(self.lv["tempo"], beat)
            self.assertGreater(rms(self.audio, at, at + win), 4 * rms(self.audio, at - win, at) + 0.01, beat)

    def test_the_cue_note_is_audible_at_the_tap(self):
        win = RATE // 50
        at = gen_music.beat_sample(self.lv["tempo"], 9.5)
        self.assertGreater(rms(self.audio, at, at + win), 2 * rms(self.audio, at - win, at))


class Sfx(unittest.TestCase):
    def test_every_effect_is_short_audible_and_unclipped(self):
        self.assertEqual({"leap", "land", "splash", "stamp"}, set(gen_sfx.NAMES))
        for name in gen_sfx.NAMES:
            s = gen_sfx.render(name)
            self.assertTrue(0.08 < len(s) / RATE < 1.5, name)
            self.assertTrue(0.2 < max(abs(x) for x in s) <= 0.9, name)
            self.assertLess(abs(s[-1]), 0.002, name)

    def test_the_stamp_is_lower_than_the_swish(self):
        zcr = lambda s: sum(1 for a, b in zip(s, s[1:]) if (a < 0) != (b < 0)) / len(s)
        self.assertLess(zcr(gen_sfx.render("stamp")), zcr(gen_sfx.render("leap")))

    def test_effects_are_deterministic(self):
        self.assertEqual(gen_sfx.render("splash"), gen_sfx.render("splash"))


class Committed(unittest.TestCase):
    def test_every_level_has_an_ogg_of_the_right_length(self):
        for n in LEVELS:
            lv = gen_music.load_level(n)
            stream, dur = probe(os.path.join(MUSIC_DIR, "L%02d.ogg" % n))
            self.assertEqual(("vorbis", 1, "44100"), (stream["codec_name"], stream["channels"], stream["sample_rate"]), n)
            self.assertAlmostEqual(lv["seconds"] + 2.0, dur, delta=0.05, msg=str(n))

    def test_the_four_effects_are_committed(self):
        for name in gen_sfx.NAMES:
            stream, dur = probe(os.path.join(SFX_DIR, name + ".ogg"))
            self.assertEqual("vorbis", stream["codec_name"])
            self.assertLess(dur, 1.6)

    def test_encoding_is_reproducible(self):
        import tempfile
        with tempfile.TemporaryDirectory() as d:
            wav = os.path.join(d, "a.wav")
            synth.write_wav(wav, gen_music.render(tiny(beats=8, taps=(5.0,))))
            outs = []
            for i in range(2):
                o = os.path.join(d, "%d.ogg" % i)
                synth.encode_ogg(wav, o)
                outs.append(open(o, "rb").read())
            self.assertEqual(outs[0], outs[1])


if __name__ == "__main__":
    unittest.main()
