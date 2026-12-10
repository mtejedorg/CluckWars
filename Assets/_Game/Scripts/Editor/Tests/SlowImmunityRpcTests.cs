using CluckWars.Abilities;
using CluckWars.Gameplay;
using NUnit.Framework;

namespace CluckWars.Tests
{
    /// <summary>
    /// BL-161: <c>ChickenController.RPC_ApplyAbilitySlow</c> and its Slow immunities, exercised through the decision path the
    /// RPC itself calls (<see cref="ControlClaimRules.BuildClaim"/>, <see cref="ControlClaimRules.Evaluate"/>,
    /// <see cref="ControlLanding"/>) by <see cref="ControlRpcHarness"/>, on the shipped Slow ability, passives and registry.
    /// What this cannot reach (Fusion dispatch, <c>RpcInfo</c>, wall geometry, networked timers) is listed on the harness;
    /// the guard test at the bottom pins the production RPC to the stages the harness runs.
    /// </summary>
    public sealed class SlowImmunityRpcTests
    {
        private const string ControllerPath = "Assets/_Game/Scripts/Gameplay/ChickenController.cs";

        private static SlowAbilitySO ShippedSlow() => TestAssets.LoadAllIn<SlowAbilitySO>(TestAssets.AbilitiesDir)[0];

        private static T Passive<T>(string name) where T : PassiveAbilitySO =>
            System.Linq.Enumerable.Single(TestAssets.LoadAllIn<T>(TestAssets.AbilitiesDir), p => p.name == name);

        /// <summary>The Slow bound <c>ChickenController</c> derives from the shipped registry.</summary>
        private static ControlClaimRules.Ceiling ShippedSlowCeiling()
        {
            var ceiling = ControlClaimRules.CeilingFor(TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath).All, ControlKind.Slow);
            Assert.IsTrue(ceiling.Known, "the shipped registry gave no Slow ceiling");
            Assert.Greater(ceiling.MaxSeconds, 0f, "no registered ability sends a timed Slow, so every claim would be refused");
            return ceiling;
        }

        /// <summary>An honest remote slow with the shipped Slow's authored numbers, in reach, on a plain victim.</summary>
        private static ControlRpcHarness Honest()
        {
            var slow = ShippedSlow();
            return new ControlRpcHarness
            {
                AuthoredSeconds = slow.SlowSeconds,
                Factor = slow.SlowFactor,
                Distance = 2f,
                Ceiling = ShippedSlowCeiling(),
            };
        }

        // ---- lands ----------------------------------------------------------------------------------------------

        [Test]
        public void HonestRemoteSlow_InReach_LandsForTheShippedSecondsAtTheShippedFactor()
        {
            var h = Honest();
            var slow = ShippedSlow();

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, r.Verdict);
            Assert.IsTrue(r.Landed);
            Assert.AreEqual(slow.SlowSeconds, r.Seconds, 1e-4f);
            Assert.AreEqual(h.Now + slow.SlowSeconds, r.Next.Until, 1e-4);
            Assert.AreEqual(slow.SlowFactor, r.Next.Factor, 1e-6f);
        }

        [Test]
        public void SoloLocalInvoke_ForACasterSimulatedHere_Lands()
        {
            var h = Honest();
            h.Sender = ControlSender.LocalInvoke_CasterSimulatedHere;

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, r.Verdict);
            Assert.IsTrue(r.Landed);
            Assert.AreEqual(h.Now + ShippedSlow().SlowSeconds, r.Next.Until, 1e-4);
        }

        // ---- immunities ----------------------------------------------------------------------------------------------

        [Test]
        public void ShieldWalk_AcceptsTheClaimButNothingLands()
        {
            var h = Honest();
            h.ShieldWalk = true;

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, r.Verdict, "the walk refuses the effect, not the claim");
            Assert.AreEqual(0f, r.Seconds);
            Assert.AreEqual(h.Current.Until, r.Next.Until, 0.0);
            Assert.AreEqual(h.Current.Factor, r.Next.Factor);
        }

        [Test]
        public void ShieldWalk_RefusesSlowsOnly_AStunStillLandsItsFullLength()
        {
            Assert.AreEqual(0f, ControlLanding.IncomingSeconds(3f, ControlKind.Slow, controlImmune: false, slowImmune: true, null, null));
            Assert.AreEqual(2f, ControlLanding.IncomingSeconds(2f, ControlKind.Stun, controlImmune: false, slowImmune: true, null, null), "a stun on the walk");
            Assert.AreEqual(2f, ControlLanding.IncomingSeconds(2f, ControlKind.Root, controlImmune: false, slowImmune: true, null, null), "a root on the walk");
            Assert.AreEqual(0f, ControlLanding.IncomingSeconds(2f, ControlKind.Stun, controlImmune: true, slowImmune: true, null, null), "the egg refuses everything");
        }

        [Test]
        public void Egg_NothingLands_AndARunningSlowIsKeptNotCleared()
        {
            var h = Honest();
            h.Egg = true;
            h.Current = new ControlReapplyRules.TimedSlow(0.4f, h.Now + 5.0);

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, r.Verdict);
            Assert.AreEqual(0f, r.Seconds);
            Assert.AreEqual(0.4f, r.Next.Factor);
            Assert.AreEqual(h.Now + 5.0, r.Next.Until, 0.0);
        }

        // ---- the victim's passive ------------------------------------------------------------------------------------

        [Test]
        public void SlipperyVictim_ShortensTheSlow_AndStoresTheFactorRaw()
        {
            var slippery = Passive<SlipperyPassiveSO>("Slippery");
            var h = Honest();
            h.VictimPassive = slippery;

            var r = h.Receive();

            Assert.AreEqual(ShippedSlow().SlowSeconds * slippery.Resist, r.Seconds, 1e-4f);
            Assert.AreEqual(ShippedSlow().SlowFactor, r.Next.Factor, 1e-6f, "Slippery weakens the factor per tick, not on landing");
        }

        [Test]
        public void BulwarkVictim_ShortensTheSlowByItsDurationMultiplier()
        {
            var bulwark = Passive<BulwarkPassiveSO>("Bulwark");
            var h = Honest();
            h.VictimPassive = bulwark;

            Assert.AreEqual(ShippedSlow().SlowSeconds * bulwark.DurationMultiplier, h.Receive().Seconds, 1e-4f);
        }

        [Test]
        public void RelentlessVictim_ShortensTheSlowByItsDurationMultiplier()
        {
            var relentless = Passive<RelentlessPassiveSO>("Relentless");
            var h = Honest();
            h.VictimPassive = relentless;

            Assert.AreEqual(ShippedSlow().SlowSeconds * relentless.DurationMultiplier, h.Receive().Seconds, 1e-4f);
        }

        [Test]
        public void RelentlessCaster_OnAPlainVictim_IsAcceptedByTheCeilingOfTheShippedPool_AndLandsTheLongerSlow()
        {
            // Relentless left the roster (2026-11-25), so the registry's own ceiling has an outgoing factor of 1 and would
            // refuse its x1.3 slow (WarriorSpecializationTests pins that). The honest-caller bound is therefore the shipped
            // pool with Relentless seated again, which is what the ceiling must cover the day it returns.
            var relentless = Passive<RelentlessPassiveSO>("Relentless");
            var h = Honest();
            var pool = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(
                TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath).All, new AbilityBaseSO[] { relentless }));
            h.Ceiling = ControlClaimRules.CeilingFor(pool, ControlKind.Slow);
            h.CasterPassive = relentless;
            float expected = ShippedSlow().SlowSeconds * relentless.OutgoingControlMultiplier;
            Assert.AreEqual(expected, h.SentSeconds, 1e-4f, "the caster sends the lengthened duration");

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, r.Verdict, "the bound must not reject a real Relentless slow");
            Assert.AreEqual(expected, r.Seconds, 1e-4f);
            Assert.AreEqual(h.Now + expected, r.Next.Until, 1e-4);
        }

        // ---- refused ---------------------------------------------------------------------------------------------------

        [Test]
        public void ForgedRemoteSender_IsRejected_AndNothingChanges()
        {
            var h = Honest();
            h.Sender = ControlSender.Remote_Forged;
            h.Current = new ControlReapplyRules.TimedSlow(0.7f, h.Now + 1.0);

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.NotAttributable, r.Verdict);
            Assert.IsFalse(r.Landed);
            Assert.AreEqual(0.7f, r.Next.Factor);
            Assert.AreEqual(h.Now + 1.0, r.Next.Until, 0.0);
        }

        [Test]
        public void LocalInvoke_WithoutSimulatingTheCaster_IsRejected()
        {
            var h = Honest();
            h.Sender = ControlSender.LocalInvoke_CasterNotSimulatedHere;

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.NotAttributable, r.Verdict);
            Assert.IsFalse(r.Landed);
        }

        [Test]
        public void CasterFarBeyondTheCeilingsReach_IsRejectedAsOutOfRange()
        {
            var h = Honest();
            h.Distance = h.Ceiling.MaxReach + 30f;

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.OutOfRange, r.Verdict);
            Assert.IsFalse(r.Landed);
        }

        [Test]
        public void AcceptedClaimAcrossABaseWall_IsALegalNoOp_NotARejection()
        {
            var h = Honest();
            h.CrossedBaseWall = true;
            h.Current = new ControlReapplyRules.TimedSlow(0.7f, h.Now + 1.0);

            var r = h.Receive();

            Assert.AreEqual(ControlClaimRules.Verdict.Accepted, r.Verdict);
            Assert.IsTrue(r.Walled);
            Assert.IsFalse(r.Landed);
            Assert.AreEqual(0.7f, r.Next.Factor);
            Assert.AreEqual(h.Now + 1.0, r.Next.Until, 0.0);
        }

        // ---- the guard: production runs the stages the harness runs ------------------------------------------------------

        [Test]
        public void ProductionRpc_RunsTheSameStagesAsTheHarness_SourceGuard()
        {
            string rpc = AssassinExecuteCreditTests.MethodBody(ControllerPath, "public void RPC_ApplyAbilitySlow(");
            int accept = rpc.IndexOf("AcceptControlClaim(nameof(RPC_ApplyAbilitySlow), ControlKind.Slow,", System.StringComparison.Ordinal);
            int land   = rpc.IndexOf("ControlLanding.LandAbilitySlow(", System.StringComparison.Ordinal);
            int until  = rpc.IndexOf("_abilitySlowUntil  = landed.Next.Until;", System.StringComparison.Ordinal);
            int factor = rpc.IndexOf("_abilitySlowFactor = landed.Next.Factor;", System.StringComparison.Ordinal);
            Assert.Greater(accept, -1, "the RPC no longer judges its claim");
            Assert.Greater(land, accept, "the landing must come after the claim is accepted");
            Assert.Greater(until, land, "the slow's expiry must come from the landing");
            Assert.Greater(factor, land, "the slow's factor must come from the landing");
            StringAssert.Contains("IsControlImmune, IsSlowImmune,", rpc, "both immunities reach the landing (the walk refuses slows only)");

            string judge = AssassinExecuteCreditTests.MethodBody(ControllerPath, "private ControlClaimRules.Verdict JudgeControl(");
            int build = judge.IndexOf("ControlClaimRules.BuildClaim(", System.StringComparison.Ordinal);
            int eval  = judge.IndexOf("ControlClaimRules.Evaluate(", System.StringComparison.Ordinal);
            Assert.Greater(build, -1, "JudgeControl no longer builds its claim through ControlClaimRules.BuildClaim");
            Assert.Greater(eval, build, "JudgeControl must evaluate the claim it built");

            StringAssert.Contains("ControlLanding.IncomingSeconds(",
                AssassinExecuteCreditTests.MethodBody(ControllerPath, "private float ApplyPassiveControlDuration("));
        }
    }
}
