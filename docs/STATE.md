---
status: live
owner: Maestro
type: state
---
# Project State — Snapshot

**Live source of truth for "where are we right now."** Updated each session.
Designed to be the first doc an agent reads after `CLAUDE.md` to understand
what's shipped, what's in flight, and what's blocked on testing.

---

## 2027-01-01 - Candidate `v0.1-rc+26515082`: PR 16 and the per-victim pops in `develop`

- **Merged into `develop`:** PR 16 (backlog loop of 2026-12-30: NaN-safe amounts BL-312, bot jump legs BL-348 partial, `merge.ps1` grace at `cw_timescale` BL-327 part B, layout probe BL-186, rules docs BL-322) and PR 17 (per-victim pops, BL-313, next entry). `NetworkProtocol.Version` is 6; `feature/couch-tv` holds 5 and needs 7 when it merges `develop`.
- **Checked:** EditMode suite in batch on `57fda37a`: 5214 of 5214, 0 compile errors. It is the first compile of the branch union of 2026-12-25 (PR 15). `ProjectConfigTests.EveryProjectScriptableObjectAsset_LivesInTheDataFolder` now allows `Resources/MapVariants` (loaded by `MapVariantCatalog`).
- **Built:** Windows and Android APK, build 26515082, in the main checkout's `Builds/`; the alpha build is kept in `Builds/alpha-v0.1+26503375` for the two-builds-do-not-meet check. The Windows build starts; the APK was not installed.
- **Not verified:** nothing was played. Maestro's decisions of this round (T1 to T7) and the test plan are on the status page; the Thief StealMultiplier stays 1.6 (BL-342).

## 2027-01-01 - FRESH! and debt pops name every victim (BL-313, protocol 6; branch `feature/per-victim-pops`)

- **Done:** one Enforcer cast that hits several rivals in a tick now pops FRESH! and the debt once per victim. `EnforcerDebts.FreshHitVictims` / `DebtGainedVictims` (networked lists, filled through `EventVictimRules`) replace the single victim fields; `ChickenLocalEvents` raises once per listed victim. The cash bonus sums the cashes of one rendered frame (`HitStealRules.EventTake`).
- **Protocol:** 6 (5 is reserved by `feature/couch-tv`), fingerprint `f54a0af1`.
- **Verified:** EditMode suite in batch at `f4a5cf6e`: 5213 total, 5212 passed, 1 failed, `errorCS=0`. The one failure, `ProjectConfigTests.EveryProjectScriptableObjectAsset_LivesInTheDataFolder` (the map variants under `Assets/_Game/Resources/MapVariants`), comes from `develop` (`491eac04`) and is not touched here. Reverting the list rule fails 4 of the 9 `EventVictimRulesTests`.
- **Not verified:** not played live (a 4-client session should check the multi-victim pops). Two bumps in different ticks inside one rendered frame still show only the later tick's victims.

## 2026-12-24 - Alpha `v0.1+26503375` on `main`, progression into `develop`, open branches brought up to date

- **Alpha:** `develop` at `b2c7fe3d` merged into `main` (`4ab53d2b`) and tagged `v0.1+26503375` (candidate `v0.1-rc+26503375`, production build Windows + Android APK). Asked for by Maestro; the human test BL-124 was not done first. No Play bundle built.
- **Progression:** `feature/progression` merged into `develop` (`409ad5e5`) after the alpha was cut, so `main` does not carry it. Protocol version 4.
- **Open branches:** the new `develop` was merged into PR 4, 5, 7 and 8 and `feature/chicken-sfx` (a merge, never a rebase); PR 8 now targets `develop`. `feature/couch-tv` was merged by its own session: protocol 5, fingerprint `7f93681a`.
- **Verified:** batch EditMode after each merge: PR 7 (maps) 5197/5197, PR 5 (audio) 5191/5191, `feature/chicken-sfx` 5188/5188; PR 4 and PR 8 are docs only. **Not played live:** none of it.

## 2026-12-23 - Audit feedback: Thief steal, Restock, bot Jump (BL-342, 343, 344/330; branch `feature/audit-feedback-2026-12-23`)

- **Numbers (BL-342):** nothing changed. Thief `StealMultiplier` stays 1.6: 2.0 was decided (S1a), then put on hold until Maestro reads the Oracle runs made after the bot Jump (`Captures/oracle/jump-2026-12-23/`, 2026-12-23). Piles unchanged (personal 10, contested 15, centre 40).
- **Ruled (Maestro, 2026-12-23):** "only the Thief now". The 10 / 12 / 52 split is dropped because the food rule of 2026-11-20 "own pile plus two contested piles is enough to win" stays a hard rule.
- **Restock (BL-343):** contested piles +10, centre +25, personal nothing (`MatchConfig`, `RestockRules`).
- **Bot Jump (BL-344):** `BotJumpRules` (jump when it saves at least 3 m over walking) is asked by the game's bot and by the match simulator, which no longer waits at a wall for the cooldown. The known differences are in `ScriptedPolicy`'s header.
- **Verified:** batch EditMode and `tools/balance` tests. **Not played live:** a match with Spoiler, Thief and Bully bots should show the jump and the Restock. The simulator's match tests got slower (`MatchWhatIfTests.ScenarioOrder_DoesNotChangeAnyNumber` 76 s to about 120 s of a 180 s limit).

## 2026-12-23 - Audit fixes (BL-312..319, BL-325; branch `fix/audit-2026-12-23`, awaiting a PR into `develop`)

- **Fixed:** NaN and infinite deposits refused by the shared rule (BL-312); a multi-victim hit-steal pops the summed take (BL-313); the protocol fingerprint sees `[Networked, Capacity(n)]`, value changed, protocol version unchanged (BL-314); `SpoilerBounty` and `DeathStunSeconds` deny-listed (BL-316); the text key and format guards scan every script and `WarriorFeedback` uses `ChickenController.Local` (BL-317).
- **Match end (BL-318, BL-325):** the bank closes 0.5 s after the end (Maestro: "dar como medio segundo extra") and late deposits bounce back to the cargo; the result screen waits for the grace plus 0.25 s; ties, crowns and first place come from the totals at the end moment, shown numbers are post-grace, the declared winner ranks first; the goal note follows why the match ended. No new networked property.
- **Simulator (BL-319, short step):** the policies read `BotController`'s constants; `ScriptedPolicy`'s header lists the known differences.
- **Verified:** batch EditMode 4727/4727 (2026-12-23). **Not played live:** a 4-client session should check the end-of-match grace, the result screen delay and the multi-victim pop.

## 2026-12-17 - CI sanity checks on GitHub Actions (branch `claude/project-thread-yfp9jh`)

- **Done:** `.github/workflows/tests.yml` calls the shared workflow `mtejedorg/claude-skills/.github/workflows/tests.yml@main` on a push to `main`, by hand and when a pull request is merged into `develop` (Maestro's rule of 2026-12-18; no push to `develop`, no run per opened or updated PR). It runs the `tools/balance` unittests and the new Unity-free `tools/ci/sanity.py` (metas, GUID references against `tools/ci/known_unresolved_guids.txt`, assembly layering and weaving, conflict markers, YAML scenes, FILE_STRUCTURE blocks). See `docs/TESTING.md` "CI sanity checks".
- **Verified in the cloud:** 39/39 balance tests and every sanity check pass on Python 3.12 from a shallow clone; each check was seen failing on a staged breakage (removed meta, bogus GUID, conflict marker, upward asmdef reference, unwoven Gameplay). The first GitHub run happens at the merge.
- **Not covered:** C# compilation and the EditMode suite still need the Editor on the PC.

## 2026-12-04 - Loot mark decisions and bot fixes (BL-240, 244, 245, 255, 256; PR 6, branch `claude/project-thread-xrcmvs`)

- **Maestro's answers (2026-12-04, cards):** BL-240 the Thief bot spends Steal on any rival in reach once its loot mark is Overdue and it does not pursue it (`BotLootRules.SpendStealToMoveMark`, `BotController.TrySpendStealToMoveMark`, P0 `ScriptedPolicy.SpendStealToMoveMark`; new `SeatView.LootOverdue`, own seat only); the loot rule is unchanged for humans. BL-244 "only rival in the match" is meant (no change). BL-245 two Thieves may mark the same bird (no change). BL-255 a stunned or rooted mark counts as standing still in the catch check (`BotLootRules.MarkSpeedFactor`, game bot and the shared `MarkPursuable`, so P0 and P1; the simulator reads stun only); the multi-client check stays open. BL-256 compendium prose only, the cause of the seconds-to-40 jump is not measured.
- **Also:** the serialized-field regex in `ThiefLootGameTests` carries `\r?` again (the literal CR byte was lost on both branches). BL-176, 239, 241, 242, 247 and 248 were done on `develop` in parallel; this PR's copies were dropped in the merge.
- **Verified 2026-12-16 on the PC, before the merge (`68476c9f`):** batch EditMode 4709/4710, `OracleReferenceTests` 9/9 with no re-record; the one failure was the known render flake BL-127 (class rerun 24/24). Played in the Editor with two Thief bots: the overdue Steal spend fired when staged (shelled mark, rival in reach) and not in 3 natural matches; a stunned or rooted mark was judged catchable only through a flag flip on live marks. Multi-client check still open (BL-255).
## 2026-12-07 - Monetization model decided (docs only, `feature/progression`)

- Maestro's decisions: children and families first, never pay-to-win; everything that affects play is earned by playing and money only buys it sooner (League of Legends model); the ramp gives the four classes and one kit per class, the one the player chooses; the other kit of each class and every future kit or class costs Grain or Feathers (every Feathers price has a Grain price); paid cosmetics (skins, map moods, styles; Maestro 2026-12-08: a map mood is the same map with other terrain, props and light, playable maps are never sold); no ads at all.
- Written into GDD §1 (audience), §8 and §9, and as a dated amendment at the top of the progression spec (its "gate gameplay content" decision, a new "Ads" decision, the wallets table).
- **Not built:** the ramp still gives all eight kits (D7a), `RampController` and the ramp assets are unchanged, there is no kit price, the test "no Feather-priced item references an ability" still stands and the store does not exist. The pitch material is in the project files (`pitch/`).

---

## 2026-12-07 - BL-161: control-RPC test seam (branch `claude/project-thread-nq4zzi`)

- **Done:** `RPC_ApplyAbilitySlow` now runs its Runner-free decision through pure code (`ControlClaimRules.BuildClaim`, `Gameplay/ControlLanding.cs`), and `Editor/Tests/ControlRpcHarness.cs` drives that same code as the victim's authority receiving the RPC; `SlowImmunityRpcTests` (14) covers Shield walk, egg, Slippery/Bulwark/Relentless, forged senders, reach, base wall (`148940c4`). No live `NetworkRunner` harness: Shared Mode needs the cloud relay and Single Mode cannot deliver a remote sender (`docs/TESTING.md` "The control-RPC seam"). Stun and root are not on the seam yet.
- **Verified:** batch EditMode 4705/4705. Not played; Fusion dispatch of the refactored RPC not checked in a live match.

## 2026-12-06 - Backlog batch 2 (branch `claude/project-thread-nq4zzi`)

- **Done:** BL-168 roster numbers from `MatchConfig.MaxPlayers` plus a whole-file digit guard on `UiText.csv` (`5d16b5f9`); BL-167 passive descriptions from the perk line (`2c834c29`); BL-172 rule rulings finished (`dc85f58d`); BL-179 `ARCHITECTURE.md`/`TESTING.md` aligned (`251512ce`); BL-242 dirty-tree note below (`bcb33323`); BL-237 loot stall/speculative rules shared by game and sim in `LootRules` (`aa278b45`); BL-246 loot test gaps (`3e67fffd`); BL-238 P1 gets the P0 reach check (`5001c814`); rules docs upkeep (`4dacfc2d`).
- **Verified:** batch EditMode (`unity test`, no Editor open) 4691/4691 after the last code commit. Not looked at: the main menu and lobby texts (BL-168 waits for a visual check); nothing was played.
- **Behaviour changes:** the game's loot `Keep` reads Steal as ready within 1e-4 s (as the draw and sim already did); P1 simulator results with a Thief can move (no reference test did).
- **Skipped:** BL-241 (only the partial-build tag question is left, a decision), BL-161 (closed 2026-12-07, see above). New decision item BL-260 (speculative mark and the fallback floor).

## 2026-12-04 - Playable test map variants: fenced pinwheel + walls and fenced cross (cloud session, branch `claude/project-thread-nq4zzi`)

- **Why:** BL-258 / fun diagnosis H1. Maestro (2026-12-04) chose to build both simulator variants as playable maps, to judge the funnels in play (the simulator has no body collision).
- **Built:** `Gameplay/MapVariantSO.cs` (walls, solid blocks, a "hide the pinwheel" flag, optional base and pile positions by seat), `Gameplay/MapVariantBuilder.cs` (switches off the baked Map scene's `InnerWall_*`, `Terrain_*`, floor marks, dirt paths and scatter cover; builds tinted boxes; re-bakes the NavMesh from every loaded collider), `MapGenerator._testVariant` (empty in the shipped scene; moves the spawns, bases and outer piles; logs a TEST MAP VARIANT warning). Assets `Resources/MapVariants/MapVariant_FencedPinwheel.asset` and `MapVariant_FencedCross.asset`, generated by `tools/maps/map_variants.py`. Menu `Cluck Wars/Map/Test variant/...` sets the slot in `Game.unity`. `OracleMapVariants` now reads the same assets, so the simulator and the game play one geometry. Tests: `MapVariantTests` (4-fold fairness, places, wall box maths, and a guard that `Game.unity` ships with no variant).
- **Changed from the simulator run above:** the cross was shrunk to fit the 51.3 m floor (arms to the rim at 25.65 m instead of 27, central square 34 m instead of 36, bases at 23 m, personal piles at 17 m, contested piles at r 15 m); its four corners are solid blocks (`ObstacleClass.Tall`), so no jump lands there. Re-run `Map variants` before comparing.
- **NOT verified:** written without Unity: not compiled, not run, not played. Risks: the NavMesh re-bake collects every collider in the loaded scenes (props with colliders included); Map-scene dressing (`Dress_*`, trees) that ends up inside the cross is not moved; programmer art only.

## 2026-12-09 - Test map variants: review fixes (branch `pr7-map-variants`)

- **Fixed:** the variant assets' `Notes`/`DisplayName` are now YAML single-quoted by `tools/maps/map_variants.py` (a plain scalar with ": " would not parse); the runtime re-bake now parents `MapVariantGeometry` under the Map scene's own `NavMeshSurface` and calls its `BuildNavMesh()` (children only, hidden objects already inactive), as `MapSceneBaker` does; a variant build now carries its tag in the Photon app version (`p3-FencedCross`) so shipped/pinwheel/cross builds never share a room: the tag is `Resources/TestMapVariant.txt`, written by the `Cluck Wars/Map/Test variant` menu together with the scene slot (the Bootstrap scene starts the game before the game scene's slot exists), absent in a shipped build (guard test); `MapVariantBuilder` also hides `InnerProp_*`, `Dress_*`, `Mud_*` for a variant that hides the pinwheel, and the corner `Base{i}_Coop/Nest/Barrel` only when the variant moves the bases (the pinwheel variant keeps its bases, so keeps that dressing); the cross's four sealed pockets behind the funnel back walls are filled with 10 strips of Tall blocks each (48 blocks now); `MapVariantMenu.SetNone/SetFencedPinwheel/SetFencedCross` are public for `-executeMethod`.
- **Still pending (not in this fix):** pinwheel 1.6 m wedges and the golden pile ring vs the fence, test quality and nits of the review. Not played: the re-bake and the hidden dressing are verified only by compile and EditMode tests.

## 2026-12-04 - Map variants run in the simulator, with a "within 3 m" measure

- **Verified on the PC:** the branch compiles unchanged, `LeaderCrownTests` 18/18, `Match*` EditMode 401/401, the map variants comparison runs (about 9 minutes). The full EditMode suite was not run.
- **New (`b2fe030e`):** the match reports and the comparison give seconds and pair-seconds within 3 m (`MatchSim.ProximityRadius`) and encounters per match.
- **Result (seed 20261122):** the fenced cross has about 20-28 % more close time and 23-34 % more encounters than the shipped map over all matches; the fenced pinwheel barely changes close time. The simulator has no body collision, so funnels are probably undervalued. No map decision yet.

## 2026-12-04 - Oracle map variants: two "more walls" maps to play in the simulator (cloud session, branch `claude/project-thread-nq4zzi`)

- **Why:** fun diagnosis H1 (too few encounters). Maestro picked from the sketch pages ("Bocetos de mapa", "Híbridos de mapa"): variant 4 (the pinwheel with a fence round the centre, funnels round the contested piles and short cover walls) and variant 3 (fence + funnels) on variant 6's shape (a cross with a central square).
- **Built (Editor only, no game code, no asset changed):** `Editor/OracleMapVariants.cs` builds both as synthetic `OracleMapSO`s (baked places, clearances and footprints; the extra walls are segments; legs computed like the bake's). `Cluck Wars/Balance/Oracle/Map variants` (batch `OracleMenu.MapVariantsBatch`) plays the standard designs at half the replicates on the baked map and on each variant with one seed, and writes `Captures/oracle/map-variants-<UTC>.md` plus one full report per map.
- **Not verified:** written without Unity: not compiled, not run. The cross keeps a square arena box with its outline as walls; jump legs are straight lines, so a jumping kit can cut across the cross's empty corners. No scene was built: the playable map waits for the simulator numbers.

## 2026-12-04 - Leader crown: a crown on whoever leads, a NEW LEADER! banner and a sting (cloud session, branch `claude/project-thread-nq4zzi`, PR into `develop`)

- **Why:** fun diagnosis H3 (no "everyone stop the leader" moment); Maestro's rules, 2026-12-04: the leader is the bird with the most food **banked** (`ChickenMatchStats.FoodDeposited`), from **10** up (`FeedbackTuning.LeaderCrownMinimumBanked`); a tie at the top crowns every tied bird; the local player sees its own crown; everybody sees it; on each change a loud top-centre banner and a sound; after each change the crown is **held 5 s** and not recomputed (`LeaderCrownHoldSeconds`).
- **Built (presentation only, no `[Networked]` field, no RPC, no protocol change):** `Visuals/LeaderCrownRules.cs` (pure rule + the pop ease), `Visuals/LeaderFeedback.cs` (scene adapter created by `RivalIndicator` like `LootFeedback`; plays `AudioRegistry.LeaderChange` and a `HuntLive` buzz; logs `Leader NewLeader|Tied: <names>` at Info), `UI/MarkHudController.Leader.cs` (crown over each crowned head, above its badges and nameplate; a crown in a dark disc at the tip of a crowned rival's floor arrow or inside its edge chevron; the banner), `MarkHud.uxml` / `MarkHud.uss` (`LeaderCrown0-3`, `LeaderArrowCrown0-3`, `LeaderBanner`; art is the podium's `Crown_Gold.png`), keys `hud.banner.leaderNew|leaderTied|leaderPair`, `Audio/Hud/leader_change.wav` (generator `tools/audio/hud/leader_sting.py`, 1.25 s, -15 LUFS loudest 100 ms). Tests: `LeaderCrownTests`.
- **NOT verified:** written in a cloud session with no Unity: **not compiled, suite not run, never played or captured**. Each peer computes the crown from its own replicated totals; the 5 s hold should make peers agree, but no multiplayer run checked it. Known gaps: the crown can overlap the Assassin's hunt marker or the Thief's bag when they sit over the same head; bots ignore the crown.

## 2026-12-25 - Solo lobby arena picker (Dev Mode "Map choice", PR 15)

- Maestro's ask (2026-12-25): the lobby lists every map, test variants included; a developer setting allows changing it, otherwise the usual map. Decision: **solo against bots only for now, no network** (online keeps the usual map; he will revisit). Reason: bases and piles are network objects spawned when the room opens, so an online pick would need respawn and a protocol bump.
- **Built:** `PlayerPreferences.MapChoiceEnabled` (row `MapChoiceRow` in Settings, shown only with Dev Mode on, off by default); `MapVariantCatalog` (loads `Resources/MapVariants`, so the variant assets moved there from `Data/Maps`, GUIDs kept); `ISessionSelectionService.MapVariantName`; the solo lobby's ARENA chip (`SetArena`) cycles usual -> each variant -> usual while Dev Mode and Map choice are on; `MenuUiController.RefreshArenaChip` clears the pick whenever it is not allowed; `MapGenerator.ResolveActiveVariant` (scene slot wins, else the solo pick, never in an online session). No `[Networked]` change, protocol stays 4.
- The scene slot guards (`TheShippedGameScene_PlaysNoTestVariant`, room-tag test) are unchanged: the picker never touches `Game.unity`.
- **NOT verified:** cloud session, no Unity: not compiled, suite not run, never played. New tests in `MapChoiceTests`.

## 2026-12-03 - README rewritten for investors and portfolio; `main` moved to the rc under test (branch `claude/project-thread-2mk9tv`)

- `README.md` now pitches the game (hook, why it matters, classes and specializations by their current names, what is built, where it goes next, tech, how it is made with AI agents). Numbers are the shipped ones (`MatchConfig.asset`: 45 s, 40 food, 140-food map) or point to the site. The old README still listed Assassin, Brute, Relentless and an 80-food map.
- Merge state: `origin/main` (`f67d2af`) is an ancestor of `develop` (589 commits ahead), so the merge is a fast-forward. Gate per CLAUDE.md "Branches": the human test (BL-124) and Maestro's go. `release.ps1` would refuse at `develop` HEAD: Assets differ from `v0.1-rc+26476131` in 17 files (BL-249..253); a release tag needs a new rc built from HEAD. Tags `v0.1+26458919` / `v0.1+26458925` are not on origin.
- 2026-12-04, Maestro's choice: `origin/main` fast-forwarded to `v0.1-rc+26476131` (`d052ff5`) so people test from `main`; no release tag. Rule: `main` holds the RCs under test and the final people-tested RC.
- Last suite run: batch EditMode 4641/4641 at `0fe95e2`; the two later commits are docs only. Not re-run (no Unity in the cloud session).

## 2026-12-03 - In-match audio pass: every sound id has a clip, four new moments (BL-133, BL-147, branch `claude/project-thread-hdvuyn`)

- Maestro's direction: "realistas pero caricaturescos, exagerados y divertidos"; he delegated the choices. 18 clips synthesised by the new `tools/audio/match_sfx.py` (numpy/scipy, menu mastering; DeniedClick at -21 LUFS). Six ability-feedback clips into `Audio/Abilities/` (closes BL-133, BL-147; HuntLive ends the pitched MarkLock fallback), plus AbilityActivate and AbilityExpire; the rest into the new `Audio/Match/` (see its MANIFEST). The procedural placeholders (`ProceduralAudioBank`) no longer play for any wired slot.
- New moments, all own-player only through `OwnSoundRules`: `SfxId.Hit` (own bird hit, from `HitFeedback.TriggerVictimHit` inside the shake/haptic gate), `SfxId.CargoLost` (from `NotifyCargoLoss`), `SfxId.StealGrab` (with the thief's held `+n`), `SfxId.Collect` (own `PeckLanded`). One victim sound per impact: `OwnSoundRules.VictimSoundPlays`, `FeedbackTuning.VictimSfxWindowSeconds` 0.15. New registry slots `CargoLost`, `StealGrab`. `Swing` and `Pickup` are still played by nothing (tooltip says reserved); `MenuMusic` likewise (the menu uses `UiAudioSO`).
- `tools/audio/menu/synth.py`: its output path is now repo-relative instead of a fixed Windows path.
- **Not compiled, not run, not played:** written in a cloud session without Unity. New tests in `AudioRegistryTests` (every SfxId has a shipped clip; the victim-sound rule; hook source guards). `.meta` files were written by hand with new GUIDs. Needs the EditMode suite and a listen in the Ability Lab and a match.
- **Docs upkeep for `librarian`:** CODE-AUD-05 ("empty slots are expected, HitConfirm and nine others") is now stale; `docs/FILE_STRUCTURE.md` needs `Audio/Match/` and `tools/audio/match_sfx.py`; FEEDBACK.md section 7.1 cases 9, 10 and 29 now have their audio half.

## 2026-12-02 - Bot catch check counts the marked bird's slow (BL-252, `develop`)

- Maestro's decision: estimate from the replicated state, no new `[Networked]` field or RPC. `BotController` uses the mark's exact `SlowMultiplier` when its peer has authority over it, else `BotLootRules.EstimatedSlowFactor` over `ControlFlags`: snared = the shipped Slow's factor (0.55) after the bird's passive, slowed only = the pile slow (0.80). The simulator's P0 reads `SeatView.Slowdown` (pile, timed, aura).
- Not covered: stun and root of the mark; the sim still uses the Thief's own unslowed speed (BL-237). Not played, and the remote-peer estimate has no multiplayer run. No prefab wiring needed.
- Batch EditMode 4641/4641; the Oracle reference did not move.
- This supersedes the "BL-252 not done" line below.

## 2026-12-02 - `develop` (`e891c29b`) merged into `feature/progression`

- Brings loot mark rule v2 text and the nine `Thief.asset` v2 fields, the build tag script fixes, the `ThiefLoot` once-only log and the audit fixes. Class speeds were already equal on both sides (`d052ff55` is shared).
- **Backlog ids renumbered (superseded 2026-12-10):** this branch once renumbered develop's BL-235..BL-254 as BL-270..BL-289 here. Since 2026-12-10 there is one backlog on `develop`: develop's ids are back, and this branch's own items are develop BL-267..BL-301 (old id in each line's text); every reference on this branch was renumbered to the develop ids. BL-283 (record the baseline on develop) is done.
- Child-safe wording (CODE-TEXT-13) applied to develop's v2 Thief text ("Steal", not "Rob") in `UiText.csv`, `PerkTextTests` and the compendium ("steals", not "robs").
- `MatchSimFarmTests` keeps develop's tolerance (one peck plus the largest last bite, measured by speed sweep); it replaces this branch's CentreFirst-only peck + 1, which covered the same case.
- `OracleReference.asset` re-recorded on the merged code (`OracleMenu.RecordBatch`, prices kept): entries unchanged, only date and note. The compendium Oracle column (Speedy 60.0, Fatty 19.1 to 19.6, Warrior 56.3 to 58.1) matches it. Compendium Artifact not republished.

## Progression on develop (merge 2026-11-30, then fixed-kit batches A to C, branch `feature/progression`)

Spec: `docs/superpowers/plans/2026-11-30-progression-fixed-kits.md`. Rules: ARCH-PRG-01 to ARCH-PRG-07, CODE_RULES G-23. Files: `docs/FILE_STRUCTURE.md` (`Scripts/Progression/`, 30 files, in `CluckWars.Gameplay` by `.asmref`; menu side `UI/MenuUiController.Progression.cs`, `UI/ProfileController.cs`, `UI/ProgressionText.cs`, `UI/RampTileRules.cs`). The older slice log is `docs/progression/STATE_LOG.md`.

- **2026-12-01 child-safe copy pass (CODE-TEXT-13, librarian standing check).** Assassin -> Spoiler / Sneaky, kill -> pounce, Rob -> Steal / Swipe, owes / debt -> snacks (`hud.badge.owe` = `SNACKS x{n}`), Saboteur -> Trickster (`1a624c69`, `8c7e1d5d`, `84a5f6e5`); the Hunt marker is a red X, not a skull (`49674ec2`: `Glyph_Skull.png` redrawn, name kept, `tools/art/x_mark_glyph/make_glyph_x.py`). Open: ROB label (CODE-TEXT-12), retired Dive Bomb / Doppelganger text, "KOs" in `docs/site/mechanics.html`.
- **The merge (`384fb789`).** `develop` merged into the branch; ramp gates classes only, folder in Gameplay by `.asmref` (not a sixth assembly), events announced at settlement, round end polled never `ChangeDetector` (ARCH-PRG-01..06). Two Fable reviews: no blocker; the `TryGetLastSetup` ramp bypass was closed. Deferred: `GameManager.CaptureEndSnapshot` / `RoundSnapshotSelector` read the local chicken through `HasInputAuthority` (documented exception to ARCH-EVT-12); `Hoarder.asset` / `QuickDrop.asset` field order; 16 ability assets with `CastMotion` spliced in (pre-existing on `develop`); dead `AbilityBaseSO.DefaultIcon`.
- **Maestro's decisions (answered 2026-11-30, BL-275), as built.**
  - **D1a ramp, reworked by D7a (Maestro 2026-11-30: choose which subclass unlocks, alternate between classes).** Classes first; step 4 OFFERS kits: the signature kit of every class on offer is marked NEW, a class's second kit is offered once its first is claimed and its class is not the class claimed last (unless forced); a kit is claimed by playing a round with it, the round is the choice; complete = every kit claimed. Pure fold, schema 1; rule text in ARCH-PRG-06. `RampStepSO` has `_key` (`ramp.*`), `Grants` (class plus kit), `Sequential`. Tile corner (`UI/RampTileRules`, top left): LOCKED, NEW or the mastery ring, one mark (BL-270 logic). A journal mid-way through the old fixed chain loses its pending second kit for one round (accepted, dev only, pinned by a test). PICK YOUR BIRD shows a LOCKED badge on a closed kit, refuses the tap and says why; a refused class writes its reason into `#ClassLockMessage` inside `#RampLine`. A locked selected kit falls back to the signature. `TryGetLastSetup` refuses locked setups.
  - **D2a journal facts.** `RoundOutcome` gains `VariantKey`, `ActorCount`, `HumanCount`, `GameWinner`; `RoundRuleset` gains `SessionMode`, `BalanceHash`; `RoundStandingEntry` gains `VariantKey`, `IsAutomated`, `IsGameWinner`. Schema stays 1 (old lines load with unknown defaults). `Placement == 1` stays the win rule (D6b).
  - **D3a goals and bonus Grain visible.** `ProgressionProfile.TotalGrain` (round plus bonus) on the strip and profile; PROFILE has a THIS WEEK block; the lobby daily card shows reward, DONE chip and "n OF m GOALS DONE"; `IProgressionService.RefreshIfDayChanged()` (BL-271) runs on lobby card refresh and PROFILE open; the results line appends `progression.results.bonus` when `RoundAward.BonusGrain > 0`.
  - **D4a kit-neutral content (D8a, D9a answered 2026-11-30: class mission every 4th week, not the only goal).** Goals: play rounds, bank total, use moves (tiers 150/225), good rounds (`goal.good_rounds`: bank 10 or more in a round, tiers 8/14 rounds, Grain 45/70, `GoalMetric.RoundsBankedAtLeast` with `PerRoundAtLeast`), class mission. Dailies: play a round, bank 5, use 10 moves, bank 10 in a round (`daily.bank_10`). Land Hits and `daily.hits_3` are RETIRED by date (Hoarder lands about 1 hit per round, P(0 hits) 50%: not kit-neutral; ARCH-PRG-07 now forbids hits in goals and dailies). Basis: oracle, bots, 4200 matches per population; the game counts every Peck as a cast (moves = casts + peck casts); child factor 0.5. The bar 10 is an estimate (BL-282). Catalogues are append-only and date-gated (`ActiveFromDay`, `RetiredFromDay` pinned by the snapshot). Goals and dailies count only rounds after the ramp completed. Steal records name their class. Guards: `ProgressionKitReachTests`, `ProgressionCatalogueTests`.
  - **D5b nameplate visible to rivals.** `Gameplay/ChickenController.Plate.cs`: `[Networked]` `PlateName`, `PlateTitleKey` (private setters), written only by `StampPlate` from `MatchBootstrapper.HandlePlayerJoined` `onBeforeSpawned`; bots never stamped; no RPC. `NetworkProtocol.Version` 4. `UI/PublicPlateBridge.cs` copies the local identity into `ISessionSelectionService.PublicPlateName/TitleKey`; receivers filter with `PublicNameplateRules` and `MatchStandings.PlateLabel/PlateTitle` (the title key must be one of the receiver's own title records). Names show in the waiting room and results only, not in the arena (plan question answered).
  - **D6b** win criterion unchanged for now.
  - **Settle window (BL-272).** `RoundAnnouncer` arms the end on the Ended edge and captures it `EndSettleSeconds` (0.5 s, unscaled) later, earlier when the state leaves Ended, or on `GameManager.Despawned` (`FlushPendingEnd`). The results panel fills at the same moment (`cw-me--settling` hides podium, rows and banner until then). Residual: a peer above about 400 ms RTT can still read a stale total (pending P1: authoritative final totals, a protocol bump).
- **D10a and D11b (Maestro 2026-11-30).** D10a: the Good Rounds bar stays 10 (also `daily.bank_10`), no data edit; the oracle measured banked food per round (4200 matches per population, P0 game-bot transcription, P1 strong, mixed; child bar = bot bar 20): lowest share of rounds at 20 or more is Assassin_Spoiler 47% and Assassin_Thief 49% under P0, the others 54-99%; the highest child bar every kit clears at 40%+ is 11 (P0) and 13 (P1/mixed). Findings: the tiers are not kit-neutral in time (tier 2 is out of reach at 10 rounds a week; an Assassin main needs about twice the rounds of a Speedy or Warrior main, BL-288), and Assassin and Fatty kits bank nothing in 6-24% of rounds under P0, inferred (not checked in code) to be the game bot's banking threshold (BL-289). Bots are not children; the first human journals (`BankedTotal` per round) are the check. D11b (`972c1c53`): the locked-kit message names the kit to play first when the prerequisite is one specific kit (rule text in ARCH-PRG-06). D12a (2026-12-01): the Good Rounds tiers stay as they are until the first human journals (BL-288 stays open as a low-priority revisit).
- **Test result (2026-11-30).** Last full EditMode run, after D11b: 5065 of 5065 passing (the earlier batch was 5063; after the fixes two test classes were re-run green). The earlier 5032 / 5030 run's two failures (oracle baseline, CentreFirst) are fixed, see the oracle line.
- **Oracle (BL-273, BL-277 done).** The simulator counts `Connected` casts and the report prints casts/connected per kit. `OracleReference.asset` re-recorded 2026-11-30 on this branch (only Fatty_Hoarder, Fatty_Bulwark, Warrior_Enforcer moved: classes whose speed changed in `d052ff55`); `develop` needs the same baseline before the branches merge (BL-283). `MatchSimFarmTests` CentreFirst is a tick-order tie shift: tolerance peck + 1 on that route only.
- **Decisions taken without asking.** Class mission every 4th week; rivals' names only in the waiting room and results. For the D7a batch (planner defaults, `docs/superpowers/plans/2026-11-30-progression-pending.md`): the round is the choice (no journalled pick), all three classes offered at step 4, the oracle baseline recorded on `feature/progression`, no 'NEW BIRD' results line; Land Hits replaced by Good Rounds with the bar 10 as an estimate.
- **Not verified.** Nothing was played. Layouts unseen: NEW marks, the top-left slot, the one-line objective, goals block, title rows at 28 px, win banner (list: `docs/TESTING.md` "Progression checks", BL-276). The 2-client plate check (BL-276) and the 4-client journal-vs-panel check (BL-272) are not run. Tier numbers rest on bots, not children (human journals' `Abilities[]` per round are the check). The podium bed was not listened to. The per-round distribution of banked food is measured on bots only (BL-282, closed). The profile portrait, READY in Free mode and the Featherweight Hauler oracle run were never checked.
- **Pending.** BL-272, BL-276, BL-279, BL-283 to BL-286, BL-288 and BL-289 in `docs/BACKLOG.md` (record the oracle baseline on `develop`, ramp NIT guards, hits-taken idea, daily.moves_10 tightness, Good Rounds tiers per kit in time, the simulator carried-food counter). Wording gaps: records say "Assassin" where the game says SNEAKY; no row for "{class} only" on class records; `progression.goal.tier.reached`, `progression.ramp.done`, `progression.grain.balance`, `profile.stat.grain`, `ramp.class.locked` are defined and unused. DQ3: bonus Grain is re-derived from live content on every load. DQ4: mastery is per class, not per kit. `AutoTestDriver` sets `MenuUiController.AutoTestBypassRamp` (dev tools only).
- **Architecture check 2026-12-01 (grade B, run on `d816ca88`, fixes in `cc80e662`).** Fixed PA-01..PA-12: `UiElements.Query` and `SetShown` in the progression UI, the plate-write guard scans every `ChickenController` partial, `Profile.uss` at the 30 px menu floor (CODE-UI-13), a Debug fold-time log in `ProgressionService.HandleOutcome`, comment rot. The eight decisions were answered the same day (PA-13b, 14b, 15a, 16b, 17a, 18a, 20a, 21a) and applied in `8136887e`..`56186798`, rules in `b9aab68b`; protocol 4 fingerprint is now `b5d8c2e5`; the Spoiler kit lock message now reads Assassin; the Progression compendium page is `docs/site/progression.html`. Still open: BL-294, BL-295: https://claude.ai/artifact/R586ZjUwtmQ1uUPojYY146. Mechanical-check tool: `mutable_public_registry` no longer flags methods, `ugs_outside_service` allows `App/RemoteConfigBalanceSource.cs`. Full EditMode run 5079 of 5079 after the decisions.

---
## 2026-12-02 - Small audit fixes (BL-249..251, 253, 254, `develop`)

- Thief perk text and compendium describe loot mark v2; the rc tag now needs a tree with no untracked files either; `ThiefLoot` logs a missing config or cargo once; `Thief.asset` serializes the nine v2 fields (same values); the compendium's Oracle column is from the 2026-12-02 report (Speedy and Warrior no longer reach 40 inside the clock there, so the SCT prose next to it is out of line with the numbers).
- Batch EditMode 4639/4639. Not played; the compendium Artifact is not republished; `build.ps1` was parse-checked, not run. No prefab wiring needed.
- **BL-252 not done:** the marked bird's `SlowMultiplier` is computed only on its own state authority and is not replicated (only the `ControlVfx.Slowed` flag), so a bot cannot read a remote bird's slow. Needs a decision: replicate the factor, estimate from the flag, or apply it only to birds this peer owns.

## 2026-12-02 - Review of loot mark v2 and build tooling; the EditMode suite is RED (BL-235)

- A static review of `b12399c5..a3bbe248` filed BL-235..248 and fixed the tag scripts (`40df330f`; BL-236, BL-241 in part).
- **Suite, batch, at `e1613b44`:** 4636/4638. Failing: `OracleReferenceTests.Measured_EqualsTheAcceptedReference` and `MatchSimFarmTests.FourStandardFarmers_...(CentreFirst)`; both follow the 2026-11-27 speed change by all appearances (the second not investigated). Candidate `v0.1-rc+26476131` carries these.
- **Suite green again (2026-12-02, BL-235 closed):** batch EditMode 4638/4638 (`Captures/tests/editmode-20261202-audit.xml`, not committed). `OracleReference.asset` re-recorded with `OracleMenu.RecordBatch`, prices kept: `Fatty_Hoarder` 19.11 s, `Fatty_Bulwark` 19.62 s, `Warrior_Enforcer` 58.06 s (the other three entries did not move). The farm equivalence test was not a simulator defect: with the walk speed swept from 10.0 to 12.5 the CentreFirst rank gap between `FarmSim` and `MatchSim` is 0, 1, 3 or 4 food by arrival tick alone (4 also at 10.1), the other routes never differ and the totals are 140/140 at every speed; its rank tolerance is now one peck plus the largest last bite of a pile (3 + 1 on the shipped data), the total stays within one food. Candidate `v0.1-rc+26476131` was cut before these two commits; they change a test and an editor-only reference, no shipped behaviour. Not updated: the "Oracle: seconds to 40" column of `docs/site/mechanics.html` still shows a 2026-11-21 report for every class.
- **Needs a decision:** BL-240 (bot freezes on an uncatchable mark), BL-244, BL-245.

## 2026-11-27 - Thief loot mark v2 and flatter class speeds, shipped to Play (BL-217, `develop`)

- **Two commits on `develop`:** `4ffb32f3` the loot mark rule v2 (candidates carry 6, last resort 1; soft 8 m home radius; never the same victim twice in a row; kept through Steal cooldown unless he goes home or drops below 3; stalled draw after 5 s of nothing; the bot drops a mark it cannot reach); `d052ff55` class speeds Fatty 10.9, Warrior 11.3, Sneaky 11.4 (Speedy 12.15 unchanged). Detail: the design doc's "v2" section and its 2026-11-27 additions.
- **Build 26476131** (candidate tag `v0.1-rc+26476131` on `d052ff55`): Windows, APK and the Play bundle. Maestro uploaded and published the bundle by hand. **Built from a dirty tree** (BL-242): other sessions' uncommitted test files were in the build, so the binaries are not exactly `d052ff55`, and `release.ps1`'s premise "the release is what was tested" does not hold for this candidate. The extra files were editor tests, not shipped code, as far as was recorded, but that was not verified. Before promoting it to a release, rebuild from a clean tree and cut a new candidate (the clean-tree check in `build.ps1` now also counts untracked files, BL-250).
- **Measured, not played:** Thief 13 to 17 % wins (floor 20 %), 1.6 to 1.9 marks paid per match; speed change neutral. Maestro's call: the feeling in play decides. Open: bounty 10 (declined for now), a counter for "mark dropped as not catchable", Fatty_Hoarder 46 % with P0 vs 18 % with P1, Bulwark P1 34 %.

## 2026-11-26 - Warrior feedback fixes and the one-button build (BL-232, BL-231, `develop`)

- **Play Console (2026-11-26):** the bundle `CluckWars-0.1-26474357.aab` (build cut from `01548e5`, the commit before this note) and its native debug symbols zip are uploaded to the internal-testing track as a **draft** release (version code 26474357); it is not rolled out to testers. The R8 mapping came with the bundle. The upload went through the Play Console in Chrome with the file split into 9 MB parts (the browser tool caps a file at 10 MB) and checked by SHA-256 on both sides.

- **Three feedback fixes, each on a Maestro answer:** `4b85f5e1` the Steal amount is a corner chip `.cw-hex-stealchip` on the hex (WF3; the centre label path `RefreshStealAmountDigit` is gone); `3add3b75` floating pops at one bird stack upward from the shared spawn (stagger; `FloatingTextStackStep/Max/Radius`, `FloatingTextStackTests`); `cc02f1d5` `TAKE +n` wears `WarriorDebtColor` orange (`TakePopColourTests`).
- **One-button build (`8b3c1145`, BL-231):** `toolsuilduild.bat [-Target All|Windows|Android|PlayStore|TestSession]` sets the `DOTNET_*` variables, retries a build-tool crash and judges from the log; see `docs/TESTING.md` "Building from the command line".
- **NOT verified:** no frame ever caught two pops at one bird (stacking is covered by unit tests only); `TAKE +n` can still sit behind the LOOT pill and the You nameplate; the chip frame was taken only on the phone-size HUD, not PC; the Enforcer debt pips look is to be redesigned later (BL-233).

## 2026-11-26 - Warrior kit feedback: the fresh marker, debt pips, "you owe", the Steal hex amount, the Bully's take and lock (G9, BL-227, `develop`, not pushed; BL-227 stays open: the Enforcer icon and the G9f feedback audit are not done)

- **Closed later the same day:** the Enforcer icon is real (`Icon_EnforcerPassiveSO.png`, a ledger card with three tally strokes and a kernel; generator `tools/art/enforcer_icon/make_enforcer_icon.py`, same GUID), `librarian` brought FILE_STRUCTURE, TESTING and CODE_RULES in line, the Kit Lab page was republished with both kits (no delta published), suite 4607 / 4607 in batch. Still open: the G9f feedback audit, the 4-client session (G10) before any build, and Maestro's answers on the report page https://claude.ai/artifact/7pgjXoYoic76dVB5aitnWw (WF1 to WF6).
- **Built (presentation only, no gameplay value, no networked field, no RPC):** `Visuals/WarriorFeedback.cs` (a scene-level adapter created by the first `RivalIndicator`, like `LootFeedback`) reads the kits' replicated state every frame and binds the local chicken's `HitStealTaken`, `FreshHit`, `DebtGained`, `DebtCashed`; `Visuals/WarriorFeedbackRules.cs` holds the pure decisions; `UI/MarkHudController.Warrior.cs` draws four rival tags and the victim's cue from `Assets/UI/MarkHud.uxml` / `MarkHud.uss`. **Enforcer (own view only):** a mint FRESH pill with a draining bar over a rival while `IsFreshFor` holds (full while it casts its Peck); debt pips over each rival that owes (the cap is drawn, the held count filled) with a thin decay bar from `DecayLeftOn`; `OWES xn` pop over the rival on a gain, `FRESH!` on a fresh hit (no number, because a cash in the same moment can already have spent the count; one word, not two, for the same hit), `PAY UP +n` over its own bird on a cash (n = the bonus from the event); the Steal hex centre shows `+n` in the debt colour while the Steal is ready and the hex's own in-range pip is on (`AbilitySlotOverlay.IsHot`), n from `StealAmountOn` for the nearest carrier, clamped to the victim's load and the beak's room (`RefreshStealAmountDigit`, after the egg digit; a cooldown keeps the centre). **Weak spot:** the label is the whole hex, so the digit sits over the Steal icon; in the capture it reads but with effort. A corner chip would read better and was not built. **Victim:** `YOU OWE xn` pill over its own nameplate, bordered in the Enforcer's player colour, with the pips and the decay bar; gone when cashed or decayed (it reads the replicated arrays, so it needs no event). **Bully (own view):** `TAKE +n` pop (n = `LastHitTake`) and a lock pill (the shared lock glyph and a draining bar, `LockLeftOn`) over a rival it just took from. **Bully's victim:** nothing was missing: a hit-steal goes through `ChickenCargo.StealFrom`, whose `DrainForThief` bumps `StealEventId` and `LastThiefId`, so the victim already gets the flying kernels, the attacker direction, `ROB -n` and the cargo-loss hit beat; `TheBullyVictim_AlreadyGetsTheFoodLostFeedback_ThroughTheSamePathAsASteal` pins it.
- **One food gain, one pop:** the kit pops name the take and the cash bonus, and `HitFeedback.OnCargoChanged` takes that share off the plain `+n` (`WarriorFeedback.TakePendingFood`, the same split as the Thief's `LOOT +n`); a hit-steal therefore shows `TAKE +n` and no second `+n`, and the hold-until-the-kernels-land of the plain pop does not apply to it.
- **Names:** palette `WarriorFreshColor`, `WarriorDebtColor`, `WarriorLockColor` (`FeedbackPaletteSO`, re-authored in `FeedbackPalette.asset`), `FeedbackTuning.Warrior*` (pip slots 6, tag gap, pending-food frames, fresh low-fill opacity); keys `hud.pop.hitTake`, `hud.pop.debt`, `hud.pop.fresh`, `hud.pop.debtCash`, `hud.badge.fresh`, `hud.badge.owe`, `hud.hex.stealAmount` (`UiKeys`, `UiText.csv`). The word "extortion" is nowhere.
- **Placement:** tags sit beside the rival's nameplate (right, left when the panel ends), not above it: the stack above is the status badges' and the pops'; a rival whose plate is off the panel gets none (the first capture pinned its FRESH pill to the screen edge). The owe cue sits beside the local "You" plate.
- **Captures (real frames, dev-tools Windows player, solo, 1280x720, PC):** new dev harness `-cw_warriorshots` (`Diagnostics/AutoTestDriver.Warrior.cs`, `AutoTestConfig.WarriorShotsKey`) photographs each state the first time the HUD really draws it (`MarkHudController.FreshPillShownNow` etc., `TouchControlsController.StealAmountShownNow`); one dev hook, logged: after 6 s with no owe cue yet, a bot Enforcer reports a Stun hit on the local chicken through `EnforcerDebts.OnHit` (a bot Enforcer rarely picks the local one). Frames in `Captures/g9-final/` (git-ignored): `warrior-fresh-pill`, `warrior-debt-pips-and-owes-pop`, `warrior-pop-fresh-payup-and-youowe`, `warrior-steal-hex-amount`, `warrior-you-owe`, `warrior-bully-lock`, `warrior-bully-take-pop`. Not verified: phone sizes and touch HUD, Reduced Motion, a hit-steal victim's own screen, the pops of a remote peer, the `warrior-pop-cash` frame of the final build (the earlier build showed it).
- **Tests:** new `WarriorFeedbackTests` (16: rules read from the shipped Enforcer, words and placeholders, palette entries and distance from the other marks, UXML elements and USS rules, placement, `cw_warriorshots`, source guards: no network state, own view only, the split, the hex chain, the victim path). Suite 4607 (baseline 4591 plus 16), 0 failed.
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE (`Visuals/WarriorFeedback.cs`, `WarriorFeedbackRules.cs`, `UI/MarkHudController.Warrior.cs`, `Diagnostics/AutoTestDriver.Warrior.cs`, `Editor/Tests/WarriorFeedbackTests.cs`); TESTING.md (`-cw_warriorshots`, its shot names and the one dev hook); rules docs: CODE-UI-09 (the owe cue is last in `MarkHud.uxml`), CODE-ASSET-13 (the palette gained three fields), CODE-TEXT (the seven keys); `docs/FEEDBACK.md` (G9: what each state looks like, once the captures are judged); `HideBeatTests.FloatingText_EverySpawnAtABirdGoesThroughTheGate` allows `victim` as the first argument, which `WarriorFeedback` uses.

## 2026-11-25 (late night) - Warrior identity: the Bully and the Enforcer are live in the shipped data, Relentless is shelved, the Kit Lab knows both (G7 and G8, BL-226, BL-222, `develop`, not pushed; no build cut, the HUD cannot show the rules yet)

- **Built (spec section 16, slice G7, one commit):** `Enforcer.asset` moved from `Data/Simulator/` to `Data/Abilities/Passives/` (guid kept, the folder is gone) and replaced Relentless in `AbilityRegistry.asset` (same seat); `Relentless.asset` is `Retired` (kept: a parked idea, its `RelentlessPassiveSO` and kit are untouched). `ChickenSubclass` / `ChickenSubclassFlags` member 1 is now `Warrior_Enforcer` (value and bit unchanged, so serialized data and `CluckShock.asset SignaturePreEquippedBy: 1` keep working); `EnforcerPassiveSO.IsSignature` is true, so the Enforcer is the Warrior's default pick. `Bully.asset` kit is Peck / Shadowstep / WingSlam / CluckShock (no Steal; the Free-mode pre-equipped Steal stays on `Snatch.asset`). Values: Bully `HitStealStun` 2, `HitStealShove` 2, `HitStealSlow` 0, `HitStealLockSeconds` 3, `PeckCooldownMultiplier` 1.4 (cooldown x0.75 kept, Peck excluded); Enforcer `FreshSeconds` 1.5, `FreshBiteShare` 0, `DebtSteal` 2, `DebtCap` 3, `DebtSeconds` 6, `PeckCooldownMultiplier` 1.2, cargo unchanged (the Warrior's 20). Cargo: the spec states no cargo change for the kits, so none was made.
- **Text:** perk lines and details of both passives are templated from the fields (`perk.bully.*` with `pct`, `peck`, `stun`, `shove`, `lock`; new `perk.enforcer.*` with `fresh`, `steal`, `cap`, `secs`, `peck`; `[UiArgs]` on the keys); the old "Farms exactly like a naked Warrior" and "Applies to every move except Peck" lines are gone. The asset `Description` of each is its line template (line plus detail is past the 140-character strip). `BotEngageRules` typo "A Enforcer's" fixed.
- **Deny list:** `FreshBiteShare` joined `BalanceBook.DeniedFields` (`EnforcerPassiveSO`), `tools/balance/schema.py` `DENIED` and the Kit Lab `DP_DENY` (the game plays no food bite; BL-229 parked). CLAUDE.md's "What a delta cannot change" line is Maestro's to extend.
- **Oracle reference:** `OracleReference.asset` re-recorded with `OracleMenu.RecordBatch` (prices kept; the Enforcer's price is 0, Relentless's 5 is gone with its entry): `Warrior_Enforcer` 57.2 s and `Warrior_Bully` 56.3 s of best foraging (Relentless was 21.5 s with its price of 5, the Bully 48.6 s); the oracle is a guide, no test pins a win rate. The match records (`MatchRecords`, history of win rates) were NOT re-recorded and still name `Warrior_Relentless`.
- **Tests changed (behaviour legitimately moved, intent kept; baseline 4581, now 4583 with two new tests):** `WarriorPassiveDataTests` (`Enforcer_IsRegistered_RelentlessIsShelved`, `ShippedBully_HitStealIsOn_AndItsKitHoldsNoSteal`, `ShippedEnforcer_FreshAndDebtsOn_NoFoodBite`, new `FreshBiteShare_IsDeniedToADelta_TheGamePlaysNoFoodBite`; relations, not restated numbers; `ShelvedRelentless()` helper loads the parked asset by path), `PerkTextTests` (Bully and Enforcer expectations, the Bully description is now the line template, Relentless text pinned on the shelved asset, new `EnforcerAsset_Description_IsTheLineTemplate_WithTheCurrentNumbers`), `FixedKitTests` (kit table, old-order restore, slot 2 of a kit with no movement ability is its second attack: the Enforcer joins the Fatty), `BotEngageRulesTests.ShippedWarriorKits_EachGateOpensOnAStealOrAHitThatPays`, `DataIntegrityTests` (default Warrior is the Enforcer; roster scans skip retired passives), `SimplifiedAbilitiesTests` (kit roles, retired count 19 to 20), `OracleKitsTests` (Peck multiplier per kit, the shelved label), `OracleRosterTests` and `WhatIfSpecTests` (the swap is now `{"Enforcer":"Relentless"}`), `WarriorSpecializationTests`, `CooldownsKitsSlipperyTests`, `CasterStunCountdownTests` (Relentless read from its asset, ceilings checked with and without it seated), `MatchWarriorTests` (the two `ShippedOff_PlaysExactlyAsBefore` became `OffFacts_PlayExactlyAsTheNakedKit` and `_Enforcer`), `PreEquippedLoadoutTests` / `PlayAgainFlowTests` / `ContractsAndEnumsTests` (the renamed enum member), `AbilitySystemTests` (no Simulator folder). Python: new `tools/balance/tests/test_make_delta.py` (FreshBiteShare refused).
- **Protocol:** `NetworkProtocol.Version` stays 3; `NetworkProtocolTests` needed no fingerprint change.
- **G8 (Kit Lab and balance tools, second commit):** `tools/balance/kitlab_map.py` gains `peckSlow` (`PeckCooldownMultiplier`, a percentage: `1 + v / 100`) and the plain-number keys `hitStun`, `hitShove`, `hitLock`, `fresh`, `debtSteal`, `debtCap`, `debtSecs` (`FreshBiteShare` has no key: deny-listed); `kitlab_to_proposal.py` sends an edit on a passive that is not in the registry (the retired Relentless) to `needsBuild`; `kitlab.template.html` hides retired passives, puts the Enforcer first, adds Warrior-only stat rows and the `DP_PASSIVE` mirror, and its Warrior rules text names both kits; `export_kitlab_data.py` marks `retired` and joins a folded multi-line `Description` (it was cut at its first line); `schema.py` now reads `[Min(Owner.Const)]` (the `PeckCooldownMultiplier` floor of 0.25 that `BalanceBook` enforces and the tools did not know). Tests: `test_kitlab.py` round trip for every new key (Kit Lab to delta to Kit Lab), a Kit Lab edit of the Bully's take or the Enforcer's `DebtSteal` becomes a valid delta, the page mirrors the Python mapping and the deny list, `make_delta` refuses `FreshBiteShare` (`test_make_delta.py`). 39 Python tests green (`python -I -m unittest discover -s tools/balance/tests -t tools/balance/tests`). **Not done on purpose:** the Kit Lab artifact (`BfxAferJSCtfC7qPi6Gagb`) was not rebuilt or republished (`/balance kitlab` does that), nothing was published, no UGS call; the page's JavaScript was syntax-checked (`node --check`) but not opened in a browser.
- **Maestro wiring steps:** none (no prefab or scene changed).
- **Unverified:** nothing was played; the rules and both kits are live in the data but only a four-client session (G10) shows them through the real relay. The shipped Enforcer's worst 5 s loss (6.7 mean in the simulator) is above the go limit of 6 (spec 16.9-5, accepted by default). The Kit Lab artifact was not rebuilt or republished and no delta was published.
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE (`Enforcer.asset` under `Data/Abilities/Passives/`, `Data/Simulator/` gone, new `tools/balance/tests/test_make_delta.py`; `python -I tools/docs/file_structure.py check`); ARCHITECTURE_RULES: ARCH-DATA-14 (deny list gains `FreshBiteShare`), ARCH-NET-21 (version 3); CODE_RULES: the test names `BotEngageRulesTests.ShippedWarriorKits_BothHoldSteal_SoNoShippedBehaviourChanges` (now `_EachGateOpensOnAStealOrAHitThatPays`) and `MatchWarriorTests.ShippedOff_PlaysExactlyAsBefore` (now `OffFacts_PlayExactlyAsTheNakedKit`, and `_Enforcer`) in the simulator/mirrored-rules paragraph, CODE-TEXT-06 (the new perk args), the "shipped off" wording for the Warrior kits; TESTING.md (`-cw_perk Warrior_Enforcer`, the swap `{"Enforcer":"Relentless"}`); the compendium `docs/site/index.html` (CODE-PROC-13) with the shipped values above.

## 2026-11-25 (night) - Warrior identity in the game, slices G1 to G6: shared rules, the Peck fresh state, hit-steal, debts, the bot; every value still off (BL-226, BL-228, `develop`, not pushed; nothing a player sees changes)

- **Built (spec section 16, one commit per slice):** G1 (BL-228) per-kit foraged / stolen / banked / trips / Peck casts in the what-if (`SeatCounters.PeckCasts`, `EconomyShareLine`, `economy` numbers); G2 `HitAffectRules` (the simulator calls it) and `StealRules.MaxSingleSteal` / `MaxReach` covering hit-steal and the full debt bonus; G3 the Peck fresh state on `AbilityController` (`FedTick`, `FedStateId`, `FreshStateId`, `BittenStateId`, `RPC_MarkBitten`, fed note only in the `ToCargo > 0` branch of `RPC_SettlePeck`), **`NetworkProtocol.Version` 3**; G4 `ChickenHitSteal` + `HitStealLedger` (the Bully's take, only through `ChickenCargo.StealFrom`, lock given back on a settle of 0) and `ReportHit` from `StunBurstAbilitySO`, `CluckShockAbilitySO`, `SlowAbilitySO`; G5 `EnforcerDebts` + `DebtBook` (per-rival count and decay window, Snatch reports its hit first and asks `DebtRules.StealAmount`); G6 `BotController` mirrors P0's four branches (`HitForFood`, `WorthAHit`, `WorthAFight`, `EnforcerOverlay`) in P0's order.
- **Shipped off:** `Bully.asset` amounts 0, `Enforcer.asset` unregistered (`FreshSeconds` 0, `DebtSteal` 0), Relentless still on the roster. With these values every new rule returns at its first line, so the game plays as before. Both components are on `Chicken.prefab` (and so on the Doppelganger variant, re-baked by Fusion; no Maestro wiring step).
- **Deviations from the plan (all small):** the cargo tells `ChickenHitSteal` and `EnforcerDebts` that a request was opened (`OnStealOpened`) **before** it sends the drain, instead of the plan's `StealFrom(..., out requestId)` overload: a victim this peer also owns (bot, solo) settles inside the send, so a lock or pending cash recorded after the call would miss its settle; `StealFrom` keeps its old signature. `ChickenHitSteal` is a second non-ability `StealFrom` caller (test list updated). `PredictSlowLands` added next to the two predictions of the plan (the Slow hit job needs one).
- **Tests changed (behaviour legitimately moved, intent kept):** `MatchWarriorTests.Sim_CallsTheSharedRules_NotCopies` (looks for `HitAffectRules.StunAffects/ShoveMoves`, `HitAffectRulesTests` pins that they call `IncomingExtends`); `StealRulesTests.SpineCoatIsTheOnlyStealer...` (adds `ChickenHitSteal.cs`); `StealProofTests` x2 and `ThiefLootGameTests` x1 (Snatch's call now carries `thief.Debts`); `NetworkProtocolTests` (version 3, fingerprint refreshed per slice).
- **Review fixes (BL-226):** hit jobs predict before they send (a same-peer victim no longer hides a Stun), `FreshSpendBook` spends a fresh state once per round trip, one victim field per `EnforcerDebts` event id (fingerprint refreshed, version still 3), `BiteRules.NextFreshState` skips the bitten id, stale debt asks expire and clear; the wrong-prediction race is accepted and now documented. No prefab wiring needed.
- **Unverified:** nothing was played. Only a live session shows the real round trips: that a hit-steal drains and credits through the relay with zero `rejected RPC_DrainStolen` / `RPC_MarkBitten`, that the caster's "affected" prediction agrees with the victim's own decision at the edges (a stun that does not extend, a shield that goes up inside the round trip), that `IsFreshFor` reads the same state on a proxy, and that the bot's free casts fire. The numbers behind it are the simulator's, not a game measurement.
- **For G7:** the shipped values go in the assets; `Bully.asset` kit swaps Snatch for CluckShock; `EnforcerPassiveSO.IsSignature`; `FreshBiteShare` joins `BalanceBook.DeniedFields`, `tools/balance/schema.py` `DENIED` and the Kit Lab `DP_DENY` in one commit; the Enforcer replaces Relentless in the registry. Two Enforcers hitting one fresh rival inside one round trip can both stack (open question 16.9-7, accepted).
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE (new `Gameplay/HitAffectRules.cs`, `HitStealLedger.cs`, `ChickenHitSteal.cs`, `DebtBook.cs`, `EnforcerDebts.cs`; tests `HitAffectRulesTests`, `PeckFreshStateTests`, `HitStealLedgerTests`, `WarriorGameRulesTests`, `DebtBookTests`, `BotWarriorOrderTests`); ARCHITECTURE_RULES: ARCH-NET-05 (bound covers hit-steal, the debt bonus and the hit reach), ARCH-NET-07 (hit-steal and the inflated Steal in the food-transfer list), ARCH-NET-15 (the fresh state as a tick stamp plus ids: named exception), ARCH-EVT-02 (`HitStealEventId`, `FreshHitEventId`, `DebtEventId`, `DebtCashEventId`), ARCH-NET-21 (version 3); CODE_RULES CODE-DESIGN-10 (the steal minimum governs hit-steal too); ARCHITECTURE.md (the chicken's components); Appendix A for the stale lines of spec sections 4.4, 5 and 11.

## 2026-11-25 - Warrior identity in the match simulator: the Bully's hit-steal, the Enforcer's break and debts (BL-222, `develop`, not pushed; nothing changes in the game)

- **Built (simulator only, everything shipped off):** pure rules `HitStealRules`, `PeckBreakRules`, `DebtRules` (+ `BotHitStealRules`, `BotBreakRules`), three `PassiveAbilitySO` virtuals, the Bully's four hit-steal fields (all amounts 0), the unregistered `EnforcerPassiveSO` with `Data/Simulator/Enforcer.asset` (outside the Abilities folder: the roster tests treat every asset in it as shipped), the what-if roster swap (`"roster":{"Relentless":"Enforcer"}`, `OracleRoster`), hit-steal, breaks, debts, overflow and `CapacityOf`/`SeatView.Capacity` in `MatchSim`, both policies, the Warrior block of the match report and the what-if. Maestro's rulings folded in: `BreakCooldown` gates breaks only; debt lifetime is data (`DebtsClearOnBank`, shipped false).
- **Also committed:** Thief loot bounty 8, steal x1.6, capacity 16 (Maestro 2026-11-25).
- **Results:** `docs/superpowers/specs/2026-11-25-warrior-identity-design.md` section 14. No scenario passes the go measures; the new Bully kit is 58 % in P1 even without the hit-steal; the break is rare (0.3 a match) because a 0.4 s cast leaves a bot about 0.1 s after its reaction.
- **Unverified:** the game's bot (`BotController`) does not call the new rules yet; nothing was played in a real match.
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE (`Gameplay/HitStealRules.cs`, `PeckBreakRules.cs`, `DebtRules.cs`, `BotHitStealRules.cs`, `BotBreakRules.cs`, `Abilities/Passives/EnforcerPassiveSO.cs`, `Data/Simulator/`, `Balance/OracleRoster.cs`, tests `HitStealRulesTests`, `PeckBreakRulesTests`, `DebtRulesTests`, `WarriorPassiveDataTests`, `OracleRosterTests`, `WhatIfSpecTests`, `MatchWarriorTests`, `BotWarriorRulesTests`); rules: guards `MatchWarriorTests.EveryCapacityRead_GoesThroughCapacityOf`, `Sim_CallsTheSharedRules_NotCopies`, `ShippedOff_PlaysExactlyAsBefore`, the extended `ScriptedPolicyTests.P0_CallsTheGamesOwnFunctions_NotCopiesOfThem`; `AbilityIconStyle` has a `EnforcerPassiveSO` entry sharing Relentless's art.

## 2026-11-25 (evening) - Enforcer reworked in the match simulator: fresh hits, per-enemy debts, no bite food (BL-222, `develop`, not pushed; nothing changes in the game)

- **Rule (Maestro):** a hit on a fresh rival (mid Peck-cast, or `FreshSeconds` after its Peck landed with food) takes no food; it only stacks one extra debt on that rival, on top of the hit's own +1. Debts are per enemy and inflate the Enforcer's Steal on that rival by `DebtSteal` each; the Steal that takes food cashes them. The old bite is data, `FreshBiteShare` on `EnforcerPassiveSO` (shipped 0; 1 = the victim's whole `PeckAmount`). Kit Peck, WingSlam, CluckShock, Snatch; `Enforcer.asset` stays unregistered in `Data/Simulator/`.
- **Built (spec section 10.1, R1 to R4 in one commit):** `BiteRules`, `BotEnforcerRules`, reshaped `DebtRules`; the break, the debt room, the overflow and `BotBreakRules` are gone; sim `EnforcerHit`/`IsFresh`/`AddDebt`/`DecayDebts`/`ClearDebts`; counters `FreshHits`, `Bites*`, `Debt*`, `StealFood`; P0 `EnforcerOverlay` + `WorthAFight`, P1 `EnforcerTake` + `EnforcerBuild`. Suite 4523 green.
- **Then (same evening, BL-223 to BL-225):** `PeckCooldownMultiplier` on every passive (shipped 1; per-kit foraging lever, game and simulator); `BotEngageRules` (a Brawler engages only with a Steal or a hit that pays: the Steal-less Bully kit went from 1 to 7 % to 46 / 57 / 41 in P0 / P1 / mixed); P1 `DenyLead` (the denial bonus follows the take; P1 results before it are not comparable). Suite 4530 green.
- **Results:** spec section 15. Bully hit-steal 2 / 2 at Peck x1.4: P0 26.9, P1 27.1, mixed 22.4. Enforcer: x1.0 too strong (anchor 33.6 / 35.6 / 31.2), x1.25 too weak (22.0 / 17.5 / 18.9); about x1.1 with debt steal 1. Fresh hits are rare (0.7 to 0.9 a match); the old bite (`FreshBiteShare` 1) adds 2 to 4 points. Maestro decides.
- **Unverified:** the game's bot and rules do not call the Enforcer or hit-steal rules; the P0 / P1 gap stays wide for plain Steal kits (Relentless 10 / 32): a bot question.
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE and rules docs: `Gameplay/BiteRules.cs`, `BotEnforcerRules.cs` added; `PeckBreakRules.cs`, `BotBreakRules.cs`, `Editor/Tests/PeckBreakRulesTests.cs` deleted; new `Editor/Tests/BiteRulesTests.cs`; `MatchWarriorTests.Sim_CallsTheSharedRules_NotCopies_Enforcer` guards the shared-rule calls.

## 2026-11-25 - Maestro's values: execute bounty 15, Spoiler 30, Thief 15; the Thief bot no longer retreats from its marked rival (BL-217, BL-220, `develop`, not pushed)

- **Values** (Maestro 2026-11-25): `MatchConfig.asset` `ExecuteBounty` 17 to 15; `Spoiler.asset` `MinimumCapacity` 25 to 30 (and the `SpoilerPassiveSO` default); `Thief.asset` `MinimumCapacity` 20 to 15. The stored descriptions of both passives carry the new numbers. Older entries below that quote 17, 25 or 20 are history.
- **Bot defect (BL-220):** at Thief capacity 20 the P0 win rate fell to 22.4 % (35.9 % at 19). A Thief at capacity 20 holds a full-bounty load without banking (room 10 still fits the next bounty), and the retreat rule (loaded, rival within the danger radius) took 37 015 thinks with a live mark against 909 at capacity 19: the marked rival closing in sent the Thief home. `BotLootRules.Retreat` skips the retreat while the Thief pursues a live mark, in `BotController` and `ScriptedPolicy`. After: capacity 20 P0 35.4 %, capacities 14 to 19 unchanged within noise. Unverified: the game's bot in a real match (BL-220 test step).

## 2026-11-24 - Thief loot mark in the game, slice B: what the Thief and the marked rival see (BL-219, `develop`, not pushed)

- **Owner's rulings** (Maestro, 2026-11-24): only the Thief and the marked rival see the mark and the reward; the identity is a **bag of coins**, never a crown; the clock prize stays but has no feedback of its own. Everyone else sees nothing.
- **Built** (full table with files: `docs/FEEDBACK.md` section 13; design section 22): `LootPresentationRules.Resolve` is the one gate; `LootFeedback` (scene-level, created by the first `RivalIndicator`) publishes `LootFeedback.Current`; the Thief gets the coin-bag marker (on the rival's emphasised arrow outside the circle, over its head inside, pinned to the edge otherwise; a lock or egg badge when a wall or shell blocks), gold ground brackets inside Steal's reach (`IndicatorRange` of the Steal ability; grey when blocked), the Steal hex dot (empty and filling with the cooldown, gold from `LootLeadSeconds` before Steal is ready, pulsing in reach), `LOOT +n` with a strong buzz (n from the event, the `+n` grab pop is cut by it) and `SAFE` on a refusal; the marked rival gets a coin-bag badge reading LOOT over its nameplate, `MARKED!` with a short buzz and a bag on the Thief's arrow. A hidden (Hide) rival hides the bag from the Thief.
- **Placeholder icon:** `CoinBagGlyph` (`UI/`) paints a sack, tie and coin with `Painter2D` in the palette's gold, ink and cream. Hand it to the 2D artist; the three elements that call it (`LootBag`, `LootBadgeBag`, `LootArrowBagGlyph`) then take a USS background image instead.
- **Words** (working, for the narrative designer): `hud.pop.marked` MARKED!, `hud.pop.lootTake` LOOT +{n}, `hud.badge.loot` LOOT. The Thief and Spoiler perk lines were rewritten for a child (numbers still from the data; `Thief.asset` and `Spoiler.asset` descriptions follow, `PerkTextTests` templates too). `MARKED!` is also the Death Mark's word: one word for both marks is the narrative designer's call.
- **Palette:** `FeedbackPaletteSO.LootGoldColor` and `LootEmptyColor` (asset updated). No new networked property, no RPC, `NetworkProtocol.Version` stays 2.
- **Reused, with small seams:** `HuntBrackets` gained `Create(parent, log, name, reportsToStatics)`, `ApplyColour` and `IsShown` (the Hunt's statics are untouched by the loot set); `MarkFeedback.IsMarkedByLocal` / `MarkArrowTint` also answer for the local Thief's marked rival (so `RivalIndicator` and the marker's anchor logic are the Hunt's own); `MarkHudController` is `partial` (`MarkHudController.Loot.cs`); `ThiefLoot.MarkedStealRefused` is a plain local event raised on the Thief's authority.
- **Tests:** `LootFeedbackTests` (the three roles, the hex dot against the Steal cooldown and the passive's lead through a `BalanceBook` preview, reach read from the Steal ability, blocked and hidden, the pop amount from the event, the brackets leaving the Hunt's statics alone, UXML and USS names, no `[Rpc]` / `[Networked]` / literal colours / clock prize in the loot files).
- **Seen on screen (batch build, no editor; `Captures/loot-slice-b/`, not committed):** a dev-tools Windows build run with `-cw_perk Assassin_Thief` (solo, bots) at 1280x720 (`pc/`) and 540x960 with `-cw_touchhud` (`phone/`, `phone/sheet.png`). Seen: the bag marker riding the emphasised gold arrow (and pinned at the edge when no arrow); the Steal-hex dot pale and small while the mark is coming, solid gold while one is up (desktop strip and phone arc); on a bot Thief's mark, the marked rival's LOOT badge over its own nameplate and the bag on the Thief's arrow. NOT seen: the ground brackets inside reach, the dot pulse, the blocked badges (lock, egg), the `LOOT +n` and `MARKED!` pops, the hop and the badge fade, the Hide case, the victim badge on the phone layout. The Steal-hex dot is small (18 panel px, the Hunt dot's size): check it on the Pixel.
- **Steps to see it (about two minutes, a dev-tools Windows build, no editor):** `.\tools\test-session\scenario-pc.ps1 -Mode solo -Perk Assassin_Thief -Rounds 1 -ExtraArgs '-cw_shots 6,10,14,20,26 -cw_shottag loot'` (Thief view; PNGs in the session's `shots`), add `-Width 540 -Height 960 -ExtraArgs '... -cw_touchhud'` for the phone layout; for the marked rival's view play a Fatty with `-BotPerks 'Assassin_Thief,Assassin_Thief,Assassin_Thief'`. Look for: the gold dot filling on the Steal hex then going solid; the bag on one rival (arrow when it is far); brackets and the pulse inside reach; `LOOT +10` after a marked steal; on the victim's screen the badge, `MARKED!` and the bag on the Thief's arrow.
- **Not done / owner's choice:** the final words (narrative designer); the bag art (2D artist); the victim's badge is not a `ChickenStatusBadges` row (needs a sprite wired on `Chicken.prefab`, an editor task); no sound of its own beyond the Steal's hit-confirm.
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE (new `Visuals/LootFeedback.cs`, `Visuals/LootPresentationRules.cs`, `Visuals/LootHexRules.cs`, `UI/MarkHudController.Loot.cs`, `UI/CoinBagGlyph.cs`, `Editor/Tests/LootFeedbackTests.cs`; slice A's `Gameplay/ThiefLoot.cs`, `Gameplay/MarkedStealBook.cs`, `Editor/Tests/ThiefLootGameTests.cs`, and the review commit's `Networking/NetworkProtocol.cs`, `Editor/Tests/NetworkProtocolTests.cs`); ARCH-NET-07 (the marked-steal path, the seven-site `Cargo +=` allow-list), ARCH-NET-14 (`ThiefLoot`, `NetworkProtocol.Version` and its guard), ARCH-EVT-02/03 (`LootTakenEventId`; `ThiefLoot` now listens through `ChickenLocalEvents`), ARCH-NET-13 (the `LootState` ordinal pin); CODE-UI-06 (a new emitter: `cw-hex--loot`, covered by `LootFeedbackTests`); CODE-TEXT (three new keys).

## 2026-11-24 - Review fixes of slice A: no loot bounty after the mark ended; protocol version keeps mismatched builds apart (BL-217, BL-218, `develop`, not pushed)

- **Bounty after the mark:** `ChickenCargo.RPC_SettleMarkedSteal` asks `_loot.IsMarking(victim)` before settling; `MarkedStealBook.Settle(..., markHolds, ...)` credits only the take when the mark ended in flight (victim executed, match over), pays no bounty and leaves nothing reserved (`MarkedSettlement.MarkEnded`). Owner's rule: marked rival removed, no pay.
- **ARCH-EVT-03:** `ThiefLoot` no longer keeps a cursor on `LootTakenEventId`; its diagnostic log subscribes to `ChickenLocalEvents.LootTaken`. The guard `LootTaken_IsObservedByTheOneObserver...` now covers `ThiefLoot.cs` (it may declare and bump the counter, nothing else).
- **BL-218 protocol version:** `NetworkProtocol.Version` (Networking, `Gameplay` assembly), now 2, bumped by hand when a `[Networked]` property or `[Rpc]` signature changes; `FusionNetworkService.StartAsync` copies the project's `PhotonAppSettings`, sets `AppVersion = "p" + Version` and passes it as `StartGameArgs.CustomPhotonAppSettings`, so Photon never puts builds of different protocols in one room. Shown as `proto=` in the Session line and as `proto` next to `Balance` in the F1 HUD. Guard `NetworkProtocolTests` fingerprints the set of networked members (FNV-1a over `Type::[Networked] decl` / `Type::[Rpc] signature`) and fails with the instructions when it changes without the version. To update: change the layout, bump the constant, run the test, paste the printed value into `ExpectedFingerprint` and the version into `ExpectedVersion`.
- **Unverified:** two real builds of different protocols failing to meet (BL-218 test step). A mismatched joiner does not get an error: Photon finds no such room and Shared Mode creates its own under the same name.
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE (`Networking/NetworkProtocol.cs`, `Editor/Tests/NetworkProtocolTests.cs`); ARCH-NET-14 (the protocol constant and its guard `NetworkProtocolTests`).

## 2026-11-24 - Thief loot mark in the game, slice A: networked mark, authority-confirmed marked steal, clock prize, bot, approved values (BL-217, `develop`, not pushed)

- **Maestro's instruction** ("Una vez aprobado en el simulador, que este en el juego real"): the mark of design sections 4 to 6 and 19, with the approved values, is now the shipped game. Slice B (HUD, feedback, words) is NOT built: the mark works and is testable through state, events and logs; a human Thief cannot see who is marked (BL-219).
- **Values** (`Thief.asset`: `LootBounty` 10, `ClockPrize` 20, `StealMultiplier` 1, `MinimumCapacity` 20, weights and 12 s / 1 s as authored; `Spoiler.asset` `BonusFood` 0; `MatchConfig.asset` `ExecuteBounty` 17). Thief perk text and the Spoiler's rewritten (the Thief's "1.6x" and the Spoiler's clock prize are gone from every text); words provisional, listed in BL-219.
- **New behaviour `ThiefLoot`** on `Chicken.prefab` (the Doppelganger variant inherits it, skipped by `IsDecoy`): authority-gated `FixedUpdateNetwork`, draws with `LootPickRules`, advances with `LootRules.Advance` and the new `LootRules.DrawDue`; `Off` outside a running round, reset through `RPC_ResetControlStates`. **Networked layout (protocol change, ARCH-NET-14):** new NetworkBehaviour with seven properties in this order: `MarkedTarget`, `State` (`LootState : byte`), `AgeTimer`, `LootTakenEventId` (byte), `LastLootVictim`, `LastLootTake`, `LastLootBounty`; nothing existing moved. Every peer must run the same build (BL-218).
- **Marked steal** (design section 21 has the steps): Steal's `OnActivate` routes the caster's marked rival through `ThiefLoot.TakeMarked` first; `ChickenCargo.RequestMarkedSteal` reserves room for the take then the bounty (`MarkedStealBook`, pure, tested), the victim's authority drains through the shared `DrainForThief` and answers `RPC_SettleMarkedSteal`, the Thief's authority credits the take then the bounty once, bumps `LootTakenEventId`. A refusal (shell, wall) leaves the mark. New `Cargo +=` site `RPC_SettleMarkedSteal` (allow-list test updated to seven).
- **Events and telemetry:** `ChickenLocalEvents.LootTaken` (every peer); `Telemetry` lines `lootdraw`, `loottake`, `lootmove` (TESTING.md); `ThiefLoot` Info lines on every peer ("mark seen on ...", "loot taken seen ...") because slice A has no visual.
- **Clock prize:** the hook was already generic (`MatchEndBonusFood`, one call site in `GameManager.AwardMatchEndBonuses`); only the data moved. Seen live: "Thief: banked +20 ... because the timer expired with no winner".
- **Bot:** `BotController` calls `BotLootRules.BankNow`, `Pursue`, `HoldSteal`, `BehindWall` the way `ScriptedPolicy` does; P0 keeps its own think loop and the drift guard (`ScriptedPolicyTests`) now pins every loot call in both. Dev auto-play (`FighterTactics`, Diagnostics): the fighter personality robs the loot-marked rival and walks at it from any distance (tooling, not gameplay).
- **Oracle:** the shipped state (match report `Captures/oracle/match-report-20261124-172703.md`, not committed) reproduces the what-if scenario "Thief cap 20, execute bounty 17" within the margins: Thief 22.3 / 24.9 / 23.9 (what-if 22.5 / 25.0 / 23.9), Spoiler 20.9 / 24.5 / 30.0 (20.9 / 23.8 / 29.5). Match record 4 stored with `AcceptMatchBatch` (a record, not an acceptance); part 1 entries and prices byte for byte as before (Warrior kits +5 s, the rest 0).
- **Four clients, one real session** (Windows dev-tools build, `scenario-bots.ps1 -Mode fighters` with the host as `Assassin_Thief` / fighter, Warrior fighter, Fatty and Speedy runners, 8 rounds, about 8 min; logs in `Captures/loot-slice-a/thief-fighters-2`, not committed): 21 marks drawn, 13 marked steals paid, every one seen on all four peers ("mark seen" 41, "loot taken seen" 13 on each); the victim-side `steal tick=10316 thief=P1 victim=P3 amount=5.00` is one line and the Thief's `loottake tick=10322 ... stolen=5.00 bounty=10.00 unfit=0.00` is one line, 0.18 s later (the other 12 took 0 from an empty beak and paid the bounty once); `lootdraw candidates=2` after every take (the last marked rival is never picked again); the Warrior robbed the loaded Thief 6 times (the loot is ordinary cargo); the clock prize was banked in all 8 rounds ("Thief: banked +20 ... timer expired with no winner"); ERROR 0, EXCEPTION 0, SYNC 0, GHOST 0, INVARIANT 0. The verdict line says FAIL only on `UI=4`, the HUD layout probe (its offenders are `DevBuildStamp` and the touch controls). **Not seen live:** a mark that timed out or moved (`lootmove`): the fighter keeps Steal ready, so an old mark stays overdue; that path is covered by `LootRules.Advance` tests only. A first run on the build before the fighter learnt the mark (`thief-fighters`) paid no marked steal at all (the old fighter never robs an empty beak), which is why the tooling was extended.
- **Not done:** removal of the per-victim steal lock (design section 10; binds no shipped kit); slice B; telemetry for the clock prize beyond the existing GameManager line.
- **Docs upkeep owed to `librarian`:** FILE_STRUCTURE (new `Gameplay/ThiefLoot.cs`, `Gameplay/MarkedStealBook.cs`, `Editor/Tests/ThiefLootGameTests.cs`); ARCH-NET-07 text and its `Cargo +=` allow-list (seven sites, `RPC_SettleMarkedSteal`) and the marked-steal path; ARCH-NET-14 latest case (new NetworkBehaviour `ThiefLoot`); ARCH-EVT-02/03 (`LootTakenEventId` producer and observer); ARCH-NET-13 (`LootState` ordinal pin).

## 2026-11-24 - Execute loot is ordinary cargo; the Spoiler carries 25; no capacity-free bag (BL-217, `develop`, not pushed)

- **Maestro's ruling** ("Sí, eso además le balancea en caso de que mate a un fatty. Pon 25 o así."): a kill's loot, the victim's cargo then the flat `ExecuteBounty`, goes into the Spoiler's ordinary cargo, each held to his free room; what does not fit is not gained and is not left on the victim.
- **Transfer, step by step:** (1) killer's authority: `AssassinExecute.Press` records the expectation (`ExpectExecuteLoot`) and sends `RPC_TransferAllToExecutor` (renamed from `...ToBountyBag`); (2) victim's authority: validates caller, mark, arm, stun, range, wall, steal-proof, drains ALL its cargo, reports the amount to the killer; (3) killer's authority: `RPC_CreditExecuteLoot` validates the sender and the pending record, then credits `Fit(allowed, FreeSpace)`; (4) after the kill report (`RPC_CreditKill`) `PayExecuteBounty` credits the bounty into the room left (`ChickenCargo.CreditExecuteBounty`) and writes the telemetry line. Removed: `ChickenCargo.BountyBag`, `StealRules.SplitDrain` (now `DrainAmount`), `FoodTransferRules.Place` (now `Fit`), the "bag banks first" deposit path, the bots' bag rule. Late reports or bounces that no longer fit are lost with a Warn (`WarnOverflow`), never held.
- **Capacity:** `SpoilerPassiveSO.MinimumCapacity` (floor through `ModifyCargoCapacity`, `[Min(0)]`, 25 in `Spoiler.asset`); changeable by delta (`BalanceBook` reads fields by name). The Sneaky class stat stays 10. Perk text carries `{cap}` (`perk.spoiler.line/detail`, asset Description).
- **Networked layout:** `ChickenCargo` lost `[Networked] BountyBag`; the rest is intact. `Chicken.prefab` lost its woven `_BountyBag` line.
- **Bot:** a loaded Spoiler is a chicken with cargo: the ordinary `ReturnThreshold` rule (Sneaky profile 0.30 of capacity, so 7.5 food at 25; a kill leaves at least the 15 bounty, so it goes home). The mark gate changed from "any cargo" to "loaded to the return threshold" in `BotController`, `ScriptedPolicy` and `UtilityPolicy`, so a small stolen load does not stop marking.
- **Review fix:** a bot already returning to base keeps banking until its beak is empty before it may press a Death Mark again (`BotTactics.LoadedToBank`, called by `BotController`, `ScriptedPolicy` and `UtilityPolicy`, which uses its `_banking` latch); execute credit guards match any `.Cargo` write regardless of the receiver name; `CreditExecuteBounty` logs an Error without state authority. As-shipped Spoiler P0 / P1 / mixed 19.4 / 19.6 / 25.3 (was 19.6 / 19.6 / 25.1; noise), the match record was not re-recorded.
- **Telemetry:** `kill ... payout= bounty= victim_cargo= gained= unfit= victim_pecking=`.
- **Simulator:** `MatchSim.Execute` fills cargo first, then bounty; counters `KillsOnSeat/KillCargoFromSeat/KillGainedFromSeat/KillUnfitFromSeat`; report section "food per kill by victim class". Part 2 re-recorded as a record (match record 3); part 1 entries and prices untouched (Warrior kits +5 s, the rest 0, verified before and after, 0 deleted lines).
- **Numbers** (what-if, scale 1, common random numbers, Captures/oracle/match-whatif-20261124-145407.md): Spoiler P0 / P1 / mixed 25 / 22 / 30 before, 19.6 / 19.6 / 25.1 now; Thief 2.4 / 0.6 / 2.9. Capacity 20: 14.7 / 14.2 / 19.1; 30: 23.2 / 20.7 / 26.9. Bounty 12: 14.0 / 10.7 / 16.7; 18: 23.1 / 28.1 / 30.3; 20: 30.0 / 38.5 / 39.1. Fatty victims: beak 8.4, gain 20.6, 2.8 did not fit per kill. Thief anchor cap 20: Thief 23.2 / 25.3 / 24.6, Spoiler 17.3 / 18.6 / 25.4.
- **Not verified in play:** no real match was run (two peers, the kill transfer under latency, the HUD). Four-client check: run `tools/run-clients.ps1` with the fighter auto-play, have a Spoiler kill a loaded Fatty, read `kill ... gained= unfit=` in the Telemetry source of the killer's log and confirm the cargo bar tops at 25 and the victim stands up empty.
- **No prefab or scene steps for Maestro.**

## 2026-11-24 - Loot mark round 2: ordinary cargo, overdue mark, bot rule, Spoiler bounty sweep (BL-217, `develop`, not pushed)

- **Maestro's third note:** no capacity-free bag. A marked steal's food and bounty go into the Thief's ordinary cargo (stolen food first, then the bounty into the room left, the rest lost). The Thief's capacity comes from his passive: new `ThiefPassiveSO.MinimumCapacity` (floor like the Hoarder's, 0 shipped); the Sneaky class stat is untouched. The `LootTakeToBag` probe is gone.
- **Life cycle:** an overdue mark ends the moment Steal goes on cooldown, whatever caused it (`LootRules.Advance`; tests for a cast on another rival, a refused cast, the consumed path).
- **Bot:** `Gameplay/BotLootRules.cs` (`Pursue`, `HoldSteal`, `BankNow`), called by `ScriptedPolicy`; `BotController` not edited. P0 marks consumed per match 1.47 to 3.1 (P1 3.1).
- **Sweep (simulator only):** capacity 20, bounty 10, prize 20, multiplier 1.0 puts the Thief at 22 / 25 / 24 %; the Spoiler needs no raise (execute bounty 15; 16 pushes mixed to 32.6). Misses Maestro's measures by 0.5 to 1.2 points (Bulwark P0 -5.8, Bully P1 -5.5). Design section 20.
- **Game unchanged:** mechanic off as shipped (`LootBounty` 0, `MinimumCapacity` 0, `ClockPrize` 0); no shipped value changed.
- **No prefab or scene steps for Maestro.**

## 2026-11-24 - Thief loot mark and clock prize in the match simulator (BL-217, `develop`, not pushed)

- **Built** from the loot-mark design (section 13): pure `LootPickRules` / `LootRules` / `LootMarkFacts` in `Gameplay/LootMark.cs`, the mark's state machine, the marked steal, the bounty into the bag and the Thief-only clock prize in `MatchSim`; P0 and P1 play the mark; new `ThiefPassiveSO` fields (`LootBounty`, `LootSeconds`, `LootLeadSeconds`, `LootTakeToBag`, `LootBaseWeight`, `LootBankedWeight`, `LootCarriedWeight`, `LootOverFraction`, `LootOverBonus`, `ClockPrize`), readable and sweepable through `BalanceBook`; `ThiefLootTargets` on `OracleReference.asset`; report and what-if rows (marked steals to win, marks, bag food, overlap with the Hunt mark).
- **Game unchanged:** the mechanic is off as shipped (`LootBounty` 0, `ClockPrize` 0); nothing in the game reads the new fields. As-shipped what-if baseline 2.4 / 0.6 / 3.0 % Thief, 25.0 / 21.6 / 29.5 % Spoiler, and the match report's drift against the last record is +0.0 on all 48 lines.
- **Result:** no scenario passes the design's go measures; see the design section 17. Maestro decides; no shipped balance value changed.
- **Suite:** 4357 passed, 0 failed (batch, with graphics; 27 new tests in `MatchLootTests`).
- **No prefab or scene steps for Maestro.**

## 2026-11-23 - Spoiler values decided: Hunt lasts 5 s (3 s mark, 2 s kill window), execute bounty 15 (BL-217, `develop`, not pushed)

- **Maestro's ruling** ("5 seconds, 3 of mark and 2 effective. And the reward at 15"): `MarkKill.asset` `WindowSeconds` 4 to 5 (`ArmSeconds` stays 3, so the kill window is 2 s, was 1 s); `MatchConfig.asset` `ExecuteBounty` 5 to 15. Nothing else moved (not `LeaderPickWeight`, cooldowns, the Spoiler passive).
- **What followed by itself** (read from the assets): the ability text (`{window}` 5, `{live}` 2; the asset `Description` and the constructor default were pasted to match), the hunt clock, count and tenths (the count now reads 2, 1, then tenths in the last second of the window), screen edge, hex, brackets, the bots and the dev auto-play (`BotTactics.NextMarkStep` takes the remaining arm and window), the simulator, `MaxSpoilerKills`. Literals changed: `AssassinExecute.WindowDuration` 4 to 5 (the fallback with no asset registered, pinned equal to the asset by `MarkPickTests`) and the `MatchConfigSO.ExecuteBounty` default 5 to 15; comments in `BotTactics`, `UtilityPolicy`, `AutoTestDriver.Mark`.
- **Hash:** `bal=5465b825` is the hash of the empty delta `{}` (`BalanceBook.BaselineHash`), not of the asset values, so it does not change; no doc or test needed an update.
- **Oracle:** part 1 re-recorded (`OracleMenu.RecordBatch`; farm-only timings and prices unchanged, Warrior kits +5 s, the rest 0); match record 2 stored (`AcceptMatchBatch`, seed 20261122, a record, not an acceptance). Report `Captures/oracle/match-report-20261123-151552.md` (not committed): Spoiler 25.0 % P0 / 21.6 % P1 / 29.5 % mixed (was 3.1 / 2.8 / 5.3), 1.29 / 1.78 / 1.59 kills per match, played 3 kills win 42 / 52 / 58 % without the passive, forced 3 kills 95.8 % (empty victims) and 100 % (loaded). Thief 2.4 / 0.6 / 3.0 % (still below; its move to the passive is a separate task).
- **Not seen in play:** the 2 s window and its HUD (clock pill LIVE 2s, count 2 / 1 / tenths, edge tint, POUNCE) were not watched in a match.
- **Docs:** GDD 6.4 and 7 table notes, `docs/site/mechanics.html` (not republished; Maestro does it).

## 2026-11-23 - Match what-if report and the Spoiler / Thief lever map (BL-217, `develop`, not pushed)

- **Tool:** menu `Cluck Wars/Balance/Oracle/Match what-if` (batch method and the `Captures/oracle/whatif.json` shape: `docs/TESTING.md`). It plays the standard report designs for the baseline and for each named schema-1 delta with the same seeds, and writes one markdown and JSON with the differences. A refused delta is reported and the rest still run. Nothing is applied.
- **Suite:** 4330 passed, 0 failed (batch, with graphics).
- **Lever map** (`Captures/oracle/match-whatif-20261123-111254.md`, 16 scenarios, 387600 matches, not committed): the Spoiler moves with `MatchConfig.ExecuteBounty` (about 1.5 points per bounty point under the strong policy); its passive bonus alone does little because few matches reach the clock; bounty 15 with `WindowSeconds` 5 (and `ArmSeconds` 2.5, or the passive at 30) puts it at 22 to 32 % under all three populations, at a cost of 5 to 7 points to the Speedy kits and about 4 to the Warrior kits. No Thief scenario passes about 11 %: numbers alone do not fix it.
- **Not calibrated** against real matches; the real Spoiler bot wastes its stun (BL-215). Maestro decides (BL-217); no balance value was changed.

## 2026-11-23 - Match simulator S7: match records, the drift line and the solver's match term (BL-207, `develop`, not pushed)

- **What exists:** match records on `OracleReference.asset` (`MatchRecords`, appended by the menu `Cluck Wars/Balance/Oracle/Accept match as balanced` or `OracleMenu.AcceptMatchBatch`; a record only, part 1's six entries, prices and drift guard untouched, targets stay 25 %), the report's drift section against the last record, `OracleReport.Match` (no output change when null), and the guarded match term of the solver (`MatchSolverTerm`: score in win-rate points squared over P0, P1 and mixed, common random numbers, gain over twice the paired noise, at most 3 values moved, a holdout on fresh seeds that reverts what does not hold, a seat check that aborts). The problem file gains a `"match"` block and `OracleProblem.DefaultMatchFree` lists the D8 (b) values; see `docs/TESTING.md` "Problem file, match block".
- **First part 2 record stored** (2026-11-23, `bal=5465b825`, seed 20261122, 48 lines, P0 / P1 / mixed). Run again with the same seed, the report's drift section reads 0.0 for every line.
- **First real solve (proposed only, nothing applied):** 20 free values, 13 minutes on 12 threads (779 s, two full reports included), 176 400 matches; one move survived the guard, `MatchConfig.ContestedPileFood` 15 to 16, and the holdout held it (it helps the Warrior and Speedy classes, hurts the Bulwark). The other 19 values (cooldowns, radii, casts, bounty, weight) found nothing above the noise; the gaps that dominate the score (Spoiler and Thief at 2 to 5 %, Speedy kits at 45 to 48 %) are too big for one step. The proposal is `Captures/oracle/proposal-20261123-011504.md` (not committed). `ExecuteBounty` is a delta field.
- **Deviations:** plan, "Deviations after Task 7". **Maestro steps:** read the proposal and decide; nothing was applied or published. Left of BL-207: S8 (comparison with real matches), waiting on BL-208.

## 2026-11-23 - Match simulator S6: P1, the mixed population, the sweep and the robustness tags (BL-207, `develop`, not pushed)

- **What exists:** `UtilityPolicy` (P1: plays the kit, scores farm / steal / defence in food per second, holds the Spoiler's stun for the kill), three populations (P0, P1, a mix drawn per seat) plus two head-to-head splits, `MatchSweep` (16-point Latin hypercube over delay, return threshold, flee radius, hunt detour, target rule, route; one-factor delay 0 / 0.1 / 0.3 s; the Death Mark `LeaderPickWeight` through the balance book) and `MatchRobustness` (a kit has a call only when P0, P1 and the mix agree and the sweep holds it, else policy-sensitive with its range). Menus `Match report` (three populations, ~100 s) and `Match sensitivity` (adds the sweep, ~8 min), under `Cluck Wars/Balance/Oracle/`; output `Captures/oracle/match-report-<UTC>` and `match-sensitivity-<UTC>` (not committed).
- **Reaction delay baseline is now 0 s plus 0 to 0.1 s jitter** (the bot has no delay); the first reports ran 0.3 s, which halves the Spoiler's kills. Reproduce them with `MatchRunSpec.WithJitter(PolicyParams.Default, DefaultReactionJitter)`. The header of every report says which.
- **First reading (shipped balance, seed 20261122):** kit win rates P0 / P1 / mixed: Slippery 36 / 51 / 46, Featherfoot 39 / 56 / 48, Hoarder 56 / 17 / 29, Bulwark 36 / 33 / 32, Relentless 8 / 16 / 15, Bully 20 / 23 / 23, Spoiler 3 / 3 / 5, Thief 3 / 1 / 3 %. Only the two Assassin kits keep a call (below the band); six of eight are policy-sensitive. P1 beats P0 head to head 74.7 % (two seats each). The classes (one per class) P0 / P1 / mixed: Warrior 8 / 12 / 14, Speedy 41 / 64 / 52, Fatty 49 / 23 / 31, Assassin 2 / 0.5 / 2 %: the order Fatty first (the bot) or Speedy first (P1) depends on who plays. Reason, from played matches: P1 prices walk, pecks and deposit (Speedy banks 37 against 34) and its stealers punish big loads (Fatty banks 29 against 34). The three parameters that move a kit most: the reaction delay on the Hoarder (P0, -28 points over 0 to 0.6 s), the return threshold on the Bulwark (P0, -25), the hunt detour on the Bully (P0, -19); under P1 the route (Bully +15) and the flee radius (Featherfoot +14).
- **Cost:** P1 is 2.3 times P0 per match (44 ms against 19 ms, one thread, batch); the sweep is 94 500 matches in 370 s on 12 threads.
- **Deviations and findings:** plan, "Deviations after Task 6". **Maestro steps:** none; Task 7 (records, drift, the solver's match term) is next.

## 2026-11-22 - Match simulator: seat tilt found and fixed, Spoiler and Thief explained (BL-207, `develop`, not pushed)

- **Seat tilt (simulator artefact, fixed):** the oval centre island is nearer the x-axis contested piles, and P0 broke the exact tie between a corner's two contested piles by a seat-relative order, so seats 1 and 3 always opened next to the centre. P0 now draws such ties at random (`ScriptedPolicy.PileTieCost`). Mirrors went from 21 / 30 / 21 / 28 % to 24 / 25 / 24 / 26 %. `FarmOnlyPolicy` keeps part 1's rule (farm-only mirrors still tilt; it plays no report design). Kit win rates moved (Hoarder 74 -> 68, Bulwark 31 -> 26, Relentless 7 -> 12, Bully 15 -> 19 %).
- **Spoiler (the game's bot, plus the delay):** the real `BotController` also spends Wing Slam on whoever is near before the mark is up (code and 2026-11-17/18 logs); P0 is faithful there. P0's 0.3 s reaction delay, which the bot does not have, halves the stun-to-Kill conversion (kills a match 0.17 at 0.3 s, 0.62 at 0). A Spoiler that saves its stun is P1's job. **Thief:** P0 steals at least as much as real bot Thieves (3.2 against 2.3 a round).
- Evidence and numbers: plan, "Findings after Task 5". Maestro steps: none; the reaction delay default is open for the sweep.

## 2026-11-22 - Match simulator S5: P0, the runner, the designs and the first report (BL-207, `develop`, not pushed)

- **What exists:** `ScriptedPolicy` (P0, the game's bot transcribed through `BotTactics`), `MatchRunner` (parallel, same result for any thread count), `MatchDesigns` (Mixed, One-per-class, Seat check, Forced kills), `MatchReports` (report section, Markdown and JSON) and the menu `Cluck Wars/Balance/Oracle/Match report` (`OracleMenu.MatchReportBatch`). Output goes to `Captures/oracle/match-report-<UTC>.md/.json` (git-ignored). The whole default report takes about 20 s on 12 threads.
- **Only P0 exists, so every call is provisional.** First reading (shipped balance, seed 20261122): kit win rates 33 / 37 / 74 / 31 / 7 / 15 / 2 / 1 % (Speedy x2, Fatty x2, Warrior x2, Assassin x2); classes one per class 42 / 52 / 6 / 0.3 % (Speedy, Fatty, Warrior, Assassin). Part 1's farm times already put Fatty first and Warrior last; P0's Spoiler burns its stun on the nearest rival before the mark is up, so kills are rare (0.2 a match).
- **Deviations** (jitter, walkable goals, seat rotation, P0 simplifications, a seat tilt in mirrors whose cause is open): plan, "Deviations after Task 5".
- **Maestro steps:** none.

## 2026-11-22 - Match simulator review fixes (BL-207, `develop`, not pushed)

- Ten places where `MatchSim` decided differently from the game were fixed (slows take the strongest, Egg Shell follow-up, running slow through the Shield walk, Golden Pile footprint and retries, strongest speed boost, aura as its own source, stun-gated and sliding pushes, `RejectedIntents` vs `CastsLostToReactionDelay`, removal drift test; Underdog Surge tie kept and documented). `OracleMap.asset` re-baked: one new field, part 1 unchanged. Per-item list: the plan's "Review fixes after Task 4". Maestro steps: none.

## 2026-11-22 - Match simulator S1 to S4: the match model, combat, Spoiler and Thief (BL-207, `develop`, not pushed)

- **What exists** (pure, Fusion-free, `Scripts/Balance/`, tests in `Editor/Tests/`): `MatchSim` (four chickens, continuous 2D on the wall-aware `OracleNav`, fixed ticks, one policy per seat, deterministic per seed), `MatchRng` (named streams), `MatchKits` (the eight shipped kits through `BalanceBook.Preview`), `MatchCombat` (reach, base wall, controls, shove, steal, timer tie-break), `MatchSight` (rivals seen through the game's `BotSightRules`), the comeback events, and since S4 the Spoiler (Death Mark pick through `MarkPickRules`, arm, window, Kill, removal and respawn, the bounty bag, the end-of-clock bonus), the Thief's steal factor, the forced-kills design (`MatchSetup.Forced`), `MatchStats` (Wilson interval, Kendall tau, the kills-to-win row) and the Spoiler kill targets as data on `OracleReference.asset` (D6: 4 kills no passive at least 0.90, 3 at least 0.80, 2 with passive at most 0.20; labels only, no test on rates).
- **Only a policy farm-only so far** (`FarmOnlyPolicy`): no scripted fighter, no runner, no report yet (S5 to S7). The match model is not the game: body collision, rival bases as a movement limit and Slow Area as a placed zone are not modelled; see the plan on backlog item BL-207 for every deviation per task.
- **First reading (scripted forced design, farm-only seats, shipped Spoiler kit, not a playing policy):** kills on empty-handed rivals pay the flat bounty only and never win; kills on loaded rivals decide matches (2 kills about half, 3 or more almost always). The shipped Spoiler does not forage, so its only income is the bag. Treat as a model, not a verdict.
- **Tests:** `MatchSpoilerTests`, `MatchStatsTests` and the S1 to S3 classes. Full EditMode suite 4196, all passed (batch, with graphics).
- **Maestro steps:** none.

## 2026-11-22 - Match simulator S2: declared facts, named constants, kit builder (BL-207, `develop`, not pushed)

- **New pure builder** `MatchKits.All(inputs)` / `Rules(inputs, arenaHalf, sightArrivalRadius)` (Gameplay assembly, `Scripts/Balance/`): the eight kits as `MatchKit` with four `MatchAbility`, a `MatchPassive` of plain factors (each hook called with a unit input and again at 2; a non-linear hook throws) and the bot profile; everything through `BalanceBook.Preview`.
- **Game code, no behaviour change:** `AbilityOracleFacts` gains the Hide, Jump, Shield and Death Mark facts; `AbilityBaseSO.AimRadiusField` / `CooldownFields` (declared on the SOs); `ChickenMovement.KnockbackDecayRate` is public and `UnderdogSurgeSpeedFactor` replaces the `1.4f`; `BotController.ArrivalRadius`; `OracleMenu.BotArrivalRadius()`; `OracleKits.CopyScope` and `ResolveKit` are now `internal`.
- **Finding:** the shipped Jump has `JumpTier` None, so `BlinkMetres` (the authored aim offset) is 0. Its reach is `MoveSpeed x SpeedMultiplier x Duration`; Jump now declares `SpeedMultiplier` and `SpeedSeconds` too. The design's "3.3 m" does not hold.
- **Tests:** `MatchFactsTests`, `MatchKitsTests` (+ helper `TestHookPassive`). Full suite 4116: 4115 passed; the one failure (`EachNewHook_HasExactlyOneProductionCallSite`, a second `ModifyIncomingSlowFactor(` call in the builder) was fixed and its class re-run green.
- **Maestro steps:** none.

## 2026-11-22 - Bots lose track of a hidden rival (BL-214, `develop`, not pushed)

- **Fix:** Hide only faded the bird; bots targeted it as if visible (Maestro: technical debt, "stay with the last position and suppose it is there"). New pure rule `BotSightRules.Observe` + `RivalSighting` (Gameplay assembly, Fusion-free, reusable by the Balance simulator): a rival is hidden when `VisualOpacity` is faded (`BotSightRules.IsHidden`, the one home of the 0.99 threshold, `ControlStateVFX.FadedOpacityThreshold` now reads it); a visible rival is read live; a hidden one is remembered where the bot last saw it; reaching that spot (`_arrivalRadius`) or `GiveUpSeconds` (4 s) drops it until it reappears. A rival hidden before the first look is unknown.
- **`BotController`:** `Perceive`, `TryCast` (aim, reach, facing), Engage/Search/Guard/Contest, `TryStealGuard` and the Death Mark hunt read rival positions only through `Sight()`; one raw read remains, in `ObserveRival` (guarded by `BotSightTests`). A cast at a hidden target skips `WouldAffect` (it reads the real position) and goes on belief; area abilities still hit whoever is really in range. A hidden mark is walked to but not stunned.
- **Unchanged:** Hide for players, own-team/self logic, auto-play (`FighterTactics` has its own view), every balance number. No new profile field (timeout is a constant in the rule). A rival's cargo is still read live.
- **Not watched in a match.** See it: Editor, solo vs bots, give yourself Hide (Spoiler/Thief kit), let a bot get near, press Hide and walk away: the bot should go to where you were, stop there and wander off; cast something and it picks you up again.
- **Tests:** `BotSightTests` (EditMode).

## 2026-11-21 - BL-208 slice 1: accelerated clock, fighter personality, telemetry (`develop`, not pushed)

- **Cause of the time-scale differences (proven):** dev-tools code ran on wall time while the simulation ran on scaled ticks. The round-start invariant probe fired a real 0.5 s after Active (5 s of match at x10), auto-play peck / cast / stuck cadences and press holds were real seconds. Fix: `SimClock` (runner simulation time) in `AutoPlayInputProvider`, `AutoTestDriver.TickAutoPlay` and `InvariantProbe` (start check, base intrusion, aura orphan); `TickCadence` decides once per two ticks. Result: 0 Invariant FAIL / 0 Error at x1, x5, x10 (was 74 / 83 Errors at x10 / x20).
- **Not fixed, bounded:** per-seat banked food still differs between runs, at the same speed as much as across speeds (largest spread 32.5 food on one seat-round over x1, x1 repeat, x5, x5 repeat, x10; seat means 22.7 to 29.6, no trend). Input is set per frame, read per tick; full determinism would need the stick inside `OnInput`. Gameplay code on real time left alone (`StealRules` ledgers, `ExecuteRules` kill credit use `Time.unscaledTime`; lenient at speed, not part of dev tools).
- **New flags (dev tools):** `cw_personality aggressive|runner|balanced|fighter`, `cw_seed N` (`DevSeed`, Core assembly: map, corners, bot lineup, `UnityEngine.Random`). **Fighter** = `FighterTactics` (pure) driven by `AutoPlayInputProvider`, normal input path only.
- **Telemetry** (`MatchTelemetry`, source `Telemetry`, Info): steal, peckcut, kill, contact (first contact within the smallest offensive reach, from `InvariantProbe`). Documented in `docs/TESTING.md`.
- **Runs** (`Captures/bots-2026-11-21/`, git-ignored): four clients, 6 rounds: 5 executions, each `bounty=5.00` = `MatchConfig.ExecuteBounty`; a Stun cut a Peck at tick 6267 with cargo 0 and the centre pile at 40.0 on all four peers until the next peck. No execution on a mid-Peck chicken happened (`victim_pecking=0` x5), no Shove cut. Verdict FAIL is only the known HUD layout offenders (U1/U6) at 960x540.
- **Tests:** `FighterAutoPlayTests` (23). Scripts: `tools/test-session/scenario-bots.ps1`, `bots-compare.py`.

## 2026-11-21 - Peck cast cues: hex fill and cut puff (BL-212, BL-213, `develop`, not pushed)

- **BL-212, hex fill:** while the local player's Peck cast runs, a cream layer (`PeckCast{n}` in `TouchControls.uxml`, `.cw-hex-peckcast` in the USS, one layer for the touch arc and the desktop / pad strip) rises from the bottom of the Peck hex over exactly the cast, then vanishes and the cooldown sweep carries on alone. Height = `PeckCastHexRules.Fill01` of `AbilityController.ActiveRemaining01For` (the buff ring's fraction): no second timer, no duration literal; a delta on `PeckCastSeconds` moves it. Tint = `FeedbackTuning.MarkCream` at `PeckCastFillAlpha`.
- **BL-213, cut cue:** new `[Networked] byte AbilityController.PeckCutEventId` (next to `PeckLandedEventId`), bumped by the state authority in `CutPeckIfInterrupted` (stun, shove, emptied pile) and in `EndAllForRemoval` when a Peck was running (execution). Observed through `ChickenLocalEvents.PeckCut`. Cue: the existing Peck puff at the bird's beak on every peer (`ChickenVFX.EmitPeckCutPuff`) and a 0.3 s red flash (`cw-hex-peckcut`, `FeedbackTuning.PeckCutFlashSeconds`) on the local Peck hex. A completed cast and the chicken's own next move (`EndStealthAndPeckForCast`) do NOT cue: the spec is silent on the own move, so none. **Protocol change:** one more networked byte on `AbilityController`; live two-peer check still owed (ARCH-NET-14).
- **Tests:** `PeckCastCuesTests` (fill rule against shipped and `BalanceBook`-previewed casts, observer on a proxy, source guards on the bump sites, UXML/USS layer).
- **Not seen on screen:** the look of the fill and of the puff and flash (batch mode only). To see both: open Bootstrap in the Editor, solo match vs bots with a Peck kit, press Peck at a pile (cream rises over the cast), then stun yourself or get shoved mid-cast (or run `-cw_perk` with 2 clients).

## 2026-11-21 - Peck cut when the pile empties (BL-206 follow-up, `414b1a31`)

A running Peck is cut (no food, no landing bump, cooldown stays spent) on the first authority tick where no pile with collectable food is in reach: `AbilityBaseSO.HasLostItsTarget` (default false, `PeckAbilitySO` = `FindPile == null`), read by `AbilityController.CutPeckIfInterrupted` into `PeckCastRules.IsCut(stunned, knocked, targetGone)`. A pile with some food left does not cut. The pile's Amount on the pecker's peer can lag one round trip; accepted. `FarmSim` ends a cast on a pile another farmer emptied at once; `OracleReference` re-recorded (only Warrior_Relentless moved, 27.37 s to 27.12 s). No prefab wiring needed.

## 🎯 2026-11-21 - BL-206: Peck is an interruptible cast (`ae0be79c`..`4a3c33fb`, `develop`, not pushed)

- **What Peck does now:** the press starts a cast; the chicken is rooted for it; the food is asked of the pile when the cast ends (amount, room and reach re-checked then; first to land wins). A stun or a shove cuts it (`AbilityController.CutPeckIfInterrupted`, authority only), and so do an execution and the chicken's own next move (existing teardown); a slow, a root, a robbery and the chicken's own dodge do not. A cut takes nothing and still spends the cooldown (it counts from the press, unchanged). A stun landing on the very tick the cast completes lets the food land. Auto-Peck and bots unchanged. The old 0.4 s post-peck lock is gone (`Peck.asset` `Duration` is only the no-stats fallback).
- **Data:** `ChickenStatsSO.PeckCastSeconds` `[Range(0.2, 1.2)]`, placeholders for Maestro and the oracle: Warrior 0.5, Speedy 0.4, Fatty 0.7 (time per peck, max of cooldown and cast, unchanged for every class). A delta field like any class stat (Kit Lab lists, balance editor, debug HUD). The published Kit Lab page is not refreshed yet (`/balance kitlab`).
- **Animation:** Peck state speed = the `PeckSpeed` parameter = clip length / the effective cast the caster's stats serve, set every frame on every peer; `TriggerPeck` plays the state from frame 0; the `Pecking` bool drops to Idle with no blend when the slot ends. The per-class Peck clip is now bound in the override controller (before, every Peck played the empty 1 s placeholder). Mound bite beat keyed on the new event.
- **Protocol change:** `[Networked] byte AbilityController.PeckLandedEventId` (observed by `ChickenLocalEvents.PeckLanded`). Live two-peer check still owed (ARCH-NET-14).
- **Oracle:** reads the cast from the class stat through `BalanceBook.Preview`; the solver tunes `<Class asset>.PeckCastSeconds`; the oracle-only input and `OracleKit.PeckLockSeconds` are gone. `OracleReference.asset` re-recorded, prices kept. Report `Captures/oracle/report-20261121-002302.md`: Fatty 19.4 / 20.0 s, Speedy 24.0 / 24.6 s, Warrior 27.4 / 27.6 s to the goal.
- **Verified in Play mode (solo vs 3 bots, Editor, autoplay):** Fatty and Speedy: Peck state length equals the cast (0.700 / 0.400 s), the clip runs frame 0 to the end over the cast, food lands on the cast's last tick (pile -3, beak +3, `PeckLandedEventId` +1); a stun mid-cast (written straight into the state on the authority) ends the cast on the next tick with pile and beak unchanged. The probe found the clip starting up to 0.25 s late behind a locomotion blend; fixed in `65593113`.
- **Not exercised:** two real peers (a rival's view, the landed beat on a proxy, a late joiner), a phone, a real Stun/Shove ability cut, an execution mid-cast.
- **Suite:** 4031 passed, 0 failed (live Editor, `4a3c33fb`).
- **Deferred (backlog):** HUD hex cast-progress sweep; cut puff and own-hex flash.

## 🎯 2026-11-21 - Oracle v2: the result is seconds to the goal (`a804a9cb`, `develop`, not pushed)

- **Why:** Maestro found that the solver ignored Peck time. The kit result was food banked at the clock end, and four farmers empty the 140-food map by about 21 s, so the number did not react to speed, Peck cooldown or Peck cast.
- **Now:** a kit's result is the seat-mean seconds to bank the win target on its best route, minus its offset (a positive offset is a credit; Warrior kits +5 s, the rest 0, unchanged). A seat that misses the goal is extrapolated past the clock at its own income. `OracleReference.asset` was re-recorded with the prices kept. Food, seat range and seats reaching the goal stay as supporting columns.
- **Peck time in `FarmSim`:** the chicken is rooted from the start of a peck until its food lands, then (until BL-206, entry above) for the game's old post-peck lock. Superseded by BL-206: no lock after the cast, the cast is the class stat.
- **Solver:** scores the variance of the seconds results; `OracleProblem.MaxFlatSteps` (default 4) lets it cross a flat stretch.
- **Suite:** 4012 passed, 0 failed, in the live Editor.

## 🎯 2026-11-20 - Oracle v2: tasks 8 and 9 done, docs brought in line (`develop`, not pushed)

Continues the entry below. Suite: **4001 passed / 0 failed** in the live Editor at `11381291`.
- **Task 8 (`8e7398ac`), what changed in the game (D7b):** the execute bounty is flat (`MatchConfig.ExecuteBounty`, 5, whoever the victim is); `LeaderExecuteBountyMultiplier` is gone. The Leader Bounty comeback event is gone, so three events remain (`ComebackRules.Events`: Golden Pile, Underdog Surge, Restock). The Death Mark pick is weighted toward the rival with the most banked food (every tied rival) by `LeaderPickWeight` on `MarkKill.asset`, range 1 to 4, **2 is a placeholder** (BL-210). `ChickenController` lost the `[Networked] LeaderBountyActive` flag (the `ComebackGrant` bit 1 is kept free and rejected by `IsValid`).
- **Task 9 (`11381291`), the solver:** `OracleSolver` (coordinate descent over the free values, best single move per pass, hard limits from `FoodRules` and each field's `[Range]`/`[Min]`; the score is the variance of the kits' results plus the distance of the four-plain-Warrior banked food from the band). Menu `Cluck Wars/Balance/Oracle/Solve`, batch `CluckWars.EditorTools.OracleMenu.SolveBatch`. It reads `Captures/oracle/problem.json`, writes `proposal-<UTC>.json` and `.md` beside it, and changes nothing. Problem shape: `{"bandLow":28,"bandHigh":36,"maxPasses":6,"free":[{"asset":"Fatty","field":"CargoCapacity","min":1,"max":60,"step":5}]}`. Every key but `free` is optional, `min`/`max` too (the field's own range is used; an oracle-only value must state both); `asset` is the name a delta uses, or `Oracle` with a field `<Class>.PeckCastSeconds` for a value only the oracle has (the game has no Peck cast yet, BL-206). An unknown key is an error. A missing or malformed file is logged with its path and thrown.
- **First real solve** (`Captures/oracle/proposal-20261120-161736.md`, not applied): Fatty `CargoCapacity` 35 to 30, score 16.31 to 11.80 in one pass, the others unchanged. It is a proposal for Maestro.
- **Menus now (six):** Bake map, Report, Record baseline, Accept as balanced, Sweep food, Solve, all under `Cluck Wars/Balance/Oracle/`. The oracle reports and proposes; the only oracle test that can fail is the drift guard `OracleReferenceTests.Measured_EqualsTheAcceptedReference`.
- **Docs in this commit:** STATE, BACKLOG (BL-046, BL-128, BL-184 retargeted; BL-206 to BL-211 new), GDD (2.1, 3.2, 5.2, comeback events, execute bounty), TESTING, the `CLAUDE.md` balance line, `mechanics-designer` item 8, the site (`#final10`, `#sct`, `#map`, `tech.html#data`). `FILE_STRUCTURE.md` and the rules docs are the `librarian`'s. The Kit Lab refresh is not done.
- **Not verified:** live multiplayer replication of the narrower `ChickenController` networked state (`LeaderBountyActive` is gone; no two-peer match was run); the Death Mark pick weighted toward the leader in a real match (EditMode tests only); the six oracle menus clicked by hand in the Editor (batch paths and tests only). The compendium was republished as version 25 (`504282fe`).

## 🎯 2026-11-20 - Oracle v2: where it stands after plan tasks 0-7 (`develop`, not pushed)

Design `docs/superpowers/specs/2026-11-20-balance-oracle-v2-design.md`, plan the plan on backlog item BL-207. Maestro's ruling: the oracle is a guide, not the law.
- **Done:** task 0 `-cw_timescale` (`152bc426`; solo, dev tools; clean log up to x5, x10/x20 run but trip the round-start invariant probes; banked food per seat differs between speeds, cause not proven); 1 `OracleMapSO` + bake (`64f1ed2d`); 2 `FarmSim` (`d7d88a41`, fixes `79fd8641`); 3 kits from assets (`0a6c87ee`, trait fix `1cf0150f`); 4 report + Spoiler/Thief tables (`2541cf6a`, `b142f81c`); 5 non-blocking local check (`887758ae`); 6 reference + drift guard, v1 retired (`9a560739`); 7 pile food on `MatchConfig`, **personal 10 / contested 15 / centre 40** (`612c83af`); review follow-ups: seat-mean headline (`0ad08d37`), **Record baseline (keeps prices) vs Accept as balanced (recomputes them)** (`0041c81a`; this replaces the single "Accept as reference" of the entry below), food sweep (`f306186a`).
- **Menus:** `Cluck Wars/Balance/Oracle/` Bake map, Report, Record baseline (keep prices), Accept as balanced (recompute prices), Sweep food. Batch entries on `CluckWars.EditorTools.OracleMenu`: `ReportBatch`, `RecordBatch`, `AcceptBatch` (`-oracleNote`), `SweepFoodBatch`; `OracleMapBaker.BakeBatch`. Output in `Captures/oracle/` (git-ignored).
- **What the oracle says with 10 / 15 / 40** (each kit against three plain Warriors, no fighting): four plain Warriors bank 34-37 and the map is empty at 21.6 s; every foraging kit reaches 40 alone in 18.0 s (Hoarder) to 24.8 s (Bully). Sweep of ten pile setups: `Captures/oracle/sweep-food-*.md`. **Open for Maestro:** keep 10 / 15 / 40 or lower the centre; the personal pile now fills a Speedy's cargo in one visit (the old test for that was replaced by `PersonalPile_AloneCannotWinTheMatch`).
- **Prices in the reference:** Warrior kits +5 s, the rest 0 (carried over from v1, recorded 2026-11-20).
- **Not verified:** the oracle menus and the note wizard in a live Editor (only batch paths ran); the local balance editor's CHECK text on screen; `ProjectContext.prefab` `_oracleMap` wiring was added in YAML, confirm it in the Inspector. Render tests (15) fail under `-nographics` and were last seen green with graphics at task 6.
- **Not started at this point:** task 8 and 9 (done, see the entry above), 10 (docs; rules docs by `librarian`, Kit Lab refresh still open). Then the Peck cast in the game (BL-206), the abstract match simulator (part 2, BL-207) and real-game bot runs (part 3, BL-208).

## 🎯 2026-11-20 - Controls batch verified in the live Editor; site captures retaken (`develop`)

- **Suite:** full EditMode batch run WITH graphics: 3990/3990 (the 19 earlier failures were the `-nographics` render tests plus the Oracle work in flight).
- **Live Editor checks** (`tools/ui_capture/capture_controls_20261120.py`, `f25428fe`; captures in `Captures/controls-20261120/`, untracked), all PASS:
  - The touch HUD in landscape and portrait (slot geometry, the AUTO tag on Peck only).
  - Scheme A arrows inverted T, scheme B Q W E R row, pad Y/X/A/B inverted T.
  - The Settings Keyboard row switching the strip.
  - Simulated input through real Input System devices: keys of both schemes and digits, 16/16; Peck tap and 0.5 s toggle; pad A/Y/B/X and shoulders, 8/8; Start opens the Leave sheet and B closes it without casting slot 3 (BL-202); L3 cancels with no cooldown.
- **Still needs hardware:** BL-202 on a real pad and BL-205 on the Pixel 10 Pro (both awaiting test).
- **BL-204 (`8a92cfd3`):** the five site captures were retaken from the current build, with alt texts and captions updated; site artifact v24. The lobby shows the class flavour names (Brawler, Saboteur, Hit & Run) while Gear Up shows the specialization (e.g. Relentless).
- **Left uncommitted:** opening the Editor filled `projectName` and `organizationId` in `ProjectSettings.asset`; that is for Maestro to decide.

## 🎯 2026-11-20 - Controls batch follow-ups: BL-199/200/201/203 closed, BL-202 fixed in code (`develop`)

- **BL-200 (`f57272ab`):** the dead explicit-aim decode is gone from the simulation (`AimQuantizer`, `AbilityAimForward` `explicitAim`, the `ChickenController` aim branch, `ChickenMovement.Tick` `faceOverride`); `ApplyAimForFire` is now `ApplySoftLockForFire`. Fire direction is unchanged (facing or soft-lock). Kept: `PlayerNetworkInput.Aim` (struct unchanged) and `ChickenController.CastAim` (always zero now; removing it touches `AbilityBaseSO.GatherTargets`).
- **BL-199 (`8dc874b6`):** `ClassStatsAndRegistryGuardTests` pins each class's MaxHP/CargoCapacity/Scale and the 11 active abilities. MaxHP is read from the asset YAML because `ChickenStatsSO` no longer has the field.
- **BL-202 (`cfd34f80`):** pad B both closes the Leave sheet and is slot 3, so the closing press reached slot 3. `LeaveSheetInputGate` (`MatchBackRules.cs`) keeps input blocked after the sheet was up until every move button is released. Still needs a real pad test.
- **BL-201 (`908ec55c`):** `capture_phase6_chunk5.py` deleted. **BL-203:** Kit Lab artifact v14 republished from the assets; saved Spoiler/Thief kit docs reordered to the slot roles.
- **Suite:** batch run with `-nographics`, 3959/3978. The 19 failures are render-state tests that need a GPU (MarkScreenEffect RealRender, D1 FullMound, D11, D8 ring ghost), two MCP-log-line failures, and two Oracle tests waiting on another session's uncommitted map/MatchConfig work. Rerun without `-nographics` when the Editor is free.
- **Site:** fact-check fixes are in `b620fdba` (artifact v23). The Oracle/SCT wording, pile food, comeback event and Spoiler numbers are left to the Oracle v2 session's docs task. BL-204 retakes the captures.

## 🎯 2026-11-20 - Oracle v2: accepted reference, offsets, drift guard; v1 retired (plan Task 6, `develop`)

`OracleReferenceSO` (`Assets/_Game/Data/Balance/OracleReference.asset`) stores each foraging kit's measured best food and its offset in seconds; `OracleMenu` report and `ReportBatch` pass those offsets. `Cluck Wars/Balance/Oracle/Accept as reference` (note dialog; `OracleMenu.AcceptBatch -oracleNote "..."` in batch) re-measures and equalises every kit's result on the mean. The first reference keeps the old meaning (Warrior kits +5 s, the rest 0, note "v1 targets carried over"). The only oracle test that can fail is `OracleReferenceTests.Measured_EqualsTheAcceptedReference` (drift, 0.05 food). Retired: `BalanceOracle`, `SctTargets`, `SpecSctTargets`, `BalanceTypes.cs`, `BalanceOracleTests`, `ShippedMap.OracleMap`; the `ChickenStatsSO` tooltips now say the oracle reports and the value may be tuned by hand. No Maestro wiring.

## 🎯 2026-11-20 - Oracle v2: FarmSim policy fixes and a non-blocking local check (plan Task 5, `develop`)

`FarmSim`: ties between equally near piles (within 0.02 m) go by an order relative to the chicken's own seat, and a chicken carrying food walks home once the clock leaves only the walk, the deposit and one tick (a peck in flight counts), and does not leave home when a round trip plus one peck no longer fits (`FarmSeatResult.Carried` added). The local balance editor's CHECK now runs `OracleRunner` before and after on copies and lists best food per kit, before -> after and the change, plus what the oracle does not model; **it never blocks APPLY** (`BalanceSctCheck.Run` returns `OracleCheck`, no `Passed`; `MapProvider` and `OracleMapHook` are gone). The map is `ProjectInstaller._oracleMap` (serialized, wired in `Resources/ProjectContext.prefab`), so the check also runs in a dev-tools player build. **Maestro: nothing to wire**, the prefab line was added by hand in YAML; open `ProjectContext` once in the Inspector and confirm `Oracle Map` shows `OracleMap`. Not verified: the panel text on screen.

## 🎯 2026-11-20 - Touch hexes tilted to the slot roles (controls batch item 2, `develop`, `c9f8de79`)

Landscape: slot 1 stays in the corner (centre 170,170 from the bottom-right); slots 2 (movement) and 4 (main attack) are mirror images across the 45 degree diagonal through slot 1, 191 px out and 5.4 degrees off the axes (the 125 dp reach and the 35 px gap cap the tilt); slot 3 (flex) sits on the diagonal at 293 px. Portrait: an exact 180 px grid with no tilt, a2 / a3 at bottom 275 (was 270) so slots 2 and 4 are equidistant. `HudControlZones` mirrors the USS. New `Phase6Chunk6Tests.Cluster_Slots2And4MirrorAcrossTheDiagonal_Slot3SitsOnItFurtherOut` pins the geometry from the USS rules. **Verified:** EditMode batch 3956/3957; the one failure is an MCP log message in `Phase8ChunkD1Tests.GrainTile_...`, unrelated. Not verified: nothing was seen on screen this session (no Editor, MCP down); device checks are pending. ART.md 6.7 has the numbers.

## 🎯 2026-11-20 - Long press on Peck toggles Auto-Peck (controls batch item 3, `develop`, `09bce42d`)

On whichever slot holds Peck, a tap pecks when it ends and a hold of 0.5 s (`PeckLongPressRules.PeckLongPressSeconds`) flips Auto-Peck once; the release after the flip pecks nothing, a cancel (Esc, right mouse, L3, the touch edge band) kills the press. Same on touch, keys and pad. An AUTO tag (`hud.autoPeck.tag`) shows on the Peck hex while Auto-Peck is on; the Peck hex never hides. This is the one exemption from "press previews, release casts". **Note:** this item's `FusionNetworkService` part was swept into `152bc426` (-cw_timescale) by another session, so it is not in `09bce42d`. **Verified:** EditMode batch 3928/3928 (`PeckLongPressTests`, 235 lines). Not verified: nothing was seen on screen this session (no Editor, MCP down); device checks are pending.

## 🎯 2026-11-20 - Two keyboard schemes and a Settings choice (controls batch item 6, `develop`, `c46e6e13`)

Scheme A (default): WASD moves, Down / Up / Right / Left arrows = slots 1-4. Scheme B: arrows move, Q W R E = slots 1-4. Digits 1-4 alternate in both; Esc and right click cancel. A two-button "Keyboard" row in Settings (hidden on phones), live, stored in `PlayerPreferences.KeyboardSchemeChoice`. The desktop / pad strip reads like the keys: Scheme B one row Q W E R, Scheme A and the pad an inverted T (slot 2 on top; 4, 1, 3 below). The HUD font has no arrow glyphs, so arrow badges are one rotated sprite, `Assets/_Game/Art/UI/Atoms/HudArrowUp.png`. **Verified:** EditMode batch 3908/3908. Not verified: nothing was seen on screen this session (no Editor, MCP down); device checks are pending.

## 🎯 2026-11-20 - Gamepad on the face buttons (controls batch item 4, `develop`, `4c2ae361`)

A / Y / B / X = slots 1-4 next to RB / RT / LB / LT. L3 cancels a hold. Start opens the Leave sheet and leaves the waiting room. B backs out only outside a match (menus, an open Leave sheet, the podium); in a match it is slot 3 (`MatchBackRules` `opensSheet` false). Badges print A Y B X. **Verified:** EditMode batch 3894/3894. Not verified: nothing was seen on screen this session (no Editor, MCP down); device checks are pending. The pad hold hint (`hud.hint.hold.pad`) still says "B to cancel": the CSV was not changed, a known copy gap.

## 🎯 2026-11-20 - No aiming on PC or pad (controls batch item 5, `develop`, `72e69716`)

Keyboard/mouse and gamepad no longer aim, exactly like touch. Removed: `IInputProvider.GetAim`, `AimInput` / `AimInputKind`, `KeyboardInputProvider` mouse aim, `GamepadInputProvider` right-stick aim + `StickAimFilter`, `CompositeInputProvider` aim selection, `AimRules.Resolve` / `TryRayToGround`, `DesktopInputRules.MouseAimActive`, `AimQuantizer.Encode/Snap`, the telegraph's explicit-aim read. `FusionNetworkService.OnInput` no longer writes `PlayerNetworkInput.Aim` (stays 0, the touch value; the struct is unchanged). The mouse still counts as device activity and right click still cancels a hold; the right stick no longer counts as pad activity. Still in the simulation (not removed, no client sends a non-zero byte any more): `AimQuantizer.Decode` and the explicit-aim branches in `AbilityController` / `ChickenController` / `AbilityAimForward` / `AbilityBaseSO` (candidate for a later cleanup). `tools/ui_capture/capture_phase6_chunk5.py` injects a fake `AimInput` and is obsolete. No Maestro prefab steps. **Verified:** EditMode batch 3891/3891. Not verified: nothing was seen on screen this session (no Editor, MCP down); device checks are pending.

## 🎯 2026-11-20 - Kits ordered by slot role (controls batch item 1, `develop`, `9bebed17`)

Maestro's slot roles: slot 1 income (Peck; Hunt for the Spoiler, Steal for the Thief), slot 2 movement (the Fatty's second attack), slot 3 flex (defence or self utility, or a second attack; least used), slot 4 main attack (combo partner of slot 1). Six kits reordered in `Assets/_Game/Data/Abilities/Passives/*.asset` (the `Kit` lists). Guard tests (BL-156): `FixedKitTests.ShippedKits_HaveTheExactSlotOrder` and `EveryKit_FollowsTheSlotRoles`. Kit tables in GDD 5.3 updated to the assets. **Verified:** EditMode batch 3904/3904. Not verified: nothing was seen on screen this session (no Editor, MCP down); device checks are pending.

## 📓 2026-11-20 - Obsidian vault at the repo root; Notion pages migrated into docs/ (`develop`, not pushed)

Obsidian is an optional reader for the docs; nothing depends on it. Guide: `docs/OBSIDIAN.md`. Vault root is the repo root, links stay standard relative markdown (no wikilinks), no community plugins. Tracked: `.obsidian/app.json`, `core-plugins.json`, `appearance.json` only; workspace, cache and graph files are gitignored. `app.json` hides `Library/`, `Assets/`, `Builds/` and similar from search and graph.

Added `docs/DASHBOARD.md` (links only, no copied numbers), `docs/docs.base` (docs by `status`), `docs/architecture.canvas`. Frontmatter (`status`, `owner`, `type`) is on STATE, BACKLOG, ROADMAP, ARCHITECTURE_RULES, CODE_RULES and FILE_STRUCTURE: the 91 `STATE.md:<line>` anchors in the rules docs and BACKLOG shift by 5 lines (they were already commit-pinned and drifted). The six `docs/FILE_STRUCTURE.md` 7.2 rows were added by `librarian`.

The four Notion pages (GDD v0.3, TDD v0.1, Art Direction v0.1, Classes) were migrated verbatim into `docs/` as `GDD-v0.3.md`, `TDD-v0.1.md`, `ART-v0.1.md` and `CLASSES-2026-08-24.md`, `status: archived`, banners naming the live replacement. They are stale and never a source of numbers. They were briefly in `docs/notion-import/` and dropped, then restored here on Maestro's call (no separate Notion folder). The Notion originals are in Notion Trash for 30 days (BL-197). The repo is public: they go public when `develop` is pushed, and commit `4a957c65` also holds them. The graphify ignore lines live in the per-clone `.graphifyignore`, which is itself gitignored. Open check in the Obsidian UI: BL-196.

## 🧠 2026-11-20 - Automatic MemPalace capture without hooks (workflow, not game code)

- Decision (Maestro, after a Fable review): MemPalace's own Claude Code hooks are not used; a daily no-LLM sweep (`MemPalaceRawSweep`) fills a separate raw palace and a weekly propose-only agent (`mempalace-weekly-curation`) drafts drawers for sessions that skipped `/housekeeping`. Rules: root `CLAUDE.md` "Knowledge routing and housekeeping", skill step 2e2. `cleanupPeriodDays` set to 3650.
- **Verified:** sweep into the raw palace (8 and 745 drawers from two transcripts, idempotent, curated palace untouched at 440 drawers, 2.8 s per MB). **Not verified:** the full 2.7 GB first sweep (running), the first weekly run (Monday), whether archiving a session fires any hook. The main palace shows a recurring "HNSW drift" quarantine on open (older drift folders since May); not caused by this work, search still works.

---

## 🔢 2026-11-19 - Build number identifies the commit (`848cebbd`, `develop`, not pushed)

- Maestro's rule: the build number names the state of the project, so rebuilding a commit gives the same number, still `YY` + minute of year. It is committed in `BUILD_NUMBER`, stamped by `tools/hooks/pre-commit` (and `pre-merge-commit`) on `develop` only; install per clone with `sh tools/hooks/install.sh` (done in this clone). `CluckWarsBuildMenu.HeadBuildNumber` reads it, falling back to HEAD's commit time. Details and caveats: `docs/TESTING.md`, "Build number and tag".
- Builds 26464306 / 26464309 / 26464316 made earlier today used the old build-time rule and have no matching commit number.
- **Not verified:** the new `PlayStoreBuildTests` cases (no Editor connection this session), a real build reading `BUILD_NUMBER`, a merge commit on `develop` stamping it. `docs/FILE_STRUCTURE.md` does not list `tools/hooks/` yet (librarian owns it).

---

## 🔒 2026-11-19 - Play bundle: R8 minify on, mapping and native symbols (BL-182, `develop`, not committed)

- Decision (Maestro): the right level for a kids' alpha with server-side validation is R8 plus symbols, nothing heavier. Changed: `AndroidMinifyRelease: 1` and `useCustomProguardFile: 1` in `ProjectSettings.asset`, new `Assets/Plugins/Android/proguard-user.txt` (keep rules for `com.unity3d.*`, `com.unity.*`, Android games bridges). Not done, noted for later: BL-192 stripping tuning, BL-193 metadata protection, BL-194 third-party obfuscator, BL-195 Server Mode.
- **Verified:** batch `BuildPlayStore` build 26464436 succeeded: `_mapping.txt` (R8 8.10.21, 2.8 MB) written and embedded in the `.aab` as `proguard.map`; `classes.dex` 6.4 MB to 1.1 MB; `*-IL2CPP.symbols.zip` has 7 `.sym` files; same build number on all three. EditMode suite batch run 3900/3901; the one failure, `MarkScreenEffectTests.RealRender_DimColdRed...("PC")` (known render flake), passed in a class rerun 24/24.
- **Not verified:** the bundle on a device (no phone on adb), the Play Console warnings clearing, the `.apk` path (not rebuilt, now also minified). BL-182 stays "done, awaiting test".

---

## 🌿 2026-11-19 - Branches: develop = balance, progression parked (Maestro)

- `develop` now points at the tip of `balance` (`e177474a`), local and origin (forced with a lease pinned to the old tip `f9a72a3e`). The old `develop` (progression slices 0-4 merged as `c74e5903`, plus the 16 site/docs commits on top) is kept as `feature/progression`, pushed to origin at `f9a72a3e`; nothing was lost (0 commits missing, checked). `main` untouched (`384cfa6e`, 6 ahead and 2 behind origin).
- **Next:** human test BL-124, then `balance` into `main` (BL-163, closes PR 3), then fast-forward `develop` to `main`. There is no rebase of `develop` any more: read the older "rebase `develop` onto `main`" lines below as this. Progression returns by merging `feature/progression`; its `ability.egg_shell` unlock key must then be dropped or remapped (Egg Shell is out of the registry). *(2026-11-30: settled by the merge, see "Progression on develop" at the top; the ramp carries no ability keys now.)*

---

## 🛠 2026-11-19 - Dev build stamp, Settings version label, local dev balance editor (`balance`, not pushed)

- **Dev stamp:** dev-tools builds show `<version>+<build number>` bottom-right on every screen (`DevBuildStamp`, UXML in `Resources/Dev/`). The plain `v0.1` is gone from the main menu; production shows the version only at the bottom of the Settings sheet.
- **Local balance editor** (dev-tools builds only, opened from the main menu dev row): edits balance on that device through `BalanceBook` with a Local origin, stored in `<persistentDataPath>/balance/local.json`, applied only while the apply window is open (otherwise "applies next launch"). COPY puts the schema-1 publish JSON on the clipboard to publish later with `/balance publish dev`. No credential, no network, no UGS write. Maestro's ruling 2026-11-18: a narrow exception to ARCH-DATA-14.
- (Superseded 2026-11-20, see the top entry: the check is `OracleRunner`, non-blocking and player-capable.) **SCT check** runs `BalanceOracle` on cloned SOs and blocks a failing proposal, **Editor only**: player dev builds have no map data, so edits to class stats, passives, Peck and MatchConfig are blocked there (an `OracleMapSO` bake was offered and not taken).
- **Verified:** compile OK; EditMode suite 3896/3898 on the first full run, the two failures (an `is PeckAbilitySO` rule hit in `BalanceSctCheck`, fixed; a `MarkScreenEffectTests` render test, passed on rerun) then passed in a 78-test rerun of the affected classes. **Not verified:** the full suite after the fix, the on-screen look of the stamp and panel on PC and Pixel 10 Pro, COPY on Android, a local apply showing the new `bal=`.

---

## 🎯 2026-11-17 - Hunt hunter-side feedback (batch K, decisions H1-H8)

Maestro, 17 Nov: "It is clearer for the victim than the killer. Killer must know the state of the ability and who is the target at a glance." He chose all eight recommended options on the decision page https://claude.ai/artifact/UKj6VChjS8sSpGa2NpaLDT. Design (binding): `docs/superpowers/specs/2026-11-17-hunt-hunter-feedback-design.md`; plan: the plan on backlog item BL-185 (K1-K9).
- **Decisions:** H1a ground brackets on the target in its seat colour + marker x1.5 + metres always shown (red beyond KillRange); H2a the Hunt hex shows the target's colour dot, the draining window and the count (3-2-1, then tenths), POUNCE + tenths; H3a one blocker glyph on marker and hex (star not stunned, red metres too far, lock home wall, egg shelled; no ground reach ring); H4a end word MISSED (new string) or SAFE + the reason glyph held 0.6 s; H5a off-screen arrow from the hunter's bird; H6a no hunter clock pill; H7a paw on the hunter's marker (already shipped since 55615fc2, docs only); H8a buzz at live and at pounce-legal.
- **Corrections to the first read:** the Hunt hex is NOT dimmed during a hunt (NoTarget draws at `HexAlphaReady`; 0.70 is the joystick value), it simply shows no state; and the hunter's marker already wears the paw. Builder calls (design §8): count in the disc centre with the paw as a corner badge, metres with one decimal under 10 m, no word when a mark expires while the pounce was legal, buzzes obey "Buzz When Hit".
- **Scope:** the hunter's own screen only. Nothing the victim or bystanders see changes; no timing, range or rule change; no new networked state or RPC. The live window is 1 s (ArmSeconds 3 inside WindowSeconds 4, `MarkKill.asset`).
- **Verification:** Editor closed, so each item is gated by a batch-mode EditMode run; hunter-view frames come from `cw_markshots` on a dev-tools Windows build (`tools/test-session/scenario-pc.ps1 -Mode solo -ExtraArgs '-cw_markshots -cw_perk Assassin_Spoiler'`). The Ability Lab cannot place a mark.

| Item | Status | Commit | Notes |
|---|---|---|---|
| K1 hunter state rule | Done (3722/3722 batch; first full run had the known flaky `MarkScreenEffectTests` PC case, green on re-run) | `4a47a10e` | New pure `Visuals/HuntRules.cs`: `HuntBlocker` (egg > wall > too far > not stunned), `CountText` (whole seconds, then tenths), `EndCauseFor` over the frozen last live frame (pounce legal -> no word; ended early -> MISSED; walled/shelled at expiry -> SAFE; else MISSED), `MarkerColour` / `BracketColour`. `MarkInputs` += TargetStunned, KillRange, LocalRemoved; `MarkOutputs` += Blocker, Remaining, EndCause, EndHolding; `MarkEvents.Ended`. The hunter's marker holds 0.6 s after a MISSED/SAFE end, then the usual 0.3 s fade; victim and third-party timings unchanged; `AssassinMarkActive` still drops on frame 0. `HuntRulesTests` + `MarkPresentationModelTests` additions. No capture (no new cue yet). senior-dev. |
| K2 the Hunt hex during a hunt | Done (3730/3730 batch) | `a5299d41` | New pure `Input/HuntHexRules.cs` (Applies, TintAlpha, GlyphClass, DigitStep). While the local Assassin's mark is on, its Hunt hex shows a dot in the target's seat colour, the slot's duration ring draining over the mark window in the marker colour (`HexDurationRing.SetColour`), the count from `HuntRules.CountText` owning the hex label (order: stunned cross, hunt, caster stun, egg, cooldown; hand-back restores colour and forces the cooldown repaint), POUNCE with the tenths, and the blocker glyph (star / lock / egg; red metres label for too far, whole metres until K3). Full alpha was already true in code: pinned by a test. `TouchControls.uxml` HuntDot/HuntGlyph/HuntFar on the four slots, `.cw-hex--hunt` rules in `TouchControls.uss`. `MarkKillAbilitySO` and `AssassinExecute` untouched. 8 tests in `HuntHexRulesTests` (hand-back is a pure table + a source guard: the controller cannot run in EditMode). Frames: see the capture row below. senior-dev. |
| K2 first frames | Captured, 3 defects -> K2b | - | Dev-tools Windows build of `a5299d41` (batch `BuildWindows -cwDevTools`, 79 s), solo Spoiler with `-cw_markshots -cw_touchhud` at 1200x540: `Captures/session-20261117-160149/shots/` (11 shots). Seen: dot, draining ring in the target's seat colour, count, tenths in the live second, star / lock / red metres chip, yellow POUNCE + tenths, clean hand-back to the cooldown digit. Defects: POUNCE overflows the hex and its first letter sits under the slot badge (UiProbe U3 on `KillText1`, the run's only finding: VERDICT FAIL UI=1); the count is cooldown-digit sized and touches the paw; the blocker badges are ~12 px. |
| K3 the hunter's marker | Done (3736/3736 batch) | `c85f141a` | `MarkHud.uss` / `.uxml` and the `FeedbackTuning` px constants x1.5 together (box 144, disc 102, ring 57); the disc centre holds the count for the whole hunt, the paw is a top-left corner badge; one blocker badge (lock, shell, new star from `Glyph_Stunned`); the metres chip is always shown, red beyond `KillRange` else seat colour. One home for the chip number: `HuntRules.MetresKey/ChipText/ChipRed` (tenths rounded UP under 10 m so a red chip never reads as the range; whole metres from 10 m), used by the marker and the hex. `MarkOutputs` += MarkerDistance, KillRange. New `MarkMarkerGeometryTests`; two `MarkFeedbackTests` placement fixtures re-laid for the larger box (placement code unchanged: a marker beside a target near the top band falls back to the edge pin sooner). Regression found in review: lock/shell badges waited for the blocker (none while arming) -> restored in K2b. ui-designer. |
| K2b / K3b fixes from the frames | Done (3741, then 3748 batch) | `113afb8a`, `30822c34` | K2b: POUNCE at 28 px fits the hex content below the slot badge (it had overflowed since the word replaced KILL in B3; K2 only exposed it), the hunt count is 51 px (1.4x the cooldown digit) with the paw smaller and higher, blocker badges 40 px on an ink disc, `HuntRules.BadgeFor(mode, blocker)` so wall/egg badges show while arming. K3b: `MarkerPlacement.ClampPin` clamps both axes (a bottom pin put the count label 7 px off the panel; the tuning box now equals the USS box 144), the metres chip has an ink pill, POUNCE tenths at 36 px clear of the word, the hex glyph follows the marker's badge. Frames: `Captures/session-20261117-162251/shots/` (K2b + K3 build: POUNCE fits, count leads, badges read; the run's one finding was the bottom-pin overflow, fixed in K3b). ui-designer. |
| K5r the mark rides the floor arrow (owner revision) | Done (3767/3767 batch); frames in the capture row below | `06bd18c3` | Maestro after the first frames: "It is confusing that positions are tracked with arrows and then when mark is on the marker changes. Mark should be integrated in the arrow at the floor, and only appear above head if inside the circle." Design §9, plan §5 (replaces K5). `HuntRules.AnchorFor` (OverHead / OnArrow / EdgeFallback, 0.4 m hysteresis on the floor ring radius); new pure `MarkedTargetArrowRules`; `RivalIndicator` forces the marked target's floor arrow while it is outside the circle, on screen or not (the old stand-down is gone); `FloorRivalArrows.TryRepresentEmphasised` paints that one arrow x1.5 in `HuntRules.MarkerColour` (seat, red blocked, yellow legal, grey wall, cream egg) on the pooled mesh; `MarkHudController` places the marker at the arrow tip at 0.67 scale without its pointer (chip counter-scaled, on the side away from the hunter), over the head only inside the circle, edge pin only when the ring declines. The victim's forced hunter arrow and skull badge are untouched. A hidden (Hide) target still gets no arrow (it would reveal it). 19 tests in `MarkOnArrowTests`; two source guards re-pinned from the stand-down to the new rule. senior-dev. |
| K5r frames and K5r-b | Done (3771/3771 batch) | `2cb72659` | Frames of the K5r build: `Captures/session-20261117-165322/shots/`. Arming and walled: the emphasised arrow in the target's colour (grey when walled) carries the 0.67 badge with count, paw, lock and metres; inside the circle the K3 disc sits over the head; POUNCE yellow. Two defects. (1) In `mark-live` / `mark-hunt-offscreen` a full-size disc with its pointer sat on the circle: the marked bot had cast Hide (`merged.log:279`), a hidden bird got no arrow, so the anchor fell to the edge pin. Fix: `RivalIndicator.ShouldShow` keeps the marked target's emphasised arrow while it is hidden, with no ring and no chevron under a concealed bird (the marker already tracked a hidden target, so the hunter learns nothing new). Scale and pointer now come from pure `HuntRules.MarkerScale` / `PointerShown(anchor)`. (2) The metres chip measured 22.8 px (UiProbe U4; the probe multiplies by the parent's scale): `MarkHud.uxml` gains a `MarkBody` wrapper that takes the anchor scale, the chip is its sibling at scale 1. 4 tests. senior-dev. |
| K4 hunter-only ground brackets | Done (3780/3780 batch); scenario VERDICT PASS, UI=0 | `a44e9193` | New scene-level `Visuals/HuntBrackets.cs` owned by `MarkFeedback` (never under a chicken, no prefab edit): one MeshRenderer, one 248-vert mesh of four 50-degree arcs on the diagonals, the shared unlit sprite material with vertex colour, no particles. Radius = the target's rival ring world radius x 1.35 (inner edge clear of the ring), stroke 0.16 m + 0.045 m ink outline, height GroundY + 0.019, sorting 4 (rival ring 1, floor ring 2, arrows 3, body FX 5). Colour `HuntRules.BracketColour` (seat arming, red live-blocked, yellow pounce-legal), alpha follows the marker (holds through the end hold), snap-in and pounce breathe off under Reduced Motion; follows a hidden target (the marker and arrow already do). `HuntBracketsTests` (9). Frames `Captures/session-20261117-171825/shots/` (build of this commit, the first run with zero layout findings): brackets yellow at the pounce, the arrow carries the badge in every state including live (K5r-b confirmed), grey arrow + lock when walled. Noted: the red metres on the ink pill are dim -> K3c. senior-dev. |
| K3c, K6, K7, K8 | Done (3793/3793 batch, one full run after the four commits) | `372aa104`, `0cbf0fd5`, `58280494`, `ab619c49` | K3c: the metres chip is a red pill with cream text when out of reach (`.cw-mark-distance--far`, pinned to `MarkHuntBlockedColor`), within reach the seat colour lightened to 4.5:1 on the ink pill (`HuntRules.ChipTextColour`). K6: `hud.pop.missed` MISSED (the only new string); `MarkFeedback` spawns the hunter-only self-pop on `MarkEvents.Ended` (`EndWordKey`: Missed -> MISSED, Safe -> SAFE, else none). K7: `HapticKind.HuntLive` [0,30] amp 120 and `HuntPounce` [0,50,40,50] amp 220 through `IHapticsService`, local Assassin only, existing "Buzz When Hit" setting and limiter; PC has no vibrator, device check on the Pixel 10 Pro. K8: `cw_markshots` gains `mark-outside-circle`, `mark-inside-circle`, `mark-end-word`; `mark-end` after hold + fade; `mark-hunt-offscreen` on the arrow anchor; the state line ends `anchor= blocker= brackets=` and a line `end cause=`. senior-dev. |
| Final frames (build of `ab619c49`) | Scenario VERDICT PASS, UI=0; 2 placement defects -> K5r-c | - | `Captures/session-20261117-173725/shots/` (21 shots, 5 rounds). Seen: arrow + badge outside the circle with the brackets under the visible target; disc by the head inside; yellow brackets and POUNCE + tenths; grey arrow with lock and the red metres pill when walled; MISSED over the hunter with the marker held, then a clean HUD. Log: end cause Missed 6, Safe 2, Pounced 6, None 7; anchors OnArrow / OverHead with blockers TooFar, NotStunned, Shelled, Walled. Defects: the emphasised arrow is pushed off its true bearing by the ring's spread when another rival shares the bearing; inside the circle the disc is placed below the target, on the hunter's own bird. |
| K5r-c, K5r-d placement | Done (3808, then 3811/3811 batch) | `7973875a`, `c1ffb0ab` | K5r-c: `FloorArrowRules.Spread` pinned overload, the emphasised mark arrow keeps its true bearing and the other arrows spread round it; `MarkerPlacement` knows the hunter's own body (slot order above, the side away from the hunter, below, the near side; `TrySlideOutward` along the hunter-to-target line), so the over-head disc never covers the hunter's bird or its You plate. K5r-d: `MarkerPlacement.SettleOnArrow` fits the arrow badge AND its metres pill on the panel at every edge (the chip side was chosen but never fitted: with the arrow pointing down both sides failed and it fell back to below, 27 px off the panel). 18 tests. senior-dev. |
| K9 docs | Done | `12c8eece`, `81ed0461` | GDD §6.4 Assassin paragraph, compendium "what each player sees" (republished, version 19), FEEDBACK.md shipped words (MISSED), the feedback spec's Marked / Hunting row; `librarian`: FILE_STRUCTURE.md (new scripts and tests, generated blocks regenerated, check passes) and CODE_RULES.md enforcement references (CODE-TEXT-04/10, CODE-UI-06/08) plus pattern P20 "geometry and layout invariants on a pure rule". Note: `tools/docs/file_structure.py` does not read `.gitignore`, so `check` fails locally while a build's `Assets/_Game/Resources/BuildInfo.json` exists; never run `--write` then. |
| Closing frames (build of `c1ffb0ab`) | Scenario VERDICT PASS, UI=0 in 121 HUD scans | - | `Captures/session-20261117-180808/shots/` (20 shots, 5 rounds, solo Spoiler, touch HUD, 1200x540). Arrow on its true bearing with the badge and the red metres pill outside the circle; disc beside the target inside; POUNCE with tenths; grey arrow + lock when walled; MISSED over the hunter with the marker held. Log: end cause Missed 7, Safe 1, Pounced 5, None 11. |
| K10 screen edge | Done (3830/3830 batch) | `911c2129` (design §10), `f6bc3cbd` | Maestro, evening: "we are using screen tint colours for the victim, to easily differentiate states of the mark. We definitely should apply that to the hunter (equal or different)". Built as different in shape, same colour language: `HuntRules.HuntScreenTint` / `ScreenTintFor` / `ScreenTintColour` (armed colours from `BracketColour`), `MarkOutputs.HuntTint / HuntEdge / HuntGlow / HuntGlowColour` stepped in `MarkPresentationModel.StepHuntEdge`, `MarkScreenEffect.SetHunt` + a both-moods `Uniforms` (edge only, centre alpha 0, never the Graded pass, the victim's mood wins if both were ever set), `FeedbackTuning` block "Hunt screen edge". `CWMarkMood.shader` maths unchanged, no renderer asset touched. 19 tests incl. a real render per tier. senior-dev. |
| K10b red strength, K5r-e pill | Done (3833/3833 batch) | `60b15a1c`, `cf22b4d1`, `240a6035` | `60b15a1c`: GDD, compendium and feedback-spec text, and the `mark-live-blocked` shot. K10b: the red edge at 0.30 read as brown corners in the first frames, now 0.55. K5r-e: the UI probe's U3 on `MarkDistance` (1 of 122, 3 of 123 scans) was a FALSE POSITIVE: `PlaceChip` moved the pill with its own `translate` and `UiLayoutProbe.Walk` removes an element's own translate as juice, so it measured the pill 30 px below where it was drawn (predates K10, came in with `2cb72659`; the 0 of 121 of the afternoon was chance). The pill's vertical place is now layout (`MarkerPlacement.ChipTopPx`, inline `top`); where it is drawn did not change. 3 tests. senior-dev. |
| Evening frames (build of `240a6035`) | Scenario VERDICT PASS, UI=0 in 122 HUD scans | - | `Captures/session-20261117-223702/shots/` (solo Spoiler, touch HUD, 1200x540): `mark-arming` dark corners, `mark-live-blocked` red edge, `mark-kill` yellow edge, centre clear in all three. Log: end cause Missed 12, Safe 1, Pounced 8, None 4. Two earlier sessions of the evening (`-193755`, `-194546`) are the ones with the weak red and the probe false positive. |
| K11 palette colours | Done (3833/3833 batch) | `0c555e8e` (design §12), `5d46eee1` | Maestro's answers H10-H15 of 18 Nov. H12a: MISSED is cream; his note: the colours belong in the colour config asset. `FeedbackPaletteSO` + `FeedbackPalette.asset` gain a "Death Mark" group (`MarkPounceColor`, `MarkLiveColor`, `MarkMissedColor`, `MarkHunterEdgeColor`, `MarkVictimDimColor`, `MarkVictimColdColor`, `MarkVictimRedColor`), same values as the old literals; `FeedbackTuning`'s mark colours are now properties reading the palette (names kept, no call site changed). SAFE stays `NeutralNoEffectColor` (it is grey, not cream: my text of question H12 was wrong). senior-dev. |
| K12 badge on the arrow | Done (same gate) | `a44ea9be` | H13a + note "over the arrow, not at the tip": `MarkerPlacement.OnArrowCentre(tail, tip, ...)` centres the badge on the arrow's body, moved toward the tail only until `MarkOnArrowHeadVisiblePx` (22) of arrow shows beyond it; the You-plate slide, the panel clamp and `SettleOnArrow` stay; `MarkOnArrowGapPx` removed. Estimate, not measured: an arrow pointing straight up or down the screen is about as long as the badge is wide, so only its head shows. senior-dev. |
| K13 tint exemption | Done (3850/3850 batch) | `0702f907` | H10a + note: the hunter and the hunted stand out from the other chickens. `HuntRules.TintExemptFor` (own + target for the Assassin, own + hunter for the victim, only fully visible birds, only while the mood is drawn), `ChickenVisuals.SetTintExempt` (rendering-layer bit 8 on the body renderers), `MarkFeedback.UpdateTintExemption`, `MarkScreenFeature` stencil mask (bit 7, third pass of `CWMarkMood.shader`; both mood passes skip the bit; the Graded path is a raster pass only while a bird is exempt). Nothing changes when nobody is exempt. `MoodShader_CompilesWithBothPasses` re-pinned 2 -> 3 passes. 17 tests incl. 4 real renders (PC / Mobile x hunt / victim). senior-dev. |
| Frames 18 Nov (build of `0702f907`) | Both scenarios VERDICT PASS, UI=0 (122 and 76 HUD scans) | - | Hunter: `Captures/session-20261118-100617/shots/` (badge on the arrow in `mark-arming`, `mark-live-blocked`; cream MISSED in `mark-end-word`; `exempt=2` on 732 state lines). Marked player (Warrior vs three Spoiler bots): `Captures/session-20261118-101113/shots/` (`victim-close-visible`: own bird and the hunter in full colour on the dark violet screen; `victim-far`). Seen in passing: MISSED and POOF! overlap when the hunter casts Hide as the hunt ends (backlog). |

- **Batch K closed (17 Nov, evening):** head `c1ffb0ab` (code) / this docs commit, suite 3703 -> **3811**, 17 code commits, each gated by a batch-mode EditMode run with the Editor closed, six dev-tools builds and mark sessions, the last one clean. The decision page carries the real frames: https://claude.ai/artifact/UKj6VChjS8sSpGa2NpaLDT.
- **What the hunter has now:** who = the target's floor arrow, larger and in the mark's colour, carrying the mark badge while the target is outside the circle (through Hide too), the disc by the target's head inside the circle, ground brackets under the target in view; state = the count on the marker and on the Hunt hex (3-2-1, then tenths), the draining ring, the target's colour dot, one blocker badge (star, lock, egg) and the metres (red pill beyond 6.2 m), yellow POUNCE with tenths; end = MISSED or SAFE; a buzz at live and at pounce-legal. Nothing the victim or bystanders see changed; no gameplay value, networked field or RPC was touched.
- **Not verified:** haptics (PC binds `NullHapticsService`; Pixel 10 Pro session), the desktop / pad strip version of the hunt hex (every capture used `-cw_touchhud`), portrait, a real two-client hunt (all frames are solo with bots), Reduced Motion on screen (tests only). `Builds/Windows` now holds the dev-tools build of `c1ffb0ab` (it replaced the 13 Nov player).
- **Evening addendum (17 Nov, late):** head `240a6035` (code), suite **3833**. The hunter's screen edge follows the hunt: dark while arming, red while live and blocked, yellow while the pounce is legal; the victim's mood is unchanged. Not verified beyond the list above: the edge on a phone screen (the Mobile tier is covered by the real-render test only). Known and not changed: `UiLayoutProbe` reads a percentage `translate` as pixels (backlog). The arrow and the disc keep the target's colour in a blocked live second (`HuntRules.MarkerColour`), unlike the design text of §9; corrected in the design doc and asked as H15.
- **Answered 18 Nov:** H10a (+ hunter and hunted distinguishable: K13), H11a, H12a (+ colours in the palette asset: K11), H13a (+ badge on the arrow: K12), H14a; H15 answered after the side-by-side on the decision page: leave as built (a), noted as BL-190 for after playtest feedback. **No Hunt look question is open.** Head `0702f907`, suite **3850**. Not verified: K13 on a real Android GPU (stencil in the depth format in use, pass merging); added to the device list.
- **Six look questions are on the decision page for Maestro (H10-H15, answerable there):** tint shape, tint strength, MISSED colour, badge size on the arrow, brackets outside the circle, arrow colour when blocked. https://claude.ai/artifact/UKj6VChjS8sSpGa2NpaLDT
- **Open for Maestro:** the badge on the arrow is 0.67 of the over-head disc (`MarkMarkerOnArrowScale`); the brackets show whenever the target is in view, also outside the circle; MISSED uses the Hunt accent red and reads faintly over dark ground while fading (cream would match the other refusal words).

---

## ⚖️ 2026-11-17 - BalanceBook: server-driven live-ops balance (UGS Remote Config), not committed

Owner rulings D1c/D2c/D3c/D4b (2026-11-17): balance updates ship without an app update. Clients only READ a delta the owner publishes in UGS Remote Config (key `balance`); production builds read the `production` environment, dev-tools builds (Editor, Test Session) read `dev`. No in-app editing, no local-file override. A peer mismatch only warns.
- **Core** `Services/IBalanceSource.cs` (`BalanceFetchResult`: Ok / Json / Error; empty Json = "no delta published"), `Services/NullBalanceSource.cs`.
- **Gameplay** `Balance/BalanceBook.cs` (holds and applies everything: baseline = the loaded SOs; canonical delta, 8-hex FNV-1a hash, schema, origin Baseline/Cache/Remote, applied / ignored / refusal lists; restore on Dispose, `Application.quitting` and the Editor guard), `Balance/BalanceJson.cs` (strict JSON reader, no Newtonsoft in Gameplay), `Balance/BalanceRefresher.cs` (boot cache apply + one background fetch; after 3 s it only warns "still waiting", a later answer still applies while the window is open), `Balance/BalanceCache.cs` (`<persistentDataPath>/balance/<environment>.json`), `Balance/BalanceSourceChoice.cs` (`Decide(isEditor, toggle)`, `EnvironmentFor(devTools)`). `Gameplay/FixedKit.cs` gained `Problems(passive, kit)` so a proposed kit is judged by the same rules before it is applied.
- **App** `App/RemoteConfigBalanceSource.cs` (the only Remote Config user; signs in through `IUGSService`; selects the environment by id with `SetEnvironmentID`, so Lobby/Auth stay in the default environment). Package `com.unity.remote-config` **4.2.2** (resolved `com.unity.remote-config-runtime` 4.0.4, assembly `Unity.Services.RemoteConfig`), referenced from `CluckWars.App.asmdef` only and pinned in `AssemblyLayoutTests`. `ProjectInstaller.InstallBalance` binds it (NullBalanceSource in the Editor without the toggle and under `UGS_DISABLED`), applies the cached delta synchronously, then starts the refresh. The apply window closes at the first lobby create / join (`UGSService`, before it reads the hash, so the lobby's `bal` is what the host plays) or when a Game scene loads (`GameInstaller`: solo, Ability Lab), whichever is first: a delta that lands later is cached and applies at the next launch (never mid-match). `UGSService` writes lobby data `bal` = hash on create and compares on join (Warn + yellow F1 line, never a refused join); its `InitializeAsync` / `SignInAnonymouslyAsync` are now single-flight (concurrent callers share the running task, a failed one is retried), because the boot fetch and the menu / auto-host can sign in in the same second.
- **Visible:** the Session line ends `bal=<hash>` (`SessionChange` when it changes); the shipped assets alone read `bal=5465b825`. F1 panel: `Balance <hash> (<origin>)`, plus `BALANCE MISMATCH host=.. local=..` in yellow. Log source `Balance`.
- **Editor:** off by default (assets as on disk). **Cluck Wars / Balance / Remote Config In Editor** turns it on (dev environment + this machine's cache); `BalanceEditorHooks` restores the assets before a domain reload and on exiting Play Mode.
- **Delta schema 1** (top-level keys sorted when hashed; `note` is not hashed):
  `{"schema":1,"note":"why","assets":{"Snatch":{"Cooldown":3.5,"StealAmount":6},"FeatherAura":{"AreaKind":"StaticAoE"},"Speedy":{"MoveSpeed":12.5},"MatchConfig":{"FoodTargetToWin":45}},"kits":{"Bully":["Peck","Snatch","WingSlam","SpeedBurst"]}}`.
  Assets by SO asset name (registry abilities + passives, each class's ChickenStats asset `Warrior`/`Speedy`/`Fatty`/`Assassin`, `MatchConfig`). Only number / bool / enum (number or member name) fields. Unknown asset, unknown field, string/array/object field, deny-listed field: skipped with a Warn, the rest applies. Any bad value (wrong type, non-finite, negative where shipped is not, |v| > max(1000, 100 x shipped), outside the field's [Min]/[Range], illegal kit, duplicate key, two assets with one name): whole delta refused with an Error, previous state kept. `schema` missing or > 1: whole delta ignored with a Warn ("update the app"). Deny-list: AbilityBaseSO `AllowedClasses`, `PeckSlotPreEquippedBy`, `SignaturePreEquippedBy`, `Category`, `BotRole`, `AccentKey`, `TerrainTraversal`, `JumpTier`, `CastMotion`, `Retired`; PassiveAbilitySO `Subclass`; MatchConfigSO `MaxPlayers`, `TargetingMode`, `LoadoutMode`.
- **Not verified live:** no fetch from a real Remote Config environment was made, no device run, no two-client mismatch warning seen, the F1 line not screenshotted. The menu may hold ability text it rendered before a delta landed (until reopened). Boot now signs in to UGS once at launch (it used to wait for the first lobby action), so an offline boot logs the UGS init error lines plus one `Balance fetch ... failed` Warn.
- **Maestro, Dashboard setup:** (1) Unity Dashboard > Remote Config: in the **production** environment add a key `balance`, type JSON, value `{}` or a delta as above; publish. (2) Create (or pick) a **dev** environment (Project settings > Environments), add the same key there. (3) Copy each environment's id into `ProjectContext.prefab` > ProjectInstaller > *Balance* > `Balance Dev Environment Id` / `Balance Production Environment Id` (empty = the environment of the UGS sign-in, i.e. the project default; the log says so once). (4) To ship a change, edit the JSON and publish; clients apply it at their next launch as soon as the fetch lands, if that is before they open a lobby or a match (otherwise at the launch after). Check: the Session line's `bal=` changes from `5465b825` and a `Balance applied (Remote) bal=..` line lists every change; a refusal is a `Balance delta ... REFUSED` Error naming the field. Switching UnityServices itself to the dev environment (which would move Lobby/Auth too and split dev builds from alpha players) is a separate decision, not done.
- Tests: `BalanceBookTests` (43 cases: round trips for float / int / enum / kit, ignored vs refused, schema gate, deny-list, hash, no stacking, text follows value, asset bytes and dirty flag unchanged, refresher + cache, source choice, strict JSON), pinned `SessionLine` tests and `AssemblyLayoutTests` updated. Full EditMode suite in batch mode, 0 compile errors: **3703 / 3703 passed**, 0 failed, 0 skipped (an earlier run had `MarkScreenEffectTests.RealRender_DimColdRed_DoWhatTheRulesSay("PC")` fail, the known flaky render test, and `DisconnectRejoinTests.Rejoin_StillALobbyMember...`, which the lobby check tripped and is fixed).

---

## 📚 2026-11-17 - Knowledge tooling audit: MemPalace purged to curated notes, `librarian` agent, graph routing

No game code changed. Audit of the Claude config files and of MemPalace / graphify use, then the fixes.
- **MemPalace:** the `cluckwars` wing went from 1,533 drawers to 59. The ~1,490 removed were raw file chunks from the 2026-05-26 mine (stale GDD text that outranked every decision in search, and one copy of the old `.mcp.json` with a bearer token). The second wing `CluckWars` was merged in. `mempalace.yaml` now lists only `decisions`, `lessons`, `technical`, `architecture`, `diary`. Never run `mempalace mine` on this repo. Backup: `~/.mempalace/palace.pre-purge-20261117`.
- **Root `CLAUDE.md`:** new section "Knowledge routing and housekeeping" (files for current truth, MemPalace for why, `graphify-out/graph.json` for C# structure, the wing and what counts as a structural change for the housekeeping skill); "Latest tag" now names the v0.1 builds.
- **`.claude/` (git-ignored, BL-171 still open):** new `agents/librarian.md` (lookups, and the only agent that edits the rules docs, ruling D13); `SelfInject.Ensure` replaces the old self-injection line in `CLAUDE.md`, `senior-dev.md`, `qa-reviewer.md`; cravify only when Maestro names it; Pixel 10 Pro in `tester.md`; dead permissions removed from `settings.local.json`.
- **graphify:** `graph.json` was already current (built 2026-11-14, all 618 scripts). `graph.html` regenerated as the community-level view (815 communities); the node-level page cannot be built above 5,000 nodes. Ghost nodes from deleted files remain (BL-174).
- **Agent workflow (same day):** the lifecycle is written in `.claude/CLAUDE.md` (look up with `librarian`, plan, build, review, docs upkeep by `librarian`, close). `senior-dev` ends its report with a "Docs upkeep" line; `qa-reviewer` reviews against the rules docs. Every agent now has an explicit model (`opus`: `code-architect`, `qa-reviewer`, `mechanics-designer`; `sonnet`: the rest), so none inherits the session's. Seven spec-only agents have Edit and Write disabled (`qa-reviewer`, `tester`, `mechanics-designer`, `narrative-designer`, `audio-designer`, `level-designer`, `ux-designer`). The routing table lives only in `CLAUDE.md` "Agent routing" (then `.claude/CLAUDE.md`, merged 2026-11-18). `mechanics-designer` and `ui-designer` were rewritten to point at the assets and rule IDs instead of carrying lists that had gone stale (13-ability pool, `MaxHP`, Canvas Scaler, deleted classes).
- **Graph limits, measured:** `graph.json` holds 13 incoming references to `ChickenCargo` where a search finds 67 files, so it is for clusters, paths and call overviews; "every user of X" is a Grep. `docs/CODE_RULES.md` CODE-PROC-02/04/05/07 and its stale-line appendix were updated by `librarian` (its first run).
- **Open:** MemPalace has no drawer for why the match is 40 food / 45 s. `docs/FILE_STRUCTURE.md` is behind the uncommitted `Balance/`, `App/`, `Services/` scripts of another session. `docs/ARCHITECTURE_RULES.md` Appendix A listed the `.claude/CLAUDE.md` self-injection line as stale (since fixed in the root `CLAUDE.md`).
- **Fable policy (same day):** Maestro unlocked Fable ("use it only when necessary or when it means a big upgrade"). It is a per-call escalation, never a default and never pinned in an agent file: CODE-PROC-03 was rewritten by `librarian`, the full text is the "Model policy" paragraph of `~/.claude/CLAUDE.md`, and `.claude/CLAUDE.md`, `code-architect.md`, the `panel` and `architecture-audit` skills and `docs/ARCHITECTURE_RULES.md` no longer give the old "credit pool exhausted" reason. Agent models are unchanged (opus or sonnet in every frontmatter).
- **`/workflow-audit` skill** (global, `~/.claude/skills/workflow-audit/`): repeats this audit; built to run on sonnet, with every decision in `references/policy.json` and the scripts (`scripts/audit.py` is the entry point). A monthly routine runs it read-only on the 1st.
- **Haiku for routine work** (owner, 2026-11-17): git handling, renames and known check runs go to `developer-haiku` when they are more than two or three commands; the caller keeps the decisions (CODE-PROC-04, global "Model policy"). The owner also confirmed the three Fable cases.
- **`/housekeeping` skill rewritten** (global): commits only this session's files by explicit path (via haiku), MemPalace by rule (find the wing, update before add, what never to file, KG facts, search check), and a read-only `scripts/graph_state.py` that gives the graph verdict. It reports the graph as stale now: 11 structural changes since `5aba956e` (the BalanceBook commit), so `/graphify . --update` is due.
- **Done:** the two May palace backups that still held the token were deleted. Rotate the ai-game.dev token if it is still valid.

---

## 🏷 2026-11-15 - Alpha version 0.1, package `com.wugnar.games.wars.cluck`; builds regenerated

Maestro's rulings: the alpha is version **0.1** and the package is **com.wugnar.games.wars.cluck** (was `com.cluckwars.game`). Set in `ProjectSettings.asset` (`bundleVersion`, Android and iPhone identifiers), in `BuildGuards.AppIdentifier` and its test (`cc8bc169`), and in the settings commit `194a4df8`. Build tests 54/54.
- Windows + Android APK: build **26458919**, tag `v0.1+26458919`, `Builds/Android/CluckWars-0.1.apk` (versionCode 26458919).
- Play bundle: build **26458925**, tag `v0.1+26458925`, `Builds/Android/CluckWars-0.1-26458925.aab` (versionCode 26458925, upload key). Each run has its own number, so the two differ by minutes.
- Tags are `v<version>+<build>` now, without the word alpha, because the version is 0.1. The build info's `sha=` still reads `cc8bc16` (the build ran before the settings commit); the content is the same.
- **Play Console:** the package name cannot change after the first upload. If the app was created with `com.cluckwars.game`, create a new app with `com.wugnar.games.wars.cluck`.
- Earlier tags (`v0.5.0-alpha+26458746`) stay as history.

---

## 🏷 2026-11-15 - `v0.5.0-alpha+26458746` on `91a0b04a`: the alpha rebuilt with the build number

Rebuilt with Build All on the build-number code (`a0778d8f`): Windows and Android, production, devtools off, 0 compile errors. Build number **26458746** (2026-11-15 13:46 UTC), in the Android `versionCode`, `BuildInfo.json` (`build=26458746`) and the Windows data. Tag `v0.5.0-alpha+26458746` on `91a0b04a`, local, not pushed. The build's own last line suggested `v1.0+26458746` (from `bundleVersion` 1.0); the alpha keeps the `v0.5.0-alpha` name. This replaces the earlier `v0.5.0-alpha+26457265`, which was made by hand and had no build number inside it.

---

## 🔢 2026-11-14 - One build number per build: tag, Android versionCode and build info (`a0778d8f`)

Maestro's rule: every build gets one **build number** = two-digit UTC year + minute of the year padded to 6 digits, always 8 digits (2026-11-14 13:05 UTC = `26457265`). Tags are `v<version>+<build number>`; year + seconds was ruled out because it exceeds Play's versionCode cap of 2,100,000,000.
- `CluckWarsBuildMenu.BuildNumber` / `PlayVersionCode(number, current)` (never below current + 1, capped) / `TagName`; every menu run computes the number once, so Build All's Windows and Android share it; every Android build (APK and AAB) sets the versionCode for the build only (ProjectSettings stays `1`). `BuildInfo.json` and the Session line carry `build=`. The run ends with `[Build] Build number N - tag this commit as v<version>+N`. Docs: `docs/TESTING.md`, "Build number and tag".
- Tests: filtered 26/26, full EditMode 3659/3660 (the known flaky `MarkScreenEffectTests` PC case, 2/2 alone).
- The alpha tag was renamed by hand to `v0.5.0-alpha+26457265` (from its build time). The current `Builds/` predate this code: their APK has versionCode 1 and no build number in BuildInfo. Not yet seen in a real build log; the next build shows it.

---

## 🏷 2026-11-14 - `v0.5.0-alpha` tagged on `ef72450d`; alpha playtest builds made

Builds for the alpha playtest (BL-124), from `balance` at `ef72450d`, production (devtools off), Build All OK, 0 compile errors:
`Builds/Windows/CluckWars.exe` (227 MB, BuildInfo `ef72450`) and `Builds/Android/CluckWars-1.0.apk` (120 MB, BuildInfo `ef72450+dirty`: Unity rewrote `UnityConnectSettings.asset` mid-build, the code is the tagged commit). Annotated tag `v0.5.0-alpha` (renamed `v0.5.0-alpha+26457265` the same day), local, not pushed. A stale Nov 11 `Assembly-CSharp.dll` left in `Builds/Windows/CluckWars_Data/Managed/` (not in `ScriptingAssemblies.json`, so never loaded) was deleted. Not launched by an agent. After the test: `balance` into `main` (BL-163).

---

## 🌿 2026-11-14 - `simplify-abilities` merged into `balance` (BL-162); the branch is deleted

`balance` was fast-forwarded from `907869a0` to `ca3a8d51` (everything that was on `simplify-abilities`, no conflicts) and `simplify-abilities` was deleted (it never had a remote branch). **Work now continues on `balance`.** The entries below still name `simplify-abilities`: read that as `balance`. `balance` is 258 commits ahead of `origin/balance` and not pushed. Next: the human test (BL-124) on fresh builds (the Nov 11 builds predate the Slow split), then `balance` into `main` (BL-163, closes PR 3), then fast-forward `develop` to `main` (superseded 2026-11-19: `develop` = `balance`, no rebase).

Correction to the Slow split entry below: the icons were changed afterwards (`7e47445d`). The instant Slow keeps the plain snail; Slow Area now shows the snail inside a disc.

---

## 🛠 2026-11-13 - Slow split in two (instant Slow + Slow Area) and every ability text read from its SO (`simplify-abilities`, not pushed)

Maestro's 2026-11-13 rulings. Batch EditMode: **3653/3653**, 0 compile errors. In-game visuals not verified.

- **Slow** (`SlowAbilitySO`, `Slow.asset`, job Slow): instant timed slow through `SendControl` / `RPC_ApplyAbilitySlow` (Slippery, Relentless, Bulwark, Shield walk/egg, base wall all inherited). Placeholders: radius 6.48, factor 0.55, 3 s, cooldown 6 s. Gated like the stun bursts (`RequiresEnemyInRange`). Own icon (`Icon_SlowAbilitySO.png`, a copy of Slow Area's art) and own accent (`AccentKey.SlowBurst = 11`, `FeedbackPalette.SlowBurstAccent`).
- **Slow Area** (`FeatherAura.asset`, display only renamed, job `AbilityJob.SlowArea = 12`): AreaKind selects the shape on the asset - Aura (shipped) or StaticAoE (placed zone at the caster, no forward offset, aim shape SelfCircle). Placeholders: 6.48 m, 0.55, 5 s, cooldown 7 s. The aura ring draws only for an aura.
- **Kits**: Relentless, Featherfoot, Slippery carry Slow (slot 3); Hoarder, Thief keep Slow Area. Registry has both.
- **Text**: all active ability descriptions use the new wording; placeholders `{window}` / `{live}` (Hunt, live = window - arm) added; digit guard test covers registered abilities and passives' perk lines. Description cap raised 110 -> 140 (Hunt and Egg Shell are 126-129 chars): **check the ability detail strip fits in a screenshot**. Passive raw `Description` fields still quote numbers (not shown to players; PerkTextTests pins them); Spoiler's goal comes from MatchConfig.
- **Left for Maestro**: balance of both slows; `docs/site/index.html` not republished; Slow and Slow Area share art.

## 🔍 2026-11-13 - Playtest loose ends: the aura invariant, the Lab's round-start FAILs, and a silent HitConfirm (`simplify-abilities`, not pushed)

Three BL items from the 2026-11-13 live runs. Diagnostics only: no gameplay number, networked layout, enum value, prefab, scene or `.asset` changed. Validated in batch mode (`unity test --mode EditMode`); baseline 3630/3630, branch ends at **3637/3637** (7 new fixtures).

| Item | Status | Commit | Notes |
|---|---|---|---|
| BL-145 aura false FAIL | Done (3635/3635 at the commit, 3637 with BL-146) | `9b79ff61` | `InvariantProbe.Auras` counted every deep-inside sample, so a victim the slow could not legally touch read as `aura-victim-snared`. It now excuses exactly what `ChickenController.CheckAbilityZoneSlow` refuses: the victim's `IsSlowImmune` window (Egg Shell's egg, the Shield's walk and egg) and a claimed base's wall between the aura centre and the victim. Excused frames are counted under their excuse and printed (`excused= immune= wall=`), never dropped. |
| BL-146 Lab round-start FAILs | Done (3637/3637) | `4380869f` | `CheckStart` gathers the bases first and skips when there is none - `RoundInvariants.RoundStartIsCheckable`, a positive condition, not a scene-name blacklist. The Ability Lab spawns no `PlayerBase` by design, which is exactly what made its held 3600 s match look like a broken round. The skip is logged. |
| BL-147 HitConfirm has no clip | **Left open - needs audio authored** | - | Not a wiring bug: the project ships 19 audio files and none is a hit confirmation, so there is nothing to wire. `AudioRegistry.asset` was not touched. |

- **What was excluded for BL-145, and what deliberately was not.** Excluded: `IsSlowImmune` (which already covers a full control-immunity window) and `PlayerBase.WallBetween(auraCentre, victim)`. Not excluded: **Slippery**, which weakens a 0.55 aura slow to 1-(1-0.55)x0.6 = 0.73, still far under `SlowVfxFlagThreshold` (0.92), so a resisted victim must still read `Snared`; and **Featherfoot**, which ignores only the pile and the collision slow and never an ability or aura slow (its own doc says so). The exclusion fires only when the refusal condition actually holds on that frame, so it cannot silence a failure it does not explain.
- **The three failures.** 39/209 (4-client, round 3): Egg Shell 0.13 s after the aura landed - excused now. 62/204 and 0/141 (solo): the logs are not in the repo, so these were traced through the code, not re-read. Featherfoot does **not** resist the aura slow, so the Featherfoot victim is not a passive false positive; the only legitimate refusal that fits a long unbroken zero is the base wall (keep-out 2.5 m, aura radius 6.48 m, deep core 3.89 m - a bird banking inside its own base with the caster clamped on the wall is deep inside and unslowed for the whole cast). Not proven. If a future run still FAILs with `excused=0`, it is a real bug and must be treated as one.
- **BL-147, filed not fixed.** `SfxId.HitConfirm` fires from `HitFeedback.cs:631` and wants, per the field tooltip, a short rising tick (~90 ms) on the local player's own landed cast. `AudioRegistry.asset` has only `AbilityFizzle` and `AbilityCancel` filled; nine other `SfxId` slots are empty for the same reason - `AbilityActivate`, `Deposit`, `CargoFull`, `AbilityExpire`, `CastWhiff`, `DeniedClick`, `ShellClose`, `ShellOpen`, `HuntLive` (the last is deliberately optional). `docs/ART.md` §8 lists "hit reaction" among the SFX priorities but names no clip, and `docs/site/index.html` says nothing about audio, so neither needed an edit.
- **Not verified (nothing live was run):** that a real 4-client session now reports `excused=` instead of a FAIL, and that loading the Ability Lab is quiet. Both need a live check. No player-visible change in either fix - the probe is read-only diagnostics.

## 🎨 2026-11-13 - The bird vanishes inside the Egg Shell instead of clipping out of it (`simplify-abilities`, not pushed)

Maestro: *"the egg is still smaller than fatty, and it clips. Don't adjust the size (still different per class, based on the size stat), but make the chicken disappear when entering and appear when exiting (with an animation)."* No size, cap, scale or per-class value moved; no prefab, scene or `.asset`; no gameplay number. Presentation only. Suite 3620/3620 in batch mode (`-runTests -batchmode -testPlatform EditMode`), baseline 3602 + 18 new.

- **Mechanism: the existing pushed-opacity path, not a second way to hide a bird.** `ChickenShellVisuals` computes a conceal ramp and hands it to `ChickenVisuals.SetShellConcealment` — the same component that already owns the shared dithered ghost (`Chicken_Ghost.mat`) for Invisibility, Smoke Roost and stun. The ghost carries the two transitions; for the **sealed stretch** (conceal ≥ `ShellBodySealedConceal`) the body renderers are switched off outright, because a dithered opaque clip at alpha 0 is not a guarantee that no pixel and no shadow survive. Each renderer's own `enabled` is saved and handed back.
- **The animation rides the existing `tuck01` ramp.** The bird tucks, squeezes and fades together over the close, and is gone exactly when the cap seats (`ShellBodyFadeOutFraction` **is** `ShellCloseDropSeconds / ShellCloseSeconds`). On the hatch it stays hidden through the first `ShellBodyFadeInDelayFraction` of the open — the cap pops, the shards, yolk and cap feathers leave — then fades back in over `ShellBodyFadeInFraction`, finishing at 0.85 of the phase. Every number is a **fraction of its own phase**, so it is identical for every class and for Reduced Motion (which only shortens the phase) and can never outlast it.
- **The Invisibility floor is untouched.** `HiddenVisibilityRules.AlphaFor` still floors your own faded bird at `LocalHiddenOpacityFloor` (0.45). The egg is its own reason to hide: the floor is applied first, the conceal multiplies the result, so the egg hides the bird from **every peer including its owner** (the egg, its stripe, its cracks and the countdown are what the owner reads instead) without weakening the rule for Hide. The composition is now one pure, tested `ChickenVisuals.BodyAlpha(raw, isLocal, conceal)`.
- **Mid-egg observers.** The seeding path (`Observe` → `EnterIdle`) seals on the spot, so a peer that joins or starts observing while the egg is already running shows a hidden bird immediately rather than fading one out. `GoOff` and `OnDisable` always release the conceal.
- **New `FeedbackTuning` constants:** `ShellBodyFadeOutFraction` 0.60, `ShellBodyFadeInDelayFraction` 0.35, `ShellBodyFadeInFraction` 0.50, `ShellBodySealedConceal` 0.999.
- **Guards:** `ShellBodyHiddenTests` (18) — fully hidden for the whole sealed stretch on a local and a remote bird, hidden at once mid-egg, whole again when the hatch finishes, every fade inside its own phase for both normal and Reduced durations, the fade-in starts only after the cap is visibly away, the renderers go off only for the sealed stretch and come back exactly as they were, the A1 floor re-stated unchanged, and the egg sizing re-pinned as untouched. `ChickenVisuals.BodyAlpha`'s parameter is named `raw` because `HideBeatTests` pins that exact line.
- **Fourth pass — the hatch return moved after the shell, and a cargo scare that was scenery.** The 60 fps capture confirmed the core requirement met (last stipple 8–10 frames before T0 across four closes). Three follow-ups. (1) **The crate beside the sealed egg is not a carried visual** — `Prop_crate` is arena cover dressing baked into `Map.unity` as `Terrain_Cover_*`/`CoverVisual` (`CoverBoxDresser`), and there is no carried-cargo prop anywhere: the only `[SerializeField] GameObject` on any chicken presentation is `ChickenShellVisuals._shellModel`, and the only `Instantiate` under a chicken is the class model, which **is** the conceal's renderer set. Carried food is shown by the cargo bar and count above the head. Guards added so a future carry prop cannot appear unhidden. (2) **The empty cup reads as 7–9 frames rather than the designed 3** because the shrink and sink *lead* the alpha by design: the bird is imperceptible from about conceal 0.8, which on the 0.30 s ramp is ~5 frames before conceal 1, plus the 3-frame lead. The ramp is not completing early and nothing else keys off it — benign, left alone. (3) **The hatch return moved out of the open phase into a tail after `GoOff`** (`ShellBodyReturnSeconds` 0.18 s): inside the phase it could not have both runway and a cleared cap, since the cap only finishes scaling out at the very end. The bird now stays fully hidden for the whole hatch and grows back out of the ground, rising out of its sink, with no cup, no cap and no shell root — among debris that lives 0.55 s from a 0.40 s hatch. Only the hatch hands back gradually; death, a folded walk and `OnDisable` all snap.
- **Third pass, after a 60 fps capture — the vanish moved out of the close and into the WALK.** Passes one and two both faded *during the close* and both failed the same way (3–5 frames of the Fatty drawn over and outside the shell), because the close **opens** with the cap already a large object over the bird (`ShellCapDropFromScale` is only 1.6 × the seam) and the cup still low around its legs: there is no moment inside the close where a bird larger than its egg can fade unseen. The bird now shrinks, **ducks down into the cup** (`ShellBodyVanishSink`, the lever that removes the "feet and tail outside the cup" artefact) and fades over the last `ShellBodyVanishSeconds` (0.30) of the walk, finishing `ShellBodyVanishLeadSeconds` (0.05) before the cap appears — timed off `remaining - eggSeconds`, which is exactly when `ShieldRules.EggStartsNow` starts the egg, replicated and identical on every peer. `EnterClose` also hides outright, so the invariant holds for the paths the walk cannot cover (no walk at all, a cut-short walk, a dropped frame). Close and Idle are now a flat conceal of 1, never a ramp. A walk whose egg was cancelled by another cast keeps its bird. At full conceal the shrink and sink put **every** shipped class entirely below the feet plane, so the last frames are safe whatever the alpha. Hatch: the cup and cap now stop rendering below `ShellHalfGoneScale` (the returning bird was standing on the sunk cup's flat white disc), and the return is delayed to `max(ShellCupSinkSeconds, ShellOpenSeconds − ShellCapScaleOutSeconds) / ShellOpenSeconds` = 0.75 — the cup gone and the cap at its apex on its way out.
- **Second pass, after a capture.** The sealed egg was clean, but the *transition* was not: at mid-fade the Fatty — bigger than its capped egg — was still drawn as a screen-door ghost **in front of** the shell, punching cross-hatch through the egg's own art and haloing outside its silhouette, because the first pass only finished the fade when the cap *seated*. Two levers, both used: (1) the fade now ends before the cap has come `ShellBodyGoneByCapTravel` (0.25) of the way down — `ShellBodyFadeOutFraction` is **derived** from the real `CapSeatFactor` ease-in-quad, 0.30 of the close = 0.09 s; (2) the body also shrinks on the conceal, *ahead* of it (`ShellBodyVanishScale` 0.18 on `conceal^ShellBodyVanishLead` 0.5), so by the time it is translucent enough to stipple it is already small enough to sit inside the shell — measured per class, the Fatty's worst drawn height is 1.00 m inside a 1.55 m egg. The hatch delay is likewise **derived**: `ShellCupSinkSeconds / ShellOpenSeconds` (0.625), so the bird returns only once the cup has sunk away and there is no shell left to be drawn over. Reduced Motion takes a binary path (hidden for the whole close/idle/open): its close never drops a cap — it grows an already-closed egg — so a partial alpha there could only ever be drawn over the egg. `TickClose` / `TickOpen` now fly the shared pure curves `CapSeatFactor` / `CupSinkYScale`, so the guards assert against the real motion, not a copy.
- **Not verified (nothing live was run):** how the fade reads in motion at 60 fps and on Android, the hatch ordering against the cap feathers on screen, and a real remote peer's view. `docs/site/index.html` and `docs/ART.md` do not describe the bird's visibility inside the egg, so neither needs an edit.

## 🛠 2026-11-13 - Architecture audit fix batch 6, the last code batch (A16 part 2, A21, A22, A23 + batch-5 leftovers) (`simplify-abilities`, not pushed)

Rules now in `docs/CONVENTIONS.md` ("Status effects, colours, UI plumbing and oversized components", and the measured exception on the `Planar` bullet). No prefab, scene or `.asset` was touched and no gameplay number changed. Validated in batch mode (`unity test --mode EditMode`) after every commit; baseline at `780f1642` was 3577/3577, the branch ends at 3602/3602.

| Item | Status | Commit | Notes |
|---|---|---|---|
| A16 part 2 status-effect table | Done (3592/3592) | `5dea7827` | `StatusEffects` (Presentation) relates `ControlKind` / `ControlState` / `ControlVfx` / `Badge` / `ZoneEffect` and owns the badge glyph, word, countdown rule and text colour. Five switches and three inline bit tests in `ChickenStatusBadges` become table reads (-64 lines). 15 tests: totality over all five enums, and the five replaced lookups re-stated as they read before and compared for every badge and value. |
| 2a `AbilityController` slot fan-out | Done (3595/3595) | `e679fc61` | The four serialized slot fields are read only by `GetSlot(int)` and written only by `SetSlot(int, AbilityBaseSO)`; the spawn log is a loop. `AbilitySlotFanOutTests` (3) count the mentions so a second copy fails. **The timers are NOT a `NetworkArray`**: that changes replication and cannot be validated without a live session. |
| 2c `AbilityBaseSO.SearchMask` | Done (3595/3595) | `85666031` | Dead (its own tooltip said "not currently read"; no runtime file named it). Removed with the one test that only exercised it; `ProjectConfigTests` keeps both layer assertions with their real reasons (the collision matrix and `ChickenCargo._searchMask`). The 11 ability assets keep a stale `SearchMask` key in YAML until Unity next saves them. |
| 2b `Planar.Flat` | Done (3595/3595) | `402b0c29` | 26 inline `v.y = 0f` in 15 files; `new Vector3(v.x, 0f, v.z)` is bit-for-bit the same value. `PlanarTests` guards the 27th. |
| A22 part 1 colours | Done (3599/3599) | `ab36cc29` | `ChickenWorldBars` wrote the cargo ramp twice (bar and number); the number reads the bar's own `CargoColor(frac)` now, same answer for every input. Both ramps, the removed-nameplate colour and the knock ring's 0.3 s are named in `FeedbackTuning`; the file keeps one colour literal. `WorldBarRampTests` re-states every constant as the literal it replaced. |
| A22 part 2 UI plumbing | Done (3599/3599) | `745547b2` | `UiElements`: one `SetShown` (3 copies + 56 call sites + 51 inline `style.display` in `MenuUiController`), one `EnsureEventSystem` (4 copies, 3 `AllowedFinds` entries become 1), one bind-or-log query. |
| A23 hygiene | Done (3602/3602) | `4d7d24e7` | `UnityLogService.Error` no longer hides the `[Source]` line behind the cause; `SfxId`s instead of clips at the three sites (4 ids appended, `TryPlaySFX` added, pitch on the id overload); `MatchHudController._bases` gone; the removal sound's audience documented; `OnLocalPlayerHit` kept with its reason. |
| A21 (i) `TouchControlsController` | Done (3602/3602) | `d8b8d619` | 1854 -> 859 + 1028: the input contract and the HUD, one partial class. |
| A21 (ii) `MatchOverlaysController` | Done (3602/3602) | `cc8feb8a` | 1646 -> 822 + 455 (MatchEnd) + 279 (Lobby) + 204 (Intro); the coordinator keeps the lifecycle, the binding and `Update`. |
| A21 (iii) `MenuUiController` | Done (3602/3602) | `86c6c427` | 2972 -> 882 + GearUp 655 + Coop 609 + Sheets 437 + PickBird 314 + Stage 142 + Chrome 138; navigation stays in the coordinator. |
| A21 (iv) `ChickenController` | **Not done, on purpose** | — | 2062 lines, and nothing in it obviously belongs elsewhere: its control-claim RPCs are its own wire surface. The split was built and reverted — see "Left, with the reason". |

- **What a player can notice: nothing is intended to change.** The only behaviour differences are log lines: a renamed UXML element now says so once per name (`UiElements.Bind`), and an `ILogService.Error` with a cause leads with its `[Source]` line instead of the cause. Audio, colours, timings and every gameplay number are byte-for-byte what they were; the three audio call sites that moved to `SfxId` kept their silence on an unfilled slot (`TryPlaySFX`).
- **One real finding, from a test.** Routing the five pure rule files' containment maths (`StealRules`, `BaseDepositRules`, `ControlClaimRules`, `AreaEffectRules`, `BaseWallRules`) through `Planar.SqrDistance` **broke `SenderLatencyTests.ALocalSteal_HasNoAllowance`: a thief standing at exactly the reach was refused.** Computing both sides of `dx * dx + dz * dz <= limit * limit` in one method is not bit-for-bit the same as comparing a returned float against the squared limit — the hazard `HitAttribution.TryBearing` already documents. All of those were put back; the rule and the evidence are in `Planar`'s remarks and in CONVENTIONS.
- **Left, with the reason:** (1) `ChickenController` is unsplit — the extraction of its 370-line control-claim surface compiled and ran, but it failed 24 single-file guards (who may write the comeback flags, who may send a control RPC, that each RPC judges before applying). Making them class-aware is possible; the benefit did not justify loosening the guards A19 had just added. (2) `Rooted` stays a `[Networked] bool` beside `RootTimer` — folding it into `EffectWindow` means deleting a networked property, which is a layout change. (3) `MenuUiController`'s five remaining `style.display` COMPARISONS: they compare the `StyleEnum`, where `UiElements.IsShown` reads `.value`, and the two differ for an element whose display was never set. (4) `PlayerBase.UnownedColor`: Gameplay cannot name `FeedbackTuning`. (5) `HitFeedback.OnLocalPlayerHit` still has no subscriber — `BL-144`; wiring the §3.2 arc changes what a player sees. (6) Menu audio and stage timings stay beside their consumer, as the batch-5 per-class presentation data does. (7) No shared UXML element-name constants: only one name is used in two runtime files, and it is two different elements in two documents.
- **Guards added:** `StatusEffectTableTests` (15), `AbilitySlotFanOutTests` (3), `WorldBarRampTests` (4), `LogErrorFormatTests` (3), two `PlanarTests` cases. `TestSources.ReadClass` makes a source guard read a class, not a file; 28 readers across 27 test files go through it, and no assertion was changed or weakened.
- **Owed (live, not verified; nothing in this batch was run in a game):** (1) the menu, the match HUD, the overlays and the Ability Lab still get their `EventSystem` and are clickable (the four copies of `EnsureEventSystem` are now one); (2) the three split components still bind and draw — the touch cluster and status strip, every overlay (waiting room, intro, podium), every menu page — since partial-class splits are compile-checked but their UXML binding is not; (3) no flood of the new "No X called 'Name' in this UXML tree" warning from `UiElements.Bind` in a real menu session; (4) the Egg Shell, denied-click and HUNT! sounds still play (they resolve through `SfxId` now); (5) the carry and health bars still ramp through the same colours; (6) Android.

## 🛠 2026-11-13 - Architecture audit fix batch 5 (abilities, effects and classes as data: A19, A20, A15, A17, A16 part 1) + playtest follow-ups (`simplify-abilities`, not pushed)

Rules now in `docs/CONVENTIONS.md` ("Cross-authority writes via RPC", "Abilities, effects and classes: data, not type checks"). No prefab, scene or `.asset` was touched and no gameplay number changed (the SCT / BalanceOracle tests are untouched and green). Validated in batch mode (`unity test --mode EditMode`) after every commit; the live gate is at the end of this entry.

| Item | Status | Commit | Notes |
|---|---|---|---|
| A19a sender claims | Done (3495/3495) | `f0c25d63` | `RpcClaim.SenderSpeaksFor` replaces 10 hand-written copies; `RpcRejectionLimiter` replaces 8 `PerKeyRateLimiter(2f)` declarations. |
| A19a input-authority copies | Done (3499/3499) | `1fbc75c4` | `PlayerBase.TryResolveDepositor` / `DescribeRejection` and `ChickenCargo.TryResolveThief` compared the sender with the chicken's INPUT authority; a bot has none, so a bot's steal from a remote human's chicken was always refused. State authority now, like every other claim. **Behaviour change in multiplayer with bots.** |
| A19b unvalidated RPCs | Done (3510/3510) | `669217bc` | `RPC_ApplyKnockback(impulse)` removed (Shove, Roll & Push use `RPC_ApplyKnockbackFrom`: sender, reach, base wall, and an impulse bound = the strongest `EmittedKnockback` in the registry); `RPC_ApplySelfImpulse` own authority only; `ChickenMatchStats.RPC_ResetStats` match authority only. Guard: every `[Rpc]` takes `RpcInfo`. **Protocol change.** |
| A20 Planar | Done (3515/3515) | `3a4f1367` | `CluckWars.Planar` (Core, `Scripts/Geometry`) replaces 8 private planar helpers and 3 inline square roots. |
| Playtest follow-ups | Done (3543, 3544) | `324f4bff`, `8f667fa5`, `127e93ec` | Steal and deposit range use `ChickenCombat.SenderLatency` (the raw RTT reads 0 for a remote player); `ChickenCombat.PeerLatency` is the only `GetPlayerRtt` in gameplay code. `ChickenVFX.s_sharedMaterial` is reset on SubsystemRegistration. CONVENTIONS: `Object.Destroy` on an asset. |
| A20 primitives + zone default | Done (3547/3547) | `7f310d19` | `ChickenController.KnockAway`, `ChickenCargo.StealFrom` (the two old clamps are the same number for every finite input: test), `ChickenController.SendControl` / `SendControlFrom` (`ControlClaimRules.OutgoingSeconds`), `AbilityBaseSO.SpawnArea`, `CanActivate` default for area abilities, virtual `OnDeactivate` (15 empty overrides removed). |
| A15 traits | Done (3553/3553) | `02c30346` | `AbilityBaseSO.Job` / `GrantsStealProof` / `FollowUpPhaseSeconds` / `IconId` replace 63 concrete type checks in 22 files. Allow-list: `AssassinExecute` (reads Death Mark's tuning), `AutoTestConfig` (picks two retired abilities). |
| A17 class table | Done (3561/3561) | `7055b8ae` | `ChickenClasses`: flag, forage rule, wording keys, bot profile, solo roster. |
| A16 part 1 + small items | Done (3577/3577) | `40dafe2e`, `58416438` | `EffectWindow` (Remaining / IsOpen / TryGrant) behind the five `[Networked] TickTimer` windows of `ChickenController`, same properties, types and order; ordinal pins for `ZoneEffect`, `ControlVfx`, `ControlKind`, `ControlState`, `AbilityCategory`, `ChickenClassFlags`. `TouchInputProvider` uses `SlotCount`; two stale comments. |

- **What a player can notice:** (1) in a match with bots and more than one human, a bot's steal now lands on a remote human's chicken (it was refused with a Warn before); (2) a Shove or Roll & Push that crosses a base wall the victim stepped through while the RPC flew is now refused, as a stun already was; (3) an honest remote steal or deposit at the edge of reach is no longer at risk of a refusal. Nothing else is intended to change.
- **Left, with the reason:** A16 part 2 (one mapping table relating `ControlKind` / `ControlState` / `ControlVfx` / `Badge` / `ZoneEffect`, replacing the translation switches) and making `Rooted` one of the windows: not started. `AbilityController`'s unrolled slot fields and switches: untouched (a `NetworkArray` changes replication and cannot be validated without a live session; the switch collapse was not attempted). `AbilityBaseSO.SearchMask`: kept (every asset serializes the default 256, but two tests still read it). About 24 inline `v.y = 0f` flattens of a local vector and the pure rule files' own `dx*dx + dz*dz` containment tests were not routed through `Planar`. Per-class presentation data (menu tints and tiles, podium anchor, picker cluck, the Warrior-only shell squeeze in `FeedbackTuning`) stays beside its consumer, guarded for totality, not merged into one Presentation table. `BotController`'s stun prediction still calls `ResolveOutgoingControlSeconds` directly (a prediction, not a send). `AssassinExecute`'s `CanStealFrom` + `RPC_TransferAllToBountyBag` is a different transfer (the whole load) and does not go through `StealFrom`.
- **Add-one cost (code files to edit):** an ability: its class + the registry asset (0 other code files, was up to 20 consumers keyed on its type); a class: 7 (enum, flag, `ChickenClasses`, `MenuUiController` tints and tiles, `PodiumLayout`, `UiAudioSO`, `UiKeys`), was 14; a timed effect window: the `[Networked] TickTimer` and three one-line members on `ChickenController`.

## 🐛 2026-11-13 - First live playtest of the audit branch: two defects fixed (`simplify-abilities`, not pushed)

Found by a 2-client Shared Mode run of a dev-tools Windows player (`Captures/session-20261113-094129`). Both root causes were proven in an instrumented player (`session-20261113-095528`) before any change, and the fix in a rebuilt one (`session-20261113-101031`: `VERDICT: PASS`, 23 visual scans all `nullMat=0`, no `SlowAuraFeedback` error, 0 `rejected RPC_Drain` over 2 rounds / 30 pecks). Suite 3526/3526 in batch mode.

- **Null particle material in player builds (`0fd115ef`). Predates the audit refactor (`8cd31d76`, 2026-11-07); not shader stripping.** Once a chicken has woken, `ChickenVFX.BuildMaterial()` returns the wired `Fx_Particles.mat` asset. `ArenaWarmupProxies` treated it as its own and destroyed it at the end of the warm-up. The Editor refuses to destroy an asset (the `Destroying assets is not permitted` line was in `Editor.log` all along), a player unloads it, so every chicken particle system drew with a null material for the rest of the session: the `nullMat` warnings, the magenta peck and deposit particles (they are the chicken's own Sparkle/Dust families, there is no pile or base particle system besides the pile kernels, which use the same material), and the `SlowAuraFeedback` wiring error. Fix: `BuildMaterial(out ownedByCaller)`; the proxies destroy only a material they built. Guard: `ChickenParticleBudgetTests.WarmupProxies_NeverDestroyTheSharedFxMaterial`.
- **Honest remote peck refused at 1.0-1.1 m (`fc0cd38f`). Introduced by `7375d311` (audit A02 review).** `Runner.GetPlayerRtt(info.Source)` reads 0 for a remote player in Shared Mode (0.0000 on 16 of 16 remote requests while the peer's own RTT was 116 ms), so `FoodPile.RPC_Drain` had no drift margin and judged the still-arriving proxy against the bare collect reach. Fix: the latency comes from `ChickenCombat.SenderLatency` (floored 0.15 s, capped 0.5 s, 0 for a local invoke) and the distance is measured to the pile's full footprint (the requester's replica can be a fill step larger: same spot read 0.670 m, then 0.983 m one step later). No gameplay value changed.
- **Not fixed, same pattern (raw `GetPlayerRtt` for a remote sender, so a zero margin in Shared Mode):** `ChickenCargo.TryResolveThief` (steal range, `ChickenCargo.cs` ~946) and `PlayerBase.TryResolveDepositor` / `DescribeRejection` (`PlayerBase.cs` ~481, ~560). Neither rejected anything in the three sessions; check them before the alpha.
- **Not verified:** the magenta particles were not looked at in a non-dev build after the fix (the evidence is `nullMat=0`); Android; more than 2 peers.

## 🛠 2026-11-13 - Architecture audit fix batch 4, phase B (five assemblies; `simplify-abilities`)

The runtime code is now five assemblies, `CluckWars.Core` < `Gameplay` < `Presentation` < `Diagnostics` < `App` (rules in `docs/CONVENTIONS.md` "Assemblies"). No C# gameplay code, prefab, scene or gameplay `.asset` changed; the only non-code asset edited is `NetworkProjectConfig.fusion` (`AssembliesToWeave` gained the four Fusion-referencing assemblies, all old entries kept). Phase A missed no edge: every assembly compiled first time. Validated in batch mode only (`unity test --mode EditMode`, Editor closed) plus one batch Windows player build; **the game has not been run since the split**.

| Step | Status | Commit | Notes |
|---|---|---|---|
| B1 Core | Done (3468/3468) | `4c6244b4` | `Logging/CluckWars.Core.asmdef` + asmrefs in `Localization`, `Injection`, `Services`, `Bootstrap`, `Diagnostics/Shared`. Zenject only; `overrideReferences` with `Zenject-usage.dll` (it declares `[Inject]`, used by `SceneLoader`). |
| B2 Gameplay | Done (3468/3468) | `242ba7e9` | `Gameplay/CluckWars.Gameplay.asmdef` + asmrefs in `Abilities`, `Networking`, `Settings`, `Audio`, `Balance`. Woven. Guard proof: with `CluckWars.Gameplay` removed from the weave list and `Library/Bee` deleted, 3 `WeavingGuardTests` fail naming the gameplay behaviours and `PlayerNetworkInput` (3465/3468); restored, 3468/3468. |
| B3 Presentation | Done (3468/3468) | `0e1e2ed4` | `Visuals/CluckWars.Presentation.asmdef` + asmrefs in `UI`, `Input`. Woven (`HitFeedback`). |
| B4 Diagnostics | Done (3468/3468) | `b6730959` | `Diagnostics/CluckWars.Diagnostics.asmdef` + asmref in `AbilityLab`. `Diagnostics/Shared` stays in Core (7 sources in Core's compile list, 0 in Diagnostics'). |
| B5 App | Done (3468/3468) | `7a3d62a6` | `App/CluckWars.App.asmdef` + asmref in `Installers`. 335 runtime sources: 23 Core, 153 Gameplay, 127 Presentation, 28 Diagnostics, 4 App. `Assembly-CSharp` is no longer built. |
| B6 tests + docs | Done (3483/3483) | `c8d652d6` + this commit | `AssemblyLayoutTests` (15 cases). `SceneObjectAccessTests`: `Diagnostics/Shared` lost the dev-tool exemption (it is Core). |
| B7 player build | Done | (no commit) | `CluckWarsBuildMenu.BuildWindows` in batch: `Build Finished, Result: Success`, 227.1 MB, 78 s, devtools off. The player's `CluckWars.Gameplay.dll` and `CluckWars.Presentation.dll` carry the weaver's stamp; no `CluckWars.*.dll` in the player names `UnityEditor`. The build was not started. |

- **Left as is:** `ChickenLocalEventsTests` (presentation folders only: `App`, `Installers` and `Diagnostics` read none of the one-shot counters today), `GameplayPresentationBoundaryTests` (the compiler now stops Gameplay naming a Presentation type; the source guard still covers the call patterns), `RuntimeSourceGuardTests` (scans every folder, `App` included).
- **Stale file:** `Builds/Windows/CluckWars_Data/Managed/Assembly-CSharp.dll` (2026-11-11) is left over from the previous build. The player does not load it (`ScriptingAssemblies.json` lists the five `CluckWars.*` only), but delete `Builds/Windows` before a release build.
- **`CLAUDE.md` line not added** (the agent may not edit it; then `.claude/CLAUDE.md`): proposed text is in the phase B hand-back.
- **Owed (live, not verified):** (1) open the Editor once: expect `m_EditorClassIdentifier: Assembly-CSharp::...` to be rewritten in up to 147 places in assets when they are next saved (cosmetic; commit separately), no missing-script warning, no "has not been weaved" in the Console; (2) `tools/run-clients.ps1`, 2 clients + bots, one full round: chickens, piles, bases and the GameManager spawn, no `[SelfInject]` error and no "has not been weaved" / "no IChickenModelPresenter is bound" in either log (Zenject injection across assemblies in a player, spawn-time Fusion registration); hit feedback plays (`HitFeedback` is the only woven Presentation type); (3) a `CLUCKWARS_DEV_TOOLS` build (`Cluck Wars / Build / Test Session`): F1 debug HUD and `-cw_autosolo` still work (the define reaches the five assemblies through `extraScriptingDefines`); (4) Android / IL2CPP build and launch on the phone: managed stripping against the new assemblies was not exercised (the Windows build here is Mono).

## 🛠 2026-11-13 - Architecture audit fix batch 4, phase A (layering: last cross-layer references removed, files moved; `simplify-abilities`)

Preparation for splitting `Assembly-CSharp` into five assemblies (Core < Gameplay < Presentation < Diagnostics < App). Everything still compiles into one assembly: **no `.asmdef` / `.asmref` exists yet and `NetworkProjectConfig.fusion` is untouched (phase B)**. Validated in batch mode only (`unity test --mode EditMode`, Editor closed); **nothing was looked at in a running game**. No `.asset`, prefab or scene was touched; no networked field or RPC changed. Every file move is a `git mv` of the `.cs` and its `.meta` (script GUIDs unchanged, namespaces unchanged except `AccentKey`).

| Step | Status | Commit | Notes |
|---|---|---|---|
| A0 guard tests | Done (3454/3454) | `43e359db` | `WeavingGuardTests`: on every loaded `Assembly-CSharp` / `CluckWars.*` assembly, every NetworkBehaviour carries `NetworkBehaviourWeavedAttribute`, every network struct / input its weaved attribute, and an assembly with network code is stamped (`NetworkAssemblyWeavedAttribute`) and listed in `AssembliesToWeave`. `MissingScriptsTests`: 0 missing scripts on every prefab under `Assets/_Game/Prefabs`; every script reference in prefab and build-scene YAML resolves to a script whose class loads. |
| A1 simulation constants | Done (3455/3455) | `2bf0590e` | `AbilityHoldStateMachine.TapHoldThresholdSeconds` (0.12) and `ChickenCargo.CargoChangeEventThreshold` (1.5) own the values; the `FeedbackTuning` names are compile-time aliases. |
| A2 player colours | Done (3456/3456) | `4bafd262` | `Gameplay/PlayerColors` defines P1..P4, Neutral, ForCorner, Count; `UI.PlayerPalette` forwards. Bit-identical to the old literals (test). |
| A3 ability accent | Done (3458/3458) | `b8cd3f6b` | `AccentKey` is `CluckWars.Abilities.AccentKey` (same numbers, pinned). `AbilityBaseSO.AccentColor` is the extension `ability.AccentColor()` in `Visuals/AbilityAccent.cs`. |
| A4a capsule maths | Done (3459/3459) | `e3d49aef` | `Gameplay/ChickenCapsule` (`LocalFeetY`, `StandingPivotY`); `ChickenGround` forwards. |
| A4b chicken presenter | Done (3468/3468) | `9ab8f97e` | `IChickenModelPresenter` (Gameplay) / `ChickenModelPresenter` (Visuals, bound in `ProjectInstaller`, `[InjectOptional]` on `ChickenController.Construct`). `chicken.Nameplate()` / `Indicator()` / `StatusBadges()` / `PopAnchor()` / `PopAnchorEntering(badge)` are extension methods in `Visuals/ChickenPresentationAccess.cs` over a holder cached at spawn. No file under Gameplay / Abilities references `CluckWars.Visuals` or `CluckWars.UI` (guard test). |
| A5 auto-test idle | Done (3468/3468) | `48a27d0a` | `MenuUiController.AutoTestIdle` removed; `AutoTestDriver.MenuIsIdle` combines `AutoTestPagesReady` with `MenuShotsDriver.Holding`. |
| A6 diagnostics shared | Done (3468/3468) | `ec2b421e` | `PerKeyRateLimiter`, `DevTools`, `DepositDiagnostics`, `DiagnosticsState`, `BuildInfo`, `CornerTapDetector`, `DebugHudMode` -> `Scripts/Diagnostics/Shared/`. Internal `DiagnosticsObjects` -> its own file in `Scripts/Diagnostics/`. |
| A7 aim rules, session selection | Done (3468/3468) | `d4a811ac` | `Input/AimRules.cs` -> `Networking/`; `Services/(I)SessionSelectionService.cs` -> `Gameplay/Session/`. |
| A8 app services | Done (3468/3468) | `53391c1b` | `UGSService`, `FusionNetworkService` -> new `Scripts/App/`. Four tests' source paths repointed. |
| A9 editor checker | Done (3468/3468) | `cd3646fc` | `UI/Editor/AbilityIconStyleChecker.cs` -> `Scripts/Editor/`; `UI/Editor` removed. |

- **Where things are now:** Core = `Logging`, `Localization`, `Injection`, `Services`, `Bootstrap`, `Diagnostics/Shared`. Gameplay = `Gameplay` (incl. `Session`), `Abilities`, `Networking`, `Settings`, `Audio`, `Balance`. Presentation = `Visuals`, `UI`, `Input`. Diagnostics = `Diagnostics` (minus `Shared`), `AbilityLab`. App = `App`, `Installers`. No lower layer names a type of an upper one (the design-run analyzer and a second name scan agree; their only hits are same-named private nested types).
- **What a player can notice:** nothing is intended to change. One internal ordering difference: `ChickenController.ClassBodyTint` is assigned after the animation helper receives the model root instead of just before (same `Spawned` call, nothing in between reads it).
- **For phase B:** `Diagnostics/Shared` keeps the namespace `CluckWars.Diagnostics`, so that namespace will span two assemblies. `WeavingGuardTests` requires the assembly stamp and the `AssembliesToWeave` entry only for assemblies that hold network code (the weaver does not stamp an assembly it did not modify). A SimulationBehaviour that is not a NetworkBehaviour gets no type attribute from the weaver (the project has none). `ChickenController.IsFromMatchAuthority` and `DiagnosticsObjects` are `internal` and used only inside their own layer; no `internal` member is used across layers today. `docs/ROADMAP.md` still names the old paths of `FusionNetworkService` and the session selection files (history, left).
- **Owed (live, `tools/run-clients.ps1`):** every chicken spawns tinted, animated, with its foot rings fitted and its overlays above the head (Speedy / Fatty model scales), no "no IChickenModelPresenter is bound" error in either log; pops, the hunt marker and the rival chevrons sit where they did; the bases wear their owner colours; ability rings, telegraphs and badges keep their accent colours; `-cw_menushots` followed by `-cw_autosolo` still waits for the walk to finish.

## 🛠 2026-11-12 - Architecture audit fix batch 3 (dependencies and scene objects: A11+A06, A13, DI-6, A05) + batch 2 review fixes S-1..S-5 (`simplify-abilities`)

One way to obtain a dependency and one way to find a scene object, both now in `docs/CONVENTIONS.md` ("Self-injection: one helper", "Finding scene objects: one rule"). Validated in batch mode only (`unity test --mode EditMode`, Editor closed); **nothing was looked at in a running game and no two-client check has been run**. No `.asset`, prefab or scene was touched. No networked field or RPC changed in this batch.

| Item | Status | Commit | Notes |
|---|---|---|---|
| A05 menu class tints | Closed as not a defect (3419/3419) | `3e5c286c`, `a9f50229` | The menu / match tint split is deliberate (Phase 4 item 10): with the registry tints the lightened Warrior and Speedy tiles are dE00 6.9 apart (23.9 today). Dead `Stats` table deleted; `MenuClassTintTests` pins Warrior / Speedy >= 15, every pair >= 14, ink >= 6.9:1 (measured: 6.92 Warrior, 10.67 Speedy, 14.02 Fatty, 8.78 Assassin). |
| DI-6 `Debug.Log` | Done (3404/3404) | `a6654257` | `ProjectInstaller` builds the log service first and reports its unassigned slots through it; `ChickenClassRegistrySO.OnValidate` too. Guard: no `Debug.Log*` in runtime code outside `Scripts/Logging`. |
| A11 + A06 injection | Done (3419/3419) | `9b2ae033` | `SelfInject.Ensure(this, _log != null)` (`Scripts/Injection/SelfInject.cs`) replaces 53 hand-written copies in 47 files: scene container of the object's scene, else any live scene container, else the project container; never throws, reports once per type. `GameInstaller` registers its container first. 9 dead guards removed (8 diagnostics probes, `ArenaReadinessDriver`: container-built, injected before `Awake`). `AbilityController` and `ChickenWorldBars` take their dependencies in `Construct()` instead of resolving from `ProjectContext`. |
| S-1 throwing listener | Done (3422/3422) | `9a53eda4` | `ChickenLocalEvents` keeps one `ListenerList` per event; `LocalRaise` calls each subscriber on its own, logs a throw (`ILogService.Error`, event + listener type, one line per 5 s) and carries on. |
| S-2 + S-3 tick sounds | Done (3428/3428) | `578db1f7` | The tick latches an `AbilityCue` (cancel, fizzle, cargo full, expire); `AbilityController.Render` raises it the same frame; `HitFeedback` plays it by `SfxId` for the `OwnSoundRules` audience. Hit-confirm and whiff also by `SfxId`. `AbilityController` no longer knows the audio service. Six new `SfxId`s, each reported once when its slot is empty. |
| S-4 silent raises | Done (3435/3435) | `d9097d2e` | Every local raise says when nobody listens; `ChickenCargo`, `ChickenController`, `ChickenCombat`, `AbilityController` warn once per event and chicken kind. `ChickenListenerWiringTests` loads `Chicken.prefab` and `Doppelganger.prefab` and asserts `HitFeedback` + `ChickenAnimator` are present and enabled. |
| S-5 ids only | Done (3437/3437) | `424bd399` | `CastEvent` carries `AbilityCode` / `AimedAbilityCode` (registry codes) instead of `AbilityBaseSO` references; listeners resolve through `ChickenLocalEvents.AbilityOf`. |
| A13 scene objects | Done (3447/3447) | `f36ef68e` | 7 registries are `IReadOnlyList<T>` over private lists (owner-only `Register` / `Unregister`, subsystem reset). New `MapGenerator.Instance`; `GameManager` and the bases are reached one way. `MatchCamera` clears itself in `OnDestroy`; the three `Instance?.` calls are explicit null checks. Runtime `Find*`: 43 calls -> 23 (12 in dev tools, 11 bootstrap sites listed with reasons in `SceneObjectAccessTests.AllowedFinds`). |

- **`MapGenerator` is an `Instance`, not a `GameInstaller` binding:** its consumers include network-spawned chickens and the project-scoped probes, and the Ability Lab scene has no `MapGenerator` (a `FromComponentInHierarchy` binding would fail there).
- **Fusion object provider (evaluated, not built):** a Zenject-aware `INetworkObjectProvider` on the runner could inject spawned prefabs before `Spawned`, but it cannot be proven without a live runner (EditMode has none), and `Awake`-time self-injection would still be needed because `Instantiate` runs `Awake` before the provider can inject. The one-line `SelfInject.Ensure` calls stay.
- **What a player can notice:** nothing is intended to change. Possible differences to check live: (1) the cancel / fizzle / cargo-full / expire sounds now play from `Render` in the same frame as the tick that caused them, and a cue noticed twice before one frame plays once; (2) a Doppelganger decoy can no longer produce a hit-confirm / whiff sound (the own-sound rule excludes decoys; they do not cast today); (3) `ProjectInstaller`'s missing-slot warnings obey `_logMinLevel` and carry the standard log prefix.
- **Left on purpose:** `MenuChickenStage.OnBeginCamera` still calls `FindObjectsByType<Light>` once per frame while a stage camera renders (menu only): a cached list could miss a light added at runtime and it could not be proven safe from code. `FenceFadeDriver` / `FencePerformanceSwap` / `SurroundHazeSwap` still discover the baked map's fence renderers and haze set with a once-a-second retry until the Map scene is loaded, then never again (the fences have no component to self-register without a scene edit; a self-registering `SurroundHazeSet` broke two EditMode tests that build the set without `OnEnable`, so it was reverted). `MarkFeedback` still passes clips (it needs a pitch the id overload does not take; its `HuntLive` `TryPlay` is a designed fallback). `TouchControlsController` (denied click) and `ChickenShellVisuals` (shell open / close) still use `AudioRegistrySO.TryPlay`. The two renderer features (`CWHazeFeature`, `MarkScreenFeature`) still borrow the project logger through `ProjectContext`: an asset has no injection point.
- **Owed (live, `tools/run-clients.ps1`, 2 clients + bots):** the match starts and every chicken, pile, base and the GameManager spawn with no `[SelfInject]` error in either log; the HUD scores, timer and DebugHud (F1) fill in; a respawn lands on the home corner (`MapGenerator.Instance`); a master promotion re-arms the generators; Performance Mode still swaps the fence and the surround haze on Mobile tier; own cancel (Esc mid-aim), fizzle (release with nobody in range), cargo-full and expire sounds are heard once each by the player who caused them and by nobody else; hit-confirm and whiff unchanged; the Ability Lab scene still loads (it has no `MapGenerator`); no "Nothing listens for" warning appears.

## 🛠 2026-11-12 - Architecture audit fix batch 2 (presentation events: A10, A08, A12, A04, PRES-4; `simplify-abilities`)

One rule (decision D2a) for how presentation learns about replicated moments, now in `docs/CONVENTIONS.md` ("Replicated moments: one rule"). Validated in batch mode only (`unity test --mode EditMode`, Editor closed); **no two-client check has been run yet** and nothing was looked at in a running game. No `.asset`, prefab or scene was touched. One more networked byte (`ChickenCargo.DepositEventId`) and two changed RPC signatures: every peer must run the same build.

| Item | Status | Commit | Notes |
|---|---|---|---|
| Reset RPCs (A19, added by the coordinator) | Done (3347/3347) | `ec22c31f` | `ChickenCargo.RPC_ResetForNewMatch` and `ChickenCombat.RPC_ResetForNewMatch` reject, before any state change, a call that is neither a local invoke nor from the match authority (`ChickenController.IsFromMatchAuthority`, now `internal static`), rate-limited Warn. Callers unchanged: `GameManager.ResetWorldForNewRound`, the Ability Lab dummy (local invoke). |
| A10 local chicken | Done (3355/3355) | `edbc968a` | `ChickenController.Local` (live object, input authority, not a decoy) and `LocalDriven` (also never a bot: device input). Pure `LocalChickenRules`; cached, re-resolved from `ActiveControllers` on spawn / despawn, reset on subsystem registration. Replaced 12 copies (MatchCamera, TouchControlsController, FusionNetworkService, MatchHud, MatchHudController, MatchOverlaysController, DebugHud x2, AbilitySlotOverlay, GameManager, AutoTestDriver, PerfProbe). Left: `ArenaReadinessDriver` (its check is part of a loop that also waits on every chicken's presentation). |
| A08 missing clips | Done (3361/3361) | `51917ceb` | `UnityAudioService.PlaySFX(null)` still plays nothing and now Warns once per call site (source `Audio`, caller file:line from the compiler). Typed sound ids: `SfxId`, `AudioRegistrySO.Resolve`, `IAudioService.PlaySFX(SfxId)` (an id with no clip Warns once, by name). The service takes the log and the registry from `ProjectInstaller`. |
| A12 one observer | Done (3381/3381) | `b52d0664` | `ChickenLocalEvents` (`ChickenController.LocalEvents`, gameplay side, no Visuals / UI / Audio type) watches `LastCastEventId`, `KnockbackEventId`, `SelfImpulseEventId`, `JumpEventId`, `StealEventId` and raises `Cast` / `Knockback` / `SelfImpulse` / `Jump` / `Stolen`. Cursor rules in pure `EventEdge`. Migrated: ChickenVFX, HitFeedback, ControlStateVFX, AbilityRangeIndicator, ChickenAnimator (jump), TouchControlsController, AbilityLabHud. No presentation file reads a counter any more (guard test). |
| A04 cast animation + sounds | Done (3395/3395) | `b5f33648` | `ChickenAnimator` plays the cast / peck beat from `Cast` on every peer (`AbilityController.TryActivate` no longer calls the animator). Cast and deposit sounds play from the event by `SfxId` under `OwnSoundRules`; new `ChickenCargo.DepositEventId` + `Deposited`. Revert check: with the animator's `Cast` subscription removed, 3 `CastPresentationTests` fail. |
| PRES-4 gameplay -> Visuals | Done (3401/3401) | `a6b49d7b` | Death shake, removed pose and BACK IN cue hang off `ChickenCombat.OnDeath` / new `OnRespawn`; `ChickenCargo.Render` raises `CargoChanged`; `AbilityZone` raises `AttackerNamed` / `ZoneTriggered`; `ChickenController` raises `ClassModelAttached`. `AbilityZone` and `ChickenCombat` no longer import `CluckWars.Visuals`. |

- **Same-frame ordering (how it is kept):** `ChickenController.Render` observes once a frame; every listener that used to poll in its own `LateUpdate` / `Update` / `Render` latches the event in its handler, calls `LocalEvents.Observe()` at its old poll point and then consumes the latch. Whichever call sees the byte move first raises the event, so each beat runs in the same frame and at the same point as before. Direct (unlatched) handlers: the animator cast / peck trigger, the two own sounds, the steal attribution (`HitFeedback.OnStolen`, which `ChickenCargo.Render` still pumps before its cargo delta).
- **What a player can notice:** (1) rivals and bots now play their cast and peck animations on every peer (the fix); (2) **the master client / solo player no longer hears bots' cast and deposit sounds** (they were audible only there; a human's own cast and deposit sound are unchanged, and nobody hears a rival's, as before on clients); (3) a Doppelganger decoy can no longer be taken for the local chicken (range guides, HUD, touch controls, debug HUD: only the camera filtered it before); (4) a missing sound clip now logs one Warn.
- **Still importing `CluckWars.Visuals` from gameplay (batch 4):** `AbilityController` (FeedbackTuning tap / hold threshold and sfx volumes), `ChickenCargo` (`FeedbackTuning.FloatingTextCargoDeltaThreshold`), `ChickenController` (composition: model attach, head lift, `PopAnchor`, indicator / nameplate / badge accessors), `AbilityBaseSO` (`AccentKey` / `FeedbackPalette`). Pinned by `GameplayPresentationBoundaryTests`.
- **Noticed, not fixed:** `AbilityController.PlayLocalSfx` (cancel, fizzle, cargo-full, expire) still plays from `FixedUpdateNetwork`; its audience is already "the local human only", but it breaks rule 4 and would need event ids of its own. `ChickenCombat.Render` still plays the Stun clip for every chicken on every peer (unchanged). `HitFeedback.PlayCasterSfx` and `MarkFeedback` still pass clips, not `SfxId`s. Nothing listens to `SelfImpulse` (a self-applied dodge is silent by design today).
- **Owed (live, `tools/run-clients.ps1`, 2 clients + bots, one remote human):** a rival's and a bot's cast and peck animate on both screens; own cast and own deposit sound once, a rival's and a bot's never; the cast flash, burst, hit-confirm / whiff, PUSH pop, knockback ring, shove skid, HOP!, steal kernels and bearing, cargo `+n` / `-n`, death shake and BACK IN toast look as before on both peers; the Stun hex countdown still starts on the caster's own Wing Slam; a Doppelganger decoy gets no range guides and the camera / HUD stay on the real bird; a second round after a reset still starts clean (the reset RPCs are now sender-checked).

## 🛠 2026-11-12 - Architecture audit fix batch 1 (networking: A01, A09, A03, A02; `simplify-abilities`)

Code-reading findings, none reproduced live. Validated in batch mode only (`unity test --mode EditMode`, Editor closed); **no two-client check has been run yet**. No `.asset`, prefab or scene was touched. All five commits are protocol changes (new / changed RPC signatures, 5 more networked bytes on `AbilityController`): every peer must run the same build.

| Item | Status | Commit | Notes |
|---|---|---|---|
| A01 comeback flags | Done (3280/3280) | `9460e6b4` | `UnderdogSurgeActive` / `LeaderBountyActive` are private-set; `ChickenController.RPC_GrantComeback(ComebackGrant)` (state authority, match authority only via `IsFromMatchAuthority`); pure `ComebackRules`; guard test fails if another file assigns either flag. |
| A09 paired knockback | Done (3289/3289) | `9619a5a5` | `RPC_ApplyKnockbackFrom(impulse, caster)` judged by `AcceptControlClaim` (`ControlClaimRules.EvaluateSource` + the same base-wall answer; reach bound `KnockbackCeiling` = longest reach in the pool). Used by Headbutt, Belly Flop, Snatch and the Spine Coat contact. Shove (CluckShock) and Roll & Push stay on the unvalidated `RPC_ApplyKnockback` (shove-only, nothing to pair with). Of the four converted callers none is in the live roster with a knockback (Headbutt / Belly Flop / Spine Coat are retired, Snatch ships `KnockbackStrength: 0`). |
| A03 loadout replication | Done (3298/3298) | `7a12b7ef` | `AbilityController.LoadoutCodes` (5 bytes: 4 slots + passive, `AbilityRegistrySO.CodeOf` = position in `All` + 1, 0 = none / keep prefab default). Authority publishes in `SetSlots` and `Spawned`; proxies resolve in `Spawned` (before the passive activates) and `Render`. `InvariantProbe` reads the real slot on every peer. |
| A03 validation | Done (3332/3332, run together with A02) | `c12f9359` | `LoadoutClaimRules`: a proxy applies a replicated passive only if legal for the chicken's class, a slot only if it is the kit's (Fixed) or class-pool / pre-equip legal (Free); refused -> class-default passive / kit slot, rate-limited Warn. Matters for the score: `GameManager.AwardMatchEndBonuses` reads every chicken's passive on the master. |
| A02 food transfers (D3a) | Done (3332/3332) | `6b5b4b18` | `FoodTransferRules`: receiver asks + records, owner debits and reports the real amount, only the report credits. Peck `RequestPeck` -> `FoodPile.RPC_Drain(amount, cargo)` -> `RPC_SettlePeck`; steal `RequestSteal` (was `CreditStealAndDrain`) -> `RPC_DrainStolen` -> `RPC_SettleSteal` (refund RPC removed); deposit `RPC_AddFood(amount, cargo)` -> `RPC_SettleDeposit` banked / bounced, deposit stat counted on banked only (`RPC_AddDeposit` removed). Open requests reserve room (`ChickenCargo.FreeSpace`). |

- **Owed (live, `tools/run-clients.ps1`, 2 clients, one remote human):** comeback surge/bounty lands on the remote player; remote peck / steal / deposit credit within one round trip and feel right (the thief's own `+n` may now wait for `StealSelfPopFallbackSeconds` if the kernels land before the credit); a remote player's range rings, badges and shell match its real kit; two birds pecking the last grains of one pile; a deposit from the edge of the base radius is banked or bounces back, never vanishes.
- **Review fixes (same day, suite 3345/3345):** `7375d311` R-1/R-2/R-4/R-5/R-6: every request carries a ushort id the report echoes (`PendingStealLedger.Open` / `TryClose`), refused steals report 0, pile / base reports with no open request are honoured capped at one bite / one flush (steals stay strict), `FoodPile.RPC_Drain` clamps to one bite and checks reach, a flush to a vanished base returns to the hold, ring 16; receiver logic is the pure `FoodRequests<TKey>` that `ChickenCargo` holds and the tests drive. `77becc00` R-7: `RPC_ResetControlStates` is match-authority only. `5e3893d7` R-8 comments. The deposit sound now plays on the base's "banked" answer. R-3 (one round trip before a remote peck shows) is untouched: Maestro's call.
- **Known, accepted:** a STEAL report that arrives after `FoodTransferRules.SettleWindowSeconds` (2.5 s) is refused and that food is lost (the sender is an arbitrary client); `InvariantProbe` has no total-food conservation check (in-flight requests are only visible to the peer that sent them, and restock / golden pile / execute bounty / match-end bonus are legal sources).
- **Batch runner note:** the batch suite showed one flaky render test once on the untouched baseline (`MarkScreenEffectTests.RealRender_DimColdRed_DoWhatTheRulesSay("PC")`, 3262/3263); it passed in all five later runs.

## 🛠 2026-11-10 - Feedback fix batch J (decisions E9-E13, `simplify-abilities`)

Maestro's answers of 10 Nov (spec §12): e9c + note "always draw the player above the others", e10a, e11c (no work), e12a + note "also with an exact timer", e13b. One specialist at a time from the main session; one commit per item; suite green and a capture per item.

| Item | Status | Commit | Notes |
|---|---|---|---|
| J4 Egg Shell text (E13b) | Done (3250/3250) | `846e6a40` | `ability.turtlemode.desc` -> 'Waddle for {walk}s (slows bounce off), then be an egg for {egg}s: nothing can touch you. Press again to hatch.' (renders 101 chars); TurtleMode.asset Description, the SO default and StealProofTests re-pinned. BL-137 closed. No capture (picker text). developer-haiku; its commit trailer names Haiku 5.5. |
| J2 Speeding glyph (E10a) | Done (3251/3251) | `eda55581` | Glyph_Speeding.png redrawn (procedural PIL, 4x supersampled) as the Speed Burst hex bolt silhouette x1.12 with two rounded dashes stacked to its left; canvas 256x228, 17 px ink ring, .meta untouched. Test SpeedingGlyph_IsTheHexBolt_WithTwoSeparateDashes (3 cream islands, bolt IoU >= 0.85 vs the hex icon, ink edge). Sheet J2/speeding_glyph_before_after.png; J2/speed_2_cast and J2_phone: the FAST row glyph is the same bolt as hex slot 1 with the two dashes, readable at row size. Main session checked the sheet and the frame. artist-2d. |
| J1 local band on top (E9c note) | Done (3254/3254) | `c4d61626` | FeedbackTuning.LocalStatusBadgeSortingOrder 15 (band comment: rival pill 10 / text 11 / badges 12 / pops 210; local pill 13 / text 14 / badges 15 / own pops 211); ChickenStatusBadges.OrderFor(hasInputAuthority) applied to every row and glyph renderer in LateUpdate (the controller's Object may be invalid at Awake); FloatingCombatText.PopupOrderFor + SpawnInternal writes the order per spawn so pooled slots never keep a stale one; self-pops local. Nothing moves or fades (E9c, E11c). 3 tests in StatusBadgeLayoutTests. J1_storm/storm_0A_a: the You pill + FAST row print over the P2 pill and the +5 self-pop over the rival SLOW row; the stacks still interleave by design. Main session zoomed the frame. senior-dev. |
| J3a cracked-egg hex icon (E12a) | Done (3257/3257) | `5fb4c9c6` | `Assets/_Game/Art/UI/Icons/Abilities/Phases/Icon_TurtleModeAbilitySO_egg.png` (procedural PIL from the whole-egg icon: silhouette x0.9, 4 px lower, 6-tooth zig-zag crack across the upper third, top lifted 7 px, gap inked; UI sprite capped 256 like the siblings). NoOrphanSprite is non-recursive so the Phases subfolder is legal; 3 PhaseIcons_* tests (not an orphan, import, 9 px open + safe area: mark corner 0 %, badge corner 11.5 %, outside the circle 6.3 %). Sheet J3/egg_icon_before_after.png: the crack reads at 88 px. Main session checked the sheet. artist-2d. |
| J3 egg-phase hex + exact timer (E12a note) | Done (3263/3263) | `bb860c02` | New pure `EggPhaseHexRules` (Input): egg phase when the slot is active and 0 < remaining run <= EggSeconds, tenths via CasterStunCountdownRules (never 0), Format -> `1.4s`; TouchControlsController.RefreshEggPhase toggles `.cw-hex-icon--turtle-egg` (added after the `--turtle` rule in CluckWarsTheme.uss and TouchControls.uss, url = the Phases sprite) and RefreshEggDigit owns CdNum like the A4 caster digit (text in the Egg Shell accent = palette cream, hex tint untouched; parameter named `shield` to keep PlayerPaletteTests' literal guard honest); ApplyEquipped clears the class on re-equip; desktop/pad share the path (not visually checked). 5 EggPhaseHexRulesTests + 1 stylesheet test. J3 (phone) / J3_pc: shield_3_walk whole egg no digit; shield_5_egg cracked egg + `0.8s` cream, matching the EGG 0.8s row; shield_6c_hatch_still / shield_7_over whole egg dimmed + gold `5s` / `4s`. Main session checked the three hex crops. senior-dev. |
| E11 rival rows at the top edge | No work (c) | - | Chevron + pill are enough near the edge. |

- **Batch J closed (10 Nov, late):** all five answers delivered (E11c no work), suite 3250 -> 3263, head `bb860c02`. Review page republished to the same Artifact (version 11) with `cmp/batchJ.png` and the J2 / J3 sheets; all twenty-one decisions marked delivered. Not re-graded. Still owed: device / two-client checks (local strip stun/slow, Hunt paw + red X, remote hidden bird, Mobile storm census, the desktop strip's egg hex), audio clips BL-133, Spoiler passive name (D1), the WADDLE-row-after-a-mid-walk-Peck item from I1, and the storm PUSH-over-SLOW repro (I3).

## 🛠 2026-11-10 - Feedback fix batch I (round 4, no-decision)

| Item | Status | Commit | Notes |
|---|---|---|---|
| I1 | Done (3224/3224) | `0c751805` | Lab tooling only. ClearCooldowns skips running slots; new shots push_over_slow_a/_b (Slow, 0.35 s, Shove) and shield_6c_hatch_still (stick let go mid egg). Captures I1/, I1_storm/. Hatch-still frame shows the feathers above the comb. storm_0B_a still shows a bare WADDLE: not the cd clear but game code (a Peck cast mid-walk cuts the run to 0.53 s and cancels the egg; ChickenStatusBadges ShellPhaseSeconds = max(0, run - EggSeconds) = 0), needs its own item. |
| I2 | Done (3225/3225) | `a6a870e6` | HudLayoutRules.TouchCooldownText: empty at <= 0, whole seconds above; touch branch of RefreshCenterMark uses it (desktop CooldownText already empty at 0). Test TouchCooldownText_NoDigitAtZero_WholeSecondsAbove. Capture I2/hunt_2_cast: hex 1 shows the paw, no 0. |
| I3 | Not reproduced, skipped (stop condition) | - | I1/push_over_slow_a (Slow, 0.35 s, Shove, +0.25 s): PUSH prints one row ABOVE the live snail SLOW row, on top of the fading SLOW entry pop, not level with the row as in storm2/storm_2C_a (there PUSH sits on the row with the pill near the top edge). No code change; the storm case needs a closer repro (likely the row entering in the same frame as the pop). |
| I6 | Done (3229/3229) | `96926805` | FloatingCombatText.Spawn overload with a follow transform (the F1 follow path); only PUSH in HitFeedback.ObserveKnockback passes the victim; STUN/SLOW/STUCK world-fixed; freezes if the victim is destroyed. 4 tests in StatusBadgeLayoutTests (I6_*). Capture I6/shove_3_impact: PUSH sits right above the P2 pill at the slid bird, not back at the impact point. |
| I4 | Done (3230/3230) | `ee51461d` | StarSprite: gold fill baked in, 4.5 px palette-Ink rim by signed distance to the star polygon, 1 px soft outer edge; renderer tint white; drop-off stars share the sprite. Scale kept 0.26 (0.30 breaks H5 by ~8 mm). Test I4_StunStarSprite_HasAnInkRimOnEveryRay_AGoldCentre_AndASoftOuterEdge. Capture I4/ (phone): stars outlined and readable on the yellow pile in stun_3_impact (phone/ had bare gold stars that melted into it). |
| I5 | Done (3238/3238) | `5484e36e` | Presentation only: ChickenCargo.Render holds the local thief own steal credit (frame-tagged in CreditStealAndDrain) in HitFeedback via the pure StealGainPopHold; released on the last kernel Arrives (FoodChunkFlight), else 0.35 s fallback, 1.2 s safety cap (FeedbackTuning). Victim -n and rivals view immediate (E4a). 8 tests in StealBeatTests. Capture I5/: no +5 over You at steal_2_cast or steal_3a_grab (+0.47 s); +5 risen by steal_3b_flight (+0.97 s), fading in 3c_arrive. |
| I7 | Done (3243/3243) | `ece7a130` | Both options needed (zero-gravity Sparkle family climbed ~3.4 m): the Shield burst emits at 0.85 m (was 1.0) and each particle's rise is capped at 0.25 m (FxEmit.MaxRise, FeedbackTuning ShellCastBurstHeight/MaxRise); apex 1.10 m vs lowest bar bottom 1.12 m. Counts/sizes/speeds unchanged, shards unchanged. 2 tests in ShellVisualsTests. Capture I7/shield_2_cast: sparkles hug the head, under the pill (lab/ had them in the 5/14 bar; the I7 run starts at cargo 0 so the bar is hidden). |
| I8 | Done (3243/3243) | `4d7e32dd` | FeedbackTuning ShoveSkidLifeSeconds 0.25 -> 0.45, size 0.234-0.312 -> 0.35-0.47, max live 10 kept (Dust family cap 12 bounds back-to-back shoves); ShoveBeatTests re-pinned. Capture I8/shove_3_impact: a cream skid puff now visible behind the sliding dummy (none in lab/); particles.txt shove perChickenPeak 20, scene 32 (cap 64/400). |
| I12 | Done (3245/3245) | `52375b62` | ChickenNameplate.TryGetPillLeftOffset + pure ChickenStatusBadges.PillColumnRowLayout: glyphs centred in a column (widest shown glyph) from the pill left edge, words one gap after; centred RowLayout kept as fallback with no fitted pill; PopClearHeight/y untouched. 2 tests in StatusBadgeLayoutTests. Capture I12/badges_stun_slow (phone): star and snail in one column, STUN 1.5s and SLOW start on one line at the P2 pill left edge (phone/ had a ragged pyramid). |
| I11 | Done (3246/3246) | `167b13cc` | HudLayoutRules.TouchCooldownText -> 4s; TouchControls.uss .cw-hex-cdnum on touch: lower-centre band (bottom 12, height 40), 36 px, existing pip gold; desktop/pad override restores the centred cream 46 px digit. Test TouchCooldownNumber_SitsInTheHexLowerHalf_... + re-pinned I2 test. Note: the caster stun digit shares the label, so on touch it also sits in the lower band (text/colour unchanged). Capture I11/ (phone): hide_4_mid hex 4 shows gold 1s under the ghost, badge 4 alone; stun_3b_mid 6s on the cooling Shove hex. |
| I15 | Done (3247/3247) | `d7ac4dc3` | TouchControls.uss shared .cw-status-glyph--* box 28x28 + 9 px margins -> 46x28, margins 0 (scale-to-fit kept), so the name text does not move. Test StatusGlyphSpriteBox_IsWideEnoughForTheWideStateGlyphs_AndScalesToFit (aspect >= 1.6). Edit-mode UI Toolkit render I15/strip_before.png vs strip_after.png: STUNNED/SPEEDING/HIDDEN glyphs visibly larger, names unchanged. BL-135 closed. |
| I9 | Done (3248/3248) | `25eb383b` | Procedural PIL re-composite of Icon_WingSlam (star top-centre, handle bottom-left), Icon_Shadowstep (bird lower, arc tucked), Icon_MarkKill (pad lower), Icon_Snatch (cob lower) into the r96 circle at (128,140); .meta untouched. Test HexSafeArea_StunJumpHuntSteal_SitInTheSafeCircle_ClearOfTheCornerOverlays: mark corner <= 5 %, outside the safe circle <= 12 %, badge corner <= 18 % (DEVIATION from the brief's 5 %: the ink ring of a centred r96 subject still reaches the 37x37 badge box; reason written in the test). Montage I9/icons_before_after.png. Capture I9/ (phone): stun_2_cast star sits clear between badge and mark on the cooldown hex, hunt_2_cast paw clear of the badge; the Steal cob still grazes the badge 1. BL-136 closed. |
| I10 | Done (3249/3249) | `a8f36cbd` | Glyph_PeckChain.png redrawn (procedural PIL) from Icon_PeckAbilitySO: rooster head, open beak, one seed, 17 px ink ring, palette ink/cream; canvas 256x204 like the H3 wide glyphs (a 256 square fails the 80 % height guard); .meta untouched. Test PeckGlyph_IsThePeckIconBird_WithTheInkRing (IoU 0.963 vs >= 0.85, 2 islands, ring, ink share in the folder range). Sheet I10/peck_glyph_before_after.png. Lab capture I10/ taken but no peck frame shows the chain row (the glyph shows only on a chained peck), so it is verified by the sheet and the test. |
| I14 | Done (3250/3250) | `174ba944` | Glyph_Skull.png (Marked, outside the States folder) re-exported with the cream fill and the 17 px ink ring, sockets/nose/tooth gaps as ink (was a flat white shape, ink share 0.00); .meta untouched. Test SkullGlyph_CarriesTheInkRing_WithAnInkShareInTheGlyphRange (edge ink >= 95 %, share inside the folder range derived at test time); the 9 px open guard now includes Marked. Sheet I14/skull_before_after.png: at 28 px the skull holds on wood and grey next to Hunting/Stunned/Peck (the old one vanished on grey). No lab capture (Hunt never marks in the lab); two-client check stays on the device list. Orchestrator died twice (API timeouts) around I9-I14; I14 verified and committed by the main session. |
| I13 | Done (3250/3250: full run 3249/3250 then the six affected classes 135/135 after the last literal pin) | `c244e14a` | Copy sweep, driven by the main session after the orchestrator died: AbilityBaseSO.Num one decimal (5.2m, 6.5m, 0.4s; the four assets whose Description mirrors the rendered text re-mirrored through the Editor, Headbutt re-serialised to the current layout with its custom accent intact); Jump line 'A quick dash forward, straight over walls.' with the mult/secs template args dropped (UiKeys contract updated); GDD §7.3/§7.4 + four prose lines Egg Shell / Hunt (code Death Mark), dated history untouched; FEEDBACK.md x0.45 / BLOCKED / 1.4s struck + shipped-words paragraph + Streak ownership line (audit-history rows 18-19 kept); spec §5 Slowed/Zoom rows annotated as shipped, §12 E9-E13 rows added; hud.pop.stuck STUCK; test pins re-pinned (0.7s / 7.2m fixture values, 6.5m, 0.05 display tolerance); Stun 1.3 s accepted. Compendium Steal 5.2 m / Jump line republished (version 18). No capture (picker text). |
| E9-E13 | ANSWERED 10 Nov -> batch J | - | Maestro: e9c (note: always draw the player above the others), e10a, e11c, e12a (note: also with an exact timer), e13b (closes BL-137). Recorded in memory, spec §12 rows (commit c244e14a) and the page (version 10, options marked CHOSEN). Batch J runs from the main session one specialist at a time: J4 Egg Shell text, J2 Speeding glyph, J1 local label band above rivals, J3 cracked-egg hex + exact egg timer; E11c is no work. |

- **Batch I closed (10 Nov evening):** 14 of 15 items committed (I3 not reproduced, skipped by its stop condition), suite 3224 -> 3250, head `c244e14a`. Review page republished to the same Artifact (version 10): https://claude.ai/artifact/TVK5XB4qwiyhfcereB4P2k with batch I montages `Captures/feedback-2026-11-10/cmp/batchI_pc.png`, `batchI_phone.png` and the I9/I10/I14/I15 sheets; 19/19 round-4 no-decision findings closed (16 fixed, 1 not reproduced, 2 accepted as notes); grades not re-graded. Compendium version 18 (Steal 5.2 m, Jump line). The orchestrator (code-architect) died twice on API timeouts while waiting on artist sub-agents (I9, I14); I14 and I13 were verified and driven from the main session, so future batches run specialists one at a time from the main session. New small item from I1: a Peck cast mid-walk cuts the Egg Shell run and the WADDLE row shows no countdown (game code per ShieldRules.RunAfterOtherCast; decide whether the row hides or shows the cut time). Still owed: device / two-client checks, audio clips BL-133, Spoiler passive name (D1).

## 🔍 2026-11-10 - Ability feedback re-audit round 4 (`simplify-abilities`, head `38c3ad73`, five lenses, fresh real-time capture after batch H)

- **Result:** Overall **C+ → B- → B → B+** (Controls B+ held, Self-states B → B+, Icons B → B+, Names & labels B → B+). Lens grades: mechanics A- (held), VFX A-, UX B+, names B+, icons B+. **0 regressions; 12/12 batch H items verified** in the 10 Nov frames (H2 only in the stationary shot, H11 only by its tests). 24 new findings, 5 decisions (E9–E13), 2 bugs a child would notice. **All five lenses: ship to the kids' playtest build**, each insisting on one small item first (Hunt hex 0 x3, stun-star ink rim x2). Page republished to the same Artifact (version 9): https://claude.ai/artifact/TVK5XB4qwiyhfcereB4P2k (source `Captures/feedback-2026-11-10/site/`, gitignored).
- **Evidence:** `Captures/feedback-2026-11-10/lab/` (68 frames at timeScale 1 incl. the new `jump_3c_land`, `capture.log` with sample→shot deltas, `particles.txt`), `phone/` (2400x1080), `storm/` and `storm2/` (`particles_storm.txt`: per-chicken 63/64, 6 systems, scene 80 / 71), `cmp/` three-way montages 8 → 9 → 10 Nov (67 lab + 33 phone), `closeups_round4.png`, main-session verification sheets `cmp/_verify_round4.png`, `_verify_storm2C.png`, `_check_phone_stack.png`.
- **Verified new findings, no decision (fix batch I candidates):** Hunt hex prints a bare `0` while held with nobody in reach (`TouchControlsController.cs:1236` CeilToInt(remaining) on a CooldownSeconds refusal with 0 s left; hide the digit at <= 0); a PUSH pop prints level with a live SLOW row (`storm_2C_a`; non-entry pops PUSH/IMMUNE/SAFE take a different stack top than the H1 entry pops; reproduce with a Slow + 0.35 s + Shove lab shot, then share `PopClearHeight`); stun stars have no ink rim and vanish on the yellow pile (`ChickenStateOverlays.StarSprite` hard-edged, 4-5 px ink ring + soft edge); the thief's own +n fires at the cast ~0.35 s before the corn lands (hold it until the last kernel's Arrives; rivals' -n stays immediate per E4a); PUSH stays at the impact point while the shoved bird slides 1.7 m (follow target for the Shove pop only); hex corner overlays sit on the Stun star / Jump beak / Hunt toe (hex safe area + re-centre Stun, Jump, Hunt, Steal; closes BL-136); Shield cast sparkles climb into the cargo bar (cap the drift or emit 0.15 m lower); a cooldown hex shows two identical digits (badge + countdown; add the `s` suffix or the accent tint); Peck has two birds (redraw `Glyph_PeckChain` as the head-and-seed); Shove skid unreadable (life 0.45, size x1.5, or one landing puff); rows centred one by one read as a ragged pyramid (left-align the glyph column); copy: picker decimals `5.16m` / `0.18s` (`AbilityBaseSO.Num` one decimal + Jump line reworded), GDD §7.3/§7.4 and four prose lines still Shield / Death Mark, FEEDBACK.md ×0.45 / BLOCKED / ⚡1.4s drift, spec §5 ZOOM rows, `STUCK!` bang (drop it), Stun description 1.3 s vs the Warrior's 1.69 s (accept); Streak family near its 17 cap (note only); lab: the storm's cd clear zeroes the active slot timer so the WADDLE row loses its countdown (tooling).
- **Decisions open (page):** E9 two badge stacks at contact range (rec. nudge the rival stack sideways, local never moves), E10 one shape for FAST (rec. Speeding glyph = small bolt + two dashes), E11 rival rows at the top edge (rec. fold the rows under the pill in the top 12 %), E12 telling the egg it can hatch (rec. hex glyph swaps to the cracked egg during EggSeconds), E13 Egg Shell picker text under the cap (rec. 'Waddle for 1s, then sit in an egg for 2s: no stun, slow, shove, theft or pounce. Press again to hatch.' 102 chars; closes BL-137).
- **Downgraded / settled:** the first storm run's drawCallsMax 470 (batches 420, setPass 300) was a run-start spike with the Editor still in Play mode from the previous pass (`open_scene.py` threw); the clean `storm2/` re-run peaks at 127 / 103 / 69 with the same particle peak, under the 9 Nov 134, so no perf finding. The hex-overlay geometry is the reviewer's USS read (overlap seen on the cooldown hex); Peck, FAST-shape and egg-hatch items are reviewer judgement. Skull glyph ink share measured 0.00 (device item, two-client Hunt).
- **Still owed:** device / two-client checks (local victim strip for Stun/Slow, Hunt paw + red X, remote hidden bird, Mobile storm census), audio clips BL-133, BL-135 strip glyph box, Spoiler passive name (D1 rules move names only; menus out of scope).

## 🛠 2026-11-09 - Feedback fix batch H (round 3 + E6–E8)

| Item | Status | Commit | Notes |
|---|---|---|---|
| H8 | Done (3202/3202) | `cfa547e0` | Lab/tooling only. Dummy refill via ChickenCargo.SetCargoWithoutPop (authority-only, local one-shot SilentCargoWrite marker; no +n over the robbed victim). capture_feedback_lab.py waits one rendered frame between sample and shot and logs sample->shot frames/time and +t after release; new jump_3c_land (lands at +0.47 s real because of bridge latency; landing ring visible). Tests SilentCargoWriteTests (5). Capture H8/. |
| H1 | Done (3204/3204) | `c2e88959` | Entry pops clear the rows ON SCREEN: `ChickenStatusBadges.PopClearHeight` (dot(fromPivot, billboardUp) / up.y; the pill and rows extend along the billboard while a pop offset is world-vertical, so matching world Y left a two-row entry pop ~0.29 m low), `FloatingTextStackClearance` 0.10 -> 0.20; single-row pops move up ~18 px on the phone (the brief asked to keep them, neither brief option could). `MarkerPlacement` still uses the world-Y `CurrentStackTopLocalY` (flagged). Tests: ScreenLevelHeight, clearance covers a word half-height on screen. Capture `H1/badges_stun_slow` (phone): STUN word clear above the STUN 1.5s row with the Slow row live. Finished by the main session after the sub-agent hit the weekly limit mid-edit |
| H10 | Done (3206/3206) | `d316408e` | E6a: `ChickenStatusBadges.Compose(Badge.Slow)` returns the word SLOW (`HudStatusSlow`, no number); new palette `SlowTextColor` (0.15, 0.55, 0.95) via `FeedbackTuning.CanonicalSlowTextColor` for the row text and the SLOW pop; the ring keeps `SlowColor`. Tests `StatusBadgeSpriteTests.E6a_*` (2). Capture `H10/` (phone): slow_4_after shows snail + SLOW in the darker blue over P2; badges_stun_slow shows the STUN 1.5s row touching the SLOW row now that Slow carries a word (row spacing handled in H7) |
| H11 | Done (3208/3208) | `0f8b5720` | E7a: `HudFeedbackStyle.CollectStatusRows` takes a `snared` flag; `TouchControlsController.RefreshControlConsequences` passes `ChickenStatusBadges.ShowSlowRow(ControlFlags)`, so the local strip draws a Slow row only for ability slows; pile/bump drag keep the joystick tint alone (untouched). Tests `HudFeedbackStyleTests.PileDrag_TintsTheStick_ButDrawsNoStripRow`, `AuraSlow_TintsTheStick_AndDrawsTheStripRow` (in HudFeedbackStyleTests, not beside the E5 tests in StatusBadgeLayoutTests). Capture `H11/peck_0_parked` (PC): SELF ctrl=Slowed at the pile, no SLOW row anywhere. The tint test asserts `JoystickClass(Slowed)` only |
| H7 | Done (3209/3209) | `ce43845c` | Palette `HideTextColor` (0.75, 0.65, 1.00) via `FeedbackTuning.CanonicalHideTextColor` for the HIDDEN row and the POOF! pop (new `ControlStateVFX.SelfPop(key, Color, badge)` overload); the Hide accent keeps rings. `StatusBadgeGlyphSize` 0.30 -> 0.36, `StatusBadgeRowSpacing` 0.26 -> 0.38 (pitch >= glyph: with H10's SLOW word the STUN 1.5s row overprinted it), `StatusBadgeStackPillGap` 0.16 -> 0.19 (half the new glyph plus a hair; `FirstRowClearsTheTallestNameplatePill` went red at 0.16). Test `H7_HideTextColour_IsLighterThanTheHideAccentAndShipped`; `GlyphIsAtLeastTheAskedPhoneSize` now asserts spacing >= glyph. Capture `H7/` (phone, hide/shield/stun/slow): badges_stun_slow STUN pop, STUN 1.5s and SLOW rows separate; hide_3_hidden HIDDEN in light purple readable on the grass; shield_5_egg EGG 0.8s row clear of the pill. State glyphs still small inside their slot (H3) |
| H2 | Done (3210/3210) | `db58ca6f` | `ChickenShellVisuals.EmitOpenBurst`: 5 feathers from the seam disc as before, 5 (`ShellCapFeatherCount`) from the cap top (seam + `ShellCapFeatherOffset` 0.4) with gravity 0.6 and a per-class lift solved by `CapFeatherLift` for apex = head + `ShellCapFeatherClearance` 0.5 (Warrior 11.9 m/s). Deviation: the brief's lift 2.0 rises only ~0.2 m because the Feather family's drag clamp (0.6 m/s, dampen 0.35, now named constants in `ChickenVFX`) eats launch speed; the pure `ChickenVFX.FeatherRise` models it (fit 0.07 m per m/s, measured 0.075). Same system, counts and caps. Play-mode probe (Warrior): head top 1.54 m (baked mesh), cap feathers peak 2.13 m (+0.59). Test `TheHatchFeathers_SplitSeamAndCapTop_AndTheCapHalfClearsTheHeadForEveryClass` (apex head+0.4..0.6, all four classes; only the Warrior measured live). Capture `H2/`: the lab's shield_6_eggend/6b_hatch still show nothing above the bird because the lab holds the stick through the Shield and the world-space debris is left behind; `H2/shield_6c_hatch_stationary.png` (bird still, +0.28 s) shows feathers and a yolk puff above the comb |
| H12 | Done (3212/3212) | `688dfb8b` | E8a: pure `ChickenVFX.CastBurstColorFor` (Shield -> palette `CreamColor`, others their accent) and `CastShardCount` (Shield 2 = `FeedbackTuning.ShellCastShardCount`, clipped to the Shard family room so max 3 holds even if a hatch lands on a cast frame); the cast emits two ink-rimmed Shard pieces at the chest. No palette field added: `CreamColor` (0.996, 0.961, 0.878) is the hatch cream. Note: the shipped Egg Shell accent is already cream since D3a (`FeedbackPaletteTests` pins it), so the spec E8 row's "brown ring/hex" does not match the asset; no accent changed. Tests `CastBurstColour_ShieldIsShellCream_EveryOtherAbilityKeepsItsAccent`, `ShieldCast_ThrowsTwoShards_NeverBeyondTheShardFamilyMax`. Capture `H12/shield_2_cast`: cream sparkle burst over the head with a shard piece at the comb; `H12_storm/`: per-chicken peak 63/64, 6 systems, scene 74, draw calls max 124 |
| H5 | Done (3217/3217) | `a43ceb4c` | `ChickenStateOverlays.StunStarHeightFor(classScale, barY)` = min(`StunStarBeakHeight` 1.20 x class scale, cargo bar - `StunStarBarClearance`), orbit leaned `StunStarTiltDegrees` 15 toward the camera (world-space, yaw-independent); `StunBonkHeightFor` scales the bonk the same way; `ChickenWorldBars.BarBaseHeight` exposes the authored bar offset; `ChickenController.ApplyOverlayHeadLift` passes the model scale (presentation call only). Deviations: clearance 0.27 not 0.20 (0.20 left the star top 0.07 m inside the bar: star half 0.13 + tilt 0.088 + bar half 0.04); the scaled class is Speedy (ModelScale y 1.3), not Fatty; the existing pill test's head-framing bound relaxed 0.9 -> 0.85 + lift (stars now 0.89 root-local for scale-1 classes). Tests `H5_StunStarTopStaysUnderTheCargoBar_ForEveryClassScale` (gap 0.012 m every class), `H5_StarHeightRule_*`. Capture `H5/stun_3b_mid`: stars orbit between the comb and the cargo bar with a clear gap (lab/ had a star on the bar). Speedy bonk now 1.95 m, not seen in the lab |
| H6 | Done (3219/3219) | `b7942e26` | `Fx_SpeedLine.png` (128x32, length along X): alpha multiplied by a smoothstep ramp over the first and last 26 columns (20 %): end columns 23.9 -> 1.9, 71.9 -> 33.9 at 10 %; body, RGB and the ink rows on the long sides unchanged; .meta untouched; `lengthScale`, `StreakMaxParticles` 17 and the recycle untouched. Tests `AbilityIconArtTests.SpeedLine_ShortEndsRampToZero_SoNeighbouringStreaksMerge`, `SpeedLine_CentreKeepsItsInkEdgeOnTheLongSides`. Capture `H6/speed_3_impact`: the train reads as one tapering band with softer joints than lab/; some ink stepping between streaks remains |
| H3 | Done (3221/3221) | `aa171ebf` | The brief's "taller axis to 208 on 256x256" was a no-op (the four glyphs are wider than tall, width already 208), so the orchestrator chose option A: keep the 208 px content width, crop the canvas height to content + 12 px (Hidden 256x158, Speeding 256x176, Slowed 256x179, Stunned 256x188; content/canvas 0.85-0.87, was 0.51-0.61); `Glyph_Stunned` redrawn procedurally as one star with two overlapping satellites (126/59 px, the 150:70 ratio; 150/70 would overflow 208 with the 17 px ring). Code: `ChickenStatusBadges.GlyphWidthFor(sprite)` (row width follows the sprite aspect), `ChickenNameplate` pill snail width from its aspect. .meta files unchanged. Tests `StateGlyphArtTests.EveryStateGlyph_FillsAtLeast80PercentOfItsCanvasHeight` (the brief's >= 190 px is impossible for wide art on 256), `StatusBadgeLayoutTests.WideGlyphSprite_RowWidthFollowsItsAspect_AndTheTextStartsAfterIt`. Capture `H3/` (phone): stars glyph ~40 px tall in badges_stun_slow, eye and arrows visibly larger in hide_3_hidden / speed_3_impact. Open: the HUD strip's 28x28 USS box is width-limited, so the wide glyphs there stay ~15-17 px tall (needs a wider box, not done) |
| H4 | Done (3224/3224) | `5b880b88` | Procedural PIL redraws (Flux returned whole chickens for Steal), 256x256, cream/ink, 17 px ring, .meta unchanged: `Icon_SnatchAbilitySO` three fat toes gripping one oversized cob in its husk, 12 px kernel lines, claw 67 % of the box; `Icon_ShadowstepAbilitySO` bird 61 % of the height at the apex, 12 px arc thinner than the 17 px outline; `Glyph_ShieldWalk` tilted egg with two feet (EGG glyph untouched). Tests `StealIcon_FillsTheBox_AndItsInteriorLinesAreAtLeast11px`, `JumpIcon_BirdIsAtLeast55PercentOfTheHeight_AndTheArcIsThinnerThanItsOutline`, `WaddleGlyph_IsAnEggWithTwoFeet_NotTheEggGlyph` (+ IconStrokeMetrics helpers). Capture `H4/` (phone, steal/jump/shield): loadout B Jump hex reads as a bird over an arch, WADDLE hex and the WADDLE 0.4s row show the egg on feet; loadout A Steal hex reads as a cob held by a foot but is busy at hex size (key badge and pip overlap the cob top), the weakest of the three |
| H9 | Done, partial (3224/3224) | `06a59a57` | GDD §7.2 row -> `**Hunt** (code Death Mark) | HUNT | ... The hunt (§6.4): mark a rival far from home, stun them within 6.2 m, press again to pounce.`; Stun row "qualify a Hunt pounce"; `mark.clock.arming` -> `LIVE IN {secs}s` (matches `LIVE {secs}s`; MatchHudController passes a bare int), `MarkFeedbackTests` re-pinned. Not applied: the new Egg Shell description substitutes to 113 chars (> the 110 cap in AbilityDescriptionTests), so the current text (109) stays. Spoiler rename untouched (D1). Copy only, no capture |

- **Batch H closed 2026-11-10 (main session).** All twelve items committed (`cfa547e0` … `06a59a57`, STATE rows `b4b728df`), suite 3197 → 3224 green, compile checked before every run, no push, no merge. The main session re-read every hash off `git log`, built `Captures/feedback-2026-11-09/cmp/batchH_pc.png` and `batchH_phone.png` (batch H frames beside the 9 Nov lab/phone frames) and checked them: pops clear both rows (H7), SLOW word in the darker blue (H10), HIDDEN light purple (H7), stars under the cargo bar (H5), one streak band (H6), stun cluster glyph ~40 px (H3), Jump bird over an arch and WADDLE egg on feet (H4), hatch feathers above the comb when the bird stands still (H2). Weakest evidence: H2 (only the stationary extra shot shows the lift; the lab walks out from under the world-space debris), H11 (the frame ran without the touch HUD, so the strip rule is test-verified only; stays on the device list), H6 (some ink stepping remains). Review page republished to the same Artifact (version 8): https://claude.ai/artifact/TVK5XB4qwiyhfcereB4P2k (13 of 14 round-3 findings marked delivered, batch row H, batch H montages; grades unchanged until a fourth lens pass). Leftovers filed: BL-135 (HUD strip 28x28 glyph box clips the wide state glyphs), BL-136 (Steal icon busy at hex size), BL-137 (Egg Shell description 113 > 110). Compendium: `docs/site/mechanics.html` already says Hunt/HUNT; only the clock-pill prose changed to `LIVE IN 3s, 2s, 1s` (one unit, H9). Spec E8 row says the ring/hex keep brown while the shipped Egg Shell accent has been cream since D3a (asset wins; no accent changed). ComfyUI (port 8188), started by the artist agent for the H4 Flux trial, was stopped.

## 🔍 2026-11-09 - Ability feedback re-audit round 3 (`simplify-abilities`, head `c0bf57db`, five lenses, real-time capture)

- **Result:** Overall **C+ → B- → B** (Controls B+ → B+ → B+, Self-states D → B- → B, Icons C → B → B, Names & labels C+ → B- → B). Lens grades: mechanics A-, VFX B+, UX B, names B, icons B. 0 regressions, 1 partial (hatch debris), 14 new findings, decisions E6–E8 open. **All five lenses: ship to the kids' playtest build**, each insisting on one small item first (pop clearance x3, glyph refit, hatch lift). Page republished to the same Artifact (version 7, version 8 after batch H): https://claude.ai/artifact/TVK5XB4qwiyhfcereB4P2k (source `Captures/feedback-2026-11-09/site/`, gitignored).
- **Evidence:** `Captures/feedback-2026-11-09/lab/` (68 frames at timeScale 1, `capture.log`, `particles.txt`), `phone/` (2400x1080), `storm/particles_storm.txt` (per-chicken 63/64, 6 systems, scene 73, draw calls 134 PC), `cmp/` three-way montages 6 → 8 → 9 Nov, `closeups_round3.png`.
- **Verified new findings (fix batch H candidates, no decision):** entry pop overprints the top badge row when a second row is live (`FloatingTextStackClearance` 0.10 vs a ~0.30 m word pop; every lens) → 0.25 or LowerCenter anchor; hatch debris at the feet at real time (gravity baked to constant velocity; split five feathers from the cap top with lift 2.0 / gravity 0.6); four state glyphs at half their slot (`ChickenStatusBadges` scales by the 256 canvas; refit Stunned/Hidden/Speeding/Slowed PNGs to 208 px content); Steal claw / Jump bird height / WADDLE-vs-EGG glyph polish; stun stars brush the Fatty's cargo bar (orbit ignores model class scale); streak train reads as blocks (alpha-ramp the line ends); HIDDEN text contrast + glyph 0.30 → 0.36; lab artefacts: the dummy refill pops +5 over the robbed victim, `_2_cast` frames are one frame stale, no landing frame at 0.35 s; copy: GDD §7 table still Death Mark/EXEC, mark clock units, Egg Shell description wording (Spoiler passive rename deferred under D1).
- **Decisions open (page):** E6 Slow row gets the word SLOW (rec.), E7 HUD strip Slow row on the Snared bit only (rec.), E8 Shield cast burst in cream (rec.).
- **Downgraded:** the main session's 8 Nov claim that the hatch burst flies around and above the bird (true only at 0.3x); F9 landing shockwave unverifiable at real time until the capture gains a +0.35 s frame.
- **Device / two-client still owed:** local victim strip for Stun/Slow, Hunt mark live, remote hidden bird, Mobile storm census.

## 🛠 2026-11-08 - Feedback decision batch G (E1–E4)

`simplify-abilities`, Maestro's answers E1a-E4a (spec section 12), not merged, not pushed.

| Item | Status | Commit | Notes |
|---|---|---|---|
| G2 badge row owns the number (E2a) | done | `3b1eafd7` | `ChickenStatusBadges.Compose`: Stun row `STUN 1.5s` (`HudStatusStun`), Root row glyph + `STUCK 1.2s` (`HudStatusStuck`); `HitFeedback.SpawnControlText` word only, `SpawnSlowText` bare SLOW on every peer (percent branch + carried-forward remark replaced by the E2 rationale); caster hex digit unchanged; FEEDBACK.md lines 162/442/529. Tests: `SelfPopCatalogTests.E2_*` (no digit/% in any `HudPop*` word, source guard), `StatusBadgeSpriteTests.E2_*Row*`. Capture `G2/` (phone): stun_3_impact row `STUN 1.2s`, pop `STUN`; slow_3_impact pop `SLOW`. Suite 3183/3183 |
| G3 one glyph per state (E3a) | done | `2bd67333` | `ChickenNameplate.ShowsPillSnail(flags, slowRowShown)`: pill snail only on the replicated `ControlVfx.Snared` bit and only while `ChickenStatusBadges.IsRowVisible(Badge.Slow)` is false (live re-collect, no frame lag; false when the stack is hidden or the row is cut by `StatusBadgeMaxRows`); `SlowMultiplier`/`IsPileSlow` no longer read; unused `_cargo` removed. Tests `StatusBadgeLayoutTests.PillSnail_*`, `IsRowShown_*`. Capture `G3/` (phone): slow_3_impact one snail (the row), P2 pill bare; peck_0_parked no pill snail (the Slow badge row still shows for pile drag, unchanged by E3). Suite 3187/3187 |
| G1 per-class egg tuck (E1a) | done (residual) | `d6bef258` | `FeedbackTuning.ShellBodyTuckFor` / `ShellBodySinkFor` / `ShellBodySqueezeZFor`: Warrior tuck 0.70, sink 0.06 m, front-back squeeze 0.76 (others unchanged, 1.0); `ChickenAnimator.ExtraYOffset` + `ExtraZScale` in the single position/scale writes, eased with the shell tuck01. Measured (edit-mode triangle-cut egg profile, Idle + Shield cast poses): body centred within 0.015 m, sides fit by 0.04 m, back inside at 0.76; the head/beak above the seam is the accepted E1a peek. `ShellVisualsTests`: per-class back/side fit (Warrior asserted, others measured and logged: Speedy +0.17, Fatty +0.23, Assassin +0.64 back overshoot, not asserted, not ruled), squeeze range 0.76-0.85, ExtraZScale compose/reset. Captures `G1/` (lab) and `G1_phone/`: comb hidden, wing in; a 3-5 px feather tip still shows at the seam on the right in shield_5_egg / 5b_egg_jitter (0.80 showed more; 0.76 is the ruled floor). Residual accepted by the main session; a wider egg (E1b) remains the only full fix. Stale "SLOW 45%" decoy comment in HitFeedback fixed in the same commit |
| G4 rivals and a robbery (E4a) | done (no change) | - | No code change; rivals keep the bare -n (spec section 12 E4) |
| HUD duplicate guard (BL-134) | done | `a039e65c` | Found during the G1 captures: a duplicate TouchControlsController (Awake early-return) threw a NullReferenceException every frame (369k lines in Editor-prev.log, pre-existing, not a batch regression); TryBind and Update now return when Instance != this |
| G5 Slow row ability-only (E5a) | done | `f3bdc102` | Maestro answered E5a: `ChickenStatusBadges.ShowSlowRow` reads the replicated Snared bit, so pile and bump drag draw no Slow row (and no pill snail) on any peer; two rules tests. Capture `G5/` (phone, slow + peck): snail row on an aura slow, nothing over the bird parked at the pile. Suite 3197/3197 (the first run passed on stale assemblies after a CS0116 in the test file; runner now refuses on scriptCompilationFailed) |

## 🛠 2026-11-08 - Feedback fix batch F (`simplify-abilities`, verified no-decision fixes from the 8 Nov re-audit, E1-E4 untouched, not merged, not pushed)

| Item | Status | Commit | Notes |
|---|---|---|---|
| F10 tooling | done | `6eb39482` | capture_feedback_lab.py shoots at timeScale 1 (`--slowmo` = 0.3); `tools/ui_capture/run_suite_api.py` (TestRunnerApi, result in gitignored `.cache/`, optional group regex); `run_editmode_tests.py` filter now an RQL query (broad substrings that hit parameterised fixtures still error). BL-132 closed. Suite 3147/3147 |
| F1 pops follow + clear the row | done | `aa89a69e` | Self-pops keep their spawn offset from the owner's transform each LateUpdate (freeze if the bird is destroyed; pooled slots drop the follow target); victim/rival pops stay world-fixed. Entry pops (FAST/POOF/WADDLE/EGG self, STUN/STUCK/SLOW victim) spawn at `ChickenController.PopAnchorEntering(Badge)` = top of the stack including the row added that frame (`ChickenStatusBadges.RowsWithEntry`). Capture `F1/`: speed_3_impact FAST! over the sprinting bird above the FAST row (was ~5 m behind), shield_3_walk WADDLE over the bird above its row. POOF!/EGG!/HATCH! already faded at timeScale 1 in their frames (0.9 s life). +6 tests. Suite 3153/3153 |
| F2 egg body | done | `c03dd6bc` | `PushBlock` after `EnterWalk` and `GoOff` (crack 0, stripe alpha 1); hatch shards/feathers/yolk from a seam disc r 0.45 x egg scale, lift 0.8, 0.3 g (`ChickenVFX.FxEmit.Lift`, `FeedbackTuning.ShellBurst*`); cracks `1 - smoothstep(_Crack - fwidth, _Crack, mask)`. Stripes: the FBX v already equals the closed egg's height (cup 0-0.70, cap 0.59-1, zigzag seam), so the 0.70 band sat on the seam; upper centre moved to 0.77 (material + shader default), no FBX re-export. Captures `F2/` shield_5_egg two bands, shield_6b_hatch debris around and above the bird; `F2_storm/` storm_1B_a re-cast walk shows a clean cup. Peaks shield 19 / storm 63 per chicken, 6 systems. Suite 3157/3157 |
| F3 stars + sorting band | done | `2834dcd8` | Stars at `FeedbackTuning.StunStarBeakHeight` 1.20 / lossyScale.y, radius 0.34, order 8 (was 1.62, 120); `StunBonkHeight` / lossyScale.y (both no-ops today: root scale 1, class scale on the model). Orders: stars 8 < rival pill 10 < text 11 < dot/badges 12 < local You pill 13 / text 14 / glyph 15 (above the band so no rival draws over it) < bars 100/101 < popups 210. Badge rows rewrite when the quantised tenth changes (`RowNeedsWrite`, int compare, no alloc), 5 Hz gate removed. Orphan `_starHeight`/`_starOrbitRadius` keys left in Chicken.prefab (harmless). Capture `F3/` stun_3_impact: row 1.3s = hex 1.3 (was 1.7s), stars under the P2 pill; the STUN 1.7s pop is E2, untouched. +7 tests. Suite 3164/3164 |
| F4 contrast + streak cap | done (jump rim open) | `ae046c28` | `SpeedBodyCueRules.StreakAction` Emit/Recycle/Skip: at the 17 cap the oldest streak is respawned in place (cached GetParticles buffer); streak alpha 0.9, `Fx_SpeedLine.png` ink edge 2 -> 5 px (meta untouched); jump arc dots 0.20; shove skid x1.3, alpha 0.45; slow feather-fall 0.30-0.40, alpha 0.95 (caster foot puffs keep 0.18-0.26 via new `SlowAuraPuffSize*`). **Open:** jump dot ink rim not done (dots use `Fx_Sparkle`, shared with menu USS; an ink sprite for the chicken Sparkle family would rim every in-world sparkle); arc shows 3 of 5 dots (Sparkle cap 20, pre-existing); shove skid not caught by the lab (values test-pinned only). Captures `F4/` speed_3_impact streaks ride behind the bird, inked, readable on green (were left at the sprint start); jump_3_impact larger dots; slow_3-5 bigger brighter feathers. Peaks speed 40 / jump 34 / slow 24 / shove 20; `F4_storm/` per chicken 63, 6 systems, scene 81. Suite 3168/3168 |
| F6 pop size | done (0.058, not 0.048) | `f90b19d7` | `FloatingCombatText.WordCharacterSize` for every catalog word pop (STUN, PUSH, SLOW, ROB, WADDLE, EGG!, HATCH!, POOF!, FAST!, HOP!, HUNT!, IMMUNE, SAFE, STUCK, own ROB/+n), set on every pooled spawn; `SpawnCargoDelta` (rivals' bare ±n) keeps `PopupCharacterSize` 0.032. **Deviation:** the brief's 0.048 measured 25 px for STUN at 2400x1080, under the 30 px acceptance, so the word size is 0.058 (STUN 30 px, rows 353-382 in `F6/stun_3_impact`, phone). Test `SelfPopCatalogTests.PopSize_CatalogWordsLargerThanBareCargoNumbers`. Suite 3169/3169 |
| F8 caster stun digit | done (tests only) | `b7c54dbd` | Premise already met: `TouchControlsController.UpdateCasterStunCountdown` has passed `AbilityBaseSO.ResolveOutgoingControlSeconds(stun.StunDuration, _localChicken)` (the RPC value) to `CasterStunCountdownRules.TryGetSeconds` since A4 `465f74bd`; slack window and ceiling use the same value. No production change. `CasterStunCountdownTests` +2 with the shipped Relentless multiplier (via `AbilityRegistrySO.Passives`) and a source guard against the bare base stun (the sub-agent's first fixture was physically impossible and is corrected). No capture. Suite 3171/3171 |
| F9 Jump dead paths | done (animator left unkeyed) | `f105389c` | Shockwave ring keyed to the replicated Jump slot Land edge (`JumpBeatRules.SlotLandingShockwave`, same edge as HOP!, all peers, first observation seeds, no settle delay); the old JumpEventId path (`EventShockwave`) kept for tiers that bump it, deduped both ways; both paths now skip a faded/hidden bird; Reduced Motion still suppresses it. `ChickenAnimator.ObserveJumpTravel` NOT re-keyed: it pins the model to last frame and eases forward, which only suits a teleport; on the continuous dash it would yank the model back (stutter). +5 `JumpBeatTests` (one ring per shipped Shadowstep dash at 30/60/120 Hz, no double with the event path, RM/hidden, back-to-back). Captures `F9/` (timeScale 1, ring barely caught) and `F9_slowmo/jump_3c_landing`: pale ring outside the identity ring at the landing (none in final/lab). Bystander view only via tests. Suite 3176/3176 |
| F7 copy | done | `1249b851` | `ability.turtlemode.desc` ...no stun, slow, shove, theft or pounce. Press again to hatch. (109 chars rendered); `ability.markkill.desc` Hunt a rival far from home. Stun them within {r}m, then press again to pounce and take all they carry. (102); asset `Description` fields + ctor defaults + the StealProofTests literal pin match. GDD 5.3 Spoiler row Death Mark -> Hunt (names only). Ability Lab panel Class line prints `class.<x>.short` (it printed the enum, not a kit DisplayName). `FixedKit` validation strings say Hunt, `FixedKitTests` pin updated; BL-131 closed. Compendium untouched (names already renamed there). Suite 3176/3176 |
| F5 icons | done (Stunned stars small) | `716f8f1e` | 17 PNGs rewritten in place (.meta/importer untouched): silhouette rebuilt from the cream body + uniform 17 px ink ring (plain 11 px dilation kept the Flux drop-shadow lumps), ink #2A1A0C / cream #FEF5E0 sampled from the kept set, interior lines >= ~9.5 px, refit to 216 px (icons) / 208 px (glyphs). Geometric redraws: Jump (bird tilted up-right, tucked leg, one solid arc, no dashes), Stun (45 deg rectangular mallet, banded, star touching), Speeding (3 dashes + chevron), Hidden (almond lid with one thick arc, no lashes), ShieldWalk (38 px ink ring); also redrawn because the pass erased their detail: Hunt/Hunting paw, Slow/Slowed snail, KnockedBack, PeckChain jaw. Tests: `IconStrokeMetrics` 9 px disc open keeps >= 90 % ink on all 37 icons and the state glyphs; Jump has < 3 speed dashes (old 6, new 1). Captures `F5/` (phone: loadout A hexes, badges_stun_slow snail) and `F5_pc/02_rest_loadoutB` (Jump hex = bird over arc, distinct from the bolt). **Open:** Glyph_Stunned is still three small stars spread over 208 px, tiny on the badge row (layout is a design call). Contact sheet in the session scratchpad `f5/contact_sheet.png`. Suite 3179/3179 |

## 🔍 2026-11-08 - Ability feedback final re-audit (`simplify-abilities`, head `35598049`, five lenses, not merged, not pushed)

- **Result:** Overall **C+ → B-** (Controls B+ → B+, Self-states D → B-, Icons C → B, Names & labels C+ → B-). Lens grades: mechanics B+, VFX B, UX B-, names B-, icons B-. All 15 defects from the 6 Nov audit delivered (Jump icon only partly), 0 regressions, 21 new findings, 4 open decisions E1-E4. Page republished to the same Artifact: https://claude.ai/artifact/TVK5XB4qwiyhfcereB4P2k (source `Captures/feedback-2026-11-07/final/site/`, gitignored).
- **Evidence:** `Captures/feedback-2026-11-07/final/lab/` (68 frames, `capture.log`, `particles.txt`), `final/phone/` (2400x1080 badges), `final/storm/particles_storm.txt` (per-chicken peak 63/64, 6 systems, scene 78, draw calls 129 PC / 117 Mobile in the 2-bird lab), `final/cmp/` before/after montages. Re-audit 1 (planned after batch C) was replaced by the main session's own check of the C captures, which found the badge-under-pill defect (-> D0-D0c); this is the single full re-audit.
- **Verified bugs (next fix batch F, no decision needed):** self-pops are world-fixed so a moving bird leaves them behind (WADDLE sinks under the You pill, FAST!/HOP! stay at the cast point; `FloatingCombatText` origin fixed at spawn); re-cast Egg Shell walks in a fully cracked cup (`ChickenShellVisuals.EnterWalk` resets `_crack` without pushing the MPB); stun stars orbit across and sort above the nameplate (`_starHeight` 1.62 root-local, order 120); state-entry pops spawn on the pill / own new row; Speed streaks hit the 17 cap and die mid-sprint, cream on cream; Jump icon is a running bird (collides with the Speed bolt); redrawn icons/glyphs have half the outline of the kept set and the Stunned/ShieldWalk/Hidden glyphs collapse at badge size; pop text ~21 px on a phone; only one identity stripe on the egg (FBX v-mapping vs shader centres) and aliased cracks; hatch burst below the bird; picker descriptions still say "kill", GDD 5.3 still Death Mark; caster stun digit ignores outgoing passives; landing shockwave still dead on the shipped Jump; **lab script shoots ability frames at timeScale 0.3 by default** (durations in frames are 3.3x real).
- **Batch F (same day, see the entry above):** 14 of the 15 fixable findings delivered; the review page was republished with those findings marked delivered (grades unchanged until the next lens pass).
- **Decisions open (page):** E1 egg fit for the Warrior (rec. per-class tuck 0.70 + 0.06 m sink), E2 badge row owns the countdown and pops are words only (rec.), E3 one snail per slowed bird and none for pile drag (rec.), E4 rivals keep the bare -n at a robbed victim (rec.).
- **Device / multi-client owed:** remote view of a hidden bird, Hunt mark + red X, stun/slow on the local bird (HUD strip rows), Peck on a laggy peer, Android atlas + draw calls, 4-bird storm.
- **Downgraded:** mechanics lens's "stale WADDLE badge row" (it is the world-fixed pop); brief's "timeScale 1" claim (false, see above).
- Compendium (docs/site, Egg Shell / Hunt renames from B2/B3) republished 2026-11-08 to its Artifact (version 16).
- Backlog: BL-130 SetPage null guard, BL-131 FixedKit Death Mark strings, BL-132 test runner filter + TestRunnerApi path, BL-133 author the six SFX clips.

## 🛠 2026-11-07 - Feedback implementation (`simplify-abilities`, batches A-E of the plan on backlog item BL-138, not merged, not pushed)

| Item | Status | Commit | Notes |
|---|---|---|---|
| A1 hidden bird | done | `37729428` | `HiddenVisibilityRules.AlphaFor` over `IsFadedOpacity` gates buff ring, identity ring, cargo bar, nameplate, badges, ChickenVFX, HitFeedback flash/sparks/motion lines on remote peers; local bird floor 0.45 (`FeedbackTuning.LocalHiddenOpacityFloor`). Not gated yet: floating text at a hidden victim, removal feathers. Suite 2882/2882 |
| A2 slow-immune preview | done | `145c8a36` | `AbilityBaseSO.IsEffectNullified` asks `IsSlowImmune` for slow-only effects (`TargetEffectIsOnlySlow`, derived from area effect / emitted control); preview + IMMUNE pop only, `WouldAffect` unchanged. Placed slow zones also grey a walker while the window is open. Suite 2885/2885 |
| A3 thief shake | done | `e997c5e4` | `CasterStealShakeMagnitude` 0.18 -> 0.08, duration 0.22 -> 0.15 s (below the victim 0.12 / 0.25 s, above the plain cast 0.06); `StealShakeTierTests` pins the tiers. Suite 2887/2887 |
| A4 caster stun countdown | done | `465f74bd` | Stun hex centre shows the largest victim `StunRemaining` (one decimal, invariant, stun yellow) on the touch arc and the desktop / pad strip (same `TouchControlsController.RefreshCenterMark`, digit decided before the layout split; cooldown clip + ring keep drawing; a self-stun cross keeps the centre). Pure `Input/CasterStunCountdownRules`; "his victims" approximated (no stun source is replicated): last cast WingSlam with hits > 0, within its resolved stun length + `FeedbackTuning.CasterStunCountdownSlackSeconds` 0.35, rival remaining <= what the cast can still have. No networked fields / RPCs. `CasterStunCountdownTests` (8). Suite 2895/2895. Capture `stun_3_impact` not taken |
| B1 FeedbackPaletteSO | done | `9d6838ee` | New `FeedbackPaletteSO` + `FeedbackPalette.Current` (built-in defaults = pre-palette colours), `Data/FeedbackPalette.asset` bound by `ProjectInstaller` on `ProjectContext.prefab`; `FeedbackTuning` state colours are palette properties; `AbilityBaseSO.AccentKey` + `CustomAccentColor` (FormerlySerializedAs), ten active assets keyed. Plan values retuned for ΔE00 >= 12 (accepted by the coordinator, to be judged on captures after batch C): Peck (0.92, 0.66, 0.2), Speed (1, 0.93, 0.65), Hide (0.6, 0.57, 0.78), Egg Shell = Cream (0.996, 0.961, 0.878). ΔE test scope: accents vs accents, state colours and players; pre-existing state pair Knock white vs Cream 9.20 noted, not fixed. Asset YAML tidied by Unity on save (stale keys dropped), no gameplay value changed. Suite 2904/2904 |
| B2 Egg Shell words | done | `64c8937d` | `TurtleMode.asset` DisplayName Egg Shell / ShortLabel EGG (ctor defaults too); retired `EggShell.asset` DisplayName "Egg Shell (old)" and ShortLabel EGG -> OLD (the distinct-label guard counts retired assets). `ability.turtlemode.desc` (key and {walk}/{egg} args kept) and the asset `Description`: "Waddle {walk}s - slows bounce off. Then be an egg {egg}s: no stun, slow, shove, theft or kill. Press again to hatch." (the requested wording rendered 125 chars, over the 110-char picker cap, so "for" x2, "you", "early" were dropped). GDD 5.3 kit table + 7.2 and `docs/site/mechanics.html` renamed Shield -> Egg Shell (names only). Tests: name pins updated in SimplifiedAbilities/TurtleModeMerge/StealProof, new `TurtleModeMergeTests.TheLiveMove_IsNamedEggShell_AndTheRetiredOneIsMarkedOld`. Suite 2905/2905. Loadout screenshot not taken |
| B3 Hunt words | done | `40395c23` | `MarkKill.asset` shows Hunt / HUNT (ctor defaults too); `mark.hex.kill` -> POUNCE; new `hud.pop.hunt` HUNT! (`UiKeys.HudPopHunt`) spawned by `MarkFeedback` over the local hunter on `MarkEvents.KillLive` (pure `ShowsHuntPop`); GDD 6.4 note, mechanics site renamed (not republished). Code names stay Death Mark; `FixedKit` validation strings still say Death Mark. Suite 2908/2908 |
| B4 pop catalog | done | `45edca35` | 9 rows + `UiKeys` (WADDLE, EGG!, HATCH!, POOF!, FAST!, HOP!, ROB -{n}, +{n}, PUSH); `FloatingCombatText.SpawnSelfPop` (pure `ShouldSpawnSelfPop`: authority, not decoy). Self pops in `ControlStateVFX.ObserveSelfPops` / `ObserveJumpLandingEdge`; ROB -n / +n replace the cargo delta on your own bird only (rivals keep `±n` corn text: open question vs D7b); PUSH on all peers in `HitFeedback.ObserveKnockback`, gated like STUN (no hidden gate). IMMUNE / SAFE / STUCK! untouched. Suite 2915/2915 |
| C1 ability icons | done | `4b4ad58e` | Six redraws (Steal claw + cob, Stun mallet, Shove palm, Slow snail, Jump chicken, Egg Shell egg) + Hunt paw over `Icons/Abilities` in place, `.meta` untouched, importer Sprite / no mips / 256 (no platform overrides). `capture_feedback_lab.py` loadout D (Assassin: Hunt, Stun, Jump, Hide; `hunt_1_hold`, `hunt_2_cast`, `hunt_3_live`). Captures `Captures/feedback-2026-11-07/C1/` (`01_rest_loadoutA`, `hunt_3_live`: paw on the Hunt hex, HUNT! over You). Loadout-page capture not taken: Bootstrap Play throws in `AutoTestDriver.TickAutoRejoin` (line 409) and `MenuUiController.SetPage` (570), and `capture_menu.py` element names are stale. Suite 2915/2915 |
| C2 state glyphs | done | `5c0a42ec` | `Icons/States/Glyph_{Stunned,Slowed,KnockedBack,ShieldWalk,ShieldEgg,Hidden,Speeding,Hunting(paw),Safe,PeckChain}.png`; Marked keeps `Icons/Glyph_Skull.png` (now a red X, 2026-12-01). `UI/StateGlyphStyle` (state -> sprite path + `cw-status-glyph--<state>` class, strings only). Import profile set by the `UiSpriteImportSettings` postprocessor (Icons/States: Sprite, PPU 100, no mips, max 256 overridden on Standalone / Android / iPhone; version 4 -> 5) because the postprocessor re-stamps Art/UI on every import. `StateGlyphArtTests` (6). Suite 2921/2921 |
| C3 badges read sprites | done (layout open) | `55615fc2` | HUD: `HudFeedbackStyle.GlyphClassFor` (Stun -> Stunned, Slow -> Slowed, Root keeps the text fallback); strip rows in `TouchControlsController` set `cw-status-glyph--<state>` (28 px background-image rules in `TouchControls.uss`, url = `StateGlyphStyle` path); `MarkHud.uss` shell glyph -> `Glyph_ShieldEgg` (untinted), hunter marker `MarkSkull` -> `Glyph_Hunting` paw, victim badge keeps the skull. World: `ChickenStatusBadges` draws each row glyph with a `SpriteRenderer` (same 1.78-2.00 band, same sorting order 0, `MaxRows` 3), six `[SerializeField] Sprite _glyph*` fields wired on `Chicken.prefab`, null -> text fallback + one `ILogService` warning. New rows from replicated state only: Waddle / Egg (Egg Shell slot active + `IsControlImmune`, countdown from the slot timer and `EggSeconds`), Hidden (input-authority bird + `IsFadedOpacity`), Speeding (Speed slot active, everyone); words `hud.badge.{waddle,egg,hidden,fast}`. `ChickenNameplate` slow snail is a sprite (reads at ~55 px). Tests `HudFeedbackStyleTests` (+5), `StatusBadgeSpriteTests` (22). Lab script: `CAPTURE_PHONE=1` (2400x1080) and `badges_stun_slow`. Captures `Captures/feedback-2026-11-07/C3/`, `C3_hud/`. **Open (layout decision):** at the shipped heights the badge stack overlaps the nameplate pill; at order 0 (shipped) the pill hides the rows, which is why no world badge shows in any capture before or after C3; raised above the pill (tried) the rows garble the name. Glyphs are ~12-16 px, not 24-28. Needs a stack position (higher base ~2.1, beside the pill, or a cream disc). HUD strip sprites not seen in a capture (the lab never stuns the local bird). Suite 2947/2947 |
| D0 badge stack layout | done (local pill still grazed) | `a1f0d704` | `StatusBadgeStackBaseHeight` 1.78 -> 2.12, rows +0.11, `MaxRows` 3 (top 2.405); `FloatingTextSpawnHeight` 2.05 -> 2.50; `MarkMarkerClearHeight` 2.0 -> 2.5 (its doc pins clearing the stack); sorting stays 0. `FloatingCombatText.PopSpawnPosition` extracted; `StatusBadgeLayoutTests` (4). Captures `Captures/feedback-2026-11-07/D0/` (phone): P2 STUN + 1.5s rows now above the pill, name clean (C3 had them garbled over the name); rows 0.11 apart still touch each other; on the local bird the EGG row grazes the top of the larger "You" pill (pill top renders above the assumed 1.93). Not changed (ruled numbers kept): needs a base ~2.25 or a pill-relative anchor. Suite 2951/2951 |
| D1 textured particles | done | `8cd31d76` | `Fx_Particles.mat` (URP Particles/Unlit, alpha, no soft particles) + `Fx_Atlas.spriteatlas` (12 Fx sprites; DashedRing / EggSpeckle / EggCrackMask stay whole textures); Editor sprite packer AlwaysOnAtlas (`EditorSettings.asset`). `ChickenVFX` = 3 world-space families Dust 12 (order 2) / Feather 24 / Sparkle 28 (order 5), sum 64 = per-chicken cap, emitted through `FxEmit` + cached `EmitParams` (gravity baked into velocity); `HitFeedback` owns no PS; cargo-full ring emitted 12/s into Sparkle; `_stunPS` deleted (dead: removal only, duplicated the stars); death burst 10 class-tint feathers (`ChickenController.ClassBodyTint`, local) + 6 cream dust; execute feathers 20 -> 14. Lab: `--only`, `particles.txt` probe. `ChickenParticleBudgetTests`. Peaks (steal/stun/shove): 16 per chicken, 3 systems, scene 26. Suite 2959/2959 |
| D0b badge stack on the pill | done (size open) | `1230ae0f` | `ChickenNameplate.TryGetPillTopAnchor` (along the label billboard axis: root-local Y left the row half under the pill because of camera pitch) + `StatusBadgeStackPillGap` 0.08, `StatusBadgeStackBaseHeight` 2.12 fallback; glyph 0.13 -> 0.17, spacing 0.11 -> 0.15, row text x1.3; `FloatingTextSpawnHeight` 2.75, `MarkMarkerClearHeight` 2.75. `StatusBadgeLayoutTests` uses the tallest (local You) pill; row-1 clearance has a 0.01 tolerance (glyph half 0.085 > gap 0.08, transparent sprite margin). Captures `D0b/`: EGG row clear of You, P2 rows clear of the name and apart. **Open:** glyphs render 10-13 px at 2400x1080 (24-28 asked); needs ~0.30-0.35 glyph size, a ruling. Suite 2960/2960 |
| D0c badge size + stack-aware pops | done | `7521166d` | glyph 0.17 -> 0.30, spacing 0.15 -> 0.26, row text 0.0338 -> 0.0596, `StatusBadgeStackPillGap` 0.08 -> 0.16 (half glyph, so row 1 clears the pill), fallback base stays 2.12. `ChickenStatusBadges.CurrentStackTopLocalY` (live status set, pivot-local Y; bottom row = pill-top anchor world Y minus pivot Y, + row offsets x `_stackRoot.up.y`) feeds `ChickenController.PopAnchor` = `FloatingCombatText.PopSpawnHeight` = max(`FloatingTextSpawnHeight` 2.50 floor, top + `FloatingTextStackClearance` 0.10); all pop call sites use `PopAnchor`. `MarkerPlacement` raises `MarkMarkerClearHeight` (2.75 floor + lift) to the same top (dynamic). `capture_feedback_lab.py --only stun` now also takes the badges_stun_slow shots. Captures `D0c/`. Known: a victim hit pop (STUN) spawns the frame before the control flag, so it starts at the 2.50 floor and briefly crosses the top row. Suite 2986/2986 |
| D2 Egg Shell body | done (tail sliver open) | `0a2db5bb` | New `ChickenShellVisuals` (phases from Egg Shell slot + `IsControlImmune`, first observation seeds): cup to 35 % + waddle (`ChickenAnimator.ExtraRollDegrees`) + heel dust, close 0.30 s with squash + puffs + `ChickenWorldBars.FlashIdentityRing(0.2)`, idle wobble / breathing / last-0.3 s jitter, `_Crack` smoothstep at 12 Hz (MPB), open 0.40 s (cap parabola, cup sinks, 3 shards, 10 class-tint feathers, 6 yolk puffs; early end snaps crack 0.6; gated on `!IsRemoved`). Egg scale = class scale capped at 1.27 (top 1.549 < 1.55); body tucks to 0.82 (`ExtraUniformScale`; Fatty ~0.78). `EggShell.fbx` regenerated 14 x 10, seam ring 6: 560 tris (16 segments gave 640). `VFX_Shard` family (max 3, gravity 1), Sparkle 28 -> 25 (sum 64, 4 systems). `_StripeColor` = `ChickenWorldBars.IdentityColor`. Placeholder `Egg_Shell_Placeholder.mat` until D3; shell shadows PC-only (`RenderTierPolicy`). Pops from B4 not doubled. `ShellVisualsTests` (phase/edge tables, top cap, height fit x0.82, tri budget, no overlay hiding). No width-ellipsoid test (rest pose is spread; judged on captures). Capture `D2/`: comb tip and a sliver of the Warrior tail still show. Peak 24 per chicken, 4 systems. Suite 2982/2982 (TestRunnerApi; the bridge tests-run times out at 5 min now) |
| D3 egg shader | done | `89e0a09d` | Hand-written URP HLSL `Art/Shaders/CW_EggShell.shader` ("Cluck Wars/Egg Shell"), not a .shadergraph (JSON graph authoring is error-prone and unreviewable): Lit forward (UniversalFragmentPBR) + ShadowCaster / DepthOnly / DepthNormals, Cull Off, opaque, one UnityPerMaterial CBUFFER, no instancing. Speckle tiled 2x (frac uv, Fx textures are Clamp), identity-colour bands at uv.v 0.30 / 0.70 +- 0.03 with ~2 px ink edge (fwidth; EggShell.fbx uv.v = whole-egg height), `step(mask, _Crack)` cracks to ink, fresnel^3 rim 25 % ink; no emission / normal map. `Egg_Shell.mat` shared (cream, smoothness 0.35); placeholder deleted. `EggShellShaderTests` (4, incl. ShaderHasError false). Captures `D3/` and `D3_mobile/` (Mobile_RPAsset set via QualitySettings.renderPipeline, restored): bands + cracks + rim, no pink on either tier. First run after a shader edit shows the async-compile cyan placeholder. Peak 19 per chicken. Suite 2990/2990 |
| D4 Speed body cue | done | `fc787cd8` | `ChickenVFX.ObserveSpeedBody` + pure `SpeedBodyCueRules`: Speed slot active (replicated) and planar speed > 0.5 x MoveSpeed -> `VFX_Streak` (world, Stretched speed scale 0.12, length scale 3 not 1: a square quad does not read as a line; 2 m/s backward velocity so stretching works; 0.25 s, 0.30 -> 0, hip 0.55-0.8 m, accent alpha 0.7 -> 0) at 6/m + stride dust 2/m, distance accumulator with a 1.5 m teleport clamp; 6 accent feet sparkles on the active edge; +6 deg lean via new `ChickenAnimator.ExtraPitchDegrees` (the speed lean clamps at base MoveSpeed). Opacity-gated; Reduced Motion: no streaks, dust 1/m. Families Dust 7 / Feather 16 / Sparkle 20 / Shard 3 / Streak 18 = 64. FAST! from B4 not doubled. Speed accent is the palette cream (1, 0.93, 0.65), low contrast on the floor. `SpeedBodyCueTests`. Capture `D4/speed_3_impact`: cream streaks behind the bird at hip height, dust trail, start sparkles. Peak 45 per chicken, 5 systems. Suite 2997/2997 |
| D5 Jump beats | done | `9de74178` | Found: the shipped Jump (`Shadowstep.asset`) is a JumpTier None dash, so `JumpEventId` never bumps for it (B4's HOP!, the landing shockwave and the animator travel catch-up were dead on it). Beats re-keyed to the replicated Jump slot edge (architect ruling): launch edge -> 6-puff dust ring + 2 feathers at the root; landing edge -> 5 accent arc dots along the chord at the shared `ChickenAnimator.JumpArcLift` + 8 landing dust. The `JumpEventId` path kept for tiered jumps (landing after the settle via a timestamp), deduped by `JumpPathDedupeSeconds` 0.6; HOP! re-keyed the same way, once per jump. Landing shockwave and travel catch-up still dead on the shipped Jump (not changed). Opacity-gated; Reduced Motion: no arc, 3 dust each as fades. Families Dust 12 / Feather 12 / Sparkle 20 / Shard 3 / Streak 17. `JumpBeatRules`, `JumpBeatTests`; lab jump section holds the stick (+3b_air, 3c_landing). Capture `D5/jump_3_impact`: launch ring, HOP!, violet arc dots (small, low contrast at the spec 0.12), landing dust. Peak 34 per chicken. Suite 3010/3010 |
| D6 Shove beats | done (skid not seen in frames) | `dfa6ed84` | Edges verified live (victim `KnockbackEventId`, caster `LastCastAbility` CluckShock). Victim skid dust (4/m, 0.3 s window, > 4 m/s, budget 10, brown-cream 0.6, order 2) in `ChickenVFX.ObserveShoveVictim`; caster ring 8 accent sparkles r 0.6 out 3 m/s, emitted before the 16 cast burst (Sparkle 20 clips the burst's last 4, test keeps >= 12). Skeletal recoil has no scale (`Hit.anim` empty), so the squash (1.12, 0.88) -> 1 over 0.12 s goes through new `ChickenAnimator.ExtraScale` on the skeletal path only (legacy already squashes Y). Reduced Motion: no skid / squash, 4 sparkles fading in place. Lab: `AbilityLabDummy` integrates a live knockback (dummies never slid). `ShoveBeatRules`, `ShoveBeatTests` (14). Capture `D6/shove_3_impact`: orange ring + burst at the caster, PUSH, victim sliding (~1.8 m in 4_after); skid puffs confirmed by GetParticles but not visible in the frames (small, under the rings). Peak 20 per chicken, scene 31. Suite 3023/3023 |
| D7 Steal beats | done | `e0ca87ed` | Edges verified live (caster LastCast Snatch hits 1; victim `StealEventId` + `LastThiefId`). `HitFeedback` grab lines on the 3 impact renderers (beak 0.9 m, 80 % in 0.08 s, retract 0.10 s, Steal accent alpha 0.9, width 0.06, 0.06 s stagger; impact lines now sort 5); zero-hit Snatch adds 2 grey `Fx_Whiff` (not captured: the dummy always carries food). New `FoodChunkFlight` (pool 12 per peer, oldest recycled): 3 `Fx_Corn` per victim, 0.35 s ease-in-quad, 0.6 m arc, 540 deg/s, yolk gold, size 0.24 m (spec 0.16 read ~10 px), hidden thief -> rise 1.2 m at the victim and fade; triggered from `ChickenCargo.NameTheThief` (ChangeDetector edge, every peer); arrival 4 gold sparkles at the thief (`ChickenVFX.EmitStealArrival`). No line/chunk toward a faded victim. One pop per Cargo change confirmed (no doubling). `StealBeatRules`, `StealBeatTests` (17). Capture `D7/steal_3_impact..4b_arrive` + `sheet_steal.png`. Peak 16 per chicken, scene 26 (+ <= 11 sprite movers). Suite 3041/3041 |
| D8 Slow aura | done | `daadf2ca` | Trigger verified (Slow slot active ~3.9 s; zone radius 6.48 = `FeatherAuraAbilitySO.AuraRadius`, read, not hard-coded). New `SlowAuraFeedback` + `SlowAuraRules` on Chicken.prefab: `Fx_DashedRing` outline at y 0.05 turning 0.1 lap/s (transform spin, not a texture scroll: same look, shared material; static under RM), `Fx_AuraEdge` band y 0.06 order 1 alpha 0.20 (0.14 RM), dedicated `VFX_AuraFeather` (world, 10/s, disc r - 0.28, h 1.6, life 1.6, gravity 0.03, noise 0.3/0.4/Low, max 24; RM 6/s no noise), 4 foot feathers every 0.4 s; whole aura gated on the caster's opacity (clears on Hide). `AbilityZoneVisuals` skips caster-anchored zones (was a second cyan ring on the same edge). Colour is the palette `SlowAccent` cyan (B1), not vfx.md lavender. Aura system counted separately: worst kit coincidence (Slow + Speed + hit) 57 <= 64 pinned by `SlowAuraTests` (14); 6 systems. Capture `D8/slow_3_impact`, `slow_4_after`: dashed outline, faint band, feathers inside, no fill. Peak 31 per chicken. Suite 3053/3053 |
| D9 Hide beats + text gate | done (remote view = multi-client check) | `08b60782` | Edge verified (VisualOpacity 1.0 -> 0.2 -> 1.0). `ChickenVFX.ObserveHideBeats`: enter 8 cream puffs + 3 feathers, break 8 Hide-accent puffs + `AbilityRangeIndicator.PlaySelfFlash` (0.62); `EmitHidePoof` is the only opacity-gate bypass (`HIDE-POOF-BYPASS`, pinned). New `HideLocalCue` (owner only): cream dashed ring r 0.62, 0.25 lap/s spin (shared dashed material from `SlowAuraFeedback`), 2 x 125 ms blink 0.25 s before expiry from the replicated slot timer (RM: static ring, steady alpha dip instead of blink). A1 floor 0.45 pinned; POOF! (B4) not doubled. `FloatingCombatText.Spawn(at, ...)` gated by `HiddenVisibilityRules` (raw path `SpawnUngated`); PUSH, STUN/ROOT/SLOW, IMMUNE/SAFE, cargo pop, HUNT! go through it. Found: `HitFeedback.HandleRemoval` feathers leaked on a faded remote bird, now gated. `HiddenBirdTests` sweep D2-D8 emitters; `HideBeatTests`. Puffs sort 2 (Dust family), random size not grow. Capture `D9/hide_3_hidden` (poof, ghost 0.45, ring, POOF!), `hide_3c_break` (accent puffs + flash). Peak 27 per chicken. Suite 3088/3088 |
| D10 Stun beats | done | `c19e0280` | Edges verified (victim ControlFlags Stunned on/off, caster LastCast WingSlam); `_stunPS` already gone (D1). `StunBeatRules` + `StunStarTimeline` in `ChickenStateOverlays`: pop-in 0 -> 1.25 -> 1 over 0.15 s, drop-off stops the orbit, billboards and falls 0.4 m fading 0.30 s, a new stun mid-fall restarts cleanly, late join seeds steady (RM: fade 0.15 in / 0.20 in place). Caster: 2 whiff arcs at +-0.9 m from the `FoodChunkFlight` pool (scale 0.5 -> 1.3, 0.18 s, alpha 0.8, order 5), WingSlam only (Death Mark pinned out); colour = palette StunAccent, which is stun yellow since B1 (vfx.md's 'no yellow on the caster' predates the retune; arcs match the cast flash). Victim bonk 4 cream dust at 1.5 m up 0.8 m/s. No new system. `StunBeatTests` (16). Lab: stun run waits for the real end (`stun_6_drop_a/b`, `stun_7_late`). Capture `D10/stun_3_impact` (faint arcs, bonk, stars popping), `stun_6_drop_*` (stars falling). Peak 16 per chicken, scene 30. Suite 3104/3104 |
| D11 Peck chip | done | `e76f9bce` | Edges verified (Peck slot active and pile `Amount` 5 -> 2 in the same sample). `FoodPileVisuals` Amount edge poller (seeded) picks the nearest bird in `CollectReach` with its Peck slot active (none -> nothing): 5 gold `Fx_Corn` from the mound top to the beak (new pile-owned `VFX_PileKernel`, max 8, built lazily; chicken stays at 6 systems), 3 straw-cream puffs via `ChickenVFX.EmitPeckPuff`, mound Y x0.94 -> 1 over 0.12 s through `MoundPose(squash)` (single scale write). Hidden pecker: nothing. RM: kernels fade at the beak, 3 kernels / 2 puffs, no squash. No grace window: a drop replicating after the 0.4 s window plays no kernels (high-latency peers, untested). `PeckBeatRules`, `PeckBeatTests`, `PeckEdgeProbe` (editor); `HiddenBirdTests` sweep includes the pile. Lab: Park step (`QueueTeleport` to the pile, `peck_0_parked`). Capture `D11/peck_3a_squash`, `peck_3_impact` (puff, kernels, lowered mound). Peak 23 per chicken, scene 28. Suite 3125/3125 |
| D12 Reduced Motion + mobile profile | done | `cbddee51`, `b8ef6729` | (a) RM audit of D2-D11: fixed shell continuous motion latching RM only on edges, stun stars still orbiting under RM, Speed edge sparkles flying (now 3, static); `ReducedMotionCoverageTests`; live RM capture `D12_rm/` (no streaks, static aura and hide rings). Lab `--storm` (4 waves of mixed casts): first storm hit 75 live on one bird (5 families sum 64 + the aura's own), so `ChickenVFX.EmitRoom` clips emission at cap 64 minus margin 2 (no family max lowered: demand pins). (b) Mobile tier (QualitySettings.renderPipeline = Mobile_RPAsset in the lab, restored; no quality asset diff): storm peaks per chicken 63 / systems 6 / scene 71 (PC 63 / 6 / 80); 13 particle renderers all on the shared `Fx_Particles.mat`, no soft particles; egg shadows Off on Mobile, queue 2000, 560 tris, one material; UnityStats (2-bird lab, Editor) PC batches 108 max / 73 avg, setpass 70 / 51, draws 128 / 84; Mobile 92 / 62, 55 / 39, 117 / 72. Fixed: 4 per-chicken `BuildLineMaterial` leaks -> `TelegraphShapes.SharedSolidLineMaterial` (test). Left: `AbilityZoneVisuals` / `ArenaWarmupProxies` still build per zone / arena. Device draw calls and a 4-bird storm unverified. Suite 3140/3140 |
| E1 audio hooks | done | `0d123d97` | `AudioRegistrySO` +6 null clip slots (`HitConfirm`, `CastWhiff`, `DeniedClick`, `ShellClose`, `ShellOpen`, `HuntLive`) + null-safe `TryPlay`. Hooks, all via `IAudioService`, local: `HitFeedback` caster hit/whiff (input authority, no bots; whiff at `WhiffSfxVolumeMultiplier`); `TouchControlsController.PollDeniedPress` (the only `TryConsumeDeniedPress` consumer, all HUD modes); `ChickenShellVisuals` close/open edges (every peer that sees the egg, silent while faded / hidden, never on the seeding pass; caster gets the `CancelArm` 15 ms tick); `MarkFeedback` KillLive on the Assassin peer only, falling back to the pitched `MarkLock` sting while `HuntLive` is empty. No audio files, no RPCs, no networked state. `AudioRegistryTests` (7). Nothing audible yet (slots null); no multi-peer check. Suite 3147/3147 |
| E2 SFX brief | done | `bc5b88cd` | `docs/audio/sfx-brief-2026-11-07.md`: per clip purpose, peer, hook, length, character, gain vs `AbilityActivate`, mixer group, accessibility; delivery 48 kHz 16-bit mono WAV, peak -3 dBFS, ~-15 LUFS loudest 100 ms (from the Audio MANIFESTs), files into `Assets/_Game/Audio/Abilities/`. No AudioMixer exists: all six on the single SFX bus. Ungrounded and flagged: DeniedClick mastered ~6 dB down, frequency bands. |

- **Lab capture after A+B:** `Captures/feedback-2026-11-07/AB/` (46 frames, gitignored), same script and shots as `Captures/feedback-2026-11-06/lab/`. `stun_3_impact` shows the yellow 1.3 caster digit on the Stun hex and the retuned accent rings; `hide_3_hidden` shows your own ghost at the 0.45 floor with POOF! (the remote-peer gate is not visible from the lab camera; it is pinned by `HiddenBirdTests`). Final suite 2915/2915.
- **Open for Maestro:** rivals still see the old `±n` corn text on steals (D7b says self-pops are never drawn for rivals; kept as shipped); ROB / +n use the cargo loss / gain colours, not the gold of spec 4.1; the mechanics site was edited (Egg Shell, Hunt) but not republished; `FixedKit` validation strings still say Death Mark.

## 🎨 2026-11-06 - Ability feedback, state cues and icons: design review + generated assets (`simplify-abilities`, design only, nothing implemented)

- **Why:** Maestro, 2026-11-06: with the kit down to 10 generic moves, bring feedback and icons to production level: "non invasive but completely clear", one unmistakable icon per ability and per state; the Shield ("egg shell") must show a clear slow-walk cue and an egg closing around the chicken. Names may change to fit the game.
- **Method:** five parallel read-only lenses (mechanics, UX, VFX, naming, icons) + 46 live Game View captures from `AbilityLab.unity` (`Captures/feedback-2026-11-06/lab/`, gitignored; every ability at hold / cast / impact / aftermath, Warrior vs a Fatty dummy at 5 m). Headline claims verified in source and captures; two lens claims downgraded (the aura edge is already cyan; the aura slow is presence-based).
- **Spec:** `docs/superpowers/specs/2026-11-06-ability-feedback-and-icons-design.md` (principles, per-ability and per-state cues, accent retune, icon set, asset inventory, implementation order, decisions D1-D8). Review page (decisions widget, captures, asset sheets): published as an Artifact at https://claude.ai/artifact/TVK5XB4qwiyhfcereB4P2k (republish to that URL on re-audits; source `Captures/feedback-2026-11-06/site/`, gitignored with the captures; `index_inline.html` there is the self-contained copy).
- **Confirmed gaps (top three):** (1) a hidden bird is not hidden: `ControlStateVFX.UpdateBuffRing` has no `VisualOpacity` gate and the identity ring, cargo bar and nameplate stay at full alpha on the ghost (`hide_3_hidden.png`); (2) the Shield egg has no on-body visual and the walk reads as a slowed bird (`shield_3_walk.png`); (3) Speed, Shield and Hide share one accent ring (most-recent slot only). Also: Shove's accent (1, 0.9, 0.1) is the stun-state yellow while Stun's is orange; Speed's accent sits in the slow-cyan band; five icons no longer say their job (turtle for the egg, bolt doubles as the stun badge).
- **Assets generated (in the repo, imported by the Editor):** `Assets/_Game/Art/Meshes/Fx/EggShell.fbx` (closed egg + top/bottom shards with a zigzag crack and a solidified rim; 720 / 624 / 912 tris; built by headless Blender 5.1); `Assets/_Game/Art/UI/Fx/Fx_EggShard_1..3.png`, `Fx_Corn.png`, `Fx_SpeedLine.png`, `Fx_AuraEdge.png` (sprites, no mipmaps) and `Fx_EggSpeckle.png`, `Fx_EggCrackMask.png` (single-channel linear textures for the egg shader). Icon redraws (Steal, Stun, Push, Slow, Jump, Egg Shell, Peck) and the state glyphs: Flux candidates post-processed to the cream/ink style (Steal and Stun composited from parts), staged in `docs/design/feedback-icons-2026-11-06/` (`abilities/` = the proposed set with the shipped file names, `alts/`, `states/`, sheets); they are copied into `Icons/Abilities` (overwrite in place) and a new `Icons/States/` only after Maestro picks on the review page (D6), so nothing in `Assets/` has changed its look yet.
- **Decisions answered 2026-11-07** (`d1 later d2a d3a d4b d5b d6a d7b d8b`, recorded in spec §12 and memory): names stay generic until the definitive ones are chosen (no Push / Zoom / MARK); Egg Shell / EGG, retired asset renamed; accent retune through a new `FeedbackPaletteSO` config asset (stunColor, slowColor, …), never literals; buff ring stays on everyone, opacity-gated; Death Mark shows as Hunt / HUNT then POUNCE with a paw icon (code names unchanged); palm / snail / mallet icons; all self-pops; IMMUNE and SAFE kept.
- **Final plan (self-reviewed re-audit of the findings under the decisions):** the plan on backlog item BL-138: batch A bugs (hidden-bird gate first, slow-immune preview, thief shake, caster stun digit), B palette + words + pop catalog, C icons and badge sprites, D VFX (textured particles, egg body, egg shader, per-move beats, Reduced Motion + mobile profile), E audio; re-audits after C and D12 with `tools/ui_capture/capture_feedback_lab.py` (checked in). Not started.
- **Not done:** no code, no `.asset` value changed, no compendium update (no gameplay value changed). Still to build after sign-off: `CW_EggShell.shadergraph` + `Egg_Shell.mat`, `Fx_Atlas` + `Fx_Particles.mat`, `ChickenShellVisuals`, the badge sprites, UiText rows, six audio clips. Tooling notes: Fusion timers ignore `Time.timeScale` (capture at 1x); the ComfyUI headless launcher's `--use-sage-attention` flag must be dropped; the Blender MCP add-on is missing in Blender 5.1 (headless `-b --python` works).

## 🛠 2026-11-06 - Play Store internal-testing bundle build (`simplify-abilities`, not merged, not pushed)

- New menu `Cluck Wars / Build / Android Play Store bundle (.aab)` (`CluckWarsBuildMenu.BuildPlayStore`, batch-callable): signed `.aab` with versionCode = minutes since 2026-01-01 UTC (replaced 2026-11-14 by the build number, see that entry), upload key from `CW_KEYSTORE_PATH` / `CW_KEYSTORE_PASS` (+ optional `CW_KEY_ALIAS`, `CW_KEY_PASS`). ProjectSettings is restored after the build; `*.jks`/`*.keystore` gitignored. Tests: `PlayStoreBuildTests`.
- Not done yet: the upload keystore, the Play Console app and the first upload are Maestro's (steps in `docs/TESTING.md`, "Play Store internal testing"). No `.aab` has been built yet.

## 🛠 2026-11-05 - Shorter cooldowns, three kit swaps, Slippery resists ability slows only, Sneaky 11.1 (`simplify-abilities`, commits `5cac4b43`..`b53dc3fb` + docs, not merged, not pushed)

- **Why:** Maestro, same day: cooldowns are too long for a 45 s match; bands low 1-3 s, medium 4-6 s, high 7-8 s. Speedys should not steal. The stun should be the Speedy's weakness, so Slippery stops shortening it. Numbers below are read from the shipped `.asset` files. Docs updated: GDD (header, 5.1, 5.3, 6.3, 6.4, 7.2-7.4), `docs/balance/human-test-baseline.md`, `docs/site/mechanics.html`. No artifact republished.
- **Cooldowns (`5cac4b43`; SO constructor defaults and descriptions moved with the assets):**

  | Ability | Asset | Cooldown | Other |
  |---|---|---|---|
  | Jump | `Shadowstep.asset` | 4 -> **2 s** | |
  | Steal | `Snatch.asset` | 5 -> **4 s** | |
  | Speed | `SpeedBurst.asset` | 6 -> **4 s** | `SpeedMultiplier` 1.5 -> **1.3**, duration 1.5 s unchanged |
  | Hide | `Invisibility.asset` | 8 -> **4.5 s** | `Duration` 4 -> **2 s** |
  | Shove | `CluckShock.asset` | 7 -> **5 s** | |
  | Slow | `FeatherAura.asset` | 7 -> **6 s** | aura 3 s unchanged |
  | Stun | `WingSlam.asset` | 8 -> **7 s** | |
  | Shield | `TurtleMode.asset` | 10 -> **8 s** | walk 1 s + egg 2 s unchanged |
  | Death Mark | `MarkKill.asset` | `FailCooldownSeconds` 5 -> **4**, `SuccessCooldownSeconds` 10 -> **8** | `RoundStartCooldownSeconds` 4 unchanged; `AssassinExecute.FailCooldown` / `SuccessCooldown` fallbacks moved too. At most 4 kills a round now (was 3) |
  | Peck | `Peck.asset` | unchanged | |

  Bully (x0.75): Steal 3 s, Stun 5.25 s, Jump 1.5 s. `MarkKill.asset` `Cooldown: 5` was left at 5: it does not mirror `FailCooldownSeconds` in code. It is the generic per-cast cooldown `AbilityController.TryActivate` charges on every press, which `AssassinExecute.Press` clears at once (0 on a mark) and replaces with the fail / success cooldown on the outcome; it sticks only if a press marks nothing (unreachable through `IsUsable`). It is also the denominator of the HUD cooldown ring (`TouchControlsController`: `total = equipped.Cooldown`), the loadout "short / medium" badge (`<= 6`) and the DebugHud column, so after a 4 s fail the ring now starts at 80% and after an 8 s kill it sits full for the first 3 s. Setting it to 4 would make the fail ring exact.
- **Kits (`17bea6ee`):** Featherfoot Peck, Speed, Slow, **Shove** (Steal out); Thief Steal, Hide, Jump, **Slow** (Shove out); Spoiler Death Mark, Stun, Jump, **Hide** (Slow out). Only slot 4 changed in each, so slot roles hold. Featherfoot's kit equals Slippery's: `FixedKitTests.EverySpecialization_HasItsOwnKit` demanded distinct kits; it now exempts the approved Speedy pair (the runtime `FixedKit` validator has no distinctness rule). Bots: casting is role-based (`BotTactics.CastPlan` by `BotRole`), so a missing role is skipped, not a silent no-op. The Speedy Runner profile never hunts (`huntRadius` 0), so Featherfoot losing Steal changes nothing there (Slippery already played this kit). The Spoiler's mark loop needs only Death Mark plus a stun (still there). Thief keeps Steal, so the Predator stalk standoff still works. `Game.unity` bot rows are Free-mode only.
- **Slippery (`a078b0ad`):** `SlipperyPassiveSO.Resist` 0.6 (was `DurationMultiplier`, asset field renamed). Hooks:
  - `PassiveAbilitySO.ModifyControlDuration(seconds, ControlKind kind, self)`: the kind is new. Bulwark (0.65) and Relentless (0.75) still shorten every kind; Slippery shortens `Slow` only (x0.6) and returns stuns and roots whole. Chokepoint `ChickenController.ApplyPassiveControlDuration(seconds, kind)`; also read by `BotController.TryFollowThroughMark` and `AutoTestDriver.Mark` with `ControlKind.Stun`.
  - New `ModifyIncomingSlowFactor(factor, self)`, identity by default; Slippery returns `1 - (1 - factor) x 0.6` (the 0.55 aura becomes 0.73). One chokepoint: the new private `ChickenController.ApplyAbilitySlow(factor)`, the only writer of `SlowSource.Ability`, called every tick by the timed ability slow (`_abilitySlowFactor`, merged raw so `MergeSlow` still compares authored factors) and by each zone / aura slow in `CheckAbilityZoneSlow`. Pile and bump slows call `ApplySlow` directly: not resisted.
  - ~~`ZoneSlowLifetimeFraction` / `AbilityZone.LifetimeSeconds` / `AgeFraction` (Slippery slowed only in a zone's first 60%)~~ **removed later the same day** (Maestro: the duration cut is meant for timed slows; a zone gives Slippery the weaker slow while inside; zone rule open, BL-123). The zone protocol is back to its pre-2026-11-05 shape.
  - Order unchanged: caster factor (Relentless 1.3) on the sender, victim factor on arrival. `ControlClaimRules` / RPC ceilings judge the claim before the victim's passive, so they did not change. A Relentless stun on Slippery is now 1.69 s (was 1.014); the shortest shipped stun factor is Bulwark 0.65 (`MarkPickTests` updated).
  - Perk text: "Ability slows on you are 40% weaker and end 40% sooner." / "Stuns still land in full. Pile and bump slows still apply." (asset `Description` = the line).
- **Sneaky (Assassin) speed (`bcc86cb9`):** `Assassin.asset` `MoveSpeed` 12.15 -> **11.1** (SCT-exempt). Nothing pinned the Assassin's 12.15 (the 12.15 test pins are Speedy's); docs that derived reach from it (Jump dash 6.56 -> 5.99 m, map reference, Underdog dash 9.19 -> 8.39 m) were updated; the walk-home percentages were not recomputed.
- **Balance Oracle (all four seats, unchanged):** Bully 34.98 s / 3, Relentless 34.98 s / 3, Slippery 30.02 s / 4, Featherfoot 29.62 s / 4, Bulwark 30.05 s / 2, Hoarder 25.82 s / 1 (declared); naked Warrior 34.98, Speedy 30.02, Fatty 30.05.
- **Tests (`b53dc3fb`):** new `CooldownsKitsSlipperyTests` (cooldowns, Speed / Hide, Death Mark fallbacks, Bully examples, kits, Slippery stun / root / timed slow / strength 0.55 -> 0.73, other passives identity, zone window incl. Relentless 3.9 s, `LifetimeSeconds` stamp, one-chokepoint source guards, pile / bump not resisted, Sneaky 11.1). Batch EditMode **2858/2858** passing, 0 skipped (was 2842).
- **Not done:** no build and no scenario run for this batch.
- **Open for Maestro:**
  1. **Roots are not resisted by Slippery** (no root is in the active registry today, so it changes nothing yet). Confirm.
  2. **Featherfoot's kit == Slippery's kit** (Peck, Speed, Slow, Shove); the Speedys differ by passive only. Confirm, or give one of them a different fourth move.
  3. ~~Aura "lasts 40% less"~~ answered: window removed (see above).
  4. **`MarkKill.asset` `Cooldown` 5** (the HUD ring denominator, see above): set it to 4 so the post-fail ring is exact?

---

## 🛠 2026-11-05 (later) - Warrior rework, Shield phases, Quick Drop -> Featherfoot passive, Death Mark 6.2 m (`simplify-abilities`, commits `db332185`..`e358a1c0` + docs, not merged, not pushed)

> **Partly superseded by the entry above** (same day, latest): cooldowns, Speed 1.3x, Hide 2 s, the Featherfoot / Thief / Spoiler kits, Slippery (no longer shortens stuns) and the Sneaky speed changed.

- **Why:** Maestro, same day, after reading the first simplification: the Warrior had no identity beyond "steals and defends a pile"; Shield was a 3 s walk with a second-press lock nobody would find; Quick Drop was a Speedy-only button for one stat; Death Mark's reach had grown 1.8 m with the new Stun. Numbers below are read from the shipped `.asset` files and code constants, not GDD prose. Docs updated: GDD (header, 5.3, 6.3, 6.4, 7.1-7.4, 11), `docs/balance/human-test-baseline.md`, `docs/site/mechanics.html`. This entry supersedes the Shield, Quick Drop, Bully, Relentless, Featherfoot and Death Mark rows of the entry below (the 11-ability table there is history; 10 abilities are active now).
- **Warrior = all-rounder (`db332185`, `43eb4064`, tests `8d305ffc`):** both kits are Peck + Steal + one crowd control + one mobility move. **Bully**: `CooldownMultiplier` 0.75 (Peck excluded); `StealMultiplier` and `BonusCapacity` removed; kit Peck, Steal, Stun, Jump (Steal 3.75 s, Stun 6 s, Jump 3 s); its `SpecSctTargets` exception is gone, it farms like the naked Warrior. **Relentless** (still the Warrior signature): incoming stun / root / timed-slow `DurationMultiplier` 0.75 (no knockback cut) plus new `PassiveAbilitySO.OutgoingDurationMultiplier` 1.3 (its stuns and slows last 30% longer); kit Peck, Steal, Slow, Speed. The Slow aura runs 3.9 s under Relentless (cooldown still 7 s, from the cast). Order is caster factor then victim factor: a Relentless stun on Slippery = 1.3 x 1.3 x 0.6 = 1.014 s. Senders resolve the factor through `AbilityBaseSO.ResolveOutgoingControlSeconds` / `ResolveActiveDuration` before each stun / slow RPC (Stun, Belly Flop, Headbutt, Dust Kick, the aura). `ControlClaimRules.CeilingFor` multiplies the stun and slow ceilings by the largest outgoing factor among shipped passives (stun ceiling 1.69 s); the root ceiling does not move. The old "defend a pile" identity is gone.
- **Shield phases (`bbf1327d`, `TurtleMode.asset`):** `WalkSeconds` 1 at 0.5x speed, immune to ability slows only (a new networked slow-immunity window read by the timed ability slow and the zone / aura slow); stun, root, shove, theft and execution still land (only the egg is steal-proof). Then `EggSeconds` 2 starts automatically: cannot move, immune to stun / slow / root / shove, steal-proof and unkillable. Duration 3, cooldown 10 from the cast. Pressing Shield again ends the whole Shield in either phase. Casting any other ability ends only the egg (during the egg the Shield ends; during the walk the pending egg is dropped and the walk runs out). Auto-Peck never fires during a live Shield; a manual Peck counts as a cast. The old second-press lock and the bot's `ShouldTurtleLock` are removed.
- **Quick Drop retired, Featherfoot passive (`43a788f5`):** `QuickDrop.asset` `Retired` 1 and out of the registry: 10 active abilities, 19 retired. `FeatherfootPassiveSO.DepositRateMultiplier` 1.1 (permanent, first 1.5, tuned by Maestro the same day to land on the Speedy target; read through `ModifyDepositRate` at `ChickenCargo.ResolveDepositRate`); pile-slow and bump-slow immunity stay. Kit Peck, Speed, Slow, Steal.
- **Death Mark (`e358a1c0`):** `MarkKill.asset` `KillRange` 8 -> 6.2 m (asset, `AssassinExecute.DefaultKillRange` and the description moved together). Stun reach 5.4 m + kill range 6.2 m = 11.6 m, the same total as the Ambush era (3.6 + 8). `KillRange` is the planar distance at the Kill press; the code has no lunge term, so the earlier "6.56 + 5.4 = 11.96 m lunge" wording in the docs was wrong and was replaced. Nothing else on Death Mark changed.
- **Balance Oracle (all four seats):** Bully 34.98 s / 3 trips, Relentless 34.98 s / 3, Slippery 30.02 s / 4, Featherfoot 29.62 s / 4 at x1.1 (on the Speedy target 30 s +-0.5; its `SpecSctTargets` exception is removed. At x1.5 it was 28.54 s), Bulwark 30.05 s / 2, Hoarder 25.82 s / 1 (declared).
- **Tests:** batch EditMode 2842/2842 passing.
- **Build/scenario:** dev-tools Windows build (`BuildWindows -cwDevTools`) succeeded at 2026-11-05 17:00 (BuildInfo sha `fa371b1`; `CluckWars_Data/Managed/Assembly-CSharp.dll` and `globalgamemanagers` written 17:00; `CluckWars.exe` keeps its 2026-10-31 time because it is Unity's unchanged launcher stub, so judge freshness by the data files). `scenario-pc.ps1 -Mode solo -Rounds 2 -Perk Assassin_Thief -BotPerks Speedy_Featherfoot,Warrior_Relentless,Fatty_Bulwark` (session `Captures/session-20261105-160051`): verify.ps1 **PASS**, 2 matches, 0 errors/exceptions/invariants (1 harmless AutoTest class Warn). Fired: Steal (13 casts with hits), Slow (14 with hits), Hide (9), Jump, Shove, Stun, Shield (4), Speed, Peck. Featherfoot (P3) banked 25 and 30. The deposit rate (x1.5 in that build; x1.1 since) is not logged per chicken, so in play it is seen only as banking happening; the number is proven by EditMode and the Oracle. No Death Mark in this run.
- **Open for Maestro:**
  1. ~~Featherfoot's 28.54 s exception~~ **ruled 2026-11-05: tune to 30 s.** `DepositRateMultiplier` 1.5 -> 1.1 (29.62 s / 4). The naked Speedy is 30.02 s, so the gate allows at most about 1.13x: the banking bonus is now small (about 0.4 s a match); Featherfoot's identity rests mostly on its pile/bump-slow immunity.
  2. **"Another cast ends the egg":** is that the right rule, including that a manual Peck counts as a cast (and ends it)?
  3. **Phase-1 immunity covers ability slows only:** pile and bump slows still apply to a walking Shield. Intended?
  4. **Cosmetics / tooling:** the hit preview shows a Slow on a walking Shield as a hit although it does nothing, and the AutoTest mark hook only treats the egg as shelled.
  5. **Relentless stays the Warrior signature**, as the passive that carries the all-rounder's crowd control. Confirm.
  6. **Roots and placed zones are not lengthened by Relentless** (only stuns, timed slows and the aura's run time). Confirm.

---

## 🛠 2026-11-05 - Simplified abilities: 11 jobs, range-only targeting (`simplify-abilities`, commits `24861d86`..`ab7ee3a1` plus this docs commit, not merged, not pushed)

> **Partly superseded by the entry above** (same day, later): Quick Drop is retired (10 active abilities), Shield is now a 1 s slow-immune walk then a 2 s egg (no second-press lock, stun lands on the walk), Bully and Relentless were reworked (new kits), Featherfoot's kit is Peck, Speed, Slow, Steal, and Death Mark's kill range is 6.2 m. The tables and kits below record the state at `ab7ee3a1`.

- **Why:** Maestro, 2026-11-05: the ability set is too complex for a children's game. Two rulings: (1) one ability per job, generic names; (2) every targeted ability hits every rival within its radius of the caster, by distance only. Numbers below are read from `Assets/_Game/Data/Abilities/*.asset` and `MatchConfig.asset`, not from GDD prose. Docs updated: GDD (header, 5.2, 5.3, 6.1, 6.3, 6.4, 7.1-7.4, 10.1, 11, 13), `docs/balance/human-test-baseline.md`, `docs/site/mechanics.html` (`index.html` has no ability data). No artifact was republished.
- **The 11 abilities** (a survivor keeps its old asset, GUID and icon; short label in brackets):

  | Ability | Asset | Cooldown | Numbers |
  |---|---|---|---|
  | Steal (ROB) | `Snatch.asset` | 5 s | robs 5 food from every rival carrier within 5.16 m, no knockback |
  | Stun (STUN) | `WingSlam.asset` | 8 s | every rival within 5.4 m, 1.3 s |
  | Shove (PUSH) | `CluckShock.asset` | 7 s | every rival within 5.4 m, knockback force 16.2 |
  | Slow (SLOW) | `FeatherAura.asset` | 7 s | aura 6.48 m, 55% speed, 3 s |
  | Speed (FAST) | `SpeedBurst.asset` | 6 s | 1.5x for 1.5 s |
  | Jump (JUMP) | `Shadowstep.asset` | 4 s | 3x for 0.18 s, over walls; not Speedy (unchanged) |
  | Shield (SHLD) | `TurtleMode.asset` | 10 s | 3 s shell walk at 0.5x, steal-proof, unkillable and immune to stun/slow/root/shove (the Slow aura too); second press locks 2 s |
  | Hide (HIDE) | `Invisibility.asset` | 8 s | 4 s ghost, opacity 0.2 |
  | Peck | `Peck.asset` | 0.8 s | unchanged |
  | Quick Drop (DROP) | `QuickDrop.asset` | 12 s | 4x deposit rate for 2 s, Speedy only (unchanged) |
  | Death Mark (EXEC) | `MarkKill.asset` | 5 s | unchanged; its stun now comes from the generic Stun (1.3 s) instead of Ambush |

  Reach is +20% over the previous base (Steal 4.3 -> 5.16 m, Stun/Shove 4.5 -> 5.4 m, Slow 5.4 -> 6.48 m). Steal lost its knockback and its 3 s cooldown became 5 s. **Retired** (`Retired` flag, out of the registry and every kit, asset and code kept, like Egg Shell): Scrap, Dive Bomb, Sneaky Steal, Ambush, Belly Flop, Ground Quake, Headbutt, Roll & Push, Dust Kick, Feather Trap, Sticky Egg (`RootEggAbilitySO`), Smoke Roost, Ruffle, Feint, Immovable, Spine Coat, Doppelganger. Free-mode signatures moved to each job's survivor; `Game.unity` bot rows (Free only) and `Chicken.prefab`'s default slot no longer reference retired assets.
- **Kits** (`LoadoutMode` Fixed, from `Passives/*.asset`): Bully (Warrior) Peck, Steal, Shove, Speed. Relentless (Warrior) Peck, Stun, Shove, Speed (cooldown x0.75: Stun 6 s, Shove 5.25 s, Speed 4.5 s). Featherfoot (Speedy) Peck, Speed, Slow, Quick Drop. Slippery (Speedy) Peck, Speed, Slow, Shove. Bulwark (Fatty) Peck, Stun, Shove, Shield. Hoarder (Fatty) Peck, Shield, Slow, Steal. Spoiler (Sneaky) Death Mark, Stun, Jump, Slow. Thief (Sneaky) Steal, Hide, Jump, Shove. Per-class differences now come only from stats, `CooldownMultiplier` and the passives. Free-mode pools: 7 everyone-abilities plus Jump (Warrior, Fatty, Sneaky) or plus Quick Drop (Speedy).
- **TargetingMode switch (`24861d86`):** `MatchConfigSO.TargetingMode` (`RangeOnly` default, `MatchConfig.asset` 0; `Shaped` restores the cones: Steal 140 deg arc, Stun 120 deg cone), pushed once by `ProjectInstaller` into the static `AbilityTargeting.Mode` (ability SOs are not injected; like `HeavyProbes.Enabled`). The seam is `AbilityBaseSO`: abilities override `AuthoredAimShape` / `AuthoredAimForwardOffset` / `AuthoredAimConeAngle`, and `AimShape` / `AimForwardOffset` / `AimConeAngle` are resolved, collapsing Cone, SelfCircle, ForwardCircle, Capsule and SingleTarget to a caster SelfCircle (offset 0, 360) under RangeOnly. Placed zones, Aura, Jump and None never change; every consumer (gather, telegraph, range guides, bots, receiver bounds, aim rotation) already read the resolved values. Base walls still block every ability.
- **Shield and the zone slow (`c9e3b33f`):** Shield = Turtle Mode plus Immovable's window: the walk also calls `GrantControlImmunity(Duration)`, so the same chokepoints refuse stun, root, slow and shove. `CheckAbilityZoneSlow` now refuses a control-immune chicken too; **before, zone slows ignored immunity.** The Slow aura is the only slow left.
- **Control ceilings:** with no root and no RPC slow in the registry, `ResolveCeiling` now yields a known 0 s ceiling for those kinds and refuses every such claim at Debug level, instead of an Error per spawn and an Unknown ceiling that trusted the sender.
- **Death Mark HUD:** the Mark HUD, the touch hex and the range guide looked for `AmbushAbilitySO`; they now accept any stun (`FixedKit.EmitsStun`), the rule kit validation and the bot hunt already used.
- **Tests:** EditMode 2826/2826 passing (batch). Tests that encoded the old roster were updated (validation mechanisms run against every authored asset, retired included, or under Shaped; shipped bounds against the live registry); `ab7ee3a1` pins the roster, range-only targeting and the Shield.
- **Build/scenario:** dev-tools Windows build (`BuildWindows -cwDevTools`) succeeded. `scenario-pc.ps1 -Mode solo -Rounds 2 -Perk Assassin_Spoiler -BotPerks Warrior_Bully,Fatty_Bulwark,Speedy_Slippery` (session `Captures/session-20261105-150311`): verify.ps1 **PASS**, 2 matches, 0 errors/exceptions/invariants. Fired with hits: Steal, Stun, Shove, Slow (hits=1 each cast), plus Speed, Jump, Shield, Death Mark, Peck. Not exercised: Hide and Quick Drop (Thief/Featherfoot not in that run); no Death Mark kill landed (the 7 marks lapsed: none was stunned in the live second), so stun -> kill is only proven at the rule level (EditMode). Range-only feel needs a human session.
- **Open for Maestro:**
  - **Short labels:** ROB / STUN / PUSH / SLOW / FAST / JUMP / SHLD / HIDE are my choice; confirm or rename.
  - **Shield blocks the Slow aura** (and every other control, including stun): intended? It makes Hoarder and Bulwark untouchable for the 3 s walk plus the 2 s lock, and a shelled bird can no longer be stunned, so the D5 note about stunning a Turtle walker is obsolete.
  - **Quick Drop stays Speedy-only** (Featherfoot only, in the kits): confirm, or open it to everyone like the other ten.
  - **Descriptions are worded for RangeOnly** ("every rival within 5.4m"): under `Shaped` the text would be wrong, since the templates do not read the mode.
  - **Slow stays an aura zone** (Feather Aura: 55% while inside, 3 s) rather than a one-shot 3 s slow on everyone in range; a one-shot would be simpler to read for children.
  - **The `-AutoZone` harness has nothing to cast:** with the zone abilities retired (Feather Trap, Sticky Egg) the registry has no placed-zone ability left to cast; it needs a new target or retiring (not investigated here).
  - **Death Mark numbers not recomputed:** the walk-home band (21-29 m) and the lunge-share percentages (27% / 10%) were derived with Ambush (1.0 s, 3.6 m); with Stun (1.3 s, 5.4 m) the Spoiler's lunge is Jump 6.56 m + 5.4 m = 11.96 m. Needs the mechanics-designer's Monte Carlo again.
- **Protocol:** unchanged; the old shapes and retired abilities are still in the build, so keep all peers on one SHA.

---

## 🛠 2026-11-04 (later) - Death Mark: 3 s arm, stun live at the kill, pick away from the Assassin (`balance`, commits `012e1ba8`..`7b7aa7d7`, not merged, not pushed)

- **Why:** Maestro's rulings after the 4 s window: the arm becomes a gameplay beat, the kill needs a live stun, the pick also weighs distance to the Assassin, and the cooldowns and dash are retuned. Numbers read from `MarkKill.asset`, `Ambush.asset`, `Shadowstep.asset`, `MatchConfig.asset`. Docs updated: GDD 6.4 and 7.x tables, `docs/balance/human-test-baseline.md`, `docs/site/mechanics.html` (`index.html` has none of these numbers).
- **Arm:** `ArmSeconds` 0.6 -> **3.0**; a Kill is only possible in the last 1.0 s of the 4 s window. **Stun at the kill:** must be active when the Kill lands; a stun begun before the arm and still running counts. Ambush stun 1.0 s (0.6 s Slippery, 0.65 s Bulwark), so Ambush is timed into roughly [arm - stun, window).
- **Victim authority:** times the arm itself (verdict `NotArmed`, allowance 0.5 s) and checks its own stun records: stunned when the Kill lands or within one capped network latency (0.15-0.5 s), verdict `NotStunned` (`7b7aa7d7`). Risk: a remote honest press in the last ~RTT of a stun can be refused; watch for `NotStunned` Warn lines in playtests (fix would be a one-tick slack).
- **Pick:** score `roll * w * w * a`; w = distance to own base / 61.7 m span (0..1); a = 0.25 + 0.75 * clamp01(distance to the Assassin / 20.6 m). A rival next to him keeps a quarter weight. Last-mark exclusion and the all-zero uniform fallback unchanged. Monte Carlo (mechanics-designer): marks starting inside the 10.2 m lunge fall from 40% to 27% (Assassin camping the centre) and from 15% to 10% (roaming).
- **Cooldowns:** GO 4 s and miss 5 s unchanged; after a kill 15 -> **10 s**. At most 3 kills per 45 s round (press 4, kill 7.3, press 17.3, kill 20.6, press 30.6, kill 33.9; a 4th press at 43.9 cannot arm before 45 s); any miss costs 9 s. **Ambush** cooldown 10 -> **8 s** (data only; above the 4 s window, so never a second stun in one hunt). **Shadowstep** duration 0.25 -> **0.18 s**: dash 6.56 m, lunge with Ambush 10.2 m; with Underdog Surge 9.19 m, under the 9.85 m two-arm gap, so it no longer crosses two pinwheel arms.
- **Feedback (the arm reads for every role):** victim clock pill "LIVE IN 3/2/1" then a red "LIVE 1s" that pops and pulses; Assassin hunt marker shows a countdown digit until the arm and KILL stays dark until then; the standings skull turns red and pulses at the arm for everyone, observers included; a sting plays at the arm for each role. **Bot:** casts its stun only when it will still run 0.25 s past the arm.
- **Tests:** EditMode 2781/2781 passing (batch, `unity test`).
- **Open for Maestro:**
  - **D4 ruled 2026-11-04 (BL-120): for now the Assassin wins by spoiling** (annoy rivals so nobody reaches 40, then the no-winner Spoiler bonus). `ExecuteBounty` stays 5; raising it to 8 is on hold until human testing. The finding behind it: the Assassin earns from executes only (victim cargo plus `ExecuteBounty` 5, x2 on the leader only during the rare LeaderBounty event). `MatchConfig.SpoilerBounty` 15 is read by no code; what is paid is `Spoiler.asset` BonusFood 15 at timer expiry with no winner. Mean victim cargo about 5.7: 3 banked kills about 32 food (8 short of 40), 2 kills plus Spoiler 15 about 36.5, 2 kills alone about 21.5. Unruled lever: `ExecuteBounty` 5 -> 8 makes 3 kills about 41. No instant-win rule added.
  - **D5 shells (recorded, unchanged):** a stun lands on a Turtle-walking chicken but it still cannot be executed (steal-proof = shelled); Turtle's lock and Immovable are control-immune, so no stun lands. Hoarder and Bulwark can cover the whole kill span with one well-timed button.
  - **Walk home is safe:** with a 3 s arm, a victim within about 21-29 m of home (class and stun length dependent) who walks home is safe: about 29-36% of marks. Intended?
  - **Pick reading:** please confirm the "inverse" reading of the Assassin-distance factor (far from the Assassin is favoured, a close rival keeps a quarter weight).
  - **PC scenario run (2026-11-04, dev-tools build of c75212c):** `Captures/session-20261104-203937`, solo, 3 rounds, Assassin_Spoiler + bots Assassin_Spoiler / Fatty_Hoarder / Speedy_Slippery, verify PASS. 7 executes, 0 refusals; every victim-side accept at 2.97-3.75 s into the mark (arm 3.0, allowance 0.5) with "stunned now". Log quirk: the Assassin's "Kill pressed" line is written after the transfer, so it shows the victim Free/Slowed. Builds/ now holds release Windows (21:43) and APK (21:27) of c75212c for the human test.
- **Deferred, unchanged:** D6 Bully, D8 Smoke Roost, D9 bounty bag on kill, D10 Invisibility.
- **Protocol:** not re-audited in this doc pass; the arm timing and the pick differ in behaviour, so keep all peers on one SHA.

---

## 🛠 2026-11-04 - Mark window 4 s, far-from-home weighted pick, Assassins can be stolen from (`balance`, not merged, not pushed)

- **Why:** Maestro's playtest: a 7 s mark left the victim time to walk home. He wants the Assassin to rush and the victim to choose; the pick should favour birds far from home; an Assassin carrying food must be stealable.
- **Mark window 4 s** (`MarkKill.asset` `WindowSeconds`, fallback `AssassinExecute.WindowDuration`). Arm floor stays 0.6 s, so 3.4 s to stun and kill. Everything else coupled to the window reads it from the asset or works in fractions (marker ring, MatchTopBar clock, end fade, bots' hunt, `ExecuteRules` evidence windows); only the harness hold in `AutoTestDriver.Mark` (1.5 s -> 0.4 s) needed changing. Sneaky 12.15 m/s walks 41.3 m in 3.4 s (48.6 m in 4 s); one Shadowstep adds 6.1 m: 47.4 m / 54.7 m.
- **Weighted pick:** `MarkPickRules.PickWeighted`: score `roll * w * w`, `w` = planar distance to the candidate's own base over `PlayerBase.BaseSpan()` (longest base-to-base distance = the diagonal, 61.7 m, read from the live bases), clamped 0..1; highest wins; all-zero falls back to a uniform pick; the last mark is still removed by `Filter` (unless the only rival); out-of-play rivals are not candidates. Rolls come from `UnityEngine.Random` on the Assassin's authority; every pick is logged at Debug (`Mark pick: ... w= score= -> #n`). Death Mark text: "Marks a rival, likelier far from home."
- **Assassin steal root cause:** an execute pays the loot and the bounty into `ChickenCargo.BountyBag`, but every steal read only `Cargo`: the target filters of Snatch, Sneaky Steal, Scrap and Roll Trample (`cargo.Cargo > 0f`), the Spine Coat clamp (`ChickenController` collision steal), the bots' prey value (`Fraction`) and `RPC_DrainStolen` itself (`Cargo <= 0f` returned "empty load"). A loaded Assassin looked empty. Now `StealRules.Stealable` (cargo + bag) and `SplitDrain` (beak first, then bag) are the one rule; the steal log line names both classes and the beak/bag split. Peck is not a steal (it takes from a pile). An executed victim still keeps its own bag (`ClearForRespawn`), unchanged.
- **Gate (dev-tools Windows player, then production):** EditMode 2719/2719 in batch (one earlier full run had the live-render test `MarkScreenEffectTests.RealRender_...("PC")` fail, it passed alone and in the rerun). Matrix PASS x6, 0 INVARIANT / ERROR / `rejected` / base-intrusion in all: solo Spoiler; solo with a Spoiler bot (3 executes, 1.8 s / 3.0 s / 3.5 s after the mark); shared2 + `-cw_markshots` (1 cross-peer execute 1.7 s after the mark); shared4; hostleave; solo with Spoiler + Thief + Bully bots and a Bully human (Assassins stolen from 9 times, 3 of them out of the bounty bag, e.g. `Stolen: -9.20 (beak 0.00, bag 9.20) from ... [Assassin]`). Production `Cluck Wars/Build/All` (batch): Windows OK 225.2 MB `Builds/Windows/CluckWars.exe`, Android OK 1720.3 MB `Builds/Android/CluckWars-1.0.apk` (sha aa4ec3f+dirty, devtools=0). The matrix ran on the dev-tools Windows player built from the same commit plus the harness change.
- **Thieves can be stolen from (Maestro, same day):** audited, nothing blocked it. No class, passive, stealth (Invisibility is alpha only, no targeting gate), decoy or capacity rule is in `WouldAffect`, the four steal filters or the bots' prey scan; the Thief passive changes only the steal multiplier. Pinned by `StealFromThiefTests` (8 tests, passed first time). The steal log now reads `[Class/Spec]` for victim and thief. Proof run, solo `-Rounds 4 -Perk Warrior_Bully -BotPerks Assassin_Thief,Warrior_Bully,Assassin_Thief`: `Stolen: -4,20 (beak 4,20, bag 0,00) from ... [Assassin/Assassin_Thief] by ... [Warrior/Warrior_Bully]`, `Stolen: -8,00 (beak 8,00, bag 0,00) from ... [Assassin/Assassin_Thief] by ... [Assassin/Assassin_Thief]`; 0 INVARIANT / ERROR / rejected. Design question left open: Invisibility does not hide a Thief from targeting (it never did); if Maestro wants it to, that is a new rule.
- **Protocol: unchanged** (no `[Networked]` field or RPC signature changed). Mixed SHAs still not supported (steal behaviour and the pick differ).
- **Open:** a 4 s mark against a far-picked target is rarely finished by bots (3 of 16 marks in the solo-bots run): is that the intended rush, or does the kit need help? `docs/balance/assassin-kit-4s-proposal.md` (`e9cf36d1`, design only) recommends Option B (arm 1.0 s with stuns that must start after it, Ambush refreshed by the Mark press); nothing built until Maestro agrees. Open: an executed Assassin keeps its own bounty bag (execute takes cargo only, `ClearForRespawn`), so a kill on a loaded Assassin does not take his bag. The pick log names chickens `Chicken(Clone)`; not improved. Watch list: `docs/balance/human-test-baseline.md`.

---

## 🛠 2026-11-03 - Death Mark feedback redesign + Maestro's balance rulings on `balance` (not merged, not pushed)

- **Gate at `2399f89b`:** EditMode 2694/2694 in batch; dev-tools Windows player; matrix 7/7 PASS on the final dev build (solo Hoarder, solo Spoiler, shared2, shared4 x2, hostleave, plus shared2 with `-cw_markshots`): 0 INVARIANT, 0 ERROR, 0 `rejected RPC`, 0 base-intrusion; 15 executes landed (7 bot kills in solo, 8 cross-peer in shared2), every one followed ~3 s later by `Execute respawn ... dist_to_corner=0.00 cargo=0.00` with cooldowns still running; production Windows + Android built for the human test (`Builds/`). Screenshots of every mark state at 960x540, 1920x1080, 540x960 and 1080x2400 (touch HUD): `-cw_markshots`, run by the scratch `shots.ps1` wrapper over `scenario-pc.ps1`. Not proven: anything on a phone, the stings' feel (placeholders), a Hauler bot ever locking in a real match.
- **Feedback (all local, read from replicated state; numbers in `FeedbackTuning`).** Pure `Visuals/MarkPresentationModel` (roles, draw, hysteresis, end-of-mark fade, replay guard over the last 4 marks) fed by `Visuals/MarkFeedback`; `UI/MarkHudController` + `Assets/UI/MarkHud.uxml/.uss` (UIDocument sort 85, `MarkHudUI` in Game.unity) for the hunt marker and the victim's hunter badge; `UI/MarkerPlacement` (above the plate, else under the feet, else the free side; edge pin only off screen); standings skull, draw highlight, MARKED! toast and mark clock in MatchTopBar; KILL / lit hexes in TouchControls (KILL scale x1.15 cap, tested). Victim mood: `MarkScreenEffect` + `MarkScreenFeature` (render-graph pass on PC and Mobile renderers, zero cost when idle, Mobile post stays off), `CWMarkMood.shader`. Removed: the MatchHud banner, chevrons, rings, magenta arrow, `mark.*` banner strings. Stings: four `AudioRegistrySO` slots, **placeholder clips** (`docs/audio/death-mark-cues.md`). Glyph: `Glyph_Skull.png`.
- **Rules (each its own commit):** Death Mark opens each round on a **4 s** cooldown (`RoundStartCooldownSeconds`, applied every intro tick on the authority); mark lasts **7 s**; a **shelled (steal-proof) chicken cannot be executed** (`ExecuteRules.CanBeExecuted`, caster gate + silent receiver refusal, race refunds the Kill cooldown and restores the mark); an executed chicken is **out 3 s then respawns at its own base** with no cargo, cooldowns running (`RemovalSeconds`, round-reset teleport, "BACK IN!"); **Turtle Mode absorbs Egg Shell** (walk 3 s at 0.5x, press again to lock up to 2 s, cooldown 10 s from the first press; `AcceptsPressWhileActive`); Egg Shell retired (out of the registry, asset and SO kept, `Retired` flag); Shadowstep 0.25 s / 4 s (Maestro's commit `9c6e8eb8`). No isolation anywhere (docs only; code already had none).
- **Bot fix (pre-existing):** a Spoiler bot never pressed Kill: the one-at-a-time gate refused it while its own Ambush (1 s run = the stun) was active. `AbilityBaseSO.BotIgnoresOneAtATime` (Death Mark only).
- **Diagnostics:** the round-start `cooldowns-zero` invariant expects Death Mark's opening cooldown; a proxy (which cannot see a remote loadout) accepts either nothing or the opening cooldown on any slot.
- **Protocol: CHANGED.** New RPC `AssassinExecute.RPC_RefundShelledKill`; `RPC_ExecuteRemoval` is bounded by the attacker's `RemovalSeconds` (3 s), so an older receiver (2 s bound) refuses this build's kills. **All peers must run one SHA.** No `[Networked]` field added or removed.
- **Rebasing `develop`:** progression's `ability.egg_shell` unlock key must be dropped or remapped (Egg Shell is out of the registry). *(2026-11-30: settled by the merge, see "Progression on develop" at the top; the ramp carries no ability keys now.)*
- **Open (Maestro):** BL-119 Featherfoot + Quick Drop; Free-mode pools are now Warrior 6, Speedy 6, Fatty 7, Assassin 7 (`EveryClass_HasEnoughLegalAbilities` relaxed from +4 to +3); Shadowstep with Underdog Surge (x1.4, about 12.8 m) can still cross two pinwheel arms (closest pair 9.85 m), and 9.1 m can cross an arm plus a pile (7.66 m) - 0.18 s, or no Underdog on Shadowstep, would close it; a marked Assassin who places his own mark sees his own hunt, not the victim darkness (one mark per viewer). Watch list: `docs/balance/human-test-baseline.md`.

---

## 🛠 2026-10-31 - Spec v2 on `balance`: walls stop abilities, Death Mark is global, the mark can be seen (not merged, not pushed)

- **Gate at `82d107bc`:** EditMode 2596/2596 in batch; dev-tools Windows + Android built; `scenario-pc.ps1` + `verify.ps1` 12/12 PASS (8 solo runs, one per specialization, plus shared2, shared4 x2, hostleave): 0 INVARIANT, 0 `rejected RPC`, 0 `base-intrusion`, all 8 kits logged `Kit equip` with 4 slots, one execute landed across peers in shared4. Not proven: the walled-race no-ops (no such race occurred), hold-to-aim by hand, anything on a phone. `-AutoZone` / `-AutoAura` not run. Decision open: BL-119.
- **Base wall, abilities:** `BaseWallRules` + `PlayerBase.WallBetween`, asked in `AbilityBaseSO.WouldAffect`, so previews, telegraphs, IsUsable, bots and the press agree. Zones test centre against victim (scan, slow, confirmation). "Inside" stops 5 cm short of the keep-out radius, so a clamped rival never flickers. Receivers treat a wall as a legal no-op, or a refund for a steal, never a rejected RPC.
- **Root claim rule:** a root lands only if a zone of the caster passing every evidence filter contains the victim at a recorded sample and is on the same side of every wall as both that sample and the victim's current position; a claim with vouching evidence otherwise is a silent no-op, and one without is judged on reach and the caster-to-victim wall. Three review passes; `ScanRootZonesOf` / `AddRootZone` are the one loop.
- **Execute receivers:** both halves judge evidence, range, wall in that order. Stun evidence is latency + 0.5 s, not the mark window. The bounty moved to the kill report, so a refused kill pays nothing; the press still spends the 15 s cooldown.
- **Death Mark:** random living rival anywhere, never the last mark unless it is the only rival, 12 s, arm 0.6 s (a replication floor, not a gameplay beat), KillRange 8 m, KillReady only while the target is stunned. Cold trail, home breaks the mark, mark range and isolation are deleted. Bots hunt the mark; a bot holding only a bounty bag now walks it home.
- **Feedback:** `Visuals/MarkFeedback`, `MatchHud` banner, `RivalIndicator` mark arrow (x2.2, never offered to the floor ring). Seen in real captures at 960x540 and 540x960, GEAR UP Fixed too.
- **Sneaky Steal:** 10 s per victim (`SameVictimCooldownSeconds`, `TargetCooldowns`), through the shared filter.
- **Hold-to-aim:** a held ability no longer stops the chicken. An explicit aim faces the bird while it strafes; on one stick moving is how you aim. Not played by hand yet.
- **Matrix:** `Invariant FAIL base-intrusion`, `Kit equip` lines, merge.ps1 INVARIANT rules, selftest fixture. A session has 4 seats, so all 8 kits need several runs (`-Perk`, `-BotPerks`). Dev: `-cw_markshots`.
- **Protocol: unchanged** (no `[Networked]` added or removed). `RemovalVerdict` gained a value (local only). All peers still one SHA: behaviour differs across this branch. Mixed-SHA consequence: the execute bounty moved to `RPC_CreditKill`, so an Assassin on this build against a victim on an older one still gets it, while an older Assassin pays at the press and a newer victim can refuse the kill.
- **Open:** Featherfoot + Quick Drop still fails the band (below): Maestro decides (BL-119). Gate results above.

---

## 🛠 2026-10-31 - Fixed-kits balance baseline on branch `balance` (not merged, not pushed)

- **Why:** free picking cannot be balanced by hand. `MatchConfigSO.LoadoutMode` ships **Fixed**; Free keeps the old loadout resolution, one switch away; the walls, the mark and the hold-to-aim fix apply in both modes. Baseline, not definitive: kits and rule numbers are all data. Kits, rule numbers and the watch list: `docs/balance/human-test-baseline.md`.
- **Kits:** serialized on each passive (`PassiveAbilitySO.Kit`), resolved by pure `Gameplay/FixedKit` for `MatchBootstrapper.ResolveLegalLoadout` (players and bots), `MenuUiController` GEAR UP and `LastSetupResolver`. A malformed kit is an Error naming the passive, then the Free path. One validator (`FixedKit.ValidateRoster`) behind the data-integrity tests and the Balance Editor's new kits panel, which also edits kits.
- **Bots:** `FixedKit.RollBotLineup` from `SoloCornerSeed`, so THE COOP shows what spawns: distinct classes, all 8 specs reachable, scene `_botLoadouts` untouched for Free only. A bot's name now follows its class, not its seat (`lobby.bot.4` IronComb is new: a rolled Warrior had no name).
- **Execute bug found and fixed:** the Mark press charged the slot's 5 s cooldown, equal to the 5 s window, so the Kill press was refused for the mark's whole life and the execute could not land. The Mark branch now frees the slot. `AssassinExecute.SlotIndex` is derived from the slot holding Death Mark. Spoiler bots follow a mark through (`BotTactics.NextMarkStep`): hold the stun while arming, stun, Kill.
- **Ruffle** 1.3x / 2 s / cd 6. **Rename (display only):** class Sneaky, specs Assassin and Thief. `Classes/Assassin.asset` `DisplayName` deliberately stays "Assassin": no player sees it and `SctTargets` + the Oracle tests key on it.
- **Anti-chase (superseded by spec v2, above):** cold trail (`ColdTrail<T>`, 15 s) and home breaks the mark, both through `MarkKillAbilitySO.ExtraTargetFilter`. Execute numbers moved to `MarkKill.asset`, unchanged; every peer reads the one asset, so the CW-230 receiver bounds follow them. No new `[Networked]`; a proxy fails open.
- **Base wall:** `BaseKeepOutRules` + `ChickenController.IAfterTick`, each authority clamps itself after every FixedUpdateNetwork and before NetworkTransform captures (verified in Fusion's IL: capture is in `BeforeCopyPreviousState` / `AfterAllTicks`, `StepSimulation` runs those after the tick). `CharacterController.Move`, so no shove through fences. Jumps are teleports, so landings resolve on the landing tick. Skipped while unsticking. **No NavMesh areas:** the NavMesh is baked into binary `Map.unity`, so per-corner areas would force a re-bake of the art scene; bots use `BaseKeepOutRules.SteerAround` (tangent detour) and a target inside a rival wall resolves to just outside. The auto-play harness bird has its own unstick and can lean on a wall while hunting a rival at home.
- **Protocol: unchanged.** No `[Networked]` field added or removed, no new NetworkBehaviour, no prefab re-bake. All peers should still run one SHA: the wall is an authority-local rule. (The cold trail was later removed by spec v2.)
- **Oracle:** naked targets did not move. New opt-in deposit burst on `OracleChicken`. **Featherfoot with Quick Drop = 28.35 s / 4 trips on all four seats, 0.15 s under the 28.5 floor of the +-1.5 s band: it FAILS the SCT test.** Two presses is the maximum the cooldown allows, so this is its best case. Nothing tuned, no tolerance moved, not declared in `SpecSctTargets`; `BalanceOracleTests.RealMap_FeatherfootWithQuickDrop_IsPinnedAtItsMeasuredRun` pins the number. **Maestro decides.**
- **Harness:** `-cw_perk <Subclass>`, `-cw_botperks a,-,c`; `scenario-pc.ps1 -Perk / -BotPerks`; `-AutoZone` and `-AutoAura` now ask for Fatty_Hoarder / Speedy_Featherfoot.
- **Docs:** GDD 6.4 + 7.1, `docs/site/mechanics.html` (numbers from the assets; the site is **NOT republished**), `docs/balance/human-test-baseline.md`. BL-116 (execute live) now has a real path to test.
- **Gate:** EditMode 2556/2556 at the time; spec v2 ended at 2594/2594 in batch; player scripts compile for Windows and Android, production and dev tools. **Not run:** builds, matrix scenarios, autozone/autoaura, GEAR UP screenshots (no Editor: portrait and landscape are unseen; `-cw_menushots gear`). PICK YOUR BIRD hides the two-chip starter row in Fixed. No Maestro prefab wiring needed.

---

## ✅ 2026-10-30 - Unity plugin + Unity CLI Pipeline adopted alongside the MCP (merged to `main`, `c9f0cb63`)

- Installed `unity@unity-agent-plugin` 0.1.8-beta (user scope; skills only, no MCP). `com.unity.pipeline` 0.9.1-exp.1 is in the manifest; Editor 6000.3.14f1 connects on port 7800 alongside the `ai-game-developer` MCP with no conflict. **Decision (Maestro): use both** - MCP for live-Editor work, plugin skills for UI Toolkit / URP, CLI/Pipeline for build / Project Auditor / batch / CI.
- Verified through `unity command`: game-view screenshot, `script eval`, console, play mode, asset/GameObject/component reads, EditMode run. In the live Editor 1-2 tests failed (`Phase8ChunkD1Tests.FullMound_AtTheMatchCamera_Mobile_centre_...`, a render test; hue 200 vs gold 45). **Confirmed not caused by the package:** in batch mode (`unity test`) with the package the test passes alone and the full EditMode suite is 2476/2476. It is Editor-state dependent when run inside a live Editor session.
- Staying on Unity 6000.3. When-to-use rules: `CLAUDE.md` "Tools in scope".

---

## ✅ 2026-10-30 - App icon + branding (company/product name "Cluck Wars")

- Icon art (Warrior rooster on gold sunburst) in `Assets/_Game/Art/AppIcon/`: `Icon_Background` + `Icon_Foreground` (Android adaptive, chicken in the inner 64% safe zone), `Icon_Round`, `Icon_Legacy`, `Icon_Default` (Windows exe/taskbar). Generated by script from `Hero_warrior_idle.png`; all Android slots (adaptive/round/legacy) filled in `ProjectSettings.asset`.
- `companyName` DefaultCompany -> `Cluck Wars`, `productName` CluckWars -> `Cluck Wars` (Android label, window title). **Moves `Application.persistentDataPath`**: old LocalLow saves/PlayerPrefs do not carry over.
- Guard: `BuildGuardsTests.ProjectSettings_BrandingAndIconsAreSet`. Rebuilt `Builds/Android/CluckWars-1.0.apk`; icon not yet seen on the Pixel (phone was offline).
- Unity splash screen left on (needs Pro); iOS icons not set (iOS export off).

---

## ✅ 2026-10-30 - Unity MCP 1.5.0 / add-ons 2.0.2 reinstalled after a crashed install; UPM packages bumped (`f528d038`)

- Crashed install had dropped core `com.ivanmurzak.unity.mcp` from the manifest and left `UNITY_MCP_DEPS_8` + old NuGet DLLs. Fix order: strip the 3 add-ons, run Unity once so core's resolver restores `Assets/Plugins/NuGet`, re-add add-ons, set `UNITY_MCP_DEPS_17`. Setting DEPS_17 first fails (CS0234 `ToolTextEscaping`).
- Also bumped: collab-proxy, ide.rider, ide.visualstudio, inputsystem 1.20.1, services.authentication/core/multiplayer, timeline, visualscripting, ai.navigation. Left alone: ai.assistant (pre-release), URP, test-framework.
- Verified: headless compile clean, EditMode 2475 (the 7 render tests fail only under `-nographics`; 21/21 with a GPU), Play mode on Bootstrap clean. Not run: matrix / device builds.
- **MCP 2.0 removed most tools** (`scene-*`, `gameobject-*`, `assets-*`, `editor-application-*`, `console-get-logs`); use `script-execute` or RQL. Agent/skill text that names the old tools is stale.

## 🌐 2026-11-03 - project site (`docs/site/`) phone layout

- Site-only change, no game code. On screens up to 720 px the Home / Mechanics / Tech / GitHub nav becomes a bottom tab bar; the mechanics contents list (moved just outside `.hero` so it can stick) and a contents row built from the Tech page's headings (long headings carry a short `data-short` chip label) stay pinned at the top and mark the section in view; wide tables fade on the side that still has content and become focusable while they scroll; body text, labels and code are at least 12 px; nav, chips, buttons, calculator inputs and footer links are at least 44 px tall; `viewport-fit=cover` so the safe-area padding applies on iPhones.
- New `docs/site/phone.js` (no dependencies, shared with the Saint Manick and cvkit sites). Desktop and tablet renders (1280 and 800 px) are pixel-identical to before. No numbers changed, so the compendium Artifact does not need republishing for this.

---

## ✅ 2026-10-24 - everything on `develop`, tested; progression rebased (review pending)

- **`develop`** carries the 2026-10-21..23 backlog (WP0-WP9, effect types, portrait/landscape, floor-ring arrows as the default, Doppelganger/Root Egg/Execute hardening, CW-233 corners). Pushed `654cd39`; gate: EditMode 2473/2473, production + dev-tools builds, matrix solo / shared2 / shared4 x2 / hostleave x2 / AutoZone / AutoAura x2 all PASS (0 rejected RPCs), orientation capture 5/5 sizes. The older "working tree ... NOT yet run in Unity" headings below were all superseded by that gate; they are history, not open items.
- **Follow-up hardening, on `develop` after that push:** a recent-position sample recorded before this peer first saw a Root zone can no longer vouch for it (`ControlClaimRules.SampleCountsForZone`, gated in `AbilityZone.ContainsRootOf` for live and recently despawned zones). EditMode 2475/2475.
- **`feature/progression`** was rebased onto `develop` and force-pushed (PR #1 head `cfd153ee`; pre-rebase tip kept as local tag `backup/progression-pre-rebase-2026-10-23`). Ported onto the redesigned menus: identity strip + PROFILE button, class-tile mastery rings and ramp lock badges, lobby daily-task card, results-panel Grain line; steal events route through `CreditStealAndDrain`. EditMode 2719/2719, both builds, matrix 9/9 PASS, orientation 5/5 (main/settings/disconnect menus only). **Not reviewed:** the progression UI placement and look (class tiles, daily-task card, portrait), the Assassin execute announcement live, and the `STATE.md` text merged from that branch. The test harness bypasses the ramp (dev tools only) and gives each scenario client its own journal (`-progressionDir`).
- **Still open:** real-device checks (Pixel, notch, rotation, CW-218 on Android, thumb reach), CW-040 scarecrow scene move (rule-only), CW-232 Doppelganger fidelity, 9:21 phones (746 px) just outside the portrait hex grid, floor arrows hidden by fences/props, desktop status strip in portrait, WP5 Periodic effects deferred, CW-053/057/058 human playtest.

---

## 🛠 WP9 portrait menus + overlays (spec 1.2-1.4, 1.6; decisions C7/C8) - working tree, compiled outside Unity (runtime + editor, 0 errors), USS-text tests run in a shim harness (11/11), pure probe tests in the harness, selftest.ps1 green, NOT yet run in Unity / capture matrix
- **USS, portrait = overrides only** (`CluckWarsTheme.uss` new PORTRAIT block; the WP6 `.layout--portrait` narrow twins are deleted): shared header (HOME left 16 / 168 px, ribbon centred in the rest, ribbon title 44 px); main menu (title 96 px, subtitle 30 px, cast 2x2 at 160 px art / 180 when `--tall`, actions full width max 820, HOST/JOIN stacked with 20 px gaps, every action >= 132 px, padding-top 140 clears the gear); Settings sheet full width, CLOSE in flow beside the ribbon; disconnect sheet full width, headline 38 px, buttons stacked 20 px apart; PICK YOUR BIRD tiles one row of four (260 tall, name 32 px / 0 tracking) and the hero a column (stage flex with the figure laid out in % of it, text below at natural height); GEAR UP slots 2x2 (48 px row gap for the NEXT caret), deck groups stacked, cards three per row 215-240 px, READY full width under the details; COOP seats 2x2, bottom bar a column (pill / invite, READY!-or-join centre >= 96, START full width). `MatchOverlays.uss`: results a column (board min-width 0, rows 200 px name column, actions >= 124, win ribbon 48 px), LEAVE / session-end panels full width (LEAVE planks stacked), waiting room CHANGE BIRD + START side by side on 9:16, stacked when `--tall`. `GetReadyCard.uss`: portrait plate 144 px / 72 px label (~680 px wide); the short-landscape plate rule is now `#GetReadyCard`-scoped (menu card only).
- **UXML (one structural change, C7):** `CharacterSelect.uxml` wraps `#Deck` in `ScrollView #DeckScroll` (`.cw-deck-scroll`: no grow / no shrink in landscape = exactly the deck height, never scrolls; portrait shrinks, scrollers hidden). `MenuUiController` scrolls a focused card into view (pad / keyboard).
- **Shape classes on the overlays:** new `LayoutClasses.BindAll(measured, targets...)`; `MatchOverlaysController` binds `#LobbyOverlay`, `#MatchEndOverlay`, `#LeaveSheet`, `#SessionEndOverlay`, `#IntroGetReady` from the always-visible root (no one-frame wrong layout on show). No landscape rule keys on them except the waiting room's existing ones.
- **Landscape: pure gutter tweaks for U2 (>= 19 px between targets):** class tiles margin 7 -> 10, perk badges 12 -> 20, deck cards 5 -> 10, slot boxes 8 -> 10, SHARE/COPY 10 -> 20, short-panel PLAY SOLO -> HOST/JOIN 14 -> 16; EMPTY slot label margin-left 8 (clear of the number badge, U1). Results BACK TO LOBBY: `.cw-me-action`'s 20 px padding never applied (lost to `.cw-btn`); now `.cw-me-actions .cw-me-action` (U3 288 > 286 fixed, label still centred). Not changed: 4:3 wrapped deck rows (12 px vertical), landscape waiting room CHANGE BIRD/START 18 px and its 6 px SHARE/COPY (overlay scope).
- **Probe (what is on screen; thresholds unchanged):** (1) a near-opaque layer (bg alpha x opacity >= 0.8) covering the whole safe area hides what was painted before it (the page under the Settings / disconnect scrim was most of those pages' offenders); (2) a wrapping label whose one-line width fits is never U3 (the seat class / solo hint "wrap at exactly my own width" artefact; renders on one line); (3) inside a ScrollView only the viewport part is judged and a cut target's size is not.
- **Gate:** `merge.ps1` new category **UIMENU** (one finding per source and `-cw_menushots` page with offenders); `verify.ps1 -RequireMenuClean` fails on it (off by default; turn it on in scenario/capture runs once a capture is clean). selftest asserts both.
- **Tests:** new `MenuPortraitLayoutTests` (11: landscape gutters, results padding, header/main/sheets/class/gear/coop/results/GET READY portrait rules + width budgets at 746 px, BindAll wiring); `UiLayoutRulesTests` (wrapped-text one-line rule, occluder, viewport clip + probe wiring); `LayoutClassesTests` (BindAll, BindAll call string, twins-gone test replaces the two S0 twin tests).
- **Outstanding:** EditMode in Unity; `capture_orientation.py` at 540x960, 540x1200 (and 960x540 / 2400x1080 for landscape no-regression) + look at every menu-*.png; results / leave / waiting room portrait have no capture driver yet (check by hand); then decide `-RequireMenuClean`. No Maestro prefab wiring.

## 🛠 Floor-ring rival arrows = PRODUCTION DEFAULT (decision 2a) + landscape top band 290 px (decision 1a), Maestro 2026-10-23 - pass 1 `808e863`, pass 2 `e0eef17`, pass 3/4 `417d5eb` (painted, verified on screen session-20261022-1814..1818); PASS 5 in the working tree, compiled outside Unity (runtime + editor, 0 errors), pure tests run in a harness, NOT yet run in Unity
- **Pass 5 (decisions 1a + 2a):** (1a) `HudControlZones.LandscapeTopBandIncludesFade` = **false**: the landscape info zone is 290 px (the 40 px fade excluded, as portrait); `-cw_band 290|330` stays as the dev comparison; `Phase8ChunkDRivalArrowTests.LandscapeTopBand_*` pins it. Effect on the floor ring: landscape radius 16:9 3.48 -> **4.15 m**, 20:9 2.84 -> **3.58 m** (portrait 4.48 unchanged, 4:3 touch tablet 3.70 still bound by the hexes). (2a) the floor arrows are on in EVERY build: `FloorArrowsActive(devTools, edge) = !(devTools && edge)`, so production has no switch and `-cw_edgearrows` only bites with dev tools; the one instance is created by the first `RivalIndicator.Awake` of the first match (`FloorRivalArrows.EnsureForMatch`, Play only, before any LateUpdate offer; the dev AfterSceneLoad bootstrap is gone). Edge chevrons stay as the fallback for any rival the ring declines and for `-cw_edgearrows`. Material: lower-risk option chosen, no ProjectSettings change: `TelegraphShapes.SharedUnlitSpriteMaterial` keeps URP Sprite-Unlit-Default where it is loaded (Editor) and in a player uses Sprites/Default, the telegraphs' material and what pass 3 was verified with on screen; the missing URP shader is now one Info (was a Warn). Docs: ART.md (rival markers), TEST_STRATEGY §5, scenario-pc help. Outstanding: EditMode in Unity; a solo/shared4 capture at 960x540 + 1080x2400 to confirm the ring and the 290 px band; occlusion by fences/props still open.
- **Pass 4 (dev default + bolder paint):** dev-tools builds (`DevTools.Available`, Editor included) now show the floor arrows by default: `FloorRivalArrows.CreateForDevBuilds` ([RuntimeInitializeOnLoadMethod AfterSceneLoad]) creates the instance with or without any `-cw_*` key; `-cw_edgearrows` (new AutoTestConfig `EdgeArrowsKey`, applied by `AutoTestDriver` after its dev-tools gate as `FloorRivalArrows.EdgeArrowsRequested`) switches back to the chevrons; `-cw_floorarrows` still parses (explicit default; with both, edge wins + a Warn). Gate: `FloorArrowsActive(devTools, edgeRequested) = devTools && !edgeRequested` - production (no dev tools) never creates anything, edge chevrons exactly as before. Startup line `AutoTest arrows=floor|edge`. Look (the 960x540 floor3 shot read as thin darts next to the ring): length 1.45 -> 1.7 m near, 1.1 -> 1.3 m far (+17 %), width ratio 0.8 -> 0.85 (near width 1.16 -> 1.45 m, +25 %), tail notch 0.3 -> 0.25 (fuller body), ring alpha 0.55 -> 0.62; arc spacing follows (1.66 m: ~21 deg at 4.48 m, ~34 deg at 2.84 m; tails still never touch). Radius rule unchanged.
- **Pass 3 (Maestro on pass 2: "painted on the floor", edge cases later):** ring + arrows are flat MESHES in world XZ just above the floor (ring y +0.005, arrows +0.012, sorting 2/3), one paint family through `TelegraphShapes.SharedUnlitSpriteMaterial` (vertex colour). Each arrow is a chevron decal, tail centred ON the ring line at the bearing, tip outward, rotation = yaw about world up only (`Quaternion.Euler(0, bearing, 0)`), natural foreshortening like the ring (pass-2 1/sin(pitch) stretch and all screen-space HUD/body fitting REMOVED, with `RivalIndicator` back to the hand-off only). Length 1.45 m near -> 1.1 m far (by 24 m), width 0.8 x length (1.16 -> 0.88 m), tail notch 0.3; fill = player colour at paint alpha 0.85 with a soft inner fade (core 0.7 of it, inset 0.06 of length), rim = same hue at 0.3 value, alpha 0.9, 0.055 of length (~8 cm). Ring: soft cream (1, 0.96, 0.86), alpha 0.55, 0.1 m + 2 cm soft edges, drawn only while an arrow shows. De-overlap by ring ARC: 1.16 m x 1.15 = 1.33 m between arrow centres (~17 deg at 4.48 m, ~27 deg at 2.84 m), so painted tails never touch. Kept: radius rule, dev switch, eager instance, hand-off, removed/cover/overview hiding, pooling (meshes built in Awake; per frame only transforms, vertex colours rewritten from fixed buffers on a tint change). Pass-2 notes below are history.
- **Iteration 2 (after the first A/B shots: arrows were specks, ring invisible, chevrons won):** arrows 2.0 m near -> 1.2 m far (screen metres), alpha 0.95 -> 0.75, ink outline twice the chevron's (`FloorArrowOutlineRatio` 0.05, `RivalIndicator.SharedThickChevronOutlineSprite`) at full alpha at every distance; each arrow points along the rival's real SCREEN direction and lies under a parent stretched 1 / sin(pitch) along the camera's ground-forward, so up/down arrows read as long as sideways ones; each is fitted on screen (`FloorArrowRules.FitAlongRay`: inside the frame, out of every HUD avoid zone incl. the top band and status strip, off the local bird's own body, min 0.9 m; 16:9 up-arrows get ~1.1 m between head and band). Ring 0.09 m, alpha 0.5, cool white (0.82, 0.93, 1.0), only while an arrow shows. qa: instance created eagerly when `DevRequested` is set (DontDestroyOnLoad, no first-frame loss); radius rule adds the distance to the nearest HUD control (no effect on phones; 4:3 touch tablet 3.70 m); hidden for `Combat.IsRemoved` (= IsDead) and Warn-once if Combat is missing; material is now URP's `Universal Render Pipeline/2D/Sprite-Unlit-Default` via `TelegraphShapes.SharedUnlitSpriteMaterial` (falls back to the telegraph Sprites/Default chain with a one-time Warn if a build strips it). Not warmed by `ArenaWarmupProxies` (possible first-use hitch; dev-only).
- **Off by default, dev tools only:** edge chevrons stay the shipped behaviour. `-cw_floorarrows` (AutoTestConfig `FloorArrowsKey`) is applied by `AutoTestDriver.ApplyScreenshotTools` after its `DevTools.Available` gate (`FloorRivalArrows.DevRequested`; `DevEnabled = requested && DevTools.Available`). Startup line `AutoTest floorarrows=0|1`; the component logs `Floor rival arrows ON ...` once and `Floor ring radius=<m>` on every framing change.
- **`Visuals/FloorRivalArrows`:** one scene-root object (never under a chicken, so the `ChickenVisuals` renderer scan / ghost swap never sees it), lazily created on the first offer, follows the local chicken in `LateUpdate` (order 50, after every `RivalIndicator`), pooled ring (LineRenderer) + 3 arrows (the chevron's own fill + ink-outline sprites, lying flat, pointing outward), shared `TelegraphShapes.SharedSolidLineMaterial` (Sprites/Default), own Error if it is missing, no per-frame allocation, nothing animates. Hidden (and the edge chevrons take over) while the local chicken is absent/dead, the cover is up or the warm-up overview is on.
- **`RivalIndicator`:** where it would draw a chevron (off the clear viewport or mostly under a HUD info zone, unchanged decision) it first calls `FloorRivalArrows.TryRepresent`; accepted = chevron suppressed (ring kept while under the HUD, nameplate rule unchanged). Not accepted (rival inside the ring, pool full with enemy decoys, local dead) = the chevron as before.
- **Rules (`Visuals/FloorArrowRules`, pure):** R = min(4.5, 0.8 x min(lateral half-width, clear depth up to the top HUD band, clear depth down)), floor 2 m. **Deviation from the brief (lateral only):** in landscape the top band binds, so 16:9 = 3.48 m, 20:9 = 2.84 m, 4:3 = 4.22 m; portrait 9:16 / 9:20 = 4.48 m, 9:21 = 4.29 m. Arrow on the ring at the planar bearing; size 1.0 -> 0.6 m and alpha 0.95 -> 0.55 from the ring to 24 m; angular de-overlap = sort by (bearing, key), cut at the largest gap, 1-D cluster merge, min separation = 1.2 arrow widths as an arc (~15 deg at 4.48 m). Tunables in `FeedbackTuning` (FloorArrow*).
- **Tests:** new `FloorRivalArrowsTests` (radius table per aspect, whole ring inside the clear viewport, guards, bearing -> ring point, spread fan / order independence across 0 deg / untouched when apart / cluster merge, visibility rule through `ScreenEdgeProjection.ClampToClearViewport`, monotonic size/alpha, gate inert, `-cw_floorarrows` parse, source guards: scene root, no per-frame `new`, shared material, no time-driven motion, RivalIndicator offers only after the chevron decision).
- **Outstanding:** EditMode in Unity; A/B screenshots (commands in `docs/TEST_STRATEGY.md` §5 and `scenario-pc.ps1` help) at 960x540, 1920x1080, 540x960, 1080x2400; Maestro's call. No prefab/scene wiring needed.

## 🛠 WP4 Feather Aura onto the Caster-anchored zone (B3, B4, B5, B6, F2) - working tree, compiled outside Unity (runtime + editor, 0 errors), 24 pure / source-scan tests run in a harness, selftest.ps1 green, NOT yet run in Unity / matrix. **PROTOCOL CHANGE: 3 `[Networked]` fields REMOVED from `ChickenController`** (the Feather Aura emitter bool / radius / factor; all peers on one SHA)
- **Ability:** `FeatherAuraAbilitySO.OnActivate` spawns one Caster-anchored zone through `AreaEffectSpawner` (`AreaEffectSpec.AuraSlow`: Slow 0.55, r 5.4 m, lifetime = `Duration` 3 s as backstop, `EndsWithAbility`, `SourceSlot = ctx.Slot`, channels **WhileInside | OnEnter**); `OnDeactivate` is empty (the zone despawns itself on the first authority tick after the slot stops being active, or when its owner is gone/removed, B5); `CanActivate => ctx.CanSpawnZone`. Numbers unchanged (pinned by `FeatherAuraZoneTests.FeatherAura_KeepsItsGameplayNumbers`). The slow is applied by each victim's own authority in `CheckAbilityZoneSlow`, like Feather Trap.
- **OnEnter on a Slow zone = the per-chicken entry confirmation** (no state change; the slow is WhileInside): `AbilityZone.ObserveSlowZoneEntry` routes OnEnter zones to `ConfirmEachFirstEntry` (local per-life `_confirmed` set, every peer, from replicated positions), so each rival confirms once per aura life - the ones inside at the cast on the zone's first frame (Maestro's rule), later entrants too. Bearing points at the caster (B6). Placed slow zones keep the occupancy edge. `AreaEffectSpawner.Refusal` now accepts Slow on `WhileInside` or `WhileInside|OnEnter`; Root stays OnEnter only.
- **`PlacesZone => AreaKind != None`** (was StaticAoE only), so `ReportsCastHits` is false for Feather Aura (no cast-time sparks; the zone confirms). Where "worth dropping on empty ground" is meant, callers now test `AreaKind == StaticAoE`: `BotController.TryCast` (bots still never cast an aura with nobody near - the pre-WP4 rule) and `AutoTestRules.PickZoneSlot` (cw_autozone never picks the 3 s aura).
- **Deleted:** `AbilityEffectStack.SetAura/RemoveAura/TryGetAura/AuraActive` (+ the now-unused `Entry.Aux`/`TryGetMin`), `ChickenController` emitter triplet, `CheckAuraSlow`, `AuraSlowSearchRadius`, the `SyncAbilityEffects` aura block, and the three visual reads (`ChickenNameplate.StateIcon`, `ChickenStateOverlays.IsSlowed/IsSnared`) - the self-snail-badge / self-snared-pulse bug (proposal §3.1) goes with them; victims are badged by the replicated `ControlVfx` bits as before. `GameManager.ScanWorldDirt` and `InvariantProbe.CheckStart` count auras as Caster zones (`au=`), placed zones as `zn=`.
- **Bots / "aura already up":** no guard needed and none added - the cooldown (7 s) starts with the cast and outlasts the aura (3 s), and `BotTryActivate` refuses while any slot runs; pinned by `Bots_NeverCastAnAuraAtNobody_AndCannotStackOne`.
- **Remote-victim check (CW-217 lesson, state not logs):** `InvariantProbe.Auras` (every peer, every frame) samples each rival deep inside (<= 0.6 r) a live Slow aura for its replicated `ControlVfx.Snared` after a 0.4 s settle (pure `RoundInvariants.SampleAuraVictim/JudgeAuraVictim`) and, when the aura is gone, logs `Invariant aura owner=.. victim=.. remote=0|1 deep=n snared=m verdict=ok|too-few|not-snared round=r`; `not-snared` (< 50 %) is also `Invariant FAIL aura-victim-snared` (Error). A Caster zone whose owner does not resolve for 1.5 s is `Invariant FAIL aura-orphan` (hostleave: a bot's aura must go with its bot). `merge.ps1`: any not-snared verdict is INVARIANT (per source), and once a peer logged `AutoTest autoaura: cast ...` the session must hold one `remote=1 ... verdict=ok` line, else INVARIANT. selftest fixtures `aura-victim-fixture` (3 findings), `aura-unproven-fixture` (1), `aura-victim-clean-fixture` (0).
- **Harness `-cw_autoaura`** (dev tools; needs `cw_autoplay`, refused with `cw_autozone`): new `Diagnostics/AutoTestDriver.Aura.cs` (the driver is now `partial`; one call added in `Update`) + `AutoAuraRules` (pure). Per round: reserve the Feather Aura slot, from 38 s left walk at the nearest rival (`AutoPlayInputProvider.SteerOverride`), cast at <= 0.4 r, keep walking into that rival while the slot is active, log every outcome. `scenario-pc.ps1 -AutoAura` passes it to the Speedy joiner (client2) in shared modes (solo: client1 as Speedy, victims are local bots so remote=0 only).
- **Tests:** new `FeatherAuraZoneTests` (NothingReads_AuraSlowActive incl. reflection on the removed members, visual reads use only replicated state, numbers pinned, Feather Aura spawns a Caster zone that ends with its slot, ReportsCastHits false for every area, follows the owner (pure), despawn on slot end / owner gone + the ActiveMask-before-OnActivate order, OnEnter confirms each rival incl. the ones inside at cast, bots, aura victim rules, probe/merge/selftest wiring, autoaura config + rules). Updated: `AreaEffectTypeTests` (PlacesZone covers Aura, aura channels, refusal table, four spawner abilities, `ConfirmEachFirstEntry` in the transform scan, CheckAuraSlow gone), `AbilityWiringGateTests` (Feather Aura exception removed, now gated like the other zones; >= 5 spawners), `AbilityAimTests` (Feather Aura in the ReportsCastHits-exempt set and the PlacesZone sweep), `Phase6Chunk3Tests` (aura channel tests removed / swapped for steal-back), `RoundResetSignalTests` (ScanWorldDirt counts Caster zones; PickZoneSlot skips the aura).
- **Committed `ab6ef80` (EditMode 2423/2423, matrix 10/10 incl. shared2/shared4 -AutoAura verdict=ok). qa follow-ups (working tree, compiled outside Unity, NOT yet run in Unity):** (1) `merge.ps1`: the remote-victim rule is skipped in a single-peer session (one source and no `remote=1` line, i.e. solo) and a `remote=0 verdict=ok` is required there instead; fixtures `aura-solo-fixture` (0) / `aura-solo-unproven-fixture` (1). (2) No overlapping auras is now explicit, not assumed from 7 s > 3 s (Relentless can take a cooldown to x0.25 = 1.75 s, and the old zone only sees its slot end on its next tick): `AreaEffectRules.BlocksRecast` + `AbilityZone.HasLiveAuraFrom`, checked in `FeatherAuraAbilitySO.CanActivate`; `AbilityController.TryActivate` now sets `_ctx.Slot` around `CanActivate` too (cleared in a finally). Test `ASecondAura_IsRefusedWhileTheFirstLives_EvenAtAQuarterCooldown`; the stale `Cooldown_OutlastsTheAura` citation is gone. (3) `ARCHITECTURE.md` mirrors list, `ROADMAP.md` Feather Aura line. (4) `FeatherAuraZoneTests` header names the WP3-era tests that passed before WP4. (5) `InvariantProbe.Auras`: Snared can come from any enemy slow, so ok is weak evidence in mixed spots (comment; merge also notes it). (6) `CanActivate` now also runs the spawner's `Refusal(spec, ctx.Slot)` before the cooldown is charged, so `OnActivate`'s spawn has no remaining failure to refund (documented on `OnActivate`).
- **Outstanding:** EditMode unfiltered in Unity; matrix solo/shared2/shared4/hostleave x 3 plus `scenario-pc.ps1 -Mode shared2 -AutoAura` and `-Mode shared4 -AutoAura` (expect `Invariant aura ... remote=1 ... verdict=ok` on every peer, `auras=<hash>/1` parity while it lives, `au=0` at every round start, 0 `aura-orphan`); hostleave: a Speedy bot with the Skirmisher preset (Feather Aura) casts only when a rival is near, so the bot-aura-despawns-with-its-bot case is exercised only when that happens - the `aura-orphan` rule judges it when it does. `Chicken.prefab` still carries the three stale serialized backing values (`_AuraSlowActive/_AuraSlowRadius/_AuraSlowFactor`, harmless; Unity drops them on the next prefab save - no re-bake needed). qa-reviewer signoff mandatory (networking). Feather Aura's player-visible change: no cast-time hit sparks; each rival caught confirms once (FEEDBACK.md cast-feedback note for WP11).

## ✅ WP3 effect-type model + anchored zone, phase 1 (B1-B3, B5-B7, B9, F2, F3) + Root Egg evidence hardening - committed `baa1e0c` (EditMode 2375/2375, matrix 8/8 PASS); qa follow-ups below in the working tree. **PROTOCOL CHANGE: 3 new byte-sized `[Networked]` fields on `AbilityZone` = +12 bytes of state** (Fusion stores each field in its own 4-byte word; all peers on one SHA)
- **Type model (data):** new `Abilities/AreaEffectKind` (byte: None 0 / StaticAoE 1 / Aura 2), `AreaEffectChannel` ([Flags] byte: OnEnter 1 / WhileInside 2 / Periodic 4), `AreaEffectSpec` (readonly struct incl. `PeriodicInterval` floored at 0.25 s and `PeriodicAmountPerSecond`; Periodic is spec-only, F3/WP5), `AreaEffectSpawner` (the one `Runner.Spawn` + stamp, original order and values, then `Anchor`/`SourceSlot`/`Channels`; refuses with an Error a spec a zone cannot honour, incl. Periodic). `AbilityBaseSO.AreaKind` (serialized, authored on FeatherTrap/RootEgg/SmokeRoost = 1, FeatherAura = 2; class constructors default the same so `CreateInstance` probes agree), `virtual TryGetAreaEffect`, `PlacesZone` now non-virtual and derived (three overrides dropped). **Deviation from the Fable plan, deliberate:** `PlacesZone => AreaKind == StaticAoE` in phase 1, not `!= None` - Feather Aura still runs on the triplet and spawns nothing, so counting it would change its cast-hit feedback, `BotController`'s cast-without-target rule and the wiring-gate sweep. WP4 widens it.
- **`AbilityZone`:** `[Networked] ZoneAnchor Anchor` (World 0 / Caster 1), `byte SourceSlot` (`AreaEffectRules.NoSourceSlot` = 255 = does not end with its ability), `AreaEffectChannel Channels`. `TryGetCenter` (pure `AreaEffectRules.TryResolveCenter`: World -> stamp; Caster -> owner as this peer sees it, false while unresolved/removed) is the only centre for OnEnter, cast confirmation, hit bearing, root evidence, `CheckAbilityZoneSlow` and `AbilityZoneVisuals` (ring hidden while an aura has no centre). `Render` moves a Caster zone's transform to its centre for visuals only (F2: no reparenting, no NetworkTransform). Despawn at the top of the authority FUN: B10 reset first, then `AreaEffectRules.Despawn` = lifetime, consumed, Caster owner gone/removed (B5), Caster `SourceSlot` no longer active. OnEnter = `ScanOnEnter` (was `TryTriggerRoot`): per-life `_entered` set, chickens already inside on the first authority tick fire; Root Egg still fires once and is consumed. Hit bearing for a Caster zone points at the caster (B6; remark updated, World zones unchanged). No shipped ability spawns a Caster zone yet.
- **B7 (separate, behaviour-changing, keep it in its own commit):** `CheckAbilityZoneSlow` and `CheckAuraSlow` use planar XZ (`AreaEffectRules.IsInside`) instead of 3D - a chicken above/below the centre on the mound/ramps now counts inside its drawn ring; no authored number moved. Zones ignore decoys through one rule, `AreaEffectRules.IgnoresChicken` (OnEnter, WhileInside, confirmation), with the CW-232 Doppelganger-fidelity note beside it. To split the commit: the B7 lines are the two `AreaEffectRules.IsInside` calls in `ChickenController` (the refactor alone would keep `(center - transform.position).sqrMagnitude`).
- **Root Egg evidence hardening (security review on WP1):** `CaptureRootEvidence` snapshots owner and zone authority ONCE; `ObserveRootEvidence` refreshes only centre/radius and voids the evidence (`IdentityChanged`, Warn) if either changes. No-anchor fallback removed: a zone whose caster was not resolved at first sight is no evidence (trade-off: a late joiner refuses one far root from it, logged as `rejected RPC_ApplyRoot ... OutOfRange`). New ceiling `MaxZoneLifetime` (Root Egg's `EggLifetime`, from its area spec): a zone older than that + `MaxLatencySeconds` on the local clock stops vouching. `RootZoneVouches`/`IsCredibleZoneCenter` lost the `casterNow`/drift parameters.
- **World hash:** `InvariantProbe.World` keeps World zones in `zones`/`static` (by transform), Caster zones go to `auras=<hash>/<n>` (owner raw id, 0.1 m radius bucket, effect, channels; pure `RoundInvariants.SplitZones`/`AuraHash`). Round-start `au=` now also counts Caster zones. `merge.ps1`: the static parity loop is now `Test-WorldParity`, run for `static` and `auras` (same 2-heartbeat, one-side-constant rule); the B10 leftover rule adds `auras` n to `zones` n. selftest fixtures `aura-stuck-fixture` (flagged) / `aura-moving-fixture` (lag, not flagged).
- **Tests:** new `AreaEffectTypeTests` (ordinals, weaver-safe field types, AreaKind <=> AimShape/PlacesZone/spec, assets author their line, spec == authored fields, `SmokeRoost_IsAStaticAoE`, periodic floor, spawner refusals + stamp order, three SOs spawn only via the spawner, centre rules, despawn rules, OnEnter shape, `NoSimulationRead_OfZoneTransform`, `AbilityZonePrefab_HasNoNetworkTransform`, `ZonesIgnoreDecoys`, planar metric, `WorldHash_CasterZones_AreExcludedFromStatic`, probe/merge wiring). `AbilityWiringGateTests`: new `EveryAreaAbility_RefusesWithoutTheAbilityZonePrefab` (Feather Aura listed as the one phase-1 exception that fails once WP4 spawns it), `SpawnerKey_…` follows the spawner. `ControlRpcValidationTests`: no-anchor zone refused, identity change voids, expired zone stops vouching, snapshot-once source pin, `MaxZoneLifetime` read off Root Egg.
- **qa follow-ups (working tree, compiled outside Unity, NOT yet run in Unity):** (W1, bounded after a security review) late joiner: new `Gameplay/LocalJoinClock` records this peer's join TICK (`Runner.Tick.Raw` at the runner's first `ChickenController`/`AbilityZone.Spawned`); only a Root zone in the initial snapshot (this peer's Spawned tick <= join tick, integer raw ticks) gets caster drift over its claimed age (`AgeAtFirstSight` = `MaxZoneLifetime` - networked timer remaining, clamped to [0, max]), and that extra allowance is hard-capped at `ControlClaimRules.LateJoinDriftCapMeters` = 12 m (one second of the fastest authored chicken, ~1/4 of the arena) whatever the timer claims; the same age is spent from the vouching window (claimed + local age <= max + latency); an unreadable timer = not evidence; zones spawned after the join and peers already in the match never get the extension. Residual, accepted: a pre-join egg whose caster walked > 12 m is refused once on the joiner (logged); a forged timer buys at most 12 m. If Fusion spread the initial snapshot's Spawned calls over several ticks, a pre-join egg seen late gets no extension (fail closed). (W2) a None authority at first sight is "not captured yet" (`ControlClaimRules.ObserveIdentity` -> `CaptureAuthority`, once), no longer a permanent `IdentityChanged`. Nits: the `AbilityZone` layout comment (+12 bytes) and the `Anchor` remark (only the spawner creates zones; an unstamped one has `Channels` None and affects nobody); `AreaEffectSpawner.Placement` is now the one reader of `AreaEffectSpec.ForwardOffset` and the three zone SOs place through it (Root Egg/Smoke Roost offset 0 = exactly the feet, Feather Trap unchanged). Tests: `ControlRpcValidationTests` W2 identity table, late-joiner pre-join egg accepted / no extension after the join / inflated timer buys at most the cap / tick rule / age paid from the window / unknown timer fails closed, join facts recorded at first sight; `AreaEffectTypeTests.Placement_ReadsTheSpecsForwardOffset_OnTheCastersGround`. Matrix note: no shipped mode has a late joiner during a live egg, so W1 is covered by EditMode only.
- **Honest root refused after a jump (hostleave session `Captures/session-20261023-173009`, working tree, compiled outside Unity, NOT yet run in Unity):** client4 `17:31:14.617` `rejected RPC_ApplyRoot ... from [Player:2] (OutOfRange)`. Not the master migration (host left at `17:30:58.634`, 16 s earlier; the egg was cast by client3's own chicken at `17:31:10.132`, after it became master, so no owner/authority change), not the late-join rules (client4 was present), not the lifetime cap (egg 4.3 s old of 8 s), not the despawn record. Cause: the victim (client4, Assassin P3, near the egg at `-23.2,-8.8` at 13.4 s; the egg was laid at about `-22.8,-10.4`) cast Doppelganger at `17:31:14.282` and blinked 11.7 m. The egg's authority rooted its lagged copy at `14.466`, and the victim judged only its CURRENT position at `14.617`. Fix: new pure `Gameplay/RecentPositions` (a ring of the authority's own positions over `ExecuteRules.MaxLatencySeconds` = 0.5 s, recorded at the top of `ChickenController.FixedUpdateNetwork`, cleared on the round-reset teleport and in `Spawned`). `JudgeControl` now also accepts a root if the victim stood, within that window, inside a zone the caster owns that still vouches (`AbilityZone.ContainsRootOf` on each past position). No evidence rule is loosened: the zone must vouch, and the past position is local truth. Tests: `ControlRpcValidationTests.RootClaim_AVictimThatJumpedOutOfTheEgg_…` (window, expiry, future samples, clear, fixed ring), `RootClaim_RecordsOwnPositions_AndClearsThemOnTeleportAndSpawn`. No merge.ps1 change: this was a bug, not an expected hostleave rejection.
- **Outstanding (WP3 as committed):** EditMode unfiltered in Unity (watch the Fusion weaver on the three new fields); matrix solo/shared2/shared4/hostleave x 3 - expect `auras=00000000/0` everywhere (no Caster zone ships yet), static parity unchanged, `control RPC rejections` = 0 (the evidence hardening must not refuse an honest Root Egg in shared4); qa-reviewer signoff mandatory. No prefab/scene wiring needed. WP4 (Feather Aura onto a Caster zone) builds on this; `AbilityController.TryActivate` sets the slot's `ActiveMask` bit before `OnActivate` (`:953` vs `:991`), so the `EndsWithAbility` rule will not despawn an aura on its first tick - keep that order.

## 🛠 WP2 balance values + spec-aware Oracle (A2/F1, A4, A8, A9, A10, A12 text, F7) - working tree, compiled outside Unity (runtime + editor, 0 errors; `ControlRpcValidationTests` excluded, it is broken by the in-flight WP3 `ControlClaimRules.RootZoneVouches` signature, not by WP2), pure lines run in a harness, NOT yet run in Unity / matrix
- **Numbers (Maestro's approval, nothing else changed):** `Bully.asset` `BonusCapacity` 6 -> **2** (steal x1.4 unchanged; class default follows); `WingSlam.asset` `Cooldown` 12 -> **8**, `StunDuration` + `Duration` 1.5 -> **1.3** (`WingSlamAbilitySO` defaults follow; WS-B fallback 9 s / 1.5 s is documented in its remarks, GDD §7.2/§7.3 and the site, not coded); Warrior bot `dangerRadius` 4.0 -> **5.5** (`BotTactics.ProfileFor`). Spoiler (+15), Featherfoot, Thief, Relentless untouched.
- **A8 spec-aware Oracle:** new `Balance/SpecSctTargets.cs` (declared `(Subclass, Seconds, Trips, Reason)`): **Fatty_Hoarder 25.82 s / 1** (designed one-trip floor) and **Warrior_Bully 38.77 s / 3** (greedy-router non-monotonicity at caps 16-18; confirm in the human session). New tests in `BalanceOracleTests`: `RealMap_ShippedPassives_SatisfyTheSctAxiomOrADeclaredTarget` (every shipped passive, hooks `ModifyCargoCapacity` / `ModifyDepositRate` / `ModifyCooldown(shipped Peck)` with `self = null`, all 4 seats, +-0.5 s; a declared entry REPLACES the class target so a stale declaration fails too; fractional capacity fails loudly), `SpecSctTargets_EveryEntryNamesAShippedGovernedPassive_Once`, `ShippedPassives_ValueHooks_TolerateANullSelf`. The naked guard and its +-0.5 s are unchanged. Expected numbers (scratch C# port of `BalanceOracle.Simulate` + `ShippedMap`, reproduces the shipped 30.02/4, 30.05/2, 34.98/3 exactly, all seats identical): Speedy+Slippery/Featherfoot 30.02/4, Fatty+Bulwark 30.05/2, Fatty+Hoarder 25.82/1, Warrior+Relentless 34.98/3, Warrior+Bully 38.77/3. Break-it: Bully +6 -> 30.91/2 (red), Hoarder floor 35 -> 30.05/2 (red), Bully +0 -> 34.98/3 vs declared 38.77 (red: delete the entry).
- **A10 + bot identity:** every `[Bot]` FSM transition, cast and steal-guard line now starts `Class@cN` (`BotTactics.LogIdentity`, `c?` before the corner is stamped). No tool parsed the old lines. Tests: `LogIdentity_IsClassAtCorner_...`, `Brawler_DangerRadius_ExceedsSneakyStealReach` (reach read off the asset); `WithinOneRole_TheCheaperCooldownWins` literal 12 -> 8.
- **F7 MATCH SUMMARY:** new pure `Gameplay/MatchSummaryLines.cs` (invariant culture). The block gains `Winner Deposited: <d> (<Class>, corner <c>)` (or `n/a`), `Executes Landed: <sum of Kills>`, `Stuns Landed: <sum>`, and each player row appends `, Stunned=<n>` (old prefix kept). **PROTOCOL CHANGE:** `[Networked] int ChickenMatchStats.StunsTaken` (reset in `RPC_ResetStats`), incremented by `RecordStunTaken()` from ONE line in `ChickenController.RPC_ApplyStun` after the timer write (only stuns that started or extended a stun count; Warn if the stats component is missing). Decoys count but the summary skips them. Tests: `MatchSummaryLinesTests` (shapes, n/a vs 0.0, es-ES culture, EndMatch prints the lines, the RPC counts after the timer write).
- **A9 / A12 text:** GDD §7.3 rewritten (Quick 3-5 / Standard 6-9 / Heavy 10-12, the Heavy rule, the shipped list, exceptions Ambush / Smoke Roost / Doppelganger left for a playtest); GDD §5.3 Bully/Slippery/Bulwark rows, §6 stun line, §7.2 Wing Slam row, §11 item 2a. Slippery/Bulwark perk text no longer claims all slows: `perk.slippery.line` "Stuns, getting stuck and timed slows end {pct}% sooner.", `.detail` "Zone, aura, pile and bump slows still apply in full.", `perk.bulwark.detail` "... Stuns, getting stuck and timed slows end {cc}% sooner."; asset Descriptions follow; `PerkTextTests` updated + `ControlDurationPerks_DoNotOverstateSlowCoverage`.
- **Compendium:** `docs/site/index.html` Wing Slam 8 s / 1.3 s, Bully +2, Slippery/Bulwark text, the Wing Slam card and violation line, SCT note +-0.5 s (was a stale +-1.5 s) and a specialization note. **NOT republished.**
- **qa follow-ups (working tree, compiled outside Unity, NOT yet run in Unity):** (10) `SpecSctTarget.CargoCapacity` (Hoarder 40, Bully 16) asserted by the passive Oracle test and by `SpecSctTargets_PinTheCargoCapacityTheyWereMeasuredAt` (caps 16-18 share 38.77 s / 3, so a +3/+4 Bully no longer passes silently); (11) `Winner Deposited: <d> by P<corner+1> (<Class>)`, same `P` label as the rows (`MatchSummaryLines.PlayerLabel`); (12) `Stuns Landed (all sources, real players): <n>` (prefix kept, nothing parses it), and `RPC_ApplyStun` no longer counts a decoy's stun. `docs/ART.md`, `docs/BACKLOG.md` CW-058 and `docs/design/class-essence-and-signatures.md` updated to Wing Slam 8 s / 1.3 s.
- **Outstanding:** EditMode unfiltered in Unity (the new Oracle test is the authority for 38.77 / 25.82); matrix solo/shared4 (bot radius, log identity, MATCH SUMMARY lines); human 4-player session for Bully and Wing Slam (fallback WS-B). No prefab/scene wiring needed (a new `[Networked]` property on an existing behaviour needs no re-bake).

## 🛠 CW-233 two joiners on one home corner - working tree, compile-checked outside Unity (pure rule) + selftest.ps1 green, NOT yet run in Unity / matrix
- **Bug (pre-existing race, shared4 session-20261022-100224):** `MatchBootstrapper.PickSpawnCorner` took the preferred slot from the player's index in its own PlayerId-sorted view of `runner.ActivePlayers`, which depends on which joins that peer had received: P3's callback saw {1,3} (index 1), P2's saw {1,2,3} (index 1), so both stamped corner 1 (perm [2,1,0,3]); the occupied check only sees replicated chickens. The master then warned `base ... is already claimed` every tick (5248 warns) and P2 had no base.
- **Fix:** new pure `Gameplay/CornerSlotRules` - `PreferredSlot(playerId) = (PlayerId - 1) mod 4`, `Resolve(preferredSlot, permutation, occupiedCornerMask)` = forward scan past stamped corners (kept for rejoins: PlayerId 5+ wraps onto a used slot). `PickSpawnCorner` uses it with `OccupiedCornerMask()`; spawn position now comes from the already-picked corner (`SpawnPositionForCorner`, no second pick). Lobby is consistent: host seat i = slot i = PlayerId i+1 in a fresh session (`CornerAssignment` remarks updated; the menu code needed no change). Not a protocol change.
- **Tests:** `CornerSlotRuleTests` (this run's case, every arrival order x every permutation simultaneous and sequential, rejoin onto a free corner, lobby == spawn rule, source guard that `PickSpawnCorner` no longer touches `ActivePlayers`/`IndexOf`; the inlined old rule is shown to collide). merge.ps1: INVARIANT `real players Pa and Pb share HomeCornerIndex c` from the per-round `Respawn check` lines, every peer; fixtures `corner-fixture` (must fail) / `corner-clean-fixture` (must pass). On the real 100224 capture it fires on all 4 clients.
- **Residual:** two rejoiners whose preferred corners are both taken can still forward-scan onto the same free corner in the same instant. Complete fix = master-assigned corners. No master repair shipped (the master cannot write another peer's `HomeCornerIndex`; needs an authority RPC in ChickenController/GameManager). Follow-up: rate-limit GameManager's `already claimed` Warn to once per player.
- **Outstanding:** EditMode unfiltered in Unity; matrix shared4 x 3 (expect 0 HomeCornerIndex / quadrant INVARIANT). No prefab/scene wiring.

## 🛠 WP0 round reset by event (B10/F5) - working tree, compile-checked outside Unity + selftest.ps1 green, NOT yet run in Unity / matrix
- **Bug (today, every build before this):** a zone or decoy alive at PLAY AGAIN survived into the next round on every peer. Real evidence: session-20261021-213935, a Root Egg spawned 0.6 s before the end still had the same zone hash at round 2's GO on all 4 clients while the probe printed `Invariant ok`.
- **Fix:** `Gameplay/MatchSignals.cs` (static `RoundReset(int resetTick)` + `RaiseRoundReset(tick, log)`, a throwing subscriber is logged and skipped). Raised once per reset on every peer: on the GameManager authority inside `ResetWorldForNewRound` (stamps **`[Networked] int ResetTickRaw = Runner.Tick.Raw`**; a `[Networked] Tick` fails the Fusion weaver) before the RPC fan-out; elsewhere when `GameManager.Render`'s ChangeDetector sees `ResetTickRaw` change (or at proxy `Spawned` with ResetTickRaw != 0). Chosen over the Ended->WaitingForPlayers edge because joiners do miss it (213935 round 3: proxies saw `Ended->Starting`). `AbilityZone` and `Doppelganger` subscribe in `Spawned` / unsubscribe in `Despawned`, record the reset tick and their own spawn tick, and despawn in their authority-gated FUN only if `RoundResetObservation.OutlivedReset(spawnTick, resetTick)` (spawned at/before the reset): a cast in the new round on a stalled peer survives, late join is exact. `ScanWorldDirt` also counts live zones/decoys/auras (`WorldDirt.LeftoverObjects`).
- **Host change (verified):** GameManager.prefab Flags 393217 = V1 | MasterClientObject | DestroyWhenStateAuthorityLeaves; the manager is TRANSFERRED to the new master, not respawned (hostleave 20261022-100545/-101459: "Master client changed", no second "GameManager Spawned", the round runs on and PLAY AGAIN resets on the new master). The dirty-world reset in `Spawned` is only a fallback; comments corrected. Pinned by `GameManagerPrefab_TransfersToTheNewMaster`.
- **PROTOCOL CHANGE:** +1 int on GameManager's networked layout - all peers must run one SHA.
- **Hostleave audit:** AbilityZone.prefab / Chicken.prefab (decoy variant inherits) `Flags: 262145` = V1 | DestroyWhenStateAuthorityLeaves (values from Fusion.Runtime.dll): a leaving peer's zones/decoys are destroyed, never orphaned (pinned by `RoundResetSignalTests`).
- **Rules:** `RoundInvariants.CheckRoundStart` + `zones-zero` / `auras-zero` / `decoys-zero`; round-start Invariant lines end ` zn= au= dc=`; merge.ps1 flags non-zero counts AND (any build) a World `zones=/n>0` from 1 s after leaving Ended to 2.5 s after the next Active; selftest fixtures `zones-fixture` (must fail) / `zones-clean-fixture` (must pass). AutoTest `-cw_autozone` (needs `-cw_autoplay`; `scenario-pc.ps1 -AutoZone`, solo defaults to Fatty): casts Root Egg (else any zone, else Doppelganger) at 1.5 s left, PLAY AGAIN after 1.5 s.
- **Outstanding:** EditMode unfiltered in Unity; matrix solo/shared2/shared4/hostleave x 3 with `-AutoZone` (expect `zn=0` every round start, 0 INVARIANT); old-build proof = same tooling on a build without the Gameplay files (merge World rule also catches the old build directly). qa-reviewer signoff mandatory. No prefab/scene wiring needed.

## 🛠 WP1 control correctness (A1, A6, A11, A12) + control RPC sender validation (F4) - working tree, compiled outside Unity (runtime + editor assemblies, 0 errors), pure rules run in a harness, selftest.ps1 green, NOT yet run in Unity / matrix
- **⚠ PROTOCOL CHANGE (F4):** `ChickenController.RPC_ApplyStun(float seconds, NetworkBehaviourId caster, RpcInfo info = default)`, `RPC_ApplyRoot(float duration, NetworkBehaviourId caster, RpcInfo info = default)`, `RPC_ApplyAbilitySlow(float duration, float factor, NetworkBehaviourId caster, RpcInfo info = default)`: every caller now names the casting chicken's ChickenController id (abilities `caster.Id`, the Root Egg zone its `OwnerChicken`). RPC signatures change the wire format: all peers must run one SHA (merge.ps1 flags a mismatch); never cherry-pick onto a branch a device still runs. No `[Networked]` field added or removed.
- **F4 rules (`Gameplay/ControlClaimRules.cs`, pure):** a claim is applied only if the sender speaks for the named caster (local invoke: caster simulated here = solo/bots/master; off the wire: `caster.Object.StateAuthority == info.Source`, a bot's is the master), the caster is not the victim or a decoy, the duration is in (0, pool max] and a slow's factor in [pool strongest, 1), and the caster is within the pool's longest reach for that effect (+ jump travel for jumping abilities, + `ExecuteRules.RangeSlackMeters`, + drift over `RemoteLatency` + 2 ticks) OR, for a root only, the victim stands in a live or <1 s-despawned Root zone owned by the caster (`AbilityZone.ContainsRootOf`; covers an egg laid long ago, and a consumed egg whose despawn overtook its RPC). Bounds are pool-wide off `AbilityRegistrySO.All` (StealRules precedent: the victim's peer cannot see a remote chicken's slots), declared per ability by the new `AbilityBaseSO.EmittedControl` (StunBurst/Ambush/Wing Slam, Belly Flop, Headbutt: Stun; Ground Quake, Root Egg: Root; Dust Kick: Slow). Unbound/empty registry = Error at spawn + sender-only checks (graceful, as ChickenCargo). Rejections: rate-limited `ILogService.Warn` (`PerKeyRateLimiter`, 2 s per sender) with the stable prefix `rejected RPC_Apply<Kind>(... ) from <player> (<Verdict>) - <reason>`.
- **A1 (`Gameplay/ControlReapplyRules.cs`, pure):** after `ApplyPassiveControlDuration`, stun and root restart only when the incoming outlasts what is left (`max(remaining, incoming)`, a 0 s immune hit no longer flips `IsStunned` for a tick); timed slow keeps the strongest factor and the later expiry (documented simplification in the remarks: a strong short slow then a weak long one keeps the strong factor to the later expiry; one timed slow ships). An immune (0 s) slow no longer cancels a running slow.
- **A11 (`Gameplay/ContactHysteresis.cs`):** authority-local `_inContact`, enter 1.2 m / exit 1.3 m from the nearest chicken (reset per spawn and in `RPC_ResetControlStates`); the Spine Coat steal-back keeps its plain 1.2 m test, first chicken per tick, as before.
- **A6:** `PassiveAbilitySO.IgnoresCollisionSlow(self)` (pure; one call site in `CheckCollisionSlow`, skips only the `ApplySlow(SlowSource.Collision, ...)` line); `FeatherfootPassiveSO` overrides it with the pile-slow ignore. Perk text: `perk.featherfoot.line` "Piles and bumps never slow you.", `.detail` + `Featherfoot.asset` Description "Food piles and bumping into rivals never slow you down."; PerkTextTests, GDD §5.3 row and `docs/site/index.html` (desc + stats) updated - **site NOT republished** to its Artifact URL yet.
- **A12:** dead `ChickenController.ToughDamageBonus` deleted (no reader).
- **Tests (new):** `ControlReapplyRulesTests` (1.5 then 0.35 -> 1.5, shipped Wing Slam then Headbutt, slow merge incl. reset sentinel and immune slow, structural: each RPC merges after the passive and before its timer write - fails on the old replace bodies), `ContactHysteresisTests` (band, flicker sequence: plain threshold toggles 6x, band 1x, CheckCollisionSlow order steal-back -> band -> hook -> slow, Featherfoot-only ignore over the shipped passives, one call site, `ToughDamageBonus` gone), `ControlRpcValidationTests` (every shipped emitter at its own numbers and reach is Accepted, disk assets fit the registry ceilings, every kind resolved, forged duration/factor/sender/self/decoy/range refused, Root Egg far but inside its own zone accepted, RPC signatures + judge-before-apply + attribution strings, every call site passes `caster.Id`/`OwnerChicken`, AbilityZone the only non-ability caller, every caller declares `EmittedControl`). PerkTextTests updated.
- **merge.ps1 rule:** any `rejected RPC_Apply*` line = INVARIANT `control RPC rejections on <src>: <n> [<rpc>/<verdict>, ...] (expected 0 with honest clients, F4)` once per source (counts `+N similar suppressed`); selftest fixtures `control-fixture` (must fail, 2 findings) / `control-clean-fixture` (must pass; a `rejected RPC_TeleportTo` is not counted). TEST_STRATEGY layer 1 + checklist updated.
- **Callers verified (grep):** Ambush + Wing Slam (`StunBurstAbilitySO.OnActivate`), Belly Flop, Headbutt -> `RPC_ApplyStun`; Ground Quake, Root Egg zone (`AbilityZone.TryTriggerRoot`) -> `RPC_ApplyRoot`; Dust Kick -> `RPC_ApplyAbilitySlow`. Bots cast through the same `AbilityController.TryActivate` (no direct calls). Spine Coat (steal + `RPC_ApplyKnockback`) and AssassinExecute / Death Mark (`RPC_ExecuteRemoval`, which READS the victim's stun) send none of the three.
- **Risks:** (1) hostleave: an RPC sent by the old master for a bot that lands after the bot's authority moved to the new master is refused (NotAttributable) - rare, would show as an INVARIANT on that one run; (2) the remote range bound trusts the replicated caster pose + drift margin, the same model CW-230 accepted; (3) pool-wide bounds give a peer in-bounds control from its own chicken without pressing anything (Shared Mode trust model, as CW-230).
- **Outstanding:** EditMode unfiltered in Unity; matrix solo/shared2/shared4/hostleave x 3 (expect `control RPC rejections` = 0, plus the existing rules); qa-reviewer signoff mandatory (WP1 is networking); republish the compendium site; human session for Featherfoot chase feel (A6). No prefab/scene wiring needed (Construct gained an `AbilityRegistrySO`, already bound in ProjectInstaller).
- **Post-commit follow-ups (qa-reviewer + security review, working tree, compiled outside Unity, NOT yet run in Unity / matrix):**
  - **W1:** `AbilityZone` keeps a local `RootSnapshot` (owner, zone authority, centre, radius) taken in `Spawned` and refreshed in `Render`. `Despawned` records it whatever `hasState` says, so a remote copy no longer loses the record.
  - **Security:** a Root zone vouches for a root (`ControlClaimRules.RootZoneVouches`) only when all of these hold. The same rule applies to live and recorded zones.
    - The zone's state authority equals the caster's.
    - Its centre is within the pool's authored placement (Root Egg: 0 m, at the feet) + `RangeSlackMeters` + drift of where the caster stood when THIS peer first saw the zone. If the caster was unresolvable then, the bound falls back to the caster's current position + drift over the zone's observed age + the latency cap.
    - Its radius is clamped to the pool's authored `MaxZoneRadius`, Root Egg's EggRadius, read off the registry in `CeilingFor`.
  - **W3:** the slow bound alone gets `SlowReachHeadroomMeters` = 1.5 m. Dust Kick's caster is a fleeing Speedy often under Speed Burst (x1.5); `DriftSpeed` cannot see that buff on a remote caster, so the extra 6.1 m/s over the floored latency plus two ticks is about 1.3 m. Stun/root bounds are unchanged, and a test pins that.
  - **Nits:** `ChickenController` now calls the shared `ChickenCombat.SenderLatency(runner, info)`, and the stale timed-slow comment is fixed.
  - **Tests:** new cases in `ControlRpcValidationTests`.
  - **Residual risk:** a peer that joins while an old Root Egg is armed snapshots the caster's position at join time, so that egg's honest far roots can be refused on that peer.

## 🛠 WP8 UI layout probe + orientation captures + HUD layout gate (spec §3.2-3.5 U1-U6) - working tree, compiled outside Unity (runtime + editor, 0 errors), 16 pure tests run in a harness, selftest.ps1 green, NOT yet run in Unity / matrix
- **Probe:** `Diagnostics/UiLayoutProbe.cs` (Source `UiProbe`, dev tools, bound in `ProjectInstaller.InstallDiagnostics`): walks every UIDocument (hidden subtrees pruned) every 2 s while the heavy probes run, 0.3 s after a resize / rotation (screen size or a root's `GeometryChangedEvent`), and on request. Pure rules + log formats in `UiLayoutRules`, accepted exceptions (with reasons) in `UiLayoutAllowList`. One `ui offenders=N scope=hud|menu|overlay page=.. reason=.. U1..U6=.. allowed=.. panel=WxH orient=.. safe=..` Info per scan + one rate-limited Warn per offender (`ui offender U2 scope=.. doc=.. el=Name [x,y,wxh] other=.. gap=..`). Scope `hud` = Game scene, round Active, arena uncovered; `overlay` = Game scene otherwise; `menu` = Bootstrap.
- **Rules as built:** U1 HUD clusters (LeaderboardPanel, TimerContainer, StatusStrip, JoystickBase, each hex as a DISC of the 80 px ring radius x its rest scale, HoldHint, event-banner plaque) gap >= 8; menus/overlays: Buttons + text Labels overlap unless containment/ancestor (in-match HUD docs skip this, their U1 is the cluster rule). U2 Button / interactive hex / joystick / class tile / deck card / slot box / seat (picking Position) >= 116x116 and >= 19 px apart; hexes measured at REST scale (the 1.12 held pop is feedback, not layout). U3 measured text vs content box (nowrap: width; wrap: height at the content width), Labels partly off the panel; ellipsis allow-list `.cw-lb-name`, `.cw-me-pod__name`. U4 `fontSize x world scale` >= 28 (Game scene) / 30 (menu), menu captions allow-listed at 28 (build stamp, monogram, slot number, card badge, STARTER tag, `--long` card name). U5 targets, clusters and text inside `SafeAreaSource.Current` (scrolled content exempt). U6 every element within depth 4 carrying `layout--portrait|landscape` has exactly one, matching the panel (AbilityLab doc allow-listed, D10).
- **Gate:** `merge.ps1` new category **UI** (one finding per source: offending hud scans / hud scans, worst rule counts, first line) + `UI hud scans : N` in the summary; `verify.ps1` fails on UI and, with `-RequireUi`, on 0 hud scans; `scenario-pc.ps1` passes `-RequireUi` (`-NoUiRequirement` for pre-WP8 builds). Menu/overlay offenders are WARN lines only. Selftest fixtures `ui-fixture` (fails: UI=1) / `ui-clean-fixture` (PASS with -RequireUi, a portrait run); old captures keep UI=0 and their verdict. Also fixed: selftest's `B10 clean` assert was case-insensitive and failed whenever the temp GUID contained "b10" (flake).
- **Menu coverage:** `-cw_menushots [main,settings,disconnect,class,gear,coop,coopjoin]` (`MenuShotsDriver`, dev tools): after the menu is built it shows each page through the new dev hook `MenuUiController.AutoTestShowPage(id)` (no handler pressed; THE COOP only in Solo / Join mode, never Host = no UGS lobby; the disconnect sheet with REJOIN shown disabled), waits 1.2 s, requests a probe scan tagged `page=<id>` and saves `<logdir>/shots/menu-<page>[-<tag>].png`. `MenuUiController.AutoTestIdle` now also waits for `MenuShotsDriver.Holding`, so `-cw_autosolo/-cw_autohost/-cw_autojoin` start after the walk (~12 s; AutoTestDriver's menu wait is 60 s). `-cw_touchhud` pins `TouchControlsController.DebugForceMode = Touch` so a PC window is judged on the phone's thumb arc. Both keys are known to `AutoTestConfig` (one `case` line, as is the pre-existing `cw_safearea`, which used to log "unknown key").
- **Captures:** `tools/ui_capture/capture_orientation.py` runs scenario-pc solo per size (540x960, 960x540, 1080x2400 as its 540x1200 stand-in, 2400x1080, 1920x1080; phone sizes with `-cw_touchhud`, optional `--safearea`), collects PNGs + UiProbe lines into `Captures/orient-<utc>/<size>/` and draws `contact.png` with each image's verdict. Usage: `tools/ui_capture/README.md`.
- **SafeAreaSource:** the `-cw_safearea` override now also works in `CLUCKWARS_DEV_TOOLS` players (the test-session EXEs are non-development builds, so it was silently ignored there). `MatchCamera.LogVisibleGround` (C1 `VisibleGround` line) has the same `UNITY_EDITOR || DEVELOPMENT_BUILD` gate and therefore does NOT log in those EXEs - not changed here (WP6 file).
- **Expected first-run offenders (from USS, not yet measured):** in-match HUD, default 960x540 desktop strip: none predicted (closest: event banner plaque 11 px above the 0.75-scale hex discs). Touch HUD (`-cw_touchhud`): Ability2/Ability3 boxes 10 px apart (U2, allow-listed); portrait touch: hold hint (bottom 560) vs event banner (bottom 600) overlap if both show (U1, transient); portrait LbOrd "2nd"/"4th" at 28 px in a 44 px box is borderline (U3). **Portrait WITHOUT `-cw_touchhud` (desktop strip): the status strip (x 40..320) overlaps hex a1's disc whenever a status row shows -> UI finding** (the known "portrait desktop/pad has no spec layout" gap; not allow-listed). 4:3 touch: banner plaque reaches hex a4's ring (U1). Menus (not gated): U2 spacing - deck cards 10 px, class tiles 14 px, slot boxes 16 px, mini buttons 12 px apart (< 19); portrait main menu title and cast row cut (U3, WP9 work).
- **First live run (sessions 20261022-231821/-232117/-232429/-232744, EditMode 2453/2453, matrix FAIL on UI only) -> fixes, not allow-listed:** (1) U3 `StatusGlyph0/1` emoji 44 px in a 42 px content box (the Label's default 2+2 px padding): `.cw-status-glyph` padding-left/right 0 (box 46 px unchanged; covers touch, portrait and the desktop strip). (2) U3 `IntroNumber` box (350 px line box of the 250 px digit) started 2 px above the panel at 1080 (and ~20 px above on 966-high 20:9): `.cw-intro-stack` is now an absolute top band `height: 32%; min-height: 352px` (centre at 16% where it fitted, as before; clamped on short panels; portrait identical); `MatchStandingsTests` / `Phase7ChunkC1Tests` re-pinned to the band. (3) The probe now judges every element at its own scale 1 (`UiLayoutRules.Unscaled`; the slam / held pop / pip pop are juice), ancestors' scale still applies; U4 uses the parent's scale. Portrait pass from the USS: `.layout--portrait .cw-lb-ord` 44 px with default padding left 40 px of content for "2nd"/"4th" at 28 px -> 48 px, padding 0. Still open (not fixable in WP7 USS alone): the desktop status strip vs hex a1 in PORTRAIT without `-cw_touchhud` (moving the strip needs `HudControlZones.StatusStripDesktop*` to follow - other agent's file); portrait touch hold hint (560) vs event banner (600) when both show (transient, first five holds). Overlay (not gated): `MeBackBtn` "BACK TO LOBBY" 288 > 286 px content.
- **Panel size is NOT area-scaled (orient-20261023-000540, 1080x2400 row FAIL):** one PanelSettings asset (`Resources/PanelSettings.asset`, used by every UIDocument: Bootstrap, Game x3, AbilityLab x2; no runtime override, no second asset). UI Toolkit's ScaleWithScreenSize + MatchWidthOrHeight 0.5 blends LINEARLY: `scale = (W/1920 + H/1080)/2` (UGUI's CanvasScaler is the log-space/area one). Measured = formula: 960x540 -> 1920x1080, 2400x1080 -> 2133x960, 540x960 -> 923x1641, 540x1200 -> 776x1724; a real 1080x2400 phone is 776x1724, the Pixel 10 Pro 1080x2410 773x1725 (the panel depends on aspect only, so the half-size windows ARE faithful stand-ins; the spec's 966x2147 was wrong). At 776 px the landscape hex arc (515 px from the right) overlapped the stick (80..360) and the strip: a real phone overlap. Fixed: TouchControls.uss "PORTRAIT TOUCH LAYOUT" (before the desktop block so the desktop / pad strip still wins): 2 x 2 hex grid a1 (80,95) a2 (80,270) a3 (260,270) a4 (260,95) from the bottom-right (boxes 30 / 25 px apart, ring discs 20 / 15 px, right column clear of the ~80 panel px edge-cancel arm band), stick and status strip at left 40; fits down to a 749 px panel; landscape untouched. Develop gate (orient-20261023-184914, 540x960) caught a2/a3 at 7.7 px: the first grid (pitch 174) minus the 10 px denied-press bump (a horizontal `translate` shake) caught mid-scan; fix both ways: column pitch 180 (bump-proof, `UiLayoutRulesTests.PortraitGrid_ClearsEveryRule_OnEveryPortraitPanel` pins it at 773..1192 px) and the probe judges an element's own translate as juice like its own scale (`UiLayoutRules.Untranslated`). `HudControlZones.PanelSize` now uses the linear rule and mirrors the portrait numbers (`TouchHexRightBottomPortraitPx`, `JoystickLeftPortraitPx`, `StatusStripPortraitLeftPx`); `Phase8ChunkDRivalArrowTests` pins the four measured panels and parses the portrait rules; `MatchHudPortraitTests` gesture bar on 1724. Spec §0 corrected (table + note; read 776 where it says 966). `capture_orientation.py` prints the measured vs expected panel per size. Pure tests of Phase8/MatchHudPortrait/UiLayoutRules/EdgeArrowSpread/FloorRivalArrows/ScreenEdgeProjection pass in a harness (only Unity-native ones skipped). Note: the floor-ring radius rule reads `HudControlZones`, so its portrait / 4:3 radii move with the corrected panel (FloorRivalArrows pure tests still pass).
- **Outstanding:** EditMode in Unity; a first `capture_orientation.py` run on a fresh dev-tools build; triage the first hud findings (fix USS or add a reasoned allow-list entry); WP9 menu USS against the menu offenders.

## 🛠 WP7 match HUD portrait + info zones (C5/C6/F6) - working tree, compile-checked outside Unity (pure tests run in a harness), NOT yet run in Unity
- **Goal pill (both orientations, C5):** `#WinTargetBadge` moved into `#TimerContainer` (MatchTopBar.uxml); the timer column is `flex-direction: column; align-items: flex-end` and the pill `align-self: flex-end`. The only landscape visual change besides the info-zone rule.
- **Portrait overrides (match HUD only; menus are WP9):** MatchTopBar.uss `.cw-topbar.layout--portrait { height: auto }`, `.layout--portrait .cw-topbar-layout { min-height: 316px; padding-bottom: 40px }` (band = full four-row board + 40 px fade, constant while the phone board is compact), leaderboard container flex 1/1, min-width 0, max-width 640; panel stretches; rows 52 h, ord 44/28 px, dot 32, name flex 1/1/min 0 (ellipsis) 30 px, bar basis 72 / min 40, score 64 / 30 px never shrinks; timer column flex-shrink 0 + margin-left 16, timer 44 px, padding 8/24; pill 28 px. TouchControls.uss: status strip width 280 (right edge = joystick's 360), `.cw-status-value` min-width 72. MatchOverlays.uss: `.cw-eventbanner.layout--portrait { bottom: 600px }`, plaque max-width 90 %; `MatchOverlaysController` binds the shape classes onto `#EventBanner` measured on `#OverlayRoot` (GET READY still never sees them). `MatchHud.cs` only had its doc comment updated (the banner position is USS).
- **Info zones (`HudControlZones.BuildInfoZones`):** top band (landscape 330 px from the top; portrait safe top + 276 px) and the status strip while `TouchControlsController.StatusRowCount > 0` (rows x 70 px, touch 80/380, desktop/pad 40/60). `CurrentInfo(cam)` / `CurrentAvoid(cam)` (control + info) share the `Current` cache, whose key gained the row count. The "status strip is deliberately not a zone" remark (CW-009) is rewritten: C6 overrode it.
- **Clear viewport (`ScreenEdgeProjection`, both orientations per F6):** new `ClearBand` (full-width top/bottom info zones cut the chevron band at their inner edge minus clearance), `IsInClearViewport`, `ClampToClearViewport`, a `TryProject` overload taking info + avoid zones, `InfoZoneCoverage` (share of the VISIBLE body+plate rect inside info zones + centre of the covered piece) and `IsUnderInfoZone` (in at 50 %, out below 40 %). Off-screen now = outside the clear viewport; class remarks updated (the old unit-rect contract holds for the overloads without info zones). **Landscape consequence:** a chevron for a rival above the screen now sits at the 330 px band's lower edge (viewport y ~0.65 at 16:9) instead of y 0.83.
- **RivalIndicator + ChickenNameplate:** a rival >= 50 % under an info zone gets `HidesNameplate` (the nameplate deactivates its label object and refits when shown again), keeps its ground ring, and gets a chevron at the zone's edge aimed at the covered piece. The spread pass runs on the clear band with the avoid zones and re-aims at each chevron's stored target. No new per-frame allocation (cached lists, 3 extra projections per rival).
- **Tests:** `Phase8ChunkDRivalArrowTests` (+ RivalIndicator source pin updated; info zones mirror MatchTopBar/TouchControls USS incl. portrait; band == four-row board; zones never overlap controls; clear-viewport sweep landscape all modes + portrait touch; band-edge pin both orientations), `ScreenEdgeProjectionTests` (clear-rect clamp, ClearBand, 50 % rule, coverage), new `MatchHudPortraitTests` (pill move, every portrait override, 28 px floor, landscape base rules unchanged), `EdgeArrowSpreadTests.StatusStrip_IsNotAnArrowSafeZone` replaced by `StatusStrip_IsAnInfoZone_OnlyWhileItHasRows_NeverAControlZone`.
- **Needs the Editor:** EditMode unfiltered; Game View captures at 540x960, 1080x2400 and 960x540 (and 1920x1080): GET READY, mid-round with SLOW on + a rival off-screen + a rival under the top band, the hold hint, an event banner. Check: no timer/score overlap in portrait, pill under the timer in landscape too, no clipped board names except ellipsis, banner clear of the hexes, chevron below the band with no nameplate and the ring still drawn. ui-designer review.
- **qa-reviewer follow-ups (working tree, compile-checked, pure tests run in a harness, not yet in Unity):** (W5) a rival under an island info zone (the status strip) now gets its chevron pinned to that zone's nearest grown edge, next to the bird (`ScreenEdgeProjection.TryPinToIslandEdge`; full-width bands still cut the band; off-frame targets still slide along the frame edge); remarks and tests agree. (W6) `TouchControlsController.StatusRowCount` resets on `OnDisable` and while unbound; `HudControlZones` ignores a disabled controller. `[DefaultExecutionOrder]` puts `ChickenNameplate` after `RivalIndicator`; an under-HUD rival with no arrow keeps its nameplate; banner 600 px is pinned against the hex rules (531 px + gesture bar + 8 px). **Resolved 2026-10-23 (decision 1a): 290 px** (was pending: landscape top band 330 (fade counts) vs 290 px = the single switch `HudControlZones.LandscapeTopBandIncludesFade` (at 290 the lower ~34 px of the four-row board hangs below the zone; accepted)).
- **Known gaps:** portrait desktop/pad (no spec layout): the desktop status strip overlaps the centred hex strip; the hold hint (bottom 560) can overlap the portrait banner (600) when both show; the landscape band is the full 330 px gradient, so a rival in the clear middle between board and timer also loses its nameplate.

## 🛠 WP6 orientation classes, round lock, portrait framing (C1-C5) - working tree, compile-checked outside Unity, NOT yet run in Unity

- **`UI/LayoutClasses`** (pure `Classify`/`Apply` + `Bind(measured, target)` on `GeometryChangedEvent`): `layout--portrait`/`--landscape` (exactly one), `--tall` (h/w >= 1.95), `--short` (h < 1100), `--narrow` (1 <= w/h < 1.55). Thresholds live only there. Replaces `MenuUiController.UpdateLayout` and the waiting-room block in `MatchOverlaysController` (classes still land on `#LobbyOverlay` only, so the intro GET READY plate is untouched); `MatchHudController` (on `#TopBarRoot`) and `TouchControlsController` (on `#TouchRoot`, separate from `UpdateLayoutMode`) bind it measuring the document root. **Rule change:** portrait is no longer `--narrow` (it was, via w/h < 1.55); every narrow USS rule got an identical `.layout--portrait` twin (CluckWarsTheme.uss x11, MatchOverlays.uss x4) so S0 is visually neutral; WP9 replaces the twins with real portrait styles.
- **`UI/OrientationPolicy`** (added by `MatchHudController.Awake`, no scene edit): free rotation in menus and the waiting room; from `Starting` through `Ended` the `Screen.autorotateTo*` switches are narrowed to the held orientation, restored on `WaitingForPlayers` / leaving the Game scene. Reads the replicated `GameManager.State` only. `ProjectSettings.asset` upside-down portrait 1 -> 0 (C5). Logs `Orientation locked to ... / unlocked (...)`.
- **`Visuals/OrientationFraming`** (pure) read by `MatchCamera.ApplyCamera` every frame from `_camera.aspect`: landscape = authored 5.6 / -6 / chicken centred at every aspect (C2); portrait s = min(5.6/a, 12.5), chicken at fy 0.55 (T 0.15, B 0.25), near = min(-6, distance - s/tan30 - 5.5/sin30). **Deviation from the spec formula** (`- 6.2`): that leaves 3.1 m of tree clearance at the bottom edge where `Phase8ChunkA6Tests` asks for 5.5 m; the corrected term gives -13.24 (9:16) / -17.55 (9:20) / -17.65 (cap) instead of -8.4 / -12.8 / -12.9. Dev builds log `MatchCamera VisibleGround aspect= s= L= D= G= fy= near=` on every aspect change. `MatchCamera` now self-injects `ILogService`.
- **`-cw_safearea l,b,r,t`** (dev builds, screen-pixel insets) via `UI/SafeAreaSource`, read by both `SafeAreaPadding` and `HudControlZones.SafeInsets`; a malformed value is an `Error` line (`SafeArea`), the real safe area is then used.
- Tests: `OrientationFramingTests` (+ `OrientationFramingSceneTests` against Game.unity), `LayoutClassesTests` (+ `SafeAreaSourceTests`), `OrientationPolicyTests`.
- Follow-ups (review round 1): `Classify` casts its quotients to float (Mono divided at double precision, so 1000x1950 was not "tall" and the first EditMode run failed); `MatchCamera.OnValidate` always frames landscape (`OrientationFraming.FramingAspect`), so a portrait Game View cannot write portrait values into Game.unity; the portrait focus offset eases in over aspect 0.9..1 (`FocusBlendAspectBand`), no camera jump through square, phone/landscape values unchanged; lock/restore is a pure `OrientationLockState`.
- **Needs the Editor:** EditMode unfiltered; Game View captures at 1920x1080, 2400x1080, 1080x2400, 1080x1920 (menus unchanged in landscape and portrait vs HEAD; HUD unchanged in landscape; portrait chicken at ~55 % height, no tree slicing at the bottom edge); re-capture `FenceFadeRules.TargetHoleOnScreen` / `ArenaWarmupFraming` fixtures in portrait. **Needs a device:** the round lock (rotate during GET READY / results / waiting room). render-pipeline-artist to review near clip and the Mobile 30 m shadow distance at s = 12.5.

---

## 🛠 Edge-arrow spread (CW-022/008) + chicken stands up before the countdown (CW-021/006) - working tree, NOT yet run in Unity

- **CW-022 (Maestro: spread stacked arrows = yes; status strip NOT a safe zone):** two rivals pushed off one edge by one HUD control zone clamped to the same point (measured 2400x1080: touch (-0.3, 0.2) and (-0.3, 0.3) both -> (0.05, 0.44); desktop (0.45, -0.3) and (0.5, -0.3) both -> (0.34, 0.05)). New pure `Visuals/EdgeArrowSpread.Spread` walks the band perimeter for the nearest slot that is clear of placed arrows (ellipse, `FeedbackTuning.RivalChevronSpacing` 1.2 chevron sizes) and outside every zone; a lone or already-separated arrow is never moved; deterministic. `RivalIndicator` queues each chevron's LateUpdate placement and one shared pass (`Application.onBeforeRender`) re-places only the moved ones, re-aiming the bearing (`ScreenEdgeProjection.BearingToward` / `TargetViewport`). Zones unchanged (`HudControlZones` still controls only). Tests `EdgeArrowSpreadTests`.
- **CW-021 root cause (not a pose/animation problem):** chickens spawned and round-reset at Y 0 (+0.05) but the pivot is the capsule centre (h 1.6), so the bird sat half under the grass until the first `CharacterController.Move` at GO. **First attempt (a per-tick settle `Move` while `!IsMatchRunning`) was rejected by the matrix:** it overwrote the CW-221 round-reset teleport (`Respawn check … dist_to_corner=30.84`, 7-28 INVARIANT failures in every mode). **Shipped fix:** no `Move` before GO; `Visuals/ChickenGround.StandingPivotY` gives the standing pivot height (0.88 at scale 1) and both `ApplyPendingTeleport` (target y) and `SeatOnGroundAtSpawn` (state authority, in `Spawned`) use it. Rule: `StandingHeightTests` (real `Chicken.prefab`: the old 0.05 buries the capsule 0.75 m). Matrix on that build: solo/shared2/shared4 PASS, INVARIANT=0 in all six runs; remaining SYNC findings are the CW-226 cs pattern. Heading above says "not yet run" is obsolete for CW-021.
- Maestro steps: let Unity generate nothing (metas are committed alongside), run EditMode, then a PC solo match: at GET READY and at "3" the bird stands on the grass (feet ring and body above the ground), and nothing can be cast until GO. Rival arrows: park the local bird in a corner so two rivals are off-screen behind the same HUD zone.

---

## 🛠 PC-matrix follow-ups CW-231 + CW-226 (2026-10-21) - working tree, NOT yet run in Unity

- **CW-231 (cooldown survives the reset, shared4 session 150220 rounds 3+4, P3 = client4's Assassin):** a Death Mark placed in the last ~1 s of a round lived through the end screen; the reset teleport put the target 30-56 m away, the next tick fizzled the mark on range and `AssassinExecute.FizzleMark` re-armed a 5 s cooldown *after* `EndAllForReset` had cleared every slot (fizzle 15:04:30.56, invariant 15:04:31.71 = 3.85 s left, logged 3.88/3.78 on all four peers). Fix: `AssassinExecute.ResetForNewRound()` drops the mark without the fail cooldown; `ChickenController.RPC_ResetControlStates` calls it before `EndAllForReset`. Also the fizzle log printed `301m` for 30.1 m (`{dist:0.1}` format) - now `0.0`. Test: `RoundTeleportRulesTests.RoundReset_ReachesEveryComponentThatArmsACooldownOfItsOwn_CW231` (scans every script that calls `TriggerCooldown`; fails on HEAD). Live gate stays the in-game `cooldowns-zero` invariant.
- **CW-226 (hostleave session 150533 SYNC=4):** by design, not a replication bug. In both findings the odd peer out is the chicken's owner (client4 owns P2, client2 owns P3) and the pairs swap between the two heartbeats (owner Free/Slowed, remotes Slowed/Free): the owner prints its newest tick, the others their newest snapshot, and a pile/collision slow toggled near both heartbeats. `merge.ps1` now counts a mismatch in ANY Sync field as persistent only while at least one side stays constant over the consecutive beats (both sides changing = lag; also clears the 153100 pile-refill SYNC); the 225001 shape (owner Slowed, remotes Free, 3 heartbeats in a row) is still reported. New dev-tools Sync fields: `fl=N` (flag changes this peer saw since the last line), `own=1` and `src=Collision+Pile+Ability` on the owner; merge appends `[owner=.. src=.. fl ..]` to cs findings. Tests: `InstrumentationProbeTests.SyncLine_OwnerDiagnostics_FlipsOwnSources_CW226`, selftest `fixtures/cs-fixture` (old merge flags its lag case; new one does not). No `[Networked]` layout change, no new RPC, no prefab wiring.
- Maestro: EditMode, `selftest.ps1` (already green here), then `scenario-pc.ps1 -Mode shared4 -Rounds 3` and `-Mode hostleave -Rounds 3` x2-3.

---

## 🛠 Build guards: UGS cloud project id + pinned app id (CW-200, CW-201) - working tree, NOT yet verified in Unity

- **CW-200:** `CluckWarsBuildMenu.Build` now runs `EnsureCloudProjectId` first. If `cloudProjectId` in PlayerSettings is empty/invalid it injects `CW_CLOUD_PROJECT_ID` (env) or the project id constant (`BuildGuards.UgsProjectId`), reads it back, and throws `BuildFailedException` (non-zero batch exit) if still invalid. The injected value is restored after the build so `ProjectSettings.asset` shows no diff. Pure rules live in `Assets/_Game/Scripts/Editor/BuildGuards.cs`.
- **CW-201:** Android and iOS `applicationIdentifier` pinned to `com.cluckwars.game` in `ProjectSettings.asset` and re-asserted by the Android/iOS build setup. Old installs (`com.DefaultCompany.CluckWars`, `com.UnityTechnologies.com.unity.template.urpblank`) must be uninstalled from test phones; PlayerPrefs do not carry over. `tools/test-session/*.ps1`, `docs/TESTING.md` and `.claude/skills/coop-test` updated; `~/.claude/skills/coop-test` (user-level copy) is Maestro's to update.
- Tests: `Assets/_Game/Scripts/Editor/Tests/BuildGuardsTests.cs`. Maestro steps: let Unity generate the `.meta` files for the two new scripts, run EditMode, do one headless Windows build and confirm `Application.cloudProjectId` is non-empty in the player log.

---

## 🛠 Assassin execute pays (CW-050) - working tree, NOT yet run in Unity / multi-client

- Hand-ported from unmerged `fix/assassin-execute-credit` (692736f, 86fe81c), re-derived against 7cb18c6's hardened transfer. Not a blind port: that branch passed `_cargo.Id` to `RPC_TransferAllToBountyBag`, which `TryResolveExecutor` (resolves an `AssassinExecute`) would now reject on every execute. The transfer keeps `Id`; only the removal changed.
- **Kill credit:** `Press` passes `_combat.Id` to `RPC_ExecuteRemoval` (`CreditKillToAttacker` resolves a `ChickenCombat`; the old own-`Id` never resolved, so no execute ever scored a kill).
- **Loot credit:** the victim's authority no longer writes the assassin's `BountyBag` through a proxy (lost in Shared PvP). It drains, then reports the amount it actually zeroed via new `ChickenCargo.RPC_CreditExecuteLoot` to the assassin's authority. That RPC checks the sender like `RPC_RefundRefusedSteal` does, and only pays against a pending record `Press` wrote via `ExpectExecuteLoot`, capped at `StealRules.ExecuteLootCap` (victim capacity or visible cargo). Paid once, inside a 2.5 s window (`StealRules.ExecuteLootWindowSeconds`, a separate ledger built through the new `PendingStealLedger(windowSeconds)` constructor). Recording and amount resolution are pure `StealRules` helpers that production and the tests both call. Follow-up: CW-230 (caller checks for the removal and kill-credit RPCs). Food a stunned victim banks before the drain lands is no longer paid out twice.
- Steal-proof gate kept: shelled victims keep cargo; removal + flat bounty still apply. `Press` now checks the victim (Cargo, Combat, !IsRemoved) and its own siblings before it pays anything.
- Tests: `Assets/_Game/Scripts/Editor/Tests/AssassinExecuteCreditTests.cs`. Its structural tests fail on HEAD and on the fix branch. `StealProofTests.DeathMark_*` now anchors on the brace-matched `Press` body (shared `AssassinExecuteCreditTests.MethodBody`) instead of a fixed character span. Verified outside Unity only (scratch `dotnet build` + reflection runner): everything that does not need the Unity engine passes. Maestro: run EditMode, then a 2-client Shared execute (assassin on client A, victim on B) and check bounty bag + Kills.
- No prefab wiring. No `[Networked]` layout change. One new RPC, so all peers must run the same build (they already must).

---

## ✅ Test-session instrumentation (2026-10-20, branch `test/instrumentation-2026-10-20`) - EditMode 1938/1938

Dev / diagnostic only, read-only toward gameplay (no `[Networked]` writes, no RPCs, no new networked objects). Spec: the plan on backlog item BL-336 §2; how to use it: `docs/TESTING.md` ▸ "Test-session instrumentation".
- **Gate:** `CluckWars.Diagnostics.DevTools.Available` (`CLUCKWARS_DEV_TOOLS` || `Debug.isDebugBuild`; Editor counts) is the one gate (MenuUiController's Dev Mode uses it). Build menu: **Cluck Wars / Build / Test Session (Windows + Android, dev tools)**, or `-cwDevTools` / `CW_DEV_TOOLS=1`, adds the define (still `BuildOptions.None`; Frame Timing Stats on for that build only). Production builds unchanged.
- **Every build:** log lines are `[HH:mm:ss.fff UTC][mm:ss.fff uptime][Level][Source] msg` (`LogLineFormat`); one `Session sha=.. device=.. quality=.. perfMode=..` line at boot (+ `SessionChange`); reveal breadcrumbs (`Cover on/off`, `GET READY held`, `Render tier`, `Reveal first-use <hitspark|invisibility|fencehole|telegraph>`) and Fusion join/leave/master/shutdown lines with the cover + match state.
- **Dev-tools builds:** `PerfProbe` (Perf: hitches > 50/100 ms + 5 s summary with p95/p99/FrameTimingManager), `SyncHeartbeat` (Sync, Debug: same-tick per-peer state every 2 s), `VisualProbe` (Visual: error/unsupported shaders, null materials, NaN, out-of-arena, chickens with no renderer; at reveal, every 10 s, F9 / 3-finger tap / overlay button), Fusion `Net rtt= loss=n/a` every 5 s, `DebugHud` added to Game scenes with a five-tap top-left toggle (Developer Mode) and probe lines, and the **auto-test** (`cw_autohost`, `cw_autojoin CODE`, `cw_class`, `cw_autostart N`, `cw_autoloop N`, `cw_autoplay`, `cw_devmode`, `cw_hud`; Android intent extras, CLI, or `AutoTest.EditorConfigure`).
- **Build stamp:** `BuildInfoWriter` writes `Assets/_Game/Resources/BuildInfo.json` before each build and deletes it after (also on a failed build). Should be in `.gitignore` (+ `.meta`) in case a build is interrupted.
- **Not verified on device yet:** player builds were not run in this pass (the architect builds after review); `AndroidApplication.currentActivity` intent-extras path, FrameTimingManager numbers on the Pixel 9 and the auto-test end-to-end need the session's first run. No Maestro prefab wiring needed (everything installs from `ProjectInstaller` / at runtime).

## ✅ Arena reveal gate (2026-10-19): the Game scene shows the arena only when fully ready - EditMode 1899/1899

**Problem:** loading the Game scene showed cyan async-compile placeholders on a cold Editor, first-use shader pops, pop-in (fence holes / ghost / haze / hedge / mound variants) and the camera swinging into place. **Now:** an opaque `#ArenaCover` (ink rgb(20,10,4), first child of `#IntroOverlay`, visible by default in `MatchOverlays.uxml` so frame 1 is covered) hides the world until this peer's arena is ready AND the round's intro is armed.
- **What is held (local readiness, nothing networked):** `IArenaReadiness` (`ArenaReadinessDriver`, bound in `GameInstaller`, ticks from the scene's first frame, also while the multiplayer waiting room is up). Gates, each latched with its time: `Scene` (manager, local non-decoy chicken, every `ChickenController.PresentationReady`, all `MapGenerator.ExpectedBaseCount` bases, all `ExpectedPileCount` piles), `Tier` (`MatchCamera.RenderTierApplied`, `FencePerformanceSwap.Settled`, `SurroundHazeSwap.FirstSyncDone`), `Warmup`, `Camera` (`MatchCamera.FollowSettled`). Ready = all gates or `ArenaReadinessTracker.MaxSeconds` 15 s (`TimedOut` + pending gates are logged, Warn). Log lines (Source `ArenaReadiness`): one Info per gate, one summary `Arena ready in X s (last gate: Y; warm-up Z s, N overview frames, editor compile wait W s)`; `MatchOverlays` logs `Arena revealed (...)`.
- **Warm-up (`ArenaWarmupSequence`, pure + `IShaderCompileProbe`, Editor-only `ShaderUtil.anythingCompiling`):** A = `MatchCamera.BeginWarmupFraming` (whole arena + 14 m surround, same camera / RT / post / haze, same yaw, pulled back along its axis) with the variants forced on: `ChickenVisuals.SetWarmupGhost` on every live chicken (ghost twins), `FenceFadeDriver.SetWarmupKeyword` (`_CW_FENCE_FADE`), `ArenaWarmupProxies` (URP unlit particle material = every `ChickenVFX` / `HitFeedback` burst, Sprites/Default line = `TelegraphShapes` / `ControlStateVFX`); >= 3 rendered frames and no shader compiling. B = same framing, overrides released, same wait. C = camera back in follow mode and SNAPPED (also: the camera now snaps on the first frame the local chicken exists instead of swinging). Per-step cap 6 s (Warn). A chicken class not yet shown (joiner / late bot) re-runs A/B while `State` is not Active/Ended (`IsReady` reads false meanwhile). Skipped: `FloatingCombatText` font material, ability-zone prefabs (networked, spawned by the first cast), `RingGhost` (needs a ring overlapping a mound), Android PSO-level warm-up beyond the 3 overview frames.
- **Sync:** `GameManager.TickLocalSettle` feeds `SettleTracker` `MatchFlowRules.LocalWorldUp(chickenUp, arenaReady)`, so `RPC_ReportSettled` only goes out once this peer is ready and the authority's `IntroArmGate` arms the 3-2-1 when every peer is. `IntroArmGate.MaxWaitSeconds` 8 -> **18** (> 15 + 0.4 settle + margin, pinned by a test: in solo the authority IS the local peer). Gameplay clock unchanged: `IsMatchRunning` false through Starting + 3-2-1, `MatchTimer` armed in `StartMatch`.
- **Fake (held) countdown:** if the master's cap armed the intro while THIS peer is not ready, the cover stays up through the 3-2-1 (digits are drawn over it: they sit after the cover in the UXML) and reveals the moment it is ready. `ArenaCoverRule` (next to `IntroOverlayRule`): revealed once per scene load when ready AND state Active/Ended (never in Starting, even if locally ready); never hides the opaque lobby / match-end overlays (waiting-room time does not count towards the cap); gone while leaving; safety nets = no-manager timeout (`IntroOverlayRule`, 10 s) and 30 s of actual cover time (Error). PLAY AGAIN rounds keep today's GET READY card + scrim only. Reduced Motion: instant (no 0.25 s fade).
- **Measured (Editor, PC tier, Performance Mode OFF, solo; driver clock = real seconds from the driver's first frame):** BEFORE with Library/ShaderCache cleared (`Captures/arena_reveal/before_cold/`): the arena was cyan (placeholder, up to 75 % of the frame) from the first digit through GO and ~1 s of play (frames #7-#45). A plain Editor relaunch does NOT reproduce it (on-disk variant cache; `before_relaunch_only_run1/2` clean) - `--clear-shader-cache` does. AFTER cold (`after_cold/`): ready 7.76 s (Scene+Tier 1.11 s, warm-up 6.65 s = 439 overview frames, compile wait 5.42 s, step A hit its 6 s cap), covered 9.6 s, 0.000 % placeholder pixels in every visible frame. AFTER warm (`after_warm/`): ready 0.94 s (warm-up 0.17 s, 6 frames); reveal at the same moment as before the change (~1.5 s after the first frame). Mobile quality level warm (`after_mobile/`): ready 0.98 s, clean. PLAY AGAIN (`playagain/round2`): cover stays hidden, GET READY + 3-2-1 + GO as before. Legit teal in the world (own-pad ring) measures 0.014-0.05 % (threshold 0.2 %).
- **Capture tool:** `python tools/ui_capture/capture_arena_reveal.py <out> [--cold [--clear-shader-cache]] [--mobile] [--playagain] [--analyze-only]` (+ `capture_arena_reveal.cs.txt`): real Solo match, a ScreenCapture every ~100 ms from the first Game frame to GO + 2 s with per-frame telemetry, placeholder-pixel analysis (exit 1 on > 0.2 %), contact sheet + reveal zoom. Needs no bridge calls during the load. NOTE `intro_probe.py` is stale (its `RecAudio` lacks `IAudioService.SetMusicVolume`).
- **Review fixes:** (1) GET READY's "Waiting for ..." line is never shown for THIS peer (`WaitingLineRule`; other peers still see the name). (2) `GameInstaller._useArenaReadiness` (default true); `AbilityLab.unity` sets it 0 and binds `NullArenaReadiness` (no arena to warm). Verified in Play on AbilityLab: no driver, camera not reframed (ortho 5.6, follow), solo GameManager Active, no new Errors.
- **Tests:** `ArenaRevealGateTests` (40): tracker (24 gate orders, latch, cap, pending names), warm-up sequence (order, min frames, compile wait, step cap, re-run, abort), framing fit (5 aspects x 4 seats), cover rule (frame 1, Starting, lobby / match end, latch, cap, late joiner), settle-after-readiness, `IntroArmGate` cap invariant, GameManager source guard, warm-up ghost override, UXML / USS guards. Full suite 1899/1899 (the D1 Mobile-centre test failed once per full run with hue ~200 = cyan placeholder after the shader-cache clear; passes on rerun, known cold-start flake).
- **What draws above the cover:** only `#LeaveSheet` (Esc / Back, intended) and `#HostLeftNotice`, both after `#IntroOverlay` in the UXML. `MatchOverlaysUI` is UIDocument sorting order 100, above `TouchControlsHud` 95 and `MatchTopBarUI` 90; the legacy UGUI HUD / world-space nameplates / arrows rendered below it in every covered capture (mean luma 18.5-18.7 = ink + plate).
- **Pixel 9 verification (not done here):** `adb logcat -s Unity:* | grep ArenaReadiness` (gate times + summary; expect a Warn only if a step capped); the first hit spark / Invisibility / rival fence hole / telegraph show no first-use hitch; ghost + fence-fade programs on real GLES3 / Vulkan; cover over the touch HUD in portrait-safe areas; Reduced Motion; two-peer coop-test (host START with a joiner still warming: GET READY should hold up to 18 s, joiner arriving late into Active is covered until ready).
- **Not verified:** any multi-peer run (host START, joiner, late joiner) - only the rules, the code paths and the solo + PLAY AGAIN runtime; Editor-only compile wait has no device equivalent (devices rely on the 3-frame minimum per step).

---

**CW-218 (lost connection -> "You were disconnected" + REJOIN) - code + EditMode tests written, NOT compiled or run (2026-10-21, no Unity in that session).** `DisconnectRules` (pure, `Networking/`): `Classify(shutdown, transport, leftOnPurpose)` -> Voluntary / ConnectionLost / HostLeft / SessionClosed / Other; the transport reason wins, so the CW-218 phone (`OnDisconnectedFromServer Timeout` -> `OnShutdown DisconnectedByPluginLogic`) is ConnectionLost, no longer "The host flew the coop". `INetworkService.LastDisconnectReason` (set in `OnDisconnectedFromServer`, reset per runner); `IUGSService.LastJoinCode` (create / join; cleared on leave; only the code) + `CheckLobbyAsync` (Open / Gone / Unknown, never throws); `ISessionSelectionService.DisconnectNoticeOnMenuLoad` one-shot. `MatchOverlaysController.HandleShutdown`: ConnectionLost in Host/Join -> sets the flag and loads Bootstrap at once (no 5 s countdown); other exits keep the session-end screen. Menu: `MainMenu.uxml #DisconnectSheet` (USS `.cw-dc-*` in CluckWarsTheme.uss), REJOIN = UGS join by code -> `Mode=Join` -> match scene (fresh late join, nothing restored), failure "The match is over or full." on the sheet; REJOIN hidden for solo / no code / lobby Gone. AutoTest `-cw_autodisconnect <s>` (dev tools): freezes the main thread 15 s that many seconds into the first MP round, then presses REJOIN. Tests: `DisconnectRejoinTests`. **Outstanding:** compile + run EditMode; screenshot the sheet (landscape + portrait); PC run with `-cw_autodisconnect 20` on a joiner (confirm a 15 s freeze really times Fusion out on PC); Pixel: background the app > 10 s mid-round (**needs device**). Known gap: Shared mode join-or-creates, so a REJOIN into a Fusion session that already ended while its UGS lobby is still alive lands alone in a new room (same as JOIN with a stale code today).

**CW-040 (D12 scarecrow slide) - rule relaxed, scene NOT yet changed (2026-10-21).** `Phase8ChunkA5Tests.TallDressingTipClearance(mesh)`: C9 arm-tip clearance is now 3 m for `scarecrow` (walk-through), 4 m for every other tall prop; new test `TipClearanceRule_ScarecrowsRelaxedTo3m_EverythingElseKeeps4m`. A5(a) (collider dressing, 4 m) is untouched. **Outstanding Maestro/Editor step:** slide the 4 scarecrows (`Dress_scarecrow_*` / `InnerProp_*` with mesh scarecrow) ~1.2 m along their fence away from their coop, 4-fold (base 0: (15.20, 23.80) -> about (14.0, 23.80), then rotate by 90 degrees for the others; confirm each stays >= 3.0 m from every arm tip and the A5(c) pile rule), save Map.unity, run EditMode (A5, D12, D11 survey), recapture `tools/ui_capture/capture_d12_overlaps.py`.

## ✅ PHASE 8 chunk D COMPLETE (2026-10-19): final-audit polish D1-D18 + decisions E1-E4 - EditMode 1845/1845

**Chunk D COMPLETE (2026-10-19).** Delivered (commits): D16 `7df0d9a`, D1 `53121b1`, E4 `64aba06`, D2 `5ba9d42`, E3 `419d2d0`, E1 `a76fb6e`, E2 `c4a29d6`, D7 `3fac1ac`, D8 `7e2556b`, D9 `574e7d1`, D10 `2d9c21d`, D3 `7d6f822`, D4 `3f89619`, D5 `e3b8e27`, D6 `7fce027`, D11 `5f147e6`, D12 `f2bab40` (hedge half), D13 `3685aa1`, D14 `18f1718`, D15 `9052a5b`, D17 `4d2d8cf`, D18 `945eb3c`. Final full EditMode run: **1845/1845** (1 min 46 s, `Captures/env3d_after/D/final/editmode_run.log`).
- **Final re-capture** `Captures/env3d_after/D/final/` (`capture_env3d.py`, Performance Mode OFF on both tiers: PC rp PC_RPAsset msaa 4 post on, Mobile Mobile_RPAsset msaa 2 post off, `performanceMode=0` in both `inventory_*.json` capture blocks; pref restored to 1). 4-way strips original / re-audit / final / D-final in `final/cmp/` (+ `cmp/mobile/`), built by new `tools/ui_capture/build_cmp4.py`. NOTE: `env3d_final` was captured with Performance Mode ON (3 000-tri fence), D-final with it OFF (full fence mesh), so fence silhouettes differ for that reason too. **Cold-Editor artefact:** run 1 (`final_run1_cold/`) rendered every free-camera overview with cyan ground (async shader-compile placeholder, both tiers); run 2 (`final_run2_warming/`) still had cyan PC fence panels; run 3 (= `final/`) is clean. It takes about 3 Play passes after a cold start for the PC variants to compile in the Editor; this is the same placeholder as the D3 incident and the concrete case for shader warm-up (below). Regression check against env3d_final (match camera on all 4 seats + centre + GET READY + spawn, 3/4 overviews, PC + Mobile): no pink, no missing objects, fence holes open around own pad / home piles with the cream rim intact, no z-fighting seen, no props in the hedge, no lime strip at the fence foot (hedge meets the fence directly), opposite piles are rotated copies, slow-band halo visible round every pile in the top-down, paths clear of the pad. Intended look changes: PC is softer / hazier (D2 contrast 10, E3 grass desaturation, surround haze), fences warmer (D2 atlas), hedges textured (D4).
- **Mobile cost** (`measure_phase8_cost.py`, fixed corner, bots frozen, Performance Mode OFF, 3 invocations x 3 rounds, `Captures/env3d_cost/D_final_r{1,2,3}.json`): batches / SetPass / tris / Camera.Render CPU median per run: r1 71 / 36 / 216.3k / 1.23 ms, r2 81 / 45 / 275.1k / 1.14 ms, r3 77 / 34 / 273.6k / 0.94 ms; **medians 77 / 36 / 273.6k / 1.14 ms**. Reference: C_final 72 / 29 / 231k / 0.70 ms (its r2/r3: 77/36/271k, 63/25/210k), D11 90 / 50 / 275.3k, D14 band-off 73 / 39 / 254k. Variance is mostly which spawn corner / view each invocation lands in (round-to-round inside one invocation is flat: batches, SetPass and tris do not move; C_final's three runs spread 63-77 batches and 210-271k tris the same way); I did not log the seat per run, so that is the inference, not a measurement. Tris sit +0.6 % vs the D11 run at equal view (273.6-275.1k vs 275.3k), so D12-D18 added no measurable geometry; SetPass 34-45 and batches 71-81 are inside the C_final and D-row spread; CPU 0.9-1.2 ms is higher than C_final's 0.6-0.8 but the D14 runs already read 0.8-1.4 ms with the band off, so it tracks the Editor / D16 tier-MSAA change in the tool, not a chunk D feature. **The tool has no centre-pile or live-bot mode** (it always freezes bots and samples one corner); not hacked in. That measurement stays with the Pixel 9 session.
- **Stays open:** (1) D12 scarecrow slide blocked by the C9 4 m arm-tip rule (needs a decision: relax to ~3 m, move the coop, or slide off the fence line). (2) D13 visible gain is small; >= 3 m off the fence (x <= 21.7) would be a design call. (3) D17 pad lines are the `AbilitySlotOverlay` cone outline, not paths (ui / vfx call if unwanted). (4) **Shader warm-up NOT done:** assessed at half a day to a day, the project has no ShaderVariantCollection / warm-up today (it would also fix the cold-start cyan above, Editor only); goes to the Pixel 9 session. Variants to record: chicken ghost (Invisibility / Smoke Roost / stun), fence holes (own / rival / E2 pad), E3 grass detail, D4 hedge crown + surround grass, D3 mound occlusion, D8 ring ghost + mound stencil mark, D14 band. (5) Two questions for Maestro: Doppelganger decoy colours (recommendation: leave grey) and edge arrows (hide while the rival is on screen, keep out of the joystick zone; `RivalIndicator.cs`, via ui-designer). (6) Pixel 9 + gamepad session: GPU frame time at the fixed corner and centre pile with 4 live chickens, Performance Mode on and off (decides E5); Mobile shadow bias / distance; Performance Mode twin-fence memory; ghost / fence-hole / haze shaders on real GLES3 / Vulkan; haptics, edge cancel, Android Back, two-peer coop-test.
- **Docs:** ART.md section 2 rewritten in D18. `docs/site/index.html` was not touched (no gameplay `.asset` or design value changed in chunk D); one stale line found, see the final report.

Brief: scratchpad `env3d/phase8d_brief.md`; decisions E1-E4 all option a (memory `env3d-decisions-2026-10-15`). Order D16 -> D1 -> E4 measure -> D2 -> E3 -> E1 -> E2 -> D7-D10 -> D3-D6 -> D11-D15 -> D17-D18 -> warm-up -> final re-capture. Editor `CluckWars.PerformanceMode` pref was 1 at session start (restore at the end). Captures `Captures/env3d_after/D/<item>/`.

| Item | Status | Commit | Notes |
|---|---|---|---|
| D16 capture tools per tier | done | see git log | New `tools/ui_capture/capture_common.py` (C# `CapTier` appended to each tool's script + Python `perf_mode()`), used by capture_env3d / measure_phase8_cost / capture_c_rings / capture_d9_piles / capture_c1_fence / capture_d4_fence. RT MSAA from the ACTIVE URP asset (PC 4x, Mobile 2x; was forced 4x); free-camera post re-applied on every `Free()` from `RenderTierPolicy.PostProcessingFor` (PC overviews now get D7 post); Performance Mode set explicitly per run in Edit mode before Play (default OFF, `PERF_MODE=1` for ON), logged per pass (`PASS PC/MOBILE: rp msaa postPolicy matchCamPost performanceMode fencePerfMeshShown`) and in the inventory json `capture` block, restored in `finally`; E3/cost teleports nudge onto a 1.5 m ring or SKIP when within 1 m of another chicken. Smoke `Captures/env3d_after/D/D16/` (E3_PASS=2): PC msaa 4 / post on / perf 0; Mobile msaa 2 / post off / perf 0; pref 1 restored. Python tools only (no EditMode change). Note: cost-tool RenderBench now renders with tier MSAA, CPU numbers vs `C_final*` may shift slightly. |
| D1 mound gold (not lemon) | done | see git log | `Generated/Env/Textures/grain_corn_tile_neutral.png` re-levelled per pixel (PIL, still tiles): luma 231 -> 154, std 14.5 -> 19.8, green x0.965 (PC post pushes ~2.5 deg yellow). Full mound lit top at the match camera (seat 0, yaw 225): PC home 241/238/90 hue 58.7 -> **216/183/59 hue 47.1**, PC centre 241/241/96 -> 225/193/65 hue 47.8; Mobile home 255/249/83 (37 % clipped) -> **214/170/58 hue 43.3**, centre (55 % clipped) -> 225/180/62 hue 43.5, 0 % clipped; grain detail std 2.6-4.5 -> 8.1-8.4 PC. **Judgement call:** the darker tile made a low pile darker than the brown disc (dE00 18/14 -> 5), so `ColorScheme.FoodPileEmpty` 0.40/0.30/0.15 -> 0.71/0.54/0.25 (floor Lerp(E,F,0.35) now #CFA645; formula unchanged; low pile vs disc dE00 9.4 PC / 7.5 Mobile, luma +19/+16; full state unaffected); SO + FoodPileVisuals fallback defaults follow; ART.md tint-floor paragraph. Guardrail `Phase8ChunkD1Tests` (5): real render of a full FoodPile at the MatchCamera pose under each tier's URP asset, mound isolated by drawn/ShadowsOnly pair, R <= 230, hue 39.5-51.5, clipped <= 1 %, grain std >= 4 (old tile fails R/hue/clip). Tools `capture_d1_mound.py`, `d1_mound_metrics.py`. Captures `Captures/env3d_after/D/D1/{before,after,cmp,proposal_empty}`. EditMode 1689/1689. |
| E4 Fatty vs pile (measure) | measured -> recolour rule met | - | After D1, match camera, Fatty lit body vs full mound lit half: PC home hue 48.7 vs 46.6 (2.1 deg), dE00 15.2; PC centre 2.1 deg / 20.8; Mobile home 3.1 deg / 14.8; Mobile centre 3.0 deg / 19.4 (before D1: 6-12 deg, dE00 29-36 - the gold fix moved the mound toward Fatty). Hue within 8 deg everywhere -> Fatty recolour (see E4 row below once done). |
| E4 Fatty recolour (option a) | done | see git log | Buff hen: `Generated/Textures/fatty_chicken_albedo.png` recoloured per texel (PIL, no generation) from a Unity mesh dump (rest-pose position / normal / dominant bone rasterised into UV space): cream breast + face (target #FAF0DE), orange-brown back / wings / tail (#AE6034), weight from the normal (forward / underside = cream, top / rear / flanks |lat| > 0.36-0.5 / wing + tail bones = brown, normalised 1.5 px blur so island borders do not seam), luminance shading kept from the old atlas; comb, wattle, beak (hue < 42), eyes / brows, dark marks and legs (shin axis radius 0.085, toes) copied untouched. Fatty `TintStrength` 0.25 -> 0.1 (TintColor #F5D75A unchanged: it is also the rival chevron + UI class colour; the 0.25 wash capped blue at 0.84 and yellowed the cream). **Match camera, seat 0, Perf OFF (D1 tool rule, Fatty lit half vs mound lit half):** PC home hue gap 2.1 -> 9.5 deg, dE00 15.2 -> 22.2; PC centre 2.1 -> 6.8 / 20.8 -> 26.1; Mobile home 3.1 -> 9.5 / 14.8 -> 21.6; Mobile centre 3.0 -> 9.5 / 19.4 -> 25.9. Stricter body mask (`e4_class_metrics.py`): lit-half gap 10.2-12.5 deg, dE00 22.1-27.3; all-pixel gap 19.2-22.1 deg, dE00 21.6-35.0; per region: back (44-46 % of the body, hue 22-23) vs mound dE00 26-42, hue gap 20-24, luma -57..-94; cream (46-47 %) vs mound dE00 15-23, hue gap 2-5 (cream is a desaturated yellow: it separates by chroma, not hue), luma -12..-43 (the cream is NOT lighter than the sunlit mound: chicken flanks render at ~0.5x the mound top). **Lineup (4 classes, same camera):** Fatty vs Speedy dE00 PC 27.0 -> 21.0, Mobile 21.9 -> 16.7 (the lit-half mean of a cream+brown bird sits between Speedy orange and cream; back region vs Speedy body ~7-8); vs Warrior 37.1 -> 27.4 / 34.0 -> 23.8; vs Assassin 38.3 / 33.6. `Phase8ChunkE4Tests` (3): triangle-centroid atlas samples x wash: breast chroma < 28 and < 0.65 x back, lighter than the back, back + rump CIELAB hue 40-66 / chroma 25-55 / L < 50, comb red + feet orange untouched, wash 0.1 / TintColor pinned (old atlas fails the breast check: chroma 72). `Phase8ChunkD8Tests.ToLab` made internal. Tools `capture_e4_lineup.py`, `e4_class_metrics.py`. Captures `Captures/env3d_after/D/E4/{before,after,before_lineup,after_lineup,cmp}`. EditMode 1692/1692. |
| D2 PC dark tones | done | see git log | `Assets/Settings/CW_MatchProfile.asset` ColorAdjustments contrast **20 -> 10**, postExposure **0.3 -> 0.22**, new `LiftGammaGain` lift (1,1,1,**0.003**) (gamma/gain not overridden; LUT-baked, no per-pixel cost; 0.004 already adds ~10 % to shaded faces); `PC_Renderer` SSAO Intensity **0.4 -> 0.25** (hand YAML edit: a SerializedObject save re-serialised the renderer to asset version 3 and dropped SSAO's blue-noise refs - reverted). `Generated/PropTextures/wall_segment_albedo.png` (PIL, same size, .meta untouched): inside the B4/B5 island mask, linear-light gain 2.6 below luma 55, smoothstep to 1 at 100 (chromaticity kept), margin re-dilated; island p5 luma 42.7 -> 70.4, light wood (> 100) untouched; shared by `Prop_wall_segment(_Inner).mat`, so outer / arm / both perf twins follow. **Match camera, seat 0, Perf OFF, masked medians (Rec.709 luma, PC/Mobile)** via new `tools/ui_capture/capture_d2_tones.py` + `d2_tone_metrics.py` (masks from ShadowsOnly render pairs; shaded = full ~= sun-off render): corner / pile spot - fence 0.87 / 0.89 -> **0.95 / 0.96**; shaded fence faces 0.81 / 0.80 -> **1.03 / 1.02**, L* PC 6.3 / 6.4 -> **15.7 / 15.6**, Mobile 8.5 / 8.7 -> **15.3 / 15.4** (p10 13.2 / 13.0); shadow 0.94 / 0.99 -> **0.99 / 1.03**; grass 1.03 / 1.04 -> **1.00 / 1.00**; pile 1.05 / 1.07 -> **1.03 / 1.04**. D7 4-way (Mobile / PC no post / post raw / shipped) grass 158.2 / 158.4 / 146.4 / 158.0. Tests: `Phase8ChunkD2Tests` (5: contrast <= 12, exposure 0.15-0.3, lift neutral 0 < w <= 0.01, SSAO 0 < I <= 0.3, both fence materials share the atlas, triangle-centroid atlas p5 luma >= 62 / median <= 95 / max >= 180 on all 4 panel meshes - old atlas p5 42.6 fails); `Phase8ChunkD7Tests` pins 0.22 / 10 and allows LiftGammaGain. Captures `Captures/env3d_after/D/D2/{before,iter1-3,after,cmp}`. EditMode 1697/1697. |
| E3 grass desaturate + retile (option a) | done | see git log | `Materials/GrassFloor.mat`: tiling 7 -> **5** (4 magnified the tile ~1.2x and blurred, kept in `rejected_tiling4_tint095/`), tint (0.869,0.827,0.710) -> (0.96,0.80,0.99), stock URP Lit detail albedo (`_DETAIL_MULX2`, NEW Lit variant -> warm-up list) = new `Generated/Env/Textures/grass_macro_variation.png` (256 RGB24 uncompressed, linear, mean exactly neutral, +-8 % R / +-5 % B, ~1 % luma RMS, tiling 0.2 = one period per floor; generator `tools/art/e3_grass_macro/make_grass_macro.py`). Match camera seat 0: grass luma 158 -> 158 PC / 157 Mobile, CIELab C* 67.0 -> **53.8** PC (-20 %) / 69.8 -> **56.6** Mobile (-19 %), hue 128 -> 130. Contrast unchanged within +-0.1 (luma held): pile vs grass 1.55/1.64 -> 1.50/1.56, dE00 24.8/27.9 -> 23.2/25.9; chickens dE00 -1..-3 (Fatty 26.4/27.9, Speedy 43.4, Warrior 57.4, Assassin 62.4); ring P1-P4 stroke contrast PC 1.18/1.79/2.21/2.37 (unchanged; P4 not more distinct - that is D9's job). **Aniso:** Unity has no per-platform texture aniso; PC quality level already forces aniso on all textures (ForceEnable), Mobile per-texture (grass 1 = off), so nothing changed - test pins that setup. Mobile cost 1 run: batches 70, SetPass 36, tris 249k (inside C range). `Phase8ChunkD8Tests` re-pinned (green-leads rule replaces the "less blue" check that contradicted E3), new `Phase8ChunkE3Tests` (6). ART.md ground bullet. Tools `capture_e3_grass.py`, `e3_grass_metrics.py`. Captures `Captures/env3d_after/D/E3/{before,after,cmp}`. EditMode 1703/1703. |
| E1 rival ring + chevron in player colour (option a) | done | see git log | `Visuals/RivalIndicator.cs`: ring + screen-edge chevron tinted `PlayerPalette.ForCorner(HomeCornerIndex)` (same source as nameplate dot / identity ring); unstamped corner -1 -> `PlayerPalette.Neutral` (as the nameplate, not logged); class-colour code + registry injection removed. **Chevron ink outline** (ui-designer check: before it no seat reached 3:1 vs the E3 grass, P2 1.2-1.35, P1 1.5-1.6, P4 ~1.8-2.0): child SpriteRenderer one order behind, ink #1a0e04 (rival pill ink), `FeedbackTuning.RivalChevronOutlineRatio` 0.026 (~2 px @1080) / alpha 0.95, moves/fades with the arrow; ink edge vs grass P2 5.16 PC / 3.91 Mobile, P4 5.54/4.71 (P1/P3 modelled 5.5-7.5). There is no class icon on the chevron (plain arrowhead), so class identity is in the chicken only. Decoys: Doppelganger has no `HomeCornerIndex`, so its ring/arrow are Neutral like its nameplate dot (pre-existing tell; open question). `Phase8ChunkE1Tests` (13). ART.md rival-marker paragraph. Tools `capture_e1_rivals.py`, `e1_chevron_contrast.py`. Captures `Captures/env3d_after/D/E1/{before,after,after_measure,after_edge}`. EditMode 1716/1716. Open (ui-designer): chevron drawn over a rival whose body/nameplate is still in frame at the bottom edge; bottom-left chevron spot inside the mobile joystick zone (needs a HUD-on capture); P4 ring ~1.05:1 on shaded straw (-> D9). |
| E2 fence-fade slots for own pad + home piles (option a) | done | see git log | New `Visuals/FenceFixedTargets.cs` (3 targets, easing, upload) + rules in `FenceFadeRules` + driver hook; `CWFenceFade.hlsl` own globals `_CW_FenceTargets[3]` / `_CW_FenceTargetShift` / `_CW_FenceTargetCount` inside the `_CW_FENCE_ALL_BIRDS` block only (chicken array stays 8, no starving; inner arm walls / coops never read them; Performance Mode twin shares the materials). Targets: own pad (hole inner r 0.268 screen heights = 2.5 m deposit + 0.5 m; chicken 0.12) + the 2 contested piles beside the pad's fences (derived live: nearest non-centre pile = personal island, never behind a fence on any seat - shipped-map test; next two = `Contested{seat}`/`Contested{seat-1}`), pile r = half long axis + 0.5 m (~0.23), clamp 0.32; whole hole profile shifted so the 0.03 edge band + rim are unchanged. Open when covered by an OUTER panel (centre + near-rim probe rays) AND (local cargo > 0 OR within 8 m XZ OR GET READY); empty piles and off-screen targets never open; ease 0.15 s in/out. Local only, no networking. CPU ~5-18.5 us/frame (Editor Mono upper bound); no new draws/materials; Mobile cost `D_E2*` 74-88 batches / 31-46 SetPass (seat variance; `D_E2_pre` 73/37). `Phase8ChunkE2Tests` (27). ART.md fence-fade paragraph, ARCHITECTURE.md camera bullet. Tool `capture_e2_fence.py`. Captures `Captures/env3d_after/D/E2/{before,after}_{pc,mobile}/` (getready, spawn, carry_pad, carry_pile_a/b, near_pile_a_nocargo, far_*_control). EditMode 1743/1743. Note: a leaked static (`EventBannerFeed.Visible`, domain reload off) once failed Phase6Chunk7dTests after many Play runs; a script reload cleared it. |
| D7 pennant | done | see git log | `BaseKit_PennantFlag.mat` -> URP **Unlit** (cloth texture kept); `PlayerBase` `_flagRenderers` + `_flagLift` 1.3 + `FlagColorFor` (every channel capped at 1, never feeds PC bloom; lift sweep 1.0/1.15/1.3/1.45 in `lift_sweep_summary.txt`). Flag vs lit ring dE00 at the match camera, own base: PC 45.0/46.8/27.4/15.4 -> **3.7/3.1/4.0/3.2**, Mobile 52.9/47.8/31.8/15.0 -> **6.2/5.1/6.3/3.5** (seat 3 ring is mostly fence-shadowed: vs the whole-ring median 24.5-25.5). Facing: the 4 seat cameras look along the 4 diagonals, so no static yaw is face-on for all; flag plane now axis-aligned = **45 deg for all 16 viewer/base pairs** (was 0 for two bases, 90 edge-on for the other two); no billboard. Pole moved to kit-local (1.17,-2.71), r 2.95 m (nearest vertex >= 2.9 m), 0.87 m off the fence, 68 deg off the centre cone - **judgement call: moved to the fence side opposite the coop** (same side put the flag through the coop roof or crowded the barrel). `MatchCamera.TryYawForCorner` extracted (behaviour unchanged) so tests read the real seat->yaw rule. `Phase8ChunkD7PennantTests` (12); `Phase8ChunkS2Tests` pennant clearance r >= 2.9 + 0.6 m fence face; A2 matte list drops the flag. ART.md pennant paragraph. Tools `capture_d7_pennant.py`, `d7_pennant_metrics.py`. Captures `Captures/env3d_after/D/D7/{before,after}/<tier>_v<viewer>_b<base>.png`. EditMode 1753/1753. |
| D8 ring ghost arc under the mound | done | see git log | (Started by a shader-artist in the session that died; reviewed, verified and finished by the orchestrator.) New `Art/Shaders/MoundStencilMark.shader` + `.mat` = second material on FoodPile `MoundMesh` (ColorMask 0, ZWrite Off, ZTest LEqual, queue 2500 = after every opaque, sets stencil bit 8 only where the mound is the FRONT-most surface; no shadow/prepass passes) and `Art/Shaders/RingGhost.shader` + `RingGhost.mat` (transparent, ZTest Greater + stencil Equal 8, colour = ring colour x `_GhostAlpha` 0.4, unlit, no keywords). `GroundRingStyle.ApplyGhost`/`SyncGhost` build a ghost child for the identity ring (`ChickenWorldBars`) and the rival ring (`RivalIndicator`), colour stroke only (not the cream edge), alpha relative to the ring's nominal alpha (fades with it); missing material logged as Error. Ghost never shows through chickens, fences, props or the base. Re-verified at the match camera after the Unity relaunch (`Captures/env3d_after/D/D8/verify/`, seat-pinned, Performance Mode OFF): ring visible fraction where a mound hides it PC 0.54 -> **0.885** (local behind home pile), 0.70 -> 0.93 (rival ring), 0.83 -> 0.955 (centre); Mobile 0.53 -> 0.89 / 0.70 -> 0.90 / 0.83 -> 0.95. **Mobile cost** (`D8/cost/cost_ab.json`, same frame ghost on/off): +4-5 batches, +3-4 SetPass (home 92 -> 97, centre 84 -> 88) - the stencil mark is one extra draw per visible pile. `Phase8ChunkD8RingGhostTests`; C3 matte test allows the stencil material on MoundMesh. ART.md ring-ghost paragraph. Tool `capture_d8_ringghost.py`. EditMode 1760/1760. |
| D9 ring edge ink + cream | done | see git log | Mechanism (b): the edge sprite (new `GroundRingStyle.EdgeBand`, baked, white renderer, alpha-only fade) is a **dark ink band (#1A0E04) against the stroke + a thin cream rim (#FEF5E0) outside** - ink alone fails on the arena's real dark ground (fence/prop/bird shadow rel. lum 0.05-0.07, shaded straw ~0.09; ink 1.5-2.8:1), cream alone fails on sunlit grass/dirt/straw/mound (1.7-2.2:1). Identity edge 0.045 m ink + 0.03 m rim at alpha 0.9 (R3: 0.035 cream at 0.85), rival 0.04 + 0.025 at 0.85 (was 0.022 at 0.55) - overall ring ~4 cm larger in radius (R3 widths reached only 2.3-2.9:1 on Mobile, kept in `rejected_iter1_narrow/`). No new renderers/materials; stroke radius/width/alpha, GET READY pulse, D8 ghost (colour-only), hitboxes unchanged. Match camera, Performance Mode OFF, ring (stronger of stroke/edge) vs ground: weakest pair 1.15 (PC straw, rival P1) -> **3.26** (Mobile shadowed grass, rival); pairs under 3:1 108/134 -> **0/142**; identity sunlit grass 1.5/1.6 -> 6.1/5.5 (PC/Mobile), rival 1.2 -> 5.7/4.8, P4 stroke vs edge 2.5-3.9. Edge textures 512^2 RGBA (~1 MB GPU each, up to 8 live). New `Phase8ChunkD9RingEdgeTests` (10; `Phase8ChunkD9Tests` name is chunk C's pile fairness), R3/E1/D8 tests updated. ART.md ring-edge bullet. Tool `capture_d9_ringedge.py`. Captures `Captures/env3d_after/D/D9/{before,after,cmp}`. EditMode 1770/1770. |
| D10 fence-hole core fully clear | done | see git log | `CWFenceFade.hlsl`: fade = strength x radial x inFront with no 0.92 cap; radial == 1 inside the inner radius so `clip(Bayer - 1 - 1e-4)` drops every pixel (max Bayer 31/32) - one path for the local hole, D4 chicken slots, E2 targets, inner arm walls, coops; single exit kept, no new keywords; `_CW_FenceFadeParams.z` reserved/unused. `FenceFadeRules.MaxFade` removed, `CoreFade = 1`. The "behind a fence" cue now lives in the 0.03 edge band + the cream rim (rim centre fade 0.238 -> 0.259, still 12/16 pixels survive). Fence pixels surviving inside the inner radius (1920x1080, match camera, Perf OFF): local GET READY 2331 -> **0** PC / 7806 -> **0** Mobile; spawn 1304 -> 0 / 4063 -> 0; E2 pad ~9 200 -> 0 / ~29 600 -> 0; D4 rival 7858 -> 4680 / 14092 -> 5489 (the remainder is the side fence run at near-equal depth fading over the 0.35 m depth ramp, not stipple; nothing over the chicken/ring). Fade variants compile with zero messages on GLES3/Vulkan/D3D. `Phase8ChunkD10Tests` (16); FenceFade/A10/C16/D4/E2 tests re-pinned. ART.md fence-fade paragraph. Tool `capture_d10_fence.py`. Captures `Captures/env3d_after/D/D10/`. EditMode 1786/1786 (the agent saw D1 + D8 render tests fail once in a full run and pass on re-run; my re-run 1786/1786 green - watch). |
| D3 mound volume + grain read | done | see git log | Stock URP Lit, no mesh change (1 200 tris): the mound UVs are a planar top-down 0..4 projection, so `FoodMound.mat` `_BaseMap` tiling 0.25 maps a UNIQUE `Generated/Env/Textures/food_mound_albedo.png` (2048 / Android 1024: D1 grain x4 in phase, darker amber dips + base, +7.5 % crest lift, 5 domed kernel clusters) + stock `_OcclusionMap` `food_mound_occlusion.png` (512 linear; darkens ambient only, deepens the shaded-side dips); stencil-mark 2nd material untouched. Match camera full pile PC home/centre, Mobile home/centre: lit top 202/172/61, 214/185/68, 209/167/56, 229/183/62 (all inside the D1 window), dip/crest albedo ~1.0 -> 0.77-0.81, lit/shaded 1.50-2.30 -> 1.65-2.30, grain std +0.2-0.9, kernels ~11 luma above surroundings; Fatty vs mound dE00 21.8/25.9/21.9/26.1 -> 19.7/24.9/19.5/25.8 (hue gap unchanged 10-12 deg; lightness only - accepted, the two-tone Fatty still separates clearly). Mobile cost (tag D3, 1 run): 71 batches / 35 SetPass / 212k tris. `Phase8ChunkD3Tests` (5) + S1 re-pin. ART.md "Mound volume". Tools `capture_d3_mound.py`, `d3_mound_metrics.py`. Captures `Captures/env3d_after/D/D3/{before,after,cmp}`. **Incident:** the cost run left the Editor in Play on the match-end screen and wedged the bridge (Maestro force-restarted Unity; Performance Mode pref found at 0, restored to 1). Fixes in this commit: `measure_phase8_cost.py` refuses to sample once the match leaves Active and always leaves Play mode with a verified retry loop (`stop_play_verified`); the D1 + D8 render tests now force synchronous shader compilation (a cold Editor drew the cyan async placeholder: D1 hue 179 deg failure on the first run after the restart). EditMode 1791/1791. |
| D4 surround ground + hedges | done | see git log | PIL/numpy only. **Ground:** `Surround_Grass.mat` keeps base (0.15,0.22,0.14) as the mean and gets a linear, mean-neutral grass tile `surround_grass_detail.png` (from the arena `GrassCalm.png`) in the stock Lit DETAIL slot at the arena tile's world size (10.26 m; the haze baker owns the base-map slot of surround originals). **Hedges:** new `hedge_leaf_side_d4.png` / `hedge_leaf_top_d4.png` = old tiles x rounded leaf clusters (8-15 cm, top-lit, dark gaps), luma std 9.3/10.4 -> **23.6/25.6**, mean within 0.01; 2 m per tile (1 m showed a grid, `rejected_1m_tile/`); scallop = texture only: top 0.18 m of the side is a hanging row of 6 uneven lobes / 2 m with dark notches, crown detail map `hedge_crown_scallop.png` lobes on both crown edges in phase. Haze baker re-run: the 3 Mobile copies changed only textures/tiling/detail keyword (haze/base colours, Map.unity, ramps untouched). Match camera PC/Mobile: surround luma 67/67 -> 65.5-67 (arena 158, ratio 0.42), C* ~20.7 unchanged, texture 0.19 -> 2.3-3.4; hedge luma std spawn 10.9/14.4 -> 19.5/20.0, far corner 7.1/7.9 -> 18.0/15.4, top-edge rhythm 0.7-1.9 -> 4.2-5.0. Mobile cost noisy (D_D4 90/50, r2 76/42, old-material ref 86/44) -> real cost <= ~+1 SetPass; new Lit variant (detail + emission, spec/refl off) -> warm-up list. `Phase8ChunkD4SurroundTests` (8), S3 hedge test re-pinned. ART.md surround bullet. Tools `tools/art/d4_surround/make_d4_surround.py`, `capture_d4_surround.py`, `d4_surround_metrics.py`. Captures `Captures/env3d_after/D/D4/`. EditMode 1799/1799. |
| D5 flower + mud decals | done | see git log | New sources `Generated/Env/Textures/flower_patch_decal_d5.png` / `mud_puddle_decal_d5.png` (PIL from the Stage 2 decals; `tools/art/d5_decals/make_d5_decals.py`); `GroundDressingBaker.BuildDecalAtlas` loads them (`FlowerSource`/`MudSource`) and rebuilds `Art/Textures/GroundDecalsAtlas.png` (byte-reproducible). No material / Map.unity change: in-arena mud **re-tinted, not removed** (the outside puddles share the atlas, so all mud is wet blue-grey); Mobile haze copies only reference the atlas. Flowers: kept-texel luma 211.5 -> 148, near-white 52 % -> 0 %, dots 111 -> 64 (32 cream / 24 yellow / 8 pink); rendered luma PC 194-207 -> 158-173, Mobile 175-201 -> 138-167, dots in frame ~-40 %. Mud rendered brown (101-120,70-87,45-57) -> blue-grey (61-80,69-86,78-94), vs pile disc dE00 1.4-4.2 -> **16.7-23.2**. `Phase8ChunkD5DecalTests` (6). Tools `capture_d5d6_dressing.py`, `d5d6_metrics.py`. Captures `Captures/env3d_after/D/D5/`. EditMode 1808/1808 (with D6). |
| D6 dirt paths | done | see git log | `GroundDressingBaker.BuildPathStrip`: dirt RGB x `PathAlbedoScale` 0.86, wear holes x `PathHoleBand(v)` (0 for abs(v-0.5) < 0.25, full from 0.33) -> `Art/Textures/DirtPathStrip.png` rebuilt (arena only, no haze copy). Match camera: path/grass luma PC 1.06-1.08 -> **0.93-0.95** (path 147-150 vs grass 157-158), Mobile 1.06-1.07 -> **0.92**; holes in the path's inner 60 % 11-16 % -> 0-0.7 %, inner share of all holes 54-72 % -> 0-15 %. `Phase8ChunkD6PathTests` (3; `Phase8ChunkD6Tests` is chunk C's Speedy). ART.md "Ground dressing stays quieter than the play marks" (D5 + D6). Captures `Captures/env3d_after/D/D6/`. EditMode 1808/1808. |
| D11 prop see-through repair + survey | done | see git log | Reviewed + committed from the stash (2026-10-19). C14-style repair (closed voxel-remesh liner, 20 % tris, 0.6 % of bbox diag behind surface) of feed_sack 2.73 -> 0.27 % crack, trough 0.69 -> 0.06, milk_churn 1.46 -> 0.13, wheelbarrow 0.76 -> 0.30, scarecrow 1.65 -> 0.55, nest_basket 1.77 -> 0.58, oak_tree 1.21 -> 0.28; `Phase8ChunkD11Tests` (9) with `PropSeeThroughSurvey` over every used Generated prop (0.5 % budget; capped leftovers nest_basket/scarecrow/feed_silo/hay_bale; unused food_pile_* fail if placed). Mobile cost (3 runs, fixed corner): 90 batches / 50 setpass unchanged vs D4, tris 271.4k -> 275.3k (+1.5 %), Camera.Render CPU 0.6-0.7 ms median (no change) -> kept the full liner. EditMode 1817/1817 (D1/D8 render tests flaked once on a cold Editor start, green on rerun). |
| D12 overlaps | partial (hedge half done; scarecrow slide blocked) | see git log | **Hedge:** the only gap props were the 4 V1 corner nooks (sack + 2 hay bales); their renderer bounds sat 0.07-0.17 m from the HedgeStrip bounds. `GroundDressingBaker.V1` is now an L (sack in the fence-side corner, one bale per hedge, bales x1.5 from x1.6): every bound is now 0.24 m from the hedge (max coord 27.40 vs hedge inner face 27.64) and 0.06 m off the fence face (25.79 vs 25.73). Re-baked with GroundDressingBaker then SurroundHazeBaker (the vignette rebuild invalidates the CF1 haze entries); an object inventory before/after shows only the 12 V1 renderers moved. V3 churns (max 27.25) and everything past the hedge already cleared it. **Test:** `Phase8ChunkD12Tests.ShippedMap_OutsideProps_AreClearOfTheHedgeStrips` (every non-decal renderer reaching past the fence vs the 4 HedgeStrip bounds, 0.2 m margin) + `ShippedMap_Scarecrows_DoNotTouchTheirCoop` (renderer bounds, 0.3 m margin; passes as-is, gap is 0.37 m). **Scarecrow slide NOT done:** moving each scarecrow ~1.2 m along its fence away from its coop puts it 3.0 m from the rim arm tip (arm 1 tip (10.63, 25.65); now 4.14 m), below the A5/C9 4 m rule; the most it can slide is ~0.15 m. Needs a decision (relax the walk-through scarecrow tip rule to ~3 m, move the coop, or slide the scarecrow off the fence line). Captures `Captures/env3d_after/D/D12/{before,after}` (`tools/ui_capture/capture_d12_overlaps.py`, match camera, PC + Mobile, Performance Mode OFF). EditMode 1819/1819. |
| D13 rim paths | done (modest visible gain) | see git log | `GroundDressingBaker.Routes[Rim].Via` re-routed: first stretch at x 22.5 (2.27 m off the home E fence; was x 23.85-23.95, 0.82-0.92 m off) from z 15.5 to 12.8, then swings back into the rim gap through (23.45, 10.6) -> (23.85, 9.3) (arm 0's rim tip (22.88, 9.48), E fence face 24.77) and on to (23.2, 6.2) as before; the start moves from (22.71, 19.0) to (22.13, 18.87) (2.95 m from the base, outside the 2.5 m pad). 4-fold by the baker's turn. New public `RoutePoints(geometry, routeName)` (BuildPathMesh now uses it) so the test reads the centreline. Mesh 456 -> 450 verts; no colliders / NavMeshObstacles (checked: 0 colliders under all 4 DirtPaths_Base*, `Phase8ChunkD13Tests` + S3), so the NavMesh is untouched. Path look (albedo scale, edge-only wear holes, width, lift) unchanged. Object inventory before/after: only the path mesh moved (all props/vignettes identical); haze baker re-run, `SurroundHazeMap.asset` unchanged. **Tests:** `Phase8ChunkD13Tests` (2): first stretch (z >= tip z + 3) >= 2.0 m from both home fence faces, still in the gap at the tip's z, centreline outside the 2.5 m pad and every pile oval; baked mesh matches a fresh bake and has no colliders. EditMode 1821/1821. **Captures** `Captures/env3d_after/D/D13/{before,after}` (`tools/ui_capture/capture_d13_rimpath.py`; seats 0 and 2, spawn + rim-gap spots, PC + Mobile, Performance Mode OFF). **Honest read:** from the owner's seat the near E fence still hides roughly the first 3 m behind it, so 2.27 m only exposes the start of the rim path next to the pennant; the rest becomes visible once it swings back toward the gap beyond the fence's occlusion. A bigger gain needs >= 3 m off the fence (x <= 21.7) and is a design call (not tried). |
| D14 pile slow-band apron | done | see git log | Every pile gets a faint pale-straw ground apron exactly `FoodPile.CollectReach` (1 m, new read-only getter) wide around its CURRENT footprint ellipse: the band a chicken is slowed to 0.8x in, previously marked only on the centre pile (by its gold glow). New `PileBandMesh` (parallel-curve ellipse band in WORLD metres in the pile's local axes, 4 rings x 64, vertex alpha 1 / 0.85 / 0.35 / 0 so it is exactly 0 at the real slow limit; 260 verts) and a `SlowBand` child on `FoodPile.prefab` (PileGlow.mat = URP Particles/Unlit, which multiplies vertex colour, so the soft fade works; a per-pile property block carries colour x alpha). `FoodPileVisuals`: `_slowBand`, `_bandColor` (0.86, 0.78, 0.52), `_bandPeakAlpha` 0.45, `_bandLift` 0.015, `BandAlpha()` (peak x Lerp(0.4, 1, fill), 0 when empty so the renderer is disabled), `PoseBand()` (undoes the root's footprint scale so the mesh lands 1:1; the root yaw carries the orientation); mesh rebuilt only when the footprint step / root scale / reach changes; local and visual only, no RPC. Review fixes vs the WIP: the tuning helper never applied a value (C# float literals), so the 'invisible' captures were the untuned 0.80/0.68/0.42 @ 0.22; lift 0.025 -> 0.015 so the opaque 0.02 disc slab (the crisp mark) occludes the apron instead of being tinted by it (over the 0.012 paths); `sortingOrder` -5 so the foot ring and centre glow draw over it; `C3` matte-material test now exempts the band like the glow. **Honest read:** a flat tint on the mottled grass; at the match camera it is a soft pale patch, +5..8 % luma over the whole apron (+6..11 % in its inner half) on both tiers, RGB distance from the grass mean 33 / p90 52, vs 67 for the yellow foot ring and far more for the brown disc rim, so it is quieter than both. At half fill the apron follows the shrunken footprint, so most of it hides under the (full-size) disc; the centre pile stacks it under the existing gold glow. **Tests:** `Phase8ChunkD14Tests` (6): outer edge = reach +-0.15 m from the footprint on every axis (4 footprints x 5 yaws, plus the 4 axis tips), alpha 0 at the outer edge / full at the hidden inner edge, posed under a footprint-scaled yawed root it lands 1:1 in world metres at the lift height, `BandAlpha` 0 when empty and strictly rising with fill, every `FoodPileVisuals` prefab has a wired disabled collider-free shadowless `_slowBand` with a vertex-colour shader in the transparent queue, peak <= 0.5. EditMode 1827/1827. **Cost** (Mobile, fixed corner, 3 runs each): band on 74 batches / 40 SetPass / 254.4k tris, band forced off 73 / 39 / 254.1k, so +1 batch, +1 SetPass, +0.4k tris (one pile in view), Camera.Render CPU within noise (0.8-1.4 ms). The D11 reference (90 / 50 / 275.3k) is not reproducible at this HEAD even with the band off (D12 / D13 moved props), so compare against the band-off run. **Captures** `Captures/env3d_after/D/D14/{before,after}` (`tools/ui_capture/capture_d14_pileband.py`; home / contested / centre, full + half, PC + Mobile, Performance Mode OFF). No gameplay or balance values touched; compendium unchanged (no `.asset` / design value changed). |
| D15 mirrored piles | done | see git log | `PileFootprintShape.RadialLongAxisYaw` no longer folds the yaw into [0, 180): it returns the full atan2 turn in [0, 360), so the irregular mound outline and the baked pile discs turn with the seat. The ellipse (48-gon blocker, 10 carve boxes, collect / approach / reach maths, `BalanceOracle.RadiusToward`, the D14 apron) is symmetric under a half turn, so nothing physical changes. **Trace:** the fold was the only place; consumers are `MapGenerator` (`SpawnPile` stamps it, `BuildPileZoneMarkers` yaws the runtime markers), `ZoneMarkerBaker.Apply` (baked `PileZone_*` discs), `ShippedMap.ShippedPiles` (tests / oracle); `FoodPile.Yaw` is `[Networked] float` stamped via `onBeforeSpawned` and applied to the root on every peer in `Spawned()`, so only its value range changed (no new field, no RPC). Because Rot90 is a NEGATIVE Euler yaw, seat i's yaw is seat 0's - 90 i on the full circle; the old fold made Personal0/1 and Contested0/1 sit a half turn off (135 vs 315, 45 vs 225, 90 vs 270, 0 vs 180), so each opposite pair shared one orientation. **Map.unity (binary) inventory before/after:** exactly 4 objects changed, `PileZone_Personal0` rot y 135 -> 315, `PileZone_Personal1` 45 -> 225, `PileZone_Contested0` 90 -> 270, `PileZone_Contested1` 0 -> 180; 743 objects otherwise identical (positions, scales, meshes, components); re-baked with `ZoneMarkerBaker.ApplyToMapScene`. Runtime check: spawned piles report yaw 315 / 135 / 0 / 180 as stamped. **Tests:** `Phase8ChunkD15Tests` (7): yaw keeps its full turn and equals seat 0's - 90 i, points radially outward, and is in range on every axis (no -0 surprise); disc outline of every seat = seat 0's outline turned by the yaw difference (position proven to match the same turn), with a teeth guard (the irregular disc is NOT half-turn symmetric) and a check that the old folded yaw would have been wrong for the 4 piles with yaw >= 180; the real `food_mound` mesh (via `FoodPileVisuals._fullMesh` / `_moundFilter` on the prefab) is a turned copy per seat; collider prism vertices + all 10 carve boxes' corners are identical at the old folded and new full yaw for all 9 piles; `DistanceToSurfaceXZ` / `ApproachPoint` / `RadiusToward` identical at both yaws; baked `Map.unity` discs equal a fresh bake (disc mesh asset vs the FBX, outer disc yaw = `RadialLongAxisYaw`, centre unrotated, discs 4-fold). `Phase8ChunkD9Tests.Nudge_IsExactlyFourFold` and `MapScene_ZoneDiscs_AreTheShippedOvals` tightened from mod 180 to the full turn. EditMode 1834/1834 (1827 + 7). **Captures** `Captures/env3d_after/D/D15/{before,after}` (`tools/ui_capture/capture_d15_piles.py`; home + contested pile seen from seats 0 and 2 (opposite), PC + Mobile, Performance Mode OFF): before, seat 0 and seat 2 show visibly different mound shapes (same world orientation, so not turned copies from their own seat); after, the seat 0 mound matches seat 2's. No gameplay or balance values touched; compendium unchanged (no `.asset` value changed). |
| D17 leftovers (pad lines + ground trim) | done | see git log | **Pad:** no change needed. The thin lines across the straw pad in the D13 captures are NOT paths: with every `DirtPaths_Base*` hidden (`_nopath.png`) they stay, and they follow the chicken - they are the `AbilitySlotOverlay` cone outline (not touched, see below). The baked paths start outside the pad (`PathStartFromBase` 2.95 m, hub fork 4.1 m; nearest path vertex to a base >= 2.5 m), and the pad (0.012) is already over the paths (0.01 / hub 0.012) and under its ring (0.02), so neither option (a) cut nor (b) lift was needed; the new tests pin both. **Ground:** `GeneratedGround` is a 51.3 m cube whose rendered edge sat at the hard limit 25.65, 0.155 m past the panel's outer face, which showed as a lime strip along every fence foot. `ZoneMarkerBaker.Apply` now swaps its MeshFilter for `Art/Meshes/GeneratedGroundTrimmed.asset` (built-in cube trimmed in X/Z to the fence centre line + 0.1 m = 25.35 m, `MapPropsRescaler.FenceLine` made public; UVs shrunk about the centre so every texel stays where it was; grass look unchanged). Transform scale 51.3, position and the BoxCollider are untouched, so the floor, `ArenaHalf` and the NavMesh bake are identical (NavMesh triangulation 351 verts / 435 idx / 145 areas, checksum unchanged; Map.unity object inventory before/after differs only in that one object's mesh and renderer bounds). The `SurroundGrass` slab (top -0.01) covers the gap and the trimmed edge, so there is no void at a fence foot or through a fade hole. Runtime-built ground (`_useBakedGeometry` off, AbilityLab) stays untrimmed. New `Phase8ChunkD17Tests` (6): paths vs pad radius, pad/path/ring lift order, rendered ground bounds per side (<= fence centre + 0.1, not short of it), collider/scale/NavMesh input unchanged, surround grass covers the edge (step <= 2 cm), trimmed mesh UV density + shipped asset. New `tools/ui_capture/capture_d17_leftovers.py` (D13 staging + `_nopath` frame). Captures `Captures/env3d_after/D/D17/{before,after}/`. Full EditMode **1840/1840**. **Open:** the cone outline reads as a thin brown line over the pad/fence and the pad is where the owner spends time; if it should go, that is `AbilitySlotOverlay` (ui/vfx), not the ground. |
| D18 PC pipeline extras off + ART section 2 | done | see git log | `PC_RPAsset.asset`: `m_SupportsLightLayers` 1 -> **0**, `m_ReflectionProbeBlending` 1 -> **0**, `m_ReflectionProbeBoxProjection` 1 -> **0** (Mobile already off, C7). Verified unused first: no ReflectionProbe component in Bootstrap / Game / AbilityLab / Map (Map inventoried through Unity, it is binary) or any prefab; every Light's rendering-layer mask and every renderer's layer mask is the default (1); neither renderer has a Decal feature (PC_Renderer = SSAO + CWHaze, Mobile_Renderer = none); the ambient reflection is the skybox default, which blending / box projection do not touch. Edited through a SerializedObject save; `git diff` shows exactly those 3 lines (no `m_Prefilter*` change, SSAO blue-noise refs intact). Match-camera PC frames (seat 0, corner + pile, Performance Mode OFF) before vs after: mean RGB within 0.15, 0.2 % of pixels differ (the chicken's animation), no pink, no shader errors in the console; the asset was toggled back and forth in the same Editor session for a controlled pair (one cold first run differed because the colour-coded bots were re-rolled, kept as `after_run1_cold/`). New `Phase8ChunkD18Tests` (5): the three flags off on both tiers, a project scan (text scenes + all `Assets/_Game` prefabs) that nothing uses probes / non-default layers, and a non-zeroed guard for BOTH RP assets (renderer list non-empty with non-null refs, HDR, MSAA, shadow distance, render scale, shadow map size, main-light shadows, SRP Batcher, default volume profile). `docs/ART.md` section 2 rewritten to the real values: PC = Forward+ / HDR / 4x / Neutral tonemapping + bloom + vignette + exposure compensation / SSAO + haze pass (depth from the SSAO prepass); Mobile = Forward / LDR / 2x / render scale 0.8 / no post / baked haze (the old text still said post was not applied). New `tools/ui_capture/capture_d18_pipeline.py`. Captures `Captures/env3d_after/D/D18/{before,after}/`. Full EditMode **1845/1845**. |
| Edge-arrow polish (Maestro-approved) | done | see git log | `RivalIndicator`: a rival counts as ON SCREEN while any part of its body (CharacterController capsule widened to the model half-width, projected by new `ScreenEdgeProjection.TryProjectBounds`) overlaps the frame, with `FeedbackTuning.RivalOnScreenHysteresis` 0.02 on the way out only (`IsPartlyOnScreen`); on screen -> ring, no arrow (was: feet-point test, arrow on top of a bird whose feet were below the edge). Arrows stay out of HUD control zones: new `Visuals/HudControlZones` (joystick base + 4 hexes in Touch layout, 4-hex strip in desktop/pad; numbers mirrored from `TouchControls.uss`, panel size from aspect via PanelSettings 1920x1080 match 0.5, Screen.safeArea insets, +20 px ring pad; mode from `TouchControlsController.Mode`), `ScreenEdgeProjection.ClampToEdge/TryProject` zone overloads slide the arrow ALONG the edge band to the nearest free point and re-aim the bearing at the rival; clearance = `RivalChevronClearanceRadius` 0.65 x chevron size. Ring, player colour (E1), grey decoys, gameplay untouched. `Phase8ChunkDRivalArrowTests` (14: hysteresis/no-flicker, real-camera feet-below, sweep over 4 aspects x 3 modes x targets: never in a zone, on the band, bearing at the rival; USS + PanelSettings drift guards, wiring). Capture `tools/ui_capture/capture_rival_arrows.py` -> `Captures/env3d_after/D/arrows/after/{pc,mobile}/*_zones.png` (zones drawn over the match-camera shot): bottom-left arrow (0.045,0.045) -> (0.197,0.045), left-edge arrow at joystick height 0.24 -> 0.44, right-edge arrows 0.16/0.44 -> 0.595 (above the hex cluster). Open: two rivals blocked by the same zone can stack on the same spot (both right-edge arrows at 0.595); the earlier milk-churn overlap is a world prop under screen-space furniture and was not reproduced. EditMode 1859/1859 (D1/D8 cold-start flakes cleared on rerun). |

## 🔎 PHASE 8 FINAL AUDIT (2026-10-16): six-lens grade after chunks A+B+C - overall C- -> C+ -> B-

Fresh full capture `Captures/env3d_final/` (3-way original / re-audit / final pairs in `cmp/`), page https://claude.ai/artifact/8j5NN2zzB1rWAecqMoJbjm (v3). Grades: art direction B- (D+ -> C), readability B- (C- -> C+), 3D models B- (C -> C+), level design B+ (C -> B-), render pipeline B (C -> B-), materials B- (C- -> C+). 17 of 20 re-audit findings delivered, 2 partly (grass tiling, fence-hole core), 0 regressions. NOTE: the Editor's `CluckWars.PerformanceMode` pref was 1 during the capture, so `env3d_final` shows the 3 000-tri Performance Mode fence.
- **Open decisions E1-E5:** rival ring + edge arrows in player colour; fence fade slots for own pad + home piles; grass desaturate + retile; Fatty vs pile hue (fix mound gold first); Performance Mode scope (after the Pixel 9 profile).
- **Batch D (no decision):** mound clips to lemon (re-level grain tile); PC dark tones 13-20 % darker than Mobile (D7 contrast 20 -> ~10, SSAO 0.4 -> 0.25, fence dark-wood floor); mound reads as custard; PC surround grass untextured + flat hedges; flower decals white, in-arena mud decals read as empty piles; paths too bright/stencilled; pennant dark flag / edge-on / pole on the ring (r 2.67 vs ring 2.35-2.65); rings hidden under the mound (ghost arc); cream ring edge useless on light grass (dark edge on light ground); fence-hole core stipple (MaxFade 0.92); holes in feed sack/trough/churn/wheelbarrow/scarecrow; outside props clip the hedge, scarecrow crowds the coop; rim paths hidden behind the owner's near fence; no pile slow-band marking; opposite irregular piles mirrored (yaw %= 180); paths under the straw pad, grass strip past the fence; capture-tool tier leaks (4x MSAA RT, no post on PC overviews, Performance Mode not set/logged); unused PC RP features, ART.md section 2 stale.
- **Pixel 9:** shader warm-up for ghost / fence-hole variants; GPU time at the corner AND the centre pile with 4 live bots; Mobile shadow bias/distance; Performance Mode twin-fence memory.

## ✅ PHASE 8 chunk C COMPLETE (2026-10-16; S3c fog -> F1 tier-split haze, F2 SCT ±0.5 s shipped guard): re-audit fixes C1-C18 + decisions D2-D9 (Stages 1-3) - EditMode 1679/1679

**Stage 3 summary (2026-10-16):** S6 balance Option B `b1a8c2e`, S4 P1 Splash Aqua `78e0893`, S1 mound `e08dfa8` + glow `5d4f6c5`, S2 base kit `f54b3b9`, S3a barn/hedges `b330b3d`, S3b paths/decals/vignettes `1216496`, S3c fog **stopped** (needs a decision, see row), S5 Performance Mode fence `c1780b1`, S7 wrap-up (this). **Open for Maestro after Stage 3:** (1) S3c haze: baked haze on surround-only materials (recommended) vs full-screen haze pass (PC-only) vs ship greying fog; (2) SCT test tolerance +-1.5 s is loose as a drift guard (corner distance +5 %, reach -> 0 stay green) - mechanics-designer proposes a separate +-0.5 s solved tolerance for the shipped-asset test; (3) S2 coop moved along the other fence (no room 0.6 m off the corner fence outside the deposit disc), ~0.4 m from the C9 scarecrow; (4) `RivalIndicator` colours rival rings/chevrons by CLASS, so P1 aqua never reaches them; Fatty/Assassin feet rings sit under the grass (pre-existing); (5) vignette kit props are heavy (~75k tris total, ~43k in view at the cost corner) - low-poly kit or fewer props if the Pixel 9 pass struggles; (6) docs/site/index.html changed (S4 + S6) - republish; memory `sct-axiom-is-the-balance-authority` needs the S6 refresh.

Brief: scratchpad `env3d/phase8c_brief.md`. Decisions binding (memory `env3d-decisions-2026-10-15`). Stage 2 (D2 mound, D3 base kit, D5 surround art; Unity closed) done - asset files only, see the Stage 2 row; Stage 3 (wiring + fog + tests + captures) not started. **Open for Maestro after Stage 1:** (1) D9 centre pile oval is only 2-fold symmetric (round ~7.12 m for the same area would make it fully fair; footprint change); (2) BalanceOracle on the SHIPPED geometry puts SCT 5.5-7.3 s over target (Fatty 35.5 / Speedy 35.6 / Warrior 42.3 s vs 30/30/35; pre-existing, not D9) - its test still runs on an older smaller hand-written map, so it stays green; needs a stat re-solve; (3) C1 fence: a 3 000-tri protected-cap mesh is visually identical and +0.037 % see-through of silhouette area but 1.27x the original's see-through count - kept 4 000 under the strict reading; (4) Speedy and the P1 ring share the ART.md orange (dE00 5.6, ring only); (5) docs/site/index.html changed (D9) - artifact needs republishing.

| Item | Status | Commit | Notes |
|---|---|---|---|
| C1 fence regression | done | `3d432ef` | `Assets/Generated/wall_segment.fbx` restored to the original 4 000-tri mesh (pre-5bfc0ef bytes); `wall_segment_inner.asset` regenerated from it (B4 UV rule). Candidates (~3 000 protected-cap, 1 642) were measured with the new match-camera guardrail `tools/ui_capture/capture_c1_fence.py` (4 corners, see-through pixels inside the fence mask, `Captures/env3d_after/C/C1/`) and neither stayed within +0.5 % of the original, so the full mesh ships (+2 358 tris x 108 panels back, accepted). `Phase8ChunkC1Tests` (tri floor 3 900, pivot/bounds, open-edge count). Survived a PC crash mid-item; re-verified after relaunch. EditMode 1368/1368. |
| C2 ghost fade (Invisibility / Smoke Roost / stun) | done | see git log | New `Art/Shaders/ChickenGhostLit.shader` + `CWChickenGhost.hlsl`: opaque-queue 4x4 Bayer clip on `_BaseColor.a` (the alpha `ChickenVisuals` already writes via MPB) in ForwardLit, GBuffer, DepthOnly, DepthNormals, ShadowCaster; Bayer helper moved to shared `CWDither.hlsl` (fence fade includes it). `ChickenVisuals` swaps every body renderer's `sharedMaterials` to one shared ghost twin per class material (template `Art/Materials/Chicken_Ghost.mat`, properties/keywords copied from the original) only on transitions below 0.99, shadow casting off below 0.5, exact originals + shadow mode restored at >= 0.99 / SetModelRoot / OnDestroy; missing template logs one ILogService error. Owner and rivals see the same fade (networked `VisualOpacity`): stun 0.40 ~6/16 px kept (grey-out unchanged), Invisibility / Smoke Roost 0.2 ~3/16 px (faint ghost, never fully hidden); rival ring/chevron hidden below 0.9 as before. No ability values changed. Shader compiles clean on GLES3/Vulkan/D3D. `Phase8ChunkC2Tests` (11). Captures `Captures/env3d_after/C/C2/` (`owner_side_by_side.png` 1.0/0.4/0.2, `lineup_*`). EditMode 1379/1379. Pre-existing warning noticed: `CWFenceFade.hlsl:67` "potentially uninitialized variable". |
| C3 project materials for piles + bases | done | see git log | New `Art/Materials/FoodPile.mat` + `PlayerBase.mat` (URP Lit, white base, smoothness 0.05, spec + env reflections off float AND keyword, GPU instancing); `FoodPile.prefab` / `PlayerBase.prefab` re-pointed off the package `Lit.mat` (no scene overrides existed; piles/bases spawn at runtime, `PlayerBase.ApplyTint` / `FoodPileVisuals` still write `_BaseColor`/`_Color` by MPB). Added to `Phase8ChunkA2Tests` matte list + coverage filter. Guardrail `Phase8ChunkC3Tests`: every enabled Mesh/SkinnedMeshRenderer in Game + Map scenes and every `Assets/_Game/Prefabs` prefab uses an `Assets/` material. Disabled renderers exempt: Map.unity's 4 boundary walls + 8 `Terrain_Standard_*` boxes are collider-only with disabled cube renderers still on the package Lit.mat. |
| C4 FoodPileVisuals MPB | done | see git log | MPB written only when the fill ratio moved > 0.005 from the last WRITTEN ratio, on first frame, or on landing exactly on 0 / 1 (`FoodPileVisuals.ShouldWriteTint`); scale still updated each frame. `Phase8ChunkC4Tests`. |
| C5 no shadow casting on ground + zone discs | done | see git log | `MapGenerator.BuildPlane` / `AddZoneMarker` set `ShadowCastingMode.Off`; Map.unity (BINARY) updated via new `Editor/ZoneMarkerBaker` (menu `Cluck Wars/Map/Apply Ground + Zone Fixes (in place)`, also called by `MapSceneBaker`). Object-by-object inventory dump before/after: only castShadows On->Off on `GeneratedGround` + 13 zone discs (receive stays on) plus the mesh swap in C17; transforms/colliders/materials identical. `Phase8ChunkC5Tests`. |
| C17 64-segment zone discs | done | see git log | New `Gameplay/ZoneDiscMesh` (same radius 0.5 / height 2 as the built-in Cylinder, 64 sides, 260 verts / 256 tris vs 88 / 80) saved as `Art/Meshes/ZoneDisc64.asset`; all 13 `PileZone_*` / `BaseZone_*` in Map.unity use it (same scale/position, no colliders); `AddZoneMarker` uses it for the unshipped procedural path. `Phase8ChunkC17Tests`. EditMode 1405/1405. Match-camera captures (pile tint carries on the matte material, round discs, no pink): `Captures/env3d_after/C/C3/c3_{base0,base1,centerpile}_match.png`. |
| C6+C7 shadows + unused RP features | done | see git log | YAML diff = only these fields. Mobile_RPAsset: soft shadows 0 -> 1, quality Medium -> Low, volume update EveryFrame -> ViaScripting (no Volume components anywhere; Mobile has no post), light layers off, reflection-probe blending + box projection off (no probes in the project), additional lights per object 4 -> **3, not 2/Disabled**: no Light components in prefabs/Map/ability VFX, but `MenuChickenStage` builds 4 runtime directional studio lights (Key = main, Fill/Rim/Front = additional) and Mobile_Renderer is Forward, so 2 would drop one on Android; a match has no additional lights. PC_RPAsset: soft quality High -> Medium, additional-light shadows off; volume update stays EveryFrame for D7. `Phase8ChunkC6C7Tests` (9); Mobile_RPAsset guardrail green. Captures `Captures/env3d_after/C/C6/` (both tiers, soft shadows). Mobile cost `env3d_cost/C6C7.json`: batches 61, SetPass 32, tris 274k (the +~120k vs B_final is C1's restored fence incl. shadow pass), Camera.Render CPU 0.51-0.59 ms. Soft-shadow GPU cost: Pixel 9. EditMode 1414/1414. |
| C8 local "You" nameplate on top | done | see git log | `ChickenNameplate`: constants `LocalPillOrder` 11 / `LocalTextOrder` 12, rivals `RivalPillOrder` 1 / `RivalTextOrder` 2 (dot ring 2, dot 3). The label text's order is set in `FitMarks` from `HasInputAuthority` (the existing local-vs-rival switch). `Phase8ChunkC8Tests` (2). |
| C15 Surround_Grass / Surround_Hedge matte | done | see git log | Both: spec highlights + env reflections off (float AND keyword), GPU instancing on (smoothness already 0.05 / 0); colours untouched. Added to the `Phase8ChunkA2Tests` matte list; the coverage filter now also matches `Surround_*`. Barn left for Stage 2. |
| C18 capture tools really switch tier | done | see git log | `capture_env3d.py` / `measure_phase8_cost.py`: the Mobile level is excluded from Standalone, so in Play mode `SetQualityLevel` cannot reach it (verified: names = [PC]). `Quality("capture")` (Edit mode, before Play) selects the real Mobile level with `SetQualityLevel`, snapshots RP asset / vSync / lodBias / skin / aniso / pixel lights / maxLOD / soft particles / RT probes, and re-selects the previous level; `mobile` in Play applies the snapshot (vSync 0, lodBias 1 ...) and tags the tier so `inventory_*.json` says `"quality":"Mobile"` + vSync; `restore` re-applies the PC snapshot. Always restored in `finally` (`cleanup()`), `cs()` now raises on failures instead of printing and continuing, `Free()` throws a clear message when no match camera exists. |
| C9-C12 arena dressing | done | see git log | Map.unity (BINARY; inventory dump 540 -> 546 objects, only `MapProps` dressing changed: 13 moved, 13 swapped, 3 added; geometry/colliders/piles/bases/fence/arm walls/NavMesh untouched; scripts + inventories scratchpad `env3d/C9_12/`). **C9** scarecrows out of the rim openings into each base's fence pocket, 4-fold: `_0` (-6.12,23.80) -> (15.20,23.80) and its 90-degree rotations (`_16` (-23.80,15.20), `_5` (-15.20,-23.80), `_11` (23.80,-15.20)); >= 5 m from every arm tip, > 6 m from pile edges; not outside the fence (a 2.2 m scarecrow behind the 2.97 m fence would vanish at the 30-degree pitch). **C10** the 5 loose crates (`InnerProp_0_a/2_b/3_a/5_b/6_a`, list verified) -> barrel / hay bale, no colliders. **C11** arm k (`Terrain_Standard_k`, 22.5 + 45k deg) maps to arm k+2 under +90 deg, so even arms share one kit and odd arms another; types swapped to match (incl. churn/feed-sack/wheelbarrow slots), new `Dress_milk_churn_17/18/19`, snaps <= 0.4 m. **C12** a separating-axis test on real vertices found no dressing cutting into an arm wall (every hugging prop 25.7 cm clear; the reported poke-through was world-AABB inflation + joint gaps/rail stubs = C13); no moves, now guarded. Tests: A5 extended (tall dressing >= 4 m from arm ends; SAT overlap <= 2 cm), `Phase8ChunkC10Tests`, `Phase8ChunkC11Tests`. Captures `Captures/env3d_after/C/C9_C12/`. EditMode 1424/1424. |
| C13 arm wall joints | done | see git log | The panel's posts sit ~0.15 m in from its ends (rail stub beyond), so the brief's pitch = length - post width would still double posts: the re-lay (`Editor/MapPropsRescaler.cs` `SolveArmPanels(colliderLength, postSpacing, endSpan)`, `TryMeasurePanelProfile` measuring post caps = top 8 % of vertex height) uses pitch = post-centre spacing (1.393 m; post width 0.304 m, stubs 0.149/0.152 m), so neighbours share one post. 7 panels x1.057 -> 10 x1.027 per arm (56 -> 80; Map.unity BINARY, inventory 546 -> 594, only `InnerWall_*` changed, all prefab-linked on `wall_segment_inner`). The old layout also had open see-through gaps at joints (`Captures/env3d_after/C/C13/before|after/closer_arm0_joints_mid.png`). Run ends: the stub cannot be removed without a mesh change (C1/B4 pin the mesh), so each collider end sits mid-stub: end post ~7 cm inside, stub ~7 cm past (was post 15 cm in). No visible z-fighting at the shared posts; leftover: the upper-rail stub peeks ~3 cm above the next panel's top rail (small nub). Cost (Mobile, same corner A/B): tris 252.5k -> 288.5k, batches 56 -> 60, SetPass 22 -> 23, Camera.Render CPU ~0.5-0.7 ms (`env3d_cost/C13_before|after|head.json`). `measure_phase8_cost.py` fixed (C18 left `CI` undefined in its C# snippet). `Phase8ChunkC13Tests` (2). EditMode 1426/1426. |
| C14 prop mesh holes | done | see git log | barrel / feed_silo / bush_round / hay_bale (`Assets/Generated/*.fbx`, same object/mesh/material/UV names, pivot, axis; .meta + textures untouched; bounds within 1 mm). These AI meshes are overlapping shell soups (~1 open edge per tri): the see-through gaps are cracks between shells, and weld 1 mm + fill (closed loops <= 6 edges, UV/normal from the largest neighbour) + ray-survey re-orientation (Blender recalc made it worse) cut see-through pixels only ~15 %, so each mesh also got a closed inner liner at 90-92 % radius textured from the surface it hides behind. Tris barrel 1233 -> 1438, silo 1311 -> 1578, bush 2297 -> 2519, hay 1350 -> 1517 (+12-18 %); open edges 1415 -> 1290, 1651 -> 1426, 2545 -> 2395, 1492 -> 1387. Bush: no flips (they exposed dark inner lumps); a few dark crevice slivers remain (read as foliage depth). Leftovers: a few specks at the barrel's lower hoop, one brownish liner patch on the hay bale. Scripts scratchpad `env3d/C14/`. Captures `Captures/env3d_after/C/C14/sheets/cmp_*.png`. `Phase8ChunkC14Tests` (4). EditMode 1430/1430. |
| C16 fence-fade band | done | see git log | `FenceFadeRules.InnerRadius` 0.09 -> 0.12 (new `EdgeBandWidth` = Outer - Inner = 0.03 screen heights, ~12 px / 3 dither tiles at 406 px); Outer 0.15, MaxFade 0.92, rim (centre 0.14, width 0.02, 0.45) unchanged, rim still inside the outer edge with ~12/16 px surviving. `CWFenceFade.hlsl` `CW_FenceFadeClipRim` rewritten with a single exit (the early return inside `UNITY_BRANCH` before `clip()` caused the "potentially uninitialized variable" warning in ForwardLit); same behaviour, fade variant compiles clean on GLES3/Vulkan/D3D. `Phase8ChunkC16Tests` (8). Captures `Captures/env3d_after/C/C16/` (`fence_fade__play__zoom_side_by_side.png`). EditMode 1438/1438. |
| D8 ground + crate colour | done | see git log | `Materials/GrassFloor.mat` `_BaseColor`/`_Color` (1,1,1) -> (0.869,0.827,0.710); `Art/Materials/Prop_crate.mat` (1,1,1) -> (0.61,0.69,0.84); textures untouched, YAML diff = colour fields only. Measured (Rec.709 luma on 8-bit match-camera pixels, grass-only mask from a full vs subject-isolated render pair, same session/frame): grass 190.5 -> 158.5 on BOTH tiers, mean RGB (123,222,80) -> (107,184,58), hue ~5 deg warmer, saturation 0.64 -> 0.69 (a first olive candidate was rejected, `D8/rejected_iter1_olive/`). Crates render (154,107,76) PC / (158,110,78) Mobile, was (238,153,89) = 5.3 dE00 from P1; now min dE00 21.9 vs P1-P4 (16.9 vs the grey Neutral seat colour); crates now share the fence-wood brown family. Fatty/Speedy vs grass: front-lit median luminance contrast up (Fatty 1.56 -> 1.94, Speedy 1.41 -> 1.57 PC), back-lit median down (Fatty 5.33 -> 3.67) but the weakest pixels improve (share >= 1.5:1 Fatty 81 -> 88 %, Speedy 56 -> 73 %); no chicken pixel within 10 dE00 of the grass. `Phase8ChunkD8Tests` (7). Captures `Captures/env3d_after/C/D8/sbs/`. EditMode 1445/1445. |
| D7 PC post ON | done | see git log | `RenderTierPolicy.PcPostProcessingEnabled` false -> true (Mobile never gets post: `MatchCamera.ApplyRenderTier` turns it off, Mobile LDR + volumes ViaScripting). `Assets/Settings/CW_MatchProfile.asset` (the default volume profile of both RP assets; still no Volume components in any scene): Neutral TM, bloom threshold 1 / intensity 0.25 -> 0.2 / scatter 0.5, vignette 0.2, inactive MotionBlur removed, **added ColorAdjustments postExposure 0.3 + contrast 20 (PC-only compensation)**. PC HDR on: 4.5-5.4 % of the frame > 1.0 (peak 1.43), so bloom is a faint highlight glow (~1-1.5 % of pixels change > 8/255). Luma (D8 method) Mobile / PC no post / PC post raw / PC shipped: grass 158.2 / 158.1 / 146.0 (-7.7 %) / 163.5 (+3.4 %); food 233.4 / 228.0 / 191.1 (-18.1 %) / 219.3 (-6.0 %); saturation vs Mobile shipped grass +3 %, food -7 %. Contrast instead of saturation: exposure alone left food 12-15 % dark (Neutral TM compresses bright colours); a saturation boost over-saturated the grass > 30 %. PC post GPU cost +0.4 ms at 1080p (RTX 4060 Ti, timed render 1.68-1.75 -> 2.09-2.17 ms). Evidence `Captures/env3d_after/C/D7/compare_{grass,food}_4way.png`, numbers `final/d7_numbers.json`. `Phase8ChunkD7Tests` (8); no A7 test changed. EditMode 1453/1453. |
| D4 outer fences fade for any chicken | done | see git log | Hole per occluded chicken (same dithered hole + cream rim), not a per-panel fade. The local bird keeps its own hole on every fence material (unchanged); up to 8 extra slots (`FenceFadeRules.MaxBirdSlots`, global float4 array + count) for every other chicken in `ChickenController.ActiveControllers` - rivals and Doppelganger decoys through one code path (decoys are Chicken-prefab variants in the registry; a test forbids decoy/authority/bot checks in the driver). Each candidate: `IsOccluded` vs OUTER panels only, smoothed 0.15 s, target strength = its networked `VisualOpacity` (a 0.2 Invisibility/Smoke ghost opens only a ~20 % hole, never revealing more than the ghost); off-screen holes skipped; strongest win, ties nearer screen centre. Outer vs inner by material keyword `_CW_FENCE_ALL_BIRDS` (`shader_feature_local_fragment`, keeps SRP batching): on in `Prop_wall_segment.mat` (52 boundary panels + prefab default), off in new `Prop_wall_segment_Inner.mat` (80 `InnerWall_*`, Map.unity BINARY: 594 objects, only those 80 material swaps) and the coop; `MapPropsRescaler` clones now copy materials. Global `_CW_FENCE_FADE` still off unless some on-screen hole > 0; shader loop constant bound 8, branch per live slot, clean on GLES3/Vulkan/D3D. Mobile cost (`env3d_cost/D4.json`): batches 60-61, SetPass 23-28, tris 252-289k, Camera.Render 0.59-0.73 ms = within the between-match noise; fragment ~40-45 ALU per live hole on fence pixels only (0-2 typical). Coops stay local-only. Captures `Captures/env3d_after/C/D4/` (own corner, rivals behind near/far fence, rival at an inner wall = no hole). `Phase8ChunkD4Tests` (27); A10 only gained the inner material in its matte list. Untested: real-device GLES3/Vulkan (Pixel session). EditMode 1481/1481. |
| D6 Speedy model | done | see git log | Visual-only: new `ChickenClassRegistrySO.Entry.ModelScale` (+ `ResolvedModelScale`, zero -> 1); `ChickenClassRegistry.asset` Speedy ModelScale (1.2, 1.3, 1.2) (x1.3 tall, leaner), others (1,1,1); Speedy `TintStrength` 0.25 -> 0.6 (TintColor #E85A2A unchanged; 0.8+ broke the DataIntegrity 0.6 ceiling and crept toward crate/Warrior). `ChickenController.AttachClassModel` scales the model root (feet stay planted; `ChickenAnimator` rest scale follows) and lifts head overlays (nameplate, cargo bars, status badges, stun stars; `SetHeadLift`) by cc.height x (scaleY - 1) = +0.48 root-local (+0.41 m world); ground rings stay on the hitbox. CharacterController 1.6/0.4/0.08, root scale 0.85, `Speedy.asset` stats untouched (pinned by tests); Generic rig + 5 clips intact. Rendered Speedy lit median (224,161,44) -> (221,139,33); dE00 vs Fatty 14.1 -> 21.9, vs D8 crate 24.4 -> 19.7, vs Warrior 36.5 -> 28.9, vs P1 ring 8.6 -> **5.6** (ART.md gives Speedy and P1 the same orange; ring only). Captures `Captures/env3d_after/C/D6/{before,after}/lineup_*.png`, `after/speedy_clips_sheet.png`. Follow-up: the menu chicken stage / Ability Lab do not read `ModelScale` yet (menu Speedy stays x1). `Phase8ChunkD6Tests` (11). EditMode 1492/1492. |
| D9 pile fairness | done | see git log | **Jitter 0** (`Game.unity` `_pilePositionJitter` 0.4 -> 0; any future nudge is ONE vector per match rotated 90 deg per corner, `MapGenerator.FourFoldNudge`; keep-clear discs keep 0.4 via `PileKeepClearSlack` so a re-bake reproduces the arms). Oracle on the SHIPPED geometry (Map.unity discs, not the drifted fixture): every seat base->personal 7.882, ->both contested 21.858, ->centre 30.833 m; SCT Fatty 35.50 s/2, Speedy 35.60 s/4, Warrior 42.25 s/3 on all four seats. Before (independent +-0.4 m per pile, 4 000 sampled matches): seat spread mean/p95/max personal 0.42/0.66/0.79 m, contested sum 0.68/1.11/1.48 m, SCT 0.13-0.14/0.21-0.24/0.32-0.38 s. **Collision = visible oval:** `FoodPile.CreateBlocker` convex `MeshCollider` on `PileFootprintShape.UnitPrism` (48-gon ellipse prism, worst 4 mm off the oval) replaces the bounding-box `BoxCollider`; carve = 10 nested `NavMeshObstacle` boxes (worst 0.146 m centre, <= 0.08 m others); `DistanceToSurface` / `SurfaceApproachPoint` measure to the yawed ellipse. `FoodPileVisuals`: mound X,Z = root footprint only, widest ring seated on the ground (`_widestRingDepth` 0.38), fill reads through height 1.0 -> 0.3 (was a second X,Z shrink: ~0.8x the collider full, ~0.3x near empty); `FoodPile.prefab` Cube y 0.25 -> 0.38. **Orientation:** new `[Networked] FoodPile.Yaw`; personal + contested long axis points at the centre (`PileFootprintShape.RadialLongAxisYaw`); Map.unity (BINARY, inventory 594 objects) only 6 `PileZone_*` yaws changed (`ZoneMarkerBaker` now orients them); NavMesh not rebaked (piles carve at runtime, discs are collider-free). Base->surface every seat: personal 5.553 -> 6.082, contested 19.703/20.053 (chiral) -> 20.106/20.106, centre 25.782 -> 27.250 m. Runtime (`tools/ui_capture/capture_d9_piles.py`): 72/72 base->pile approach paths complete on the live carved NavMesh and end in collect range; CharacterController stops 0.05-0.08 m (skin) off the oval on axes and diagonals (box was 0.43-1.02 m proud); bots drained piles of all 3 tiers. `PlaceholderMeshFactory.ExtractPrimitive` DestroyImmediate outside Play. Open: centre oval is 2-fold only (E-W 7.8 x 6.5); Oracle SCT on the shipped map is 5.5-7.3 s over target (pre-existing fixture drift, not D9). `Phase8ChunkD9Tests` (11). Captures `Captures/env3d_after/C/D9/`. EditMode 1503/1503. Pixel-session watch item: the carve is 10 nested NavMeshObstacle boxes per pile (~130 carving obstacles), re-carved when a pile toggles blocking. |
| Stage 2 assets (D2 / D3 / D5) | done (files only, not wired) | see git log | All under `Assets/Generated/Env/` (+ `Textures/`); **no .meta files - Unity generates them on first open in Stage 3**. Local only (procedural Blender + Flux tiles), no paid 3D calls. **D2** `food_mound.fbx` 1 200 tris, unit-footprint space (ground ring at y 0, pivot base centre, peak 0.80 = 1.12 m under the 1.4 root Y), apron <= 0.097 in the last 0.08 inside the outline; per Maestro's follow-up the outline is an IRREGULAR oval (r 0.41-0.495, never > 0.5, so inside the D9 ellipse collider at every fill; data `pile_outline.json`, 128 pts mound + disc, Unity-local mapping to verify once); one mesh reads full/half/low via the existing Y scale. `food_mound_empty.fbx` 384 tris, 16 uneven grain clumps (swap in at Amount 0, scale 1, y +0.015). `pile_disc_irregular.fbx` 288 tris optional replacement for the `PileZone_*` ellipse discs. Material: URP Lit matte + `grain_corn_tile_neutral.png` (UV x4 across the diameter), existing MPB tint. **Readability finding:** with ColorScheme FoodPileEmpty `#7A6040` the low (<~25 %) and empty states vanish into the `#6E5235` disc; `Lerp(Empty, Full, 0.35)` as the floor reads - needs a ColorScheme/FoodPileVisuals change in Stage 3 (ART.md waypoint) and `Phase8ChunkD9Tests.Mound_GroundRing_IsTheColliderOval...` must relax its r >= 0.5-tol half (keep r <= 0.5). **D3** `pennant.fbx` 74 tris (`Pennant_Pole` flat wood + `Pennant_Flag` two-sided, MPB player tint on the flag only, `pennant_cloth_hem.png`; reads small at the match camera - scale 1.3-1.5x); `straw_floor_tile.png`; existing `nest_basket` checked: plate-free, 3 300 tris, unchanged. **D5** `barn.fbx` 988 tris + `barn_albedo.png` 2048 (Android 1024), one matte material, same footprint as `big_barn`, no silo, swap the child of `Prop_big_barn.prefab`; `hedge_strip.fbx` 576 tris per 60 m run (`Hedge_Side`/`Hedge_Top` with `hedge_leaf_tile(_top).png`, UV in metres) replacing the 4 `ArenaHedge` cubes at (0,+-28.8)/(+-28.8,0), y 0, X scale 0.993 (2 304 tris total vs 48 - Mobile cost to measure); `dirt_path_tile.png` + `dirt_path_edge_mask.png`, `flower_patch_decal.png`, `mud_puddle_decal.png` (alpha-clipped quads, not URP Decal Projector, on Mobile); 7 prop vignettes outside the fence from the existing kit (list in the Stage 2 report). Fog is a Stage 3 RenderSettings job. Working files/renders: scratchpad `env3d/C2gen/`. |
| S6 Balance - Option B (Stage 3) | done | see git log | **Reach-aware Oracle.** `OraclePile` gains `Footprint`/`Yaw`, `OracleMap` gains `BaseRadius`/`CollectReach` (all default 0 = old centre-to-centre model); a leg is `max(0, centre distance - r_from - r_to)`, pile r = oval radius toward the other end (`PileFootprintShape.RadiusToward`, new) + reach, base r = `PlayerBase._depositRadius` (2.5); nearest pile still centre-to-centre. `ShippedMap.OracleMap(seat)` / `ShippedPiles()` (moved from D9 tests) build the map from MapGenerator formulas + Game.unity + prefab `_depositRadius` / `_collectReach`; the SCT test runs all 4 seats on it; the stale hand-copied `Task8OracleMap` and its two guard tests are gone; new tests: hand-computed legs (5.5 m; oval 2 vs 1; clamp at 0) and total food = 2 x win target. **Data:** PeckCooldown Speedy 0.77 -> 0.71, Fatty 0.78 -> 0.71, Warrior 0.91 -> 0.79 (Assassin exempt). Oracle now: Speedy 30.02 s / 4, Fatty 30.05 / 2, Warrior 34.98 / 3 on every seat (old centre-to-centre on the shipped map was 34.6 / 34.2 / 40.2). Drift probes: `_baseCornerDistance` 27 stays GREEN (+0.9..+1.2 s, inside the +-1.5 s tolerance - it moves piles too), 28 goes red; Warrior 0.91 goes red. mechanics-designer review APPROVED (independent Python re-derivation matches); it recommends (Maestro decision, not applied) a tighter solved-tolerance for the shipped-asset test (e.g. +-0.5 s; +-1.5 s stays the GDD design band) because corner distance +5 %, `_collectReach` -> 0 or +-0.06 s on one cooldown all stay green today. Optional NavMesh check: wall detours up to x1.38 on seat 0 -> Contested0 (report only, model unchanged). EditMode 1505/1505. **Maestro:** republish the compendium (`peckCd` + cooldown range updated) and refresh memory `sct-axiom-is-the-balance-authority`. |
| S1 D2 grain mound wiring (Stage 3; centre warm glow = shader-artist follow-up) | done | see git log | **Mound:** `FoodPile.prefab` child `Mound` (was `Cube`; keeps its trigger BoxCollider) is `FoodPileVisuals._meshRoot`; new child `MoundMesh` carries `Env/food_mound.fbx`'s mesh with the FBX node's 270 deg X rotation (Blender Z-up; do NOT use `bakeAxisConversion`, it flips to 90 deg / negative Z), material new `Art/Materials/FoodMound.mat` (URP Lit matte, `grain_corn_tile_neutral.png`, white base, smoothness 0, spec + reflections off, instancing; replaces the deleted `FoodPile.mat`; A2 matte list + C3 prefab test re-pointed). `_widestRingDepth` 0, heights 1.0/0.3. `PlaceholderModel` + the procedural `Kind.FoodMound` removed from the prefab / `PlaceholderMeshFactory`. **Empty swap:** `FoodPileVisuals` (`_moundFilter/_fullMesh/_emptyMesh/_emptyLift`) swaps to `food_mound_empty.fbx` mesh at `Amount <= 0`, scale 1, y +0.015 (`MoundPose`), swaps back when food returns. **Tint floor (Maestro-approved):** `FoodPileVisuals.TintFor` = `Lerp(Empty, Full, max(fill, 0.35))` (`TintFloor`), floor colour (0.61, 0.49, 0.20) with the shipped ColorScheme; clamp not remap (above 35 % unchanged); ART.md colour waypoints updated; C4 write-on-change untouched. **Discs:** the 9 `PileZone_*` in Map.unity (BINARY; baked via `ZoneMarkerBaker` / menu `Apply Ground + Zone Fixes`, inventory 594 objects before/after, exactly 9 lines differ) use new `Art/Meshes/PileDiscIrregular.asset` (the FBX mesh with its node rotation applied, so the zone object keeps its own MeshFilter/Renderer; Y scale 0.01 -> 1 and y 0.01 -> 0 give the same 0..0.02 m slab), same yaw/footprint scale, PileZone.mat, no collider, castShadows Off, receive On; BaseZone discs untouched. C17 now covers the 4 base discs (64-seg); the pile discs are checked in `Phase8ChunkS1Tests`. `Phase8ChunkD9Tests.Mound_...` -> `Mound_NeverPokesOutsideTheColliderOval_AtEveryFill` (r >= 0.5 half dropped). **For the future collider:** `Env/pile_outline.json` points are ALREADY Unity-local (x, z) of the imported mesh in pile-root space (after the 270 deg node rotation): use `(x, z) = (json[0], json[1])`, NOT the `(-bx, -by)` its `convention` note claims (verified: worst polyline distance to the ring 0.003 mound / 0.001 disc units with the direct mapping, 0.05-0.08 with the negated one). Captures `Captures/env3d_after/C/S1/` (centre / contested / doorstep x full/half/low/empty, match + close, `contact_match.png`, `contact_close.png`, `shots.txt`). Mobile cost (fixed corner, S1.json) 59 batches / 27 SetPass / 262.7k tris / Camera.Render 0.50-0.58 ms vs C13_head 60 / 23 / 288.5k / 0.51 (the old sphere-mound was heavier; SetPass +4 is the new material/texture state). EditMode 1514/1514. **Open:** centre warm glow (shader-artist), future oval collider from the outline. |
| S1b centre-pile warm glow (Stage 3) | done | see git log | Ground halo, not emission (grain stays matte): child `CentreGlow` on `FoodPile.prefab` (disabled by default), baked ring `Art/Meshes/PileGlowRing.asset` (768 tris, inner edge under the mound, fades ~1.2 m past the footprint), `Art/Materials/PileGlow.mat` (URP Particles/Unlit alpha-blend, food gold #F5C842, no channel > 1 so it cannot feed PC bloom; no shadows). New `[Networked] FoodPile.IsCentre` set via onBeforeSpawned by `MapGenerator` (visual-only). Alpha `0.6 x Lerp(0.35,1,fill)`, 0 when empty, written in the C4 throttled path. Measured full pile: glow-area peak luma PC 218.5 / Mobile 231.3, surrounding grass unchanged (169.7 vs 169.5 / 166.4 vs 166.2); PC raw pixels > 1.0 unchanged; Mobile cost +1 SetPass, +768 tris, CPU unchanged. `Phase8ChunkS1Tests` +5, C3 test exempts the glow renderer (material still under Assets/). EditMode 1519/1519. Captures `Captures/env3d_after/C/S1_glow/` (full/half/empty x PC/Mobile + no-glow pairs). Note: at full the halo turns the disc rim pale gold; tune `_glowPeakAlpha` (0.6) if too strong. |
| S2 D3 base kit (Stage 3) | done | see git log | `PlayerBase.prefab` `Kit`: straw floor (`BasePadFloor.asset` r 2.5, 64 seg, 2 m/tile, `BaseKit_Straw.mat`, player tint 12 % capped 15 % in code) at y 0.012, thick player-colour ring 2.35-2.65 m (`BasePadRing.asset`, `PlayerBase.mat`) at y 0.02, both no shadows; `pennant.fbx` x1.5 (flag `BaseKit_PennantFlag.mat` tinted by MPB, pole `BaseKit_PennantPole.mat` #6B4D30, no collider) beside the pad outside the +-60 deg cone toward the centre (a corner pennant hides behind the 2.97 m near fence in the owner view). Kit authored for corner 0, yawed per corner in `Spawned()` (`KitYawFor`). `ApplyOwnerTint` now tints only ring + flag (full) and straw (`FloorTintFor`), not every renderer. 9 296-tri sphere tray retired (`PlaceholderMeshFactory`); BaseZone dark discs kept but renderers off (MapGenerator/ZoneMarkerBaker so a re-bake keeps them off). Map.unity (BINARY) inventory 594 -> 594, 16 lines: coop/nest/barrel transforms x4 + 4 BaseZone renderers off. **Judgement call:** the brief's "coop 0.6-0.8 m off the corner fence" has no room (fence inner face 2.98 m from base centre vs deposit radius 2.5), so the coop slid along the OTHER fence (base 0: (17.30, 23.23), 0.71 m off the fence, >= 2.15 m from every bot path; the base->centre side was rejected: 13/36 runtime NavMesh bot paths crossed it); it now stands ~0.4 m from the C9 scarecrow (a bit crowded). Nest basket in the corner 0.60 m off both fences, mesh >= 2.5 m from base centre. Gameplay unchanged (deposit 2.5, bases +-21.8025, colliders, NavMesh). Mobile cost vs S1b: batches 59 -> 65, SetPass 28 -> 27, tris 262.7k -> 271.2k, Camera.Render 0.50 -> 0.51-0.53 ms. `Phase8ChunkS2Tests` (+27, clearances on mesh vertices). EditMode 1546/1546. Captures `Captures/env3d_after/C/S2/` (owner view PC + Mobile, seat-2 view, contact sheet, before/after). Follow-ups: flag faces the owner camera so rivals sometimes see it edge-on; Unity keeps re-adding `_MainTex` to `FoodMound.mat` on save (URP sync, harmless; reverted). |
| S3a D5 barn + hedges (Stage 3) | done | see git log | `Prop_big_barn.prefab`: old nested `big_barn` (with its silo) -> child `barn` on `Generated/Env/barn.fbx` (270 deg X kept), new matte `Art/Materials/Prop_big_barn.mat`, no shadow casting (B3 rule), no collider (none before); `barn_albedo.png` Android 1024 / Standalone 2048. Map.unity `ArenaHedge/Hedge_N/S/E/W` edited in place (Unity API): `HedgeStrip` mesh, yaw 0/180/90/270, X scale 0.993, matte `Hedge_Side.mat` / `Hedge_Top.mat` (white base; leaf tiles already average the old Surround_Hedge colour), shadows off, no colliders (none before). Inventory 594 -> 594, 5 lines (barn child + 4 hedges). Detail map `hedge_macro_variation.png` imported sRGB off but NOT used (subtle, extra sample on Mobile). Mobile cost vs S2: batches 65 -> 67, SetPass 27 -> 29 (2 hedge materials), real tri delta ~+2.3k (tool swing hides it), CPU 0.52-0.59 ms. `Phase8ChunkS3Tests` (5) + A2 matte list. EditMode 1557/1557. Captures `Captures/env3d_after/C/S3a/` (overviews PC/Mobile, `match/` corners + edges). Unused now: `Surround_Hedge.mat`, `Assets/Generated/big_barn.fbx` (left in place). |
| S3b D5 paths + decals + vignettes (Stage 3) | done | `1216496` | New re-runnable baker `Assets/_Game/Editor/GroundDressingBaker.cs` (menu `Cluck Wars/Map/Bake Paths + Decals + Vignettes (in place)`) owns new root `MapGroundDressing` (Paths, Decals) and `MapSurroundings/Vignettes` in Map.unity (BINARY; inventory 594 -> 742, 148 additions, 0 existing lines changed). **Paths:** one mesh `Art/Meshes/DirtPathsCorner.asset` (corner 0, 1 800 tris) yawed -90k on `DirtPaths_Base0..3`, y 0.01 (hub fork +2 mm), ~1 m wide, rounded tapering ends, no shadows cast, no colliders. Routes from the baked NavMesh: Doorstep base -> personal; Rim base -> the contested pile through the gap between the even arm's rim tip and the side fence (base 0 -> Contested3); Hub fork off the doorstep -> round the odd arm's hub tip (odd arms are joined to the fence) -> the other contested pile (base 0 -> Contested0). No centre path (shared pile, has its glow; 4 more spokes read as roads). Rim paths hug the side fence, so in the owner's own view they are mostly behind the near fence (visible in rivals' views and through the fence fade). `Art/Textures/DirtPathStrip.png` (derived: dirt tile RGB, alpha = edge mask x wear holes; 4 m x 1 m, U repeat) on `Ground_DirtPath.mat` (URP Lit matte, alpha clip 0.5, alpha-to-mask). **Decals:** `Art/Textures/GroundDecalsAtlas.png` (flower | mud; flower alpha x0.4/0.35 so one 0.4 cutoff keeps its 0.35 edge; preserve-coverage mips) on `Ground_Decals.mat`; 12 in the arena (4-fold: 2 flower patches + 1 mud patch against arm 1's face per quarter, off paths/piles/pads/arm walls). No URP Decal Projector. **Vignettes V1-V7** from the prop kit, no colliders, shadows off: V1 corner nook x4 (re-fitted into the 1.9 m fence-hedge corner square, sack x0.95 -> 0.76 m), V2 N (-7,31.6) / S (7,-31.6) (S made the exact half-turn of N; table said 8), V3 E/W gap (churns x0.78 -> 0.78 m: the match camera turns with the home corner, so every gap is someone's near side; table crate -> barrel because crates are the C10 cover language), V4 E/W, V5 9 flower decals at the hedges' outer foot, V6 barn yard (barn frame), V7 silo aprons (offsets pushed out ~20 % to clear the silo). A2 matte list + `Ground_` prefix. `Phase8ChunkS3Tests` +10 (exist, 4-fold/2-fold, no colliders/obstacles/shadows, materials, flat 1 cm, paths off piles/pads/arm+cover+coop colliders/fence, paths reach personal + both contested and not the centre, decals off piles/pads/paths/arm walls, vignettes outside fence/clear of hedge/< 0.8 m in the gap, no overlap with barn/silos/trees/each other). EditMode 1571/1571. Mobile cost vs S3a: batches 67 -> 75, SetPass 29 -> 35, tris 226.3k -> 269.6k (vignette kit props are 75k tris in total, ~43k in the fixed-corner view; paths+decals 1.8k), Camera.Render 0.52-0.59 -> 0.52-0.54 ms. Captures `Captures/env3d_after/C/S3b/` (overviews PC/Mobile, `match/` + contact sheets). Follow-ups: vignette tris (low-poly kit variants or fewer V1/V2 props) if the Pixel 9 pass shows it. |
| S3c D5 warm linear fog (Stage 3) | **superseded by F1** (URP fog dropped) | - | Not shipped; Game.unity RenderSettings unchanged (fog off). render-pipeline-artist measured in Play mode: URP 6000.3 uses per-pixel fog on Lit / ShaderGraph / Particles-Unlit / FenceFadeLit / ChickenGhostLit with fog distance = view depth - near plane; the match camera is ORTHO (pitch 30, size 5.6, distance 15, near -6), so fog distance depends only on screen row + object height (ground 12-32 for EVERY camera position). Surround and playfield share that band, so the brief's start 22-30 / end 60 would put 10-25 % fog on the top quarter of every frame (playfield included) while a centre-only grass check would still pass; start >= 32 does nothing on the match camera; overviews (perspective ~100 m / ortho 200 m) would render solid fog. Stripping is fine (`m_FogStripping` Automatic, all custom shaders include fog). **Options:** (1) recommended - baked haze on surround-only material copies (hedge ~10 %, trees ~15-20 %, barn ~25 % toward a warm haze ~(0.64,0.65,0.58)), playfield untouched, zero per-pixel cost, +1-3 SetPass; vignette props need their own material copies; (2) full-screen haze by distance from the fence (depth texture + full-screen pass; PC-only realistically); (3) ship spec values anyway (greys the far playfield - not recommended). Probe: scratchpad `env3d/s3c/probe.py`. |
| F1 S3c follow-up: tier-split surround haze (Maestro 2026-10-16) | done | `7ea86a4` + F1 commit | One definition `HazeSettings` (colour (0.319,0.367,0.263) in the GAMMA project = the tuned look; square distance max(|x|,|z|) so 0 everywhere inside the fence incl. corners; ramp 27 -> 60 m; max 0.6). **PC/console:** `CWHazeFeature` on PC_Renderer only - full-screen alpha-blended triangle at AfterRenderingSkybox (before transparents + D7 post), world pos from depth (ortho-safe), no colour copy / MSAA resolve; depth requested by the pass (SSAO prepass already fills it, +0 ms); pass ~0.03 ms GPU at 1575x886. **Mobile:** `SurroundHazeBaker` (Cluck Wars/Map/Bake Mobile Surround Haze) writes 37 copies in `Art/Materials/Hazed/` (base*(1-a) + emission haze*a = the PC lerp; 6 x 6 m bands; Surround_Grass per-texel ramp textures) + `SurroundHazeSet` on Map.unity MapSurroundings (132 renderers) + `SurroundHazeMap.asset`; `SurroundHazeSwap` (added by MatchCamera) swaps sharedMaterials by `RenderTierPolicy.MobileBakedHazeFor`, follows live tier changes; Mobile camera background = `HazedBackground`. **Re-run the haze baker after GroundDressingBaker** (test catches it). Measured: playfield grass centre PC -0.07 % / Mobile +0.03 % vs before; surround Mobile/PC luminance 1.02-1.03, sky 0.998; Mobile cost (fixed corner, swap on vs off) SetPass +1, CPU ~equal; tris -14 % with swap on (unexplained, likely static-batch stats). MSAA / D4 / C2 / D7 verified. Captures `Captures/env3d_after/C/F1/{before,pc_pass,mobile_bake_preview,final}/`. EditMode 1678/1678. |
| F2 SCT shipped-asset tolerance (Maestro 2026-10-16) | done | F2 commit | `SctTargets.ShippedAssetToleranceSeconds` = 0.5 s for `RealMap_ShippedClassAssets_SatisfyTheSctAxiom` only; `DefaultToleranceSeconds` 1.5 s stays the GDD §2.1 design band (+ pin test). Shipped: Speedy 30.02 s/4, Fatty 30.05/2, Warrior 34.98/3, all seats identical. Proof: `_baseCornerDistance` 25.65 -> 27 (temporary, reverted) = 31.01/30.94/36.15 -> red at ±0.5, green at ±1.5. mechanics-designer confirmed; reach 1.0 -> 0 caught by Speedy (+0.66 s) / Warrior (+0.59 s), not Fatty (+0.40 s); reach losses <~0.7 m still pass. Compendium unchanged (no tolerance stated). EditMode 1679/1679. |
| S4 P1 colour -> #3FE8E8 Splash Aqua (Stage 3) | done | see git log | `PlayerPalette.P1` `f59a3a` -> `3fe8e8` (L* 84, hue 180); comments in `AbilityPalette` (weakest CVD pair now P1/P2 and P2/P4 tritanopia 18.7, re-derived with the test maths), `FeedbackTuning`; `AbilityPaletteTests` P1 hue range 176-190; ART.md player table/history; compendium `PC[]` + legend swatch. No other runtime copies (everything reads `PlayerPalette.ForCorner`). Measured on one paused match-camera frame (ring on/off mask): rendered ring vs Speedy body dE00 44.3 (orange) -> **67.4** (aqua), contrast vs the shadowed grass under it 1.71 -> 2.18:1 (the brief's 48.9 / 1.63 were flat-hex estimates and not reproducible); P1 vs P2/P3/P4 dE00 32.3/77.8/35.4, vs food gold 41.7, vs background 26.2. EditMode 1505/1505. Captures `Captures/env3d_after/C/S4/` (match camera lineup desktop+phone, chevrons, HUD, post-match, lobby). **Follow-ups:** (1) `RivalIndicator.cs:236` colours the rival outer ring + screen-edge chevron by CLASS, so P1 colour never reaches them (by design?); (2) pre-existing: Fatty and Assassin feet rings sit at y -0.37 / -0.02, at or under the grass, so no player colour shows under those classes; (3) aqua on the cream result cards is 1.39:1 (name text carries it); (4) P1/P2 are now both cool (dE00 32) - check on the Pixel 9. |
| S5 Performance Mode fence (Stage 3) | done | see git log | Maestro: full 4 000-tri fence by default, the ~3 000-tri one ONLY while `PlayerPreferences.PerformanceModeEnabled` is on (default ON on mobile). **Mesh:** C1's protected-cap candidate `s3000` (2 999 tris; the +0.037 % see-through one: free parts decimated, every part that touches the post caps / rails kept) as `Assets/Generated/wall_segment_perf.fbx` (same import settings, `.meta` copied + Read/Write ON; same name/pivot/bounds/UV layout), plus `Art/Meshes/wall_segment_inner_perf.asset` derived with the B4 UV rule. The rule now lives in `Editor/FenceInnerMeshBuilder.cs` (`Build`, menu `Cluck Wars/Map/Rebuild Fence Inner Meshes`); verified it reproduces the shipped `wall_segment_inner.asset` exactly (0 UVs differ). **Swap:** `Visuals/FencePerformanceSwap` (added by `MatchCamera` next to `FenceFadeDriver`, `Update` polls the cached pref bool, so menus / in-match settings need no event) + `FencePerformanceMeshesSO` (`Data/FencePerformanceMeshes.asset`, bound in `ProjectInstaller` / `ProjectContext.prefab` slot `_fencePerformanceMeshes`, injected; unassigned = logged error, full fence stays). **Static batching:** the 132 panels ARE `BatchingStatic` and really batched in Play (`isPartOfStaticBatch`, their MeshFilter reports `Combined Mesh`), so reassigning `sharedMesh` cannot work and the panels cannot be found by mesh; the swap finds them by name (`Wall_*` / `InnerWall_*` root + `wall_segment` child) and, the first time the mode is on, builds one twin per panel (same parent/local transform/materials/shadow settings, perf mesh), `StaticBatchingUtility.Combine`s the twins, then only flips `enabled` (originals vs twins, either way instantly, both directions). Default mode builds nothing. Fade material shared, so `FenceFadeDriver` / D4 keep working (bounds within 1 cm). **Numbers:** C1 guardrail on today's map (4 corners x 4K, see-through inside the fence mask) 4 000 -> 3 000: 9 656 -> 13 272 px = +0.042 % of silhouette (x1.37; C1 measured +0.037 % / x1.27 outer only). Mobile cost (fixed corner): default 79 batches / 38 SetPass / 279.7k tris / Camera.Render 0.58-0.69 ms; perf 59 / 25 / 220.3k / 0.55 ms (the -20 batches / -13 SetPass beyond the -59k tris come from the twins being combined apart from the rest of the scene's statics: possible follow-up for the default fence too). Match-camera captures identical to the eye; only a free-camera close-up shows a few more slits. `Phase8ChunkS5Tests` (8), C1 tests unchanged. EditMode 1579/1579. Captures `Captures/env3d_after/C/S5/` (+ `guard/`). |
| S7 wrap-up (Stage 3) | done | see git log | Full re-capture `Captures/env3d_after/C/final/` (`capture_env3d.py`, Performance Mode forced OFF for the pass so the default 4 000-tri fence is shown, then restored), 85 before/now pairs vs `Captures/env3d_reaudit/` in `final/cmp/` (missing only `prop_Cube` / `prop_big_barn`: the sphere tray and the old barn no longer exist). **Mobile cost** (`measure_phase8_cost.py`, fixed corner, 3 invocations x 3 rounds, `Captures/env3d_cost/C_final{,_r2,_r3}.json`) vs re-audit baseline `B_final*`: batches 49-65 -> 63-77, SetPass 27-33 -> 25-36, tris 124-156k -> 210-271k, Camera.Render CPU mean 0.57-0.66 -> 0.61-0.83 ms. Tri growth = C1 fence restore (+2 358 x 108 panels), vignette kit props (~43k in view), base kit/coop in view, mound/halo; the tool still swings ~15 batches / ~60k tris between invocations. Performance Mode (S5) measured 59 batches / 25 SetPass / 220k at the same corner. Grass luminance unchanged by Stage 3 (no fog shipped; D8 158.5 both tiers stands; S1b glow left surrounding grass within 0.2). ART.md §5 updated (fence 4 000 + perf, bases, surround, mound, no fog). EditMode 1579/1579. |
| R1 foot rings vs grass, all four classes (post-S7 fix 1) | done (no runtime defect found; guardrail added) | see git log | **Reported:** Fatty and Assassin ring colour not visible, suspected under the grass. **Measured live (solo match, PC tier, ground = GeneratedGround collider y 0):** `IdentityRing` world Y Speedy 0.017 / Fatty 0.027 / Assassin 0.018 / Warrior 0.020, i.e. exactly 0.02 x class scale above the grass, `GroundAnchor` at y 0 for all four; `RivalRing` identical; capsule bottom 0.08 (skin) for all; nothing else at the feet is higher than 0.012 (DirtPaths). Match-camera-pose renders with the body hidden (scratchpad `fix/*_nobody.png`) show every ring fully on the grass, so the anchor / D6 ModelScale / capsule maths are correct and nothing was changed in `ChickenGround` / `ChickenController`. **What actually hides them:** the ring is the CharacterController radius +0.02 (Fatty 0.57 m, Assassin 0.38 m) while the belly overhangs it, so from the 30 deg match camera the Fatty ring shows as a sliver/arc, and the Assassin ring is P4 `#17785A` (L* 45) hairline on mid-green grass, mostly covered by the body and the dirt path. That is a ring size / contrast decision, not a Y bug - left for Maestro (options: radius = max(capsule, body footprint) for large classes, thicker stroke, or a dark under-ring). New `Phase8ChunkCRingTests` (4): real prefab + real registry stats per class, applies the class scale then `ChickenGround.Refresh` like `Spawned`, measures the grass independently (capsule bottom - skin), asserts every ground overlay is 0.01-0.08 above it and both rings are exactly 0.02 x scale; proven to fail when `LocalGroundY` stops dividing the skin by the scale (Fatty ring -0.001 m = under the grass). EditMode 1583/1583. |
| R2 capture spots clear of the pile ovals (post-S7 fix 2, tooling) | done | see git log | `tools/ui_capture/capture_env3d.py`: the `mc_center_*` shots teleported the local chicken to (0, 0), inside the centre pile's D9 collision oval, burying it in the mound (impossible in play). New `E3.MoveBeside(x, z)` stands the chicken just outside the nearest pile's oval (`FoodPile.SurfaceApproachPoint`, standoff 1.3 m = largest capsule radius 0.54 + 0.5 clearance + margin) on the side facing the live match camera (flattened camera forward, because the camera yaw depends on the seat/match: 315 and 45 seen), so the chicken sits between camera and pile and the pile stays centred. Used for the centre shots (PC + Mobile) and for every `mc_P*` pile spot (was a fixed +1.6, -1.6 offset). `Move` now routes through a shared `Teleport` that REFUSES any spot closer than 0.5 m to any pile surface (`ERROR ... inside a pile oval`, raised by `cs()`), so no capture can bury the chicken again; negative control: Move(0, 0) is refused with surface distance 0.00. All 9 pile spots accepted; base spots (0.85 x base position, ~26 m out) and the (21, 21) corner shot pass the same guard. Re-captured centre shots `Captures/env3d_after/C/fixcheck/mc_center_{desktop,phone,tablet}.png`. No game code changed. EditMode 1583/1583. |
| R3 foot rings follow the body (Maestro option a) | done | see git log | Visual only (hitbox, CharacterController, stats, D6 ModelScale untouched). New `Visuals/GroundRingStyle.cs` (radius / stroke / cream-edge constants + cached per-radius annulus sprites) and `Visuals/ChickenFootprint.cs` (body lateral half-width from the model's mesh BIND-POSE bounds x model scale, root-local; lateral X only because Z includes beak/tail/crest, Assassin Z 1.29). `ChickenController.AttachClassModel` calls `ChickenFootprint.Apply` after the D6 scale; `ChickenWorldBars.SetBodyFootprint` / `RivalIndicator.SetBodyFootprint` resize the rings. Identity ring outer radius = max(0.42, halfWidth + 0.16), stroke 0.15 (was ~0.13 soft), cream (`UiGfx.TextPrimary`) outer edge 0.035 at alpha 0.85 as an `IdentityRingEdge` child under the colour stroke; rival ring = max(0.98, identity + 0.30), stroke `FeedbackTuning.RivalRingWidth` 0.055 -> 0.085, edge 0.022 at 0.55 (still lighter than the identity ring). **World diameters before -> after (m):** Warrior 0.84 -> 1.48, Speedy 0.71 -> 1.23, Fatty 1.13 -> 2.18, Assassin 0.76 -> 1.29 (rival: 1.96 -> 2.08, 1.67 -> 1.74, 2.65 -> 2.99, 1.76 -> 1.83). **Measured (match camera, phone 2400x1080, P4 forced on all four, rival rings hidden, animation frozen, ring on/off pair):** visible ring pixels PC Warrior 778 -> 2926, Speedy 542 -> 2405, Fatty 1221 -> 5766, Assassin 846 -> 1769 (Mobile 795/577/1242/829 -> 3046/2556/5844/1903); P4 stroke vs sunlit grass WCAG ~2.0-2.2 after, plus a cream rim ~1.35-1.4 vs grass and ~2.8 vs the stroke; the before stroke figure (2.6-3.3) is NOT comparable (its darkest pixels are body shadow / feather). **Capture-tool bug found:** the lineup used one chicken's root Y for all four, sinking Fatty/Assassin ~0.4 m / 0.02 m into the ground, so the earlier Fatty/Assassin rings were under the grass in captures only (not in play); `capture_c_rings.py` rests each capsule on the ground. `Phase8ChunkCRingTests` +5: per class both rings clear the body (independent mesh-bound measurement) and the capsule, edge child exists / outside / cream / under the stroke, rival outside identity; negative control (radius forced to the old floor) fails all 4 classes. EditMode 1684/1684. Captures `Captures/env3d_after/C/rings/{before,after}/{pc,mobile}/` (grass / dirt path / base straw + P4 with/without pairs, `stats.json`); before/after scenes differ in seat and camera yaw. **Open:** none; no prefab wiring needed (`_ringRadius` 0.42 stays the floor). |

## 🔎 PHASE 8 RE-AUDIT (2026-10-15): six-lens re-grade after chunks A+B - overall C- -> C+

Same six lenses, fresh full capture `Captures/env3d_reaudit/` (before/now pairs in `cmp/`), decision page https://claude.ai/artifact/8j5NN2zzB1rWAecqMoJbjm (v2). Grades: art direction D+ -> C, readability C- -> C+, 3D models C -> C+, level design C -> B-, render pipeline C -> B-, materials C- -> C+. Of the 26 original findings: 17 fixed, 1 regressed, 8 wait on decisions.
- **REGRESSION (B2):** the 1 642-tri `wall_segment.fbx` shows hollow post caps / see-through slits at MATCH distance (B2's own same-camera `Captures/env3d_after/B/B2_cmp/cmp_wall_W0.png`, today's `mc_B1`, `mc_spawn`). It was signed off from an overview. Restore the 4 000-tri mesh, then redo the decimation with the posts/caps protected (~1 800 tris).
- **GAMEPLAY BUG (pre-existing):** Invisibility / Smoke Roost / the stunned ghost never fade the chicken. The `Chicken_*.mat` are Opaque and `ChickenVisuals` writes alpha via MPB, which opaque URP Lit ignores (only the nameplates/rings hide). Fix: a dithered opaque-queue ghost material swapped in while opacity < 0.99.
- **Proposed batch C (no decision):** piles and bases use the URP package default `Lit.mat` (glossy; the A2 test checks .mat files, not renderers); placeholder mound/nest ~79k tris + every-frame MPB writes; the ground and zone discs cast shadows; Mobile soft shadows Low / PC Medium; unused Mobile RP features; "You" label sorting under rival nameplates; empty pile = brown cone; scarecrows in the rim openings; walk-through crates look like cover; per-quadrant prop kits; props through arm walls; mesh holes in barrel/silo/bush; doubled posts at arm joints; surround/barn materials not matte; fence-fade stipple band; 16-gon discs. The capture inventory labels the Mobile pass "PC" (the settings were right; label only).
- **New decisions:** D8 ground colour/exposure (grass renders 121/220/80, the loudest surface; crates ~ P1 orange), D9 pile fairness (pile BoxCollider 0.7-1.5 m larger than the visible oval at the diagonals; per-pile jitter +-0.4 m `MapGenerator.cs:932` is not 4-fold; contested ovals not rotated) -> mechanics-designer. D5 recommendation changed to (b) fog + colour first.

## ✅ PHASE 8 chunk B COMPLETE (2026-10-15): mesh/texture cleanup (brief items B1-B6) - EditMode 1364/1364

| Item | Status | Commit | Notes |
|---|---|---|---|
| B1 black ground plates | done | `17e4107` + re-hug | Plates stripped from barrel, hay_bale, feed_silo, bush_round, food_pile_small (`Assets/Generated/*.fbx`, same object/mesh/material/UV names so fileIDs survive; .meta untouched). No plate on wheelbarrow, milk_churn, feed_sack, nest_basket, crate, scarecrow, trough, oak_tree, chicken_coop, big_barn, wall_segment, food_pile_medium/large (the wheelbarrow capture's slab belongs to the neighbouring hay bale). hay_bale lowered 0.067 m so its feet touch y=0 (it stood on a 6.7 cm slab). Follow-up: `Prop_feed_silo.prefab` BoxCollider (2.75 x 2.0 x 3.0) was sized to the plate (silo itself ~1.1 m); not changed (colliders out of scope; silos are outside the arena since A5). Renders + scripts: scratchpad `env3d/B1/`. Unity check: all 5 prefabs resolve mesh + material, bounds = the Blender numbers, no import warnings. The smaller footprints left 23 walk-through InnerProps (hay bales / barrels) 0.66-0.79 m off their arm line (A5 had placed them flush against the plate-inflated footprint): slid back along the arm normal to near edge 0.38 m (Map.unity, nothing else moved; `Phase8ChunkA5Tests` green). |
| B2 fence decimation | done | see git log | `Assets/Generated/wall_segment.fbx` 4 000 -> 1 642 tris (the "VISD" decimation; same names/pivot/bounds (-0.353..0.352, -1.001..0.994, -0.022..1.463)). The 900-tri version opened visible cracks at post caps and plank seams in Unity close-ups (`Captures/env3d_after/B/B2_cmp/cmp_*.png`: orig / 1642 / 900), the 1 642 one reads like the original at match distance (`B2_visd/ov_threequarter_*.png`). 108 instances (52 outer `Wall_*` + 56 `InnerWall_*`, not 84). No short-panel variant: arm panels are stretched x1.06 only. A4 coverage + full EditMode 1356/1356. |
| B3 tree LODs + far shadows | done | see git log | `Prop_oak_tree.prefab`: LODGroup, LOD0 = the mesh (to 0.10 screen height), LOD1 = new `Billboard` child (cross of two alpha-clipped quads, `Art/Meshes/oak_tree_billboard_cross.asset`, materials `Prop_oak_tree_Billboard_y45/_y135.mat` from the existing `Art/Billboards/oak_tree_y45/135.png`, matte, base colour 0.8, normals up, no shadow), culled below 0.012. The ORTHO match camera never selects LOD1 (ortho LOD is distance-independent: the smallest tree is ~0.4 of the view, guarded by test), so LOD1 only shows in perspective views (overviews, `Captures/env3d_after/B/B3/wide_ab.png`, `mid_ab.png`). Shadows: found by rendering the match camera (ortho 5.6, 4 corner yaws) along the fence with each surround object's shadow toggled; only Tree_6/10/12/17/29 changed > 50 px of 320x180, so shadow casting is OFF on the barn, Barn_Silo, Silo_A/B and the other 25 trees (Map.unity, renderer flags only; 510 -> 540 objects = the 30 prefab billboards). At the cost-tool corner that is ~15k tris / ~10 draws fewer in the Mobile shadow pass (6 trees x 1 800 + barn + 3 silos x 1 311 within the 30 m shadow range). `Phase8ChunkB3Tests` (2); billboard materials added to the A2 matte list. EditMode 1362/1362. Cost tool note: `measure_phase8_cost.py` swings 44-66 batches / 124-192k tris between invocations on the SAME tree (camera yaw lerp + spawn timing), so per-item deltas below that noise were computed, not measured. |
| B4 fence texture streaks + inner-wall texel density | done | `4b1ece8` + see git log | `Assets/Generated/PropTextures/wall_segment_albedo.png` (same 1024 size, .meta/Android 512 override untouched): inside the UV islands, dark smear marks on light wood softened toward the local 17 px median (3.7k px), near-black baked faces lifted to a dark-wood floor (target (74,51,51), full below lum 62 -> 0 at 62) so the black triangles on the posts read as dark wood; then dilated (B5). Island mask = union of the original 4 000-tri mesh, the B2 900-tri mesh and the 1 642-tri fallback, so any of them samples clean texels. Blender before/after: scratchpad `env3d/B4/cmp.png`. Inner walls: the 56 `InnerWall_*` panels are the fence panel with its mesh child at X (thickness) scale 0.35, which squashed the texture 0.35x on every face spanning the thickness (post/rail tops, ends). New `Assets/_Game/Art/Meshes/wall_segment_inner.asset` = the same vertices/triangles, with the 81 UV islands that are >= 90 % thickness-spanning faces compressed by 0.35 along the island's UV image of the X axis (least-squares 3D->UV fit per island) - UV scale, object scale untouched. Assigned to every InnerWall_* (Map.unity); `MapPropsRescaler.ClonePost` now copies the template's mesh onto new prefab instances so a re-lay keeps it. ~2 % of the inner mesh's texels now sample the dilated margin next to their island (nearest-island colour). The remaining difference (arm walls are a 1x panel, the outer fence 2x) is the panel size itself, not a texture fault (D4). Captures `Captures/env3d_after/B/B4/cmp_*.png`. `Phase8ChunkB4Tests` (2); A5 hug test now skips every `wall_segment*` mesh. EditMode 1364/1364. |
| B5 atlas dilation | done (Blender/PIL-verified) | see git log | barrel, hay_bale, feed_silo, bush_round, food_pile_small, wall_segment albedo: every texel outside the (1 px eroded) UV islands filled with the nearest island texel (full-distance EDT fill, so every mip level is clean; >= 8 px margin trivially). Sizes / import settings unchanged. Scripts: scratchpad `env3d/B5/` (`uvdump.py`, `mask.py`, `dilate.py`, `clean_fence.py`). |

**Mobile-tier cost, chunk A final -> chunk B final** (`measure_phase8_cost.py`, fixed corner -21.6, 21.8; `Captures/env3d_cost/after_all*.json` -> `B_final*.json`, 3 invocations x 3 rounds): batches 60-65 -> 49-65, SetPass 28-31 -> 27-33, tris 228-264k -> 124-156k, Camera.Render CPU mean 0.78-2.17 -> 0.57-0.66 ms. The tool swings ~20 batches / ~60k tris between invocations on an identical tree (same-invocation rounds agree exactly), so only the tri drop is clearly outside the noise. Computed: fence -2 358 tris x 108 panels; ~15k tris / ~10 draws fewer in the Mobile shadow pass at that corner (B3). GPU time still needs the Pixel 9.
**Captures:** `Captures/env3d_after/B/final/` (full pass) with chunk-A-vs-B side by sides `AB_*.png`; per item `B/B2`, `B/B2_cmp` (orig / 1642 / 900 fence), `B/B3` (LOD + barn shadow A/B), `B/B4` (inner walls before/after).
**Follow-ups:** the 1 642-tri fence still shows a few hairline cracks (green slivers) at post caps up close - a cleaner manual retopo would remove them; `Prop_feed_silo.prefab` BoxCollider (2.75 x 2.0 x 3.0 m) is still sized to the stripped plate (silos sit outside the arena, so no gameplay effect); `measure_phase8_cost.py` needs a deterministic camera (yaw lerp / spawn timing) before small deltas can be measured; chicken models still float ~0.08 m (report-only, untouched).

## ✅ PHASE 8 chunk A COMPLETE (2026-10-14): 3D environment fixes from the six-lens env audit (no design decisions) - EditMode 1356/1356

Brief items A1-A11 (one sun, matte ground/props, ground overlays on the ground, honest arm walls, open lanes, shadows, AA + pipeline waste, ambient + background, cover cubes, fence fade, hygiene). Audit evidence `Captures/env3d/` (`tools/ui_capture/capture_env3d.py`); per-item re-captures `Captures/env3d_after/<item>/`; Mobile-tier frame cost `tools/ui_capture/measure_phase8_cost.py <tag>` -> `Captures/env3d_cost/<tag>.json` (fixed corner -21.6, 21.8, 3 rounds).

**Baseline (before, Mobile tier):** batches 52, SetPass 21, tris ~128.9k, Camera.Render CPU mean 0.58-0.78 ms. EditMode 1265/1265.

| Item | Status | Commit | Notes |
|---|---|---|---|
| A1 one sun | done | `15d51ae` | Map.unity's own Directional Light removed (Map.unity is BINARY-serialized despite the baker comment; verified by object-by-object compare); `MapSceneBaker.CreateMapSceneByCloningGameScene` strips all roots; guardrail `Phase8ChunkA1Tests` (Game+Map loaded = exactly one enabled directional light, in Game). Game sun left at 1.0 (not too dark). Overview centre luminance 222 -> 178 (RGB (201,249,139) -> (126,220,93)). EditMode 1266/1266. |
| A8 ambient + background | done | `09a4936` | Game.unity RenderSettings (the active scene in a match; no script writes ambient): Skybox -> Trilight sky (0.55,0.60,0.68) / equator (0.42,0.40,0.33) / ground (0.20,0.17,0.12); MatchCamera `_backgroundColor` (0.10,0.12,0.16) -> (0.45,0.58,0.66) in Game.unity, AbilityLab.unity and the `MatchCamera.cs:58` default. Same on both tiers (ambient is per scene). Ground centre luminance 191 -> 194 (slightly warmer). `Phase8ChunkA8Tests` (3). EditMode 1269/1269. |
| A6 shadows that show | done | `275591c` | `MatchCamera._distance` 30 -> 15 (code default, Game.unity, AbilityLab.unity; ortho framing pixel-identical); new serialized `_nearClipPlane` -6 (legal for ortho; at 15 m the default 0.3 sliced the 6.2 m surround trees at the bottom edge at 13/225 sampled positions). Mobile_RPAsset shadowDistance 26 -> 30, border 0.2 -> 0.1 (already 1 cascade); PC_RPAsset 50 -> 35, cascades 4 -> 2, split 0.55, border 0.1. Billboards (nameplate, status badges, world bars, floating text) now face along the ortho camera forward (`Visuals/BillboardFacing.cs`) - the shorter distance doubled the old look-at-position tilt. Mobile contact shadows now visible (`Captures/env3d_after/A6/ab/`). Mobile cost: batches 52 -> 65, SetPass 21 -> 33, tris 128.9k -> 248.5k, Camera.Render CPU 0.58-0.78 -> 0.76-0.94 ms (the shadow-caster pass never ran on Mobile before; follow-up: shadow casting off on far surround trees / barn). `Phase8ChunkA6Tests`. EditMode 1274/1274. Fragile test noted: `Phase6Chunk7dTests.EventBanner_...` fails after a Play session leaves static `EventBannerFeed.Visible = true`. |
| A7 AA + pipeline waste | done (post-processing held for Maestro) | `6099c46` | MSAA PC 4x / Mobile 2x (RP assets + QualitySettings levels); PC_RPAsset depth + opaque textures off (nothing samples them; PC_Renderer SSAO makes its own depth-normals); Mobile HDR off; `SampleSceneProfile` -> `Assets/Settings/CW_MatchProfile.asset` (same GUID); PC quality level vSyncCount 1 (Mobile stays 0 so the cap applies); Android `Application.targetFrameRate = 30` at boot via `Services/FrameRatePolicy.cs` (`FrameRatePolicy.TargetFor` + `FrameRateInitializer`, bound non-lazy in `ProjectInstaller`). **Post-processing NOT turned on:** with the profile as authored (Neutral TM + bloom 0.25/thr 1 + vignette 0.2) the Neutral tonemapper alone darkens the grass ~12% (lum 195 -> 170), the food ~16% and drops saturation ~13% - a bigger look change than the brief allows. Plumbing is in: `Visuals/RenderTierPolicy.PcPostProcessingEnabled` (false) drives `MatchCamera.ApplyRenderTier` (Mobile never gets post). Evidence `Captures/env3d_after/A7/post_preview/compare_center_4way.png`; AA A/B `Captures/env3d_after/A7/aa_ab/`. Mobile cost: batches 65 -> 68, SetPass 33 -> 34, tris 248k (same), Camera.Render CPU 0.63-0.88 ms (noise). `Phase8ChunkA7Tests`. EditMode 1286/1286. |
| A2 matte ground + props | done | `c23caf7` | 20 URP Lit materials (GrassFloor, BaseZone, PileZone, TerrainObstacle(_Standard), every Prop_*.mat except the two Fence Fade Lit ones: chicken_coop, wall_segment -> A10): smoothness <= 0.08, specular highlights + environment reflections off (float + keyword), GPU instancing on; colours/textures untouched. `PlayerBase.ApplyOwnerTint` now MPB-only (`PlayerBase.ApplyTint`, shared `Lit`; 0 `Lit (Instance)` in play). Ground centre-40% mean G 222.9 -> 216.0 (ov_topdown), 215.6 -> 212.0 (three-quarter); grass-only mask ~221 (the texture colour itself; lowering it is a colour/lighting call). Mobile cost: batches 68 -> 64, SetPass 34 -> 32, tris 248k -> 241k. `Phase8ChunkA2Tests` (43). EditMode 1329/1329. |
| A3 ground overlays on the ground | done | `6352e69` | New `Visuals/ChickenGround.cs`: grass Y from the chicken's own CharacterController (capsule bottom minus the 0.08 world skin width, prefab fallback, never the root) exposed as a `GroundAnchor` child; re-seated after the class scale in `ChickenController.Spawned`. Re-parented to it: IdentityRing (`ChickenWorldBars`), RivalRing (`RivalIndicator`), Slow/Root blobs + shackle + slow streaks (`ChickenStateOverlays`), wind-up glow (`ControlStateVFX`), target bracket + no-effect glyph (`TargetHighlight`). Live: ring y 0.017-0.027 over grass y 0 (was ~0.78). Known: the chicken MODEL is still seated at the capsule bottom so feet hover ~0.08 m (not changed). `Phase8ChunkA3Tests` (5). EditMode 1334/1334. Captures `Captures/env3d_after/A3/`. |
| A4 arms honest | done | `4b88825` | New menu `Cluck Wars/Map/Re-lay Arm Walls From Colliders` (`Editor/MapPropsRescaler.cs`, also run at the end of `RescaleProps`): rebuilds every `InnerWall_{arm}_*` run from its baked `Terrain_Standard_{arm}` collider (centre line, end to end, prefab-linked panels, only the along-wall scale changes). Each arm now 7 panels x1.0568 (was 4 at 2.55 m pitch with 0.65 m gaps and 3.6-4.5 m of invisible wall at the hub end). Map.unity re-saved (BINARY; baker comments corrected); object-by-object inventory: only InnerWall_* changed/added, colliders / piles / bases / fence / NavMesh hash identical. PinwheelLayout untouched. `Phase8ChunkA4Tests` (coverage = collider +-0.1 m, gaps <= 0.05 m). EditMode 1336/1336. Captures `Captures/env3d_after/A4/`. |
| A5 open lanes | done | `97602d8` | Map.unity (binary; inventory compare: only dressing changed, 476 -> 474 objects; GeneratedMapGeometry, fence, walls, bases, NavMesh untouched). Silo_A/B -> MapSurroundings by the barn (-31.5,32.2) / (-36.5,27.3), colliders removed (they were never in the NavMesh, so bots planned through openings the silos physically blocked). Odd-arm `InnerProp_*_a` slid inside the fence along their arm. Scarecrows 4-fold at (-6.12,23.80) and its 90-degree rotations (the brief's (-3.4,22.8) is only ~1.5 m from the pile edge; this is the nearest point >= 4 m from every pile edge incl. jitter), new `Dress_scarecrow_16`, all colliders removed. Troughs removed (any 4-fold set sat in hub lanes). All collider-free clutter inside the fence now hugs an arm: flush to the wall face (near edge 0.38 m from the line, 3 cm gap; a centre within 0.6 m is impossible since the wall face is 0.35 m off the line and props are 0.9-1.2 m wide); the 13 fence-dressing props moved from open fence lanes onto arm sides (none deleted). `Phase8ChunkA5Tests` (4: no dressing collider within 4 m of an arm tip, silos |coord| >= 28, scarecrows 4-fold / collider-free / >= 4 m from piles, clutter hugs arms). Mobile cost: batches 66, SetPass 28, tris ~254.5k. EditMode 1340/1340. Captures `Captures/env3d_after/A5/`. Note: overview captures show rival nameplates rotated because billboards face the MATCH camera forward (A6); the gameplay view is correct. |
| A9 cover cubes | done | `dba11bf` | New `Editor/CoverBoxDresser.cs` (`DressCovers`, menu `Cluck Wars/Map/Dress Cover Boxes (in place)`, also called by `MapSceneBaker.BakeMapScene`): each `Terrain_Cover_*` keeps its BoxCollider / tag / transform, its cube MeshRenderer is disabled and a collider-free, shadow-casting `CoverVisual` child holds a `Prop_crate` grid sized to the box (1x2x2 = 4 crates; hay bale rejected: its black plate is ~3x its footprint). Applied in place (a re-bake re-rolls the scatter seed and would move the covers). Inventory: only the 4 renderer flags + 36 added objects; NavMesh hash identical. `Phase8ChunkA9Tests` (2). Mobile cost: batches 69, SetPass 34, tris ~275k (+20.6k; 2 500 tris per crate; fallback 1 crate per layer). EditMode 1342/1342. Captures `Captures/env3d_after/A9/` (+ `gameplay/`). |
| A10 fence fade | done | `372e13f` | `FenceFadeRules.MaxFade` 0.85 -> 0.92 (4x4 dither: 15/16 pixels cleared at the hole centre, 6.25 % fence left; 0.90 would leave 12.5 %); thin cream rim (`RimWidth` 0.02 screen heights centred just inside `OuterRadius`, blend 0.45 toward #FEF5E0, ForwardLit only) via new globals `_CW_FenceRimParams` / `_CW_FenceRimColor`. Clip + rim compiled only under `_CW_FENCE_FADE` (`#pragma multi_compile_fragment _ _CW_FENCE_FADE` in ForwardLit, GBuffer, DepthOnly, DepthNormals of `FenceFadeLit.shader`; `CWFenceFade.hlsl` stubs otherwise). Deviation from the brief's "local" keyword: it is a GLOBAL keyword, because the driver feeds globals and keywords cannot ride in an MPB; `FenceFadeDriver.SyncKeyword` sets it only when the strength crosses 0 (`FenceFadeRules.KeywordToggle`), and clears it in OnDisable. Prop_wall_segment / Prop_chicken_coop matte like A2 (smoothness 0.08, specular + env reflections off, instancing on). No shader errors. `Phase8ChunkA10Tests` (14). EditMode 1356/1356. Captures `Captures/env3d_after/A10/fence_fade__*.png` (PC; hole + rim) and `A10/env/` (both tiers, keyword off, no pink). Not verified: the fade variant on a real GLES3/Vulkan device. |
| A11 hygiene | done | `81c78c4` | The 26 `Assets/Generated/*.glb` (22 `*_comfyui.glb` + 4 pre-rig `*_chicken.glb`, 42 MB) moved with their `.meta` to `art-src/Generated/` (outside the import path; `art-src/README.md`). Guid search over Assets + ProjectSettings (scenes, prefabs, assets, materials, controllers, anims, metas) and a name search over code/tools/docs: 0 references each. EditMode 1356/1356 after the reimport. |

**Mobile-tier cost, start -> end** (`Captures/env3d_cost/before.json` -> `after_all.json` / `after_all_r2.json`, fixed corner, 3 rounds each): batches 52 -> 60-65, SetPass 21 -> 28-31, tris ~128k -> 228-264k, Camera.Render CPU mean 0.58-0.78 -> 0.78-2.17 ms (Editor CPU, noisy; the two final runs disagree by 2x). Almost all of the increase is the main-light shadow-caster pass that never ran on the Mobile tier before A6 (camera was beyond the shadow distance), plus the crate stacks (A9, 2 500 tris per crate). Cheapest follow-ups if the Pixel 9 misses 30 fps: shadow casting off on the surround trees / barn, one crate per cover layer. GPU time not measurable in the Editor: measure on the Pixel 9.
**Captures:** before `Captures/env3d/`, after (full pass) `Captures/env3d_after/final/`, per item `Captures/env3d_after/<item>/`.
**Waiting on Maestro:** PC post-processing look (A7, `Captures/env3d_after/A7/post_preview/`); the six design decisions (food pile meshes, base floor/tint/nest, fence height / home-corner visibility / GET READY framing, Speedy scale, black prop plates, toon/outline, surround art, fence decimation + tree LODs) remain out of scope.
**Known / follow-ups:** chicken models are seated on the capsule bottom so feet hover ~0.08 m (A3 left it); rival nameplates look rotated in non-match-camera overview captures only (billboards face the match camera forward); `Phase6Chunk7dTests.EventBanner_...` fails right after a Play session (static `EventBannerFeed.Visible` leak); Map.unity is binary-serialized (verify by inventory dump, not git diff); the bridge's `scene-open` tool fails on Bootstrap after Play mode (use script-execute `EditorSceneManager.OpenScene`).

## ✅ PHASE 7 COMPLETE (2026-10-13, pending the hardware session): round-4 findings (21) + Maestro decisions 1-8 - EditMode 1265/1265

**Commits on `develop`:** `ff19e0a` art prep (Spine Coat hedgehog, Fx_Dust) · `775e32d` chunk D steal-proof, Egg Shell "Full shell", Turtle Mode "Shell walk" · `7cb18c6` security follow-up (steal refund must match a pending credit; execute transfer validates its caller) · `cfe32ef` chunk A input bugs · `a407f9c` chunk B readability + honest preview · `2f84707` chunk C1 nameplates / tie / countdown / hint / Defense / Auto-Peck · `4ea37e1` chunk C2 copy + UI leftovers · `c6ae4cc` chunk E1 out-of-bounds dressing · `7131bd5` chunk E2 calmer grass · `6f3aa2c` chunk F1 hint vs cancel strip, countdown slam, fair frame-time comparison · F2 docs (GDD, FEEDBACK, ART, compendium site, STATE; this commit).

**What a player gets now.**
- **Safer food.** Egg Shell (2 s, cd 8) is a "Full shell": you cannot move, but nobody can push, stop or steal from you. Turtle Mode (3 s, cd 10, half speed) is a "Shell walk": still stunnable and pushable, but nobody can steal. Steal-proof is its own effect kind; a refused steal shows a grey SAFE; Snatch still shoves, Death Mark still removes but takes no load. Bots raise a shell vs a stealer within 5.4 m when carrying 5+.
- **Readable holds.** A held move is a bold cream-filled shape with an ink outline on the grass; the cancel zone shows once a hold is past the tap threshold and goes bright when armed (36 / 44 dp); the shape, the dashed / solid state and the in-range pip all use the direction the release will use; a fizzle no longer spins the bird; bigger pip (40 px), fizzle puff (90 px), slider thumb (72 px) with a % readout.
- **Fair endings.** A dead heat at the top reads "TIED AT THE TOP!" and crowns every tied-1st bird; a KO-decided tie keeps "{name} WINS!" + won on KOs.
- **Clearer UI.** Rival nameplates are ink pills with a colour dot; the GET READY digit sits in the top third and never covers YOU; Defense icons clear 3:1; one kid word, STUCK!, for root / pin; Root Egg is now Sticky Egg; every ability line is second person and Spine Coat's text matches what it does; themed Settings scrollbar, rounded focus ring only on pad / keys.
- **Better controls.** Android Back no longer flips the HUD to the desktop layout; the mouse aim drops after 1.5 s idle once WASD is used; pad B backs out of menus / the Leave sheet / the podium (Start = pause); HUD seconds use the invariant culture; Auto-Peck defaults ON on touch devices.
- **Calmer arena.** Darker, muted out-of-bounds ground with a low hedge bank around the fence; calmer, lower-frequency playable grass.

**Round-4 finding -> chunk / commit.**

| # | Finding | Chunk | Commit |
|---|---|---|---|
| 1 | States invisible on grass | B (re-validated by E2) | `a407f9c`, `7131bd5` |
| 2 | Cancel zone | B | `a407f9c` |
| 3 | Honest preview | B | `a407f9c` |
| 4 | Rival nameplates | C1 | `2f84707` |
| 5 | Android Back -> desktop layout | A | `cfe32ef` |
| 6 | Mouse-aim latch | A | `cfe32ef` |
| 7 | Tie + tablet chip cut-off | C1 | `2f84707` |
| 8 | Countdown covers YOU | C1 (+ F1 slam 1.4x) | `2f84707`, `6f3aa2c` |
| 9 | Pad B | A | `cfe32ef` |
| 10 | Fizzle puff | B | `a407f9c` |
| 11 | Hold hint copy + placement | C1 (+ F1 touch hint clear of cancel strip) | `2f84707`, `6f3aa2c` |
| 12 | Locale decimals | A | `cfe32ef` |
| 13 | Defense icon contrast | C1 | `2f84707` |
| 14 | Spine Coat | C2 (icon: art prep) | `4ea37e1`, `ff19e0a` |
| 15 | Input seams | A | `cfe32ef` |
| 16 | Auto-Peck default | C1 | `2f84707` |
| 17 | Arena framing | E1 + E2 (+ F1 fair measurement) | `c6ae4cc`, `7131bd5`, `6f3aa2c` |
| 18 | Ability text voice / STUCK / Sticky Egg / pops in UiText | C2 | `4ea37e1` |
| 19 | Leftovers (LEAVE MATCH?, focus ring, scrollbar, invite card, PLAY AGAIN) | C2 | `4ea37e1` |
| 20 | Small targets | B | `a407f9c` |
| 21 | Hardware + fresh builds | F: fresh Windows + Android build via Cluck Wars/Build/All on 2026-10-13: Windows OK, Android OK (`Builds/Android/CluckWars-1.0.apk`, 96.8 MB); Pixel 9 + pad session is run by the main session next | - |
| decision 6 | Egg Shell / Turtle steal-proof | D (+ security hardening) | `775e32d`, `7cb18c6` |

**Deviations / not done.**
- Chunk B: the cream held-shape fill (25%) is faint on the bright grass; the ink under-stroke carries the contrast (the fill is a bonus). Revisit in the Pixel 9 session.
- Auto-Peck default follows `Application.isMobilePlatform`: Windows touchscreen laptops default it OFF (a saved choice still wins).
- A 4-way tie at the top shows only three birds on the podium (the standings board lists all four).
- The STUCK! pop was not captured live (static copy checked only).
- The spawn camera pull-in and a bush ring around the arena were not done (see Chunk E part 1: view change / 2 500 tris per bush). GPU frame time is unmeasured; CPU `Camera.Render` showed no regression within noise.
- Decision 5 (cross-kind combos) deliberately left unchanged.
- GameManager's corner-order tie-break still names a stored winner (stats only).
- Finding 21: fresh Build All passed (Windows OK, Android OK). The build toggles `m_PrefilterReflectionProbeRotation` in `Assets/Settings/Mobile_RPAsset.asset` (readable YAML, URP build-time prefilter, not corruption); reverted, not committed. Pixel 9 + pad session still to do.

**Watch list for the hardware / playtest session.**
- Combos (no caps): Fatty Egg Shell + Turtle back to back (steal-proof about 5 of every 10 s); Turtle + Roll & Push + Spine Coat (0.5 x 2.0 = 1.0 speed, steal-proof, robbing on proximity); Immovable + Turtle; Egg Shell inside your own base; plus the older chunk-3 list below.
- Two-peer checks: the steal refund (a refused optimistic drain returns exactly the food, never twice, `PendingStealLedger`), and a genuine Death Mark execute actually filling the assassin's bounty bag (the assassin lookup was repaired in `7cb18c6`).
- Known open: `RPC_TransferAllToBountyBag` still writes the assassin's `BountyBag` from the victim's authority (cross-authority write; only right when both share an authority, e.g. bots on the master).
- Pixel 9: GPU frame time with the hedge + calmer grass (30 fps target), real touch drag on the cancel zone and slider header, the hold hint placement, the focus ring after a real touch / pad press, a real Android Back press, a real pad B, a parked mouse.
- Docs: compendium (`docs/site/index.html`) updated in F2 from the shipped `.asset` / `UiText.csv` values; it needs a republish to the Artifact URL.

Per-chunk detail below.

### Chunk A - input bugs (round-4 findings 5, 6, 9, 12, 15) - EditMode 1185/1185
- **5 Android Back vs HUD layout:** `DesktopInputRules.KeyDownIsActivity` (`Input/AimRules.cs`, end of file); `KeyboardInputProvider.Poll` uses it, so a lone Escape on a mobile platform no longer stamps keyboard activity.
- **6 Mouse-aim latch:** `DesktopInputRules.MouseAimActive` (1.5 s idle, then off only if a WASD key was used since the cursor last moved); `KeyboardInputProvider` tracks `_lastMouseMoveTime` / `_lastMoveKeyTime` instead of the one-way `_mouseAimArmed`.
- **9 Pad B:** `GamepadInputProvider.GetBackPressed` = Start OR B; new `IInputProvider.GetPausePressed` (default = back; pad = Start only; composite ORs). `MatchOverlaysController.RefreshBack` passes it as `MatchBackRules.Resolve(..., opensSheet)`: B never OPENS the Leave sheet mid-match (it stays the hold cancel), but closes the sheet, leaves the waiting room / podium and backs out of menus (MenuUiController already polls `GetBackPressed`). Start = Leave sheet.
- **12 Locale:** `HudFeedbackStyle.Seconds(tenths)` (invariant) used by `TouchControlsController` status rows and `ChickenStatusBadges`; `HitFeedback.SpawnControlText` invariant. Slow chips are icon only (no x-multiplier): joystick label cleared, status row empty, badge = glyph. Developer-only logs / DebugHud / AbilityLab left on the current culture on purpose.
- **15 Input seams:** `AbilityController` Fire case remembers the heading and calls new `ChickenController.RestoreFacing` when `TryActivate` returns false (a fizzle no longer spins the bird; the aim turn is needed first so the shape test runs along the aim); `CanBeginCharge` and `AbilityTelegraph.SelectLocalPreviewSlot` exclude a running slot; `AbilityPreviewRules.InRangePipVisible(hot, refusal, rearming)` hides the pip on any real refusal and while re-arming (`TouchControlsController.RefreshPip`); Peck chain `Fire` is skipped while `IsAimGestureLive` (paused, not ended); denied / fizzle bump goes through `StartBump`, skipped under Reduced Motion.
- Tests: `Editor/Tests/Phase7ChunkATests.cs` (24) + `AbilityPreviewRulesTests` pip cases updated. Not verified on hardware: a real Android Back press, a real pad B, a real parked mouse. No prefab wiring needed.

### Chunk B - in-match readability + honest preview (round-4 findings 1, 2, 3, 10, 20) - EditMode 1225/1225
- **1 States on grass:** `AbilityTelegraph.BuildUnderlays/UpdateUnderlays` (`Visuals/AbilityTelegraph.cs`): a near-opaque ink under-stroke (`FeedbackTuning.PreviewInkUnderStrokeColor`, +0.06 wide) under the solid, dashed no-target and grey cancel outlines, plus a cream fill (25%, 10% while the cancel is armed) along the real aim. The always-on guides were already dimmed to 0.12 while a move is held; their ink under-stroke now dims too (`AbilitySlotOverlay.DrawSlot`, x0.3). Test reads the real ground texture (`GrassFloor.mat` base map: mean 3:1+, lightest decile, p99; bare cream/grey are pinned as < 3:1). Chunk E will re-validate it automatically.
- **2 Cancel zone:** `HoldCancelRules` arm 36 dp / disarm 44 dp (+8) / `ZoneDp` 44 / `ZoneVisible`; `TouchControlsController` shows the four edge strips (104 px, dim ink wash + cream line) once a hold passes the tap threshold, bright cream on the armed edge; `EvaluateCancelBand` also runs on the down frame; icon dims to 40% (`.cw-hex--cancel-armed`) under an ink-outlined X (`TouchControls.uss`).
- **3 Honest preview:** new `Gameplay/AbilityAimForward.cs` (`Choose` pure, `Resolve`, `PickSoftLock`; `AimSoftLock.HalfAngleFor`). `AbilityController.ApplyAimForFire` (fire), `AbilityTelegraph` (shape, marks, GatherTargets) and `AbilitySlotOverlay.PollHotSlots` (pip, via `AbilityTelegraph.FireForward`) all call it. The private soft-lock copy in the controller is gone. Non-held slots' hot verdict still uses the heading (they are drawn on it).
- **10 Fizzle puff:** `.cw-hex-puff` 90 px at the hex's top-right, start alpha 0.7 (`FeedbackTuning.FizzlePuffStartAlpha`).
- **20 Small targets:** pip 40 px; settings volume rows restacked (name + `%` readout over a full-width slider, dragger 72 px, press on the header drags too: `MenuUiController.BindFullRowDrag`, `UI/SliderRowRules.cs`); cream ring on `.cw-lb-dot` (`MatchTopBar.uss`).
- Tests: `Editor/Tests/Phase7ChunkBTests.cs` (21); `Phase6Chunk2Tests` edge-band numbers updated. Captures: `Captures/phase7/live/{hold_no_target__cancel_zone_start,hold_cancel_armed,hold_with_rival_in_range,fizzle_puff}.png` (`tools/ui_capture/capture_phase7_chunk_b.py`), `Captures/phase7/static/01b_settings__*.png`.
- Not verified on hardware: real touch drag on the slider header and the edge zone feel on a Pixel 9. No prefab wiring needed (the fill / ink are built in code).

### Chunk C1 - nameplates, tie, countdown, hint, Defense icon, Auto-Peck (round-4 findings 4, 7, 8, 11, 13, 16) - EditMode 1247/1247
- **4 Rival nameplates:** `ChickenNameplate.FitMarks` / `PillSprite(rival)` / `BuildPillTexture` (`Visuals/ChickenNameplate.cs`): rivals get an opaque ink capsule (cream rim), cream text (`PlayerPalette.RivalPillFill/Text/Rim`, 17:1) and the player colour as a cream-ringed dot on the left. The YOU pill and the rival pill now slice on left / right only (a tall label no longer opens a transparent middle band).
- **7 Tie:** `MatchStandings.IsTiedAtTop` / `Crowned` / private `SharesTop`; `WinBanner` -> "TIED AT THE TOP!" (`postmatch.tiedTop`) when food is level and no visible KO lead settles it (sub line `postmatch.tied` now "Share the crown!"); a KO-decided tie keeps "{name} WINS!" + "won on KOs". `YouPlaceChip` also shows for the declared winner in a top tie. `MatchOverlaysController.PopulateMatchEnd/PlaceCrown` crown every tied-1st bird (`_crownSlots`, `_crowns`, side crowns built in code, `.cw-me-pod--crowned` headroom), `PodiumLayout.ChickenScales(sides, bool[])`. Chip cut-off: `.cw-me-pod__name.cw-you-mark { max-width: none }` + plate `align-self: center; min-width: 100%` (`MatchOverlays.uss`). GameManager's tie-break is untouched. Limit: a 4-way tie at the top shows only three podium birds (the standings board lists all four).
- **8 Countdown:** `.cw-intro-stack top: -34%`, digit 250 px (was 342), glow 760 px (`MatchOverlays.uss`).
- **11 Hold hint:** copy in `UiText.csv` (`hud.hint.hold.*`, mid-dot style); touch plate max 640 px right-aligned over the cluster, desktop / pad one line (max 1400 px) above the info strip (`TouchControls.uss` `.cw-hold-hint*`).
- **13 Defense icon:** `AbilityPalette.DefenseFill` #8E9D43 -> **#80902C** (L* 57: cream icon 3.3:1, ink label 5.4:1, Steal/Defense CVD 9.4 dE00; the first try #7C8A3A failed the CVD rule). `AbilityPalette.IconCream` / `MinIconContrast` (3:1) + a test over every category fill.
- **16 Auto-Peck:** `PlayerPreferences.DefaultAutoPeck` (= `Application.isMobilePlatform`), `AutoPeckDefaultFor`; a saved choice wins either way.
- Tests: `Editor/Tests/Phase7ChunkC1Tests.cs` (22); `Phase6Chunk6Tests` hint strings updated. Captures: `Captures/phase7/postmatch/postmatch__{static,live}__tie__*.png`, `Captures/phase7/live/{getready_countdown_you_visible,nameplate_rival_on_grass,nameplate_rival_on_coop_floor,hold_hint__touch,hold_hint__desktop,hold_hint__pad,defense_hex_closeup}.png` (`tools/ui_capture/capture_phase7_c1.py`).
- Not verified on hardware: hint placement on a real Pixel 9. Docs needing a republish: compendium (Auto-Peck default, Defense colour if shown).

### Chunk C2 - copy + UI leftovers (round-4 findings 14, 18, 19) - EditMode 1263/1263
- **14 Spine Coat:** `ability.spinecoat.desc` (`UiText.csv`) + `SpineCoat.asset` Description: "For {secs}s, any rival who bumps into you loses {n} food to you and gets knocked away." No mechanic change.
- **18 Voice / vocabulary:** all `ability.*.desc` / `perk.*` rows second person (bellyflop, divebomb, immovable, smokeroost rewritten); "rival" for enemy / carrier (doppelganger, scrap, sneakysteal); one kid word STUCK (immovable, groundquake, rootegg, slippery / bulwark perk detail). Root Egg is now **Sticky Egg** (`RootEgg.asset` DisplayName, ShortLabel REG -> STKY; type + file name unchanged). Pops moved to UiText `hud.pop.{stun,stuck,slow,immune,full}` + `hud.status.{stun,stuck,slow}` (`HitFeedback.cs`, `ChickenWorldBars.cs`, `HudFeedbackStyle.NameFor`); KOs via `MatchStandings.KoText` (`postmatch.kos.one/many`); Relentless asset text = line + detail, pinned in `PerkTextTests`. Assets' Description fields re-synced.
- **19 Leftovers:** `leave.title` LEAVE MATCH?; `UI/NavFocusRing.cs` (pointer press hides the focus ring, key / pad navigation shows it; attached in `MenuUiController.OnEnable`, `MatchOverlaysController.EnsureBound`), ring rounded 24 px (`CluckWarsTheme.uss`, `MatchOverlays.uss`); themed settings scrollbar (`.cw-sheet__body .unity-scroller--vertical ...`: 8 px ink track, 16 px gold thumb, arrows hidden); invite card 16 px padding on `.layout--short/.layout--narrow`; PLAY AGAIN sub-label = `{cls} · {role}` (`btn.playAgain.sub`, `MenuUiController`).
- Tests: `Editor/Tests/Phase7ChunkC2Tests.cs` (16); `PerkTextTests`, `AbilityDescriptionTests`, `Phase6Chunk7bTests`, `ControlImmunityFeedbackTests` updated. Captures: `Captures/phase7/static/{01d_settings_scrollbar,06c_lobby_invite_card,01e_main_menu_play_again}__*.png` (`tools/ui_capture/capture_phase7_c2.py`). No live STUCK! pop capture. Docs: GDD (Sticky Egg / STUCK / Spine Coat), FEEDBACK.md pop words. Compendium needs a republish (Sticky Egg name, Spine Coat / ability text).
- Not verified on hardware: the focus ring after a real touch / pad press; the scrollbar thumb drag on a Pixel 9. The 6-tile invite capture is a fake code (tiles crowd SHARE at a long code on phone; pre-existing layout).

### Chunk D - steal-proof state, Egg Shell "Full shell", Turtle Mode "Shell walk" (decision 6)
- New `ChickenController.IsStealProof` / `GrantStealProof` (own networked timer, later end wins). Egg Shell now grants control immunity + steal-proof ("Full shell"); Turtle Mode grants steal-proof only (3 s / 10 s cd / 0.5x speed, dead `DamageResistance` removed from the asset).
- All 6 steal sites gate on `StealRules.CanStealFrom` before self-credit; victim side refuses in `RPC_DrainStolen` and refunds via `ChickenCargo.RPC_RefundRefusedSteal`. `IsEffectNullified` extended (`TargetEffectIncludesSteal/Control`); "SAFE" pop (`hud.pop.safe`). Bots cast a shell when a stealer is within 5.4 m and cargo >= 5.
- No prefab wiring needed. Compendium site (docs/site/index.html) updated in F2 for the new Egg Shell / Turtle Mode numbers and text (needs a republish).
- Refund path validation: `RPC_RefundRefusedSteal` is honoured only from the victim's state authority, bounded by the single-steal plausibility cap and clamped to held cargo; it does not require the victim to look steal-proof on the thief side (state may lag the RPC).
- Known, not touched: `RPC_TransferAllToBountyBag` writes the assassin's `BountyBag` from the victim's authority (cross-authority write; only correct when both share an authority, e.g. bots on the master).
- Security hardening follow-up: `RPC_RefundRefusedSteal` now consumes a pending record (new pure `Gameplay/PendingStealLedger.cs`, 8-slot ring, 1.0 s window = 250 ms RTT x2 + tick slack) written by the one thief-side helper `ChickenCargo.CreditStealAndDrain` (credit + record + drain RPC), which all 5 drain sites use. `RPC_TransferAllToBountyBag` now takes `RpcInfo` and is honoured only from the assassin's state authority while its `AssassinExecute.MarkedTarget` is this chicken OR this chicken is stunned right now (`TryResolveExecutor`; the stun half covers the assassin resetting its mark in the same tick it sends the RPC). Side effect: the transfer used to resolve the assassin's `ChickenCargo` from the `AssassinExecute` id (a type mismatch, so the bounty bag never filled); it now resolves `AssassinExecute` then its `ChickenCargo`. Still open: the cross-authority `BountyBag` write. Watch in a two-peer Death Mark test that a genuine execute transfers the load. Tests: `PendingStealLedgerTests.cs`.
- Combos to WATCH in playtest (no caps now): Fatty Egg Shell + Turtle back to back (steal-proof ~5 of every 10 s), Turtle + Roll & Push + Spine Coat, Immovable + Turtle, Egg Shell inside own base.


## ✅ PHASE 6 COMPLETE (2026-10-13): ability input rework + all 21 round-3 findings — EditMode 1128/1128

Commits on `develop` (pushed): `7a3a5a7` art prep · `d9967e3` c1 hex states / instant preview · `cf17ea4` c2 fizzle + edge-band cancel · `9ff97cb` + `cada5c6` c3 concurrent abilities, strongest-wins, stealth breaks on the next move · `01df269` c4 Peck auto-chain + Auto-Peck · `4cfcb0c` c5 aim byte, mouse / right-stick aim, gamepad, soft-lock, Quick Moves · `2dfdd26` c6 haptics, desktop / pad info HUD, settings rows + volumes, hold hint · `b10a112` 7a post-match draw / tie / You chip · `d6286d1` 7b Leave match sheet, music fades, GO scrim, Coop BACK · `3fab082` 7c ability text templated from values · `105e2e1` 7d wood overlays, Coop seats, waiting room, 28 px floor · `c540ee3` 7e CVD player palette + Defense fill · `71784e4` 7f see-through fence / coop + YOU ring · `a52a26b` capture-script upkeep.

**What a player gets now.** Press a move = instant local preview (no target = cream dashed ring, never the red "illegal" wash); release = use it; a target-gated move released with nobody in range fizzles (no cooldown, 0.4 s re-arm); drag to the screen edge, Esc, right mouse or B cancels. Moves run side by side; same-kind effects never stack (strongest wins, each keeps its own timer); stealth (Invisibility, Smoke Roost fade) ends on your next move. Peck repeats by itself until the hold is full; Auto-Peck starts it when you stand by a pile. Twin-stick aim on mouse / pad, soft-lock on touch; RB/RT/LB/LT on pad. Settings: Quick Moves, Auto-Peck, Buzz When Hit (Android), Music / Sound Effects sliders. Desktop / pad show the hexes as an information strip. Back opens "Leave match?" (solo pauses). The near fence and the base coop open around your bird; a pulsing YOU ring at GET READY.

**Round-3 findings -> chunk:** 1 c1 · 2, 3, 14, 21 7a · 4, 7, 17, 18 7b · 8 7c · 5, 6, 12, 16, 19 7d · 10 c6 · 11, 15 7e · 9 7f · 13, 20 art `7a3a5a7`. All 21 done. Deviations: finding 11 put the P# on bot nameplates, not on the rival ring (the ring is a text-less sprite); finding 3's tie line only says "won on KOs" when exact food was level and KOs decided it (otherwise "Tied for 1st!").

**For Maestro (no value changed):** (1) cross-kind combos that are now legal on one bird, see the chunk-3 list below (Spine Coat steal-back triggers on proximity, so Roll & Push + Spine Coat robs; Invisibility is now a steal opener for the Assassin; Immovable + Roll & Push is a control-immune charge); (2) speed boost and self-slow are different kinds (Turtle 0.25 x Roll 2.0 = 0.5); (3) a food tie broken by corner order still names a winner (existing GameManager rule).

**Not verified on hardware:** Pixel-9 haptics + VIBRATE merge, a real gamepad, a real mouse cursor, two-peer aim replication, audio by ear.

**Workspace note (2026-10-13):** an uncommitted Unity MCP bump (core `com.ivanmurzak.unity.mcp` 0.93.2 -> 0.93.4, `packages-lock.json`, `Assets/Plugins/NuGet/*`) is in the tree and is NOT part of Phase 6. With it the three MCP add-ons (animation 1.2.34, inputsystem / navigation 1.0.19) fail to compile against core 0.93.4 (`GameObjectRef`, `AIGD`, `com.IvanMurzak.Unity.MCP.Editor` missing; core wants `UNITY_MCP_DEPS_8`), so the Editor cannot enter Play mode. Bump the add-ons together with core (memory `unity-mcp-bump-and-bee-cache`).

### Chunk E part 1 - arena framing / out-of-bounds dressing (round-4 finding 17, decision 7) - EditMode 1263/1263
- **Cause:** the void is `MapSurroundings/SurroundGrass` in `Map.unity` (260 m cube, `Surround_Grass.mat`, flat colour), seen from the fixed ortho camera (`MatchCamera`, ortho 5.6); the home corner sits at screen bottom so ~35-40 % of the spawn view is that plane. `MapGenerator` only owns the playable `GeneratedGround`; nothing there changed.
- **Change 1:** `Assets/_Game/Art/Materials/Surround_Grass.mat` base colour (0.22,0.34,0.16) -> (0.15,0.22,0.14): darker, desaturated, recedes behind the bright arena. No draw-call change.
- **Change 2:** new `Map.unity > MapSurroundings > ArenaHedge`: four static, collider-free, shadow-off cubes (`Hedge_N/S/E/W`, 2 m thick x 1 m high, inner face at |27.8| m, i.e. ~1.9 m outside the wall face) sharing the new `Surround_Hedge.mat` (URP Lit, colour (0.07,0.18,0.08), smoothness 0). Reads as a low hedge bank framing the fence. 48 tris, one batch (static batching), no transparency, no lights. Play area, colliders, bases, piles, fences untouched (hand-authored scene content: `MapSceneBaker` only owns `GeneratedMapGeometry`, so a re-bake keeps it).
- **Not done:** camera pull-in at GET READY (left to avoid changing the view gameplay relies on); bush ring from `Prop_bush_round` (2 500 tris each, ~90 needed - too heavy for 30 fps mid-range Android).
- **Measurement** (Editor, play mode, solo match, bots frozen, local bird at its spawn corner; `tools/ui_capture/capture_phase7_arena.py before|after`). The Mobile quality LEVEL is excluded on Standalone so it cannot be selected in the Editor; the script instead applies what differs on Mobile at runtime (Mobile_RPAsset via `QualitySettings.renderPipeline`, lodBias 1, 2-bone skinning, aniso 1) for 300 frames, then restores PC. Metrics: UnityStats batches / SetPass / tris (per editor tick) and CPU ms of 300 explicit `Camera.Render()` calls of the match camera at 1920x1080 (deterministic; the Editor frame delta itself is dominated by editor overhead, median ~3.4 ms editor tick, so not used).

| Mobile tier | before | after |
|---|---|---|
| Camera.Render CPU ms (mean / median / p95) | 0.562 / 0.523 / 0.766 | 0.558 / 0.530 / 0.766 |
| Batches | 49 | 42 |
| SetPass | 21 | 20 |
| Tris | 128 476 | 114 744 |

  The batch/tris drop is NOT an effect of the change: the spawn corner is random per match (before = corner -21.6,21.8; after = 22.1,21.8) and fewer props were in frustum. The hedge adds +1 batch / +48 tris at most; CPU render cost is unchanged (within noise). GPU time not measurable in the Editor (frame timing stats off); the added fill is four opaque flat boxes. Re-measure on the Pixel 9 in the hardware pass.
- Captures: `Captures/phase7/extra/arena/{before,after}_{getready,spawn_active,mid,edge}_{desktop,phone}.png` (camera renders, no UI; 1920x1080 and 2400x1080) + `{before,after}_{getready,edge}_gameview.png` (with UI) + `{before,after}_stats.json`.
- **For the grass pass (render-pipeline-artist):** the playable `GrassFloor` is still the very bright, high-frequency lime/cyan texture; with the dark surround it now pops very hard against it. Calm it (lower contrast / lower frequency, slightly darker) - do NOT touch `Surround_Grass.mat` / `Surround_Hedge.mat` colours unless the pair stops reading. Do not edit `Assets/Settings/*RPAsset*.asset`.

### Chunk E part 2 - calmer playable grass (round-4 finding 17, decision 7) - EditMode 1263/1263
- **Change.** New `Assets/_Game/Art/GrassCalm.png` (1024x1024, same size; the `.meta` is a copy of `Grass.png`'s with a new guid, so import / mobile compression settings are identical; `Grass.png` untouched). Made from `Grass.png` by an FFT (wrap-around, so seamless) Gaussian blur sigma 8 px, desaturate to 85 %, contrast compressed to 40 % around the mean, warm tint x(1.12, 1.0, 0.95), x1.1 gain. `GrassFloor.mat` `_BaseMap` / `_MainTex` now point at it and tiling goes 10 -> 7 (bigger, softer pattern). No shader / pass / sample change.
- **Numbers (texture x base colour, sRGB -> WCAG luminance, same as `Phase7ChunkBTests`).** Luminance std 0.154 -> 0.037; mean 0.332 -> 0.366; p99 0.748 -> 0.449; mean rgb (0.30,0.69,0.23) -> (0.39,0.72,0.26). Ink under-stroke contrast vs grass mean 5.30 -> 5.71, top decile 9.05 -> 6.47, p99 10.0 -> 6.68 (the worst case, the mean, gained margin; the high end fell because the bright speckle is gone). Cream dashes vs top decile 1.37 -> 2.01 and grey cancel vs mean 1.02 -> 1.07: still under 3:1 so `TheCreamAndGreyStrokes_AloneAreNotEnoughOnGrass...` stays true.
- **Mobile tier** (`capture_phase7_arena.py after2`, same method as part 1). Camera.Render CPU ms mean/median/p95: part-1 after 0.558 / 0.530 / 0.766 -> 0.673 / 0.652 / 0.898 (batches 42 -> 45, SetPass 20 -> 20, tris 114 744 -> 123 975). The rise is the random spawn corner (-21.6,21.8 / 22.1,21.8 / 22.1,-21.8: different props in frustum), not the material (same shader, same one sample; texture memory unchanged). Re-measure on the Pixel 9.
- **Captures.** `Captures/phase7/extra/arena/after2_*` (same views as part 1) and `Captures/phase7/live/hold_on_calm_grass.png`.

### Chunk E fair frame-time comparison + Chunk F1 fixes - EditMode 1265/1265
- **Fair arena measurement** (`tools/ui_capture/capture_phase7_arena_fair.py`): ONE fixed spawn corner (-21.6, 21.8), bots frozen, Mobile-tier settings applied by script, 3 configs per round x 3 rounds in one play session, 300 `Camera.Render` CPU samples + 300 editor-tick stat samples each. Configs set in memory and restored (`git status` shows no asset change): (a) orig = `GrassFloor` base map `Grass.png` tiling 10, `Surround_Grass` (0.22,0.34,0.16), `ArenaHedge` off; (b) hedge = (a) grass + dark surround + hedge on; (c) current = all on (`GrassCalm.png` tiling 7). Raw: `Captures/phase7/extra/arena/fair_stats.json`.

| Camera.Render CPU ms, mean / median / p95 (avg of 3 rounds) | (a) original | (b) hedge + dark surround | (c) current |
|---|---|---|---|
| mean / median / p95 | 0.614 / 0.589 / 0.828 | 0.661 / 0.623 / 0.919 | 0.643 / 0.620 / 0.845 |
| per round mean | 0.586, 0.656, 0.601 | 0.580, 0.723, 0.679 | 0.703, 0.696, 0.531 |
| batches (median, rounds 1/2/3) | 45 / 45 / 49 | 47 / 51 / 51 | 47 / 51 / 51 |
| SetPass | 20 | 20 | 20 |
| tris (median) | 132 071 / 132 071 / 132 982 | 132 093 / 133 006 / 133 006 | 132 095 / 133 006 / 133 006 |

  Reading: at a fixed corner the hedge adds +2 batches / +22 tris over (a) in the same round and nothing else moves (SetPass identical, tris within 0.02 %). The calmer grass (b -> c) is cost-neutral (same shader, one sample; batches and tris identical per round). CPU spread between rounds of the SAME config (0.53-0.72 ms) is larger than any difference between configs, so no CPU regression is measurable; the batch count also steps 45 -> 49/51 between rounds irrespective of config (dynamic content in frame), so compare within a round. GPU time is not measurable in the Editor: re-measure on the Pixel 9.
- **F1.1 Hold hint vs cancel strip.** `HoldHintRules.Format` (`Input/HudLayoutRules.cs:~118`) turns the touch copy into one phrase per line (no dots); pad/keys keep the one-line dotted copy; `TouchControlsController.ShowHint` (`:561`) uses it. `.cw-hold-hint-host` right padding 40 -> 130 px (`Styles/TouchControls.uss:~578`): clear of the 104 px cancel strip. Test `Phase7ChunkC1Tests.HoldHint_OnTouch_OnePhrasePerLine_NoDots_AndClearOfTheCancelStrip`. Capture `Captures/phase7/live/hold_on_calm_grass.png`.
- **F1.2 Countdown digit.** Cause: `MenuJuicePolicy.CountdownScale` slammed in from 1.7x; at peak the 250 px digit's bottom reached the YOU pill. New `MenuJuicePolicy.CountdownPeakScale = 1.4` (`UI/MenuJuicePolicy.cs:~112`), used by the curve; the one `#IntroNumber` label serves 3, 2, 1 and GO!, so all beats share it. Test `Phase7ChunkC1Tests.CountdownDigit_AtPeakSlamScale_NeverReachesTheYouMarker`; `MenuJuicePolicyTests` start-scale assert now reads the constant. Captures (digit pinned at peak scale) `Captures/phase7/extra/f1/getready_digit_{1,2}_at_peak_scale.png`: ~65 px gap above YOU.
- **Captures re-run:** `Captures/phase7/static` (capture_menu.py), `Captures/phase7/live` (`--live`, files `live_*`), `Captures/phase7/postmatch` (both modes); driver `tools/ui_capture/capture_phase7_f1.py`.

### Chunk-3 effect kinds (strongest-wins) and notable cross-kind combos

Kinds: self speed boost (max: Speed Burst 1.5, Ruffle 1.5, Shadowstep 3.0, Roll & Push 2.0) x self speed penalty (min: Turtle 0.25) · stealth opacity (lowest: Invisibility, Smoke Roost) · movement lock (any: Egg Shell, Peck) · control immunity (later expiry: Immovable) · steal-back (any / max: Spine Coat) · deposit rate (max: Quick Drop 4.0) · wall-phasing tier (highest holder: Barge < Vault < Blink) · aura slow (Feather Aura). Outside the rule: Underdog Surge x1.4, victim-side slow. Bots still cast one move at a time.

Notable combos one bird can hold (mechanics-designer, 2026-10-13; Egg Shell / Turtle carry no damage reduction today, so there is no "invulnerable + fast"):

| Combo | Class | Why it matters | Severity |
|---|---|---|---|
| Immovable + Roll & Push | Fatty | control-immune charge (3 s window, Roll cd 3) | watch |
| Roll & Push + Spine Coat | Fatty | steal-back fires on proximity (1.2 m), not on being hit: a rolling robber, up to 4 food per rival | likely problem; gate on "took a hit"? |
| Immovable + Spine Coat | Fatty | intended anti-raid kit (about 77 % of a full bank covered) | fine |
| Shadowstep / Doppelganger + Invisibility / Smoke Roost | Assassin | wall-phase + decoy + 4 s stealth (stealth must be cast last); Smoke Roost's slow zone outlives the stealth | watch |
| Invisibility, then Sneaky Steal / Snatch / Ambush | Assassin | stealth ends on the cast, but the old rule locked all casts for its 4 s; now an attack opener, re-solve Assassin income | watch |
| Speed Burst + Feather Aura | Speedy | about 3x relative speed vs chasers inside 5.4 m for 1.5 s | watch |
| Turtle + Roll & Push | Fatty | 0.5x crawl-barge; harmless while Turtle has no defence | fine, revisit |
| Speed Burst + Quick Drop, Ruffle + Dive Bomb, Egg Shell + a boost | Speedy / Warrior / all | small or self-defeating | fine |

## ✅ Phase 6 chunk 7f (2026-10-13, committed `71784e4`, EditMode 1128/1128): see-through fence + coop near your bird, YOU ring at GET READY (round-3 finding 9)

- **Shader.** `Assets/_Game/Art/Shaders/FenceFadeLit.shader` ("Cluck Wars/Fence Fade Lit", a copy of URP Lit, SubShader tagged UniversalPipeline) + `CWFenceFade.hlsl`: a 4x4 ordered-dither alpha-clip in ForwardLit, GBuffer, DepthOnly and DepthNormals (the shadow caster does not clip: the shadow stays). Opaque queue, no extra pass, no sorting. Only fragments in front of the local bird (eye depth, 0.35 m soft ramp) inside a screen circle (inner 0.09 / outer 0.15 of the screen height) fade, peak 0.85 so a faint screen-door of fence remains. Globals `_CW_LocalBirdPos` (xyz + strength) and `_CW_FenceFadeParams`; strength 0 is a uniform early-out. Compiles for GLES3 and Vulkan (every pass); checked live on the Mobile quality tier (`Captures/phase6/extra/fence_fade_mobile_tier/`). `Mobile_RPAsset` untouched.
- **Materials.** `Prop_wall_segment.mat` (boundary runs + inner walls) and `Prop_chicken_coop.mat` swapped to the fade shader, same inputs. The coop matters most: the spawn point sits against it, so at "3" / GO it was the coop, not the fence, that hid the bird down to its comb.
- **Driver.** `Visuals/FenceFadeDriver.cs`, added by `MatchCamera.Awake` (no scene edit), follows `MatchCamera.LocalChicken`: 3 rays (feet / body / comb) toward the camera against the cached bounds of every renderer on the fade shader, eases strength over 0.15 s (`FenceFadeRules.StepStrength`), two `Shader.SetGlobalVector` calls a frame; resets on disable. Local only, nothing networked. Pure rules + the C# twin of the shader maths in `Visuals/FenceFadeRules.cs`.
- **YOU marker.** `Visuals/YouMarkerRules.cs`: during `Starting` and the intro countdown the local feet ring (`ChickenWorldBars.RefreshYouMarker`) grows x1.6, goes opaque and pulses (1.25 Hz), and the YOU label (`ChickenNameplate.ApplyYouEmphasis`) scales x1.45; eases back after GO; static under Reduced Motion.
- **Cost.** CPU: 3 rays x about 90 AABB tests a frame. GPU: fence / coop fragments only; one uniform branch when nothing is covered, else about 30 ALU + `clip`. Alpha-clip turns off early-Z for those fragments on tile GPUs; the fence is a small share of the screen.
- **Tests.** `FenceFadeTests` (fade maths, occlusion incl. comb-only, the shader exists / compiles, every fence renderer + the 4 coops in `Map.unity` on the fade shader and nothing else, YOU marker rules); `ProjectConfigTests.EveryGameMaterial_UsesAUrpShader` accepts project shaders tagged UniversalPipeline.
- **Captures.** `Captures/phase6/live/fence_fade__getready.png` (at "2", effect on) vs `__getready_before.png`, `fence_fade__play_spawn.png`, `fence_fade__play.png` vs `__play_before.png`, `fence_fade__corner{0..3}.png` (bird against each base coop; corner 0 is on the far side, no fade needed). Driver: `tools/ui_capture/capture_phase6_chunk7f.py`.

## ✅ Phase 6 chunk 7e (2026-10-09, committed, EditMode 1110/1110): player palette colour-blind separation, Defense hex fill (round-3 findings 11, 15)

- **Finding 11 - player palette.** `PlayerPalette` P1/P2/P3/P4: `#E8751A/#1A7FC4/#C4286F/#0D9E7A` -> `#F59A3A/#0994E8/#F7367B/#17785A` (L* 71/59/56/45;
  light orange ... dark teal). Worst pair was P3/P4 6.9 dE00 (deutan) and P2/P4 9.0 (tritan); now every pair >= 16.2 under all three
  (`AbilityPalette.MinPlayerColourBlindDeltaE` = 15). Tests: `PlayerColours_StayApart_UnderColourBlindness` (3 cases),
  `PlayerColours_AreSeparatedByLightness_AndStayTheirHue`, `ColourBlindSimulation_Tritanopia_KeepsGreys` (added the Machado tritanopia matrix).
  Bot nameplates now read `P3 <name>` (humans already read `P3`); the rival ring / feet ring are text-less sprites, so no world-space UI was added.
  ART.md palette table + the compendium site's base colours updated (site NOT republished to the Artifact URL yet).
- **Finding 15 - Defense fill.** New `AbilityPalette.DefenseFill` `#8E9D43` (mid moss, L* 62) + `FillColor(category)`; `HexColor(ability)` now returns the fill.
  `Defense` `#30460C` stays the text background (card band, tag, frame). Touch HUD `#Fill{n}`, lobby mini-hexes and icon discs take the fill.
  Test: `DefenseFill_IsMidMoss_DistinctFromTheOtherFills_AndTheDarkTextColourIsKept`; the shipped-ability hex test now checks `FillColor`.
- Outstanding: `Design/docs/ART.md` and the Design tokens JSX (mirror of the claude.ai design project) still carry the old player hexes.
- Captures: `Captures/phase6/extra/hud/*.png`, `palette_hud_defense_zoom.png`, `palette_postmatch_desktop.png`, `palette_postmatch_phone.png`.

## ✅ Phase 6 chunk 7d (2026-10-09, committed, EditMode 1104/1104): overlays on the wood style, Coop seats by corner, waiting room, alignment, 28 px floor (round-3 findings 5, 6, 12, 16, 19)

- **Overlays (5).** Session end = wood panel + ribbon + green BACK TO THE BARN (`btn.backToBarn`, leaves through the countdown's own path; the countdown stays as the fallback). GET READY plate = the wood ribbon (`GetReadyCard.uss`, shared with the menu hand-off). Host-left notice = wood plaque. The comeback / event banner (FINAL 10! + PILES RESTOCKED!) moved from a procedural UGUI plate in `MatchHud` to `#EventBanner` in `MatchOverlays.uxml` (wood plaque, same size and spot); `MatchHud` still owns timing / sting / copy and publishes through `EventBannerFeed` (`MenuJuicePolicy.cs`), `MatchOverlaysController.TickEventBanner` draws it.
- **Coop seats (6).** `CornerAssignment.LobbySeatOrder` + `MenuUiController.OrderSeatsByCorner`: cards read P1..P4 left to right after every lineup fill (a guest keeps seat order, corners unknown).
- **Waiting room (12).** Seat cards carry the four loadout hexes (read from each chicken's `AbilityController.GetSlot`); the shared painter is now `AbilityIconView.cs` (`AbilityIconPainter.Paint`, used by the menu too). Empty pedestal opaque with a dashed rim (`DashedRim.cs`, Painter2D; also on the menu Coop). Hint on an ink plate; `lobby.invite.label` = INVITE CODE; phone / 4:3 get slim planks + SHARE / COPY (`layout--narrow` is now toggled on the overlay too); the overlay loads `CategoryMark.uss`.
- **Alignment (16).** Bottom bar: fixed `min-height: 206px`, columns centred, the line under START (error / hint) is out of flow, so START sits at one y on Coop / join / waiting room. `.layout--narrow .cw-deck { align-items: flex-start }` (ANY BIRD group). Category mark tucked inside the starter pills.
- **Text floor (19).** Every font-size below 28 px raised to 28 (post-match CPU tag 24, ability monograms 22 / 26, build label, `--long` card names, AbilityLab 26); gold-on-wood deck titles get a 4 px ink outline; Coop mini-hex marks 0.7 -> 1.0 scale. Test `EveryUiStylesheet_HasNoFontSizeBelow28px` scans all of `Assets/UI/Styles`.
- Tests: `Phase6Chunk7dTests` (15); updated `WaitingRoomAndSessionEndTests` (theme scoped 3x) and `PlayerPaletteTests` (Apply lives in `AbilityIconView.cs`). Captures: `Captures/phase6/{static,live}` (`tools/ui_capture/capture_phase6_chunk7d.py`).
- Known: a 9+ letter invite code (placeholder CLUCK-LAN, forced CLUCK-LAN-XL) still wraps to two tile rows on 4:3; 6-8 letters stay on one row.

## ✅ Phase 6 chunk 7c (2026-10-09, committed, EditMode 1089/1089): active-ability descriptions templated from the real numbers (round-3 finding 8)

- Every active move's player text is now a UiText template (`ability.<id>.desc`, 29 rows in `UiText.csv`, constants in `UiKeys`) filled from the ability's own serialized fields: `AbilityBaseSO.DescriptionKey` / `DescriptionArgs()` / `DescriptionText` (same idea as the perk lines). Gear Up reads `DescriptionText` (`MenuUiController`). Passives keep `PerkLine`/`PerkDetail` (`PassiveAbilitySO.DescriptionText` just returns `Description`). An ability with no template falls back to `Description` and reports once through `UiText.ReportProblem` (logged via ILogService, also in `UiText.Problems`).
- Fixed wrong text: Speed Burst 2.5x -> 1.5x; Sneaky Steal and Feather Aura 3m -> 5.4m. Shadowstep and Death Mark rewritten in plain words. The `.asset` `Description` fields hold the rendered text (a test pins them).
- Formatting house style: `{n}m`, `{n}s`, `{n}x`, `{pct}% speed`, at most two decimals.
- Not changed: any ability value. Note the code default of `SpeedBurstAbilitySO.SpeedMultiplier` is still 2.5 (asset overrides it with 1.5) and `DiveBomb.asset` / `SpineCoat.asset` do not serialize `StealAmount` / `StealBackAmount` (code defaults 8 / 4 apply; DiveBomb.asset still carries a stale `TrampleDamage`, TurtleMode a stale `DamageResistance`, CluckShock a stale `ShockDamage`).
- Tests: `AbilityDescriptionTests` (9). Capture: `Captures/phase6/static/gearup_ability_desc.png`.
- Outstanding Maestro prefab-wiring steps: none. Compendium site / GDD ability lines should take the rendered text from the chunk report.

## ✅ Phase 6 chunk 7b (2026-10-09, committed, EditMode 1080/1080): leaving a match, music fades, GO scrim, Coop BACK (round-3 findings 4, 7, 17, 18)

- **Leave sheet (4).** Back (Esc / Android back / pad Start, all via `GetBackPressed`) is decided per phase by `MatchBackRules.Resolve`: waiting room = LEAVE (unchanged), GET READY / countdown / round = "Leave match?" sheet (`#LeaveSheet` in `MatchOverlays.uxml`, KEEP PLAYING default focus / LEAVE), podium = BACK TO LOBBY. Back with the sheet up = KEEP PLAYING. A Back while a move is held only cancels it (Esc is also the keyboard cancel). One poll now lives in `MatchOverlaysController.RefreshBack`.
- **Solo pause.** `NetworkRunner.SinglePlayerPause(bool)` (Fusion has it; `Time.timeScale` does NOT stop Fusion ticks - probed). Paused only while solo + `Active` + sheet open (`MatchBackRules.PausesSimulation`); released on close, LEAVE, `OnDisable`. Live: tick, clock and bots frozen under the sheet, resume on close. Multiplayer never pauses; `LeaveSheetState.IsOpen` makes `FusionNetworkService.OnInput` send only an ability-cancel (no moves / presses) while the sheet is up.
- **Music (7).** Round end fades the match loop (`MatchPresentationRules.EndMusicFadeOutSeconds` 0.6 s) instead of `StopMusic`; `MenuAudio.StartMenuBed()` brings the menu loop in at `MenuBedLevel` under the podium (stays through solo PLAY AGAIN); the match loop fades in over 0.25 s at GO.
- **GO scrim (17).** `cw-overlay--introdim` is toggled by `MatchPresentationRules.IntroScrimVisible` (GET READY + 3-2-1 only); top-bar dim follows it.
- **Coop BACK (18).** `_lobbyViaGearUp` in `MenuUiController`: false when opened via `OpenLobbyWithLastSetup` (PLAY AGAIN / BACK TO LOBBY) -> BACK is labelled HOME and goes to the main menu (button and Esc, `MenuBackTarget(3, viaGearUp)`); READY keeps the Gear Up path.
- Copy: `leave.title/body.solo/body.mp/keep` in `UiText.csv` / `UiKeys`. Tests: `Phase6Chunk7bTests` + `UiAudioTests.MenuBed_...`; `WaitingRoomAndSessionEndTests` updated (one back poll in RefreshBack; theme scoped twice).
- Captures: `Captures/phase6/static/leave_sheet__{desktop,phone}.png`. Not verified: MP body copy live, gamepad Start, Android back on device, audio by ear.

## ✅ Phase 6 chunk 7a (2026-10-09, committed, EditMode 1062/1062): post-match correctness + copy nits (round-3 findings 2, 3, 14, 21)

- **Draw headline on every path (2).** `MatchStandings.WinBanner(ranked, winnerCorner)` decides the draw from the standings (`IsDraw`); the old `(hasWinner, winner, draw = false)` overload is gone. Source guard: nothing outside `MatchStandings` references `PostmatchEnded` / `PostmatchDraw`. Live all-zero round now reads EMPTY NESTS! (`Captures/phase6/postmatch/draw_live.png`, `postmatch__live__allzero__*`).
- **Ties (3).** Real tie-break (`GameManager.EndOnTimerExpiry`): exact food, then KOs, then lower corner. `MatchStandings.WinSubLine`: "Tied 1st · won on KOs" only when exact food was level and the winner had strictly more KOs; any other tie reads "Tied for 1st!" (no invented reason). `YouPlaceChip` gives "You · tied Nth" and now sits on YOUR podium step (headline row only for 4th), not under the winner's class.
- **Draw screen (14).** A draw-only 4th pod (`MePod3`), `.cw-me-podium--draw`: all four birds level in corner order with the podium idle sway, no steps / medals.
- **Copy nits (21).** `hud.event.restock` = "PILES RESTOCKED!"; `Spoiler.asset` description re-synced to its template and pinned (`PerkTextTests`); The Coop's guest seat shows no READY pill until joined (`WaitingRoomRules.ShowsStatePill`).
- **For Maestro:** a food-tie broken by corner order still names a winner ("DASHFOX WINS!" + "Tied for 1st!") — that is the existing GameManager rule, not changed.

## ✅ Phase 6 chunk 6 (2026-10-09, committed, EditMode 1053/1053): haptics, desktop / pad info HUD, settings rows + volumes, hold hint, thumb-reach cluster, compact phone board

- **Haptics (A9).** `IHapticsService` (`Services/IHapticsService.cs`), `HapticsService` (policy: Buzz When Hit pref -> device -> 200 ms limiter; a STRONGER kind may interrupt inside the window so a stun is not swallowed by the hit that caused it), `HapticRules`/`HapticLimiter` (pure), `AndroidHapticDevice` (JNI `Vibrator`/`VibratorManager`, `VibrationEffect.createOneShot`/`createWaveform`, reads `haptic_feedback_enabled`; any JNI failure logs once and disables), `NullHapticsService` elsewhere. Bound in `ProjectInstaller`. Triggered from `HitFeedback.TriggerVictimHit` (same gate as the camera shake: own peer, not a decoy; stun entry and `HandleRemoval` play the 60/50/90 pattern) and `TouchControlsController.OnCancelArmed` (15 ms tick). **VIBRATE permission:** the project has no custom manifest and Unity only adds VIBRATE when it sees `Handheld.Vibrate`, so I added `Editor/AndroidVibratePermission.cs` (an `IPostGenerateGradleAndroidProject` patching the generated unityLibrary manifest; the XML patch is unit-tested). **Not verified on a device** (no Android build was made).
- **Desktop / pad HUD (A10).** `HudLayoutRules` (`Input/HudLayoutRules.cs`): last-used `IInputProvider.Device` -> `HudDeviceMode` (None -> platform default). `TouchControlsController.Mode` applies `.cw-hud--desktop` / `.cw-hud--pad` on `#TouchRoot`: joystick hidden, hexes `PickingMode.Ignore`, scale 0.75 in a bottom-centre strip, badges Q/E/R/F or RB/RT/LB/LT (40 px x 0.75 = 30 px, derived from the real binding tables), cooldown number with tenths under 1 s, held keys scale the hex. Touch wins ties (`CompositeInputProvider.TiePriority`) and `TouchInputProvider` now counts ANY finger via `Touchscreen.current`, so a touchscreen laptop gets the thumb layout back. `TouchControlsController.DebugForceMode` pins a layout for captures.
- **Settings.** Quick Moves, Auto-Peck, Buzz When Hit (hidden when `!Application.isMobilePlatform`: no vibrator elsewhere), Music and Sound Effects sliders (`IAudioService.SetMusicVolume/SetSfxVolume`, `PlayerPreferences.MusicVolume/SfxVolume`, flushed on drag end / sheet close). The sheet body is now a `ScrollView` (nine rows).
- **Hold hint (A1).** `#HoldHint` above the cluster, per-device copy (`hud.hint.hold.*`), counted when a hold outlives `TapHoldThresholdSeconds`; first 5 holds then never (`PlayerPreferences.HoldHintCount`); Quick Moves neither shows nor counts.
- **A11.** Cluster re-laid on a 270 px (~115 dp) arc around slot 1 (`TouchControls.uss` a1-a4); `CompactBoardRules`: on the touch layout the board shows leader + you (you lead: you + 2nd), all four on tap (4 s) and in the last 10 s; desktop unchanged. Joystick dead zone / throw were chunk 4.
- **Tests:** `Phase6Chunk6Tests` (37), EditMode 1053/1053. Captures: `Captures/phase6/static/settings_page__{desktop,phone,phone_scrolled}.png`, `live/{desktop_info_hud,pad_info_hud,touch_hud_phone,hint_first_hold}.png` (`tools/ui_capture/capture_phase6_chunk6.py`).
- **Review fixes (architect).** `AndroidVibratePermission.EnsurePermission` wrote `encoding="utf-16"` into a manifest saved as UTF-8 (a `StringWriter` reports UTF-16), which Gradle's merger rejects: now a UTF-8 writer, and the test asserts the declaration. `AndroidHapticDevice` checks `hasVibrator()` at start (no motor = legal off state, Info log).
- **Outstanding / Maestro:** Pixel-9 pass for the buzz + VIBRATE merge; the compendium site controls section needs the new layout / settings (republish by main session).

## ✅ Phase 6 chunk 5 (2026-10-09, committed): aim byte, mouse aim, gamepad provider, soft-lock / pad magnetism, Quick Moves

EditMode **1016/1016** (982 baseline + 34 new in `Phase6Chunk5Tests`; `PeckChainAndJoystickTests.AutoPeckInputBit_IsAppended...` now only compares AutoPeck with the bits that existed before it, since chunk 5 appends three after it).
Live smoke (solo round, Editor, console clean) - `tools/ui_capture/capture_phase6_chunk5.py`. The bridge cannot move the real mouse, so the local `FusionNetworkService` and `AbilityTelegraph` providers were wrapped by a fake that forwards everything and returns a chosen `AimInput` (a ground point, exactly what the mouse provider returns); everything downstream is the real path. Results: aim 100 deg off facing -> bird turned 0 -> 100.2 deg on the fire tick, Wing Slam hit the rival placed there, telegraph drew while held; no aim + touch hex + rival 20 deg off -> soft-lock turned the bird 100 -> 120 deg and hit; rival 55 deg off -> no snap, facing unchanged, fizzle; Quick Moves on + press and hold -> fired inside 0.25 s, no charge, no re-fire while held, no preview. **Gamepad could not be exercised live (no device): unit tests only.** Real mouse cursor raycast and multi-peer rotation replication were not exercised live either.

- **Aim byte (A7).** `PlayerNetworkInput.Aim` (0 = facing, 1..255 = world-XZ angle, clockwise from +Z), pure `AimQuantizer` (`Encode/Decode/Snap`, max error half a step) in `Input/AimRules.cs`, with `AimInput` (None / stick Direction / mouse GroundPoint), `StickAimFilter` (dead zone 0.25, outer 0.95 rescaled, 150 ms hold), `AimRules.Resolve` (ground point -> direction from the bird, < 0.5 m = facing; stick rotated by camera yaw with the same maths as movement, now shared as `AimRules.StickToWorld`), `AimSoftLock`.
- **Provider API.** `IInputProvider` gained three DEFAULT members (`Device`, `LastActiveTime`, `GetAim(groundY)`), so fakes and touch need no code. `CompositeInputProvider` returns the aim of the most recently used provider that has one, and `Device` = most recently used. `KeyboardInputProvider.GetAim` = `Camera.main` ray through the cursor onto the plane y = bird y, only while the cursor is inside the window and only once the mouse has moved at all (a parked cursor never hijacks a keyboard-only player). `FusionNetworkService.OnInput` finds the local chicken, resolves + encodes the aim, sets `SoftLockTouch` / `SoftLockPad` from `Device`, and sends `QuickMoves`.
- **Applied on the state authority at FIRE time** (`AbilityController.ApplyAimForFire`, before `TryActivate`): rotation via `ChickenController.FaceNow` (replicates through NetworkTransform; `ChickenMovement.Tick(lockFacing)` stops the same tick's movement re-turning the bird). Cone / ForwardCircle / Capsule / Jump rotate; SingleTarget keeps its heading and picks the smallest angle to the aim through `ChickenController.CastAim` (`AbilityBaseSO.GatherTargets(caster, buffer, aimDirection)`; nearest stays the tie-break and aim 0 is exactly today's pick); AimShape.None / self / aura ignore it. New SO properties `FollowsMovementNotAim` (true on Speed Burst, Shadowstep, Roll & Push, Roll & Trample), `UsesAim`, `RotatesToAim`. `IsInAimShape` / `WouldAffect` gained `forward` overloads (used by the preview and the soft-lock; originals unchanged).
- **Charge lock coherence.** While charging a directional move the movement stick used to steer facing with translation suppressed; with an aim present the bird now turns toward the aim instead (`ChickenController.FixedUpdateNetwork`), and with no aim it is unchanged.
- **Soft-lock (A7).** No explicit aim + `SoftLockTouch`: snap to the eligible rival (would be inside the shape if the bird faced it) with the smallest angle within +-30 deg of facing; `SoftLockPad`: +-12 deg; mouse: none. Single-target moves keep nearest at aim 0.
- **Preview.** `AbilityTelegraph` resolves the local aim from the provider (snapped through the quantiser, so it equals the cast) and draws the directional shape and target marks along it; local only.
- **Gamepad (A8).** `Input/GamepadInputProvider.cs` in the composite: left stick (JoystickRules dead zone), right stick aim, `AbilityButtons` = RB / RT / LB / LT = slots 1-4, B cancel, Start back. `Gamepad.current` is read only there.
- **Quick Moves (A8).** `PlayerPreferences.QuickMovesEnabled` (default off) -> `InputButton.QuickMoves` (12). `AbilityHoldStateMachine.Decide(..., quickCast)`: an idle pressed / held slot fires on that tick (dead slot still refuses; fizzle unchanged because Fire ends in `TryActivate`); the controller suppresses the fired slot until released; the local telegraph draws no preview. UiText `settings.quickMoves` / `settings.quickMoves.desc` added (settings UI is chunk 6). `PlayerPreferences.ResetCache` now also resets AutoPeck and Quick Moves.
- Input bits appended: `SoftLockTouch` = 10, `SoftLockPad` = 11, `QuickMoves` = 12 (13 of 32 used).

**Flagged design calls.** (1) The brief lists Shadowstep (Jump) and Roll & Push (Capsule) as dashes, so with "dashes follow movement" the only moves that actually rotate to aim today are the three Cones and the two ForwardCircles; Capsule / Jump rotation is implemented and ready for a future non-dash. (2) Doppelganger has JumpTier Big but AimShape None, so "AimShape.None ignores aim" wins and it ignores aim. (3) Touch / pad device is the composite's most recently used device at sampling time, so a sub-tick tap with no prior held finger can read as no device (no soft-lock for that one tap). (4) Soft-lock has no preview, only the cast snaps. (5) A fizzled aimed cast still turns the bird (the rotation precedes the target check).
**Outstanding Maestro steps:** none for wiring (no prefab or scene change). Real mouse / gamepad / two-peer pass still wanted. Compendium `docs/site/index.html` controls section needs a note (twin-stick aim, pad bindings, Quick Moves) and a republish by the main session.

---

## ✅ Phase 6 chunk 4 (2026-10-09, committed): Peck auto-chain, Auto-Peck, joystick dead zone + throw

EditMode **982/982** (971 baseline + 11 new in `PeckChainAndJoystickTests`; `Phase6Chunk2Tests` two source-guards updated for `TryActivate` now returning `bool`).
Live smoke (solo round, console clean): one manual Peck -> repeated pecks until cargo 14/14, then the chain ends; AutoPeck pref on + standing still by a pile -> pecking
starts with no press and chains; move input ends a chain and it does not restart. `Captures/phase6/live/autopeck_chain.png` shows the dashed ring on the Peck hex.
Driver: `tools/ui_capture/capture_phase6_chunk4.py`.

- **Peck auto-chain (`Gameplay/PeckChainRules.cs`, pure + `AbilityController.UpdatePeckChain`).** State authority only, from the networked input. A manual Peck that
  succeeds (and no move input) sets `[Networked] NetworkBool PeckChainActive`. Each tick `PeckChainRules.Decide` returns Idle / Wait / Fire / Stop with a reason; stop
  priority: match ended, dead, stunned (`ControlRules.CanCast`), knocked back (`ChickenController.KnockbackEventId` changed since the last chain tick; body pushes and the self-applied Feint impulse do not raise it), another move cast this tick, move input, cargo full, no pile with food in reach. Fire goes through the
  same `TryActivate` (cooldown, PeckAmount 3, animation, SFX unchanged). Never restarts by itself (Idle when inactive). `TryActivate` now returns `bool`; `_castSlotThisTick`
  distinguishes "another move cast". `DeactivateAll()` (match stop, death, reset, loadout swap, authority gain) also clears the chain. Bots have no input -> never chain.
  Cargo full -> `AudioRegistrySO.CargoFull` played locally on the input authority (nothing else played it; `ChickenVFX` only draws particles).
  A shove is not move input, but a landed knockback event does stop the chain (review fix).
- **HUD.** `UI/HexChainRing.cs` (Painter2D, same family as `HexDurationRing`): 18 cream dashes on a hexagon at radius 92, half a lap per second, static under Reduced Motion;
  `.cw-hex-chain` in TouchControls.uss; one per hex, shown only on the Peck slot while `PeckChainActive`. Per-peck feedback is the ordinary activation feedback.
- **Auto-Peck.** `PlayerPreferences.AutoPeckEnabled` (key `CluckWars.AutoPeck`, default OFF), carried as `InputButton.AutoPeck = 9` (appended; 10 of 32 bits) set every
  tick in `FusionNetworkService.OnInput`. Authority starts a peck when the bit is set, the bird has had no move input for `PeckChainRules.AutoPeckIdleSeconds` (0.18 s;
  accumulated per tick, a 0.17 s idle does not start, 0.18 does), a pile with food is in reach, hold not full, not stunned, Peck ready, no chain running, no other move
  this tick, not mid-aim, and no stealth move is running (Auto-Peck must not silently break an Invisibility). Casting another move resets the idle timer. Then it chains.
  Copy added (UI toggle is chunk 6): `settings.autoPeck` "Auto-Peck", `settings.autoPeck.desc` "Peck by yourself when you stand by a pile." (`UiKeys.SettingsAutoPeck[Desc]`).
- **Joystick (`Input/JoystickRules.cs`).** Dead zone 0.12 with a rescaled ramp (0 at the edge, 1 at full throw, direction kept) on the touch stick output; knob still follows
  the finger. Throw = 60 dp (`Screen.dpi`, fallback 160, converted into scaled-panel px) floored at the old 108 px, recomputed at touch-down. On a Pixel 9 that is ~141 panel px
  against the 140 px base radius. Floating origin was skipped (not small: the stick is a fixed UXML element with its own capture area).
- **Not changed:** BalanceOracle, PeckCooldown, PeckAmount, Peck lock 0.4 s, any ability value. **Maestro wiring:** none (no prefab/scene changes).

## ✅ Phase 6 chunk 3 (2026-10-09, committed): concurrent abilities, strongest-wins, stealth/Peck end on cast

EditMode **959/959** (932 baseline: `Phase6Chunk3Tests` new, 27 tests incl. 2 parametrised; `AbilityActivationRulesTests` / `Phase6Chunk2Tests` / `HudFeedbackStyleTests`
adjusted for the removed `otherAbilityActive` parameter and the retired HUD dim). Live smoke (solo round, Play mode, console clean): slots set to Invisibility / Speed
Burst / Ruffle / Egg Shell on the local bird; Invisibility cast -> opacity 0.2; Speed Burst cast -> Invisibility ended and `VisualOpacity` back to 1.0, speed 1.5;
Ruffle on top -> both active, speed still 1.5 (not 2.25), each with its own timer; Egg Shell on top -> lock true, three slots running; everything clean at expiry
(speed 1.0, opacity 1.0, lock false, no active slots).

- **Per-slot active state (`AbilityController`).** `ActiveSlot` / `ActivationTimer` / `ActiveAbility` / `ActiveRemaining01` are GONE. Networked: `byte ActiveMask`
  (bit i = slot i running) + `ActiveTimer0..3` + `int LastCastSlot` (set on every successful cast, just before `LastCastEventId` bumps). Query API:
  `IsSlotActive(slot)`, `ActiveRemaining01For(slot)`, `AnyAbilityActive`, `MostRecentActiveSlot` (derived from timers: smallest elapsed, no extra state),
  `LastCastAbility`. `Deactivate(slot)` removes that ability's own modifiers, releases its traversal hold, clears its bit and syncs; expiry runs per slot;
  match-stop / removal / death call `DeactivateAll()`. Re-casting a still-running slot stays refused (`IsSlotActive` counts as "cooling" in `EvaluateRefusalInternal`).
  Readers converted: ChickenVFX / HitFeedback / AbilityRangeIndicator -> `LastCastAbility`; ControlStateVFX buff ring -> `MostRecentActiveSlot` +
  `ActiveRemaining01For`; AbilityLabHud -> `LastCastSlot` and "any active" window; DebugHud lists every running slot; TouchControlsController already used `ActiveRemaining01For`.
- **No more "one ability at a time" for players.** `AbilityRefusalRules.Evaluate` and `AbilityHoldStateMachine.Decide` lost their `otherAbilityActive` parameter.
  `AbilityRefusal.OtherAbilityActive` stays in the enum (byte numbering) but is never produced; `HexAlphaOtherActive`, `HudFeedbackStyle.HexOtherActiveClass`, its HexClass arm,
  the TouchControls arm and the `.cw-hex--other-active` USS rule are deleted. (`AbilityPreviewRules.IsRealRefusal` still lists the retired value; unreachable.)
  `BotTryActivate` still refuses while `AnyAbilityActive` -> no bot behaviour change.
- **Strongest-wins resolver: `Gameplay/AbilityEffectStack.cs` (pure, new).** One per `ChickenController.Effects`; keyed by ability slot (`AbilityContext.Slot`, set around
  every OnActivate / OnDeactivate). Kinds: speed boost (max of >1) x speed penalty (min of <1), opacity min, movement lock any, deposit max, steal-back any / max amount,
  aura any (lowest factor + its radius). `ChickenController.MoveSpeedMultiplier / DepositRateMultiplier / MovementLocked / StealBackAmount` are now resolved getters;
  the networked `VisualOpacity`, `StealBackActive` (and, until WP4 removed them, `AuraSlowActive/Factor/Radius`) are mirrored by `SyncAbilityEffects()` (state authority, writes only on change; called after
  every activate / deactivate and by `RPC_ResetControlStates`, which also `Effects.Clear()`s). Converted writers: SpeedBurst, Ruffle, TurtleMode, Shadowstep, RollPush,
  EggShell, Peck, Invisibility, SmokeRoost, QuickDrop, SpineCoat, FeatherAura (`NoAbilityWritesAResolvedEffectProperty_Directly` guards it). Immovable: `GrantControlImmunity`
  keeps the later expiry (`ControlImmunityRules.ShouldReplace`). Traversal: `ChickenTraversal.Begin(tier, holder)` / `End(holder)` with pure `TraversalHolders`;
  highest tier by `TraversalRules.Rank` (Barge < Vault < Blink, NOT enum order), End only when the last holder ends (a holder that never began is ignored; `Abort` clears all).
  Underdog Surge and the victim-side slow are untouched. Non-ability writers found: only `RPC_ResetControlStates` (handled) and the Lab dummy's own
  `StealBackActive = false` (a different chicken, left alone and harmless: sync re-derives it from its empty stack).
- **Stealth + Peck end on cast.** `AbilityBaseSO.IsStealth` (Invisibility, Smoke Roost) and `EndsOnNextMove` (= `IsStealth`, plus Peck overrides it). In `TryActivate`, after
  `CanActivate` and below the fizzle return, `EndStealthAndPeckForCast(slot)` deactivates every other running slot with `EndsOnNextMove`, then the new cast runs (a Smoke Roost
  cast during Invisibility fades again; its zone persists). Fizzle / refusal / failed CanActivate / hold / preview never reach it. Mark/Kill needs no special case: both its Mark and Kill presses arrive through
  `MarkKillAbilitySO.OnActivate`, i.e. through `TryActivate`, so the execute counts as a move.
- **Copy.** " Using a move breaks it." appended to the `Description` of `Invisibility.asset` and `SmokeRoost.asset` (<= 110 chars, test-enforced) and to the two `desc:` strings in
  `docs/site/index.html` (site NOT republished to the Artifact URL yet).
- **Outstanding / for Maestro.** The documented decision that speed boost and self-slow are different kinds (Turtle 0.25 x Roll 2.0 = 0.5) is implemented as specified; no value changed.
  No prefab / scene wiring. New files: `AbilityEffectStack.cs`, `Phase6Chunk3Tests.cs` (+ metas).
- **Review fixes (2026-10-09, uncommitted).** EditMode **971/971**; live smoke (solo round, console clean): Invisibility cast -> opacity 0.2, then Speed Burst cast -> Invisibility ended (opacity 1.0, speed 1.5, slot 1 active); a loadout swap on the live chicken (`SetSlots`) -> speed 1.0, no active slots.
  - **H1.** `Deactivate(slot)` now ALWAYS runs `Effects.RemoveSource(slot)` and `Traversal.End(slot)` after `OnDeactivate`, even if the ability leaked or threw (`AbilityRunRules.ReleaseSlot`, try/finally). `SetSlots` calls `DeactivateAll()` first on a spawned state-authority chicken, while the slots still hold the old assets.
  - **M1.** `ChickenTraversal.End`: when the top holder ends and a lower one remains, ignored colliders the new tier cannot clear are restored unless the caster overlaps them (kept for unstick). Rule = `TraversalRules.KeepsIgnoreAfterDowngrade` (pure, tested).
  - **M2.** `VisualOpacity`, `StealBackActive`, `AuraSlow*` are `{ get; private set; }`; `AbilityLabDummy` no longer writes `StealBackActive` (the reset clears the stack). `SyncAbilityEffects()` also runs at the top of `ChickenController.FixedUpdateNetwork` on the authority (change-gated writes); the explicit syncs stay. Authority migration: `AbilityController.OnAuthorityGained` (edge-detected on `HasStateAuthority` in FUN) ends whatever `ActiveMask` says runs and scrubs every slot's modifiers / traversal hold (running abilities lose their remaining time; chosen as simplest correct).
  - **M3.** `RPC_ResetControlStates` first calls authority-only `AbilityController.EndAllForReset()` (-> `DeactivateAll()`), then `Traversal.Abort()` and `Effects.Clear()` as backstop.
  - **M4.** New pure `Gameplay/AbilityRunRules.cs` (+ meta): mask arithmetic, `ExpiredMask`, `EndedByCast`, `MostRecent`, `ReleaseSlot`; the controller routes expiry, stealth/Peck break, `MostRecentActiveSlot` and teardown through it. Tests: real coexistence over every ordered pair of shipped abilities, expiry order with a fake clock, stealth break, MostRecent, `ReleaseSlot` (matching `OnDeactivate`, leaky ability, throwing ability, death -> empty stack), downgrade rule, negative-source Set*. The direct-writer scan and the `Substring(…,1400)` pin are gone (private setters / get-only properties make the compiler enforce it); the two `ActiveMask = ...` source pins now match `AbilityRunRules.Begin`.
  - **L1.** The expire sound plays only on natural expiry (`Deactivate(slot, natural: true)` from the timer loop) and only for a human-driven chicken (`PlayLocalSfx`). **L2.** `AbilityContext.Slot` is reset to -1 after `OnActivate` / `OnDeactivate`; `AbilityEffectStack.Set*` with source < 0 logs an `ILogService` Error (`Effects.Log`, wired in `ChickenController.Spawned`) and does nothing. **L3.** `LastCastSlot` has a private setter (kept `int`: Fusion `sbyte` support not worth the risk). **L4.** `AbilityLabHud` tracks the active window per slot; label is now "Last ended active window". **L5.** `docs/ARCHITECTURE.md` notes the unsynced authority-side stack / holders and the Server Mode caveat.
  - **Nits.** Stale `ActiveSlot` / `ActivationTimer` comments fixed (AbilityBaseSO, AbilityContext, Doppelganger, ChickenVFX, AbilityRangeIndicator, ControlStateVFX, HitFeedback, CONVENTIONS, ARCHITECTURE); `AbilityPreviewRules.IsRealRefusal` keeps `OtherAbilityActive` classified, comment says retired / unreachable. New file: `AbilityRunRules.cs` (+ meta).

---

## ✅ Phase 6 chunk 2 (2026-10-08, committed): fizzle, edge-band cancel, KB/M cancel + slot switching

EditMode **932/932** (900 + 32: `Phase6Chunk2Tests` new; `AbilityActivationRulesTests` "pending hold ignores presses on other slots" rewritten as
the switch test + a dead-slot variant; `ServicesAndInputTests.FakeInput` implements the new interface member). Capture tool:
`tools/ui_capture/capture_phase6_chunk2.py <dir>` -> `Captures/phase6/live/fizzle.png`, `cancel_armed.png` (git-excluded). The Editor runs at a few fps
in the background, so the real 0.3 s flash is over before a shot can land: `fizzle.png` is the HUD forced into its t = 0 flash frame (reflection), after a
real hold + release with nobody in range was verified live (re-arm running, cooldown 0, nothing active). `cancel_armed.png` uses the HUD's own armed state.

- **Fizzle (A3).** `AbilityFizzleRules.IsFizzle(refusal)` = the `NoTarget` refusal (`IsUsable` false for lack of a target: RequiresEnemyInRange moves, Peck with
  no pile). Every release path (hold -> Fire from charging or pending, and the idle sub-tick press -> Fire) ends in `AbilityController.TryActivate`, so one
  branch classifies all of them; Cooldown / Stunned / SlotUnavailable / OtherAbilityActive / `CanActivate` failures keep the plain denied bump. The fizzle branch
  returns BEFORE `ActiveSlot` / cooldown are set: no effect, no cooldown, not "a move used". **Hook for chunk 3:** stealth-ending on cast must live below that
  return in `TryActivate` (a comment marks it). One-shot `TryConsumeFizzle(out slot)` beside `TryConsumeDeniedPress`.
- **Re-arm 0.4 s.** `AbilityFizzleRules.RearmSeconds`; per-slot `_rearmRemaining` scratch on the state authority (not networked, not a cooldown, cooldown visuals
  untouched). `CanBeginCharge` is false while rearming (so a held rearming slot is "dead", no spam) AND `TryActivate` refuses first (covers the tap path); the
  local preview also skips a rearming slot.
- **Fizzle feedback (local only).** `TouchControlsController.PollDeniedPress` also consumes the fizzle: existing bump + a 0.3 s slash flash (cream bar, ink
  border, built in code, `.cw-hex-flash-slash`) + the `Fx_Whiff.png` puff (`.cw-hex-puff`, scale 0.6 -> 1.35 and fade; alpha-only under Reduced Motion) +
  `AbilityFizzle` sound (0.55). Timers use unscaled time. The sound is played by `AbilityController` only for a human-driven chicken (`HasInputAuthority`, not `IsBot`).
- **Audio.** `AudioRegistrySO.AbilityFizzle` / `AbilityCancel` (wired in `AudioRegistry.asset`), clips `Assets/_Game/Audio/Abilities/ability_fizzle.wav`
  (airy "pfft", 120 ms) and `ability_cancel.wav` (low tick, 60 ms), synthesised by the menu generator (`tools/audio/menu/synth.py` gained `ability_fizzle` /
  `ability_cancel` and writes them to `Audio/Abilities`, not `Audio/UI`: `UiAudioTests` requires every WAV in `Audio/UI` to be a UI cue). `ProceduralAudioBank`
  has fallbacks. Volumes in `FeedbackTuning.FizzleSfxVolume` / `CancelSfxVolume`.
- **Edge-band cancel (A4).** The radial `OnHexMove` drag-cancel and `FeedbackTuning.DragCancelDistancePx` are GONE. Pure `Input/HoldCancelRules`: arm within 20 dp
  of any PHYSICAL screen edge, disarm beyond 28 dp (hysteresis), dp = px / (dpi / 160), dpi <= 1 falls back to 160. `OnHexMove` converts the panel position back to
  screen pixels (`_root.worldBound` ratio) and updates per-slot `_cancelArmed` / `_armedEdge`. Release funnels through one `EndHexPointer(slot, HexPointerEnd, id)`:
  `HoldCancelRules.ResolveRelease` = Up fires unless armed; `PointerCancelEvent` (newly registered) and `PointerCaptureOutEvent` ALWAYS cancel. State is settled before
  the capture is released so the capture-out event the release raises finds the slot idle. While armed: cream X over the held hex (`.cw-hex-x`), the telegraph goes
  grey + dashed (`IInputProvider.IsAbilityCancelArmed()`, level-triggered; Composite ORs; Touch reads the HUD; Keyboard false; no networked state), and a ~4 dp
  cream-85%-on-ink glow strip on the approached edge (`#EdgeGlow{Left,Right,Top,Bottom}` in `TouchControls.uxml`). **Chunk 6 haptic tick:** `OnCancelArmed(slot)`
  in `TouchControlsController` is the empty, named call site. A deliberate cancel plays `AbilityCancel` (from `AbilityController`, so touch, Esc and RMB share it).
- **KB/M (A4).** `KeyboardInputProvider.GetAbilityCancelPressed` = Esc OR right mouse button (read there; `GetBackPressed` stays Esc-only). A cancel with the key still
  down used to re-arm a pending hold on the next tick (release would then fire); now the cancelled slot is SUPPRESSED until its hold bit is seen low
  (`AbilityHoldStateMachine.ApplySuppression`, run on the controller's per-tick scratch before `Decide`).
- **Slot switching (A4), in the pure state machine** so it covers keyboard, gamepad and multi-touch: while pending or charging, a fresh press on another slot that can
  begin a hold returns `ChargeAction.SwitchHold` (`Slot` = new, `FromSlot` = old). A release of the current slot wins the tick; the switch outranks threshold
  promotion; a dead slot (cooling, rearming) never steals the gesture. The controller drops the old gesture (no fire, no cooldown), starts the new pending hold the
  same tick and suppresses the old slot until released. Idle keeps "lowest held slot claims the tick". The local preview ignores suppressed / rearming slots.
- **Not done / notes.** Haptic tick (chunk 6). No on-device check of the dp conversion: the Editor reports `Screen.dpi` differently from a phone, the pure function is
  tested at 420 dpi and with the fallback; verify the 20 dp band feels right on the Pixel 9. The `.cw-hex--held` glow strip ink line is 3 px on the inner side (1 px of it
  survives the 808 px screenshot downscale). The gamepad B cancel is chunk A8.
- **No prefab wiring needed** (all new HUD elements are built in code or live in `TouchControls.uxml`; `AudioRegistry.asset` is already updated).

---

## ✅ Phase 6 chunk 1 (2026-10-08, committed, EditMode 900/900 re-run on the final code): touch-hex states, instant local preview, "no target is not illegal", stronger guides

EditMode **900/900** (873 + 27: `AbilityPreviewRulesTests` new; `AbilitySlotOverlayTests`, `HudFeedbackStyleTests`, `PlayerPaletteTests` updated). Capture tool:
`tools/ui_capture/capture_phase6_hud.py <dir> [slot]` (solo match, simulates a hold through `TouchControlsController._held`, teleports a rival into range);
shots in `Captures/phase6/live/` (git-excluded).

- **Resting hex.** The `.cw-hex` element is now the 3 px INK RIM (hex sprite tinted ink, cream while held); the category colour lives on a new
  inset `#Fill{n}` child (first child). Cooldown / drain clips are inset to match. "No target in range" is no longer a refusal: no slash, no
  half-faded icon, full category hue, opaque (`HudFeedbackStyle.HexClass/CenterMark(NoTarget)` return none; the `StateRing*` elements,
  `.cw-hex--no-target` rules, `HexNoTargetClass`, `HexCenterMark.NoTarget`, `NoTargetGlyph`, `AbilityPalette.Idle` are deleted).
- **In-range pip** (`#Pip{n}`, gold #f5c842, 28 px disc incl. 3 px ink ring = ~12 dp, bottom-centre). Visible iff `AbilityPreviewRules.InRangePipVisible(hot, onCooldown)`.
  "Hot" is `AbilitySlotOverlay.IsHot(slot)` on the local chicken, the same 10 Hz verdict that brightens the ground guide; the scan now keeps
  running when the player turns the range guides off. 0.2 s scale pop (`FeedbackTuning.HexPipPopSeconds/Scale`), none under Reduced Motion.
- **Held hex.** `TouchControlsController.RefreshHeldVisuals` (called from the pointer handlers, so the press frame): held hex scale 1.12 + cream
  rim, others opacity 0.6, 60 ms ease-out transition declared at bind from `FeedbackTuning.HexHeld*`.
- **Active ring.** `UI/HexDurationRing` (Painter2D hexagon, drains clockwise from the top) on every hex, driven by the new
  `AbilityController.IsSlotActive(slot)` / `ActiveRemaining01For(slot)` (single `ActiveSlot` underneath; chunk 3 changes only those two).
  The older top-down accent drain clip is still drawn (as shipped); chunk 3 may retire it.
- **Instant local preview.** `AbilityTelegraph` self-injects `IInputProvider` and previews the lowest held slot from the press frame
  (`AbilityPreviewRules.SelectLocalPreviewSlot`: lowest held slot claims the gesture, no fall-through to a higher slot when it is
  unavailable, matching `AbilityHoldStateMachine`). The networked `ChargingSlot` is only the fallback and still drives the rival-visible
  wind-up + movement lock at 125 ms. `AbilityTelegraph.LocalAimedSlot` is what `AbilitySlotOverlay` hides while aiming.
- **NoTarget is not illegal.** `UpdateIllegalWash` washes only `AbilityPreviewRules.IsRealRefusal` (Stunned, Cooldown, SlotUnavailable,
  OtherAbilityActive). NoTarget = the cream dashed ribbon (`Fx_DashedRing.png` on the shape LineRenderer, `LineTextureMode.Tile`, material
  built in code); back to the accent line the moment a rival is in the shape. FeedbackTuning contract: never-valid-yet = dashed cream,
  became-invalid = `IllegalCastTintColor` wash (comments fixed).
- **Range guides.** width 0.035 -> 0.06, alpha ready 0.45 / hot 0.70 / cooldown 0.18 / suppressed 0.12, plus an ink under-stroke line per
  slot (`AbilitySlotOverlay{n}Ink`, 2x width, alpha 0.35, sortingOrder -1). `FeedbackTuning.TelegraphShapeLineWidth` (0.11) is the new
  home of the telegraph width constant.
- **Invisible caster.** `ControlStateVFX.UpdateWindupGlow` hides the rival-visible wind-up glow while `VisualOpacity` is in (0, 0.99).
- **Import settings.** `UiSpriteImportSettings` (v4) carves out `Fx/Fx_DashedRing` (Default texture, wrap U Repeat / V Clamp, mipmaps, 256 px);
  `Fx_Whiff` is a Single sprite, 100 PPU (already the postprocessor's default; used in chunk 2).
- **Maestro / prefab wiring done in the repo:** `Chicken.prefab` -> `AbilityTelegraph._dashedRingTexture` = `Fx_DashedRing.png` (test-guarded;
  unwired = solid cream fallback + one `ILogService` error).

---

## ✅ Menu UI overhaul — Phase 5 COMPLETE (2026-10-08): all 17 round-2 re-audit findings fixed

Commits on develop: b92b536 / 08034ef chunk 1 (3, 4, 11, 13), 6a27ef7 menu audio generators, dea91c8 / 6b67e03 chunk 2 (2, 12, 14,
decision 3), 1b6af39 Host GameManager spawn fix, dbf1f1c / 767f4ad chunk 3 (1, 5, 9, 15), dbf4c5d / 4dcab1b chunk 4 (6, 17),
f8912f8 / 947f659 chunk 5 (7, 10, 16 + leftovers). Finding 8 (icons) = 07f7504. EditMode **873/873**.
Captures (git-excluded): `Captures/phase5/{static,live,postmatch,extra}`. Compendium edited (comeback box, Hoarder text), **not republished**.
Round-2 decisions + new rules recorded in `docs/superpowers/specs/2026-10-06-menu-ui-overhaul.md` (Phase 5).
Open: Join not run live (needs a second client); Android soft-keyboard Done -> Enter, safe-area notch and touch on the Pixel 9;
"Waiting for {name}" + host-left notice only unit-tested (need Host + Join); idle HUD hexes may read muted over the arena (Maestro to judge).


## 🔧 Menu UI overhaul — Phase 5 chunk 5 (2026-10-08, uncommitted, in review): round-2 findings 7, 16, 10 + leftovers

EditMode **873/873** (864 + 9: `MenuPhase5Chunk5Tests` new; `MenuPhase4Tests` doorway test rewritten for the new slot, join-gate
test now targets `JoinCodeEntry`). Captures (git-excluded): `Captures/phase5/static/` (all screens x desktop/phone/tablet, plus
`06c_lobby_join_partial__phone`, `06d_lobby_join_complete__phone`), `Captures/phase5/live/`, `Captures/phase5/extra/`
`mp_waiting_room{,_longcode}__{desktop,phone}.png`, `host_hud__{desktop,phone}.png`. `capture_phase5_extra.py host` now also
forces a 12-letter invite code and STARTs from the waiting room to shoot the HUD. No prefab / scene wiring.

- **Finding 7 — GEAR UP doorway bird.** `#GearChicken` moved out of the page root into a new `#GearDoorway` slot between the slot
  row and the deck (`CharacterSelect.uxml`); the deck keeps its natural height (`.cw-deck` grow 0 / shrink 0) and the doorway takes
  the rest (`.cw-gear-doorway`), so the bird stands whole on the deck's top edge and no card covers it. `UI/GearDoorway.Fits`
  (>= 110 panel pt) hides it (`.cw-gear-chicken--nofit`) when the slot is too short: measured 250 pt desktop (big bird), 120 pt 20:9
  phone (small whole bird), 76 pt 4:3 tablet (hidden: the class cards wrap to two lines there). The old absolute placement,
  `.layout--narrow` hide and the `--live` lift are gone.
- **Finding 16 — PICK hero.** Light + bale + bird grouped in `#HeroFigure` (550 pt block) and centred vertically in the stage
  (`justify-content: center`; 0.9x on 4:3). The flat pink wash is now a painted backdrop: `Bg_Loadout` (barn interior, cropped to
  its sunlit doorway behind the bird) multiplied by a pale class tint, glow tinted near-white; live clear colour follows the glow.
- **Finding 10 — THE COOP bar + join.** `CoopBottom` gets `.cw-coop-bottom--centred` (menu only; the waiting room keeps the plain
  bar): equal side columns, so READY! and the join card sit on the page centre (desktop card 652..1268 of 1920). Phone: lower entry +
  20 pt bar padding (card ends ~35 px above the bottom, was 9); 4:3: narrower entry so it clears JOIN MATCH. `UI/JoinCodeEntry`
  (Empty / Partial / Complete) drives the pill: "Need a code" / "Keep typing…" (`lobby.status.keepTyping`, new) / "Ready to join";
  `MenuUiController.IsJoinCodeComplete` moved there. Enter / KeypadEnter in `LobbyJoinField` calls `OnStartMatch` only when the
  code is whole. The guest's local seat was already neutral (no P#, grey pedestal; chunk 3) — verified in the captures.
- **Leftover — invite-code tiles.** `UI/CodeTileFit` (both the menu host card and the waiting room): fixed-width tiles sized from the
  font; on layout the row shrinks the font to fit what the bar leaves it, else wraps to two lines at <= 36 pt. Unchanged codes are
  not rebuilt on the waiting room's poll. Verified: 9-letter "cluck-lan" and a forced 12-letter code, desktop + phone.
- **Leftover — HUD rows for unclaimed corners.** `MatchStandings.Listed(hasChicken, total)` (shared with post-match):
  `MatchHudController.RefreshScores` skips corners with no chicken and no food. 1-player host session: only row 0 shows.
- **Not verified:** keyboard Done on a real Android soft keyboard (Enter is handled on the field's KeyDownEvent; whether the Android
  IME's Done reaches UI Toolkit as Return needs the Pixel 9). `Assets/Resources/PanelSettings.asset` shows a modified clear colour
  left by `capture_phase5_extra.py` (its `Setup` sets `colorClearValue`, `Restore` does not reset it) — not part of this chunk; revert
  it before committing unless intended.

---

## ✅ Menu UI overhaul — Phase 5 chunk 4 (2026-10-08, committed dbf4c5d, verified in the Editor): round-2 findings 6, 17

**Verified after the Editor restart:** static + live post-match captures re-run (`Captures/phase5/postmatch/`): the standings board now ends inside the
screen at every size (MeRight 112..968 px at 1920x1080; actions on the wood), live 3D podium with the crown on the Head bone, 2-player podium
centred. Real 45 s solo round won by DashFox while the local bird idled: `postmatch/solo_cpu_win_real.png` ("You · 2nd" chip, the three
0-food birds share 2nd). `capture_phase5_extra.py cpuwin` reproduces it.

EditMode **864/864** (848 + 16: `PodiumLayoutTests` new (11), `MatchStandingsTests` +5; existing podium tests now pin the tier classes).
Captures (git-excluded): `Captures/phase5/postmatch/postmatch__{static,live}__{human,cpu,tie,allzero,nowin,two}__{desktop,phone,tablet}.png` + `solo_cpu_win_real.png` (a real idle 45 s solo match: DashFox wins, "You · 4th"). Live stage leak check clean (cams/RTs back to 1/0 after every PLAY AGAIN; the draw disposes the stage).
`capture_postmatch.py` gained `tie` + `allzero` rounds (and `PM_ROUNDS` / `PM_RECTS` env switches). No prefab / scene wiring.

- **Finding 6 — post-match edge cases.** `UI/MatchStandings`: `Score` (shown = floored food), `Ranked` sorts by the shown
  score, `Places` (competition ranking 1,1,3), `IsDraw` (every shown score 0), `Ordinal` (shared hud.rank.*; the HUD's
  private copy is gone), `YouPlaceChip`. **Tie rule:** step height + medal follow the shared place (`cw-me-pod--tier-N`,
  set in C#), so tied birds stand level; GameManager's declared winner (its kills/corner tie-break) still takes the centre
  step and the crown. **Draw:** nobody banked -> "EMPTY NESTS!" (`postmatch.draw`) + "No winner this round.", no podium /
  crown / celebration, plain medals without numbers, the board still lists everyone. **Winner 1.25x:** `UI/PodiumLayout`
  evens out the three drawn squares and scales the winner exactly 1.25x (USS scale from the feet; the live stage texture
  is sized for it, `MenuChickenStage.SetRenderScale`). **Crown on a head anchor:** placed every frame from
  `MenuChickenStage.TryGetHeadAnchor` (the rig's Head bone projected through the slot camera) or, static, from the
  per-class comb position measured from `Hero_<cls>_cheer.png` (a test re-measures the PNGs). **"You · 2nd" chip**
  (`postmatch.youPlace`, gold YOU-mark pill) under the winner's class when someone else won. **2-player podium centred**
  (empty steps are `display: none`). **Standings board sized to its rows** (`align-self: center`, the flex spacer removed).
- **Finding 17 — leftovers.** Deleted the unused `Art/UI/Icons/{Crown,Medal_1,Medal_2,Medal_3}.png` (+ .meta): each GUID
  appeared only in its own .meta across Assets/ProjectSettings/Packages. Post-match feathers are two-tone: a cream body over a
  slightly larger warm-amber copy (`MatchCelebration.FeatherRim` #e89a3c, `.cw-fx-feather__body` scale 0.86).

---

## ✅ Menu UI overhaul — Phase 5 chunk 3 (2026-10-08, committed dbf1f1c): round-2 findings 1, 5, 9, 15

EditMode **848/848** (828 + 20: `PlayerPaletteTests` new, `AbilityPaletteTests` +4, safe-area +4 in `MatchStandingsTests`).
Captures (git-excluded): `Captures/phase5/{static,live,postmatch,postmatch_rowfix}`, `Captures/phase5/extra/solo_hud.png` (+ `solo_hud_forced_inset120.png`,
`solo_lobby_gameview.png`). No prefab / scene wiring.

- **Finding 1 — one player colour, keyed by spawn corner.** `UI/PlayerPalette` (`ForCorner`, `Neutral`, YOU-mark colours) is the only
  definition; the six copies (menu, overlays, HUD, nameplate, world bars, PlayerBase) and the unused `--cw-player-N` USS tokens (and their
  generator lines) are gone. `PlayerPaletteTests.NoOtherFile_DefinesItsOwnCopyOfThePlayerColours` scans every .cs/.uss/.uxml for the hex,
  float-triple or token spelling. **Corners are known in the menu:** `Gameplay/CornerAssignment` (Permutation / SeedFor /
  LobbySeatCorner) is used by both `MatchBootstrapper` and THE COOP. Solo: the menu rolls `ISessionSelectionService.SoloCornerSeed` each
  time the Coop opens (seat 0 = You = slot 0, bots = slots 1..3 in seat order, as the spawner does). Host: seeded by the join code once
  `CreateLobbyAsync` returns (seats repaint then; open seats show the corner the n-th joiner gets in a fresh session). Join: unknown
  before joining, so neutral seats, no P#, "WAITING FOR A PLAYER". P# on the seats is now P{corner+1} (same as in-match). Verified live:
  lobby You=P4 → match local @corner 3, every bot seat = its spawned corner. **YOU mark:** the local name as a gold pill with ink text
  (`YouMark.uss`, `Label.cw-you-mark`) on the Coop seat, the waiting room seat, the HUD row, the podium and the standings row; the
  in-world nameplate draws the same pill (procedural 9-sliced sprite behind the TextMesh). `ColorSchemeSO.AbilityNormal` (a P2-blue copy)
  removed; `MatchBootstrapper.SessionNameSeed` moved to `CornerAssignment` (MapGenerator keeps its copy, contract test updated).
- **Finding 5 — HUD.** Leaderboard names cream (`.cw-lb-name`, ~13:1; test parses the USS and checks the panel over white), player colour
  only on the dot + bar, local row = player-colour edge + YOU mark (no colour wash). `SafeAreaPadding` on `#TopBarRoot` (padding) and on
  two new full-screen zones in TouchControls.uxml, `#JoystickRoot` / `#AbilityRoot` (new `SafeAreaPadding.Edge.Offsets`: absolute
  children are not moved by padding). Hexes take `AbilityPalette.HexColor` (category) instead of `AccentColor`; the "no target in
  range" state (most of a match — that was the grey) is now the category hue at 70% over ink (`AbilityPalette.Idle`) + the ⃠ mark.
- **Finding 9 — colour blindness.** Defense `#5f8a2c` → `#30460c` (cream label 9.6:1, was ink 4.65:1). Shape marks on every ability icon
  (menu) and HUD hex: Steal diamond, Control circle, Defense square, Utility plus (`UI/CategoryMark` + `CategoryMark.uss`; perks get none).
  `AbilityPaletteTests`: Machado 2009 deuteranopia + protanopia simulation, every category pair ≥ 8 dE00
  (`AbilityPalette.MinColourBlindDeltaE`; weakest now Steal/Defense 8.5 protan, Control/Utility 10.1 deutan; the old Steal/Defense was 4.7
  deutan — a test reproduces it). Existing ≥15 vs players / ≥25 between categories / AA rules still green.
- **Finding 15 — safe area.** Landscape-left, landscape-right and top-cutout cases; `MenuUiController.ApplySafeArea` deleted, the menu
  page host uses `SafeAreaPadding` (guard test).
- Compendium: player colours unchanged, category colours not shown there — no edit. `docs/ART.md` player-colour / hex sections updated.
- **Not verified:** a real device notch (Editor safe area is full-screen; zones verified by forcing 120 px offsets live), host-mode seat
  colours with a real join code (unit-tested), the multiplayer waiting room YOU mark (code path shared with solo seats).

---

## 🔧 Menu UI overhaul — Phase 5 chunk 2 (2026-10-08, uncommitted, in review): round-2 findings 2, 12, 14 + decision 3

EditMode **820/820** (805 + 15 in `WaitingRoomAndSessionEndTests`; 828 after the host-race fix below). Captures (git-excluded) in `Captures/phase5/extra/`:
`solo_playagain_getready.png`, `mp_waiting_room__{desktop,phone}.png` (real Host session in the Editor), `session_end__{desktop,phone}.png`
(forced PhotonCloudTimeout). Re-run with `python tools/ui_capture/capture_phase5_extra.py <dir> [solo|host|all]`. No prefab / scene wiring.

- **Decision 3 — solo PLAY AGAIN goes straight to GET READY.** `MatchFlowRules.StateAfterPlayAgain(solo)`; `GameManager.RequestPlayAgain`
  resets the world and then calls `BeginStarting` in `GameMode.Single` (same settle + 3-2-1 as every round). Multiplayer stays in the waiting
  room. `capture_postmatch.py` / `intro_probe.py` no longer press the in-match START after a solo PLAY AGAIN.
- **Finding 2 — waiting room rebuilt on THE COOP.** `MatchOverlays.uxml #LobbyOverlay` attaches `CluckWarsTheme.uss` to that element only
  (a scoped `<Style>`: the post-match screen keeps `MatchOverlays.uss` alone), so it uses the Coop's own `.cw-seat` lineup, rule chips, bottom
  bar and `cw-btn` planks. The old `.cw-lob-*` / `.cw-player-*` styles are deleted. Seats are built once (`BuildSeats`) and filled per
  corner (`RefreshSeats`): "You" / CPU name / P{n}, HOST only on the master's human seat and never in solo (`WaitingRoomRules.ShowHostTag`),
  "{CLASS} · {role}" (`MatchStandings.ClassRoleLine`), READY ink on gold (10.6:1; was 3.0:1). The "{n}/4" counter counts READY seats
  (`WaitingRoomRules.ReadyCount`; it used to count connected players, which gave 1/4 with four READY cards). New exits: LEAVE
  (same path as BACK TO LOBBY, back cue), CHANGE BIRD (new one-shot `ISessionSelectionService.OpenClassSelectOnMenuLoad` →
  `MenuLanding.ClassSelect` → the menu opens PICK YOUR BIRD), Esc / Android back = LEAVE (`IInputProvider.GetBackPressed`, polled only
  while the room is shown). Seat colours still come from `MatchOverlaysController.ColorForCorner` (chunk 3 swaps it in one place).
- **Finding 12 — session end.** `UI/SessionEndCopy` maps every `ShutdownReason` to an in-voice UiText line (host left, lost signal, coop
  full, barn packed, not found, door would not open, version mismatch, coop closed, generic); the headline is COOP CLOSED, or MATCH OVER
  only when the round had ended before the session closed. `session.reason` ("{reason}") is deleted.
- **Finding 14 — copy.** The Hoarder asset description is now exactly its template output ("Carries at least 40 food.", test-pinned to
  `PerkDetail`; compendium edited, **not republished**). Lobby errors are in voice. The cooldown badge reads SHORT / MEDIUM RECHARGE (the
  fonts have no ⟳ glyph). HUD top bar placeholders are `@hud.rank.N` / `@hud.timer.none` or blank (rows are hidden until ranked), and
  `MatchHudController` resolves them. Unused `lobby.players` / `lobby.classPerk` keys are removed.
- **Host start race — FIXED (2026-10-08).** Root cause: Fusion reports `IsRunning` + `IsSharedModeMasterClient` ~0.1 s before
  `StartGame` returns; `MatchBootstrapper.Update`'s promotion poll spawned the GameManager in that window, `Runner.Spawn` threw a
  NullReferenceException inside Fusion (`SpawnInternal`) and left a never-spawned manager that then blocked the real spawn.
  Fix: new `INetworkService.IsReady` (StartGame OK until shutdown) gates every GameManager spawn and the promotion poll;
  `MatchFlowRules.ShouldSpawnManager` / `IsMasterPromotion` (the first master observation is not a promotion); a never-spawned
  instance is destroyed with a Warn instead of blocking. `ManagerSpawnRulesTests` (+8, EditMode **828/828**); the capture
  script's `RespawnDeadManager` workaround is gone. Live: Host waiting room -> START -> Active (Starting 0.72 s), Solo unchanged
  (`Captures/phase5/extra/host_waiting_room_live.png`, `host_match_running.png`, `solo_match_running.png`).

---

## 🔧 Menu UI overhaul — Phase 5 chunk 1 (2026-10-08, uncommitted, in review): round-2 findings 3, 4, 11, 13

EditMode **805/805** (baseline 794). Verified live with `tools/ui_capture/intro_probe.py Captures/phase5/extra --item4`
(captures + `intro_item4_log.txt` there, git-excluded). No prefab / scene wiring for Maestro.

- **Finding 3 / decision 2 — comeback event in the last 10 s.** `MatchConfigSO.ComebackEventSecondsLeft` (= 10 in
  MatchConfig.asset; 0 disables) replaces the hard-coded `60f`; rule in `ComebackEventTiming.ShouldFire` (MatchFlowRules.cs),
  `GameManager.TriggerComebackEvent` (renamed). Live: fired at 10.000 s left. Banner (`MatchHud`, legacy UGUI island): opaque ink
  plate + gold rules + ink-outlined two lines "FINAL {n}!" / "{EVENT}!", anchored bottom-centre in the lower third (clear of the
  leaderboard column, timer, nameplate, joystick and hexes; first try at the top overlapped the leaderboard). The never-rendering
  `SDFImageEffect.cs` + `Shaders/UI/SDFUI.shader` were deleted (no GUID / shader-name references left). GDD §2 + compendium §02
  describe the event now — **compendium edited, not republished**.
- **Finding 4 / decision 4 — music + one GO.** `AudioRegistry.MatchMusic` = `match_loop.wav`, new `MatchMusicIntense` =
  `match_loop_intense.wav` (crossfaded 1 s at the same `timeSamples` on `MatchAudioCueTracker.Cue.Intensify`, once per round).
  `IAudioService.SetMusicLevel` / `CrossfadeMusic` (Unity + Null). Menu loop ducks to 0.35 under GET READY
  (`MenuAudio.DuckMenuMusicForMatch`); GameManager plays no SFX at GO (the overlay's `CountdownGo` is the one GO sound; source
  guard test). Import: `match_loop*` = Vorbis q0.70 Compressed In Memory (importer v3). **Seam measured** (Vorbis decoded via a
  throwaway Decompress-On-Load copy): both loops 1,440,000 samples = WAV frames; no leading silence (first audible frame 0, head
  matches the source within 0.002); seam jump 0.0008 / 0.0062 vs mean step 0.0127 / 0.0153. Vorbis kept.
- **Finding 11 — GET READY.** One shared card style `Assets/UI/Styles/GetReadyCard.uss` for `Lobby.uxml #GetReadyCard` and
  `MatchOverlays.uxml #IntroGetReady` (old `#IntroRibbon` removed). `MatchOverlaysController.RefreshIntro` shows it only pre-intro and
  hides it on the first digit. `IntroArmGate.MinShowSeconds` 0.7 (first frame's delta not counted: it is spent before the card
  is drawn). Live: 1.09 s first round, 0.72 s PLAY AGAIN (was 0.42 s), 3/2/1/GO 1.00 s each.
- **Finding 13 — per-peer start gate.** Every peer runs `SettleTracker` (own chicken + 0.4 s smooth frames) and reports via
  `GameManager.RPC_ReportSettled(StartRound)` (RpcSources.All -> StateAuthority); the gate opens when all real players settled
  (`MatchFlowRules.FirstUnsettled`) or at the 8 s cap. After 3 s `[Networked] WaitingFor` drives "Waiting for {name}…"
  (`#IntroWaiting`); host-left notice (`#HostLeftNotice`, 3 s) via `MatchFlowRules.HostLeftMidRound`, suppressed while the
  session itself ends. **Not verified live:** waiting line and host-left notice need Host + Join (unit-tested only).

---

## ✅ Menu UI overhaul — Phase 4 COMPLETE (2026-10-07): all 22 re-audit findings closed (21 fixed, #22 won't fix by decision 5)

Commits on develop: 314099c icons, c2f8bfb old art deleted, 0acef9e Death Mark + passive text, 00f0d5c menu fixes (workstream A),
e26813c post-match + overlays (workstream B), 85aa8dd START/intro (item 4), then this docs commit. EditMode **794/794**.
Captures (local, git-excluded): `Captures/phase4/{static,live,postmatch,midanim,extra}`. Compendium site edited, **not republished**.
Open: on-device Pixel 9 safe-area check; Host/Join live run of the new Starting state; in-match touch HUD hexes still tint from
`AccentColor` (not the menu category palette); `MenuUiController.ApplySafeArea` duplicates `SafeAreaPadding` (dedupe).

### Item 4: START freeze / eaten "3" (verified in the Editor)

- **Menu:** START MATCH fades in a GET READY card (`Lobby.uxml #GetReadyCard`, `.cw-getready*` in CluckWarsTheme.uss, text
  `@countdown.getReady`) and then loads Game.unity with `SceneLoader.LoadNextAsync` (`SceneManager.LoadSceneAsync`, Single) — all
  three modes (Solo / Host / Join) enter Game.unity this way; Fusion starts inside the scene. Menu stays busy (no double START / BACK).
- **New `MatchState.Starting = 3`** (appended): every round — solo auto-start and the host's START, PLAY AGAIN included — goes
  WaitingForPlayers/spawn -> Starting -> Active. The state authority feeds `IntroArmGate` from `GameManager.Render` (every player has a
  chicken, then 0.4 s of frames under 100 ms; 8 s cap + Warn) and arms IntroTimer/MatchTimer in `FixedUpdateNetwork` exactly as before
  (3 s intro, MatchTimer = duration + intro). Peers see Starting as GET READY (intro overlay, no digit; HUD timer frozen at full length).
- **Audio at GO, on every peer:** `MatchAudioCueTracker` (pure) in `GameManager.Render`: MatchStart SFX + match music at GO, music only
  for a peer that joined after GO, StopMusic + Victory/End cue when a round it saw ends. Once per round. (Was authority-only, at arm time.)
- **Final-minute banner** (`MatchHud`): display deferred until GO! has gone (`EventBannerTiming`, gameplay timing untouched); no
  sting within 2 s of GO. Banner strings + HUD timer words (--:--/WAIT/ENDED) + 1st..4th are UiText keys now.
- Verify: `tools/ui_capture/intro_probe.py <out> --item4` (first Play after a recompile): GET READY card, Starting 0.43 s after a 2.3 s
  first-frame hitch, 3/2/1/GO each 1.00 s, GO -> timer end 45.005 s, PLAY AGAIN -> START: Starting 0.42 s then full 3-2-1-GO.
  Captures `Captures/phase4/midanim/`. EditMode **794/794** after review fixes (`MatchStartFlowTests` new). No prefab / scene wiring for Maestro.
- **Not verified live:** Host + Join (stale Sep-16 Windows build); reasoning in the item-4 report. Pre-existing, noticed: the
  final-minute banner's dark panel does not render (text sits on the arena), and `AudioRegistry.MatchMusic` is unassigned (no match music).

---

## ✅ Menu UI overhaul — Phase 4 workstream B: post-match + in-match overlays (2026-10-07, verified in the Editor)

Re-audit items 1, 2, 6, 7, 12, 15 (overlay part), 16. Written without the Editor, then verified in it (see Editor verify below).
No scene / prefab wiring for Maestro (the new podium uses the overlay's existing UIDocument; `ChickenClassRegistrySO` is injected
optionally from ProjectContext).

- **Post-match rebuilt on THE COOP's look** (`MatchOverlays.uxml/.uss`, `MatchOverlaysController`): full-bleed `Bg_Lobby` + vignette,
  wood `Frame_Ribbon` banner, winner's class on an ink plate, a 2nd/1st/3rd podium (Pedestal_Ring in the player colour on wood steps
  170/118/82 px, cream nameplates with a player-colour stripe, crown on the winner's head, gold glow), and a wood standings board of
  `Card_Cream` row cards (winner = `Card_CreamSelected`). Live 3D podium through `MenuChickenStage` (3 slots, sway, cheer hop on the
  winner) when Performance Mode is OFF; static hero renders otherwise or if the stage fails (logged once). Stage disposed when the
  overlay closes, on session end and in `OnDestroy`.
- **Names, not corner numbers (finding 16):** `UI/MatchStandings` (new, pure): local = "You" / "YOU WIN!", solo bots = the Coop's
  DashFox / BrunoB / PeckNoir by class (bot i spawns as Speedy/Fatty/Assassin, the Coop's seat order), remote humans "P{corner+1}".
  Corner numbers come from the shuffled corner permutation, which is why "P1 (CPU) WINS!" never matched the Coop. Same names in the
  podium, rows, in-match lobby cards, the HUD leaderboard (name column 62 -> 150 px, bar 190 -> 120 px, ellipsis) and the
  in-world `ChickenNameplate` (rebuilt only on change; its colours were red/blue/green/yellow and are now the Okabe-Ito four).
  Player colour is still per corner, so the Coop's seat colour for "You" can differ from the match colour.
- KO column hidden while every KO is 0; unclaimed empty corners get no row; class lines brown-on-cream / cream (never player colour);
  outlined button labels (the "NO text-shadow" header ban is gone); crown + medals redrawn in the icon style
  (`Art/UI/Icons/Podium/`, PIL); feathers cream/gold (`MatchCelebration.Start()` no longer takes a colour).
- **In-match lobby / session end / intro:** every string via UiText (THE COOP, HOUSE RULES, START MATCH, MATCH OVER, "Back to the
  barn in {n}s…", host/guest hints); perk line from the chicken's equipped passive (stale Tough/Slippery/Immovable/Combo list deleted).
- **Safe area** on `#MeSafe`, `#LobbyOverlay`, `#SessionEndOverlay` via the new shared `UI/SafeAreaPadding` (same math as
  `MenuUiController.ApplySafeArea`, which still has its own copy — dedupe later).
- **Countdown digit:** 6 px ink outline + drop, lifted 20% above centre (`#IntroStack`). Intro timing / MatchStart audio untouched.
- **Copy:** `postmatch.wins` "{name} WINS!", `postmatch.youWin`, `postmatch.winSub` "{cls}", GOAL {n} · REACHED / TIME'S UP,
  `postmatch.noWinner` "No winner this round.", `hud.goal` "★ FIRST TO {n}" (no MatchConfig: "★ FIRST TO —" + error log). The stale
  `: 150` fallbacks are gone (HUD bars fall back to leader-relative). Removed `postmatch.winsCpu`, `postmatch.food`.
- Tests: `MatchStandingsTests` (new); `UiTextTests` now scans the whole overlay UXML and MatchStandings / MatchHudController call sites.
- **Editor verify (2026-10-07):** EditMode **781/781**; captures in `Captures/phase4/postmatch/` (static + live x human / cpu / nowin /
  two x desktop / phone / tablet, `solo_cpu_win` = a real 45 s timer win by DashFox, `solo_human_win`, `inmatch_lobby__*`, `intro_digit_*`,
  `solo_hud_inmatch`). Live podium leaks nothing across PLAY AGAIN (cams 4 -> 1, MenuStageRT 3 -> 0). Fixes found on screen: 4:3 standings
  board (`.cw-me-right` min-width 800, `.cw-me-rowmid` no longer shrinks, KO col 80, action padding 20, win ribbon padding 128) - the bar
  had collapsed to ~40 px with the CPU tag under it and BACK TO LOBBY ran over its frame; in-match lobby + session-end panels drew
  `PanelFrame.png` un-sliced (a second, offset frame line through the rail/grid) -> flat wood + 4 px rim; lobby card READY pill moved
  into the text column and the class/perk line wraps (it covered HOST/CPU and the perk on 4:3 and 16:9).
- **Still open:** on-device safe-area check (Pixel 9; math covered by `SafeArea_Cutout_*`); the "FINAL MINUTE: BOUNTY ON THE LEADER!"
  event banner fires at intro end and overlaps the GO! digit (45 s match is always in the final minute); HUD timer "ENDED"/"WAIT" and
  "1st..4th" ordinals are still literals in `MatchHudController` (pre-existing, not UiText).

---

## ✅ Menu UI overhaul — Phase 4 workstream A: menu re-audit fixes (2026-10-07, verified in the Editor)

Re-audit items 3, 5, 8-11, 14, 17-21 + decision 4. EditMode **781/781**; captures in `Captures/phase4/{static,live,extra,midanim}`.
No scene / prefab wiring for Maestro.

- **Ability colours = category colours** (`UI/AbilityPalette`, new): Steal `#b2442a`, Control `#7a3f8f`, Defense `#5f8a2c`, Utility
  `#2e6b72`. Every menu hex / card frame / band / tag / slot badge / lobby mini-hex reads it; `AbilityBaseSO.AccentColor` stays the
  in-match VFX colour and the menu no longer reads it. Labels >= 4.5:1 (InkOn), CIEDE2000 >= 15 from every player colour, >= 25 between
  categories — pinned by `AbilityPaletteTests` (incl. a published dE00 reference pair). **Not yet applied in-match:** the touch HUD hexes
  (`Input/TouchControlsController.cs:546`) still tint from `AccentColor`.
- **GEAR UP:** caret says NEXT on an empty armed slot, TAP TO SWAP on a filled one (`loadout.swap`). Cards: fixed 290 px height, 10 px side
  padding; a name steps down to 26 px only when it cannot fit at 30 (`FitCardName`, measured: DOPPELGANGER needs ~208 pt, a 1920
  card has ~182); picked = glow only, focused = ink frame at the same width (no scale, no lift; `CardPickedRestScale` removed, pop
  settles at 1; picked and unpicked cards measure the same width and band y). Soft tap (`MenuAudio.EquipTap`, 0.5x Tap volume) on touch, thunk on landing; flight 0.28 -> 0.22 s. The chosen bird
  stands in the barn doorway (`#GearChicken`, under the page, peeking over the deck; static render, or live stage slot 5 with a
  hop on every equip; `.cw-gear-chicken--live` lifts the live render, which frames the bird smaller).
- **PICK YOUR BIRD:** hero ~1.4x (stage 460, chicken 434, bale 378), text column top-aligned, glow centred at chest height, hero
  **sways** (decision 4). UI-only class tints in `MenuUiController.Meta` (Warrior `#B02A3A`, Speedy `#F08A2C`; registry untouched).
  Selected tile = scale 1.04 + gold border + ink ring + USS-drawn check badge; the -6 px lift is gone (fixes the late hop).
- **THE COOP:** READY! is an outlined gold status label (no ribbon), out of flow in the bar centre; stamp dust/sparkles fire from its
  bottom edge. HOUSE RULES chips sit on one ink plate (no bunting between them; clears BACK at 1920). P# plate on each pedestal.
  **Join:** code entry is big and centred in the bar under the gate; JOIN MATCH is disabled wood until the code has >= 6 chars
  (`IsJoinCodeComplete`); pill says "Need a code" / "Ready to join" with no count (`lobby.count.unknown` "—" removed).
- **Main menu:** PLAY AGAIN sits above PLAY SOLO and is the green primary while offered (SOLO drops to wood). Dev Mode row + Ability Lab
  exist only when `Debug.isDebugBuild` (Editor counts) or `CLUCKWARS_DEV_TOOLS` is defined — **note:** `CluckWarsBuildMenu` builds with
  `BuildOptions.None` (release), so Pixel builds lose the Ability Lab unless built as Development or with the define.
- **Esc / Android back:** `IInputProvider.GetBackPressed()` (Keyboard: Esc edge; Touch: false; Composite: OR). Menu-only poll: closes
  settings, else BACK/HOME with the back cue; nothing on the main menu.
- HOME/BACK/gear 124 pt = 140 px on a Pixel 9 (2424x1080) = ~53 dp. Tests: new `AbilityPaletteTests`, `MenuPhase4Tests`; `MenuJuiceGuardTests` (no scale/translate on picked/focused
  card or selected tile), `MenuJuicePolicyTests` (flight range 0.20-0.30), `UiAudioTests` (EquipTap), `ServicesAndInputTests` (back).

## ✅ Menu UI overhaul — Phase 3B: juice (2026-10-07)

EditMode **743/743** (new `MenuJuicePolicyTests` x17, `MenuJuiceGuardTests` x10 incl. the Reduced Motion gate guard). No scene/prefab
wiring for Maestro.

- **Engine.** `UI/MenuJuice` (plain class, owned by `MenuUiController`, built in `BuildAll` on a `#FxLayer` that sits above the pages and
  never takes a tap): ONE scheduled item (16 ms), paused whenever nothing runs. Effects write inline scale / translate / opacity /
  rotate from curves in `UI/MenuJuicePolicy` and clear them when done, so an element always ends exactly where the stylesheet puts it;
  while driven it carries `.cw-fx-live` (transitions off). Pooled `Effect` records, <= 3 fly ghosts, <= 16 particles; no per-frame
  allocations. **Reduced Motion is one gate:** `MenuJuice.Allowed` (= `!ReducedMotionEnabled`); every public effect entry point starts with
  `if (!Allowed) return false/null` and callers take the consequence (sound, slot appearing) from that return. `MenuJuiceGuardTests`
  fails on an entry point without the gate, on `style.scale/rotate` or `experimental.animation` in the controllers, and checks that
  the pop's rest scales (1.04 tile, 1.03 perk badge / picked card) equal the USS.
- **Squash-pop** (1 -> 0.92 -> 1.06 -> 1 x rest scale, 180 ms): class tile (only when the class changes, + 4 sparkles), perk badge (when the
  perk changes), deck card (any tap that is not Ignored), slot icon on landing.
- **Fly-to-slot** (`OnAbilityCardTapped` -> `StartFlight` / `LandSlot`): ghost of the card icon (a pooled `AbilityIconView`), 280 ms
  ease-in-out with a 36 px arc, card -> slot icon, ends at the slot icon's size. Model writes stay immediate; only the slot VISUAL is held
  (`.cw-fx-hold` on the slot icon + name) until landing; landing = unhide + pop + 4 sparkles + `_audio.Equip()` (moved there).
  `SettleFlights` lands a flight whose slot no longer holds its ability; leaving the page (`LeavePageJuice` -> `CancelAll`) lands
  everything; a 4th simultaneous flight lands the oldest early. Reduced Motion: no hold, no ghost, Equip at once.
- **READY stamp.** It is the existing `#ReadyBanner` ribbon (one element, no stacking; the ribbon is the biggest READY on the page and
  already carries the copy; a rosette would duplicate the seat's own). `OnReady` sets `_stampPending`; `OnPageShown(lobby)` runs
  `PlayReadyStamp`: slam 1.6 -> 0.97 (accelerating, rotation -9 -> 0 deg) 0.25 s after THE COOP appears, settle to 1; **the Ready
  cue, a dust puff (5) and sparkles (5) fire on the hit frame**. Solo (every seat ready) it stays as before; with open seats
  (Host/Join) it holds 1.4 s and fades. Revisits without READY (post-match "open lobby") keep the old soft pop-in, no sound.
  Reduced Motion: banner static (as before), Ready cue at once; if the page change is superseded the cue still fires once.
- **3-2-1 = the juiced in-game intro (review change).** A menu-side countdown was built first and removed: the Game scene already has a
  networked 3 s pre-match delay (`GameManager.IntroTimer`) shown by `MatchOverlaysController.RefreshIntro`, so menu START plus intro
  were two countdowns, and for Host the menu GO! did not even start the match (it lands in the in-session lobby). Menu START
  (Solo/Host) is back to the immediate `LoadMatchScene()` of 3C (fade + sting + `LoadNext`); `MenuCountdown`, `BeginCountdown` & co.
  and the `_startBtn` plumbing are deleted. `RefreshIntro` now only PRESENTS the networked timer (no timing change):
  `IntroCueTracker` (pure, in `MenuJuicePolicy.cs`) turns (active, remaining) into `Tick` on each new whole second (3/2/1 ->
  `MenuAudio.CountdownTick(n)` + `MenuJuice.Slam(IntroNumber)`, scale 1.7 -> 1 over 220 ms) and ONE `Go` when the intro ends, and only if
  this client saw it running (late joiner after GO: nothing; mid-intro arrival: starts at the current number; `gm` gone: silent reset).
  GO uses `UiKeys.CountdownGo` (`countdown.go`), the old literal is gone. Works for Solo, Host (in-session START), Join and Play Again
  (fresh tracker cycle). Reduced Motion: `Slam` returns false, numerals and cues unchanged. `MenuJuice` is built on `#IntroOverlay`;
  `.cw-fx-live` is duplicated into `MatchOverlays.uss`.
- **Staggered entries.** `OnPageShown`: class tiles (PICK YOUR BIRD), slots + deck cards (GEAR UP), seats (THE COOP) rise 18 px and
  fade in, 40 ms apart compressed so the last starts by 220 ms (whole entry < 400 ms, 270 ms from the page appearing). Items are hidden
  the instant the page shows, and every inline value is cleared at the end, so stills match the static layout (`capture_menu.py`
  settles 0.9 s). Not applied to the main menu. Nothing runs under Reduced Motion.
- **Fx sprites** (`Art/UI/Fx`, classes `.cw-fx-*`, repeated in `CluckWarsTheme.uss` and `MatchOverlays.uss` because they are separate
  sheets; a test pins both): sparkle on class select, equip landing and the stamp hit; dust at the stamp hit; all <= 6 per burst.
  `UiSpriteImportSettings` gained an `Fx/` rule (max 128 on every platform, Uncompressed; `GetVersion` 3, one re-import).
- **Post-match celebration.** `UI/MatchCelebration` + `#MeCelebration` (UXML, above the panel, `picking-mode: Ignore`): 6 feathers +
  3 sparkles fall slowly in a loop (translate/rotate/scale/opacity, 30 Hz item that runs only while the match-end overlay is open),
  tinted cream with a third of the winner's colour; none under Reduced Motion. **Review change:** `#MeCelebration` is the FIRST child of the winner (left) column `#MeHero`
  (absolute, stretch, `overflow: hidden`, picking Ignore), so it falls behind the crown / ribbon / chicken / food text and never over text. The hidden `.cw-bg-particle` dots are gone (UXML + USS).
- **Verification (Play, Editor).** Probe: `python tools/ui_capture/juice_probe.py <dir>` (C# in `juice_probe.cs.txt`): swaps in a
  recording `IAudioService`, logs per-frame style values + timed `ScreenCapture` frames, three Play sessions (OFF, ON, full 3-2-1).
  Actions run 1.2 s after the bridge call returns because the Editor stalls ~0.45 s after every script-execute, which would
  otherwise swallow the first frames. Results: pop 1.04 -> 0.96 -> 1.10 -> 1.04; flight ghost 0 -> (334, -398) px, scale 1 -> 0.75, Equip at
  0.301 s on the landing frame, slot hold `.H..` -> `....`; 3 same-frame equips: 3 Equip cues, ghosts 0, holds `....`, slots correct
  (that run used a pool of 2, so one landed early at 0.035 s; the pool is now 3); stamp hit at 0.596 s (Ready cue + 10 particles on the
  same frame). **In-game intro** (`tools/ui_capture/intro_probe.py`, `--playagain`; `Captures/phase3b/midanim/intro_*`): after Play Again
  (no scene-load hitch) cues Tick(3) 23.274, Tick(2) 23.715, Tick(1) 24.713, Go 25.715 (the cue lands on the frame the number changes);
  numeral scale 1.00 -> 1.46 -> 0.96 -> 1.00 per beat (slam 220 ms); GO! same curve. Reduced Motion: scale 1.00 on every sample, the same four
  cues still fire (22.896 / 23.205 / 24.202 / 25.199). The first match after a scene load only shows 2, 1, GO (the Editor hitch eats the 3:
  the networked timer is already at 2.0 when the overlay first draws).
  **Reduced Motion ON:** every tile / slot / banner at final values on the first sampled frame, ghosts 0, particles 0,
  `activeEffects` 0, sounds still once each (Equip x1 / x3, Ready at 0.060). The selected class tile's lift is instant under RM
  (1.04 / -6 px on the first sampled frame; it used to glide over ~120 ms).
- **Captures** (`Captures/phase3b/`, git-ignored via `.git/info/exclude`; earlier phases kept theirs out of the repo too):
  `static/` (`capture_menu.py`), `live/` (`--live`), `postmatch/` (`capture_postmatch.py`), `midanim/` (`juice_probe.py`: PNG frames
  + `midanim_log.txt`, `RM_` prefix = Reduced Motion; `intro_probe.py`: `intro_*_mid_1.png` + `intro_log.txt` / `intro_playagain_log.txt`),
  `postmatch3/` (after the review changes; `postmatch2/` was the celebration-under-panel attempt).
- **Reduced Motion leak fixed (review).** `.cw-reduced-motion * { transition-duration: 0s }` tied in specificity with single-class rules
  such as `.cw-class-tile` and lost on order; it is now `.cw-reduced-motion.cw-reduced-motion *` (0,2,0), pinned by a test.
- **Open / taste calls.** (1) Post-match feathers now fall in the winner column only (570 px wide); see `postmatch3/` and
  `midanim/postmatch_celebration.png`. (2) Reduced Motion on a first-match intro is fine,
  but the Editor's scene-load hitch hides the "3" there (a build with a normal load would show it; Play Again shows all four beats).
  (3) Edge-case cosmetic skips are silent by design (a burst with no free particle; a flight whose target is not laid out lands at once).
  Not measured: frame time on a device (the juice is UI Toolkit only, no 3D).

---

## ✅ Menu UI overhaul — Phase 3C: menu audio (2026-10-07)

EditMode **716/716** (new `UiAudioTests` x15). No prefab/scene wiring left for Maestro: `ProjectContext.prefab` already holds
`_uiAudio` -> `Data/UiAudio.asset`.

- **Catalogue.** `Audio/UiAudioSO` (`Data/UiAudio.asset`): one `UiCue {Clip, Volume}` per file in `Audio/UI/` (manifest volumes as
  defaults) + `CluckFor(ChickenClass)`. Separate from `AudioRegistrySO` (gameplay bank, `ProceduralAudioBank` fills its nulls;
  its unused `MenuMusic` slot is left alone). Bound in `ProjectInstaller` (`_uiAudio`, empty instance if null) together with
  `MenuAudio` (`AsSingle`).
- **`IAudioService`** gained: `PlaySFX(clip, volume, pitch, delaySeconds)` (pitch != 1 or a delay -> 6-voice round-robin pool,
  so PlayOneShot is never bent), `PlayMusic(..., fadeInSeconds)`, `FadeOutMusic(seconds)`, `IsMusicPlaying(clip)`.
  `UnityAudioService` fades via a 0..1 multiplier ticked by `AudioTicker` (disabled while idle, unscaled time), master volume
  respected, a new `PlayMusic` cancels a fade. `NullAudioService` updated; no other implementers existed.
- **`UI/MenuAudio`** (plain class) is the only thing UI code talks to: `Tap` (+-5% pitch), `Back`, `SelectClass` (select, cluck
  +0.05 s), `SelectPerk`, `ArmSlot`, `Equip`, `Clear`, `Ready`, `CountdownTick(n)` (pitch 1.00/1.06/1.12), `CountdownGo`,
  `MatchSting`, `StartMenuMusic` (0.3 s fade-in, skipped if already playing), `StopMenuMusicForMatch` (0.4 s fade-out).
  Missing catalogue/clip = one Warn per cue via `ILogService` (one for a missing catalogue), then silent. `MenuAudio.Silent()`
  when injection yields nothing. Test guard: no file under `Scripts/UI` mentions `AudioSource`.
- **Wiring (MenuUiController).** One trickle-down `ClickEvent` hook on the root plays `Tap` for any enabled Button, or `Back` for
  buttons registered with `BackCue` (BackBtn x2, HomeBtn, SettingsCloseBtn); `OwnCue` buttons (perk badges, slot boxes,
  READY, START) are skipped so nothing doubles. Specific cues: class tile -> `SelectClass` (re-tap = `Tap`), perk badge ->
  `SelectPerk` (same perk = `Tap`), slot box -> `ArmSlot` (only when it newly arms), deck card -> `Equip` (Placed/Swapped) /
  `Clear` / `Tap` (locked starter), `OnReady` -> `Ready`, settings scrim -> `Back`, settings toggles -> `Tap`.
  `LoadMatchScene()` (Solo/Host, and Join after the UGS join succeeds) = `StopMenuMusicForMatch` + `MatchSting` + `LoadNext`;
  it now logs an Error if there is no `SceneLoader` (was a silent no-op). Join also taps on press. Menu loop starts at the end
  of `BuildAll` (idempotent: page changes and a Play Again return do not restart it). `MatchOverlaysController`: PLAY AGAIN /
  BACK TO LOBBY -> `Tap` (optional-injected `MenuAudio`).
- **Esc / Android back:** not handled (an `Esc` handler was drafted and pulled in review: out of scope and it read
  `Keyboard.current` directly instead of going through `IInputProvider`). Candidate follow-up.
- **Import** (`Editor/UiAudioImportSettings`, AssetPostprocessor, version 2): SFX = Decompress On Load, ADPCM, preload, Load In
  Background off. `menu_loop` = Vorbis q0.70, Compressed In Memory, preload. **Loop seam measured** (Standalone override
  with Decompress On Load, `GetData`, then override removed): decoded 1,536,000 samples = the WAV's exact frame count; no
  leading/trailing near-zero run; first-5 ms RMS 0.195/0.136 vs source 0.193/0.135 (no priming gap); seam step 0.0013/0.0020
  (WAV 0.0005/0.0014) against a 99.9th-percentile step of 0.092/0.057. PCM control gave the source values exactly. Vorbis
  kept. Not listened to by ear; not measured on Android (same FMOD codec). `UiAudioTests` pins sample count == WAV frames.
- **Verified in Play (Bootstrap):** loop playing from start, vol 0.60, looping; a recording `IAudioService` behind the real
  controller saw the expected cue for SoloBtn, class tile (new/again), perk badge (hook skipped), Home, Next, slot boxes
  (armed once, not twice), deck cards, READY (`OnReady`), START (hook skipped), BACK; real service: pitched tap on a pooled voice
  (0.973, ui_tap, 0.70), cluck on its own voice, `StartMenuMusic` while playing = no restart, `StopMenuMusicForMatch` ends at
  silence and stops, `StartMenuMusic` after it fades in 0 -> 0.60.
- **Not done / for Phase 3B:** READY is not a toggle in the current UI (it saves and opens the coop), so there is no
  un-ready `Back` cue; 3B moves `Equip`/`Ready` to animation land frames and adds the 3-2-1 (`CountdownTick(n)` / `CountdownGo`
  exist, unused). The manifest's `SFX -> UI` / `Music` mixer groups don't exist (no AudioMixer in the project): sounds
  go through the service's master volume only. `LoadMatchScene` plays the sting at press, not on a countdown.

---

## ✅ Menu UI overhaul — Phase 3 Stage A: live chicken stage (2026-10-07)

EditMode **701/701** (new `MenuStagePolicyTests` x11). Captures: `python tools/ui_capture/capture_menu.py <dir>` now forces
Performance Mode ON (static renders, all three sizes); `--live` forces it OFF and captures desktop 1920x1080 only
(`live_*.png`). Both restore the stored preference afterwards.

- **Stage.** `UI/MenuChickenStage` (plain `IDisposable`, owned by `MenuUiController`, no scene wiring): one rig 5 km
  below the origin, one model + camera + square RenderTexture per slot (slot 0 = PICK YOUR BIRD hero, 1-4 = COOP
  seats), 50 m apart, 30 m far plane. The texture is painted over the element's USS image
  (`style.backgroundImage = Background.FromRenderTexture`); clearing the inline style brings the static PNG back.
  Models/clips/tint come from `ChickenClassRegistrySO` (Idle loop; select hop = the Flare cast clip as cheer + a 6%
  parabola hop), sampled with `AnimationClip.SampleAnimation` (no Animator). Hero: full turntable (15 deg/s, restarts at
  the 3/4 view whenever a chicken comes on screen or the class changes); seats sway +-25 deg so the lineup never shows
  four backs. Reduced Motion: parked at the 3/4 view, no hop (idle stays).
- **Lighting** = the hero renders' 4-light studio rig. The studio lights are on only while a stage camera renders (URP
  begin/end camera callbacks), and every other enabled light is off for exactly that window, so the live chicken
  matches the static PNG (measured identical mean colour to the preview-scene render) and the scene never sees the rig.
  Transparent clear (alpha 0, coloured as the panel behind so MSAA edges do not fringe), post-processing/shadows off, 4x MSAA.
- **Lifecycle.** `MenuUiController.RefreshStage()` (build, Performance Mode toggle): `MenuStagePolicy.WantsLive(perf,
  failed)` -> create + bind hero/seats, else `Dispose()` (destroys rig, releases RTs, restores USS images). Disposed in
  `OnDisable`/`OnDestroy` (Bootstrap -> Game, Play exit). Cameras run only while their element is displayed and laid out
  (`ShouldRender`); textures are sized per element (`TextureSide`: shorter side in px, cap 1024, realloc only on >10%
  change). Any stage exception -> one Warn + static renders for the session. GEAR UP has no stage (no hero spot: slots +
  deck + details fill the page).
- **Leak check** (Play, 4x OFF->class->lobby->ON via the real settings toggle): all RenderTextures 17 -> 23/27 -> **17**
  every cycle, stage RTs 1/5 -> 0, stage root 1 -> 0, enabled lights constant at 1; 17 after leaving Play.
- **Phase 2 leftovers.** Post-match buttons: `.cw-me-right` padding-bottom 20 (they ended ~20 px off the frame trim);
  GEAR UP 4:3: groups stay side by side and cards wrap inside their group (290 px, 4 per line, `#CommonRow` doesn't
  shrink) — the one-card ANY BIRD row used to leave a near-empty band.
- **Capture tool:** the panel no longer goes back to the Game view between pages (restoring it after the filled GEAR UP
  shot wedged the Editor main thread twice, before this change too); restored once at the end.
- **Open:** a long-tailed bird can graze the texture edge side-on during the turntable (framing favours height); hero
  turntable shows the back for ~1/3 of a turn (spec'd "slow turntable" — say if a sway reads better); frame time not
  profiled (5 tiny cameras on desktop only); no Pixel 9 check needed (Performance Mode ON by default there).

---

## ✅ Menu UI overhaul — Phase 2: art (2026-10-07)

EditMode **690/690** (new `AbilityIconArtTests` x6; the two `IconsNotYetAuthored`-based icon tests retired).
Captures: `python tools/ui_capture/capture_menu.py <dir>` + `capture_postmatch.py <dir>`; hero renders:
`python tools/ui_capture/render_heroes.py <dir>` (runs `hero_render.cs.txt` via script-execute in a preview scene).

- **Ability icons (37).** `AbilityIconStyle.ByType` -> `Icons/Abilities/Icon_<TypeName>.png` (`SpriteFileFor`); every
  entry is authored, so `SpriteAuthored` / `SpriteClassFor` / `AuthoredSpriteClasses` are gone and `ClassFor` is the one
  path. `Monogram` stays only as a logged-once safety net for a type with no entry. Rules regenerated in BOTH
  `CluckWarsTheme.uss` and `TouchControls.uss`. Menus paint the cream silhouette on the HUD's own hex (`.cw-icon-disc`,
  HexGlossy tinted with `AccentColor`); lobby mini-hexes are their own hex. HUD hexes: icon 64 -> 88 px and the
  ShortLabel is now fallback-only (hidden when a sprite exists); cooldown seconds got an ink outline. Perk badges on
  PICK YOUR BIRD now carry their perk icon.
- **Emoji path retired.** `AbilityBaseSO.Icon` / `DefaultIcon` / `ResolveIcon` (no runtime consumer) and all 37
  overrides removed; `glyph.gear` / `glyph.lock` (Noto Emoji) replaced by `Icons/Glyph_Gear.png` / `Glyph_Lock.png`;
  `state.ready` lost its ✓ (a gold `Badge_Rosette` sits in the READY pill). The `.asset` files still carry an empty
  `Icon:` line until Unity re-serialises them (harmless). The 14 legacy `Art/UI/Icons/Icon_*.png` are now referenced
  by nothing (GUID grep) — left on disk, delete on Maestro's say-so.
- **Tests.** New `AbilityIconArtTests`: every concrete type + every registry/asset ability (incl. perks) has an entry;
  every entry's PNG exists; no orphan PNG; classes unique; every class has a rule in both sheets whose url is ITS file;
  icons import <= 512 px on every platform. `IconsNotYetAuthored` and the two tests built on it are removed.
- **Import settings live in code.** `UiSpriteImportSettings` (re-stamps everything under `Art/UI/` on import, so
  hand-edited `.meta` values never stuck) now encodes the Frames MANIFEST: icons max 256 on all platforms, `Bg_*` max
  4096 compressed + Android ASTC 6x6, Frames CompressedHQ with 9-slice borders, `Tex_WoodTile` Repeat. `GetVersion()`
  bumped to 2, which makes Unity re-import every `Art/UI` texture once.
- **Backdrops.** `MenuUiController.BackdropFor` returns a USS scene class (`.cw-backdrop--main/class/loadout/lobby`
  -> `Bg_*.png`, scale-and-crop) + tint; the `Resources.Load` path is gone (textures stay in Art/UI under the
  postprocessor). The tint layer carries `Atoms/Vignette.png`; text that sits directly on the art (subtitle, cast
  names, solo hint, HOUSE RULES) is on an ink plate `.cw-art-plate`: measured against the brightest pixel of every
  `Bg_*` (pure white) cream is 8.2:1 and the light class names 4.1-8.0:1. PICK YOUR BIRD keeps the class wash.
- **Frames.** `Frame_CtaPlank` = every green CTA (menus + post-match PLAY AGAIN); `Frame_WoodPanel` = wood buttons
  (HOME/BACK, gear, HOST/JOIN, share/copy, BACK TO LOBBY), the settings sheet and the GEAR UP deck groups;
  `Frame_Ribbon` = screen titles (fixed 104 px, 3-slice 168 at 0.65); `Card_Cream` = `.cw-raised` + filled slots,
  `Card_CreamSelected` = filled + armed slot (drop-in); `Pedestal_HayBale` under the hero; `Pedestal_Ring` under each
  lobby chicken, tinted with the player colour. Wiring table in `Art/UI/Frames/MANIFEST.md`.
- **Post-match (Phase 1 review).** KO column shows `{n} KO` (`postmatch.kos`; the old `K0` read as "KO"); every row has
  a placement marker (Medal_1-3, then an ink number badge — no second dot); winner rosette (`#MeWinRosette`, winner
  colour) and the winner stands on a tinted `Pedestal_Ring` in the cheer pose; match-end scrim now opaque (`.cw-overlay--opaque`; the in-session lobby keeps 0.94), the decorative `.cw-bg-particle` dots are hidden (they read as smudges; Phase 3 Fx replaces them), PLAY AGAIN's label is centred on the plank (22/24 padding), and the live top bar is HIDDEN under match-end / lobby (`MatchHudController.SetHiddenByModal`,
  `.cw-topbar--hidden`) instead of dimmed; panel side padding 34 -> 64/72. Row/hero literals -> UiText (`lobby.playerTag`,
  `class.*.short`, new `postmatch.winSub`, `postmatch.noWinner`).
- **Main menu / settings.** Subtitle + solo hint on ink plates; settings scrim 0.62 -> 0.88.
- **PICK YOUR BIRD tiles.** On wide layouts (16:9, 20:9) the four class tiles are a 2x2 grid of near-square tiles, so each
  chicken fills its tile; 4:3 (`layout--narrow`) keeps the single row of four.
- **Hero renders.** `Art/UI/Chickens/Hero_<cls>_idle|cheer.png` (1024 px, transparent) rendered from the real models
  with the in-match class tint, 3/4 view, auto-cropped (square, feet 5% above the bottom). There is no cheer clip, so
  "cheer" = the Flare cast clip at t=0.6 (head back, chest out). Idle is now every `.cw-chicken--*` portrait (menus +
  post-match rows); the post-match winner shows the cheer. The old 512 px `Chicken_*.png` are referenced by nothing
  (GUID grep) — left on disk.
- **Open:** post-match buttons sit ~20 px above the frame's bottom trim on 20:9; `Tex_WoodTile` and `Fx/*` not wired (no natural surface yet / Phase 3); the in-session lobby overlay
  (`MatchOverlays.uxml` LobbyOverlay) still has literals (out of scope); STARTER chips use the padlock, not a rosette.

---

## ✅ Menu UI overhaul — Phase 1 Stage B: structure (2026-10-06)

EditMode **677/677** (new: `LoadoutSlotModelTests` x8, `UiTextTests.ShippedCsv_UsesPerkStarterMovesVocabulary_NeverEquippedOrPreFilled`).
Captures: `python tools/ui_capture/capture_menu.py <dir>` (now also `01c_main_menu_fresh`, `06b_lobby_join`) + `capture_postmatch.py`.

- **Build once.** `MenuUiController` builds class tiles / perk badges / starter chips (UXML), the four GEAR UP slots and
  the four lobby seats once, deck cards once per class (`EnsureDeck`); taps only toggle USS classes and labels. Icons go
  through `AbilityIconView` (one sprite element + one monogram label, repainted in place by `PaintIcon`).
- **Slot arming is pure:** `UI/LoadoutSlotModel<T>` (armed slot, NEXT caret slot, Placed/Swapped/Cleared/Ignored, locked
  starters). The selection service stays the source of truth (`SyncSlotModel` before / `WriteSlotModel` after each tap).
- **PICK YOUR BIRD:** 4 portrait tiles (lightened class fill, big render; tap = class, keeping its perk or taking the
  signature perk) + one cream hero (stage, name without CHICKEN, quote, callouts, PERK badges A/B = select + `#PerkDetail`
  (hidden when it would repeat the line), STARTERS icon chips). The old chips / spec pills / pre-filled tags are gone.
- **GEAR UP:** slots on top (number badge, NEXT caret, padlock STARTER), one deck (ANY BIRD | {CLS} ONLY, category-colour
  frame + band; the class group wraps under on 4:3), details share the bottom bar with READY. No page scroll at any size.
- **THE COOP:** lineup of 4 seats (chicken on a player-colour pedestal, nameplate, 4 hexes, gold/ink READY badge), rule
  chips row, bottom bar (status / invite / join, one-shot `READY!` banner, START). `BackBtn` moved into the header.
- **Page transitions** (`SetPage`): out 120 ms ease-in, in 200 ms ease-out, slide direction by flow order; instant under
  Reduced Motion. Root layout classes `layout--short` (panel h < 1100) and `layout--narrow` (aspect < 1.55).
- Main-menu PLAY AGAIN is one wood plank with the `{cls} · {perk}` sub-line inside; post-match `#MeActions` got 30 px
  bottom margin. Vocabulary: removed `tag.preFilled.*`, `pill.startsWith`, `loadout.hint.*`, `loadout.count`,
  `class.*.name`, `lobby.flock`; added `loadout.next`, `lobby.allReady`.
- **Open:** host-mode lobby (invite card) not captured (it creates a real UGS lobby); post-match panel header/first row
  still overlap the PanelFrame trim on 2424x1080 (pre-existing); Phase 2 backdrops not wired (by design).

---

## ✅ Menu UI overhaul — Phase 1 Stage A: replay / flow plumbing (2026-10-06)

EditMode **668/668** (new: `PlayAgainFlowTests`, a MatchEnd-panel UXML test). Decision 5: nothing is automatic.

- **No auto-restart.** `GameManager.RestartCountdown` / `RestartRemaining` / `_restartDelaySeconds` removed; Ended holds.
- **PLAY AGAIN (post-match, host/solo only)**: `GameManager.RequestPlayAgain()` -> `ResetWorldForNewRound()` (the old
  reset body) -> `State = WaitingForPlayers` (`MatchFlowRules.PlayAgainState`), timers/winner cleared; the existing
  in-session waiting room shows and START (`StartMatchNow`) arms intro + timer. Solo auto-start runs only in `Spawned`,
  so it never re-fires. Non-host: button disabled + `postmatch.hostOnly` note (no RPC needed).
- **BACK TO LOBBY (anyone)**: `MatchOverlaysController.OnBackToLobby` sets `ISessionSelectionService.OpenLobbyOnMenuLoad`,
  `INetworkService.ShutdownAsync()` (own shutdown suppressed from the "Session ended" overlay), loads Bootstrap.
  `MenuUiController.ConsumePostMatchIntent` reads+clears the flag: Solo/Host reopen THE COOP, Join/no valid setup -> main menu.
- **Last setup** in `PlayerPreferences.LastSetup` (`LastSetupRecord`: class id, `ChickenSubclass` id, 4 ability asset names, mode),
  written at READY; `LastSetupResolver.TryResolve` validates on read (unknown ids, wrong class, slot count, duplicates,
  illegal/Peck picks, missing perk pre-equips) -> "no last setup" + one Warning. Ability identity = asset `name`.
- **Main-menu PLAY AGAIN** (`#PlayAgainRow`/`#PlayAgainBtn`/`#PlayAgainSub`, hidden without a valid setup) ->
  `MenuUiController.OpenLobbyWithLastSetup(mode)` (Solo, or Host if last was Host). Never starts a match.
- Post-match panel strings now go through `UiText` (`postmatch.*` keys); lobby/session-end/intro overlays still literal.
- **Open:** ui-designer restyle of the PLAY AGAIN row (phone 2424x1080 is tight: title clips, solo hint off-screen); post-match
  buttons sit flush on the panel's bottom frame; a joiner's BACK TO LOBBY leaves a live UGS lobby unhandled (as before).
- **Review fixes (EditMode 686/686):** a GameManager spawning over a dirty world (host change: prefab flags 393217 include `DestroyWhenStateAuthorityLeaves`) now resets it first (`MatchFlowRules.IsWorldDirty`); the golden pile is found via new `[Networked] FoodPile.IsEvent`; BACK TO LOBBY has a 5 s shutdown timeout and logs; solo waiting room hides the invite card; post-match header clears the frame trim.
- **Caveat:** music/SFX only play on the master (pre-existing, out of scope). **Rebuild PC and Pixel 9 builds together: networked state layout changed (`FoodPile.IsEvent`).**

---

## ✅ Menu UI overhaul — Phase 0 "stop looking broken" (2026-10-06)

Spec: `docs/superpowers/specs/2026-10-06-menu-ui-overhaul.md`. EditMode **643/643**. Captures (1920x1080,
2424x1080, 2048x1536, incl. `01b_settings`) via `python tools/ui_capture/capture_menu.py <dir>`.

- **Wording dictionary.** `Resources/Text/UiText.csv` (`key,en`) + static `CluckWars.Localization.UiText`
  (`Get`, `Format(key, ("name", v))`, `ResolveTree`); every key has a `UiKeys` constant, placeholders declared
  with `[UiArgs]`. UXML text/tooltips are `@key`, resolved once per cloned page. **To add a string:** CSV row +
  `UiKeys` constant (+ `[UiArgs]`). Missing key renders `#key#` and is logged once. `UiTextTests` fails on any
  literal in the four menu UXML files or `MenuUiController`. `MatchOverlays.uxml` still has literals (out of scope).
- **Perk lines are templates** filled from each passive's fields (`PassiveAbilitySO.PerkLine/PerkDetail`);
  `PerkTextTests` guards numbers. **If a perk's mechanic (not just numbers) changes, rewrite its template.**
  Relentless/Slippery/Bulwark `Description`s corrected (asset, GDD, `docs/site/index.html` — **republish the
  compendium Artifact**).
- **Font.** `Nunito-Bold.ttf` is a static wght-700 instance (GUID kept); new static `Nunito-ExtraBold.ttf`.
  `NunitoFontTests` asserts no `fvar` and weight.
- **Look.** Direction A tokens in `CluckWarsTokens.uss`; Lilita One outline + `text-shadow` verified on 6000.3
  and the USS ban removed; `PanelFrame`/`CardBg`/`CardGlowFrame` atoms wired; one green CTA per screen
  (PLAY SOLO / GEAR UP / READY / START MATCH), gold = selection, wood = nav. Barn backdrop + tint layer behind every
  page (class-tinted on PICK YOUR BIRD); swap per screen in `MenuUiController.BackdropFor`.
- **Settings sheet** (gear on main menu): Range Guides, Reduced Motion, Performance Mode
  (`PlayerPreferences.PerformanceModeEnabled`, default ON on mobile), Dev Mode. The loadout toggles are gone;
  the loadout is one themed vertical ScrollView (no nested scroll) and the phone shows a full card row.
- **Bugs fixed:** Warrior weak callout, lobby card layout (name/P-tag/CPU, class line, READY chip, 80 px hexes),
  blank ability icons (`AbilityIconStyle.SpriteClassFor` + `Monogram` fallback, logged once; the `SpriteAuthored`
  set must grow as Phase 2 icons land — a test keeps it equal to the USS rules), padlock + STARTER at 28 px,
  safe-area padding from `Screen.safeArea`.
- **Open:** safe area unverified on the Pixel 9 cutout; lobby READY chips are green status pills (not CTAs);
  menu selection appears to persist across Play sessions in the Editor (seen once during captures).

---

## ✅ Subclass model: two pre-equipped slots per specialization (2026-10-06)

Maestro's goal: every subclass (specialization) pre-equips **two** abilities — a **Peck slot**
(Peck variant for foragers, Mark/Kill for the Assassin) and a **Signature slot** — and the Balance
Editor edits and audits them.

**Model.**
- `ChickenSubclass : byte` (`Scripts/Abilities/ChickenSubclass.cs`): `None=0, Warrior_Relentless=1,
  Warrior_Bully=2, Speedy_Slippery=3, Speedy_Featherfoot=4, Fatty_Hoarder=5, Fatty_Bulwark=6,
  Assassin_Spoiler=7, Assassin_Thief=8` (class-prefixed since the sixth change; `ChickenSubclassFlags` mirrors it) (append-only, serialised as
  int in the passive assets; not networked yet). `ClassOf()` extension maps to `ChickenClass` and
  **throws for `None`** rather than silently returning Warrior.
- `PassiveAbilitySO` gains `Subclass` and `PeckSlotAbility`. `SignatureAbility` keeps its serialized
  name and is now strictly the Signature slot (must not be a Peck-slot-kind ability).
- `PreEquippedLoadout` (`Scripts/Gameplay/`, pure static): `IsPeckSlotKind` / `IsLegalPeckSlot` /
  `IsLegalSignatureSlot`, `Resolve` (runtime; falls back to the plain Peck for a forager with no
  legal Peck slot, so a forager can never spawn without foraging), and `Validate` / `ValidateRoster`
  (authored fields only, no fallback; also flags duplicate ids and enum values with no asset).
- `MatchBootstrapper.ResolveLegalLoadout`, `MenuUiController.SeedForcedAbilities` and
  `ForcedAbilityLabel` all use `Resolve` now (previously two hand-mirrored copies). Final slots are
  unchanged: Peck slot at 0, signature at 1 (or 0 with no Peck slot). Any other Peck-slot-kind
  ability is released so two never coexist. `ForcedAbilityLabel` returns "Peck + Headbutt" when both
  exist; the class-chip tag reads "Two slots pre-filled: ..." / "One slot pre-filled: ...".
- Balance Editor: new **Pre-equipped loadouts** section (Subclass popup, class, Peck-slot and
  Signature-slot popups limited to legal abilities, illegal current values shown as "illegal") and
  **Pre-equipped completeness** (per-subclass status, summary HelpBox, summary table), between
  Roster integrity and the Ability table. Those three fields are hidden from the per-ability
  expanded block so they are edited in one place.

**Rules relaxed later the same day (Maestro).** The `AllowedClasses` filter is dropped for both
pre-equip slots. Rationale: it protected nothing at runtime — every class shares `Chicken.prefab`
(which carries `AssassinExecute`), and no ability has a class-specific component dependency, so an
off-class pre-equip is a design choice. The one exception is `PeckAbilitySO` (reads per-class peck
stats; the Assassin cannot forage): a Peck is legal only where `IsAllowedFor` says so.
- One predicate, `PreEquippedLoadout.IsLegalPreEquip(a, cls)` = non-null, non-passive, and a Peck
  only for foraging classes. `IsLegalPeckSlot` / `IsLegalSignatureSlot` / `IsPeckSlotKind` are gone.
- `Resolve`: an EMPTY or illegal Peck slot on a forager falls back to the plain Peck (safety net);
  a legal non-Peck in the Peck slot means no forced Peck (non-foraging build allowed). The signature
  is ignored if illegal or identical to the Peck slot (new `DuplicateInSlots` error status).
- `PreEquipIssue.Severity` (Info/Warning/Error): missing slot = Warning; illegal/duplicate/identity
  problems = Error; `CannotForage` and `OffClassAbility` = Info notes. Info never counts against
  "complete" in the Balance Editor; its popups list every non-passive ability (no Peck for the Assassin).
- Spawner/menu: a second Peck stands down only when the Peck slot is itself a Peck; a voluntary Peck
  is left alone otherwise. Forced pre-equips are inserted after sanitising, so off-class ones survive;
  the picker adds them to the card grid so an off-class forced ability can always be re-picked.
- **Bots without a Forage ability:** `BotController.TryPeckAtPile` is a silent no-op when
  `TryGetReadySlotForRole(BotRole.Forage)` finds nothing. Nothing in `BotController` checks whether
  the bot can forage before entering `CollectFood`, so such a bot would walk to a pile and idle there
  (no crash, no spin, no food). Only reachable if the bot's passive pre-equips a non-Peck in the Peck
  slot and its preset has no Peck. Not fixed (out of scope); shipped data is unaffected.

**Third change the same day: SlotKind retired, pre-equip-only abilities, locked slots (Maestro).**
- `AbilitySlotKind` and `AbilityBaseSO.SlotKind` are **removed** from code (contained: nothing
  networked or registry-serialised). Orphan `SlotKind:` keys remain in the `.asset` YAML — harmless;
  Unity drops them on the next reserialize, no GUIDs changed. Eligibility is `AllowedClasses` alone.
  Derived notions: `AbilityRegistrySO.IsShared` (== All), `IsPreEquipOnly` (== None),
  `SharedAbilities`, `GetClassAbilitiesForClass`; `ComposeDefaultLoadout` keeps its shape (1 shared + 2 class).
  The picker's two rows are now Shared (All) and Class (anything else pickable); Peck therefore moved
  from the old Common row to the Class row for the three foragers (same eligibility).
- **`AllowedClasses == None` = pre-equip-only**: never in the picker, bot presets, sanitiser or backfill
  (`IsAllowedFor` is false for None); legal as a pre-equip. Migration: **only `MarkKill.asset` set to
  None** (and the `MarkKillAbilitySO` ctor default). **Behaviour change: Thief can no longer hand-pick
  Mark/Kill; only Spoiler (Peck-slot pre-equip) gets it.**
- **Locked pre-equips.** `ResolveLegalLoadout` pins them to Peck slot 0 / signature 1 (or 0 with no Peck
  slot) wherever the selection had them. `MenuUiController`: `SeedForcedAbilities` rebuilds the layout
  (pre-equips first, then the player's other pickable picks), `IsSlotLocked` slots ignore taps, a
  pre-equipped ability's card does nothing (the detail strip still shows), locked slots show a
  "PRE-EQUIPPED" tag. **This supersedes "Peck's button position is the player's to choose".**
- Balance Editor: Slot column removed; Roster integrity reworked around `AllowedClasses` (multi-class
  warning; None listed as pre-equip-only; a None ability no subclass references = warning via
  `PreEquippedLoadout.FindUnreachablePreEquipOnly`; census counts only what each class can pick).
- Tests: `AbilitySystemTests.EveryActiveAbility_IsPickableBySomeClass_OrIsAReferencedPreEquip` replaces the
  SlotKind-based test; `DataIntegrityTests.EveryShippedNoneClassAbility_IsReferencedByASubclass`;
  `PreEquippedLoadoutTests` cover None-class legality, never-pickable, unreachable detection.
- Docs: GDD §7.1/7.2/6.4/10 and the class-essence note updated; `docs/site/index.html` had one stale
  "Common pool" sentence (edited, **needs republishing**); no site claim that Thief can pick Mark/Kill.
- **Ambiguous, for Maestro:** Headbutt, Scrap, GroundQuake and SneakySteal are signatures AND still
  pickable (class-only, unchanged) — a locked pre-equip makes the picker card inert for the subclass that
  owns it, but other subclasses of the class can still hand-pick them. Decide whether any should become
  None. No ability other than Mark/Kill is reachable only via pre-equip today.
- Verification: compile clean; EditMode 588 run, 587 pass (only the pre-existing in-memory Fatty SCT
  failure). Play-mode check of the Spoiler loadout screen was not done.

**Final model (supersedes the passive-owned fields described above): the ABILITY owns the pre-equip.**
- `AbilityBaseSO.PreEquippedBy : ChickenSubclassFlags` (default None) + `PreEquipSlot : PreEquipSlot`
  (Peck=0 / Signature=1). `ChickenSubclassFlags : ushort` mirrors `ChickenSubclass` member-for-member
  (flag == 1 << (subclass - 1); pinned by `ContractsAndEnumsTests`), with `ToFlag()` / `Subclasses()` helpers.
  `PassiveAbilitySO.PeckSlotAbility` / `SignatureAbility` are **removed**; `Subclass` stays as the identity key.
- Why: two abilities claiming one slot for one subclass can now exist in the data and be FLAGGED
  (`SlotConflict`, Error, naming every claimant) instead of one field silently overwriting another.
  Runtime stays deterministic (first claimant in registry order) and `MatchBootstrapper` logs a warning.
- `PreEquippedLoadout.Resolve(cls, passive, allAbilities, plainPeck, ...)` / `Validate` / `ValidateRoster`
  take the ability list. Empty-Peck-slot fallback, "no PeckAbilitySO for a non-forager", None-class support and
  the locked-slot behaviour are unchanged. `DuplicateInSlots` is gone (one ability has one slot).
  "Unreachable None-class ability" now means `PreEquippedBy == None`.
- **Migration:** Peck.asset = Relentless|Bully|Slippery|Featherfoot|Hoarder|Bulwark / Peck; MarkKill = Spoiler / Peck;
  Headbutt = Relentless, Scrap = Bully, GroundQuake = Bulwark, SneakySteal = Thief (all Signature). The old
  `SignatureAbility` / `PeckSlotAbility` keys were deleted from the 8 passive YAMLs. Pinned by
  `DataIntegrityTests.ShippedSubclasses_PreEquipExactlyWhatTheyDidBeforeTheMigration` (all 8 resolve exactly as before).
- **Balance Editor:** Abilities table has a "Pre-equipped" column (flags field + Peck/Signature popup when set; a warning
  mark on a Peck claimed by an Assassin subclass). The per-subclass picker section is now a READ-ONLY view (conflicts
  list every claimant); the completeness panel is unchanged apart from `SlotConflict` being an Error.
- **Root cause of "can't edit pre-equipped abilities":** the pickers' own logic checked out (every current value is in its
  option list, no console exceptions, no GUI.enabled leak). The real regression was the Abilities table's class filter:
  setting `MarkKill.AllowedClasses = None` made it match no class filter, so the pre-equipped ability vanished from the
  table whenever a class filter was set. Fixed at the source: a row is visible under a class filter if that class can
  pick it OR a subclass of that class pre-equips it (`VisibleUnderFilter`). The per-subclass picker is gone, so the
  other candidate (a second edit path) no longer exists.

**Migration (data only, no new design).** Subclass id set on all 8 passives; `PeckSlotAbility = Peck`
on the six foragers; Spoiler's Mark/Kill moved from `SignatureAbility` to `PeckSlotAbility`; Thief
has no Peck slot (Assassin cannot forage) and keeps SneakySteal. Every subclass spawns with the same
forced abilities in the same slots as before.

**Pending Maestro's design call (5 incomplete subclasses, surfaced by the completeness panel):**
Slippery, Featherfoot, Hoarder, Spoiler have **no Signature**; Thief has **no Peck slot** (no
Mark/Kill). Not enforced by tests (null is legal) — fill them in the Balance Editor.

**Verification.** Compiles clean via MCP. EditMode: 595 run, 594 pass (final model). The one failure,
`BalanceOracleTests.RealMap_ShippedClassAssets_SatisfyTheSctAxiom` (Fatty 31.5s vs 30s +/-1.5),
is **not from this change**: the Editor holds an unsaved, dirty in-memory `Fatty.asset` with
MoveSpeed 9 (disk and git say 10.125) — Maestro's in-progress Balance Editor edit. Save or revert
it and re-run. New tests: `PreEquippedLoadoutTests` (15), `DataIntegrityTests`
(`PreEquippedAbilities_AreLegalForTheirOwnClass` replaces `SignatureAbilities_AreLegalForTheirOwnClass`;
`EveryPassive_HasAUniqueSubclassMatchingItsClass`), `ContractsAndEnumsTests` (byte backing +
numbering). Balance Editor opened via script with no console exceptions; shipped roster validated
via script (exactly the 5 gaps above). Bootstrap reopened. No `docs/site` change (no gameplay values
changed). Not yet verified: a live Play session of the picker and a Balance Editor visual check.

**Fifth change: Classes = selectable only; Peck None-class; two slot columns (Maestro).**
*Supersedes the "Final model" bullets above wherever they mention `PreEquippedBy` / `PreEquipSlot`, or Peck's class mask as the "can forage" source.*
- **Model.** `AllowedClasses` ("Classes") means ONLY "hand-selectable in the picker". Peck is `None` (asset + `PeckAbilitySO` ctor) and is never hand-picked; it arrives through the Peck-slot column.
  `PreEquippedBy` + `PreEquipSlot` (and the `PreEquipSlot` enum) are gone, replaced by `AbilityBaseSO.PeckSlotPreEquippedBy` and `SignaturePreEquippedBy` (`ChickenSubclassFlags`, default None).
  `PreEquippedLoadout`: `PeckSlotClaimants` / `SignatureClaimants` replace `Claimants`.
- **Foraging is data.** Hard rule `PreEquippedLoadout.ClassMayForage(cls) => cls != Assassin` (Predation axiom; a test pins it against `SctTargets.Exempt`). `Forages(cls, passive, all, plainPeck)` = `Resolve`'s Peck slot is a `PeckAbilitySO`;
  `ClassForages(cls, passives, all, plainPeck)` = any passive of the class forages. `Resolve` keeps the empty-Peck-slot safety net (plain Peck for a `ClassMayForage` class) and now ignores a Peck in the Signature column.
  `IsLegalPreEquip` uses `ClassMayForage` for Pecks, not `IsAllowedFor`.
- **Consumers moved off Peck's mask:** `MatchBootstrapper.ResolveLegalLoadout` (sanitiser drops every Peck; after pinning, `!ClassMayForage` strips any `PeckAbilitySO` with a Warn; the old "second Peck stands down" loop was dead and removed; warning loop uses the two claimant lists),
  `MenuUiController` (`CanForage` = `ClassForages`; `SeedForcedAbilities` stray-Peck line removed, `IsAllowedFor` already drops it; bot lobby preview), `AbilityLabLoadout` (see below), comments in `SctTargets`, `BotController`, `AbilityRegistrySO`, `PassiveAbilitySO`.
  **Ability Lab (not in the brief):** the lab deliberately does not force anything, so instead of `Resolve` it keeps its free-pick design and its legality rule is `IsAllowedFor || (Peck && ClassMayForage)`: foragers can be offered Peck, the Assassin never.
- **Validation.** New `PreEquipStatus`: `SameAbilityInBothSlots` (Error), `PeckIsPickable` (Error, ability-level, from `ValidateRoster`). `IllegalPeckSlot` now says the Assassin cannot forage; `IllegalSignature` also covers **a Peck in the Signature column (new rule: Peck belongs in the Peck slot)**.
  `SlotConflict` per column; `MissingPeckSlot` / `MissingSignature` stay Warnings; `CannotForage` / `OffClassAbility` Info. `FindUnreachablePreEquipOnly` checks both columns.
- **Balance Editor.** Abilities table: "Peck slot" and "Signature slot" flag columns (undo/dirty like other cells) with red marks for an Assassin Peck in the Peck column, a Peck in the Signature column, and one ability in both columns of a subclass. A Peck's Classes cell is read-only "None" with the tooltip (editable and red if data says otherwise, so it can be fixed). `VisibleUnderFilter` checks both columns. Save All untouched and not clicked.
- **Migration (YAML by hand, no GUID/.meta changes):** Peck 63/0 and AllowedClasses 0, MarkKill 64/0, Headbutt 0/1, Scrap 0/2, GroundQuake 0/32, SneakySteal 0/128. No `PreEquippedBy:` / `PreEquipSlot:` keys remain under `Assets/`.
- **Locking.** Peck slot and Signature slot are both locked (unchanged `IsSlotLocked` / `SeedForcedAbilities` / `ResolveLegalLoadout` pinning).
- **Verification.** Compiles clean. EditMode 612 run, 611 pass; only failure is the known in-memory-Fatty `RealMap_ShippedClassAssets_SatisfyTheSctAxiom`. Roster check via script: 0 Errors; 4 `MissingSignature` (Slippery, Featherfoot, Hoarder, Spoiler) + 1 `MissingPeckSlot` (Thief); all 8 subclasses resolve as before the migration. New tests cover the two columns, both-slots, Peck-in-Signature, Assassin Peck, `PeckIsPickable`, `Forages` / `ClassForages` / `ClassMayForage` (+ SCT agreement), a hostile-selection `ResolveLegalLoadout` run (reflection) for every shipped passive, and picker depth.
- **Sixth change: class-prefixed subclass enum (Maestro).** Members of `ChickenSubclass` and `ChickenSubclassFlags` renamed `Warrior_Relentless`, `Warrior_Bully`, `Speedy_Slippery`, `Speedy_Featherfoot`, `Fatty_Hoarder`, `Fatty_Bulwark`, `Assassin_Spoiler`, `Assassin_Thief`. Values and bit positions unchanged, so no asset migration (the `.asset` YAML stores ints). Passive asset names, `*PassiveSO` classes and DisplayNames are unchanged. Earlier lines in this entry that use the bare names are prose names.
- **Docs.** GDD 7.1 and the class-essence note reworded; `docs/site/index.html` wording only (two sentences said "Peck's class mask excludes him"; gameplay claims unchanged) — **needs republishing**.

---

## ✅ Menu: skipping the specialization pills no longer dead-ends READY (2026-10-05)

Found while re-testing `develop` after the redesign merge. `NextBtn` on Choose Your Chicken is
never gated (a class is always selected), but only the *class* was seeded: `Passive` stayed null
until a pill was tapped. A player who pressed Next without tapping a pill reached the loadout
with every slot full and a permanently disabled READY reading **"PICK 0 MORE ABILITIES"**
(`ready = missing == 0 && _selection.Passive != null` in `RefreshEquippedState`). The existing
"seed Warrior" line was also a no-op (`default(ChickenClass)` is Warrior).

Fix (`MenuUiController.BuildAll`): when no Passive is selected, seed the current class with
`AbilityRegistrySO.GetDefaultPassiveForClass` via the normal `SelectClassAndPassive` path, so the
default pill shows as selected and forced abilities are seeded. That default is already guarded by
`DataIntegrityTests`. Verified live: default pill = RELENTLESS, Next → fill loadout → **READY ▶
enabled** → Lobby, no errors; EditMode 563/563.

**Test-harness gotcha (extends the note below):** after an MCP EditMode run the Editor can end on
the empty Untitled scene *or* on `AbilityLab` (the Ability Lab tests open it), and that scene change
can land *after* `tests-run` returns, overriding an immediate `scene-open`. Reopen `Bootstrap`,
wait a few seconds, and confirm with `scene-list-opened` before any Play check.

---

## ✅ No more blue screen on Play (2026-10-05)

Pressing Play showed a bright blue sky for several seconds before the menu appeared. The
Bootstrap scene's `Main Camera` cleared to the **default skybox** (Unity default blue), so
anything that delayed the first UI paint showed sky. Changed it to `SolidColor` `#0e0804`
(the `.cw-screen` base colour in `CluckWarsTheme.uss`), so the gap is now the menu's own
background. Scene-only change (`m_ClearFlags 1→2`, `m_BackGroundColor`). The `Game` scene
camera was already solid dark navy `(0.10, 0.12, 0.16)`, so the match start was never affected.

**The delay itself is Editor-only and not game code.** Measured on a warm Editor: Play press →
Bootstrap scene running ≈ **6–7 s** (≈2 s domain reload + ≈4 s asset-pipeline refresh per Play;
the Editor.log shows `Reloading assemblies for play mode`). A cold first Play after opening the
project is ≈20 s. `ProjectInstaller` does nothing blocking, and `MenuUiController` builds the menu
one frame after `OnEnable`, so a built player has no such gap. `EditorSettings` has Enter Play
Mode Options enabled with **no flags** (full domain reload on every Play); turning on *Reload
Domain = off* would remove ~2 s but needs an audit of static state (Zenject, Fusion), so it was
deliberately not changed.

**Verification gotcha:** `tests-run` (EditMode) can leave the Editor on an **empty Untitled scene**.
Any Play check after it tests nothing (no camera, black Game view). Re-open `Bootstrap.unity`
first. Game View captures also go black when the Editor app is unfocused.

---

## ✅ Project opens again — three stacked causes fixed (2026-10-04)

Project would not open (Package Manager error, then compile errors, then Safe Mode). Reproduced
headless with `Unity.exe -batchmode -projectPath … -logFile …` and fixed in this order. Result:
fresh `Library`, **0 package errors, 0 compile errors, EditMode 563/563**. Supersedes the 09-25
note below, whose "corrupt cache" diagnosis was right but incomplete.

1. **`com.ivanmurzak.unity.mcp` 0.93.0 fails Unity's sha512 integrity check** (every attempt, same
   hash; a plain download verifies fine). Pinned to **0.93.2** (healthy; 0.93.1 also exists).
2. **MCP add-ons were version-skewed against core.** The 0.90→0.93.0 bump left `animation`/
   `inputsystem`/`navigation` on 1.2.32/1.0.17/1.0.17 (built for core 0.88). Now **1.2.34 / 1.0.19 /
   1.0.19** (each pins core 0.93.2). They must move in lockstep with core.
3. **Stale `UNITY_MCP_DEPS_4` gate defines → deadlock.** Core 0.93.x gates its assemblies on
   `UNITY_MCP_DEPS_6`; the add-ons are gated only on `UNITY_MCP_READY`. With old defines the core is
   skipped, the add-ons still compile against it → 222 CS0246/CS0234 errors → compile fails → the
   resolver never runs → Safe Mode (the failure upstream documents in `NuGetConfig.cs`). Broken by
   removing the stale defines, running the core's own "Force Resolve NuGet DLLs" (restores McpPlugin
   8.4.0 → **8.6.0**), then `RecompileGate.EnsureReadyDefine()` (sets `UNITY_MCP_READY;UNITY_MCP_DEPS_6`
   on all 19 groups). All committed, so a fresh clone is consistent.

**Local machine cache (not in git):** `%LOCALAPPDATA%\Unity\Caches\bee` — Unity's *shared* compile
cache, outside `Library` — held **201 zero-filled artifacts**, so `[CacheHit]` restored dead DLLs
(`BadImageFormatException` on a different assembly each run, surviving `Library` wipes). Quarantined
as `Caches\bee.corrupt-20261004` (safe to delete). If `BadImageFormatException` ever reappears, check
this folder first, not just `Library/Bee`.

**Lesson for next time:** after any MCP package bump, bump all four `com.ivanmurzak.unity.mcp*`
together and confirm `ProjectSettings` defines match the core's `NuGetConfig.DependencyGenerationDefine`.

---

## ⚠️ Unity MCP bridge down + local build cache corrupted (2026-09-25) — no source errors found, but Unity-side verification blocked

Asked to fix compile errors and test the game on `claude/cluck-wars-menu-ui-a62862` and
`develop`. The `ai-game-developer` MCP bridge (`http://localhost:21325/...`) refused every
connection even though the Unity Editor process was running. Root cause traced via
`%LOCALAPPDATA%\Unity\Editor\Editor.log` (the live Editor's own log — read directly since the
bridge itself was unreachable):

- The Editor's `InitialRefreshV2(ForceSynchronousImport)` on this launch triggered a full
  ~8-minute reimport (this is the same session where the `com.ivanmurzak.unity.mcp` package
  auto-updated 0.90.0 → 0.93.0 — see the `chore(mcp)` commit on this branch).
- Mid-reimport, Unity's Tundra/Bee script compiler hit a corrupted intermediate artifact —
  `Library/Bee/artifacts/mvdfrm/UnityEditor.TestRunner.ref.dll_....mvfrm` — throwing
  `System.BadImageFormatException` and failing the Tundra build twice (`ExitCode: 3`,
  `--continue-on-failure`). `Library/ScriptAssemblies/UnityEditor.TestRunner.dll` on disk is
  now literally all zero bytes.
- This cascaded: `UnityEngine.UI.dll` — a dependency compiled from package source, not a core
  engine module — never got produced either, and **`Assembly-CSharp.dll` (our own game code)
  never compiled at all** in this session. Confirmed by running `dotnet build
  Assembly-CSharp.csproj` standalone: all 74 resulting `error CS0234`/`CS0246` are in
  `Assets/Photon/Fusion/Runtime/**` (third-party) and are 100% explained by the missing
  `Library\ScriptAssemblies\UnityEngine.UI.dll` reference — **zero errors anywhere under
  `Assets/_Game/**`.** This is a local build-cache corruption, not a source-code regression,
  and it's why the MCP bridge was unreachable (the Editor never finished a clean compile).

**No fix applied** — the standard remedy (close the Editor, delete `Library/Bee`, reopen so
Tundra does a clean rebuild) means killing Maestro's live Editor process, which this session
had no way to confirm was safe to do (unsaved scene/Play Mode state unknown) and no way to
relaunch/drive interactively afterward. Flagged for Maestro rather than done unilaterally.
Git hygiene for both branches was still completed and pushed — see commit `chore(mcp): Unity
MCP 0.90.0 -> 0.93.0` on `claude/cluck-wars-menu-ui-a62862`. **Next agent: don't trust "no MCP
errors" as a green signal by itself — check `Library/ScriptAssemblies/Assembly-CSharp.dll`
actually exists and is non-trivial in size before believing a compile succeeded.**

---

## ✏️ Ability descriptions no longer mention damage (2026-09-12) — copy only

Three `Description` strings still described the pre-v0.4 HP model. Rewritten (via
`narrative-designer`) to say what the shipped code does. No gameplay, cooldown or balance
field was touched.

| Asset | Was | Now |
|---|---|---|
| `TurtleMode` | Absorbs 80% of incoming damage at quarter movement speed. | Shuffles along at a turtle crawl - quarter speed for 2s. |
| `EggShell` | Seals you in an egg - immune to damage, but you cannot move. | Seals you in an egg for 2s - you cannot walk or turn. |
| `RollPush` | …out of the path. No damage. | …out of the path. |

Swept every other ability and passive: the only remaining hits are Featherfoot's "Immune to
pile slow" (real) and Mark/Kill's "fatal execute" (the execute is a real removal, not HP).
`docs/site/index.html` quotes all three and was updated to match, along with removing
Turtle Mode's "Damage resistance 80%" stat row and the `stale` flags.

### ⚠️ Open design gap this surfaced: Turtle Mode and Egg Shell protect nothing

The copy could not honestly keep a defensive clause because **there is no defensive
effect in code.** `468bf1d` (HP removal) deleted `DamageResistance` / `DamageImmune` and
left both as "no-op stubs for plan 4"; nothing replaced them. Turtle Mode is only
`MoveSpeedMultiplier = 0.25`; Egg Shell is only `MovementLocked`. Stuns, roots, knockback
and steals all land through both, so as shipped each is a pure self-penalty. GDD §7.2 still
states the intent (control resistance / invulnerability). Restoring an effect is a
`mechanics-designer` call, solved against the Oracle — not a copy fix.

## ✅ Ability Lab now ships, gated behind Developer Mode (2026-09-04) — 562/562 green

The lab was Editor-only. Maestro wants to judge ability feel **on the Pixel 9**, where there
is no Editor menu to launch a scene from, so it now ships in Windows and Android builds and
is reached from the main menu when Developer Mode is on.

### The finding that shaped the whole change: IMGUI is dead in player builds

The lab's controls were `GUILayout` widgets in `AbilityLabHud.OnGUI`. **Every one of them
would have done nothing in a build — Windows as well as Android.**

`ProjectSettings.activeInputHandler` is `1` ("Input System Package", old Input Manager off).
The Input System package's own docs are explicit:

- `KnownLimitations.md`: "The Input System cannot generate input for IMGUI."
- `UISupport.md`: with that setting "the `OnGUI` methods in your player code won't receive
  any input events" — and "Editor GUI code is unaffected", which is exactly why nobody
  noticed while the lab was Editor-only.

Only **input** is missing; **drawing still works**. So the split is:

- **Read-only telemetry stayed in IMGUI** (`AbilityLabHud`) — a per-frame text dump of live
  networked state is what immediate mode is good at, and it renders fine on device.
- **Everything interactive moved to UI Toolkit** — new `AbilityLabPanel` +
  `Assets/UI/AbilityLab.uxml` + `Assets/UI/Styles/AbilityLab.uss`, which is the stack the
  rest of the game's UI already uses and the only one that receives pointer input.

### Also fixed on the way

- **Latency was unmeasurable on a phone.** `SampleAbilityPresses` read `Keyboard.current`,
  so with no keyboard attached no press was ever stamped and press→cast read `—` — the one
  number the device test exists to produce. It now watches the rising edge of
  `IInputProvider.GetAbilityHeld(slot)`. Deliberately **not** `GetAbilityNPressed()`: those
  are one-shot, and reading them here would consume the latch and swallow casts out from
  under `FusionNetworkService`.
- **No EventSystem in the lab scene.** No scene in the project has one; each UI Toolkit
  controller creates one at runtime, and the one `MenuUiController` makes dies with the
  scene load. Without it both the lab panel *and* the touch joystick would have been inert
  in a build. `AbilityLabPanel.EnsureEventSystem` follows the existing idiom.
- **Leaving the lab has to shut the runner down.** `FusionNetworkService.StartAsync` refuses
  while a runner is live, so a MENU that only loaded the scene would leave PLAY SOLO silently
  doing nothing.

### What changed

- Un-fenced all four `Assets/_Game/Scripts/AbilityLab/*.cs` (`AbilityLabMenu.cs` and
  `AbilityLabTests.cs` stay in `Editor/`).
- `PlayerPreferences.DeveloperModeEnabled` (`CluckWars.DeveloperMode`), default **off**,
  cached and honoured by `ResetCache()` like its two neighbours.
- `AbilityLab.unity` enabled in Build Settings, **last** so Bootstrap/Game/Map indices hold.
- `#DevRow` / `#AbilityLabBtn` on `MainMenu.uxml`, shown only when the gate is on and
  re-read on every `ShowMainMenu()`; `#DeveloperModeToggle` on the Character Select options
  row next to Ability Range Guides.
- `AbilityLab.unity` gained `TouchControlsHud` (order 95) and `AbilityLabUI` (order 96),
  wired the same way `Game.unity` does it — so the lab is driven through the **real** cast
  path, not a substitute one.

### Tests

`ProjectConfigTests.BuildSettings_StartAtBootstrap_ThenGame_ThenBakedMap` →
`…_ThenAbilityLab`, extended to pin the **exact four-scene list in order** rather than
loosened to "3 or more" — the ordering invariant is the reason it exists. Plus a new
`AbilityLabShips_SoDeveloperModeMustDefaultOff` next to it, and `DeveloperModeTests`
(4 tests, modelled on `ReducedMotionTests` including its restore-the-developer's-PlayerPrefs
discipline). 557 → 562.

### Verified in Play Mode (not on device)

Sheet binds all controls; ignore-legality flips the pool 8 ↔ 29 for Warrior; both sliders
drive `Time.timeScale` and `DummyResetSeconds` with labels tracking; Patrol writes through
to the dummies; MENU shuts down and lands on Bootstrap; the gated button shows/hides with
the preference and `OpenAbilityLab` refuses when it is off.

### Open

- **Not exercised on the Pixel 9** — no device access this session. The IMGUI verdict is
  from the package docs plus `activeInputHandler`, not from a device run.
- **The options row is `display: none` in portrait** (`CluckWarsTheme.uss`), so the
  Developer Mode toggle is landscape-only. That USS comment also claims the app is
  landscape-locked, which `ProjectSettings` contradicts (`allowedAutorotateToPortrait: 1`,
  `defaultScreenOrientation: 4`). One of the two should be made true — Maestro's call.
- ~~Reduced Motion still has no UI control~~ — now on the Settings sheet (2026-10-06).

---

## ✅ Mark/Kill was inert in the shipped game — fixed (2026-09-04)

Found by the new Ability Lab on its first full-registry sweep. The Assassin's locked
signature had **never worked**: every press logged an Error, consumed the cast and started
the cooldown, and marked nothing.

### Root cause

`MarkKillAbilitySO` resolves its state machine off the caster
(`caster.GetComponent<AssassinExecute>()`, in both `OnActivate` and `IsUsable`), but
`AssassinExecute` was on **no prefab and no scene**, and nothing added it at runtime — the
component's guid appeared nowhere in the project outside its own `.meta`. The class was
written, tested against, and referenced by name in five other files; it was simply never
attached to anything.

### Fix

`AssassinExecute` added to `Assets/_Game/Prefabs/Chicken.prefab` via the Editor, so Fusion's
baker rebuilt `NetworkObject.NetworkedBehaviours` (8 → 9 entries). `Doppelganger.prefab` is a
variant and inherited it automatically, rebaking to 9 as well — harmless on a decoy, which
never casts (`IsDecoy` gates `AbilityController`), and it keeps the variant's networked
layout aligned with its base.

**No `.asset` value changed**, so `docs/site/index.html` needed no update.

Saving the prefab also made Unity re-serialize it against scripts that had already landed:
stale `BotController` fields dropped (`_thinkInterval`, `_dangerRadius`, `_huntRadius`,
… — all removed by `e2e4d5a`'s per-class personalities), and `_stalkStandoffFraction: 0.8`
plus new `[Networked]` fields on `ChickenController` / `ChickenCargo` written out. Every one
matches its C# default; no behaviour changed.

### Live verification (Ability Lab, Play Mode)

Assassin + Mark/Kill in slot 0, one dummy at 4.00m and isolated: `IsUsable = True`,
`BotTryActivate(0) = True`, `MarkedTarget` → a real id resolving back to the intended
target, arm timer running, no Error logged.

### The regression guard — and why the existing one missed this

`ProjectConfigTests.ChickenPrefab_HasEveryComponentTheGameplayLoopResolves` asserts exactly
this class of fact, and sat green through the whole bug: it is a hand-written `Require<T>`
list, and nobody added a line for `AssassinExecute`.

The new gate is source-derived instead —
`AbilityWiringGateTests.EveryComponentAbilitiesResolveOnTheCaster_IsOnTheChickenPrefab`
scans `Assets/_Game/Scripts/Abilities/*.cs` for `caster.GetComponent<T>()`, and requires
each `T` on `Chicken.prefab` (and, when it is a `NetworkBehaviour`, inside
`NetworkedBehaviours` — the quieter half of the same bug, where `GetComponent` succeeds but
no `[Networked]` state replicates). It keys on the **receiver**, so
`networkObject.GetComponent<T>()` on a just-spawned prefab is correctly ignored. An ability
that reaches for a new component on the caster is covered the moment it is written, with no
list to update.

Proven to bite: with `AssassinExecute` temporarily removed, the test fails with the
add-it-to-the-prefab message; restored, the whole EditMode suite passes.

---

## ✅ Ability Lab dev scene (2026-09-04)

Maestro: *"Create an ability test scene… let me use the ability to check feedback,
responsiveness, and also spawn a dummy chicken to receive the effects (reset each X
seconds)… expand it so that I can launch with a full set of abilities."*

### Shipped

`Assets/_Game/Scenes/AbilityLab.unity` — opens and Plays directly, no Bootstrap handoff.
A flat plane sized to `MapGenerator.ArenaHalfSize`, one player chicken on the mark, up to
three dummies at authored distances, one food pile, and an IMGUI panel (F3).

New scripts under `Assets/_Game/Scripts/AbilityLab/` (all `#if UNITY_EDITOR`):
`AbilityLabBootstrapper`, `AbilityLabDummy`, `AbilityLabHud`, `AbilityLabLoadout`.
Editor entry point `Cluck Wars / Test / Ability Lab` (`AbilityLabMenu.cs`).

- **Instrumentation:** press→cast latency (ms), measured active-window length, per-slot
  cooldown + live refusal reason, `LastCastHitCount` with a real whiff/`n/a` distinction
  driven by `AbilityBaseSO.ReportsCastHits`.
- **Dummies:** reset on a live-editable timer (default 5s) or on `T`; freeze / patrol
  toggles; restocked with cargo each reset.
- **Loadout:** passive + all four slots hot-swap live; class swap respawns; ignore-legality
  toggle. QoL: zero-cooldown toggle, time scale down to 0.1x.

**Verified:** all 29 active abilities cast and all 8 passives equip (37/37), including the
three zone abilities. EditMode suite **556/556**, 10 of them new (`AbilityLabTests`).

### Three spec assumptions the code overturned

1. **"No GameManager"** was impossible. `FusionNetworkService.Update` blanks every latched
   ability press, and both `ChickenController` and `AbilityController` return early in
   `FixedUpdateNetwork`, while `GameManager.Instance` is null — no manager means no input,
   no movement and no casting. The lab spawns one and holds `MatchTimer` open. With no
   `PlayerBase` in the scene there is still nothing to win.
2. **"Spawn the dummy without `BotController`"** was impossible — it is baked onto
   `Chicken.prefab`. It self-gates on `IsBot`, so the dummy spawns with `IsBot = false`
   (the opposite of the brief's `IsBot = true`, which would have handed it the full AI).
3. **Class could not be hot-swapped.** `ChickenController` resolves its `ChickenStatsSO`
   once in `Spawned` and nothing watches `Class`, so a live write gives one class's stats
   with another's silhouette. Class respawns; the loadout still hot-swaps.

No shipped gameplay code or `.asset` value was modified. `SetSlots`' null-ignoring
semantics were left alone — the lab always supplies four non-null abilities, so no new
`AbilityController` setter was needed.

Build Settings: added **last and disabled**, so `Bootstrap = 0 / Game = 1 / Map = 2` are
unchanged and it never ships. `ProjectConfigTests` already enforces exactly three *enabled*
scenes, which is what makes "disabled" the only correct choice.

**Outstanding Maestro wiring:** none required — the scene is self-wiring. Optional: author
a launch loadout on the `AbilityLab` GameObject's `AbilityLabBootstrapper` (class, passive,
four slots, dummy count/distances) to have it start on a specific kit.

Usage: `docs/TESTING.md` → "Ability Lab (dev scene)".

---

## ✅ Mechanics compendium site + slot-model simplification (2026-09-04)

Maestro: *"Documentation, even in Notion, is now huge and hard to read and explain to
people. I want an interactive site showing all the mechanics."* Then, after reading it:
four corrections, three of which are **design changes**, not site copy.

### Shipped — `docs/site/index.html`

A single self-contained HTML file (no build step, ~114 KB) covering 13 sections: overview,
core loop, the SCT axiom, roster, a filterable 37-entry ability codex, loadout rules,
steal/control, the execute, an interactive SVG arena, jump traversal, casting feel, the
technology stack, and design notes. Five real interactives (roster comparator, codex with
detail drawer, loadout builder that enforces the real slot rules, layered arena map,
steal + jump + centre-pile solvers).

Visual identity is inherited from `ART.md` §6.1–6.2 rather than invented. **Every number is
read from the shipped `.asset` files and gameplay constants, never from GDD prose** — which
is how the discrepancies below surfaced.

**Standing instruction: this site is a living document and must be updated whenever the
docs or gameplay assets change.** Recorded in `CLAUDE.md` (quick-start step 6) and
`memory/mechanics-compendium-site.md`. Published Artifact:
`https://claude.ai/code/artifact/05381fe1-607a-4096-ac2d-2901c026f036`.

### Design changes made this session

1. **Slot model simplified (GDD §7.1 rewritten).** The old rule made slot pressure vary by
   specialization and was genuinely hard to hold in your head. Now uniform: the **class**
   determines the forager slot (none for the Assassin), the **specialization** determines
   the signature slot, and the player picks the rest — **2** for a forager, **3** for the
   Assassin, always.

2. **The three pending Peck-variant signatures are retired** (GDD §5.3,
   `class-essence-and-signatures.md` §3). Direct consequence of #1: a specialization cannot
   grant a forager, because the forager answers to the class. The per-class foraging
   variation those variants were reaching for **already exists** as each class's authored
   `PeckAmount` / `PeckCooldown`. The Agile, the Anxious and the Hauler now need *ordinary*
   signature abilities — the fantasies in the design doc are still the right brief.

3. **Arena density flagged as an open problem** (new GDD §3.9, §11 item 2c). Four chickens
   on a 51.3 m square in 45 s rarely meet, so the control-and-steal systems the whole v0.4
   redesign exists to serve go unexercised. Accepted for now, **must be solved**. Four
   levers documented (shrink arena / pull objectives inward / raise player count / funnel
   with geometry); none chosen, because we do not yet know whether the encounter *rate* or
   the *readability* of encounters is what is wrong. First question for a human playtest.

4. **Class essences surfaced as the cause of each kit** (site §04, sourced from
   `class-essence-and-signatures.md` §2). Each class now shows its essence, its mechanical
   contract, and 3–4 concrete pieces of evidence that the ability list follows from it —
   including where it *fails* (Wing Slam's 12 s cooldown on the spam class).

### Added later the same day — §13 "AI in the build"

Maestro: *"create a section to describe the usage of AI in the development, organization,
rules and technologies used."* Sourced from `.claude/agents/` (15 specialists), the routing
table in `CLAUDE.md` (then `.claude/CLAUDE.md`), `.mcp.json`, `docs/CONVENTIONS.md` and
`docs/ANTIGRAVITY_CLI_GUIDE.md` — not written from memory.

Four blocks: **organization** (the 5-step triage → execute → review → record loop, and the
roster grouped by discipline), **rules** (interfaces, authority gates, the silent-failure
sorting rule, design-decisions-are-tests, write-the-decision-next-to-the-code, commit
hygiene), **technologies** (orchestration, the Editor MCP bridge, the delegated
implementation CLI, local ComfyUI/Blender generation, the memory store, verification), and
**four published failures** — the unattached zone visuals, the inert wing axis, the
Shadowstep class-mask drift, and the balance harness that fed itself hardcoded stats.

The section's thesis, and the reason it is worth publishing: *none of those four were
reasoning failures — they were verification failures.* The model was rarely the bottleneck;
the harness around it was. Section renumbering: Design Notes 13 → 14.

### Data discrepancies found while building (docs vs. shipped assets)

- **Foraging rate.** GDD's Collect column (3.2 / 3.0 / 2.6 / 1.7) is a stale solve. Shipped
  is `PeckAmount / PeckCooldown` → 3.30 (Warrior) / 3.90 (Speedy) / 3.85 (Fatty). There is
  **no passive collection** — GDD §10's "stand on a pile, cargo fills" is wrong; foraging
  *is* Peck. The Assassin therefore has no forage mechanism whatsoever.
- **Centre-pile opening.** Computed from the shipped 7.8 m footprint (not the GDD's
  pre-shrink 12 m table), the fortress phase ends at **~72 %** remaining and the map is
  fully open by **~31 %** — independently confirming GDD §3.6's worry that a linear
  footprint opens the arena too early.
- `ARCHITECTURE.md` still documents HP, damage and a procedural UGUI Bootstrap menu — all
  retired. Not corrected this session; flagged here.

### Bugs fixed in the site itself

- Section `#arena` and its `<svg id="arena">` collided, so the map drew into the section
  instead of the SVG.
- `/**/` inside a JS header comment closed the comment early and killed the whole script.

> ⚠️ **Preview-pane note:** the in-app browser's screenshot capture returns solid black for
> parts of this page while the DOM renders correctly. Verify with `getComputedStyle` /
> DOM queries, not screenshots.

---

## ✅ Ability feedback audit + fixes (2026-08-27/28) — 531/531 green

Maestro: "review the ability feedback with the review routine and /user-testing, focus on
complex abilities like Dive Bomb and Feather Trap, follow the Notion design but also find
gaps that need solving or redesigning." Then: "fix whatever you detected."

Suite went **451 → 524** across the session (+73 tests). Dive Bomb travel/landing is still
in flight at time of writing; everything else below is landed.

### The two findings that mattered most — both invisible to every check that existed

1. **`AbilityZoneVisuals` was attached to nothing.** The component that draws a zone's edge
   ring and expiry drain was never added to `AbilityZone.prefab`, so **Feather Trap and Root
   Egg rendered nothing at all** — a 3.6 m, 5 s slow cloud with no tell whatsoever. You
   learned where a trap was by already being slowed inside it. `FEEDBACK.md` cases 22 and 23
   were marked ✅ shipped; both were false. No test could catch it: a missing prefab
   reference is not a code path. Same failure class as the bot-loadout staleness bug.

2. **The wing axis was documented wrong, and every wing animation in the game was a no-op.**
   `CastArchetypeClipGenerator`'s docblock claimed wings use local Y mirrored, and claimed it
   was "measured off the shipped clips, not guessed". Y is the wing's *roll* axis — the child
   bone sits on it, so `WingL Y+40` and `Y−40` both leave the wingtip at its exact bind
   position. Real motion is X (elevation) and Z (sweep); Neck/Head Z is likewise inert.
   Consequence: **5 of 8 cast archetypes were mutually indistinguishable**, because the design
   leans on wings for silhouette separation. Nothing detected it — no error, no warning, and
   every per-frame feature assertion passed, because *a wing that never moves cannot violate a
   relationship.* The original author correctly saw that shipped clips put values on Y; they
   never checked whether those values did anything.

### Landed

- **Zone visuals** on `AbilityZone.prefab`. Feather Trap and Root Egg now render.
- **Attribution + Drag/Snare split.** New `HitAttribution`; `ControlVfx.Snared = 1 << 3`
  (Drag = `Slowed && !Snared`, so no consumer re-derives). Drag = pile 0.80 / collision 0.75,
  no enemy agency, no deadline; Snare = ability slows, enemy agency, zone-sourced ones carry a
  real deadline. Differentiated on **presence and motion, not hue** (Snare keeps a pulsing
  ring; Drag drops the ring, keeps static streaks) so it survives greyscale and sound-off.
  **`AbilityZone` pushes the zone's own position, not the owner's** — avoids the §1.6
  information leak *and* is the truthful proximate cause; standing inside the trap makes
  `TryBearing` decline rather than spin an arrow.
- **Cast archetypes wired.** 8-archetype enum + `None` on `AbilityBaseSO.CastMotion`, all
  **37** ability assets populated (not 29 — 8 passives live in `Abilities/Passives/` and had
  silently defaulted to `Lunge`, the zero value: the Quick Drop `BotRole` bug's exact shape).
  32 clips regenerated against *measured* axes. `ChickenAnimator` routes through 8 `Cast_*`
  states with per-class clips via `AnimatorOverrideController`. Dead `AbilityAnimationClip`
  field removed (declared Phase 6, never read).
- **`CanActivate` pre-commitment gate.** Refuses the press before `ActiveSlot` /
  `ActivationTimer` / `SetCooldown`, so a wiring bug no longer burns a full cast and cooldown.
  Bots now retry instead of going quiet for 11 s.
- **4 silent guards + 3 `onBeforeSpawned` leaks surfaced.** The 4th (Smoke Roost) ran *after*
  `caster.VisualOpacity`, so the player faded convincingly while no cloud spawned. The leaks
  abandoned an already-spawned `NetworkObject` whose `LifetimeTimer` was never set — inert
  networked objects persisting the whole match.
- **`ChickenVFX`** migrated off the known-broken `ActiveSlot` edge-detect to `LastCastEventId`.
- **Reduced-motion preference** (`PlayerPreferences.ReducedMotionEnabled`), honoured by
  `MatchCamera`. Required, not optional — see the panel note below.
- **Assassin ground penetration** (15 cm on Lunge) traced to forward *body pitch* driving its
  long chest plumes down — not tail or wing plumes, which was the initial hypothesis.
  Generator now bakes the skinned mesh and bisects a per-class clamp against a floor plane.
  *Bones are not geometry, and only geometry can clip.*
- **Doc drift** corrected in `FEEDBACK.md` / `ART.md` (stale radii and offsets post reach-scaling,
  missing `Capsule` row, §6.10 still describing HP/damage-triggered stun).
- **`CONVENTIONS.md`** gained the silent-failure sorting rule, plus a pre-commitment rank above
  its corollaries now that `CanActivate` exists.

### Synthetic panel (5 segments × 10 personas — simulated, not real research)

Report: https://claude.ai/code/artifact/1b2d287e-29c1-41fa-a1fc-1d1d3b6aadf7

Two splits changed decisions rather than confirming them:
- **The vestibular persona prefers the teleport** and is glad the landing impact is absent —
  the inverse of the competitive consensus. This is why the arc is gated on reduced-motion
  rather than shipped unconditionally.
- **Casual mobile flipped "did my throw land?"** from split/deprioritise to a near-universal
  want. Android is a committed shipping target, not a fringe segment.

### Open

- **Dive Bomb travel + landing impact — landed and verified.** 531/531 green
  (524 + 7 in `JumpTravelFeedbackTests.cs`), run after the MCP reconnected.

  Catch-up formulation, *not* a scripted arc: `Chicken.prefab` has
  `DisableSharedModeInterpolation: 0`, so remote peers already see the teleport as a slide and
  an arc on top would double the travel and read as lag. `[Networked] byte JumpEventId`
  discriminates from `RPC_TeleportTo` at round reset (`GameManager.cs:658`), which would
  otherwise look like the chicken skating home. `UpdateKnockback` was renamed to
  `UpdateImpactShockwave` (doc references in `AbilityRangeIndicator.cs` and `HitFeedback.cs`
  retargeted). Reduced motion gates both halves; the *knockback* ring is deliberately left
  ungated — a ground ring is not the screen movement the preference exists for, and that line
  is this beat's ruling, not a general rule that all ground rings gate.
- **Spine Coat attribution gap — confirmed from source, scoped, not deferred.** Its steal and
  knockback fire from `CheckCollisionSlow`; its only `LastCastEventId` bump is at *arming* time,
  far outside the 0.25 s window. So its victim gets flash, squash, shake and cargo text but
  **no motion lines and no bearing arc** — the one impact that hits from a direction and
  refuses to say which. Awaiting a cost call from Maestro. See `FEEDBACK.md` §7.2 note B.

  **Cost scoped (not built): low — ships in a normal session, does not need its own pass.**
  Neither obvious fix works: `CheckCollisionSlow` runs behind `HasStateAuthority` on the
  *thief's* peer, and `NotifyCargoLoss` knows the amount but never the thief. The fix is a
  third push point at `ChickenCargo.RPC_DrainStolen` (line 477), which already receives and
  validates `thiefId` — store it as `[Networked] NetworkBehaviourId` plus a bumped one-shot
  byte, bumped only *after* the drain succeeds. ~30–40 lines in one file, ~5 bytes per
  chicken, no call site moves. It also covers Snatch / Sneaky Steal / Scrap / Thief, which
  would then receive `NotifyAttacker` twice per steal — absorbed by construction, since
  `RecordAttribution` clears `_impactPending` on the first claim and plays no second beat.
  **Add a `HitAttribution` test pinning that double-record no-op first** — the whole cost
  estimate rests on that property and nothing currently asserts it.
- **Two playtest obligations** in `FEEDBACK.md` §7.2: pile-drag now has no onset event (do
  **not** solve by re-adding the Drag text — that suppression is what makes Snare text mean
  something), and the hitbox-mismatch read on the Dive Bomb arc.
- **`ChickenVFX.LateUpdate` has no `Object == null || !Object.IsValid` guard**, unlike its
  siblings. Not a regression — the old code had the same exposure. Filed, not fixed.
- **`~40 juice constants` still outside `FeedbackTuning`** (ring geometry, particle tuning,
  per-effect lifetimes). Colour, shake and text are centralised; geometry is not.
- **Committing:** `Chicken.controller` and `ChickenClassRegistry.asset` need care — animator
  **transition order is load-bearing**. The generic `Cast` fallback tests only the trigger, so
  any merge that reorders it ahead of the archetypes makes all 8 play the same clip *while
  appearing to work.*

## ✅ RPC hardening + per-tick physics removal (2026-08-25, continued 2026-08-29) — 531/531 green

Three fixes from `code-architect`'s architecture review, plus a fourth (§4) that finished the
`RpcSources.All` sweep on 2026-08-29. **Not yet reviewed or committed.**

**Baseline note:** the suite was **429** before this work, not the 432 recorded below — a
concurrent session's in-flight `MenuUiController.GetPassiveInfo` refactor had already changed
`ContractsAndEnumsTests` / `CoreLogicTests`. 429 + 22 new = **451/451, 11.7 s**. Nothing was
red before or after. `MenuUiController.cs`, `ContractsAndEnumsTests.cs` and `CoreLogicTests.cs`
are modified in the working tree by that other session — **not part of this change.**

### 1. `RPC_AddFood` and `RPC_TeleportTo` trusted every caller (CRITICAL)

Both are `RpcSources.All`. `PlayerBase.RPC_AddFood` guarded only `amount > 0`, so any connected
client could call `someBase.RPC_AddFood(9999)` and win instantly; `ChickenController.RPC_TeleportTo`
had no sender check at all, so any peer could teleport any chicken anywhere.

- **New `BaseDepositRules`** (`Scripts/Gameplay/BaseDepositRules.cs`) — pure static predicates
  (amount bound, planar proximity, corner allegiance), testable with no live `NetworkRunner`,
  the same split `StealMath` / `BotTactics` / `AbilityAim` use.
- **The amount bound is derived, not invented:** `DepositRatePerSecond × FlushSeconds ×
  MaxDepositRateMultiplier` = 9 × 0.25 × 8 = **18**, comfortably under the 40 win target. The
  0.25 s flush window is now one shared constant (`ChickenCargo` reads it too) so sender and
  receiver cannot drift apart, and `MaxDepositRateMultiplier` is pinned to
  `QuickDropAbilitySO.DepositRateMultiplier`'s `[Range]` ceiling by a test.
- **Trusted / untrusted split:** `GameManager.AwardMatchEndBonuses` runs on the authority and
  banks into a possibly-distant home base, so it now uses the new `PlayerBase.AddFoodAuthoritative`
  (direct write, asserts `HasStateAuthority`). Leaving it on the RPC would have silently eaten
  the Spoiler bonus once the proximity check landed.
- **Bot attribution — the trap, and it is NOT what the spec assumed.** See "Design deviations".

### 2. `CheckCollisionSlow` ran a physics query every tick

`Physics.OverlapSphereNonAlloc` + `GetComponentInParent` per chicken per tick — the last
`Physics.Overlap` in the per-tick path. Now iterates the capped 4-entry `ActiveControllers` list
like `CheckAuraSlow` directly below it. `ChickenController.cs` was added to the
`AbilityAimTests.NoAbilityScript_CallsPhysicsOverlapDirectly` lock. `_overlapHits` removed.

**Balance note:** range is now measured to the other chicken's transform pivot rather than to its
capsule surface, so contact registers roughly one collider radius (~0.48 m) later. Same shift, same
reasoning, `AbilityZone` documented when it made this move. `CollisionSlowRadius` is 1.2 m against
a 0.96 m body diameter, so "two chickens touching" is now literally what the constant says.
Decoys are deliberately still included — they sit on the Chickens layer and the old query found them.

### 3. `_verticalVelocity` was not rollback-safe

Was a plain `private float` on `ChickenMovement` (a pure C# class, so it cannot carry
`[Networked]`), ticked every `FixedUpdateNetwork` and therefore outside predicted state: each
resim re-integrated gravity on a value rollback never restored. Now
`[Networked] ChickenController.VerticalVelocity`, read/written through `_owner` exactly like
`ExternalDisplacement`. The `isGrounded` / `ClampInsideArena` interaction was left untouched.

### 4. `RPC_DrainStolen` trusted every caller (CRITICAL) — 2026-08-29

The last `RpcSources.All` hole from `adr/0002` §5. `ChickenCargo.RPC_DrainStolen` guarded only
`amount <= 0 || Cargo <= 0`, so any peer could call `someChicken.Cargo.RPC_DrainStolen(9999)` and
empty any rival from anywhere, bypassing the steal mechanic entirely.

*(The other RPC that §5 lists, `ChickenCombat.RPC_ApplyDamage`, no longer exists — it went in the
13 Aug combat rewrite. The ADR is stale on that point; nothing to do.)*

- **New `StealRules`** (`Scripts/Gameplay/StealRules.cs`) — the same pure-static split as
  `BaseDepositRules`: amount bound, reach bound, planar proximity, drift margin, no Fusion types,
  fully EditMode-testable.
- **The receiver cannot infer the thief, so the RPC now names it.** The call lands on the
  *victim*; `info.Source` is a `PlayerRef`, and every bot shares `PlayerRef.None`, so a
  sender-only rule cannot tell one bot thief from another. Signature is now
  `RPC_DrainStolen(float amount, NetworkBehaviourId thiefId, RpcInfo info = default)`, resolved
  through `Runner.TryFindBehaviour` — the mechanism `RPC_TransferAllToBountyBag` in the same file
  already used. Attribution then mirrors `PlayerBase.TryResolveDepositor` exactly:
  `info.IsInvokeLocal ? HasStateAuthority : InputAuthority == info.Source`. **Not**
  `Object.StateAuthority`, which reports `[Player:None]` in `GameMode.Single` — same trap as §1.
- **Both bounds derive from `AbilityRegistrySO.All`, never authored here.** Amount = max
  `NominalStealAmount` × max passive `MaxStealMultiplier` = 8 (Dive Bomb) × 1.6 (Thief) =
  **12.8**. Deliberately the product of two independent maxima rather than a legal pairing: Dive
  Bomb is Warrior-only and Thief is Assassin-only, so 11.2 is the real ceiling, but teaching a
  security bound about loadout legality would couple it to balance rules. An unresolved registry
  logs an `Error` and skips the magnitude/range checks rather than rejecting every steal —
  same graceful degradation as `PlayerBase`'s missing-`MatchConfigSO` path.
- **The range check is NOT uniform, and a naive one silently breaks Dive Bomb.**
  `RollTrampleAbilitySO` is `AimShape.Capsule`, so `ResolvesBeforeJump` is true: the lane is
  scanned from the take-off pose, `OnActivate` sends the RPC, and only *then* does the chicken
  teleport up to `JumpResolver.ShortDistance` further on. Measured against plain authored reach,
  every real Dive Bomb steal would have been rejected — with zero red tests, the same failure
  shape as §1's `AwardMatchEndBonuses`. `StealRules.Reach` adds the jump allowance keyed off the
  existing `AbilityBaseSO.CastPoseIsUnreconstructable`, so a future gap-closing steal inherits it
  without anyone remembering to special-case it.
- **There are five callers, not the four the spec assumed.** Spine Coat's steal-back fires from
  `ChickenController.CheckCollisionSlow` on contact, not from any ability's `OnActivate`, and has
  `AimShape.None` so it contributes no reach. It now declares `NominalStealAmount` so the amount
  bound stays honest, and `StealRulesTests` greps the caller set so the list cannot drift again.
- **Drift margin covers knockback, not just walk speed** — Snatch shoves the very target it robs,
  in the same loop, so `DriftSpeed` folds `ExternalDisplacement` in on top of `MoveSpeed`.

**Test count, and a repeat of §1's baseline lesson:** `senior-dev` reported **476/476**, measured
against the 451 baseline this section originally recorded. That baseline was already stale — the
2026-08-27/28 ability-feedback session had taken the suite to 531. Re-run unfiltered by
`code-architect` after the fact: **531/531 green, 11.6 s, zero failures**, with the new coverage
present and passing (`StealRulesTests` 23, plus 2 `RpcDrainStolen` cases in `RpcHardeningTests`).
Trust a number you measured yourself; concurrent uncommitted sessions move this target constantly.

`ChickenMovement` now holds **no** mutable instance fields at all; a test enforces that, since
anything it carries across ticks is invisible to rollback by construction.

### Live verification (solo run, Game.unity, 2 rounds)

EditMode cannot exercise `RpcInfo`, and a wrong attribution rule would silently stop **all**
scoring. Verified in play mode instead: bots banked 25 food across two rounds,
**0 `rejected RPC_AddFood`**, **0 `rejected RPC_TeleportTo`**, 4 `Teleported to` on round restart,
`Spoiler: banked +15 into corner 2` through the authoritative path, and `VerticalVelocity` pegged
at the grounded −2 on every chicken including after teleports.

### Design deviations from the review spec (both verified live)

1. **Bot attribution does not use `info.Source`.** The spec proposed "a bot chicken when
   `info.Source` is the match authority". Measured in solo: **`Object.StateAuthority` reports
   `[Player:None]` for every object**, while `HasStateAuthority` is `true` — so a `Source`
   comparison would have rejected the human player's own deposits. The rule used instead is
   `info.IsInvokeLocal ? chicken.Object.HasStateAuthority : chicken.Object.InputAuthority == info.Source`.
   A remote peer cannot forge `IsInvokeLocal`, so this is strictly stronger *and* it needs no
   `GameManager` handle. Bots and the master's own chicken both fall out of the local-invoke branch.
2. **`RPC_TeleportTo` keeps the `GameManager.Instance.Object.StateAuthority` handle**, but short-
   circuits on `info.IsInvokeLocal` first — which is what actually carries solo mode, given the
   `[Player:None]` finding above. Accepting local invokes grants nothing: a peer holding a
   chicken's state authority can write `transform.position` directly anyway.

### Still open

- **Shared-mode multi-peer pass not run.** The remote branch (`InputAuthority == info.Source`,
  and the `GameManager.Object.StateAuthority` comparison) has only been reasoned about, not
  measured. Worth a `tools/run-clients.ps1` 2-client round before this ships.
- **`ChickenCargo.RPC_DrainStolen` (`ChickenCargo.cs:417`) has the identical trust-every-caller
  bug and was NOT touched by this pass.** Same `RpcSources.All` + `amount <= 0f` guard shape as
  the two fixed above; any peer can drain any chicken's cargo from anywhere. It's the shared
  backbone of four abilities — `SnatchAbilitySO`, `ScrapAbilitySO`, `RollTrampleAbilitySO`,
  `SneakyStealAbilitySO` — so a fix needs to account for all four call sites, not just one. A
  task chip was filed for this alongside `ChickenCombat.RPC_ApplyDamage`, but **that second
  target no longer exists** — it was removed in the 13 Aug combat rewrite (see
  `PassiveAbilitySO.cs:24-29`); the chip is working from stale info and should be corrected to
  `RPC_DrainStolen` only when picked up.
- `docs/adr/0002` item 4 also lists `_abilitySlowUntil`, `_rootUntil`, `_activeSlowSources`.
  Checked, not left ambiguous: `_rootUntil` no longer exists (already promoted to
  `[Networked] TickTimer RootTimer` in v0.6 — the ADR is stale on this one).
  `_activeSlowSources`/`SlowMultiplier` are per-tick scratch reset at the top of every FUN, not
  the same desync-under-rollback bug. Only `_abilitySlowUntil`/`_abilitySlowFactor`
  (`ChickenController.cs`) genuinely needs the same `[Networked] TickTimer` promotion
  `RootTimer` already got — the one item from this ADR line that's still real and unfixed.
- No Maestro prefab wiring is needed for any of this.

---

## ✅ Bot AI rebuild (2026-08-23) — 432/432 green

Maestro: "bots are now super stupid — improve the AI knowing the newest ability changes and
game mechanics; create different strategies for each class."

EditMode **432/432, 11.2 s** (394 → 432; 38 new tests in `BotTacticsTests.cs`). Two of the new
tests failed on the first run and both were right — see "What the new tests caught" below.

### Why the bots looked stupid — four causes, all now fixed

1. **They never aimed.** `BotTick` only rotates as a side effect of *moving*, so a bot standing
   still kept whatever heading the navmesh left it on. Every Cone and Capsule ability in the
   game — Headbutt, Wing Slam, Snatch, Roll Push, Roll Trample — fired at a random direction.
   New `ChickenController.BotFace` routes bots through the same `aimRotateOnly` path a human
   gets while holding a directional ability. A cast that is in reach but off-axis now records a
   `_faceIntent`, spends one think tick turning, and fires aimed.
2. **One flat 4 m range for the whole roster.** Root Egg reaches 1.45 m and was fired from 4 m
   every time; Roll Push (9.1 m) and Mark Kill (8.0 m) were never fired until the target was
   inside half their reach. Reach is now derived per-ability from the declared `AimShape`
   (`BotTactics.EffectiveReach`), and the final gate for a target-gated ability is
   `AbilityBaseSO.WouldAffect` — the same predicate the telegraph and `OnActivate` use.
3. **First-match casting.** `TryGetReadySlotForRole` returned the first ready slot, so a
   Warrior opened every skirmish with a 12 s Wing Slam when a 4 s Headbutt did the same job.
   Casts are now *planned*: a role-preference list per strategy per situation, with the cheaper
   resolved cooldown winning inside a role.
4. **No clock.** Bots would start a fresh trip to the far pile with four seconds left and
   finish the match holding a full load worth zero. `BotTactics.MustBankNow` outranks
   everything, and the return threshold now moves with match phase and the scoreboard.

### Two live bugs found and fixed on the way

- **Quick Drop was `BotRole.Forage`** — and `TryPeckAtPile` fires the Forage role while parked
  at a pile, taking the first ready match. A Speedy bot holding both burned a 12 s deposit-rate
  buff into the dirt and, whenever Quick Drop held the lower slot index, **never pecked at
  all**. Zero income, nothing logged. New `BotRole.Bank = 7` (appended — byte-serialised);
  fired only while standing on the base. **The `.asset` file had `BotRole: 6` serialized, which
  shadows the C# constructor — `QuickDrop.asset` was edited too.** That shadowing is the trap:
  changing a constructor default does nothing to an existing asset.
- **The Fatty could never fire an offensive ability.** Its personality was `huntRadius = 0` +
  `engageUnloaded = false`, and Hunt was the only path to an offensive cast — so Belly Flop,
  Ground Quake and Roll Push were authored, registered, balance-tuned, class-gated to Fatty,
  and unreachable by any Fatty bot for the whole match. Fixed by the guard overlay below.

### Four strategies, one per class

Per-class behaviour moved out of `BotController` entirely into `BotTactics.ProfileFor` —
`BotController` no longer switches on `ChickenClass` at all. That split is what makes bot
judgement EditMode-testable; it used to live inside `FixedUpdateNetwork` and was only
observable by watching a match.

| Class | Strategy | The read |
|---|---|---|
| Warrior | **Brawler** | Taxes the map. Banks late (85%) because a big beakful is the bait. Hunts anyone out to 11 m, guards the pile it works. Cornered while loaded, it **turns and fights** instead of running. |
| Speedy | **Runner** | The only class that plans a *route*: pile choice is a full round-trip cost, so a further pile on the way home beats a close one behind enemy lines. Banks at 45%. Sprints to *travel*, not only to panic. Refuses every fight. |
| Fatty | **Bunker** | Never chases, but is not passive — `GuardRadius = 7` punishes anything that walks near the pile it works or its own base, which is the mechanism that makes its control kit reachable. Banks in single 90% hauls. Turtles rather than flees. |
| Assassin | **Predator** | Cannot forage at all, so 100% of income is theft + bounty. Picks targets **by value, not proximity** — weights the scoreboard hardest, and will cross the map for a loaded leader over an empty neighbour underfoot. New **Stalk** state: holds at 80% of its steal's reach while the tool recharges rather than standing on the victim getting Cluck Shocked. |

### New / changed files

- **NEW** `Scripts/Gameplay/BotTactics.cs` — pure, MonoBehaviour-free decision logic (same
  split as `AbilityAim` / `FoodPileMath`). Strategy table, cast plans, reach, aim tolerance,
  pile cost, target priority, match phase, the bank-or-lose rule.
- **NEW** `Scripts/Editor/Tests/BotTacticsTests.cs`.
- `Scripts/Gameplay/BotController.cs` — rewritten around the above; new Stalk and Guard states.
- `Scripts/Gameplay/ChickenController.cs` — `BotFace`.
- `Scripts/Gameplay/AbilityController.cs` — `ResolvedCooldownFor(slot)`.
- `Scripts/Abilities/AbilityBaseSO.cs` — `BotRole.Bank = 7`.
- `Scripts/Abilities/QuickDropAbilitySO.cs` + `Data/Abilities/QuickDrop.asset`.

### What the new tests caught (both failures were real)

- **The Speedy had no offensive path either** — the same bug as the Fatty, one class over. It
  owns Feather Trap *and* Feather Aura, both `BotRole.Control`. The first version of the
  reachability check OR-ed three radii together, which called the Speedy dead-kitted (it has
  none of them) while it actually reaches those abilities through Retreating and Contesting.
  Fixed by modelling reachability honestly: `BotTactics.ReachableSituations` enumerates the
  situations a profile can enter, and the test walks their plans looking for an offensive role.
- **The Warrior's `RoundTripBias` contradicted its own doc comment.** Shipped at 0.25 under a
  comment reading "does not care about the walk home". Any nonzero weight lets a large enough
  base-distance spread beat the proximity term, and on a 51.3 m arena those spreads are
  routine: a pile 5 m away but 26 m from base lost to one 8 m away and 4 m from base, sending
  the Brawler to the quiet corner. Fixed to **0** (concurrent session's call, and the right
  one).

  Recorded because the first diagnosis of this red — mine — was wrong, and wrong in the
  expensive direction: I read it as a fixture that failed to discriminate and *widened the
  fixture* until 0.25 passed, which deletes the assertion rather than the bug. The fixture
  discriminated fine (crossover at exactly 3/22 = 0.136); the shipped value was simply on the
  wrong side of it. The original tight fixture is restored, and the claim is now also pinned
  as a property — `TheBrawler_TakesTheNearerPile_AtEveryBaseDistance` sweeps the return leg
  across the arena instead of sampling one pair, so no fixture nudge can satisfy it. **When a
  numeric test goes red, check which side of the crossover the shipped value sits on before
  concluding the fixture is at fault.**

### Still open

- **Nothing has run in a live match.** All of it wants a Play Mode pass, especially the aim
  gate (does a bot actually land a Headbutt now?) and the Predator's Stalk standoff.
- **Warrior `RoundTripBias = 0`** matches its documented intent and is pinned by two tests, but
  has still never been watched in a match. At 0 it ties the Assassin — for whom the field is
  vestigial, since that class never forages — so pile selection differs three ways across the
  four classes, not four. Fine as designed; confirm in a playtest.
- `BotRole.Offense` is resolved by exactly one shipped ability (Belly Flop). Every other
  offensive ability lands on Control or Steal via its Category. The plans use Offense as a
  fallback, so this is not broken — but the role is nearly vestigial and worth a look.
- The Warrior/Bunker `GuardRadius` values and the Predator's `LeaderFocus` are hand-picked, not
  solved. They do not feed SCT, so `BalanceOracle` has no opinion — but they change how hard
  bots pressure a human and should get a playtest calibration.

---

## ✅ Roster migration COMPLETE (2026-08-23) — 394/394 green

The red from `fe5d756` is cleared. `docs/design/class-essence-and-signatures.md` is built
apart from three Peck variants that need a `BalanceOracle` solve.

**Class identity is now structural, not conventional.** Zero shared Character abilities; the
Common pool is just Egg Shell and Peck. Snatch went to the Assassin (theft is its only income)
and Speed Burst to Speedy (it is *defined* as fastest) — both were class essences hiding in the
shared pool.

| Class | Own | Common | Specializations | Signature |
|---|---|---|---|---|
| Warrior | 6 | 2 | Bully / Relentless | Scrap / Headbutt |
| Speedy | 6 | 2 | Slippery / Featherfoot | ⏳ Peck variants |
| Fatty | 7 | 2 | Hoarder / Bulwark | ⏳ Peck variant / Ground Quake |
| Assassin | 8 | 1 | Spoiler (Reaper) / Thief (Burglar) | Mark-Kill / Sneaky Steal |

**Eleven new abilities:** Headbutt, Scrap, Ruffle (Warrior); Dust Kick, Feint, Quick Drop
(Speedy); Belly Flop, Ground Quake, Immovable (Fatty); Smoke Roost (Assassin).

**Specializations now force-equip a signature** (`7406193`), generalising the mechanism that
already forced Peck. Warrior/Bully and Warrior/Relentless resolve to genuinely different
loadouts — the specialization is finally mechanically load-bearing. A Peck-variant signature
*replaces* Peck; anything else costs a slot.

### Two pieces of new controller state
- `DepositRateMultiplier` — an ability-facing lever on banking speed. Banking had exactly one
  hook (`ModifyDepositRate`, passive-only), so Quick Drop could not exist without it.
- `ControlImmuneTimer` / `IsControlImmune` — a real immunity window, enforced at
  `ApplyPassiveControlDuration` **and** `ApplyKnockback`. Immunity rather than resistance is
  the point: Bulwark already *scales* control duration and a scale never reaches zero, so a
  resistance-shaped Immovable would just be a bigger Bulwark.

### Still open
- **Three Peck-variant signatures** (Slippery, Featherfoot, Hoarder) — `PeckAmount` and
  `PeckCooldown` feed SCT directly, so these get solved against `BalanceOracle`, never
  hand-tuned. Null is legal meanwhile.
- **Per-class Peck differentiation barely exists**: `PeckAmount` is 3 for all three foragers
  and cooldowns differ by 0.14 s. The variants assume an axis that is not there yet.
- **Forced-slot asymmetry**: a forager with a non-Peck signature spends 2 of 4 slots on forced
  picks; the Assassin gets 3 free. Resolves for Speedy and Fatty/Hauler once their Peck
  variants land, leaving only Warrior at two.
- **Speedy concepts** came out in 3/4 profile against the shipped front-facing style —
  regenerate with the `image` op, whose T-pose injection *is* the house convention.
- **Immovable and Smoke Roost have never run in a live match** — both are new controller
  state, so they want a Play Mode pass.

---


## ✅ Ability Range Guides — always-on reach overlay (2026-08-15) — FEATURE

**EditMode 314 → 327, all green** (re-run independently at signoff: 327/327, 3.29 s).
Nothing committed. Enabled by default.

Maestro asked for a tool that shows the range/shape of every equipped ability on the map at
all times — **additive to** the press-to-preview / release-to-launch aim mechanic, not a
replacement. `AbilityTelegraph` is untouched.

### What it is

New `Assets/_Game/Scripts/Visuals/AbilitySlotOverlay.cs` — four always-on `LineRenderer`
outlines, one per equipped slot, each drawing that ability's **real** `AbilityAimShape`
geometry through the existing `TelegraphShapes` writer. Because the telegraph, the cast flash
and this overlay all share that one writer, the three can never disagree about a shape.

State is encoded in **alpha only**; stroke width is flat across every tier
(`AmbientSlotOutlineWidth = 0.035`, the thinnest persistent cue in the game).

| Tier | Alpha | Meaning |
|---|---|---|
| Hot | 0.34 | a rival is actually inside the shape (`WouldAffect`, non-self candidates) |
| Ready | 0.22 | usable, nothing in range |
| Cooldown | 0.09 | **recedes, does not vanish** — mid-fight is the worst moment to lose the spatial reference |
| Suppressed | 0.06 | one slot is being aimed; the other three drop back as a group |

Each constant is tied *proportionally* to an existing HUD constant (cooldown mirrors
`HexAlphaCooldown`/`HexAlphaReady`; suppressed mirrors `HexAlphaOtherActive`), so the world
and the HUD tell the same story about the same slot. All four sit well under
`TelegraphPreviewAlpha` (0.75).

**While a slot is being aimed, that slot's ambient outline hides completely** rather than
fading underneath — the telegraph is already drawing identical geometry, and a faint duplicate
would show as a double-stroke fringe around the real preview. The sharp aim preview is always
the single brightest thing on screen.

**The hot scan is rate-limited to `FeedbackTuning.TargetScanPollHz` (10 Hz) while geometry
stays per-frame** — the same split `AbilityTelegraph.UpdateMarks` already makes. The retired
range ring evaluated `IsUsable` per-frame for up to three slots; four permanent slots at that
rate would have been 4x a cost the project already judged too high for *one* ability on a 2021
mid-range Android.

### `AimShape.None` draws nothing — a deliberate divergence from the telegraph

`TelegraphShapes.Resolve` degrades `None` into a caster self-ring at `SelfRingRadius`. That is
right for the telegraph (a self-buff being aimed needs an "armed" pulse, and it lasts only as
long as the hold) and **wrong here for a concrete reason**: `SelfRingRadius` (0.62) is exactly
`ControlStateVFX`'s stun/root/slow status-ring radius. Reusing it would paint a permanent
duplicate status ring at, say, a Spine Coat Warrior's feet for the whole match, and collide
head-on with the real status ring the instant they were actually stunned — the one moment that
ring has to be unambiguous.

So `None` short-circuits **before** `Resolve` is consulted, and a declared shape that resolves
to a non-positive radius is dropped for the same reason. Pinned by
`TheNoneCase_DivergesFromTheTelegraphOnPurpose`. **Do not "fix" this into consistency.**

Verified live: a Warrior's Peck and Egg Shell (both `None`) correctly drew nothing, while
Cluck Shock (`SelfCircle` r4.50) and Dive Bomb (`Capsule` r2.05, offset 5.00) drew.

### Local player only — the leak that would have been worse than the bug

Gated on `HasInputAuthority`. Leaking one live aim is bad; leaking a rival's **entire permanent
reach map** would solve the arena. Verified live in a 4-chicken solo match:

```
[Fatty]    inputAuth=False  enabledLines=0
[Speedy]   inputAuth=False  enabledLines=0
[Warrior]  inputAuth=True   enabledLines=2   alphas=[-, 0.220, -, 0.220]
[Assassin] inputAuth=False  enabledLines=0
```

### Two gates, both honoured, neither implying the other

- `FeedbackTuning.AbilitySlotOverlayEnabled` — developer kill switch, checked in `Awake`
  **before anything is allocated**. `static readonly`, not `const`, or every guard reading it
  becomes a CS0162 warning (the `RivalIndicatorsEnabled` precedent).
- `PlayerPreferences.AbilityRangeGuidesEnabled` — the player's own toggle, re-read every frame
  so a mid-match flip takes effect live.

New `Assets/_Game/Scripts/Settings/PlayerPreferences.cs` (PlayerPrefs-backed, cached because
the consumer reads it per-frame, write-through so cache and disk cannot disagree,
`[RuntimeInitializeOnLoadMethod]` cache reset for domain-reload-disabled play).

### Retired: the old single-ring range indicator

`AbilityRangeIndicator.UpdateRangeRing` only ever drew **one** ring, for the single "best"
ability chosen by a tie-break. Its ready/in-range brightening is now the per-slot hot tier —
a strict improvement, since all four slots can independently show "target in range" where
previously only one could.

`AbilityController.GetSlot(int)` was made **public**; it had been silently reimplemented
elsewhere, and that duplication was root-caused and removed rather than worked around. Pinned
by `AbilityController_ExposesGetSlotPublicly_SoNoConsumerReimplementsTheMapping`.

### Toggle UI

> Superseded 2026-10-06: the toggle moved to the main-menu Settings sheet (menu overhaul Phase 0).

"Ability Range Guides" toggle in `CharacterSelect.uxml`, **column C, between the ability-detail
strip and the READY button** — deliberately *not* inside the scrolling ability-pick list, which
scrolls out of view for big pools (Assassin renders 6 cards). New `.cw-opt-row` /
`.cw-opt-toggle` / `.cw-opt-hint` in `CluckWarsTheme.uss`; `MenuUiController.BindRangeGuidesToggle()`
is binding only.

**A real portrait regression was caught and fixed during this pass**: the new row pushed the
READY button 32 px past the column bottom on the Android target. The row is now landscape-only
(`.layout--portrait .cw-opt-row { display: none; }`) — portrait has no spare room at all (its
ScrollView is ~95 px for 128 px cards). Post-fix portrait measurements are byte-identical to the
no-row baseline.

`SetValueWithoutNotify` seeds the control, **not** `value`: letting the seed raise a
ChangeEvent would echo the stored value back to `PlayerPrefs` on every visit, silently turning
"never chosen, defaulting to on" into "explicitly chosen".

### Two design risks investigated and closed (not guessed at)

1. **Wing Slam (cone r4.5) and Cluck Shock (circle r4.5) share an identical radius.** Feared
   illegible — coincident arcs separated by hue alone. Checked on a real top-down capture: the
   cone's straight radial edges read clearly against the circle's curve. That is a **shape** cue,
   satisfying the project's "never rely on hue alone" rule. No escalation needed.
2. **Feather Trap's ambient circle has no connecting stalk** (the charging preview does get one
   for offset shapes). Measured: offset 4.5, radius 3.6 → a **0.9 m gap**, so the circle's near
   edge sits essentially at the player's feet and reads as attached, not floating. No stalk. If
   a live look ever disagrees, the fix is a second per-slot line — **not** widening the stroke.

### Verification performed at signoff (not inherited from prior reports)

- EditMode **327/327** green, re-run independently.
- Live Play Mode solo match: 4 chickens, overlay gating confirmed **in both directions** —
  pref off → total enabled lines across all chickens **0**; pref back on → local player returns
  to 2, rivals stay at 0. This is a genuine render-gating check, not just a PlayerPrefs write.
- `keyPresent=False` on a fresh profile confirmed: **the ON-default does not write the key.**
- Console clean — zero Errors, zero Exceptions across the session.
- Prefab wiring verified by reading `Chicken.prefab` YAML on disk (script GUID
  `9e3d40b7a1cf52f4ab08d6e274513c9a`), not Editor memory. `Doppelganger.prefab` inherits it.

### 📱 Open follow-up — Pixel 9 legibility check on the 0.22 / 0.035 stroke

**Decision: ship it, but this is NOT closed, and the reason is narrow and specific.**

The *rendering-path* worry is resolved by measurement. Both RP assets run **MSAA = 1x (off)**,
and the Editor Game View already renders through `Mobile_RPAsset` at **renderScale 0.80** — so
the capture is not flattered by any setting the device lacks. Stroke geometry:

| | face-on | foreshortened (30° pitch) |
|---|---|---|
| Editor Game View 809x455 | 1.42 px | **0.71 px** |
| Pixel 9 2424x1080 | 3.38 px | **1.69 px** |

The device gets **~2.4x more pixel coverage** than the capture in which the outlines are
already legible. So the overlay will not structurally disappear on device.

What a capture **cannot** settle is perceptual contrast at physical size: 3.38 px on a 422 ppi
panel is ~0.16 mm, roughly 2 arcmin at arm's length, at 22% alpha over bright sunlit grass —
and low-contrast detail is the first thing lost to ambient-light washout on a phone. Per this
project's own `art-metrics-that-passed-while-broken` lesson, a number that looks fine is not a
look in hand.

**Why it does not block:** the risk is one-directional (too faint, never too loud) and the fix
is a one-constant alpha bump in `FeedbackTuning` with no structural consequence. Bump
`AmbientSlotOutlineAlphaReady` and let the other three tiers follow their documented
proportions — **do not widen the stroke**, since flat width across tiers is load-bearing.

### 📋 Deferred follow-ups — tracked, deliberately not done here

- **Peck's reach is still untaught.** Its real range is *pile-relative*, not caster-relative
  (`FoodPile.IsWithinCollectRange`), so it has no caster-centred shape to draw and correctly
  renders nothing. Teaching it needs a **pile-side** visual — a separate feature, not a tweak
  to this one.
- **Two pre-existing rough edges left untouched, for consistency with existing code. Both are
  tracked as their own task chips, not lost:**
  - `AbilityTelegraph.BuildLineMaterial()` (line 217) **silently returns `null`** when no shader
    resolves — magenta fallback, nothing logged — and does `new Material(sh)` per call, leaking
    one Material per component instance. Shared by six visual components.
  - `RivalIndicator.Awake` (line 116) gates self-injection on `ProjectContext.HasInstance`,
    which `docs/CONVENTIONS.md` explicitly forbids — and its own comment on line 115 claims
    "not gated on HasInstance" while the code directly below it is.

### Editor housekeeping

The stray custom Game View size **`Pixel9 (2424x1080)`** added during verification has been
**removed and persisted**. The earlier removal attempt reported success but did not stick
because `GameViewSizes` is a `ScriptableSingleton` that only flushes on domain reload or quit;
calling `Save(true)` after `RemoveCustomSize` fixes it. Standalone is back to one custom size,
the pre-existing `Vertical Android (10:16 Aspect)`, which was matched **by name, never by
index** so the portrait size could not be deleted by mistake.

The `PlayerPrefs` key written during toggle testing was deleted afterwards, restoring the
pristine "never chosen" state the ON-default depends on.

---

## ✅ Lobby advertised the wrong rules (2026-08-15) — BUGFIX

**EditMode 309 → 314, all green.** Nothing committed.

The menu lobby's MATCH SETTINGS card claimed **"TIME 3:00 / GOAL 150 food"** while
`MatchConfig.asset` says 45 s / 40 food and the in-match HUD correctly showed "FIRST TO 40".
The `SetTime` / `SetGoal` labels carried `name` attributes suggesting an intended binding, but
`grep` over `Assets/_Game/Scripts/` found no code touching them — the placeholder copy shipped.

- **`MatchConfigSO` moved from `GameInstaller` (Game-scene scope) up to `ProjectInstaller`.**
  `MenuUiController` lives in Bootstrap.unity and resolves from `ProjectContext`, so it had no
  access path to the config at all. The binding is now project-wide and `GameInstaller` no
  longer binds it; scene containers inherit, so `GameManager`, `ChickenCargo`,
  `FusionNetworkService`, `MatchHudController` and `MatchOverlaysController` resolve unchanged.
- **There is now exactly ONE serialized reference to `MatchConfig.asset` in the project** —
  the `_matchConfig` slot on `ProjectContext.prefab`. The orphaned key left behind on
  `GameInstaller` in `Game.unity` was deleted too, so `grep` for the asset GUID returns one
  file. Two references to one config asset is the shape that produced this bug; don't add a
  second (a `[SerializeField]` on a controller counts).
- **New `MatchSettingsText` (`Assets/_Game/Scripts/UI/MatchSettingsText.cs`)** — two pure
  static formatters (`Time`, `Goal`). `MatchOverlaysController` had its own private
  `FormatTime` doing the same job for the in-match waiting room; it now shares this one rather
  than the project carrying a third copy. **Seconds truncate, they do not round** — that
  matches the live countdown in `MatchHudController`, and rounding would let the lobby
  advertise "0:46" for a match the HUD starts at "00:45".
- **Authored UXML defaults corrected** in both `Lobby.uxml` and `MatchOverlays.uxml`
  (`3:00` → `0:45`, `150 food` → `40 food`). The runtime binding is the real fix; the authored
  text is what flashes on screen for a frame before the controller runs, and what a reader of
  the file believes the rules are. `MatchOverlays.uxml` already had a working binding but the
  same stale placeholders.
- **ARENA and MODE deliberately left alone.** No map-name SO, no level/map registry, and
  "Sunny Farm" appears nowhere but these two UXML files; `SessionMode` is Solo/Host/Join (a
  networking mode, not a match mode) and FFA is the only mode. Inventing a map-naming system
  or a mode enum would be scope creep — revisit when a second arena or mode actually exists.
- **`LobbyMatchSettingsTests.cs` (5 tests)** pins the formatters, both UXMLs, and the prefab
  slot. Every expectation is **derived from the loaded `MatchConfig.asset`**, never from the
  literals `"0:45"` / `"40 food"` — the BalanceOracle hardcoded-inputs trap. Guard verified to
  actually bite: reintroducing `"3:00"` in `Lobby.uxml` fails the run with the intended message.

### Outstanding Maestro prefab-wiring steps
**None.** `ProjectContext.prefab`'s `_matchConfig` slot was wired via MCP and verified by
reading it back from disk (`sameAsset=True`), and an EditMode test now guards it. If that test
ever fails, re-drag `Assets/_Game/Data/MatchConfig.asset` onto the ProjectInstaller's
**Match Config** slot on `Assets/_Game/Resources/ProjectContext.prefab` — an empty slot is
silent at runtime (ProjectInstaller falls back to a default instance and warns).

---

## ✅ Playtest items 2–5 complete (2026-08-15) — rival indicators, ability-select, reach, gap-closers

**EditMode 294 → 308, all green.** Closes the five-item playtest list; item 1 (arena/speed
rescale) is the entry below. Nothing committed.

### Item 2 — rival indicators (PROVISIONAL)
Class-tinted ground ring under an on-screen rival, class-tinted chevron pinned to the view
edge for an off-screen one, exactly one lit at a time. `RivalIndicator` (new, one per chicken
on `Chicken.prefab`, inherited by `Doppelganger.prefab`) + `ScreenEdgeProjection` (new, pure
maths split out so it is EditMode-testable without a live `Camera`).

- **Kill switch: `FeedbackTuning.RivalIndicatorsEnabled`.** Maestro said "will remove later if
  it doesn't work", so `Awake` honours it before allocating anything. `static readonly`, not
  `const`, or every guard reading it becomes a CS0162 unreachable-code warning.
- **`MinVisibleOpacity` stops the feature cancelling Invisibility** — that ability is expressed
  purely as a fall in `VisualOpacity`, so an indicator ignoring it would paint a bright arrow
  on the exact chicken the ability exists to hide.
- **Rival = `!HasInputAuthority`.** A decoy shares input authority with its caster, so your own
  decoy is excluded and an *enemy* decoy gets a full indicator — deliberate, since skipping
  decoys would hand every player a free tell for spotting the fake.
- **The top edge is inset further than the other three** (`RivalChevronTopHudInset = 0.17`).
  Measured in a live match: with the player in a corner all three chevrons clamped to y = 0.955
  and two landed under the scoreboard/timer — the feature was invisible in precisely the case it
  exists for. Raising the *uniform* margin instead would push side/bottom chevrons far enough
  inboard to read as floating in the play field.
- Verified live: 4 chickens → exactly 3 chevrons, local player none, distinct class tints,
  `isVisible=True`, URP `2D/Sprite-Unlit-Default`.

### Item 3 — ability-select screen
Not a re-skin: the column was authored for "up to 3 Common + 3 Character" (six cards, two rows
of three) per the UXML's own header, and `21ddaa8` widened the pools to 8–11 across 4 slots — a
live Warrior now renders **10** cards. `.cw-cs-detail` is `flex-grow: 1` with no `min-height: 0`
and no clipping, so rows were squeezed while their card content overflowed and painted over
what was below (wrapped PECK across the CLASS header; cards across `AbilityDetail`).

Fix is a `ScrollView` around the two pick rows. **`min-height: 0` on `.cw-pick-scroll` is
load-bearing** — a flex item's default `min-height: auto` is its content height, so without it
the ScrollView never shrinks, never scrolls, and the bug looks entirely unfixed while the
ScrollView is plainly in the hierarchy. `MenuUiController` needed no change (`Q<>` searches the
whole subtree). Content-container gutter is 20px: 6px clipped the right-aligned "N EQUIPPED".

### Item 4 — ability reach x1.8
Maestro said "**still** too low", so parity was not enough. Speeds went x1.35 with the arena,
which shrank every engagement window ~26%; x1.35 only breaks even. Anchor: at ~22 m/s head-on
closing and 30 fps (Android target) a target should stay in range **≥ 6 frames**, i.e. ≥ ~4.4 m
for a single-target melee grab — Snatch 2.4 → 4.3 is x1.8, so x1.8 was applied to reach fields
(both the `.asset` value **and** the C# default, since assets override defaults at runtime).

Deliberate exceptions:
- **Dive Bomb `ForwardOffset` stays 5.0** — it mirrors `JumpResolver.ShortDistance` so the lane
  covers the dive path. Its reach gain came from `SweepRadius` 1.15 → 2.05 instead.
- **`JumpResolver` tiers NOT scaled.** They are *obstacle*-registered — the ladder is defined by
  which pile each tier clears — and pile footprints were pinned at absolute size. Scaling them
  x1.35 turned **4 tests red at once**, every one a "this tier must FAIL to clear that obstacle"
  assertion: the traversal design collapsing into "every tier clears everything". If the saved
  x1.35 pile footprints are ever enabled, scale the tiers **in the same commit**.
- **Mark Kill / `AssassinExecute` untouched** — already 8 m, the longest reach in the game.
- **SCT-neutral:** `BalanceOracle` reads no ability reach, and Peck has no reach field at all
  (it uses `FoodPile.IsWithinCollectRange`). No Oracle re-solve needed.

### Item 5 — gap-closers fire with no target
An audit, not a new abstraction: `RequiresEnemyInRange` already existed and already routed
through `IsUsable` → `HasAnyTarget`. **Only Dive Bomb was flipped.** Its gate was not merely "a
rival in the lane" but — via `ExtraTargetFilter` — "a rival in the lane *carrying cargo*", so
its Vault + Short jump was unusable for travel or escape.

**Ambush and Wing Slam were NOT flipped**, correcting an earlier brief that called them
gap-closers: `StunBurstAbilitySO` is AoE-around-self (`AimShape.SelfCircle`) and moves the
caster nowhere, so they are the Cluck Shock case. Still gated: Snatch, Sneaky Steal, Mark Kill,
Cluck Shock, Ambush, Wing Slam.

New `ZeroHitsIsAWhiff => ReportsCastHits && RequiresEnemyInRange` fixes the knock-on: Dive Bomb
keeps `ReportsCastHits` true (a landed dive still earns hit-confirm sparks) but is exempt from
the grey whiff ring, so firing into an empty lane on purpose is not styled as a miss — the
2026-08-02 placed-zone false-whiff bug arriving from the opposite direction. `HitFeedback`
deliberately still uses `ReportsCastHits`, because `MarkImmuneTargets` only labels chickens
actually inside the aim shape and so does nothing on a targetless dive.

### Multi-agent review pass (4 reviewers) — findings applied, EditMode 308 → 309

- **[blocking] The rival chevron cancelled Invisibility.** `MinVisibleOpacity` was 0.05 on the
  reasoning that alpha is multiplied by opacity anyway — but `InvisibilityAbilitySO.Opacity`
  ships at **0.2**, above that cutoff, so a cloaked rival still drew a full chevron at ~0.17
  alpha, sorted above all arena geometry. Off-screen that chevron is the *only* signal of their
  direction, i.e. exactly what the ability exists to deny. Threshold is now **0.9** ("any fade
  at all means don't mark them"), and a test asserts it as a *relationship* against
  `InvisibilityAbilitySO.Opacity` so re-tuning the ability cannot silently reopen the hole.
- **[correction to my own comment] `JumpResolver`'s new comment overstated its evidence.** It
  claimed `JumpResolverTests` asserts the live tier gates. Those tests use illustrative spans
  (5.5 / 6.5 / 12 m); the **shipped** footprints are 3.6 / 4.2 / 7.8 m, shrunk 2026-08-13. So
  against real geometry a 5 m Short already clears a personal pile and the ladder is largely
  collapsed **today**. The hold on scaling the tiers is therefore *conservative* (traversal
  balance is Maestro's call), not proven by those four failures. Comment rewritten to say so,
  with the two things to settle when it is revisited.
- **`MarkImmuneTargets` mislabelled a bystander.** It gated on the geometric `IsInAimShape`,
  so once Dive Bomb could fire without a target, a **cargo-less** rival standing in the lane —
  rejected by `ExtraTargetFilter`, not by any immunity — got an "IMMUNE" tag. Switched to
  `WouldAffect`, which applies the same eligibility predicate the cast used. Genuine immunities
  (Turtle Mode, Spine Coat) are applied at effect time, *not* inside `WouldAffect`, so they
  still label correctly; so do decoys.
- **Per-frame `GetComponent<Camera>()`** ran once per chicken per frame. `MatchCamera` already
  cached it privately; it now exposes `Camera` and `RivalIndicator` reads that.
- **No `OnDisable`** — the chevron lives unparented and is only updated from `LateUpdate`, so
  `enabled = false` would have frozen a ghost on screen forever. Added `OnDisable => Hide()`.
- **A failed FIRST bake stranded a raw `Game.unity` clone** at `Map.unity`. Since
  `File.Exists` is what routes the next bake to the "reopen existing" branch, that stray file
  would have been silently adopted as a real map. Added `DiscardStrayClone`, which only ever
  fires when *this* run created the file.
- **`TryMeasureFenceLine` trusted the first `Wall_N_*` it found.** The factor for all 121 props
  comes from that one read; it now checks every post agrees and refuses loudly if they don't.
- **`.cw-cs-detail` gained `min-height: 0`** as a guard: in landscape it is a cross-axis item
  so the ScrollView fix alone sufficed, but portrait would flip it to a main-axis item and
  could resurface the same overflow one level up. App is landscape-locked today.
- Stale comment fixed in `WingSlamAbilitySO` ("Same StunRadius (2.5 m)" → 4.5).

Reviewers confirmed clean: asset↔C# default agreement across every ability pair, the
gap-closer classification, `ZeroHitsIsAWhiff` wiring, decoy authority reasoning, static sprite
caching under domain-reload-disabled play, `MapSceneBaker`'s early-return paths,
`MapPropsRescaler` idempotence (algebraically, not just by comment), no weakened test
tolerances, and `MenuUiController` needing no change.

**Noted, not acted on:** ability aim shapes have no line-of-sight occlusion, so a ~10 m-diameter
self-centred AoE can now reach through a wall into an adjacent corridor. Pre-existing (no
occlusion check was added or removed), but amplified by the x1.8 pass.

### Found while testing, NOT fixed (out of scope, chips raised)
- **The lobby lies about the match rules.** `Lobby.uxml` declares `SetTime` ("3:00") and
  `SetGoal` ("150 food") but *no C# ever populates them* — they ship as placeholders while
  `MatchConfig` is 45 s / 40 food. The in-match HUD correctly shows "FIRST TO 40" / 00:45.
- **Bots show 2 ability icons to the player's 4** in the lobby. Either the scene-baked presets
  are half-empty (a balance bug) or the card renders before `ResolveLegalLoadout` forces Peck in
  (cosmetic). Possible recurrence of the 2026-07-27 bot-loadout staleness bug after `21ddaa8`.

---

## ✅ Map baked + dressing rescaled (2026-08-14, later) — the two outstanding steps below are now DONE

**EditMode 289 → 294, all green** (+5 `MapPropsRescalerTests`). `Map.unity` is now baked at
51.3 m with its hand-authored dressing re-fitted. The entry below is otherwise still accurate;
these are the corrections and results.

**The bake was destructive and had to be fixed first.** `MapSceneBaker` used to
`AssetDatabase.DeleteAsset(Map.unity)` and re-clone from `Game.unity`, then delete every root
without a `Light` — which silently destroyed `MapProps` (121 hand-placed children) and
`MapSurroundings` (47), neither of which any script regenerates. It now reopens the existing
scene and replaces **only** `GeneratedMapGeometry`, and logs the roots it preserved. Verified:
`Preserved hand-authored roots: Directional Light (0), MapProps (121), MapSurroundings (47)`.

**⚠️ A hard-limit error propagated through the whole rescale spec — do not reuse the old numbers.**
`docs/superpowers/specs/2026-08-14-map-props-rescale-policy.md` correctly states that
`MapGenerator` centres each boundary wall at `half + t*0.5` so its **inner face is exactly
`half`** — then used the wall *centres* (19.25, and 25.99 = 19.25 x 1.35) everywhere downstream.
The real hard limits are **19.0** and **25.65**. Consequences:

| | spec said | actually |
|---|---|---|
| Authored fence standoff | 0.405 | **0.155** |
| Pure-x1.35 standoff | 0.635 | **0.295** |
| Fence line `F` | 25.34 | **25.25** |

The spec's headline argument — a "walkable pocket" behind the fence — **does not hold**: a
chicken is 0.96 m wide, so neither 0.295 nor 0.635 could ever hold one. The real (smaller)
regression is body overhang past the visible fence, 0.155 → 0.295 m. The fix was still worth
making, because `_wallsVisible = false` and `CreateWall` drops the renderer, so **this fence is
the only visible boundary** and its registration to the invisible collider is load-bearing.

**The fence rule is now derived, not tabulated.** `MapPropsRescaler.SolveFenceLayout(planeSize)`
returns line/posts/spacing from two invariants: an **absolute** standoff (a clearance against a
fixed-size panel, same call as `_pilePositionJitter`), and **covered extent = 2F** so end-panel
edges land on the perpendicular run's centre plane and corners seal by construction.

- Fed **38 m** it returns line **18.60**, **10 posts** — exactly what was hand-placed. That
  round-trip is pinned by `MapPropsRescalerTests` and is the check that it *describes* the
  authored fence rather than merely fitting some arena.
- At **51.3 m**: line **25.250**, **13 posts/side**, spacing **3.8758**, overlap 0.114.
- Overlap is kept **small on purpose**: `Prop_wall_segment.prefab` sets `m_LocalScale.x = 0.35`
  (mesh squashed ~3x along its run), so overlap doubles ~3x its length in coplanar plank faces
  and z-fights. 0.114 beats the authored 0.27; one more post would give 0.41.

**The "136 vs 121 census discrepancy" was not a discrepancy.** 121 is `MapProps`' root child
count; 136 is the count after recursing into the `FenceDressing` container (121 − 1 + 16). Both
numbers were right, describing different things. **FenceDressing and the Silos were left on the
plain x1.35 transform**, not the spec's mixed transform — that recommendation rested on the
inflated standoff numbers above. Scarecrow standoff drifts 1.6 → 2.4 m; eyeball it and revisit
if it reads wrong.

**Verified, measured after the run:** ground 51.30, hard limit 25.650; all four fence sides
13 posts at line ±25.250, span ±23.255, outer edge 25.250 = F exactly; factor derived
**x1.3500**; grass apron unmoved at 260 m. Top-down Scene View confirms a continuous fence with
sealed corners, bases at the corners, piles distributed, and **no dressing stranded inboard**.

⚠️ **Pre-existing, not a regression:** `InnerProp_1_a` sits at **26.123** vs the 25.650 hard
limit. Dividing by the exact 1.35 gives 19.35 against the old 19.0 limit — it was already
0.35 m outside the boundary before this work, and the rescale preserved that relationship.

**Item 3 (ability-select rework) now has a real diagnosis** from Play Mode, which is what it
was waiting on. Three concrete layout failures, not vague clutter:
1. The **PECK tile overlaps the CLASS section header** band.
2. The hint/description text (*"Tap an ability to see what it does"*) is drawn **on top of**
   the bottom ability row.
3. That bottom row (Spine Coat / Turtle Mode / Wing Slam) is **clipped by the panel edge**,
   with no scroll container.

Icons are in better shape than feared — `shell`, `snatch`, `burst`, `peck`, `cluck`,
`dive-bomb`, `steal` all resolve. Cards are `.cw-ability-card` at 290x185.

**Note for whoever automates this screen:** the ability card click is a **toggle**, and
selecting one **rebuilds the card list**, detaching any `VisualElement` references captured
before the click. Re-query every pass and click distinct indices.

---

## ⚖️ Arena + move speeds scaled x1.35 (2026-08-14) — **uncommitted**, ~~two steps outstanding~~ (both done, see above)

Playtest feedback 1 of 5. Maestro: *"speed is good compared with the map size, but it feels
slow."* Arena **38 m → 51.3 m**, every `MoveSpeed` **x1.35**. Travel time is
`distance / speed`, so scaling both leaves the SCT axiom **bit-identical** — the felt speed
increase comes entirely from the camera, which frames the chicken, not the arena.

**EditMode 288 → 289, all green** (+1: `OracleFixture_Scale_TracksTheAuthoredArena`).

| | before | after |
|---|---|---|
| `_planeSize` | 38 | 51.3 |
| `_baseCornerDistance` | 19 | 25.65 |
| `MoveSpeed` Warrior / Fatty | 7.5 | 10.125 |
| `MoveSpeed` Speedy / Assassin | 9 | 12.15 |
| `HubPlazaRadius` / `OpeningWidth` | 10 / 3 | 13.5 / 4.05 |
| Pinwheel arm length (derived) | 7.565 | 10.213 (exactly x1.35) |

SCT deltas are **unchanged to three decimals**: Speedy −0.078 s, Fatty +0.080 s,
Warrior −0.081 s, against a ±1.5 s tolerance. That invariance is the proof the rescale
was neutral, and it only holds because the Oracle's map fixture was scaled **with** the
arena — scaling one side alone moves every class 3–5 s, i.e. straight out of tolerance.

### The bug this uncovered: pile positions existed twice, under two parameterisations

`MapGenerator` spawned piles at `corner.normalized * PersonalPileRadius` (a hardcoded
**17 m**) while the pinwheel keep-clear discs used `Lerp(corner, 0, _personalPileInset)`.
Those agree **only at a 19 m corner distance** — 19 × (1−0.3673) × √2 = 17.00 — a
coincidence of the then-current arena size, not a relationship. Scaling the arena would
have moved the keep-clear discs to 22.95 m and left the piles at 17 m, so the generator
would have built wall segments straight through the piles they exist to avoid. **Neither
`_personalPileInset` nor `_contestedEdgeInset` was ever consumed by the spawn path** — the
brief's assumption that pile positions "scale automatically" was false.

Fixed by collapsing both to one shared formula: `MapGenerator.PersonalPileNominal` /
`ContestedPileNominal`, now called by the spawn, the baked zone markers, the keep-clear
discs **and** the EditMode clearance tests. The two consts are gone. Verified live: the new
formula reproduces 22.9509 m and 20.2507 m — exactly 17 × 1.35 and 15 × 1.35.

### Tests were guarding a map nobody plays

Three test fixtures hand-mirrored scene values as literals and had already gone stale
*before* this task — the same anti-pattern as the 2026-08-13 speed drift:

- `MapClearanceTests` used centre pile **12×10** (shipped: 7.8×6.5) and jitter **1.5**
  (shipped: 0.4).
- `PinwheelLayoutTests.Build_WallsSurvivePileKeepClearDiscs_AtRealV05Sizes` — same stale
  footprints, despite "AtRealV05Sizes" in its name.
- `Build_HonorsExtraKeepClearDiscs` placed its disc at r = 6, **inside the hub plaza where
  no arm is ever built**, so it passed vacuously; the clipping code could have been deleted
  without failing it.

All three now read `Game.unity` through `TestAssets`, and the vacuous one asserts the
clipping actually fires. `JumpResolverTests` and `PinwheelLayoutTests` read the arena from
the scene instead of a literal 19/15.

⚠️ **`_pilePositionJitter` was deliberately NOT scaled** — it is a pile-local quantity and
piles keep their absolute size; scaling it would inflate the keep-clear discs and clip walls
for nothing.

### 🔧 Maestro — two steps outstanding, both blocked on the Editor

The Unity MCP bridge dropped mid-session (`McpManagerClientHub`: *"auto-reconnect disabled
for endpoint /hub/mcp-server"*).

⚠️ **The Editor is HUNG, and a restart is required — focusing it is not enough.** This was
diagnosed after the fact, so the "focus Unity and let it recompile" advice first written
here was wrong; it is corrected rather than deleted because it is the intuitive thing to try
and it does not work. Evidence gathered by `code-architect`:

- `kAutoRefresh = 1` and `kAutoRefreshMode = 1` — auto-refresh is **enabled**, not the cause.
- A `.cs` file was modified on disk, then Unity was driven through a genuine
  minimize → restore focus-change cycle via `SetForegroundWindow`. (An earlier plain
  `SetForegroundWindow` was a no-op: Unity was *already* the foreground window, so it
  generated no focus-*gained* event at all — worth knowing before re-diagnosing this.)
- `Editor.log` did not gain a single line across **41 minutes**, and the process reports
  `Responding: True` the whole time — the Win32 message pump is alive while the Editor's
  own update loop is stuck.

That is the **exact signature recorded in the 2026-08-09 entry below** ("main thread
spinning, `Editor.log` frozen, MCP bridge unreachable"), whose remedy is the same:
**restart the Unity Editor.** All work is safely on disk — nothing is held only in Editor
memory — so the restart is non-destructive. After restarting:

1. **`Cluck Wars/Map/Bake Map Scene`** — `Map.unity` is still baked at **38 m** and is what
   `_useBakedGeometry = true` actually loads. Until this is re-run the game builds the OLD
   arena while every speed is 35% faster, which is the *worst* of both. The baker also
   re-bakes the NavMesh, so bot pathing is covered by the same step.
2. **Play Mode check + `screenshot-game-view`** — no visual verification was possible.

Everything else was verified: compile (live symbol read through `script-execute`), EditMode
289/289, and the `Game.unity` write read back from both memory and disk.

Unrelated working-tree noise: `Bootstrap.unity` gained a `UniversalAdditionalCameraData`
component on its Main Camera. That is URP auto-attaching a component it always adds on
demand; it was written out because the scene had to be saved before `tests-run` would
accept it (the runner refuses to run with any dirty scene). Behaviourally inert.

### 📋 This is playtest item 1 of 5 — items 2–5 are NOT started

Maestro's playtest produced five items. Only this one was attempted; the Editor hang
stopped the rest before any code was written, because **every one of them has a
verification step that needs the Editor**, and this project's own history
(`art-metrics-that-passed-while-broken`, and the "code-complete, UNVERIFIED" entries
further down this file) is the argument against writing four more items blind.

| # | Item | Why it is gated |
|---|---|---|
| 2 | Rival indicators — screen-edge chevrons + on-screen ground rings | Local presentation only; needs a Play Mode + `screenshot-game-view` check to judge "nice design". Reuse `HitFeedback`'s existing screen-edge projection maths; single kill switch in `FeedbackTuning` (Maestro: *"will remove later if it doesn't work"*) |
| 3 | Rework the ability-selection screen | Must be **diagnosed against a real screenshot before redesigning**. Also fixes the known blank-hex defect: `AbilityIconStyle` maps **26** ability types but only **14** USS rules exist (`AbilitySystemTests.IconsNotYetAuthored`) — needs `artist-2d` for the missing icons, not a re-skin around blank tiles |
| 4 | Ability range "still too low" | Must be **re-solved on top of this rescale**, and a range that felt short at 38 m and is only scaled to 51.3 m will feel *identical* — the ask is explicitly more than proportional. Oracle re-run needed for anything touching Assassin's `ExecuteBounty` |
| 5 | Gap-closers must fire with no enemy in range | Fix declaratively (a virtual `RequiresTarget` on `AbilityBaseSO`, in the spirit of the existing `PlacesZone` / `ReportsCastHits` pair) — **not** scattered `IsUsable` overrides. Maestro hedged *"most of them at least"*, so each mobility ability gets an individual call, with both buckets pinned in an EditMode test. Watch the knock-on: `AbilityRangeIndicator`'s grey whiff ring and `HitFeedback.ObserveOwnCast` key off hit counts, so a gap-closer that legitimately hits nothing must not get whiff-styled — same bug class as the placed-zone false whiff fixed 2026-08-02 |

### Camera: `_orthoSize` deliberately NOT changed — it is the whole mechanism

The brief expected a pull-back. **Do not apply one without a play test.** `MatchCamera`
follows the local chicken at `_orthoSize = 5.6` — a ~11.2 m tall window that **never framed
the 38 m arena**. Scaling it by 1.35 would exactly cancel the screen-relative motion
increase and make the entire change a perceptual no-op (CONVENTIONS.md: "the closer
`_orthoSize` is, the less screen-relative motion you'll see"). The real cost is reaction
time: threats now enter that fixed window 35% faster. That is a `ux-designer` call.

Its four hardcoded `(±19, ±19)` corners were replaced with unit directions — only the
*bearing* was ever used, so the arena half-size was encoded there for no reason.

### `Mobile_RPAsset.m_ShadowDistance` re-derived — stays at 26

**The driver is the camera, not the arena, so the rescale does not change it.** From
`_distance = 30`, `_pitch = 30°`, `_orthoSize = 5.6`: the visible ground spans view depth
**20.30 → 39.70 m**, containing no arena term at all.

The old rationale ("the arena is 38 m, so every prop sat inside the shadow frustum") was
about total *caster count* within the shadow radius, not framing — and that argument
**improves** with a bigger arena: props spread over 51.3 m instead of 38 m put roughly
(38/51.3)² ≈ **55%** as many casters inside any fixed radius. Cost goes down, not up.

⚠️ **Pre-existing, unrelated finding:** 26 m covers only **29%** of the visible frame
height, so ~71% of the Android frame renders with no main-light shadows. The camera-derived
requirement is ~**42**. PC (50) covers it fully, which is why this was never seen. **Not
changed here** — it is a mobile frame-time tradeoff for `render-pipeline-artist`, not part
of a rescale.

### Flagged for `mechanics-designer`

- **Knockback impulses scaled x1.35** (Cluck Shock 12→16.2, Roll Push 10→13.5, Snatch
  6→8.1, Spine Coat 8→10.8). These are world-units/sec *added on top of* the victim's own
  movement; holding them while every `MoveSpeed` rose 35% would have silently turned a shove
  into a nudge the victim walks out of. Ability *multipliers* (Speed Burst, Shadowstep,
  Turtle, Roll) needed nothing — they scale for free.
- **Jump tiers held** at 5 / 10 / 18 m. The rule applied throughout: **velocities scale
  (they are speeds), distances hold (they are sized against obstacles that did not grow)**.
  Piles keep their absolute footprint, so a jump still clears exactly what it used to — but
  a jump is now worth 35% less as *map traversal*. Deliberate; wants a play test.
- **Piles drop from ~10.6% to ~5.8% of the floor.** Maestro asked to hold their size
  ("save the value just in case") — the x1.35 values are recorded in a comment on each
  field: centre **10.53×8.78**, contested **5.67×4.73**, personal **4.86×4.05**. May read
  sparse; that is a `level-designer` eyeball.

### ⚠️ Pre-existing drift found, deliberately NOT fixed

The Oracle fixture's absolute coordinates are **smaller than the arena the game builds**:
base at r = 21.0 vs a real spawn at r = 30.8, doorstep piles at r = 16.5 vs a real 22.9. It
predates the current `_baseCornerDistance` and was never re-derived. Correcting it would
lengthen every trip and force a **full re-solve of all three classes' speeds** — a balance
change, not a rescale, so it is out of scope. `OracleFixture_Scale_TracksTheAuthoredArena`
now pins the fixture-to-arena *ratio* (0.6442) so the two cannot drift further apart
silently. Worth scheduling.

---

## Peck foraging, four slots, specializations (2026-08-13) — committed on `develop`

Spec: `docs/superpowers/specs/2026-08-13-peck-foraging-and-four-slot-loadout-design.md`.
Thirteen commits from `82b675a` to `d56a80d`. **EditMode 274 → 285, all green.**

**The headline is a bug, not a feature.** The playtest complaint "chickens move too
fast" was a **regression**: shipped `ChickenStatsSO` move speeds had drifted +17–20%
above the Oracle-solved values (9/9/10.5/10.5 against a solved 7.5/7.5/9.0/9.0),
putting Fatty at −1.8 s and Warrior at −1.9 s, both **outside** the ±1.5 s SCT
tolerance. Two of four classes were violating the axiom.

⚠️ **The suite could not see it, and that is the durable lesson.** `BalanceOracleTests`
hardcoded the design numbers as `OracleChicken` literals, so it asserted "the spec
satisfies the spec" and never opened a `.asset` file. It now loads the real assets, and
was verified load-bearing by reintroducing the drift. **Never restate a test's inputs as
literals when the test exists to guard authored data.**

**What changed, in dependency order:**

| Area | Change |
|---|---|
| Balance | Speeds reverted to spec. Pile footprints −35% (25% → 10.6% of arena floor) |
| Renames | `Peck` → **Snatch**, `Flying Peck` → **Dive Bomb**, freeing the Peck name |
| Oracle | Collection is now `ceil(food / PeckAmount) × PeckCooldown`, not `food / rate` |
| Gameplay | **Peck** replaces automatic pile drain. 3 food/press, per-class cooldown, 0.4 s movement lock |
| Slots | **Four ability buttons for every class.** Peck force-equipped except on Assassin |
| Passives | The **nine designed specializations** replace the damage-era roster |
| Assassin | Execute pays a flat **ExecuteBounty** on top of stolen cargo; SCT-exempt |
| Cleanup | The whole `FoodPickup` subsystem deleted — nothing spawned it any more |
| Pools | Nine abilities widened; every class now chooses from 8–11 |
| Animation | A real **Peck clip**, derived from the Idle take's own peck beat |

**Traps found and closed along the way — each was silent:**

- `Game.unity` **overrides** `MapGenerator`'s C# field initializers. Editing the code
  defaults alone changed nothing at runtime. Always edit the scene too.
- `ResolveLegalLoadout` treated **any** `Common` ability as legal for every class,
  consulting `AllowedClasses` only for `Character` ones. Harmless until Peck shipped as
  a class-restricted Common — the backfill would have handed it to the Assassin.
- **Bots would have starved.** `BotController.CollectFood` only ever *walked to* the
  pile; collection was the automatic drain. `BotRole.Forage` + `TryPeckAtPile` fixed it.
- Three shipped passives (Mighty, Bracer, Opportunist) modified **damage**, in a game
  with no damage. Warrior's entire fork — including its signature — was inert.
- `AbilityIconStyle` maps 26 types but only **14** USS rules exist; the rest render
  blank hexes. Listed in `AbilitySystemTests.IconsNotYetAuthored`. **Needs `artist-2d`.**

**Verified `NetworkButtons` is `Int32`-backed** (bit 31 round-trips), so 9 of 32 input
bits are in use. This was the spec's one blocking unknown.

### ⚠️ Not yet verified — none of this has run in Play Mode

The EditMode suite covers data and rules; it cannot tell you how the game *feels*.
Outstanding for a live session:

1. **Does pecking feel right?** 0.4 s lock, cooldowns 0.75/0.78/0.91. Fatty is pinned
   ~9.6 s to fill 35 cargo — that pinned window is the whole point, and it is a guess.
2. **The 4th hex is placed for CLEARANCE, not ergonomics.** The original three came from
   shipped UGUI tunables (ART §6.7); `a4` has no such reference. **Needs `ui-designer`
   on a real Pixel 9.**
3. **Assassin viability.** `ExecuteBounty = 5` matches the magnitude of the ground drops
   it replaced, but the Predation axiom still has no real C and T.
4. **`Drop & Go`** is recorded as ~27% of Speedy's SCT and wants a stat re-solve.
5. **`LeaderExecuteBountyMultiplier = 2`** is an unsolved first guess.

---

## Mobile cost pass + prop prefabs + idle peck

A planned "texture bake" pass was **cut after measurement**, and two better wins
replaced it. Recorded here because the reasoning is easy to lose.

**The number that mattered was vertices, not triangles.** `prep_prop.py` was calling
`shade_flat()`, which shares no normals between faces, so the exporter splits a vertex
per triangle. Measured on `wall_segment` at 4,000 tris: flat = **11,174 verts** (2.79
v/t), auto-smooth 35° = 6,649 (1.66), smooth = 4,679 (1.17). The whole map was
**712,222 verts** for 257k triangles. Auto-smooth is visually identical to flat here and
took the scene to **415,118 verts (-42%)** with the triangle count unchanged. Vertices
are what the mobile vertex pipeline and the static batcher actually pay for.

The flat-shading rationale in that script had also gone stale: it blamed black shading
wedges on smoothed normals, but commit `23a38ad` established those were **UV collapse
from over-decimation**, and flat-vs-smooth renders were identical. Diagnosis fixed.

**Texture bake: attempted, does not work here, do not retry as-is.** Cycles
selected-to-active bake onto a hard-decimated low-poly was spiked on `wall_segment`. The
bake runs and transfers colour, but the result is still broken at 700 tris. Root cause is
**shell count, not UVs**: TRELLIS emits these props as 100–370 disconnected shells, so a
700-triangle budget is under two triangles per shell and whole shells collapse to slivers
however the texture is authored. A voxel remesh (`--voxel` in `bake_prop.py`) fuses shells
and is the only route that could make heavy decimation viable — untested beyond a first
pass. `bake_prop.py` is kept for that, not for production use.

**Other wins, both cheap:**
- `Mobile_RPAsset` `m_ShadowDistance` **50 → 26**. The arena is 38m, so every prop sat
  inside the shadow frustum and rendered twice per frame. Ground clutter (piles, barrel,
  crate, hay, trough, nest) now has shadow casting **off**; only walls, coops and silos
  cast. 46 of 80 renderers cast, down from all of them.
- Prop textures: Android override **ASTC_6x6 + mipmaps + streaming**, max size 512 for
  wall/coop/silo and 256 for small clutter. Editor texture memory **52.0 MB → 14.0 MB**.

**Prop prefabs** now exist at `Assets/_Game/Prefabs/Props/Prop_*.prefab`. Each carries the
−90° X axis correction, the base-on-origin offset, static flags, shadow-casting mode and
(for coop/silo) a collider. Prop FBXs still export without Blender's Z-up→Y-up conversion
— the chicken rigs convert correctly because they carry an armature — but that correction
is now authored **once per prop** instead of at every call site, so fixing it at export is
deferred indefinitely. `Map.unity` instantiates prefabs, not raw FBX assets.

**Idle clip rewritten with a peck.** Old amplitudes (head 3°, tail 2.5°) measured 2.2%
vertical excursion against Walk's 6.0% and read as a frozen bird. Now head 9°, neck 6°,
tail 8°, plus an asymmetric peck (fast dip, hold, slower rise) at frames 40–62 of a
72-frame loop — measured **11.7% excursion**.

⚠️ **The peck's Neck rotation must stay negative**, matching the breathing cycle and Walk.
The neck pivot sits inside the torso, so a *positive* neck rotation swings the head into
the chest: at `Neck +34` the head and beak disappear inside the body and only the comb
still protrudes. The first version of this shipped that way. It measured a *better*
22% excursion and the head bone height read as plausibly lowered — the numbers all looked
like a deeper peck while the head was simply invisible. Only rendering the frame and
checking the head was actually present caught it. Deliberately **no** procedural whole-body bob
was added: `ChickenAnimator.ApplySkeletalOffsets` writes rest position and scale
unchanged, which is what makes feet-on-ground structural, and the live `_idleBobHeight` is
scoped to the `ApplyLegacyProcedural` fallback on purpose. A chicken idle reads through
head/neck articulation, not through the body rising on planted feet.

**Verification:** EditMode **274/274** (268 baseline + 6 skeletal-animation tests — note
the `268/268` further down this file is historical, not current). All four rigs re-imported
Generic, `isHuman=False`, 5 clips, loop flags correct (Idle/Stunned/Walk loop; Cast/Hit
one-shot), and **textures still bound** after re-export — that remap is the documented
silent-failure surface, so check it explicitly on any future re-export.

---

## Latest tag

`v0.3.1-alpha` — Debug logging, deposit fix, cargo feedback, base tinting. Pinned at commit `7fe855e`.

Earlier tags:
- `v0.3.0-alpha` (`312f511`) — Pre-test polish + build tooling.
- `v0.2.0-alpha` (`7ee1742`) — Phase 9 polish (audio service, registries, reconnection).
- `v0.1.0-alpha` (`10e527c`) — Core gameplay loop closed.

All tags pushed to origin.

---

## Headline numbers (read this before quoting a figure from a session entry below)

| | |
|---|---|
| **EditMode suite** | **327 / 327 passing**, 0 failed, ~3.3 s (observed 2026-08-15 via `tests-run`) |
| Trajectory | 178 (pre-feedback baseline) → 196 → 223 → 246 → 266 → 268 (texture + tint guardrails) → 274 (skeletal anim) → 285 (Peck / four-slot) → 289 (arena x1.35) → 294 (map rescale) → 309 (playtest items 2–5) → 314 (lobby match settings) → **327 (ability range guides)** |
| Compile state | Clean. Console errors are MCP negotiation / `script-execute` noise only — no C# errors. |
| Branch | `develop`, **uncommitted** |

⚠️ Session entries below are a **historical log** and quote the test count that was
correct *at the time they were written* (116, 141, 196, 223…). They are not stale bugs to
be corrected — this table is the only current figure.

---

## 🎨 Chicken art quality pass — textures bound, Warrior regenerated, tri budget levelled (2026-08-07) — verified in Play Mode, not committed

Three-part follow-up to the model wiring below. Everything is in the working tree; **nothing
committed**.

### 1. Baked albedo atlases are now actually on the models

The atlases were never lost — every rigged `.fbx` embeds a valid 1024² PNG (exported with
`path_mode="COPY", embed_textures=True`). The failure was purely Unity-side: the importer's own
`Material_0` comes through with `_BaseMap` unset, so the chickens rendered untextured while the
texture sat inside the file.

- Atlases extracted to real project assets: `Assets/Generated/Textures/{class}_chicken_albedo.png`.
- Four URP/Lit materials in `Assets/_Game/Art/Materials/Chicken_{Warrior,Speedy,Fatty,Assassin}.mat`,
  each binding its class atlas to `_BaseMap`, `_BaseColor` left **white**.
- Bound via the **`.fbx` importer's `externalObjects` remap** (`(Material, Material_0)` → the class
  `.mat`), not by touching the renderer at runtime. The remap lives in the `.meta`.

⚠️ **The remap is a silent-failure surface.** A re-import, a `.meta` conflict, or a "clean up
unused materials" pass drops it and the chickens go back to untextured grey with nothing logged.
`DataIntegrityTests.ClassRegistry_EveryModel_ResolvesToATexturedInstancedMaterial` now asserts the
whole chain (URP/Lit shader, non-null `_BaseMap`, white `_BaseColor`) so the suite catches it.

### 2. Tint no longer double-applies over the texture

URP/Lit computes albedo as `_BaseMap × _BaseColor`, and each atlas is *already* the class hue —
so the old full-strength flat tint multiplied the class colour into itself and turned a maroon
bird into dark mud. But the tint also carries player-identity readability at ortho-iso distance,
so it could not simply be dropped.

Resolution: `ChickenClassRegistrySO.Entry` gained **`TintStrength`** (authored at **0.25** on all
four entries) and `ChickenVisuals.ApplyTint(Color, float)` lerps `white → TintColor` by it. The
blend happens **inside** `ApplyTint`, and the *effective* colour lands in `_currentTint`, so the
dead-state grey lerp, the opacity multiply, and `HitFeedback`'s flash hand-back via `BodyColor`
all keep working unchanged and none of them needs to know a strength exists. The renderer scan
stays scoped to the model subtree — nameplates/health bars are still excluded.

`DataIntegrityTests.ClassRegistry_EveryEntry_HasAnAuthoredTintStrength` pins the band to
`0 < strength ≤ 0.6`: 0 silently loses the class hue cue entirely, near-1 washes the art out.

### 3. Warrior mesh regenerated — root cause was its source concept image

Warrior was markedly cruder than the rest (4 514 tris vs 10 392 / 12 917 / 15 190) and read
in-game as a flat wide red mass. **Cause confirmed, not guessed:** `Assets/AIConcepts/warrior_chicken.png`
was an img2img "relight" pass at denoise 0.35, and came out visibly blurry *and* with human arms
and clawed hands — violating the approved non-human style spec. TRELLIS reconstructs detail from
image detail, so the soft input produced a structurally simple mesh: **114 loose islands vs
195–253** for the other three.

Fix: regenerated the concept as a **direct Flux txt2img** in the approved unified style (6 variants
generated, all visually checked for the human-arms failure mode, best one kept), then re-ran the
mesh stage. The new raw mesh came back with **368 islands** — the lead was correct.

| | old | new |
|---|---|---|
| Concept | blurry img2img relight, human arms + hands | sharp txt2img, folded bird wings |
| Raw TRELLIS islands | 114 | 368 |
| Rigged tris | 4 514 | 11 000 |
| Mesh bbox | 2.88 × 2.36 × 1.60 (abnormally wide) | 1.66 × 1.20 × 1.60 (in line with the cast) |

The old concept, mesh, rig and atlas are backed up under the session scratchpad in case the new
Warrior is ever rejected.

⚠️ **The Warrior atlas was re-extracted.** The new mesh has a new UV layout, so the old
`warrior_chicken_albedo.png` no longer matched. It was overwritten **at the same path** to preserve
its GUID (`55252fe6…`), which is what keeps `Chicken_Warrior.mat`'s binding intact. Regenerating any
other class's mesh needs the same treatment.

### 4. Tri budget levelled

`blender_cleanup.py --tris` defaults to 22 000, which is why none of the originals were ever
decimated. All four were re-cleaned at `--tris 11000` (Assassin left alone, already under it).

| | before | after |
|---|---|---|
| Warrior | 4 514 | 11 000 |
| Speedy | 12 917 | 11 000 |
| Fatty | 15 190 | 10 999 |
| Assassin | 10 392 | 10 392 |
| **Total cast** | **43 013** | **43 391** |

Same total budget, evenly distributed, with Warrior no longer the weak link. Decimation was
verified non-destructive by rendering before/after — Speedy and Fatty are visually unchanged, and
their embedded atlases came out **byte-identical**, so their material bindings were untouched.

**Honest note on the budget:** 43 k tris across the four-chicken cast was never the Android
bottleneck — 4 skinned meshes is 4 draw calls, and mid-range 2021+ GPUs eat this. The pass was
worth doing for *consistency*, not for frame time. If Android perf work is needed later, look at
draw calls, overdraw and fill rate first, not this number. **No LOD groups exist yet.**

**Also fixed:** `fatty_chicken_rigged` has only 21 of 22 vertex groups (`LeftToeBase` carries no
weights). This was checked against the pre-decimation backup and is **pre-existing** — a property
of the auto-rigger's nearest-bone skinning on Fatty's geometry, not a decimation regression. Moot
while no skeletal clips exist; would matter if a toe-curl animation is ever authored.

**Verification:** 268/268 EditMode. Play Mode solo run — all four classes render textured, upright,
feet on ground, correct per-class model and hue. Console clean of model/material errors (the
`CharacterController.Move called on inactive controller` and `Not inside a Renderpass` entries in
the log are artifacts of the inspection scripts used to stage screenshots, not gameplay).

⚠️ *(Superseded: `Assets/Generated/` was committed in `13a8804`.)* `Assets/Generated/` was **entirely untracked**, including the `.meta` files carrying the Generic
rig setting *and* the `externalObjects` material remap. Committing the `.fbx` files without their
`.meta` files resets the rig to Humanoid (models sink through the floor) **and** drops the texture
binding. Commit them together.

---

## 🐔 Per-class chicken models wired in (2026-08-07) — verified in Play Mode, not committed

The four generated rigs (`Assets/Generated/{warrior,speedy,fatty,assassin}_chicken_rigged.fbx`)
now replace the placeholder capsule. Approach: `ChickenClassRegistrySO.Entry` gained
`ModelPrefab` + `ModelAvatar`, and `ChickenController.Spawned` instantiates the model as a
child of the chicken root. No new `[Networked]` state and no new RPCs — every peer builds its
own model locally from the already-replicated `Class`.

**What changed**

- `ChickenClassRegistrySO` — `Entry.ModelPrefab` (GameObject) + `Entry.ModelAvatar` (Avatar).
- `ChickenController` — `AttachClassModel` / `BindAvatar`; the "no registry entry" case now
  logs an `Error` instead of silently rendering nothing.
- `ChickenVisuals.SetModelRoot(Transform)` — re-scans the tint renderers **scoped to the model
  subtree**. A whole-hierarchy re-scan would sweep the nameplate / world-bar / badge TextMeshes
  into the tint set and the hit flash.
- `HitFeedback.RefreshBodyRenderers()` — same problem, called explicitly because `Spawned`
  order between sibling `NetworkBehaviour`s is not guaranteed.
- `Chicken.prefab` — `PlaceholderModel`, `MeshFilter`, `MeshRenderer` removed from the root
  (28 → 25 components). `Doppelganger.prefab` inherited the removal. `PlaceholderModel.cs` and
  `PlaceholderMeshFactory.cs` stay — `FoodPile.prefab` and `PlayerBase.prefab` still use them.
- `ChickenClassRegistry.asset` — all four entries populated.
- `DataIntegrityTests.ClassRegistry_EveryEntry_HasItsModelAndGenericAvatar` added.

**⚠️ The rigs must be imported Generic, NOT Humanoid.** This is the trap in this work.
Unity maps these Mixamo-named skeletons to Humanoid with zero complaints (`isValid &&
isHuman`, all 22 bones), so Humanoid looks correct. It is not: humanoid retargeting rebuilds
the pose in human muscle space every frame. Measured live — it stretched the chicken from
1.60 m to 1.75 m, splayed the limbs, and put the feet **1.04 m below** the CharacterController
capsule, i.e. sunk through the floor. With Generic the model spans the capsule exactly
(feet at ground, `footVsGround = 0.0000` on all four classes). All four `.fbx` files are now
`animationType = Generic, avatarSetup = CreateFromThisModel`. The EditMode test above asserts
`!isHuman` so a re-import can't quietly reintroduce it.

**Vertical offset:** model child sits at `localPosition.y = -0.8`, derived at runtime as
`characterController.center.y - characterController.height * 0.5f`. The meshes are authored
with the origin exactly at the feet and a height of exactly 1.6 m — the same as the capsule —
so the model fills the capsule precisely. Nothing is hardcoded.

> **Correction (2026-08-09).** The pre-rebuild claim that the models were "normalised to
> exactly 1.6 m" was **measured on the wrong axis**: the old cleanup script assumed Z-up and
> normalised front-to-back *depth*, while the true heights had drifted to Speedy 2.292 /
> Fatty 1.846 / Warrior 1.657 / Assassin 0.994. The rebuilt rigs are now genuinely 1.600 tall.
> Re-verified independently from the FBX vertex data: mesh-local `Z[0.000 .. 1.600]` on all
> four, and each node carries the Blender `Lcl Rotation = (−90, 0, 0)` Z-up→Y-up conversion,
> so mesh-local +Z is world +Y — i.e. **height 1.600 with feet exactly at the origin**. Depth
> (world Z) is what legitimately varies per class: Warrior 1.545, Speedy 1.117, Fatty 1.387,
> Assassin 2.576. When re-checking this, measure the axis *after* the −90° node rotation —
> that is precisely the mistake that produced the original wrong number.

**Known state, out of scope, still open:**

- **Skeletal AnimationClips now exist and own articulation** (2026-08-09; supersedes the
  earlier "no clips exist and by design none are needed" entry). The rigs were rebuilt with an
  18-bone bird skeleton (Root, Hips, Spine, Chest, Neck, Head, Beak, Tail, Wing/WingTip L+R,
  Thigh/Shin/Foot L+R) and **smooth inverse-distance skinning over the 3 nearest bones**,
  replacing the nearest-bone skinning that tore. Hard-pose bbox change is now only
  −3.7% / −1.1% / +4.6% (the old rig blew up +26% on a milder pose), so the mesh survives posing.
  Each `.fbx` carries five clips — `Idle` (60f loop), `Walk` (24f loop), `Cast` (20f),
  `Hit` (14f), `Stunned` (48f loop).

  **The split now in force:**
  - **Clips own articulation** — legs, wings, neck, spine, tail, and every reaction beat.
  - **`ChickenAnimator` owns only what a fixed-length in-place clip cannot express**: the
    forward lean (a function of live speed) and the banking roll (a function of live yaw rate),
    plus rest-pose anchoring. It writes **no vertical position offset and no scale at all** on
    the skeletal path.
  - **Retired:** the locomotion hop, and the procedural idle bob / cast crouch / hit squash /
    stun sag — all superseded by the clips.
  - **Fallback:** if the avatar or any of the five clips fails to bind, `ChickenAnimator`
    reverts to the full legacy procedural set, so a broken re-import degrades to a moving
    chicken rather than a frozen one.

  Wiring: five empty placeholder clips in `Assets/_Game/Art/Animations/Placeholders/` sit in the
  shared `Chicken.controller`'s five Motion slots and act as the **override keys**; at spawn
  `ChickenController` builds a per-class `AnimatorOverrideController` (cached, four instances
  total) from the clips referenced on `ChickenClassRegistrySO.Entry.Clips`. The clips must be
  referenced from the registry rather than discovered from the model, because they are sibling
  sub-assets of the `.fbx` that nothing in the spawned hierarchy points at — enumerating them
  needs `AssetDatabase`, which does not exist in a player build.
  Re-run **`Cluck Wars/Animation/Wire Skeletal Clips`** after any rig re-export.

  Verified from the FBX data (2026-08-09): every curve targets the armature child
  (`*_chicken_rig`) or a bone below it — **no clip keys the model root**, so the clips and
  `ChickenAnimator`'s model-root write never collide and no pivot GameObject is needed.
  The Walk cycle is a genuine out-of-phase stride: `ThighL` peaks at 0.750 s and `ThighR` at
  0.250 s of a 1.0 s loop (52° amplitude), shins 20.8° on the opposite phase.

  > **OUTSTANDING — the code landed, the ASSETS have not been authored yet.** The Unity Editor
  > was hung throughout this session (main thread spinning, `Editor.log` frozen, MCP bridge
  > unreachable), so none of the Editor-side steps could be executed or verified. The C# was
  > type-checked offline via `dotnet build` (runtime + editor + tests, 0 errors), but **nothing
  > was run in Unity**. Remaining, in order:
  >
  > 1. Restart the Unity Editor (it is hung; a restart is required, not just a refresh).
  > 2. Run **`Cluck Wars/Animation/Wire Skeletal Clips`** — creates the five placeholder clips,
  >    assigns them to the controller's Motion slots, **fixes Loop Time on all four .fbx
  >    importers**, and populates all four registry entries.
  >
  >    On the loop flags: all four rigs import with `clipAnimations: []`, so Unity generates the
  >    clips from the takes with `loopTime` defaulting to **false**. Idle, Walk and Stunned would
  >    each play once and hold the last frame — an idle chicken that animates for two seconds and
  >    then freezes, i.e. the exact symptom this work exists to remove. Loop Time is *importer*
  >    state, not clip state, so it cannot be fixed on the clip asset. The tool now seeds from
  >    `defaultClipAnimations` (inheriting the real take names and frame ranges), sets the flags,
  >    and reimports. It touches the Animation tab only — `animationType`, `avatarSetup` and the
  >    `externalObjects` material remap are left alone. **Re-run after every rig re-export.**
  > 3. Run the EditMode suite. Baseline before this change was **268/268**; six tests were added
  >    (`ClassRegistry_EveryEntry_HasFiveClipsFromItsOwnFbx`, `ClassClips_HaveTheExpectedLoopFlags`,
  >    `ClassClips_DoNotKeyTheModelRootTransform`,
  >    `ChickenController_EveryState_HasAMotionMatchingItsOverrideKey`,
  >    `PlaceholderClips_ExistAndCarryTheExpectedLoopFlags`,
  >    `ChickenController_Parameters_MatchTheNamesAndTypesHashedInCode`) → expect **274**.
  >    `ClassClips_HaveTheExpectedLoopFlags` is now the regression guard for step 2's importer fix
  >    rather than a manual chore: if it fails, step 2 did not take (check its `problems` output for
  >    an unmatched take name).
  > 4. Playtest a solo match and confirm chickens stand upright, walk with visible leg movement,
  >    idle when still, and react on hit/cast/stun. **Not yet done.**
  >
  > No prefab wiring is required: `Chicken.prefab` already carries the Animator with
  > `Chicken.controller`, and `Doppelganger.prefab` inherits it as a variant. The stale
  > `_animator:` entry on `Chicken.prefab` is now genuinely dead — `ChickenAnimator` resolves the
  > Animator via `GetComponent` in `Awake` and has no serialized `_animator` field.
- ~~**The FBX materials carry no textures.**~~ **This was wrong.** The baked atlases *did*
  survive export — every rigged `.fbx` embeds a valid 1024² albedo. They were simply never
  surfaced onto a usable material. **Resolved** — see the art-quality pass entry above.
- ~~Tri counts are uneven: Warrior 4 514, Assassin 10 392, Speedy 12 917, Fatty 15 190.~~
  **Resolved** — levelled to ~11 k each, see the art-quality pass entry above. **No LOD groups
  exist yet** — still open, though the budget is not currently the Android bottleneck.
- `fatty_chicken_rigged` maps 21 of 22 bones (`LeftToeBase` carries no skin weights). Confirmed
  pre-existing and independent of the Generic/Humanoid question and of the decimation pass.

**No Maestro prefab-wiring steps outstanding** — the registry asset and `Chicken.prefab` were
both edited through the MCP and verified by re-reading them back.

---

## 🎯 Casting model rework + placed-zone whiff fix (2026-08-02) — code-complete, **UNVERIFIED**, not committed

Two fixes on top of the Stage 1–5 feedback system. **The Unity MCP was disconnected for
this session, so nothing here was compiled or run.** Treat every claim below as unverified
until Maestro runs the checks in "What Maestro must run".

### 1. Casting model: no tap window, always fire on release

Maestro's decision, verbatim: *"I want no window, I want a fire on release. If user holds,
there is feedback, if not there is speed."* This **replaces** the previous tap-vs-hold
design; there is no longer any tap/hold branch for *firing*.

The bug: `AbilityHoldStateMachine.Decide` called `BeginCharge` on the first tick the hold
bit read true, so every human tap entered aim-hold — movement stutter, a one-tick telegraph
flash, and a wind-up glow that fired on every press and was therefore worthless as a
"they're charging" tell. `FeedbackTuning.TapHoldThresholdSeconds` (0.12 s) was **never read
by any executing code**.

The fix: a **pending-hold** state that lives only in `AbilityController` as StateAuthority
scratch (`_pendingHoldSlot` / `_pendingHoldSeconds` — not networked, no new RPC). A hold
enters pending first and is promoted to the networked `ChargingSlot` only after clearing the
threshold. Because the telegraph, the target marks, the wind-up glow and
`ChickenController.IsAimRotating()` all already key off `ChargingSlot`, **all four gate
themselves for free — none of those three consumers were touched.**

- Release always fires, from either side of the threshold.
- Under the threshold: no telegraph, no marks, no glow, **no aim-rotate movement lock**.
- At/above it: the full aim package, and the movement cost that pays for it.
- At 32 Hz the boundary lands on the 4th accumulating tick (4 × 0.03125 = 0.125 s ≥ 0.12).

`FeedbackTuning.TapHoldThresholdSeconds`' doc comment was rewritten, not deleted: its old
warning ("must be clocked off local raw input, never the replicated hold bit, or Shared
Mode latency inflates the felt threshold to ~170 ms") was correct *for the old model*, where
a tap had to wait out a window before committing. Under the new model the cast fires on
release with unchanged latency and the threshold only measures a *duration*, which is
preserved under a constant input delay — so tick-accumulated measurement is now the right
clock. The corrected reasoning is in the file.

### 2. Placed zones no longer report a false whiff

`AbilityController.TryActivate` snapshots `LastCastHitCount` at cast time, but Root Egg and
Feather Trap *place a zone* — the hit happens later, in `AbilityZone`. Root Egg spawns at the
caster's feet (`AimForwardOffset = 0`, `AffectsSelf = false`), so on open ground the count
was 0 on **every** cast and both `HitFeedback.ObserveOwnCast` and `AbilityRangeIndicator`'s
grey cast ring whiff-styled a perfect placement. They dodged the existing `AimShape.None`
exemption because they declare a real `ForwardCircle`.

- **2a** — new `AbilityBaseSO.PlacesZone` (virtual, true on the two zone abilities) and the
  derived `ReportsCastHits => AimShape != None && !PlacesZone`. Both whiff consumers now
  gate on that one predicate; an EditMode test pins the exact membership of both buckets.
- **2b** — `AbilityZone.Render()` now derives the trigger moment locally on every peer (root:
  a `ChangeDetector` on the `[Networked] Consumed` false→true edge, with a `Despawned`
  fallback for the frame where two ticks run back to back; slow: a rising-edge occupancy scan
  over `ActiveControllers`) and calls the new plain-local `HitFeedback.NotifyZoneTriggered()`
  on the caster. **No new RPC, no new networked state.** The victim's side was already fully
  covered by `HitFeedback.ObserveControlStates` (`ROOT`/`SLOW` text + flash + shake), so
  nothing was duplicated there.
- **2c** — `AbilityZone`'s root trigger converted off `Physics.OverlapSphereNonAlloc` to the
  `ChickenController.ActiveControllers` registry with a planar-XZ test, and
  `AbilityAimTests.NoAbilityScript_CallsPhysicsOverlapDirectly` widened to cover
  `Gameplay/AbilityZone.cs` (deliberately *not* all of `Gameplay/`).

### ⚖️ Balance / feel changes to eyeball in a live session

1. **Quick casts no longer slow you down.** Sub-threshold taps skip the aim-rotate movement
   lock entirely. This is the intended win, but it is a real mobility buff to tap-heavy play.
2. **The wind-up glow is now a genuine tell.** It only appears on deliberate holds, so
   opponents can finally read "they're charging something".
3. **Root Egg's trigger area shrank slightly.** It now measures to a chicken's transform
   pivot instead of the nearest point on its capsule — roughly one collider radius harder to
   set off. The drawn ring is now the truth, which is the point, but it is a real nerf.
4. Root Egg / Feather Trap now flash their **accent** cast ring instead of the grey whiff
   ring, and the caster gets a micro-shake when the zone actually catches someone.

### 🔧 Maestro — hand-wiring

**None.** No new prefab components, Inspector fields, SOs or scene changes. `NotifyZoneTriggered`
is resolved via `GetComponent<HitFeedback>()` on the already-wired Chicken prefab; if that
component is ever missing the zone logs a `Warn` rather than failing silently.

### What Maestro must run (nothing below was executed)

1. `Assets → Refresh` / let Unity recompile — **compile status is UNVERIFIED**.
   `AbilityHoldStateMachine.Decide`'s signature changed (3 new parameters + a new
   `ChargeAction.BeginPendingHold`); the only production caller and the test suite were both
   updated, but this has not been compiled.
2. EditMode suite. Baseline before this work was **246/246**. This change is expected to add
   roughly **+10** tests (8 in `AbilityActivationRulesTests`, 2 in `AbilityAimTests`) and
   rename two; the resulting number has **not been observed** — do not quote one until it is.
3. Live feel check: tap an ability and confirm zero movement stutter and no telegraph flash;
   hold past ~0.13 s and confirm the telegraph, marks, glow and aim-rotate all engage.
4. Live check: cast Root Egg on open ground → accent ring, not grey. Walk a rival onto it →
   caster feels a micro-shake, victim gets the `ROOT` beat.

---

## 🎯 Ability-feedback system Stage 1 — aim descriptor + single-truth targeting (2026-08-01) — code-complete, not committed

Implements `docs/FEEDBACK.md` §4/§8 Stage 1: one declarative `AbilityAimShape` per
ability, feeding a single `AbilityBaseSO.GatherTargets`/`HasAnyTarget` scan that the
usability gate and every `OnActivate` now share. No visual change in this stage —
pure architecture + tests, laying the ground for the hold-to-aim preview (Stage 2+).

**New files**
- `Assets/_Game/Scripts/Abilities/AbilityAim.cs` — `AbilityAimShape` enum +
  `AbilityAim` static class (pure, MonoBehaviour-free geometry; planar/XZ distance
  and angle tests only, mirrors `FoodPileMath`'s shape for EditMode testability).
- `Assets/_Game/Scripts/Editor/Tests/AbilityAimTests.cs` — 18 new tests: pure
  geometry per shape, descriptor↔tuned-field parity over the real `.asset` files,
  completeness (every offensive ability declares a real `AimShape`), the
  `WouldAffect ⇒ IsInAimShape` invariant, and a "no ability calls
  `Physics.Overlap*` directly" regression lock.

**`AbilityBaseSO` additions** — `AimShape`, `AimRadius`, `AimForwardOffset`,
`AimConeAngle`, `AffectsEnemies`, `AffectsSelf` (all virtuals, no asset
re-authoring needed), `ExtraTargetFilter` (protected hook for cargo/immunity
conditions), `IsInAimShape` (geometry only — Stage 3's telegraph uses the gap
between this and `WouldAffect` to draw the grey "in the area but no effect"
overlay), `WouldAffect` (the full predicate: in-shape AND alive AND not a decoy
AND on the right side AND passes `ExtraTargetFilter`), `GatherTargets`
(the one target scan in the codebase — zero-allocation, insertion-sorted by
distance, ≤4 entries) and `HasAnyTarget` (early-out version for per-frame
polling). `IsUsable`'s default now routes through `HasAnyTarget` instead of the
deleted `HasEnemyInRange`.

**Every ability's `OnActivate` refactored** to consume `GatherTargets` — no
`Physics.Overlap*` call remains anywhere under `Assets/_Game/Scripts/Abilities/`.
`FeatherTrapAbilitySO`/`RootEggAbilitySO` keep no scan loop (they place a zone;
the descriptor exists only so the future preview can draw the right footprint).
`MarkKillAbilitySO.IsUsable` keeps its bespoke override (post-mark "kill ready"
state) but its pre-mark range check now routes through `HasAnyTarget`.

**Deliberate behaviour changes** (all required by "preview must equal hit" —
flagged for `mechanics-designer`/`qa-reviewer` review, no tuned values touched):
1. **Wing Slam is now a 120° forward cone** instead of a 360° circle at the same
   2.5 m radius (Ambush is untouched — still a full circle, verified by a test
   asserting 360°-cone containment equals `SelfCircle` containment).
2. ~~**Doppelganger decoys are no longer valid ability targets.**~~ **REVERSED
   2026-08-02** — see the targeting/shape session entry at the top of this file.
   Maestro's call: *"Make them valid, if not ability loses its meaning."* The
   `IsDecoy` guard was removed from `WouldAffect`. The consistency worry recorded
   here was unfounded and backwards: `Doppelganger.Spawned()` sets `IsDecoy` on
   every peer, and making decoys *valid* removes the hazard entirely, because
   targeting legality no longer depends on `Doppelganger.Spawned()` winning the
   race against `ChickenController.Spawned()`.
3. **Target scans moved from `Physics.OverlapSphere` (collider bounds) to the
   `ChickenController.ActiveControllers` registry (transform pivots)** —
   `SearchMask` no longer gates chicken targeting (field kept, doc'd as
   vestigial, still exercised by `AbilitySystemTests.PhysicsScanningAbilities_SearchTheChickensLayer`
   in case anything is ever routed through it again).
4. **Distance is now planar (XZ) everywhere**, was 3D `sqrMagnitude`.
5. **Peck's knockback now requires the target to be carrying cargo** (previously
   knocked back any target in range, cargo or not — steal-only cargo>0 gating was
   already there; knockback wasn't). Consistent with the "immune/no-effect" target
   telegraph the whole stage exists to make truthful, but is a step further than
   the spec's four called-out changes, so flagging it explicitly.
6. **Roll Trample now steals from the *nearest* rival in the sweep**, not
   whichever rival the old `Physics.OverlapSphere` happened to return first
   (undefined order). Same spirit ("first rival in lane"), now well-defined.

**Passives out of scope, by design.** `PassiveAbilitySO` subclasses (Bracer,
Combo, Immovable, Juggernaut, Mighty, Opportunist, Second Wind, Slippery) are
allow-listed by base type in the completeness test rather than named individually
— they're a different subsystem (`ModifyOutgoingDamage`/`ModifyIncomingDamage`/
`OnTraversalTick`, never `OnActivate` target scans) that Stage 1's spec didn't
touch.

**Verification**: EditMode suite 178 → **196** (18 new, 0 failed, 0 regressions —
the two `ChickenClassRegistry.asset` tests `docs/STATE.md` previously called
known-red are confirmed green, consistent with `code-architect`'s independent
re-run). Compiles clean, no new console warnings (verified via Unity MCP
`assets-refresh` + `console-get-logs`).

**Nothing for Maestro to wire by hand** — this stage is code-only, no scene or
prefab changes, no new inspector slots.

**Late-pass correction (verification sweep):** `AbilityBaseSO.AimShape`'s default
briefly derived from `JumpTier` (`JumpTier != None ? Jump : None`) instead of the
spec's plain `None`. That would have silently mis-classified `DoppelgangerAbilitySO`
as an offensive `Jump`-shape ability — its asset carries `JumpTier: Big` for the
decoy-spawn hop, but Doppelganger is a pure self-buff with no target area, and
nothing overrode `AimShape` for it. Reverted the default to a literal `None`
(`ShadowstepAbilitySO` already declared `Jump` explicitly, so nothing else depended
on the derived default); `DoppelgangerAbilitySO` keeps its own explicit
`AimShape => None` override for a future reader's benefit. Also fixed three stale
enum-member doc comments in `AbilityAim.cs` that still attributed `Jump` to Ambush
and `SelfCircle` to Stun Burst/Sneaky Steal from an earlier draft. Re-verified:
196/196 EditMode tests green after the fix, `console-get-logs` clean.

---

## 🎯 Ability-feedback system Stage 2 — hold-to-aim input + all remaining networked state (2026-08-01) — code-complete, not committed

Implements `docs/FEEDBACK.md` §2/§6/§8 Stage 2: press-to-fire becomes hold-to-aim,
release-to-fire; owns **every** networked-state addition the whole feature needs, so
Stages 3–5 are pure local presentation from here on. Builds on Stage 1's aim
descriptor (`AimShape`/`GatherTargets`/`WouldAffect`) — no re-litigation.

**New files**
- `Assets/_Game/Scripts/Gameplay/AbilityActivationRules.cs` — the pure decision
  layer factored out of `AbilityController` specifically for EditMode testability:
  `AbilityRefusal` enum + `AbilityRefusalRules.Evaluate` (the §6 precedence table:
  SlotUnavailable → Cooldown → Stunned → OtherAbilityActive → NoTarget), and
  `ChargeAction`/`ChargeDecision`/`AbilityHoldStateMachine.Decide` (the full
  hold/release/cancel/sub-tick-tap state machine as a pure function of booleans —
  no Fusion, no ability assets).
- `Assets/_Game/Scripts/Editor/Tests/AbilityActivationRulesTests.cs` — 23 new
  tests covering the refusal precedence table and every edge of the hold state
  machine (stunned mid-hold, match-stop mid-hold, cancel bit, drag-off, sub-tick
  tap, multi-slot-held priority, the 0/1-based `ChargingSlot` encoding round-trip).

**New networked state (complete list for the whole feature, per spec)**
- `AbilityController.ChargingSlot` (`byte`, 1B) — 0 = none, 1..3 = slot+1. Drives
  the opponent-visible wind-up tell (§2.4); Stage 3/4 read it, don't add to it.
- `AbilityController.LastCastHitCount` (`byte`, 1B) — targets hit by the most
  recent cast, written via `AbilityBaseSO.GatherTargets` **before** the event id
  bumps, so a peer reacting to the id always reads a consistent count. **Gap for
  Stage 4**: AimShape.None self-buffs always report 0 here (no aim shape to gather
  from) — must be treated as exempt from "whiff" styling, not literally 0 hits.
- `AbilityController.LastCastEventId` (`byte`, 1B) — bumped every activation,
  wraps at 255, one-shot signal (same pattern as `ChickenController.KnockbackEventId`).
- `ChickenController.RootTimer` (`TickTimer`, ~4B) — promoted from a plain
  StateAuthority-only `double _rootUntil` so `RootRemaining` can read a countdown
  on every peer, not just the owner. `StunRemaining` needed no new field (`StunTimer`
  was already `[Networked]`); `SlowMultiplier` deliberately gets no timer — see the
  doc comment on the property for why (no fixed end time to count down to).
- **No new RPCs.** Three new `PlayerNetworkInput.Buttons` bits
  (`AbilityHold1/2/3`, live/level-triggered, no byte-size change — same
  `NetworkButtons`) + one (`AbilityCancel`, edge-triggered).

> ⚠️ **Superseded 2026-08-02** by "Casting model rework" at the top of this file. The
> firing rule below (fire on release, always) still holds and was never the problem — but
> the *state machine summary* is stale: a rising hold now goes to `BeginPendingHold`, not
> straight to `BeginCharge`, and `TapHoldThresholdSeconds` is now genuinely consumed. Read
> the newer entry for current behaviour.

**Firing rule (the spec's one real ambiguity, resolved).** Fire on release,
*always* — tap or hold. The 120 ms `FeedbackTuning.TapHoldThresholdSeconds`
governs only whether the telegraph draws, never when the cast happens; adding a
hold-delay to firing would reintroduce the exact input lag §2 forbids. A
**sub-tick tap** (press+release both landing between simulation ticks, so the hold
bit was never observed) fires immediately rather than waiting for a hold that will
never arrive — this preserves the existing "half of taps did nothing" bugfix in
`FusionNetworkService`.

**State machine summary** (`AbilityHoldStateMachine.Decide`, StateAuthority-side,
one call per `FixedUpdateNetwork`): hold rises + slot chargeable → `BeginCharge`;
hold rises on a dead slot (cooldown/unavailable) + a same-tick press → `RefuseAttempt`
(routes to `TryActivate` so the refusal still logs once, never silent); hold falls
on the charging slot → `Fire`; press with no hold observed → `Fire` (sub-tick tap);
cancel bit, or caster becomes uncastable (stunned), or another ability activates
mid-hold → `Cancel` (clears `ChargingSlot`, never burns cooldown). Match-stop /
chicken-removed paths also clear `ChargingSlot` directly in `FixedUpdateNetwork`
(same "cancel, no cooldown" contract). `AbilityController.EvaluateRefusal(slot)`
(pure query, HUD-pollable) and `TryActivate`'s own gate both route through the
same `AbilityRefusalRules.Evaluate` table, so they can never disagree.

**Input plumbing.** `IInputProvider` gained `GetAbilityHeld(int)` (level-triggered)
and `GetAbilityCancelPressed()` (edge-triggered, same one-shot contract as the
existing `GetAbilityXPressed`), implemented in all three providers.
`TouchControlsController` now captures the pointer per-hex on down (mirroring the
joystick's existing pattern) and tracks per-slot hold + a drag-off cancel
(`FeedbackTuning.DragCancelDistancePx`, measured via a `PointerMoveEvent`
registration — not in the spec's literal event list but required to measure the
distance at all; `PointerLeaveEvent` is registered per spec but intentionally a
no-op, since the hex's own bounds are smaller than the drag threshold and firing
on leave would make that constant meaningless). `PointerCaptureOutEvent` (capture
lost abnormally) is treated as a cancel, not a release-to-fire.

**Aim rotation while charging (§2.3).** `ChickenMovement.Tick` gained an
`aimRotateOnly` parameter: while charging a directional ability (Cone /
ForwardCircle / Jump), the stick still steers facing but planar translation is
suppressed; gravity/knockback keep running unchanged. `ChickenController` decides
via a new private `IsAimRotating()` reading `AbilityController.ChargingAbility`.
Bots are unaffected (`IsBot` already returns before this code path).

**Verification**: EditMode suite 196 → **223** (27 new: 23 in the new
`AbilityActivationRulesTests`, 4 extending `ServicesAndInputTests`' `FakeInput`/
`KeyboardInputProvider` coverage for the two new `IInputProvider` methods). 0
failed, 0 regressions. Compiles clean (`assets-refresh` + `console-get-logs`
show only pre-existing, unrelated noise — a stale placeholder FileID in
`Chicken.prefab` and MCP hub-connection retries, neither touched by this stage).

**Nothing for Maestro to wire by hand.** Checked specifically whether
`TouchControls.uxml` needs a `picking-mode` change for the new pointer events —
it doesn't; the hexes were already `picking-mode: Position` (only `Ignore` on
purely cosmetic children), which is what made the existing `PointerDownEvent`
work in the first place and is sufficient for `PointerMove/Up/Leave/CaptureOut` too.

---

## 🎯 Ability-feedback Stages 3–5 — telegraph, impact, aftermath, HUD (2026-08-01) — code-complete, not committed

Closes `docs/FEEDBACK.md`. Per-case status for all 30 §7 cases is now marked **in
FEEDBACK.md §7** — 24 implemented, 5 partial, 1 deferred, each with a reason. Nothing
was silently dropped.

**Stages 3–4 (telegraph + impact) — new files**
`Assets/_Game/Scripts/Visuals/`: `AbilityTelegraph.cs` (hold-to-aim ground preview +
`TelegraphShapes`, the geometry builder now shared with the cast flash),
`AbilityZoneVisuals.cs` (zone edge ring at exactly `AbilityZone.TriggerRadius`, drains on
expiry), `TargetHighlight.cs` (the §2.2 valid / immune / not-in-shape threat overlay),
`HitFeedback.cs` (victim flash, impact vector, victim shake tier, screen-edge direction
arc, caster hit-confirm, execute burst + hit-stop), `FloatingCombatText.cs` (pooled
world-space popups), `ChickenStatusBadges.cs` (the §5.1 badge stack), `FeedbackTuning.cs`
(the single source of truth for every timing/magnitude/colour in the system).
**Modified**: `AbilityRangeIndicator`, `ChickenStateOverlays`, `ChickenVFX`,
`ChickenVisuals`, `ControlStateVFX`, `ChickenCargo`, `ChickenCombat`.

**Stage 5 (HUD) — this session.** All of it landed in the **existing** `TouchControlsHud`
UIDocument, deliberately: §5.2's whole point is showing a status *where it bites*, and the
ability buttons and move stick both live there. Consequence — **zero new scene wiring**.

- `Assets/UI/TouchControls.uxml` / `Assets/UI/Styles/TouchControls.uss` — status strip,
  refusal states, joystick consequence marking. 34 new named elements, all
  `picking-mode="Ignore"` so nothing steals touches.
- `Assets/_Game/Scripts/UI/HudFeedbackStyle.cs` (**new**) — the pure gameplay→USS mapping
  layer, no Unity types, fully EditMode-testable.
- `Assets/_Game/Scripts/Editor/Tests/HudFeedbackStyleTests.cs` (**new**) — 23 tests.
- `Assets/_Game/Scripts/Input/TouchControlsController.cs` — drives it all.
- `ChickenStatusBadges.cs` — 3 lines: its glyph consts now **alias**
  `HudFeedbackStyle`'s at compile time, so the world badges and the HUD strip cannot
  drift into two vocabularies for one state.

**No tenth hex layer.** ART §6.6's **layer 9** generalises from "cooldown seconds" to
"state indicator". `AbilityRefusalRules.Evaluate`'s precedence makes the five refusals
mutually exclusive, so the hex centre never arbitrates between two marks. Separation is
carried on three orthogonal channels — hue, shape, and clip direction — full table in
**ART.md §6.13**.

**Docs written this session** (Maestro asked that every element be *specified*, not just
implemented): **ART.md §6.11** (telegraph shapes, the `TargetHighlight` colour triple,
hit/whiff, shake tiers), **§6.12** (drain rings, badge stack, canonical colours, the glyph
font situation), **§6.13** (hex refusal states extending the 9-layer model);
**GDD.md §10.1–§10.3** (hold-to-aim, the ~120 ms tap window, drag-off cancel, what each
control state prevents, why a button refuses); **FEEDBACK.md §7** (all 30 cases marked)
and **§5.4** (the slow-countdown deferral and its reasoning).

**Verification**: EditMode **223 → 246** (23 new, 0 failed, 0 regressions). Re-run
independently by `code-architect` after the HUD landed — **246/246, 2.88 s** — not
trusted from the implementing agent's self-report. `console-get-logs` shows no C# errors.

**Two font findings worth acting on**
- ⃠ (U+20E0) and ✕ (U+2715) are absent from **both** `LilitaOne-Regular.ttf` and
  `NotoEmoji-Regular.ttf`, and TMP's global fallback list is empty — they would have drawn
  tofu on *every* platform. Both are shipped as USS-drawn shapes; reversible in one line
  via `HudFeedbackStyle.UseDrawnRefusalMarks`.
- ⚡ ⛓ 🐌 are absent from LilitaOne but present in NotoEmoji — they carry the
  `cw-glyph-font` class.
- ⚠️ **Pre-existing, untouched:** the slot-3 Combo **★ (U+2605)** is in neither font and is
  currently surviving on OS fallback. Verify on the Pixel 9.

**⚠️ Outstanding for Maestro — `Chicken.prefab` wiring.** Verified directly against
`Assets/_Game/Prefabs/Chicken.prefab` by GUID: `ChickenNameplate`, `ChickenWorldBars`,
`ControlStateVFX`, `ChickenStateOverlays`, `ChickenVFX` and `AbilityRangeIndicator` are
present, but **four Stage 3/4/5a components are not and must be added by hand**:

| Component | Type | Note |
|---|---|---|
| `ChickenStatusBadges` | MonoBehaviour | The §5.1 badge stack. Until it's on, the HUD strip has no world-space counterpart to match. |
| `TargetHighlight` | MonoBehaviour | On **every** chicken — it's how a caster sees who they'll hit. |
| `AbilityTelegraph` | MonoBehaviour | Self-gates to the local player; safe on every chicken. |
| `HitFeedback` | **NetworkBehaviour** | ⚠️ Adding this changes the prefab's `NetworkBehaviour` list — save the prefab so Fusion re-bakes the `NetworkObject`, and re-run a connected test afterwards. |

None need Inspector fields set (`HitFeedback`'s only knob, `_enableHitStop`, defaults
true). `FloatingCombatText` deliberately needs **no** wiring — it lazily creates its single
pool object on first use.

**Also outstanding: the audio pass.** Four §7 cases (9, 10, 16, 29) ship their visual half
and are blocked only on clips — `AudioRegistrySO` has no hit-confirm, whiff-swish,
execute-stinger or denied-click field. That's one `audio-designer` task. Case 16 also wants
a kill-feed line (undesigned HUD surface). Case 20's vignette is the only unstarted visual.

---

## 🔧 Common ability slot made OPTIONAL (2026-07-27) — gameplay-logic side done, not committed

**User design directive, final and reaffirmed — overrides GDD §7.1-7.2's old "1 mandatory
Common + 2 Character" rule**: *"common abilities are there so that chickens can equip them
if players want, but should not be forced to do so (at least for now)."* This directly
supersedes the "confirmed still correct" note in the bot-loadout bugfix entry above (written
earlier the same day, before the directive) — that note described the OLD mandatory rule.

Split across two parallel agents: `senior-dev` (this entry) owns gameplay-logic; a companion
task owns the UI picker (`Assets/UI/CharacterSelect.uxml` + `MenuUiController.cs`) —
**not yet done as of this commit**, so `MenuUiController.cs` on disk still enforces the old
"Ability0 = Common, Ability1/2 = Character" picker contract. `ResolveLegalLoadout` was
written to the *new* contract (any mix, positional) ahead of that UI landing, since it's the
single sanitising chokepoint both bots and players go through — it accepts whatever the
picker sends today too, just without forcing a Common into slot0 anymore.

**`MatchBootstrapper.ResolveLegalLoadout`** (`Assets/_Game/Scripts/Gameplay/MatchBootstrapper.cs`,
~line 330): no longer buckets candidates by `SlotKind` and force-fills a Common. New
behavior — accepts up to **N** distinct, class-legal picks from `a0/a1/a2` in the order
given (N = 2 normally, N = 3 when the resolved passive is `ComboPassiveSO`, mirroring
`AbilityController.EquippedSlotCount`); a pick is legal if it's `SlotKind.Common` (open to
everyone) or `SlotKind.Character` and `AbilityRegistrySO.IsAllowedFor(ability, cls)`.
Illegal/duplicate/off-class picks are dropped, not kept. Only if sanitising leaves fewer
than N legal picks does it backfill from the combined legal pool
(`CommonAbilities ∪ GetCharacterAbilitiesForClass(cls)`) — no longer specifically reaching
for a Common. If backfill still can't reach N (registry too sparse for that class), it
`_log.Warn`s instead of silently returning fewer slots. Output `slot0/1/2` are now purely
positional (first/second/third of the resolved set) — no longer "slot0 is reserved for
Common." `AbilityRegistrySO.ComposeDefaultLoadout` is untouched (still a reasonable "sane
default" fallback for `TryPickBotLoadout` when no preset is eligible) and is no longer
called from `ResolveLegalLoadout`.

**Bots**: `TryPickBotLoadout` / `PresetIsClassLegal` untouched — they never enforced a
mandatory Common, only per-slot class legality. The six scene-authored presets on
`Game.unity` (Bruiser/Skirmisher/Tank/Trickster/Thief/Trapper, re-authored last session)
each already carry a genuine Common in `Slot0` plus legal Character abilities, so they pass
straight through unchanged — no bot behavior regression.

**Test**: `DataIntegrityTests.BotLoadoutPresets_Slot0_IsAlwaysAGenuineCommonAbility` (which
asserted the now-dead "Slot0 must be Common" rule) replaced with
`BotLoadoutPresets_EveryAssignedSlot_IsAGenuineClassLegalAbility` — parses all three slots
per scene preset (extended `ParseBotLoadoutSlotGuids`, was Slot0-only) and asserts every
assigned slot resolves to a real, class-legal, distinct `AbilityBaseSO` asset. No longer
pins any slot to a specific `SlotKind`.

**`docs/GDD.md` §7.1** updated: "N freely-chosen active abilities (N=2, N=3 under Assassin
Combo), Common optional" — explicitly flagged as "the current stance, at least for now,"
per the user's own phrasing, so a future reader knows it's revisitable, not permanent design
law. §7.2's pool table is unaffected (categories/abilities didn't change).

**Verified:** EditMode **141/141** (includes the rewritten test).
**Not committed** — changes left in the working tree per instruction.
**Outstanding for Maestro / the companion UI task**: once `MenuUiController`'s picker moves
to the free-pick model described above, no additional prefab-wiring is needed —
`ResolveLegalLoadout` already accepts that shape. Worth a live Editor playtest once both
sides land, to confirm a 0-Common loadout equips and fires correctly end-to-end.

---

## 🐛 Two Editor-scene bugs fixed (2026-07-27) — not committed, awaiting review

Found while playtesting `Game.unity` in the Editor. Both root-caused and fixed by
`senior-dev`, reviewed by `code-architect` (diff review + independent Unity MCP
verification — test run + live scene read, not just the agent's self-report).
**Changes are unstaged/staged only — not committed, per the session's instruction.**

**1. Pinwheel/interior walls had no visible mesh in Game view.** `MapGenerator.CreateWall()`
(`Assets/_Game/Scripts/Gameplay/MapGenerator.cs`) has always disabled the `MeshRenderer`
on every wall it builds when `_wallsVisible` is false (default, and what's serialized on
`Game.unity`'s `MapGenerator` — a Phase 7b choice, presumably deliberate for the boundary
walls' "collider-only open horizon" look). Commit `6b27390` (pinwheel walls) then built the
new interior terrain wedges through that **same** `CreateWall()` helper, so every Low /
Standard / Tall obstacle silently inherited the boundary's invisibility too — the per-class
tinted material assignment right after `CreateWall()` returns was already moot, since the
renderer was off before it could apply. Scene-view gizmos showed the colliders; Game view
showed nothing. Not a regression from this session's uncommitted edits (`_wallsVisible` was
untouched by them) — a latent bug since 6b27390.

Fix: `CreateWall()` gained a `forceVisible` parameter that skips the `_wallsVisible` gate
entirely; `BuildInteriorObstacles()` now passes `forceVisible: true`, boundary walls still
pass `false` (unchanged behavior). The old rejection-sampling `PlaceObstacleClass()` method
was confirmed dead (no call sites) and left in place with a `<remarks>` flag rather than
deleted — removing it cleanly would also mean retiring four still-serialized inspector
fields, out of scope for this fix.

**2. Every bot spawned with the identical "Common" ability, regardless of preset.** This
read like a design restriction ("chickens forced into a common ability") but the GDD v0.4
(§7.1–7.2) explicitly mandates 1 mandatory Common ability (freely chosen from 3: Peck / Egg
Shell / Speed Burst) + 2 Character abilities per chicken — confirmed still correct and
untouched for **human** players (`MenuUiController`'s pick-row UI, `SessionSelectionService`,
`AbilityRegistrySO` — all left alone). The actual bug was stale **bot preset** data:
`MatchBootstrapper._botLoadouts` (six presets authored on `Game.unity`'s `MatchBootstrapper`
back on 2026-05-21) was never reconciled after commit `921308d` reassigned `SlotKind` across
the ability roster. Every preset's `Slot0` — positionally meant to hold the Common pick —
actually referenced a **Character**-kind ability (FlyingPeck / SpineCoat / SneakySteal /
FeatherTrap). `ResolveLegalLoadout` buckets by each ability's real `SlotKind`, not by array
position, so it never found a genuine Common ability in any preset and backfilled every
single bot with `AbilityRegistrySO.ComposeDefaultLoadout`'s same default (EggShell, first
Common entry in registry order) — every bot in a solo match looked identical on that slot.

Fix: re-authored all six presets so `Slot0` is a real Common ability (rotated across
EggShell / Peck / Speed Burst) and `Slot1`/`Slot2` are real Character abilities legal for
the preset's class (also tightened each preset's `AllowedClasses` — bot-AI flavor only, per
the existing doc comment — to match its abilities' actual class gating, since several were
previously inconsistent and would have silently self-excluded from `eligible` at roll time).
Verified live via Unity MCP by opening `Game.unity` and reading `MatchBootstrapper`'s
deserialized `_botLoadouts` directly — every preset resolves to the intended ability types.
Added `DataIntegrityTests.BotLoadoutPresets_Slot0_IsAlwaysAGenuineCommonAbility` (parses
`Game.unity` as text, same convention as `EconomyAndPilesTests.SceneVector2/SceneFloat`) so
the next ability-roster reshuffle fails the suite instead of silently flattening bot variety
again.

**Verified:** EditMode **141/141** (re-run independently, not just trusted from the agent).
**Not verified:** live play-mode look at the interior terrain rendering, or a bot-variety
check in an actual solo match — both are quick Editor checks worth doing before this is
committed.

---

## 🎨 Main-menu redesign (2026-07-24) — SHIPPED (Editor-verified)

Maestro: *"This menu is still horrible, even for a prototype."* Correct. The old
screen was **a text screen for a game about chickens** — title, subtitle and three
identical pills in a ~250px band, with ~430px of dead black above and ~350px below,
while every art atom the project ships went unused.

**What changed**

1. **Cast band.** The four chickens now appear on the menu, using the same Stage-0
   sprites the character select uses (no new art). It says "4-player, pick a
   chicken" faster than the subtitle does and fills the void.
2. **One primary action.** SOLO is a wide gold button on its own row (618×149);
   HOST/JOIN drop to a secondary pair (308×116). Previously all three were the same
   pill and the eye had no entry point — SOLO is the path a playtester takes almost
   every time.
3. **Lit backdrop.** A `RadialGlow` pool behind the title/cast. It must **overflow
   the canvas on every side** — the first attempt at 1500×1100 put the atom's own
   elliptical edge on-screen and read as a brown smudge. Final: 2400×1500 at alpha
   0.15, centred high so the light pools behind the title and falls off to dark at
   the bottom, which makes the gold buttons pop.
4. **Subtitle lightened** to `#e2c898`. The `.cw-body` tan was chosen against flat
   `#0e0804`; the glow lifts the backdrop enough to erode its contrast.
5. **Build stamp** bottom-left (`v{Application.version}`). A tester reporting a bug
   from a device otherwise cannot say which build produced it.

**Verified live:** all three buttons clear the 48 dp touch floor · cast band renders
4 items · bottom-most content at y=1013 of 1080 (no overflow) · every button still
routes to character select · EditMode **116/116**.

> **Note on the stale screenshot.** The report came with a screenshot showing the
> buttons stacked vertically. That was a pre-domain-reload capture — measured live,
> `.cw-mode-row` was already resolving to `flex-direction: Row`. The redesign stands
> on its own merits; there was no landscape/portrait bug.

### ⚠ ComfyUI: root-caused, worked around — 2D art generation is available again

**Update (same day):** the blocker is understood and there is a **zero-modification
workaround** — launch ComfyUI with **`--disable-all-custom-nodes`** for 2D work. Verified:
SDXL *and* Flux both generate. The menu backdrop now shipping
(`Assets/_Game/Art/UI/Backgrounds/MenuBackground.png`, Flux) was produced that way.
Full write-up: `docs/diagnostics/2026-07-24-comfyui-sdpa-patch.md`.

Also corrected there: SDXL is **not** unaffected. I initially guessed it might survive
because its CLIP encoders could run fp16 — tested, and it fails identically. Every
ComfyUI text encoder funnels through the same hardcoded `dtype=torch.float32`, so the
breakage is model-agnostic.

The original symptom write-up follows.

Maestro offered ComfyUI for temporary art, and a generated farmyard backdrop was the
intended finish. **It cannot currently generate anything.** Every Flux job dies in
`CLIPTextEncode`:

```
AssertionError: Input tensors must be in dtype of torch.float16 or torch.bfloat16
  sageattention/core.py:725 in sageattn_qk_int8_pv_fp8_cuda
```

**Root cause — full write-up in `docs/diagnostics/2026-07-24-comfyui-sdpa-patch.md`.**
`ComfyUI-3D-Pack`'s TRELLIS backend replaces torch's SDPA with `sageattn`
**as a side effect of a capability probe**
(`Stable3DGen/trellis/backend_config.py:51`, inside `_try_import_sageattention()`),
which `get_available_backends()` calls unconditionally at import time. Every model in
the process then uses sage — including Flux's T5 encoder, which ComfyUI runs at a
hardcoded `dtype=torch.float32` (`comfy/sd1_clip.py:279`). Sage's fp8 kernel asserts
fp16/bf16, so text encoding cannot run.

Three fixes attempted, all failed: `--use-pytorch-cross-attention` (ComfyUI honoured
it — the log says "Using pytorch attention" — but the flag only picks which *wrapper*
is called, and that wrapper calls the patched torch function), `--fp16-text-enc`
(governs weight dtype, not the hardcoded compute dtype), and `ATTN_BACKEND` (ruled out
by reading: the probe runs regardless of selected backend). This is **not**
prompt-specific and **not** specific to backgrounds — it breaks `image`, `brainstorm`,
`model` and `polish` for every prompt.

> **Correction to my first pass:** I initially blamed
> `comfy/ldm/modules/attention.py:25`. That is wrong — that line only imports
> `sageattn` into a module namespace, and ComfyUI core never patches torch. Verified
> empirically: importing `comfy.ldm.modules.attention` leaves `F.scaled_dot_product_attention`
> as the builtin. I had also concluded "no custom nodes" from an empty
> `ComfyUI\custom_nodes` — the ~50 real ones live in `my_config\custom_nodes`.

**Not fixed here, deliberately:** the one-line fix is in a third-party custom node
inside an install whose launcher is labelled "golden stable environment". That is
Maestro's call, not a side-effect of a menu task. **The launcher `.bat`,
`config.json` and all custom-node code were not edited, and ComfyUI was left stopped,
exactly as found.**

Consequence: the menu backdrop is the CSS glow described above rather than painted
art. It is a real improvement over flat black, but a generated farmyard plate would
be better and is the obvious next step once ComfyUI runs.

---

## 🔎 Review of the ability-Description change (2026-07-24) — SHIPPED (Editor-verified)

Reviewed the other session's `AbilityBaseSO.Description` work and reworked where the
text renders.

### What that session got right

The field itself is the correct fix. `MenuUiController` previously held a hard-coded
`PassiveDescriptions` dictionary **keyed by `DisplayName`**, so renaming an asset
silently emptied the preview; and the pick cards showed name + category + cooldown,
which tells you how an ability is *filed*, never what it *does*. Description is now
authored on the SO, all 22 assets are filled in, and a test fails the build on blank.
The preview binding correctly avoids `ShortLabel` (the ≤4-char HUD abbreviation —
it used to explain Bracer as "BRCR").

### The regression it introduced: the card icons silently vanished

Rendering the description **on each of six cards** at 24px broke two things.

1. **24px = 10.2 sp**, under the contract's floor, justified in a test comment that
   measured the squeeze correctly but concluded "shrink the text" rather than
   "the text is in the wrong place".
2. **Every pick card lost its ability icon.** A card is a flex column; `height` is
   only a hint, so when the children overflowed, flexbox shrank what it could. The
   sprite has no text to floor it, so it collapsed to **h=0**. Measured, not
   inferred — the per-child dump read `cw-ability-card__sprite h=0.0` on all six
   cards, and the icons are visibly gone comparing screenshots.

The tell was that card height was *identical* (291px) at 24px, at 30px, and with the
copy hand-shortened: the description was never driving the layout, it was eating the
icon's space.

### The fix — one shared detail strip (Maestro's call)

Descriptions are **off the cards**. A new `#AbilityDetail` strip sits above READY and
shows the last-tapped ability's name + description at the full **34px**:

- Six cards do not each need a copy — only the one being considered does.
- Costs ~110px, replaces ~275px of per-card description boxes: **net room gained**.
- Cards get the 96px icon back, plus `flex-shrink: 0` so the next thing added to a
  card overflows loudly instead of silently eating the artwork again.
- Category + cooldown moved into one **footer row** (`.cw-card-footer`) instead of
  two stacked full-width rows, saving ~43px while keeping both as text.

**Reveal is a plain tap, not a long-press.** Long-press has no affordance on a touch
screen; a player who never discovers it is back to "equip it and find out in a
match". Tap already equips, so one gesture does both, and the strip shows a prompt
until something is tapped rather than rendering as an empty box.

The 80-char test cap was rewritten: its rationale (wrapping on the card) no longer
exists, and the strip is `min-height` + `flex-shrink: 0`, so it *grows* rather than
clips. Cap relaxed to 110 and re-labelled as an editorial limit, not a layout one.

### Verified live (play mode, measured — not eyeballed)

| Check | Result |
|---|---|
| Card icons restored | **94.7 px** on every card (were **0.0**) |
| Detail strip type | name + text both **34 px**, 2.2 lines for the 75-char worst case |
| READY touch target | **116 px** = the 48 dp floor, 19 px of slack below it |
| Every pick card | ≥116 px in both axes |
| Tap → equip + reveal | one gesture does both; slot badge and `n/m` counters follow |
| Class switch clears focus | Fatty TURTLE MODE → switch to Speedy → strip returns to the prompt, `_focusedAbility` null |
| Assassin COMBO | CLASS row asks 2/2, slots 2 and 3 assigned, READY gated on the Common pick |
| EditMode suite | **116/116** |

### Open

1. `PreviewDesc` (the passive description in the preview column) is still **30px**.
   By the contract it is load-bearing text and belongs at 34, but the preview column
   is the densest on the screen (art + name + quote + passive fork + stats) and
   raising it risks pushing the stats grid — the same failure mode as the icon
   collapse. Measure the preview column before changing it.
2. Nothing here has been seen on the **Pixel 9**; every number above is Editor.

---

## 📱 Android UI pass 2 — the remaining surfaces (2026-07-23) — SHIPPED (Editor-verified)

Second sweep, covering everything the first pass rescaled but never *saw*: the
in-game HUD, the four in-match overlays, the touch controls and the two
non-UI-Toolkit surfaces. Method: dump `resolvedStyle.fontSize` for every live
`Label` in play mode and compare against the contract, rather than reading USS.
**Still Editor-only — nothing checked on the Pixel 9.**

### The touch controls were the worst offender, and I had said they were fine

`TouchControls.uss` was excluded from pass 1 on the grounds that it was
"already correctly sized for a phone". That was true of its **hit targets**
(150 px hex = 64 dp, joystick base 280 px = 119 dp) and false of its **type**:

| Element | Was | Now |
|---|---|---|
| `.cw-hex-label` (ability short name) | **15 px = 6.4 sp** | 28 px |
| `.cw-hex-badge-text` (slot 1/2/3) | **20 px = 8.5 sp** | 34 px (badge 38→54 px) |

Those were the two smallest strings in the game. The icon's `margin-bottom`
grew 14→26 px so the bigger label still clears it inside the 150 px hex.
The header of `CluckWarsTheme.uss` has been corrected and now lists every
surface the contract governs.

### The overlay floor was set on the wrong rationale

Pass 1 floored `MatchOverlays.uss` at 26 px calling it "glanceable HUD". It
isn't — match-end standings, lobby settings and the session-end reason are
**full-screen modals the player stops and reads**, i.e. body copy. Floor
corrected to **34 px (14 sp)**, with only true eyebrow labels and transient
countdowns left at 30 px. 26 rules raised.

`.cw-me-rowmid` also had to go 133→200 px: "ASSASSIN" in Nunito-Bold at 34 px
is ~152 px and the rule is `nowrap`, so it truncated silently.

`MatchTopBar.uss` (genuinely glanceable, so a lower bar is defensible) went
ordinal 26→30, player name 30→34, target badge 28→32, row 58→64, strip
300→330 px.

### Two surfaces that no scaler reaches

- **`MatchHud.cs`** — UGUI, but its CanvasScaler is the *same*
  ScaleWithScreenSize 1920×1080 @0.5, so the contract applies unchanged. The
  final-minute event banner was 24 px type (10 sp) in a 600×80 panel (34 dp):
  now 44 px in 1150×150.
- **`DebugHud.cs`** — IMGUI, which has **no scaler at all** and draws in raw
  screen pixels with a ~12 px font. On a 422 ppi phone that is ~4.5 dp, which
  matters because `docs/TESTING.md` makes F1 the on-device diagnostic path. Now
  scales `GUI.matrix` by `Screen.dpi / 96`, clamped to 3× (uncapped a Pixel 9
  takes 4.4× and the panel eats two thirds of the screen). Rects keep their
  authored desktop coordinates; the right-anchored Balance panel is placed in
  the scaled space.

### Real bug: the top bar competed with its own results screen

`SetTopBarDimmed` was only ever called from `RefreshIntro`, so during **MATCH
END** the live leaderboard stayed at full brightness on top of the dimmed arena,
showing the same four scores as the FINAL STANDINGS panel two inches away.
`RefreshIntro` also cleared the dim every frame, so a fix local to
`RefreshMatchEnd` would have been overwritten. The dim is now decided **once per
`Update`** across intro + match-end + lobby, and `RefreshIntro` only owns
visibility. Verified live.

### Correction to my own finding

I first reported "Next match in Ns… is clipped by the panel border" from a
screenshot. Measured, it is **33 px inside** the panel — the read was an eyeball
error on a 456 px-tall capture. `.cw-me-rows` still moved `flex-grow` 1→0 so the
line follows the last row instead of being pinned to the column bottom, but that
is robustness against row-count changes, **not** a bug fix.

### Known, not fixed (needs a design call)

The `MatchHud` UGUI canvas draws **above** the UI Toolkit overlays, so a
final-minute event banner can appear on top of the match-end panel. The window
is narrow — the banner lasts 3 s and fires at the 60 s mark — so it only
collides if someone hits the food target within 3 s of the event. Left alone
rather than guessing at the intended precedence.

**Verified:** compile clean · EditMode **116/116** · live play-mode capture of
the in-game HUD, intro countdown, touch controls and the match-end modal.

---

## 📱 Android UI pass — loadout IA + mobile sizing (2026-07-23) — SHIPPED (Editor-verified)

On `develop`. **Not pushed. Verified live in Editor play mode; NOT yet seen on the
Pixel 9** — that is the one check left, and the whole point of the change.

Two problems, one commit. Maestro's report: *"now that chickens have less abilities to
choose from, the current UI has no sense. Also, buttons and text are too small for
android, which is the main target."* Both are real and both are measured below.

### 1. The ability picker was built for a pool that no longer exists

ADR 0003 cut what a chicken can actually see to **3 Common + 3 Character**. Measured
from the assets:

| Slot | Pool | Split across categories |
|---|---|---|
| Common (any class) | Peck · Egg Shell · Speed Burst | Damage / Defense / Utility — **1 card per header** |
| Warrior | Cluck Shock · Flying Peck · Spine Coat | 2 Damage + 1 Defense |
| Speedy | Feather Aura · Feather Trap · Invisibility | 2 Control + 1 Utility |
| Fatty | Roll & Push · Root Egg · Turtle Mode | 2 Control + 1 Defense |
| Assassin | Doppelganger · Sneaky Steal · Invisibility | 3 Utility |

The old UI was a `ScrollView` of **23 %-wide** cards (4 per row) grouped under category
headers — correct when all 14 abilities were listed at once. With three items it drew up
to **three headers holding one card each**, ~70 % of every row empty, in a scroll view
that never scrolled, behind a **two-step interaction** (tap a slot hex, then tap a card)
to choose between three things.

**Replaced with two flat rows, always fully visible, selection direct:**

```
① COMMON  any chicken can take these        0/1    -> Ability0
② CLASS   ASSASSIN only · COMBO lets…       0/2    -> Ability1 (+ Ability2)
```

- **COMBO now widens the CLASS row to "pick 2 of 3"** instead of unlocking a third slot
  fed from the same three options. The dimmed padlock hex is gone.
- Category survives as a **colored tag on each card** — where 4 labels over 3 items
  belongs. Numbered badges (1/2/3) still map to the in-match touch hexes.
- `Ability0/1/2` and every `ISessionSelectionService` write are **unchanged**, so the
  spawner, `MatchBootstrapper.ResolveLegalLoadout` and the touch HUD are untouched.
- Slot packing is enforced: `Ability2` is never filled while `Ability1` is empty, and
  dropping COMBO clears `Ability2`. Verified by driving all 8 transitions live.

### 2. Everything was ~⅓ of the Android minimum — the numbers

`Assets/Resources/PanelSettings` is `ScaleWithScreenSize`, ref **1920×1080**,
MatchWidthOrHeight **0.5**, so `scale = sqrt((W/1920)·(H/1080))`. Because phone ppi
rises with resolution, `scale·160/ppi` lands in a tight band on every handset:

| Device | Res (landscape) | ppi | scale | dp per px |
|---|---|---|---|---|
| Pixel 9 | 2424×1080 | 422 | 1.124 | 0.426 |
| 1344p flagship | 2992×1344 | 486 | 1.392 | 0.458 |
| budget 720p | 1600×720 | 270 | 0.745 | 0.441 |

**⇒ 1 dp ≈ 2.35 USS px on this canvas.** Derived floors, now honoured everywhere:
touch target 48 dp = **116 px** · body/button 16 sp = **38 px** · readable 14 sp =
**34 px** (hard floor) · caption 12 sp = **30 px**.

The old sheet used **9–20 px type and ~40–70 px controls**, i.e. **4–9 sp text and
17–30 dp targets**. Rescaled: `CluckWarsTheme.uss` (rewritten), `MatchTopBar.uss`
(~1.9×, strip 180→300 px), `MatchOverlays.uss` (1.9×, borders 1.7×, font floor 26 px),
plus the three menu UXMLs.

> **⚠ Do NOT "fix" the desktop by shrinking type.** The menu now renders chunky on a
> 1920×1080 monitor. That is deliberate — the phone is the target. And do **not** shrink
> the PanelSettings reference resolution as a shortcut: `TouchControls.uss` shares the
> panel and is *already correctly sized for a phone* (150 px hex = 64 dp), so a global
> change fixes the menu and breaks the HUD. The contract is written at the top of
> `CluckWarsTheme.uss`; re-derive the table before touching it.

### Four defects the bigger UI exposed (all fixed)

1. **Every class opened on its *alternative* passive.** `SelectClass` used
   `GetPassivesForClass(cls)[0]` — registry authoring order — so Warrior defaulted to
   **Bracer** and Speedy to **Second Wind**. Now uses `GetDefaultPassiveForClass`
   (signature-first), and the two fork buttons are ordered signature-first.
   *The registry already had the right API since 2026-07-22; the menu just never called it.*
2. **The passive preview showed `ShortLabel`** — the ≤4-char HUD abbreviation — so
   picking Bracer explained itself as **"BRCR"**. `AbilityBaseSO` has **no description
   field**, so a `PassiveDescriptions` lookup now lives in `MenuUiController` next to the
   existing per-class metadata. **The cleaner fix is a serialized `Description` on the
   SO; delete the dictionary when that lands.**
3. **Class name unreadable.** Raw class tint as text on `#0e0804` — Warrior `#C04030`
   measures **2.5:1**, under the 3:1 large-text floor. Now lightened 35 % for type only
   (→ 7.0:1); disc border and glow keep the pure tint.
4. **Text on authored accent fills could be invisible.** Egg Shell's `AccentColor` is
   `(0.92, 0.94, 1.00)` — near-white — so its cream slot badge vanished. New
   `MenuUiController.InkOn(Color)` picks cream or dark ink by real WCAG luminance ratio.
   **Anything that fills an element with an authored accent and writes text on it must
   go through `InkOn`** — accents span the whole luminance range.

Also: unfilled stat pips were `rgba(20,12,6,.7)` (invisible on the panel), so a rating
had no denominator — now `rgba(254,245,224,.2)`.

### Dropped deliberately

The `SkinSlots` strip (DEFAULT + two 🔒) — non-functional decoration costing ~140 px of
the preview column the legible passive/stat block needs. Re-add when skins are real.

### Verification

Compile clean · **EditMode 115/115** · live Editor play-mode walkthrough of Main Menu →
Character Select for Warrior and Assassin, including the full COMBO pick-2-of-3
transition table. Contrast was checked by calculation, not by eye — the theme's body/
secondary/gold-on-dark pairs were already 5.7–12.9:1 and were left alone.

**Still unverified:** anything on the actual Pixel 9. Aspect in the Editor was 1.78,
not the phone's 2.24, and no finger has touched a real target yet.

---

## 🏝 Island-sized food piles + surface-relative collection (2026-07-23) — SHIPPED (untested)

On `develop`. **Not pushed, not playtested.** Maestro's playtest ask: the centre pile
should read as a big island. Three things broke the moment piles got big, and all three
are fixed here.

**New pile dimensions** (world units; a chicken is 1.0 wide, so these are chicken-widths):

| Pile | Full footprint (X × Z) | At smallest non-empty step (×0.45) | Height |
|---|---|---|---|
| Centre island | **7.0 × 4.0** | 3.15 × 1.80 | 1.4 |
| Contested (×4) | **3.0 × 3.0** | 1.35 × 1.35 | 1.4 |
| Personal (×4) | **2.2 × 2.2** | 0.99 × 0.99 | 1.4 |

The centre went from a 0.975-radius blocker (≈2 chickens across) to 7 × 4 — 3.5× wider.

**1. Collection is now surface-relative — the whole class of bug is gone.**
`FoodPile.CollectRadius` (a world-space *centre* distance) is **deleted**. It is replaced
by `_collectReach` (default **1.0**), measured from the pile's **surface**:
`IsWithinCollectRange(pos)` ⇔ `DistanceToSurface(pos) ≤ _collectReach`. A chicken pressed
against any pile is exactly `0.5` (capsule) `+ 0.08` (controller skin) `= 0.58` from the
surface, **whatever the pile's size**, so the margin is a constant `1.0 − 0.58 = 0.42`
at 7×4, at 2.2×2.2, and at a hypothetical 40×25. The old fragile coupling —
"`_blockerRadius` must stay under `CollectRadius` minus the chicken capsule", which went
negative twice and caused the 2026-06-01 "collection silently stopped working"
game-breaker — **no longer exists**. Under the old rule a chicken touching a 3.5-radius
island would have sat 4.08 from the centre vs a 1.6 radius: every match would have ended
0-0-0-0.

**2. Bots steer to the rim, not the centre.** `BotController` targeted
`pile.transform.position`, which is *inside* a solid island. It now uses
`FoodPile.SurfaceApproachPoint(from, standoff)` with `_pileStandoff` 0.7 (above the 0.5
NavMesh agent radius so the point is on walkable ground, below `_collectReach` so standing
there collects). Degenerate case — bot inside or exactly on the footprint, where there is
no outward direction to normalise — exits through the **nearest face** with a deterministic
`>=` tie-break; it can never return NaN, a zero vector, or the pile's centre. Two more
centre-distance tests were found and fixed the same way: pile **ranking** in
`FindNearestPile` (by centre distance, a bot on the island's rim rated a pile 3 m away as
closer) and the **rival-contests-this-pile** ability trigger (threshold 3.75 vs an island
half-diagonal of 4.03 — it could never fire). Bot **arrival** at a pile is no longer a
radius around the standoff point (which would let it stop up to `_arrivalRadius` = 1.5
short and stand there collecting nothing) — it is now literally `IsWithinCollectRange`.

**3. The blocker is a box, and root scale is non-uniform.** A 7×4 rectangle was impossible
before: uniform `localScale` scaled Y too (3.5× → a 4-unit tower), and Unity snaps a
non-uniformly scaled `CapsuleCollider` to its larger lateral axis. `CreateBlocker()` now
builds a **unit `BoxCollider` + `NavMeshObstacleShape.Box`** (size 1, centre `(0, 0.5, 0)`
so it sits on the ground) and `ApplyFootprint()` sets
`localScale = (fullX × step, _blockerHeight, fullZ × step)`. Height is **1.4**, above the
NavMesh step height 0.75, and is **not** scaled by fill — a draining pile shrinks in XZ
but stays terrain. The step early-out (NavMesh re-carve thrash) and the `step > 0` blocking
rule are unchanged.

**Also changed**

- `[Networked] Vector2 FootprintSize`, stamped by `MapGenerator` via `onBeforeSpawned`
  (valid from tick zero, same pattern as `IsPermanent`). Falls back to the prefab's
  serialized `_footprintSize` (2.2 × 2.2) when zero, so any spawn path that doesn't stamp
  it still works.
- `[Networked] float VisualScale` and `MapGenerator._centerPileVisualScale` are **deleted**
  — `FootprintSize` fully subsumes them.
- `MapGenerator`'s interior-terrain rejection sampler treated every objective as a *point*.
  With a 7×4 island that would have allowed a crate 2.2 m from the origin — i.e. buried
  inside the island. Objectives now carry their own footprint radius and the clearance is
  measured surface-to-surface at both ends. **Watch for the "placed only N/17 obstacles"
  warning in the log** — the keep-out area grew a lot, and the honest fix if it fires is
  lowering the obstacle counts, not shrinking the islands.

**Lane check (verified, don't re-derive):** bases at (±12, ±12) on a 30×30 plane, contested
piles at r 9.6, personal at r 11.03. Narrowest lane between the centre island and a
contested pile is **4.6 units** — over four chicken-widths, comfortably passable.

**⚠ Maestro prefab wiring:** none required. `FoodPile.prefab` and `Game.unity` were
re-serialized in place with the new field names (`_collectReach: 1`,
`_footprintSize: {2.2, 2.2}`, `_blockerHeight: 1.4`, `_centerPileFootprint: {7, 4}`,
`_contestedPileFootprint: {3, 3}`, `_personalPileFootprint: {2.2, 2.2}`). The stale
`_collectRadius` / `_centerPileVisualScale` keys are gone.

**Open / needs playtest**

1. `FoodPileVisuals` lerps the mesh child between `_emptyScale` 0.3 and `_fullScale` 1 on
   top of the stepped root scale, and the mesh child sits at local y 0.25 — so at full the
   mound spans world y −0.35 … 1.05 while the blocker spans 0 … 1.4. The mesh sinks
   slightly and is shorter than the collider. Pre-existing, cosmetic, and deliberately not
   touched here; fix it when the placeholder mound is replaced with real art.
2. Interior-terrain density after the objective keep-out change (see the warning above).
3. Bot pacing around a 7-wide obstacle — routing distance to the centre went up materially.

---

## 🧱 ADR 0003 Slice 1b — terrain vocabulary (2026-07-22) — SHIPPED (untested)

On `develop`. **Not pushed, not playtested.** Slices 2–4 untouched. Geometry only —
no ability, slot, passive or `MoveSpeed` work.

**What changed**

- **New `TerrainObstacle` component** (`Assets/_Game/Scripts/Gameplay/TerrainObstacle.cs`)
  carrying `public enum ObstacleClass : byte { Low, Standard, Tall }`. Plain
  `MonoBehaviour`, **not** networked — interior terrain is local geometry built identically
  on every peer. Slice 2's Vault/Barge/Blink must query `TerrainObstacle.Class`;
  discrimination is by tag and **never** inferred from height.
- `MapGenerator.BuildInteriorWalls` → `BuildInteriorObstacles`. One rejection sampler now
  drives three classes: **Low 0.9** (crate, Barge-able later), **Standard 1.1** (the old
  wall segment), **Tall 2.5** (rock/silo, Blink-only). All three stay above the NavMesh step
  height 0.75 — Low is 0.9 *deliberately*; do not lower it.
- **Dead corners are now reachable.** Sampling moved from a polar annulus (`r ≤ planeSize/2
  − 2`, which excludes a square's corners) to uniform **square** sampling plus an exact
  rotated-AABB containment test against the boundary walls. Measured: obstacles now reach
  r ≈ 17.5 vs the old hard bound of 13.0, with 2–4 obstacles per map beyond r = 13.
- **Clearance is now measured to the obstacle's surface**, not its bounding circle
  (`DistanceToBox`). This was required, not cosmetic: a 6×0.5 wall has a 3 m bounding
  circle, so the old radius test refused to let any long wall within 6 m of an objective and
  the map could only fit 3–4 of the 6 requested walls. With surface distance, Standard
  places 8/8 every time.
- **One shared material per class** (3 total) replaces the old `mr.material` per-wall clone.
  At 17 obstacles that would have been 17 material instances. Verified: 4 distinct
  `sharedMaterial`s across the whole generated map (ground + 3 classes). Materials are
  created lazily and destroyed in `OnDestroy`.
- Placement is **best-effort and loud**: `_log.Warn` with a per-class placed/requested
  breakdown whenever the map can't fit the request. `BuildNavMesh` now logs the triangle
  count and warns on a 0-triangle bake.

**New tunables** (all serialized with tooltips): `_standardObstacleCount` 8 ·
`_lowObstacleCount` 6 · `_tallObstacleCount` 3 (0 cleanly disables a class) ·
`_lowObstacleFootprintRange` (1.2, 2.2) · `_lowObstacleHeight` 0.9 ·
`_lowObstacleClearanceScale` 0.8 · `_tallObstacleFootprintRange` (1.6, 2.4) ·
`_tallObstacleHeight` 2.5 · `_tallObstacleClearanceScale` 1.5 · `_obstacleSpacing` 1.5 ·
`_obstacleEdgeMargin` 1.5 · `_obstaclePlacementAttempts` 40 · per-class tint colours.
`_interiorWallCount` is **retired** (→ `_standardObstacleCount`).
`_interiorWallClearance` **3.0 → 2.2**, and its meaning changed to a surface gap.

**⚠ Placement is near the geometric limit for Tall.** The map protects 13 objectives
(centre, 4 bases/spawns, 4 personal islands, 4 contested islands) on a 30 m plane; no point
on it is more than ~4.8 m from the nearest objective. Measured ceiling:
`_tallObstacleClearanceScale` above ~1.6 makes Tall place **0/3 silently**. 1.5 places 3/3.
If Tall count is ever raised, re-measure rather than assuming.

**NavMesh** (measured, 8 runs at defaults): empty arena 8 tris · pre-Slice-1b density
(6 Standard) ~84–88 tris · Slice 1b defaults **~218–230 tris**. Roughly 2.6× the old bake
for ~3× the obstacles — small in absolute terms and well inside a sane budget; bake stays
sub-frame. Bot pathing cost scales with this, so re-measure bot pacing next playtest.

**⚠ No Maestro prefab wiring required.** `Game.unity`'s `MapGenerator` was re-serialized
in place with the new keys. `TerrainObstacle` is added at generation time, never authored.

---

## 🧪 EditMode test suite expanded 8 → 101 (2026-07-22) — 99 pass / 2 fail

`Assets/_Game/Scripts/Editor/Tests/` is now a **categorised** suite, one file per
subsystem, so a red test names the area instead of just "something broke". Full
breakdown + how to run it: `docs/TESTING.md ▸ Automated tests`.

| File | Tests |
|---|---|
| `CoreLogicTests.cs` (existing, extended) | 10 |
| `DataIntegrityTests.cs` — real SO assets in `Assets/_Game/Data/` | 14 |
| `AbilitySystemTests.cs` — registry completeness, authoring, icon coverage | 14 |
| `EconomyAndPilesTests.cs` — ADR 0003 pile maths + match economy | 22 |
| `ContractsAndEnumsTests.cs` — enum/serialisation contracts, seed parity | 12 |
| `ServicesAndInputTests.cs` — Null\* services, session selection, input merge | 16 |
| `ProjectConfigTests.cs` — build settings, layers, prefab wiring, URP, naming | 13 |

Run: `Window ▸ General ▸ Test Runner ▸ EditMode`, or MCP `tests-run` with
`{"testMode":"EditMode","testNamespace":"CluckWars.Tests"}`. Runs in ~1.5 s.

### ⚠ Two tests are RED on purpose — both are real authoring gaps

Both live in `ChickenClassRegistry.asset` and neither produces a compile error, a
console warning, or a runtime exception. Leave the tests failing until the asset is
fixed; do **not** weaken them.

1. **`ClassRegistry_EveryEntry_HasADistinctVisibleTint` — the Assassin renders black.**
   Its `TintColor` is `RGBA(0,0,0,0)` while Warrior/Speedy/Fatty carry real colours.
   `ChickenController.Spawned` pushes the entry tint straight into
   `ChickenVisuals.ApplyTint` → the renderer's `_BaseColor`, so the Assassin is a black
   silhouette on the field. Looks like an unfinished row, not a stealth design choice.
   **Fix:** author an Assassin colour (the menu already uses `#7B68EE` for it).

2. **`ClassRegistry_TintAlpha_IsReachableBy_MenuUiControllerTintOf` — the registry tint
   is dead code in the menu.** All four entries have alpha 0. `MenuUiController.TintOf`
   gates on `e.TintColor.a > 0f` before using the registry value, but `Entry.TintColor`
   is declared `[ColorUsage(showAlpha: false)]`, so the alpha slider is *hidden in the
   Inspector* and the gate can never open. The menu therefore always falls back to its
   own hard-coded `Meta` palette while the arena uses the registry values — two
   different colours for the same class, by construction.
   **Fix (pick one):** author alpha 1 on all four entries, or drop the `.a > 0f` gate
   in `MenuUiController.TintOf`. Deciding which of the two palettes is canonical is a
   design call, not a code one.

### Production code touched

One change, made solely to create a testable surface:
`FoodPile.cs` gained a `public static class FoodPileMath` holding the pure footprint /
drain arithmetic (`ClampSteps`, `FloorFraction`, `DrainFloor`, `Available`, `Drain`,
`FootprintStep`, `FootprintScale`), and `FoodPile` now delegates to it. Behaviour is
unchanged — the `NetworkBehaviour` itself is untestable in EditMode because `Amount` is
`[Networked]` and throws when read before `Spawned`. `RPC_Drain` now computes the new
amount through `FoodPileMath.Drain` and early-returns when nothing changed.

### New footgun found

`Fusion.Assert` collides with `NUnit.Framework.Assert` — same family as the documented
`Fusion.LogLevel` collision. Any test file importing `Fusion` needs
`using Assert = NUnit.Framework.Assert;` or every assertion is `CS0104`.

---

## 🧱 ADR 0003 Slice 1 — pile footprints + permanent centre (2026-07-22) — SHIPPED (untested)

Commit `856cd07` on `develop`. **Not pushed, not playtested.** Slices 2–4 (Vault /
`TerrainTraversal`, slot restructure, speed retune) are untouched.

**What changed**

- `FoodPile` root scale is now a **stepped** function of `Amount/MaxAmount`. The `Blocker`
  child holds the capsule + carving `NavMeshObstacle`, so root scale shrinks the mesh, the
  collider and the NavMesh carve together. Draining a pile permanently opens a lane.
- Stepping is quantised to **4 buckets**, applied in `Render()` only when the bucket changes
  — a carving obstacle re-carves the NavMesh on every resize, and per-frame re-carving
  thrashes bot `NavMesh.CalculatePath`.
- The **top bucket equals the previously authored size**, so the blocker never grows past
  what already shipped. The `CollectRadius` bound therefore holds by construction.
- **Centre pile is permanent** (`[Networked] bool IsPermanent`, stamped by `MapGenerator`
  via `onBeforeSpawned` — centre and outer piles share one prefab). Clamps drains at 60% of
  max, regenerates 0.5 food/s, never empties, never stops blocking. Its footprint steps over
  its usable `[floor, max]` range, so its size reads as contest intensity.
- `ChickenCargo` + `BotController` now gate on the new `FoodPile.Available` /
  `HasCollectableFood` instead of `Amount` / `IsEmpty`. Without this the centre would have
  been an **infinite food source** at its floor (cargo credits optimistically before the
  drain RPC lands), and bots would have parked on it collecting nothing forever.

**New tunables** (all serialized, no code edit needed): `_footprintSteps` 4 ·
`_minFootprintScale` 0.45 · `_permanentFloorFraction` 0.6 · `_permanentRegenPerSecond` 0.5 ·
`MapGenerator._centerPileIsPermanent` true.

**Blocker/collect margin at max** (chicken capsule 0.5 + skin 0.08, `CollectRadius` 1.6):
outer pile 0.65 → closest approach 1.23, **margin 0.37**. Centre pile 0.65 × 1.5 → 0.975 →
closest approach 1.555, **margin 0.045**. The centre's margin is thin but is *unchanged from
what already ships* — not a regression, but it wants widening (drop
`_centerPileVisualScale` to ~1.4, or raise `_collectRadius`) before the blocker is ever
allowed to grow.

> **SUPERSEDED 2026-07-23** — see the island-sized-piles entry at the top. `CollectRadius`,
> `_blockerRadius` and `_centerPileVisualScale` no longer exist; collection is measured from
> the pile surface, so this margin is a constant 0.42 at every pile size and the coupling
> this paragraph warns about is gone.

**⚠ No Maestro prefab wiring required** — the new fields are code defaults on
`FoodPile.prefab` and `MapGenerator`, and `IsPermanent` is set at spawn, not authored.
Re-serialize the prefab only if you want to override a default in the inspector.

**Open / needs playtest**

1. **Regen rate 0.5/s is ADR open question 3 and the most sensitive number in the design.**
   Measure it first. Too high → endgame free farm; too low → centre erodes to floor in the
   first minute.
2. `FoodPileVisuals` already lerps the *mesh child* by fill ratio, so the mesh now shrinks
   twice (root step × child lerp). Probably desirable; confirm it reads well before tuning.
3. `GameManager.RestockPiles()` (comeback event) refills **all** piles by +10, which
   contradicts the ADR's monotonic-density pillar. Left alone — out of Slice 1 scope, but it
   needs a decision.
4. Bot pacing must be re-measured; all pre-2026-07-18 pacing data is void.

Verified: zero compile errors (Fusion IL weaver ran over the new networked property).
The pile maths added by this slice is now covered by the 22 tests in
`EconomyAndPilesTests.cs` (see the test-suite entry above), including the
blocker-vs-`CollectRadius` margin for both the outer and the centre pile.
**No play-mode or multi-client verification yet** — the regen rate, the double-shrink
in `FoodPileVisuals`, and bot pacing all still need a human.

---

## 🟢 GREEN LIGHT (2026-07-22) — all 4 bugs closed, verified live

All four live-verification bugs are fixed. Final state, asserted in a running match:

```
terrain: 17 obstacles (Low=6, Standard=8, Tall=3)
piles:   9, permanent=1, shrunk=6          navmesh: 291 tris
OK Assassin [bot]   Egg Shell + Doppelganger/Blink + Invisibility | Combo      | 8.5
OK Fatty    [bot]   Egg Shell + Roll & Push/Barge + Root Egg      | Immovable  | 6.5
OK Fatty    [HUMAN] Egg Shell + Roll & Push/Barge + Root Egg      | Juggernaut | 6.5
OK Speedy   [bot]   Peck + Feather Trap + Feather Aura            | Slippery   | 9.0
=== LIVE GREEN ===
```

Every chicken: **1 Common + 2 Character**, zero off-class, zero duplicates, a legal passive,
a live traversal engine, and the retuned speed. `shrunk=6` shows the pile-footprint pillar
working mid-match. EditMode **101/101** throughout.

**Juggernaut implemented** — the last inert passive. `PassiveAbilitySO.OnTraversalTick` is
called on the authority while a traversal window is open (skipped during unstick), and
Juggernaut uses it to shove rivals aside mid-Barge via `RPC_ApplyKnockback`.

> **Design constraint worth remembering:** a `ScriptableObject` passive asset is shared by
> every chicken that equips it, so it can hold **no per-owner state** — "already shoved this
> victim" is impossible. The shove is therefore a small *continuous* per-tick impulse rather
> than one big hit, which also reads better for a plough-through.

### Remaining (design calls, not bugs)

- **Passive effect values still deviate from the ADR** — Bracer was specced as *Vault cooldown
  −1.5s* and is implemented as 15% damage resistance; Second Wind and Juggernaut drifted
  similarly. The hooks now exist, so re-pointing them is cheap. Your call.
- Decisions owed 1–4 and 6–9 in ADR 0003 are untouched.
- **Feel and Photon remain unverified** — that is the human test.

---

## ✅ BUG-FIX PASS (2026-07-22, loop) — superseded by the green light above

Fixed and **re-verified in live play mode under deliberately poisoned input**, not just by
unit test. EditMode **101/101** after every change.

| # | Bug | Status |
|---|---|---|
| 1 | Bots got off-class abilities (Warrior-only Flying Peck on Speedy/Fatty/Assassin) | **FIXED** |
| 2 | `GetDefaultPassiveForClass` returned an alternative, not the signature | **FIXED** |
| 3 | Slot composition unenforced (Warrior had 2 Common) | **FIXED** |
| 4 | Four alternative passives inert | **3 of 4 fixed** — Juggernaut remains |

**How 1–3 were fixed.** `PassiveAbilitySO.IsSignature` (overridden true on
Mighty/Slippery/Immovable/Combo) makes the default lookup deterministic instead of depending
on `AbilityRegistrySO.All` authoring order. `AbilityRegistrySO` gained `IsAllowedFor`,
`CommonAbilities`, `GetCharacterAbilitiesForClass` and `ComposeDefaultLoadout` as the single
authority on gating. `MatchBootstrapper.ResolveLegalLoadout` sanitises **every** spawn —
player *and* bot — into 1 Common + 2 Character plus a class-legal passive, backfilling and
de-duplicating.

> **The lesson worth keeping:** filtering bot *presets* was not enough. A preset whose class
> flavor allowed Fatty still handed it Speedy-only Feather Trap, and slot reuse put the same
> ability in two Speedy slots. Only validating at the single spawn chokepoint — which both
> paths now share — actually held the invariant.

**Verification method:** fed the human a duplicate Common, an off-class ability and an
off-class passive, then asserted on the spawned world. Result: `ALL CHICKENS LEGAL` —
every chicken 1 Common + 2 Character, zero off-class, zero duplicates, all passives legal
and signature.

**Passive hooks (bug 4).** `PassiveAbilitySO` now exposes `ModifyOutgoingDamage`
(target-aware), `ModifyIncomingDamage` and `ModifyControlDuration`, called from existing
gameplay chokepoints. Bracer (100→85 incoming) and Second Wind (100→70 control duration) are
verified live. Opportunist (+30% vs slowed/rooted/stunned) is implemented and conditional by
design — it returns unmodified damage when there is no resolved target, so a null-target
probe reports "inert" and that is correct. The four signature passives deliberately do NOT
override these; they still run through the older `ChickenPassive` enum path, and overriding
would double-apply.

### ⚠ Still open

- **Juggernaut is inert.** "Barge shoves chickens as well as terrain" needs `ChickenTraversal`
  integration, not a damage/duration modifier. Left honestly unimplemented rather than faked
  with an unrelated stat tweak.
- **Passive effect values still deviate from the ADR** (Bracer was specced as *Vault cooldown
  −1.5s*, not damage resistance). The hooks now exist, so re-pointing them at the ADR-intended
  effects is cheap — but it is a design call, not a mechanical one.

### 🔧 Correction to the previous entry

The earlier claim that **`ChickenTraversal.Abort()` has zero call sites was WRONG.** It is
called from both `RPC_TeleportTo` and `RPC_ResetControlStates`. The original grep used
`_traversal\.` and missed the null-conditional `_traversal?.Abort()`. Antigravity's report
was accurate on this point and my verification was not.

---

## 🔬 LIVE PLAY-MODE VERIFICATION (2026-07-22) — read this before testing

Ran a real solo match in the Editor and inspected the running world. **The systems work;
four data/wiring bugs remain.** Everything below is observed, not inferred.

### ✅ Verified working in a live match

| Check | Result |
|---|---|
| Obstacles | **17** — Low 6 / Standard 8 / Tall 3, heights 0.9 / 1.1 / 2.5 (all above the 0.75 NavMesh step) |
| Dead corners | furthest obstacle at **r=17.25** vs the old polar bound of 13.0 — corners reached |
| Materials | **3 distinct**, not 17 instances |
| NavMesh | bakes to **260 tris**; bots path normally |
| Bot AI | full FSM live — `CollectFood → ReturnToBase → Deposit`, scores climbing (71/50/40) |
| Piles | 9 total, **exactly 1 permanent** |
| Permanent centre | `amt 57.1/60, avail 21.1, scale 1.50, blocking=True` — floor maths exact (57.1 − 36 = 21.1) |
| Depleted piles | shrink to **scale 0.45** and `blocking=False` — **lanes really do open** |
| Speed retune | Speedy 9.0 / Assassin 8.5 / Warrior 7.5 / Fatty 6.5 — live |
| Traversal matrix | matches the ADR exactly: Vault=Low+Standard+Piles, Barge=Low+Piles, Blink=all, None=nothing |
| Traversal window | `Begin(Vault)` → `Tick` → `End` restores cleanly, no stuck state |
| Class tints | Warrior renders red (C04030) — the tint fix is visibly correct |

### ❌ Bugs found — fix before drawing conclusions about feel

1. **Class gating is NOT enforced on bots.** Speedy, Fatty *and* Assassin bots all spawned
   with **Flying Peck**, which is `AllowedClasses = Warrior` (mask 1). The
   `_botLoadouts` presets are stamped without checking the new `AllowedClasses` mask, so the
   central promise of Slice 3 — class identity — is not actually holding for bots.
2. **`GetDefaultPassiveForClass` returns the WRONG passive.** Warrior got **Bracer** and
   Speedy got **Second Wind** — both *alternatives*, and both **inert**. It should return the
   signature passive (Mighty / Slippery / Immovable / Combo). Net effect: **2 of 4 chickens in
   the match had a passive that does nothing.**
3. **Slot composition is not enforced.** The human Warrior spawned with Speed Burst + Egg
   Shell (both **Common**) + Flying Peck, i.e. 2 Common + 1 Character. Decision 3 specifies
   **1 Common + 2 Character**.
4. **The four alternative passives remain inert** (empty `OnActivate`, no gameplay consumer) —
   see the closeout section below.

**Consequence for the feel test:** terrain, piles, NavMesh, bot pathing and the traversal
engine are all genuinely exercisable right now. Class identity and passives are not — treat
any judgement about class differentiation as unreliable until 1–3 are fixed.

---

## 🛑 ADR 0003 Slices 2–4 landed — DEVELOPMENT CLOSED (2026-07-22)

Built via cravify (Antigravity plans+executes, Claude reviews the plan and the result).
Verified in the live Editor: **compiles clean, EditMode suite 101/101 green.**

### What actually works

- **Traversal is live.** `AbilityBaseSO.TerrainTraversal`; Flying Peck = Vault, Roll & Push =
  Barge, Doppelganger = Blink. `AbilityController` opens the window on activation (line ~316)
  and closes it in `Deactivate()`, which is reached from timer expiry, stun, match end and
  owner death. `ChickenController` owns and ticks the engine.
- **Slot model.** `AbilitySlotKind` + `ChickenClassFlags`; all 14 active abilities tagged
  Common/Character with class masks per Decision 3 (Invisibility shared Speedy+Assassin,
  mask 10). `AbilityRegistrySO` gained `ActiveAbilities` / `Passives` /
  `GetPassivesForClass` / `GetDefaultPassiveForClass`, so passives cannot leak into the
  active-ability grid. `BotLoadoutPreset` gained a `Passive` field with class-signature
  fallback — bots never spawn with a null passive.
- **Speed retune.** Speedy 10→9, Assassin 9→8.5, Warrior 7→7.5, Fatty 4→6.5. Spread
  2.5× → 1.4×.
- **UI.** `CharacterSelect.uxml` gained a passive-selection row (UXML, not procedural C#).

### ⚠ Known incomplete — do NOT assume these work

1. **The four NON-signature passives are inert.** `Bracer`, `SecondWind`, `Juggernaut`,
   `Opportunist` have an **empty `OnActivate`** and are referenced nowhere outside
   `AbilityIconStyle.cs` (icons only). They are selectable in the UI and do **nothing**.
   The four signature passives (Mighty/Tough, Slippery, Immovable, Combo) DO work, because
   `ChickenController.IsPassiveActive` bridges them to the pre-existing `ChickenPassive`
   enum — the only path gameplay actually reads.
   **Consequence:** the Assassin COMBO-vs-OPPORTUNIST build fork from Decision 3 is
   currently cosmetic. Picking Opportunist gives you nothing.
2. **Authored passive effects deviate from the ADR.** Bracer was specced as *"Vault cooldown
   −1.5s"* but authored as *"15% damage resistance"*; Second Wind and Juggernaut likewise
   drifted. This matters beyond naming — Bracer was designed to tie a passive into the
   traversal triangle, and a flat damage reduction is exactly the stat-padding the ADR's
   passive guardrail forbids.
3. **`ChickenTraversal.Abort()` has zero call sites.** The implementation report claimed it
   was wired into `Despawned()` and `RPC_ResetControlStates()`; **it is not.** Practical
   coverage is decent because `Deactivate()` → `End()` handles expiry/stun/match-end/death,
   but a teleport or despawn mid-window is unhandled. `End()` includes the unstick logic, so
   the worst case is a leaked collider reference rather than a permanently phased chicken —
   but this should be closed before shipping.
4. **Nothing here is play-tested.** Compile + unit tests only. Whether the mobility triangle
   is actually *fun* is entirely unverified — which was the whole point of the exercise.

### Tooling note

**The `unity-mcp` server (Unity's own AI assistant) requires a paid Unity PRO subscription
and will never work on this machine.** Use `ai-game-developer` (IvanMurzak) exclusively —
it hosts `assets-refresh`, `console-get-logs` and `tests-run`. Don't waste time re-approving
the other one.

---

## ✅ Verification pass (2026-07-21, Editor live)

Ran after the Unity MCP reconnected, covering everything that was implemented while it
was down.

- **Compile clean** — `assets-refresh` ForceSynchronousImport → zero errors.
- **EditMode suite: 101/101 PASS.** (8 → 101 tests: the original `CoreLogicTests` plus the
  `DataIntegrity` / `AbilitySystem` / `EconomyAndPiles` / `ContractsAndEnums` /
  `ServicesAndInput` / `ProjectConfig` suites.)
- **Two real failures fixed, not silenced.** `DataIntegrityTests` caught that
  `ChickenClassRegistry` tints were unauthored — Assassin pure black `(0,0,0)`, all four at
  `alpha 0`. `ChickenController.cs:244` applies `TintColor` to the chicken body with **no
  alpha guard**, so Assassin rendered black in-world; `MenuUiController` *does* guard on
  `a > 0f` and silently fell back to its hardcoded palette, which is exactly why the menu
  looked right and hid the bug. Authored all four to the Hex32 values the menu already uses
  (C04030 / E85A2A / F5D75A / 7B68EE) at alpha 1. Both tests now green.
- **`Game.unity` re-serialization confirmed** — the scene carries the Slice 1b tunables
  (8 Standard / 6 Low / 3 Tall, heights 0.9 / 2.5, clearance 2.2) and the retired
  `_interiorWallCount` is gone. No stale values will override the new defaults at play time.

**Still unverified — needs a human in play mode:** whether the pile tempo change and the
denser terrain actually *feel* right. That is the entire hypothesis of Slices 1 and 1b, and
no automated check can answer it. See `docs/TESTING.md` T1.

---

## 🧭 ADR 0003 — movement, terrain & ability slots (2026-07-21) — DESIGN ACCEPTED

The feedback below converged into a full design, now recorded as
**`docs/adr/0003-movement-terrain-and-ability-slots.md`**. Read that before touching
movement, abilities, or piles. Headlines:

- **New design pillar — the map opens as the match progresses.** Food piles are consumable
  terrain: blocker radius + visual scale are continuous functions of `Amount/MaxAmount`, so
  draining a pile is a *permanent edit to the map*. Early game is a maze (Fatty strong), late
  game is a track (Speedy strong). Gives the match a tempo arc with no scripting, and turns
  the speed spread from a flat balance problem into a time-dependent one.
- **Three mobility currencies** (Run / Skip / Deny) via a new `TerrainTraversal` field
  (`None`/`Vault`/`Barge`/`Blink`). Fastest class gets no traversal; slowest gets the best.
  `MoveSpeed` spread compresses 2.5× → 1.4×.
- **Slot model:** 1 mandatory class-passive slot + 1 Common + 2 Character abilities.
  Assassin's COMBO passive grants a 3rd Character slot; OPPORTUNIST is the alternative fork.
  All 14 existing abilities are assigned to class pools — nothing wasted, nothing new needed.
- **Build order is strict** and starts with the pile slice (mostly plumbed already), NOT the
  slot restructure. Speed retune comes last.

Original raw feedback preserved below for provenance.

---

## 🎮 Maestro playtest feedback — movement & terrain (2026-07-21) — OPEN

First hands-on feedback of the test session. This is **design direction, not a bug list.**

**Core principle (new, load-bearing):**
> **A straight path should never work.** Chasing and escaping must be *routing* problems,
> not pure speed races. If the fastest chicken always wins by running in a straight line,
> movement abilities are decoration.

**Requested changes:**
1. **Bigger food piles — physical size, NOT food amount.** Keep `FoodAmount` as-is; grow the
   visual mesh + the `CreateBlocker` capsule so piles read as real obstacles you must route
   around. ⚠ Watch the coupling documented in `FoodPile.CreateBlocker`: the blocker radius
   (currently 0.65) is deliberately held *under* `CollectRadius` minus the chicken capsule so
   edge-collection still works. Growing the blocker without re-deriving that relationship
   will silently break collection again (the 2026-06-01 game-breaking bug).
2. **More interior walls.** `MapGenerator.BuildInteriorWalls` currently caps at 6 segments
   placed by rejection sampling. Raise the count/density so the arena has real lanes.
   Re-check the keep-clear zones (center pile, corner bases, island positions) and NavMesh
   bake — bots path via `NavMesh.CalculatePath`, so denser geometry must stay solvable.
3. **Define which abilities "skip" terrain.** ← *the real design task.* There is currently
   **no terrain-traversal concept in the ability system at all.** Needs an explicit spec:
   which abilities ignore walls/piles (jump-over? dash-through? teleport?), and how that is
   expressed on `AbilityBaseSO` (e.g. a `TerrainTraversal` enum: `None` / `OverLow` /
   `Through` / `Teleport`). Candidates to classify: Flying Peck, Roll & Push, Roll & Trample,
   Speed Burst, Doppelganger. Once abilities can bypass terrain, walls/piles stop being pure
   friction and become **counterplay** — which is the whole point of items 1 and 2.

4. **Class speed differential may be too high — but DO NOT tune it yet.** Maestro's read is
   that the fast/slow spread currently feels excessive. Explicitly **deferred until item 3
   lands**, because the two are coupled and tuning speed first would be thrown away:
   - a class that is *both* fastest *and* can skip terrain is doubly dominant;
   - a slow "bully" class is only viable if terrain gives it something speed can't buy —
     shortcuts it can take, chokepoints it can hold, or routes it can deny.

   Terrain traversal is the *other half* of the speed knob. Once abilities can bypass
   geometry, raw `MoveSpeed` stops being the only currency of a chase, and the right spread
   may fall out naturally. **Re-evaluate the spread only after the traversal spec exists** —
   then tune `ChickenStatsSO.MoveSpeed` per class against real routing, not straight lines.

**Sequencing note (strict):** item 3 is the design decision; 1, 2 and 4 are tuning that only
pays off once 3 exists. Doing 1+2 alone risks a slower, more annoying game rather than a more
tactical one; doing 4 alone gets re-done. Order: **3 → 1+2 → 4 → re-measure pacing.**
Route through `mechanics-designer` for the traversal spec, then `level-designer` for
wall/pile density, then a balance pass for speed.

**Fun assessment (Maestro, verbatim):** *"Game is still not funny but I think I see the path."*

Worth recording as a **diagnosis shift**, not just a mood. The 2026-06-13 read of "ultra
boring" was treated as a **juice** problem and answered with three juice passes (procedural
audio, control-state visuals, cast shake, aggressive bots). Those landed and the game still
isn't fun — so the remaining deficit is now understood to be a **movement/terrain design**
problem, not a feedback/polish one. That reframing is the most useful output of this session:
stop adding juice, fix what the moment-to-moment movement decision actually is. Items 1–4
above are the hypothesis; the next playtest tests it.

**Balance caveat:** bot pacing must be re-measured *after* these land — the Stage-B
double-speed-bot correction already invalidated all pre-2026-07-18 pacing data, and denser
terrain will slow routing further (the 2026-07-07 walls pass already cost ~20 s of pace).

---

## ⚠️ Menu keyboard shortcuts do not exist (documented 2026-07-21)

The `1-4 / S / H / J / SPACE` bindings described throughout older docs belonged to the
procedural-UGUI `CharacterSelectController`, **deleted** in the UI Toolkit migration.
`MenuUiController` never reimplemented them; only doc-comments reference the old class.
**Menus are click-only.** In-game keys (WASD, Q/E/R, F1, F2) are unaffected — they route
through `FusionNetworkService`'s input latch, not the menu.

Not a bug — a missing feature nobody noticed because the UI is clickable. Re-adding
shortcuts would meaningfully speed up multi-client test loops (4 clients × menu clicks per
run); logged as a candidate, not scheduled.

---

## ✅ Test-session setup pass (2026-07-20)

Pre-flight for Maestro's hands-on test session. Verified against the real Editor
(Unity 6000.3.14f1, MCP live) and the real asset files — not against doc prose.

**Verified healthy (no action needed):**
- **Compile clean.** `assets-refresh` (ForceSynchronousImport) → zero errors; every
  `CluckWars.*` type resolves. Covers checklist item 1 of the networking handoff.
- **`Chicken.prefab` is fully wired.** MCP component dump confirms `Fusion.NetworkObject`
  + **`Fusion.NetworkTransform`** (C1 fixed), and exactly **one** each of `BotController`
  and `ChickenVFX` (C2 duplicates gone). `ChickenMatchStats` + `BotController` both
  present — the two "pending Maestro prefab wiring" notes below were **stale**.
- **`_botLoadouts` intact** — all six presets with live ability GUIDs (it was wiped once
  by a bad scene save in B2, so it is now re-verified).
- **Logging is convention-clean.** No `Debug.Log` anywhere in runtime gameplay. The only
  hits are legitimate: editor-only tooling (`CluckWarsBuildMenu`, `TmpEssentialsAutoImport`),
  the sink itself (`UnityLogService`), pre-logger bootstrap (`ProjectInstaller`), and an
  `#if UNITY_EDITOR OnValidate` authoring check (`ChickenClassRegistrySO`).

**Added — the project's first automated tests.**
`Assets/_Game/Scripts/Editor/Tests/CoreLogicTests.cs` — 8 EditMode tests, **8/8 green**
via `tests-run`. Pins `UiGfx.Hex32` parsing, `MenuUiController.GetPassiveInfo` per-class
metadata (incl. the Assassin COMBO passive that gates the 3rd ability slot), and
`ChickenClassRegistrySO` lookup + its documented Warrior fallback.

> **Why an Editor folder and not an `.asmdef`:** game code lives in the predefined
> `Assembly-CSharp`, which a test `.asmdef` cannot reference. Wrapping the game in its own
> asmdef would be the "proper" fix but is **unsafe to do casually** — Fusion 2's IL weaver
> is configured against the current assembly set, and a new asmdef can silently stop
> `NetworkBehaviour` weaving (a clean compile will NOT catch it; it fails at runtime).
> Tests in an `Editor/` folder compile into `Assembly-CSharp-Editor`, which auto-references
> the game assembly — full access, zero weaver risk. Revisit the asmdef split deliberately,
> not before a test session.

**Doc fixes:** `.claude/CLAUDE.md` (merged into root `CLAUDE.md` 2026-11-18) pointed at `Assets/Scenes/` for the main scenes; they
actually live in `Assets/_Game/Scenes/`. Corrected.

**Known cosmetic inconsistency (not fixed — design call):** the Warrior passive is named
`Tough` in code (`ChickenController.ToughDamageBonus = 1.25f`) and in these docs, but the
UI shows **MIGHTY**. The mechanic itself is real and correctly wired — Peck / CluckShock /
RollTrample all route through `ChickenController.ApplyOutgoingDamage`. Naming only.

---

## ⚙ Networking review fixes landed (2026-07-18) — EDITOR VERIFICATION PENDING

Full networking subsystem review (findings C1–L9) executed as
`docs/HANDOFF-NETWORKING-2026-07.md` via Antigravity (commits `fd3d237..8eae101`),
then QA'd by Claude (AOI revert `b4db53d` + fix-ups). What changed:

- **C1 fixed:** `Fusion.NetworkTransform` added to `Chicken.prefab` — remote chickens
  could never move before this (solo mode masked it). Script fileID verified by hash.
- **C2 fixed:** duplicate `BotController` + `ChickenVFX` removed from `Chicken.prefab`.
  **⚠ All bot pacing data before 2026-07-18 (incl. the WS1 overshoot numbers) was
  measured with double-speed bots — re-measure before any balance conclusions.**
- **Tick rate 64→32** (`NetworkProjectConfig.fusion`); dead `MatchConfigSO.TickRate`
  removed. Send rate 16 Hz via existing send indices.
- **Drain/deposit RPCs batched to ~4 Hz** (`ChickenCargo` accumulators). Known
  tradeoff: the optimistic-credit food-dup window (review M4) widens from ~1 tick to
  ~0.25 s under pile/pickup contention — documented, accepted for demo.
- **Master-leave resilience:** GameManager/FoodPile/PlayerBase flagged
  `MasterClientObject` (`Flags: 393217`); promotion re-arm poll in
  `MatchBootstrapper.Update`. Note: `DestroyWhenStateAuthorityLeaves` (0x40000) was
  deliberately left set — if the 3-client host-quit test still destroys world
  objects, clear it (→ `Flags: 131073`).
- **Photon `FixedRegion: eu`** pinned (M1 split-region join fix).
- **Physics layers** `Chickens` (8) / `Interactables` (9) authored; masks tightened
  from `~0`; buffers 16→32; aura slow now iterates `ActiveControllers` registry.
  Claude fix-up: agy set layers only on prefab roots — moved layer 9 onto the
  collider-bearing child GameObjects (FoodPile/FoodPickup/PlayerBase), without which
  all collection/deposit was broken.
- **Center pile scale** now `[Networked] VisualScale`, stamped `onBeforeSpawned`,
  applied before `CreateBlocker` (M2 cross-peer collision desync).
- **Hygiene:** verbose-log gates, runner restart cleanup (failed start no longer
  bricks retry), input latches cleared outside running matches, win-target fallback
  aligned to 110.
- **ADR 0002** (`docs/adr/`) records the Server Mode migration plan (H4) + RPC
  validation list (H5).
- **Reverted:** agy went off-script once and enabled AOI/interest management
  (explicitly out of scope) — reverted in `b4db53d`. Watch for this pattern.

**Editor verification checklist** (bottom of `docs/HANDOFF-NETWORKING-2026-07.md`) —
status as of the 2026-07-20 setup pass:
- [x] **1. Compile + prefab integrity** — zero errors; `Chicken.prefab` has
  `NetworkTransform` and no duplicate `BotController`/`ChickenVFX`. Done via MCP.
- [ ] 2. Solo run — bots at believable (halved) speed, single VFX bursts, no errors @32 Hz.
- [ ] 3. 2-client — **remote chicken visibly moves** (the whole point of C1), totals
      consistent across peers, center pile 1.5× on both.
- [ ] 4. 3-client host-quit — world objects survive, master promotes, match continues.
- [ ] 5. Intro button-mash — nothing fires at match start.
- [ ] 6. Bot pacing re-measure vs. the WS1 numbers (Stage B halved bot speed).

Items 2–6 need a human at the keyboard (play mode + multi-client) — they are the
test session. See the ordered plan in `docs/TESTING.md`.

---

## ⚙ In flight — full UI rebuild against the committed design (2026-07-12)

Rebuilding the entire UI to match `Design/CluckWars UI Design.html` + `docs/ART.md`
§6, because three prior attempts drifted by re-implementing the design's CSS gloss
by hand in C# (`UiGfx`). New approach: **share real assets with the design** and
use **UI Toolkit for all screen-space UI** (menus, HUD, overlays, touch controls —
chosen for mobile perf: retained-mode, no UGUI canvas-rebuild spikes). World-space
on-character bars stay sprite/TMP. This supersedes the old "HUD is UGUI" convention.

- **Stage 0 — asset pipeline (DONE, committed `4d790cd`).** `tools/export-design-assets.ps1`
  renders 39 design atoms via headless Chrome (`Design/export.html` + `export-atoms.jsx`)
  to `Assets/_Game/Art/UI/` (14 tintable atoms, 4 chickens, 19 icons, 2 backgrounds).
  Import settings applied by committed AssetPostprocessor
  `Assets/_Game/Scripts/Editor/UiSpriteImportSettings.cs` (Sprite type, per-atom
  9-slice borders, RGBA32-for-gradients) — **never hand-author sprite .meta YAML**
  (it corrupted 3 ways: truncated writes, invalid-GUID parse fails). USS token bridge
  `tools/generate-uss-tokens.ps1` → `Assets/UI/Styles/CluckWarsTokens.uss`. Verified
  in-editor: 39 sprites, correct borders, zero errors, self-healing on reimport.
- **Stage 1 — overlays (DONE, play-mode verified).** Replaced the procedural-UGUI
  match-end / lobby / intro-countdown / session-end panels (−453 lines from
  `MatchHud.cs`) with a UI Toolkit document `Assets/UI/MatchOverlays.uxml` +
  `Assets/UI/Styles/MatchOverlays.uss` (built on the Stage-0 sprites + tokens) and
  `Assets/_Game/Scripts/UI/MatchOverlaysController.cs` (self-injecting driver that
  mirrors MatchHud's old refresh logic). `MatchOverlaysUI` GameObject wired into
  `Game.unity` (UIDocument, shared PanelSettings, sortingOrder 100). Verified in
  play mode against the design captures (`CWMatchEndV3L` / `CWLobbyV3L` /
  `CWIntroCountdown`): all three render with full design fidelity — glossy panels,
  crown, winner ribbon + chicken platform, gold/silver/bronze medals, player-color
  bars, invite-code tiles, 2×2 player grid, gold countdown + glow + GET READY. Zero
  console errors; no double-rendered overlays. In-match HUD (leaderboard/timer/
  HP/cargo/hexes) still UGUI — that's Stage 2.
  - **Known gaps (data-availability, deferred):** per-row/winner equipped-ability
    hex chips (no per-corner loadout source), S/D (stuns/deposits) stat columns
    (only `Kills` networked → rows show `K{n}` only), and the design's LEAVE/REMATCH
    buttons (game auto-restarts; shows a "Starting next match…" line instead).
    Minor copy nuance: design personalizes the local win to "VICTORY!/YOU"; the
    controller always shows "P{n} WINS!". None block Stage 1.
- **Stage 2a — top-bar HUD (DONE, play-mode verified, committed `da1429d`).**
  Replaced MatchHud's UGUI leaderboard + timer with `Assets/UI/MatchTopBar.uxml`
  /`.uss` + `MatchHudController.cs` (4 per-player score pills + centered timer,
  ART §6.3). `MatchTopBarUI` wired in `Game.unity` (sortingOrder 90). −321 net from
  `MatchHud.cs`; kept HP/cargo (Stage 4), hit-flash, event banner.
- **Stage 2b — touch controls (DONE, play-mode verified).** Replaced UGUI
  `TouchControlsHud` with `Assets/UI/TouchControls.uxml`/`.uss` +
  `TouchControlsController.cs` (UITK joystick + 3 hex ability buttons, bottom-up
  cooldown clip, ability-accent tints via exported `Icon_*` sprites, slot-3 hidden
  unless Assassin). `TouchInputProvider` now reads `TouchControlsController.Instance`
  — same `Movement`/edge-triggered `AbilityNPressed` contract, gameplay input
  unchanged. Wired on `Hud/TouchControlsHud` GameObject (UIDocument sortingOrder 95,
  old component removed). Verified: controls render with correct accents/icons/badges,
  no double-render, zero errors, controller singleton bound.
  - **Cleanup (DONE, committed `4ec42f6`).** Deleted the now-dead UGUI trio
    `TouchControlsHud.cs` / `VirtualJoystick.cs` / `HoldButton.cs` (verified
    unreferenced by any live scene/prefab; only comment-only mentions remained).
    Same commit untracked `Assets/_Recovery/` (Unity crash-recovery scene swept
    in by a `git add -A` in `775ecae`) and added a `.gitignore` rule. The
    manifest/NuGet bumps in `775ecae` were a legit ivanmurzak MCP 0.82.4→0.83.1
    upgrade, kept.
- **Stage 3 — character-select fidelity (DONE, play-mode verified, committed
  `65496e4`).** Char-select was already UITK (menu migration) but leaned on
  procedural `UiGfx.Chicken()` blobs, emoji ability glyphs, and legacy
  `Assets/UI/Sprites/Hex*`/`RadialGlow`. Repointed to the Stage-0 exports:
  `Chickens/Chicken_*` (via new `.cw-chicken--<class>` USS modifiers on chips +
  preview + lobby cards), `Icons/Icon_*` (slot hexes, ability-grid cards, lobby
  mini-hexes), `Atoms/HexGlossy` (accent-tinted) + `Atoms/RadialGlow`. New
  `CluckWars.UI.AbilityIconStyle` single-sources the ability→`.cw-hex-icon--*`
  map (TouchControlsController dropped its private copy and uses it too).
  `CluckWarsTheme.uss` gained the 14 shared icon rules. UXML unchanged.
  - **Deferred:** shared `Gloss.png` sheen on menu cards/ribbons/buttons (spans
    MainMenu/Lobby — the later `CardBg`/`Ribbon`/`ButtonGrayscale` atom pass) and
    `UiGfx.Chicken()` in `MatchOverlaysController` (Stage-1 win screen) still live.
- **Deferred-from-Stage-3 cleanups (DONE).**
  - Match-end overlay chicken on exported sprites (`c5c8f86`) — retired the last
    `UiGfx.Chicken()` consumer; `MatchOverlays.uss` gained the `.cw-chicken--*` rules.
  - Menu surfaces on exported design atoms (`7b9b142`) — ribbons use the `Ribbon`
    atom (grayscale banner-with-tails, tinted gold); buttons use `ButtonGrayscale`
    (beveled pill, tinted per gold/green/neutral variant, border dropped since the
    bevel is baked, background cleared to transparent so the runtime-Button default
    grey stops showing through); the C#-colour-washed card surfaces moved to the
    `GlossOverlay` atom. **Deleted `Assets/UI/Sprites/`** — all four legacy sprites
    now unreferenced (verified by GUID). All screen UI paints from `Assets/_Game/Art/UI/`.
- **Stage 4a — on-character HP/cargo bars + identity ring (DONE, verified, `9201801`).**
  New `Assets/_Game/Scripts/Visuals/ChickenWorldBars.cs` on `Chicken.prefab`: HP bar
  (green→yellow→red off `ChickenCombat.HP / Stats.MaxHP`), cargo bar (hidden at zero
  cargo), and a per-corner Okabe-Ito identity ring at the feet. World-space
  SpriteRenderers (URP 2D sprite shader), billboarded; hidden while stunned.
- **Stage 4b — control-state overlays §6.10 (DONE, verified, `3a5abf2`).**
  New `ChickenStateOverlays.cs`: stun → orbiting stars, root → green foot blob,
  slow → pulsing blue foot blob (ability slow / Feather-Aura / pile drag). Nameplate
  gained 🌱 / 🐌 badges beside the existing ☠. Strictly additive sprites — they never
  touch the chicken's material or animator, so they can't fight the hit-flash.
  Verified live: dead P2 → stars + ☠ + bars hidden; slowed P4 → blue blob + 🐌;
  healthy chickens → no overlays.
  - **Deferred to an art pass** (these mutate the body and would fight the
    hit-flash/animator): stun desaturation + tilt, slow speed-trail, knockback motion
    lines / ghost trail (knockback also has no persistent replicated flag to observe).
- **MatchHud corner HP/cargo panel — REMOVED (Maestro confirmed).** Superseded by the
  Stage-4a on-character bars (§6.3: bars on the chicken, minimal HUD). Also swept the
  leftovers it orphaned, plus some stranded by the Stage-2a leaderboard removal
  (`_bases`/`HasStaleBase`, `PlayerColors`, `DtGoldMid`). `MatchHud` is now only the
  hit-flash + final-minute event banner — the two full-screen effects with no
  on-character or UI Toolkit home.
- **`UiGfx` procedural art generators — DELETED.** The rebuild's whole point: the
  runtime-baked rounded-rect / hex / gloss / circle / **chicken** sprites were the drift
  that made three prior attempts miss the design. Last callers went with Stage 4, so
  they're gone (−438 lines), along with the rasteriser and the UGUI/TMP helpers stranded
  by the UI Toolkit move. `UiGfx` is now just the §6.1 colour tokens + `Hex32` + the two
  brand fonts + `AddShadow`. **Do not add sprite generation back** — UI art comes from
  the design export, screen layout is UXML/USS, on-character indicators are world-space
  sprites.

### UI rebuild — CLOSED (2026-07-14, Stages A–G)

The rebuild itself is done (Stages 0–4 + cleanups). A 2026-07-14 re-survey against
ART.md §6 recalculated the remaining gaps and executed them as Stages A–G, one commit
each (source handoff doc removed after completion — verified via git log/play-mode,
see the QA pass note below). Highlights of the re-survey:

- **Biggest gap found: the match top bar is not §6.3.** What shipped (Stage 2a) is a
  centered chip strip `[P1][P2][TIMER][P3][P4]`; the design wants a **top-left ranked
  leaderboard panel** (rows sorted live by food, ordinal + glossy dot + P# + progress
  bar + gold score, local-row/leader highlights), a **★ FIRST TO 150 badge** (from
  `MatchConfigSO.FoodTargetToWin`), and a **top-right embossed timer badge**. → Stage A.
- **Correction:** `BarTrough.png` *was* exported and is committed since Stage 0
  (`4d790cd`). Stage B swapped `ChickenWorldBars`' procedural quads for
  `BarTrough`/`BarFill` and moved the cargo count from the nameplate to the bar stack.
- **Correction:** the match-end leaderboard already has medals + dots + winner ring
  (controller-built). Remaining §6.5 polish is background particles + per-row
  proportional score bars (Stage D). Per current ART.md, LEAVE/REMATCH buttons and
  S/D columns are **not** in the spec (restart countdown is) — dropped from scope.
- **Stage C (Menu Context):**
  - [x] Lore quote added under character name.
  - [x] Skin slots added (3 slots: Default + 2 locked).
  - [x] Console hints added (hidden by default).
- **Stage D (Match-End Polish):** [x] Background particles added; per-row proportional score bars implemented; winner row subtle accent background added.
- **Stage E (Ability Buttons):** [x] Audited hex button sizes/positions, cooldown numbers, and dimming (already matching the design spec).
- **Stage F (Hygiene Sweep):** [x] Added `AbilityIconStyle` loud-failure guard (`InitializeOnLoadMethod`); deleted `CargoHud` legacy IMGUI component and script.
- **Stage G (Full Verification + Docs):** [x] Full-flow verification complete (verified top-bar scoreboard, timer, touch controls hex layout, ability icons). Docs closeout complete.
- **2026-07-14 post-handoff QA pass** (independent review of the Stage A–G commits):
  confirmed Stages A–D and F–G as shipped correctly; Stage E's audit-only empty commit
  was verified accurate (TouchControls' §6.6 cooldown dim/number/badges were already
  correct from Stage 2b). Fixed one real gap the handoff itself specified but Stage A
  never implemented: the top bar (`MatchHudController`, a separate UIDocument from
  `MatchOverlaysController`) never dimmed to 40% opacity behind the intro countdown
  (ART.md §6.5). Added `MatchHudController.Instance` + `SetIntroDimmed(bool)` (mirrors
  `TouchControlsController`'s Instance pattern) and a `.cw-topbar--dimmed` USS class,
  toggled from `MatchOverlaysController.RefreshIntro`. Also removed a stale doc-comment
  on `MatchHud` claiming it "auto-disables any sibling CargoHud" (the method was deleted
  in Stage F but the comment wasn't), and deleted the now-empty `Hud/CargoHud`
  GameObject that Stage F's component removal left behind in `Game.unity`.

Still excluded from the handoff (unchanged): the **§6.10 body-mutating art pass**
(needs real VFX — would fight hit-flash/animator; knockback has no replicated flag),
**§6.8 console adaptation** (post-demo), and the **mobile/Pixel-9 device pass**
(physical device required — Maestro action).

Pipeline note: the Fable-pinned `code-architect` orchestrator hit its model limit
mid-session; orchestration continued on Opus (main session) delegating to
`ui-designer` / `senior-dev` (which inherit Opus).

---

## ✅ Full-project revision — CLOSED (2026-07-05 to 2026-07-07)

A complete code + design revision of the vertical slice was performed on
2026-07-05 (source handoff doc removed after completion — full history below and
in git log). Headlines: match economy is broken (win target unreachable for 3 of 4 classes,
fighting doesn't pay), Flying Peck is a 200-dmg instakill, Root Egg self-roots
its caster, the root-zone radius override is ignored, the death-drop pipeline
rides the ChangeDetector pattern already documented as unreliable in solo, and
player identity is fragmented (PlayerRef vs HomeCornerIndex vs BotClaimed —
source of the Spine-Coat-inert-vs-bots and rejoin corner-collision bugs).
The handoff defines workstreams WS0–WS5 with per-task acceptance criteria.

**Progress:** WS0 done (`5f23a7c`). WS1 + WS2 done and committed (session entry
below). WS3 + WS4 + WS5 were executed by Antigravity on 2026-07-06; a same-day
code review found two critical
defects, a rejoin flaw, and zero verification — **the fix-up items B1/B2/B3/B5/B6
were then applied on 2026-07-07** and the full §C SOLO verification pass ran
clean the same day (session entry below) — committed. The revision handoffs
are closed except two follow-ups: a WS1 balance overshoot (win target reached
in ~1 min; raise target or trim rates after a human feel-pass) and the §C
multi-client checks (3-client ownership + leave/rejoin), which need a human
session with a fresh Windows build.

---

## Session 2026-07-07 (b) — interior walls, solid piles, bot pathfinding

Maestro direction: chases were pure speed races — add walls and make piles
non-traversable so routing/juking matters. Implemented + verified live:

- **Interior walls** (`MapGenerator.BuildInteriorWalls`): up to 6 visible low
  (1.1 u) wall segments per match, placed by rejection sampling in an annulus
  with keep-clear zones around the center pile, corner bases, and nominal
  island positions. Walls are LOCAL geometry, so online layouts seed from the
  session name (same determinism trick as the corner permutation); solo rolls
  fresh each match. All tunables serialized.
- **Solid piles** (`FoodPile.CreateBlocker`): code-built child capsule
  (r=0.65 — under CollectRadius minus the chicken capsule, so edge collection
  still works — *superseded 2026-07-23: unit `BoxCollider` sized by the root's
  non-uniform scale; collection is surface-relative and no longer coupled to the
  blocker size*) + `NavMeshObstacle` carve. Deactivates when the pile empties
  (stub walkable, mesh un-carves); reactivates on match-restart refill.
- **Bot pathfinding** (`BotController.ResolveSteerPoint`): runtime NavMesh
  baked in `MapGenerator.BuildNavMesh` (NavMeshSurface, physics colliders, so
  invisible boundary walls count); bots follow `NavMesh.CalculatePath` corners,
  recomputing when the target drifts >1 m; direct steering fallback. Solid-pile
  centers are off-mesh — `SamplePosition` snaps the path to the collectable rim.
- **Verified (solo play mode):** 4 walls placed, NavMesh 99 tris, cross-map
  path `PathComplete` with 4 corners; blockers solid=3 / walkable-empty=6
  mid-match; bots deposited 48/36/57 by ~1:07 (not stuck, contesting center);
  walls render as desaturated wood, see-over height; zero errors/exceptions.
  Side effect: routing slowed pacing slightly (nobody at 70 by 1:07 vs ~45 s
  before) — partially offsets the WS1 overshoot; re-measure before retuning.

---

## Session 2026-07-07 — fix-up of Antigravity's WS3–WS5 delivery

Review findings + rationale (source handoff doc removed after completion). Applied:

- **B1 (critical):** the three damage abilities (Peck / Cluck Shock / Flying
  Peck) passed `caster.Id` (ChickenController's behaviour id) into
  `RPC_ApplyDamage`, but the receiver resolves the attacker via
  `TryFindBehaviour<ChickenCombat>` — a different behaviour slot, so kill
  credit and Spine Coat reflect silently never resolved. All three now pass
  `casterCombat.Id`. Attacker id space is ChickenCombat everywhere.
- **B2 (critical):** Antigravity's scene save had wiped the five valid BOT-3
  loadout presets (authored in `3e44db0`) down to three empty rows → every bot
  spawned ability-less. Restored Bruiser/Skirmisher/Tank/Trickster/Thief
  verbatim (all ability GUIDs re-verified against `.meta`s) and added a sixth
  preset **Trapper** (Feather Trap + Peck, all classes) so the AbilityZone
  path is exercised by bots in solo.
- **B3:** `MatchBootstrapper.PickSpawnCorner` no longer trusts the sorted-
  roster index alone (slots shift after a leave; stamped `HomeCornerIndex`
  values don't → rejoiner collided with a live player's corner). It now scans
  forward from the preferred slot to the first corner not stamped on any live,
  non-decoy chicken (`IsCornerOccupied`). Fresh sessions behave identically.
- **B5:** decoy victims no longer credit kills (`CreditKillToAttacker` early-
  returns on `IsDecoy`) — a 4 s Doppelganger was a free kill every cooldown.
- **B6:** ARCHITECTURE.md pairing section rewritten (occupied-corner scan
  documented; stale "same modulo" sentence removed).

**Verification (solo play mode, Editor + MCP, 2026-07-07 ~16:50):** all §C
solo checks PASSED —
- Kill credit incl. bot attackers: organic match showed bot kills=2/1/0;
  forced Peck kill credited the human +1. (Impossible before B1.)
- Spine Coat reflect vs bots: forced test — bot HP 80→60 on reflected hit,
  reflector untouched.
- Death drop: 1 organic pickup + forced loaded-kill spawned pickup, victim
  stunned.
- Zone owner exclusion + radius: forced Root Egg at caster's feet, bot
  teleported onto it — sampler logged `humanEverRooted=False,
  botEverRooted=True, zonesLeft=0` (consumed); zone radius honoured the
  authored 0.8 override.
- Bot loadouts live (Bruiser/Skirmisher rolled); corner identity clean (human
  owns corner-0 base, bots claimed 1–3); restart teleported everyone home;
  grass floor renders (screenshot); ZERO errors/exceptions in the session
  window.
- Hardening added during verification: `ChickenCargo.FindNearestPickupInRange`
  now skips pickups whose NetworkObject isn't live (the subagent's session
  logged 54× `InvalidOperationException: FoodPickup.Amount … before Spawned`;
  not reproduced in normal play, but the physics-scan path had no
  `Object.IsValid` guard — `BotController` already had one).

**Open items:**
1. **Balance follow-up (WS1 overshoot):** the 70 target is reached in ~45–60 s
   (leader hit 75.5; next round leader was at 42 with 2:35 left). Design goal
   was ~70 % of the 180 s timer. Recommend raising `FoodTargetToWin` to
   ~110–120 (or trimming CollectionRate) after a human feel-pass.
2. **Multi-client (§C 6–8) still needs a human session:** 3-client corner
   ownership, leave/rejoin free corner (B3), cross-peer VFX. Requires a fresh
   Windows EXE build (`Ctrl+Shift+W`) + `tools/run-clients.ps1`; menu
   interaction per client makes it impractical to drive agent-only.

---

## Session 2026-07-06 — WS1 balance pass + WS2 fixes

**WS1 — Balance economy pass** (`5cc558b`, `c8697b3`). Rationale: at 1 food/s
and a 150 target, three of four classes could not reach the win target inside
the 180 s timer at all (real throughput ~0.4–0.6/s → 250–375 s); only Fatty
approached it, every match ended on the timer, and a Peck kill took 5+ casts —
farming was always safer than fighting. New numbers target uncontested
time-to-target ≈ 70 % of the timer so both win conditions are live and a stun
(5 s + cargo drop) is worth ~10–15 food of tempo:
- `FoodTargetToWin` 150 → **70** (MatchDuration unchanged at 180 s).
- CollectionRate: Warrior/Speedy/Assassin 1 → **2**, Fatty 2 → **3**.
- CargoCapacity: Assassin 4 → **5** (so Sneaky Steal isn't self-clamped),
  Fatty 25 → **20** (one haul ≠ 28 % of the target).
- Damage: Peck 15 → **28**, CluckShock 20 → **35**, FlyingPeck 200 → **50**,
  SneakySteal amount 5 → **4**. Code defaults in the four SOs match the assets.
- Slippery passive is now **duration-only** per GDD §5.2 — the undocumented
  50 % slow-magnitude reduction in `ChickenController.ApplySlow` was removed;
  GDD annex 13.2 marked resolved.

**WS2 — Small code fixes** (`03626ab`, `38b706a`, `61e15a7`, `2d836cd`, `f683331`):
- Flying Peck gained `IndicatorRange` / `RequiresEnemyInRange` overrides —
  HUD grey-out + TryActivate refusal, no more free-cast cooldown burn.
- `AbilityZone` has a `[Networked] OwnerChicken` (NetworkBehaviourId) stamped
  in `onBeforeSpawned` by Root Egg and Feather Trap; zones never affect their
  caster (root scan + `CheckAbilityZoneSlow` both skip the owner; GDD §7.2 note).
- Root zone scan uses the `TriggerRadius` property (networked per-spawn
  override) instead of the serialized prefab default.
- Death consequences (cargo drop, ability cancel) moved to a new
  `ChickenCombat.OnDeathAuthority` event invoked synchronously in
  `RPC_ApplyDamage` — no longer riding the Render ChangeDetector, which has
  silently skipped locally-written props in GameMode.Single. `OnDeath` kept
  for every-peer cosmetics.
- Cleanup: dead `KnockbackDecayRate` const removed from ChickenController;
  `MatchBootstrapper.Start` (async void) wrapped in try/catch logging via
  ILogService; the two `Debug.LogWarning` in RootEgg/FeatherTrap SOs removed
  (TODO(logging) left — no service locator); HP stamped in `onBeforeSpawned`
  from MatchBootstrapper (player + bot spawns, class-registry lookup) so
  proxies never see a transient HP=0/IsDead frame — lazy init kept as fallback.
  Note: `MatchBootstrapper.Construct` now also injects `ChickenClassRegistrySO`.

**Verification:** batchmode compile of the full project — zero errors (only
the two pre-existing CS0618 AndroidApiLevel24 warnings in CluckWarsBuildMenu).
Play-mode pacing/acceptance checks NOT run: the Editor was closed (Unity MCP
unreachable), and the WS4 wiring backlog (AbilityZone prefab +
`PrefabRegistrySO.AbilityZone`, `_botLoadouts`) means Root Egg / Feather Trap /
bot-ability behaviour isn't observable in solo yet anyway. Run the WS1/WS2
acceptance passes (pacing to 70, Peck TTK 3–4 casts, no self-root, death drop
×5) after WS4 wiring.

---

## What works (Phases 1–9 complete + Phase 10 complete + DCBA polish + v0.3.1 fixes + Phase R Part A + Phase R Part B)

### Core loop
- 4 classes (Warrior / Speedy / Fatty / Assassin) — selectable in Bootstrap menu.
  Each class has a named passive: Warrior=Tough, Speedy=Slippery, Fatty=Immovable, Assassin=Combo.
- Movement: keyboard (WASD) + touch (joystick). `CompositeInputProvider` ORs both.
  Keys: Q = Ability1, E = Ability2, R = Ability3 (Assassin/Combo only).
- **No basic attack** (v0.3). All combat is ability-driven.
  HP, hit reaction, 5-sec death stun still fully networked.
- Food collect from piles → carry → deposit at base.
  Pile slow: standing on a pile applies a 0.80× speed penalty (GDD §6.2).
  Collision slow: brushing another chicken applies a 0.75× speed penalty (GDD §6.1).
- Food drop on death; pickup-on-overlap.
- **13 abilities in the global pool** (all classes can equip any):
  Speed Burst, Egg Shell, Flying Peck (fka Roll & Trample), Invisibility,
  Spine Coat (now also knockbacks attacker), Turtle Mode, Sneaky Steal, Doppelganger.
  **New in Part B:** Cluck Shock, Peck, Roll & Push, Feather Trap, Feather Aura, Root Egg.
- 2 ability slots for all classes; 3 slots for Assassin (Combo passive gates slot 2).
- Global ability pool via `AbilityRegistrySO` — no per-class restrictions.
- All 4 control states now exercised by real abilities:
  - Knockback: Peck, Roll & Push, Spine Coat reflect
  - Root: Root Egg zone
  - Slow: Feather Trap zone, Feather Aura broadcast
  - Speed boost: Speed Burst, Roll & Push (caster-side)
- `AbilityCategory` and `BotRole` authored on every AbilityBaseSO subclass.

### DCBA polish (code complete — prefab wiring VERIFIED DONE 2026-07-20)
- **D — Dead visual states**: `ChickenVisuals` greys out + goes semi-transparent (0.40 alpha) when `IsStunned`. `ChickenNameplate` shows red "☠" while dead; restores the normal label on respawn.
- **C — Screen shake**: `MatchCamera.Instance.ApplyShake()` called on HP decrease (0.12 mag / 0.25s) and on death (0.35 mag / 0.45s). Linear decay, y-axis damped 0.3×. Only fires on `HasInputAuthority` (local chicken).
- **B — Match stats**: New `ChickenMatchStats` NetworkBehaviour (`[Networked] Kills` + `FoodDeposited`). `ChickenCombat.CreditKillToAttacker()` credits kills via RPC. `ChickenCargo.TryDepositAtNearbyBase()` records deposits. `GameManager.RestartMatch()` resets stats. Match-end overlay shows `food | kills` per player. ~~Maestro: add `ChickenMatchStats` component to Chicken prefab.~~ **DONE** — verified present on `Chicken.prefab` via MCP component dump, 2026-07-20.
- **A — AI bots (solo mode)**: `ChickenController.IsBot` [Networked] + `BotTick()`. `BotController` NetworkBehaviour (FSM: **Idle / CollectFood / ReturnToBase / Flee / Hunt**; throttled Think @ 0.3s). Phase R-Bot: 5-tier decision priority, `FindNearestRival` perception, `ReactWithAbility()` role-preference dispatch (Defense→Escape→Control on Flee; Steal→Offense→Control on Hunt), per-class personality (`ApplyClassPersonality()`). `MatchBootstrapper._soloBotsToSpawn = 3`; bots roll a random eligible loadout from the `_botLoadouts` preset pool (BOT-3, `TryPickBotLoadout` — class restrictions are bot-only flavor). ~~Maestro: add `BotController` component to Chicken prefab + author the `_botLoadouts` preset rows.~~ **DONE** — verified 2026-07-20: exactly one `BotController` on `Chicken.prefab` (no C2 duplicate), and all six `_botLoadouts` presets (Bruiser/Skirmisher/Tank/Trickster/Thief/Trapper) intact with live ability GUIDs in `Assets/_Game/Scenes/Game.unity`.

### Match lifecycle
- `GameManager` state machine: `WaitingForPlayers` → `Active` → `Ended` → restart.
- Host-controlled match start (lobby with "START MATCH" button for master client).
- Intro countdown ("3, 2, 1, GO!") before play begins each round.
- Win condition: first to `MatchConfigSO.FoodTargetToWin` OR most food when timer expires.
- Match restart loop: bases zeroed, piles refilled, pickups despawned, chickens reset + teleported to their corners.

### Networking
- Photon Fusion 2, Shared Mode. Solo mode = single-player Fusion runner.
- Photon Cloud relay already enables internet play (not LAN-only).
- Bootstrap menu: Solo / Host / Join. Host creates a UGS Lobby → unique 6-char join code. Joiner enters code or picks from lobby browser. Code becomes the Fusion session name.
- Photon AppId configured: `PhotonAppSettings.AppIdFusion = 259bda28-…`.
- Reconnection: `OnShutdown` → "SESSION ENDED" overlay → auto-return to Bootstrap.
- Connect / Disconnect / ConnectRequest / ConnectFailed callbacks all log explicitly.

### UGS (Phase 10 — code complete, pending Editor setup)
- `UGSService` (Auth + Lobby) bound in `ProjectInstaller` via `#if UGS_DISABLED` guard.
- `NullUGSService` used when `UGS_DISABLED` is defined (demo/offline fallback → "cluck-lan").
- Host: `CreateLobbyAsync` → join code displayed in Bootstrap + MatchHud lobby panel.
- Join: `JoinLobbyByCodeAsync` (type code) or `QueryLobbiesAsync` (browse list).
- Join code = Fusion session name — one code serves both UGS and Photon matchmaking.
- Lobby heartbeat (15s) runs automatically while host is in-session; stops on `LeaveLobbyAsync`.
- **Dashboard link done** (2026-06-11) — see "Project reorganization" session entry below.

### UI (Phase 10 visual redesign — Clash Royale/Supercell warm palette)
- **Design tokens** (ART.md §6, `cluckwars-tokens-v2`): panel `#3a2210` warm dark wood, gold `#f5c842`, green CTA `#33a332`, text `#fef5e0`. All inline in code; independent of serialised SO.
- **Player palette** updated to colorblind-safe Okabe-Ito set: Orange `#E8751A`, Blue `#1A7FC4`, Pink `#C4286F`, Teal `#0D9E7A`.
- **Bootstrap menu**: full-screen `#0e0804` background, warm wood panel, "CLUCK WARS" title in gold, section labels in gold accent. Keyboard shortcuts (1-4, S/H/J, SPACE). UGS lobby browser with scrollable list.
  - **Class stat cards** (Phase 11): flat class buttons replaced with tall cards showing a class-tint top strip, bold name, SPD/HP/CGO stat bars (normalized across all 4 classes from `ChickenClassRegistrySO`; falls back to design-time percentages when registry not bound), and ability-pool hint. Entire card is a `Button`.
  - **Ability slot picker** (B3): "ABILITIES" section replaced by a slot-selector row (Slot 1 / Slot 2 / Slot 3★) + scrollable ability grid grouped by `AbilityCategory` (Damage/Control/Defense/Utility), with cooldown tier badge (Short/Medium/Long). Click a card to equip it in the selected slot. Dedup: equipping an ability already in another slot swaps them. Slot 3 visible only for Assassin.
- **MatchHud** (UGUI): ranked leaderboard top-left (4 rows sorted live by food score, with player-color dot + progress bar + score). Timer badge top-right in gold. HP + cargo bars bottom-left above joystick. Centered overlays: lobby (with green Start button), match-end (ranked results), session-end, intro countdown (gold "3, 2, 1, GO!").
- **TouchControlsHud** (B4): joystick + 3 ability buttons. Attack button removed (v0.3); former attack position is now Ability3 (R key / Assassin slot). Ability tint = equipped `AbilityBaseSO.AccentColor`. Cooldown radial fill for all 3 slots. **Buttons grey out (alpha 0.45) while on cooldown** — v0.3 §10 hard UI requirement.
- **DebugHud** (F1 toggle): FPS, network state, GameManager state, local chicken stats, base ownership, pickup count.

### v0.3.1 — Debug logging, deposit fix, cargo feedback, base tinting

- **Debug logging**: `BotController`, `ChickenCombat`, `AbilityController`, `ChickenCargo`, `GameManager` fully instrumented. Bot FSM logs every state transition (Idle/CollectFood/ReturnToBase) with cargo fraction.
- **Deposit fix**: `GameManager.AssignBasesToPlayers` now uses nearest-position matching — fixes the 75% base-ownership failure caused by `MatchBootstrapper`'s Fisher-Yates corner shuffle vs. the old `PlayerId % 4` corner selection. `ChickenCargo.FindNearestBaseInRange` removed `Physics.OverlapSphere` dependency — uses `FindObjectsByType<PlayerBase>` with a 1.5 s cache; `PlayerBase` prefab no longer needs a trigger collider.
- **Cargo feedback**: `MatchHud` cargo bar shifts gold→orange→red, shows "FULL → RETURN TO BASE!" label at capacity. `ChickenNameplate` adds a world-space cargo line (`3/10`, orange ≥70%, red "■ FULL!"). `ChickenVFX` adds a looping gold orbit ring (`VFX_CargoFull`) while cargo is at capacity.
- **Base tinting**: `PlayerBase.LateUpdate` polls `Owner` each frame and applies corner-indexed colors (Orange/Blue/Pink/Teal) via `MaterialPropertyBlock` + direct material fallback. Replaced a broken `ChangeDetector + Render()` approach that silently skipped locally-written `[Networked]` props in `GameMode.Single`.

### Playtest fix (2026-06-01) — food collection range (game-breaking)
- **Food collection was completely broken** (found via MCP playtest): no chicken — bot or human — could ever drain a pile, so every match ran the full 3 min and ended 0–0–0–0 on the timer. The match-end + auto-restart path handled the all-zero tie without errors, which is why it had gone unnoticed.
- **Root cause:** `ChickenCargo.FindNearestPileInRange` / `FindNearestPickupInRange` / `FindNearestBaseInRange` compared the **full 3D distance** (`sqrMagnitude`) against the tuned radius, but a chicken's pivot floats ~1 unit above pile/base pivots (capsule centre). Bots parked at their arrival distance (~1.45 horizontal) from a 1.6-radius pile, yet the 3D distance was ~1.8 → always out of range. (Deposit's generous 2.5 radius happened to absorb the ~1 u Y offset, masking the same latent bug there — which is why the v0.3.1 "deposit fix" looked fine but collection never got the same treatment.)
- **Fix:** added `HorizontalSqr(a,b)` (XZ-only squared distance) and routed all three proximity gates through it — Y no longer gates interaction. Verified live in play mode: bots immediately began draining piles, filling cargo, and depositing; leaderboard climbed to 27 / 18 / 9 within ~20 s. Clean compile, no new errors.

### Menu UI pass (2026-06-01) — lobby redesign + char-select polish
- **Match Lobby rebuilt to the landscape design** (`Design/cluckwars-overlays-v3.jsx` `CWLobbyV3L`): 300px settings rail (MATCH LOBBY ribbon, host-only INVITE CODE card with gold letter tiles + SHARE/COPY, MATCH SETTINGS card, status pill, START + BACK) and a **2×2 player-card grid**. Cards are player-colored (Okabe-Ito P1 orange / P2 blue / P3 pink / P4 teal): accent bar, baked chicken sprite, name + Pn + HOST/CPU badge, `CLASS · PASSIVE`, ability mini-hexes (dashed for empty slots), and READY/PICKING badge. Solo fills 3 CPU bots (DashFox/BrunoB/PeckNoir); Host/Join show "WAITING FOR Pn" seats. Host pre-creates the UGS lobby and populates the code tiles; COPY/SHARE write the code to the clipboard. New markup `Assets/UI/Lobby.uxml`, styles in `CluckWarsTheme.uss` (`.cw-lobby-*`, `.cw-player-*`, `.cw-code-tile`, `.cw-status-*`), data wiring in `MenuUiController` (`BuildPlayerGrid`/`MakeLobbyCard`/`MakeMiniHex`/`SetCodeTiles`/`UpdateLobbyStatus`).
- **Character Select polish**: selected class chip now carries a faint class-color wash (not just a tinted border); equipped ability cards show a numbered slot badge (1/2/3) tinted to the ability accent — both per design `CWCharacterSelectV3L`. Softened the shared Gloss sheen on lobby rail cards so they read as dark surfaces instead of a bright grey band.
- Verified live (play mode, MCP screenshots): Solo lobby renders the 2×2 grid with correct per-class data; Assassin char-select shows ★S3 + numbered badges; no runtime exceptions.

### On-device fix (2026-06-01) — menu UI overflowed on the phone (PanelSettings scale mode)
- **Symptom:** on a Pixel 9 (real-device test), the menu UI rendered ~2.6× too large — Character Select's whole right column (ability grid + READY) was pushed off-screen, unusable. In the Editor at the same 2424×1080 resolution it looked perfect, which isolated it to **scaling, not layout**.
- **Root cause:** `Assets/Resources/PanelSettings.asset` had `m_ScaleMode: 1` = **ConstantPhysicalSize**, which scales the UI by **screen DPI** (Editor ≈96 dpi → ×1.0; Pixel 9 ≈420 dpi → ×~2.6). The `m_ReferenceResolution 1920×1080` + `m_Match 0.5` were set but **ignored** in that mode.
- **Fix:** `m_ScaleMode: 2` = **ScaleWithScreenSize** → UI now scales by resolution, so the phone renders like the Editor at the same resolution. Verified in-Editor at 2424×1080 (Pixel 9 landscape): Character Select and Lobby both fit fully. **Requires an APK rebuild to verify on device** (PanelSettings is baked into the player build).
- Tooling note: a co-op test skill was added at `.claude/skills/coop-test/SKILL.md` (`/coop-test`) for PC-Editor + Android-phone Photon testing. Driving the phone menu via `adb input tap` is unreliable (landscape app on a portrait `ROTATION_0` display → coordinate-space mismatch); have a human do phone-side taps, or drive only single gestures (joystick swipes).

### Map / camera
- `MapGenerator`: procedural plane + 4 invisible boundary walls + 4 corner bases + 1 large center pile + N small piles on a jittered ring. All master-spawned.
- Spawn points coincide with base positions (`Vector3.Lerp(corner, origin, 0.15)`); chickens spawn at their base.
- `MatchCamera`: orthographic isometric (45° yaw + 30° pitch), smooth-follows the local chicken with configurable `_followSmoothTime` (default 0.15s) and `_orthoSize` (default 8 — closer than ART.md §2's full-map fixed view).

### Registries (consolidated assets)
- `PrefabRegistrySO`: Chicken, Doppelganger, FoodPile, FoodPickup, PlayerBase, GameManager.
- `AudioRegistrySO`: Combat / Cargo / Ability / Match / Music clip refs.
- `ColorSchemeSO`: HUD palette, food-pile states, button colors, cooldown dim.
- `ChickenClassRegistrySO`: per-class stats + tint.

All bound app-wide in `ProjectInstaller`. Empty asset slots bind a runtime-empty instance with defaults so consumers never crash.

### Editor tooling
- `Cluck Wars / Build / Windows` (`Ctrl+Shift+W`) — `StandaloneWindows64`, output `Builds/Windows/CluckWars.exe`.
- `Cluck Wars / Build / Android` (`Ctrl+Shift+A`) — IL2CPP + ARM64 + minSdk 24, `Builds/Android/CluckWars-<version>.apk`.
- `Cluck Wars / Build / Windows + Android` (`Ctrl+Shift+B`) — sequential.
- `Cluck Wars / Build / Reveal Builds Folder`.
- `Cluck Wars / Balance / Balance Editor` — Editor window: editable table of all 4 `ChickenStatsSO` assets (HP / Spd / Turn / Cap / Rate — Attack fields removed in v0.3) + all 8 `AbilityBaseSO` assets (Duration / Cooldown / AccentColor). "Save All ★" flushes dirty assets. Auto-discovers assets — no list to maintain.
- **F2 in-game toggle** in `DebugHud` — runtime Balance panel (right side of screen): class stats table from `ChickenClassRegistrySO` + local chicken's equipped ability timings (Duration / Cooldown, active slot indicator).
- **MemPalace integration**: Local AI memory system installed in `.venv`. Configured with `mempalace.yaml`, `entities.json`, and `C:\Users\MARCO\.mempalace\identity.txt`. Mined 111 files including gitignored ones (like `.claude/skills/*/SKILL.md`) using `.venv\Scripts\mempalace mine --include-ignored .claude .`. Run `.venv\Scripts\mempalace wake-up` to load context.

### v0.3.2 — UI v3 design pass (Design.zip)

Applied the newest design wireframes (`cluckwars-hud-v3` / `-charselect-v3` / `-ability-ref` / `-tokens-v3`) to the code-driven UGUI. ART.md replaced with the design author's richer v0.3 spec and reconciled to the v3 wireframes (no attack button, control-state overlays, ability icons). GDD §6.4/§7.2 annotated with icons + overlay note.

- **Ability icons**: `AbilityBaseSO` gained an `Icon` (emoji glyph) field + `ResolveIcon()` + per-subclass `DefaultIcon`. All 14 ability subclasses carry their design-v3 glyph (🪽⚡🐦🌀🪤💨🌱🥚🐢🦔💨👻👥🤏). Existing `.asset`s need no re-authoring — blank `Icon` falls back to the subclass default.
- **TouchControlsHud**: hex ability buttons rebuilt to design v3 — centered icon glyph + short label, top-left slot-index badge (`1`/`2`/gold `★3`), centered seconds-remaining cooldown number, accent tint from `AbilityBaseSO.AccentColor`, icon dims on cooldown. Slot 3 hidden unless an ability is equipped in slot 2 (Assassin). MOBA arc positions: 2-ability stack / 3-ability triangle. Per-slot refs refactored into an `AbilityBtn[3]` struct array.
- **MatchHud**: leaderboard rows now show ordinal rank (`1st`–`4th`); added a `★ FIRST TO N` win-target badge under the panel (N from `MatchConfigSO.FoodTargetToWin`).
- **CharacterSelectController**: ability cards prefix the icon glyph; each class card shows its passive (name + one-line desc — Tough/Slippery/Immovable/Combo). Cards row height bumped to fit.

**Real fonts shipped**: `Assets/_Game/Resources/Fonts/` now contains the actual **Lilita One** (headings/labels), **Nunito** (body/descriptions), and **Noto Emoji monochrome** (ability icon glyphs) `.ttf`s, loaded at runtime via `Resources.Load<Font>`. No OS-font dependency. `UiGfx.ChunkyFont/BodyFont/EmojiFont` resolve them (OS/built-in fallback only if the Resources load fails).

**TMP for emoji icons**: legacy `UnityEngine.UI.Text` cannot render supplementary-plane emoji (🪽 = U+1FABD, 🪤, etc.), so the **ability icon glyphs use TextMeshPro** (`UiGfx.AddIcon` builds a runtime `TMP_FontAsset` from Noto Emoji and renders the glyph, accent-tinted). A `[InitializeOnLoad]` editor script (`Editor/TmpEssentialsAutoImport.cs`) auto-imports **TMP Essential Resources** on first compile so this works without the manual `Window ▸ TextMeshPro ▸ Import…` step. All other (BMP) text stays on legacy Text with the real Lilita One / Nunito.

**Procedural chicken art**: `UiGfx.Chicken(classKey)` bakes a per-class chicken figure (gradient body, head, comb, beak, eye, legs, shadow; class silhouette + colors from design v3) into a cached sprite — shown on every class card.

**Glossy visual rebuild (`UiGfx`)**: `Assets/_Game/Scripts/UI/UiGfx.cs` bakes rounded-rect / hexagon / circle / gloss-gradient / chicken sprites **procedurally at runtime** (no imported sprite assets needed) + the spec's text drop-shadow. Applied across all three code-driven UIs:
- **CharacterSelectController**: glossy rounded wood panel + gold ribbon title, glossy gradient class cards (class-color strip + gold selection glow), glossy accent-tinted ability cards, gold/green gradient buttons, rounded input fields, glossy lobby-browser panel. Class cards now use ignored-layout `GlossyBg` children + manual selection visuals (Button transition = None, clicks bubble from the bg frame).
- **TouchControlsHud**: ability buttons are now **pointy-top hexagons** (procedural hex sprite) with hex-masked radial cooldown; joystick base/knob and slot badges are real circles; chunky font + shadows.
- **MatchHud**: rounded glossy panels (leaderboard, timer, local stats, overlays), rounded target badge + buttons, chunky font + shadows.

**Still deferred from the full design** (next steps, not blockers): on-character control-state overlays (stars/vines/motion-lines/nameplate badges — ART §6.10), match-end/lobby/intro overlay art (crown, medals, ribbons, winner chicken), and moving HP/cargo bars fully onto the world chicken (§6.3 — `ChickenNameplate` already carries the world-space cargo line). A couple of the newest emoji (🪽 wing, 🪤 trap) may show a fallback box if the bundled Noto Emoji build lacks that codepoint; everything else renders.

**Pending Maestro (optional polish)**: align each ability `.asset`'s `AccentColor` to the ART.md §3 v3 hexes if desired; import Lilita One + Nunito + an emoji sprite asset as TMP fonts to render glyphs and the glossy type.

### Juice pass — stages 2 & 3: input fix, cooldowns, aggressive bots (2026-06-13)

- **Ability buttons "not working" — root-caused + fixed (commit `54d3a75`).** Input
  was a one-frame edge (`HoldButton.WasPressedThisFrame` / keyboard) but Fusion's
  `OnInput` runs at tick rate (~30 Hz) not per render frame (~60 Hz), so presses on
  non-tick frames were silently dropped (~half of taps did nothing). Movement was fine
  (continuous). `FusionNetworkService.Update` now latches each press edge and `OnInput`
  consumes it, so no press is lost. Touch + keyboard. **Pre-existing latent bug** — only
  surfaced when a human actually tapped (scripted activation bypassed this path). User
  confirmed fixed + feels better.
- **Cooldowns trimmed ~25–35% (commit `1bcd204`)** per feedback ("a bit too high").
  Short tier now 3s (Peck/RollPush), most Medium 6–8s; Doppelganger 15→11, CluckShock
  10→7. Edited the 14 ability `.asset`s directly.
- **Aggressive bots (commit `21195cf`)**: bots only hunted *loaded* rivals → passive vs
  an empty player. Warrior/Assassin/Speedy now engage any rival inside a tighter engage
  radius (8.5/6.5/6.0) even unloaded, when not hauling; Fatty stays the farming foil.
  Verified: empty player next to Assassin → it Hunts and closes in.

- **Networked control-state VFX triggers (commit `c6e80e6`)**: control-state rings +
  knockback shockwave were solo-only (read local fields). Now `[Networked] ControlVfx
  ControlFlags` (Slowed/Rooted, set on StateAuthority each tick) + `[Networked] byte
  KnockbackEventId` (one-shot, bumped in `ApplyKnockback`) drive the VFX on every peer.
  Architecture per Maestro: **network the minimal trigger, render particles locally** —
  the gameplay effect already replicated via the networked transform. Verified solo;
  cross-device replication is automatic via `[Networked]` (validate on multi-device test).

**Next (juice plan stage 3 — design/pacing):** still open — match length, map/food
density, win-target vs the 220 food on the map, fight incentives.

### Game-feel / juice pass — stage 1 of 3 (2026-06-13)

Maestro feedback: "0 feedback in abilities, game ultra boring." Agreed the ability
feedback was too narrow (only 3 of 13 abilities) and the game felt dead. Plan
chosen: **juice first, then bots, then design.** This is the juice stage.

- **Procedural audio (commit `…ProceduralAudioBank`)**: AudioRegistry was empty →
  total silence. `ProceduralAudioBank.FillMissing` synthesises every SFX at startup
  (sine/square/saw/noise + ADSR, click-free) — cast, hit, stun, deposit/victory arps,
  pickups, match cues. Wired in `ProjectInstaller`; only null fields are filled, so
  real `.wav`s override transparently. The game now has sound everywhere it had none.
- **Control-state visuals (commit `…ControlStateVFX`)**: the biggest gap — slow/root/
  knockback produced NO on-target visual. `ControlStateVFX` (Chicken prefab) draws a
  colour-coded ground ring on any affected chicken: yellow=stun, green=root, cyan=slow
  (+ white knockback shockwave). Reads StateAuthority control-state fields (solo-correct;
  **MP needs SlowMultiplier/Rooted/ExternalDisplacement networked** — noted in class doc).
  Verified: slowed→cyan, rooted→green, unaffected→none.
- **Cast/hit-connect shake (commit `f2080dd`)**: `ChickenVFX` shakes the local camera on
  cast — light for any ability, punchy for Damage. Range-gated Damage abilities can't
  fire without a target, so a Damage cast that lands here = a confirmed hit (no extra
  networking). Pairs with the audible cast SFX + accent burst.

**Next juice-pass stages (not yet done):** (2) aggressive bots that actually pressure
you so fights happen; (3) pacing/design tuning (cooldowns, map/food density, fight
incentives) — "boring" is partly a real design issue, acknowledged with Maestro.
Also still deferred: networking the control-state fields for MP feedback parity.

### Ability range/usability feedback (2026-06-13, commit `b86da7e`)

Maestro: targeted abilities were "super confusing" — no visible reach, no signal
for when a press would do anything. Added a layered feedback model:

- `AbilityBaseSO` gained `IndicatorRange` / `RequiresEnemyInRange` / `IsUsable(caster)`
  + a `HasEnemyInRange` helper. **Peck**, **Cluck Shock**, **Sneaky Steal** override
  them (Steal additionally requires the target to be carrying cargo).
- `AbilityController.TryActivate` now refuses to fire a range-gated ability with no
  valid target — the cooldown isn't burned on a guaranteed whiff.
- `TouchControlsHud` ability buttons have **three states**: accent+dimmed on cooldown,
  desaturated grey when ready-but-no-target, full accent when actually usable.
- New `AbilityRangeIndicator` (on the Chicken prefab): a local on-ground **range ring**
  that's faint when no target is in reach and **brightens + thickens** the instant an
  enemy enters, plus an expanding **cast flash** at the ability's true radius when it
  fires. Local VFX only (no RPCs), same `ActiveSlot`-poll pattern as `ChickenVFX`.
- Verified live in solo: ring + both buttons grey with no enemy near; ring turns gold
  and buttons colour (PCK red, CSK yellow) when a bot is inside range. `IsUsable`
  confirmed `False`@far / `True`@1.4u.

> **Tooling gotcha (next agent, read this):** a new `.cs` written to disk *while the
> Unity Editor was busy/MCP-disconnected* imported with a `MonoImporter` + `.meta` but
> was **silently excluded from Assembly-CSharp's source list** — `assets-refresh`,
> `ImportAsset(ForceUpdate)`, deleting the `.meta`, and `RequestScriptCompilation` all
> failed to add it (type stayed MISSING, `scriptCompilationFailed=False`). Diagnosis:
> `CompilationPipeline.GetAssemblies()` → `Assembly-CSharp.sourceFiles` didn't contain
> the path. Fix that worked: `AssetDatabase.DeleteAsset(path)` then **recreate the file
> through Unity's own `script-update-or-create` tool** (param keys: `filePath` +
> `content`) so Unity registers it cleanly. Prefer creating new scripts via that tool
> rather than the raw Write tool when the editor may be mid-reload.

### Solo-first polish pass (2026-06-12) — scoring fix, GDD map, bot AI, placeholder models

Direction set by Maestro: perfect solo mode before returning to multiplayer.

- **Solo scoring fixed (commit `e03b106`) — bots are real competitors now.**
  Root cause: bots share `[Player:None]` input authority, so they deposited at *any*
  unowned base (pooled, misattributed scores) and both win checks skipped
  non-real-player bases — bots could never win, so solo matches carried no balance
  signal. Fix: `[Networked] int HomeCornerIndex` on `ChickenController` (stamped at
  spawn for humans + bots), corner-gated deposits, `PlayerBase.BotClaimed` +
  `IsClaimed`, bot-inclusive win checks, `GameManager.WinnerCorner`, corner-true
  restart teleports (the old PlayerId-modulo mapping ignored the corner shuffle).
  Identity unified on corner numbers (P1–P4 + "(CPU)") across leaderboard,
  nameplates, base tints, and the winner banner. Verified live end-to-end.
- **Map now builds the GDD §3 layout (commit `4fc3036`)**: center pile (60) + 4
  personal islands (15, on each base→center line) + 4 contested islands (25,
  between adjacent corners), positions jittered per match. Replaces the old
  center-80 + ring-of-4×30. Total food 220.
- **Bot AI (same commit)**: BOT-8 hysteresis (state exit radii ×1.35), Hunt re-scans
  for a *loaded* rival when the nearest is empty, bots perceive ground pickups
  (scoop death-drops instead of walking off), contest-pile Control cast range-gated.
- **Placeholder models (commit `1f419b9`)**: `PlaceholderMeshFactory` +
  `PlaceholderModel` swap meshes at Awake — chunky chicken (GDD §4 silhouette),
  grain-mound piles, nest-with-eggs bases. Tints/scale feedback/colliders untouched.
  Remove the component per-prefab when real art lands.
- **Log floor raised**: `ProjectContext` `_logMinLevel` Verbose → Debug (per-tick
  cargo Verbose spam filled the entire console buffer and masked Info diagnostics).
- **Still open in the solo track**: collision/zone polish verification (BUG: none
  observed — needs an ability-heavy play session), Editor/runtime balance pass with
  the new map totals, ground/visual treatment for the arena (bare grey plane).

### Project reorganization (2026-06-11) — UI consolidation, BUG-4 fix, test infra

- **UI consolidated on UI Toolkit (Path B of `docs/UI_HANDOFF.md` — now marked RESOLVED).**
  The Bootstrap menu is solely `MenuUI` (`UIDocument` + `MenuUiController`) + `Assets/UI/*.uxml`
  + `CluckWarsTheme.uss`. Deleted the failed atomic-prefab experiment: inactive `MenuCanvas`
  removed from Bootstrap.unity, `CharacterSelectController` component removed from the
  `Bootstrap` GO, 6 dead UI scripts (`CharacterSelectController`, 5 `Ui*View`), 5 one-shot
  editor scripts (`UiPrefabBuilder`/`2`, `WireMenuScene`, `FixPrefabsAndCanvas`, `MenuUiWiring`),
  and 5 broken prefabs in `Assets/_Game/Prefabs/UI/`. `UiGfx`/`SDFImageEffect`/SDF shader kept —
  the in-game HUD still uses them. **Verified live**: clean compile (0 errors), MainMenu +
  Character Select render the v3 design correctly in play mode (MCP screenshots).
  New rule in `docs/CONVENTIONS.md` § UI rules: menu UI is UXML/USS only; never procedural UGUI.
- **BUG-4 FIXED + verified**: removed `UGS_DISABLED` from Standalone scripting defines —
  all platforms now bind the real `UGSService`. Verified in Editor play mode:
  `IUGSService` resolves to `UGSService`, `InitializeAsync` + `SignInAnonymouslyAsync` succeed
  (project IS Dashboard-linked). The fixed `cluck-lan` session is gone; hosts always get a
  real lobby code. Editor↔Android both-HOST mismatch eliminated.
  **Windows EXE must be rebuilt** (`Ctrl+Shift+W`) to pick this up.
- **Test infra**: `tools/run-clients.ps1` launches N windowed Windows clients with per-client
  logs (`Builds/Windows/logs/clientN.log`) — the standard multiplayer loop (emulators remain
  dead). TESTING.md updated (launcher + real-UGS multiplayer flow).
- **Repo hygiene**: root scratch files purged + gitignored (`args*.json`, `*_output.txt`,
  `scratch/`, `.agent/`, `*.cs.bak`), `Design/` wireframes now tracked,
  `UI_HANDOFF.md` moved to `docs/`.

---

## Outstanding before next test session

**Verified against live code/assets 2026-07-20; housekeeping pass same day closed
3 of the 4 items found in that verification** (Doppelganger fix committed `ece94b1`,
Assassin slot-3 assigned `183e421`, dead duplicate prefab removed `4ba742d`). One
real item remains:

1. **Run the networking editor-verification checklist** — see
   `docs/HANDOFF-NETWORKING-2026-07.md` bottom section. Stages A–K are code-complete
   and committed, but the checklist itself (2-client remote-movement, 3-client
   host-quit, intro button-mash, bot pacing re-measure) has never been executed.
   This is the actual gate before scheduling a multi-client test session.

Optional / low-priority:
- **ColorScheme.asset**: hit "Reset" in Inspector for Phase 10 warm palette on `TouchControlsHud`.
- Fill `AudioRegistry` clips (currently silent → procedural audio bank fallback covers it).
- Human feel-pass (from the improvement-plan closeout): deposit interception window,
  banner readability, observe the *Restock* comeback event at least once, sanity-check
  kill-bounty generosity.

### Pending agents (code)
- Phase R Part A + Part B: **complete** (code + assets, verified). See ROADMAP.md § Phase R.
- Phase R-Bot: **complete**, including BOT-3 randomized loadout — 6 presets authored
  in `Game.unity` (`_botLoadouts`: Bruiser/Skirmisher/Tank/Trickster/Thief/Trapper).
- `ISessionSelectionService` carries `Ability0`/`Ability1`/`Ability2`; `MatchBootstrapper`
  calls `AbilityController.SetSlots(slot0, slot1, slot2)` in `onBeforeSpawned`.

---

## Known bugs / open questions (need device testing)

1. ~~**Join case-sensitivity**~~ **FIXED (2026-06-03)** — `NullUGSService.JoinLobbyByCodeAsync` was uppercasing the join code to "CLUCK-LAN" while host used lowercase "cluck-lan". Photon room names are case-sensitive so the two clients never met. Fix: removed `.ToUpper()` from `JoinLobbyByCodeAsync` — both sides now use the code verbatim (lowercase).
2. ~~**RestartMatch Y=0 fall-through**~~ **FIXED (2026-06-04, commit d69fad3)** — `GameManager.RestartMatch()` called `RPC_TeleportTo(spawnPoints[i])` with raw Y=0 positions. `MatchBootstrapper` initial spawn adds `+0.05f Y` jitter; restart did not. On Android (IL2CPP real device) the chicken clipped into the floor mesh and fell infinitely on every round restart. Fix: added `Vector3.up * 0.05f` to both real-player and bot teleport targets in `RestartMatch()`.
3. ~~**ChickenCargo 3D distance**~~ **FIXED (2026-06-04, commit 61c46d8)** — See "Playtest fix" above. Previously `FindNearestPileInRange` used a 3D `sqrMagnitude` check, but the code was duplicated in the original commit without the XZ-only fix being applied to all three proximity methods. All three now use `HorizontalSqr()`.
4. ~~**UGS mismatch: Android real UGSService vs Editor NullUGSService**~~ **FIXED (2026-06-11)** — removed `UGS_DISABLED` from Standalone defines; all platforms use the real `UGSService`. Verified in Editor play mode (init + anonymous sign-in OK). Rebuild the Windows EXE to pick it up.
5. **Third player can't connect** (reported 2026-05-08). **Partially retested 2026-06-04** — 2-player session confirmed working. 3-player test not yet run this session.
6. **Solo-on-Android movement** (reported 2026-05-08). Not explicitly retested this session.

---

## Deferred work — bundled for the dedicated test session

All require real-device or playtest data; queued so they don't get done piecemeal.

- Network desync hunting (cross-device LAN).
- On-device FPS / draw-call / memory profiling.
- AnimatorController state authoring — **state machine needs update** (replace `Attack` trigger with `AbilityCast` trigger per Phase R A10). States: Idle/Walk/AbilityCast/Hit/Stunned. Needs `.anim` clip assets once artwork is recorded/imported.
- VFX particle systems — **code complete** (`ChickenVFX.cs`: hit sparks, death burst, stun orbit, deposit gold shower, **ability accent burst**). `VFX_Ability` PS: 16-particle sphere, tinted dynamically from `AbilityBaseSO.AccentColor` at activation, floats upward. Maestro: add `ChickenVFX` component to Chicken prefab.
- Audio clip recording / mixing.
- Balance pass (food rates, ability cooldowns, attack damage, HP).
- Mobile layout fine-tune for actual phone aspects.
- `MatchCamera._orthoSize` / `_followSmoothTime` final tuning on device.

---

## Testing strategy (updated 2026-06-04)

**Android x86_64 emulators are not viable** for Unity 6 URP on this machine (Hyper-V blocks
every GPU mode that supports ES 3.1+). See `docs/TESTING.md` § Known gotchas for the full
failure matrix.

**Co-op test completed 2026-06-04 — Editor + Pixel 9:**
- Solo mode (Editor): ✅ 4 chickens, bots, food loop, zero errors.
- 2-client multiplayer: ✅ Editor joined Pixel 9's real UGS session (`PNDMWK`) via JOIN-by-code flow. 2 chickens confirmed in same Photon room (`players=2`).
- Join-case fix (508f6e6): ✅ `JoinLobbyByCodeAsync("PNDMWK")` returned verbatim → correct session joined.
- Round restart: 🐛 Fixed (d69fad3) — Y=0 teleport caused Android fall-through. Now +0.05f Y.
- Food collection: ✅ Cargo draining confirmed in both solo and 2-player.
- **Key discovery:** Android APK uses real `UGSService` (Dashboard linked); Editor uses `NullUGSService`. Both-HOST fails. Connect via JOIN-by-code instead. See bug #4 above.

**Next test priorities:**
1. Rebuild Android APK (to pick up d69fad3 + 61c46d8 fixes), retest round restart on Pixel 9.
2. Test 3-player connect (BUG-5).
3. Add `UGS_DISABLED` to Android build defines OR fully enable real UGS on all platforms.

**Infrastructure:**
- ADB v40/v41 war resolved: SDK platform-tools ADB replaced with v41 copy.
- `cluck_emu2` AVD created but not useful (Hyper-V + ES 3.1+ conflict).

---

## Session 2026-07-10 — Improvement Plan (IP0 to IP8) Complete

Applied the full gameplay and system improvement plan (source doc removed after completion) across all nine workstreams:

- **IP0: Quick correctness + identity fixes:**
  - Corrected spelling of `Speedy` class display name.
  - Implemented deterministic tie-breaker in `GameManager.EndOnTimerExpiry` (highest food, then kills, then lowest base corner index).
  - Renamed Warrior passive display from "Tough" to "Mighty" (+25% outgoing ability damage).
- **IP1: Timed deposit:**
  - Converted instant deposits to rate-based deposits of 6 food/sec.
  - Added visual HUD `DEPOSITING...` indicator state.
  - Latched bot `ReturnToBase` behavior until cargo is empty.
- **IP2: Final-minute comeback events:**
  - Rolled a random comeback event at T-60s remaining:
    - **Golden Pile:** Spawns 25-food pile near center.
    - **Underdog Surge:** Buffs last-place player's movement speed and collection rate.
    - **Leader Bounty:** Marks current leader with a nameplate star ("★") and drops +8 food on death.
    - **Restock:** Refills all active piles by +10 food.
  - Polled event state in `MatchHud` to display centered alert banner and small persistent label, and play audio cue locally.
- **IP3: Kill bounty:**
  - Any non-decoy death spawns +5 food pickups between victim and killer (60% killer bias).
- **IP4: Economy retune:**
  - Raised default match win target from 70 to 110 food.
- **IP5: Assassin rescue:**
  - Tuned Assassin stats: Move Speed 8 -> 9, Cargo Capacity 5 -> 8.
  - Tuned Sneaky Steal: Cooldown 6 -> 5, Steal Amount 4 -> 6.
- **IP6: Noise abilities duration:**
  - Bumped Invisibility duration from 2 to 4 seconds.
- **IP7: KPI instrumentation:**
  - Added automatic tracking of pickups spawned and collected.
  - Logs a structured, grep-able `MatchSummary` block on state authority at match end containing length, winner, active event, player kills/deposits, and pickup counts.
- **IP8: Documentation sync:**
  - Synchronized GDD, STATE, and ROADMAP docs.

**Verification Status:**
- Fully compile-verified locally via `dotnet build` with zero errors.
- **Play-mode verified 2026-07-11** (solo bot matches driven via Unity MCP, Editor play mode; 3 full matches, zero errors):
  - **IP1 deposit drain:** "Deposited complete" logs fire from the per-tick path; base totals climb gradually; bots complete full deposits. No Zenject exception on chicken spawn (IP-fix1 confirmed live).
  - **Events — 3 of 4 observed** (random roll, one per match): *UnderdogSurge* applied to the true last-place chicken (corner 0, food 0); *LeaderBounty* marked the true leader (corner 2, food 103); *GoldenPile* spawned at (-5.7, 0, 1.7) with 25 food, first-candidate placement, no overlap warning. *Restock* not yet rolled — verify when it comes up naturally or force via a debug default.
  - **HUD:** persistent event label renders beside the timer; end-of-match overlay + auto-restart loop work; "FIRST TO 110" target displayed (IP4).
  - **IP4 pacing:** all 3 matches ended by reaching 110 before timer expiry. Matches 1–2 ended ~120–135 s (shortly after the T-60 event; exact lengths lost to the pre-IP-fix6 logging bug), match 3 measured 165.8 s. Winner totals 110.1 / 110.3 / 110.5. Within or marginally above the 100–160 s design band — no retune needed, but it sits at the slow edge; revisit after the human feel pass.
  - **IP3/IP5 signal:** hunter bots posted 9–14 kills per match and an Assassin bot won match 3 (110.5 food, 14 kills) — fighting now pays, possibly generously; watch kill-farming in the feel pass.
  - **Two new defects found by the summary instrumentation, fixed and re-verified:** IP-fix6 (Match Length always logged 180.0 — `TimeRemaining` reads 0 once `State` leaves Active; elapsed now captured at `EndMatch` entry) and IP-fix7 (Chicken.prefab carried a duplicate `ChickenMatchStats` component — pre-existing authoring slip — producing ghost zero rows in the summary and risking a wrong tie-breaker kill count; removed from the prefab, variant re-baked, plus a primary-component guard in code).
- **Pending Maestro:** human feel pass (deposit interception window, banner readability on device), the *Restock* event observation, kill-bounty generosity check, and the usual Android device smoke test.

### Code-Review Follow-up Fixes

Applied and committed four sequential fixes on `develop` based on code-review feedback:
1. **IP-fix1:** Updated self-injection in `ChickenCargo.Spawned()` to search `SceneContext` first before falling back to `ProjectContext.Instance`, preventing Zenject unresolved-dependency exceptions for runtime-spawned chickens (which need `MatchConfigSO` bound only in scene scope).
2. **IP-fix2:** Stored the spawned golden pile `NetworkObject` in a private field `_eventPile` in `GameManager` and despawned it upon `RestartMatch()` (if still valid) to prevent golden piles from persisting and multiplying across matches.
3. **IP-fix3:** Added rejection sampling (up to 8 candidate positions) in `SpawnGoldenPile()` using `Physics.CheckSphere` to prevent the golden pile from spawning inside interior walls, bases, or other piles.
4. **IP-fix4:** Cleaned up logging tags in `TriggerFinalMinuteEvent()` by removing the `[MatchSummary]` prefix to preserve the rule that `[MatchSummary]` is printed exactly once per match.
5. **IP-fix5:** Corrected the IP-fix3 overlap sphere — at `y=0.6, r=1.0` it dipped below the ground plane and rejected every candidate; raised to `y=0.8, r=0.7` so only walls/blockers/bases reject a spot.


---

## Recent commits (most recent first)

```
126ee4b Docs: add Antigravity CLI (agy) guide
e8c326c Chore: update packages and NuGet DLLs
b5ede4a UI v3: SDF shader system, atomic view components, UXML + Bootstrap wiring
61c46d8 Fix: ChickenCargo proximity checks use XZ distance instead of 3D
d69fad3 Fix: RestartMatch teleports chicken to Y=0 causing Android fall-through
5d67dd0 Docs: record emulator failure matrix + pivot to Windows-first testing
f53aaef Docs: update STATE.md recent commits after co-op test session fixes
508f6e6 Fix: NullUGSService join case bug + build menu restore-target + test docs
0772810 Part B — B3/B4/B5: bot AI, ability grid UI, cooldown grey-out
c3f70c9 Part B — B2: new ability SOs + SpineCoat knockback
b120170 Part B — B1: interaction primitives (knockback, root, placed zones)
578a2ce Phase R Part A: v0.3 parity refactor
7fe855e Debug logging, deposit fix, cargo feedback, base tinting  ← v0.3.1-alpha
1aa3b93 Fix: multiple chickens spawning at same base
540797a Visuals: per-class scale applied at spawn
90a071f Balance: faster movement + closer camera (test feedback)
ca39dfb Spawn: random starting edge per session
312f511 Build menu                                           ← v0.3.0-alpha
7ee1742 Phase 9 wiring                                       ← v0.2.0-alpha
```

`git log --oneline -20` for more.

---

## 🐛 Fixed — game rendering all-pink (Hidden/InternalErrorShader) (2026-09-15)

**Root cause:** `Assets/Settings/Mobile_RPAsset.asset` (the URP Render Pipeline Asset for
the "Mobile" quality tier) was silently zeroed out — same byte count (4650), every byte
`0x00` — in commit `22642fe` ("Add iOS build & refactor keyboard input + textures",
2026-08-17), whose message notes "Update URP/project graphics settings binaries" among a
batch of texture-importer changes. The corruption has sat committed on every branch since;
it went unnoticed because the Editor defaults to the "PC" quality tier
(`QualitySettings.m_CurrentQuality: 1`), so nothing surfaced it until someone switched the
Quality dropdown to Mobile (or ran an Android build) — at which point
`QualitySettings.renderPipeline` resolved to null for that tier, Unity fell back to the
Built-in Render Pipeline, and every URP material on screen rendered
`Hidden/InternalErrorShader` (solid pink). All 27 gameplay materials and every shader
reference were verified intact (guid `933532a4fcc9baf4fa0491de14d08ed7` = URP's
`Shaders/Lit.shader`, correctly resolved in `Library/PackageCache`) — this was purely a
corrupted pipeline asset, not a broken material or shader reference.

**Fix:** restored `Mobile_RPAsset.asset` byte-for-byte from the last known-good commit
(`82b675a`, immediately before the corruption), verified its referenced renderer data
(`Mobile_Renderer.asset`, guid `65bc7dbf…`) still exists on disk.

**Guardrail added:** `ProjectConfigTests.EveryQualityLevel_ResolvesToANonNullRenderPipelineAsset`
(`Assets/_Game/Scripts/Editor/Tests/ProjectConfigTests.cs`) iterates every declared Quality
Level, switches to it, and asserts `QualitySettings.renderPipeline` is non-null and is a
real `RenderPipelineAsset` instance — this is the check the existing
`EveryGameMaterial_UsesAUrpShader` test could not provide, since it only inspects material
shader assignments (which were never touched) and not the pipeline asset resolving them.
See `docs/CONVENTIONS.md` ▸ Footguns for the recurring-pattern note (this project has now
had URP/ProjectSettings assets self-corrupt or drift twice — see commit `9a0b965`).

---

## Branch / push status

- All work on `develop`.
- `main` has not been merged since project start (per Maestro's decision — wait for stable test pass before promoting).
- `develop` and `v0.3.1-alpha` pushed to origin. Branch is clean.
