using CluckWars.Abilities;
using CluckWars.Injection;
using CluckWars.Logging;
using CluckWars.Networking;
using Fusion;
using UnityEngine;
using Zenject;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// Tags which system is currently contributing a slow to a chicken.
    /// Multiple sources can be active simultaneously; the minimum multiplier wins.
    /// Tracked so a future passive can exempt a specific source (e.g. a passive
    /// that ignores pile slow but not ability slow).
    /// </summary>
    [System.Flags]
    public enum SlowSource : byte
    {
        None      = 0,
        Collision = 1 << 0, // Two chickens brushing each other (GDD §6.1).
        Pile      = 1 << 1, // Standing on a food pile while collecting (GDD §6.2).
        Ability   = 1 << 2, // Applied by an ability (e.g. Feather Trap).
    }

    /// <summary>
    /// Compact, replicated control-state flags used purely to drive on-target VFX
    /// (the slow/root ground rings) on every peer. The gameplay effect itself
    /// already replicates via the networked transform (a slowed/rooted chicken
    /// moves differently, which every peer sees) — only this minimal trigger
    /// crosses the wire so the *particles/rings stay local* on each client.
    /// </summary>
    /// <remarks>
    /// <b><see cref="Slowed"/> and <see cref="Snared"/> are one state split in two, not two
    /// states.</b> <see cref="Slowed"/> means "slowed at all"; <see cref="Snared"/> adds "at
    /// least one contributing source has enemy agency" — i.e. <see cref="SlowSource.Ability"/>
    /// (Feather Trap, Feather Aura, Dust Kick, Smoke Roost). A slow with no
    /// <see cref="Snared"/> bit is <i>Drag</i>: <see cref="SlowSource.Pile"/> or
    /// <see cref="SlowSource.Collision"/>, ambient friction with nobody to blame and no
    /// deadline.
    /// <para>
    /// <b><see cref="Snared"/> is only ever set alongside <see cref="Slowed"/></b> — see the
    /// single publish site in <see cref="ChickenController.FixedUpdateNetwork"/>. Consumers
    /// may therefore test one bit without re-deriving the other, and "Drag" is exactly
    /// <c>Slowed &amp;&amp; !Snared</c>. <c>SlowSourceTests</c> pins both halves.
    /// </para>
    /// <para>
    /// A fourth bit in a byte that used three costs zero bandwidth, which is why the
    /// distinction crosses the wire at all rather than being re-derived per peer:
    /// <c>_activeSlowSources</c> is StateAuthority-side only, so no remote peer could work
    /// out on its own whether the rival it is looking at was trapped or is just standing on
    /// a food pile.
    /// </para>
    /// </remarks>
    [System.Flags]
    public enum ControlVfx : byte
    {
        None   = 0,
        Slowed = 1 << 0,
        Rooted = 1 << 1,
        Stunned = 1 << 2,

        /// <summary>Slowed by a source with enemy agency (<see cref="SlowSource.Ability"/>).
        /// Never set without <see cref="Slowed"/>.</summary>
        Snared = 1 << 3,
    }

    /// <summary>
    /// Where a displacement impulse came from. The impulse itself is applied identically
    /// either way — this decides nothing about physics, only which replicated one-shot the
    /// impact fires on, and therefore which story the feedback system tells about it.
    /// </summary>
    /// <remarks>
    /// <b>Named for the concept, not for Feint.</b> Feint is the only self-applied impulse in
    /// the game today, but the thing that needed separating is "I moved myself" from "somebody
    /// moved me", and the next dodge or recoil-shove belongs on the same signal rather than on
    /// a second bespoke one.
    ///
    /// <b>Why it exists.</b> Every peer reads <see cref="ChickenController.KnockbackEventId"/>
    /// as a landed hit: <c>HitFeedback.ObserveKnockback</c> plays the white body flash, the
    /// animator's recoil and the victim-tier camera shake FEEDBACK.md §3.1 reserves for being
    /// hit, and <c>ControlStateVFX.ObserveKnockbackEdge</c> draws the ground shockwave off the
    /// same byte. Nothing attributes a self-applied impulse, so no direction lines follow it —
    /// and flash plus recoil plus a big shake with no attacker is the exact signature of being
    /// hit from off-screen. Speedy's own dodge was speaking the game's loudest "I am under
    /// attack" cue, to its caster and to every bystander.
    /// </remarks>
    public enum ImpulseOrigin : byte
    {
        /// <summary>Somebody did this to you. Fires <see cref="ChickenController.KnockbackEventId"/>.</summary>
        Hit = 0,

        /// <summary>You did this to yourself. Fires <see cref="ChickenController.SelfImpulseEventId"/>.</summary>
        SelfApplied = 1,
    }

    /// <summary>
    /// Top-level networked chicken. Class-aware: a <c>[Networked]</c>
    /// <see cref="Class"/> selects the active <see cref="ChickenStatsSO"/> from
    /// the injected registry, with the prefab's serialized <c>_stats</c> kept only
    /// as a safety fallback.
    /// </summary>
    /// <remarks>
    /// State authority drives motion via the Fusion input buffer; pure-MonoBehaviour
    /// helpers (animator, visuals) stay local and react to <c>[Networked]</c> state.
    ///
    /// v0.3: added <see cref="SlowMultiplier"/>, <see cref="Rooted"/>,
    /// <see cref="ExternalDisplacement"/> for the Interaction &amp; Control System
    /// (GDD §6). Also added passive hooks: <see cref="ApplySlow"/>,
    /// <see cref="ApplyKnockback"/>, <see cref="ApplyOutgoingDamage"/>.
    /// </remarks>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class ChickenController : NetworkBehaviour, IAfterTick
    {
        private const string Source = "Chicken";

        // ---- Passive tuning constants (balance-pass values; Part B / test session) ---
        private const float CollisionSlowRadius      = ContactHysteresis.EnterMeters;  // metres — two chickens touching
        private const float CollisionSlowFactor      = 0.75f; // GDD TBD #7
        public const float PileSlowFactor            = 0.80f; // GDD TBD #6

        /// <summary>
        /// <see cref="SlowMultiplier"/> below which the replicated <see cref="ControlVfx.Slowed"/>
        /// bit is raised — i.e. the point at which a slow becomes visible to peers at all.
        /// Named rather than inlined so the single publish site and
        /// <c>SlowSourceTests</c> read the same number instead of restating a literal.
        /// </summary>
        /// <remarks>
        /// Every shipping slow source is authored well below this (0.80 pile, 0.75 collision,
        /// 0.45–0.55 abilities), so the band between here and 1.0 is currently unreachable.
        /// That is exactly why it needs a test: a source authored <i>inside</i> that band
        /// would be a real slow that no remote peer can see. See <see cref="ApplySlow"/>.
        /// </remarks>
        public const float SlowVfxFlagThreshold = 0.92f;

        /// <summary>The colour the class tint gives the body (white until the class model is applied). Local presentation
        /// value, never networked: VFX tint feathers with it.</summary>
        public Color ClassBodyTint { get; private set; } = Color.white;

        private static readonly System.Collections.Generic.List<ChickenController> s_activeControllers = new System.Collections.Generic.List<ChickenController>();

        /// <summary>
        /// Every live chicken on this peer, in registration order. Read-only: only ChickenController adds and removes itself
        /// (Spawned / Despawned), so nothing else can leave a stale or foreign entry. Iterate by index (a
        /// <c>foreach</c> over the interface boxes its enumerator).
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<ChickenController> ActiveControllers { get; } = s_activeControllers.AsReadOnly();

        private static void Register(ChickenController item) => s_activeControllers.Add(item);
        private static void Unregister(ChickenController item) => s_activeControllers.Remove(item);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => s_activeControllers.Clear();

        private ChickenLocalEvents _localEvents;

        /// <summary>
        /// This chicken's replicated one-shot moments (cast, knockback, jump, steal...) as plain local C# events, on
        /// every peer. The one observer of those counters: presentation subscribes here and keeps no cursor of its
        /// own (CONVENTIONS.md, "Replicated moments").
        /// </summary>
        public ChickenLocalEvents LocalEvents => _localEvents ??= new ChickenLocalEvents(this);

        // ---- The local chicken (A10) ----
        private static ChickenController s_local;
        private static bool s_localDirty = true;
        private static int s_localScanFrame = -1;
        private static readonly System.Collections.Generic.List<LocalChickenCandidate> s_localScratch =
            new System.Collections.Generic.List<LocalChickenCandidate>(8);

        /// <summary>
        /// The chicken this peer drives, or null before it spawns: live object, input authority, not a decoy
        /// (<see cref="LocalChickenRules"/>). The one accessor for it; do not scan the scene for
        /// <c>HasInputAuthority</c>, a Doppelganger decoy shares its caster's.
        /// </summary>
        /// <remarks>
        /// Cached. Re-resolved from <see cref="ActiveControllers"/> (never a scene scan, no allocation) when a chicken
        /// spawned or despawned, when the cached one stops qualifying, and at most once a frame while there is none
        /// (a decoy is flagged by its own component, which may run after this one's <see cref="Spawned"/>).
        /// </remarks>
        public static ChickenController Local
        {
            get
            {
                if (s_local != null && LocalChickenRules.IsEligible(Describe(s_local))) return s_local;

                int frame = Time.frameCount;
                if (!s_localDirty && frame == s_localScanFrame) return null;
                s_localDirty = false;
                s_localScanFrame = frame;

                s_localScratch.Clear();
                for (int i = 0; i < ActiveControllers.Count; i++) s_localScratch.Add(Describe(ActiveControllers[i]));
                int at = LocalChickenRules.Pick(s_localScratch);
                s_local = at >= 0 ? ActiveControllers[at] : null;
                return s_local;
            }
        }

        /// <summary><see cref="Local"/> when a human drives it (never a bot): the chicken local device input belongs to.</summary>
        public static ChickenController LocalDriven
        {
            get
            {
                var local = Local;
                return local != null && !local.IsBot ? local : null;
            }
        }

        private static LocalChickenCandidate Describe(ChickenController c)
        {
            bool valid = c != null && c.Object != null && c.Object.IsValid;
            return new LocalChickenCandidate(valid, valid && c.HasInputAuthority, valid && c.IsDecoy, valid && c.IsBot);
        }

        /// <summary>Enter Play Mode without a domain reload must not inherit the previous session's chickens.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLocalStatics()
        {
            s_local = null;
            s_localDirty = true;
            s_localScanFrame = -1;
            s_localScratch.Clear();
            s_presenterMissingReported = false;
        }

        [Tooltip("Fallback used only if the class registry is missing or has no entry for this chicken's class.")]
        [SerializeField] private ChickenStatsSO _fallbackStats;

        private CharacterController _characterController;
        private ChickenMovement _movement;
        private ChickenTraversal _traversal;
        private ChickenClassRegistrySO _registry;
        private ChickenStatsSO _activeStats;
        private ChickenCombat _combat;
        private ChickenCargo _cargo;
        private AbilityController _abilities;
        private AssassinExecute _assassin;
        private ThiefLoot _thiefLoot;
        private ChickenHitSteal _hitSteal;
        private EnforcerDebts _debts;
        private AbilityRegistrySO _abilityRegistry;
        private ILogService _log;

        // Receiver-side bounds for the three control RPCs (F4), derived once per spawn from the
        // shipped ability pool (ResolveControlCeilings). Unknown = no honest bound: the magnitude
        // and range checks are skipped (logged as an Error), attribution still applies.
        private ControlClaimRules.Ceiling _stunCeiling = ControlClaimRules.Ceiling.Unknown;
        private ControlClaimRules.Ceiling _rootCeiling = ControlClaimRules.Ceiling.Unknown;
        private ControlClaimRules.Ceiling _slowCeiling = ControlClaimRules.Ceiling.Unknown;
        private ControlClaimRules.Ceiling _knockbackCeiling = ControlClaimRules.Ceiling.Unknown;

        // Collision-slow contact with hysteresis (A11): authority-local, never networked.
        private bool _inContact;

        // True once the class's avatar AND all five clips are bound, i.e. the Animator is really
        // driving the skeleton. Drives ChickenAnimator's two-path split — see SetSkeletalActive.
        private bool _skeletalAnimationActive;

        // Edge latch for the missing-ChickenMovement report in FixedUpdateNetwork. Local, not
        // networked: the condition and the log are both StateAuthority-side. Reset when
        // _movement comes back, so a genuinely intermittent failure reports each occurrence
        // instead of only the first.
        private bool _movementMissingReported;

        public ChickenTraversal Traversal => _traversal;

        // Slow accumulation — reset to None/1 at top of each FixedUpdateNetwork.
        private SlowSource _activeSlowSources;

        // Timer-based ability slow (StateAuthority-side; set by RPC_ApplyAbilitySlow).
        private double _abilitySlowUntil  = double.MinValue;
        private float  _abilitySlowFactor = 1f;

        /// <summary>The chicken's archetype. Replicated; set by the spawner via <c>OnBeforeSpawned</c>.</summary>
        [Networked] public ChickenClass Class { get; set; } = ChickenClass.Warrior;

        public ChickenStatsSO Stats => _activeStats != null ? _activeStats : _fallbackStats;
        public ChickenCombat Combat => _combat;
        public ChickenCargo Cargo => _cargo;
        public AbilityController Abilities => _abilities;

        /// <summary>The slow sources of the last simulated tick. Re-derived on the state authority only (stale anywhere
        /// else); read by the dev-tools Sync heartbeat to say what slows the owner's own bird (CW-226).</summary>
        public SlowSource ActiveSlowSources => _activeSlowSources;

        // ---- Ability state (StateAuthority-side only) -------------------------
        // Abilities mutate these locally on the StateAuthority. Other peers don't
        // need to mirror these values — they observe the resulting [Networked]
        // position / HP changes instead.

        /// <summary>
        /// Phase 6 chunk 3: abilities run concurrently and same-kind effects never stack. Every ability adds a
        /// per-slot modifier here on activate and removes it on deactivate; the properties below are the
        /// RESOLVED values (strongest wins). State-authority side only. After a change, the networked mirrors
        /// (<see cref="VisualOpacity"/>, steal-back, aura) are refreshed by <see cref="SyncAbilityEffects"/>.
        /// </summary>
        public AbilityEffectStack Effects { get; } = new AbilityEffectStack();

        /// <summary>Resolved multiplier applied to <c>Stats.MoveSpeed</c> by active abilities (strongest boost
        /// times strongest self-slow). 1 = no buff.</summary>
        public float MoveSpeedMultiplier => Effects.MoveSpeedMultiplier;

        /// <summary>
        /// Multiplier on banking speed, driven by an ABILITY rather than a passive.
        /// 1 = normal.
        /// </summary>
        /// <remarks>
        /// Mirrors <see cref="MoveSpeedMultiplier"/>: resolved (strongest wins) from the per-slot modifiers
        /// abilities add in <c>OnActivate</c> and remove in <c>OnDeactivate</c>. It exists because banking speed previously had exactly
        /// one lever — <c>PassiveAbilitySO.ModifyDepositRate</c> — and a passive is free, whereas
        /// Drop and Go was measured at roughly <b>27% of Speedy's SCT</b>. Maestro's call on
        /// 2026-08-23 was to make that tempo cost a slot and a cooldown instead, which needs a
        /// route an ability can actually reach.
        ///
        /// Consumed alongside the passive hook in <c>ChickenCargo.ResolveDepositRate</c>, so the
        /// two stack multiplicatively and neither silently overrides the other.
        /// </remarks>
        public float DepositRateMultiplier => Effects.DepositRateMultiplier;

        /// <summary>While true (any running ability holds a lock), <c>ChickenMovement</c> ignores planar input
        /// but keeps gravity.</summary>
        public bool MovementLocked => Effects.MovementLocked;

        /// <summary>
        /// 0 = invisible, 1 = fully opaque. Networked so the fade is visible to every player.
        /// </summary>
        [Networked] public float VisualOpacity { get; private set; }

        /// <summary>True for the Doppelganger decoy: skips input processing.</summary>
        public bool IsDecoy { get; set; }

        /// <summary>
        /// True once <see cref="Spawned"/> has finished building this chicken's local presentation (class model attached, tinted and
        /// bound to the animator). Also true on the logged error paths (no stats / no registry entry / no model): the chicken will
        /// never get a better presentation, so the arena readiness gate (<see cref="IArenaReadiness"/>) must not wait for it.
        /// Local only, never networked.
        /// </summary>
        public bool PresentationReady { get; private set; }

        /// <summary>True for AI-controlled bots spawned in solo mode.</summary>
        [Networked] public bool IsBot { get; set; }

        /// <summary>Spine Coat steal-back active hook.</summary>
        [Networked] public bool StealBackActive { get; private set; }
        public float StealBackAmount => Effects.StealBackAmount;
        /// <summary>
        /// Spine Coat's shove-back impulse, world-units/sec. Scaled 8 -> 10.8 (x1.35) with
        /// the 2026-08-14 arena/move-speed rescale, for the same reason as the ability
        /// knockbacks — see <c>CluckShockAbilitySO.KnockbackForce</c>.
        /// </summary>
        public const float StealBackKnockback = 10.8f;
        private readonly System.Collections.Generic.Dictionary<NetworkBehaviourId, TickTimer> _stealBackCooldowns = new();

        /// <summary>
        /// Replicated slow/root state, set on the StateAuthority each tick. Read by
        /// <c>ControlStateVFX</c> on every peer to drive the local ground rings — the
        /// VFX themselves never cross the wire, only this flag does.
        /// </summary>
        [Networked] public ControlVfx ControlFlags { get; set; }

        /// <summary>
        /// Bumped on the StateAuthority each time a knockback impulse is applied. A
        /// one-shot networked "event" — peers watch for the change and fire the local
        /// knockback shockwave once. Wraps at 255 (only the change matters).
        /// </summary>
        [Networked] public byte KnockbackEventId { get; set; }

        /// <summary>
        /// Bumped on the StateAuthority each time this chicken applies a displacement impulse
        /// to <i>itself</i> (<see cref="ImpulseOrigin.SelfApplied"/> — Feint's sidestep). Same
        /// one-shot pattern as <see cref="KnockbackEventId"/>, and deliberately a separate
        /// counter rather than a flag beside it.
        /// </summary>
        /// <remarks>
        /// <b>A separate counter, not a companion flag.</b> A "was that one self-inflicted"
        /// bool sitting next to <see cref="KnockbackEventId"/> would be read at whatever tick
        /// the observing peer happens to render, which is not necessarily the tick that bumped
        /// the id — two impulses landing between two rendered frames would classify one of
        /// them by the other's flag. Two counters cannot desynchronise like that: an observer
        /// watching one byte simply never sees the other's edge, which is precisely the
        /// behaviour wanted here.
        ///
        /// <b>Nothing observes it yet, and that is the point.</b> Feint's presentation is its
        /// ability accent burst and the caster micro-shake, both fired off the cast event —
        /// what it needed was for the victim beat to stop firing, which it gets by this edge
        /// landing on a byte <c>HitFeedback</c> and <c>ControlStateVFX</c> do not read. A
        /// future dodge puff belongs here; a victim flash never does.
        /// </remarks>
        [Networked] public byte SelfImpulseEventId { get; set; }

        /// <summary>
        /// Bumped on the StateAuthority each time a length-based teleport jump actually
        /// moves this chicken (<c>AbilityController.ExecuteJumpIfAny</c>). A one-shot
        /// networked "event" on the <see cref="KnockbackEventId"/> pattern — peers watch
        /// for the change and play the local travel catch-up and landing shockwave once.
        /// Wraps at 255 (only the change matters).
        /// </summary>
        /// <remarks>
        /// <b>This exists to be a discriminator, not a notification.</b> The mesh catch-up
        /// it drives is measured from a position discontinuity, and a jump is not the only
        /// thing that produces one: <see cref="RPC_TeleportTo"/> fires on every chicken at
        /// every round reset (<c>GameManager.ResetWorldForNewRound</c>). A catch-up applied there
        /// would ease the model back across the whole arena toward the corner it was
        /// standing in a moment ago — a chicken skating home over 0.18 s, at a round
        /// boundary, which is exactly the instant nobody is looking closely enough to
        /// report it. Consumers therefore key on this id changing rather than on the
        /// discontinuity itself, and <see cref="RPC_TeleportTo"/> deliberately does not
        /// bump it.
        /// </remarks>
        [Networked] public byte JumpEventId { get; set; }

        /// <summary>
        /// Corner (0..3) this chicken spawned at — its match identity. Drives base
        /// ownership, deposit gating, leaderboard attribution, nameplate numbering,
        /// and restart teleports for humans and bots alike. Stamped by
        /// <c>MatchBootstrapper</c> in <c>onBeforeSpawned</c>; -1 = not yet assigned.
        /// </summary>
        [Networked] public int HomeCornerIndex { get; set; } = -1;

        /// <summary>
        /// The comeback effect (GameManager's mid-match event). Written only on this chicken's state authority:
        /// switched on by <see cref="RPC_GrantComeback"/> (match authority only), off by the round reset. The setters
        /// are private because the match authority does not own a remote human's chicken in Shared Mode, and a direct
        /// write from there is silently lost.
        /// </summary>
        [Networked] public NetworkBool UnderdogSurgeActive { get; private set; }

        // WP4 (PROTOCOL CHANGE, B4): the Feather Aura triplet (the bool + radius + factor emitter flags) was
        // removed from this behaviour's networked layout. Feather Aura is a Caster-anchored AbilityZone now, slowed through
        // CheckAbilityZoneSlow like every zone; all peers must run one SHA.

        // ---- v0.3 Control-state fields (GDD §6.4) ----------------------------

        /// <summary>
        /// Accumulated speed multiplier from all active slow sources this tick.
        /// 1 = no slow; reset to 1 at the top of each <c>FixedUpdateNetwork</c>
        /// and then re-populated by <see cref="ApplySlow"/> calls.
        /// Read by <see cref="ChickenMovement"/>.
        /// </summary>
        /// <remarks>
        /// v0.6 (FEEDBACK.md §5.2, case 18/19): unlike <see cref="StunRemaining"/> and
        /// <see cref="RootRemaining"/> below, Slow deliberately has NO countdown timer.
        /// It is re-derived from scratch every tick from whichever sources are currently
        /// touching this chicken (collision, pile, ability zone/aura — see
        /// <see cref="ApplySlow"/>) and has no fixed end time to count down to; two
        /// overlapping slow sources with different remaining durations would make any
        /// single "time left" number meaningless anyway. Stage 5's HUD shows the
        /// *magnitude* instead (a <c>×0.45</c>-style label read straight off this field).
        /// Don't "fix" this by inventing a slow-end timer — there isn't one to invent.
        /// </remarks>
        public float SlowMultiplier { get; set; } = 1f;

        /// <summary>
        /// Planar movement blocked (like <see cref="MovementLocked"/>) but abilities
        /// can still be cast while rooted. Gravity still runs.
        /// </summary>
        public bool Rooted { get; set; }

        /// <summary>
        /// True while general control stun is active. Blocks movement, casting, and collecting.
        /// </summary>
        [Networked] public bool IsStunned { get; private set; }
        [Networked] private TickTimer StunTimer { get; set; }

        /// <summary>Seconds of stun remaining, for the Aftermath countdown (FEEDBACK.md
        /// §5.1, case 18). 0 when not stunned/expired — every peer can read this, not
        /// just the StateAuthority, since <see cref="StunTimer"/> is <c>[Networked]</c>.</summary>
        public float StunRemaining => EffectWindow.Remaining(StunTimer, Runner);

        /// <summary>
        /// Timer-based root, set by <see cref="RPC_ApplyRoot"/>. Promoted from a plain
        /// StateAuthority-only <c>double</c> to a <c>[Networked] TickTimer</c> (v0.6,
        /// ~4 bytes) so <see cref="RootRemaining"/> below can read a countdown on every
        /// peer, the same way <see cref="StunTimer"/> already does — a remote peer
        /// couldn't show "how long is that rival rooted" otherwise.
        /// </summary>
        [Networked] private TickTimer RootTimer { get; set; }

        /// <summary>
        /// While running, this chicken ignores incoming stun, root, ability-slow, zone slow and
        /// knockback outright. Driven by an ability (the Shield, which absorbed Immovable), not a passive.
        /// </summary>
        /// <remarks>
        /// <b>Immunity, not resistance — and that distinction is the design.</b> Passives
        /// already shorten control (Bulwark, Relentless; Slippery its slows) by scaling duration through
        /// <see cref="ApplyPassiveControlDuration"/>. Scaling can never reach zero, so a
        /// resistance-shaped Immovable would just be a bigger Bulwark. Fatty's essence is the
        /// "unstoppable force", which only reads if there is a window where control simply
        /// does not land.
        ///
        /// <c>[Networked]</c> and a <c>TickTimer</c> for the same reason
        /// <see cref="StunTimer"/> is: every peer must agree on whether a hit landed, or the
        /// victim and the attacker disagree about what just happened.
        ///
        /// Deliberately does NOT clear control already applied — walking into a stomp and then
        /// pressing the button is too strong. It stops the NEXT one.
        /// </remarks>
        [Networked] private TickTimer ControlImmuneTimer { get; set; }

        /// <summary>True while a control-immunity window is open. Readable on every peer.</summary>
        public bool IsControlImmune => Runner != null && EffectWindow.IsOpen(ControlImmuneTimer, Runner);

        /// <summary>Closes the steal-proof, control-immunity and slow-immunity windows now (the Shield ended early). Caster's
        /// own StateAuthority only.</summary>
        public void EndShellWindows()
        {
            if (Runner == null || !HasStateAuthority) return;
            StealProofTimer = TickTimer.None;
            ControlImmuneTimer = TickTimer.None;
            SlowImmuneTimer = TickTimer.None;
        }

        /// <summary>
        /// Slow-only immunity (the Shield's 1 s walk, Maestro 2026-11-05): while open, timed ability slows
        /// (<see cref="RPC_ApplyAbilitySlow"/>) and zone / aura slows (<see cref="CheckAbilityZoneSlow"/>) do not land. Stun,
        /// root, shove, theft and execution still do. A control-immunity window implies it (<see cref="IsSlowImmune"/>).
        /// <c>[Networked]</c> like <see cref="ControlImmuneTimer"/>, so every peer agrees.
        /// </summary>
        [Networked] private TickTimer SlowImmuneTimer { get; set; }

        /// <summary>True while slows do not land: a slow-immunity window or a full control-immunity window. Readable on every peer.</summary>
        public bool IsSlowImmune => IsControlImmune || (Runner != null && EffectWindow.IsOpen(SlowImmuneTimer, Runner));

        /// <summary>Opens a slow-immunity window of <paramref name="seconds"/>. Never shortens one already open.</summary>
        public void GrantSlowImmunity(float seconds)
        {
            // Runner first: a [Networked] property cannot be read before Spawned.
            if (Runner != null && EffectWindow.TryGrant(SlowImmuneTimer, Runner, seconds, out var granted)) SlowImmuneTimer = granted;
        }

        /// <summary>Opens a control-immunity window of <paramref name="seconds"/>.</summary>
        /// <remarks>Never shortens a window already open: a re-grant keeps whichever expiry is LATER.</remarks>
        public void GrantControlImmunity(float seconds)
        {
            // Runner first: a [Networked] property cannot be read before Spawned.
            if (Runner != null && EffectWindow.TryGrant(ControlImmuneTimer, Runner, seconds, out var granted)) ControlImmuneTimer = granted;
        }

        /// <summary>
        /// Steal-proof window (Phase 7 chunk D): while open, nobody can take this chicken's cargo —
        /// not Snatch, Sneaky Steal, Scrap, Dive Bomb, Spine Coat or a Death Mark execute transfer.
        /// Its own effect kind, independent of <see cref="IsControlImmune"/>: Egg Shell grants both,
        /// Turtle Mode only this one (still stunnable, rootable and pushable).
        /// </summary>
        /// <remarks>
        /// <c>[Networked]</c> so every peer agrees: each thief reads <see cref="IsStealProof"/> locally
        /// BEFORE crediting itself (<see cref="StealRules.CanStealFrom"/>), and the victim's authority
        /// re-checks it in <c>ChickenCargo.RPC_DrainStolen</c> for the sub-round-trip race.
        /// </remarks>
        [Networked] private TickTimer StealProofTimer { get; set; }

        /// <summary>True while a steal-proof window is open. Readable on every peer.</summary>
        public bool IsStealProof => Runner != null && EffectWindow.IsOpen(StealProofTimer, Runner);

        /// <summary>Opens a steal-proof window of <paramref name="seconds"/>. Caster's own StateAuthority only.</summary>
        /// <remarks>Never shortens a window already open: a re-grant keeps whichever expiry is LATER.</remarks>
        public void GrantStealProof(float seconds)
        {
            // Runner first: a [Networked] property cannot be read before Spawned.
            if (Runner != null && EffectWindow.TryGrant(StealProofTimer, Runner, seconds, out var granted)) StealProofTimer = granted;
        }

        /// <summary>Seconds of root remaining, for the Aftermath countdown (FEEDBACK.md
        /// §5.1, case 18). 0 when not rooted/expired.</summary>
        public float RootRemaining => EffectWindow.Remaining(RootTimer, Runner);

        /// <summary>
        /// Resolved control state following the severity ladder (Stunned > Rooted > Slowed > Free).
        /// </summary>
        public ControlState CurrentControlState => IsStunned ? ControlState.Stunned : (Rooted ? ControlState.Rooted : (SlowMultiplier < 0.99f ? ControlState.Slowed : ControlState.Free));

        /// <summary>
        /// External velocity impulse (units per second) applied by knockback effects.
        /// Decayed to zero by <see cref="ChickenMovement"/> each tick.
        /// Set via <see cref="ApplyKnockback"/> to respect the Immovable passive.
        /// </summary>
        public Vector3 ExternalDisplacement { get; set; }

        /// <summary>
        /// Vertical velocity in world-units per second: gravity accumulation, and the -2 peg
        /// that holds a grounded chicken against the floor. Integrated by
        /// <see cref="ChickenMovement"/> on the state authority every tick.
        /// </summary>
        /// <remarks>
        /// <b><c>[Networked]</c> for rollback safety — do not demote this to a plain field.</b>
        /// It lives on the controller rather than inside <see cref="ChickenMovement"/> (a pure
        /// C# class, which cannot carry <c>[Networked]</c>) precisely so Fusion snapshots it.
        /// As a plain field it sat outside predicted state: every resimulated tick re-integrated
        /// gravity on top of a value the rollback never restored, so the accumulating branch
        /// drifted further down with each resim — the same runaway-descent failure mode
        /// <c>ChickenMovement.ClampInsideArena</c> documents for the <c>isGrounded</c> path,
        /// arrived at from the other direction. Written back through <c>_owner</c> the same way
        /// <see cref="ExternalDisplacement"/> is. Listed as item 4 of
        /// <c>docs/adr/0002-server-mode-migration-plan.md</c>.
        /// </remarks>
        [Networked] public float VerticalVelocity { get; set; }

        // The public nameplate's two fields (PA-20a). They stay declared HERE, after the last other [Networked] field,
        // not in ChickenController.Plate.cs: Fusion lays networked state out in declaration order, and a partial file's
        // position in that order is the compiler's business, so the declarations are pinned to this file. The logic that
        // writes and reads them is in ChickenController.Plate.cs.

        /// <summary>The owner's generated display name, or empty (no plate). Written once, before spawn.</summary>
        [Networked] public NetworkString<_32> PlateName { get; private set; }

        /// <summary>The key of the record whose title the owner wears, or empty. A key, never display text.</summary>
        [Networked] public NetworkString<_32> PlateTitleKey { get; private set; }

        [Inject]
        public void Construct(ChickenClassRegistrySO registry, AbilityRegistrySO abilityRegistry, ILogService log,
            [InjectOptional] IChickenModelPresenter presenter = null)
        {
            _registry = registry;
            _abilityRegistry = abilityRegistry;
            _log = log;
            _presenter = presenter;   // optional: a game with no presenter still plays (BindPresentation reports it)
        }

        public override void Spawned()
        {
            Register(this);
            s_localDirty = true;
            LocalEvents.Reset();           // pooled or respawned: every one-shot baseline is taken again
            LocalJoinClock.Note(Runner);   // a joiner's first snapshot carries every chicken (root evidence, qa W1)
            _recentPositions.Clear();      // pooled: a previous life's positions never vouch
            SelfInject.Ensure(this, _log != null);
            LocalEvents.Log = _log;        // a listener that throws is reported through this chicken's logger
            LocalEvents.Registry = _abilityRegistry;   // cast events carry registry codes, not assets

            _log?.Debug(Source, $"Spawned. Class={Class}, HasStateAuthority={HasStateAuthority}, registryBound={_registry != null}.");

            _characterController = GetComponent<CharacterController>();
            _combat = GetComponent<ChickenCombat>();
            _cargo = GetComponent<ChickenCargo>();
            _abilities = GetComponent<AbilityController>();
            _assassin = GetComponent<AssassinExecute>();
            _thiefLoot = GetComponent<ThiefLoot>();
            _hitSteal = GetComponent<ChickenHitSteal>();
            _debts = GetComponent<EnforcerDebts>();
            BindPresentation();   // presentation caches its indicator / nameplate / badge stack here
            _activeStats = ResolveStatsForClass(Class);
            Effects.Log = _log;
            _inContact = false;   // pooled: no contact carried over from a previous life
            ResolveControlCeilings();

            if (_activeStats == null)
            {
                _log?.Error(Source, $"{name}: could not resolve stats for class '{Class}'. Assign _fallbackStats on the prefab or populate ChickenClassRegistry.");
                PresentationReady = true;   // nothing better will ever come (error logged): do not hold the arena gate on it
                return;
            }

            _log?.Info(Source, $"Stats resolved: '{_activeStats.DisplayName}', moveSpeed={_activeStats.MoveSpeed}, " +
                $"specialization={(Passive != null ? Passive.DisplayName : "(none)")}.");
            _movement = new ChickenMovement(_characterController, this);
            _traversal = new ChickenTraversal(_characterController, _log);

            if (HasStateAuthority && VisualOpacity <= 0f) VisualOpacity = 1f;

            transform.localScale = Vector3.one * _activeStats.Scale;
            _presenter?.OnScaleApplied(this); // ground overlays hang off an anchor that depends on the scale
            SeatOnGroundAtSpawn();       // scale is known now: stand on the grass before the countdown (CW-021)
            _log?.Debug(Source, $"Applied scale {_activeStats.Scale} for class {Class}.");

            if (_registry != null && _registry.TryGet(Class, out var entry))
            {
                var modelRoot = AttachClassModel(entry);
                ApplyClassLook(modelRoot, entry.TintColor, entry.TintStrength);
            }
            else
            {
                _log?.Error(Source, $"{name}: no ChickenClassRegistry entry for class '{Class}' " +
                                    $"(registryBound={_registry != null}). This chicken spawns with no " +
                                    "model and no class tint — populate ChickenClassRegistry.asset.");
            }
            PresentationReady = true;
        }

        /// <summary>
        /// Caches this chicken's presentation siblings through the presenter (see <see cref="Presentation"/>). With no
        /// presenter bound the chicken still plays: it has no tint, no animation model root, no head-overlay lift, and
        /// presentation readers get null. That is a wiring fault (<c>ProjectInstaller</c> binds the presenter), so it
        /// is an Error, once for all chickens rather than once per spawn.
        /// </summary>
        private void BindPresentation()
        {
            if (_presenter != null)
            {
                Presentation = _presenter.Bind(this);
                return;
            }

            Presentation = null;
            if (s_presenterMissingReported || _log == null) return;
            s_presenterMissingReported = true;
            _log.Error(Source, $"{name}: no {nameof(IChickenModelPresenter)} is bound (ProjectInstaller binds ChickenModelPresenter). " +
                               "Chickens spawn with no class tint, no animated model root, no head-overlay lift and unfitted ground rings, " +
                               "and their nameplate / rival indicator / badge stack are not cached (markers and pops fall back). " +
                               "Gameplay carries on. Reported once.");
        }

        /// <summary>
        /// Hands the freshly attached model to presentation: the tint target then the tint, then the animation
        /// helper's model root and whether the skeletal path came up (the order is the presenter's contract). The body
        /// colour is recorded only when the chicken really has a tint component, as before.
        /// </summary>
        private void ApplyClassLook(Transform modelRoot, Color tint, float strength)
        {
            if (_presenter == null || !_presenter.ApplyClassLook(this, modelRoot, tint, strength, _skeletalAnimationActive)) return;
            ClassBodyTint = Color.Lerp(Color.white, tint, strength);   // presentation only: the colour the body wears (death feathers read it)
            _log?.Debug(Source, $"Applied tint {tint} at strength {strength:0.##} for class {Class}.");
        }

        /// <summary>
        /// Instantiates the class's model under this chicken and binds it to the root
        /// <see cref="Animator"/>. Local presentation only — nothing here is networked, so
        /// every peer builds its own copy from the replicated <see cref="Class"/>.
        /// </summary>
        /// <returns>The attached model's root, or null if the class has no model to attach.</returns>
        private Transform AttachClassModel(in ChickenClassRegistrySO.Entry entry)
        {
            if (entry.ModelPrefab == null)
            {
                _log?.Error(Source, $"{name}: class '{Class}' has no ModelPrefab in ChickenClassRegistry. " +
                                    "The chicken will be invisible — assign it on the registry asset.");
                return null;
            }

            var model = Instantiate(entry.ModelPrefab, transform);
            // Strip the "(Clone)" suffix: the Avatar resolves its skeleton by transform name
            // from the Animator down, and the model root is the first name it looks for.
            model.name = entry.ModelPrefab.name;

            // The imported .fbx carries its own Animator. Two Animators in one hierarchy fight
            // over the same skeleton, and the nested one wins for the subtree it sits on — so
            // disable it in the same frame rather than waiting for Destroy to be reaped.
            var nestedAnimator = model.GetComponent<Animator>();
            if (nestedAnimator != null)
            {
                nestedAnimator.enabled = false;
                Destroy(nestedAnimator);
            }

            // The models are authored with their origin at the feet, so dropping the model root
            // to the bottom of the capsule puts the feet on the ground. The pivot sits at the
            // capsule's mid-height (center is zero), i.e. half the height above ground contact —
            // parenting at localPosition zero would leave every chicken hovering by that much.
            float groundLocalY = ChickenCapsule.LocalFeetY(_characterController);
            model.transform.localPosition = new Vector3(0f, groundLocalY, 0f);
            model.transform.localRotation = Quaternion.identity;

            // Visual-only class scale (Phase 8 D6). The model origin is at the feet, so scaling the model root
            // keeps the feet planted; the root, CharacterController and stats are not touched. The animation helper
            // captures _restScale from this transform in SetModelRoot (called after we return), so it keeps it.
            var modelScale = entry.ResolvedModelScale;
            model.transform.localScale = modelScale;
            ApplyOverlayHeadLift(_characterController.height * (modelScale.y - 1f), modelScale.y);
            _presenter?.FitFootprint(this, model.transform);   // foot rings clear the body (Phase 8 chunk C R3)

            // Presentation that cached a renderer set (HitFeedback) refreshes it now: its Spawned may already
            // have run, and could not have included the model in any case, since the model only exists now.
            if (!LocalEvents.RaiseClassModelAttached())
                LocalRaise.WarnNobodyListens(_log, nameof(ChickenLocalEvents.ClassModelAttached), this, IsDecoy,
                    "the hit flash and the fades do not reach the class model's renderers");

            _skeletalAnimationActive = BindSkeletalAnimation(entry);

            _log?.Debug(Source, $"Attached model '{model.name}' at localY={groundLocalY:0.###}, " +
                                $"skeletal={_skeletalAnimationActive}.");
            return model.transform;
        }

        /// <summary>
        /// Lifts the world-space overlays that hang above the head (nameplate, cargo bars, status badges,
        /// stun stars) by <paramref name="lift"/> root-local metres, so a class model drawn taller than the
        /// collider does not swallow them. Ground overlays are untouched: they describe the hitbox.
        /// </summary>
        private void ApplyOverlayHeadLift(float lift, float classScale)
        {
            if (Mathf.Approximately(lift, 0f)) return;
            _presenter?.ApplyHeadLift(this, lift, classScale);
        }

        /// <summary>
        /// Binds the class's skeleton and its five clips to the root <see cref="Animator"/>, so the
        /// shared <c>Chicken.controller</c> drives the model that was just parented under us.
        /// </summary>
        /// <returns>
        /// True only when the skeletal path is fully live — avatar bound AND all five clips
        /// applied. False means the caller must fall back to procedural motion; the reason has
        /// already been logged as an Error/Warning here.
        /// </returns>
        /// <remarks>
        /// Order matters: avatar first (it defines the skeleton the clips resolve against), then
        /// the controller, then a single <c>Rebind()</c>. Rebinding before the controller is set
        /// would resolve the rig against the placeholder motions and have to be redone.
        /// </remarks>
        private bool BindSkeletalAnimation(in ChickenClassRegistrySO.Entry entry)
        {
            var animator = GetComponent<Animator>();
            if (!BindAvatar(entry, animator)) return false;

            if (!entry.Clips.IsComplete)
            {
                _log?.Error(Source, $"{name}: class '{Class}' is missing the " +
                                    $"'{entry.Clips.FirstMissing}' AnimationClip (and possibly others) " +
                                    "in ChickenClassRegistry. Skeletal animation is OFF for this class — " +
                                    "it falls back to procedural motion. Assign all five clips from " +
                                    $"the same .fbx as its ModelPrefab.");
                return false;
            }

            var baseController = animator.runtimeAnimatorController;
            if (baseController == null)
            {
                _log?.Error(Source, $"{name}: the root Animator has no RuntimeAnimatorController, so " +
                                    "the class clips have no states to override. Re-assign " +
                                    "Chicken.controller on Chicken.prefab. Falling back to procedural motion.");
                return false;
            }

            animator.runtimeAnimatorController = GetOrBuildOverride(Class, baseController, entry);
            animator.Rebind();
            return true;
        }

        /// <summary>
        /// Per-class <see cref="AnimatorOverrideController"/> cache. One instance is shared by every
        /// chicken of a class (four total), rather than one per spawn — a fresh override controller
        /// per chicken would allocate and duplicate the whole state machine on every respawn.
        /// </summary>
        /// <remarks>
        /// Rebuilt on miss, so a domain reload (which clears statics) or a destroyed asset simply
        /// regenerates it rather than handing out a stale reference. The base-controller identity is
        /// re-checked too: if the prefab is ever re-pointed at a different controller, a cached
        /// override built on the old one must not be reused.
        /// </remarks>
        private static readonly System.Collections.Generic.Dictionary<ChickenClass, AnimatorOverrideController>
            _overrideControllers = new();

        // Override keys — the names of the placeholder clips sitting in Chicken.controller's five
        // Motion slots. AnimatorOverrideController keys by the ORIGINAL clip, so these must match
        // the placeholder asset names exactly. DataIntegrityTests pins both ends of that contract.
        private const string ClipKeyIdle    = "Idle";
        private const string ClipKeyWalk    = "Walk";
        private const string ClipKeyCast    = "Cast";
        private const string ClipKeyHit     = "Hit";
        private const string ClipKeyStunned = "Stunned";

        /// <summary>The Peck state's placeholder clip name. Public: <c>ChickenAnimator</c> reads the bound clip's length by it (BL-206).</summary>
        public const string ClipKeyPeck     = "Peck";

        private static AnimatorOverrideController GetOrBuildOverride(
            ChickenClass cls,
            RuntimeAnimatorController baseController,
            in ChickenClassRegistrySO.Entry entry)
        {
            if (_overrideControllers.TryGetValue(cls, out var cached) &&
                cached != null && cached.runtimeAnimatorController == baseController)
            {
                return cached;
            }

            var overrideController = new AnimatorOverrideController(baseController)
            {
                name = $"{baseController.name}_{cls}",
                [ClipKeyIdle]    = entry.Clips.Idle,
                [ClipKeyWalk]    = entry.Clips.Walk,
                [ClipKeyCast]    = entry.Clips.Cast,
                [ClipKeyHit]     = entry.Clips.Hit,
                [ClipKeyStunned] = entry.Clips.Stunned,
                [ClipKeyPeck]    = entry.Clips.Peck,
            };

            // The eight cast archetypes. Keyed by the placeholder clip name sitting in each
            // Cast_* state's Motion slot, exactly as the five above are.
            //
            // These have to be per-state rather than one Cast state whose clip is swapped at cast
            // time: this override controller is cached PER CLASS and shared by every chicken of
            // that class, so writing a clip into it mid-match would retarget every same-class
            // chicken's cast at once -- including ones already mid-animation.
            for (int i = 0; i < ChickenClassRegistrySO.ClassClips.CastArchetypeCount; i++)
            {
                var clip = entry.Clips.CastFor((Abilities.CastArchetype)i);
                if (clip != null)
                    overrideController["Cast_" + (Abilities.CastArchetype)i] = clip;
            }

            _overrideControllers[cls] = overrideController;
            return overrideController;
        }

        /// <summary>
        /// Hands the class's <see cref="Avatar"/> to the root <see cref="Animator"/>.
        /// </summary>
        /// <returns>True when the avatar was accepted and assigned.</returns>
        private bool BindAvatar(in ChickenClassRegistrySO.Entry entry, Animator animator)
        {
            if (animator == null)
            {
                _log?.Warn(Source, $"{name}: no Animator on the chicken root, so the class model " +
                                   "can never be animated. Re-add it to Chicken.prefab.");
                return false;
            }

            if (entry.ModelAvatar == null)
            {
                _log?.Warn(Source, $"{name}: class '{Class}' has a ModelPrefab but no ModelAvatar. " +
                                   "The model renders but the Animator cannot drive its skeleton.");
                return false;
            }

            // The avatar must be Generic. A Humanoid avatar maps cleanly (all 22 Mixamo-named bones
            // resolve, isValid && isHuman) but then rebuilds the pose in human muscle space every
            // frame: measured live, that stretched the model from 1.60m to 1.75m, splayed the limbs
            // and dropped the feet 1.04m below the capsule. Refusing it keeps the chicken looking
            // right — the Error and the failing EditMode test are what get the import fixed.
            if (entry.ModelAvatar.isHuman)
            {
                _log?.Error(Source, $"{name}: class '{Class}' has a Humanoid ModelAvatar " +
                                    $"('{entry.ModelAvatar.name}'), which deforms the chicken rig and " +
                                    "sinks it through the floor. Leaving the Animator unbound — " +
                                    "re-import the .fbx with Rig ▸ Animation Type = Generic.");
                return false;
            }

            // The caller Rebind()s once, after the override controller is in place.
            animator.avatar = entry.ModelAvatar;
            return true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _traversal?.Abort();
            Unregister(this);
            if (s_local == this) s_local = null;
            s_localDirty = true;
            _localEvents?.Reset();
        }

        /// <summary>Every peer, once a frame: turns this chicken's replicated one-shot counters into local events.</summary>
        public override void Render() => LocalEvents.Observe();

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // A round-reset teleport queued by RPC_TeleportTo: first thing, before anything moves or reads the position.
            ApplyPendingTeleport();
            _recentPositions.Record(Time.realtimeSinceStartup, transform.position);   // root-claim window (local)

            // The networked mirrors of the ability effect stack are re-derived every authority tick (each write
            // is change-gated), so their correctness never depends on every mutation site remembering to call
            // SyncAbilityEffects. Before the early returns below: a decoy or a unit without stats still mirrors.
            SyncAbilityEffects();

            // The gate opens the method (CONVENTIONS.md), and the diagnostic below is not
            // weakened by sitting under it. _movement is built in Spawned from _activeStats,
            // and the ChickenStatsSO resolution footgun this log exists to surface is a
            // StateAuthority-side condition: the authority owns the simulation and is the peer
            // where unresolved stats actually stop the chicken moving. Proxies were never the
            // audience — on them this reported a problem they could not have and could not fix,
            // 32 times a second, at the Verbose level that is on by default in dev.
            if (_movement == null)
            {
                // Once per transition into the broken state, not once per tick. A stuck
                // condition that reprints every tick is how a log stops being read at all.
                if (!_movementMissingReported)
                {
                    _movementMissingReported = true;
                    _log?.Warn(Source, $"{name}: FixedUpdateNetwork has no ChickenMovement — " +
                        "stats never resolved in Spawned, so this chicken cannot move. Check " +
                        "that ChickenClassRegistrySO has an entry for its Class.");
                }
                return;
            }
            _movementMissingReported = false;

            if (_traversal != null)
            {
                _traversal.Tick(Runner.DeltaTime);

                // Let a slotted passive react while the window is genuinely open (Juggernaut's
                // barge-shove). Skipped during unstick — the caster is being extracted from
                // geometry there, not actively ploughing through it.
                if (_traversal.Tier != TerrainTraversal.None && !_traversal.IsUnsticking)
                {
                    var passive = _abilities != null ? _abilities.Passive : null;
                    passive?.OnTraversalTick(this, _traversal.Tier);
                }
            }

            // Decoys (Doppelganger) share input authority with the caster — skip all
            // logic so the decoy doesn't walk in lockstep with the real chicken.
            if (IsDecoy) return;

            // ---- Reset and re-compute slow sources each tick -----------------
            // This runs for both player chickens AND bots so BotController.BotTick
            // benefits from the final SlowMultiplier that's set here.
            SlowMultiplier     = 1f;
            _activeSlowSources = SlowSource.None;
            Rooted             = false; // re-evaluated by timer check below

            CheckCollisionSlow();

            // Pile slow: ChickenCargo sets IsPileSlow on the previous tick (1-tick
            // lag is imperceptible; piles don't move).
            // Featherfoot ignores this entirely. The slow matters far more since foraging
            // became Peck: a chicken now STANDS on a pile for seconds pressing the button,
            // where before it only brushed past.
            var pileSlowPassive = Passive;
            bool ignoresPileSlow = pileSlowPassive != null && pileSlowPassive.IgnoresPileSlow(this);
            if (_cargo != null && _cargo.IsPileSlow && !ignoresPileSlow)
                ApplySlow(SlowSource.Pile, PileSlowFactor);

            // Timed ability slow (RPC_ApplyAbilitySlow; Dust Kick is its only sender - zones and auras slow in
            // CheckAbilityZoneSlow below, without an RPC).
            if (Runner.SimulationTime < _abilitySlowUntil)
                ApplyAbilitySlow(_abilitySlowFactor);

            // Zone slow, the WhileInside channel: placed zones (Feather Trap, Smoke Roost) and auras (Feather Aura).
            CheckAbilityZoneSlow();

            // General stun timer expiry
            if (IsStunned && StunTimer.Expired(Runner))
            {
                IsStunned = false;
            }

            // Root timer: RPC_ApplyRoot sets RootTimer; Rooted persists until it elapses.
            if (!RootTimer.ExpiredOrNotRunning(Runner)) Rooted = true;

            // Publish the compact control-state for remote VFX. Particles stay local
            // on each peer; this replicated flag is the only thing that crosses.
            //
            // The Snared bit is set ONLY inside the Slowed branch — that nesting is the whole
            // enforcement of the "Snared implies Slowed" invariant ControlVfx documents, and
            // this is the only place either bit is written. _activeSlowSources is
            // StateAuthority-side and reset at the top of this method, so it describes exactly
            // the sources that produced the SlowMultiplier being tested here.
            var vfx = ControlVfx.None;
            if (SlowMultiplier < SlowVfxFlagThreshold)
            {
                vfx |= ControlVfx.Slowed;
                if ((_activeSlowSources & SlowSource.Ability) != 0) vfx |= ControlVfx.Snared;
            }
            if (Rooted)                 vfx |= ControlVfx.Rooted;
            if (IsStunned)              vfx |= ControlVfx.Stunned;
            if (ControlFlags != vfx)    ControlFlags = vfx;

            // Bots exit here — BotController.BotTick handles their movement with
            // the SlowMultiplier already computed above.
            if (IsBot) return;

            var gm = GameManager.Instance;
            if (gm == null || !gm.IsMatchRunning) return;

            if (_combat != null && _combat.IsRemoved) return;
            if (!ControlRules.CanMove(CurrentControlState)) return;

            if (GetInput<PlayerNetworkInput>(out var input))
            {
                // A held ability previews, it never stops the bird: the stick always walks and steers the facing.
                _movement.Tick(input.Movement, Runner.DeltaTime, lockFacing: _facingLockTick == Runner.Tick.Raw);
            }
        }

        // ---- The base wall ------------------------------------------------------------------------------------------

        /// <summary>
        /// Fusion's after-tick hook: runs after every FixedUpdateNetwork of this tick (ours with all its early returns, the
        /// bot's BotTick, abilities' blinks and jumps, knockback) and before NetworkTransform copies the transform into state
        /// (it does that in BeforeCopyPreviousState / AfterAllTicks), so a position inside a rival base is never replicated.
        /// </summary>
        void IAfterTick.AfterTick()
        {
            if (HasStateAuthority) KeepOutOfRivalBases();
        }

        private static readonly KeepOutCircle[] _keepOutScratch = new KeepOutCircle[8];
        // A correction that lands short is logged once per incident: pinned against geometry this should never be.
        private const int KeepOutBlockedWarnTicks = 60;
        private int _keepOutBlockedTicks;

        /// <summary>
        /// Each chicken's own authority clamps itself, so the rule costs no RPC. Jumps are teleports (GDD 3.5): the arc is drawn
        /// by the animator and the transform is already at the landing, so "airborne" needs no case and a landing inside a
        /// base resolves on the landing tick. Skipped while unsticking: that is the traversal pushing a bird out of geometry,
        /// and two pushes could pin it; the wall resolves on the first tick after. Decoys never move (FixedUpdateNetwork
        /// returns before any movement) and stand where their caster stood, so they need no clamp. HomeCornerIndex -1 has no
        /// exemption, but before the round runs nothing clamps at all.
        /// </summary>
        private void KeepOutOfRivalBases()
        {
            if (IsDecoy || _characterController == null || !_characterController.enabled) return;
            if (_traversal != null && _traversal.IsUnsticking) return;
            if (_combat != null && _combat.IsRemoved) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsMatchRunning || gm.Config == null) return;

            int count = PlayerBase.GatherKeepOut(_keepOutScratch, gm.Config.BaseKeepOutRadius);
            var at = transform.position;
            if (!BaseKeepOutRules.TryCorrect(at, _keepOutScratch, count, HomeCornerIndex, out var corrected))
            {
                _keepOutBlockedTicks = 0;
                return;
            }

            // Move, never a transform write: the sweep cannot shove the bird through a fence or wall, however large the step.
            // The small drop keeps the controller's ground contact, which gravity's isGrounded gate reads next tick.
            _characterController.Move(new Vector3(corrected.x - at.x, -KeepOutGroundProbe, corrected.z - at.z));

            if (BaseKeepOutRules.TryCorrect(transform.position, _keepOutScratch, count, HomeCornerIndex, out _))
            {
                if (++_keepOutBlockedTicks == KeepOutBlockedWarnTicks)
                    _log?.Warn(Source, $"{name}: the base wall could not move this chicken out of a rival base for " +
                        $"{KeepOutBlockedWarnTicks} ticks (at {transform.position}); something solid is inside the keep-out ring.");
            }
            else _keepOutBlockedTicks = 0;
        }

        private const float KeepOutGroundProbe = 0.01f;

        // Phase 6 chunk 5 (A7), state-authority local: the tick an ability last turned the bird to its aim, and the
        // aim a single-target pick should use while that cast resolves.
        private int _facingLockTick = -1;

        /// <summary>
        /// The aim direction (world XZ, y = 0) the cast in progress was fired with, or zero. Set by
        /// <see cref="AbilityController"/> around a fire so a <see cref="Abilities.AbilityBaseSO.GatherTargets(ChickenController, System.Collections.Generic.List{ChickenController})"/>
        /// inside <c>OnActivate</c> can choose by angle. Authority-only scratch, never networked.
        /// </summary>
        public Vector3 CastAim { get; set; }

        /// <summary>
        /// Turns the bird to face <paramref name="worldDirection"/> right now and keeps this tick's movement from turning
        /// it again. Used on the fire tick so the rotation replicates through the chicken's NetworkTransform and every
        /// peer's shape test sees the same heading. State authority only.
        /// </summary>
        public void FaceNow(Vector3 worldDirection)
        {
            if (!HasStateAuthority) return;
            worldDirection = Planar.Flat(worldDirection);
            if (worldDirection.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
            _facingLockTick = Runner.Tick.Raw;
        }

        /// <summary>Undoes a <see cref="FaceNow"/> whose cast was refused: the bird keeps the heading it had before the
        /// aim turned it (a fizzle must not spin the bird). State authority only.</summary>
        public void RestoreFacing(Quaternion rotation)
        {
            if (!HasStateAuthority) return;
            transform.rotation = rotation;
            _facingLockTick = -1;
        }

        // ---- Passive hooks ---------------------------------------------------

        /// <summary>
        /// This chicken's equipped class specialization, or null. Every passive effect goes
        /// through a typed hook on it — see <see cref="Abilities.PassiveAbilitySO"/>.
        /// </summary>
        /// <remarks>
        /// This replaced <c>IsPassiveActive(ChickenPassive)</c>, a parallel enum path that
        /// mapped an enum member to a <c>p is XPassiveSO</c> check. Two systems described the
        /// same thing, and by the time it was removed only two of its four members still did
        /// anything — Tough scaled damage in a game with no damage, and Combo granted a third
        /// ability slot that every class now has.
        /// </remarks>
        public Abilities.PassiveAbilitySO Passive =>
            _abilities != null ? _abilities.Passive : null;

        // Sneaky Steal's per-victim cooldown. Authority-local, like the press it gates; a proxy preview fails open.
        private readonly TargetCooldowns<NetworkBehaviourId> _stealLocks = new TargetCooldowns<NetworkBehaviourId>();

        /// <summary>Longer than the render gap to the cast's hit confirmation, well under any steal cooldown, so no cast can miss the lock.</summary>
        public const float StealLockFeedbackGrace = 0.5f;

        /// <summary>Has this chicken's Sneaky Steal hit <paramref name="victim"/> too recently? False on a proxy.</summary>
        public bool IsStealLockedOn(ChickenController victim)
        {
            if (victim == null || Object == null || !Object.IsValid || !HasStateAuthority) return false;
            return _stealLocks.Blocks(victim.Id, Runner.SimulationTime);
        }

        /// <summary>A Sneaky Steal just landed on <paramref name="victim"/>. State authority only (it runs inside the cast).</summary>
        public void LockStealOn(ChickenController victim, float seconds)
        {
            if (victim == null || !HasStateAuthority) return;
            double now = Runner.SimulationTime;
            _stealLocks.Lock(victim.Id, now + StealLockFeedbackGrace, now + seconds);
        }

        /// <summary>This chicken's execute state machine (cached), or null before <c>Spawned</c>.</summary>
        public AssassinExecute Execute => _assassin;

        /// <summary>This chicken's loot-mark state machine (cached; the component is on every chicken but only a Thief's runs it, the others stay <c>Off</c>), or null before <c>Spawned</c>.</summary>
        public ThiefLoot Loot => _thiefLoot;

        /// <summary>This chicken's hit-steal (the Bully's take per Stun or Shove; the component is on every chicken, only a passive with hit-steal facts uses it), or null before <c>Spawned</c>.</summary>
        public ChickenHitSteal Hits => _hitSteal;

        /// <summary>This chicken's per-rival debts (the Enforcer's; the component is on every chicken, only a passive with debt facts uses it), or null before <c>Spawned</c>.</summary>
        public EnforcerDebts Debts => _debts;

        /// <summary>
        /// One of this chicken's hitters (Stun, Shove, an instant Slow, a Steal) just went at <paramref name="victim"/>, with the caster's prediction
        /// <paramref name="affected"/> that it affected him (<see cref="PredictStunLands"/>, <see cref="PredictShoveMoves"/>, <see cref="PredictSlowLands"/>).
        /// Tells the sibling behaviours that price a hit; each is a no-op unless this chicken's passive carries its facts. Nothing is told for a decoy
        /// victim (a Doppelganger decoy is no take and no debt) or from a proxy.
        /// </summary>
        public void ReportHit(ChickenController victim, AbilityJob job, bool affected)
        {
            if (victim == null || victim.IsDecoy || !HasStateAuthority) return;
            _hitSteal?.OnHit(victim, job, affected);
            _debts?.OnHit(victim, job, affected);
        }

        /// <summary>
        /// Will a Stun <paramref name="emission"/> sent now affect <paramref name="victim"/>? <see cref="HitAffectRules.StunAffects"/> over what this peer
        /// sees of him (his stun left, his control immunity, his passive's shortening of the incoming seconds, a base wall between), the same primitives
        /// his own <see cref="RPC_ApplyStun"/> runs. A prediction over replicated state: a wrong one can still let a priced hit ask for food (the victim's drain does not check that the stun landed), at most one hit amount per lock, inside the ARCH-NET-05 bound; accepted as a sub-round-trip race.
        /// </summary>
        public bool PredictStunLands(ChickenController victim, in ControlEmission emission)
        {
            if (victim == null || emission.Kind != ControlKind.Stun || PlayerBase.WallBetween(transform.position, victim.transform.position)) return false;
            float seconds = ControlClaimRules.OutgoingSeconds(emission, Passive);
            var victimPassive = victim.Passive;
            bool immune = victim.IsControlImmune;
            float incoming = immune || victimPassive == null ? seconds : victimPassive.ModifyControlDuration(seconds, ControlKind.Stun, victim);
            return HitAffectRules.StunAffects(immune, victim.StunRemaining, incoming);
        }

        /// <summary>Will a shove of <paramref name="strength"/> move <paramref name="victim"/>? <see cref="HitAffectRules.ShoveMoves"/> over his control immunity and his passive's knockback factor, as <see cref="ApplyKnockback"/> reads them.</summary>
        public bool PredictShoveMoves(ChickenController victim, float strength)
        {
            if (victim == null || PlayerBase.WallBetween(transform.position, victim.transform.position)) return false;
            var victimPassive = victim.Passive;
            float factor = victimPassive != null ? victimPassive.ModifyKnockback(1f, victim) : 1f;
            return HitAffectRules.ShoveMoves(victim.IsControlImmune, strength, factor);
        }

        /// <summary>Will a Slow <paramref name="emission"/> sent now land on <paramref name="victim"/>: not slow-immune, no base wall, and some seconds left after his passive's say (as <see cref="RPC_ApplyAbilitySlow"/>).</summary>
        public bool PredictSlowLands(ChickenController victim, in ControlEmission emission)
        {
            if (victim == null || emission.Kind != ControlKind.Slow || victim.IsSlowImmune || PlayerBase.WallBetween(transform.position, victim.transform.position)) return false;
            float seconds = ControlClaimRules.OutgoingSeconds(emission, Passive);
            var victimPassive = victim.Passive;
            return (victimPassive != null ? victimPassive.ModifyControlDuration(seconds, ControlKind.Slow, victim) : seconds) > 0f;
        }

        private IChickenModelPresenter _presenter;
        private static bool s_presenterMissingReported;

        /// <summary>
        /// What presentation cached for this chicken at spawn (its rival indicator, nameplate and badge stack), or null
        /// before <c>Spawned</c> / with no presenter bound. Opaque to gameplay: presentation reads it through the
        /// extension methods in <c>ChickenPresentationAccess</c> (<c>chicken.Nameplate()</c>, <c>chicken.Indicator()</c>,
        /// <c>chicken.StatusBadges()</c>, <c>chicken.PopAnchor()</c>, <c>chicken.PopAnchorEntering(badge)</c>).
        /// </summary>
        public IChickenPresentation Presentation { get; private set; }
        /// <summary>The CharacterController (the body's footprint, for presentation placement; may be null).</summary>
        public CharacterController Body => _characterController;

        /// <summary>
        /// Applies a speed penalty from a tagged source, as authored: a passive's resistance to ABILITY slows is applied
        /// one step earlier, in <see cref="ApplyAbilitySlow"/> (the only caller passing <see cref="SlowSource.Ability"/>).
        /// Call <em>after</em> resetting <c>SlowMultiplier = 1f</c> at the top of
        /// each tick.
        /// </summary>
        /// <remarks>
        /// <b>Composition invariant: slow composes by <see cref="Mathf.Min"/>, never by a
        /// product.</b> <see cref="SlowMultiplier"/> is therefore always <i>exactly one</i>
        /// authored factor — the harshest source currently touching this chicken — and can
        /// never land somewhere between two of them. Two overlapping slows do not stack.
        /// <para>
        /// That is why the several thresholds that read <see cref="SlowMultiplier"/> —
        /// <see cref="SlowVfxFlagThreshold"/> (0.92, the replicated VFX bit),
        /// <see cref="CurrentControlState"/>'s 0.99 gameplay ladder,
        /// <c>ChickenNameplate</c>'s and <c>ChickenStateOverlays.IsSlowed</c>'s 0.999 — cannot
        /// currently disagree: every shipping factor is ≤ 0.80, comfortably below all of them,
        /// so the band between 0.92 and 1.0 is unreachable. The trap is that a source authored
        /// <i>inside</i> that band would be a genuine slow that silently stops raising
        /// <see cref="ControlVfx.Slowed"/> and so becomes invisible on every remote peer, with
        /// nothing failing. <c>SlowSourceTests</c> exists to make that a red test instead —
        /// it pins both the compile-time factors here and each ability's <c>[Range]</c>
        /// ceiling against <see cref="SlowVfxFlagThreshold"/>.
        /// </para>
        /// </remarks>
        public void ApplySlow(SlowSource source, float factor)
        {
            _activeSlowSources |= source;
            SlowMultiplier = Mathf.Min(SlowMultiplier, factor);
        }

        /// <summary>
        /// The one place an ABILITY slow touches this chicken's speed, every tick it holds: the timed ability slow
        /// (<see cref="RPC_ApplyAbilitySlow"/>'s merged factor) and each zone / aura slow (<see cref="CheckAbilityZoneSlow"/>).
        /// The specialization's <c>ModifyIncomingSlowFactor</c> (Slippery) is applied through <see cref="ResistedSlowFactor"/> and nowhere else; pile and bump
        /// slows call <see cref="ApplySlow"/> directly and are never resisted.
        /// </summary>
        /// <remarks>
        /// Scaling the stored factor at application rather than on the RPC's arrival keeps <c>ControlReapplyRules.MergeSlow</c>
        /// comparing authored factors, and the scaling is monotonic, so "the strongest slow wins" is the same either way.
        /// </remarks>
        private void ApplyAbilitySlow(float factor) => ApplySlow(SlowSource.Ability, ResistedSlowFactor(factor));

        /// <summary>An ability slow's factor after this chicken's specialization. Also read by a bot estimating a rival's slow (BL-252).</summary>
        public float ResistedSlowFactor(float factor)
        {
            var p = Passive;
            return p != null ? p.ModifyIncomingSlowFactor(factor, this) : factor;
        }

        /// <summary>
        /// Sets an external displacement impulse on this chicken (integrated and
        /// decayed by <see cref="ChickenMovement"/>).
        /// Scaled by the equipped specialization's <c>ModifyKnockback</c> (Bulwark
        /// inherits the old Immovable passive's role here).
        /// Must be called on the StateAuthority.
        ///
        /// <paramref name="origin"/> changes no physics whatsoever — only which replicated
        /// one-shot the impact fires on, and so whether peers read it as a hit or as a dodge.
        /// See <see cref="ImpulseOrigin"/>.
        /// </summary>
        /// <remarks>
        /// <b>Deliberately not a hit-attribution push point.</b> This runs on the
        /// StateAuthority only and the impulse itself is never replicated, so the caller's
        /// identity is not available on the peer that has to draw the victim's direction cue.
        /// It does not need to be: a knockback in practice always accompanies a cast, and
        /// <c>HitFeedback.ConfirmHits</c> names the attacker on <i>every</i> peer inside
        /// <c>FeedbackTuning.HitAttributionWindowSeconds</c> — the knockback edge that
        /// <c>HitFeedback.ObserveKnockback</c> sees a frame or two later then claims it. That
        /// jitter between the two halves of one hit is precisely what the window exists for;
        /// see <c>HitAttribution</c> (Visuals). Do not add a push here.
        /// </remarks>
        public void ApplyKnockback(Vector3 impulse, ImpulseOrigin origin = ImpulseOrigin.Hit)
        {
            // Immovable: the shove does not land at all. Checked before the passive scale,
            // because scaling can only ever approach zero and never reach it.
            if (IsControlImmune) return;

            var p = Passive;
            if (p != null) impulse *= Mathf.Max(0f, p.ModifyKnockback(1f, this));
            ExternalDisplacement = impulse;

            // Fire the networked one-shot so every peer plays the impact locally — on the
            // counter that matches where the impulse came from. Everything above this line is
            // origin-blind on purpose: a dodge is resolved by the CharacterController against
            // real geometry, scaled by the same passive, decayed by the same ChickenMovement,
            // and refused by the same immunity as a shove. The ONLY thing an origin changes
            // is which byte moves, and therefore which story the feedback system tells.
            if (impulse.sqrMagnitude > 1f)
            {
                if (origin == ImpulseOrigin.SelfApplied) SelfImpulseEventId++;
                else                                     KnockbackEventId++;
            }
        }

        /// <summary>
        /// Applies slotted-passive control-duration modifiers (slow/root), and enforces the
        /// Immovable immunity window.
        /// </summary>
        /// <remarks>
        /// Every incoming control effect — ability-slow, stun and root — funnels through this
        /// one method, so returning 0 here is the whole of the immunity. Putting the check at
        /// the chokepoint rather than in each RPC means a control effect added later is immune
        /// by default instead of silently bypassing Immovable.
        /// </remarks>
        private float ApplyPassiveControlDuration(float seconds, ControlKind kind)
        {
            // slowImmune stays false: the Shield's walk refuses timed slows only (the timed-slow RPC passes the slow immunity itself).
            var p = _abilities != null ? _abilities.Passive : null;
            return ControlLanding.IncomingSeconds(seconds, kind, IsControlImmune, slowImmune: false, p, this);
        }

        // ---- Networking helpers ----------------------------------------------

        /// <summary>
        /// Places this chicken at <paramref name="position"/>. The only legitimate caller is
        /// <c>GameManager.ResetWorldForNewRound</c>, putting everyone back on their corner for a new round.
        /// </summary>
        /// <remarks>
        /// <b>Sender-restricted, and it cannot become a direct call.</b> In Shared Mode each
        /// chicken's state authority is its own owning client, not the master, so the match
        /// authority genuinely has to reach it by RPC — which means <c>RpcSources.All</c> and a
        /// receiver-side check on who sent it, rather than the direct-write split
        /// <c>PlayerBase.AddFoodAuthoritative</c> could use. Without the check any peer could
        /// teleport any chicken anywhere, at any time.
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_TeleportTo(Vector3 position, RpcInfo info = default)
        {
            if (!IsFromMatchAuthority(info, out string rejection))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_TeleportTo({position}) from {info.Source} — {rejection}");
                return;
            }

            // Recorded only: applied at the top of this chicken's own state-authority FixedUpdateNetwork through
            // NetworkTransform.Teleport (RoundTeleportRules). A direct transform write from inside another object's tick
            // (the master's reset is a local invoke for its own chicken and its bots) was undone by the NetworkTransform.
            _traversal?.Abort();
            _pendingTeleport.Request(position);
            _log?.Debug(Source, $"Teleport queued to {position}.");
        }

        /// <summary>
        /// Switches on the comeback effect(s) in <paramref name="grant"/> for this chicken. The only caller is
        /// <c>GameManager</c>'s comeback event; sender-restricted exactly like <see cref="RPC_TeleportTo"/>, and for
        /// the same reason: the match authority has to reach a chicken it does not own by RPC.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_GrantComeback(ComebackGrant grant, RpcInfo info = default)
        {
            if (!IsFromMatchAuthority(info, out string rejection))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_GrantComeback({grant}) from {info.Source} — {rejection}");
                return;
            }
            if (!ComebackRules.IsValid(grant))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_GrantComeback({(byte)grant}) from {info.Source} — it names no known comeback effect.");
                return;
            }

            bool surge = UnderdogSurgeActive;
            ComebackRules.Apply(grant, ref surge);
            UnderdogSurgeActive = surge;
            _log?.Info(Source, $"{name}: comeback granted ({grant}) -> surge={surge}.");
        }

        /// <summary>State authority only: the same queued teleport the round reset uses (an executed chicken's respawn).</summary>
        internal void QueueTeleport(Vector3 position)
        {
            if (!HasStateAuthority) return;
            _traversal?.Abort();
            _pendingTeleport.Request(position);
        }

        /// <summary>
        /// This chicken was executed (state authority, at the removal): every running ability ends through its own
        /// OnDeactivate (cooldowns untouched), then every control state and effect window clears, steal-proof and control
        /// immunity included, as the round reset does. Nothing of the old life carries into the respawn.
        /// </summary>
        public void EndEverythingForRemoval()
        {
            if (!HasStateAuthority) return;
            _abilities?.EndAllForRemoval();
            _traversal?.Abort();
            _abilitySlowUntil    = double.MinValue;
            _abilitySlowFactor   = 1f;
            _inContact           = false;
            RootTimer            = TickTimer.None;
            Rooted               = false;
            IsStunned            = false;
            StunTimer            = TickTimer.None;
            StealProofTimer      = TickTimer.None;
            ControlImmuneTimer   = TickTimer.None;
            SlowImmuneTimer      = TickTimer.None;
            Effects.Clear();
            SyncAbilityEffects();
            ExternalDisplacement = Vector3.zero;
        }

        private PendingTeleport _pendingTeleport;
        private NetworkTransform _networkTransform;
        private bool _networkTransformLooked;

        /// <summary>
        /// State authority, top of FixedUpdateNetwork: moves the chicken to a queued teleport target with the networked
        /// teleport (state written for this tick, interpolation suspended on every peer), the CharacterController off
        /// around it, and the fall speed cleared.
        /// </summary>
        private void ApplyPendingTeleport()
        {
            if (!_pendingTeleport.TryConsume(out var target)) return;
            if (!_networkTransformLooked) { _networkTransform = GetComponent<NetworkTransform>(); _networkTransformLooked = true; }

            target.y = StandingPivotY();   // stand on the grass, not half under it (CW-021)
            var from = transform.position;
            bool hadController = _characterController != null && _characterController.enabled;
            if (hadController) _characterController.enabled = false;
            if (_networkTransform != null) _networkTransform.Teleport(target, transform.rotation);
            else transform.position = target;
            if (hadController) _characterController.enabled = true;
            VerticalVelocity = 0f;
            _recentPositions.Clear();   // nothing from the previous round may vouch for a root claim

            _log?.Info("Reset", System.FormattableString.Invariant(
                $"Teleport applied {Object.InputAuthority}{(IsBot ? "/bot" : "")} home={HomeCornerIndex} from={from.x:0.0},{from.z:0.0} to={target.x:0.0},{target.z:0.0}"));
        }

        /// <summary>Root-pivot world Y at which this chicken (its CharacterController and current root scale) stands on the
        /// ground at Y 0. See <see cref="ChickenCapsule.StandingPivotY"/>.</summary>
        private float StandingPivotY()
        {
            var cc = _characterController != null ? _characterController : GetComponent<CharacterController>();
            if (cc == null) return transform.position.y;
            return ChickenCapsule.StandingPivotY(cc.center.y, cc.height, cc.skinWidth, transform.lossyScale.y);
        }

        /// <summary>State authority, once in <see cref="Spawned"/>: seats the freshly spawned chicken on the ground. A plain
        /// transform write with the controller off (the NetworkTransform of a state-authority object reads the transform each
        /// tick); no <c>CharacterController.Move</c>, whose depenetration is what a per-tick settle got wrong.</summary>
        private void SeatOnGroundAtSpawn()
        {
            if (!HasStateAuthority) return;
            var p = transform.position;
            p.y = StandingPivotY();
            bool hadController = _characterController != null && _characterController.enabled;
            if (hadController) _characterController.enabled = false;
            transform.position = p;
            if (hadController) _characterController.enabled = true;
        }

        /// <summary>
        /// True when <paramref name="info"/> came from the peer that runs the match — the state
        /// authority of the one <see cref="GameManager"/>, which is a replicated
        /// <c>PlayerRef</c> every peer can read off <c>Object.StateAuthority</c>.
        /// </summary>
        /// <remarks>
        /// A local invocation is accepted outright. That covers solo play and the master moving
        /// its own chicken, and it grants nothing: a peer that already holds a chicken's state
        /// authority can write <c>transform.position</c> directly, so there is no privilege here
        /// for it to escalate to. What the check stops is a <em>remote</em> peer reaching into a
        /// chicken it does not own, and <c>IsInvokeLocal</c> is false for everything off the wire.
        /// </remarks>
        internal static bool IsFromMatchAuthority(in RpcInfo info, out string rejection)
        {
            rejection = null;
            if (info.IsInvokeLocal) return true;

            var gm = GameManager.Instance;
            if (gm == null || gm.Object == null || !gm.Object.IsValid)
            {
                rejection = "there is no live GameManager to resolve the match authority against.";
                return false;
            }

            if (info.Source != gm.Object.StateAuthority)
            {
                rejection = $"only the match authority ({gm.Object.StateAuthority}) may send this.";
                return false;
            }

            return true;
        }

        // ---- v0.3 Interaction primitive RPCs (B1) — all route to StateAuthority ----

        /// <summary>
        /// Applies an external displacement (knockback) impulse from <paramref name="caster"/>: the Shove, Roll &amp;
        /// Push, or the shove that rides a stun (Headbutt, Belly Flop) or a steal (Snatch, the Spine Coat contact).
        /// Routes to the chicken's StateAuthority; integrated + decayed by <see cref="ChickenMovement"/> and scaled
        /// by the specialization (Bulwark).
        /// </summary>
        /// <remarks>
        /// The only knockback RPC (A19). It names the casting chicken and is judged like a stun: the sender owns the
        /// caster, the caster is within the longest reach in the pool, no base wall stands in between, and the impulse
        /// is no stronger than the strongest shove any registered ability declares
        /// (<c>ControlClaimRules.EvaluateKnockback</c>). A knockback that rides another effect is therefore accepted
        /// or refused together with it. The old <c>RPC_ApplyKnockback(impulse)</c> took neither a caster nor a
        /// sender, so any peer could send any chicken any impulse.
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplyKnockbackFrom(Vector3 impulse, NetworkBehaviourId caster, RpcInfo info = default)
        {
            if (!AcceptControlClaim(nameof(RPC_ApplyKnockbackFrom), ControlKind.None, 0f, 1f, caster, info, knockback: true, impulse: impulse)) return;

            ApplyKnockback(impulse); // already scales by Immovable passive
            _log?.Debug(Source, $"RPC_ApplyKnockbackFrom: impulse={impulse:F2}.");
        }

        /// <summary>
        /// Applies a displacement impulse this chicken is inflicting on <b>itself</b> — a
        /// dodge, not a shove. Physically identical to <see cref="RPC_ApplyKnockbackFrom"/> in
        /// every respect; the difference is that peers observe it on
        /// <see cref="SelfImpulseEventId"/>, which the victim-impact systems do not read.
        /// </summary>
        /// <remarks>
        /// <b>Still an impulse, and that is load-bearing.</b> Feint shoves rather than
        /// teleports so a wall stops the sidestep exactly as it stops running — Speedy is
        /// specifically denied terrain-skipping (see <c>FeintAbilitySO</c>). Delivering this
        /// as a teleport to dodge the feedback problem would have handed that back; the fix
        /// separates presentation from transport and leaves the transport alone.
        ///
        /// A separate RPC rather than an <see cref="ImpulseOrigin"/> parameter on the existing
        /// one: the two are different acts with different meanings at the call site, and a
        /// sender that wants to shove someone should not be one enum value away from telling
        /// their victim it was self-inflicted.
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplySelfImpulse(Vector3 impulse, RpcInfo info = default)
        {
            if (!AcceptOwnAuthority(nameof(RPC_ApplySelfImpulse), info)) return;
            ApplyKnockback(impulse, ImpulseOrigin.SelfApplied);
            _log?.Debug(Source, $"RPC_ApplySelfImpulse: impulse={impulse:F2}.");
        }

        /// <summary>
        /// The gate of an RPC a chicken only ever sends to itself (A19): honoured from this chicken's own state
        /// authority, which is where its abilities run, and from nobody else. A refusal is a rate-limited Warn.
        /// </summary>
        private bool AcceptOwnAuthority(string rpc, in RpcInfo info)
        {
            if (RpcClaim.SenderSpeaksFor(Object, info)) return true;
            if (ControlRejectionLimiter.Allow(info.Source, out string held))
                _log?.Warn(Source, $"{name}: rejected {rpc} from {info.Source} - only this chicken's own state authority may send it." + held);
            return false;
        }

        // ---- The one sender of each effect (A20) --------------------------------
        //
        // An ability never calls RPC_ApplyKnockbackFrom / RPC_ApplyStun / RPC_ApplyRoot / RPC_ApplyAbilitySlow itself:
        // it calls KnockAway or SendControl on the CASTER, on the caster's state authority. That is what names the
        // caster in every claim, pushes away from the caster and applies the caster's passive to the duration.

        /// <summary>
        /// Shoves <paramref name="victim"/> directly away from this chicken with <paramref name="strength"/>
        /// (world-units/sec). Nothing is sent for a strength of 0 or less (Snatch ships 0). When the two stand on the
        /// same spot the push goes along this chicken's forward.
        /// </summary>
        public void KnockAway(ChickenController victim, float strength)
        {
            if (victim == null || !(strength > 0f)) return;
            Vector3 away = Planar.DirectionOr(transform.position, victim.transform.position, transform.forward);
            victim.RPC_ApplyKnockbackFrom(away * strength, Id);
        }

        /// <summary>
        /// Sends <paramref name="emission"/> (a stun, a root or a timed slow) from this chicken to
        /// <paramref name="victim"/>, lengthened by this chicken's passive where the rules say so
        /// (<see cref="ControlClaimRules.OutgoingSeconds"/>: stuns and slows, not roots).
        /// </summary>
        public void SendControl(ChickenController victim, in ControlEmission emission) =>
            SendControlFrom(Id, Passive, victim, emission);

        /// <summary>
        /// <see cref="SendControl"/> for a sender that is not the chicken itself: a zone acting for its owner
        /// (<c>AbilityZone</c>'s Root Egg), which names the owner as the caster.
        /// </summary>
        public static void SendControlFrom(NetworkBehaviourId caster, PassiveAbilitySO casterPassive,
            ChickenController victim, in ControlEmission emission)
        {
            if (victim == null) return;
            float seconds = ControlClaimRules.OutgoingSeconds(emission, casterPassive);
            switch (emission.Kind)
            {
                case ControlKind.Stun: victim.RPC_ApplyStun(seconds, caster); break;
                case ControlKind.Root: victim.RPC_ApplyRoot(seconds, caster); break;
                case ControlKind.Slow: victim.RPC_ApplyAbilitySlow(seconds, emission.SlowFactor, caster); break;
            }
        }

        // ---- Control RPCs (F4 sender validation + A1 re-application) -----------
        //
        // PROTOCOL CHANGE (WP1): all three take the casting chicken's ChickenController id and an
        // RpcInfo. A claim is judged by ControlClaimRules before anything is applied (see there for
        // the rules and the trust model); a rejection is a rate-limited Warn with the stable prefix
        // "rejected RPC_Apply" that tools/test-session/merge.ps1 counts (0 with honest clients).
        // An accepted claim then merges with what is already running (ControlReapplyRules): it may
        // extend a stun, root or slow, never cut one short.

        /// <summary>
        /// Applies a timed ability slow from <paramref name="caster"/>, shortened by the equipped
        /// specialization's <c>ModifyControlDuration</c> (Slippery, Bulwark, Relentless); Slippery also weakens it, per tick, in
        /// <see cref="ApplyAbilitySlow"/>. Keeps the strongest
        /// factor and the later expiry of this and any slow already running (A1).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplyAbilitySlow(float duration, float factor, NetworkBehaviourId caster, RpcInfo info = default)
        {
            if (!AcceptControlClaim(nameof(RPC_ApplyAbilitySlow), ControlKind.Slow, duration, factor, caster, info)) return;

            // The Shield's walk refuses slows only (IsSlowImmune); stun and root still land through ApplyPassiveControlDuration.
            // The decision itself is Runner-free and lives in ControlLanding (BL-161), so EditMode runs the same code.
            double now = Runner.SimulationTime;
            var landed = ControlLanding.LandAbilitySlow(
                new ControlReapplyRules.TimedSlow(_abilitySlowFactor, _abilitySlowUntil), duration, factor, now,
                IsControlImmune, IsSlowImmune, _abilities != null ? _abilities.Passive : null, this);
            _abilitySlowUntil  = landed.Next.Until;
            _abilitySlowFactor = landed.Next.Factor;
            _log?.Debug(Source, $"RPC_ApplyAbilitySlow: incoming factor={factor:P0} for {landed.Seconds:0.0}s -> " +
                                $"factor={landed.Next.Factor:P0} for {(landed.Next.Until - now):0.0}s.");
        }

        /// <summary>
        /// Stuns this chicken for <paramref name="seconds"/> seconds (from <paramref name="caster"/>)
        /// — blocks movement, casting, and collecting. Shortened by <c>ModifyControlDuration</c> (Bulwark, Relentless; not Slippery).
        /// A stun already running for longer is kept (A1).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplyStun(float seconds, NetworkBehaviourId caster, RpcInfo info = default)
        {
            if (!AcceptControlClaim(nameof(RPC_ApplyStun), ControlKind.Stun, seconds, 1f, caster, info)) return;

            seconds = ApplyPassiveControlDuration(seconds, ControlKind.Stun);
            float remaining = StunRemaining;
            if (!ControlReapplyRules.IncomingExtends(remaining, seconds))
            {
                _log?.Debug(Source, $"RPC_ApplyStun: {seconds:0.00}s does not outlast the {remaining:0.00}s left - kept.");
                return;
            }
            IsStunned = true;
            StunTimer = TickTimer.CreateFromSeconds(Runner, seconds);
            _log?.Debug(Source, $"RPC_ApplyStun: stunned for {seconds:0.0}s.");

            // MATCH SUMMARY "Stuns Landed" (F7): real players only, so a decoy's stun is not counted
            // here (the summary skips decoy rows as well).
            if (!IsDecoy)
            {
                if (TryGetComponent(out ChickenMatchStats stats)) stats.RecordStunTaken();
                else _log?.Warn(Source, $"{name}: no ChickenMatchStats - stun not counted in MATCH SUMMARY.");
            }
        }

        /// <summary>
        /// Roots this chicken for <paramref name="duration"/> seconds (from <paramref name="caster"/>,
        /// directly or through a Root Egg it owns) — movement blocked, abilities still castable
        /// (GDD §6.4). Shortened by <c>ModifyControlDuration</c> (Bulwark, Relentless; not Slippery). A root already running for longer
        /// is kept (A1).
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ApplyRoot(float duration, NetworkBehaviourId caster, RpcInfo info = default)
        {
            if (!AcceptControlClaim(nameof(RPC_ApplyRoot), ControlKind.Root, duration, 1f, caster, info)) return;

            duration = ApplyPassiveControlDuration(duration, ControlKind.Root);
            float remaining = RootRemaining;
            if (!ControlReapplyRules.IncomingExtends(remaining, duration))
            {
                _log?.Debug(Source, $"RPC_ApplyRoot: {duration:0.00}s does not outlast the {remaining:0.00}s left - kept.");
                return;
            }
            RootTimer = TickTimer.CreateFromSeconds(Runner, duration);
            _log?.Debug(Source, $"RPC_ApplyRoot: rooted for {duration:0.0}s.");
        }

        // One rejection line per sender per 2 s, shared by every chicken (as ChickenCombat's execute rejections).
        private static readonly RpcRejectionLimiter ControlRejectionLimiter = new RpcRejectionLimiter();

        /// <summary>
        /// Judges a control claim and logs a refusal. True only for an accepted claim.
        /// </summary>
        /// <param name="knockback">A knockback (<see cref="RPC_ApplyKnockbackFrom"/>): no duration, judged on its
        /// source and on <paramref name="impulse"/> against the knockback bound.</param>
        private bool AcceptControlClaim(string rpc, ControlKind kind, float seconds, float factor,
            NetworkBehaviourId casterId, in RpcInfo info, bool knockback = false, Vector3 impulse = default)
        {
            var ceiling = knockback ? _knockbackCeiling : CeilingFor(kind);
            var verdict = JudgeControl(kind, seconds, factor, casterId, info, ceiling, out var caster, knockback, impulse);
            if (verdict == ControlClaimRules.Verdict.Accepted)
            {
                if (!CrossedBaseWall(kind, caster)) return true;
                // The caster's scan refuses a walled target, so this is a race: the victim stepped through a wall while the
                // RPC flew. A legal no-op, never a rejection (BaseWallRules).
                _log?.Debug(Source, $"{name}: {rpc} from {caster.name} landed across a base wall; no effect.");
                return false;
            }

            if (ControlRejectionLimiter.Allow(info.Source, out string held))
                _log?.Warn(Source, $"{name}: rejected {rpc}(" + (knockback ? string.Empty : $"seconds={seconds:0.00}, ") +
                    (kind == ControlKind.Slow ? $"factor={factor:0.00}, " : string.Empty) +
                    $"caster={(caster != null ? caster.name : casterId.ToString())}) from {info.Source} ({verdict}) - " +
                    (knockback && verdict == ControlClaimRules.Verdict.OutOfRange
                        ? $"the caster is further than any ability in the pool reaches ({ceiling.MaxReach:0.00} m + slack)."
                        : ControlClaimRules.Describe(verdict, kind, ceiling)) +
                    held);
            return false;
        }

        private ControlClaimRules.Ceiling CeilingFor(ControlKind kind) => kind switch
        {
            ControlKind.Stun => _stunCeiling,
            ControlKind.Root => _rootCeiling,
            ControlKind.Slow => _slowCeiling,
            _                => ControlClaimRules.Ceiling.Unknown,
        };

        /// <summary>A direct effect is judged against the caster; a root may come from a zone, so it is judged against the zone.</summary>
        private bool CrossedBaseWall(ControlKind kind, ChickenController caster)
        {
            if (caster == null) return false;
            return kind == ControlKind.Root && _lastRootScan.Vouched
                ? _lastRootScan.Walled
                : PlayerBase.WallBetween(caster.transform.position, transform.position);
        }

        // JudgeControl's scan of the caster's Root zones: read once, by CrossedBaseWall, same call.
        private ControlClaimRules.RootZoneScan _lastRootScan;

        /// <summary>Gathers what this (the victim's) authority can see about a control claim and judges it.</summary>
        private ControlClaimRules.Verdict JudgeControl(ControlKind kind, float seconds, float factor,
            NetworkBehaviourId casterId, in RpcInfo info, in ControlClaimRules.Ceiling ceiling, out ChickenController caster,
            bool knockback = false, Vector3 impulse = default)
        {
            caster = null;
            _lastRootScan = default;
            var obs = default(ControlClaimRules.Observation);

            if (Runner != null && Runner.TryFindBehaviour(casterId, out caster) &&
                caster != null && caster.Object != null && caster.Object.IsValid)
            {
                obs.CasterResolved = true;
                obs.CasterIsVictim = caster == this;
                obs.CasterIsDecoy = caster.IsDecoy;
                // The three facts behind RpcClaim.SenderSpeaksFor(caster, info), which adds only the null / IsValid
                // checks the condition above has already made.
                obs.IsInvokeLocal = info.IsInvokeLocal;
                obs.CasterSimulatedHere = caster.Object.HasStateAuthority;
                obs.SenderIsCasterAuthority = RpcClaim.SenderIsStateAuthority(caster.Object, info);
                obs.CasterDrift = ChickenCargo.DriftSpeed(caster);
                obs.VictimDrift = ChickenCargo.DriftSpeed(this);
                obs.SenderLatency = ChickenCombat.SenderLatency(Runner, info);
                obs.TickSeconds = Runner.DeltaTime;
                obs.CasterPosition = caster.transform.position;
                obs.VictimPosition = transform.position;
            }

            var claim = ControlClaimRules.BuildClaim(kind, seconds, factor, obs);
            if (obs.CasterResolved)
            {
                // Now, or anywhere this chicken stood within the window the RPC could have been in flight: the zone's
                // authority judged a lagged copy of us, and a jump right after stepping in (Doppelganger blink, session
                // 20261023-173009) moved us out before its RPC landed. The zone itself must still vouch either way.
                float zoneMargin = claim.RangeMargin + ControlClaimRules.RangeSlackMeters;
                Vector3 v = obs.VictimPosition;
                if (kind == ControlKind.Root) _lastRootScan = ScanRootZones(caster, v, zoneMargin, ceiling);
                claim.InsideCastersRootZone = _lastRootScan.Vouched;
            }

            if (knockback) return ControlClaimRules.EvaluateKnockback(claim, impulse, ceiling);
            return ControlClaimRules.Evaluate(claim, ceiling);
        }

        /// <summary>This authority's own positions over the last <see cref="RecentPositions.WindowSeconds"/> (local; root claims only).</summary>
        private readonly RecentPositions _recentPositions = new RecentPositions();

        /// <summary>The caster's Root zones: vouched for by this chicken's position now or any recorded point of the last window, walled as of now.</summary>
        private ControlClaimRules.RootZoneScan ScanRootZones(ChickenController caster, Vector3 current, float margin, in ControlClaimRules.Ceiling ceiling)
        {
            var c = ceiling;   // an 'in' parameter cannot be captured
            float time = Time.realtimeSinceStartup;
            var scan = AbilityZone.ScanRootZonesOf(caster, current, current, time, margin, c);
            _recentPositions.AnyWithinWindow(time, (t, p) =>
            {
                scan.Merge(AbilityZone.ScanRootZonesOf(caster, p, current, t, margin, c));
                return false;   // every sample: each can vouch for another zone
            });
            return scan;
        }

        /// <summary>
        /// Derives the three control ceilings from the shipped ability pool, once per spawn. A pool
        /// that yields no bound (registry unbound or empty) leaves the ceiling Unknown, which skips
        /// the magnitude and range checks rather than rejecting every real stun in the match; the
        /// attribution check needs no authored data and still stands. Same shape as
        /// <c>ChickenCargo.ResolveStealBounds</c>.
        /// </summary>
        private void ResolveControlCeilings()
        {
            var pool = _abilityRegistry != null ? _abilityRegistry.All : null;
            _stunCeiling = ResolveCeiling(pool, ControlKind.Stun);
            _rootCeiling = ResolveCeiling(pool, ControlKind.Root);
            _slowCeiling = ResolveCeiling(pool, ControlKind.Slow);
            // No Error of its own: an unbound registry was reported three times just above.
            _knockbackCeiling = ControlClaimRules.KnockbackCeiling(pool);
        }

        private ControlClaimRules.Ceiling ResolveCeiling(AbilityBaseSO[] pool, ControlKind kind)
        {
            var ceiling = ControlClaimRules.CeilingFor(pool, kind);
            if (ceiling.Known && ceiling.MaxSeconds > 0f && ceiling.MaxReach > 0f) return ceiling;

            // A populated registry with no ability that sends this kind (since 2026-11-05: no root, and the only slow is the
            // Slow aura's zone, which sends no RPC) is a legal roster, not a wiring bug: the honest bound refuses every claim.
            if (ceiling.Known && ceiling.MaxSeconds <= 0f && HasAnyAbility(pool))
            {
                _log?.Debug(Source, $"{name}: no shipped ability sends {kind}, so every incoming {kind} RPC is refused.");
                return ceiling;
            }

            _log?.Error(Source, $"{name}: no {kind} bound could be derived from the AbilityRegistry " +
                $"(known={ceiling.Known}, maxSeconds={ceiling.MaxSeconds:0.00}, maxReach={ceiling.MaxReach:0.00}), so " +
                $"incoming {kind} RPCs are checked for their sender only, not for duration or range. Check that " +
                "ProjectInstaller._abilityRegistry is assigned and that every control ability is listed in its All array.");
            return ControlClaimRules.Ceiling.Unknown;
        }

        private static bool HasAnyAbility(AbilityBaseSO[] pool)
        {
            if (pool == null) return false;
            foreach (var a in pool) if (a != null) return true;
            return false;
        }

        /// <summary>
        /// Mirrors the resolved ability effects that other peers must see into their [Networked] properties,
        /// writing each only when it actually changes. State authority only; called by
        /// <see cref="AbilityController"/> after every activate / deactivate and by the round reset.
        /// </summary>
        public void SyncAbilityEffects()
        {
            if (!HasStateAuthority) return;

            float opacity = Effects.Opacity;
            if (!Mathf.Approximately(VisualOpacity, opacity)) VisualOpacity = opacity;

            bool steal = Effects.StealBackActive;
            if (StealBackActive != steal) StealBackActive = steal;
        }

        /// <summary>
        /// Resets all v0.3 control states (slow, root, knockback). A live aura is a zone: it despawns with its slot
        /// (<c>EndAllForReset</c> below) and on the round reset signal (B10).
        /// Called by <see cref="GameManager"/> on match restart.
        /// </summary>
        /// <remarks>
        /// Sender-restricted like <see cref="RPC_TeleportTo"/>: it ends every running ability and clears both comeback
        /// flags, so any peer could otherwise strip a rival's surge or cancel its Shield. Its two callers are the
        /// match authority's round reset and the Ability Lab's dummy reset, which is a local invoke (solo).
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_ResetControlStates(RpcInfo info = default)
        {
            if (!IsFromMatchAuthority(info, out string rejection))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_ResetControlStates from {info.Source} — {rejection}");
                return;
            }

            // Drop a live Death Mark first, without its fail cooldown: left in place, it would expire into the new round
            // and re-arm its cooldown after the clear below (CW-231).
            _assassin?.ResetForNewRound();
            _thiefLoot?.ResetForNewRound();
            _hitSteal?.ResetForNewRound();
            _debts?.ResetForNewRound();
            _stealLocks.Clear();
            // End running abilities through their own OnDeactivate first (modifiers, traversal holds, ability
            // state), THEN hard-release traversal and clear the stack as a backstop.
            _abilities?.EndAllForReset();
            _traversal?.Abort();
            _abilitySlowUntil    = double.MinValue;
            _abilitySlowFactor   = 1f;
            _inContact           = false;
            RootTimer            = TickTimer.None;
            Rooted               = false;
            IsStunned            = false;
            StunTimer            = TickTimer.None;
            Effects.Clear();
            SyncAbilityEffects();
            ExternalDisplacement = Vector3.zero;
            UnderdogSurgeActive  = false;
            _log?.Debug(Source, "Control states reset for new match.");
        }

        /// <summary>
        /// Drives movement for bot-controlled chickens. Called by
        /// <see cref="BotController"/> each <c>FixedUpdateNetwork</c> tick instead
        /// of reading Fusion player input. Only valid on the StateAuthority peer.
        /// </summary>
        public void BotTick(Vector2 movement, float deltaTime)
        {
            if (!HasStateAuthority || _movement == null) return;
            _movement.Tick(movement, deltaTime);
        }

        /// <summary>
        /// Turn a bot toward <paramref name="worldDir"/> without translating it — the same
        /// facing-only motion a human gets while holding a directional ability to aim it
        /// (FEEDBACK.md §2.3), reached through the identical <c>aimRotateOnly</c> path so
        /// bots and players turn at the same <c>Stats.TurnSpeed</c>.
        /// </summary>
        /// <remarks>
        /// Bots had no way to aim at all before this. <see cref="BotTick"/> rotates as a
        /// side effect of moving, so a bot standing still — parked at a pile, or already
        /// inside a rival's face — kept whatever heading the navmesh last left it on and
        /// fired every Cone and Capsule ability into empty space. Gravity and knockback
        /// still run inside <c>ChickenMovement.Tick</c>, so a bot spending a tick turning
        /// does not float or stop being pushed.
        /// </remarks>
        public void BotFace(Vector3 worldDir, float deltaTime)
        {
            if (!HasStateAuthority || _movement == null) return;
            worldDir = Planar.Flat(worldDir);
            if (worldDir.sqrMagnitude < 0.0001f) { BotTick(Vector2.zero, deltaTime); return; }
            worldDir.Normalize();
            _movement.Tick(new Vector2(worldDir.x, worldDir.z), deltaTime, aimRotateOnly: true);
        }

        // ---- Private helpers -------------------------------------------------

        /// <summary>
        /// Checks whether another live chicken is within contact range and, if so,
        /// applies the collision slow source. Runs once per FixedUpdateNetwork on
        /// the authority — avoids relying on OnTriggerStay which is unreliable for
        /// networked state (CONVENTIONS.md).
        /// </summary>
        /// <remarks>
        /// Iterates the capped four-entry <see cref="ActiveControllers"/> list with a distance
        /// test, exactly like <see cref="CheckAbilityZoneSlow"/> below and <c>AbilityZone</c>. This was
        /// the last <c>Physics.OverlapSphere</c> in the per-tick path: it ran a broadphase query
        /// plus a <c>GetComponentInParent</c> per chicken per tick to rediscover a list the class
        /// already keeps. Locked by <c>AbilityAimTests.NoAbilityScript_CallsPhysicsOverlapDirectly</c>.
        ///
        /// <b>Balance note:</b> the range is now measured to the other chicken's transform pivot
        /// rather than to the nearest point on its capsule, so contact registers roughly one
        /// collider radius later than it used to — the same shift, and the same reasoning,
        /// <c>AbilityZone</c> documented when it made this move. <see cref="CollisionSlowRadius"/>
        /// is 1.2 m against a 0.96 m body diameter, so "two chickens touching" is now what the
        /// constant literally says it is.
        ///
        /// Decoys are deliberately NOT skipped. They sit on the Chickens layer and the old query
        /// found them, so a Doppelganger has always slowed whoever walks into it — that is the
        /// point of a decoy. It carries no <c>ChickenCargo</c>, so the steal-back block below
        /// falls through on its own null check.
        ///
        /// <b>Hysteresis (A11).</b> The slow follows <see cref="_inContact"/>, which enters at 1.2 m
        /// and leaves past 1.3 m from the nearest chicken (<see cref="ContactHysteresis"/>), so two
        /// birds walking side by side at the edge no longer flicker in and out of the slow. The
        /// Spine Coat steal-back keeps the plain 1.2 m test, one chicken per tick.
        ///
        /// <b>Featherfoot (A6).</b> <see cref="Abilities.PassiveAbilitySO.IgnoresCollisionSlow"/> is
        /// consulted here and only here, and skips only the slow: contact is still tracked and the
        /// steal-back still runs.
        /// </remarks>
        private void CheckCollisionSlow()
        {
            float nearestSqr = float.PositiveInfinity;
            bool touched = false;   // the first chicken inside CollisionSlowRadius this tick, as before
            for (int i = 0; i < ActiveControllers.Count; i++)
            {
                var other = ActiveControllers[i];
                if (other == null || other == this) continue;
                // Physics could hand back a chicken whose NetworkObject isn't live yet; the
                // steal-back block below reads [Networked] Cargo, which throws on an
                // unspawned object. Same guard ChickenCargo's pile scan carries.
                if (other.Object == null || !other.Object.IsValid) continue;
                // Ignore dead chickens (stunned / falling through respawn).
                if (other.Combat != null && other.Combat.IsDead) continue;
                float sqr = (other.transform.position - transform.position).sqrMagnitude;
                if (sqr < nearestSqr) nearestSqr = sqr;
                // The steal-back keeps the plain 1.2 m test and one chicken per tick (A11 adds the
                // hysteresis band to the slow below, never to the steal).
                if (touched || sqr > CollisionSlowRadius * CollisionSlowRadius) continue;
                touched = true;

                // The bodies can touch across a wall (an owner just inside, a rival clamped on it); the steal-back is an ability.
                if (StealBackActive && other.Cargo != null && Cargo != null &&
                    !PlayerBase.WallBetween(transform.position, other.transform.position))
                {
                    if (!_stealBackCooldowns.TryGetValue(other.Id, out var cd) || cd.Expired(Runner))
                    {
                        _stealBackCooldowns[other.Id] = TickTimer.CreateFromSeconds(Runner, 1.0f);

                        // Spine Coat is a steal too, so it goes through the one steal entry point (gate, clamp,
                        // request: ChickenCargo.StealFrom). A steal-proof victim (Egg Shell / Turtle Mode) gives
                        // nothing; the knockback below is unchanged (its own immunity check lives in
                        // ApplyKnockback). StealBackAmount is the coat's authored number, not scaled by a passive;
                        // the receiver's bound comes off SpineCoatAbilitySO.NominalStealAmount, the same number.
                        Cargo.StealFrom(other, StealBackAmount);
                        KnockAway(other, StealBackKnockback);
                    }
                }
            }

            // Contact with hysteresis (A11): enter at 1.2 m, leave past 1.3 m, from the nearest chicken.
            _inContact = ContactHysteresis.Update(_inContact, Mathf.Sqrt(nearestSqr));
            if (!_inContact) return;

            // Featherfoot (A6): the one production call site of the hook. Skips only the slow; the
            // steal-back above has already run.
            var passive = Passive;
            if (passive != null && passive.IgnoresCollisionSlow(this)) return;
            ApplySlow(SlowSource.Collision, CollisionSlowFactor);
        }

        /// <summary>
        /// Applies the slow factor from any active <see cref="AbilityZone"/>s of
        /// type <see cref="ZoneEffect.Slow"/> within their trigger radius. Runs
        /// locally — no RPC needed because zones are Networked scene objects.
        /// </summary>
        /// <remarks>
        /// The WhileInside channel (B3) of every zone, Static AoE and Aura alike: this chicken's own authority decides,
        /// every tick, from the zone's <see cref="AbilityZone.TryGetCenter"/> - never its transform (a Caster zone's
        /// transform only follows in Render). An Aura whose caster this peer cannot resolve has no centre and is skipped.
        /// Owner and decoys are ignored by the shared zone rule (<see cref="AreaEffectRules.IgnoresChicken"/>, B7); a
        /// decoy never reaches this method anyway (the <c>IsDecoy</c> return in <see cref="FixedUpdateNetwork"/>).
        /// Planar distance since B7 (<see cref="AreaEffectRules.IsInside"/>; it was 3D before WP3).
        /// </remarks>
        private void CheckAbilityZoneSlow()
        {
            // A slow-immunity window (the Shield's walk) or a control-immunity window (its egg) refuses the zone slow too, like
            // every other slow (Maestro 2026-11-05). Before 2026-11-05 zone slows bypassed immunity.
            if (IsSlowImmune) return;

            for (int i = 0; i < AbilityZone.ActiveZones.Count; i++)
            {
                var zone = AbilityZone.ActiveZones[i];
                if (zone == null || zone.Effect != ZoneEffect.Slow) continue;
                if (!zone.HasChannel(AreaEffectChannel.WhileInside)) continue;
                // Own Feather Trap never slows the owner (GDD §7.2); zones ignore decoys (B7).
                if (AreaEffectRules.IgnoresChicken(zone.OwnerChicken == this.Id, IsDecoy)) continue;
                if (!zone.TryGetCenter(out Vector3 center)) continue;
                if (AreaEffectRules.IsInside(center, zone.TriggerRadius, transform.position) &&
                    !PlayerBase.WallBetween(center, transform.position))
                    ApplyAbilitySlow(zone.SlowFactor);
            }
        }

        private ChickenStatsSO ResolveStatsForClass(ChickenClass cls)
        {
            if (_registry != null && _registry.TryGet(cls, out var entry) && entry.Stats != null)
                return entry.Stats;
            return _fallbackStats;
        }
    }
}
