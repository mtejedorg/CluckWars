using System;
using System.Collections.Generic;
using System.IO;
using CluckWars.Audio;
using CluckWars.Balance;
using CluckWars.Diagnostics;
using CluckWars.Gameplay;
using CluckWars.Input;
using CluckWars.Logging;
using CluckWars.Progression;
using CluckWars.Services;
using CluckWars.Settings;
using CluckWars.UI;
using CluckWars.Visuals;
using UnityEngine;
using Zenject;

namespace CluckWars.Installers
{
    /// <summary>
    /// App-wide bindings. Lives as a component on
    /// <c>Assets/_Game/Resources/ProjectContext.prefab</c> — Zenject auto-loads that
    /// prefab the first time any container is resolved. Anything bound here survives
    /// scene loads and is shared by every <c>SceneContext</c>.
    /// </summary>
    public sealed class ProjectInstaller : MonoInstaller<ProjectInstaller>
    {
        private const string Source = "ProjectInstaller";

        [Header("Logging")]
        [Tooltip("Minimum level emitted by ILogService. Default Verbose during dev; raise for builds.")]
        [SerializeField] private LogLevel _logMinLevel = LogLevel.Verbose;

        [Header("Static Data")]
        [Tooltip("Drop the ChickenClassRegistry asset here so Game-scene systems can resolve it.")]
        [SerializeField] private ChickenClassRegistrySO _chickenClassRegistry;

        [Tooltip("Drop the OracleMap asset here (Assets/_Game/Data/Balance/OracleMap.asset): the baked arena the dev-tools balance editor's oracle check reads. If null, that check reports that it cannot run; nothing else changes.")]
        [SerializeField] private OracleMapSO _oracleMap;

        [Tooltip("Drop the AudioRegistry asset here so audio cues resolve. If null, an empty runtime instance is bound and all SFX are silent.")]
        [SerializeField] private AudioRegistrySO _audioRegistry;

        [Tooltip("Drop the UiAudio asset here (menu sound set, Assets/_Game/Data/UiAudio.asset). If null, an empty instance is bound and MenuAudio warns once and stays silent.")]
        [SerializeField] private UiAudioSO _uiAudio;

        [Tooltip("Drop the PrefabRegistry asset here so runtime-spawned NetworkObjects (chicken, base, pile, pickup, GameManager) resolve from one place instead of scattered slots.")]
        [SerializeField] private PrefabRegistrySO _prefabRegistry;

        [Tooltip("Drop the ColorScheme asset here so HUD / food / button colors come from one palette instead of inline literals. If null, an empty instance is bound with its built-in defaults.")]
        [SerializeField] private ColorSchemeSO _colorScheme;

        [Tooltip("Drop the AbilityRegistry asset here (created via Cluck Wars / Ability Registry). " +
                 "Populates the global ability pool for the character-select screen (GDD v0.3 §7.1).")]
        [SerializeField] private AbilityRegistrySO _abilityRegistry;

        [Tooltip("Drop the MatchConfig asset here. This is the ONLY serialized reference to it in " +
                 "the project — the Bootstrap menu lobby and the Game-scene match systems both read " +
                 "it from this one slot, so the advertised rules and the played rules cannot drift.")]
        [SerializeField] private MatchConfigSO _matchConfig;

        [Tooltip("Drop the FencePerformanceMeshes asset here (Assets/_Game/Data/FencePerformanceMeshes.asset): the lighter fence panels " +
                 "FencePerformanceSwap draws while Performance Mode is on. If null, an empty instance is bound, the swap logs an error " +
                 "and Performance Mode keeps the full fence.")]
        [SerializeField] private FencePerformanceMeshesSO _fencePerformanceMeshes;

        [Tooltip("Drop the ProgressionConfig asset here (Assets/_Game/Data/Progression). The Grain " +
                 "earn constants. The balance is re-derived from it on every load, so it must be the " +
                 "authored asset, not the SO's code defaults.")]
        [SerializeField] private ProgressionConfigSO _progressionConfig;

        [Tooltip("Drop the FeedbackPalette asset here (Assets/_Game/Data/FeedbackPalette.asset): the state colours and per-job " +
                 "ability accents (spec D3a). If null, the palette's built-in defaults (the pre-palette colours) apply and a warning is logged.")]
        [SerializeField] private FeedbackPaletteSO _feedbackPalette;

        [Header("Balance (live-ops, UGS Remote Config)")]
        [Tooltip("Remote Config environment id the DEV-TOOLS builds (Editor, Test Session) read the 'balance' key from. " +
                 "Dashboard: Project settings > Environments. Empty = the environment of the UGS sign-in (project default).")]
        [SerializeField] private string _balanceDevEnvironmentId = "";

        [Tooltip("Remote Config environment id PRODUCTION builds read the 'balance' key from. Empty = the environment of " +
                 "the UGS sign-in (project default, normally 'production').")]
        [SerializeField] private string _balanceProductionEnvironmentId = "";

        public override void InstallBindings()
        {
            // Logger built and bound first, so this installer reports its own missing slots through it (DI-6:
            // no Debug.Log outside the logging service).
            ILogService log = new UnityLogService(_logMinLevel);
            Container.Bind<ILogService>().FromInstance(log).AsSingle();

            // Session stamp (test-session instrumentation, always on): one "Session sha=.. device=.." line at boot and a
            // "SessionChange" line when the quality tier / Performance Mode changes. Ties every log file to a build + device.
            Container.BindInterfacesTo<SessionStamp>().AsSingle().NonLazy();

            // UGS: real service when the packages are present; NullUGSService in
            // offline/demo builds (define UGS_DISABLED in Project Settings to force null).
#if UGS_DISABLED
            Container.Bind<IUGSService>().To<NullUGSService>().AsSingle();
#else
            Container.Bind<IUGSService>().To<UGSService>().AsSingle();
#endif

            // UnityAudioService lives under the ProjectContext transform so its
            // AudioSources survive scene loads. NullAudioService can still be bound
            // here in headless / test builds.
            Container.Bind<IAudioService>()
                .FromMethod(ctx => new UnityAudioService(transform,
                    ctx.Container.Resolve<ILogService>(), ctx.Container.Resolve<AudioRegistrySO>()))
                .AsSingle();

            // Input: keyboard/mouse + on-screen touch HUD + gamepad compose into one provider so the
            // local player can drive the chicken from either source. The touch HUD is
            // dormant until the Game scene's TouchControlsHud builds itself; on PC the
            // keyboard side dominates, on mobile the touch side does.
            // A dev-tools build adds the auto-test's fake player (cw_autoplay) as one more provider: dormant unless the
            // auto-test switches it on, and it only ever produces device-like input on this peer.
            bool devTools = DevTools.Available;
            if (devTools) Container.Bind<AutoPlayInputProvider>().FromMethod(_ => new AutoPlayInputProvider()).AsSingle();
            Container.Bind<IInputProvider>()
                .FromMethod(ctx => devTools
                    ? new CompositeInputProvider(
                        new KeyboardInputProvider(),
                        new TouchInputProvider(),
                        new GamepadInputProvider(),
                        ctx.Container.Resolve<AutoPlayInputProvider>())
                    : new CompositeInputProvider(
                        new KeyboardInputProvider(),
                        new TouchInputProvider(),
                        new GamepadInputProvider()))
                .AsSingle();

            // Test-session instrumentation (docs/TEST_SESSION_PLAN_2026-10.md §2). Breadcrumbs (first-use marks, scene-load
            // bookkeeping) are always on; the probes and the auto-test exist only in a dev-tools build. A build without them
            // still says so once if someone passes cw_* auto-test keys.
            Container.BindInterfacesTo<RevealBreadcrumbs>().AsSingle().NonLazy();
            if (devTools) InstallDiagnostics();
            else Container.BindInterfacesTo<AutoTestGuard>().AsSingle().NonLazy();

            // Haptics (Phase 6, A9): the real vibrator on an Android player, nothing anywhere else (desktop, the Editor,
            // tests). The policy (Buzz When Hit, the 200 ms gap) is HapticsService; the device is the platform part.
            Container.Bind<IHapticsService>()
                .FromMethod(ctx => Application.platform == RuntimePlatform.Android
                    ? (IHapticsService)new HapticsService(
                        new AndroidHapticDevice(ctx.Container.Resolve<ILogService>()),
                        () => PlayerPreferences.BuzzWhenHitEnabled,
                        () => Time.unscaledTime)
                    : new NullHapticsService())
                .AsSingle();

            // Frame pacing (Phase 8 A7): Application.targetFrameRate = 30 on Android, left at the default
            // elsewhere (PC paces with the PC quality level's vSyncCount = 1). Runs once at boot.
            Container.BindInterfacesTo<FrameRateInitializer>().AsSingle().NonLazy();

            // Cross-scene mutable state for menu → match handoff.
            Container.Bind<ISessionSelectionService>().To<SessionSelectionService>().AsSingle();

            // Progression. The MatchTracker is the real sink, always behind GuardedMatchEventSink:
            // every announcement is an inline call in the middle of a gameplay effect, so nothing a
            // sink throws may reach the caller. Every binding here is a lazy FromMethod — nothing is
            // constructed, and no file is touched, at install time.
            Container.Bind<MatchTracker>()
                .FromMethod(ctx => new MatchTracker(ctx.Container.Resolve<ILogService>()))
                .AsSingle();
            Container.Bind<IMatchEventSink>()
                .FromMethod(ctx => new GuardedMatchEventSink(
                    ctx.Container.Resolve<MatchTracker>(), ctx.Container.Resolve<ILogService>()))
                .AsSingle();

            // The balance is re-derived from this asset on every load, so a silently-defaulted
            // config would change every past round's Grain: the null slot is loud.
            var progressionConfig = _progressionConfig != null
                ? _progressionConfig
                : ScriptableObject.CreateInstance<ProgressionConfigSO>();
            Container.Bind<ProgressionConfigSO>().FromInstance(progressionConfig).AsSingle();
            if (_progressionConfig == null)
            {
                log.Warn(Source,
                    "ProgressionConfig not assigned — falling back to the SO's " +
                    "built-in defaults. Every round's Grain, and so the balance, is NOT coming from " +
                    "Data/Progression/ProgressionConfig.asset. Assign it here.");
            }

            // The journal directory, resolved here as a path only (JournalStore does no I/O until it is
            // loaded). `-progressionDir <path>` points it elsewhere, so tools/run-clients.ps1 gives each
            // local client its own journal and test rounds never reach the real one.
            string journalDirectory = ResolveProgressionDirectory(
                Environment.GetCommandLineArgs(), Application.persistentDataPath, out string journalDirectoryWarning);
            if (journalDirectoryWarning != null) log.Warn(Source, journalDirectoryWarning);
            Container.Bind<JournalStore>()
                .FromMethod(_ => new JournalStore(journalDirectory))
                .AsSingle();

            // The port to the live ability categorization (D4): Progression/ cannot import
            // CluckWars.Abilities, so this adapter — the only implementation — walks
            // AbilityRegistrySO.All here in the composition root and hands back stable category keys.
            Container.Bind<IAbilityCategoryIndex>()
                .FromMethod(ctx => new AbilityCategoryIndex(ctx.Container.Resolve<AbilityRegistrySO>()))
                .AsSingle();

            // NonLazy: the service must exist, and be subscribed to the tracker, before the first
            // round can end. Its constructor does no I/O; the project kernel's Initialize() loads the
            // journal at startup (a bare container that never initializes it never touches a file).
            Container.BindInterfacesAndSelfTo<ProgressionService>()
                .FromMethod(ctx => new ProgressionService(
                    ctx.Container.Resolve<ILogService>(),
                    ctx.Container.Resolve<MatchTracker>(),
                    ctx.Container.Resolve<ProgressionConfigSO>(),
                    ctx.Container.Resolve<JournalStore>(),
                    categoryIndex: ctx.Container.Resolve<IAbilityCategoryIndex>()))
                .AsSingle()
                .NonLazy();

            // The public nameplate (D5b): follows the identity and hands the generated name and the title key to the
            // session selection, where MatchBootstrapper stamps them onto the local chicken at spawn. NonLazy so it
            // is listening before the journal loads; Gameplay never reads progression itself (ARCH-PRG-01).
            Container.BindInterfacesTo<PublicPlateBridge>().AsSingle().NonLazy();

            // The presentation half of composing a chicken (tint, model root, head lift, foot rings, cached plate /
            // indicator / badges). Gameplay sees only the interface; stateless, so one instance for every chicken.
            Container.Bind<IChickenModelPresenter>().FromInstance(new ChickenModelPresenter()).AsSingle();

            // Static data assets — bound by instance so the same SO ships to every consumer.
            if (_chickenClassRegistry != null)
            {
                Container.Bind<ChickenClassRegistrySO>().FromInstance(_chickenClassRegistry).AsSingle();
            }
            else
            {
                log.Warn(Source,
                    "ChickenClassRegistry not assigned. " +
                    "Class-aware spawning will fall back to the prefab's serialized stats.");
            }

            // AudioRegistry: bind whatever asset is supplied, or a runtime-empty
            // instance so consumers don't have to null-check the binding. Empty
            // clip fields play nothing in UnityAudioService (reported once per call site, A08).
            var audioRegistry = _audioRegistry != null
                ? _audioRegistry
                : ScriptableObject.CreateInstance<AudioRegistrySO>();
            // Synthesise any clip the asset doesn't supply, so the game has sound
            // even with no recorded audio assets. Authored clips win; only null
            // fields are filled. (Counterpart to the procedural placeholder meshes.)
            CluckWars.Audio.ProceduralAudioBank.FillMissing(audioRegistry);
            Container.Bind<AudioRegistrySO>().FromInstance(audioRegistry).AsSingle();
            if (_audioRegistry == null)
            {
                log.Info(Source,
                    "AudioRegistry asset not assigned — using " +
                    "fully procedural SFX bank.");
            }

            // UiAudio: the menu sound set. An empty instance (no clips) keeps the binding valid;
            // MenuAudio reports the missing clips through ILogService instead of this installer.
            var uiAudio = _uiAudio != null ? _uiAudio : ScriptableObject.CreateInstance<UiAudioSO>();
            Container.Bind<UiAudioSO>().FromInstance(uiAudio).AsSingle();
            Container.Bind<MenuAudio>().AsSingle();

            // PrefabRegistry: same shape as AudioRegistry. Empty instance is bound
            // when the asset slot is null so consumers can always inject it; they
            // fall back to per-component SerializeField slots when a field is null.
            var prefabRegistry = _prefabRegistry != null
                ? _prefabRegistry
                : ScriptableObject.CreateInstance<PrefabRegistrySO>();
            Container.Bind<PrefabRegistrySO>().FromInstance(prefabRegistry).AsSingle();
            if (_prefabRegistry == null)
            {
                log.Warn(Source,
                    "PrefabRegistry not assigned. " +
                    "Each consumer will fall back to its legacy SerializeField slot.");
            }

            // ColorScheme: empty instance still carries the SO's built-in default
            // colors (defined as field initializers), so consumers always get a
            // usable palette even when the asset isn't assigned.
            var colorScheme = _colorScheme != null
                ? _colorScheme
                : ScriptableObject.CreateInstance<ColorSchemeSO>();
            Container.Bind<ColorSchemeSO>().FromInstance(colorScheme).AsSingle();

            // AbilityRegistry: empty instance is safe — CharacterSelectController falls back
            // to an empty pool and shows "Default" labels for each slot.
            var abilityRegistry = _abilityRegistry != null
                ? _abilityRegistry
                : ScriptableObject.CreateInstance<AbilityRegistrySO>();
            Container.Bind<AbilityRegistrySO>().FromInstance(abilityRegistry).AsSingle();
            if (_abilityRegistry == null)
            {
                log.Warn(Source,
                    "AbilityRegistry not assigned. " +
                    "Character-select ability picker will show no abilities. " +
                    "Create an AbilityRegistry asset and assign it here.");
            }

            // MatchConfig: project-scoped rather than scene-scoped, because the Bootstrap
            // menu lobby advertises the same duration/goal the Game scene enforces. An
            // empty instance still carries the SO's field initialisers, so consumers never
            // null-check — but a silently-defaulted match config means the match runs on
            // numbers nobody authored, so the null slot is loud.
            var matchConfig = _matchConfig != null
                ? _matchConfig
                : ScriptableObject.CreateInstance<MatchConfigSO>();
            Container.Bind<MatchConfigSO>().FromInstance(matchConfig).AsSingle();
            // Ability SOs read the targeting rule from static code with no context, so it is pushed once, here, before any
            // scene loads (AbilityTargeting remarks). Every peer installs the same asset.
            CluckWars.Abilities.AbilityTargeting.Mode = matchConfig.TargetingMode;
            // Same reason for the feedback palette: FeedbackTuning's colours and AbilityAccent.AccentColor are static reads.
            FeedbackPalette.Current = _feedbackPalette;
            if (_feedbackPalette == null)
            {
                log.Warn(Source,
                    "FeedbackPalette not assigned — state colours and ability accents use " +
                    "FeedbackPaletteSO's built-in defaults, NOT FeedbackPalette.asset. Assign it here.");
            }
            if (_matchConfig == null)
            {
                log.Warn(Source,
                    "MatchConfig not assigned — falling back to the SO's " +
                    "built-in defaults. Match duration, food target and MaxPlayers are NOT " +
                    "coming from MatchConfig.asset. Assign it here.");
            }

            InstallBalance(log, abilityRegistry, matchConfig, devTools);

            // Performance Mode fence meshes (Phase 8 S5): an empty instance keeps FencePerformanceSwap injectable;
            // it reports the missing meshes through ILogService and leaves the full fence on.
            var fenceMeshes = _fencePerformanceMeshes != null
                ? _fencePerformanceMeshes
                : ScriptableObject.CreateInstance<FencePerformanceMeshesSO>();
            Container.Bind<FencePerformanceMeshesSO>().FromInstance(fenceMeshes).AsSingle();
        }

        /// <summary>
        /// The live-ops balance layer (<see cref="BalanceBook"/>): the book over the registries bound above, the source
        /// (Remote Config, or <see cref="NullBalanceSource"/> in the Editor without its toggle and in <c>UGS_DISABLED</c>
        /// builds), this device's cached last good delta applied now so the Session line already carries its hash, and the
        /// background refresh. After MatchConfig and the registries, which the book addresses.
        /// </summary>
        private void InstallBalance(ILogService log, AbilityRegistrySO abilityRegistry, MatchConfigSO matchConfig, bool devTools)
        {
            string environment = BalanceSourceChoice.EnvironmentFor(devTools);
#if UGS_DISABLED
            bool remote = false;
#else
            bool remote = BalanceSourceChoice.Decide(Application.isEditor, BalanceSourceChoice.EditorToggle);
#endif

            var book = new BalanceBook(log, abilityRegistry, _chickenClassRegistry, matchConfig, _oracleMap);
            Container.BindInterfacesAndSelfTo<BalanceBook>().FromInstance(book).AsSingle();

            BalanceCache cache = null;
            if (remote)
            {
#if !UGS_DISABLED
                string environmentId = devTools ? _balanceDevEnvironmentId : _balanceProductionEnvironmentId;
                Container.Bind<IBalanceSource>()
                    .FromMethod(ctx => new RemoteConfigBalanceSource(ctx.Container.Resolve<IUGSService>(), log, environment, environmentId))
                    .AsSingle();
#endif
                cache = new BalanceCache(Application.persistentDataPath, environment);
                BalanceRefresher.ApplyCached(book, cache, log);
            }
            else
            {
                Container.Bind<IBalanceSource>().To<NullBalanceSource>().AsSingle();
                log.Info(Source, Application.isEditor
                    ? "Balance: Remote Config is off in the Editor (Cluck Wars/Balance/Remote Config In Editor); running the assets as they are on disk."
                    : "Balance: UGS_DISABLED build; running the shipped assets.");
            }

            // Dev-tools builds only: the local override (the balance editor's apply / reset / stored file). Applied after the
            // cache so it wins this launch; the refresher then caches the remote delta without applying it. A production
            // build never constructs it, and its store and the book's local entry points gate on DevTools again.
            if (devTools)
            {
                var local = new BalanceLocalOverride(book, new BalanceLocalStore(Application.persistentDataPath), cache, log);
                local.ApplyAtBoot();
                Container.Bind<BalanceLocalOverride>().FromInstance(local).AsSingle();
            }

            Container.BindInterfacesTo<BalanceRefresher>()
                .FromMethod(ctx => new BalanceRefresher(book, ctx.Container.Resolve<IBalanceSource>(), log, cache))
                .AsSingle()
                .NonLazy();
        }

        /// <summary>
        /// The dev-tools probes, each on its own object under the ProjectContext (so they live across scene loads):
        /// PerfProbe (Perf), SyncHeartbeat (Sync), VisualProbe (Visual), the auto-test driver (AutoTest) and the
        /// spawner that puts the DebugHud into the Game scene, the DevBuildStamp (version+build at the bottom of every
        /// screen) and the DevBalanceEditor (local balance edits; it changes numbers only through BalanceBook's dev-tools path).
        /// The probes are read-only toward gameplay.
        /// </summary>
        private void InstallDiagnostics()
        {
            // The heavy probes stay off in the Editor unless an auto-test is configured or the Editor toggle is on.
            HeavyProbes.Enabled = HeavyProbes.Decide(Application.isEditor, AutoTestArgs.Read(null).AnyKey, HeavyProbes.EditorToggle);
            Container.Bind<PerfProbe>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.Perf").AsSingle().NonLazy();
            Container.Bind<SyncHeartbeat>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.Sync").AsSingle().NonLazy();
            Container.Bind<VisualProbe>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.Visual").AsSingle().NonLazy();
            Container.Bind<InvariantProbe>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.Invariant").AsSingle().NonLazy();
            // WP8: UI layout rules U1-U6 (UiProbe) and the -cw_menushots page walk that feeds it menu pages.
            Container.Bind<UiLayoutProbe>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.UiLayout").AsSingle().NonLazy();
            Container.Bind<MenuShotsDriver>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.MenuShots").AsSingle().NonLazy();
            Container.Bind<AutoTestDriver>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.AutoTest").AsSingle().NonLazy();
            Container.Bind<DebugHudSpawner>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.DebugHud").AsSingle().NonLazy();
            Container.Bind<DevBuildStamp>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.BuildStamp").AsSingle().NonLazy();
            // The local balance editor (opened from the Developer Mode row of the main menu through IDevBalanceEditor).
            Container.BindInterfacesAndSelfTo<DevBalanceEditor>().FromNewComponentOnNewGameObject().WithGameObjectName("Diagnostics.BalanceEditor").AsSingle().NonLazy();
        }

        /// <summary>
        /// The command-line switch that moves the progression journal. <c>tools/run-clients.ps1</c> gives each
        /// local client its own, so test rounds never reach the real journal and clients never share a file.
        /// </summary>
        public const string ProgressionDirSwitch = "-progressionDir";

        /// <summary>
        /// The progression journal's directory: the value after <see cref="ProgressionDirSwitch"/> when the
        /// command line has one (a relative path resolves against the working directory), else
        /// <c>persistentDataPath/progression</c>. Pure: no file is touched.
        /// </summary>
        /// <param name="warning">Why a present switch was ignored, or null.</param>
        public static string ResolveProgressionDirectory(IReadOnlyList<string> commandLine, string persistentDataPath,
            out string warning)
        {
            warning = null;
            string fallback = Path.Combine(persistentDataPath ?? string.Empty, "progression");
            if (commandLine == null) return fallback;

            for (int i = 0; i < commandLine.Count; i++)
            {
                if (!string.Equals(commandLine[i], ProgressionDirSwitch, StringComparison.OrdinalIgnoreCase)) continue;

                string value = i + 1 < commandLine.Count ? commandLine[i + 1] : null;
                if (string.IsNullOrWhiteSpace(value) || value.StartsWith("-", StringComparison.Ordinal))
                {
                    warning = $"{ProgressionDirSwitch} was given without a directory; the journal stays at {fallback}.";
                    return fallback;
                }

                try
                {
                    return Path.GetFullPath(value);
                }
                catch (Exception e)
                {
                    warning = $"{ProgressionDirSwitch} '{value}' is not a usable path ({e.GetType().Name}: {e.Message}); " +
                              $"the journal stays at {fallback}.";
                    return fallback;
                }
            }

            return fallback;
        }
    }
}
