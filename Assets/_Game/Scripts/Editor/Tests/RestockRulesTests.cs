using System.Linq;
using CluckWars.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>The Restock comeback event refills the shared piles only, the centre by more (BL-343). Amounts are the shipped config's.</summary>
    public sealed class RestockRulesTests
    {
        private static MatchConfigSO Config => TestAssets.Load<MatchConfigSO>(TestAssets.MatchConfigPath);

        [Test]
        public void SharedPilesGetFood_TheCentreMore_PersonalNothing()
        {
            var cfg = Config;
            float centre = RestockRules.AmountFor(true, false, cfg.RestockContestedFood, cfg.RestockCentreFood);
            float contested = RestockRules.AmountFor(false, false, cfg.RestockContestedFood, cfg.RestockCentreFood);

            Assert.AreEqual(cfg.RestockCentreFood, centre);
            Assert.AreEqual(cfg.RestockContestedFood, contested);
            Assert.Greater(centre, contested);
            Assert.Greater(contested, 0f);
            Assert.AreEqual(0f, RestockRules.AmountFor(false, true, cfg.RestockContestedFood, cfg.RestockCentreFood));
        }

        [Test]
        public void ThePersonalPiles_AreTheOnesNearestEachBase_OnTheShippedMap()
        {
            var places = TestAssets.Load<CluckWars.Balance.OracleMapSO>(CluckWars.EditorTools.OracleMapBaker.AssetPath).Places;
            var piles = places.Where(p => p.Kind != CluckWars.Balance.OraclePlaceKind.Base).ToArray();
            var positions = piles.Select(p => new Vector3(p.Pos.x, 0f, p.Pos.y)).ToArray();
            var candidates = piles.Select(p => p.Kind != CluckWars.Balance.OraclePlaceKind.Centre).ToArray();
            var bases = places.Where(p => p.Kind == CluckWars.Balance.OraclePlaceKind.Base).Select(p => new Vector3(p.Pos.x, 0f, p.Pos.y)).ToArray();
            var personal = new bool[piles.Length];

            RestockRules.MarkPersonal(positions, candidates, bases, personal);

            for (int i = 0; i < piles.Length; i++)
                Assert.AreEqual(piles[i].Kind == CluckWars.Balance.OraclePlaceKind.Personal, personal[i], $"pile {i} ({piles[i].Kind})");
        }

        [Test]
        public void TheGame_AppliesTheRule()
        {
            // RestockPiles needs a live runner, so this guards the wiring in the source.
            var src = System.IO.File.ReadAllText("Assets/_Game/Scripts/Gameplay/GameManager.cs");
            StringAssert.Contains("RestockRules.MarkPersonal(", src);
            StringAssert.Contains("RestockRules.AmountFor(p.IsCentre, personal[i], _config.RestockContestedFood, _config.RestockCentreFood)", src);
        }
    }
}
