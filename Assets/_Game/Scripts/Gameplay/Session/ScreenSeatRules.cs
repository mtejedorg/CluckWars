namespace CluckWars.Services
{
    /// <summary>
    /// Couch mode (TV SCREEN, feature/couch-tv): the pure rules for a peer that hosts the session as the shared screen.
    /// The screen is a real Fusion player (it needs a PlayerRef to run the session and own the GameManager) that never
    /// gets a chicken, so the seat count and every "each player has a chicken" check must leave it out.
    /// </summary>
    public static class ScreenSeatRules
    {
        /// <summary>True when this peer is the shared screen: TV SCREEN was picked AND it hosts. A stale flag on a
        /// Solo or Join selection never turns a player into a screen.</summary>
        public static bool IsScreen(SessionMode mode, bool tvScreen) => tvScreen && mode == SessionMode.Host;

        /// <summary>Session capacity: the match's player count plus one seat for the screen when there is one.</summary>
        public static int SessionSeats(int maxPlayers, bool screen) => screen ? maxPlayers + 1 : maxPlayers;

    }
}
