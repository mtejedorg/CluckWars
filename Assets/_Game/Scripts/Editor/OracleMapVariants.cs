using System;
using System.Collections.Generic;
using CluckWars.Balance;
using CluckWars.Gameplay;
using UnityEditor;
using UnityEngine;

namespace CluckWars.EditorTools
{
    /// <summary>
    /// The test map variants (Maestro, 2026-12-04, fun diagnosis H1: more walls to force encounters) as synthetic
    /// <see cref="OracleMapSO"/>s, so the match simulator plays the same geometry the game builds from each <see cref="MapVariantSO"/>.
    /// Each map is the baked one with the variant laid over it: the pinwheel's walls unless the variant hides them, the variant's walls,
    /// its blocks as four edge walls each, and its places when it moves them. Same 13 places in the same order, same clearance and
    /// pile footprints; an outer pile's yaw is the game's (<see cref="PileFootprintShape.RadialLongAxisYaw"/>).
    /// </summary>
    /// <remarks>
    /// The variants live in <see cref="Folder"/> (written by <c>tools/maps/map_variants.py</c>). Maps made here are not assets: the
    /// caller destroys them (<see cref="Release"/>).
    /// </remarks>
    public static class OracleMapVariants
    {
        public const string Folder = "Assets/_Game/Resources/MapVariants";

        public sealed class Variant
        {
            public string Key;
            public string Name;
            public OracleMapSO Map;
            public float ArenaHalf;
        }

        private static readonly List<UnityEngine.Object> Made = new List<UnityEngine.Object>();

        public static void Release()
        {
            foreach (var o in Made) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            Made.Clear();
        }

        /// <summary>Every <see cref="MapVariantSO"/> under <see cref="Folder"/>, by asset path.</summary>
        public static List<MapVariantSO> LoadVariants()
        {
            var list = new List<MapVariantSO>();
            foreach (var guid in AssetDatabase.FindAssets("t:MapVariantSO", new[] { Folder }))
            {
                var v = AssetDatabase.LoadAssetAtPath<MapVariantSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (v != null) list.Add(v);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list;
        }

        /// <summary>The baked map first (the reference), then one map per variant asset.</summary>
        public static List<Variant> All(OracleMapSO shipped, float shippedHalf)
        {
            if (shipped == null) throw new ArgumentNullException(nameof(shipped));
            var list = new List<Variant> { new Variant { Key = "actual", Name = "Actual (molinillo)", Map = shipped, ArenaHalf = shippedHalf } };
            foreach (var v in LoadVariants()) list.Add(From(v, shipped, shippedHalf));
            return list;
        }

        public static Variant From(MapVariantSO variant, OracleMapSO shipped, float arenaHalf)
        {
            var walls = new List<(Vector2 a, Vector2 b)>();
            if (!variant.HidePinwheel)
                for (int i = 0; i < shipped.WallA.Length; i++) walls.Add((shipped.WallA[i], shipped.WallB[i]));
            foreach (var w in variant.Walls ?? Array.Empty<MapVariantWall>())
                if ((w.B - w.A).sqrMagnitude > 1e-6f) walls.Add((w.A, w.B));
            foreach (var b in variant.Blocks ?? Array.Empty<MapVariantBlock>())
            {
                Vector2 min = Vector2.Min(b.Min, b.Max), max = Vector2.Max(b.Min, b.Max);
                var c = new[] { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) };
                for (int i = 0; i < 4; i++) walls.Add((c[i], c[(i + 1) % 4]));
            }

            var places = (OraclePlace[])shipped.Places.Clone();
            if (variant.HasPlaces)
            {
                for (int s = 0; s < OracleMapSO.SeatCount; s++)
                {
                    places[OracleMapSO.BaseIndex(s)].Pos = variant.Bases[s];
                    Place(ref places[OracleMapSO.PersonalIndex(s)], variant.PersonalPiles[s]);
                    Place(ref places[OracleMapSO.ContestedIndex(s)], variant.ContestedPiles[s]);
                }
            }

            string key = variant.name;
            return new Variant
            {
                Key = key, Name = string.IsNullOrEmpty(variant.DisplayName) ? key : variant.DisplayName,
                Map = Build(shipped, places, walls, "variant:" + key, arenaHalf),
                ArenaHalf = arenaHalf,
            };
        }

        private static void Place(ref OraclePlace place, Vector2 pos)
        {
            place.Pos = pos;
            place.Yaw = PileFootprintShape.RadialLongAxisYaw(MapVariantSO.ToWorld(pos));
        }

        /// <summary>The synthetic map: the baked clearances and reach, these places and walls, and leg tables computed like the bake's.</summary>
        private static OracleMapSO Build(OracleMapSO shipped, OraclePlace[] places, List<(Vector2 a, Vector2 b)> walls, string fingerprint, float arenaHalf)
        {
            var map = ScriptableObject.CreateInstance<OracleMapSO>();
            Made.Add(map);
            map.name = fingerprint;
            map.Places = places;
            map.WallA = new Vector2[walls.Count];
            map.WallB = new Vector2[walls.Count];
            for (int i = 0; i < walls.Count; i++) { map.WallA[i] = walls[i].a; map.WallB[i] = walls[i].b; }
            map.WallHalfWidth = shipped.WallHalfWidth;
            map.BaseRadius = shipped.BaseRadius;
            map.CollectReach = shipped.CollectReach;
            map.GoldenFootprint = shipped.GoldenFootprint;
            map.SceneFingerprint = fingerprint;

            int n = OracleMapSO.PlaceCount;
            map.WalkLegs = new float[n * n];
            map.JumpLegs = new float[n * n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    Vector2 a = places[i].Pos, b = places[j].Pos;
                    float path = OraclePaths.ShortestPath(a, b, map.WallA, map.WallB, map.WallHalfWidth, arenaHalf);
                    if (float.IsInfinity(path))
                        throw new InvalidOperationException($"[OracleMapVariants] {fingerprint}: no walkable route between place {i} and place {j}; the walls seal the map.");
                    float rims = MatchGeometry.Rim(map, i, b - a) + MatchGeometry.Rim(map, j, a - b);
                    map.WalkLegs[i * n + j] = Mathf.Max(0f, path - rims);
                    map.JumpLegs[i * n + j] = Mathf.Max(0f, Vector2.Distance(a, b) - rims);
                }
            return map;
        }
    }
}
