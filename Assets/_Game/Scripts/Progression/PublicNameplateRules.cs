namespace CluckWars.Progression
{
    /// <summary>
    /// What a player may show of another player's nameplate. The nameplate crosses the network as plain strings
    /// that a modified client could fill with anything, so the receiver shows only what it can recognise itself.
    /// </summary>
    /// <remarks>
    /// <b>Name.</b> Shown only when it is a name this build's own <see cref="NameGenerator"/> can make (its word lists,
    /// <c>#</c>, four digits). Names are generated, never typed, so there is no legitimate name that fails this; anything
    /// else (an older word list, a tampered string, an empty plate) is shown as the player's seat tag instead.
    /// <para>
    /// <b>Title.</b> Travels as a record key, never as text; the receiver looks the key up in its own records
    /// (<c>MatchStandings.PlateTitle</c>), so a key it does not know shows nothing. A peer can still wear the title of ANY record this build defines, including
    /// one it never earned: the receiver cannot check what was earned, so the title is cosmetic only and must never gate or
    /// reward anything.
    /// </para>
    /// This is the one contract type UI uses for it (ARCH-PRG-01 allowlist); the generator itself stays off the UI surface.
    /// </remarks>
    public static class PublicNameplateRules
    {
        /// <summary>True when <paramref name="name"/> may be shown as another player's name.</summary>
        public static bool IsShowableName(string name) => NameGenerator.IsGenerated(name);
    }
}
