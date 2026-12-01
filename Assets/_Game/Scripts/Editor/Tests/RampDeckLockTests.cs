using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CluckWars.Abilities;
using CluckWars.Gameplay;
using CluckWars.Progression;
using CluckWars.UI;
using NUnit.Framework;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>
    /// GEAR UP's ramp locks (review 2026-10-24, B1). The deck is built once per class, usually before the journal
    /// loads, and RefreshDeck rewrites <c>cw-ability-card--locked</c> for starters on every refresh, so a lock set
    /// at build time under that class never showed. Source scans: MenuUiController is a MonoBehaviour on a UIDocument.
    /// <para>
    /// ARCH-PRG-06 after the fixed kits (plan 2026-11-30, D1a): the ramp gates classes and the kits inside each class,
    /// one at a time, and never an ability. The tests below pin the class lock, the kit lock and its refusal, the
    /// setup fallback and the dev bypass; the scans read every <c>MenuUiController*.cs</c> partial.
    /// </para>
    /// </summary>
    public class RampDeckLockTests
    {
        private const string Menu = "Assets/_Game/Scripts/UI/MenuUiController (partials)";
        private const string Theme = "Assets/UI/Styles/CluckWarsTheme.uss";

        private static string Read(string rel) =>
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), rel));

        private static string ReadMenu() =>
            string.Concat(Directory.GetFiles(Path.Combine(Path.GetDirectoryName(Application.dataPath), "Assets/_Game/Scripts/UI"),
                "MenuUiController*.cs").Select(File.ReadAllText));

        private static string Body(string src, string signature)
        {
            int start = src.IndexOf(signature, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, $"{signature} not found in {Menu}");
            int open = src.IndexOf('{', start), depth = 0;
            for (int i = open; i < src.Length; i++)
            {
                if (src[i] == '{') depth++;
                else if (src[i] == '}' && --depth == 0) return src.Substring(open, i - open + 1);
            }
            Assert.Fail($"unbalanced braces after {signature}");
            return null;
        }

        [Test]
        public void AddDeckCard_DecidesNoLockAtBuildTime()
        {
            string body = Body(ReadMenu(), "private void AddDeckCard(");
            StringAssert.DoesNotContain("IsAbilityLocked(", body, "a build-time lock is stale once the journal loads");
            StringAssert.DoesNotContain("IsRampLockedCard(", body, "a build-time lock is stale once the journal loads");
        }

        [Test]
        public void RefreshDeck_HasNoRampLock_BecauseTheRampLocksOnlyClassesAndKits()
        {
            string body = Body(ReadMenu(), "private void RefreshDeck(");
            StringAssert.DoesNotContain("ramp-locked", body);
            StringAssert.DoesNotContain("IsRampLockedCard(", body);
            StringAssert.DoesNotContain("v.RampLock", body);
        }

        [Test]
        public void UnlockChanges_RefreshTheDeck()
        {
            string src = ReadMenu();
            StringAssert.Contains("OnUnlocksChanged += OnUnlocksChanged", src);
            StringAssert.Contains("OnUnlocksChanged -= OnUnlocksChanged", src);
            StringAssert.Contains("RefreshDeck()", Body(src, "private void OnUnlocksChanged("));
        }

        // ---- The ramp gates classes only (decision 2026-11-30) --------------------------------------

        /// <summary>An expression-bodied member (<c>sig => expr;</c>): the text from the signature to its closing semicolon.</summary>
        private static string ExpressionOf(string src, string signature)
        {
            int at = src.IndexOf(signature, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(at, 0, signature + " not found in the MenuUiController partials");
            int end = src.IndexOf(';', at);
            Assert.Greater(end, at);
            return src.Substring(at, end - at + 1);
        }

        [Test]
        public void NoAbilityCardLockPlumbingIsLeft_SoNoCardIsRampLocked()
        {
            string menu = ReadMenu();
            foreach (string gone in new[] { "IsAbilityLocked(", "IsRampLockedCard(", "AbilityLockedMessage(", "RampAbilityLocked", "Label Badge, RampLock", "v.RampLock", "cw-ability-card__lock" })
                StringAssert.DoesNotContain(gone, menu, "the ramp locks classes and kits only: no ability card is ever locked");
            StringAssert.DoesNotContain("cw-ability-card--ramp-locked", menu);
            StringAssert.DoesNotContain("cw-ability-card__lock", Read(Theme));
            StringAssert.DoesNotContain("ramp.ability.locked", Read("Assets/_Game/Resources/Text/UiText.csv"));
        }

        [Test]
        public void ClassLock_StillGatesOnTheRoleKey()
        {
            string body = ExpressionOf(ReadMenu(), "private bool IsClassLocked(");
            StringAssert.Contains("RampGatesAnything", body);
            StringAssert.Contains("IsRoleUnlocked(", body);
        }

        [Test]
        public void TryGetLastSetup_DoesNotOfferASetupOfARampLockedClass()
        {
            // Every reader (PLAY AGAIN row, OpenLobbyWithLastSetup, the post-match intent) goes through
            // TryGetLastSetup, so a locked class there falls back to the normal class pick everywhere.
            string src = ReadMenu();
            string body = Body(src, "private bool TryGetLastSetup(");
            StringAssert.Contains("IsClassLocked(setup.Class)", body);
            StringAssert.Contains("TryGetLastSetup(out", Body(src, "public bool OpenLobbyWithLastSetup("));
            StringAssert.Contains("TryGetLastSetup(out", Body(src, "private void RefreshPlayAgain("));
        }

        // ---- Kits (D1a, 2026-11-30) -------------------------------------------------------------------

        [Test]
        public void KitLock_UsesTheSameGateAsClasses_AndTheKitsUnlockKey()
        {
            string src = ReadMenu();
            string body = Body(src, "private bool IsVariantLocked(");
            StringAssert.Contains("RampGatesAnything", body, "a kit fails open and honours the dev bypass exactly like a class");
            StringAssert.Contains("IsVariantUnlocked(passive.UnlockKey)", body);

            string gate = ExpressionOf(src, "private bool RampGatesAnything");
            StringAssert.Contains("IsReady", gate, "not ready fails open");
            StringAssert.Contains("DevToolsAvailable && AutoTestBypassRamp", gate,
                "the auto-test bypass opens kits as well as classes, and only with dev tools");
        }

        [Test]
        public void ALockedKitBadge_ShowsTheLock_AndRefusesTheTapWithItsReasonInPerkDetail()
        {
            string src = ReadMenu();

            string refresh = Body(src, "private void RefreshPerkBadges(");
            StringAssert.Contains("IsVariantLocked(", refresh);
            StringAssert.Contains("\"cw-perk-badge--locked\"", refresh);

            string build = Body(src, "private void BuildClassSelect(");
            StringAssert.Contains("IsVariantLocked(view.Passive)", build);
            StringAssert.Contains("RefuseLockedKit(view)", build);
            Assert.Less(build.IndexOf("RefuseLockedKit(view)", StringComparison.Ordinal),
                build.IndexOf("SelectClassAndPassive(Cls, view.Passive)", StringComparison.Ordinal),
                "the refusal comes before the selection, so a locked kit is never selected");

            string refuse = Body(src, "private void RefuseLockedKit(");
            StringAssert.Contains("_perkDetail.text", refuse, "the reason lands on PICK YOUR BIRD itself");
            StringAssert.DoesNotContain("_abilityDetail", refuse, "never in GEAR UP's labels (BL-238)");
        }

        [Test]
        public void ALockedClassRefusal_HasItsOwnSurfaceOnTheClassPage_NotGearUpsLabels()
        {
            string src = ReadMenu();

            string refuse = Body(src, "private void RefuseLockedClass(");
            StringAssert.Contains("_classLockMessage", refuse);
            StringAssert.DoesNotContain("_abilityDetail", refuse, "BL-238: the refusal must not write into GEAR UP's labels");

            string tapped = Body(src, "private void OnClassTileTapped(");
            StringAssert.Contains("RefuseLockedClass(", tapped);
            StringAssert.DoesNotContain("RefuseLocked(", tapped);

            string uxml = Read("Assets/UI/CharacterSelectClass.uxml");
            foreach (string name in new[] { "RampLine", "RampStep", "RampObjective", "RampProgress", "ClassLockMessage" })
                StringAssert.Contains("name=\"" + name + "\"", uxml, $"the class page has no #{name}, so its message surface is silently missing");
        }

        [Test]
        public void TheRampObjectiveLine_IsPaintedOnEveryClassPageRefresh_AndPointsAtTheNewMarks()
        {
            string src = ReadMenu();
            StringAssert.Contains("RefreshRampLine()", Body(src, "private void RefreshClassSelect("));

            string objective = Body(src, "private string RampObjectiveText(");
            StringAssert.Contains("HasOffer", objective, "while birds are on offer the line points at the NEW marks, not a number");
            StringAssert.Contains("ProgressionRampOfferObjective", objective);

            StringAssert.Contains("ChainDone", Body(src, "private void RefreshRampLine("), "the tried-count");
        }

        [Test]
        public void ALockedKit_NamesItsPrerequisiteKit_OrWaitsForANewBird_AndNoQueuePlumbingIsLeft()
        {
            string src = ReadMenu();
            string locked = Body(src, "private string KitLockedMessage(");
            StringAssert.Contains("HasOffer", locked);
            StringAssert.Contains("PrerequisiteVariantKey(", locked, "D11b: a second kit names the kit to play when its predecessor is unplayed");
            StringAssert.Contains("ProgressionLockedKitQueue", locked);
            StringAssert.Contains("(\"prev\"", locked);
            StringAssert.Contains("ProgressionLockedKitWait", locked, "a kit held only because its class was just played still waits for a NEW bird");

            foreach (string gone in new[] { "PendingKitLabel", "PendingRoleKey", "PendingVariantKey", "ProgressionRampKitObjective" })
                StringAssert.DoesNotContain(gone, src, $"{gone} belonged to the one-kit-at-a-time queue (D7a)");
        }

        // ---- NEW marks and the tile's corners (D7a, BL-238) ----------------------------------------------

        [Test]
        public void TheNewMarks_AreDrawnOnlyWhileTheRampGates_SoTheDevBypassHidesThem()
        {
            string src = ReadMenu();
            StringAssert.Contains("RampGatesAnything", ExpressionOf(src, "private bool IsClassOffered("));
            StringAssert.Contains("RampGatesAnything", ExpressionOf(src, "private bool IsVariantOffered("));
        }

        [Test]
        public void AnOfferedKitBadge_ReadsNew_AndALockedOneReadsLocked()
        {
            string refresh = Body(ReadMenu(), "private void RefreshPerkBadges(");
            StringAssert.Contains("IsVariantOffered(", refresh);
            StringAssert.Contains("UiKeys.ProgressionRampNew", refresh);
            StringAssert.Contains("UiKeys.RampLocked", refresh);
            StringAssert.Contains("\"cw-perk-badge__lock--new\"", refresh);
        }

        [Test]
        public void TheTopLeftCorner_IsDecidedByTheRule_AndTheRingNoLongerSitsTopRight()
        {
            string src = ReadMenu();

            string corner = Body(src, "private void ApplyTileCorner(");
            StringAssert.Contains("RampTileRules.TopLeft(", corner);
            StringAssert.Contains("IsClassLocked(", corner);
            StringAssert.Contains("IsClassOffered(", corner);
            StringAssert.Contains("\"cw-chip-lock--new\"", corner);
            StringAssert.Contains("UiKeys.ProgressionRampNew", corner);

            StringAssert.Contains("ApplyTileCorner(", Body(src, "private void RefreshClassLocks("));
            StringAssert.Contains("ApplyTileCorner(", Body(src, "private void RefreshClassMastery("));

            string marks = Body(src, "private void AddTileProgressionMarks(");
            StringAssert.Contains("\"cw-class-tile__mastery\"", marks);
            StringAssert.DoesNotContain("style.right", marks, "the ring's corner is a USS class; top-right is the selected check's");
            StringAssert.DoesNotContain("style.top", marks);
        }

        [Test]
        public void TheCornerStyles_PutTheRingTopLeft_TheCheckTopRight_AndSetNoSmallFont()
        {
            string uss = Read(Theme);

            string mastery = Regex.Match(uss, @"\.cw-class-tile__mastery\s*\{[^}]*\}").Value;
            Assert.IsNotEmpty(mastery, ".cw-class-tile__mastery is missing from the theme");
            StringAssert.Contains("left: 6px", mastery);
            StringAssert.DoesNotContain("right", mastery);

            string check = Regex.Match(uss, @"\.cw-class-tile__check\s*\{[^}]*\}").Value;
            StringAssert.Contains("right: 10px", check, "the selected check keeps the top-right corner");

            string newRule = Regex.Match(uss, @"\.cw-chip-lock--new[^{]*\{[^}]*\}").Value;
            Assert.IsNotEmpty(newRule, "the NEW tag modifier is missing from the theme");
            foreach (string rule in new[] { mastery, newRule })
                StringAssert.DoesNotContain("font-size", rule, "the new rules inherit the lock label's 30px; none may set a smaller size");
        }

        [Test]
        public void RampTileRules_TopLeft_ShowsExactlyOneMark_InTheOrderLockedNewMasteryNothing()
        {
            foreach (bool locked in new[] { false, true })
            foreach (bool offer in new[] { false, true })
            foreach (int level in new[] { 0, 1, 5 })
            {
                var mark = RampTileRules.TopLeft(locked, offer, level);
                var expected = locked ? TileCornerMark.Locked
                    : offer ? TileCornerMark.New
                    : level > 0 ? TileCornerMark.Mastery
                    : TileCornerMark.None;
                Assert.AreEqual(expected, mark, $"locked={locked} offer={offer} level={level}");
            }
        }

        [Test]
        public void RampTileRules_TopLeft_NeverReturnsAMasteryRingForLevelZeroOrBelow()
        {
            Assert.AreEqual(TileCornerMark.None, RampTileRules.TopLeft(false, false, 0));
            Assert.AreEqual(TileCornerMark.None, RampTileRules.TopLeft(false, false, -1));
            Assert.AreEqual(TileCornerMark.New, RampTileRules.TopLeft(false, true, 9), "a kit on offer outranks a high mastery level");
        }

        [Test]
        public void TryGetLastSetup_AlsoRefusesASetupOfALockedKit()
        {
            string body = Body(ReadMenu(), "private bool TryGetLastSetup(");
            StringAssert.Contains("IsClassLocked(setup.Class)", body);
            StringAssert.Contains("IsVariantLocked(setup.Passive)", body);
        }

        [Test]
        public void ASelectedKitThatTheRampLocks_FallsBackToTheClassSignature_BeforeThePagePaints()
        {
            string src = ReadMenu();
            string fallback = Body(src, "private void EnsureSelectedKitOpen(");
            StringAssert.Contains("IsVariantLocked(current)", fallback);
            StringAssert.Contains("DefaultPassiveFor(", fallback);

            string refresh = Body(src, "private void RefreshClassSelect(");
            Assert.Less(refresh.IndexOf("EnsureSelectedKitOpen()", StringComparison.Ordinal),
                refresh.IndexOf("RefreshPerkBadges(", StringComparison.Ordinal));
            StringAssert.Contains("GetDefaultPassiveForClass(", ExpressionOf(src, "private PassiveAbilitySO DefaultPassiveFor("),
                "the default kit is the class's signature");
        }

        [Test]
        public void TheSignatureKit_IsOpenWheneverItsClassIs_OnEveryStepOfTheShippedRamp()
        {
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var config = TestAssets.Load<ProgressionConfigSO>(TestAssets.ProgressionConfigPath);
            var start = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
            var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(start);

            for (int played = 0; played <= rounds.Count; played++)
            {
                var ramp = UnlocksFold.Build(rounds.Take(played).ToList(), config, null, TimeZoneInfo.Utc, start).Ramp;
                foreach (ChickenClass cls in Enum.GetValues(typeof(ChickenClass)))
                {
                    var signature = registry.GetDefaultPassiveForClass(cls);
                    Assert.IsNotNull(signature, $"{cls} has no default kit");
                    Assert.IsTrue(signature.IsSignature, $"{cls}'s default kit {signature.name} is not its signature");
                    if (ramp.IsRoleUnlocked(UnlockKeyTable.RoleKey(cls)))
                        Assert.IsTrue(ramp.IsVariantUnlocked(signature.UnlockKey),
                            $"after {played} round(s): {cls} is open but its signature kit {signature.UnlockKey} is locked, so the default pick would be refused");
                }
            }
        }

        [Test]
        public void AFreshProfile_HasWarriorWithEnforcerOpen_AndEveryOtherKitAndClassLocked()
        {
            var config = TestAssets.Load<ProgressionConfigSO>(TestAssets.ProgressionConfigPath);
            var ramp = UnlocksFold.Build(Array.Empty<RoundOutcome>(), config, null, TimeZoneInfo.Utc,
                new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc)).Ramp;

            Assert.IsTrue(ramp.IsRoleUnlocked(UnlockKeyTable.RoleKey(ChickenClass.Warrior)));
            Assert.IsTrue(ramp.IsVariantUnlocked(RampGoalFixtures.Enforcer));
            Assert.IsFalse(ramp.IsVariantUnlocked(RampGoalFixtures.Bully), "the second Warrior kit waits for step 2");
            foreach (var cls in new[] { ChickenClass.Fatty, ChickenClass.Speedy, ChickenClass.Assassin })
                Assert.IsFalse(ramp.IsRoleUnlocked(UnlockKeyTable.RoleKey(cls)), $"{cls} is locked until the ramp opens it");
            foreach (string kit in new[]
                     {
                         RampGoalFixtures.Hoarder, RampGoalFixtures.Bulwark, RampGoalFixtures.Slippery,
                         RampGoalFixtures.Featherfoot, RampGoalFixtures.Spoiler, RampGoalFixtures.Thief,
                     })
                Assert.IsFalse(ramp.IsVariantUnlocked(kit), $"{kit} is locked on a fresh profile");
        }

        [Test]
        public void EveryShippedRampStep_GrantsNoAbilityKeys()
        {
            // The ramp is class-only: a step that granted ability keys would be dead data (nothing locks abilities).
            var guids = UnityEditor.AssetDatabase.FindAssets("t:RampStepSO");
            Assert.IsNotEmpty(guids, "no shipped RampStepSO found");
            foreach (var guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var step = UnityEditor.AssetDatabase.LoadAssetAtPath<RampStepSO>(path);
                Assert.IsNotNull(step, path);
                Assert.IsTrue(step.AbilityKeysGranted == null || step.AbilityKeysGranted.Length == 0,
                    $"{path} grants ability keys; the ramp gates classes only");
            }
        }

        [Test]
        public void RampDimming_DoesNotStyleTheStarterClass()
        {
            string uss = Read(Theme);
            Assert.IsFalse(Regex.IsMatch(uss, @"\.cw-ability-card--locked\s+\.cw-ability-card__"),
                "--locked means 'starter' (RefreshDeck); the ramp never dims an ability card");
            StringAssert.DoesNotContain("cw-ability-card--ramp-locked", uss, "no ability card is ramp-locked, so nothing styles it");
        }
    }
}
