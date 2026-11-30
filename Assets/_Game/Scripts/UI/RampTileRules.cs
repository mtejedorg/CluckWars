namespace CluckWars.UI
{
    /// <summary>What a PICK YOUR BIRD class tile draws in its top-left corner. At most one mark, never two.</summary>
    public enum TileCornerMark
    {
        None,

        /// <summary>The ramp has not opened this class.</summary>
        Locked,

        /// <summary>The class has a kit on offer (the ramp's choice step): the player can open it by playing a round.</summary>
        New,

        /// <summary>The mastery ring, with the class level inside.</summary>
        Mastery,
    }

    /// <summary>
    /// The corner rule of a class tile (BL-238). The top-right corner belongs to the selected check alone, so the
    /// ring that used to sit under it moves to the top-left, which is shared by the three marks below in a fixed
    /// order of importance. Pure: no Unity objects.
    /// </summary>
    public static class RampTileRules
    {
        /// <summary>
        /// The one mark the top-left slot shows: LOCKED, else NEW, else the mastery ring once the class level is above
        /// zero, else nothing. <paramref name="masteryLevel"/> is zero while the journal has not loaded.
        /// </summary>
        public static TileCornerMark TopLeft(bool locked, bool hasOffer, int masteryLevel)
        {
            if (locked) return TileCornerMark.Locked;
            if (hasOffer) return TileCornerMark.New;
            return masteryLevel > 0 ? TileCornerMark.Mastery : TileCornerMark.None;
        }
    }
}
