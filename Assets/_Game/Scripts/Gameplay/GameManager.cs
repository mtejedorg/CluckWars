using CluckWars.Audio;
using CluckWars.Balance;
using CluckWars.Injection;
using CluckWars.Logging;
using CluckWars.Services;
using CluckWars.Progression;
using Fusion;
using UnityEngine;
using Zenject;
using LogLevel = CluckWars.Logging.LogLevel;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// High-level match lifecycle for a single round. Master-client owned scene
    /// NetworkObject. Drives the state machine
    /// (<see cref="MatchState.WaitingForPlayers"/> → <see cref="MatchState.Starting"/>
    /// → <see cref="MatchState.Active"/>
    /// → <see cref="MatchState.Ended"/>), counts down the match timer, and runs the
    /// win-condition check (first to <c>FoodTargetToWin</c> OR most food when the
    /// timer expires).
    /// </summary>
    /// <remarks>
    /// Phase 7b adds per-player base ownership: the master client polls every
    /// FixedUpdateNetwork tick, finds players without an assigned base, and
    /// stamps them onto the first unowned <see cref="PlayerBase"/>. Win condition
    /// then skips unowned bases so a stray scene-baked base can't trigger a
    /// PlayerRef.None winner. <see cref="ChickenCargo"/> deposits filter by
    /// <see cref="PlayerBase.Owner"/> so only the player's own base accepts
    /// their deposits.
    /// </remarks>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class GameManager : NetworkBehaviour, IRoundSnapshotSource
    {
        private const string Source = "GameManager";

        [Networked] public MatchState State { get; set; }
        [Networked] public TickTimer MatchTimer { get; set; }
        [Networked] public PlayerRef WinnerPlayer { get; set; }
        /// <summary>Corner (0..3) of the winning base; -1 = no winner. Carries the
        /// winner's identity when a bot wins (WinnerPlayer stays None for bots).</summary>
        [Networked] public int WinnerCorner { get; set; } = -1;
        [Networked] public float WinnerFoodTotal { get; set; }
        [Networked] public TickTimer IntroTimer { get; set; }
        [Networked] public MatchEventKind ActiveEvent { get; set; }
        /// <summary>Bumped every time a round enters <see cref="MatchState.Starting"/>, so a peer's
        /// "settled" report (<see cref="RPC_ReportSettled"/>) always names the GET READY it belongs to.</summary>
        [Networked] public byte StartRound { get; set; }
        /// <summary>During <see cref="MatchState.Starting"/>, after <see cref="IntroArmGate.WaitingNoticeSeconds"/>:
        /// the first player the room still waits for (GET READY shows "Waiting for {name}"); None otherwise.</summary>
        [Networked] public PlayerRef WaitingFor { get; set; }
        /// <summary>The simulation tick (<c>Tick.Raw</c>) of the last <see cref="ResetWorldForNewRound"/> (0 = never reset;
        /// stored as int because the Fusion weaver rejects a <c>[Networked] Tick</c>, and Raw ordering is tick ordering). It is both
        /// the trigger and the cut-off: every peer that is not the state authority raises <see cref="MatchSignals.RoundReset"/>
        /// when it sees this change (<see cref="RoundResetObservation"/>; the authority raises it inside the reset), and a
        /// zone / decoy despawns only if it spawned at or before this tick (<see cref="RoundResetObservation.OutlivedReset"/>),
        /// so one cast on a stalled peer that sees the new round before its Render raised the signal is never caught.
        /// Protocol: one int added to this object's networked layout (B10, 2026-10-22).</summary>
        [Networked] public int ResetTickRaw { get; private set; }
        /// <summary>Couch mode (TV SCREEN): the player that is the shared screen, a real session member that never gets a
        /// chicken (<see cref="ScreenSeatRules"/>); None when the session has no screen. A screen that hosts sets it in
        /// <see cref="Spawned"/>; a screen that joins claims it with <see cref="RPC_ClaimScreen"/>. One screen per session.
        /// Protocol: one PlayerRef and one RPC added to this object's networked layout (version 4, feature/couch-tv).</summary>
        [Networked] public PlayerRef ScreenPlayer { get; set; }

        /// <summary>True when <paramref name="player"/> is the session's shared screen (<see cref="ScreenPlayer"/>).</summary>
        public bool IsScreen(PlayerRef player) => ScreenPlayer != PlayerRef.None && player == ScreenPlayer;

        [Tooltip("Pre-match \"3, 2, 1, GO!\" intro window (seconds). Match timer is offset by this so the actual playable duration matches MatchConfigSO.MatchDurationSeconds.")]
        [Min(0f)]
        [SerializeField] private float _introSeconds = 3f;

        private MatchConfigSO _config;
        // Local readiness of THIS peer's arena (warm-up behind the cover); bound in GameInstaller. Null = a wiring bug (logged once).
        private IArenaReadiness _arenaReadiness;
        private bool _warnedNoReadiness;
        private bool _warnedNoBalance;

        /// <summary>The live match tunables, for the few systems outside this class that need
        /// them (AssassinExecute's bounty). Null before Zenject injection completes.</summary>
        public MatchConfigSO Config => _config;
        private ILogService _log;
        private IAudioService _audio;
        private AudioRegistrySO _audioReg;
        private PrefabRegistrySO _prefabRegistry;
        private ISessionSelectionService _session;
        private IMatchEventSink _matchEvents;
        private RoundAnnouncer _roundAnnouncer;
        // Optional: only the round journal's balance hash reads it (GameInstaller already reports a missing book).
        private BalanceBook _balance;
        private float _winCheckIntervalSeconds = 0.25f;
        private float _nextWinCheckTime;

        // Authority-only, local: the Starting -> Active gate. Fed from Render (it measures rendered
        // frames), consumed in FixedUpdateNetwork (the only place the timers are written).
        private IntroArmGate _introArmGate;
        private bool _introArmRequested;
        // Authority-only: who has reported settled for this StartRound, and who GET READY names next tick.
        private readonly System.Collections.Generic.HashSet<PlayerRef> _settledPlayers = new();
        private PlayerRef _pendingWaitingFor = PlayerRef.None;

        // Every peer, local: this peer's own settle during Starting, reported once per StartRound.
        private SettleTracker _localSettle;
        private int _localSettleRound = -1;
        private bool _localSettleReported;

        // Every peer, local: the start / end audio this peer plays for itself.
        private readonly MatchAudioCueTracker _audioCues = new();

        // Every peer, local: observes ResetTickRaw so non-authority peers raise MatchSignals.RoundReset (B10).
        private ChangeDetector _resetDetector;
        private PropertyReader<int> _resetTickReader;

        public float MatchDurationSeconds => _config != null ? _config.MatchDurationSeconds : 180f;
        public int FoodTargetToWin => _config != null ? _config.FoodTargetToWin : 110;
        /// <summary>Playable seconds left when the comeback event fires (MatchConfig); 0 = disabled, which is
        /// also what an uninjected manager reads (no event rather than one at a guessed time).</summary>
        public float ComebackEventSecondsLeft => _config != null ? _config.ComebackEventSecondsLeft : 0f;

        /// <summary>
        /// Static singleton accessor — there's one <see cref="GameManager"/> per
        /// session and it's the canonical "is the match running" gate that
        /// chicken / combat / ability systems poll each tick. Null in lobby
        /// before the master client has spawned it, and between matches.
        /// </summary>
        public static GameManager Instance { get; private set; }

        /// <summary>
        /// True only when the playable phase of a round is active: <c>State == Active</c>
        /// and we're past the intro countdown. Chickens / combat / abilities gate
        /// on this so the lobby (<see cref="MatchState.WaitingForPlayers"/>), the GET READY
        /// settle (<see cref="MatchState.Starting"/>), intro window, and end screen all freeze gameplay.
        /// </summary>
        public bool IsMatchRunning => State == MatchState.Active && !IsIntroActive;

        /// <summary>
        /// True when this peer may press PLAY AGAIN right now: it holds state authority (the
        /// host / master client, or the solo player) and the round has ended. Drives the
        /// post-match overlay's button enable state; see <see cref="MatchFlowRules.CanPlayAgain"/>.
        /// </summary>
        public bool CanRequestPlayAgain => MatchFlowRules.CanPlayAgain(HasStateAuthority, State);

        // Every peer, local: the simulation time this peer first saw the current round as Ended; null while it is not.
        // Not replicated: each peer counts the bank grace from what it sees, and the base's authority has the last word.
        private float? _endSeenAt;

        // Every peer, local: each claimed base's total by corner, taken with _endSeenAt and cleared with it.
        private readonly System.Collections.Generic.Dictionary<int, float> _endTotals = new System.Collections.Generic.Dictionary<int, float>();

        /// <summary>
        /// Each claimed base's total (by corner) when this peer first saw the round as Ended; empty while it is not.
        /// Whether the top was shared is decided from these, never from what banked in the grace (BL-318).
        /// </summary>
        public System.Collections.Generic.IReadOnlyDictionary<int, float> EndTotals => _endTotals;

        private void ObserveEnd()
        {
            if (State != MatchState.Ended)
            {
                _endSeenAt = null;
                _endTotals.Clear();
                return;
            }
            if (_endSeenAt.HasValue) return;

            _endSeenAt = (float)Runner.SimulationTime;
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
                if (bases[i] != null && bases[i].IsClaimed) _endTotals[bases[i].CornerIndex] = bases[i].FoodTotal;
        }

        /// <summary>Seconds since this peer saw the match end; 0 while it is not ended.</summary>
        public float SecondsSinceEnd
        {
            get
            {
                ObserveEnd();
                return _endSeenAt.HasValue ? (float)Runner.SimulationTime - _endSeenAt.Value : 0f;
            }
        }

        /// <summary>
        /// May a deposit still be banked (<see cref="BaseDepositRules.BankOpen"/>)? The one question the base and the
        /// depositing chicken both ask. True with no live manager: no match, so none has ended.
        /// </summary>
        public static bool BankOpenNow
        {
            get
            {
                var gm = Instance;
                if (gm == null || gm.Object == null || !gm.Object.IsValid) return true;
                return BaseDepositRules.BankOpen(gm.State != MatchState.Ended, gm.SecondsSinceEnd);
            }
        }

        /// <summary>
        /// The ended match was won by reaching the food goal, not on the clock (BL-325). Read from
        /// <see cref="MatchTimer"/>: a goal win clears it, a timer win leaves the expired timer in place.
        /// </summary>
        public bool EndedOnTarget => State == MatchState.Ended && !MatchTimer.IsRunning;

        /// <summary>True while the pre-match intro countdown is running.</summary>
        public bool IsIntroActive => IntroTimer.IsRunning && !IntroTimer.Expired(Runner);

        /// <summary>Seconds left on the intro countdown, or 0 if not in intro.</summary>
        public float IntroRemaining => IsIntroActive ? (IntroTimer.RemainingTime(Runner) ?? 0f) : 0f;

        /// <summary>
        /// Playable seconds remaining (excludes the pre-match intro window).
        /// During the intro this freezes at <c>MatchDurationSeconds</c> so the
        /// HUD doesn't tick down before "GO!".
        /// </summary>
        public float TimeRemaining
        {
            get
            {
                if (State != MatchState.Active) return 0f;
                float matchRemain = MatchTimer.RemainingTime(Runner) ?? 0f;
                return Mathf.Max(0f, matchRemain - IntroRemaining);
            }
        }

        [Inject]
        public void Construct(MatchConfigSO config, ILogService log, IAudioService audio, AudioRegistrySO audioReg, PrefabRegistrySO prefabRegistry, IMatchEventSink matchEvents,
            [InjectOptional] IArenaReadiness arenaReadiness = null, [InjectOptional] BalanceBook balance = null)
        {
            _arenaReadiness = arenaReadiness;
            _balance = balance;
            _config = config;
            _log = log;
            _audio = audio;
            _audioReg = audioReg;
            _prefabRegistry = prefabRegistry;
            _matchEvents = matchEvents;
        }

        /// <summary>Optional: only the TV SCREEN flag is read (<see cref="ScreenPlayer"/>). A separate method so the test
        /// paths that call <see cref="Construct"/> by hand keep their signature.</summary>
        [Inject]
        public void InjectSession([InjectOptional] ISessionSelectionService session = null) => _session = session;

        public override void Spawned()
        {
            SelfInject.Ensure(this, _log != null);

            // Fresh per session, so a new session re-applies the first-observation rule
            // (a late joiner walking into an Active round still gets RoundStarted). Spawned must never
            // throw over a missing sink — the match has to start regardless — so without one the
            // announcer stays null (LateUpdate no-ops) and the wiring bug is reported once.
            if (_matchEvents != null)
            {
                _roundAnnouncer = new RoundAnnouncer(_matchEvents, this, _log);
            }
            else
            {
                _log?.Error(Source, "IMatchEventSink was not injected, so round start/end will not be announced " +
                    "to progression this session. Check the IMatchEventSink binding in ProjectInstaller.");
            }

            Instance = this;

            // Baseline = the state this copy spawned with; Render reports every later ResetTickRaw change.
            _resetDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _resetTickReader = GetPropertyReader<int>(nameof(ResetTickRaw));
            if (RoundResetObservation.ShouldRaiseOnSpawn(HasStateAuthority, ResetTickRaw))
                RaiseObservedRoundReset(ResetTickRaw, "spawned after a reset (a fresh manager that cleaned a dirty world, or a late join)");

            // Master client behavior:
            // - Solo (GameMode.Single): auto-start. There's no one to wait for.
            // - Shared mode: stay in WaitingForPlayers (lobby). Host clicks the in-match
            //   lobby's START → StartMatchNow(). Joiners sit in the lobby until then.
            // Both go through Starting (BeginStarting): the intro arms once the world renders smoothly.
            if (HasStateAuthority)
            {
                // A host change does NOT normally come through here. GameManager.prefab's NetworkObject
                // Flags 393217 = V1 | MasterClientObject | DestroyWhenStateAuthorityLeaves (values from
                // Fusion.Runtime.dll); with MasterClientObject the new master becomes the state authority of
                // THIS object and the round goes on (hostleave sessions 20261022-100545 / -101459: "Master
                // client changed" then no second "GameManager Spawned", the round ends and PLAY AGAIN resets
                // on the new master; MatchBootstrapper's promotion TrySpawnGameManager skips a live manager).
                // This branch is the fallback for a manager that really is gone (spawned again over a world
                // a round dirtied): clean it before arming the lobby.
                if (MatchFlowRules.IsWorldDirty(ScanWorldDirt()))
                {
                    _log?.Info(Source, "Spawned over a dirty world (previous manager lost mid-round?) — resetting before arming the lobby.");
                    ResetWorldForNewRound();
                }

                if (LocalIsScreen())
                {
                    ScreenPlayer = Runner.LocalPlayer;
                    _log?.Info(Source, $"TV SCREEN: {Runner.LocalPlayer} hosts as the shared screen (no chicken, no base, not waited for).");
                }

                if (Runner != null && Runner.GameMode == GameMode.Single)
                {
                    BeginStarting("solo auto-start");
                }
                else
                {
                    State = MatchState.WaitingForPlayers;
                    _log?.Info(Source, "Lobby armed — waiting for host to Start.");
                }
            }
            // A TV SCREEN that joined (not the authority of this manager) tells the authority it is the screen.
            if (!HasStateAuthority && LocalIsScreen()) RPC_ClaimScreen();
            _log?.Info(Source, $"Spawned. State={State}, target={FoodTargetToWin}, duration={MatchDurationSeconds}s.");
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this) Instance = null;
            // If this object is ever destroyed mid-round (session end, a lost manager; a host change transfers it
            // instead, see Spawned), the music this peer started at GO must not run on into the next waiting room.
            if (_audioCues.RoundAudible) _audio?.StopMusic();

            // An abandoned session emits no RoundEnded: nobody finished that round. A round that already ended
            // but is still inside the announcer's settle window did finish, so it is recorded now.
            _roundAnnouncer?.FlushPendingEnd();
            _roundAnnouncer = null;
        }

        /// <summary>
        /// Announces round start/end to the <see cref="IMatchEventSink"/>, on every peer, by
        /// polling <see cref="State"/>. No authority gate: every peer's progression hears its
        /// own round.
        /// </summary>
        /// <remarks>
        /// <b>A poll, never a ChangeDetector.</b> Solo runs <c>GameMode.Single</c>, where
        /// <c>DetectChanges</c> can silently skip a locally-written networked property (see
        /// <c>PlayerBase.LateUpdate</c>). A missed Ended edge would be a silently lost reward, and
        /// only in solo. Runs outside the simulation loop and reads replicated state, so it needs
        /// no <c>Runner.IsForward</c> guard.
        /// </remarks>
        private void LateUpdate()
        {
            if (Object == null || !Object.IsValid || _roundAnnouncer == null) return;
            _roundAnnouncer.Tick(State, TimeRemaining, Time.unscaledTime);
        }

        RoundRuleset IRoundSnapshotSource.CaptureRuleset()
        {
            if (_balance == null && !_warnedNoBalance)
            {
                _warnedNoBalance = true;   // once per session: the round-start capture runs every round
                _log?.Warn(Source, "BalanceBook was not injected, so this round's journal line carries no balance hash. " +
                    "Check the BalanceBook binding in ProjectInstaller.");
            }

            return new RoundRuleset
            {
                ResourceTargetToWin  = (float)FoodTargetToWin,
                RoundDurationSeconds = MatchDurationSeconds,
                MaxActors            = _config != null ? _config.MaxPlayers : 4,
                SessionMode          = SessionModeNow(),
                BalanceHash          = _balance != null ? _balance.Hash : null,
            };
        }

        /// <summary>How this round is hosted, as the journal's <see cref="RoundRuleset.SessionMode"/>. Taken once, on the Started edge.</summary>
        private string SessionModeNow()
        {
            if (Runner == null) return RoundRuleset.ModeOther;
            switch (Runner.GameMode)
            {
                case GameMode.Single: return RoundRuleset.ModeSolo;
                case GameMode.Shared: return HasStateAuthority ? RoundRuleset.ModeSharedHost : RoundRuleset.ModeSharedGuest;
                default: return RoundRuleset.ModeOther;
            }
        }

        /// <remarks>
        /// Called once, on the Ended edge — before <see cref="RestartMatch"/> zeroes
        /// <c>FoodTotal</c> after the restart delay. This only gathers live values; which actor owns
        /// each claimed base and which actor is local is decided by <see cref="RoundSnapshotSelector"/>.
        /// One row per claimed base, bots included, the total including the Spoiler match-end bonus.
        /// On a remote peer this reads its latest snapshot, and Shared mode does not promise
        /// cross-object atomicity between <see cref="State"/> and the bases' totals; solo is unaffected.
        /// </remarks>
        (RoundStandings standings, int localActorId) IRoundSnapshotSource.CaptureEndSnapshot()
        {
            var bases = PlayerBase.ActiveBases;
            var claimed = new System.Collections.Generic.List<(int corner, float total)>(bases.Count);
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null || b.Object == null || !b.Object.IsValid || !b.IsClaimed) continue;
                claimed.Add((b.CornerIndex, b.FoodTotal));
            }

            var chickens = ChickenController.ActiveControllers;
            var live = new System.Collections.Generic.List<(int corner, bool isDecoy, bool isLocal, int actorId, string roleKey, string variantKey, bool isAutomated)>(chickens.Count);
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c == null || c.Object == null || !c.Object.IsValid) continue;
                // A decoy never owns a row, so it needs no role or kit key.
                string roleKey = c.IsDecoy ? null : UnlockKeyTable.RoleKey(c.Class);
                string variantKey = c.IsDecoy ? null : c.Passive?.UnlockKey;
                live.Add((c.HomeCornerIndex, c.IsDecoy, c.HasInputAuthority, MatchActorId.Of(c), roleKey, variantKey, c.IsBot));
            }

            var (rows, localActorId) = RoundSnapshotSelector.Select(claimed, live, WinnerCorner);

            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].actorId != MatchActorId.None) continue;
                // A player who left mid-round: a legal state, so Debug, not a warning. The base keeps
                // its row (no actor, no role) so everyone else's placement still counts it.
                _log?.Debug(Source, $"Round standings: a claimed base (total {rows[i].total:0.0}) has no live chicken — kept with no actor.");
            }

            return (RoundStandingsBuilder.Build(rows), localActorId);
        }

        int IRoundSnapshotSource.ClaimedBaseCount()
        {
            var bases = PlayerBase.ActiveBases;
            int count = 0;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null || b.Object == null || !b.Object.IsValid || !b.IsClaimed) continue;
                count++;
            }
            return count;
        }

        /// <summary>
        /// Host-side entry point — called by the in-match lobby overlay's START
        /// (<c>MatchOverlaysController</c>).
        /// Idempotent; no-ops if the match is already running or if the caller
        /// doesn't have StateAuthority (i.e., is not the master client). No
        /// minimum-player-count gate: host can start with just themselves on
        /// the line.
        /// </summary>
        public void StartMatchNow()
        {
            if (!HasStateAuthority)
            {
                _log?.Debug(Source, "StartMatchNow ignored — this peer is not the master client.");
                return;
            }
            if (State != MatchState.WaitingForPlayers)
            {
                _log?.Debug(Source, $"StartMatchNow ignored — match is already in state {State}.");
                return;
            }
            _log?.Info(Source, "StartMatchNow accepted — host pressed Start.");
            MatchSignals.RaiseHostStarting(_log);   // couch mode A3: CPU birds fill the empty corners now, when asked for
            BeginStarting("host pressed START");
        }

        /// <summary>
        /// Every round starts here, never straight in <see cref="StartMatch"/>: the intro TickTimer
        /// keeps counting through frame hitches (a fresh scene's first frames, the frame a START tap
        /// lands on), which used to eat the "3". Every peer settles locally (<see cref="SettleTracker"/>:
        /// its own chicken up AND its arena fully ready (<see cref="IArenaReadiness"/>: the warm-up behind the cover),
        /// then 0.4 s of smooth frames) and reports it (<see cref="RPC_ReportSettled"/>);
        /// <see cref="Render"/> feeds the <see cref="IntroArmGate"/> (everyone settled and GET READY shown
        /// for 0.7 s, or the <see cref="IntroArmGate.MaxWaitSeconds"/> cap); <see cref="FixedUpdateNetwork"/> arms the timers once it opens.
        /// State authority only; peers see <see cref="MatchState.Starting"/> (GET READY) until the
        /// networked intro timer arrives.
        /// <para>Authority changes: the gate is local, so a peer that inherits this object while it is
        /// in Starting re-creates it in <see cref="Render"/>. That is also what happens when the old master
        /// leaves: this is a MasterClientObject, so the new master inherits it (not a fresh spawn; see
        /// <see cref="Spawned"/>).</para>
        /// </summary>
        private void BeginStarting(string why)
        {
            State = MatchState.Starting;
            StartRound++;
            WaitingFor = PlayerRef.None;
            _settledPlayers.Clear();
            _pendingWaitingFor = PlayerRef.None;
            _introArmGate = new IntroArmGate();
            _introArmRequested = false;
            _log?.Info(Source, $"Starting ({why}): the intro arms once the world renders smoothly.");
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // Base ownership: cheap to poll, runs every tick. Idempotent — players
            // already assigned skip the inner loop, so the cost is O(players × bases)
            // and the upper bound is 4×4 for the demo.
            AssignBasesToPlayers();

            if (State == MatchState.Starting)
            {
                WaitingFor = _pendingWaitingFor;
                if (_introArmRequested) ArmIntroAfterSettle();
                return;
            }

            // Match ended — hold here until someone acts. Nothing restarts on a timer:
            // PLAY AGAIN (RequestPlayAgain) re-arms GET READY (solo) or the waiting room, BACK TO LOBBY leaves.
            if (State != MatchState.Active) return;

            // No win checks during the intro countdown. Bases are all empty
            // anyway, but be explicit so future logic doesn't accidentally end
            // the match during "3, 2, 1, GO!".
            if (IsIntroActive) return;

            // Comeback event: once, in the last MatchConfig.ComebackEventSecondsLeft playable seconds.
            if (ComebackEventTiming.ShouldFire(State, IsIntroActive, TimeRemaining, ComebackEventSecondsLeft, ActiveEvent))
            {
                TriggerComebackEvent();
            }

            // Cheap throttle: 4 wins-checks per second is plenty and keeps Physics /
            // FindObjectsByType pressure low.
            if (Runner.SimulationTime < _nextWinCheckTime) {
                if (MatchTimer.Expired(Runner)) EndOnTimerExpiry();
                return;
            }
            _nextWinCheckTime = (float)Runner.SimulationTime + _winCheckIntervalSeconds;

            EvaluateWinCondition();

            if (State == MatchState.Active && MatchTimer.Expired(Runner))
            {
                EndOnTimerExpiry();
            }
        }

        public override void Render()
        {
            ObserveResetTick();
            ObserveEnd();

            if (State == MatchState.Starting) TickLocalSettle();
            else _localSettle = null;

            if (HasStateAuthority && State == MatchState.Starting && !_introArmRequested)
            {
                if (_introArmGate == null)
                {
                    // Starting was entered on another peer (authority transferred mid-settle): without a
                    // gate of our own the round would sit on GET READY forever. Reports sent to the old
                    // authority went with it, so this gate may run to its cap.
                    _introArmGate = new IntroArmGate();
                    _log?.Warn(Source, "State authority arrived during Starting; re-created the intro gate locally.");
                }
                bool chickensUp = EveryPlayerHasAChicken();   // also refreshes _readyPlayers
                var unsettled = MatchFlowRules.FirstUnsettled(_readyPlayers, _settledPlayers);
                _introArmRequested = _introArmGate.Observe(chickensUp && unsettled == PlayerRef.None, Time.unscaledDeltaTime);
                _pendingWaitingFor = _introArmGate.ShowsWaitingNotice ? unsettled : PlayerRef.None;
            }

            PlayAudioCue(_audioCues.Observe(State, IsIntroActive, ActiveEvent != MatchEventKind.None));
        }

        /// <summary>Non-authority peers: the replicated <see cref="ResetTickRaw"/> changed, so the world was reset (B10).</summary>
        private void ObserveResetTick()
        {
            if (_resetDetector == null) return;
            foreach (var changed in _resetDetector.DetectChanges(this, out var previous, out var current))
            {
                if (changed != nameof(ResetTickRaw)) continue;
                var (before, after) = _resetTickReader.Read(previous, current);
                if (RoundResetObservation.ShouldRaiseOnChange(HasStateAuthority, before, after))
                    RaiseObservedRoundReset(after, $"observed reset tick {before}->{after}");
            }
        }

        private void RaiseObservedRoundReset(int resetTick, string why)
        {
            int n = MatchSignals.RaiseRoundReset(resetTick, _log);
            _log?.Info(Source, $"Round reset signal raised on this peer ({why}, state={State}, {n} subscriber(s)).");
        }

        /// <summary>
        /// This peer's half of the start gate (finding 13): once its own chicken is up and 0.4 s of smooth
        /// frames have rendered, tell the state authority, once per <see cref="StartRound"/>.
        /// </summary>
        private void TickLocalSettle()
        {
            if (_localSettle == null || _localSettleRound != StartRound)
            {
                _localSettle = new SettleTracker();
                _localSettleRound = StartRound;
                _localSettleReported = false;
            }
            if (_localSettleReported ||
                !_localSettle.Observe(MatchFlowRules.LocalWorldUp(LocalChickenIsUp(), ArenaIsReady()), Time.unscaledDeltaTime)) return;

            _localSettleReported = true;
            if (HasStateAuthority) _settledPlayers.Add(Runner.LocalPlayer);
            else RPC_ReportSettled(StartRound);
        }

        /// <summary>
        /// This peer's arena is fully ready to be revealed. A missing <see cref="IArenaReadiness"/> binding is a wiring bug
        /// (GameInstaller): it is logged once and the old behaviour (own chicken only) applies, so the match still starts.
        /// </summary>
        private bool ArenaIsReady()
        {
            if (_arenaReadiness != null) return _arenaReadiness.IsReady;
            if (!_warnedNoReadiness)
            {
                _warnedNoReadiness = true;
                _log?.Error(Source, "IArenaReadiness is not bound (GameInstaller): the settle gate waits for the own chicken only " +
                    "and the arena is not warmed up, so cold-start shader placeholders and pop-in may show.");
            }
            return true;
        }

        /// <summary>True when this peer picked TV SCREEN for this online session (<see cref="ScreenSeatRules.IsScreen"/>).</summary>
        private bool LocalIsScreen() =>
            Runner != null && Runner.GameMode != GameMode.Single && _session != null && ScreenSeatRules.IsScreen(_session.Mode, _session.TvScreen);

        /// <summary>Joining TV SCREEN -> state authority: "I am this session's shared screen". Taken when the session has no
        /// screen or its screen left (<see cref="ScreenSeatRules.AcceptsScreenClaim"/>); a second TV is refused and logged
        /// (it still watches, but GET READY then waits for its chicken until the cap).</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ClaimScreen(RpcInfo info = default)
        {
            if (!HasStateAuthority || !info.Source.IsRealPlayer) return;
            bool hasScreen = ScreenPlayer != PlayerRef.None;
            bool stillHere = false;
            if (hasScreen)
                foreach (var p in Runner.ActivePlayers)
                    if (p == ScreenPlayer) { stillHere = true; break; }
            if (!ScreenSeatRules.AcceptsScreenClaim(hasScreen, stillHere))
            {
                _log?.Warn(Source, $"TV SCREEN claim from {info.Source} refused: {ScreenPlayer} is already this session's screen.");
                return;
            }
            ScreenPlayer = info.Source;
            _log?.Info(Source, $"TV SCREEN: {info.Source} joined as the shared screen (no chicken, no base, not waited for).");
            MatchSignals.RaiseScreenClaimed(info.Source.PlayerId, _log);
        }

        /// <summary>Peer -> state authority: "my own world is up and rendering smoothly" for GET READY
        /// <paramref name="startRound"/>. A report for an earlier GET READY is dropped.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ReportSettled(byte startRound, RpcInfo info = default)
        {
            if (!HasStateAuthority || State != MatchState.Starting || startRound != StartRound) return;
            if (!info.Source.IsRealPlayer)
            {
                _log?.Warn(Source, $"Settled report without a real sender ({info.Source}); ignored, the {IntroArmGate.MaxWaitSeconds}s cap still arms the intro.");
                return;
            }
            if (_settledPlayers.Add(info.Source)) _log?.Debug(Source, $"Player {info.Source} settled (start round {startRound}).");
        }

        private static bool LocalChickenIsUp()
        {
            return ChickenController.Local != null;
        }

        /// <summary>Starting -> Active, on the state authority, once <see cref="IntroArmGate"/> opened.</summary>
        private void ArmIntroAfterSettle()
        {
            if (_introArmGate != null && _introArmGate.TimedOut)
                _log?.Warn(Source, $"Intro armed after the {IntroArmGate.MaxWaitSeconds}s cap without a settled room " +
                    $"(chickens ready: {EveryPlayerHasAChicken()}, first unsettled: " +
                    $"{MatchFlowRules.FirstUnsettled(_readyPlayers, _settledPlayers)}). The first digit may be cut short on a slow peer.");
            _introArmGate = null;
            WaitingFor = PlayerRef.None;
            _introArmRequested = false;
            StartMatch();
        }

        /// <summary>True when every connected player's chicken has spawned (bots spawn in the same
        /// frame as this manager, so the settle window covers them).</summary>
        private bool EveryPlayerHasAChicken()
        {
            _readyPlayers.Clear();
            foreach (var player in Runner.ActivePlayers)
                if (player.IsRealPlayer && !IsScreen(player)) _readyPlayers.Add(player);

            _readyChickens.Clear();
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c != null && c.Object != null && c.Object.IsValid)
                    _readyChickens.Add((c.Object.InputAuthority, c.IsDecoy));
            }
            return MatchFlowRules.EveryPlayerHasAChicken(_readyPlayers, _readyChickens);
        }

        // Scratch lists for EveryPlayerHasAChicken (called every frame during Starting; no allocation).
        private readonly System.Collections.Generic.List<PlayerRef> _readyPlayers = new();
        private readonly System.Collections.Generic.List<(PlayerRef inputAuthority, bool isDecoy)> _readyChickens = new();
        private bool _warnedNoAudio;

        /// <summary>
        /// Local audio for the round's start and end, on every peer (it used to play on the state
        /// authority only, at the moment the intro was armed rather than at GO).
        /// </summary>
        private void PlayAudioCue(MatchAudioCueTracker.Cue cue)
        {
            if (cue == MatchAudioCueTracker.Cue.None) return;
            if (_audio == null)
            {
                if (!_warnedNoAudio)
                    _log?.Warn(Source, $"No IAudioService injected: the match start / end audio ({cue}) will not play on this peer.");
                _warnedNoAudio = true;
                return;
            }
            switch (cue)
            {
                // GO itself is the intro overlay's stinger (MenuAudio.CountdownGo): exactly one sound owns GO.
                case MatchAudioCueTracker.Cue.Go:
                case MatchAudioCueTracker.Cue.JoinedRunning:
                    PlayMatchMusic();
                    break;
                case MatchAudioCueTracker.Cue.Intensify:
                    if (_audioReg != null && _audioReg.MatchMusicIntense != null)
                        _audio.CrossfadeMusic(_audioReg.MatchMusicIntense, IntenseCrossfadeSeconds);
                    break;
                case MatchAudioCueTracker.Cue.End:
                    // Fade, never cut: the menu loop comes in under the podium once this has faded (MatchOverlaysController).
                    _audio.FadeOutMusic(MatchPresentationRules.EndMusicFadeOutSeconds);
                    // MatchVictory only for the peer whose player won; MatchEnd for everyone else (a rival,
                    // a bot, or a timer expiry with no scorer).
                    bool localWon = WinnerPlayer.IsRealPlayer && Runner != null && WinnerPlayer == Runner.LocalPlayer;
                    _audio.PlaySFX(_audioReg == null ? null : localWon ? _audioReg.MatchVictory : _audioReg.MatchEnd);
                    break;
            }
        }

        private const float IntenseCrossfadeSeconds = 1f;
        private bool _warnedNoMatchMusic;

        /// <summary>The match loop at GO, faded in over <see cref="MatchPresentationRules.GoMusicFadeInSeconds"/> so the GO sound
        /// leads; it replaces the menu bed that played under GET READY.</summary>
        private void PlayMatchMusic()
        {
            if (_audioReg != null && _audioReg.MatchMusic != null) { _audio.PlayMusic(_audioReg.MatchMusic, 0.6f, loop: true, fadeInSeconds: MatchPresentationRules.GoMusicFadeInSeconds); return; }
            if (!_warnedNoMatchMusic)
                _log?.Error(Source, "AudioRegistrySO.MatchMusic is not assigned (Assets/_Game/Data/AudioRegistry.asset): the match plays without music.");
            _warnedNoMatchMusic = true;
        }

        // Authority-only, local: which "base already claimed" collisions were already logged (once each).
        private readonly BaseClaimWarnings _baseClaimWarnings = new();

        private void AssignBasesToPlayers()
        {
            var bases = PlayerBase.ActiveBases;
            if (bases.Count == 0) return;

            _baseClaimWarnings.KeepOnly(Runner.ActivePlayers);   // a player who left: its collision is over
            foreach (var player in Runner.ActivePlayers)
            {
                if (!player.IsRealPlayer || IsScreen(player)) continue;
                if (PlayerHasBase(bases, player)) { _baseClaimWarnings.Forget(player); continue; }

                // Prefer the base whose CornerIndex matches the chicken's stamped
                // HomeCornerIndex (exact identity). No fallbacks.
                var freeBase = FindHomeCornerBaseForPlayer(bases, player);
                if (freeBase == null)
                {
                    // If the home corner base is somehow taken by someone else, this is a real
                    // invariant violation. Warn and continue. (FindHomeCornerBaseForPlayer returns
                    // null if the base is taken, or if the chicken hasn't spawned yet).
                    var allChickens = ChickenController.ActiveControllers;
                    bool chickenFound = false;
                    for (int i = 0; i < allChickens.Count; i++)
                    {
                        var c = allChickens[i];
                        if (c != null && c.Object != null && c.Object.InputAuthority == player)
                        {
                            chickenFound = true;
                            if (c.HomeCornerIndex >= 0)
                            {
                                // Chicken has a valid corner but base is null, check if taken
                                for (int j = 0; j < bases.Count; j++)
                                {
                                    var b = bases[j];
                                    if (b != null && b.CornerIndex == c.HomeCornerIndex && (b.Owner.IsRealPlayer || b.BotClaimed)
                                        && _baseClaimWarnings.ShouldWarn(player, b.CornerIndex))   // once per collision, not per tick
                                    {
                                        _log?.Warn(Source, $"Invariant violation: base {b.name} (corner {b.CornerIndex}) is already claimed, but player {player} has it as home corner.");
                                    }
                                }
                            }
                            break;
                        }
                    }

                    if (!chickenFound)
                    {
                        // Expected: chicken hasn't spawned yet. Retry next tick.
                        continue;
                    }
                    
                    continue; // don't break — other players may still need bases
                }

                freeBase.Owner = player;
                _baseClaimWarnings.Forget(player);
                _log?.Info(Source, $"Assigned '{freeBase.name}' (corner {freeBase.CornerIndex}) " +
                    $"to player {player} (PlayerId={player.PlayerId}).");
            }

            // Bots: claim the base at each bot's home corner so it counts for win
            // checks and tints. Bots share [Player:None] authority, so Owner can't
            // carry their identity — BotClaimed does.
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c == null || !c.IsBot || c.HomeCornerIndex < 0) continue;
                for (int j = 0; j < bases.Count; j++)
                {
                    var b = bases[j];
                    if (b == null || b.BotClaimed || b.Owner.IsRealPlayer) continue;
                    if (b.CornerIndex != c.HomeCornerIndex) continue;
                    b.BotClaimed = true;
                    _log?.Info(Source, $"Bot ({c.Class}) claimed '{b.name}' (corner {b.CornerIndex}).");
                }
            }
        }

        /// <summary>
        /// The unowned base whose CornerIndex equals the player's chicken
        /// <c>HomeCornerIndex</c>. Null if the chicken hasn't spawned, has no
        /// stamped corner, or the matching base is taken.
        /// </summary>
        private PlayerBase FindHomeCornerBaseForPlayer(System.Collections.Generic.IReadOnlyList<PlayerBase> bases, PlayerRef player)
        {
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c == null || c.Object == null || !c.Object.IsValid) continue;
                if (c.Object.InputAuthority != player) continue;
                if (c.HomeCornerIndex < 0) return null;
                for (int j = 0; j < bases.Count; j++)
                {
                    var b = bases[j];
                    if (b == null || b.Owner.IsRealPlayer || b.BotClaimed) continue;
                    if (b.CornerIndex == c.HomeCornerIndex) return b;
                }
                return null;
            }
            return null;
        }

        /// <summary>
        /// Finds the unowned <see cref="PlayerBase"/> closest to the chicken
        /// controlled by <paramref name="player"/>. Returns null if the chicken
        /// hasn't spawned yet or no unowned base is available.
        /// </summary>


        private static bool PlayerHasBase(System.Collections.Generic.IReadOnlyList<PlayerBase> bases, PlayerRef player)
        {
            for (int i = 0; i < bases.Count; i++)
            {
                if (bases[i] != null && bases[i].Owner == player) return true;
            }
            return false;
        }



        private void StartMatch()
        {
            State = MatchState.Active;
            // Match timer is offset by the intro window so the playable phase still
            // equals MatchConfigSO.MatchDurationSeconds. HUD subtracts when intro
            // is active so the displayed time freezes at MM:SS until "GO!".
            IntroTimer = TickTimer.CreateFromSeconds(Runner, _introSeconds);
            MatchTimer = TickTimer.CreateFromSeconds(Runner, MatchDurationSeconds + _introSeconds);
            WinnerPlayer = PlayerRef.None;
            WinnerCorner = -1;
            WinnerFoodTotal = 0f;
            // The start stinger + match music play at GO on every peer (Render -> PlayAudioCue).
            _log?.Info(Source, $"Match started: {MatchDurationSeconds}s playable + {_introSeconds}s intro, target {FoodTargetToWin} food.");
        }

        private void EvaluateWinCondition()
        {
            // Claimed bases only (human-owned or bot-claimed) — a stray unclaimed
            // base hitting the target shouldn't trigger a phantom winner. Bots
            // compete on equal terms: a bot base reaching the target ends the match.
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null || !b.IsClaimed) continue;
                if (b.FoodTotal < FoodTargetToWin) continue;
                EndMatch(b.Owner, b.CornerIndex, b.FoodTotal, reason: "food target reached");
                MatchTimer = TickTimer.None;   // the replicated record of why the match ended (EndedOnTarget)
                return;
            }
        }

        private void EndOnTimerExpiry()
        {
            // Spoiler pays out BEFORE the winner is picked. That ordering is the mechanic:
            // the bonus exists to let an Assassin steal a stalemate, so it has to be banked
            // while "most banked wins" is still being decided, not bolted on afterwards.
            AwardMatchEndBonuses();

            var bases = PlayerBase.ActiveBases;
            PlayerBase bestBase = null;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null || !b.IsClaimed) continue;
                if (bestBase == null)
                {
                    bestBase = b;
                    continue;
                }
                if (b.FoodTotal > bestBase.FoodTotal)
                {
                    bestBase = b;
                }
                else if (Mathf.Approximately(b.FoodTotal, bestBase.FoodTotal))
                {
                    int bKills = GetKillsForCorner(b.CornerIndex);
                    int bestKills = GetKillsForCorner(bestBase.CornerIndex);
                    if (bKills > bestKills)
                    {
                        bestBase = b;
                    }
                    else if (bKills == bestKills)
                    {
                        if (b.CornerIndex < bestBase.CornerIndex)
                        {
                            bestBase = b;
                        }
                    }
                }
            }
            PlayerRef winner = bestBase != null ? bestBase.Owner : PlayerRef.None;
            int winnerCorner = bestBase != null ? bestBase.CornerIndex : -1;
            float bestTotal = bestBase != null ? bestBase.FoodTotal : 0f;
            EndMatch(winner, winnerCorner, bestTotal, reason: "timer expired");
        }

        /// <summary>
        /// Banks each chicken's <c>MatchEndBonusFood</c> into its home base. Only Spoiler
        /// returns anything today.
        /// </summary>
        /// <remarks>
        /// Reached only from <see cref="EndOnTimerExpiry"/>, never from the food-target win.
        /// That is deliberate and is the whole guard on the mechanic: the bonus is for a match
        /// that ended with <b>nobody</b> reaching the target, so paying it out when someone
        /// clearly won would let an Assassin steal a match it never contested.
        /// <para>
        /// Runs on the state authority only — <see cref="EndOnTimerExpiry"/> is already inside
        /// the authority-gated tick, and the bases were spawned by that same peer, so the bonus
        /// goes in through <c>PlayerBase.AddFoodAuthoritative</c> rather than the client-facing
        /// <c>RPC_AddFood</c>. It has to: that RPC now requires a depositor standing at the base,
        /// and this bonus is banked into a home base the chicken may be nowhere near.
        /// </para>
        /// </remarks>
        private void AwardMatchEndBonuses()
        {
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var chicken = chickens[i];
                if (chicken == null || chicken.IsDecoy) continue;

                var passive = chicken.Passive;
                if (passive == null) continue;

                int bonus = passive.MatchEndBonusFood(chicken);
                if (bonus <= 0) continue;

                var home = FindBaseForCorner(chicken.HomeCornerIndex);
                if (home == null)
                {
                    _log?.Warn(Source, $"{passive.DisplayName} bonus of {bonus} was earned but corner " +
                        $"{chicken.HomeCornerIndex} has no base to bank it into — the bonus is lost.");
                    continue;
                }

                if (!home.AddFoodAuthoritative(bonus))
                {
                    _log?.Warn(Source, $"{passive.DisplayName} bonus of {bonus} was earned but corner " +
                        $"{home.CornerIndex}'s base refused the authoritative write — the bonus is lost. " +
                        "See the PlayerBase warning above for why.");
                    continue;
                }

                _log?.Info(Source, $"{passive.DisplayName}: banked +{bonus} into corner {home.CornerIndex} " +
                    "because the timer expired with no winner.");
            }
        }

        /// <summary>The claimed base sitting on <paramref name="cornerIndex"/>, or null.</summary>
        private static PlayerBase FindBaseForCorner(int cornerIndex)
        {
            if (cornerIndex < 0) return null;
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b != null && b.Object != null && b.Object.IsValid && b.CornerIndex == cornerIndex)
                    return b;
            }
            return null;
        }

        private int GetKillsForCorner(int cornerIndex)
        {
            var statsList = ChickenMatchStats.ActiveStats;
            for (int i = 0; i < statsList.Count; i++)
            {
                var s = statsList[i];
                if (s == null || s.Object == null || !s.Object.IsValid) continue;
                // Same duplicate-component guard as the match summary: only the
                // primary ChickenMatchStats accumulates kills via RPC.
                if (s.GetComponent<ChickenMatchStats>() != s) continue;
                var cc = s.GetComponent<ChickenController>();
                if (cc != null && cc.HomeCornerIndex == cornerIndex && !cc.IsDecoy)
                {
                    return s.Kills;
                }
            }
            return 0;
        }

        private void EndMatch(PlayerRef winner, int winnerCorner, float winnerTotal, string reason)
        {
            // TimeRemaining reads 0 once State leaves Active — capture elapsed first.
            float elapsedSeconds = MatchDurationSeconds - TimeRemaining;
            State = MatchState.Ended;
            WinnerPlayer = winner;
            WinnerCorner = winnerCorner;
            WinnerFoodTotal = winnerTotal;
            ObserveEnd();   // the bank grace starts now (BL-318)
            // Music stop + end cue play on every peer when it sees Ended (Render -> PlayAudioCue).
            _log?.Info(Source, $"Match ended ({reason}). Winner={winner}, total={winnerTotal:0.0}. Waiting for Play Again / Back to Lobby.");

            // KPI match summary instrumentation (IP7)
            if (HasStateAuthority)
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine();
                sb.AppendLine("=== MATCH SUMMARY ===");
                sb.AppendLine($"Match Length: {elapsedSeconds:0.0}s");
                sb.AppendLine($"Winner Corner: {winnerCorner} (Food: {winnerTotal:0.0})");
                sb.AppendLine($"Event Fired: {ActiveEvent}");
                sb.AppendLine("Players Stats:");
                var statsList = ChickenMatchStats.ActiveStats;
                int executes = 0, stuns = 0;
                bool winnerFound = false;
                var winnerClass = ChickenClass.Warrior;
                float winnerDeposited = 0f;
                for (int i = 0; i < statsList.Count; i++)
                {
                    var s = statsList[i];
                    if (s == null || s.Object == null || !s.Object.IsValid) continue;
                    // Guard against duplicate ChickenMatchStats components on one
                    // chicken: only the primary (first) component receives the RPCs.
                    if (s.GetComponent<ChickenMatchStats>() != s) continue;
                    var cc = s.GetComponent<ChickenController>();
                    if (cc != null && !cc.IsDecoy)
                    {
                        sb.AppendLine(MatchSummaryLines.PlayerRow(cc.HomeCornerIndex, cc.Class, s.Kills, s.FoodDeposited, s.StunsTaken));
                        executes += s.Kills;
                        stuns    += s.StunsTaken;
                        if (winnerCorner >= 0 && cc.HomeCornerIndex == winnerCorner)
                        {
                            winnerFound     = true;
                            winnerClass     = cc.Class;
                            winnerDeposited = s.FoodDeposited;
                        }
                    }
                }
                // Balance counters (F7): makes "won with 0 deposited" and the execute / stun rates greppable.
                sb.AppendLine(MatchSummaryLines.WinnerDeposited(winnerCorner, winnerFound, winnerClass, winnerDeposited));
                sb.AppendLine(MatchSummaryLines.ExecutesLanded(executes));
                sb.AppendLine(MatchSummaryLines.StunsLanded(stuns));
                sb.AppendLine("=====================");
                _log?.Info("MatchSummary", sb.ToString());
            }
        }

        /// <summary>
        /// PLAY AGAIN: stay in the session with the same players, bots and loadouts. Resets the world,
        /// then goes where <see cref="MatchFlowRules.StateAfterPlayAgain"/> says (round 2, decision 3):
        /// solo straight to GET READY (<see cref="BeginStarting"/>: the settle gate and the full 3-2-1, as
        /// every round); multiplayer back to <see cref="MatchState.WaitingForPlayers"/>, where the host
        /// presses START (<see cref="StartMatchNow"/>). Nothing starts on a timer: the player pressed PLAY
        /// AGAIN. Only the state authority (host / solo player) has the button enabled, so no client RPC is
        /// needed. Ignored unless this peer has state authority and the round has ended
        /// (<see cref="MatchFlowRules.CanPlayAgain"/>).
        /// </summary>
        public void RequestPlayAgain()
        {
            if (!MatchFlowRules.CanPlayAgain(HasStateAuthority, State))
            {
                _log?.Debug(Source, $"RequestPlayAgain ignored — authority={HasStateAuthority}, state={State}.");
                return;
            }
            bool solo = Runner != null && Runner.GameMode == GameMode.Single;
            _log?.Info(Source, $"Play Again accepted — resetting the world ({(solo ? "solo: straight to GET READY" : "re-arming the waiting room")}).");
            ResetWorldForNewRound();
            if (MatchFlowRules.StateAfterPlayAgain(solo) == MatchState.Starting) BeginStarting("solo PLAY AGAIN");
        }

        /// <summary>Reads the live bases, piles, zones, decoys and auras into the pure <see cref="WorldDirt"/> the
        /// reset decision is made on (a round that ended before any food moved can still leave a zone behind).</summary>
        private static WorldDirt ScanWorldDirt()
        {
            // An aura is a Caster-anchored zone (WP4): counted apart from the placed zones, as the Invariant probe does.
            int liveZones = 0, auras = 0;
            var zones = AbilityZone.ActiveZones;
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                if (z == null || z.Object == null || !z.Object.IsValid) continue;
                if (z.Anchor == ZoneAnchor.Caster) auras++;
                else liveZones++;
            }
            int decoys = 0;
            var chickens = ChickenController.ActiveControllers;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c == null || c.Object == null || !c.Object.IsValid) continue;
                if (c.IsDecoy) decoys++;
            }

            float maxBaseFood = 0f;
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
                if (bases[i] != null && bases[i].FoodTotal > maxBaseFood) maxBaseFood = bases[i].FoodTotal;

            bool pileBelowMax = false, eventPile = false;
            var piles = FoodPile.ActivePiles;
            for (int i = 0; i < piles.Count; i++)
            {
                var p = piles[i];
                if (p == null) continue;
                if (p.IsEvent) eventPile = true;
                else if (p.Amount < p.MaxAmount) pileBelowMax = true;
            }
            return new WorldDirt(maxBaseFood, pileBelowMax, eventPile, MatchFlowRules.Leftovers(liveZones, decoys, auras));
        }

        /// <summary>
        /// Resets every networked entity master can touch (bases, food piles, the golden event
        /// pile) and RPCs each chicken's authority to clear its own combat / cargo state.
        /// State then returns to <see cref="MatchState.WaitingForPlayers"/> with all timers
        /// and winner fields cleared; <see cref="StartMatch"/> arms them again after START, once the
        /// <see cref="IntroArmGate"/> settle has passed.
        /// </summary>
        private void ResetWorldForNewRound()
        {
            // B10: every live zone / decoy / aura despawns on its OWN authority's next tick. Raised here on this peer;
            // every other peer raises it when it sees ResetTickRaw change (Render -> ObserveResetTick). Subscribers only
            // record the cut-off tick, so raising before the RPC fan-out below changes nothing about what those RPCs do.
            ResetTickRaw = Runner.Tick.Raw;
            int subscribers = MatchSignals.RaiseRoundReset(ResetTickRaw, _log);
            _log?.Info(Source, $"Round reset signal raised on the state authority (tick={ResetTickRaw}, {subscribers} subscriber(s)).");
            _baseClaimWarnings.Clear();   // a collision that persists into the new round warns once more

            // Master has authority over scene NetworkObjects (bases, piles) — mutate
            // their networked state directly; replication carries the new values to
            // every peer on the next snapshot.
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
            {
                if (bases[i] != null) bases[i].FoodTotal = 0f;
            }

            // Event piles (the comeback golden pile) are despawned, found through the
            // networked FoodPile.IsEvent flag so a pile spawned by a previous host is caught too.
            // Despawn removes from ActivePiles, so collect first.
            var piles = FoodPile.ActivePiles;
            var eventPiles = new System.Collections.Generic.List<NetworkObject>();
            for (int i = 0; i < piles.Count; i++)
            {
                var p = piles[i];
                if (p == null) continue;
                if (p.IsEvent)
                {
                    if (p.Object != null && p.Object.IsValid) eventPiles.Add(p.Object);
                    continue;
                }
                // Refill to whatever capacity was set at spawn (per-instance via
                // onBeforeSpawned for center vs satellite piles).
                p.Amount = p.MaxAmount;
            }
            foreach (var no in eventPiles) Runner.Despawn(no);

            // Chickens are owned by each player — cross-authority writes go via RPC.
            // Calling these on every chicken routes to that chicken's state authority.
            var combats = ChickenCombat.ActiveCombats;
            for (int i = 0; i < combats.Count; i++)
            {
                combats[i]?.RPC_ResetForNewMatch();
            }

            var cargos = ChickenCargo.ActiveCargos;
            for (int i = 0; i < cargos.Count; i++)
            {
                cargos[i]?.RPC_ResetForNewMatch();
            }

            // Reset v0.3 control states (slow timers, root, knockback, aura).
            var chickenControllers = ChickenController.ActiveControllers;
            for (int i = 0; i < chickenControllers.Count; i++)
            {
                chickenControllers[i]?.RPC_ResetControlStates();
            }

            // Reset per-chicken match stats so kills and food totals start fresh.
            var matchStats = ChickenMatchStats.ActiveStats;
            for (int i = 0; i < matchStats.Count; i++)
            {
                matchStats[i]?.RPC_ResetStats();
            }

            // Teleport each chicken back to its corner so the new round opens with
            // everyone where they started. MapGenerator.SpawnPoints is in the same
            // order as PlayerBase.CornerIndex, so the playerId-modulo mapping that
            // MatchBootstrapper uses on join is reproduced here.
            var mapGen = MapGenerator.Instance;
            var spawnPoints = mapGen != null ? mapGen.SpawnPoints : null;
            _log?.Debug(Source, $"ResetWorldForNewRound: {bases.Count} bases, {piles.Count} piles reset. " +
                $"spawnPoints={(spawnPoints != null ? spawnPoints.Count.ToString() : "null")}.");
            if (spawnPoints != null && spawnPoints.Count > 0)
            {
                var controllers = ChickenController.ActiveControllers;
                // Every chicken carries its spawn corner in HomeCornerIndex — humans
                // and bots alike — so restart teleports are exact (the old PlayerId-
                // modulo mapping ignored the corner-permutation shuffle and could
                // send a player to a rival's corner).
                int fallbackCorner = 0;
                bool single = Runner != null && Runner.GameMode == GameMode.Single;
                for (int i = 0; i < controllers.Count; i++)
                {
                    var ctrl = controllers[i];
                    if (ctrl == null || ctrl.Object == null) continue;
                    // Every human (whatever its PlayerRef looks like, Single mode included) and every bot; never a decoy.
                    if (!RoundTeleportRules.ShouldTeleport(ctrl.Object.IsValid, ctrl.IsDecoy, ctrl.IsBot,
                            ctrl.Object.InputAuthority.IsRealPlayer, single)) continue;
                    int corner = ctrl.HomeCornerIndex;
                    if (corner < 0) corner = fallbackCorner++; // legacy chickens without a stamp
                    ctrl.RPC_TeleportTo(spawnPoints[corner % spawnPoints.Count] + Vector3.up * 0.05f);
                }
            }

            // Back to the waiting room. The timers are cleared (not re-armed): StartMatch
            // creates the intro + match timers after START, once the settle gate opens, so each round
            // opens identically to the first one.
            var fresh = RoundResetFields.Fresh;
            State = fresh.State;
            IntroTimer = fresh.IntroTimer;
            MatchTimer = fresh.MatchTimer;
            WinnerPlayer = fresh.WinnerPlayer;
            WinnerCorner = fresh.WinnerCorner;
            WinnerFoodTotal = fresh.WinnerFoodTotal;
            _nextWinCheckTime = 0f;
            ActiveEvent = fresh.ActiveEvent;
        }

        /// <summary>
        /// The comeback event, once per round in the last <see cref="ComebackEventSecondsLeft"/> seconds
        /// (decision 2). None of the three outlives the round: the golden pile is despawned and the surge
        /// flag is cleared by <see cref="ResetWorldForNewRound"/> (PLAY AGAIN), restock is instant,
        /// and nothing moves once the round has ended, so a flag still set on the end screen changes nothing.
        /// </summary>
        private void TriggerComebackEvent()
        {
            if (!HasStateAuthority) return;

            ActiveEvent = ComebackRules.EventForRoll(Random.Range(0, ComebackRules.Events.Length));

            _log?.Info(Source, $"COMEBACK EVENT FIRED ({TimeRemaining:0.0}s left): {ActiveEvent}");

            switch (ActiveEvent)
            {
                case MatchEventKind.GoldenPile:
                    SpawnGoldenPile();
                    break;
                case MatchEventKind.UnderdogSurge:
                    ApplyUnderdogSurge();
                    break;
                case MatchEventKind.Restock:
                    RestockPiles();
                    break;
            }
        }

        /// <summary>Food in the Golden Pile the comeback event spawns (read by the Balance Oracle).</summary>
        public const float GoldenPileFood = 25f;
        /// <summary>Inner and outer radius, from the arena centre, of the ring the Golden Pile spawns on (read by the Balance Oracle).</summary>
        public const float GoldenPileRingMin = 4.5f;
        public const float GoldenPileRingMax = 6.5f;
        /// <summary>How many candidate spots the spawn tries before it settles for the last one (read by the match simulator).</summary>
        public const int GoldenPileSpawnAttempts = 8;
        /// <summary>Radius of the ball that must touch no collider for a candidate spot to count as free (read by the match simulator).</summary>
        public const float GoldenPileClearRadius = 0.7f;

        private void SpawnGoldenPile()
        {
            if (_prefabRegistry == null || _prefabRegistry.FoodPile == null)
            {
                _log?.Warn(Source, "GoldenPile event: FoodPile prefab not found in registry.");
                return;
            }

            Vector3 pos = Vector3.zero;
            bool foundSpot = false;
            for (int i = 0; i < GoldenPileSpawnAttempts; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float radius = Random.Range(GoldenPileRingMin, GoldenPileRingMax);
                pos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                // Sphere bottom sits at y=0.1 so the ground plane collider never
                // rejects a candidate — only walls, pile blockers, and bases do.
                if (!Physics.CheckSphere(pos + Vector3.up * 0.8f, GoldenPileClearRadius))
                {
                    foundSpot = true;
                    break;
                }
            }

            if (!foundSpot)
            {
                _log?.Warn(Source, $"GoldenPile event: Failed to find non-overlapping position after {GoldenPileSpawnAttempts} attempts. Spawning at last candidate.");
            }

            Runner.Spawn(
                _prefabRegistry.FoodPile,
                pos,
                Quaternion.identity,
                onBeforeSpawned: (_, networkObject) =>
                {
                    var pile = networkObject.GetComponent<FoodPile>();
                    if (pile != null)
                    {
                        pile.Amount = GoldenPileFood;
                        pile.MaxAmount = GoldenPileFood;
                        pile.IsEvent = true;
                        // No NetworkTransform on piles: the position reaches the other peers only through this stamp.
                        pile.SpawnPosition = pos;
                        pile.HasSpawnPosition = true;
                    }
                });

            _log?.Info(Source, $"GoldenPile spawned at {pos} with {GoldenPileFood} food.");
        }

        private void ApplyUnderdogSurge()
        {
            var controllers = ChickenController.ActiveControllers;
            ChickenController underdog = null;
            float lowestFood = float.MaxValue;

            for (int i = 0; i < controllers.Count; i++)
            {
                var ctrl = controllers[i];
                if (ctrl == null || ctrl.Object == null || !ctrl.Object.IsValid || ctrl.IsDecoy) continue;

                float food = GetBaseFoodForCorner(ctrl.HomeCornerIndex);
                if (food < lowestFood)
                {
                    lowestFood = food;
                    underdog = ctrl;
                }
            }

            if (underdog != null)
            {
                // By RPC: in Shared Mode the underdog may be a remote human's chicken, which this peer does not own.
                underdog.RPC_GrantComeback(ComebackGrant.UnderdogSurge);
                _log?.Info(Source, $"UnderdogSurge applied to {underdog.name} (Corner {underdog.HomeCornerIndex}, Food: {lowestFood}).");
            }
        }

        private float GetBaseFoodForCorner(int corner)
        {
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b != null && b.CornerIndex == corner)
                {
                    return b.FoodTotal;
                }
            }
            return 0f;
        }

        private void RestockPiles()
        {
            if (_config == null)
            {
                _log?.Error(Source, "Restock event: MatchConfigSO not injected; the amounts live there, so nothing is restocked.");
                return;
            }

            var piles = FoodPile.ActivePiles;
            var bases = PlayerBase.ActiveBases;
            var pilePositions = new System.Collections.Generic.List<Vector3>(piles.Count);
            var candidates = new System.Collections.Generic.List<bool>(piles.Count);
            var basePositions = new System.Collections.Generic.List<Vector3>(bases.Count);
            for (int i = 0; i < piles.Count; i++)
            {
                var p = piles[i];
                pilePositions.Add(p != null ? p.transform.position : Vector3.zero);
                candidates.Add(p != null && !p.IsCentre && !p.IsEvent);
            }
            for (int i = 0; i < bases.Count; i++)
                if (bases[i] != null) basePositions.Add(bases[i].transform.position);
            if (basePositions.Count == 0)
                _log?.Warn(Source, "Restock event: no bases found, so no pile counts as personal and every outer pile is restocked.");

            var personal = new bool[piles.Count];
            RestockRules.MarkPersonal(pilePositions, candidates, basePositions, personal);

            for (int i = 0; i < piles.Count; i++)
            {
                var p = piles[i];
                if (p == null || p.IsEvent) continue;
                float add = RestockRules.AmountFor(p.IsCentre, personal[i], _config.RestockContestedFood, _config.RestockCentreFood);
                p.Amount = Mathf.Min(p.MaxAmount, p.Amount + add);
            }
            _log?.Info(Source, $"Restocked the shared piles: centre +{_config.RestockCentreFood}, contested +{_config.RestockContestedFood}.");
        }
    }
}
