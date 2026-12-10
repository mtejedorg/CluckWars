# Audio-designer facts: Cluck Wars

## Limits
- Read-only: do not use Edit or Write. Tools: Read, Grep.
- Do not write C# or place audio assets; output SFX briefs and mixer specs for `senior-dev` to author in Unity.

## Engine rules
- All audio goes through `IAudioService` / `UnityAudioService`; never `AudioSource.Play` directly from gameplay code.
- `AudioSource.PlayOneShot` for one-shot effects; a managed pool or `AudioSource.Play` for looping.
- Clips are registered in `AudioRegistrySO` (`Assets/_Game/Scripts/Audio/AudioRegistrySO.cs`), grouped Combat, Cargo, Abilities, Ability feedback, Match, Death Mark, Music. An empty slot is a legal silent no-op. Check this file for current coverage; ability clips vary per ability.
- AudioMixer groups to maintain: Master > Music; SFX > Combat; SFX > UI; SFX > Ability.

## SFX brief fields
- Clip category (a registry group), trigger event (e.g. `ChickenCombat.OnHit`, `ChickenCargo.OnDeposit`), volume range, pitch variation range, spatial blend (3D in-world, 2D UI), 2-sentence description of the target sound.

## Music direction
- Up-tempo, chaotic farmyard energy. Loops cleanly. Intensity can layer; consider a stinger on match end.
