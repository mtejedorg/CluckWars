using CluckWars.Gameplay;
using CluckWars.Injection;
using CluckWars.Logging;
using CluckWars.Services;
using CluckWars.Settings;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zenject;

namespace CluckWars.Visuals
{
    /// <summary>
    /// Isometric camera (45° yaw + 30° pitch, orthographic) that smooth-follows
    /// the local chicken. Closer framing than the original ART.md §2 "fixed
    /// full-map" spec — chickens read clearly without squinting. Set
    /// <c>_followLocalChicken</c> to <c>false</c> if you want the old
    /// fixed-camera behavior; it falls back to <c>_focusPoint</c> at the map
    /// center.
    /// </summary>
    /// <remarks>
    /// Lives on the Main Camera GameObject in Game.unity. Tracks the chicken
    /// whose <c>HasInputAuthority</c> is true; falls back to the configured
    /// focus point during intro / between matches / after despawn.
    /// </remarks>
    [RequireComponent(typeof(Camera))]
    public sealed class MatchCamera : MonoBehaviour
    {
        [Header("Angle")]
        [Tooltip("Yaw — rotation around the Y axis. 45° gives the canonical isometric view.")]
        [Range(0f, 360f)]
        [SerializeField] private float _yaw = 45f;

        [Tooltip("Pitch — downward tilt from horizontal. 30° per ART.md §2.")]
        [Range(0f, 90f)]
        [SerializeField] private float _pitch = 30f;

        [Header("Framing")]
        [Tooltip("Fallback world-space point the camera looks at when no local chicken is found (intro / between matches).")]
        [SerializeField] private Vector3 _focusPoint = Vector3.zero;

        [Tooltip("How far back to pull the camera along its view axis. Doesn't affect ortho framing, but URP measures " +
                 "shadow distance from the camera, so the far (top-edge) ground sits at ~distance + 9.7 m: keep this " +
                 "well under every RP asset's shadowDistance or shadows vanish (Phase 8 A6: 30 put the whole view " +
                 "beyond Mobile's shadow range).")]
        [Min(1f)]
        [SerializeField] private float _distance = 15f;

        [Tooltip("Near clip plane. Negative is legal for an orthographic camera and keeps the tall surround trees " +
                 "(up to ~6.2 m) at the bottom screen edge from being sliced open now that the camera sits only 15 m back.")]
        [SerializeField] private float _nearClipPlane = -6f;

        [Tooltip("Half the vertical view height in world units, LANDSCAPE. Smaller = more zoomed in. 5.6 per GDD v0.5. " +
                 "Portrait derives its own size from the aspect (OrientationFraming); landscape uses this at every aspect.")]
        [Min(1f)]
        [SerializeField] private float _orthoSize = 5.6f;

        [Header("Follow")]
        [Tooltip("If true, the camera smooth-follows whichever chicken has HasInputAuthority on this peer.")]
        [SerializeField] private bool _followLocalChicken = true;

        [Tooltip("SmoothDamp time-to-target on the focus point. Smaller = snappier, bigger = floatier. 0.15s is a good arena-game feel.")]
        [Min(0f)]
        [SerializeField] private float _followSmoothTime = 0.15f;

        [Tooltip("Seconds between scans for the local chicken when we don't have a cached reference. Cheap; 0.5s avoids hammering FindObjectsByType.")]
        [Min(0.1f)]
        [SerializeField] private float _localChickenSearchInterval = 0.5f;

        [Header("TV screen (couch mode)")]
        [Tooltip("Couch mode (TV SCREEN): metres of ground kept visible around the arena edge in the whole-map view. Small, so " +
                 "the birds stay as large as the screen allows; the warm-up overview uses the full surround band instead.")]
        [Min(0f)]
        [SerializeField] private float _screenMargin = 1.5f;

        [Tooltip("Couch mode (TV SCREEN): the height (m) the whole-map view must keep in frame at the arena edge (fences, coops).")]
        [Min(0f)]
        [SerializeField] private float _screenHeight = 2.5f;

        [Header("Background")]
        [Tooltip("Solid background color when no skybox is in use.")]
        [SerializeField] private Color _backgroundColor = new Color(0.45f, 0.58f, 0.66f, 1f);

        [Tooltip("If true, force solid color clear over whatever the scene was configured with.")]
        [SerializeField] private bool _useSolidColor = true;

        private const string Source = "MatchCamera";

        // Runtime state
        private ILogService _log;
        private Camera _camera;
        // Per-orientation framing (OrientationFraming), recomputed from the live aspect every ApplyCamera.
        private OrientationFraming.Result _framing;
        private float _loggedFramingAspect = -1f;
        private UniversalAdditionalCameraData _urpData;
        private RenderPipelineAsset _appliedTier;
        private bool _tierApplied;
        private bool _bakedHaze;
        private ChickenController _localChicken;
        private Vector3 _currentFocus;
        private Vector3 _focusVelocity;
        private float _nextLocalChickenSearchTime;

        // Arena warm-up framing (ArenaReadinessDriver): a whole-arena overview with the same camera, render target and post.
        private bool _warmupActive;
        private Vector3 _warmupFocus;
        private float _warmupOrthoSize, _warmupDistance;

        // Couch mode (TV SCREEN): a whole-arena view held for the whole session, never following anyone.
        private bool _screenOverview;
        private ArenaWarmupFraming _screenFraming;
        private bool _screenLogged;

        // Couch mode, the phone side: the controller-only view draws no world, just the player's colour (CouchPad).
        private int _savedCullingMask = ~0;
        private bool _padCulling;

        // Follow state: the first time the local chicken is found the camera SNAPS onto it (no swing from the scene's defaults).
        private bool _hadLocalChicken;
        private bool _followSettled;

        // Screen shake
        private float _shakeRemaining;
        private float _shakeDuration;
        private float _shakePeak;

        /// <summary>Current camera yaw angle in degrees.</summary>
        public float CurrentYaw => _yaw;

        /// <summary>
        /// The yaw (0..360) the camera settles at for seat <paramref name="corner"/> (0..3): the bearing from that corner toward
        /// the arena centre, so the seat's home corner sits at the bottom of the screen (225, 135, 45, 315 for seats 0..3).
        /// False for an unknown corner. Public so the pennant facing test (Phase 8 D7) reads the real rule, not a copy.
        /// </summary>
        public static bool TryYawForCorner(int corner, out float yaw)
        {
            // Only the BEARING from the corner toward the centre matters and a bearing is scale-invariant, so these are
            // unit directions, not real corner coordinates (literal coordinates went stale when the arena was resized x1.35).
            Vector2 cornerDir = corner switch
            {
                0 => new Vector2(+1f, +1f),
                1 => new Vector2(-1f, +1f),
                2 => new Vector2(-1f, -1f),
                3 => new Vector2(+1f, -1f),
                _ => Vector2.zero,
            };
            yaw = 0f;
            if (cornerDir == Vector2.zero) return false;
            // Bearing from base toward centre (-c.x, -c.z)
            yaw = Mathf.Atan2(-cornerDir.x, -cornerDir.y) * Mathf.Rad2Deg;
            if (yaw < 0f) yaw += 360f;
            return true;
        }

        /// <summary>
        /// Scene-wide singleton set in <c>Awake</c>. Abilities and combat use this
        /// to trigger positional impulses without needing a direct reference.
        /// </summary>
        public static MatchCamera Instance { get; private set; }

        /// <summary>
        /// The match <see cref="UnityEngine.Camera"/>, already cached. Exposed so per-frame
        /// consumers (<see cref="RivalIndicator"/>) do not each repeat the
        /// <c>GetComponent&lt;Camera&gt;()</c> this class has done once in <c>Awake</c> —
        /// that lookup was running once per chicken per frame against a 30fps mid-range
        /// Android budget.
        /// </summary>
        public Camera Camera => _camera;

        /// <summary>
        /// The chicken this camera follows (this peer's input-authority, non-decoy chicken), or null
        /// before it spawns. May briefly hold a despawned reference until the next throttled re-scan,
        /// so callers check <c>Object.IsValid</c>. Read by <see cref="FenceFadeDriver"/>.
        /// </summary>
        public ChickenController LocalChicken => _localChicken;

        /// <summary>True once the render tier (post-processing, baked haze) has been applied from the active pipeline asset.</summary>
        public bool RenderTierApplied => _tierApplied;

        /// <summary>True while the warm-up overview framing is in force (<see cref="BeginWarmupFraming"/>).</summary>
        public bool WarmupFramingActive => _warmupActive;

        /// <summary>
        /// True when the camera sits on the local chicken at its final corner yaw with no SmoothDamp travel left (focus within
        /// 5 cm, yaw within 0.2 degrees), and no warm-up framing is active. The arena readiness Camera gate reads it.
        /// </summary>
        public bool FollowSettled => _followSettled;

        /// <summary>True when this peer is the couch-mode TV SCREEN and the camera holds the whole-map view.</summary>
        public bool ScreenOverview => _screenOverview;

        [Inject]
        public void Construct(ILogService log) => _log = log;

        /// <summary>Optional: the TV SCREEN flag turns on the whole-map view. A separate method so <see cref="Construct"/> keeps its signature.</summary>
        [Inject]
        public void InjectSession([InjectOptional] ISessionSelectionService session = null) =>
            _screenOverview = session != null && ScreenSeatRules.IsScreen(session.Mode, session.TvScreen);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => Instance = null;

        // A destroyed camera must not stay reachable: a caller holding the stale reference would pass a plain
        // null check written with ?. and then touch a dead object.
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            SelfInject.Ensure(this, _log != null);
            _camera = GetComponent<Camera>();
            // See-through fence near the local bird (Phase 6 chunk 7f). Added here rather than on the
            // scene object so every scene with a match camera gets it without a scene edit.
            if (GetComponent<FenceFadeDriver>() == null) gameObject.AddComponent<FenceFadeDriver>();
            // Performance Mode fence (Phase 8 S5): draws the lighter fence panels while the mode is on.
            if (GetComponent<FencePerformanceSwap>() == null) gameObject.AddComponent<FencePerformanceSwap>();
            // Mobile-tier baked surround haze (Phase 8 C F1): swaps the hazed material copies in on the Mobile tier.
            if (GetComponent<SurroundHazeSwap>() == null) gameObject.AddComponent<SurroundHazeSwap>();
            _currentFocus = _focusPoint;
            ApplyRenderTier();
            ApplyCamera();
            ApplyTransform(_currentFocus);
        }

#if UNITY_EDITOR
        // Live-preview in the editor when tweaking tunables.
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            _camera = GetComponent<Camera>();
            _currentFocus = _focusPoint;
            ApplyCamera();
            ApplyTransform(_currentFocus);
        }
#endif

        private void LateUpdate()
        {
            UpdateCouchPad();

            // Camera config can change in the inspector at runtime (orthoSize,
            // background) — cheap to push every frame.
            ApplyRenderTier();
            ApplyCamera();

            // Warm-up overview (ArenaReadinessDriver): the framing is fixed, the follow state is untouched until it ends and snaps.
            if (_warmupActive)
            {
                _followSettled = false;
                ApplyTransform(_warmupFocus);
                return;
            }

            // Couch mode (TV SCREEN): the whole arena, always; nothing to follow, so it is settled as soon as it is applied
            // (the arena readiness Camera gate reads FollowSettled). Shake still applies: the screen is where everyone looks.
            if (_screenOverview)
            {
                ApplyTransform(_screenFraming.Focus);
                _followSettled = true;
                ApplyShakeOffset();
                return;
            }

            // Resolve target — local chicken position if follow is on + the
            // chicken has spawned, otherwise the configured focus point.
            var target = _followLocalChicken
                ? ResolveLocalChickenPosition()
                : _focusPoint;

            // The first frame the local chicken exists the camera snaps onto it (focus and yaw): it used to swing in from the
            // scene defaults (map centre, 45 degrees) with the SmoothDamp / yaw lerp, visibly, as the world was revealed.
            bool acquired = _localChicken != null && !_hadLocalChicken;
            _hadLocalChicken = _localChicken != null;

            // Per-player corner rotation (GDD v0.5 Section 3.1 & Phase 4):
            // Rotate camera by local chicken's HomeCornerIndex so home corner sits at bottom of screen.
            bool haveYaw = TryLocalYaw(out float targetYaw);
            if (haveYaw) _yaw = acquired ? targetYaw : Mathf.LerpAngle(_yaw, targetYaw, Time.deltaTime * 5f);

            if (acquired) { _currentFocus = target; _focusVelocity = Vector3.zero; }
            else _currentFocus = Vector3.SmoothDamp(_currentFocus, target, ref _focusVelocity, _followSmoothTime);
            ApplyTransform(_currentFocus);

            _followSettled = _localChicken != null
                && (!haveYaw || Mathf.Abs(Mathf.DeltaAngle(_yaw, targetYaw)) < 0.2f)
                && (_currentFocus - target).sqrMagnitude < 0.0025f;

            ApplyShakeOffset();
        }

        // Screen shake — positional impulse that decays linearly to zero
        // over the requested duration. Applied after ApplyTransform so it's
        // additive to the follow position, not smoothed out by SmoothDamp.
        private void ApplyShakeOffset()
        {
            if (_shakeRemaining > 0f)
            {
                float t   = _shakeDuration > 0f ? _shakeRemaining / _shakeDuration : 0f;
                float mag = _shakePeak * t;
                _shakeRemaining = Mathf.Max(0f, _shakeRemaining - Time.deltaTime);
                if (_shakeRemaining <= 0f) _shakePeak = 0f;

                transform.position += new Vector3(
                    (Random.value * 2f - 1f) * mag,
                    (Random.value * 2f - 1f) * mag * 0.3f,  // less vertical jitter
                    (Random.value * 2f - 1f) * mag);
            }
        }

        /// <summary>
        /// Trigger a positional shake impulse on the camera. If a stronger or longer
        /// shake is already running it wins; otherwise the new values override.
        /// Safe to call from any peer — guards internally so only the local camera shakes.
        /// No-ops entirely when the player has turned on
        /// <see cref="PlayerPreferences.ReducedMotionEnabled"/>.
        /// </summary>
        /// <remarks>
        /// <b>Full suppression, not attenuation.</b> A scaled-down shake is still shake: the
        /// vestibular response this preference exists to avoid is triggered by unrequested
        /// camera movement, not by its amplitude, so "quieter" would keep the symptom and only
        /// remove the effect. Attenuating would also be dishonest about what the toggle does,
        /// and would leave a magnitude for a future re-tune of <c>FeedbackTuning</c> to creep
        /// back up.
        ///
        /// <b>Nothing gameplay-critical is lost.</b> Every shake in the game is a redundant
        /// emphasis layer over a cue that is already carried some other way, and none is the
        /// sole signal for anything: the death shake (<c>ChickenCombat</c>) rides on the stun
        /// animation, the stun SFX and the replicated <c>IsRemoved</c> state; the caster
        /// micro-shake (<c>ChickenVFX</c>) rides on the ability particle burst in the ability's
        /// accent colour; the hit-confirm shakes (<c>HitFeedback</c>) ride on the hit spark,
        /// the hit flash and the floating damage text. A player with this on is told everything
        /// a player with it off is told.
        ///
        /// Gated HERE rather than at the call sites on purpose. This is the one chokepoint all
        /// three of those pass through, so a shake added later is covered by default instead of
        /// by remembering — the failure mode of per-call-site gating is a new shake that quietly
        /// ignores the preference. The read is a cached static field after its first touch, so
        /// it costs nothing at the per-cast rate this is called at.
        /// </remarks>
        public void ApplyShake(float magnitude, float duration)
        {
            if (PlayerPreferences.ReducedMotionEnabled) return;

            if (magnitude > _shakePeak)
            {
                _shakePeak      = magnitude;
                _shakeDuration  = duration;
                _shakeRemaining = duration;
            }
            else if (_shakeRemaining < duration)
            {
                _shakeRemaining = duration;
            }
        }

        /// <summary>The yaw the local chicken's home corner calls for (<see cref="TryYawForCorner"/>), when it has one.</summary>
        private bool TryLocalYaw(out float yaw)
        {
            yaw = 0f;
            return _localChicken != null && _localChicken.HomeCornerIndex >= 0 && _localChicken.HomeCornerIndex < 4
                && TryYawForCorner(_localChicken.HomeCornerIndex, out yaw);
        }

        /// <summary>
        /// Arena warm-up (<see cref="ArenaReadinessDriver"/>): reframes the camera to show the WHOLE arena plus its surround band
        /// (<see cref="ArenaWarmupFraming"/>), at the yaw the match will use, until <see cref="EndWarmupFraming"/>. Same camera,
        /// render target, post-processing and haze as the match, so the shader programs the overview compiles are the match's own.
        /// False when there is no camera.
        /// </summary>
        public bool BeginWarmupFraming(float arenaHalfSize, float surroundMargin, float surroundHeight)
        {
            if (_camera == null) return false;
            // Scan for the local chicken first so the overview shares the match's yaw (the seat's corner rotation).
            _nextLocalChickenSearchTime = 0f;
            if (_followLocalChicken) ResolveLocalChickenPosition();
            if (TryLocalYaw(out float yaw)) _yaw = yaw;

            var f = ArenaWarmupFraming.Compute(arenaHalfSize, surroundMargin, surroundHeight, _yaw, _pitch,
                _camera.aspect > 0.01f ? _camera.aspect : 16f / 9f, _distance);
            _warmupFocus = f.Focus;
            _warmupOrthoSize = f.OrthoSize;
            _warmupDistance = f.Distance;
            _warmupActive = true;
            _followSettled = false;
            ApplyCamera();
            ApplyTransform(_warmupFocus);
            return true;
        }

        /// <summary>Ends the warm-up framing: back to follow mode, SNAPPED onto the local chicken at its final yaw (no SmoothDamp
        /// travel, velocity zeroed).</summary>
        public void EndWarmupFraming()
        {
            _warmupActive = false;
            SnapToFollowTarget();
        }

        /// <summary>Puts the camera exactly on its follow target (focus + yaw) now, with the SmoothDamp velocity zeroed.</summary>
        public void SnapToFollowTarget()
        {
            _nextLocalChickenSearchTime = 0f;   // force the local chicken scan
            var target = _followLocalChicken ? ResolveLocalChickenPosition() : _focusPoint;
            if (TryLocalYaw(out float yaw)) _yaw = yaw;
            _currentFocus = target;
            _focusVelocity = Vector3.zero;
            _hadLocalChicken = _localChicken != null;
            ApplyCamera();
            ApplyTransform(_currentFocus);
        }

        private Vector3 ResolveLocalChickenPosition()
        {
            // Lost / never had reference? Throttled re-scan for the local
            // chicken. HasInputAuthority disambiguates from remote-player chickens
            // that also live in the scene; !IsDecoy disambiguates from this player's
            // own Doppelganger decoy, which shares that same InputAuthority.
            if (_localChicken == null || _localChicken.Object == null || !_localChicken.Object.IsValid)
            {
                if (Time.unscaledTime >= _nextLocalChickenSearchTime)
                {
                    _nextLocalChickenSearchTime = Time.unscaledTime + _localChickenSearchInterval;
                    _localChicken = FindLocalChicken();
                }
            }

            return _localChicken != null ? _localChicken.transform.position : _focusPoint;
        }

        // The shared rule (input authority AND not a decoy: a Doppelganger shares its caster's InputAuthority, and
        // once latched the camera followed the decoy for its whole lifetime).
        private static ChickenController FindLocalChicken() => ChickenController.Local;

        /// <summary>
        /// Couch mode, the phone side: decides the controller-only view (<see cref="CouchPad.ShowsPadOnly"/>) once per frame
        /// and culls the whole world while it shows, restoring the camera's own mask after. The touch HUD is a UI Toolkit
        /// panel, drawn whatever the camera culls.
        /// </summary>
        private void UpdateCouchPad()
        {
            var gm = GameManager.Instance;
            bool hasScreen = gm != null && gm.Object != null && gm.Object.IsValid && gm.ScreenPlayer != Fusion.PlayerRef.None;
            if (_localChicken == null || _localChicken.Object == null || !_localChicken.Object.IsValid) _localChicken = FindLocalChicken();
            bool pad = CouchPad.ShowsPadOnly(Application.isMobilePlatform, hasScreen, _screenOverview, _localChicken != null,
                PlayerPreferences.PadOnlyInTvGames);
            if (pad != CouchPad.PadOnlyActive) _log?.Info(Source, $"Controller-only view {(pad ? "on" : "off")} (TV game: {hasScreen}).");
            CouchPad.PadOnlyActive = pad;
            if (_camera == null) return;
            if (pad && !_padCulling) { _savedCullingMask = _camera.cullingMask; _camera.cullingMask = 0; _padCulling = true; }
            else if (!pad && _padCulling) { _camera.cullingMask = _savedCullingMask; _padCulling = false; }
        }

        /// <summary>
        /// Couch mode (TV SCREEN): the whole-arena framing (<see cref="ArenaWarmupFraming"/>, the warm-up's own rule) with a
        /// small margin instead of the surround band, at the current yaw and live aspect (a window resize reframes it).
        /// </summary>
        private void ComputeScreenFraming()
        {
            float aspect = _camera != null && _camera.aspect > 0.01f ? _camera.aspect : 16f / 9f;
            _screenFraming = ArenaWarmupFraming.Compute(MapGenerator.ArenaHalfSize, _screenMargin, _screenHeight, _yaw, _pitch, aspect, _distance);
            if (_screenLogged) return;
            _screenLogged = true;
            _log?.Info(Source, System.FormattableString.Invariant(
                $"TV SCREEN whole-map view: half={MapGenerator.ArenaHalfSize:F1} margin={_screenMargin:F1} ortho={_screenFraming.OrthoSize:F2} distance={_screenFraming.Distance:F1} yaw={_yaw:F0}."));
        }

        private void ApplyCamera()
        {
            if (_camera == null) return;
            _camera.orthographic = true;
            // Read from the live aspect every frame: a rotation (or a Game View resize) reframes on the next LateUpdate.
            // Outside Play Mode (OnValidate) it is always the landscape framing, so a portrait Game View never writes
            // portrait ortho / near clip / focus values into Game.unity.
            _framing = OrientationFraming.Compute(OrientationFraming.FramingAspect(Application.isPlaying, _camera.aspect),
                _orthoSize, _nearClipPlane, _distance, _pitch);
            if (_screenOverview && !_warmupActive) ComputeScreenFraming();
            _camera.orthographicSize = _warmupActive ? _warmupOrthoSize : _screenOverview ? _screenFraming.OrthoSize : _framing.OrthoSize;
            _camera.nearClipPlane = _warmupActive || _screenOverview ? _nearClipPlane : _framing.NearClip;
            LogVisibleGround();
            if (CouchPad.PadOnlyActive && _localChicken != null)
            {
                // Couch mode, controller-only view: no world, a flat backdrop in the player's colour.
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = CouchPad.Backdrop(PlayerColors.ForCorner(_localChicken.HomeCornerIndex));
                return;
            }
            if (_useSolidColor)
            {
                _camera.clearFlags = CameraClearFlags.SolidColor;
                // Mobile tier: the PC haze pass also hazes background pixels, so bake the same blend into the clear colour.
                _camera.backgroundColor = _bakedHaze ? SurroundHazeMapSO.HazedBackground(_backgroundColor) : _backgroundColor;
            }
        }

        /// <summary>
        /// Post-processing on the PC tier only (<see cref="RenderTierPolicy"/>). Runtime-only, never from
        /// OnValidate, so Game.unity keeps the cheap serialized default (post off). Re-applied only when the
        /// active pipeline asset changes (a reference compare per frame): quality switches and the Editor
        /// tier-preview tools swap it mid-match.
        /// </summary>
        private void ApplyRenderTier()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (_tierApplied && rp == _appliedTier) return;
            _appliedTier = rp;
            _tierApplied = true;
            _bakedHaze = RenderTierPolicy.MobileBakedHazeFor(rp);
            if (_urpData == null && !TryGetComponent(out _urpData)) return;
            _urpData.renderPostProcessing = RenderTierPolicy.PostProcessingFor(rp);
        }

        /// <summary>
        /// Dev builds: one <c>VisibleGround</c> line whenever the framing's aspect changes (start, rotation, Game View
        /// resize), so a capture run can check the C1 rule (L = lateral half-extent, D = depth half-extent, G = ground
        /// area, fy = the chicken's viewport height) against OrientationFramingTests.
        /// </summary>
        private void LogVisibleGround()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!Application.isPlaying || _log == null || _warmupActive || _screenOverview) return;
            float aspect = _camera.aspect;
            if (Mathf.Abs(aspect - _loggedFramingAspect) < 0.001f) return;
            _loggedFramingAspect = aspect;
            var f = _framing;
            // One interpolated literal: "a" + "b" interpolations concatenate to a string, which Invariant() does not take.
            _log.Info(Source, System.FormattableString.Invariant($"VisibleGround aspect={aspect:F3} {(f.Portrait ? "portrait" : "landscape")} s={f.OrthoSize:F2} L={f.LateralHalfExtent:F2} D={f.DepthHalfExtent:F2} G={f.GroundArea:F0} fy={f.FocusViewportY:F3} near={f.NearClip:F2}"));
#endif
        }

        private void ApplyTransform(Vector3 focus)
        {
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            var dir = rot * Vector3.forward;
            // Portrait: the look-at point sits behind the chicken along the ground-forward, so the chicken is drawn at
            // the clear band's centre (OrientationFraming.FocusViewportY). Zero in landscape and during the warm-up.
            if (!_warmupActive && !_screenOverview && _framing.FocusBackOffset != 0f)
                focus -= Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * _framing.FocusBackOffset;
            float distance = _warmupActive ? _warmupDistance : _screenOverview ? _screenFraming.Distance : _distance;
            transform.SetPositionAndRotation(focus - dir * distance, rot);
        }
    }
}
