using System;
using System.Collections.Generic;
using System.Globalization;
using CluckWars.Gameplay;
using CluckWars.Localization;
using UnityEngine;
using UnityEngine.Serialization;

namespace CluckWars.Abilities
{
    /// <summary>
    /// Ability category as per GDD §7.2. Shown in the character-select picker to
    /// help players understand what an ability does before equipping it.
    /// </summary>
    public enum AbilityCategory : byte
    {
        Steal   = 0,
        Control = 1,
        Defense = 2,
        Utility = 3,
    }

    /// <summary>
    /// Bitmask of classes that may PICK an ability in the loadout picker. All = shared; None = pre-equip-only
    /// (never pickable; obtainable only as a subclass pre-equip).
    /// Derived from existing <see cref="ChickenClass"/> ordinals (Warrior=0, Speedy=1, Fatty=2, Assassin=3).
    /// </summary>
    [System.Flags]
    public enum ChickenClassFlags : byte
    {
        None     = 0,
        Warrior  = 1 << 0, // 1
        Speedy   = 1 << 1, // 2
        Fatty    = 1 << 2, // 4
        Assassin = 1 << 3, // 8
        All      = Warrior | Speedy | Fatty | Assassin, // 15
    }

    /// <summary>
    /// How the bot AI should use this ability.
    /// <c>Auto</c> derives the role from <see cref="AbilityCategory"/>:
    /// Steal→Steal, Control→Control, Defense→Defense, Utility→Escape.
    /// Override only when Auto would be wrong (e.g. Sneaky Steal = Steal).
    /// </summary>
    public enum BotRole : byte
    {
        Auto    = 0, // derive from AbilityCategory (see AbilityBaseSO.ResolveBotRole)
        Offense = 1, // close in and deal damage / stun the rival
        Defense = 2, // turtle up / block hits
        Control = 3, // displace or pin a rival
        Escape  = 4, // dash / blur away from danger
        Steal   = 5, // snatch cargo from a rival
        Forage  = 6, // take food from a pile (Peck). Appended - BotRole is byte-serialised in .asset files.
        Bank    = 7, // accelerate the deposit at your own base (Quick Drop). Appended, same reason.
    }

    /// <summary>
    /// Base ScriptableObject for every ability. Adding a new ability = subclass
    /// this, override <see cref="OnActivate"/> + <see cref="OnDeactivate"/>, drop
    /// a concrete asset under <c>/Assets/_Game/Data/Abilities/</c>. No code
    /// changes to <c>AbilityController</c> or anything else.
    /// </summary>
    /// <remarks>
    /// Activation timing (duration / cooldown) is handled by <c>AbilityController</c>.
    /// Concrete abilities only describe what to do at the start and end of the
    /// active window. They mutate state via the <see cref="AbilityContext"/>'s
    /// <c>ChickenController</c> hooks (<c>MoveSpeedMultiplier</c>, <c>MovementLocked</c>,
    /// <c>DamageImmune</c>, …) which the StateAuthority reads each tick.
    /// </remarks>
    /// <summary>How an ability's class name reads in a log line. Pure.</summary>
    public static class AbilityLogNames
    {
        private const string Suffix = "AbilitySO";

        /// <summary><c>FeatherTrapAbilitySO</c> becomes <c>FeatherTrap</c>.</summary>
        public static string Source(string typeName) =>
            typeName != null && typeName.EndsWith(Suffix, StringComparison.Ordinal) ? typeName.Substring(0, typeName.Length - Suffix.Length) : typeName;

        /// <summary><c>FeatherTrapAbilitySO</c> becomes <c>Feather Trap</c>.</summary>
        public static string Words(string typeName)
        {
            string source = Source(typeName);
            if (string.IsNullOrEmpty(source)) return source;
            var sb = new System.Text.StringBuilder(source.Length + 4);
            for (int i = 0; i < source.Length; i++)
            {
                if (i > 0 && char.IsUpper(source[i])) sb.Append(' ');
                sb.Append(source[i]);
            }
            return sb.ToString();
        }
    }

    public abstract class AbilityBaseSO : ScriptableObject
    {
        [Header("Identity")]
        public string DisplayName;
        [Tooltip("Short label drawn on the ability button (≤ 4 chars works best).")]
        public string ShortLabel;
        [Tooltip("One-line effect text for the character-select preview and the ability pick cards. " +
                 "Say what the ability does to the player, not how it is implemented.")]
        [TextArea(2, 4)] public string Description;
        [Tooltip("Which FeedbackPalette accent this ability wears (spec D3a). Custom = use Custom Accent Color below " +
                 "(retired abilities keep their literal).")]
        public AccentKey AccentKey = AccentKey.Custom;
        [Tooltip("Accent used only when Accent Key is Custom.")]
        [FormerlySerializedAs("AccentColor")]
        public Color CustomAccentColor = new Color(0.45f, 0.7f, 1f, 1f);

        // The colour itself is presentation's to resolve: AbilityAccent.AccentColor(this AbilityBaseSO) in Visuals
        // (the palette accent for AccentKey, or CustomAccentColor when the key is Custom).
        [Tooltip("GDD §7.2 category. Used by the character-select ability grid to group abilities.")]
        public AbilityCategory Category = AbilityCategory.Utility;

        [Header("ADR 0003 Classification")]
        [Tooltip("Terrain traversal capability granted to the caster while this ability is active (ADR 0003 Decision 1). Deprecated in v0.5 in favor of JumpTier.")]
        public TerrainTraversal TerrainTraversal = TerrainTraversal.None;

        [Tooltip("Jump length tier for teleport jump traversal abilities (Short=5m, Normal=10m, Big=18m; GDD v0.5 §3.5).")]
        public JumpLengthTier JumpTier = JumpLengthTier.None;

        [Tooltip("Which classes may HAND-SELECT this ability in the loadout picker (and bots/backfill draw from). " +
                 "That is all this field means. All = shared by everyone. None = never hand-picked: only obtainable " +
                 "through a pre-equip slot column below. (Peck is None: it is forced via the Peck slot column.)")]
        public ChickenClassFlags AllowedClasses = ChickenClassFlags.All;

        [Header("Pre-equip")]
        [Tooltip("Subclasses whose PECK SLOT (slot 0, locked) holds this ability: a Peck variant for foragers, " +
                 "Mark/Kill for the Assassin. None = no subclass. Two abilities claiming one subclass here is " +
                 "flagged (SlotConflict) rather than silently overwritten. A Peck here is what makes a subclass forage.")]
        public ChickenSubclassFlags PeckSlotPreEquippedBy = ChickenSubclassFlags.None;

        [Tooltip("Subclasses whose SIGNATURE SLOT (locked) holds this ability. None = no subclass. A Peck may not " +
                 "be a signature (Peck belongs in the Peck slot), and one ability may not fill both slots of one subclass.")]
        public ChickenSubclassFlags SignaturePreEquippedBy = ChickenSubclassFlags.None;

        [Header("Bot")]
        [Tooltip("How the bot AI classifies and uses this ability. Auto derives the role from Category.")]
        public BotRole BotRole = BotRole.Auto;

        [Header("Timings")]
        [Tooltip("How long the active effect lasts after activation (seconds). GDD calls for 1–2s on most abilities.")]
        [Min(0.05f)] public float Duration = 1.5f;

        [Tooltip("Lockout between activations (seconds). Counted from activation, not from deactivation.")]
        [Min(0f)] public float Cooldown = 8f;

        [Header("Animation")]
        [Tooltip("The body action this cast reads as. Routed by ChickenAnimator.TriggerAbilityCast " +
                 "to the matching animator state, which an AnimatorOverrideController has filled " +
                 "with the casting class's own clip. Peck is deliberately absent - it keeps its own " +
                 "dedicated state and trigger.")]
        public CastArchetype CastMotion = CastArchetype.Lunge;

        [Header("Area effect")]
        [Tooltip("The lasting area this ability leaves behind. None = no lasting area (self-buffs, bursts resolved at " +
                 "cast). Static AoE = placed once, stays fixed (Feather Trap, Root Egg, Smoke Roost). Aura = follows " +
                 "the caster (Feather Aura). Data, not code (decisions B1-B3): the tuned numbers stay in the ability's " +
                 "own fields, read through TryGetAreaEffect.")]
        public AreaEffectKind AreaKind = AreaEffectKind.None;

        // ---- Player-facing description (templated from this ability's own fields) ----
        // Every move that is shown to a player carries a UiText template and supplies the named
        // numbers it uses FROM ITS OWN FIELDS, exactly like PassiveAbilitySO's perk lines. Nothing
        // here is prose with a number typed into it, so changing a value in a .asset changes the
        // text; AbilityDescriptionTests fails if the two ever disagree. If a move's MECHANIC
        // changes (not just its numbers), rewrite its template. The raw Description field is
        // kept in step by that test and is only a fallback for an ability with no template.

        /// <summary>UiKeys template for this ability's description, or null if it has none.</summary>
        public virtual string DescriptionKey => null;

        /// <summary>The named arguments for <see cref="DescriptionKey"/>, read from this ability's fields.</summary>
        public virtual (string name, object value)[] DescriptionArgs() => Array.Empty<(string, object)>();
        [Header("Progression")]
        [Tooltip("Stable id for unlocks and save data. Filled once from the asset name, never overwritten — " +
                 "renaming the asset must NOT change it. Don't edit by hand; see Cluck Wars/Progression/Assign Missing Unlock Keys.")]
        [SerializeField] private string _unlockKey;

        /// <summary>Stable unlock/save key, e.g. "ability.headbutt". Never derived at runtime.</summary>
        public string UnlockKey => _unlockKey;

#if UNITY_EDITOR
        // Key derivation is editor-only on purpose: runtime code only ever READS UnlockKey, so a
        // renamed asset can never re-derive a different key on a player's device.

        /// <summary>
        /// The key a fresh asset gets from its name: <c>"MarkKill"</c> → <c>"ability.mark_kill"</c>,
        /// a passive's <c>"Bully"</c> → <c>"passive.bully"</c>. Null when the name leaves nothing usable.
        /// </summary>
        public static string DeriveUnlockKey(string assetName, bool isPassive)
        {
            if (string.IsNullOrWhiteSpace(assetName)) return null;

            // Word boundaries: lower/digit→Upper ("MarkKill") and the end of an acronym
            // ("HTTPServer" → "HTTP_Server"). Spaces and hyphens are separators too.
            var split = new System.Text.StringBuilder(assetName.Length + 8);
            for (int i = 0; i < assetName.Length; i++)
            {
                char c = assetName[i];
                if (i > 0 && char.IsUpper(c))
                {
                    char prev = assetName[i - 1];
                    bool nextIsLower = i + 1 < assetName.Length && char.IsLower(assetName[i + 1]);
                    if (char.IsLower(prev) || char.IsDigit(prev) || (char.IsUpper(prev) && nextIsLower))
                        split.Append('_');
                }
                split.Append(c == ' ' || c == '-' ? '_' : c);
            }

            // Lower-case, keep [a-z0-9_] only, collapse runs of '_', trim '_' from both ends.
            var snake = new System.Text.StringBuilder(split.Length);
            foreach (char c in split.ToString().ToLowerInvariant())
            {
                bool keep = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
                if (!keep) continue;
                if (c == '_' && snake.Length > 0 && snake[snake.Length - 1] == '_') continue;
                snake.Append(c);
            }

            string body = snake.ToString().Trim('_');
            if (body.Length == 0) return null;
            return (isPassive ? "passive." : "ability.") + body;
        }

        /// <summary>
        /// Fill-once: derives <see cref="UnlockKey"/> from the asset name if, and only if, it is
        /// empty. Returns true when it assigned one. Never overwrites, so a rename keeps the key.
        /// Does not mark the asset dirty; callers do.
        /// </summary>
        public bool AssignUnlockKeyIfMissing()
        {
            if (!string.IsNullOrEmpty(_unlockKey)) return false;

            string derived = DeriveUnlockKey(name, isPassive: this is PassiveAbilitySO);
            if (derived == null) return false;

            _unlockKey = derived;
            return true;
        }

#endif

        /// <summary>
        /// Gives a newly saved asset its key. Protected virtual so a subclass that declares its own
        /// OnValidate gets CS0114 instead of silently hiding this one. An override must call base,
        /// and needs no <c>#if UNITY_EDITOR</c> of its own: the method exists in every build (empty
        /// in a player, where Unity never calls it); only its body is editor-only.
        /// </summary>
        protected virtual void OnValidate()
        {
#if UNITY_EDITOR
            // Non-persistent instances are skipped: a CreateAssetMenu asset is still in memory
            // under a default name ("New Headbutt Ability SO") until it is saved, and tests
            // build throwaway instances. Only a real asset's name is worth a permanent key.
            if (!UnityEditor.EditorUtility.IsPersistent(this)) return;
            if (AssignUnlockKeyIfMissing()) UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        /// <summary>
        /// Per-subclass default icon glyph (design v3, cluckwars-tokens-v3).
        /// Used by <see cref="ResolveIcon"/> when the serialized <see cref="Icon"/>
        /// field is left blank, so existing assets pick up the correct glyph
        /// without re-authoring. Override in each concrete ability.
        /// </summary>
        protected virtual string DefaultIcon => "✦";

        /// <summary>
        /// The description every player-facing reader shows. Falls back to the authored
        /// <see cref="Description"/> only for an ability with no template, and says so (once) through UiText's logger.
        /// </summary>
        public virtual string DescriptionText
        {
            get
            {
                var key = DescriptionKey;
                if (key != null) return UiText.Format(key, DescriptionArgs());
                UiText.ReportProblem($"no ability description template:{name}",
                    $"Ability '{name}' ({GetType().Name}) has no DescriptionKey; showing its raw Description. Add an ability.*.desc template.");
                return Description;
            }
        }

        /// <summary>A number as it reads in a description: at most one decimal, no trailing zero (1.5, 5.2, 2).</summary>
        protected static string Num(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>A 0..1 fraction as a whole percent (0.55 becomes 55).</summary>
        protected static string Pct(float fraction) => Mathf.RoundToInt(fraction * 100f).ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Returns the effective <see cref="BotRole"/> for this ability.
        /// When <see cref="BotRole"/> is <c>Auto</c>, derives from
        /// <see cref="Category"/>: Steal→Steal, Control→Control,
        /// Defense→Defense, Utility→Escape.
        /// </summary>
        public BotRole ResolveBotRole() => BotRole switch
        {
            BotRole.Auto => Category switch
            {
                AbilityCategory.Steal   => BotRole.Steal,
                AbilityCategory.Defense => BotRole.Defense,
                AbilityCategory.Control => BotRole.Control,
                _                       => BotRole.Escape, // Utility → Escape
            },
            _ => BotRole,
        };

        // ---- Targeting / usability feedback (HUD range rings + grey-out) ------

        /// <summary>
        /// World-space range this ability cares about, surfaced for UI feedback
        /// (ground range ring, usability grey-out). 0 = no meaningful range
        /// (self-buffs, placed zones). Subclasses with a tuned range field
        /// override this to expose it — no asset re-authoring needed.
        /// </summary>
        public virtual float IndicatorRange => 0f;

        /// <summary>
        /// Seconds this ability stays on cooldown after GO at the start of every round (first round and every PLAY AGAIN);
        /// 0 = ready at GO, the default. Applied by <c>AbilityController</c> on the caster's state authority
        /// (<c>RoundStartCooldownRules</c>). Death Mark overrides it from its asset.
        /// </summary>
        public virtual float RoundStartCooldown => 0f;

        /// <summary>
        /// A press while this ability runs is a phase change (Turtle Mode's lock), not a refused re-cast: the slot reads as
        /// ready for it (no cooldown refusal; a stun still refuses, as for any cast), and <see cref="OnPressWhileActive"/> runs
        /// instead of a new activation. Nothing else changes: the cooldown keeps running from the first press.
        /// </summary>
        public virtual bool AcceptsPressWhileActive => false;

        /// <summary>
        /// Bots fire one ability at a time (<c>AbilityController.BotTryActivate</c>). True exempts this one: it is the
        /// follow-through of a move the bot is still running (Death Mark's Kill lands during the stun of the bot's own Ambush,
        /// whose run time IS the stun). Players are never gated.
        /// </summary>
        public virtual bool BotIgnoresOneAtATime => false;

        /// <summary>A press while active (<see cref="AcceptsPressWhileActive"/>), on the caster's state authority. Returns the
        /// seconds the ability now runs from this tick, or 0 or less to end it now.</summary>
        public virtual float OnPressWhileActive(AbilityContext ctx) => 0f;

        /// <summary>
        /// True for an ability whose run has a timed second phase that the run itself starts (the Shield's egg after its
        /// walk). <c>AbilityController</c> then calls <see cref="OnActiveTick"/> every authority tick while the slot runs,
        /// and <see cref="OnOtherCast"/> when another move is cast, until the follow-up is cancelled.
        /// </summary>
        public virtual bool HasFollowUpPhase => false;

        /// <summary>
        /// Every authority tick while the slot runs and its follow-up has not been cancelled, with the run's remaining
        /// seconds. Returns true when it changed effects the other peers must see (the caller then syncs them).
        /// </summary>
        public virtual bool OnActiveTick(AbilityContext ctx, float remainingSeconds) => false;

        /// <summary>
        /// Another move was successfully cast while this slot runs: the follow-up phase is cancelled for the rest of the
        /// run (the caller stops ticking it). Returns the seconds the run continues from now, or 0 or less to end it now.
        /// </summary>
        public virtual float OnOtherCast(AbilityContext ctx, float remainingSeconds) => 0f;

        /// <summary>Retired from the pool (not registered, not pickable, in no kit) but kept in the repo; the roster checks
        /// treat it as retired, not broken.</summary>
        [Tooltip("Retired: kept in the repo, out of the registry, every kit and the free pool.")]
        public bool Retired;

        /// <summary>
        /// True when activating without an enemy inside <see cref="IndicatorRange"/>
        /// would do nothing (Snatch, Sneaky Steal, Cluck Shock, Mark/Kill, the stun
        /// bursts). The HUD greys the button out and <c>AbilityController.TryActivate</c>
        /// refuses the cast so the cooldown isn't burned on a guaranteed whiff.
        ///
        /// <b>False for every ability whose cast is worth making on its own.</b> That is
        /// the whole mobility family — a gap-closer moves the caster whether or not anyone
        /// is standing in the lane, so gating it on a target turns a traversal tool into a
        /// button that does nothing when you most want it (Maestro, playtest item 5,
        /// 2026-08-14). It is also false for Peck, which resolves against a
        /// <c>FoodPile</c> and not a chicken at all, and overrides <see cref="IsUsable"/>
        /// with its own pile-and-cargo-space test instead.
        ///
        /// The two buckets are pinned in <c>AbilityAimTests</c> — see
        /// <c>MobilityAbilities_FireWithNoTargetInRange</c> and
        /// <c>TargetGatedAbilities_AreExactlyTheOnesWithNothingToDoWithoutOne</c>.
        /// </summary>
        public virtual bool RequiresEnemyInRange => false;

        /// <summary>
        /// Can this ability do something right now (cooldown aside)? Default: yes.
        /// Range-gated abilities override <see cref="RequiresEnemyInRange"/>, which
        /// routes this through <see cref="HasAnyTarget"/> — the same predicate the
        /// preview and <see cref="OnActivate"/> use, so the grey-out can never
        /// disagree with what actually fires. Mark Kill is the one ability that still
        /// overrides <see cref="IsUsable"/> itself, for its post-mark "kill ready"
        /// state, which has nothing to do with the aim shape.
        /// </summary>
        public virtual bool IsUsable(Gameplay.ChickenController caster)
        {
            if (!RequiresEnemyInRange) return true;
            return HasAnyTarget(caster);
        }

        /// <summary>
        /// This ability's cooldown for a specific caster. Defaults to the authored
        /// <see cref="Cooldown"/>; Peck overrides it because foraging cadence is a
        /// per-class stat solved against the SCT axiom, not an ability-wide constant.
        /// </summary>
        /// <remarks>
        /// Every cooldown read goes through here — <c>AbilityController.TryActivate</c> when
        /// it starts the timer AND <c>CooldownProgress01</c> when it draws the radial fill.
        /// Reading the raw field in one place and this in the other would draw a hex whose
        /// sweep finishes at a different moment than the ability actually becomes ready.
        /// </remarks>
        public virtual float ResolveCooldown(Gameplay.ChickenController caster) => Cooldown;

        /// <summary>
        /// How much cargo <paramref name="caster"/> actually takes for a nominal
        /// <paramref name="baseAmount"/>, after its class specialization has had a say
        /// (Thief). The single chokepoint every stealing ability calls, so a passive
        /// that scales steals cannot apply to some of them and miss others.
        /// </summary>
        protected static float ResolveStealAmount(float baseAmount, Gameplay.ChickenController caster)
        {
            var passive = caster != null ? caster.Passive : null;
            return passive != null ? passive.ModifyStealAmount(baseAmount, caster) : baseAmount;
        }

        /// <summary>
        /// The one steal an ability makes (A20): <paramref name="thief"/> tries to take <paramref name="nominalAmount"/>
        /// (scaled by its passive, <see cref="ResolveStealAmount"/>) from <paramref name="victim"/> through
        /// <c>ChickenCargo.StealFrom</c>, which gates on a shell, clamps to the thief's free room and the victim's
        /// load, and sends the request. Returns what was asked for; 0 when nothing was.
        /// </summary>
        protected static float StealFrom(Gameplay.ChickenController thief, Gameplay.ChickenController victim, float nominalAmount)
        {
            var cargo = thief != null ? thief.Cargo : null;
            return cargo != null ? cargo.StealFrom(victim, ResolveStealAmount(nominalAmount, thief)) : 0f;
        }

        /// <summary>
        /// <see cref="StealFrom(Gameplay.ChickenController, Gameplay.ChickenController, float)"/> for a thief that may hold debts on its victim (the Enforcer's):
        /// asks the amount <see cref="Gameplay.EnforcerDebts.StealAmountOn"/> inflates by the debts on that victim, and stages the count the ask used so the
        /// victim's answer can cash it. With no debts component, or a passive without debt facts, it asks exactly what the plain overload asks.
        /// </summary>
        protected static float StealFrom(Gameplay.ChickenController thief, Gameplay.ChickenController victim, float nominalAmount, Gameplay.EnforcerDebts debts)
        {
            var cargo = thief != null ? thief.Cargo : null;
            if (cargo == null) return 0f;
            float resolved = ResolveStealAmount(nominalAmount, thief);
            if (debts == null) return cargo.StealFrom(victim, resolved);

            int consumed = debts.CountOn(victim);
            debts.BeginAsk(consumed);   // the cargo tells the debts which request this is before it sends it (a local victim answers inside the send)
            try { return cargo.StealFrom(victim, debts.StealAmountOn(victim, resolved)); }
            finally { debts.EndAsk(); }
        }

        /// <summary>
        /// Tells the caster's hit-pricing behaviours (the Bully's hit-steal) that this ability just went at <paramref name="victim"/>, with the caster's
        /// prediction that it affected him (design 2026-11-25, 16.3). Called by the Stun, Shove and Slow abilities right after the effect is sent.
        /// </summary>
        protected static void ReportHit(Gameplay.ChickenController caster, Gameplay.ChickenController victim, AbilityJob job, bool affected) =>
            caster?.ReportHit(victim, job, affected);

        /// <summary>
        /// Sends this ability's declared control effect (<see cref="EmittedControl"/>) from <paramref name="caster"/>
        /// to <paramref name="victim"/> (A20). The caster's passive is applied by the sender itself
        /// (<c>ChickenController.SendControl</c>), and what is sent is what the receiver's ceiling was derived from.
        /// </summary>
        protected void SendControl(Gameplay.ChickenController caster, Gameplay.ChickenController victim) =>
            caster.SendControl(victim, EmittedControl);

        /// <summary>
        /// How long a stun or slow <paramref name="caster"/> sends actually lasts before the victim's passive has its
        /// say: the authored <paramref name="baseSeconds"/> times the caster's
        /// <see cref="PassiveAbilitySO.OutgoingControlMultiplier"/> (Relentless). Applied to a sent effect by
        /// <c>ChickenController.SendControl</c> (<c>ControlClaimRules.OutgoingSeconds</c>), never by an ability; read
        /// directly only where a duration is predicted or where the run time IS the control (the Slow aura: before
        /// the zone and the slot's run time are set; see <see cref="ResolveActiveDuration"/>).
        /// </summary>
        public static float ResolveOutgoingControlSeconds(float baseSeconds, Gameplay.ChickenController caster) =>
            ResolveOutgoingControlSeconds(baseSeconds, caster != null ? caster.Passive : null);

        /// <summary>Pure form of <see cref="ResolveOutgoingControlSeconds(float, Gameplay.ChickenController)"/>, for EditMode.</summary>
        public static float ResolveOutgoingControlSeconds(float baseSeconds, PassiveAbilitySO casterPassive) =>
            casterPassive != null ? baseSeconds * casterPassive.OutgoingControlMultiplier : baseSeconds;

        /// <summary>
        /// True when this ability's run time IS the crowd control it inflicts, so the caster's outgoing-control
        /// factor lengthens the run itself (the Slow aura: the zone ends with the slot). False for everything else.
        /// </summary>
        public virtual bool ActiveDurationIsOutgoingControl => false;

        /// <summary>
        /// How long <paramref name="caster"/>'s slot runs when this ability is cast: <see cref="Duration"/>, scaled by
        /// <see cref="ResolveOutgoingControlSeconds(float, Gameplay.ChickenController)"/> when
        /// <see cref="ActiveDurationIsOutgoingControl"/>. Read by <c>AbilityController</c> for the run timer and the
        /// ring drain, so the two always agree. The cooldown is not affected and still starts at the cast.
        /// </summary>
        public virtual float ResolveActiveDuration(Gameplay.ChickenController caster) =>
            ActiveDurationIsOutgoingControl ? ResolveOutgoingControlSeconds(Duration, caster) : Duration;

        /// <summary>
        /// Cargo this ability takes off a rival per hit, before <see cref="ResolveStealAmount"/>
        /// applies the caster's passive. 0 for every ability that does not steal.
        /// </summary>
        /// <remarks>
        /// <b>Declared, not inferred from <see cref="AbilityCategory.Steal"/>.</b> Category is a
        /// picker label (GDD §7.2) that a designer can retag without touching behaviour, and the
        /// thing that actually matters here is "does this call
        /// <c>ChickenCargo.RPC_DrainStolen</c>" — which only the ability itself knows.
        /// <para>
        /// The receiver-side bound on <c>RPC_DrainStolen</c> is the maximum of this across the
        /// shipped <c>AbilityRegistrySO</c> (see <c>StealRules.MaxSingleSteal</c>), so a new
        /// steal ability that forgets to override it contributes nothing to the bound and gets
        /// its steals rejected. <c>StealRulesTests</c> pins every ability whose source calls the
        /// RPC against this override so the omission turns the suite red instead of shipping.
        /// </para>
        /// </remarks>
        public virtual float NominalStealAmount => 0f;

        /// <summary>The numbers the balance oracle reads off this ability (zero where the ability does not own them).</summary>
        public virtual AbilityOracleFacts OracleFacts => default;

        /// <summary>
        /// The stun, root or timed slow this ability sends its victims through
        /// <c>ChickenController.RPC_ApplyStun</c> / <c>RPC_ApplyRoot</c> / <c>RPC_ApplyAbilitySlow</c>,
        /// as authored (before the victim's passive shortens it). <see cref="Gameplay.ControlEmission.None"/>
        /// for every ability that sends none.
        /// </summary>
        /// <remarks>
        /// Declared for the same reason as <see cref="NominalStealAmount"/>: the receiver-side bound on
        /// those RPCs is derived from this across the shipped registry
        /// (<c>ControlClaimRules.CeilingFor</c>, F4), so an ability that sends control without
        /// declaring it contributes nothing and its stuns are rejected at the victim.
        /// <c>ControlClaimRulesTests</c> pins every ability whose source calls one of the three RPCs
        /// against this override. Root Egg declares its root although the zone sends it.
        /// </remarks>
        public virtual Gameplay.ControlEmission EmittedControl => Gameplay.ControlEmission.None;

        /// <summary>
        /// The strength of the knockback this ability sends its victims through
        /// <c>ChickenController.RPC_ApplyKnockbackFrom</c>, as authored. 0 for every ability that shoves nobody.
        /// </summary>
        /// <remarks>
        /// Declared for the same reason as <see cref="EmittedControl"/>: the receiver-side bound on that RPC is the
        /// maximum of this across the shipped registry (<c>ControlClaimRules.KnockbackCeiling</c>, A19), so an
        /// ability that shoves without declaring it contributes nothing and a shove stronger than the rest of the
        /// pool is refused at the victim. <c>KnockbackClaimTests</c> pins every ability whose source sends a
        /// knockback against this override.
        /// </remarks>
        public virtual float EmittedKnockback => 0f;

        // ---- Aim descriptor (FEEDBACK.md §4 / §8) ------------------------------
        // One declarative shape per ability, used by every consumer that needs to
        // agree on "what does this ability cover": the hold-to-aim preview, the
        // target threat-overlay, the usability gate above, and OnActivate itself via
        // GatherTargets/HasAnyTarget below. Defaults are chosen so an ability that
        // doesn't override anything is inert (AimShape.None) rather than silently
        // wrong — see AbilityAimTests' completeness check.

        /// <summary>Landing-ring radius drawn for <see cref="AbilityAimShape.Jump"/> abilities. Not a per-ability tunable — the ring is cosmetic, the jump length is what <see cref="AimForwardOffset"/> describes.</summary>
        public const float JumpLandingRadius = 1.0f;

        /// <summary>
        /// The shape this ability's area occupies. Default is <c>None</c> (no area,
        /// self-buff) so every ability that actually scans for a target must opt in
        /// explicitly — see the per-ability table in FEEDBACK.md §4. Deliberately
        /// NOT derived from <see cref="JumpTier"/>: Doppelganger sets JumpTier=Big
        /// for its decoy-spawn teleport but is a pure self-buff with no target area
        /// (AffectsSelf below), so an implicit "JumpTier != None ⇒ Jump" default
        /// would have silently mis-classified it as an offensive ability.
        /// <para>
        /// <b>Authored, not resolved.</b> Every consumer reads <see cref="AimShape"/>, which is this shape after the project's
        /// <see cref="AbilityTargeting.Mode"/>: under <see cref="TargetingMode.RangeOnly"/> a victim-picking shape collapses
        /// to a caster-centred circle of <see cref="AimRadius"/>.
        /// </para>
        /// </summary>
        public virtual AbilityAimShape AuthoredAimShape => AbilityAimShape.None;

        /// <summary>True when the live <see cref="AbilityTargeting.Mode"/> turns this ability's authored shape into a plain
        /// circle round the caster (<see cref="AbilityTargeting.Collapses"/>).</summary>
        public bool IsRangeOnlyCollapsed => AbilityTargeting.Collapses(AuthoredAimShape, PlacesZone, AbilityTargeting.Mode);

        /// <summary>The shape every consumer reads: <see cref="AuthoredAimShape"/>, or <see cref="AbilityAimShape.SelfCircle"/>
        /// when <see cref="IsRangeOnlyCollapsed"/>.</summary>
        public AbilityAimShape AimShape => IsRangeOnlyCollapsed ? AbilityAimShape.SelfCircle : AuthoredAimShape;

        /// <summary>Radius of the circle/cone/landing ring. Falls back to <see cref="IndicatorRange"/> so most abilities need only one override.</summary>
        public virtual float AimRadius => IndicatorRange;

        /// <summary>
        /// The name of the serialized float behind <see cref="AimRadius"/>, or null where none may be tuned. The balance solver names a
        /// value by asset and field; this lets it do so without naming a concrete ability type.
        /// </summary>
        public virtual string AimRadiusField => null;

        /// <summary>The serialized floats that are this ability's cooldowns (<see cref="Cooldown"/> unless the ability keeps others).</summary>
        public virtual string[] CooldownFields => new[] { nameof(Cooldown) };

        /// <summary>
        /// How far along the caster's forward the shape's <i>defining point</i> sits, in
        /// metres. Read two ways depending on <see cref="AimShape"/>, and both are
        /// deliberate — one serialized field serves both rather than adding a second one to
        /// every SO plus an asset migration:
        /// <list type="bullet">
        ///   <item><see cref="AbilityAimShape.ForwardCircle"/> / <see cref="AbilityAimShape.Jump"/>:
        ///   the <b>centre</b> of the circle. The shape is detached from the caster once the
        ///   offset exceeds the radius.</item>
        ///   <item><see cref="AbilityAimShape.Capsule"/>: the <b>far end of the axis</b>. The
        ///   shape always touches the caster, because the near cap is centred on them.</item>
        /// </list>
        /// Under both readings total forward reach is <c>AimForwardOffset + AimRadius</c>.
        /// Ignored by the caster-centred shapes. 0 when <see cref="IsRangeOnlyCollapsed"/>; authored in
        /// <see cref="AuthoredAimForwardOffset"/>.
        /// </summary>
        public float AimForwardOffset => IsRangeOnlyCollapsed ? 0f : AuthoredAimForwardOffset;

        /// <summary>The authored <see cref="AimForwardOffset"/>, before the targeting mode.</summary>
        public virtual float AuthoredAimForwardOffset => 0f;

        /// <summary>Full arc in degrees for <see cref="AbilityAimShape.Cone"/>. 360 degenerates to a full circle; always 360 when
        /// <see cref="IsRangeOnlyCollapsed"/>. Authored in <see cref="AuthoredAimConeAngle"/>.</summary>
        public float AimConeAngle => IsRangeOnlyCollapsed ? 360f : AuthoredAimConeAngle;

        /// <summary>The authored <see cref="AimConeAngle"/>, before the targeting mode.</summary>
        public virtual float AuthoredAimConeAngle => 360f;

        /// <summary>
        /// Must this ability's aim shape be resolved from the caster's pose <i>before</i>
        /// their teleport jump rather than after it?
        ///
        /// <c>AbilityController.TryActivate</c> normally jumps first and resolves after,
        /// which is right for a shape anchored on the caster: an ability that blinks and
        /// then detonates should detonate where it landed. A <see cref="AbilityAimShape.Capsule"/>
        /// is the opposite case — it describes the lane the caster sweeps <i>through</i>, so
        /// its origin is the take-off point. Flying Peck is the ability this exists for:
        /// with <c>JumpTier: Short</c> its lane was resolving 5 m past the press point, so it
        /// flew over everything the player aimed at while the telegraph drew the lane at the
        /// live position.
        ///
        /// Keyed off the shape, never off an ability's name, so a future capsule ability
        /// inherits the correct ordering without anyone remembering to special-case it.
        /// </summary>
        public bool ResolvesBeforeJump => AimShape == AbilityAimShape.Capsule;

        /// <summary>
        /// Is the pose this cast was aimed from already gone, and unrecoverable, by the time
        /// a peer observes the cast event? True only for an ability that resolves before its
        /// own teleport (<see cref="ResolvesBeforeJump"/>) <i>and</i> actually teleports —
        /// Flying Peck, today the only one.
        ///
        /// The take-off pose is not replicated (this stage adds no networked state and no
        /// RPCs), and every observer runs after the jump has landed, so anything that tries
        /// to re-derive the cast's footprint locally would draw or spark it a full jump
        /// length off. Two consumers opt out on this rather than each restating the rule:
        /// <c>HitFeedback.ConfirmHits</c> (skips per-victim sparks, keeps the caster's punch)
        /// and <c>AbilityRangeIndicator.ObserveCast</c> (falls back to a caster self-ring
        /// instead of drawing a mislocated lane).
        /// </summary>
        public bool CastPoseIsUnreconstructable => ResolvesBeforeJump && JumpTier != JumpLengthTier.None;

        /// <summary>
        /// Does aiming this ability mean aiming a <i>direction</i>? True for every shape
        /// whose footprint moves when the caster turns, which is what
        /// the soft-lock preview and the bots turn the bird for before a cast (FEEDBACK.md §2.3).
        /// </summary>
        /// <remarks>
        /// Written as an exclusion list rather than an inclusion list on purpose: this used
        /// to be three hard-coded shape comparisons inside <c>ChickenController</c>, so
        /// adding <see cref="AbilityAimShape.Capsule"/> would have silently taken aim-rotate
        /// away from the two most directional abilities in the game. Inverting it makes a
        /// newly added shape directional by default — a harmless wrong answer (you can turn
        /// while aiming a circle) instead of a broken one.
        /// </remarks>
        public bool IsDirectionalAim => AimShape switch
        {
            AbilityAimShape.None         => false, // nothing to aim
            AbilityAimShape.SelfCircle   => false, // caster-centred, rotation-invariant
            AbilityAimShape.Aura         => false,
            AbilityAimShape.SingleTarget => false, // resolves by distance, not by facing
            _                            => true,  // Cone, ForwardCircle, Jump, Capsule, …
        };

        /// <summary>
        /// True for the movement abilities (Speed Burst, Shadowstep, Roll &amp; Push) whose direction comes from where the
        /// player is moving, on every device, rather than from the aim (Phase 6 chunk 5, A7). A declared property, never
        /// inferred from a name.
        /// </summary>
        public virtual bool FollowsMovementNotAim => false;

        /// <summary>Does the aim (explicit aim byte / pad magnetism / touch soft-lock) steer this move? Directional shapes
        /// and single-target picks do; self shapes, auras and <see cref="FollowsMovementNotAim"/> moves do not.</summary>
        public bool UsesAim => !FollowsMovementNotAim && AimShape switch
        {
            AbilityAimShape.Cone          => true,
            AbilityAimShape.ForwardCircle => true,
            AbilityAimShape.Capsule       => true,
            AbilityAimShape.Jump          => true,
            AbilityAimShape.SingleTarget  => true,
            _                             => false,
        };

        /// <summary>Does the bird turn to the aim on the fire tick? <see cref="UsesAim"/> minus single-target, which keeps
        /// its heading and only changes WHO it picks.</summary>
        public bool RotatesToAim => UsesAim && AimShape != AbilityAimShape.SingleTarget;

        /// <summary>
        /// True for abilities that <i>place</i> something (an <c>AbilityZone</c>) instead of
        /// resolving a hit at the instant of the cast. Their aim shape is real — it is the
        /// zone's footprint, and the telegraph draws it correctly — but nobody is hit when
        /// the button is released; the hit happens later, in <c>AbilityZone</c>'s own tick.
        /// Feather Trap, Root Egg, Smoke Roost (Static AoE) and Feather Aura (Aura). See
        /// <see cref="ReportsCastHits"/> for why this needs to be declared rather than inferred.
        /// </summary>
        /// <remarks>
        /// <b>Derived from the authored <see cref="AreaKind"/>, no longer a per-ability override:</b> every area
        /// spawns an <c>AbilityZone</c> (WP4 moved Feather Aura onto a Caster-anchored one). Where only a <i>placed</i>
        /// zone is meant - one worth dropping on empty ground (<c>BotController</c>'s cast-without-a-target rule, the
        /// <c>cw_autozone</c> pick) - test <c>AreaKind == AreaEffectKind.StaticAoE</c>, not this.
        /// </remarks>
        public bool PlacesZone => AreaKind != AreaEffectKind.None;

        /// <summary>
        /// The lasting area this ability creates, built from its own serialized fields; false for
        /// <see cref="AreaEffectKind.None"/>. Overridden by every ability whose <see cref="AreaKind"/> is not None
        /// (<c>AreaEffectTypeTests</c> pins both directions and that the spec equals the authored fields).
        /// </summary>
        public virtual bool TryGetAreaEffect(out AreaEffectSpec spec)
        {
            spec = default;
            return false;
        }

        /// <summary>
        /// Is <c>AbilityController.LastCastHitCount</c> a meaningful hit-vs-whiff verdict for
        /// this ability? False in exactly two cases, unified into one predicate so no
        /// consumer has to restate them (and so a future ability cannot join the wrong
        /// bucket by omission):
        /// <list type="bullet">
        ///   <item><b>Self-buffs.</b> <see cref="GatherTargets"/> only returns candidates
        ///   inside an aim shape, and <see cref="AbilityAimShape.None"/> has no shape, so a
        ///   self-buff always reports 0.</item>
        ///   <item><b>Placed zones</b> (<see cref="PlacesZone"/>). Root Egg spawns at the
        ///   caster's own feet with <see cref="AffectsSelf"/> false, so on open ground it
        ///   reports 0 on <i>every single cast</i> — a perfectly placed trap was being
        ///   whiff-styled every time.</item>
        /// </list>
        /// Every whiff-vs-hit consumer gates on this: <c>HitFeedback.ObserveOwnCast</c> and
        /// <c>AbilityRangeIndicator.ObserveCast</c>'s grey cast ring (FEEDBACK.md §3.3).
        /// A placed zone gets its confirmation later instead, when the zone actually fires
        /// (<c>AbilityZone.Render</c> → <c>HitFeedback.NotifyZoneTriggered</c>).
        /// </summary>
        public bool ReportsCastHits => AimShape != AbilityAimShape.None && !PlacesZone;

        /// <summary>
        /// Is a cast-time hit count of <b>zero</b> a miss for this ability? The narrower
        /// half of <see cref="ReportsCastHits"/>, and the only thing the grey whiff ring
        /// should ever gate on.
        ///
        /// The two questions come apart for gap-closers. Dive Bomb declares a real
        /// <see cref="AbilityAimShape.Capsule"/> and genuinely robs whoever it sweeps
        /// through, so <see cref="ReportsCastHits"/> is true and must stay true — a landed
        /// dive still earns its hit-confirm sparks. But since playtest item 5 it also fires
        /// with nobody in the lane, because the dive itself is the point. Reading that as a
        /// whiff would grey-ring the player for doing exactly what they asked for: the same
        /// bug class as the placed-zone false whiff fixed on 2026-08-02, arriving from the
        /// other direction.
        ///
        /// Derived from <see cref="RequiresEnemyInRange"/> rather than declared separately,
        /// so the two can never disagree. An ability that refuses to fire without a target
        /// can only reach zero hits by having genuinely lost one between the gate and the
        /// scan — a real miss. An ability that is allowed to fire without one cannot be
        /// missing when it reports zero; that is its normal case.
        /// </summary>
        public bool ZeroHitsIsAWhiff => ReportsCastHits && RequiresEnemyInRange;

        /// <summary>Does this ability's area mark rival chickens?</summary>
        public virtual bool AffectsEnemies => true;

        /// <summary>Does this ability's area mark the caster themselves (self-buffs)?</summary>
        public virtual bool AffectsSelf => false;

        /// <summary>
        /// Per-ability <b>eligibility</b> condition beyond geometry. Called only after the
        /// geometric test passes, and only from <see cref="WouldAffect"/>.
        /// </summary>
        /// <remarks>
        /// <b>What actually overrides this today</b> — a cargo requirement (Snatch, Sneaky
        /// Steal, Scrap, Roll Trample all reject an empty-handed rival), Dust Kick's rear-arc
        /// restriction, and Sneaky Steal's per-victim lock. That is the complete list. (The base wall sits in
        /// <see cref="WouldAffect"/> itself, for every ability.)
        ///
        /// <b>Immunity is deliberately NOT one of them, and must not become one.</b> A control
        /// -immune chicken (Immovable) is still <i>eligible</i>: it is gathered, it counts
        /// toward <c>AbilityController.LastCastHitCount</c>, and it keeps
        /// <see cref="RequiresEnemyInRange"/> satisfiable. Filtering it out here would make an
        /// ability refuse to fire because the only rival nearby is Immovable, and would
        /// whiff-style a cast that genuinely reached someone. The "it landed on nothing"
        /// half is <see cref="IsEffectNullified"/> instead — see there for the split.
        /// </remarks>
        protected virtual bool ExtraTargetFilter(Gameplay.ChickenController caster, Gameplay.ChickenController candidate) => true;

        /// <summary>
        /// Is <i>everything</i> this ability does to a target a control effect — knockback,
        /// stun, root or ability-slow — with nothing else left over? Declared per ability,
        /// never inferred.
        /// </summary>
        /// <remarks>
        /// <b>Declared, because nothing already authored answers it.</b>
        /// <see cref="AbilityCategory.Control"/> is the obvious candidate and is wrong in both
        /// directions: Mark/Kill is categorised Control but applies an execute mark, which no
        /// immunity stops; Roll Push is pure knockback and declares no category at all.
        /// Category is a design-pool label, not a statement about what lands on a victim.
        ///
        /// <b>Mixed abilities are false, on purpose.</b> Snatch shoves <i>and</i> robs. Against
        /// an Immovable rival the shove is dropped and the theft goes through untouched, so
        /// "IMMUNE" over their head would be a lie — Immovable's counterplay <i>is</i> cargo
        /// (see <c>ImmovableAbilitySO</c>). Only an ability with nothing left over after the
        /// control is removed may set this true.
        ///
        /// <b>Placed zones are false too</b>, for a different reason: a zone's slow and root
        /// reach the victim later, through <c>ChickenController.CheckAbilityZoneSlow</c>
        /// (auras included, WP4), not at the cast, so there is no cast-time hit to grey out.
        /// (Since 2026-11-05 that check also refuses a control-immune chicken.)
        /// </remarks>
        public virtual bool TargetEffectIsPurelyControl => false;

        /// <summary>
        /// <b>Eligible, but the effect will land on nothing.</b> The third state between
        /// "outside the shape" and "will be hit": <paramref name="candidate"/> is gathered,
        /// counted and telegraphed exactly as before, and every effect this ability would
        /// deliver to them is refused at <c>ChickenController</c>'s immunity chokepoints.
        /// </summary>
        /// <remarks>
        /// <b>Why this is not folded into <see cref="ExtraTargetFilter"/>.</b> Eligibility and
        /// effect are different questions and the codebase needs both answers. Dropping an
        /// immune target out of <see cref="GatherTargets"/> would silently change two things
        /// that have nothing to do with feedback: <see cref="RequiresEnemyInRange"/> usability
        /// (an ability refusing to fire because the only rival in range is Immovable) and
        /// <c>LastCastHitCount</c> (a cast that reached someone being styled as a whiff via
        /// <see cref="ZeroHitsIsAWhiff"/>). Keeping the target eligible and marking it
        /// unaffected changes the feedback and only the feedback.
        ///
        /// Two consumers, and they are the two halves of the same story — FEEDBACK.md §2.2's
        /// grey ⃠ bracket (<c>AbilityTelegraph.UpdateMarks</c>, "nothing will happen") and
        /// §3.2 case 15's grey <c>IMMUNE</c> text (<c>HitFeedback.ConfirmHits</c>, "nothing
        /// happened"). Both run on every peer off already-replicated state; no RPC, no new
        /// networked field. <c>IsControlImmune</c> is readable everywhere for exactly this
        /// reason.
        /// </remarks>
        /// <remarks>
        /// Phase 7 chunk D adds the steal-proof half: a pure-steal ability is nullified by
        /// <c>IsStealProof</c>; a steal + control ability (Snatch) only when the candidate is
        /// steal-proof AND control-immune (Egg Shell), because Turtle Mode's shell still lets the
        /// shove land.
        /// </remarks>
        public bool IsEffectNullified(Gameplay.ChickenController caster, Gameplay.ChickenController candidate)
        {
            if (candidate == null || candidate == caster) return false;
            // A2: a slow-only effect is refused by the narrower slow immunity (the Shield's walk), which a
            // control-immunity window implies; checked first so the walker reads grey too.
            if (TargetEffectIsOnlySlow) return candidate.IsSlowImmune;
            if (TargetEffectIsPurelyControl) return candidate.IsControlImmune;
            if (!TargetEffectIncludesSteal) return false;
            return candidate.IsStealProof && (!TargetEffectIncludesControl || candidate.IsControlImmune);
        }

        /// <summary>
        /// Does this ability's effect on a target include taking its cargo (<c>RPC_DrainStolen</c>)?
        /// Declared per ability, like <see cref="TargetEffectIsPurelyControl"/>. A steal-proof
        /// target (Egg Shell, Turtle Mode) refuses it.
        /// </summary>
        public virtual bool TargetEffectIncludesSteal => false;

        /// <summary>
        /// Is a slow the whole of this ability's effect on a target? Derived from what the ability already
        /// authors, so it cannot drift: a slow zone or aura (<see cref="TryGetAreaEffect"/> with
        /// <see cref="ZoneEffect.Slow"/>; Feather Aura, Feather Trap, Smoke Roost) or a pure-control cast whose
        /// emission is a timed slow (Dust Kick). Exactly the effects <c>ChickenController.IsSlowImmune</c> refuses
        /// (<c>RPC_ApplyAbilitySlow</c> and <c>CheckAbilityZoneSlow</c>), so <see cref="IsEffectNullified"/> asks
        /// that window for them. Presentation only: eligibility and resolution never read it.
        /// </summary>
        public bool TargetEffectIsOnlySlow =>
            TryGetAreaEffect(out var spec)
                ? spec.Effect == ZoneEffect.Slow
                : TargetEffectIsPurelyControl && EmittedControl.Kind == ControlKind.Slow;

        /// <summary>
        /// Does the effect on a target ALSO include a control effect (knockback / stun / root / slow)
        /// besides the steal? Only meaningful when <see cref="TargetEffectIncludesSteal"/> is true
        /// (Snatch: steal + shove). A pure-control ability uses <see cref="TargetEffectIsPurelyControl"/>.
        /// </summary>
        public virtual bool TargetEffectIncludesControl => false;

        /// <summary>
        /// Geometry only: is <paramref name="candidate"/> inside this ability's aim
        /// shape right now? True even for a candidate that <see cref="WouldAffect"/>
        /// will go on to reject via <see cref="ExtraTargetFilter"/> — the telegraph
        /// (Stage 3) uses that gap to draw the grey "in the area but no effect"
        /// overlay (FEEDBACK.md §2.2) instead of a valid-target one.
        /// </summary>
        public bool IsInAimShape(Gameplay.ChickenController caster, Gameplay.ChickenController candidate)
        {
            if (caster == null || candidate == null) return false;
            return IsInAimShape(caster, candidate, caster.transform.forward);
        }

        /// <summary><see cref="IsInAimShape(Gameplay.ChickenController, Gameplay.ChickenController)"/> as if the caster
        /// faced <paramref name="forward"/>: the local aim preview and the touch / pad soft-lock ask "what would be inside
        /// the shape if I turned there" without turning the bird.</summary>
        public bool IsInAimShape(Gameplay.ChickenController caster, Gameplay.ChickenController candidate, Vector3 forward)
        {
            if (caster == null || candidate == null) return false;
            return AbilityAim.InShape(AimShape, caster.transform.position, forward,
                candidate.transform.position, AimRadius, AimForwardOffset, AimConeAngle);
        }

        /// <summary>
        /// Per-candidate <b>eligibility</b>: in-shape AND alive AND on the right side
        /// (<see cref="AffectsSelf"/>/<see cref="AffectsEnemies"/>) AND passes
        /// <see cref="ExtraTargetFilter"/>. It must always imply
        /// <see cref="IsInAimShape"/>, never the reverse — that invariant is EditMode-locked
        /// and is what lets the telegraph's grey "in the area, no effect" overlay be the
        /// exact gap between the two.
        ///
        /// A claimed base's wall between caster and candidate refuses here too (<see cref="Gameplay.BaseWallRules"/>).
        ///
        /// <b>Eligibility is not selection.</b> For a shape that hits everything it covers
        /// the two coincide, but a <see cref="AbilityAimShape.SingleTarget"/> ability has
        /// several eligible candidates and hits one. <see cref="GatherTargets"/> owns that
        /// resolution step; ask it, not this, for "who actually gets hit".
        ///
        /// <b>Eligibility is not effect either.</b> A control-immune target is eligible and
        /// gets hit; the hit simply does nothing. Ask <see cref="IsEffectNullified"/>, not
        /// this, for "will it accomplish anything" — that is what the grey ⃠ bracket and the
        /// <c>IMMUNE</c> text are about, and folding it in here would change usability and
        /// whiff styling as a side effect.
        ///
        /// <b>Decoys are legitimate targets</b> (Maestro's call — an ability that phased
        /// through a Doppelganger would have no reason to exist). The attacker commits, pays
        /// the cooldown and gets nothing of value; the decoy cannot score, carry, deposit,
        /// credit a kill or change a player count, which is enforced at those systems rather
        /// than by refusing to aim at it. As a bonus this removes a latent hazard: targeting
        /// legality no longer depends on whether <c>Doppelganger.Spawned</c> happened to run
        /// before <c>ChickenController.Spawned</c> on a given peer.
        /// </summary>
        public bool WouldAffect(Gameplay.ChickenController caster, Gameplay.ChickenController candidate)
        {
            if (caster == null || candidate == null) return false;
            return WouldAffect(caster, candidate, caster.transform.forward);
        }

        /// <summary><see cref="WouldAffect(Gameplay.ChickenController, Gameplay.ChickenController)"/> with the caster
        /// facing <paramref name="forward"/> instead of its real heading.</summary>
        public bool WouldAffect(Gameplay.ChickenController caster, Gameplay.ChickenController candidate, Vector3 forward)
        {
            if (caster == null || candidate == null) return false;

            bool isSelf = candidate == caster;
            if (isSelf && !AffectsSelf) return false;
            if (!isSelf && !AffectsEnemies) return false;

            if (candidate.Combat != null && candidate.Combat.IsDead) return false;

            if (!IsInAimShape(caster, candidate, forward)) return false;

            // No ability crosses a base wall (BaseWallRules). After the shape, so a walled rival is the grey
            // "in the area, no effect" gap, and every consumer of this one predicate refuses it alike.
            if (!isSelf && Gameplay.PlayerBase.WallBetween(caster.transform.position, candidate.transform.position)) return false;

            return ExtraTargetFilter(caster, candidate);
        }

        /// <summary>
        /// Zero-allocation scratch buffer for <see cref="GatherTargets"/> calls made
        /// from inside <see cref="OnActivate"/>. Safe as a shared static because Unity
        /// runs single-threaded and every <c>OnActivate</c> call fully consumes the
        /// buffer synchronously before returning — no ability holds a reference to it
        /// across activations.
        /// </summary>
        [System.NonSerialized] protected static readonly List<Gameplay.ChickenController> _scratch = new List<Gameplay.ChickenController>(4);

        /// <summary>
        /// <b>Resolution:</b> fills <paramref name="buffer"/> with the chickens this ability
        /// will actually hit if it fires right now, in ascending distance order from the
        /// shape's centre (<see cref="AbilityAim.ShapeCenter"/>).
        ///
        /// This is the ONLY target scan in the codebase. <see cref="OnActivate"/>,
        /// <c>AbilityController.TryActivate</c>'s hit count, the hold-to-aim telegraph's
        /// valid-target marks and <c>HitFeedback.ConfirmHits</c> all consume this one call,
        /// so what the player sees marked is exactly what gets hit.
        ///
        /// <b>Eligibility (<see cref="WouldAffect"/>) is filtered here; selection is decided
        /// here too.</b> A <see cref="AbilityAimShape.SingleTarget"/> ability is eligible
        /// against every carrier in range but only ever robs one of them, so the buffer is
        /// truncated to the nearest — otherwise the telegraph lit up three rivals for a cast
        /// that took from one.
        ///
        /// Iterates <see cref="Gameplay.ChickenController.ActiveControllers"/> (≤4 entries)
        /// and insertion-sorts — cheap enough to not need <see cref="System.Linq"/>, which
        /// would allocate.
        /// </summary>
        public int GatherTargets(Gameplay.ChickenController caster, List<Gameplay.ChickenController> buffer) =>
            GatherTargets(caster, buffer, caster != null ? caster.CastAim : Vector3.zero);

        /// <summary>
        /// <see cref="GatherTargets(Gameplay.ChickenController, List{Gameplay.ChickenController})"/> for a caster aiming
        /// along <paramref name="aimDirection"/> (world XZ, zero = just use facing). Directional shapes are evaluated as
        /// if the caster faced the aim, so the local preview and the authority's post-rotation scan agree; a
        /// <see cref="AbilityAimShape.SingleTarget"/> ability picks the eligible target with the smallest angle to the
        /// aim instead of the nearest. An ability that does not <see cref="UsesAim"/> ignores the aim.
        /// </summary>
        public int GatherTargets(Gameplay.ChickenController caster, List<Gameplay.ChickenController> buffer,
                                 Vector3 aimDirection)
        {
            buffer.Clear();
            if (caster == null) return 0;

            aimDirection = Planar.Flat(aimDirection);
            bool aimed = UsesAim && aimDirection.sqrMagnitude > 1e-6f;
            Vector3 forward = aimed && RotatesToAim ? aimDirection.normalized : caster.transform.forward;

            var all = Gameplay.ChickenController.ActiveControllers;
            Vector3 center = AbilityAim.ShapeCenter(AimShape, caster.transform.position, forward, AimForwardOffset);

            for (int i = 0; i < all.Count; i++)
            {
                var candidate = all[i];
                if (candidate == null || !WouldAffect(caster, candidate, forward)) continue;

                float distSqr = Planar.SqrDistance(center, candidate.transform.position);
                int insertAt = buffer.Count;
                for (int j = 0; j < buffer.Count; j++)
                {
                    if (Planar.SqrDistance(center, buffer[j].transform.position) > distSqr) { insertAt = j; break; }
                }
                buffer.Insert(insertAt, candidate);
            }

            // Single-target abilities resolve to exactly the nearest eligible candidate. Done
            // after the sort rather than by tracking a running minimum so there is one
            // ordering rule for every shape, and so index 0 keeps meaning "nearest" for the
            // OnActivate implementations that already rely on it.
            if (AimShape == AbilityAimShape.SingleTarget && buffer.Count > 1)
            {
                // With an explicit aim byte (no current client sends one) the pick is the target nearest the aim DIRECTION; the
                // nearest-first order above is the tie-break, so aim 0 and equal angles keep today's behaviour.
                int keep = aimed ? SmallestAngleIndex(caster, buffer, aimDirection) : 0;
                if (keep > 0) buffer[0] = buffer[keep];
                buffer.RemoveRange(1, buffer.Count - 1);
            }

            return buffer.Count;
        }

        /// <summary>
        /// Is there any <i>eligible</i> candidate right now? Early-outs on the first hit, no
        /// buffer — cheap enough for per-frame HUD polling (<see cref="IsUsable"/>,
        /// <c>AbilityRangeIndicator</c>). Deliberately eligibility and not resolution: a
        /// single-target ability with three carriers in range is just as usable as one with
        /// a single carrier, so the grey-out only ever needs to know "any".
        /// </summary>
        public bool HasAnyTarget(Gameplay.ChickenController caster)
        {
            if (caster == null) return false;
            var all = Gameplay.ChickenController.ActiveControllers;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && WouldAffect(caster, all[i])) return true;
            }
            return false;
        }

        [System.NonSerialized] private static readonly Vector2[] _angleScratch = new Vector2[8];

        private static int SmallestAngleIndex(Gameplay.ChickenController caster,
                                              List<Gameplay.ChickenController> candidates, Vector3 aim)
        {
            int n = Mathf.Min(candidates.Count, _angleScratch.Length);
            Vector3 origin = caster.transform.position;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = candidates[i].transform.position;
                _angleScratch[i] = new Vector2(p.x - origin.x, p.z - origin.z);
            }
            int best = CluckWars.Input.AimSoftLock.PickClosestAngle(new Vector2(aim.x, aim.z), _angleScratch, n, 180f);
            return best < 0 ? 0 : best;
        }

        /// <summary>
        /// Pre-commitment gate: is this ability wired up well enough to run at all? Checked
        /// once per press, immediately before <c>AbilityController.TryActivate</c> commits
        /// the slot's active flag, its duration timer and the cooldown — so a false here costs
        /// the player nothing.
        /// </summary>
        /// <remarks>
        /// <b>Not the same question as <see cref="IsUsable"/>.</b> <c>IsUsable</c> asks
        /// "would this ability accomplish anything right now" — a gameplay question, polled
        /// continuously, which is why it feeds the HUD grey-out. <c>CanActivate</c> asks "is
        /// this ability wired up well enough to run at all" — a wiring question, and a false
        /// is a genuine bug (an unassigned prefab, a missing registry) that the player should
        /// not be charged a cast and a cooldown for.
        ///
        /// It deliberately does <b>not</b> reach the HUD. Routing a wiring failure into the
        /// grey-out would trade a silent failure for a button that is dead forever with no
        /// explanation — quieter, not better. A press that refuses and logs why is the louder
        /// of the two, which is the one this project wants.
        ///
        /// An override is expected to have <b>already logged the reason</b> before returning
        /// false — that is <see cref="AbilityContext.CanSpawnZone"/>'s contract — so the
        /// caller only has to return. Returning false silently would reintroduce exactly the
        /// failure this gate exists to surface.
        /// </remarks>
        /// <para>
        /// <b>Default (A20):</b> an ability that declares a lasting area (<see cref="PlacesZone"/>) needs the zone
        /// prefab chain, so the base asks <see cref="AbilityContext.CanSpawnZone"/> for it; everything else is always
        /// wired. An override adds its own checks on top of <c>base.CanActivate(ctx)</c>.
        /// </para>
        public virtual bool CanActivate(AbilityContext ctx) => !PlacesZone || ctx.CanSpawnZone(LogSource, LogName);

        /// <summary>Log source tag of this ability: its class name without the suffix (<c>FeatherTrap</c>).</summary>
        protected string LogSource => AbilityLogNames.Source(GetType().Name);

        /// <summary>The ability's name as a log line spells it: the class name in words (<c>Feather Trap</c>).</summary>
        protected string LogName => AbilityLogNames.Words(GetType().Name);

        /// <summary>
        /// Spawns the lasting area this ability declares (<see cref="TryGetAreaEffect"/>) where the caster stands and
        /// faces. The one spawn call of every zone ability (A20); false when nothing was spawned (logged).
        /// </summary>
        protected bool SpawnArea(AbilityContext ctx)
        {
            TryGetAreaEffect(out var spec);
            return SpawnArea(ctx, spec);
        }

        /// <summary><see cref="SpawnArea(AbilityContext)"/> with a spec the ability adjusted for this cast (the Slow aura's run time).</summary>
        protected bool SpawnArea(AbilityContext ctx, in AreaEffectSpec spec)
        {
            var caster = ctx.Controller.transform;
            return AreaEffectSpawner.Spawn(ctx, spec, AreaEffectSpawner.Placement(caster.position, caster.forward, spec), LogSource, LogName);
        }

        /// <summary>
        /// True for stealth effects (Invisibility, Smoke Roost's fade): they fade the caster through
        /// <c>VisualOpacity</c> and END the moment the caster successfully casts any other move
        /// (Phase 6 chunk 3, "using a move breaks it"). A fizzle, refusal, hold or preview never breaks it.
        /// Smoke Roost's cloud is a separate zone and persists.
        /// </summary>
        public virtual bool IsStealth => false;

        /// <summary>
        /// True when a successful cast of ANY OTHER move ends this ability's run (Phase 6 chunk 3): stealth
        /// ("using a move breaks it") and Peck's 0.4 s lock. Everything else keeps running alongside a new cast.
        /// </summary>
        public virtual bool EndsOnNextMove => IsStealth;

        /// <summary>
        /// True when a RUNNING cast has nothing left to act on, so the controller cuts it (no landing, cooldown stays
        /// spent). Asked every authority tick while the slot runs. Default false: only a cast with a target that others can
        /// remove (Peck's pile) overrides it. The answer is read from this peer's replicated view, so it can lag one round trip.
        /// </summary>
        public virtual bool HasLostItsTarget(Gameplay.ChickenController caster) => false;

        // ---- Declared traits (A15) -------------------------------------------------------------------------------
        // Code outside this folder asks an ability what it does, never which class it is: no "is XxxAbilitySO"
        // anywhere else (AbilityTraitTests). A new ability answers these and every bot, kit rule, HUD and effect
        // that keys on the answer picks it up with no edit.

        /// <summary>
        /// Which of the shipped jobs this ability does (<see cref="AbilityJob"/>), or None. Declared by the class.
        /// Presentation keys its job-specific beats on it (the shell, the speed streaks, the grab lines), bots and
        /// kits their rules (a kit needs a Peck; Death Mark needs a stun source).
        /// </summary>
        public virtual AbilityJob Job => AbilityJob.None;

        /// <summary>True for a shell that makes the caster steal-proof while it runs (Shield, Egg Shell): a bot raises
        /// it when a thief closes in.</summary>
        public virtual bool GrantsStealProof => false;

        /// <summary>For an ability with a timed second phase (<see cref="HasFollowUpPhase"/>): how long that phase
        /// lasts (the Shield's egg). 0 for everything else.</summary>
        public virtual float FollowUpPhaseSeconds => 0f;

        /// <summary>
        /// The stable id of this ability's icon: the key of <c>AbilityIconStyle</c>'s table and of its sprite file
        /// (<c>Icon_&lt;IconId&gt;.png</c>). The class name by default; a class that is renamed overrides this with
        /// its old id, and a variant that shares another ability's art returns that ability's id.
        /// </summary>
        public virtual string IconId => GetType().Name;

        public abstract void OnActivate(AbilityContext ctx);

        /// <summary>The end of the active window. Nothing by default: most abilities are a one-shot at activation.
        /// Override to undo what <see cref="OnActivate"/> switched on (a speed modifier, a shell, a fade).</summary>
        public virtual void OnDeactivate(AbilityContext ctx) { }
    }
}
