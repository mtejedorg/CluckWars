using System.Linq;
using CluckWars.Balance;
using CluckWars.EditorTools;
using CluckWars.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>The proximity measure: seconds with a close pair, pair-seconds and encounters, in the sim and in the report.</summary>
    public sealed class MatchProximityTests
    {
        private const float Clock = 8f;
        private const float Tolerance = 1e-3f;

        [TearDown]
        public void TearDown() => MatchTestKit.Release();

        private static MatchKit Kit(string label = "farmer") => MatchTestKit.Farmer(label, 6f, 20, 3f, 1f, 0.5f, 5f);

        private static MatchResult Standing(float half, int chickens)
        {
            var seats = new MatchKit[4];
            for (int s = 0; s < chickens; s++) seats[s] = Kit();
            var setup = MatchTestKit.Setup(MatchTestKit.OpenMap(half), seats, MatchTestKit.Stand, half);
            setup.Rules.Farm.ClockSeconds = Clock;
            return MatchSim.Run(setup, 1UL);
        }

        [Test]
        public void FourStandingClose_CountEveryNeighbourPair_ForTheWholeMatch()
        {
            // Half 4: spawns 1.7 m from the centre, so neighbours are 2.4 m apart (close) and opposites 3.4 m (not).
            const float half = 4f;
            var map = MatchTestKit.OpenMap(half);
            Assert.Less(Vector2.Distance(MatchSim.Spawn(map, 0), MatchSim.Spawn(map, 1)), MatchSim.ProximityRadius);
            Assert.Greater(Vector2.Distance(MatchSim.Spawn(map, 0), MatchSim.Spawn(map, 2)), MatchSim.ProximityRadius);

            var r = Standing(half, 4);

            Assert.AreEqual(Clock, r.CloseSeconds, Tolerance);
            Assert.AreEqual(4f * Clock, r.ClosePairSeconds, 4f * Tolerance);
            Assert.AreEqual(4, r.CloseEncounters);
        }

        [Test]
        public void FarApart_OrAlone_IsZero()
        {
            foreach (var r in new[] { Standing(20f, 4), Standing(4f, 1) })
            {
                Assert.AreEqual(0f, r.CloseSeconds);
                Assert.AreEqual(0f, r.ClosePairSeconds);
                Assert.AreEqual(0, r.CloseEncounters);
            }
        }

        [Test]
        public void LeavingAndComingBack_IsASecondEncounter()
        {
            const float half = 20f;
            var map = MatchTestKit.OpenMap(half);
            Vector2 near = MatchSim.Spawn(map, 0);
            Vector2 home = MatchSim.Spawn(map, 1);
            // The visitor walks over (about 3.4 s), goes home at 5 s and comes back at 10 s.
            var visitor = MatchTestKit.Policy((v, seat) => MatchIntent.Idle(v.Time < 5f || v.Time >= 10f ? near : home));
            var setup = MatchTestKit.Duel(map, Kit("a"), Kit("b"), MatchTestKit.Stand, visitor, half, 16f);

            var r = MatchSim.Run(setup, 1UL);

            Assert.AreEqual(2, r.CloseEncounters);
            Assert.Greater(r.CloseSeconds, 0f);
            Assert.Less(r.CloseSeconds, r.EndSeconds);
            Assert.AreEqual(r.CloseSeconds, r.ClosePairSeconds, Tolerance, "One pair: both measures agree.");
        }

        [Test]
        public void ShippedKits_PairSecondsCoverCloseSeconds_WhichFitTheMatch()
        {
            var inputs = new OracleInputs
            {
                Map = AssetDatabase.LoadAssetAtPath<OracleMapSO>(OracleMapBaker.AssetPath),
                Abilities = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath),
                Classes = TestAssets.Load<ChickenClassRegistrySO>(TestAssets.ChickenClassRegistryPath),
                Match = TestAssets.Load<MatchConfigSO>(TestAssets.MatchConfigPath),
            };
            var context = MatchContext.From(inputs, OracleMapBaker.ArenaHalf(), OracleMenu.BotArrivalRadius());
            var run = MatchRunner.Run(context, new MatchRunSpec
            {
                Design = MatchDesignKind.Mixed, Replicates = 1, Population = PolicyPopulation.P0, RunSeed = 99UL, Threads = 4, CellLimit = 60,
            });

            Assert.IsTrue(run.Results.Any(r => r.CloseEncounters > 0), "Some match brings two chickens close.");
            foreach (var r in run.Results)
            {
                Assert.GreaterOrEqual(r.ClosePairSeconds, r.CloseSeconds - Tolerance);
                Assert.LessOrEqual(r.CloseSeconds, r.EndSeconds + Tolerance);
                Assert.GreaterOrEqual(r.CloseSeconds, 0f);
            }
        }

        [Test]
        public void Report_AveragesPerMatch_SplitsOutAssassins_AndPrintsIt()
        {
            const float half = 20f;
            var map = MatchTestKit.OpenMap(half);
            var setup = MatchTestKit.Setup(map, new MatchKit[4], FarmOnlyPolicy.Factory, half);
            var kits = new MatchKit[8];
            for (int i = 0; i < kits.Length; i++)
            {
                kits[i] = Kit("kit" + i);
                kits[i].Class = i < 4 ? ChickenClass.Warrior : ChickenClass.Assassin;
                kits[i].Passive = MatchPassive.Identity();
            }
            var context = new MatchContext { Map = map, Nav = setup.Nav, Food = setup.Food, Rules = setup.Rules, Kits = kits, BalanceHash = "synthetic" };
            var mixed = MatchRunner.Run(context, new MatchRunSpec { Design = MatchDesignKind.Mixed, Replicates = 1, RunSeed = 3UL, CellLimit = 2 }, FarmOnlyPolicy.Factory);
            mixed.Cells[0].KitOfSeat = new[] { 0, 1, 2, 3 };
            mixed.Cells[1].KitOfSeat = new[] { 0, 1, 2, 4 };
            mixed.Results[0].EndSeconds = 40f;
            mixed.Results[0].CloseSeconds = 10f;
            mixed.Results[0].ClosePairSeconds = 16f;
            mixed.Results[0].CloseEncounters = 3;
            mixed.Results[1].EndSeconds = 20f;
            mixed.Results[1].CloseSeconds = 2f;
            mixed.Results[1].ClosePairSeconds = 2f;
            mixed.Results[1].CloseEncounters = 1;

            var reference = ScriptableObject.CreateInstance<OracleReferenceSO>();
            try
            {
                var report = MatchReports.Build(context, new[] { mixed }, reference);

                Assert.AreEqual(2, report.Proximity.Matches);
                Assert.AreEqual(6f, report.Proximity.CloseSeconds, Tolerance);
                Assert.AreEqual(9f, report.Proximity.PairSeconds, Tolerance);
                Assert.AreEqual(2f, report.Proximity.Encounters, Tolerance);
                Assert.AreEqual(12f / 60f, report.Proximity.CloseShare, Tolerance);
                Assert.AreEqual(1, report.ProximityNoAssassin.Matches);
                Assert.AreEqual(10f, report.ProximityNoAssassin.CloseSeconds, Tolerance);
                Assert.AreEqual(0.25f, report.ProximityNoAssassin.CloseShare, Tolerance);
                string md = report.ToMarkdown();
                StringAssert.Contains("## Proximity", md);
                Assert.Less(md.IndexOf("## Time to first contact", System.StringComparison.Ordinal), md.IndexOf("## Proximity", System.StringComparison.Ordinal));
                StringAssert.Contains("\"proximityNoAssassin\":{\"closeSeconds\":10", MatchReports.Json(report));
            }
            finally
            {
                Object.DestroyImmediate(reference);
            }
        }
    }
}
