using System;
using CluckWars.Abilities;
using CluckWars.Logging;
using Fusion;
using UnityEngine;
using LogLevel = CluckWars.Logging.LogLevel;

namespace CluckWars.Gameplay
{
    /// <summary>A cast, as every peer sees it. Ids and numbers only: text, clips and the ability asset itself are
    /// the listener's to resolve.</summary>
    public readonly struct CastEvent
    {
        /// <summary>The slot that cast (<c>AbilityController.LastCastSlot</c>).</summary>
        public readonly int Slot;
        /// <summary>The registry code (<c>AbilityRegistrySO.CodeOf</c>) of the ability in that slot;
        /// <c>AbilityRegistrySO.NoAbilityCode</c> when this peer has not resolved the caster's loadout yet.</summary>
        public readonly byte AbilityCode;
        /// <summary><see cref="AbilityCode"/>, else the code of the last ability this peer saw the caster charge (the
        /// cast clears the charge in the tick it fires, and a very short ability may already be over).
        /// <c>NoAbilityCode</c> when neither is known. A listener that needs the asset resolves it through the
        /// registry: <see cref="ChickenLocalEvents.AbilityOf"/>.</summary>
        public readonly byte AimedAbilityCode;
        /// <summary>Targets the cast hit (<c>AbilityController.LastCastHitCount</c>); 0 is a whiff only where the
        /// ability reports hits at all (<c>AbilityBaseSO.ReportsCastHits</c>).</summary>
        public readonly byte HitCount;
        /// <summary>The body action of the aimed ability; <see cref="CastArchetype.None"/> when unknown.</summary>
        public readonly CastArchetype Archetype;
        /// <summary>The cast was the Peck, which has its own animation beat instead of an archetype.</summary>
        public readonly bool IsPeck;

        public CastEvent(int slot, byte abilityCode, byte aimedAbilityCode, byte hitCount, CastArchetype archetype, bool isPeck)
        {
            Slot = slot;
            AbilityCode = abilityCode;
            AimedAbilityCode = aimedAbilityCode;
            HitCount = hitCount;
            Archetype = archetype;
            IsPeck = isPeck;
        }
    }

    /// <summary>A robbery of this chicken: who did it (<c>ChickenCargo.LastThiefId</c>).</summary>
    public readonly struct StealEvent
    {
        public readonly NetworkBehaviourId Thief;
        public StealEvent(NetworkBehaviourId thief) { Thief = thief; }
    }

    /// <summary>A Thief's marked steal was paid (<c>ThiefLoot.LootTakenEventId</c>): who was robbed and the numbers. Ids and numbers only.</summary>
    public readonly struct LootTakenEvent
    {
        public readonly NetworkBehaviourId Victim;
        /// <summary>The food the steal took from the victim into the Thief's cargo.</summary>
        public readonly float Take;
        /// <summary>The new food the bounty added to the cargo (what fitted).</summary>
        public readonly float Bounty;
        public LootTakenEvent(NetworkBehaviourId victim, float take, float bounty) { Victim = victim; Take = take; Bounty = bounty; }
    }

    /// <summary>A Bully's hit-steal was credited (<c>ChickenHitSteal.HitStealEventId</c>): who was robbed and how much went into the Bully's cargo. Ids and numbers only.</summary>
    public readonly struct HitStealTakenEvent
    {
        public readonly NetworkBehaviourId Victim;
        /// <summary>The food the hit took from the victim into the hitter's cargo.</summary>
        public readonly float Take;
        public HitStealTakenEvent(NetworkBehaviourId victim, float take) { Victim = victim; Take = take; }
    }

    /// <summary>An Enforcer's hit stacked the extra debt on a fresh rival (<c>EnforcerDebts.FreshHitEventId</c>): who. Raised once per victim of the tick. Ids only.</summary>
    public readonly struct FreshHitEvent
    {
        public readonly NetworkBehaviourId Victim;
        public FreshHitEvent(NetworkBehaviourId victim) { Victim = victim; }
    }

    /// <summary>An Enforcer gained a debt on a rival (<c>EnforcerDebts.DebtEventId</c>): who. Raised once per victim of the tick. The count is read from the replicated arrays.</summary>
    public readonly struct DebtGainedEvent
    {
        public readonly NetworkBehaviourId Victim;
        public DebtGainedEvent(NetworkBehaviourId victim) { Victim = victim; }
    }

    /// <summary>An Enforcer's Steal cashed debts (<c>EnforcerDebts.DebtCashEventId</c>): who, and the food the debts added.</summary>
    public readonly struct DebtCashedEvent
    {
        public readonly NetworkBehaviourId Victim;
        public readonly float Bonus;
        public DebtCashedEvent(NetworkBehaviourId victim, float bonus) { Victim = victim; Bonus = bonus; }
    }

    /// <summary>A meaningful change of the food this chicken carries, as <c>ChickenCargo.Render</c> saw it.</summary>
    public readonly struct CargoChangeEvent
    {
        /// <summary>Positive: gained. Negative: lost.</summary>
        public readonly float Delta;
        /// <summary>The frame this peer last credited this chicken a steal (-1: none). A gain observed in that
        /// frame or the next one is that credit, which its listener may present later than an ordinary pickup.</summary>
        public readonly int StealCreditFrame;

        public CargoChangeEvent(float delta, int stealCreditFrame)
        {
            Delta = delta;
            StealCreditFrame = stealCreditFrame;
        }
    }

    /// <summary>
    /// What <see cref="ChickenLocalEvents"/> reads in one observation: the replicated one-shot counters of a chicken
    /// and the fields written beside them. A plain value, so the observer runs in a test with no runner.
    /// </summary>
    public struct ChickenEventSnapshot
    {
        public bool HasAbilities;
        public byte CastEventId;
        public int CastSlot;
        public AbilityBaseSO CastAbility;
        public AbilityBaseSO ChargingAbility;
        public byte CastHitCount;

        public byte KnockbackEventId;
        public byte SelfImpulseEventId;
        public byte JumpEventId;

        public bool HasCargo;
        public byte StealEventId;
        public NetworkBehaviourId Thief;
        public byte DepositEventId;

        /// <summary>The Peck's food-landed counter (BL-206): bumped on the authority at the natural end of the cast.</summary>
        public byte PeckLandedEventId;

        /// <summary>The Peck's cut counter (BL-213): bumped on the authority when a stun, shove, execution or emptied pile ends a running cast.</summary>
        public byte PeckCutEventId;

        /// <summary>The chicken carries a <c>ThiefLoot</c> component (every chicken does, a decoy's copy stays <c>Off</c>; only a Thief's runs).</summary>
        public bool HasLoot;
        /// <summary>The Thief's loot-taken counter (BL-217): bumped on the authority when a marked steal is paid.</summary>
        public byte LootTakenEventId;
        public NetworkBehaviourId LootVictim;
        public float LootTake;
        public float LootBounty;

        /// <summary>The chicken carries a <c>ChickenHitSteal</c> (every chicken does; only a Bully's passive uses it).</summary>
        public bool HasHitSteal;
        /// <summary>The hit-steal counter (BL-226): bumped on the authority when a Bully's hit-steal is credited.</summary>
        public byte HitStealEventId;
        public NetworkBehaviourId HitVictim;
        public float HitTake;

        /// <summary>The chicken carries an <c>EnforcerDebts</c> (every chicken does; only an Enforcer's passive uses it).</summary>
        public bool HasDebts;
        public byte FreshHitEventId;
        public byte DebtEventId;
        public byte DebtCashEventId;
        public EventVictims<NetworkBehaviourId> FreshHitVictims;
        public EventVictims<NetworkBehaviourId> DebtGainedVictims;
        public NetworkBehaviourId DebtCashedVictim;
        public float DebtCashBonus;
    }

    /// <summary>
    /// The ONE local observer of a chicken's replicated one-shot moments (architecture audit 2026-11-12, A12 / D2a).
    /// On every peer it watches the <c>[Networked] byte XEventId</c> counters the state authority bumps, and raises
    /// plain C# events. Presentation (visuals, animation, audio, HUD) subscribes; none keeps a cursor of its own.
    /// </summary>
    /// <remarks>
    /// <b>Gameplay side, on purpose.</b> It references no Visuals, UI or Audio type, so Visuals depends on it and
    /// never the other way round. Reach it through <see cref="ChickenController.LocalEvents"/>.
    /// <para>
    /// <b>Payloads are ids, enums and numbers.</b> Never a localized string, never an <c>AudioClip</c>: a listener
    /// resolves text through <c>UiText</c> / <c>UiKeys</c> and sound through the audio registry, so a language pack
    /// swaps both without touching gameplay.
    /// </para>
    /// <para>
    /// <b>When it observes.</b> <see cref="ChickenController"/> calls <see cref="Observe()"/> once a frame from
    /// <c>Render</c>. A listener that must act at its own point in the frame (a <c>LateUpdate</c> that runs after
    /// other work, a HUD <c>Update</c>) latches the event in its handler, calls <see cref="Observe()"/> at that point
    /// and then consumes its latch: whichever call sees the counter move first raises the event, so the listener
    /// acts in the same frame, at the same point, as when it polled the counter itself. Observing is a few byte
    /// compares and allocates nothing.
    /// </para>
    /// <para>
    /// <b>Local moments too.</b> A moment that gameplay notices in <c>Render</c> from continuous replicated state
    /// (a cargo delta, a zone catching someone, the class model being attached) is raised here by the behaviour
    /// that owns that state (the <c>Raise...</c> methods), so gameplay never calls a presentation type.
    /// </para>
    /// <para>
    /// <b>Baselines.</b> One <see cref="EventEdge"/> per counter (its remarks hold the rules: seed first, fire once
    /// per change, wrap is a change, several bumps fire once). <see cref="Reset"/> on spawn and despawn re-seeds.
    /// </para>
    /// </remarks>
    public sealed class ChickenLocalEvents
    {
        private readonly ChickenController _controller;
        private AbilityController _abilities;
        private ChickenCargo _cargo;
        private ThiefLoot _loot;
        private ChickenHitSteal _hitSteal;
        private EnforcerDebts _debts;
        private bool _siblingsResolved;

        private EventEdge _cast, _knockback, _selfImpulse, _jump, _steal, _deposit, _peckLanded, _peckCut, _lootTaken, _hitStealTaken, _freshHit, _debtGained, _debtCashed;
        private AbilityBaseSO _lastCharging;
        private bool _raising;

        // One list per event instead of a multicast delegate: every subscriber is called on its own, so one that
        // throws is reported and the rest still get the beat (S-1). A raise allocates nothing.
        private readonly ListenerList<Action<CastEvent>> _castListeners = new ListenerList<Action<CastEvent>>();
        private readonly ListenerList<Action> _peckLandedListeners = new ListenerList<Action>();
        private readonly ListenerList<Action> _peckCutListeners = new ListenerList<Action>();
        private readonly ListenerList<Action> _knockbackListeners = new ListenerList<Action>();
        private readonly ListenerList<Action> _selfImpulseListeners = new ListenerList<Action>();
        private readonly ListenerList<Action> _jumpListeners = new ListenerList<Action>();
        private readonly ListenerList<Action<StealEvent>> _stolenListeners = new ListenerList<Action<StealEvent>>();
        private readonly ListenerList<Action> _depositedListeners = new ListenerList<Action>();
        private readonly ListenerList<Action<LootTakenEvent>> _lootTakenListeners = new ListenerList<Action<LootTakenEvent>>();
        private readonly ListenerList<Action<HitStealTakenEvent>> _hitStealTakenListeners = new ListenerList<Action<HitStealTakenEvent>>();
        private readonly ListenerList<Action<FreshHitEvent>> _freshHitListeners = new ListenerList<Action<FreshHitEvent>>();
        private readonly ListenerList<Action<DebtGainedEvent>> _debtGainedListeners = new ListenerList<Action<DebtGainedEvent>>();
        private readonly ListenerList<Action<DebtCashedEvent>> _debtCashedListeners = new ListenerList<Action<DebtCashedEvent>>();
        private readonly ListenerList<Action<CargoChangeEvent>> _cargoChangedListeners = new ListenerList<Action<CargoChangeEvent>>();
        private readonly ListenerList<Action<Vector3>> _attackerNamedListeners = new ListenerList<Action<Vector3>>();
        private readonly ListenerList<Action> _zoneTriggeredListeners = new ListenerList<Action>();
        private readonly ListenerList<Action> _classModelAttachedListeners = new ListenerList<Action>();
        private readonly ListenerList<Action<AbilityCue>> _abilityCueListeners = new ListenerList<Action<AbilityCue>>();

        /// <summary>The ability registry every peer ships (the chicken sets it once injected): what turns the
        /// ability of a cast into the code its event carries, and a code back into the asset for a listener.</summary>
        public AbilityRegistrySO Registry { get; set; }

        /// <summary>The asset a <see cref="CastEvent"/> code names; null for "no ability", an unknown code or no registry.</summary>
        public AbilityBaseSO AbilityOf(byte code) => Registry != null ? Registry.FromCode(code) : null;

        private byte CodeOf(AbilityBaseSO ability) => Registry != null ? Registry.CodeOf(ability) : AbilityRegistrySO.NoAbilityCode;

        /// <summary>Where a throwing listener is reported. The chicken sets it once it has its logger; until then
        /// (and in tests that set none) the report still goes out, through a plain <see cref="UnityLogService"/>
        /// (<see cref="LocalRaise"/>).</summary>
        public ILogService Log { get; set; }

        /// <summary><c>AbilityController.LastCastEventId</c> moved: this chicken cast.</summary>
        public event Action<CastEvent> Cast { add => _castListeners.Add(value); remove => _castListeners.Remove(value); }
        /// <summary><c>ChickenController.KnockbackEventId</c> moved: somebody knocked this chicken back.</summary>
        /// <summary>The Peck's food landed (natural end of the cast), every peer. Pile-side beats read <see cref="LastPeckLandedTime"/>.</summary>
        public event Action PeckLanded { add => _peckLandedListeners.Add(value); remove => _peckLandedListeners.Remove(value); }

        /// <summary><c>Time.unscaledTime</c> of the last observed <see cref="PeckLanded"/>; negative infinity before the first.</summary>
        public float LastPeckLandedTime { get; private set; } = float.NegativeInfinity;

        /// <summary><c>AbilityController.PeckCutEventId</c> moved: a running Peck cast was cut (stun, shove, execution, emptied pile), every peer.
        /// Never raised for a completed cast or for the chicken's own next move.</summary>
        public event Action PeckCut { add => _peckCutListeners.Add(value); remove => _peckCutListeners.Remove(value); }

        public event Action Knockback { add => _knockbackListeners.Add(value); remove => _knockbackListeners.Remove(value); }
        /// <summary><c>ChickenController.SelfImpulseEventId</c> moved: this chicken displaced itself (a dodge, not a hit).</summary>
        public event Action SelfImpulse { add => _selfImpulseListeners.Add(value); remove => _selfImpulseListeners.Remove(value); }
        /// <summary><c>ChickenController.JumpEventId</c> moved: a teleport jump moved this chicken.</summary>
        public event Action Jump { add => _jumpListeners.Add(value); remove => _jumpListeners.Remove(value); }
        /// <summary><c>ChickenCargo.StealEventId</c> moved: this chicken was robbed.</summary>
        public event Action<StealEvent> Stolen { add => _stolenListeners.Add(value); remove => _stolenListeners.Remove(value); }
        /// <summary><c>ChickenCargo.DepositEventId</c> moved: this chicken finished banking its whole load.</summary>
        public event Action Deposited { add => _depositedListeners.Add(value); remove => _depositedListeners.Remove(value); }

        /// <summary><c>ThiefLoot.LootTakenEventId</c> moved: this Thief was paid a marked steal (every peer; slice B decides who sees what).</summary>
        public event Action<LootTakenEvent> LootTaken { add => _lootTakenListeners.Add(value); remove => _lootTakenListeners.Remove(value); }

        /// <summary><c>ChickenHitSteal.HitStealEventId</c> moved: this Bully was credited a hit-steal (every peer; the presenters decide who sees what).</summary>
        public event Action<HitStealTakenEvent> HitStealTaken { add => _hitStealTakenListeners.Add(value); remove => _hitStealTakenListeners.Remove(value); }

        /// <summary><c>EnforcerDebts.FreshHitEventId</c> moved: this Enforcer's hit stacked the extra debt on a fresh rival (once per victim of the tick).</summary>
        public event Action<FreshHitEvent> FreshHit { add => _freshHitListeners.Add(value); remove => _freshHitListeners.Remove(value); }

        /// <summary><c>EnforcerDebts.DebtEventId</c> moved: this Enforcer gained a debt on a rival (once per victim of the tick).</summary>
        public event Action<DebtGainedEvent> DebtGained { add => _debtGainedListeners.Add(value); remove => _debtGainedListeners.Remove(value); }

        /// <summary><c>EnforcerDebts.DebtCashEventId</c> moved: this Enforcer's Steal cashed its debts on a rival.</summary>
        public event Action<DebtCashedEvent> DebtCashed { add => _debtCashedListeners.Add(value); remove => _debtCashedListeners.Remove(value); }

        // ---- Local moments, raised from Render by the gameplay behaviour that owns the state ----

        /// <summary>The carried food changed by a meaningful amount (not the trickle of collecting or depositing).</summary>
        public event Action<CargoChangeEvent> CargoChanged { add => _cargoChangedListeners.Add(value); remove => _cargoChangedListeners.Remove(value); }
        /// <summary>Something that just hit this chicken came from this world position (a zone's centre).</summary>
        public event Action<Vector3> AttackerNamed { add => _attackerNamedListeners.Add(value); remove => _attackerNamedListeners.Remove(value); }
        /// <summary>A zone this chicken placed just caught someone: the caster's confirmation.</summary>
        public event Action ZoneTriggered { add => _zoneTriggeredListeners.Add(value); remove => _zoneTriggeredListeners.Remove(value); }
        /// <summary>The per-class model was parented under this chicken (its renderers exist from now on).</summary>
        public event Action ClassModelAttached { add => _classModelAttachedListeners.Add(value); remove => _classModelAttachedListeners.Remove(value); }

        /// <summary>This chicken's own-player ability cue (cancel, fizzle, cargo full, expire): raised on the peer
        /// that simulates the chicken, never replicated. The listener decides who hears it (<c>OwnSoundRules</c>).</summary>
        public event Action<AbilityCue> AbilityCueRaised { add => _abilityCueListeners.Add(value); remove => _abilityCueListeners.Remove(value); }

        /// <summary>From <c>AbilityController.Render</c>, on the peer whose tick noticed the cue. False when nothing listens.</summary>
        public bool RaiseAbilityCue(AbilityCue cue) =>
            LocalRaise.Invoke(_abilityCueListeners, nameof(AbilityCueRaised), Log, _controller, cue);

        /// <summary>From <c>ChickenCargo.Render</c>, every peer. False when nothing listens (a prefab fault the caller reports).</summary>
        public bool RaiseCargoChanged(float delta, int stealCreditFrame) =>
            LocalRaise.Invoke(_cargoChangedListeners, nameof(CargoChanged), Log, _controller, new CargoChangeEvent(delta, stealCreditFrame));

        /// <summary>From <c>AbilityZone.Render</c>, every peer. False when nothing listens.</summary>
        public bool RaiseAttackerNamed(Vector3 attackerWorldPosition) =>
            LocalRaise.Invoke(_attackerNamedListeners, nameof(AttackerNamed), Log, _controller, attackerWorldPosition);

        /// <summary>From <c>AbilityZone.Render</c>, every peer. False when nothing listens (a prefab fault the caller reports).</summary>
        public bool RaiseZoneTriggered() => LocalRaise.Invoke(_zoneTriggeredListeners, nameof(ZoneTriggered), Log, _controller);

        /// <summary>From <c>ChickenController.Spawned</c>, once the class model is attached. False when nothing listens.</summary>
        public bool RaiseClassModelAttached() => LocalRaise.Invoke(_classModelAttachedListeners, nameof(ClassModelAttached), Log, _controller);

        /// <param name="controller">The chicken observed; null only in tests, which feed snapshots.</param>
        public ChickenLocalEvents(ChickenController controller = null) { _controller = controller; }

        /// <summary>Reads this chicken's replicated counters and raises an event for each one that moved. Safe to
        /// call from any presentation code, any number of times a frame; a no-op until the object is live.</summary>
        public void Observe()
        {
            if (_controller == null) return;
            var obj = _controller.Object;
            if (obj == null || !obj.IsValid) return;

            if (!_siblingsResolved)
            {
                _siblingsResolved = true;
                _abilities = _controller.GetComponent<AbilityController>();
                _cargo = _controller.GetComponent<ChickenCargo>();   // a decoy has none
                _loot = _controller.GetComponent<ThiefLoot>();
                _hitSteal = _controller.GetComponent<ChickenHitSteal>();
                _debts = _controller.GetComponent<EnforcerDebts>();
            }

            var s = new ChickenEventSnapshot
            {
                KnockbackEventId = _controller.KnockbackEventId,
                SelfImpulseEventId = _controller.SelfImpulseEventId,
                JumpEventId = _controller.JumpEventId,
            };
            if (_abilities != null)
            {
                s.HasAbilities = true;
                s.CastEventId = _abilities.LastCastEventId;
                s.ChargingAbility = _abilities.ChargingAbility;
                s.PeckLandedEventId = _abilities.PeckLandedEventId;
                s.PeckCutEventId = _abilities.PeckCutEventId;
                if (_cast.WouldFire(s.CastEventId))
                {
                    s.CastSlot = _abilities.LastCastSlot;
                    s.CastAbility = _abilities.LastCastAbility;
                    s.CastHitCount = _abilities.LastCastHitCount;
                }
            }
            if (_cargo != null)
            {
                s.HasCargo = true;
                s.StealEventId = _cargo.StealEventId;
                if (_steal.WouldFire(s.StealEventId)) s.Thief = _cargo.LastThiefId;
                s.DepositEventId = _cargo.DepositEventId;
            }
            if (_loot != null)
            {
                s.HasLoot = true;
                s.LootTakenEventId = _loot.LootTakenEventId;
                if (_lootTaken.WouldFire(s.LootTakenEventId))
                {
                    s.LootVictim = _loot.LastLootVictim;
                    s.LootTake = _loot.LastLootTake;
                    s.LootBounty = _loot.LastLootBounty;
                }
            }
            if (_hitSteal != null)
            {
                s.HasHitSteal = true;
                s.HitStealEventId = _hitSteal.HitStealEventId;
                if (_hitStealTaken.WouldFire(s.HitStealEventId))
                {
                    s.HitVictim = _hitSteal.LastHitVictim;
                    s.HitTake = _hitSteal.LastHitTake;
                }
            }
            if (_debts != null)
            {
                s.HasDebts = true;
                s.FreshHitEventId = _debts.FreshHitEventId;
                s.DebtEventId = _debts.DebtEventId;
                s.DebtCashEventId = _debts.DebtCashEventId;
                if (_freshHit.WouldFire(s.FreshHitEventId)) s.FreshHitVictims = _debts.FreshHitVictimsNow();
                if (_debtGained.WouldFire(s.DebtEventId)) s.DebtGainedVictims = _debts.DebtGainedVictimsNow();
                if (_debtCashed.WouldFire(s.DebtCashEventId))
                {
                    s.DebtCashedVictim = _debts.DebtCashedVictim;
                    s.DebtCashBonus = _debts.LastCashBonus;
                }
            }
            Observe(in s);
        }

        /// <summary>The observation itself, over a plain snapshot (what <see cref="Observe()"/> builds from the live object).</summary>
        public void Observe(in ChickenEventSnapshot s)
        {
            // A listener that asks for an observation from inside a callback gets the pass already running.
            if (_raising) return;
            _raising = true;
            try
            {
                if (s.HasAbilities)
                {
                    if (s.ChargingAbility != null) _lastCharging = s.ChargingAbility;
                    if (_cast.Observe(s.CastEventId))
                    {
                        // The payload is ids only (S-5): the assets are read here, on the gameplay side, for their code,
                        // archetype and peck flag, and never travel with the event.
                        var aimed = s.CastAbility != null ? s.CastAbility : _lastCharging;
                        LocalRaise.Invoke(_castListeners, nameof(Cast), Log, _controller,
                            new CastEvent(s.CastSlot, CodeOf(s.CastAbility), CodeOf(aimed), s.CastHitCount,
                                aimed != null ? aimed.CastMotion : CastArchetype.None, aimed.Is(AbilityJob.Peck)));
                    }
                    if (_peckLanded.Observe(s.PeckLandedEventId))
                    {
                        LastPeckLandedTime = Time.unscaledTime;
                        LocalRaise.Invoke(_peckLandedListeners, nameof(PeckLanded), Log, _controller);
                    }
                    if (_peckCut.Observe(s.PeckCutEventId)) LocalRaise.Invoke(_peckCutListeners, nameof(PeckCut), Log, _controller);
                }

                if (_knockback.Observe(s.KnockbackEventId)) LocalRaise.Invoke(_knockbackListeners, nameof(Knockback), Log, _controller);
                if (_selfImpulse.Observe(s.SelfImpulseEventId)) LocalRaise.Invoke(_selfImpulseListeners, nameof(SelfImpulse), Log, _controller);
                if (_jump.Observe(s.JumpEventId)) LocalRaise.Invoke(_jumpListeners, nameof(Jump), Log, _controller);

                if (s.HasCargo)
                {
                    if (_steal.Observe(s.StealEventId)) LocalRaise.Invoke(_stolenListeners, nameof(Stolen), Log, _controller, new StealEvent(s.Thief));
                    if (_deposit.Observe(s.DepositEventId)) LocalRaise.Invoke(_depositedListeners, nameof(Deposited), Log, _controller);
                }

                if (s.HasLoot && _lootTaken.Observe(s.LootTakenEventId))
                    LocalRaise.Invoke(_lootTakenListeners, nameof(LootTaken), Log, _controller, new LootTakenEvent(s.LootVictim, s.LootTake, s.LootBounty));

                if (s.HasHitSteal && _hitStealTaken.Observe(s.HitStealEventId))
                    LocalRaise.Invoke(_hitStealTakenListeners, nameof(HitStealTaken), Log, _controller, new HitStealTakenEvent(s.HitVictim, s.HitTake));

                if (s.HasDebts)
                {
                    if (_freshHit.Observe(s.FreshHitEventId))
                        for (int i = 0; i < s.FreshHitVictims.Count; i++)
                            LocalRaise.Invoke(_freshHitListeners, nameof(FreshHit), Log, _controller, new FreshHitEvent(s.FreshHitVictims[i]));
                    if (_debtGained.Observe(s.DebtEventId))
                        for (int i = 0; i < s.DebtGainedVictims.Count; i++)
                            LocalRaise.Invoke(_debtGainedListeners, nameof(DebtGained), Log, _controller, new DebtGainedEvent(s.DebtGainedVictims[i]));
                    if (_debtCashed.Observe(s.DebtCashEventId))
                        LocalRaise.Invoke(_debtCashedListeners, nameof(DebtCashed), Log, _controller, new DebtCashedEvent(s.DebtCashedVictim, s.DebtCashBonus));
                }
            }
            finally
            {
                _raising = false;
            }
        }

        /// <summary>Forgets every baseline (spawn, despawn, pool reuse): the next observation seeds and fires nothing.
        /// Subscriptions are the listeners' to pair; they are not touched.</summary>
        public void Reset()
        {
            _cast.Reset();
            _knockback.Reset();
            _selfImpulse.Reset();
            _jump.Reset();
            _steal.Reset();
            _deposit.Reset();
            _peckLanded.Reset();
            _peckCut.Reset();
            _lootTaken.Reset();
            _hitStealTaken.Reset();
            _freshHit.Reset();
            _debtGained.Reset();
            _debtCashed.Reset();
            LastPeckLandedTime = float.NegativeInfinity;
            _lastCharging = null;
            _siblingsResolved = false;
            _abilities = null;
            _cargo = null;
            _loot = null;
            _hitSteal = null;
            _debts = null;
        }
    }
}
