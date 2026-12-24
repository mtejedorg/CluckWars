using System;
using System.Collections.Generic;
using System.Linq;
using CluckWars.Abilities;
using CluckWars.Gameplay;
using CluckWars.Progression;
using NUnit.Framework;
using static CluckWars.Tests.ProgressionFixtures;

namespace CluckWars.Tests
{
    /// <summary>
    /// ARCH-PRG-07, enforced: <b>every goal and daily task is reachable by every kit; a kit-bound record names its
    /// class and every kit of that class can earn it.</b> The fixed kits are not equal: a Slippery, a Featherfoot and a
    /// Bulwark never steal, only the Spoiler disables anyone, and neither the Hoarder nor the Thief has a control move.
    /// A goal that needed any of those would be a goal some players can never finish, which is the exact thing that
    /// shipped once (RobRivals, StolenExceedsBanked, LandControlAbilities and three of five dailies).
    /// </summary>
    /// <remarks>
    /// The matrix is derived from the shipped ability data, never typed in, so a rebalance that gives the Bulwark a
    /// steal (or takes the Thief's) re-judges every goal. The test is not allowed to pass blind: canaries assert that
    /// the derivation still tells the kits apart, an exhaustive switch makes a new metric fail until it is mapped to
    /// a feed, and the matrix is run on the shapes that must be rejected.
    /// </remarks>
    public sealed class ProgressionKitReachTests
    {
        /// <summary>What a round can feed into progression, by what a kit can do. The first group is universal by construction.</summary>
        private enum Feed
        {
            Rounds,        // RoundEnded: every kit plays rounds
            Banked,        // the standings total
            Placement,     // the standings
            RoundsAsClass, // RoleKey
            MovesUsed,     // AbilityResolved: any move
            HitsLanded,    // AbilityResolved(connected), any move that reports hits
            Steals,        // ResourceStolen
            Disables,      // OpponentDisabled
            ControlHits,   // Connected on a Control-category move
        }

        private sealed class Kit
        {
            public PassiveAbilitySO Passive;
            public ChickenClass Class;
            public string Key => Passive.UnlockKey;
            public string RoleKey => UnlockKeyTable.RoleKey(Class);
            public HashSet<Feed> Feeds;
            public override string ToString() => $"{Key} ({Class})";
        }

        private static List<Kit> _kits;

        private static List<Kit> Kits()
        {
            if (_kits != null && _kits.All(k => k.Passive != null)) return _kits;

            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var kits = new List<Kit>();
            foreach (ChickenClass cls in Enum.GetValues(typeof(ChickenClass)))
            {
                foreach (var passive in registry.GetPassivesForClass(cls).Where(p => !p.Retired))
                    kits.Add(new Kit { Passive = passive, Class = cls, Feeds = FeedsOf(passive) });
            }

            return _kits = kits;
        }

        /// <summary>What one kit can feed, from its data: its moves, their jobs, whether they report hits, and the passive's hit-steal.</summary>
        private static HashSet<Feed> FeedsOf(PassiveAbilitySO passive)
        {
            var feeds = new HashSet<Feed> { Feed.Rounds, Feed.Banked, Feed.Placement, Feed.RoundsAsClass };
            var moves = (passive.Kit ?? Array.Empty<AbilityBaseSO>()).Where(m => m != null).ToList();
            var hitSteal = passive.HitSteal;

            if (moves.Count > 0) feeds.Add(Feed.MovesUsed);
            if (moves.Any(m => m.ReportsCastHits)) feeds.Add(Feed.HitsLanded);

            // A steal is announced by Steal, by a Bully-style hit-steal on a move of that job, and by the execute loot
            // of the death mark (Hunt); a disable only comes from the death mark.
            if (moves.Any(m => m.Job == AbilityJob.Steal || m.Job == AbilityJob.DeathMark || hitSteal.AmountFor(m.Job) > 0f))
                feeds.Add(Feed.Steals);
            if (moves.Any(m => m.Job == AbilityJob.DeathMark)) feeds.Add(Feed.Disables);
            if (moves.Any(m => m.Category == AbilityCategory.Control && m.ReportsCastHits)) feeds.Add(Feed.ControlHits);

            return feeds;
        }

        /// <summary>
        /// How many of a kit's moves can land a hit on a rival (a steal, stun, shove, slow or the death mark). Hits
        /// landed are kit-bound: the Hoarder lands about one a round, the Enforcer about seven, so the metric is
        /// forbidden in live goals and dailies even though every kit has some move that reports hits.
        /// </summary>
        private static int RivalHitMoves(Kit kit) =>
            (kit.Passive.Kit ?? Array.Empty<AbilityBaseSO>()).Count(m => m != null && m.ReportsCastHits &&
                (m.Job == AbilityJob.Steal || m.Job == AbilityJob.Stun || m.Job == AbilityJob.Shove ||
                 m.Job == AbilityJob.Slow || m.Job == AbilityJob.DeathMark));

        private static List<Kit> KitsMissing(Feed feed) => Kits().Where(k => !k.Feeds.Contains(feed)).ToList();

        // An exhaustive switch over every metric: a metric added to either enum fails the test until it is mapped here.
        private static Feed FeedOf(GoalMetric metric)
        {
            switch (metric)
            {
                case GoalMetric.BankedTotal: return Feed.Banked;
                case GoalMetric.RoundsPlayed: return Feed.Rounds;
                case GoalMetric.AbilitiesCast: return Feed.MovesUsed;
                case GoalMetric.AbilitiesConnected: return Feed.HitsLanded;
                case GoalMetric.RoundsAsRole: return Feed.RoundsAsClass;
                case GoalMetric.RoundsBankedAtLeast: return Feed.Banked;
                case GoalMetric.RivalsRobbed: return Feed.Steals;
                case GoalMetric.RoundsStolenExceededBanked: return Feed.Steals;
                case GoalMetric.ControlAbilitiesConnected: return Feed.ControlHits;
                default: throw new AssertionException($"GoalMetric.{metric} is not mapped to a feed in ProgressionKitReachTests. Say which kits can feed it.");
            }
        }

        private static Feed FeedOf(RecordMetric metric)
        {
            switch (metric)
            {
                case RecordMetric.BankedTotal: return Feed.Banked;
                case RecordMetric.Placement: return Feed.Placement;
                case RecordMetric.AbilityCasts: return Feed.MovesUsed;
                case RecordMetric.AbilitiesConnected: return Feed.HitsLanded;
                case RecordMetric.StolenTotal: return Feed.Steals;
                case RecordMetric.RivalsRobbed: return Feed.Steals;
                case RecordMetric.StolenMinusBanked: return Feed.Steals;
                case RecordMetric.OpponentsDisabled: return Feed.Disables;
                default: throw new AssertionException($"RecordMetric.{metric} is not mapped to a feed in ProgressionKitReachTests. Say which kits can feed it.");
            }
        }

        /// <summary>
        /// A template is live ("ever dealt, still dealable") when it has no retire day, or retires after it starts. An entry
        /// retired on or before its own start day was never dealt: history, not content. Reads only the template's own
        /// range, so the guard does not depend on the machine clock.
        /// </summary>
        private static bool IsLive(string activeFromDay, string retiredFromDay) =>
            string.IsNullOrEmpty(retiredFromDay) ||
            string.CompareOrdinal(retiredFromDay, activeFromDay ?? string.Empty) > 0;

        // ---- The derivation is not blind --------------------------------------------------

        [Test]
        public void Canary_TheDerivationStillTellsTheKitsApart()
        {
            var kits = Kits();
            Assert.GreaterOrEqual(kits.Count, 8, "Eight fixed kits shipped; fewer means the registry or the derivation broke.");
            CollectionAssert.AreEquivalent(
                Enum.GetValues(typeof(ChickenClass)).Cast<ChickenClass>().ToList(),
                kits.Select(k => k.Class).Distinct().ToList(), "Every class has at least one kit.");

            Assert.IsNotEmpty(KitsMissing(Feed.Steals), "Some kit must lack steals (Slippery, Featherfoot, Bulwark): if every kit steals, the derivation is blind.");
            Assert.IsTrue(kits.Any(k => k.Feeds.Contains(Feed.Disables)), "Some kit must disable (the Spoiler's Hunt).");
            Assert.IsNotEmpty(KitsMissing(Feed.Disables), "Most kits cannot disable anyone.");
            Assert.IsNotEmpty(KitsMissing(Feed.ControlHits), "Some kit must lack a control hit (the Hoarder, the Thief).");
            Assert.IsEmpty(KitsMissing(Feed.MovesUsed));
        }

        [Test]
        public void Canary_HitsLandedAreNotUniversal_SoNoGoalOrDailyMayCountThem()
        {
            // Every kit has some move that reports hits, so the feed alone cannot tell the kits apart; what differs is
            // how many moves can hit a rival. If every kit had the same count, the claim "hits are kit-bound" would be blind.
            var counts = Kits().Select(RivalHitMoves).ToList();
            Assert.Greater(counts.Distinct().Count(), 1,
                "Every kit has the same number of rival-hitting moves; hits landed would be even and this guard's premise is gone. " +
                "Re-measure with the simulator (casts and connected per kit) before allowing hits in a goal.");
        }

        [Test]
        public void NoLiveGoalOrDaily_CountsHitsLanded()
        {
            foreach (var goal in Config().GoalTemplates.Where(t => t != null && IsLive(t.ActiveFromDay, t.RetiredFromDay)))
                Assert.AreNotEqual(GoalMetric.AbilitiesConnected, goal.Metric,
                    $"{goal.Key} counts hits landed, which are kit-bound (Hoarder about 1 a round, Enforcer about 7). ARCH-PRG-07: bank, play or use moves instead.");

            foreach (var daily in DailyTask.Templates.Where(t => IsLive(t.ActiveFromDay, t.RetiredFromDay)))
                foreach (var condition in daily.Conditions)
                    Assert.AreNotEqual(RecordMetric.AbilitiesConnected, condition.Metric,
                        $"{daily.Key} asks for hits landed, which are kit-bound. ARCH-PRG-07: ask for banked or moves used instead. Hits stay valid for records only.");
        }

        [Test]
        public void TheMatrix_RejectsEveryShapeThatWouldStrandAKit()
        {
            // The same predicate the real assertions use, run on the shapes that shipped broken.
            foreach (var metric in new[] { GoalMetric.RivalsRobbed, GoalMetric.RoundsStolenExceededBanked, GoalMetric.ControlAbilitiesConnected })
                Assert.IsNotEmpty(KitsMissing(FeedOf(metric)), $"GoalMetric.{metric} would be reachable by every kit; the matrix cannot reject it.");
            foreach (var metric in new[] { RecordMetric.StolenTotal, RecordMetric.RivalsRobbed, RecordMetric.StolenMinusBanked, RecordMetric.OpponentsDisabled })
                Assert.IsNotEmpty(KitsMissing(FeedOf(metric)), $"RecordMetric.{metric} would be reachable by every kit; the matrix cannot reject it.");
        }

        [Test]
        public void EveryMetricIsMappedToAFeed()
        {
            foreach (GoalMetric metric in Enum.GetValues(typeof(GoalMetric))) Assert.DoesNotThrow(() => FeedOf(metric), metric.ToString());
            foreach (RecordMetric metric in Enum.GetValues(typeof(RecordMetric))) Assert.DoesNotThrow(() => FeedOf(metric), metric.ToString());
        }

        // ---- Goals and dailies: every kit ---------------------------------------------------

        [Test]
        public void EveryLiveGoalTemplate_IsFedByEveryKit()
        {
            var live = Config().GoalTemplates.Where(t => t != null && IsLive(t.ActiveFromDay, t.RetiredFromDay)).ToList();
            Assert.IsNotEmpty(live, "No live goal templates: nothing was checked.");

            foreach (var goal in live)
            {
                var missing = KitsMissing(FeedOf(goal.Metric));
                Assert.IsEmpty(missing,
                    $"{goal.Key} counts {goal.Metric}, which {string.Join(", ", missing)} can never feed. ARCH-PRG-07: " +
                    "a goal must be reachable by every kit. Count banked, rounds, moves or rounds as a class instead.");
            }
        }

        [Test]
        public void EveryLiveDailyTask_IsFedByEveryKit_AndNeverAsksForAPlacement()
        {
            var live = DailyTask.Templates.Where(t => IsLive(t.ActiveFromDay, t.RetiredFromDay)).ToList();
            Assert.IsNotEmpty(live, "No live dailies: nothing was checked.");

            foreach (var daily in live)
            {
                foreach (var condition in daily.Conditions)
                {
                    var missing = KitsMissing(FeedOf(condition.Metric));
                    Assert.IsEmpty(missing,
                        $"{daily.Key} asks for {condition.Metric}, which {string.Join(", ", missing)} can never feed. " +
                        "ARCH-PRG-07: a daily task must be reachable by every kit.");
                    Assert.AreNotEqual(RecordMetric.Placement, condition.Metric, $"{daily.Key} must stay completable while losing.");
                }
            }
        }

        [Test]
        public void TheClassMission_CanBeEarnedOnEveryClass_BecauseEveryClassHasAKit()
        {
            var config = Config();
            var mission = config.GoalTemplates.Single(t => t.IsClassMission);
            Assert.AreEqual(GoalMetric.RoundsAsRole, mission.Metric);

            foreach (string roleKey in UnlockKeyTable.RoleKeys)
                Assert.IsTrue(Kits().Any(k => k.RoleKey == roleKey), $"The mission can name {roleKey}, which has no playable kit.");
        }

        // ---- Records: a kit-bound record names its class ----------------------------------------

        [Test]
        public void EveryRecord_IsFedByEveryKitOfItsClass_AndANonUniversalOneNamesItsClass()
        {
            var records = Config().Records.Where(r => r != null && r.Problem() == null).ToList();
            Assert.IsNotEmpty(records, "No records: nothing was checked.");
            int classBound = 0;

            foreach (var record in records)
            {
                var needed = new HashSet<Feed>();
                if (record.Scope == RecordScope.SingleRound)
                    foreach (var condition in record.Conditions) needed.Add(FeedOf(condition.Metric));

                bool bound = !string.IsNullOrEmpty(record.RoleKey);
                var candidates = bound ? Kits().Where(k => k.RoleKey == record.RoleKey).ToList() : Kits();
                if (bound) classBound++;
                Assert.IsNotEmpty(candidates, $"{record.Key} names {record.RoleKey}, which has no playable kit.");

                foreach (var kit in candidates)
                {
                    foreach (var feed in needed)
                    {
                        Assert.IsTrue(kit.Feeds.Contains(feed),
                            bound
                                ? $"{record.Key} is labelled {record.RoleKey}, but {kit} can never feed {feed}. Every kit of the class must be able to earn it."
                                : $"{record.Key} has no class, so every kit must be able to earn it, but {kit} can never feed {feed}. " +
                                  "Name the class (RoleKey) or change the condition (ARCH-PRG-07).");
                    }
                }
            }

            Assert.GreaterOrEqual(classBound, 4, "FeatherweightHauler (Speedy), ThreeTimeThief (Warrior), HighwayHen and EmptyBeak (Assassin) are class-labelled: if none is found the label check ran on nothing.");
        }

        [Test]
        public void TheStealRecords_AreLabelledWithTheClassThatSteals()
        {
            var byKey = Config().Records.Where(r => r != null).ToDictionary(r => r.Key);
            Assert.AreEqual("class.warrior", byKey["record.three_time_thief"].RoleKey);
            Assert.AreEqual("class.assassin", byKey["record.highway_hen"].RoleKey);
            Assert.AreEqual("class.assassin", byKey["record.empty_beak"].RoleKey);
            Assert.AreEqual("class.speedy", byKey["record.featherweight_hauler"].RoleKey);
        }

        // ---- The ramp ------------------------------------------------------------------------

        [Test]
        public void TheRampObjectives_AreFedByEveryKitUnlockedAtThatStep()
        {
            // Steps 1-3 are bank 10, bank 20, steal 5 (RampController's constants); step 4 is "play a round with the
            // kit that just opened", which every kit can do. A kit that could not steal would strand step 3.
            var steps = Config().RampSteps;
            var objectiveFeeds = new[] { Feed.Banked, Feed.Banked, Feed.Steals };
            var unlocked = new HashSet<string>();

            for (int i = 0; i < 3; i++)
            {
                foreach (var grant in steps[i].Grants) if (!string.IsNullOrEmpty(grant.VariantKey)) unlocked.Add(grant.VariantKey);

                var stuck = Kits().Where(k => unlocked.Contains(k.Key) && !k.Feeds.Contains(objectiveFeeds[i])).ToList();
                Assert.IsEmpty(stuck, $"Ramp step {i + 1} needs {objectiveFeeds[i]}, which {string.Join(", ", stuck)} (open at that step) can never feed.");
            }
        }

        [Test]
        public void TheShippedRamp_GrantsEveryKitExactlyOnce_WithItsOwnClass_AndEachClassOpensOnItsSignature()
        {
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var grants = Config().RampSteps.SelectMany(s => s.Grants).Where(g => !string.IsNullOrEmpty(g.VariantKey)).ToList();

            CollectionAssert.AreEquivalent(Kits().Select(k => k.Key).ToList(), grants.Select(g => g.VariantKey).ToList(),
                "The ramp must open every non-retired kit, each exactly once.");
            CollectionAssert.AllItemsAreUnique(grants.Select(g => g.VariantKey).ToList());

            foreach (var grant in grants)
            {
                var kit = Kits().Single(k => k.Key == grant.VariantKey);
                Assert.AreEqual(kit.RoleKey, grant.RoleKey, $"The ramp grants {grant.VariantKey} under the wrong class.");
            }

            foreach (ChickenClass cls in Enum.GetValues(typeof(ChickenClass)))
            {
                string roleKey = UnlockKeyTable.RoleKey(cls);
                var first = grants.First(g => g.RoleKey == roleKey);
                Assert.AreEqual(registry.GetDefaultPassiveForClass(cls).UnlockKey, first.VariantKey,
                    $"{roleKey} must open on its signature kit: the menu's default pick is never locked.");
            }
        }

        [Test]
        public void InsideTheChoiceStep_EveryClassListsItsSignatureKitFirst_SoItIsOnOfferBeforeAnyOtherKitOfItsClass()
        {
            // The offer rule opens a class on its first grant in asset order (RampController), so that grant must be the signature kit.
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var steps = Config().RampSteps;
            var choice = steps[steps.Length - 1];
            Assert.IsTrue(choice.Sequential, "The last ramp step is the choice step.");

            foreach (ChickenClass cls in Enum.GetValues(typeof(ChickenClass)))
            {
                string roleKey = UnlockKeyTable.RoleKey(cls);
                var inChoice = choice.Grants.Where(g => g.RoleKey == roleKey).ToList();
                if (inChoice.Count == 0) continue;   // Warrior's two kits open at steps 1 and 2, not in the choice

                Assert.AreEqual(registry.GetDefaultPassiveForClass(cls).UnlockKey, inChoice[0].VariantKey,
                    $"{roleKey}: the choice step must list the signature kit first, or the class would open on a lesser kit.");
            }

            Assert.GreaterOrEqual(choice.Grants.Select(g => g.RoleKey).Distinct().Count(), 3, "The choice step is for Fatty, Speedy and Assassin.");
        }
    }
}
