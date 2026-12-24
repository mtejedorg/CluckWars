# HUD stings - MANIFEST

Match-wide announcements heard by every peer. Procedurally synthesised (numpy/scipy), no samples, no licence obligations.
Format and mastering as the menu SFX (`../UI/MANIFEST.md`): WAV, 48 kHz, 16-bit mono, peak at or below -3 dBFS, loudest
100 ms matched to about -15 LUFS.

| File | Purpose | Duration | Volume | Trigger |
|---|---|---|---|---|
| `leader_change.wav` | Snare pickup, brass "ta-ta-TAAA!" with crash and timpani, a rooster crow on top | 1.25 s | 0.9 (`FeedbackTuning.LeaderStingVolume`) | The leader crown changes heads (new leader, or a tie at the top), with the NEW LEADER! banner. `AudioRegistry.LeaderChange`, played by `LeaderFeedback` on every peer. Generator: `tools/audio/hud/leader_sting.py`. |
