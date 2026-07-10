# ADR-0005: Data Config Pipeline

## Status
Accepted — **Amended 2026-07-10 (IGOUGO migration)**

> **Amendment 2026-07-10 (IGOUGO):** The `InitiativeConfig` record, `TankClassEntry.InitiativeBase`/`InitiativeCap`, the `tankClasses.*.initiativeBase`/`initiativeCap` config keys, their validation, and the `InitiativeTracker` construction shown below are **VOID** — the per-unit Initiative system was removed (`design/gdd/initiative.md` deleted). Replace with `TurnConfig.first_mover` (side-phase order ∈ {player_always/attacker/alternating}) and the deterministic Reaction-Fire tiebreak (class order + ascending `deployment_index`). No `InitiativeTracker` is constructed. Canonical: `design/gdd/turn-structure.md`.

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW (config deserialization) / MEDIUM (Godot file loading — post-cutoff version) |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | `FileAccess.GetFileAsString(path)` — confirmed unchanged in 4.4–4.6. `FileAccess.FileExists(path)` — confirmed unchanged. |
| **Verification Required** | (1) Verify `FileAccess.GetFileAsString("res://assets/data/game-config.json")` returns correct text in an exported build (not just editor). (2) Add a `.gdignore` file to `res://assets/data/` — required to prevent Godot from generating `.import` sidecar files for JSON data. (3) Confirm `Dictionary<string, int>` (not `IReadOnlyDictionary<string, int>`) is used in all DTO types — source generation fails for interface-typed dictionary properties. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0002 (POCO boundary — config objects are pure C#, injected into simulation systems) |
| **Enables** | All simulation implementation stories (combat, initiative, terrain, AI — all require config values at construction) |
| **Blocks** | All simulation module implementation — no `CombatResolver`, `InitiativeTracker`, or `TerrainMap` may be coded until `GameConfig` is defined and injectable |
| **Ordering Note** | ADR-0004 is independent. This ADR uses the same `System.Text.Json` source generation pattern but a separate `ConfigJsonContext`. ADR-0006 (Turn Structure) requires a `TurnConfig` section (turn limits, action costs, `DeadTieMetricOrder`). ADR-0007 (Combat Resolution) requires an expanded `CombatConfig` section (full numeric values beyond the crit table). Both follow-up sections were added to this ADR on 2026-05-30. ADR-0008 (AI Decision System) requires the `AiConfig` section to be expanded from its minimal placeholder to the full three-layer model (personality weight vectors, per-difficulty beam/horizon/error params, component score tables, seed salt) — added 2026-05-31. ADR-0010 (Terrain State Model) requires the `TerrainConfig` section to be expanded from its minimal two-dict placeholder to the full terrain model (arc-aware `CoverState`×arc cover table, `FoundationType`×`TankClass` movement table, range penalties, cover entry surcharge, fire/rubble/mine/smoke/flood thresholds and durations) — added 2026-05-31. ADR-0013 (Crew) requires the `CrewConfig` section expanded from its 2-field placeholder to the full 9 rank thresholds + brotherhood threshold + skill radii + wound durations — added 2026-05-31. ADR-0014 (Upgrades) requires the `UpgradesConfig`/`UpgradeEntry` expansion (slot number, A/B option, per-battle uses, hook type, aura radius; slot-level costs + unlock milestones) — added 2026-05-31. ADR-0005 must reach Accepted before ADR-0006, ADR-0007, ADR-0008, ADR-0010, ADR-0013, or ADR-0014 can be Accepted. |

## Context

### Problem Statement
The Iron Hex coding standards mandate: *"Gameplay values must be data-driven (external config), never hardcoded."* Every simulation system needs dozens of balance values: tank class HP, armor, AP, penetration ranges, overkill thresholds, terrain cover bonuses, crit table effects, initiative modifiers, repair costs, upgrade prices, AI weights. Without a defined config pipeline:
- Developers hardcode values inline (prohibited)
- Balance iteration requires recompilation
- GDD balance tables are not the authoritative source — code drift occurs
- On-device balance hotfixes are impossible
- Unit tests cannot vary config values to test edge cases

This ADR defines the schema, loading mechanism, validation, and injection pattern for all gameplay configuration.

### Constraints
- **POCO boundary** (ADR-0002): Config deserialization logic must be in Foundation — no `Godot.*` imports
- **File loading in Presentation**: `Godot.FileAccess` and `res://` path resolution must stay in Presentation; `System.IO.File` cannot read `res://`-packed files
- **AOT / IL2CPP safety**: Same as ADR-0004 — `System.Text.Json` source generation required; no reflection-based deserialization
- **No interface-typed collections in DTOs**: `System.Text.Json` source gen does not support `IReadOnlyDictionary<K,V>` as a deserialization target — use `Dictionary<K,V>` in DTOs
- **Godot import suppression**: A `.gdignore` file must be placed in `res://assets/data/` to prevent Godot from auto-importing `.json` files as `JSON` resources (sidecar `.import` files would pollute version control)
- **Startup validation**: Config must be validated at startup — a malformed config is a hard crash (not a recoverable error), because the game cannot safely run without balance values

### Requirements
- All gameplay values from all 10 GDDs must have a corresponding field in `GameConfig`
- Config must be injectable into simulation systems via constructor (not a global singleton)
- Config must be testable without Godot (Foundation layer — headless test can pass a hand-constructed `GameConfig`)
- Config schema must be version-tagged for future migration
- Balance designers must be able to edit the JSON file directly without recompiling

## Decision

### 1. Single Config File

One file: `res://assets/data/game-config.json`. Loaded once at startup in `GameBootstrapper` (Presentation). No per-system files at launch — simpler loading, one validation pass.

*Extension path*: If the config exceeds ~500 lines, split into per-section files in the same directory and merge at load time. This is a refactor, not an architecture change.

### 2. Layer Separation

| Responsibility | Layer | Assembly |
|---|---|---|
| `GameConfig` and all section records | Foundation | `IronHex.Foundation` |
| `ConfigJsonContext` (source gen) | Foundation | `IronHex.Foundation` |
| `ConfigLoader.Load()` + `Validate()` | Foundation | `IronHex.Foundation` |
| `IConfigFileLoader` interface | Foundation | `IronHex.Foundation` |
| `GodotConfigFileLoader` | Presentation | `IronHex.Presentation` |
| `GameBootstrapper` (load → validate → inject) | Presentation | `IronHex.Presentation` |

### 3. Config Schema

All types in `IronHex.Foundation.Config`. All use `sealed record` for immutability and value equality. `Dictionary<string, int>` for keyed lookups (not `IReadOnlyDictionary` — source gen limitation).

```csharp
// src/Foundation/Config/GameConfig.cs
namespace IronHex.Foundation.Config;

public sealed record GameConfig(
    int ConfigVersion,          // current: 1
    TankClassesConfig TankClasses,
    TerrainConfig     Terrain,
    CombatConfig      Combat,
    TurnConfig        TurnStructure,   // added: ADR-0006 ordering note
    InitiativeConfig  Initiative,
    GarageConfig      Garage,
    UpgradesConfig    Upgrades,
    CrewConfig        Crew,
    AiConfig          Ai);

// ── Tank Classes ─────────────────────────────────────────────────────
public sealed record TankClassesConfig(
    TankClassEntry Light,
    TankClassEntry Medium,
    TankClassEntry Spg,
    TankClassEntry Heavy);

public sealed record TankClassEntry(
    int BaseHp,
    int ArmorFront, int ArmorSide, int ArmorRear,
    int ActionPoints,
    int OverkillThreshold,
    // Penetration range: Min = base (no upgrades); Max = base + max upgrade stack
    int PenetrationApMin, int PenetrationApMax,
    int PenetrationHeat,         // fixed 7 by default; config-driven for tuning
    // Damage per ammo type
    int DamageAp, int DamageHe, int DamageHeat,
    // Ammo carry counts
    int CarryCountAp, int CarryCountHe, int CarryCountHeat,
    // Push weight (1=Light, 2=Medium/SPG, 3=Heavy)
    int WeightValue,
    // HE fire-kill threshold: HE can fire-kill a target at or below this HP
    int HeFireThreshold,
    // Action cost waivers (class-specific; reduces base AP costs in TurnConfig)
    bool FreeAmmoSwitch,         // Medium: true; others: false
    bool FreeFirstHullRotation,  // Light: true; others: false
    int InitiativeBase, int InitiativeCap);

// ── Terrain ──────────────────────────────────────────────────────────
// Expanded 2026-05-31 (ADR-0010 ordering note): the original minimal
// placeholder (CoverBonuses / MovementCosts as flat Dictionary<string,int>)
// captured neither arc-aware cover bonuses nor the per-class Foundation
// movement table. REPLACED here with the full terrain model — the
// CoverState×arc cover table, the FoundationType×TankClass movement table,
// range penalties, cover entry surcharge, and all fire/rubble/mine/smoke/
// flood thresholds and durations from terrain.md §Tuning Knobs. Enum key
// names (FoundationType / CoverState) per ADR-0010. The trench (+3 all),
// dense-forest (+2 all), and bush (+1 side/rear) "tuning knobs" are NOT
// separate fields — they ARE entries in CoverBonuses (single source of truth).
// The disabled-tank passthrough surcharge is NOT here — it lives in
// CombatConfig.DisabledPassthroughCostLight, and ADR-0010 §6 makes disabled
// tanks a CombatResolver concern, not TerrainBoard state.
public sealed record TerrainConfig(
    // Arc-aware cover armor bonus: CoverState name → (front, side, rear).
    // All 13 CoverState names must be present (Validate enforces).
    Dictionary<string, CoverBonusEntry>   CoverBonuses,
    // Foundation movement cost: FoundationType name → per-class AP cost.
    // 99 = impassable. All 8 FoundationType names must be present.
    Dictionary<string, MovementCostEntry> MovementCosts,
    // Range reduction imposed by a Cover state on a fire axis passing through
    // it: CoverState name → penalty (0, 1, or 2). DenseForest 2, SparseForest 1,
    // ColdRubble 1; states absent from the dict contribute 0.
    Dictionary<string, int>               RangePenalties,
    // Cover entry surcharge (added to Foundation cost): ColdRubble +1.
    int ColdRubbleEntryCost,          // 1
    // ── Fire ──────────────────────────────────────────────────────────
    int FireSpreadThreshold,          // 4  — D6 result ≥ this ignites an adjacent flammable hex
    int FireSpreadTurns,              // 2  — burn turns before a burning hex → Ash
    int FireHazardAdjacentDamage,     // -1 — HP/turn to units adjacent to a burning hex
    // ── Burning rubble ─────────────────────────────────────────────────
    int BurningRubbleDuration,        // 2  — turns BurningRubble lasts → ColdRubble
    int BurningRubbleAdjacentDamage,  // -1 — HP/turn to units adjacent to BurningRubble
    // ── Minefield (D6 entry thresholds) ────────────────────────────────
    int MinefieldTrackMineThreshold,  // 3  — D6 in [track, at) → Track Damaged crit
    int MinefieldAtMineThreshold,     // 5  — D6 == this → anti-tank mine (3 dmg + crit roll)
    // ── Smoke ──────────────────────────────────────────────────────────
    int SmokeDuration,                // 2  — turns a smoke screen lasts → None
    // ── Flood ──────────────────────────────────────────────────────────
    int FloodWaveInterval,            // 1  — turns between flood wave advances
    int DamHp);                       // 4  — dam HP before flooding triggers

// Per-arc cover armor bonus. Trench (3,3,3), DenseForest (2,2,2),
// SparseForest (1,1,1), Bush (0,1,1), BuildingDamaged (2,0,0),
// ColdRubble (0,2,0); all other CoverStates (0,0,0).
public sealed record CoverBonusEntry(int Front, int Side, int Rear);

// Per-class entry AP cost for a Foundation. 99 = impassable.
public sealed record MovementCostEntry(int Light, int Medium, int Heavy, int Spg);

// ── Combat ───────────────────────────────────────────────────────────
// Expanded 2026-05-30 (ADR-0007 ordering note): full combat numeric values added.
public sealed record CombatConfig(
    CritTableEntry[] CritTable,          // exactly 6 entries (rows 1–6) — effect per row
    // Crit roll modifiers — added to the D6 before clamp(1,99); ADR-0007 §4 Step 4.
    // High-ground is a base trigger with no modifier, so it has no field here.
    int CritModifierFire,                // +2 — target is on fire
    int CritModifierRepeatedFace,        // +1 — second hit on a previously-struck face
    int CritModifierHeat,                // +1 — HEAT ammo
    // Ricochet
    float RicochetPenalty,               // 0.40 — AP glancing-hit penetration penalty
    // Fire status
    int FireHpTickPerTurn,               // 1 — HP lost per burn turn
    int FireAutoDetonateTurn,            // 3 — burn turn that triggers auto-detonation
    // Ammo Detonation
    int AmmoDetonationSplashDamage,      // 2 — flat damage to each adjacent unit
    // Push outcomes (damage values)
    int PushWallCollisionDamage,         // 2 — damage to target on wall-pin
    int PushEqualWeightDamage,           // 2 — damage to front tank on equal/heavier pin
    int PushRecoilDamage,                // 1 — HP loss to pusher on wall-pin
    // GunDamaged penalty
    int GunDamagedPenaltyAp,             // 3 — subtracted from AP penetration when gun is damaged
    // Extinguish
    int ExtinguishApCost,                // 1 — AP to extinguish fire manually
    // Disabled tank pass-through (Light only)
    int DisabledPassthroughCostLight,    // 1 — extra AP for Light to pass through a Disabled tank
    // Status effect AP penalties (applied by TurnOrchestrator when deducting AP budgets)
    int ConcussionApPenalty,             // 1
    int SuppressionApPenalty,            // 1
    int DisorientedApPenalty,            // 1
    int StunnedApPenalty);               // 1

public sealed record CritTableEntry(
    int Row,                // 1–6
    string Effect,          // CritEffect enum name
    string Description);    // human-readable (for UI tooltip)

// ── Turn Structure ────────────────────────────────────────────────────
// Added 2026-05-30 (ADR-0006 ordering note): TurnOrchestrator requires
// turn limits, action costs, and dead-tie metric ordering from config.
public sealed record TurnConfig(
    // Turn limits per battle mode (rounds before dead-tie resolution)
    int TurnLimitElimination,            // 6
    int TurnLimitKotH,                   // 7
    int TurnLimitSupplyLines,            // 7
    int TurnLimitBreakthrough,           // 8
    // KotH consecutive-hold requirement
    int KothHoldTurnsRequired,           // N turns on the objective hex to win KotH
    // Action costs: TurnActionType name (string) → AP cost (int)
    // Class waivers (FreeAmmoSwitch, FreeFirstHullRotation) are in TankClassEntry.
    Dictionary<string, int> ActionCosts,
    // Dead-tie metric resolution order: array of metric names evaluated in sequence.
    // Current design: ["EnemyHpDestroyed", "CumulativeDamage", "DefenderHoldsField"]
    string[] DeadTieMetricOrder);

// ── Initiative ───────────────────────────────────────────────────────
public sealed record InitiativeConfig(
    int RoadModifier,
    int ForestModifier,
    int HillModifier,
    int SuppressionModifier,
    int DisorientedModifier);

// ── Garage / Supply ──────────────────────────────────────────────────
public sealed record GarageConfig(
    int HpRepairCostPerHp,          // constant: 1
    int FireSurchargeFlat1Turn,     // 1
    int FireSurchargeFlat2PlusTurns, // 2
    int SupplyCap,                  // 15 (from entities.yaml)
    int IronLimitModifierSupplyCap); // 10

// ── Upgrades ─────────────────────────────────────────────────────────
// Expanded 2026-05-31 (ADR-0014 ordering note): UpgradeEntry gained slot
// number, A/B option, per-battle use count, combat hook type, and aura
// radius; slot-level supply costs and unlock milestones moved to config
// (costs are per-SLOT and uniform per the GDD, not per-upgrade — the old
// per-entry SupplyCost is removed). Source: upgrades-synergies.md
// §Per-Class Tables / §Slot Unlock Gating / §Supply Costs / §Tuning Knobs.
public sealed record UpgradesConfig(
    UpgradeEntry[] Upgrades,
    // Slot supply costs (uniform per slot — GDD §Supply Costs)
    int Slot1SupplyCost,          // 3
    int Slot2SupplyCost,          // 4
    int Slot3SupplyCost,          // 6
    // Slot unlock gating thresholds (GDD §Slot Unlock Gating)
    int Slot1OperationMilestone,  // 1 — operations completed
    int Slot2OperationMilestone,  // 3 — operations completed
    int Slot3SurvivalGate);       // 5 — tank battles survived (Signature)

public sealed record UpgradeEntry(
    string Id,
    string DisplayName,
    string AllowedClasses,        // comma-separated class names, or "*"
    int SlotNumber,               // 1, 2, 3 (Signature)
    string Option,                // "A" or "B"
    Dictionary<string, int> StatModifiers,  // stat name → delta value
    int PerBattleUses,            // 0 = passive/unlimited; N = limited-use ability count
    string HookType,              // "None" | "ApdsIgnoreAngle" | "HunterCritOverride" | "GhostReactionSuppress"
    int AuraRadius);              // 0 = no aura; N = aura radius in hexes (Commander Tank / Fortress / Dreadnought)

// ── Crew ─────────────────────────────────────────────────────────────
// Expanded 2026-05-31 (ADR-0013 ordering note): the original placeholder
// (AcePromoKillsRequired / VeteranBattlesRequired) covered only 2 of the 9
// rank thresholds and did NOT match crew-system.md. REPLACED with the full
// per-slot/rank threshold set + brotherhood threshold + skill radii + wound
// recovery durations. Source: crew-system.md §Thresholds / §Tuning Knobs.
public sealed record CrewConfig(
    // Rank-up thresholds (condition_counter >= threshold)
    int CommanderFighterBattlesSurvived,       // 3
    int CommanderVeteranSuppressionSurvivals,  // 3
    int CommanderAceConsecutiveNoLossBattles,  // 3
    int DriverFighterDistinctTerrainCampaign,  // 3
    int DriverVeteranReactionFireEscapes,      // 2
    int DriverAceDistinctTerrainSingleBattle,  // 4
    int GunnerFighterRicochetShots,            // 3
    int GunnerVeteranTanksDestroyed,           // 5
    int GunnerAceAmmoTypesRequired,            // 3 — compound: 3 distinct ammo types AND a kill, same battle
    // Brotherhood
    int BrotherhoodThreshold,                  // 5 — shared battles, all-three trio, composition unchanged
    // Skill radii (hexes)
    int TacticianRadius,                       // 3
    int IntuitionRadius,                       // 2
    int KillerSplashRadius,                    // 2
    // Wound recovery durations (battles in reserve)
    int LightWoundBattles,                     // 1
    int HeavyWoundBattles);                    // 2

// ── AI ───────────────────────────────────────────────────────────────
// Expanded 2026-05-31 (ADR-0008 ordering note): the original minimal
// placeholder (ThreatWeightPerHpDamage / PositionWeightPerHexToObjective /
// CoverBonusWeight / AggressionBias) modelled a flat threat-weighting AI that
// does NOT match the ai-system.md three-layer model. It is REPLACED here with
// the GDD's actual model — per-personality weight vectors, per-difficulty
// search params, component score tables, and the AI RNG seed salt.
// Sources: ai-system.md (weights, horizons, error rates, push/pattern
// thresholds, score tables) + ADR-0008 §2/§5 (beam width, horizon discount,
// seed salt — architectural constructs, not in the GDD).
public sealed record AiConfig(
    AiPersonalityWeights    PersonalityWeights,      // W vector per AiPersonality
    AiDifficultyParams      Difficulty,              // beam width / horizon / error rate per AiDifficulty
    float                   HorizonDiscount,         // γ — future-ply discount (ADR-0008 §2); e.g. 0.7
    int                     CommanderPushThreshold,  // 3 — Commander pushes only if Score_push > this
    int                     VeteranPatternThreshold, // 2 — Veteran adapts when a pattern counter exceeds this
    Dictionary<string, int> PositionScores,          // Position Score table (also reused for Survival)
    Dictionary<string, int> AttackScores,            // Attack Score table
    Dictionary<string, int> PushScores,              // Push Score table
    ulong                   SeedSalt);               // AI Pcg32 salt: aiRng = Pcg32(battleSeed ^ SeedSalt)

public sealed record AiPersonalityWeights(
    PersonalityWeightEntry Aggressor,
    PersonalityWeightEntry Tactician,
    PersonalityWeightEntry Sniper,
    PersonalityWeightEntry Defender);

// Weights are non-negative; they do NOT need to sum to 1.0 (Sniper sums 0.9,
// Defender 1.1 by design — U values are relative rankings, not probabilities).
public sealed record PersonalityWeightEntry(
    float WPos, float WAtt, float WSur, float WObj, float WPush);

public sealed record AiDifficultyParams(
    AiDifficultyEntry Recruit,
    AiDifficultyEntry Commander,
    AiDifficultyEntry Veteran);

public sealed record AiDifficultyEntry(
    int   BeamWidth,        // top-K 1-ply candidates expanded (ADR-0008 §2)
    int   PlanningHorizon,  // forward-projection depth in turns (1 / 2 / 3)
    float ErrorRate);       // [0,1] probability of taking the 2nd-best action
```

### 4. Canonical Config Values

The canonical values for `game-config.json` are owned by the GDDs. The table below maps the config fields to their authoritative GDD sources:

| Config Field | Authoritative Source | Canonical Value |
|---|---|---|
| `tankClasses.*.baseHp` | `tank-classes.md` | Light=2, Medium=4, SPG=2, Heavy=8 |
| `tankClasses.*.overkillThreshold` | `combat-system.md` | Light=2, Medium=3, SPG=3, Heavy=4 |
| `tankClasses.*.penetrationApMin/Max` | `combat-system.md` | Light=6–10, Medium=5–9, SPG=8–14, Heavy=4–8 |
| `tankClasses.*.penetrationHeat` | `combat-system.md` | 7 (all classes) |
| `tankClasses.*.damage*` | `combat-system.md` | AP: Light/Med/SPG=3, Heavy=5; HE: 4; HEAT: 3 |
| `tankClasses.*.carryCount*` | `combat-system.md` | AP=6, HE=3, HEAT=2 (all classes) |
| `tankClasses.*.weightValue` | `combat-system.md` | Light=1, Medium=2, SPG=2, Heavy=3 |
| `tankClasses.*.heFireThreshold` | `combat-system.md` | Light=1, Medium=2, SPG=3, Heavy=4 |
| `tankClasses.*.freeAmmoSwitch` | `combat-system.md` | Medium=true; others=false |
| `tankClasses.*.freeFirstHullRotation` | `turn-structure.md` | Light=true; others=false |
| `tankClasses.*.initiativeBase` | `initiative.md` | Light=5, Medium=3, SPG=2, Heavy=1 |
| `tankClasses.*.initiativeCap` | `initiative.md` | Light=7, Medium=4, SPG=3, Heavy=3 |
| `tankClasses.*.actionPoints` | `turn-structure.md` | Light=3, Medium=2, SPG=2, Heavy=2 |
| `terrain.coverBonuses.*` | `terrain.md` §Cover table | Trench (3,3,3), DenseForest (2,2,2), SparseForest (1,1,1), Bush (0,1,1), BuildingDamaged (2,0,0), ColdRubble (0,2,0); all other states (0,0,0) — 13 entries (front,side,rear) |
| `terrain.movementCosts.*` | `terrain.md` §Foundation table | SolidGround/Rocky/Road = 1/1/1/1; Mud = 2/2/3/3; Sand/Ford = 2/2/2/2; ShallowWater = 2/3/99/99; DeepWater = 99/99/99/99 — 8 entries (Light/Medium/Heavy/SPG); 99 = impassable |
| `terrain.rangePenalties.*` | `terrain.md` §Cover table | DenseForest=2, SparseForest=1, ColdRubble=1 (absent states = 0) |
| `terrain.coldRubbleEntryCost` | `terrain.md` §AP Cost formula | 1 |
| `terrain.fireSpreadThreshold` | `terrain.md` §Tuning Knobs | 4 |
| `terrain.fireSpreadTurns` | `terrain.md` §Tuning Knobs | 2 |
| `terrain.fireHazardAdjacentDamage` | `terrain.md` §Tuning Knobs | -1 |
| `terrain.burningRubbleDuration` | `terrain.md` §Tuning Knobs | 2 |
| `terrain.burningRubbleAdjacentDamage` | `terrain.md` §Tuning Knobs | -1 |
| `terrain.minefieldTrackMineThreshold` | `terrain.md` §Tuning Knobs | 3 |
| `terrain.minefieldAtMineThreshold` | `terrain.md` §Tuning Knobs | 5 |
| `terrain.smokeDuration` | `terrain.md` §Tuning Knobs | 2 |
| `terrain.floodWaveInterval` | `terrain.md` §Tuning Knobs | 1 |
| `terrain.damHp` | `terrain.md` §Tuning Knobs | 4 |
| `combat.critTable` | `combat-system.md` | Rows 1–6 per GDD |
| `combat.critModifier*` | `combat-system.md` | Fire=+2, RepeatedFace=+1, Heat=+1 |
| `combat.ricochetPenalty` | `combat-system.md` | 0.40 |
| `combat.fireHpTickPerTurn` | `combat-system.md` | 1 |
| `combat.fireAutoDetonateTurn` | `combat-system.md` | 3 |
| `combat.ammoDetonationSplashDamage` | `combat-system.md` | 2 |
| `combat.pushWallCollisionDamage` | `combat-system.md` | 2 |
| `combat.pushEqualWeightDamage` | `combat-system.md` | 2 |
| `combat.pushRecoilDamage` | `combat-system.md` | 1 |
| `combat.gunDamagedPenaltyAp` | `combat-system.md` | 3 |
| `combat.extinguishApCost` | `combat-system.md` | 1 |
| `combat.disabledPassthroughCostLight` | `combat-system.md` | 1 |
| `combat.*ApPenalty` | `combat-system.md` | Concussion=1, Suppression=1, Disoriented=1, Stunned=1 |
| `turnStructure.turnLimit*` | `turn-structure.md` | Elimination=6, KotH=7, SupplyLines=7, Breakthrough=8 |
| `turnStructure.kothHoldTurnsRequired` | `turn-structure.md` | See GDD §win-conditions |
| `turnStructure.actionCosts.*` | `turn-structure.md` | Move=1, RotateHull=1, RotateTurret=1, Shoot=1, Push=1, ChargePush=2, Extinguish=1, EnterWater=1, FieldRepair=2 |
| `turnStructure.deadTieMetricOrder` | `turn-structure.md` | ["EnemyHpDestroyed","CumulativeDamage","DefenderHoldsField"] |
| `garage.supplyCap` | `garage-supply.md` | 15 |
| `garage.ironLimitModifierSupplyCap` | `campaign-operations.md` | 10 |
| `garage.hpRepairCostPerHp` | `garage-supply.md` | 1 |
| `garage.fireSurchargeFlat*` | `garage-supply.md` | 1 turn=1, 2+ turns=2 |
| `ai.personalityWeights.aggressor` | `ai-system.md` | WPos=0.1, WAtt=0.5, WSur=0.1, WObj=0.1, WPush=0.2 |
| `ai.personalityWeights.tactician` | `ai-system.md` | 0.4 / 0.3 / 0.3 / 0.1 / 0.1 |
| `ai.personalityWeights.sniper` | `ai-system.md` | 0.3 / 0.4 / 0.2 / 0.0 / 0.0 (sums 0.9 — intentional) |
| `ai.personalityWeights.defender` | `ai-system.md` | 0.2 / 0.2 / 0.3 / 0.5 / 0.1 (sums 1.1 — intentional) |
| `ai.difficulty.*.planningHorizon` | `ai-system.md` | Recruit=1, Commander=2, Veteran=3 |
| `ai.difficulty.*.errorRate` | `ai-system.md` | Recruit=0.20, Commander=0.05, Veteran=0.0 |
| `ai.difficulty.*.beamWidth` | `ADR-0008 §2` (not in GDD) | Recruit=2, Commander=3, Veteran=4 |
| `ai.horizonDiscount` | `ADR-0008 §2` (not in GDD) | 0.7 |
| `ai.commanderPushThreshold` | `ai-system.md` | 3 (Commander pushes only if Score_push > 3) |
| `ai.veteranPatternThreshold` | `ai-system.md` | 2 (adapts when a pattern counter exceeds 2) |
| `ai.positionScores` | `ai-system.md` §Position Score | 8 entries — front-on +3, trench +2, hill +2, forest +1, side −2, rear −3, wall −2, cliff −4 |
| `ai.attackScores` | `ai-system.md` §Attack Score | 6 entries — rear→crit +5, side +3, front +1, on-fire +2, low-HP +2, ricochet −1 |
| `ai.pushScores` | `ai-system.md` §Push Score | 8 entries — cliff +5, wall/rubble +4, onto SPG axis +3, off point +3, chain +2 each, basic +1, opens ally −2, smoke 0 |
| `ai.seedSalt` | `ADR-0008 §5` | constant XORed with battleSeed for the AI Pcg32 stream |
| `crew.commanderFighterBattlesSurvived` | `crew-system.md` §Thresholds | 3 |
| `crew.commanderVeteranSuppressionSurvivals` | `crew-system.md` §Thresholds | 3 |
| `crew.commanderAceConsecutiveNoLossBattles` | `crew-system.md` §Thresholds | 3 |
| `crew.driverFighterDistinctTerrainCampaign` | `crew-system.md` §Thresholds | 3 |
| `crew.driverVeteranReactionFireEscapes` | `crew-system.md` §Thresholds | 2 |
| `crew.driverAceDistinctTerrainSingleBattle` | `crew-system.md` §Thresholds | 4 |
| `crew.gunnerFighterRicochetShots` | `crew-system.md` §Thresholds | 3 |
| `crew.gunnerVeteranTanksDestroyed` | `crew-system.md` §Thresholds | 5 |
| `crew.gunnerAceAmmoTypesRequired` | `crew-system.md` §Thresholds | 3 (compound: + a kill, same battle) |
| `crew.brotherhoodThreshold` | `crew-system.md` §Combat Brotherhood / §Tuning | 5 |
| `crew.tacticianRadius` / `intuitionRadius` / `killerSplashRadius` | `crew-system.md` §Tuning Knobs | 3 / 2 / 2 |
| `crew.lightWoundBattles` / `heavyWoundBattles` | `crew-system.md` §Crew Health States | 1 / 2 |
| `upgrades.slot{1,2,3}SupplyCost` | `upgrades-synergies.md` §Supply Costs | 3 / 4 / 6 |
| `upgrades.slot1OperationMilestone` / `slot2OperationMilestone` | `upgrades-synergies.md` §Slot Unlock Gating | 1 / 3 (operations completed) |
| `upgrades.slot3SurvivalGate` | `upgrades-synergies.md` §Slot Unlock Gating | 5 (tank battles survived) |
| `upgrades.upgrades[].slotNumber/option/perBattleUses/hookType/auraRadius` | `upgrades-synergies.md` §Per-Class Tables | per-upgrade — see GDD |

> **Rule**: If a balance value appears in both a GDD and `game-config.json`, the **config file is authoritative at runtime**. The GDD states the design intent; the config file is the live value. When the GDD is updated, update the config file and vice versa.

### 5. Source Generation Context

Separate from `SaveDataJsonContext` (ADR-0004) — different type sets, different options (no `WriteIndented` for config, no `WhenWritingNull`):

```csharp
// src/Foundation/Config/ConfigJsonContext.cs
using System.Text.Json.Serialization;
namespace IronHex.Foundation.Config;

// Most record types reachable from GameConfig are auto-included by source generation.
// TankClassEntry, CombatConfig, TurnConfig, etc. are covered transitively.
// EXCEPTION (added 2026-05-31, engine-specialist guidance from the ADR-0010 + ADR-0014
// reviews): record types that appear ONLY as a Dictionary value or an array element
// (CoverBonusEntry / MovementCostEntry as Dictionary<string,T> values; UpgradeEntry as
// an array element) are NOT reliably discovered transitively under AOT/IL2CPP trimming —
// inclusion is generator-version-dependent. Register them explicitly (zero-cost insurance).
[JsonSerializable(typeof(GameConfig))]
[JsonSerializable(typeof(CoverBonusEntry))]
[JsonSerializable(typeof(MovementCostEntry))]
[JsonSerializable(typeof(UpgradeEntry))]
[JsonSerializable(typeof(UpgradeEntry[]))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
internal partial class ConfigJsonContext : JsonSerializerContext { }
```

### 6. ConfigLoader (Foundation — pure C#)

```csharp
// src/Foundation/Config/ConfigLoader.cs
using System.Text.Json;
namespace IronHex.Foundation.Config;

public static class ConfigLoader
{
    /// <summary>
    /// Deserializes a GameConfig from JSON text.
    /// Returns null on JSON parse failure (caller should crash with a clear message).
    /// Does NOT validate balance invariants — call Validate() after.
    /// </summary>
    public static GameConfig? Load(string json)
    {
        try { return JsonSerializer.Deserialize(json, ConfigJsonContext.Default.GameConfig); }
        catch (JsonException ex)
        {
            System.Console.Error.WriteLine($"[ConfigLoader] JSON parse failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Validates balance invariants. Throws InvalidOperationException on any violation.
    /// Call after Load() — a validation failure is unrecoverable and the game must not start.
    /// </summary>
    public static void Validate(GameConfig config)
    {
        // ── Tank Classes ──────────────────────────────────────────────
        foreach (var (name, entry) in new (string, TankClassEntry)[]
        {
            ("Light",  config.TankClasses.Light),
            ("Medium", config.TankClasses.Medium),
            ("SPG",    config.TankClasses.Spg),
            ("Heavy",  config.TankClasses.Heavy),
        })
        {
            if (entry.BaseHp <= 0)
                throw new InvalidOperationException($"[Config] {name}.BaseHp must be > 0");
            if (entry.PenetrationApMin > entry.PenetrationApMax)
                throw new InvalidOperationException($"[Config] {name}.PenetrationApMin > PenetrationApMax");
            if (entry.InitiativeBase > entry.InitiativeCap)
                throw new InvalidOperationException($"[Config] {name}.InitiativeBase > InitiativeCap");
            if (entry.ActionPoints <= 0)
                throw new InvalidOperationException($"[Config] {name}.ActionPoints must be > 0");
            if (entry.WeightValue <= 0)
                throw new InvalidOperationException($"[Config] {name}.WeightValue must be > 0");
            if (entry.OverkillThreshold <= 0)
                throw new InvalidOperationException($"[Config] {name}.OverkillThreshold must be > 0");
        }

        // ── Garage ────────────────────────────────────────────────────
        if (config.Garage.SupplyCap <= 0)
            throw new InvalidOperationException("[Config] Garage.SupplyCap must be > 0");

        // ── Combat ────────────────────────────────────────────────────
        if (config.Combat.CritTable.Length != 6)
            throw new InvalidOperationException("[Config] CritTable must have exactly 6 entries (rows 1–6)");

        for (var i = 0; i < config.Combat.CritTable.Length; i++)
            if (config.Combat.CritTable[i].Row != i + 1)
                throw new InvalidOperationException($"[Config] CritTable row {i + 1} is missing or out of order");

        if (config.Combat.RicochetPenalty is < 0f or > 1f)
            throw new InvalidOperationException("[Config] Combat.RicochetPenalty must be in [0.0, 1.0]");

        if (config.Combat.FireHpTickPerTurn <= 0)
            throw new InvalidOperationException("[Config] Combat.FireHpTickPerTurn must be > 0");

        if (config.Combat.FireAutoDetonateTurn is < 1 or > 5)
            throw new InvalidOperationException("[Config] Combat.FireAutoDetonateTurn must be in [1, 5]");

        if (config.Combat.AmmoDetonationSplashDamage < 0)
            throw new InvalidOperationException("[Config] Combat.AmmoDetonationSplashDamage must be >= 0");

        if (config.Combat.CritModifierFire < 0
            || config.Combat.CritModifierRepeatedFace < 0
            || config.Combat.CritModifierHeat < 0)
            throw new InvalidOperationException("[Config] Combat crit modifiers must be >= 0");

        // ── Turn Structure ────────────────────────────────────────────
        var expectedActionCostKeys = new[]
        {
            "Move", "RotateHull", "RotateTurret", "Shoot", "Push",
            "ChargePush", "Extinguish", "EnterWater", "FieldRepair"
        };
        foreach (var key in expectedActionCostKeys)
            if (!config.TurnStructure.ActionCosts.ContainsKey(key))
                throw new InvalidOperationException($"[Config] TurnStructure.ActionCosts missing key: {key}");

        if (config.TurnStructure.DeadTieMetricOrder.Length == 0)
            throw new InvalidOperationException("[Config] TurnStructure.DeadTieMetricOrder must have at least one entry");

        foreach (var limit in new[]
        {
            config.TurnStructure.TurnLimitElimination,
            config.TurnStructure.TurnLimitKotH,
            config.TurnStructure.TurnLimitSupplyLines,
            config.TurnStructure.TurnLimitBreakthrough,
        })
            if (limit <= 0)
                throw new InvalidOperationException("[Config] All TurnStructure turn limits must be > 0");

        // ── AI (added 2026-05-31, ADR-0008 ordering note) ─────────────
        foreach (var (name, w) in new (string, PersonalityWeightEntry)[]
        {
            ("Aggressor", config.Ai.PersonalityWeights.Aggressor),
            ("Tactician", config.Ai.PersonalityWeights.Tactician),
            ("Sniper",    config.Ai.PersonalityWeights.Sniper),
            ("Defender",  config.Ai.PersonalityWeights.Defender),
        })
            if (w.WPos < 0f || w.WAtt < 0f || w.WSur < 0f || w.WObj < 0f || w.WPush < 0f)
                throw new InvalidOperationException(
                    $"[Config] Ai.PersonalityWeights.{name} weights must all be >= 0");

        foreach (var (name, d) in new (string, AiDifficultyEntry)[]
        {
            ("Recruit",   config.Ai.Difficulty.Recruit),
            ("Commander", config.Ai.Difficulty.Commander),
            ("Veteran",   config.Ai.Difficulty.Veteran),
        })
        {
            if (d.BeamWidth < 1)
                throw new InvalidOperationException($"[Config] Ai.Difficulty.{name}.BeamWidth must be >= 1");
            if (d.PlanningHorizon < 1)
                throw new InvalidOperationException($"[Config] Ai.Difficulty.{name}.PlanningHorizon must be >= 1");
            if (d.ErrorRate is < 0f or > 1f)
                throw new InvalidOperationException($"[Config] Ai.Difficulty.{name}.ErrorRate must be in [0.0, 1.0]");
        }

        if (config.Ai.HorizonDiscount is < 0f or > 1f)
            throw new InvalidOperationException("[Config] Ai.HorizonDiscount must be in [0.0, 1.0]");

        if (config.Ai.PositionScores.Count == 0
            || config.Ai.AttackScores.Count == 0
            || config.Ai.PushScores.Count == 0)
            throw new InvalidOperationException(
                "[Config] Ai Position/Attack/Push score tables must be non-empty");

        // ── Terrain (added 2026-05-31, ADR-0010 ordering note) ─────────
        var expectedCoverStates = new[]
        {
            "None", "DenseForest", "SparseForest", "Bush", "BuildingIntact",
            "BuildingDamaged", "ColdRubble", "BurningRubble", "Trench",
            "AntiTankDitch", "Minefield", "SmokeScreen", "Ash"
        };
        foreach (var state in expectedCoverStates)
            if (!config.Terrain.CoverBonuses.ContainsKey(state))
                throw new InvalidOperationException(
                    $"[Config] Terrain.CoverBonuses missing CoverState: {state}");

        var expectedFoundations = new[]
        {
            "SolidGround", "Mud", "Sand", "Rocky",
            "ShallowWater", "DeepWater", "Ford", "Road"
        };
        foreach (var foundation in expectedFoundations)
            if (!config.Terrain.MovementCosts.ContainsKey(foundation))
                throw new InvalidOperationException(
                    $"[Config] Terrain.MovementCosts missing FoundationType: {foundation}");

        if (config.Terrain.FireSpreadThreshold is < 1 or > 6)
            throw new InvalidOperationException("[Config] Terrain.FireSpreadThreshold must be in [1, 6]");

        if (config.Terrain.MinefieldTrackMineThreshold > config.Terrain.MinefieldAtMineThreshold)
            throw new InvalidOperationException(
                "[Config] Terrain.MinefieldTrackMineThreshold must be <= MinefieldAtMineThreshold");

        foreach (var (name, turns) in new (string, int)[]
        {
            ("FireSpreadTurns",       config.Terrain.FireSpreadTurns),
            ("BurningRubbleDuration", config.Terrain.BurningRubbleDuration),
            ("SmokeDuration",         config.Terrain.SmokeDuration),
            ("FloodWaveInterval",     config.Terrain.FloodWaveInterval),
        })
            if (turns <= 0)
                throw new InvalidOperationException($"[Config] Terrain.{name} must be > 0");

        if (config.Terrain.DamHp <= 0)
            throw new InvalidOperationException("[Config] Terrain.DamHp must be > 0");

        // ── Crew (added 2026-05-31, ADR-0013 ordering note) ────────────
        foreach (var (name, threshold) in new (string, int)[]
        {
            ("CommanderFighterBattlesSurvived",      config.Crew.CommanderFighterBattlesSurvived),
            ("CommanderVeteranSuppressionSurvivals", config.Crew.CommanderVeteranSuppressionSurvivals),
            ("CommanderAceConsecutiveNoLossBattles", config.Crew.CommanderAceConsecutiveNoLossBattles),
            ("DriverFighterDistinctTerrainCampaign", config.Crew.DriverFighterDistinctTerrainCampaign),
            ("DriverVeteranReactionFireEscapes",     config.Crew.DriverVeteranReactionFireEscapes),
            ("DriverAceDistinctTerrainSingleBattle", config.Crew.DriverAceDistinctTerrainSingleBattle),
            ("GunnerFighterRicochetShots",           config.Crew.GunnerFighterRicochetShots),
            ("GunnerVeteranTanksDestroyed",          config.Crew.GunnerVeteranTanksDestroyed),
            ("GunnerAceAmmoTypesRequired",           config.Crew.GunnerAceAmmoTypesRequired),
            ("BrotherhoodThreshold",                 config.Crew.BrotherhoodThreshold),
        })
            if (threshold <= 0)
                throw new InvalidOperationException($"[Config] Crew.{name} must be > 0");

        if (config.Crew.GunnerAceAmmoTypesRequired > 3)
            throw new InvalidOperationException("[Config] Crew.GunnerAceAmmoTypesRequired must be <= 3 (only 3 ammo types exist)");

        foreach (var (name, radius) in new (string, int)[]
        {
            ("TacticianRadius",   config.Crew.TacticianRadius),
            ("IntuitionRadius",   config.Crew.IntuitionRadius),
            ("KillerSplashRadius", config.Crew.KillerSplashRadius),
        })
            if (radius < 1)
                throw new InvalidOperationException($"[Config] Crew.{name} must be >= 1");

        if (config.Crew.LightWoundBattles < 1 || config.Crew.HeavyWoundBattles < 1)
            throw new InvalidOperationException("[Config] Crew wound durations must be >= 1");
        if (config.Crew.HeavyWoundBattles < config.Crew.LightWoundBattles)
            throw new InvalidOperationException("[Config] Crew.HeavyWoundBattles must be >= LightWoundBattles");

        // ── Upgrades (added 2026-05-31, ADR-0014 ordering note) ────────
        if (config.Upgrades.Slot1SupplyCost <= 0
            || config.Upgrades.Slot2SupplyCost <= 0
            || config.Upgrades.Slot3SupplyCost <= 0)
            throw new InvalidOperationException("[Config] All Upgrades slot supply costs must be > 0");

        if (config.Upgrades.Slot1OperationMilestone < 0
            || config.Upgrades.Slot2OperationMilestone < config.Upgrades.Slot1OperationMilestone)
            throw new InvalidOperationException("[Config] Upgrades Slot2OperationMilestone must be >= Slot1OperationMilestone >= 0");

        if (config.Upgrades.Slot3SurvivalGate < 1)
            throw new InvalidOperationException("[Config] Upgrades.Slot3SurvivalGate must be >= 1");

        foreach (var u in config.Upgrades.Upgrades)
        {
            if (u.SlotNumber is < 1 or > 3)
                throw new InvalidOperationException($"[Config] UpgradeEntry '{u.Id}' SlotNumber must be 1–3");
            if (u.Option != "A" && u.Option != "B")
                throw new InvalidOperationException($"[Config] UpgradeEntry '{u.Id}' Option must be \"A\" or \"B\"");
            if (u.PerBattleUses < 0)
                throw new InvalidOperationException($"[Config] UpgradeEntry '{u.Id}' PerBattleUses must be >= 0");
            if (u.AuraRadius < 0)
                throw new InvalidOperationException($"[Config] UpgradeEntry '{u.Id}' AuraRadius must be >= 0");
        }
    }
}
```

### 7. IConfigFileLoader and GodotConfigFileLoader

```csharp
// src/Foundation/Config/IConfigFileLoader.cs
namespace IronHex.Foundation.Config;

public interface IConfigFileLoader
{
    string? LoadText(string resourcePath);   // null if file not found
}
```

```csharp
// src/Presentation/Config/GodotConfigFileLoader.cs
using Godot;
using IronHex.Foundation.Config;
namespace IronHex.Presentation.Config;

/// <summary>
/// Reads res:// files using Godot.FileAccess (supports packed .pck exports).
/// System.IO.File cannot read res:// paths in exported builds.
/// </summary>
public sealed class GodotConfigFileLoader : IConfigFileLoader
{
    public string? LoadText(string resourcePath)
    {
        if (!FileAccess.FileExists(resourcePath)) return null;
        return FileAccess.GetFileAsString(resourcePath);
    }
}
```

### 8. Bootstrap Pattern

```csharp
// src/Presentation/GameBootstrapper.cs (partial — config loading excerpt)
using Godot;
using IronHex.Foundation.Config;
using IronHex.Presentation.Config;

var fileLoader = new GodotConfigFileLoader();
var json = fileLoader.LoadText("res://assets/data/game-config.json");

if (json == null)
{
    GD.PushError("game-config.json not found at res://assets/data/game-config.json. Cannot start.");
    GetTree().Quit(exitCode: 1);
    return;
}

var config = ConfigLoader.Load(json);
if (config == null)
{
    GD.PushError("game-config.json is malformed. Cannot start.");
    GetTree().Quit(exitCode: 1);
    return;
}

ConfigLoader.Validate(config);   // throws on balance invariant violation

// Inject into simulation systems via constructor
var bus           = new SimulationEventBus();
var boardQuery    = new BoardQueryAdapter(/* battle board state */);
var unitStates    = BattleSetupFactory.CreateUnitStates(config, missionUnits);
var combatResolver = new CombatResolver(config, bus, boardQuery, unitStates);
var initiativeTracker = new InitiativeTracker(config, unitStates);
var terrainMap    = new TerrainMap(config.Terrain);
var garageManager = new GarageManager(config.Garage);
var turnOrchestrator = new TurnOrchestrator(config, pcg32, bus, combatResolver, initiativeTracker, terrainMap);
// ...
```

### 9. Required File System Setup

```
res://
  assets/
    data/
      .gdignore            ← REQUIRED: prevents Godot from importing .json files as resources
      game-config.json     ← all gameplay values
```

The `.gdignore` file is a zero-byte file (or may contain comments). Its presence instructs the Godot editor to skip all import processing in that directory. Without it, every `.json` file will generate a `.import` sidecar and appear in the FileSystem dock as a `JSON` resource.

### Architecture Diagram

```
res://assets/data/game-config.json   (.gdignore prevents Godot import)
        │
        ▼ FileAccess.GetFileAsString() [Godot API — Presentation only]
Presentation Layer
┌──────────────────────────────────────────────────────────────────────┐
│  GodotConfigFileLoader.LoadText("res://...")  →  json string         │
│  GameBootstrapper: Load → Validate → construct simulation systems    │
└──────────────────────────────────────────────────────────────────────┘
        │ json string  ↓  GameConfig POCO ↑
Foundation Layer (IronHex.Foundation — no Godot)
┌──────────────────────────────────────────────────────────────────────┐
│  ConfigLoader.Load(json)     →  GameConfig?                          │
│  ConfigLoader.Validate(cfg)  →  throws if invariants violated        │
│  ConfigJsonContext            — [JsonSerializable] source gen        │
└──────────────────────────────────────────────────────────────────────┘
        │ GameConfig injected via constructor
Core Layer (IronHex.Core — no Godot)
┌──────────────────────────────────────────────────────────────────────┐
│  CombatResolver(TankClassesConfig, CombatConfig, bus)               │
│  InitiativeTracker(TankClassesConfig, InitiativeConfig)             │
│  TerrainMap(TerrainConfig)                                           │
│  GarageManager(GarageConfig)                                         │
└──────────────────────────────────────────────────────────────────────┘
```

## Alternatives Considered

### Alternative 1: Multiple Per-System JSON Files
- **Description**: Separate `tank-classes.json`, `terrain.json`, `combat.json`, etc. Each system loads its own section.
- **Pros**: Independent editing; smaller files; partial hot-reload possible
- **Cons**: Multiple `FileAccess` calls at startup; more `[JsonSerializable]` types; consistency checks across files require loading all files first; adds infrastructure complexity
- **Rejection Reason**: Premature optimization for this game's scale (~100 config values total). Single file is simpler and sufficient. Can split later if the file exceeds a useful size.

### Alternative 2: Godot `.tres` Resource Files
- **Description**: Balance values in Godot `Resource`-derived classes exported via the editor.
- **Pros**: Editor-visible; drag-and-drop assignment; typed in the editor
- **Cons**: Requires `GodotObject` base classes → Godot.* imports in Core → violates POCO boundary. Simulation systems could not receive config without engine dependency. **Forbidden by `godot_resource_serialization`.**
- **Rejection Reason**: Hard architectural violation. Config types must be pure C# POCOs injectable into simulation without a Godot scene tree.

### Alternative 3: Embedded C# Constants
- **Description**: All balance values defined as C# `const` or `static readonly` in simulation code.
- **Pros**: No file I/O; zero loading cost; compile-time accessible
- **Cons**: **Violates the coding standards requirement**: "Gameplay values must be data-driven (external config), never hardcoded." Balance iteration requires recompile. On-device hotfix is impossible.
- **Rejection Reason**: Direct violation of project coding standards.

### Alternative 4: Godot ProjectSettings
- **Description**: Store config values via `ProjectSettings.GetSetting("game/tank_light_hp")` etc.
- **Pros**: Editor-accessible; no file parsing
- **Cons**: String-key access is error-prone and not type-safe; values appear in project settings UI (cluttered); values ship in `project.godot` file (not cleanly version-controlled alongside GDDs); cannot be used in headless simulation tests (requires Godot singleton).
- **Rejection Reason**: Not type-safe; pollutes project settings; no clear separation between engine settings and game balance values.

## Consequences

### Positive
- All gameplay values are externally editable — balance designers can tune without recompile
- `ConfigLoader` is pure C# → balance tests can create `GameConfig` directly in constructor, no file system required
- `ConfigLoader.Validate()` catches misconfigured balance values at startup, preventing subtle mid-battle errors
- Single authoritative config file aligns with the entity registry (`entities.yaml` holds cross-GDD formula references; `game-config.json` holds the runtime values)
- `.gdignore` prevents version control pollution from auto-generated `.import` files

### Negative
- Config value changes require restarting the game (no hot-reload at runtime)
- Adding a new config value requires: (1) updating the GDD, (2) adding a field to the record, (3) updating `game-config.json`, (4) updating `ConfigLoader.Validate()`. Four-point synchronization per new balance value.
- `Dictionary<string, int>` in `TerrainConfig.CoverBonuses` loses compile-time `CoverState` key validation — a typo in a JSON key silently defaults to 0. Mitigated by `Validate()` checking all expected keys.

### Risks
- **Missing `.gdignore`**: Forgetting to create the `.gdignore` file causes Godot to generate `.import` sidecars on every `git pull`, cluttering VCS. *Mitigation*: Add to project setup checklist and bootstrap task; CI check for `.gdignore` presence.
- **`Dictionary` key drift**: JSON keys for `CoverBonuses` are strings matching `CoverState` enum names. A typo (e.g., `"denseforest"` vs `"DenseForest"`) silently returns 0. *Mitigation*: `ConfigLoader.Validate()` checks that all 13 `CoverState` names are present in `CoverBonuses`. Fail loudly if any are missing.
- **GDD ↔ config divergence**: If a designer updates the GDD balance table but not `game-config.json`, the live game runs different values. *Mitigation*: The GDD "Tuning Knobs" section and `game-config.json` are authoritative jointly; code review checks both when balance changes.
- **Startup crash in exported build**: If `game-config.json` is not included in the Godot export preset's resource filter, the file is missing at runtime → hard crash. *Mitigation*: Add `assets/data/game-config.json` to the Godot export preset include list; add a CI export smoke test that validates the file is present in the exported PCK.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|---|---|---|
| `tank-classes.md` | HP, armor (front/side/rear), AP, pen range, overkill threshold per class | `TankClassEntry` fields; keyed by class in `TankClassesConfig` |
| `initiative.md` | Initiative base and cap per class; road/forest/hill/suppression modifiers | `TankClassEntry.InitiativeBase/Cap`; `InitiativeConfig.*Modifier` |
| `combat-system.md` | Crit table (6 rows, effect per row); penetration formula inputs | `CombatConfig.CritTable[]`; `TankClassEntry.PenetrationMin/Max` |
| `terrain.md` | Arc-aware cover armor bonus per CoverState (all 13 states); Foundation movement cost per `TankClass` (all 8 foundations); range penalties; cover entry surcharge; fire/rubble/mine/smoke/flood thresholds and durations | `TerrainConfig`: `CoverBonuses` (CoverState→`CoverBonusEntry` front/side/rear), `MovementCosts` (FoundationType→`MovementCostEntry` per class, 99=impassable), `RangePenalties`, `ColdRubbleEntryCost`, and 9 fire/rubble/mine/smoke/flood scalars; `Validate()` checks all 13 cover states + all 8 foundations present and threshold invariants |
| `garage-supply.md` | HP repair cost per HP, fire surcharge (flat 1/2), supply cap | `GarageConfig.*` fields |
| `campaign-operations.md` | Iron Limit modifier (reduces supply cap to 10) | `GarageConfig.IronLimitModifierSupplyCap` |
| `upgrades-synergies.md` | Upgrade definitions (slot, A/B option, stat deltas, per-battle uses, combat hook, aura radius), per-slot supply costs, unlock milestones, survival gate | `UpgradesConfig` (expanded): slot-level `Slot{1,2,3}SupplyCost` + `Slot{1,2}OperationMilestone` + `Slot3SurvivalGate`; `UpgradeEntry` gains `SlotNumber`/`Option`/`PerBattleUses`/`HookType`/`AuraRadius`; `Validate()` checks costs > 0, milestones ordered, slot 1–3, option A/B |
| `crew-system.md` | All 9 per-slot/rank promotion thresholds, brotherhood threshold, skill radii (Tactician/Intuition/Killer), wound recovery durations | `CrewConfig` (expanded): 9 threshold fields + `BrotherhoodThreshold` + `TacticianRadius`/`IntuitionRadius`/`KillerSplashRadius` + `LightWoundBattles`/`HeavyWoundBattles`; `Validate()` checks all > 0, ammo-types ≤ 3, heavy ≥ light |
| `ai-system.md` | Three-layer AI model: per-personality weight vectors, per-difficulty search params (planning horizon, error rate), component score tables, push/pattern thresholds | `AiConfig`: `PersonalityWeights` (4 entries), `Difficulty` (beam/horizon/error per tier), `PositionScores`/`AttackScores`/`PushScores` dicts, `CommanderPushThreshold`, `VeteranPatternThreshold`, `SeedSalt` |
| `turn-structure.md` | All gameplay values must be externally configurable — no hardcoded values | `GameConfig` provides the single injection point for all simulation construction |
| `turn-structure.md` | Per-mode turn limits, KotH hold requirement, action costs, dead-tie metric ordering | `TurnConfig` section: `TurnLimit*`, `KothHoldTurnsRequired`, `ActionCosts` dict, `DeadTieMetricOrder[]` |
| `combat-system.md` | Full combat numeric values (crit roll modifiers, ricochet penalty, fire tick, push damage, status penalties, gun-damaged penalty) | `CombatConfig` expansion: crit roll modifiers (Fire/RepeatedFace/Heat) + 14 numeric fields beyond `CritTable` |

## Performance Implications
- **CPU**: `System.Text.Json` deserialize of `game-config.json` (est. ~100 KB) ≈ 2–10 ms at startup. One-time cost; negligible.
- **Memory**: `GameConfig` in memory ≈ 5–20 KB (small records, small dictionaries). Negligible.
- **Load Time**: `FileAccess.GetFileAsString` for a packed `res://` file ≈ 1–5 ms. Acceptable in a loading screen.
- **Simulation**: Config values are accessed by value (record properties) — O(1) property reads. No per-frame file I/O.
- **Network**: Not applicable (single-player; config is bundled with the game).

## Migration Plan
No existing code. Greenfield. Implementation order:
1. Create `res://assets/data/.gdignore` (zero-byte file)
2. Create `src/Foundation/Config/GameConfig.cs` — all record types
3. Create `src/Foundation/Config/ConfigJsonContext.cs` — source gen context
4. Create `src/Foundation/Config/ConfigLoader.cs` — Load() + Validate()
5. Create `src/Foundation/Config/IConfigFileLoader.cs` — interface
6. Create `src/Presentation/Config/GodotConfigFileLoader.cs` — Godot file I/O
7. Create `res://assets/data/game-config.json` — initial balance values from GDDs. Must include all sections: `tankClasses` (all 4 entries with expanded fields), `terrain`, `combat` (expanded — crit table + 13 numeric fields), `turnStructure` (turn limits, action costs, dead-tie order), `initiative`, `garage`, `upgrades` (expanded — per-entry slot/option/uses/hook/aura + slot-level costs and unlock milestones), `crew` (expanded — 9 rank thresholds + brotherhood + skill radii + wound durations), `ai` (expanded — personality weights ×4, difficulty params ×3, position/attack/push score tables, horizon discount, push/pattern thresholds, seed salt)
8. Add to Godot export preset: include `assets/data/*.json`
9. Wire bootstrap: `Load → Validate → inject` in `GameBootstrapper`
10. Write Foundation unit tests: pass hand-constructed `GameConfig` to simulation systems (no file I/O)

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| `ConfigLoader.Load(valid_json)` | Returns `GameConfig` with all fields populated |
| `ConfigLoader.Load(malformed_json)` | Returns null, logs error |
| `ConfigLoader.Validate(valid_config)` | No exception |
| `ConfigLoader.Validate(config_with_penApMin > penApMax)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_missing_crit_row)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_missing_cover_state)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_ricochetPenalty = 1.5)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_negative_crit_modifier)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_missing_action_cost_key)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_empty_deadTieMetricOrder)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_turnLimit = 0)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_negative_personality_weight)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_ai_errorRate = 1.5)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_ai_beamWidth = 0)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_ai_planningHorizon = 0)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_empty_ai_score_table)` | Throws `InvalidOperationException` |
| `FileAccess.GetFileAsString("res://assets/data/game-config.json")` in exported build | Returns JSON string (not empty, not null) |
| All 13 `CoverState` names present in `TerrainConfig.CoverBonuses` | Validate() passes |
| All 8 `FoundationType` names present in `TerrainConfig.MovementCosts` | Validate() passes |
| `ConfigLoader.Validate(config_missing_foundation_type)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_trackMineThreshold > atMineThreshold)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_fireSpreadThreshold = 7)` | Throws `InvalidOperationException` |
| `ConfigLoader.Validate(config_terrain_damHp = 0)` | Throws `InvalidOperationException` |
| `.gdignore` present in `assets/data/` | No `.import` files generated for `.json` files |
| Headless Foundation test: create `GameConfig` in code, pass to `CombatResolver` | Compiles and runs without Godot |

## Related Decisions
- ADR-0002 — POCO boundary mandates that `GameConfig` and all config types are pure C# (no `GodotObject`); simulation systems receive config via constructor
- ADR-0004 — Same `System.Text.Json` source generation pattern; separate context (`ConfigJsonContext` vs `SaveDataJsonContext`) for disjoint type sets
- `design/registry/entities.yaml` — `supply_cap`, `rank_thresholds`, and other cross-system constants are mirrored here; `game-config.json` is the authoritative runtime value
- All GDD documents — each GDD's "Tuning Knobs" section defines fields that must appear in `game-config.json`
