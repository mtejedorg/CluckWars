using CluckWars.Abilities;
using CluckWars.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>The bot's Jump decision (BL-344). The dash is the shipped Jump's on a shipped class's speed; the fence is the test's own.</summary>
    public sealed class BotJumpRulesTests
    {
        /// <summary>One fence across the x axis: x in [0, thickness], |z| up to halfLength.</summary>
        private sealed class Fence : IJumpTerrain
        {
            public float Thickness = 1f, HalfLength = 10f;

            private bool Inside(Vector2 p) => p.x > 0f && p.x < Thickness && Mathf.Abs(p.y) < HalfLength;

            public bool IsClear(Vector2 a, Vector2 b) => Vector2.Distance(Takeoff(a, b), b) < 1e-3f;

            public Vector2 Takeoff(Vector2 from, Vector2 to)
            {
                const int steps = 2000;
                Vector2 last = from;
                for (int i = 1; i <= steps; i++)
                {
                    Vector2 p = Vector2.Lerp(from, to, (float)i / steps);
                    if (Inside(p)) return last;
                    last = p;
                }
                return to;
            }

            public bool CanLand(Vector2 p) => !Inside(p);

            public float WalkMetres(Vector2 a, Vector2 b)
            {
                if (IsClear(a, b)) return Vector2.Distance(a, b);
                float best = float.MaxValue;
                foreach (float z in new[] { -HalfLength, HalfLength })
                {
                    var near = new Vector2(a.x <= 0f ? 0f : Thickness, z);
                    var far = new Vector2(a.x <= 0f ? Thickness : 0f, z);
                    best = Mathf.Min(best, Vector2.Distance(a, near) + Vector2.Distance(near, far) + Vector2.Distance(far, b));
                }
                return best;
            }
        }

        private static float Dash()
        {
            var jump = AssetDatabase.LoadAssetAtPath<ShadowstepAbilitySO>("Assets/_Game/Data/Abilities/Shadowstep.asset");
            var classes = TestAssets.Load<ChickenClassRegistrySO>(TestAssets.ChickenClassRegistryPath);
            float speed = classes.GetOrDefault(ChickenClass.Warrior).Stats.MoveSpeed;
            return BotJumpRules.DashMetres(speed, jump.OracleFacts.SpeedMultiplier, jump.OracleFacts.SpeedSeconds);
        }

        private static readonly Vector2 Near = new Vector2(-1f, 0f);
        private static readonly Vector2 Beyond = new Vector2(9f, 0f);

        [Test]
        public void Jumps_WhenTheDetourSavedIsLargeEnough()
        {
            var fence = new Fence();
            Assume.That(Dash(), Is.GreaterThan(1f + fence.Thickness), "the shipped dash must clear the test fence");
            Assume.That(fence.WalkMetres(Near, Beyond) - Vector2.Distance(Near, Beyond), Is.GreaterThan(BotJumpRules.MinSavedMetres));

            Assert.AreEqual(JumpPlan.Jump, BotJumpRules.Plan(fence, Near, Beyond, Dash(), true, out _));
        }

        [Test]
        public void Walks_WhenTheDetourIsSmall()
        {
            var post = new Fence { HalfLength = 0.5f };
            Assume.That(post.WalkMetres(Near, Beyond) - Vector2.Distance(Near, Beyond), Is.LessThan(BotJumpRules.MinSavedMetres));

            Assert.AreEqual(JumpPlan.Walk, BotJumpRules.Plan(post, Near, Beyond, Dash(), true, out _));
        }

        [Test]
        public void NeverJumps_WithoutTheAbility_OrOnCooldown()
        {
            Assert.AreEqual(JumpPlan.Walk, BotJumpRules.Plan(new Fence(), Near, Beyond, 0f, true, out _), "no dash, no Jump");
            Assert.AreEqual(JumpPlan.Walk, BotJumpRules.Plan(new Fence(), Near, Beyond, Dash(), false, out _), "not ready");
        }

        [Test]
        public void Walks_WhenNothingIsInTheWay() =>
            Assert.AreEqual(JumpPlan.Walk, BotJumpRules.Plan(new Fence(), Beyond, new Vector2(20f, 0f), Dash(), true, out _));

        [Test]
        public void ApproachesAFarFence_AndJumpsFromTheTakeoff()
        {
            var fence = new Fence();
            var from = new Vector2(-(Dash() + 2f), 0f);
            var to = new Vector2(9f, 0f);

            Assert.AreEqual(JumpPlan.Approach, BotJumpRules.Plan(fence, from, to, Dash(), true, out var takeoff));
            Assert.Less(takeoff.x, 0.01f, "short of the fence");
            Assert.AreEqual(JumpPlan.Jump, BotJumpRules.Plan(fence, takeoff, to, Dash(), true, out _));
        }

        [Test]
        public void Walks_WhenTheDashWouldEndInsideTheFence()
        {
            var thick = new Fence { Thickness = Dash() + 2f };
            Assert.AreEqual(JumpPlan.Walk, BotJumpRules.Plan(thick, Near, new Vector2(Dash() + 12f, 0f), Dash(), true, out _));
        }

        [Test]
        public void NoWalkingRouteToCompare_NeverJumps() => Assert.IsFalse(BotJumpRules.Saves(float.NaN, 1f));

        // A dash across the test fence: cast at Near towards Beyond, planned to end Dash() metres on.
        private static JumpTick During(Vector2 position, bool ruleDash = true, bool active = true) =>
            BotJumpRules.DuringJump(ruleDash, active, position, Vector2.right, BotJumpRules.Landing(Near, Beyond, Dash()));

        [Test]
        public void ArrivalRadius_DoesNotStopARuleDash()
        {
            // A target 0.1 m past the landing: the bot counts as arrived long before, inside the fence.
            var to = new Vector2(Near.x + Dash() + 0.1f, 0f);
            var insideFence = new Vector2(0.5f, 0f);
            Assume.That(Vector2.Distance(insideFence, to), Is.LessThan(Dash()));

            Assert.AreEqual(JumpTick.Dash,
                BotJumpRules.DuringJump(true, true, insideFence, Vector2.right, BotJumpRules.Landing(Near, to, Dash())));
        }

        [Test]
        public void FaceIntentAndArrival_AreOnlyAskedAfterTheDash()
        {
            // The bot needs a live runner, so this guards the order of Navigate in the source.
            var src = System.IO.File.ReadAllText("Assets/_Game/Scripts/Gameplay/BotController.cs");
            string navigate = src.Substring(src.IndexOf("private void Navigate()", System.StringComparison.Ordinal));
            int dash = navigate.IndexOf("BotJumpRules.DuringJump(", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(dash, 0);
            Assert.Less(dash, navigate.IndexOf("_faceIntent.HasValue", System.StringComparison.Ordinal), "a face intent must not stop a dash");
            Assert.Less(dash, navigate.IndexOf("HasArrived(selfPos", System.StringComparison.Ordinal), "arriving must not stop a dash");
        }

        [Test]
        public void ARetreatCastJump_IsNotSteeredStraight() =>
            Assert.AreEqual(JumpTick.Normal, During(Near, ruleDash: false));

        [Test]
        public void AnEndedJump_IsSteeredAsUsual() => Assert.AreEqual(JumpTick.Normal, During(Near, active: false));

        [Test]
        public void TheDash_StopsAtTheLandingPoint()
        {
            var landing = BotJumpRules.Landing(Near, Beyond, Dash());
            Assume.That(Vector2.Distance(Near, Beyond), Is.GreaterThan(Dash()));
            Assert.AreEqual(Dash(), Vector2.Distance(Near, landing), 1e-3f);

            Assert.AreEqual(JumpTick.Dash, During(landing - new Vector2(0.1f, 0f)));
            Assert.AreEqual(JumpTick.Stop, During(landing));
            Assert.AreEqual(JumpTick.Stop, During(landing + new Vector2(0.1f, 0f)));
        }

        [Test]
        public void Landing_NeverPassesTheTarget() => Assert.AreEqual(Near + Vector2.right, BotJumpRules.Landing(Near, Near + Vector2.right, Dash()));

        [Test]
        public void GameAndSimulator_AskTheSameRule()
        {
            // The bot needs a live runner, so this guards the wiring in the source.
            StringAssert.Contains("BotJumpRules.Plan(", System.IO.File.ReadAllText("Assets/_Game/Scripts/Gameplay/BotController.cs"));
            StringAssert.Contains("BotJumpRules.Plan(", System.IO.File.ReadAllText("Assets/_Game/Scripts/Balance/MatchSim.cs"));
        }
    }
}
