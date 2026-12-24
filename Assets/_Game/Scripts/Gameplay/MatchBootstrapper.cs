using System.Linq;
using CluckWars.Abilities;
using CluckWars.Logging;
using CluckWars.Networking;
using CluckWars.Services;
using Fusion;
using UnityEngine;
using Zenject;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// Entry point for a match. Lives in the Game scene as a single GameObject with a
    /// serialized chicken prefab. On Start it reads the user's mode + class from
    /// <see cref="ISessionSelectionService"/>, kicks off the matching Fusion session
    /// (Solo / Host / Join), and spawns the local player's chicken when
    /// <c>OnPlayerJoined</c> fires.
    /// </summary>
    /// <remarks>
    /// In Shared Mode, every joined player's <c>OnPlayerJoined</c> fires on every
    /// peer; we filter on <c>player == runner.LocalPlayer</c> so each client only
    /// spawns its own chicken. Remote chickens replicate automatically.
    ///
    /// Spawn positions come from <see cref="MapGenerator.SpawnPoints"/> when the
    /// scene has a <c>MapGenerator</c>; <see cref="_legacySpawnPoints"/> is a
    /// fallback for scenes without one. Players are pinned to corners by
    /// <c>PlayerId % count</c> so peers agree on positions without coordination.
    /// </remarks>
    public sealed class MatchBootstrapper : MonoBehaviour
    {
        private const string Source = "MatchBootstrap";

        [Tooltip("Legacy per-component override. If null, PrefabRegistry.Chicken is used.")]
        [SerializeField] private NetworkObject _chickenPrefab;

        [Tooltip("Optional fallback spawn points. Ignored when a MapGenerator is present in the scene — that becomes the source of truth.")]
        [SerializeField] private Transform[] _legacySpawnPoints;

        [Tooltip("Legacy per-component override. If null, PrefabRegistry.GameManager is used.")]
        [SerializeField] private NetworkObject _gameManagerPrefab;

        [Tooltip("Number of AI bots to spawn in Solo mode (0–3). Fixed mode rolls each bot's class + specialization (FixedKit.RollBotLineup); Free mode uses Speedy / Fatty / Assassin on corners 1–3.")]
        [Range(0, 3)]
        [SerializeField] private int _soloBotsToSpawn = 3;

        [Header("Bot Loadout")]
        [Tooltip("LoadoutMode.Free only: Fixed mode bots play the 8 kits and never read these rows. " +
            "Curated loadout presets for bots. Each bot rolls a random preset whose " +
            "AllowedClasses permits its class (BOT-3). Author rows in the inspector — see " +
            "docs/ROADMAP.md Phase R-Bot BOT-3 for the recommended set " +
            "(Bruiser / Skirmisher / Tank / Trickster / Thief).")]
        [SerializeField] private BotLoadoutPreset[] _botLoadouts;

        private MapGenerator _mapGenerator;

        // Corner permutation — a shuffled [0,1,2,3] assigned once per session so
        // every player/bot spawns at a different starting edge each game.
        // Online: seeded from the session name (deterministic → all peers agree).
        // Solo:   seeded from the menu-rolled SoloCornerSeed (the Coop showed these corners).
        private int[] _cornerPermutation;

        // Deduplication guards — prevent double-spawning if Fusion somehow fires
        // OnPlayerJoined more than once or if TrySpawnBots is called again.
        private readonly System.Collections.Generic.HashSet<PlayerRef> _spawnedPlayers = new();
        private bool _botsSpawned;
        /// <summary>CPU FILL ran at this session's first START (with or without free corners): a later screen claim may top it up.</summary>
        private bool _cpuFillDone;
        /// <summary>PlayerIds CPU FILL kept a corner for at START because they had no chicken yet (a TV among them is topped up later).</summary>
        private readonly System.Collections.Generic.HashSet<int> _reservedAtStart = new System.Collections.Generic.HashSet<int>();

        private INetworkService _networkService;
        private ISessionSelectionService _selection;
        private PrefabRegistrySO _prefabRegistry;
        private ChickenClassRegistrySO _classRegistry;
        private AbilityRegistrySO _abilityRegistry;
        private MatchConfigSO _matchConfig;
        private ILogService _log;

        [Inject]
        public void Construct(INetworkService networkService, ISessionSelectionService selection, PrefabRegistrySO prefabRegistry, ChickenClassRegistrySO classRegistry, AbilityRegistrySO abilityRegistry, MatchConfigSO matchConfig, ILogService log)
        {
            _networkService = networkService;
            _selection = selection;
            _prefabRegistry = prefabRegistry;
            _classRegistry = classRegistry;
            _abilityRegistry = abilityRegistry;
            _matchConfig = matchConfig;
            _log = log;
        }

        private LoadoutMode ActiveLoadoutMode => _matchConfig != null ? _matchConfig.LoadoutMode : LoadoutMode.Fixed;


        private NetworkObject ResolveChickenPrefab()
        {
            if (_prefabRegistry != null && _prefabRegistry.Chicken != null) return _prefabRegistry.Chicken;
            return _chickenPrefab;
        }

        private NetworkObject ResolveGameManagerPrefab()
        {
            if (_prefabRegistry != null && _prefabRegistry.GameManager != null) return _prefabRegistry.GameManager;
            return _gameManagerPrefab;
        }

        private async void Start()
        {
            // async void: an unhandled exception here would vanish into Unity's
            // synchronization context without any CluckWars-tagged log — guard it.
            try
            {
                if (ResolveChickenPrefab() == null)
                {
                    _log?.Error(Source, "Chicken prefab not assigned (neither PrefabRegistry.Chicken nor legacy slot).");
                    return;
                }

                var mode = _selection != null ? _selection.Mode : SessionMode.Solo;
                var sessionName = _selection != null ? _selection.SessionName : "cluck-lan";
                var chosenClass = _selection != null ? _selection.SelectedClass : ChickenClass.Warrior;

                _log?.Info(Source, $"Starting session: mode={mode}, session='{sessionName}', class={chosenClass}.");
                InitCornerPermutation(sessionName, mode);
                _networkService.OnPlayerJoined += HandlePlayerJoined;
                MatchSignals.HostStarting += HandleHostStarting;
                MatchSignals.ScreenClaimed += HandleScreenClaimed;

                switch (mode)
                {
                    case SessionMode.Host:
                        if (_selection != null && _selection.OpenToOnline) await _networkService.StartHostAsync(sessionName, openToOnline: true);
                        else await _networkService.StartHostAsync(sessionName);
                        break;
                    case SessionMode.Join when string.IsNullOrEmpty(sessionName):
                        // FIND A GAME: the room is not known until the runner is up, and the corners are seeded from its
                        // name, so the local spawn waits for it (HandlePlayerJoined defers, FinishRandomJoin spawns).
                        _deferLocalSpawn = true;
                        await _networkService.JoinRandomAsync();
                        FinishRandomJoin(mode);
                        break;
                    case SessionMode.Join:
                        await _networkService.JoinSessionAsync(sessionName);
                        break;
                    case SessionMode.Solo:
                    default:
                        await _networkService.StartSoloAsync();
                        break;
                }

                _log?.Debug(Source, $"Network start awaited (mode={mode}); runner is up.");

                TrySpawnGameManager();
                // This peer's master status is now known; only a later change is a promotion.
                var started = _networkService.IsReady ? _networkService.Runner : null;
                _lastSeenMaster = started != null ? started.IsSharedModeMasterClient : (bool?)null;

                if (mode == SessionMode.Solo)
                    TrySpawnBots();
            }
            catch (System.Exception e)
            {
                _log?.Error(Source, $"Session start failed: {e}");
            }
        }

        private void TrySpawnGameManager()
        {
            var gmPrefab = ResolveGameManagerPrefab();
            if (gmPrefab == null)
            {
                _log?.Warn(Source, "GameManager prefab not assigned — match has no timer / win condition.");
                return;
            }

            var runner = _networkService.Runner;
            if (runner == null) return;

            // Only the solo player or the Shared-mode master client spawns the manager (everyone else gets it
            // replicated), and only once StartGame has completed: IsRunning turns true while it is still
            // connecting, and a Spawn in that window throws inside Fusion and leaves a never-spawned manager.
            bool ready = _networkService.IsReady;
            bool solo = runner.GameMode == GameMode.Single;
            bool master = runner.IsSharedModeMasterClient;
            bool liveManager = ready && (solo || master) && DropDeadManagersAndFindLive();

            if (!MatchFlowRules.ShouldSpawnManager(ready, solo, master, liveManager))
            {
                _log?.Debug(Source,
                    !ready ? "Session not started (StartGame still connecting or failed); no GameManager spawn."
                    : liveManager ? "GameManager already in scene; skipping spawn."
                    : "Not master client; GameManager will replicate from the master.");
                return;
            }

            _log?.Info(Source, "Master client spawning GameManager.");
            runner.Spawn(gmPrefab, Vector3.zero, Quaternion.identity);
        }

        /// <summary>
        /// True when a spawned (valid) GameManager exists. A never-spawned instance (no valid NetworkObject,
        /// e.g. left by a Spawn that threw) is not a manager: it is destroyed so it cannot block the real one
        /// or be picked up by the HUD's lookup.
        /// </summary>
        private bool DropDeadManagersAndFindLive()
        {
            bool live = false;
            foreach (var gm in FindObjectsByType<GameManager>(FindObjectsSortMode.None))
            {
                if (gm.Object != null && gm.Object.IsValid) { live = true; continue; }
                _log?.Warn(Source, $"Dropping a never-spawned GameManager '{gm.name}' (no valid NetworkObject).");
                Destroy(gm.gameObject);
            }
            return live;
        }

        /// <summary>
        /// Couch mode A3: an online host's START (raised on the manager's state authority, this peer) fills every corner no
        /// player took with a CPU bird when the host picked CPU FILL. Once per session: later rounds keep the same bots.
        /// </summary>
        private void HandleHostStarting()
        {
            var runner = _networkService != null ? _networkService.Runner : null;
            if (runner == null || runner.GameMode == GameMode.Single || _botsSpawned) return;
            if (_selection == null || !_selection.FillWithBots) return;
            _cpuFillDone = true;
            var corners = ScreenSeatRules.BotCorners(_cornerPermutation, ReservedCornerMask(runner, _reservedAtStart), 3);
            if (corners.Length == 0) { _log?.Info(Source, "CPU FILL: every corner has a player; no bots this round."); return; }
            _log?.Info(Source, $"CPU FILL: {corners.Length} bot(s) for the empty corner(s) [{string.Join(",", corners)}].");
            TrySpawnBots(corners);
        }

        /// <summary>
        /// BL-262: a joining TV whose screen claim landed after START was reserved a corner as if it were a player, so CPU FILL
        /// left that corner empty. Once the claim lands, the corner is free again: fill it (and any other free corner, never
        /// past 3 bots). Runs on the manager's state authority, the peer that ran CPU FILL; nothing to do before START.
        /// </summary>
        private void HandleScreenClaimed(int screenPlayerId)
        {
            var runner = _networkService != null ? _networkService.Runner : null;
            if (runner == null || runner.GameMode == GameMode.Single || !_cpuFillDone) return;
            // Only a TV that START took for a player: a TV that joins later never held a corner, so it changes nothing.
            if (!_reservedAtStart.Remove(screenPlayerId)) return;
            int bots = BotsAlive();
            var corners = ScreenSeatRules.BotCorners(_cornerPermutation, ReservedCornerMask(runner, null), 3 - bots);
            if (corners.Length == 0) return;
            _log?.Info(Source, $"CPU FILL top-up: the TV SCREEN's claim landed after START; {corners.Length} bot(s) for corner(s) [{string.Join(",", corners)}].");
            SpawnBots(corners, firstIndex: bots);
            _botsSpawned = true;
        }

        /// <summary>Live bot chickens (decoys excluded).</summary>
        private static int BotsAlive()
        {
            int n = 0;
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c != null && c.Object != null && c.Object.IsValid && c.IsBot && !c.IsDecoy) n++;
            }
            return n;
        }

        /// <summary>How many bots a spawn makes: one per given corner online (CPU FILL), else the solo count; never more than 3.</summary>
        private int BotCount(int[] onCorners) => onCorners != null ? Mathf.Min(onCorners.Length, 3) : Mathf.Min(_soloBotsToSpawn, 3);

        /// <summary>
        /// Spawns AI bot chickens to fill the non-player corners: in solo mode, or online on the corners CPU FILL gives
        /// (<paramref name="onCorners"/>).
        /// Bots use <see cref="PlayerRef.None"/> as input authority so Fusion never
        /// feeds them player input; <see cref="BotController"/> drives them instead.
        /// </summary>
        private void TrySpawnBots(int[] onCorners = null)
        {
            if (_botsSpawned) return;
            _botsSpawned = true;
            SpawnBots(onCorners, firstIndex: 0);
        }

        /// <summary>The spawn itself, without the once-per-session guard: <see cref="TrySpawnBots"/> and the CPU FILL top-up.
        /// <paramref name="firstIndex"/> is the first bot's index (lineup slot and jitter), so a top-up continues the row.</summary>
        private void SpawnBots(int[] onCorners, int firstIndex)
        {
            if (onCorners == null && _soloBotsToSpawn <= 0) return;
            if (onCorners != null && onCorners.Length == 0) return;

            var runner = _networkService.Runner;
            if (runner == null) return;

            var chickenPrefab = ResolveChickenPrefab();
            if (chickenPrefab == null) return;

            // Free mode: Speedy → corner 1, Fatty → corner 2, Assassin → corner 3.
            var botClasses = ChickenClasses.SoloBotRoster;
            // Fixed mode: the lineup THE COOP showed (same seed, same rule), never the scene presets.
            bool fixedKits = ActiveLoadoutMode == LoadoutMode.Fixed;
            var lineup = fixedKits
                ? FixedKit.RollBotLineup(_selection != null ? _selection.SoloCornerSeed : 0, firstIndex + BotCount(onCorners),
                    _abilityRegistry != null ? _abilityRegistry.Passives : null, _selection?.DevBotSubclasses)
                : null;

            var mapGen   = MapGenerator.Instance;
            var spawnPts = mapGen != null ? mapGen.SpawnPoints : null;

            int count = firstIndex + BotCount(onCorners);
            for (int i = firstIndex; i < count; i++)
            {
                // Bots take permutation slots 1, 2, 3; slot 0 belongs to the solo player.
                // Online CPU FILL: the corners no player took (HandleHostStarting).
                int     cornerIdx = onCorners != null ? onCorners[i - firstIndex] : ShuffledCorner((i + 1) % 4);
                var     rolled    = lineup != null ? lineup[i] : null;
                if (fixedKits && rolled == null)
                    _log?.Error(Source, $"No specialization rolled for bot {i} (empty AbilityRegistrySO.Passives?): it spawns as " +
                        $"{botClasses[i % botClasses.Length]} on the Free path instead of a kit.");
                var     botClass  = rolled != null ? rolled.Subclass.ClassOf() : botClasses[i % botClasses.Length];
                Vector3 pos       = Vector3.zero;

                if (spawnPts != null && cornerIdx < spawnPts.Count)
                    pos = spawnPts[cornerIdx];

                // Safety jitter — mirrors HandlePlayerJoined so bots never stack.
                pos += new Vector3(
                    Mathf.Sin((i + 4) * 1.7f) * 0.25f,
                    0.05f,
                    Mathf.Cos((i + 4) * 1.7f) * 0.25f);

                // Roll a loadout preset OUTSIDE the lambda so the random pick is stable
                // for this spawn. botClass is loop-local, so capturing it directly is safe.
                BotLoadoutPreset loadout = default;
                bool haveLoadout = rolled == null && TryPickBotLoadout(botClass, out loadout);
                if (rolled == null && !haveLoadout)
                    _log?.Warn(Source, $"No bot loadout preset available for {botClass} — bot " +
                        "will run ability-less. Author rows on MatchBootstrapper._botLoadouts.");

                runner.Spawn(
                    chickenPrefab,
                    pos,
                    Quaternion.identity,
                    inputAuthority: PlayerRef.None,
                    onBeforeSpawned: (_, networkObject) =>
                    {
                        var ctrl = networkObject.GetComponent<ChickenController>();
                        if (ctrl != null)
                        {
                            ctrl.Class = botClass;
                            ctrl.IsBot = true;
                            ctrl.HomeCornerIndex = cornerIdx;
                        }



                        // Bots go through the SAME sanitiser as players. Preset filtering alone
                        // was not enough: a preset whose class flavor allowed Fatty still handed
                        // it Speedy-only Feather Trap, and slot reuse produced the same ability
                        // twice on Speedy (both observed live 2026-07-22). Routing both paths
                        // through one chokepoint is what actually guarantees the invariant.
                        var abilities = networkObject.GetComponent<AbilityController>();
                        if (abilities != null)
                        {
                            ResolveLegalLoadout(botClass,
                                rolled != null ? rolled : haveLoadout ? loadout.Passive : null,
                                haveLoadout ? loadout.Slot0 : null,
                                haveLoadout ? loadout.Slot1 : null,
                                haveLoadout ? loadout.Slot2 : null,
                                haveLoadout ? loadout.Slot3 : null,
                                out var botPassive, out var b0, out var b1, out var b2, out var b3);
                            abilities.SetSlots(botPassive, b0, b1, b2, b3);
                        }
                    });

                _log?.Info(Source, $"Spawning bot {i}: class={botClass}, corner={cornerIdx}, " +
                    $"loadout={(rolled != null ? rolled.name + " kit" : haveLoadout ? loadout.DisplayLabel : "(none)")}, pos={pos}.");
            }
        }

        /// <summary>
        /// Picks a random loadout preset the given class is allowed to roll (ROADMAP
        /// Phase R-Bot, BOT-3). Solo-only — bots exist only in single-player, so a plain
        /// <see cref="UnityEngine.Random"/> draw is fine (no cross-peer seeding needed,
        /// unlike the corner permutation). Skips presets with no abilities assigned.
        /// Returns false when the pool is empty or nothing is eligible for the class.
        /// </summary>
        private bool TryPickBotLoadout(ChickenClass cls, out BotLoadoutPreset preset)
        {
            preset = default;
            if (_botLoadouts == null || _botLoadouts.Length == 0) return false;

            // Gather eligible presets, then pick one uniformly.
            // A preset qualifies only if its own class flavor permits the class AND every
            // ability it carries is legal for that class under the ADR 0003 Decision 3 mask.
            // Without the second test a preset with an empty (= any class) flavor happily
            // handed Warrior-only Flying Peck to Speedy/Fatty/Assassin bots — observed live
            // 2026-07-22, and it silently voided the whole point of class-gated pools.
            var eligible = new System.Collections.Generic.List<BotLoadoutPreset>(_botLoadouts.Length);
            for (int i = 0; i < _botLoadouts.Length; i++)
            {
                var p = _botLoadouts[i];
                if (!p.HasAnyAbility || !p.AllowsClass(cls)) continue;
                if (!PresetIsClassLegal(p, cls)) continue;
                eligible.Add(p);
            }

            if (eligible.Count == 0)
            {
                // No authored preset is legal for this class — compose one from the pools
                // rather than spawning a bot with an off-class or empty loadout.
                if (_abilityRegistry != null)
                {
                    _abilityRegistry.ComposeDefaultLoadout(cls, out var common, out var c0, out var c1);
                    if (common != null || c0 != null)
                    {
                        preset = new BotLoadoutPreset
                        {
                            Name    = $"Composed({cls})",
                            Slot0   = common,
                            Slot1   = c0,
                            Slot2   = c1,
                            Passive = _abilityRegistry.GetDefaultPassiveForClass(cls),
                        };
                        _log?.Debug(Source, $"No legal bot preset for {cls} — composed 1 shared + 2 class abilities from the registry.");
                        return true;
                    }
                }
                return false;
            }

            preset = eligible[UnityEngine.Random.Range(0, eligible.Count)];
            return true;
        }

        /// <summary>
        /// The spawn chokepoint for players AND bots. In <see cref="LoadoutMode.Fixed"/> the specialization's kit IS the loadout
        /// (<see cref="FixedKit"/>; the selection's abilities are ignored); a malformed kit is an Error and falls through to the
        /// Free rules below, so a forager still gets its Peck. In Free this
        /// sanitises a chosen loadout into a legal one for <paramref name="cls"/>:
        /// <see cref="AbilityController.SlotCount"/> distinct, class-legal active abilities
        /// plus a class-legal passive, with the subclass's pre-equips pinned (Peck arrives only
        /// through the Peck slot, and never for a class that fails <c>ClassMayForage</c>).
        /// </summary>
        /// <remarks>
        /// <b>The Peck invariant is the important part.</b> Food only enters a chicken through
        /// Peck now, so a Warrior/Speedy/Fatty that spawns without it cannot score for the
        /// whole match — and nothing would log an error, because an unequipped ability is a
        /// perfectly ordinary state. Conversely the Assassin must never receive it: not being
        /// able to farm is the mechanical basis of the class being a predator.
        /// <para>
        /// Both directions are enforced <b>here</b>, at the single spawn chokepoint both bots
        /// and players pass through, rather than in the picker UI. That is the lesson of the
        /// 2026-07-22 live match that spawned a Warrior holding two Common abilities and an
        /// inert passive because nothing validated the selection on the way in.
        /// </para>
        /// <para>
        /// ⚠️ Hand-picked legality is <c>IsAllowedFor</c> for EVERY ability: AllowedClasses means
        /// "hand-selectable" and None means pre-equip-only. Peck is None-class, so a stray Peck in
        /// a selection or preset is always dropped here and the ONLY way a chicken gets one is
        /// the Peck-slot pre-equip (<see cref="PreEquippedLoadout.Resolve"/>). The Assassin rule is
        /// <see cref="PreEquippedLoadout.ClassMayForage"/>, not any ability's mask.
        /// </para>
        /// </remarks>
        private void ResolveLegalLoadout(ChickenClass cls,
            PassiveAbilitySO chosenPassive, AbilityBaseSO a0, AbilityBaseSO a1, AbilityBaseSO a2, AbilityBaseSO a3,
            out PassiveAbilitySO passive, out AbilityBaseSO slot0, out AbilityBaseSO slot1,
            out AbilityBaseSO slot2, out AbilityBaseSO slot3)
        {
            passive = chosenPassive; slot0 = a0; slot1 = a1; slot2 = a2; slot3 = a3;
            if (_abilityRegistry == null)
            {
                _log?.Warn(Source, $"ResolveLegalLoadout: no AbilityRegistrySO bound — passing {cls}'s " +
                    "selection through unsanitised. Assign AbilityRegistrySO in ProjectInstaller.");
                return;
            }

            // Passive must exist and be legal for this class; else fall back to the signature.
            if (passive == null || !AbilityRegistrySO.IsAllowedFor(passive, cls))
                passive = _abilityRegistry.GetDefaultPassiveForClass(cls);

            if (FixedKit.TryResolve(ActiveLoadoutMode, passive, out var kit, out var kitProblem))
            {
                slot0 = kit[0]; slot1 = kit[1]; slot2 = kit[2]; slot3 = kit[3];
                // merge.ps1 reads this line: it proves a kit equipped, and how many of the 8 a session exercised.
                _log?.Info(Source, $"Kit equip subclass={passive.Subclass} slots={kit[0].name},{kit[1].name},{kit[2].name},{kit[3].name}");
                return;
            }
            if (kitProblem != null)
                _log?.Error(Source, $"ResolveLegalLoadout: the fixed kit is unusable ({kitProblem}) so {cls} loses it and spawns " +
                    "on the Free loadout rules instead. Fix the kit in the Balance Editor.");

            int activeSlots = AbilityController.SlotCount;

            var peck = _abilityRegistry.ActiveAbilities.FirstOrDefault(a => Abilities.AbilityJobs.Is(a, Abilities.AbilityJob.Peck));

            // Sanitise: genuine, class-legal (AllowedClasses, so pre-equip-only None abilities are
            // dropped too), distinct picks, in the order supplied. The pre-equips are then pinned
            // to their locked slots below; only the remaining picks keep the player's order.
            var picked = new System.Collections.Generic.List<AbilityBaseSO>(activeSlots);
            foreach (var a in new[] { a0, a1, a2, a3 })
            {
                if (picked.Count >= activeSlots) break;
                if (a == null || picked.Contains(a)) continue;
                // Peck is reachable ONLY through the Peck slot, whatever its mask says.
                if (Abilities.AbilityJobs.Is(a, Abilities.AbilityJob.Peck) || !AbilityRegistrySO.IsAllowedFor(a, cls)) continue;
                picked.Add(a);
            }

            // The chosen specialization's two pre-equipped slots — Peck slot + Signature slot —
            // resolved by the one shared rule, PreEquippedLoadout.Resolve. A forager whose
            // passive authored no legal Peck-slot ability still gets the plain Peck.
            var allAbilities = _abilityRegistry.All;
            PreEquippedLoadout.Resolve(cls, passive, allAbilities, peck, out var peckSlot, out var signature);

            if (passive != null)
            {
                // Data problems the resolver papers over deterministically — surface them.
                foreach (var (slotName, claims) in new[]
                {
                    ("Peck", PreEquippedLoadout.PeckSlotClaimants(allAbilities, passive.Subclass)),
                    ("Signature", PreEquippedLoadout.SignatureClaimants(allAbilities, passive.Subclass)),
                })
                {
                    if (claims.Count > 1)
                        _log?.Warn(Source, $"ResolveLegalLoadout: {claims.Count} abilities claim {passive.name}'s {slotName} slot " +
                            $"({string.Join(", ", claims.Select(c => c.name))}) — using '{claims[0].name}'. Fix the slot columns in the Balance Editor.");
                    if (claims.Count > 0 && !PreEquippedLoadout.IsLegalPreEquip(claims[0], cls))
                        _log?.Warn(Source, $"ResolveLegalLoadout: {passive.name}'s {slotName}-slot ability '{claims[0].name}' " +
                            $"is not legal for {cls} (the {cls} cannot forage) — " +
                            (slotName == "Peck" && peckSlot != null ? "falling back to the plain Peck." : "ignoring it."));
                    if (slotName == "Signature" && claims.Count > 0 && Abilities.AbilityJobs.Is(claims[0], Abilities.AbilityJob.Peck))
                        _log?.Warn(Source, $"ResolveLegalLoadout: {passive.name}'s Signature slot holds Peck '{claims[0].name}' — " +
                            "Peck belongs in the Peck slot; ignoring it.");
                }
            }

            // Pre-equips are NOT filtered by AllowedClasses (an off-class pre-equip is a design
            // choice), and they are inserted below, after sanitising — so they survive it.
            // The sanitiser above already dropped every Peck (None-class), so the only Peck that
            // can reach the loadout is the Peck-slot pre-equip.

            // Pre-equips are LOCKED to deterministic slots — Peck slot 0, signature 1 (or 0 when
            // there is no Peck slot) — wherever the incoming selection had them. Take any copy out
            // of the picks first, then insert signature before Peck so Peck ends up in front.
            // (The picker enforces the same positions; this is the authority for bots, presets and
            // malformed selections.)
            if (signature != null) picked.Remove(signature);
            if (peckSlot != null) picked.Remove(peckSlot);

            if (signature != null)
            {
                if (picked.Count >= activeSlots) picked.RemoveAt(picked.Count - 1);
                picked.Insert(0, signature);
                _log?.Debug(Source, $"ResolveLegalLoadout: forced {cls}'s signature '{signature.name}' into its locked slot.");
            }

            if (peckSlot != null)
            {
                if (picked.Count >= activeSlots) picked.RemoveAt(picked.Count - 1);
                picked.Insert(0, peckSlot);
                _log?.Debug(Source, $"ResolveLegalLoadout: forced {cls}'s Peck-slot ability '{peckSlot.name}' into slot 0.");
            }

            // Backfill ONLY what sanitising left missing, from everything legal for this class.
            if (picked.Count < activeSlots)
            {
                var fillPool = _abilityRegistry.ActiveAbilities
                    .Where(a => a != null && !(Abilities.AbilityJobs.Is(a, Abilities.AbilityJob.Peck)) && AbilityRegistrySO.IsAllowedFor(a, cls));
                foreach (var fill in fillPool)
                {
                    if (picked.Count >= activeSlots) break;
                    if (picked.Contains(fill)) continue;
                    picked.Add(fill);
                }
            }

            if (!PreEquippedLoadout.ClassMayForage(cls) && picked.RemoveAll(a => Abilities.AbilityJobs.Is(a, Abilities.AbilityJob.Peck)) > 0)
            {
                // Belt and braces: the resolver never yields a Peck for a class that cannot
                // forage and the sanitiser/backfill skip every Peck, so reaching here means a rule
                // above disagrees with ClassMayForage. Worth a line in the log.
                _log?.Warn(Source, $"ResolveLegalLoadout: stripped a Peck from {cls}, which cannot forage.");
            }

            if (picked.Count < activeSlots)
            {
                _log?.Warn(Source, $"ResolveLegalLoadout: only resolved {picked.Count}/{activeSlots} legal " +
                    $"abilities for {cls} after sanitising + backfill — AbilityRegistrySO has too few entries " +
                    $"legal for {cls}. This bot/player will spawn under-equipped.");
            }

            slot0 = picked.Count > 0 ? picked[0] : null;
            slot1 = picked.Count > 1 ? picked[1] : null;
            slot2 = picked.Count > 2 ? picked[2] : null;
            slot3 = picked.Count > 3 ? picked[3] : null;
        }

        /// <summary>
        /// Every ability the preset carries must be equippable by <paramref name="cls"/>
        /// (ADR 0003 Decision 3). Empty slots are fine; an off-class ability disqualifies the
        /// whole preset. Slot2 is only equipped on Combo Assassins, but it is validated here
        /// too so a preset can never leak an off-class ability into that slot either.
        /// </summary>
        private static bool PresetIsClassLegal(in BotLoadoutPreset p, ChickenClass cls)
        {
            return SlotIsLegal(p.Slot0, cls) && SlotIsLegal(p.Slot1, cls)
                && SlotIsLegal(p.Slot2, cls) && SlotIsLegal(p.Slot3, cls);

            static bool SlotIsLegal(AbilityBaseSO a, ChickenClass c) =>
                a == null || AbilityRegistrySO.IsAllowedFor(a, c);
        }

        private void OnDestroy()
        {
            if (_networkService != null)
                _networkService.OnPlayerJoined -= HandlePlayerJoined;
            MatchSignals.HostStarting -= HandleHostStarting;
            MatchSignals.ScreenClaimed -= HandleScreenClaimed;
        }

        /// <summary>
        /// One bot loadout option, <see cref="LoadoutMode.Free"/> only. Authored as inspector rows on
        /// <see cref="MatchBootstrapper"/>; a bot rolls a random preset whose
        /// <see cref="AllowedClasses"/> permits its class. <see cref="Slot2"/> is only
        /// equipped on Assassin bots (the Combo 3rd slot).
        /// </summary>
        /// <remarks>
        /// <see cref="AllowedClasses"/> is <b>bot-AI flavor only</b> — it shapes how bots
        /// feel and must NOT be reused to gate the player ability-selection UI. Per GDD
        /// §7.1, players face no class-based ability restrictions.
        /// </remarks>
        [System.Serializable]
        public struct BotLoadoutPreset
        {
            [Tooltip("Display name — inspector readability + logs only.")]
            public string Name;

            [Tooltip("Class passive (optional; falls back to class signature passive if null).")]
            public PassiveAbilitySO Passive;

            [Tooltip("Slot-0 ability (typically Offense).")]
            public AbilityBaseSO Slot0;

            [Tooltip("Slot-1 ability (typically Defense or Escape).")]
            public AbilityBaseSO Slot1;

            [Tooltip("Slot-2 ability. Optional.")]
            public AbilityBaseSO Slot2;

            [Tooltip("Slot-3 ability. Optional. Note ResolveLegalLoadout forces Peck into the "
                + "loadout of any class that can forage, so a preset that leaves this empty "
                + "still ends up with four abilities.")]
            public AbilityBaseSO Slot3;

            [Tooltip("Classes allowed to roll this preset. Empty = all classes. Bot-AI flavor " +
                "only — does NOT affect player ability selection (GDD §7.1).")]
            public ChickenClass[] AllowedClasses;

            /// <summary>True if <paramref name="cls"/> may roll this preset (empty list = all).</summary>
            public bool AllowsClass(ChickenClass cls)
            {
                if (AllowedClasses == null || AllowedClasses.Length == 0) return true;
                for (int i = 0; i < AllowedClasses.Length; i++)
                    if (AllowedClasses[i] == cls) return true;
                return false;
            }

            public bool HasAnyAbility => Slot0 != null || Slot1 != null || Slot2 != null;

            public string DisplayLabel => string.IsNullOrEmpty(Name) ? "(unnamed)" : Name;
        }

        // FIND A GAME (couch mode A3): the local spawn waits until the random room's name seeds the corners.
        private bool _deferLocalSpawn;
        private NetworkRunner _deferredRunner;
        private PlayerRef _deferredPlayer = PlayerRef.None;

        /// <summary>
        /// FIND A GAME landed in a room (joined or created): its real name seeds the corners like a code would, becomes the
        /// selection's session name (the waiting room shows it as the code, so friends can still join by it), and the local
        /// chicken that waited for it spawns now.
        /// </summary>
        private void FinishRandomJoin(SessionMode mode)
        {
            _deferLocalSpawn = false;
            var runner = _networkService.Runner;
            string name = runner != null && runner.SessionInfo != null ? runner.SessionInfo.Name : null;
            if (string.IsNullOrEmpty(name))
            {
                _log?.Error(Source, "FIND A GAME: the runner has no session name after start; the corners use an empty seed.");
                name = string.Empty;
            }
            else _log?.Info(Source, $"FIND A GAME landed in '{name}'.");
            if (_selection != null) _selection.SessionName = name;
            InitCornerPermutation(name, mode);
            if (_deferredPlayer != PlayerRef.None && _deferredRunner != null)
            {
                var r = _deferredRunner; var p = _deferredPlayer;
                _deferredRunner = null; _deferredPlayer = PlayerRef.None;
                HandlePlayerJoined(r, p);
            }
        }

        private void HandlePlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            // Only the local player spawns their own chicken; remote chickens
            // are spawned by their own peer and replicated here automatically.
            // (The old `GameMode.Single` shortcut was too broad — it treated
            // every PlayerRef as local, which triggered duplicate spawns when
            // Fusion fired additional OnPlayerJoined events.)
            _log?.Debug(Source, $"OnPlayerJoined player={player} local={runner.LocalPlayer} mode={runner.GameMode}.");
            if (player != runner.LocalPlayer) return;
            if (_deferLocalSpawn)
            {
                _deferredRunner = runner; _deferredPlayer = player;
                _log?.Debug(Source, $"FIND A GAME: {player} spawns once the room's name seeds the corners.");
                return;
            }
            if (_selection != null && runner.GameMode != GameMode.Single && ScreenSeatRules.IsScreen(_selection.Mode, _selection.TvScreen))
            {
                // Couch mode: this peer is the TV SCREEN. It joins the session (it hosts it) but plays no chicken.
                _log?.Info(Source, $"TV SCREEN: {player} is the shared screen; no chicken spawned for it.");
                return;
            }
            if (!_spawnedPlayers.Add(player))
            {
                _log?.Warn(Source, $"HandlePlayerJoined: already spawned {player} — ignoring duplicate.");
                return;
            }

            int homeCorner = PickSpawnCorner(runner, player);
            if (homeCorner < 0) return;
            var pos = SpawnPositionForCorner(homeCorner);

            // Defensive: nudge spawn slightly up + per-player horizontally so that
            // even if SpawnPositionForCorner collapses to the same XZ (degenerate
            // SpawnPoints, all-zero fallback, …), two chickens don't spawn
            // perfectly overlapping. CharacterController vs CharacterController
            // collision otherwise leaves the losing chicken drifting in one
            // direction indefinitely — exactly the "non-hosts can't steer" bug.
            var safetyJitter = new Vector3(
                Mathf.Sin(player.PlayerId * 1.7f) * 0.25f,
                0.05f * (1 + Mathf.Abs(player.PlayerId)),  // tiny per-player vertical stagger
                Mathf.Cos(player.PlayerId * 1.7f) * 0.25f);
            pos += safetyJitter;

            var chosenClass = _selection != null ? _selection.SelectedClass : ChickenClass.Warrior;
            _log?.Info(Source,
                $"Spawning chicken: class={chosenClass}, " +
                $"player={player} (PlayerId={player.PlayerId}), " +
                $"pos={pos}, mapGen={(_mapGenerator != null ? "present" : "missing")}, " +
                $"spawnPoints={(_mapGenerator != null && _mapGenerator.SpawnPoints != null ? _mapGenerator.SpawnPoints.Count : 0)}.");

            runner.Spawn(
                ResolveChickenPrefab(),
                pos,
                Quaternion.identity,
                player,
                onBeforeSpawned: (_, networkObject) =>
                {
                    // Set the Networked Class before Spawned() runs so every peer sees the
                    // chosen class on first read and can resolve stats / tint correctly.
                    var controller = networkObject.GetComponent<ChickenController>();
                    if (controller != null)
                    {
                        controller.Class = chosenClass;
                        controller.HomeCornerIndex = homeCorner;

                        // The public nameplate (D5b): cosmetic, set once here, on the owner's own chicken only
                        // (bots never get one), so it replicates from tick zero. Empty strings = no plate.
                        if (_selection != null &&
                            !controller.StampPlate(_selection.PublicPlateName, _selection.PublicPlateTitleKey))
                        {
                            _log?.Warn(Source, "The public nameplate does not fit the wire format; this chicken spawns without one " +
                                "(rivals see the P{n} tag).");
                        }
                    }



                    // Apply player-chosen abilities, sanitised against the class pools so an
                    // off-class or malformed selection can never reach the world: up to N
                    // freely-chosen legal abilities (Common optional, per the 2026-07-27
                    // design directive superseding GDD §7.1-7.2) plus a mandatory class passive.
                    if (_selection != null)
                    {
                        var abilityCtrl = networkObject.GetComponent<AbilityController>();
                        ResolveLegalLoadout(chosenClass,
                            _selection.Passive, _selection.Ability0, _selection.Ability1,
                            _selection.Ability2, _selection.Ability3,
                            out var passive, out var s0, out var s1, out var s2, out var s3);
                        abilityCtrl?.SetSlots(passive, s0, s1, s2, s3);
                    }
                });
        }

        /// <summary>
        /// The shuffled corner index (0..3) for a player — single source of truth
        /// shared by spawn-position selection and <c>HomeCornerIndex</c> stamping.
        /// Single mode: the human always takes permutation slot 0 (bots take 1–3).
        /// Shared mode (CW-233): the slot comes from the player's PlayerId
        /// (<see cref="CornerSlotRules.PreferredSlot"/>), never from its index in this
        /// peer's view of <c>runner.ActivePlayers</c> — that view depends on which
        /// joins had arrived, so two joiners could each compute the same index. Then
        /// <see cref="CornerSlotRules.Resolve"/> scans forward past corners already
        /// stamped on a live chicken (a rejoin's PlayerId 5+ wraps onto a used slot).
        /// Returns -1 when all corners are taken (5th joiner) so the caller refuses the spawn.
        /// </summary>
        private int PickSpawnCorner(NetworkRunner runner, PlayerRef player)
        {
            if (runner.GameMode == GameMode.Single) return ShuffledCorner(0);

            // Residual race: a forward scan only sees replicated chickens, so two joiners whose preferred corners are
            // both taken (rejoins) can still scan onto the same free one; GameManager's invariant Warn surfaces it.
            int corner = CornerSlotRules.Resolve(CornerSlotRules.PreferredSlot(player.PlayerId), _cornerPermutation, OccupiedCornerMask());
            if (corner < 0) _log?.Error(Source, $"Spawn refused for {player}: all 4 corners are occupied.");
            return corner;
        }

        /// <summary>
        /// The corners CPU FILL must leave alone: the live chickens' corners plus the one each present real player that
        /// has no chicken yet will take (<see cref="CornerSlotRules.ReservedMask"/>). The screen never gets a bird.
        /// </summary>
        private int ReservedCornerMask(NetworkRunner runner, System.Collections.Generic.HashSet<int> waitingOut)
        {
            var gm = GameManager.Instance;
            var haveBird = new System.Collections.Generic.HashSet<int>();
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c == null || c.Object == null || !c.Object.IsValid || c.IsDecoy || c.IsBot) continue;
                haveBird.Add(c.Object.InputAuthority.PlayerId);
            }
            var waiting = new System.Collections.Generic.List<int>(4);
            foreach (var p in runner.ActivePlayers)
                if (p.IsRealPlayer && (gm == null || !gm.IsScreen(p)) && !haveBird.Contains(p.PlayerId)) waiting.Add(p.PlayerId);
            waiting.Sort();
            if (waitingOut != null) { waitingOut.Clear(); waitingOut.UnionWith(waiting); }
            return CornerSlotRules.ReservedMask(waiting, _cornerPermutation, OccupiedCornerMask());
        }

        /// <summary>Bit c set when any live, non-decoy chicken has corner c stamped.</summary>
        private static int OccupiedCornerMask()
        {
            int mask = 0;
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c == null || c.Object == null || !c.Object.IsValid) continue;
                if (c.IsDecoy) continue;
                if (c.HomeCornerIndex >= 0 && c.HomeCornerIndex < CornerAssignment.Corners) mask |= 1 << c.HomeCornerIndex;
            }
            return mask;
        }

        private Vector3 SpawnPositionForCorner(int corner)
        {
            // Prefer MapGenerator's computed corners. Lookup is cached; null check
            // re-resolves if the MapGenerator was added after Start ran.
            if (_mapGenerator == null) _mapGenerator = MapGenerator.Instance;
            if (_mapGenerator != null && _mapGenerator.SpawnPoints != null && _mapGenerator.SpawnPoints.Count > 0)
            {
                var points = _mapGenerator.SpawnPoints;
                return points[corner % points.Count];
            }

            // Legacy fallback for scenes without a MapGenerator.
            if (_legacySpawnPoints == null || _legacySpawnPoints.Length == 0)
                return Vector3.zero;

            var legacy = _legacySpawnPoints[corner % _legacySpawnPoints.Length];
            return legacy != null ? legacy.position : Vector3.zero;
        }

        // ---- Corner randomisation -----------------------------------------------

        /// <summary>
        /// Returns the shuffled corner index for a given raw slot (0–3).
        /// Falls back to the identity mapping if the permutation hasn't been
        /// initialised yet (safety guard).
        /// </summary>
        private int ShuffledCorner(int rawSlot)
        {
            if (_cornerPermutation == null) return rawSlot;
            return _cornerPermutation[rawSlot % _cornerPermutation.Length];
        }

        /// <summary>
        /// Builds <see cref="_cornerPermutation"/> (<see cref="CornerAssignment"/>, the same rule the menu
        /// Coop colours its seats with, round-2 finding 1).
        /// <para>
        /// <b>Solo</b>: seeded from <see cref="ISessionSelectionService.SoloCornerSeed"/>, which the menu
        /// rolls each time THE COOP opens: a fresh layout every session that the lobby already showed.
        /// <b>Online</b>: seeded from the session name so every peer computes the
        /// identical shuffle and assigns the same corner to each player.
        /// </para>
        /// </summary>
        private void InitCornerPermutation(string sessionName, SessionMode mode)
        {
            int soloSeed = _selection != null ? _selection.SoloCornerSeed : new System.Random().Next();
            _cornerPermutation = CornerAssignment.Permutation(CornerAssignment.SeedFor(mode, sessionName, soloSeed));

            _log?.Info(Source,
                $"Corner permutation [{string.Join(",", _cornerPermutation)}] " +
                $"(seed={(mode == SessionMode.Solo ? "solo " + soloSeed : sessionName)}).");
        }

        private float _lastPromotionPollTime;
        // Master status last seen while the session was ready; null = not observed yet (see IsMasterPromotion).
        private bool? _lastSeenMaster;

        private void Update()
        {
            var runner = _networkService != null ? _networkService.Runner : null;
            if (runner == null || !_networkService.IsReady)
            {
                _lastSeenMaster = null;
                return;
            }

            if (Time.time - _lastPromotionPollTime >= 1.0f)
            {
                _lastPromotionPollTime = Time.time;
                bool isMaster = runner.IsSharedModeMasterClient;
                if (MatchFlowRules.IsMasterPromotion(_lastSeenMaster, isMaster))
                {
                    _log?.Info(Source, "Local peer promoted to Master Client. Re-arming match generators.");
                    TrySpawnGameManager();

                    var mapGen = MapGenerator.Instance;
                    if (mapGen != null)
                    {
                        mapGen.ReArmForMasterPromotion();
                    }
                }
                _lastSeenMaster = isMaster;
            }
        }
    }
}
