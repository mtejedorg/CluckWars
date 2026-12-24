using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CluckWars.Progression
{
    /// <summary>
    /// One thing a ramp step opens: a class (role key) and, optionally, one of its kits (the variant key, e.g.
    /// <c>passive.thief</c>). A grant with a variant must name its class, so a round's (role, variant) can be
    /// matched against it. Stable string keys only, never an object reference.
    /// </summary>
    [Serializable]
    public struct RampGrant
    {
        [Tooltip("Stable role key (UnlockKeyTable.RoleKeys), e.g. class.fatty.")]
        public string RoleKey;

        [Tooltip("Stable kit key (the passive's UnlockKey), e.g. passive.hoarder. Empty opens only the class.")]
        public string VariantKey;
    }

    /// <summary>
    /// One step of the fixed 4-step new-player ramp: what it unlocks and how it explains itself.
    /// <b>Asset references only, never scene-baked</b> — the four shipped assets live under
    /// <c>Assets/_Game/Data/Progression/Ramp/</c> and are listed on
    /// <see cref="ProgressionConfigSO.RampSteps"/>, the one place anything resolves them from, exactly
    /// like <see cref="RecordDefinitionSO"/> and <see cref="ProgressionConfigSO.Records"/>. Every key
    /// here is a stable unlock key (<see cref="AbilityBaseSO.UnlockKey"/> / <see cref="UnlockKeyTable.RoleKey"/>
    /// shape) resolved against the live registry by whoever reads <see cref="ProgressionUnlocks"/> —
    /// never against this asset's prose, and never baked into a scene or prefab (the exact bug class
    /// <c>memory/bot-loadout-staleness-bug.md</c> documents: a scene-baked preset goes stale the moment
    /// the roster changes under it).
    /// </summary>
    /// <remarks>
    /// <b>What advances a step is not on this asset.</b> The ramp is exactly four fixed, hand-designed
    /// steps for this pitch milestone (never designer-extended without a code change — the plan pins
    /// the table), so <see cref="RampController"/> hard-codes each step's advance condition (bank 10,
    /// bank 20, steal 5, one round per kit of the choice step) the same way
    /// <see cref="RecordEngine"/> hard-codes <c>CareerRecordKind</c>'s two questions rather than
    /// modelling a general predicate language for two cases. This asset supplies the two things that
    /// genuinely are data: what the step unlocks, and what it says about itself.
    /// </remarks>
    [CreateAssetMenu(fileName = "RampStep", menuName = "Progression/Ramp Step")]
    public sealed class RampStepSO : ScriptableObject
    {
        /// <summary>The shape every key must have: <c>ramp.</c> then lower-case words and underscores.</summary>
        public static readonly Regex KeyShape = new Regex(@"^ramp\.[a-z0-9_]+$", RegexOptions.CultureInvariant);

        [Tooltip("Stable id the UI keys the step's text on. Filled once from the asset name, never overwritten — " +
                 "renaming the asset must NOT change it. Don't edit by hand.")]
        [SerializeField] private string _key;

        /// <summary>Stable key, e.g. <c>"ramp.first_cluck"</c>. Never derived at runtime.</summary>
        public string Key => _key;

        [Header("Presentation")]
        public string DisplayName;

        [Tooltip("What the player must do to clear this step and reach the next one (or, on the last step, finish the ramp).")]
        [TextArea(2, 3)] public string ObjectiveDescription;

        [Header("Grants")]
        [Tooltip("Stable ability unlock keys (AbilityBaseSO.UnlockKey) granted the moment this step becomes active.")]
        public string[] AbilityKeysGranted = Array.Empty<string>();

        [Tooltip("The classes and kits this step opens. See Sequential for how many open at once.")]
        public RampGrant[] Grants = Array.Empty<RampGrant>();

        [Tooltip("False (default): every grant opens the moment this step becomes active. " +
                 "True (step 4 only, the choice step): the first grant of every class is on offer on entry, a class's next " +
                 "grant is offered once its previous one was played and its class was not the one played last (see " +
                 "RampController), and a round with a grant claims it. The ramp completes once EVERY grant is claimed. " +
                 "The field keeps its old serialized name.")]
        public bool Sequential;

        /// <summary>Why this step cannot be used, or null when it can.</summary>
        public string Problem()
        {
            if (string.IsNullOrEmpty(_key)) return "it has no key";
            if (!KeyShape.IsMatch(_key)) return $"its key '{_key}' does not match {KeyShape}";
            if (Grants != null)
            {
                for (int i = 0; i < Grants.Length; i++)
                {
                    var grant = Grants[i];
                    if (string.IsNullOrEmpty(grant.RoleKey))
                        return string.IsNullOrEmpty(grant.VariantKey)
                            ? $"grant {i} is empty"
                            : $"grant {i} names a kit but no class";
                }
            }
            if (string.IsNullOrEmpty(DisplayName)) return "it has no display name";
            if (string.IsNullOrEmpty(ObjectiveDescription)) return "it has no objective description";
            return null;
        }

#if UNITY_EDITOR
        // Editor-only, like GoalTemplateSO's: runtime code only ever READS Key, so a renamed asset can never
        // re-derive a different key on a player's device.

        /// <summary>The key a fresh asset gets from its name: <c>"FirstCluck"</c> → <c>"ramp.first_cluck"</c>. Null when nothing usable is left.</summary>
        public static string DeriveKey(string assetName)
        {
            if (string.IsNullOrWhiteSpace(assetName)) return null;

            var snake = new System.Text.StringBuilder(assetName.Length + 8);
            for (int i = 0; i < assetName.Length; i++)
            {
                char c = assetName[i];
                if (i > 0 && char.IsUpper(c) && (char.IsLower(assetName[i - 1]) || char.IsDigit(assetName[i - 1]))) snake.Append('_');
                if (char.IsLetterOrDigit(c)) snake.Append(char.ToLowerInvariant(c));
                else snake.Append('_');
            }

            string body = snake.ToString().Trim('_');
            while (body.Contains("__")) body = body.Replace("__", "_");
            return body.Length == 0 ? null : "ramp." + body;
        }

        /// <summary>Fill-once: assigns <see cref="Key"/> only when it is empty. Returns true when it did.</summary>
        public bool AssignKeyIfMissing()
        {
            if (!string.IsNullOrEmpty(_key)) return false;

            string derived = DeriveKey(name);
            if (derived == null) return false;

            _key = derived;
            return true;
        }

        private void OnValidate() => AssignKeyIfMissing();
#endif
    }
}
