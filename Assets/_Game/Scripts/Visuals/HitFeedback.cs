using CluckWars.Abilities;
using CluckWars.Audio;
using CluckWars.Gameplay;
using CluckWars.Injection;
using CluckWars.Localization;
using CluckWars.Logging;
using CluckWars.Services;
using CluckWars.Settings;
using Fusion;
using UnityEngine;
using Zenject;
// CluckWars.Logging.LogLevel collides with Fusion.LogLevel; alias to ours (CONVENTIONS.md).
using LogLevel = CluckWars.Logging.LogLevel;

namespace CluckWars.Visuals
{
    /// <summary>
    /// Beat 2 of the feedback system: the Impact beat's victim side and caster hit-confirm
    /// (FEEDBACK.md §3.2), plus the execute/removal treatment (§3.4).
    ///
    /// <list type="bullet">
    ///   <item><b>Victim hit flash</b> — a white body flash for
    ///   <see cref="FeedbackTuning.VictimHitFlashDurationSeconds"/>, peaking at
    ///   <see cref="FeedbackTuning.VictimHitFlashPeakIntensity"/>.</item>
    ///   <item><b>Impact vector</b> — <see cref="FeedbackTuning.ImpactMotionLineCount"/>
    ///   short lines behind the victim, along the incoming direction, so the victim reads
    ///   <i>where it came from</i>.</item>
    ///   <item><b>Victim camera shake</b> — the missing middle tier between the caster's
    ///   micro-punch and the death shake.</item>
    ///   <item><b>Floating text</b> — <c>STUN 1.5s</c> / <c>ROOT 2.0s</c> / <c>SLOW 45%</c>
    ///   / <c>IMMUNE</c> via <see cref="FloatingCombatText"/>.</item>
    ///   <item><b>Caster hit-confirm</b> — a white spark at each victim plus the caster's
    ///   own micro-shake, so a landed cast never has to be guessed at.</item>
    ///   <item><b>Execute</b> — feather burst, death shake, and an optional hit-stop.</item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// <b>The one component that legitimately drives body colour.</b>
    /// <see cref="TargetHighlight"/> and <see cref="ChickenStateOverlays"/> are strictly
    /// additive — they add their own sprites and never touch the chicken's material —
    /// precisely so they can never fight this flash. Do not "improve" either of them into
    /// tinting the body; the white flash owns that channel for its 0.12 s and nothing else
    /// may contend for it. The flash itself is written through a shared
    /// <see cref="MaterialPropertyBlock"/> on the exact renderer set
    /// <see cref="ChickenVisuals"/> tints (never an instantiated material — that would leak
    /// one material per chicken per hit) and hands the channel straight back to
    /// <see cref="ChickenVisuals"/> when it ends.
    ///
    /// <b>Local only, and never an RPC.</b> Every trigger is derived from state that is
    /// already replicated — <c>ChickenController.KnockbackEventId</c>,
    /// <c>ControlFlags</c>/<c>IsStunned</c>/<c>Rooted</c>, <c>ChickenCombat.IsRemoved</c>,
    /// <c>AbilityController.LastCastEventId</c>/<c>LastCastHitCount</c>, and (via
    /// <see cref="ChickenCargo"/>) <c>Cargo</c> plus the <c>StealEventId</c>/<c>LastThiefId</c>
    /// pair. That pair is the one place this system asked for state of its own, and it exists
    /// because a steal's <i>attacker</i> is knowable on one peer only (the victim's
    /// StateAuthority, inside <c>RPC_DrainStolen</c>) unless it is replicated — see
    /// <see cref="NotifyCargoLoss"/>. Nothing here is ever RPC'd.
    ///
    /// <b>Why edge-polling and not a ChangeDetector here.</b> Fusion's
    /// <c>ChangeDetector.DetectChanges</c> diffs the networked properties <i>of the
    /// behaviour it is handed</i>. This component declares none of its own — every
    /// property it watches lives on a sibling behaviour — so a detector rooted here would
    /// report nothing at all. Instead it uses the pattern already established for exactly
    /// this case by <c>ControlStateVFX.ObserveKnockbackEdge</c> and
    /// <c>AbilityRangeIndicator.ObserveCast</c>: read the replicated one-shot in
    /// <see cref="Render"/>, seed the baseline on first observation so a late joiner never
    /// false-fires, and act only on a change. Where the property <i>does</i> live on the
    /// observing component — <c>ChickenCargo.Cargo</c> — a real <c>ChangeDetector</c> +
    /// <c>PropertyReader&lt;float&gt;</c> is used, and that component calls
    /// <see cref="NotifyCargoLoss"/> here.
    ///
    /// <b>Maestro:</b> add to the Chicken prefab alongside <see cref="ChickenVFX"/>. No
    /// Inspector wiring required; the only knob is <c>_enableHitStop</c>.
    /// </remarks>
    [RequireComponent(typeof(ChickenController))]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class HitFeedback : NetworkBehaviour
    {
        private const string Source = "HitFX";

        // ---- Geometry / presentation constants --------------------------------

        /// <summary>Height the impact motion lines are drawn at — body height, not ground
        /// height, so they read as motion through the air rather than as one more ground
        /// decal competing with the status ring and the telegraph outline.</summary>
        private const float MotionLineHeight = 0.85f;

        /// <summary>Gap between the victim's pivot and the near end of each motion line, so
        /// the lines trail behind the body instead of spearing through it.</summary>
        private const float MotionLineStandoff = 0.32f;

        /// <summary>Motion-line stroke width. Thinner than the telegraph outline (0.11) —
        /// this is a transient streak, not a persistent area.</summary>
        private const float MotionLineWidth = 0.055f;

        /// <summary>Particles in the caster's white hit-confirm spark (§3.2).</summary>
        private const int HitSparkCount = 10;

        /// <summary>Particles in the execute feather burst (§3.4). Shares the Feather family cap with the death feathers.</summary>
        private const int FeatherBurstCount = 14;

        /// <summary>Cream-white feather colour — deliberately distinct from
        /// <see cref="ChickenVFX"/>'s red death burst, which it layers on top of: the red
        /// burst says "destroyed", the feathers say "chicken".</summary>
        private static readonly Color FeatherColor = new Color(0.98f, 0.96f, 0.90f, 1f);

        // ---- Inspector --------------------------------------------------------

        [Tooltip("Execute hit-stop (FEEDBACK.md §3.4). Writes the process-global Time.timeScale " +
                 "for ExecuteHitStopDurationSeconds on the removed chicken's own peer only. " +
                 "Turn off if a live session shows the local Fusion clock snapping after a kill.")]
        [SerializeField] private bool _enableHitStop = true;

        // ---- Stage 5 hook -----------------------------------------------------

        /// <summary>
        /// Raised on the local player's peer only (<c>HasInputAuthority</c>) every time the
        /// local chicken takes a hit whose source could be resolved. The single argument is
        /// the <b>attacker's world position</b> at the moment of the hit — Stage 5's HUD
        /// converts it to a bearing relative to the camera and draws the §3.2 screen-edge
        /// direction arc with <see cref="FeedbackTuning.ScreenEdgeArcLifetimeSeconds"/> /
        /// <see cref="FeedbackTuning.ScreenEdgeArcWidthDegrees"/> /
        /// <see cref="FeedbackTuning.ScreenEdgeArcFadeExponent"/>.
        ///
        /// <code>
        /// // Stage 5 (HUD):
        /// void OnEnable()  => HitFeedback.OnLocalPlayerHit += HandleLocalHit;
        /// void OnDisable() => HitFeedback.OnLocalPlayerHit -= HandleLocalHit;
        /// void HandleLocalHit(Vector3 attackerWorldPos) { /* draw arc */ }
        /// </code>
        ///
        /// Contract notes for the subscriber:
        /// <list type="bullet">
        ///   <item><b>Attribution is pushed, never guessed.</b> It is raised only when
        ///   something that actually knew the attacker named one — see
        ///   <see cref="NotifyAttacker"/> and <see cref="HitAttribution"/>. No event means
        ///   either "nobody named an attacker" (a pile drag, a cargo drain with no cast on
        ///   this peer, a Flying Peck whose cast pose no longer exists) or "the two were
        ///   closer together than <see cref="FeedbackTuning.HitAttributionMinSeparation"/>,
        ///   so the bearing would have been noise". It never means "no hit" — the flash,
        ///   squash and shake still played.</item>
        ///   <item>It can fire more than once in the same frame (knockback + stun land
        ///   together). Subscribers should be idempotent or refresh a single arc.</item>
        ///   <item>The position is a world-space point, not a direction — the camera yaws
        ///   per player corner (<see cref="MatchCamera"/>), so the bearing must be computed
        ///   against the live camera, not baked here.</item>
        ///   <item>This type is the publisher and holds no reference to the subscriber, so
        ///   it can never keep one alive; the static is nulled on subsystem registration so
        ///   a subscriber from a previous Editor play session is dropped rather than
        ///   resurrected. Unsubscribe in <c>OnDisable</c> anyway.</item>
        /// </list>
        /// </summary>
        /// <remarks>
        /// <b>A23 (architecture audit 2026-11-12): still no subscriber, and kept on purpose.</b> The audit is
        /// right that nothing listens — the §3.2 screen-edge arc was specified and never written. Writing it
        /// here would change what a player sees, which this batch is not allowed to do; deleting it would throw
        /// away a designed seam, the three shipped <c>FeedbackTuning.ScreenEdgeArc*</c> constants it is tuned
        /// with, and the second consumer <see cref="ScreenEdgeProjection"/> names in its own remarks. It costs a
        /// null check per landed hit on the victim's peer. It is in <c>docs/BACKLOG.md</c> instead.
        /// </remarks>
        public static event System.Action<Vector3> OnLocalPlayerHit;

        // ---- Cached components ------------------------------------------------

        private ChickenController _controller;
        private ChickenCombat     _combat;
        private ChickenAnimator   _animator;
        private AbilityController _abilities;
        private ChickenVisuals    _visuals;
        private ILogService       _log;
        private IHapticsService   _haptics;   // local phone buzz (Phase 6 chunk 6): the victim's own peer only
        private IAudioService     _audio;     // E1: hit-confirm / whiff one-shots, the caster's own peer only
        private bool              _missingAudioReported;

        // ---- Body flash -------------------------------------------------------

        private MaterialPropertyBlock _propertyBlock;
        private Renderer[]            _bodyRenderers;
        private float                 _flashTimer = -1f; // <0 = idle
        private bool                  _flashRestorePending;

        // URP/Lit and the Standard fallback honour _BaseColor / _Color respectively —
        // same pair ChickenVisuals writes, so the flash and the tint address one channel.
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId     = Shader.PropertyToID("_Color");

        // ---- Impact motion lines ----------------------------------------------

        private LineRenderer[]   _motionLines;
        private readonly Vector3[] _linePoints = new Vector3[2];
        private float   _lineTimer = -1f; // <0 = idle
        private Vector3 _lineDirection = Vector3.forward;

        // ---- Steal grab lines (D7): the same impact LineRenderers, driven by the cast edge on the CASTER ----

        private ChickenController[] _grabVictims;      // up to one per impact line; the victims are followed live
        private int   _grabCount;
        private float _grabTimer = -1f;                // <0 = idle
        private bool  _grabReduced;
        private Color _grabColor;
        private readonly Vector3[] _grabPoints = new Vector3[2];

        // ---- Particles --------------------------------------------------------

        // The sparks and feathers are emitted through the sibling ChickenVFX families (no systems of their own).
        private ChickenVFX _vfx;
        private ChickenVFX.FxEmit _sparkEmit, _featherEmit;

        // ---- Replicated one-shot baselines ------------------------------------

        // The one-shot cursors live in ChickenLocalEvents. Its events are latched here and consumed in Render, the
        // point these beats have always run at.
        private ChickenLocalEvents _events;
        private bool _knockPending;
        private float _lastVictimSfxAt = float.NegativeInfinity;
        private SfxId _lastVictimSfx = SfxId.None;
        private bool _castPending;
        private CastEvent _cast;

        private bool _controlInitialized;
        private bool _wasStunned;
        private bool _wasRooted;
        // No _wasSlowed: the plain Slowed bit no longer has an edge anyone acts on. Only the
        // Snared edge is an impact — see ObserveControlStates.
        private bool _wasSnared;

        private bool _subscribedToDeath;

        // ---- Attacker attribution ---------------------------------------------

        /// <summary>
        /// The push-only rule that decides whether an impact may claim a direction. Replaced
        /// a nearest-live-rival proximity scan; see <see cref="HitAttribution"/>'s remarks for
        /// why that scan had to go and why both observation orders have to work.
        /// </summary>
        private HitAttribution _attribution;
        private readonly StealGainPopHold _stealPop = new StealGainPopHold();   // I5: this thief own +n waits for its kernels

        // Reused across cast events so a 32 Hz stream of activations never allocates.
        private readonly System.Collections.Generic.List<ChickenController> _castTargets = new(4);

        [Inject]
        public void Construct(ILogService log, [InjectOptional] IHapticsService haptics,
                              [InjectOptional] IAudioService audio)
        {
            _log = log;
            _haptics = haptics;
            _audio = audio;
        }

        // ---- Lifecycle --------------------------------------------------------

        private void Awake()
        {
            _controller = GetComponent<ChickenController>();
            _combat     = GetComponent<ChickenCombat>();
            _abilities  = GetComponent<AbilityController>();
            _visuals    = GetComponent<ChickenVisuals>();
            _animator   = GetComponent<ChickenAnimator>();

            _propertyBlock = new MaterialPropertyBlock();
            _attribution   = new HitAttribution(FeedbackTuning.HitAttributionWindowSeconds);

            BuildMotionLines();
            BuildParticleEmits();
        }

        public override void Spawned()
        {
            SelfInject.Ensure(this, _log != null);

            // Cached: GetComponentsInChildren allocates. The set only changes once, when
            // ChickenController attaches the per-class model — which calls RefreshBodyRenderers
            // below, since Spawned order between sibling NetworkBehaviours is not guaranteed.
            RefreshBodyRenderers();

            if (_combat != null && !_subscribedToDeath)
            {
                // ChickenCombat already raises OnDeath on EVERY peer from its own
                // ChangeDetector on IsRemoved — re-detecting the same transition here would
                // be a second source of truth for one event.
                _combat.OnDeath += HandleRemoval;
                _combat.OnRespawn += HandleRespawn;
                _subscribedToDeath = true;
            }

            // Seed every baseline from current state so a late joiner inheriting a non-zero
            // event id or an already-stunned chicken never plays a hit that already happened.
            _knockPending       = false;
            _castPending        = false;
            _controlInitialized = false;

            // Fusion pools NetworkObjects, so a recycled chicken would otherwise inherit the
            // previous occupant's named attacker or its dangling pending impact and light a
            // bearing for a hit that happened to somebody else.
            _attribution = new HitAttribution(FeedbackTuning.HitAttributionWindowSeconds);
            _stealPop.Clear();
            // Same reason: the victim-sound window must not carry over, or the new occupant's first hit could be silent.
            _lastVictimSfxAt = float.NegativeInfinity;
            _lastVictimSfx   = SfxId.None;

            _log?.Debug(Source, $"Spawned. HasInputAuthority={HasInputAuthority}, hitStop={_enableHitStop}.");
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_combat != null && _subscribedToDeath)
            {
                _combat.OnDeath -= HandleRemoval;
                _combat.OnRespawn -= HandleRespawn;
                _subscribedToDeath = false;
            }
            EndFlash();
            HitStopDriver.CancelIfRequestedBy(this);
            _stealPop.Clear();
        }

        private void OnEnable()
        {
            if (_controller == null || _events != null) return;
            _events = _controller.LocalEvents;
            _events.Knockback += OnKnockback;
            _events.Cast      += OnCast;
            _events.Stolen    += OnStolen;
            _events.Deposited += OnDeposited;
            _events.CargoChanged       += OnCargoChanged;
            _events.AttackerNamed      += NotifyAttacker;
            _events.ZoneTriggered      += NotifyZoneTriggered;
            _events.ClassModelAttached += RefreshBodyRenderers;
            _events.AbilityCueRaised   += OnAbilityCue;
            _events.PeckLanded         += OnPeckLanded;
        }

        private void OnDisable()
        {
            if (_events != null)
            {
                _events.Knockback -= OnKnockback;
                _events.Cast      -= OnCast;
                _events.Stolen    -= OnStolen;
                _events.Deposited -= OnDeposited;
                _events.CargoChanged       -= OnCargoChanged;
                _events.AttackerNamed      -= NotifyAttacker;
                _events.ZoneTriggered      -= NotifyZoneTriggered;
                _events.ClassModelAttached -= RefreshBodyRenderers;
                _events.AbilityCueRaised   -= OnAbilityCue;
                _events.PeckLanded         -= OnPeckLanded;
                _events = null;
            }
            _knockPending = false;
            _castPending  = false;

            EndFlash();
            HitStopDriver.CancelIfRequestedBy(this);
        }

        private void OnKnockback() => _knockPending = true;

        private void OnCast(CastEvent e)
        {
            _cast = e;
            _castPending = true;
            PlayOwnSfx(SfxId.AbilityActivate);
        }

        private void OnDeposited() => PlayOwnSfx(SfxId.Deposit);

        /// <summary>This chicken's Peck landed on a pile (every peer): the own player hears the beak on the corn.</summary>
        private void OnPeckLanded() => PlayOwnSfx(SfxId.Collect);

        /// <summary>The own-player ability cues (S-2): what each one sounds like. Gameplay only names the moment.</summary>
        private void OnAbilityCue(AbilityCue cue)
        {
            switch (cue)
            {
                case AbilityCue.Cancelled: PlayOwnSfx(SfxId.AbilityCancel, FeedbackTuning.CancelSfxVolume); break;
                case AbilityCue.Fizzled:   PlayOwnSfx(SfxId.AbilityFizzle, FeedbackTuning.FizzleSfxVolume); break;
                case AbilityCue.CargoFull: PlayOwnSfx(SfxId.CargoFull); break;
                case AbilityCue.Expired:   PlayOwnSfx(SfxId.AbilityExpire); break;
            }
        }

        /// <summary>
        /// The carried food changed by a meaningful amount (<c>ChickenCargo.Render</c>, every peer): the floating
        /// <c>+n</c> / <c>-n</c>, with a loss treated as one more victim hit (§3.2 case 12).
        /// </summary>
        /// <remarks>
        /// I5: this thief's own steal gain is not popped at once. It is held until the stolen kernels land
        /// (<see cref="HoldStealGainPop"/>); pile pickups, the victim's <c>-n</c> and every other peer's view pop
        /// immediately.
        /// </remarks>
        private void OnCargoChanged(CargoChangeEvent e)
        {
            if (_controller == null) return;
            float delta = e.Delta;
            // A paid marked steal's gain is take plus bounty; the LOOT +n pop already named the bounty (design section 11), so this pop is the rest.
            if (delta > 0f)
            {
                delta = LootPresentationRules.GrabAfterBounty(delta, LootFeedback.TakePendingBounty(_controller));
                if (delta <= 0f) return;
                // The Bully's hit take and the Enforcer's cash bonus were named by their own pop (WarriorFeedback): this pop is the rest.
                delta = WarriorFeedbackRules.GainAfterPopped(delta, WarriorFeedback.TakePendingFood(_controller));
                if (delta <= 0f) return;
            }

            if (delta > 0f && StealGainPopHold.IsStealCredit(e.StealCreditFrame, Time.frameCount) &&
                FloatingCombatText.IsSelfPopTarget(_controller))
            {
                HoldStealGainPop(delta);
                return;
            }

            FloatingCombatText.SpawnCargoPop(_controller, _controller.PopAnchor(), delta);
            if (delta < 0f) NotifyCargoLoss(-delta);
        }

        /// <summary>
        /// This chicken's own sounds (cast, deposit, peck collect, hit-confirm, whiff, cancel, fizzle, cargo full, expire, victim hit, cargo lost, steal grab), by id, for the audience <see cref="OwnSoundRules"/> names
        /// (the human who drives it, on that human's peer; never a bot, a rival or a decoy). Local, off the
        /// replicated event, never RPC'd. A missing service is reported once; a missing clip by the audio service.
        /// </summary>
        private void PlayOwnSfx(SfxId id, float volume = 1f)
        {
            if (_controller == null) return;
            if (!OwnSoundRules.IsAudible(_controller.HasInputAuthority, _controller.IsBot, _controller.IsDecoy)) return;
            if (_audio == null)
            {
                if (!_missingAudioReported)
                {
                    _missingAudioReported = true;
                    _log?.Warn(Source, "No IAudioService injected: this chicken's own sounds (cast, deposit, hit-confirm, whiff, cancel, fizzle, cargo full, expire) are silent.");
                }
                return;
            }
            _audio.PlaySFX(id, volume);
        }

        /// <summary>
        /// The victim's own sound (Hit or CargoLost), one per impact (<see cref="OwnSoundRules.VictimSoundPlays"/>): a
        /// single hit can reach <see cref="TriggerVictimHit"/> through the knockback, a control edge and the cargo loss at once.
        /// </summary>
        private void PlayVictimSfx(SfxId sound)
        {
            float now = Time.unscaledTime;
            if (!OwnSoundRules.VictimSoundPlays(sound, now - _lastVictimSfxAt, _lastVictimSfx, FeedbackTuning.VictimSfxWindowSeconds)) return;
            _lastVictimSfxAt = now;
            _lastVictimSfx = sound;
            PlayOwnSfx(sound);
        }

        /// <summary>
        /// The victim half of a robbery, off the replicated <c>ChickenCargo.StealEventId</c> edge: the attacker
        /// attribution that gives the cargo-loss hit a direction, and the flying kernels. Local, on every peer.
        /// </summary>
        /// <remarks>
        /// <b>Independent of the cargo delta, and it must stay so.</b> The <c>-n</c> (<c>ChickenCargo.Render</c>) and
        /// this edge can arrive in either order inside one frame, and both orders work: cargo first plays a
        /// directionless impact which the attribution then retro-claims; the edge first arms the window and the
        /// impact claims it on arrival. That is what <see cref="HitAttribution"/>'s window exists for.
        /// <para>
        /// <b>A thief that does not resolve is a legitimate no-op and stays silent</b> (CONVENTIONS.md, the
        /// silent-failure sorting rule): on a remote peer the thief's proxy may not be spawned yet or may already be
        /// gone. The victim still gets the flash, the shake and the <c>-n</c>; only the direction is withheld.
        /// </para>
        /// </remarks>
        private void OnStolen(StealEvent e)
        {
            if (_controller == null || _controller.IsDecoy || Runner == null) return;
            if (!Runner.TryFindBehaviour(e.Thief, out ChickenController thief)) return;
            if (thief == null || thief.Object == null || !thief.Object.IsValid) return;

            NotifyAttacker(thief.transform.position);
            PlayStealChunks(thief);   // D7: the kernels fly victim -> thief (local, every peer)
        }

        private void OnDestroy()
        {
            HitStopDriver.CancelIfRequestedBy(this);
        }

        /// <summary>Drops subscribers left over from a previous Editor play session when
        /// "Enter Play Mode Options" suppresses the domain reload.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => OnLocalPlayerHit = null;

        // ---- Observation (replicated state → local events) --------------------

        /// <summary>
        /// <b>Decoys get the on-body beat, never the local-player beat.</b> A Doppelganger
        /// decoy used to bail out of this method entirely ("a decoy is scenery"), which was
        /// right while decoys were untargetable. They are legitimate targets now
        /// (<see cref="AbilityBaseSO.WouldAffect"/>), so a decoy that absorbs a cast must
        /// flash and spark like a real chicken or the deception dies the first time anyone
        /// swings at it — the attacker would learn more from the *absence* of a hit-confirm
        /// than from any tell the decoy could give away.
        ///
        /// What must stay suppressed is anything that drives the local player's camera or
        /// HUD, and the reason is sharper than it looks: <b>a decoy shares input authority
        /// with its caster</b>, so <c>HasInputAuthority</c> is TRUE on the decoy on the
        /// caster's own peer. Letting the victim beat through unfiltered would shake the
        /// caster's camera and draw a §3.2 screen-edge arc pointing straight at whoever just
        /// hit their decoy — handing the caster free intel and violating §1.6. The two gates
        /// that enforce this live in <see cref="TriggerVictimHit"/> (shake + bearing) and
        /// <see cref="ObserveControlStates"/> (floating text).
        /// </summary>
        public override void Render()
        {
            if (_controller == null) return;

            var obj = Object;
            if (obj == null || !obj.IsValid) return;

            // Sibling Render order is not guaranteed: observing here makes this frame's edges arrive before the
            // latches below are read, whichever of ChickenController.Render and this one runs first.
            _events?.Observe();

            ObserveKnockback();
            ObserveControlStates();

            // A decoy's AbilityController early-returns before it can ever cast, so its
            // LastCastEventId never moves; skipping the observation says that out loud
            // instead of depending on it silently.
            if (!_controller.IsDecoy) ObserveOwnCast();
        }

        /// <summary>
        /// §3.2 case 14. <c>KnockbackEventId</c> is bumped on the StateAuthority every time
        /// an impulse lands and replicates to every peer, so this fires everywhere without
        /// an RPC. <see cref="ControlStateVFX"/> draws the ground shockwave off the same
        /// byte; this drives the body flash, the direction lines and the victim's shake.
        ///
        /// <b>Only impulses somebody else caused.</b> A chicken that displaces itself (Feint's
        /// sidestep) bumps <c>ChickenController.SelfImpulseEventId</c> instead, which nothing
        /// here reads — see <c>ChickenController.ImpulseOrigin</c>. Everything this method
        /// triggers is the vocabulary of <i>being hit</i>, and a dodge that played it looked
        /// to its own caster like an attack from off-screen: flash, recoil, victim-tier shake,
        /// and — because a self-inflicted impulse has no attacker to attribute — no direction
        /// lines to explain any of it.
        /// </summary>
        private void ObserveKnockback()
        {
            if (!_knockPending) return;
            _knockPending = false;

            TriggerVictimHit();

            // PUSH over the victim on every peer (no text on a decoy). Spec section 5. D9: like every pop AT a bird it is
            // dropped on a faded remote bird (the controller overload of the gated spawn holds the rule). I6: PUSH rides on the
            // victim, which slides away from the impact point; STUN / SLOW / STUCK stay world-fixed.
            if (!_controller.IsDecoy)
                FloatingCombatText.Spawn(_controller, TextAnchorPoint(), UiText.Get(UiKeys.HudPopPush), FeedbackPalette.Current.Accent(AccentKey.Shove),
                    _controller.transform);
        }

        /// <summary>
        /// §3.2 + case 17's entry moment. Only the <i>rising</i> edge of each control state
        /// counts as an impact — a state that is merely still running is the Aftermath
        /// beat's job (<see cref="ControlStateVFX"/> and Stage 5's HUD), not an impact.
        /// </summary>
        /// <remarks>
        /// <b>Drag is not an impact; Snare is.</b> <c>ControlVfx.Slowed</c> covers both, so
        /// this reads the <c>Snared</c> bit alongside it and treats only the Snare edge as a
        /// hit — see <see cref="ControlVfx"/> for what separates the two. Standing on a food
        /// pile is friction, not an attack.
        /// </remarks>
        private void ObserveControlStates()
        {
            var flags = _controller.ControlFlags;
            bool stunned = _controller.IsStunned || (flags & ControlVfx.Stunned) != 0;
            bool rooted  = _controller.Rooted    || (flags & ControlVfx.Rooted)  != 0;
            bool snared  = (flags & ControlVfx.Snared) != 0;

            if (!_controlInitialized)
            {
                _controlInitialized = true;
                _wasStunned = stunned;
                _wasRooted  = rooted;
                _wasSnared  = snared;
                return;
            }

            bool anyEntered = false;
            bool stunEntered = false;

            // Floating combat text is suppressed on a decoy (see Render). Not only because
            // it is a local-player-facing channel: a decoy is never really slowed or rooted
            // either — ChickenController.FixedUpdateNetwork early-returns on IsDecoy before
            // any of that is re-derived — so a slow or root pop over its head would report a
            // state that does not exist. The flash and the impact lines below still run, because those
            // report the hit itself, which did happen.
            bool showText = !_controller.IsDecoy;

            if (stunned && !_wasStunned)
            {
                anyEntered = true;
                stunEntered = true;
                if (_vfx != null) _vfx.EmitStunBonk();   // D10: gates on the hidden / faded bird itself
                if (showText) SpawnControlText(UiText.Get(UiKeys.HudPopStun), FeedbackTuning.CanonicalStunColor, ChickenStatusBadges.Badge.Stun);
            }
            if (rooted && !_wasRooted)
            {
                anyEntered = true;
                if (showText) SpawnControlText(UiText.Get(UiKeys.HudPopStuck), FeedbackTuning.CanonicalRootColor, ChickenStatusBadges.Badge.Root);
            }
            // Snare edge: an enemy did this, so it is a real impact and keeps the full
            // treatment. Edge-derived from _wasSnared rather than from _wasSlowed on purpose —
            // that is what makes a Drag ESCALATING into a Snare (pile-slowed, then trapped)
            // still fire, even though `slowed` never had a rising edge of its own.
            if (snared && !_wasSnared)
            {
                anyEntered = true;
                if (showText) SpawnSlowText();
            }

            // Drag edge (Slowed without Snared: a food pile, or brushing another chicken) is
            // DELIBERATELY silent — no impact, no flash, no shake, no motion lines, and no
            // floating text. This is a considered removal, not an oversight: nobody attacked
            // you, so there is no impact to report and no direction to point at, and "SLOW 80%"
            // over your head every single time you step onto a pile is noise on the one action
            // the whole game is built around. The state is still fully told — the trailing
            // streaks (ChickenStateOverlays) and the joystick tint (TouchControlsController)
            // both read Slowed, not Snared. Do not "restore" this.

            _wasStunned = stunned;
            _wasRooted  = rooted;
            _wasSnared  = snared;

            if (anyEntered) TriggerVictimHit(stunEntered ? HapticKind.Stun : HapticKind.Hit);
        }

        /// <summary>
        /// §3.2's caster side, observed on every peer from this chicken's own
        /// <c>LastCastEventId</c>. Baseline-seeded exactly like
        /// <c>AbilityRangeIndicator.ObserveCast</c>, whose ring half of the same event this
        /// deliberately does not duplicate.
        /// </summary>
        private void ObserveOwnCast()
        {
            if (_abilities == null) return;

            if (!_castPending) return;
            _castPending = false;

            // The ability that cast, else the one last seen charging (TryActivate clears ChargingSlot in the tick it
            // fires, and a very short ability may already be over: ChickenLocalEvents remembers what was aimed).
            var ability = _events != null ? _events.AbilityOf(_cast.AimedAbilityCode) : null;
            if (ability == null) return;

            // Stun (D10): the swing arcs read from across the arena, hit or whiff, and only for the Wing Slam itself.
            if (StunBeatRules.WhiffArcsApply(ability)) PlayStunArcs();

            // Abilities whose cast-time target count is not a hit/whiff verdict at all sit
            // this beat out: self-buffs (no aim shape to gather from) and placed zones
            // (Root Egg / Feather Trap resolve later, in AbilityZone's own tick, and get
            // their confirmation through NotifyZoneTriggered instead). One predicate owns
            // both exemptions — see AbilityBaseSO.ReportsCastHits.
            if (!ability.ReportsCastHits) return;

            int hitCount = _cast.HitCount;
            if (hitCount > 0)
            {
                ConfirmHits(ability, hitCount);
                PlayOwnSfx(SfxId.HitConfirm);
            }
            else
            {
                if (ability.Is(AbilityJob.Steal)) PlayStealWhiff();
                MarkImmuneTargets(ability);
                PlayOwnSfx(SfxId.CastWhiff, FeedbackTuning.WhiffSfxVolumeMultiplier);
            }
        }


        /// <summary>
        /// §3.2 hit-confirm: a white spark on every chicken this cast landed on, plus the
        /// caster's own micro-shake. Target identities are not replicated (only the count
        /// is), so they are re-derived locally through <see cref="AbilityBaseSO.GatherTargets"/>
        /// — the same single predicate <c>OnActivate</c> and the telegraph use, which is why
        /// re-running it here cannot disagree with what was hit in any way that matters. That
        /// now includes single-target selection: <c>GatherTargets</c> truncates a
        /// <c>SingleTarget</c> ability to the one chicken it hits, so this sparks one victim
        /// instead of every eligible one. On a remote peer interpolation can shift a
        /// borderline target in or out; the count clamp below keeps the spark count honest
        /// even then.
        /// </summary>
        private void ConfirmHits(AbilityBaseSO ability, int hitCount)
        {
            // One exception to the re-derivation above, and it is structural rather than a
            // tolerance issue: an ability that resolves its shape BEFORE its teleport jump
            // (AbilityBaseSO.ResolvesBeforeJump — Flying Peck) was aimed from a pose that no
            // longer exists by the time any peer observes the cast event, and the pre-jump
            // origin is not replicated. Re-scanning here would sweep a lane from the LANDING
            // point and spark whoever happens to be standing at the far end. The caster still
            // gets their micro-punch below (the hit count is authoritative); only the
            // per-victim spark is dropped, and the victim's own beat is unaffected — they
            // feel the cargo loss through NotifyCargoLoss regardless.
            bool canReDeriveTargets = !ability.CastPoseIsUnreconstructable;

            // ...which is also why the attacker attribution is pushed from here and not from
            // the Flying Peck branch: the same re-derived target set that earns each victim a
            // spark is the evidence that names this caster as their attacker, and where the
            // set cannot be re-derived there is nothing to name. Declining is the whole point
            // of CastPoseIsUnreconstructable — a Flying Peck victim gets flash + squash +
            // shake and no direction, rather than an arrow at a landing point nobody hit them
            // from. This runs on every peer off the replicated cast event, so no RPC.
            if (canReDeriveTargets)
            {
                Vector3 casterPos = _controller.transform.position;
                int found = ability.GatherTargets(_controller, _castTargets);
                int sparks = Mathf.Min(found, hitCount);
                bool stealBeat = ability.Is(AbilityJob.Steal);
                _grabCount = 0;
                for (int i = 0; i < sparks; i++)
                {
                    var victim = _castTargets[i];
                    if (victim == null || victim == _controller) continue;
                    if (stealBeat) AddGrabVictim(victim);

                    // §3.2 case 15, and the only place it can be caught for a cast that
                    // landed on somebody. A control-immune rival (Immovable) is deliberately
                    // still gathered and still counted — see AbilityBaseSO.IsEffectNullified
                    // for why dropping them from the scan was not an option — so hitCount is
                    // non-zero and MarkImmuneTargets below, which only runs on a zero-hit
                    // cast, never sees them. Before this, the ability whose entire payoff is
                    // "that did nothing to me" produced nothing observable for either player:
                    // ApplyKnockback returns before bumping KnockbackEventId while immune, so
                    // there was no edge, no flash, and no text.
                    //
                    // Grey IMMUNE and nothing else. No spark: there is no impact to confirm.
                    // No NotifyAttacker: attribution exists to draw the victim's direction
                    // lines, and a hit that did not land has no direction worth pointing at.
                    // Same colour and word §2.2's grey bracket just used, so "nothing will
                    // happen" and "nothing happened" are the same sentence twice.
                    if (ability.IsEffectNullified(_controller, victim))
                    {
                        // A pure-control ability bounced off control immunity: IMMUNE. Anything else
                        // that is nullified was a steal refused by the steal-proof state: SAFE.
                        FloatingCombatText.Spawn(
                            victim, victim.PopAnchor(),
                            ability.TargetEffectIsPurelyControl ? UiText.Get(UiKeys.HudPopImmune) : UiText.Get(UiKeys.HudPopSafe),
                            FeedbackTuning.NeutralNoEffectColor);
                        continue;
                    }

                    // Snatch against a Turtle Mode shell: the shove still lands (so the victim gets
                    // the normal spark below) but the food stayed put. Local pop only.
                    if (ability.TargetEffectIncludesSteal && victim.IsStealProof)
                    {
                        FloatingCombatText.Spawn(
                            victim, victim.PopAnchor(),
                            UiText.Get(UiKeys.HudPopSafe),
                            FeedbackTuning.NeutralNoEffectColor);
                    }

                    var victimFeedback = victim.GetComponent<HitFeedback>();
                    if (victimFeedback == null) continue;

                    victimFeedback.PlayHitSpark();
                    victimFeedback.NotifyAttacker(casterPos);
                }
            }

            if (ability.Is(AbilityJob.Steal) && canReDeriveTargets) BeginGrabLines(ability.AccentColor());

            // Caster's own punch. Gated on HasInputAuthority exactly like ChickenVFX's
            // existing §3.1 every-cast shake — peers must never feel each other's camera.
            // Both call sites now read the same FeedbackTuning constants and MatchCamera's
            // ApplyShake is max-wins, so the two coinciding on a landed cast is a no-op,
            // not a double shake.
            if (_controller.HasInputAuthority && MatchCamera.Instance != null)
            {
                bool steal = ability.Category == AbilityCategory.Steal;
                MatchCamera.Instance.ApplyShake(
                    steal ? FeedbackTuning.CasterStealShakeMagnitude    : FeedbackTuning.CasterMicroShakeMagnitude,
                    steal ? FeedbackTuning.CasterStealShakeDurationSeconds : FeedbackTuning.CasterMicroShakeDurationSeconds);
            }

            if (_log != null && _log.IsEnabled(LogLevel.Verbose))
                _log.Verbose(Source, canReDeriveTargets
                    ? $"Hit-confirm: {hitCount} hit(s) sparked for {ability.DisplayName}."
                    : $"Hit-confirm: {hitCount} hit(s) for {ability.DisplayName}; per-victim sparks skipped " +
                      "(shape resolved before a teleport, so the target set cannot be re-derived here).");
        }

        /// <summary>
        /// §3.2 case 15's <i>zero-hit</i> half, and only that half.
        ///
        /// <b>The restriction to zero hits is right; the reason this comment used to give for
        /// it was not.</b> It claimed the gap between the shape and eligibility also opens for
        /// a target the cast did hit — "a stun ability's <c>ExtraTargetFilter</c> rejects an
        /// already-stunned chicken, and the cast is what just stunned them". No stun ability
        /// has ever overridden <c>ExtraTargetFilter</c>. <c>StunBurstAbilitySO</c>, the base
        /// for Ambush and Wing Slam, does not; the only overrides in the whole pool are Dust
        /// Kick's rear arc and four <c>Cargo &gt; 0</c> checks, one of which also reads Sneaky Steal's lock.
        /// The false positive is real, but it is the cargo one the <c>WouldAffect</c> comment
        /// below actually documents: a cast that robs two rivals while a third stands in the
        /// shape holding nothing would print IMMUNE over a chicken whose problem was being
        /// empty-handed, not immune.
        ///
        /// <b>Genuine immunity no longer arrives here at all.</b> A control-immune target is
        /// gathered and counted like anyone else, so a cast that reaches one reports a
        /// non-zero <c>LastCastHitCount</c> and is labelled at the point of arrival instead —
        /// see <see cref="ConfirmHits"/>. What is left for this method is the narrow residual:
        /// a cast whose own scan selected nobody, observed on a peer whose local re-derivation
        /// now finds an eligible candidate standing in the shape. That is a disagreement
        /// between the replicated count and a local re-scan (a rival stepping in, or
        /// interpolation on a remote peer), which makes it the weakest evidence in the system
        /// — hence zero hits <i>and</i> a present candidate, both, before it will say anything.
        /// A whiff with an empty shape stays silent — Stage 3's grey cast ring already tells
        /// that story (§3.3).
        /// </summary>
        private void MarkImmuneTargets(AbilityBaseSO ability)
        {
            var all = ChickenController.ActiveControllers;
            for (int i = 0; i < all.Count; i++)
            {
                var candidate = all[i];
                // A decoy is a legitimate candidate now, so it earns the IMMUNE label like
                // anyone else standing in a whiffed cast's shape — and unlike the STUN/SLOW
                // text, IMMUNE is TRUE of a decoy, so there is nothing dishonest about it.
                if (candidate == null || candidate == _controller) continue;

                var o = candidate.Object;
                if (o == null || !o.IsValid) continue;
                if (candidate.Combat != null && candidate.Combat.IsDead) continue;

                // WouldAffect, not IsInAimShape. The geometric test alone labels anyone
                // standing in the shape, including chickens the ability was never eligible
                // to hit. That became reachable when Dive Bomb stopped requiring a target
                // (2026-08-15): it can now be cast down a lane holding a CARGO-LESS rival,
                // whom ExtraTargetFilter rejects — so the old test printed "IMMUNE" over a
                // chicken whose real problem was having nothing worth stealing. WouldAffect
                // applies the same eligibility predicate the cast itself used.
                //
                // This does not weaken the label where it belongs: immunities (Turtle Mode,
                // Spine Coat) are applied when the effect lands, NOT inside WouldAffect, so
                // a genuinely immune target still passes here and still gets labelled. Same
                // for decoys, which are deliberately legitimate targets.
                if (!ability.WouldAffect(_controller, candidate)) continue;

                FloatingCombatText.Spawn(
                    candidate, candidate.PopAnchor(),
                    UiText.Get(UiKeys.HudPopImmune),
                    FeedbackTuning.NeutralNoEffectColor);
            }
        }

        // ---- Victim beat ------------------------------------------------------

        /// <summary>
        /// Called from <see cref="ChickenCargo"/> when its <c>ChangeDetector</c> sees this
        /// chicken's <c>Cargo</c> drop by a meaningful amount — a steal, an execute
        /// transfer, or a death drop. A plain local method call, not an RPC: the cargo
        /// value is already replicated, so every peer's <see cref="ChickenCargo"/> reaches
        /// the same conclusion independently.
        ///
        /// <b>Still not an attribution source, and the reason is unchanged.</b> A cargo drop
        /// knows an amount, never a thief. <c>ChickenCargo.RPC_DrainStolen</c> does name one,
        /// but it executes only on the victim's StateAuthority, so a push from inside it would
        /// light the direction on exactly one peer.
        ///
        /// <b>What that argument never established is that every steal is covered elsewhere.</b>
        /// This comment used to go on to claim that every cast-driven steal routes through
        /// <see cref="ConfirmHits"/> on every peer, so the impact always lands inside that
        /// window — and because that false reassurance was propping up the decision above, it is
        /// what kept the gap invisible. <c>SpineCoatAbilitySO.OnActivate</c> only arms
        /// <c>ChickenController.StealBackActive</c>; the steal and its knockback fire later,
        /// from <c>ChickenController.CheckCollisionSlow</c>, which bumps no
        /// <c>LastCastEventId</c> — that is written in exactly one place,
        /// <c>AbilityController.TryActivate</c>, at <i>arming</i> time, seconds before contact
        /// and far outside <see cref="FeedbackTuning.HitAttributionWindowSeconds"/>. So a
        /// chicken shoved and robbed by a Spine Coat wearer got the flash, the shake and the
        /// cargo text, and no direction at all.
        ///
        /// <b>That gap is now closed, but not from here.</b> <see cref="ChickenCargo"/> writes
        /// the validated thief into replicated state inside the drain and observes the resulting
        /// edge in its own <c>Render</c>, so the attribution reaches
        /// <see cref="NotifyAttacker"/> on <i>every</i> peer — see
        /// <see cref="OnStolen"/>. The peer-count argument that rules this method out
        /// as a push point is exactly what forced that shape, so do not "simplify" the two back
        /// together: an amount and an attacker are different facts, learned different ways.
        /// </summary>
        public void NotifyCargoLoss(float amount)
        {
            if (_controller != null && _controller.IsDecoy) return;

            if (_log != null && _log.IsEnabled(LogLevel.Verbose))
                _log.Verbose(Source, $"Cargo loss of {amount:0.0} treated as a hit.");

            TriggerVictimHit(HapticKind.Hit, SfxId.CargoLost);
        }

        /// <summary>
        /// Called by <see cref="AbilityZone"/> on the <i>caster's</i> HitFeedback the moment
        /// one of their placed zones (Root Egg, Feather Trap) actually catches someone. A
        /// plain local method call, not an RPC — exactly like <see cref="NotifyCargoLoss"/>:
        /// the zone's <c>Consumed</c> flag and every chicken's position are already
        /// replicated, so each peer's <c>AbilityZone.Render</c> reaches this conclusion
        /// independently.
        ///
        /// This is the <i>delayed</i> half of a placed-zone cast. At cast time the ability
        /// hits nobody by construction (<see cref="AbilityBaseSO.ReportsCastHits"/> is false
        /// for it), so a trap that worked perfectly would otherwise give its caster no
        /// confirmation at all — the §3.3 whiff ring was actively lying about it.
        ///
        /// Deliberately caster-side only, and unrelated to the victim's attribution.
        /// The victim's impact half is covered by <see cref="ObserveControlStates"/>: entering
        /// root or <i>snare</i> raises a rising edge there, which plays the flash, the victim
        /// shake and the <c>ROOT 2.0s</c> / <c>SLOW 45%</c> text. What that edge cannot supply
        /// is a <i>direction</i>, which is why <see cref="AbilityZone"/> separately pushes the
        /// zone's own position to each caught victim's <see cref="NotifyAttacker"/>. Two
        /// different facts, two different calls; adding a spark here would be a second channel
        /// for one event, which is how a re-tune silently stops working.
        /// </summary>
        public void NotifyZoneTriggered()
        {
            if (_controller == null || _controller.IsDecoy) return;

            // The same micro-punch a landed direct cast gets (see ConfirmHits), gated on
            // HasInputAuthority for the same reason: peers never feel each other's camera.
            if (_controller.HasInputAuthority && MatchCamera.Instance != null)
            {
                MatchCamera.Instance.ApplyShake(
                    FeedbackTuning.CasterMicroShakeMagnitude,
                    FeedbackTuning.CasterMicroShakeDurationSeconds);
            }

            if (_log != null && _log.IsEnabled(LogLevel.Verbose))
                _log.Verbose(Source, "Placed zone triggered — caster hit-confirm.");
        }

        /// <summary>
        /// The victim-side impact beat: flash, squash, shake — and, <i>only if somebody named
        /// an attacker</i>, the directional beat on top. Safe to call several times in one
        /// frame (a knockback and a stun usually land together): the flash simply restarts,
        /// <c>ApplyShake</c> is max-wins, and one attribution deliberately serves every impact
        /// inside its window rather than being consumed by the first.
        ///
        /// <b>An unattributed hit gets no lines at all</b>, where it used to get a fan
        /// pointing along <c>transform.forward</c>. That fallback was a direction with no
        /// meaning; the lines encode "it came from there" and nothing else, so when there is
        /// no "there" the honest output is silence. The flash, the squash and the shake still
        /// report the hit itself, which did happen.
        ///
        /// The flash and the direction lines are <i>on-body</i> world-space visuals that
        /// every peer sees at the victim's own position, so a decoy plays them like any
        /// other chicken. The camera shake and the screen-edge bearing are the local
        /// player's channels and a decoy must never reach them — see <see cref="Render"/>
        /// for why <c>HasInputAuthority</c> alone is not enough of a gate here.
        /// </summary>
        private void TriggerVictimHit(HapticKind haptic = HapticKind.Hit, SfxId sound = SfxId.Hit)
        {
            // A1: a white flash on a hidden bird (Hide / Smoke Roost) would point a remote peer straight at it.
            if (!HiddenVisibilityRules.IsHiddenFor(_controller)) StartFlash();

            // The body squash is the flash's physical sibling — same beat, same trigger. Driving
            // it from here rather than from a ChangeDetector of its own is deliberate: this method
            // is already the single sink for every victim impact (knockback edge, control-state
            // entry, cargo loss, zone catch), and the detection feeding it is baseline-seeded so a
            // late joiner never replays a hit that already happened.
            _animator?.TriggerHit();

            if (_controller.HasInputAuthority && !_controller.IsDecoy)
            {
                // Explicit Unity null check: ?. skips it and would call into a destroyed camera.
                var camera = MatchCamera.Instance;
                if (camera != null)
                    camera.ApplyShake(
                        FeedbackTuning.VictimHitShakeMagnitude,
                        FeedbackTuning.VictimHitShakeDurationSeconds);
                // The phone buzz rides the same local gate as the shake: only the victim's own peer, never a decoy.
                _haptics?.Buzz(haptic);
                PlayVictimSfx(sound);
            }

            if (_attribution.TryClaimAtImpact(AttributionNow, out var attackerPos))
                PlayDirectionalBeat(attackerPos);
        }

        /// <summary>
        /// The clock the attribution window runs on. <c>Time.unscaledTime</c>, not
        /// <c>Time.time</c>: this is a purely local presentation window observed from
        /// <see cref="Render"/>/<c>LateUpdate</c> on one peer, and <see cref="HitStopDriver"/>
        /// writes the process-global <c>Time.timeScale</c> on an execute — a window that
        /// silently froze mid-hit-stop would be a needless surprise.
        /// </summary>
        private static float AttributionNow => Time.unscaledTime;

        /// <summary>
        /// The directional half of the impact beat — the §3.2 motion lines and the
        /// screen-edge bearing arc. Only ever reached with a <b>named</b> attacker;
        /// there is no fallback direction, because an unattributed hit genuinely has none
        /// and the lines encode nothing else.
        /// </summary>
        private void PlayDirectionalBeat(Vector3 attackerPos)
        {
            // Declines when the attacker is standing inside the victim's own footprint:
            // normalising a near-zero vector would manufacture a bearing, which is the exact
            // failure mode HitAttribution exists to prevent, arriving through the geometry
            // instead of through a search.
            if (!HitAttribution.TryBearing(
                    transform.position, attackerPos,
                    FeedbackTuning.HitAttributionMinSeparation, out var direction))
                return;

            if (!HiddenVisibilityRules.IsHiddenFor(_controller)) StartMotionLines(direction);   // A1, as the flash

            if (_controller.HasInputAuthority && !_controller.IsDecoy)
                RaiseLocalPlayerHit(attackerPos);
        }

        /// <summary>
        /// Something that actually knows who the attacker was says so — the <b>only</b> way
        /// this component ever learns an attacker's identity. Called locally on every peer from
        /// the three places that hold real evidence: <see cref="ConfirmHits"/> (a landed direct
        /// cast, pushing the caster's position), <see cref="AbilityZone"/> (a placed trap
        /// catching someone, pushing the <i>zone's</i> position), and
        /// <see cref="OnStolen"/> (a drain that landed, pushing the position of the
        /// thief its RPC already validated). All three derive from already-replicated state, so
        /// every peer reaches the same conclusion independently — the same no-RPC pattern as
        /// <see cref="NotifyCargoLoss"/> and <see cref="NotifyZoneTriggered"/>.
        /// </summary>
        /// <remarks>
        /// Plays the direction immediately when it retro-claims an impact that already
        /// flashed without one; otherwise it just arms the window for an impact still to
        /// come. Either order works, and both happen — see <see cref="HitAttribution"/>.
        /// <para>
        /// <b>Being called twice for one event is expected and free.</b> Snatch, Sneaky Steal
        /// and Scrap each push once from <see cref="ConfirmHits"/> and once from the drain, on
        /// the same peer in the same frame. The first claims the pending impact and clears it,
        /// so the second plays nothing — while still re-arming the window for the knockback edge
        /// that may follow a frame later. <c>HitAttributionTests</c> pins both halves; the two
        /// call sites deliberately do not know about each other.
        /// </para>
        /// </remarks>
        public void NotifyAttacker(Vector3 attackerWorldPos)
        {
            if (_controller == null || _controller.IsDecoy) return;

            if (_attribution.RecordAttribution(attackerWorldPos, AttributionNow, out var claimed))
                PlayDirectionalBeat(claimed);
        }

        private void RaiseLocalPlayerHit(Vector3 attackerPos)
        {
            var handler = OnLocalPlayerHit;
            if (handler == null) return;
            try
            {
                handler(attackerPos);
            }
            catch (System.Exception e)
            {
                // A subscriber blowing up must not cost the victim their own hit feedback,
                // but it must never vanish either.
                _log?.Error(Source, "OnLocalPlayerHit subscriber threw.", e);
            }
        }

        // A TryResolveAttacker() used to sit here: a nearest-live-rival scan inside a 12 m
        // radius, which at MapGenerator.ArenaHalfSize = 25.65 is ~17% of the arena. It named
        // an attacker on no evidence, so walking into a Feather Trap drew the bearing arc at
        // whichever bystander happened to be closest while the player who laid the trap went
        // unimplicated. Do not reintroduce a proximity scan — read HitAttribution's remarks
        // for why manufactured blame is worse than no feedback in a free-for-all, and use
        // NotifyAttacker from a caller that actually holds the evidence.

        // ---- Body flash -------------------------------------------------------

        private void StartFlash() => _flashTimer = 0f;

        /// <summary>
        /// Flash animation and motion-line animation both live in <c>LateUpdate</c>, not
        /// <see cref="Render"/>, so the body-colour write lands in the same phase as
        /// <see cref="ChickenVisuals"/>'s. That component only writes when its tint or
        /// opacity actually changes, so on virtually every frame this is the sole writer;
        /// on the rare frame it does write (stun grey-out) the flash re-reads its result
        /// next frame and self-corrects. At flash end this writes back exactly
        /// <see cref="ChickenVisuals.BodyColor"/> — the last value that component pushed —
        /// so the hand-back can never corrupt the tint.
        /// </summary>
        private void LateUpdate()
        {
            AnimateFlash();
            AnimateMotionLines();
            AnimateGrabLines();
            SpawnStealGainPop(_stealPop.Tick(Time.deltaTime));
        }

        private void AnimateFlash()
        {
            if (_flashTimer < 0f)
            {
                if (_flashRestorePending) EndFlash();
                return;
            }

            float duration = Mathf.Max(0.0001f, FeedbackTuning.VictimHitFlashDurationSeconds);
            _flashTimer += Time.deltaTime;
            float t = _flashTimer / duration;

            if (t >= 1f)
            {
                _flashTimer = -1f;
                EndFlash();
                return;
            }

            // Instant attack, linear release: a hit reads as a snap, not a swell. Peak on
            // the first frame is the whole point of a 3–4 frame flash at 30 fps.
            float k = FeedbackTuning.VictimHitFlashPeakIntensity * (1f - t);

            Color body = CurrentBodyColor();
            Color flashed = Color.Lerp(body, new Color(1f, 1f, 1f, body.a), k);
            PushBodyColor(flashed);
            _flashRestorePending = true;
        }

        private void EndFlash()
        {
            if (!_flashRestorePending) return;
            _flashRestorePending = false;
            _flashTimer = -1f;
            PushBodyColor(CurrentBodyColor());
        }

        private Color CurrentBodyColor() =>
            _visuals != null ? _visuals.BodyColor : Color.white;

        private void PushBodyColor(Color color)
        {
            if (_bodyRenderers == null) return;
            for (int i = 0; i < _bodyRenderers.Length; i++)
            {
                var r = _bodyRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(ColorId, color);
                r.SetPropertyBlock(_propertyBlock);
            }
        }

        /// <summary>
        /// Prefers <see cref="ChickenVisuals"/>'s own renderer list so the flash and the
        /// class tint address exactly the same surfaces. The fallback scan deliberately
        /// keeps only real body meshes: by the time <c>Spawned</c> runs, sibling components
        /// have already parented LineRenderers, SpriteRenderers, ParticleSystemRenderers
        /// and TextMeshes under this chicken, and flashing a nameplate white would be a bug.
        /// </summary>
        /// <summary>
        /// Re-caches the flashable body renderers. Called by
        /// <see cref="ChickenController.Spawned"/> after the per-class model is parented, so
        /// the flash addresses the model whichever order the two <c>Spawned</c> callbacks ran in.
        /// </summary>
        public void RefreshBodyRenderers() => _bodyRenderers = CollectBodyRenderers();

        private Renderer[] CollectBodyRenderers()
        {
            if (_visuals != null)
            {
                var tinted = _visuals.TintedRenderers;
                if (tinted != null && tinted.Length > 0) return tinted;
            }

            var all = GetComponentsInChildren<Renderer>(includeInactive: true);
            int kept = 0;
            for (int i = 0; i < all.Length; i++)
                if (IsBodyRenderer(all[i])) kept++;

            var result = new Renderer[kept];
            int w = 0;
            for (int i = 0; i < all.Length; i++)
                if (IsBodyRenderer(all[i])) result[w++] = all[i];
            return result;
        }

        private static bool IsBodyRenderer(Renderer r)
        {
            if (r == null) return false;
            if (r is SkinnedMeshRenderer) return true;
            if (r is not MeshRenderer) return false;          // excludes Line/Sprite/Particle renderers
            return r.GetComponent<TextMesh>() == null;        // excludes nameplate / cargo text
        }

        // ---- Impact motion lines ----------------------------------------------

        private void BuildMotionLines()
        {
            int count = Mathf.Max(1, FeedbackTuning.ImpactMotionLineCount);
            var mat = TelegraphShapes.SharedSolidLineMaterial(null);   // shared across every chicken (D12b): colour is per-vertex, never mutated
            _motionLines = new LineRenderer[count];
            _grabVictims = new ChickenController[count];
            for (int i = 0; i < count; i++)
            {
                _motionLines[i] = TelegraphShapes.BuildLine(
                    transform, "ImpactMotionLine" + i, mat, MotionLineWidth, loop: false);
                _motionLines[i].enabled = false;
                _motionLines[i].sortingOrder = FeedbackTuning.StealChunkSortingOrder;   // body-height FX order (vfx.md 0.1)
            }
        }

        private void StartMotionLines(Vector3 direction)
        {
            _lineDirection = direction;
            _lineTimer = 0f;
        }

        /// <summary>
        /// §3.2's impact vector: a short fan of streaks sitting on the <i>incoming</i> side
        /// of the victim and pointing at them, so the victim's eye is dragged back toward
        /// where the hit came from. Outlives the flash by design — see
        /// <see cref="FeedbackTuning.ImpactMotionLineLifetimeSeconds"/>: the flash says
        /// "hit", the streaks say "from there", and they need their own beat to be read.
        /// </summary>
        private void AnimateMotionLines()
        {
            if (_lineTimer < 0f || _motionLines == null || _grabTimer >= 0f) return;   // a live grab owns the renderers

            float life = Mathf.Max(0.0001f, FeedbackTuning.ImpactMotionLineLifetimeSeconds);
            _lineTimer += Time.deltaTime;
            float t = _lineTimer / life;

            if (t >= 1f)
            {
                _lineTimer = -1f;
                for (int i = 0; i < _motionLines.Length; i++)
                    if (_motionLines[i] != null && _motionLines[i].enabled)
                        _motionLines[i].enabled = false;
                return;
            }

            Color c = FeedbackTuning.CanonicalKnockColor;
            c.a = 1f - t;

            Vector3 origin = transform.position;
            origin.y = MotionLineHeight;

            int count = _motionLines.Length;
            float fan = FeedbackTuning.ImpactMotionLineFanDegrees;
            float length = FeedbackTuning.ImpactMotionLineLength;

            for (int i = 0; i < count; i++)
            {
                var lr = _motionLines[i];
                if (lr == null) continue;

                // Symmetric fan around the incoming bearing: -fan, 0, +fan for the default
                // three lines, and still symmetric if the count is ever re-tuned.
                float spread = count > 1 ? (i / (float)(count - 1)) * 2f - 1f : 0f;
                Vector3 d = RotateY(_lineDirection, spread * fan);

                // The streaks slide outward slightly over their life so they read as motion
                // rather than as three static ticks.
                float drift = Mathf.Lerp(0f, length * 0.35f, t);

                Vector3 near = origin - d * (MotionLineStandoff + drift);
                Vector3 far  = near   - d * length;

                _linePoints[0] = far;
                _linePoints[1] = near;

                lr.startColor = lr.endColor = c;
                if (lr.positionCount != 2) lr.positionCount = 2;
                lr.SetPositions(_linePoints);
                if (!lr.enabled) lr.enabled = true;
            }
        }

        // ---- Steal beats (D7, vfx.md 2.1) --------------------------------------

        /// <summary>The caster half of a zero-hit Steal, on top of the grey cast ring: two grey whiff arcs at the beak. Nothing orange.</summary>
        private void PlayStealWhiff()
        {
            if (_controller == null || FoodChunkFlight.IsQuiet(_controller)) return;
            Vector3 fwd = _controller.transform.forward;
            Vector3 beak = _controller.transform.position + fwd * FeedbackTuning.StealGrabBeakDistance;
            beak.y += FeedbackTuning.StealGrabLineHeight;
            FoodChunkFlight.PlayWhiff(_controller, beak, fwd);
        }

        /// <summary>The caster half of a Wing Slam (D10): two accent arcs, one each side. Nothing on a hidden or faded caster.</summary>
        private void PlayStunArcs()
        {
            if (_controller == null || FoodChunkFlight.IsQuiet(_controller)) return;
            FoodChunkFlight.PlayStunArcs(_controller, FeedbackPalette.Current.Accent(AccentKey.Stun));
        }

        /// <summary>The victim half of a robbery, off the replicated <c>StealEventId</c> edge (<see cref="OnStolen"/>, with the
        /// resolved thief): the flying kernels. Local, on every peer; one robbery is one flight.</summary>
        public void PlayStealChunks(ChickenController thief)
        {
            if (_controller == null || _controller.IsDecoy) return;
            FoodChunkFlight.PlaySteal(_controller, thief);
        }

        // ---- I5: the thief own +n lands with the corn ----------------------------

        /// <summary>
        /// Called by <see cref="ChickenCargo"/> instead of the immediate pop for this thief own steal gain: the
        /// <c>+n</c> is held until the last stolen kernel lands (<see cref="NotifyStealFlightArrived"/>), or
        /// <see cref="FeedbackTuning.StealSelfPopFallbackSeconds"/> with no flight in the air. Presentation only.
        /// </summary>
        public void HoldStealGainPop(float delta) => _stealPop.Hold(delta);

        /// <summary><see cref="FoodChunkFlight"/>: a robbery's kernels started toward this thief.</summary>
        public void NotifyStealFlightLaunched() => _stealPop.FlightLaunched();

        /// <summary><see cref="FoodChunkFlight"/>: the last kernel of a robbery landed on this thief.</summary>
        public void NotifyStealFlightArrived() => SpawnStealGainPop(_stealPop.FlightArrived());

        /// <summary><see cref="FoodChunkFlight"/>: a flight toward this thief was recycled before it landed.</summary>
        public void NotifyStealFlightCulled() => _stealPop.FlightCulled();

        private void SpawnStealGainPop(float delta)
        {
            if (delta <= 0f || _controller == null) return;
            FloatingCombatText.SpawnCargoPop(_controller, _controller.PopAnchor(), delta);
            PlayOwnSfx(SfxId.StealGrab);   // the cha-ching lands with the corn, like the +n
        }

        private void AddGrabVictim(ChickenController victim)
        {
            if (_grabVictims == null || _grabCount >= _grabVictims.Length) return;
            _grabVictims[_grabCount++] = victim;
        }

        private void BeginGrabLines(Color accent)
        {
            if (_grabCount == 0 || _controller == null || FoodChunkFlight.IsQuiet(_controller)) { _grabCount = 0; return; }
            _grabColor = accent;
            _grabReduced = PlayerPreferences.ReducedMotionEnabled;
            _grabTimer = 0f;
            for (int i = 0; i < _motionLines.Length; i++)
                if (_motionLines[i] != null) _motionLines[i].widthMultiplier = FeedbackTuning.StealGrabWidth;
        }

        /// <summary>
        /// Grab lines: per victim a line from the caster beak toward the victim that extends to 80 % over 0.08 s and retracts over
        /// 0.10 s (a snatch, not a hit), staggered 0.06 s per victim on the three impact renderers. Reduced Motion: one 0.15 s alpha
        /// flash of the extended lines. No line toward a bird this peer cannot see, none from a hidden caster.
        /// </summary>
        private void AnimateGrabLines()
        {
            if (_grabTimer < 0f || _motionLines == null) return;
            _grabTimer += Time.deltaTime;
            if (_grabTimer >= StealBeatRules.GrabTotalSeconds(_grabCount, _grabReduced) || FoodChunkFlight.IsQuiet(_controller))
            {
                EndGrabLines();
                return;
            }

            Vector3 beak = transform.position + transform.forward * FeedbackTuning.StealGrabBeakDistance;
            beak.y = transform.position.y + FeedbackTuning.StealGrabLineHeight;

            for (int i = 0; i < _motionLines.Length; i++)
            {
                var lr = _motionLines[i];
                if (lr == null) continue;
                var victim = i < _grabCount ? _grabVictims[i] : null;
                float el = _grabReduced ? _grabTimer : _grabTimer - StealBeatRules.GrabStart(i);
                float alpha = StealBeatRules.GrabAlpha(el, _grabReduced);
                if (victim == null || alpha <= 0f || !StealBeatRules.GrabLineApplies(FoodChunkFlight.IsQuiet(victim)))
                {
                    if (lr.enabled) lr.enabled = false;
                    continue;
                }

                Vector3 target = victim.transform.position;
                target.y = beak.y;
                _grabPoints[0] = beak;
                _grabPoints[1] = Vector3.Lerp(beak, target, StealBeatRules.GrabExtent(el, _grabReduced));

                var c = _grabColor;
                c.a = alpha;
                lr.startColor = lr.endColor = c;
                if (lr.positionCount != 2) lr.positionCount = 2;
                lr.SetPositions(_grabPoints);
                if (!lr.enabled) lr.enabled = true;
            }
        }

        private void EndGrabLines()
        {
            _grabTimer = -1f;
            _grabCount = 0;
            if (_motionLines == null) return;
            for (int i = 0; i < _motionLines.Length; i++)
            {
                if (_motionLines[i] == null) continue;
                _motionLines[i].widthMultiplier = MotionLineWidth;
                if (_motionLines[i].enabled) _motionLines[i].enabled = false;
                _grabVictims[i] = null;
            }
        }

        // ---- Control-state floating text --------------------------------------

        /// <summary>The control pop is the word only (spec section 12 E2): the badge row owns the countdown.</summary>
        private void SpawnControlText(string label, Color color, ChickenStatusBadges.Badge entering)
        {
            FloatingCombatText.Spawn(_controller, _controller.PopAnchorEntering(entering), label, color);
        }

        /// <summary>
        /// The bare SLOW word on every peer, with no number (spec section 12 E2, 2026-11-08, supersedes the old
        /// SLOW 45% magnitude pop). Pops are words only: the badge row and the snail glyph carry the slow state,
        /// and the blue colour plus the word keep the two coding channels (the darker text tint, E6a).
        /// </summary>
        private void SpawnSlowText()
        {
            FloatingCombatText.Spawn(_controller, _controller.PopAnchorEntering(ChickenStatusBadges.Badge.Slow),
                UiText.Get(UiKeys.HudPopSlow), FeedbackTuning.CanonicalSlowTextColor);
        }

        private Vector3 TextAnchorPoint() => _controller.PopAnchor();

        // ---- Execute / removal (§3.4) -----------------------------------------

        /// <summary>
        /// Fired by <see cref="ChickenCombat.OnDeath"/> on every peer the instant
        /// <c>IsRemoved</c> goes true. The death camera shake is issued here and only here
        /// (it lived in <c>ChickenCombat.Render</c> until gameplay stopped calling presentation): two call sites
        /// for one shake is how a re-tune silently stops working.
        /// </summary>
        private void HandleRemoval()
        {
            // D9 re-verify: the removal feathers obey the same hidden-bird gate as the rest of the tells (a faded remote bird that
            // is removed shows nothing here; ChickenVFX's own removal burst is gated the same way).
            if (_vfx != null && !HiddenVisibilityRules.IsHiddenFor(_controller)) _vfx.EmitFeathers(in _featherEmit, 0.7f);

            // Knocked out: the long buzz, on the victim's own peer (a decoy shares its caster's input authority).
            if (HasInputAuthority && _controller != null && !_controller.IsDecoy) _haptics?.Buzz(HapticKind.Stun);

            // Hit-stop is the victim's own beat only — see HitStopDriver's remarks for why
            // the killer does not get one.
            if (_enableHitStop && HasInputAuthority)
            {
                HitStopDriver.Request(this,
                    FeedbackTuning.ExecuteHitStopTimeScale,
                    FeedbackTuning.ExecuteHitStopDurationSeconds);
            }

            // FEEDBACK.md §3.4's death shake, on the victim's own peer. !IsDecoy as well as HasInputAuthority: a
            // decoy shares its caster's InputAuthority, so without the second term killing a decoy shook the
            // caster's camera as if they had died.
            if (HasInputAuthority && _controller != null && !_controller.IsDecoy && MatchCamera.Instance != null)
                MatchCamera.Instance.ApplyShake(FeedbackTuning.DeathShakeMagnitude, FeedbackTuning.DeathShakeDurationSeconds);
        }

        /// <summary>
        /// Fired by <see cref="ChickenCombat.OnRespawn"/> on every peer when the removal ends: the local player's
        /// "BACK IN" cue, on the peer of the chicken that came back (never for a decoy, which shares input authority).
        /// </summary>
        private void HandleRespawn()
        {
            if (HasInputAuthority && _controller != null && !_controller.IsDecoy) LocalRespawnCue.Raise();
        }

        // ---- Particles --------------------------------------------------------

        /// <summary>Plays this chicken's white hit-confirm spark. Called locally by the
        /// <i>caster</i>'s <see cref="HitFeedback"/> — not an RPC; both peers reach the
        /// same conclusion from the replicated cast event.</summary>
        public void PlayHitSpark()
        {
            CluckWars.Diagnostics.FirstUseMarkers.Note(CluckWars.Diagnostics.FirstUseKind.HitSpark);   // breadcrumb only
            if (HiddenVisibilityRules.IsHiddenFor(_controller)) return;   // A1: no spark on a hidden victim for a remote peer
            if (_vfx != null) _vfx.EmitSparkles(in _sparkEmit, 0.9f);
        }

        private void BuildParticleEmits()
        {
            _vfx = GetComponent<ChickenVFX>();
            // §3.2: brief white hit-confirm spark at each victim. Short, fast, pure white: a different read from the warm
            // gold ability burst, so "it connected" and "I cast something" never look like the same event.
            _sparkEmit = new ChickenVFX.FxEmit
            {
                Count = HitSparkCount, Color = Color.white, SizeMin = 0.24f, SizeMax = 0.42f,
                SpeedMin = 3.0f, SpeedMax = 6.0f, LifeMin = 0.10f, LifeMax = 0.20f,
                Shape = ChickenVFX.FxShape.Sphere, Radius = 0.16f, Gravity = 0.6f,
            };
            // §3.4: slow, floaty, cream feathers: the aftermath drifting down, layered on the class-tint death feathers.
            _featherEmit = new ChickenVFX.FxEmit
            {
                Count = FeatherBurstCount, Color = FeatherColor, SizeMin = 0.30f, SizeMax = 0.50f,
                SpeedMin = 1.2f, SpeedMax = 3.0f, LifeMin = 0.70f, LifeMax = 1.30f,
                Shape = ChickenVFX.FxShape.Sphere, Radius = 0.35f, Gravity = 0.18f, RandomRotation = true,
            };
        }

        // ---- Small math helpers -----------------------------------------------

        /// <summary>Rotates a planar vector around +Y without building a quaternion —
        /// same helper <c>TelegraphShapes</c> keeps private for its cone arc.</summary>
        private static Vector3 RotateY(Vector3 v, float deg)
        {
            float rad = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return new Vector3(v.x * c + v.z * s, 0f, -v.x * s + v.z * c);
        }
    }

    /// <summary>
    /// The single owner of the execute hit-stop (FEEDBACK.md §3.4). Exists as its own
    /// persistent object rather than as logic inside <see cref="HitFeedback"/> because
    /// <c>Time.timeScale</c> is <b>process-global</b>: in a Shared-Mode session it slows the
    /// local Fusion clock, every animator, every particle system and every other chicken on
    /// this peer, not just the one that died. A stuck <c>timeScale</c> is a hung game, so
    /// this type is built entirely around never leaving one behind.
    /// </summary>
    /// <remarks>
    /// The four guarantees, and how each is met:
    /// <list type="number">
    ///   <item><b>Scope.</b> <see cref="HitFeedback.HandleRemoval"/> only calls
    ///   <see cref="Request"/> when the removed chicken has <c>HasInputAuthority</c> — i.e.
    ///   on the dying player's own peer. The killer deliberately gets no hit-stop: naming
    ///   the killer locally would need the attacker id replicated, and this stage may not
    ///   add networked state. A peer watching two other chickens fight never dips.</item>
    ///   <item><b>No nesting.</b> <see cref="Request"/> returns immediately while a dip is
    ///   already running, so a double kill cannot stack two dips or extend one forever.</item>
    ///   <item><b>Always restored.</b> The dip is driven off <c>Time.unscaledTime</c>, which
    ///   the dip itself cannot slow, and is released from <c>Update</c>,
    ///   <c>OnDisable</c>, <c>OnDestroy</c>, <c>OnApplicationQuit</c>, a scene-load-safe
    ///   <c>DontDestroyOnLoad</c> host, and a subsystem-registration reset that forces
    ///   <c>timeScale = 1</c> at the start of every play session. The requester being
    ///   destroyed mid-dip cannot strand it — the driver is not parented to the chicken.</item>
    ///   <item><b>Escape hatch.</b> <c>HitFeedback._enableHitStop</c> turns the whole thing
    ///   off from the Inspector without a code change.</item>
    /// </list>
    ///
    /// <b>Known cost, accepted.</b> Fusion advances its local simulation on scaled time, so
    /// a 0.08 s dip at <see cref="FeedbackTuning.ExecuteHitStopTimeScale"/> = 0.15 leaves
    /// this peer roughly 68 ms behind the session clock and it resyncs afterwards. That
    /// lands at the exact moment a chicken was executed and is already visually chaotic,
    /// and it is one-shot per death. If a live session shows it as a snap, clear
    /// <c>_enableHitStop</c> on the Chicken prefab.
    /// </remarks>
    internal sealed class HitStopDriver : MonoBehaviour
    {
        private static HitStopDriver     _instance;
        private static UnityEngine.Object _requester;
        private static bool              _active;

        private float _endUnscaledTime;

        /// <summary>Starts a dip if none is running. No-ops on a nested request, a
        /// non-positive duration, outside play mode, or if the host cannot be created.</summary>
        public static void Request(UnityEngine.Object requester, float timeScale, float durationSeconds)
        {
            if (_active) return;                       // guarantee 2: never nest
            if (durationSeconds <= 0f) return;
            if (!Application.isPlaying) return;

            var driver = Ensure();
            if (driver == null) return;

            driver._endUnscaledTime = Time.unscaledTime + durationSeconds;
            _requester = requester;
            _active    = true;

            // Clamped so a bad tuning value can never fully freeze the process.
            Time.timeScale = Mathf.Clamp(timeScale, 0.05f, 1f);
        }

        /// <summary>Releases a dip early if <paramref name="requester"/> is the one that
        /// started it — called from the requester's <c>OnDisable</c>/<c>OnDestroy</c>/
        /// <c>Despawned</c> so a chicken destroyed mid-dip is doubly covered.</summary>
        public static void CancelIfRequestedBy(UnityEngine.Object requester)
        {
            if (!_active) return;
            if (requester != null && _requester != null && _requester != requester) return;
            Release();
        }

        private static HitStopDriver Ensure()
        {
            if (_instance != null) return _instance;

            // HideAndDontSave already implies "survives a scene load", so no
            // DontDestroyOnLoad call (which would only add a warning path here).
            var go = new GameObject("[HitStop]") { hideFlags = HideFlags.HideAndDontSave };
            _instance = go.AddComponent<HitStopDriver>();
            return _instance;
        }

        private static void Release()
        {
            _active    = false;
            _requester = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            // Unscaled: the dip must not be able to extend its own deadline.
            if (_active && Time.unscaledTime >= _endUnscaledTime) Release();
        }

        private void OnDisable()          { if (_active) Release(); }
        private void OnDestroy()          { if (_active) Release(); if (_instance == this) _instance = null; }
        private void OnApplicationQuit()  { if (_active) Release(); }

        /// <summary>
        /// Belt and braces for the Editor: with "Enter Play Mode Options" suppressing the
        /// domain reload, a <c>timeScale</c> left dipped by a previous run would otherwise
        /// carry into the next one. Forces a clean slate at the start of every session.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance  = null;
            _requester = null;
            _active    = false;
            if (!Mathf.Approximately(Time.timeScale, 1f)) Time.timeScale = 1f;
        }
    }
}
