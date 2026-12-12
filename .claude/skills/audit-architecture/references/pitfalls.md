# Pitfalls (each one happened during the 2026-11-12/13 audit)

## Verifying
- **A fact can be right and the finding wrong.** A lens reported the menu class tints as "drifted" from the class registry. The numbers were correct; the split was a documented, owner-approved fix (the registry colours made two tiles nearly identical, dE 6.9 vs 23.9). Check `git log -S`, `docs/STATE.md` and memory for a deliberate decision before accepting any "drift" or "duplication" finding.
- **The coordinator is also wrong.** The coordinator diagnosed the egg clipping as a timing problem (wrong: the cap starts a third of an egg above its seat, so there is nothing to fade against) and a treasure chest as carried cargo (wrong: it was arena scenery, three independent proofs). Both were corrected by an agent that looked at the evidence. Treat every report, including your own, as evidence to check; check pushback on its merits before overriding it.
- **A green run proves only what it exercised.** The standard two-client session never produced a steal, shove or knockback (autoplay personalities runner + balanced, no bots), so it passed through two batches that rewrote exactly those paths. Always ask "did this run exercise the changed path?" and answer it with a log count.
- **A failed compile writes no result XML** and a runner can report a pass on stale assemblies. Confirm the XML exists and contains the new fixtures.
- **Guards go blind quietly.** When a class was split into partial files, a guard that reads one file kept passing while scanning a third of the code (`UiTextTests` read `MenuUiController.cs` with `File.ReadAllText` after batch 6; it was found only by an enforcement inventory). After any split, grep the tests for the file name and read through `TestSources.ReadClass`.
- **Prove a guard bites.** Remove the thing it protects, run it, watch it fail, restore. For weaving: delete the `AssembliesToWeave` entry, delete `Library/Bee`, run.
- **Re-run the mechanical checks at the pre-audit commit** to validate the script and the audit's own numbers (53 injection copies, 7 `Debug.Log`, 48 type checks, 21 RPCs without `RpcInfo` all reproduced).
- **Instrument, do not guess**, for runtime bugs: two live defects (a shared material destroyed in players, `GetPlayerRtt` reading 0 for a remote peer) were found only by temporary logging in a built player, with the instrumentation removed before committing.

## Working with agents
- **Commit after every green item.** API timeouts and usage limits killed agents mid-batch several times; one item lost, nothing else. After a death run `git status`, then resume the SAME agent with SendMessage (its context is intact) telling it what is committed and what is not. Never restart from scratch.
- **Tell agents to stop at a safe point** when a usage limit is announced: finish or revert the item in hand (only their own files), then report. Agents do not receive the harness warning.
- **Line numbers in briefs go stale** after every batch: tell agents to re-grep and report real counts.
- **No broad `git checkout --` or `git stash` by agents.** One agent reverted a whole folder to pause; a parallel session's uncommitted work could have been destroyed. Briefs say "revert only the exact files you changed".
- **Pin reviews to a commit** (`git show <sha>:path`), never the working tree.
- **One writer per set of files; one Unity per project.** A second Unity fails on the project lock; a player build bakes in whatever is in the tree. Check `git status` and running processes first.
- **Parallel sessions share this repo and branch** (the owner works in several). Modifications you did not make are someone else's. Their commits interleave with yours. Anything verified live before their last commit must be re-run on the new HEAD.
- **Build every brief with prompt-master** (standing rule) and state the stop conditions; the best behaviour in the audit came from agents that stopped and reported (refusing an unrequested balance change, declining to split `ChickenController` when 24 guards broke, refusing to "fix" a chest that was not a bug).
- **Slow batches run from the main session**, one foreground agent at a time; a background orchestrator dies on API timeouts and takes its child with it.
- **No lens, review or fix-batch agent runs on `fable`** (it is a per-call escalation for the final verdict only, CODE-PROC-03).
- **cravify/Antigravity** only when Maestro asks for it by name.

## Shell and environment (Windows)
- Shell heredocs mangle quotes and backslashes in C# or Python written from Bash: use the Write tool.
- Registry writes need PowerShell; the sandboxed shell cannot. A dev-tools build sets developer mode; the test suite writes preferences; both change the owner's machine state: record it, restore it, prove it.
- Antivirus blocks homemade burst-capture PowerShell: use `ffmpeg` gdigrab and the project's tools.
- New `.cs` files must be added to the (git-ignored) csproj files for a quick `dotnet build` pre-check to see them; the Unity batch run is the real compile.
- Fusion does not re-weave in batch mode after a config-only change: edit `AssembliesToWeave` in the same step as the asmdef, delete `Library/Bee` to force it.
- `Object.Destroy` on an asset is refused in the Editor and real in a player.
- `GetPlayerRtt` reads 0 for a remote peer in Shared Mode: use `ChickenCombat.SenderLatency`.
- `Planar` helpers are not bit-identical to inline boundary maths: do not route exact-reach comparisons through them.

## Behaviour changes found while refactoring
Report them, commit them alone (so they can be reverted), and flag them to the owner: bots' steals now land on remote humans (the thief was attributed by input authority, which a bot lacks); a shove across a base wall is now refused like a stun; a remote Spoiler now gets its match-end bonus. A refactor that "changes nothing" and a bug fix are different commits.
