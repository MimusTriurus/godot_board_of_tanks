# ADR-0007: Combat Resolution Pipeline

## Status
Accepted

> **Amendment (2026-07-10, CD-COMBAT-APFSDS + CD-COMBAT-HEAT-REWORK)** — the shell roster grew to FOUR and
> pass-through moved off HEAT (validated in the vertical slice; canonical in `combat-system.md` §3.4).
> Supersedes the pass-through parts of the 2026-07-03 amendment below:
> - **HEAT is now the shaped-charge armor-breaker: +1 gun rank, never ricochets, and SETS FIRE on any
>   penetration of a surviving (Active) target. HEAT NO LONGER PASSES THROUGH.** (The 2026-07-03 "HEAT is the
>   deep-penetration / pass-through shell, applies NO status" is void — HEAT applies Fire and does not pass through.)
> - **New shell `AmmoType.Apfsds` (fin-stabilized DU kinetic penetrator)** inherits the exact old HEAT
>   pass-through: +1 gun rank (`ApfsdsPenBonus`), never ricochets, power does not decay → punches clean through
>   into the ONE next unit on the axis at unchanged rank (single pass); a detonation on the pierced unit does
>   not stop it (variant 1). APFSDS applies NO status.
> - **`UnitCombatState` gains `AmmoApfsds`**; `rack_empty` sums all four counts; `GameConfig.CombatConfig` gains
>   `ApfsdsPenBonus` and `ammo_carry_apfsds`. `PredictShot` mirrors APFSDS pass-through and HEAT fire-on-pen.
> - Fire is now sourced by **HE-rear OR HEAT penetration** (+ push into burning hex).
> - *[Deferred: HEAT arms/weakens when its fire line crosses forest — needs the forest terrain model.]*
>
> **Amendment (2026-07-10, shot cap / Autoloader; generalised 2026-07-30 to the Action Token)** — a tank
> performs at most one **token action** (Shoot / Ambush / Push / Extinguish / FieldRepair) per activation. The
> token counter and its enforcement are **turn-state, owned by `TurnOrchestrator` (ADR-0006)** — NOT
> `CombatResolver` — so single-writer ownership is unchanged here. The only Combat-side touchpoints: the
> **Autoloader** upgrade bakes a **Shoot-only bonus token** into the unit's init-only stat deltas at setup
> (ADR-0014), and **Ram** bakes a **Push-only** one; the turn layer reads both. Reaction Fire resolves through
> `CombatResolver` as normal and never consumes a further token (the token was spent at Ambush declaration).
>
> **Amendment (2026-07-30, AP → MP + Action Token)** — Action Points are removed game-wide. Combat-side
> restatements: **Track Damaged is −1 MP next round, floor 0** (was −1 AP floor 1); **Suppression likewise −1 MP
> floor 0**, and the two still do not stack (−1 total); **Extinguish costs the Action Token**, not 1 AP, and no
> longer blocks movement; **Push costs the Action Token**, so push-and-fire is impossible without Ram's bonus
> token; **hull rotation costs 1 MP and turret rotation is free and unlimited**. Neither MP nor the token is
> written by `CombatResolver` — it only *reports* status applications that the turn layer converts into MP
> penalties, preserving ADR-0007's single-writer rule. Canonical: `combat-system.md` §3.2 / §3.6.

> **Amendment (2026-07-03, CD-COMBAT-HEAT-PASSTHROUGH + CD-COMBAT-HE-CONTROL + Extinguish)** — the three
> shell roles were made distinct (validated in the vertical slice; canonical in `combat-system.md` §3.4).
> Supersedes throughout this ADR:
> **(1) HEAT is now the deep-penetration / pass-through shell.** Its Step-3 gate uses **+1 gun rank**
> (`heat_pen_bonus`) with the `faceTierBonus` term RETAINED (`(gun_rank+1) + faceTierBonus − armorRank_effective ≥ 0`
> — HEAT pens one rank deeper on every face, it does NOT ignore the angle). HEAT **never ricochets** (a non-pen is a
> dead stop). Damage = `damage_base + OvermatchBonus(gun_rank + faceTierBonus − ArmorRank)` — overmatch on the
> **AP margin** (the +1 lifts the gate only), floored at `heat_min_damage` (=1) on a penetration. **Pass-through:** a
> penetrating HEAT round defeats the exit plate too and strikes the ONE next living unit on the fire axis at
> UNCHANGED gun rank (single pass — the carried hit cannot pass through/ricochet again); a detonation on the pierced
> unit does NOT stop the round. **HEAT applies NO status.** This supersedes: Step-3 §3d "HEAT guaranteed Fire on
> side/rear"; `PenBaseHeat` "fixed 7" (line ~153 → rank+1 gate, no fixed pen); `ShotPrediction.IsGuaranteedFire`
> (HEAT no longer fires); and the Validation rows "HEAT side/rear penetration → Fire", "HEAT front penetration → D6",
> and any HEAT crit row.
> **(2) HE is now a CONTROL shell — 0 direct HP damage.** No penetration gate, never ricochets, deals no HP; instead
> its **struck face** selects a deterministic status: **front → Ambush Blocked**, **side → Track Damaged (−1 MP next
> turn, floor 0)**, **rear → Fire**. This supersedes: Step-3 §3d "HE → Concussion"; every HE base-damage / HE-AoE / HE
> fire-threshold config item (Ordering Note, Negative consequences, Migration step 1); and the Related-Decisions
> "HE AoE splash value" open question (there is no HE area damage — HE deals 0 HP; HE wall destruction remains a
> planned, separate ability). HE can no longer Disable/Destroy/finish a unit.
> **(3) Status model.** `Concussion` is REMOVED (was "any HE hit → −1 AP"); its tempo-debuff effect is now the face-specific
> **Track Damaged** (HE side). **Track Damaged is re-defined**: a TRANSIENT −1-MP debuff (turn-counter, expires next
> round; −1 AP at the time of writing, restated to MP 2026-07-30) — NOT the old permanent repairable component and NOT a −1-Max-Move effect (supersedes TR-combat-system-019's
> "Track Damaged −1 to cap"). **Ambush Blocked** is ADDED (HE front; 1 turn; blocks entering Ambush / Reaction Fire).
> `Stunned`/`TurretLocked`/`GunDamaged` remain removed. In `UnitCombatState`: drop `ConcussionTurns`; `TrackDamaged`
> becomes a turn-counter (`TrackDamagedTurns`), not a permanent bool; add `AmbushBlockedTurns`. In `StatusEffect`:
> drop `Concussion`, add `AmbushBlocked`. Fire is now sourced by HE-rear (+ push into burning hex), never by HEAT.
> **(4) Extinguish action.** A unit may spend its **Action Token to clear an active Fire** (`BurnCounter → 0`;
> was 1 AP, restated 2026-07-30); this does **not** end the turn and does **not** block movement — the unit may
> still spend all its MP, but cannot also fire or ambush. Owned by `TurnOrchestrator` (ADR-0006) invoking a
> resolver clear; offered only while burning.
> **(5) Preview.** `PredictShot` gains HEAT pass-through preview (the follow-through target and its predicted
> outcome) and HE face→status preview; `IsGuaranteedFire` is repurposed to HE-rear (or dropped).

> **Amendment (2026-06-17, CD-COMBAT-NO-CRIT)** — The **D6 critical-hit roll is removed entirely**; the
> shot pipeline now carries **NO RNG of any kind**. Supersedes throughout this ADR: (1) **Step 4** is no
> longer a crit roll — it is deterministic overkill/detonation resolution: an **Ammo Detonation** fires iff
> a penetrating shot OVERKILLS the target (excess ≥ class threshold → Destroyed) AND the target's rack is
> non-empty (§3.10); an empty-rack overkill = ordinary cold Destroyed; a Disabled (HP 0 / sub-threshold)
> result never detonates. (2) The `CritEffect` enum, `CritRolledEvent`, the crit modifier table, and the
> `FaceHitRecord` / "second hit on same face" trigger are removed. (3) The status effects **Stunned /
> TrackDamaged / TurretLocked / GunDamaged** are removed (they were crit results); `UnitCombatState` drops
> those fields. **Fire** stays (HEAT side/rear, push into burning hex, −1 HP/turn, Turn-3 auto-detonation).
> (4) **Push-into-wall** deals 2 damage only (no crit). (5) The `rng.NextD6()` draws in Step 4 and push are
> gone — `ResolveAmmoDetonation` is deterministic (fixed ring order). (6) Skill fields `HasHunterUpgrade` /
> `HasGunnerSniper` and their crit-row-selection / side→rear-crit semantics are now inert and **pending the
> separate skills/talents rework** — left in place, not yet repurposed. The Validation-Criteria rows and
> TR-003 / TR-012 / TR-013 / TR-018 below that still describe D6 draws or crit triggers are SUPERSEDED by
> this note. Removing TrackDamaged/GunDamaged also removes the garage repair-sink's input (see `garage-supply.md`).

> **Amendment (2026-06-17)** — AP penetration matrix rework (CD-COMBAT-PENETRATION amend)
> + SPG class removed from the game. (1) The `faceTier` term is replaced by **`faceTierBonus`**:
> front −1 / side 0 / rear +1 (was 0 / 1 / 2). Net rule: a face is penetrated iff
> `(gunRank − armorRank) ≥ {front +1, side 0, rear −1}` — front pens only a strictly-higher
> rank, side equal-or-higher, rear one rank below; a gun two ranks below (Light vs Heavy)
> penetrates nothing except a pre-breached rear (−1 → gate 0). **AP shells only** (HEAT
> bypasses the gate, HE detonates on contact). (2) SPG removed: all GunRank / ArmorRank /
> Weight / MaxMove tables and the Roof armor zone drop their SPG entries. The crit pipeline
> (Step 4) and skill fields (Hunter / GunnerSniper) are UNCHANGED here — their rework is
> tracked separately (CD-COMBAT-NO-CRIT / skills pass).

> **Amendment (2026-06-06)** — Re-aligned to the canonical Iron Hex combat model
> (authoritative: `combat-system.md`, `tank-classes.md`). This is an AMENDMENT to
> ADR-0007, not a supersession. Changes: (1) GunRank = Light 1 / Medium 2 / Heavy 3;
> ArmorRank is a SINGLE per-class value (Light 1 / Medium 2 / Heavy 3),
> NOT per-zone and NOT a 1–5 scale. (2) Penetration gate (Formula 4.2a) restored to
> `rank_margin = gunRank + faceTierBonus − armorRank_effective` (faceTierBonus front −1/side 0/rear +1).
> (3) Overmatch band (Formula 4.2b) added with hard +2 cap, using BASE ArmorRank.
> (4) `BreachedFacesMask` added: single-writer (CombatResolver), GATE-ONLY −1 effective
> ArmorRank, no stacking, persists to campaign save (ADR-0004 campaign scope); garage
> repair hook RESERVED but DEFERRED. (5) Disabled/Destroyed write-order clarified —
> Ammo Detonation supersedes a same-shot Disabled result.

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW — `CombatResolver` is a sealed POCO class in `IronHex.Core` with zero `using Godot;` imports. Post-cutoff engine changes (4.4–4.6) touch only Godot API surface, which is invisible to this assembly. Identical risk profile to `TurnOrchestrator` (ADR-0006). |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | None. The Pcg32 D6 draw, four-step resolution pipeline, push mechanics, and status-effect state machine are entirely C# value/reference types with no Godot API calls. |
| **Verification Required** | (1) Confirm all files in `src/Core/Combat/` have no `using Godot;` (extends CI grep from ADR-0001/0002). (2) Confirm `CombatSnapshot` copies `UnitCombatState` fields **by value** (a deep clone of the runtime fields array, not a reference copy) — a reference alias would silently break save/load replay. (3) Confirm the `Pcg32` instance injected into `CombatResolver` is the same instance shared with `TurnOrchestrator` — exactly one RNG stream per battle (ADR-0002). (4) Confirm `CombatResolver` is only ever called on the main thread; any `IReadOnlyBoardQuery` implementation must not access Godot `Node` properties off-thread. (5) Android target: .NET 9 is required for Android 15+ / 16KB page support (ADR-0004 known risk); this applies project-wide and affects all assemblies including Foundation and Core at export time. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (HexCoord for fire-axis geometry, armor-zone calculation, push direction), ADR-0002 (POCO boundary, single `Pcg32` stream, synchronous pipeline, `BattleState`), ADR-0003 (raises combat events via `ISimulationEventBus`; do not use Godot signals), ADR-0005 (all pen/damage/armor/threshold/crit-modifier/fire-tick values from `GameConfig.CombatConfig`), ADR-0006 (`TurnOrchestrator` invokes `ResolveShot`/`ResolvePush`/`ProcessFireTick`/`DecrementStatusEffects` at defined phase steps) |
| **Enables** | ADR-0008 (AI — uses `IsShotLegal` + `PredictShot` for shot simulation without side effects), ADR-0009 (Campaign Garage — receives `UnitDestroyedEvent` / `AmmoDetonationEvent` for capture eligibility and trophy evaluation) |
| **Blocks** | All combat implementation stories (shot resolution, push mechanics, fire status, crit table, status effect management, ammo tracking) cannot begin until this ADR is Accepted |
| **Ordering Note** | Requires a **`CombatConfig` section to be added to ADR-0005's `GameConfig`** — pen values, damage values, per-zone armor values, overkill thresholds, crit modifier table, fire tick parameters, push weight table, HE fire-threshold values, status effect AP penalties. This parallels ADR-0006's `TurnConfig` requirement. Track as a follow-up edit to ADR-0005 before either ADR reaches Accepted. |

## Context

### Problem Statement

The combat-system GDD specifies a four-step deterministic shot resolution pipeline (axis check → ricochet check → penetration check → conditional crit roll), push mechanics, a three-state tank machine (Active/Disabled/Destroyed), eight status effects, Fire burn-counter tracking, Ammo Detonation chain resolution, and a critical hit table. ADR-0006 (Turn Structure) calls `Combat.ResolveShot` from Phase 2 shots, Phase 3 reaction fire, and Phase 4 fire ticks — but the `CombatResolver`'s class structure, public interface, state ownership (HP, status effects, ammo counts, per-battle hit-face history), and event catalog have not been defined.

Without a formal architecture decision: shot pipeline ordering may be inconsistent across call sites; the hit-face history (required for the "second hit on same face" crit trigger) has no owner; per-unit HP might be written from multiple places; the status effect state machine has no canonical home; and the AI (ADR-0008) has no pure preview interface for shot evaluation.

### Constraints

- **POCO boundary** (ADR-0002): `CombatResolver` lives in `IronHex.Core` — no `using Godot;`; headlessly unit-testable
- **Synchronous, no async** (ADR-0002 `async_in_simulation` forbidden): full shot/push/fire-tick resolution is a synchronous call graph
- **No RNG in the shot pipeline** (ADR-0002, CD-COMBAT-NO-CRIT): shot resolution consumes ZERO `Pcg32` draws — fully deterministic. The battle `Pcg32` remains available for any future non-combat randomness, consumed in fixed order if ever used.
- **Events not calls** (ADR-0003): `CombatResolver` raises events via `ISimulationEventBus`; it never references a Presentation node
- **Data-driven** (ADR-0005 `hardcoded_gameplay_values` forbidden): all pen, damage, armor, overkill threshold, crit modifier, fire tick, and push weight values from `GameConfig.CombatConfig`
- **HexCoord positions** (ADR-0001 `non_hexcoord_position_types` forbidden): fire-axis vectors, armor zone derivation, and push direction use `HexCoord`
- **Side-effect-free preview** (TR-combat-system-016): AI and targeting UI must evaluate shot legality and predicted outcome without triggering state mutation or RNG consumption

### Requirements

- Execute the four-step pipeline in strict Step 1 → 2 → 3 → 4 order; a terminal result at any step halts remaining steps
- Terrain context (high-ground flag, forest axis blocking, cover bonus, push back-hex type) is pre-resolved by TurnOrchestrator and passed in request structs — CombatResolver holds no terrain reference
- Crew skill modifiers (Gunner Sniper, Destroyer, Killer; Driver Ace Instinct) and upgrade effects (APDS, Long Barrel, Ram, Fortress, Hunter) are pre-baked into `UnitCombatState` at battle start
- HP sub-zero sentinel convention (TR-combat-system-006): Disabled = HP exactly 0; Destroyed = HP exactly −1; no other negative values persisted
- Fire burn counter is owned by `CombatResolver`; `TurnOrchestrator` invokes `ProcessFireTick` per burning unit in Phase 4 step 1
- Ammo Detonation chains resolve recursively in nearest-first distance order with a visited-set guard (TR-combat-system-007)
- Full combat state is snapshot/restorable for save/load (ADR-0004), including hit-face history and burn counters

## Decision

`CombatResolver` — a `sealed` POCO class in `IronHex.Core` — owns all per-unit combat state (HP, tank state machine, status effects, ammo counts, per-battle hit-face history, burn counters) and exposes a synchronous interface that `TurnOrchestrator` calls at defined phase steps. It is constructed once per battle, injected with `GameConfig`, the shared `Pcg32` instance, `ISimulationEventBus`, and the pre-initialized `UnitCombatState[]` array. It is never a `GodotObject`.

Terrain context is **not injected** — it is computed by `TurnOrchestrator` (which already holds the terrain system reference per ADR-0006) and passed inline in request structs. This keeps `CombatResolver` free of external dependencies beyond `GameConfig` and the bus, maximising testability.

### 1. Unit Combat State

Each unit's combat state is held in a `UnitCombatState` record owned by `CombatResolver`. Effective stats (baked-in from tank class + upgrades at battle setup) live alongside runtime state:

```csharp
namespace IronHex.Core;

/// <summary>Per-unit combat state. Initialised at battle start from GameConfig + unit definitions.</summary>
public sealed class UnitCombatState
{
    // === Runtime state (mutated during battle) ===
    public int Hp { get; internal set; }               // current HP; -1 = Destroyed, 0 = Disabled, >0 = Active
    public TankState State { get; internal set; }       // Active | Disabled | Destroyed

    // Status effects — duration in turns remaining (0 = not active).
    // Permanent effects (TrackDamaged, GunDamaged) use bool flags, not counters.
    public int ConcussionTurns   { get; internal set; }
    public int SuppressionTurns  { get; internal set; }
    public int DisorientedTurns  { get; internal set; }
    public int StunnedTurns      { get; internal set; }
    public int TurretLockedTurns { get; internal set; }
    public bool TrackDamaged     { get; internal set; }  // permanent; repair via Garage
    public bool GunDamaged       { get; internal set; }  // permanent; repair via Garage

    // Fire status
    public bool IsOnFire    { get; internal set; }
    public int  BurnCounter { get; internal set; }  // 1-3; 0 = not burning

    // Ammo
    public int AmmoAp   { get; internal set; }
    public int AmmoHe   { get; internal set; }
    public int AmmoHeat { get; internal set; }

    // Per-battle hit-face log (for "second hit on same face" crit trigger)
    public FaceHitRecord HitFaces { get; internal set; }  // bitfield: Front | SideLeft | SideRight | Rear

    // Per-face breach state (for −1 effective ArmorRank on a penetrated face; GATE-ONLY).
    // Single-writer: CombatResolver, written AFTER the Step 2 ricochet gate, BEFORE damage.
    // No stacking (one breach bit per face). Persists to campaign save (ADR-0004 campaign scope).
    public FaceHitRecord BreachedFacesMask { get; internal set; }  // bitfield: Front | SideLeft | SideRight | Rear

    // Driver Ace Instinct (once-per-battle push escape)
    public bool AceInstinctAvailable { get; internal set; }

    // === Effective stats (baked from GameConfig + unit definition + upgrades at battle setup) ===
    // Set at construction; never mutated during battle.
    public int HpMax               { get; init; }
    public int ArmorFront          { get; init; }
    public int ArmorSide           { get; init; }
    public int ArmorRear           { get; init; }
    public int PenBaseAp           { get; init; }   // includes APDS / Long Barrel modifier
    public int PenBaseHeat         { get; init; }   // fixed 7 by default
    public int GunRank             { get; init; }   // canonical rank-margin gate input (Formula 4.2a). Light 1, Medium 2, Heavy 3.
    public int ArmorRank           { get; init; }   // canonical rank-margin gate input. SINGLE per-class value (NOT per-zone). Light 1, Medium 2, Heavy 3.
    public int DamageBaseAp        { get; init; }
    public int DamageBaseHe        { get; init; }
    public int DamageBaseHeat      { get; init; }
    public int WeightBase          { get; init; }   // 1=Light, 2=Med, 3=Heavy
    public bool HasRamUpgrade      { get; init; }   // can push equal-weight targets
    public bool HasHunterUpgrade   { get; init; }   // enables crit-row selection (rows 1-5)
    public bool HasGunnerSniper    { get; init; }   // side hit -> rear-face crit trigger
    public bool HasGunnerDestroyer { get; init; }   // HE destroys walls
    public bool HasGunnerKiller    { get; init; }   // detonation splash radius +1
    public TankClass Class         { get; init; }   // Light | Medium | Spg | Heavy
    public int OverkillThreshold   { get; init; }   // per-class; from GameConfig
}

public enum TankState  { Active, Disabled, Destroyed }
public enum TankClass  { Light, Medium, Spg, Heavy }

[Flags]
public enum FaceHitRecord
{
    None      = 0,
    Front     = 1,
    SideLeft  = 2,
    SideRight = 4,
    Rear      = 8
}
```

### 2. Public Interface

`TurnOrchestrator` holds a `CombatResolver` reference and calls the following methods:

```csharp
public sealed class CombatResolver
{
    /// <summary>
    /// Constructed once per battle. unitStates is the resolver's owned state array.
    /// The Pcg32 instance MUST be the same shared instance used by TurnOrchestrator —
    /// there is exactly one RNG stream per battle (ADR-0002).
    /// </summary>
    public CombatResolver(
        GameConfig config,
        ISimulationEventBus bus,
        IReadOnlyBoardQuery board,   // for Ammo Detonation adjacency only
        UnitCombatState[] unitStates);

    // ── Phase 2 / Phase 3 (direct fire and reaction shots) ──────────────

    /// <summary>
    /// Resolve a direct-fire or reaction shot. Mutates unitStates in place.
    /// Raises: ShotFiredEvent, ShotPenetratedEvent, ShotRicochetedEvent,
    /// CritRolledEvent, UnitStateChangedEvent, AmmoDetonationEvent,
    /// StatusEffectAppliedEvent, AmmoUsedEvent (where applicable).
    /// </summary>
    public ShotResult ResolveShot(in ShotRequest request, Pcg32 rng);

    /// <summary>
    /// Resolve a push action. Mutates unitStates in place.
    /// Raises: PushResolvedEvent, UnitStateChangedEvent, StatusEffectAppliedEvent,
    /// PushRecoilDamageEvent (wall pin).
    /// </summary>
    public PushResult ResolvePush(in PushRequest request, Pcg32 rng);

    // ── Phase 4, Step 1 — fire ticks ───────────────────────────────────

    /// <summary>
    /// Apply one fire-status HP tick to a burning unit. Advances burn counter.
    /// Triggers Ammo Detonation if BurnCounter reaches 3.
    /// Raises: FireTickEvent, AmmoDetonationEvent, UnitStateChangedEvent (where applicable).
    /// </summary>
    public FireTickResult ProcessFireTick(int unitId, Pcg32 rng);

    // ── Phase 4, Step 3 — status decrements ────────────────────────────

    /// <summary>
    /// Decrement all temporary status effect durations by one turn. Clears effects at 0.
    /// Does NOT decrement TrackDamaged / GunDamaged (permanent until Garage repair).
    /// Does NOT advance BurnCounter (advanced only by ProcessFireTick).
    /// Raises: StatusEffectClearedEvent per cleared effect.
    /// </summary>
    public void DecrementStatusEffects();

    // ── Side-effect-free preview (AI, targeting UI) ────────────────────

    /// <summary>
    /// Check shot legality without mutating state or consuming RNG.
    /// Used by TurnOrchestrator.TrySubmitAction preview and AI (ADR-0008).
    /// </summary>
    public bool IsShotLegal(in ShotRequest request);

    /// <summary>
    /// Predict shot outcome without mutating state or consuming RNG.
    /// Returns deterministic results (penetration, crit eligibility, possible crit effects).
    /// Used by AI (ADR-0008) and the targeting UI hover panel (TR-combat-system-016).
    /// </summary>
    public ShotPrediction PredictShot(in ShotRequest request);

    // ── Read-only accessors ─────────────────────────────────────────────

    public TankState GetUnitState(int unitId);
    public int       GetUnitHp(int unitId);
    public bool      HasStatusEffect(int unitId, StatusEffect effect);
    public int       GetAmmoCount(int unitId, AmmoType ammo);
    public bool      IsUnitSuppressed(int unitId);   // convenience — Suppression blocks Ambush

    // ── Save/Load (ADR-0004) ────────────────────────────────────────────

    /// <summary>
    /// Capture all mutable UnitCombatState fields by value for serialization.
    /// Includes BreachedFacesMask, which persists to the campaign save (ADR-0004
    /// campaign scope) so breached faces carry across battles. A garage repair hook
    /// to clear breach bits is RESERVED but DEFERRED.
    /// Effective stats (init-only fields) are NOT captured — they are re-derived
    /// from GameConfig at battle restore time.
    /// </summary>
    public CombatSnapshot CaptureState();
    public void RestoreState(in CombatSnapshot snapshot);
}
```

### 3. Request and Result Types

```csharp
// ── Shot ─────────────────────────────────────────────────────────────────

public readonly record struct ShotRequest(
    int      FiringUnitId,
    int      TargetUnitId,
    HexCoord FiringHex,
    HexCoord TargetHex,
    int      FireAxis,              // 0-5 hex axis index; used to derive ArmorZone on target
    AmmoType Ammo,
    // Terrain context pre-resolved by TurnOrchestrator (no terrain reference inside resolver)
    bool     FiringFromHighGround,  // Hill hex flag (crit trigger)
    bool     AxisBlockedByForest,   // if true, shot is illegal (Step 1 terminal)
    int      TargetCoverBonus,      // +N added to effective armor value at target hex
    // Adjacency for Suppression (Heavy shots only; may be empty for other classes)
    int[]    AdjacentEnemyUnitIds,
    // Hunter crit selection (only valid if unit.HasHunterUpgrade and crit triggers)
    bool     UseHunterSelection,
    int      HunterSelectedRow);    // 1-5; ignored if UseHunterSelection = false

public enum AmmoType { Ap, He, Heat }

public readonly record struct ShotResult(
    ShotTerminalStep TerminalStep,
    ArmorZone        StruckZone,
    int              EffectivePenetration,
    bool             Penetrates,
    int              TargetHpBefore,
    int              TargetHpAfter,
    TankState        TargetNewState,
    bool             IsOverkill,
    bool             CritRolled,
    int              CritRawRoll,       // 0 if no crit
    int              CritModifiedRoll,
    CritEffect       CritEffect,
    // Non-null when AP ricocheted and a second target was found on the reflection axis
    ShotResult?      RicochetResult);

public enum ShotTerminalStep { AxisIllegal, BlockedByForest, Ricocheted, BlockedByArmor, Penetrated }
public enum ArmorZone         { Front, SideLeft, SideRight, Rear }
public enum CritEffect        { None, Stunned, TrackDamaged, TurretLocked, Fire, GunDamaged, AmmoDetonation }
public enum StatusEffect      { Concussion, Suppression, Disoriented, Stunned, TrackDamaged, TurretLocked, Fire, GunDamaged }

public readonly record struct ShotPrediction(
    bool       IsLegal,
    ArmorZone  StruckZone,
    int        EffectivePenetration,
    bool       WillPenetrate,
    bool       CritTriggerActive,
    bool       IsGuaranteedFire,         // HEAT on side/rear — no D6 needed
    CritEffect[] PossibleCritEffects);   // non-empty when CritTriggerActive

// ── Push ─────────────────────────────────────────────────────────────────

public readonly record struct PushRequest(
    int         PusherUnitId,
    int         TargetUnitId,
    HexCoord    TargetHex,
    HexCoord    BackHex,
    BackHexType BackHexType,
    // Weight modifiers (pre-computed by TurnOrchestrator)
    bool  IsChargePush,          // +1 effective pusher weight
    bool  PusherHasTerrainAdv,   // +1 effective pusher weight (Hill hex)
    // TargetHasReactionAP REMOVED — Reaction AP was removed 2026-07-12 and AP itself 2026-07-30;
    // there is no reserve to detect. Push now BREAKS a target's Ambush on displacement (combat §3.6).
    bool  TargetInTrench,        // +1 effective target weight (passive)
    bool  TargetUsedInstinct,    // push resolves as escaped (free 1-hex shift)
    int   RecursionDepth);       // 0 for first-level push; guard at depth 8

public enum BackHexType
{
    Free, Wall, LighterTank, EqualOrHeavierTank,
    Cliff, DeepWater, AntiTankDitch, Minefield, BurningHex
}

public readonly record struct PushResult(
    PushOutcome Outcome,
    int[]       DisplacedUnitIds,    // units moved (includes chain-push targets)
    bool        PusherTookRecoil,
    int         PusherHpAfter,
    int         TargetHpAfter,
    PushResult? ChainResult);        // non-null if chain-push resolved on a downstream target

public enum PushOutcome
{
    Escaped, Displaced, PinnedByWall, PinnedByTank,
    DestroyedByTerrain, Stalled, MineTrigger
}

// ── Fire Tick ─────────────────────────────────────────────────────────────

public readonly record struct FireTickResult(
    int    UnitId,
    int    BurnTurn,                        // 1, 2, or 3 at the moment of this tick
    int    HpAfterTick,
    bool   AutoDetonationTriggered,         // true when BurnTurn == 3
    AmmoDetonationResult? Detonation);

public readonly record struct AmmoDetonationResult(
    int      OriginUnitId,
    HexCoord OriginHex,
    int[]    SplashDamagedUnitIds,
    int[]    ChainDetonationUnitIds);       // nearest-first resolution order
```

### 4. Four-Step Shot Resolution Pipeline (authoritative)

`ResolveShot` executes strictly in sequence. Each step may produce a terminal result that halts subsequent steps. The `Pcg32` draw is consumed **only in Step 4** — never earlier.

```
Step 1 — Axis Check
  a. If AxisBlockedByForest → TerminalStep.BlockedByForest (illegal).
  b. Derive ArmorZone from (FireAxis vs TargetFacing) using HexCoord axis math.
  c. Effective armor = armor_for_zone + TargetCoverBonus.
  d. If HasGunnerSniper && zone is SideLeft or SideRight → override crit-eval zone to Rear.
     (Armor check still uses the actual struck zone value — only the crit-trigger zone changes.)
  e. Record this face in HitFaces bitfield for the target (used by Step 4 "second hit" trigger).
  f. Decrement ammo count; raise AmmoUsedEvent.

Step 2 — Ricochet Check (AP only; HE and HEAT skip to Step 3)
  a. Compute angle of incidence from FireAxis vs. struck face (perpendicular / glancing / acute).
  b. Perpendicular (0°): proceed to Step 3 with pen_effective = PenBaseAp.
  c. Glancing (~45°):   proceed to Step 3 with
       pen_effective = floor(PenBaseAp * (1 - config.RicochetPenalty))   // default 0.40
  d. Acute (>60°): ricochet — NO damage to this tank.
     Compute reflection axis via HexCoord face-reflection.
     Return ShotResult(TerminalStep.Ricocheted, reflectionAxis).
     Raise ShotRicochetedEvent(originHex, reflectionAxis).
     TurnOrchestrator is responsible for re-invoking ResolveShot on the reflection axis
     if any target occupies it (CombatResolver does not recurse the board; see §8 below).

Step 3 — Penetration Check
  a. If GunDamaged: pen_effective -= config.GunDamagedPenaltyAp  (AP only; HEAT unaffected)
  b. CANONICAL GATE (rank-margin, GDD Formula 4.2a):
       faceTierBonus       = (struckZone == Front) ? -1 : (struckZone == Rear ? 1 : 0)
       armorRank_effective = ArmorRank - (BreachedFacesMask has this face ? 1 : 0)  // GATE-ONLY breach adjustment
       rank_margin         = gun_rank + faceTierBonus - armorRank_effective
       penetrates          = (rank_margin >= 0)          // integer; margin 0 penetrates (TR-014)
                                                         // rank_margin < 0 → ricochet (terminal, 0 damage)
     The faceTierBonus term is REQUIRED (front=−1 / side=0 / rear=+1) — AP only. The breach
     adjustment subtracts 1 from the effective ArmorRank when this face is
     already in BreachedFacesMask — GATE-ONLY (the overmatch band in §3b uses
     the BASE ArmorRank, never the breached value). No stacking: one breach
     bit per face. (Light 1/1; Medium 2/2; Heavy 3/3. A Light vs an intact Heavy
     ricochets off every face; only a pre-breached Heavy rear opens for it.)
     The raw pen_effective >= effective_armor comparison (GDD Formula 4.2 / 4.1)
     is retained for ricochet/glancing-angle geometry ONLY and is NOT the
     penetration decision — it feeds the rank-margin gate.
  c. If NOT penetrates (rank_margin < 0):
     Raise ShotFiredEvent(TerminalStep.BlockedByArmor).
     Return TerminalStep.BlockedByArmor.            // ricochet — terminal, 0 damage
  d. If penetrates (rank_margin >= 0):
     // BreachedFacesMask single-writer (CombatResolver) — written AFTER the Step 2
     // ricochet gate and the Step 3 penetration gate, BEFORE damage is applied.
     BreachedFacesMask |= faceBit(struckZone)        // mark this face breached (no stacking)

     // §3b — Overmatch band (GDD Formula 4.2b). Uses BASE ArmorRank (NOT the breached value).
     overmatch_input = gun_rank + faceTierBonus - ArmorRank     // BASE rank, per CONSTRAINT
     overmatch_bonus = OvermatchBonus(overmatch_input)          // <=0 → +0; 1 → +1; >=2 → +2 (HARD CAP +2)
     damage_applied  = damage_base + overmatch_bonus

     hp_new          = hp_current - damage_applied
     excess_damage   = damage_applied - hp_current   (only if hp_new < 0)
     overkill        = hp_new < 0 && (excess_damage >= OverkillThreshold)
     // HP sentinel normalization (TR-combat-system-006)
     // HP=0 → Disabled (capturable); HP=−1 → Destroyed (overkill met / Ammo Detonation /
     // finishing shot / environmental). Disabled is committed AFTER Step 4; an Ammo
     // Detonation crit on a same-shot-Disabled target supersedes → Destroyed (see Step 4).
     if overkill:               set HP = -1, transition to Destroyed
     else if hp_new <= 0:       set HP =  0, transition to Disabled
     else:                      set HP = hp_new
     Raise UnitStateChangedEvent.
     // HE on-hit effects (always; no D6)
     if Ammo == He:  apply Concussion; raise StatusEffectAppliedEvent.
     // HEAT guaranteed Fire on side/rear (no D6)
     if Ammo == Heat && struckZone is SideLeft/SideRight/Rear:
         apply Fire status (BurnCounter = 1, or reset to 1 if already burning).
         raise StatusEffectAppliedEvent.
     // Heavy Suppression: apply to all adjacent enemy units
     if unit.Class == Heavy:
         foreach id in AdjacentEnemyUnitIds: apply Suppression; raise StatusEffectAppliedEvent.

Step 4 — Overkill & Ammo Detonation (deterministic; no roll; CD-COMBAT-NO-CRIT)
  // There is NO crit roll and NO RNG. The only special outcome is a deterministic Ammo Detonation,
  // keyed entirely off the overkill computed in Step 3.
  detonates = overkill (from Step 3)  &&  target rack is non-empty (ap+he+heat > 0; see §3.10)
  if detonates:
     invoke ResolveAmmoDetonation(targetUnitId)    [internal method; see §6 — deterministic, no rng draw]
  // An overkill on an EMPTY rack stays the ordinary Destroyed already set in Step 3 (cold wreck, no splash/chain).
  // A Disabled result (HP=0 / sub-threshold) is committed as-is and NEVER detonates (capture preserved).
  // Deterministic on-hit statuses were already applied in Step 3 (HE→Concussion; HEAT side/rear→Fire;
  // Heavy→Suppression). No status is rolled.
```

### 5. Push Resolution Pipeline

`ResolvePush` evaluates the push precondition, resolves the back-hex outcome, and chains recursively. `TurnOrchestrator` passes the pre-computed `BackHexType` — `CombatResolver` does not query the board for pushes.

```
Weight check:
  pusher_w = WeightBase
             + (IsChargePush        ? 1 : 0)
             + (PusherHasTerrainAdv ? 1 : 0)
  target_w = WeightBase
             + (TargetHasReactionAP ? 1 : 0)
             + (TargetInTrench      ? 1 : 0)
  HasRamUpgrade: pusher can always push equal-weight targets (pusher_w >= target_w)
  TargetUsedInstinct: immediate escape — no weight check; Instinct flag spent.

Precondition gate (caller must enforce, but resolver validates):
  (pusher_w - target_w) >= 1  OR  (HasRamUpgrade && pusher_w >= target_w)

Recursion guard: RecursionDepth >= 8 → throw InvalidOperationException
  (indicates a map cycle; a design error, not a runtime game state)

BackHexType resolution:
  Free:              Target displaced; apply Disoriented (1 turn).
  Wall:              Target: 2 damage; pusher: -1 HP recoil; neither moves. (No crit — CD-COMBAT-NO-CRIT.)
  LighterTank(id):   Chain-push: call ResolvePush(pusher=target, target=id,
                       RecursionDepth+1, ...). Resolve terminal result before returning.
  EqualOrHeavierTank: Front tank: 2 damage; neither moves.
  Cliff/DeepWater:   Target: HP = -1, Destroyed. Raise UnitStateChangedEvent.
  AntiTankDitch:     Target stuck for 2 turns (Stuck status effect).
  Minefield:         Raise MineTriggerEvent; mine resolution owned by Terrain (future ADR).
  BurningHex:        Apply Fire to target (BurnCounter = 1, or reset to 1 if already burning).
```

### 6. Fire Status Tick and Ammo Detonation

`ProcessFireTick` is called by `TurnOrchestrator` once per burning unit in Phase 4 Step 1:

```
ProcessFireTick(unitId, rng):
  1. BurnCounter++
  2. hp -= config.FireHpTickPerTurn  (default 1; integer)
  3. Normalize HP per sentinel convention; raise UnitStateChangedEvent if state changes.
  4. Raise FireTickEvent(unitId, BurnCounter, HpAfterTick, autoDetonation).
  5. If BurnCounter == 3: invoke ResolveAmmoDetonation(unitId, rng).

ResolveAmmoDetonation(unitId):     [internal; called from Step 4 overkill-detonation and ProcessFireTick; deterministic, no rng]
  1. Set HP = -1, TankState.Destroyed.
     Raise HexClearedEvent (hex becomes Empty; no wreckage on Ammo Detonation).
  2. splashTargets = board.GetUnitsAtAdjacentHexes(unit.Hex)
                     expanded by 1 if HasGunnerKiller on origin unit.
     (IReadOnlyBoardQuery: the one board-query call in the resolver.)
  3. foreach target in splashTargets:
       Apply config.AmmoDetonationSplashDamage to target HP (no armor check).
       Normalize HP; raise UnitStateChangedEvent if state changes.
       if (splash_damage - target_hp_before >= target.OverkillThreshold): add to chainList.
  4. Sort chainList by hex distance from origin (nearest first). Maintain visited Set<int>.
  5. foreach chainTarget in chainList (skip if already in visited):
       visited.Add(chainTarget); recurse ResolveAmmoDetonation(chainTarget, rng).
  6. Raise AmmoDetonationEvent(originUnitId, originHex, splashDamagedUnitIds, chainDetonationUnitIds).
```

### 7. Event Catalog Extension

This ADR adds **11 combat events** to the `ISimulationEventBus` catalog (ADR-0003, §4) and **supersedes 4 combat events** from ADR-0003's original draft. Net result: 10 base events remain from ADR-0003 unchanged; 4 original combat events are replaced; 11 new events added — **total combat-era catalog = 21** (before the AI/terrain/campaign additions in ADR-0008/0009/0010 bring the full catalog to 28).

**Superseded ADR-0003 events** (do not implement; use the replacements in this table):

| Superseded (ADR-0003 draft) | Replacement (this ADR) | Reason |
|---|---|---|
| `ShotFiredEvent(AttackerId, TargetId, AttackerPos, TargetPos)` | `ShotFiredEvent(firer, target, axis, ammo, terminalStep)` | Richer payload required for renderer; name collision with incompatible type |
| `ShotResolvedEvent(...)` | `ShotPenetratedEvent(...)` | Renamed for precision; covers only successful penetration |
| `CritAppliedEvent(TargetId, CritRow, CritEffect)` + old `CritEffect` enum | `CritRolledEvent(...)` + new `CritEffect` enum | Renamed for precision; `CritEffect` enum values corrected for game model |
| `UnitStatusChangedEvent(UnitId, AddedFlags, RemovedFlags)` + `UnitStatusFlags` | `StatusEffectAppliedEvent` + `StatusEffectClearedEvent` | Per-effect + duration model replaces flag-diff model |

| Event | Key Payload Fields | Raised By |
|-------|--------------------|-----------|
| `ShotFiredEvent` | firer, target, axis, ammo, terminalStep | `ResolveShot` |
| `ShotPenetratedEvent` | firer, target, struckZone, damage, hpBefore, hpAfter | `ResolveShot` |
| `ShotRicochetedEvent` | originHex, reflectionAxis | `ResolveShot` |
| `CritRolledEvent` | target, rawRoll, modifiedRoll, critEffect | `ResolveShot` |
| `UnitStateChangedEvent` | unitId, oldState, newState, oldHp, newHp | `ResolveShot`, `ResolvePush`, `ProcessFireTick` |
| `AmmoDetonationEvent` | originUnitId, originHex, splashDamagedUnitIds, chainDetonationUnitIds | `ResolveAmmoDetonation` |
| `StatusEffectAppliedEvent` | unitId, effect, durationTurns (0 = permanent) | `ResolveShot`, `ResolvePush`, `ProcessFireTick` |
| `StatusEffectClearedEvent` | unitId, effect | `DecrementStatusEffects` |
| `FireTickEvent` | unitId, burnTurn, hpAfterTick, autoDetonationTriggered | `ProcessFireTick` |
| `PushResolvedEvent` | pusherUnitId, targetUnitId, outcome, displacedUnitIds | `ResolvePush` |
| `AmmoUsedEvent` | unitId, ammoType, remainingCount | `ResolveShot` |

### 8. Ricochet Re-Invocation Protocol

`CombatResolver` returns `TerminalStep.Ricocheted` without recursing the reflection axis. `TurnOrchestrator` must:

1. Receive `ShotResult` with `TerminalStep == Ricocheted`.
2. Query the board for any unit on the reflection axis (using the terrain/board reference it already holds).
3. If a target unit exists: construct a new `ShotRequest` with the reflection axis, the new target, `FiringFromHighGround = false` (reflection does not inherit high-ground), and `TargetCoverBonus` derived from the new target's hex. Then call `ResolveShot` again.
4. If no target exists: the round is lost with no further effect.

This protocol keeps `CombatResolver` free of board-state queries for the common case. Only Ammo Detonation adjacency (§6) requires the `IReadOnlyBoardQuery` injection.

### Architecture Diagram

```
Presentation (IronHex.Presentation — Godot)
  BattleRenderer, HudRenderer ──subscribes──► ISimulationEventBus (ADR-0003)
══════════════════ DETERMINISM BOUNDARY ══════════════════════════════════════
  IronHex.Core
  ┌──────────────────────────────────────────────────────────────────────────┐
  │  TurnOrchestrator (sealed POCO, ADR-0006)                                 │
  │   Phase 2: TrySubmitAction(Shoot) → CombatResolver.ResolveShot(...)       │
  │            TrySubmitAction(Push)  → CombatResolver.ResolvePush(...)       │
  │            on Ricocheted: re-query board, re-invoke ResolveShot (§8)      │
  │   Phase 3: reaction fire          → CombatResolver.ResolveShot(...)       │
  │   Phase 4 Step 1: per burning unit→ CombatResolver.ProcessFireTick(...)   │
  │   Phase 4 Step 3:                 → CombatResolver.DecrementStatusEffects │
  │   [pre-queries Terrain for context before each call; passes inline]       │
  └──────────────────────────────────────────────────────────────────────────┘
                                │ calls (synchronous; terrain pre-resolved)
                                ▼
  ┌──────────────────────────────────────────────────────────────────────────┐
  │  CombatResolver (sealed POCO)                                             │
  │  ┌─ ResolveShot ─────────────────────────────────────────────────────┐   │
  │  │  S1: Axis Check (HexCoord) → ArmorZone, effective armor           │   │
  │  │  S2: Ricochet Check (AP)   → full/glancing/ricochet               │   │
  │  │  S3: Penetration Check    → damage, HP, Overkill, TankState       │   │
  │  │  S4: Overkill & Detonation (deterministic, no RNG) → Destroy/Disable │   │
  │  └───────────────────────────────────────────────────────────────────┘   │
  │  ┌─ ResolvePush ─────────────────────────────────────────────────────┐   │
  │  │  Weight check → BackHexType branch → chain recurse (max depth 8)  │   │
  │  └───────────────────────────────────────────────────────────────────┘   │
  │  ┌─ ProcessFireTick / DecrementStatusEffects ─────────────────────────┐  │
  │  │  HP tick, BurnCounter++, auto-detonation Turn 3, status decr       │  │
  │  └────────────────────────────────────────────────────────────────────┘  │
  │  owns: UnitCombatState[] (HP, state, status, ammo, hit-face log)         │
  │  reads: IReadOnlyBoardQuery (adjacency for Ammo Detonation only)         │
  │  raises: 11 combat events via ISimulationEventBus                        │
  └──────────────────────────────────────────────────────────────────────────┘
  IronHex.Foundation: HexCoord, Pcg32, ISimulationEventBus, IReadOnlyBoardQuery,
                      CombatSnapshot, ShotRequest/Result, PushRequest/Result, FireTickResult
```

## Alternatives Considered

### Alternative 1: `CombatResolver` sealed POCO class *(chosen)*

- **Description**: Single class owns all combat state and exposes a synchronous entry-point interface.
- **Pros**: Consistent with TurnOrchestrator pattern (ADR-0006); clear state ownership; headlessly testable via `dotnet test`; `PredictShot` shares the same algorithms as `ResolveShot` without code duplication; `CaptureState()`/`RestoreState()` straightforward.
- **Cons**: `IReadOnlyBoardQuery` injection needed for detonation adjacency — one narrow external dependency.
- **Rejection Reason**: Not rejected — this is the decision.

### Alternative 2: Stateless Pure-Function `CombatResolver`

- **Description**: All unit state lives in `BattleState` passed by `ref` at each call; `CombatResolver` has no per-instance fields — only static algorithms.
- **Pros**: No hidden state; no constructor injection beyond method parameters.
- **Cons**: Per-battle hit-face history, burn counters, and effective stats (baked from upgrades) must move to `BattleState`, making it a catch-all blob. `UnitCombatState` initialization becomes the caller's responsibility. Save/restore requires capturing the entire `BattleState` on every save rather than a focused `CombatSnapshot`. No `CaptureState()` method.
- **Rejection Reason**: Combat state has a natural and well-scoped home in a dedicated class. The POCO boundary (ADR-0002) achieves headless testability without requiring static/stateless design.

### Alternative 3: Split Pipeline Stages

- **Description**: Separate `AxisChecker`, `RicochetEvaluator`, `PenetrationCalculator`, `CritRoller`, `PushResolver` classes composed by a `ShotPipeline` orchestrator.
- **Pros**: Each stage independently unit-testable and open for extension.
- **Cons**: Five additional classes + an orchestrator for a four-step pipeline with no runtime stage-swap requirement; all stages still need access to `UnitCombatState`; adds indirection without clarity.
- **Rejection Reason**: Over-engineering for a fixed four-step pipeline. Named private methods within a single class achieve the same testability (via `[InternalsVisibleTo]` test assembly) and readability.

## Consequences

### Positive

- The four-step pipeline, push resolution, fire ticks, and status decrements are all single-sourced, called from defined phase-step entry points in TurnOrchestrator, and headlessly testable
- `IsShotLegal` + `PredictShot` give AI (ADR-0008) and targeting UI a clean preview path with zero code duplication — same algorithms, no side effects
- State ownership is unambiguous: only `CombatResolver` writes HP, status effects, ammo counts, and hit-face history — no scattered writes from multiple systems
- The shot pipeline consumes NO Pcg32 draws (CD-COMBAT-NO-CRIT) — combat is fully deterministic, so save/load replay is trivially bit-identical

### Negative

- **Requires extending ADR-0005's `GameConfig`** with a `CombatConfig` section — pen values, armor values, overkill thresholds, crit modifier table, fire tick params, push weights, HE fire-threshold values. Follow-up edit to ADR-0005 required before either ADR reaches Accepted.
- **`IReadOnlyBoardQuery` dependency**: Ammo Detonation adjacency cannot be pre-resolved in a request struct. This interface must be defined in `IronHex.Foundation` (no Godot types).
- **Ricochet re-invocation**: `CombatResolver` returns `Ricocheted` without recursing — `TurnOrchestrator` must handle the re-invocation (§8). Requires a clear protocol in TurnOrchestrator's `TrySubmitAction` handling to prevent accidental omission.

### Risks

- **Ricochet chain not re-invoked by TurnOrchestrator**: The orchestrator could return `ActionResult.Accepted` without following up on a `Ricocheted` result. *Mitigation*: `ShotResult.TerminalStep == Ricocheted` unambiguously signals continuation. Integration test asserts that a ricochet followed by a valid reflection-axis target produces two `ShotFiredEvent` raises within a single `TrySubmitAction` call.
- **`PredictShot` accidentally consuming Pcg32**: A future edit adds an RNG call to `PredictShot`. *Mitigation*: `PredictShot` takes no `Pcg32` parameter by design — a future edit that needs RNG would not compile without explicitly adding the parameter. Unit test asserts Pcg32 state is unchanged after N `PredictShot` calls.
- **Stray Godot reference**: A `using Godot;` in a Combat file would silently allow Godot calls. *Mitigation*: CI grep checks all `src/Core/` files (ADR-0001/0002 pattern).
- **Chain-push infinite recursion**: A cyclical map layout (push A → B → A) would recurse forever. *Mitigation*: `RecursionDepth` guard at 8; beyond this throws `InvalidOperationException` (map design error, not a valid game state).
- **`GunDamaged` penalty applied multiple times**: Each `ResolveShot` call applies the penalty at Step 3 entry against `pen_effective` (a local variable). `PenBaseAp` in `UnitCombatState` is never mutated. *Mitigation*: `PenBaseAp` is `init`-only; no setter exists for it; the penalty is per-shot, not cumulative.
- **`CombatSnapshot` reference aliasing**: If `CaptureState()` stores a reference to the live `UnitCombatState[]` rather than cloning each record's runtime fields, `RestoreState` would operate on already-mutated data and replay would be broken. *Mitigation*: `CombatSnapshot` stores a `UnitCombatStateCapture[]` value-type array (plain struct per unit) — covered by save/restore replay test.
- **Off-thread `IReadOnlyBoardQuery` call**: Godot 4.x does not allow `Node` property reads off the main thread. If a future change invokes `ProcessFireTick` from a background thread, any `IReadOnlyBoardQuery` implementation that reads Godot scene-tree state will crash. *Mitigation*: `CombatResolver` is documented as main-thread-only; `IReadOnlyBoardQuery` implementations must not access `Node` properties. Assert this in code review.

## GDD Requirements Addressed

| GDD System | TR-ID | Requirement | How This ADR Addresses It |
|------------|-------|-------------|--------------------------|
| `combat-system.md` | TR-combat-system-001 | Strict 4-step sequential pipeline; terminal short-circuits; deterministic | `ResolveShot` §4: Steps 1→2→3→4; early return on AxisIllegal / Blocked / Ricocheted |
| `combat-system.md` | TR-combat-system-002 | Six fixed fire axes; armor zone from relative direction; dead zones | §4 Step 1: HexCoord axis math → `ArmorZone`; illegal declarations rejected at Step 1 |
| `combat-system.md` | TR-combat-system-003 | Only randomness is D6 crit roll; RNG isolated, seedable, reproducible | §4 Step 4: one `rng.NextD6()` draw per shot, only on crit trigger, in the shared `Pcg32` stream |
| `combat-system.md` | TR-combat-system-004 | Three-state machine (Active/Disabled/Destroyed) with explicit transitions | `UnitCombatState.State`; HP normalized per Step 3; `UnitStateChangedEvent` on every transition |
| `combat-system.md` | TR-combat-system-005 | 0+ concurrent status effects; per-status duration; additive AP-penalty accumulation | `UnitCombatState` status fields; `DecrementStatusEffects` (Phase 4 Step 3); additive model per GDD §3.2 |
| `combat-system.md` | TR-combat-system-006 | HP sub-zero sentinel: Disabled=0, Destroyed=−1; no other negatives persisted | §4 Step 3 HP normalization enforced in `ResolveShot` and `ProcessFireTick`; `init`-only `HpMax` never written |
| `combat-system.md` | TR-combat-system-007 | Ammo Detonation recursive chain; nearest-first; visited-set guard | `ResolveAmmoDetonation` §6; chain list sorted by hex distance; `visited Set<int>` prevents double-detonation |
| `combat-system.md` | TR-combat-system-008 | Push via weight comparison; recursive chain; grid-logical | `ResolvePush` §5; weight formula with all modifiers; `BackHexType` enum covers all GDD back-hex cases |
| `combat-system.md` | TR-combat-system-009 | All combat values external; never hardcoded | `GameConfig.CombatConfig` provides all values; `hardcoded_gameplay_values` forbidden pattern enforced |
| `combat-system.md` | TR-combat-system-010 | Combat reads Tank Classes; one-directional dependency | Effective stats baked into `UnitCombatState` at setup; no runtime Tank Classes reference inside resolver |
| `combat-system.md` | TR-combat-system-011 | Combat owns Fire burn-counter; Turn invokes it; notifies Terrain on HE wall destruction | `ProcessFireTick` owns burn-counter (Phase 4 Step 1); `HexClearedEvent` + `WallDestroyedEvent` via bus |
| `combat-system.md` | TR-combat-system-012 | Per-shot crit eligibility; per-target per-face hit history; one D6 with additive modifier sum | §4 Step 4; `FaceHitRecord HitFaces` in `UnitCombatState`; all modifiers summed before single draw |
| `combat-system.md` | TR-combat-system-013 | Hunter upgrade: player selects crit row 1–5; bypasses D6 and all modifiers | `ShotRequest.UseHunterSelection` / `HunterSelectedRow`; Step 4 Hunter branch; rows 1–5 enforced |
| `combat-system.md` | TR-combat-system-014 | Integer-only math; equality penetrates (`margin >= 0`, `0 >= 0 = true`) | §4 Step 3: canonical rank-margin gate `gun_rank + faceTierBonus - armorRank_effective >= 0` (faceTierBonus front=−1/side=0/rear=+1, AP only; `< 0` ricochet); raw `pen >= armor` retained for ricochet/glancing geometry only; `floor()` in glancing penalty |
| `combat-system.md` | TR-combat-system-015 | Animation budgets (non-crit 1.5s, crit 2.5s, detonation 3.0s, push 1.5s); presentation decoupled | `CombatResolver` raises events; Presentation subscribes and animates independently; no timing in Core |
| `combat-system.md` | TR-combat-system-016 | Targeting UI preview: side-effect-free hover | `IsShotLegal` + `PredictShot` take no `Pcg32` parameter; never mutate `UnitCombatState` |
| `combat-system.md` | TR-combat-system-017 | Canonical rank-margin penetration gate (GunRank + faceTierBonus − ArmorRank ≥ 0, AP only); overmatch band (Formula 4.2b, +2 hard cap, BASE rank); per-face breach (−1 effective ArmorRank, gate-only); Formula 4.2/4.1 demoted to ricochet/glancing geometry | §4 Step 3 canonical gate + §3b overmatch band; single per-class `GunRank`/`ArmorRank` baked into `UnitCombatState`; `BreachedFacesMask` single-writer gate-only adjustment; raw comparison feeds geometry only |
| `combat-system.md` | TR-combat-system-018 | High-ground (Hill hex) is a retained crit-trigger; canonical trigger set is illustrative not exhaustive | §4 Step 4 `FiringFromHighGround` trigger kept; crew/upgrade flags may add triggers |
| `combat-system.md` | TR-combat-system-019 | Per-turn Max Move cap independent of AP (Light 3/Med 2/Heavy 1); Track Damaged −1 to cap | Movement cap enforced by TurnOrchestrator (ADR-0006) against baked class cap; resolver owns Track Damaged flag |

## Performance Implications

- **CPU**: Shot resolution is O(1) — four fixed steps, one optional Pcg32 draw. Push chains are O(chain_length) with a depth-8 cap. Phase 4 fire ticks are O(burning_units ≤ n). Status decrement is O(units × effects). All well within the 16.6 ms frame budget for 3–8 units.
- **Memory**: `UnitCombatState[]` for ≤ 8 units is a few hundred bytes. `CombatSnapshot` is a value-type copy allocated at save time only.
- **Load Time**: Zero — pure code, no asset loading.
- **Network**: Not applicable (single-player).

## Migration Plan

No existing code. Greenfield. Implementation order:

1. Add `CombatConfig` section to `GameConfig` (edit ADR-0005 + `game-config.json` + `ConfigLoader.Validate`): pen values, damage values, per-zone armor values, overkill thresholds, crit modifier table, fire-tick values, push weight table, status-effect AP penalties, HE fire-threshold values.
2. Define `IReadOnlyBoardQuery` in `IronHex.Foundation` — `GetUnitsAtAdjacentHexes(HexCoord hex, int[] unitIds)` and `GetAdjacentHexes(HexCoord hex)`.
3. Create `src/Foundation/Combat/` types: `ShotRequest`, `ShotResult`, `PushRequest`, `PushResult`, `FireTickResult`, `AmmoDetonationResult`, `ShotPrediction`, `CombatSnapshot`, all enums (`AmmoType`, `ArmorZone`, `CritEffect`, `BackHexType`, `StatusEffect`, `TankState`, `TankClass`, `FaceHitRecord`).
4. Create `src/Core/Combat/UnitCombatState.cs`.
5. Create `src/Core/Combat/CombatResolver.cs` — `ResolveShot`, `ResolvePush`, `ProcessFireTick`, `DecrementStatusEffects`, `ResolveAmmoDetonation` (private), `IsShotLegal`, `PredictShot`, `CaptureState`/`RestoreState`.
6. Add 11 new event types to `ISimulationEventBus` catalog (ADR-0003 additive extension — no breaking change).
7. Wire TurnOrchestrator (ADR-0006): inject `CombatResolver`; route `TrySubmitAction(Shoot/Push)` and Phase 4 calls; handle `TerminalStep.Ricocheted` re-invocation protocol (§8).
8. GdUnit4 headless tests: four-step pipeline per ammo type; AP ricochet and re-invocation; glancing penalty formula; overkill for all four classes; crit triggers (all conditions); Hunter selection; Ammo Detonation chain + visited-set; push all `BackHexType` cases; chain-push depth; fire tick + auto-detonation Turn 3; status decrement lifecycle; save/restore replay.

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| AP perpendicular, pen > armor | Penetrates; full damage; correct HP; `UnitStateChangedEvent` raised |
| AP glancing (~45°), Medium (pen 6) | `pen_effective = floor(6 * 0.60) = 3`; penetration check uses 3 |
| AP acute (>60°) — ricochet | `TerminalStep.Ricocheted`; no HP change; `ShotRicochetedEvent` raised; Pcg32 NOT consumed |
| HE hit — Concussion | Concussion applied regardless of penetration outcome; no D6 roll |
| HEAT side/rear penetration | `Fire` status applied; no D6; `StatusEffectAppliedEvent` raised |
| HEAT front penetration | D6 drawn with +1 modifier; `CritRolledEvent` raised |
| Crit trigger: rear face | D6 drawn exactly once; `CritRolledEvent` raised |
| Crit trigger: burning target (+2 mod) | `modifiedRoll = rawRoll + 2`; if ≥ 6 → `AmmoDetonation` |
| Hunter selection row 3 | `CritEffect.TurretLocked` applied; D6 not drawn; Pcg32 state unchanged |
| Overkill — Light (threshold 2), excess_damage ≥ 2 | `TankState.Destroyed`; HP = −1 |
| Not overkill — Heavy (threshold 4), excess_damage = 3 | `TankState.Disabled`; HP = 0 |
| Push — free back hex | Target displaced; Disoriented applied; `PushResolvedEvent` raised |
| Push — cliff | Target destroyed; HP = −1; `UnitStateChangedEvent` raised |
| Push — chain (A→B→wall) | B pinned: 2 damage + D6 crit; pusher A −1 HP recoil |
| Ammo Detonation — 2 adjacent units | Both receive splash damage; `AmmoDetonationEvent` raised |
| Ammo Detonation chain — visited set | Each unit detonates at most once per chain event |
| Fire tick BurnTurn 3 | `AutoDetonationTriggered = true`; detonation resolves; `AmmoDetonationEvent` raised |
| `PredictShot` — Pcg32 unchanged | Pcg32 state before == Pcg32 state after N calls |
| `RestoreState(CaptureState())` mid-battle | HP, status, ammo, hit-face, burn-counter all identical; replay bit-identical |
| `src/Core/Combat/` has no `using Godot;` | CI grep returns 0 matches |

## Related Decisions

- ADR-0001 — `HexCoord` for fire-axis geometry, armor zone derivation, push direction vectors
- ADR-0002 — synchronous pipeline, `Pcg32`, POCO boundary; `BattleState` aggregation pattern for snapshots
- ADR-0003 — `ISimulationEventBus`; 11 new combat events extend the catalog to 28 total (10 base + 11 combat + 3 terrain + 1 AI + 2 campaign — see §7 and ADR-0003)
- ADR-0004 — `CombatSnapshot` serialization via `System.Text.Json` source generation
- ADR-0005 — **must be extended with a `CombatConfig` section** before this ADR or ADR-0006 can reach Accepted
- ADR-0006 — `TurnOrchestrator` is the sole caller; ricochet re-invocation protocol defined in §8
- ADR-0008 (AI) — will use `IsShotLegal` + `PredictShot` for shot candidate evaluation (not yet written)
- `design/gdd/combat-system.md` — source rules; open question on HE AoE splash value (full `he_damage_base` vs. reduced) must be resolved before HE area-damage step is implemented
