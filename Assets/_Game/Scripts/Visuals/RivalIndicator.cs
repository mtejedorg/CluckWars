using CluckWars.Injection;
using System.Collections.Generic;
using CluckWars.Gameplay;
using CluckWars.Logging;
using CluckWars.UI;
using UnityEngine;
using Zenject;

namespace CluckWars.Visuals
{
    /// <summary>
    /// Makes rivals findable (playtest note 2 of 5, 2026-08-14). Maestro: *"it is quite hard
    /// to find the opponents in the map, at least with bots."*
    ///
    /// <para>
    /// Two presentations of one idea, switched on whether the rival is in the clear viewport:
    /// a <b>ground ring</b> under an on-screen rival, and a <b>chevron</b> pinned to the view
    /// edge pointing at an off-screen one. An on-screen rival is its own indicator and does not
    /// also need an arrow. "On screen" means any part of the body in frame (hysteresis on the
    /// way out), and the chevron is kept out of the HUD control and information zones
    /// (<see cref="HudControlZones"/>) by sliding along the edge band.
    /// </para>
    /// <para>
    /// <b>Under the HUD (WP7, decisions C6 / F6, both orientations).</b> A rival whose body plus
    /// nameplate is at least half inside an information zone (the top band, the status strip)
    /// is hidden by the HUD, not by the frame: its nameplate is hidden (<see cref="HidesNameplate"/>,
    /// read by <see cref="ChickenNameplate"/>) and it gets a chevron pinned at the zone's edge,
    /// pointing at it. Its ground ring stays, since part of the bird may still show.
    /// </para>
    /// <para>
    /// <b>Both are tinted with the rival's PLAYER colour</b> (<see cref="PlayerPalette.ForCorner"/>
    /// of <see cref="ChickenController.HomeCornerIndex"/>) — the same source as the nameplate
    /// dot and the identity ring (Phase 8 decision E1 a). Class identity stays in the chicken
    /// itself: class colours were ~9 degrees apart for Warrior / Speedy, two rivals of one class
    /// got identical arrows, and P1 aqua never reached them.
    /// </para>
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Purely local presentation.</b> No <c>[Networked]</c> state, no RPCs, nothing added
    /// to the input struct. Everything it reads — <c>Class</c>, <c>VisualOpacity</c>,
    /// position, death — is already replicated for other reasons, so every peer derives its
    /// own indicators independently. Per CONVENTIONS, visuals are never networked.
    /// </para>
    /// <para>
    /// <b>One component per chicken</b>, on <c>Chicken.prefab</c>, matching
    /// <see cref="ChickenStateOverlays"/> and <see cref="HitFeedback"/>. Each instance asks
    /// only "am I a rival of the viewer on this peer, and where am I", so there is no
    /// central registry scan and no <c>Physics.Overlap*</c> — which
    /// <c>AbilityAimTests.NoAbilityScript_CallsPhysicsOverlapDirectly</c> exists to prevent.
    /// </para>
    /// <para>
    /// <b>Provisional by request</b> — Maestro: *"will remove later if it doesn't work."*
    /// <see cref="FeedbackTuning.RivalIndicatorsEnabled"/> is the single kill switch and
    /// <see cref="Awake"/> honours it before building any geometry.
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class RivalIndicator : MonoBehaviour
    {
        /// <summary>Script order (the default, made explicit): <see cref="ChickenNameplate"/> runs after it, so it reads this
        /// frame's <see cref="HidesNameplate"/>, never last frame's.</summary>
        public const int ExecutionOrder = 0;

        private const string Source = "RivalIndicator";

        /// <summary>
        /// A rival faded below this gets no indicator of any kind. <b>Any</b> fade counts as
        /// "this chicken is trying not to be seen", so this sits just under 1, not near 0.
        /// </summary>
        /// <remarks>
        /// <b>This is what stops the feature from cancelling the Invisibility ability</b>, and
        /// the exact value is load-bearing. The first version of this used 0.05 — reasoning
        /// that alpha is multiplied by opacity anyway, so the threshold only had to kill a
        /// one-pixel ghost at the bottom of the ramp. That was wrong:
        /// <see cref="InvisibilityAbilitySO.Opacity"/> is authored at <b>0.2</b>
        /// (<c>Invisibility.asset</c>), comfortably ABOVE 0.05, so a cloaked rival still drew
        /// a full-shaped chevron at alpha 0.85 x 0.2 ≈ 0.17 — sorted above all arena geometry
        /// and sized to catch peripherally. The gate was airtight against a literal zero and
        /// against nothing else that actually ships.
        ///
        /// Off-screen is the damaging case: with no model in frame to compare against, the
        /// chevron becomes the ONLY signal of a cloaked rival's direction — precisely what the
        /// ability exists to deny. The ring is suppressed on the same threshold rather than a
        /// looser one, because "invisible" should mean unmarked, and one rule is easier to
        /// keep correct than two.
        ///
        /// Safe at 0.9 because the only writers of <see cref="ChickenController.VisualOpacity"/>
        /// are Invisibility (0.2) and the resets to 1 — verified by grep, not assumed. If a
        /// future effect introduces a partial fade that should still be trackable, this needs
        /// to become a dedicated "hidden from rival indicators" flag on the ability rather than
        /// a magnitude test on opacity.
        /// </remarks>
        private const float MinVisibleOpacity = 0.9f;

        /// <summary>Test seam for <see cref="MinVisibleOpacity"/> — see
        /// <c>ScreenEdgeProjectionTests.RivalIndicatorOpacityGate_SuppressesAnInvisibleRival</c>,
        /// which asserts it against <c>InvisibilityAbilitySO.Opacity</c> rather than a literal.</summary>
        public static float MinVisibleOpacityForTests => MinVisibleOpacity;

        /// <summary>Below this a rival counts as invisible (the Death Mark victim's red mood reads it too).</summary>
        public static float VisibleOpacityThreshold => MinVisibleOpacity;

        /// <summary>Ring sits under the §5.1 control-state overlays (orders 2–5), which are
        /// transient and must win; the rival ring is permanent furniture.</summary>
        public const int RingSortingOrder = 1;

        /// <summary>The chevron is screen furniture and must beat every piece of arena
        /// geometry and every world overlay it is drawn over.</summary>
        private const int ChevronSortingOrder = 250;

        private static Sprite _chevronSprite;
        private static Sprite _chevronOutlineSprite;

        /// <summary>The chevron's dark ink outline (Phase 8 decision E1, in the spirit of D9's "dark ink edge on light
        /// ground"): the brand ink of the rival nameplate pill, so the arrow and the pill read as one family. No seat colour
        /// clears 3:1 against the sunlit grass on luminance alone (measured 1.2-2.0), while the ink edge at
        /// <see cref="FeedbackTuning.RivalChevronOutlineAlpha"/> does, and every seat still parts from the ink (the darkest,
        /// P4 teal, ~3.6:1), so no seat needs a cream edge instead.</summary>
        public static Color ChevronOutlineColor => PlayerPalette.RivalPillFill;

        /// <summary>Sorting order of the outline: directly behind the chevron fill, above all arena geometry.</summary>
        public const int ChevronOutlineSortingOrder = ChevronSortingOrder - 1;

        [Tooltip("Phase 8 D8: Art/Materials/RingGhost.mat. Draws the part of the rival ring hidden under a food-pile mound as a faint ghost (GroundRingStyle.ApplyGhost).")]
        [SerializeField] private Material _ringGhostMaterial;

        private ChickenController _controller;
        private CharacterController _body;      // body extent for the on-screen test (capsule bounds)
        private float _bodyHalfWidth;           // class model's lateral half-width (SetBodyFootprint), widens the capsule
        private bool _wasOnScreen;              // last frame's on-screen verdict: the hysteresis memory
        private bool _wasUnderHud;              // last frame's "mostly under an info zone" verdict (its own hysteresis)
        private ChickenNameplate _nameplate;    // its plate is part of the "under the HUD" rect; optional
        private ILogService _log;

        /// <summary>True while this rival is mostly under a HUD information zone: <see cref="ChickenNameplate"/> hides its
        /// label then, and this indicator draws the chevron at the zone's edge instead (WP7).</summary>
        public bool HidesNameplate => _wasUnderHud;

        /// <summary>This frame's "hidden from the clear viewport" verdict (off the frame or mostly under a HUD information zone):
        /// exactly when this rival would get an arrow. False while no indicator is shown at all (cloaked, dead, the viewer).</summary>
        public bool HiddenFromClearViewport { get; private set; }

        /// <summary>Where this rival's edge chevron was last placed (viewport point and bearing), while it shows.</summary>
        public bool TryGetChevronViewport(out Vector2 at, out Vector2 bearing)
        {
            at = _chevronAt;
            bearing = _chevronBearing;
            return _chevron != null && _chevron.gameObject.activeSelf;
        }

        private Vector2 _chevronAt, _chevronBearing;

        private SpriteRenderer _ring;
        private SpriteRenderer _ringEdge;      // D9 two-tone edge: ink band + cream rim (GroundRingStyle)
        private SpriteRenderer _ringGhost;     // D8: the arc hidden by a food-pile mound, drawn faint (RingGhost.mat)
        private float _ringRadius = FeedbackTuning.RivalRingRadius;
        private SpriteRenderer _chevron;
        private SpriteRenderer _chevronOutline; // ink edge child, drawn behind the fill (E1)

        [Inject]
        public void Construct(ILogService log) => _log = log;

        /// <summary>The tint of a rival seated at <paramref name="corner"/>: the player colour, or
        /// <see cref="PlayerPalette.Neutral"/> while the corner is not stamped yet — exactly what the
        /// nameplate dot and the identity ring do (<see cref="ChickenWorldBars"/>). A legitimate
        /// transient state, so it is deliberately not logged and has no class-colour fallback.</summary>
        public static Color TintFor(int corner) => PlayerPalette.ForCorner(corner);

        private void Awake()
        {
            // Kill switch first, before any allocation: "off" must mean no geometry, no
            // per-frame cost and nothing left in the hierarchy — not a hidden object.
            if (!FeedbackTuning.RivalIndicatorsEnabled)
            {
                enabled = false;
                return;
            }

            // Self-injection per CONVENTIONS.
            SelfInject.Ensure(this, _log != null);

            _controller = GetComponent<ChickenController>();
            _body = GetComponent<CharacterController>();
            _nameplate = GetComponent<ChickenNameplate>();   // absent: the body alone decides "under the HUD"
            if (_controller == null)
            {
                _log?.Error(Source,
                    "No ChickenController on this GameObject — cannot tell rivals from the " +
                    "local player, so the indicator would mark everyone. Disabling.");
                enabled = false;
                return;
            }

            // The painted floor ring (decision 2a): created by the first indicator of the first match, before any LateUpdate offers.
            FloorRivalArrows.EnsureForMatch();
            MarkFeedback.EnsureForMatch();
            LootFeedback.EnsureForMatch();
            WarriorFeedback.EnsureForMatch();
            LeaderFeedback.EnsureForMatch();
            BuildGeometry();
        }

        /// <summary>
        /// The chevron lives unparented at the scene root and is only ever updated from
        /// <see cref="LateUpdate"/>, so disabling this component without destroying it would
        /// freeze both indicators on screen forever. Nothing in the game does that today, but
        /// <c>enabled = false</c> is an ordinary Unity operation (a settings toggle, a test
        /// harness) and the ghost would be baffling.
        /// </summary>
        private void OnDisable()
        {
            _wasUnderHud = false;   // a disabled indicator must never keep a nameplate hidden
            _spreadCam = null;
            SpreadQueue.Remove(this);
            Hide();
        }

        // ── Edge-arrow spread (CW-022) ─────────────────────────────────────────
        // Each indicator places its own chevron in LateUpdate (clamp + HUD-zone slide), in arbitrary order. Two rivals the
        // same zone pushes to the same edge spot would then overlap, so every chevron queues its placement here and one
        // shared pass (EdgeArrowSpread, pure) gives each its own slot just before render, when every LateUpdate has run.
        // Purely local presentation: nothing networked.

        private static readonly List<RivalIndicator> SpreadQueue = new List<RivalIndicator>(4);
        private static readonly List<Vector2> SpreadDesired = new List<Vector2>(4);
        private static Vector2[] _spreadResult = new Vector2[4];
        private static bool _spreadHooked;

        private Camera _spreadCam;       // non-null while this indicator is queued this frame
        private Vector2 _spreadClamped;
        private Vector2 _spreadTarget;   // viewport point the chevron aims at (feet, or the covered piece under the HUD)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SpreadQueue.Clear();
            SpreadDesired.Clear();
            Application.onBeforeRender -= FlushSpread;   // with domain reload off the old subscription survives Play restarts
            _spreadHooked = false;
        }

        private void QueueForSpread(Camera cam, Vector2 clamped, Vector2 target)
        {
            bool alreadyQueued = _spreadCam != null;   // no render since the last LateUpdate (batchmode): refresh, do not grow the queue
            _spreadCam = cam;
            _spreadClamped = clamped;
            _spreadTarget = target;
            if (!alreadyQueued) SpreadQueue.Add(this);
            if (_spreadHooked) return;
            Application.onBeforeRender += FlushSpread;
            _spreadHooked = true;
        }

        private static void FlushSpread()
        {
            try
            {
                int count = SpreadQueue.Count;
                if (count == 0) return;

                // Entries can be stale (destroyed, hidden, camera gone) by the time the frame renders: only live ones take part.
                Camera cam = null;
                for (int i = 0; i < count && cam == null; i++)
                {
                    var e = SpreadQueue[i];
                    if (e != null && e._spreadCam != null) cam = e._spreadCam;
                }
                if (cam == null) return;

                SpreadDesired.Clear();
                for (int i = 0; i < count; i++)
                    SpreadDesired.Add(SpreadQueue[i] != null ? SpreadQueue[i]._spreadClamped : Vector2.zero);
                if (_spreadResult.Length < count) _spreadResult = new Vector2[count];

                float size = FeedbackTuning.RivalChevronSizeFraction * FeedbackTuning.RivalChevronSpacing;
                var minSep = new Vector2(size / Mathf.Max(0.1f, cam.aspect), size);
                var clearance = ChevronClearance(cam);
                // The clear band: chevrons pinned under the top HUD band sit on its edge, so they spread along it.
                Rect band = ScreenEdgeProjection.ClearBand(FeedbackTuning.RivalChevronSafeArea, HudControlZones.CurrentInfo(cam), clearance);
                EdgeArrowSpread.Spread(SpreadDesired, band, HudControlZones.CurrentAvoid(cam),
                    clearance, minSep, _spreadResult);

                for (int i = 0; i < count; i++)
                {
                    var ind = SpreadQueue[i];
                    if (ind == null || ind._spreadCam == null || ind._chevron == null || !ind._chevron.gameObject.activeSelf) continue;
                    if (_spreadResult[i] == ind._spreadClamped) continue;   // not moved: already placed correctly in LateUpdate
                    Vector2 bearing = ScreenEdgeProjection.BearingToward(_spreadResult[i], ind._spreadTarget);
                    ind.PlaceChevron(ind._spreadCam, _spreadResult[i], bearing);
                }
            }
            finally
            {
                for (int i = 0; i < SpreadQueue.Count; i++)
                    if (SpreadQueue[i] != null) SpreadQueue[i]._spreadCam = null;
                SpreadQueue.Clear();
            }
        }

        private void OnDestroy()
        {
            // The chevron lives at the scene root (see BuildGeometry), so it does not die
            // with the chicken and has to be taken down by hand.
            if (_chevron != null) Destroy(_chevron.gameObject);
        }

        private void BuildGeometry()
        {
            var ringGo = new GameObject("RivalRing");
            ringGo.transform.SetParent(ChickenGround.Anchor(this), worldPositionStays: false);
            ringGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _ring = ringGo.AddComponent<SpriteRenderer>();
            _ring.sortingOrder = RingSortingOrder;
            ApplyRingGeometry();
            if (_ringGhost == null)
                _log?.Error(Source, "_ringGhostMaterial is not assigned: the rival ring's arc under a food pile is not drawn (Phase 8 D8).");
            ringGo.SetActive(false);

            // NOT parented to the chicken. The chevron is screen furniture: it is positioned
            // from the camera every frame and must not inherit the chicken's position,
            // rotation or the scale its class model carries.
            var chevGo = new GameObject($"RivalChevron ({name})");
            _chevron = chevGo.AddComponent<SpriteRenderer>();
            _chevron.sprite = ChevronSprite();
            _chevron.sortingOrder = ChevronSortingOrder;

            // Ink outline as a child renderer rather than baked into the fill sprite: the fill is tinted by
            // SpriteRenderer.color (the player colour), which would tint a baked edge too. As a child it inherits the
            // chevron's position / rotation / scale, so shape, size and safe-area placement stay exactly the fill's.
            var edgeGo = new GameObject("RivalChevronOutline");
            edgeGo.transform.SetParent(chevGo.transform, worldPositionStays: false);
            _chevronOutline = edgeGo.AddComponent<SpriteRenderer>();
            _chevronOutline.sprite = ChevronOutlineSprite();
            _chevronOutline.sortingOrder = ChevronOutlineSortingOrder;
            _chevronOutline.color = WithAlpha(ChevronOutlineColor, FeedbackTuning.RivalChevronOutlineAlpha);
            chevGo.SetActive(false);
        }

        /// <summary>Sizes the rival ring to sit just outside the (body-sized) identity ring (Phase 8 chunk C R3).
        /// <paramref name="bodyHalfWidth"/> is the class model's lateral half-width, root-local metres.</summary>
        public void SetBodyFootprint(float bodyHalfWidth)
        {
            _bodyHalfWidth = bodyHalfWidth;
            _ringRadius = GroundRingStyle.RivalRadius(bodyHalfWidth);
            if (_ring != null) ApplyRingGeometry();
        }

        private void ApplyRingGeometry()
        {
            GroundRingStyle.Apply(_ring, ref _ringEdge, _ringRadius, FeedbackTuning.RivalRingWidth,
                GroundRingStyle.RivalEdge, GroundRingStyle.RivalRim, GroundRingStyle.RivalEdgeAlpha);
            GroundRingStyle.ApplyGhost(_ring, ref _ringGhost, _ringGhostMaterial);
        }

        private void LateUpdate()
        {
            if (_controller == null) return;

            var cam = MatchCamera.Instance != null ? MatchCamera.Instance.Camera : null;
            if (cam == null) cam = Camera.main;

            HiddenFromClearViewport = false;
            UpdateMarkCircle(cam);
            if (!ShouldShow(cam, out float opacity, out bool forcedHunter))
            {
                _wasOnScreen = false;
                _wasUnderHud = false;
                Hide();
                return;
            }

            // The local Assassin's mark (K5r): outside the floor circle its floor arrow carries the hunt marker, forced on even
            // while the bird is in view and emphasised; inside the circle it has no arrow (the marker is over its head).
            bool marked = MarkFeedback.IsMarkedByLocal(_controller);
            var tint = TintFor(_controller.HomeCornerIndex);

            // On screen = ANY part of the body in frame (with hysteresis on the way out), not just the feet: a bird whose feet
            // are below the bottom edge but whose body is in view is its own indicator and must not also get an arrow on top.
            _wasOnScreen = IsOnScreen(cam, out Rect bodyVp);

            // Mostly under a HUD information zone counts as hidden too (WP7): nameplate off, chevron at the zone's edge.
            var info = HudControlZones.CurrentInfo(cam);
            Vector2 covered = default;
            _wasUnderHud = _wasOnScreen && IsUnderHud(cam, bodyVp, info, out covered);

            var clearance = ChevronClearance(cam);
            Vector2 clamped = default, bearing = default, target;
            bool chevron;
            if (_wasUnderHud)
            {
                // Inside the zone, so the clear-viewport clamp pins it to the zone's edge: a full-width band's inner edge
                // (ClearBand) or an island zone's nearest edge (the status strip).
                target = covered;
                chevron = ScreenEdgeProjection.ClampToClearViewport(covered, true, FeedbackTuning.RivalChevronSafeArea,
                    info, HudControlZones.CurrentAvoid(cam), clearance, out clamped, out bearing);
                // Never a rival with a ring but neither nameplate nor arrow: no arrow, so the nameplate stays.
                if (!chevron) _wasUnderHud = false;
            }
            else
            {
                chevron = !_wasOnScreen && ScreenEdgeProjection.TryProject(cam, transform.position,
                    FeedbackTuning.RivalChevronSafeArea, info, HudControlZones.CurrentAvoid(cam), clearance,
                    out clamped, out bearing);
                target = chevron ? ScreenEdgeProjection.TargetViewport(cam, transform.position) : default;
            }
            HiddenFromClearViewport = chevron;

            if (forcedHunter && !chevron)
            {
                // The Death Mark victim's invisible hunter, on screen but beyond the inner circle: direction only. Its floor arrow
                // (never a ring under a bird the viewer must not see); nothing at all if the floor ring declines.
                FloorRivalArrows.TryRepresent(GetInstanceID(), transform.position, tint, opacity);
                HideChevron(false, tint, opacity);
            }
            else if (marked && ApplyMarkedArrow(chevron, tint, opacity))
            {
                // Handled: the emphasised floor arrow, or none inside the circle.
            }
            // A rival that would get a chevron is offered to the floor ring round the local chicken first; if it is represented
            // there, its chevron is suppressed (decision 2a). Edge-arrow dev builds: returns false at once.
            else if (chevron && FloorRivalArrows.TryRepresent(GetInstanceID(), transform.position, tint, opacity))
            {
                HideChevron(_wasUnderHud && !forcedHunter, tint, opacity);
            }
            else if (chevron)
            {
                ShowChevron(cam, clamped, bearing, tint, opacity, keepRing: _wasUnderHud && !forcedHunter);
                QueueForSpread(cam, clamped, target);
            }
            else
            {
                ShowRing(tint, opacity);
            }
        }

        private bool _markInside;

        /// <summary>K5r: whether this rival, as the local hunter's mark, counts as inside the floor circle round the hunter's own
        /// bird (<see cref="HuntRules.InsideCircle"/>, with its hysteresis). The one value the marker's anchor and the arrow decision
        /// both read, so the two can never disagree. False for any rival that is not the marked one.</summary>
        public bool MarkInsideCircle => _markInside;

        /// <summary>The rival ring's outer radius in WORLD metres (the authored root-local radius times the class scale the ground
        /// anchor inherits). Read-only: the hunter's ground brackets (<see cref="HuntBrackets"/>) stand outside it.</summary>
        public float RingWorldRadius => _ringRadius * transform.lossyScale.x;

        private void UpdateMarkCircle(Camera cam)
        {
            var local = MatchCamera.Instance != null ? MatchCamera.Instance.LocalChicken : null;
            if (_controller == null || local == null || !MarkFeedback.IsMarkedByLocal(_controller))
            {
                _markInside = false;
                return;
            }
            float distance = FloorArrowRules.PlanarDistance(local.transform.position, transform.position);
            _markInside = HuntRules.InsideCircle(distance, FloorRivalArrows.RingRadiusFor(cam), _markInside);
        }

        /// <summary>The marked target's arrow (<see cref="MarkedTargetArrowRules"/>): offers the emphasised floor arrow when it is
        /// outside the circle. True when handled here; false lets the ordinary chevron / ring rule run (floor ring declined).</summary>
        private bool ApplyMarkedArrow(bool hiddenFromClearViewport, Color tint, float opacity)
        {
            bool outside = !_markInside;
            bool accepted = MarkedTargetArrowRules.OffersFloorArrow(true, outside) &&
                            FloorRivalArrows.TryRepresentEmphasised(GetInstanceID(), transform.position, MarkFeedback.MarkArrowTint(), opacity);
            // A concealed bird (Hide) never gets a ring or a chevron here: only its floor arrow, or nothing.
            bool concealed = _controller.VisualOpacity < MinVisibleOpacity;
            switch (MarkedTargetArrowRules.Decide(true, outside, hiddenFromClearViewport, accepted))
            {
                case MarkedArrowDecision.FloorArrow:
                    // Off the frame: just the arrow (the ring only under a HUD zone). In view: the ground ring stays too.
                    if (hiddenFromClearViewport || concealed) HideChevron(!concealed && _wasUnderHud, tint, opacity);
                    else ShowRing(tint, opacity);
                    return true;
                case MarkedArrowDecision.NoArrow:
                    HideChevron(!concealed && _wasUnderHud, tint, opacity);
                    return true;
                default:
                    if (!concealed) return false;
                    HideChevron(false, tint, opacity);
                    return true;
            }
        }

        /// <summary>Whether this rival's body plus nameplate is mostly inside a HUD information zone
        /// (<see cref="ScreenEdgeProjection.InfoZoneCoverage"/>, with the hide / show hysteresis), and the centre of the covered
        /// piece the chevron points at.</summary>
        private bool IsUnderHud(Camera cam, Rect bodyVp, IReadOnlyList<Rect> info, out Vector2 covered)
        {
            Rect mark = bodyVp;
            if (_nameplate != null && _nameplate.TryGetPlateViewport(cam, out Rect plate))
                mark = Rect.MinMaxRect(Mathf.Min(mark.xMin, plate.xMin), Mathf.Min(mark.yMin, plate.yMin),
                                       Mathf.Max(mark.xMax, plate.xMax), Mathf.Max(mark.yMax, plate.yMax));
            float coverage = ScreenEdgeProjection.InfoZoneCoverage(mark, info, out covered);
            return ScreenEdgeProjection.IsUnderInfoZone(coverage, _wasUnderHud);
        }

        /// <summary>Whether any part of this chicken's body is inside the viewport (see
        /// <see cref="ScreenEdgeProjection.IsPartlyOnScreen"/>), and the body's viewport rect. The body is the
        /// CharacterController capsule, widened to the model's lateral half-width; a chicken without one falls back to its
        /// feet point.</summary>
        private bool IsOnScreen(Camera cam, out Rect bodyVp)
        {
            Bounds b;
            if (_body != null && _body.enabled)
            {
                b = _body.bounds;
                float r = Mathf.Max(b.extents.x, b.extents.z, _bodyHalfWidth);
                b.extents = new Vector3(r, b.extents.y, r);
            }
            else
            {
                b = new Bounds(transform.position, new Vector3(_bodyHalfWidth * 2f, 0f, _bodyHalfWidth * 2f));
            }

            return ScreenEdgeProjection.TryProjectBounds(cam, b, out bodyVp)
                   && ScreenEdgeProjection.IsPartlyOnScreen(bodyVp, _wasOnScreen, FeedbackTuning.RivalOnScreenHysteresis);
        }

        /// <summary>Half the chevron's footprint in viewport units (x scaled by 1/aspect because the chevron is sized in
        /// fractions of the viewport HEIGHT): how far from a HUD control rect the arrow's centre must stay.</summary>
        private static Vector2 ChevronClearance(Camera cam)
        {
            float r = FeedbackTuning.RivalChevronSizeFraction * FeedbackTuning.RivalChevronClearanceRadius;
            return new Vector2(r / Mathf.Max(0.1f, cam.aspect), r);
        }

        /// <summary>
        /// Whether this chicken is a rival the viewer should be helped to find.
        /// </summary>
        /// <remarks>
        /// <b>Rival means <c>!HasInputAuthority</c>, and that is deliberate on decoys too.</b>
        /// A Doppelganger decoy shares input authority with its caster (see the remarks on
        /// <see cref="HitFeedback"/>), so the caster's own decoy is correctly excluded, while
        /// an *enemy* decoy gets a full indicator. That is the point of a decoy: it is a
        /// valid ability target by Maestro's 2026-08-02 call, so an indicator that quietly
        /// skipped decoys would hand every player a free tell for spotting the fake.
        /// </remarks>
        private bool ShouldShow(Camera cam, out float opacity, out bool forcedHunter)
        {
            opacity = 0f;
            forcedHunter = false;
            if (cam == null) return false;

            var obj = _controller.Object;
            if (obj == null || !obj.IsValid) return false;
            if (_controller.HasInputAuthority) return false;

            var combat = _controller.Combat;
            if (combat != null && combat.IsDead) return false;

            // The Death Mark victim's hunter, invisible beyond the inner circle, still shows its arrow (direction only):
            // the model decides (MarkPresentationModel.ForceShowHunter). Everyone else: Invisibility hides the indicator.
            forcedHunter = MarkFeedback.ForcesArrowFor(_controller);
            // The local hunter's marked target keeps its arrow while hidden (Hide): the marker already tracks it, so the arrow tells
            // nothing new, and a marker with no arrow would fall back to a full-size edge pin. Direction only, never a ring
            // (ApplyMarkedArrow).
            opacity = forcedHunter || MarkFeedback.IsMarkedByLocal(_controller) ? 1f : Mathf.Clamp01(_controller.VisualOpacity);
            return opacity >= MinVisibleOpacity;
        }

        private void ShowRing(Color tint, float opacity)
        {
            if (_chevron != null && _chevron.gameObject.activeSelf) _chevron.gameObject.SetActive(false);
            LightRing(tint, opacity);
        }

        private void LightRing(Color tint, float opacity)
        {
            if (_ring == null) return;

            _ring.color = WithAlpha(tint, FeedbackTuning.RivalRingAlpha * opacity);
            GroundRingStyle.SetEdgeAlpha(_ringEdge, GroundRingStyle.RivalEdgeAlpha * opacity);
            GroundRingStyle.SyncGhost(_ring, _ringGhost, FeedbackTuning.RivalRingAlpha);
            if (!_ring.gameObject.activeSelf) _ring.gameObject.SetActive(true);
        }

        /// <param name="keepRing">True for a rival under the HUD (WP7): it is partly visible, so its ground ring stays.</param>
        private void ShowChevron(Camera cam, Vector2 clamped, Vector2 bearing, Color tint, float opacity, bool keepRing = false)
        {
            if (keepRing) LightRing(tint, opacity);
            else if (_ring != null && _ring.gameObject.activeSelf) _ring.gameObject.SetActive(false);
            if (_chevron == null) return;

            PlaceChevron(cam, clamped, bearing);

            _chevron.color = WithAlpha(tint, FeedbackTuning.RivalChevronAlpha * opacity);
            if (_chevronOutline != null)
                _chevronOutline.color = WithAlpha(ChevronOutlineColor, FeedbackTuning.RivalChevronOutlineAlpha * opacity);
            if (!_chevron.gameObject.activeSelf) _chevron.gameObject.SetActive(true);
        }

        /// <summary>The rival is drawn by <see cref="FloorRivalArrows"/> instead: no chevron; the ring only while it is under the
        /// HUD (partly visible), as <see cref="ShowChevron"/> would have kept it. The nameplate rule (<see cref="HidesNameplate"/>)
        /// is unchanged.</summary>
        private void HideChevron(bool keepRing, Color tint, float opacity)
        {
            if (keepRing) LightRing(tint, opacity);
            else if (_ring != null && _ring.gameObject.activeSelf) _ring.gameObject.SetActive(false);
            if (_chevron != null && _chevron.gameObject.activeSelf) _chevron.gameObject.SetActive(false);
        }

        /// <summary>Positions, orients and sizes the chevron at viewport point <paramref name="at"/> pointing along
        /// <paramref name="bearing"/> (viewport axes). Shared by the LateUpdate placement and the spread pass.</summary>
        private void PlaceChevron(Camera cam, Vector2 at, Vector2 bearing)
        {
            _chevronAt = at;
            _chevronBearing = bearing;
            float depth = cam.nearClipPlane + FeedbackTuning.RivalChevronDepthOffset;
            var t = _chevron.transform;
            t.position = cam.ViewportToWorldPoint(new Vector3(at.x, at.y, depth));

            // Bearing is in viewport axes; rebuild it in the camera's basis so the arrow
            // points the right way whatever the match camera's yaw happens to be.
            Vector3 up = cam.transform.right * bearing.x + cam.transform.up * bearing.y;
            if (up.sqrMagnitude < 1e-8f) up = cam.transform.up;
            t.rotation = Quaternion.LookRotation(cam.transform.forward, up);

            float size = ScreenEdgeProjection.ViewportWorldHeight(cam, FeedbackTuning.RivalChevronDepthOffset)
                         * FeedbackTuning.RivalChevronSizeFraction;
            t.localScale = Vector3.one * Mathf.Max(0.0001f, size);
        }

        /// <summary>Test seams: light the ring / chevron for a rival at <paramref name="corner"/> without a
        /// networked controller (Phase8ChunkE1Tests).</summary>
        public void ShowRingForTests(int corner, float opacity) => ShowRing(TintFor(corner), opacity);

        public void ShowChevronForTests(Camera cam, int corner, float opacity) =>
            ShowChevron(cam, new Vector2(0.5f, 0.9f), Vector2.up, TintFor(corner), opacity);

        private void Hide()
        {
            if (_ring != null && _ring.gameObject.activeSelf) _ring.gameObject.SetActive(false);
            if (_chevron != null && _chevron.gameObject.activeSelf) _chevron.gameObject.SetActive(false);
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, Mathf.Clamp01(a));

        // ── Procedural sprites ─────────────────────────────────────────────────
        // Same approach as ChickenStateOverlays': generated once, shared statically, so the
        // feature adds no art dependency and can be deleted without orphaning assets.

        /// <summary>
        /// Solid triangular chevron pointing along +Y in sprite space, with the stroke
        /// thickness of <see cref="FeedbackTuning.RivalChevronWidthRatio"/>. Drawn as a
        /// filled arrowhead rather than an outline: at the size this appears on a phone an
        /// outline collapses into a smudge, and a solid silhouette is what reads
        /// peripherally, which is the entire job. The thin ink edge round it
        /// (<see cref="ChevronOutlineSprite"/>) is a rim on that solid shape, not a
        /// replacement for it.
        /// </summary>
        private static Sprite ChevronSprite()
        {
            if (_chevronSprite != null) return _chevronSprite;

            var px = new Color[ChevronTexels * ChevronTexels];
            for (int y = 0; y < ChevronTexels; y++)
            for (int x = 0; x < ChevronTexels; x++)
                px[y * ChevronTexels + x] = new Color(1f, 1f, 1f, ChevronFill(x, y) ? 1f : 0f);

            _chevronSprite = MakeSprite(px, ChevronTexels, ChevronTexels);
            return _chevronSprite;
        }

        /// <summary>Fill texture size; the sprite is one world unit across (pixels per unit = this).</summary>
        private const int ChevronTexels = 96;

        /// <summary>Transparent margin the outline sprite adds on every side, so the edge round the tip (2 texels from the
        /// fill sprite's top) is not clipped. Must exceed the outline radius.</summary>
        private const int ChevronOutlinePad = 5;

        /// <summary>Whether fill texel (<paramref name="x"/>, <paramref name="y"/>) is inside the arrowhead. Shared by the fill
        /// and the outline so the outline hugs exactly the shape that is drawn.</summary>
        private static bool ChevronFill(int x, int y)
        {
            if (x < 0 || y < 0 || x >= ChevronTexels || y >= ChevronTexels) return false;
            const int S = ChevronTexels;
            float halfBase = 0.5f * FeedbackTuning.RivalChevronWidthRatio * 2.2f;
            float u = (x + 0.5f) / S - 0.5f;   // -0.5 .. 0.5
            float v = (y + 0.5f) / S - 0.5f;   // -0.5 bottom .. 0.5 tip

            // Triangle: full width at the base, converging to a point at the tip.
            float t = Mathf.InverseLerp(-0.45f, 0.48f, v);
            float halfWidth = Mathf.Lerp(0.42f, 0.0f, t);
            bool inside = v >= -0.45f && v <= 0.48f && Mathf.Abs(u) <= halfWidth;

            // Notch the base into a chevron rather than a plain triangle.
            bool notch = v < -0.45f + halfBase && Mathf.Abs(u) < halfWidth * 0.55f;
            return inside && !notch;
        }

        /// <summary>
        /// The ink edge: every texel within <see cref="FeedbackTuning.RivalChevronOutlineRatio"/> of the fill (soft by half a
        /// texel), plus the fill's own boundary texels so bilinear filtering leaves no see-through seam between fill and edge.
        /// Same pixels-per-unit as the fill and <see cref="ChevronOutlinePad"/> texels larger on every side, centred, so it
        /// sits exactly round the fill at the fill's transform.
        /// </summary>
        private static Sprite ChevronOutlineSprite()
        {
            if (_chevronOutlineSprite != null) return _chevronOutlineSprite;

            int n = ChevronTexels + 2 * ChevronOutlinePad;
            float r = FeedbackTuning.RivalChevronOutlineRatio * ChevronTexels;
            int win = Mathf.CeilToInt(r) + 1;
            var px = new Color[n * n];
            for (int oy = 0; oy < n; oy++)
            for (int ox = 0; ox < n; ox++)
            {
                int fx = ox - ChevronOutlinePad, fy = oy - ChevronOutlinePad;
                float a;
                if (ChevronFill(fx, fy))
                {
                    bool boundary = !ChevronFill(fx + 1, fy) || !ChevronFill(fx - 1, fy) ||
                                    !ChevronFill(fx, fy + 1) || !ChevronFill(fx, fy - 1);
                    a = boundary ? 1f : 0f;
                }
                else
                {
                    float best = float.MaxValue;
                    for (int dy = -win; dy <= win; dy++)
                    for (int dx = -win; dx <= win; dx++)
                        if (ChevronFill(fx + dx, fy + dy)) best = Mathf.Min(best, dx * dx + dy * dy);
                    a = best == float.MaxValue ? 0f : Mathf.Clamp01(r + 0.5f - Mathf.Sqrt(best));
                }
                px[oy * n + ox] = new Color(1f, 1f, 1f, a);
            }

            _chevronOutlineSprite = MakeSprite(px, n, ChevronTexels);
            return _chevronOutlineSprite;
        }

        private static Sprite MakeSprite(Color[] px, int size, int pixelsPerUnit)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
    }
}
