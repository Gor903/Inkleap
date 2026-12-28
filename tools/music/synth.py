"""Stdlib-only synthesis kit: plucked-string, drum and noise voices, a mixer, WAV writing and the ogg encode."""
import array
import math
import random
import struct
import subprocess
import wave

RATE = 44100
PEAK_CEILING = 0.89
FFMPEG_ARGS = ["-fflags", "+bitexact", "-flags:a", "+bitexact", "-c:a", "libvorbis", "-q:a", "4", "-ac", "1"]


def midi_hz(note):
    return 440.0 * 2.0 ** ((note - 69) / 12.0)


def pluck(freq, dur, seed, decay=0.996, bright=0.5):
    """Karplus-Strong string: a noise burst circulating in a damped delay line."""
    rnd = random.Random(seed)
    n = max(2, int(RATE / freq))
    line = [rnd.uniform(-1.0, 1.0) * (1.0 - bright) + rnd.choice((-1.0, 1.0)) * bright for _ in range(n)]
    out = []
    count = int(dur * RATE)
    idx = 0
    prev = 0.0
    for _ in range(count):
        cur = line[idx]
        out.append(cur)
        line[idx] = decay * 0.5 * (cur + prev)
        prev = cur
        idx += 1
        if idx == n:
            idx = 0
    return fade_out(out, int(0.04 * RATE))


def fade_out(samples, n):
    n = min(n, len(samples))
    for i in range(n):
        samples[len(samples) - n + i] *= 0.5 + 0.5 * math.cos(math.pi * (i + 1) / n)
    return samples


def taiko(dur=0.32, seed=1):
    """A drum: a sine whose pitch drops fast, plus a short noise thump."""
    rnd = random.Random(seed)
    out = []
    phase = 0.0
    for i in range(int(dur * RATE)):
        t = i / RATE
        f = 55.0 + 95.0 * math.exp(-t * 28.0)
        phase += 2 * math.pi * f / RATE
        body = math.sin(phase) * math.exp(-t * 11.0)
        skin = rnd.uniform(-1, 1) * math.exp(-t * 90.0) * 0.5
        out.append((body + skin) * min(1.0, i / 24.0))
    return fade_out(out, int(0.02 * RATE))


def shaker(dur=0.07, seed=2, level=1.0):
    """A grain of high-passed noise with a soft attack."""
    rnd = random.Random(seed)
    out = []
    prev_in = prev_out = 0.0
    n = int(dur * RATE)
    for i in range(n):
        x = rnd.uniform(-1, 1)
        y = 0.9 * (prev_out + x - prev_in)
        prev_in, prev_out = x, y
        t = i / n
        out.append(y * level * min(1.0, t * 12.0) * (1.0 - t) ** 2)
    return out


def noise(dur, seed):
    rnd = random.Random(seed)
    return [rnd.uniform(-1.0, 1.0) for _ in range(int(dur * RATE))]


def lowpass(samples, cutoff):
    a = 1.0 - math.exp(-2 * math.pi * cutoff / RATE)
    y = 0.0
    out = []
    for x in samples:
        y += a * (x - y)
        out.append(y)
    return out


def highpass(samples, cutoff):
    low = lowpass(samples, cutoff)
    return [x - l for x, l in zip(samples, low)]


class Mixer:
    def __init__(self, length):
        self.buf = [0.0] * length

    def add(self, samples, start, gain=1.0):
        buf = self.buf
        end = min(len(buf), start + len(samples))
        if start < 0 or start >= len(buf):
            return
        for i in range(start, end):
            buf[i] += samples[i - start] * gain

    def finish(self, tail_fade_s=0.25):
        """Normalises to the peak ceiling and fades the very end to exact silence."""
        peak = max(abs(s) for s in self.buf) or 1.0
        k = PEAK_CEILING / peak
        out = [s * k for s in self.buf]
        return fade_out(out, int(tail_fade_s * RATE))


def normalise(samples, peak=PEAK_CEILING):
    top = max(abs(s) for s in samples) or 1.0
    return [s * peak / top for s in samples]


def write_wav(path, samples):
    pcm = array.array("h", (int(round(max(-1.0, min(1.0, s)) * 32767)) for s in samples))
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


def encode_ogg(wav, ogg):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav] + FFMPEG_ARGS + [ogg], check=True)
