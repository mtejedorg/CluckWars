using Fusion;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// <see cref="ChickenController"/>'s public nameplate: the two strings a rival may show next to this chicken in the
    /// waiting room and on the results screen (D5b). Purely cosmetic: nothing in gameplay reads it.
    /// </summary>
    /// <remarks>
    /// <b>Authority.</b> In Shared Mode each human spawns its own chicken, so the owner is the only state authority of
    /// this object and the one writer: <see cref="StampPlate"/> runs once, from <c>MatchBootstrapper</c>'s
    /// <c>onBeforeSpawned</c> (ARCH-NET-12), so the plate replicates from the first tick and a late joiner gets it with
    /// the object's state. No RPC and no master involvement; bots are spawned by the master and never stamped.
    /// <para>
    /// <b>What crosses the wire.</b> A generated name (at most 24 ASCII characters) and a record key naming the title
    /// (a key, never prose). A receiver trusts neither: it shows the name only if it matches its own generated-name word
    /// lists and the title only if the key is one of its own records (<c>MatchStandings.PlateLabel</c> /
    /// <c>PlateTitle</c>), so no free text from a peer is ever displayed. Two <c>NetworkString&lt;_32&gt;</c> are
    /// about 264 bytes of state per chicken, replicated once.
    /// </para>
    /// </remarks>
    public sealed partial class ChickenController
    {
        /// <summary>Characters a plate string may hold: the capacity of <c>NetworkString&lt;_32&gt;</c>.</summary>
        public const int PlateCapacity = 32;

        /// <summary>The owner's generated display name, or empty (no plate). Written once, before spawn.</summary>
        [Networked] public NetworkString<_32> PlateName { get; private set; }

        /// <summary>The key of the record whose title the owner wears, or empty. A key, never display text.</summary>
        [Networked] public NetworkString<_32> PlateTitleKey { get; private set; }

        /// <summary>
        /// Writes the plate. Call it only from <c>onBeforeSpawned</c> on the owner's own chicken. Returns false and writes
        /// nothing when a string does not fit (longer than <see cref="PlateCapacity"/> or not printable ASCII): the plate
        /// then stays empty and rivals see the "P{n}" tag. It cannot log itself, <c>Spawned()</c> has not run yet, so the
        /// caller reports a false.
        /// </summary>
        internal bool StampPlate(string name, string titleKey)
        {
            name ??= string.Empty;
            titleKey ??= string.Empty;
            if (!FitsPlate(name) || !FitsPlate(titleKey)) return false;

            PlateName = name;
            PlateTitleKey = titleKey;
            return true;
        }

        /// <summary>
        /// The plate as replicated, for the overlays. False (both empty) when this chicken is not spawned yet or any more.
        /// The values are raw peer input: the caller validates them before showing anything.
        /// </summary>
        public bool TryReadPlate(out string name, out string titleKey)
        {
            name = titleKey = string.Empty;
            if (Object == null || !Object.IsValid) return false;

            name = PlateName.ToString();
            titleKey = PlateTitleKey.ToString();
            return true;
        }

        internal static bool FitsPlate(string text)
        {
            if (text.Length > PlateCapacity) return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < ' ' || text[i] > '~') return false;
            }
            return true;
        }
    }
}
