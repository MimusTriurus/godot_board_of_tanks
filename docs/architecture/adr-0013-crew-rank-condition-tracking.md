# ADR-0013: Crew Rank Condition Tracking

## Status
Accepted

## Date
2026-05-31

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core (progression / persistence) |
| **Knowledge Risk** | LOW — `CrewRoster` is a sealed POCO in `IronHex.Core` with zero `using Godot;`. All crew progression, condition tracking, deterministic injury resolution, and brotherhood logic are pure C# value/reference types. Identical risk profile to `CampaignDirector`/`GarageManager` (ADR-0009) and `TerrainBoard` (ADR-0010). |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `breaking-changes.md`, `deprecated-apis.md`; ADR-0004 §4/§5 (DTOs + source-gen context), ADR-0009 (save scopes, inter-battle flow) |
| **Post-Cutoff APIs Used** | None. Crew state serializes via `System.Text.Json` source generation (ADR-0004 stack). |
| **Verification Required** | (1) CI grep `using Godot` over `src/Core/Crew/` returns empty. (2) All non-flags crew enums (`CrewRank`, `CrewSlot`, `VeteranSkill`, `WoundState`, `BrotherhoodTier`) annotated with the **generic** `[JsonConverter(typeof(JsonStringEnumConverter<TEnum>))]` — the generic form is AOT/IL2CPP-safe under `JsonSerializerIsReflectionEnabledByDefault=false`; the non-generic runtime-registered form is NOT. (3) `CrewState` and `Dictionary`/collection members registered with explicit `[JsonSerializable]` in `SaveDataJsonContext` (ADR-0004 follow-up). (4) Project targets a single `net9.0` (`net9.0-android` for the Android export) — TFM standardized project-wide 2026-05-31 (ADR-0004); crew DTOs serialize on `net9.0` on all platforms. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0002 (POCO boundary, synchronous pipeline, deterministic — crew injury is no-RNG), ADR-0004 (`CrewState` persisted via `SaveSerializer`; permanent deaths → LossLog in profile.json; active progression in campaign.json), ADR-0005 (all crew thresholds/radii/wound-durations from `GameConfig.CrewConfig` — **requires expansion, see Ordering Note**), ADR-0009 (`GarageManager` owns roster assignment + reserve/brotherhood battle-count timers; `CampaignDirector` invokes crew progression during inter-battle flow and supplies `BattleResult`) |
| **Enables** | ADR-0014 (Upgrades — crew skill flags pair with upgrades via the synergy matrix; `CrewSkillFlags` query is read by the upgrade-effect layer) |
| **Blocks** | All crew implementation stories (rank tracking, condition counters, deterministic injury, brotherhood, skill-flag delivery) cannot begin until this ADR is Accepted |
| **Ordering Note** | Requires a **`CrewConfig` expansion in ADR-0005**: the current placeholder (`AcePromoKillsRequired`, `VeteranBattlesRequired`) covers only 2 of 9 rank thresholds. Must add all 9 per-slot/rank thresholds, `BrotherhoodThreshold` (5), `TacticianRadius` (3), `IntuitionRadius` (2), `KillerSplashRadius` (2), and wound durations (`LightWoundBattles`=1, `HeavyWoundBattles`=2). Parallels the TurnConfig/CombatConfig/AiConfig/TerrainConfig amendments. Also requires an ADR-0004 follow-up: register `CrewState` + crew collection types in `SaveDataJsonContext`. ADR-0005 must reach Accepted before ADR-0013. |

## Context

### Problem Statement
The crew-system.md GDD specifies the game's **primary progression loop**: 3 named crew per tank (Commander/Driver/Gunner), each an independent 4-rank ladder unlocked by observable combat conditions (not XP/time), a deterministic 7-priority crew-injury table, and a per-trio Combat Brotherhood bonus. No ADR defines where crew progression state lives, how the mixed condition types (per-battle / campaign-total / consecutive-streak) are tracked deterministically, how crew skills reach Combat without violating the `unit_combat_state` write-ownership rule, or how the deterministic injury table consumes `BattleResult`. architecture.md:316 erroneously proposes a Godot `Resource` for `CrewRecord` — a hard violation of the POCO boundary and `godot_resource_serialization`.

Without this ADR: five crew requirements (TR-crew-001/002/003/006/009) are unarchitectured; the architecture.md `Resource` note would lead implementers to break the determinism boundary; and no crew implementation story can start.

### Constraints
- **POCO boundary** (ADR-0002): `CrewRoster` in `IronHex.Core`; crew state types in `IronHex.Foundation`; no `using Godot;`. `CrewState` serialized via `System.Text.Json` source gen — **never** a Godot `Resource`/`.tres`.
- **Deterministic, no RNG** (ADR-0002 + TR-crew-004): crew injury and promotion are pure threshold/priority logic — no `Pcg32` draw at any step. (Supersedes the former D3 injury roll.)
- **Single writer for combat state** (ADR-0007 `direct_unit_hp_write`): Crew may not write unit HP/status. Skill flags are **read by Combat at battle setup**, baked into init-only effective state.
- **No re-entrancy** (ADR-0003 `reentrant_event_dispatch`): condition counters are **not** incremented inside live battle-event handlers; they are batched and applied once at battle end.
- **Data-driven** (ADR-0005 `hardcoded_gameplay_values`): all thresholds, radii, brotherhood/wound values from `GameConfig.CrewConfig`.
- **Roster ownership** (ADR-0009 `garage_supply_and_roster`): `GarageManager` owns tank-roster assignment and the reserve-recovery + brotherhood battle-count timers; `CrewRoster` owns crew *progression* state and reads those counts.

### Requirements
- 3 independent crew slots per tank, each its own rank ladder + condition counters (TR-crew-001)
- Rank-up via running event counters vs config thresholds; sequential Recruit→Fighter→Veteran→Ace, no skips (TR-crew-002)
- Compound (Gunner Ace) + streak (Commander Ace) conditions, some per-battle, some campaign-total (TR-crew-003)
- Deterministic 7-priority injury table over boolean inputs; all 3 crew identical outcome; ammo-detonation = instant kill (TR-crew-004)
- Crew skill active/inactive flags exposed to Combat; Combat owns implementation (TR-crew-005)
- Additive deltas on base stats; never redefine base (TR-crew-006)
- Crew state (rank, chosen Veteran skill, wound, brotherhood) persists + save/load (TR-crew-007); Veteran choice immutable (TR-crew-008)
- Brotherhood per-trio bonus (≥5 shared battles, composition unchanged), resets on death/reassignment; tiers consumed by Initiative + Combat (TR-crew-009)
- Cross-system modifier delivery to Initiative, Turn (Tactician/Instinct), Combat (TR-crew-010/011)
- Thresholds external (TR-crew-012); all crew state changes to audit log (TR-crew-013)

## Decision

`CrewRoster` — a `sealed` POCO in `IronHex.Core` — owns all crew progression state for the campaign. Crew data types live in `IronHex.Foundation` as records/enums serialized through the ADR-0004 `System.Text.Json` source-gen stack (never Godot `Resource`). Condition tracking is **batched post-battle**: a per-battle `CrewBattleStats` accumulator records observable events during the battle; `CrewRoster.ApplyBattleResults(stats, battleResult)` runs exactly once at battle end (driven by `CampaignDirector`'s inter-battle flow, ADR-0009), incrementing counters, evaluating promotions, and resolving the deterministic injury table. Crew skill flags are **baked into unit combat state at battle setup** (read by `BattleSetupFactory` from `CrewRoster`), never queried mid-battle. Tactician/Instinct are flags only — `TurnOrchestrator` owns the queue/declaration mechanics.

### 1. Type Definitions (IronHex.Foundation)

```csharp
namespace IronHex.Foundation;

public enum CrewSlot { Commander, Driver, Gunner }
public enum CrewRank { Recruit, Fighter, Veteran, Ace }
public enum WoundState { Active, LightWound, HeavyWound, Killed }
public enum BrotherhoodTier { None, Fighter, Veteran, Ace }

// Veteran skill choice per slot (the chosen branch; None until Veteran reached).
public enum VeteranSkill
{
    None,
    Coolheadedness, Tactician,        // Commander A / B
    CounterManeuver, OffRoadMaster,   // Driver   A / B
    Sniper, Destroyer                 // Gunner   A / B
}

// All non-flags crew enums serialize as STRINGS for save forward-compat:
// each is annotated [JsonConverter(typeof(JsonStringEnumConverter<TEnum>))]
// (generic form — AOT/IL2CPP-safe; the non-generic runtime form is not).

// Skill set baked into combat state at setup. Stored in the DTO as a raw int
// mask (SkillFlagsMask) — NOT as a [Flags] enum string (the generic string
// converter does not round-trip flag combinations).
[System.Flags]
public enum CrewSkillFlags
{
    None            = 0,
    Coolheadedness  = 1 << 0,
    Sniper          = 1 << 1,
    Destroyer       = 1 << 2,
    Killer          = 1 << 3,   // Gunner Ace — radius-2 detonation crit
    Intuition       = 1 << 4,   // Commander Ace
    Instinct        = 1 << 5,   // Driver Ace — reactive 1-hex shift
    Tactician       = 1 << 6,
    CounterManeuver = 1 << 7,
    OffRoadMaster   = 1 << 8
}

// Fixed per-condition counters (NOT a dictionary — avoids enum-keyed-dict
// source-gen hazard). Mix of campaign-total, single-battle, and streak counters.
public sealed record ConditionCounters(
    int BattlesSurvived,            // Commander Fighter (campaign total)
    int SuppressionSurvivals,       // Commander Veteran
    int ConsecutiveNoLossBattles,   // Commander Ace (streak — resets on any squad loss)
    int DistinctTerrainCampaign,    // Driver Fighter (campaign total, distinct)
    int ReactionFireEscapes,        // Driver Veteran
    int RicochetShotsFired,         // Gunner Fighter
    int EnemyTanksDestroyed);       // Gunner Veteran
// Per-battle-only conditions (Driver Ace 4-terrain, Gunner Ace compound) are
// evaluated from CrewBattleStats at ApplyBattleResults time, not persisted.

public sealed record CrewMember(
    string Id,
    string Name,
    CrewSlot Slot,
    CrewRank Rank,
    VeteranSkill ChosenSkill,        // immutable once set (TR-crew-008)
    WoundState Wound,
    int WoundBattlesRemaining,       // reserve battles left before return
    ConditionCounters Counters);

// One per tank — the three crew + the trio's brotherhood progress.
public sealed record TankCrew(
    string TankInstanceId,
    CrewMember Commander,
    CrewMember Driver,
    CrewMember Gunner,
    int SharedBattleCount,           // brotherhood counter (mirrors Garage timer)
    bool CompositionUnchanged);

public sealed record CrewState(TankCrew[] Crews);   // the serializable roster snapshot
```

### 2. CrewRoster Public Interface (IronHex.Core)

```csharp
namespace IronHex.Core;

public sealed class CrewRoster
{
    public CrewRoster(GameConfig config, ISimulationEventBus bus);

    // ─── Read (cross-system) ─────────────────────────────────────────────
    public CrewMember GetCrewMember(string crewId);
    public TankCrew   GetTankCrew(string tankInstanceId);
    /// <summary>Skill flags for a tank's currently-deployable crew (wounded slots excluded).
    /// Read by BattleSetupFactory at battle setup and baked into unit combat state.</summary>
    public CrewSkillFlags GetActiveSkillFlags(string tankInstanceId);
    /// <summary>Brotherhood tier for a tank (None if inactive). Read by Initiative + setup.</summary>
    public BrotherhoodTier GetBrotherhoodTier(string tankInstanceId);

    // ─── Post-battle progression (called once by CampaignDirector) ───────
    /// <summary>Increment counters from this battle's observable stats, resolve the
    /// deterministic injury table for destroyed tanks, advance brotherhood, evaluate
    /// promotions. Returns pending Veteran-skill choices for the UI. No RNG.</summary>
    public CrewProgressionResult ApplyBattleResults(
        CrewBattleStats stats, BattleResult battleResult);

    /// <summary>Commit a player's Veteran skill choice (permanent, irreversible).</summary>
    public void ChooseVeteranSkill(string crewId, VeteranSkill skill);

    // ─── Save / Load ─────────────────────────────────────────────────────
    public CrewState CaptureState();
    public void      RestoreState(CrewState snapshot);
}

// Per-battle accumulator — populated during battle by Presentation/TurnOrchestrator
// observers (NOT by CrewRoster subscribing to the bus — avoids re-entrancy).
public sealed record CrewBattleStats(
    /* per-tank: ricochets fired, suppression survivals, reaction-fire escapes,
       distinct terrain entered this battle, ammo types used, kills, squad-loss flag */);

public sealed record CrewProgressionResult(
    PendingVeteranChoice[] PendingChoices,   // surfaced in inter-battle flow UI
    CrewPromotion[]        AutoPromotions,    // Fighter/Ace (automatic)
    CrewInjuryOutcome[]    Injuries);         // per destroyed tank
```

### 3. Deterministic Injury Resolution (no RNG — TR-crew-004)

`ApplyBattleResults` resolves each destroyed tank's three crew identically by the GDD's 7-priority table (Formulas §Crew Injury Resolution). Inputs come from `BattleResult` + per-unit death cause: `ammoDetonation`, `holdsField`, `isRetreat`, `destroyedByFire`, `catastrophicTerrainDeath`, `wreckInOwnZone` (consulted only on retreat). First matching priority wins:

```
1. ammoDetonation                                              → Killed (S-1, instant)
2. holdsField && !fire && !catastrophic                        → LightWound (miss 1)
3. holdsField && (fire || catastrophic)                        → HeavyWound (miss 2)
4. isRetreat && wreckInOwnZone && !fire && !catastrophic       → LightWound
5. isRetreat && wreckInOwnZone && (fire || catastrophic)       → HeavyWound
6. isRetreat && !wreckInOwnZone                                → Killed (abandoned)
7. !holdsField && !isRetreat (conventional defeat)             → Killed
```

`destroyedByFire` and `catastrophicTerrainDeath` are surfaced per-unit by Combat at destruction time and carried in the `BattleResult` disabled/destroyed records (**ADR-0006 BattleResult extension — see Ordering Note follow-up**). `wreckInOwnZone` is derived from the unit's final `HexCoord` (already in `DisabledUnitRecord`) against the player's deployment zone. Killed crew append a `LossLogEntry` to the persistent profile.json LossLog (ADR-0009).

### 4. Skill-Flag Delivery to Combat (setup-time bake)

At battle setup, `BattleSetupFactory` calls `CrewRoster.GetActiveSkillFlags(tankId)` and bakes the result into the unit's **init-only** combat state — a dedicated `int CrewSkillFlags` field on `UnitStateSaveData` (separate from the existing `StatusFlags` bitmask; bit layout documented in ADR-0004). CombatResolver reads these flags to apply rule overrides (Sniper → side-shot crit, Destroyer → guaranteed wall destruction, Coolheadedness → suppression-no-AP-loss, Killer → radius-2 detonation crit). This matches ADR-0007's "effective stats init-only, never mutated during battle" — no live `CrewRoster` dependency inside the battle tick, so a mid-battle save/resume needs no crew state.

### 5. Cross-System Modifier Delivery

| Modifier | Consumer | Mechanism |
|---|---|---|
| Sniper / Destroyer / Coolheadedness / Killer | CombatResolver (ADR-0007) | `CrewSkillFlags` baked at setup |
| Tactician (early ally activation) | TurnOrchestrator (ADR-0006 `TryUseTactician`) | flag baked; Turn owns queue mutation |
| Instinct (1-hex reactive shift) | TurnOrchestrator (declaration/execution split) | flag baked; Turn owns the split |
| Off-road Master (no forest/swamp init penalty) | Initiative (ADR-0006 Phase 1) + TerrainBoard `InitiativeModifier` | flag baked; Initiative waives the terrain penalty |
| Fighter Brotherhood (+1 initiative) | Initiative | `GetBrotherhoodTier` read at Phase 1 |
| Veteran Brotherhood (Reaction Fire −1 AP) | TurnOrchestrator | tier baked at setup |
| Ace Brotherhood (1/campaign crit reroll) | Combat (consumable) | per-campaign flag in CrewState; one-shot |

### 6. Audit Log (TR-crew-013)
Every rank-up, wound, death, and brotherhood change raises `CrewStateChangedEvent` via `ISimulationEventBus` (ADR-0003) — a pure C# event bus, **not** a Godot `[Signal]`. Presentation/audit subscribers log it. `CrewRoster` raises outward only; it never subscribes-and-mutates (honours `terrain_event_subscription_mutation`'s sibling rule for re-entrancy safety).

### Architecture Diagram

```
IronHex.Foundation
  ├─ CrewSlot / CrewRank / WoundState / BrotherhoodTier / VeteranSkill (enums, string-serialized)
  ├─ CrewSkillFlags ([Flags] — stored as int mask in DTO)
  ├─ ConditionCounters / CrewMember / TankCrew / CrewState (records)
  └─ CrewBattleStats / CrewProgressionResult / CrewInjuryOutcome

IronHex.Core
  └─ CrewRoster (sealed POCO)
       ├─ ApplyBattleResults(stats, battleResult)  ← called once by CampaignDirector
       ├─ deterministic 7-priority injury table (no RNG)
       ├─ promotion threshold checks (GameConfig.CrewConfig)
       └─ brotherhood tier computation (reads Garage shared-battle count)

CampaignDirector (ADR-0009) — inter-battle flow → CrewRoster.ApplyBattleResults
GarageManager   (ADR-0009) — owns roster assignment + reserve/brotherhood battle timers
BattleSetupFactory         — reads GetActiveSkillFlags → bakes into unit combat state
TurnOrchestrator (0006)    — Tactician/Instinct/Off-road/Veteran-Brotherhood consumers
CombatResolver   (0007)    — reads baked CrewSkillFlags (Sniper/Destroyer/Coolheaded/Killer)
SaveSerializer   (0004)    — CrewState → campaign.json; LossLog → profile.json
```

## Alternatives Considered

### Alternative 1: Godot `Resource` for `CrewRecord` (architecture.md:316)
- **Description**: Crew state as `Resource`-derived classes, editor-assignable, `ResourceSaver`-serialized.
- **Pros**: Editor-visible; drag-drop assignment.
- **Cons**: Requires `GodotObject` base → `using Godot;` in Core → violates the POCO determinism boundary and `godot_resource_serialization`; not headlessly testable; ties save format to engine version.
- **Rejection Reason**: Hard architectural violation. **Explicitly rejected** — corrects architecture.md:316. Crew state is a Foundation POCO serialized via `System.Text.Json`.

### Alternative 2: Live event-driven counter increments
- **Description**: `CrewRoster` subscribes to combat/turn events and increments condition counters during battle.
- **Pros**: Counters always current mid-battle.
- **Cons**: Risks `reentrant_event_dispatch` (ADR-0003) when a counter update would raise its own event during a combat dispatch; couples meta-progression to the battle event loop; harder to snapshot.
- **Rejection Reason**: Re-entrancy risk and boundary muddling. Batched post-battle application is deterministic, re-entrancy-free, and testable.

### Alternative 3: CrewRoster owns the brotherhood/wound battle-count timers
- **Description**: Crew tracks reserve-recovery and shared-battle counts itself.
- **Pros**: All crew logic in one class.
- **Cons**: Duplicates `GarageManager`'s `garage_supply_and_roster` ownership — the GDD explicitly puts battle-count timers in the Garage.
- **Rejection Reason**: Violates ADR-0009 ownership. Garage owns the timers; Crew reads them and computes tiers/promotions.

## Consequences

### Positive
- Closes 5 unarchitectured crew gaps (TR-crew-001/002/003/006/009); the game's primary progression loop is now specified.
- Pure POCO + batched post-battle application → fully headless-testable, deterministic, snapshot-clean.
- Setup-time skill-flag baking keeps the battle tick free of cross-system crew queries and mid-battle save crew-independent.
- Corrects the architecture.md `Resource` error before it reaches implementers.

### Negative
- `CampaignDirector` gains a new inter-battle call site (`ApplyBattleResults`) and the pending-Veteran-choice UI step.
- Condition observation requires per-battle stat collection plumbing (`CrewBattleStats`) wired from TurnOrchestrator/Presentation observers.
- `CrewConfig` four-point sync burden (GDD ↔ record ↔ json ↔ Validate) for 9 thresholds + radii + wound durations.

### Risks
- **BattleResult death-cause extension**: priorities 2–5 need per-unit `destroyedByFire`/`catastrophicTerrainDeath`. *Mitigation*: extend `BattleResult` disabled/destroyed records (ADR-0006 follow-up) or have Combat stamp the cause; tracked as an Ordering-Note follow-up.
- **Enum save forward-compat**: integer enum serialization would corrupt saves on reorder. *Mitigation*: generic `JsonStringEnumConverter<T>` on all non-flags enums (Verification item 2).
- **`CrewSkillFlags` round-trip**: `[Flags]` string serialization does not round-trip combinations. *Mitigation*: store the raw `int` mask in the DTO.
- **GDD terrain naming** (RESOLVED 2026-05-31): Off-road Master formerly cited "forest **or swamp**" but terrain.md's `FoundationType` enum has no Swamp (only DenseForest/SparseForest cover). Reconciled — crew-system.md reworded to "forest" (matching terrain.md, the terrain authority, which already scoped this skill to forest). No Swamp Foundation added.
- **net9 TFM** (RESOLVED 2026-05-31): single `net9.0` project-wide (ADR-0004); crew DTOs serialize on `net9.0` on all platforms (`net9.0-android` for the Android export). No longer a blocker.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| crew-system.md | 3 independent crew slots, each own ladder + counters (TR-crew-001) | `TankCrew` with 3 `CrewMember`s; per-member `ConditionCounters` |
| crew-system.md | Rank-up event counters vs thresholds; sequential (TR-crew-002) | `ApplyBattleResults` threshold checks against `GameConfig.CrewConfig`; sequential rank advance |
| crew-system.md | Compound/streak conditions, per-battle + campaign (TR-crew-003) | persistent counters in `ConditionCounters`; per-battle-only (Driver/Gunner Ace) evaluated from `CrewBattleStats` |
| crew-system.md | Deterministic 7-priority injury, all 3 identical, S-1 instant (TR-crew-004) | §3 priority table, no RNG; ammo-detonation priority 1 |
| crew-system.md | Skill flags to Combat; Combat owns impl (TR-crew-005) | `CrewSkillFlags` baked at setup; CombatResolver reads, applies overrides |
| crew-system.md | Additive deltas on base stats (TR-crew-006) | skills are flags/deltas; never rewrite class base stats |
| crew-system.md | Crew state persists + save/load (TR-crew-007); Veteran immutable (TR-crew-008) | `CrewState` via SaveSerializer; `ChosenSkill` set once, never rewritten |
| crew-system.md | Brotherhood per-trio, resets on death/reassign; Init+Combat consume (TR-crew-009) | `TankCrew.SharedBattleCount` + `GetBrotherhoodTier`; consumers in §5 |
| crew-system.md | Cross-system modifier delivery (TR-crew-010/011) | §5 table; Tactician/Instinct via TurnOrchestrator |
| crew-system.md | Thresholds external (TR-crew-012) | `GameConfig.CrewConfig` (expansion per Ordering Note) |
| crew-system.md | All crew changes to audit log (TR-crew-013) | `CrewStateChangedEvent` via `ISimulationEventBus` |

## Performance Implications
- **CPU**: `ApplyBattleResults` runs once per battle end over ≤5 tanks × 3 crew — trivial. No per-frame or per-action crew computation (skill flags baked at setup).
- **Memory**: `CrewState` for a full roster ≈ a few KB of records. Negligible.
- **Load Time**: `CrewState` deserialize is part of the campaign.json load (ADR-0004) — milliseconds.
- **Network**: N/A (single-player).

## Migration Plan
No existing code. New class. Implementation order:
1. ADR-0005 `CrewConfig` expansion (9 thresholds, brotherhood, radii, wound durations) — prerequisite.
2. ADR-0004 follow-up: register `CrewState` + collection types in `SaveDataJsonContext`; add `int CrewSkillFlags` field to `UnitStateSaveData` with documented bit layout.
3. Create `src/Foundation/Crew/` types (enums with `JsonStringEnumConverter<T>`, records).
4. Create `src/Core/Crew/CrewRoster.cs` — progression, injury table, brotherhood.
5. Wire `CampaignDirector.InterBattleFlow` → `ApplyBattleResults`; add Veteran-choice UI step.
6. Wire `CrewBattleStats` observers into TurnOrchestrator/Presentation.
7. `BattleSetupFactory`: bake `GetActiveSkillFlags` into unit combat state.
8. Foundation unit tests: all 9 promotion thresholds, 7 injury priorities, brotherhood activation/reset (hand-constructed `CrewState`, no Godot).

## Validation Criteria

| Test | Expected Result |
|---|---|
| Promotion: counter ≥ threshold for each of 9 conditions | Correct rank advance, sequential only |
| Injury table: each of 7 priorities (incl. S-1 ammo detonation) | Correct deterministic outcome, all 3 crew identical, no RNG |
| Injury: retreat with wreck in/out of own zone | Priorities 4–6 select correctly; `wreckInOwnZone` ignored on victory/defeat |
| Veteran choice committed twice | Second attempt rejected — immutable |
| Brotherhood: 5 shared battles, composition unchanged | Tier active; bonus by ranks |
| Brotherhood: crew death/reassign | `SharedBattleCount` → 0, tier → None immediately |
| `GetActiveSkillFlags` with a wounded slot | wounded slot's flags excluded |
| `CaptureState`/`RestoreState` round-trip | byte-identical `CrewState` |
| Save round-trip after enum reorder | string serialization preserves values |
| CI grep `using Godot` over `src/Core/Crew/` | empty |
| Headless: construct `CrewState`, run `ApplyBattleResults` | compiles and runs without Godot |

## Related Decisions
- [ADR-0002](adr-0002-deterministic-simulation-core-boundary.md) — POCO boundary; deterministic (crew injury no-RNG)
- [ADR-0004](adr-0004-save-load-serialization.md) — `CrewState`/LossLog serialization; `SaveDataJsonContext` follow-up
- [ADR-0005](adr-0005-data-config-pipeline.md) — `CrewConfig` expansion (Ordering Note)
- [ADR-0006](adr-0006-turn-structure-phase-pipeline.md) — Tactician (`TryUseTactician`)/Instinct mechanics; `BattleResult` death-cause extension
- [ADR-0007](adr-0007-combat-resolution-pipeline.md) — consumes baked `CrewSkillFlags`; `unit_combat_state` write-ownership
- [ADR-0009](adr-0009-campaign-garage-persistence.md) — `GarageManager` roster/timer ownership; `CampaignDirector` inter-battle invocation; LossLog
- [ADR-0014](adr-0014-upgrade-slot-state-machine.md) — Upgrades pair with crew skills (synergy matrix) — *enabled by this ADR*
- crew-system.md — source GDD; corrects architecture.md:316 (`Resource` → POCO)
