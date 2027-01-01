using CluckWars.Injection;
using CluckWars.Logging;
using CluckWars.Progression;
using Fusion;
using UnityEngine;
using Zenject;
using LogLevel = CluckWars.Logging.LogLevel;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// Networked cargo: chicken's carried food, automatic collection from nearby
    /// <see cref="FoodPile"/>s, and deposit into the nearest <see cref="PlayerBase"/>.
    /// Food crosses authorities by request and settlement (<see cref="FoodTransferRules"/>): this
    /// chicken asks a pile or a victim, the owner debits what it really has and reports that amount,
    /// and only the report credits <see cref="Cargo"/>. A deposit is acknowledged or bounced by the base.
    /// </summary>
    /// <remarks>
    /// Cargo is a <c>float</c> so partial units accumulate smoothly across 32 Hz ticks.
    /// The HUD floors it for display.
    /// <para>
    /// Nothing drops food on the ground any more. The only "death" in the game is the
    /// Assassin's execute, which transfers the victim's cargo into the killer's ordinary
    /// cargo and pays a flat execute bounty on top, both held to the killer's free room
    /// (the capacity-free bounty bag went on 2026-11-24) — see <c>AssassinExecute</c>. The
    /// old <c>FoodPickup</c> subsystem that this class used to spawn and collect from was
    /// deleted along with that change.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(ChickenController))]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class ChickenCargo : NetworkBehaviour
    {
        private const string Source = "Cargo";

        /// <summary>
        /// Smallest cargo change, in food units, that is raised as a <c>CargoChanged</c> event (and so earns a floating <c>±N 🌽</c> popup).
        /// ADDED for Stage 4. Cargo is a <c>float</c> that ticks up continuously while
        /// collecting and down continuously while depositing, so a naive "any change"
        /// trigger would fire a popup on literally every frame a chicken stands on a pile.
        /// The fastest continuous rate in the game is the deposit drain
        /// (<c>MatchConfigSO.DepositRatePerSecond</c>, 6/s) which is only ~0.2 per frame at
        /// 30 fps and ~1.2 even at a badly degraded 5 fps; the discrete events this popup
        /// exists for — a Sneaky Steal (~4–5), a Spine Coat steal-back (4), an execute
        /// transfer or a death drop (a whole load) — all clear 1.5 comfortably. That gap is
        /// what makes a single threshold separate "an event happened to my cargo" from
        /// "cargo is doing its normal continuous thing" without needing any new state.
        /// </summary>
        /// <remarks>Lives here, not in <c>FeedbackTuning</c>: it decides which replicated changes become a local event, and
        /// gameplay does not depend on presentation. <c>FeedbackTuning.FloatingTextCargoDeltaThreshold</c> is this same value.</remarks>
        public const float CargoChangeEventThreshold = 1.5f;

        private static readonly System.Collections.Generic.List<ChickenCargo> s_activeCargos = new System.Collections.Generic.List<ChickenCargo>();

        /// <summary>
        /// Every live cargo on this peer, in registration order. Read-only: only ChickenCargo adds and removes itself
        /// (Spawned / Despawned), so nothing else can leave a stale or foreign entry. Iterate by index (a
        /// <c>foreach</c> over the interface boxes its enumerator).
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<ChickenCargo> ActiveCargos { get; } = s_activeCargos.AsReadOnly();

        private static void Register(ChickenCargo item) => s_activeCargos.Add(item);
        private static void Unregister(ChickenCargo item) => s_activeCargos.Remove(item);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => s_activeCargos.Clear();

        [Tooltip("Generous broadphase radius for finding piles/bases. Per-target ranges (FoodPile.IsWithinCollectRange / PlayerBase.DepositRadius) gate the actual interaction.")]
        [Min(0.5f)]
        [SerializeField] private float _searchRadius = 5f;

        [Tooltip("Layers searched for piles and bases. Default = Everything; tighten once a Pickup layer is authored.")]
        [SerializeField] private LayerMask _searchMask = ~0;

        [Networked] public float Cargo { get; set; }

        /// <summary>
        /// The chicken that last successfully robbed this one, and a one-shot event id bumped
        /// alongside it. Together they are the <i>only</i> way a victim's §3.2 direction cue
        /// can learn who a steal came from.
        /// </summary>
        /// <remarks>
        /// <b>Why replicated state and not the drain call itself.</b>
        /// <see cref="RPC_DrainStolen"/> already knows the thief — it validates the id — but it
        /// executes on the victim's StateAuthority alone, so pushing the attribution from inside
        /// it would light the bearing on exactly one peer. Writing the answer into replicated
        /// state instead lets every peer observe the same edge (<see cref="ChickenLocalEvents.Stolen"/>) and reach
        /// the same conclusion locally, which is the project's rule for animation and VFX: no
        /// RPC, no second channel.
        /// <para>
        /// The event id exists because <see cref="LastThiefId"/> alone has no edge — robbed twice
        /// by the same chicken, the id never changes and the second theft would go unattributed.
        /// Same one-shot-byte pattern as <c>ChickenController.KnockbackEventId</c>, wrapping at
        /// 255 because only the change matters. Both are <c>private set</c>: a forged thief is
        /// exactly the manufactured blame <c>HitAttribution</c> exists to prevent, so the writer
        /// stays inside the validated drain path.
        /// </para>
        /// </remarks>
        [Networked] public NetworkBehaviourId LastThiefId { get; private set; }

        /// <inheritdoc cref="LastThiefId"/>
        [Networked] public byte StealEventId { get; private set; }

        /// <summary>
        /// Bumped on this chicken's state authority when its whole load is in the base (the last flush came back
        /// "banked" with nothing left to carry). A one-shot like <see cref="StealEventId"/>: every peer observes the
        /// edge (<see cref="ChickenLocalEvents.Deposited"/>) and decides locally who hears the deposit sound. Before
        /// A04 the sound was played here, on whichever peer held state authority, so the master heard every bot's.
        /// </summary>
        [Networked] public byte DepositEventId { get; private set; }

        /// <summary>
        /// Cargo the chicken can hold, after its class specialization has had a say.
        /// Hoarder raises it to a full win's worth.
        /// </summary>
        public float Capacity
        {
            get
            {
                if (_controller == null || _controller.Stats == null) return 0f;
                float capacity = _controller.Stats.CargoCapacity;
                var passive = _controller.Passive;
                return passive != null ? passive.ModifyCargoCapacity(capacity, _controller) : capacity;
            }
        }

        /// <summary>
        /// Deposit rate after both the specialization's say and any active ability's.
        /// </summary>
        /// <remarks>
        /// The single chokepoint for banking speed. Two independent levers feed it and they
        /// stack multiplicatively: a PASSIVE (via <c>ModifyDepositRate</c>) and an ABILITY (via
        /// <see cref="ChickenController.DepositRateMultiplier"/>). Keeping both here means
        /// neither can silently shadow the other, and the SCT-sensitive number stays readable
        /// in one place.
        /// </remarks>
        private float ResolveDepositRate()
        {
            float rate = _matchConfig != null ? _matchConfig.DepositRatePerSecond : 6f;

            var passive = _controller != null ? _controller.Passive : null;
            if (passive != null) rate = passive.ModifyDepositRate(rate, _controller);

            if (_controller != null) rate *= Mathf.Max(0f, _controller.DepositRateMultiplier);

            return rate;
        }
        public float Fraction => Capacity > 0f ? Mathf.Clamp01(Cargo / Capacity) : 0f;

        /// <summary>What a thief can take from this chicken right now: its cargo (<see cref="StealRules.Stealable"/>).</summary>
        public float Stealable => StealRules.Stealable(Cargo);

        /// <summary><see cref="Stealable"/> as a share of <see cref="Capacity"/>, 0 to 1: how loaded this chicken looks to a thief.</summary>
        public float StealableFraction => Capacity > 0f ? Mathf.Clamp01(Stealable / Capacity) : 0f;
        public bool IsFull => Cargo >= Capacity;

        /// <summary>
        /// Room this chicken may still ask food for: <see cref="Capacity"/> less its <see cref="Cargo"/> and less what
        /// it has already asked for and not been answered (<see cref="FoodTransferRules.FreeSpace"/>). The open
        /// requests are local to the state authority; on any other peer this is simply capacity minus cargo.
        /// </summary>
        public float FreeSpace
        {
            get
            {
                return _requests.FreeSpace(Capacity, Cargo, Time.unscaledTime);
            }
        }

        /// <summary>
        /// True when this chicken was standing on a non-empty food pile during the
        /// previous simulation tick. Read by <see cref="ChickenController"/> to apply
        /// the pile-slow source (GDD §6.2). One-tick lag is imperceptible; piles
        /// don't move.
        /// </summary>
        public bool IsPileSlow { get; private set; }

        /// <summary>
        /// True when this chicken is currently depositing cargo at their own base.
        /// </summary>
        public bool IsDepositing
        {
            get
            {
                if (Cargo <= 0f) return false;
                if (_combat != null && _combat.IsRemoved) return false;
                return FindNearestBaseInRange() != null;
            }
        }

        private ChickenController _controller;
        private ChickenCombat _combat;
        private ILogService _log;

        // ---- Local cargo-delta observation (FEEDBACK.md §3.2, case 12) --------
        // Lives here rather than in a separate component precisely because Fusion's
        // ChangeDetector/PropertyReader pair only resolves for the behaviour that DECLARES
        // the [Networked] property — a detector rooted on a sibling would read nothing for
        // Cargo. (The StealEventId edge is a one-shot counter: ChickenLocalEvents polls it.) Strictly
        // observation: nothing in Render() writes networked state, and the whole block runs
        // on every peer, so no RPC and no VFX crossing the wire.
        private ChangeDetector _cargoDetector;
        private PropertyReader<float> _cargoReader;
        private SilentCargoWrite _silentWrite;   // no-pop writes: SetCargoWithoutPop (lab) and food handed back after the end
        private int _stealCreditFrame = -1;      // I5: frame of this thief own steal credit (local, presentation only)
        private PrefabRegistrySO _prefabRegistry;
        private MatchConfigSO _matchConfig;
        private AbilityRegistrySO _abilityRegistry;
        private IMatchEventSink _matchEvents;

        // Receiver-side bounds for RPC_DrainStolen, derived once from the shipped ability pool
        // (see ResolveStealBounds). Cached because the derivation walks the whole registry and
        // the RPC can fire several times in one tick — Snatch robs every carrier in its arc.
        private float _maxSingleSteal;
        private float _maxStealReach;
        private bool  _stealBoundsResolved;

        // This chicken's side of every food transfer (FoodTransferRules): the steals and pecks it has asked for and
        // not been answered, and the deposit flushes it has sent. Open requests gate the settle RPCs and hold their
        // room in the hold (FreeSpace). Local to this state authority, never replicated.
        private readonly FoodRequests<NetworkBehaviourId> _requests = new FoodRequests<NetworkBehaviourId>();

        // Executes this assassin has sent and not yet been paid for, keyed by victim, valued at
        // the most that victim could have carried; gates RPC_CreditExecuteLoot. A separate ring
        // from the steal requests so a loot report can never close a steal request or vice versa,
        // and with its own longer window (StealRules.ExecuteLootWindowSeconds): the report makes
        // two relayed trips in Shared Mode, not the refund's one round trip.
        // Telemetry only (MatchTelemetry "kill" line): what the last execute's loot report said the victim carried and how much of it
        // fitted, read once by AssassinExecute.PayExecuteBounty.
        private float _executeLootDrained;
        private float _executeLootGained;
        private NetworkBehaviourId _executeLootVictim;

        /// <summary>
        /// What the execute on <paramref name="victimId"/> drained from the victim and how much of it fitted into this chicken's
        /// cargo (both 0 if no loot report came), then forgotten. Telemetry only.
        /// </summary>
        internal void TakeExecuteLootForTelemetry(NetworkBehaviourId victimId, out float drained, out float gained)
        {
            bool mine = _executeLootVictim == victimId;
            drained = mine ? _executeLootDrained : 0f;
            gained = mine ? _executeLootGained : 0f;
            _executeLootDrained = 0f;
            _executeLootGained = 0f;
            _executeLootVictim = default;
        }

        private readonly PendingStealLedger<NetworkBehaviourId> _pendingExecutes = StealRules.NewExecuteLootLedger<NetworkBehaviourId>();

        // Accumulators for batched RPCs (Stage D)
        private PlayerBase _activeBaseTarget;
        private float _pendingBaseFood;
        private int _baseDepositTicks;

        // Static array for broadphase overlaps to prevent per-tick allocation
        private static readonly Collider[] _overlapHits = new Collider[32];

        [Inject]
        public void Construct(ILogService log, PrefabRegistrySO prefabRegistry, MatchConfigSO matchConfig, AbilityRegistrySO abilityRegistry, IMatchEventSink matchEvents)
        {
            _log = log;
            _prefabRegistry = prefabRegistry;
            _matchConfig = matchConfig;
            _abilityRegistry = abilityRegistry;
            _matchEvents = matchEvents;
        }

        public override void Spawned()
        {
            Register(this);
            SelfInject.Ensure(this, _log != null);

            if (_matchEvents == null)
            {
                _log?.Error(Source, $"{name}: IMatchEventSink was not injected, so this chicken's deposits and " +
                    "steals will not be announced to progression. Check the IMatchEventSink binding in ProjectInstaller.");
            }

            _controller = GetComponent<ChickenController>();
            _combat = GetComponent<ChickenCombat>();
            _loot = GetComponent<ThiefLoot>();
            _marked = new MarkedStealBook<NetworkBehaviourId>(_requests);

            _cargoDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _cargoReader = GetPropertyReader<float>(nameof(Cargo));

            ResolveStealBounds();

            _log?.Debug(Source, $"Spawned. HasStateAuthority={HasStateAuthority}.");
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Unregister(this);
        }

        /// <summary>
        /// Local-only, on every peer: the replicated <see cref="Cargo"/> value turned into the §3.2
        /// <c>-5 🌽</c> / <c>+5 🌽</c> floating numbers, with a *loss* treated as one more victim-hit trigger
        /// (case 12 is a hit as much as a knockback is — someone just took your food). This behaviour only decides
        /// that the change is meaningful and raises <see cref="ChickenLocalEvents.CargoChanged"/>; the number and
        /// the hit beat are drawn by its listener (<c>HitFeedback</c>). The <see cref="StealEventId"/> edge that gives that
        /// hit a <i>direction</i> is observed by <see cref="ChickenLocalEvents"/> (its <c>Stolen</c> event).
        /// </summary>
        /// <remarks>
        /// The delta is read out of the change detector's previous/current buffers rather
        /// than from a cached field, so it is exactly the change Fusion applied, with no
        /// chance of drifting out of sync with the replicated value.
        ///
        /// Only discrete, meaningful changes surface: continuous collection and deposit
        /// drain move Cargo by a fraction per frame and are filtered by
        /// <see cref="CargoChangeEventThreshold"/> — see that constant
        /// for why a single threshold cleanly separates the two. Deposits deliberately get
        /// no popup: the base's own deposit burst and the score readout already tell that
        /// story, and a stream of <c>-1 🌽</c> at your own base would be noise, not feedback.
        /// </remarks>
        public override void Render()
        {
            // PropertyReader<T> is a struct (no null state) — the detector is the only
            // thing that can be missing, and only before Spawned has run.
            if (_cargoDetector == null) return;
            if (_controller != null && _controller.IsDecoy) return;

            // The robbery edge (StealEventId) is ChickenLocalEvents' to observe, like every one-shot counter. Observed
            // here too so it lands in the same Render as the cargo delta below, whichever sibling renders first.
            _controller?.LocalEvents.Observe();

            foreach (var changed in _cargoDetector.DetectChanges(this, out var previous, out var current))
            {
                if (changed != nameof(Cargo)) continue;

                if (_silentWrite.ConsumeChange()) continue;

                var (before, after) = _cargoReader.Read(previous, current);
                float delta = after - before;
                if (Mathf.Abs(delta) < CargoChangeEventThreshold) continue;

                // A drain into a base is not a loss to anyone — it is the point of the game.
                if (delta < 0f && IsDepositing) continue;

                // The floating number, the held steal +n (I5) and the cargo-loss hit beat are presentation: HitFeedback
                // draws them from this local event. A gain uses up the pending steal credit whether or not it is held.
                int stealCreditFrame = _stealCreditFrame;
                if (delta > 0f) _stealCreditFrame = -1;
                if (_controller != null && !_controller.LocalEvents.RaiseCargoChanged(delta, stealCreditFrame))
                    LocalRaise.WarnNobodyListens(_log, nameof(ChickenLocalEvents.CargoChanged), this, _controller.IsDecoy,
                        "the cargo +n / -n pop, the held steal credit and the cargo-loss hit beat are not drawn");
            }

            _silentWrite.EndRender(Time.frameCount);
        }

        /// <summary>
        /// Ability Lab only: writes <see cref="Cargo"/> without the local <c>+n</c> / <c>-n</c>
        /// pop or the cargo-loss hit beat, so the dummy refill after a steal does not read as the
        /// victim gaining food. State authority only. The write replicates like any other; only
        /// this peer's presentation of it is skipped, which is enough because the lab is solo
        /// (<c>GameMode.Single</c>). Gameplay code must keep writing <see cref="Cargo"/> directly.
        /// </summary>
        public void SetCargoWithoutPop(float value)
        {
            if (!HasStateAuthority)
            {
                _log?.Warn(Source, $"{name}: SetCargoWithoutPop({value:0.0}) ignored - no state authority here.");
                return;
            }
            Cargo = value;
            _silentWrite.Arm(Time.frameCount);
        }

        /// <summary>The specialization's name for the steal log ("Assassin_Thief"), or "-" with none.</summary>
        private static string SpecOf(ChickenController c) => c != null && c.Passive != null ? c.Passive.Subclass.ToString() : "-";

        public void FlushBaseDeposit()
        {
            if (_pendingBaseFood > 0f)
            {
                if (_activeBaseTarget != null && _activeBaseTarget.Object != null && _activeBaseTarget.Object.IsValid)
                {
                    // Dev-tools diagnostics (Source Base): this peer's view of the flush the host is about to validate.
                    if (CluckWars.Diagnostics.DevTools.Available && _log != null)
                    {
                        var c = _controller;
                        _log.Info("Base", CluckWars.Diagnostics.DepositDiagnostics.FlushLine(
                            c != null && c.Object != null ? c.Object.InputAuthority.ToString() : name, c != null ? c.HomeCornerIndex : -1,
                            transform.position, _activeBaseTarget.CornerIndex, _activeBaseTarget.transform.position,
                            _activeBaseTarget.DepositRadius, _pendingBaseFood));
                    }
                    // Recorded before the RPC: a base this peer owns (master, bots) settles synchronously inside the call.
                    // The cargo was debited tick by tick; the base answers with "banked" (the stat is counted then)
                    // or bounces the flush back (RPC_SettleDeposit).
                    ushort flushId = _requests.SendDeposit(_activeBaseTarget.Id, _pendingBaseFood, Time.unscaledTime);
                    _activeBaseTarget.RPC_AddFood(_pendingBaseFood, Id, flushId);
                }
                else
                {
                    // The base went away between the debit and the flush (despawn, scene unload). Nobody can bank
                    // it or bounce it, so it goes straight back into the hold instead of being dropped.
                    AddToHold(_pendingBaseFood);
                    _log?.Warn(Source, $"{name}: the base went away with {_pendingBaseFood:0.00} food debited for it - returned to the hold.");
                }
                _pendingBaseFood = 0f;
            }
            _activeBaseTarget = null;
            _baseDepositTicks = 0;
        }

        public void FlushAll()
        {
            FlushBaseDeposit();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            var stats = _controller != null ? _controller.Stats : null;
            if (stats == null)
            {
                FlushAll();
                return;
            }

            // Pile food is no longer drained here at all — PeckAbilitySO takes it, one
            // press at a time. What remains is the pile-slow flag, which is about STANDING
            // on a pile rather than about collecting from it, so it is updated every tick
            // regardless of control state.
            UpdatePileSlow();

            if (GameManager.BankOpenNow) TryDepositAtNearbyBase();
            else KeepUnsentDeposit();
        }

        /// <summary>The bank has closed (BL-318): what was debited for a flush not sent yet goes back into the hold.</summary>
        private void KeepUnsentDeposit()
        {
            if (_pendingBaseFood > 0f)
            {
                AddToHold(_pendingBaseFood);
                SilenceReturnAfterEnd();
            }
            _pendingBaseFood = 0f;
            _activeBaseTarget = null;
            _baseDepositTicks = 0;
        }

        /// <summary>
        /// Call after writing returned food back into <see cref="Cargo"/>: once the match has ended, that write raises no
        /// cargo pop on the parked chicken (BL-318). State authority's own presentation only, like every silent write.
        /// </summary>
        private void SilenceReturnAfterEnd()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Object == null || !gm.Object.IsValid || gm.State != MatchState.Ended) return;
            _silentWrite.Arm(Time.frameCount);
        }

        /// <summary>
        /// Maintains <see cref="IsPileSlow"/> — the GDD §6.2 movement penalty for standing
        /// on a pile. This is all that survives of the old automatic collection: the drain
        /// itself moved to <c>PeckAbilitySO</c>, but the slow was never about collecting,
        /// only about being on the pile, so it still runs every tick.
        /// </summary>
        /// <remarks>
        /// Previously the flag was only written inside the collection path, so a stunned
        /// chicken kept whatever value it had when the stun landed. It is now written
        /// unconditionally, which is both simpler and correct.
        /// </remarks>
        private void UpdatePileSlow()
        {
            var pile = FindNearestPileInRange();
            IsPileSlow = pile != null && !pile.IsEmpty;
        }

        private void TryDepositAtNearbyBase()
        {
            var playerBase = FindNearestBaseInRange();
            if (playerBase == null)
            {
                FlushBaseDeposit();
                if (Cargo > 0f)
                {
                    if (_log != null && _log.IsEnabled(Logging.LogLevel.Verbose))
                    {
                        _log.Verbose(Source, $"TryDeposit: carrying {Cargo:0.0} but no owned base in range " +
                            $"(owner={Object.InputAuthority}, pos={transform.position}).");
                    }
                }
                return;
            }

            if (playerBase != _activeBaseTarget)
            {
                FlushBaseDeposit();
                _activeBaseTarget = playerBase;
            }

            if (Cargo <= 0f)
            {
                FlushBaseDeposit();
                return;
            }

            if (playerBase.IsClaimed && playerBase.Owner != Object.InputAuthority && !(_controller != null && _controller.IsBot))
            {
                _log?.Warn(Source, $"Assert: base '{playerBase.name}' is claimed by {playerBase.Owner} but player {Object.InputAuthority} is depositing into it.");
            }

            float desiredTransfer = ResolveDepositRate() * Runner.DeltaTime;

            float transfer = Mathf.Min(Cargo, desiredTransfer);
            Cargo -= transfer;
            if (transfer <= 0f)
            {
                FlushBaseDeposit();
                return;
            }

            _pendingBaseFood += transfer;
            _baseDepositTicks++;

            // The batch window is shared with PlayerBase's receiver-side bound — see
            // BaseDepositRules.FlushSeconds for why the two must not drift apart.
            int ticksToFlush = Mathf.RoundToInt(BaseDepositRules.FlushSeconds * Runner.TickRate);
            if (_baseDepositTicks >= ticksToFlush || Cargo <= 0f)
            {
                // Nothing is zeroed and nothing is played here: both were already drained to exactly 0 above, a base
                // this peer owns may bounce the flush back inside FlushBaseDeposit, and "deposit complete" is only
                // true once the base says so (RPC_SettleDeposit).
                FlushBaseDeposit();
            }
        }

        // Deposit proximity is a ground-plane test (Planar.SqrDistance): a chicken's pivot floats ~1 unit above the
        // base pivot (capsule centre), so a full 3D distance pushes an in-range chicken outside the tuned radius and
        // the interaction silently never fires. Playtest evidence: bots parked ~1.45 horizontal from a 1.6-radius
        // pile, but 3D distance was ~1.8 → no pile ever drained, no one could score. Pile collection does not come
        // through here at all: FoodPile.DistanceToSurface is XZ by construction.

        /// <summary>
        /// Nearest pile whose SURFACE this chicken is close enough to drain. Ranking is by
        /// surface distance too: against a 7×4 island, centre distance would rate a chicken
        /// standing on the island's rim as further away than a small pile several metres off.
        /// </summary>
        private FoodPile FindNearestPileInRange()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, _searchRadius, _overlapHits, _searchMask, QueryTriggerInteraction.Collide);
            var selfPos = transform.position;
            FoodPile best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                var col = _overlapHits[i];
                var pile = col.GetComponentInParent<FoodPile>();
                if (pile == null) continue;
                // Physics can hand back a pile whose NetworkObject isn't live yet; the
                // surface test reads [Networked] Amount / FootprintSize, which throws
                // on an unspawned object.
                if (pile.Object == null || !pile.Object.IsValid) continue;
                if (!pile.IsWithinCollectRange(selfPos)) continue;

                float distance = pile.DistanceToSurface(selfPos);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = pile;
                }
            }
            return best;
        }

        private PlayerBase FindNearestBaseInRange()
        {
            // Deposit gate is the chicken's home corner, not InputAuthority — bots all
            // share [Player:None] authority, so an owner comparison would let every bot
            // deposit at every unowned base (pooled, misattributed scores).
            var bases = PlayerBase.ActiveBases;
            int homeCorner = _controller != null ? _controller.HomeCornerIndex : -1;
            if (homeCorner < 0) return null;
            PlayerBase best = null;
            float  bestSqr  = float.MaxValue;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null || b.Object == null || !b.Object.IsValid) continue;
                if (b.CornerIndex != homeCorner) continue;
                float sqr = Planar.SqrDistance(b.transform.position, transform.position);
                float r   = b.DepositRadius;
                if (sqr > r * r) continue;
                if (sqr < bestSqr) { bestSqr = sqr; best = b; }
            }
            return best;
        }

        /// <summary>
        /// Derives the receiver-side bounds <see cref="RPC_DrainStolen"/> validates against from
        /// the shipped ability pool, once per spawn.
        /// </summary>
        /// <remarks>
        /// Leaving <see cref="_stealBoundsResolved"/> false is graceful degradation, not a
        /// silent pass: the magnitude and range checks are skipped so a missing binding cannot
        /// reject every legitimate steal in the match, the failure is logged as an Error, and
        /// the attribution check — which needs no authored data — still stands on its own. Same
        /// shape as <c>PlayerBase</c>'s missing-<c>MatchConfigSO</c> path.
        /// </remarks>
        private void ResolveStealBounds()
        {
            if (_abilityRegistry != null)
            {
                _maxSingleSteal = StealRules.MaxSingleSteal(_abilityRegistry.All);
                _maxStealReach  = StealRules.MaxReach(_abilityRegistry.All);
            }

            _stealBoundsResolved = _maxSingleSteal > 0f && _maxStealReach > 0f;
            if (_stealBoundsResolved) return;

            _log?.Error(Source, $"{name}: no steal bounds could be derived from the AbilityRegistry " +
                $"(maxAmount={_maxSingleSteal:0.00}, maxReach={_maxStealReach:0.00}), so RPC_DrainStolen " +
                "cannot check how much a caller asks for or how far away the thief is standing. " +
                "Check that ProjectInstaller._abilityRegistry is assigned and that every steal " +
                "ability is listed in its All array.");
        }

        /// <summary>Puts arriving food into the hold, up to its free room. What does not fit is not held (and is said so).</summary>
        private void AddToHold(float amount)
        {
            float toCargo = FoodTransferRules.Fit(amount, FreeSpace);
            if (toCargo > 0f) Cargo += toCargo;
            WarnOverflow("returned food", amount - toCargo);
        }

        /// <summary>Food that had no room on arrival is gone (there is no store beyond the capacity): never silently.</summary>
        private void WarnOverflow(string what, float overflow)
        {
            if (overflow > 1e-3f)
                _log?.Warn(Source, $"{name}: {overflow:0.00} of {what} did not fit (capacity {Capacity:0.0}, cargo {Cargo:0.0}) and is not held.");
        }

        /// <summary>One bite of this chicken's class: the most a single peck can be worth (<c>PeckAbilitySO</c>).</summary>
        public float MaxPeck => Abilities.PeckAbilitySO.AmountFor(_controller);

        // One "settled without an open request" line per owner per 2 s (a stall produces a burst of them).
        private static readonly RpcRejectionLimiter LateSettleLimiter = new RpcRejectionLimiter();
        private static readonly RpcRejectionLimiter ResetRejectionLimiter = new RpcRejectionLimiter();

        private void WarnLateSettle(string rpc, in RpcInfo info, string owner, ushort requestId, float credited)
        {
            if (!LateSettleLimiter.Allow(info.Source, out string held)) return;
            _log?.Warn(Source, $"{name}: {rpc} #{requestId} from {owner} matched no open request (expired or overwritten); " +
                $"the sender is its state authority, so {credited:0.00} was honoured, capped at one request's worth." +
                held);
        }

        /// <summary>
        /// The ONE pecker-side entry point for foraging: asks <paramref name="pile"/>'s authority for up to
        /// <paramref name="amount"/> and records the request. Nothing is credited here; the pile answers with what
        /// it really removed (<see cref="RPC_SettlePeck"/>), one round trip later at most, at once on the pile's own peer.
        /// </summary>
        public void RequestPeck(FoodPile pile, float amount)
        {
            if (pile == null) return;

            // Opened before the RPC: a pile this peer owns settles synchronously inside the call.
            if (!_requests.AskPeck(pile.Id, amount, Capacity, Cargo, Time.unscaledTime, out float asked, out ushort requestId)) return;
            pile.RPC_Drain(asked, Id, requestId);
        }

        /// <summary>
        /// The pile's answer to <see cref="RequestPeck"/>: <paramref name="amount"/> is what it actually removed for
        /// request <paramref name="requestId"/> (0 when another pecker got there first, or the pile refused).
        /// Honoured only from the pile's own authority. With that verified, a report whose request is no longer open
        /// (expired, overwritten) is still credited, up to one bite: the pile has already debited it.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SettlePeck(float amount, NetworkBehaviourId pileId, ushort requestId, RpcInfo info = default)
        {
            if (Runner == null || !Runner.TryFindBehaviour(pileId, out FoodPile pile) || !RpcClaim.SenderSpeaksFor(pile, info))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_SettlePeck({amount:0.00}) from {info.Source} - {pileId} is not a pile it speaks for.");
                return;
            }

            var settled = _requests.SettlePeck(pileId, requestId, amount, MaxPeck, Capacity, Cargo, Time.unscaledTime);
            if (settled.Credited <= 0f && settled.Overflow <= 0f) return;   // the pile was emptied first, or it refused: a legal no-op

            if (settled.ToCargo > 0f)
            {
                Cargo += settled.ToCargo;
                _controller.Abilities?.NotePeckFed();   // food landed: the "just landed" fresh state opens (a landing that took 0 opens none)
            }
            WarnOverflow("a peck", settled.Overflow);
            if (settled.Outcome == SettleOutcome.Late) WarnLateSettle(nameof(RPC_SettlePeck), info, pile.name, requestId, settled.Credited);
            else if (_log != null && _log.IsEnabled(Logging.LogLevel.Verbose))
                _log.Verbose(Source, $"Pecked +{settled.Credited:0.00} from {pile.name} (asked {settled.Requested:0.00}) → Cargo={Cargo:0.0}.");
        }

        /// <summary>
        /// The ONE thief-side steal (A20): this chicken tries to take up to <paramref name="amount"/> from
        /// <paramref name="victim"/>. Gate (<see cref="StealRules.CanStealFrom"/>: a shelled victim is not even
        /// asked), clamp (<see cref="StealMath.Clamp"/>: the amount, this chicken's free room, what the victim
        /// holds), request (<see cref="RequestSteal"/>). Returns what was asked for; 0 when nothing was.
        /// </summary>
        /// <remarks>
        /// <paramref name="amount"/> is what the thief is entitled to after its own passive: an ability passes
        /// <c>AbilityBaseSO.StealFrom</c>, which applies it. Every ordinary steal in the game comes through here, so the
        /// "loaded thief cannot steal" and "a shell gives nothing" rules cannot differ between abilities. The Thief's marked rival has its own path
        /// (<see cref="RequestMarkedSteal"/>), taken first by the Steal ability; every other steal comes through here.
        /// </remarks>
        public float StealFrom(ChickenController victim, float amount)
        {
            if (!StealRules.CanStealFrom(victim)) return 0f;
            var victimCargo = victim.Cargo;
            if (victimCargo == null) return 0f;

            float take = StealMath.Clamp(amount, Capacity - Cargo, victimCargo.Stealable);
            if (take <= 0f) return 0f;

            RequestSteal(victimCargo, take);
            return take;
        }

        /// <summary>
        /// Tells progression that this chicken, the thief, really received <paramref name="amount"/> of
        /// <paramref name="victim"/>'s food. Announce only: the cargo is written by the caller.
        /// </summary>
        /// <remarks>
        /// <b>When:</b> only at a thief-side settlement, where the food actually lands in this cargo, never when a steal is
        /// requested. A request can still be refused by the victim's authority (shell, wall, empty load, expired), so
        /// announcing it would count food nobody got. The three settlement points are <see cref="RPC_SettleSteal"/> (every
        /// ordinary steal), <see cref="RPC_SettleMarkedSteal"/> (the Thief's marked steal, the take only) and
        /// <see cref="RPC_CreditExecuteLoot"/> (the Assassin execute's loot, never the flat execute bounty).
        /// <b>Amount:</b> what fitted into the cargo (<c>ToCargo</c> / <c>Take</c> / <c>gained</c>), not what was asked or
        /// drained: food that did not fit is lost, not stolen. All three run on this chicken's own state authority, so the actor
        /// is this chicken. Nothing is announced for a non-positive amount.
        /// <para>
        /// <b>Resimulation, the <c>Runner.IsForward</c> guard (here, in <c>RPC_SettleDeposit</c> for <c>ResourceBanked</c> and in
        /// <c>AbilityController.TryActivate</c> for <c>AbilityResolved</c>).</b> Fusion resimulates only on a client predicting
        /// from a newer snapshot; a state authority is never rolled back and an RPC body runs once on delivery, so today the guard
        /// is always true here. It is kept because it costs nothing and a future prediction change must not double-fire an
        /// announcement. The credit itself is never guarded.
        /// </para>
        /// </remarks>
        private void AnnounceStolen(ChickenController victim, float amount)
        {
            if (!(amount > 0f)) return;

            if (Runner.IsForward)
                _matchEvents?.ResourceStolen(MatchActorId.Of(Object), MatchActorId.Of(victim), amount);
        }

        /// <summary>
        /// The request half of <see cref="StealFrom"/>, which is its only caller: asks <paramref name="victim"/>'s
        /// authority to drain up to <paramref name="amount"/> and records the request. Nothing is credited here; the
        /// victim answers with what it really drained (<see cref="RPC_SettleSteal"/>).
        /// </summary>
        /// <remarks>
        /// The open request is what lets <see cref="RPC_SettleSteal"/> refuse a report no steal asked for. It is opened
        /// before the RPC because a local invoke (bot or solo victim) settles synchronously inside the call.
        /// </remarks>
        private void RequestSteal(ChickenCargo victim, float amount)
        {
            if (amount <= 0f || victim == null) return;
            if (_controller == null || victim._controller == null)
            {
                _log?.Error(Source, $"{name}: RequestSteal({amount:0.00}) skipped - thief or victim has no ChickenController yet.");
                return;
            }

            // The caller clamped to capacity minus cargo; requests still open hold room too (the other rivals of one
            // multi-target Snatch), so the free room has the last word.
            if (!_requests.AskSteal(victim._controller.Id, amount, Capacity, Cargo, Time.unscaledTime, out float asked, out ushort requestId)) return;

            // Told before the call, like the open request: a victim this peer also owns answers inside it, and the hit-steal's lock (and, from the Enforcer's slice, the debts' pending Steal)
            // must already hold this request id when the answer comes (RPC_SettleSteal).
            _controller.Hits?.OnStealOpened(victim._controller.Id, requestId);
            _controller.Debts?.OnStealOpened(victim._controller.Id, requestId);
            victim.RPC_DrainStolen(asked, _controller.Id, requestId);
        }

        /// <summary>
        /// The untrusted steal path: a thief's ability asking this chicken's authority to hand
        /// over <paramref name="amount"/> of its <see cref="Cargo"/>. Five callers: Snatch,
        /// Scrap, Sneaky Steal and Dive Bomb cast at a target they resolved through an aim
        /// shape, and Spine Coat arrives by <i>contact</i> instead — it arms
        /// <c>ChickenController.StealBackAmount</c> and the drain fires later from
        /// <c>CheckCollisionSlow</c>, with no aim shape and so no reach of its own. The thief
        /// has credited nothing yet: this side drains what is actually there and reports that
        /// amount back (<see cref="RPC_SettleSteal"/>), so two thieves on one load share it.
        /// </summary>
        /// <remarks>
        /// <c>RpcSources.All</c> means <em>any</em> peer can call this on <em>any</em> chicken,
        /// so everything it is handed is a claim to be checked, not a fact.
        /// <para>
        /// <b><paramref name="thiefId"/> exists because the receiver cannot infer the thief.</b>
        /// <paramref name="info"/> carries a <c>PlayerRef</c>, and every bot shares
        /// <c>PlayerRef.None</c> (<c>MatchBootstrapper.TrySpawnBots</c>), so a sender-only rule
        /// could not tell one bot thief from another — or from no one. Naming the thief turns
        /// the question into one the receiver can answer: is the caller entitled to act for that
        /// chicken, and was that chicken close enough to reach this one. Same
        /// <c>Runner.TryFindBehaviour</c> mechanism <see cref="RPC_TransferAllToExecutor"/>
        /// already uses; it resolves to the <c>ChickenController</c> rather than the thief's
        /// <c>ChickenCargo</c> because every fact the rules need — authority, decoy status,
        /// position, move speed — is on the controller.
        /// </para>
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_DrainStolen(float amount, NetworkBehaviourId thiefId, ushort requestId, RpcInfo info = default)
        {
            if (!IsPlausibleAmount(amount, out string amountRejection))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_DrainStolen({amount:0.00}) from {info.Source} — {amountRejection}");
                ReportRefusalToSender(thiefId, requestId, info);
                return;
            }

            if (!TryResolveThief(thiefId, info, out var thief, out string thiefRejection))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_DrainStolen({amount:0.00}) from {info.Source} — {thiefRejection}");
                ReportRefusalToSender(thiefId, requestId, info);
                return;
            }

            ReportSteal(thief, DrainForThief(thief, amount, out _), requestId);
        }

        /// <summary>
        /// Victim side of a steal, once the thief is resolved: what this authority really drains for <paramref name="amount"/>, 0 for a refusal
        /// (<paramref name="refused"/> true) or an empty load. The one drain body, shared by <see cref="RPC_DrainStolen"/> and the Thief's marked steal
        /// (<see cref="RPC_DrainStolenMarked"/>), so a shell, a wall or an empty load can never differ between them.
        /// </summary>
        private float DrainForThief(ChickenController thief, float amount, out bool refused)
        {
            refused = false;

            // Steal-proof (Egg Shell / Turtle Mode). Every thief checks StealRules.CanStealFrom
            // before asking, so reaching this point means the shell went up inside one round trip
            // of the thief's scan (the same sub-RTT race Immovable has). The thief has credited
            // nothing, so there is nothing to give back: a report of zero closes its request.
            // A base wall arrived the same way: the victim stepped through it inside one round trip (BaseWallRules).
            bool walled = PlayerBase.WallBetween(thief.transform.position, transform.position);
            if (_controller.IsStealProof || walled)
            {
                _log?.Info(Source, $"{name}: steal by {thief.name} hit {(walled ? "a base wall" : "a shell that went up")} " +
                                   "inside one round trip — nothing drained.");
                refused = true;
                return 0f;
            }

            if (Stealable <= 0f)
            {
                // Not an attack: the victim banked or lost the load between the thief's scan and
                // this tick (another thief may have taken it first). The thief is told so and
                // credits nothing: its estimate of this load never became food.
                _log?.Debug(Source, $"{thief.name} stole from an empty load — nothing to drain.");
                return 0f;
            }

            // Never more than the victim holds (an execute's loot is ordinary cargo, so it is taken like any other food).
            float actual = StealRules.DrainAmount(amount, Cargo);
            if (actual <= 0f) return 0f;   // a marked steal may ask for nothing (a full Thief): no drain, no steal event
            Cargo = Mathf.Max(0f, Cargo - actual);

            // Name the thief for the victim's §3.2 direction cue — see LastThiefId, and
            // HitFeedback.OnStolen for the observation half. Written only HERE, after the drain has
            // actually landed: a rejected steal and a steal against an empty load both return
            // above without touching these, because neither is an impact and neither may name
            // anybody. Both properties go out in this one tick, so every peer sees the id and
            // the name it points at in the same snapshot.
            LastThiefId = thief.Id;
            StealEventId++;

            _log?.Info(Source, $"Stolen: -{actual:0.00} from {name} [{_controller.Class}/{SpecOf(_controller)}] by {thief.name} " +
                               $"[{thief.Class}/{SpecOf(thief)}] → Cargo={Cargo:0.0}.");

            _log?.Info(MatchTelemetry.Source, MatchTelemetry.Steal(MatchTelemetry.Tick(Runner), MatchTelemetry.Seat(thief), MatchTelemetry.Seat(_controller), actual));
            return actual;
        }

        /// <summary>
        /// Victim side: tells the thief's authority what was really drained for its request, 0 for a refusal or an
        /// empty load, so that request is closed and the thief credits exactly that.
        /// </summary>
        private void ReportSteal(ChickenController thief, float actual, ushort requestId)
        {
            if (thief.Cargo != null)
            {
                thief.Cargo.RPC_SettleSteal(actual, _controller.Id, requestId);
                return;
            }

            // A thief that passed TryResolveThief is a real chicken, and every real chicken carries a ChickenCargo.
            if (actual > 0f)
                _log?.Error(Source, $"{name}: cannot report the steal — {thief.name} has no ChickenCargo, so {actual:0.00} drained food is lost.");
        }

        /// <summary>
        /// A rejected <see cref="RPC_DrainStolen"/> still answers when the named thief is a chicken the sender owns: a
        /// report of zero for that request, so it is closed now instead of holding room in the thief's hold until it
        /// expires (an honest steal at the edge of reach is refused this way). A call naming a chicken the sender
        /// does not own gets no answer.
        /// </summary>
        private void ReportRefusalToSender(NetworkBehaviourId thiefId, ushort requestId, in RpcInfo info)
        {
            if (Runner == null || !Runner.TryFindBehaviour(thiefId, out ChickenController named)) return;
            if (named == _controller || !RpcClaim.SenderSpeaksFor(named, info)) return;
            ReportSteal(named, 0f, requestId);
        }

        /// <summary>
        /// The victim's answer to <see cref="RequestSteal"/>: <paramref name="amount"/> is what its authority
        /// actually drained for request <paramref name="requestId"/> (0 when the steal was refused or the load was gone).
        /// </summary>
        /// <remarks>
        /// Honoured only when the sender is entitled to speak for the named victim (<see cref="RpcClaim"/>: a bot
        /// victim is owned by the master) and only against the open request it names, which is closed: a report
        /// cannot be sent without a steal having been asked for, and it is worth at most what was asked. Strict on
        /// purpose, unlike the pile and base reports: the sender is any client that owns a chicken.
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SettleSteal(float amount, NetworkBehaviourId victimId, ushort requestId, RpcInfo info = default)
        {
            if (Runner == null || !Runner.TryFindBehaviour(victimId, out ChickenController victim) ||
                victim == _controller || !RpcClaim.SenderSpeaksFor(victim, info))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_SettleSteal({amount:0.00}) from {info.Source} - {victimId} is not a victim it speaks for.");
                return;
            }

            var settled = _requests.SettleSteal(victimId, requestId, amount, Capacity, Cargo, Time.unscaledTime);
            if (settled.Outcome == SettleOutcome.Refused)
            {
                _log?.Warn(Source, $"{name}: rejected RPC_SettleSteal({amount:0.00}) #{requestId} from {info.Source} - no such steal is open on {victim.name} " +
                    "(unsolicited, already settled or expired).");
                return;
            }
            _controller.Hits?.OnStealSettled(victimId, requestId, settled.Credited);   // a hit-steal's lock: given back on a 0, an event on a take
            _controller.Debts?.OnStealSettled(victimId, requestId, settled.Credited);  // a Steal that used debts: a take cashes them
            if (settled.Credited <= 0f && settled.Overflow <= 0f) return;   // refused, or the load was gone: a legal no-op

            if (settled.ToCargo > 0f) Cargo += settled.ToCargo;
            WarnOverflow("a steal", settled.Overflow);
            if (settled.ToCargo <= 0f) return;
            AnnounceStolen(victim, settled.ToCargo);
            _stealCreditFrame = Time.frameCount;   // I5: Render holds this gain own +n until the kernels land
            _log?.Debug(Source, $"Steal settled: +{settled.Credited:0.00} from {victim.name} (asked {settled.Requested:0.00}) → Cargo={Cargo:0.0}.");
        }

        // ---- The Thief's marked steal (BL-217): a steal that also pays the loot bounty, authority-confirmed like every food transfer ----

        private MarkedStealBook<NetworkBehaviourId> _marked;
        private ThiefLoot _loot;

        /// <summary>A marked steal has been sent and not answered (inside the settle window). While it is, the mark does not time out: the answer decides it.</summary>
        public bool MarkedStealPending => _marked != null && _marked.Pending(Time.unscaledTime);

        /// <summary>
        /// The Thief's marked steal, thief side: reserves room for the take (a steal's normal take, <paramref name="amount"/> already scaled by the passive,
        /// held to the free room and to what the victim carries) and then for the <paramref name="bounty"/> in what is left, records the request and asks
        /// the victim's authority (<see cref="RPC_DrainStolenMarked"/>). Nothing is credited here (<see cref="MarkedStealBook{TKey}"/> holds the rules).
        /// Called by <c>ThiefLoot.TakeMarked</c> on the Thief's own state authority only. False when nothing was sent (a shell, a marked steal still open,
        /// no authority): the mark stays.
        /// </summary>
        public bool RequestMarkedSteal(ChickenController victim, float amount, float bounty)
        {
            if (!HasStateAuthority || victim == null || victim.Cargo == null || _controller == null)
            {
                _log?.Error(Source, $"{name}: RequestMarkedSteal ignored (authority={HasStateAuthority}, victim={(victim != null ? victim.name : "null")}) - a wiring fault.");
                return false;
            }
            if (!StealRules.CanStealFrom(victim))
            {
                _log?.Info(Source, $"{name}: marked steal on {victim.name} refused - steal-proof.");
                return false;
            }

            // Recorded BEFORE the call: on a shared authority (a bot, solo) the victim's answer comes back synchronously inside it.
            if (!_marked.TryOpen(victim.Id, amount, victim.Cargo.Stealable, bounty, Capacity, Cargo, Time.unscaledTime, out float take, out ushort id)) return false;
            victim.Cargo.RPC_DrainStolenMarked(take, _controller.Id, id);
            return true;
        }

        /// <summary>
        /// Victim side of a marked steal: drains what is really there (up to <paramref name="amount"/>, which may be 0: an empty beak, or a full Thief) through
        /// the same body as an ordinary steal (<see cref="DrainForThief"/>) and tells the Thief's authority whether the steal reached this chicken or was
        /// refused (<see cref="RPC_SettleMarkedSteal"/>). The victim does not judge the mark: the Thief's own ledger decides whether a bounty is owed, and a
        /// forged call here can drain no more than an ordinary steal can (same thief, range and amount bounds).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_DrainStolenMarked(float amount, NetworkBehaviourId thiefId, ushort requestId, RpcInfo info = default)
        {
            string rejection = null;
            if (!(amount >= 0f) || float.IsInfinity(amount)) rejection = "the amount is not a finite number of zero or more.";
            else if (amount > 0f) IsPlausibleAmount(amount, out rejection);
            if (rejection != null)
            {
                _log?.Warn(Source, $"{name}: rejected RPC_DrainStolenMarked({amount:0.00}) from {info.Source} — {rejection}");
                ReportMarkedRefusalToSender(thiefId, requestId, info);
                return;
            }

            if (!TryResolveThief(thiefId, info, out var thief, out string thiefRejection))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_DrainStolenMarked({amount:0.00}) from {info.Source} — {thiefRejection}");
                ReportMarkedRefusalToSender(thiefId, requestId, info);
                return;
            }

            float actual = DrainForThief(thief, amount, out bool refused);
            if (thief.Cargo != null) thief.Cargo.RPC_SettleMarkedSteal(actual, !refused, _controller.Id, requestId);
            else _log?.Error(Source, $"{name}: cannot report the marked steal — {thief.name} has no ChickenCargo.");
        }

        /// <summary>A rejected marked drain still answers when the named thief is a chicken the sender owns: "refused, nothing drained", so its slot closes now.</summary>
        private void ReportMarkedRefusalToSender(NetworkBehaviourId thiefId, ushort requestId, in RpcInfo info)
        {
            if (Runner == null || !Runner.TryFindBehaviour(thiefId, out ChickenController named)) return;
            if (named == _controller || !RpcClaim.SenderSpeaksFor(named, info) || named.Cargo == null) return;
            named.Cargo.RPC_SettleMarkedSteal(0f, false, _controller.Id, requestId);
        }

        /// <summary>
        /// The victim's answer to <see cref="RequestMarkedSteal"/>, on the Thief's authority: <paramref name="stolen"/> is what the victim really drained and
        /// <paramref name="reached"/> says the steal got through (false: a shell or a wall refused it). Honoured only from the victim's own authority
        /// (<see cref="RpcClaim"/>), against the one open marked steal it names (id and victim), inside the settle window, once. A refusal closes the slot and
        /// credits nothing; the mark stays. Otherwise the stolen food is credited first and the bounty into the room left, both held to the free room; what
        /// does not fit is lost. This is the only place the loot bounty becomes food, and only after the victim's report: no optimistic credit.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SettleMarkedSteal(float stolen, bool reached, NetworkBehaviourId victimId, ushort requestId, RpcInfo info = default)
        {
            if (Runner == null || !Runner.TryFindBehaviour(victimId, out ChickenController victim) ||
                victim == _controller || !RpcClaim.SenderSpeaksFor(victim, info))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_SettleMarkedSteal({stolen:0.00}) from {info.Source} - {victimId} is not a victim it speaks for.");
                return;
            }

            // "Marked rival removed: no pay" (BL-217): the bounty is owed only while the mark is still on this victim when the answer arrives.
            bool markHolds = _loot != null && _loot.IsMarking(victim);
            var settled = _marked.Settle(victimId, requestId, stolen, reached, markHolds, Capacity, Cargo, Time.unscaledTime);
            if (settled.Outcome == MarkedOutcome.Unknown)
            {
                _log?.Warn(Source, $"{name}: rejected RPC_SettleMarkedSteal({stolen:0.00}) #{requestId} from {info.Source} - no such marked steal is open on {victim.name} " +
                    "(unsolicited, already settled or expired).");
                return;
            }

            WarnOverflow("a marked steal", settled.TakeOverflow);
            if (settled.Outcome == MarkedOutcome.Blocked)
            {
                _loot?.OnMarkedStealRefused(victim);
                return;
            }

            // The take first, then the bounty: both already held to the free room by the book. This is the only place the loot bounty becomes food.
            float gained = settled.Take + settled.Bounty;
            if (gained > 0f) Cargo += gained;
            if (settled.Take > 0f) _stealCreditFrame = Time.frameCount;
            AnnounceStolen(victim, settled.Take);   // the take only: the loot bounty is income, never a steal
            if (_loot == null) _log?.Error(Source, $"{name}: a marked steal was paid but there is no ThiefLoot to consume the mark.");
            _loot?.OnMarkedStealPaid(victim, settled.Take, settled.Bounty, settled.BountyLost);
        }

        /// <summary>
        /// The base's answer to deposit flush <paramref name="requestId"/> (<see cref="FlushBaseDeposit"/>):
        /// <paramref name="banked"/> when it was added to the base's total, otherwise the base refused it and the
        /// food comes back.
        /// </summary>
        /// <remarks>
        /// The cargo was debited when the flush was built, so a refusal used to destroy the food (the host seeing the
        /// chicken a step outside the radius was enough). A bounce returns it to the cargo, as far as it fits (the cargo
        /// has been debited and nothing else may have filled it, so in practice all of it). The deposit stat is counted here, on "banked" only, and so is the deposit moment
        /// (<see cref="DepositEventId"/>, which presentation turns into the deposit sound).
        /// Honoured only from the base's own authority; with that verified, an answer whose flush is no longer on
        /// record is still honoured, up to one flush.
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SettleDeposit(float amount, bool banked, NetworkBehaviourId baseId, ushort requestId, RpcInfo info = default)
        {
            if (Runner == null || !Runner.TryFindBehaviour(baseId, out PlayerBase playerBase) || !RpcClaim.SenderSpeaksFor(playerBase, info))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_SettleDeposit({amount:0.00}, banked={banked}) from {info.Source} - {baseId} is not a base it speaks for.");
                return;
            }

            float now = Time.unscaledTime;
            float maxFlush = BaseDepositRules.MaxSingleDeposit(_matchConfig != null ? _matchConfig.DepositRatePerSecond : 6f);
            var settled = _requests.SettleDeposit(baseId, requestId, amount, banked, maxFlush, Capacity, Cargo, now);
            if (settled.Outcome == SettleOutcome.Late && settled.Banked + settled.Credited > 0f)
                WarnLateSettle(nameof(RPC_SettleDeposit), info, playerBase.name, requestId, settled.Banked + settled.Credited);

            if (banked)
            {
                if (settled.Banked <= 0f) return;
                if (TryGetComponent(out ChickenMatchStats stats)) stats.RecordDeposit(settled.Banked);
                else _log?.Warn(Source, $"{name}: no ChickenMatchStats - {settled.Banked:0.00} banked food not counted in MATCH SUMMARY.");

                // Progression counts what the base really banked, at the same confirmation point as the deposit stat above:
                // not the flush FlushBaseDeposit sent, which the base may still bounce. This runs on this chicken's own
                // state authority (RPC_SettleDeposit targets it), so the actor is this chicken. Forward ticks only,
                // for the same reason as AnnounceStolen.
                if (Runner.IsForward)
                    _matchEvents?.ResourceBanked(MatchActorId.Of(Object), settled.Banked);

                // The whole load is in the base: nothing left to carry, nothing still unanswered.
                if (Cargo <= 0f && _pendingBaseFood <= 0f && _requests.DepositsInFlight(now) <= 0f)
                {
                    DepositEventId++;   // wraps at 255 by design: a one-shot signal, the sound is the listeners' (A04)
                    _log?.Debug(Source, $"Deposit complete at {playerBase.name}.");
                }
                return;
            }

            if (settled.Credited <= 0f && settled.Overflow <= 0f) return;
            if (settled.ToCargo > 0f)
            {
                Cargo += settled.ToCargo;
                SilenceReturnAfterEnd();
            }
            WarnOverflow("a bounced deposit", settled.Overflow);
            _log?.Info(Source, $"Deposit of {settled.Credited + settled.Overflow:0.00} bounced by {playerBase.name}: back in the hold " +
                               $"(cargo +{settled.ToCargo:0.00}) → Cargo={Cargo:0.0}.");
        }

        /// <summary>Magnitude check, with the reason so the caller can log it.</summary>
        private bool IsPlausibleAmount(float amount, out string rejection)
        {
            if (!(amount > 0f) || float.IsInfinity(amount)) // positive form: NaN is refused too (BL-312)
            {
                rejection = "the amount is not a positive finite number.";
                return false;
            }

            // Without a resolved bound there is no honest maximum to derive, so the magnitude
            // check is skipped rather than guessed at. Spawned() has already logged that as an
            // Error, and the thief checks below still stand on their own.
            if (!_stealBoundsResolved)
            {
                rejection = null;
                return true;
            }

            if (!StealRules.IsPlausibleAmount(amount, _maxSingleSteal))
            {
                rejection = $"it exceeds the largest steal any ability in the pool can land ({_maxSingleSteal:0.00}).";
                return false;
            }

            rejection = null;
            return true;
        }

        /// <summary>
        /// Turns <paramref name="thiefId"/> into the chicken the RPC's sender is entitled to
        /// steal with, and checks it was close enough to do so.
        /// </summary>
        /// <remarks>
        /// <b>Attribution is the one sender rule, <see cref="RpcClaim"/>.</b> On a local invoke, a thief this
        /// peer already simulates (solo, the master's bots robbing the master's own chicken or each other); off
        /// the wire, the sender must be the thief's state authority, which for a bot is the master. A remote
        /// peer cannot forge <c>IsInvokeLocal</c>.
        /// <para>
        /// Until A19 the wire branch compared the sender with the thief's <i>input</i> authority, which a bot
        /// does not have (<c>PlayerRef.None</c>): every steal by a bot from a remote human's chicken was refused
        /// here, while the same bot's stun on that chicken (state-authority rule, <c>ControlClaimRules</c>)
        /// landed. <c>Object.StateAuthority</c> reads <c>[Player:None]</c> in <c>GameMode.Single</c>, but there
        /// every invoke is local and the local branch never reads it.
        /// </para>
        /// </remarks>
        private bool TryResolveThief(NetworkBehaviourId thiefId, in RpcInfo info,
            out ChickenController thief, out string rejection)
        {
            thief = null;

            if (Runner == null || !Runner.TryFindBehaviour(thiefId, out ChickenController resolved) ||
                resolved == null || resolved.Object == null || !resolved.Object.IsValid)
            {
                rejection = $"no live chicken resolves from thief id {thiefId}.";
                return false;
            }

            if (resolved == _controller)
            {
                rejection = "the named thief is this chicken — a steal from yourself is not a steal.";
                return false;
            }

            // Matches PlayerBase's exclusion: a Doppelganger decoy carries no cargo and cannot
            // bank, so it has no business moving food around either.
            if (resolved.IsDecoy)
            {
                rejection = $"{resolved.name} is a Doppelganger decoy, which steals nothing.";
                return false;
            }

            if (!RpcClaim.SenderSpeaksFor(resolved, info))
            {
                rejection = $"{resolved.name} is not a chicken {info.Source} is entitled to act for.";
                return false;
            }

            if (_stealBoundsResolved)
            {
                // A local invocation has no wire time; a remote one gets the floored and capped latency (the raw
                // RTT reads 0 for a remote player in Shared Mode, which left an honest steal at the edge of reach no margin).
                float latency = ChickenCombat.SenderLatency(Runner, info);
                float margin = StealRules.RangeMargin(DriftSpeed(resolved) + DriftSpeed(_controller), latency);

                if (!StealRules.IsWithinStealRange(
                        resolved.transform.position, transform.position, _maxStealReach, margin))
                {
                    float distance = Mathf.Sqrt(Planar.SqrDistance(resolved.transform.position, transform.position));
                    rejection = $"{resolved.name} is {distance:0.0} m away, past the longest steal reach in " +
                                $"the pool ({_maxStealReach:0.00} m) plus {margin:0.00} m of drift.";
                    return false;
                }
            }

            thief = resolved;
            rejection = null;
            return true;
        }

        /// <summary>
        /// How fast <paramref name="chicken"/> can be separating from the other end of a steal:
        /// its own top walking speed plus any knockback impulse still in flight. Knockback is
        /// not a rounding error here — Snatch shoves at 8.1 u/s against move speeds around 12 —
        /// and a chicken shoved by an earlier hit that then gets robbed must not be rejected for
        /// having travelled while the message was in the air. Also used by
        /// <c>ChickenCombat</c>'s execute range check (CW-230).
        /// </summary>
        internal static float DriftSpeed(ChickenController chicken)
        {
            if (chicken == null) return 0f;
            float walk = chicken.Stats != null ? chicken.Stats.MoveSpeed : 0f;
            return walk + chicken.ExternalDisplacement.magnitude;
        }

        /// <summary>
        /// Assassin-side half of an execute, called by <c>AssassinExecute.Press</c> on this
        /// (the assassin's) state authority just before it sends
        /// <see cref="RPC_TransferAllToExecutor"/>: records that a loot report from
        /// <paramref name="victim"/> is expected, and the most it may be worth.
        /// </summary>
        /// <remarks>
        /// Recorded BEFORE the transfer RPC because on a shared authority (solo, bots) the
        /// transfer and the report back both invoke locally and synchronously inside that call.
        /// The cap uses only what this peer legitimately sees — see
        /// <see cref="StealRules.ExecuteLootCap"/>.
        /// </remarks>
        public void ExpectExecuteLoot(ChickenController victim)
        {
            if (!HasStateAuthority || victim == null || victim.Cargo == null)
            {
                // Press is authority-gated and validates the victim first, so this is a wiring bug.
                _log?.Error(Source, $"{name}: ExpectExecuteLoot ignored (authority={HasStateAuthority}, " +
                    $"victim={(victim != null ? victim.name : "null")}) - the execute's loot will be refused.");
                return;
            }

            if (!StealRules.RecordExecuteExpectation(_pendingExecutes, victim.Id,
                    victim.Cargo.Capacity, victim.Cargo.Cargo, Time.unscaledTime, out _))
            {
                // Capacity 0 means the victim's Stats did not resolve on this peer - a wiring or
                // spawn-order fault, not a game state. Any loot it reports will be refused; the
                // flat execute bounty is paid by PayExecuteBounty on the kill report regardless.
                _log?.Warn(Source, $"{name}: execute on {victim.name} expects no loot - its carry " +
                    "capacity reads 0 here (Stats unresolved?) and no cargo is visible, so any loot report will be refused.");
            }
        }

        /// <summary>
        /// The flat execute bounty, into the ordinary cargo as far as the free room goes (what does not fit is not gained). Called by
        /// <c>AssassinExecute.PayExecuteBounty</c> on this chicken's own state authority after the victim's authority reported the kill, so the
        /// victim's cargo (<see cref="RPC_CreditExecuteLoot"/>, sent first) has normally taken its room already. Returns what was gained.
        /// </summary>
        public float CreditExecuteBounty(float bounty)
        {
            if (!HasStateAuthority)
            {
                // PayExecuteBounty runs on the killer's own state authority, so reaching here is a wiring bug; the bounty is lost.
                _log?.Error(Source, $"{name}: CreditExecuteBounty({bounty:0.#}) called without state authority - the execute bounty is not paid.");
                return 0f;
            }
            float gained = FoodTransferRules.Fit(bounty, FreeSpace);
            if (gained > 0f) Cargo += gained;
            return gained;
        }

        /// <summary>An executed chicken stands up at its base with no cargo (the execute took the load). State authority only;
        /// there is nothing else to clear.</summary>
        public void ClearForRespawn()
        {
            if (!HasStateAuthority) return;
            Cargo = 0f;
        }

        /// <summary>
        /// Assassin execute cargo transfer, victim side: drains ALL of this chicken's cargo and
        /// reports the amount actually drained back to the assassin's authority, which credits
        /// its own cargo, as far as it fits (<see cref="RPC_CreditExecuteLoot"/>).
        /// </summary>
        /// <remarks>
        /// <c>RpcSources.All</c>, so the call is a claim: it is honoured only when the caller is
        /// the assassin's state authority (local invoke on the assassin's authority, or the wire
        /// sender is that authority) AND that assassin's <see cref="AssassinExecute"/> currently
        /// has this chicken as <c>MarkedTarget</c>. A Kill cannot qualify until <c>MarkKillAbilitySO.ArmSeconds</c>
        /// after the mark, which is above the latency cap, so replication lag cannot make a genuine call fail the check.
        /// <para>
        /// <b>Nothing is written to the assassin's cargo from here.</b> This runs on the
        /// VICTIM's authority, where the assassin's cargo is a proxy; a <c>[Networked]</c> write
        /// through a proxy never replicates, so the credit used to vanish in Shared-mode PvP
        /// while appearing to work solo. The amount reported is the one zeroed HERE, at the
        /// moment of the drain, so food the victim banked while stunned in its own base before
        /// this landed is never paid to the assassin as well (CW-050).
        /// </para>
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_TransferAllToExecutor(NetworkBehaviourId assassinId, RpcInfo info = default)
        {
            if (!TryResolveExecutor(assassinId, info, out var assassinCargo, out bool walled, out string rejection))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_TransferAllToExecutor from {info.Source} - {rejection}");
                return;
            }

            // Same answer as the removal half, in the same tick: the target reached home inside one round trip.
            // Nothing was credited yet, so refusing creates no food; the pending record simply expires.
            if (walled)
            {
                _log?.Debug(Source, $"{name}: execute transfer landed across a base wall; no effect.");
                return;
            }

            // Steal-proof victim: the transfer is refused here. The assassin credits nothing until
            // the report below, so refusing creates no food; its pending record simply expires.
            // The thief-side gate in AssassinExecute normally stops the call first; this catches
            // the sub-round-trip race.
            if (_controller.IsStealProof)
            {
                _log?.Info(Source, $"{name}: execute transfer refused - steal-proof (a shell went up inside one round trip).");
                return;
            }

            float drained = Cargo;
            Cargo = 0f;
            if (drained <= 0f)
            {
                // Legitimate: the victim banked or lost the load before the execute landed.
                _log?.Info(Source, $"Execute: {name} carried nothing to drain for {assassinCargo.name}.");
                return;
            }

            assassinCargo.RPC_CreditExecuteLoot(drained, _controller.Id);
            _log?.Info(Source, $"Execute: drained {drained:0.0} cargo, reported to {assassinCargo.name}.");
        }

        /// <summary>
        /// Assassin side of an execute's loot: the victim's authority reports how much cargo
        /// it actually drained, and this (the assassin's) authority banks it into its own
        /// ordinary <see cref="Cargo"/>, held to its free room (what does not fit is not gained, and is not left on the victim).
        /// </summary>
        /// <remarks>
        /// <c>RpcSources.All</c>, so every report is a claim. Same receiver-validated shape as
        /// <see cref="RPC_SettleSteal"/>: the sender must be entitled to speak for the
        /// named victim (local invoke: victim simulated here; off the wire: the victim's state
        /// authority), and the report must match an execute this chicken recorded in
        /// <see cref="ExpectExecuteLoot"/>, consumed once, inside the ledger window, and never
        /// worth more than the cap recorded there.
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_CreditExecuteLoot(float amount, NetworkBehaviourId victimId, RpcInfo info = default)
        {
            if (!StealRules.IsPlausibleLootReport(amount))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_CreditExecuteLoot({amount:0.00}) from {info.Source} - the amount is not a positive finite number.");
                return;
            }

            if (Runner == null || !Runner.TryFindBehaviour(victimId, out ChickenController victim) ||
                victim == null || victim.Object == null || !victim.Object.IsValid)
            {
                _log?.Warn(Source, $"{name}: rejected RPC_CreditExecuteLoot({amount:0.00}) - no live chicken resolves from victim id {victimId}.");
                return;
            }

            bool attributable = victim != _controller && RpcClaim.SenderSpeaksFor(victim, info);
            if (!attributable)
            {
                _log?.Warn(Source, $"{name}: rejected RPC_CreditExecuteLoot({amount:0.00}) from {info.Source} - {victim.name} is not a victim it speaks for.");
                return;
            }

            if (!StealRules.TryResolveExecuteLoot(_pendingExecutes, victimId, amount, Time.unscaledTime, out float allowed))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_CreditExecuteLoot({amount:0.00}) from {info.Source} - no pending execute on {victim.name} (unsolicited, expired or already paid).");
                return;
            }

            // Held to the free room on THIS authority (capacity less cargo less open requests): the victim already drained all it
            // had, so what does not fit is simply not gained. Nothing was credited before this report: no double credit.
            float gained = FoodTransferRules.Fit(allowed, FreeSpace);
            if (gained > 0f) Cargo += gained;
            AnnounceStolen(victim, gained);   // the execute counts as a steal of the victim's cargo, never of the bounty
            _executeLootDrained = allowed;
            _executeLootGained = gained;
            _executeLootVictim = victimId;
            if (allowed + 1e-4f < amount)
            {
                _log?.Warn(Source, $"{name}: execute loot from {victim.name} clamped {amount:0.00} -> {allowed:0.00} (above the victim's carry cap).");
            }
            _log?.Info(Source, $"Execute loot: +{gained:0.0} of {allowed:0.0} from {victim.name} into the cargo ({allowed - gained:0.0} did not fit) → Cargo={Cargo:0.0}/{Capacity:0.0}.");
        }

        /// <summary>
        /// Resolves <paramref name="assassinId"/> to the assassin's cargo if the caller may act
        /// for it and it has marked this chicken. Attribution split as in
        /// <see cref="RPC_SettleSteal"/>: local invoke needs state authority here, a wire
        /// message must come from the assassin's state authority.
        /// </summary>
        private bool TryResolveExecutor(NetworkBehaviourId assassinId, in RpcInfo info,
            out ChickenCargo assassinCargo, out bool walled, out string rejection)
        {
            assassinCargo = null;
            walled = false;

            if (Runner == null || !Runner.TryFindBehaviour(assassinId, out AssassinExecute execute) ||
                execute == null || execute.Object == null || !execute.Object.IsValid)
            {
                rejection = $"no live assassin resolves from id {assassinId}.";
                return false;
            }

            bool attributable = RpcClaim.SenderSpeaksFor(execute, info);
            if (!attributable)
            {
                rejection = $"{execute.name} is not a chicken {info.Source} is entitled to act for.";
                return false;
            }

            // An execute needs this chicken marked by that assassin, for the arm, AND stunned when the Kill
            // lands. AssassinExecute.Press sends this RPC and resets its mark in the same tick, so the
            // replicated MarkedTarget can already read None when the RPC lands: the mark counts when current
            // or recorded recently by this victim's own authority. The stun counts only when current or
            // recorded within one capped latency (the RPC's flight). Same rules, same order, as
            // ChickenCombat.RPC_ExecuteRemoval: HasMarkEvidence, HasArmEvidence, HasStunAtKill (CW-230).
            var combat = _controller != null ? _controller.Combat : null;
            bool markSeen = false, stunSeen = false;
            float sinceMark = 0f, markAge = 0f, sinceStun = 0f, latency = 0f;
            if (combat != null)
            {
                markSeen = combat.TrySecondsSinceMarkedBy(execute, out sinceMark, out markAge);
                stunSeen = combat.TrySecondsSinceStunned(out sinceStun);
                latency = combat.SenderLatency(info);
            }
            if (_controller == null ||
                !ExecuteRules.HasMarkEvidence(execute.MarkedTarget == _controller.Id, markSeen, sinceMark, latency))
            {
                rejection = $"{name} has not seen a recent mark from {execute.name}.";
                return false;
            }
            // The arm, timed on this chicken's own clock: the same rule as ChickenCombat's NotArmed verdict.
            if (!ExecuteRules.HasArmEvidence(markSeen, markAge, execute.ArmSeconds))
            {
                rejection = $"{name} has seen {execute.name}'s mark for {markAge:0.00} s, under its {execute.ArmSeconds:0.0} s arm.";
                return false;
            }
            // The stun, from this chicken's own records only: the same rule as ChickenCombat's NotStunned verdict.
            if (!ExecuteRules.HasStunAtKill(_controller.IsStunned, stunSeen, sinceStun, latency))
            {
                rejection = $"{name} was not stunned when {execute.name}'s Kill landed " +
                            (stunSeen ? $"(stun ended {sinceStun:0.00} s ago, allowance {ExecuteRules.CapLatency(latency):0.00} s)." : "(never stunned).");
                return false;
            }

            // The other half of ChickenCombat's verdict: same range bound, same wall, same order.
            float dx = execute.transform.position.x - transform.position.x, dz = execute.transform.position.z - transform.position.z;
            var assassinController = execute.GetComponent<ChickenController>();
            float margin = combat != null ? combat.ExecuteRangeMargin(assassinController, latency) : 0f;
            if (!(dx * dx + dz * dz <= Mathf.Pow(ExecuteRules.MaxExecuteDistance(margin, execute.KillRange), 2f)))
            {
                rejection = $"{execute.name} is too far away to have executed this chicken.";
                return false;
            }
            walled = PlayerBase.WallBetween(execute.transform.position, transform.position);

            assassinCargo = execute.GetComponent<ChickenCargo>();
            if (assassinCargo == null || assassinCargo == this)
            {
                rejection = $"{execute.name} has no usable ChickenCargo.";
                return false;
            }

            rejection = null;
            return true;
        }

        /// <summary>
        /// Reset cargo state for a new round. Called by <c>GameManager.ResetWorldForNewRound</c>
        /// from the master client; routes to each chicken's StateAuthority.
        /// </summary>
        /// <remarks>
        /// Sender-restricted like <c>ChickenController.RPC_ResetControlStates</c> (A19): it zeroes the hold,
        /// so any peer could otherwise empty a rival. Its two callers are the match authority's round
        /// reset and the Ability Lab's dummy reset, which is a local invoke (solo).
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ResetForNewMatch(RpcInfo info = default)
        {
            if (!ChickenController.IsFromMatchAuthority(info, out string rejection))
            {
                if (ResetRejectionLimiter.Allow(info.Source, out string held))
                    _log?.Warn(Source, $"{name}: rejected RPC_ResetForNewMatch from {info.Source} — {rejection}" +
                        held);
                return;
            }

            // Drop any pending drains/deposits because a new round starts
            _pendingBaseFood = 0f;
            _activeBaseTarget = null;
            _baseDepositTicks = 0;
            _requests.Clear();
            _pendingExecutes.Clear();
            _marked?.Clear();

            Cargo = 0f;
            _log?.Debug(Source, "Reset for new match: Cargo=0.");
        }
    }
}
