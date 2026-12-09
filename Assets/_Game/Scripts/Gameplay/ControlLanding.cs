using CluckWars.Abilities;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// What a control effect does once it has been accepted on the victim's authority (BL-161): immunities, then the
    /// victim's passive, then the merge with what is already running. Pure and Runner-free.
    /// </summary>
    /// <remarks>
    /// This is the Runner-free half of <c>ChickenController.RPC_ApplyAbilitySlow</c>: the RPC itself calls it, and
    /// <c>ControlRpcHarness</c> (EditMode) feeds it the same plain facts, so the slow's decision is tested through the code
    /// that ships rather than through a text guard. Why a seam and not a live <c>NetworkRunner</c>: the project has no
    /// PlayMode assembly; Shared Mode needs the Photon cloud relay (network and AppId, absent from <c>unity test</c> batch
    /// runs); <c>GameMode.Single</c> runs offline but is one peer, so every RPC is a local invoke whose sender check is
    /// trivially true and a remote or forged sender cannot be delivered. See <c>docs/TESTING.md</c> "The control-RPC seam".
    /// </remarks>
    public static class ControlLanding
    {
        /// <summary>
        /// Seconds of a control effect that reach the victim: 0 under control immunity; 0 for a slow while slow-immune (the
        /// Shield's walk refuses slows only, so stun and root pass <paramref name="slowImmune"/> as false); otherwise the
        /// victim's passive decides (<see cref="PassiveAbilitySO.ModifyControlDuration"/>), or the seconds unchanged.
        /// </summary>
        public static float IncomingSeconds(float seconds, ControlKind kind, bool controlImmune, bool slowImmune,
            PassiveAbilitySO victimPassive, ChickenController self)
        {
            if (controlImmune) return 0f;
            if (kind == ControlKind.Slow && slowImmune) return 0f;
            return victimPassive != null ? victimPassive.ModifyControlDuration(seconds, kind, self) : seconds;
        }

        /// <summary>The outcome of landing one timed ability slow.</summary>
        public readonly struct AbilitySlowLanding
        {
            /// <summary>The seconds that reached the victim, after immunities and the passive (0: nothing landed).</summary>
            public readonly float Seconds;
            /// <summary>The slow the victim now runs: the merge of the one already running and the incoming one.</summary>
            public readonly ControlReapplyRules.TimedSlow Next;

            public AbilitySlowLanding(float seconds, ControlReapplyRules.TimedSlow next)
            {
                Seconds = seconds;
                Next = next;
            }
        }

        /// <summary>
        /// Lands a timed ability slow of <paramref name="duration"/> seconds and <paramref name="factor"/> on a victim whose
        /// running slow is <paramref name="current"/>. The factor is stored as sent: Slippery weakens it later, per tick, when
        /// the victim's speed is computed (<c>ChickenController.ApplyAbilitySlow</c> through <c>ResistedSlowFactor</c>), not here.
        /// </summary>
        public static AbilitySlowLanding LandAbilitySlow(ControlReapplyRules.TimedSlow current, float duration, float factor,
            double now, bool controlImmune, bool slowImmune, PassiveAbilitySO victimPassive, ChickenController self)
        {
            float seconds = IncomingSeconds(duration, ControlKind.Slow, controlImmune, slowImmune, victimPassive, self);
            var next = ControlReapplyRules.MergeSlow(current, new ControlReapplyRules.TimedSlow(factor, now + seconds), now);
            return new AbilitySlowLanding(seconds, next);
        }
    }
}
