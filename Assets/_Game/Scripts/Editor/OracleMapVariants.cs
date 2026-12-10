using System;
using System.Collections.Generic;
using CluckWars.Balance;
using CluckWars.Gameplay;
using UnityEngine;

namespace CluckWars.EditorTools
{
    /// <summary>
    /// Map variants for the fun diagnosis (Maestro, 2026-12-04, H1: more walls to force encounters), built as synthetic
    /// <see cref="OracleMapSO"/>s so the match simulator can play them before anything is built in a scene. Each variant is the
    /// baked map plus extra wall segments, or a new outline, with the same 13 places in the same order and the same pile footprints.
    /// </summary>
    /// <remarks>
    /// The sketches Maestro picked from are the "Híbridos de mapa" page (variants 3, 4 and 6). Chosen on 2026-12-04: variant 4 as drawn
    /// (fenced pinwheel plus cover walls), and variant 3 (fence plus funnels) on variant 6's shape (cross with a central square).
    /// Every wall is a segment with the baked map's clearance (<see cref="OracleMapSO.WallHalfWidth"/>); a thick block in a sketch is its
    /// centre line here. Maps made here are not assets: the caller destroys them (<see cref="Release"/>).
    /// </remarks>
    public static class OracleMapVariants
    {
        public sealed class Variant
        {
            public string Key;
            public string Name;
            public OracleMapSO Map;
            public float ArenaHalf;
        }

        // ---- Shared numbers (metres) --------------------------------------------------------------------------------------------
        private const float FenceRadius = 8f;
        private const float GateWidth = 4f;
        private const int FenceChordsPerArc = 2;
        private const float FunnelMouth = 6.5f;
        private const float FunnelWallOffset = FunnelMouth * 0.5f + 1f;   // centre line of a 2 m thick side wall

        // Square (variant 4): funnels round the contested piles on the axes, open toward the centre, closed at the rim.
        private const float SquareHalf = 25.65f;
        private const float SquareFunnelInner = 15.75f;

        // Cross with a central square (variant 3 on 6's shape): arms 18 m wide out to 27 m, a 36 m square in the middle.
        private const float CrossArmHalfWidth = 9f;
        private const float CrossArmLength = 27f;
        private const float CrossSquareHalf = 18f;
        private const float CrossBaseDistance = 24.5f;
        private const float CrossPersonalDistance = 18f;
        private const float CrossContestedRadius = 16f;
        private const float CrossFunnelDepth = 6f;

        private static readonly List<UnityEngine.Object> Made = new List<UnityEngine.Object>();

        public static void Release()
        {
            foreach (var o in Made) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            Made.Clear();
        }

        /// <summary>The baked map first (the reference), then the variants.</summary>
        public static List<Variant> All(OracleMapSO shipped, float shippedHalf)
        {
            if (shipped == null) throw new ArgumentNullException(nameof(shipped));
            return new List<Variant>
            {
                new Variant { Key = "actual", Name = "Actual (molinillo)", Map = shipped, ArenaHalf = shippedHalf },
                FencedPinwheelWithWalls(shipped, shippedHalf),
                FencedCross(shipped),
            };
        }

        // ---- Variant 4: fenced pinwheel + walls --------------------------------------------------------------------------------

        private static Variant FencedPinwheelWithWalls(OracleMapSO shipped, float half)
        {
            var walls = new List<(Vector2 a, Vector2 b)>();
            for (int i = 0; i < shipped.WallA.Length; i++) walls.Add((shipped.WallA[i], shipped.WallB[i]));
            // The fence: gates face the contested piles on the axes.
            walls.AddRange(Fence(FenceRadius, GateWidth, new[] { 0f, 90f, 180f, 270f }));
            for (int k = 0; k < 4; k++)
            {
                float deg = 90f * k;
                // Funnel side walls run from the mouth to the rim, so there is no back door along the edge.
                foreach (float side in new[] { FunnelWallOffset, -FunnelWallOffset })
                    walls.Add((Rotate(new Vector2(SquareFunnelInner, side), deg), Rotate(new Vector2(SquareHalf, side), deg)));
                // Cover: one wall across each base's lane to the centre and two posts by the pinwheel arms (the sketch's positions, a first try).
                walls.Add(Piece(12.5f, 45f + deg, 135f + deg, 2.0f));
                walls.Add(Piece(19f, 31f + deg, 121f + deg, 1.2f));
                walls.Add(Piece(19f, 59f + deg, 149f + deg, 1.2f));
            }
            var places = (OraclePlace[])shipped.Places.Clone();
            return new Variant
            {
                Key = "cercado-muros", Name = "Molinillo cercado + muros",
                Map = Build(shipped, places, walls, "variant:cercado-muros", half),
                ArenaHalf = half,
            };
        }

        // ---- Variant 3 on variant 6's shape: fenced cross ----------------------------------------------------------------------

        private static Variant FencedCross(OracleMapSO shipped)
        {
            var walls = new List<(Vector2 a, Vector2 b)>();
            var outline = CrossOutline();
            for (int i = 0; i < outline.Count; i++) walls.Add((outline[i], outline[(i + 1) % outline.Count]));

            // Seat s's arm points at 90 + 90 s degrees (seat 0 up, counter-clockwise like the baked corners); contested edge e sits on the
            // diagonal between seat e and seat e + 1, at 135 + 90 e degrees, in the corner of the central square.
            var gates = new float[4];
            for (int e = 0; e < 4; e++) gates[e] = 135f + 90f * e;
            walls.AddRange(Fence(FenceRadius, GateWidth, gates));
            foreach (float deg in gates)
            {
                float inner = CrossContestedRadius - CrossFunnelDepth * 0.5f, outer = CrossContestedRadius + CrossFunnelDepth * 0.5f;
                foreach (float side in new[] { FunnelWallOffset, -FunnelWallOffset })
                    walls.Add((Rotate(new Vector2(inner, side), deg), Rotate(new Vector2(outer, side), deg)));
                walls.Add((Rotate(new Vector2(outer + 1f, FunnelWallOffset + 1f), deg), Rotate(new Vector2(outer + 1f, -FunnelWallOffset - 1f), deg)));
            }

            var places = new OraclePlace[OracleMapSO.PlaceCount];
            places[OracleMapSO.CentreIndex] = shipped.Places[OracleMapSO.CentreIndex];
            for (int s = 0; s < OracleMapSO.SeatCount; s++)
            {
                float arm = 90f + 90f * s;
                var personal = shipped.Places[OracleMapSO.PersonalIndex(s)];
                personal.Pos = Polar(CrossPersonalDistance, arm);
                personal.Yaw = Wrap(personal.Yaw - 45f);   // the baked oval turned with its seat (+45 degrees counter-clockwise)
                places[OracleMapSO.PersonalIndex(s)] = personal;

                var contested = shipped.Places[OracleMapSO.ContestedIndex(s)];
                contested.Pos = Polar(CrossContestedRadius, gates[s]);
                contested.Yaw = Wrap(contested.Yaw - 45f);
                places[OracleMapSO.ContestedIndex(s)] = contested;

                var home = shipped.Places[OracleMapSO.BaseIndex(s)];
                home.Pos = Polar(CrossBaseDistance, arm);
                places[OracleMapSO.BaseIndex(s)] = home;
            }

            float half = PinwheelLayout.ArenaClampLimit(CrossArmLength);
            return new Variant
            {
                Key = "cruz-cercada", Name = "Cruz cercada",
                Map = Build(shipped, places, walls, "variant:cruz-cercada", half),
                ArenaHalf = half,
            };
        }

        /// <summary>The cross's outline, counter-clockwise from the top arm's right corner.</summary>
        private static List<Vector2> CrossOutline()
        {
            float w = CrossArmHalfWidth, l = CrossArmLength, q = CrossSquareHalf;
            var quarter = new[] { new Vector2(w, l), new Vector2(-w, l), new Vector2(-w, q), new Vector2(-q, q), new Vector2(-q, w) };
            var pts = new List<Vector2>();
            for (int k = 0; k < 4; k++)
                foreach (var p in quarter) pts.Add(Rotate(p, 90f * k));
            return pts;
        }

        // ---- Geometry helpers --------------------------------------------------------------------------------------------------

        /// <summary>A ring of chords at <paramref name="radius"/> with a gate <paramref name="gate"/> metres wide centred on each angle.</summary>
        private static IEnumerable<(Vector2, Vector2)> Fence(float radius, float gate, float[] gateDegrees)
        {
            float halfGate = gate * 0.5f / radius * Mathf.Rad2Deg;
            var sorted = (float[])gateDegrees.Clone();
            Array.Sort(sorted);
            for (int i = 0; i < sorted.Length; i++)
            {
                float from = sorted[i] + halfGate;
                float to = (i + 1 < sorted.Length ? sorted[i + 1] : sorted[0] + 360f) - halfGate;
                for (int c = 0; c < FenceChordsPerArc; c++)
                {
                    float a0 = Mathf.Lerp(from, to, c / (float)FenceChordsPerArc);
                    float a1 = Mathf.Lerp(from, to, (c + 1) / (float)FenceChordsPerArc);
                    yield return (Polar(radius, a0), Polar(radius, a1));
                }
            }
        }

        /// <summary>A short wall centred at (<paramref name="r"/>, <paramref name="deg"/>), lying along <paramref name="alongDeg"/>, <paramref name="halfLength"/> each way.</summary>
        private static (Vector2, Vector2) Piece(float r, float deg, float alongDeg, float halfLength)
        {
            var c = Polar(r, deg);
            var t = Polar(halfLength, alongDeg);
            return (c - t, c + t);
        }

        private static Vector2 Polar(float r, float deg) => new Vector2(r * Mathf.Cos(deg * Mathf.Deg2Rad), r * Mathf.Sin(deg * Mathf.Deg2Rad));

        private static Vector2 Rotate(Vector2 v, float deg)
        {
            float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static float Wrap(float deg) => Mathf.Repeat(deg, 360f);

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
