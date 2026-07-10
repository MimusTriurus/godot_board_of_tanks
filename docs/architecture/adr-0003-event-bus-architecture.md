# ADR-0003: Event Bus Architecture

## Status
Accepted — **Amended 2026-07-10 (IGOUGO migration)**

> **Amendment 2026-07-10 (IGOUGO):** The `InitiativeResolved` event and the "initiative order displayable in the HUD / `TurnStarted` carries initiative order" GDD-requirement rows below are **VOID** — the per-unit Initiative system was removed. The HUD now shows a side-phase banner + acted-markers; `TurnPhaseChangedEvent`/`TurnStartedEvent` still drive phase state. Canonical: `design/gdd/turn-structure.md`. The event-bus architecture decision itself is unaffected.

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW (for this ADR) — the event bus is pure C# with zero `Godot.*` imports; engine post-cutoff changes do not affect it |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md` |
| **Post-Cutoff APIs Used** | None — concrete delegate types, `readonly record struct` payloads, and interface-based DI are all C# 10 / .NET 8 features confirmed in ADR-0002 |
| **Verification Required** | (1) Confirm `Initialize()` is called before `AddChild()` in all Presentation nodes. (2) Verify `internal` `Raise*` methods are NOT accessible from `IronHex.Presentation` (compile-time check). (3) Add `[InternalsVisibleTo("IronHex.Core.Tests")]` to Core for test access to `Raise*` methods. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (HexCoord used in event payloads), ADR-0002 (established delegate pattern and POCO boundary) |
| **Enables** | ADR-0006 (Turn Structure), ADR-0007 (Combat — extends the catalog with 11 combat events and explicitly supersedes 4 ADR-0003 combat events), ADR-0008 (AI — adds AiActionChosenEvent), ADR-0009 (Campaign/Garage — adds SlotUnlockedEvent, GarageUnitAddedEvent), ADR-0010 (Terrain — adds FireSpreadEvent, FloodAdvancedEvent, SmokeExpiredEvent) |
| **Blocks** | All simulation implementation stories — no simulation system may raise events until this ADR is Accepted and `ISimulationEventBus` is scaffolded |
| **Ordering Note** | This ADR formalizes the partial `ISimulationEventBus` stub introduced in ADR-0002. The concrete interface and event catalog here supersede the stub. The combat-event subset defined in §2 is **superseded by ADR-0007 §7** — ADR-0007's richer payloads are canonical; the superseded events are removed from this ADR. |

## Context

### Problem Statement
ADR-0002 established that simulation → presentation communication uses pure C# delegate events via `ISimulationEventBus`, not Godot `[Signal]`. However, ADR-0002 only introduced a partial stub (5 event types, no dispatch rules, no subscriber lifecycle spec). As the project grows, each simulation system will need to raise events, and each presentation system will need to subscribe. Without a formal, complete event bus spec:
- Developers will add event types ad-hoc, with inconsistent delegate naming and payload design
- Re-entrancy (a handler raising another event) will cause hard-to-reproduce ordering bugs
- Exception handling will be undefined: one bad renderer handler could crash the simulation
- The subscriber lifecycle (`_ExitTree()` unsubscription) will be inconsistently followed
- The boundary between "who can raise events" vs "who can only subscribe" will be blurred

This ADR defines the complete event catalog, all dispatch rules, the subscriber lifecycle contract, and the error handling policy.

### Constraints
- **POCO boundary** (ADR-0002): Event payloads must be `readonly record struct` types in `IronHex.Foundation` — no `Godot.*` imports
- **Synchronous dispatch** (ADR-0002): No `async/await` in the bus or handlers
- **No Godot signals** (ADR-0002): The bus uses C# delegate events, not `[Signal]`/`EmitSignal()`
- **Boundary enforcement**: Presentation may only subscribe; it must not be able to raise events
- **Single-threaded**: The simulation runs on the main thread; no thread-safety requirement for the bus itself
- **Scale**: Iron Hex has ~28 simulation event types at launch (11 combat events in ADR-0007, 6 new events in ADR-0008/0009/0010, 11 base events here); the catalog must be easy to extend without modifying the interface

### Requirements
- The full event catalog must be defined in this ADR and kept up-to-date as the canonical source
- Producers (Core simulation systems) must be the only code that can raise events
- Consumers (Presentation nodes) must be able to subscribe and unsubscribe cleanly
- Re-entrant dispatch (a handler raising an event) must be detected and rejected immediately
- Exception handling policy must be explicit; the bus must not silently swallow errors
- A test project must be able to raise events to unit-test presentation behavior

## Decision

### 1. Single Central Bus

One `SimulationEventBus` instance per battle, created by `TurnOrchestrator` in `IronHex.Core`. All simulation events go through this single object. No per-system buses. At this game's scale (~15 event types, 3 tanks, ~20 events/turn), a single bus is simple and sufficient.

### 2. Event Catalog

All payload types are `readonly record struct` in `IronHex.Foundation` (zero Godot imports). The catalog is split across several ADRs:

- **Base events** (11, defined here) — battle lifecycle, turn lifecycle, unit state, terrain, crew
- **Combat events** (11) — defined in **ADR-0007 §7** which supersedes the combat-event subset originally drafted here
- **Terrain extension events** (3) — defined in **ADR-0010** (fire spread, flood, smoke)
- **AI event** (1) — defined in **ADR-0008** (`AiActionChosenEvent`)
- **Campaign/Garage events** (2) — defined in **ADR-0009** (`SlotUnlockedEvent`, `GarageUnitAddedEvent`)

**Total catalog size: 28 events.** This ADR registers all events in `ISimulationEventBus`; the authoritative payload definitions live in the ADR that owns the domain.

> ⚠️ **Supersession note — combat events**: The original draft of this ADR defined `ShotFiredEvent(AttackerId, TargetId, AttackerPos, TargetPos)`, `ShotResolvedEvent`, `CritAppliedEvent`, the `CritEffect` enum `{TrackDisabled, GunDisabled, CrewInjured, AmmoExplosion, Fire, Immobilized}`, and `UnitStatusChangedEvent(flags)`. **ADR-0007 §7 supersedes all five of these** with richer, incompatible replacements. The superseded types are removed from this ADR; do not implement the old versions. Use ADR-0007's types exclusively.

```csharp
// src/Foundation/Events/EventPayloads.cs
namespace IronHex.Foundation;

// ── Battle Lifecycle ─────────────────────────────────────────────────
public readonly record struct BattleStartedEvent(
    int BattleId, ulong RngSeed, int MapSeed, int[] PlayerUnitIds, int[] EnemyUnitIds);

public readonly record struct BattleEndedEvent(
    BattleOutcome Outcome,    // Victory | Defeat
    int TurnNumber);

// ── Turn Lifecycle ───────────────────────────────────────────────────
public readonly record struct TurnStartedEvent(int TurnNumber);

public readonly record struct TurnPhaseChangedEvent(
    int TurnNumber, TurnPhase Previous, TurnPhase Current);

public readonly record struct TurnEndedEvent(int TurnNumber);

// ── Unit State ───────────────────────────────────────────────────────
public readonly record struct UnitMovedEvent(
    int UnitId, HexCoord From, HexCoord To);

public readonly record struct UnitFacingChangedEvent(
    int UnitId, int PreviousFacingAxis, int NewFacingAxis);

public readonly record struct UnitDestroyedEvent(
    int UnitId, bool IsOverkill, HexCoord LastPosition, int KillerUnitId);

// ── Combat events (11) — payload definitions in ADR-0007 §7 ──────────
// ShotFiredEvent       — firer, target, axis, ammo, terminalStep
// ShotPenetratedEvent  — firer, target, struckZone, damage, hpBefore, hpAfter
// ShotRicochetedEvent  — originHex, reflectionAxis
// CritRolledEvent      — target, rawRoll, modifiedRoll, critEffect
// UnitStateChangedEvent— unitId, oldState, newState, oldHp, newHp
// AmmoDetonationEvent  — originUnitId, originHex, splashDamagedUnitIds, chainDetonationUnitIds
// StatusEffectAppliedEvent — unitId, effect, durationTurns (0 = permanent)
// StatusEffectClearedEvent — unitId, effect
// FireTickEvent        — unitId, burnTurn, hpAfterTick, autoDetonationTriggered
// PushResolvedEvent    — pusherUnitId, targetUnitId, outcome, displacedUnitIds
// AmmoUsedEvent        — unitId, ammoType, remainingCount
// See: docs/architecture/adr-0007-combat-resolution-pipeline.md §7

// ── Terrain ──────────────────────────────────────────────────────────
public readonly record struct TerrainStateChangedEvent(
    HexCoord Cell, CoverState PreviousState, CoverState NewState);

// Terrain extension events (3) — payload definitions in ADR-0010:
// FireSpreadEvent       — originHex, newBurningHexes (ImmutableArray<HexCoord>)
// FloodAdvancedEvent    — newWave (1/2/3), affectedHexes (ImmutableArray<HexCoord>)
// SmokeExpiredEvent     — hex (HexCoord)
// See: docs/architecture/adr-0010-terrain-state-model.md

// ── Crew ─────────────────────────────────────────────────────────────
public readonly record struct CrewInjuredEvent(
    int UnitId, CrewRole Role, InjurySeverity Severity, bool IsKilled);
// CrewRole: Commander | Gunner | Driver | Loader
// InjurySeverity: Light | Severe | Fatal

public readonly record struct CrewRankChangedEvent(
    int UnitId, CrewRole Role, CrewRank PreviousRank, CrewRank NewRank);
// CrewRank: Recruit | Fighter | Veteran | Ace

// ── AI — payload definition in ADR-0008 ──────────────────────────────
// AiActionChosenEvent  — unitId, chosenAction, operationalGoal, dominantComponent, whyString
// (Presentation records the last-5 log and displays the intent icon.)
// See: docs/architecture/adr-0008-ai-decision-system.md

// ── Campaign / Garage — payload definitions in ADR-0009 ──────────────
public readonly record struct SlotUnlockedEvent(
    int NewSlotIndex, int TotalSlotsAfter);

public readonly record struct GarageUnitAddedEvent(
    int UnitId, GarageAddReason Reason);
// GarageAddReason: TrophyCapture | NewRecruit | RetreatedRecovery
```

### 3. Delegate Types

One concrete delegate per event type, all with `in` parameter (prevents boxing of large structs). Combat delegates (11) are also in `IronHex.Foundation` alongside their payload definitions — they are listed here for completeness but their payloads are defined in ADR-0007 §7.

```csharp
// src/Foundation/Events/EventDelegates.cs
namespace IronHex.Foundation;

// Base events (11)
public delegate void BattleStartedHandler      (in BattleStartedEvent e);
public delegate void BattleEndedHandler        (in BattleEndedEvent e);
public delegate void TurnStartedHandler        (in TurnStartedEvent e);
public delegate void TurnPhaseChangedHandler   (in TurnPhaseChangedEvent e);
public delegate void TurnEndedHandler          (in TurnEndedEvent e);
public delegate void UnitMovedHandler          (in UnitMovedEvent e);
public delegate void UnitFacingChangedHandler  (in UnitFacingChangedEvent e);
public delegate void UnitDestroyedHandler      (in UnitDestroyedEvent e);
public delegate void TerrainStateChangedHandler(in TerrainStateChangedEvent e);
public delegate void CrewInjuredHandler        (in CrewInjuredEvent e);
public delegate void CrewRankChangedHandler    (in CrewRankChangedEvent e);

// Combat events — ADR-0007 §7 (11)
public delegate void ShotFiredHandler           (in ShotFiredEvent e);
public delegate void ShotPenetratedHandler      (in ShotPenetratedEvent e);
public delegate void ShotRicochetedHandler      (in ShotRicochetedEvent e);
public delegate void CritRolledHandler          (in CritRolledEvent e);
public delegate void UnitStateChangedHandler    (in UnitStateChangedEvent e);
public delegate void AmmoDetonationHandler      (in AmmoDetonationEvent e);
public delegate void StatusEffectAppliedHandler (in StatusEffectAppliedEvent e);
public delegate void StatusEffectClearedHandler (in StatusEffectClearedEvent e);
public delegate void FireTickHandler            (in FireTickEvent e);
public delegate void PushResolvedHandler        (in PushResolvedEvent e);
public delegate void AmmoUsedHandler            (in AmmoUsedEvent e);

// Terrain extension — ADR-0010 (3)
public delegate void FireSpreadHandler          (in FireSpreadEvent e);
public delegate void FloodAdvancedHandler       (in FloodAdvancedEvent e);
public delegate void SmokeExpiredHandler        (in SmokeExpiredEvent e);

// AI — ADR-0008 (1)
public delegate void AiActionChosenHandler      (in AiActionChosenEvent e);

// Campaign / Garage — ADR-0009 (2)
public delegate void SlotUnlockedHandler        (in SlotUnlockedEvent e);
public delegate void GarageUnitAddedHandler     (in GarageUnitAddedEvent e);
```

### 4. ISimulationEventBus Interface

Defined in `IronHex.Foundation`. Exposes **subscriptions only** — no `Raise*` methods. Presentation code receives this interface type; it cannot raise events.

```csharp
// src/Foundation/Events/ISimulationEventBus.cs
namespace IronHex.Foundation;

/// <summary>
/// Subscription surface for simulation events. Consumers (Presentation) receive this interface.
/// Producers (Core simulation systems) use the concrete SimulationEventBus directly to call Raise*.
/// 
/// Subscriber lifecycle:
///   Subscribe: in Initialize(ISimulationEventBus bus)
///   Unsubscribe: in _ExitTree() — REQUIRED. Plain C# events hold strong references.
///
/// Event catalog: 28 total — 11 base (here), 11 combat (ADR-0007), 3 terrain extension (ADR-0010),
///                            1 AI (ADR-0008), 2 campaign/garage (ADR-0009).
/// </summary>
public interface ISimulationEventBus
{
    // ── Battle lifecycle ─────────────────────────────────────────────
    event BattleStartedHandler?       BattleStarted;
    event BattleEndedHandler?         BattleEnded;

    // ── Turn lifecycle ───────────────────────────────────────────────
    event TurnStartedHandler?         TurnStarted;
    event TurnPhaseChangedHandler?    TurnPhaseChanged;
    event TurnEndedHandler?           TurnEnded;

    // ── Unit state ───────────────────────────────────────────────────
    event UnitMovedHandler?           UnitMoved;
    event UnitFacingChangedHandler?   UnitFacingChanged;
    event UnitDestroyedHandler?       UnitDestroyed;

    // ── Combat (11) — payload types defined in ADR-0007 §7 ──────────
    event ShotFiredHandler?           ShotFired;
    event ShotPenetratedHandler?      ShotPenetrated;
    event ShotRicochetedHandler?      ShotRicocheted;
    event CritRolledHandler?          CritRolled;
    event UnitStateChangedHandler?    UnitStateChanged;
    event AmmoDetonationHandler?      AmmoDetonation;
    event StatusEffectAppliedHandler? StatusEffectApplied;
    event StatusEffectClearedHandler? StatusEffectCleared;
    event FireTickHandler?            FireTick;
    event PushResolvedHandler?        PushResolved;
    event AmmoUsedHandler?            AmmoUsed;

    // ── Terrain base + extension ─────────────────────────────────────
    event TerrainStateChangedHandler? TerrainStateChanged;   // generic cover transition
    event FireSpreadHandler?          FireSpread;            // ADR-0010
    event FloodAdvancedHandler?       FloodAdvanced;         // ADR-0010
    event SmokeExpiredHandler?        SmokeExpired;          // ADR-0010

    // ── Crew ─────────────────────────────────────────────────────────
    event CrewInjuredHandler?         CrewInjured;
    event CrewRankChangedHandler?     CrewRankChanged;

    // ── AI — payload type defined in ADR-0008 ────────────────────────
    event AiActionChosenHandler?      AiActionChosen;

    // ── Campaign / Garage — payload types defined in ADR-0009 ────────
    event SlotUnlockedHandler?        SlotUnlocked;
    event GarageUnitAddedHandler?     GarageUnitAdded;
}
```

### 5. SimulationEventBus Implementation

Defined in `IronHex.Core`. `Raise*` methods are `internal` — accessible only within the `IronHex.Core` assembly. `IronHex.Presentation` receives the object as `ISimulationEventBus` and cannot call `Raise*`.

```csharp
// src/Core/Events/SimulationEventBus.cs
using IronHex.Foundation;
namespace IronHex.Core;

/// <summary>
/// Concrete event bus. Created once per battle by TurnOrchestrator.
/// Raise* methods are internal — only Core simulation systems may raise events.
/// Passed to Presentation as ISimulationEventBus (subscription-only interface).
/// </summary>
public sealed class SimulationEventBus : ISimulationEventBus
{
    private bool _isDispatching;

    // ── Subscriptions (public — interface-visible) ────────────────────
    // Base (11)
    public event BattleStartedHandler?       BattleStarted;
    public event BattleEndedHandler?         BattleEnded;
    public event TurnStartedHandler?         TurnStarted;
    public event TurnPhaseChangedHandler?    TurnPhaseChanged;
    public event TurnEndedHandler?           TurnEnded;
    public event UnitMovedHandler?           UnitMoved;
    public event UnitFacingChangedHandler?   UnitFacingChanged;
    public event UnitDestroyedHandler?       UnitDestroyed;
    public event TerrainStateChangedHandler? TerrainStateChanged;
    public event CrewInjuredHandler?         CrewInjured;
    public event CrewRankChangedHandler?     CrewRankChanged;
    // Combat (11) — ADR-0007
    public event ShotFiredHandler?           ShotFired;
    public event ShotPenetratedHandler?      ShotPenetrated;
    public event ShotRicochetedHandler?      ShotRicocheted;
    public event CritRolledHandler?          CritRolled;
    public event UnitStateChangedHandler?    UnitStateChanged;
    public event AmmoDetonationHandler?      AmmoDetonation;
    public event StatusEffectAppliedHandler? StatusEffectApplied;
    public event StatusEffectClearedHandler? StatusEffectCleared;
    public event FireTickHandler?            FireTick;
    public event PushResolvedHandler?        PushResolved;
    public event AmmoUsedHandler?            AmmoUsed;
    // Terrain extension (3) — ADR-0010
    public event FireSpreadHandler?          FireSpread;
    public event FloodAdvancedHandler?       FloodAdvanced;
    public event SmokeExpiredHandler?        SmokeExpired;
    // AI (1) — ADR-0008
    public event AiActionChosenHandler?      AiActionChosen;
    // Campaign / Garage (2) — ADR-0009
    public event SlotUnlockedHandler?        SlotUnlocked;
    public event GarageUnitAddedHandler?     GarageUnitAdded;

    // ── Raise surface (internal — Core-only producers) ────────────────
    // Base
    internal void RaiseBattleStarted     (in BattleStartedEvent e)       => Dispatch(BattleStarted, e);
    internal void RaiseBattleEnded       (in BattleEndedEvent e)         => Dispatch(BattleEnded, e);
    internal void RaiseTurnStarted       (in TurnStartedEvent e)         => Dispatch(TurnStarted, e);
    internal void RaiseTurnPhaseChanged  (in TurnPhaseChangedEvent e)    => Dispatch(TurnPhaseChanged, e);
    internal void RaiseTurnEnded         (in TurnEndedEvent e)           => Dispatch(TurnEnded, e);
    internal void RaiseUnitMoved         (in UnitMovedEvent e)           => Dispatch(UnitMoved, e);
    internal void RaiseUnitFacingChanged (in UnitFacingChangedEvent e)   => Dispatch(UnitFacingChanged, e);
    internal void RaiseUnitDestroyed     (in UnitDestroyedEvent e)       => Dispatch(UnitDestroyed, e);
    internal void RaiseTerrainStateChanged(in TerrainStateChangedEvent e)=> Dispatch(TerrainStateChanged, e);
    internal void RaiseCrewInjured       (in CrewInjuredEvent e)         => Dispatch(CrewInjured, e);
    internal void RaiseCrewRankChanged   (in CrewRankChangedEvent e)     => Dispatch(CrewRankChanged, e);
    // Combat — ADR-0007
    internal void RaiseShotFired          (in ShotFiredEvent e)           => Dispatch(ShotFired, e);
    internal void RaiseShotPenetrated     (in ShotPenetratedEvent e)      => Dispatch(ShotPenetrated, e);
    internal void RaiseShotRicocheted     (in ShotRicochetedEvent e)      => Dispatch(ShotRicocheted, e);
    internal void RaiseCritRolled         (in CritRolledEvent e)          => Dispatch(CritRolled, e);
    internal void RaiseUnitStateChanged   (in UnitStateChangedEvent e)    => Dispatch(UnitStateChanged, e);
    internal void RaiseAmmoDetonation     (in AmmoDetonationEvent e)      => Dispatch(AmmoDetonation, e);
    internal void RaiseStatusEffectApplied(in StatusEffectAppliedEvent e) => Dispatch(StatusEffectApplied, e);
    internal void RaiseStatusEffectCleared(in StatusEffectClearedEvent e) => Dispatch(StatusEffectCleared, e);
    internal void RaiseFireTick           (in FireTickEvent e)            => Dispatch(FireTick, e);
    internal void RaisePushResolved       (in PushResolvedEvent e)        => Dispatch(PushResolved, e);
    internal void RaiseAmmoUsed           (in AmmoUsedEvent e)            => Dispatch(AmmoUsed, e);
    // Terrain extension — ADR-0010
    internal void RaiseFireSpread         (in FireSpreadEvent e)          => Dispatch(FireSpread, e);
    internal void RaiseFloodAdvanced      (in FloodAdvancedEvent e)       => Dispatch(FloodAdvanced, e);
    internal void RaiseSmokeExpired       (in SmokeExpiredEvent e)        => Dispatch(SmokeExpired, e);
    // AI — ADR-0008
    internal void RaiseAiActionChosen     (in AiActionChosenEvent e)      => Dispatch(AiActionChosen, e);
    // Campaign / Garage — ADR-0009
    internal void RaiseSlotUnlocked       (in SlotUnlockedEvent e)        => Dispatch(SlotUnlocked, e);
    internal void RaiseGarageUnitAdded    (in GarageUnitAddedEvent e)     => Dispatch(GarageUnitAdded, e);

    // ── Dispatch core ─────────────────────────────────────────────────
    // Generic delegate dispatch is not used (avoids boxing).
    // Each Dispatch overload matches its concrete delegate type.
    private void Dispatch(BattleStartedHandler? h, in BattleStartedEvent e)
    {
        CheckReentrant();
        _isDispatching = true;
        try     { h?.Invoke(e); }   // exceptions propagate — handler's responsibility to not throw
        finally { _isDispatching = false; }
    }
    // ... identical pattern for all 28 event types (omitted for brevity — see implementation)
}
```

> **Exception policy**: If a handler throws, the exception propagates from `Raise*`. The multicast chain **aborts** — remaining handlers after the throwing one are NOT invoked (standard .NET multicast delegate behavior). Handlers must not throw. In production, wrap presentation handlers in try/catch internally if they perform risky operations (file I/O, audio load).

> **Test access**: Add `[assembly: InternalsVisibleTo("IronHex.Core.Tests")]` to `IronHex.Core`'s `AssemblyInfo.cs` to allow test projects to call `Raise*` methods directly.

### 6. Re-Entrancy Policy

```csharp
private void CheckReentrant()
{
    if (_isDispatching)
        throw new InvalidOperationException(
            "Re-entrant SimulationEventBus dispatch detected. " +
            "A handler must not raise simulation events during dispatch.");
}
```

Handlers must treat events as notifications about **committed state** — they observe, animate, and display. They must not call back into the simulation or raise further events.

### 7. Subscriber Lifecycle

**Rule**: Subscribe in `Initialize(ISimulationEventBus bus)`, unsubscribe in `_ExitTree()`.  
**Rule**: `Initialize()` must be called **before `AddChild()`** (or before any battle starts). If called after node `_Ready()`, subscriptions made there will have seen `_bus == null`.

```csharp
// CORRECT: Initialize before AddChild
var renderer = new BattleRenderer();
renderer.Initialize(bus);      // ← subscribe first
AddChild(renderer);            // ← then add to tree

// ALSO CORRECT: Initialize in _Ready if bus is set before AddChild
```

### Architecture Diagram

```
IronHex.Foundation (no Godot)
┌─────────────────────────────────────────────────────────────────┐
│  ISimulationEventBus (interface — subscriptions only)            │
│  28 event delegate types (BattleStartedHandler, …)              │
│  11 base payload structs + 17 payload structs in other ADRs     │
└─────────────────────────────────────────────────────────────────┘
         ↑ implemented by             ↑ referenced as
IronHex.Core (no Godot)         IronHex.Presentation (Godot)
┌──────────────────────────┐    ┌────────────────────────────────┐
│  SimulationEventBus      │    │  BattleRenderer : Node          │
│  • event fields (public) │◄───│  • _bus: ISimulationEventBus   │
│  • Raise* (internal)     │    │  • Initialize(bus) → +=        │
│                          │    │  • _ExitTree() → -=            │
│  TurnOrchestrator ────────────►  Raise*(in payload)            │
│  CombatResolver   ────────────► (internal — Presentation       │
│  TerrainMap       ──────────┘    cannot call Raise*)           │
└──────────────────────────┘    └────────────────────────────────┘
```

## Alternatives Considered

### Alternative 1: Per-System Event Buses
- **Description**: Separate bus per simulation domain: `CombatEventBus`, `TerrainEventBus`, `TurnEventBus`. Presentation subscribes to each independently.
- **Pros**: Domain isolation; adding combat events doesn't touch the terrain bus
- **Cons**: Presentation nodes must hold references to multiple bus objects; wiring complexity grows with each new subsystem; subscriber lifecycle management multiplies.
- **Rejection Reason**: Over-engineering for 15 event types. A single bus is trivially extensible via new event type additions. Revisit if the catalog exceeds ~30 types.

### Alternative 2: Generic `EventBus<T>` with Dictionary dispatch
- **Description**: A single generic bus: `EventBus.Subscribe<ShotResolvedEvent>(handler)` backed by `Dictionary<Type, Delegate>`.
- **Pros**: Single implementation class; no per-event boilerplate
- **Cons**: Boxing `readonly struct` values into `Delegate` invocations; type erasure loses `in` parameter benefit; runtime type key lookup slower than direct delegate call; harder to discover what events exist.
- **Rejection Reason**: Performance regression (boxing struct payloads) and loss of discoverability. Concrete delegate types make the event catalog self-documenting.

### Alternative 3: Godot Signals
- **Description**: Use Godot's `[Signal]` system for all simulation → presentation communication.
- **Pros**: Editor debugger shows signal connections; familiar to GDScript developers
- **Cons**: Requires simulation emitters to extend `GodotObject`, importing Godot into Core and violating the POCO determinism boundary. **Established as a forbidden pattern in ADR-0002.**
- **Rejection Reason**: Forbidden by `godot_signals_in_simulation` registered in `docs/registry/architecture.yaml`.

## Consequences

### Positive
- Complete event catalog is the single source of truth for all simulation→presentation communication
- `internal` `Raise*` methods enforce producer/consumer separation at compile time — Presentation literally cannot raise events
- Concrete delegate types with `in` payloads: zero boxing, zero GC pressure per dispatch
- Re-entrancy guard converts ordering bugs from silent corruption into immediate, named exceptions
- Interface-based DI makes the bus easily swappable for a mock/spy in tests

### Negative
- 28 concrete delegate declarations and 28 `Dispatch` overloads = ~400 lines of boilerplate in `SimulationEventBus.cs`. This is intentional and self-documenting; consider a T4 template or source generator if the catalog grows beyond 35 types.
- **Multicast abort-on-throw**: If a handler throws, remaining handlers in the multicast chain are NOT invoked. This is standard .NET behavior but may be surprising. The policy is: handlers must not throw; if they do, they accept that subsequent handlers are skipped for that event.
- Hot-reload: `SimulationEventBus` lives in `IronHex.Core`; changes to it require a full editor rebuild (per ADR-0002 — not specific to this ADR).

### Risks
- **`Initialize()` called after `AddChild()`**: If a Presentation node subscribes in `_Ready()` but `Initialize()` is called after, `_bus` is `null` and the subscription silently doesn't happen. *Mitigation*: Assert `_bus != null` in `_Ready()` if subscriptions are there; enforce in code review that `Initialize()` precedes `AddChild()`.
- **`_ExitTree()` unsubscription omitted**: A node freed without unsubscribing holds a strong reference and may receive events after being freed. *Mitigation*: GdUnit4 memory leak test (per ADR-0002); code review checklist item.
- **`InternalsVisibleTo` + strong-naming**: If `IronHex.Core` is ever strong-named (signed), `[assembly: InternalsVisibleTo("IronHex.Core.Tests")]` requires the full public key of the test assembly. *Mitigation*: Do not strong-name unless required for a platform deployment; flag in CI if a signed build breaks test access.
- **Catalog staleness**: If a developer adds a new event type directly to `SimulationEventBus` without updating `ISimulationEventBus`, the event is unreachable by Presentation. *Mitigation*: CI contract test: serialize the `ISimulationEventBus` event count; fail if a new public event in `SimulationEventBus` is missing from the interface.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| `combat-system.md` | Presentation must show shot resolution visuals (tracer, impact, armor arc) | `ShotFiredEvent` + `ShotResolvedEvent` carry all data needed for visual playback |
| `combat-system.md` | Crit effects must trigger specific animations (fire, disabled track, detonation) | `CritAppliedEvent(CritRow, CritEffect)` carries the crit type for the renderer to select the correct VFX |
| `combat-system.md` | Overkill state must be visually distinguishable from normal destroy | `UnitDestroyedEvent.IsOverkill` flag enables wreck-vs-explosion renderer logic |
| `turn-structure.md` | HUD must reflect current phase (initiative → player → end-of-turn) | `TurnPhaseChangedEvent(Previous, Current)` drives HUD state machine |
| `turn-structure.md` | Turn counter and end-of-battle transition must be communicated to UI | `TurnStartedEvent`, `TurnEndedEvent`, `BattleEndedEvent(Outcome)` |
| `initiative.md` | Initiative order must be displayable in the HUD at turn start | `TurnStartedEvent` carries the ordered turn number; initiative order in `BattleState` (read by renderer) |
| `terrain.md` | Building destruction, fire spread, and rubble transitions must animate | `TerrainStateChangedEvent(Cell, PreviousState, NewState)` triggers the correct tile transition animation |
| `crew-system.md` | Crew injuries and rank promotions must display post-battle and during battle | `CrewInjuredEvent`, `CrewRankChangedEvent` enable real-time rank/injury indicators |
| `ai-system.md` | AI unit moves must be rendered identically to player moves | `UnitMovedEvent`, `UnitFacingChangedEvent` raised for all units regardless of AI vs player control |
| `tank-classes.md` | Unit status (disabled, suppressed, on fire) must be visually indicated | `UnitStatusChangedEvent(AddedFlags, RemovedFlags)` drives status icon visibility |

## Performance Implications
- **CPU**: Each `Raise*` call invokes O(n_subscribers) delegates where n ≤ 4 per event type. Delegate call overhead ≈ 5–15 ns each. At 20 events/turn with 4 subscribers each = 80 calls × 15 ns ≈ **1.2 µs per turn**. Negligible.
- **Memory**: Zero heap allocation per dispatch. `readonly record struct` payloads are stack-allocated or held as `in` references. The `SimulationEventBus` object itself: ~200 bytes (15 delegate fields, bool).
- **Load Time**: Zero — pure code.
- **Network**: Not applicable (single-player).

## Migration Plan
No existing code. Implementation order:
1. Create `src/Foundation/Events/EventPayloads.cs` — base 11 payload structs + delegates from ADR-0007/0008/0009/0010 payload defs
2. Create `src/Foundation/Events/EventDelegates.cs` — all 28 delegate types
3. Create `src/Foundation/Events/ISimulationEventBus.cs` — interface with 28 events
4. Create `src/Core/Events/SimulationEventBus.cs` — concrete class with `internal Raise*` (28 overloads)
5. Add `[assembly: InternalsVisibleTo("IronHex.Core.Tests")]` to Core's assembly attributes
6. Update ADR-0002's `ISimulationEventBus` stub to reference this ADR as the authoritative catalog

**Note**: Combat payload structs (ShotFiredEvent, CritRolledEvent, etc.) are defined alongside other combat types in `src/Foundation/Combat/CombatTypes.cs` per ADR-0007 §3. Terrain events (FireSpreadEvent, etc.) are defined in `src/Foundation/Terrain/TerrainTypes.cs` per ADR-0010. Only the base 11 payload structs live in `EventPayloads.cs`.

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| `IronHex.Presentation` compiles when calling `bus.RaiseShotFired(...)` via concrete type | Compile error — `RaiseShotFired` is `internal` to `IronHex.Core` |
| Subscribe handler, call `RaiseShotFired` from Core test | Handler invoked once with correct payload |
| Subscribe 3 handlers; second handler throws | First invoked; second throws; third NOT invoked; exception propagates from `Raise*` |
| Call `Raise*` from within a handler | Throws `InvalidOperationException` (re-entrancy guard) |
| Node subscribes, gets freed, event raised | `GdUnit4` memory test: no dangling subscriber; no handler called on freed node |
| `Initialize()` called before `AddChild()` | Subscriptions active when first event fires in `_Ready()` |
| Interface event count matches concrete class | CI: count of events in `ISimulationEventBus` (28) == count of `public event` fields in `SimulationEventBus` |
| `BattleState` unchanged by subscribing/unsubscribing | Bus operations are side-effect-free to simulation state |

## Related Decisions
- [ADR-0001](adr-0001-hex-coordinate-system.md) — `HexCoord` appears in `UnitMovedEvent`, `ShotFiredEvent`, `UnitDestroyedEvent`, `TerrainStateChangedEvent`
- [ADR-0002](adr-0002-deterministic-simulation-core-boundary.md) — Established the `ISimulationEventBus` pattern and delegate type convention; this ADR provides the complete, canonical definition
- [ADR-0006](adr-0006-turn-structure-phase-pipeline.md) — Raises `TurnStarted`, `TurnPhaseChanged`, `TurnEnded`, `BattleEnded`
- [ADR-0007](adr-0007-combat-resolution-pipeline.md) — **Supersedes ADR-0003's combat-event subset**; adds 11 combat events; canonical source for `ShotFiredEvent`, `CritRolledEvent`, `CritEffect` enum
- [ADR-0008](adr-0008-ai-decision-system.md) — Adds `AiActionChosenEvent`; subscribes to crew first-use + player-action events for the Veteran tracker
- [ADR-0009](adr-0009-campaign-garage-persistence.md) — Adds `SlotUnlockedEvent`, `GarageUnitAddedEvent`
- [ADR-0010](adr-0010-terrain-state-model.md) — Adds `FireSpreadEvent`, `FloodAdvancedEvent`, `SmokeExpiredEvent`
- `design/gdd/combat-system.md`, `design/gdd/turn-structure.md`, `design/gdd/terrain.md` — GDD event requirements drive the catalog
