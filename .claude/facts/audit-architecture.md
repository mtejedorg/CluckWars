# Architecture audit facts: Cluck Wars

Read by the `audit` skill's architecture specialization (`<audit>/architecture/GUIDE.md`).
Created and checked by the `setup` skill. Every `## ` section below is required; write `none`
where a section does not apply yet. The checks and baselines are in `audit-architecture/` next
to this file (`baseline-2026-11-13.json` and `audit-2026-11-13-before.json` are history: the
counts after and before the 2026-11-12/13 audit).

## Stack and scope
Unity 6000.3 LTS, C#, URP, Photon Fusion 2 Shared Mode, Zenject (Extenject), MonoBehaviour (no ECS).
- Source to judge: `Assets/_Game/Scripts` (folders and file counts in `docs/FILE_STRUCTURE.md`). Ignore Photon, Plugins and Packages; Editor/Tests only to see what is pinned.
- Five runtime assemblies, Core < Gameplay < Presentation < Diagnostics < App: never an upward reference; a new `Scripts/` folder needs an `.asmref` and an `AssemblyLayoutTests` entry; an assembly that references Fusion must be in `AssembliesToWeave` of `NetworkProjectConfig.fusion` in the same commit.

## Rule documents
- Structure map: `docs/FILE_STRUCTURE.md`; freshness check: `python -I tools/docs/file_structure.py check` (refresh with `--write`).
- Rules: `docs/ARCHITECTURE_RULES.md` (`ARCH-LAY/DI/NET/EVT/DATA/ERR-nn`: layering, DI, networking, events, data-driven design, errors; the pattern catalogue; the table of unenforced rules) and `docs/CODE_RULES.md` (`CODE-...-nn`: style, text, UI, audio, assets, testing, build, process, design constraints, footguns; the test pattern catalogue). Enforcement field: `Enforced by:`; rules without a test carry `Audit check` and `Proposed guard`. Lens criteria: `docs/ARCHITECTURE_RULES.md`, "audit lens criteria". Stale lines: Appendix A of `docs/ARCHITECTURE_RULES.md` and the matching appendix of `docs/CODE_RULES.md`; these docs win over `docs/CONVENTIONS.md` and the CLAUDE files.
- The `librarian` is the only editor of the rules docs and the structure map (ruling D13): hand it the close-out updates.
- State doc: `docs/STATE.md` (test baseline, last live-verified commit, previous grades).

## Lenses
| Lens | Agent | Rule areas | Finding prefix |
|---|---|---|---|
| Events and communication | code-architect | ARCH-EVT, ARCH-DI | EV |
| DI, services, layering | code-architect | ARCH-DI, ARCH-LAY | DI |
| Networking and authority | qa-reviewer | ARCH-NET | NET |
| Duplication, data-driven, extensibility | code-architect | ARCH-DATA, CODE-STYLE | DUP |
| Presentation (UI, HUD, feedback, audio, input, text) | code-architect | ARCH-EVT, CODE-UI/AUD/TEXT | PRES |
| Rule conformance (sixth lens, added per run) | as the run needs | rules marked NONE/REVIEW | the rule ID |

## Gates
- Tests: batch-mode `unity.exe test --mode EditMode` (`docs/TESTING.md`). A failed compile writes no result XML and a runner can report a pass on stale assemblies: confirm the XML exists and holds the new fixtures. In a live Editor, the EditMode suite through `TestRunnerApi` from `script-execute` (polled result file).
- Engine processes: `Get-Process Unity`; one Unity per project (a second fails on the project lock).
- Files that are not yours: Maestro's three `ProjectSettings/*.asset` files; never stage them.

## Fix limits
No gameplay number, networked layout (`[Networked]` members, their types and order), enum value, prefab or scene change unless an item says so. Networked and serialized enums are append-only. A new RPC signature or networked member is a protocol change: every peer must run the same build.

## Live check
- Build: `Unity.exe -batchmode -quit -projectPath . -executeMethod CluckWars.EditorTools.CluckWarsBuildMenu.BuildWindows -cwDevTools` (about 90 s; dev-tools build; overwrites `Builds/Windows`). The DLLs in `CluckWars_Data/Managed/CluckWars.*.dll` must be newer than HEAD's commit time; a stale `Assembly-CSharp.dll` from before the assembly split is not loaded, ignore it.
- Read `docs/TESTING.md` (flags, source tags, log locations) and `tools/test-session/README.md`.
- Flags: `-cw_autosolo`, `-cw_autoplay`, `-cw_hud`, `-cw_shots <n>`, `-cw_perk <Subclass>` (NOT `-cw_class`: default perks carry no shove or stun), `-cw_autohost` / `-cw_autojoin <code>`, `-cw_autoloop <rounds>`, `-cw_autoaura`, `-cw_profile <name>`. A distinct `-cw_profile` per client is mandatory: clients on one PC share an anonymous UGS identity and the second is rejected with `LobbyConflict (16003)`.
- Combat: the standard two-client session never attacks (autoplay `runner` + `balanced`, no bots). For contact use four PC clients (ids 1-4 map to runner, balanced, aggressive, runner) with `-cw_perk Warrior_Bully,Warrior_Relentless,Fatty_Bulwark,Assassin_Thief`. `tools/test-session/scenario-4seat.ps1` needs an Android phone for one seat: adapt its `Start-Exe` pattern instead.
- Capture: `ffmpeg` gdigrab at 60 fps on the game window's client area; antivirus blocked a homemade PowerShell burst capture.
- Log lines to count: `Exception`, `rejected RPC_`, `has not been weaved`, `[SelfInject]`, `Nothing listens for`, `the audio registry has no clip` (list the ids), non-zero `nullMat=`, `Invariant FAIL` (list the names), `No X called` / `in this UXML tree`. Compare banked food and winner between peers.
- Machine state: a dev-tools build sets developer mode and the game rewrites keys under `HKCU\Software\Cluck Wars\Cluck Wars`; the test suite writes preferences too. Record the key list first, restore with PowerShell (the sandboxed shell cannot write the registry), prove it with `reg query`. Close every client, `adb kill-server` if a script started adb.
- Android/IL2CPP is its own step; the release gate is the minimum live check passing on the final commit.

## Project pitfalls
- Guard tests read one file: after splitting a class into partial files, point them through `TestSources.ReadClass` (`UiTextTests` went blind on `MenuUiController.cs` this way).
- Prove the weaving guard bites: delete the `AssembliesToWeave` entry, delete `Library/Bee`, run, restore. Fusion does not re-weave in batch mode after a config-only change: edit `AssembliesToWeave` in the same step as the asmdef, delete `Library/Bee`.
- `GetPlayerRtt` reads 0 for a remote peer in Shared Mode: use `ChickenCombat.SenderLatency` (check `player_rtt`).
- `Object.Destroy` on an asset is refused in the Editor and real in a player.
- `Planar` helpers are not bit-identical to inline boundary maths: do not route exact-reach comparisons through them.
- New `.cs` files must be added to the git-ignored csproj files for a quick `dotnet build` pre-check; the Unity batch run is the real compile.
- Validated counts at the pre-audit commit: 53 injection copies, 7 `Debug.Log`, 48 type checks, 21 RPCs without `RpcInfo`.
- Behaviour changes found while refactoring in 2026-11: bots' steals landing on remote humans, a shove across a base wall refused like a stun, a remote Spoiler getting its match-end bonus.
- Owner decisions of the 2026-11-12 audit: memory file `arch-audit-decisions-2026-11-12`.

## Page
Title "Cluck Wars Architecture Audit"; previous grades: the last audit page and `docs/STATE.md` (2026-11-13: overall C+).
