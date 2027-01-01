using System.Collections.Generic;
using System.Text.RegularExpressions;
using CluckWars.Abilities;
using CluckWars.Gameplay;
using Fusion;
using NUnit.Framework;
using Assert = NUnit.Framework.Assert;

namespace CluckWars.Tests
{
    /// <summary>
    /// BL-313: when one cast hits several rivals in a tick, FRESH! and the debt pop show once per victim. The list rule is pure, the observer runs over
    /// plain snapshots (no runner), and the authority's use of the rule is a source guard.
    /// </summary>
    public sealed class EventVictimRulesTests
    {
        private const string DebtsPath = "Assets/_Game/Scripts/Gameplay/EnforcerDebts.cs";

        private static EventVictims<int> Note(EventVictims<int> named, int lastStamp, int stamp, int victim) =>
            EventVictimRules.Note(named, lastStamp, stamp, victim, out _);

        private static List<int> Listed(EventVictims<int> named)
        {
            var list = new List<int>();
            for (int i = 0; i < named.Count; i++) list.Add(named[i]);
            return list;
        }

        [Test]
        public void TwoVictimsOfOneStamp_AreBothListed_InHitOrder()
        {
            var named = Note(default, -1, 10, 7);
            named = Note(named, 10, 10, 3);
            CollectionAssert.AreEqual(new[] { 7, 3 }, Listed(named));
        }

        [Test]
        public void ALaterStamp_StartsTheListOver()
        {
            var named = Note(default, -1, 10, 7);
            named = Note(named, 10, 10, 3);
            named = Note(named, 10, 11, 5);
            CollectionAssert.AreEqual(new[] { 5 }, Listed(named));
            Assert.IsFalse(named.Contains(7));
        }

        [Test]
        public void TheSameVictimTwiceInOneStamp_IsListedOnce_AndFits()
        {
            var named = Note(default, -1, 10, 7);
            named = EventVictimRules.Note(named, 10, 10, 7, out bool fits);
            Assert.IsTrue(fits);
            CollectionAssert.AreEqual(new[] { 7 }, Listed(named));
        }

        [Test]
        public void TheList_HoldsEveryRivalOfAFullRoom_AndReportsOneTooMany()
        {
            var match = TestAssets.Load<MatchConfigSO>(TestAssets.MatchConfigPath);
            Assert.AreEqual(EnforcerDebts.Slots, EventVictims<int>.Capacity, "the list and the replicated array behind it are the same size");

            var named = default(EventVictims<int>);
            int rivals = match.MaxPlayers - 1;
            for (int v = 1; v <= rivals; v++)
            {
                named = EventVictimRules.Note(named, 1, 1, v, out bool fits);
                Assert.IsTrue(fits, $"rival {v} of a full room");
            }
            Assert.AreEqual(rivals, named.Count);
            for (int v = 1; v <= rivals; v++) Assert.IsTrue(named.Contains(v));

            for (int v = rivals + 1; v <= EventVictims<int>.Capacity; v++) named = Note(named, 1, 1, v);
            var full = Listed(named);
            named = EventVictimRules.Note(named, 1, 1, EventVictims<int>.Capacity + 1, out bool overflow);
            Assert.IsFalse(overflow);
            CollectionAssert.AreEqual(full, Listed(named), "a full list comes back unchanged");
        }

        [Test]
        public void AnIndexOutsideTheList_ReadsDefault()
        {
            var named = Note(default, -1, 10, 7);
            Assert.AreEqual(0, named[-1]);
            Assert.AreEqual(0, named[1]);
        }

        // ---- the observer ----

        private static NetworkBehaviourId Id(int behaviour) => new NetworkBehaviourId { Behaviour = behaviour };

        private static EventVictims<NetworkBehaviourId> Victims(params NetworkBehaviourId[] ids)
        {
            var named = default(EventVictims<NetworkBehaviourId>);
            foreach (var id in ids) named = EventVictimRules.Note(named, 1, 1, id, out _);
            return named;
        }

        private static ChickenEventSnapshot Fresh(byte id, params NetworkBehaviourId[] victims) =>
            new ChickenEventSnapshot { HasDebts = true, FreshHitEventId = id, FreshHitVictims = Victims(victims) };

        private static ChickenEventSnapshot Gained(byte id, params NetworkBehaviourId[] victims) =>
            new ChickenEventSnapshot { HasDebts = true, DebtEventId = id, DebtGainedVictims = Victims(victims) };

        [Test]
        public void TheObserver_RaisesFreshHit_OncePerVictim()
        {
            var events = new ChickenLocalEvents();
            var seen = new List<NetworkBehaviourId>();
            events.FreshHit += e => seen.Add(e.Victim);
            events.Observe(Fresh(0));

            events.Observe(Fresh(2, Id(1), Id(2)));
            CollectionAssert.AreEqual(new[] { Id(1), Id(2) }, seen);

            seen.Clear();
            events.Observe(Fresh(2, Id(1), Id(2)));
            Assert.IsEmpty(seen, "an unchanged id raises nothing");

            events.Observe(Fresh(3, Id(3)));
            CollectionAssert.AreEqual(new[] { Id(3) }, seen);
        }

        [Test]
        public void TheObserver_RaisesDebtGained_OncePerVictim()
        {
            var events = new ChickenLocalEvents();
            var seen = new List<NetworkBehaviourId>();
            events.DebtGained += e => seen.Add(e.Victim);
            events.Observe(Gained(0));

            events.Observe(Gained(2, Id(1), Id(2)));
            CollectionAssert.AreEqual(new[] { Id(1), Id(2) }, seen);

            seen.Clear();
            events.Observe(Gained(2, Id(1), Id(2)));
            Assert.IsEmpty(seen, "an unchanged id raises nothing");

            events.Observe(Gained(3, Id(3)));
            CollectionAssert.AreEqual(new[] { Id(3) }, seen);
        }

        [Test]
        public void ALateJoiner_InheritingIdsAndVictims_RaisesNothing()
        {
            var events = new ChickenLocalEvents();
            int raised = 0;
            events.FreshHit += _ => raised++;
            events.DebtGained += _ => raised++;
            var s = new ChickenEventSnapshot
            {
                HasDebts = true,
                FreshHitEventId = 9, FreshHitVictims = Victims(Id(1), Id(2)),
                DebtEventId = 4, DebtGainedVictims = Victims(Id(1)),
            };
            events.Observe(in s);
            events.Observe(in s);
            Assert.AreEqual(0, raised);
        }

        // ---- the authority ----

        [Test]
        public void EnforcerDebts_NamesVictimsThroughTheRule_PerSimulationTick()
        {
            string src = RuntimeSourceGuardTests.Code(DebtsPath);
            StringAssert.Contains("EventVictimRules.Note(", src);
            StringAssert.Contains("Runner.Tick.Raw", src);
            StringAssert.DoesNotContain("FreshHitVictim {", src);
            StringAssert.DoesNotContain("DebtGainedVictim {", src);
            foreach (var list in new[] { "FreshHitVictims", "DebtGainedVictims" })
                Assert.AreEqual(1, Regex.Matches(src, @"\[Networked, Capacity\(Slots\)\] private NetworkArray<NetworkBehaviourId> " + list + @"\b").Count, $"{list} is networked, once");
        }
    }
}
