"""Chicken noise set (audition). No samples; reuses the project's cluck voice (tools/audio/menu/synth.py syllable)."""
import os, sys
import numpy as np
import audiolib as A
from audiolib import SR, noise, bp, lp, hp, place, tt

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "menu"))
import synth  # noqa: E402  (importable: its writer is under __main__)
syl = synth.syllable

HEN = [(700, 300, 1.0), (1500, 400, 0.65), (2700, 600, 0.3)]
WIDE = [(900, 450, 1.0), (1900, 600, 0.7), (3200, 900, 0.4)]


def _buf(d):
    return np.zeros(int(d * SR))


def chicken_cluck_soft():
    y = _buf(0.42)
    place(y, 0.00, syl(0.07, [(0, 380), (0.4, 430), (1, 330)], HEN, rasp=0.35, breath=0.05, att=0.004, seed=101) * 0.8)
    place(y, 0.13, syl(0.24, [(0, 330), (0.15, 520), (0.5, 450), (1, 300)], HEN, rasp=0.35, breath=0.06, att=0.008, decay_frac=0.55, seed=102))
    return y


def chicken_cluck_triple():
    y = _buf(0.62)
    for i, s in enumerate([0.0, 0.12, 0.24]):
        place(y, s, syl(0.075, [(0, 400 + 25 * i), (0.35, 470 + 25 * i), (1, 350)], HEN, rasp=0.3, breath=0.05, att=0.003, decay_frac=0.65, seed=110 + i) * (0.85 - 0.05 * i))
    place(y, 0.38, syl(0.22, [(0, 340), (0.18, 560), (0.55, 470), (1, 300)], HEN, rasp=0.35, breath=0.06, att=0.008, decay_frac=0.55, seed=114))
    return y


def chicken_bank_cheer():
    """Banking food: happy rising bok-bok-bok-BOK, bright."""
    F = [(850, 350, 1.0), (1800, 500, 0.7), (3000, 700, 0.35)]
    y = _buf(0.72)
    for i, s in enumerate([0.0, 0.10, 0.20]):
        f = 420 + 70 * i
        place(y, s, syl(0.065, [(0, f), (0.35, f * 1.15), (1, f * 0.95)], F, rasp=0.2, breath=0.04, att=0.003, decay_frac=0.65, seed=120 + i) * 0.8)
    place(y, 0.32, syl(0.30, [(0, 600), (0.2, 900), (0.55, 820), (1, 560)], F, rasp=0.25, breath=0.05, att=0.006, decay_frac=0.55, seed=124))
    return y


def chicken_squawk_hit():
    """Startled squawk when robbed or hit: one loud rising bwaak."""
    y = _buf(0.5)
    place(y, 0.0, syl(0.42, [(0, 480), (0.12, 950), (0.4, 820), (1, 520)], WIDE, rasp=0.55, sub=0.15, breath=0.12, att=0.006, decay_frac=0.5, seed=130))
    return y


def chicken_alarm_call():
    """Danger: five quick 'bwak' climbing in pitch and speed."""
    y = _buf(1.0)
    starts = [0.0, 0.17, 0.32, 0.45, 0.56]
    for i, s in enumerate(starts):
        f = 520 + 55 * i
        place(y, s, syl(0.11, [(0, f), (0.25, f * 1.5), (1, f * 1.05)], WIDE, rasp=0.45, breath=0.1, att=0.004, decay_frac=0.6, seed=140 + i) * (0.7 + 0.07 * i))
    place(y, 0.68, syl(0.3, [(0, 800), (0.2, 1150), (1, 700)], WIDE, rasp=0.5, breath=0.12, att=0.006, decay_frac=0.55, seed=146))
    return y


def chicken_death_flop():
    """Cartoon defeat: squawk, long falling 'bwaaah', feather flutter, soft plop. Silly, never grim."""
    n = int(1.1 * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    place(y, 0.0, syl(0.16, [(0, 520), (0.3, 1000), (1, 850)], WIDE, rasp=0.5, breath=0.1, att=0.004, decay_frac=0.5, seed=150))
    place(y, 0.14, syl(0.62, [(0, 820), (0.15, 760), (0.7, 380), (1, 210)], WIDE, rasp=0.5, sub=0.2, breath=0.1, att=0.01, decay_frac=0.45, seed=151) * 0.9)
    flap = bp(noise(n, 152), 800, 5000, 2) * (0.5 + 0.5 * np.sin(2 * np.pi * 17 * t)) ** 2
    fenv = np.clip((t - 0.1) / 0.05, 0, 1) * np.exp(-np.maximum(t - 0.1, 0) / 0.28)
    y += flap * fenv * 0.28
    pl = tt(0.12)
    plop = np.sin(2 * np.pi * np.cumsum(170 * np.exp(-pl / 0.03) + 60) / SR) * np.exp(-pl / 0.035) * np.clip(pl / 0.002, 0, 1)
    place(y, 0.8, plop * 0.5)
    return y


def rooster_crow():
    F = [(950, 350, 1.0), (1900, 500, 0.7), (3100, 700, 0.4)]
    y = _buf(1.7)
    place(y, 0.00, syl(0.20, [(0, 560), (0.5, 760), (1, 880)], F, rasp=0.35, breath=0.08, att=0.015, decay_frac=0.3, seed=160) * 0.8)
    place(y, 0.24, syl(0.16, [(0, 700), (0.5, 940), (1, 980)], F, rasp=0.35, breath=0.08, att=0.01, decay_frac=0.3, seed=161) * 0.85)
    place(y, 0.45, syl(0.55, [(0, 800), (0.25, 1250), (0.6, 1450), (1, 1150)], F, rasp=0.4, sub=0.1, breath=0.1, att=0.02, decay_frac=0.25, seed=162))
    place(y, 1.02, syl(0.62, [(0, 1150), (0.25, 1000), (0.6, 700), (1, 420)], F, rasp=0.5, sub=0.1, breath=0.12, att=0.01, decay_frac=0.5, seed=163) * 0.85)
    return y


def chick_peep():
    F = [(3000, 900, 1.0), (5200, 1400, 0.35)]
    y = _buf(0.5)
    for i, s in enumerate([0.0, 0.14, 0.30]):
        f = 2300 + 250 * (i % 2)
        place(y, s, syl(0.07, [(0, f), (0.4, f * 1.35), (1, f * 1.1)], F, rasp=0.05, breath=0.02, att=0.004, decay_frac=0.6, seed=170 + i) * 0.8)
    return y


def chicken_wing_flap():
    n = int(0.55 * SR)
    t = np.arange(n) / SR
    am = (0.5 + 0.5 * np.sin(2 * np.pi * 15 * t - 1.5)) ** 2.5
    y = bp(noise(n, 180), 500, 4500, 2) * am + lp(noise(n, 181), 300) * am * 0.6
    return y * np.clip(t / 0.02, 0, 1) * np.exp(-t / 0.3)


SFX = {f.__name__: f for f in [chicken_cluck_soft, chicken_cluck_triple, chicken_bank_cheer, chicken_squawk_hit,
                               chicken_alarm_call, chicken_death_flop, rooster_crow, chick_peep, chicken_wing_flap]}
SFX_LEVEL = {"chick_peep": -20.0, "chicken_wing_flap": -22.0}
