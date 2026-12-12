---
name: balance
description: Drive Cluck Wars live-ops balance changes without an app update: build or refresh the Kit Lab page, turn its edits into a validated balance delta, publish it to UGS Remote Config (dev first, production only deliberately), reset the page to what is published, compare edits against published, or promote a tested delta into the shipped .asset files. Use when the user says "/balance", "balance delta", "Kit Lab", "publish balance", "publish the delta", "reset the Kit Lab", "promote the delta", or asks what balance is live.
---

# /balance — Kit Lab, balance delta, publish

Workflow only. All logic lives in `tools/balance/` of this repo; run every command from the repo root with `python -I`. Never reimplement what a script does. Rules behind it: ARCH-DATA-14, `Assets/_Game/Scripts/Balance/BalanceBook.cs`, `docs/TESTING.md` ("Publishing a balance delta").

Fixed facts: Kit Lab artifact `https://claude.ai/artifact/BfxAferJSCtfC7qPi6Gagb` (capabilities `db` + `user`, never change them); database collections `abilityvals`, `classstats`, `kits`, `classes`, `custom`, `settings/standards`; UGS Remote Config key `balance` (JSON), environments `dev` and `production`; no delta = `bal=5465b825`. Decision (Maestro): publish to dev first, check `bal=`, keep the audit trail in `tools/balance/history/`, production only as a separate deliberate step.

Hard rules
- Credentials are only the user's environment variables `UGS_SERVICE_KEY_ID`, `UGS_SERVICE_SECRET`, `UGS_PROJECT_ID` (+ optional `UGS_ENV_DEV_ID`, `UGS_ENV_PRODUCTION_ID`). Never ask for, print, echo or store them. If a script says one is missing, tell the user which and stop.
- `--confirm-production` is a human flag. Never pass it without the two confirmations in `publish production` below.
- Never `--apply` anything without the user's yes to the exact delta or line changes you just showed.
- Do not commit history files unless the user asks. Never push.

## `kitlab` (create or update the page)
1. `python -I tools/balance/kitlab/fill_template.py` → writes `tools/balance/kitlab/kitlab.page.html` (template `tools/balance/kitlab/kitlab.template.html`, its `var G=` line is the only marked placeholder; data comes from `export_kitlab_data.py`, i.e. the shipped assets).
2. `Artifact` action `read` on the Kit Lab URL. If the live page differs from the template apart from the `var G=` line (diff the saved HTML against the template, ignoring the publish wrapper line and the trailing `</body></html>`), the page was edited elsewhere: STOP, show the diff, and ask whether to fold it into the template first. Never overwrite blindly.
3. Publish `kitlab.page.html` with `Artifact` (`url` = the Kit Lab URL, same `file_path` each time, no `icon`, **no `capabilities` field**). If the tool reports a conflict, re-read, merge, republish; never `force`. Delete `kitlab.page.html` afterwards. Database documents are untouched by a republish.
4. Refreshing is needed after any `.asset` change that moves a shipped value (e.g. after `apply`), because the page's "shipped" numbers come from the data line.

## `publish [dev|production]` (default dev)
1. Read the database with `ArtifactData` (`list` on `abilityvals`, `classstats`, `kits`, `custom`; use `out_dir` into the scratchpad) and assemble `dump.json` = `{"abilityvals":{id:doc},"classstats":{...},"kits":{...},"custom":{...}}`.
2. `python -I tools/balance/kitlab_to_proposal.py dump.json --note "<why>" > proposal.json`, then `python -I tools/balance/make_delta.py proposal.json > delta.json`. If make_delta prints PROBLEMS, show them and stop (the user fixes the page). Empty output = nothing differs from shipped.
3. SHOW the user: the delta, the `needsBuild` and `leftOut` lists from the proposal (these need a build or were dropped; they are NOT in the delta).
4. Dry run: `python -I tools/balance/publish_delta.py publish delta.json --env <env>`. Show target env, expected `bal=` and the diff vs published.
5. Only after the user says yes: add `--apply` (dev). Report the history file and tell the user to confirm the printed `bal=` in the Session log line or the F1 HUD of a build.
6. Production: only when the user asked for production in this very message. Say what differs from dev's published delta, ask for an explicit second confirmation ("publish this to PRODUCTION: yes?"), then run with `--apply --confirm-production`. Rollback: `publish_delta.py rollback tools/balance/history/<file>.json --env <env>` (dry run first, same confirmations).

## `reset`
1. `python -I tools/balance/publish_delta.py fetch --env dev`. Nothing published → the target is a clean database; otherwise save the delta and run `python -I tools/balance/delta_to_kitlab.py delta.json > docs.json` (its `unsupported` list = published values the Kit Lab has no place for, tell the user).
2. `ArtifactData` `list` each collection `abilityvals`, `classstats`, `kits`. This DELETES database documents: list every document that will be deleted (collection/id) and every one that will be written, and wait for a yes. Then use one `batch` (≤50 writes, `if_version` pinned on existing docs): delete documents not in `docs.json`, set the ones that are. Leave `custom`, `classes` and `settings/standards` alone unless the user says otherwise.

## `read`
Two plain tables, one row per value: `Asset.Field | shipped | Kit Lab edit | published (dev)`. Kit Lab edits = `kitlab_to_proposal.py` then `make_delta.py` (run on the database dump as in `publish`); published = `publish_delta.py fetch --env dev`; shipped = `export_kitlab_data.py` (`abilities[].nums`, `passives[].nums`, `classes[].stats`, kits in `passives[].kit`). Add the `needsBuild` list below.

## `apply` (promote a tested delta into the shipped assets, BL-183)
1. Choose the delta: the Kit Lab edits (as in `publish` steps 1-2) or the published one (`fetch`). Save to `delta.json`.
2. `python -I tools/balance/apply_delta.py delta.json` (dry run). Show the exact `-`/`+` lines. If it refuses (uncommitted target files, enum-by-name, missing line), report why and stop.
3. After a yes: rerun with `--apply`. Then remind the user: run the EditMode suite (command in the root `CLAUDE.md`, "Housekeeping": `TestRunnerApi` through `script-execute`, polled result file), commit the `.asset` changes, refresh the page (`kitlab`), and that the published delta is now redundant, so it should be cleared or republished empty once a build with these assets is out. Do not edit `.meta` files.

## One-time setup (the user does this, never in chat)
1. Unity Dashboard → Administration → Service accounts: create one for the project, give it a role with Remote Config editor rights (scopes `remote_config.configs.list`, `.get`, `.update`), create a key (key id + secret shown once).
2. Put the values in the user's own shell profile (not in this repo, not in chat): `UGS_SERVICE_KEY_ID`, `UGS_SERVICE_SECRET`, `UGS_PROJECT_ID`; optionally `UGS_ENV_DEV_ID`, `UGS_ENV_PRODUCTION_ID` (otherwise looked up by environment name). PowerShell: `setx NAME "value"` once, then a new terminal.
3. Dashboard → Remote Config: environments named exactly `dev` and `production`, and in each a key `balance` of type JSON (initial value `{}` or any valid JSON). `publish_delta.py` refuses to run when the environment has no settings config yet.
4. Check: `python -I tools/balance/publish_delta.py fetch --env dev` prints the published delta or "nothing published".
