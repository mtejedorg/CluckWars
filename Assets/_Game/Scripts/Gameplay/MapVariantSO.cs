using System;
using UnityEngine;

namespace CluckWars.Gameplay
{
    /// <summary>A straight wall between two XZ points (world metres), <see cref="MapVariantSO.WallThickness"/> thick.</summary>
    [Serializable]
    public struct MapVariantWall
    {
        public Vector2 A;
        public Vector2 B;
    }

    /// <summary>A solid axis-aligned block between two XZ corners (world metres): fills space no chicken may reach.</summary>
    [Serializable]
    public struct MapVariantBlock
    {
        public Vector2 Min;
        public Vector2 Max;
    }

    /// <summary>
    /// A test arena layered over the baked map (Maestro, 2026-12-04, fun diagnosis H1: more walls so chickens meet). Picked per
    /// build through <c>MapGenerator</c>'s test variant slot (none in the shipped scene). Read by the game, which builds the walls
    /// and blocks on every peer, moves the bases and piles, and rebuilds the NavMesh, and by the Balance Oracle's
    /// <c>Map variants</c> run, so the simulator and the game play one geometry.
    /// </summary>
    /// <remarks>
    /// Positions are world XZ as <see cref="Vector2"/> (x, z). Seat order is the game's corner order: seat i + 1 is seat i turned +90
    /// degrees about Y ((x, z) -> (-z, x)); contested edge e lies between seat e and seat e + 1. Programmer art: the walls are tinted
    /// boxes. Written by <c>tools/maps/map_variants.py</c>; edit the script, not the asset.
    /// </remarks>
    [CreateAssetMenu(fileName = "MapVariant", menuName = "Cluck Wars/Map Variant")]
    public sealed class MapVariantSO : ScriptableObject
    {
        public const int Seats = 4;

        [Tooltip("Shown in the log and the Oracle report.")]
        public string DisplayName = "Map variant";

        [Tooltip("The sketch this comes from and what it is meant to test.")]
        [TextArea(2, 6)]
        public string Notes;

        [Tooltip("Switch off the baked pinwheel (arms, their colliders), the floor marks and the scatter cover of the Map scene.")]
        public bool HidePinwheel;

        [Tooltip("Extra walls, built on every peer.")]
        public MapVariantWall[] Walls = Array.Empty<MapVariantWall>();

        [Tooltip("Solid blocks, built on every peer: the space a shaped arena takes out of the square.")]
        public MapVariantBlock[] Blocks = Array.Empty<MapVariantBlock>();

        [Tooltip("Thickness of every wall here. Matches MapGenerator's wall thickness so the Oracle's single clearance holds.")]
        [Min(0.1f)]
        public float WallThickness = 0.7f;

        [Tooltip("Height of the walls and blocks: the interior terrain height, above the NavMesh step.")]
        [Min(0.8f)]
        public float Height = 1.4f;

        [Tooltip("Move the bases and the outer piles to the positions below. Off: the shipped positions.")]
        public bool OverridePlaces;

        [Tooltip("Base (and spawn) of each seat, by corner index.")]
        public Vector2[] Bases = new Vector2[Seats];

        [Tooltip("Personal pile of each seat, by corner index.")]
        public Vector2[] PersonalPiles = new Vector2[Seats];

        [Tooltip("Contested pile of each edge; edge e lies between seat e and seat e + 1.")]
        public Vector2[] ContestedPiles = new Vector2[Seats];

        /// <summary>True when the place override is on and every array holds one position per seat.</summary>
        public bool HasPlaces =>
            OverridePlaces && Bases != null && Bases.Length == Seats && PersonalPiles != null && PersonalPiles.Length == Seats
            && ContestedPiles != null && ContestedPiles.Length == Seats;

        public static Vector3 ToWorld(Vector2 xz) => new Vector3(xz.x, 0f, xz.y);
    }
}
