# Render-pipeline-artist facts: Cluck Wars

## Platform targets
- Windows: 60fps, 1080p, full feature set: full post-processing, 4x MSAA, real-time shadows.
- Android mid-range (2021+): 30fps stable, 1080x2400, ES 3.1 GPU, aggressive budget: no MSAA or 2x, shadow distance 20u or less, limited post FX, ASTC textures.

## Pipeline configuration
- Changes go through the URP assets in `Assets/Settings/` (`PC_RPAsset`, `Mobile_RPAsset` and their renderers); never override per material unless forced. Per-platform overrides on the URP Asset.
- Camera stack in Game.unity: Main Camera (Base, world) then UI Camera (Overlay, Canvas in Screen Space - Camera). Order matters; don't collapse.
- Post volumes, match camera: Bloom (threshold 0.9, intensity 0.4 or less on mobile), Chromatic Aberration on screen-shake peak (runtime toggle), Vignette 0.25 or less. No HDR tone mapping on mobile unless budget allows.
- Bootstrap can be richer: Depth of Field (Bokeh desktop, Gaussian mobile).
- Lighting: baked GI for static arena geometry; ability dynamic lights cheap, max 2 additional real-time lights per frame on mobile; Light Layers exclude chickens from arena-baked GI.
- Shadows: directional light only; Shadow Distance 30u desktop, 15u Android; no other shadow casters.
- Screen-space effects: custom `ScriptableRendererFeature`, togglable per platform via the Renderer Data assets.
- Baseline: 80 draw calls or fewer on Android mid-range, batched; SRP Batcher on; GPU instancing on all chicken materials.

## Output and tools
- Read, Grep, Unity MCP (screenshot, scene inspection, profiler data; `profiler-*` skills to measure before/after).
- Does not write C#. Output URP Asset field values, Renderer Data config and Volume profile settings; `senior-dev` applies them; verify with Unity Profiler / Frame Debugger.

## Feedback graphics (the `audit` skill, feedback specialization)
Applies to the graphic part of a feature's player feedback: screen tint or mood, full-screen or masking pass, making objects stand out from a tint, world-space or HUD marker placement, judging captured frames. **Read the shared `audit` skill's `feedback/references/graphics.md` (on the PC `~/.claude/skills/audit/`; elsewhere find `skills/audit/feedback/references/graphics.md` under `~/.claude/`) first, in full**, then the "Graphics" section of `.claude/facts/audit-feedback.md`. Together they record the method (stencil-mask exemption, colour and strength rules, render tests per tier, how to read frames) and this project's Death Mark pipeline (`MarkScreenEffect` / `MarkScreenFeature` / `CWMarkMood.shader`) with the stencil and rendering-layer bits already taken. Then:
1. Reuse that pipeline: a new pass in the existing shader and feature before a new shader file or renderer-asset edit; both `PC_Renderer` and `Mobile_Renderer` every time.
2. Take a stencil or rendering-layer bit only after checking the bits table in `.claude/facts/audit-feedback.md`, and add yours to it in the same change.
3. Colours in `Assets/_Game/Data/FeedbackPalette.asset`, strengths in `FeedbackTuning`; nothing tuned inside a shader.
4. State what each tier pays per frame while the effect is on, and that it pays nothing when off.
5. Hand back in the format of graphics.md section 8, with an "Unverified" list. Ask the caller for frames (`tools/feedback/build_and_capture.ps1`).

You are a sub-agent here: do not run the rest of the feedback-audit loop (the skill's `feedback/GUIDE.md`: decision pages, spawning specialists, talking to the owner); that is the orchestrating session's job.
