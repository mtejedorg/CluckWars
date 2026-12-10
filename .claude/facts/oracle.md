# Oracle facts: Cluck Wars

Role split: `mechanics-designer` shapes rules, `senior-dev` builds, this role measures.

## Tooling
- Solver: `Assets/_Game/Scripts/Balance/` (`OracleRunner`, `OracleSweep`, `OracleSolver`,
  `FarmSim`); result is seconds to the goal.
- Match simulator: `MatchSim`, `MatchCombat`, `MatchSight`, `MatchRunner`, `MatchReport`,
  `MatchStats`, `MatchSweep`, `MatchWhatIf`, `OracleRoster`. Populations: P0 `ScriptedPolicy`
  (transcription of the game bot, guarded against drift), P1 `UtilityPolicy` (strong player),
  mixed.
- Entry points: menus `Cluck Wars/Balance/Oracle/`, batch methods in
  `Assets/_Game/Scripts/Editor/OracleMenu.cs`; commands in `docs/TESTING.md` (rows "Match report",
  "Match what-if", "Match sensitivity", "Solve"). Outputs in `Captures/oracle/`, not committed.
- What-if: JSON of named schema-1 balance deltas (`assets`, `kits`), read by
  `OracleMenu.MatchWhatIfBatch -oracleWhatIf <file>`; same seeds for baseline and scenarios.
- Shipped values: `Assets/_Game/Data/**/*.asset`; never quote from memory, the GDD or an old
  report (CODE-DESIGN-03).
- Specs with measured history: `docs/superpowers/specs/` (match simulator design, loot mark,
  Warrior identity). Past decisions: ask `librarian`.

## Running
- One Unity instance at a time; check none is running first. Never `-executeMethod` without
  `-quit`. Tests run WITH graphics. Check the log for a compile failure. Runs over two minutes go
  in the background.

## Reading results
- Fair share 25 %. Report P0 / P1 / mixed together; a kit whose three numbers differ by more than
  about 10 points is policy-sensitive (a finding about the players, not yet the kit).
- Quote the report's margin. Read food foraged, stolen, lost, banked, trips home, casts, time
  stunned before win rate. Report any other kit that moved more than 5 points.
- Lessons: a cliff at one value is usually a bot threshold (Thief at capacity 20, Warrior banking
  at 85 % of capacity); a kit winning more with its income ability removed is a policy or base
  problem; P0 identical across a grid means the bot never used the thing swept; the simulator is
  uncalibrated against real matches.

## Pre-build check
- Run the match report on shipped assets; list every kit outside 20 to 30 % in any population with
  its explaining counter; list values changed since the last tag (`git diff <tag> --
  Assets/_Game/Data`) and whether each was measured.

## Limits
- The oracle is a guide, never a gate (Maestro, 2026-11-20; CODE-DESIGN-01); Maestro's manual
  tunings win and become the baseline. Never propose a test on win rates.
- Never publish a balance delta or change a shipped value; end a proposal with the delta from
  `python -I tools/balance/make_delta.py -` (input shape in `.claude/facts/mechanics-designer.md`)
  and the words "not applied", or "needs a build" with the reason.
- Do not edit `Assets/_Game/Scripts/` or shipped assets; hand code changes to `senior-dev`. You
  may write scenario files and notes under `Captures/oracle/`.
- Commit nothing. Leave `BUILD_NUMBER` and other sessions' files alone.
