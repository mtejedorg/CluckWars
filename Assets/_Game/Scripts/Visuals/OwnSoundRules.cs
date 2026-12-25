namespace CluckWars.Visuals
{
    /// <summary>
    /// The audience rule for a chicken's OWN one-shot sounds: the cast sound and the deposit sound (A04,
    /// architecture audit 2026-11-12). Pure, tested.
    /// </summary>
    /// <remarks>
    /// <b>Heard only on the peer of the human who drives that chicken.</b> Not for a bot, not for a rival, not for a
    /// Doppelganger decoy (which shares its caster's input authority). These are 2D confirmation sounds for the
    /// player's own action: the cast and deposit sounds, the hit-confirm / whiff one-shots (E1) and the
    /// <c>AbilityCue</c> sounds (cancel, fizzle, cargo full, expire).
    /// <para>
    /// Before A04 both were played by gameplay on whichever peer held the chicken's state authority. For a human's
    /// own chicken that is the same peer, so nothing changes for it. For bots it was the master client (and the
    /// solo player), who heard every bot's cast and deposit while the other clients heard none: with this rule
    /// nobody hears a bot's.
    /// </para>
    /// </remarks>
    public static class OwnSoundRules
    {
        public static bool IsAudible(bool hasInputAuthority, bool isBot, bool isDecoy) =>
            hasInputAuthority && !isBot && !isDecoy;

        /// <summary>
        /// One victim sound per impact. A single hit can reach <c>HitFeedback.TriggerVictimHit</c> through more than one
        /// sink in the same moment (the knockback edge, a control-state edge, the cargo loss), and each would play its own
        /// sound. Within <paramref name="window"/> seconds of the last victim sound only a first cargo loss still plays,
        /// because losing food is news the hit sound does not carry; a repeat of either sound is dropped.
        /// </summary>
        public static bool VictimSoundPlays(CluckWars.Audio.SfxId sound, float sinceLast, CluckWars.Audio.SfxId last, float window)
        {
            if (sinceLast >= window) return true;
            return sound == CluckWars.Audio.SfxId.CargoLost && last != CluckWars.Audio.SfxId.CargoLost;
        }
    }
}
