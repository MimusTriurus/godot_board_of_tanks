# ADR-0014: Upgrade Slot State Machine and Synergy Graph

## Status
Accepted

## Date
2026-05-31

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core (progression / persistence) |
| **Knowledge Risk** | LOW — `UpgradeSlots` is a sealed POCO in `IronHex.Core` with zero `using Godot;`. Slot state machine, unlock gating, effect baking, and aura computation are pure C#. Identical risk profile to `CrewRoster` (ADR-0013), `GarageManager` (ADR-0009), `TerrainBoard` (ADR-0010). |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `breaking-changes.md`, `deprecated-apis.md`; ADR-0007 (combat hooks, `IReadOnlyBoardQuery`, init-only state), ADR-0009 (supply/`TrySpend`, burn-loss), ADR-0013 (crew skill-flag bake pattern) |
| **Post-Cutoff APIs Used** | None. Upgrade state serializes via `System.Text.Json` source generation (ADR-0004 stack). |
| **Verification Required** | (1) CI grep `using Godot` over `src/Core/Upgrades/` returns empty. (2) `UpgradeLoadout`, `UpgradeEntry[]`, and the enums `UpgradeSlotState` / `UpgradeFlags` registered with explicit `[JsonSerializable]` in `SaveDataJsonContext` — array-element + nested enum types are NOT discovered transitively under IL2CPP trimming (ADR-0009 verification-item-5 precedent). (3) `GetActiveAuras` and all aura callers are **main-thread-only**; the `IReadOnlyBoardQuery` implementation must not read Godot `Node` properties off-thread (same constraint as ADR-0007); AI evaluating auras off-thread must use a board snapshot, never a live query. (4) Android export requires the project-wide `net9.0`(-android) TFM (inherited from ADR-0004). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0005 (all upgrade definitions from `GameConfig.UpgradesConfig` — **requires expansion, see Ordering Note**), ADR-0007 (effect deltas/flags baked into init-only `UnitCombatState`; combat hooks APDS/Hunter/Ghost; `IReadOnlyBoardQuery` for aura radius), ADR-0009 (supply spend via `GarageManager.TrySpend`; burn-loss rule owner; per-tank survival count + operation milestones from Campaign) — plus ADR-0006 (AP-grant upgrades flow through Turn AP + hard cap), ADR-0013 (crew skill-flag bake pattern reused; synergies emerge from crew+upgrade composition) |
| **Enables** | Vertical-slice progression depth; the synergy archetypes (Ghost / Fortress / Hunter) become buildable |
| **Blocks** | All upgrade implementation stories (slot state machine, unlock gating, purchase flow, effect application, auras, per-battle use counters) cannot begin until this ADR is Accepted |
| **Ordering Note** | Requires an **`UpgradesConfig` expansion in ADR-0005**: the current `UpgradeEntry(Id, DisplayName, AllowedClasses, SupplyCost, StatModifiers)` lacks `SlotNumber` (1/2/3), `Option` (A/B), `UnlockCondition` (Op1 / Op3 / Survived5), `PerBattleUses`, `HookType` (None/Apds/Hunter/Ghost/…), and `AuraRadius`. Add these per upgrades-synergies.md. Parallels the Turn/Combat/Ai/Terrain/Crew config amendments. Also an ADR-0004 follow-up: register `UpgradeLoadout` + the config types in `SaveDataJsonContext`; add an `int UpgradeFlags` field to `UnitStateSaveData`. ADR-0005 must reach Accepted before ADR-0014. |

## Context

### Problem Statement
upgrades-synergies.md gives each tank three irreversible binary (A/B) upgrade slots, unlocked by operation milestones + per-tank battle-survival count + sequential prerequisite, purchased with supply, with effects ranging from stat deltas to combat-rule hooks (APDS, Hunter, Ghost) to radius auras (Commander Tank, Fortress, Dreadnought). No ADR defines the per-tank slot state machine, the boolean unlock gating, where per-battle limited-use counters live, how effects/hooks/auras reach Combat without violating `unit_combat_state` write-ownership, or how burn-loss interacts with the slot states. architecture.md:321 erroneously proposes Godot `Resource` `UpgradeDefinition`s and an owned runtime "synergy graph."

Without this ADR: four upgrade requirements (TR-upgrades-002/005/007/011) are unarchitectured, the slot/flow side of 001/003/010/013 is undefined, and the architecture.md `Resource`/synergy-graph errors would mislead implementers.

### Constraints
- **POCO boundary** (ADR-0002): `UpgradeSlots` in `IronHex.Core`; loadout/enum types in `IronHex.Foundation`; no `using Godot;`. Upgrade definitions are `GameConfig.UpgradesConfig` data — **never** Godot `Resource`/`.tres`.
- **Data-driven** (ADR-0005 `hardcoded_gameplay_values`): all costs, deltas, unlock conditions, use counts, aura radii from config.
- **Supply single-writer** (ADR-0009 `direct_supply_write`): purchases call `GarageManager.TrySpend`; Upgrades never writes supply.
- **Combat-state single-writer** (ADR-0007 `direct_unit_hp_write`): effect deltas/flags baked into **init-only** combat state at setup; Combat reads, never written live by Upgrades.
- **AP cap** (ADR-0006): Blitz/Rapid Fire AP grants flow through the Turn AP mechanism + hard cap.
- **No runtime synergy multiplier** (TR-011): synergies are emergent from composed deltas + crew flags, validated at design time only — there is **no** runtime synergy graph/engine.
- **Main-thread board query** (ADR-0007): aura radius lookups via `IReadOnlyBoardQuery` are main-thread-only.

### Requirements
- 3 sequential binary slots; choice irreversible; unchosen option permanently removed (TR-001)
- Boolean unlock gating: milestone + per-tank survival count + sequential prerequisite (TR-002)
- Purchase as a supply transaction (3/4/6) via Garage; availability vs purchasability distinct (TR-003)
- Effects = additive deltas on base stats, data-driven, no hardcoded values (TR-004)
- Per-tank slot state machine incl. burn-degradation (TR-005)
- Combat-resolution hooks: APDS ignore-angle, Hunter crit-override, Ghost reaction-fire-suppress (TR-006)
- Per-battle limited-use counters, reset each battle, displayed in-battle (TR-007)
- AP-modifying upgrades stack additively, respect a hard AP cap (TR-008)
- Aura/radius upgrades query allies/enemies in a hex radius, conditional on stationary state (TR-009)
- Cross-system milestone/survival gating from Campaign (TR-010)
- Emergent synergies, no runtime multiplier (TR-011)
- Burn-loss economy ownership split: Upgrades defines costs/effects; Garage owns repair-after-fire surcharge (TR-013)

## Decision

`UpgradeSlots` — a `sealed` POCO in `IronHex.Core` — owns the per-tank upgrade slot state machine, committed A/B choices, and the aura registry. Upgrade definitions live in `GameConfig.UpgradesConfig` (ADR-0005), loaded via `System.Text.Json` source gen — never a Godot `Resource`. Unlock gating is pure boolean logic reading operation milestones + per-tank survival count from Campaign/Garage (ADR-0009) and the slot's own prerequisite. Purchases delegate the supply transaction to `GarageManager.TrySpend`. At battle setup, `BattleSetupFactory` bakes each chosen upgrade's stat deltas and an `int UpgradeFlags` mask into the unit's **init-only** combat state (the exact mechanism ADR-0013 uses for crew flags); `CombatResolver` reads the flags to apply hooks. Per-battle limited-use counters live in **battle state** (reset at battle start, like ammo counts) — not in `UpgradeSlots`. There is **no runtime synergy graph**: synergies emerge from the composition of baked deltas + crew flags.

### 1. Type Definitions (IronHex.Foundation)

```csharp
namespace IronHex.Foundation;

public enum UpgradeSlotState { Locked, UnlockedPending, Chosen, Burned, Destroyed }
public enum UpgradeOption { None, A, B }
public enum UpgradeUnlock { OperationCompleted, TankBattlesSurvived }  // gating kind
public enum UpgradeHook { None, ApdsIgnoreAngle, HunterCritOverride, GhostReactionSuppress }

// Effect flags baked into combat state at setup. Stored as a raw int mask
// (UpgradeFlags field on the unit DTO) — NOT serialized as a [Flags] string.
[System.Flags]
public enum UpgradeFlags
{
    None             = 0,
    Apds             = 1 << 0,
    Hunter           = 1 << 1,   // → ADR-0007 HasHunterUpgrade (rows 1–5 only, enforced in CombatResolver)
    Ghost            = 1 << 2,
    Blitz            = 1 << 3,
    RapidFire        = 1 << 4,
    FieldRepair      = 1 << 5,
    SmokeLauncher    = 1 << 6,
    Ram              = 1 << 7,
    // … remaining per-class upgrade flags
}

// One slot's committed state on a tank.
public sealed record UpgradeSlot(
    int SlotNumber,             // 1, 2, 3 (Signature)
    UpgradeSlotState State,
    UpgradeOption Chosen,       // None until Chosen
    string ChosenUpgradeId);    // "" until Chosen

// Per-tank loadout — the serializable persistent state (campaign.json roster).
public sealed record UpgradeLoadout(
    string TankInstanceId,
    UpgradeSlot Slot1,
    UpgradeSlot Slot2,
    UpgradeSlot Slot3);
// All non-flags enums annotated [JsonConverter(typeof(JsonStringEnumConverter<TEnum>))]
// (generic, AOT-safe — string serialization for save forward-compat).
```

### 2. UpgradeSlots Public Interface (IronHex.Core)

```csharp
namespace IronHex.Core;

public sealed class UpgradeSlots
{
    public UpgradeSlots(GameConfig config, ISimulationEventBus bus);

    // ─── Unlock gating (pure boolean; reads Campaign/Garage inputs) ───────
    /// <summary>True if the slot can be SHOWN as choosable (milestone + survival + prerequisite).</summary>
    public bool IsSlotAvailable(string tankId, int slotNumber,
        int operationsCompleted, int tankBattlesSurvived);
    /// <summary>True if Available AND the player can afford the supply cost (queries GarageManager.Supply).</summary>
    public bool IsSlotPurchasable(string tankId, int slotNumber, int currentSupply);

    // ─── Purchase (delegates supply to GarageManager) ────────────────────
    /// <summary>Commit an A/B choice: validate gating, call GarageManager.TrySpend(cost),
    /// transition slot → Chosen, remove the unchosen option permanently. Irreversible.</summary>
    public bool TryChooseUpgrade(string tankId, int slotNumber, UpgradeOption option);

    // ─── Read (battle setup + UI) ────────────────────────────────────────
    public UpgradeLoadout GetLoadout(string tankId);
    /// <summary>Combined effect flags for a tank's chosen upgrades — baked into combat state at setup.</summary>
    public UpgradeFlags GetActiveFlags(string tankId);
    /// <summary>Stat deltas (Pen/armor/move/range/AP, and the Autoloader shot-cap +1) from chosen upgrades —
    /// applied to init-only stats at setup. The Autoloader upgrade contributes autoloader_bonus = +1, which
    /// raises the unit's per-turn shot cap from 1 to 2 (ADR-0006 shot-cap invariant); it is a plain baked
    /// constant, NOT a runtime synergy — consistent with the no-runtime-graph rule below.</summary>
    public StatDeltaSet GetActiveDeltas(string tankId);
    /// <summary>Active auras emanating from this tank's chosen upgrades (radius + effect). Read by Combat/Turn/AI.
    /// MAIN-THREAD-ONLY — resolves targets via IReadOnlyBoardQuery.</summary>
    public IReadOnlyList<UpgradeAura> GetActiveAuras(string tankId);

    // ─── Burn-loss (rule owned by GarageManager; state owned here) ───────
    /// <summary>Transition Slot 2 and Slot 3 → Burned (2+-turn fire survivor). Slot 1 retained.
    /// Called BY GarageManager per the repair-after-fire rule (ADR-0009). Supply not refunded.</summary>
    public void ApplyBurnLoss(string tankId);
    /// <summary>Transition all slots → Destroyed (tank lost). Called by GarageManager.RecordLoss.</summary>
    public void ApplyTankDestroyed(string tankId);

    // ─── Save / Load ─────────────────────────────────────────────────────
    public UpgradeLoadout[] CaptureState();
    public void            RestoreState(UpgradeLoadout[] snapshot);
}
```

### 3. Unlock Gating (TR-002)

Pure boolean, evaluated from inputs supplied by Campaign/Garage (Upgrades owns none of these counters):

```
slot1_available = operationsCompleted >= Op1Milestone  && !slot1.Chosen
slot2_available = operationsCompleted >= Op3Milestone  && slot1.Chosen && !slot2.Chosen
slot3_available = tankBattlesSurvived >= Slot3SurvivalGate && slot2.Chosen && !slot3.Chosen
slotN_purchasable = slotN_available && currentSupply >= config.UpgradesConfig.SlotCost[N]
```

Milestones (`Op1Milestone`, `Op3Milestone`, `Slot3SurvivalGate`) and costs (3/4/6) are `UpgradesConfig` values. `operationsCompleted` and `tankBattlesSurvived` are read from Campaign/Garage (`garage_supply_and_roster` / Campaign) — **not** owned here, avoiding duplication.

### 4. Effect Delivery (setup-time bake — TR-004/006/008)

At battle setup, `BattleSetupFactory` reads `GetActiveFlags(tankId)` + `GetActiveDeltas(tankId)` and bakes them into the unit's **init-only** combat state: stat deltas adjust the effective Pen/armor/move/range/AP; the `int UpgradeFlags` mask is stored on `UnitStateSaveData` (distinct from `StatusFlags`/`CrewSkillFlags`). `CombatResolver` reads the flags to apply hooks:

| Hook | Flag | CombatResolver behaviour (ADR-0007) |
|---|---|---|
| APDS | `Apds` | penetration ignores angle-armor bonus (TR-006) |
| Hunter | `Hunter` → `HasHunterUpgrade` | crit-override branch (rows 1–5 only; 6+ unchoosable — already enforced in ADR-0007 §4 Step 4) |
| Ghost | `Ghost` | suppress reaction-fire trigger on first forest entry per battle |
| Blitz / Rapid Fire | `Blitz`/`RapidFire` | AP grant via Turn AP mechanism (ADR-0006), additive, hard-capped |

No live `UpgradeSlots` dependency inside the battle tick — mid-battle save/resume needs no upgrade state.

### 5. Per-Battle Use Counters (battle state — TR-007)
Limited-use ability counters (Smoke 1/battle, Blitz, Rapid Fire, Field Repair, Ram) live in **battle state**, reset at battle start, owned by the combat/turn layer — exactly like ammo counts (`AmmoAp/He/Heat` in ADR-0007 `UnitCombatState`). They are covered automatically by `CombatSnapshot` (`CaptureState`/`RestoreState`), so a mid-battle save preserves remaining uses. They are **not** in `UpgradeSlots` (campaign-scoped) — that would force serializing battle state into the campaign save.

### 6. Auras (TR-009)
`GetActiveAuras(tankId)` returns the radius effects of a tank's chosen upgrades (Commander Tank +1 AP alt turns; Fortress free reaction AP; Improved Bastion ally +1 armor; Dreadnought −1 AP on kill within radius). Target resolution uses `IReadOnlyBoardQuery` radius lookups — **main-thread-only** (ADR-0007 constraint). Consumed by `CombatResolver`/`TurnOrchestrator` (effect application) and `AiPlanner` (scoring — via a board snapshot if evaluated off-thread, never a live query). Most auras are conditional on the source tank being stationary.

### 7. No Runtime Synergy Graph (TR-011)
There is **no** synergy-multiplier system, synergy graph, or runtime combo-detector. Synergies (Ghost Ambush, Hunter chain, Strike Fist, etc.) emerge from the composition of baked upgrade deltas/flags + crew skill flags (ADR-0013) acting through the normal combat/turn rules. The synergy matrix in the GDD is design-time validation, not runtime data. This corrects architecture.md:321's "synergy graph" ownership claim.

### Architecture Diagram

```
IronHex.Foundation
  ├─ UpgradeSlotState / UpgradeOption / UpgradeUnlock / UpgradeHook (enums, string-serialized)
  ├─ UpgradeFlags ([Flags] — stored as int mask in unit DTO)
  ├─ UpgradeSlot / UpgradeLoadout / UpgradeAura / StatDeltaSet (records)

IronHex.Core
  └─ UpgradeSlots (sealed POCO)
       ├─ slot state machine (Locked/UnlockedPending/Chosen/Burned/Destroyed)
       ├─ TryChooseUpgrade → GarageManager.TrySpend (supply)
       ├─ GetActiveFlags / GetActiveDeltas → baked at setup
       ├─ GetActiveAuras → IReadOnlyBoardQuery (main-thread)
       └─ ApplyBurnLoss / ApplyTankDestroyed (called BY GarageManager)

CampaignDirector/GarageManager (ADR-0009) — supply, milestones, survival count, burn rule
BattleSetupFactory                         — bakes flags/deltas into init-only UnitCombatState
CombatResolver (ADR-0007)                  — reads UpgradeFlags (APDS/Hunter/Ghost), auras
TurnOrchestrator (ADR-0006)                — AP grants (Blitz/Rapid Fire), aura effects
SaveSerializer (ADR-0004)                  — UpgradeLoadout[] → campaign.json roster
  (NO runtime synergy graph — synergies emerge from composed deltas + crew flags)
```

## Alternatives Considered

### Alternative 1: Godot `Resource` `UpgradeDefinition`s + runtime synergy graph (architecture.md:321)
- **Description**: Upgrade defs as `.tres` Resources; a runtime synergy-graph object detects/multiplies combos.
- **Pros**: Editor-authorable defs; explicit synergy modeling.
- **Cons**: `Resource` requires `GodotObject` → `using Godot;` in Core → violates POCO boundary + `godot_resource_serialization`; a runtime synergy multiplier contradicts the GDD's explicit "+20% role shift, not ×2; no synergy multiplier" rule (TR-011).
- **Rejection Reason**: Double architectural violation. **Explicitly rejected** — corrects architecture.md:321. Defs are `UpgradesConfig` data; synergies are emergent, no runtime graph.

### Alternative 2: Per-battle use counters owned by UpgradeSlots
- **Description**: `UpgradeSlots` tracks remaining uses per ability.
- **Pros**: All upgrade logic in one class.
- **Cons**: Use counters are battle-scoped + reset each battle; storing them in the campaign-scoped `UpgradeSlots` forces battle state into the campaign save and breaks the mid-battle snapshot boundary.
- **Rejection Reason**: Counters belong in battle state (like ammo), covered by `CombatSnapshot`.

### Alternative 3: Upgrades writes supply / unit stats directly
- **Description**: `UpgradeSlots` deducts supply and writes effect deltas to live unit state.
- **Pros**: Fewer hops.
- **Cons**: Violates `direct_supply_write` (ADR-0009) and `direct_unit_hp_write` (ADR-0007).
- **Rejection Reason**: Breaks single-writer ownership. Supply → `GarageManager.TrySpend`; effects → baked at setup, read by Combat.

## Consequences

### Positive
- Closes 4 upgrade gaps (TR-002/005/007/011) + the slot/flow side of 001/003/010/013; the vertical-slice progression depth is specified.
- Pure POCO + config-driven + setup-bake → headless-testable, deterministic, snapshot-clean; reuses the ADR-0013 crew pattern exactly.
- Corrects two architecture.md errors (`Resource` defs + runtime synergy graph) before implementers hit them.
- Per-battle counters in battle state keep campaign save and battle snapshot cleanly separated.

### Negative
- `BattleSetupFactory` gains upgrade-flag/delta baking alongside crew baking (two sources composed into init-only state).
- `UpgradesConfig` four-point sync burden for the expanded fields.
- Burn-loss is a cross-class call (`GarageManager` → `UpgradeSlots.ApplyBurnLoss`) — an explicit ownership seam to keep documented.

### Risks
- **Source-gen registration**: `UpgradeEntry[]` + nested enums not discovered transitively under IL2CPP. *Mitigation*: explicit `[JsonSerializable]` entries (Verification item 2).
- **Aura off-thread access**: AI scoring auras off-thread via a live `IReadOnlyBoardQuery` would crash. *Mitigation*: main-thread-only; AI uses a board snapshot (Verification item 3).
- **Flag-bit exhaustion / layout drift**: `UpgradeFlags`, `CrewSkillFlags`, and `StatusFlags` are separate int masks on the unit DTO — keep bit layouts documented in ADR-0004 to avoid collision.
- **net9 TFM** (RESOLVED 2026-05-31): single `net9.0` project-wide (ADR-0004); upgrade DTOs serialize on `net9.0` on all platforms (`net9.0-android` for the Android export). No longer a blocker.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| upgrades-synergies.md | 3 sequential binary slots, irreversible, unchosen removed (TR-001) | `UpgradeSlot` ×3; `TryChooseUpgrade` commits + removes the unchosen option permanently |
| upgrades-synergies.md | Boolean unlock gating + prerequisite (TR-002) | §3 pure boolean over milestone + survival + prerequisite |
| upgrades-synergies.md | Supply transaction via Garage (TR-003) | `TryChooseUpgrade` → `GarageManager.TrySpend`; Available vs Purchasable distinct |
| upgrades-synergies.md | Additive deltas, data-driven (TR-004) | `GetActiveDeltas` from `UpgradesConfig`; baked at setup |
| upgrades-synergies.md | Slot state machine incl. burn-degrade (TR-005) | `UpgradeSlotState{Locked,UnlockedPending,Chosen,Burned,Destroyed}`; `ApplyBurnLoss` |
| upgrades-synergies.md | Combat hooks APDS/Hunter/Ghost (TR-006) | `UpgradeFlags` baked at setup; CombatResolver applies (§4) |
| upgrades-synergies.md | Per-battle limited-use counters (TR-007) | battle-state counters, reset at battle start (§5) |
| upgrades-synergies.md | AP stacking + hard cap (TR-008) | Blitz/Rapid Fire via Turn AP mechanism + cap (ADR-0006) |
| upgrades-synergies.md | Aura/radius queries (TR-009) | `GetActiveAuras` via `IReadOnlyBoardQuery` (§6) |
| upgrades-synergies.md | Cross-system milestone/survival gating (TR-010) | inputs read from Campaign/Garage; Upgrades gates |
| upgrades-synergies.md | Emergent synergies, no runtime multiplier (TR-011) | §7 — no synergy graph; emergent from composed deltas + crew flags |
| upgrades-synergies.md | Burn-loss ownership split (TR-013) | rule owned by Garage; `ApplyBurnLoss` mutates slot state here |

## Performance Implications
- **CPU**: gating + choice are O(1) garage-screen operations. Aura resolution is a bounded radius query (≤ map size), main-thread, per relevant turn — negligible at 3-tank scale. No per-frame upgrade computation (effects baked at setup).
- **Memory**: `UpgradeLoadout[]` for a roster ≈ a few hundred bytes. Negligible.
- **Load Time**: part of campaign.json load (ADR-0004).
- **Network**: N/A (single-player).

## Migration Plan
No existing code. New class. Order:
1. ADR-0005 `UpgradesConfig` expansion (SlotNumber, Option, UnlockCondition, PerBattleUses, HookType, AuraRadius) — prerequisite.
2. ADR-0004 follow-up: register `UpgradeLoadout` + `UpgradeEntry[]` + enums in `SaveDataJsonContext`; add `int UpgradeFlags` field to `UnitStateSaveData` (documented bit layout, distinct from StatusFlags/CrewSkillFlags).
3. Create `src/Foundation/Upgrades/` types (enums with `JsonStringEnumConverter<T>`, records).
4. Create `src/Core/Upgrades/UpgradeSlots.cs` — state machine, gating, purchase, flags/deltas/auras, burn-loss.
5. Wire `BattleSetupFactory` to bake `GetActiveFlags`/`GetActiveDeltas` into unit combat state.
6. Wire `GarageManager` burn-loss → `UpgradeSlots.ApplyBurnLoss`; purchase → `TrySpend`.
7. Wire per-battle use counters into battle state (reset at battle start).
8. Foundation unit tests: gating truth table, sequential-prerequisite enforcement, irreversibility, burn-loss (Slot 2/3 → Burned, Slot 1 retained), flag composition.

## Validation Criteria

| Test | Expected Result |
|---|---|
| Gating: slot available only when milestone + survival + prerequisite all true | matches §3 truth table |
| Purchasable but unaffordable (supply < cost) | Available=true, Purchasable=false; no spend |
| `TryChooseUpgrade` twice on same slot | second rejected — irreversible; unchosen option gone |
| Slot 3 available with Slot 2 unchosen | false — sequential gate holds even at 5/5 survival |
| `ApplyBurnLoss` | Slot 2/3 → Burned, Slot 1 retained, no supply refund |
| `ApplyTankDestroyed` | all slots → Destroyed |
| `GetActiveFlags` composes multiple chosen upgrades | correct combined `UpgradeFlags` mask |
| APDS flag baked → penetration ignores angle bonus | matches ADR-0007 |
| Hunter flag baked → `HasHunterUpgrade`; row 6+ unchoosable | matches ADR-0007 §4 |
| Per-battle counter reset at battle start; survives mid-battle snapshot | covered by `CombatSnapshot` |
| `GetActiveAuras` resolves radius via `IReadOnlyBoardQuery` (main thread) | correct target set |
| Save round-trip after enum reorder | string serialization preserves values |
| CI grep `using Godot` over `src/Core/Upgrades/` | empty |
| Headless: construct `UpgradeLoadout`, run gating + `GetActiveFlags` | compiles and runs without Godot |

## Related Decisions
- [ADR-0004](adr-0004-save-load-serialization.md) — `UpgradeLoadout` serialization; `SaveDataJsonContext` + `int UpgradeFlags` DTO follow-up
- [ADR-0005](adr-0005-data-config-pipeline.md) — `UpgradesConfig` expansion (Ordering Note)
- [ADR-0006](adr-0006-turn-structure-phase-pipeline.md) — AP-grant upgrades via Turn AP mechanism + hard cap
- [ADR-0007](adr-0007-combat-resolution-pipeline.md) — combat hooks (APDS/Hunter/Ghost); init-only `UnitCombatState`; `IReadOnlyBoardQuery`; `unit_combat_state` write-ownership
- [ADR-0009](adr-0009-campaign-garage-persistence.md) — `GarageManager.TrySpend` (supply); burn-loss rule owner; Campaign milestones + survival count
- [ADR-0013](adr-0013-crew-rank-condition-tracking.md) — crew skill-flag bake pattern reused; synergies emerge from crew+upgrade composition
- upgrades-synergies.md — source GDD; corrects architecture.md:321 (`Resource` defs + runtime synergy graph)
