using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CluckWars.Abilities;
using CluckWars.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>
    /// F4 (decisions 2026-10-22): <c>ChickenController.RPC_ApplyStun</c>, <c>RPC_ApplyRoot</c> and
    /// <c>RPC_ApplyAbilitySlow</c> are <c>RpcSources.All</c> and used to honour any caller with any
    /// duration. They now name the casting chicken and are judged by <see cref="ControlClaimRules"/>.
    /// </summary>
    /// <remarks>
    /// Two halves, as <see cref="ExecuteRpcValidationTests"/>: the rule tests call the same
    /// <see cref="ControlClaimRules"/> entry points production calls, with the ceilings derived from
    /// the shipped <c>AbilityRegistry.asset</c> exactly as <c>ChickenController</c> derives them; the
    /// structural tests pin the wiring a live runner would be needed to exercise. The honest-caller
    /// tests are the important ones: a bound that drifts below a real ability's numbers rejects real
    /// stuns at runtime with nothing else going red (the merge.ps1 rule then sees it in the matrix).
    /// </remarks>
    public sealed class ControlRpcValidationTests
    {
        private const string ScriptsRoot     = "Assets/_Game/Scripts";
        private const string AbilityDir      = "Assets/_Game/Scripts/Abilities";
        private const string ControllerPath  = "Assets/_Game/Scripts/Gameplay/ChickenController.cs";

        private static readonly (string Rpc, ControlKind Kind)[] Rpcs =
        {
            ("RPC_ApplyStun", ControlKind.Stun),
            ("RPC_ApplyRoot", ControlKind.Root),
            ("RPC_ApplyAbilitySlow", ControlKind.Slow),
        };

        private static string Src(string path) => File.ReadAllText(path).Replace("\r\n", "\n");

        private static AbilityRegistrySO Registry() => TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);

        /// <summary>
        /// The ceiling over every ability asset on disk, retired ones included. Since the 2026-11-05 roster (one ability per
        /// job) the registry sends no root and no RPC slow, so the mechanism tests below run against the full set of authored
        /// emitters (Ambush, Belly Flop, Headbutt, Ground Quake, Root Egg, Dust Kick and the live Stun): the validator code is
        /// unchanged and must keep working the day one of them is registered again. <see cref="Registered"/> is the shipped bound.
        /// </summary>
        private static ControlClaimRules.Ceiling Shipped(ControlKind kind) =>
            ControlClaimRules.CeilingFor(AllAbilityAssets(), kind);

        /// <summary>The bound <c>ChickenController</c> actually derives: the shipped registry.</summary>
        private static ControlClaimRules.Ceiling Registered(ControlKind kind) =>
            ControlClaimRules.CeilingFor(Registry().All, kind);

        private static List<AbilityBaseSO> AllAbilityAssets() =>
            TestAssets.LoadAllIn<ScriptableObject>(TestAssets.AbilitiesDir).OfType<AbilityBaseSO>().ToList();

        /// <summary>An honest claim: attributable, live caster, in reach.</summary>
        private static ControlClaimRules.Claim Honest(ControlKind kind, float seconds, float factor = 1f, float distance = 2f) =>
            new ControlClaimRules.Claim
            {
                Kind = kind,
                Seconds = seconds,
                SlowFactor = factor,
                CasterResolved = true,
                SenderSpeaksForCaster = true,
                PlanarDistance = distance,
                RangeMargin = 0f,
            };

        // ---- 1. Honest callers pass ---------------------------------------------------------

        [Test]
        public void EveryShippedEmitter_AtItsOwnNumbers_AndTheEdgeOfItsReach_IsAccepted()
        {
            var emitters = Registry().All.Where(a => a != null && a.EmittedControl.Kind != ControlKind.None).ToList();
            Assert.GreaterOrEqual(emitters.Count, 1, "the registry's Stun (2026-11-05 roster: the only RPC control emitter) is missing");

            foreach (var a in emitters)
            {
                var e = a.EmittedControl;
                var claim = Honest(e.Kind, e.Seconds, e.SlowFactor, ControlClaimRules.Reach(a));
                var verdict = ControlClaimRules.Evaluate(claim, Registered(e.Kind));
                Assert.AreEqual(ControlClaimRules.Verdict.Accepted, verdict,
                    $"{a.name}: its own {e.Kind} ({e.Seconds:0.00}s, factor {e.SlowFactor:0.00}) at its reach " +
                    $"{ControlClaimRules.Reach(a):0.00} m is refused ({verdict}) - every real cast of it would be rejected at the victim.");
            }
        }

        [Test]
        public void EveryEmitterAssetOnDisk_FitsInsideTheRegistrysCeiling()
        {
            // Recomputed from the assets on disk, as StealRulesTests does, so an ability that exists but
            // is missing from the registry shows up as a ceiling too small for it. Retired abilities are out of the pool on purpose.
            foreach (var a in AllAbilityAssets().Where(a => !a.Retired))
            {
                var e = a.EmittedControl;
                if (e.Kind == ControlKind.None) continue;
                var c = Registered(e.Kind);
                Assert.IsTrue(ControlClaimRules.IsPlausibleSeconds(e.Seconds, c), $"{a.name}: {e.Seconds}s is above the registry's {e.Kind} ceiling {c.MaxSeconds}s");
                Assert.LessOrEqual(ControlClaimRules.Reach(a), c.MaxReach + 1e-4f, $"{a.name}: reach above the registry's {e.Kind} reach");
                if (e.Kind == ControlKind.Slow)
                    Assert.IsTrue(ControlClaimRules.IsPlausibleSlowFactor(e.SlowFactor, c), $"{a.name}: factor {e.SlowFactor} stronger than the ceiling");
            }
        }

        [Test]
        public void EveryKind_EitherHasAShippedEmitter_OrRefusesEveryClaim()
        {
            // 2026-11-05 roster: the Stun is the only RPC control emitter. A kind nobody sends must refuse every claim
            // (a known ceiling of 0 s), never fall back to Unknown, which would skip the magnitude and range checks.
            foreach (var (rpc, kind) in Rpcs)
            {
                var c = Registered(kind);
                Assert.IsTrue(c.Known, rpc);
                if (c.MaxSeconds > 0f) Assert.Greater(c.MaxReach, 0f, rpc);
                else Assert.AreEqual(ControlClaimRules.Verdict.ImplausibleDuration,
                    ControlClaimRules.Evaluate(Honest(kind, 0.5f, 0.5f), c), $"{rpc}: nothing sends it, so nothing is accepted");
            }
            Assert.Greater(Registered(ControlKind.Stun).MaxSeconds, 0f, "the Stun (Death Mark's kill needs it) is in the registry");
            string resolve = Src(ControllerPath);
            StringAssert.Contains("if (ceiling.Known && ceiling.MaxSeconds <= 0f && HasAnyAbility(pool))", resolve,
                "a legal roster without an emitter refuses everything instead of logging an Error and trusting the sender");
        }

        [Test]
        public void BellyFlop_ReachIncludesItsJump()
        {
            // It stuns at the landing; the victim's peer may still hold the take-off pose.
            var flop = AllAbilityAssets().OfType<BellyFlopAbilitySO>().Single();
            Assert.AreEqual(flop.ImpactRadius + StealRules.MaxJumpTravel(flop.JumpTier), ControlClaimRules.Reach(flop), 1e-4f);
            Assert.Greater(StealRules.MaxJumpTravel(flop.JumpTier), 0f);
        }

        [Test]
        public void RootEgg_FarFromItsCaster_IsAcceptedOnlyInsideTheCastersZone()
        {
            var egg = AllAbilityAssets().OfType<RootEggAbilitySO>().Single();
            var claim = Honest(ControlKind.Root, egg.RootDuration, distance: 30f);
            Assert.AreEqual(ControlClaimRules.Verdict.OutOfRange, ControlClaimRules.Evaluate(claim, Shipped(ControlKind.Root)));
            claim.InsideCastersRootZone = true;
            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, ControlClaimRules.Evaluate(claim, Shipped(ControlKind.Root)),
                "an egg placed long ago acts while its owner is across the map");
        }

        [Test]
        public void RemoteLatency_WidensTheRangeByTheDrift()
        {
            var c = Shipped(ControlKind.Stun);
            float margin = StealRules.RangeMargin(2f * 8f, ExecuteRules.RemoteLatency(0f) + 2f / 32f);
            var claim = Honest(ControlKind.Stun, c.MaxSeconds, distance: c.MaxReach + ControlClaimRules.RangeSlackMeters + margin - 0.01f);
            claim.RangeMargin = margin;
            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, ControlClaimRules.Evaluate(claim, c));
        }

        // ---- 2. Forged claims are refused -----------------------------------------------------

        [Test]
        public void Forged_DurationAboveTheCeiling_IsRefused()
        {
            foreach (var (_, kind) in Rpcs)
            {
                var c = Shipped(kind);
                var claim = Honest(kind, c.MaxSeconds + 0.05f, kind == ControlKind.Slow ? c.MinSlowFactor : 1f);
                Assert.AreEqual(ControlClaimRules.Verdict.ImplausibleDuration, ControlClaimRules.Evaluate(claim, c), kind.ToString());
            }
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Forged_NonPositiveOrNonFiniteDuration_IsRefused_EvenWithoutABound(float seconds)
        {
            Assert.AreEqual(ControlClaimRules.Verdict.ImplausibleDuration,
                ControlClaimRules.Evaluate(Honest(ControlKind.Stun, seconds), Shipped(ControlKind.Stun)));
            Assert.AreEqual(ControlClaimRules.Verdict.ImplausibleDuration,
                ControlClaimRules.Evaluate(Honest(ControlKind.Stun, seconds), ControlClaimRules.Ceiling.Unknown));
        }

        [TestCase(0.05f)]
        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(float.NaN)]
        public void Forged_SlowFactor_OutsideTheAuthoredRange_IsRefused(float factor)
        {
            var c = Shipped(ControlKind.Slow);
            Assume.That(factor < c.MinSlowFactor - 0.01f || factor >= 1f || float.IsNaN(factor) || factor <= 0f);
            Assert.AreEqual(ControlClaimRules.Verdict.ImplausibleFactor,
                ControlClaimRules.Evaluate(Honest(ControlKind.Slow, c.MaxSeconds, factor), c));
        }

        [Test]
        public void Forged_FromAPeerThatDoesNotOwnTheCaster_IsRefused()
        {
            var claim = Honest(ControlKind.Stun, 1f);
            claim.SenderSpeaksForCaster = false;
            Assert.AreEqual(ControlClaimRules.Verdict.NotAttributable, ControlClaimRules.Evaluate(claim, Shipped(ControlKind.Stun)));
            // Attribution does not depend on authored data: still refused with no bound.
            Assert.AreEqual(ControlClaimRules.Verdict.NotAttributable, ControlClaimRules.Evaluate(claim, ControlClaimRules.Ceiling.Unknown));
        }

        [Test]
        public void Forged_UnresolvedSelfOrDecoyCaster_IsRefused()
        {
            var c = Shipped(ControlKind.Root);
            var unresolved = Honest(ControlKind.Root, 1f); unresolved.CasterResolved = false;
            var self = Honest(ControlKind.Root, 1f);       self.CasterIsVictim = true;
            var decoy = Honest(ControlKind.Root, 1f);      decoy.CasterIsDecoy = true;
            Assert.AreEqual(ControlClaimRules.Verdict.CasterUnresolved, ControlClaimRules.Evaluate(unresolved, c));
            Assert.AreEqual(ControlClaimRules.Verdict.SelfApplied, ControlClaimRules.Evaluate(self, c));
            Assert.AreEqual(ControlClaimRules.Verdict.DecoyCaster, ControlClaimRules.Evaluate(decoy, c));
        }

        [Test]
        public void Forged_FromAcrossTheArena_IsRefused_AndAZoneFlagDoesNotHelpAStun()
        {
            var c = Shipped(ControlKind.Stun);
            var claim = Honest(ControlKind.Stun, c.MaxSeconds, distance: 40f);
            Assert.AreEqual(ControlClaimRules.Verdict.OutOfRange, ControlClaimRules.Evaluate(claim, c));
            claim.InsideCastersRootZone = true;   // only roots come from zones
            Assert.AreEqual(ControlClaimRules.Verdict.OutOfRange, ControlClaimRules.Evaluate(claim, c));
        }

        [Test]
        public void Ceiling_ForAKindNothingProduces_RefusesEveryDuration()
        {
            var noControl = new AbilityBaseSO[] { null };
            var c = ControlClaimRules.CeilingFor(noControl, ControlKind.Stun);
            Assert.IsTrue(c.Known);
            Assert.AreEqual(ControlClaimRules.Verdict.ImplausibleDuration, ControlClaimRules.Evaluate(Honest(ControlKind.Stun, 0.1f), c));
            Assert.IsFalse(ControlClaimRules.CeilingFor(null, ControlKind.Stun).Known);
        }

        [Test]
        public void IsInsideZone_IsPlanar_AndHonoursTheMargin()
        {
            var center = new Vector3(5f, 0f, 5f);
            Assert.IsTrue(ControlClaimRules.IsInsideZone(center, 1.45f, new Vector3(6.4f, 3f, 5f), 0f), "height is ignored");
            Assert.IsFalse(ControlClaimRules.IsInsideZone(center, 1.45f, new Vector3(7.5f, 0f, 5f), 0f));
            Assert.IsTrue(ControlClaimRules.IsInsideZone(center, 1.45f, new Vector3(7.5f, 0f, 5f), 1.1f));
        }

        // ---- 2b. Dust Kick headroom (qa W3) -------------------------------------------------

        [Test]
        public void Slow_AtItsEdge_IsAccepted_ButNotMuchFurther()
        {
            var kick = AllAbilityAssets().OfType<SlowAbilitySO>().Single();   // the largest-reach slow in the pool since 2026-11-13
            var c = Shipped(ControlKind.Slow);
            float edge = ControlClaimRules.Reach(kick) + ControlClaimRules.RangeSlackMeters;
            // A buffed fleeing Speedy outruns the DriftSpeed margin by ~1.3 m (see SlowReachHeadroomMeters).
            var claim = Honest(ControlKind.Slow, kick.SlowSeconds, kick.SlowFactor, edge + 1.3f);
            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, ControlClaimRules.Evaluate(claim, c),
                "before W3 the slow bound had no headroom past Dust Kick's own reach");
            claim.PlanarDistance = edge + ControlClaimRules.SlowReachHeadroomMeters + 0.1f;
            Assert.AreEqual(ControlClaimRules.Verdict.OutOfRange, ControlClaimRules.Evaluate(claim, c));
        }

        [Test]
        public void SlowHeadroom_DoesNotLeakIntoStunOrRoot()
        {
            foreach (var kind in new[] { ControlKind.Stun, ControlKind.Root })
            {
                float poolMax = AllAbilityAssets().Where(a => a != null && a.EmittedControl.Kind == kind)
                                              .Max(a => ControlClaimRules.Reach(a));
                Assert.AreEqual(poolMax, Shipped(kind).MaxReach, 1e-4f, $"{kind} reach must be exactly the pool's");
            }
        }

        // ---- 2c. Root-zone evidence (security review) ---------------------------------------

        private static ControlClaimRules.RootZoneEvidence HonestZone(Vector3 center) => new ControlClaimRules.RootZoneEvidence
        {
            SameAuthorityAsCaster = true,
            Center = center,
            Radius = AllAbilityAssets().OfType<RootEggAbilitySO>().Single().EggRadius,
            HasCasterAtSpawn = true,
            CasterAtSpawn = center,          // Root Egg spawns at its caster's feet
            SpawnDrift = 0.5f,
            SecondsSinceSeen = 5f,
        };


        [Test]
        public void RootCeiling_ZoneGeometry_IsReadOffRootEgg()
        {
            var egg = AllAbilityAssets().OfType<RootEggAbilitySO>().Single();
            var c = Shipped(ControlKind.Root);
            Assert.AreEqual(egg.EggRadius, c.MaxZoneRadius, 1e-6f);
            Assert.AreEqual(egg.AimForwardOffset, c.MaxZonePlacement, 1e-6f);
            Assert.AreEqual(egg.EggLifetime, c.MaxZoneLifetime, 1e-6f, "the zone's authored life bounds how long it can vouch");
            Assert.AreEqual(0f, Shipped(ControlKind.Stun).MaxZoneRadius, "no stun comes from a zone");
        }

        [Test]
        public void RootZone_Honest_VouchesForAVictimInside_WhileItsCasterIsFarAway()
        {
            var zone = HonestZone(new Vector3(2f, 0f, 2f));
            Assert.IsTrue(ControlClaimRules.RootZoneVouches(zone, new Vector3(3f, 0f, 2f), 0.5f, Shipped(ControlKind.Root)));
        }

        [Test]
        public void RootZone_InflatedRadius_IsClampedToTheAuthoredOne()
        {
            var zone = HonestZone(new Vector3(2f, 0f, 2f));
            zone.Radius = 30f;   // attacker-written
            var victim = new Vector3(8f, 0f, 2f);
            Assert.IsTrue(ControlClaimRules.IsInsideZone(zone.Center, zone.Radius, victim, 0.5f), "fixture: the old check trusted this radius");
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, Shipped(ControlKind.Root)));
            zone.Radius = float.NaN;
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, new Vector3(3f, 0f, 2f), 0.5f, Shipped(ControlKind.Root)));
        }

        [Test]
        public void RootZone_OfAnotherAuthority_IsRefused()
        {
            var zone = HonestZone(new Vector3(2f, 0f, 2f));
            zone.SameAuthorityAsCaster = false;
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, new Vector3(3f, 0f, 2f), 0.5f, Shipped(ControlKind.Root)));
        }

        [Test]
        public void RootZone_FarFromWhereItsCasterStood_IsRefused()
        {
            var zone = HonestZone(new Vector3(-15f, 0f, -15f));   // dropped on the victim, not at the caster's feet
            zone.CasterAtSpawn = new Vector3(10f, 0f, 10f);
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, new Vector3(-15f, 0f, -14.5f), 0.5f, Shipped(ControlKind.Root)));
        }

        [Test]
        public void RootZone_WithNoSpawnAnchor_IsNotEvidence()
        {
            // Security review (WP3): the old fallback anchored on the caster's CURRENT position plus drift over the
            // zone's whole age, so an attacker's zone gained ~12 m of credible placement per second of age. A peer that
            // never resolved the caster at first sight now gets no evidence (the far root is refused once, logged).
            var zone = HonestZone(new Vector3(2f, 0f, 2f));
            zone.HasCasterAtSpawn = false;
            zone.SecondsSinceSeen = 0.2f;
            var victim = new Vector3(3f, 0f, 2f);
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, Shipped(ControlKind.Root)));
            Assert.IsFalse(ControlClaimRules.IsCredibleZoneCenter(zone, Shipped(ControlKind.Root)));
        }

        [Test]
        public void RootZone_WhoseOwnerOrAuthorityChangedAfterTheSnapshot_IsNotEvidence()
        {
            var zone = HonestZone(new Vector3(2f, 0f, 2f));
            var victim = new Vector3(3f, 0f, 2f);
            Assert.IsTrue(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, Shipped(ControlKind.Root)), "fixture: honest");
            zone.IdentityChanged = true;
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, Shipped(ControlKind.Root)),
                "a zone re-pointed at another owner or authority must stop vouching, not re-anchor");
        }

        [Test]
        public void RootZone_OlderThanItsAuthoredLife_StopsVouching()
        {
            var c = Shipped(ControlKind.Root);
            var zone = HonestZone(new Vector3(2f, 0f, 2f));
            var victim = new Vector3(3f, 0f, 2f);
            zone.SecondsSinceSeen = c.MaxZoneLifetime + ExecuteRules.MaxLatencySeconds - 0.01f;
            Assert.IsTrue(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, c), "inside its life plus the latency cap");
            zone.SecondsSinceSeen = c.MaxZoneLifetime + ExecuteRules.MaxLatencySeconds + 0.01f;
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, c), "an egg kept alive past its life is no evidence");
            zone.SecondsSinceSeen = float.NaN;
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, c));
            zone.SecondsSinceSeen = 1f;
            var noLife = new ControlClaimRules.Ceiling(true, c.MaxSeconds, c.MinSlowFactor, c.MaxReach, c.MaxZoneRadius, c.MaxZonePlacement, 0f);
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, noLife), "no authored lifetime: no zone may vouch");
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, ControlClaimRules.Ceiling.Unknown));
        }

        [Test]
        public void AbilityZone_SnapshotsOwnerAndAuthorityOnce_AndRefreshesOnlyTheGeometry()
        {
            const string zonePath = "Assets/_Game/Scripts/Gameplay/AbilityZone.cs";
            string capture = AssassinExecuteCreditTests.MethodBody(zonePath, "private void CaptureRootEvidence()");
            StringAssert.Contains("_seen.Owner       = OwnerChicken;", capture);
            StringAssert.Contains("_seen.Authority   = Object != null ? Object.StateAuthority : default;", capture);

            string observe = AssassinExecuteCreditTests.MethodBody(zonePath, "private void ObserveRootEvidence()");
            Assert.IsFalse(Regex.IsMatch(observe, @"_seen\.Owner\s*=[^=]"), "Render must never re-anchor the owner");
            // The one authority write in Render is the deferred capture of a None snapshot (qa W2), gated by the pure rule.
            Assert.AreEqual(1, Regex.Matches(observe, @"_seen\.Authority\s*=[^=]").Count);
            int gate = observe.IndexOf("ControlClaimRules.IdentityObservation.CaptureAuthority", StringComparison.Ordinal);
            int write = observe.IndexOf("_seen.Authority = authority;", StringComparison.Ordinal);
            Assert.GreaterOrEqual(gate, 0);
            Assert.Greater(write, gate, "the authority is written only on the CaptureAuthority verdict");
            StringAssert.Contains("snapshotAuthorityKnown: _seen.Authority != PlayerRef.None,", observe);
            StringAssert.Contains("_seen.IdentityChanged = true;", observe, "a change voids the evidence");
            StringAssert.Contains("RefreshRootGeometry();", observe);
            string refresh = AssassinExecuteCreditTests.MethodBody(zonePath, "private void RefreshRootGeometry()");
            Assert.IsFalse(Regex.IsMatch(refresh, @"_seen\.(Owner|Authority|CasterAtSpawn|HasCasterAtSpawn|FirstSeenAt)\s*=[^=]"),
                "only Center and Radius are refreshed");
            StringAssert.Contains("IdentityChanged = s.IdentityChanged,", Src(zonePath), "the void flag reaches the rule");
        }

        [Test]
        public void RootEvidence_ANoneAuthorityAtFirstSight_IsCapturedLater_NotChanged()
        {
            // qa W2: before, a None authority at Spawned marked the evidence changed for good on the next frame.
            Assert.AreEqual(ControlClaimRules.IdentityObservation.CaptureAuthority,
                ControlClaimRules.ObserveIdentity(sameOwner: true, snapshotAuthorityKnown: false, authorityKnown: true, sameAuthority: false));
            Assert.AreEqual(ControlClaimRules.IdentityObservation.Unchanged,
                ControlClaimRules.ObserveIdentity(true, false, false, true), "still None: wait (the evidence cannot vouch meanwhile)");
            Assert.AreEqual(ControlClaimRules.IdentityObservation.Unchanged, ControlClaimRules.ObserveIdentity(true, true, true, true));
            Assert.AreEqual(ControlClaimRules.IdentityObservation.Changed, ControlClaimRules.ObserveIdentity(true, true, true, false),
                "a captured authority that changes still voids the evidence (security review)");
            Assert.AreEqual(ControlClaimRules.IdentityObservation.Changed, ControlClaimRules.ObserveIdentity(true, true, false, false),
                "a captured authority that turns None voids it too");
            Assert.AreEqual(ControlClaimRules.IdentityObservation.Changed, ControlClaimRules.ObserveIdentity(false, false, true, false),
                "an owner change voids it, captured or not");
        }

        /// <summary>A late joiner's view of an honest egg placed <paramref name="age"/> s before it joined: the caster walked off.</summary>
        private static ControlClaimRules.RootZoneEvidence LateJoinerZone(float age, Vector3 eggAt, Vector3 casterAtJoin, ControlClaimRules.Ceiling c)
        {
            var zone = HonestZone(eggAt);
            zone.CasterAtSpawn = casterAtJoin;
            zone.CasterDriftSpeed = 12.15f;
            zone.SpawnDrift = 12.15f * 0.2f;
            zone.InJoinSnapshot = true;
            zone.RemainingAtFirstSight = c.MaxZoneLifetime - age;
            zone.SecondsSinceSeen = 0.3f;
            return zone;
        }

        [Test]
        public void RootZone_InTheJoinSnapshot_AllowsTheCastersDriftOverTheEggsAge()
        {
            // qa W1: the egg was placed 3 s before this peer joined; its caster walked 10 m since. Before, the anchor was
            // where the caster stood at the join with only latency drift, so this honest egg could never vouch here.
            var c = Shipped(ControlKind.Root);
            var egg = new Vector3(2f, 0f, 2f);
            var zone = LateJoinerZone(3f, egg, egg + new Vector3(10f, 0f, 0f), c);
            var victim = egg + new Vector3(0.5f, 0f, 0f);
            Assert.AreEqual(3f, ControlClaimRules.AgeAtFirstSight(zone, c), 1e-4f);
            Assert.IsTrue(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, c), "honest pre-join egg, in-range claim: accepted");

            zone.InJoinSnapshot = false;   // spawned after this peer joined, or a peer already in the match: no extension
            Assert.AreEqual(0f, ControlClaimRules.AgeAtFirstSight(zone, c));
            Assert.AreEqual(0f, ControlClaimRules.LateJoinDrift(zone, c));
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(zone, victim, 0.5f, c));
        }

        [Test]
        public void RootZone_LateJoinDrift_IsCapped_WhateverAgeTheTimerClaims()
        {
            // Security review: the timer is the zone owner's; 7.5 s at 12.15 m/s would have bought 91 m.
            var c = Shipped(ControlKind.Root);
            var egg = new Vector3(2f, 0f, 2f);
            var victim = egg + new Vector3(0.5f, 0f, 0f);
            var inflated = LateJoinerZone(7.5f, egg, egg + new Vector3(30f, 0f, 0f), c);
            Assert.AreEqual(ControlClaimRules.LateJoinDriftCapMeters, ControlClaimRules.LateJoinDrift(inflated, c), 1e-4f);
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(inflated, victim, 0.5f, c), "30 m away: beyond the cap");
            inflated.CasterAtSpawn = egg + new Vector3(ControlClaimRules.LateJoinDriftCapMeters + 0.5f, 0f, 0f);
            Assert.IsTrue(ControlClaimRules.RootZoneVouches(inflated, victim, 0.5f, c), "the most an inflated claim buys is the cap (+ slack, spawn drift)");
            Assert.LessOrEqual(ControlClaimRules.LateJoinDriftCapMeters, 12f, "a quarter of the arena at most; see its remarks");
        }

        [Test]
        public void JoinSnapshot_IsTickBased_OnlyZonesSeenAtOrBeforeTheJoinTick()
        {
            Assert.IsTrue(LocalJoinClock.IsInJoinSnapshot(firstSeenTick: 4000, joinTick: 4000), "delivered with the initial snapshot");
            Assert.IsTrue(LocalJoinClock.IsInJoinSnapshot(3990, 4000));
            Assert.IsFalse(LocalJoinClock.IsInJoinSnapshot(4001, 4000), "spawned after the join: no extension");
            Assert.IsFalse(LocalJoinClock.InJoinSnapshot(null, 0), "no runner: no extension");
        }

        [Test]
        public void RootZone_SeenAtJoin_TheClaimedAgeIsPaidFromTheVouchingWindow_AndUnknownFailsClosed()
        {
            var c = Shipped(ControlKind.Root);
            var egg = new Vector3(2f, 0f, 2f);
            var victim = egg + new Vector3(0.5f, 0f, 0f);

            // An attacker claiming a near-dead egg to buy drift gets almost no window to use it.
            var old = LateJoinerZone(c.MaxZoneLifetime - 0.1f, egg, egg + new Vector3(60f, 0f, 0f), c);
            old.SecondsSinceSeen = 0.7f;
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(old, victim, 0.5f, c), "claimed age + local age past the lifetime");

            // Drift is still bounded by the claimed age: 20 m in 1 s is not credible at 12 m/s.
            var young = LateJoinerZone(1f, egg, egg + new Vector3(20f, 0f, 0f), c);
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(young, victim, 0.5f, c));

            // A timer that claims MORE than the authored lifetime buys nothing.
            var inflated = LateJoinerZone(-5f, egg, egg + new Vector3(20f, 0f, 0f), c);
            Assert.AreEqual(0f, ControlClaimRules.AgeAtFirstSight(inflated, c));
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(inflated, victim, 0.5f, c));

            var unknown = LateJoinerZone(3f, egg, egg + new Vector3(20f, 0f, 0f), c);
            unknown.RemainingAtFirstSight = float.NaN;
            Assert.AreEqual(c.MaxZoneLifetime, ControlClaimRules.AgeAtFirstSight(unknown, c), "unknown remaining claims the whole life");
            Assert.IsFalse(ControlClaimRules.IsCredibleZoneCenter(unknown, c), "an unreadable timer prices no drift: not evidence");
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(unknown, victim, 0.5f, c), "fail closed");
            unknown.CasterAtSpawn = egg;   // even with the caster right on the egg
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(unknown, victim, 0.5f, c));

            var unresolved = LateJoinerZone(3f, egg, egg + new Vector3(20f, 0f, 0f), c);
            unresolved.HasCasterAtSpawn = false;
            Assert.IsFalse(ControlClaimRules.RootZoneVouches(unresolved, victim, 0.5f, c), "no anchor is still no evidence");
        }

        [Test]
        public void AbilityZone_RecordsTheJoinFactsAtFirstSight()
        {
            const string zonePath = "Assets/_Game/Scripts/Gameplay/AbilityZone.cs";
            string capture = AssassinExecuteCreditTests.MethodBody(zonePath, "private void CaptureRootEvidence()");
            StringAssert.Contains("_seen.InJoinSnapshot = LocalJoinClock.InJoinSnapshot(Runner, _spawnTick);", capture,
                "the late-joiner extension keys on this peer's own join tick, never on replicated state");
            string spawned = AssassinExecuteCreditTests.MethodBody(zonePath, "public override void Spawned()");
            Assert.Less(spawned.IndexOf("_spawnTick = Runner.Tick.Raw;", StringComparison.Ordinal),
                        spawned.IndexOf("CaptureRootEvidence();", StringComparison.Ordinal), "the capture reads this life's Spawned tick");
            StringAssert.Contains("LifetimeTimer.RemainingTime(Runner) ?? -1f", capture);
            StringAssert.Contains("_seen.CasterDriftSpeed = ChickenCargo.DriftSpeed(caster);", capture);
            StringAssert.Contains("LocalJoinClock.Note(Runner);", AssassinExecuteCreditTests.MethodBody(zonePath, "public override void Spawned()"));
            StringAssert.Contains("LocalJoinClock.Note(Runner);",
                AssassinExecuteCreditTests.MethodBody("Assets/_Game/Scripts/Gameplay/ChickenController.cs", "public override void Spawned()"));
        }

        [Test]
        public void RootClaim_AVictimThatJumpedOutOfTheEgg_IsJudgedOnWhereItStoodWithinTheWindow()
        {
            // Session 20261023-173009 (hostleave, client4 17:31:14.617): the victim stood in the egg, blinked 11.7 m
            // (Doppelganger, 17:31:14.282); the zone authority rooted its lagged copy at 14.466 and the victim, judging
            // only where it stood NOW, refused an honest root (OutOfRange). The victim's own recent positions are local
            // truth; the zone must still vouch for one of them.
            var history = new RecentPositions();
            var egg = new Vector3(-23f, 0f, -10.5f);
            System.Func<Vector3, bool> insideEgg = p => ControlClaimRules.IsInsideZone(egg, 1.45f, p, 0.5f);
            history.Record(10.00f, egg);                                // standing in the egg
            history.Record(10.03f, egg + new Vector3(11.7f, 0f, 0f));   // landed the blink
            Assert.IsFalse(insideEgg(egg + new Vector3(11.7f, 0f, 0f)), "fixture: where it stands now is outside");
            Assert.IsTrue(history.AnyWithinWindow(10.34f, insideEgg), "inside 0.34 s ago, inside the window: honest");
            Assert.IsFalse(history.AnyWithinWindow(10.00f + RecentPositions.WindowSeconds + 0.01f, insideEgg),
                "older than the latency cap: never vouches");
            Assert.IsFalse(history.AnyWithinWindow(9.5f, insideEgg), "a sample from the future (clock reset) never counts");
            history.Clear();
            Assert.IsFalse(history.AnyWithinWindow(10.1f, insideEgg), "cleared (round-reset teleport, respawn): nothing vouches");
            Assert.AreEqual(ExecuteRules.MaxLatencySeconds, RecentPositions.WindowSeconds, "the window is the latency cap the bounds already accept");

            for (int i = 0; i < 100; i++) history.Record(20f + i * 0.03125f, Vector3.zero);
            Assert.LessOrEqual(history.Count, 24, "a fixed ring, no growth");
        }

        [Test]
        public void RootClaim_ASampleFromBeforeThisPeerSawTheZone_NeverVouches()
        {
            // Follow-up hardening (2026-10-24): the 0.5 s window let a zone spawned a moment ago, centred where the
            // victim had just been, retro-justify a root. Only samples recorded at or after the zone's first local
            // sighting count.
            Assert.IsTrue(ControlClaimRules.SampleCountsForZone(10.0f, 10.0f), "recorded the moment it was first seen: counts");
            Assert.IsTrue(ControlClaimRules.SampleCountsForZone(10.2f, 10.0f), "recorded after: counts");
            Assert.IsFalse(ControlClaimRules.SampleCountsForZone(9.99f, 10.0f), "recorded before the zone existed here: never");

            var history = new RecentPositions();
            var egg = new Vector3(-23f, 0f, -10.5f);
            history.Record(9.90f, egg);                                // victim stood here, no zone known yet
            history.Record(10.05f, egg + new Vector3(11.7f, 0f, 0f)); // zone first seen at 10.0, victim already away
            const float firstSeen = 10.0f;
            Assert.IsFalse(history.AnyWithinWindow(10.2f,
                (t, p) => ControlClaimRules.SampleCountsForZone(t, firstSeen) && ControlClaimRules.IsInsideZone(egg, 1.45f, p, 0.5f)),
                "the only in-egg sample predates the sighting, so a forged zone cannot retro-justify the root");
        }

        [Test]
        public void AbilityZone_ContainsRootOf_GatesEverySampleOnTheZonesFirstSighting()
        {
            string contains = AssassinExecuteCreditTests.MethodBody("Assets/_Game/Scripts/Gameplay/AbilityZone.cs", "public static ControlClaimRules.RootZoneScan ScanRootZonesOf(");
            Assert.AreEqual(2, System.Text.RegularExpressions.Regex.Matches(contains, System.Text.RegularExpressions.Regex.Escape("SampleCountsForZone(sampleTime")).Count,
                "both the live zones and the recently despawned ones must refuse samples from before they were seen");
        }

        [Test]
        public void RootClaim_RecordsOwnPositions_AndClearsThemOnTeleportAndSpawn()
        {
            const string controller = "Assets/_Game/Scripts/Gameplay/ChickenController.cs";
            string judge = AssassinExecuteCreditTests.MethodBody(controller, "private ControlClaimRules.Verdict JudgeControl(");
            StringAssert.Contains("_lastRootScan = ScanRootZones(caster, v, zoneMargin, ceiling)", judge);
            StringAssert.Contains("AbilityZone.ScanRootZonesOf(caster, p, current, t, margin, c)",
                AssassinExecuteCreditTests.MethodBody(controller, "private ControlClaimRules.RootZoneScan ScanRootZones("), "each past position is judged by the same zone rule");
            StringAssert.Contains("_recentPositions.Record(Time.realtimeSinceStartup, transform.position);",
                AssassinExecuteCreditTests.MethodBody(controller, "public override void FixedUpdateNetwork()"));
            StringAssert.Contains("_recentPositions.Clear();", AssassinExecuteCreditTests.MethodBody(controller, "private void ApplyPendingTeleport()"));
            StringAssert.Contains("_recentPositions.Clear();", AssassinExecuteCreditTests.MethodBody(controller, "public override void Spawned()"));
        }

        [Test]
        public void AbilityZone_RecordsDespawnedRootsFromItsSnapshot_NotFromHasState()
        {
            const string zonePath = "Assets/_Game/Scripts/Gameplay/AbilityZone.cs";
            string despawned = AssassinExecuteCreditTests.MethodBody(zonePath, "public override void Despawned(");
            StringAssert.Contains("if (_seenAsRoot) RememberDespawnedRoot(_seen);", despawned,
                "W1: a remote copy's Despawned may get hasState == false; the record must come from the local snapshot");
            StringAssert.DoesNotContain("hasState && Effect == ZoneEffect.Root) RememberDespawnedRoot", despawned);
            StringAssert.Contains("CaptureRootEvidence();", AssassinExecuteCreditTests.MethodBody(zonePath, "public override void Spawned("));
            StringAssert.Contains("ObserveRootEvidence();", AssassinExecuteCreditTests.MethodBody(zonePath, "public override void Render("));

            string contains = AssassinExecuteCreditTests.MethodBody(zonePath, "public static ControlClaimRules.RootZoneScan ScanRootZonesOf(");
            StringAssert.Contains("ControlClaimRules.AddRootZone(", contains, "live and recorded zones are judged by the clamped rule");
            StringAssert.DoesNotContain("IsInsideZone(", contains, "the zone's own radius must never be used unclamped");
            StringAssert.Contains("caster.Object.StateAuthority", contains, "the zone must share the caster's state authority");
        }

        // ---- 3. Wiring ------------------------------------------------------------------------

        [Test]
        public void ControlRpcs_NameTheCaster_TakeRpcInfo_AndJudgeBeforeApplying()
        {
            foreach (var (rpc, kind) in Rpcs)
            {
                var method = typeof(ChickenController).GetMethod(rpc);
                Assert.IsNotNull(method, rpc);
                var ps = method.GetParameters();
                Assert.IsTrue(ps.Any(p => p.ParameterType == typeof(Fusion.NetworkBehaviourId)), $"{rpc} must name the casting chicken (F4)");
                Assert.IsTrue(ps.Any(p => p.ParameterType == typeof(Fusion.RpcInfo)), $"{rpc} is RpcSources.All; without RpcInfo it cannot tell who sent it");
                Assert.IsTrue(method.GetCustomAttributes(typeof(Fusion.RpcAttribute), false).Any(), $"{rpc} lost its [Rpc]");

                string body = AssassinExecuteCreditTests.MethodBody(ControllerPath, $"public void {rpc}(");
                int judge   = body.IndexOf($"AcceptControlClaim(nameof({rpc}), ControlKind.{kind},", StringComparison.Ordinal);
                int reject  = body.IndexOf("return;", StringComparison.Ordinal);
                // The slow's passive step moved into ControlLanding (BL-161); stun and root still call the chokepoint.
                int apply   = body.IndexOf(kind == ControlKind.Slow ? "ControlLanding.LandAbilitySlow(" : "ApplyPassiveControlDuration(", StringComparison.Ordinal);
                Assert.Greater(judge, 0, $"{rpc} no longer judges its claim (or judges it as the wrong kind)");
                Assert.Greater(reject, judge, $"{rpc}: a rejected claim must return before anything is applied");
                Assert.Greater(apply, reject);
            }

            string judgeBody = AssassinExecuteCreditTests.MethodBody(ControllerPath, "private ControlClaimRules.Verdict JudgeControl(");
            StringAssert.Contains("ControlClaimRules.BuildClaim(kind, seconds, factor, obs)", judgeBody, "the claim is built by the rule, from observed facts");
            StringAssert.Contains("obs.IsInvokeLocal = info.IsInvokeLocal;", judgeBody,
                "the one sender rule (A19, RpcClaim.SpeaksFor inside BuildClaim): local invoke = simulated here, off the wire = the caster's state authority");
            StringAssert.Contains("obs.CasterSimulatedHere = caster.Object.HasStateAuthority;", judgeBody);
            StringAssert.Contains("obs.SenderIsCasterAuthority = RpcClaim.SenderIsStateAuthority(caster.Object, info);", judgeBody);
            StringAssert.Contains("ScanRootZones(caster, v,", judgeBody, "a root from a far caster is judged against its own zones");
            StringAssert.Contains("ControlClaimRules.Evaluate(claim, ceiling)", judgeBody);

            string accept = AssassinExecuteCreditTests.MethodBody(ControllerPath, "private bool AcceptControlClaim(");
            StringAssert.Contains("ControlRejectionLimiter.Allow(", accept, "rejections are rate-limited");
            StringAssert.Contains("_log?.Warn(Source, $\"{name}: rejected {rpc}(", accept,
                "merge.ps1 counts the stable prefix 'rejected RPC_Apply'; keep it");

            string ceilings = AssassinExecuteCreditTests.MethodBody(ControllerPath, "private void ResolveControlCeilings(");
            StringAssert.Contains("_abilityRegistry.All", ceilings, "the bounds come from the shipped registry");
        }

        [Test]
        public void EveryCallSite_PassesTheCastingChicken()
        {
            // A20: the three RPCs are sent from one place, ChickenController.SendControlFrom, which passes the caster id
            // it was given: a chicken's own Id (SendControl) or a zone's OwnerChicken.
            var rx = new Regex(@"\.(RPC_ApplyStun|RPC_ApplyRoot|RPC_ApplyAbilitySlow)\((.*)\);");
            int found = 0;
            foreach (var (path, line) in ProductionCodeLines())
            {
                var m = rx.Match(line);
                if (!m.Success) continue;
                found++;
                Assert.AreEqual("ChickenController.cs", Path.GetFileName(path),
                    $"{Path.GetFileName(path)} sends {m.Groups[1].Value} itself. Use caster.SendControl / ChickenController.SendControlFrom.");
                string lastArg = m.Groups[2].Value.Split(',').Last().Trim();
                Assert.AreEqual("caster", lastArg, $"{m.Groups[1].Value} must name the casting chicken, or the victim refuses it.");
            }
            Assert.AreEqual(3, found, "one send per control kind, in SendControlFrom");

            string send = AssassinExecuteCreditTests.MethodBody(ControllerPath, "public void SendControl(");
            StringAssert.Contains("SendControlFrom(Id, Passive, victim, emission)", send, "a chicken names itself and brings its own passive");
            var zoneCalls = ProductionCodeLines().Where(t => t.Line.Contains("SendControlFrom(") && Path.GetFileName(t.Path) != "ChickenController.cs").ToList();
            Assert.AreEqual(1, zoneCalls.Count);
            StringAssert.Contains("SendControlFrom(OwnerChicken, null, chicken, ControlEmission.Root(RootDuration))", zoneCalls[0].Line);
        }

        [Test]
        public void TheOnlyNonAbilityCaller_IsTheRootZone()
        {
            var callers = ProductionCodeLines()
                .Where(t => t.Line.Contains("SendControlFrom(") || t.Line.Contains(".SendControl("))
                .Select(t => t.Path.Replace('\\', '/'))
                .Where(p => !p.EndsWith("/ChickenController.cs"))   // declares both
                .Where(p => !p.Contains(AbilityDir + "/"))
                .Select(Path.GetFileName)
                .Distinct()
                .ToArray();
            CollectionAssert.AreEquivalent(new[] { "AbilityZone.cs" }, callers,
                "A new non-ability caller of the control RPCs has no ability declaring its effect, so nothing puts it inside " +
                "the victim's bound: " + string.Join(", ", callers));
        }

        [Test]
        public void EveryAbilityThatCallsAControlRpc_DeclaresThatEffect()
        {
            // EmittedControl is the ONLY thing that puts an ability inside the victim's bound.
            var assets = AllAbilityAssets();
            var asm = typeof(AbilityBaseSO).Assembly;
            int checkedTypes = 0;
            foreach (var path in Directory.GetFiles(AbilityDir, "*.cs", SearchOption.AllDirectories))
            {
                var code = CodeLines(path);
                foreach (var (rpc, _) in Rpcs)
                    Assert.IsFalse(code.Any(l => l.Contains("." + rpc + "(")),
                        $"{path} calls {rpc} itself. An ability sends its declared effect with SendControl(caster, victim) (A20).");

                // A20: SendControl(caster, victim) sends the ability's own EmittedControl, so the effect that is sent and
                // the effect the bound is derived from are one declaration. What is left to pin is that there is one.
                if (Path.GetFileName(path) == "AbilityBaseSO.cs" || !code.Any(l => l.Contains("SendControl(caster, "))) continue;
                {
                    var type = asm.GetType($"{typeof(AbilityBaseSO).Namespace}.{Path.GetFileNameWithoutExtension(path)}");
                    Assert.IsNotNull(type, $"{path} sends control but its file and class names have drifted apart");
                    var instances = assets.Where(a => type.IsAssignableFrom(a.GetType())).ToList();
                    Assert.IsNotEmpty(instances, $"{type.Name} sends control but no asset of it ships");
                    foreach (var a in instances)
                    {
                        Assert.AreNotEqual(ControlKind.None, a.EmittedControl.Kind,
                            $"{a.name} calls SendControl but declares no EmittedControl; nothing would be sent.");
                        Assert.Greater(a.EmittedControl.Seconds, 0f, a.name);
                    }
                    checkedTypes++;
                }
            }
            Assert.GreaterOrEqual(checkedTypes, 5, "the ability scan went blind");

            // Root Egg sends nothing itself (its zone does) but must declare the root it causes.
            var egg = assets.OfType<RootEggAbilitySO>().Single();
            Assert.AreEqual(ControlKind.Root, egg.EmittedControl.Kind);
            Assert.AreEqual(egg.RootDuration, egg.EmittedControl.Seconds, 1e-6f);
        }

        // ---- Helpers ----------------------------------------------------------------------------

        private static IEnumerable<(string Path, string Line)> ProductionCodeLines()
        {
            foreach (var path in Directory.GetFiles(ScriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                if (path.Replace('\\', '/').Contains("/Editor/")) continue;
                foreach (var line in CodeLines(path)) yield return (path, line);
            }
        }

        private static string[] CodeLines(string path) =>
            File.ReadAllLines(path)
                .Select(l =>
                {
                    int slash = l.IndexOf("//", StringComparison.Ordinal);
                    return slash >= 0 ? l.Substring(0, slash) : l;
                })
                .ToArray();

        // ---- A root claim and the base wall: only a zone that vouches may clear it ----------------------------------

        private static ControlClaimRules.RootZoneEvidence VouchingZone(Vector3 victim) => new ControlClaimRules.RootZoneEvidence
        {
            SameAuthorityAsCaster = true, Center = victim, Radius = 1f, HasCasterAtSpawn = true, CasterAtSpawn = victim,
            SecondsSinceSeen = 0.1f, RemainingAtFirstSight = -1f,
        };

        private static ControlClaimRules.RootZoneScan Scan(params (ControlClaimRules.RootZoneEvidence zone, bool sampleCounts, bool walled)[] zones)
        {
            var scan = default(ControlClaimRules.RootZoneScan);
            var c = Shipped(ControlKind.Root);
            foreach (var (zone, sampleCounts, walled) in zones)
                ControlClaimRules.AddRootZone(ref scan, zone, sampleCounts, Vector3.zero, 0.5f, c, walled);
            return scan;
        }

        [Test]
        public void AVouchingWalledZone_IsNotClearedByAZoneThatDoesNotVouch()
        {
            var v = Vector3.zero;
            var walledZone = (VouchingZone(v), true, true);

            var stale = VouchingZone(v);
            stale.IdentityChanged = true;
            Assert.IsTrue(Scan(walledZone, (stale, true, false)).Walled, "voided evidence has no say");

            var expired = VouchingZone(v);
            expired.SecondsSinceSeen = 1000f;
            Assert.IsTrue(Scan(walledZone, (expired, true, false)).Walled, "an expired zone has no say");

            var elsewhere = VouchingZone(new Vector3(30f, 0f, 30f));
            elsewhere.CasterAtSpawn = elsewhere.Center;
            Assert.IsTrue(Scan(walledZone, (elsewhere, true, false)).Walled, "a zone that does not contain the victim has no say");

            Assert.IsTrue(Scan(walledZone, (VouchingZone(v), false, false)).Walled, "a sample older than the zone has no say");
        }

        [Test]
        public void OneVouchingZoneOnTheVictimsSide_ClearsTheWall_AndNoEvidenceIsNoWallCall()
        {
            var v = Vector3.zero;
            Assert.IsFalse(Scan((VouchingZone(v), true, true), (VouchingZone(v), true, false)).Walled);
            var none = Scan((VouchingZone(v), false, true));
            Assert.IsFalse(none.Vouched);
            Assert.IsFalse(none.Walled, "nothing vouched: the claim is judged on reach, as a rejection if it fails");
        }

        /// <summary>
        /// Maestro's ruling: an honest root landing just after the victim stepped into its base is REFUSED. History may vouch for
        /// the claim (blink and lag tolerance), but the wall is judged where the victim stands NOW, for every sample.
        /// </summary>
        [Test]
        public void AVictimNowHome_IsWalled_EvenIfAPastSampleWasOnTheZonesSide_SourceGuard()
        {
            string src = File.ReadAllText("Assets/_Game/Scripts/Gameplay/AbilityZone.cs");
            StringAssert.Contains("PlayerBase.WallBetween(z._seen.Center, current)", src);
            StringAssert.Contains("PlayerBase.WallBetween(r.Center, current)", src);
            StringAssert.Contains("AbilityZone.ScanRootZonesOf(caster, p, current, t, margin, c)",
                AssassinExecuteCreditTests.MethodBody(ControllerPath, "private ControlClaimRules.RootZoneScan ScanRootZones("));
        }

        [Test]
        public void TheRuling_ZoneOutsideVictimNowInside_IsWalled_AndSilent()
        {
            var baseCentre = new Vector2(20f, 20f);
            var zone = new Vector3(20f, 0f, 16f);
            var pastOutside = new Vector3(20f, 0f, 16.5f);
            var nowHome = new Vector3(20f, 0f, 19f);
            Assert.IsFalse(BaseWallRules.Blocks(zone, pastOutside, baseCentre, 2.5f), "fixture: the sample was on the zone's side");

            // The past sample vouches; the wall is asked of the current position, whichever sample vouched.
            var evidence = VouchingZone(pastOutside);
            evidence.Center = zone;
            evidence.CasterAtSpawn = zone;
            var scan = default(ControlClaimRules.RootZoneScan);
            ControlClaimRules.AddRootZone(ref scan, evidence, true, pastOutside, 1f, Shipped(ControlKind.Root),
                BaseWallRules.Blocks(zone, nowHome, baseCentre, 2.5f));
            Assert.IsTrue(scan.Vouched, "still evidence, so never a rejected RPC");
            Assert.IsTrue(scan.Walled, "and refused: the base is safe");

            string accept = AssassinExecuteCreditTests.MethodBody(ControllerPath, "private bool AcceptControlClaim(");
            int wall = accept.IndexOf("CrossedBaseWall(kind, caster)", StringComparison.Ordinal);
            Assert.Less(wall, accept.IndexOf("_log?.Warn", StringComparison.Ordinal), "a no-op, above the rejection line");
            StringAssert.Contains("_log?.Debug", accept.Substring(wall), "silent: Debug, nothing a merge counts");
        }

        [Test]
        public void TheScan_MergesEverySample()
        {
            var scan = default(ControlClaimRules.RootZoneScan);
            scan.Merge(new ControlClaimRules.RootZoneScan { Vouched = true });
            Assert.IsTrue(scan.Walled);
            scan.Merge(new ControlClaimRules.RootZoneScan { Vouched = true, Unwalled = true });
            Assert.IsFalse(scan.Walled);
        }

        /// <summary>
        /// Security review: the wall check looped every zone of the caster with an owner filter only, so an expired or unrelated
        /// zone cleared the wall for a claim a walled zone had vouched for. Effect and evidence must come from one loop.
        /// </summary>
        [Test]
        public void RootWallCheck_SharesTheVouchingLoop_NoZoneIsJudgedWithoutTheEvidenceFilters_SourceGuard()
        {
            string src = File.ReadAllText("Assets/_Game/Scripts/Gameplay/AbilityZone.cs");
            StringAssert.DoesNotContain("RootZonesAreWalledFrom", src, "a second loop over the zones can drift from ContainsRootOf's filters");
            Assert.AreEqual(4, Regex.Matches(src, @"PlayerBase\.WallBetween\((z\._seen|r)\.Center").Count,
                "the wall is read in the two vouching loops only, for the sample and for now");
            StringAssert.Contains("ControlClaimRules.AddRootZone(", src);
        }

        [Test]
        public void ASampleBehindAWall_CannotVouchPastIt_OnEitherLoop_SourceGuard()
        {
            string src = File.ReadAllText("Assets/_Game/Scripts/Gameplay/AbilityZone.cs");
            StringAssert.Contains("PlayerBase.WallBetween(z._seen.Center, point) || PlayerBase.WallBetween(z._seen.Center, current)", src);
            StringAssert.Contains("PlayerBase.WallBetween(r.Center, point) || PlayerBase.WallBetween(r.Center, current)", src);
        }
    }
}
