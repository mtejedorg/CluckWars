# Balance facts: Cluck Wars

Read by the shared `balance` skill. Created and checked by the `setup` skill. Every `## ` section
below is required; write `none` where a section does not apply (a project with no live service
writes `none` under "Live service" and uses only `page`, `read` and `apply`).

## Data
- Shipped data files: the ScriptableObject `.asset` files under `Assets/_Game/Data/` (abilities `nums`, passives `nums` and kits, class `stats`).
- Runtime that applies a delta: `BalanceBook` (`Assets/_Game/Scripts/Balance/BalanceBook.cs`, ARCH-DATA-14) applies a schema-1 JSON delta over the shipped ScriptableObjects at runtime. Background: `docs/TESTING.md`, "Publishing a balance delta".
- Deny list (needs a build): `AllowedClasses`, `PeckSlotPreEquippedBy`, `SignaturePreEquippedBy`, `Category`, `BotRole`, `AccentKey`, `TerrainTraversal`, `JumpTier`, `CastMotion`, `Retired`, `Subclass`, `FreshBiteShare`, `MaxPlayers`, `TargetingMode`, `LoadoutMode`, `SpoilerBounty`, `DeathStunSeconds`. `tools/balance/schema.py` `DENIED` mirrors `BalanceBook`'s list: change both together.

## Scripts
Run from the repo root as `python -I tools/balance/<script>`.
| Step | Command |
|---|---|
| Export shipped data | `export_kitlab_data.py` (`abilities[].nums`, `passives[].nums`, `classes[].stats`, kits in `passives[].kit`) |
| Fill the page | `kitlab/fill_template.py` -> `tools/balance/kitlab/kitlab.page.html` (its `var G=` line is the only placeholder) |
| Page dump to proposal | `kitlab_to_proposal.py dump.json --note "<why>" > proposal.json` (lists `needsBuild` and `leftOut`) |
| Proposal to delta (validation) | `make_delta.py proposal.json > delta.json` (type, whole numbers, `[Range]`/`[Min]`, sign, magnitude, deny list, kit legality; prints PROBLEMS) |
| Apply delta to the data files | `apply_delta.py delta.json` (dry run), then `--apply` (BL-183). Refuses on uncommitted targets, enum-by-name, a missing line. |
| Published delta to page edits | `delta_to_kitlab.py delta.json > docs.json` (its `unsupported` list = published values the page has no place for) |

## Page
- Kind and location: the Kit Lab artifact `https://claude.ai/artifact/BfxAferJSCtfC7qPi6Gagb`; template `tools/balance/kitlab/kitlab.template.html`. Publish with the same `file_path` each time, no `icon`, no `capabilities` field. Compare ignoring the publish wrapper line and the trailing `</body></html>`.
- Capabilities to keep (never change): `db` + `user`.
- Stored edits (collections): `abilityvals`, `classstats`, `kits`, `custom`, `classes`, `settings/standards`. The dump for `publish` = `{"abilityvals":{id:doc},"classstats":{...},"kits":{...},"custom":{...}}` (list each with `out_dir` into the scratchpad). A reset rewrites `abilityvals`, `classstats`, `kits` (one batch, at most 50 writes) and leaves `custom`, `classes` and `settings/standards` alone.

## Live service
- Service and key: UGS Remote Config, key `balance` (JSON).
- Environments: `dev` first; `production` only deliberately. Human flag for production: `--confirm-production`.
- Publish, fetch, rollback: `publish_delta.py publish delta.json --env <env>` (dry run; add `--apply`), `publish_delta.py fetch --env <env>`, `publish_delta.py rollback tools/balance/history/<file>.json --env <env>`. History: `tools/balance/history/<UTC>-<env>.json` plus `latest-<env>.json` (not committed unless Maestro asks).
- Fingerprint of no delta: `bal=5465b825`; a build shows `bal=<hash>` in the Session log line and the F1 HUD.
- Credentials: `UGS_SERVICE_KEY_ID`, `UGS_SERVICE_SECRET`, `UGS_PROJECT_ID` (the `cloudProjectId` in `ProjectSettings/ProjectSettings.asset`), optional `UGS_ENV_DEV_ID`, `UGS_ENV_PRODUCTION_ID`. The two env ids must be environment UUIDs; set to the names `dev`/`production` they give HTTP 403 (leave them unset and the tool looks them up by name).
- One-time setup the user does (never in chat):
  1. Unity Dashboard -> Administration -> Service accounts (organization level): create one, give it a Remote Config role per project (scopes `remote_config.configs.list`, `.get`, `.update`), create a key (id + secret shown once).
  2. Put the values in the user's own shell profile (not in the repo, not in chat). PowerShell: `setx NAME "value"` once, then a new terminal.
  3. Dashboard -> Remote Config: environments named exactly `dev` and `production`, each with a key `balance` of type JSON (`{}` is fine). `publish_delta.py` refuses an environment with no settings config yet.
  4. Check: `publish_delta.py fetch --env dev` prints the published delta or "nothing published".
- Decision (Maestro): publish to dev first, check `bal=`, keep the history, production only as a separate deliberate step.

## Measure and test
- Measurement before shipping: the Balance Oracle report (`oracle` agent) for class stats and cooldowns; a guide, not a gate. A delta bypasses the asset-based tests (`mechanics-designer` item 8).
- Test gate after `apply`: the EditMode suite through `TestRunnerApi` from `script-execute` (polled result file), as in the root `CLAUDE.md`, "Housekeeping". Do not edit `.meta` files.

## Status
No real delta has been published; the `dev` key holds `{}`. The first publish, the `bal=` check in a build and whether the Remote Config PUT needs a separate publish step are unverified.
