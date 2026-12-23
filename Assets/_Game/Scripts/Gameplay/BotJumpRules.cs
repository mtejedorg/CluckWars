using UnityEngine;

namespace CluckWars.Gameplay
{
    /// <summary>What a chicken with a Jump does about the obstacle between it and its target (<see cref="BotJumpRules.Plan"/>).</summary>
    public enum JumpPlan : byte
    {
        /// <summary>Walk the ordinary route.</summary>
        Walk,
        /// <summary>Walk straight at the obstacle: the Jump is worth casting from the takeoff point.</summary>
        Approach,
        /// <summary>Cast the Jump now.</summary>
        Jump,
    }

    /// <summary>What the game's bot steers this tick while it has a Jump (<see cref="BotJumpRules.DuringJump"/>).</summary>
    public enum JumpTick : byte
    {
        /// <summary>No dash of this rule is running: face, arrive and walk as usual (a Jump cast any other way too).</summary>
        Normal,
        /// <summary>Keep steering along the dash, whatever the bot would face or call arrived.</summary>
        Dash,
        /// <summary>The dash has reached its landing point: no steering until the Jump ends.</summary>
        Stop,
    }

    /// <summary>
    /// The ground <see cref="BotJumpRules"/> reads, in planar (x, z) metres. The game answers from the NavMesh, the match simulator from
    /// its wall segments.
    /// </summary>
    public interface IJumpTerrain
    {
        /// <summary>True when a chicken can walk the straight segment.</summary>
        bool IsClear(Vector2 from, Vector2 to);
        /// <summary>The farthest point of the segment a chicken can walk to in a straight line.</summary>
        Vector2 Takeoff(Vector2 from, Vector2 to);
        /// <summary>True when a chicken may end a jump there.</summary>
        bool CanLand(Vector2 point);
        /// <summary>Length of the walking route around obstacles; NaN when there is none to compare with.</summary>
        float WalkMetres(Vector2 from, Vector2 to);
    }

    /// <summary>
    /// When a bot casts Jump (BL-344): one pure rule for the game's <c>BotController</c> and the match simulator, so the two stay comparable.
    /// It jumps when something blocks the straight line, the dash from here lands beyond it, and jumping is at least
    /// <see cref="MinSavedMetres"/> shorter than walking around.
    /// </summary>
    public static class BotJumpRules
    {
        /// <summary>Metres a jump must save over the walking route to be worth the cast (about a quarter of a second at a class's speed).</summary>
        public const float MinSavedMetres = 3f;

        /// <summary>Seconds a plan is kept before it is asked again (a think's length): the walking routes it compares are not free to measure.</summary>
        public const float ReplanSeconds = 0.25f;

        /// <summary>Takeoff points nearer than this are "here".</summary>
        private const float Here = 0.05f;

        /// <summary>Metres one dash covers.</summary>
        public static float DashMetres(float moveSpeed, float speedMultiplier, float seconds) => moveSpeed * speedMultiplier * seconds;

        /// <summary>True when the route through the jump is enough shorter than the walk. False when there is no walk to compare with.</summary>
        public static bool Saves(float walkMetres, float viaJumpMetres) => walkMetres - viaJumpMetres >= MinSavedMetres;

        /// <summary>Where a dash from <paramref name="takeoff"/> towards <paramref name="to"/> is planned to end: never past the target.</summary>
        public static Vector2 Landing(Vector2 takeoff, Vector2 to, float dashMetres)
        {
            Vector2 line = to - takeoff;
            float length = line.magnitude;
            return dashMetres >= length ? to : takeoff + line / length * dashMetres;
        }

        /// <param name="ruleDash">The running Jump is one <see cref="Plan"/> asked for.</param>
        /// <param name="direction">The direction of that dash, stored when it was cast.</param>
        /// <param name="landing">Its planned end (<see cref="Landing"/>), stored when it was cast.</param>
        public static JumpTick DuringJump(bool ruleDash, bool jumpActive, Vector2 position, Vector2 direction, Vector2 landing)
        {
            if (!ruleDash || !jumpActive) return JumpTick.Normal;
            return Vector2.Dot(landing - position, direction) > 0f ? JumpTick.Dash : JumpTick.Stop;
        }

        /// <param name="ready">The chicken has the Jump, it is off cooldown and it may cast it now.</param>
        /// <param name="takeoff">Where to walk to for <see cref="JumpPlan.Approach"/>; otherwise <paramref name="from"/>.</param>
        public static JumpPlan Plan(IJumpTerrain terrain, Vector2 from, Vector2 to, float dashMetres, bool ready, out Vector2 takeoff)
        {
            takeoff = from;
            if (!ready || dashMetres <= 0f || terrain.IsClear(from, to)) return JumpPlan.Walk;

            float walk = terrain.WalkMetres(from, to);
            if (!Saves(walk, Vector2.Distance(from, to))) return JumpPlan.Walk;   // the straight line is the least any jump route costs

            if (Works(terrain, from, from, to, dashMetres, walk)) return JumpPlan.Jump;

            Vector2 near = terrain.Takeoff(from, to);
            if (Vector2.Distance(from, near) <= Here || !Works(terrain, from, near, to, dashMetres, walk)) return JumpPlan.Walk;
            takeoff = near;
            return JumpPlan.Approach;
        }

        // A dash from takeoff towards the target crosses something, lands legally and saves enough.
        private static bool Works(IJumpTerrain terrain, Vector2 from, Vector2 takeoff, Vector2 to, float dashMetres, float walk)
        {
            Vector2 line = to - takeoff;
            float length = line.magnitude;
            if (length <= Here) return false;
            float dash = Mathf.Min(dashMetres, length);
            Vector2 landing = Landing(takeoff, to, dashMetres);
            if (terrain.IsClear(takeoff, landing) || !terrain.CanLand(landing)) return false;
            float rest = dash < length ? terrain.WalkMetres(landing, to) : 0f;
            return Saves(walk, Vector2.Distance(from, takeoff) + dash + rest);
        }
    }
}
