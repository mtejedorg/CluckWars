# The implementation brief that worked

Build every brief with `prompt-master` (target: Claude Code agent) and keep the CODE-PROC-08 parts. Spawn with an explicit model: `model: "sonnet"` for a specialist, `"haiku"` for routine git or renames. Fill the angle brackets; delete what does not apply. A brief is the only context the agent has: if you cannot fill a section, you do not understand the item yet.

```
<context>
Project: Cluck Wars (Unity <version from ProjectSettings/ProjectVersion.txt>, URP, Fusion 2), repo <path>, branch <branch>, HEAD <sha>.
Do the work yourself: no sub-agents, no cravify / Antigravity.
Foreign dirty files that are NOT yours and must never be staged, reverted or touched: <git status --short of files that are not this item's>. Other sessions share this working tree.
Baseline: EditMode suite <n>/<n> green at <sha>.
The Unity Editor is <closed: batch mode only | open: MCP bridge>.
Binding design: <design doc path>, section <n>. Read it first.
Existing pieces: <the model, the observer, the tuning file, the asset, each with its path and one line on what it does>.
Binding rules: <rule IDs from docs/ARCHITECTURE_RULES.md and docs/CODE_RULES.md that cover this area>, ILogService only, no [Networked] field, no RPC, no gameplay value, no prefab or scene change <unless stated>.
</context>

<task>
Item <ID>: <one sentence: what the player will see that they do not see now>. <The owner's sentence verbatim, if the item comes from one.>
<The rule as a small table: state -> what is shown.>
Numbered work, re-grep every site (line numbers drift):
1. <file>: <the pure rule to add, with its inputs and outputs>.
2. <file>: <tuning constants with starting values and what each means>.
3. <file>: <the model outputs, how they fade, where they reset, that IsClean includes them>.
4. <file>: <the observer that reads them>.
5. <capture driver file>: <the fields to add to the state log line; the shot to add>.
6. Tests in <existing files>: <each behaviour that must hold, including the roles and states that must show nothing>. Expected numbers come from the tuning and the rules, never a literal. Each test fails if its rule is reverted.
</task>

<constraints>
- Files: <the exact list>. No new files / .meta / asset / renderer edit <unless stated>.
- <What must look exactly as before.> Do not weaken or re-pin an existing assertion; if one must change, stop and report why. <Name the assertions that ARE expected to change, if the item changes a rule on purpose.>
</constraints>

<validation>
Gate: powershell -File ".claude/skills/audit-feedback/scripts/batch_tests.ps1" -Tag <item id> -MinTotal <baseline>
It refuses to run while a Unity process is open, checks the log for compile errors before believing the counts, and prints the totals and VERDICT. Only GREEN is a pass. If the only failure is the flake it names, re-run once and report both. For iterating use -Filter <TestClass>; a filtered run is never the gate.
</validation>

<process>
One commit when the gate is green: git add of exact paths (never -A or .), message "<type>(<area>): <ID> <what changed in plain words>", ending with the trailer line <the session's Co-Authored-By line>. No push, amend, stash, reset, checkout over files or new branch. Do not edit docs/STATE.md, the GDD, the compendium or the rules docs. Send your report once and stop; leave no background poll running.
</process>

<stop_conditions>
Stop and report without committing if: the gate is red for another reason than the named flake; an existing assertion outside the expected ones would have to change; the design cannot be met within the allowed files; a Unity process is running; <n> gate runs are spent. Leave your changes in the tree and list the files.
</stop_conditions>

<report_format>
1. Commit sha, or "not committed" with the reason and the files left changed.
2. Files changed with file:line of each new member.
3. Tests added; the totals (total / passed / failed / skipped) copied from the result file, with its path.
4. Deviations from this brief and why.
5. Unverified: what you could not check (be specific about what only a player build or a device can show).
6. Docs upkeep: what the caller must update.
</report_format>
```

## Notes on using it

- **Group cheap items, isolate risky ones.** Two small items can share one agent and one gate (two commits). Rendering and placement geometry get their own agent, because their stop conditions are different and a red gate should lose one item, not three.
- **For a root-cause hunt**, give the evidence (log lines with paths and line numbers, the frame), list hypotheses as "to test, not to assume", and add: "If you cannot determine the cause from the code and logs, do not guess a fix: report what you ruled out." That sentence is what turned a "placement bug" into the correct finding that the measuring tool was wrong.
- **Offer a preferred technique and a named fallback** for rendering work, with the reason for the preference, and forbid a half-working mix.
- **When the hand-back says "not committed" because an assertion had to change**, read that diff yourself. If the change follows from your own brief (a third shader pass makes `passCount` 3), accept it and commit by explicit path yourself, saying so in the commit message.
- **An agent that keeps re-sending its report** has not been told it is done: send it one message that the work is accepted and committed; if it still loops, stop the task.
- **Sequence, never overlap**: one agent that runs the suite at a time, and no build while it works (its half-written files would be compiled).
