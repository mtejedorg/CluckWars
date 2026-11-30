# Progression: pending items after batches A to C (plan, 2026-11-30)

Branch `feature/progression`, HEAD `f28c6275`. Follows `docs/superpowers/plans/2026-11-30-progression-fixed-kits.md`.
Inputs: Maestro's answers D7a, D8a, D9a (2026-11-30); `docs/STATE.md` "Progression on develop"; BL-236, 238, 240, 241, 244 to 249.
Nothing here was run: no Unity, no tests. Every code claim carries its file and line as read at `f28c6275`.
Paths are relative to `Assets/_Game/` unless they start with `docs/` or `Assets/UI/`.

D8a (rivals' names only in the waiting room and results) and D9a (class mission every 4th week, next to the other
weekly goals) are already as built (`docs/STATE.md` D5b, D4a). No work.

---

## 1. D7a: the player chooses the next kit, classes alternate

### 1.1 Today

- Step 4 (`Data/Progression/Ramp/OtherChickens.asset`, `Sequential: 1`) lists six grants in a fixed order:
  Hoarder, Bulwark, Slippery, Featherfoot, Spoiler, Thief.
- `RampController.Fold` opens `Grants[0]` on entry and each next grant only after a round matched the previous one
  (`Scripts/Progression/RampController.cs:137-157`); the ramp is complete when a round matches the LAST grant
  (`:215-222`). The one kit to play next is `PendingRoleKey` / `PendingVariantKey` (`:152-156`).
- The menu names that one kit in the objective (`Scripts/UI/MenuUiController.Progression.cs:332-339`) and tells every
  other locked kit to wait for it (`:353-360`). Fatty opens first, then Speedy, then the Assassin: the player never chooses.
- The ramp state is never stored: it is folded from `ProgressionLedger.EvaluableRounds` on every read (`RampController.cs:6-11`).

### 1.2 Decision: the round is the choice (no new journal fact)

A kit "on offer" is open and marked NEW. The player chooses by playing a round with it. Nothing is written when he
taps; the journalled round (class plus kit, since batch A) is the fact, so the ramp stays a pure fold of the rounds.

**The rule (step 4 only; steps 1 to 3 do not change).** Per class, the step's grants keep their asset order
(signature first: Hoarder, Slippery, Spoiler are `IsSignature`, `Scripts/Abilities/Passives/HoarderPassiveSO.cs:31`,
`SlipperyPassiveSO.cs:37`, `SpoilerPassiveSO.cs:37`).

1. **Claimed.** A grant is claimed when any round matches it. The match is today's `PlayedSet.Matches`, unchanged
   (`RampController.cs:246-251`): same class and same kit, or same class with no kit recorded (a line from before batch A,
   which therefore claims every kit of its class). Win, loss, mode and placement do not matter.
2. **Last class.** `claimedAt[g]` is the index of the first round that matched grant `g`. The last class is the class of
   the claimed grant with the highest `claimedAt` (a tie, only possible with a kit-less legacy round, goes to the later
   grant in asset order). No claim yet: no last class.
3. **On offer.**
   - The first grant of every class is on offer from the moment step 4 starts ("classes first", D1a).
   - A later grant of a class is on offer when the grant before it in that class is claimed AND
     (its class is not the last class OR no other class has an unclaimed grant on offer).
4. **Open** = claimed or on offer. **Complete** = every grant of the step is claimed.

What this gives: on entering step 4 the player sees three NEW birds, one per class (Hoarder, Slippery, Spoiler) and
picks any. After each round the class he just played is held back for one round, so the next NEW second kit always
comes from another class; when only one class has kits left, its kit is offered at once. Always six rounds, never a dead end.

Example: Slippery, then offers are Hoarder and Spoiler (Featherfoot waits); Spoiler, then Hoarder and Featherfoot (Thief
waits); Hoarder, then Featherfoot and Thief (Bulwark waits); Thief, then Featherfoot and Bulwark; Bulwark, then Featherfoot alone; done.

**Properties to pin in tests.**
- Deterministic: the result depends only on the round list and the asset. Claims are order-free (as today); only rule 2 reads order.
- Monotonic: an open kit never closes. A first grant is always on offer; a later grant is on offer only while its class
  is not the last class, and its class can become the last class only by claiming that very grant. So `EnsureSelectedKitOpen`
  (`MenuUiController.Progression.cs:429-441`) and `TryGetLastSetup` (`Scripts/UI/MenuUiController.cs:549`) need no change.
- A round with a kit that was not on offer (only reachable with the dev bypass) still claims it. Chosen over a strict
  "only if it was on offer" rule because legacy kit-less rounds need the lenient form anyway and it keeps the proof above simple.

**Old journals.**
- A profile that walked the fixed chain has a round for every kit: all claimed, complete, and the completing round is
  the same one (the Thief round), so `CompletedAtRoundIndex` and the bonus Grain derived from it do not move.
- A kit-less legacy profile (one round per class) stays complete at the same index
  (`ProgressionRampGoalsTests.Fold_LegacyRoundsWithNoKit...`, `Scripts/Editor/Tests/ProgressionRampGoalsTests.cs:456-463`).
- Within the new rule an open kit never closes. A journal written between batch A (`38c2a169`) and the offers change
  (`f80696dd`) that was mid-step-4 can lose its pending second kit for one round (dev machines only); pinned by
  `ProgressionRampGoalsTests.Fold_AJournalMidWayThroughTheOldFixedChain_...`.
- One real difference: "complete" was "a round matches the last grant" and becomes "every grant claimed". A dev journal
  that reached the Thief through the bypass without the other kits is no longer complete. No released build ever had
  progression, so this touches dev machines only.
- Schema stays 1. No new line kind, no new field.

### 1.3 Code changes

`Scripts/Progression/RampController.cs`
- `Fold`: replace the sequential block (`:137-157`) with rules 1 to 3. Track `claimedAt` per grant in the existing
  round loop (`:103-116`).
- `IsComplete` (`:215-222`): every grant of the last usable step matched, not only the last one. It stays monotonic,
  so the `completedAt` prefix logic (`:112-115`) is kept as is.
- `RampState`: remove `PendingRoleKey` / `PendingVariantKey`; add `OfferedGrants` (`IReadOnlyList<RampGrant>`, asset
  order, open and not yet claimed; empty outside step 4 and when complete). `ChainDone` = claimed count, `ChainTotal` = grant count.
- Rewrite the "Matching a round" remark (`:72-78`): claims are order-free, the alternation reads the first-match index.

`Scripts/Progression/RampStepSO.cs`: keep the serialized field `Sequential` (no asset format change); rewrite its
tooltip (`:325-329`) and the class remark (`:291-297`) to the new meaning. Renaming it was rejected: a rename buys
nothing a player sees and costs a `FormerlySerializedAs` plus a hand-edited asset with no Editor to check it.

`Scripts/Progression/ProgressionUnlocks.cs` (`RampView`, `:24-87`): remove `PendingRoleKey` / `PendingVariantKey`;
add `OfferedVariantKeys`, `IsVariantOffered(key)`, `IsRoleOffered(roleKey)`. `Scripts/Progression/UnlocksFold.cs:146-147` passes them.

`Scripts/UI/MenuUiController.Progression.cs`
- `RampObjectiveText` (`:332-339`): while kits are on offer, the new row `progression.ramp.offer.objective`.
- `KitLockedMessage` (`:353-360`): while kits are on offer, the new row `progression.locked.kit.wait`.
- Delete `PendingKitLabel` (`:303-304`). `KitLabel` stays (kit names in other messages).
- Class tile, top-left slot: see 1.4.
- `RampGatesAnything` (`:274-275`), `IsClassLocked`, `IsVariantLocked`: unchanged. The dev bypass
  (`AutoTestBypassRamp`, set at `Scripts/Diagnostics/AutoTestDriver.cs:187`) keeps opening everything and, because every
  NEW mark is drawn only while `RampGatesAnything`, also hides them.

`Scripts/UI/MenuUiController.PickBird.cs`: `RefreshPerkBadges` (`:282-284`) shows the badge label as NEW (class
`cw-perk-badge__lock--new`) on an offered kit and as LOCKED on a locked one; the tap handler (`:112-121`) is unchanged
(an offered kit is open, so it selects).

**Where the player picks:** PICK YOUR BIRD, with the controls that exist: the class tile and its two kit badges. No new
page, no dialog. GEAR UP shows the fixed kit of what was picked and needs no change.

`Data/Progression/Ramp/OtherChickens.asset`: only `ObjectiveDescription` (editor label and fallback prose). Grant order stays.

### 1.4 The tile's corners (this also closes BL-238 and BL-105)

Today the mastery ring sits at top 6 / right 6, 72 px (`MenuUiController.Progression.cs:185-187`,
`Assets/UI/Styles/Profile.uss:104`), exactly over the selected check at top 10 / right 10, 60 px
(`Assets/UI/Styles/CluckWarsTheme.uss:669-671`). The LOCKED badge is top-left (`CluckWarsTheme.uss:1857`).

New rule, one pure function (new file `Scripts/UI/RampTileRules.cs`, `TopLeft(locked, hasOffer, masteryLevel)`):
top-right belongs to the selected check alone; top-left shows exactly one of LOCKED, else NEW (the class has a kit on
offer), else the mastery ring when the level is above 0, else nothing. The ring's inline position
(`MenuUiController.Progression.cs:185-187`) moves to a USS class `cw-class-tile__mastery`; the NEW tag is the existing
lock label with the modifier `cw-chip-lock--new`. `RefreshClassLocks` (`:214-223`) and `RefreshClassMastery` (`:197-211`) apply the rule.

Without a capture this guarantees no two marks share a corner. It does not show whether a 72 px ring at top-left
covers the bird's head on a narrow tile (BL-105 reports that for the old corner). That stays on the BL-244 screenshot pass.

### 1.5 Text rows (drafts; `narrative-designer` gives the final wording, batch 0)

| Row | Args | Draft |
|---|---|---|
| `progression.ramp.offer.objective` (new) | none | Play a round as a bird marked NEW. |
| `progression.locked.kit.wait` (new) | `kit` | {kit} is locked. Play a round as a NEW bird first. |
| `progression.ramp.new` (new) | none | NEW |
| `progression.ramp.other_chickens.objective` (reworded) | none | Play one round with each new bird. |
| `progression.ramp.kit.objective`, `progression.locked.kit.queue` (removed, constant and row together) | | |

The objective does not list kit names on purpose: one short line at phone width, no list-joining rows, and the NEW
marks on the tiles and badges do the pointing. `progression.ramp.kit.progress` ("{done} OF {total} BIRDS TRIED") and
`progression.locked.class` / `progression.locked.kit` (steps 1 to 3) stay. Constants in `Scripts/Localization/UiKeys.cs:497-515`,
rows in `Resources/Text/UiText.csv:367-383`.

### 1.6 Tests

`ProgressionRampGoalsTests.cs`
- Replace `Fold_SequentialStep4_OpensOneKitPerRound_EachAfterARoundWithThePreviousKit` (`:397-427`) with:
  `Fold_Step4_OffersTheSignatureKitOfEveryClass`, `Fold_Step4_HoldsBackTheClassJustPlayed_ForOneRound`,
  `Fold_Step4_OffersTheLastClassAtOnce_WhenNoOtherClassHasKitsLeft`, `Fold_Step4_EveryPlayOrder_CompletesInSixRounds_AndNeverClosesAnOpenKit`
  (walk every order the offers allow; assert open-set monotonic and completion at round six).
- Replace `Fold_ARoundWithTheWrongKitOfTheRightClass_DoesNotAdvanceTheChain` (`:429-441`) with
  `Fold_ARoundWithAKitNotOnOffer_ClaimsIt_AndWithdrawsNoOffer`.
- New: `Fold_Complete_NeedsEveryKit_NotOnlyTheLastGrant`, `Fold_SameRoundsSameResult` (determinism).
- Keep, expected to pass unchanged: `Fold_LastKitMustBePlayedWithItsOwnKit...` (`:443-453`), `Fold_LegacyRoundsWithNoKit...`
  (`:455-463`), `Fold_CompletedAtRoundIndex...` (`:466-485`), `ShippedRamp_FreshProfile_OpensTheWarriorAndTheEnforcerOnly`
  (`:487-495`), `ShippedRamp_FreshProfile_WalksTheRampWithKits_InNineRounds` (`:521-545`), `OnlyTheLastStep_IsSequential` (`:1336-1345`).
- Change `ShippedRamp_Step2AddsTheBully_Step4Opens...` (`:497-518`): at step 4 Hoarder, Slippery and Spoiler are open,
  Bulwark, Featherfoot and Thief closed, all four classes open. Update `:1057-1069` (Pending asserts) to the offer.

`RampDeckLockTests.cs`: `TheRampObjectiveLine_...` (`:171-181`) asserts the offer and `ProgressionRampOfferObjective`
instead of `PendingRoleKey`; new source guards for the top-left rule and the NEW badge; new unit tests for
`RampTileRules.TopLeft`. `AFreshProfile_...` (`:230-247`) and `TheSignatureKit_IsOpenWheneverItsClassIs...` (`:207-227`) stay
and must pass (the second is the guard that a class never opens without its default pick).

`ProgressionDisplayTests.cs:214-235`: `ChainDone` / `ChainTotal` stay; replace the `PendingVariantKey` assert with the offer.
`ProgressionKitReachTests.cs:260-300`: unchanged in intent; add "inside the choice step every class lists its signature first".

### 1.7 ARCH-PRG-06 (docs/ARCHITECTURE_RULES.md:940-946), new wording for `librarian`

Title: "Open a class on its signature kit and each other kit one round at a time, the player choosing among classes,
through the onboarding ramp; a ramp step grants no ability key". Rule body: replace "step 4 is `Sequential`: one kit
per round, each after a round played with the previous kit" with rules 1 to 4 of 1.2 in two sentences, and add "the
choice is the journalled round; the ramp stores nothing". Remove the duplicated "Step 2 clears at 20 banked" sentence.
Swap the renamed tests in "Enforced by". `ShippedRampSteps_HasExactlyFourSteps` and the ability-key guards are untouched.

### 1.8 What a fresh playtest device sees

1. Warrior with the Enforcer only. "STEP 1 OF 4, First Cluck: Bank 10 food in total." Other tiles LOCKED.
2. 10 banked: the Bully opens. Step 2: bank 20 in total. Step 3: steal 5.
3. Step 4: all four tiles open. Fatty, Speedy and Sneaky tiles carry NEW; in each, the signature kit badge says NEW and
   the second kit says LOCKED. Line: "Play a round as a bird marked NEW." and "0 OF 6 BIRDS TRIED".
4. After each round with a NEW bird the count rises, that bird loses its mark, and a second kit of ANOTHER class turns NEW.
5. After the sixth, the ramp line disappears; goals and the daily card appear (unchanged).
Shortest path: 3 Warrior rounds plus 6, nine in all, as today.

### 1.9 Alternatives rejected

- **B. A journalled pick** (tap a locked kit, confirm, it opens; the next pick after a round with it). It would be a
  profile line: `Kind: "profile"`, `Type: "ramp_pick"`, `Value: <kit key>`, schema 1; an older build keeps and ignores an
  unknown `Type` (`Scripts/Progression/ProfileEvent.cs:84-89`, `IdentityFold.cs:117`), whereas a new `Kind` would be
  reported as a malformed line (`JournalStore.cs:142-144`, `:445`). Rejected: the fold would take two interleaved inputs
  (rounds and picks need one canonical order), a mis-tap is permanent for a child, it needs a confirm dialog that
  nobody can look at while the bridge is down, and a downgraded build re-locks the kit. Keep it as the fallback if
  Maestro wants an explicit "I chose this" moment (question Q1).
- **C. Always exactly two offers.** Needs an arbitrary rule for which class is left out at the start. One per class is simpler and gives more choice.
- **D. Open each class's second kit freely** (BL-246 option). Maestro kept one round per kit.
- **E. Random or seeded offers.** Not explainable to a child, and a seed is one more stored fact.
- **F. Strict claims** (a round counts only if its kit was on offer then). See 1.2.

BL-246 (ramp length) is answered by D7a: close it.

---

## 2. The other items

| Item | Verdict | Batch |
|---|---|---|
| BL-236 record group and banner names | Do now | 1 |
| BL-238 mastery ring over the check | Do now (logic); the look waits for the bridge | 1, then BL-244 |
| BL-248 scan the overlay partials | Do now | 2 |
| BL-249 podium bed 0.5 s late | Do now (code); listening needs a human | 2 |
| BL-245 moves and hits tiers | Do now in two steps (counter, then measurement) | 3 |
| BL-241 oracle baseline | Do now: diagnose, then record (Q3) | 3 |
| BL-240, BL-244 manual checks | Wait for a human and the bridge | 5 |
| BL-247 stricter win criterion | Later | none |

### BL-236: record group names and banner names to UiText

- Sites: banner names `Scripts/UI/ProfileController.cs:254` (`banner.DisplayName.ToUpperInvariant()`); record group
  filter chips `:288-291` (`group.ToUpperInvariant()` from `Enum.GetNames(typeof(RecordGroup))`,
  `Scripts/Progression/ProgressionIdentity.cs:55`); the record row's group caption `:388`.
- Work: seven rows and constants, `progression.record.group.foraging|thievery|denial|mastery`
  (`RecordGroup`, `Scripts/Progression/RecordDefinitionSO.cs:8-14`) and `progression.banner.barnwood|harvest|midnight`
  (`Data/Progression/ProgressionConfig.asset:26-37`); `ProgressionText.GroupName(group)` and `BannerName(key, fallback)`
  beside `KitName` (`Scripts/UI/ProgressionText.cs:132-136`), with the same loud fallback; the three call sites use them.
- Tests: `ProgressionTextTests` gains "every `RecordGroup` member and every shipped banner key has a row"; `UiTextTests` rows-and-constants tests cover the rest.
- Left as is, on purpose: the asset prose (`DisplayName`, descriptions) stays as editor label and fallback. After this
  BL-236 can close; G-23 narrows to "asset prose is the fallback".
- Not included (wording gaps from STATE, optional): records that say "Assassin" where the game says SNEAKY, the missing
  "{class} only" row, five defined and unused rows. List under pending.

### BL-248: `UiTextTests` scan the overlay partials

- Read with the test's own patterns (`Scripts/Editor/Tests/UiTextTests.cs:224`, `:232-233`): `MatchOverlaysController.cs`,
  `.Lobby.cs`, `.MatchEnd.cs` and `.Intro.cs` have **no hit today**. The quoted words in them are log reasons
  (`LeaveSession(..., "LEAVE")` at `MatchOverlaysController.Lobby.cs:44`, `:52`, `.MatchEnd.cs:183`, used only in a log line,
  `MatchOverlaysController.cs:593-603`) and USS class names.
- Their `UiText.Format` calls already meet their contracts: `Lobby.cs:101` (`n`, `max`), `:143`, `:161`, `:179` (`n`);
  `MatchEnd.cs:100` (`n`), `:102-103` (`n`, `bonus`), `:253-254` (`n`, both keys). So the list of literals to fix is empty.
- Work: add the three partials to `CodeFiles` (`UiTextTests.cs:194-212`) and a new test
  `MatchOverlaysCode_HasNoPlayerFacingStringLiterals` over the four files. If the run shows a hit this reading missed, move it to a row.
- Closes BL-248 and the `.Lobby.cs` / `.MatchEnd.cs` part of G-01 and G-23. The wider G-01 fix (scan every file under `UI/`) is not in scope.

### BL-249: podium bed at the Ended edge again

- The bed (`_audio.StartMenuBed()`) starts when `StartsPodiumBed(true, started, now - _podiumShownAt)` holds and only
  once the panel is populated (`Scripts/UI/MatchOverlaysController.MatchEnd.cs:149`); `_podiumShownAt` is set at populate,
  0.5 s after the edge (`:139-144`). The rule waits `EndMusicFadeOutSeconds` = 0.6 s
  (`Scripts/Gameplay/MatchPresentationRules.cs:10-17`). So the bed moved from edge + 0.6 s to edge + 1.1 s.
- The bed reads no totals, so it can be timed from the edge without touching the settle window: at `:149` drop the
  `_matchEndPopulated` condition and measure from `_matchEndEdgeAt` (`:136`); `_podiumShownAt` (`MatchOverlaysController.cs:82`)
  then has no reader and goes. 0.6 s is still after the 0.5 s populate, so the bed never starts over an empty panel.
- The end stinger and the fade already fire at the edge (`Scripts/Gameplay/GameManager.cs:592-598`): nothing to do there.
- Tests: `Phase6Chunk7bTests.cs:166-190` stay; add a source guard that the bed is timed from `_matchEndEdgeAt` and is not gated on `_matchEndPopulated`.
- Human: listen once (BL-244 session). No pre-roll needed if this lands.

### BL-245: measure the moves and hits goal tiers

- The goals are weekly: Use Moves 150 / 250, Land Hits 40 / 70 (`Data/Progression/Goals/UseMoves.asset`, `LandHits.asset`);
  Play Rounds asks 20 / 30. So the tiers assume about 7.5 moves and 2 hits per round.
- What the game counts: one cast per `AbilityResolved`, connected when `hitCount > 0`
  (`Scripts/Gameplay/AbilityController.cs:1407-1413`); self-buffs and placed zones never count as connected (`Scripts/Progression/RoundOutcome.cs:106-110`).
- What the simulator counts today: `SeatCounters.Casts` and `PeckCasts` (`Scripts/Balance/MatchCombat.cs:191-192`,
  `MatchSim.cs:960`, `:1811`), but the report prints only `PeckCasts` (`Scripts/Balance/MatchReport.cs:695`, `:726`) and there
  is no "connected" counter at all.
- Step 1 (`senior-dev`): add `SeatCounters.Connected`, counted where the sim resolves a cast that reaches a rival, with
  the game's rule (families with `ReportsCastHits` false count 0), and print `Casts` and `Connected` per kit in the
  economy line next to `PeckCasts`. Test in `MatchReportTests`. First question for the brief: does the Peck go through
  `AbilityController.cs:1413` in the game? The counter must agree.
- Step 2 (`oracle`): 45 s matches with the shipped kits and bots, each of the eight kits in every seat; report mean,
  25th percentile and minimum of casts and connected casts per round, per kit.
- What decides the numbers: tier 1 = 20 rounds x the 25th percentile of the WEAKEST kit; tier 2 = 30 rounds x the same;
  rounded to 5. If the weakest kit's 25th percentile for hits is below 1 per round, the goal is not kit-neutral and goes
  back to `mechanics-designer` (ARCH-PRG-07) instead of getting a number. Bots are not children: the oracle states that
  limit, and the first human sessions' journals (`Abilities[]` per round) are the check.
- Changing a threshold on a dated catalogue entry: confirm with `ProgressionCatalogueTests` whether a tier change needs a
  new `ActiveFromDay`; nothing is live, so an in-place edit is the default.

### BL-241: the two failing oracle tests

- It is develop's baseline, not progression. `Data/Balance/OracleReference.asset` was last recorded on 2026-11-25
  (`0a93a40e`, `AcceptedOn: 2026-11-25`); the speed flatten `d052ff55` (2026-11-27: Fatty 10.9, Warrior 11.3, Sneaky 11.4) changed
  three class assets and did not re-record it, and neither did the Thief mark v2 `4ffb32f3` of the same day. The branch
  differs from `develop` in the balance, class and ability data only by `_unlockKey`, `SearchMask` and `SignatureAbility` lines, no number.
- `OracleReferenceTests.Measured_EqualsTheAcceptedReference` (`Scripts/Editor/Tests/OracleReferenceTests.cs:71-72`) is the
  drift guard: it fails by design until someone records or explains. Its own message says so (`:62-68`).
- `MatchSimFarmTests.FourStandardFarmers_BankWithinOneFoodOfFarmSim(CentreFirst)` (`Scripts/Editor/Tests/MatchSimFarmTests.cs:71-99`)
  is different: it compares two simulators with the standard farmer and a tolerance of one peck per rank and one food in
  total. Recording a baseline does not fix it. The 2026-11-25 comment (`:92-94`) shows the same test moved once before on a tie shift.
- Maestro's decision is only this: accept the new numbers as the baseline. Default (Q3): `oracle` lists the drift first;
  if every moved number belongs to a kit of a class whose speed changed, or to the Thief, record with
  `OracleMenu.RecordBatch -oracleNote "speed flatten d052ff55 and Thief mark v2"` (`Scripts/Editor/OracleMenu.cs:441-442`,
  batch mode, Editor closed); anything else moved: stop and report. For CentreFirst, `oracle` says whether it is a tie
  shift (then `senior-dev` adjusts the test with the reason in a comment) or a real divergence between the simulators (a bug, new backlog item).

### BL-238: see 1.4. BL-246: closed by D7a.

### BL-247: stricter win criterion (D6b, not now)

Later. Ready: every round line carries `GameWinner` and `HumanCount`, every standing `IsGameWinner` and `IsAutomated`
(batch A). Missing when it is wanted: the rule itself in one place (`Placement == 1` is the rule today), a decision on
old rounds without those fields (default: they keep counting), and the text of the win records. No work now.

### BL-240 and BL-244: wait

Both need dev-tools builds and people: the 4-client journal-versus-panel check and the 2-client plate check, plus the
screenshot pass. Add to the pass: the NEW marks, the top-left slot on all four tiles at PC and phone size, the ring
over the bird's head, the one-line objective at phone width, and one listen to the podium bed.

---

## 3. Batches

Every brief is built with `prompt-master` (CODE-PROC-07, CODE-PROC-08). No two batches own the same file. All work on
`feature/progression`. Other sessions share the tree: git by explicit path only.

**Gate for every code batch:** Editor closed, `unity test --mode EditMode` (about 5 minutes). Check the log for a
compile failure first (a failed compile passes on stale assemblies). Baseline: 5032 tests, 2 known failures (BL-241)
until batch 3 lands; any other failure blocks the commit. One suite run at a time: batches run one after another.

| # | What | Who | Unattended | Depends on |
|---|---|---|---|---|
| 0 | Final wording of the rows in 1.5 and the seven BL-236 rows | `narrative-designer` (returns text, edits nothing) | yes | none |
| 2 | BL-248, BL-249 | `senior-dev` (sonnet) | yes, code only | none |
| 1 | D7a ramp, tile corners (BL-238), BL-236 | `senior-dev` (sonnet); `qa-reviewer` (opus) on the fold | yes, code only | 0 |
| 3 | BL-245 counter, then measurement; BL-241 | `senior-dev` (sonnet), then `oracle` (opus) | yes; the baseline record follows Q3 | none (after 1 for the suite baseline) |
| 4 | ARCH-PRG-06, G-01 / G-23 status, FILE_STRUCTURE, TESTING "Progression checks" | `librarian` (sonnet) | yes | 1, 2, 3 |
| 5 | BL-244, BL-240, listening | Maestro plus the bridge | no | 1, 2 |

Order: 0, 2, 1, 3, 4, then 5 when the bridge and testers are there. Batch 2 goes first because it is small and proves the gate.
`code-architect` reviews each diff, then updates `docs/STATE.md` and `docs/BACKLOG.md` (close BL-236, 238 as "look unseen",
246, 248, 249 as "to listen", 245, 241 as they land) and runs housekeeping.

**File ownership.**

- Batch 2: `Scripts/Editor/Tests/UiTextTests.cs`, `Scripts/UI/MatchOverlaysController.MatchEnd.cs`,
  `Scripts/UI/MatchOverlaysController.cs` (the `_podiumShownAt` field only), `Scripts/Editor/Tests/Phase6Chunk7bTests.cs`.
- Batch 1, three commits in this order:
  1. Fold: `Scripts/Progression/RampController.cs`, `RampStepSO.cs`, `ProgressionUnlocks.cs`, `UnlocksFold.cs`,
     `Data/Progression/Ramp/OtherChickens.asset`, tests `ProgressionRampGoalsTests.cs`, `ProgressionKitReachTests.cs`,
     `ProgressionDisplayTests.cs`. To keep this commit compiling, the menu's three `Pending*` reads are switched in the same commit.
  2. Menu: `Scripts/UI/MenuUiController.Progression.cs`, `MenuUiController.PickBird.cs`, new `Scripts/UI/RampTileRules.cs`,
     `Assets/UI/Styles/CluckWarsTheme.uss`, `Scripts/Localization/UiKeys.cs`, `Resources/Text/UiText.csv`, test `RampDeckLockTests.cs`.
  3. BL-236: `Scripts/UI/ProfileController.cs`, `Scripts/UI/ProgressionText.cs`, `UiKeys.cs`, `UiText.csv`, test `ProgressionTextTests.cs`.
- Batch 3: `Scripts/Balance/MatchCombat.cs`, `MatchSim.cs`, `MatchReport.cs`, `Scripts/Editor/Tests/MatchReportTests.cs`,
  `Data/Balance/OracleReference.asset`, `Data/Progression/Goals/UseMoves.asset`, `LandHits.asset`, and
  `Scripts/Editor/Tests/MatchSimFarmTests.cs` only if the oracle's diagnosis says so.
- Batch 4: `docs/ARCHITECTURE_RULES.md`, `docs/CODE_RULES.md`, `docs/FILE_STRUCTURE.md`, `docs/TESTING.md`.

**Manual, cannot be automated:** everything in batch 5. Batches 0 to 4 need neither the bridge nor a person.

---

## 4. Risks and questions for Maestro

Risks
- The NEW marks, the moved ring and the one-line objective are unseen until the bridge is back; the code guarantees no
  shared corner, not a good look.
- "Choice by playing" opens three classes at once at step 4. That is more to take in than one new bird at a time.
- The completion rule changes for bypass-made dev journals (1.2). Their bonus Grain can move.
- The oracle measures bots; children cast less. The tiers may still be high.
- Recording the oracle baseline overwrites the reference; it is in git, so it can be taken back.

Questions (the default is what gets built if there is no answer)
- **Q1.** Is "the NEW birds are open, you choose by playing one" the choice you meant, or do you want to tap one locked
  bird to open it while the others stay locked? Default: choose by playing (1.2). The other way is alternative B (1.9):
  a journal line, a confirm dialog, and it should wait until the menu can be looked at.
- **Q2.** At the start of step 4, offer all three classes or only two? Default: all three.
- **Q3.** Oracle baseline: record it if only the flattened classes and the Thief moved? Default: yes, after the oracle's list.
- **Q4.** BL-241 on `feature/progression` (no branch switch in a shared tree; reaches `develop` with the merge) or on `develop` first? Default: on `feature/progression`.
- **Q5.** A "NEW BIRD" line on the results screen when a kit is claimed? Default: no, left out; listed as optional.

Pending, optional, not planned: the STATE wording gaps (SNEAKY in records, "{class} only", five unused rows); the wider
G-01 scan of every `UI/` file; mastery per kit (DQ4); authoritative final totals (protocol bump).
