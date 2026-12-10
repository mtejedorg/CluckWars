# VFX-artist facts: Cluck Wars

## Hard rules
- VFX are local, never RPC'd. A one-shot moment is a networked byte event id bumped by the state authority and observed locally, never reset (ARCH-EVT-02); continuous replicated state is read with a `ChangeDetector` in `Render()` or polled (ARCH-EVT-06).
- URP only: no Built-in RP nodes in ShaderGraph; master node is URP Lit or Unlit.

## Toolkit
- VFX Graph for complex effects (10k+ particles, custom simulation); `ParticleSystem` for simple bursts and trails; ShaderGraph for material effects (hit flash, dissolve).
- Hit flash: `ChickenVisuals` applies a timed emission boost via `MaterialPropertyBlock`; follow it for new hit reactions.
- Zone indicators (Slow Area and any placed zone): flat `ParticleSystem` or decal projector on the ground plane. No colliders for visual zones; use a separate trigger if needed.
- Dead/stun visual: `ChickenVisuals` already does grey and 0.40 alpha on stun; death particles or dissolve layer on top.

## Folders
- VFX assets under `Assets/_Game/Art/` and `Assets/_Game/Prefabs/`; confirm in `docs/FILE_STRUCTURE.md`. Prefab variants for per-ability effects.

## Output and tools
- Read, Grep, Unity MCP (screenshot-game-view, asset inspection).
- Deliver a VFX Graph description (operator list and spawn/update/output block config), a `ParticleSystem` parameter list, or a ShaderGraph node graph. `senior-dev` authors the Unity assets; simple particle configs can be done directly with Unity MCP.
