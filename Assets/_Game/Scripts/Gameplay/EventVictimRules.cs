using System.Collections.Generic;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// The victims one replicated one-shot event names (BL-313): a plain value list of at most <see cref="Capacity"/> entries, in hit order. Four fields and
    /// a count, no array, so it costs no allocation. <c>default</c> is the empty list. Filled only through <see cref="EventVictimRules.Note{T}"/>.
    /// </summary>
    public struct EventVictims<T>
    {
        /// <summary>Entries the list holds: one per slot of the replicated array behind it (<c>EnforcerDebts.Slots</c>).</summary>
        public const int Capacity = 4;

        private T _first, _second, _third, _fourth;

        /// <summary>Victims listed.</summary>
        public int Count { get; private set; }

        /// <summary>The <paramref name="index"/>-th victim; <c>default</c> outside 0 to <see cref="Count"/> - 1.</summary>
        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= Count) return default;
                switch (index)
                {
                    case 0: return _first;
                    case 1: return _second;
                    case 2: return _third;
                    default: return _fourth;
                }
            }
        }

        /// <summary>True when <paramref name="victim"/> is listed.</summary>
        public bool Contains(T victim)
        {
            for (int i = 0; i < Count; i++)
                if (EqualityComparer<T>.Default.Equals(this[i], victim)) return true;
            return false;
        }

        /// <summary>Appends <paramref name="victim"/>; false when the list is full. Only the rule calls this.</summary>
        internal bool TryAdd(T victim)
        {
            switch (Count)
            {
                case 0: _first = victim; break;
                case 1: _second = victim; break;
                case 2: _third = victim; break;
                case 3: _fourth = victim; break;
                default: return false;
            }
            Count++;
            return true;
        }
    }

    /// <summary>
    /// Which victims a one-shot event names when several are hit at once (BL-313): the observer raises the event once per listed victim, so the list
    /// gathers every victim of one stamp (the simulation tick on the authority, the rendered frame in presentation). Pure, tested.
    /// </summary>
    public static class EventVictimRules
    {
        /// <summary>
        /// The list after <paramref name="victim"/> was hit at <paramref name="stamp"/>. A stamp other than <paramref name="lastStamp"/> starts the list over
        /// with only this victim; the same stamp appends it unless it is already listed. <paramref name="fits"/> is false only when the list is full and the
        /// victim is not in it; the list then comes back unchanged.
        /// </summary>
        public static EventVictims<T> Note<T>(EventVictims<T> named, int lastStamp, int stamp, T victim, out bool fits)
        {
            if (stamp != lastStamp) named = default;
            fits = named.Contains(victim) || named.TryAdd(victim);
            return named;
        }
    }
}
