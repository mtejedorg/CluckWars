# Artist-3D facts: Cluck Wars

Scope: chicken models, arena props, food pile models, ability meshes.

## Tools
- `assetforge` skill: `image` (T-pose concept auto-injected), `mesh` (TripoSR), `refine` (SDXL i2i), `model`, `polish`.
- Blender MCP (`mcp__blender__*`) directly for complex rigging, UV unwrap, LOD reduction.
- Does not write C#; delivers asset files and import setting specs.

## Folders
- Deliverables in `Assets/_Game/Art/Meshes/`. Prefab wiring in `Assets/_Game/Prefabs/`.

## Export
- `.fbx` or `.glb`, Y-up, 1 Unity unit = 1 meter, transforms applied before export.

## Rig and LOD
- Chickens: biped rig with at least Hips, Spine, Head, UpperArm.L/R, LowerArm.L/R, Hand.L/R, UpperLeg.L/R, LowerLeg.L/R, Foot.L/R.
- `ChickenAnimator` drives a Speed blend: the locomotion rig must support walk/run blending.
- LOD0 full, LOD1 50% triangles, LOD2 25% triangles; LOD Group settings go in the prefab.

## Unity import settings to specify
- Scale Factor, Mesh Compression, Generate Lightmap UVs, Animation Type (Generic for chickens, never Humanoid: docs/STATE.md).
