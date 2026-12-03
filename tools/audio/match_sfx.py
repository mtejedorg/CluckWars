"""In-match SFX for Cluck Wars: the AudioRegistrySO clips. No samples; numpy/scipy only.

Direction (Maestro, 2026-12-03): "realistas pero caricaturescos, exagerados y divertidos". Every cue starts from a real
source (wood, eggshell, corn kernels, feathers, a beak, a slide whistle, a brass band, a chicken) and pushes it to
cartoon size. Nothing harsh, gory or scary: even the "nothing happened" sounds are friendly.

Mastering is the menu convention (tools/audio/menu/synth.py master_sfx): WAV 48 kHz 16-bit mono, peak <= -3 dBFS,
loudest 100 ms (K-weighted) at or under -15 LUFS, 1 ms fade-in, 8 ms fade-out. DeniedClick is mastered to -21 LUFS instead,
about 6 dB under that (brief docs/audio/sfx-brief-2026-11-07.md), because its call plays at volume 1.0.

Usage (from any folder):  python -I tools/audio/match_sfx.py            -> writes every clip
                          python -I tools/audio/match_sfx.py hit_confirm.wav deposit.wav
                          python -I tools/audio/match_sfx.py --report    -> loudness table, writes nothing
Needs numpy, scipy, pyloudnorm.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "menu"))
from synth import (SR, REPO, tt, bp, lp, hp, noise, place, modal, brass, syllable,  # noqa: E402
                   master_sfx, max_loud_100ms, wavfile)

ABILITIES = os.path.join(REPO, "Assets", "_Game", "Audio", "Abilities")
MATCH = os.path.join(REPO, "Assets", "_Game", "Audio", "Match")


def rng(seed):
    return np.random.default_rng(seed)


def tvbp(x, fcurve, q=4.0):
    """Band-pass whose centre follows fcurve (Hz, one value per sample): a whoosh that moves."""
    y = np.zeros_like(x)
    z1 = z2 = 0.0
    for i in range(len(x)):
        w0 = 2 * np.pi * min(fcurve[i], SR * 0.45) / SR
        alpha = np.sin(w0) / (2 * q)
        a0 = 1 + alpha
        b0, b2 = alpha / a0, -alpha / a0
        a1, a2 = -2 * np.cos(w0) / a0, (1 - alpha) / a0
        # transposed direct form II
        out = b0 * x[i] + z1
        z1 = -a1 * out + z2
        z2 = b2 * x[i] - a2 * out
        y[i] = out
    return y


def glide(d, f0, f1, shape="exp"):
    t = tt(d)
    k = np.clip(t / d, 0, 1)
    if shape == "exp":
        return f0 * (f1 / f0) ** k
    return f0 + (f1 - f0) * k


def tone(f, harm=(1.0, 0.25, 0.1)):
    ph = 2 * np.pi * np.cumsum(f) / SR
    return sum(a * np.sin((i + 1) * ph) for i, a in enumerate(harm))


def env_ad(d, att, tau):
    t = tt(d)
    return np.minimum(1, t / max(att, 1e-4)) * np.exp(-t / tau)


def kernel(seed, f=None):
    """One corn kernel ticking on wood or on other kernels: a 4-8 ms bright modal click."""
    r = rng(seed)
    f = f or r.uniform(2200, 5200)
    d = 0.012
    k = modal(d, [(f, 0.0018, 1.0), (f * r.uniform(1.4, 1.8), 0.001, 0.5), (f * 0.55, 0.003, 0.35)], seed)
    return k * r.uniform(0.4, 1.0)


def grains(d, count, seed, start=0.0, spread=None, density="front", gain=1.0):
    """A pour or a spill of kernels: count clicks scattered over spread seconds."""
    y = np.zeros(int(d * SR))
    r = rng(seed)
    spread = spread or d * 0.8
    for i in range(count):
        u = r.uniform(0, 1)
        u = u ** 2 if density == "front" else (u ** 0.6 if density == "back" else u)
        place(y, start + u * spread, kernel(seed * 1000 + i) * gain)
    return y


def whistle(fcurve, breath=0.08, vib_hz=0.0, vib_depth=0.0, seed=0):
    """Slide whistle: near-pure tone with a little breath noise and optional vibrato."""
    n = len(fcurve)
    t = np.arange(n) / SR
    f = fcurve * (1 + vib_depth * np.sin(2 * np.pi * vib_hz * t))
    y = tone(f, (1.0, 0.12, 0.04))
    y += breath * bp(noise(n, seed), 1500, 7000)
    return y


def squawk(d, f0pts, seed, rasp=0.9, bright=1.0):
    """A chicken 'BAWK': the menu cluck voice with more rasp and higher formants."""
    F = [(900 * bright, 350, 1.0), (1800 * bright, 500, 0.75), (3000 * bright, 700, 0.4)]
    return syllable(d, f0pts, F, rasp=rasp, sub=0.2, breath=0.12, att=0.004, decay_frac=0.55, seed=seed)


def feathers(d, seed, rate=38.0, gain=0.3):
    """Flapping feathers: band noise with a fast irregular flutter."""
    n = int(d * SR)
    t = np.arange(n) / SR
    r = rng(seed)
    flutter = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * rate * t + 2 * lp(r.standard_normal(n), 30)))
    return bp(noise(n, seed), 800, 5000) * lp(flutter, 300) * gain


def wood_block(f, d=0.08, seed=0, gain=1.0):
    return modal(d, [(f, 0.012, 1.0), (f * 2.3, 0.005, 0.45), (f * 3.9, 0.003, 0.2)], seed) * gain


def bell_hit(f, d, seed, gain=1.0, tau=0.12):
    y = modal(d, [(f, tau, 1.0), (f * 2.76, tau * 0.4, 0.4), (f * 5.4, tau * 0.18, 0.2), (f * 2.0, tau * 0.5, 0.15)], seed)
    return y * np.minimum(1, tt(d) / 0.001) * gain


def marimba(f, d, seed, gain=1.0):
    y = modal(d, [(f, 0.09, 1.0), (f * 4.0, 0.02, 0.35), (f * 9.9, 0.006, 0.12)], seed)
    return y * np.minimum(1, tt(d) / 0.001) * gain


def thump(d, f0, f1, tau, gain=1.0):
    t = tt(d)
    f = f1 + (f0 - f1) * np.exp(-t / (tau * 0.5))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / tau) * gain


def midi(m):
    return 440 * 2 ** ((m - 69) / 12)


# ======================================================= ability feedback (BL-133)


def hit_confirm():
    """90 ms 'tok-TINK!': a wood block tapped, then a little bell a fourth up. Body 1.5-3 kHz, above the cast sweep."""
    d = 0.09
    y = np.zeros(int(d * SR))
    place(y, 0.0, wood_block(1600, 0.05, 101, 0.8))
    place(y, 0.022, bell_hit(2135, 0.068, 102, 0.9, tau=0.03))   # a fourth over 1600
    click = bp(noise(len(y), 103), 2500, 7000) * np.exp(-tt(d) / 0.001) * 0.4
    return y + click


def cast_whiff():
    """120 ms feather duster swung at nothing: soft air falling 1.2 kHz -> 500 Hz with a feather flutter."""
    d = 0.12
    n = int(d * SR)
    t = tt(d)
    air = tvbp(noise(n, 111), glide(d, 1200, 500), q=1.6)
    shape = np.sin(np.pi * np.clip(t / d, 0, 1)) ** 1.5
    flutter = 1 + 0.35 * np.sin(2 * np.pi * 55 * t)
    return air * shape * flutter


def denied_click():
    """40 ms felt mallet on a closed wooden box: a dry 'thock' that falls a little, no ring."""
    d = 0.04
    t = tt(d)
    f = 780 * np.exp(-t / 0.03) + 620 * (1 - np.exp(-t / 0.03))
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.008)
    knock = modal(d, [(1450, 0.004, 0.35), (380, 0.01, 0.4)], 121)
    felt = lp(noise(len(t), 122), 1800) * np.exp(-t / 0.0015) * 0.4
    return lp(body + knock + felt, 2600)


def shell_close():
    """120 ms: two halves of a toy egg snapping shut. A double clack (flam) with a hollow low knock."""
    d = 0.12
    y = np.zeros(int(d * SR))

    def clack(seed, g):
        cd = 0.1
        snap = bp(noise(int(cd * SR), seed), 2500, 8000) * np.exp(-tt(cd) / 0.0012) * 0.9
        hollow = modal(cd, [(290, 0.03, 1.0), (610, 0.016, 0.6), (980, 0.008, 0.35), (1730, 0.004, 0.2)], seed + 1)
        return (snap + hollow) * g

    place(y, 0.0, clack(131, 0.55))
    place(y, 0.014, clack(133, 1.0))
    return np.tanh(3.0 * y / np.abs(y).max())   # squeezed: a snap this short is peak-bound, so thicken it


def shell_open():
    """200 ms 'crrk-POP!': an eggshell crack (crunchy clicks) then a cork pop a fifth higher, cheerful."""
    d = 0.2
    y = np.zeros(int(d * SR))
    r = rng(141)
    for i in range(14):   # the crack: a quick crunchy cluster
        s = 0.045 * (i / 14) ** 1.3 + r.uniform(0, 0.004)
        c = hp(kernel(1410 + i, r.uniform(3000, 7000)), 1800) * (0.5 + 0.5 * i / 14)
        place(y, s, c)
    # the pop: a fast upward-sweeping hollow tone plus a puff
    pd = 0.12
    pt = tt(pd)
    pf = 420 * (630 / 420) ** np.clip(pt / 0.025, 0, 1)            # rises a fifth
    pop = np.sin(2 * np.pi * np.cumsum(pf) / SR) * np.exp(-pt / 0.03)
    puff = bp(noise(len(pt), 142), 700, 3500) * np.exp(-pt / 0.006) * 0.8
    place(y, 0.07, (pop + puff) * 1.1)
    place(y, 0.085, bell_hit(1890, 0.1, 143, 0.25, tau=0.04))     # a sparkle on the hatch
    return y


def hunt_live():
    """250 ms 'pounce!': a slide whistle shooting up into a single marimba hit. Rising, never a warning."""
    d = 0.25
    y = np.zeros(int(d * SR))
    wd = 0.15
    wf = 600 * (1400 / 600) ** (np.clip(tt(wd) / wd, 0, 1) ** 1.6)
    w = whistle(wf, breath=0.05, seed=151) * np.minimum(1, tt(wd) / 0.01) * 0.55
    place(y, 0.0, w)
    place(y, 0.145, marimba(midi(84), 0.105, 152, 1.0))    # C6
    place(y, 0.145, marimba(midi(91), 0.105, 153, 0.35))   # G6 on top
    return y


# ================================================ the procedural placeholders, mastered


def ability_activate():
    """~170 ms cartoon 'FWIP!': a whoosh that rises with a quick slide-whistle flick. The 0 dB reference cue."""
    d = 0.17
    n = int(d * SR)
    t = tt(d)
    air = tvbp(noise(n, 161), glide(d, 500, 2600), q=2.2) * np.sin(np.pi * np.clip(t / d, 0, 1)) ** 0.8
    wd = 0.11
    wf = 520 * (1040 / 520) ** np.clip(tt(wd) / wd, 0, 1)
    flick = whistle(wf, breath=0.0, seed=162) * env_ad(wd, 0.01, 0.06) * 0.35
    y = air * 1.2
    place(y, 0.02, flick)
    return y


def deposit():
    """~550 ms: a scoop of corn poured into the wooden coop bin, then a cheerful 'ding-ding!'."""
    d = 0.55
    y = grains(d, 70, 171, start=0.0, spread=0.26, density="flat", gain=0.7)
    y += lp(noise(len(y), 172), 1200) * np.exp(-np.maximum(tt(d) - 0.0, 0) / 0.1) * np.clip(tt(d) / 0.02, 0, 1) * 0.25
    place(y, 0.0, wood_block(240, 0.12, 173, 0.6))   # the bin
    place(y, 0.26, bell_hit(midi(88), 0.25, 174, 0.7, tau=0.1))   # E6
    place(y, 0.34, bell_hit(midi(93), 0.21, 175, 0.8, tau=0.12))  # A6
    return y


def cargo_full():
    """~280 ms: the stuffed crop goes 'BOING': a spring wobble plus a tiny overfull hiccup."""
    d = 0.28
    t = tt(d)
    f = 300 * (1 + 0.35 * np.exp(-t / 0.12) * np.sin(2 * np.pi * 18 * t)) * (1 + 0.25 * np.exp(-t / 0.05))
    spring = tone(f, (1.0, 0.3, 0.12, 0.05)) * env_ad(d, 0.003, 0.11)
    y = spring
    place(y, 0.0, wood_block(520, 0.06, 181, 0.3))
    hic = syllable(0.05, [(0, 820), (1, 1100)], [(1100, 400, 1.0), (2300, 600, 0.5)], rasp=0.2, breath=0.05,
                   att=0.003, decay_frac=0.7, seed=182)
    place(y, 0.19, hic * 0.55)
    return y


def ability_expire():
    """~240 ms: a little balloon running out of air, a slide whistle sagging down."""
    d = 0.24
    t = tt(d)
    wf = 900 * (420 / 900) ** np.clip(t / d, 0, 1) ** 0.8
    w = whistle(wf, breath=0.12, vib_hz=11, vib_depth=0.02, seed=191) * np.minimum(1, t / 0.01) * np.exp(-t / 0.12)
    sputter = bp(noise(len(t), 192), 300, 1500) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 26 * t))) * \
        np.clip((t - 0.12) / 0.03, 0, 1) * np.exp(-np.maximum(t - 0.12, 0) / 0.05) * 0.4
    return w * 0.7 + sputter


def removal():
    """~800 ms, heard by everyone: frying-pan BONK, a huge offended BAWK, feathers everywhere, circling birdies."""
    d = 0.8
    y = np.zeros(int(d * SR))
    pan = modal(0.6, [(392, 0.22, 1.0), (1045, 0.09, 0.6), (2210, 0.04, 0.4), (3480, 0.02, 0.2)], 201)
    pan *= np.minimum(1, tt(0.6) / 0.0008)
    place(y, 0.0, pan * 0.75)
    place(y, 0.0, thump(0.15, 220, 70, 0.05, 0.9))
    place(y, 0.0, bp(noise(int(0.02 * SR), 202), 2000, 8000) * np.exp(-tt(0.02) / 0.002) * 0.6)
    place(y, 0.06, squawk(0.30, [(0, 520), (0.15, 900), (0.5, 760), (1, 420)], 203, rasp=1.0, bright=1.1) * 0.9)
    place(y, 0.1, feathers(0.4, 204, gain=0.35) * np.exp(-tt(0.4) / 0.18))
    for i, (s, m) in enumerate([(0.38, 96), (0.5, 100), (0.62, 103)]):   # tweety stars
        place(y, s, bell_hit(midi(m), 0.16, 205 + i, 0.18, tau=0.05))
    return y


def event_sting():
    """~1.0 s banner sting (the MatchStart slot): a snare flam into a brass 'ta-da-DAAA!' with a cymbal."""
    d = 1.0
    y = np.zeros(int(d * SR))
    for k, s in enumerate((0.0, 0.03)):
        place(y, s, bp(noise(int(0.05 * SR), 211 + k), 1500, 7000) * np.exp(-tt(0.05) / 0.015) * (0.3 + 0.2 * k))
    place(y, 0.06, brass(67, 0.11, 0.5, vib=False))   # G4
    place(y, 0.17, brass(72, 0.11, 0.5, vib=False))   # C5
    for m in (72, 76, 79):
        place(y, 0.28, brass(m, 0.68, 0.32))
    tc = tt(d) - 0.28
    cym = hp(noise(len(tc), 213), 5000) * np.exp(-np.maximum(tc, 0) / 0.25) * np.clip(tc / 0.002, 0, 1) * 0.15
    return y + cym


def match_end():
    """~1.7 s, you did not win: the sad trombone 'wah wah wah waaah', friendly, with a sheepish little cluck."""
    d = 1.7
    y = np.zeros(int(d * SR))
    notes = [(0.0, 0.26, 63), (0.3, 0.26, 62), (0.6, 0.26, 61)]
    for s, nd, m in notes:
        place(y, s, lp(brass(m, nd, 0.55, vib=False), 1800))
    # the long last note wobbles (that is the joke)
    ld = 0.75
    lt = tt(ld)
    f = midi(60) * (1 + 0.025 * np.sin(2 * np.pi * 6 * lt) * np.clip(lt / 0.15, 0, 1)) * (1 - 0.03 * lt)
    last = lp(np.tanh(1.4 * tone(f, (1.0, 0.6, 0.4, 0.25, 0.15, 0.1))), 1500)
    last *= np.minimum(1, lt / 0.02) * np.clip((ld - lt) / 0.12, 0, 1)
    place(y, 0.9, last * 0.55)
    F = [(620, 260, 1.0), (1150, 320, 0.6), (2400, 500, 0.2)]
    place(y, 1.5, syllable(0.15, [(0, 330), (0.4, 300), (1, 210)], F, rasp=0.3, breath=0.05, att=0.008,
                           decay_frac=0.6, seed=221) * 0.45)
    return y


def match_victory():
    """~2.0 s, you won: a rooster's 'cock-a-doodle-DOO!' riding a brass fanfare and a cymbal crash."""
    d = 2.0
    y = np.zeros(int(d * SR))
    for i, m in enumerate([67, 72, 76]):
        place(y, i * 0.1, brass(m, 0.12, 0.45, vib=False))
    for m in (72, 76, 79, 84):
        place(y, 0.3, brass(m, 1.6, 0.26))
    tc = tt(d) - 0.3
    y += hp(noise(len(tc), 231), 5000) * np.exp(-np.maximum(tc, 0) / 0.35) * np.clip(tc / 0.002, 0, 1) * 0.14
    y += thump(d, 120, 60, 0.25, 0.6) * (tt(d) >= 0.3)
    # the crow: four syllables, the last one long and proud
    F = [(950, 380, 1.0), (1900, 520, 0.7), (3100, 700, 0.35)]
    crow = [(0.55, 0.09, [(0, 520), (1, 600)]), (0.66, 0.08, [(0, 560), (1, 520)]),
            (0.76, 0.12, [(0, 620), (1, 700)]), (0.9, 0.55, [(0, 680), (0.15, 900), (0.7, 860), (1, 560)])]
    for i, (s, sd, pts) in enumerate(crow):
        place(y, s, syllable(sd, pts, F, rasp=0.55, sub=0.1, breath=0.1, att=0.006, decay_frac=0.45,
                             seed=232 + i) * 0.75)
    return y


# ======================================================= new moments (no clip before)


def victim_hit():
    """~240 ms, your own bird got hit: a cartoon THWACK and a short indignant 'BAWK!'."""
    d = 0.24
    y = np.zeros(int(d * SR))
    place(y, 0.0, thump(0.12, 180, 70, 0.04, 1.0))
    place(y, 0.0, lp(noise(int(0.05 * SR), 241), 3000) * np.exp(-tt(0.05) / 0.006) * 0.9)   # the slap
    place(y, 0.0, wood_block(420, 0.06, 242, 0.4))
    place(y, 0.04, squawk(0.17, [(0, 600), (0.2, 980), (1, 640)], 243, rasp=1.0) * 0.8)
    return y


def cargo_lost():
    """~450 ms, your food was knocked or stolen out of you: kernels spilling on the ground and a 'buk-buk-BAWK?!'."""
    d = 0.45
    y = grains(d, 45, 251, start=0.0, spread=0.32, density="front", gain=0.75)
    place(y, 0.02, squawk(0.06, [(0, 420), (1, 470)], 252, rasp=0.6) * 0.5)
    place(y, 0.1, squawk(0.06, [(0, 440), (1, 500)], 253, rasp=0.6) * 0.5)
    place(y, 0.19, squawk(0.22, [(0, 520), (0.3, 950), (1, 1050)], 254, rasp=0.9) * 0.75)   # rises: "hey!"
    return y


def steal_grab():
    """~380 ms, your stolen corn lands in your sack: a sack 'shwip' and a cash-register 'cha-CHING!'."""
    d = 0.38
    n = int(d * SR)
    y = np.zeros(n)
    sd = 0.08
    sw = tvbp(noise(int(sd * SR), 261), glide(sd, 900, 3000), q=1.8) * np.sin(np.pi * np.clip(tt(sd) / sd, 0, 1))
    place(y, 0.0, sw * 0.8)
    place(y, 0.07, grains(0.08, 10, 262, spread=0.05, gain=0.5))           # "cha": coins / kernels rattle
    place(y, 0.07, wood_block(900, 0.05, 263, 0.35))                       # the drawer catch
    place(y, 0.14, bell_hit(midi(93), 0.24, 264, 0.9, tau=0.11))          # "CHING": A6
    place(y, 0.14, bell_hit(midi(100), 0.24, 265, 0.5, tau=0.09))         # E7 on top
    return y


def peck_collect():
    """~140 ms, your Peck landed on a pile: two quick beak pecks on corn and a few kernels rattling."""
    d = 0.14
    y = np.zeros(int(d * SR))
    for i, s in enumerate((0.0, 0.045)):
        pk = modal(0.03, [(1900 - 200 * i, 0.004, 1.0), (3400, 0.002, 0.5), (900, 0.006, 0.4)], 271 + i)
        crunch = hp(bp(noise(int(0.03 * SR), 273 + i), 2000, 7000), 1500) * np.exp(-tt(0.03) / 0.004) * 0.5
        place(y, s, (pk + crunch) * (1.0 - 0.15 * i))
    place(y, 0.06, grains(0.08, 7, 275, spread=0.05, gain=0.35))
    return np.tanh(2.5 * y / np.abs(y).max())   # thickened, as shell_close


# ================================================================ table + write

# file -> (generator, folder, AudioRegistrySO slot, own L100 target in LUFS or 0 for the -15 convention)
CLIPS = {
    "hit_confirm.wav": (hit_confirm, ABILITIES, "HitConfirm", 0.0),
    "cast_whiff.wav": (cast_whiff, ABILITIES, "CastWhiff", 0.0),
    "denied_click.wav": (denied_click, ABILITIES, "DeniedClick", -21.0),
    "shell_close.wav": (shell_close, ABILITIES, "ShellClose", 0.0),
    "shell_open.wav": (shell_open, ABILITIES, "ShellOpen", 0.0),
    "hunt_live.wav": (hunt_live, ABILITIES, "HuntLive", 0.0),
    "ability_activate.wav": (ability_activate, ABILITIES, "AbilityActivate", 0.0),
    "ability_expire.wav": (ability_expire, ABILITIES, "AbilityExpire", 0.0),
    "cargo_full.wav": (cargo_full, MATCH, "CargoFull", 0.0),
    "deposit.wav": (deposit, MATCH, "Deposit", 0.0),
    "peck_collect.wav": (peck_collect, MATCH, "Collect", 0.0),
    "victim_hit.wav": (victim_hit, MATCH, "Hit", 0.0),
    "cargo_lost.wav": (cargo_lost, MATCH, "CargoLost", 0.0),
    "steal_grab.wav": (steal_grab, MATCH, "StealGrab", 0.0),
    "removal.wav": (removal, MATCH, "Stun", 0.0),
    "event_sting.wav": (event_sting, MATCH, "MatchStart", 0.0),
    "match_end.wav": (match_end, MATCH, "MatchEnd", 0.0),
    "match_victory.wav": (match_victory, MATCH, "MatchVictory", 0.0),
}


def render(name):
    gen, _, _, target = CLIPS[name]
    x = master_sfx(gen())
    if target:   # a quieter clip (DeniedClick): pull its loudest 100 ms down to its own target
        x = x * 10 ** (min(0.0, target - max_loud_100ms(x)) / 20)
    return x


def write(name, x):
    folder = CLIPS[name][1]
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, name)
    wavfile.write(path, SR, np.round(np.clip(x, -1, 1) * 32767).astype(np.int16))
    return path


if __name__ == "__main__":
    args = sys.argv[1:]
    report = "--report" in args
    names = [a for a in args if a in CLIPS] or list(CLIPS)
    print(f"{'file':22s} {'slot':16s} {'ms':>5s} {'peak':>6s} {'L100':>6s}")
    for name in names:
        x = render(name)
        if not report:
            write(name, x)
        print(f"{name:22s} {CLIPS[name][2]:16s} {len(x) / SR * 1000:5.0f} "
              f"{20 * np.log10(np.abs(x).max()):6.1f} {max_loud_100ms(x):6.1f}")
