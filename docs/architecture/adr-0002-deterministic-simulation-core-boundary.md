# ADR-0002: Deterministic Simulation Core Boundary

## Status
Accepted — **Amended 2026-07-10 (IGOUGO migration)**

> **Amendment 2026-07-10 (IGOUGO):** `InitiativeTracker`, the `InitiativeResolvedEvent` / `InitiativeResolvedHandler` types, and the `InitiativeResolved` bus event referenced below are **VOID** — the per-unit Initiative system was removed. Turn order is now side-phase IGOUGO owned by `TurnOrchestrator` (`first_mover`); see `design/gdd/turn-structure.md`. The determinism-boundary decision itself (POCO core, `Pcg32`, synchronous pipeline) is unaffected.

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | HIGH (Godot 4.6 is post-LLM-cutoff) — but the simulation layer deliberately avoids all engine APIs; engine risk applies only to the Presentation boundary |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | None in simulation. Presentation-side risk: Jolt is now the default physics backend (4.6) — simulation explicitly does NOT use physics APIs; boundary isolates this. |
| **Verification Required** | (1) Confirm Godot editor builds correctly from the Presentation `.csproj` with Foundation + Core as `<ProjectReference>` libraries. (2) Verify Foundation + Core unit tests run headlessly via `dotnet test` without a Godot instance. (3) Confirm hot-reload works for Presentation-only changes; document that Foundation/Core changes require a full editor rebuild. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Hex Coordinate System) — `HexCoord` must be a POCO type in `IronHex.Foundation` before the boundary can be enforced |
| **Enables** | ADR-0003 (Event Bus Architecture), ADR-0004 (Save/Load Serialization), ADR-0005 (Data Config Pipeline) |
| **Blocks** | All simulation implementation stories — no combat, initiative, terrain, or AI code may be written until this ADR is Accepted and the project structure is scaffolded |
| **Ordering Note** | ADR-0001 defines the first Foundation type; this ADR defines the rules that govern all Foundation and Core types. Must be Accepted before any simulation module is implemented. |

## Context

### Problem Statement
Iron Hex's simulation (combat shot resolution, initiative ordering, terrain state transitions, AI decision-making, crew injury and promotion) must produce **identical outputs given identical inputs** — on Windows, macOS, Linux, iOS, and Android, across any Godot 4.x minor version, and across any machine running tests in CI. Godot's built-in systems violate this:

- **Jolt physics** (default in 4.6) uses floating-point arithmetic; results may vary by platform and driver.
- **`Godot.RandomNumberGenerator`** uses an internal algorithm not guaranteed stable across engine versions.
- **Godot signal dispatch** depends on `GodotObject` lifetime and the scene tree — incompatible with headless simulation testing.
- **`Godot.*` types** (`Vector2`, `Resource`, `Node`) in simulation code couple it to the engine runtime, making headless unit tests impossible.

Without an explicit, enforced boundary, engine types drift into simulation code as the project grows. This ADR defines the boundary and the mechanisms that enforce it.

### Constraints
- **Boundary must be physically enforceable** — not just a convention. A junior developer must not be able to accidentally import `Godot.*` into a simulation file without an immediate, visible error.
- **All simulation code must be headlessly unit-testable** — no Godot editor required to run simulation tests.
- **RNG must be cross-platform deterministic** — same seed → same sequence on any platform, any .NET 8+ runtime.
- **Jolt remains configured** — terrain collisions and visual physics (ragdolls, debris) may use Jolt in the Presentation layer. Only simulation is isolated.
- **Replay and save/load** — simulation state must be serializable without Godot APIs (for ADR-0004).
- **Single-player** — no network synchronization requirement; determinism is for replay and cross-platform consistency only.

### Requirements
- Foundation and Core assemblies must not reference `GodotSharp.dll` or any `Godot.*` namespace
- RNG must be a custom implementation with a fixed, documented algorithm
- Simulation must receive inputs as pure C# command objects and emit outputs as pure C# event structs
- The ordered end-of-turn phase pipeline must execute synchronously (no `async/await`) in deterministic order
- Simulation state must be a serializable pure C# object graph

## Decision

### 1. Three-Assembly Project Structure

The project is split into three C# assemblies:

| Assembly | File | Type | Godot SDK |
|----------|------|------|-----------|
| `IronHex.Foundation` | `src/Foundation/IronHex.Foundation.csproj` | Class library | ❌ None |
| `IronHex.Core` | `src/Core/IronHex.Core.csproj` | Class library | ❌ None |
| `IronHex.Presentation` | `IronHex.Presentation.csproj` | Godot project root | ✅ `Godot.NET.Sdk` |

**Reference chain**: `Presentation` → `Core` → `Foundation`. No upward references.

The Godot editor builds `IronHex.Presentation.csproj` directly; `IronHex.Foundation` and `IronHex.Core` are pulled in transitively via `<ProjectReference>`. The editor's Build button and hot-reload apply only to the Presentation assembly. **Foundation/Core changes require a full editor rebuild** (Ctrl+Shift+B or `dotnet build`).

### 2. Layer Rules

```
┌────────────────────────────────────────────────────────────────────┐
│  PRESENTATION   IronHex.Presentation                               │
│  Godot.Node scenes, renderers, audio, input adapters               │
│  Subscribes to simulation events via C# delegates (not Signals)    │
│  MUST unsubscribe in _ExitTree() — strong reference danger         │
├════════════════════════════════════════════════════════════════════╡
│  ▲ DETERMINISM BOUNDARY — no using Godot; below this line ▲       │
├════════════════════════════════════════════════════════════════════╡
│  CORE   IronHex.Core                                               │
│  CombatResolver, InitiativeTracker, TerrainMap, AIPlanner          │
│  Pure C# — may reference Foundation only                           │
│  Raises events via ISimulationEventBus (passed at construction)    │
├────────────────────────────────────────────────────────────────────┤
│  FOUNDATION   IronHex.Foundation                                   │
│  HexCoord, Pcg32, ArmorFacing, CoverState, event payload structs   │
│  Pure C# — System.* only; no external package references           │
└────────────────────────────────────────────────────────────────────┘
```

**Layer enforcement rules** (CI-checked):
- `src/Foundation/**/*.cs` — must contain **no** `using Godot;` statements
- `src/Core/**/*.cs` — must contain **no** `using Godot;` statements
- `src/Foundation/IronHex.Foundation.csproj` — must contain **no** `<PackageReference Include="GodotSharp"` reference
- `src/Core/IronHex.Core.csproj` — same

### 3. PCG32 Random Number Generator

Simulation uses a single `Pcg32` instance, seeded at battle start. It is **not** `Godot.RandomNumberGenerator` (engine-version-dependent algorithm) and **not** `System.Random` (algorithm changed in .NET 6 and carries no contractual stability guarantee across minor versions).

`Pcg32` is a `struct` in `IronHex.Foundation`. It is passed into simulation systems by reference at construction — not accessed as a singleton.

```csharp
// src/Foundation/Rng/Pcg32.cs
namespace IronHex.Foundation;

/// <summary>
/// PCG32 pseudorandom number generator.
/// Cross-platform deterministic: same seed → same sequence on any .NET 8+ runtime.
/// Algorithm: PCG-XSH-RR (O'Neill 2014). State: 2 × ulong (16 bytes).
/// </summary>
public struct Pcg32
{
    private ulong _state;
    private ulong _inc;       // must always be odd

    public Pcg32(ulong seed, ulong sequence = 1)
    {
        _state = 0UL;
        _inc = (sequence << 1) | 1UL;   // ensure odd
        NextUInt();           // advance once
        _state += seed;
        NextUInt();           // mix seed in
    }

    /// <summary>Returns the next uniformly distributed 32-bit unsigned integer.</summary>
    public uint NextUInt()
    {
        var oldState = _state;
        _state = unchecked(oldState * 6364136223846793005UL + _inc);  // LCG step
        var xorShifted = (uint)(((oldState >> 18) ^ oldState) >> 27);
        var rot = (int)(oldState >> 59);
        return (xorShifted >> rot) | (xorShifted << (-rot & 31));      // XSH-RR output
    }

    /// <summary>
    /// Returns a random int in [minInclusive, maxExclusive).
    /// Note: modulo reduction introduces negligible bias for small ranges (≤6).
    /// Iron Hex dice rolls (crit rows 1–5, initiative 1–3) are well within this limit.
    /// </summary>
    public int NextInt(int minInclusive, int maxExclusive) =>
        minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));

    /// <summary>Returns true with the given probability (0.0–1.0).</summary>
    public bool NextBool(float probability) =>
        NextUInt() < (uint)(probability * uint.MaxValue);
}
```

**Seeding protocol**: One `Pcg32` instance per battle. Seed is derived from: `(campaignTurnNumber << 32) | mapSeed`. The seed is stored in `BattleState` and included in save data for deterministic replay.

### 4. Simulation Event Communication

Simulation raises pure C# events — not Godot `[Signal]`. Event payloads are `readonly record struct` types defined in `IronHex.Foundation` (no Godot.* imports). Presentation nodes subscribe via concrete delegate types and **must unsubscribe in `_ExitTree()`**.

```csharp
// src/Foundation/Events/ — event payload types (no Godot.*)
namespace IronHex.Foundation;

public readonly record struct CombatResolvedEvent(
    int AttackerId,
    int TargetId,
    int DamageDealt,
    ArmorFacing Arc,
    bool IsOverkill,
    bool IsCrit,
    int CritRow);         // 0 if not crit

public readonly record struct TankDestroyedEvent(
    int TankId,
    bool IsOverkill,
    HexCoord Position);

public readonly record struct InitiativeResolvedEvent(
    int[] OrderedUnitIds);  // indices into BattleState.Units

public readonly record struct TurnPhaseChangedEvent(
    TurnPhase NewPhase);

// Delegate types — concrete, not generic Action<T>, to enable 'in' passing
public delegate void CombatResolvedHandler(in CombatResolvedEvent e);
public delegate void TankDestroyedHandler(in TankDestroyedEvent e);
public delegate void InitiativeResolvedHandler(in InitiativeResolvedEvent e);
public delegate void TurnPhaseChangedHandler(in TurnPhaseChangedEvent e);
```

```csharp
// src/Foundation/Events/ISimulationEventBus.cs
namespace IronHex.Foundation;

/// <summary>
/// Event bus interface for simulation → presentation communication.
/// Implemented by a concrete class in IronHex.Core; consumed by IronHex.Presentation.
/// </summary>
public interface ISimulationEventBus
{
    event CombatResolvedHandler?   CombatResolved;
    event TankDestroyedHandler?    TankDestroyed;
    event InitiativeResolvedHandler? InitiativeResolved;
    event TurnPhaseChangedHandler? TurnPhaseChanged;
    // Extend as simulation systems are implemented
}
```

```csharp
// Presentation node usage — CORRECT PATTERN
// src/Presentation/Battle/BattleRenderer.cs
using Godot;
using IronHex.Foundation;
namespace IronHex.Presentation;

public partial class BattleRenderer : Node
{
    private ISimulationEventBus _bus = null!;

    public void Initialize(ISimulationEventBus bus)
    {
        _bus = bus;
        _bus.CombatResolved += OnCombatResolved;   // subscribe
        _bus.TankDestroyed  += OnTankDestroyed;
    }

    public override void _ExitTree()
    {
        // ⚠️ REQUIRED: plain C# events hold strong references.
        // Without this, the node is kept alive after the scene is freed.
        _bus.CombatResolved -= OnCombatResolved;
        _bus.TankDestroyed  -= OnTankDestroyed;
    }

    private void OnCombatResolved(in CombatResolvedEvent e) { /* update visuals */ }
    private void OnTankDestroyed(in TankDestroyedEvent e)   { /* play death anim */ }
}
```

### 5. End-of-Turn Phase Pipeline

All phase transitions are **synchronous** (no `async/await` in simulation). The ordered phase sequence is defined in the turn-structure GDD and owned by `TurnOrchestrator` in `IronHex.Core`. This ADR mandates:
- Phases execute in strict document order (no concurrent phase dispatch)
- Each phase completes fully before the next begins
- The `Pcg32` RNG is consumed in a fixed order within each phase
- No phase may observe partial state from a subsequent phase

The detailed phase order is specified in `design/gdd/turn-structure.md`. This ADR enforces the *architecture* of the pipeline (synchronous, ordered, single-RNG-stream); the *content* of each phase is the turn-structure module's responsibility.

### 6. Simulation State

`BattleState` is a pure C# sealed class with no `GodotObject` inheritance. It holds all game state for one battle and can be deep-copied for replay without Godot serialization.

```csharp
// src/Core/State/BattleState.cs
namespace IronHex.Core;

/// <summary>
/// Complete game state for one battle. No GodotObject references.
/// Serializable via System.Text.Json for save/load (ADR-0004).
/// </summary>
public sealed class BattleState
{
    public required int BattleId          { get; init; }
    public required ulong RngSeed         { get; init; }   // for replay
    public required int TurnNumber        { get; set; }
    public required TurnPhase CurrentPhase { get; set; }
    public required UnitState[] Units     { get; init; }
    public required TerrainCellState[] TerrainCells { get; init; }
    // Extended by each simulation module as needed
}
```

### Architecture Diagram

```
Input (player action / AI decision)
        │
        ▼
┌─────────────────────────────────────────────────────────────────────┐
│  PRESENTATION  (IronHex.Presentation.csproj — Godot.NET.Sdk)       │
│                                                                     │
│  InputAdapter.cs   BattleRenderer.cs   HudRenderer.cs  AudioMgr.cs │
│       │                ▲                     ▲              ▲        │
│  Command objects       └─────────────────────┴──────────────┘       │
│       │                      C# delegate events (not Signals)       │
└───────│─────────────────────────────────────────────────────────────┘
        │ command (pure C# POCO)             ▲ events (Foundation structs)
═══════ DETERMINISM BOUNDARY ══════════════════════════════════════════
        │                                   │
        ▼                                   │
┌─────────────────────────────────────────────────────────────────────┐
│  CORE  (IronHex.Core.csproj — no Godot)                             │
│                                                                     │
│  TurnOrchestrator → CombatResolver, InitiativeTracker, TerrainMap  │
│       │                    │ reads/writes BattleState               │
│       └────────────────────┼──── Pcg32 (single RNG stream) ────────┤
│                            │                                        │
│                SimulationEventBus.Raise(event struct)               │
└─────────────────────────────────────────────────────────────────────┘
                             │ references
┌─────────────────────────────────────────────────────────────────────┐
│  FOUNDATION  (IronHex.Foundation.csproj — System.* only)            │
│                                                                     │
│  HexCoord   Pcg32   ArmorFacing   CoverState                        │
│  Event payload record structs   ISimulationEventBus interface       │
└─────────────────────────────────────────────────────────────────────┘
```

## Alternatives Considered

### Alternative 1: Single .csproj + namespace convention + CI grep
- **Description**: One `IronHex.csproj` file containing all code. Namespace convention (`IronHex.Foundation.*`, `IronHex.Core.*`) plus a CI grep rule enforcing no `using Godot;` in Foundation/Core files.
- **Pros**: Simpler project structure; easier for developers new to multi-project .NET; hot-reload works for all code.
- **Cons**: No physical enforcement — a junior developer can add `using Godot;` and the IDE autocompletes it without error. CI catches it only on push. No physical separation of test surface.
- **Rejection Reason**: The forbidden-pattern CI rule registered in ADR-0001 is necessary but not sufficient. Physical assembly separation makes Foundation/Core **fail to compile** if a Godot type is referenced — immediate feedback, not deferred to CI.

### Alternative 2: Roslyn Analyzer for boundary enforcement
- **Description**: A custom Roslyn analyzer that reports a compile error for any `using Godot;` in files under `src/Foundation/` or `src/Core/`.
- **Pros**: Compile-time enforcement without assembly split; hot-reload preserved for all layers; IDE shows errors inline.
- **Cons**: Requires writing and maintaining a Roslyn analyzer. Godot's C# build pipeline may not invoke all analyzers the same way in-editor vs CI. Complexity cost is high for a small team.
- **Rejection Reason**: The three-assembly approach achieves the same enforcement via standard .NET project system without custom tooling. The hot-reload loss (Foundation/Core require full rebuild) is an acceptable trade-off.

### Alternative 3: Godot Signals for simulation events
- **Description**: Use Godot's `[Signal]` system for all simulation → presentation communication.
- **Pros**: Godot-native; editor debugger shows signal connections; familiar to GDScript developers.
- **Cons**: Requires simulation emitters to extend `GodotObject` — imports Godot into Core, violating the determinism boundary. Signal dispatch depends on the scene tree; headless testing of simulation becomes impossible.
- **Rejection Reason**: Non-negotiable architectural violation. Simulation must not depend on Godot's object model.

### Alternative 4: System.Random (seeded)
- **Description**: Use `new System.Random(seed)` as the simulation RNG.
- **Pros**: Zero implementation cost; available everywhere.
- **Cons**: Microsoft changed `System.Random`'s internal algorithm in .NET 6 (from subtractive LCG to Xoshiro256**). The sequence is **not contractually guaranteed** to be stable across .NET versions. A save game with seed X may replay differently on a different .NET patch version.
- **Rejection Reason**: Save/load determinism and cross-version replay require a fixed algorithm we control. PCG32 is the canonical choice: small state (16 bytes), excellent statistical quality, documented algorithm.

## Consequences

### Positive
- Foundation and Core compile errors immediately if anyone imports `Godot.*` — no deferred CI discovery
- Simulation unit tests run via `dotnet test IronHex.Core.csproj` with no Godot editor — fast headless CI
- `Pcg32` guarantees identical sequences on Windows/macOS/Linux/iOS/Android across .NET 8+ patch versions
- Save games are replayable deterministically by replaying the seed and command sequence
- Event payload structs are value types — no GC pressure from simulation events

### Negative
- Three `.csproj` files add project setup complexity. New team members must understand the assembly structure.
- **Foundation/Core changes lose hot-reload**: changes to simulation code require a full editor rebuild (~5–15 seconds for a small project). Presentation-only changes (UI, visuals) retain hot-reload.
- Presentation nodes must manually unsubscribe from simulation events in `_ExitTree()`. Forgetting this causes memory leaks or use-after-free (event fires on a freed node). This is a discipline requirement, not an automatic system.

### Risks
- **Event bus surface grows unbounded**: As features are added, `ISimulationEventBus` may become too large. *Mitigation*: Group by subsystem (combat bus, UI bus, audio bus) if the surface exceeds ~12 event types.
- **Foundation assembly references**: It is possible to add a `<PackageReference>` to a Godot package from Foundation's `.csproj`. CI must check project file references, not just `using` statements. *Mitigation*: CI grep: `src/Foundation/*.csproj` must not contain `GodotSharp`.
- **`NextInt` modulo bias**: `NextInt` uses modulo reduction, which introduces a slight bias when the range does not divide `uint.MaxValue + 1` evenly. For Iron Hex's dice rolls (crit rows 1–5, initiative modifiers 1–3), this bias is ≤0.00001% and statistically negligible. *Mitigation*: Code comment documents this; replace with rejection sampling only if a future statistical audit flags it.
- **Presentation event unsubscription discipline**: Developers unfamiliar with C# memory management may omit `_ExitTree()` unsubscription. *Mitigation*: Add a GdUnit4 memory leak test that frees a node and verifies the event bus has no remaining subscribers.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| `combat-system.md` | Shot resolution must be deterministic (same inputs → same crit row, same damage) | `Pcg32` seeded RNG + synchronous pipeline; simulation state is POCO; no engine float math |
| `combat-system.md` | Crit table roll is a gated consequence (only when pen succeeds) | `Pcg32.NextInt(1, 6)` called in CombatResolver after penetration check; fixed call order in pipeline |
| `initiative.md` | Initiative ordering must be deterministic; tiebreak is class-based not random | `InitiativeTracker` in Core; class-based tiebreak (Light > Medium > SPG > Heavy) is pure integer comparison |
| `terrain.md` | Terrain state transitions (fire spread, ditch stuck) must be deterministic and ordered | `TerrainMap` in Core; transitions are a synchronous phase in the end-of-turn pipeline |
| `turn-structure.md` | End-of-turn phase pipeline must execute in strict order (fire tick → burn counter → detonation check → terrain) | `TurnOrchestrator` in Core enforces synchronous phase ordering; `Pcg32` is consumed in a fixed, documented order |
| `crew-system.md` | Crew injury and promotion are deterministic (field-control + cause-of-death, not RNG) | No RNG used for crew outcomes; deterministic condition checks in Core with no engine dependencies |
| `ai-system.md` | AI decisions must be deterministic given the same BattleState | `AIPlanner` in Core; reads `BattleState` (pure C# POCO); uses `Pcg32` for tie-breaking only |
| `campaign-operations.md` | Campaign save/load must preserve battle replay | `BattleState` serializable via `System.Text.Json`; seed stored in save; command log enables replay |
| `garage-supply.md` | Repair cost formula is pure math (no RNG) | `SupplyCalculator` in Core; pure integer arithmetic, no engine calls |
| `upgrades-synergies.md` | Upgrade slot application must be deterministic | `UpgradeApplicator` in Core; applies modifiers as integer additions to `UnitState` |

## Performance Implications
- **CPU**: `Pcg32.NextUInt()` ≈ 3–5 ns (2 multiplications + shift + rotate). A full battle resolution with ~30 random calls is <200 ns RNG overhead — negligible.
- **Memory**: `BattleState` for a 3-tank / 11-hex map: ~5 KB. Well within the 512 MB mobile budget.
- **Simulation event dispatch**: Delegate invocation for a `readonly struct` event ≈ 10–20 ns (direct call, no boxing with concrete delegate + `in` parameter). ≤15 events per turn = <1 µs event overhead.
- **Load Time**: Zero — no assets; assembly startup is instant.
- **Network**: Not applicable (single-player).

## Migration Plan
No existing code. Greenfield implementation. Project scaffolding required before any simulation code is written:
1. Create `src/Foundation/IronHex.Foundation.csproj` (class library, `net9.0`, no Godot SDK)
2. Create `src/Core/IronHex.Core.csproj` (class library, `net9.0`, `<ProjectReference>` to Foundation)
3. Update `IronHex.Presentation.csproj` to add `<ProjectReference>` to Core; target `net9.0` (+`net9.0-android` for the Android export)

   > **TFM standardized 2026-05-31:** single `net9.0` across all three assemblies (`net9.0-android` for Presentation's Android export). `.NET 9` is mandatory for Google Play / Android 15+ (16 KB page alignment — a confirmed 4.4→4.5 requirement); no `net8.0`-exclusive API is in use, so a single TFM avoids multi-target overhead and a needless cross-runtime serialization-determinism surface. Recorded in ADR-0004 §Engine Compatibility.
4. Implement `HexCoord` in Foundation (ADR-0001) and `Pcg32` in Foundation
5. Add CI steps: `dotnet build` + `dotnet test IronHex.Core.Tests.csproj` (headless)
6. Add CI grep: no `using Godot;` in `src/Foundation/` or `src/Core/`

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| `Pcg32(seed: 42, sequence: 1).NextUInt()` called 5× | Fixed, documented output sequence (record golden values in test) |
| Same seed + same commands → same `BattleState` after full turn | Deterministic replay test (GdUnit4 integration test) |
| `dotnet test IronHex.Core.Tests.csproj` (no Godot) | All simulation tests pass without Godot editor running |
| `src/Foundation/IronHex.Foundation.csproj` compiled in isolation | Succeeds with no reference to GodotSharp |
| `src/Core/IronHex.Core.csproj` compiled in isolation | Succeeds with no reference to GodotSharp |
| CI grep: no `using Godot;` in `src/Foundation/` | 0 matches |
| CI grep: no `using Godot;` in `src/Core/` | 0 matches |
| `BattleState` round-trip: serialize → deserialize via `System.Text.Json` | All fields preserved, equality holds |
| Presentation node freed without unsubscribing | Memory leak test detects dangling subscriber |

## Related Decisions
- ADR-0001 — `HexCoord` in `IronHex.Foundation` is the first example of the Foundation pattern this ADR defines
- ADR-0003 (Event Bus Architecture) — formalizes the `ISimulationEventBus` interface introduced here
- ADR-0004 (Save/Load Serialization) — uses `BattleState` (pure C# POCO) defined by this ADR
- `design/gdd/turn-structure.md` — defines the specific phase sequence; this ADR mandates the synchronous ordered-pipeline architecture
- `docs/architecture/architecture.md` §3: System Layer Map (all 5 layers and their rules)
