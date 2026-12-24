using System.Collections.Generic;
using CluckWars.Gameplay;
using CluckWars.Localization;
using CluckWars.Progression;

namespace CluckWars.UI
{
    /// <summary>
    /// Pure rules behind the post-match screen and the in-match lobby (menu overhaul Phase 4):
    /// who a chicken is called, the final ranking, which ranks stand on which podium step and
    /// whether the KO column earns its space. No Unity objects, so EditMode tests cover it.
    /// </summary>
    /// <remarks>
    /// <b>Names (re-audit finding 16).</b> The match numbers players by <i>corner</i>
    /// (<c>HomeCornerIndex + 1</c>), and corners are a shuffled permutation
    /// (<c>MatchBootstrapper.ShuffledCorner</c>), so the corner number never matched THE COOP's
    /// seat numbers: the human always sits in seat 1 ("You"), the solo bots in seats 2-4 as
    /// DashFox / BrunoB / PeckNoir. Identity therefore never comes from the corner here:
    /// the local chicken is "You", a solo bot is named by its class (bot <i>i</i> spawns as
    /// <see cref="SoloBotClasses"/>[i], the same order the Coop seats them), and only a remote
    /// human, who has no other identity yet, is "P{corner + 1}", the number the in-match lobby
    /// grid and the HUD use for them.
    /// <para>
    /// <b>Public nameplate (D5b).</b> A remote human who sent a generated name is called by it instead of "P{n}", with
    /// their title under it; see <see cref="PlateLabel"/> and <see cref="PlateTitle"/>. Both take raw peer input and show
    /// only what this build can recognise itself, so nothing a peer sends is displayed as free text.
    /// </para>
    /// </remarks>
    public static class MatchStandings
    {
        /// <summary>
        /// Solo bot classes in spawn / seat order. Mirrors <c>MatchBootstrapper.TrySpawnBots</c>
        /// (bot i = class i) and <c>MenuUiController.BotClasses</c> (seat i + 1 = class i, named
        /// <c>lobby.bot.(i + 1)</c>); <c>MatchStandingsTests</c> fails if either copy drifts.
        /// </summary>
        public static readonly ChickenClass[] SoloBotClasses = ChickenClasses.SoloBotRoster;

        private static readonly string[] BotNameKeys = { UiKeys.LobbyBot1, UiKeys.LobbyBot2, UiKeys.LobbyBot3, UiKeys.LobbyBot4 };

        /// <summary>One chicken's final line: identity plus what it banked.</summary>
        public readonly struct Entry
        {
            public readonly int Corner;
            public readonly float Total;
            public readonly int Kills;
            public readonly bool IsLocal;
            public readonly bool IsBot;
            public readonly ChickenClass Class;
            /// <summary>False when no live chicken stands on this corner's base (left the match).</summary>
            public readonly bool HasChicken;
            /// <summary>The raw name off the chicken's plate; null or empty when it has none. Untrusted: <see cref="PlateLabel"/> validates it.</summary>
            public readonly string PlateName;
            /// <summary>The raw title key off the chicken's plate; null or empty when it has none. Untrusted: <see cref="PlateTitle"/> validates it.</summary>
            public readonly string PlateTitleKey;
            /// <summary>What it had banked when the match ended; <see cref="Total"/> also counts the bank grace (BL-318).</summary>
            public readonly float EndTotal;

            public Entry(int corner, float total, int kills, bool isLocal, bool isBot, ChickenClass cls, bool hasChicken = true,
                string plateName = null, string plateTitleKey = null, float? endTotal = null)
            {
                Corner = corner; Total = total; Kills = kills; EndTotal = endTotal ?? total;
                IsLocal = isLocal; IsBot = isBot; Class = cls; HasChicken = hasChicken;
                PlateName = plateName; PlateTitleKey = plateTitleKey;
            }
        }

        /// <summary>
        /// Whether a corner gets a row on the HUD leaderboard and the post-match standings: a chicken
        /// stands on it, or it banked food (a player who left keeps their score). An unclaimed corner
        /// in a 1-3 player session gets no row of zeros.
        /// </summary>
        public static bool Listed(bool hasChicken, float total) => hasChicken || total > 0f;

        /// <summary>
        /// Name index of a solo bot of <paramref name="cls"/>, or -1: its seat (0..2) in Free, where the seats are fixed, and the
        /// Warrior's own name after those. Fixed rolls the classes, so a bot's name follows its class, never its seat.
        /// </summary>
        public static int BotIndex(ChickenClass cls) =>
            cls == ChickenClass.Warrior ? SoloBotClasses.Length : System.Array.IndexOf(SoloBotClasses, cls);

        /// <summary>What a chicken is called on the overlays: "You", the Coop's bot name, else "P{corner+1}".</summary>
        public static string DisplayName(bool isLocal, bool isBot, ChickenClass cls, int corner)
        {
            if (isLocal) return UiText.Get(UiKeys.LabelYou);
            if (isBot)
            {
                int i = BotIndex(cls);
                if (i >= 0) return UiText.Get(BotNameKeys[i]);
            }
            return UiText.Format(UiKeys.LobbyPlayerTag, ("n", corner + 1));
        }

        /// <summary>
        /// <see cref="DisplayName(bool, bool, ChickenClass, int)"/>, except that a remote human whose plate carries a name
        /// this build recognises (<see cref="PublicNameplateRules.IsShowableName"/>) is called by it. The local player stays
        /// "You" and a bot keeps its bot name whatever its plate says; any other plate (empty, old, tampered, unknown
        /// word) falls back to "P{n}".
        /// </summary>
        public static string PlateLabel(bool isLocal, bool isBot, ChickenClass cls, int corner, string plateName) =>
            !isLocal && !isBot && PublicNameplateRules.IsShowableName(plateName)
                ? plateName
                : DisplayName(isLocal, isBot, cls, corner);

        public static string DisplayName(in Entry e) => PlateLabel(e.IsLocal, e.IsBot, e.Class, e.Corner, e.PlateName);

        /// <summary>
        /// The title line under a name: the title of the record <paramref name="titleKey"/> names, resolved against
        /// <paramref name="records"/> (this player's own records, every record the build defines), or null for none.
        /// Null for a bot, an empty key, a key that is not one of the records or names a record that grants no title, and
        /// when <paramref name="records"/> is null (progression not ready). The text comes from this build's own wording
        /// (<see cref="ProgressionText"/>), never from the key's sender.
        /// </summary>
        public static string PlateTitle(bool isBot, string titleKey, IReadOnlyList<ProgressionIdentity.RecordView> records)
        {
            if (isBot || string.IsNullOrEmpty(titleKey) || records == null) return null;
            for (int i = 0; i < records.Count; i++)
            {
                var record = records[i];
                if (!string.Equals(record.Key, titleKey, System.StringComparison.Ordinal)) continue;
                return string.IsNullOrEmpty(record.Title) ? null : ProgressionText.RecordTitle(record.Key, record.Title);
            }
            return null;
        }

        /// <summary>Player-facing class name from the wording dictionary (class.*.short).</summary>
        public static string ClassName(ChickenClass cls) => UiText.Get(ChickenClasses.Of(cls).ShortNameKey);

        /// <summary>The class's role from the wording dictionary (role.*), as THE COOP's seat line shows it.</summary>
        public static string RoleName(ChickenClass cls) => UiText.Get(ChickenClasses.Of(cls).RoleKey);

        /// <summary>"{CLASS} · {role}": the seat line of THE COOP and of the in-match waiting room.</summary>
        public static string ClassRoleLine(ChickenClass cls) =>
            UiText.Format(UiKeys.LobbyClassLine, ("cls", ClassName(cls)), ("role", RoleName(cls)));

        /// <summary>
        /// The win banner, decided from the standings alone so no caller can forget the draw:
        /// "EMPTY NESTS!" when nobody banked a single food (<see cref="IsDraw"/>, whatever corner
        /// GameManager named), "TIED AT THE TOP!" when the top is shared and no visible KO lead settles it
        /// (<see cref="IsTiedAtTop"/>; GameManager's corner-order pick is not shown as a win), else "YOU WIN!" for the local winner, "{NAME} WINS!" for anyone else,
        /// "MATCH ENDED" when the named corner is not in the standings (or none was named).
        /// </summary>
        public static string WinBanner(IReadOnlyList<Entry> ranked, int winnerCorner)
        {
            if (IsDraw(ranked)) return UiText.Get(UiKeys.PostmatchDraw);
            int idx = IndexOfCorner(ranked, winnerCorner);
            if (idx < 0) return UiText.Get(UiKeys.PostmatchEnded);
            if (SharesTop(ranked, idx, out bool koDecided) && !koDecided) return UiText.Get(UiKeys.PostmatchTiedTop);
            var winner = ranked[idx];
            if (winner.IsLocal) return UiText.Get(UiKeys.PostmatchYouWin);
            return UiText.Format(UiKeys.PostmatchWins, ("name", BannerName(winner).ToUpperInvariant()));
        }

        /// <summary>
        /// The winner's name for the ribbon only: the plate name without its "#dddd" discriminator, so a long generated
        /// name fits the ribbon. The podium and the rows keep the full name.
        /// </summary>
        public static string BannerName(Entry e)
        {
            string name = DisplayName(e);
            int hash = name.IndexOf('#');
            return hash > 0 ? name.Substring(0, hash) : name;
        }

        /// <summary>Index of the entry on <paramref name="corner"/>, or -1 (also for corner &lt; 0).</summary>
        public static int IndexOfCorner(IReadOnlyList<Entry> ranked, int corner)
        {
            if (corner < 0) return -1;
            for (int i = 0; i < ranked.Count; i++) if (ranked[i].Corner == corner) return i;
            return -1;
        }

        /// <summary>"1 KO" / "2 KOs" (and "0 KOs"): the post-match row's knockout count, singular only for exactly one.</summary>
        public static string KoText(int kos) =>
            UiText.Format(kos == 1 ? UiKeys.PostmatchKosOne : UiKeys.PostmatchKosMany, ("n", kos));

        /// <summary>
        /// The line under the banner. Normally the winner's class. When the winner shares 1st with
        /// someone (equal shown food) it names how the tie was settled, using what GameManager
        /// actually does on a timer tie: exact food, then KOs (visible in the KO column), then the lower
        /// corner. Only the KO decision is something a player can see, so any other tie reads
        /// "Tied for 1st!" and never claims a reason it cannot show. Null when there is no winner.
        /// </summary>
        public static string WinSubLine(IReadOnlyList<Entry> ranked, int winnerCorner)
        {
            if (IsDraw(ranked)) return null;
            int idx = IndexOfCorner(ranked, winnerCorner);
            if (idx < 0) return null;
            var winner = ranked[idx];
            if (!SharesTop(ranked, idx, out bool koDecided)) return UiText.Format(UiKeys.PostmatchWinSub, ("cls", ClassName(winner.Class)));
            return UiText.Get(koDecided ? UiKeys.PostmatchTiedKos : UiKeys.PostmatchTied);
        }

        /// <summary>
        /// True when the declared winner shared the top score with another bird when the match ended (BL-318). <paramref name="koDecided"/>
        /// is true only when every such rival had exactly level food (GameManager compares exact food first) and
        /// strictly fewer knockouts: the one tie-break a player can see in the KO column.
        /// </summary>
        private static bool SharesTop(IReadOnlyList<Entry> ranked, int winnerIdx, out bool koDecided)
        {
            var winner = ranked[winnerIdx];
            int top = EndScore(winner);
            bool tied = false;
            koDecided = true;
            // A rival already past the winner at the end: the top was not shared.
            for (int i = 0; i < ranked.Count; i++)
                if (EndScore(ranked[i]) > top) { koDecided = false; return false; }
            for (int i = 0; i < ranked.Count; i++)
            {
                if (i == winnerIdx || EndScore(ranked[i]) != top) continue;
                tied = true;
                if (!UnityEngine.Mathf.Approximately(ranked[i].EndTotal, winner.EndTotal) || winner.Kills <= ranked[i].Kills)
                    koDecided = false;
            }
            if (!tied) koDecided = false;
            return tied;
        }

        /// <summary>
        /// A tie for 1st that nothing visible settles (equal shown food and no clear KO lead; GameManager fell
        /// back to exact food or corner order): the screen says "TIED AT THE TOP!" and crowns every tied-1st bird
        /// instead of naming a winner (Maestro, round 4). False on a draw, with no winner, or a KO-decided tie.
        /// </summary>
        public static bool IsTiedAtTop(IReadOnlyList<Entry> ranked, int winnerCorner)
        {
            if (IsDraw(ranked)) return false;
            int idx = IndexOfCorner(ranked, winnerCorner);
            return idx >= 0 && SharesTop(ranked, idx, out bool koDecided) && !koDecided;
        }

        /// <summary>
        /// Which entries of <paramref name="ranked"/> wear the crown: every bird tied for 1st on a
        /// <see cref="IsTiedAtTop"/> result, otherwise only the declared winner when ranked first; nobody on a
        /// draw or when no winner is named.
        /// </summary>
        public static bool[] Crowned(IReadOnlyList<Entry> ranked, int winnerCorner)
        {
            var crowned = new bool[ranked.Count];
            if (IsDraw(ranked)) return crowned;
            int idx = IndexOfCorner(ranked, winnerCorner);
            if (idx < 0) return crowned;
            if (IsTiedAtTop(ranked, winnerCorner))
            {
                int top = EndScore(ranked[idx]);
                for (int i = 0; i < ranked.Count; i++) crowned[i] = EndScore(ranked[i]) == top;
            }
            else crowned[idx] = idx == 0;
            return crowned;
        }

        /// <summary>The food a chicken is shown with (and ranked by): whole units, rounded down.</summary>
        public static int Score(in Entry e) => (int)System.Math.Floor(e.Total);

        private static int EndScore(in Entry e) => (int)System.Math.Floor(e.EndTotal);

        /// <summary>
        /// Final order: the declared winner first, always; then the birds that shared the top with it when the match
        /// ended; then most food (as shown), the larger exact total, the lower corner. GameManager's call is
        /// authoritative: it was made when the match ended, so a rival whose deposit landed in the bank grace after
        /// that (BL-318) may show more food but never ranks above.
        /// </summary>
        public static List<Entry> Ranked(IEnumerable<Entry> entries, int winnerCorner)
        {
            var list = new List<Entry>(entries);
            // The end score shared at the top with the winner; none when the winner is unknown or was not the top.
            int winnerIdx = IndexOfCorner(list, winnerCorner);
            int? topAtEnd = winnerIdx >= 0 ? EndScore(list[winnerIdx]) : (int?)null;
            for (int i = 0; i < list.Count; i++)
                if (topAtEnd.HasValue && EndScore(list[i]) > topAtEnd.Value) topAtEnd = null;
            list.Sort((a, b) =>
            {
                bool aw = a.Corner == winnerCorner, bw = b.Corner == winnerCorner;
                if (aw != bw) return aw ? -1 : 1;
                bool at = EndScore(a) == topAtEnd, bt = EndScore(b) == topAtEnd;
                if (at != bt) return at ? -1 : 1;
                int byScore = Score(b).CompareTo(Score(a));
                if (byScore != 0) return byScore;
                int byTotal = b.Total.CompareTo(a.Total);
                if (byTotal != 0) return byTotal;
                return a.Corner.CompareTo(b.Corner);
            });
            return list;
        }

        /// <summary>
        /// Placing (1-based) of each entry of a <see cref="Ranked"/> list, competition style: equal
        /// shown food = the same place, and the next place skips (40, 20, 20, 5 -> 1, 2, 2, 4).
        /// 1st is shared only by birds level with the first entry when the match ended (BL-318).
        /// The podium step height and every medal follow the place, so tied birds stand level.
        /// </summary>
        public static int[] Places(IReadOnlyList<Entry> ranked)
        {
            var places = new int[ranked.Count];
            for (int i = 0; i < ranked.Count; i++)
            {
                if (i == 0) places[i] = 1;
                else if (places[i - 1] == 1) places[i] = EndScore(ranked[i]) == EndScore(ranked[0]) ? 1 : i + 1;
                else places[i] = Score(ranked[i]) == Score(ranked[i - 1]) ? places[i - 1] : i + 1;
            }
            return places;
        }

        /// <summary>
        /// Nobody banked anything (every shown score is 0, or nobody is listed): a draw. GameManager
        /// still names a corner (its tie-breaks), but crowning a 0 would be a lie, so the screen
        /// shows "EMPTY NESTS!" / "No winner this round." and no podium; the board still lists everyone.
        /// </summary>
        public static bool IsDraw(IReadOnlyList<Entry> ranked)
        {
            for (int i = 0; i < ranked.Count; i++) if (Score(ranked[i]) > 0) return false;
            return true;
        }

        /// <summary>"1st".."4th" from the shared hud.rank.* keys (the HUD uses the same ones).</summary>
        public static string Ordinal(int place) => UiText.Get(place switch
        {
            1 => UiKeys.HudRank1,
            2 => UiKeys.HudRank2,
            3 => UiKeys.HudRank3,
            _ => UiKeys.HudRank4,
        });

        /// <summary>
        /// The "You · 2nd" / "You · tied 1st" chip when someone else won: the local player's place
        /// (the tied form when another bird shares it). Null (no chip) when the local player won, on a
        /// draw / no winner, or when they are not listed. The controller puts it on the local player's
        /// own podium step (or the headline row off the podium), never under the winner's class tag.
        /// </summary>
        public static string YouPlaceChip(IReadOnlyList<Entry> ranked, int winnerCorner)
        {
            if (IsDraw(ranked) || IndexOfCorner(ranked, winnerCorner) < 0) return null;
            int you = -1;
            for (int i = 0; i < ranked.Count; i++) if (ranked[i].IsLocal) { you = i; break; }
            if (you < 0) return null;
            if (ranked[you].Corner == winnerCorner && !IsTiedAtTop(ranked, winnerCorner)) return null;
            var places = Places(ranked);
            bool shared = false;
            for (int i = 0; i < places.Length; i++) if (i != you && places[i] == places[you]) shared = true;
            string youName = UiText.Get(UiKeys.LabelYou), place = Ordinal(places[you]);
            if (shared) return UiText.Format(UiKeys.PostmatchYouPlaceTied, ("you", youName), ("place", place));
            return UiText.Format(UiKeys.PostmatchYouPlace, ("you", youName), ("place", place));
        }

        /// <summary>
        /// Index into the ranked list shown on each podium step, left to right: 2nd, 1st, 3rd. Steps
        /// with nobody to show are removed from the layout (display: none), so a 2-bird podium is
        /// two steps centred, not 2nd + 1st with an empty gap on the right.
        /// </summary>
        public static readonly int[] PodiumRankBySlot = { 1, 0, 2 };

        /// <summary>The KO column only earns its space once someone has knocked a chicken out.</summary>
        public static bool ShowKoColumn(IEnumerable<Entry> entries)
        {
            foreach (var e in entries) if (e.Kills > 0) return true;
            return false;
        }

        /// <summary>
        /// Whether the post-match goal note says REACHED (else TIME'S UP). It follows why the match ended
        /// (<c>GameManager.EndedOnTarget</c>), never the winner's total: a match-end prize can carry a timer win past
        /// the goal (BL-325).
        /// </summary>
        public static bool GoalNoteSaysReached(bool hasWinner, bool endedOnTarget) => hasWinner && endedOnTarget;
    }
}
