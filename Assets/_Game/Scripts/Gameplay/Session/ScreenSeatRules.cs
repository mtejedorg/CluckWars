namespace CluckWars.Services
{
    /// <summary>
    /// Couch mode (TV SCREEN, feature/couch-tv): the pure rules for a peer that is the shared screen of a session. Any
    /// online session can take one (Maestro, 2026-12-08): the screen either hosts it or joins it with the code. It is a
    /// real Fusion player (it needs a PlayerRef to be in the session) that never gets a chicken, so the seat count and
    /// every "each player has a chicken" check must leave it out.
    /// </summary>
    public static class ScreenSeatRules
    {
        /// <summary>True when this peer is the shared screen: TV SCREEN was picked AND the session is online (it hosts
        /// or joins). A stale flag on a Solo selection never turns a player into a screen.</summary>
        public static bool IsScreen(SessionMode mode, bool tvScreen) => tvScreen && mode != SessionMode.Solo;

        /// <summary>Capacity of a session this peer creates: the match's player count plus one seat that a TV screen can
        /// take, in every online session, so a screen can always join (Solo has no seats to share).</summary>
        public static int SessionSeats(int maxPlayers, bool online) => online ? maxPlayers + 1 : maxPlayers;

        /// <summary>Whether the authority takes a screen claim from a peer: when the session has no screen yet, or its
        /// screen has left. A second TV is refused (one screen per session).</summary>
        public static bool AcceptsScreenClaim(bool hasScreen, bool screenStillHere) => !hasScreen || !screenStillHere;

    }
}
