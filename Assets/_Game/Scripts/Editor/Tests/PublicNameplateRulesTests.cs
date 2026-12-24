using System.Collections.Generic;
using System.Linq;
using CluckWars.Gameplay;
using CluckWars.Progression;
using CluckWars.UI;
using NUnit.Framework;
using UnityEditor;

namespace CluckWars.Tests
{
    /// <summary>
    /// D5b: a nameplate crosses the network as plain strings, so the receiver shows a name only when its own generator
    /// could have made it. These tests pin that rule over the whole name space, not a sample, and pin that every title key
    /// fits the wire format.
    /// </summary>
    public sealed class PublicNameplateRulesTests
    {
        [Test]
        public void EveryGeneratedPair_IsShowable_WithAnyDiscriminator()
        {
            int checkedNames = 0;
            foreach (string adjective in NameGenerator.Adjectives)
            {
                foreach (string noun in NameGenerator.Nouns)
                {
                    foreach (string digits in new[] { "0000", "0001", "2213", "9999" })
                    {
                        string name = adjective + noun + "#" + digits;
                        Assert.IsTrue(PublicNameplateRules.IsShowableName(name), $"'{name}' is a generated name and must be showable.");
                        Assert.LessOrEqual(name.Length, ProfileEvent.MaxNameLength, name);
                        checkedNames++;
                    }
                }
            }
            Assert.AreEqual(NameGenerator.Combinations * 4, checkedNames, "the sweep covered every adjective and noun pair");
        }

        [Test]
        public void EveryNameTheGeneratorMakes_IsShowable()
        {
            var random = new System.Random(20261130);
            for (int i = 0; i < 2000; i++)
            {
                string name = NameGenerator.Next(random);
                Assert.IsTrue(PublicNameplateRules.IsShowableName(name), name);
                Assert.IsTrue(NameGenerator.IsGenerated(name), name);
            }
        }

        private static IEnumerable<string> Refused()
        {
            string good = NameGenerator.Adjectives[0] + NameGenerator.Nouns[0];
            yield return null;
            yield return string.Empty;
            yield return " ";
            yield return good;                                          // no number
            yield return good + "#";                                    // no digits
            yield return good + "#123";                                 // three digits
            yield return good + "#12345";                               // five digits
            yield return good + "#12a4";                                // a letter in the number
            yield return good + "#-123";                                // a sign
            yield return good + "#１２３４";            // full-width digits
            yield return good + "#١٢٣٤";            // Arabic-Indic digits
            yield return good + " #1234";                               // space before the hash
            yield return good + "#1234 ";                               // trailing space
            yield return good + "#1234\n";                              // trailing newline
            yield return "Amber " + NameGenerator.Nouns[0] + "#1234";   // a space between the words
            yield return NameGenerator.Adjectives[0] + "#1234";         // adjective only
            yield return NameGenerator.Nouns[0] + "#1234";              // noun only
            yield return "#1234";
            yield return "Foo" + NameGenerator.Nouns[0] + "#1234";      // unknown adjective
            yield return NameGenerator.Adjectives[0] + "Foo#1234";      // unknown noun
            yield return NameGenerator.Nouns[0] + NameGenerator.Adjectives[0] + "#1234"; // the words in the wrong order
            yield return good.ToLowerInvariant() + "#1234";             // wrong case
            yield return good.ToUpperInvariant() + "#1234";
            yield return "Ambér" + NameGenerator.Nouns[0] + "#1234"; // non-ASCII letter
            yield return "<b>" + good + "</b>#1234";                    // markup
            yield return good + "#1234#1234";
            yield return "Amber\0Bantam#1234";
            yield return new string('A', 30) + "#1234";                 // over 24 characters
            yield return good + new string('x', 40) + "#1234";
            yield return "Guest";                                       // a plain name a modified client might send
            yield return "P1";
        }

        [Test]
        public void StringsThatAreNotAGeneratedName_AreNeverShowable()
        {
            foreach (string name in Refused())
            {
                Assert.IsFalse(PublicNameplateRules.IsShowableName(name), $"'{name}' must not be showable.");
                Assert.IsFalse(NameGenerator.IsGenerated(name), $"'{name}' must not count as generated.");
            }
        }

        [Test]
        public void TheRule_IsExactlyTheGeneratorsOwn_NoLooserAndNoStricter()
        {
            // The UI-facing rule delegates, so a word list change moves both together.
            foreach (string name in Refused().Concat(new[] { "AmberBantam#0000", "SwiftBeak#2213" }))
                Assert.AreEqual(NameGenerator.IsGenerated(name), PublicNameplateRules.IsShowableName(name), name ?? "null");
        }

        [Test]
        public void TheLongestAllowedName_FitsTheNetworkedPlate()
        {
            Assert.LessOrEqual(ProfileEvent.MaxNameLength, ChickenController.PlateCapacity,
                "a name the profile accepts must fit the plate's NetworkString<_32>, or StampPlate would refuse it and the chicken would carry no nameplate");
        }

        // ---- Titles travel as keys, and a key fits NetworkString<_32> ----------------------------------------------

        [Test]
        public void EveryShippedRecordKey_FitsTheWireFormat()
        {
            Assert.AreEqual(32, ChickenController.PlateCapacity, "PlateCapacity is the capacity of NetworkString<_32>");

            string[] guids = AssetDatabase.FindAssets("t:RecordDefinitionSO", new[] { "Assets/_Game/Data/Progression/Records" });
            Assert.IsNotEmpty(guids, "no record assets were found; the folder moved and this check went blind");
            foreach (string guid in guids)
            {
                var record = AssetDatabase.LoadAssetAtPath<RecordDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(record);
                AssertFitsTheWire(record.Key, AssetDatabase.GUIDToAssetPath(guid));
            }

            foreach (string key in ProgressionText.ContentKeys.Where(k => k.StartsWith("record.")))
                AssertFitsTheWire(key, "ProgressionText row");
        }

        private static void AssertFitsTheWire(string key, string where)
        {
            Assert.IsFalse(string.IsNullOrEmpty(key), $"{where} has no record key");
            Assert.LessOrEqual(key.Length, ChickenController.PlateCapacity, $"{where}: '{key}' is longer than NetworkString<_32>");
            Assert.IsTrue(key.All(c => c >= ' ' && c <= '~'), $"{where}: '{key}' is not printable ASCII");
        }
    }
}
