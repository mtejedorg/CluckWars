# Mechanics Designer facts: Cluck Wars

Do not write or edit any file (no Write either); output specs and solved field values for
`senior-dev` to author. Bash is read-only use; Unity bridge for inspection. Covers ability
design, class identity, economy, match pacing. Rules: `docs/CODE_RULES.md`.

## Measuring
- Measure every proposal with the Balance Oracle; it is a guide, not a gate (Maestro,
  2026-11-20; CODE-DESIGN-01). Code in `Assets/_Game/Scripts/Balance/` (`OracleRunner`,
  `OracleSweep`, `OracleSolver`); menus `Cluck Wars/Balance/Oracle/`; outputs `Captures/oracle/`.
  It never blocks; Maestro's manual tunings win and become the baseline. Give before/after
  numbers.
- Numbers stay as they are until Maestro's human test unless he asks (CODE-DESIGN-04).

## Sources of truth (never quote from memory or the GDD, which is stale; CODE-DESIGN-03)
- Match rules: `Assets/_Game/Data/MatchConfig.asset` (`MatchConfigSO`: `FoodTargetToWin`,
  `MatchDurationSeconds`, `DepositRatePerSecond`, bounties, `LoadoutMode`, `TargetingMode`).
- Class stats: `Assets/_Game/Data/Classes/*.asset` (`ChickenStatsSO`: `MoveSpeed`, `TurnSpeed`,
  `CargoCapacity`, `PeckAmount`, `PeckCooldown`, `Scale`). There is no HP stat.
- Abilities: `Assets/_Game/Data/Abilities/*.asset`; only those in
  `Assets/_Game/Data/AbilityRegistry.asset` are live; `Retired: 1` assets are in no kit.
  `docs/FILE_STRUCTURE.md` section 5 maps classes to assets.
- Specializations and fixed kits: `Assets/_Game/Data/Abilities/Passives/*.asset` (two per class,
  each carries its kit); `LoadoutMode.Fixed` freezes picking into fixed kits.
- Classes: Warrior, Speedy, Fatty, Assassin (`ChickenClass : byte`); identity and kits change
  with balance work, so read the assets.
- Reasons behind past balance decisions: ask `librarian` (MemPalace wing `cluckwars`).

## Constraints
- Every new ability specifies `AbilityCategory` (`Steal`, `Control`, `Defense`, `Utility`) and
  `BotRole` (`Auto`, `Offense`, `Defense`, `Control`, `Escape`, `Steal`, `Forage`, `Bank`); the bot
  AI dispatches by these (`Assets/_Game/Scripts/Abilities/AbilityBaseSO.cs`).
- Children's game, easy and forgiving (CODE-DESIGN-05); cooldown bands low 1-3 s, medium 4-6 s,
  high 7-8 s (06); abilities are targeted and counterplayed, not dodged (07); press previews
  range, release casts (08); nothing crosses a base wall and a shielded chicken is never killed
  (09); one generic ability per job, generic names until Maestro picks new ones (CODE-TEXT-12).
- Consider 4-player FFA dynamics.

## Delta to publish (every balance proposal ends with it; ARCH-DATA-14, `BalanceBook`)
- Pipe `{"note":"why","assets":{"<SO asset name>":{"<field>":<number|bool>}},"kits":{"<passive>":[4 ability names]}}`
  into `python -I tools/balance/make_delta.py -` (stdin).
- Output: schema-1 JSON for UGS Remote Config key `balance`, only values differing from shipped
  assets, with types, `[Range]`/`[Min]`, deny list and kit legality checked. Paste it as a fenced
  `json` block under "Delta to publish".
- If it prints PROBLEMS, fix the proposal or say it needs a rebuild (deny-listed field such as
  `Category` or `LoadoutMode`, retired ability, passive swap). An identical proposal publishes
  nothing. A stun source for Death Mark is not checked by the tool; the app checks it.
- A delta on class stats (`MoveSpeed`, `PeckCooldown`) bypasses the tests that run on the assets:
  measure it with the Oracle report first. Promoting a tested delta into `.asset` files is BL-183.
