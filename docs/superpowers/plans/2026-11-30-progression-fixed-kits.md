# Progression on fixed kits: implementation spec and batch plan (2026-11-30)

Branch `feature/progression`. Implements Maestro's binding decisions D1a, D2a, D3a, D4a, D5b and D6b of 2026-11-30
(review page https://claude.ai/artifact/R586ZjUwtmQ1uUPojYY146, BL-275). Written by `code-architect` from the code at
`d4fb649c`; every `file:line` below was opened at that commit. Paths are relative to `Assets/_Game/Scripts/` unless
they start with `Assets/`, `docs/` or `tools/`.

**Meta-layer rule (applies to every batch).** Progression never modifies gameplay: no gameplay value, no spawn
decision, no legality rule changes. The ramp's kit lock is a menu gate only (like today's class gate,
`UI/MenuUiController.Progression.cs:254-258`); `MatchBootstrapper.ResolveLegalLoadout` is untouched by A and B.

**Rules involved.** ARCH-PRG-01..07 (`docs/ARCHITECTURE_RULES.md:900-955`), ARCH-NET-11/12/14/21, ARCH-DI-02/03,
ARCH-EVT-12 (documented exception in `GameManager.CaptureEndSnapshot`), CODE-TEXT-01..05, 09, 10, CODE-UI-01/02,
CODE-STYLE-01/08, CODE-TEST-01/06, CODE-PROC-07/08, gap G-23 (`docs/CODE_RULES.md:1488`).

---

## 0. What the code does today (the facts the plan builds on)

- One journal line = one `RoundOutcome` (`Progression/RoundOutcome.cs:19-76`), schema 1, read by JsonUtility; a
  version outside `1..CurrentSchemaVersion` is refused by the loader (`Progression/JournalStore.cs:464`) and by
  `ProgressionRules.Evaluate` (`Progression/ProgressionRules.cs:82`). JsonUtility ignores unknown fields and leaves
  missing ones at their default, so additive fields are readable both ways.
- The round edges come from `RoundAnnouncer.Tick` (`Gameplay/RoundAnnouncer.cs:53-71`), ticked from
  `GameManager.LateUpdate` (`Gameplay/GameManager.cs:246-250`); the end snapshot is
  `GameManager.CaptureEndSnapshot` (`Gameplay/GameManager.cs:267-300`) through `RoundSnapshotSelector.Select`
  (`Gameplay/RoundSnapshotSelector.cs:31-67`) and `RoundStandingsBuilder.Build`
  (`Gameplay/RoundStandingsBuilder.cs:37-65`). `MatchTracker.BuildOutcome` copies role, placement and banked total
  from the local entry (`Progression/MatchTracker.cs:237-266`).
- The winner is written by the master in `EndMatch` on the same object and in the same tick as `State = Ended`
  (`Gameplay/GameManager.cs:871-878`: `WinnerPlayer`, `WinnerCorner`, `WinnerFoodTotal`, all `[Networked]`,
  `GameManager.cs:37-41`). The bases' `FoodTotal` are other objects.
- The results panel builds its rows once, on the first frame it sees `Ended`
  (`UI/MatchOverlaysController.MatchEnd.cs:96-117`, `PopulateMatchEnd` at `:158`, `CollectStandings` at `:490`),
  i.e. at the same moment the journal snapshot is taken.
- Goals: five templates (`Assets/_Game/Data/Progression/Goals/`), rotation `GoalRotation.ForWeek`
  (`Progression/GoalRotation.cs:37-71`) shuffles the whole usable list per week, so any catalogue change re-deals
  every past week (the template's own remark says so, `Progression/GoalTemplateSO.cs:43-51`). Metrics:
  `BankedTotal, RivalsRobbed, RoundsStolenExceededBanked, ControlAbilitiesConnected, RoundsPlayed`
  (`GoalTemplateSO.cs:8-27`).
- Dailies: five in-code templates (`Progression/DailyTask.cs:46-58`), `ForDay` = hash % count (`:65-66`), so adding
  one re-deals every past day.
- Bonus Grain: `UnlocksFold.ComputeBonusGrain` (`Progression/UnlocksFold.cs:49-93`) pays goals and dailies for
  every week and day in the journal, ramp or not; it lands in `ProgressionProfile.BonusGrain`
  (`Progression/IProgressionService.cs:120`, `ProgressionService.cs:423-425`) and nothing displays it: the strip
  and the profile show `GrainBalance` only (`UI/MenuUiController.Progression.cs:145`, `UI/ProfileController.cs:396`).
  `DailyTaskView.GrainReward` is hard-wired to 0 (`UnlocksFold.cs:171`). `ProgressionUnlocks.Goals` is not read
  by any UI file (grep `Unlocks.Goals`: no hit outside `Progression/`).
- Ramp: four assets (`Assets/_Game/Data/Progression/Ramp/`): FirstCluck grants `class.warrior`; steps 2-3 grant
  nothing; OtherChickens grants Fatty, Speedy, Assassin one round apart. Advance thresholds are hard-coded
  (`Progression/RampController.cs:42-80`: bank 10, bank 20, steal 5). No step grants a kit; the menu's kit choice is
  the two perk badges on PICK YOUR BIRD (`UI/MenuUiController.PickBird.cs:90-112`, `:248-280`), the default is the
  class's signature (`UI/MenuUiController.GearUp.cs:546`, `PickBird.cs:145`). Signatures: Enforcer, Hoarder,
  Slippery, Spoiler (`Abilities/Passives/*PassiveSO.cs`, `IsSignature => true`).
- Kits (non-retired passives, `Assets/_Game/Data/Abilities/Passives/*.asset`, `Kit:` lists):

  | Kit (key) | Class | Moves |
  |---|---|---|
  | Enforcer `passive.enforcer` | Warrior | Peck, Stun, Shove, Steal |
  | Bully `passive.bully` | Warrior | Peck, Jump, Stun, Shove (+ hit-steal, `BullyPassiveSO.HitStealStun/Shove`) |
  | Slippery `passive.slippery` | Speedy | Peck, Speed, Slow, Shove |
  | Featherfoot `passive.featherfoot` | Speedy | Peck, Speed, Slow, Shove |
  | Hoarder `passive.hoarder` | Fatty | Peck, Slow Area, Egg Shell, Steal |
  | Bulwark `passive.bulwark` | Fatty | Peck, Stun, Egg Shell, Shove |
  | Spoiler `passive.spoiler` | Assassin | Hunt, Jump, Hide, Stun |
  | Thief `passive.thief` | Assassin | Steal, Jump, Hide, Slow Area |

  Steals come only from `ChickenCargo.AnnounceStolen` (`Gameplay/ChickenCargo.cs:718-724`, called at `:918`,
  `:1034`, `:1375`): Steal (`Abilities/SnatchAbilitySO.cs:111-112`), the Bully's hit-steal, the Hunt execute loot.
  A disable comes only from `ChickenMatchStats.RPC_CreditKill` (`Gameplay/ChickenMatchStats.cs:162`), i.e. Hunt
  (Spoiler only). Slow Area never reports a hit (`Abilities/AbilityBaseSO.cs:754`, `ReportsCastHits`). Deposits
  settle gradually at `DepositRatePerSecond` (`Gameplay/ChickenCargo.cs:484`, `:1078`), so a count of
  `ResourceBanked` events is not a count of trips home (this rules out a "trips" metric).
- Progression code may import only `CluckWars.Progression/Logging/Services` and may not use the words
  food/chicken/cluck (`Editor/Tests/ProgressionBoundaryTests.cs:289-300`, `:364-374`). UI names only the read
  surface; nested view types keep the allowlist small (`Progression/ProgressionUnlocks.cs:16-24`).
- Each human spawns its own chicken on its own peer, so in Shared Mode the owner is its chicken's state
  authority; the class, corner and slots are stamped in `onBeforeSpawned`
  (`Gameplay/MatchBootstrapper.cs:600-660`); bots are spawned by the master with `IsBot = true`
  (`MatchBootstrapper.cs:260-275`). Builds of different `NetworkProtocol.Version` never share a room
  (`Networking/NetworkProtocol.cs:9-19`, BL-218).

### Grain reference (sizing)

`ProgressionConfig.asset`: Participation 20, PerBank 0.4, PerSteal 1.2 capped at 12, placement 14/8/5/3,
rested x1.5 for the first 3 rounds of a day, daily bonus 15 (formula `Progression/ProgressionRules.cs:60-100`).
Examples: 4th with 6 banked = 25; 2nd with 12 banked and 3 stolen = 36; winner with 30 banked and 5 stolen = 52;
rested x1.5. A round is worth about 30-55 Grain, 25-80 with the rested bonus.

---

## 1. Journal facts (D2a) and the end-snapshot race (BL-272)

### 1.1 New fields

Schema stays **1**. All new fields are additive with a default that means "unknown", so an old line folds exactly
as before and an older build (if one ever reads a newer journal after a downgrade) still reads the line instead of
refusing it as `UnknownSchema`. Bumping to 2 would make a downgraded build drop every new line; there is nothing a
version number would buy here that the sentinels do not.

`RoundRuleset` (`Progression/RoundTypes.cs:13-23`), captured once on the Started edge:

| Field | Type | Value | Unknown |
|---|---|---|---|
| `SessionMode` | string | `"solo"` (`GameMode.Single`), `"shared_host"` (Shared and this peer is master, `GameManager.HasStateAuthority`), `"shared_guest"` (Shared, not master), `"other"` | null/empty |
| `BalanceHash` | string | `BalanceBook.Hash` (8 hex, `Balance/BalanceBook.cs:161`; baseline `5465b825`) | null/empty |

Mode and balance are facts of the rules a round is played under, so they live on the ruleset beside target and
duration. The master flag is taken at the start; a host change mid-round does not rewrite it.

`RoundStandingEntry` (`RoundTypes.cs:27-48`), one per claimed base:

| Field | Type | Value |
|---|---|---|
| `VariantKey` | string | the actor's kit key, `ChickenController.Passive?.UnlockKey` (`Gameplay/ChickenController.cs:1162`), e.g. `passive.thief`; null for an orphaned base |
| `IsAutomated` | bool | `ChickenController.IsBot` (`ChickenController.cs:343`); false for an orphaned base (bots never leave) |
| `IsGameWinner` | bool | the entry's corner equals `GameManager.WinnerCorner` |

"Variant" is the generic word progression uses for a kit (the vocabulary scan forbids gameplay words, and "kit" is
the gameplay name; "variant" says what it is to progression: a variant of a role).

`RoundOutcome` (`RoundOutcome.cs`), copied by `MatchTracker.BuildOutcome` from the local entry and the standings:

| Field | Type | Source | Unknown (old line) |
|---|---|---|---|
| `VariantKey` | string | local entry | null/empty |
| `ActorCount` | int | `standings.Entries.Length` (orphaned bases included: they were in the round) | 0 |
| `HumanCount` | int | entries with `!IsAutomated` (an orphaned base counts as a human who left) | 0 |
| `GameWinner` | int | 1 = the local entry `IsGameWinner`, 2 = not, constants `GameWinnerUnknown=0/Yes=1/No=2` on `RoundOutcome` | 0 |
| `Ruleset.SessionMode`, `Ruleset.BalanceHash` | | ruleset (already copied, `MatchTracker.cs:256`) | null |

`GameWinner` is an int, not a bool, because a bool cannot say "unknown" for old lines. D6b: the win criterion stays
`Placement == 1` everywhere (`Wins`, records, mastery); `GameWinner` is journaled only, so a stricter rule can be
derived later without new data.

### 1.2 Where each value comes from at round end

- `GameManager.CaptureRuleset` (`GameManager.cs:252-257`) adds `SessionMode` from `Runner.GameMode` and
  `HasStateAuthority`, and `BalanceHash` from an injected `BalanceBook`. `GameManager.Construct`
  (`GameManager.cs:150-161`) gains `[InjectOptional] BalanceBook balance = null` (same pattern as
  `IArenaReadiness`); `BalanceBook` is bound project-wide (`Installers/ProjectInstaller.cs:343-344`). Missing book
  = empty hash plus one Warn (it is a wiring bug: `GameInstaller.cs:29-32` already reports it).
- `GameManager.CaptureEndSnapshot` (`GameManager.cs:267-300`): the live-chicken tuple gains `variantKey`
  (`c.IsDecoy ? null : c.Passive?.UnlockKey`) and `isAutomated` (`c.IsBot`); `RoundSnapshotSelector.Select` gains a
  `winnerCorner` argument (`GameManager.WinnerCorner`) and carries `variantKey`, `isAutomated`, `isGameWinner` on
  each row; `RoundStandingsBuilder.Build` copies them onto the entry. Only the local entry's variant is relied on
  (proxies replicate the loadout, ARCH-NET-11, but nothing reads a rival's variant).
- `MatchTracker.BuildOutcome` (`MatchTracker.cs:237-266`) fills the outcome fields above.
- No fold change beyond reading the new fields (sections 2 and 3 read `VariantKey`).

### 1.3 The end-snapshot race (BL-272) and the mitigation

On a remote peer the announcer sees `State == Ended` on the frame the GameManager snapshot arrives, but a base's
`FoodTotal` is another object, and a deposit settle already in flight (`RPC_SettleDeposit`, `ChickenCargo.cs:1053`)
can land a few frames later; Shared Mode gives no cross-object atomicity (the remark at `GameManager.cs:263-266`
says so). The results panel reads the bases on the same first `Ended` frame (`MatchOverlaysController.MatchEnd.cs:112-117`),
so today both can be stale together, and fixing only one would make them disagree (BL-272's check is "journal line
equals results panel"). The winner fields do not race: they are on the GameManager, written in the same tick as
`State` (`GameManager.cs:874-878`).

**Mitigation chosen (cheapest safe): one settle window, used by both readers.**
- `RoundAnnouncer` gets `public const float EndSettleSeconds = 0.5f` and a pending-end state: on the Ended edge
  it records the unscaled time; it captures and emits `RoundEnded` on the first tick at or after
  `edge + EndSettleSeconds`, or earlier on the first tick whose state is no longer `Ended` (Debug log: "round end
  captured early, state left Ended"). `Tick` takes the unscaled time as a third argument
  (`GameManager.LateUpdate` passes `Time.unscaledTime`). Duration stays the last Active value
  (`RoundAnnouncer.cs:63-70`).
- `GameManager.Despawned` (`GameManager.cs:223-232`) calls `_roundAnnouncer?.FlushPendingEnd()` before it drops the
  announcer, so BACK TO LOBBY inside the window still records the round (if the bases are already gone the tracker
  logs its existing "local actor not in the standings" Warn, `MatchTracker.cs:185-190`).
- Batch C (which owns `MatchOverlaysController.MatchEnd.cs`) populates the panel at the same moment: first frame
  at or after `edge + RoundAnnouncer.EndSettleSeconds`, reading `RoundAnnouncer.EndSettleSeconds`, not its own
  number. Until then the overlay shows its ribbon only (layout by `ui-designer`).
- 0.5 s covers one relay round trip for the settle RPC plus a snapshot. **Residual risk:** a peer whose RTT is
  above about 400 ms can still read a stale total. The complete fix is an authoritative final-totals array written
  by the master on the GameManager in `EndMatch` and read by both the journal and the panel; it is a networked
  layout change (protocol bump). Listed as pending (P1), to be taken with the next protocol bump after batch C.
- BL-272's manual 4-client check stays open until run with this change.

### 1.4 Tests (batch A)

- `MatchEventSinkTests`: selector carries variant, automated and winner per row; an orphaned base has none; the
  winner row follows `winnerCorner`; announcer settle: no emit before `EndSettleSeconds`, one emit after, early
  emit when the state leaves Ended, `FlushPendingEnd` emits once and never twice; the existing source scan for
  `GameManager.LateUpdate` (ARCH-PRG-03) updated for the new `Tick` signature.
- `ProgressionTests` (tracker): every new outcome field filled from entry and ruleset; `HumanCount` counts
  orphans as humans and bots not at all; `GameWinner` 1/2.
- `ProgressionPersistenceTests`: a committed schema-1 line written before this change (a string literal of today's
  shape) loads, folds to the same Grain, and reads `VariantKey == null`, `GameWinner == 0`; a new line round-trips
  through `JournalStore` with every new field; a line with fields this build does not know (an extra unknown field)
  still loads (JsonUtility ignores it).

---

## 2. Kit-neutral goals, dailies and records (D4a), and ARCH-PRG-07

### 2.1 What every kit can feed (the matrix, derived from the kit table in section 0)

| Feed | Event / fact | Kits that can |
|---|---|---|
| Rounds played | `RoundEnded` | all 8 |
| Banked total | standings total (`RoundStandingEntry.ResourceTotal`) | all 8 |
| Placement / winning | standings | all 8 |
| Moves used (`AbilityTally.Casts`) | `AbilityResolved` (`Gameplay/AbilityController.cs:1413`) | all 8 |
| Hits landed (`AbilityTally.Connected`, any move) | `AbilityResolved(connected)` | all 8 (each kit has at least one move with `ReportsCastHits`: Peck, Stun, Shove, Steal) |
| Rounds as a class | `RoleKey` | every kit of that class |
| Steals (`StolenTotal`, `RivalsRobbed`, `StolenMinusBanked`) | `ResourceStolen` | Enforcer, Bully, Hoarder, Thief, Spoiler; **not** Slippery, Featherfoot, Bulwark |
| Disables (`OpponentsDisabled`) | `OpponentDisabled` | Spoiler only |
| Control hits (`ControlAbilitiesConnected`) | `Connected` on a Control-category move | not Hoarder, not Thief |

### 2.2 Verdicts on the existing content

Weekly goal templates (`Assets/_Game/Data/Progression/Goals/`):

| Template | Verdict | Why |
|---|---|---|
| `PlayRounds` (goal.play_rounds) | keep, tiers unchanged (20 -> 45, 30 -> 70) | all kits |
| `BankTotal` (goal.bank_total) | keep, tiers unchanged (100 -> 40, 150 -> 60, 200 -> 85) | all kits |
| `RobRivals` | drop (delete asset) | steal-only |
| `StolenExceedsBanked` | drop (delete asset) | steal-only |
| `LandControlAbilities` | drop (delete asset), replaced by `LandHits` (any move) | Hoarder/Thief cannot |

Dailies (`Progression/DailyTask.cs:46-58`):

| Daily | Verdict |
|---|---|
| `daily.play_a_round` | keep |
| `daily.bank_5` | keep |
| `daily.rob_2_rivals` | drop (steal-only) |
| `daily.steal_3` | drop (steal-only) |
| `daily.disable_1` | drop (Spoiler only) |

Records (`Assets/_Game/Data/Progression/Records/`):

| Record | Verdict | Class label |
|---|---|---|
| Devoted (career mastery 10) | keep | none |
| FullCoop (bank 40 in a round) | keep | none |
| TheUnbanked (win banking under 15) | keep | none |
| WholeFlock (win with every class) | keep | none |
| FeatherweightHauler (bank 30 as Speedy) | keep | already `class.speedy` |
| ThreeTimeThief (rob 3 rivals in a round) | move to a class-labelled record | `class.warrior` (both Warrior kits steal: Enforcer's Steal hits several rivals, `SnatchAbilitySO.cs:108-112`; Bully's hit-steal) |
| HighwayHen (steal 20 in a round) | move to a class-labelled record | `class.assassin` (Thief's Steal and mark, Spoiler's execute loot) |
| EmptyBeak (stolen > banked) | move to a class-labelled record | `class.assassin` |

Side effect to note: the Midnight banner unlocks from HighwayHen (`ProgressionConfig.asset`, `Banners`), so it
becomes an Assassin banner. Fatty has no class record (pending, optional).

### 2.3 The new set

New metrics, appended with explicit values so serialized assets keep theirs:
`GoalMetric.AbilitiesCast = 5, AbilitiesConnected = 6, RoundsAsRole = 7` (`GoalTemplateSO.cs:8-27`);
`RecordMetric.AbilityCasts = 6, AbilitiesConnected = 7` (`Progression/RecordDefinitionSO.cs:27-37`, read by
`RecordEngine.MetricOf`, `Progression/RecordEngine.cs:186-198`). The old members stay (values are serialized);
the matrix test forbids them in goals and dailies.

Weekly templates (normal pool, three a week; two plus a class mission in mission weeks):

| Key | Metric | Tiers (target -> Grain) |
|---|---|---|
| `goal.play_rounds` | RoundsPlayed | 20 -> 45, 30 -> 70 |
| `goal.bank_total` | BankedTotal | 100 -> 40, 150 -> 60, 200 -> 85 |
| `goal.use_moves` (new) | AbilitiesCast | 150 -> 40, 250 -> 65 |
| `goal.land_hits` (new) | AbilitiesConnected | 40 -> 45, 70 -> 70 |
| `goal.class_mission` (new, `IsClassMission`) | RoundsAsRole | 5 -> 50 |

Sizing: a player of about 20 rounds a week (banked about 10, about 12 moves and 4 hits a round) finishes one tier
of most goals; each reward is about 1-2 rounds of Grain. The per-round move and hit counts are **estimates**:
the `oracle` agent should measure casts and hits per kit per round in the simulator before batch B makes the goals
visible (pending, not a gate; tiers are data).

Dailies (all kit-neutral, each pays `DailyTaskBonus` = 15, about half a round):
`daily.play_a_round` (finish a round), `daily.bank_5` (bank 5 in one round), `daily.moves_10` (new: use moves 10
times in one round, `AbilityCasts >= 10`), `daily.hits_3` (new: land 3 hits in one round, `AbilitiesConnected >= 3`).
None touches `Placement` (the "completable while losing" ruling, `DailyTask.cs:41-45`). No class-forcing daily.

**The occasional class mission (D4a "now and then").**
- Weekly only. `ProgressionConfigSO.ClassMissionEveryWeeks` (`[Min(2)]`, shipped 4).
- `weekOrdinal = (IsoWeekStart(week) - 2024-01-01).Days / 7` (2024-01-01 is a Monday). A week is a mission week iff
  `weekOrdinal % ClassMissionEveryWeeks == 0`. With the minimum of 2 two mission weeks can never be adjacent, by
  construction, across year boundaries (the ordinal is continuous, unlike ISO week numbers).
- The class is `UnlockKeyTable.RoleKeys[(weekOrdinal / ClassMissionEveryWeeks) % RoleKeys.Count]`, so it cycles
  through every class.
- In a mission week the rotation deals two normal templates plus the mission; `GoalView` gains `RoleKey` and
  `IsClassMission`; the UI labels it "CLASS MISSION" with the class name and tint (batch B).
- Every class is unlocked by then: goals only show after the ramp (section 3), which unlocks every kit.

### 2.4 Rotation that does not re-deal the past

Chosen: **date-gated, append-only catalogue** (not journaling what was paid).
- `GoalTemplateSO` gains `ActiveFromDay` (`yyyy-MM-dd`, the Monday it starts; `Problem()` if missing or not a
  Monday) and `RetiredFromDay` (optional). `GoalRotation.ForWeek(DateTime weekStart, templates, config)` deals only
  over templates active that week, in config order, with the same seed formula as today (`GoalRotation.cs:44`).
- `DailyTask.Template` gains `ActiveFromDay`/`RetiredFromDay`; `ForDay` picks over templates active that day and
  returns **null** when none is (`UnlocksFold` then shows no daily and pays nothing).
- A template is never removed from `ProgressionConfigSO.GoalTemplates` or from `DailyTask.Templates` once shipped:
  it is retired by date. New entries are appended.
- Enforced by a committed snapshot `Editor/Tests/ProgressionCatalogueSnapshot.json` (key and `ActiveFromDay` per
  goal and daily, in order); `ProgressionCatalogueTests` fails when a shipped entry is removed, reordered or its
  `ActiveFromDay` changes, and passes when entries are appended (same pattern as `UnlockKeyManifest.json`,
  ARCH-PRG-05).
- Why not journal what was paid: a new line kind, a write path at fold time, migration and duplicate handling, for
  a currency nothing spends yet. The gate keeps the fold pure. Tier and reward edits re-price past weeks, the same
  way a `ProgressionConfig` edit re-prices round Grain today (by design, `RoundOutcome.cs:9-12`).
- **Re-baseline:** bonus Grain has never been shown to anyone, so every new and kept template and daily gets
  `ActiveFromDay = 2026-11-30` (Monday of ISO week 2026-W49; the implementer moves it to the Monday of the week
  batch A merges if that is later). Weeks and days before pay nothing; no old journal suddenly gains bonus.
- **Ramp cutoff:** goals and dailies are hidden while the ramp runs (`UnlocksFold.cs:33-37`); they now also count
  and pay only rounds after the one that completed the ramp (`RampState.CompletedAtRoundIndex`, section 3). The
  shown progress and the paid bonus read the same filtered list.

### 2.5 The kit x metric matrix test (makes ARCH-PRG-07 enforceable)

New `Editor/Tests/ProgressionKitReachTests.cs` (batch A):
1. Loads every non-retired passive from the shipped `AbilityRegistry` with its class (`AllowedClasses`) and `Kit`.
2. Derives each kit's feeds from data, never from a hand-typed table: casts = kit not empty; hits = any move with
   `ReportsCastHits`; steals = any move with `Job == Steal` or `Job == DeathMark`, or a `BullyPassiveSO` with a
   positive `HitStealStun/Shove/Slow` whose job is in the kit; disables = any move with `Job == DeathMark`;
   control hits = any Control-category move with `ReportsCastHits`. Banked, rounds, placement and rounds-as-class
   are always fed.
3. Canary (the test is not blind): at least one kit lacks steals, at least one kit has disables, every kit has hits.
4. Maps every `GoalMetric` and `RecordMetric` to a feed with an exhaustive switch (an unmapped new metric fails).
5. Asserts: every active goal template's metric and every active daily's conditions are fed by **every** kit;
   every record whose conditions need a non-universal feed has a `RoleKey` and is fed by **every** non-retired kit
   of that class; the ramp's steps 1-3 objectives (bank, bank, steal) are fed by every kit unlocked at that step.
6. ARCH-PRG-07 becomes "Make every goal and daily task reachable by every kit; a kit-bound record names its class
   and every kit of that class can earn it", status CURRENT, enforced by this test (librarian).

---

## 3. Ramp with kits (D1a)

### 3.1 Design

The ramp keeps gating classes and now also gates kits: a class opens on its signature kit, and each other kit opens
one at a time. Advance thresholds stay as they are (`RampController.cs:44-46`).

| Step (asset, new stable key) | Grants on entry | Clears when |
|---|---|---|
| 1 FirstCluck `ramp.first_cluck` | Warrior + `passive.enforcer` | 10 banked in total |
| 2 GettingRobbed `ramp.getting_robbed` | `passive.bully` | 20 banked in total |
| 3 YourLoadout `ramp.your_loadout` | nothing | 5 stolen in total (both Warrior kits steal) |
| 4 OtherChickens `ramp.other_chickens`, sequential | Fatty+Hoarder, then Fatty+Bulwark, then Speedy+Slippery, then Speedy+Featherfoot, then Assassin+Spoiler, then Assassin+Thief | each entry opens after one round **with the previous entry's kit**; the ramp completes after one round with Thief |

Step 4 introduces one kit per round, so the player tries each new kit once. A fresh profile reaches "complete"
after about 8-10 rounds (2-4 Warrior rounds for steps 1-3, then 6). This is a decision taken here; see open
question 1.

**Legacy rounds.** A round with an empty `VariantKey` (written before batch A) satisfies an entry by its role
alone. A profile that finished the old ramp (one round each as Fatty, Speedy, Assassin) is therefore still complete,
and nobody is re-locked.

### 3.2 Code and data changes (batch A, pure fold)

- `RampStepSO` (`Progression/RampStepSO.cs:27-56`): add `_key` (fill-once like `GoalTemplateSO`, shape
  `ramp.[a-z0-9_]+`); replace `RoleKeysGranted`/`GrantRolesSequentially` with `Grants: RampGrant[]`
  (`[Serializable] struct RampGrant { string RoleKey; string VariantKey; }`) and `Sequential`.
  `AbilityKeysGranted` stays and stays empty (ARCH-PRG-06). The four assets are rewritten in the same commit.
- `RampController.Fold` (`RampController.cs:54-123`): grants roles and variants; the sequential match rule is
  `round.RoleKey == entry.RoleKey && (round.VariantKey empty || round.VariantKey == entry.VariantKey)`; returns
  `RampState.UnlockedVariantKeys` and `CompletedAtRoundIndex` (index in the input list of the round that completed
  the ramp, -1 while running).
- `ProgressionUnlocks.RampView` (`Progression/ProgressionUnlocks.cs:43-86`): `StepKey`, `IsVariantUnlocked(key)`
  (true once complete), `PendingRoleKey`/`PendingVariantKey` (the next sequential entry, for the objective line).
  `UnlocksFold.BuildRampView` fills them.

### 3.3 Menu (batch B)

- Where the kit is chosen: the two perk badges on PICK YOUR BIRD (`MenuUiController.PickBird.cs:248-280`); GEAR UP is
  read-only in fixed mode (`MenuUiController.GearUp.cs:164-185`, `:252`).
- A locked kit's badge gets `cw-perk-badge--locked`, the existing lock label (`UiKeys.RampLocked`,
  `MenuUiController.Progression.cs:156`) and stays tappable; a tap refuses with a shake and the message in
  `#PerkDetail` on PICK YOUR BIRD itself (closes the "refusal lands on GEAR UP" half of BL-270): "Unlocks at
  {step}: {objective}".
- `IsVariantLocked(passive) => RampGatesAnything && !Ramp.IsVariantUnlocked(passive.UnlockKey)`, same fail-open and
  same dev bypass as classes (`MenuUiController.Progression.cs:254-258`: `AutoTestBypassRamp` with dev tools only).
- `DefaultPassiveFor` returns the signature (`GearUp.cs:546`), which the ramp always opens first (test). A class
  whose remembered kit is locked falls back to its signature.
- `TryGetLastSetup` (`UI/MenuUiController.cs:539-560`) also refuses a stored setup whose kit is locked.
- BL-269: an objective line on PICK YOUR BIRD under the tiles: "Step {n} · {step}: {objective}"; for step 4 the
  objective names the pending kit and class. Hidden once the ramp is complete.
- A fresh playtest device sees: Warrior open with Enforcer selected, Bully badge locked, the three other class
  tiles locked, the objective line "Step 1 · First Cluck: bank 10 food in total". Goals, daily and bonus are hidden
  until the ramp completes.

### 3.4 ARCH-PRG-06 after the change

New wording (librarian): "Gate classes and their kits only with the onboarding ramp; a class opens on its
signature kit and each other kit opens one at a time; a ramp step grants no ability key." Tests:
- batch A (`ProgressionRampGoalsTests`): fresh profile = Warrior + Enforcer only; step 2 adds Bully; step-4 chain
  opens one kit per round with the previous kit; a round with the wrong kit of the right class does not advance;
  legacy rounds complete the chain by role; `CompletedAtRoundIndex`; `ShippedRampSteps_HasExactlyFourSteps` stays;
  `RampStepStructuralTests` (string keys only) stays.
- batch A (`ProgressionKitReachTests`): the shipped ramp grants every non-retired kit exactly once, each with its
  own class, and each class's first granted kit is its signature.
- batch B (`RampDeckLockTests`): `EveryShippedRampStep_GrantsNoAbilityKeys` stays; new: a locked kit badge shows the
  lock and refuses; the signature default is never locked; `TryGetLastSetup` refuses a locked kit; the auto-test
  bypass opens kits too; existing class tests stay.

---

## 4. Bonus Grain and goals visible (D3a)

- **Number.** `ProgressionProfile.TotalGrain => GrainBalance + BonusGrain` (`Progression/IProgressionService.cs:87-121`),
  the one home of the sum. Shown in the main-menu identity strip (`MenuUiController.Progression.cs:144-145`), the
  profile's career grid (`ProfileController.cs:396`). `GrainBalance` and `BonusGrain` keep their meaning.
- **Results.** `RoundAward` gains `BonusGrain` = `TotalGrain` after the round minus before (clamped at 0, a negative
  is logged as a bug), computed in `ProgressionService` where the award is made (`ProgressionService.cs:298`); a
  constructor overload with `bonusGrain = 0` keeps old call sites compiling. The results line shows
  "+{n} Grain" and, when positive, "+{bonus} bonus" (rendered by batch C, which owns the results file; keys added by B).
- **Goals block.** On PROFILE, a "THIS WEEK" section above records: the week's goals, each with name, progress bar
  (`Progress`/`Target`), reward, a done chip when completed, the class-mission label and class tint when
  `IsClassMission`, and the refresh day ("New goals on {day}", never a countdown, `GoalRotation.cs:9-13`). Hidden
  while the ramp runs (`Goals` is empty then). In the lobby, the daily card (`Assets/UI/Lobby.uxml:71`) shows its
  reward chip ("+15 Grain", from `DailyTaskView.GrainReward`, now `config.DailyTaskBonus`) and a one-line
  "Week: {done}/{count} goals" that opens PROFILE.
- **Daily reward.** `UnlocksFold.BuildDailyTask` (`UnlocksFold.cs:156-172`) passes `config.DailyTaskBonus` (batch A).
- **Refresh (BL-271).** `IProgressionService.RefreshIfDayChanged()`: the service remembers the local day the
  current `Unlocks` were built for; when the day differs it rebuilds `Unlocks` and raises `OnUnlocksChanged`. Called
  from `RefreshDailyTaskCard` (lobby open, `MenuUiController.Coop.cs:267`) and `ShowProfile`
  (`MenuUiController.Progression.cs:86`). No timer.
- **Done glyph (BL-269).** The `✓` (`MenuUiController.Progression.cs:333`) is not in LilitaOne; replaced by a
  `cw-done-chip` label with `UiKeys.ProgressDone` ("DONE"), used by the daily card and the goals block.
- **Text (CODE-TEXT-01..05, G-23).** Batch B moves every progression literal in the files it owns to `UiKeys` +
  `Assets/_Game/Resources/Text/UiText.csv`: `" GRAIN"` (`Progression.cs:145`), the daily name/desc, the goal and
  ramp text, and every literal in `ProfileController.cs` ("NO TITLE", "ALL", "WHILE LOSING", "EARNED", "BEST {n} OF
  {target}", career labels, `:200-420`). Content keys are resolved in UI by a new `UI/ProgressionText.cs`: a table
  from a progression stable key (`goal.*`, `daily.*`, `ramp.*`, `record.*`) to `UiKeys` constants (name, desc,
  title), formatted with named args (`{n}`, `{cls}`, `{kit}`, `{step}`). Progression stays free of
  `CluckWars.Localization` (the import allowlist); the asset prose fields stay as editor labels and fallback.
  `UiTextTests` scans gain `MenuUiController.Progression.cs`, `ProfileController.cs`, `ProgressionText.cs` and
  `Profile.uxml`. The results-line literal (`MatchOverlaysController.MatchEnd.cs:93-94`) moves in batch C.
  Whatever B does not touch stays on BL-268.
- **Record class label.** `ProgressionIdentity.RecordView` gains `RoleKey` (batch A, `IdentityFold`); the profile
  shows "{class} only" on a class-labelled record (batch B).
- Wording for kids by `narrative-designer` before B is coded (it cannot write files; it returns the csv rows).

---

## 5. Nameplate on the network (D5b), batch C

### 5.1 Options considered

| Option | Verdict |
|---|---|
| A. `[Networked]` strings on the human's own chicken, set in `onBeforeSpawned` | **chosen** |
| B. An RPC broadcast at spawn | rejected: late joiners miss it unless re-sent; more code; still a protocol bump |
| C. UGS Lobby player data | rejected: exists only on the UGS lobby path, not LAN or the in-match waiting room |

Not costly to reverse: a later protocol bump removes it. The authority is unambiguous: in Shared Mode each human
spawns its own chicken (`MatchBootstrapper.cs:600`, `player == runner.LocalPlayer`), so the writer is the owner,
the only state authority of that object, writing in `onBeforeSpawned` (ARCH-NET-12). No RPC, no master involvement.

### 5.2 Design

- **Data.** `ChickenController` becomes `partial` (CODE-STYLE-08) with a new `Gameplay/ChickenController.Plate.cs`:
  `[Networked] NetworkString<_32> PlateName { get; private set; }` and
  `[Networked] NetworkString<_32> PlateTitleKey { get; private set; }`, plus
  `internal void StampPlate(string name, string titleKey)` callable only from `onBeforeSpawned`. Name at most 24
  ASCII chars (`Progression/ProfileEvent.cs:31`), title key = a record key (longest shipped: 27,
  `record.featherweight_hauler`; a test pins every record key at 32 or less). No emblem or banner (D5b: name +
  title). About 264 bytes of state per chicken, replicated once.
- **Path to the spawner without crossing ARCH-PRG-01.** Gameplay may not read `IProgressionService`. A new UI-side
  `UI/PublicPlateBridge.cs` (UI may read the read surface) subscribes to `OnIdentityChanged` and writes
  `ISessionSelectionService.PublicPlateName` / `PublicPlateTitleKey` (plain strings, new on
  `Gameplay/Session/ISessionSelectionService.cs` and `SessionSelectionService.cs`): the composed plate's `Name` and
  `TitleKey` (`ProgressionIdentity.Nameplate`, already refuses an unearned title, `NameplateComposer`), or empty
  strings while progression is not ready. Bound `NonLazy` in `ProjectInstaller` (ARCH-DI-02).
  `MatchBootstrapper.HandlePlayerJoined`'s `onBeforeSpawned` (`MatchBootstrapper.cs:635-660`) calls
  `StampPlate(selection.PublicPlateName, selection.PublicPlateTitleKey)`. The bot path (`:260-290`) never does.
- **When.** Once, at spawn; the plate does not change during the session (a title earned mid-session shows from the
  next session). Late joiners get it with the object's state.
- **What a rival sees (display rule, one pure function `MatchStandings.PlateLabel`, UI):** local -> "You" (unchanged);
  bot -> its bot name (unchanged, plate ignored); human with a showable name -> that name, else today's "P{n}" tag
  (`UI/MatchStandings.cs:68-77`). Title: the receiver resolves `PlateTitleKey` against its own records
  (`IProgressionService.Identity.Records`, via B's `ProgressionText`) and shows nothing when the key is unknown,
  progression is not ready, or the key is empty.
- **Showable name (privacy and injection).** Names are generated, never typed (`Progression/NameGenerator.cs:12-16`),
  and no account or real name exists anywhere. A peer could still send any string, so the receiver shows a name
  only if `NameGenerator.IsGenerated(name)` holds (new: an adjective and a noun from the receiver's own lists, `#`,
  four digits); exposed to UI through a new contract type `Progression/PublicNameplateRules.cs`
  (`IsShowableName`), added to the UI surface allowlist in `ProgressionBoundaryTests`. Titles are keys, so no
  free text ever crosses the wire.
- **Older builds.** `NetworkProtocol.Version` 3 -> 4 (ARCH-NET-21) in the same commit; builds of 3 and 4 never
  share a room, so "an older peer" cannot occur. Progression off on the sender (journal unreadable) = empty plate =
  "P{n}" for rivals.
- **UI.** In-match waiting room seats (`UI/MatchOverlaysController.Lobby.cs:234`) and results podium and rows
  (`MatchOverlaysController.MatchEnd.cs`, rows built from `CollectStandings` `:490-505`) show name and, under it,
  the title (small, secondary colour; `ui-designer` styles `Assets/UI/MatchOverlays.uss`). The in-world
  `Visuals/ChickenNameplate.cs` and THE COOP (pre-session) are unchanged (open question 2).

### 5.3 Tests (EditMode)

- `PublicNameplateRulesTests`: every generated pair is showable; strings with spaces, unknown words, wrong digit
  count, non-ASCII, over 24 chars, empty are not.
- `MatchStandingsPlateTests`: the label rule's four cases; a title shows only when resolvable.
- `ChickenPlateSourceTests` (source scan): `StampPlate` is called only inside `HandlePlayerJoined`'s
  `onBeforeSpawned`; never in `TrySpawnBots`; no `[Rpc]` names a plate; the plate properties have private setters.
- `PublicPlateBridgeTests`: writes name and title key when ready, empties when not, follows `OnIdentityChanged`.
- `NetworkProtocolTests`: fingerprint and `Version == 4`.
- `ProgressionBoundaryTests`: UI surface allowlist gains `PublicNameplateRules`; gameplay surface unchanged.
- Every shipped record key fits `NetworkString<_32>`.

### 5.4 Manual 2-client check

`tools/run-clients.ps1` with two Windows clients and two `-progressionDir` profiles (one with a rolled name and an
earned title, one fresh), plus solo bots on the host: (1) F1 HUD shows `proto=p4` on both; (2) the waiting room
seat of each shows the other's generated name and title; (3) a bot keeps its bot name; (4) finish a round: the
results podium and rows show the same; (5) the fresh client (no title) shows its name only; (6) a client launched
with an unreadable progression directory shows as "P{n}" to the other; (7) a third client joining mid-round sees
both names. Also the BL-272 check (section 1.3): each client's journal line matches its results panel.

---

## 6. Batches

Strictly sequential: **A -> B -> C**. B reads A's view fields and metrics; C reads B's `ProgressionText` and keys.
No file is touched by two batches. Each batch ends with its gate, then `code-architect` review (C also
`qa-reviewer`), then `librarian` docs upkeep, then `docs/STATE.md` and housekeeping.

Gate common to all: EditMode suite in batch mode (TestRunnerApi from `script-execute`, or `unity test`) with
`scriptCompilationFailed` checked first; no new failure against the 2026-11-30 baseline (4892/4896; the two known
failures are BL-273). Every brief built with `prompt-master` (CODE-PROC-07/08). Implementers run on `sonnet`.

### Batch A: journal facts, end settle, kit-neutral content, ramp fold with kits, matrix test

Specialist: `senior-dev` (sonnet). Can be implemented in two commits (A1 journal + settle; A2 content + ramp fold +
matrix), same owner.

Files (owned by A only):
- `Progression/RoundOutcome.cs`, `Progression/RoundTypes.cs`, `Progression/MatchTracker.cs`
- `Gameplay/GameManager.cs`, `Gameplay/RoundAnnouncer.cs`, `Gameplay/RoundSnapshotSelector.cs`,
  `Gameplay/RoundStandingsBuilder.cs`
- `Progression/GoalTemplateSO.cs`, `Progression/GoalRotation.cs`, `Progression/DailyTask.cs`,
  `Progression/RecordDefinitionSO.cs`, `Progression/RecordEngine.cs`, `Progression/UnlocksFold.cs`,
  `Progression/ProgressionUnlocks.cs`, `Progression/RampController.cs`, `Progression/RampStepSO.cs`,
  `Progression/ProgressionConfigSO.cs`, `Progression/IdentityFold.cs`, `Progression/ProgressionIdentity.cs`
- `Assets/_Game/Data/Progression/ProgressionConfig.asset`, `Goals/*.asset` (+ new `UseMoves`, `LandHits`,
  `ClassMission`; delete `RobRivals`, `StolenExceedsBanked`, `LandControlAbilities` and their `.meta`),
  `Ramp/*.asset` (4), `Records/ThreeTimeThief.asset`, `Records/HighwayHen.asset`, `Records/EmptyBeak.asset`
- Tests: `Editor/Tests/MatchEventSinkTests.cs`, `ProgressionTests.cs`, `ProgressionPersistenceTests.cs`,
  `ProgressionRampGoalsTests.cs`, `ProgressionIdentityTests.cs` (if the RecordView change needs it), new
  `ProgressionKitReachTests.cs`, new `ProgressionCatalogueTests.cs` + `ProgressionCatalogueSnapshot.json`

Constraints: keep the signatures of `UnlocksFold.Build` and `UnlocksFold.ComputeBonusGrain` (the service in B
calls them); no UI file; no networked property or RPC; progression vocabulary (variant, actor, role).
Rules: ARCH-PRG-01/03/05/06/07, ARCH-EVT-12 (exception stays documented), ARCH-DI-03, CODE-STYLE-01.
Gate: common gate + the tests of sections 1.4, 2.5, 3.4 (A part) green; `git grep -n "AbilityKeysGranted:" --
Assets/_Game/Data/Progression/Ramp` all `[]`.
Docs (librarian): ARCH-PRG-06 rewrite and tests, ARCH-PRG-07 adopted with its test, ARCH-PRG-03 (announcer settle),
FILE_STRUCTURE (new tests, removed goal assets).

### Batch B: menu kit lock, bonus and goals visible, text

Specialists, in order: `narrative-designer` (wording for goals, dailies, ramp steps incl. step-4 template, records'
names/descs/titles, profile labels, "CLASS MISSION", "DONE", "+{n} Grain", "+{n} bonus"; returns csv rows);
then `senior-dev` (code, csv, tests) with `ui-designer` for UXML/USS; screenshots through the MCP (CODE-UI-02).

Files (owned by B only):
- `Progression/IProgressionService.cs`, `Progression/ProgressionService.cs`
- `UI/MenuUiController.Progression.cs`, `UI/MenuUiController.PickBird.cs`, `UI/MenuUiController.cs`,
  `UI/ProfileController.cs`, new `UI/ProgressionText.cs`
- `Localization/UiKeys.cs`, `Assets/_Game/Resources/Text/UiText.csv` (including the two results keys C uses)
- `Assets/UI/Profile.uxml`, `Assets/UI/Lobby.uxml`, `Assets/UI/CharacterSelectClass.uxml`,
  `Assets/UI/Styles/Profile.uss`, `Assets/UI/Styles/CluckWarsTheme.uss`
- Tests: `Editor/Tests/RampDeckLockTests.cs`, `Editor/Tests/UiTextTests.cs`, new `ProgressionTextTests.cs`
  (every shipped goal/daily/ramp/record key has a row; placeholders match `[UiArgs]`), new
  `ProgressionDisplayTests.cs` (`TotalGrain`, `RoundAward.BonusGrain`, `RefreshIfDayChanged` with a fake clock,
  no `✓` in UI code)

Rules: ARCH-PRG-01 (UI reads the read surface only), ARCH-PRG-06, CODE-TEXT-01..05/09/10, CODE-UI-01/02/04/06,
BL-268 (partial), BL-269, BL-270 (refusal surface; the mastery-ring overlap only if `ui-designer` fixes it in the
same tiles), BL-271.
Gate: common gate + `UiTextTests` with the widened scans + screenshots of PICK YOUR BIRD (locked Bully badge,
refusal in `#PerkDetail`, objective line), PROFILE (goals block with a class mission, done chip, total Grain), lobby
daily card with reward, at phone and PC size.
Docs (librarian): G-23 narrowed (what remains: results line until C, asset prose fallback), CODE-TEXT-02/03 scan
lists, ARCH-PRG-06 test names, FILE_STRUCTURE (`ProgressionText.cs`, new tests).

### Batch C: nameplate on the network, results line, panel settle

Specialists: `senior-dev` (sonnet); `ui-designer` for the seat and row title line; review by `qa-reviewer` (opus,
networking diff) before signoff; then the manual check of section 5.4 run from the main session.

Files (owned by C only):
- `Gameplay/ChickenController.cs` (add `partial` only), new `Gameplay/ChickenController.Plate.cs`,
  `Gameplay/MatchBootstrapper.cs`, `Gameplay/Session/ISessionSelectionService.cs`,
  `Gameplay/Session/SessionSelectionService.cs`, `Networking/NetworkProtocol.cs`
- `Progression/NameGenerator.cs` (`IsGenerated`), new `Progression/PublicNameplateRules.cs`
- new `UI/PublicPlateBridge.cs`, `Installers/ProjectInstaller.cs`, `UI/MatchStandings.cs`,
  `UI/MatchOverlaysController.Lobby.cs`, `UI/MatchOverlaysController.MatchEnd.cs` (names and titles; populate at
  `edge + RoundAnnouncer.EndSettleSeconds`; the "+{n} Grain" literal at `:93-94` to B's key; "+{bonus} bonus")
- `Assets/UI/MatchOverlays.uxml`, `Assets/UI/MatchOverlays.uss`
- Tests: `Editor/Tests/NetworkProtocolTests.cs`, `Editor/Tests/ProgressionBoundaryTests.cs`, new
  `PublicNameplateRulesTests.cs`, `MatchStandingsPlateTests.cs`, `ChickenPlateSourceTests.cs`,
  `PublicPlateBridgeTests.cs`; any existing test that constructs `MatchStandings.Entry` and breaks

Rules: ARCH-NET-11/12/14/21, ARCH-PRG-01, ARCH-DI-02/03, CODE-STYLE-08, CODE-TEXT-01..03, CODE-TEST-06.
Gate: common gate + `NetworkProtocolTests` + the section 5.4 manual check (2 clients) + BL-272 (4 clients,
`tools/test-session/scenario-4seat.ps1 -progressionDir`). Any Unity prefab or scene edit is not expected (the plate
lives on the existing `ChickenController`).
Docs (librarian): ARCH-NET-21 (version 4 and what it carries), ARCH-PRG-01 (UI allowlist gains
`PublicNameplateRules`), G-23 (results line closed), FILE_STRUCTURE (new files); `docs/TESTING.md` the two-client
plate check.

### Dependencies

- B needs from A: `GoalView.RoleKey/IsClassMission`, `DailyTaskView.GrainReward`, `RampView.StepKey/
  IsVariantUnlocked/PendingRoleKey/PendingVariantKey`, `RecordView.RoleKey`, the new content keys.
- C needs from A: `RoundAnnouncer.EndSettleSeconds`; from B: `ProgressionText` (title resolution) and the results
  keys in `UiText.csv`, `RoundAward.BonusGrain`.

---

## 7. Decisions taken in this plan (no confirmation asked)

1. Schema stays 1 with "unknown" sentinels instead of a bump (old builds keep reading new lines).
2. "Variant" is progression's word for a kit (vocabulary scan); mode and balance hash live on the ruleset.
3. BL-272: one 0.5 s settle window shared by journal and panel; the authoritative final-totals array is pending.
4. Dropped RobRivals, StolenExceedsBanked, LandControlAbilities (assets deleted; git keeps them) and three dailies;
   moved three steal records to a class label (Warrior, Assassin, Assassin).
5. New neutral metrics are moves used and hits landed; no "trips home" (deposits settle gradually).
6. Rotation: date-gated append-only catalogue with a snapshot test, not a journal of payouts; re-baselined at
   2026-11-30 so no past week pays retroactively; goals count only rounds after the ramp completed.
7. Class mission: weekly only, every 4th week, cycling classes; no class-forcing daily.
8. Ramp: step 4 opens one kit per round with the previous kit; legacy rounds satisfy kit entries by role.
9. Nameplate: name + title key only, on the owner's chicken, set once at spawn, validated on the receiver; shown in
   the waiting room and the results, not in-world; protocol 4.
10. File ownership forced two moves away from the task's grouping: the ramp *fold* is in A (it shares
    `UnlocksFold.cs` with goals), and the results screen (bonus suffix, settle) is in C (it owns
    `MatchOverlaysController.MatchEnd.cs`).

## 8. Pending (optional, not in any batch)

- Authoritative final totals on the GameManager (removes the residual BL-272 risk; protocol bump).
- `oracle` measurement of moves and hits per round per kit, to tune the two new goals and dailies.
- A Fatty class record; more neutral weekly templates (the normal pool has four).
- The plate in the in-world `ChickenNameplate` and in THE COOP; refreshing the plate mid-session.
- Mastery per kit (DQ4); the rest of BL-268 (asset prose fallback fields).

## 9. Open questions for Maestro

1. Ramp length: step 4 now asks one round with each of the six non-Warrior kits (about 8-10 rounds to finish the
   ramp). Keep, or open each class's second kit without a forced round?
2. Rivals' generated names: waiting room and results only (planned), or also above the chicken in the arena?
3. Class mission every 4th week: right rhythm?
