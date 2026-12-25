"""Chicken noise set v2: organic voice. No samples; numpy/scipy only.
Less synthy than v1: random-walk pitch jitter, per-pulse shimmer, biphonic second source (two-sided syrinx),
nonlinear drive, time-varying formants, glottal-stop onset click, humanised timing, a touch of room."""
import numpy as np
from scipy import signal
import audiolib as A
from audiolib import SR, noise, bp, lp, hp, place, tt, contour


def _rw(n, seed, hz, depth=1.0):
    x = lp(noise(n, seed), hz)
    return depth * x / (x.std() + 1e-9)


def voice(d, f0pts, FA, FB=None, jit=0.035, shim=0.35, bi=0.3, bi_ratio=1.62, sub=0.0, breath=0.12,
          att=0.006, decay=0.55, drive=2.2, tilt=1.3, click=0.5, seed=0):
    n = int(d * SR)
    t = np.arange(n) / SR
    f = contour(f0pts, n) * (1 + jit * _rw(n, seed + 1, 45) + 0.012 * _rw(n, seed + 2, 7))
    ph = 2 * np.pi * np.cumsum(f) / SR
    src = np.zeros(n)
    for k in range(1, 31):
        src += np.sin(k * ph) / k ** tilt * (k * f < 9000)
    if bi > 0:
        f2 = f * bi_ratio * (1 + 0.012 * _rw(n, seed + 4, 20))
        ph2 = 2 * np.pi * np.cumsum(f2) / SR
        s2 = np.zeros(n)
        for k in range(1, 13):
            s2 += np.sin(k * ph2) / k ** (tilt + 0.2) * (k * f2 < 9000)
        src += bi * s2
    if sub > 0:
        src += sub * np.sin(ph / 2)
    src = np.tanh(drive * src / (np.abs(src).max() + 1e-9))
    src *= np.clip(1 + shim * 0.5 * _rw(n, seed + 3, 70), 0.15, None)
    air = bp(noise(n, seed + 5), 1000, 7000) * (0.35 + 0.65 * np.abs(src)) * breath * 1.2
    src = src + air
    FB = FB or FA
    r = np.clip(t / d, 0, 1) ** 1.2
    voc = np.zeros(n)
    for (fa, bwa, g), (fb, bwb, _) in zip(FA, FB):
        a = bp(src, max(60, fa - bwa / 2), fa + bwa / 2, 2)
        b = a if (fa == fb and bwa == bwb) else bp(src, max(60, fb - bwb / 2), fb + bwb / 2, 2)
        voc += g * ((1 - r) * a + r * b)
    ds = d * (1 - decay)
    env = np.minimum(1, t / att) ** 0.8 * np.where(t < ds, 1, np.exp(-(t - ds) / (d * decay / 3.5)))
    y = voc * env
    if click > 0:
        cb = bp(noise(n, seed + 6), 1200, 4500) * np.exp(-t / 0.0025) * np.clip(t / 0.0004, 0, 1)
        y = y + cb * click * y.std() * 2.5
    return y


def organic(y, seed, wet=0.13):
    n = len(y)
    il = int(0.12 * SR)
    ir = lp(noise(il, 900 + seed), 5500) * np.exp(-np.arange(il) / SR / 0.035)
    ir[: int(0.004 * SR)] = 0
    y = y + wet * signal.fftconvolve(y, ir / np.abs(ir).sum() * 6)[:n]
    y = hp(y, 120)
    return lp(y, 9000)


def _rnd(seed):
    return np.random.default_rng(seed)


HEN_A = [(900, 320, 1.0), (1750, 420, 0.6), (2800, 600, 0.3)]
HEN_B = [(620, 260, 1.0), (1350, 360, 0.5), (2500, 600, 0.25)]
SQ_A = [(1000, 480, 1.0), (2000, 650, 0.7), (3300, 900, 0.4)]
SQ_B = [(750, 420, 1.0), (1600, 600, 0.6), (3000, 900, 0.35)]


def _buf(d):
    return np.zeros(int(d * SR))


def chicken_cluck_soft():
    r = _rnd(11); y = _buf(0.46)
    place(y, 0.0, voice(0.075, [(0, 380), (0.4, 450), (1, 330)], HEN_A, HEN_B, bi=0.25, breath=0.06, att=0.004, seed=201) * 0.8)
    place(y, 0.13 + r.uniform(-.005, .005), voice(0.26, [(0, 330), (0.15, 560), (0.5, 450), (1, 290)], HEN_A, HEN_B, bi=0.3, breath=0.08, att=0.01, decay=0.55, seed=202))
    return organic(y, 1)


def chicken_cluck_triple():
    r = _rnd(12); y = _buf(0.66)
    for i, s in enumerate([0.0, 0.125, 0.25]):
        f = (400 + 25 * i) * r.uniform(.96, 1.05)
        place(y, s + r.uniform(-.008, .008), voice(0.08, [(0, f), (0.35, f * 1.2), (1, f * 0.88)], HEN_A, HEN_B, bi=0.25, breath=0.06, att=0.003, decay=0.65, seed=210 + i) * (0.9 - 0.06 * i))
    place(y, 0.40, voice(0.24, [(0, 340), (0.18, 580), (0.55, 470), (1, 290)], HEN_A, HEN_B, bi=0.3, breath=0.08, att=0.01, decay=0.55, seed=214))
    return organic(y, 2)


def chicken_bank_cheer():
    r = _rnd(13)
    FA = [(1000, 380, 1.0), (1900, 500, 0.65), (3000, 700, 0.35)]
    FB = [(800, 340, 1.0), (1650, 480, 0.55), (2800, 700, 0.3)]
    y = _buf(0.78)
    for i, s in enumerate([0.0, 0.105, 0.21]):
        f = (430 + 75 * i) * r.uniform(.97, 1.04)
        place(y, s + r.uniform(-.006, .006), voice(0.07, [(0, f), (0.35, f * 1.18), (1, f * 0.92)], FA, FB, bi=0.2, breath=0.05, att=0.003, decay=0.65, seed=220 + i) * 0.85)
    place(y, 0.34, voice(0.34, [(0, 600), (0.2, 950), (0.5, 850), (0.8, 640), (1, 560)], FA, FB, bi=0.3, breath=0.07, att=0.007, decay=0.5, seed=224))
    return organic(y, 3)


def chicken_squawk_hit():
    y = _buf(0.52)
    place(y, 0.0, voice(0.44, [(0, 470), (0.1, 980), (0.4, 850), (1, 500)], SQ_A, SQ_B, jit=0.05, shim=0.5, bi=0.5, bi_ratio=1.5, sub=0.12, breath=0.15, att=0.006, decay=0.5, drive=3.0, click=0.6, seed=230))
    return organic(y, 4, 0.15)


def chicken_alarm_call():
    r = _rnd(15); y = _buf(1.05)
    for i, s in enumerate([0.0, 0.17, 0.32, 0.45, 0.56]):
        f = (520 + 55 * i) * r.uniform(.97, 1.04)
        place(y, s + r.uniform(-.006, .006), voice(0.115, [(0, f), (0.25, f * 1.55), (1, f * 1.0)], SQ_A, SQ_B, jit=0.045, shim=0.45, bi=0.4, bi_ratio=1.5, breath=0.12, att=0.004, decay=0.6, drive=2.8, seed=240 + i) * (0.72 + 0.07 * i))
    place(y, 0.69, voice(0.32, [(0, 820), (0.2, 1200), (0.6, 950), (1, 680)], SQ_A, SQ_B, jit=0.05, shim=0.5, bi=0.45, bi_ratio=1.5, breath=0.14, att=0.006, decay=0.55, drive=3.0, seed=246))
    return organic(y, 5, 0.15)


def _flaps(times, seed, level=1.0):
    r = _rnd(seed); y = np.zeros(int((times[-1] + 0.12) * SR))
    for i, s in enumerate(times):
        d = 0.09; tt_ = tt(d)
        burst = (bp(noise(len(tt_), seed + i), 250, 3800, 2) * 0.8 + lp(noise(len(tt_), seed + 40 + i), 200) * 0.9)
        burst *= np.clip(tt_ / 0.004, 0, 1) * np.exp(-tt_ / r.uniform(0.02, 0.032))
        place(y, s + r.uniform(-.004, .004), burst * r.uniform(0.55, 1.0) * level)
    return y


def chicken_death_flop():
    n = int(1.15 * SR); t = np.arange(n) / SR; y = np.zeros(n)
    place(y, 0.0, voice(0.17, [(0, 520), (0.3, 1020), (1, 860)], SQ_A, SQ_B, jit=0.05, shim=0.5, bi=0.45, bi_ratio=1.5, breath=0.12, att=0.004, decay=0.5, drive=3.0, seed=250))
    place(y, 0.15, voice(0.66, [(0, 840), (0.15, 770), (0.7, 380), (1, 200)], SQ_A, SQ_B, jit=0.06, shim=0.55, bi=0.5, bi_ratio=1.45, sub=0.2, breath=0.12, att=0.01, decay=0.45, drive=3.0, seed=251) * 0.9)
    fl = _flaps([0.08, 0.15, 0.225, 0.31, 0.40, 0.50, 0.62, 0.76], 252, 0.55)
    y[: len(fl)] += fl[:n]
    pl = tt(0.12)
    plop = np.sin(2 * np.pi * np.cumsum(170 * np.exp(-pl / 0.03) + 60) / SR) * np.exp(-pl / 0.035) * np.clip(pl / 0.002, 0, 1)
    place(y, 0.85, plop * 0.45)
    return organic(y, 6, 0.14)


def rooster_crow():
    F1 = [(1000, 380, 1.0), (1950, 520, 0.7), (3100, 750, 0.4)]
    F2 = [(800, 340, 1.0), (1700, 480, 0.6), (2900, 700, 0.35)]
    y = _buf(1.75)
    place(y, 0.00, voice(0.21, [(0, 560), (0.5, 780), (1, 900)], F1, F2, jit=0.03, bi=0.2, breath=0.08, att=0.02, decay=0.3, seed=260) * 0.8)
    place(y, 0.25, voice(0.17, [(0, 700), (0.5, 960), (1, 1000)], F1, F2, jit=0.03, bi=0.2, breath=0.08, att=0.012, decay=0.3, seed=261) * 0.85)
    place(y, 0.46, voice(0.58, [(0, 800), (0.25, 1250), (0.55, 1480), (0.62, 1050), (0.75, 1300), (1, 1150)], F1, F2, jit=0.04, shim=0.4, bi=0.3, bi_ratio=1.5, sub=0.08, breath=0.1, att=0.025, decay=0.25, drive=2.6, seed=262))
    place(y, 1.06, voice(0.66, [(0, 1150), (0.25, 1000), (0.6, 700), (1, 400)], F1, F2, jit=0.06, shim=0.55, bi=0.45, bi_ratio=1.5, sub=0.25, breath=0.14, att=0.01, decay=0.5, drive=3.0, seed=263) * 0.85)
    return organic(y, 7, 0.16)


def chick_peep():
    F = [(3000, 900, 1.0), (5200, 1400, 0.35)]
    r = _rnd(18); y = _buf(0.52)
    for i, s in enumerate([0.0, 0.14, 0.30]):
        f = (2300 + 250 * (i % 2)) * r.uniform(.96, 1.05)
        place(y, s + r.uniform(-.006, .006), voice(0.075, [(0, f), (0.4, f * 1.4), (1, f * 1.1)], F, jit=0.035, shim=0.2, bi=0.0, breath=0.03, att=0.004, decay=0.6, tilt=0.9, drive=1.5, click=0.2, seed=270 + i) * 0.8)
    return organic(y, 8, 0.08)


def chicken_wing_flap():
    return organic(_flaps([0.0, 0.055, 0.115, 0.185, 0.265, 0.355, 0.46], 280), 9, 0.12)


SFX = {f.__name__: f for f in [chicken_cluck_soft, chicken_cluck_triple, chicken_bank_cheer, chicken_squawk_hit,
                               chicken_alarm_call, chicken_death_flop, rooster_crow, chick_peep, chicken_wing_flap]}
SFX_LEVEL = {"chick_peep": -20.0, "chicken_wing_flap": -22.0}
