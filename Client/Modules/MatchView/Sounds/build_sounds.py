"""Writes match_music.ogg next to this file. Needs numpy and ffmpeg.

The music is an original, generated loop: long, soft chords, a low heartbeat and a few single notes, 24 bars in D dorian. It is slower
and emptier than the music of the menu, so that the sounds of the match stay in front.
Notes that ring past the end are folded onto the beginning, so the loop has no gap.
"""
import pathlib
import subprocess
import wave

import numpy as np

RATE = 44100
BEAT = 60 / 66
BARS = 24
HERE = pathlib.Path(__file__).parent
rng = np.random.default_rng(9)

length = int(RATE * BEAT * 4 * BARS)
mix = np.zeros((length, 2))


def frequency(note):
    return 440 * 2 ** ((note - 69) / 12)


def add(sound, start, gain, pan):
    where = (int(start * RATE) + np.arange(len(sound))) % length
    mix[where, 0] += sound * gain * np.cos(pan * np.pi / 2)
    mix[where, 1] += sound * gain * np.sin(pan * np.pi / 2)


def pluck(note, seconds=3.6):
    """A soft string with few overtones."""
    t = np.arange(int(RATE * seconds)) / RATE
    f = frequency(note)
    tone = sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * (0.9 + 1.0 * k)) / k ** 1.9 for k in range(1, 6))
    return tone * np.minimum(t / 0.012, 1) * np.minimum((seconds - t) / 0.3, 1)


def pad(note, seconds):
    t = np.arange(int(RATE * seconds)) / RATE
    f = frequency(note)
    tone = sum(np.sin(2 * np.pi * f * d * t + p) * g for d, p, g in ((0.998, 0, 1), (1.002, 1, 1), (2.001, 2, .35), (3.0, 3, .1))) / 2.4
    return tone * np.sin(np.pi * t / seconds) ** 1.1


def drum():
    t = np.arange(int(RATE * 0.5)) / RATE
    return np.sin(2 * np.pi * np.cumsum(58 + 45 * np.exp(-t * 30)) / RATE) * np.exp(-t * 9) * np.minimum(t / 0.004, 1)


# Root and chord of every second bar: Dm7 C Am7 F, G Am7, then Dm7 F C G Am7 Dm.
chords = [(50, (0, 7, 10, 15)), (48, (0, 7, 12, 16)), (45, (0, 7, 10, 15)), (53, (0, 7, 11, 16)),
          (43, (0, 7, 12, 16)), (45, (0, 7, 10, 15)), (50, (0, 7, 10, 15)), (53, (0, 7, 12, 16)),
          (48, (0, 7, 12, 16)), (43, (0, 7, 12, 16)), (45, (0, 7, 10, 15)), (50, (0, 7, 12, 15))]
melody = {1: [(2, 76)], 3: [(0, 74), (3, 72)], 5: [(1, 69)], 7: [(0, 72), (2, 77)], 9: [(2, 74)], 11: [(0, 72), (3, 69)],
          13: [(0, 69), (2, 74)], 15: [(1, 77), (3, 76)], 17: [(0, 72)], 19: [(0, 71), (2, 74)], 21: [(0, 72), (2, 67)], 23: [(0, 69)]}

for index, (root, chord) in enumerate(chords):
    start = index * 8 * BEAT
    for step, (interval, gain) in enumerate(zip(chord, (0.17, 0.11, 0.08, 0.07))):
        add(pad(root + interval, 10 * BEAT), start, gain, 0.35 + 0.1 * step)
    for beat, which in ((0, 0), (1.5, 1), (3, 2), (4, 3), (5.5, 2), (7, 1)):
        add(pluck(root + chord[which]), start + beat * BEAT + rng.uniform(0, 0.015), 0.10 * rng.uniform(0.8, 1), 0.3)

for bar in range(BARS):
    add(drum(), bar * 4 * BEAT, 0.22, 0.5)
    if bar % 2:
        add(drum(), (bar * 4 + 2.5) * BEAT, 0.13, 0.5)
    for beat, note in melody.get(bar, ()):
        add(pluck(note, 4.5), (bar * 4 + beat) * BEAT, 0.17, 0.65)

# A longer echo than in the menu puts the music further away.
for delay, gain in ((0.31, 0.28), (0.53, 0.2), (0.89, 0.14), (1.31, 0.08)):
    mix += np.roll(mix, int(delay * RATE), axis=0)[:, ::-1] * gain
mix *= 0.6 / np.abs(mix).max()

temporary = HERE / "match_music.tmp.wav"
with wave.open(str(temporary), "wb") as file:
    file.setnchannels(2)
    file.setsampwidth(2)
    file.setframerate(RATE)
    file.writeframes((mix * 32767).astype("<i2").tobytes())
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", temporary, "-c:a", "libvorbis", "-q:a", "3",
                HERE / "match_music.ogg"], check=True)
temporary.unlink()
