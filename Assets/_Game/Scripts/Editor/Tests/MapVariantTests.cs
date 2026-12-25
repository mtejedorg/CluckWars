using System.Collections.Generic;
using System.IO;
using CluckWars.EditorTools;
using CluckWars.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>
    /// The test map variants (fun diagnosis H1, Maestro 2026-12-04): the assets exist and are fair (every seat gets a turned copy of
    /// seat 0's arena), the wall box maths, and the guard that the shipped game scene plays no test variant.
    /// </summary>
    public sealed class MapVariantTests
    {
        private const float Eps = 0.01f;

        private static IEnumerable<MapVariantSO> Variants() => OracleMapVariants.LoadVariants();

        private static Vector2 Turn(Vector2 p) => new Vector2(-p.y, p.x);   // seat i -> seat i + 1: (x, z) -> (-z, x)

        [Test]
        public void BothVariants_Exist()
        {
            var names = new List<string>();
            foreach (var v in Variants()) names.Add(v.name);
            CollectionAssert.IsSupersetOf(names, new[] { "MapVariant_FencedCross", "MapVariant_FencedPinwheel" });
        }

        [Test]
        public void EveryWallAndBlock_HasItsQuarterTurn_SoTheSeatsAreFair()
        {
            foreach (var v in Variants())
            {
                foreach (var w in v.Walls)
                {
                    Vector2 a = Turn(w.A), b = Turn(w.B);
                    bool found = false;
                    foreach (var o in v.Walls)
                        if ((Near(o.A, a) && Near(o.B, b)) || (Near(o.A, b) && Near(o.B, a))) { found = true; break; }
                    Assert.IsTrue(found, $"{v.name}: wall {w.A}-{w.B} has no quarter-turned twin");
                }
                foreach (var k in v.Blocks)
                {
                    Vector2 a = Turn(k.Min), b = Turn(k.Max);
                    Vector2 min = Vector2.Min(a, b), max = Vector2.Max(a, b);
                    bool found = false;
                    foreach (var o in v.Blocks)
                        if (Near(Vector2.Min(o.Min, o.Max), min) && Near(Vector2.Max(o.Min, o.Max), max)) { found = true; break; }
                    Assert.IsTrue(found, $"{v.name}: block {k.Min}-{k.Max} has no quarter-turned twin");
                }
            }
        }

        [Test]
        public void MovedPlaces_TurnWithTheSeat_AndStayOnTheFloor()
        {
            foreach (var v in Variants())
            {
                if (!v.OverridePlaces) continue;
                Assert.IsTrue(v.HasPlaces, $"{v.name}: the place override is on but an array is not one per seat");
                for (int s = 0; s < MapVariantSO.Seats; s++)
                {
                    int n = (s + 1) % MapVariantSO.Seats;
                    Assert.IsTrue(Near(Turn(v.Bases[s]), v.Bases[n]), $"{v.name}: base {n} is not base {s} turned");
                    Assert.IsTrue(Near(Turn(v.PersonalPiles[s]), v.PersonalPiles[n]), $"{v.name}: personal pile {n} is not pile {s} turned");
                    Assert.IsTrue(Near(Turn(v.ContestedPiles[s]), v.ContestedPiles[n]), $"{v.name}: contested pile {n} is not pile {s} turned");
                    foreach (var p in new[] { v.Bases[s], v.PersonalPiles[s], v.ContestedPiles[s] })
                    {
                        Assert.Less(Mathf.Abs(p.x), 25.65f, $"{v.name}: {p} is off the floor");
                        Assert.Less(Mathf.Abs(p.y), 25.65f, $"{v.name}: {p} is off the floor");
                        foreach (var k in v.Blocks)
                        {
                            Vector2 min = Vector2.Min(k.Min, k.Max), max = Vector2.Max(k.Min, k.Max);
                            bool inside = p.x > min.x && p.x < max.x && p.y > min.y && p.y < max.y;
                            Assert.IsFalse(inside, $"{v.name}: {p} is inside a solid block");
                        }
                    }
                }
            }
        }

        [Test]
        public void WallBox_SpansTheSegment_AtTheThicknessAndHeight()
        {
            var (centre, size, yaw) = MapVariantBuilder.WallBox(new MapVariantWall { A = new Vector2(1f, 1f), B = new Vector2(1f, 5f) }, 0.7f, 1.4f);
            Assert.AreEqual(new Vector3(1f, 0.7f, 3f), centre);
            Assert.AreEqual(4f, size.x, 1e-4f);
            Assert.AreEqual(1.4f, size.y, 1e-4f);
            Assert.AreEqual(0.7f, size.z, 1e-4f);
            // A cube's local X turned by the yaw must run along the segment (+Z here).
            var along = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Assert.AreEqual(1f, Mathf.Abs(along.z), 1e-4f);
        }

        [Test]
        public void ThePinwheelPrefixes_MatchTheBakedNames_AndNotTheFence()
        {
            Assert.IsTrue(MapVariantBuilder.MatchesPrefix("InnerWall_3"));
            Assert.IsTrue(MapVariantBuilder.MatchesPrefix("Terrain_Standard_5"));
            Assert.IsTrue(MapVariantBuilder.MatchesPrefix("PileZone_Contested_1"));
            Assert.IsFalse(MapVariantBuilder.MatchesPrefix("Wall_N_0"), "the boundary fence stays");
            Assert.IsFalse(MapVariantBuilder.MatchesPrefix("GeneratedMapGeometry"));
        }

        /// <summary>A test variant left in the game scene would ship a test arena. Clear it with Cluck Wars/Map/Test variant/None.</summary>
        [Test]
        public void TheShippedGameScene_PlaysNoTestVariant()
        {
            string scene = File.ReadAllText(TestAssets.GameScenePath);
            int at = scene.IndexOf("_testVariant:", System.StringComparison.Ordinal);
            if (at < 0) return;   // never serialized: the default, null
            int end = scene.IndexOf('\n', at);
            string line = scene.Substring(at, (end < 0 ? scene.Length : end) - at);
            StringAssert.Contains("{fileID: 0}", line, "Game.unity plays a test map variant: set Cluck Wars/Map/Test variant/None before merging or building a release");
        }

        /// <summary>The room tag file belongs to a variant build only: with no variant in the game scene it must not exist.</summary>
        [Test]
        public void TheShippedBuild_CarriesNoVariantRoomTag()
        {
            string scene = File.ReadAllText(TestAssets.GameScenePath);
            int at = scene.IndexOf("_testVariant:", System.StringComparison.Ordinal);
            bool none = at < 0 || scene.Substring(at, scene.IndexOf((char)10, at) - at).Contains("{fileID: 0}");
            if (none)
                Assert.IsFalse(File.Exists("Assets/_Game/Resources/" + CluckWars.Networking.NetworkProtocol.VariantTagResource + ".txt"),
                    "a leftover Resources/TestMapVariant.txt would split release builds from each other: set Cluck Wars/Map/Test variant/None");
        }

        [Test]
        public void AVariantTag_JoinsThePhotonAppVersion_AndNoTagLeavesItAlone()
        {
            Assert.AreEqual(CluckWars.Networking.NetworkProtocol.AppVersion, CluckWars.Networking.NetworkProtocol.AppVersionFor(null));
            Assert.AreEqual(CluckWars.Networking.NetworkProtocol.AppVersion, CluckWars.Networking.NetworkProtocol.AppVersionFor("  "));
            Assert.AreEqual(CluckWars.Networking.NetworkProtocol.AppVersion + "-FencedCross", CluckWars.Networking.NetworkProtocol.AppVersionFor("FencedCross"));
        }

        [Test]
        public void TheBaseDressing_IsHiddenOnlyByName_AndTheNewDressingPrefixesMatch()
        {
            Assert.IsTrue(MapVariantBuilder.IsBaseDressing("Base2_Coop"));
            Assert.IsTrue(MapVariantBuilder.IsBaseDressing("Base0_Barrel"));
            Assert.IsFalse(MapVariantBuilder.IsBaseDressing("BaseZone"));
            Assert.IsFalse(MapVariantBuilder.IsBaseDressing("Base1_Floor"));
            Assert.IsTrue(MapVariantBuilder.MatchesPrefix("InnerProp_7"));
            Assert.IsTrue(MapVariantBuilder.MatchesPrefix("Dress_milk"));
            Assert.IsTrue(MapVariantBuilder.MatchesPrefix("Mud_2"));
        }

        private static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < Eps * Eps;
    }
}
