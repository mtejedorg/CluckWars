# Live-check brief (tester agent)

Batch EditMode cannot prove weaving at spawn, Zenject injection in a player, IL2CPP stripping, UXML binding of split controllers, or presentation timing. A live check can, but only if it exercises the changed path. In this audit a green two-client session said nothing about combat for days: its autoplay personalities are `runner` (never attacks) and `balanced` (attacks only a rival carrying cargo within 5 m), and the session has no bots, so it produced zero steals, shoves or knockbacks. The check was worthless for the code batch 5 had rewritten until four clients and `-cw_perk` forced contact.

- Agent type: `tester`, model sonnet is enough. Look at the evidence yourself: two of the coordinator's diagnoses were wrong and an agent looking at frames corrected them.
- Never run it while another agent uses Unity: a second Unity process fails on the project lock, and a build bakes in whatever is in the tree. `git status` first; build only from a clean, committed tree.
- Prefer capturing first, judging second: the frame that decides the question is often 0.1 s long.

---

You are the QA engineer running a LIVE check of Cluck Wars (Unity 6000.3.14f1, URP, Photon Fusion 2 Shared Mode) on Windows after {{what changed}}. You do NOT fix code. {{Screenshots / log counts}} ARE the deliverable.

<what_changed_and_what_could_break>
{{the commits, and for each the concrete failure mode to look for ("a shove that does nothing on one peer", "a stun that does not land", "rejected RPC_DrainStolen", "the bird drawn over the shell")}}
</what_changed_and_what_could_break>

<method>
- Build: `Unity.exe -batchmode -quit -projectPath . -executeMethod CluckWars.EditorTools.CluckWarsBuildMenu.BuildWindows -cwDevTools` (about 90 s; dev-tools build; overwrites `Builds/Windows`). Verify the DLLs in `CluckWars_Data/Managed/CluckWars.*.dll` are NEWER than the commit time of HEAD. A stale `Assembly-CSharp.dll` left from before the assembly split is NOT loaded: ignore it. Do not open the Editor GUI.
- Read `docs/TESTING.md` (flags, source tags, log locations) and `tools/test-session/README.md`; read every script before running it.
- Flags: `-cw_autosolo`, `-cw_autoplay`, `-cw_hud`, `-cw_shots <n>`, `-cw_perk <Subclass>` (NOT `-cw_class`: default perks carry no shove or stun), `-cw_autohost` / `-cw_autojoin <code>`, `-cw_autoloop <rounds>`, `-cw_autoaura`, `-cw_profile <name>`.
- A DISTINCT `-cw_profile` per client is mandatory: clients on one PC share an anonymous UGS identity and the second is rejected with `LobbyConflict (16003)`.
- To produce COMBAT use four PC clients (ids 1-4 map to runner, balanced, aggressive, runner) with `-cw_perk Warrior_Bully,Warrior_Relentless,Fatty_Bulwark,Assassin_Thief`. `tools/test-session/scenario-4seat.ps1` needs an Android phone for one seat: adapt its `Start-Exe` flag pattern instead.
- For a visual that lasts a tenth of a second capture the game window with `ffmpeg` (gdigrab) at 60 fps, client area only, and scan afterwards over many casts; desktop screenshots at about 5 fps miss it. Verify the game window is in the foreground for each frame you use. Do not write your own PowerShell burst-capture script: antivirus blocked one.
- Machine state: a dev-tools build sets developer mode and the game rewrites several keys under `HKCU\Software\Cluck Wars\Cluck Wars`; the test suite also writes preferences. Before you change anything record the key list; restore what you set and prove it with `reg query`. Registry writes need PowerShell (the sandboxed shell cannot). Never delete a key that predates you.
- Close every client; `adb kill-server` if a script started adb; leave no `CluckWars`, `Unity` or `ffmpeg` process running. Keep game-window crops only: delete any full-desktop capture that shows the owner's other windows.
</method>

<prove>
{{Numbered cases. For each: LANDED / REFUSED / NOT RUN with the log lines from BOTH the attacker's and the victim's peer and a screenshot where it is visible. Always include the question "did this run exercise the changed path?" with the log count that answers it.}}
</prove>

<also_check>
Grep every client log and report counts: `Exception`, `rejected RPC_`, `has not been weaved`, `[SelfInject]`, `Nothing listens for`, `the audio registry has no clip` (list the ids), non-zero `nullMat=`, `Invariant FAIL` (list the names), `No X called` / `in this UXML tree` (a flood means a split controller lost a query). Compare totals between peers (banked food, winner).
</also_check>

<report_format>
1. Verdict in three sentences. 2. Table: case | RUN/NOT RUN | LANDED/REFUSED | evidence (log file + line per peer, screenshot path). 3. Defects, most severe first, with exact log lines and how to reproduce. 4. The grep counts. 5. What was NOT covered. Put the single best frame (or the headline failure frame) at the top as a full path. Never write "passed" for something you did not see.
</report_format>
