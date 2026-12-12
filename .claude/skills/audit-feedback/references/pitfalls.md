# What went wrong, and how to recognise it

Each of these cost a round in the Hunt feedback work (2026-11-17/18) or in the feedback batches before it.

## Evidence

- **A sentence about "how it looks today" that nobody checked.** Four were wrong in one feature: "the hex is dimmed during a hunt" (it was the joystick's alpha), "the marker has no paw" (it had), "the arrow turns red when blocked" (it keeps the target's colour), "SAFE is cream" (it is grey). Check the asset, the rule or a frame first; label the rest as assumptions; when a frame contradicts your text, correct the text and tell Maestro.
- **Tests green, frame wrong.** Every one of these passed the suite: POUNCE overflowing its button, a count too small to read, a badge that lost its arrow when the target cast Hide, a mark arrow pushed off its bearing by a neighbour, a disc sitting on the player's own bird, a red too weak to be red. Tests check the rule you thought of; frames check the screen. Build and look after every round that changes what is drawn.
- **A state nobody photographed.** The red "blocked" edge had tests and no frame, and was too faint. If a state has no shot in the capture driver, add one before calling it done.
- **A clean run is not proof.** A layout finding that appeared in 1 of 122 scans had been there for a day; the earlier 0 of 121 was chance. One offender is a finding to explain, not noise.
- **The tool can be the bug.** That same finding was the layout probe measuring an element without its own translate, 30 px from where it was drawn. Before fixing placement maths for an offender no screenshot shows, check whether the element is moved by `style.translate` or `style.scale`. Position by layout.
- **One screenshot can hide a second fault.** MISSED was verified as cream in a frame where POOF! overlapped it. Say what else the frame shows and file it.

## Design

- **Replacing the cue the player follows.** A separate marker that took over from the tracking arrows read as confusing. Add the state to the existing cue.
- **Copying the other player's feedback.** The marked player's whole-screen darkness would have blinded the hunter. Ask what *this* player needs to keep doing.
- **A cue that leaks.** Anything that highlights a bird must skip hidden and faded ones, using the project's existing visibility tests.
- **Colours in code.** A colour as a literal in `FeedbackTuning` cannot be tuned by Maestro. New colours go into `FeedbackPalette.asset`.
- **Design text that the build does not follow.** The design said the arrow turns red; the build did not. Found in a frame, it became a decision. After each round, read the design section against the frame, not only the code against the tests.

## Process

- **A background orchestrator waiting on slow work dies** on API timeouts and takes its child with it, leaving uncommitted edits. Drive specialists from the main session, one at a time; if something dies, `git status` first and never redo work that is in the tree.
- **Two Unity batch processes** (a suite run and a build, or two suite runs) cannot share the project. `scripts/batch_tests.ps1` and `scripts/build_and_capture.ps1` refuse to start while Unity is open; do not work round that.
- **A build during an agent's edit** compiles half-written files. Build only between agents.
- **A failed compile passes the suite** on stale assemblies. The gate script reads the log first; a hand-rolled run must do the same.
- **Bash heredocs with apostrophes break.** Write a patch script with the Write tool and run it. After `cd` into `Captures/`, the shell stays there: start every command from the repo root.
- **A generator that ignores `.gitignore`**: `tools/docs/file_structure.py --write` counts a build's `Assets/_Game/Resources/BuildInfo.json`. Do not run `--write` while that file exists.
- **The usage limit can cut a turn mid-loop.** Commit per verified item and keep `docs/STATE.md` rows current as you go, so a cut loses nothing but the current step. When resuming, say what is done, what is not verified and what is left.
- **Reporting.** Lead with what is true now, then how it was checked, then what is not verified, then what is open. Never "done" for something only tests have seen. When you were wrong, one plain sentence.
