using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CluckWars.Gameplay;
using CluckWars.Installers;
using CluckWars.Progression;
using Fusion;
using NUnit.Framework;
using UnityEngine;
using Zenject;
using Assert = NUnit.Framework.Assert;
using LogLevel = CluckWars.Logging.LogLevel;
using Kind = CluckWars.Tests.RecordingMatchEventSink.Kind;

namespace CluckWars.Tests
{
    /// <summary>
    /// Slice 1 — the announcement sites. The round lifecycle (<see cref="RoundEdgeDetector"/>,
    /// <see cref="RoundAnnouncer"/>) and ranking (<see cref="RoundStandingsBuilder"/>) are plain C#
    /// and tested behaviourally. The per-tick emit sites live in <c>NetworkBehaviour</c>s whose
    /// <c>[Networked]</c> properties throw on an unspawned object, and EditMode has no runner, so
    /// those are pinned at source level instead — one assertion per site.
    /// </summary>
    public sealed class MatchEventSinkTests
    {
        private const string GameplayDir  = SourceScan.ScriptsRoot + "/Gameplay";
        private const string AbilitiesDir = SourceScan.ScriptsRoot + "/Abilities";

        private const string ChickenCargoPath      = GameplayDir + "/ChickenCargo.cs";
        private const string ChickenMatchStatsPath = GameplayDir + "/ChickenMatchStats.cs";
        private const string AbilityControllerPath = GameplayDir + "/AbilityController.cs";
        private const string GameManagerPath       = GameplayDir + "/GameManager.cs";
        private const string ChickenControllerPath = GameplayDir + "/ChickenController.cs";

        // ==== RoundEdgeDetector =========================================================

        private static RoundEdge[] Observe(params MatchState[] states)
        {
            var detector = new RoundEdgeDetector();
            return states.Select(detector.Observe).ToArray();
        }

        [Test]
        public void Edges_FirstObservationActive_IsStarted()
        {
            CollectionAssert.AreEqual(new[] { RoundEdge.Started }, Observe(MatchState.Active),
                "A peer that first sees an Active round (late join, or solo's instant start) must still announce it.");
        }

        [TestCase(MatchState.WaitingForPlayers)]
        [TestCase(MatchState.Ended)]
        public void Edges_FirstObservationNotActive_IsNone(MatchState first)
        {
            CollectionAssert.AreEqual(new[] { RoundEdge.None }, Observe(first));
        }

        [Test]
        public void Edges_LateJoinDuringEnded_StartsOnlyWhenTheNextRoundDoes()
        {
            CollectionAssert.AreEqual(
                new[] { RoundEdge.None, RoundEdge.Started, RoundEdge.Ended },
                Observe(MatchState.Ended, MatchState.Active, MatchState.Ended),
                "Joining during the results screen must not produce an Ended for a round this peer never saw start.");
        }

        [Test]
        public void Edges_RestartCycle_YieldsStartEndStartEnd()
        {
            CollectionAssert.AreEqual(
                new[] { RoundEdge.None, RoundEdge.Started, RoundEdge.Ended, RoundEdge.Started, RoundEdge.Ended },
                Observe(MatchState.WaitingForPlayers, MatchState.Active, MatchState.Ended, MatchState.Active, MatchState.Ended),
                "RestartMatch moves Ended → Active; every round must get its own Started and Ended.");
        }

        [Test]
        public void Edges_RepeatedStates_FireExactlyOncePerTransition()
        {
            CollectionAssert.AreEqual(
                new[] { RoundEdge.Started, RoundEdge.None, RoundEdge.None, RoundEdge.Ended, RoundEdge.None, RoundEdge.None },
                Observe(MatchState.Active, MatchState.Active, MatchState.Active, MatchState.Ended, MatchState.Ended, MatchState.Ended));
        }

        [Test]
        public void Edges_AbandonedRound_EmitsNoEnded()
        {
            CollectionAssert.AreEqual(
                new[] { RoundEdge.Started, RoundEdge.None, RoundEdge.None, RoundEdge.Started },
                Observe(MatchState.Active, MatchState.WaitingForPlayers, MatchState.Ended, MatchState.Active),
                "Active → WaitingForPlayers abandons the round: no Ended then, and none for the later Ended either.");
        }

        [Test]
        public void Edges_Reset_RestoresTheFirstObservationRule()
        {
            var detector = new RoundEdgeDetector();
            Assert.AreEqual(RoundEdge.Started, detector.Observe(MatchState.Active));
            Assert.AreEqual(RoundEdge.None, detector.Observe(MatchState.Active));

            detector.Reset();
            Assert.AreEqual(RoundEdge.Started, detector.Observe(MatchState.Active),
                "After Reset the next observation is a first observation again.");

            detector.Reset();
            Assert.AreEqual(RoundEdge.None, detector.Observe(MatchState.Ended),
                "After Reset an Ended first observation must not produce an Ended edge.");
        }

        /// <summary>
        /// Every sequence of up to six symbols over {WaitingForPlayers, Active, Ended, Reset}
        /// (5,460 sequences), checked against an independent oracle and against the invariant that
        /// no Ended edge is ever returned without a Started edge opening that round.
        /// </summary>
        [Test]
        public void Edges_Exhaustive_MatchTheOracle_AndNeverEndAnUnstartedRound()
        {
            const int Symbols = 4; // 0..2 = MatchState, 3 = Reset
            int sequences = 0;

            for (int length = 1; length <= 6; length++)
            {
                int total = (int)Math.Pow(Symbols, length);
                for (int code = 0; code < total; code++)
                {
                    var detector = new RoundEdgeDetector();
                    var trace = new List<string>();
                    bool observed = false, roundOpen = false;
                    var previous = MatchState.WaitingForPlayers;

                    int c = code;
                    for (int step = 0; step < length; step++, c /= Symbols)
                    {
                        int symbol = c % Symbols;
                        if (symbol == 3)
                        {
                            detector.Reset();
                            observed = false;
                            roundOpen = false;
                            trace.Add("Reset");
                            continue;
                        }

                        var state = (MatchState)symbol;
                        var edge = detector.Observe(state);
                        trace.Add($"{state}->{edge}");

                        RoundEdge expected;
                        if (!observed) expected = state == MatchState.Active ? RoundEdge.Started : RoundEdge.None;
                        else if (state == previous) expected = RoundEdge.None;
                        else if (state == MatchState.Active) expected = RoundEdge.Started;
                        else if (previous == MatchState.Active && state == MatchState.Ended) expected = RoundEdge.Ended;
                        else expected = RoundEdge.None;

                        Assert.AreEqual(expected, edge, "Sequence: " + string.Join(", ", trace));

                        if (edge == RoundEdge.Ended)
                            Assert.IsTrue(roundOpen, "Ended without a preceding Started. Sequence: " + string.Join(", ", trace));

                        if (edge == RoundEdge.Started) roundOpen = true;
                        else if (state != MatchState.Active) roundOpen = false;

                        observed = true;
                        previous = state;
                    }
                    sequences++;
                }
            }

            Assert.AreEqual(5460, sequences, "The exhaustive sweep did not cover every sequence.");
        }

        // ==== RoundStandingsBuilder =====================================================

        private static RoundStandings Build(params (int actorId, string roleKey, float total)[] results) =>
            RoundStandingsBuilder.Build(results.Select(r => (r.actorId, r.roleKey, r.total, (string)null, false, false)).ToArray());

        private static int[] Actors(RoundStandings s) => s.Entries.Select(e => e.ActorId).ToArray();
        private static int[] Placements(RoundStandings s) => s.Entries.Select(e => e.Placement).ToArray();

        [Test]
        public void Standings_SortByTotalDescending_WithStrictPlacements()
        {
            var s = Build((1, "a", 5f), (2, "b", 20f), (3, "c", 10f));
            CollectionAssert.AreEqual(new[] { 2, 3, 1 }, Actors(s));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, Placements(s));
        }

        [Test]
        public void Standings_TiesShareTheBetterPlacement()
        {
            var s = Build((1, "a", 10f), (2, "b", 10f), (3, "c", 5f));
            CollectionAssert.AreEqual(new[] { 1, 1, 3 }, Placements(s),
                "Competition ranking: 10, 10, 5 places 1, 1, 3 — the next placement skips the shared one.");
        }

        [Test]
        public void Standings_AllTied_AllPlaceFirst()
        {
            var s = Build((4, "a", 7f), (2, "b", 7f), (9, "c", 7f), (1, "d", 7f));
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1 }, Placements(s));
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 9 }, Actors(s), "Equal totals order by actor id ascending.");
        }

        [Test]
        public void Standings_ApproximatelyEqualTotals_AreATie_LikeEndOnTimerExpiry()
        {
            float nearlyTen = 10.000001f;
            Assert.AreNotEqual(10f, nearlyTen, "Precondition: the two totals must differ bit-for-bit.");
            Assert.IsTrue(Mathf.Approximately(10f, nearlyTen), "Precondition: Mathf.Approximately treats them as equal.");

            var s = Build((1, "a", 10f), (2, "b", nearlyTen), (3, "c", 9f));
            CollectionAssert.AreEqual(new[] { 2, 1, 3 }, Actors(s), "Sort order still uses the exact totals.");
            CollectionAssert.AreEqual(new[] { 1, 1, 3 }, Placements(s),
                "GameManager.EndOnTimerExpiry treats Mathf.Approximately totals as a tie; standings must agree.");

            var clearlyApart = Build((1, "a", 10f), (2, "b", 10.1f));
            CollectionAssert.AreEqual(new[] { 1, 2 }, Placements(clearlyApart));
        }

        [Test]
        public void Standings_AreIndependentOfInputOrder()
        {
            var input = new[] { (7, "w", 12f), (3, "x", 30f), (5, "y", 12f), (1, "z", 0f) };
            var reference = Build(input);

            foreach (var permutation in Permutations(input))
            {
                var s = Build(permutation.ToArray());
                CollectionAssert.AreEqual(Actors(reference), Actors(s), "Order depends on input order.");
                CollectionAssert.AreEqual(Placements(reference), Placements(s), "Placements depend on input order.");
            }

            CollectionAssert.AreEqual(new[] { 3, 5, 7, 1 }, Actors(reference));
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 4 }, Placements(reference));
        }

        [Test]
        public void Standings_CarryActorRoleAndTotalThrough()
        {
            var s = Build((42, "class.fatty", 17.5f), (-3, "class.speedy", 2.25f));
            Assert.AreEqual(2, s.Entries.Length);

            var fatty = s.Entries[0];
            Assert.AreEqual(42, fatty.ActorId);
            Assert.AreEqual("class.fatty", fatty.RoleKey);
            Assert.AreEqual(17.5f, fatty.ResourceTotal);
            Assert.AreEqual(1, fatty.Placement);

            var speedy = s.Entries[1];
            Assert.AreEqual(-3, speedy.ActorId, "An actor id that wrapped negative (unchecked uint→int) must pass through.");
            Assert.AreEqual("class.speedy", speedy.RoleKey);
            Assert.AreEqual(2.25f, speedy.ResourceTotal);
            Assert.AreEqual(2, speedy.Placement);
        }

        [Test]
        public void Standings_EmptyInput_GivesAnEmptyArrayNeverNull()
        {
            var s = Build();
            Assert.IsNotNull(s);
            Assert.IsNotNull(s.Entries, "Entries must never be null — JsonUtility and the tracker both read it.");
            Assert.AreEqual(0, s.Entries.Length);
        }

        [Test]
        public void Standings_SingleEntry_PlacesFirst()
        {
            var s = Build((5, "class.warrior", 0f));
            Assert.AreEqual(1, s.Entries.Length);
            Assert.AreEqual(1, s.Entries[0].Placement);
        }

        [Test]
        public void Standings_NullInput_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RoundStandingsBuilder.Build(null));
        }

        [Test]
        public void Standings_OrphanedBases_KeepTheirRows_RankedByTotal_InADeterministicOrder()
        {
            // Two claimed bases whose players left mid-round: both rows carry MatchActorId.None and
            // a null role. They still rank by what they banked, so every remaining actor's placement
            // counts them — and the output order must not depend on the input order.
            var s = Build((MatchActorId.None, null, 8f), (12, "class.warrior", 20f),
                          (MatchActorId.None, null, 8f), (13, "class.fatty", 3f));

            CollectionAssert.AreEqual(new[] { 12, MatchActorId.None, MatchActorId.None, 13 }, Actors(s));
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 4 }, Placements(s),
                "Orphaned rows rank by total like any other; the two equal ones share P2.");
            Assert.IsNull(s.Entries[1].RoleKey);
            Assert.IsNull(s.Entries[2].RoleKey);

            var reordered = Build((13, "class.fatty", 3f), (MatchActorId.None, null, 8f),
                                  (MatchActorId.None, null, 8f), (12, "class.warrior", 20f));
            CollectionAssert.AreEqual(Actors(s), Actors(reordered));
            CollectionAssert.AreEqual(Placements(s), Placements(reordered));
        }

        private static IEnumerable<List<T>> Permutations<T>(IList<T> items)
        {
            if (items.Count <= 1) { yield return items.ToList(); yield break; }
            for (int i = 0; i < items.Count; i++)
            {
                var rest = items.Where((_, j) => j != i).ToList();
                foreach (var tail in Permutations(rest))
                {
                    tail.Insert(0, items[i]);
                    yield return tail;
                }
            }
        }

        // ==== RoundAnnouncer =============================================================

        private sealed class FakeSnapshotSource : IRoundSnapshotSource
        {
            public RoundRuleset Ruleset = new RoundRuleset { ResourceTargetToWin = 40f, RoundDurationSeconds = 45f, MaxActors = 4 };
            public RoundStandings Standings = new RoundStandings { Entries = new RoundStandingEntry[0] };
            public int LocalActorId = 77;
            public int RulesetCalls;
            public int SnapshotCalls;
            public int BaseCount = 4;
            public Exception SnapshotThrows;

            public int ClaimedBaseCount() => BaseCount;

            public RoundRuleset CaptureRuleset() { RulesetCalls++; return Ruleset; }

            public (RoundStandings standings, int localActorId) CaptureEndSnapshot()
            {
                SnapshotCalls++;
                if (SnapshotThrows != null) throw SnapshotThrows;
                return (Standings, LocalActorId);
            }
        }

        // One second per frame on the unscaled clock, so a second consecutive Ended frame is already past the settle window.
        private static void Feed(RoundAnnouncer announcer, params (MatchState state, float timeRemaining)[] frames)
        {
            foreach (var (state, time) in frames) announcer.Tick(state, time, _clock++);
        }

        private static float _clock;

        [Test]
        public void Announcer_EmitsTheRulesetAtStart_AndAsksForItOnlyOnTheStartedEdge()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource();
            var announcer = new RoundAnnouncer(sink, source);

            Feed(announcer,
                (MatchState.WaitingForPlayers, 0f), (MatchState.WaitingForPlayers, 0f),
                (MatchState.Active, 45f), (MatchState.Active, 45f), (MatchState.Active, 44f));

            CollectionAssert.AreEqual(new[] { Kind.RoundStarted }, sink.Kinds);
            Assert.AreEqual(source.Ruleset, sink.Calls[0].Ruleset);
            Assert.AreEqual(1, source.RulesetCalls, "The ruleset provider must be called once, on the Started edge only.");
            Assert.AreEqual(0, source.SnapshotCalls, "The end snapshot must not be taken while the round is running.");
        }

        [Test]
        public void Announcer_Duration_IsRulesetDurationMinusTheLastActiveTimeRemaining()
        {
            var sink = new RecordingMatchEventSink();
            var announcer = new RoundAnnouncer(sink, new FakeSnapshotSource());

            // 45 held through the intro, then counting down; TimeRemaining reads 0 once Ended.
            Feed(announcer,
                (MatchState.Active, 45f), (MatchState.Active, 45f), (MatchState.Active, 30f),
                (MatchState.Active, 12.5f), (MatchState.Ended, 0f), (MatchState.Ended, 0f));

            var ended = sink.OfKind(Kind.RoundEnded).Single();
            Assert.AreEqual(45f - 12.5f, ended.DurationSeconds, 1e-4f,
                "Duration must come from the last TimeRemaining seen while Active, not the 0 read after Ended.");
        }

        [Test]
        public void Announcer_Duration_NeverNegative()
        {
            var sink = new RecordingMatchEventSink();
            var announcer = new RoundAnnouncer(sink, new FakeSnapshotSource());

            Feed(announcer, (MatchState.Active, 50f), (MatchState.Ended, 0f), (MatchState.Ended, 0f));

            Assert.AreEqual(0f, sink.OfKind(Kind.RoundEnded).Single().DurationSeconds);
        }

        [Test]
        public void Announcer_TakesTheEndSnapshotExactlyOnce_AfterTheSettleWindow_AndPassesItThrough()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource
            {
                Standings = new RoundStandings { Entries = new[] { new RoundStandingEntry { ActorId = 77, Placement = 1 } } },
                LocalActorId = 77,
            };
            var announcer = new RoundAnnouncer(sink, source);

            Feed(announcer, (MatchState.Active, 45f), (MatchState.Active, 20f));
            Assert.AreEqual(0, source.SnapshotCalls);

            Feed(announcer, (MatchState.Ended, 0f));
            Assert.AreEqual(0, source.SnapshotCalls, "The Ended edge only arms the end: a deposit settle may still be in flight.");
            Assert.IsEmpty(sink.OfKind(Kind.RoundEnded));

            Feed(announcer, (MatchState.Ended, 0f));
            Assert.AreEqual(1, source.SnapshotCalls, "The first frame past the settle window takes the snapshot.");

            Feed(announcer, (MatchState.Ended, 0f), (MatchState.Ended, 0f), (MatchState.Ended, 0f));
            Assert.AreEqual(1, source.SnapshotCalls,
                "The end snapshot must be taken once: RestartMatch zeroes the bases later in Ended.");

            var ended = sink.OfKind(Kind.RoundEnded).Single();
            Assert.AreSame(source.Standings, ended.Standings);
            Assert.AreEqual(77, ended.LocalActorId);
        }

        [Test]
        public void Announcer_Settle_NoEmitBeforeTheWindow_OneEmitAtIt()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource();
            var announcer = new RoundAnnouncer(sink, source);

            announcer.Tick(MatchState.Active, 45f, 10f);
            announcer.Tick(MatchState.Active, 12f, 20f);
            announcer.Tick(MatchState.Ended, 0f, 100f);
            announcer.Tick(MatchState.Ended, 0f, 100f + RoundAnnouncer.EndSettleSeconds - 0.01f);
            Assert.AreEqual(0, source.SnapshotCalls, "No emit before EndSettleSeconds have passed.");

            announcer.Tick(MatchState.Ended, 0f, 100f + RoundAnnouncer.EndSettleSeconds);
            announcer.Tick(MatchState.Ended, 0f, 102f);
            Assert.AreEqual(1, source.SnapshotCalls);
            var ended = sink.OfKind(Kind.RoundEnded).Single();
            Assert.AreEqual(45f - 12f, ended.DurationSeconds, 1e-4f, "Duration is the last Active value, unaffected by the wait.");
        }

        [Test]
        public void Announcer_Settle_StateLeavingEnded_EmitsEarly_BeforeTheNextStart()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource();
            var announcer = new RoundAnnouncer(sink, source);

            announcer.Tick(MatchState.Active, 45f, 10f);
            announcer.Tick(MatchState.Ended, 0f, 100f);
            announcer.Tick(MatchState.Active, 45f, 100.1f); // the next round, inside the window

            CollectionAssert.AreEqual(new[] { Kind.RoundStarted, Kind.RoundEnded, Kind.RoundStarted }, sink.Kinds,
                "A state that leaves Ended before the window closes emits the pending end first, then the new start.");
            Assert.AreEqual(1, source.SnapshotCalls);
        }

        [Test]
        public void Announcer_FlushPendingEnd_IsSkipped_WhenBasesDespawnedSinceTheEdge()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource { BaseCount = 4 };
            var announcer = new RoundAnnouncer(sink, source);

            announcer.Tick(MatchState.Active, 45f, 10f);
            announcer.Tick(MatchState.Ended, 0f, 100f);
            source.BaseCount = 2;   // teardown: the rivals' bases are already gone
            announcer.FlushPendingEnd();

            Assert.AreEqual(0, source.SnapshotCalls, "A short table must not be snapshotted.");
            Assert.AreEqual(0, sink.OfKind(Kind.RoundEnded).Count());

            announcer.Tick(MatchState.Ended, 0f, 105f);
            Assert.AreEqual(0, sink.OfKind(Kind.RoundEnded).Count(), "The dropped end is not re-armed.");
        }

        [Test]
        public void Announcer_AThrowingSnapshot_IsLoggedOnce_CountedAfter_AndNeverEscapesTheTick()
        {
            var sink = new RecordingMatchEventSink();
            var log = new RecordingLogService();
            var source = new FakeSnapshotSource { SnapshotThrows = new ArgumentOutOfRangeException("role", "no key for this role") };
            var announcer = new RoundAnnouncer(sink, source, log);

            for (int round = 0; round < 3; round++)
            {
                float t = 1000f * round;
                Assert.DoesNotThrow(() =>
                {
                    announcer.Tick(MatchState.Active, 45f, t + 10f);
                    announcer.Tick(MatchState.Ended, 0f, t + 100f);
                    announcer.Tick(MatchState.Ended, 0f, t + 100f + RoundAnnouncer.EndSettleSeconds);
                });
            }

            Assert.AreEqual(3, announcer.EndFailureCount);
            Assert.AreEqual(1, log.OfLevel(LogLevel.Error).Count(), "One Error for the first failure, the rest only counted.");
            Assert.AreEqual(0, sink.OfKind(Kind.RoundEnded).Count());
            Assert.AreEqual(3, sink.OfKind(Kind.RoundStarted).Count(), "The announcer keeps working after a failure.");
        }

        [Test]
        public void Announcer_FlushPendingEnd_Emits_WhenNoBaseWasLost()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource { BaseCount = 3 };
            var announcer = new RoundAnnouncer(sink, source);

            announcer.Tick(MatchState.Active, 45f, 10f);
            announcer.Tick(MatchState.Ended, 0f, 100f);
            announcer.FlushPendingEnd();

            Assert.AreEqual(1, sink.OfKind(Kind.RoundEnded).Count());
        }

        [TestCase(4, 4, true)]
        [TestCase(4, 5, true)]
        [TestCase(4, 3, false)]
        [TestCase(0, 0, true)]
        [TestCase(2, 0, false)]
        public void ShouldFlushAtTeardown_OnlyWhileNoBaseWasLost(int atEdge, int now, bool expected)
        {
            Assert.AreEqual(expected, RoundAnnouncer.ShouldFlushAtTeardown(atEdge, now));
        }

        [Test]
        public void Announcer_FlushPendingEnd_EmitsOnce_AndNeverTwice()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource();
            var announcer = new RoundAnnouncer(sink, source);

            announcer.FlushPendingEnd();
            Assert.AreEqual(0, source.SnapshotCalls, "Nothing pending: a flush is a no-op.");

            announcer.Tick(MatchState.Active, 45f, 10f);
            announcer.Tick(MatchState.Ended, 0f, 100f);
            announcer.FlushPendingEnd();
            announcer.FlushPendingEnd();
            announcer.Tick(MatchState.Ended, 0f, 105f);

            Assert.AreEqual(1, source.SnapshotCalls);
            Assert.AreEqual(1, sink.OfKind(Kind.RoundEnded).Count());
        }

        [Test]
        public void Announcer_RestartPath_YieldsTwoCompleteRounds()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource();
            var announcer = new RoundAnnouncer(sink, source);

            Feed(announcer,
                (MatchState.Active, 45f), (MatchState.Active, 5f), (MatchState.Ended, 0f), (MatchState.Ended, 0f),
                (MatchState.Active, 45f), (MatchState.Active, 40f), (MatchState.Active, 33f), (MatchState.Ended, 0f), (MatchState.Ended, 0f));

            CollectionAssert.AreEqual(
                new[] { Kind.RoundStarted, Kind.RoundEnded, Kind.RoundStarted, Kind.RoundEnded }, sink.Kinds);
            Assert.AreEqual(2, source.RulesetCalls);
            Assert.AreEqual(2, source.SnapshotCalls);

            var durations = sink.OfKind(Kind.RoundEnded).Select(c => c.DurationSeconds).ToArray();
            Assert.AreEqual(40f, durations[0], 1e-4f);
            Assert.AreEqual(12f, durations[1], 1e-4f, "The second round's duration must not inherit the first's.");
        }

        [Test]
        public void Announcer_LateJoin_AnnouncesTheRunningRound()
        {
            var sink = new RecordingMatchEventSink();
            var announcer = new RoundAnnouncer(sink, new FakeSnapshotSource());

            Feed(announcer, (MatchState.Active, 20f), (MatchState.Active, 10f), (MatchState.Ended, 0f), (MatchState.Ended, 0f));

            CollectionAssert.AreEqual(new[] { Kind.RoundStarted, Kind.RoundEnded }, sink.Kinds);
            Assert.AreEqual(35f, sink.OfKind(Kind.RoundEnded).Single().DurationSeconds, 1e-4f,
                "A late joiner reports the round's elapsed time, not how long it watched.");
        }

        [Test]
        public void Announcer_EmitsNothing_OutsideARound()
        {
            var sink = new RecordingMatchEventSink();
            var source = new FakeSnapshotSource();
            var announcer = new RoundAnnouncer(sink, source);

            Feed(announcer,
                (MatchState.WaitingForPlayers, 0f), (MatchState.WaitingForPlayers, 0f),
                (MatchState.Ended, 0f), (MatchState.Ended, 0f), (MatchState.WaitingForPlayers, 0f));

            Assert.IsEmpty(sink.Calls);
            Assert.AreEqual(0, source.RulesetCalls);
            Assert.AreEqual(0, source.SnapshotCalls);
        }

        [Test]
        public void Announcer_RejectsNullCollaborators()
        {
            Assert.Throws<ArgumentNullException>(() => new RoundAnnouncer(null, new FakeSnapshotSource()));
            Assert.Throws<ArgumentNullException>(() => new RoundAnnouncer(new RecordingMatchEventSink(), null));
        }

        // ==== RoundSnapshotSelector =========================================================

        [Test]
        public void Selector_OneRowPerClaimedBase_InBaseOrder()
        {
            var (rows, _) = RoundSnapshotSelector.Select(
                new[] { (2, 10f), (0, 5f), (1, 0f) },
                new[]
                {
                    (0, false, false, 100, "class.speedy", (string)null, false),
                    (1, false, true,  101, "class.warrior", (string)null, false),
                    (2, false, false, 102, "class.fatty", (string)null, false),
                    (3, false, false, 103, "class.assassin", (string)null, false), // corner 3 has no claimed base: no row
                }, NoWinner);

            CollectionAssert.AreEqual(
                new[] { (102, "class.fatty", 10f), (100, "class.speedy", 5f), (101, "class.warrior", 0f) },
                rows.Select(r => (r.actorId, r.roleKey, r.total)).ToArray(),
                "One row per claimed base, in base order, carrying that corner's actor, role and total.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Selector_ADecoyAtItsCastersCorner_NeverOwnsTheBase_NorIsLocal(bool decoyListedFirst)
        {
            var real  = (corner: 1, isDecoy: false, isLocal: true, actorId: 201, roleKey: "class.assassin", variantKey: "passive.thief", isAutomated: false);
            var decoy = (corner: 1, isDecoy: true,  isLocal: true, actorId: 202, roleKey: "class.assassin", variantKey: (string)null, isAutomated: false);
            var chickens = decoyListedFirst ? new[] { decoy, real } : new[] { real, decoy };

            var (rows, local) = RoundSnapshotSelector.Select(new[] { (1, 7f) }, chickens, NoWinner);

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(201, rows[0].actorId,
                "A Doppelganger decoy stands at its caster's corner; it must never be picked as the base's actor.");
            Assert.AreEqual(201, local,
                "A decoy shares its caster's input authority; the local actor is isLocal && !isDecoy.");
        }

        [Test]
        public void Selector_LocalActor_IsTheLocalNonDecoyChicken()
        {
            var (_, local) = RoundSnapshotSelector.Select(new[] { (0, 0f), (1, 0f) }, new[]
            {
                (corner: 0, isDecoy: true,  isLocal: true,  actorId: 301, roleKey: "class.assassin", variantKey: (string)null, isAutomated: false), // the human's decoy, listed first
                (corner: 1, isDecoy: false, isLocal: false, actorId: 302, roleKey: "class.speedy", variantKey: "passive.slippery", isAutomated: true), // a bot
                (corner: 0, isDecoy: false, isLocal: true,  actorId: 303, roleKey: "class.assassin", variantKey: "passive.thief", isAutomated: false), // the human
            }, NoWinner);

            Assert.AreEqual(303, local);
        }

        [Test]
        public void Selector_NoLocalChicken_GivesNone_AndALocalDecoyAloneIsNotLocal()
        {
            var bases = new[] { (0, 0f) };

            Assert.AreEqual(MatchActorId.None, RoundSnapshotSelector.Select(bases, new[]
            {
                (corner: 0, isDecoy: false, isLocal: false, actorId: 401, roleKey: "class.fatty", variantKey: (string)null, isAutomated: false),
            }, NoWinner).localActorId, "No chicken this peer has input authority over: the local actor is None.");

            Assert.AreEqual(MatchActorId.None, RoundSnapshotSelector.Select(bases, new[]
            {
                (corner: 0, isDecoy: true, isLocal: true, actorId: 402, roleKey: "class.fatty", variantKey: (string)null, isAutomated: false),
            }, NoWinner).localActorId, "A decoy is never the local actor, even when it is the only locally-owned chicken left.");
        }

        [Test]
        public void Selector_OrphanedBase_KeepsARowWithNoActor()
        {
            var (rows, _) = RoundSnapshotSelector.Select(new[] { (0, 12f), (3, 4f) }, new[]
            {
                (corner: 0, isDecoy: false, isLocal: true,  actorId: 501, roleKey: "class.warrior", variantKey: "passive.enforcer", isAutomated: false),
                (corner: 3, isDecoy: true,  isLocal: false, actorId: 502, roleKey: "class.assassin", variantKey: (string)null, isAutomated: true), // only a decoy left at corner 3
            }, NoWinner);

            Assert.AreEqual(2, rows.Count, "A claimed base keeps its row even when its player left.");
            Assert.AreEqual((501, "class.warrior", 12f), (rows[0].actorId, rows[0].roleKey, rows[0].total));
            Assert.AreEqual(MatchActorId.None, rows[1].actorId, "An orphaned base carries MatchActorId.None, never the decoy.");
            Assert.IsNull(rows[1].roleKey);
            Assert.AreEqual(4f, rows[1].total, "The orphaned base's banked total still counts toward everyone's placement.");
            Assert.IsNull(rows[1].variantKey, "An orphaned base has no kit (the decoy's must not leak in).");
            Assert.IsFalse(rows[1].isAutomated, "An orphaned base was a person who left: bots never leave.");
        }

        private const int NoWinner = -1;

        [Test]
        public void Selector_CarriesKitAndAutomationPerRow_AndTheWinnerFollowsWinnerCorner()
        {
            var chickens = new[]
            {
                (corner: 0, isDecoy: false, isLocal: true,  actorId: 601, roleKey: "class.assassin", variantKey: "passive.thief", isAutomated: false),
                (corner: 1, isDecoy: false, isLocal: false, actorId: 602, roleKey: "class.fatty", variantKey: "passive.hoarder", isAutomated: true),
                (corner: 2, isDecoy: false, isLocal: false, actorId: 603, roleKey: "class.speedy", variantKey: "passive.featherfoot", isAutomated: false),
            };
            var bases = new[] { (0, 5f), (1, 9f), (2, 7f), (3, 1f) }; // corner 3: a claimed base nobody stands at

            var (rows, _) = RoundSnapshotSelector.Select(bases, chickens, winnerCorner: 1);

            Assert.AreEqual("passive.thief", rows[0].variantKey);
            Assert.IsFalse(rows[0].isAutomated);
            Assert.AreEqual("passive.hoarder", rows[1].variantKey);
            Assert.IsTrue(rows[1].isAutomated);
            Assert.AreEqual("passive.featherfoot", rows[2].variantKey);
            CollectionAssert.AreEqual(new[] { false, true, false, false }, rows.Select(r => r.isGameWinner).ToArray(),
                "Exactly the row whose corner is the game's winner corner is flagged.");

            var (noWinner, _) = RoundSnapshotSelector.Select(bases, chickens, NoWinner);
            Assert.IsFalse(noWinner.Any(r => r.isGameWinner), "A negative winner corner (the game named none) flags nobody.");

            var (orphanWins, _) = RoundSnapshotSelector.Select(bases, chickens, winnerCorner: 3);
            Assert.IsTrue(orphanWins[3].isGameWinner, "The winner flag follows the corner even when the base is orphaned.");
        }

        [Test]
        public void StandingsBuilder_CarriesKitAutomationAndWinnerOntoTheEntries()
        {
            var s = RoundStandingsBuilder.Build(new (int, string, float, string, bool, bool)[]
            {
                (1, "class.fatty", 4f, "passive.bulwark", true, false),
                (2, "class.warrior", 9f, "passive.bully", false, true),
            });

            Assert.AreEqual("passive.bully", s.Entries[0].VariantKey);
            Assert.IsFalse(s.Entries[0].IsAutomated);
            Assert.IsTrue(s.Entries[0].IsGameWinner);
            Assert.AreEqual("passive.bulwark", s.Entries[1].VariantKey);
            Assert.IsTrue(s.Entries[1].IsAutomated);
            Assert.IsFalse(s.Entries[1].IsGameWinner);
        }

        // ==== GuardedMatchEventSink ======================================================

        /// <summary>An inner sink that throws on every verb, counting the calls it received.</summary>
        private sealed class ThrowingSink : IMatchEventSink
        {
            public int Calls;

            private void Fail()
            {
                Calls++;
                throw new InvalidOperationException("inner sink failure");
            }

            public void RoundStarted(RoundRuleset ruleset) => Fail();
            public void ResourceBanked(int actorId, float amount) => Fail();
            public void ResourceStolen(int actorId, int victimActorId, float amount) => Fail();
            public void OpponentDisabled(int actorId) => Fail();
            public void AbilityResolved(int actorId, string abilityKey, bool connected) => Fail();
            public void RoundEnded(RoundStandings standings, int localActorId, float durationSeconds) => Fail();
        }

        [Test]
        public void Guard_AThrowingInnerSink_NeverThrows_AndLogsExactlyOneErrorPerKind()
        {
            var inner = new ThrowingSink();
            var log = new RecordingLogService();
            var guard = new GuardedMatchEventSink(inner, log);

            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < 5; i++) guard.ResourceStolen(1, 2, 3f);
            }, "Nothing a sink throws may reach the gameplay code that announced the event.");

            Assert.AreEqual(5, inner.Calls, "The guard must still forward every call to the inner sink.");
            var errors = log.OfLevel(LogLevel.Error);
            Assert.AreEqual(1, errors.Count, "One Error for the first failure, then counting only — never an Error per steal.");
            StringAssert.Contains("ResourceStolen", errors[0].Message, "The Error must name the verb that failed.");
            Assert.IsInstanceOf<InvalidOperationException>(errors[0].Exception, "The Error must carry the exception.");
            Assert.AreEqual(5, guard.FailureCount(GuardedMatchEventSink.Verb.ResourceStolen));

            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    guard.RoundStarted(default);
                    guard.ResourceBanked(1, 2f);
                    guard.OpponentDisabled(1);
                    guard.AbilityResolved(1, "ability.peck", true);
                    guard.RoundEnded(new RoundStandings { Entries = new RoundStandingEntry[0] }, 1, 45f);
                }
            });

            Assert.AreEqual(6, log.OfLevel(LogLevel.Error).Count, "Exactly one Error per event kind, six kinds in all.");
            foreach (GuardedMatchEventSink.Verb verb in Enum.GetValues(typeof(GuardedMatchEventSink.Verb)))
            {
                int expected = verb == GuardedMatchEventSink.Verb.ResourceStolen ? 5 : 3;
                Assert.AreEqual(expected, guard.FailureCount(verb), $"{verb} failures must be counted.");
            }
        }

        [Test]
        public void Guard_AHealthyInnerSink_ReceivesEveryCallUnchanged_AndNothingIsLogged()
        {
            var inner = new RecordingMatchEventSink();
            var log = new RecordingLogService();
            var guard = new GuardedMatchEventSink(inner, log);
            var ruleset = new RoundRuleset { ResourceTargetToWin = 40f, RoundDurationSeconds = 45f, MaxActors = 4 };
            var standings = new RoundStandings { Entries = new RoundStandingEntry[0] };

            guard.RoundStarted(ruleset);
            guard.ResourceBanked(7, 2.25f);
            guard.ResourceStolen(7, 8, 4f);
            guard.OpponentDisabled(7);
            guard.AbilityResolved(7, "ability.snatch", true);
            guard.RoundEnded(standings, 7, 44.5f);

            CollectionAssert.AreEqual(
                new[] { Kind.RoundStarted, Kind.ResourceBanked, Kind.ResourceStolen, Kind.OpponentDisabled, Kind.AbilityResolved, Kind.RoundEnded },
                inner.Kinds);
            Assert.AreEqual(ruleset, inner.Calls[0].Ruleset);
            var stolen = inner.OfKind(Kind.ResourceStolen).Single();
            Assert.AreEqual(7, stolen.ActorId);
            Assert.AreEqual(8, stolen.VictimActorId);
            Assert.AreEqual(4f, stolen.Amount);
            var resolved = inner.OfKind(Kind.AbilityResolved).Single();
            Assert.AreEqual("ability.snatch", resolved.AbilityKey);
            Assert.IsTrue(resolved.Connected);
            var ended = inner.OfKind(Kind.RoundEnded).Single();
            Assert.AreSame(standings, ended.Standings);
            Assert.AreEqual(44.5f, ended.DurationSeconds);
            Assert.IsEmpty(log.Entries, "A healthy sink produces no log lines.");
            Assert.AreSame(inner, guard.Inner);
        }

        [Test]
        public void Guard_RejectsNullCollaborators()
        {
            Assert.Throws<ArgumentNullException>(() => new GuardedMatchEventSink(null, new RecordingLogService()));
            Assert.Throws<ArgumentNullException>(() => new GuardedMatchEventSink(new NullMatchEventSink(), null));
        }

        // ==== MatchActorId ================================================================

        [Test]
        public void ActorId_None_IsZero_BecauseFusionNeverIssuesRawZero()
        {
            Assert.AreEqual(0, MatchActorId.None);
            Assert.AreEqual(0u, default(NetworkId).Raw);
            Assert.IsFalse(default(NetworkId).IsValid,
                "MatchActorId.None relies on NetworkId raw 0 being invalid. If Fusion changes that, pick a new sentinel.");
        }

        [Test]
        public void ActorId_OfNothing_IsNone()
        {
            Assert.AreEqual(MatchActorId.None, MatchActorId.Of((NetworkObject)null));
            Assert.AreEqual(MatchActorId.None, MatchActorId.Of((NetworkBehaviour)null));
        }

        // ==== Emit sites (source level) ====================================================

        [Test]
        public void EmitSite_RpcSettleDeposit_AnnouncesBanked_OnlyWhatTheBaseBanked_BesideTheDepositStat()
        {
            const string Where = "ChickenCargo.RPC_SettleDeposit";
            var body = SourceScan.MethodBody(ChickenCargoPath, "void RPC_SettleDeposit(");

            // The confirmation point: the base's answer says "banked", and the amount is the settled one, not the flush.
            int stat   = SourceScan.IndexOf(body, "stats.RecordDeposit(settled.Banked)", Where);
            int banked = SourceScan.IndexOf(body, "ResourceBanked(", Where);
            Assert.Greater(banked, stat, $"{Where}: ResourceBanked must be announced after the deposit stat, at the same confirmation point.");
            StringAssert.IsMatch(@"ResourceBanked\(.*,\s*settled\.Banked\s*\)", body[banked].Code,
                $"{Where} must announce settled.Banked, the amount the base actually banked.");
            Assert.IsTrue(body[banked - 1].Code.Contains("Runner.IsForward"),
                $"{Where}: ResourceBanked must be guarded by Runner.IsForward on the line before it.");

            // A bounced flush (banked == false) must never reach it: the emit sits inside the 'if (banked)' block,
            // which is the block that counts the deposit stat.
            var block = SourceScan.EnclosingBlock(body, banked);
            Assert.IsTrue(block.Any(l => l.Code.Contains("stats.RecordDeposit(")),
                $"{Where}: ResourceBanked must sit in the banked-only branch, with the deposit stat.");

            // The optimistic flush announces nothing: the base may still bounce it.
            var flush = SourceScan.MethodBody(ChickenCargoPath, "void FlushBaseDeposit(");
            Assert.IsFalse(flush.Any(l => l.Code.Contains("ResourceBanked(")),
                "FlushBaseDeposit only sends the deposit; the base can bounce it, so the announcement belongs to RPC_SettleDeposit.");
        }

        /// <summary>
        /// The three thief-side settlements are the only places a steal is announced, each with the amount that
        /// landed in the thief's own cargo, after the credit. The request side announces nothing: the victim's authority
        /// may still refuse it.
        /// </summary>
        [TestCase("void RPC_SettleSteal(",       @"AnnounceStolen\(victim,\s*settled\.ToCargo\s*\)")]
        [TestCase("void RPC_SettleMarkedSteal(", @"AnnounceStolen\(victim,\s*settled\.Take\s*\)")]
        [TestCase("void RPC_CreditExecuteLoot(", @"AnnounceStolen\(victim,\s*gained\s*\)")]
        public void EmitSite_StealSettlement_AnnouncesTheLandedAmount_AfterTheCredit(string signature, string expectedCall)
        {
            var body = SourceScan.MethodBody(ChickenCargoPath, signature);
            Assert.AreEqual(1, body.Count(l => l.Code.Contains("AnnounceStolen(")), $"{signature}: announce exactly once.");
            int announce = SourceScan.IndexOf(body, "AnnounceStolen(", signature);
            StringAssert.IsMatch(expectedCall, body[announce].Code, $"{signature} announces the wrong amount or victim.");

            int credit = body.FindLastIndex(announce, l => Regex.IsMatch(l.Code, @"\bCargo\s*\+="));
            Assert.GreaterOrEqual(credit, 0, $"{signature}: the announcement must come after the 'Cargo +=' that credits the thief.");
        }

        [TestCase("float StealFrom(")]
        [TestCase("void RequestSteal(")]
        [TestCase("bool RequestMarkedSteal(")]
        [TestCase("void ExpectExecuteLoot(")]
        [TestCase("float CreditExecuteBounty(")]
        public void EmitSite_RequestsAndIncome_AnnounceNoSteal(string signature)
        {
            var body = SourceScan.MethodBody(ChickenCargoPath, signature);
            Assert.IsFalse(body.Any(l => l.Code.Contains("ResourceStolen(") || l.Code.Contains("AnnounceStolen(")),
                $"{signature} must not announce a steal: a request can still be refused by the victim, and the " +
                "execute bounty is income. Steals are announced only at the thief-side settlements.");
        }

        [Test]
        public void EmitSite_AnnounceStolen_IsAnnounceOnly_Positive_AndForwardOnly()
        {
            const string Where = "ChickenCargo.AnnounceStolen";
            var body = SourceScan.MethodBody(ChickenCargoPath, "void AnnounceStolen(");
            Assert.IsTrue(body.Any(l => l.Code.Contains("ResourceStolen(")), $"{Where} must announce ResourceStolen.");
            Assert.IsTrue(body.Any(l => l.Code.Contains("Runner.IsForward")), $"{Where} must be guarded by Runner.IsForward.");
            Assert.IsTrue(body.Any(l => Regex.IsMatch(l.Code, @"!\(amount\s*>\s*0f\)")),
                $"{Where}: a settlement that landed nothing robs nothing and must not be announced (NaN is not positive either).");
            Assert.IsFalse(body.Any(l => Regex.IsMatch(l.Code, @"\bCargo\s*[-+]?=(?!=)")),
                $"{Where} is announce-only: the settlement writes the cargo.");
        }

        [Test]
        public void EmitSite_ResourceStolen_IsAnnouncedOnlyByChickenCargo_ThroughAnnounceStolen()
        {
            var callers = SourceScan.AllRuntimeScripts()
                .Where(p => !p.Contains("/Progression/"))
                .Where(p => SourceScan.CodeLines(p).Any(l => l.Code.Contains(".ResourceStolen(")))
                .ToArray();
            CollectionAssert.AreEquivalent(new[] { ChickenCargoPath }, callers,
                "Only ChickenCargo.AnnounceStolen may announce ResourceStolen; a second site would double-count or count an unconfirmed steal.");

            var cargoLines = SourceScan.CodeLines(ChickenCargoPath);
            Assert.AreEqual(1, cargoLines.Count(l => l.Code.Contains(".ResourceStolen(")),
                "ChickenCargo must announce ResourceStolen in exactly one place, AnnounceStolen.");
            Assert.AreEqual(4, cargoLines.Count(l => l.Code.Contains("AnnounceStolen(")),
                "AnnounceStolen is its own declaration plus the three settlements (steal, marked steal, execute loot). A new steal path must be pinned here.");
        }

        [Test]
        public void EmitSite_RpcCreditKill_AnnouncesOpponentDisabled()
        {
            var body = SourceScan.MethodBody(ChickenMatchStatsPath, "void RPC_CreditKill(");
            int kills = SourceScan.IndexOf(body, "Kills++", "RPC_CreditKill");
            int disabled = SourceScan.IndexOf(body, "OpponentDisabled(", "RPC_CreditKill");
            Assert.Greater(disabled, kills, "OpponentDisabled must be announced after the kill is credited.");
        }

        [Test]
        public void EmitSite_TryActivate_AnnouncesAbilityResolved_BesideTheCastEvent()
        {
            var body = SourceScan.MethodBody(AbilityControllerPath, "bool TryActivate(");
            int castEvent = SourceScan.IndexOf(body, "LastCastEventId++", "TryActivate");
            var block = SourceScan.EnclosingBlock(body, castEvent);

            var resolved = block.FirstOrDefault(l => l.Code.Contains("AbilityResolved("));
            Assert.IsNotNull(resolved,
                "AbilityController.TryActivate must announce AbilityResolved beside LastCastEventId++, so a " +
                "cast is announced exactly when every peer learns about it.");
            StringAssert.Contains("UnlockKey", resolved.Code, "abilityKey must be AbilityBaseSO.UnlockKey.");
            StringAssert.Contains("hitCount > 0", resolved.Code, "connected must be the cast-time hitCount > 0.");

            int resolvedAt = body.IndexOf(resolved);
            int onActivate = SourceScan.IndexOf(body, "ability.OnActivate(", "TryActivate");
            Assert.Greater(resolvedAt, castEvent,
                "AbilityResolved must be announced after LastCastEventId++, once the cast is committed.");
            Assert.Greater(resolvedAt, onActivate,
                "AbilityResolved must be announced after ability.OnActivate, so a cast that threw in OnActivate " +
                "is never announced. (A steal's ResourceStolen can arrive after its AbilityResolved in Shared PvP; " +
                "nothing depends on the order.)");
        }

        [Test]
        public void EmitSite_GameManagerLateUpdate_TicksTheAnnouncer_OnEveryPeer_AndNeverUsesAChangeDetector()
        {
            var body = SourceScan.MethodBody(GameManagerPath, "void LateUpdate(");
            Assert.IsTrue(body.Any(l => l.Code.Contains("_roundAnnouncer.Tick(")),
                "GameManager.LateUpdate must poll State into the RoundAnnouncer.");
            Assert.IsTrue(body.Any(l => l.Code.Contains("Time.unscaledTime")),
                "The announcer's settle window runs on the unscaled clock (Fusion and the results panel ignore timeScale).");
            Assert.IsFalse(body.Any(l => l.Code.Contains("HasStateAuthority")),
                "The round poll runs on every peer — each peer's progression hears its own round.");

            var despawned = SourceScan.MethodBody(GameManagerPath, "void Despawned(");
            Assert.IsTrue(despawned.Any(l => l.Code.Contains("FlushPendingEnd(")),
                "GameManager.Despawned must flush a pending round end, or leaving inside the settle window loses the round.");

            // A ChangeDetector on the round STATE is the bug this guards against. GameManager's one
            // detector observes ResetTickRaw (the round-reset event, WP0), a separate property that the
            // authority writes in Shared mode as well, never State.
            var readers = SourceScan.CodeLines(GameManagerPath).Where(l => l.Code.Contains("GetPropertyReader<")).ToList();
            Assert.IsTrue(readers.All(l => l.Code.Contains("nameof(ResetTickRaw)")),
                "GameManager must not observe State with a ChangeDetector. Solo runs GameMode.Single, where " +
                "DetectChanges can skip a locally-written property (PlayerBase.LateUpdate), and a missed Ended " +
                "edge silently loses a round's rewards - only in solo, i.e. the pitch build. Poll in LateUpdate " +
                "instead. The one allowed detector reads ResetTickRaw only.");
        }

        // ==== Every steal path settles through ChickenCargo ================================

        [Test]
        public void StealPaths_DoNotUseTheRetiredCreditMethods()
        {
            // Abilities and the controller only ask (ChickenCargo.StealFrom); the credit and its announcement are
            // ChickenCargo's. ProgressionBoundaryTests scans every runtime script for a raw '.Cargo +='.
            foreach (var path in SourceScan.AllRuntimeScripts().Where(p => !p.Contains("/Progression/")))
            {
                Assert.IsFalse(SourceScan.CodeLines(path).Any(l => l.Code.Contains(".CreditStealAndDrain(") || l.Code.Contains(".ReceiveStolen(") || l.Code.Contains(".AnnounceExecuteSteal(")),
                    $"{path} calls a retired steal-credit method; steals are requested with ChickenCargo.StealFrom and credited and announced at settlement.");
            }
        }

        // ==== The sink binding resolves ======================================================

        /// <summary>
        /// Proves <see cref="IMatchEventSink"/> actually <b>resolves</b> from the container the shipped
        /// <c>ProjectInstaller</c> builds — not merely that a Bind line exists. This is the first slice
        /// that injects the sink, and slice 0 left the binding untested.
        /// </summary>
        /// <remarks>
        /// The installer runs against a fresh <see cref="DiContainer"/>, so ProjectContext and the
        /// editor's state are untouched. One side effect needs undoing: <c>InstallBindings</c> runs
        /// <c>ProceduralAudioBank.FillMissing</c> on the real <c>AudioRegistry</c> asset, whose clip slots
        /// are all empty on disk. The generated clips are removed again in <c>finally</c>, so the asset
        /// is left exactly as loaded. (Play mode does the same fill on every run; the test must not
        /// leave its own behind.)
        /// </remarks>
        [Test]
        public void ProjectInstaller_BindsTheMatchEventSink_AndItResolves()
        {
            var prefab = TestAssets.Load<GameObject>(TestAssets.ProjectContextPrefabPath);
            var installer = prefab.GetComponentInChildren<ProjectInstaller>(true);
            Assert.IsNotNull(installer, $"{TestAssets.ProjectContextPrefabPath} has no ProjectInstaller.");

            var audioRegistry = TestAssets.PrivateField<ScriptableObject>(installer, "_audioRegistry");
            var restoreAudio = SnapshotEmptyClipSlots(audioRegistry);
            var containerProperty = typeof(MonoInstallerBase).GetProperty("Container",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(containerProperty, "Zenject's MonoInstallerBase.Container property was not found.");
            var previousContainer = containerProperty.GetValue(installer);

            try
            {
                var container = new DiContainer();
                container.Inject(installer);
                Assert.AreSame(container, containerProperty.GetValue(installer),
                    "Precondition: the installer must be installing into the test's container.");

                installer.InstallBindings();

                var sink = container.Resolve<IMatchEventSink>();
                var guard = sink as GuardedMatchEventSink;
                Assert.IsNotNull(guard,
                    $"ProjectInstaller must bind IMatchEventSink behind GuardedMatchEventSink (got {sink?.GetType().Name}). " +
                    "Every announcement is an inline call mid-effect, so nothing a sink throws may reach gameplay.");
                var tracker = guard.Inner as MatchTracker;
                Assert.IsNotNull(tracker,
                    $"Since slice 2 the guard must wrap the MatchTracker (got {guard.Inner?.GetType().Name}).");
                Assert.AreSame(sink, container.Resolve<IMatchEventSink>(),
                    "The sink must be a single instance: every consumer has to talk to the same tracker.");
                Assert.AreSame(tracker, container.Resolve<MatchTracker>(),
                    "The tracker inside the guard must be the one bound MatchTracker.");

                // The progression service: one instance, listening to that same tracker, and never
                // initialized here — a bare container runs no IInitializable, so the real journal under
                // persistentDataPath is not touched.
                var service = container.Resolve<IProgressionService>();
                Assert.IsInstanceOf<ProgressionService>(service);
                Assert.AreSame(service, container.Resolve<IProgressionService>(), "IProgressionService must be a single instance.");
                Assert.AreSame(service, container.Resolve<ProgressionService>(),
                    "BindInterfacesAndSelfTo must yield one instance for the interface and the concrete type.");
                Assert.IsInstanceOf<IInitializable>(service,
                    "The project kernel loads the journal through IInitializable; without it progression never becomes ready.");
                Assert.AreSame(tracker, TestAssets.PrivateField<MatchTracker>(service, "_tracker"),
                    "The service must listen to the tracker the sink feeds, or no round is ever recorded.");
                Assert.IsFalse(service.IsReady, "Resolving the service must not load the journal; only Initialize() does.");
                Assert.AreEqual(
                    System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.persistentDataPath, "progression", JournalStore.FileName)),
                    System.IO.Path.GetFullPath(((ProgressionService)service).JournalPath),
                    "The journal lives at persistentDataPath/progression/journal.jsonl.");
            }
            finally
            {
                containerProperty.SetValue(installer, previousContainer);
                restoreAudio();
            }
        }

        // ==== The Assassin execute ========================================================

        private const string AssassinExecutePath = GameplayDir + "/AssassinExecute.cs";

        /// <summary>
        /// The execute counts as a steal of the victim's cargo, excluding <c>ExecuteBounty</c> (Maestro, 2026-09-12). With the
        /// confirmed loot flow it is announced where the loot lands in the assassin's cargo
        /// (<c>RPC_CreditExecuteLoot</c>, pinned above), so <c>Press</c> announces nothing: at press time the victim's
        /// authority has not yet agreed to hand anything over.
        /// </summary>
        [Test]
        public void AssassinExecute_Press_AnnouncesNothing_TheLootSettlementDoes()
        {
            var body = SourceScan.MethodBody(AssassinExecutePath, "bool Press(");
            Assert.IsFalse(body.Any(l => l.Code.Contains("ResourceStolen(") || l.Code.Contains("AnnounceStolen(") || l.Code.Contains("AnnounceExecuteSteal(")),
                "AssassinExecute.Press must not announce the steal: a refused or empty transfer would be counted as food nobody took.");
            int expect = SourceScan.IndexOf(body, "ExpectExecuteLoot(", "Press");
            int transfer = SourceScan.IndexOf(body, "RPC_TransferAllToExecutor(", "Press");
            Assert.Less(expect, transfer, "The loot expectation must be recorded before the transfer is requested (solo settles synchronously).");
        }

        [TestCase(typeof(ChickenCargo))]
        [TestCase(typeof(ChickenMatchStats))]
        [TestCase(typeof(AbilityController))]
        [TestCase(typeof(GameManager))]
        public void Consumer_HasAnInjectMethodTakingTheSink(Type consumer)
        {
            bool takesSink = consumer
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.GetCustomAttributes(typeof(InjectAttribute), true).Length > 0)
                .Any(m => m.GetParameters().Any(p => p.ParameterType == typeof(IMatchEventSink)));

            Assert.IsTrue(takesSink,
                $"{consumer.Name} announces match events, so one of its [Inject] methods must take " +
                $"{nameof(IMatchEventSink)}. Without it the sink stays null and every announcement is lost silently.");
        }

        /// <summary>
        /// Records which <see cref="AudioClip"/> slots on <paramref name="registry"/> are empty, and
        /// returns an action that empties them again, destroying whatever was generated into them.
        /// </summary>
        internal static Action SnapshotEmptyClipSlots(ScriptableObject registry)
        {
            Assert.IsNotNull(registry, "ProjectInstaller._audioRegistry is empty on ProjectContext.prefab.");

            var emptyFields = registry.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(f => f.FieldType == typeof(AudioClip) && (AudioClip)f.GetValue(registry) == null)
                .ToList();

            return () =>
            {
                foreach (var field in emptyFields)
                {
                    var generated = (AudioClip)field.GetValue(registry);
                    if (generated == null) continue;
                    field.SetValue(registry, null);
                    UnityEngine.Object.DestroyImmediate(generated);
                }
            };
        }
    }
}
