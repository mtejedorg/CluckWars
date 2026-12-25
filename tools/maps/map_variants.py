"""Writes the test map variants (MapVariantSO assets) for fun diagnosis H1 (Maestro, 2026-12-04).

Run from the repo root:  python -I tools/maps/map_variants.py
The assets are generated: edit the numbers here, re-run, commit both. Positions are world XZ in metres. Seat order is the game's
corner order (seat i+1 = seat i turned +90 degrees about Y, (x, z) -> (-z, x)); contested edge e lies between seat e and seat e+1.
The sketches and the simulator comparison these come from: the "Híbridos de mapa" page, variants 3, 4 and 6.
"""
import math, os, sys

SCRIPT_GUID = "c76ed382311b4f7f9503a76ec66004c1"   # Assets/_Game/Scripts/Gameplay/MapVariantSO.cs.meta
OUT = "Assets/_Game/Resources/MapVariants"
HALF = 25.65                 # arena half side (MapGenerator._planeSize / 2)
FENCE_R, GATE = 8.0, 4.0     # fence round the centre pile, 4 m gates
FENCE_CHORDS = 2             # chords per arc between two gates
FUNNEL_SIDE = 6.5 / 2 + 1.0  # funnel side walls sit 4.25 m either side of the pile's axis

def polar(r, deg):
    a = math.radians(deg); return (r * math.cos(a), r * math.sin(a))

def rot(p, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg)); return (p[0] * c - p[1] * s, p[0] * s + p[1] * c)

def turn(p, k):  # seat turn: (x, z) -> (-z, x), k times
    x, z = p
    for _ in range(k % 4): x, z = -z, x
    return (x, z)

def fence(gates):
    half_gate = math.degrees(GATE / 2 / FENCE_R); g = sorted(gates); out = []
    for i, a in enumerate(g):
        f, t = a + half_gate, (g[i + 1] if i + 1 < len(g) else g[0] + 360) - half_gate
        for c in range(FENCE_CHORDS):
            out.append((polar(FENCE_R, f + (t - f) * c / FENCE_CHORDS), polar(FENCE_R, f + (t - f) * (c + 1) / FENCE_CHORDS)))
    return out

def piece(r, deg, along, half_len):
    c, t = polar(r, deg), polar(half_len, along)
    return ((c[0] - t[0], c[1] - t[1]), (c[0] + t[0], c[1] + t[1]))

def fenced_pinwheel():
    """Variant 4: the shipped pinwheel and places, plus a fence with gates toward the contested piles, a funnel round each contested
    pile (open toward the centre, closed at the rim) and three short cover walls in each base's lane to the centre."""
    walls = fence([0, 90, 180, 270])
    for k in range(4):
        d = 90 * k
        for side in (FUNNEL_SIDE, -FUNNEL_SIDE):
            walls.append((rot((15.75, side), d), rot((HALF, side), d)))
        walls += [piece(12.5, 45 + d, 135 + d, 2.0), piece(19.0, 31 + d, 121 + d, 1.2), piece(19.0, 59 + d, 149 + d, 1.2)]
    return dict(name="MapVariant_FencedPinwheel", display="Molinillo cercado + muros", hide=False, walls=walls, blocks=[], places=None,
                notes="Hybrid variant 4: shipped pinwheel + fence round the centre (gates toward the contested piles) + funnels round the "
                      "contested piles + 3 cover walls per base lane (positions are a first try).")

def fenced_cross():
    """Variant 3 on variant 6's shape: a cross (arms 18 m wide to the rim, a 34 m square in the middle) cut out of the square by solid
    blocks; bases at the arm ends, personal piles where the arm meets the square, contested piles in funnels in the square's corners,
    a fence round the centre with its gates facing the funnels. Shrunk from the sketch (arms to 27 m, square 36 m) to fit the 51.3 m floor."""
    arm, sq = 9.0, 17.0
    blocks = []
    for k in range(4):
        for (x0, z0, x1, z1) in [(arm, sq, HALF, HALF), (sq, arm, HALF, sq)]:
            a, b = turn((x0, z0), k), turn((x1, z1), k)
            blocks.append(((min(a[0], b[0]), min(a[1], b[1])), (max(a[0], b[0]), max(a[1], b[1]))))
    gates = [135 + 90 * e for e in range(4)]
    walls = fence(gates)
    r, depth = 15.0, 6.0
    for d in gates:
        for side in (FUNNEL_SIDE, -FUNNEL_SIDE):
            walls.append((rot((r - depth / 2, side), d), rot((r + depth / 2, side), d)))
        walls.append((rot((r + depth / 2 + 1, FUNNEL_SIDE + 1), d), rot((r + depth / 2 + 1, -FUNNEL_SIDE - 1), d)))
    # The funnel's back wall cuts a triangle off each square corner, sealed (jump-only, bots get stuck): fill it with strips of Tall blocks.
    c = (r + depth / 2 + 1) * math.sqrt(2)    # the back wall (radius 19 on a diagonal) lies on |x| + |z| = c
    step = 0.75
    sx, sz = -1, 1      # the first gate (135 degrees) is the (-x, +z) quadrant; the other three are its quarter turns, so the seats stay fair
    strips, b0 = [], c - sq
    while b0 < sq - 1e-6:
        b1 = min(b0 + step, sq)
        strips.append(((sx * (c - b1), sz * b0), (sx * sq, sz * b1)))
        b0 = b1
    for k in range(4):
        for p0, p1 in strips:
            a_, b_ = turn(p0, k), turn(p1, k)
            blocks.append(((min(a_[0], b_[0]), min(a_[1], b_[1])), (max(a_[0], b_[0]), max(a_[1], b_[1]))))
    places = dict(bases=[turn((0.0, 23.0), s) for s in range(4)],
                  personal=[turn((0.0, 17.0), s) for s in range(4)],
                  contested=[polar(r, g) for g in gates])
    return dict(name="MapVariant_FencedCross", display="Cruz cercada", hide=True, walls=walls, blocks=blocks, places=places,
                notes="Hybrid variant 3 (fence + funnels) on variant 6's shape (cross with a central square). Pinwheel, floor marks and "
                      "scatter cover switched off; bases and piles moved; the four corners filled with solid blocks, and the sealed pockets behind the funnel back walls filled too.")

def v2(p): return "{x: %s, y: %s}" % (fmt(p[0]), fmt(p[1]))
def fmt(x):
    x = round(x, 4); return ("%.4f" % x).rstrip("0").rstrip(".") if x != 0 else "0"

def yq(text):
    """A YAML single-quoted scalar: free text may hold ': ' or ' #', which a plain scalar cannot."""
    return "'" + text.replace("'", "''") + "'"

def asset(v):
    L = ["%YAML 1.1", "%TAG !u! tag:unity3d.com,2011:", "--- !u!114 &11400000", "MonoBehaviour:",
         "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}", "  m_PrefabInstance: {fileID: 0}", "  m_PrefabAsset: {fileID: 0}",
         "  m_GameObject: {fileID: 0}", "  m_Enabled: 1", "  m_EditorHideFlags: 0",
         "  m_Script: {fileID: 11500000, guid: %s, type: 3}" % SCRIPT_GUID, "  m_Name: %s" % v["name"],
         "  m_EditorClassIdentifier: Assembly-CSharp::CluckWars.Gameplay.MapVariantSO",
         "  DisplayName: %s" % yq(v["display"]), "  Notes: %s" % yq(v["notes"]), "  HidePinwheel: %d" % (1 if v["hide"] else 0)]
    L.append("  Walls:" + ("" if v["walls"] else " []"))
    for a, b in v["walls"]: L += ["  - A: " + v2(a), "    B: " + v2(b)]
    L.append("  Blocks:" + ("" if v["blocks"] else " []"))
    for a, b in v["blocks"]: L += ["  - Min: " + v2(a), "    Max: " + v2(b)]
    L += ["  WallThickness: 0.7", "  Height: 1.4", "  OverridePlaces: %d" % (1 if v["places"] else 0)]
    pl = v["places"] or dict(bases=[(0, 0)] * 4, personal=[(0, 0)] * 4, contested=[(0, 0)] * 4)
    for key, field in (("bases", "Bases"), ("personal", "PersonalPiles"), ("contested", "ContestedPiles")):
        L.append("  %s:" % field)
        for p in pl[key]: L.append("  - " + v2(p))
    return "\n".join(L) + "\n"

def meta(guid, folder=False):
    if folder:
        return ("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n"
                "  assetBundleName: \n  assetBundleVariant: \n" % guid)
    return ("fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n"
            "  assetBundleName: \n  assetBundleVariant: \n" % guid)

def stable_guid(name):
    import hashlib; return hashlib.md5(("cluckwars-mapvariant-" + name).encode()).hexdigest()

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    if not os.path.exists(OUT + ".meta"):
        open(OUT + ".meta", "w").write(meta(stable_guid("folder"), folder=True))
    for v in (fenced_pinwheel(), fenced_cross()):
        path = os.path.join(OUT, v["name"] + ".asset")
        open(path, "w", newline="\n").write(asset(v))
        if not os.path.exists(path + ".meta"):
            open(path + ".meta", "w", newline="\n").write(meta(stable_guid(v["name"])))
        print(path, len(v["walls"]), "walls", len(v["blocks"]), "blocks")
