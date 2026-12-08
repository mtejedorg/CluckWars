using System;
using System.Threading.Tasks;
using Fusion;

namespace CluckWars.Networking
{
    /// <summary>
    /// All Fusion runner lifecycle goes through this service. Game systems consume the
    /// <see cref="Runner"/> property after <see cref="OnRunnerReady"/> fires; they should
    /// not new up <c>NetworkRunner</c> directly.
    /// </summary>
    public interface INetworkService
    {
        bool IsRunning { get; }

        /// <summary>
        /// True once <c>StartGame</c> has completed successfully (<see cref="OnRunnerReady"/> has fired) and
        /// until the runner shuts down. <see cref="IsRunning"/> turns true earlier, while <c>StartGame</c> is
        /// still connecting; spawning in that window throws inside Fusion and leaves a dead object behind.
        /// </summary>
        bool IsReady { get; }

        /// <summary>The active runner. Null until <see cref="OnRunnerReady"/> fires.</summary>
        NetworkRunner Runner { get; }

        /// <summary>Single-player offline session (Fusion <c>GameMode.Single</c>) — used in Phase 1 dev.</summary>
        Task StartSoloAsync();

        /// <summary>Hosts a Shared Mode session that other LAN clients can join by name.</summary>
        Task StartHostAsync(string sessionName);

        /// <summary>Joins an existing Shared Mode session by name.</summary>
        Task JoinSessionAsync(string sessionName);

        /// <summary>
        /// Couch mode A3: hosts a session that is either private (joined by its code only) or open, so FIND A GAME can put
        /// online players in its free seats. The default body hosts as <see cref="StartHostAsync(string)"/> (test fakes).
        /// </summary>
        Task StartHostAsync(string sessionName, bool openToOnline) => StartHostAsync(sessionName);

        /// <summary>
        /// Couch mode A3, FIND A GAME: joins a random open session of this protocol, or opens a new open one when there is
        /// none. The session's real name is the runner's <c>SessionInfo.Name</c> once it starts. The default body joins by
        /// an empty name (test fakes).
        /// </summary>
        Task JoinRandomAsync() => JoinSessionAsync(null);

        Task ShutdownAsync();

        /// <summary>Fires once after a successful <c>StartGame</c>.</summary>
        event Action<NetworkRunner> OnRunnerReady;

        /// <summary>Fires when a player joins the runner (including the local player in Single mode).</summary>
        event Action<NetworkRunner, PlayerRef> OnPlayerJoined;

        /// <summary>Fires when a player leaves the runner.</summary>
        event Action<NetworkRunner, PlayerRef> OnPlayerLeft;

        /// <summary>Fires after the runner shuts down, normal or otherwise.</summary>
        event Action<ShutdownReason> OnShutdown;

        /// <summary>
        /// The transport's reason from the last <c>OnDisconnectedFromServer</c> of the current / last runner, or null when
        /// none arrived. Fusion reports it before <see cref="OnShutdown"/>, so a shutdown handler can read it: a
        /// backgrounded phone shows <c>Timeout</c> here while the shutdown says <c>DisconnectedByPluginLogic</c> (CW-218).
        /// Cleared when a new runner starts.
        /// </summary>
        Fusion.Sockets.NetDisconnectReason? LastDisconnectReason { get; }
    }
}
