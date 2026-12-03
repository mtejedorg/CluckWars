# In-match audio - MANIFEST

In-match cues that are not ability cues: cargo, being hit, the removal, the event banner and the match result.
Procedurally synthesised (numpy/scipy), no samples, no licence obligations. Generator: `tools/audio/match_sfx.py`
(`python -I tools/audio/match_sfx.py [file.wav ...]`; `--report` prints the loudness table without writing). Direction
(Maestro, 2026-12-03): "realistas pero caricaturescos, exagerados y divertidos". Format and mastering as the menu SFX
(`../UI/MANIFEST.md`): WAV, 48 kHz, 16-bit mono, peak at or below -3 dBFS, loudest 100 ms at about -15 LUFS. All go
through `IAudioService` from `AudioRegistrySO`, 2D, no falloff.

| File | Sound | Duration | Who hears it | Trigger / slot |
|---|---|---|---|---|
| `peck_collect.wav` | Two beak pecks on corn, a few kernels rattling | 130 ms | own player | Own Peck landed on a pile (`ChickenLocalEvents.PeckLanded`). `AudioRegistry.Collect`. |
| `deposit.wav` | Corn poured into the wooden bin, then "ding-ding!" | 550 ms | own player | Whole load banked. `AudioRegistry.Deposit`. |
| `cargo_full.wav` | The stuffed crop goes "BOING" with a little hiccup | 280 ms | own player | Peck chain stopped on a full cargo. `AudioRegistry.CargoFull`. |
| `victim_hit.wav` | Cartoon thwack and an indignant "BAWK!" | 220 ms | own player | Own bird hit (knockback, stun / snare / root edge, zone catch). `AudioRegistry.Hit`. |
| `cargo_lost.wav` | Kernels spilling and "buk-buk-BAWK?!" | 420 ms | own player | Own bird lost food to a rival (`HitFeedback.NotifyCargoLoss`). `AudioRegistry.CargoLost`. |
| `steal_grab.wav` | Sack snatch and a cash-register "cha-CHING!" | 380 ms | own player | Own stolen corn landed in the cargo (with the held `+n`). `AudioRegistry.StealGrab`. |
| `removal.wav` | Frying-pan BONK, huge BAWK, feathers, circling birdies | 790 ms | everyone | Execute removal (`ChickenCombat`). `AudioRegistry.Stun`. |
| `event_sting.wav` | Snare flam into a brass "ta-da-DAAA!" | 1.0 s | everyone | Event banner (`MatchHud`). `AudioRegistry.MatchStart`. |
| `match_end.wav` | Sad trombone "wah wah wah waaah", friendly, and a sheepish cluck | 1.7 s | local player who lost | Match over (`GameManager`). `AudioRegistry.MatchEnd`. |
| `match_victory.wav` | Rooster crow over a brass fanfare and a cymbal | 2.0 s | local player who won | Match over (`GameManager`). `AudioRegistry.MatchVictory`. |

Victim sounds are one per impact (`OwnSoundRules.VictimSoundPlays`, window `FeedbackTuning.VictimSfxWindowSeconds`):
a first cargo loss still plays after the hit sound, nothing else repeats inside the window.
