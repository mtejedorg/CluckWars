using UnityEngine;
using UnityEngine.AI;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// <see cref="IJumpTerrain"/> for the game's bot: the shared NavMesh (walls and solid piles are its holes), plus the rival base
    /// walls, which the mesh knows nothing about. One per bot.
    /// </summary>
    internal sealed class NavJumpTerrain : IJumpTerrain
    {
        private const float FromReach = 2f, ToReach = 2.5f, LandingReach = 0.25f;

        private NavMeshPath _path;   // made on first use: Unity forbids the constructor inside a MonoBehaviour's field initializer
        private readonly Vector3[] _corners = new Vector3[64];
        private KeepOutCircle[] _keepOut;
        private int _keepOutCount, _ownCorner;

        public void SetRivalWalls(KeepOutCircle[] keepOut, int count, int ownCorner)
        {
            _keepOut = keepOut;
            _keepOutCount = count;
            _ownCorner = ownCorner;
        }

        private static Vector3 World(Vector2 p) => new Vector3(p.x, 0f, p.y);
        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        // Off the mesh altogether: nothing to judge, so it reads as clear and the bot walks.
        public bool IsClear(Vector2 from, Vector2 to) =>
            !NavMesh.SamplePosition(World(from), out var start, FromReach, NavMesh.AllAreas)
            || !NavMesh.Raycast(start.position, new Vector3(to.x, start.position.y, to.y), out _, NavMesh.AllAreas);

        public Vector2 Takeoff(Vector2 from, Vector2 to)
        {
            if (!NavMesh.SamplePosition(World(from), out var start, FromReach, NavMesh.AllAreas)) return from;
            return NavMesh.Raycast(start.position, new Vector3(to.x, start.position.y, to.y), out var hit, NavMesh.AllAreas)
                ? Flat(hit.position)
                : to;
        }

        public bool CanLand(Vector2 point) =>
            NavMesh.SamplePosition(World(point), out var hit, FromReach, NavMesh.AllAreas)
            && Vector2.Distance(Flat(hit.position), point) <= LandingReach
            && JumpResolver.IsInsideArena(World(point), MapGenerator.ArenaHalfSize)
            && !BaseKeepOutRules.TryCorrect(World(point), _keepOut, _keepOutCount, _ownCorner, out _);

        public float WalkMetres(Vector2 from, Vector2 to)
        {
            _path ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(World(from), out var start, FromReach, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(World(to), out var end, ToReach, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _path)
                || _path.status != NavMeshPathStatus.PathComplete)
                return float.NaN;

            int count = _path.GetCornersNonAlloc(_corners);
            if (count >= _corners.Length) return float.NaN;   // cut short: a length of it would understate the walk
            float metres = 0f;
            for (int i = 1; i < count; i++) metres += Vector2.Distance(Flat(_corners[i - 1]), Flat(_corners[i]));
            return metres;
        }
    }
}
