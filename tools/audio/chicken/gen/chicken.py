"""Chicken noise set v3 ("eleven"): pulse-based voice. No samples; numpy/scipy only.
Source-filter model of a bird throat instead of summed sine harmonics:
  glottal pulse train with random period jitter, per-pulse shimmer and diplophonia (every other pulse weaker),
  a second pulse train (two-sided syrinx) that beats against the first, turbulence tied to the pulses,
  pulses ringing through moving formant resonators, rattle (fast AM) on alarms, a pitch register break,
  glottal-stop click at the start and a beak click at the end, per-call formant/pitch/timing variation, room."""
import numpy as np
from scipy import signal
import audiolib as A
from audiolib import SR, noise, bp, lp, hp, place, tt, contour

_place = place


def place(buf, start_s, sig):
    """Humanised timing can push the first syllable below 0 s: clamp the start."""
    return _place(buf, max(0.0, start_s), sig)


_KG = np.concatenate([np.linspace(0, 1, int(0.0004 * SR)), np.exp(-np.arange(int(0.0007 * SR)) / (0.00012 * SR))])
_KD = np.diff(_KG)  # differentiated glottal flow: the classic voice-source spectral tilt


def _rw(n, seed, hz, depth=1.0):
    x = lp(noise(n, seed), hz)
    return depth * x / (x.std() + 1e-9)


def _pulses(f, seed, shim, diplo):
    n = len(f)
    r = np.random.default_rng(seed)
    idx = np.floor(np.cumsum(f) / SR)
    pos = np.nonzero(np.diff(idx, prepend=0) > 0)[0]
    amp = np.clip(1 + shim * 0.6 * r.standard_normal(len(pos)), 0.15, None)
    amp[1::2] *= (1 - diplo)
    exc = np.zeros(n)
    exc[pos] = amp
    return signal.fftconvolve(exc, _KD)[:n]


def voice(d, f0pts, FA, FB=None, jit=0.04, shim=0.4, diplo=0.15, bi=0.3, bi_ratio=1.55, breath=0.2,
          att=0.005, decay=0.55, click=0.6, click_end=0.0, rattle=0.0, brk=None, fscale=1.0, seed=0):
    n = int(d * SR)
    t = np.arange(n) / SR
    f = contour(f0pts, n) * (1 + jit * _rw(n, seed + 1, 45) + 0.015 * _rw(n, seed + 2, 7))
    if brk:  # register break: (time_frac, ratio) sudden pitch jump that settles back
        tb, ratio = brk
        bump = 1 + (ratio - 1) * np.exp(-np.abs(t / d - tb) / 0.03)
        f = f * bump
    src = _pulses(f, seed + 3, shim, diplo)
    if bi > 0:
        f2 = f * bi_ratio * (1 + 0.015 * _rw(n, seed + 4, 20))
        src = src + bi * _pulses(f2, seed + 5, shim, diplo)
    penv = lp(np.abs(src), 500)
    penv = penv / (penv.max() + 1e-9)
    air = bp(noise(n, seed + 6), 900, 7500) * (0.25 + 0.75 * penv)
    src = src / (np.abs(src).max() + 1e-9) + breath * 1.4 * air / (np.abs(air).max() + 1e-9)
    FB = FB or FA
    r = np.clip(t / d, 0, 1) ** 1.2
    voc = np.zeros(n)
    for (fa, bwa, g), (fb, bwb, _) in zip(FA, FB):
        fa, fb = fa * fscale, fb * fscale
        a = bp(src, max(60, fa - bwa / 2), fa + bwa / 2, 2)
        b = bp(src, max(60, fb - bwb / 2), fb + bwb / 2, 2)
        voc += g * ((1 - r) * a + r * b)
    voc = voc / (np.abs(voc).max() + 1e-9)
    if rattle > 0:
        voc = voc * (1 - rattle * (0.5 + 0.5 * np.sin(2 * np.pi * (28 + 6 * _rw(n, seed + 7, 5)) * t)))
    ds = d * (1 - decay)
    env = np.minimum(1, t / att) ** 0.7 * np.where(t < ds, 1, np.exp(-(t - ds) / (d * decay / 3.5)))
    y = voc * env
    if click > 0:
        y = y + bp(noise(n, seed + 8), 1200, 4800) * np.exp(-t / 0.0022) * np.clip(t / 0.0003, 0, 1) * click * 0.5
    if click_end > 0:
        te = np.clip(t - (d - 0.012), 0, None)
        y = y + bp(noise(n, seed + 9), 1500, 5500) * np.exp(-te / 0.0018) * (te > 0) * click_end * 0.35 * np.exp(-0.0)
    return y


def organic(y, seed, wet=0.2):
    n = len(y)
    il = int(0.2 * SR)
    ir = lp(noise(il, 900 + seed), 5000) * np.exp(-np.arange(il) / SR / 0.05)
    ir[: int(0.005 * SR)] = 0
    y = y + wet * signal.fftconvolve(y, ir / np.abs(ir).sum() * 6)[:n]
    y = hp(y, 110)
    return lp(y, 9500)


def _rnd(seed):
    return np.random.default_rng(seed)


HEN_A = [(900, 300, 1.0), (1750, 400, 0.6), (2800, 600, 0.3)]
HEN_B = [(600, 250, 1.0), (1300, 340, 0.5), (2450, 600, 0.25)]
SQ_A = [(1000, 460, 1.0), (2000, 650, 0.7), (3300, 900, 0.4)]
SQ_B = [(720, 400, 1.0), (1550, 600, 0.6), (3000, 900, 0.35)]


def _buf(d):
    return np.zeros(int(d * SR))


def _vs(r):
    return r.uniform(0.94, 1.06)


def chicken_cluck_soft():
    r = _rnd(31); y = _buf(0.46)
    place(y, 0.0, voice(0.075, [(0, 380), (0.4, 450), (1, 330)], HEN_A, HEN_B, bi=0.3, breath=0.2, att=0.003, click_end=0.4, fscale=_vs(r), seed=301) * 0.8)
    place(y, 0.13 + r.uniform(-.006, .006), voice(0.26, [(0, 330), (0.15, 560), (0.5, 450), (1, 290)], HEN_A, HEN_B, bi=0.35, breath=0.22, att=0.008, decay=0.55, fscale=_vs(r), seed=302))
    return organic(y, 1)


def chicken_cluck_triple():
    r = _rnd(32); y = _buf(0.66)
    for i, s in enumerate([0.0, 0.125, 0.25]):
        f = (400 + 25 * i) * r.uniform(.95, 1.06)
        place(y, s + r.uniform(-.009, .009), voice(0.08, [(0, f), (0.35, f * 1.2), (1, f * 0.88)], HEN_A, HEN_B, bi=0.3, breath=0.2, att=0.003, decay=0.65, click_end=0.4, fscale=_vs(r), seed=310 + i) * (0.92 - 0.06 * i) * r.uniform(.9, 1.05))
    place(y, 0.40, voice(0.24, [(0, 340), (0.18, 580), (0.55, 470), (1, 290)], HEN_A, HEN_B, bi=0.35, breath=0.22, att=0.008, decay=0.55, fscale=_vs(r), seed=314))
    return organic(y, 2)


def chicken_bank_cheer():
    r = _rnd(33)
    FA = [(1000, 360, 1.0), (1900, 480, 0.65), (3000, 700, 0.35)]
    FB = [(780, 320, 1.0), (1650, 460, 0.55), (2800, 700, 0.3)]
    y = _buf(0.78)
    for i, s in enumerate([0.0, 0.105, 0.21]):
        f = (430 + 75 * i) * r.uniform(.97, 1.05)
        place(y, s + r.uniform(-.007, .007), voice(0.07, [(0, f), (0.35, f * 1.18), (1, f * 0.92)], FA, FB, bi=0.25, breath=0.16, att=0.003, decay=0.65, click_end=0.35, fscale=_vs(r), seed=320 + i) * 0.85)
    place(y, 0.34, voice(0.34, [(0, 600), (0.2, 950), (0.5, 850), (0.8, 640), (1, 560)], FA, FB, bi=0.35, breath=0.18, att=0.006, decay=0.5, fscale=_vs(r), seed=324))
    return organic(y, 3)


def chicken_squawk_hit():
    r = _rnd(34); y = _buf(0.52)
    place(y, 0.0, voice(0.44, [(0, 470), (0.1, 980), (0.4, 850), (1, 500)], SQ_A, SQ_B, jit=0.06, shim=0.6, diplo=0.3, bi=0.6, bi_ratio=1.5, breath=0.35, att=0.005, decay=0.5, click=0.8, rattle=0.2, brk=(0.35, 1.18), fscale=_vs(r), seed=330))
    return organic(y, 4, 0.22)


def chicken_alarm_call():
    r = _rnd(35); y = _buf(1.05)
    for i, s in enumerate([0.0, 0.17, 0.32, 0.45, 0.56]):
        f = (520 + 55 * i) * r.uniform(.96, 1.05)
        place(y, s + r.uniform(-.007, .007), voice(0.115, [(0, f), (0.25, f * 1.55), (1, f * 1.0)], SQ_A, SQ_B, jit=0.055, shim=0.55, diplo=0.25, bi=0.5, bi_ratio=1.5, breath=0.28, att=0.004, decay=0.6, click=0.7, click_end=0.3, fscale=_vs(r), seed=340 + i) * (0.72 + 0.07 * i) * r.uniform(.92, 1.05))
    place(y, 0.69, voice(0.32, [(0, 820), (0.2, 1200), (0.6, 950), (1, 680)], SQ_A, SQ_B, jit=0.06, shim=0.6, diplo=0.3, bi=0.55, bi_ratio=1.5, breath=0.3, att=0.005, decay=0.55, rattle=0.25, brk=(0.5, 1.15), fscale=_vs(r), seed=346))
    return organic(y, 5, 0.22)


def _flaps(times, seed, level=1.0):
    r = _rnd(seed); y = np.zeros(int((times[-1] + 0.14) * SR))
    for i, s in enumerate(times):
        d = 0.11; tt_ = tt(d)
        burst = (bp(noise(len(tt_), seed + i), 200, 4200, 2) * 0.8 + lp(noise(len(tt_), seed + 40 + i), 180) * 1.0
                 + hp(noise(len(tt_), seed + 80 + i), 3000) * 0.25)
        burst *= np.clip(tt_ / 0.005, 0, 1) * np.exp(-tt_ / r.uniform(0.022, 0.04)) * (1 + 0.5 * np.sin(2 * np.pi * 70 * tt_ + r.uniform(0, 6)))
        place(y, s + r.uniform(-.005, .005), burst * r.uniform(0.5, 1.0) * level)
    return y


def chicken_death_flop():
    r = _rnd(36)
    n = int(1.15 * SR); y = np.zeros(n)
    place(y, 0.0, voice(0.17, [(0, 520), (0.3, 1020), (1, 860)], SQ_A, SQ_B, jit=0.06, shim=0.6, diplo=0.3, bi=0.55, bi_ratio=1.5, breath=0.3, att=0.004, decay=0.5, click=0.8, fscale=_vs(r), seed=350))
    place(y, 0.15, voice(0.66, [(0, 840), (0.15, 770), (0.7, 380), (1, 200)], SQ_A, SQ_B, jit=0.07, shim=0.65, diplo=0.4, bi=0.6, bi_ratio=1.45, breath=0.28, att=0.01, decay=0.45, click=0.3, rattle=0.3, brk=(0.45, 1.2), fscale=_vs(r), seed=351) * 0.9)
    fl = _flaps([0.08, 0.15, 0.225, 0.31, 0.40, 0.50, 0.62, 0.76], 352, 0.6)
    y[: len(fl)] += fl[:n]
    pl = tt(0.12)
    plop = np.sin(2 * np.pi * np.cumsum(170 * np.exp(-pl / 0.03) + 60) / SR) * np.exp(-pl / 0.035) * np.clip(pl / 0.002, 0, 1)
    place(y, 0.85, plop * 0.45)
    return organic(y, 6, 0.2)


def rooster_crow():
    r = _rnd(37)
    F1 = [(1000, 360, 1.0), (1950, 500, 0.7), (3100, 750, 0.4)]
    F2 = [(780, 320, 1.0), (1700, 460, 0.6), (2900, 700, 0.35)]
    y = _buf(1.75)
    place(y, 0.00, voice(0.21, [(0, 560), (0.5, 780), (1, 900)], F1, F2, jit=0.035, shim=0.35, bi=0.25, breath=0.18, att=0.015, decay=0.3, click=0.3, fscale=_vs(r), seed=360) * 0.8)
    place(y, 0.25, voice(0.17, [(0, 700), (0.5, 960), (1, 1000)], F1, F2, jit=0.035, shim=0.35, bi=0.25, breath=0.18, att=0.01, decay=0.3, click=0.2, fscale=_vs(r), seed=361) * 0.85)
    place(y, 0.46, voice(0.58, [(0, 800), (0.25, 1250), (0.55, 1480), (0.75, 1300), (1, 1150)], F1, F2, jit=0.045, shim=0.45, diplo=0.2, bi=0.4, bi_ratio=1.5, breath=0.2, att=0.02, decay=0.25, click=0.2, brk=(0.6, 0.78), fscale=_vs(r), seed=362))
    place(y, 1.06, voice(0.66, [(0, 1150), (0.25, 1000), (0.6, 700), (1, 400)], F1, F2, jit=0.07, shim=0.6, diplo=0.4, bi=0.55, bi_ratio=1.5, breath=0.25, att=0.01, decay=0.5, click=0.1, rattle=0.2, fscale=_vs(r), seed=363) * 0.85)
    return organic(y, 7, 0.24)


def chick_peep():
    F = [(3000, 900, 1.0), (5200, 1400, 0.35)]
    r = _rnd(38); y = _buf(0.52)
    for i, s in enumerate([0.0, 0.14, 0.30]):
        f = (2300 + 250 * (i % 2)) * r.uniform(.95, 1.06)
        place(y, s + r.uniform(-.007, .007), voice(0.075, [(0, f), (0.4, f * 1.4), (1, f * 1.1)], F, jit=0.04, shim=0.25, diplo=0.05, bi=0.0, breath=0.08, att=0.004, decay=0.6, click=0.15, fscale=_vs(r), seed=370 + i) * 0.8)
    return organic(y, 8, 0.1)


def chicken_wing_flap():
    return organic(_flaps([0.0, 0.055, 0.115, 0.185, 0.265, 0.355, 0.46], 380), 9, 0.16)


SFX = {f.__name__: f for f in [chicken_cluck_soft, chicken_cluck_triple, chicken_bank_cheer, chicken_squawk_hit,
                               chicken_alarm_call, chicken_death_flop, rooster_crow, chick_peep, chicken_wing_flap]}
SFX_LEVEL = {"chick_peep": -20.0, "chicken_wing_flap": -22.0}
