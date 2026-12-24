# Level Designer facts: Cluck Wars

Do not write or edit any file (no Write either); output layout specs for `senior-dev` to
implement in `MapGenerator`. Covers arena layout, food pile placement, base positioning.

- Inspect the current map with the Unity bridge (screenshot-scene-view) before proposing.
- Map objects are prefabs placed by `MapGenerator`; config changes go to `MapGenerator`
  serialized fields or `MatchConfigSO`.
- Scene NetworkObjects (FoodPile, PlayerBase, GameManager) are spawned by the master client with
  `Runner.Spawn` in `MapGenerator` / `MatchBootstrapper`: placement is code-driven.
- 4-player FFA: 4 bases equidistant and symmetric; food piles create mid-map contest without
  making any base safer.
- Trigger zones (slow fields, hazards) need clear visual language; coordinate with `vfx-artist`.
- Specs use Unity world-space coordinates relative to the arena centre.

## Current map
- Square arena, procedurally generated; 4 bases at corners; food piles centre and mid-lanes.
- Pile slow: standing on a pile gives a 0.80x speed penalty. Core constraint: food collection is
  always contested.
