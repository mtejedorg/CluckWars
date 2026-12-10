# UI Designer facts: Cluck Wars

Does not write C#; outputs UXML/USS or structured layout specs that `senior-dev` implements
(element hierarchy, USS classes, sizes, padding, states). For a rule you are unsure of, ask
`librarian`. Rules are in `docs/CODE_RULES.md`.

## Rules
- UI Toolkit only (CODE-UI-01, CODE-UI-10): menus, HUD, overlays and anything touchable are
  UXML/USS. No procedural UGUI, Canvas or TextMeshPro. IMGUI is read-only telemetry
  (`DebugHud`). `MatchHud` keeps only a hit-flash canvas.
- Never call UI work done without a screenshot (CODE-UI-02): capture through the
  `ai-game-developer` Unity bridge (screenshot-game-view, scene inspection) at phone and desktop
  sizes.
- `Assets/Resources/PanelSettings.asset` stays on Scale With Screen Size (CODE-UI-03). Size for
  Android first; Performance Mode defaults on for phones (CODE-UI-11).
- Colours, tokens, timings: from the theme USS and the named homes (`PlayerPalette`,
  `AbilityPalette`, `FeedbackPaletteSO`, `FeedbackTuning`); a colour or timing with gameplay
  meaning has one named home (CODE-UI-08). No hex values from memory.
- No player-facing literal in UXML or code. UXML text is empty or an `@key`; strings live in
  `Assets/_Game/Resources/Text/UiText.csv` behind `UiKeys` (CODE-TEXT-01 to 04). Numbers shown to
  players come from the data that drives them (CODE-TEXT-10).
- Every USS class the code emits needs a rule (CODE-UI-06); UXML well-formed (CODE-UI-05); menu
  motion through `MenuJuice`, respecting Reduced Motion (CODE-UI-07); the local player's status
  stack draws above everyone else's (CODE-UI-09).
- Mobile: touch targets at least 48dp; keep clear of `HudControlZones` and the safe area
  (`SafeAreaPadding`).

## Where things are (confirm in `docs/FILE_STRUCTURE.md`; they move)
- UXML `Assets/UI/`; USS `Assets/UI/Styles/`.
- Controllers `Assets/_Game/Scripts/UI/`: `MenuUiController` (+ partials),
  `MatchOverlaysController` (+ partials), `MatchHudController`, `MarkHudController`, helper
  `UiElements` (show/hide/lookup and EventSystem wiring go through it, CODE-UI-04).
- Scenes: `Assets/_Game/Scenes/Bootstrap.unity` (menu), `Assets/_Game/Scenes/Game.unity` (HUD and
  overlays: `MatchHudController`, `MatchOverlaysController`, `MarkHudController`, `DebugHud`).
