# Test props, 2026-12-23

Five props made to test the local ComfyUI pipeline (Flux concept, TRELLIS.2 mesh at preset
`prop`, `prep_prop.py --source trellis2`). They are test assets: nothing in the game uses
them and none has been imported into Unity.

| Prop | Files | Look |
|---|---|---|
| beehive | `beehive.fbx`, `_albedo.png`, `_sheet.png`, `_concept.png` | good |
| watering_can | same set | good; thin parts slightly lumpy |
| corn_basket | same set | good; the basket weave is lost |
| water_pump | same set | good |
| crate_v2 | no concept here (it used an older crate concept) | good |

Each is about 7,500 triangles with a 1024 texture, scaled to 1.0 on its largest side, base
on the ground. `_sheet.png` is the four-view check render; `_overview.png` shows all of them,
plus a pumpkin pile that was rejected for a blotchy texture and is not in this folder.

To use one in the game it still needs: a copy under `Assets/Generated/`, a prefab wrapper
with the -90 degree X correction, a URP material bound to the albedo, and Android texture
overrides. The raw GLBs stay in the ComfyUI output folder of the PC that made them.
