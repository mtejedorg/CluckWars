using System;
using System.Collections.Generic;
using UnityEngine;

namespace CluckWars.Diagnostics
{
    /// <summary>One chicken as the round invariants see it (plain data, any peer).</summary>
    public struct InvariantChicken
    {
        public string Id;
        public int Home;
        public Vector2 Position;
        public float Cargo;
        /// <summary>Longest cooldown left over from the last round over its ability slots (s): see
        /// <see cref="RoundInvariants.CooldownLeftover"/>.</summary>
        public float MaxCooldown;
        /// <summary>Any control state other than Free (slowed, rooted, stunned).</summary>
        public bool ControlActive;
        public int ActiveSlots;
        public bool IsBot;
    }

    /// <summary>A violated invariant: <c>Invariant FAIL &lt;name&gt; expected=.. actual=.. who=..</c>.</summary>
    public readonly struct InvariantFailure
    {
        public readonly string Name, Expected, Actual, Who;

        public InvariantFailure(string name, string expected, string actual, string who)
        {
            Name = name; Expected = expected; Actual = actual; Who = who;
        }

        public string Line() => "Invariant FAIL " + Name + " expected=" + Expected + " actual=" + Actual + " who=" + Who;
    }

    /// <summary>
    /// What must hold when a round starts and ends, as pure rules over plain data so EditMode tests pin them; the
    /// in-game <c>InvariantProbe</c> feeds them and logs every failure. Read-only: nothing here touches the game.
    /// </summary>
    public static class RoundInvariants
    {
        /// <summary>A chicken further than this from its home corner's spawn point at round start did not get reset.</summary>
        public const float SpawnToleranceMetres = 2.5f;
        public const float TimerToleranceSeconds = 0.75f;
        public const int ExpectedSoloBots = 3;

        /// <summary>
        /// The part of a slot's cooldown at round start that the round did not ask for: the whole remaining time, except for an
        /// ability that opens each round on a cooldown (<c>AbilityBaseSO.RoundStartCooldown</c>, Death Mark), whose slot must hold
        /// exactly that many seconds after GO (the intro still to run plus the cooldown); the distance from that is the leftover.
        /// </summary>
        public static float CooldownLeftover(float remaining, float roundStartCooldown, float introRemaining) =>
            roundStartCooldown > 0f ? Mathf.Abs(remaining - (introRemaining + roundStartCooldown)) : remaining;

        /// <summary>
        /// <see cref="CooldownLeftover"/> for a slot whose ability this peer cannot name: an empty slot (until audit A03
        /// replicated loadouts this was every remote slot, so a proxy did not know which one held Death Mark). The slot
        /// may hold nothing (0) or exactly the opening
        /// cooldown of any registered ability that has one (<paramref name="knownRoundStartCooldown"/>, the registry's
        /// largest); the leftover is the distance to the nearer of the two, so a stale cooldown is still reported.
        /// </summary>
        public static float CooldownLeftoverUnknownSlot(float remaining, float knownRoundStartCooldown, float introRemaining) =>
            knownRoundStartCooldown > 0f
                ? Mathf.Min(remaining, CooldownLeftover(remaining, knownRoundStartCooldown, introRemaining))
                : remaining;

        private static string F(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// Whether a round start is worth checking in this scene (BL-146). Every check in <see cref="CheckRoundStart"/> -
        /// home corner, cargo zero, the timer, the bot count - describes a match, and a live <c>PlayerBase</c> is what says
        /// one exists: <c>GameManager</c> resets four of them before the round goes Active, while the Ability Lab
        /// deliberately spawns none (<c>AbilityLabBootstrapper</c>: "no PlayerBase is ever spawned", which is what keeps
        /// its held match inert). A positive condition rather than a scene-name blacklist, so any future lab or harness
        /// without a match is covered without being named.
        /// </summary>
        public static bool RoundStartIsCheckable(int liveBaseCount) => liveBaseCount > 0;

        /// <summary>
        /// Round start (+0.5 s): every chicken near its home corner, no cargo, no cooldowns, no control state, no running
        /// ability; every base at 0; every pile at its authored amount; the match timer at the configured duration; 3 bots
        /// in solo and, in a shared session, at most the seats no human holds (CPU FILL; none when <paramref name="cpuFill"/> is false) with no two birds on one home corner; and nothing the last round placed is still alive (B10): no ability zone
        /// (<paramref name="zones"/>), no chicken with an aura on (<paramref name="auras"/>), no Doppelganger decoy
        /// (<paramref name="decoys"/>). The check runs during the intro, when nobody can cast, so any of these is a
        /// leftover. Returns how many checks were evaluated; failures are appended.
        /// </summary>
        public static int CheckRoundStart(IReadOnlyList<InvariantChicken> chickens, IReadOnlyList<Vector3> spawnPoints,
            IReadOnlyList<(int corner, float food)> bases, IReadOnlyList<(float amount, float initial)> piles,
            float timeRemaining, float configuredDuration, bool singleMode, List<InvariantFailure> fails,
            int zones = 0, int auras = 0, int decoys = 0, bool? cpuFill = null)
        {
            int n = 0, bots = 0;
            for (int i = 0; i < chickens.Count; i++)
            {
                var c = chickens[i];
                if (c.IsBot) bots++;
                n++;
                if (spawnPoints == null || c.Home < 0 || c.Home >= spawnPoints.Count)
                    fails.Add(new InvariantFailure("home-corner", "0.." + ((spawnPoints?.Count ?? 0) - 1), c.Home.ToString(), c.Id));
                else
                {
                    var s = spawnPoints[c.Home];
                    float d = Vector2.Distance(c.Position, new Vector2(s.x, s.z));
                    if (d > SpawnToleranceMetres)
                        fails.Add(new InvariantFailure("respawn", "<=" + F(SpawnToleranceMetres) + "m", F(d) + "m", c.Id));
                }
                n += 4;
                if (c.Cargo > 0.01f) fails.Add(new InvariantFailure("cargo-zero", "0", F(c.Cargo), c.Id));
                if (c.MaxCooldown > 0.05f) fails.Add(new InvariantFailure("cooldowns-zero", "0", F(c.MaxCooldown) + "s", c.Id));
                if (c.ControlActive) fails.Add(new InvariantFailure("control-free", "Free", "not Free", c.Id));
                if (c.ActiveSlots > 0) fails.Add(new InvariantFailure("no-active-ability", "0", c.ActiveSlots.ToString(), c.Id));
            }

            for (int i = 0; i < bases.Count; i++)
            {
                n++;
                if (bases[i].food > 0.01f)
                    fails.Add(new InvariantFailure("base-zero", "0", F(bases[i].food), "base" + bases[i].corner));
            }

            for (int i = 0; i < piles.Count; i++)
            {
                n++;
                if (Mathf.Abs(piles[i].amount - piles[i].initial) > 0.01f)
                    fails.Add(new InvariantFailure("pile-full", F(piles[i].initial), F(piles[i].amount), "pile" + i));
            }

            n++;
            if (Mathf.Abs(timeRemaining - configuredDuration) > TimerToleranceSeconds)
                fails.Add(new InvariantFailure("timer", F(configuredDuration) + "s", F(timeRemaining) + "s", "match"));

            n++;
            // Shared: CPU FILL may fill the corners no human took. Only the original host knows the flag (cpuFill); a
            // joiner passes null and gets the loose bound. CPU FILL off means no bot at all (BL-262).
            int humans = chickens.Count - bots;
            int maxBots = singleMode ? ExpectedSoloBots
                : cpuFill == false ? 0
                : Mathf.Max(0, CluckWars.Gameplay.CornerAssignment.Corners - humans);
            if (singleMode ? bots != ExpectedSoloBots : bots > maxBots)
                fails.Add(new InvariantFailure("bots", singleMode ? ExpectedSoloBots.ToString() : "0.." + maxBots, bots.ToString(), singleMode ? "solo" : "shared"));

            n++;
            var seenHome = new HashSet<int>();
            var dupHomes = new List<int>();
            for (int i = 0; i < chickens.Count; i++)
                if (chickens[i].Home >= 0 && !seenHome.Add(chickens[i].Home) && !dupHomes.Contains(chickens[i].Home)) dupHomes.Add(chickens[i].Home);
            if (dupHomes.Count > 0)
                fails.Add(new InvariantFailure("home-unique", "unique", string.Join(",", dupHomes), "world"));

            n += 3;
            if (zones > 0) fails.Add(new InvariantFailure("zones-zero", "0", zones.ToString(), "world"));
            if (auras > 0) fails.Add(new InvariantFailure("auras-zero", "0", auras.ToString(), "world"));
            if (decoys > 0) fails.Add(new InvariantFailure("decoys-zero", "0", decoys.ToString(), "world"));
            return n;
        }

        /// <summary>
        /// The <c> zn=.. au=.. dc=..</c> suffix the probe prints on every round-start <c>Invariant ok|FAIL</c> line (B10);
        /// merge.ps1's round-start leftover rule parses exactly this.
        /// </summary>
        public static string StartCounts(int zones, int auras, int decoys) =>
            " zn=" + zones + " au=" + auras + " dc=" + decoys;

        /// <summary>
        /// Round end: a named winner (corner >= 0) holds the most banked food (ties allowed); no winner means nobody leads
        /// alone. Returns the number of checks; failures are appended.
        /// </summary>
        public static int CheckRoundEnd(int winnerCorner, IReadOnlyList<(int corner, float food)> bases, List<InvariantFailure> fails)
        {
            float top = float.MinValue, winnerFood = float.NaN;
            int leaders = 0;
            for (int i = 0; i < bases.Count; i++)
            {
                if (bases[i].corner == winnerCorner) winnerFood = bases[i].food;
                if (bases[i].food > top + 0.01f) { top = bases[i].food; leaders = 1; }
                else if (Mathf.Abs(bases[i].food - top) <= 0.01f) leaders++;
            }
            if (bases.Count == 0) return 0;

            if (winnerCorner >= 0)
            {
                if (float.IsNaN(winnerFood))
                    fails.Add(new InvariantFailure("winner-has-base", "base" + winnerCorner, "none", "match"));
                else if (winnerFood < top - 0.01f)
                    fails.Add(new InvariantFailure("winner-leads", ">=" + F(top), F(winnerFood), "base" + winnerCorner));
            }
            else if (leaders == 1 && top > 0.01f)
                fails.Add(new InvariantFailure("winner-named", "a winner", "none while one base leads with " + F(top), "match"));
            return 1;
        }

        /// <summary>
        /// Order-independent hash of (object type, position quantised to 0.5 m): the sum of per-object FNV-1a hashes, so two
        /// peers that see the same objects in the same places print the same value whatever their list order.
        /// </summary>
        public static uint WorldHash(IEnumerable<(string type, Vector2 position)> objects, out int count)
        {
            uint sum = 0;
            count = 0;
            foreach (var (type, p) in objects)
            {
                count++;
                uint h = 2166136261u;
                h = Fnv(h, type ?? string.Empty);
                h = Fnv(h, Mathf.RoundToInt(p.x / 0.5f));
                h = Fnv(h, Mathf.RoundToInt(p.y / 0.5f));
                unchecked { sum += h; }
            }
            return sum;
        }

        /// <summary>One live <c>AbilityZone</c> as the World probe sees it (pure input of <see cref="SplitZones"/>).</summary>
        public struct WorldZone
        {
            /// <summary>Anchor == Caster (an Aura): its position is a chicken's, which peers see up to ~3 m apart.</summary>
            public bool CasterAnchored;
            public Vector2 Position;
            /// <summary>The owner chicken's <c>NetworkBehaviourId</c> raw value: the aura's identity on every peer.</summary>
            public uint OwnerRaw;
            public float Radius;
            public byte Effect;
            public byte Channels;
        }

        /// <summary>Radius bucket of the aura hash: 0.1 m, finer than any authored difference and coarser than float noise.</summary>
        public const float AuraRadiusBucket = 0.1f;

        /// <summary>
        /// Splits the live zones for the World line (WP3, B1): World-anchored zones go to <paramref name="statics"/>
        /// (hashed by position like every static object); Caster-anchored zones go to <paramref name="auras"/>, keyed by
        /// what is the same on every peer - owner id, radius bucket, effect, channels - and never by position, which
        /// follows a moving chicken (it would make the static hash differ on every heartbeat).
        /// </summary>
        public static void SplitZones(IEnumerable<WorldZone> zones, List<(string type, Vector2 position)> statics,
            List<(uint owner, int radiusBucket, byte effect, byte channels)> auras)
        {
            foreach (var z in zones)
            {
                if (z.CasterAnchored) auras.Add((z.OwnerRaw, Mathf.RoundToInt(z.Radius / AuraRadiusBucket), z.Effect, z.Channels));
                else statics.Add(("AbilityZone", z.Position));
            }
        }

        /// <summary>Order-independent hash of the Caster-anchored zones (owner, radius bucket, effect, channels): <c>auras=</c>.</summary>
        public static uint AuraHash(IEnumerable<(uint owner, int radiusBucket, byte effect, byte channels)> auras, out int count)
        {
            uint sum = 0;
            count = 0;
            foreach (var (owner, radius, effect, channels) in auras)
            {
                count++;
                uint h = 2166136261u;
                h = Fnv(h, "Aura");
                h = Fnv(h, unchecked((int)owner));
                h = Fnv(h, radius);
                h = Fnv(h, effect);
                h = Fnv(h, channels);
                unchecked { sum += h; }
            }
            return sum;
        }

        // ---- WP4: a REMOTE victim inside a Slow aura is slowed (state on every peer, the CW-217 lesson) ----------------

        /// <summary>One rival inside one Slow aura, as one peer saw it over the aura's life (<see cref="SampleAuraVictim"/>).</summary>
        public struct AuraVictimTally
        {
            /// <summary>Settled frames: the victim stood deep inside for at least <see cref="AuraSettleSeconds"/>.</summary>
            public int Deep;
            /// <summary>Of <see cref="Deep"/>, the frames whose replicated <c>ControlVfx</c> carried <c>Snared</c>.</summary>
            public int Snared;
            /// <summary>The victim is deep inside right now, since <see cref="RunStart"/> (local seconds).</summary>
            public bool InRun;
            public float RunStart;
            /// <summary>Settled frames excused as <see cref="AuraExcuse.SlowImmune"/>: counted, never judged.</summary>
            public int ImmuneSamples;
            /// <summary>Settled frames excused as <see cref="AuraExcuse.BaseWall"/>: counted, never judged.</summary>
            public int WalledSamples;

            /// <summary>Settled frames the slow was legitimately refused on, so they are no evidence either way.</summary>
            public int Excused => ImmuneSamples + WalledSamples;
        }

        /// <summary>
        /// Why a settled frame proves nothing about the aura. Each case mirrors a refusal that
        /// <c>ChickenController.CheckAbilityZoneSlow</c> actually makes, so the probe excuses exactly what the game
        /// refuses — never more (BL-145).
        /// </summary>
        public enum AuraExcuse
        {
            /// <summary>Nothing stopped the slow: this frame is evidence.</summary>
            None,
            /// <summary>The victim's slow-immunity window was open (Egg Shell's egg, the Shield's walk): the slow does not land.</summary>
            SlowImmune,
            /// <summary>A claimed base's wall stands between the aura's centre and the victim: the slow does not reach.</summary>
            BaseWall,
        }

        /// <summary>
        /// The exclusion rule (BL-145), pure. <paramref name="slowImmune"/> is the victim's <c>IsSlowImmune</c> — which
        /// already covers a full control-immunity window — and <paramref name="baseWallBetween"/> is
        /// <c>PlayerBase.WallBetween(auraCentre, victim)</c>. Both are read on the sampling peer from replicated state.
        /// </summary>
        /// <remarks>
        /// Resistances are deliberately NOT excused. Slippery weakens an ability slow to 1-(1-0.55)x0.6 = 0.73, still far
        /// below <c>ChickenController.SlowVfxFlagThreshold</c> (0.92), so a resisted victim must still read Snared;
        /// Featherfoot ignores only the pile and bump slows and never an aura. A probe that under-reports is worse than one
        /// that over-reports, so only an outright refusal in the production path belongs here.
        /// </remarks>
        public static AuraExcuse ExcuseAuraSlow(bool slowImmune, bool baseWallBetween) =>
            slowImmune ? AuraExcuse.SlowImmune : baseWallBetween ? AuraExcuse.BaseWall : AuraExcuse.None;

        /// <summary>
        /// "Deep inside": within this fraction of the radius. The observer sees the caster and the victim where IT
        /// interpolates them, and the victim's authority decides from its own view (peers differ by up to ~3 m at speed),
        /// so the rim is no evidence either way: 0.6 x 5.4 m leaves a 2.2 m margin.
        /// </summary>
        public const float AuraDeepFraction = 0.6f;

        /// <summary>
        /// A frame counts only after the victim has been deep inside continuously for this long on this peer: the zone's
        /// spawn has to reach the victim's authority, its next tick applies the slow, and the flag has to come back.
        /// </summary>
        public const float AuraSettleSeconds = 0.4f;

        /// <summary>Fewer settled frames than this is no verdict (the victim only brushed the aura).</summary>
        public const int AuraMinSamples = 8;

        /// <summary>A victim snared on fewer than this share of its settled frames was not slowed by the aura.</summary>
        public const float AuraMinSnaredShare = 0.5f;

        /// <summary>A Caster zone whose owner does not resolve on this peer for longer than this is orphaned (hostleave).</summary>
        public const float AuraOrphanSeconds = 1.5f;

        public enum AuraVerdict { TooFew, Ok, NotSnared }

        /// <summary>
        /// How far past the keep-out radius a chicken must be to count as inside a rival base. Its own authority clamps it after every
        /// tick, so anything this deep is a clamp that did not run (the render pose only interpolates between clamped ticks).
        /// </summary>
        public const float BaseIntrusionDepth = 0.15f;

        /// <summary>The wall may lag a tick or two in a real hit (a blink resolves in the tick it lands); longer is a broken wall.</summary>
        public const float BaseIntrusionSeconds = 0.25f;

        public static bool IsBaseIntrusion(float planarDistance, float keepOutRadius) =>
            keepOutRadius > 0f && planarDistance < keepOutRadius - BaseIntrusionDepth;

        public static bool IsDeepInsideAura(float planarDistance, float radius) => planarDistance <= radius * AuraDeepFraction;

        /// <summary>
        /// One frame of one victim: leaving the deep core ends the run; a frame counts once the run has settled. A settled
        /// frame the game itself refused the slow on (<paramref name="excuse"/>) is counted under that excuse and kept out
        /// of <see cref="AuraVictimTally.Deep"/>, so it neither passes nor fails the invariant — but it is still printed.
        /// </summary>
        public static AuraVictimTally SampleAuraVictim(AuraVictimTally t, bool deep, bool snared, AuraExcuse excuse, float now)
        {
            if (!deep) { t.InRun = false; return t; }
            if (!t.InRun) { t.InRun = true; t.RunStart = now; return t; }
            if (now - t.RunStart < AuraSettleSeconds) return t;
            // Still deep inside, so the run continues; only the evidence is set aside.
            if (excuse == AuraExcuse.SlowImmune) { t.ImmuneSamples++; return t; }
            if (excuse == AuraExcuse.BaseWall) { t.WalledSamples++; return t; }
            t.Deep++;
            if (snared) t.Snared++;
            return t;
        }

        public static AuraVerdict JudgeAuraVictim(in AuraVictimTally t)
        {
            if (t.Deep < AuraMinSamples) return AuraVerdict.TooFew;
            return t.Snared >= AuraMinSnaredShare * t.Deep ? AuraVerdict.Ok : AuraVerdict.NotSnared;
        }

        public static string VerdictName(AuraVerdict v) =>
            v == AuraVerdict.Ok ? "ok" : v == AuraVerdict.NotSnared ? "not-snared" : "too-few";

        /// <summary>
        /// The line merge.ps1 reads (<c>Invariant aura ...</c>, Info; a <c>not-snared</c> verdict is also logged as
        /// <c>Invariant FAIL aura-victim-snared</c>, Error). <paramref name="remote"/>: the victim's state authority is not
        /// the aura's, i.e. the victim's own peer had to see a zone another peer spawned (CW-217).
        /// </summary>
        /// <remarks>
        /// The excused counts are appended AFTER <c>round=</c> so merge.ps1's existing
        /// <c>deep= snared= verdict=</c> pattern keeps matching unchanged.
        /// </remarks>
        public static string AuraVictimLine(string owner, string victim, bool remote, in AuraVictimTally t, int round) =>
            "Invariant aura owner=" + owner + " victim=" + victim + " remote=" + (remote ? 1 : 0) + " deep=" + t.Deep +
            " snared=" + t.Snared + " verdict=" + VerdictName(JudgeAuraVictim(t)) + " round=" + round +
            " excused=" + t.Excused + " immune=" + t.ImmuneSamples + " wall=" + t.WalledSamples;

        private static uint Fnv(uint h, string s)
        {
            unchecked
            {
                for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619u; }
                h ^= '|'; h *= 16777619u;
            }
            return h;
        }

        private static uint Fnv(uint h, int v)
        {
            unchecked
            {
                for (int i = 0; i < 4; i++) { h ^= (uint)((v >> (8 * i)) & 0xFF); h *= 16777619u; }
            }
            return h;
        }
    }
}
