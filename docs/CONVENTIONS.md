# Coding Conventions + Known Footguns

Rules of the road for Cluck Wars contributors (human and agent). Everything
here is enforced by either a `[Networked]` boundary, a Zenject binding, or
a hard-won bug. Don't rediscover them.

> **See also.** The same rules, with stable IDs, the mechanism that enforces
> each one (or `NONE`), and the places where an older line is stale, are in
> [`ARCHITECTURE_RULES.md`](ARCHITECTURE_RULES.md) and
> [`CODE_RULES.md`](CODE_RULES.md); the map of folders and assemblies is
> [`FILE_STRUCTURE.md`](FILE_STRUCTURE.md). Where this file and those disagree,
> they win until the stale line here is fixed (their Appendix A lists each one).
>
> **One home per rule** (ruling D10, 2026-11-14): a rule is written in exactly one
> document and cross-referenced from the others by its ID. Do not copy a rule here
> to make this file complete — redundancy only creates two things to keep in step.
> The `librarian` agent owns upkeep of the rules docs (ruling D13).

---

## Core rules

- **All services go behind interfaces.** Use `INetworkService`, `IUGSService`, `IAudioService`, `IInputProvider`, `ILogService`. The point is that each part of the code stays agnostic of the others, not that Fusion is hidden: **session and lobby lifecycle** (start, host, join, shutdown, session list) goes only through `INetworkService`, while `NetworkBehaviour`, `[Rpc]`, `GetInput` and `Runner.Spawn` are ordinary gameplay code. UGS is touched only by its service; device input only by the input providers. (Ruling D05, 2026-11-14; `ARCH-DI-01`.)
- **ScriptableObjects use the `SO` suffix** — `ChickenStatsSO`, `AbilityBaseSO`, `MatchConfigSO`. Assets live in `/Assets/_Game/Data/`.
- **Game logic reads input only from the Fusion buffer** — `GetInput<PlayerNetworkInput>(out var input)` inside `FixedUpdateNetwork`. Never `Keyboard.current` from gameplay scripts.
- **Input facts since 2026-11-20.** No device aims: the aim byte on the wire is always 0 (`IInputProvider.GetAim`, mouse aim, right-stick aim and `StickAimFilter` are gone). Slot bindings live in one table per device (`KeyboardInputProvider.AbilityKeysFor(KeyboardScheme)`, `GamepadInputProvider.AbilityButtons`) and the HUD badges are derived from them, never typed twice. "Press previews, release casts" has one exemption, the slot holding Peck: a tap pecks on release, a hold of `PeckLongPressRules.PeckLongPressSeconds` (0.5 s, the one home of the threshold, CODE-UI-08) flips Auto-Peck once. Pad: L3 cancels, B is slot 3 in a match and backs out of menus only (`MatchBackRules`, `opensSheet`).
- **All log output goes through `ILogService`.** No ad-hoc `Debug.Log`. Pass a `Source` tag per call. `MinLevel` defaults to `Verbose` during dev; raise via `ProjectInstaller._logMinLevel` for release builds.
- **State writes gated on `HasStateAuthority`.** Always early-return at the top of `FixedUpdateNetwork` if not authoritative. Cross-authority writes go through RPCs.
- **URP materials only.** No Built-in RP shaders. Lit / Unlit / custom URP Shader Graph.
- **Animation is local.** `ChickenAnimator` plays on every peer from replicated state: the cast, peck and jump beats from the chicken's `ChickenLocalEvents`, the removed pose from `ChickenCombat.OnDeath` / `OnRespawn`. Nothing animation-related is RPC'd, and gameplay never calls the animator.
- **VFX, audio cues and HUD reactions are local.** Same pattern: observed from replicated state, never RPC'd. See "Replicated moments" below for the one rule.
- **One local chicken.** "The chicken this peer drives" is `ChickenController.Local` (`LocalDriven` for device input: never a bot). Do not scan for `HasInputAuthority`: a Doppelganger decoy shares its caster's.

---

## Zenject patterns

### Two contexts only

- `ProjectInstaller` (project-scope) — app-wide services, registries, log. Survives scene loads.
- `GameInstaller` (scene-scope, Game.unity) — match-scoped state (`INetworkService`, `IArenaReadiness`). `MatchConfigSO` is bound in `ProjectInstaller`, not here (Scripts/Installers/GameInstaller.cs:34-36), so the menu lobby and the match read one asset.

### Self-injection: one helper (A11 / A06, 2026-11-12)

Zenject injects what it builds: scene objects present at load, and anything an installer binds. Fusion-spawned network objects and components added at runtime with `AddComponent` are built outside any container, so they inject themselves, with **one line and nothing else**:

```csharp
[Inject]
public void Construct(ILogService log) => _log = log;

public override void Spawned()      // or Awake() for a plain MonoBehaviour
{
    SelfInject.Ensure(this, _log != null);
    // ... rest of init
}
```

`SelfInject` (`Scripts/Injection/SelfInject.cs`) does nothing when the second argument is true (Zenject already injected the object). Otherwise it injects from the scene container of the object's own scene, else from any live scene container (a network object can live outside the scene that holds the `SceneContext`), else from the project container. A scene container inherits every project binding, so a `Construct()` may take project-scoped and scene-scoped types (`INetworkService`, `IArenaReadiness`) alike and there is no call-site choice to get wrong: the old "project only" copy threw on the first scene-scoped parameter and crashed every chicken spawn (`14fbf8f`).

- **Never write `<context>.Container.Inject(this)`, `FindFirstObjectByType<SceneContext>()` or `ProjectContext.Instance.Container.TryResolve<T>()` in runtime code.** A dependency is a `Construct()` parameter. A guard test fails on any of these outside `SelfInject`, the installers and the two renderer features (assets with no injection point, which borrow the project logger for one error line).
- **Pass the null check of a dependency every `Construct()` sets**, normally `_log != null`.
- **Call it first, at the point the component first needs a dependency** (`Spawned`, `Awake`; a presentation component that only logs on a wiring error may call it on that error path).
- **It never throws.** A missing context or an unresolvable parameter is reported once per component type (`ILogService.Error`, source `SelfInject`, with Zenject's exception) and `Ensure` returns false. Read that line first when a spawned object misbehaves.
- **A new scene installer registers its container as the first line of `InstallBindings`** (`SelfInject.RegisterSceneContainer(this, Container)`, as `GameInstaller` does). Zenject's own `SceneContextRegistry` is filled at the scene kernel's `Start`, after the `Awake` calls that self-inject.
- **No guard on objects the container builds.** `FromNewComponentOnNewGameObject` keeps the new object inactive until it is injected, so `Construct` runs before `Awake` (the diagnostics probes, `ArenaReadinessDriver`, `FusionNetworkService`).
- `ProjectContext.HasInstance` is false until something reads `.Instance` (real bug `3bc2e13`). `SelfInject` reads `.Instance`; nothing else should need either.

### Bind by instance

Static-data SOs use `FromInstance`:

```csharp
Container.Bind<ChickenClassRegistrySO>().FromInstance(_chickenClassRegistry).AsSingle();
```

If the inspector slot is null, bind a runtime-empty instance so consumers don't crash:

```csharp
var fallback = _audioRegistry != null
    ? _audioRegistry
    : ScriptableObject.CreateInstance<AudioRegistrySO>();
Container.Bind<AudioRegistrySO>().FromInstance(fallback).AsSingle();
```

Consumers handle empty fields gracefully — a null `AudioClip` plays nothing in `UnityAudioService`, which reports it once per call site (Warn, source `Audio`); a typed `SfxId` with no clip is reported once per id.

---

## Finding scene objects: one rule (A13, 2026-11-12)

Three kinds of thing, one way each. Do not reach the same object two ways.

| What | How | Never |
|---|---|---|
| **A service** (`ILogService`, `INetworkService`, `IAudioService`, a registry SO, `MatchConfigSO`) | A `Construct()` parameter (see "Self-injection") | `Find*`, a static, `ProjectContext...Resolve` |
| **Many live objects of a kind** (chickens, cargos, combats, match stats, piles, bases, zones) | The type's read-only registry: `ChickenController.ActiveControllers`, `ChickenCargo.ActiveCargos`, `ChickenCombat.ActiveCombats`, `ChickenMatchStats.ActiveStats`, `FoodPile.ActivePiles`, `PlayerBase.ActiveBases`, `AbilityZone.ActiveZones` | `FindObjectsByType<T>()` |
| **The one object of a kind in the scene** | Its static accessor: `GameManager.Instance`, `MapGenerator.Instance`, `MatchCamera.Instance`, `MatchHudController.Instance`, `TouchControlsController.Instance`, `AbilityTelegraph.Active`; the local chicken is `ChickenController.Local` | `FindFirstObjectByType<T>()` |

- **A registry is an `IReadOnlyList<T>` over a private list.** Only the owning type adds and removes (`Register` / `Unregister`, private, called from `Spawned` / `Despawned`), and it clears the list on subsystem registration. Nothing else can add, remove or clear: it does not compile, and a cast back to a list throws. Tests that need a never-spawned chicken in the registry use `RegistryTestAccess`.
- **Iterate a registry by index.** `for (int i = 0; i < list.Count; i++)`. A `foreach` or LINQ over the interface boxes an enumerator every call: garbage in a per-frame path.
- **A registry holds spawned objects.** An object is in it from `Spawned` to `Despawned`, so every entry has a valid `Object`; code that used to find an instantiated-but-not-spawned object and then test `Object.IsValid` needs no extra case.
- **A singleton sets itself in `Awake` / `OnEnable` / `Spawned` and clears itself**: `if (Instance == this) Instance = null;` in `OnDestroy` / `OnDisable` / `Despawned`, plus a subsystem-registration reset. A scene with none has a null `Instance` (the Ability Lab has no `MapGenerator`): callers check.
- **Check a Unity-object singleton with `!= null`, never `?.`.** `MatchCamera.Instance?.ApplyShake()` compares the C# reference and calls into a destroyed object; `if (camera != null)` uses Unity's check.
- **`Find*` is for one-time bootstrap and for dev tools** (`Diagnostics/`, `AbilityLab/`, editor code): an `EventSystem` check in `Awake`, the master-promotion sweeps, the discovery of the baked map's fence renderers and haze set (retried once a second until the Map scene is loaded, then never again). Never in `Update` / `LateUpdate` / `Render` / `FixedUpdateNetwork` / `OnGUI` or anything they call every frame. Every remaining call in game code is listed, with its reason, in `SceneObjectAccessTests.AllowedFinds`; a new one fails the suite until it is added there. (`MapGenerator` is not a binding because its consumers include network-spawned chickens and the project-scoped probes, and the Ability Lab scene has none.)

---

## Networking patterns

### State authority gate

Every `FixedUpdateNetwork` opens with `if (!HasStateAuthority) return;` unless it explicitly needs proxy-side simulation (almost never).

### Cross-authority writes via RPC

Damage, drain, deposit, steal — caller is any client, executed on the target's authority:

```csharp
[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
public void RPC_Drain(float amount, NetworkBehaviourId peckerCargoId, ushort requestId, RpcInfo info = default) { ... }   // FoodPile.cs:480
```

An `RpcSources.All` RPC is a claim from an arbitrary peer, so every one takes `RpcInfo info = default` and checks its sender before it changes anything (`RpcClaimTests.EveryRpc_TakesTheSender` fails on one that does not). Three rules cover every RPC in the game (A19, 2026-11-13):

| The RPC names... | Check | Example |
|---|---|---|
| another network object the sender acts for (a caster, a thief, a pile, a base, a victim reporting back) | `RpcClaim.SenderSpeaksFor(named, info)`: a local invoke must be simulated here, a remote one must come from the object's **state** authority (a bot's is the master). Never compare with input authority: a bot has none. | `RPC_ApplyStun`, `RPC_DrainStolen`, `RPC_SettlePeck` |
| nothing, and only the match authority may send it (round reset, teleport, comeback) | `ChickenController.IsFromMatchAuthority(info, out reason)` | `RPC_ResetStats`, `RPC_TeleportTo` |
| nothing, and a chicken only ever sends it to itself | `AcceptOwnAuthority` (the sender speaks for this object) | `RPC_ApplySelfImpulse` |

- **A magnitude is bounded by what the registered abilities declare**, never by a new tunable: a duration by `EmittedControl` (`ControlClaimRules.CeilingFor`), a steal by `NominalStealAmount`, a knockback by `EmittedKnockback` (`ControlClaimRules.KnockbackCeiling`). An ability that sends an effect it does not declare is refused at the victim.
- **A sender's latency is `ChickenCombat.SenderLatency(Runner, info)`** (0 for a local invoke, else floored at 0.15 s and capped at 0.5 s). `Runner.GetPlayerRtt` reads 0 for a remote player in Shared Mode; `ChickenCombat.PeerLatency` is its only caller in gameplay code (guard test).
- **A rejection is one rate-limited Warn** through an `RpcRejectionLimiter` (one line per sender per 2 s, one instance per RPC family), with the stable prefix `rejected RPC_` that `tools/test-session/merge.ps1` counts (0 with honest clients).

### Replicated moments: one rule (D2a, 2026-11-12)

How presentation (visuals, animation, audio, HUD) learns about a replicated gameplay moment. One pattern, no exceptions:

1. **A one-shot moment is a `[Networked] byte XEventId` bumped by the state authority**, with whatever ids describe it written to networked fields BEFORE the bump (`AbilityController.LastCastSlot` / `LastCastHitCount` then `LastCastEventId++`). The value wraps at 255 by design: only the change matters. Never reset one (writing 0 is itself an edge).
2. **Exactly one per-chicken local observer watches those counters**: `ChickenLocalEvents`, reached through `ChickenController.LocalEvents`. It seeds each baseline on its first observation (late-join safe), re-seeds on spawn / despawn, and raises plain C# events: `Cast`, `Knockback`, `SelfImpulse`, `Jump`, `Stolen`, `Deposited`. **Presentation subscribes; no component keeps its own `_last*EventId` cursor** (a guard test fails if a file under `Visuals/`, `UI/`, `Input/`, `AbilityLab/` or `Audio/` reads a counter). The cursor rules are in `EventEdge`: a change fires once, the wrap is a change, several bumps between two observations fire once.
3. **Payloads are small structs of ids, enums and numbers** (`CastEvent`: slot, ability asset, hit count, `CastArchetype`; `StealEvent`: the thief's id). **Never a localized string, never an `AudioClip`.** The listener resolves text through `UiText` / `UiKeys` and sound through a typed `SfxId` (`IAudioService.PlaySFX(SfxId)`), so a language pack swaps text and voice without touching gameplay.
4. **Gameplay never calls presentation.** Code in `FixedUpdateNetwork` changes replicated state and nothing else: no animator, VFX, camera, audio one-shot or floating text. A moment that gameplay notices in `Render` from continuous state is raised as a local C# event by the behaviour that owns the state (`ChickenLocalEvents.RaiseCargoChanged` / `RaiseAttackerNamed` / `RaiseZoneTriggered`, `ChickenCombat.OnDeath` / `OnRespawn`). `ChickenLocalEvents` references no Visuals, UI or Audio type; Visuals depends on Gameplay, not the reverse.
5. **Continuous replicated state stays as it is**: a `ChangeDetector` in `Render` on the NetworkBehaviour that declares the property (`ChickenCombat.IsRemoved`, `ChickenCargo.Cargo`), or polled by presentation (slot active mask, control flags, opacity).

Subscribing (pair every `+=` with a `-=`: `OnEnable` / `OnDisable` on the chicken's own components, bind / unbind when a HUD changes its chicken):

```csharp
private void OnEnable()
{
    if (_controller == null || _events != null) return;
    _events = _controller.LocalEvents;
    _events.Cast += OnCast;
}

private void OnDisable()
{
    if (_events != null) { _events.Cast -= OnCast; _events = null; }
    _castPending = false;
}
```

**Same-frame ordering.** `ChickenController.Render` observes once a frame. A listener that must act at its own point in the frame (after other work in its `LateUpdate`, in a HUD `Update`) does not act in the handler: it latches the event, calls `_events.Observe()` at that point, then consumes the latch. Whichever call sees the counter move first raises the event, so the listener acts in the same frame and at the same point as if it polled the byte itself. Observing is a few byte compares and allocates nothing.

```csharp
private void OnCast(CastEvent e) { _cast = e; _castPending = true; }

private void LateUpdate()
{
    _events?.Observe();          // this frame's edges, before the latch is read
    if (!_castPending) return;
    _castPending = false;
    // ... react to _cast (ids only: resolve text and clips here)
}
```

**Who hears a sound is a rule, written down.** A chicken's own sounds (cast, deposit, hit-confirm, whiff, cancel, fizzle, cargo full, expire) follow `OwnSoundRules`: only the human who drives that chicken hears them (never a bot's, a rival's or a decoy's). A sound played from gameplay plays on whichever peer holds state authority, which for bots is the master: that is the bug this rule replaced.

**A moment only the chicken's own player is told about needs no replication, and still is not played from the tick.** Cancel, fizzle, cargo-full and expire happen in the tick of the chicken's state authority, which for a human's chicken is that human's peer. The tick latches an `AbilityCue` (`AbilityCueLatch`, a local field), `AbilityController.Render` raises it the same frame through `ChickenLocalEvents.RaiseAbilityCue`, and `HitFeedback` plays it by `SfxId`. Every own sound goes through `IAudioService.PlaySFX(SfxId)`, so an empty registry slot is reported once per id; do not pass clips through null guards or `AudioRegistrySO.TryPlay` unless silence is the designed behaviour of an optional slot (and say so there).

### ChangeDetector for continuous state

`ChickenCombat.Render` uses a `ChangeDetector` + cached `PropertyReader<T>` to turn a change of its own `[Networked]` state into a local C# event on every peer. Pattern reference:

```csharp
_detector = GetChangeDetector(ChangeDetector.Source.SimulationState);
_removedReader = GetPropertyReader<bool>(nameof(IsRemoved));

public override void Render() {
    foreach (var prop in _detector.DetectChanges(this, out var prev, out var cur)) {
        if (prop == nameof(IsRemoved)) {
            var (_, removed) = _removedReader.Read(prev, cur);
            if (removed) OnDeath?.Invoke(); else OnRespawn?.Invoke();   // presentation subscribes
        }
    }
}
```

The detector only resolves for the behaviour that declares the property. It is for state, not for one-shot counters: those go through `ChickenLocalEvents`.

### `[Networked]` defaults

- `int` / `float` → 0
- `bool` → false
- `PlayerRef` → `PlayerRef.None`
- `TickTimer` → default (not running)
- enums → 0 (the zero member)

Initialize in `Spawned` on the authority side if you need a non-zero default:

```csharp
if (HasStateAuthority && VisualOpacity <= 0f) VisualOpacity = 1f;
```

### `onBeforeSpawned`

The way to set `[Networked]` properties so the value is replicated from tick zero (before `Spawned()` fires on any peer):

```csharp
runner.Spawn(prefab, pos, rot, player,
    onBeforeSpawned: (_, networkObject) => {
        var c = networkObject.GetComponent<ChickenController>();
        if (c != null) c.Class = chosenClass;
    });
```

---

## Abilities, effects and classes: data, not type checks (audit batch 5, 2026-11-13)

### Abilities declare traits

Code outside `Scripts/Abilities` asks an ability **what it does**, never which class it is. No `is` / `as` / `typeof` on a concrete `XxxAbilitySO` and no `GetType().Name` (`AbilityTraitTests` fails on a new one; its allow-list has two justified entries). The traits are virtual properties on `AbilityBaseSO`, overridden by the class (code, not a serialized field, so they cannot drift from the behaviour):

| Question | Trait |
|---|---|
| Which job is it (Peck, Steal, Stun, Shove, Slow, Slow Area, Speed, Jump, Shield, Hide, Bank, Death Mark)? | `Job` (`AbilityJob`), asked as `ability.Is(AbilityJob.Shield)` (false for null) |
| Does it make the caster steal-proof? Is it stealth? | `GrantsStealProof`, `IsStealth` |
| What does it send a victim? | `EmittedControl` (kind, seconds, factor), `EmittedKnockback`, `NominalStealAmount` |
| Its second phase, its area, its icon | `HasFollowUpPhase` / `FollowUpPhaseSeconds`, `TryGetAreaEffect`, `IconId` (the key of `AbilityIconStyle` and of `Icon_<IconId>.png`; the class name by default) |

A new consumer that needs a new question adds a trait to the base, with a row in `AbilityTraitTests`. `PassiveAbilitySO` is an abstract family with its own API and may be tested for.

### One path per gameplay primitive

An ability's `OnActivate` composes these; it does not re-implement them (each has a source guard):

- **Shove:** `caster.KnockAway(victim, strength)`: away from the caster (`Planar.DirectionOr`), names the caster, sends nothing for a strength of 0. Declare the strength in `EmittedKnockback`.
- **Steal:** `StealFrom(thief, victim, nominalAmount)` (ability base; applies the thief's passive) -> `ChickenCargo.StealFrom` (steal-proof gate, `StealMath.Clamp` to the thief's free room and the victim's load, request). `RequestSteal` is private. Declare the amount in `NominalStealAmount`.
- **Stun / root / slow:** `SendControl(caster, victim)` sends the ability's own `EmittedControl` through `ChickenController.SendControl`, which applies the caster's passive (`ControlClaimRules.OutgoingSeconds`: stuns and slows are lengthened, roots never; the receiver's ceiling uses the same predicate). A zone acting for its owner uses `ChickenController.SendControlFrom`. Nothing else calls `RPC_ApplyStun` / `RPC_ApplyRoot` / `RPC_ApplyAbilitySlow` / `RPC_ApplyKnockbackFrom`.
- **Lasting area:** set `AreaKind`, override `TryGetAreaEffect`, call `SpawnArea(ctx)`. The base `CanActivate` already refuses the press when the zone prefab chain is missing; an override adds its checks after `base.CanActivate(ctx)`.
- **Ground-plane maths:** `Planar.Distance` / `SqrDistance` / `Flat` / `Forward` / `DirectionOr` (Core, root namespace `CluckWars`). Do not write another private planar helper, and do not write `v.y = 0f` instead of `Planar.Flat(v)` (`PlanarTests` fails on both). **One measured exception: a range verdict keeps its own inline `dx * dx + dz * dz <= limit * limit`.** Computing both sides of the comparison in one method is not bit-for-bit the same as comparing `Planar.SqrDistance`'s returned float against the squared limit; routing the five pure rule files through it in batch 6 refused a thief standing at exactly the reach (`SenderLatencyTests.ALocalSteal_HasNoAllowance`). `HitAttribution.TryBearing`'s remarks describe the same hazard. Use `Planar` for a flatten, a direction, or a distance you are going to read.
- **A timed window on a chicken** (stun, root, the immunities, steal-proof): a `[Networked] TickTimer` read and granted through `EffectWindow.Remaining` / `IsOpen` / `TryGrant`.

`OnDeactivate` is virtual and empty by default: override it only to undo what `OnActivate` switched on.

### One definition per class

`ChickenClasses` (`Gameplay/ChickenClassInfo.cs`) holds, per class, the ability-mask flag (`1 << class`), the forage rule, the wording keys and the bot profile, and the solo bot roster. Tuned numbers stay on the class's `ChickenStatsSO` (through `ChickenClassRegistrySO`). Do not switch on `ChickenClass` for any of these. Per-class presentation data that still lives beside its consumer (the deliberate menu tints and class tiles in `MenuUiController`, `PodiumLayout.StaticHeadAnchor`, `UiAudioSO.CluckFor`) must answer for every class: `ChickenClassTableTests` fails, naming the place, when one does not. Adding a class = the enum value (append only), its flag bit, a `ChickenClasses` entry, a stats asset, and whatever that test then lists.

---

## Status effects, colours, UI plumbing and oversized components (audit batch 6, 2026-11-13)

### One table for the status effects

Five enums name the same handful of effects in different orders, three of them networked: `ControlKind` (what a caster sends), `ControlState` (the severity ladder), `ControlVfx` (the replicated flag byte), `ChickenStatusBadges.Badge` (the HUD row) and `ZoneEffect` (what a zone applies). `StatusEffects` (`Scripts/Visuals/StatusEffects.cs`) is the one row-per-effect table relating them, and the one place a badge's glyph, word, countdown rule and text colour are declared. Translate through it; do not write a sixth switch.

- `Default` on a column means "no counterpart in that vocabulary" (`ControlKind.None`, `ControlState.Free`, `ControlVfx.None`, `Badge.None`, `HasZone` false). `StatusEffectTableTests` fails when a value of any of the five enums has neither a row nor that marker, so a new enum value cannot be forgotten.
- **It lives in Presentation** because `Badge` is a HUD row and Gameplay < Presentation. The Gameplay side therefore keeps its own facts-to-enum computations (`ChickenController.CurrentControlState`, its `ControlVfx` composition, `AbilityZone`'s zone branches); the same tests pin them against the table so neither side can drift.
- **Numeric values never move.** Three of the five are networked: the table says which value means the same as which, nothing more.

### Colours and timings

- A colour that carries **gameplay meaning** — carry level, health, a status, a removed chicken — is a named constant in `FeedbackTuning`, used by every consumer. So is a **juice timing**. A colour that is a texture pixel, a serialized prefab default or an alpha rebuild of a colour it already has stays where it is.
- **Which home depends on who tunes it** (ruling D02, 2026-11-14): a colour a **designer** should be able to change without a build lives on the palette asset (`FeedbackPaletteSO` already holds the status colours — stun, slow, knock, ink); a colour **derived in code** (a ramp, a computed tint, anything interpolated) is a named constant in `FeedbackTuning`. Adding a serialized field to a shipped palette asset is the cost of the first: it reads as black until somebody re-authors it.
- A **Gameplay** file cannot name `FeedbackTuning` (it is Presentation). Its colour stays local, with a comment saying why (`PlayerBase.UnownedColor`).

### UI Toolkit plumbing

`UiElements` (`Scripts/UI/UiElements.cs`) owns show/hide, the runtime `EventSystem` and named lookups. `UiElements.SetShown(element, shown)` instead of a local copy or an inline `style.display = cond ? Flex : None`; `UiElements.EnsureEventSystem()` in `Awake` (it is the one allowed `Find*` for it, listed in `SceneObjectAccessTests.AllowedFinds`); `UiElements.Bind` / `Query` instead of a bare `root.Q<T>(name)` that skips a missing element in silence — they report a renamed UXML element once per name through `ILogService`.

No shared element-name constants exist, on the measurement: of 159 distinct `Q("...")` names exactly one appears in two runtime files, and that one is two different elements in two different UXML documents. The names a test also spells out are a deliberate two-sided check (the controller queries it, the test asserts the UXML has it); a shared constant would collapse that to one side.

### Splitting an oversized MonoBehaviour

A component a scene or prefab references **keeps its type, name, namespace, attributes, serialized fields and public API**. The only way to split one is a **partial class** — extra `Name.Concern.cs` files beside it — never moving its serialized state and never adding a component to a prefab. `TouchControlsController` (input contract / HUD), `MatchOverlaysController` (one file per overlay, navigation in the coordinator) and `MenuUiController` (one per page or concern, navigation in the coordinator) are the three done so far.

**A source-scan guard is about the CLASS, not the file.** Read it with `TestSources.ReadClass(path)`, which returns the file plus its partial siblings; a guard deliberately about one file keeps `File.ReadAllText`. Splitting a file must never be what makes a guard pass.

`ChickenController` was looked at and left whole: its control-claim RPCs are its own wire surface, not a foreign concern, and the two dozen single-file guards over them (who may write the comeback flags, who may send a control RPC, that each RPC judges before applying) are worth more than the line count.

---

## Error surfacing — the silent-failure sorting rule

Settled 2026-08-26, after four byte-identical silent guards were found across the
placed-zone abilities. The point of this section is not "log more": a sweep that
surfaces every early return is worse than the bug, because it buries real errors under
per-cast noise until nobody reads the log at all.

### The rule

**Ask whether the null could ever be produced by a legal game state.**

- **Only reachable via an unassigned serialized field or a missing prefab component**
  → **wiring bug.** It never self-heals, it is invisible on device, and no amount of
  playing will fix it. It must reach `ILogService.Error`, and the message must name
  *which* reference is null and *what the player just lost* — someone will read that
  line in an `adb logcat` with no debugger attached.
- **Reachable in a correctly-built game** — nobody in range, cargo full, nothing to
  steal, `victim == null`, `spaceLeft <= 0f` → **legitimate no-op.** It must stay
  silent. This is the game working.

### The better option, when the caller offers one

**Move the guard ahead of the side effect entirely.** Where the call site provides a
pre-commitment gate, refusing the press outranks surfacing the failure afterwards: nothing
is half-applied, no cooldown is charged, and there is no misleading evidence to explain.
`AbilityBaseSO.CanActivate(AbilityContext)` is that gate — it runs inside
`AbilityController.TryActivate` before the slot's `ActiveMask` bit, its active timer or `SetCooldown` are
touched, and the three zone abilities use it. Reach for this first; the corollaries below
rank what to do when you cannot.

Note the ordering constraint it carries: the `_ctx.Runner` / `_ctx.PrefabRegistry` refresh
must happen *before* `CanActivate`, not merely before `OnActivate`, because the zone
abilities' overrides read exactly those two fields.

### Two corollaries that make it a priority order, not a binary

1. **A guard that trips after a side effect has already been applied ranks higher.**
   Smoke Roost *used to* set `caster.VisualOpacity` before its zone guard, so on a wiring
   bug the player visibly faded and nothing else happened — the ability didn't just fail,
   it produced convincing evidence that it had worked. That is the case this rule was
   written from. It no longer exists in the code: the check moved ahead of the fade into
   `CanActivate`. The rule stands for the next method that does the same thing.
2. **A guard that trips after a `Spawn` has already committed ranks higher still,
   because that one leaks.** A `return` inside `onBeforeSpawned` abandons an already-
   spawned `NetworkObject` whose `LifetimeTimer` was never set: an inert networked
   object that persists for the entire match. That is a resource bug with a networked
   footprint, not a missing tell.

### Two things not to do about it

- **Don't roll back the side effect to make the failure tidy.** The worked example is
  historical (see above), but the reasoning is the live part: Smoke Roost's fade was a
  genuinely successful half of a two-half ability (he fades; everyone in the cloud slows),
  and `OnDeactivate` restored it on schedule. Reverting it would have deleted working
  behaviour and left the ability doing nothing instead of half. Where you cannot gate
  ahead of the side effect, the `Error` line is the fix for the misleading feedback; a
  rollback is not.
- **Don't despawn from inside `onBeforeSpawned`.** That callback runs mid-`Spawn` and
  despawning there is not safe. Surfacing really is the whole fix available at that
  point.

### How a ScriptableObject reaches the logger

SOs have no injected `ILogService` and **must not** acquire one through a service
locator. The logger arrives on `AbilityContext.Log`, set by `AbilityController` from its
own injected `_log` — the same channel `Runner` and `PrefabRegistry` already use. Ability
code calls `ctx.Log?.Error(...)`.

---

## Gameplay → progression boundary

Settled 2026-09-11 (progression slice 1). Gameplay *announces* what happened in a round to
`IMatchEventSink`; it never asks progression anything back. There is no `.asmdef` under
`Assets/_Game`, so the compiler cannot enforce the boundary — the tests below do.

- **Contract surface.** Outside `Scripts/Progression/`, code may name only `IMatchEventSink`,
  `RoundRuleset`, `RoundStandings`, `RoundStandingEntry` and `UnlockKeyTable` from
  `CluckWars.Progression`. The exceptions are `Installers/` (the composition root binds the tracker,
  journal and service), `UI/` and `Editor/`. Every other folder, including a new one, is scanned, and the
  sweep is default-deny: every new progression type is automatically off-limits to gameplay.
- **`UI/` has its own, slightly wider list:** the contract surface plus `IProgressionService`,
  `ProgressionProfile`, `RoundAward`, `ProgressionFault`, `ProgressionFaultKind`, `ProgressionIdentity`
  and `NameplateSlot` (progression slice 3) — the read side of the service. Every display model the UI
  actually reads (nameplate, per-role mastery, a record's standing, the banner catalogue, the career
  summary) is a type **nested inside** `ProgressionIdentity`, which is why slice 3's read surface grew
  by only those two names rather than one per view — the boundary scan only ever sees top-level types.
  UI never names `MatchTracker`, `ProgressionService` (the concrete type), `RecordDefinitionSO`,
  `RecordEngine`, `IdentityFold`, `NameplateComposer`, `NameGenerator`, `ProfileEvent` or any other
  progression type; the same default-deny sweep enforces it.
- **Progression speaks generically.** Code in `Progression/` says actor/resource/round/ability key,
  never food/chicken/cluck, and imports no gameplay namespace. `UnlockKeyTable` is the one
  translation point allowed to name a gameplay type.
- **Actor ids** come only from `MatchActorId.Of(...)` (the `NetworkId` raw value;
  `MatchActorId.None` = 0 = no actor). Emit sites never filter by actor — in solo the player's peer
  simulates the bots, so bot events reach the sink too.
- **`ChickenCargo.ReceiveStolen(amount, victim)` is the only steal credit.** Never write
  `thiefCargo.Cargo += x` on a steal path; that credits silently and progression never hears of the
  steal. Foraging (`PeckAbilitySO`) is the one allowlisted direct write. `ChickenCargo.cs` itself is
  exempt from the `.Cargo +=` scan: it owns `Cargo` and declares `ReceiveStolen`, and its own writes
  (deposit drains, round resets, the credit inside `ReceiveStolen`) are not steal credits by another
  path.
- **The bounty bag is scanned too.** `BountyBag +=` is forbidden outside `ChickenCargo.cs` (its
  owner, whose `RPC_TransferAllToBountyBag` is the execute's cargo transfer). `AssassinExecute.cs` is
  the one allowlisted file: it pays the flat `ExecuteBounty`, which is income, not a steal, and is
  never announced (Maestro's ruling, 2026-09-12). The execute's steal is announced by
  `ChickenCargo.AnnounceExecuteSteal(victimCargo, victim)` — announce-only, no cargo write — called
  from `AssassinExecute.Press` on the **assassin's** authority, with the victim's `Cargo` read
  **before** the transfer RPC (in solo that RPC invokes locally and synchronously and zeroes it). It
  cannot be announced inside the RPC: that body runs on the victim's authority, which in Shared PvP is
  another peer, whose sink would credit nobody on the assassin's device.
- **Emits are local calls, never RPCs.** The tick-driven ones (`ResourceBanked`, `ResourceStolen`,
  `AbilityResolved`) are guarded by `Runner.IsForward`; the round edges are polled in
  `GameManager.LateUpdate`, **never** via a `ChangeDetector` (see `PlayerBase.LateUpdate` for why
  that is unreliable in `GameMode.Single`).
- **A sink must not throw** — every call is inline, mid-effect. Callers may rely on the bound sink
  never throwing: `ProjectInstaller` always binds `IMatchEventSink` as
  `GuardedMatchEventSink(MatchTracker)`, the one project-scoped `MatchTracker`, which
  `ProgressionService` also subscribes to. The guard catches everything, logs one `Error` per event
  kind and then only counts, so a broken sink can never half-apply a steal or bury the log. The
  tracker additionally contains its own subscribers' exceptions. Only `Installers/` may name the
  guard, the tracker or the service's concrete type. `NullMatchEventSink` stays in the repo for tests.
- **Wiring faults are loud once, never per emit.** Each emitting component logs one `Error` in
  `Spawned` if the sink is still null after injection; `GameManager` then leaves its round announcer
  null rather than throwing, so the match still starts.

Enforced by `ProgressionBoundaryTests` (contract surface, no direct steal credit, no direct bounty-bag
write outside the allowlist, both allowlists rot-checked, progression vocabulary, scanner self-tests
incl. block comments and expression-bodied members) and `MatchEventSinkTests` (one pin per emit site,
the five `ReceiveStolen` steal sites' amount, victim and credit/drain order, the execute as the sixth
steal site, no `GetChangeDetector(` in `GameManager`, the guard, the snapshot selector, and the sink
binding resolves to the guard wrapping the `MatchTracker` the `ProgressionService` listens to).

### Progression persistence

Settled 2026-09-13 (progression slice 2); extended 2026-09-15 (slice 3, two-kinds-of-line). The rules
for anything that writes or reads the progression journal.

- **JSON Lines via `JsonUtility`, two kinds of line, one file.** UTF-8 without a BOM, at
  `persistentDataPath/progression/journal.jsonl`. Append-only. No new package: there is no Cloud Save
  and no Newtonsoft in the project. A line is either a `RoundOutcome` — **no `Kind` field at all**, so
  every line slice 2 ever wrote still reads back byte-identical — or a `ProfileEvent`, which carries
  `"Kind":"profile"`. `JournalStore` reads a small `{Kind}` envelope first and dispatches; a non-empty
  `Kind` this build does not recognize is one skipped, reported line, never fatal — a downgraded build
  must survive a newer build's lines. Both types stay `JsonUtility`-shaped (`[Serializable]`, public
  fields, arrays not dictionaries): anything `JsonUtility` cannot see vanishes silently.
  `JournalLoadResult.Records` (round outcomes) and `.ProfileEvents` are separate lists, so the round
  fold's input — and its `NotEvaluable` counting — is exactly what it was before profile lines existed.
- **One journal per process.** The `-progressionDir <path>` command-line switch
  (`ProjectInstaller.ResolveProgressionDirectory`, resolved at install, no I/O) moves the journal;
  `tools/run-clients.ps1` gives each local client `Builds/Windows/progression/clientN`, so test rounds
  never reach the real journal and two processes never append to one file.
- **Memory equals disk.** `JournalStore.Append` serializes the outcome once, writes exactly that string,
  and returns the record parsed back from it; the service folds that record, never the in-memory
  object. An outcome that would not read back is refused, not written. `Append(ProfileEvent)` (slice 3)
  is the same method under a different overload — same refuse-if-unreadable guard, same
  parsed-back-and-returned result, same newline handling.
- **Every record starts on its own line.** Before writing, `Append` adds a newline if the file does not
  end with one, so a partial line from an earlier failed append stays one malformed line instead of
  swallowing the next round.
- **Schema acceptance is `1..RoundOutcome.CurrentSchemaVersion`** (`RoundOutcome.IsReadableSchema`), in
  both the loader and `ProgressionRules.Evaluate`. Below 1 is not a record; above is a newer build's.
- **The rested day is stamped, not re-derived.** `MatchTracker` stamps `RoundOutcome.LocalDay`
  (`yyyy-MM-dd`, `ProgressionCalendar.FormatDay`) in the device's zone when the round ends, and the fold
  groups rounds by that stamp, so moving the device to another zone cannot change past balances. Lines
  without a usable stamp (written before it existed) fall back to their instant's day in the current
  zone. `TimeZoneInfo.Local` is read lazily (tracker: first round end; service: `Initialize()`), never in a
  constructor, and falls back to UTC with one warning.
- **Invariant culture for every hand-formatted number or timestamp.** Timestamps are ISO-8601
  round-trip (`"o"`, UTC) via `ProgressionCalendar.FormatUtc` / `TryParseUtc`. This machine is
  es-ES, where `44.97f.ToString()` is `44,97`. `JsonUtility` itself is culture-independent; the
  journal round-trip test runs under es-ES.
- **Facts only; the wallet is derived.** The journal stores what happened (placement, banked total
  from the standings, stolen total, tallies), never a currency amount. Grain, the balance and every
  stat are refolded from the journal against the current `ProgressionConfig.asset`
  (`ProgressionLedger.Fold`, deterministic and order-independent). A config change therefore changes
  past balances: that is intended while Grain is only earned, and the first slice that lets the player
  spend Grain must journal spending as facts of its own.
- **Write before show.** A round's line is appended and flushed to disk *before* `OnProfileChanged`,
  `OnRoundAwarded` or `LatestAward` can describe it. A failed write is an `Error` + `OnFault`, no award
  and no balance change. Nothing may show a number the journal does not back. The same rule governs
  every profile event (slice 3): `TryRerollName` / `TrySelectNameplatePart` append and flush the
  `ProfileEvent` *before* `Identity` refolds and `OnIdentityChanged` raises; a failed write is
  `Error` + `OnFault(WriteFailed)`, returns `false`, and `Identity` is untouched.
- **A round that cannot be evaluated is still journaled** (it is facts; a config fix credits it on a
  later load) but earns nothing and counts toward no total; it is reported as a `Warn` + `OnFault`.
- **Recover, never lose.** A torn final line that is a complete record gets its newline written; any
  other torn tail is moved to `journal.jsonl.torn` and cut; malformed middle lines are skipped and
  reported, never rewritten. `JournalStore` never throws, it reports in its results.
- **The award is the balance delta.** `RoundAward.Grain` is what the balance moved. If the device
  clock went backwards it can differ from the round's own Grain (even be ≤ 0), so UI shows the
  "+N Grain" line only when it is positive.
- **One day definition.** `ProgressionCalendar` is the only "local calendar day" in progression; the
  rested bonus uses it and later slices must reuse it.
- **No I/O at construction or install.** `JournalStore` and `ProgressionService` take a directory and
  touch no file until `Initialize()`; tests always use a temporary directory, never the real journal.

---

## Footguns (real bugs we hit)

### `LogLevel` collides with `Fusion.LogLevel`

Any file that uses both `CluckWars.Logging` and `Fusion` namespaces and references `LogLevel` unqualified gets `CS0104: ambiguous reference`. Fix with an alias at the top of the file:

```csharp
using LogLevel = CluckWars.Logging.LogLevel;
```

Hit in `8fca391`. `FusionNetworkService` was already disambiguated with `Logging.LogLevel.Verbose` inline.

### `Fusion.Assert` collides with `NUnit.Framework.Assert`

Same shape, different types. Any EditMode test file that imports `Fusion` (to assert
on `NetworkObject` / `NetworkTransform` wiring, say) gets `CS0104: 'Assert' is an
ambiguous reference` on **every** assertion. Alias it:

```csharp
using Assert = NUnit.Framework.Assert;
```

Hit while building `ProjectConfigTests.cs` (2026-07-22).

### `ChickenClass` is `byte`-backed — can't cast `-1`

`enum ChickenClass : byte`. `(ChickenClass)(-1)` doesn't fit in a byte and throws `CS0221`. Use a separate `bool _valid` flag instead of a sentinel value.

Hit in `85a96b3`.

### `const` with platform enums

`const AndroidSdkVersions x = AndroidSdkVersions.AndroidApiLevel24` is *legal* but trips some C# compilers. Use `var` or `static readonly` for platform / Unity enums.

### Two `ProjectInstaller`s could exist

Our `CluckWars.Installers.ProjectInstaller` and a stale Zenject `OptionalExtras/IntegrationTests/ProjectInstaller`. The OptionalExtras folder has been removed. If you re-import Zenject and it comes back, delete the OptionalExtras folder again.

### Line endings

Repo is LF-only, enforced by `.gitattributes`. Unity editor on Windows + IDEs sometimes save CRLF. If you see massive "this file changed entirely" diffs, run:

```
git add --renormalize .
```

Then commit the normalization pass.

### `EditorBuildSettings` scene order

`Bootstrap.unity` must be index 0. `CluckWarsBuildMenu.ValidateScenes` warns if it's not. If Maestro accidentally re-orders, the player starts in Game scene with no class selection.

### `ChickenStatsSO` resolution can fail

`ChickenController.Spawned` resolves `_activeStats` from `ChickenClassRegistrySO`. If the registry isn't bound or has no entry for the chicken's `Class`, it falls back to the prefab's `_fallbackStats` SerializeField. If THAT's also null, `_movement` is never instantiated and the chicken can't move. There's a verbose log at FUN entry to surface this.

### Camera follow can hide motion

The closer `MatchCamera._orthoSize` is, the less screen-relative motion you'll see when moving. If a tester reports "chicken doesn't move", check whether the camera is following first.

### Spawn collision drift

Two `CharacterController`s spawned at the same XZ shove each other in collision response — the loser drifts indefinitely. Mitigations in place: spawn jitter per `PlayerId` (`MatchBootstrapper.HandlePlayerJoined`) and a degenerate-`_baseCornerDistance` guard (`MapGenerator.ComputeSpawnPoints`). Don't undo either without replacing.

### `Plane`/`MeshCollider` tunneling on Android, `primitiveDefault` renders magenta

Two related footguns hit in `MapGenerator.BuildPlane` (fixed 2026-07-23, commit `5032ae9`):

- **Ground tunneling**: a `PrimitiveType.Plane` is a flat, paper-thin `MeshCollider`. On Android's lower/more variable framerate, a `CharacterController`'s per-step movement can tunnel straight through it — chickens fell forever. Fix: use `PrimitiveType.Cube` scaled thin (e.g. `(_planeSize, 1, _planeSize)`) for a real `BoxCollider`, same pattern `CreateWall` already uses for the arena walls. Any new runtime-generated ground/floor geometry should default to Cube, not Plane.
- **Magenta materials**: `GameObject.CreatePrimitive`'s default material uses the Built-in RP Standard shader, which URP can't render (shows magenta). Any material fallback chain must bottom out in a real project material (e.g. `_groundMaterial`) — never let it fall through to the primitive's own default.

### URP pipeline assets can silently corrupt without a compile or import error

`Assets/Settings/Mobile_RPAsset.asset` (the Render Pipeline Asset for the "Mobile" quality
tier) was found zeroed out — same byte count, every byte `0x00` — in commit `22642fe`
("Add iOS build…", 2026-08-17), and stayed that way, committed, for a month (fixed
2026-09-15, see `docs/STATE.md`). Nobody noticed because the Editor defaults to the "PC"
quality tier; the corruption only surfaces the moment something switches to the Mobile
tier (an Android build, or the Quality dropdown), at which point `QualitySettings
.renderPipeline` resolves to null for that tier, Unity falls back to the Built-in RP, and
**every** URP material on screen renders `Hidden/InternalErrorShader` (solid pink) — even
though every material and shader reference is completely intact.

This is the second time a `.asset`/`ProjectSettings` file in the URP chain has drifted or
broken outside of an intentional edit — see commit `9a0b965` ("incidental URP/
ProjectSettings churn") for the first, milder case (Editor auto-touching
`DefaultVolumeProfile.asset` / `UniversalRenderPipelineGlobalSettings.asset` on ordinary
use). Treat any diff touching `Assets/Settings/*RPAsset*.asset`,
`*UniversalRenderPipelineGlobalSettings.asset`, or `ProjectSettings/GraphicsSettings.asset`
/ `QualitySettings.asset` as worth a second look, especially if it shows as a same-size
binary diff (`git show --stat`) rather than a readable YAML change.

**Guardrail**: `ProjectConfigTests.EveryQualityLevel_ResolvesToANonNullRenderPipelineAsset`
(`Assets/_Game/Scripts/Editor/Tests/ProjectConfigTests.cs`) fails if any declared Quality
Level's `QualitySettings.renderPipeline` is null or not a real `RenderPipelineAsset`. Run
the EditMode suite after any change that touches the files above, not just after
gameplay-code changes.

### `Object.Destroy` on an asset: refused in the Editor, real in a player

`Destroy` / `DestroyImmediate` on an asset (a material, texture, mesh or ScriptableObject loaded from the project)
is refused by the Editor with one log line, `Destroying assets is not permitted to avoid data loss`, and the game
carries on. A player has no such guard: the asset is unloaded and every user of it draws or reads nothing for the
rest of the session. `ArenaWarmupProxies` destroyed the wired `Fx_Particles.mat` this way; the Editor looked
fine and every chicken particle in a build had a null material (fixed in `0fd115ef`, 2026-11-13).

- **Destroy only what you created.** A helper that can return either a shared asset or a fresh instance says
  which through its signature (`ChickenVFX.BuildMaterial(out bool ownedByCaller)`), and the caller destroys only
  when it owns the object.
- **Read `Editor.log` for that line** after any change to cleanup code: in the Editor it is the only symptom.
- **A static that caches an object is cleared on `SubsystemRegistration`**, like the registries and singletons,
  so a session never inherits a reference the previous one destroyed.
- Verify a cleanup change in a player build, not only in the Editor (`tools/test-session/scenario-pc.ps1`,
  `nullMat=0` in the merged report).

---

## Asset / prefab GUID stability

- Never delete and recreate a `.cs` file via the file system without also handling the `.cs.meta`. The GUID in the meta is referenced by scene/prefab YAML.
- New scripts I (or other agents) author come with a hand-rolled `.cs.meta` containing a unique GUID. If a build fails with "script reference broken", check that the meta is committed alongside the script.
- Prefab variant inheritance: `Doppelganger.prefab` is a variant of `Chicken.prefab` with `ChickenCargo` stripped. Don't restructure the base prefab without verifying the variant still works.

---

## Assemblies (2026-11-13)

The runtime code under `Assets/_Game/Scripts` is five assemblies. Each one references only the ones to its left, so a lower layer that names an upper type no longer compiles:

`CluckWars.Core` < `CluckWars.Gameplay` < `CluckWars.Presentation` < `CluckWars.Diagnostics` < `CluckWars.App`

| Assembly | `.asmdef` in | Other folders (`.asmref`) | What goes there | Woven by Fusion |
|---|---|---|---|---|
| `CluckWars.Core` | `Logging/` | `Localization/`, `Injection/`, `Services/`, `Bootstrap/`, `Diagnostics/Shared/` | Logging, text keys, `SelfInject`, service interfaces and their `Null*` versions, the scene loader, the small diagnostics state every layer reads. References Zenject only: **no Fusion, no package**. | No (cannot reference Fusion) |
| `CluckWars.Gameplay` | `Gameplay/` (with `Session/`) | `Abilities/`, `Networking/`, `Settings/`, `Audio/`, `Balance/`, `Progression/`, `VisualData/` | The simulation: every NetworkBehaviour of the match, abilities, network input, rules, settings and audio interfaces; data definitions that only the presentation reads (`VisualData/`). | Yes |
| `CluckWars.Presentation` | `Visuals/` | `UI/`, `Input/` | Everything a player sees or touches: VFX, camera, HUD, menus, device input. | Yes (`HitFeedback`) |
| `CluckWars.Diagnostics` | `Diagnostics/` | `AbilityLab/` | Dev tools: probes, auto-test drivers, the Ability Lab. | Listed as a guard |
| `CluckWars.App` | `App/` | `Installers/` | The composition root: Zenject installers and the two concrete services that see every layer (`FusionNetworkService`, `UGSService`). | Listed as a guard |

Editor tools and the tests stay in the built-in `Assembly-CSharp-Editor` (`Scripts/Editor/`, `Assets/_Game/Editor/`); it sees the five because they are `autoReferenced`. Nothing compiles into `Assembly-CSharp` any more.

Rules:

- **Never add an upward reference** to make something compile. Move the type down, or put an interface in the lower layer and bind the implementation in an installer (`IChickenModelPresenter` is the example).
- **The weaving rule.** Fusion's IL weaver only processes assemblies named in `AssembliesToWeave` of `Assets/Photon/Fusion/Resources/NetworkProjectConfig.fusion`. A NetworkBehaviour in an unlisted assembly compiles, passes most tests, and throws "has not been weaved" at spawn. Any new assembly that references Fusion goes into that list **in the same commit** as its `.asmdef`. In batch mode a config-only change does not re-weave an assembly that is already compiled: delete `Library/Bee` first. `WeavingGuardTests` is the proof (it was checked to fail when `CluckWars.Gameplay` is removed from the list).
- **Adding a folder.** A new top-level folder under `Scripts/` compiles into `Assembly-CSharp` until it gets a `<Assembly>.asmref` (`{ "reference": "CluckWars.<Layer>" }`). Add the file, then the folder to `AssemblyLayoutTests.FolderAssembly`. A subfolder of an existing folder needs nothing.
- **No `Editor` folder inside a runtime folder.** Below an asmdef it is not editor-only: it would compile into the runtime assembly and break the player build. Editor code goes in `Scripts/Editor/`.
- **`Diagnostics/Shared/` is Core**, although it sits inside the Diagnostics folder and keeps the namespace `CluckWars.Diagnostics`. Its own `.asmref` is what keeps it out of `CluckWars.Diagnostics`.
- **A new package reference** is added to the asmdef that needs it and to `AssemblyLayoutTests.References` (the lists are pinned exactly). Core uses `overrideReferences` with `Zenject-usage.dll` (the DLL that declares `[Inject]`) as its only prebuilt DLL.
- `internal` now means "this assembly", not "the whole game". No `InternalsVisibleTo` exists; tests reach internals of the runtime assemblies only through public API.

Guards: `AssemblyLayoutTests` (folder -> assembly, exact reference lists, settings, no upward reference in the compiled DLLs, the weave list), `WeavingGuardTests`, `MissingScriptsTests`.

---

## Folder conventions

- `Assets/_Game/Scripts/Editor/` — editor-only. Unity auto-compiles into the editor assembly. Don't reference editor APIs from runtime scripts. Every other folder under `Scripts/` belongs to one of the five runtime assemblies (see "Assemblies").
- `Assets/_Game/Data/` — SO assets only (`.asset` files). Source SO `.cs` definitions live in the Gameplay assembly, in the folder of the system that owns them (`Scripts/VisualData/` for data that only the presentation reads); never in the Presentation, Diagnostics or App assemblies.
- `Assets/_Game/Resources/` — only what is loaded by name: `ProjectContext.prefab`, text, fonts, dev UI, map variants. **No general assets**.

---

## UI rules (settled 2026-06-11 — do not re-litigate)

- **All menu/screen UI is UI Toolkit**: layout in `Assets/UI/*.uxml`, styling in
  `Assets/UI/Styles/CluckWarsTheme.uss`, logic in `MenuUiController` (binds data +
  navigation only — no layout code in C#). Design source of truth: `Design/*.jsx`
  wireframes + `docs/ART.md` tokens.
- **Never build menu UI procedurally in C#** (RectTransforms/LayoutGroups from code)
  and **never generate UGUI prefabs via editor scripts** — both approaches were tried
  and failed; see `docs/UI_HANDOFF.md` for the postmortem.
- The HUD is UI Toolkit; the `MatchHud` UGUI canvas is the one leftover, to be converted
  (ruling D01c).
- **Verify UI changes visually**: with the Editor open, use Unity MCP
  `screenshot-game-view` in play mode after any UXML/USS change. UI work without a
  screenshot check is not done.
- `Assets/Resources/PanelSettings.asset` must stay `ScaleWithScreenSize` (`m_ScaleMode: 2`)
  — `ConstantPhysicalSize` re-broke mobile scaling once already (2026-06-01).

---

## Commit hygiene

- One concern per commit. Avoid "fix bug + add feature + refactor" mega-commits.
- Commit message body explains the *why*. Subject is the *what*.
- Co-authored attribution for agent contributions, one generic line whatever the model (ruling D15, 2026-11-14): `Co-Authored-By: Claude <noreply@anthropic.com>`.
- Build output is gitignored (`/Builds/`). `.gitattributes` enforces LF. `.editorconfig` keeps IDEs from re-introducing CRLF.

---

## When in doubt

- Architecture question: `docs/ARCHITECTURE.md`.
- "What does this code do today?": `git log --oneline -20` + `docs/STATE.md`.
- Build / device debugging: `docs/TESTING.md`.
- Design intent: `docs/GDD.md`, `docs/ART.md`, `docs/TDD.md`.
- Roadmap status: `docs/ROADMAP.md`.
