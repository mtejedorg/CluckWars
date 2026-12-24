using CluckWars.Abilities;
using CluckWars.Injection;
using CluckWars.Logging;
using Fusion;
using UnityEngine;
using Zenject;
using LogLevel = CluckWars.Logging.LogLevel;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// Assassin Mark/Kill execute state machine (spec §4).
    /// Press: mark a living rival anywhere, picked at random but weighted by how far it is from its own base, never the last
    /// mark unless it is the only rival (<see cref="MarkPickRules"/>). The Assassin then finds it, stuns it (his
    /// own Ambush or anyone's stun) and presses again within kill range before the window runs out. The numbers are data, on
    /// <c>MarkKill.asset</c>. Success: transfer ALL cargo into the killer's ordinary cargo (as far as it fits) + ~2s target removal.
    /// Counterplays: run out the clock; stun the Assassin (denies the kill); reach your own base, where no ability reaches you.
    /// The mark does not end at home or at any range: only expiry, a kill, or the target leaving play ends it.
    /// </summary>
    [RequireComponent(typeof(ChickenController))]
    [RequireComponent(typeof(NetworkObject))]
    public sealed class AssassinExecute : NetworkBehaviour
    {
        private const string Source = "AssassinExecute";

        // Today's numbers: the field defaults of MarkKillAbilitySO, and the fallback if no MarkKill asset is registered.
        // The arm IS a gameplay beat (Maestro 2026-11-04): with a 3 s arm in a 5 s window (Maestro 2026-11-23: was 4) the kill is only possible in the
        // last ~2 s of the mark, so the victim has 3 s to run, hide or spend a cooldown, and the Assassin has to time his stun
        // to still be running at the arm. It also stays above ExecuteRules.MaxLatencySeconds, the floor that lets the victim's
        // authority see the replicated mark before a Kill can reach it.
        public const float ArmDuration = 3.0f;
        public const float WindowDuration = 5.0f;
        // 8 -> 6.2 m (Maestro 2026-11-05): the Stun's reach grew 3.6 -> 5.4 m (+1.8), so the kill range gave the 1.8 m back
        // and stun reach + kill range stays at its Ambush-era total (3.6 + 8 = 5.4 + 6.2 = 11.6 m).
        public const float DefaultKillRange = 6.2f;
        public const float FailCooldown = 4.0f;
        public const float SuccessCooldown = 8.0f;
        /// <summary>Fallback for <see cref="RemovalSeconds"/> (no MarkKill asset registered); equals the asset.</summary>
        public const float DefaultRemovalSeconds = 3.0f;
        /// <summary>Fallback for <see cref="LeaderPickWeight"/> (no MarkKill asset registered); equals the asset.</summary>
        public const float DefaultLeaderPickWeight = 2f;

        [Networked] public NetworkBehaviourId MarkedTarget { get; private set; }
        [Networked] public TickTimer ArmTimer { get; private set; }
        [Networked] public TickTimer WindowTimer { get; private set; }
        [Networked] public bool KillReady { get; private set; }

        /// <summary>The slot holding Death Mark (kit position 0 today), for the cooldowns only this behaviour decides.</summary>
        private int SlotIndex
        {
            get
            {
                if (_abilities != null)
                    for (int i = 0; i < AbilityController.SlotCount; i++)
                        if (_abilities.GetSlot(i).Is(AbilityJob.DeathMark)) return i;
                return 0;
            }
        }

        // The one MarkKill asset, read through the registry so every peer has it: a proxy needs the same numbers for the
        // receiver-side bounds (ExecuteRules, CW-230), and a bound must not hang on a loadout its owner replicates.
        private MarkKillAbilitySO _tuning;

        /// <summary>Tuned reach of the Kill press (<c>MarkKill.asset</c>).</summary>
        public float KillRange => _tuning != null ? _tuning.KillRange : DefaultKillRange;
        /// <summary>Tuned life of a mark (<c>MarkKill.asset</c>).</summary>
        public float WindowSeconds => _tuning != null ? _tuning.WindowSeconds : WindowDuration;
        /// <summary>Tuned time an executed chicken is out before it respawns at its base (<c>MarkKill.asset</c>). The only
        /// duration Press sends, and the bound the victim's authority judges the claim by.</summary>
        public float RemovalSeconds => _tuning != null ? _tuning.RemovalSeconds : DefaultRemovalSeconds;
        /// <summary>Tuned arm time of a mark (<c>MarkKill.asset</c>): the Death Mark draw never outlasts it.</summary>
        public float ArmSeconds => _tuning != null ? _tuning.ArmSeconds : ArmDuration;
        /// <summary>Tuned pull of the mark toward the rival with the most banked food (<c>MarkKill.asset</c>; 1 = no pull).</summary>
        public float LeaderPickWeight => _tuning != null ? _tuning.LeaderPickWeight : DefaultLeaderPickWeight;
        private float FailSeconds => _tuning != null ? _tuning.FailCooldownSeconds : FailCooldown;
        private float SuccessSeconds => _tuning != null ? _tuning.SuccessCooldownSeconds : SuccessCooldown;

        // Authority-local: the mark a Kill press ended, kept so a shell refund can restore it (no networked field).
        private NetworkBehaviourId _pressedTarget;
        private TickTimer _pressedWindow, _pressedArm;
        private bool _pressedHadLast;
        private NetworkBehaviourId _pressedLastMark;

        // Authority-local, telemetry only: the victim had a Peck cast running when the Kill was pressed.
        private bool _killedWhilePecking;

        // Authority-local: the "Mark armed" line was written for the live mark.
        private bool _armLogged;

        // Authority-local: who the last mark was (never picked twice running) and the pick's scratch list.
        private bool _hasLastMark;
        private NetworkBehaviourId _lastMark;
        private readonly System.Collections.Generic.List<NetworkBehaviourId> _candidates =
            new System.Collections.Generic.List<NetworkBehaviourId>(4);
        private readonly System.Collections.Generic.List<float> _weights = new System.Collections.Generic.List<float>(4);
        private readonly System.Collections.Generic.List<float> _nears = new System.Collections.Generic.List<float>(4);
        private readonly System.Collections.Generic.List<float> _rolls = new System.Collections.Generic.List<float>(4);
        private readonly System.Collections.Generic.List<float> _leaderWeights = new System.Collections.Generic.List<float>(4);
        // Most food banked by any rival in the match (including one the pick leaves out), set by GatherMarkCandidates.
        private float _bestBanked;

        /// <summary>
        /// Flat food this execute pays on top of the victim's cargo. The same whoever the victim is (Maestro D7b): the leader
        /// is favoured by the mark's pick (<see cref="MarkPickRules"/>), not by the payout.
        /// </summary>
        private float ResolveExecuteBounty()
        {
            var config = GameManager.Instance != null ? GameManager.Instance.Config : null;
            return config != null ? config.ExecuteBounty : 0f;
        }

        /// <summary>
        /// The execute bounty, on this Assassin's authority once the victim's authority reported the kill. Every other Assassin
        /// income route - Snatch, Sneaky Steal, the cargo transfer - needs the victim to be carrying, so without this an execute
        /// on an empty-handed rival pays nothing and the class can be starved out early. Paid into the ordinary cargo, into the room the
        /// victim's cargo left (Maestro, 2026-11-24: no capacity-free store, a big beak is the Fatty's identity); what does not fit is
        /// not gained. Never onto the ground, so a bystander cannot vulture it.
        /// </summary>
        public void PayExecuteBounty(ChickenController victim)
        {
            if (_cargo == null) return;
            float bounty = ResolveExecuteBounty();
            float gained = _cargo.CreditExecuteBounty(bounty);
            _cargo.TakeExecuteLootForTelemetry(victim.Id, out float drained, out float lootGained);
            _log?.Info(MatchTelemetry.Source, MatchTelemetry.Kill(MatchTelemetry.Tick(Runner), MatchTelemetry.Seat(_controller), MatchTelemetry.Seat(victim),
                bounty, drained, lootGained + gained, _killedWhilePecking));
            if (bounty <= 0f) return;
            _log?.Info(Source, $"Kill Executed! +{gained:0.#} of the {bounty:0.#} execute bounty into the cargo for {victim.name} ({bounty - gained:0.#} did not fit).");
        }

        private ChickenController _controller;
        private ChickenCombat _combat;
        private ChickenCargo _cargo;
        private AbilityController _abilities;
        private ChickenMatchStats _stats;
        private ILogService _log;
        private AbilityRegistrySO _abilityRegistry;

        [Inject]
        public void Construct(ILogService log, AbilityRegistrySO abilityRegistry)
        {
            _log = log;
            _abilityRegistry = abilityRegistry;
        }

        public override void Spawned()
        {
            SelfInject.Ensure(this, _log != null);

            _controller = GetComponent<ChickenController>();
            _combat = GetComponent<ChickenCombat>();
            _cargo = GetComponent<ChickenCargo>();
            _abilities = GetComponent<AbilityController>();
            _stats = GetComponent<ChickenMatchStats>();

            foreach (var a in _abilityRegistry != null ? _abilityRegistry.ActiveAbilities : System.Linq.Enumerable.Empty<AbilityBaseSO>())
                if (a is MarkKillAbilitySO mark) { _tuning = mark; break; }
            if (_tuning == null)
                _log?.Error(Source, $"{name}: no MarkKill asset in AbilityRegistrySO, so the execute runs on its built-in " +
                    "numbers and ignores any tuning. Register MarkKill.asset.");
        }

        /// <summary>Press triggered by the Mark/Kill ability button slot: the mark, or the Kill once a mark is up.</summary>
        public bool Press()
        {
            if (!HasStateAuthority) return false;
            if (_controller == null || !ControlRules.CanCast(_controller.CurrentControlState)) return false;

            if (MarkedTarget == NetworkBehaviourId.None)
            {
                // ---- Phase 1: Mark ------------------------------------------------
                // Decided here, once, by the Assassin's authority; every peer reads the replicated MarkedTarget.
                GatherMarkCandidates();
                int pick = PickWeighted();
                if (pick < 0 || !Runner.TryFindBehaviour(_candidates[pick], out ChickenController chosen))
                {
                    _log?.Verbose(Source, "Press: no rival to mark.");
                    return false;
                }

                MarkedTarget = chosen.Id;
                ArmTimer = TickTimer.CreateFromSeconds(Runner, ArmSeconds);
                WindowTimer = TickTimer.CreateFromSeconds(Runner, WindowSeconds);
                KillReady = false;
                // The press just charged this slot's full cooldown (TryActivate sets it before OnActivate), and the Kill press
                // comes while it would still run. The slot is free while a mark runs (IsUsable gates it on CanKillNow); the
                // outcome then sets the real cooldown.
                if (_abilities != null) _abilities.TriggerCooldown(SlotIndex, 0f);
                _log?.Info(Source, $"Marked target {chosen.name} (window {WindowSeconds:0.0}s, arm {ArmSeconds:0.0}s).");
                return true;
            }
            else
            {
                // ---- Phase 2: Kill Execute ----------------------------------------
                if (!CanKillNow)
                {
                    _log?.Info(Source, $"Kill refused: {DescribeKillState()}.");
                    return false;
                }

                // Without these siblings there is no kill-credit id to hand out and no cargo to
                // pay into, so say so rather than executing for free.
                if (_cargo == null || _combat == null)
                {
                    _log?.Error(Source, $"{name}: cannot execute - sibling behaviours missing " +
                        $"(ChickenCargo={_cargo != null}, ChickenCombat={_combat != null}). Check the " +
                        "Chicken prefab still carries both alongside AssassinExecute.");
                    EndMark();
                    return false;
                }

                if (Runner.TryFindBehaviour(MarkedTarget, out ChickenController target))
                {
                    // Nothing is paid until the victim is a complete, live chicken: the bounty
                    // below is unconditional once reached, and ExecuteRemoval early-returns on
                    // an already-removed victim, so going ahead would pay for a corpse. The
                    // IsRemoved read is a proxy view here (advisory); ExecuteRemoval's own guard
                    // on the victim's authority stays the real defence.
                    if (target.Cargo == null || target.Combat == null || target.Combat.IsRemoved)
                    {
                        _log?.Info(Source, $"Execute aborted: {target.name} is not an executable " +
                            $"target (Cargo={target.Cargo != null}, Combat={target.Combat != null}, " +
                            $"alreadyRemoved={target.Combat != null && target.Combat.IsRemoved}).");
                        EndMark();
                        return false;
                    }

                    // A steal-proof target (Egg Shell / Turtle Mode) keeps its cargo; the execute
                    // itself, the removal and the bounty below are unchanged.
                    //
                    // The looted cargo is NOT credited here. The victim's authority drains it and
                    // reports the amount it actually took back through
                    // ChickenCargo.RPC_CreditExecuteLoot, so food the victim banked while stunned
                    // on its own doorstep is never paid twice. The expectation is recorded first
                    // because on a shared authority (solo, bots) both RPCs run synchronously
                    // inside this call. RPC_TransferAllToExecutor takes THIS behaviour's Id on
                    // purpose: its receiver resolves an AssassinExecute and checks the mark.
                    bool takesCargo = StealRules.CanStealFrom(target);
                    if (takesCargo)
                    {
                        // Progression hears of this steal when the loot lands, not here: the victim's
                        // authority may still refuse the transfer, so ChickenCargo.RPC_CreditExecuteLoot
                        // announces what the assassin's cargo actually received (never the bounty).
                        _cargo.ExpectExecuteLoot(target);
                        target.Cargo.RPC_TransferAllToExecutor(Id);
                    }

                    // The victim's authority reports the kill back through RPC_CreditKill, which
                    // only pays an execute recorded here (CW-230). Recorded BEFORE the removal for
                    // the same shared-authority reason as ExpectExecuteLoot above.
                    if (_stats != null) _stats.ExpectKillCredit(target);
                    else _log?.Error(Source, $"{name}: no ChickenMatchStats sibling - this execute scores no kill.");

                    // RPC, not a direct call: the victim is usually owned by another peer, and
                    // ExecuteRemoval is authority-local. The id is the sibling ChickenCombat's,
                    // because CreditKillToAttacker resolves a ChickenCombat - passing this
                    // behaviour's own Id (CW-050) meant no execute ever scored a kill. Sent while
                    // MarkedTarget still names the victim: the receiver checks the mark (CW-230).
                    var victimAbilities = target.Abilities;
                    int victimPeck = victimAbilities != null ? victimAbilities.FindPeckSlot() : AbilityController.InvalidSlot;
                    _killedWhilePecking = victimPeck != AbilityController.InvalidSlot && victimAbilities.IsSlotActive(victimPeck);
                    target.Combat.RPC_ExecuteRemoval(_combat.Id, RemovalSeconds);

                    // The execute bounty follows the kill report (PayExecuteBounty), so a removal the victim's
                    // authority refuses leaves nothing half-applied.
                    _log?.Info(Source, $"Kill pressed on {target.name} at {MarkAgeSeconds:0.00} s into the mark " +
                        $"(arm {ArmSeconds:0.0}, window {WindowSeconds:0.0}), target {target.CurrentControlState} " +
                        $"({target.StunRemaining:0.00} s left), cargo transfer {(takesCargo ? "requested" : "skipped: steal-proof")}.");
                    _pressedTarget = MarkedTarget;
                    _pressedWindow = WindowTimer;
                    _pressedArm = ArmTimer;
                    _pressedHadLast = _hasLastMark;
                    _pressedLastMark = _lastMark;
                    EndMark();

                    if (_abilities != null)
                    {
                        _abilities.TriggerCooldown(SlotIndex, SuccessSeconds);
                    }
                    return true;
                }

                EndMark();
                return false;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (MarkedTarget == NetworkBehaviourId.None) return;

            if (!Runner.TryFindBehaviour(MarkedTarget, out ChickenController target)
                || target.Combat == null || target.Combat.IsRemoved)
            {
                _log?.Info(Source, "Mark fizzled: target lost or removed.");
                FizzleMark();
                return;
            }

            bool armed = ArmTimer.Expired(Runner);
            if (armed && !_armLogged)
            {
                _armLogged = true;
                _log?.Info(Source, $"Mark armed: kill live on {target.name} for {(WindowTimer.RemainingTime(Runner) ?? 0f):0.0} s " +
                    $"(target {target.CurrentControlState}, {target.StunRemaining:0.00} s of stun left).");
            }

            // Qualified only while the target is stunned, right now: the kill needs the stun, not its memory. Never a shelled one.
            bool qualified = ExecuteRules.KillQualifies(armed, target.CurrentControlState == ControlState.Stunned, target.IsStealProof);
            if (qualified != KillReady)
            {
                KillReady = qualified;
                if (qualified) _log?.Info(Source, $"Target {target.name} qualified for Kill execute!");
            }

            // Window expiry check
            if (WindowTimer.Expired(Runner))
            {
                _log?.Info(Source, "Mark expired: window lapsed.");
                FizzleMark();
            }
        }

        /// <summary>
        /// Would a Kill press land now? The arm is over and the target is stunned at this moment and not shelled
        /// (<see cref="ExecuteRules.KillQualifies"/>, asked fresh here: <see cref="KillReady"/> is last tick's answer and can be
        /// one tick stale against the target's control state), the Assassin able to cast, within <see cref="KillRange"/>, and no
        /// base wall between them. Read-only over replicated state, so the button, the HUD and the press agree on every peer.
        /// </summary>
        public bool CanKillNow
        {
            get
            {
                if (Object == null || !Object.IsValid || MarkedTarget == NetworkBehaviourId.None) return false;
                if (_controller == null || !ControlRules.CanCast(_controller.CurrentControlState)) return false;
                if (!Runner.TryFindBehaviour(MarkedTarget, out ChickenController target)) return false;
                if (!ExecuteRules.KillQualifies(ArmTimer.Expired(Runner), target.CurrentControlState == ControlState.Stunned,
                        target.IsStealProof)) return false;
                Vector3 me = transform.position, it = target.transform.position;
                return Planar.Distance(me, it) <= KillRange && !PlayerBase.WallBetween(me, it);
            }
        }

        /// <summary>Seconds since the live mark was placed (0 with none), from the replicated window timer.</summary>
        public float MarkAgeSeconds =>
            MarkedTarget == NetworkBehaviourId.None || Runner == null ? 0f
                : Mathf.Max(0f, WindowSeconds - (WindowTimer.RemainingTime(Runner) ?? 0f));

        /// <summary>Seconds until the live mark arms (0 once armed or with no mark), from the replicated arm timer.</summary>
        public float ArmRemaining =>
            MarkedTarget == NetworkBehaviourId.None || Runner == null ? 0f : Mathf.Max(0f, ArmTimer.RemainingTime(Runner) ?? 0f);

        /// <summary>Why a Kill press would not land now, for the refusal log line.</summary>
        private string DescribeKillState()
        {
            if (!Runner.TryFindBehaviour(MarkedTarget, out ChickenController target)) return "the mark's target does not resolve";
            Vector3 me = transform.position, it = target.transform.position;
            return $"{target.name} at {MarkAgeSeconds:0.00} s into the mark (arm {ArmSeconds:0.0}, window {WindowSeconds:0.0}, " +
                   $"armed={ArmTimer.Expired(Runner)}), target {target.CurrentControlState} ({target.StunRemaining:0.00} s of stun left), " +
                   $"shelled={!ExecuteRules.CanBeExecuted(target.IsStealProof)}, {Planar.Distance(me, it):0.0} m (range {KillRange:0.0}), " +
                   $"walled={PlayerBase.WallBetween(me, it)}, self can cast={_controller != null && ControlRules.CanCast(_controller.CurrentControlState)}";
        }

        /// <summary>
        /// The victim's authority says this chicken's Kill landed on a shell (raised inside one round trip of the press):
        /// nothing was removed, credited or paid. Refund: the Kill's cooldown is lifted, and the mark it ended comes back with
        /// its own timer if it still has time and no new mark replaced it. Receiver-validated like the steal refund: the
        /// sender must speak for the victim, and a Kill on it must be pending here (consumed once), so it cannot be forged.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_RefundShelledKill(NetworkBehaviourId victimId, RpcInfo info = default)
        {
            if (Runner == null || !Runner.TryFindBehaviour(victimId, out ChickenController victim) || victim == null ||
                victim.Object == null || !victim.Object.IsValid)
            {
                _log?.Warn(Source, $"{name}: rejected RPC_RefundShelledKill - no live chicken resolves from {victimId}.");
                return;
            }
            bool attributable = victim != _controller && RpcClaim.SenderSpeaksFor(victim, info);
            if (!attributable || _stats == null || !_stats.TryCancelKillCredit(victimId))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_RefundShelledKill from {info.Source} - " +
                    (attributable ? $"no pending Kill on {victim.name}." : $"{victim.name} is not a victim it speaks for."));
                return;
            }

            if (_abilities != null) _abilities.TriggerCooldown(SlotIndex, 0f);
            bool restored = ExecuteRules.ShouldRestoreShelledMark(MarkedTarget == NetworkBehaviourId.None,
                _pressedTarget == victimId, !_pressedWindow.ExpiredOrNotRunning(Runner));
            if (restored)
            {
                MarkedTarget = _pressedTarget;
                ArmTimer = _pressedArm;
                WindowTimer = _pressedWindow;
                KillReady = false;
                _hasLastMark = _pressedHadLast;
                _lastMark = _pressedLastMark;
            }
            _log?.Info(Source, $"Kill on {victim.name} met a shell: refunded" + (restored ? ", mark restored." : " (mark not restored)."));
        }

        /// <summary>Is there a rival a press would mark? Authority-local history, so a proxy only counts rivals (fails open).</summary>
        public bool HasMarkCandidate
        {
            get
            {
                if (Object == null || !Object.IsValid) return false;
                GatherMarkCandidates();
                return _candidates.Count > 0;
            }
        }

        /// <summary>
        /// The weighted random pick over the gathered candidates (<see cref="MarkPickRules.PickWeighted"/>): one roll each from
        /// this authority's RNG, weighted by the planar distance to the candidate's own base (<c>w</c>) and to this Assassin
        /// (<c>n</c>), both against <see cref="PlayerBase.BaseSpan"/>, and by <see cref="LeaderPickWeight"/> for the rival(s) with the
        /// most banked food (<c>l</c>). Logs every candidate's w, n, l and score at Debug. -1 when
        /// there is nobody.
        /// </summary>
        private int PickWeighted()
        {
            _weights.Clear();
            _nears.Clear();
            _rolls.Clear();
            _leaderWeights.Clear();
            float leaderPull = LeaderPickWeight;
            float span = PlayerBase.BaseSpan();
            if (span <= 0f && _candidates.Count > 0)
                _log?.Warn(Source, $"{name}: no base data to weigh the mark by, so the pick is uniform (bases live: {PlayerBase.ActiveBases.Count}).");
            Vector3 me = transform.position;
            for (int i = 0; i < _candidates.Count; i++)
            {
                float w = 1f, a = 1f, banked = 0f;
                if (Runner.TryFindBehaviour(_candidates[i], out ChickenController c))
                {
                    banked = BankedFood(c.HomeCornerIndex);
                    if (span > 0f)
                    {
                        Vector3 at = c.transform.position;
                        a = MarkPickRules.AssassinFraction(Planar.Distance(me, at), span);
                        if (PlayerBase.TryGetBaseCentre(c.HomeCornerIndex, out Vector2 home))
                            w = MarkPickRules.HomeFraction(Vector2.Distance(new Vector2(at.x, at.z), home), span);
                    }
                }
                _weights.Add(w);
                _nears.Add(a);
                _leaderWeights.Add(MarkPickRules.LeaderWeight(banked, _bestBanked, leaderPull));
                _rolls.Add(Random.value);
            }
            int pick = MarkPickRules.PickWeighted(_weights, _nears, _leaderWeights, _rolls, Random.value);
            if (_log != null && _log.IsEnabled(LogLevel.Debug))
            {
                var sb = new System.Text.StringBuilder("Mark pick:");
                for (int i = 0; i < _candidates.Count; i++)
                {
                    string who = Runner.TryFindBehaviour(_candidates[i], out ChickenController c) ? c.name : _candidates[i].ToString();
                    sb.Append($" {who} w={_weights[i]:0.00} n={_nears[i]:0.00} " +
                              $"l={_leaderWeights[i]:0.0} score={MarkPickRules.Score(_rolls[i], _weights[i], _nears[i], _leaderWeights[i]):0.000};");
                }
                _log.Debug(Source, sb.Append(pick >= 0 ? $" -> #{pick}" : " -> nobody").ToString());
            }
            return pick;
        }

        /// <summary>Living, non-decoy rivals, anywhere; the last mark filtered out by <see cref="MarkPickRules"/>.</summary>
        private void GatherMarkCandidates()
        {
            _candidates.Clear();
            _bestBanked = 0f;
            int ownCorner = _controller != null ? _controller.HomeCornerIndex : -1;
            int rivals = 0;
            var all = ChickenController.ActiveControllers;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == _controller || c.Object == null || !c.Object.IsValid || c.IsDecoy) continue;
                if (ownCorner >= 0 && c.HomeCornerIndex == ownCorner) continue;   // same corner: an ally
                rivals++;
                float banked = BankedFood(c.HomeCornerIndex);
                if (banked > _bestBanked) _bestBanked = banked;
                if (c.Combat != null && c.Combat.IsRemoved) continue;
                _candidates.Add(c.Id);
            }
            MarkPickRules.Filter(_candidates, _hasLastMark, _lastMark, rivals);
        }

        /// <summary>Food banked at the base of <paramref name="corner"/>, 0 when it has none (or no base is live).</summary>
        internal static float BankedFood(int corner)
        {
            var bases = PlayerBase.ActiveBases;
            for (int i = 0; i < bases.Count; i++)
                if (bases[i] != null && bases[i].CornerIndex == corner) return bases[i].FoodTotal;
            return 0f;
        }

        /// <summary>
        /// Round reset (PLAY AGAIN, via <c>ChickenController.RPC_ResetControlStates</c> on this chicken's state
        /// authority): drops a live mark WITHOUT the fail cooldown. CW-231: a mark placed in the last ~1 s of a round
        /// outlived the end screen; the reset teleport then put the target 30-56 m away, the next tick fizzled the mark
        /// on range and <see cref="FizzleMark"/> re-armed a 5 s cooldown AFTER <c>EndAllForReset</c> had cleared every
        /// slot, so the Assassin opened the new round with ~3.8 s left on Death Mark.
        /// </summary>
        /// <summary>This chicken was executed: a mark it holds ends with it (recorded as the last mark, no cooldown change:
        /// cooldowns keep running while it is out). Authority only.</summary>
        public void DropMarkForRemoval()
        {
            if (!HasStateAuthority || MarkedTarget == NetworkBehaviourId.None) return;
            EndMark();
        }

        public void ResetForNewRound()
        {
            if (!HasStateAuthority) return;
            ResetMark();
            _hasLastMark = false;
        }

        private void FizzleMark()
        {
            EndMark();
            if (_abilities != null)
            {
                _abilities.TriggerCooldown(SlotIndex, FailSeconds);
            }
        }

        /// <summary>A mark ended, paid or failed: its target is the one the next press cannot pick. The round reset does not come through here.</summary>
        private void EndMark()
        {
            _lastMark = MarkedTarget;
            _hasLastMark = true;
            ResetMark();
        }

        private void ResetMark()
        {
            _armLogged = false;
            MarkedTarget = NetworkBehaviourId.None;
            ArmTimer = TickTimer.None;
            WindowTimer = TickTimer.None;
            KillReady = false;
        }
    }
}
