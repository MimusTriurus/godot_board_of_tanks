# ADR-0010: Terrain State Model

## Status
Accepted

## Date
2026-05-31

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW — `TerrainBoard` is a sealed POCO class in `IronHex.Core` with zero `using Godot;` imports. Post-cutoff engine changes (4.4–4.6) touch only Godot API surface, which is invisible to this assembly. Identical risk profile to `TurnOrchestrator` (ADR-0006) and `CombatResolver` (ADR-0007). |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | None. All terrain state machines, tick logic, and query interfaces are pure C# value/reference types with no Godot API calls. |
| **Verification Required** | (1) Confirm all files in `src/Core/Terrain/` have no `using Godot;` (extends CI grep from ADR-0001/0002). (2) Confirm `TerrainSnapshot` copies `FoundationType[]` and `CoverState[]` **by value** (array element copy, not reference copy) — `TerrainSnapshot` must never hold a reference to the live arrays. (3) Android target: `.NET 9` TFM (ADR-0004) applies project-wide, including `IronHex.Core` at export time. (4) Confirm `.csproj` for `IronHex.Core` explicitly references `System.Collections.Immutable` (used by `TerrainTickResult`) if not already an implicit SDK dependency — verify on a mobile export profile before committing. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (HexCoord — all hex indexing and adjacency queries for fire spread and ammo detonation), ADR-0002 (POCO boundary, synchronous pipeline, shared `Pcg32` for fire spread / minefield rolls), ADR-0003 (raises terrain events via `ISimulationEventBus` — `TerrainStateChangedEvent`, `FireSpreadEvent`, `FloodAdvancedEvent`), ADR-0005 (all numeric terrain values from `GameConfig.TerrainConfig`: fire spread threshold/turns, rubble duration/damage, smoke duration, dam HP, flood wave interval, cover bonus table, movement cost table) |
| **Enables** | ADR-0006 (TurnOrchestrator's "terrain system reference" is now concrete: `TerrainBoard` injected at battle start; Phase 4 tick sub-pipeline gains `TerrainBoard.Tick()` as step 2), ADR-0007 (exact fields of the terrain context pre-resolved by TurnOrchestrator into `ShotRequest` are defined here via `IReadOnlyTerrainQuery`), ADR-0008 (AI — `IReadOnlyTerrainQuery` available for `VisibleBattleView` snapshot), ADR-0013 (Crew — mine detection and off-road modifier read via `IReadOnlyTerrainQuery`), ADR-0014 (Upgrades — terrain interactions read via query interface) |
| **Blocks** | All terrain implementation stories (movement cost, passability, LOS, cover bonuses, fire spread, building destruction, flooding, smoke/mine timers, disabled-tank cover coupling) cannot begin until this ADR is Accepted |
| **Ordering Note** | Requires a **`TerrainConfig` section to be added to ADR-0005's `GameConfig`** — fire spread threshold/turns, burning rubble duration/adjacent-damage, smoke duration, dam HP, flood wave interval, all cover bonus and movement cost table entries per terrain.md §Tuning Knobs. Parallels ADR-0006's `TurnConfig` and ADR-0007's `CombatConfig` amendments. Track as follow-up edit to ADR-0005 before either reaches Accepted. ADR-0006 declares TurnOrchestrator "has read access to … Terrain"; this ADR defines the concrete type that fills that slot. |

## Context

### Problem Statement

The terrain.md GDD specifies a two-layer (Foundation + Cover) board model with five dynamic state machines — fire spread (3-turn burnout), building destruction (4-state sequence), flooding (dam-triggered 3-wave FSM), per-hex timers (smoke/burning-rubble countdowns), and unit-coupling (disabled/destroyed tanks as dynamic terrain). ADR-0006's `TurnOrchestrator` already declares "read access to … Terrain" and pre-resolves terrain context before each `CombatResolver` call — but no ADR defines the class structure, data representation, tick integration into Phase 4, or the cross-system query interface.

Without this ADR: six terrain requirements (TR-terrain-001/002/003/005/008/010) remain unarchitectured; the TurnOrchestrator "terrain reference" slot is undefined; `CombatResolver`'s terrain context pre-resolution (ADR-0007) has no canonical field definitions; the flood displacement edge case (a unit on a hex that becomes impassable at wave 2) has no owner; and no terrain implementation story can be started.

### Constraints

- **POCO boundary** (ADR-0002): `TerrainBoard` lives in `IronHex.Core` — no `using Godot;`; headlessly unit-testable
- **Synchronous, no async** (ADR-0002 `async_in_simulation` forbidden): all tick and mutation methods are synchronous
- **Single RNG stream** (ADR-0002): fire spread D6 draws and minefield entry rolls consume the one battle `Pcg32` in a defined iteration order
- **Events not calls** (ADR-0003): `TerrainBoard` raises terrain events via `ISimulationEventBus`; it never references a Presentation node
- **Data-driven** (ADR-0005 `hardcoded_gameplay_values` forbidden): all numeric terrain values loaded from `GameConfig.TerrainConfig`
- **HexCoord positions** (ADR-0001 `non_hexcoord_position_types` forbidden): all hex indexing uses `HexCoord`
- **Flood uniqueness**: flooding is the only mechanic that mutates `FoundationType` at runtime; all other Foundation transitions are disallowed
- **No re-entrancy**: `TerrainBoard` must not subscribe to the event bus and mutate state inside a handler — doing so would violate `reentrant_event_dispatch` (ADR-0003) when `CombatResolver` raises subsequent events in the same dispatch chain

### Requirements

- Dual-layer model: every hex stores exactly one `FoundationType` and one `CoverState`, independently
- Foundation immutable during battle except via the flood tick (only `TickFlood` may write `FoundationType[]` at runtime)
- Five Cover state machines follow transition tables in terrain.md exactly
- Fire spread D6 rolls, minefield D6 rolls, and countdown decrements consume battle `Pcg32` in a stable, documented iteration order
- Flood FSM: 3-wave progression; displacement of units on newly-impassable hexes resolved by `TurnOrchestrator` using `TerrainTickResult.FloodDisplacements`
- Destroyed tanks set hex Cover to `ColdRubble`; Ammo Detonation clears hex Cover to `None` — both via `TurnOrchestrator` call, not event subscription
- Disabled tanks contribute cover (+2 side) and entry cost (+1 AP) without `TerrainBoard` state changes (queried from `CombatResolver` at movement-validation time)
- Full terrain state snapshot/restorable for save/load (ADR-0004)
- `IReadOnlyTerrainQuery` interface for read-only consumption by combat, initiative, and AI systems

## Decision

`TerrainBoard` — a `sealed` POCO class in `IronHex.Core` — owns both the `FoundationType[]` and `CoverState[]` arrays indexed by `HexCoord` via a pre-built `Dictionary<HexCoord, int>`, manages all five state machines via flat parallel counter arrays, and exposes a synchronous `Tick()` method called by `TurnOrchestrator` as Phase 4 step 2. It is constructed once per battle, injected with `GameConfig.TerrainConfig`, the shared `Pcg32`, and `ISimulationEventBus`. It is never a `GodotObject`.

Two arrays of ≤ 150 enum values plus 3 parallel `int[]` counter arrays represent total terrain state in < 5 KB. `TerrainSnapshot` copies all arrays by value (element copy — enums and ints are value types). The pre-built `Dictionary<HexCoord, int>` index provides O(1) lookups with no per-frame allocations.

### 1. Type Definitions (IronHex.Foundation)

```csharp
namespace IronHex.Foundation;

/// <summary>Permanent ground type for a hex. Immutable except via flood tick.</summary>
public enum FoundationType
{
    SolidGround,   // AP 1 all classes; baseline
    Mud,           // AP 2 Light/Medium, 3 Heavy/SPG
    Sand,          // AP 2 all (tracked +1 only); non-flammable
    Rocky,         // AP 1 all; non-flammable, non-floodable
    ShallowWater,  // AP 2 Light/Medium, impassable Heavy/SPG; extinguishes fire on entry
    DeepWater,     // impassable all; unit pushed in → instant destroy
    Ford,          // AP 2 all; blockable by stationary Heavy
    Road           // AP 1 all; +1 initiative modifier; non-flammable
}

/// <summary>Dynamic cover state for a hex. Managed by TerrainBoard state machines.</summary>
public enum CoverState
{
    None,              // open ground; no bonus
    DenseForest,       // +2 all arcs; −2 range penalty; −1 initiative; combustible
    SparseForest,      // +1 all arcs; −1 range penalty; combustible
    Bush,              // +1 side/rear only; intention fog; non-flammable
    BuildingIntact,    // full LOS block; impassable; AP ricochets
    BuildingDamaged,   // +2 front (wall face); partial block; HE → ColdRubble; Heavy Ram → ColdRubble
    ColdRubble,        // +2 side; −1 range penalty; passable +1 AP; HE → BurningRubble
    BurningRubble,     // full LOS block; impassable; −1 HP/turn adjacent; 2-turn duration → ColdRubble
    Trench,            // +3 all arcs (arc-aware); passable; no shot penalty from inside
    AntiTankDitch,     // impassable normal movement; pushed unit → stuck 2 turns
    Minefield,         // passable (triggers D6 on entry); visually identical to None
    SmokeScreen,       // full LOS block (external); unit inside can fire out; 2-turn duration → None
    Ash                // permanent post-fire; no cover; cannot reignite
}

/// <summary>Read-only terrain queries for combat, initiative, and AI. No Godot types.</summary>
public interface IReadOnlyTerrainQuery
{
    FoundationType GetFoundation(HexCoord hex);
    CoverState GetCover(HexCoord hex);
    /// <summary>True if the unit class may legally enter this hex (ignoring unit occupancy).</summary>
    bool IsPassable(HexCoord hex, TankClass cls);
    /// <summary>AP cost to enter this hex for the given class. Returns 99 for impassable.</summary>
    int GetEntryCost(HexCoord hex, TankClass cls);
    /// <summary>True if this hex fully blocks line of sight.</summary>
    bool BlocksLos(HexCoord hex);
    /// <summary>Range reduction penalty imposed by this hex on a fire axis passing through it (0, 1, or 2).</summary>
    int RangePenalty(HexCoord hex);
    /// <summary>Armor bonus applied to a unit on this hex for the given hit arc (0–5).</summary>
    int CoverBonus(HexCoord defenderHex, int hitArc);
    /// <summary>Initiative modifier (positive or negative) for a unit occupying this hex.</summary>
    int InitiativeModifier(HexCoord hex);
    /// <summary>True if this hex deals hazard damage to adjacent units each turn (burning hex or BurningRubble).</summary>
    bool IsHazardous(HexCoord hex);
}
```

### 2. TerrainBoard Public Interface

```csharp
namespace IronHex.Core;

public sealed class TerrainBoard : IReadOnlyTerrainQuery
{
    // ─── Construction (one per battle) ───────────────────────────────────────
    public TerrainBoard(
        HexCoord[] cells,
        FoundationType[] foundations,  // copied by value at construction
        CoverState[] covers,           // copied by value at construction
        GameConfig config,
        Pcg32 rng,
        ISimulationEventBus bus);

    // ─── IReadOnlyTerrainQuery (all O(1)) ────────────────────────────────────
    public FoundationType GetFoundation(HexCoord hex);
    public CoverState     GetCover(HexCoord hex);
    public bool           IsPassable(HexCoord hex, TankClass cls);
    public int            GetEntryCost(HexCoord hex, TankClass cls);
    public bool           BlocksLos(HexCoord hex);
    public int            RangePenalty(HexCoord hex);
    public int            CoverBonus(HexCoord defenderHex, int hitArc);
    public int            InitiativeModifier(HexCoord hex);
    public bool           IsHazardous(HexCoord hex);

    /// <summary>Current dam HP (0 = destroyed). Only meaningful on flood-enabled maps.</summary>
    public int DamHp { get; }

    // ─── Tick (Phase 4 step 2 — called by TurnOrchestrator) ─────────────────
    /// <summary>Execute one terrain tick. Smoke, rubble, fire spread, burnout, flood advance.</summary>
    public TerrainTickResult Tick();

    // ─── Post-shot mutations (called by TurnOrchestrator after CombatResolver) ──
    /// <summary>Apply a unit destruction event to the Cover layer of the given hex.</summary>
    public void ApplyDestructionResult(HexCoord hex, UnitDestructionKind kind);

    /// <summary>Apply a building hit event (HE shell, Heavy Ram, or adjacent ammo detonation).</summary>
    public void ApplyBuildingHit(HexCoord hex, BuildingHitKind kind);

    /// <summary>Apply damage to the dam. Starts the flood FSM when dam HP reaches 0.</summary>
    public void ApplyDamHit(int damage);

    // ─── Entry-triggered effects (called by TurnOrchestrator on unit move) ──
    /// <summary>
    /// Resolve terrain effects when a unit enters a hex (minefield roll, fire extinguish, etc.).
    /// Minefield rolls consume the battle Pcg32.
    /// </summary>
    public TerrainEntryResult OnUnitEnter(HexCoord hex, TankClass cls);

    // ─── Explicit placement ──────────────────────────────────────────────────
    /// <summary>Place a smoke screen. Sets CoverState.SmokeScreen and starts the duration counter.</summary>
    public void PlaceSmoke(HexCoord hex);

    // ─── Save / Load ─────────────────────────────────────────────────────────
    public TerrainSnapshot CaptureState();
    public void            RestoreState(TerrainSnapshot snapshot);
}

// ─── Supporting types (IronHex.Foundation) ───────────────────────────────────

public enum UnitDestructionKind
{
    Destroyed,       // HP = -1 → hex Cover becomes ColdRubble
    AmmoDetonation,  // hex Cover becomes None (empty)
    FireSpawn        // ColdRubble + fire crit → BurningRubble (only if prior Cover was ColdRubble)
}

public enum BuildingHitKind
{
    HeShell,                 // BuildingIntact → BuildingDamaged; BuildingDamaged → ColdRubble
    HeavyRam,                // BuildingDamaged → ColdRubble (+ 1 dmg to unit behind, handled by TurnOrchestrator)
    AmmoDetonationAdjacent   // BuildingIntact → ColdRubble (skips Damaged state)
}

public record struct TerrainTickResult(
    ImmutableArray<HexCoord> FireSpreadIgnitions,
    ImmutableArray<HexCoord> BurnoutsToAsh,
    ImmutableArray<HexCoord> SmokeExpired,
    ImmutableArray<HexCoord> RubbleExpired,
    /// <summary>Units on hexes that became impassable this tick. Resolved by TurnOrchestrator in HexCoord ascending order.</summary>
    ImmutableArray<FloodDisplacement> FloodDisplacements);

public record struct FloodDisplacement(HexCoord Hex, TankClass UnitClass);

public enum TerrainEntryResult
{
    Normal,
    FireExtinguished,       // unit entered ShallowWater or Ford with active fire → fire cleared
    MineTriggered,          // D6 roll result encoded in MineRoll property
    DeepWaterKill,          // unit entered DeepWater → instant destroy (TurnOrchestrator applies)
    FordBlockedByHeavy      // ford occupied by stationary Heavy; only Light may pass
}
```

### 3. Internal State (flat parallel arrays)

```csharp
// Per-hex arrays (same index as cells[]; allocated once at battle start)
private FoundationType[] _foundations;    // mutable; flood tick is the ONLY writer at runtime
private CoverState[]     _covers;         // mutable; all 5 state machines write this

// Per-hex runtime counters (parallel to cells[])
private int[] _burnTurn;          // 0 = not burning; 1/2 = current burn turn (max 2 before Ash)
private int[] _rubbleBurnTurns;   // 0 = not BurningRubble; 1/2 = turns remaining
private int[] _smokeTurns;        // 0 = no smoke; 1/2 = turns remaining

// Flood FSM — single per-battle scalars
private FloodFsmState _floodState;     // Inactive | Wave1 | Wave2 | Stable
private int           _floodTurnsSinceDam; // incremented each Tick() while flood is active
private int           _damHp;              // starts at GameConfig.TerrainConfig.DamHp (4)

private enum FloodFsmState { Inactive, Wave1, Wave2, Stable }
```

Two enum arrays × 150 × 4 B + 3 int arrays × 150 × 4 B = ~3 KB. Total terrain state < 5 KB per battle. `TerrainSnapshot` is an element-copy of all six arrays (enums and ints are value types — no deep-copy concern).

### 4. Tick Sub-Pipeline (fixed order within Phase 4 step 2)

`Tick()` executes these steps in order. Steps 1–4 make Pcg32 draws in deterministic iteration order; step 5 mutates Foundation:

1. **Smoke countdown**: for each cell where `_smokeTurns > 0`, decrement. When 0 → `CoverState.None`, raise `SmokeExpiredEvent`.
2. **Burning rubble countdown**: for each cell where `_rubbleBurnTurns > 0`, decrement. When 0 → `CoverState.ColdRubble`, raise `TerrainStateChangedEvent`.
3. **Fire spread**: for each cell where `_burnTurn > 0` (collected at tick start — new ignitions this tick do not participate), iterate in **ascending `HexCoord` natural order**. For each adjacent flammable hex, consume one `Pcg32` D6 draw: 1–3 no spread, 4–6 ignite (set `CoverState` to burning equivalent, `_burnTurn = 1`). Collect in `FireSpreadIgnitions`.
4. **Fire burnout**: increment `_burnTurn` for all cells burning at tick start. Where `_burnTurn` reaches the burnout threshold (from `GameConfig.TerrainConfig.FireSpreadTurns`, nominally 2), set `CoverState.Ash`, clear `_burnTurn`. Collect in `BurnoutsToAsh`.
5. **Flood advance**: if `_floodState != Inactive && _floodState != Stable`, increment `_floodTurnsSinceDam`. At wave-1 threshold: set affected hexes to `FoundationType.Mud`, advance `_floodState`. At wave-2 threshold: set affected hexes to `FoundationType.ShallowWater`, advance `_floodState`. At wave-3 threshold: `_floodState = Stable`, raise `FloodAdvancedEvent`. Populate `FloodDisplacements` for any cell whose new Foundation is impassable for its occupying unit class (resolved by TurnOrchestrator in HexCoord ascending order after `Tick()` returns).

### 5. Terrain Context Pre-Resolution (for CombatResolver)

`TurnOrchestrator` calls `IReadOnlyTerrainQuery` methods before each `ResolveShot` call and packs results into `ShotRequest` (ADR-0007). The exact mapping:

| `ShotRequest` field | `IReadOnlyTerrainQuery` call |
|---|---|
| `HighGround` (bool) | `GetFoundation(attackerHex).ElevationTag > GetFoundation(defenderHex).ElevationTag` (per-map tag, not a FoundationType property) |
| `ForestAxisBlocking` (bool) | `BlocksLos(intermediateHex)` for each hex on fire axis |
| `CoverBonus` (int) | `CoverBonus(defenderHex, hitArc)` |
| `BackHexCoverState` (CoverState) | `GetCover(backHex)` — for push: `AntiTankDitch` → stuck 2 turns; `DeepWater` Foundation → instant destroy |

`TerrainBoard` has no reference to `CombatResolver`; `CombatResolver` has no reference to `TerrainBoard`.

### 6. Unit-Terrain Coupling (TurnOrchestrator mediates)

| Unit event | Source | TerrainBoard call |
|---|---|---|
| Tank Destroyed (HP = −1) | `ShotResult.TerminalStep == Destroyed` | `ApplyDestructionResult(hex, Destroyed)` → `CoverState` = `ColdRubble` |
| Ammo Detonation | `ShotResult.TerminalStep == AmmoDetonated` | `ApplyDestructionResult(hex, AmmoDetonation)` → `CoverState` = `None` |
| Fire crit on ColdRubble hex | `ShotResult` with fire crit; prior cover was `ColdRubble` | `ApplyDestructionResult(hex, FireSpawn)` → `CoverState` = `BurningRubble` |
| Building hit | `ShotResult` with HE, Heavy Ram, or adjacent ammo detonation | `ApplyBuildingHit(hex, kind)` per building state machine table |
| Dam hit | HE or ammo detonation on dam hex | `ApplyDamHit(damage)` |
| Unit moves onto hex | `TrySubmitAction(Move)` | `OnUnitEnter(hex, cls)` — minefield D6 roll consumes battle `Pcg32`; TurnOrchestrator applies damage/effect from result |
| Smoke launcher ability used | Crew ability in Phase 2 | `PlaceSmoke(hex)` |

**Disabled tanks** (HP = 0) are **not** `TerrainBoard` state. Their cover bonus (+2 side) and traversal cost (+1 AP for other units) are evaluated by `TurnOrchestrator` at movement-validation time via `CombatResolver.GetUnitState(id)` — no `TerrainBoard` array is modified.

### Architecture Diagram

```
IronHex.Foundation
  ├─ FoundationType (enum)
  ├─ CoverState (enum)
  ├─ UnitDestructionKind (enum)
  ├─ BuildingHitKind (enum)
  ├─ TerrainEntryResult (enum)
  ├─ TerrainTickResult (readonly record struct)
  ├─ FloodDisplacement (readonly record struct)
  └─ IReadOnlyTerrainQuery (interface)

IronHex.Core
  └─ TerrainBoard (sealed POCO — implements IReadOnlyTerrainQuery)
       ├─ FoundationType[]  ← flood tick is the ONLY runtime writer
       ├─ CoverState[]      ← 5 state machines write this
       ├─ int[] _burnTurn, _rubbleBurnTurns, _smokeTurns
       └─ FloodFSM (inline scalars — no separate class)

TurnOrchestrator (IronHex.Core) — holds TerrainBoard
  ├─ Phase 4 step 2: TerrainBoard.Tick() → TerrainTickResult
  │   └─ FloodDisplacements resolved to nearest passable hex (HexCoord ascending order)
  ├─ Pre-shot: IReadOnlyTerrainQuery → ShotRequest fields
  ├─ Post-shot: TerrainBoard.ApplyDestructionResult() / ApplyBuildingHit() / ApplyDamHit()
  └─ Post-move: TerrainBoard.OnUnitEnter()

CombatResolver (IronHex.Core) — no TerrainBoard reference
  (receives terrain context inline in ShotRequest, pre-resolved by TurnOrchestrator)

IronHex.Presentation
  └─ BattleRenderer / AudioManager subscribe via ISimulationEventBus
     (TerrainStateChangedEvent, FireSpreadEvent, FloodAdvancedEvent, SmokeExpiredEvent)
```

## Alternatives Considered

### Alternative 1: Split FoundationLayer + CoverLayer Objects
- **Description**: Two separate classes, each owning its own array and managing its own state machines
- **Pros**: Maps the two-layer GDD mental model; strict separation of immutable vs. dynamic state
- **Cons**: Every query requires consulting two objects; `TurnOrchestrator` must manage two injection references; snapshot/restore spans two objects; tile-query hot path incurs two cache misses instead of one
- **Rejection Reason**: The two-layer distinction is conceptual. Implementation almost always queries both layers simultaneously (`GetEntryCost` combines both; `CoverBonus` may depend on Foundation elevation). A single class matches the established `CombatResolver` pattern (all per-unit state in one sealed class).

### Alternative 2: Per-Hex HexCell Objects
- **Description**: One `HexCell` object per hex, holding `FoundationType`, `CoverState`, and counters as fields
- **Pros**: Object-oriented; straightforward per-hex metadata extension; natural encapsulation
- **Cons**: ~150 heap allocations per battle; cache-unfriendly during spread-roll iteration (scattered heap references); deep snapshot/restore traversal; allocation pressure on mobile (512 MB ceiling)
- **Rejection Reason**: Flat parallel arrays are cache-friendly (sequential iteration during fire spread), trivially snapshotted (array element copy, O(n)), and zero-allocation during battle. Matches the `CombatResolver` precedent.

### Alternative 3: TerrainBoard Subscribes to UnitDestroyedEvent for Unit Coupling
- **Description**: `TerrainBoard` subscribes to `UnitDestroyedEvent` / `AmmoDetonationEvent` via `ISimulationEventBus` and self-updates `CoverState` inside the handler
- **Pros**: Looser coupling; `TerrainBoard` appears self-contained
- **Cons**: `CombatResolver` raises subsequent events (e.g., chain `AmmoDetonationEvent` for adjacent units) within the same dispatch call. A `TerrainBoard` handler mutating `CoverState` and raising `TerrainStateChangedEvent` in response would create re-entrant dispatch — explicitly prohibited by the `reentrant_event_dispatch` pattern (ADR-0003)
- **Rejection Reason**: Re-entrancy is forbidden. `TurnOrchestrator` mediation keeps the call graph synchronous, visible, and unit-testable.

## Consequences

### Positive
- Closes the only Core-layer structural hole in the architecture: six unarchitectured terrain requirements (TR-terrain-001/002/003/005/008/010) are now fully specified
- `TerrainBoard` follows the established sealed POCO pattern — consistent with CI grep rules (`no using Godot;`), headlessly unit-testable via `dotnet test`, snapshotable in O(n) array copies
- `IReadOnlyTerrainQuery` interface allows `CombatResolver`, initiative calculation, and `AiPlanner` to consume terrain without coupling to `TerrainBoard` concretely
- Flat array layout minimizes GC pressure on mobile (< 5 KB per battle, single allocation at battle start)
- `TurnOrchestrator` mediation of unit-terrain coupling maintains the synchronous, re-entrancy-free call graph mandated by ADR-0003

### Negative
- `TurnOrchestrator` gains four new call sites (`Tick`, `ApplyDestructionResult`/`ApplyBuildingHit`/`ApplyDamHit`, `OnUnitEnter`, `PlaceSmoke`), increasing its integration surface
- `FoundationType[]` mutability for flooding has no compile-time enforcement — the "only flood tick writes Foundation" invariant must be enforced by code review and unit test coverage

### Risks
- **Flood displacement ordering**: multiple units displaced by a wave may compete for the same nearest-passable hex. *Mitigation*: `FloodDisplacements` are sorted by `HexCoord` ascending; `TurnOrchestrator` resolves them in that order; first-displaced unit claims the hex before subsequent displacements are evaluated.
- **Fire spread ordering ambiguity**: mid-iteration ignitions could affect adjacent spread outcomes if not guarded. *Mitigation*: collect all burning cells at tick start; iterate in `HexCoord` ascending order; newly-ignited cells this tick do not participate in this tick's spread rolls.
- **Minefield + Cover transition ordering**: fire reaching a minefield-covered hex must replace `Minefield` with `Burning` (not skip the transition). *Mitigation*: document explicit transition priority table — fire spread only ignites cells with a flammable `CoverState` (not `Minefield`); a mined forest hex transitions forest-to-burning, which incidentally reveals the mine (mine cover is lost). Implementation must handle this edge case explicitly.
- **`ImmutableArray<T>` mobile export**: `System.Collections.Immutable` is AOT-safe on .NET 8 but must be explicitly referenced in the `.csproj` if not already an implicit SDK dependency. *Mitigation*: verify the mobile export profile compiles cleanly before committing.
- **`Dictionary<HexCoord, int>` key stability**: auto-generated `GetHashCode`/`Equals` on `readonly record struct` are stable only as long as `HexCoord` fields remain value types. *Mitigation*: ADR-0001 documents `HexCoord` as three `int` fields — this invariant must be preserved.
- **`TerrainSnapshot` array aliasing**: if future refactoring introduces a reference type into `FoundationType[]` or `CoverState[]`, a shallow array copy would silently alias the live data. *Mitigation*: both arrays hold enum values (value types) — document this assumption in `TerrainSnapshot`; add a test that verifies snapshot isolation.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| terrain.md | Every hex stores exactly one Foundation state and one Cover state, independently (TR-terrain-001) | `FoundationType[]` and `CoverState[]` are separate parallel arrays; mutations to one never affect the other except the explicit flood rule |
| terrain.md | Foundation AP costs are class-gated; entry cost combines both layers (TR-terrain-002) | `GetEntryCost(hex, cls)` sums `foundation_cost[cls]` + `cover_cost[coverState]`; returns 99 for impassable; `IsPassable()` encapsulates class-gating rules |
| terrain.md | Five Cover state machines: fire spread, building destruction, flooding, smoke timers, rubble timers (TR-terrain-003) | All five state machines are internal to `TerrainBoard`; tracked in parallel counter arrays; `Tick()` executes them in a fixed, documented order |
| terrain.md | Flooding modifies Foundation states at runtime; only mechanic that does so (TR-terrain-005) | `Tick()` flood branch is the sole write path to `FoundationType[]` at runtime; `FloodFsmState` and `_damHp` owned exclusively by `TerrainBoard` |
| terrain.md | Destroyed tanks become ColdRubble; disabled tanks provide cover and entry cost (TR-terrain-008) | `ApplyDestructionResult()` handles destruction transitions; disabled-tank effects queried dynamically from `CombatResolver` at movement-validation time — no `TerrainBoard` state change |
| terrain.md | Terrain tick integrates into Phase 4; terrain context consumed by combat at resolution time (TR-terrain-010) | `Tick()` is Phase 4 step 2; `IReadOnlyTerrainQuery` is the combat context interface; fields pre-resolved by `TurnOrchestrator` into `ShotRequest` before each `CombatResolver` call |
| initiative.md | Road Foundation +1, Dense Forest Cover −1, downhill +1 initiative modifiers | `InitiativeModifier(hex)` reads `FoundationType` (Road) and `CoverState` (DenseForest); downhill is a per-map Foundation elevation tag queried alongside |
| combat-system.md | Cover bonus per arc, range penalty, LOS block at shot resolution | `CoverBonus(hex, arc)`, `RangePenalty(hex)`, `BlocksLos(hex)` implement the terrain.md cover table lookups; `TurnOrchestrator` pre-resolves and passes inline |

## Performance Implications

- **CPU**: All queries are O(1) array lookups. `Tick()` iterates ≤ 150 cells once per round. Fire spread is bounded by map size (max ~150 cells). No per-frame computation — terrain is per-turn only.
- **Memory**: 2 enum arrays × 150 × 4 B + 3 int arrays × 150 × 4 B = ~3 KB. Total terrain state < 5 KB per battle — well within the 512 MB mobile ceiling.
- **Load Time**: `TerrainBoard` construction copies two arrays of ≤ 150 elements and builds one `Dictionary<HexCoord, int>` of ≤ 150 entries at battle start. Negligible vs. asset loading.
- **Network**: Not applicable — single-player local simulation.

## Migration Plan

No existing code to migrate. `TerrainBoard` is a new class. The ADR-0006 placeholder "TurnOrchestrator has read access to … Terrain" is now fulfilled concretely by this ADR.

**Required follow-up before implementation stories are written**:
1. Add `TerrainConfig` section to `GameConfig` (ADR-0005 amendment) — fire spread threshold/turns, burning rubble duration/adjacent-damage, smoke duration, dam HP, flood wave interval, all cover bonus and movement cost table values per terrain.md §Tuning Knobs.
2. Update `terrain.md` Foundation table to include `Road` row (AP 1 all classes; +1 initiative; non-flammable; not floodable) — added in same session as this ADR.

## Validation Criteria

- Unit tests: `GetEntryCost` returns correct values for all Foundation × TankClass combinations per terrain.md table (including 99 for impassable cases)
- Unit tests: all Cover state machine transitions follow the state tables exactly — building intact → damaged → cold rubble → burning rubble → cold rubble; forest → burning turn 0 → burning turn 1 → burning turn 2 → Ash
- Unit tests: `BlocksLos` returns `true` for `BuildingIntact`, `BurningRubble`, `SmokeScreen`; `false` for `ColdRubble`, `DenseForest`
- Unit tests: `OnUnitEnter` (minefield hex) produces correct `TerrainEntryResult` and `Pcg32` draw for all 6 D6 outcomes per terrain.md §Minefield trigger resolution
- Unit tests: `Tick()` flood branch mutates `FoundationType[]` correctly at each wave threshold; dam HP decrements correctly from each hit source
- Unit tests: fire spread in `Tick()` consumes exactly N `Pcg32` draws (N = adjacent flammable hexes) in `HexCoord` ascending order; new ignitions in the same tick do not contribute spread draws
- Integration test: `CaptureState()` / `RestoreState()` produces byte-identical terrain state after a full sequence of `Tick()` calls with and without fire spread
- CI: `grep -r "using Godot" src/Core/Terrain/` returns empty

## Related Decisions

- [ADR-0001](adr-0001-hex-coordinate-system.md) — `HexCoord` used for all hex indexing and adjacency
- [ADR-0002](adr-0002-deterministic-simulation-core-boundary.md) — POCO boundary, synchronous pipeline, shared `Pcg32`
- [ADR-0003](adr-0003-event-bus-architecture.md) — event bus for terrain events; re-entrancy prohibition
- [ADR-0005](adr-0005-data-config-pipeline.md) — `GameConfig.TerrainConfig` amendment required
- [ADR-0006](adr-0006-turn-structure-phase-pipeline.md) — `TurnOrchestrator` Phase 4 integration; terrain reference host
- [ADR-0007](adr-0007-combat-resolution-pipeline.md) — `CombatResolver` receives pre-resolved terrain context via `IReadOnlyTerrainQuery`
- [ADR-0008](adr-0008-ai-decision-system.md) — AI uses `IReadOnlyTerrainQuery` via `VisibleBattleView` snapshot
