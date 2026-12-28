#!/usr/bin/env python3
"""Renders one original track per level, beat-locked to the level's tempo map, to Assets/_Project/Audio/Music/LNN.ogg."""
import argparse
import json
import os
import random
import sys
import tempfile
from collections import namedtuple
from multiprocessing import Pool

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import synth  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LEVEL_DIR = os.path.join(ROOT, "Assets", "_Project", "Levels")
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Audio", "Music")

RATE = synth.RATE
TAIL_SECONDS = 2.0
YO_STEPS = (0, 2, 5, 7, 9)
BASE_KEY = 62
KEY_SHIFTS = (0, 2, 5, 7, 9)
MELODY_START_BEAT = 8
BAR_BEATS = 4
PHRASE_BEATS = 8
MOTIF_NOTES = 6
SIXTEENTHS_FROM_LEVEL = 6
CUE_OCTAVE = 12
BASS_OCTAVE = -24
MELODY_OCTAVE = 0
MELODY_REST_CHANCE = 0.25
MOTIF_MUTATE_CHANCE = 0.3
GAINS = {"taiko": 0.9, "shaker": 0.16, "bass": 0.55, "melody": 0.5, "cue": 0.7}
SHAKER_ACCENT = 1.0
SHAKER_SOFT = 0.55

Event = namedtuple("Event", "sample beat voice midi gain")


def load_level(num):
    with open(os.path.join(LEVEL_DIR, "L%02d.json" % num)) as f:
        return json.load(f)


def seconds_at(tempo, beat):
    secs = 0.0
    for i, seg in enumerate(tempo):
        nxt = tempo[i + 1]["beat"] if i + 1 < len(tempo) else None
        if nxt is not None and beat >= nxt:
            secs += (nxt - seg["beat"]) * 60.0 / seg["bpm"]
        else:
            return secs + (beat - seg["beat"]) * 60.0 / seg["bpm"]
    return secs


def beat_sample(tempo, beat):
    return round(seconds_at(tempo, beat) * RATE)


def total_samples(lv):
    return round((lv["seconds"] + TAIL_SECONDS) * RATE)


def key_of(num):
    return BASE_KEY + KEY_SHIFTS[(num - 1) % len(KEY_SHIFTS)]


def scale_note(key, degree):
    octave, step = divmod(degree, len(YO_STEPS))
    return key + 12 * octave + YO_STEPS[step]


def motif(rnd):
    """A short phrase as (beat offset, scale degree) pairs inside one 8-beat phrase."""
    offsets = sorted(rnd.sample([0, 0.5, 1, 1.5, 2, 3, 3.5, 4, 5, 5.5, 6, 7], MOTIF_NOTES))
    degree = rnd.randint(2, 5)
    notes = []
    for off in offsets:
        degree = max(0, min(8, degree + rnd.choice((-2, -1, -1, 0, 1, 1, 2))))
        notes.append((off, degree))
    return notes


def plan(lv):
    """Every note of the track as (sample, beat, voice, midi, gain), in time order."""
    tempo, num = lv["tempo"], lv["num"]
    key = key_of(num)
    rnd = random.Random(num * 7919)
    base = motif(rnd)
    events = []

    def add(beat, voice, midi=0, gain=1.0):
        events.append(Event(beat_sample(tempo, beat), beat, voice, midi, GAINS[voice] * gain))

    last = int(lv["beats"])
    for k in range(last):
        if k % BAR_BEATS in (0, 2):
            add(k, "taiko", gain=1.0 if k % BAR_BEATS == 0 else 0.75)
        if num >= SIXTEENTHS_FROM_LEVEL:
            for q in (0.0, 0.25, 0.5, 0.75):
                if q == 0 and k % BAR_BEATS in (0, 2):
                    continue
                add(k + q, "shaker", SHAKER_ACCENT if q in (0.0, 0.5) else SHAKER_SOFT)
        else:
            add(k + 0.5, "shaker", SHAKER_SOFT)
        if k >= MELODY_START_BEAT and k % BAR_BEATS == 0:
            add(k, "bass", scale_note(key, 0 if (k // BAR_BEATS) % 2 == 0 else 3) + BASS_OCTAVE)
    for start in range(MELODY_START_BEAT, last, PHRASE_BEATS):
        for off, degree in base:
            if rnd.random() < MELODY_REST_CHANCE:
                continue
            if rnd.random() < MOTIF_MUTATE_CHANCE:
                degree = max(0, min(8, degree + rnd.choice((-1, 1))))
            if start + off < last:
                add(start + off, "melody", scale_note(key, degree) + MELODY_OCTAVE)
    for tap in lv["playTaps"]:
        add(tap, "cue", scale_note(key, rnd.randint(5, 9)) + CUE_OCTAVE)
    events.sort(key=lambda e: (e.sample, e.voice))
    return events


class Voices:
    """Rendered notes cached by what makes them sound different, so a track pays for each sound once."""

    def __init__(self):
        self.cache = {}

    def get(self, e):
        key = (e.voice, e.midi, round(e.gain, 3) if e.voice == "shaker" else 0)
        if key not in self.cache:
            self.cache[key] = self._make(e)
        return self.cache[key]

    def _make(self, e):
        if e.voice == "taiko":
            return synth.taiko()
        if e.voice == "shaker":
            return synth.shaker(seed=e.midi + 5)
        hz = synth.midi_hz(e.midi)
        if e.voice == "cue":
            return synth.pluck(hz, 1.1, seed=e.midi, decay=0.997, bright=0.85)
        if e.voice == "bass":
            return synth.lowpass(synth.pluck(hz, 1.6, seed=e.midi, decay=0.998, bright=0.2), 700)
        return synth.pluck(hz, 1.3, seed=e.midi + 100, decay=0.996, bright=0.5)


def render(lv):
    mix = synth.Mixer(total_samples(lv))
    voices = Voices()
    for e in plan(lv):
        mix.add(voices.get(e), e.sample, e.gain)
    return mix.finish()


def build(num):
    lv = load_level(num)
    os.makedirs(OUT_DIR, exist_ok=True)
    out = os.path.join(OUT_DIR, "L%02d.ogg" % num)
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "t.wav")
        synth.write_wav(wav, render(lv))
        synth.encode_ogg(wav, out)
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("levels", nargs="*", type=int, default=list(range(1, 11)))
    args = ap.parse_args()
    with Pool(min(len(args.levels), os.cpu_count() or 1)) as pool:
        for path in pool.imap_unordered(build, args.levels):
            print(path)


if __name__ == "__main__":
    main()
