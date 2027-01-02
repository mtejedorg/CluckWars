namespace CluckWars.Networking
{
    /// <summary>
    /// The game's network protocol version (BL-218): ONE integer, bumped BY HAND in the same commit that changes a <c>[Networked]</c> property or an
    /// <c>[Rpc]</c> signature, so builds whose networked layouts differ never share a room. It is not the build number: two dev builds of the same
    /// protocol must still meet. <c>FusionNetworkService</c> hands <see cref="AppVersion"/> to Photon as the app version, and Photon only matches
    /// clients that carry the same one. The guard test <c>NetworkProtocolTests</c> fails when the set of networked members changes and this number does not.
    /// </summary>
    public static class NetworkProtocol
    {
        /// <summary>
        /// 1: every build before the loot mark (its app version was empty). 2: <c>ThiefLoot</c> on the chicken, seven new networked properties and the
        /// marked-steal RPCs (BL-217). 3: the Peck's fresh state on every chicken (<c>AbilityController.FedTick</c>, <c>FedStateId</c>, <c>FreshStateId</c>, <c>BittenStateId</c>, <c>RPC_MarkBitten</c>) for the Enforcer and its hit-steal sibling, plus the state of <c>ChickenHitSteal</c> (<c>HitStealEventId</c>, <c>LastHitVictim</c>, <c>LastHitTake</c>) and <c>EnforcerDebts</c> (the debt arrays, the three event ids, one victim field per event id, <c>LastCashBonus</c>) (BL-226). 4: the public nameplate on every human's chicken (<c>ChickenController.PlateName</c>, <c>PlateTitleKey</c>, two <c>NetworkString&lt;_32&gt;</c> set once in <c>onBeforeSpawned</c>; D5b). 5: reserved by feature/couch-tv (never reuse it for another layout). 6: the Enforcer's FRESH! and debt pops name every victim of one tick: <c>EnforcerDebts.FreshHitVictims</c> and <c>DebtGainedVictims</c> (two <c>NetworkArray&lt;NetworkBehaviourId&gt;</c> of <c>Slots</c>) replace <c>FreshHitVictim</c> and <c>DebtGainedVictim</c> (BL-313). 7: <c>GameManager.ScreenPlayer</c>, the couch-mode TV SCREEN (feature/couch-tv; it held 5 before develop took 6). Bump it, then update the fingerprint in <c>NetworkProtocolTests</c> (the failing test prints the new value).
        /// </summary>
        public const int Version = 7;

        /// <summary>What Photon matches on: <c>p</c> plus <see cref="Version"/>.</summary>
        public static string AppVersion => "p" + Version;

        /// <summary>
        /// Name (no extension) of the optional <c>Resources</c> text file that tags a test-map-variant build. The Photon app version is chosen at
        /// StartGame from the Bootstrap scene, before the game scene (and its map variant slot) exists, so the tag travels in a file the editor
        /// menu <c>Cluck Wars/Map/Test variant</c> writes together with the scene slot. Absent in every shipped build.
        /// </summary>
        public const string VariantTagResource = "TestMapVariant";

        /// <summary>
        /// The app version of a build that plays a test map variant: <see cref="AppVersion"/> plus <c>-</c> and the tag, so builds with different
        /// geometry never share a room. A null or blank tag (the shipped arena) gives plain <see cref="AppVersion"/>.
        /// </summary>
        public static string AppVersionFor(string variantTag)
        {
            string tag = variantTag == null ? "" : variantTag.Trim();
            return tag.Length == 0 ? AppVersion : AppVersion + "-" + tag;
        }
    }
}
