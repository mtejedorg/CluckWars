# Feedback audit (Cluck Wars)

> A Cluck Wars specialization of the shared `audit` skill. The shared method and the rules that hold in every
> specialization (evidence, verification, decisions, shared trees, models) are in that skill's `SKILL.md`,
> sections 2 and 3: read them once, this guide does not repeat them. `references/` and `scripts/`
> below mean this folder, `.claude/skills/audit-feedback/` in this repo. Cluck Wars only: run its scripts from inside that repo.

One feature, one question: **does each player know what is happening to them and what they can do, at a glance?** This skill is the method that answered it for Hunt (Death Mark) on 2026-11-17/18: 15 decisions, 20 code commits, tests 3703 to 3850, seven builds, and every fix round that mattered came from looking at a real frame, not from a test.

Scope and neighbours:
- This skill is for the feedback of **one feature**. For a whole-game graded audit (art, map, UI, feel, performance) use the shared `audit` skill's game specialization; for code rules use the `audit-architecture` skill of this repo.
- It uses `review-site` (the decision page), `prompt-master` (every agent brief), `backlog` (what is deferred) and `housekeeping` (the close).
- Graphic items have their own section: `references/graphics.md`. Read it before designing or briefing any screen tint, render pass, world-space marker or HUD placement. The `render-pipeline-artist` agent reads it by itself.

## Who does what (model use)

Maestro's ruling for this skill (2026-11-18): **delegate to Sonnet as much as possible; Fable is for orchestration, coordination, big decisions and reworks.**

| Work | Who |
|---|---|
| Framing the problem, the state table's conclusions, the design, the decision page, writing briefs, checking every hand-back and every frame, deciding what a failure means, talking to Maestro | The orchestrating session (Fable when the session runs on it). Never delegated. |
| Lookups ("where does X live", "which rule covers it"), implementation items, tests, capture-driver shots, docs upkeep, a narrow read-only review | A Sonnet agent: `librarian`, `senior-dev`, `render-pipeline-artist`, `ui-designer`, `ux-designer` and the rest, each spawned with `model: "sonnet"`. |
| Git with decided paths and messages, renames, running a known command (more than two or three commands) | `developer-haiku` with `model: "haiku"`. One or two commands stay inline. |
| A rework: an item whose Sonnet attempt failed its gate or its frames twice, or a design that the frames proved wrong | The orchestrator. Re-think the design or the brief first (the cause is usually there), then either do it or spawn ONE agent with `model: "fable"` and a brief that starts "Fable because: ...". Never re-spawn the same brief a third time. |

Graphic items: `render-pipeline-artist` (Sonnet) is bound to `references/graphics.md` and is the one to spec a new screen effect or masking technique, cost it per tier and judge its frames; `senior-dev` (Sonnet) writes the C# and shader passes, with `references/graphics.md` named in its brief as required reading. For a small change inside the existing pipeline (a new state colour, a strength), `senior-dev` alone is enough.

Mechanics that keep this honest: pass `model` on **every** Agent call (a sub-agent must not inherit Fable); one Fable agent at a time; sub-agents do not spawn sub-agents; `opus` is not needed in this loop unless Maestro names it. The orchestrator stays thin by reading reports and frames, not by doing the specialists' work.

## The loop

```
complaint -> 1 understand -> 2 evidence -> 3 decide (page) -> 4 plan -> 5 build one item
                 ^                                                        |  gate (suite)
                 |                                                        v  frames (build + capture)
            owner revision  <--------- 6 show, ask, record  <---------- verify, commit
                                                |
                                                v
                                          7 close (docs, backlog, memory, housekeeping)
```

Expect to go round steps 5 and 6 several times. A revision from Maestro after he sees real frames is the method working, not a failure: his two strongest rules for Hunt ("the mark rides the arrow", "hunter and hunted distinguishable from the tint") both came after frames.

### 1. Understand the complaint

- Write Maestro's sentence down **verbatim** in the design doc. Every later decision is measured against it.
- Name the players involved (the one who acts, the one acted on, bystanders) and say which of them the complaint is about. Feedback is usually uneven between them.
- Turn "at a glance" into the questions that player must be able to answer without reading: **who** (which target or source), **what state** (waiting, live, blocked, ready), **what blocks me**, **how long**, **why did it end**. Each unanswered question is a finding.
- Have `librarian` (Sonnet) report where the feature's gameplay state, presentation model, HUD and tuning live, which rules cover the area, and what was decided before (MemPalace). Do not re-derive it.

### 2. Evidence before opinions

- Build the **state table**: one row per state of the feature, one column per player, each cell = what that player sees, hears and feels today. Fill it from the code that produces it (the presentation model's outputs, the HUD controller, the `.asset` values) **and** from a real frame of that state.
- Get real frames with the capture driver: `scripts/build_and_capture.ps1` (dev-tools build, solo session, phone-style HUD, a screenshot the first time each state appears, a state log line per change). If a state has no shot, add one to the driver (`Assets/_Game/Scripts/Diagnostics/AutoTestDriver.*.cs`): a state that is never photographed is never checked. Capture both sides (`-Perk` for the acting side, `-BotPerks` to be acted on).
- **Check every "today it does X" sentence against the asset or a frame before it reaches Maestro.** In the Hunt work four such sentences were wrong (a hex said to be dimmed, a paw said to be missing, an arrow said to turn red, a word said to be cream) and one decision was answered on a false premise. If you have not checked it, label it an assumption.

### 3. Decide: what is a defect, what is Maestro's call

Read `references/decisions.md` for the full method. In short:
- A **defect** (text overflowing its button, a marker off the screen, a cue that contradicts another) gets fixed without asking.
- A **look or design choice** becomes a decision with an ID, 2 to 4 concrete options, one recommendation with its reason, and evidence. Put them on one decision page (`review-site`), tell Maestro in chat the two or three that matter, and wait for the answers before building those.
- When Maestro has asked for something outright and left the look open ("equal or different"), **build your recommended option and ask on real frames**: a working build answers more than a mock-up. Say plainly which calls were yours.
- Record the answers verbatim in the design doc, then in memory. His notes on an answer are requirements, not comments.

### 4. Plan small items

- One item = one concern = one commit, with an ID (K1, K2...). Each has: the pure rule it adds, the observer that reads it, the test that fails if the rule is reverted, and the frame that will show it.
- Order by dependency, then by what Maestro will see first. Put the capture-driver work early: it is what verifies everything else.
- Write the design as `docs/superpowers/specs/YYYY-MM-DD-<feature>-design.md` (intent, the verbatim complaint, the state table, the decisions as answered, the builder's own calls) and the items as a plan beside it. Later revisions are appended as dated sections; nothing is rewritten silently.
- The architecture this project expects: gameplay state stays networked and untouched; one presentation model turns it into outputs each frame (pure, testable without a scene); HUD, world markers, the screen effect, pops and haptics only read those outputs (ARCH-EVT-01). Numbers live in `FeedbackTuning`, colours in `FeedbackPalette.asset`, words in `UiText.csv`. No `[Networked]` field, RPC or gameplay value for presentation.

### 5. Build one item at a time

Run this from the main session, one specialist in the foreground at a time. A background orchestrator waiting on long builds dies on timeouts, and two Unity batch processes cannot share the project.

1. **Brief** a Sonnet specialist with `references/brief-template.md` (built with `prompt-master`, follows CODE-PROC-08). Small items can share one agent and one gate; a risky item (rendering, placement geometry) gets its own.
2. **Gate**: the specialist runs `scripts/batch_tests.ps1 -Tag <id> -MinTotal <baseline>` and commits only on GREEN, by explicit path.
3. **Verify the hand-back yourself**: the totals in the result file, `git show --stat`, the diff of anything it says it changed in an existing test. A report is evidence, not truth.
4. **Frames**: `scripts/build_and_capture.ps1`, in the background. Then **open the frames**. Check the scenario verdict (`UI=0` layout findings) and each state's shot against what the item promised.
5. **Fix rounds**: what the frame shows wrong becomes the next small item, with the frame as its evidence. Typical finds: a colour too weak to read, text that overflows, a marker covering the thing it marks, two cues that disagree, a cue that vanishes in one state (the target cast Hide).
6. A finding that only a tool reports and no frame shows may be the tool: have the cause established before "fixing" (see `references/pitfalls.md`, the layout probe).

### 6. Show, ask, record

- After each round that changes what Maestro sees: send the frame sheet (`scripts/frame_sheet.py`), update the decision page **at the same URL** with real frames first, and write the chat message in the order: what is now true; how it was checked; what is **not verified**; what is open for him. Plain words, no internal IDs without their meaning.
- When he says "I need to see this", make a like-for-like picture: the same real frame with each option, labelled, and say which is a build and which is a recolour.
- When you were wrong, say so in one plain sentence and correct the doc. Do not quietly change the build to match your text.

### 7. Close

- `docs/STATE.md`: one row per item (status, commit, what and why), the frames' session folder, what is not verified. `docs/GDD.md`, `docs/site/` (republish the compendium) and the feature's spec row wherever what the player sees changed.
- `librarian` (Sonnet) brings `docs/FILE_STRUCTURE.md` and the rules docs in line if files or enforcement changed (it is their only editor).
- Everything not verified here (a phone GPU, haptics, a two-client session, portrait) and everything Maestro deferred goes to `backlog` with what to check.
- Memory note for the decisions; then `housekeeping` (MemPalace drawers for the decisions and the lessons).

## Standing rules while working

- Other sessions share this tree: `git add` by explicit path only; never `-A`, stash, reset, amend, broad checkout or push. Never stage `ProjectSettings/*.asset`, `Assets/_Game/Resources/BuildInfo.json`, `.obsidian/` or another session's files.
- A dev-tools build replaces `Builds/Windows`; say so in the report.
- "Verified" means seen in a frame of the running game or proven by a test that fails without the change. Everything else is "built, not verified", and the message to Maestro lists it.

## Files

- `references/graphics.md`: screen tints and render passes, exempting objects from a tint, world markers and HUD placement, colour and strength rules, render tests, reading frames. Bound to `render-pipeline-artist`.
- `references/decisions.md`: how to split defects from decisions, write a decision, build the page, read answers, handle "later" and "I need to see it".
- `references/brief-template.md`: the implementation brief that worked, with the stop conditions and report format.
- `references/pitfalls.md`: what went wrong and how to recognise it.
- `scripts/batch_tests.ps1`: the gate (full EditMode suite in batch mode, compile check, totals, verdict).
- `scripts/build_and_capture.ps1`: dev-tools build plus one capture session, either side.
- `scripts/frame_sheet.py`: labelled frame sheets and like-for-like crops.
