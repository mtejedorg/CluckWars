using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CluckWars.Abilities;
using CluckWars.Gameplay;
using CluckWars.Installers;
using CluckWars.Progression;
using NUnit.Framework;
using UnityEngine;
using static CluckWars.Tests.ProgressionFixtures;
using Object = UnityEngine.Object;

namespace CluckWars.Tests
{
    /// <summary>Shared builders for the slice 4 ramp/goal/daily-task tests.</summary>
    internal static class RampGoalFixtures
    {
        private static int _counter;

        /// <summary>A round for <paramref name="role"/>, defaulting to LAST place — every fixture here defaults to losing, so a test that forgets to override it still proves "completable while losing".</summary>
        public static RoundOutcome RoundFor(ChickenClass role, DateTime? at = null, int placement = 4, float banked = 0f,
            float stolen = 0f, int rivalsRobbed = 0, int opponentsDisabled = 0, AbilityTally[] abilities = null,
            string variantKey = null)
        {
            var outcome = Outcome("rg-" + (++_counter).ToString(), at ?? Shipped, placement, banked, stolen,
                UnlockKeyTable.RoleKey(role), rivalsRobbed, opponentsDisabled);
            if (abilities != null) outcome.Abilities = abilities;
            outcome.VariantKey = variantKey; // null = a round written before the journal recorded kits
            return outcome;
        }

        /// <summary>A fixed instant inside the first shipped week (Monday 2026-12-07 .. Sunday 2026-12-13), after the catalogue's <c>ActiveFromDay</c>.</summary>
        public static readonly DateTime Shipped = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        public const string Enforcer = "passive.enforcer", Bully = "passive.bully", Hoarder = "passive.hoarder",
            Bulwark = "passive.bulwark", Slippery = "passive.slippery", Featherfoot = "passive.featherfoot",
            Spoiler = "passive.spoiler", Thief = "passive.thief";

        public static RampGrant Grant(ChickenClass role, string variantKey = "") =>
            new RampGrant { RoleKey = UnlockKeyTable.RoleKey(role), VariantKey = variantKey };

        public static AbilityTally Tally(string key, int casts, int connected) =>
            new AbilityTally { Key = key, Casts = casts, Connected = connected };

        public static RampStepSO Step(string name, string objective, string[] abilityKeys = null,
            RampGrant[] grants = null, bool sequential = false)
        {
            var step = ScriptableObject.CreateInstance<RampStepSO>();
            typeof(RampStepSO).GetField("_key", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(step, "ramp." + name.ToLowerInvariant());
            step.DisplayName = name;
            step.ObjectiveDescription = objective;
            step.AbilityKeysGranted = abilityKeys ?? Array.Empty<string>();
            step.Grants = grants ?? Array.Empty<RampGrant>();
            step.Sequential = sequential;
            return step;
        }

        /// <summary>
        /// The canonical 4-step shape <see cref="RampController"/>'s hard-coded thresholds (bank 10,
        /// bank 20, steal 5, sequential Hoarder→Bulwark→Slippery→Featherfoot→Spoiler→Thief) actually advance through —
        /// RampController is not generic over an arbitrary step count, so every fold test needs this
        /// exact shape, not an arbitrary one.
        /// </summary>
        public static RampStepSO[] CanonicalSteps() => new[]
        {
            Step("Step1", "Bank 10", abilityKeys: new[] { "ability.a" }),
            Step("Step2", "Bank 20", abilityKeys: new[] { "ability.b" }),
            Step("Step3", "Steal 5", abilityKeys: new[] { "ability.c" }),
            Step("Step4", "One round with each kit", grants: new[]
            {
                Grant(ChickenClass.Fatty, Hoarder), Grant(ChickenClass.Fatty, Bulwark),
                Grant(ChickenClass.Speedy, Slippery), Grant(ChickenClass.Speedy, Featherfoot),
                Grant(ChickenClass.Assassin, Spoiler), Grant(ChickenClass.Assassin, Thief),
            }, sequential: true),
        };

        /// <summary>
        /// The minimal round history that clears <see cref="CanonicalSteps"/> end to end: one round
        /// that satisfies steps 1–3 at once (their thresholds are cumulative sums, not per-step
        /// windows), then one round as each of Fatty, Speedy and Assassin. The rounds carry no kit (the journal before
        /// kits was recorded), which satisfies a kit entry by its class alone: a profile that finished the older
        /// ramp stays complete.
        /// </summary>
        public static List<RoundOutcome> RoundsThatClearTheCanonicalRamp(DateTime start) => new List<RoundOutcome>
        {
            RoundFor(ChickenClass.Warrior, at: start, placement: 4, banked: 20f, stolen: 5f),
            RoundFor(ChickenClass.Fatty, at: start.AddMinutes(1), placement: 4),
            RoundFor(ChickenClass.Speedy, at: start.AddMinutes(2), placement: 4),
            RoundFor(ChickenClass.Assassin, at: start.AddMinutes(3), placement: 4),
        };

        /// <summary>The same clearing history, but every round carries the kit it was played with (a journal written after kits were recorded).</summary>
        public static List<RoundOutcome> RoundsThatClearTheCanonicalRampWithKits(DateTime start)
        {
            var rounds = new List<RoundOutcome>
            {
                RoundFor(ChickenClass.Warrior, at: start, placement: 4, banked: 20f, stolen: 5f, variantKey: Enforcer),
            };
            var kits = new[]
            {
                (ChickenClass.Fatty, Hoarder), (ChickenClass.Fatty, Bulwark), (ChickenClass.Speedy, Slippery),
                (ChickenClass.Speedy, Featherfoot), (ChickenClass.Assassin, Spoiler), (ChickenClass.Assassin, Thief),
            };
            for (int i = 0; i < kits.Length; i++)
                rounds.Add(RoundFor(kits[i].Item1, at: start.AddMinutes(i + 1), placement: 4, variantKey: kits[i].Item2));
            return rounds;
        }

        public static GoalTemplateSO Goal(string key, GoalMetric metric, params (float Threshold, int Grain)[] tiers)
        {
            var template = ScriptableObject.CreateInstance<GoalTemplateSO>();
            SetKey(template, key);
            template.ActiveFromDay = "2026-11-30";
            template.IsClassMission = metric == GoalMetric.RoundsAsRole;
            template.DisplayNameFormat = key + " {0}";
            template.DescriptionFormat = "Reach {0}.";
            template.Metric = metric;
            template.Tiers = tiers.Select(t => new GoalTier { Threshold = t.Threshold, GrainReward = t.Grain }).ToArray();
            return template;
        }

        private static void SetKey(GoalTemplateSO template, string key)
        {
            var field = typeof(GoalTemplateSO).GetField("_key", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(template, key);
        }

        public static void Destroy(params Object[] objects)
        {
            foreach (var o in objects) if (o != null) Object.DestroyImmediate(o);
        }
    }

    // ==== RampStepSO — no scene-baked ability/class references =========================

    public sealed class RampStepStructuralTests
    {
        [Test]
        public void RampStepSO_HasNoDirectUnityObjectReference_OnlyStableStringKeys()
        {
            // The exact bug class from memory/bot-loadout-staleness-bug.md: a scene- or asset-baked
            // ability/class reference goes stale the moment the roster changes under it. RampStepSO
            // may only ever carry stable string keys, resolved against the live registry by whoever
            // reads them — never a direct AbilityBaseSO/ChickenClass object reference.
            var fields = typeof(RampStepSO).GetFields(BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotEmpty(fields);

            foreach (var field in fields)
            {
                var elementType = field.FieldType.IsArray ? field.FieldType.GetElementType() : field.FieldType;
                Assert.IsFalse(typeof(Object).IsAssignableFrom(elementType),
                    $"RampStepSO.{field.Name} is a direct Unity object reference ({field.FieldType}). Ramp grants " +
                    "must be stable string keys, never a baked asset reference.");
            }
        }

        [Test]
        public void ShippedRampSteps_AbilityKeys_ResolveAgainstTheLiveAbilityRegistry()
        {
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var liveKeys = new HashSet<string>(registry.All.Where(a => a != null && !a.Retired).Select(a => a.UnlockKey));

            foreach (var step in Config().RampSteps)
            {
                Assert.IsNotNull(step, "ProgressionConfig.RampSteps has a missing slot.");
                foreach (string key in step.AbilityKeysGranted)
                {
                    CollectionAssert.Contains(liveKeys, key,
                        $"{step.name} grants '{key}', which no live, non-retired ability's UnlockKey matches. Ramp grants must " +
                        "be resolved against the live registry, never against stale prose.");
                }
            }
        }

        [Test]
        public void ShippedRampSteps_RoleKeys_AreRealRosterRoles()
        {
            foreach (var step in Config().RampSteps)
            {
                foreach (var grant in step.Grants)
                {
                    CollectionAssert.Contains(UnlockKeyTable.RoleKeys, grant.RoleKey,
                        $"{step.name} grants role '{grant.RoleKey}', which no roster role has.");
                }
            }
        }

        [Test]
        public void AbilityCategoryIndex_ResolvesByUnlockKey_RegardlessOfRegistryOrder()
        {
            // Simulates a roster/registry reshuffle (the bot-loadout-staleness bug's actual trigger):
            // resolution must depend only on the ability's own UnlockKey, never its position in the
            // registry array.
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var forward = new AbilityCategoryIndex(registry);

            var reordered = ScriptableObject.CreateInstance<AbilityRegistrySO>();
            try
            {
                reordered.All = registry.All.Where(a => a != null).Reverse().ToArray();
                var reversed = new AbilityCategoryIndex(reordered);

                foreach (var ability in registry.All.Where(a => a != null))
                {
                    forward.TryGetCategory(ability.UnlockKey, out string a);
                    reversed.TryGetCategory(ability.UnlockKey, out string b);
                    Assert.AreEqual(a, b, $"'{ability.UnlockKey}' resolved to a different category after the " +
                        "registry was reordered — resolution must be by key, never by array position.");
                }
            }
            finally
            {
                Object.DestroyImmediate(reordered);
            }
        }
    }

    // ==== RampController.Fold ===========================================================

    public sealed class RampControllerTests
    {
        private static RampStepSO[] FourSteps() => RampGoalFixtures.CanonicalSteps();

        [Test]
        public void Fold_NoRounds_IsStep1_NotComplete_StillGrantsStep1sOwnUnlocks()
        {
            // Step 1's grants are active from the moment the ramp starts — that is what lets the
            // player play their very first round at all ("Grants: Warrior + Peck" happens on entry,
            // not on completion).
            var state = RampController.Fold(Array.Empty<RoundOutcome>(), FourSteps());
            Assert.AreEqual(1, state.StepNumber);
            Assert.IsFalse(state.IsComplete);
            CollectionAssert.AreEqual(new[] { "ability.a" }, state.UnlockedAbilityKeys);
            CollectionAssert.IsEmpty(state.UnlockedRoleKeys);
        }

        [Test]
        public void Fold_NeverThrows_ForNullRoundsOrNullOrEmptySteps()
        {
            Assert.DoesNotThrow(() => RampController.Fold(null, FourSteps()));
            Assert.DoesNotThrow(() => RampController.Fold(new List<RoundOutcome> { RampGoalFixtures.RoundFor(ChickenClass.Warrior) }, null));
            Assert.DoesNotThrow(() => RampController.Fold(null, null));
            Assert.DoesNotThrow(() => RampController.Fold(Array.Empty<RoundOutcome>(), Array.Empty<RampStepSO>()));

            var withNulls = new RampStepSO[] { null, RampGoalFixtures.Step("X", "Y"), null };
            Assert.DoesNotThrow(() => RampController.Fold(Array.Empty<RoundOutcome>(), withNulls));
        }

        [Test]
        public void Fold_Bank10_AdvancesToStep2_AndGrantsBothStep1AndStep2Abilities()
        {
            // Grants are "the moment this step becomes active" (RampStepSO's own contract): clearing
            // step 1's objective makes step 2 ACTIVE immediately, so step 2's grants (ability.b) are
            // already unlocked here — they are not gated behind step 2's OWN objective too.
            var rounds = new[] { RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f) };
            var state = RampController.Fold(rounds, FourSteps());

            Assert.AreEqual(2, state.StepNumber);
            Assert.IsFalse(state.IsComplete);
            CollectionAssert.Contains(state.UnlockedAbilityKeys, "ability.a");
            CollectionAssert.Contains(state.UnlockedAbilityKeys, "ability.b");
            CollectionAssert.DoesNotContain(state.UnlockedAbilityKeys, "ability.c");
        }

        [Test]
        public void Fold_AbilityTalliesNeverClearStep2_OnlyBank20Does()
        {
            // Step 2 used to also clear on two connected Headbutts. Headbutt is retired and fixed kits make
            // ability use meaningless as a gate, so no tally, however large, may advance the ramp.
            var rounds = new[]
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior,
                    abilities: new[] { RampGoalFixtures.Tally("ability.headbutt", 30, 20) }),
            };
            var state = RampController.Fold(rounds, FourSteps());
            Assert.AreEqual(2, state.StepNumber, "Ability tallies are not a ramp route; only banking 20 clears step 2.");
            // Step 2 is active (its own grant, ability.b, is held); step 3's grant must not open.
            CollectionAssert.DoesNotContain(state.UnlockedAbilityKeys, "ability.c");
        }

        [Test]
        public void Fold_Bank20Cumulative_ClearsStep2()
        {
            var rounds = new[]
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),
            };
            var state = RampController.Fold(rounds, FourSteps());
            Assert.AreEqual(3, state.StepNumber);
        }

        [Test]
        public void Fold_Bank19_IsNotEnoughForStep2()
        {
            var rounds = new[]
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 9f),
            };
            var state = RampController.Fold(rounds, FourSteps());
            Assert.AreEqual(2, state.StepNumber, "19 banked in total must not satisfy 'bank 20'.");
        }

        [Test]
        public void Fold_Steal5Cumulative_AdvancesToStep4_AndOpensEveryClassAtOnce()
        {
            var rounds = new[]
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 20f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f),
            };
            var state = RampController.Fold(rounds, FourSteps());
            Assert.AreEqual(4, state.StepNumber);
            Assert.IsFalse(state.IsComplete);
            foreach (var cls in new[] { ChickenClass.Fatty, ChickenClass.Speedy, ChickenClass.Assassin })
                CollectionAssert.Contains(state.UnlockedRoleKeys, UnlockKeyTable.RoleKey(cls), $"{cls} is on offer from the start of step 4");
        }

        [Test]
        public void Fold_Step4_ALegacyRoundWithNoKit_ClaimsEveryKitOfItsClass_AndTheThirdClassCompletes()
        {
            var toStep4 = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 20f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f),
            };

            var withFatty = new List<RoundOutcome>(toStep4) { RampGoalFixtures.RoundFor(ChickenClass.Fatty) };
            var afterFatty = RampController.Fold(withFatty, FourSteps());
            Assert.AreEqual(2, afterFatty.ChainDone, "A kit-less Fatty line claims both Fatty kits.");
            Assert.IsFalse(afterFatty.IsComplete);

            var withSpeedy = new List<RoundOutcome>(withFatty) { RampGoalFixtures.RoundFor(ChickenClass.Speedy) };
            Assert.IsFalse(RampController.Fold(withSpeedy, FourSteps()).IsComplete, "Opening Assassin is not the same as having played as Assassin.");

            var withAssassin = new List<RoundOutcome>(withSpeedy) { RampGoalFixtures.RoundFor(ChickenClass.Assassin) };
            var complete = RampController.Fold(withAssassin, FourSteps());
            Assert.IsTrue(complete.IsComplete);
            Assert.AreEqual(RampController.StepCount, complete.StepNumber);
        }

        [Test]
        public void Fold_CannotAdvancePastTheLastStep_AndCompletionNeverGoesOutOfRange()
        {
            // Overwhelming stats far beyond every threshold, funnelled through the full step-4
            // sequence — the ramp must still cap at exactly StepCount and never throw.
            var rounds = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 1000f, stolen: 1000f),
                RampGoalFixtures.RoundFor(ChickenClass.Fatty, banked: 1000f),
                RampGoalFixtures.RoundFor(ChickenClass.Speedy, banked: 1000f),
                RampGoalFixtures.RoundFor(ChickenClass.Assassin, banked: 1000f),
            };

            RampState state = null;
            Assert.DoesNotThrow(() => state = RampController.Fold(rounds, FourSteps()));
            Assert.IsTrue(state.IsComplete);
            Assert.AreEqual(RampController.StepCount, state.StepNumber);
            Assert.LessOrEqual(state.StepNumber, RampController.StepCount, "StepNumber must never exceed StepCount.");
        }

        [Test]
        public void Fold_FewerThanFourUsableSteps_CapsGracefully_NeverClaimsCompletion()
        {
            var threeSteps = FourSteps().Take(3).ToArray();
            var rounds = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 20f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f),
            };

            RampState state = null;
            Assert.DoesNotThrow(() => state = RampController.Fold(rounds, threeSteps));
            Assert.AreEqual(3, state.StepNumber);
            Assert.IsFalse(state.IsComplete, "A ramp with only 3 usable steps configured must never claim completion.");
        }

        // ---- kits ------------------------------------------------------------------------

        private static List<RoundOutcome> ToStep4() => new List<RoundOutcome>
        {
            RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 20f, variantKey: RampGoalFixtures.Enforcer),
            RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f, variantKey: RampGoalFixtures.Enforcer),
        };

        // ---- step 4: the player chooses (D7a) ----

        private static readonly (ChickenClass Cls, string Kit)[] SixKits =
        {
            (ChickenClass.Fatty, RampGoalFixtures.Hoarder), (ChickenClass.Fatty, RampGoalFixtures.Bulwark),
            (ChickenClass.Speedy, RampGoalFixtures.Slippery), (ChickenClass.Speedy, RampGoalFixtures.Featherfoot),
            (ChickenClass.Assassin, RampGoalFixtures.Spoiler), (ChickenClass.Assassin, RampGoalFixtures.Thief),
        };

        private static RoundOutcome Play(string kit)
        {
            foreach (var entry in SixKits)
            {
                if (entry.Kit == kit) return RampGoalFixtures.RoundFor(entry.Cls, variantKey: kit);
            }

            throw new ArgumentException("not one of the six kits: " + kit);
        }

        private static HashSet<string> Offered(RampState state) =>
            new HashSet<string>(state.OfferedGrants.Select(g => g.VariantKey));

        private static List<RoundOutcome> Rounds(IEnumerable<RoundOutcome> start, params string[] kits)
        {
            var rounds = new List<RoundOutcome>(start);
            foreach (string kit in kits) rounds.Add(Play(kit));
            return rounds;
        }

        private static string ClassOf(string kit) => UnlockKeyTable.RoleKey(SixKits.First(k => k.Kit == kit).Cls);

        [Test]
        public void Fold_Step4_OffersTheSignatureKitOfEveryClass()
        {
            var state = RampController.Fold(ToStep4(), FourSteps());

            CollectionAssert.AreEquivalent(new[] { RampGoalFixtures.Hoarder, RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler }, Offered(state),
                "Classes first: the first kit of every class is on offer when step 4 starts.");
            foreach (string kit in new[] { RampGoalFixtures.Hoarder, RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler })
                CollectionAssert.Contains(state.UnlockedVariantKeys, kit, $"{kit} is on offer, so it is open");
            foreach (string kit in new[] { RampGoalFixtures.Bulwark, RampGoalFixtures.Featherfoot, RampGoalFixtures.Thief })
                CollectionAssert.DoesNotContain(state.UnlockedVariantKeys, kit, $"{kit} waits for its signature kit");

            Assert.AreEqual(string.Empty, state.LastClaimedRoleKey, "No round with a step 4 kit yet.");
            Assert.AreEqual(0, state.ChainDone);
            Assert.AreEqual(6, state.ChainTotal);
            Assert.IsFalse(state.IsComplete);
        }

        [Test]
        public void Fold_Step4_HoldsBackTheClassJustPlayed_ForOneRound()
        {
            // The plan's worked example (1.2), one round at a time: the offers after each claim.
            var steps = new (string Played, string[] OfferedAfter)[]
            {
                (RampGoalFixtures.Slippery, new[] { RampGoalFixtures.Hoarder, RampGoalFixtures.Spoiler }),                  // Featherfoot waits
                (RampGoalFixtures.Spoiler, new[] { RampGoalFixtures.Hoarder, RampGoalFixtures.Featherfoot }),               // Thief waits
                (RampGoalFixtures.Hoarder, new[] { RampGoalFixtures.Featherfoot, RampGoalFixtures.Thief }),                 // Bulwark waits
                (RampGoalFixtures.Thief, new[] { RampGoalFixtures.Featherfoot, RampGoalFixtures.Bulwark }),
                (RampGoalFixtures.Bulwark, new[] { RampGoalFixtures.Featherfoot }),
            };

            var rounds = ToStep4();
            foreach (var step in steps)
            {
                rounds.Add(Play(step.Played));
                var state = RampController.Fold(rounds, FourSteps());
                CollectionAssert.AreEquivalent(step.OfferedAfter, Offered(state), $"offers after {step.Played}");
                Assert.AreEqual(ClassOf(step.Played), state.LastClaimedRoleKey, $"the class just played after {step.Played}");
                Assert.IsFalse(state.IsComplete);
            }

            rounds.Add(Play(RampGoalFixtures.Featherfoot));
            var done = RampController.Fold(rounds, FourSteps());
            Assert.IsTrue(done.IsComplete, "The sixth kit completes it: always six rounds, never a dead end.");
            CollectionAssert.IsEmpty(done.OfferedGrants);
            Assert.AreEqual(string.Empty, done.LastClaimedRoleKey);
        }

        [Test]
        public void Fold_Step4_OffersTheLastClassAtOnce_WhenNoOtherClassHasKitsLeft()
        {
            // Fatty and Speedy are finished; Spoiler was the last claim, so Thief would be held back if anything else were left.
            var rounds = Rounds(ToStep4(), RampGoalFixtures.Hoarder, RampGoalFixtures.Slippery, RampGoalFixtures.Bulwark,
                RampGoalFixtures.Featherfoot, RampGoalFixtures.Spoiler);

            var state = RampController.Fold(rounds, FourSteps());
            CollectionAssert.AreEquivalent(new[] { RampGoalFixtures.Thief }, Offered(state));
            Assert.AreEqual(ClassOf(RampGoalFixtures.Spoiler), state.LastClaimedRoleKey);
            Assert.AreEqual(5, state.ChainDone);
        }

        private static ProgressionUnlocks.RampView ViewOf(RampState state) =>
            new ProgressionUnlocks.RampView(state.StepNumber, state.IsComplete, state.UnlockedAbilityKeys, state.UnlockedRoleKeys,
                string.Empty, string.Empty, string.Empty, "ramp.other_chickens", state.UnlockedVariantKeys, state.OfferedGrants,
                state.LastClaimedRoleKey, 0f, state.ChainDone, state.ChainTotal, state.PrerequisiteVariants);

        [Test]
        public void RampView_NamesTheUnplayedFirstKit_ForALockedSecondKit_AndNothingElse()
        {
            var fresh = ViewOf(RampController.Fold(ToStep4(), FourSteps()));
            Assert.AreEqual(RampGoalFixtures.Spoiler, fresh.PrerequisiteVariantKey(RampGoalFixtures.Thief), "Thief opens only after Spoiler was played");
            Assert.AreEqual(RampGoalFixtures.Hoarder, fresh.PrerequisiteVariantKey(RampGoalFixtures.Bulwark));
            Assert.AreEqual(RampGoalFixtures.Slippery, fresh.PrerequisiteVariantKey(RampGoalFixtures.Featherfoot));
            Assert.AreEqual(string.Empty, fresh.PrerequisiteVariantKey(RampGoalFixtures.Hoarder), "a signature kit is on offer, not queued");
            Assert.AreEqual(string.Empty, fresh.PrerequisiteVariantKey(null));
            Assert.AreEqual(string.Empty, fresh.PrerequisiteVariantKey("passive.unknown"));

            // Spoiler claimed: Thief is held only because Assassin was just played, so nothing is named.
            var held = ViewOf(RampController.Fold(Rounds(ToStep4(), RampGoalFixtures.Spoiler), FourSteps()));
            Assert.AreEqual(string.Empty, held.PrerequisiteVariantKey(RampGoalFixtures.Thief));
            Assert.AreEqual(RampGoalFixtures.Hoarder, held.PrerequisiteVariantKey(RampGoalFixtures.Bulwark), "other classes are unaffected");

            Assert.AreEqual(string.Empty, ViewOf(RampController.Fold(Rounds(ToStep4(), RampGoalFixtures.Spoiler, RampGoalFixtures.Hoarder), FourSteps()))
                .PrerequisiteVariantKey(RampGoalFixtures.Bulwark), "Hoarder claimed: Bulwark is no longer queued behind it");
            Assert.AreEqual(string.Empty, RampView_Empty().PrerequisiteVariantKey(RampGoalFixtures.Thief));
        }

        private static ProgressionUnlocks.RampView RampView_Empty() => ProgressionUnlocks.RampView.Empty;

        [Test]
        public void Fold_Step4_EveryPlayOrder_CompletesInSixRounds_AndNeverClosesAnOpenKit()
        {
            int finished = 0;
            Walk(ToStep4(), 0, new HashSet<string>());

            // Offers are 3, then 2 or 3, ... : the walk must have reached the end by more than one road.
            Assert.Greater(finished, 1, "the walk visited no complete play order");

            void Walk(List<RoundOutcome> rounds, int claimed, HashSet<string> openBefore)
            {
                var state = RampController.Fold(rounds, FourSteps());
                foreach (string kit in openBefore)
                    CollectionAssert.Contains(state.UnlockedVariantKeys, kit, $"{kit} was open and closed again after {claimed} claim(s)");
                if (claimed == SixKits.Length)
                {
                    // The chain counters exist only while step 4 runs: a complete ramp reports none.
                    Assert.IsTrue(state.IsComplete, "six claims complete the ramp whatever the order");
                    finished++;
                    return;
                }

                Assert.AreEqual(claimed, state.ChainDone, "each round with an offered kit claims exactly one kit");
                Assert.IsFalse(state.IsComplete, $"complete after only {claimed} claim(s)");
                var offered = state.OfferedGrants.ToList();
                Assert.IsNotEmpty(offered, $"dead end after {claimed} claim(s): nothing is on offer");

                if (state.LastClaimedRoleKey.Length > 0 && offered.Any(g => g.RoleKey == state.LastClaimedRoleKey))
                    Assert.IsTrue(offered.All(g => g.RoleKey == state.LastClaimedRoleKey),
                        "a kit of the class claimed last is offered only when nothing else is");

                var openNow = new HashSet<string>(state.UnlockedVariantKeys);
                foreach (var grant in offered)
                {
                    var next = new List<RoundOutcome>(rounds) { Play(grant.VariantKey) };
                    Walk(next, claimed + 1, openNow);
                }
            }
        }

        [Test]
        public void Fold_ARoundWithAKitNotOnOffer_ClaimsIt_AndWithdrawsNoOffer()
        {
            // Only reachable with the dev bypass: Bulwark was not on offer, and the round still claims it.
            var before = RampController.Fold(ToStep4(), FourSteps());
            var rounds = Rounds(ToStep4(), RampGoalFixtures.Bulwark);

            var state = RampController.Fold(rounds, FourSteps());
            Assert.AreEqual(1, state.ChainDone);
            CollectionAssert.Contains(state.UnlockedVariantKeys, RampGoalFixtures.Bulwark, "a claimed kit is open");
            CollectionAssert.DoesNotContain(Offered(state), RampGoalFixtures.Bulwark, "a claimed kit is not offered again");
            foreach (var grant in before.OfferedGrants)
                CollectionAssert.Contains(state.UnlockedVariantKeys, grant.VariantKey, $"{grant.VariantKey} was on offer and must stay open");
            CollectionAssert.Contains(Offered(state), RampGoalFixtures.Hoarder, "the signature kit is on offer until it is played");
        }

        [Test]
        public void Fold_Complete_NeedsEveryKit_NotOnlyTheLastGrant()
        {
            var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(RampGoalFixtures.Shipped);
            rounds.RemoveAt(1);                                                       // no Hoarder round; Thief is still played last
            Assert.IsFalse(RampController.Fold(rounds, FourSteps()).IsComplete, "A round with the last kit alone does not finish the ramp.");

            rounds.Add(Play(RampGoalFixtures.Hoarder));
            Assert.IsTrue(RampController.Fold(rounds, FourSteps()).IsComplete);
        }

        [Test]
        public void Fold_AJournalThatWalkedTheOldFixedChain_StaysCompleteAtTheSameRound()
        {
            var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(RampGoalFixtures.Shipped);
            for (int played = 1; played < rounds.Count; played++)
                Assert.IsFalse(RampController.Fold(rounds.Take(played).ToList(), FourSteps()).IsComplete, $"complete after {played} rounds");

            var state = RampController.Fold(rounds, FourSteps());
            Assert.IsTrue(state.IsComplete);
            Assert.AreEqual(rounds.Count - 1, state.CompletedAtRoundIndex, "the Thief round, as before");
        }

        [Test]
        public void Fold_AJournalMidWayThroughTheOldFixedChain_LosesItsPendingSecondKitForOneRound_AcceptedDevOnlyDifference()
        {
            // Pins a DOCUMENTED difference, not a wish (RampController remarks, plan "Old journals"): a dev journal written between
            // batch A (38c2a169) and the offers change (f80696dd) that was mid-step-4 held the next kit of the old fixed chain open.
            // Enforcer, Bully, then a Hoarder round: the old chain would have opened Bulwark. The new rule holds Bulwark back for one
            // round (Fatty was claimed last and the other classes still have kits to offer). No released build had progression,
            // so only dev machines can see this, and strict old-chain preservation was ruled out.
            var rounds = ToStep4();
            rounds.Add(RampGoalFixtures.RoundFor(ChickenClass.Warrior, variantKey: RampGoalFixtures.Bully));
            rounds.Add(Play(RampGoalFixtures.Hoarder));

            var state = RampController.Fold(rounds, FourSteps());

            CollectionAssert.Contains(state.UnlockedVariantKeys, RampGoalFixtures.Hoarder, "Hoarder is claimed");
            CollectionAssert.DoesNotContain(Offered(state), RampGoalFixtures.Hoarder, "a claimed kit is not offered again");
            CollectionAssert.DoesNotContain(state.UnlockedVariantKeys, RampGoalFixtures.Bulwark, "Bulwark is held: the old chain would have opened it");
            CollectionAssert.AreEquivalent(new[] { RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler }, Offered(state));
            Assert.AreEqual(ClassOf(RampGoalFixtures.Hoarder), state.LastClaimedRoleKey);
            Assert.AreEqual(1, state.ChainDone);
        }

        [Test]
        public void Fold_SameRoundsSameResult()
        {
            var rounds = Rounds(ToStep4(), RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler);
            var a = RampController.Fold(rounds, FourSteps());
            var b = RampController.Fold(new List<RoundOutcome>(rounds), FourSteps());

            CollectionAssert.AreEqual(a.OfferedGrants.Select(g => g.VariantKey).ToList(), b.OfferedGrants.Select(g => g.VariantKey).ToList());
            CollectionAssert.AreEqual(a.UnlockedVariantKeys, b.UnlockedVariantKeys);
            CollectionAssert.AreEqual(a.UnlockedRoleKeys, b.UnlockedRoleKeys);
            Assert.AreEqual(a.LastClaimedRoleKey, b.LastClaimedRoleKey);
            Assert.AreEqual(a.ChainDone, b.ChainDone);
            Assert.AreEqual(a.StepNumber, b.StepNumber);
        }

        [Test]
        public void Fold_LastKitMustBePlayedWithItsOwnKit_ThiefNotSpoilerCompletesTheRamp()
        {
            var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(RampGoalFixtures.Shipped);
            rounds.RemoveAt(rounds.Count - 1);                                    // no Thief round
            rounds.Add(RampGoalFixtures.RoundFor(ChickenClass.Assassin, variantKey: RampGoalFixtures.Spoiler));

            Assert.IsFalse(RampController.Fold(rounds, FourSteps()).IsComplete, "Another Assassin kit is not the Thief.");

            rounds.Add(RampGoalFixtures.RoundFor(ChickenClass.Assassin, variantKey: RampGoalFixtures.Thief));
            Assert.IsTrue(RampController.Fold(rounds, FourSteps()).IsComplete);
        }

        [Test]
        public void Fold_LegacyRoundsWithNoKit_SatisfyEveryKitOfTheirClass_SoTheOldRampStaysComplete()
        {
            var legacy = RampGoalFixtures.RoundsThatClearTheCanonicalRamp(RampGoalFixtures.Shipped);
            var state = RampController.Fold(legacy, FourSteps());

            Assert.IsTrue(state.IsComplete, "A profile that finished the old ramp (one round per class) must not be re-locked.");
            Assert.AreEqual(3, state.CompletedAtRoundIndex);
        }

        [Test]
        public void Fold_CompletedAtRoundIndex_IsTheRoundThatCompletedItInTheInputList_AndMinusOneWhileRunning()
        {
            var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(RampGoalFixtures.Shipped);
            var state = RampController.Fold(rounds, FourSteps());
            Assert.IsTrue(state.IsComplete);
            Assert.AreEqual(rounds.Count - 1, state.CompletedAtRoundIndex, "Thief is the last round of the walk.");

            // Rounds after completion do not move it.
            rounds.Add(RampGoalFixtures.RoundFor(ChickenClass.Warrior, variantKey: RampGoalFixtures.Bully));
            Assert.AreEqual(rounds.Count - 2, RampController.Fold(rounds, FourSteps()).CompletedAtRoundIndex);

            Assert.AreEqual(-1, RampController.Fold(rounds.Take(rounds.Count - 2).ToList(), FourSteps()).CompletedAtRoundIndex);
            Assert.AreEqual(-1, RampController.Fold(null, FourSteps()).CompletedAtRoundIndex);

            // A null slot keeps its place in the index.
            var withNull = new List<RoundOutcome> { null };
            withNull.AddRange(RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(RampGoalFixtures.Shipped));
            Assert.AreEqual(withNull.Count - 1, RampController.Fold(withNull, FourSteps()).CompletedAtRoundIndex);
        }

        [Test]
        public void ShippedRamp_FreshProfile_OpensTheWarriorAndTheEnforcerOnly()
        {
            var state = RampController.Fold(Array.Empty<RoundOutcome>(), Config().RampSteps);

            CollectionAssert.AreEqual(new[] { UnlockKeyTable.RoleKey(ChickenClass.Warrior) }, state.UnlockedRoleKeys);
            CollectionAssert.AreEqual(new[] { RampGoalFixtures.Enforcer }, state.UnlockedVariantKeys);
            Assert.AreEqual(1, state.StepNumber);
        }

        [Test]
        public void ShippedRamp_Step2AddsTheBully_Step4OffersTheSignatureKitOfEveryClass()
        {
            var config = Config();
            var afterBank10 = RampController.Fold(new[]
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f, variantKey: RampGoalFixtures.Enforcer),
            }, config.RampSteps);
            CollectionAssert.AreEquivalent(new[] { RampGoalFixtures.Enforcer, RampGoalFixtures.Bully }, afterBank10.UnlockedVariantKeys);

            var rounds = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 20f, variantKey: RampGoalFixtures.Enforcer),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f, variantKey: RampGoalFixtures.Bully),
            };
            var atStep4 = RampController.Fold(rounds, config.RampSteps);
            Assert.AreEqual(4, atStep4.StepNumber);
            foreach (string kit in new[] { RampGoalFixtures.Hoarder, RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler })
                CollectionAssert.Contains(atStep4.UnlockedVariantKeys, kit, $"{kit} is on offer at step 4");
            foreach (string kit in new[] { RampGoalFixtures.Bulwark, RampGoalFixtures.Featherfoot, RampGoalFixtures.Thief })
                CollectionAssert.DoesNotContain(atStep4.UnlockedVariantKeys, kit, $"{kit} waits for a round with its signature kit");
            foreach (var cls in new[] { ChickenClass.Warrior, ChickenClass.Fatty, ChickenClass.Speedy, ChickenClass.Assassin })
                CollectionAssert.Contains(atStep4.UnlockedRoleKeys, UnlockKeyTable.RoleKey(cls), $"{cls} is open at step 4");
        }

        [Test]
        public void ShippedRamp_FreshProfile_WalksTheRampWithKits_InNineRounds()
        {
            // Three Warrior rounds clear steps 1-3 (bank 10, bank 10 more, steal 5), then one round per non-Warrior kit.
            var rounds = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f, variantKey: RampGoalFixtures.Enforcer),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f, variantKey: RampGoalFixtures.Bully),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f, variantKey: RampGoalFixtures.Bully),
                RampGoalFixtures.RoundFor(ChickenClass.Fatty, variantKey: RampGoalFixtures.Hoarder),
                RampGoalFixtures.RoundFor(ChickenClass.Fatty, variantKey: RampGoalFixtures.Bulwark),
                RampGoalFixtures.RoundFor(ChickenClass.Speedy, variantKey: RampGoalFixtures.Slippery),
                RampGoalFixtures.RoundFor(ChickenClass.Speedy, variantKey: RampGoalFixtures.Featherfoot),
                RampGoalFixtures.RoundFor(ChickenClass.Assassin, variantKey: RampGoalFixtures.Spoiler),
                RampGoalFixtures.RoundFor(ChickenClass.Assassin, variantKey: RampGoalFixtures.Thief),
            };

            var state = RampController.Fold(rounds, Config().RampSteps);
            Assert.IsTrue(state.IsComplete);
            Assert.AreEqual(rounds.Count - 1, state.CompletedAtRoundIndex);
            Assert.AreEqual(9, rounds.Count);
            Assert.LessOrEqual(rounds.Count, 12, "A fresh profile must finish the ramp in a short first session.");

            var oneShort = RampController.Fold(rounds.Take(8).ToList(), Config().RampSteps);
            Assert.IsFalse(oneShort.IsComplete, "Without the Thief round the ramp is not done.");
        }

        [Test]
        public void ShippedRampSteps_HasExactlyFourSteps()
        {
            Assert.AreEqual(RampController.StepCount, RampController.UsableSteps(Config().RampSteps).Count);
        }

        [Test]
        public void ShippedRamp_GrantsNoRetiredAbility_AndEveryGrantedKeyIsLive_OnRealData()
        {
            // Replaces "every AbilityCategory is held after step 3": fixed kits (LoadoutMode 0) make ability
            // locks meaningless, so the ramp gates CLASSES only and no category can be expected from it.
            // The rule now: nothing retired is granted and every granted key resolves to a live ability.
            var registry = TestAssets.Load<AbilityRegistrySO>(TestAssets.AbilityRegistryPath);
            var config = Config();

            var rounds = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f),
            };

            var state = RampController.Fold(rounds, config.RampSteps);
            Assert.AreEqual(4, state.StepNumber, "3 clean rounds should reach ramp step 4 on the shipped config.");

            foreach (var step in config.RampSteps)
            {
                foreach (string key in step.AbilityKeysGranted)
                {
                    var ability = registry.All.FirstOrDefault(a => a != null && a.UnlockKey == key);
                    Assert.IsNotNull(ability, $"{step.name} grants '{key}', which no live ability has.");
                    Assert.IsFalse(ability.Retired, $"{step.name} grants '{key}', a retired ability.");
                }
            }

            foreach (string abilityKey in state.UnlockedAbilityKeys)
            {
                var ability = registry.All.FirstOrDefault(a => a != null && a.UnlockKey == abilityKey);
                Assert.IsNotNull(ability, $"Ramp grants '{abilityKey}', which no live ability has.");
                Assert.IsFalse(ability.Retired, $"Ramp grants '{abilityKey}', a retired ability.");
            }
        }

        [Test]
        public void FreshProfile_WalksTheShippedRamp_LegacyRoundsWithoutKits_InAtMostTwelveRounds()
        {
            var config = Config();
            var rounds = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),                                        // -> step2
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 10f),                                        // -> step3
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f),                                          // -> step4 (Fatty)
                RampGoalFixtures.RoundFor(ChickenClass.Fatty),                                                        // -> Speedy
                RampGoalFixtures.RoundFor(ChickenClass.Speedy),                                                       // -> Assassin
                RampGoalFixtures.RoundFor(ChickenClass.Assassin),                                                     // -> complete
            };

            Assert.LessOrEqual(rounds.Count, 12);
            var state = RampController.Fold(rounds, config.RampSteps);
            Assert.IsTrue(state.IsComplete, "A fresh profile playing this exact walk must finish the shipped ramp.");
        }
    }

    // ==== GoalRotation ===================================================================

    public sealed class GoalRotationTests
    {
        // Monday 2026-12-07 (week ordinal 153, so not a mission week with the shipped rhythm of 4).
        private static readonly DateTime Week = new DateTime(2026, 12, 7);

        private static GoalTemplateSO[] Four() => new[]
        {
            RampGoalFixtures.Goal("goal.a", GoalMetric.BankedTotal, (10f, 1), (20f, 2)),
            RampGoalFixtures.Goal("goal.b", GoalMetric.RoundsPlayed, (2f, 1), (4f, 2)),
            RampGoalFixtures.Goal("goal.c", GoalMetric.AbilitiesCast, (3f, 1), (6f, 2)),
            RampGoalFixtures.Goal("goal.d", GoalMetric.AbilitiesConnected, (1f, 1), (2f, 2)),
        };

        private static ProgressionConfigSO MissionConfig(int everyWeeks)
        {
            var cfg = ScriptableObject.CreateInstance<ProgressionConfigSO>();
            cfg.ClassMissionEveryWeeks = everyWeeks;
            return cfg;
        }

        private static GoalTemplateSO Mission() =>
            RampGoalFixtures.Goal("goal.mission", GoalMetric.RoundsAsRole, (5f, 50));

        /// <summary>The Monday of the first week at or after <paramref name="from"/> whose ordinal is a multiple of <paramref name="every"/>.</summary>
        private static DateTime FirstMissionWeek(DateTime from, int every)
        {
            var week = from;
            while (!GoalRotation.IsMissionWeek(week, every)) week = week.AddDays(7);
            return week;
        }

        [Test]
        public void ForWeek_IsDeterministic_ForTheSameWeekAndCatalogue()
        {
            var templates = Four();
            try
            {
                var first = GoalRotation.ForWeek(Week, templates, null);
                var second = GoalRotation.ForWeek(Week, templates, null);
                CollectionAssert.AreEqual(first.Select(x => x.Template.Key).ToList(), second.Select(x => x.Template.Key).ToList());
                CollectionAssert.AreEqual(first.Select(x => x.TierIndex).ToList(), second.Select(x => x.TierIndex).ToList());
            }
            finally { RampGoalFixtures.Destroy(templates); }
        }

        [Test]
        public void ForWeek_AnyDayOfTheWeek_DealsTheSameGoals()
        {
            var templates = Four();
            try
            {
                var monday = GoalRotation.ForWeek(Week, templates, null).Select(x => x.Template.Key).ToList();
                for (int d = 1; d < 7; d++)
                    CollectionAssert.AreEqual(monday, GoalRotation.ForWeek(Week.AddDays(d), templates, null).Select(x => x.Template.Key).ToList());
            }
            finally { RampGoalFixtures.Destroy(templates); }
        }

        [Test]
        public void ForWeek_PicksThreeDistinctTemplates_WhenAtLeastThreeAreUsable()
        {
            var templates = Four();
            try
            {
                var selection = GoalRotation.ForWeek(Week, templates, null);
                Assert.AreEqual(GoalRotation.GoalsPerWeek, selection.Count);
                CollectionAssert.AllItemsAreUnique(selection.Select(x => x.Template.Key).ToList());
                Assert.IsTrue(selection.All(x => !x.IsClassMission));
            }
            finally { RampGoalFixtures.Destroy(templates); }
        }

        [Test]
        public void ForWeek_NeverThrows_ForNullOrEmptyOrAllBrokenCatalogue()
        {
            Assert.DoesNotThrow(() => GoalRotation.ForWeek(Week, null, null));
            Assert.DoesNotThrow(() => GoalRotation.ForWeek(Week, Array.Empty<GoalTemplateSO>(), null));

            var broken = ScriptableObject.CreateInstance<GoalTemplateSO>(); // no key assigned -> Problem() != null
            try
            {
                var result = GoalRotation.ForWeek(Week, new[] { broken, null }, null);
                CollectionAssert.IsEmpty(result);
            }
            finally { Object.DestroyImmediate(broken); }
        }

        [Test]
        public void ForWeek_FewerThanThreeUsableTemplates_ReturnsWhatIsAvailable()
        {
            var templates = new[] { RampGoalFixtures.Goal("goal.only", GoalMetric.BankedTotal, (10f, 1)) };
            try
            {
                Assert.AreEqual(1, GoalRotation.ForWeek(Week, templates, null).Count);
            }
            finally { RampGoalFixtures.Destroy(templates); }
        }

        [Test]
        public void ForWeek_AppendingATemplateWithALaterStart_NeverRedealsAnEarlierWeek()
        {
            var baseline = Four();
            var appended = Four().Concat(new[]
            {
                RampGoalFixtures.Goal("goal.later", GoalMetric.BankedTotal, (50f, 9)),
            }).ToArray();
            appended[4].ActiveFromDay = "2027-03-01"; // a Monday
            try
            {
                for (var week = Week; week < new DateTime(2027, 3, 1); week = week.AddDays(7))
                {
                    var before = GoalRotation.ForWeek(week, baseline, null).Select(x => (x.Template.Key, x.TierIndex)).ToList();
                    var after = GoalRotation.ForWeek(week, appended, null).Select(x => (x.Template.Key, x.TierIndex)).ToList();
                    CollectionAssert.AreEqual(before, after, $"The week of {week:yyyy-MM-dd} was re-dealt by appending a later template.");
                }

                bool later = false;
                for (var week = new DateTime(2027, 3, 1); week < new DateTime(2027, 6, 1) && !later; week = week.AddDays(7))
                    later = GoalRotation.ForWeek(week, appended, null).Any(x => x.Template.Key == "goal.later");
                Assert.IsTrue(later, "Precondition: from its start the appended template does enter the rotation.");
            }
            finally { RampGoalFixtures.Destroy(baseline); RampGoalFixtures.Destroy(appended); }
        }

        [Test]
        public void ForWeek_ARetiredTemplate_IsNotDealtFromItsRetiredDay_ButStillBefore()
        {
            var templates = Four();
            templates[0].RetiredFromDay = "2027-01-04"; // a Monday
            try
            {
                bool dealtBefore = false;
                for (var week = Week; week < new DateTime(2027, 1, 4); week = week.AddDays(7))
                    dealtBefore |= GoalRotation.ForWeek(week, templates, null).Any(x => x.Template.Key == "goal.a");
                Assert.IsTrue(dealtBefore, "Before its retired day a template is still dealt.");

                for (var week = new DateTime(2027, 1, 4); week < new DateTime(2027, 4, 1); week = week.AddDays(7))
                    Assert.IsFalse(GoalRotation.ForWeek(week, templates, null).Any(x => x.Template.Key == "goal.a"),
                        $"goal.a was dealt in the week of {week:yyyy-MM-dd}, after it was retired.");
            }
            finally { RampGoalFixtures.Destroy(templates); }
        }

        [Test]
        public void ForWeek_ATemplateNotYetActive_IsNeverDealtOrCounted()
        {
            var templates = Four();
            templates[1].ActiveFromDay = "2027-06-07";
            try
            {
                for (var week = Week; week < new DateTime(2027, 6, 7); week = week.AddDays(7))
                    Assert.IsFalse(GoalRotation.ForWeek(week, templates, null).Any(x => x.Template.Key == "goal.b"));
            }
            finally { RampGoalFixtures.Destroy(templates); }
        }

        [Test]
        public void ClassMission_IsDealtEveryNthWeek_AsTheLastGoal_WithTwoNormalGoals()
        {
            var templates = Four().Concat(new[] { Mission() }).ToArray();
            var cfg = MissionConfig(4);
            try
            {
                var missionWeek = FirstMissionWeek(Week, 4);
                var selection = GoalRotation.ForWeek(missionWeek, templates, cfg);

                Assert.AreEqual(GoalRotation.GoalsPerWeek, selection.Count);
                Assert.IsTrue(selection[2].IsClassMission, "The mission is the last of the three.");
                Assert.AreEqual("goal.mission", selection[2].Template.Key);
                Assert.IsNotNull(selection[2].RoleKey);
                CollectionAssert.Contains(UnlockKeyTable.RoleKeys, selection[2].RoleKey);
                Assert.IsFalse(selection[0].IsClassMission);
                Assert.IsFalse(selection[1].IsClassMission);

                for (int w = 1; w < 4; w++)
                {
                    var plain = GoalRotation.ForWeek(missionWeek.AddDays(7 * w), templates, cfg);
                    Assert.IsFalse(plain.Any(x => x.IsClassMission), $"Week +{w} must not carry a mission.");
                    Assert.AreEqual(3, plain.Count);
                }
                Assert.IsTrue(GoalRotation.ForWeek(missionWeek.AddDays(28), templates, cfg).Any(x => x.IsClassMission), "Every 4th week.");
            }
            finally { RampGoalFixtures.Destroy(templates); Object.DestroyImmediate(cfg); }
        }

        [Test]
        public void ClassMission_CyclesThroughEveryClass_AndNeverAppearsInAdjacentWeeks_AcrossYearBoundaries()
        {
            foreach (int every in new[] { 2, 3, 4, 5 })
            {
                var seen = new List<string>();
                bool previousWasMission = false;
                // Four years of weeks, spanning the 2026/2027, 2027/2028 and 2028/2029 seams (and a 53-week ISO year).
                for (var week = new DateTime(2026, 11, 30); week < new DateTime(2030, 12, 30); week = week.AddDays(7))
                {
                    bool mission = GoalRotation.IsMissionWeek(week, every);
                    Assert.IsFalse(mission && previousWasMission, $"every={every}: two mission weeks are adjacent at {week:yyyy-MM-dd}.");
                    previousWasMission = mission;
                    if (mission) seen.Add(GoalRotation.MissionRoleFor(week, every));
                    else Assert.IsNull(GoalRotation.MissionRoleFor(week, every));
                }

                CollectionAssert.IsSubsetOf(UnlockKeyTable.RoleKeys, seen.Distinct().ToList(), $"every={every}: a class was never named.");
                for (int i = 0; i < seen.Count; i++)
                    Assert.AreEqual(seen[i], seen[i % UnlockKeyTable.RoleKeys.Count], $"every={every}: the class order must be a fixed cycle.");
            }
        }

        [Test]
        public void ClassMission_WeekOrdinal_IsContinuousAcrossTheYearBoundary_UnlikeTheIsoWeekNumber()
        {
            // 2026-12-28 is ISO week 53 of 2026; 2027-01-04 is ISO week 1 of 2027: the ISO number resets, the ordinal must not.
            var last = new DateTime(2026, 12, 28);
            var first = new DateTime(2027, 1, 4);
            Assert.AreEqual(GoalRotation.WeekOrdinal(last) + 1, GoalRotation.WeekOrdinal(first));
            Assert.AreEqual(0, GoalRotation.WeekOrdinal(new DateTime(2024, 1, 1)));
            Assert.AreEqual(0, GoalRotation.WeekOrdinal(new DateTime(2024, 1, 7)), "Any day of the week gives the week's ordinal.");
            Assert.AreEqual(-1, GoalRotation.WeekOrdinal(new DateTime(2023, 12, 25)));
        }

        [Test]
        public void ClassMission_IsOff_WhenNoConfigOrBelowTwo_AndAMissionTemplateNeverEntersTheNormalPool()
        {
            var templates = Four().Concat(new[] { Mission() }).ToArray();
            var cfg = MissionConfig(2);
            try
            {
                for (var week = Week; week < Week.AddDays(7 * 12); week = week.AddDays(7))
                {
                    Assert.IsFalse(GoalRotation.ForWeek(week, templates, null).Any(x => x.Template.Key == "goal.mission"), "No config, no mission.");
                    Assert.IsFalse(GoalRotation.IsMissionWeek(week, 1), "An every-1 rhythm would make every week a mission week.");
                    Assert.IsFalse(GoalRotation.IsMissionWeek(week, 0));
                }
            }
            finally { RampGoalFixtures.Destroy(templates); Object.DestroyImmediate(cfg); }
        }

        [Test]
        public void ShippedGoalTemplates_HasAtLeastThreeUsableTemplates()
        {
            var usable = Config().GoalTemplates?.Where(t => t != null && t.Problem() == null).ToList();
            Assert.IsNotNull(usable);
            Assert.GreaterOrEqual(usable.Count, GoalRotation.GoalsPerWeek);
        }

        [Test]
        public void ShippedCatalogue_DealsThreeGoalsEveryWeekFromItsStart_AndTheMissionRoundsAreAsTheClass()
        {
            var config = Config();
            int missions = 0;
            for (var week = new DateTime(2026, 11, 30); week < new DateTime(2027, 11, 29); week = week.AddDays(7))
            {
                var selection = GoalRotation.ForWeek(week, config.GoalTemplates, config);
                Assert.AreEqual(GoalRotation.GoalsPerWeek, selection.Count, $"The week of {week:yyyy-MM-dd} must deal three goals.");
                CollectionAssert.AllItemsAreUnique(selection.Select(x => x.Template.Key).ToList());
                missions += selection.Count(x => x.IsClassMission);
            }
            Assert.AreEqual(13, missions, "One mission in four weeks over a 52-week year.");
        }

        [Test]
        public void ShippedCatalogue_DealsNothingBeforeItsStart()
        {
            var config = Config();
            CollectionAssert.IsEmpty(GoalRotation.ForWeek(new DateTime(2026, 11, 23), config.GoalTemplates, config),
                "Weeks before the re-baseline deal no goals, so nothing is paid retroactively.");
        }
    }

    // ==== DailyTask =======================================================================

    public sealed class DailyTaskTests
    {
        private const string Day = "2026-12-08"; // after the catalogue's ActiveFromDay

        [Test]
        public void ForDay_IsDeterministic()
        {
            Assert.AreEqual(DailyTask.ForDay(Day).Key, DailyTask.ForDay(Day).Key);
        }

        [Test]
        public void ForDay_NeverThrows_ForNullOrEmptyKey_AndGivesNoTaskThere()
        {
            Assert.DoesNotThrow(() => DailyTask.ForDay(null));
            Assert.DoesNotThrow(() => DailyTask.ForDay(string.Empty));
            Assert.IsNull(DailyTask.ForDay(string.Empty), "No usable day, no task.");
        }

        [Test]
        public void ForDay_BeforeTheCatalogueStarted_DealsNothing()
        {
            Assert.IsNull(DailyTask.ForDay("2026-11-29"));
            Assert.IsNotNull(DailyTask.ForDay("2026-11-30"));
        }

        [Test]
        public void ForDay_EveryTemplateIsDealtOnSomeDay()
        {
            var seen = new HashSet<string>();
            for (var day = new DateTime(2026, 11, 30); day < new DateTime(2027, 11, 30); day = day.AddDays(1))
                seen.Add(DailyTask.ForDay(ProgressionCalendar.FormatDay(day)).Key);

            // A template retired on its own start day (daily.hits_3) is never dealt: only the ones active that year.
            var dealable = DailyTask.Templates.Where(t => t.IsActiveOn("2026-11-30") || t.IsActiveOn("2027-11-29")).Select(t => t.Key).ToList();
            CollectionAssert.AreEquivalent(dealable, seen);
            CollectionAssert.DoesNotContain(seen, "daily.hits_3", "Hits landed are kit-bound (ARCH-PRG-07): that daily is retired.");
        }

        [Test]
        public void ForDay_AppendingATemplateWithALaterStart_NeverRedealsAnEarlierDay()
        {
            var baseline = DailyTask.Templates.ToList();
            var appended = new List<DailyTask.Template>(baseline)
            {
                new DailyTask.Template("daily.later", "Later", "Later.", null, activeFromDay: "2027-02-01"),
            };

            for (var day = new DateTime(2026, 11, 30); day < new DateTime(2027, 2, 1); day = day.AddDays(1))
            {
                string key = ProgressionCalendar.FormatDay(day);
                Assert.AreEqual(DailyTask.ForDay(key, baseline).Key, DailyTask.ForDay(key, appended).Key,
                    $"{key} was re-dealt by appending a later template.");
            }

            bool dealt = false;
            for (var day = new DateTime(2027, 2, 1); day < new DateTime(2027, 5, 1) && !dealt; day = day.AddDays(1))
                dealt = DailyTask.ForDay(ProgressionCalendar.FormatDay(day), appended).Key == "daily.later";
            Assert.IsTrue(dealt, "Precondition: from its start the appended template is dealt.");
        }

        [Test]
        public void ForDay_ARetiredTemplate_IsNotDealtFromItsRetiredDay()
        {
            var catalogue = new[]
            {
                new DailyTask.Template("daily.a", "A", "A.", null, "2026-11-30", "2026-12-15"),
                new DailyTask.Template("daily.b", "B", "B.", null, "2026-11-30"),
            };

            for (var day = new DateTime(2026, 12, 15); day < new DateTime(2027, 1, 31); day = day.AddDays(1))
                Assert.AreEqual("daily.b", DailyTask.ForDay(ProgressionCalendar.FormatDay(day), catalogue).Key);
        }

        [Test]
        public void IsSatisfiedBy_IsFalse_ForNullTemplateOrRound()
        {
            var template = DailyTask.Templates[0];
            Assert.IsFalse(DailyTask.IsSatisfiedBy(null, RampGoalFixtures.RoundFor(ChickenClass.Warrior)));
            Assert.IsFalse(DailyTask.IsSatisfiedBy(template, null));
        }

        [Test]
        public void EveryDailyTaskTemplate_IsCompletableAtLastPlace()
        {
            // Every fixture in RampGoalFixtures.RoundFor defaults to placement 4 (last) unless
            // overridden — this test deliberately never overrides it.
            foreach (var template in DailyTask.Templates)
            {
                var round = RampGoalFixtures.RoundFor(ChickenClass.Warrior,
                    banked: 10f, abilities: new[] { RampGoalFixtures.Tally("ability.peck", 10, 3) });
                Assert.IsTrue(DailyTask.IsSatisfiedBy(DailyTask.Resolve(template, Config()), round),
                    $"'{template.Key}' must be completable without placing first.");
            }
        }

        [Test]
        public void MovesTemplate_ReadsTheRoundsAbilityTallies_AcrossAbilities()
        {
            var moves = DailyTask.Templates.Single(t => t.Key == "daily.moves_10");

            var split = RampGoalFixtures.RoundFor(ChickenClass.Fatty, abilities: new[]
            {
                RampGoalFixtures.Tally("ability.a", 6, 1), RampGoalFixtures.Tally("ability.b", 4, 2),
            });
            Assert.IsTrue(DailyTask.IsSatisfiedBy(moves, split), "6 + 4 casts across two moves is 10 moves.");

            var short9 = RampGoalFixtures.RoundFor(ChickenClass.Fatty, abilities: new[] { RampGoalFixtures.Tally("ability.a", 9, 2) });
            Assert.IsFalse(DailyTask.IsSatisfiedBy(moves, short9));
            Assert.IsFalse(DailyTask.IsSatisfiedBy(moves, RampGoalFixtures.RoundFor(ChickenClass.Fatty)), "No tallies: nothing counted.");
        }

        [Test]
        public void Bank10Template_NeedsAtLeastTenBankedInOneRound_AndNeverReadsHits()
        {
            var bank10 = DailyTask.Resolve(DailyTask.Templates.Single(t => t.Key == "daily.bank_10"), Config());
            Assert.AreEqual(1, bank10.Conditions.Length, "A single condition on purpose.");
            Assert.AreEqual(DailyTask.ShippedFromDay, bank10.ActiveFromDay);
            Assert.IsTrue(bank10.IsActiveOn("2026-12-08"));

            Assert.IsTrue(DailyTask.IsSatisfiedBy(bank10, RampGoalFixtures.RoundFor(ChickenClass.Fatty, banked: 10f)), "Exactly 10 counts.");
            Assert.IsTrue(DailyTask.IsSatisfiedBy(bank10, RampGoalFixtures.RoundFor(ChickenClass.Fatty, banked: 25f)));
            Assert.IsFalse(DailyTask.IsSatisfiedBy(bank10, RampGoalFixtures.RoundFor(ChickenClass.Fatty, banked: 9.9f)), "9.9 does not.");
            Assert.IsFalse(DailyTask.IsSatisfiedBy(bank10, RampGoalFixtures.RoundFor(ChickenClass.Fatty, banked: 9f,
                abilities: new[] { RampGoalFixtures.Tally("ability.a", 20, 20) })), "Casts and hits never stand in for banking.");
        }

        [Test]
        public void Bank10Bar_IsTheGoodRoundsGoalsBar_SoTheTwoHomesCannotDiverge()
        {
            var config = Config();
            var goodRounds = config.GoalTemplates.Single(g => g != null && g.Key == DailyTask.GoodRoundsGoalKey);
            Assert.AreEqual(GoalMetric.RoundsBankedAtLeast, goodRounds.Metric);
            Assert.Greater(goodRounds.PerRoundAtLeast, 0f);

            var raw = DailyTask.Templates.Single(t => t.Key == "daily.bank_10");
            Assert.IsTrue(raw.BarFromGoodRounds, "The daily takes its bar from the goal, it does not carry a number.");
            Assert.IsFalse(DailyTask.IsSatisfiedBy(raw, RampGoalFixtures.RoundFor(ChickenClass.Fatty, banked: 1000f)),
                "Unresolved, the placeholder is never met: no literal bar lives in code.");

            var resolved = DailyTask.Resolve(raw, config);
            Assert.AreEqual(goodRounds.PerRoundAtLeast, resolved.Conditions.Single().Value, "One bar, read from the goal asset.");

            // The bar follows the asset: change it on a copy and the daily moves with it.
            var copy = UnityEngine.Object.Instantiate(config);
            var goals = copy.GoalTemplates.Select(g => g != null && g.Key == DailyTask.GoodRoundsGoalKey ? UnityEngine.Object.Instantiate(g) : g).ToArray();
            try
            {
                copy.GoalTemplates = goals;
                goals.Single(g => g != null && g.Key == DailyTask.GoodRoundsGoalKey).PerRoundAtLeast = goodRounds.PerRoundAtLeast + 7f;
                Assert.AreEqual(goodRounds.PerRoundAtLeast + 7f, DailyTask.Resolve(raw, copy).Conditions.Single().Value);
            }
            finally
            {
                foreach (var g in goals) if (g != null && !UnityEditor.AssetDatabase.Contains(g)) UnityEngine.Object.DestroyImmediate(g);
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void HitsTemplate_IsRetiredFromItsFirstDay_SoItIsNeverDealt()
        {
            var hits = DailyTask.Templates.Single(t => t.Key == "daily.hits_3");
            Assert.AreEqual("2026-11-30", hits.RetiredFromDay);
            Assert.IsFalse(hits.IsActiveOn("2026-11-30"));
            Assert.IsFalse(hits.IsActiveOn("2027-06-01"));
        }

        [Test]
        public void PlayARoundTemplate_IsSatisfiedByAnyRound_EvenAnEmptyOne()
        {
            var template = DailyTask.Templates.Single(t => t.Key == "daily.play_a_round");
            var round = RampGoalFixtures.RoundFor(ChickenClass.Warrior);
            Assert.IsTrue(DailyTask.IsSatisfiedBy(template, round));
        }
    }

    // ==== UnlocksFold =====================================================================

    public sealed class UnlocksFoldTests
    {
        private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;
        private static DateTime Start => RampGoalFixtures.Shipped;

        private static ProgressionConfigSO SyntheticConfig(RampStepSO[] rampSteps, GoalTemplateSO[] goals, int dailyBonus = 15)
        {
            var cfg = ScriptableObject.CreateInstance<ProgressionConfigSO>();
            cfg.RampSteps = rampSteps;
            cfg.GoalTemplates = goals;
            cfg.DailyTaskBonus = dailyBonus;
            return cfg;
        }

        /// <summary>A round that satisfies every daily task at once: banks 5, uses 10 moves, lands 3 hits.</summary>
        private static RoundOutcome RichRound(DateTime at, ChickenClass role = ChickenClass.Warrior) =>
            RampGoalFixtures.RoundFor(role, at: at, placement: 4, banked: 10f,
                abilities: new[] { RampGoalFixtures.Tally("ability.peck", 10, 3) });

        [Test]
        public void Build_WhileRampActive_HidesGoalsAndDailyTask()
        {
            var steps = new[] { RampGoalFixtures.Step("S1", "Bank 10") };
            var cfg = SyntheticConfig(steps, Array.Empty<GoalTemplateSO>());
            try
            {
                var unlocks = UnlocksFold.Build(Array.Empty<RoundOutcome>(), cfg, null, Utc, Start);
                Assert.IsFalse(unlocks.Ramp.IsComplete);
                CollectionAssert.IsEmpty(unlocks.Goals);
                Assert.IsNull(unlocks.TodaysTask);
            }
            finally { RampGoalFixtures.Destroy(cfg, steps[0]); }
        }

        [Test]
        public void Build_NeverThrows_ForNullConfig()
        {
            Assert.DoesNotThrow(() => UnlocksFold.Build(Array.Empty<RoundOutcome>(), null, null, Utc, Start));
        }

        [Test]
        public void Build_RampView_CarriesTheStepKey_TheKitLock_AndTheOffers()
        {
            var config = Config();
            var rounds = new List<RoundOutcome>
            {
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, banked: 20f, variantKey: RampGoalFixtures.Enforcer),
                RampGoalFixtures.RoundFor(ChickenClass.Warrior, stolen: 5f, variantKey: RampGoalFixtures.Bully),
            };

            var ramp = UnlocksFold.Build(rounds, config, null, Utc, Start).Ramp;
            Assert.IsFalse(ramp.IsComplete);
            Assert.AreEqual("ramp.other_chickens", ramp.StepKey);
            Assert.IsTrue(ramp.IsVariantUnlocked(RampGoalFixtures.Enforcer));
            Assert.IsTrue(ramp.IsVariantUnlocked(RampGoalFixtures.Bully));
            Assert.IsTrue(ramp.IsVariantUnlocked(RampGoalFixtures.Hoarder));
            Assert.IsFalse(ramp.IsVariantUnlocked(RampGoalFixtures.Bulwark));
            Assert.IsFalse(ramp.IsVariantUnlocked(null));
            CollectionAssert.AreEquivalent(new[] { RampGoalFixtures.Hoarder, RampGoalFixtures.Slippery, RampGoalFixtures.Spoiler }, ramp.OfferedVariantKeys);
            Assert.IsTrue(ramp.IsVariantOffered(RampGoalFixtures.Hoarder));
            Assert.IsFalse(ramp.IsVariantOffered(RampGoalFixtures.Bulwark), "waits for its signature kit");
            Assert.IsFalse(ramp.IsVariantOffered(RampGoalFixtures.Enforcer), "played already: open, not offered");
            Assert.IsFalse(ramp.IsVariantOffered(null));
            foreach (var cls in new[] { ChickenClass.Fatty, ChickenClass.Speedy, ChickenClass.Assassin })
                Assert.IsTrue(ramp.IsRoleOffered(UnlockKeyTable.RoleKey(cls)), $"{cls} has a kit on offer");
            Assert.IsFalse(ramp.IsRoleOffered(UnlockKeyTable.RoleKey(ChickenClass.Warrior)), "Warrior has nothing left to offer");
            Assert.IsFalse(ramp.IsRoleOffered(string.Empty));

            var done = UnlocksFold.Build(RampGoalFixtures.RoundsThatClearTheCanonicalRampWithKits(Start), SyntheticFromShipped(config), null, Utc, Start).Ramp;
            Assert.IsTrue(done.IsComplete);
            Assert.AreEqual(string.Empty, done.StepKey, "Nothing to show once the ramp is complete.");
            Assert.IsTrue(done.IsVariantUnlocked(RampGoalFixtures.Thief), "Every kit is open once the ramp is complete.");
            CollectionAssert.IsEmpty(done.OfferedVariantKeys, "Nothing is on offer once the ramp is complete.");
            Assert.IsFalse(done.IsRoleOffered(UnlockKeyTable.RoleKey(ChickenClass.Fatty)));
        }

        private static ProgressionConfigSO SyntheticFromShipped(ProgressionConfigSO shipped) =>
            SyntheticConfig(RampGoalFixtures.CanonicalSteps(), shipped.GoalTemplates);

        [Test]
        public void Build_OncePostRamp_ReturningProfile_GetsThreeGoalsAndADailyTask_CompletableWhileLosing()
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var goals = new[]
            {
                RampGoalFixtures.Goal("goal.bank", GoalMetric.BankedTotal, (10f, 40)),
                RampGoalFixtures.Goal("goal.moves", GoalMetric.AbilitiesCast, (10f, 40)),
                RampGoalFixtures.Goal("goal.play", GoalMetric.RoundsPlayed, (2f, 40)),
            };
            var cfg = SyntheticConfig(steps, goals);
            try
            {
                // Clear the ramp first (a "returning" profile), then play two MORE losing rounds this
                // same week — both last place — that between them satisfy every goal above.
                var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRamp(Start);
                var clearedOnly = UnlocksFold.Build(rounds, cfg, null, Utc, Start.AddMinutes(3));
                Assert.IsTrue(clearedOnly.Ramp.IsComplete, "Test setup: the fixture round history must clear the ramp.");

                rounds.Add(RampGoalFixtures.RoundFor(ChickenClass.Warrior, at: Start.AddMinutes(4), placement: 4, banked: 10f,
                    abilities: new[] { RampGoalFixtures.Tally("ability.peck", 10, 2) }));
                rounds.Add(RampGoalFixtures.RoundFor(ChickenClass.Warrior, at: Start.AddMinutes(5), placement: 4, banked: 1f));

                var unlocks = UnlocksFold.Build(rounds, cfg, null, Utc, Start.AddMinutes(5));
                Assert.IsTrue(unlocks.Ramp.IsComplete);
                Assert.AreEqual(GoalRotation.GoalsPerWeek, unlocks.Goals.Count);
                Assert.IsTrue(unlocks.Goals.All(g => g.Completed),
                    "Every one of the week's goals must be completable while losing every round.");
                Assert.IsNotNull(unlocks.TodaysTask);
                Assert.AreEqual(cfg.DailyTaskBonus, unlocks.TodaysTask.GrainReward, "The daily card shows what it pays.");
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); RampGoalFixtures.Destroy(goals); }
        }

        [Test]
        public void Goals_CountOnlyRoundsAfterTheRoundThatCompletedTheRamp_ShownAndPaidAlike()
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var goals = new[] { RampGoalFixtures.Goal("goal.play", GoalMetric.RoundsPlayed, (6f, 40)) };
            var cfg = SyntheticConfig(steps, goals, dailyBonus: 15);
            try
            {
                var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRamp(Start);   // 4 rounds, the ramp completes on the 4th
                rounds.Add(RichRound(Start.AddMinutes(10)));
                rounds.Add(RichRound(Start.AddMinutes(11)));

                var unlocks = UnlocksFold.Build(rounds, cfg, null, Utc, Start.AddMinutes(11));
                var goal = unlocks.Goals.Single();
                Assert.AreEqual(2f, goal.Progress, "The four ramp rounds are not goal progress: only the two after it.");
                Assert.IsFalse(goal.Completed);

                // Six rounds were played in all: counting the ramp's own would have paid 40.
                Assert.AreEqual(15, UnlocksFold.ComputeBonusGrain(rounds, cfg, null, Utc),
                    "Only the daily is paid (15); the 6-round goal is not met by the 2 post-ramp rounds.");

                rounds.Add(RichRound(Start.AddMinutes(12)));
                rounds.Add(RichRound(Start.AddMinutes(13)));
                rounds.Add(RichRound(Start.AddMinutes(14)));
                rounds.Add(RichRound(Start.AddMinutes(15)));

                var later = UnlocksFold.Build(rounds, cfg, null, Utc, Start.AddMinutes(15));
                Assert.AreEqual(6f, later.Goals.Single().Progress);
                Assert.IsTrue(later.Goals.Single().Completed);
                Assert.AreEqual(55, UnlocksFold.ComputeBonusGrain(rounds, cfg, null, Utc), "Goal 40 + daily 15 once the shown goal is met.");
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); RampGoalFixtures.Destroy(goals); }
        }

        private static float GoodRoundsProgress(float bar, params float[] banked)
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var goal = RampGoalFixtures.Goal("goal.good", GoalMetric.RoundsBankedAtLeast, (3f, 40));
            goal.PerRoundAtLeast = bar;
            var goals = new[] { goal };
            var cfg = SyntheticConfig(steps, goals);
            try
            {
                var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRamp(Start);
                for (int i = 0; i < banked.Length; i++)
                    rounds.Add(RampGoalFixtures.RoundFor(ChickenClass.Warrior, at: Start.AddMinutes(10 + i), placement: 4, banked: banked[i]));
                // A template with no bar is invalid (Problem()), so the fold refuses to deal it: no goal, no progress.
                return UnlocksFold.Build(rounds, cfg, null, Utc, Start.AddMinutes(10 + banked.Length))
                    .Goals.Select(g => g.Progress).DefaultIfEmpty(0f).Single();
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); RampGoalFixtures.Destroy(goals); }
        }

        [Test]
        public void RoundsBankedAtLeast_CountsEachRoundAtTheBar_ExactlyTenCounts_NineNineDoesNot()
        {
            Assert.AreEqual(1f, GoodRoundsProgress(10f, 10f), "A round banking exactly 10 counts.");
            Assert.AreEqual(0f, GoodRoundsProgress(10f, 9.9f), "9.9 does not.");
            Assert.AreEqual(2f, GoodRoundsProgress(10f, 25f, 3f, 10f, 9.9f), "One per round, never the banked amount: 25 is one good round, not 2.5.");
        }

        [Test]
        public void RoundsBankedAtLeast_WithNoBar_CountsNothingRatherThanEveryRound()
        {
            Assert.AreEqual(0f, GoodRoundsProgress(0f, 10f, 50f), "A missing bar counts nothing.");
        }

        [Test]
        public void GoalProblem_RequiresABarForRoundsBankedAtLeast_AndForbidsItElsewhere()
        {
            var good = RampGoalFixtures.Goal("goal.good", GoalMetric.RoundsBankedAtLeast, (3f, 40));
            var bank = RampGoalFixtures.Goal("goal.bank", GoalMetric.BankedTotal, (10f, 40));
            try
            {
                good.PerRoundAtLeast = 0f;
                Assert.IsNotNull(good.Problem(), "No bar, no goal.");
                good.PerRoundAtLeast = 10f;
                Assert.IsNull(good.Problem());
                bank.PerRoundAtLeast = 10f;
                Assert.IsNotNull(bank.Problem(), "Only the per-round metric may carry a bar.");
                bank.PerRoundAtLeast = 0f;
                Assert.IsNull(bank.Problem());

                good.PerRoundAtLeast = float.NaN;
                Assert.IsNotNull(good.Problem(), "A NaN bar is no bar.");
                bank.PerRoundAtLeast = float.NaN;
                StringAssert.DoesNotContain("needs a positive", bank.Problem(),
                    "A non-bar metric with a NaN bar is reported as 'only for RoundsBankedAtLeast', not as 'needs a bar'.");
            }
            finally { RampGoalFixtures.Destroy(new[] { good, bank }); }
        }

        [Test]
        public void BonusGrain_IsZeroWhileTheRampRuns_EvenWithRoundsThatWouldSatisfyGoalsAndDailies()
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var goals = new[] { RampGoalFixtures.Goal("goal.play", GoalMetric.RoundsPlayed, (1f, 40)) };
            var cfg = SyntheticConfig(steps, goals);
            try
            {
                var rounds = new List<RoundOutcome> { RichRound(Start), RichRound(Start.AddMinutes(1)) }; // never clears the ramp
                Assert.AreEqual(0, UnlocksFold.ComputeBonusGrain(rounds, cfg, null, Utc));
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); RampGoalFixtures.Destroy(goals); }
        }

        [Test]
        public void BonusGrain_PaysNothingForDaysAndWeeksBeforeTheCatalogueStarted()
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var goals = new[] { RampGoalFixtures.Goal("goal.play", GoalMetric.RoundsPlayed, (1f, 40)) };
            var cfg = SyntheticConfig(steps, goals);
            try
            {
                var early = new DateTime(2026, 9, 14, 12, 0, 0, DateTimeKind.Utc);       // before 2026-11-30
                var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRamp(early);
                rounds.Add(RichRound(early.AddMinutes(10)));
                rounds.Add(RichRound(early.AddMinutes(11)));

                Assert.AreEqual(0, UnlocksFold.ComputeBonusGrain(rounds, cfg, null, Utc),
                    "Bonus Grain has never been shown to anyone: nothing before the re-baseline pays retroactively.");
                Assert.IsNull(UnlocksFold.Build(rounds, cfg, null, Utc, early.AddMinutes(11)).TodaysTask,
                    "No daily was dealt that day.");
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); RampGoalFixtures.Destroy(goals); }
        }

        [Test]
        public void ClassMissionGoal_CountsRoundsAsTheWeeksClass_AndTheViewNamesIt()
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var goals = new[]
            {
                RampGoalFixtures.Goal("goal.play", GoalMetric.RoundsPlayed, (2f, 40)),
                RampGoalFixtures.Goal("goal.bank", GoalMetric.BankedTotal, (10f, 40)),
                RampGoalFixtures.Goal("goal.mission", GoalMetric.RoundsAsRole, (2f, 50)),
            };
            var cfg = SyntheticConfig(steps, goals);
            try
            {
                var missionWeek = new DateTime(2027, 1, 4);
                while (!GoalRotation.IsMissionWeek(missionWeek, cfg.ClassMissionEveryWeeks)) missionWeek = missionWeek.AddDays(7);
                string roleKey = GoalRotation.MissionRoleFor(missionWeek, cfg.ClassMissionEveryWeeks);
                var roleClass = Enum.GetValues(typeof(ChickenClass)).Cast<ChickenClass>()
                    .Single(c => UnlockKeyTable.RoleKey(c) == roleKey);

                var mid = missionWeek.AddDays(2).AddHours(12);
                var rounds = RampGoalFixtures.RoundsThatClearTheCanonicalRamp(mid.AddDays(-30));
                rounds.Add(RichRound(mid, roleClass));
                rounds.Add(RichRound(mid.AddMinutes(1), roleClass));
                rounds.Add(RichRound(mid.AddMinutes(2), roleClass == ChickenClass.Warrior ? ChickenClass.Fatty : ChickenClass.Warrior));

                var goalViews = UnlocksFold.Build(rounds, cfg, null, Utc, mid.AddMinutes(2)).Goals;
                var mission = goalViews.Single(g => g.IsClassMission);
                Assert.AreEqual(roleKey, mission.RoleKey);
                Assert.AreEqual(2f, mission.Progress, "Only the two rounds as the week's class count; the third was another class.");
                Assert.IsTrue(mission.Completed);
                Assert.AreEqual(GoalRotation.GoalsPerWeek, goalViews.Count);
                Assert.IsTrue(goalViews.Where(g => !g.IsClassMission).All(g => g.RoleKey == string.Empty));
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); RampGoalFixtures.Destroy(goals); }
        }

        [Test]
        public void DailyTask_SurvivesAFailedFirstRound_ASecondRoundTheSameDayStillPaysIt()
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var cfg = SyntheticConfig(steps, Array.Empty<GoalTemplateSO>());
            try
            {
                var clearing = RampGoalFixtures.RoundsThatClearTheCanonicalRamp(Start);
                var afterClear = UnlocksFold.Build(clearing, cfg, null, Utc, Start.AddMinutes(3));
                Assert.IsTrue(afterClear.Ramp.IsComplete, "Test setup: the fixture round history must clear the ramp.");

                // Find a day whose rotated task is non-trivial (has real conditions), so "a bad first
                // round" is an actual concept for it. Deterministic search, not randomness.
                DateTime day = Start;
                DailyTask.Template task;
                int guard = 0;
                do
                {
                    task = DailyTask.ForDay(ProgressionCalendar.FormatDay(day));
                    if (task.Conditions.Length > 0) break;
                    day = day.AddDays(1);
                } while (++guard < 400);
                Assert.Greater(task.Conditions.Length, 0, "Could not find a day with a non-trivial daily task within 400 tries.");

                var failingRound = RampGoalFixtures.RoundFor(ChickenClass.Warrior, at: day.AddMinutes(30), placement: 4, banked: 0f);
                var passingRound = RichRound(day.AddHours(1));

                Assert.IsFalse(DailyTask.IsSatisfiedBy(task, failingRound), "Test setup: the first round must fail the day's actual task.");
                Assert.IsTrue(DailyTask.IsSatisfiedBy(task, passingRound), "Test setup: the second round must pass it (it clears every template's conditions at once).");

                var rounds = new List<RoundOutcome>(clearing) { failingRound, passingRound };
                var unlocks = UnlocksFold.Build(rounds, cfg, null, Utc, day.AddHours(1));

                Assert.IsNotNull(unlocks.TodaysTask);
                Assert.IsTrue(unlocks.TodaysTask.Completed,
                    "A bad first round must not burn the daily task: a later round the same day still pays it.");
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); }
        }

        [Test]
        public void ComputeBonusGrain_NeverThrows_AndIsZeroForNoHistory()
        {
            var steps = RampGoalFixtures.CanonicalSteps();
            var cfg = SyntheticConfig(steps, Array.Empty<GoalTemplateSO>());
            try
            {
                Assert.AreEqual(0, UnlocksFold.ComputeBonusGrain(Array.Empty<RoundOutcome>(), cfg, null, Utc));
                Assert.DoesNotThrow(() => UnlocksFold.ComputeBonusGrain(null, cfg, null, Utc));
                Assert.DoesNotThrow(() => UnlocksFold.ComputeBonusGrain(Array.Empty<RoundOutcome>(), null, null, Utc));
            }
            finally { RampGoalFixtures.Destroy(cfg); RampGoalFixtures.Destroy(steps); }
        }
    }

    // ==== Ramp state is never networked =================================================

    public sealed class RampNetworkingBoundaryTests
    {
        private static readonly string[] RampFiles =
        {
            "RampStepSO.cs", "RampController.cs", "GoalTemplateSO.cs", "GoalRotation.cs",
            "DailyTask.cs", "ProgressionUnlocks.cs", "UnlocksFold.cs",
        };

        [Test]
        public void RampGoalFiles_NeverImportFusion_OrDeclareNetworkedState()
        {
            const string progressionDir = SourceScan.ScriptsRoot + "/Progression";
            var files = SourceScan.FilesUnder(progressionDir).ToList();

            var violations = new List<string>();
            foreach (string fileName in RampFiles)
            {
                string path = files.FirstOrDefault(p => p.EndsWith("/" + fileName, StringComparison.Ordinal));
                Assert.IsNotNull(path, $"{fileName} not found under {progressionDir}; the file set has changed — update RampFiles.");

                foreach (var (number, code) in SourceScan.CodeLines(path))
                {
                    if (code.Contains("using Fusion")) violations.Add($"{path}:{number} imports Fusion: {code}");
                    if (code.Contains("[Networked]")) violations.Add($"{path}:{number} declares a [Networked] member: {code}");
                    if (code.Contains(": NetworkBehaviour")) violations.Add($"{path}:{number} extends NetworkBehaviour: {code}");
                }
            }

            Assert.IsEmpty(violations,
                "Ramp/goal/daily-task state is local-only and must never be networked. Violations:\n" + string.Join("\n", violations));
        }
    }

    // ==== Shipped ramp/goal assets =======================================================

    public sealed class RampAssetTests
    {
        private const string RampDir = TestAssets.DataRoot + "/Progression/Ramp";

        [Test]
        public void TheConfigSlot_ResolvesToFourRealAssets_UnderTheRampFolder()
        {
            var steps = Config().RampSteps;
            Assert.IsNotNull(steps);
            Assert.AreEqual(4, steps.Length, "The ramp is exactly 4 fixed steps.");

            foreach (var step in steps)
            {
                Assert.IsNotNull(step);
                string path = UnityEditor.AssetDatabase.GetAssetPath(step);
                StringAssert.StartsWith(RampDir + "/", path, $"{step.name} must live under {RampDir}.");
            }
        }

        [Test]
        public void EveryStep_IsUsable_AndSaysWhatItIs()
        {
            foreach (var step in Config().RampSteps)
            {
                Assert.IsNull(step.Problem(), $"{step.name}: {step.Problem()}");
                Assert.IsNotEmpty(step.DisplayName);
                Assert.IsNotEmpty(step.ObjectiveDescription);
            }
        }

        [Test]
        public void OnlyTheLastStep_IsSequential()
        {
            var steps = Config().RampSteps;
            for (int i = 0; i < steps.Length - 1; i++)
            {
                Assert.IsFalse(steps[i].Sequential, $"{steps[i].name} (step {i + 1}) must not be the sequential step.");
            }
            Assert.IsTrue(steps[steps.Length - 1].Sequential, "The last ramp step must be the sequential one, one kit per round.");
        }

        [Test]
        public void EveryStep_HasAStableKeyOfTheRampShape_AndTheKeysAreUnique()
        {
            var steps = Config().RampSteps;
            foreach (var step in steps)
                StringAssert.IsMatch(RampStepSO.KeyShape.ToString(), step.Key, $"{step.name}'s key is not a stable ramp key.");
            CollectionAssert.AreEqual(
                new[] { "ramp.first_cluck", "ramp.getting_robbed", "ramp.your_loadout", "ramp.other_chickens" },
                steps.Select(x => x.Key).ToList(),
                "The ramp step keys are what the UI keys its text on: renaming one orphans the text.");
        }
    }

    public sealed class GoalAssetTests
    {
        private const string GoalsDir = TestAssets.DataRoot + "/Progression/Goals";

        [Test]
        public void EveryTemplate_LivesUnderTheGoalsFolder_AndIsUsable()
        {
            var templates = Config().GoalTemplates;
            Assert.IsNotNull(templates);
            Assert.GreaterOrEqual(templates.Length, GoalRotation.GoalsPerWeek);

            foreach (var template in templates)
            {
                Assert.IsNotNull(template);
                Assert.IsNull(template.Problem(), $"{template.name}: {template.Problem()}");
                string path = UnityEditor.AssetDatabase.GetAssetPath(template);
                StringAssert.StartsWith(GoalsDir + "/", path, $"{template.name} must live under {GoalsDir}.");
            }
        }

        [Test]
        public void TheShippedGoals_AreExactlyTheKitNeutralSet_WithTheShippedTiers()
        {
            var byKey = Config().GoalTemplates.ToDictionary(t => t.Key);
            CollectionAssert.AreEquivalent(
                new[] { "goal.play_rounds", "goal.bank_total", "goal.use_moves", "goal.land_hits", "goal.class_mission", "goal.good_rounds" },
                byKey.Keys.ToList());

            void Tiers(string key, GoalMetric metric, params (float, int)[] expected)
            {
                Assert.AreEqual(metric, byKey[key].Metric, key);
                CollectionAssert.AreEqual(expected, byKey[key].Tiers.Select(t => (t.Threshold, t.GrainReward)).ToArray(), key);
            }

            Tiers("goal.play_rounds", GoalMetric.RoundsPlayed, (20f, 45), (30f, 70));
            Tiers("goal.bank_total", GoalMetric.BankedTotal, (100f, 40), (150f, 60), (200f, 85));
            Tiers("goal.use_moves", GoalMetric.AbilitiesCast, (150f, 40), (225f, 65));
            Tiers("goal.land_hits", GoalMetric.AbilitiesConnected, (40f, 45), (70f, 70));
            Tiers("goal.class_mission", GoalMetric.RoundsAsRole, (5f, 50));
            Tiers("goal.good_rounds", GoalMetric.RoundsBankedAtLeast, (8f, 45), (14f, 70));
            Assert.AreEqual(10f, byKey["goal.good_rounds"].PerRoundAtLeast, "A good round banks 10 or more.");
            Assert.AreEqual("2026-11-30", byKey["goal.land_hits"].RetiredFromDay, "Hits landed are kit-bound (ARCH-PRG-07): retired, never deleted.");
            CollectionAssert.AreEquivalent(
                new[] { "goal.play_rounds", "goal.bank_total", "goal.use_moves", "goal.good_rounds", "goal.class_mission" },
                byKey.Values.Where(t => t.IsActiveForWeek("2026-12-07")).Select(t => t.Key).ToList(),
                "The set dealt from the first shipped week.");
            Assert.IsTrue(byKey["goal.class_mission"].IsClassMission);
            Assert.AreEqual(1, Config().GoalTemplates.Count(t => t.IsClassMission));
        }

        [Test]
        public void EveryKey_MatchesThePattern_AndIsUnique()
        {
            var templates = Config().GoalTemplates;
            foreach (var template in templates)
            {
                StringAssert.IsMatch(GoalTemplateSO.KeyShape.ToString(), template.Key, $"{template.name}'s key is not a stable goal key.");
            }
            CollectionAssert.AllItemsAreUnique(templates.Select(t => t.Key).ToList());
        }
    }
}
