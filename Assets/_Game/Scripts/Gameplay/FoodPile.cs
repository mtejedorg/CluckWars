using CluckWars.Injection;
using CluckWars.Logging;
using Fusion;
using UnityEngine;
using UnityEngine.AI;
using Zenject;

namespace CluckWars.Gameplay
{
    /// <summary>
    /// The pure arithmetic behind <see cref="FoodPile"/> (ADR 0003 Decision 2 / 2b),
    /// lifted out of the <c>NetworkBehaviour</c> so it can be unit-tested in EditMode.
    /// Every method is a total function of its arguments — no networked state, no
    /// transform, no runner. <see cref="FoodPile"/> is the only production caller and
    /// simply feeds it the current <c>Amount</c> / <c>MaxAmount</c> / serialized tunables.
    /// </summary>
    public static class FoodPileMath
    {
        /// <summary>Guards a stale serialized step count — the footprint needs at least two buckets.</summary>
        public static int ClampSteps(int steps) => Mathf.Max(2, steps);

        /// <summary>Drain floor as a fraction of max: the permanent floor, or 0 for an ordinary pile.</summary>
        public static float FloorFraction(bool isPermanent, float permanentFloorFraction) =>
            isPermanent ? Mathf.Clamp01(permanentFloorFraction) : 0f;

        /// <summary>Lowest <c>Amount</c> a drain may leave.</summary>
        public static float DrainFloor(float maxAmount, float floorFraction) => maxAmount * floorFraction;

        /// <summary>
        /// Food a chicken may actually take right now. A permanent pile still holds its
        /// floor, but that food is not collectable — crediting cargo against
        /// <c>Amount</c> instead of this is what would make the centre an infinite source.
        /// </summary>
        public static float Available(float amount, float maxAmount, float floorFraction) =>
            Mathf.Max(0f, amount - DrainFloor(maxAmount, floorFraction));

        /// <summary>
        /// Resulting <c>Amount</c> after draining up to <paramref name="requested"/> food.
        /// Over-requests clamp to whatever sits above the floor; the floor is never breached.
        /// </summary>
        public static float Drain(float amount, float maxAmount, float floorFraction, float requested)
        {
            if (requested <= 0f) return amount;

            float available = Available(amount, maxAmount, floorFraction);
            if (available <= 0f) return amount;

            float next = amount - Mathf.Min(requested, available);
            float floor = DrainFloor(maxAmount, floorFraction);
            return next < floor ? floor : next;
        }

        /// <summary>
        /// Which discrete footprint size a fill maps to.
        /// 0 = empty (no footprint at all); 1 = smallest non-empty; <paramref name="steps"/> = full.
        /// For a permanent pile the fill is normalised over its usable range <c>[floor, max]</c>,
        /// so it still spans every step instead of being pinned to the top two — that is what
        /// makes the centre's size a readout of contest intensity.
        /// </summary>
        public static int FootprintStep(float amount, float maxAmount, float floorFraction, int steps)
        {
            if (amount <= 0f) return 0;

            int s = ClampSteps(steps);
            float fill = maxAmount > 0f ? Mathf.Clamp01(amount / maxAmount) : 0f;
            float t = Mathf.Clamp01((fill - floorFraction) / Mathf.Max(1f - floorFraction, 0.0001f));

            return Mathf.Clamp(Mathf.CeilToInt(t * s), 1, s);
        }

        /// <summary>
        /// Footprint multiplier for a given step. The top step is exactly 1, i.e. the
        /// authored full footprint; lower steps shrink it toward <paramref name="minFootprintScale"/>.
        /// Accepts <paramref name="fillExponent"/> k (default 1.0; 0.4 for late-collapsing curve per GDD 3.6).
        /// </summary>
        public static float FootprintScale(int step, int steps, float minFootprintScale, float fillExponent = 1f)
        {
            int s = ClampSteps(steps);
            float u = (Mathf.Clamp(step, 1, s) - 1f) / (s - 1f);
            float uExp = fillExponent != 1f ? Mathf.Pow(u, fillExponent) : u;
            return Mathf.Lerp(Mathf.Clamp01(minFootprintScale), 1f, uExp);
        }

        /// <summary>
        /// Shortest XZ distance from a point to the surface of an axis-aligned box. Legacy: piles
        /// are ellipses since Phase 8 D9 (<see cref="PileFootprintShape.DistanceToSurfaceXZ"/>);
        /// kept as a generic helper.
        /// 0 when the point is inside the footprint. This is what makes collection
        /// <i>surface-relative</i> and therefore size-independent: a chicken pressed
        /// against a pile is always ~0.58 away (capsule radius 0.5 + controller skin
        /// 0.08) no matter how big the pile is, so growing a pile can never push a
        /// touching chicken out of range the way a centre-distance test did.
        /// </summary>
        public static float DistanceToBoxSurfaceXZ(float px, float pz, float cx, float cz, float halfX, float halfZ)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(px - cx) - Mathf.Max(0f, halfX));
            float dz = Mathf.Max(0f, Mathf.Abs(pz - cz) - Mathf.Max(0f, halfZ));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>
    /// A networked food pile. State authority owns <see cref="Amount"/>; chickens drain it
    /// via <see cref="RPC_Drain"/> from any client. Visual feedback is local
    /// (<c>FoodPileVisuals</c>) and reacts to networked-state changes.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class FoodPile : NetworkBehaviour
    {
        private const string Source = "FoodPile";

        [Tooltip("Amount of food the pile starts with and will be visually scaled against.")]
        [Min(0f)]
        [SerializeField] private float _initialAmount = 5f;

        [Tooltip("How far PAST the pile's SURFACE a chicken may stand and still collect — not a distance to the pile's centre.")]
        [Min(0.1f)]
        [SerializeField] private float _collectReach = 1.0f;

        [Header("Blocking — stocked piles are solid, so chases route around them")]
        [Tooltip("Full world-space X,Z footprint at 100% fill, in world units (GDD 3.8: 5.5x4.6 near-circular ellipse default for T1).")]
        [SerializeField] private Vector2 _footprintSize = new Vector2(5.5f, 4.6f);
        [Tooltip("Solid collider / mesh height in world units.")]
        [Min(0.8f)]
        [SerializeField] private float _blockerHeight = 1.4f;

        [Header("Footprint stepping (ADR 0003 Decision 2) — the pile shrinks as it drains")]
        [Tooltip("How many discrete footprint sizes exist between the smallest non-empty pile and a full one. Quantised on purpose to prevent NavMesh re-carve thrash.")]
        [Range(2, 8)]
        [SerializeField] private int _footprintSteps = 4;

        [Tooltip("Footprint scale of the smallest non-empty step, as a fraction of full size.")]
        [Range(0.2f, 1f)]
        [SerializeField] private float _minFootprintScale = 0.45f;

        [Tooltip("Exponent for non-linear shrink curve (width = maxWidth * fill^k). Default k = 0.4 so the pile holds its footprint longer and collapses late (GDD 3.6).")]
        [Range(0.1f, 2f)]
        [SerializeField] private float _shrinkExponent = 0.4f;

        [Header("Permanent pile (ADR 0003 Decision 2b) — only applies when IsPermanent")]
        [Tooltip("Drain floor as a fraction of MaxAmount. A permanent pile never goes below this, so it stays a solid obstacle all match. Ignored on ordinary piles.")]
        [Range(0.1f, 0.9f)]
        [SerializeField] private float _permanentFloorFraction = 0.6f;

        [Tooltip("Food per second a permanent pile regenerates back toward MaxAmount. THE most sensitive number in ADR 0003: too high and the endgame is a free farm, too low and the centre erodes to its floor in the first minute. Default ≈ one player's steady round-trip throughput (~0.5/s), so one farmer holds it steady and two or more shrink it.")]
        [Min(0f)]
        [SerializeField] private float _permanentRegenPerSecond = 0.5f;

        private static readonly System.Collections.Generic.List<FoodPile> s_activePiles = new System.Collections.Generic.List<FoodPile>();

        /// <summary>
        /// Every live food pile on this peer, in registration order. Read-only: only FoodPile adds and removes itself
        /// (Spawned / Despawned), so nothing else can leave a stale or foreign entry. Iterate by index (a
        /// <c>foreach</c> over the interface boxes its enumerator).
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<FoodPile> ActivePiles { get; } = s_activePiles.AsReadOnly();

        private static void Register(FoodPile item) => s_activePiles.Add(item);
        private static void Unregister(FoodPile item) => s_activePiles.Remove(item);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => s_activePiles.Clear();

        [Networked] public float Amount { get; set; }
        [Networked] public float MaxAmount { get; set; }

        /// <summary>
        /// Full world-space X,Z footprint at 100% fill, stamped by the spawner via
        /// <c>onBeforeSpawned</c> so every peer sizes the pile identically from tick zero.
        /// Zero means "not stamped" and falls back to the prefab's <see cref="_footprintSize"/>,
        /// so scene-placed piles and any older spawn path keep working.
        /// </summary>
        [Networked] public Vector2 FootprintSize { get; set; }

        /// <summary>
        /// Yaw (degrees about Y) of the footprint ellipse's local +X axis, stamped by the spawner via
        /// <c>onBeforeSpawned</c> and applied to the root in <see cref="Spawned"/> on every peer
        /// (Phase 8 D9: outer piles point their long axis at the arena centre). Zero = unrotated.
        /// </summary>
        [Networked] public float Yaw { get; set; }

        /// <summary>
        /// Where the spawner put this pile, stamped in <c>onBeforeSpawned</c> (<c>MapGenerator.SpawnPile</c>): Fusion does not
        /// replicate the spawn position of an object without a NetworkTransform, so every client stood every pile at the
        /// prefab's origin (<see cref="SpawnPlacement"/>).
        /// </summary>
        [Networked] public Vector3 SpawnPosition { get; set; }

        /// <summary><see cref="SpawnPosition"/> was stamped (the centre pile legitimately stands at the origin).</summary>
        [Networked] public NetworkBool HasSpawnPosition { get; set; }

        private bool _placed;

        /// <summary>
        /// Set by the spawner via <c>onBeforeSpawned</c> so it is valid from tick zero.
        /// A permanent pile clamps drains at <see cref="DrainFloor"/> and regenerates.
        /// </summary>
        [Networked] public bool IsPermanent { get; set; }

        /// <summary>
        /// Set by the spawner via <c>onBeforeSpawned</c> on the final-minute golden pile. Networked
        /// (not a field on <see cref="GameManager"/>) so the round reset can find and despawn the
        /// pile even after a host change, when the new GameManager never knew it existed.
        /// </summary>
        [Networked] public bool IsEvent { get; set; }

        /// <summary>
        /// Set by <c>MapGenerator</c> via <c>onBeforeSpawned</c> on the arena-centre pile only, so every peer
        /// agrees from tick zero which pile is "the prize". <c>FoodPileVisuals</c> draws the warm ground glow under it
        /// (Phase 8 C S1), and the Restock event gives it more than a contested pile (<see cref="RestockRules"/>).
        /// </summary>
        [Networked] public bool IsCentre { get; set; }

        /// <summary>True when the pile has no food left at all — it stops blocking and stops slowing.</summary>
        public bool IsEmpty => Amount <= 0f;

        /// <summary>Drain floor as a fraction of <see cref="MaxAmount"/>. Zero for ordinary piles.</summary>
        private float FloorFraction => FoodPileMath.FloorFraction(IsPermanent, _permanentFloorFraction);

        /// <summary>Number of discrete footprint sizes, guarded against a stale serialized 0.</summary>
        private int Steps => FoodPileMath.ClampSteps(_footprintSteps);

        /// <summary>Lowest <see cref="Amount"/> a drain may leave. Zero for ordinary piles.</summary>
        public float DrainFloor => FoodPileMath.DrainFloor(MaxAmount, FloorFraction);

        /// <summary>
        /// Food a chicken may actually take right now. Distinct from <see cref="Amount"/>:
        /// a permanent pile still holds its floor, but that food is not collectable.
        /// Callers must credit their cargo against this, not against <see cref="Amount"/>,
        /// or the centre pile becomes an infinite food source at its floor.
        /// </summary>
        public float Available => FoodPileMath.Available(Amount, MaxAmount, FloorFraction);

        /// <summary>True when there is food left to collect (as opposed to left standing).</summary>
        public bool HasCollectableFood => Available > 0f;

        /// <summary>How far past the footprint's surface a chicken may collect (and is pile-slowed). Read-only; the slow-band apron (Phase 8 D14) is drawn to this width.</summary>
        public float CollectReach => _collectReach;

        /// <summary>Authored full footprint: the networked stamp, or the prefab default when unstamped.</summary>
        private Vector2 FullFootprint
        {
            get
            {
                var stamped = FootprintSize;
                return stamped.x > 0f && stamped.y > 0f ? stamped : _footprintSize;
            }
        }

        /// <summary>
        /// The pile's world X,Z size right now — the full footprint shrunk to its current
        /// fill step. This is the single source of truth for the root scale, the blocker
        /// and every distance test, so the collider a chicken bumps into and the shape
        /// collection is measured against can never disagree.
        /// </summary>
        public Vector2 CurrentFootprint => FootprintAtStep(FootprintStep());

        /// <summary>
        /// Shortest XZ distance from <paramref name="worldPos"/> to the pile's surface — the
        /// footprint ELLIPSE, in the pile's own yaw (Phase 8 D9; it was the bounding box).
        /// 0 when the position is inside the footprint.
        /// </summary>
        public float DistanceToSurface(Vector3 worldPos) =>
            PileFootprintShape.DistanceToSurfaceXZ(worldPos, transform.position, transform.eulerAngles.y, CurrentFootprint);

        /// <summary>
        /// <see cref="DistanceToSurface"/> against the FULL footprint: the largest surface any peer's replica of this pile
        /// can show, so never further than the distance a requester measured on its own (possibly staler) replica.
        /// </summary>
        private float DistanceToFullSurface(Vector3 worldPos) =>
            PileFootprintShape.DistanceToSurfaceXZ(worldPos, transform.position, transform.eulerAngles.y, FullFootprint);

        /// <summary>
        /// True when a chicken standing at <paramref name="worldPos"/> is close enough to
        /// the pile's SURFACE to drain it. Replaces the old centre-distance test, which
        /// silently stopped firing as soon as a pile grew wider than its collect radius.
        /// </summary>
        public bool IsWithinCollectRange(Vector3 worldPos) => DistanceToSurface(worldPos) <= _collectReach;

        /// <summary>
        /// The point a mover should walk to in order to reach this pile: the spot on the
        /// pile's surface nearest <paramref name="from"/>, pushed <paramref name="standoff"/>
        /// outward so the target sits on walkable ground instead of inside the solid blocker.
        /// Never returns NaN and never returns the pile's centre — a mover already inside or
        /// exactly on the footprint is sent out through its nearest face.
        /// </summary>
        public Vector3 SurfaceApproachPoint(Vector3 from, float standoff) =>
            PileFootprintShape.ApproachPoint(from, transform.position, transform.eulerAngles.y, CurrentFootprint, standoff);

        private ILogService _log;
        private GameObject _blocker;
        private int _appliedFootprintStep = -1;

        [Inject]
        public void Construct(ILogService log) => _log = log;

        public override void Spawned()
        {
            Register(this);
            SelfInject.Ensure(this, _log != null);

            // Every peer applies the stamped yaw (and, off the authority, the stamped position) itself — the root has no
            // NetworkTransform, and the collider, carve and visuals all hang off this one transform.
            if (HasStateAuthority && !HasSpawnPosition)
            {
                SpawnPosition = transform.position;
                HasSpawnPosition = true;
            }
            ApplySpawnPosition();
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);

            CreateBlocker();

            if (HasStateAuthority)
            {
                // Only seed the prefab default if the spawner didn't preset Amount /
                // MaxAmount via onBeforeSpawned (e.g., MapGenerator wants a bigger
                // center pile than the small ones around it).
                if (MaxAmount <= 0f)
                {
                    Amount = _initialAmount;
                    MaxAmount = _initialAmount;
                }
                _log?.Debug(Source, $"{name}: Spawned. Amount={Amount}/{MaxAmount}. " +
                    $"Footprint={FullFootprint.x:0.0}×{FullFootprint.y:0.0} at full. " +
                    $"Permanent={IsPermanent} (floor={DrainFloor:0.0}, regen={_permanentRegenPerSecond}/s).");
            }

            // Fusion pools NetworkObjects — clear the cached step so the footprint is
            // re-applied for this life, then size the pile before its first frame.
            _appliedFootprintStep = -1;
            ApplyFootprint();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _placed = false;   // pooled: the next life re-applies its own stamp
            Unregister(this);
        }

        /// <summary>
        /// Regenerates a permanent pile back toward <see cref="MaxAmount"/>. Ordinary piles
        /// never refill — the map's density dropping over the match is the ADR 0003 pillar.
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            if (!IsPermanent || _permanentRegenPerSecond <= 0f) return;
            if (MaxAmount <= 0f || Amount >= MaxAmount) return;

            Amount = Mathf.Min(MaxAmount, Amount + _permanentRegenPerSecond * Runner.DeltaTime);
        }

        /// <summary>
        /// Solid ellipse prism + NavMesh carve, built in code so the prefab needs no re-authoring
        /// (Phase 8 D9; it was one box the size of the footprint's bounding box, which stood
        /// 0.7-1.5 m proud of the visible oval at the diagonals). Local on every peer — Amount is
        /// networked, so all peers agree on whether the pile blocks.
        /// </summary>
        /// <remarks>
        /// Both shapes are authored in UNIT space (radius 0.5, y 0..1) and get their world size
        /// purely from the root's non-uniform scale (see <see cref="ApplyFootprint"/>), which
        /// stretches the unit circle into the footprint ellipse. The collider is a convex
        /// <see cref="MeshCollider"/> on <see cref="PileFootprintShape.UnitPrism"/> (PhysX scales a
        /// convex mesh non-uniformly; a CapsuleCollider would snap to its larger lateral axis and
        /// come out round). <see cref="NavMeshObstacle"/> only offers a box or a capsule, so the
        /// carve is a staircase of <see cref="PileFootprintShape.CarveBoxCount"/> nested boxes,
        /// one obstacle per child, within ~4 % of the semi-major axis of the same ellipse.
        /// </remarks>
        private void CreateBlocker()
        {
            if (_blocker != null) return;
            _blocker = new GameObject("Blocker");
            _blocker.transform.SetParent(transform, worldPositionStays: false);
            _blocker.transform.localPosition = Vector3.zero;
            _blocker.transform.localRotation = Quaternion.identity;

            var hull = _blocker.AddComponent<MeshCollider>();
            hull.sharedMesh = PileFootprintShape.UnitPrism;
            hull.convex = true;

            var unitCentre = new Vector3(0f, 0.5f, 0f);
            var boxes = PileFootprintShape.CarveBoxHalfExtents();
            for (int i = 0; i < boxes.Length; i++)
            {
                var child = new GameObject($"Carve{i}");
                child.transform.SetParent(_blocker.transform, worldPositionStays: false);
                var carve = child.AddComponent<NavMeshObstacle>();
                carve.shape = NavMeshObstacleShape.Box;
                carve.size = new Vector3(boxes[i].x * 2f, 1f, boxes[i].y * 2f);
                carve.center = unitCentre;
                carve.carving = true;
            }
        }

        public override void Render()
        {
            if (!_placed) ApplySpawnPosition();
            ApplyFootprint();
        }

        /// <summary>Moves a non-authority copy to the spawner's position (<see cref="SpawnPlacement"/>); retried from Render until stamped.</summary>
        private void ApplySpawnPosition()
        {
            if (SpawnPlacement.ProxyMustMove(HasStateAuthority, HasSpawnPosition, SpawnPosition, transform.position))
                transform.position = SpawnPosition;
            _placed = HasStateAuthority || HasSpawnPosition;
        }

        /// <summary>
        /// Which discrete footprint size the pile's current fill maps to.
        /// 0 = empty (no footprint at all); 1 = smallest non-empty; <c>_footprintSteps</c> = full.
        /// For a permanent pile the fill is normalised over its usable range
        /// <c>[floor, max]</c>, so it still spans every step instead of being pinned to the
        /// top two — that is what makes the centre's size a readout of contest intensity.
        /// </summary>
        private int FootprintStep() =>
            FoodPileMath.FootprintStep(Amount, MaxAmount, FloorFraction, _footprintSteps);

        /// <summary>Footprint multiplier for a given step. The top step is exactly the authored size.</summary>
        private float FootprintScale(int step) =>
            FoodPileMath.FootprintScale(step, _footprintSteps, _minFootprintScale, _shrinkExponent);

        /// <summary>World X,Z size of the pile at a given fill step.</summary>
        private Vector2 FootprintAtStep(int step)
        {
            float s = FootprintScale(step);
            var full = FullFootprint;
            return new Vector2(full.x * s, full.y * s);
        }

        /// <summary>
        /// Local, driven entirely by the networked <see cref="Amount"/> — every peer computes
        /// the same footprint with no extra state. Early-outs unless the step actually changed:
        /// the root scale drives the carving NavMeshObstacle, and re-carving per frame would
        /// thrash <c>NavMesh.CalculatePath</c> for the bots.
        /// </summary>
        /// <remarks>
        /// The scale is NON-uniform: X and Z carry the footprint, Y carries the fixed
        /// blocker height. Draining a pile therefore shrinks its footprint without also
        /// flattening (or, for the centre island, without turning it into a tower).
        /// </remarks>
        private void ApplyFootprint()
        {
            int step = FootprintStep();
            if (step == _appliedFootprintStep) return;
            _appliedFootprintStep = step;

            var size = FootprintAtStep(step);
            transform.localScale = new Vector3(size.x, _blockerHeight, size.y);

            // Empty piles stop blocking (the leftover stub is walkable, and the
            // NavMesh un-carves); refilled piles (match restart) turn solid again.
            // A permanent pile never reaches step 0, so it always blocks.
            bool shouldBlock = step > 0;
            if (_blocker != null && _blocker.activeSelf != shouldBlock)
                _blocker.SetActive(shouldBlock);

            if (_log != null && _log.IsEnabled(Logging.LogLevel.Verbose))
            {
                _log.Verbose(Source, $"{name}: footprint step {step}/{Steps} " +
                    $"({size.x:0.00}×{size.y:0.00} world, blocking={shouldBlock}) at {Amount:0.0}/{MaxAmount}.");
            }
        }

        /// <summary>
        /// Asks the pile's state authority to remove up to <paramref name="amount"/> food for the chicken whose
        /// cargo is <paramref name="peckerCargoId"/> (<c>ChickenCargo.RequestPeck</c>). The pecker has credited
        /// nothing: the pile removes what is really left above <see cref="DrainFloor"/> and reports that amount
        /// back (<c>ChickenCargo.RPC_SettlePeck</c>), zero included, so two peckers on the last grain share it.
        /// </summary>
        /// <remarks>
        /// Nothing is drained for a cargo that does not resolve or that the sender does not own: the report would
        /// have nobody to credit, and the food would simply vanish. For a cargo the sender does own, the request is
        /// held to one bite of that chicken's class and to a chicken standing at the pile
        /// (<see cref="FoodTransferRules.ServePeck"/>), so one client cannot empty every pile from its spawn; a
        /// refusal still reports zero for <paramref name="requestId"/>, which closes the pecker's request.
        /// </remarks>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Drain(float amount, NetworkBehaviourId peckerCargoId, ushort requestId, RpcInfo info = default)
        {
            if (Runner == null || !Runner.TryFindBehaviour(peckerCargoId, out ChickenCargo pecker) ||
                !RpcClaim.SenderSpeaksFor(pecker, info))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_Drain({amount:0.00}) from {info.Source} - {peckerCargoId} is not a chicken it speaks for.");
                return;
            }

            // The pecker passed PeckAbilitySO.FindPile on its own peer, on its own position and its own replica of this
            // pile. This peer may be looking at an older position (a remote chicken's proxy is still arriving) and at a
            // footprint that has shrunk since, so the bound is never tighter than that check: the floored latency for a
            // remote sender (its measured RTT reads 0 in Shared Mode), none for a local one, and the full footprint.
            float latency = ChickenCombat.SenderLatency(Runner, info);
            float driftSpeed = ChickenCargo.DriftSpeed(pecker.GetComponent<ChickenController>());
            float distance = DistanceToFullSurface(pecker.transform.position);
            bool inReach = FoodTransferRules.IsWithinPeckReach(distance, _collectReach, driftSpeed, latency);

            float actual = FoodTransferRules.ServePeck(amount, pecker.MaxPeck, inReach, Amount, MaxAmount, FloorFraction, out float next);
            if (actual > 0f)
            {
                Amount = next;
                if (_log != null && _log.IsEnabled(Logging.LogLevel.Verbose))
                {
                    _log.Verbose(Source, $"{name}: drained {actual:0.00} → {Amount:0.0}/{MaxAmount} (floor {DrainFloor:0.0}).");
                }
            }
            else if (!inReach && DrainRejectionLimiter.Allow(info.Source, out string held))
            {
                _log?.Warn(Source, $"{name}: rejected RPC_Drain({amount:0.00}) from {info.Source} - {pecker.name} is {distance:0.0} m from the pile, " +
                    $"past its {_collectReach:0.0} m reach plus {StealRules.RangeMargin(driftSpeed, latency):0.00} m of drift." + held);
            }

            pecker.RPC_SettlePeck(actual, Id, requestId);
        }

        // One out-of-reach line per sender per 2 s, shared by every pile.
        private static readonly RpcRejectionLimiter DrainRejectionLimiter = new RpcRejectionLimiter();
    }
}
