using CluckWars.Gameplay;
using CluckWars.Tests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CluckWars.EditorTools
{
    /// <summary>
    /// Picks the test map variant <c>Game.unity</c>'s <see cref="MapGenerator"/> plays (fun diagnosis H1, Maestro 2026-12-04). Opens the
    /// game scene, sets the slot, saves. Every peer of a match must run a build made with the same choice. "None" restores the shipped
    /// arena; clear it before a release build.
    /// </summary>
    public static class MapVariantMenu
    {
        private const string Root = "Cluck Wars/Map/Test variant/";
        private const string Field = "_testVariant";

        [MenuItem(Root + "None (shipped arena)", priority = 80)]
        private static void None() => Set(null);

        [MenuItem(Root + "Fenced pinwheel + walls", priority = 81)]
        private static void FencedPinwheel() => Set(OracleMapVariants.Folder + "/MapVariant_FencedPinwheel.asset");

        [MenuItem(Root + "Fenced cross", priority = 82)]
        private static void FencedCross() => Set(OracleMapVariants.Folder + "/MapVariant_FencedCross.asset");

        /// <summary>Sets the slot to the variant at <paramref name="assetPath"/> (null clears it) and saves the game scene.</summary>
        public static void Set(string assetPath)
        {
            if (Application.isPlaying)
            {
                Debug.LogError("[MapVariant] Leave Play mode before changing the test variant.");
                return;
            }
            MapVariantSO variant = null;
            if (assetPath != null)
            {
                variant = AssetDatabase.LoadAssetAtPath<MapVariantSO>(assetPath);
                if (variant == null)
                {
                    Debug.LogError($"[MapVariant] No MapVariantSO at {assetPath}: run python -I tools/maps/map_variants.py.");
                    return;
                }
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(TestAssets.GameScenePath, OpenSceneMode.Single);
            var generator = Object.FindFirstObjectByType<MapGenerator>();
            if (generator == null)
            {
                Debug.LogError($"[MapVariant] {TestAssets.GameScenePath} has no MapGenerator.");
                return;
            }
            var so = new SerializedObject(generator);
            so.FindProperty(Field).objectReferenceValue = variant;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(variant != null
                ? $"[MapVariant] Game.unity now plays the test variant '{variant.DisplayName}'. Build every peer from this state; set None before a release."
                : "[MapVariant] Game.unity plays the shipped arena.");
        }
    }
}
