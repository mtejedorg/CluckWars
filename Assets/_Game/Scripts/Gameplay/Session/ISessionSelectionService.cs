using System;
using CluckWars.Abilities;
using CluckWars.Gameplay;

namespace CluckWars.Services
{
    /// <summary>
    /// How the local player wants to enter the upcoming match.
    /// </summary>
    public enum SessionMode
    {
        /// <summary>Single-player Fusion runner, no networking. Default for solo dev.</summary>
        Solo = 0,
        /// <summary>Shared Mode session — this client creates the session.</summary>
        Host = 1,
        /// <summary>Shared Mode session — this client joins an existing session by name.</summary>
        Join = 2,
    }

    /// <summary>
    /// Holds the local player's choices for the upcoming match: class, network mode,
    /// and session name. Bound app-wide in <c>ProjectInstaller</c> so the menu
    /// (Bootstrap scene) can write to it and the spawner / network service (Game
    /// scene) can read from it across the scene transition.
    /// </summary>
    public interface ISessionSelectionService
    {
        ChickenClass SelectedClass { get; set; }
        SessionMode Mode { get; set; }

        /// <summary>Session name used by Host / Join. Single LAN preset for the demo.</summary>
        string SessionName { get; set; }

        /// <summary>Class passive chosen by the local player. Mandatory in ADR 0003.</summary>
        PassiveAbilitySO Passive { get; set; }

        /// <summary>Ability the local player wants equipped in slot 0. Null = use prefab default.</summary>
        AbilityBaseSO Ability0 { get; set; }

        /// <summary>Ability the local player wants equipped in slot 1. Null = use prefab default.</summary>
        AbilityBaseSO Ability1 { get; set; }

        /// <summary>Ability the local player wants equipped in slot 2. Assassin (Combo passive) only. Null = use prefab default.</summary>
        AbilityBaseSO Ability2 { get; set; }

        /// <summary>Fourth ability slot, added with v0.7's four-slot loadouts.</summary>
        AbilityBaseSO Ability3 { get; set; }

        /// <summary>
        /// One-shot scene-load handoff: set by the post-match BACK TO LOBBY before it loads
        /// Bootstrap; <c>MenuUiController</c> reads it once on build, clears it, and opens
        /// straight onto THE COOP with the last setup instead of the main menu. This service is
        /// ProjectContext-scoped, so it survives the scene load with no static state to reset.
        /// </summary>
        bool OpenLobbyOnMenuLoad { get; set; }

        /// <summary>
        /// One-shot scene-load handoff like <see cref="OpenLobbyOnMenuLoad"/>, set by the in-match waiting
        /// room's CHANGE BIRD: the menu opens on PICK YOUR BIRD (the current selection kept) instead of the
        /// main menu or THE COOP. Read once and cleared by <c>MenuUiController</c>; it wins over
        /// <see cref="OpenLobbyOnMenuLoad"/> when both are set.
        /// </summary>
        bool OpenClassSelectOnMenuLoad { get; set; }

        /// <summary>
        /// One-shot scene-load handoff like <see cref="OpenLobbyOnMenuLoad"/> (CW-218): set by the match overlay when this
        /// peer lost its connection mid-session (<c>DisconnectRules.ShowsMenuNotice</c>); <c>MenuUiController</c> reads it
        /// once, clears it, and opens the "You were disconnected" sheet with REJOIN / BACK TO MENU over the main menu.
        /// </summary>
        bool DisconnectNoticeOnMenuLoad { get; set; }

        /// <summary>
        /// Seed of the solo corner permutation (<c>CornerAssignment</c>). The menu rolls it each time THE
        /// COOP opens in solo, so the lobby can colour every seat by the corner it will spawn on and
        /// <c>MatchBootstrapper</c> spawns from the same value (round-2 finding 1).
        /// </summary>
        int SoloCornerSeed { get; set; }

        /// <summary>
        /// Dev tools (<c>cw_botperks</c>): the specialization each solo bot must play in Fixed mode, by bot index; None or a
        /// missing entry rolls as usual. Null in every normal session.
        /// </summary>
        System.Collections.Generic.IReadOnlyList<ChickenSubclass> DevBotSubclasses { get; set; }

        /// <summary>
        /// Couch mode (TV SCREEN): this peer is the shared screen of an online session, which it hosts or joins with the
        /// code. It spawns no chicken and frames the whole arena; every online session keeps a seat for it. Ignored in
        /// <see cref="SessionMode.Solo"/> (<see cref="ScreenSeatRules.IsScreen"/>). The default body keeps test fakes compiling.
        /// </summary>
        bool TvScreen { get => false; set { } }

        /// <summary>
        /// Couch mode A3: when this peer hosts an online game, its START fills every corner no player took with a CPU bird
        /// (<see cref="ScreenSeatRules.BotCorners"/>). Picked in THE COOP (CPU FILL). Solo always has its bots. The default
        /// body keeps test fakes compiling.
        /// </summary>
        bool FillWithBots { get => false; set { } }

        /// <summary>
        /// Couch mode A3: when this peer hosts, its game is open, so FIND A GAME can bring online players into the free
        /// seats; off (the default), only people with the code join. The default body keeps test fakes compiling.
        /// </summary>
        bool OpenToOnline { get => false; set { } }

        /// <summary>
        /// The public nameplate the local player's chicken spawns with (D5b): the generated display name, or empty for
        /// none. Plain text written by <c>PublicPlateBridge</c> from the progression identity; <c>MatchBootstrapper</c>
        /// stamps it onto the chicken in <c>onBeforeSpawned</c>. Gameplay never reads progression itself (ARCH-PRG-01).
        /// </summary>
        string PublicPlateName { get; set; }

        /// <summary>
        /// The key of the record whose title the local player wears, or empty for none. A key, never display text:
        /// rivals resolve it against their own records.
        /// </summary>
        string PublicPlateTitleKey { get; set; }

        /// <summary>
        /// Asset name of the test arena the solo lobby picked (<c>MapVariantCatalog</c>), or empty for the usual arena. Only read for a solo
        /// match, and only while Dev Mode and its Map choice setting are on; an online session never uses it.
        /// </summary>
        string MapVariantName { get; set; }

        event Action<ChickenClass> OnSelectionChanged;
    }
}
