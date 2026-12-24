"""The leader crown sting (LeaderFeedback): a snare pickup, a brass "ta-ta-TAAA!" fanfare with a cymbal crash, and a proud
rooster crow on top. Cartoon and loud, never harsh (audio direction 2026-12-03). Procedural, numpy/scipy only, mastered like
every other SFX (tools/audio/menu/synth.py master_sfx: peak -3 dBFS, loudest 100 ms about -15 LUFS).

    python tools/audio/hud/leader_sting.py [out.wav]

Default output: Assets/_Game/Audio/Hud/leader_change.wav (relative to the repo root).
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, os.path.join(HERE, "..", "menu"))
import tempfile         # noqa: E402
_cwd = os.getcwd()
os.chdir(tempfile.mkdtemp())   # synth.py makes its (Windows) output folder on import: keep that side effect out of the repo
import synth as s       # noqa: E402
os.chdir(_cwd)
import numpy as np      # noqa: E402


def crow():
    """A short, bright 'cock-a-doo!' made of three cluck syllables climbing to a held top note."""
    F = [(900, 350, 1.0), (1900, 500, 0.65), (3100, 700, 0.3)]
    y = np.zeros(int(0.75 * s.SR))
    s.place(y, 0.00, s.syllable(0.09, [(0, 420), (0.5, 520), (1, 470)], F, rasp=0.45, sub=0.2, breath=0.06, att=0.004, decay_frac=0.5, seed=71) * 0.8)
    s.place(y, 0.11, s.syllable(0.09, [(0, 480), (0.5, 600), (1, 540)], F, rasp=0.45, sub=0.2, breath=0.06, att=0.004, decay_frac=0.5, seed=72) * 0.85)
    s.place(y, 0.23, s.syllable(0.46, [(0, 560), (0.15, 820), (0.7, 780), (1, 560)], F, rasp=0.4, sub=0.15, breath=0.08, att=0.01, decay_frac=0.45, seed=73))
    return y


def leader_change():
    d = 1.25
    t = s.tt(d)
    y = np.zeros_like(t)
    # Snare pickup: six quick hits rising in level, 0 to 0.21 s.
    for k in range(6):
        hit = s.tt(0.03)
        s.place(y, k * 0.035, s.bp(s.noise(len(hit), 200 + k), 1500, 7000) * np.exp(-hit / 0.012) * (0.2 + 0.12 * k))
    # Fanfare: ta-ta (G4, C5) then TAAA on a C major chord with E5/G5/C6.
    s.place(y, 0.21, s.brass(67, 0.10, 0.55, vib=False))
    s.place(y, 0.32, s.brass(72, 0.10, 0.55, vib=False))
    hit_at = 0.43
    for m in (72, 76, 79, 84):
        s.place(y, hit_at, s.brass(m, d - hit_at - 0.02, 0.34))
    # Crash and timpani on the chord.
    tc = t - hit_at
    on = np.clip(tc / 0.002, 0, 1)
    y += s.hp(s.noise(len(t), 210), 5000) * np.exp(-np.maximum(tc, 0) / 0.35) * on * 0.18
    y += np.sin(2 * np.pi * np.cumsum(np.where(tc > 0, 95 * np.exp(-np.maximum(tc, 0) / 0.1) + 65, 0)) / s.SR) * np.exp(-np.maximum(tc, 0) / 0.3) * on * 0.9
    # The rooster, on top of the held chord.
    s.place(y, hit_at + 0.08, crow() * 0.55)
    return y


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "Assets", "_Game", "Audio", "Hud", "leader_change.wav")
    os.makedirs(os.path.dirname(out) or ".", exist_ok=True)
    x = s.master_sfx(leader_change())
    pcm = np.round(np.clip(x, -1, 1) * 32767).astype(np.int16)
    from scipy.io import wavfile
    wavfile.write(out, s.SR, pcm)
    print("wrote", out, f"{len(x) / s.SR:.2f} s, loudest 100 ms {s.max_loud_100ms(x):.1f} LUFS")
