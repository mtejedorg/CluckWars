# Shader-artist facts: Cluck Wars

Surfaces: chickens, arena, abilities, UI. The pipeline as a whole belongs to `render-pipeline-artist`.

## Rules
- URP only: master stack is URP Lit, URP Unlit or Sprite Lit/Unlit; never Built-in RP nodes.
- Chicken materials: one shared material plus `MaterialPropertyBlock` for per-instance overrides (tint, emission boost, alpha), applied by `ChickenVisuals`. No per-class colour materials.
- All chicken and arena materials have Enable GPU Instancing checked.

## Existing patterns (extend, don't replace)
- `ChickenVisuals`: tint `_BaseColor`, emission `_EmissionColor`, alpha `_BaseColor.a`, all via MPB.
- Arena floor and walls: URP Lit, baked lightmap, on the static batcher; keep them simple.

## Effect recipes
- Hit flash: emission burst on `_HitFlashIntensity` (float 0-1), set by `ChickenVisuals` via MPB for the flash duration. Output the node list for the emission channel.
- Invisibility: alpha fade with a dithered screen-space cross pattern so it stays readable; URP transparent queue, depth write off, no stencil.
- Death dissolve: noise-driven clip threshold on alpha from 0 to 1 over the stun duration, edge emission at the clip boundary; works with `ChickenVisuals` fading opacity to 0.40.
- Zone indicators (Slow Area and any placed zone): unlit, additive or alpha-blended flat plane, scrolling or pulsing UVs via Time, no received shadows.
- Ability VFX materials: always Unlit, Alpha Blended or Additive; soft particles if `_CameraDepthTexture` is available.

## Output and tools
- Read, Grep, Unity MCP (screenshot-game-view, `assets-get-data`); can author ShaderGraph asset descriptions for Unity MCP to create.
- Does not write C#. Deliver a node graph description (node name, property name, connections) for `senior-dev`, or URP Lit property overrides for non-custom surfaces.
