using CluckWars.Abilities;
using CluckWars.Gameplay;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>Who delivers the RPC to the victim's state authority (the facts <c>RpcInfo</c> carries).</summary>
    internal enum ControlSender
    {
        /// <summary>Invoked on the peer that simulates the caster: solo play, a bot on the master, a peer's own chicken.</summary>
        LocalInvoke_CasterSimulatedHere,
        /// <summary>Received from the caster's state authority: an honest remote peer.</summary>
        Remote_FromCastersAuthority,
        /// <summary>Received from a third peer that names someone else's chicken as the caster.</summary>
        Remote_Forged,
        /// <summary>Invoked locally for a caster this peer does not simulate.</summary>
        LocalInvoke_CasterNotSimulatedHere,
    }

    /// <summary>What the victim's authority did with one control RPC.</summary>
    internal readonly struct ControlRpcOutcome
    {
        public readonly ControlClaimRules.Verdict Verdict;
        /// <summary>Accepted, then a base wall stood between them: a legal no-op, not a rejection.</summary>
        public readonly bool Walled;
        /// <summary>The landing step ran (accepted and not walled). It may still land 0 s (immunity).</summary>
        public readonly bool Landed;
        /// <summary>Seconds that reached the victim; 0 unless <see cref="Landed"/>.</summary>
        public readonly float Seconds;
        /// <summary>The victim's slow after the RPC; the unchanged current slow when nothing landed.</summary>
        public readonly ControlReapplyRules.TimedSlow Next;

        public ControlRpcOutcome(ControlClaimRules.Verdict verdict, bool walled, bool landed, float seconds,
            ControlReapplyRules.TimedSlow next)
        {
            Verdict = verdict;
            Walled = walled;
            Landed = landed;
            Seconds = seconds;
            Next = next;
        }
    }

    /// <summary>
    /// Plays "the victim's state authority receiving <c>ChickenController.RPC_ApplyAbilitySlow</c>" in EditMode (BL-161).
    /// </summary>
    /// <remarks>
    /// <b>What it emulates.</b> The RPC's decision path, in production's order, on plain facts:
    /// <c>ControlClaimRules.BuildClaim</c> (what <c>JudgeControl</c> builds) -> <c>ControlClaimRules.Evaluate</c> against the
    /// shipped ceiling -> a rejected claim changes nothing -> an accepted claim across a base wall is a legal no-op ->
    /// <c>ControlLanding.LandAbilitySlow</c> (immunities, the victim's passive, the merge). Every step is the production
    /// function, not a copy; only the gathering of facts is replaced. The sent duration is what the caster side sends:
    /// <c>ControlClaimRules.OutgoingSeconds</c> (Relentless lengthens it), the call <c>ChickenController.SendControlFrom</c> makes.
    /// <para>
    /// <b>Why not a live NetworkRunner.</b> The project has no PlayMode assembly; Shared Mode needs the Photon cloud relay
    /// (network and AppId, absent from <c>unity test</c> batch runs); <c>GameMode.Single</c> is one peer, so every RPC is a
    /// local invoke whose sender check is trivially true: it cannot deliver a remote or forged sender, and spawning the real
    /// chicken prefab pulls in the whole Zenject and scene graph.
    /// </para>
    /// <para>
    /// <b>What it cannot cover:</b> Fusion's RPC dispatch and weaving, the construction of <c>RpcInfo</c>,
    /// <c>Runner.TryFindBehaviour</c>, the geometry behind <c>PlayerBase.WallBetween</c> (a bool here), and the
    /// <c>[Networked]</c> timer reads behind <c>IsSlowImmune</c> (a bool here). <c>SlowImmunityRpcTests</c>'s guard test pins
    /// the production RPC to these same stages, so the two cannot drift apart unnoticed.
    /// </para>
    /// </remarks>
    internal sealed class ControlRpcHarness
    {
        // ---- the call ----
        public ControlSender Sender = ControlSender.Remote_FromCastersAuthority;
        /// <summary>Authored duration and factor the caster's ability sends; its passive lengthens the duration.</summary>
        public float AuthoredSeconds;
        public float Factor;
        public PassiveAbilitySO CasterPassive;
        public float Distance = 2f;
        public bool CrossedBaseWall;
        /// <summary>Shipped ceiling by default (the registry's Slow bound, as <c>ChickenController</c> derives it).</summary>
        public ControlClaimRules.Ceiling Ceiling;

        // ---- the victim ----
        public bool ShieldWalk;
        public bool Egg;
        public PassiveAbilitySO VictimPassive;
        public ControlReapplyRules.TimedSlow Current = default;
        public double Now = 100.0;

        // ---- sane defaults for the facts that only widen the range margin ----
        public float DriftSpeed = 8f;
        public float TickSeconds = 1f / 32f;
        /// <summary>Remote latency; defaults to the floor a remote sender gets. A local invoke has none.</summary>
        public float RemoteLatency = ExecuteRules.RemoteLatency(0f);

        /// <summary><c>IsSlowImmune</c>: the egg (control immunity) or the Shield's walk.</summary>
        public bool SlowImmune => Egg || ShieldWalk;

        /// <summary>The seconds the caster sends: the authored duration, lengthened by the caster's passive.</summary>
        public float SentSeconds => ControlClaimRules.OutgoingSeconds(ControlEmission.Slow(AuthoredSeconds, Factor), CasterPassive);

        public ControlRpcOutcome Receive()
        {
            float sent = SentSeconds;
            bool local = Sender == ControlSender.LocalInvoke_CasterSimulatedHere || Sender == ControlSender.LocalInvoke_CasterNotSimulatedHere;
            var obs = new ControlClaimRules.Observation
            {
                CasterResolved = true,
                IsInvokeLocal = local,
                CasterSimulatedHere = Sender == ControlSender.LocalInvoke_CasterSimulatedHere,
                SenderIsCasterAuthority = Sender == ControlSender.Remote_FromCastersAuthority,
                CasterDrift = DriftSpeed,
                VictimDrift = DriftSpeed,
                SenderLatency = local ? 0f : RemoteLatency,
                TickSeconds = TickSeconds,
                CasterPosition = Vector3.zero,
                VictimPosition = new Vector3(Distance, 0f, 0f),
            };

            var claim = ControlClaimRules.BuildClaim(ControlKind.Slow, sent, Factor, obs);
            var verdict = ControlClaimRules.Evaluate(claim, Ceiling);
            if (verdict != ControlClaimRules.Verdict.Accepted)
                return new ControlRpcOutcome(verdict, walled: false, landed: false, seconds: 0f, next: Current);
            if (CrossedBaseWall)
                return new ControlRpcOutcome(verdict, walled: true, landed: false, seconds: 0f, next: Current);

            var landing = ControlLanding.LandAbilitySlow(Current, sent, Factor, Now, controlImmune: Egg, slowImmune: SlowImmune, VictimPassive, self: null);
            return new ControlRpcOutcome(verdict, walled: false, landed: true, seconds: landing.Seconds, next: landing.Next);
        }
    }
}
