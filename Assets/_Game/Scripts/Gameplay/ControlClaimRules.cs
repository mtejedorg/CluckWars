using System.Collections.Generic;
using CluckWars.Abilities;
using UnityEngine;

namespace CluckWars.Gameplay
{
    /// <summary>The three timed control effects a chicken can send another chicken's authority.</summary>
    public enum ControlKind : byte
    {
        None = 0,
        Stun = 1,   // ChickenController.RPC_ApplyStun
        Root = 2,   // ChickenController.RPC_ApplyRoot
        Slow = 3,   // ChickenController.RPC_ApplyAbilitySlow
    }

    /// <summary>
    /// The control effect an ability sends to its victims, as authored: kind, duration (before the
    /// victim's passive shortens it) and, for a slow, the speed multiplier. Declared by the ability
    /// (<see cref="AbilityBaseSO.EmittedControl"/>), read by <see cref="ControlClaimRules"/>.
    /// </summary>
    public readonly struct ControlEmission
    {
        public static readonly ControlEmission None = default;

        public readonly ControlKind Kind;
        public readonly float Seconds;
        public readonly float SlowFactor;

        public ControlEmission(ControlKind kind, float seconds, float slowFactor = 1f)
        {
            Kind = kind;
            Seconds = seconds;
            SlowFactor = slowFactor;
        }

        public static ControlEmission Stun(float seconds) => new ControlEmission(ControlKind.Stun, seconds);
        public static ControlEmission Root(float seconds) => new ControlEmission(ControlKind.Root, seconds);
        public static ControlEmission Slow(float seconds, float factor) => new ControlEmission(ControlKind.Slow, seconds, factor);
    }

    /// <summary>
    /// Receiver-side rules for <c>ChickenController.RPC_ApplyStun</c>, <c>RPC_ApplyRoot</c> and
    /// <c>RPC_ApplyAbilitySlow</c> (F4, decisions 2026-10-22). Pure and Fusion-free, like
    /// <see cref="ExecuteRules"/> and <see cref="StealRules"/>: the controller gathers the facts and
    /// this class decides, so EditMode can exercise every branch.
    /// </summary>
    /// <remarks>
    /// All three RPCs are <c>RpcSources.All</c>; before F4 they took neither a sender nor a source,
    /// so any peer could stun, root or slow any chicken for any time. Every call now names the
    /// casting chicken, and a claim is honoured only when ALL of these hold:
    /// <list type="bullet">
    /// <item>the sender speaks for that chicken (local invoke: it is simulated here; off the wire:
    /// the sender is its state authority, which for a bot is the master) and it is neither the
    /// victim nor a Doppelganger decoy;</item>
    /// <item>the duration (and, for a slow, the factor) is inside the ceiling the shipped ability
    /// pool can produce for that effect (<see cref="CeilingFor"/>);</item>
    /// <item>the caster is within the longest reach of any ability in the pool that produces the
    /// effect, plus drift and slack — or, for a root only, the victim stands inside a Root Egg zone
    /// owned by the caster (a placed egg acts while its owner is elsewhere).</item>
    /// </list>
    /// <para>
    /// <b>Pool-wide bounds, not the caster's own loadout.</b> Same choice as
    /// <see cref="StealRules.MaxSingleSteal"/>: a remote chicken's slots are replicated by its own
    /// peer (<c>AbilityController.LoadoutCodes</c>), which makes them a claim rather than a fact,
    /// and class legality changes for balance reasons, so the bound is the worst case
    /// across the whole registry. A forged call from across the arena, a 10 s stun or a 0.1 slow
    /// is still refused.
    /// </para>
    /// <para>
    /// <b>Trust model.</b> As CW-230 (<see cref="ExecuteRules.HasMarkEvidence"/>): Shared Mode
    /// trusts each state authority over its own objects, so a peer can still send in-bounds
    /// control from its own chicken without having pressed anything. What is closed is control
    /// from peers that do not own the named caster, and control no shipped ability could produce.
    /// </para>
    /// </remarks>
    public static class ControlClaimRules
    {
        /// <summary>Extra planar slack on the range check, on top of the drift margin. The execute's slack, for the same reasons.</summary>
        public const float RangeSlackMeters = ExecuteRules.RangeSlackMeters;

        /// <summary>Tolerance on the authored duration and factor ceilings (float round trip through the wire).</summary>
        public const float Epsilon = 1e-4f;

        /// <summary>The largest effect of one kind the pool can produce, and the furthest it can reach.</summary>
        public readonly struct Ceiling
        {
            /// <summary>The pool was available. False skips the magnitude and range checks (the caller logs it as an Error).</summary>
            public readonly bool Known;
            /// <summary>Longest authored duration, times the pool's strongest outgoing-control passive for stun and slow (<see cref="MaxOutgoingControlMultiplier"/>). 0 when nothing in the pool produces the effect: every claim is then refused.</summary>
            public readonly float MaxSeconds;
            /// <summary>Strongest authored slow factor (smallest multiplier); 1 for stun/root.</summary>
            public readonly float MinSlowFactor;
            /// <summary>Furthest a producing ability's caster can be from its victim when the effect is sent.</summary>
            public readonly float MaxReach;
            /// <summary>Root only: the largest radius a zone-placing root ability authors (Root Egg's EggRadius). 0 = no zone can vouch.</summary>
            public readonly float MaxZoneRadius;
            /// <summary>Root only: how far ahead of its caster such a zone is placed (Root Egg: 0, at the feet).</summary>
            public readonly float MaxZonePlacement;
            /// <summary>Root only: the longest such a zone lives (Root Egg's EggLifetime). 0 = no zone can vouch.</summary>
            public readonly float MaxZoneLifetime;
            /// <summary>Knockback only: the strongest impulse any ability in the pool declares
            /// (<see cref="AbilityBaseSO.EmittedKnockback"/>). 0 when nothing in the pool shoves: every knockback is then refused.</summary>
            public readonly float MaxImpulse;

            public Ceiling(bool known, float maxSeconds, float minSlowFactor, float maxReach,
                float maxZoneRadius = 0f, float maxZonePlacement = 0f, float maxZoneLifetime = 0f, float maxImpulse = 0f)
            {
                MaxImpulse = maxImpulse;
                Known = known;
                MaxSeconds = maxSeconds;
                MinSlowFactor = minSlowFactor;
                MaxReach = maxReach;
                MaxZoneRadius = maxZoneRadius;
                MaxZonePlacement = maxZonePlacement;
                MaxZoneLifetime = maxZoneLifetime;
            }

            public static readonly Ceiling Unknown = new Ceiling(false, 0f, 1f, 0f);
        }

        /// <summary>
        /// The ceiling for <paramref name="kind"/> over <paramref name="pool"/> (the registry's
        /// <c>All</c>). <see cref="Ceiling.Unknown"/> for a null pool.
        /// </summary>
        public static Ceiling CeilingFor(IEnumerable<AbilityBaseSO> pool, ControlKind kind)
        {
            if (pool == null) return Ceiling.Unknown;

            float maxSeconds = 0f, minFactor = 1f, maxReach = 0f, zoneRadius = 0f, zonePlacement = 0f, zoneLifetime = 0f;
            foreach (var ability in pool)
            {
                if (ability == null) continue;
                var e = ability.EmittedControl;
                if (e.Kind != kind || !(e.Seconds > 0f)) continue;
                maxSeconds = Mathf.Max(maxSeconds, e.Seconds);
                if (kind == ControlKind.Slow) minFactor = Mathf.Min(minFactor, e.SlowFactor);
                maxReach = Mathf.Max(maxReach, Reach(ability));
                if (kind == ControlKind.Root && ability.PlacesZone)
                {
                    // The zone's footprint as the ability authors it (Root Egg: ForwardCircle, EggRadius, offset 0).
                    zoneRadius = Mathf.Max(zoneRadius, ability.AimRadius);
                    zonePlacement = Mathf.Max(zonePlacement, ability.AimForwardOffset);
                    // How long such a zone can live, from the ability's own area spec (WP3). A zone ability that
                    // declares no spec contributes 0 and so can never vouch: refused, not trusted forever.
                    if (ability.TryGetAreaEffect(out var area) && area.Effect == ZoneEffect.Root)
                        zoneLifetime = Mathf.Max(zoneLifetime, area.Lifetime);
                }
            }
            if (kind == ControlKind.Slow && maxReach > 0f) maxReach += SlowReachHeadroomMeters;
            if (IsLengthenedByCasterPassive(kind)) maxSeconds *= MaxOutgoingControlMultiplier(pool);
            return new Ceiling(true, maxSeconds, minFactor, maxReach, zoneRadius, zonePlacement, zoneLifetime);
        }

        /// <summary>
        /// The bound for a knockback (<see cref="EvaluateKnockback"/>): the furthest ANY ability in
        /// <paramref name="pool"/> reaches, since the effect a knockback rides can be a stun or a steal, and the
        /// strongest impulse any ability declares (<see cref="AbilityBaseSO.EmittedKnockback"/>). The reach is never
        /// tighter than the stun or steal bound, so an honest pair is never split by range; a knockback carries no
        /// duration. <see cref="Ceiling.Unknown"/> for a null pool (sender check only).
        /// </summary>
        public static Ceiling KnockbackCeiling(IEnumerable<AbilityBaseSO> pool)
        {
            if (pool == null) return Ceiling.Unknown;
            float maxReach = 0f, maxImpulse = 0f;
            foreach (var ability in pool)
            {
                maxReach = Mathf.Max(maxReach, Reach(ability));
                if (ability != null) maxImpulse = Mathf.Max(maxImpulse, ability.EmittedKnockback);
            }
            return new Ceiling(true, 0f, 1f, maxReach, maxImpulse: maxImpulse);
        }

        /// <summary>Relative tolerance on the impulse ceiling: the sender multiplies a normalized direction by the
        /// authored strength, so the magnitude that arrives is the strength to within float rounding.</summary>
        public const float ImpulseTolerance = 1e-3f;

        /// <summary>
        /// True for a finite impulse no stronger than the pool's strongest declared knockback. With an unknown
        /// ceiling only finiteness is required. Passive scaling happens on the victim after this check
        /// (<c>ChickenController.ApplyKnockback</c>), so the wire value is always the authored strength.
        /// </summary>
        public static bool IsPlausibleImpulse(Vector3 impulse, in Ceiling ceiling)
        {
            float sqr = impulse.sqrMagnitude;
            if (float.IsNaN(sqr) || float.IsInfinity(sqr)) return false;
            if (!ceiling.Known) return true;
            float max = ceiling.MaxImpulse * (1f + ImpulseTolerance) + Epsilon;
            return sqr <= max * max;
        }

        /// <summary>
        /// The largest <see cref="PassiveAbilitySO.OutgoingControlMultiplier"/> any passive in <paramref name="pool"/>
        /// declares (Relentless 1.3), never below 1. Stuns and slows are sent already lengthened by the CASTER's passive
        /// (<c>AbilityBaseSO.ResolveOutgoingControlSeconds</c>) and the victim's peer does not know a remote caster's
        /// passive, so the stun and slow duration ceilings are the authored maximum times this pool-wide worst case.
        /// Derived from the shipped data, like <see cref="StealRules.MaxSingleSteal"/>'s steal multiplier. Roots are
        /// not lengthened by any passive, so their ceiling (and the Root Egg zone's lifetime evidence) does not move.
        /// </summary>
        public static float MaxOutgoingControlMultiplier(IEnumerable<AbilityBaseSO> pool)
        {
            // (the per-caster form is OutgoingSeconds below)
            float max = 1f;
            if (pool == null) return max;
            foreach (var ability in pool)
                if (ability is PassiveAbilitySO passive)
                    max = Mathf.Max(max, passive.OutgoingControlMultiplier);
            return max;
        }

        /// <summary>
        /// Does the CASTER's passive lengthen this kind of control (<see cref="PassiveAbilitySO.OutgoingControlMultiplier"/>)?
        /// Stuns and slows, never roots. One predicate for the sender (<see cref="OutgoingSeconds"/>) and for the
        /// receiver's ceiling (<see cref="CeilingFor"/>), so the two cannot disagree.
        /// </summary>
        public static bool IsLengthenedByCasterPassive(ControlKind kind) => kind == ControlKind.Stun || kind == ControlKind.Slow;

        /// <summary>
        /// The seconds a caster with <paramref name="casterPassive"/> actually sends for <paramref name="emission"/>:
        /// the authored duration, times the caster's outgoing-control factor for a stun or a slow (Relentless), as
        /// authored for a root. The only place the factor is applied to a sent effect
        /// (<c>ChickenController.SendControl</c>), so a new ability cannot forget it.
        /// </summary>
        public static float OutgoingSeconds(in ControlEmission emission, PassiveAbilitySO casterPassive) =>
            IsLengthenedByCasterPassive(emission.Kind)
                ? AbilityBaseSO.ResolveOutgoingControlSeconds(emission.Seconds, casterPassive)
                : emission.Seconds;

        // ---- Root-zone evidence (security review 2026-10-22, hardened in WP3) ---------------
        //
        // A zone is replicated state its own authority wrote, so the victim must not take its geometry on
        // faith: an attacker-authored zone could claim any radius or stand anywhere. The victim accepts a zone
        // as evidence only when (1) the zone's state authority is the claimed caster's, (2) its owner and
        // authority are still the ones this peer snapshotted when it first saw the zone, (3) this peer resolved
        // the caster at that moment, (4) its centre is within the authored placement of where the caster stood
        // then, (5) the zone is not older, measured locally, than the pool's longest zone lifetime plus the
        // latency cap, and (6) its radius is clamped to the largest radius the pool authors.
        //
        // Trade-off of (3), accepted: a peer that first sees a zone before it can resolve the caster (a caster
        // still in flight) gets no evidence from that zone, so a root it sends from out of direct reach is refused
        // there once and logged ("rejected RPC_ApplyRoot ... OutOfRange"). The old fallback anchored on the
        // caster's CURRENT position plus drift over the zone's whole age, which an attacker could stretch across
        // most of the arena over an 8 s egg - against every peer.
        //
        // Late joiner (qa W1, bounded by the security review): a peer that joined after the egg was placed first
        // sees it up to a lifetime late, so where the caster stands at that moment is not where it laid the egg.
        // Only for a zone that was part of THIS peer's initial snapshot (its local Spawned tick <= its own join
        // tick: LocalJoinClock, never replicated), the caster may have drifted over the zone's claimed age =
        // MaxZoneLifetime - the networked timer's remaining time, clamped to [0, MaxZoneLifetime]. The age is
        // attacker-writable, so (a) the drift it buys is capped at LateJoinDriftCapMeters whatever the age, and
        // (b) the same age is spent from the vouching window (rule 5 counts claimed age + local age). Zones spawned
        // after the join, and every peer that was already in the match, never get the extension.

        /// <summary>What the victim's peer knows about one Root zone (live, or recorded at its despawn).</summary>
        public struct RootZoneEvidence
        {
            /// <summary>The zone's state authority equals the claimed caster's.</summary>
            public bool SameAuthorityAsCaster;
            /// <summary>The zone's owner or state authority changed after this peer snapshotted them: the evidence is void.</summary>
            public bool IdentityChanged;
            public Vector3 Center;
            /// <summary>The zone's own (replicated, untrusted) radius; clamped before use.</summary>
            public float Radius;
            /// <summary>The caster was resolvable when this peer first saw the zone (its Spawned here). False = no evidence.</summary>
            public bool HasCasterAtSpawn;
            public Vector3 CasterAtSpawn;
            /// <summary>How far the caster may have moved between placing the zone and this peer seeing it.</summary>
            public float SpawnDrift;
            /// <summary>Real seconds since this peer first saw the zone (local clock, never replicated).</summary>
            public float SecondsSinceSeen;
            /// <summary>The zone was part of this peer's initial snapshot (local Spawned tick &lt;= join tick; local fact).</summary>
            public bool InJoinSnapshot;
            /// <summary>The zone's networked lifetime timer remaining when this peer first saw it (attacker-writable; NaN/negative = unknown).</summary>
            public float RemainingAtFirstSight;
            /// <summary>The caster's drift speed (m/s) when this peer first saw the zone; prices the late-joiner extension.</summary>
            public float CasterDriftSpeed;
        }

        /// <summary>
        /// Hard cap on the late-joiner drift allowance (security review of qa W1), whatever age the zone's timer claims.
        /// 12 m is one second of the fastest authored chicken (Speedy MoveSpeed 12.15 m/s, the same speed the drift
        /// margins are priced at) and about a quarter of the 51 m arena: a pre-join egg whose caster has walked further
        /// than that is refused once on the joiner (logged), and no forged timer can make a zone credible more than
        /// 12 m + Root Egg's placement reach (0, at the feet) + <see cref="RangeSlackMeters"/> + spawn drift from where
        /// its owner stood when the joiner arrived.
        /// </summary>
        public const float LateJoinDriftCapMeters = 12f;

        /// <summary>
        /// Seconds the zone had already lived when this peer first saw it, as far as this peer may believe: 0 unless it
        /// was in this peer's initial snapshot; then <c>MaxZoneLifetime - RemainingAtFirstSight</c>, clamped to
        /// [0, MaxZoneLifetime]. An unknown remaining time (NaN, negative) claims the whole lifetime; such a zone is
        /// also refused outright by <see cref="IsCredibleZoneCenter"/> (fail closed).
        /// <para>Residual, accepted: a zone authority that placed an egg before a peer joined can claim it is older than it
        /// is; that buys at most <see cref="LateJoinDriftCapMeters"/> of allowance (<see cref="LateJoinDrift"/>) and is
        /// spent from the same vouching window (at most MaxZoneLifetime + latency in total).</para>
        /// </summary>
        public static float AgeAtFirstSight(in RootZoneEvidence z, in Ceiling c)
        {
            if (!z.InJoinSnapshot || !(c.MaxZoneLifetime > 0f)) return 0f;
            float remaining = z.RemainingAtFirstSight >= 0f ? z.RemainingAtFirstSight : 0f;   // NaN reads as 0
            return Mathf.Clamp(c.MaxZoneLifetime - remaining, 0f, c.MaxZoneLifetime);
        }

        /// <summary>The extra centre allowance a late joiner grants: caster drift over the claimed age, at most <see cref="LateJoinDriftCapMeters"/>.</summary>
        public static float LateJoinDrift(in RootZoneEvidence z, in Ceiling c) =>
            Mathf.Min(LateJoinDriftCapMeters, Mathf.Max(0f, z.CasterDriftSpeed) * AgeAtFirstSight(z, c));

        /// <summary>The evidence identity check of one Render (qa W2): what to do with the snapshot.</summary>
        public enum IdentityObservation : byte
        {
            Unchanged = 0,
            /// <summary>The snapshot had no authority yet (None when first seen) and it is valid now: capture it, once.</summary>
            CaptureAuthority = 1,
            /// <summary>The owner, or an already captured authority, differs: the evidence is void for good.</summary>
            Changed = 2,
        }

        /// <summary>
        /// Owner and authority are snapshotted once. A stored authority of None means "not captured yet", never
        /// "changed": it is captured on the first frame the zone has a valid one. Until then the evidence cannot vouch
        /// (None never equals the caster's authority).
        /// </summary>
        public static IdentityObservation ObserveIdentity(bool sameOwner, bool snapshotAuthorityKnown, bool authorityKnown, bool sameAuthority)
        {
            if (!sameOwner) return IdentityObservation.Changed;
            if (!snapshotAuthorityKnown) return authorityKnown ? IdentityObservation.CaptureAuthority : IdentityObservation.Unchanged;
            return sameAuthority ? IdentityObservation.Unchanged : IdentityObservation.Changed;
        }

        /// <summary>
        /// The zone centre is where the caster could have placed it: within the pool's authored placement
        /// (+ <see cref="RangeSlackMeters"/>) of the caster's position when this peer first saw the zone, plus the
        /// drift over that observation delay. False when the caster was not resolved then: there is no anchor
        /// to check against, so the zone is not evidence.
        /// </summary>
        public static bool IsCredibleZoneCenter(in RootZoneEvidence z, in Ceiling c)
        {
            if (!z.HasCasterAtSpawn) return false;
            // Seen at join with no readable timer: its age is unknown, so no drift can be priced - not evidence.
            if (z.InJoinSnapshot && !(z.RemainingAtFirstSight >= 0f)) return false;
            float allowance = Mathf.Max(0f, z.SpawnDrift) + LateJoinDrift(z, c);
            return IsInsideZone(z.CasterAtSpawn, Mathf.Max(0f, c.MaxZonePlacement) + RangeSlackMeters + allowance, z.Center, 0f);
        }

        /// <summary>
        /// The zone is still inside its authored life as this peer counts it: its age at first sight
        /// (<see cref="AgeAtFirstSight"/>, 0 unless in this peer's initial snapshot) plus the local seconds since, at
        /// most the pool's longest zone lifetime plus <see cref="ExecuteRules.MaxLatencySeconds"/>. NaN and negative
        /// ages fail.
        /// </summary>
        public static bool IsWithinZoneLifetime(in RootZoneEvidence z, in Ceiling c) =>
            c.MaxZoneLifetime > 0f && z.SecondsSinceSeen >= 0f &&
            AgeAtFirstSight(z, c) + z.SecondsSinceSeen <= c.MaxZoneLifetime + ExecuteRules.MaxLatencySeconds;

        /// <summary>
        /// True when <paramref name="z"/> may vouch for a root on a victim at <paramref name="victim"/>: same and
        /// unchanged authority/owner, a caster anchor seen at spawn, a credible centre, inside its authored life, and
        /// the victim inside the radius clamped to <see cref="Ceiling.MaxZoneRadius"/> (+ <paramref name="margin"/>).
        /// False with no known ceiling.
        /// </summary>
        /// <summary>
        /// A recent-position sample may vouch for a zone only if it was recorded at or after this peer first saw the
        /// zone. A sample from before is the claimant's position at a time the evidence did not exist here, which a
        /// forged zone (spawned a moment ago, centred where the victim just was) must not be able to retro-justify.
        /// </summary>
        public static bool SampleCountsForZone(float sampleTime, float zoneFirstSeenAt) => sampleTime >= zoneFirstSeenAt;

        /// <summary>
        /// What a caster's Root zones say about one claim. A claim that a zone vouched for is walled off unless at least one
        /// VOUCHING zone is on the victim's side of every base wall; a zone that does not vouch has no say at all.
        /// </summary>
        public struct RootZoneScan
        {
            public bool Vouched;
            public bool Unwalled;

            /// <summary>Vouched for, and every zone that did stands across a wall: a legal no-op, never a rejection.</summary>
            public bool Walled => Vouched && !Unwalled;

            public void Merge(in RootZoneScan other)
            {
                Vouched |= other.Vouched;
                Unwalled |= other.Unwalled;
            }
        }

        /// <summary>The one gate a zone passes to count in a <see cref="RootZoneScan"/>: the sample rule and <see cref="RootZoneVouches"/>.</summary>
        /// <param name="sampleCounts"><see cref="SampleCountsForZone"/> for this zone.</param>
        /// <param name="walled">A base wall stands between the zone's centre and the sampled position, or where the victim stands now.</param>
        public static void AddRootZone(ref RootZoneScan scan, in RootZoneEvidence z, bool sampleCounts, Vector3 victim,
            float margin, in Ceiling c, bool walled)
        {
            if (!sampleCounts || !RootZoneVouches(z, victim, margin, c)) return;
            scan.Vouched = true;
            if (!walled) scan.Unwalled = true;
        }

        public static bool RootZoneVouches(in RootZoneEvidence z, Vector3 victim, float margin, in Ceiling c)
        {
            if (!c.Known || !(c.MaxZoneRadius > 0f) || !z.SameAuthorityAsCaster || z.IdentityChanged) return false;
            if (!IsWithinZoneLifetime(z, c)) return false;
            if (!IsCredibleZoneCenter(z, c)) return false;
            float radius = z.Radius > 0f ? Mathf.Min(z.Radius, c.MaxZoneRadius) : 0f;   // NaN reads as 0
            return IsInsideZone(z.Center, radius, victim, margin);
        }

        /// <summary>
        /// Extra reach on the timed-slow bound only (qa W3, 2026-10-22). Dust Kick is the only slow emitter and the
        /// Stun/Root bounds get incidental headroom from a longer-reaching emitter (Belly Flop's jump), the slow bound
        /// none: a kick at the very edge of its 4.5 m rear arc sat on the bound. Its caster is a FLEEING Speedy,
        /// often under Speed Burst (x1.5 on 12.15 m/s), and the drift margin reads <c>ChickenCargo.DriftSpeed</c> =
        /// base MoveSpeed + knockback, which cannot see an authority-local speed buff on a remote caster. The buff's
        /// extra 6.1 m/s over the floored latency plus two ticks (0.15 + 0.0625 s) is 1.3 m; 1.5 m covers it.
        /// Not added to stun or root, and no other bound moves.
        /// </summary>
        public const float SlowReachHeadroomMeters = 1.5f;

        /// <summary>
        /// How far apart <paramref name="ability"/>'s caster and victim can be when its control
        /// effect is sent: the aim shape's total forward reach, plus the longest jump of its tier
        /// for an ability that jumps.
        /// </summary>
        /// <remarks>
        /// The jump allowance is added for EVERY jumping ability, not only the ones that resolve
        /// before their jump (<see cref="StealRules.Reach"/>'s rule). Belly Flop stuns at its
        /// landing, which is right where the caster is on its own peer, but the victim's peer may
        /// still hold the take-off pose when the RPC lands (an RPC can overtake the state of the
        /// tick it was sent in). A conservative superset, like every bound here.
        /// </remarks>
        public static float Reach(AbilityBaseSO ability)
        {
            if (ability == null) return 0f;
            float shape = Mathf.Max(0f, ability.AimRadius) + Mathf.Max(0f, ability.AimForwardOffset);
            return shape + (ability.JumpTier != JumpLengthTier.None ? StealRules.MaxJumpTravel(ability.JumpTier) : 0f);
        }

        /// <summary>Furthest a caster may be from its victim: the pool's reach, the slack and the drift margin.</summary>
        public static float MaxDistance(float maxReach, float driftMargin) =>
            Mathf.Max(0f, maxReach) + RangeSlackMeters + Mathf.Max(0f, driftMargin);

        /// <summary>True for a finite duration in (0, ceiling]. With an unknown ceiling only (0, +inf) is required.</summary>
        public static bool IsPlausibleSeconds(float seconds, in Ceiling ceiling) =>
            seconds > 0f && !float.IsInfinity(seconds) &&
            (!ceiling.Known || seconds <= ceiling.MaxSeconds + Epsilon);

        /// <summary>True for a slow factor in [strongest authored, 1). With an unknown ceiling only (0, 1) is required.</summary>
        public static bool IsPlausibleSlowFactor(float factor, in Ceiling ceiling) =>
            factor > 0f && factor < 1f &&
            (!ceiling.Known || factor >= ceiling.MinSlowFactor - Epsilon);

        /// <summary>Planar (XZ) containment of <paramref name="point"/> in a zone of <paramref name="radius"/>, plus <paramref name="margin"/>.</summary>
        public static bool IsInsideZone(Vector3 center, float radius, Vector3 point, float margin)
        {
            float limit = Mathf.Max(0f, radius) + Mathf.Max(0f, margin);
            float dx = center.x - point.x, dz = center.z - point.z;
            return dx * dx + dz * dz <= limit * limit;
        }

        public enum Verdict
        {
            Accepted,
            ImplausibleDuration,
            ImplausibleFactor,
            CasterUnresolved,
            SelfApplied,
            DecoyCaster,
            NotAttributable,
            OutOfRange,
            /// <summary>Knockback only: stronger than any ability in the pool shoves, or not a finite vector.</summary>
            ImplausibleImpulse,
        }

        /// <summary>The facts the victim's authority can establish about a control claim.</summary>
        public struct Claim
        {
            public ControlKind Kind;
            public float Seconds;
            /// <summary>Slow only; ignored for stun and root.</summary>
            public float SlowFactor;
            public bool CasterResolved;
            public bool CasterIsVictim;
            public bool CasterIsDecoy;
            /// <summary>Local invoke: the caster is simulated here. Off the wire: the sender is its state authority.</summary>
            public bool SenderSpeaksForCaster;
            public float PlanarDistance;
            /// <summary>Drift of both chickens over the sender's latency plus two ticks.</summary>
            public float RangeMargin;
            /// <summary>Root only: the victim stands inside a live (or just despawned) Root Egg owned by the caster.</summary>
            public bool InsideCastersRootZone;
        }

        /// <summary>
        /// The raw facts the victim's authority reads from the Runner, the resolved caster and the <c>RpcInfo</c> to judge a
        /// claim (BL-161): plain values, so <see cref="BuildClaim"/> runs in EditMode exactly as in the match.
        /// </summary>
        public struct Observation
        {
            /// <summary>A live, valid chicken resolved from the caster id. False: every other field is ignored.</summary>
            public bool CasterResolved;
            public bool CasterIsVictim;
            public bool CasterIsDecoy;
            /// <summary><c>RpcInfo.IsInvokeLocal</c>: invoked on this peer, not received.</summary>
            public bool IsInvokeLocal;
            /// <summary>This peer holds the caster's state authority (<c>caster.Object.HasStateAuthority</c>).</summary>
            public bool CasterSimulatedHere;
            /// <summary><c>caster.Object.StateAuthority == info.Source</c>.</summary>
            public bool SenderIsCasterAuthority;
            /// <summary><c>ChickenCargo.DriftSpeed</c> of the caster and of the victim.</summary>
            public float CasterDrift;
            public float VictimDrift;
            /// <summary><c>ChickenCombat.SenderLatency</c>: 0 for a local invoke, else the floored and capped RTT.</summary>
            public float SenderLatency;
            /// <summary><c>Runner.DeltaTime</c>.</summary>
            public float TickSeconds;
            public Vector3 CasterPosition;
            public Vector3 VictimPosition;
        }

        /// <summary>
        /// The claim the victim's authority builds from <paramref name="o"/>: the part of
        /// <c>ChickenController.JudgeControl</c> that needs no Runner. Nothing beyond kind, seconds and factor is set when the
        /// caster is unresolved (<see cref="Evaluate"/> then answers <see cref="Verdict.CasterUnresolved"/>).
        /// </summary>
        /// <remarks>
        /// <c>SenderSpeaksForCaster</c> is <see cref="RpcClaim.SpeaksFor"/> on the three facts.
        /// <c>RpcClaim.SenderSpeaksFor(caster, info)</c> is the same rule behind a null and <c>Object.IsValid</c> check, and
        /// <c>JudgeControl</c> only gets here once the caster is non-null with a valid object, so the two are equivalent.
        /// The Root-zone scan is not part of this: it needs the live zones, and <c>JudgeControl</c> runs it afterwards with
        /// the <see cref="Claim.RangeMargin"/> computed here.
        /// </remarks>
        public static Claim BuildClaim(ControlKind kind, float seconds, float factor, in Observation o)
        {
            var claim = new Claim { Kind = kind, Seconds = seconds, SlowFactor = factor };
            if (!o.CasterResolved) return claim;

            claim.CasterResolved = true;
            claim.CasterIsVictim = o.CasterIsVictim;
            claim.CasterIsDecoy = o.CasterIsDecoy;
            claim.SenderSpeaksForCaster = RpcClaim.SpeaksFor(o.IsInvokeLocal, o.CasterSimulatedHere, o.SenderIsCasterAuthority);
            // A local invoke has no wire time; a remote one is floored and capped (ExecuteRules).
            // Two ticks cover the cast resolving a tick before the RPC is applied.
            claim.RangeMargin = StealRules.RangeMargin(o.CasterDrift + o.VictimDrift, o.SenderLatency + 2f * o.TickSeconds);
            claim.PlanarDistance = Planar.Distance(o.CasterPosition, o.VictimPosition);
            return claim;
        }

        /// <summary>Decides a control claim against the pool's ceiling for its kind.</summary>
        public static Verdict Evaluate(in Claim c, in Ceiling ceiling)
        {
            if (!IsPlausibleSeconds(c.Seconds, ceiling)) return Verdict.ImplausibleDuration;
            if (c.Kind == ControlKind.Slow && !IsPlausibleSlowFactor(c.SlowFactor, ceiling)) return Verdict.ImplausibleFactor;
            return EvaluateSource(c, ceiling);
        }

        /// <summary>
        /// The "who sent it, and from where" half of <see cref="Evaluate"/>, with no magnitude check: the whole
        /// judgement of a knockback that rides another effect of the same cast
        /// (<c>ChickenController.RPC_ApplyKnockbackFrom</c>), which carries no duration to bound. Given the same facts it
        /// answers exactly as <see cref="Evaluate"/> does for a claim of plausible magnitude, so the knockback and the
        /// effect it rides are accepted or refused together.
        /// </summary>
        public static Verdict EvaluateSource(in Claim c, in Ceiling ceiling)
        {
            if (!c.CasterResolved) return Verdict.CasterUnresolved;
            if (c.CasterIsVictim) return Verdict.SelfApplied;
            if (c.CasterIsDecoy) return Verdict.DecoyCaster;
            if (!c.SenderSpeaksForCaster) return Verdict.NotAttributable;
            if (!ceiling.Known) return Verdict.Accepted;   // no honest range bound (logged once as an Error at spawn)
            bool inReach = c.PlanarDistance <= MaxDistance(ceiling.MaxReach, c.RangeMargin);
            bool inOwnZone = c.Kind == ControlKind.Root && c.InsideCastersRootZone;
            if (!inReach && !inOwnZone) return Verdict.OutOfRange;
            return Verdict.Accepted;
        }

        /// <summary>
        /// Decides a knockback claim (<c>ChickenController.RPC_ApplyKnockbackFrom</c>): the impulse is inside the
        /// pool's bound, then <see cref="EvaluateSource"/>. Magnitude first, as <see cref="Evaluate"/> does.
        /// </summary>
        public static Verdict EvaluateKnockback(in Claim c, Vector3 impulse, in Ceiling ceiling)
        {
            if (!IsPlausibleImpulse(impulse, ceiling)) return Verdict.ImplausibleImpulse;
            return EvaluateSource(c, ceiling);
        }

        public static string Describe(Verdict v, ControlKind kind, in Ceiling ceiling)
        {
            switch (v)
            {
                case Verdict.ImplausibleImpulse:
                    return ceiling.Known
                        ? $"the impulse is stronger than any ability in the pool shoves ({ceiling.MaxImpulse:0.00}), or is not a finite vector."
                        : "the impulse is not a finite vector.";
                case Verdict.ImplausibleDuration:
                    return ceiling.Known
                        ? $"the duration is not in (0, {ceiling.MaxSeconds:0.00}] s, the longest {kind} any ability in the pool applies (with the strongest outgoing-control passive)."
                        : "the duration is not a positive finite number.";
                case Verdict.ImplausibleFactor:
                    return ceiling.Known
                        ? $"the slow factor is not in [{ceiling.MinSlowFactor:0.00}, 1), the strongest slow any ability in the pool applies."
                        : "the slow factor is not in (0, 1).";
                case Verdict.CasterUnresolved: return "no live chicken resolves from the caster id.";
                case Verdict.SelfApplied:      return "the named caster is this chicken.";
                case Verdict.DecoyCaster:      return "the named caster is a Doppelganger decoy, which casts nothing.";
                case Verdict.NotAttributable:  return "the sender is not the state authority of the named caster.";
                case Verdict.OutOfRange:
                    return $"the caster is further than any {kind} in the pool reaches ({ceiling.MaxReach:0.00} m + slack)" +
                           (kind == ControlKind.Root ? " and this chicken is not inside a Root Egg it owns." : ".");
                default: return "accepted.";
            }
        }
    }
}
