using System.Collections.Generic;
using CluckWars.Audio;
using CluckWars.Gameplay;
using CluckWars.Injection;
using CluckWars.Localization;
using CluckWars.Logging;
using CluckWars.Services;
using CluckWars.Settings;
using CluckWars.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace CluckWars.Visuals
{
    /// <summary>
    /// The leader crown's presentation adapter (Maestro, 2026-12-04, fun diagnosis H3: give everyone a leader to gang up on). Every frame it
    /// copies each bird's replicated <c>ChickenMatchStats.FoodDeposited</c> into <see cref="LeaderSeat"/>s and runs <see cref="LeaderCrownRules"/>;
    /// <c>MarkHudController.Leader</c> draws the crowns (over each crowned head, and on a crowned rival's floor arrow) and the top-centre
    /// "NEW LEADER!" banner from what this publishes. On every announced change it also plays the leader sting and a buzz.
    /// </summary>
    /// <remarks>
    /// <b>Everybody sees it</b>, the local player's own crown included (Maestro: "todos", "sí"). Local presentation only: no RPC, no networked
    /// field, nothing written; each peer computes from its own copy of the replicated totals and the 5 s hold settles any difference. One
    /// scene-level object like <see cref="LootFeedback"/>, created by the first <see cref="RivalIndicator"/> to wake, kept across scene loads
    /// and hard-cleared on any scene unload or whenever the match is not active (a new round starts with no crown).
    /// </remarks>
    [DefaultExecutionOrder(MarkFeedback.ExecutionOrder + 3)]
    public sealed class LeaderFeedback : MonoBehaviour
    {
        private const string Source = "LeaderFeedback";

        private static LeaderFeedback _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        /// <summary>Called by every <see cref="RivalIndicator"/> as it wakes. Play mode only.</summary>
        public static void EnsureForMatch()
        {
            if (_instance != null || !Application.isPlaying) return;
            var go = new GameObject("LeaderFeedback");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<LeaderFeedback>();
        }

        // ---- What the HUD reads -------------------------------------------------------------------------------------------

        /// <summary>The birds wearing the crown this frame (Unity null entries are skipped by the reader). Empty with no instance.</summary>
        public static IReadOnlyList<ChickenController> Crowned => _instance != null ? (IReadOnlyList<ChickenController>)_instance._crowned : System.Array.Empty<ChickenController>();

        /// <summary>Does <paramref name="chicken"/> wear the crown this frame?</summary>
        public static bool IsCrowned(ChickenController chicken)
        {
            if (_instance == null || chicken == null) return false;
            for (int i = 0; i < _instance._crowned.Count; i++)
                if (_instance._crowned[i] == chicken) return true;
            return false;
        }

        /// <summary>The crown's scale on <paramref name="chicken"/>'s head: a pop with an overshoot right after it landed there, 1 at rest.</summary>
        public static float CrownScale(ChickenController chicken)
        {
            if (_instance == null || chicken == null) return 1f;
            long id = LootFeedback.IdOf(chicken.Id);
            float since = _instance._crownedAt.TryGetValue(id, out float at) ? Time.unscaledTime - at : float.PositiveInfinity;
            return LeaderCrownRules.Pop(since, FeedbackTuning.LeaderCrownPopFrom, FeedbackTuning.LeaderCrownPopSeconds, PlayerPreferences.ReducedMotionEnabled);
        }

        /// <summary>The "NEW LEADER!" banner while it is up: its header, the leader's name (or the tied names) and the name colour.</summary>
        public static bool TryGetBanner(out string header, out string names, out Color colour, out float scale)
        {
            header = names = string.Empty;
            colour = Color.white;
            scale = 1f;
            if (_instance == null || !_instance._bannerUp) return false;
            header = _instance._bannerHeader;
            names = _instance._bannerNames;
            colour = _instance._bannerColour;
            scale = LeaderCrownRules.Pop(Time.unscaledTime - _instance._bannerAt, FeedbackTuning.LeaderBannerPopFrom, FeedbackTuning.LeaderCrownPopSeconds,
                PlayerPreferences.ReducedMotionEnabled);
            return true;
        }

        /// <summary>Diagnostics: the last change this peer announced (None before the first).</summary>
        public static LeaderChange LastAnnounced => _instance != null ? _instance._lastAnnounced : LeaderChange.None;

        // ---- State ----------------------------------------------------------------------------------------------------------

        private ILogService _log;
        private IAudioService _audio;
        private AudioRegistrySO _audioReg;
        private IHapticsService _haptics;

        private readonly LeaderCrownRules _rules = LeaderCrownRules.Shipped();
        private readonly List<LeaderSeat> _seats = new List<LeaderSeat>(8);
        private readonly List<ChickenController> _refs = new List<ChickenController>(8);
        private readonly List<ChickenController> _crowned = new List<ChickenController>(4);
        private readonly Dictionary<long, float> _crownedAt = new Dictionary<long, float>(4);
        private readonly Dictionary<ChickenController, ChickenMatchStats> _stats = new Dictionary<ChickenController, ChickenMatchStats>(8);

        private bool _bannerUp;
        private float _bannerAt;
        private string _bannerHeader = string.Empty, _bannerNames = string.Empty;
        private Color _bannerColour = Color.white;
        private LeaderChange _lastAnnounced;
        private bool _reportedMissingStats, _reportedMissingClip;

        [Inject]
        public void Construct(ILogService log, [InjectOptional] IAudioService audio, [InjectOptional] AudioRegistrySO audioReg,
                              [InjectOptional] IHapticsService haptics)
        {
            _log = log;
            _audio = audio;
            _audioReg = audioReg;
            _haptics = haptics;
        }

        private void Awake()
        {
            SelfInject.Ensure(this, _log != null);
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDisable() => HardClear();

        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            HardClear();
            if (_instance == this) _instance = null;
        }

        private void OnSceneUnloaded(Scene _) => HardClear();

        private void HardClear()
        {
            _rules.Reset();
            _crowned.Clear();
            _crownedAt.Clear();
            _stats.Clear();
            _bannerUp = false;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            bool running = gm != null && gm.Object != null && gm.Object.IsValid && gm.IsMatchRunning;
            if (!running)
            {
                // Intro, round end, lobby: no crown, no banner, no hold. The next round starts clean.
                if (_crowned.Count > 0 || _bannerUp || _rules.Crowned.Count > 0) HardClear();
                return;
            }

            Gather();
            float now = Time.unscaledTime;
            var change = _rules.Step(_seats, now);
            Publish(now);
            if (change == LeaderChange.NewLeader || change == LeaderChange.Tied) Announce(change, now);

            if (_bannerUp && now - _bannerAt >= FeedbackTuning.LeaderBannerSeconds) _bannerUp = false;
        }

        // ---- Gathering (replicated state -> seats) ---------------------------------------------------------------------------

        private void Gather()
        {
            _seats.Clear();
            _refs.Clear();
            var all = ChickenController.ActiveControllers;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c.Object == null || !c.Object.IsValid || c.IsDecoy) continue;
                var stats = StatsOf(c);
                if (stats == null || stats.Object == null || !stats.Object.IsValid) continue;
                _seats.Add(new LeaderSeat { Id = LootFeedback.IdOf(c.Id), Banked = stats.FoodDeposited });
                _refs.Add(c);
            }
        }

        private ChickenMatchStats StatsOf(ChickenController c)
        {
            if (_stats.TryGetValue(c, out var s) && s != null) return s;
            if (!c.TryGetComponent(out s))
            {
                if (!_reportedMissingStats)
                {
                    _reportedMissingStats = true;
                    _log?.Error(Source, $"{c.name} has no ChickenMatchStats: it can never wear the leader crown (prefab wiring).");
                }
                return null;
            }
            _stats[c] = s;
            return s;
        }

        /// <summary>The rules' crowned ids, as chickens; a newly crowned id gets its pop start time, an uncrowned one loses it.</summary>
        private void Publish(float now)
        {
            _crowned.Clear();
            var ids = _rules.Crowned;
            for (int i = 0; i < ids.Count; i++)
            {
                for (int s = 0; s < _seats.Count; s++)
                {
                    if (_seats[s].Id != ids[i]) continue;
                    _crowned.Add(_refs[s]);
                    if (!_crownedAt.ContainsKey(ids[i])) _crownedAt[ids[i]] = now;
                    break;
                }
            }
            if (_crownedAt.Count > _crowned.Count)
            {
                _stale.Clear();
                foreach (var kv in _crownedAt)
                    if (!_rules.IsCrowned(kv.Key)) _stale.Add(kv.Key);
                for (int i = 0; i < _stale.Count; i++) _crownedAt.Remove(_stale[i]);
            }
        }

        private readonly List<long> _stale = new List<long>(4);

        // ---- The announcement -----------------------------------------------------------------------------------------------

        private void Announce(LeaderChange change, float now)
        {
            _lastAnnounced = change;
            _bannerHeader = UiText.Get(change == LeaderChange.Tied ? UiKeys.HudBannerLeaderTied : UiKeys.HudBannerLeaderNew);
            string names = null;
            for (int i = 0; i < _crowned.Count; i++)
            {
                var c = _crowned[i];
                if (c == null) continue;
                string name = MatchStandings.DisplayName(c.HasInputAuthority, c.IsBot, c.Class, c.HomeCornerIndex);
                names = names == null ? name : UiText.Format(UiKeys.HudBannerLeaderPair, ("a", names), ("b", name));
            }
            _bannerNames = names ?? string.Empty;
            // One leader: its player colour. A tie: the crown's gold (no single colour is right).
            _bannerColour = _crowned.Count == 1 && _crowned[0] != null ? PlayerPalette.ForCorner(_crowned[0].HomeCornerIndex) : FeedbackTuning.LootGoldColor;
            _bannerAt = now;
            _bannerUp = true;

            var clip = _audioReg != null ? _audioReg.LeaderChange : null;
            if (!AudioRegistrySO.TryPlay(_audio, clip, FeedbackTuning.LeaderStingVolume) && !_reportedMissingClip)
            {
                _reportedMissingClip = true;
                _log?.Warn(Source, "AudioRegistry.LeaderChange is empty (or there is no audio service): the leader change is silent.");
            }
            _haptics?.Buzz(HapticKind.HuntLive);
            _log?.Info(Source, $"Leader {change}: {_bannerNames} (held {FeedbackTuning.LeaderCrownHoldSeconds:0.#} s).");
        }
    }
}
