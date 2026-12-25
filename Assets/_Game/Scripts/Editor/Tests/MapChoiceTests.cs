using System.Collections.Generic;
using CluckWars.Gameplay;
using CluckWars.Services;
using CluckWars.Settings;
using NUnit.Framework;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>
    /// The solo lobby's arena picker (Dev Mode "Map choice", Maestro 2026-12-25): the cycle order, the catalogue that ships with a build,
    /// and the defaults that keep every normal match on the usual arena.
    /// </summary>
    public sealed class MapChoiceTests
    {
        private static MapVariantSO Named(string name)
        {
            var v = ScriptableObject.CreateInstance<MapVariantSO>();
            v.name = name;
            return v;
        }

        [Test]
        public void Next_CyclesUsualThenEachVariantThenUsual()
        {
            var a = Named("A"); var b = Named("B");
            try
            {
                var list = new List<MapVariantSO> { a, b };
                Assert.AreEqual("A", MapVariantCatalog.Next("", list));
                Assert.AreEqual("A", MapVariantCatalog.Next(null, list));
                Assert.AreEqual("B", MapVariantCatalog.Next("A", list));
                Assert.AreEqual("", MapVariantCatalog.Next("B", list), "after the last variant the usual arena comes back");
                Assert.AreEqual("", MapVariantCatalog.Next("gone", list), "an unknown name counts as the usual arena");
                Assert.AreEqual("", MapVariantCatalog.Next("A", new List<MapVariantSO>()), "no variants: stay on the usual arena");
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        [Test]
        public void TheCatalogue_ShipsEveryVariantAsset_AndFindsThemByName()
        {
            var all = MapVariantCatalog.All();
            var names = new List<string>();
            foreach (var v in all) names.Add(v.name);
            CollectionAssert.IsSupersetOf(names, new[] { "MapVariant_FencedCross", "MapVariant_FencedPinwheel" });
            Assert.IsNotNull(MapVariantCatalog.Find("MapVariant_FencedCross"));
            Assert.IsNull(MapVariantCatalog.Find(""), "blank is the usual arena");
            Assert.IsNull(MapVariantCatalog.Find("NoSuchMap"));
        }

        [Test]
        public void ByDefault_NoArenaIsPicked_AndMapChoiceIsOff()
        {
            Assert.AreEqual(string.Empty, new SessionSelectionService().MapVariantName);
            bool had = PlayerPrefs.HasKey(PlayerPreferences.MapChoiceKey);
            int saved = PlayerPrefs.GetInt(PlayerPreferences.MapChoiceKey, 0);
            try
            {
                PlayerPrefs.DeleteKey(PlayerPreferences.MapChoiceKey);
                PlayerPreferences.ResetCache();
                Assert.IsFalse(PlayerPreferences.MapChoiceEnabled);
            }
            finally
            {
                if (had) PlayerPrefs.SetInt(PlayerPreferences.MapChoiceKey, saved);
                else PlayerPrefs.DeleteKey(PlayerPreferences.MapChoiceKey);
                PlayerPreferences.ResetCache();
            }
        }
    }
}
