"""Synthesizes every effect sound from sine waves and noise. No recordings are used.

python3 Assets/Effects/Tools/build_sounds.py [names, default all]
"""
import sys
import wave

import numpy as np

from paths import SOUNDS

RATE = 44100
LOUDNESS = 0.17  # of the loudest 0.3 s
QUIETER = {"pawn_move": 0.6, "dice_roll": 0.8, "button_press": 0.22, "turn_start": 0.24, "player_joined": 0.55, "confetti": 0.7}  # heard all the time
SOUND = {}


def sound(function):
    SOUND[function.__name__] = function
    return function


def times(seconds):
    return np.arange(int(seconds * RATE)) / RATE


class Mix:
    """A mono track to which sounds are added at a given second."""

    def __init__(self, seconds, seed):
        self.data = np.zeros(int(seconds * RATE))
        self.random = np.random.default_rng(seed)

    def add(self, at, samples, volume=1.0):
        start = int(at * RATE)
        end = min(len(self.data), start + len(samples))
        self.data[start:end] += samples[:end - start] * volume

    def noise(self, seconds, low, high):
        """Noise between two frequencies, with soft band edges."""
        size = int(seconds * RATE)
        spectrum = np.fft.rfft(self.random.standard_normal(size))
        frequency = np.maximum(np.fft.rfftfreq(size, 1 / RATE), 1)
        spectrum *= 1 / (1 + (low / frequency) ** 4) / (1 + (frequency / high) ** 4)
        samples = np.fft.irfft(spectrum, size)
        return samples / np.abs(samples).max()


def decay(samples, length, attack=0.002):
    t = np.arange(len(samples)) / RATE
    return samples * np.minimum(t / attack, 1) * np.exp(-t / length)


def swell(samples, peak=0.5):
    """Rises to the middle and falls again. peak: where the loudest point is, 0-1."""
    x = np.linspace(0, 1, len(samples))
    return samples * np.where(x < peak, x / peak, (1 - x) / (1 - peak)) ** 1.5


def glide(start, end, seconds, curve=1.0):
    """A sine whose pitch moves from start to end."""
    x = np.linspace(0, 1, int(seconds * RATE)) ** curve
    return np.sin(2 * np.pi * np.cumsum(start * (end / start) ** x) / RATE)


def modes(frequencies, lengths, seconds, volumes=None):
    """A struck object: every frequency rings and fades at its own speed."""
    t = times(seconds)
    volumes = volumes or [1 / (i + 1) for i in range(len(frequencies))]
    samples = sum(v * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, d, v in zip(frequencies, lengths, volumes))
    return samples * np.minimum(t / 0.001, 1)


def bell(frequency, length=0.5):
    return modes([frequency, frequency * 2.0, frequency * 3.01, frequency * 5.4],
                 [length, length * .6, length * .35, length * .12], length * 5, [1, .4, .22, .12])


def note(semitones):
    """Semitones above D5."""
    return 587.33 * 2 ** (semitones / 12)


def room(samples, amount):
    """A short, dark echo that joins the parts of a sound together."""
    result = samples.copy()
    for delay, volume in ((.023, .5), (.037, .42), (.053, .34), (.079, .26), (.113, .18), (.157, .12)):
        shift = int(delay * RATE)
        echo = np.convolve(samples, np.ones(12) / 12, "same")
        result[shift:] += echo[:-shift] * volume * amount
    return result


@sound
def pawn_move():
    m = Mix(.32, 1)
    m.add(0, modes([310, 742, 1390, 2210], [.045, .03, .018, .01], .3))
    m.add(0, decay(m.noise(.05, 900, 5000), .008), .35)
    m.add(0, decay(glide(150, 90, .12), .03), .6)
    return room(m.data, .25)


@sound
def pawn_capture():
    m = Mix(1.0, 2)
    m.add(0, decay(glide(210, 48, .45, .5), .13), 1.3)
    m.add(0, decay(m.noise(.35, 200, 3200), .06), .9)
    for i in range(9):  # falling pieces of stone
        at = .07 + i * .05 + m.random.uniform(0, .03)
        pitch = m.random.uniform(650, 1500)
        m.add(at, modes([pitch, pitch * 1.83, pitch * 2.9], [.03, .018, .01], .15), .42 * .85 ** i)
    return room(m.data, .5)


@sound
def pawn_leave_base():
    m = Mix(1.35, 3)
    m.add(0, swell(m.noise(.55, 500, 3800), .7), .22)
    for i, step in enumerate((-12, -5, 0, 4, 7)):
        m.add(.04 + i * .075, bell(note(step), .22), .5)
    m.add(.42, bell(note(12), .3), .4)
    return room(m.data, .7)


@sound
def pawn_enter_home():
    m = Mix(2.4, 4)
    for at, step in ((0, -12), (.13, -8), (.26, -5)):
        m.add(at, bell(note(step), .25), .55)
    for step, volume in ((-24, .5), (-12, .5), (-8, .4), (-5, .4), (0, .55), (4, .3)):
        m.add(.42, bell(note(step), .5), volume)
    for i in range(14):  # glitter
        m.add(.5 + i * .075, bell(note(m.random.choice((12, 16, 19, 24, 28))), .09), .13 * .93 ** i)
    return room(m.data, .8)


@sound
def confetti():
    m = Mix(1.3, 37)
    m.add(0, decay(glide(260, 70, .2), .05), .9)  # the pop
    m.add(0, decay(m.noise(.18, 500, 5000), .035), .7)
    for i in range(16):  # paper falls
        m.add(.12 + i * .055, decay(m.noise(.05, 3500, 9000), .012), .14 * .93 ** i)
    for i, step in enumerate((7, 12, 16)):
        m.add(.05 + i * .06, bell(note(step), .14), .25)
    return room(m.data, .5)


@sound
def ability_scent():
    m = Mix(1.05, 5)
    for at, length, volume in ((0, .13, .55), (.19, .22, .8)):  # two sniffs
        m.add(at, swell(m.noise(length, 1100, 3400), .65), volume)
    t = times(.5)
    growl = np.tanh(3 * np.sin(2 * np.pi * np.cumsum(95 + 30 * t) / RATE)) * (.65 + .35 * np.sin(2 * np.pi * 27 * t))
    m.add(.4, swell(np.convolve(growl, np.ones(30) / 30, "same"), .35), .6)
    m.add(.4, swell(glide(330, 660, .4), .6), .25)
    return room(m.data, .4)


@sound
def ability_fools_immunity():
    m = Mix(1.2, 6)
    t = times(.5)
    pitch = 240 + 260 * t + 70 * np.exp(-3 * t) * np.sin(2 * np.pi * 13 * t)
    m.add(0, decay(np.sin(2 * np.pi * np.cumsum(pitch) / RATE), .16), .75)  # spring
    for i in range(11):  # jester bells
        frequency = m.random.uniform(2500, 4300)
        at = (.02, .2, .36)[i % 3] + m.random.uniform(0, .04)
        m.add(at, modes([frequency, frequency * 1.51, frequency * 2.3], [.09, .06, .03], .4), .2)
    return room(m.data, .4)


@sound
def ability_teleport():
    m = Mix(1.4, 7)
    t = times(.6)
    sweep = glide(180, 1250, .6, 1.6) + .6 * glide(271, 1880, .6, 1.6)
    m.add(0, swell(sweep * (.7 + .3 * np.sin(2 * np.pi * 22 * t)), .85), .4)
    m.add(0, swell(m.noise(.6, 700, 6000), .85), .28)
    m.add(.52, decay(glide(420, 120, .3), .08), .7)
    for i, step in enumerate((19, 14, 12, 7, 2)):
        m.add(.54 + i * .055, bell(note(step), .14), .26)
    return room(m.data, .8)


@sound
def ability_toxic_shot():
    m = Mix(1.5, 8)
    m.add(0, decay(m.noise(.28, 900, 5200), .07, .012), .6)  # blowpipe
    m.add(.3, modes([240, 530, 960], [.05, .03, .015], .25), .9)  # hit, when the dart lands in the scene
    m.add(.31, decay(m.noise(.25, 400, 2400), .05), .5)
    for i in range(12):  # bubbles
        start = m.random.uniform(260, 620)
        m.add(.45 + i * .06 + m.random.uniform(0, .03), decay(glide(start, start * 2.1, .07), .025, .006), .5 * .93 ** i)
    return room(m.data, .35)


@sound
def ability_place_trap():
    m = Mix(1.2, 9)
    for i in range(4):  # spring being wound
        m.add(i * .075, modes([1850 + i * 160, 3100 + i * 210], [.012, .008], .06), .5)
    m.add(.36, modes([523, 1177, 1893, 2741, 3907], [.16, .12, .09, .06, .03], .8, [.7, .8, .6, .4, .3]), .55)
    m.add(.36, decay(m.noise(.1, 1500, 7000), .014), .7)
    m.add(.36, decay(glide(170, 70, .2), .05), .9)
    return room(m.data, .35)


@sound
def ability_backstab():
    m = Mix(1.15, 10)
    for at, volume in ((0, .6), (.2, .85)):  # two cuts, like in the scene
        m.add(at, swell(m.noise(.17, 1200, 6500), .7), volume)
        m.add(at + .11, modes([2310, 3480, 5120, 6890], [.2, .15, .1, .06], .8, [.5, .5, .35, .2]), .28 * volume)
    m.add(.31, decay(glide(160, 60, .2), .05), .7)
    return room(m.data, .5)


@sound
def ability_eternal_flame():
    m = Mix(1.6, 14)
    m.add(0, swell(m.noise(.55, 180, 1500), .3), .9)  # the fire catches
    m.add(.1, decay(glide(130, 45, .5, .6), .16, .01), .9)
    burn = m.noise(1.4, 250, 1900) * (.7 + .3 * np.sin(2 * np.pi * 9 * times(1.4)))
    m.add(.1, swell(burn, .2), .45)
    for i in range(22):  # crackles
        at = .2 + m.random.uniform(0, 1.1)
        m.add(at, decay(m.noise(.03, 1200, 7000), .004), m.random.uniform(.25, .7) * (1.4 - at))
    return room(m.data, .35)


@sound
def ability_soul_harvest():
    m = Mix(1.65, 15)
    t = times(.85)
    for i, (low, high) in enumerate(((220, 392), (277, 494), (330, 587))):  # three voices rise towards the pawn
        wobble = 1 + .02 * np.sin(2 * np.pi * (5 + i) * t)
        pitch = low * (high / low) ** ((t / .85) ** 1.5) * wobble
        phase = 2 * np.pi * np.cumsum(pitch) / RATE
        m.add(i * .02, swell(np.sin(phase) + .25 * np.sin(2 * phase), .8), .3)
    m.add(0, swell(m.noise(.88, 700, 2600), .9), .3)
    m.add(.85, decay(glide(180, 70, .3), .09), .8)
    for step, volume in ((-10, .5), (2, .45), (5, .35), (9, .35)):
        m.add(.86, bell(note(step), .22), volume)
    return room(m.data, .9)


@sound
def ability_charge():
    m = Mix(1.15, 16)
    for i, (at, volume) in enumerate(((0, .8), (.09, .7), (.2, 1), (.4, .75), (.49, .65), (.6, .9), (.78, .4), (.86, .35), (.96, .4))):  # gallop
        pitch = 1 + .12 * (i % 3)
        m.add(at, modes([175 * pitch, 420 * pitch, 890 * pitch], [.045, .03, .015], .2), volume)
        m.add(at, decay(m.noise(.05, 500, 3000), .009), volume * .4)
    for at, length, pitch in ((.06, .14, 293.66), (.2, .6, 440.0)):  # a short horn call
        t = times(length)
        horn = np.tanh(2.2 * np.sin(2 * np.pi * pitch * t + .15 * np.sin(2 * np.pi * 5.5 * t))) + .3 * np.sin(4 * np.pi * pitch * t)
        m.add(at, horn * np.minimum(t / .03, 1) * np.minimum((length - t) / (length * .5), 1), .22)
    return room(m.data, .5)


@sound
def ability_starvation():
    m = Mix(2.05, 17)
    for i in range(16):  # dry straw
        m.add(.02 + i * .03 + m.random.uniform(0, .02), decay(m.noise(.05, 2200, 7500), .01), .3)
    m.add(.1, swell(glide(392, 175, .55), .5), .25)
    m.add(.55, decay(glide(120, 42, .6, .5), .2), 1.0)
    for step, volume in ((-29, .55), (-23, .4), (-17, .22)):  # a hollow, uneasy chord
        m.add(.55, bell(note(step), .3), volume)
    m.add(.5, swell(m.noise(1.3, 250, 1100), .25), .6)
    for i in range(12):  # grains falling on the stone
        pitch = m.random.uniform(1700, 3200)
        m.add(.85 + i * .06 + m.random.uniform(0, .04), modes([pitch, pitch * 1.7], [.012, .007], .06), .22 * .92 ** i)
    return room(m.data, .7)


@sound
def ability_call_of_the_sea():
    m = Mix(1.85, 18)
    m.add(0, swell(m.noise(1.2, 250, 1500), .68), .5)  # a wave comes in
    m.add(.85, decay(m.noise(.9, 600, 4000), .22, .02), .35)
    for at, length, start, end in ((.05, .5, 0, 7), (.45, .5, 7, 5), (.85, .75, 5, 12)):  # the song slides from note to note
        t = times(length)
        pitch = note(start) * 2 ** ((end - start) / 12 * np.minimum(t / (length * .4), 1)) * (1 + .012 * np.sin(2 * np.pi * 5.8 * t))
        phase = 2 * np.pi * np.cumsum(pitch) / RATE
        voice = np.sin(phase) + .35 * np.sin(2 * phase) + .12 * np.sin(3 * phase)
        m.add(at, voice * np.minimum(t / .07, 1) * np.minimum((length - t) / .18, 1), .3)
    for i in range(6):
        pitch = m.random.uniform(500, 1000)
        m.add(.95 + i * .08, decay(glide(pitch, pitch * 1.9, .06), .02, .005), .22)
    return room(m.data, 1.0)


@sound
def dice_roll():
    m = Mix(1.3, 11)
    # The die touches the board at these moments of the 0.9 s roll in the match, each time more softly.
    for at, volume in ((.18, 1.0), (.54, .6), (.9, .3)):
        for late, pitch in ((0, 1), (.028, 1.13), (.049, .94)):  # an edge, a corner and a face
            m.add(at + late, modes([395 * pitch, 910 * pitch, 1720 * pitch, 2650 * pitch], [.05, .035, .02, .01], .3), volume * (1 - late * 9))
        m.add(at, decay(m.noise(.06, 700, 4200), .01), volume * .5)
        m.add(at, decay(glide(170, 95, .15), .035), volume * .7)
    for i in range(7):  # rattle while it turns over
        m.add(.6 + i * .045, modes([1250 + 90 * (i % 3), 2300], [.012, .007], .06), .22 * .85 ** i)
    return room(m.data, .35)


@sound
def commander_oracle():
    m = Mix(1.7, 12)
    reverse = swell(m.noise(.45, 600, 5200), .92) * .3 + swell(glide(880, 330, .45), .9) * .3
    m.add(0, reverse)  # time runs backwards
    for step, volume in ((-24, .5), (-12, .5), (-5, .35), (2, .3)):  # a gong with an open chord
        m.add(.45, bell(note(step), .34), volume)
    for i, step in enumerate((14, 9, 7, 2, 7, 9, 14)):
        m.add(.55 + i * .07, bell(note(step), .12), .2)
    return room(m.data, .9)


@sound
def ability_rage():
    m = Mix(1.45, 19)
    t = times(1.0)
    pitch = 105 + 75 * np.exp(-((t - .3) / .2) ** 2) + 5 * np.sin(2 * np.pi * 31 * t)  # a roar
    voice = np.tanh(4 * np.sin(2 * np.pi * np.cumsum(pitch) / RATE) + 1.5 * np.sin(2 * np.pi * np.cumsum(pitch * 1.51) / RATE))
    m.add(0, swell(np.convolve(voice, np.ones(22) / 22, "same") * (.7 + .3 * np.sin(2 * np.pi * 38 * t)), .3), .7)
    m.add(0, swell(m.noise(1.0, 300, 2200), .3), .55)
    m.add(.27, decay(glide(140, 45, .5, .6), .15), 1.1)
    for at in (.30, .62, .94):  # a heart
        m.add(at, decay(glide(85, 48, .16), .05), .8)
    return room(m.data, .5)


@sound
def ability_snowball():
    m = Mix(1.35, 20)
    m.add(0, swell(m.noise(.36, 700, 3200), .8), .4)  # it flies
    m.add(.35, decay(m.noise(.22, 300, 2600), .035), 1.0)
    m.add(.35, decay(glide(190, 70, .2), .05), .9)
    for i in range(9):  # crunching snow
        m.add(.38 + i * .03 + m.random.uniform(0, .015), decay(m.noise(.03, 1500, 6000), .006), .4 * .85 ** i)
    for i, step in enumerate((24, 19, 26, 21, 28)):  # ice
        m.add(.45 + i * .07, bell(note(step), .10), .16)
    return room(m.data, .45)


@sound
def ability_rebirth():
    m = Mix(1.4, 21)
    m.add(0, swell(m.noise(.8, 200, 1600), .85), .7)  # the fire flares up
    for i in range(14):
        m.add(.1 + m.random.uniform(0, .8), decay(m.noise(.03, 1200, 7000), .004), m.random.uniform(.2, .5))
    m.add(.7, decay(glide(150, 50, .4, .6), .12, .01), .9)
    for i, step in enumerate((0, 7, 12)):
        m.add(.7 + i * .06, bell(note(step), .22), .42)
    return room(m.data, .5)


@sound
def ability_brew():
    m = Mix(1.55, 22)
    for i in range(3):  # bottles touch each other
        m.add(.05 + i * .16, modes([1870 + 210 * i, 3120 + 300 * i, 4950], [.09, .06, .03], .4), .35)
    for i in range(16):  # bubbles
        start = m.random.uniform(280, 700)
        m.add(.1 + i * .06 + m.random.uniform(0, .03), decay(glide(start, start * 2.0, .07), .025, .006), .4)
    m.add(.65, decay(m.noise(.3, 900, 6000), .05), .55)  # they burst
    m.add(.65, decay(glide(240, 90, .25), .06), .6)
    for step, at in ((2, .67), (9, .75), (14, .83)):
        m.add(at, bell(note(step), .2), .34)
    return room(m.data, .6)


@sound
def ability_ancestral_spirits():
    m = Mix(1.5, 25)
    for at in (0, .18, .36):  # a frame drum
        m.add(at, decay(glide(125, 72, .3), .09), .9)
        m.add(at, decay(m.noise(.05, 200, 1800), .012), .3)
    t = times(.95)
    for shift, volume in ((0, .30), (7, .20), (12, .14)):  # distant voices
        pitch = note(-12 + shift) * (1 + .010 * np.sin(2 * np.pi * 5 * t))
        m.add(.05, swell(np.sin(2 * np.pi * np.cumsum(pitch) / RATE), .55), volume)
    m.add(.1, swell(m.noise(.8, 500, 2400), .6), .22)
    for i, step in enumerate((7, 12, 19)):
        m.add(.55 + i * .07, bell(note(step), .18), .28)
    return room(m.data, .9)


@sound
def ability_turn_back_time():
    m = Mix(1.5, 26)
    for i in range(8):  # ticking that speeds up
        at = .60 * (1 - (1 - i / 8) ** 1.6)
        m.add(at, modes([2100 if i % 2 else 1650, 3900], [.012, .007], .06), .55)
    m.add(0, swell(m.noise(.6, 700, 5000), .93), .28)
    m.add(0, swell(glide(1050, 300, .6), .9), .30)
    m.add(.6, decay(glide(210, 80, .3), .08), .8)
    for i, step in enumerate((16, 12, 9, 4)):  # falls back
        m.add(.62 + i * .08, bell(note(step), .16), .28)
    return room(m.data, .7)


@sound
def ability_rune_of_protection():
    m = Mix(1.5, 27)
    for i in range(3):  # a chisel on stone
        m.add(.04 + i * .13, modes([1480 + 130 * i, 2950, 4300], [.03, .018, .01], .15), .45)
        m.add(.04 + i * .13, decay(m.noise(.05, 1500, 6000), .008), .3)
    m.add(.45, decay(glide(130, 62, .4), .11), .9)
    for step, volume in ((-12, .4), (-5, .32), (2, .28), (7, .22)):
        m.add(.45, bell(note(step), .32), volume)
    return room(m.data, .8)


@sound
def ability_cannonball():
    m = Mix(1.5, 28)
    m.add(0, decay(glide(150, 38, .5, .5), .13), 1.0)  # the shot
    m.add(0, decay(m.noise(.4, 120, 1800), .07), .9)
    m.add(.06, swell(glide(1500, 620, .3), .8), .10)  # the ball whistles
    m.add(.35, decay(glide(210, 55, .4, .6), .09), .9)
    m.add(.35, decay(m.noise(.4, 300, 3500), .05), .8)
    for i in range(8):  # splinters
        pitch = m.random.uniform(600, 1300)
        m.add(.42 + i * .05 + m.random.uniform(0, .03), modes([pitch, pitch * 2.3], [.02, .01], .08), .25 * .88 ** i)
    return room(m.data, .7)


@sound
def ability_grappling_hook():
    m = Mix(1.35, 29)
    m.add(0, swell(m.noise(.28, 500, 2800), .75), .45)  # the rope runs out
    for pitch, volume in ((1240, .55), (1870, .35), (2790, .2)):  # steel catches
        m.add(.28, modes([pitch, pitch * 2.76], [.16, .06], .6), volume)
    m.add(.28, decay(m.noise(.06, 1500, 7000), .01), .6)
    for i in range(5):  # the rope creaks as it is pulled tight
        m.add(.40 + i * .07, decay(np.tanh(3 * glide(190 + 22 * i, 240 + 22 * i, .06)), .022, .006), .28)
    m.add(.42, swell(m.noise(.45, 250, 1400), .35), .5)
    m.add(.80, decay(glide(160, 70, .25), .06), .7)
    return room(m.data, .6)


@sound
def ability_forward_order():
    m = Mix(1.45, 37)
    # Three rising notes of a bosun's whistle, then a rush of air.
    for i, pitch in enumerate((1050, 1320, 1760)):
        at, seconds = .04 + i * .15, .15 if i < 2 else .42
        m.add(at, swell(glide(pitch * .92, pitch, seconds, .3), .3), .42)
        m.add(at, swell(glide(pitch * 1.84, pitch * 2, seconds, .3), .3), .10)
        m.add(at, swell(m.noise(seconds, 1800, 6000), .2), .07)
    m.add(.36, swell(m.noise(.6, 400, 3200), .25), .45)
    m.add(.40, decay(glide(170, 75, .3), .08), .7)
    return room(m.data, .6)


@sound
def commander_herald():
    m = Mix(1.8, 23)
    for at, length, step in ((0, .12, -12), (.15, .12, -12), (.30, .20, -5), (.55, .85, 0)):  # a fanfare in two voices
        t = times(length)
        for shift, volume in ((0, .24), (-5, .13)):
            pitch = note(step + shift) / 2
            phase = 2 * np.pi * pitch * t + .12 * np.sin(2 * np.pi * 5.5 * t) * (t > .2)
            horn = np.tanh(2.4 * np.sin(phase)) + .35 * np.sin(2 * phase) + .18 * np.sin(3 * phase)
            m.add(at, horn * np.minimum(t / .02, 1) * np.minimum((length - t) / (length * .45), 1), volume)
    for step, volume in ((12, .2), (16, .15), (19, .15)):
        m.add(.58, bell(note(step), .3), volume)
    return room(m.data, .8)


@sound
def dice_lucky():
    m = Mix(2.2, 24)
    m.add(0, swell(m.noise(.9, 900, 6000), .92), .16)
    for i in range(8):  # rises while the die is in the air
        m.add(.1 + i * .1, bell(note(i * 2 - 5), .08), .16 + .02 * i)
    for step, volume in ((-12, .5), (0, .5), (4, .4), (7, .4), (12, .4)):
        m.add(.9, bell(note(step), .42), volume)
    for i in range(6):  # one chime for each pip
        m.add(1.0 + i * .08, bell(note((12, 14, 16, 19, 21, 24)[i]), .14), .22)
    return room(m.data, .8)


@sound
def button_press():
    """The same character as the click in the Menu module."""
    m = Mix(.12, 13)
    m.add(0, modes([620, 1480], [.017, .017], .12, [1, .5]))
    m.add(0, decay(m.noise(.03, 1500, 9000), .0025, .001), .35)
    return m.data


@sound
def match_found():
    m = Mix(1.4, 30)
    m.add(0, swell(m.noise(.35, 700, 5000), .85), .3)  # the light runs around the ring
    for i in range(8):  # one chime for each rune
        m.add(i * .035, bell(note((0, 2, 4, 7, 9, 12, 14, 16)[i]), .1), .2)
    m.add(.3, decay(glide(150, 60, .4), .1), .8)
    for step, volume in ((-12, .5), (-5, .4), (0, .55), (7, .4), (12, .3)):
        m.add(.3, bell(note(step), .32), volume)
    return room(m.data, .8)


@sound
def turn_start():
    m = Mix(.7, 31)
    for at, step in ((0, 0), (.09, 7)):
        m.add(at, bell(note(step), .16), .5)
    return room(m.data, .5)


@sound
def victory():
    m = Mix(2.5, 32)
    for at, length, step in ((0, .13, -5), (.15, .13, -5), (.30, .13, 0), (.45, .28, 4), (.75, 1.2, 7)):  # a fanfare in three voices
        t = times(length)
        for shift, volume in ((0, .24), (-5 if step != 7 else -3, .15), (-12, .13)):
            phase = 2 * np.pi * note(step + shift) / 2 * t + .12 * np.sin(2 * np.pi * 5.5 * t) * (t > .25)
            horn = np.tanh(2.2 * np.sin(phase)) + .35 * np.sin(2 * phase) + .18 * np.sin(3 * phase)
            m.add(at, horn * np.minimum(t / .02, 1) * np.minimum((length - t) / (length * .45), 1), volume)
    m.add(.75, decay(glide(140, 55, .4), .12), .8)
    for step, volume in ((0, .4), (4, .3), (7, .3), (12, .35)):
        m.add(.75, bell(note(step), .4), volume)
    for i in range(14):  # glitter
        m.add(.85 + i * .08, bell(note(m.random.choice((12, 16, 19, 24, 28))), .09), .12 * .94 ** i)
    return room(m.data, .8)


@sound
def defeat():
    m = Mix(2.3, 33)
    for at, step in ((0, 3), (.32, 0), (.64, -4), (.96, -9)):  # slowly down, soft and without a blow
        m.add(at, bell(note(step), .34), .45)
        m.add(at, bell(note(step - 12), .4), .4)
    t = times(2.2)
    for step, volume in ((-33, .3), (-26, .2), (-21, .14)):
        m.add(0, swell(np.sin(2 * np.pi * note(step) * t), .5), volume)
    return room(m.data, .9)


@sound
def level_up():
    m = Mix(1.9, 34)
    m.add(0, swell(m.noise(.4, 900, 5000), .9), .14)
    for i, step in enumerate((-5, 0, 4, 7, 12)):
        m.add(i * .07, bell(note(step), .16), .4)
    for step, volume in ((-12, .45), (0, .5), (7, .4), (12, .45), (16, .3)):
        m.add(.38, bell(note(step), .4), volume)
    for i in range(8):
        m.add(.5 + i * .07, bell(note((19, 24, 28)[i % 3]), .08), .12 * .92 ** i)
    return room(m.data, .8)


@sound
def player_joined():
    m = Mix(.8, 35)
    m.add(0, decay(glide(220, 120, .15), .05), .5)  # a step at the door
    for at, step in ((.06, -5), (.15, 0)):
        m.add(at, bell(note(step), .18), .5)
    return room(m.data, .6)


def level(samples, volume):
    """The same loudness for every sound, with the peaks rounded off instead of cut."""
    window = int(.3 * RATE)
    power = np.convolve(samples ** 2, np.ones(window) / window)
    return np.tanh(samples * LOUDNESS * volume / np.sqrt(power.max()) / .9) * .9


def main():
    SOUNDS.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[1:] or SOUND:
        samples = SOUND[name]()
        fade = int(.03 * RATE)
        samples[-fade:] *= np.linspace(1, 0, fade)
        samples = level(samples, QUIETER.get(name, 1))
        with wave.open(str(SOUNDS / f"{name}.wav"), "wb") as file:
            file.setnchannels(1)
            file.setsampwidth(2)
            file.setframerate(RATE)
            file.writeframes((samples * 32767).astype("<i2").tobytes())


main()
