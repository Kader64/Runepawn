"""Writes menu_music.ogg and click.wav next to this file. Needs numpy and ffmpeg.

The music is an original, generated loop: plucked strings over a soft drone, 16 bars in D dorian.
Notes that ring past the end are folded onto the beginning, so the loop has no gap.
"""
import pathlib
import subprocess
import wave

import numpy as np

RATE = 44100
BEAT = 60 / 84
BARS = 16
HERE = pathlib.Path(__file__).parent
rng = np.random.default_rng(4)

length = int(RATE * BEAT * 4 * BARS)
mix = np.zeros((length, 2))


def frequency(note):
    return 440 * 2 ** ((note - 69) / 12)


def add(sound, start, gain, pan):
    where = (int(start * RATE) + np.arange(len(sound))) % length
    np.add.at(mix[:, 0], where, sound * gain * np.cos(pan * np.pi / 2))
    np.add.at(mix[:, 1], where, sound * gain * np.sin(pan * np.pi / 2))


def pluck(note, seconds=2.4):
    t = np.arange(int(RATE * seconds)) / RATE
    f = frequency(note)
    tone = sum(np.sin(2 * np.pi * f * k * (1 + 0.0003 * k * k) * t) * np.exp(-t * (1.6 + 1.1 * k)) / k ** 1.4 for k in range(1, 8))
    return tone * np.minimum(t / 0.004, 1) * np.minimum((seconds - t) / 0.2, 1)


def pad(note, seconds):
    t = np.arange(int(RATE * seconds)) / RATE
    f = frequency(note)
    tone = sum(np.sin(2 * np.pi * f * d * t + p) for d, p in ((0.998, 0), (1.002, 1), (2.001, 2))) / 3
    return tone * np.sin(np.pi * t / seconds) ** 0.8


# Root and chord of each bar: Dm C G Dm, F C Am Dm.
chords = [(50, (0, 7, 12, 15)), (48, (0, 7, 12, 16)), (43, (0, 7, 12, 16)), (50, (0, 7, 12, 15)),
          (53, (0, 7, 12, 16)), (48, (0, 7, 12, 16)), (45, (0, 7, 12, 15)), (50, (0, 7, 12, 15))]
melody = {0: [(0, 74), (1.5, 77), (2, 76)], 1: [(0, 72), (2, 67)], 2: [(0, 71), (1, 74), (2.5, 72)], 3: [(0, 69)],
          4: [(0, 69), (1.5, 72), (2, 77)], 5: [(0, 76), (2, 72)], 6: [(0, 72), (1, 71), (2, 69), (3, 67)], 7: [(0, 74)]}

for bar in range(BARS):
    start = bar * 4 * BEAT
    root, chord = chords[bar % 8]
    add(pad(root, 5 * BEAT), start, 0.16, 0.4)
    add(pad(root + 7, 5 * BEAT), start, 0.09, 0.6)
    add(pluck(root - 12, 3), start, 0.35, 0.5)
    for step, index in enumerate((0, 1, 2, 3, 2, 1, 2, 1)):
        late = rng.uniform(0, 0.012)
        add(pluck(root + chord[index]), start + step * BEAT / 2 + late, 0.16 * rng.uniform(0.8, 1), 0.3)
    if bar >= 8:
        for beat, note in melody[bar % 8]:
            add(pluck(note, 3), start + beat * BEAT, 0.26, 0.65)

# A short echo makes it less dry.
for delay, gain in ((0.23, 0.25), (0.41, 0.16), (0.67, 0.1)):
    mix += np.roll(mix, int(delay * RATE), axis=0)[:, ::-1] * gain
mix *= 0.6 / np.abs(mix).max()


def save(path, sound, channels):
    with wave.open(str(path), "wb") as file:
        file.setnchannels(channels)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((sound * 32767).astype("<i2").tobytes())


temporary = HERE / "menu_music.tmp.wav"
save(temporary, mix, 2)
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", temporary, "-c:a", "libvorbis", "-q:a", "3",
                HERE / "menu_music.ogg"], check=True)
temporary.unlink()

t = np.arange(int(RATE * 0.09)) / RATE
click = (np.sin(2 * np.pi * 620 * t) + 0.5 * np.sin(2 * np.pi * 1480 * t)) * np.exp(-t * 60) + rng.normal(0, 0.3, len(t)) * np.exp(-t * 400)
save(HERE / "click.wav", click * np.minimum(t / 0.001, 1) * 0.4 / np.abs(click).max(), 1)
