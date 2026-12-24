# UX Designer facts: Cluck Wars

Does not write C#; outputs parameter values and rationale for `senior-dev`.
Tools: Read, Grep, Unity bridge (screenshot, game-view capture to assess visual timing).

- Physics feel runs in `FixedUpdateNetwork` / `FixedDeltaTime`; visual feel in `Update` /
  `Time.deltaTime`. Never mix them.
- Input: `CompositeInputProvider` and `ChickenController` movement. Input is read from the Fusion
  buffer (`GetInput<PlayerNetworkInput>`), so about 50 ms latency is baked in (Shared Mode).
- Screen shake: `MatchCamera.ApplyShake()`. Calibration: HP hit 0.12 magnitude / 0.25 s; death
  0.35 / 0.45 s; Y axis damped 0.3x; fires only on `HasInputAuthority`.
- Ability feel: windup / active / recovery, VFX onset, SFX onset; coordinate with `vfx-artist`
  and `audio-designer`.
- Mobile joystick: `TouchControlsController` drives the touch leg of `CompositeInputProvider`; check dead
  zone and sensitivity separately from keyboard.

## Feel targets (GDD)
- Movement snappy, low latency; Speedy noticeably faster than Warrior; Fatty heavy and planted.
- Abilities: clear windup, decisive impact, legible recovery; no two feel the same.
- Hit reactions visible but not disruptive. A killed bird is out 3 s (`RemovalSeconds`, `MarkKill.asset`) and it feels like a real punishment.
