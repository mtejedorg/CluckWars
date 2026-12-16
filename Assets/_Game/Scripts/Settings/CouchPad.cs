using UnityEngine;

namespace CluckWars.Settings
{
    /// <summary>
    /// Couch mode (feature/couch-tv): whether this phone is showing the controller-only view right now (a game with a TV
    /// SCREEN, this peer plays, and <see cref="PlayerPreferences.PadOnlyInTvGames"/> is on). Session state, never saved:
    /// <c>CouchPadView</c> sets it every frame. While it is on, moves fire on the tap like Quick Moves, because the aim
    /// preview is drawn on this phone only and the player is looking at the TV.
    /// </summary>
    public static class CouchPad
    {
        /// <summary>True while the controller-only view is showing.</summary>
        public static bool PadOnlyActive { get; set; }

        /// <summary>Quick Moves as the input actually applies it: the player's setting, or forced by the controller-only view.</summary>
        public static bool QuickMovesInEffect => PlayerPreferences.QuickMovesEnabled || PadOnlyActive;

        /// <summary>The pure rule: the controller-only view shows on a phone (it has the on-screen pad; a PC player keeps
        /// its view) when the game has a screen, this peer is not it, it plays a bird, and the player wants the pad only.</summary>
        public static bool ShowsPadOnly(bool onPhone, bool sessionHasScreen, bool localIsScreen, bool hasLocalBird, bool padOnlyPreferred) =>
            onPhone && sessionHasScreen && !localIsScreen && hasLocalBird && padOnlyPreferred;

        /// <summary>Whether the pad's view switch shows: on a phone that plays a bird in a game with a screen, in either view.</summary>
        public static bool ShowsSwitch(bool onPhone, bool sessionHasScreen, bool localIsScreen, bool hasLocalBird) =>
            onPhone && sessionHasScreen && !localIsScreen && hasLocalBird;

        /// <summary>The controller-only view's backdrop: the player's own colour, darkened so the white pad reads on it.</summary>
        public static Color Backdrop(Color playerColour) => Color.Lerp(playerColour, Color.black, 0.55f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => PadOnlyActive = false;
    }
}
