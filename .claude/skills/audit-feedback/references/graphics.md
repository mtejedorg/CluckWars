# Graphic feedback: screen tints, render passes, markers, placement

For anyone designing, briefing or building the graphic part of a feature's feedback. The `render-pipeline-artist` agent is bound to this file. Everything here was learned on the Hunt (Death Mark) work of 2026-11-17/18; the commits named are on branch `balance`.

Contents: 1 principles · 2 the screen-effect pipeline · 3 exempting objects from a tint · 4 world markers and HUD placement · 5 colour and strength · 6 tests · 7 reading frames · 8 the hand-back · 9 what only a device shows

## 1. Principles

- **One colour, one meaning, on every cue.** If "blocked" is red on the ground brackets it is the same red on the metres pill and the screen edge. Take a state's colour from the rule that already produces it (`HuntRules.BracketColour`) so two cues cannot drift apart. Where a cue deliberately keeps another colour (the arrow keeps the target's player colour, because that colour says *who*), write the exception down: an undocumented one was found in a frame and became a decision.
- **Add the state to the cue the player is already following.** Maestro: "It is confusing that positions are tracked with arrows and then when mark is on the marker changes." Do not swap a tracking cue for a different-looking one when a state starts; decorate the existing one (the mark rides the target's arrow).
- **The player who acts keeps the view.** A whole-screen mood (darkness, desaturation) is right for the player something is done *to*; the player who must chase or aim gets an **edge-only** tint with the centre untouched and nothing washed out.
- **Never leak.** Graphic feedback must not show anything the player could not already see. Anything that singles out a bird applies only to a fully visible one (`HiddenVisibilityRules.IsHiddenFor`, `ControlStateVFX.IsFadedOpacity`, the removed flag); never invent a new opacity threshold.
- **Bystanders get nothing** unless the design says so. Check the third role in every rule table.
- **No motion that carries meaning alone.** A pulse or flash needs a static equivalent under Reduced Motion (`PlayerPreferences.ReducedMotionEnabled`). The simplest correct choice is often no pulse at all.
- **Colours are data.** A new feedback colour is a field of `FeedbackPaletteSO` (`Assets/_Game/Data/FeedbackPalette.asset`, ruling D3a, restated by Maestro on 2026-11-18), exposed to code as a `FeedbackTuning` property reading `FeedbackPalette.Current`. Strengths, radii, fade times are `FeedbackTuning` constants. Nothing is tuned inside a shader or a rule.

## 2. The screen-effect pipeline

The pattern to copy for any full-screen feedback:

```
presentation model (pure)  ->  MarkFeedback.Update  ->  MarkScreenEffect (static weights, no scene object)
                                                              |
                 MarkScreenFeature (ScriptableRendererFeature on PC_Renderer AND Mobile_Renderer)
                                                              |
                 CWMarkMood.shader   pass 0 Overlay  (blend only, no colour read)
                                     pass 1 Graded   (reads a copy of the scene: desaturation)
                                     pass 2 Exempt mask (stencil only)
```

- **Model first.** The weights (edge darkness, glow alpha, glow colour) are outputs of the presentation model, faded there with the same `Approach` helper as everything else, scaled by the end fade, and part of `IsClean`. The screen effect class only holds the caller's already-faded numbers; it is NaN-safe and cleared on scene unload.
- **Where it draws.** `RenderPassEvent.BeforeRenderingPostProcessing`, base game cameras only, so the whole world is tinted and every HUD layer (UI overlay camera, UI Toolkit panels) stays on top and untinted. PC post-processing (bloom) then applies on top: check a bright edge colour for bloom in a PC frame.
- **Cost rules.** All weights under `MarkMoodOffEpsilon`: nothing is enqueued. A tint that only adds colour or darkness uses the **Overlay** pass: one blended full-screen triangle, no copy, no intermediate texture, and it can merge into the native render pass on tile GPUs. Only an effect that must read the scene (desaturation) pays for the **Graded** pass (copy + blit). An edge tint for the acting player must never select Graded; pin that in a test.
- **Both tiers, always.** PC: Forward+, MSAA 4, render scale 1. Mobile: Forward, MSAA 2, render scale 0.8, post-processing off. A feature added to one renderer asset and not the other is a bug the PC frames will never show.
- **Prefer a new pass in the existing shader to a new shader file.** The shader is serialised on the feature inside both renderer assets, which is what keeps it in a player build. A new shader file needs a `.meta`, a serialised reference and a renderer-asset edit, none of which can be done safely with the Editor closed. Do not rename existing passes or properties: tests and both renderer assets refer to them by name and index.
- **The shader holds no numbers.** Uniforms are computed by a pure function (`MarkScreenEffect.Uniforms`) that the EditMode tests mirror; the shader's "tint slot" is a generic colour + alpha, which is why the hunter's edge needed no shader maths change.
- A renderer feature is an asset and cannot self-inject: it borrows the project logger once and reports each problem once (see the `Log` sink in `MarkScreenFeature`).

## 3. Exempting objects from a tint (making two birds stand out)

Built as K13 (`0702f907`). Use a **stencil mask**, not a second draw:

1. The objects to exempt get a **rendering-layer bit** on their body renderers at runtime (`ChickenVisuals.SetTintExempt`): no material is touched, and the feature can filter a `RendererList` by that bit. Keep bit 0 on; switching off removes only your bit.
2. Before the tint, the feature draws that renderer list with an override material pass that writes **only a stencil bit** (`ColorMask 0`, `ZWrite Off`, `ZTest LEqual` with a small depth offset, `Stencil Replace` with a `WriteMask` of that bit), via `DrawingSettings.overrideMaterial` + `overrideMaterialPassIndex`. Depth-tested, so parts hidden behind a fence are not cut out.
3. Both tint passes test `Comp NotEqual` with a `ReadMask` of that bit. The Overlay pass binds the camera depth-stencil read-only; a blit-based pass binds no depth-stencil, so it becomes a raster pass (copy as input, target as colour attachment, depth-stencil attached) **only while something is exempt**.
4. With nothing exempt the feature must do exactly what it did before. Test that render against the old one.

Why not draw the birds again after the tint: a redraw paints the bird over particles, rings and other transparent effects that were in front of it. The mask leaves those pixels exactly as rendered.

**Bits in use (check and extend this list before taking one):**

| Kind | Bit | Owner |
|---|---|---|
| Stencil | 0 | `FenceFadeLit.shader` |
| Stencil | 2-3 | URP cross-fade LOD; 3 also `MoundStencilMark.shader`, `RingGhost.shader` |
| Stencil | 4-6 | URP deferred lighting |
| Stencil | 7 | Death Mark tint exemption (`FeedbackTuning.MarkExemptStencilValue`) |
| Rendering layer | 0 | every renderer (prefab check `Phase8ChunkD18Tests`) |
| Rendering layer | 8 | Death Mark tint exemption (`FeedbackTuning.MarkExemptRenderingLayer`) |

Light layers and decal layers are off in both RP assets, so rendering-layer bits are free. A test pins that the two exemption bits are free elsewhere; extend it when you take another.

The rule for *who* is exempt is pure and lives beside the other feature rules (`HuntRules.TintExemptFor`): per role, only while the tint is drawn (including its end fade), only fully visible birds. The scene-level observer applies it each frame and clears it on scene unload and despawn.

## 4. World markers and HUD placement

- **Geometry is a pure function, tested without a panel** (pattern P20 in `docs/CODE_RULES.md`): `MarkerPlacement` takes panel pixels and returns a centre. Tests sweep it over the panel edges, all arrow directions and every text the rules can produce. Sizes used by the fit are the same constants the stylesheet uses; a test ties them.
- **Guarantees, in this order:** on the cue it belongs to (the arrow's body, the target's head) → off the local player's own bird and "You" plate → whole on the panel → its satellite (the metres pill) also whole on the panel. Each was a separate fix round found in a frame.
- **Position with layout (`top` / `left`), not with `translate` or `scale`.** The layout probe (`UiLayoutProbe`) removes an element's own translate and scale before judging it, because those are meant for short-lived juice. A pill placed by translate was reported 30 px away from where it was drawn (fix `240a6035`). Translate and scale are for pops and bumps only.
- **Anchors and flicker.** When a marker has more than one home (over the head inside the circle, on the arrow outside, an edge fallback when the arrow cannot be drawn), make the choice a pure rule with hysteresis (`HuntRules.AnchorFor`, 0.4 m) and guarantee exactly one home per frame. Always keep a fallback so a state is never left with no sign (a hidden target loses its arrow: the arrow is forced for a marked target).
- **Sizes.** The panel is 2133x960 for a 1200x540 window; the probe and the placement work in panel pixels, frames are in screen pixels (x 0.5625). The probe measures text at the parent's scale: a scaled wrapper element keeps child text honest.
- **Readability floor.** A count the player must read while steering is in the disc's centre and large; secondary marks (the paw, a blocker badge) are corner badges. A badge that rides another cue is smaller than the full disc (0.67) and must leave that cue's direction readable (22 px of arrowhead beyond the badge).
- UI is UXML/USS only; consult the `unity:ui-uitk` plugin skill for UI Toolkit specifics.

## 5. Colour and strength, from frames

- Tune on real frames, at the game's ground colours. A red at 0.30 alpha over a dark edge on green grass read as **brown corners**; 0.55 reads as red. Yellow reads from 0.40. A dark "something is running" edge is deliberately quiet (0.40 at the corners) because it is on screen for seconds while the player steers.
- A radial edge tint is weakest where the player looks for it: at the middle of an edge the ramp gives under half the corner alpha. Judge strength at the edge midpoints, not the corners.
- A still exaggerates a tint that in play sits in side vision. Say so when asking Maestro about strength, and give him the build as well as the stills.
- A state that lasts one second needs fades of about 0.1 s; a colour cross-fade must snap when the glow starts from zero, or a new event starts in the previous event's colour (there is a test for that).
- Words over the world: check the colour against dark ground while it fades. Use the palette's existing "nothing happened" colours for failure words; read the asset to learn what they are before describing them (SAFE is the neutral grey, not cream).

## 6. Tests that earn their place

- **Rule tables** for every pure rule (state → tint, role → who is exempt, anchor choice), including the roles and states that must produce nothing.
- **Uniform tests** that mirror the shader from the pure function: centre alpha, edge alpha, colour passed through, which pass is selected.
- **A real render per tier**, following `MarkScreenEffectTests.RealRender_...`: render with and without the effect through the actual renderer asset and compare pixels. Assert relationships, not absolute colours: a corner moved toward the tint colour, the centre stayed within the frame-noise tolerance of the untinted render, an exempt object equals the untinted render while an unmarked one equals the tinted render. Use a colour-difference measure: luminance does not drop under a yellow glow.
- Expected numbers come from `FeedbackTuning`, the palette and the rules, never a copied literal. Each test must fail if its rule is reverted.
- Known flake: `RealRender_DimColdRed_DoWhatTheRulesSay("PC")` can fail once in a full run from leaked render state (BL-127). Re-run once and report both results.
- The gate is `scripts/batch_tests.ps1` (full suite, Editor closed). A compile error makes the runner pass on stale assemblies; the script checks the log first.
- Render tests use flat cubes. They prove the pass and the stencil logic; they do not prove real skinned birds, real materials' shader tags, or a phone GPU. Only frames and a device do.

## 7. Reading frames

Capture with `scripts/build_and_capture.ps1` and open the shots. For each state of the feature, on each side:

- Is the state readable **without the HUD**: would the tint or marker alone tell it?
- Do all cues agree on colour? Look at the arrow, the brackets, the button, the pill and the edge in the same frame.
- Is the centre of the acting player's screen untouched? Is the local bird ever covered by its own feedback?
- Is every text inside its container and inside the panel? The scenario verdict must be PASS with `UI=0`; one offender in 120 scans is still a finding to explain.
- Is anything stacked on anything (two pops over one bird, a badge over a nameplate)?
- Does the state line in the log (`AutoTest ... state ...`) say what the frame shows (anchor, blocker, tint, exempt count)? Add fields to that line for every new output: it is the evidence when a frame is ambiguous.
- If a state has no shot, add one to the driver, conditioned on the model's own output reaching its full value (`mark-live-blocked` was added because the red state was never photographed).

## 8. The hand-back from a graphics agent

Report, in this order: the technique shipped and why (and the fallback not taken); the bits, constants and palette fields added and what they were checked against; what each tier pays per frame while the effect is on, and that it pays nothing when off; files with `file:line` of each new member; the result-file totals; deviations; and an **Unverified** list that names what only a player build or a device can show. Do not edit docs: the caller does.

## 9. What only a device shows

Stencil availability in the depth format actually used on the phone, MSAA resolve of a masked tint, native render-pass merging, frame time, haptics, how a tint reads on a small bright screen outdoors. File these in the backlog with what to look for; never report them as verified from PC frames.
