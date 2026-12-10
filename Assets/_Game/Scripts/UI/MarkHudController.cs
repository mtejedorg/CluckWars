using CluckWars.Gameplay;
using CluckWars.Injection;
using CluckWars.Localization;
using CluckWars.Logging;
using CluckWars.Settings;
using CluckWars.Visuals;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace CluckWars.UI
{
    /// <summary>
    /// Draws the Death Mark's screen-space HUD (<c>Assets/UI/MarkHud.uxml</c>, sortingOrder 85) from
    /// <see cref="MarkFeedback.Current"/>: the Assassin's hunt marker (over the target, pointer down; or pinned to the
    /// clear-viewport edge, pointer at it, with the distance), and the victim's red X badge on the hunter's rival arrow.
    /// </summary>
    /// <remarks>
    /// Presentation only: every decision is <see cref="MarkPresentationModel"/>'s; this places and tints. It runs after
    /// <see cref="FloorRivalArrows"/> (the badge sits on the arrow painted this frame) and after every
    /// <see cref="RivalIndicator"/> (the marker uses the target's own hidden / visible verdict).
    /// </remarks>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(FloorRivalArrows.ExecutionOrder + 10)]
    public sealed partial class MarkHudController : MonoBehaviour
    {
        private const string Source = "MarkHud";

        /// <summary>Diagnostics (the <c>-cw_markshots</c> harness): what this frame drew.</summary>
        public static bool MarkerShownNow { get; private set; }
        public static bool MarkerOffScreenNow { get; private set; }
        public static bool HunterBadgeShownNow { get; private set; }
        /// <summary>Where the marker is anchored this frame (K5r); meaningful while <see cref="MarkerShownNow"/>.</summary>
        public static MarkAnchor AnchorNow { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MarkerShownNow = MarkerOffScreenNow = HunterBadgeShownNow = false;
            AnchorNow = MarkAnchor.OverHead;
        }

        private ILogService _log;

        private VisualElement _root, _marker, _body, _pointer, _ring, _paw, _pawGlyph, _lock, _shell, _star, _hunterSkull;
        private Label _distance, _arm;
        private bool _bound, _reportedMissing, _missingIndicatorReported;
        private string _shownCount;
        private int _chipCorner = -1, _chipRed = -1;

        // Ring / pointer paint state.
        private float _fill;
        private Color _stateColour = Color.white;

        // Last placement, kept through the end fade when the target is gone.
        private Vector2 _markerPanel;
        private bool _markerPlaced, _markerOffScreen, _chipAbove;
        private MarkAnchor _anchor;
        private Vector2 _markerBearing = Vector2.down;
        private int _shownMetresKey = -1;

        [Inject]
        public void Construct(ILogService log) => _log = log;

        private void Awake()
        {
            SelfInject.Ensure(this, _log != null);
        }

        private void OnEnable() => TryBind();

        private void OnDisable()
        {
            // A disabled HUD must leave nothing on screen; the screen mood is MarkFeedback's.
            HideAll();
        }

        private void TryBind()
        {
            var doc = GetComponent<UIDocument>();
            var root = doc != null ? doc.rootVisualElement : null;
            if (root == null) return;
            _root = root.Q<VisualElement>("MarkHudRoot");
            _marker = root.Q<VisualElement>("HuntMarker");
            _body = root.Q<VisualElement>("MarkBody");
            _pointer = root.Q<VisualElement>("MarkPointer");
            _ring = root.Q<VisualElement>("MarkRing");
            _paw = root.Q<VisualElement>("MarkPaw");
            _lock = root.Q<VisualElement>("MarkLock");
            _shell = root.Q<VisualElement>("MarkShell");
            _star = root.Q<VisualElement>("MarkStar");
            _pawGlyph = _paw?.Q<VisualElement>("MarkSkull");
            _distance = root.Q<Label>("MarkDistance");
            _arm = root.Q<Label>("MarkArm");
            _hunterSkull = root.Q<VisualElement>("HunterSkull");
            if (_root == null || _marker == null || _body == null || _pointer == null || _ring == null || _paw == null || _pawGlyph == null || _lock == null || _shell == null || _star == null ||
                _distance == null || _arm == null || _hunterSkull == null)
            {
                if (!_reportedMissing)
                {
                    _reportedMissing = true;
                    _log?.Error(Source, "MarkHud.uxml is missing an element (MarkHudRoot, HuntMarker, MarkBody, MarkPointer, MarkRing, MarkPaw, " +
                        "MarkLock, MarkShell, MarkStar, MarkDistance, MarkArm or HunterSkull): the Death Mark hunt marker and the victim's hunter badge are not drawn.");
                }
                return;
            }
            // Shape classes on the root (the HUD probe's U6 rule; the sheet has no orientation overrides today).
            LayoutClasses.Bind(root, _root);
            _ring.generateVisualContent += DrawRing;
            _pointer.generateVisualContent += DrawPointer;
            BindLoot(root);   // the Thief's loot-mark elements; a fault there is reported once and leaves the Hunt untouched
            BindWarrior(root);   // the Warrior kits' tags and the victim's cue (BL-227); same contract
            BindLeader(root);    // the leader crowns and the NEW LEADER! banner (2026-12-04); same contract
            _bound = true;
            HideAll();
        }

        private void LateUpdate()
        {
            if (!_bound)
            {
                TryBind();
                if (!_bound) return;
            }

            var o = MarkFeedback.Current;
            var cam = MatchCamera.Instance != null ? MatchCamera.Instance.Camera : null;
            Vector2 panel = PanelSize();
            if (cam == null || panel.x <= 0f || panel.y <= 0f)
            {
                HideAll();
                return;
            }

            UpdateMarker(o, cam, panel);
            UpdateHunterSkull(o, cam, panel);
            UpdateLoot(cam, panel);
            UpdateWarrior(cam, panel);
            UpdateLeader(cam, panel);
            MarkerShownNow = _marker.style.display == DisplayStyle.Flex;
            MarkerOffScreenNow = MarkerShownNow && _markerOffScreen;
            AnchorNow = MarkerShownNow ? _anchor : MarkAnchor.OverHead;
            HunterBadgeShownNow = _hunterSkull.style.display == DisplayStyle.Flex;
        }

        private Vector2 PanelSize()
        {
            var r = _root.layout;
            return float.IsNaN(r.width) || float.IsNaN(r.height) ? Vector2.zero : new Vector2(r.width, r.height);
        }

        // ---- Hunt marker ---------------------------------------------------------------------------------------------

        private void UpdateMarker(in MarkOutputs o, Camera cam, Vector2 panel)
        {
            if (o.Role != MarkRole.Assassin || o.MarkerAlpha <= 0f)
            {
                UiElements.SetShown(_marker, false);
                _markerPlaced = false;
                return;
            }

            // Placed only while the mark lives: in the end fade it stays where it was (a respawned target is at its base).
            // One anchor per frame (K5r): on the target's floor arrow outside the circle, else the K3 placement (over the head, or
            // pinned to the edge when no arrow is painted).
            var target = MarkFeedback.Target;
            if (target != null && o.AssassinMarkActive)
            {
                _anchor = ResolveAnchor(cam, panel, target, out Vector2 arrowAt, out Vector2 arrowOutward, out Rect you, out bool hasYou);
                if (_anchor == MarkAnchor.OnArrow)
                {
                    _markerOffScreen = false;
                    _markerBearing = Vector2.down;
                    arrowAt = MarkerPlacement.SettleOnArrow(arrowAt, arrowOutward, panel, hasYou, you, out _chipAbove);
                    _markerPanel = arrowAt;
                    _markerPlaced = true;
                }
                else if (MarkerPlacement.Place(cam, panel, target, LocalChicken(), out Vector2 at, out bool off, out Vector2 dir))
                {
                    _markerPanel = at;
                    _markerOffScreen = off;
                    _markerBearing = dir;
                    _markerPlaced = true;
                }
            }
            bool offScreen = _markerOffScreen;
            Vector2 bearing = _markerBearing;
            bool onArrow = _anchor == MarkAnchor.OnArrow;
            if (!_markerPlaced)
            {
                UiElements.SetShown(_marker, false);
                return;
            }

            UiElements.SetShown(_marker, true);
            float boxHalf = _marker.resolvedStyle.width > 0f ? _marker.resolvedStyle.width * 0.5f : 72f;
            _marker.style.translate = new Translate(_markerPanel.x - boxHalf, _markerPanel.y - boxHalf);
            _marker.style.opacity = o.MarkerAlpha;

            // The anchor owns the size and the pointer; every animation multiplies the anchor's base scale. Only the body is scaled:
            // the metres chip is its sibling (HuntMarker itself is never scaled).
            float scale = HuntRules.MarkerScale(_anchor, o.MarkerPop, o.LiveScale,
                HuntRules.KillPulseFactor(o.MarkerMode, PlayerPreferences.ReducedMotionEnabled, Time.unscaledTime));
            UiElements.SetShown(_pointer, HuntRules.PointerShown(_anchor));
            _body.style.scale = new Scale(new Vector3(scale, scale, 1f));

            Color c = HuntRules.MarkerColour(o.MarkerMode, o.TargetCorner);
            if (c != _stateColour || Mathf.Abs(o.MarkerFill01 - _fill) >= 0.004f)
            {
                _stateColour = c;
                _fill = o.MarkerFill01;
                _ring.MarkDirtyRepaint();
                _pointer.MarkDirtyRepaint();
            }
            // The paw is a corner badge for the whole hunt; the disc centre holds the count (3, 2, 1, then seconds and tenths).
            _pawGlyph.style.unityBackgroundImageTintColor = c;
            UiElements.SetShown(_paw, true);
            UiElements.SetShown(_arm, true);
            _arm.style.color = c;
            string count = HuntRules.CountText(o.Armed, o.ArmCountdownSeconds, o.Remaining);
            if (count != _shownCount)
            {
                _shownCount = count;
                _arm.text = count;
            }
            // One corner badge (HuntRules.BadgeFor): egg and wall from the lock on, arming included; the star once armed. The K1
            // end hold keeps the frozen one.
            var badge = HuntRules.BadgeFor(o.MarkerMode, o.Blocker);
            UiElements.SetShown(_lock, badge == MarkerBadge.Lock);
            UiElements.SetShown(_shell, badge == MarkerBadge.Shell);
            UiElements.SetShown(_star, badge == MarkerBadge.Star);

            // Pointer: down over the target, toward it at the edge. UITK rotates clockwise; the art points down (+y).
            // The bearing is the pointer's in every placement (down above, up below, sideways beside, at the target off screen).
            float angle = Mathf.Atan2(-bearing.x, -bearing.y) * Mathf.Rad2Deg;
            _pointer.style.rotate = new Rotate(new Angle(angle, AngleUnit.Degree));

            // The metres chip, whenever a mark is shown: above the disc on screen, the inward vertical side off screen. Red while the
            // target is beyond the kill range, else the seat colour. The text is written only when its key changes.
            UiElements.SetShown(_distance, true);
            bool chipAbove = onArrow ? _chipAbove : !offScreen || MarkerPlacement.DistanceGoesAbove(_markerPanel.y, panel.y, bearing);
            _distance.EnableInClassList("cw-mark-distance--above", chipAbove);
            PlaceChip(onArrow, chipAbove, scale);
            int red = HuntRules.ChipRed(o.MarkerDistance, o.KillRange) ? 1 : 0;
            if (red != _chipRed || o.TargetCorner != _chipCorner)
            {
                _chipRed = red;
                _chipCorner = o.TargetCorner;
                // Red: a red pill with cream text (the hex far chip's treatment, class backed by MarkHuntBlockedColor); else the ink pill.
                _distance.EnableInClassList("cw-mark-distance--far", red == 1);
                _distance.style.color = HuntRules.ChipTextColour(red == 1, PlayerPalette.ForCorner(o.TargetCorner));
            }
            int key = HuntRules.MetresKey(o.MarkerDistance);
            if (key != _shownMetresKey)
            {
                _shownMetresKey = key;
                _distance.text = HuntRules.ChipText(key);
            }
        }

        /// <summary>
        /// The marker's one anchor this frame (<see cref="HuntRules.AnchorFor"/>), and for <see cref="MarkAnchor.OnArrow"/> its badge
        /// centre just beyond the tip of the target's painted floor arrow (read after <see cref="FloorRivalArrows"/>, the same
        /// projection the victim's hunter badge uses) with the arrow's on-screen direction. The circle test is the target's own
        /// indicator's, so the arrow and the marker cannot disagree.
        /// </summary>
        private static MarkAnchor ResolveAnchor(Camera cam, Vector2 panel, ChickenController target, out Vector2 centre,
                                                out Vector2 outward, out Rect you, out bool hasYou)
        {
            centre = default;
            outward = Vector2.up;
            you = default;
            hasYou = false;
            var local = LocalChicken();
            var indicator = target.Indicator();
            if (local == null || local == target || indicator == null) return MarkAnchor.EdgeFallback;

            bool arrow = FloorRivalArrows.TryGetArrow(indicator.GetInstanceID(), out Vector3 tail, out Vector3 dir, out float length);
            float distance = FloorArrowRules.PlanarDistance(local.transform.position, target.transform.position);
            var anchor = HuntRules.AnchorFor(distance, FloorRivalArrows.RingRadiusFor(cam), indicator.MarkInsideCircle, arrow);
            if (anchor != MarkAnchor.OnArrow) return anchor;

            Vector3 t = cam.WorldToViewportPoint(tail + dir * length);
            Vector3 b = cam.WorldToViewportPoint(tail);
            if (t.z <= 0f || b.z <= 0f) return MarkAnchor.EdgeFallback;   // behind the camera: the edge fallback keeps a sign
            var tipPanel = new Vector2(t.x * panel.x, (1f - t.y) * panel.y);
            var tailPanel = new Vector2(b.x * panel.x, (1f - b.y) * panel.y);
            outward = tipPanel - tailPanel;

            var plate = local.Nameplate();
            hasYou = plate != null && plate.TryGetPlateViewport(cam, out Rect yvp) && Assign(out you, MarkerPlacement.ToPanel(yvp, panel));
            centre = MarkerPlacement.OnArrowCentre(tailPanel, tipPanel, panel, hasYou, you);
            return MarkAnchor.OnArrow;
        }

        private static bool Assign(out Rect r, Rect v) { r = v; return true; }

        /// <summary>The metres chip (a sibling of the scaled body, in the never-scaled marker box): on the arrow badge full size and
        /// <see cref="FeedbackTuning.MarkOnArrowChipOffsetPx"/> from its centre on the chosen vertical side; elsewhere it follows the
        /// body's scale as before. Its vertical place is the inline top (<see cref="MarkerPlacement.ChipTopPx"/>).</summary>
        private void PlaceChip(bool onArrow, bool above, float bodyScale)
        {
            float chipScale = MarkerPlacement.ChipScale(onArrow, bodyScale);
            _distance.style.scale = new Scale(new Vector3(chipScale, chipScale, 1f));
            // The vertical place is layout (top), not a translate: the UI probe treats an element's own translate as juice and
            // measures the box without it. The stylesheet's translate keeps the horizontal centring.
            _distance.style.top = MarkerPlacement.ChipTopPx(onArrow, above, bodyScale);
        }

        private static ChickenController LocalChicken() => MatchCamera.Instance != null ? MatchCamera.Instance.LocalChicken : null;

        private void DrawRing(MeshGenerationContext mgc)
        {
            Rect r = _ring.contentRect;
            if (r.width <= 0f) return;
            Vector2 c = r.center;
            float radius = FeedbackTuning.MarkRingRadiusPx;
            var p = mgc.painter2D;

            var ink = FeedbackTuning.MarkInk;
            ink.a = FeedbackTuning.MarkRingTrackAlpha;
            p.strokeColor = ink;
            p.lineWidth = FeedbackTuning.MarkRingTrackWidthPx;
            p.BeginPath();
            p.Arc(c, radius, 0f, 360f);
            p.Stroke();

            if (_fill <= 0f) return;
            p.strokeColor = _stateColour;
            p.lineWidth = FeedbackTuning.MarkRingArcWidthPx;
            p.lineCap = LineCap.Butt;
            p.BeginPath();
            // From 12 o'clock (-90 degrees, y down), clockwise for the remaining fraction: it drains toward 12.
            p.Arc(c, radius, -90f, -90f + 360f * Mathf.Clamp01(_fill));
            p.Stroke();
        }

        private void DrawPointer(MeshGenerationContext mgc)
        {
            Rect r = _pointer.contentRect;
            if (r.width <= 0f) return;
            Vector2 c = r.center;
            float half = FeedbackTuning.MarkPointerBasePx * 0.5f;
            float baseY = c.y + FeedbackTuning.MarkRingRadiusPx - FeedbackTuning.MarkRingTrackWidthPx;   // tucked under the disc
            float tipY = c.y + FeedbackTuning.MarkRingRadiusPx + FeedbackTuning.MarkPointerTipBeyondRingPx;
            var p = mgc.painter2D;
            p.lineJoin = LineJoin.Miter;
            p.BeginPath();
            p.MoveTo(new Vector2(c.x - half, baseY));
            p.LineTo(new Vector2(c.x + half, baseY));
            p.LineTo(new Vector2(c.x, tipY));
            p.ClosePath();
            p.fillColor = _stateColour;
            p.Fill();
            p.strokeColor = FeedbackTuning.MarkInk;
            p.lineWidth = FeedbackTuning.MarkPointerInkPx;
            p.Stroke();
        }

        // ---- Victim: the hunter's arrow badge ------------------------------------------------------------------------

        private void UpdateHunterSkull(in MarkOutputs o, Camera cam, Vector2 panel)
        {
            var hunter = MarkFeedback.Hunter;
            if (o.Role != MarkRole.Victim || o.HunterBadgeAlpha <= 0f || hunter == null)
            {
                UiElements.SetShown(_hunterSkull, false);
                return;
            }
            var indicator = hunter.Indicator();
            if (indicator == null && !_missingIndicatorReported)
            {
                _missingIndicatorReported = true;
                _log?.Error(Source, $"{hunter.name} has no RivalIndicator: the victim's hunter badge cannot be placed (prefab wiring).");
            }
            if (indicator == null || !HunterBadgeViewport(cam, indicator, out Vector2 vp, out Vector2 outward))
            {
                UiElements.SetShown(_hunterSkull, false);
                return;
            }
            UiElements.SetShown(_hunterSkull, true);
            var colour = PlayerPalette.ForCorner(o.HunterCorner);
            _hunterSkull.style.borderLeftColor = _hunterSkull.style.borderRightColor =
                _hunterSkull.style.borderTopColor = _hunterSkull.style.borderBottomColor = colour;
            _hunterSkull.style.opacity = o.HunterBadgeAlpha;
            float half = _hunterSkull.resolvedStyle.width > 0f ? _hunterSkull.resolvedStyle.width * 0.5f : 22f;
            var at = new Vector2(vp.x * panel.x, (1f - vp.y) * panel.y);
            // Off the "You" plate: slid along the arrow, toward its tip (outward), until clear.
            var you = LocalChicken() != null ? LocalChicken().Nameplate() : null;
            if (you != null && you.TryGetPlateViewport(cam, out Rect yvp))
                at = MarkerPlacement.SlideOff(at, half, MarkerPlacement.ToPanel(yvp, panel), new Vector2(outward.x, -outward.y));
            _hunterSkull.style.translate = new Translate(at.x - half, at.y - half);
        }

        /// <summary>The badge's viewport point: the floor arrow's midpoint (tail + half its length along the bearing, at the
        /// floor), else 0.9 chevron sizes inward from the edge chevron's centre. False when the hunter has no arrow this frame.</summary>
        private static bool HunterBadgeViewport(Camera cam, RivalIndicator indicator, out Vector2 vp, out Vector2 outward)
        {
            vp = default;
            outward = Vector2.up;
            if (FloorRivalArrows.TryGetArrow(indicator.GetInstanceID(), out Vector3 tail, out Vector3 dir, out float length))
            {
                Vector3 mid = tail + dir * (length * 0.5f);
                Vector3 v = cam.WorldToViewportPoint(mid);
                Vector3 tip = cam.WorldToViewportPoint(mid + dir * length);
                vp = new Vector2(v.x, v.y);
                var d = new Vector2(tip.x - v.x, tip.y - v.y);
                outward = d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.up;
                return true;
            }
            if (indicator.TryGetChevronViewport(out Vector2 at, out Vector2 bearing))
            {
                outward = bearing;
                float inset = FeedbackTuning.MarkHunterBadgeChevronInset * FeedbackTuning.RivalChevronSizeFraction;
                vp = at - new Vector2(bearing.x * inset / Mathf.Max(0.1f, cam.aspect), bearing.y * inset);
                return true;
            }
            return false;
        }

        // ---- Helpers -------------------------------------------------------------------------------------------------

        private void HideAll()
        {
            MarkerShownNow = MarkerOffScreenNow = HunterBadgeShownNow = false;
            AnchorNow = MarkAnchor.OverHead;
            UiElements.SetShown(_marker, false);
            UiElements.SetShown(_hunterSkull, false);
            HideLoot();
            HideWarrior();
            HideLeader();
            _markerPlaced = false;
        }

    }
}
