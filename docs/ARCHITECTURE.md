# Architecture

System map for Cluck Wars. Complements `TDD.md` (higher-level design rationale)
with the concrete current shape of the code.

The rules live elsewhere, one home per rule (`docs/ARCHITECTURE_RULES.md` `ARCH-…`,
`docs/CODE_RULES.md` `CODE-…`); where this file disagrees with them, they win. Where a
file or an assembly lives: `docs/FILE_STRUCTURE.md`. This file describes how the parts fit
together, not the rules; sections below point at the rule IDs instead of restating them.

---

## Scenes

```
Bootstrap.unity  ──► Game.unity
└─ menu / mode select       └─ map + chickens + match
```

- **Bootstrap.unity**: `MenuUiController` (`Scripts/UI`) drives the menu, built from UXML/USS under `Assets/UI` (no procedural UGUI, `CODE-UI-…`). No `SceneContext`; relies on self-injection from `ProjectContext`. The player picks a kit and Solo / Host / Join.
- **Game.unity**: hosts `MatchBootstrapper`, `MapGenerator`, the HUD controllers (`MatchHudController`, `TouchControlsController`, `DebugHud`) and a `SceneContext` carrying `GameInstaller` (binds `INetworkService` and `IArenaReadiness`).

---

## Dependency Injection (Zenject)

Two container scopes:

### `ProjectInstaller` (app-wide)
Lives on `Assets/_Game/Resources/ProjectContext.prefab`. Survives scene loads. Source of truth: `Scripts/Installers/ProjectInstaller.cs`.

```
ILogService              UnityLogService(_logMinLevel)       ← bound first
IUGSService              UGSService (NullUGSService when UGS_DISABLED is defined)
IAudioService            UnityAudioService(transform, log, AudioRegistrySO)   ← lives under ProjectContext, survives scene loads
IInputProvider           CompositeInputProvider(Keyboard + Touch + Gamepad; + AutoPlay in a dev-tools build)
IHapticsService          HapticsService (real vibrator on Android only)
ISessionSelectionService SessionSelectionService             ← carries class/mode/sessionName across scenes
ChickenClassRegistrySO   FromInstance(serialized)            ← per-class stats + tint
AudioRegistrySO          FromInstance OR empty runtime SO    ← clips; missing ones are synthesised
PrefabRegistrySO         FromInstance OR empty runtime SO    ← Chicken/Doppelganger/FoodPile/PlayerBase/GameManager prefabs
ColorSchemeSO            FromInstance OR empty runtime SO    ← HUD palette + food states + cooldown dim
AbilityRegistrySO        FromInstance                        ← every ability and passive (ARCH-DATA-01)
MatchConfigSO            FromInstance(serialized)            ← project-wide: the menu lobby and the match read the same asset
BalanceBook              FromInstance                        ← live-ops delta over the shipped SOs (ARCH-DATA-14)
```

Also bound there: `UiAudioSO`, `FencePerformanceMeshesSO`, the balance sources and, in a dev-tools build, the diagnostics probes.

### `GameInstaller` (scene-scope, Game.unity)
Lives on the `SceneContext` GameObject. Its first line registers the scene container with `SelfInject` (ARCH-DI-06).

```
INetworkService FusionNetworkService.FromNewComponentOnNewGameObject().NonLazy()
IArenaReadiness ArenaReadinessDriver.FromNewComponentOnNewGameObject().NonLazy()   ← local arena readiness + warm-up (presentation only)
```

`MatchConfigSO` is not bound here any more: it moved to `ProjectInstaller`. Where a service may be bound: ARCH-DI-02.

### Self-injection

`Bootstrap.unity` has no `SceneContext`, and Fusion spawns `NetworkBehaviour`s outside Zenject's normal injection path. Both paths call the one line `SelfInject.Ensure(this, _log != null);` in `Awake` / `Spawned` (`Scripts/Injection/SelfInject.cs`). It injects from the scene container when one is registered, otherwise from `ProjectContext`, and logs once instead of throwing. The rules (the one allowed form, no `HasInstance` gate, no guard on a container-built object): ARCH-DI-03, ARCH-DI-05.

---

## Networking model (Fusion 2 Shared Mode)

```
                  Photon Cloud (matchmaking + relay)
                  ▲                                ▲
                  │                                │
            ┌─────┴─────┐                    ┌─────┴─────┐
            │  Peer A   │ ◄── snapshots ───► │  Peer B   │
            │ (master)  │                    │  (joiner) │
            │ StateAuth │                    │ StateAuth │
            │ over A's  │                    │ over B's  │
            │ chicken + │                    │ chicken   │
            │ all scene │                    │           │
            │ NetObjs   │                    │           │
            └───────────┘                    └───────────┘
```

- **Each chicken**'s StateAuthority = the player who owns it. They run movement/combat/cargo/abilities.
- **Scene NetworkObjects** (FoodPile, PlayerBase, GameManager) — master client owns. Spawned by master via `Runner.Spawn` (`MapGenerator`, `MatchBootstrapper`).
- **Cross-authority writes** go via RPC. Pattern: `[Rpc(RpcSources.All, RpcTargets.StateAuthority)]`. Examples: `FoodPile.RPC_Drain`, `PlayerBase.RPC_AddFood`, `ChickenCargo.RPC_DrainStolen`, `ChickenController.RPC_ApplyStun`. Food crosses authorities by request and settlement (`FoodTransferRules`, ARCH-NET rules); the rules for authority gates, RPC validation and who may write what are in `ARCH-NET-…`.
- **Prediction** for the local player is automatic in Fusion 2: input feeds the simulation each tick on the owner, server snapshots reconcile silently.
- **Demo is "trust the client"** by design — Shared Mode means each peer is authority over their own state. Real anti-cheat needs Server Mode (Phase 11+). Code is forward-compatible: every state write is gated on `HasStateAuthority`, every cross-write is an RPC, so the shape is identical in Server Mode.

`PhotonAppSettings.AppIdFusion = 259bda28-…` (already wired).

---

## Chicken architecture

The chicken `NetworkObject` carries every chicken-side system as siblings.
Lookups go through `ChickenController` (cached in `Spawned`).

```
ChickenController (NetworkBehaviour)
├── [Networked] Class                  Replicated; spawner sets via onBeforeSpawned
├── [Networked] VisualOpacity          0..1, replicated, drives the Hide ability fade
├── (local) MoveSpeedMultiplier        Ability scalar from the effect stack — read by ChickenMovement
├── (local) MovementLocked             Rooted / shelled — zeros planar input (read from the effect stack)
├── (local) IsDecoy                    Doppelganger flag — gates input on all 3 FUNs
│
├── ChickenStatsSO                     Resolved at Spawned from ChickenClassRegistrySO
├── ChickenMovement                    Pure C# helper; CharacterController.Move
├── ChickenCombat                      [Networked] IsStunned / StunTimer / IsRemoved (no HP: all combat is ability-driven)
├── ChickenCargo                       [Networked] Cargo; collect/deposit/steal (nothing drops on the ground)
├── ChickenHitSteal                    [Networked] HitStealEventId; the Bully's take on a Stun/Shove/Slow that affected a rival
├── EnforcerDebts                      [Networked] per-rival debt arrays + event ids; the Enforcer's debts and fresh hit
├── AbilityController                  [Networked] ActiveMask / ActiveTimer0..3 / Cooldown0..3 / LastCastSlot / ChargingSlot
├── ChickenAnimator                    Local; Speed/AbilityCast/Hit/Stunned animator params
│                                      + procedural lean/bank on the model child
├── ChickenVisuals                     Local; MaterialPropertyBlock tint + alpha
└── ChickenNameplate                   Local; name billboard (further local presentation: ChickenWorldBars, ChickenStatusBadges, ChickenVFX)
```

### Input gating (all three FUNs)

Movement, combat, and ability input all early-return when (rule: ARCH-NET-01, the `HasStateAuthority` gate):

1. `!HasStateAuthority` (proxies don't simulate)
2. `IsDecoy` (Doppelganger decoys don't read the caster's input)
3. `GameManager.Instance == null || !GameManager.IsMatchRunning` (lobby / intro / end / restart)
4. (Combat / Movement only) `_combat.IsStunned`

---

## Match lifecycle

```
WaitingForPlayers ──host clicks Start──► Starting (GET READY, until every peer is settled) ──3-2-1─► Active (playable)
                                                                                                         │
                                                                                                         ▼
                                                                                                       Ended
                                                                                                         │
                                          PLAY AGAIN (RequestPlayAgain): solo ► Starting, shared ► WaitingForPlayers
                                          BACK TO LOBBY leaves the session
```

### Arena reveal gate (the arena is shown only when fully ready)

The Game scene never shows a half-ready arena (Editor async-compile cyan placeholders, first-use shader pops, pop-in of
fence holes / ghost / haze / hedge variants, the camera swinging into place). Everything is local presentation; nothing is networked.

```
scene start ──► ArenaReadinessDriver (IArenaReadiness, ticks from the first frame, in the lobby too)
                 gates: Scene (manager, local chicken, every chicken's model, all bases, all piles)
                        Tier  (render tier applied, fence twins + surround haze swapped once)
                        Warmup (ArenaWarmupSequence: overview with variants forced on -> plain overview -> restore + snap)
                        Camera (MatchCamera.FollowSettled: on the chicken, final yaw, no SmoothDamp travel)
                 IsReady = all gates, or 15 s (ArenaReadinessTracker.MaxSeconds; TimedOut + the pending gates are logged)
                    │
                    ├─► GameManager.TickLocalSettle: settle = LocalWorldUp(chickenUp, arenaReady) -> RPC_ReportSettled
                    │     => the authority's IntroArmGate arms the 3-2-1 only when every peer is ready (cap 18 s = 15 + 0.4 + margin)
                    └─► MatchOverlaysController: #ArenaCover (opaque ink, first child of #IntroOverlay, visible by default in the UXML
                          so frame 1 is covered) ... revealed ONCE per scene load on the networked "3" (state Active/Ended) when ready
                          (ArenaCoverRule). A peer that is not ready when the master's cap arms the intro keeps the cover through the
                          3-2-1 (the digits play over it) and reveals when ready. Never hides the waiting room / match end; later rounds
                          (PLAY AGAIN) keep the GET READY card only.
```

Gameplay never starts before the reveal on a ready peer: `IsMatchRunning` is false through `Starting` and the 3-2-1, the `MatchTimer`
is armed in `StartMatch` at the moment the intro arms, and the intro arms only after every real peer reported settled (which now implies
"arena ready"). The warm-up overrides (`ChickenVisuals.SetWarmupGhost`, `FenceFadeDriver.SetWarmupKeyword`, `ArenaWarmupProxies`,
`MatchCamera.BeginWarmupFraming`) are always released on completion, abort, disable and destroy.

Drivers:

- `GameManager.Spawned`: master sets `WaitingForPlayers` (Solo auto-starts).
- `GameManager.StartMatchNow()`: master-only entry, arms `IntroTimer` + `MatchTimer = duration + intro`.
- `IsMatchRunning` = `State == Active && !IsIntroActive`. The canonical "gameplay allowed" flag.
- Win check (`EvaluateWinCondition`): runs at 4 Hz on master, skips during intro, scans `PlayerBase`s for `FoodTotal >= FoodTargetToWin`.
- `EndOnTimerExpiry`: picks highest-total owned base when `MatchTimer` runs out.
- Round reset (`GameManager`, after `RequestPlayAgain`): master zeros bases, refills piles to `MaxAmount`, RPCs each chicken's `RPC_ResetForNewMatch` (combat + cargo) + `RPC_TeleportTo(corner)`, then runs a fresh intro.

---

## Base ↔ corner ↔ player pairing

Stable, deterministic, agreed by every peer:

```
MapGenerator._corners[i]                              raw (±d, 0, ±d)
MapGenerator._spawnPoints[i] = Lerp(_corners[i], 0, 0.15)   ← where chickens spawn
MapGenerator.SpawnBases:                                    ← spawns base at _spawnPoints[i]
    base.CornerIndex = i  via onBeforeSpawned

MatchBootstrapper.PickSpawnCorner(player):
    preferred = sorted-roster index of player                ← plain join order in a fresh session
    corner    = first ShuffledCorner(preferred + offset)     ← scan forward past corners already
                not stamped on any live chicken                stamped on a HomeCornerIndex
    stamp chicken.HomeCornerIndex = corner  via onBeforeSpawned

GameManager.AssignBasesToPlayers:
    pick base whose CornerIndex == chicken.HomeCornerIndex   ← exact identity, no fallbacks
```

The occupied-corner scan makes rejoins safe: roster slots shift when someone
leaves, but stamped `HomeCornerIndex` values don't — a rejoiner takes the free
corner instead of colliding with a live player. Restart teleports, deposits,
leaderboard rows, and nameplates all key off the same stamped corner.

---

## Procedural map (`MapGenerator`)

- **Local on every peer (`Awake`)**: ground plane primitive + 4 invisible boundary walls (height 5m, thickness 0.5m) + cached spawn points.
- **Master client only (after `INetworkService.OnRunnerReady`)**: spawns 4 `PlayerBase`s at the spawn points (each tagged with `CornerIndex`), 1 center `FoodPile` (larger `Amount`, 1.5× visual scale), N small piles on a jittered ring around the center.
- `_baseCornerDistance < 1` auto-snaps to 12 with a warning — guards against the "all corners collapse to origin" footgun.

---

## Camera

`MatchCamera` (on Main Camera):

- Orthographic, 45° yaw + 30° pitch (canonical iso).
- `_followLocalChicken = true` (default): finds `ChickenController` with `HasInputAuthority`, smooth-damps `_focusPoint` toward chicken position with `_followSmoothTime` (default 0.15s).
- Falls back to `_focusPoint` (map center) when no local chicken — intro, post-despawn, between matches.
- `_orthoSize` (serialized, 5.6 in code) sets the framing; the shipped value is on the `MatchCamera` in `Game.unity`. Bump it for the "full map" view of ART.md §2.
- Adds `FenceFadeDriver` (see-through fence, local presentation only). It feeds `Shader` globals each frame: the local bird's hole, up to 8 other-chicken holes (`_CW_FenceBirds[8]`, Phase 8 D4) and 3 fixed targets for the local player's own pad + 2 home-side piles (`_CW_FenceTargets[3]`, `FenceFixedTargets`, Phase 8 E2). Targets and other-chicken holes are read only by outer-fence materials (keyword `_CW_FENCE_ALL_BIRDS`); inner arm walls and coops stay local-bird-only. Nothing is networked. Details: ART.md "Fence fade".

---

## Ability system

`AbilityBaseSO` (`Scripts/Abilities/AbilityBaseSO.cs`) is the abstract ScriptableObject every ability derives from: identity (`DisplayName`, `ShortLabel`, accent through `AccentKey`), `Duration`, `Cooldown`, targeting traits and the abstract `OnActivate(AbilityContext)` (override `OnDeactivate` to undo what it switched on). Tuned numbers live on the `.asset` under `Assets/_Game/Data/Abilities/`, never in code or in description text (ARCH-DATA-…, CODE-TEXT-…).

Adding a new ability = subclass + a `.asset` + an entry in `AbilityRegistrySO`, and nothing else: rule ARCH-DATA-01 (one ability per job: ARCH-DATA-04). `AbilityController` is not edited.

### Concurrent abilities and authority-side state (Phase 6 chunk 3)

Abilities run concurrently. The running set is networked (`ActiveMask` + per-slot `ActiveTimer0..3`), but what the abilities DO is resolved in `AbilityEffectStack` (`ChickenController.Effects`) and the traversal holders (`ChickenTraversal` / `TraversalHolders`): plain C# objects that are **unsynced, authority-side state**. Only the resolved mirrors (`VisualOpacity`, `StealBackActive`) are `[Networked]`, with private setters, re-derived every authority tick by `SyncAbilityEffects`. Feather Aura is not on the stack since WP4: it is a Caster-anchored `AbilityZone` (the old `AuraSlowActive/Radius/Factor` mirrors were removed, a protocol change). That is fine for Shared Mode: the authority runs the abilities, and on an authority change `AbilityController.OnAuthorityGained` ends whatever the mask says runs and scrubs every slot's modifiers. **It must be revisited for Server Mode**: the stack and holders are not rolled back or resimulated, so prediction/rollback needs them as networked state or re-derivable from `ActiveMask` + the timers.

### Concrete abilities

The shipped set is the `.asset` files under `Assets/_Game/Data/Abilities/` (and `Passives/`) as registered in `Assets/_Game/Data/AbilityRegistry.asset`; the old eight-ability table was removed because the set changed (the 11 generic jobs merge, 2026-11-05, and later kits). Ask the Librarian or read the registry for the current list, and `docs/site/index.html` for the readable version.

---

## Input

```
KeyboardInputProvider ─┐
                        ├─► CompositeInputProvider ─► OnInput ─► PlayerNetworkInput { Movement, Buttons } ─► chicken FUNs
TouchInputProvider ────┘
   ▲
   └─ reads TouchControlsController.Instance (joystick + ability buttons)

(+ GamepadInputProvider; a dev-tools build adds AutoPlayInputProvider. Composition: `ProjectInstaller`.)
```

- Composite ORs both sources: clicking buttons with the mouse in the editor exercises the touch flow without a build.
- Buttons: `Ability1`..`Ability3` (bits 0-2) are the latched press edges; `AbilityHold1`..`3` (bits 3-5) are the held state. There is no Attack button (all combat is ability-driven). See the `InputButton` enum in `Networking/PlayerNetworkInput.cs`. Every provider is read every tick: ARCH-NET-18.

---

## Assets — locations

The folder map, the assembly that owns each `Scripts/` folder and where a new file goes: `docs/FILE_STRUCTURE.md` (its generated blocks are checked by `python -I tools/docs/file_structure.py check`). A short orientation:

```
/Assets/_Game/
├── Data/          ScriptableObject assets: Classes/, Abilities/ (+ Passives/), Balance/, AbilityRegistry, AudioRegistry,
│                  PrefabRegistry, ChickenClassRegistry, ColorScheme, FeedbackPalette, MatchConfig, UiAudio, ...
├── Prefabs/       Chicken (+ Doppelganger variant), FoodPile, PlayerBase, GameManager, Abilities/, Props/
├── Resources/     ProjectContext.prefab (Zenject auto-loads it), Text/UiText.csv
├── Scenes/        Bootstrap.unity, Game.unity
└── Scripts/       five runtime assemblies (Core < Gameplay < Presentation < Diagnostics < App); see FILE_STRUCTURE.md
```
