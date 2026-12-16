using System.Collections.Generic;
using CluckWars.Logging;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// Builds a <see cref="MapVariantSO"/> test arena over the baked map: switches off what the variant replaces, adds its walls and
    /// blocks as tinted boxes, and rebuilds the NavMesh so the bots path round them. Local geometry, identical on every peer (the
    /// variant is a build-time choice, so every peer of one build holds the same asset); nothing here is networked.
    /// </summary>
    public static class MapVariantBuilder
    {
        private const string Source = "MapVariant";

        /// <summary>
        /// Names (prefixes) of the baked Map scene objects a variant with <see cref="MapVariantSO.HidePinwheel"/> switches off: the
        /// pinwheel's wall art and colliders, the pile and base floor marks, the dirt paths, the scatter cover and the dressing that
        /// rides the arms or stands in the open arena (<c>InnerProp_*</c>, <c>Dress_*</c>, <c>Mud_*</c>).
        /// </summary>
        public static readonly string[] PinwheelPrefixes =
            { "InnerWall_", "Terrain_", "PileZone_", "BaseZone", "DirtPaths", "Crate_", "CoverVisual", "InnerProp_", "Dress_", "Mud_" };

        /// <summary>
        /// A variant that moves the bases (<see cref="MapVariantSO.HasPlaces"/>) also switches off the shipped corner dressing
        /// (<c>Base{i}_Coop</c>, <c>_Nest</c>, <c>_Barrel</c>): it stands on the old corners, which a shaped arena fills with solid blocks. A
        /// variant that keeps the bases keeps this dressing.
        /// </summary>
        public static bool IsBaseDressing(string name)
        {
            if (string.IsNullOrEmpty(name) || !name.StartsWith("Base", System.StringComparison.Ordinal)) return false;
            int us = name.IndexOf('_');
            if (us <= 4) return false;
            for (int i = 4; i < us; i++) if (!char.IsDigit(name[i])) return false;
            string kind = name.Substring(us + 1);
            return kind == "Coop" || kind == "Nest" || kind == "Barrel";
        }

        /// <summary>World-space box (centre, size, yaw in degrees about Y) of a wall at height <paramref name="height"/>.</summary>
        public static (Vector3 centre, Vector3 size, float yaw) WallBox(in MapVariantWall wall, float thickness, float height)
        {
            Vector2 delta = wall.B - wall.A;
            Vector2 mid = wall.A + delta * 0.5f;
            float yaw = -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            return (new Vector3(mid.x, height * 0.5f, mid.y), new Vector3(delta.magnitude, height, thickness), yaw);
        }

        /// <summary>World-space box (centre, size) of a block.</summary>
        public static (Vector3 centre, Vector3 size) BlockBox(in MapVariantBlock block, float height)
        {
            Vector2 min = Vector2.Min(block.Min, block.Max), max = Vector2.Max(block.Min, block.Max);
            Vector2 mid = (min + max) * 0.5f, size = max - min;
            return (new Vector3(mid.x, height * 0.5f, mid.y), new Vector3(size.x, height, size.y));
        }

        /// <summary>
        /// Switches off every object of <paramref name="scene"/> whose name starts with one of <see cref="PinwheelPrefixes"/> (and, with
        /// <paramref name="hideBaseDressing"/>, the corner base dressing); returns how many.
        /// </summary>
        public static int HideBakedPinwheel(Scene scene, bool hideBaseDressing = false)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;
            int hidden = 0;
            var stack = new Stack<Transform>();
            foreach (var root in scene.GetRootGameObjects()) stack.Push(root.transform);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                if (MatchesPrefix(t.name) || (hideBaseDressing && IsBaseDressing(t.name)))
                {
                    if (t.gameObject.activeSelf)
                    {
                        t.gameObject.SetActive(false);
                        hidden++;
                    }
                    continue;   // its children go with it
                }
                for (int i = 0; i < t.childCount; i++) stack.Push(t.GetChild(i));
            }
            return hidden;
        }

        public static bool MatchesPrefix(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var p in PinwheelPrefixes)
                if (name.StartsWith(p, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Builds the variant's walls and blocks under <paramref name="root"/>, rendered with <paramref name="material"/>; returns the count.</summary>
        public static int BuildGeometry(MapVariantSO variant, Transform root, Material material)
        {
            int built = 0;
            var walls = variant.Walls ?? System.Array.Empty<MapVariantWall>();
            for (int i = 0; i < walls.Length; i++)
            {
                if ((walls[i].B - walls[i].A).sqrMagnitude < 1e-6f) continue;
                var (centre, size, yaw) = WallBox(walls[i], variant.WallThickness, variant.Height);
                var go = Box($"Variant_Wall_{i}", root, centre, size, yaw, material);
                go.AddComponent<TerrainObstacle>().SetClass(ObstacleClass.Standard);
                built++;
            }
            var blocks = variant.Blocks ?? System.Array.Empty<MapVariantBlock>();
            for (int i = 0; i < blocks.Length; i++)
            {
                var (centre, size) = BlockBox(blocks[i], variant.Height);
                if (size.x < 1e-3f || size.z < 1e-3f) continue;
                // Tall: only Blink answers it, and no landing point exists inside it, so the space it fills stays out of reach.
                var go = Box($"Variant_Block_{i}", root, centre, size, 0f, material);
                go.AddComponent<TerrainObstacle>().SetClass(ObstacleClass.Tall);
                built++;
            }
            return built;
        }

        private static GameObject Box(string name, Transform root, Vector3 centre, Vector3 size, float yaw, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, worldPositionStays: false);
            go.transform.localPosition = centre;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (material != null) mr.sharedMaterial = material;
            }
            return go;
        }

        /// <summary>
        /// Re-bakes the NavMesh the way the shipped bake does (<c>MapSceneBaker</c>): the Map scene's own <see cref="NavMeshSurface"/> over its
        /// children, with <paramref name="root"/> (the variant geometry) parented under it and the switched-off objects already inactive, so
        /// they are not collected. Without a baked surface (the runtime-generated arena) the surface on <paramref name="fallbackHost"/> is
        /// used, whose children already include <paramref name="root"/>. Returns the triangle count (0 is a failed bake).
        /// </summary>
        public static int RebuildNavMesh(Scene bakedMap, Transform root, GameObject fallbackHost)
        {
            NavMeshSurface surface = null;
            if (bakedMap.IsValid() && bakedMap.isLoaded)
                foreach (var go in bakedMap.GetRootGameObjects())
                {
                    surface = go.GetComponentInChildren<NavMeshSurface>(true);
                    if (surface != null) break;
                }
            if (surface != null)
            {
                root.SetParent(surface.transform, worldPositionStays: false);
                root.localPosition = Vector3.zero;
                root.localRotation = Quaternion.identity;
            }
            else
            {
                surface = fallbackHost.GetComponent<NavMeshSurface>();
                if (surface == null) surface = fallbackHost.AddComponent<NavMeshSurface>();
            }
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            return NavMesh.CalculateTriangulation().indices.Length / 3;
        }

        /// <summary>The whole application: hide, build, re-bake, and one log line. Safe to call once per load of the map.</summary>
        public static void Apply(MapVariantSO variant, Scene bakedMap, Transform root, GameObject navHost, Material material, ILogService log)
        {
            if (variant == null) return;
            int hidden = variant.HidePinwheel ? HideBakedPinwheel(bakedMap, hideBaseDressing: variant.HasPlaces) : 0;
            int built = BuildGeometry(variant, root, material);
            int triangles = RebuildNavMesh(bakedMap, root, navHost);
            if (triangles <= 0) log?.Error(Source, $"Map variant '{variant.DisplayName}': the NavMesh re-bake produced 0 triangles; bots will not path.");
            log?.Warn(Source, $"TEST MAP VARIANT '{variant.DisplayName}' is active: {built} walls/blocks built, {hidden} baked objects switched off, " +
                              $"places {(variant.HasPlaces ? "moved" : "as shipped")}, NavMesh re-baked ({triangles} triangles). Clear MapGenerator's test variant before a release build.");
        }
    }
}
