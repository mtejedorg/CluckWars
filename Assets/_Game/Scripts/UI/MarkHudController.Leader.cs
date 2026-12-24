using CluckWars.Gameplay;
using CluckWars.Visuals;
using UnityEngine;
using UnityEngine.UIElements;

namespace CluckWars.UI
{
    /// <summary>
    /// The leader crown half of the mark HUD (Maestro, 2026-12-04, fun diagnosis H3): a gold crown over the head of every crowned bird (the
    /// local player's own included), a smaller crown at the tip of a crowned rival's floor arrow (or just inside its edge chevron), and the
    /// top-centre NEW LEADER! banner. Draws only what <see cref="LeaderFeedback"/> publishes; the rule (banked food, minimum, ties, the 5 s
    /// hold) is <see cref="LeaderCrownRules"/>'s. Everybody sees all of it.
    /// </summary>
    public sealed partial class MarkHudController
    {
        private const int LeaderSlots = 4;
        private readonly VisualElement[] _leaderCrowns = new VisualElement[LeaderSlots];
        private readonly VisualElement[] _leaderArrowCrowns = new VisualElement[LeaderSlots];
        private VisualElement _leaderBanner, _leaderBannerPlate;
        private Label _leaderBannerHeader, _leaderBannerNames;
        private bool _leaderBound, _reportedLeaderMissing;

        /// <summary>Diagnostics: how many head crowns and arrow crowns this frame drew, and whether the banner is up.</summary>
        public static int LeaderCrownsShownNow { get; private set; }
        public static int LeaderArrowCrownsShownNow { get; private set; }
        public static bool LeaderBannerShownNow { get; private set; }

        private void BindLeader(VisualElement root)
        {
            bool missing = false;
            for (int i = 0; i < LeaderSlots; i++)
            {
                _leaderCrowns[i] = root.Q<VisualElement>($"LeaderCrown{i}");
                _leaderArrowCrowns[i] = root.Q<VisualElement>($"LeaderArrowCrown{i}");
                missing |= _leaderCrowns[i] == null || _leaderArrowCrowns[i] == null;
            }
            _leaderBanner = root.Q<VisualElement>("LeaderBanner");
            _leaderBannerPlate = root.Q<VisualElement>("LeaderBannerPlate");
            _leaderBannerHeader = root.Q<Label>("LeaderBannerHeader");
            _leaderBannerNames = root.Q<Label>("LeaderBannerNames");
            missing |= _leaderBanner == null || _leaderBannerPlate == null || _leaderBannerHeader == null || _leaderBannerNames == null;
            if (missing)
            {
                if (!_reportedLeaderMissing)
                {
                    _reportedLeaderMissing = true;
                    _log?.Error(Source, "MarkHud.uxml is missing a leader element (LeaderCrown0-3, LeaderArrowCrown0-3, LeaderBanner, LeaderBannerPlate, " +
                        "LeaderBannerHeader or LeaderBannerNames): the leader crown and the NEW LEADER! banner are not drawn.");
                }
                return;
            }
            // Portrait vs landscape: #MarkHudRoot carries the shape classes (TryBind), so the banner's USS follows them.
            _leaderBound = true;
            HideLeader();
        }

        private void HideLeader()
        {
            LeaderCrownsShownNow = LeaderArrowCrownsShownNow = 0;
            LeaderBannerShownNow = false;
            if (!_leaderBound) return;
            for (int i = 0; i < LeaderSlots; i++)
            {
                UiElements.SetShown(_leaderCrowns[i], false);
                UiElements.SetShown(_leaderArrowCrowns[i], false);
            }
            UiElements.SetShown(_leaderBanner, false);
        }

        private void UpdateLeader(Camera cam, Vector2 panel)
        {
            if (!_leaderBound) return;
            var crowned = LeaderFeedback.Crowned;
            var local = LocalChicken();
            int heads = 0, arrows = 0;
            for (int i = 0; i < crowned.Count; i++)
            {
                var c = crowned[i];
                if (c == null || c.Object == null || !c.Object.IsValid) continue;
                if (c.Combat != null && c.Combat.IsRemoved) continue;          // executed: off the board until it respawns
                if (c != local && HiddenVisibilityRules.IsHiddenFor(c)) continue;   // a hidden rival hides its crown with its body
                float scale = LeaderFeedback.CrownScale(c);
                if (heads < LeaderSlots && PlaceHeadCrown(_leaderCrowns[heads], cam, panel, c, scale)) heads++;
                if (c != local && arrows < LeaderSlots && PlaceArrowCrown(_leaderArrowCrowns[arrows], cam, panel, c, local, scale)) arrows++;
            }
            for (int i = heads; i < LeaderSlots; i++) UiElements.SetShown(_leaderCrowns[i], false);
            for (int i = arrows; i < LeaderSlots; i++) UiElements.SetShown(_leaderArrowCrowns[i], false);
            LeaderCrownsShownNow = heads;
            LeaderArrowCrownsShownNow = arrows;
            UpdateLeaderBanner();
        }

        /// <summary>The crown over a head: bottom centre just above whatever is highest on the bird (its status badge stack or its nameplate).
        /// False (and hidden) when the bird is off the frame; its arrow crown shows it then.</summary>
        private static bool PlaceHeadCrown(VisualElement crown, Camera cam, Vector2 panel, ChickenController c, float scale)
        {
            Vector3 pos = c.transform.position;
            Vector3 feet = cam.WorldToViewportPoint(pos);
            bool onScreen = feet.z > 0f && feet.x >= 0f && feet.x <= 1f && feet.y >= 0f && feet.y <= 1f;
            if (!onScreen)
            {
                UiElements.SetShown(crown, false);
                return false;
            }
            var plate = c.Nameplate();
            float clear = FeedbackTuning.MarkMarkerClearHeight + (plate != null ? plate.HeadLift : 0f);
            var badges = c.StatusBadges();
            if (badges != null) clear = Mathf.Max(clear, badges.CurrentStackTopLocalY);
            Vector3 head = cam.WorldToViewportPoint(pos + Vector3.up * clear);
            float topY = head.y;
            if (plate != null && plate.TryGetPlateViewport(cam, out Rect pr)) topY = Mathf.Max(topY, pr.yMax);

            UiElements.SetShown(crown, true);
            float w = crown.resolvedStyle.width > 0f ? crown.resolvedStyle.width : 84f;
            float h = crown.resolvedStyle.height > 0f ? crown.resolvedStyle.height : 84f;
            var at = new Vector2(head.x * panel.x - w * 0.5f, (1f - topY) * panel.y - FeedbackTuning.LeaderCrownGapPx - h);
            at.x = Mathf.Clamp(at.x, 0f, Mathf.Max(0f, panel.x - w));
            at.y = Mathf.Max(0f, at.y);
            crown.style.translate = new Translate(at.x, at.y);
            crown.style.scale = new Scale(new Vector3(scale, scale, 1f));
            return true;
        }

        /// <summary>The crown on a crowned rival's arrow: past the Hunt skull and the loot bag (they sit at the arrow's midpoint), at the tip;
        /// just inside the edge chevron when the ring declined the rival. False (and hidden) with no arrow this frame.</summary>
        private static bool PlaceArrowCrown(VisualElement crown, Camera cam, Vector2 panel, ChickenController c, ChickenController local, float scale)
        {
            var indicator = c.Indicator();
            Vector2 vp, outward;
            if (indicator != null && FloorRivalArrows.TryGetArrow(indicator.GetInstanceID(), out Vector3 tail, out Vector3 dir, out float length))
            {
                Vector3 p = tail + dir * (length * FeedbackTuning.LeaderCrownArrowAlong);
                Vector3 v = cam.WorldToViewportPoint(p);
                Vector3 beyond = cam.WorldToViewportPoint(p + dir * length);
                vp = new Vector2(v.x, v.y);
                var d = new Vector2(beyond.x - v.x, beyond.y - v.y);
                outward = d.sqrMagnitude > 1e-8f ? d.normalized : Vector2.up;
            }
            else if (indicator != null && indicator.TryGetChevronViewport(out Vector2 chevron, out Vector2 bearing))
            {
                outward = bearing;
                float inset = FeedbackTuning.MarkHunterBadgeChevronInset * FeedbackTuning.RivalChevronSizeFraction;
                vp = chevron - new Vector2(bearing.x * inset / Mathf.Max(0.1f, cam.aspect), bearing.y * inset);
            }
            else
            {
                UiElements.SetShown(crown, false);
                return false;
            }

            UiElements.SetShown(crown, true);
            float half = crown.resolvedStyle.width > 0f ? crown.resolvedStyle.width * 0.5f : 26f;
            var at = new Vector2(vp.x * panel.x, (1f - vp.y) * panel.y);
            var you = local != null ? local.Nameplate() : null;
            if (you != null && you.TryGetPlateViewport(cam, out Rect yvp))
                at = MarkerPlacement.SlideOff(at, half, MarkerPlacement.ToPanel(yvp, panel), new Vector2(outward.x, -outward.y));
            crown.style.translate = new Translate(at.x - half, at.y - half);
            crown.style.scale = new Scale(new Vector3(scale, scale, 1f));
            return true;
        }

        private void UpdateLeaderBanner()
        {
            if (!LeaderFeedback.TryGetBanner(out string header, out string names, out Color colour, out float scale))
            {
                UiElements.SetShown(_leaderBanner, false);
                LeaderBannerShownNow = false;
                return;
            }
            if (_leaderBannerHeader.text != header) _leaderBannerHeader.text = header;
            if (_leaderBannerNames.text != names) _leaderBannerNames.text = names;
            _leaderBannerNames.style.color = colour;
            _leaderBannerPlate.style.scale = new Scale(new Vector3(scale, scale, 1f));
            UiElements.SetShown(_leaderBanner, true);
            LeaderBannerShownNow = true;
        }
    }
}
