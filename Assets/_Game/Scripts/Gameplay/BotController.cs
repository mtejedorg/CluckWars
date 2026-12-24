using CluckWars.Abilities;
using CluckWars.Injection;
using CluckWars.Logging;
using Fusion;
using UnityEngine;
using UnityEngine.AI;
using Zenject;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// Ability-driven bot AI for solo mode. Runs only on the master client
    /// (StateAuthority). The FSM keeps the proven farm loop as its backbone and layers
    /// per-class strategy, aimed casting and clock awareness on top.
    /// </summary>
    /// <remarks>
    /// <b>Decision priority (evaluated each throttled think tick):</b>
    /// <list type="number">
    ///   <item><b>Bank or lose it</b> — holding cargo with only just enough time to walk home.</item>
    ///   <item><b>Retreat</b> — loaded + rival nearby → run home, casting the strategy's retreat plan.</item>
    ///   <item><b>Deposit</b> — cargo ≥ the phase-adjusted return threshold → bank it.</item>
    ///   <item><b>Hunt / Stalk</b> — the highest-<i>value</i> rival in reach, not the nearest one.</item>
    ///   <item><b>Guard</b> — a Bunker whose own base is being approached goes home and holds it.</item>
    ///   <item><b>Collect</b> — the cheapest pile by round-trip cost; contest it if a rival is on it.</item>
    ///   <item><b>Idle</b> — nothing to do.</item>
    /// </list>
    ///
    /// <b>Per-class behaviour lives in <see cref="BotTactics"/>, not here.</b> This class
    /// never switches on <see cref="ChickenClass"/>; it reads one <see cref="BotProfile"/>
    /// at spawn and asks <see cref="BotTactics"/> for every judgement call. That split is
    /// what makes bot decisions EditMode-testable — see <c>BotTacticsTests</c>.
    ///
    /// <b>Three things changed on 2026-08-23 that are worth knowing before editing:</b>
    /// <list type="bullet">
    ///   <item><b>Bots aim.</b> A cast that is in reach but off-axis no longer fires into
    ///   empty space; the bot spends the tick turning (<see cref="ChickenController.BotFace"/>)
    ///   and fires on the next one. Before this every Cone and Capsule ability in the game
    ///   was a coin flip on whatever heading the navmesh left behind.</item>
    ///   <item><b>Reach is per-ability.</b> The old flat <c>_abilityRange = 4</c> was wrong
    ///   for most of the roster in both directions.</item>
    ///   <item><b>Casts are planned, not first-match.</b> A plan is a role preference list;
    ///   inside one role the cheaper cooldown wins, so a Warrior stops opening every
    ///   skirmish with its 12-second ability.</item>
    /// </list>
    ///
    /// Expensive lookups stay inside <c>Think()</c>, which runs at the profile's
    /// throttled cadence, and per-tick cost is <c>Navigate()</c> steering. The exception is the Jump rule
    /// (<c>TryJumpSteer</c>): while the kit's Jump is ready it asks the NavMesh from <c>Navigate()</c>, when
    /// <see cref="BotJumpRules.ReplanSeconds"/> have passed, the target has moved over a metre or the take-off point is reached.
    /// </remarks>
    [RequireComponent(typeof(ChickenController))]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class BotController : NetworkBehaviour
    {
        private const string Source = "Bot";

        /// <summary>"Warrior@c2"-style prefix so four bots' lines can be told apart in one merged log.</summary>
        private string Who => _controller != null
            ? BotTactics.LogIdentity(_controller.Class, _controller.HomeCornerIndex)
            : "?@c?";

        /// <summary>
        /// Shortest remaining leg that justifies spending a mobility cooldown to travel it.
        /// Roughly one Speed Burst's worth of gain on the shipped arena; below it the burst
        /// expires before it has saved anything.
        /// </summary>
        public const float MinSprintWorthDistance = 6f;

        // Values P0 (ScriptedPolicy) reads from here rather than restating them (BL-319).
        internal const float DefaultStateExitRadiusFactor = 1.35f;
        internal const float DefaultStalkStandoffFraction = 0.80f;
        internal const float MinStalkDistance = 0.01f;       // closer than this to the prey there is no direction to stand off in
        internal const float MinEstimateSpeed = 0.1f;        // floor of the speed in a walk-time estimate
        internal const float MinDepositRate = 0.5f;          // floor of the deposit rate in a bank-time estimate

        private enum BotState { Idle, CollectFood, ReturnToBase, Flee, Hunt, Stalk, Guard, Search }

        // ---- Serialized tunables (geometry only — behaviour comes from BotProfile) ----

        [Tooltip("Distance at which the bot considers itself 'arrived' at a target. Not used for piles — see _pileStandoff.")]
        [Min(0.1f)]
        [SerializeField] private float _arrivalRadius = 1.5f;

        /// <summary>The distance at which the bot counts as arrived (read by the balance simulator's sight rule).</summary>
        public float ArrivalRadius => _arrivalRadius;

        [Tooltip("How far past a pile's surface the bot aims when collecting. Piles are solid, so aiming at the centre grinds the bot into the blocker forever; aiming a little OUTSIDE the surface gives it a reachable point on walkable ground. Must stay above the NavMesh agent radius (0.5) so the point isn't inside the pile's carve, and inside FoodPile._collectReach so standing there actually collects.")]
        [Min(0.1f)]
        [SerializeField] private float _pileStandoff = 0.7f;

        [Tooltip("Hysteresis: radii grow by this factor while the matching state is active, so a rival hovering on the boundary can't flip the FSM every think tick (BOT-8).")]
        [Min(1f)]
        [SerializeField] private float _stateExitRadiusFactor = DefaultStateExitRadiusFactor;

        [Tooltip("How far a stalking Predator keeps from its mark while waiting for a steal to come off cooldown, as a fraction of that ability's reach. Below 1 so it stays inside the pounce window; well above 0 so it isn't just standing on them being obvious.")]
        [Range(0.3f, 1.2f)]
        [SerializeField] private float _stalkStandoffFraction = DefaultStalkStandoffFraction;

        // ---- Component references -------------------------------------------

        private ChickenController _controller;
        private ChickenCombat     _combat;
        private ChickenCargo      _cargo;
        private AbilityController _abilities;
        private AssassinExecute   _execute;
        private ThiefLoot         _loot;
        private ILogService       _log;

        // ---- Strategy -------------------------------------------------------

        private BotProfile _profile;

        // ---- FSM state ------------------------------------------------------

        private BotState   _state       = BotState.Idle;
        private BotState   _prevState   = BotState.Idle;
        private Vector3    _moveTarget;
        private PlayerBase _homeBase;
        private float      _nextThinkTime;

        /// <summary>
        /// Where the bot must be pointing before its chosen cast will land, or null when
        /// nothing is waiting on facing. Set by <see cref="TryCast"/> when an ability is
        /// ready and in reach but off-axis; consumed by <see cref="Navigate"/>, which
        /// spends the tick turning instead of translating. Cleared at the top of every
        /// <see cref="Think"/> so a stale intent can never freeze the bot in place.
        /// </summary>
        private Vector3? _faceIntent;

        /// <summary>
        /// The pile the bot is currently walking to, or null. Arrival at a pile is
        /// "am I in its collect range", not "am I within <see cref="_arrivalRadius"/> of a
        /// point" — a fixed radius against a standoff point would let the bot stop up to
        /// <c>_arrivalRadius</c> short of a big island and stand there collecting nothing.
        /// </summary>
        private FoodPile _pileGoal;

        // ---- NavMesh path following (walls + solid piles are obstacles) ------
        private readonly NavJumpTerrain _jumpTerrain = new NavJumpTerrain();
        private JumpPlan _jumpPlan;
        private Vector2  _jumpTakeoff;
        private Vector3  _jumpPlanTarget;
        private float    _jumpPlanAt;
        private bool     _approachingTakeoff;
        private bool     _jumpWasActive;
        // A dash TryJumpSteer cast: it is steered along the stored line to the planned landing until the Jump ends.
        private bool     _ruleDash;
        private Vector2  _dashDirection;
        private Vector2  _dashLanding;
        private NavMeshPath _navPath;
        private Vector3     _lastPathTarget = new Vector3(float.MinValue, 0f, float.MinValue);
        private int         _navCorner = -1;

        // The rival base walls, inflated by BaseKeepOutRules.BotClearance: refreshed every tick in Navigate.
        private static readonly KeepOutCircle[] _keepOut = new KeepOutCircle[8];
        private int _keepOutCount;

        // ---- Perception (cached per think tick) -----------------------------

        /// <summary>Nearest living rival, whatever they are carrying. Drives the danger check.</summary>
        private ChickenController _nearestRival;
        private float             _nearestRivalDist;

        /// <summary>Highest-<see cref="BotTactics.TargetPriority"/> rival, or null. Drives Hunt.</summary>
        private ChickenController _preyTarget;
        private float             _preyDist;
        private float             _preyCargo;

        private MatchPhase _phase   = MatchPhase.Opening;
        private bool       _leading;

        /// <summary>Steal is kept for the Thief's marked rival this think (<see cref="BotLootRules.HoldSteal"/>): <see cref="TryCast"/> skips it.</summary>
        private bool _holdSteal;

        /// <summary>What this bot believes of each rival's position (<see cref="BotSightRules"/>): live while the rival is
        /// visible, the last position seen while it is hidden. Every decision reads rival positions through
        /// <see cref="Sight"/>, never off the rival's transform (<c>BotSightTests</c> guards it).</summary>
        private readonly System.Collections.Generic.Dictionary<ChickenController, RivalSighting> _sightings = new();

        // ---- Injection ------------------------------------------------------

        // The shipped Slow: the strength assumed on a snared bird this peer does not simulate (BotLootRules.EstimatedSlowFactor).
        // The Slow Area aura ships the same factor; the other zone slows are retired.
        private AbilityBaseSO _shippedSlow;

        [Inject]
        public void Construct(ILogService log, AbilityRegistrySO abilities)
        {
            _log = log;
            if (abilities != null && abilities.All != null)
                foreach (var a in abilities.All)
                    if (a != null && !a.Retired && a.Job == AbilityJob.Slow) { _shippedSlow = a; break; }
            if (_shippedSlow == null)
                _log?.Error(Source, "no Slow ability in the AbilityRegistry: a snared loot mark is judged at full speed unless this peer simulates it.");
        }

        // ---- Fusion lifecycle -----------------------------------------------

        public override void Spawned()
        {
            SelfInject.Ensure(this, _log != null);

            _controller = GetComponent<ChickenController>();
            _combat     = GetComponent<ChickenCombat>();
            _cargo      = GetComponent<ChickenCargo>();
            _abilities  = GetComponent<AbilityController>();
            _execute    = GetComponent<AssassinExecute>();
            _loot       = GetComponent<ThiefLoot>();

            _profile = BotTactics.ProfileFor(_controller != null ? _controller.Class : ChickenClass.Warrior);

            // Stagger the first think so four bots spawned on the same tick do not all run
            // their (allocating, O(chickens x bases)) perception pass on the same frame for
            // the rest of the match. Keyed off the corner index rather than Random so a
            // replayed match staggers identically.
            int corner = _controller != null ? Mathf.Max(0, _controller.HomeCornerIndex) : 0;
            _nextThinkTime = (float)Runner.SimulationTime + corner * (_profile.ThinkInterval * 0.25f);

            if (HasStateAuthority && _controller != null && _controller.IsBot)
                _log?.Debug(Source, $"{_controller.Class} → {_profile.Strategy}: " +
                    $"hunt={_profile.HuntRadius:0.0}, engage={_profile.EngageRadius:0.0}, " +
                    $"guard={_profile.GuardRadius:0.0}, return={_profile.ReturnThreshold:P0}, " +
                    $"roundTripBias={_profile.RoundTripBias:0.00}, leaderFocus={_profile.LeaderFocus:0.00}.");

            _log?.Debug(Source, $"Spawned. HasStateAuthority={HasStateAuthority}, " +
                $"IsBot={(_controller != null ? _controller.IsBot.ToString() : "n/a")}.");
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (_controller == null || !_controller.IsBot) return;

            var gm = GameManager.Instance;
            if (gm == null || !gm.IsMatchRunning) return;

            if (_combat != null && _combat.IsRemoved) return;

            TrackJumpEnd();   // before Think: a Jump it casts now is a new one

            if (Runner.SimulationTime >= _nextThinkTime)
            {
                _nextThinkTime = (float)Runner.SimulationTime + _profile.ThinkInterval;
                Think();
            }

            Navigate();
        }

        // ---- FSM -----------------------------------------------------------

        private void Think()
        {
            _prevState = _state;

            // Any decision below that isn't "go collect from that pile" invalidates the
            // pile arrival rule; the collect branch re-arms it. Same for the aim intent —
            // it describes one specific pending cast and must not outlive the decision
            // that produced it, or the bot stands turning toward a rival that left.
            _pileGoal   = null;
            _faceIntent = null;
            ReadWarriorFacts();   // before Perceive: WorthAHit and WorthAFight read them (ScriptedPolicy.Think does the same)

            // Resolve home BEFORE perceiving: Perceive's leading check reads _homeBase, and
            // on the very first think it would otherwise be null and report "not leading".
            var homePos = GetHomeBasePosition();

            Perceive();

            float cargo         = _cargo != null ? _cargo.Cargo : 0f;
            float cargoFraction = _cargo != null ? _cargo.Fraction : 0f;
            float distHome      = Planar.Distance(_controller.transform.position, homePos);
            float returnAt      = BotTactics.ReturnThreshold(_profile, _phase, _leading, _cargo != null ? _cargo.Capacity : 0f);

            // Free actions of the Warrior kits under test (design 2026-11-25, section 7): a hit for food (the Bully), a builder or a cash on a rival (the Enforcer).
            // Mirrors of ScriptedPolicy.HitForFood and EnforcerOverlay, in the same place of the think; each is silent for a kit without the facts.
            HitForFood();
            EnforcerOverlay();

            // Priority 0: BANK OR LOSE IT. Cargo in the beak scores nothing when the timer
            // expires, and on a 45 s match the window to walk home is small. This outranks
            // everything, including a fight the bot is winning. A Thief with the loot mark on banks by its own rule
            // (BotLootRules.BankNow: the clock, the win, or a beak too full for the next marked steal), which includes the clock test.
            bool lootThief = _loot != null && _loot.Facts.Active;
            if (lootThief ? LootBankNow(cargo, distHome)
                          : BotTactics.MustBankNow(cargo, distHome, EstimateMoveSpeed(),
                                                   MatchTimeRemaining(), EstimateDepositSeconds(cargo)))
            {
                EnterReturnToBase(homePos, lootThief ? "loot" : "clock");
                return;
            }

            // Overlay (never returns): a loaded bot with a stealer in reach pulls up a steal-proof
            // shell if it has one ready.
            TryStealGuard(cargo);

            // A Death Mark in progress owns the bot until it pays or fizzles: see BotTactics.NextMarkStep. An execute's loot is ordinary
            // cargo (no bag since 2026-11-24), so a Spoiler that just killed is a chicken above its return threshold and the deposit
            // rule below sends it home; a bot at or above that threshold banks before it marks again.
            if (TryFollowThroughMark(BotTactics.LoadedToBank(cargo, cargoFraction, returnAt,
                                                             _state == BotState.ReturnToBase))) return;

            // Latch ReturnToBase until all cargo is deposited (IP1). Fire the Bank plan
            // once actually on the base — a deposit accelerator is worthless anywhere else,
            // which is exactly why Quick Drop is BotRole.Bank and not Forage.
            if (_state == BotState.ReturnToBase && cargo > 0f)
            {
                _moveTarget = homePos;
                if (distHome <= HomeDepositRadius())
                    TryCast(BotSituation.Banking, null);
                else if (!TryStealInPassing(cargo))
                    TryGuardOverlay();
                return;
            }

            // Hysteresis (BOT-8): while already fleeing/hunting, the trigger radius grows so
            // a rival hovering on the boundary can't flip the state every think tick.
            float dangerR = _state == BotState.Flee ? _profile.DangerRadius * _stateExitRadiusFactor
                                                    : _profile.DangerRadius;

            // Priority 1: RETREAT — loaded, and something is close enough to take it.
            if (BotLootRules.Retreat(cargoFraction >= _profile.ProtectCargoThreshold && _nearestRival != null && _nearestRivalDist <= dangerR,
                                     lootThief && TryGetPursuedMark(out _, out _)))
            {
                _state      = BotState.Flee;
                _moveTarget = homePos;
                TryCast(BotSituation.Retreating, _nearestRival);

                if (_state != _prevState)
                    _log?.Debug(Source, $"{Who} → Flee (cargo={cargoFraction:P0}, rival dist={_nearestRivalDist:0.0}).");
                return;
            }

            // Priority 2: DEPOSIT — enough banked-in-beak to be worth the walk. The
            // threshold moves with the clock and the scoreboard: a leader in the endgame
            // banks early and stops being a target, a trailing bot holds a bigger load.
            // (A loot Thief decided at priority 0.)
            if (!lootThief && cargoFraction >= returnAt)
            {
                EnterReturnToBase(homePos, $"cargo={cargoFraction:P0}");
                return;
            }

            // Priority 2b: THE LOOT MARK — walk to the marked rival at any distance and keep Steal for it (BotLootRules).
            if (lootThief && TryChaseMarked())
                return;
            if (lootThief) TrySpendStealToMoveMark();   // no return: the ordinary rules still choose where to walk

            // Priority 3: HUNT / STALK — the most VALUABLE rival in reach, which is very
            // often not the nearest one. Empty-handed rivals are only worth attacking
            // inside the tighter engage radius, and only for strategies that skirmish.
            if (_preyTarget != null && TryEngage())
                return;

            // Priority 4: GUARD — a Bunker whose own base is being approached goes home and
            // holds it. This is the only state that treats territory as worth defending;
            // for every other strategy the base is just a drop-off.
            if (_profile.Strategy == BotStrategy.Bunker && _profile.GuardRadius > 0f &&
                _nearestRival != null &&
                Planar.Distance(Sight(_nearestRival).Position, homePos) <= _profile.GuardRadius)
            {
                _state      = BotState.Guard;
                _moveTarget = homePos;
                TryCast(BotSituation.Guarding, _nearestRival);

                if (_state != _prevState)
                    _log?.Debug(Source, $"{Who} → Guard (rival closing on own base).");
                return;
            }

            // Priority 5: SEARCH — Predator-only. Cannot forage at all (PreEquippedLoadout.ClassMayForage
            // is false for it, so it never gets a Peck; GDD 2 / class-essence-and-signatures.md 2: "the only class that cannot forage
            // ... it eats what others carried"), so having no prey in HuntRadius must NOT
            // fall through to the forager's pile-collection priority below. Maestro,
            // 2026-08-24: "between kills, the assassin will search for new targets and chase
            // other chickens to steal cargo from" — walk toward whatever rival is nearest
            // (tracked unconditionally every tick, no radius cap, see the perception loop)
            // until it enters HuntRadius, at which point Priority 3 above takes over and
            // TargetPriority's leaderFocus-weighted scoring resumes doing the actual
            // target-choosing. This priority only ever has to close distance, never choose
            // between rivals, which is why it can use the cheap unscored _nearestRival
            // instead of re-running TargetPriority past preyRadius.
            if (_profile.Strategy == BotStrategy.Predator)
            {
                if (_nearestRival != null)
                {
                    _state      = BotState.Search;
                    _moveTarget = Sight(_nearestRival).Position;

                    if (_state != _prevState)
                        _log?.Debug(Source, $"{Who} → Search (nearest rival {_nearestRivalDist:0.0}m, " +
                            $"outside hunt band {_profile.HuntRadius:0.0}m).");
                    return;
                }

                // Nobody left alive to hunt (last-chicken-standing edge case). Nothing a
                // Predator can legally do — it must not wander to a pile it cannot use.
                _state = BotState.Idle;
                if (_state != _prevState)
                    _log?.Debug(Source, $"{Who} → Idle (Predator, no rival anywhere to search for).");
                return;
            }

            // Priority 6: COLLECT — the cheapest pile by round-trip cost. Ground pickups are
            // gone: nothing drops food on the floor any more, so a pile is the only target.
            var pile = SelectPile(homePos, out float pileDist);
            if (pile != null)
            {
                _state = BotState.CollectFood;
                // Steer to the pile's rim, not its centre: the centre of a stocked pile is
                // inside a solid blocker, and on a 7x4 island that is 3.5 m of wall the bot
                // would grind against forever without ever collecting.
                _pileGoal   = pile;
                _moveTarget = pile.SurfaceApproachPoint(_controller.transform.position, _pileStandoff);

                // A rival on the pile we want is a Contest — measured to the pile's SURFACE,
                // because a centre-distance threshold is never satisfied once the pile is
                // wider than the threshold itself.
                bool contested = _nearestRival != null &&
                                 pile.DistanceToSurface(Sight(_nearestRival).Position) < _arrivalRadius;

                if (contested)
                {
                    TryCast(BotSituation.Contesting, _nearestRival);
                }
                else if (!TryGuardOverlay() && pileDist >= MinSprintWorthDistance)
                {
                    // Only sprint when there is actually road left to cover. A Runner that
                    // fires Speed Burst two metres from the pile it is already standing next
                    // to spends the cooldown for nothing and has none left for the haul home.
                    TryCast(BotSituation.Transiting, null);
                }

                if (_state != _prevState)
                    _log?.Debug(Source, $"{Who} → CollectFood (pile '{pile.name}', surface dist={pileDist:0.0}).");
                return;
            }

            // Priority 7: IDLE.
            _state = BotState.Idle;
            if (_state != _prevState)
                _log?.Debug(Source, $"{Who} → Idle (no piles found).");
        }

        private void EnterReturnToBase(Vector3 homePos, string why)
        {
            _state      = BotState.ReturnToBase;
            _moveTarget = homePos;
            if (_state != _prevState)
                _log?.Debug(Source, $"{Who} → ReturnToBase ({why}).");
        }

        /// <summary>
        /// Commits to the chosen prey when it is worth attacking, returning true if the FSM
        /// settled into Hunt or Stalk this tick.
        /// </summary>
        /// <remarks>
        /// <b>Stalk is the Predator's answer to a problem every other bot still has:</b>
        /// what to do while standing next to a rival with the steal on cooldown. Walking
        /// onto them and waiting is how a bot gets Cluck Shocked for free. A stalking
        /// Assassin instead holds at a fraction of its steal's reach — inside the pounce
        /// window, outside most retaliation — until the ability comes back.
        /// </remarks>
        private bool TryEngage()
        {
            bool loaded  = _preyCargo >= _profile.HuntCargoThreshold;
            bool hunting = _state == BotState.Hunt || _state == BotState.Stalk;
            float exit   = hunting ? _stateExitRadiusFactor : 1f;

            bool inHuntBand   = loaded && _preyDist <= _profile.HuntRadius * exit;
            bool inEngageBand = !loaded && _profile.EngageRadius > 0f &&
                                _preyDist <= _profile.EngageRadius * exit;

            if (!inHuntBand && !inEngageBand) return false;

            // Cast first: the answer decides whether this is a Hunt (close and commit) or a
            // Stalk (hold the pounce distance while the tool recharges).
            bool fired    = TryCast(BotSituation.Engaging, _preyTarget);
            float standoff = _profile.Strategy == BotStrategy.Predator && !fired
                ? StalkStandoff()
                : 0f;

            _state = standoff > 0f ? BotState.Stalk : BotState.Hunt;

            var preyPos = Sight(_preyTarget).Position;
            if (standoff > 0f && _preyDist > MinStalkDistance)
            {
                var away = (_controller.transform.position - preyPos);
                away = Planar.Flat(away);
                _moveTarget = preyPos + away.normalized * standoff;
            }
            else
            {
                _moveTarget = preyPos;
            }

            if (_state != _prevState)
                _log?.Debug(Source, $"{Who} → {_state} prey dist={_preyDist:0.0}, cargo={_preyCargo:P0}.");
            return true;
        }

        /// <summary>Whether this bot may leave its work to chase a rival: the kit holds a Steal or a hit that pays (<see cref="BotEngageRules"/>).</summary>
        private bool MayEngage()
        {
            if (_abilities == null) return true;
            bool stun = false, shove = false, slow = false, steal = false;
            for (int i = 0; i < _abilities.EquippedSlotCount; i++)
            {
                var ability = _abilities.GetSlot(i);
                if (ability == null) continue;
                stun |= ability.Is(AbilityJob.Stun);
                shove |= ability.Is(AbilityJob.Shove);
                slow |= ability.Is(AbilityJob.Slow);
                steal |= ability.Is(AbilityJob.Steal);
            }
            var passive = _abilities.Passive;
            bool pays = passive != null && BotEngageRules.HitPays(passive.HitSteal, passive.Bite, stun, shove, slow, steal);
            return BotEngageRules.MayEngage(_profile.Strategy == BotStrategy.Brawler, steal, pays);
        }

        /// <summary>
        /// Distance a stalking Predator holds: a fraction of the reach of the longest steal
        /// tool it owns, so the pounce is one step away. 0 when it owns no steal at all, in
        /// which case there is nothing to wait for and it should just commit.
        /// </summary>
        private float StalkStandoff()
        {
            if (_abilities == null) return 0f;
            float best = 0f;
            for (int i = 0; i < _abilities.EquippedSlotCount; i++)
            {
                var ability = _abilities.GetSlot(i);
                if (ability == null || ability.ResolveBotRole() != BotRole.Steal) continue;
                float reach = BotTactics.EffectiveReach(ability);
                if (!float.IsPositiveInfinity(reach) && reach > best) best = reach;
            }
            return best * _stalkStandoffFraction;
        }

        /// <summary>
        /// On the way home, casts Steal at a rival carrying food that is already in reach (<see cref="BotTactics.ShouldStealInPassing"/>). Never sets a
        /// move target or a facing: the bot walks the path it was on. Silent when it cannot fire: no Steal, on cooldown or nobody in reach is ordinary.
        /// </summary>
        private bool TryStealInPassing(float cargo)
        {
            if (_abilities == null || _cargo == null || _freeCast) return false;

            int slot = AbilityController.InvalidSlot;
            for (int i = 0; i < _abilities.EquippedSlotCount; i++)
                if (_abilities.GetSlot(i).Is(AbilityJob.Steal)) { slot = i; break; }
            if (slot == AbilityController.InvalidSlot || !_abilities.IsReady(slot)) return false;

            var steal = _abilities.GetSlot(slot);
            if (!steal.IsUsable(_controller)) return false;

            float reach = BotTactics.EffectiveReach(steal);
            float room  = _cargo.Capacity - cargo;
            var all = ChickenController.ActiveControllers;
            for (int i = 0; i < all.Count; i++)
            {
                var rival = all[i];
                if (rival == null || rival == _controller || rival.Cargo == null) continue;
                if (rival.Combat != null && rival.Combat.IsRemoved) continue;

                var sight = Sight(rival);
                if (sight.GivenUp || sight.Hidden) continue;   // "would it land" reads the real position, so a hidden rival is left alone

                float dist = Planar.Distance(_controller.transform.position, sight.Position);
                if (!BotTactics.ShouldStealInPassing(_profile, room, rival.Cargo.Stealable, dist, reach)) continue;
                if (!steal.WouldAffect(_controller, rival)) continue;
                if (steal.IsDirectionalAim && !BotTactics.IsAimedWellEnough(steal, _controller.transform.forward, sight.Position - _controller.transform.position)) continue;

                if (!_abilities.BotTryActivate(slot)) return false;
                _log?.Debug(Source, $"{Who} cast Steal (slot {slot}) in passing on {rival.name} ({dist:0.0} m, {rival.Cargo.Stealable:0.0} to take) on the way home.");
                return true;
            }
            return false;
        }

        /// <summary>
        /// A Guarding strategy punishes anything that comes near whatever it is doing,
        /// without abandoning it. Returns true if a cast fired.
        /// </summary>
        /// <remarks>
        /// This overlay is why the Fatty has a control kit at all. Its profile deliberately
        /// never chases (<c>HuntRadius = 0</c>), and with only the old Hunt path to reach
        /// them, Belly Flop, Ground Quake and Roll Push were unreachable for the entire
        /// class — authored, registered, balance-tuned and impossible for a bot to fire.
        /// </remarks>
        private bool TryGuardOverlay()
        {
            if (_profile.GuardRadius <= 0f) return false;
            if (_nearestRival == null || _nearestRivalDist > _profile.GuardRadius) return false;
            return TryCast(BotSituation.Guarding, _nearestRival);
        }

        // ---- Casting --------------------------------------------------------

        /// <summary>
        /// Picks and fires the best ability for <paramref name="situation"/> against
        /// <paramref name="target"/>. Returns true only when something actually fired.
        /// </summary>
        /// <remarks>
        /// The gates, in the order they are applied and why each one exists:
        /// <list type="number">
        ///   <item><b>In the plan.</b> <see cref="BotTactics.CastPlan"/> decides which roles
        ///   are appropriate here; anything else is skipped rather than fired "because it
        ///   was ready".</item>
        ///   <item><b>Usable.</b> <see cref="AbilityBaseSO.IsUsable"/> is the same gate the
        ///   player's button grey-out uses, so a bot cannot burn a cooldown on a cast the
        ///   HUD would have refused.</item>
        ///   <item><b>In reach.</b> Per-ability, from the declared aim shape, at
        ///   <see cref="BotTactics.CommitReachFraction"/> so the target does not stroll out
        ///   of the shape during the wind-up.</item>
        ///   <item><b>Aimed.</b> Off-axis does not cancel the cast — it records a
        ///   <see cref="_faceIntent"/> so <see cref="Navigate"/> turns this tick and the
        ///   next think fires it pointed the right way.</item>
        ///   <item><b>Actually lands.</b> For an ability that declares it does nothing
        ///   without a target (<see cref="AbilityBaseSO.RequiresEnemyInRange"/>), the final
        ///   confirmation is <see cref="AbilityBaseSO.WouldAffect"/> — the identical
        ///   predicate the telegraph and <c>OnActivate</c> use, so the bot cannot disagree
        ///   with the game about whether a hit was possible.</item>
        /// </list>
        /// </remarks>
        private bool TryCast(BotSituation situation, ChickenController target)
        {
            if (_abilities == null || _freeCast) return false;   // a free cast of the Warrior kits already went this think

            var plan = BotTactics.CastPlan(_profile.Strategy, situation,
                                           targetIsLoaded: _preyCargo > 0f && target == _preyTarget);
            if (plan.Length == 0) return false;

            var  selfPos    = _controller.transform.position;
            var  forward    = _controller.transform.forward;
            bool haveTarget = target != null;
            // Where the bot believes the target is. A hidden target is aimed at, ranged and cast at on that belief alone,
            // and the game's own "would it land" check is skipped for it: that check reads the real position.
            var  sight      = haveTarget ? Sight(target) : default;
            var  targetPos  = sight.Position;
            var  toTarget   = haveTarget ? targetPos - selfPos : Vector3.zero;
            float targetDist = haveTarget ? Planar.Distance(selfPos, targetPos) : 0f;

            int   bestSlot  = AbilityController.InvalidSlot;
            float bestScore = float.MaxValue;

            for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
            {
                var ability = _abilities.GetSlot(slot);
                if (ability == null || !_abilities.IsReady(slot)) continue;

                int priority = IndexInPlan(plan, ability.ResolveBotRole());
                if (priority < 0) continue;

                if (_holdSteal && ability.Is(AbilityJob.Steal)) continue;   // kept for the marked rival

                if (!ability.IsUsable(_controller)) continue;

                float reach = BotTactics.EffectiveReach(ability);
                if (!float.IsPositiveInfinity(reach))
                {
                    // A reach-having ability with nobody to point it at is a whiff by
                    // construction — unless it places a Static AoE, which is worth dropping on
                    // the ground the bot is standing on (a trap behind a fleeing chicken is the
                    // whole point of the ability). An Aura is not: it follows the bot and ends
                    // with the cast, so with nobody near it slows nobody (WP4 keeps the bots'
                    // pre-WP4 Feather Aura rule).
                    if (!haveTarget && ability.AreaKind != AreaEffectKind.StaticAoE) continue;
                    if (haveTarget && targetDist > reach * BotTactics.CommitReachFraction) continue;
                }

                float score = BotTactics.ScoreCastCandidate(priority, _abilities.ResolvedCooldownFor(slot));
                if (score < bestScore) { bestScore = score; bestSlot = slot; }
            }

            if (bestSlot == AbilityController.InvalidSlot) return false;

            var chosen = _abilities.GetSlot(bestSlot);

            if (haveTarget && chosen.IsDirectionalAim &&
                !BotTactics.IsAimedWellEnough(chosen, forward, toTarget))
            {
                // In reach, wrong way round. Turn now, fire next think — cancelling here is
                // what used to make a bot walk in circles next to a rival it never hit.
                _faceIntent = targetPos;
                return false;
            }

            if (chosen.RequiresEnemyInRange && (!haveTarget || (!sight.Hidden && !chosen.WouldAffect(_controller, target))))
            {
                if (haveTarget) _faceIntent = targetPos;
                return false;
            }

            if (!_abilities.BotTryActivate(bestSlot)) return false;

            _log?.Debug(Source, $"{Who} cast slot {bestSlot} ('{chosen.name}', role={chosen.ResolveBotRole()}) " +
                $"for {situation}.");
            return true;
        }

        /// <summary>
        /// The Thief's loot mark (BL-217): <see cref="BotLootRules.BankNow"/> with the live numbers. The same decision the match simulator's P0 takes with
        /// the same function (<c>ScriptedPolicy</c>).
        /// </summary>
        private bool LootBankNow(float cargo, float distHome)
        {
            var gm = GameManager.Instance;
            var config = gm != null ? gm.Config : null;
            float depositRate = config != null ? config.DepositRatePerSecond : 9f;
            return BotLootRules.BankNow(cargo, _cargo != null ? _cargo.Capacity : 0f, _loot.Facts.Bounty,
                _homeBase != null ? _homeBase.FoodTotal : 0f, gm != null ? Mathf.Max(1, gm.FoodTargetToWin) : 40f,
                distHome, EstimateMoveSpeed(), depositRate, MatchTimeRemaining());
        }

        /// <summary>The marked rival this Thief walks to now (<see cref="BotLootRules.Pursue"/>) with what the bot believes of its position.</summary>
        private bool TryGetPursuedMark(out ChickenController mark, out RivalSighting sight)
        {
            mark = null;
            sight = default;
            if (_loot == null || !_loot.MarkLive) return false;
            if (!Runner.TryFindBehaviour(_loot.MarkedTarget, out mark) || mark == null ||
                (mark.Combat != null && mark.Combat.IsRemoved)) return false;

            sight = Sight(mark);
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            bool behindWall = config != null && PlayerBase.TryGetBaseCentre(mark.HomeCornerIndex, out Vector2 centre) &&
                              BotLootRules.BehindWall(new Vector2(sight.Position.x, sight.Position.z), centre, config.BaseKeepOutRadius);
            return BotLootRules.Pursue(true, !sight.GivenUp, mark.IsStealProof, behindWall, MarkIsCatchable(mark, sight.Position));
        }

        // BotLootRules.CanIntercept with the live numbers: false means "he will be home before I get there", so the bot lets the mark go and Steal goes elsewhere.
        private bool MarkIsCatchable(ChickenController mark, Vector3 markPos)
        {
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            if (config == null || _abilities == null || mark.Stats == null || !PlayerBase.TryGetBaseCentre(mark.HomeCornerIndex, out Vector2 centre)) return true;
            float reach = 0f;
            for (int i = 0; i < _abilities.EquippedSlotCount; i++)
            {
                var a = _abilities.GetSlot(i);
                if (a.Is(AbilityJob.Steal)) { reach = BotTactics.EffectiveReach(a) * BotTactics.CommitReachFraction; break; }
            }
            Vector3 me = _controller.transform.position;
            return BotLootRules.CanIntercept(Vector2.Distance(new Vector2(me.x, me.z), centre), Vector2.Distance(new Vector2(markPos.x, markPos.z), centre),
                config.BaseKeepOutRadius, reach, EstimateMoveSpeed(), mark.Stats.MoveSpeed * BotLootRules.MarkSpeedFactor(mark.ControlFlags, SlowFactorOf(mark)), Planar.Distance(me, markPos));
        }

        // The marked bird's slow: exact where this peer simulates it, else estimated from the replicated flags (BL-252).
        private float SlowFactorOf(ChickenController mark)
        {
            if (mark.HasStateAuthority) return mark.SlowMultiplier;
            float ability = mark.ResistedSlowFactor(_shippedSlow != null ? _shippedSlow.EmittedControl.SlowFactor : 1f);
            return BotLootRules.EstimatedSlowFactor(mark.ControlFlags, ability, ChickenController.PileSlowFactor);
        }

        /// <summary>
        /// Walks to the marked rival and casts Steal once it is in reach (BotLootRules.Pursue / HoldSteal). Returns false, leaving the ordinary rules, when there is
        /// no live mark or the rival is abandoned (shelled, behind its base wall, given up while hidden): Steal then goes elsewhere and the mark moves.
        /// </summary>
        private bool TryChaseMarked()
        {
            if (_abilities == null || !TryGetPursuedMark(out ChickenController mark, out RivalSighting sight)) return false;

            int slot = AbilityController.InvalidSlot;
            for (int i = 0; i < _abilities.EquippedSlotCount; i++)
                if (_abilities.GetSlot(i).Is(AbilityJob.Steal)) { slot = i; break; }
            float dist = Planar.Distance(_controller.transform.position, sight.Position);
            if (slot != AbilityController.InvalidSlot)
            {
                var steal = _abilities.GetSlot(slot);
                _holdSteal = BotLootRules.HoldSteal(true, dist, Mathf.Max(MinEstimateSpeed, EstimateMoveSpeed()), _abilities.ResolvedCooldownFor(slot));
                if (_abilities.IsReady(slot) && steal.IsUsable(_controller))
                {
                    bool onMarked = dist <= BotTactics.EffectiveReach(steal) * BotTactics.CommitReachFraction && steal.WouldAffect(_controller, mark);
                    if ((onMarked || !_holdSteal) && _abilities.BotTryActivate(slot))
                        _log?.Debug(Source, $"{Who} cast Steal (slot {slot}) for the loot mark on {mark.name} ({(onMarked ? "on the marked rival" : "on another rival in reach")}).");
                }
            }

            _state      = BotState.Hunt;
            _moveTarget = sight.Position;
            if (_state != _prevState)
                _log?.Debug(Source, $"{Who} → Hunt (loot mark on {mark.name}, {dist:0.0} m).");
            return true;
        }

        /// <summary>
        /// BL-240: the loot mark is Overdue and the bot does not pursue it (uncatchable, shelled, behind its wall, given up): cast Steal on the nearest rival
        /// in reach, whatever it carries, so Steal goes on cooldown and the mark moves (<see cref="BotLootRules.SpendStealToMoveMark"/>). Nobody in reach:
        /// nothing this think.
        /// </summary>
        private void TrySpendStealToMoveMark()
        {
            if (_abilities == null || _loot == null || _loot.State != LootState.Overdue) return;
            int slot = AbilityController.InvalidSlot;
            for (int i = 0; i < _abilities.EquippedSlotCount; i++)
                if (_abilities.GetSlot(i).Is(AbilityJob.Steal)) { slot = i; break; }
            if (slot == AbilityController.InvalidSlot) return;
            var steal = _abilities.GetSlot(slot);
            if (!BotLootRules.SpendStealToMoveMark(true, TryGetPursuedMark(out _, out _), _abilities.IsReady(slot) && steal.IsUsable(_controller))) return;

            float reach = BotTactics.EffectiveReach(steal);
            ChickenController best = null;
            float bestDist = float.MaxValue;
            var all = ChickenController.ActiveControllers;
            for (int i = 0; i < all.Count; i++)
            {
                var rival = all[i];
                if (rival == null || rival == _controller || rival.Cargo == null) continue;
                if (rival.Combat != null && rival.Combat.IsRemoved) continue;
                var sight = Sight(rival);
                if (sight.GivenUp || sight.Hidden) continue;
                float dist = Planar.Distance(_controller.transform.position, sight.Position);
                if (dist > reach || dist >= bestDist) continue;
                if (!steal.WouldAffect(_controller, rival)) continue;
                if (steal.IsDirectionalAim && !BotTactics.IsAimedWellEnough(steal, _controller.transform.forward, sight.Position - _controller.transform.position)) continue;
                best = rival;
                bestDist = dist;
            }
            if (best != null && _abilities.BotTryActivate(slot))
                _log?.Debug(Source, $"{Who} cast Steal (slot {slot}) on {best.name} ({bestDist:0.0} m) to move an overdue loot mark it does not pursue (BL-240).");
        }

        /// <summary>
        /// The Spoiler's loop: mark whenever it can, then hunt the mark across the map (a target at home is approached up to its
        /// wall, RefreshRivalWalls), stun it, and press Kill. Returns true while a mark owns the bot.
        /// </summary>
        private bool TryFollowThroughMark(bool loadedToBank)
        {
            if (_execute == null || _abilities == null) return false;

            if (_execute.MarkedTarget == NetworkBehaviourId.None)
            {
                // A bot loaded to the return threshold banks first: the loot of a kill is worth more than a new mark.
                if (loadedToBank) return false;
                for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
                {
                    var ability = _abilities.GetSlot(slot);
                    if (ability.Is(AbilityJob.DeathMark) && _abilities.IsReady(slot) && ability.IsUsable(_controller) &&
                        _abilities.BotTryActivate(slot))
                        _log?.Debug(Source, $"{Who} marked a rival (slot {slot}).");
                }
                return false;   // the mark replicates next tick; this think goes on as usual
            }
            if (!Runner.TryFindBehaviour(_execute.MarkedTarget, out ChickenController mark) || mark == null) return false;

            // A mark that hid is hunted to where it was last seen; once the bot has searched that spot the ordinary FSM
            // takes over until the mark shows itself. A hidden mark is not stunned: "would it land" reads the real position.
            var markSight = Sight(mark);
            if (markSight.GivenUp) return false;

            _state      = BotState.Hunt;
            _moveTarget = markSight.Position;

            // The longest ready stun that would land now, measured on THIS target (its passive may shorten it: Bulwark, Relentless; Slippery no longer does). Never at a shelled
            // target (it takes the stun but cannot be executed) or a control-immune one (the stun does not land).
            int stunSlot = AbilityController.InvalidSlot;
            float stunSeconds = 0f;
            bool stunnable = !mark.IsStealProof && !mark.IsControlImmune && !markSight.Hidden;
            for (int slot = 0; stunnable && slot < _abilities.EquippedSlotCount; slot++)
            {
                var ability = _abilities.GetSlot(slot);
                if (!FixedKit.EmitsStun(ability) || !_abilities.IsReady(slot) || !ability.IsUsable(_controller)
                    || !ability.WouldAffect(_controller, mark)) continue;
                float raw = AbilityBaseSO.ResolveOutgoingControlSeconds(ability.EmittedControl.Seconds, _controller);   // the caster's Relentless, then the target's passive
                var passive = mark.Abilities != null ? mark.Abilities.Passive : null;
                float onTarget = passive != null ? passive.ModifyControlDuration(raw, ControlKind.Stun, mark) : raw;
                if (onTarget > stunSeconds) { stunSeconds = onTarget; stunSlot = slot; }
            }

            float armLeft = _execute.ArmTimer.RemainingTime(Runner) ?? 0f;
            float windowLeft = _execute.WindowTimer.RemainingTime(Runner) ?? 0f;
            var step = BotTactics.NextMarkStep(true, _execute.CanKillNow, armLeft, windowLeft,
                stunSlot != AbilityController.InvalidSlot, stunSeconds);
            if (step == BotMarkStep.Stun && _abilities.BotTryActivate(stunSlot))
                _log?.Debug(Source, $"{Who} mark {step}: cast slot {stunSlot} ({stunSeconds:0.00} s on {mark.name}, arm in {armLeft:0.00} s).");
            if (step == BotMarkStep.Kill)
                for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
                    if (_abilities.GetSlot(slot).Is(AbilityJob.DeathMark) && _abilities.BotTryActivate(slot))
                    {
                        _log?.Debug(Source, $"{Who} mark Kill: cast slot {slot}.");
                        break;
                    }

            if (_state != _prevState) _log?.Debug(Source, $"{Who} → Hunt (following a Death Mark, {step}).");
            return true;
        }

        /// <summary>
        /// Phase 7 chunk D: cast Egg Shell / Turtle Mode (whichever is ready) when a rival that owns a
        /// steal ability is within <see cref="BotTactics.StealGuardRadius"/> and our cargo is worth
        /// protecting. Silent when it cannot fire: no shell equipped or on cooldown is ordinary.
        /// </summary>
        private void TryStealGuard(float cargo)
        {
            if (_abilities == null) return;

            var   selfPos = _controller.transform.position;
            var   all     = ChickenController.ActiveControllers;
            float nearest = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == _controller) continue;
                if (c.Combat != null && (c.Combat.IsRemoved || c.Combat.IsDead)) continue;
                var sight = Sight(c);
                if (sight.GivenUp) continue;
                float dist = Planar.Distance(selfPos, sight.Position);
                if (dist >= nearest || dist > BotTactics.StealGuardRadius) continue;
                if (HasStealAbility(c)) nearest = dist;
            }

            // The Shield under way: its egg starts on its own after the walk, and a second press would END it, so a bot
            // leaves a running Shield alone (Maestro 2026-11-05 simplification; the old second-press lock is gone).
            for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
                if (_abilities.GetSlot(slot).Is(AbilityJob.Shield) && _abilities.IsSlotActive(slot)) return;
            if (cargo < BotTactics.StealGuardMinCargo) return;

            if (!BotTactics.ShouldStealGuard(cargo, nearest, _controller.IsStealProof)) return;

            for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
            {
                var ability = _abilities.GetSlot(slot);
                if (!BotTactics.IsStealShield(ability) || !_abilities.IsReady(slot)) continue;
                if (!ability.IsUsable(_controller)) continue;
                if (!_abilities.BotTryActivate(slot)) continue;
                _log?.Debug(Source, $"{Who} steal guard: cast slot {slot} ('{ability.name}') with cargo={cargo:0.0}, stealer within {nearest:0.0} m.");
                return;
            }
        }

        private static bool HasStealAbility(ChickenController chicken)
        {
            var abilities = chicken.GetComponent<AbilityController>();
            if (abilities == null) return false;
            for (int slot = 0; slot < abilities.EquippedSlotCount; slot++)
                if (BotTactics.IsStealer(abilities.GetSlot(slot))) return true;
            return false;
        }

        private static int IndexInPlan(BotRole[] plan, BotRole role)
        {
            for (int i = 0; i < plan.Length; i++)
                if (plan[i] == role) return i;
            return -1;
        }

        /// <summary>
        /// Fires the bot's Forage-role ability (Peck) when it is parked at a pile it can
        /// actually drain. Routed through <see cref="AbilityController.BotTryActivate"/>
        /// like every other bot cast, so cooldown, stun, and the one-ability-at-a-time rule
        /// are enforced identically for bots and players.
        /// </summary>
        /// <remarks>
        /// Deliberately silent when it cannot fire. The common cases — cooldown still
        /// running, cargo full, pile drained by someone else — are all ordinary and happen
        /// many times a second; logging them would bury the console.
        ///
        /// The Assassin has no Peck (PreEquippedLoadout.ClassMayForage is false for it, so no Peck is
        /// ever pre-equipped), so
        /// <see cref="AbilityController.TryGetReadySlotForRole"/> simply finds nothing and
        /// this is a no-op for that class. That is correct rather than accidental: an
        /// Assassin bot should be hunting, not standing at a pile.
        ///
        /// Forage is a role of exactly one ability again. Quick Drop wore it until
        /// 2026-08-23, which meant a Speedy bot standing at a pile would fire a 12-second
        /// deposit-rate buff into the dirt and — when Quick Drop held the lower slot index —
        /// never peck at all.
        /// </remarks>
        private void TryPeckAtPile()
        {
            if (_abilities == null) return;
            if (_state != BotState.CollectFood) return;
            if (_pileGoal == null || _pileGoal.Object == null || !_pileGoal.Object.IsValid) return;

            if (_abilities.TryGetReadySlotForRole(BotRole.Forage, out int slot))
                _abilities.BotTryActivate(slot);
        }

        // ---- Navigation ----------------------------------------------------

        private void Navigate()
        {
            var selfPos  = _controller.transform.position;

            // A dash the jump rule cast comes first: turning or "arrived" would stop it inside the fence it is crossing.
            if (_ruleDash)
            {
                var tick = BotJumpRules.DuringJump(_ruleDash, IsJumpActive(), new Vector2(selfPos.x, selfPos.z), _dashDirection, _dashLanding);
                if (tick != JumpTick.Normal)
                {
                    _controller.BotTick(tick == JumpTick.Dash ? _dashDirection : Vector2.zero, Runner.DeltaTime);
                    return;
                }
            }

            // A pending cast that only needs a turn outranks walking. Spending one think
            // interval turning (720 deg/s covers any angle in well under that) converts a
            // guaranteed whiff into a hit.
            if (_faceIntent.HasValue)
            {
                _controller.BotFace(_faceIntent.Value - selfPos, Runner.DeltaTime);
                return;
            }

            RefreshRivalWalls();

            var toTarget = _moveTarget - selfPos;
            toTarget = Planar.Flat(toTarget);

            if (HasArrived(selfPos, toTarget))
            {
                // Standing still on the goal. If that goal is a pile, this is where the bot
                // has to actually PECK — pile food used to drain automatically just for
                // being in range, so before v0.7 arriving was the whole job. Without this
                // the bot walks to a pile and stands there for the rest of the match with
                // an empty beak, and nothing logs an error because nothing is wrong.
                TryPeckAtPile();
                _controller.BotTick(Vector2.zero, Runner.DeltaTime);
                return;
            }

            if (TryJumpSteer(selfPos, toTarget, out var leap))
            {
                _controller.BotTick(new Vector2(leap.x, leap.z), Runner.DeltaTime);
                return;
            }

            // Steer along the NavMesh path (walls + solid piles are obstacles);
            // fall back to the direct line when no path resolves.
            var steer = BaseKeepOutRules.SteerAround(selfPos, ResolveSteerPoint(selfPos), _keepOut, _keepOutCount,
                _controller.HomeCornerIndex, PinwheelLayout.ArenaClampLimit(MapGenerator.ArenaHalfSize));
            var dir   = steer - selfPos;
            dir = Planar.Flat(dir);
            if (dir.sqrMagnitude < 0.0001f) dir = toTarget;
            dir.Normalize();
            _controller.BotTick(new Vector2(dir.x, dir.z), Runner.DeltaTime);
        }

        /// <summary>A bot this near its takeoff point is on it.</summary>
        private const float TakeoffReach = 0.4f;

        /// <summary>
        /// Jump (BL-344): <see cref="BotJumpRules"/>, the rule the match simulator walks by, casts the kit's Jump through the same
        /// <see cref="AbilityController.BotTryActivate"/> as every other bot cast. True when <paramref name="dir"/> replaces the
        /// NavMesh steering this tick: towards the takeoff point, or the first tick of the dash (<see cref="Navigate"/> steers the rest).
        /// A Jump cast any other way (a retreat plan) keeps the NavMesh steering.
        /// </summary>
        private bool TryJumpSteer(Vector3 selfPos, Vector3 toTarget, out Vector3 dir)
        {
            dir = default;
            if (_abilities == null || toTarget.sqrMagnitude < 0.0001f) return false;
            int slot = SlotOfJob(AbilityJob.Jump);
            if (slot == AbilityController.InvalidSlot || _abilities.IsSlotActive(slot)) return false;

            var jump = _abilities.GetSlot(slot);
            bool ready = _abilities.IsReady(slot) && jump.IsUsable(_controller) && ControlRules.CanMove(_controller.CurrentControlState)
                         && (!_abilities.AnyAbilityActive || jump.BotIgnoresOneAtATime);
            if (!ready)
            {
                StopApproaching();
                return false;
            }

            var from = new Vector2(selfPos.x, selfPos.z);
            var to = new Vector2(_moveTarget.x, _moveTarget.z);
            float surge = _controller.UnderdogSurgeActive ? ChickenMovement.UnderdogSurgeSpeedFactor : 1f;
            float dashMetres = BotJumpRules.DashMetres(EstimateMoveSpeed() * surge, jump.OracleFacts.SpeedMultiplier,
                jump.ResolveActiveDuration(_controller));
            bool atTakeoff = _jumpPlan == JumpPlan.Approach && Vector2.Distance(from, _jumpTakeoff) <= TakeoffReach;
            if (atTakeoff || Runner.SimulationTime >= _jumpPlanAt || (_moveTarget - _jumpPlanTarget).sqrMagnitude > 1f)
            {
                _jumpTerrain.SetRivalWalls(_keepOut, _keepOutCount, _controller.HomeCornerIndex);
                _jumpPlan = BotJumpRules.Plan(_jumpTerrain, from, to, dashMetres, ready, out _jumpTakeoff);
                _jumpPlanTarget = _moveTarget;
                _jumpPlanAt = Runner.SimulationTime + BotJumpRules.ReplanSeconds;
            }

            if (_jumpPlan == JumpPlan.Approach)
            {
                var round = BaseKeepOutRules.SteerAround(selfPos, new Vector3(_jumpTakeoff.x, selfPos.y, _jumpTakeoff.y), _keepOut, _keepOutCount,
                    _controller.HomeCornerIndex, PinwheelLayout.ArenaClampLimit(MapGenerator.ArenaHalfSize));
                dir = Planar.Flat(round - selfPos).normalized;
                _approachingTakeoff = true;
                return true;
            }
            StopApproaching();
            if (_jumpPlan != JumpPlan.Jump || !_abilities.BotTryActivate(slot)) return false;
            _jumpPlan = JumpPlan.Walk;

            dir = toTarget.normalized;
            _ruleDash = true;
            _jumpWasActive = true;
            _dashDirection = new Vector2(dir.x, dir.z);
            _dashLanding = BotJumpRules.Landing(from, to, dashMetres);
            _log?.Debug(Source, $"{Who} cast slot {slot} ('{jump.name}') to jump towards its target.");
            return true;
        }

        // The path computed before an approach starts from a point the bot has since left.
        private void StopApproaching()
        {
            if (!_approachingTakeoff) return;
            _approachingTakeoff = false;
            ForgetPath();
        }

        private void ForgetPath() => _lastPathTarget = Vector3.positiveInfinity;

        private bool IsJumpActive()
        {
            if (_abilities == null) return false;
            int slot = SlotOfJob(AbilityJob.Jump);
            return slot != AbilityController.InvalidSlot && _abilities.IsSlotActive(slot);
        }

        // Any Jump that ends, however it was cast, leaves the path pointing from the take-off side.
        private void TrackJumpEnd()
        {
            bool active = IsJumpActive();
            if (_jumpWasActive && !active)
            {
                _ruleDash = false;
                ForgetPath();
            }
            _jumpWasActive = active;
        }

        /// <summary>
        /// The shared NavMesh knows nothing about who owns which base (one bake, and the owner needs its own base walkable),
        /// so rival walls are handled here. A target inside one (a rival at home, a steal at its doorstep) becomes the nearest
        /// point just outside: the bot arrives there and stands, instead of grinding the edge with "arrived" never true.
        /// </summary>
        private void RefreshRivalWalls()
        {
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            _keepOutCount = config != null ? PlayerBase.GatherKeepOut(_keepOut, config.BaseKeepOutRadius) : 0;
            for (int i = 0; i < _keepOutCount; i++)
                _keepOut[i] = _keepOut[i].WithRadius(_keepOut[i].Radius + BaseKeepOutRules.BotClearance);

            if (BaseKeepOutRules.TryCorrect(_moveTarget, _keepOut, _keepOutCount, _controller.HomeCornerIndex, out var outside))
                _moveTarget = outside;
        }

        /// <summary>
        /// Has the bot reached what it was walking to? For a pile the answer is the only
        /// one that matters — "am I in collect range of its surface". A radius test against
        /// the standoff point would let the bot stop up to <see cref="_arrivalRadius"/>
        /// short and stand next to an island collecting nothing.
        /// </summary>
        private bool HasArrived(Vector3 selfPos, Vector3 toTarget)
        {
            if (_pileGoal != null && _pileGoal.Object != null && _pileGoal.Object.IsValid)
                return _pileGoal.IsWithinCollectRange(selfPos);

            return toTarget.sqrMagnitude <= _arrivalRadius * _arrivalRadius;
        }

        /// <summary>
        /// The next NavMesh path corner to steer toward. Recomputes the path when
        /// <see cref="_moveTarget"/> drifts past a threshold from the last computed
        /// target. Falls back to direct steering when sampling or pathing fails —
        /// CharacterController sliding still handles glancing contacts.
        /// </summary>
        /// <remarks>
        /// The threshold is tight while <see cref="_pileGoal"/> is set and loose otherwise.
        /// This used to be a flat 1 m, back when a pile target was <c>pile.transform.position</c>
        /// — genuinely fixed, so any distance test worked. It is now
        /// <see cref="FoodPile.SurfaceApproachPoint"/>, recomputed fresh every Think() tick
        /// from the bot's current position AND the pile's current footprint. Both of those
        /// drift by less than a metre per tick almost always — most of all as a pile drains
        /// and its footprint shrinks, which pulls the correct standoff point inward in small
        /// steps. A 1 m gate silently never re-fires against drift that small: the bot keeps
        /// following a path aimed at a footprint that no longer exists, arrives at a point
        /// that used to be the rim and no longer is, and sits there — just outside
        /// <see cref="FoodPile.IsWithinCollectRange"/> forever, never being told the target
        /// moved because it never moved "enough". Verified live 2026-07-24: three bots frozen
        /// this way, each parked 1.2–1.9 m from a pile whose footprint had shrunk out from
        /// under a stale path. A moving rival (the other <see cref="_moveTarget"/> source) has
        /// no such problem — it covers a metre in a fraction of a Think() interval, so the
        /// loose threshold never starves it.
        /// </remarks>
        private Vector3 ResolveSteerPoint(Vector3 selfPos)
        {
            if (_navPath == null) _navPath = new NavMeshPath();

            float repathThresholdSqr = _pileGoal != null ? 0.04f : 1f; // 0.2 m vs 1 m
            if ((_moveTarget - _lastPathTarget).sqrMagnitude > repathThresholdSqr)
            {
                _lastPathTarget = _moveTarget;
                bool ok = NavMesh.SamplePosition(selfPos, out var fromHit, 2f, NavMesh.AllAreas)
                       && NavMesh.SamplePosition(_moveTarget, out var toHit, 2.5f, NavMesh.AllAreas)
                       && NavMesh.CalculatePath(fromHit.position, toHit.position, NavMesh.AllAreas, _navPath)
                       && _navPath.corners.Length > 1;
                _navCorner = ok ? 1 : -1;
            }

            if (_navCorner < 0 || _navPath.status == NavMeshPathStatus.PathInvalid)
                return _moveTarget;

            var corners = _navPath.corners;
            // Advance past corners we've reached (XZ, ~0.6 m threshold).
            while (_navCorner < corners.Length - 1)
            {
                float dx = corners[_navCorner].x - selfPos.x;
                float dz = corners[_navCorner].z - selfPos.z;
                bool walled = BaseKeepOutRules.TryCorrect(corners[_navCorner], _keepOut, _keepOutCount, _controller.HomeCornerIndex, out _);
                if (!walled && dx * dx + dz * dz > 0.36f) break;   // a corner inside a rival wall can never be reached
                _navCorner++;
            }
            return corners[Mathf.Min(_navCorner, corners.Length - 1)];
        }

        // ---- The Warrior kits under test (design 2026-11-25, section 7) ----------
        //
        // Mirrors of ScriptedPolicy.HitForFood, WorthAHit, WorthAFight and EnforcerOverlay, called in P0's places (the drift guard
        // BotWarriorOrderTests pins the order). The decisions are BotHitStealRules and BotEnforcerRules, the functions P0 calls; this class only reads the facts.
        // A rival is considered only through what the bot sees of it (BotSightRules, ARCH-DATA-15): not given up, not faded, not in a shell.
        // The bot has no reaction delay, as P0 runs at 0 (MatchReport, "Reaction delay baseline").

        internal const float Eps = 1e-4f;                  // ScriptedPolicy.Eps reads it
        internal const float MinFightSeconds = 0.25f;      // ScriptedPolicy.WorthAFight reads it

        private HitStealFacts _hit;
        private BiteFacts     _bite;
        private DebtFacts     _debt;
        private float         _hitReach;
        private float         _fightReach;
        private bool          _freeCast;

        /// <summary>The Enforcer's rule is on: the bite or the debt Steal has a number above 0 (with both off it plays its plain kit by the ordinary rules).</summary>
        private bool EnforcerOn => _debt.IsEnforcer && (_bite.Active || _debt.Steal > 0f);

        private void ReadWarriorFacts()
        {
            var passive = _abilities != null ? _abilities.Passive : null;
            _hit  = passive != null ? passive.HitSteal : HitStealFacts.None;
            _bite = passive != null ? passive.Bite : BiteFacts.None;
            _debt = passive != null ? passive.Debt : DebtFacts.None;
            _hitReach = _fightReach = 0f;   // read from the kit again every think: a loadout can change
            _freeCast = false;
        }

        /// <summary>A rival the bot may act on now: alive, seen, not faded and not in a steal-proof shell. <paramref name="sight"/> is what the bot believes of it.</summary>
        private bool Actionable(ChickenController rival, out RivalSighting sight)
        {
            sight = default;
            if (rival == null || rival == _controller || (rival.Combat != null && rival.Combat.IsRemoved)) return false;
            sight = Sight(rival);
            return !sight.GivenUp && !sight.Hidden && !rival.IsStealProof;
        }

        private int SlotOfJob(AbilityJob job)
        {
            for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
                if (_abilities.GetSlot(slot).Is(job)) return slot;
            return -1;
        }

        private float Room => _cargo != null ? _cargo.FreeSpace : 0f;

        private static float StealableOf(ChickenController rival) => rival.Cargo != null ? rival.Cargo.Stealable : 0f;

        private float LockLeftOn(ChickenController rival) => _controller.Hits != null ? _controller.Hits.LockLeftOn(rival) : 0f;

        private bool Ready(int slot) => slot >= 0 && _abilities.IsReady(slot) && _abilities.GetSlot(slot).IsUsable(_controller);

        // The ability would land on the rival now, at the commit fraction of its reach (range, the base wall, a Steal's food).
        private bool CanHit(int slot, ChickenController rival, in RivalSighting sight)
        {
            var ab = _abilities.GetSlot(slot);
            return Planar.Distance(_controller.transform.position, sight.Position) <= BotTactics.EffectiveReach(ab) * BotTactics.CommitReachFraction && ab.WouldAffect(_controller, rival);
        }

        private bool FreeCast(int slot, string why)
        {
            if (slot < 0 || !_abilities.BotTryActivate(slot)) return false;
            _freeCast = true;
            _log?.Debug(Source, $"{Who} cast slot {slot} ('{_abilities.GetSlot(slot).name}') {why}.");
            return true;
        }

        /// <summary>How long <paramref name="rival"/> stays fresh to a hit (BotEnforcerRules.FreshLeft over its replicated Peck state); 0 when it is not.</summary>
        private float FreshLeftOf(ChickenController rival)
        {
            var peck = rival.Abilities;
            if (peck == null) return 0f;
            return BotEnforcerRules.FreshLeft(peck.IsPeckCasting, peck.PeckCastLeft, peck.SecondsSinceFed,
                BiteRules.LandedWithFood(peck.FedTick, peck.FedStateId, peck.FreshStateId), peck.FreshBitten, _bite.FreshSeconds);
        }

        // A hit that takes food: cast a ready Stun or Shove when some rival in its reach would give at least 1 (BotHitStealRules). One cast per think.
        private void HitForFood()
        {
            if (!_hit.Active || _freeCast || _abilities == null || _controller.IsStunned) return;
            var all = ChickenController.ActiveControllers;
            int stunSlot = -1, shoveSlot = -1;
            float stunGain = 0f, shoveGain = 0f;
            for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
            {
                var ab = _abilities.GetSlot(slot);
                if (ab == null || (!ab.Is(AbilityJob.Stun) && !ab.Is(AbilityJob.Shove)) || !Ready(slot)) continue;
                float amount = _hit.AmountFor(ab.Job);
                if (amount <= 0f) continue;
                float left = Mathf.Max(0f, Room);
                float total = 0f;
                for (int i = 0; i < all.Count; i++)
                {
                    var rival = all[i];
                    if (!Actionable(rival, out var sight) || !CanHit(slot, rival, sight)) continue;
                    float gain = BotHitStealRules.Gain(amount, StealableOf(rival), left, LockLeftOn(rival) > Eps);
                    left -= gain;
                    total += gain;
                }
                if (ab.Is(AbilityJob.Stun)) { stunSlot = slot; stunGain = total; } else { shoveSlot = slot; shoveGain = total; }
            }
            if (!BotHitStealRules.CastForFood(Mathf.Max(stunGain, shoveGain))) return;
            float stunCooldown = stunSlot >= 0 ? _abilities.ResolvedCooldownFor(stunSlot) : float.MaxValue;
            float shoveCooldown = shoveSlot >= 0 ? _abilities.ResolvedCooldownFor(shoveSlot) : float.MaxValue;
            int pick = BotHitStealRules.PickHitter(stunGain, shoveGain, stunCooldown, shoveCooldown);
            if (pick == BotHitStealRules.Stun) FreeCast(stunSlot, "for a hit-steal (Stun)");
            else if (pick == BotHitStealRules.Shove) FreeCast(shoveSlot, "for a hit-steal (Shove)");
        }

        // Is a rival worth walking to for a hit: it would give at least 1 food and its lock ends before the walk does.
        private bool WorthAHit(ChickenController rival, float dist)
        {
            if (_hitReach <= 0f)
            {
                for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
                {
                    var ab = _abilities.GetSlot(slot);
                    if (ab == null || (!ab.Is(AbilityJob.Stun) && !ab.Is(AbilityJob.Shove)) || _hit.AmountFor(ab.Job) <= 0f) continue;
                    float reach = BotTactics.EffectiveReach(ab);
                    if (!float.IsPositiveInfinity(reach) && reach > _hitReach) _hitReach = reach;
                }
            }
            float gain = BotHitStealRules.Gain(Mathf.Max(_hit.Stun, _hit.Shove), StealableOf(rival), Mathf.Max(0f, Room), false);
            float walk = Mathf.Max(0f, dist - _hitReach) / Mathf.Max(MinEstimateSpeed, EstimateMoveSpeed());
            return BotHitStealRules.WorthHunting(gain, LockLeftOn(rival), walk);
        }

        // A rival worth leaving the pile for: the fight's food per second (a bite when it is still fresh on arrival, then the Steal on the debts the
        // builder and the bite would have put on it) beats the Peck's (BotEnforcerRules.Fight).
        private bool WorthAFight(ChickenController rival, float dist)
        {
            if (_fightReach <= 0f)
            {
                for (int slot = 0; slot < _abilities.EquippedSlotCount; slot++)
                {
                    var ab = _abilities.GetSlot(slot);
                    if (ab == null || (!ab.Is(AbilityJob.Stun) && !ab.Is(AbilityJob.Shove) && !ab.Is(AbilityJob.Steal))) continue;
                    float reach = BotTactics.EffectiveReach(ab);
                    if (!float.IsPositiveInfinity(reach) && reach > _fightReach) _fightReach = reach;
                }
            }
            float walk = Mathf.Max(0f, dist - _fightReach) / Mathf.Max(MinEstimateSpeed, EstimateMoveSpeed());
            const float reaction = 0f;
            bool fresh = BotEnforcerRules.HitFresh(FreshLeftOf(rival) - walk, reaction);
            float room = Mathf.Max(0f, Room);
            float rivalCargo = StealableOf(rival);
            var peck = rival.Abilities;
            float bite = 0f;
            if (fresh)
            {
                float rivalPeck = PeckAbilitySO.AmountFor(rival) * _bite.FoodShare;
                bite = rivalPeck <= 0f ? 0f : (peck != null && peck.IsPeckCasting) ? Mathf.Min(rivalPeck, room) : BiteRules.FromCargo(rivalPeck, room, rivalCargo);
            }
            int steal = SlotOfJob(AbilityJob.Steal);
            float stealGain = 0f;
            if (steal >= 0)
            {
                int count = _controller.Debts != null ? _controller.Debts.CountOn(rival) : 0;
                if (fresh) count = Mathf.Min(_debt.Cap, count + 2);   // the builder's hit and the fresh stack
                float left = peck != null && peck.IsPeckCasting ? rivalCargo : Mathf.Max(0f, rivalCargo - bite);
                stealGain = BotEnforcerRules.StealGain(ResolvedStealAmount(steal), 1f, _debt.Steal, count, room - bite, left);
            }
            float seconds = walk + 2f * Mathf.Max(MinFightSeconds, reaction);
            return BotEnforcerRules.Fight(bite + stealGain, seconds, PeckAbilitySO.AmountFor(_controller), PeckCycleSeconds());
        }

        // A free cast of the Enforcer, in the order of the design: a builder on a fresh rival in reach (or the Steal when no builder is ready and
        // the rival carries), else a due cash of the debts on a rival in Steal's reach. One cast per think; it never moves the chicken.
        private void EnforcerOverlay()
        {
            if (!EnforcerOn || _freeCast || _abilities == null || _controller.IsStunned) return;
            int stun = SlotOfJob(AbilityJob.Stun), shove = SlotOfJob(AbilityJob.Shove), steal = SlotOfJob(AbilityJob.Steal);
            bool stealReady = Ready(steal);
            var all = ChickenController.ActiveControllers;

            for (int i = 0; i < all.Count; i++)
            {
                var rival = all[i];
                if (!Actionable(rival, out var sight)) continue;
                if (!BotEnforcerRules.HitFresh(FreshLeftOf(rival), 0f)) continue;
                bool stunOk = Ready(stun) && CanHit(stun, rival, sight);
                bool shoveOk = Ready(shove) && CanHit(shove, rival, sight);
                int pick = BotEnforcerRules.PickBuilder(stunOk, shoveOk,
                    stun >= 0 ? _abilities.ResolvedCooldownFor(stun) : float.MaxValue, shove >= 0 ? _abilities.ResolvedCooldownFor(shove) : float.MaxValue);
                if (pick == BotEnforcerRules.Stun) { FreeCast(stun, "to stack a debt on a fresh rival (Stun)"); return; }
                if (pick == BotEnforcerRules.Shove) { FreeCast(shove, "to stack a debt on a fresh rival (Shove)"); return; }
                // No builder in reach: the Steal stacks the fresh debt too, when the rival carries and it is in reach.
                if (stealReady && CanHit(steal, rival, sight)) { FreeCast(steal, "to stack a debt on a fresh rival (Steal)"); return; }
            }

            if (!stealReady) return;
            float nextBuilder = float.MaxValue;
            if (stun >= 0) nextBuilder = Mathf.Min(nextBuilder, _abilities.CooldownRemaining(stun));
            if (shove >= 0) nextBuilder = Mathf.Min(nextBuilder, _abilities.CooldownRemaining(shove));
            var debts = _controller.Debts;
            if (debts == null) return;
            for (int i = 0; i < all.Count; i++)
            {
                var rival = all[i];
                if (!Actionable(rival, out var sight)) continue;
                int count = debts.CountOn(rival);
                if (count < 1 || !CanHit(steal, rival, sight)) continue;
                float gain = BotEnforcerRules.StealGain(ResolvedStealAmount(steal), 1f, _debt.Steal, count, Room, StealableOf(rival));
                if (!BotEnforcerRules.Cash(count, _debt.Cap, debts.DecayLeftOn(rival), nextBuilder, gain)) continue;
                FreeCast(steal, "to cash the debts on a rival (Steal)");
                return;
            }
        }

        /// <summary>The Steal slot's nominal amount after this chicken's own passive (the factor ScriptedPolicy passes as <c>StealFactor</c>).</summary>
        private float ResolvedStealAmount(int slot)
        {
            float nominal = _abilities.GetSlot(slot).NominalStealAmount;
            var passive = _abilities.Passive;
            return passive != null ? passive.ModifyStealAmount(nominal, _controller) : nominal;
        }

        /// <summary>One full Peck cycle: the longer of its cooldown and its cast (what ScriptedPolicy reads off the kit's farm numbers).</summary>
        private float PeckCycleSeconds()
        {
            int slot = _abilities.FindPeckSlot();
            if (slot == AbilityController.InvalidSlot) return 0f;
            return Mathf.Max(_abilities.ResolvedCooldownFor(slot), PeckCastRules.CastSeconds(_controller.Stats, _abilities.GetSlot(slot).Duration));
        }

        // ---- Perception (runs inside the throttled Think) -------------------

        /// <summary>
        /// One pass over the rival set that answers both questions the FSM asks: who is
        /// closest (danger), and who is worth attacking (value). Also refreshes the match
        /// phase and whether this bot is currently leading.
        /// </summary>
        /// <remarks>
        /// <b>Decoys are included on purpose.</b> A bot that could see through a
        /// Doppelganger made the ability inert in a solo match, which is most of the testing
        /// this game gets. Bots are now baitable — the whole point of the decoy. The decoy
        /// prefab ships with <c>ChickenCargo</c> stripped, so its cargo fraction is 0 and it
        /// scores poorly as prey while still reading as a threat, which is the right split.
        /// </remarks>
        private void Perceive()
        {
            var gm      = GameManager.Instance;
            var selfPos = _controller.transform.position;
            var all     = ChickenController.ActiveControllers;

            _holdSteal        = false;
            _nearestRival     = null;
            _nearestRivalDist = float.MaxValue;
            _preyTarget       = null;
            _preyDist         = float.MaxValue;
            _preyCargo        = 0f;

            float winTarget = gm != null ? Mathf.Max(1, gm.FoodTargetToWin) : 40f;
            float bestPriority = 0f;

            // The radius prey is scored against: the hunt band for a chaser, else the engage
            // band. Guarding-only strategies score nobody as prey and rely on the overlay.
            // A Brawler with no Steal and no hit that pays has nothing to cast at a rival: it forages (BotEngageRules, BL-224).
            float preyRadius = MayEngage() ? Mathf.Max(_profile.HuntRadius, _profile.EngageRadius) : 0f;

            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == _controller) continue;
                if (c.Combat != null && c.Combat.IsRemoved) continue;

                // One look per rival per think: a hidden rival is where the bot last saw it, or dropped altogether once
                // the bot has searched there (BotSightRules).
                var sight = ObserveRival(c, selfPos);
                if (sight.GivenUp) continue;

                float dist = Planar.Distance(selfPos, sight.Position);

                if (dist < _nearestRivalDist)
                {
                    _nearestRivalDist = dist;
                    _nearestRival     = c;
                }

                if (preyRadius <= 0f) continue;

                if (_hit.Active && !WorthAHit(c, dist)) continue;    // the Bully hunts only a rival that would give food by the time he is there
                if (EnforcerOn && !WorthAFight(c, dist)) continue;   // the Enforcer leaves the pile only for a fight that beats the Peck

                var   rivalCargo = c.Cargo;
                float frac       = rivalCargo != null ? rivalCargo.StealableFraction : 0f;
                float banked     = BankedShareFor(c, winTarget);

                float priority = BotTactics.TargetPriority(dist, frac, banked, preyRadius, _profile.LeaderFocus);
                if (priority > bestPriority)
                {
                    bestPriority = priority;
                    _preyTarget  = c;
                    _preyDist    = dist;
                    _preyCargo   = frac;
                }
            }

            if (_nearestRival == null) _nearestRivalDist = float.MaxValue;

            _phase   = gm != null ? BotTactics.ResolvePhase(gm.TimeRemaining, gm.MatchDurationSeconds)
                                  : MatchPhase.Mid;
            _leading = IsLeading();
        }

        /// <summary>This bot's belief about <paramref name="rival"/>, as of the last <see cref="Perceive"/> (looks once if it has not seen it yet).</summary>
        private RivalSighting Sight(ChickenController rival) =>
            _sightings.TryGetValue(rival, out var s) ? s : ObserveRival(rival, _controller.transform.position);

        /// <summary>The one place a rival's real position is read: feeds <see cref="BotSightRules.Observe"/> and stores the belief.</summary>
        private RivalSighting ObserveRival(ChickenController rival, Vector3 selfPos)
        {
            RivalSighting? previous = _sightings.TryGetValue(rival, out var p) ? p : (RivalSighting?)null;
            var s = BotSightRules.Observe(previous, rival.transform.position /* SIGHT-SOURCE */, rival.VisualOpacity,
                selfPos, (float)Runner.SimulationTime, _arrivalRadius);
            _sightings[rival] = s;
            return s;
        }

        /// <summary>
        /// A chicken's banked score as a fraction of the win target, clamped to [0,1].
        /// Resolved through <see cref="PlayerBase.CornerIndex"/> because a bot's base is
        /// identified by corner, not by <c>PlayerRef</c> — every bot shares
        /// <c>PlayerRef.None</c>.
        /// </summary>
        private static float BankedShareFor(ChickenController chicken, float winTarget)
        {
            if (chicken == null || chicken.HomeCornerIndex < 0) return 0f;
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null || b.CornerIndex != chicken.HomeCornerIndex) continue;
                return Mathf.Clamp01(b.FoodTotal / winTarget);
            }
            return 0f;
        }

        /// <summary>Is this bot's base currently at or above every other claimed base?</summary>
        private bool IsLeading()
        {
            if (_homeBase == null) return false;
            float mine  = _homeBase.FoodTotal;
            var   bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null || b == _homeBase || !b.IsClaimed) continue;
                if (b.FoodTotal > mine) return false;
            }
            return true;
        }

        /// <summary>
        /// The cheapest pile to work, by <see cref="BotTactics.PileCost"/> — travel out plus
        /// the class's weighting of the walk home, discounted by how much is actually in it.
        /// </summary>
        /// <remarks>
        /// Ranked by distance to the pile's SURFACE so the choice stays honest across wildly
        /// different pile sizes: by centre distance a bot standing on the 7x4 island's rim
        /// would rate a small pile 3 m away as closer.
        ///
        /// Filtered on <c>HasCollectableFood</c>, not <c>IsEmpty</c>: the permanent centre
        /// pile (ADR 0003 Decision 2b) is never empty, so a bot would otherwise park on its
        /// floor and collect nothing forever.
        /// </remarks>
        private FoodPile SelectPile(Vector3 homePos, out float bestSurfaceDist)
        {
            var      piles    = FoodPile.ActivePiles;
            var      selfPos  = _controller.transform.position;
            FoodPile best     = null;
            float    bestCost = float.MaxValue;
            bestSurfaceDist   = float.MaxValue;

            for (int i = 0; i < piles.Count; i++)
            {
                var p = piles[i];
                if (p == null || p.Object == null || !p.Object.IsValid) continue;
                if (!p.HasCollectableFood) continue;

                float toPile = p.DistanceToSurface(selfPos);
                float toHome = Planar.Distance(p.transform.position, homePos);
                float cost   = BotTactics.PileCost(toPile, toHome, p.Available, _profile.RoundTripBias);

                if (cost < bestCost)
                {
                    bestCost        = cost;
                    best            = p;
                    bestSurfaceDist = toPile;
                }
            }
            return best;
        }

        /// <summary>
        /// Returns the position of the bot's home base. Cached; re-resolved when
        /// the cached reference becomes invalid (scene reload, match restart).
        /// </summary>
        private Vector3 GetHomeBasePosition()
        {
            if (_homeBase != null && _homeBase.Object != null && _homeBase.Object.IsValid)
                return _homeBase.transform.position;

            // Exact identity first: the base at this bot's HomeCornerIndex (the only
            // one it can deposit at). Nearest-unowned is a legacy fallback for
            // chickens without a stamped corner.
            var bases   = PlayerBase.ActiveBases;
            var selfPos = _controller.transform.position;
            int homeCorner = _controller.HomeCornerIndex;
            PlayerBase nearest = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < bases.Count; i++)
            {
                var b = bases[i];
                if (b == null) continue;
                if (homeCorner >= 0)
                {
                    if (b.CornerIndex == homeCorner) { nearest = b; break; }
                    continue;
                }
                if (b.Owner.IsRealPlayer) continue;
                float sqr = (b.transform.position - selfPos).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; nearest = b; }
            }
            _homeBase = nearest;
            if (_homeBase != null)
                _log?.Debug(Source, $"Home base resolved: '{_homeBase.name}' at {_homeBase.transform.position}.");
            else
                _log?.Warn(Source, "No unowned base found — bot will idle in place.");
            return _homeBase != null ? _homeBase.transform.position : _controller.transform.position;
        }

        private float HomeDepositRadius() =>
            _homeBase != null ? _homeBase.DepositRadius : _arrivalRadius;

        private float MatchTimeRemaining()
        {
            var gm = GameManager.Instance;
            return gm != null ? gm.TimeRemaining : float.MaxValue;
        }

        /// <summary>
        /// Current effective ground speed, used only to estimate the walk home. Includes the
        /// live slow multiplier deliberately: a bot bogged down in a Feather Trap needs to
        /// start for home earlier than a free one, and the whole point of the estimate is to
        /// be right about arrival time rather than about the stat sheet.
        /// </summary>
        private float EstimateMoveSpeed()
        {
            var stats = _controller != null ? _controller.Stats : null;
            if (stats == null) return 0f;
            return stats.MoveSpeed * Mathf.Max(0.15f, _controller.SlowMultiplier);
        }

        /// <summary>
        /// Seconds the deposit itself will take. Read from <c>MatchConfig</c> rather than
        /// from <c>ChickenCargo</c>'s own resolved rate, which is private — an overestimate
        /// is the safe direction here, and this ignores the passive and Quick Drop
        /// multipliers that can only make the real deposit faster.
        /// </summary>
        private float EstimateDepositSeconds(float cargo)
        {
            var gm     = GameManager.Instance;
            var config = gm != null ? gm.Config : null;
            float rate = config != null ? Mathf.Max(MinDepositRate, config.DepositRatePerSecond) : 9f;
            return cargo / rate;
        }
    }
}
