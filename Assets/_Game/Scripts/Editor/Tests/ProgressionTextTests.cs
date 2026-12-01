using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CluckWars.Abilities;
using CluckWars.Gameplay;
using CluckWars.Localization;
using CluckWars.Progression;
using CluckWars.UI;
using NUnit.Framework;

namespace CluckWars.Tests
{
    /// <summary>
    /// The words of progression content (CODE-TEXT-01..05, 09). Every shipped goal, daily task, ramp step, record and
    /// kit has its name and description in <c>UiText.csv</c>, reachable through <see cref="ProgressionText"/> by the
    /// content's stable key; the template of each takes only the arguments the table supplies; and the number a
    /// template prints is the one the content itself carries, which the asset's own prose cross-checks.
    /// </summary>
    public sealed class ProgressionTextTests
    {
        private static readonly string[] SuppliedArgs = { "bar", "class", "n" };

        [SetUp] public void SetUp() => UiText.Reset();
        [TearDown] public void TearDown() => UiText.Reset();

        private static ProgressionConfigSO Config() => TestAssets.Load<ProgressionConfigSO>(TestAssets.ProgressionConfigPath);

        private static string[] ArgsContractOf(string rowKey)
        {
            var field = typeof(UiKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(f => f.IsLiteral && f.FieldType == typeof(string) && (string)f.GetRawConstantValue() == rowKey);
            Assert.IsNotNull(field, $"Row '{rowKey}' has no UiKeys constant.");
            return (field.GetCustomAttribute<UiArgsAttribute>()?.Names ?? Array.Empty<string>()).OrderBy(x => x).ToArray();
        }

        private static string[] PlaceholdersOf(string rowKey) =>
            UiText.Placeholders(UiText.Get(rowKey)).OrderBy(x => x).ToArray();

        private static IEnumerable<string> ShippedContentKeys()
        {
            var config = Config();
            foreach (var goal in config.GoalTemplates.Where(g => g != null)) yield return goal.Key;
            foreach (var daily in DailyTask.Templates) yield return daily.Key;
            foreach (var step in config.RampSteps.Where(s => s != null)) yield return step.Key;
            foreach (var record in config.Records.Where(r => r != null)) yield return record.Key;
        }

        // ---- Coverage -------------------------------------------------------------------------

        [Test]
        public void EveryShippedContentKey_HasANameAndABodyRow()
        {
            var keys = ShippedContentKeys().ToList();
            Assert.GreaterOrEqual(keys.Count, 20, "Far too few content keys collected; a source stopped being scanned.");

            var missing = new List<string>();
            foreach (string key in keys)
            {
                if (!ProgressionText.TryGetRows(key, out string nameRow, out string bodyRow))
                {
                    missing.Add($"{key}: not in the ProgressionText table");
                    continue;
                }

                if (!UiText.HasKey(nameRow)) missing.Add($"{key}: no csv row {nameRow}");
                if (!UiText.HasKey(bodyRow)) missing.Add($"{key}: no csv row {bodyRow}");
            }

            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void EveryTableKey_BelongsToShippedContent_SoNoRowIsDead()
        {
            var shipped = new HashSet<string>(ShippedContentKeys());
            var dead = ProgressionText.ContentKeys.Where(k => !shipped.Contains(k)).ToList();
            Assert.IsEmpty(dead, "ProgressionText rows for content that no longer ships: " + string.Join(", ", dead));
        }

        [Test]
        public void EveryNonRetiredKit_HasANameRow()
        {
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var passives = new List<PassiveAbilitySO>();
            foreach (ChickenClass cls in Enum.GetValues(typeof(ChickenClass)))
                passives.AddRange(registry.GetPassivesForClass(cls).Where(p => !p.Retired));

            Assert.AreEqual(8, passives.Count, "The fixed roster is eight kits; this test would pass on a partial list.");
            foreach (var passive in passives)
            {
                Assert.IsTrue(ProgressionText.TryGetKitRow(passive.UnlockKey, out string row), $"{passive.UnlockKey} has no kit name row.");
                Assert.IsTrue(UiText.HasKey(row), $"No csv row {row}");
                Assert.IsNotEmpty(UiText.Get(row));
                Assert.IsEmpty(PlaceholdersOf(row), "A kit name is a plain word, never a template.");
            }
        }

        [Test]
        public void EveryRecordGroup_AndEveryShippedBannerKey_HasAPlainNameRow()
        {
            var missing = new List<string>();

            foreach (string group in Enum.GetNames(typeof(RecordGroup)))
            {
                if (!ProgressionText.TryGetGroupRow(group, out string row)) { missing.Add($"record group {group}: not in the ProgressionText table"); continue; }
                if (!UiText.HasKey(row)) { missing.Add($"record group {group}: no csv row {row}"); continue; }
                Assert.IsEmpty(PlaceholdersOf(row), $"{row}: a group name is a plain word, never a template.");
                Assert.AreEqual(group, UiText.Get(row), $"{row} no longer names the {group} group; the wording changed, so update this check with it.");
            }

            var banners = Config().Banners;
            Assert.GreaterOrEqual(banners.Length, 3, "Far too few banners collected; the config stopped being scanned.");
            foreach (var banner in banners)
            {
                if (!ProgressionText.TryGetBannerRow(banner.Key, out string row)) { missing.Add($"banner {banner.Key}: not in the ProgressionText table"); continue; }
                if (!UiText.HasKey(row)) { missing.Add($"banner {banner.Key}: no csv row {row}"); continue; }
                Assert.IsEmpty(PlaceholdersOf(row), $"{row}: a banner name is a plain word, never a template.");
                Assert.IsNotEmpty(UiText.Get(row));
            }

            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void EveryGroupAndBannerTableEntry_BelongsToShippedContent_SoNoRowIsDead()
        {
            var groups = new HashSet<string>(Enum.GetNames(typeof(RecordGroup)));
            var banners = new HashSet<string>(Config().Banners.Select(b => b.Key));
            Assert.IsEmpty(ProgressionText.GroupKeys.Where(g => !groups.Contains(g)).ToList(), "a group row for a group that no longer exists");
            Assert.IsEmpty(ProgressionText.BannerKeys.Where(k => !banners.Contains(k)).ToList(), "a banner row for a banner that no longer ships");
        }

        [Test]
        public void AGroupOrBannerWithNoRow_ShowsItsOwnName_AndSaysSoOnce()
        {
            Assert.AreEqual("Mystery", ProgressionText.GroupName("Mystery"));
            Assert.AreEqual("Mystery", ProgressionText.GroupName("Mystery"));
            Assert.AreEqual("Moonlit", ProgressionText.BannerName("banner.moonlit", "Moonlit"));
            Assert.AreEqual(2, UiText.Problems.Count, "one report per unknown key, not per read");
        }

        [Test]
        public void EveryRampStepKey_ThatTheRampCanShow_ResolvesAPlayerFacingName()
        {
            foreach (var step in Config().RampSteps.Where(s => s != null))
            {
                string name = ProgressionText.RampName(step.Key, step.DisplayName);
                Assert.IsNotEmpty(name);
                Assert.IsTrue(ProgressionText.TryGetRows(step.Key, out string nameRow, out _) && UiText.Get(nameRow) == name,
                    $"{step.Key} shows something other than its wording row.");
            }

            Assert.IsEmpty(UiText.Problems, string.Join("\n", UiText.Problems));
        }

        // ---- Placeholders ------------------------------------------------------------------

        [Test]
        public void TheLockedKitRows_TakeTheirKitNames_AndMatchTheirUiArgsContract()
        {
            CollectionAssert.AreEqual(new[] { "kit", "prev" }, ArgsContractOf(UiKeys.ProgressionLockedKitQueue));
            CollectionAssert.AreEqual(new[] { "kit", "prev" }, PlaceholdersOf(UiKeys.ProgressionLockedKitQueue));
            CollectionAssert.AreEqual(new[] { "kit" }, ArgsContractOf(UiKeys.ProgressionLockedKitWait));
            CollectionAssert.AreEqual(new[] { "kit" }, PlaceholdersOf(UiKeys.ProgressionLockedKitWait));

            string message = UiText.Format(UiKeys.ProgressionLockedKitQueue, ("kit", "Thief"), ("prev", "Spoiler"));
            StringAssert.Contains("Thief", message);
            StringAssert.Contains("Spoiler", message);
        }

        [Test]
        public void EveryKitNameRow_EqualsTheKitAssetsDisplayName_SoTheTwoHomesOfAKitNameAgree()
        {
            // The kit badge draws the asset's DisplayName; the lock messages draw the progression.kit.* row.
            // Both must read the same word (PA-16b). Derived from the shipped assets and rows: no literals here.
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var passives = new List<PassiveAbilitySO>();
            foreach (ChickenClass cls in Enum.GetValues(typeof(ChickenClass)))
                passives.AddRange(registry.GetPassivesForClass(cls));
            Assert.IsNotEmpty(passives, "No kit assets were found: nothing was checked.");

            var rowKeys = ProgressionText.KitKeys.ToList();
            foreach (string key in rowKeys)
            {
                var asset = passives.FirstOrDefault(p => p.UnlockKey == key);
                Assert.IsNotNull(asset, $"{key} has a progression.kit.* row but no kit asset carries that unlock key.");
                Assert.IsTrue(ProgressionText.TryGetKitRow(key, out string row), key);
                Assert.AreEqual(asset.DisplayName, UiText.Get(row),
                    $"{key}: the row '{row}' and the asset's DisplayName must be the same word, or the badge and the lock message disagree.");
            }

            foreach (var passive in passives.Where(p => !p.Retired))
                CollectionAssert.Contains(rowKeys, passive.UnlockKey, $"{passive.name} is a live kit with no progression.kit.* row.");
        }

        [Test]
        public void EveryTableRow_TakesOnlyTheArgumentsTheTableSupplies_AndMatchesItsUiArgsContract()
        {
            var bad = new List<string>();
            foreach (string key in ProgressionText.ContentKeys)
            {
                ProgressionText.TryGetRows(key, out string nameRow, out string bodyRow);
                foreach (string row in new[] { nameRow, bodyRow })
                {
                    string[] actual = PlaceholdersOf(row);
                    if (actual.Except(SuppliedArgs).Any())
                        bad.Add($"{row}: placeholders {{{string.Join(",", actual)}}} include one ProgressionText never supplies (supplies {{{string.Join(",", SuppliedArgs)}}})");

                    string[] declared = ArgsContractOf(row);
                    if (!actual.SequenceEqual(declared))
                        bad.Add($"{row}: template has {{{string.Join(",", actual)}}} but [UiArgs] says {{{string.Join(",", declared)}}}");
                }
            }

            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void EveryTableRow_FillsWithoutAMarkerOrAnUnfilledBrace()
        {
            foreach (string key in ProgressionText.ContentKeys)
            {
                string name = ProgressionText.GoalName(key, "fallback", 7f);
                string body = ProgressionText.GoalDescription(key, "fallback", 7f, "SPEEDY");
                foreach (string text in new[] { name, body })
                {
                    Assert.IsNotEmpty(text, key);
                    StringAssert.DoesNotContain("#", text, $"{key} rendered a missing-argument marker: {text}");
                    StringAssert.DoesNotContain("{", text, $"{key} left a placeholder open: {text}");
                    StringAssert.DoesNotContain("fallback", text, $"{key} fell back to the asset prose although the table has its rows.");
                }
            }

            Assert.IsEmpty(UiText.Problems, string.Join(", ", UiText.Problems));
        }

        [Test]
        public void AKeyWithNoRow_ShowsItsAssetProse_AndSaysSoOnce()
        {
            Assert.AreEqual("Asset prose.", ProgressionText.GoalName("goal.not_shipped", "Asset prose.", 3f));
            Assert.AreEqual("Asset prose.", ProgressionText.GoalName("goal.not_shipped", "Asset prose.", 3f));
            Assert.AreEqual(1, UiText.Problems.Count(p => p.Contains("goal.not_shipped")), "Reported once, not per read.");
            Assert.AreEqual("Fallback.", ProgressionText.RampName(string.Empty, "Fallback."), "No key at all is not a missing row.");
            Assert.AreEqual(1, UiText.Problems.Count, "An empty key must not be reported.");
        }

        // ---- The numbers come from the content, and the asset prose agrees -----------------------

        private static readonly string[] NumberWords =
            { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };

        /// <summary>True when the asset's prose names <paramref name="value"/>, in digits or as a small number word.</summary>
        private static bool ProseNames(string prose, float value)
        {
            prose = prose ?? string.Empty;
            if (Regex.IsMatch(prose, @"(?<![\d.])" + Regex.Escape(ProgressionText.Number(value)) + @"(?![\d])")) return true;

            int whole = (int)value;
            return whole == value && whole >= 0 && whole < NumberWords.Length
                   && Regex.IsMatch(prose, @"\b" + NumberWords[whole] + @"\b", RegexOptions.IgnoreCase);
        }

        [Test]
        public void EveryDailyTemplate_ThatNamesANumber_PrintsTheConditionsOwnValue()
        {
            foreach (var shipped in DailyTask.Templates)
            {
                var daily = DailyTask.Resolve(shipped, Config());   // the bar a task reads from the Good Rounds goal (PA-17a)
                ProgressionText.TryGetRows(daily.Key, out string nameRow, out string bodyRow);
                bool wantsNumber = PlaceholdersOf(nameRow).Contains("n") || PlaceholdersOf(bodyRow).Contains("n");
                Assert.AreEqual(daily.Conditions.Length > 0, wantsNumber,
                    $"{daily.Key}: a daily with a condition prints its number, one without prints none.");
                if (!wantsNumber) continue;

                float value = daily.Conditions[0].Value;
                StringAssert.Contains(ProgressionText.Number(value), ProgressionText.DailyName(daily.Key, daily.DisplayName, value));
                Assert.IsTrue(ProseNames(daily.Description, value),
                    $"{daily.Key}: the asset prose '{daily.Description}' no longer names the condition value {value}.");
            }
        }

        [Test]
        public void EveryRampStep_ThatNamesANumber_PrintsTheRampsOwnTarget()
        {
            var steps = RampController.UsableSteps(Config().RampSteps);
            Assert.AreEqual(RampController.StepCount, steps.Count);
            for (int i = 0; i < steps.Count; i++)
            {
                float target = RampController.TargetOfStep(i + 1);
                ProgressionText.TryGetRows(steps[i].Key, out _, out string bodyRow);
                bool wantsNumber = PlaceholdersOf(bodyRow).Contains("n");
                Assert.AreEqual(target > 0f, wantsNumber, $"{steps[i].Key}: the sequential step has no target; the others have one.");
                if (!wantsNumber) continue;

                StringAssert.Contains(ProgressionText.Number(target), ProgressionText.RampObjective(steps[i].Key, steps[i].ObjectiveDescription, target));
                Assert.IsTrue(ProseNames(steps[i].ObjectiveDescription, target),
                    $"{steps[i].Key}: the asset prose '{steps[i].ObjectiveDescription}' no longer names the target {target}.");
            }
        }

        [Test]
        public void EveryRecord_ThatNamesANumber_PrintsItsHeadlineValue_AndTheTitleIsTheName()
        {
            var config = Config();
            var identity = IdentityFold.Build(Array.Empty<RoundOutcome>(), new List<ProfileEvent>(), config, TimeZoneInfo.Utc);
            Assert.AreEqual(config.Records.Count(r => r != null), identity.Records.Count, "A record was dropped from the identity.");

            foreach (var view in identity.Records)
            {
                var asset = config.Records.First(r => r != null && r.Key == view.Key);
                ProgressionText.TryGetRows(view.Key, out _, out string bodyRow);
                bool wantsNumber = PlaceholdersOf(bodyRow).Contains("n");
                Assert.AreEqual(view.HeadlineValue > 0f, wantsNumber,
                    $"{view.Key}: a record prints a number exactly when it has a headline value ({view.HeadlineValue}).");

                if (wantsNumber)
                {
                    StringAssert.Contains(ProgressionText.Number(view.HeadlineValue),
                        ProgressionText.RecordDescription(view.Key, view.Description, view.HeadlineValue));
                    Assert.IsTrue(ProseNames(asset.Description, view.HeadlineValue),
                        $"{view.Key}: the asset prose '{asset.Description}' no longer names the headline value {view.HeadlineValue}.");
                }

                Assert.AreEqual(asset.DisplayName, asset.Title,
                    $"{view.Key}: ProgressionText shows a record's name as its title; a title that differs would be lost.");
            }
        }

        [Test]
        public void EveryGoal_PrintsItsTierTarget_AndTheClassMissionNamesItsClass()
        {
            foreach (var goal in Config().GoalTemplates.Where(g => g != null))
            {
                ProgressionText.TryGetRows(goal.Key, out string nameRow, out string bodyRow);
                bool classMission = goal.IsClassMission;
                Assert.AreEqual(classMission, PlaceholdersOf(bodyRow).Contains("class"),
                    $"{goal.Key}: only the class mission's description names a class.");

                float target = goal.Tiers[0].Threshold;
                string description = ProgressionText.GoalDescription(goal.Key, goal.DescriptionFor(0), target, "SPEEDY", goal.PerRoundAtLeast);
                if (classMission) StringAssert.Contains("SPEEDY", description);
                if (PlaceholdersOf(bodyRow).Contains("n")) StringAssert.Contains(ProgressionText.Number(target), description);

                bool wantsBar = PlaceholdersOf(bodyRow).Contains("bar");
                Assert.AreEqual(goal.PerRoundAtLeast > 0f, wantsBar, $"{goal.Key}: a description prints a bar exactly when the template has one.");
                if (wantsBar) StringAssert.Contains(ProgressionText.Number(goal.PerRoundAtLeast), description);
            }
        }

        [Test]
        public void GoodRoundsDescription_PrintsTheTemplatesOwnBar()
        {
            string description = ProgressionText.GoalDescription("goal.good_rounds", "fallback", 3f, null, 12f);
            StringAssert.Contains("12", description);
            StringAssert.DoesNotContain("10", description, "The bar is data, not a literal in the row (CODE-TEXT-10).");
        }

        // ---- Glyphs ----------------------------------------------------------------------------

        [Test]
        public void EveryProgressionAndProfileRow_IsPlainAscii()
        {
            var offenders = new List<string>();
            foreach (string key in UiText.Keys.Where(k => k.StartsWith("progression.", StringComparison.Ordinal)
                                                         || k.StartsWith("profile.", StringComparison.Ordinal)
                                                         || k.StartsWith("ramp.", StringComparison.Ordinal)))
            {
                foreach (char c in UiText.Get(key))
                    if (c > 0x7E) offenders.Add($"{key}: U+{(int)c:X4}");
            }

            Assert.IsEmpty(offenders,
                "LilitaOne's verified range is printable ASCII; the done marker is the DONE chip, not a check glyph:\n" +
                string.Join("\n", offenders));
        }
    }
}
