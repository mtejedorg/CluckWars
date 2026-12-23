# Chicken SFX audition set

Synthesized cartoon chicken noises, not yet used by the game. The continuation plan is on the
project's backlog item for chicken SFX (`backlog_plan`), not in this folder.

## Contents

| Path | What it is |
|---|---|
| `gen/chicken.py` | v3, current: source-filter model (glottal pulse train, two-sided syrinx, turbulence, moving formants, pitch register break, room) |
| `history/chicken_v2.py` | v2: additive syllables plus jitter, shimmer, second source, drive, formant motion, room. Rejected version kept for comparison, no user verdict |
| `history/chicken_v1.py` | v1: additive syllables from `../menu/synth.py`, static formants. User: "Pretty well in general, but we need less synthy sounds" |
| `audio.json` | audiogen config for the audition only; the repo is not wired for audiogen |

v1 and v2 were recovered from a session transcript after the scratch folder was cleaned, and
were re-rendered on 2026-12-23 to check them (9/9 pass).

## Render

From this folder:

```powershell
python "$HOME/.claude/skills/audiogen/scripts/audiogen.py" render --config audio.json
```

WAVs land in `out/` (git-ignored). To render v1 or v2, point `generators` in a copy of
`audio.json` at that file.

## Audition page

<https://claude.ai/artifact/A2gzWiagZfxqN9GhqXJYmy> (private): v3, v2 and v1 players per clip,
decisions C1 to C9. No decision was answered as of 2026-12-23.
