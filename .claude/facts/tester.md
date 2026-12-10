# Tester facts: Cluck Wars

## Test environment
- Multiplayer: `tools/run-clients.ps1` spawns several Windows EXE clients.
- Android emulator does not work (Hyper-V + ES 3.1 conflict): use Windows EXEs and a physical Pixel 10 Pro. ADB unified on v41. Logs: `adb logcat -s Unity:* CluckWars:*`.
- Debug HUD: F1 in game (network state, food counts, ability cooldowns).
- Solo mode: single Fusion runner with 3 bots; good for ability and bot logic.
- Build: `Cluck Wars / Build / Windows + Android` (`Ctrl+Shift+B`).

## Plans
- Per feature: golden path, edge cases, multiplayer interaction, bot interaction, abuse/exploit cases. Flag which need 2+ clients and which can be done solo.

## Known fragile areas (every regression pass)
- Food deposit race: two chickens depositing at the same base at once.
- Bot stuck in Flee when no escape ability is available.
- Cooldown replication: shown correctly on remote peers.
- Reconnection: `OnShutdown` to Bootstrap transition (overlay must appear).
- Class select to spawn: correct class stats and tint applied via `onBeforeSpawned`.
- Match restart: bases zeroed, piles refilled, pickups despawned, chickens to corners.
- `UGSService` lobby heartbeat on long sessions (15 s beat; check after 2+ min).

## Tools and docs
- Unity bridge screenshots for visual verification.
- Strategy and layers: `docs/TEST_STRATEGY.md`; rules: the `CODE-TEST-...` entries of `docs/CODE_RULES.md`.
- Automated tests are written by `senior-dev` with the implementation.
