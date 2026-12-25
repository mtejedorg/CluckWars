using System;
using System.Collections.Generic;
using UnityEngine;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// Every <see cref="MapVariantSO"/> a build ships, for the solo lobby's arena picker (Developer Mode, "Map choice" setting). The
    /// assets live under <c>Resources/MapVariants</c> so a player build carries them; the editor Oracle reads the same folder.
    /// </summary>
    public static class MapVariantCatalog
    {
        /// <summary>Folder under <c>Resources</c> the variant assets live in.</summary>
        public const string ResourcesFolder = "MapVariants";

        /// <summary>The variants, ordered by asset name so the picker cycles in a stable order.</summary>
        public static IReadOnlyList<MapVariantSO> All()
        {
            var list = new List<MapVariantSO>(Resources.LoadAll<MapVariantSO>(ResourcesFolder));
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list;
        }

        /// <summary>The variant whose asset name is <paramref name="assetName"/>, or null for a blank or unknown name (the usual arena).</summary>
        public static MapVariantSO Find(string assetName)
        {
            if (string.IsNullOrEmpty(assetName)) return null;
            foreach (var v in All())
                if (string.Equals(v.name, assetName, StringComparison.Ordinal)) return v;
            return null;
        }

        /// <summary>
        /// The asset name that follows <paramref name="current"/> when the picker is tapped: blank (the usual arena) first, then each variant in
        /// order, then blank again. An unknown <paramref name="current"/> counts as blank.
        /// </summary>
        public static string Next(string current, IReadOnlyList<MapVariantSO> variants)
        {
            if (variants == null || variants.Count == 0) return string.Empty;
            if (string.IsNullOrEmpty(current)) return variants[0].name;
            for (int i = 0; i < variants.Count; i++)
                if (string.Equals(variants[i].name, current, StringComparison.Ordinal))
                    return i + 1 < variants.Count ? variants[i + 1].name : string.Empty;
            return string.Empty;
        }
    }
}
