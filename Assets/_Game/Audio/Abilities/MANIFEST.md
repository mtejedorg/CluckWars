# Ability cue audio - MANIFEST

In-match cues for the hold / release / cancel input model (Phase 6). Procedurally synthesised (numpy/scipy), no
samples, no licence obligations. Generator: `tools/audio/menu/synth.py` (`python synth.py ability_fizzle.wav
ability_cancel.wav`; it writes these two into this folder). Format and mastering as the menu SFX
(`../UI/MANIFEST.md`): WAV, 48 kHz, 16-bit mono, peak at or below -3 dBFS, loudest 100 ms matched to about -15 LUFS,
so the play volumes below are what keeps them soft. These are not UI cues: they are played by `AbilityController`
through `IAudioService` for the LOCAL player only, from `AudioRegistrySO`.

| File | Purpose | Duration | Volume | Trigger |
|---|---|---|---|---|
| `ability_fizzle.wav` | Soft airy "pfft" | 120 ms | 0.55 (`FeedbackTuning.FizzleSfxVolume`) | A target-gated move released with nobody in range. `AudioRegistry.AbilityFizzle`. |
| `ability_cancel.wav` | Soft low tick | 60 ms | 0.5 (`FeedbackTuning.CancelSfxVolume`) | A held move cancelled on purpose (touch edge band, Esc, right mouse). `AudioRegistry.AbilityCancel`. |
| `hit_confirm.wav` | "tok-TINK!": wood block, then a little bell a fourth up | 90 ms | 1.0 | Own cast landed on a rival. `AudioRegistry.HitConfirm` (`HitFeedback`). |
| `cast_whiff.wav` | Feather duster swung at nothing (air 1.2 kHz down to 500 Hz) | 120 ms | 0.6 (`FeedbackTuning.WhiffSfxVolumeMultiplier`) | Own cast hit nobody. `AudioRegistry.CastWhiff`. |
| `denied_click.wav` | Felt mallet on a closed wooden box; mastered to -21 LUFS | 40 ms | 1.0 | A refused press, with the hex bump. `AudioRegistry.DeniedClick` (`TouchControlsController`). |
| `shell_close.wav` | Toy egg halves snapping shut: double clack, hollow knock | 120 ms | 1.0 | Egg Shell close edge, every peer that sees it. `AudioRegistry.ShellClose`. |
| `shell_open.wav` | Eggshell crack, then a cork pop a fifth up and a sparkle | 200 ms | 1.0 | Egg Shell hatch edge. `AudioRegistry.ShellOpen`. |
| `hunt_live.wav` | Slide whistle shooting up into a marimba hit ("pounce!") | 250 ms | 0.9 (`MarkKillLiveAssassinVolume`) | Death Mark kill goes live, the Assassin only. `AudioRegistry.HuntLive` (ends the pitched MarkLock fallback). |
| `ability_activate.wav` | Cartoon "FWIP!": rising whoosh with a slide-whistle flick | 170 ms | 1.0 | Own cast. `AudioRegistry.AbilityActivate`, the 0 dB reference. Replaces the procedural saw sweep. |
| `ability_expire.wav` | A little balloon running out of air | 240 ms | 1.0 | A timed ability ran out. `AudioRegistry.AbilityExpire`. Replaces the procedural sweep. |

The eight rows above (2026-12-03) come from `tools/audio/match_sfx.py` (`python -I tools/audio/match_sfx.py`), not from
`synth.py`. Direction: "realistas pero caricaturescos, exagerados y divertidos" (Maestro). Same format and mastering.
