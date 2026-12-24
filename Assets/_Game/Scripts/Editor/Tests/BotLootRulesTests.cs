using System.Linq;
using CluckWars.Abilities;
using CluckWars.Balance;
using CluckWars.EditorTools;
using CluckWars.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>The Thief bot's loot-mark rules (<see cref="BotLootRules"/>, BL-217 round 2): pure, so the game's bot and P0 call the same ones.</summary>
    public sealed class BotLootRulesTests
    {
        [Test]
        public void Pursue_NeedsALiveKnownUnshelledMarkNotBehindItsWall()
        {
            Assert.IsTrue(BotLootRules.Pursue(true, true, false, false));
            Assert.IsFalse(BotLootRules.Pursue(false, true, false, false), "no live mark");
            Assert.IsFalse(BotLootRules.Pursue(true, false, false, false), "a hidden rival the bot has given up");
            Assert.IsFalse(BotLootRules.Pursue(true, true, true, false), "shelled: the cast would be refused");
            Assert.IsFalse(BotLootRules.Pursue(true, true, false, true), "home behind its wall: no ability crosses it");
        }

        [Test]
        public void Pursue_AnUncatchableMarkIsAbandoned()
        {
            Assert.IsFalse(BotLootRules.Pursue(true, true, false, false, false), "he is home before the Thief can reach him");
            Assert.IsTrue(BotLootRules.Pursue(true, true, false, false, true));
        }

        [Test]
        public void CanIntercept_ComparesTheThiefsWalkToTheWallWithTheBirdsWalkHome()
        {
            // wall 2.5, reach 5: the Thief 40 m from the bird's base needs (40-2.5-5)/11 = 2.95 s; the bird 10 m out needs (10-2.5)/10.8 = 0.69 s.
            Assert.IsFalse(BotLootRules.CanIntercept(40f, 10f, 2.5f, 5f, 11f, 10.8f, 30f), "a bird near home, a Thief far away: he gets there first");
            Assert.IsTrue(BotLootRules.CanIntercept(40f, 35f, 2.5f, 5f, 11f, 10.8f, 15f), "a bird far from home: the Thief cuts him off (2.95 s against 3.01 s)");
            Assert.IsTrue(BotLootRules.CanIntercept(40f, 4f, 2.5f, 5f, 11f, 10.8f, 4f), "already inside reach");
            Assert.IsTrue(BotLootRules.CanIntercept(40f, 10f, 2.5f, 5f, 11f, 0f, 30f), "unknown speed counts as catchable");
        }

        // BL-246: CanIntercept against numbers read from the shipped assets (the cases above are literals). The class stats are what the game's bot and the simulator feed it
        // (the live BotController call needs a NetworkRunner and is not covered here).
        [Test]
        public void CanIntercept_ShippedThiefAgainstEveryShippedKit_FlipsExactlyAtTheDerivedBoundary()
        {
            var context = MatchContext.From(new OracleInputs
            {
                Map = UnityEditor.AssetDatabase.LoadAssetAtPath<OracleMapSO>(OracleMapBaker.AssetPath),
                Abilities = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath),
                Classes = TestAssets.Load<ChickenClassRegistrySO>(TestAssets.ChickenClassRegistryPath),
                Match = TestAssets.Load<MatchConfigSO>(TestAssets.MatchConfigPath),
            }, OracleMapBaker.ArenaHalf(), OracleMenu.BotArrivalRadius());
            var thief = context.Kits.Single(k => k.Passive.Loot.IsThief);
            float wall = TestAssets.Load<MatchConfigSO>(TestAssets.MatchConfigPath).BaseKeepOutRadius;
            var steal = thief.Abilities.First(a => a.Job == AbilityJob.Steal);
            float reach = steal.Reach * BotTactics.CommitReachFraction;
            float thiefSpeed = thief.Farm.MoveSpeed;
            Assert.Greater(thiefSpeed, 0.01f);
            Assert.Greater(reach, 0f);
            Assert.Greater(wall, 0f);

            const float thiefToBase = 40f;
            const float far = 1000f;   // the Thief is nowhere near the bird, so only the race decides
            foreach (var kit in context.Kits)
            {
                float markSpeed = kit.Farm.MoveSpeed;
                // The bird must be exactly this far from his base for both walks to take the same time: (thiefToBase - wall - reach) / thiefSpeed = (m - wall) / markSpeed.
                float boundary = wall + (thiefToBase - wall - reach) * markSpeed / thiefSpeed;
                Assert.IsTrue(BotLootRules.CanIntercept(thiefToBase, boundary + 0.05f, wall, reach, thiefSpeed, markSpeed, far), $"{kit.Label}: a little farther from home than the boundary: the Thief cuts him off");
                Assert.IsFalse(BotLootRules.CanIntercept(thiefToBase, boundary - 0.05f, wall, reach, thiefSpeed, markSpeed, far), $"{kit.Label}: a little nearer to home than the boundary: he is home first");
                Assert.IsTrue(BotLootRules.CanIntercept(thiefToBase, wall + reach, wall, reach, thiefSpeed, markSpeed, reach), $"{kit.Label}: already inside reach is always catchable");
            }
        }

        [Test]
        public void EstimatedSlowFactor_ReadsTheReplicatedFlags()
        {
            Assert.AreEqual(1f, BotLootRules.EstimatedSlowFactor(ControlVfx.None, 0.5f, 0.8f));
            Assert.AreEqual(1f, BotLootRules.EstimatedSlowFactor(ControlVfx.Stunned | ControlVfx.Rooted, 0.5f, 0.8f), "not a slow");
            Assert.AreEqual(0.8f, BotLootRules.EstimatedSlowFactor(ControlVfx.Slowed, 0.5f, 0.8f), "a pile or a bump");
            Assert.AreEqual(0.5f, BotLootRules.EstimatedSlowFactor(ControlVfx.Slowed | ControlVfx.Snared, 0.5f, 0.8f), "an ability slow");
        }

        [Test]
        public void CanIntercept_ASlowedMarkBecomesCatchable()
        {
            var slow = UnityEditor.AssetDatabase.LoadAssetAtPath<CluckWars.Abilities.SlowAbilitySO>("Assets/_Game/Data/Abilities/Slow.asset");
            Assert.IsNotNull(slow);
            float factor = BotLootRules.EstimatedSlowFactor(ControlVfx.Slowed | ControlVfx.Snared, slow.SlowFactor, ChickenController.PileSlowFactor);
            // The Thief needs 2.95 s; the bird 22 m out needs 1.81 s free, longer once slowed.
            Assert.IsFalse(BotLootRules.CanIntercept(40f, 22f, 2.5f, 5f, 11f, 10.8f, 30f), "free, he is home first");
            Assert.IsTrue(BotLootRules.CanIntercept(40f, 22f, 2.5f, 5f, 11f, 10.8f * factor, 30f), "under the shipped Slow, the Thief cuts him off");
        }

        [Test]
        public void BehindWall_IsInsideTheKeepOutCircleOfItsOwnBase()
        {
            var centre = new Vector2(10f, 10f);
            Assert.IsTrue(BotLootRules.BehindWall(centre, centre, 6f));
            Assert.IsFalse(BotLootRules.BehindWall(centre + new Vector2(8f, 0f), centre, 6f));
        }

        [Test]
        public void HoldSteal_OnlyWhileTheCooldownWouldStillRunOnArrival()
        {
            Assert.IsTrue(BotLootRules.HoldSteal(true, 20f, 10f, 4f), "2 s away, a cast on someone else would still be cooling down");
            Assert.IsFalse(BotLootRules.HoldSteal(true, 60f, 10f, 4f), "6 s away: the cooldown is over on arrival, the cast is free");
            Assert.IsFalse(BotLootRules.HoldSteal(false, 1f, 10f, 4f), "not pursuing: nothing to keep it for");
            Assert.IsTrue(BotLootRules.HoldSteal(true, 60f, 0f, 4f), "no speed to estimate with: hold");
        }

        [Test]
        public void Retreat_FiresWhenTriggered_ExceptWhileThePursuitOfAMarkIsOn()
        {
            Assert.IsTrue(BotLootRules.Retreat(true, false), "loaded, rival close, no mark to walk to: run home");
            Assert.IsFalse(BotLootRules.Retreat(true, true), "the rival in reach is the marked one the Thief walks to: no retreat");
            Assert.IsFalse(BotLootRules.Retreat(false, false), "not triggered stays not triggered");
            Assert.IsFalse(BotLootRules.Retreat(false, true));
        }

        [Test]
        public void BankNow_ForTheClock_TheWin_OrANextMarkThatWouldNotFit()
        {
            // capacity 14, bounty 10: room below 10 means the next marked steal would lose part of its bounty.
            Assert.IsFalse(BotLootRules.BankNow(0f, 14f, 10f, 0f, 40f, 30f, 10f, 5f, 30f), "nothing carried: nothing to bank");
            Assert.IsFalse(BotLootRules.BankNow(4f, 14f, 10f, 0f, 40f, 30f, 10f, 5f, 30f), "room 10 fits the whole bounty");
            Assert.IsTrue(BotLootRules.BankNow(4.5f, 14f, 10f, 0f, 40f, 30f, 10f, 5f, 30f), "room 9.5 does not");
            Assert.IsTrue(BotLootRules.BankNow(2f, 14f, 10f, 38f, 40f, 30f, 10f, 5f, 30f), "banking it reaches the win target");
            Assert.IsTrue(BotLootRules.BankNow(1f, 14f, 10f, 0f, 40f, 30f, 10f, 5f, 3f), "the clock would run out on the walk");
        }

        [Test]
        public void NextMarkedStealWouldNotFit_IsRoomBelowTheBounty()
        {
            Assert.IsFalse(BotLootRules.NextMarkedStealWouldNotFit(4f, 14f, 10f));
            Assert.IsTrue(BotLootRules.NextMarkedStealWouldNotFit(5f, 14f, 10f));
        }

        [Test]
        public void MarkSpeedFactor_AStunnedOrRootedMarkStandsStill_AndCountsAsCatchable()
        {
            // BL-255 (Maestro 2026-12-04): a stunned or rooted bird is not walking home.
            Assert.AreEqual(0f, BotLootRules.MarkSpeedFactor(ControlVfx.Stunned, 1f));
            Assert.AreEqual(0f, BotLootRules.MarkSpeedFactor(ControlVfx.Rooted | ControlVfx.Slowed, 0.55f));
            Assert.AreEqual(0.55f, BotLootRules.MarkSpeedFactor(ControlVfx.Slowed | ControlVfx.Snared, 0.55f));
            Assert.AreEqual(1f, BotLootRules.MarkSpeedFactor(ControlVfx.None, 1f));
            // A rooted bird far from the Thief and close to home: its speed 0 makes it catchable.
            Assert.IsTrue(BotLootRules.CanIntercept(40f, 4f, 2.5f, 3f, 11f, 12f * BotLootRules.MarkSpeedFactor(ControlVfx.Rooted, 1f), 38f));
            Assert.IsFalse(BotLootRules.CanIntercept(40f, 4f, 2.5f, 3f, 11f, 12f * BotLootRules.MarkSpeedFactor(ControlVfx.None, 1f), 38f));
        }

        [Test]
        public void SpendStealToMoveMark_OnlyForAnOverdueMarkTheBotLetGo_WithStealReady()
        {
            // BL-240 (Maestro 2026-12-04): the bot spends Steal elsewhere so an abandoned Overdue mark moves.
            Assert.IsTrue(BotLootRules.SpendStealToMoveMark(true, false, true), "overdue, abandoned, Steal ready: spend it");
            Assert.IsFalse(BotLootRules.SpendStealToMoveMark(false, false, true), "a younger mark stays whatever Steal does: the cast would be wasted");
            Assert.IsFalse(BotLootRules.SpendStealToMoveMark(true, true, true), "a pursued mark keeps Steal for the marked rival");
            Assert.IsFalse(BotLootRules.SpendStealToMoveMark(true, false, false), "Steal on cooldown: the mark already moves");
        }
    }
}
