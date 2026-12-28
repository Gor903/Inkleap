#!/usr/bin/env python3
"""Renders the four effects (brush swish, paper tap, ink splash, stamp thud) to Assets/_Project/Audio/Sfx/NAME.ogg."""
import math
import os
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import synth  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Audio", "Sfx")
RATE = synth.RATE
NAMES = ("leap", "land", "splash", "stamp")
TAIL_FADE_S = 0.02


def sweep(samples, start_hz, end_hz):
    """Band-limits noise with a cutoff that glides from start_hz to end_hz."""
    out, y, n = [], 0.0, len(samples)
    for i, x in enumerate(samples):
        hz = start_hz + (end_hz - start_hz) * i / n
        a = 1.0 - math.exp(-2 * math.pi * hz / RATE)
        y += a * (x - y)
        out.append(y)
    return out


def shaped(samples, attack, power):
    n = len(samples)
    return [s * min(1.0, i / (attack * RATE)) * (1.0 - i / n) ** power for i, s in enumerate(samples)]


def leap():
    return shaped(synth.highpass(sweep(synth.noise(0.28, 11), 600, 6000), 500), 0.06, 1.5)


def land():
    tap = shaped(synth.highpass(synth.noise(0.10, 12), 1200), 0.002, 3.0)
    thump = [math.sin(2 * math.pi * 140 * i / RATE) * math.exp(-i / RATE * 60) * 0.7 for i in range(len(tap))]
    return [a + b for a, b in zip(tap, thump)]


def splash():
    wash = shaped(sweep(synth.noise(0.55, 13), 5000, 400), 0.004, 2.0)
    blip = []
    for i in range(len(wash)):
        t = i / RATE
        blip.append(math.sin(2 * math.pi * (300 + 900 * t) * t) * math.exp(-t * 14) * 0.35 * (1 if t > 0.03 else 0))
    return [a + b for a, b in zip(wash, blip)]


def stamp():
    n = int(0.55 * RATE)
    out, phase = [], 0.0
    for i in range(n):
        t = i / RATE
        phase += 2 * math.pi * (48 + 60 * math.exp(-t * 25)) / RATE
        click = synth.noise(0.01, 14)[i] * math.exp(-t * 400) if i < int(0.01 * RATE) else 0.0
        out.append(math.sin(phase) * math.exp(-t * 7) + click * 0.6)
    return out


VOICES = {"leap": leap, "land": land, "splash": splash, "stamp": stamp}


def render(name):
    s = synth.normalise(VOICES[name]())
    return synth.fade_out(s, int(TAIL_FADE_S * RATE))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name in NAMES:
        with tempfile.TemporaryDirectory() as tmp:
            wav = os.path.join(tmp, "t.wav")
            synth.write_wav(wav, render(name))
            synth.encode_ogg(wav, os.path.join(OUT_DIR, name + ".ogg"))
        print(name)


if __name__ == "__main__":
    main()
