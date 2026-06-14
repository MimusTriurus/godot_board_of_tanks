# ADR-0001: Hex Coordinate System and Axis Convention

## Status
Accepted

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW (for this ADR) — `HexCoord` is pure C# with zero `Godot.*` imports; post-cutoff engine changes do not affect it |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | `readonly record struct` — C# 10, available in .NET 8 (confirmed minimum). No Godot APIs used. |
| **Verification Required** | (1) Confirm `.csproj` targets `net9.0` (TFM standardized project-wide 2026-05-31 — single `net9.0` across all 3 assemblies, `net9.0-android` for Presentation's Android export; see ADR-0004 §Engine Compatibility). (2) Confirm hex orientation (flat-top vs pointy-top) with Art Director before implementing `HexLayout.HexToPixel` — the simulation struct is orientation-agnostic; only the Presentation converter changes. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None — this is the foundational ADR |
| **Enables** | ADR-0002 (Deterministic Simulation Core Boundary), ADR-0003 (Event Bus Architecture), ADR-0004 (Save/Load Serialization), ADR-0005 (Data Config) |
| **Blocks** | All feature epics — no system can represent a map position until this ADR is Accepted |
| **Ordering Note** | Must be the first ADR written and Accepted. All subsequent ADRs reference `HexCoord`. |

## Context

### Problem Statement
The hex battle map requires a coordinate type to represent every cell position. This type must be used consistently across the simulation layer (combat shot resolution, AI pathfinding, terrain adjacency, initiative modifiers) and the presentation layer (rendering hex tiles, converting pixel clicks and touch taps to game coordinates). The critical constraint is the **POCO determinism boundary**: the simulation layer must contain zero `Godot.*` namespace imports so that simulation logic can be unit-tested headlessly, replayed deterministically, and compiled independently of Godot's C# bindings.

Without a canonical coordinate type, each system risks inventing its own representation (`Vector2I`, `(col, row)` tuples, `Vector3I`) — creating conversion bugs at system boundaries and violating the boundary rule.

### Constraints
- **POCO boundary**: `HexCoord` must import no `Godot.*` types — it lives in the Foundation layer, below the engine adapter boundary
- **Determinism**: All arithmetic must be integer-only; no floating-point hex math in the simulation
- **Cross-system reach**: combat-system, terrain, turn-structure, initiative, ai-system, and campaign-operations all reference hex positions
- **PC + Mobile input**: Pixel-to-hex conversion must support both mouse click and touch tap from the same conversion function
- **Map scale**: 9–11 hex radius; max ~150 cells — algorithms need not optimize for large grids
- **C# .NET 8+**: `readonly record struct` (C# 10) is available and idiomatic

### Requirements
- Must represent any cell on a 9–11 hex map as a single value type
- Must support: 6-neighbor adjacency, integer distance, ring iteration, range iteration (all cells within radius N), and directional travel (step N cells along axis A)
- Must support ArmorFacing arc calculation: given a defender's facing axis (0–5) and an attacker's position, return `Front / Side / Rear`
- Must be serializable to/from JSON without Godot API dependencies (for ADR-0004 Save/Load)
- Must support pixel ↔ hex round-trip conversion (Presentation layer only, `Godot.Vector2` dependency confined there)
- Must be usable as a `Dictionary<HexCoord, T>` key (value equality, stable hash code)

## Decision

**Cube coordinate system** with three integer components `(Q, R, S)` subject to the invariant `Q + R + S = 0`, implemented as a C# `readonly record struct` named `HexCoord` in namespace `IronHex.Foundation`.

The six axis directions are numbered **0–5 clockwise from East** (flat-top hex orientation):

| Axis | Direction | Δ(Q, R, S)   |
|------|-----------|--------------|
| 0    | East      | (+1,  0, −1) |
| 1    | SE        | ( 0, +1, −1) |
| 2    | SW        | (−1, +1,  0) |
| 3    | West      | (−1,  0, +1) |
| 4    | NW        | ( 0, −1, +1) |
| 5    | NE        | (+1, −1,  0) |

The **ArmorFacing arc** is resolved from the attacker's neighbor position relative to the defender's facing axis:

| Relative offset from facing | ArmorFacing |
|-----------------------------|-------------|
| 0 (directly ahead)          | Front       |
| ±1 (flanking front)         | Front       |
| ±2 (side flanks)            | Side        |
| ±3 / −3 (directly behind)   | Rear        |

Result: 3 Front neighbors, 4 Side neighbors (2 per side), 1 Rear neighbor across the 6 immediate neighbors. *Roof arc (SPG elevation fire) is a class capability, not a positional relationship — resolved by attacker class, not by `HexCoord`.*

**Pixel conversion** is confined to `HexLayout`, a static Presentation-layer utility that depends on `Godot.Vector2`. It must not appear in any Foundation or Core namespace.

### Architecture Diagram

```
Foundation Layer  (namespace IronHex.Foundation)
┌─────────────────────────────────────────────────────────────────────┐
│  HexCoord  readonly record struct                                   │
│  Q: int, R: int, S: int  —  Q+R+S == 0 enforced at construction    │
│  Zero Godot.* imports — headlessly unit-testable                    │
│                                                                     │
│  Neighbors() · Ring(n) · InRange(n) · DistanceTo() · Neighbor(a)   │
│  GetArmorFacing(attackerPos, defenderFacingAxis) → ArmorFacing      │
└─────────────────────────────────────────────────────────────────────┘
          ↑  consumed by all simulation systems
Core / Feature Layer  (namespace IronHex.Core / IronHex.Feature)
┌─────────────────────────────────────────────────────────────────────┐
│  CombatResolver  TerrainMap  InitiativeTracker  AIPlanner  …        │
│  All use HexCoord — never Godot.Vector2I, Vector3I, or (int, int)  │
└─────────────────────────────────────────────────────────────────────┘
          ↑  converted at Presentation boundary
Presentation Layer  (namespace IronHex.Presentation)
┌─────────────────────────────────────────────────────────────────────┐
│  HexLayout  static class                                            │
│  HexToPixel(HexCoord, float size, Godot.Vector2 origin)            │
│    → Godot.Vector2                                                  │
│  PixelToHex(Godot.Vector2, float size, Godot.Vector2 origin)       │
│    → HexCoord  (cube-rounding)                                      │
│  Godot.Vector2 dependency CONFINED to this class                   │
└─────────────────────────────────────────────────────────────────────┘
```

### Key Interfaces

```csharp
// src/Foundation/HexGrid/HexCoord.cs
// ⚠️  NO "using Godot;" — this file must never import Godot namespaces

namespace IronHex.Foundation;

/// <summary>
/// Immutable cube-coordinate hex cell. Q+R+S == 0 is always maintained.
/// Represents a single cell on the Iron Hex battle map.
/// Zero Godot.* imports — safe in simulation layer.
/// </summary>
public readonly record struct HexCoord(int Q, int R, int S)
{
    // Primary-constructor body guard (not a static constructor — runs per-instance at construction)
    public HexCoord
    {
        if (Q + R + S != 0)
            throw new ArgumentException(
                $"HexCoord invariant violated: {Q}+{R}+{S} = {Q + R + S} ≠ 0");
    }

    public static readonly HexCoord Zero = new(0, 0, 0);

    // Direction vectors: index 0=East, clockwise to 5=NE
    private static readonly HexCoord[] _directions =
    {
        new( 1,  0, -1),  // 0: East
        new( 0,  1, -1),  // 1: SE
        new(-1,  1,  0),  // 2: SW
        new(-1,  0,  1),  // 3: West
        new( 0, -1,  1),  // 4: NW
        new( 1, -1,  0),  // 5: NE
    };

    /// <summary>Unit step vector for axis 0–5 (clockwise from East). Wraps safely on negative input.</summary>
    public static HexCoord Direction(int axis) =>
        _directions[((axis % 6) + 6) % 6];

    public static HexCoord operator +(HexCoord a, HexCoord b) => new(a.Q + b.Q, a.R + b.R, a.S + b.S);
    public static HexCoord operator -(HexCoord a, HexCoord b) => new(a.Q - b.Q, a.R - b.R, a.S - b.S);
    public static HexCoord operator *(HexCoord a, int k)      => new(a.Q * k,   a.R * k,   a.S * k);

    /// <summary>Integer hex distance. Returns 0 for self, 1 for any neighbor.</summary>
    public int DistanceTo(HexCoord other) =>
        (Math.Abs(Q - other.Q) + Math.Abs(R - other.R) + Math.Abs(S - other.S)) / 2;

    /// <summary>Neighbor one step in the given axis direction (0–5).</summary>
    public HexCoord Neighbor(int axis) => this + Direction(axis);

    /// <summary>All 6 immediate neighbors, ordered 0=East clockwise.</summary>
    public IEnumerable<HexCoord> Neighbors() => Enumerable.Range(0, 6).Select(Neighbor);

    /// <summary>
    /// All cells at exactly the given ring radius. Count = 6*radius.
    /// Radius 0 returns only this cell.
    /// </summary>
    public IEnumerable<HexCoord> Ring(int radius)
    {
        if (radius == 0) { yield return this; yield break; }
        var current = this + Direction(4) * radius;   // start at NW corner
        for (var side = 0; side < 6; side++)
            for (var step = 0; step < radius; step++)
            {
                yield return current;
                current = current.Neighbor(side);
            }
    }

    /// <summary>All cells within max radius (inclusive). Count = 3r²+3r+1.</summary>
    public IEnumerable<HexCoord> InRange(int maxRadius)
    {
        for (var q = -maxRadius; q <= maxRadius; q++)
        for (var r = Math.Max(-maxRadius, -q - maxRadius);
                 r <= Math.Min(maxRadius, -q + maxRadius); r++)
            yield return new HexCoord(q + Q, r + R, -q - r + S);
    }

    /// <summary>
    /// Returns the ArmorFacing arc that attackerPos falls into from this hex's perspective.
    /// defenderFacingAxis: 0–5 clockwise from East. attackerPos must be an immediate neighbor.
    /// </summary>
    public ArmorFacing GetArmorFacing(HexCoord attackerPos, int defenderFacingAxis)
    {
        for (var axis = 0; axis < 6; axis++)
            if (Neighbor(axis) == attackerPos)
            {
                var delta = ((axis - defenderFacingAxis) % 6 + 6) % 6;
                return delta switch
                {
                    0 or 1 or 5 => ArmorFacing.Front,  // directly ahead or ±1
                    2 or 4      => ArmorFacing.Side,    // ±2 from facing
                    3           => ArmorFacing.Rear,    // directly behind
                    _           => throw new InvalidOperationException($"Unexpected delta {delta}")
                };
            }
        throw new ArgumentException($"{attackerPos} is not a neighbor of {this}");
    }
}
```

```csharp
// src/Presentation/HexGrid/HexLayout.cs
// This file IS allowed to import Godot — Presentation layer boundary

using Godot;
namespace IronHex.Presentation;

/// <summary>
/// Pixel-space conversion for flat-top hex layout.
/// Confirm flat-top orientation with Art Director before implementation.
/// Godot.Vector2 dependency is CONFINED to this class.
/// Must not be referenced from IronHex.Foundation or IronHex.Core namespaces.
/// </summary>
public static class HexLayout
{
    public static Vector2 HexToPixel(HexCoord hex, float hexSize, Vector2 origin)
    {
        var x = hexSize * (3f / 2f * hex.Q);
        var y = hexSize * (MathF.Sqrt(3f) / 2f * hex.Q + MathF.Sqrt(3f) * hex.R);
        return new Vector2(x, y) + origin;
    }

    public static HexCoord PixelToHex(Vector2 pixel, float hexSize, Vector2 origin)
    {
        var pt = pixel - origin;
        var q =  2f / 3f * pt.X / hexSize;
        var r = (-1f / 3f * pt.X + MathF.Sqrt(3f) / 3f * pt.Y) / hexSize;
        return CubeRound(q, r, -q - r);
    }

    private static HexCoord CubeRound(float q, float r, float s)
    {
        var rq = MathF.Round(q); var rr = MathF.Round(r); var rs = MathF.Round(s);
        var dq = MathF.Abs(rq - q); var dr = MathF.Abs(rr - r); var ds = MathF.Abs(rs - s);
        if      (dq > dr && dq > ds) rq = -rr - rs;
        else if (dr > ds)            rr = -rq - rs;
        else                         rs = -rq - rr;
        return new HexCoord((int)rq, (int)rr, (int)rs);
    }
}
```

## Alternatives Considered

### Alternative 1: Axial Coordinates (Q, R)
- **Description**: Store only Q and R; derive `S = −Q−R` on demand. Saves 4 bytes per coord.
- **Pros**: Slightly smaller struct (8 bytes); common in tutorials
- **Cons**: `S` must be recomputed on every cube operation; ring/arc algorithms become harder to read. The 4-byte saving is meaningless on a ≤150-cell map.
- **Rejection Reason**: Readability wins at this scale. Cube is the "write all algorithms once" canonical form.

### Alternative 2: Offset Coordinates (col, row)
- **Description**: Standard grid `(column, row)` offset addressing, artist-friendly
- **Pros**: Intuitive for level designers reading coordinate values
- **Cons**: Distance formula requires cube conversion; arc direction has even/odd column edge cases. All roads lead back to cube for any non-trivial calculation.
- **Rejection Reason**: Adds a conversion layer on every algorithm call. Presentation can display offset labels without storing them.

### Alternative 3: Godot.Vector3I
- **Description**: Use `Godot.Vector3I(q, r, s)` as the coordinate type; leverage engine equality and hashing.
- **Pros**: Zero custom code for equality/hash; familiar to Godot developers
- **Cons**: Imports `Godot.*` into the Foundation layer — **hard violation of the POCO determinism boundary**. Simulation unit tests would require a Godot editor instance; headless CI cannot run simulation tests.
- **Rejection Reason**: Non-negotiable architectural violation. Engine-independent simulation core is a project pillar.

## Consequences

### Positive
- All hex algorithms work correctly and without edge cases (cube is the canonical hex math form)
- Foundation layer remains engine-independent and headlessly unit-testable in CI
- `readonly record struct` gives value equality and `GetHashCode()` automatically — `Dictionary<HexCoord, T>` works with no manual implementation
- Invariant guard catches authoring errors at construction, not silently during gameplay
- 12-byte struct: stack-allocated, GC-free for temporaries, efficient in collections

### Negative
- 12 bytes vs 8 bytes for axial — accepted trade-off for readability and algorithm clarity
- `GetArmorFacing` couples the coordinate system to combat's arc rules — accepted because facing is the primary axis-use pattern and this localizes the arc logic in one tested place

### Risks
- **Flat-top vs pointy-top not yet confirmed**: The `HexLayout` pixel conversion formula rotates 30° between orientations. The simulation `HexCoord` is orientation-agnostic; only `HexLayout` differs. *Mitigation*: Confirm orientation with Art Director before `HexLayout` is implemented. ADR-0001 is unblocked by this — it defines coordinate math, not pixel layout.
- **Presentation boundary discipline**: Developers may accidentally import `HexLayout` or `Godot.Vector2` in simulation files. *Mitigation*: Add CI check (grep or Roslyn analyzer) asserting that files under `src/Foundation/` and `src/Core/` contain no `using Godot;` statement.
- **`readonly record struct` syntax unfamiliarity**: The primary-constructor body guard (not a `static` constructor) is a C# 10 idiom some developers may not recognize. *Mitigation*: Code comment in `HexCoord.cs` explains the pattern; GdUnit4 test documents expected invariant-violation behavior.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| `combat-system.md` | Shot resolution determines arc (Front/Side/Rear/Roof) from attacker and defender positions | `HexCoord.GetArmorFacing(attackerPos, defenderFacingAxis)` encodes the arc calculation |
| `combat-system.md` | Threat Ray Overlay shows hexes within shot range | `HexCoord.Ring(n)` and `HexCoord.InRange(n)` enumerate threat cells |
| `terrain.md` | Adjacent-hex terrain queries (ditch spread, forest adjacency, flood fill) | `HexCoord.Neighbors()` and `HexCoord.InRange(n)` enable all adjacency traversals |
| `turn-structure.md` | Objective zone control — determine if a tank occupies the KotH hex | Value equality `tankPos == objectivePos` (auto-generated from `record struct`) |
| `initiative.md` | Road/hill terrain modifiers require knowing a unit's occupied cell | `TerrainMap[HexCoord]` dictionary lookup — requires `HexCoord` as key (hash auto-generated) |
| `ai-system.md` | AI pathfinding requires graph traversal over the hex map | `HexCoord.Neighbors()` provides graph edges; `HexCoord.InRange(n)` scopes the search space |
| `ai-system.md` | AI threat evaluation requires unit-to-unit distance | `HexCoord.DistanceTo(other)` — O(1) integer distance |
| `campaign-operations.md` | Campaign map cell positions must survive save/load round-trip | `HexCoord` serializes as `{"q":n,"r":n,"s":n}` via `System.Text.Json` — no Godot serialization dependency |

## Performance Implications
- **CPU**: All operations are integer arithmetic. `DistanceTo`: 3 subtractions + 3 abs + 1 right-shift ≈ 5 ns. `Ring(5)` at max map radius: 30 iterations. Zero allocations for single-cell operations.
- **Memory**: 12 bytes per `HexCoord`. Max map ≈ 150 cells. `Dictionary<HexCoord, TerrainCell>` at 150 entries ≈ 10 KB. Negligible.
- **Load Time**: Zero — pure code, no asset loading.
- **Network**: Not applicable (single-player).

## Migration Plan
No existing code. Greenfield implementation. All new code referencing cell positions must use `HexCoord`. If the coordinate system is ever changed (no planned reason), the single struct is the sole migration point — all usages are statically typed and will produce compile errors on API mismatch.

## Validation Criteria

Unit tests in `tests/unit/Foundation/HexCoordTests.cs`.
Test class: `public partial class HexCoordTests : GdUnitTestSuite` — `HexCoord` under test has no Godot base class requirement.

| Test | Expected Result |
|------|----------------|
| `new HexCoord(1, -1, 0).DistanceTo(HexCoord.Zero)` | `1` |
| `HexCoord.Zero.Ring(1).Count()` | `6` |
| `HexCoord.Zero.Ring(2).Count()` | `12` |
| `HexCoord.Zero.InRange(2).Count()` | `19` |
| Invariant: `new HexCoord(1, 1, 1)` | throws `ArgumentException` |
| `self.Neighbor(a).DistanceTo(self) == 1` for all 6 axes | `true` |
| All `Ring(1)` cells are unique | `true` |
| `GetArmorFacing` — facing East (axis 0), attacker at East neighbor | `ArmorFacing.Front` |
| `GetArmorFacing` — facing East (axis 0), attacker at West neighbor | `ArmorFacing.Rear` |
| `GetArmorFacing` — facing East (axis 0), attacker at SW neighbor | `ArmorFacing.Side` |
| `HexLayout` round-trip: `PixelToHex(HexToPixel(coord))` == `coord` | `true` for all cells in `Ring(5)` |
| `HexCoord` used as `Dictionary<HexCoord, int>` key | correct equality and hash |
| Foundation boundary: no `using Godot;` in `src/Foundation/` or `src/Core/` | CI grep must pass |

## Related Decisions
- `docs/architecture/architecture.md` §3: Foundation Layer, Module 1 (Hex Grid)
- ADR-0002 (Deterministic Simulation Core Boundary) — depends on `HexCoord` being POCO
- ADR-0003 (Event Bus Architecture) — events carry `HexCoord` values
- `design/registry/entities.yaml` — `hex_coord_type` entity (registered 2026-05-30)
