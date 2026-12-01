using System;
using CluckWars.Logging;
using CluckWars.Progression;
using UnityEngine;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// What <see cref="RoundAnnouncer"/> asks the match for, and only on an edge. Implemented by
    /// <see cref="GameManager"/>; an interface rather than delegates so the per-frame tick
    /// allocates nothing.
    /// </summary>
    public interface IRoundSnapshotSource
    {
        /// <summary>The rules the round that just started is played under. Called once, on the Started edge.</summary>
        RoundRuleset CaptureRuleset();

        /// <summary>
        /// Every actor's result and the local human's actor id. Called once, on the Ended edge —
        /// before <c>GameManager.RestartMatch</c> zeroes the bases.
        /// </summary>
        (RoundStandings standings, int localActorId) CaptureEndSnapshot();

        /// <summary>
        /// How many claimed bases exist right now. Read on the Ended edge and again at teardown, so a
        /// flush after rival bases have despawned can be told from a complete table (PA-14b).
        /// </summary>
        int ClaimedBaseCount();
    }

    /// <summary>
    /// Announces <c>RoundStarted</c> / <c>RoundEnded</c> to the <see cref="IMatchEventSink"/>
    /// from a polled <see cref="MatchState"/>. Plain C#, so the round emits can be tested
    /// behaviourally without a runner; <see cref="GameManager"/> ticks it from
    /// <c>LateUpdate</c> on every peer.
    /// </summary>
    /// <remarks>
    /// <b>Duration.</b> <c>GameManager.TimeRemaining</c> reads 0 as soon as the state leaves
    /// Active, so the announcer keeps the last value it saw while Active and reports
    /// <c>ruleset duration − that value</c>. The intro countdown is excluded, because
    /// <c>TimeRemaining</c> freezes at the full duration until "GO!". A late joiner reports the
    /// round's elapsed time, not how long it watched.
    /// <para><b>Settle window.</b> On a remote peer a base's total is another object than the
    /// <c>GameManager</c>, and a deposit settle already in flight can land a few frames after
    /// <c>State</c> turns Ended (BL-240). The Ended edge therefore only <i>arms</i> the end:
    /// the snapshot is taken and <c>RoundEnded</c> emitted on the first tick at or after
    /// <see cref="EndSettleSeconds"/>, or earlier on the first tick whose state is no longer
    /// Ended, or when <see cref="FlushPendingEnd"/> is called (the GameManager despawning). The
    /// results panel reads the same constant, so journal line and panel agree. Residual risk: a
    /// peer with a round trip above about 400 ms can still read a stale total; the complete fix is
    /// an authoritative final-totals array on the GameManager (pending, needs a protocol bump).</para>
    /// </remarks>
    public sealed class RoundAnnouncer
    {
        /// <summary>
        /// How long after the Ended edge the end snapshot waits, in unscaled seconds: one relay round trip
        /// for the settle RPC plus a snapshot. Shared with the results panel, which populates at the same moment.
        /// </summary>
        public const float EndSettleSeconds = 0.5f;

        private readonly IMatchEventSink _sink;
        private readonly IRoundSnapshotSource _source;
        private readonly RoundEdgeDetector _edges = new RoundEdgeDetector();

        private RoundRuleset _ruleset;
        private float _lastActiveTimeRemaining;

        private bool _endPending;
        private float _endEdgeTime;
        private float _pendingDuration;
        private int _edgeBaseCount;
        private readonly ILogService _log;
        private int _endFailures;

        /// <param name="log">Where the first round-end failure is reported; null only counts them.</param>
        public RoundAnnouncer(IMatchEventSink sink, IRoundSnapshotSource source, ILogService log = null)
        {
            _log = log;
            _sink = sink ?? throw new ArgumentNullException(nameof(sink));
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        /// <summary>
        /// Feeds this frame's state. Emits at most one start or one end, plus a pending end that this very
        /// tick settles (which then precedes a start on the same tick).
        /// </summary>
        /// <param name="unscaledTime">A monotonic clock that ignores time scale (<c>Time.unscaledTime</c>).</param>
        public void Tick(MatchState state, float timeRemaining, float unscaledTime)
        {
            if (_endPending && (state != MatchState.Ended || unscaledTime - _endEdgeTime >= EndSettleSeconds))
                EmitPendingEnd();

            switch (_edges.Observe(state))
            {
                case RoundEdge.Started:
                    _ruleset = _source.CaptureRuleset();
                    _lastActiveTimeRemaining = _ruleset.RoundDurationSeconds;
                    _sink.RoundStarted(_ruleset);
                    break;

                case RoundEdge.Ended:
                    _endPending = true;
                    _endEdgeTime = unscaledTime;
                    _pendingDuration = Mathf.Max(0f, _ruleset.RoundDurationSeconds - _lastActiveTimeRemaining);
                    _edgeBaseCount = _source.ClaimedBaseCount();
                    break;
            }

            if (state == MatchState.Active) _lastActiveTimeRemaining = timeRemaining;
        }

        /// <summary>
        /// Emits an armed end now, once. A no-op when none is pending. The owner calls it when the match object
        /// despawns, so leaving inside the settle window still records the round.
        /// </summary>
        /// <remarks>
        /// Skipped, and the end dropped, when fewer bases remain than at the Ended edge (PA-14b): at teardown
        /// the rival bases may already be despawned, and standings built from the rest would rank the local
        /// player better than they finished. A lost round line is better than a wrong one.
        /// </remarks>
        public void FlushPendingEnd()
        {
            if (!_endPending) return;

            if (!ShouldFlushAtTeardown(_edgeBaseCount, _source.ClaimedBaseCount()))
            {
                _endPending = false;
                return;
            }

            EmitPendingEnd();
        }

        /// <summary>
        /// Whether a teardown flush may still take the end snapshot: only while no base has gone since the
        /// Ended edge. Pure, so the rule is tested without a match (PA-14b).
        /// </summary>
        public static bool ShouldFlushAtTeardown(int basesAtEdge, int basesNow) => basesNow >= basesAtEdge;

        /// <summary>How many times building or announcing a round end has thrown (PA-15a).</summary>
        public int EndFailureCount => _endFailures;

        /// <remarks>
        /// The snapshot is built outside the guarded sink, and <c>UnlockKeyTable.RoleKey</c> throws for a class
        /// missing from the key table, so the capture is wrapped here: a throw would otherwise escape
        /// <c>GameManager.LateUpdate</c> and lose the round (PA-15a). The first failure is an Error through
        /// <see cref="ILogService"/>; later ones are only counted, like <c>GuardedMatchEventSink</c>.
        /// </remarks>
        private void EmitPendingEnd()
        {
            _endPending = false;
            try
            {
                var (standings, localActorId) = _source.CaptureEndSnapshot();
                _sink.RoundEnded(standings, localActorId, _pendingDuration);
            }
            catch (Exception e)
            {
                if (++_endFailures == 1)
                {
                    _log?.Error("RoundAnnouncer",
                        $"Building or announcing the round end threw {e.GetType().Name}: {e.Message} " +
                        "The round is not recorded and play carries on. Further failures are counted " +
                        "(RoundAnnouncer.EndFailureCount), not logged.", e);
                }
            }
        }
    }
}
