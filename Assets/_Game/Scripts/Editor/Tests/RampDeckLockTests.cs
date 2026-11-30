using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CluckWars.Progression;
using NUnit.Framework;
using UnityEngine;

namespace CluckWars.Tests
{
    /// <summary>
    /// GEAR UP's ramp locks (review 2026-10-24, B1). The deck is built once per class, usually before the journal
    /// loads, and RefreshDeck rewrites <c>cw-ability-card--locked</c> for starters on every refresh, so a lock set
    /// at build time under that class never showed. Source scans: MenuUiController is a MonoBehaviour on a UIDocument.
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
        public void RefreshDeck_TogglesTheRampLock_UnderItsOwnClass()
        {
            string body = Body(ReadMenu(), "private void RefreshDeck(");
            StringAssert.Contains("\"cw-ability-card--ramp-locked\"", body);
            StringAssert.Contains("IsRampLockedCard(", body);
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
        public void IsAbilityLocked_NeverLocks_SoNoCardIsRampLocked()
        {
            string body = ExpressionOf(ReadMenu(), "private bool IsAbilityLocked(");
            StringAssert.Contains("false", body);
            StringAssert.DoesNotContain("RampGatesAnything", body, "no ability is ever ramp-locked: the ramp gates classes only");
            StringAssert.DoesNotContain("IsAbilityUnlocked", body);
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
                "--locked means 'starter' (RefreshDeck); the ramp dims under --ramp-locked");
            StringAssert.Contains(".cw-ability-card--ramp-locked .cw-ability-card__icon", uss);
        }
    }
}
