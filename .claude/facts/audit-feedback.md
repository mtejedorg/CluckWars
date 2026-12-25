# Feedback audit facts: Cluck Wars

Read by the `audit` skill's feedback specialization (`<audit>/feedback/GUIDE.md`). Created and
checked by the `setup` skill. Every `## ` section below is required; write `none` where a section
does not apply yet. The method was built on Hunt (Death Mark), 2026-11-17/18: 15 decisions, 20
code commits, tests 3703 to 3850, seven builds (branch `balance`).

## Stack
Unity 6000.3 LTS, URP, UI Toolkit (UXML/USS only; consult the `unity:ui-uitk` plugin skill), Photon Fusion 2 Shared Mode.

## Capture
- Command: `powershell -File "tools/feedback/build_and_capture.ps1" -Tag <id> -Perk <Subclass> -Driver '-cw_markshots -cw_touchhud'` (dev-tools build plus one solo session, phone-style HUD, a screenshot the first time each state appears, a state log line per change). 6 to 9 minutes with a build: run it in the background. It replaces `Builds/Windows` and cannot overlap a test run or another build.
- Each side: `-Perk` for the acting side; for the side acted on, `-NoBuild` on the same build with `-BotPerks 'Assassin_Spoiler,Assassin_Spoiler,Assassin_Spoiler'` and the player's own `-Perk`.
- Adding a shot: the capture driver `Assets/_Game/Scripts/Diagnostics/AutoTestDriver.*.cs`; the state line is `AutoTest ... state ...`. The scenario verdict must be PASS with `UI=0`.
- Frame sheets: `<audit>/feedback/scripts/frame_sheet.py`.

## Gate
- Tests: `powershell -File "tools/feedback/batch_tests.ps1" -Tag <id> -MinTotal <baseline>` (full EditMode suite in batch mode; checks the log for compile errors before the XML; prints totals and VERDICT; `-Filter <TestClass>` to iterate, never the gate). Exit codes: 0 green, 1 red, 2 could not run.
- Known flake: `RealRender_DimColdRed_DoWhatTheRulesSay("PC")` can fail once in a full run from leaked render state (BL-127). Re-run once and report both.
- Editor open: both scripts refuse to start while a Unity process is open.

## Where feedback lives
- Presentation model and observers: the feature's model (for Hunt `HuntRules`, `MarkFeedback`), HUD controllers, world markers (`MarkerPlacement`, pattern P20 in `docs/CODE_RULES.md`). Visibility tests to reuse: `HiddenVisibilityRules.IsHiddenFor`, `ControlStateVFX.IsFadedOpacity`, the removed flag. Reduced motion: `PlayerPreferences.ReducedMotionEnabled`.
- Tuning constants: `FeedbackTuning`. Colours: `FeedbackPaletteSO` (`Assets/_Game/Data/FeedbackPalette.asset`, ruling D3a, restated by Maestro on 2026-11-18), read through `FeedbackTuning` from `FeedbackPalette.Current`. Words: `UiText.csv`.
- The rule for feedback: ARCH-EVT-01 (HUD, markers, screen effect, pops and haptics only read the model's outputs; no `[Networked]` field, RPC or gameplay value for presentation). Brief rule: CODE-PROC-08 (and CODE-PROC-07, prompt-master). Logging: `ILogService` only.
- Design docs: `docs/superpowers/specs/YYYY-MM-DD-<feature>-design.md`; the plan goes on the feature's backlog item (`backlog_plan`). State doc: `docs/STATE.md`. Keep in sync: `docs/GDD.md`, the compendium `docs/site/index.html` (republish it).
- The `librarian` is the only editor of `docs/FILE_STRUCTURE.md` and the rules docs (ruling D13).
- Decisions: memory note `<feature>-decisions-<date>`; MemPalace wing `cluckwars`, room `decisions`.

## Files that are not yours
`ProjectSettings/*.asset`, `Assets/_Game/Resources/BuildInfo.json`, `.obsidian/`, and any file another session has dirty.

## Graphics
- Render tiers: PC renderer `PC_Renderer` (Forward+, MSAA 4, render scale 1, post-processing with bloom). Mobile `Mobile_Renderer` (Forward, MSAA 2, render scale 0.8, post-processing off). Every feature goes on both.
- Screen-effect pipeline already built: `MarkFeedback.Update` -> `MarkScreenEffect` (static weights; uniforms from the pure `MarkScreenEffect.Uniforms`) -> `MarkScreenFeature` (ScriptableRendererFeature, `RenderPassEvent.BeforeRenderingPostProcessing`, base game cameras only; borrows the logger through its `Log` sink) -> `CWMarkMood.shader` (pass 0 Overlay, pass 1 Graded, pass 2 Exempt mask). Off below `MarkMoodOffEpsilon`. Render tests: `MarkScreenEffectTests.RealRender_...`.
- Exemption (K13, `0702f907`): `ChickenVisuals.SetTintExempt` sets the rendering-layer bit; the override pass writes stencil bit 7.
- Placement fix by layout instead of translate: `240a6035` (`UiLayoutProbe` removes an element's own translate and scale). Anchor hysteresis: `HuntRules.AnchorFor`, 0.4 m. Panel is 2133x960 for a 1200x540 window (frames are x 0.5625 of panel pixels). A badge riding an arrow is 0.67 of the disc and leaves 22 px of arrowhead.
- Bits in use:

| Kind | Bit | Owner |
|---|---|---|
| Stencil | 0 | `FenceFadeLit.shader` |
| Stencil | 2-3 | URP cross-fade LOD; 3 also `MoundStencilMark.shader`, `RingGhost.shader` |
| Stencil | 4-6 | URP deferred lighting |
| Stencil | 7 | Death Mark tint exemption (`FeedbackTuning.MarkExemptStencilValue`) |
| Rendering layer | 0 | every renderer (prefab check `Phase8ChunkD18Tests`) |
| Rendering layer | 8 | Death Mark tint exemption (`FeedbackTuning.MarkExemptRenderingLayer`) |

- The `render-pipeline-artist` facts send that agent to `<audit>/feedback/references/graphics.md` and to this section.

## Project pitfalls
- The Hunt's wrong "today" sentences: the hex dimmed (it was the joystick's alpha), the marker without a paw (it had one), the arrow turning red when blocked (it keeps the target's colour), SAFE in cream (it is grey; H12 was answered on that false premise).
- `tools/docs/file_structure.py --write` counts a build's `Assets/_Game/Resources/BuildInfo.json`: do not run `--write` while that file exists.
- The two strongest Hunt rules came after frames: "the mark rides the arrow", "hunter and hunted distinguishable from the tint".
- Model use in this loop is Maestro's ruling of 2026-11-18 (delegate to Sonnet; Fable for orchestration and reworks).
