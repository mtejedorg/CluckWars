using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CluckWars.Progression;
using NUnit.Framework;
using UnityEngine;
using static CluckWars.Tests.ProgressionFixtures;

namespace CluckWars.Tests
{
    /// <summary>
    /// The goal and daily-task catalogues are <b>append-only</b>: a shipped entry is retired by date, never removed,
    /// reordered or re-dated, because the rotation deals a week or a day over the entries active then, in catalogue
    /// order. Change the order or the start of an entry and every past week and day is re-dealt, which moves what
    /// the bonus Grain of the whole journal pays. The committed snapshot
    /// (<c>ProgressionCatalogueSnapshot.json</c>) is the record of what shipped, the same pattern as
    /// <c>UnlockKeyManifest.json</c> (ARCH-PRG-05).
    /// </summary>
    public sealed class ProgressionCatalogueTests
    {
        private const string SnapshotPath = "Assets/_Game/Scripts/Editor/Tests/ProgressionCatalogueSnapshot.json";

        [Serializable]
        private sealed class Entry
        {
            public string Key;
            public string ActiveFromDay;
        }

        [Serializable]
        private sealed class Snapshot
        {
            public Entry[] Goals;
            public Entry[] Dailies;
        }

        private static Snapshot LoadSnapshot()
        {
            Assert.IsTrue(File.Exists(SnapshotPath),
                $"The committed catalogue snapshot is missing at '{SnapshotPath}'. Restore it from git. Do NOT regenerate it " +
                "from the current catalogue: that would make this test agree with whatever re-dealing it exists to catch.");

            var snapshot = JsonUtility.FromJson<Snapshot>(File.ReadAllText(SnapshotPath));
            Assert.IsNotNull(snapshot?.Goals, $"'{SnapshotPath}' has no \"Goals\" array.");
            Assert.IsNotNull(snapshot.Dailies, $"'{SnapshotPath}' has no \"Dailies\" array.");
            Assert.IsNotEmpty(snapshot.Goals, "The snapshot lists no goals.");
            Assert.IsNotEmpty(snapshot.Dailies, "The snapshot lists no dailies.");
            return snapshot;
        }

        /// <summary>
        /// Why <paramref name="current"/> is not the snapshot with entries only appended, or null when it is. The one
        /// definition of "append-only", run on the shipped catalogue and, in the self-tests, on shapes that must fail.
        /// </summary>
        private static string AppendOnlyProblem(string what, IReadOnlyList<Entry> shipped, IReadOnlyList<(string key, string activeFrom)> current)
        {
            for (int i = 0; i < shipped.Count; i++)
            {
                if (i >= current.Count)
                    return $"{what} '{shipped[i].Key}' (shipped at position {i}) was removed. Retire it with RetiredFromDay instead.";
                if (current[i].key != shipped[i].Key)
                    return $"{what} position {i} is '{current[i].key}' but shipped as '{shipped[i].Key}': the catalogue was reordered or an entry was removed or inserted. Append new entries at the end.";
                if (current[i].activeFrom != shipped[i].ActiveFromDay)
                    return $"{what} '{shipped[i].Key}' now starts on {current[i].activeFrom} but shipped starting {shipped[i].ActiveFromDay}: changing a start re-deals the past.";
            }

            return null;
        }

        private static (string, string)[] Goals() => Config().GoalTemplates.Select(t => (t.Key, t.ActiveFromDay)).ToArray();
        private static (string, string)[] Dailies() => DailyTask.Templates.Select(t => (t.Key, t.ActiveFromDay)).ToArray();

        [Test]
        public void TheGoalCatalogue_OnlyEverGrows_AtTheEnd_WithoutChangingAShippedStart()
        {
            Assert.IsNull(AppendOnlyProblem("Goal", LoadSnapshot().Goals, Goals()),
                "ProgressionConfig.GoalTemplates must stay append-only (re-deal guard).");
        }

        [Test]
        public void TheDailyCatalogue_OnlyEverGrows_AtTheEnd_WithoutChangingAShippedStart()
        {
            Assert.IsNull(AppendOnlyProblem("Daily", LoadSnapshot().Dailies, Dailies()),
                "DailyTask.Templates must stay append-only (re-deal guard).");
        }

        [Test]
        public void EveryGoalAndDailyKey_IsUnique()
        {
            CollectionAssert.AllItemsAreUnique(Goals().Select(g => g.Item1).ToList());
            CollectionAssert.AllItemsAreUnique(Dailies().Select(d => d.Item1).ToList());
        }

        [Test]
        public void EveryCatalogueEntry_StartsOnOrAfterTheRebaseline_SoNoPastDayPays()
        {
            foreach (var (key, start) in Goals().Concat(Dailies()))
                Assert.GreaterOrEqual(string.CompareOrdinal(start, DailyTask.ShippedFromDay), 0, $"{key} starts {start}, before the re-baseline {DailyTask.ShippedFromDay}.");
        }

        // ---- The check is not blind ---------------------------------------------------------

        [Test]
        public void TheCheck_AcceptsAppending_AndRejectsRemovingReorderingAndRedating()
        {
            var shipped = new[]
            {
                new Entry { Key = "a", ActiveFromDay = "2026-11-30" },
                new Entry { Key = "b", ActiveFromDay = "2026-11-30" },
            };

            Assert.IsNull(AppendOnlyProblem("Goal", shipped, new[] { ("a", "2026-11-30"), ("b", "2026-11-30") }));
            Assert.IsNull(AppendOnlyProblem("Goal", shipped, new[] { ("a", "2026-11-30"), ("b", "2026-11-30"), ("c", "2027-02-01") }),
                "Appending a new entry is what the catalogue is for.");

            StringAssert.Contains("removed", AppendOnlyProblem("Goal", shipped, new[] { ("a", "2026-11-30") }));
            StringAssert.Contains("reordered", AppendOnlyProblem("Goal", shipped, new[] { ("b", "2026-11-30"), ("a", "2026-11-30") }));
            StringAssert.Contains("reordered", AppendOnlyProblem("Goal", shipped, new[] { ("a", "2026-11-30"), ("x", "2026-11-30"), ("b", "2026-11-30") }),
                "Inserting before a shipped entry shifts it, which re-deals.");
            StringAssert.Contains("re-deals", AppendOnlyProblem("Goal", shipped, new[] { ("a", "2026-11-30"), ("b", "2026-12-07") }));
        }

        [Test]
        public void TheSnapshot_NamesEveryShippedEntry_SoItCannotPassByMatchingNothing()
        {
            var snapshot = LoadSnapshot();
            Assert.GreaterOrEqual(snapshot.Goals.Length, 5);
            Assert.GreaterOrEqual(snapshot.Dailies.Length, 4);
            Assert.IsTrue(snapshot.Goals.All(g => !string.IsNullOrEmpty(g.Key) && !string.IsNullOrEmpty(g.ActiveFromDay)));
            Assert.IsTrue(snapshot.Dailies.All(d => !string.IsNullOrEmpty(d.Key) && !string.IsNullOrEmpty(d.ActiveFromDay)));
        }
    }
}
