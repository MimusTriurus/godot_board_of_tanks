# Iron Hex — Master Architecture

## Document Status

- Version: 1.0
- Last Updated: 2026-05-30
- Engine: Godot 4.6 · C# (.NET 8+)
- GDDs Covered: tank-classes, terrain, combat-system, turn-structure,
  garage-supply, upgrades-synergies, crew-system, campaign-operations, ai-system

> **IGOUGO MIGRATION (2026-07-10):** Iron Hex REMOVED the per-unit Initiative system in favor of
> parameterized side-based IGOUGO. `design/gdd/initiative.md` was DELETED; canonical turn-order rules
> now live in `design/gdd/turn-structure.md`. This master doc (v1.0) predates the change and is
> annotated inline where it still describes the old Initiative System; the "Initiative System" Core
> module and its per-round-recompute data flow no longer exist. Turn order is set inside
> `TurnOrchestrator` by the data-driven `first_mover` parameter {player_always(default)/attacker/alternating};
> Reaction Fire resolves after EACH side-phase (twice/round), tiebroken by class order (Light→Medium→Heavy)
> then ascending `deployment_index` — NOT initiative. The former initiative modifiers were re-homed:
> road → +1 Max Move; hill/downhill & forest → combat line-of-fire (combat-system.md §3.1);
> suppression → −1 MP (floor 0); Fighter Brotherhood +1 init → +1 MP; Tactician reorder →
> "Overwatch Redirect". The authoritative registries (docs/registry/architecture.yaml,
> control-manifest.md, tr-registry.yaml) reflect the migration.
- ADRs Referenced: (none yet — see Required ADRs)
- Technical Director Sign-Off: 2026-05-30 — APPROVED WITH CONDITIONS
  - ADR-0001 through ADR-0005 (Foundation) must reach Accepted before any source code
  - Visual Identity Anchor (QQ-01) must be authored before ADR-0010 is written
  - AI search-space spike (QQ-02) should be run before the Vertical Slice milestone
- Lead Programmer Feasibility: PENDING (Lean mode — will run at Pre-Production gate)

---

## Engine Knowledge Gap Summary

**Risk Level: HIGH** — Godot 4.6 is 3 versions beyond the LLM training cutoff (~4.3).
Reference docs verified 2026-05-30. See `docs/engine-reference/godot/` for full detail.

| Domain | Risk | Key Change | Implication for Iron Hex |
|--------|------|------------|--------------------------|
| Physics | HIGH | Jolt is now the default 3D physics backend (4.6) | Hex sim must be entirely pure C# — zero dependency on Godot physics. Physics only for input-picking collision shapes. |
| Rendering | HIGH | D3D12 default on Windows; glow before tonemapping (4.6) | Test rendering on both D3D12 and Vulkan. Threat overlays must be compatible with Compatibility renderer. |
| C# / .NET | HIGH | AnimationPlayer uses StringName (4.6); FileAccess.Store*() returns bool (4.4); .NET 8 minimum | Cache StringName constants. Check all FileAccess.Store* return values. |
| UI / Focus | MEDIUM | Dual-focus system: mouse/touch ≠ keyboard/gamepad (4.6) | Battle HUD and all UI must handle both focus modes — critical for PC+Mobile. |
| C# signals | HIGH | [Signal] delegates require partial class + EventHandler suffix | All node scripts with [Signal] must be `partial`; verified in best-practices.md. |

---

<!-- ============================================================ -->
<!-- SECTION 1: SYSTEM LAYER MAP                                  -->
<!-- ============================================================ -->

## System Layer Map

```
┌──────────────────────────────────────────────────────────────────────────┐
│  PRESENTATION LAYER                                                       │
│  • Battle HUD      — MP pips + action token, status icons (no queue†)    │
│  • Threat Ray Overlay  — axis rays, dead zones, armor-facing indicators  │
│  • Terrain Renderer    — 7 Foundation types × 13+ Cover state visuals   │
│  • Campaign UI         — inter-battle flow, garage screen, upgrade UI    │
│  • Intent Animation    — pre-action icon flash, "Why?" button, log       │
├──────────────────────────────────────────────────────────────────────────┤
│  FEATURE LAYER                                                            │
│  • Tank Class System    — stat blocks, Bastion passive, Suppression AoE │
│  • Garage & Supply      — pool, supply economy, trophies, loss log       │
│  • Crew System          — rank tracking, condition counters, injury      │
│  • Upgrades & Synergies — slot state, per-battle use counters, auras     │
│  • Campaign Operations  — operation/branch state machine, unlocks        │
│  • AI System            — 3-layer: personality → utility → goal FSM     │
├──────────────────────────────────────────────────────────────────────────┤
│  CORE LAYER                                                               │
│  • Turn Structure    — IGOUGO (first_mover), MP + action token, ambush   │
│  • Combat System        — 4-step shot pipeline (deterministic)           │
│  • Terrain System       — dual-layer hex state, dynamic terrain ticks   │
│  († Initiative System REMOVED 2026-07-10 — see IGOUGO migration note)   │
├──────────────────────────────────────────────────────────────────────────┤
│  FOUNDATION LAYER                                                         │
│  • Hex Grid             — cube coords, axis math, raycasting, adjacency │
│  • Deterministic RNG    — seeded D6 stream, ordered consumption, replay │
│  • Event Bus            — typed signal-based inter-system messages       │
│  • Save / Load          — campaign/battle state serialisation            │
│  • Scene Manager        — battle/meta scene loading, lifecycle           │
│  • Data Config          — JSON asset loader (all external values)        │
├──────────────────────────────────────────────────────────────────────────┤
│  PLATFORM LAYER                                                           │
│  Godot 4.6 · C# (.NET 8+) · Compatibility Renderer · Jolt 2D (passive) │
└──────────────────────────────────────────────────────────────────────────┘
```

**⚠️ HIGH RISK — Physics**: Jolt is the default backend in Godot 4.6. Iron Hex hex-sim
must be pure C# — Godot physics is permitted ONLY for input-picking collision shapes.
This boundary is enforced in ADR: Deterministic Simulation Core.

**⚠️ HIGH RISK — C# signals**: All `[Signal]` declarations require `partial class` + `EventHandler`
suffix (Godot 4.6 C# pattern). See `docs/engine-reference/godot/current-best-practices.md`.

---

<!-- ============================================================ -->
<!-- SECTION 2: MODULE OWNERSHIP                                  -->
<!-- (populated next phase)                                       -->
<!-- ============================================================ -->

## Module Ownership

**Architecture principle — determinism boundary**: Every module in the Foundation and Core
layers is a POCO library with **zero `Godot.*` references**. Only Save/Load, Scene Manager,
and Data Config (the I/O boundary) touch the engine. This makes the entire simulation
headless-unit-testable and immune to D3D12-default and Jolt-default changes in 4.6.

---

### FOUNDATION LAYER

#### Hex Grid
**Owns:** Cube-coordinate space (axial `(q,r,s)` with `q+r+s=0`); static map topology; 6 canonical direction vectors; deployment-zone cell sets.

**Exposes:**
```csharp
int Distance(HexCoord a, HexCoord b)
HexCoord Neighbor(HexCoord c, int axis)           // axis 0–5
int AxisBetween(HexCoord from, HexCoord to)        // fire-axis validation, armor-face lookup
IReadOnlyList<HexCoord> Line(HexCoord a, HexCoord b)  // LOS ray
int ReflectAxis(int incomingAxis, int surfaceAxis)    // ricochet reflection
IReadOnlyList<HexCoord> CellsBetween(HexCoord a, HexCoord b) // pass-through
bool InDeploymentZone(HexCoord c, int playerId)
bool IsValid(HexCoord c)
```
**Consumes:** Data Config (map cell set + deployment zones at load).
**Godot APIs:** **None — intentionally engine-free POCO.** Use a custom `readonly struct HexCoord`, not `Godot.Vector3I`.

---

#### Deterministic RNG
**Owns:** Single authoritative PRNG state (one seeded stream — no per-system streams); seed + draw counter.

**Exposes:**
```csharp
int RollD6()                          // the ONLY randomness primitive
int RollD6Sum(int count)
void Seed(ulong seed)
ulong CurrentState { get; }
void Restore(ulong state)              // Save/Load mid-stream restore
int DeterministicTiebreak(IReadOnlyList<int> tiedIds)
```
**Consumes:** Save/Load (seed + counter on restore only).
**Godot APIs:** **None.** ⚠️ Do NOT use `Godot.RandomNumberGenerator` — implement explicit algorithm (PCG/xoshiro) in pure C# for cross-platform/cross-version replay guarantee.

---

#### Event Bus
**Owns:** Subscription registry; synchronous deterministic dispatch ordering.

**Exposes:**
```csharp
void Publish<TEvent>(in TEvent e) where TEvent : struct
IDisposable Subscribe<TEvent>(Action<TEvent> handler)
// Key event structs: ShotResolved, RoundStarted, TerrainTicked, UnitDestroyed, etc.
```
**Consumes:** Nothing.
**Godot APIs:** **None.** ⚠️ Do NOT back with Godot `[Signal]` — Godot signals use dynamically-typed Variant args and engine-controlled dispatch order. Custom typed C# bus guarantees deterministic ordering and compile-checked contracts. Godot signals stay confined to the view/UI layer only.

---

#### Save / Load
**Owns:** On-disk serialized representation (schema + version); serialization/migration policy; loss log persistence.

**Exposes:**
```csharp
void SaveCampaign(CampaignState s, string slot)
CampaignState LoadCampaign(string slot)
void SaveBattle(BattleSnapshot s)
BattleSnapshot LoadBattle(string slot)
bool SlotExists(string slot)
```
**Consumes:** Deterministic RNG (`CurrentState`); Turn Structure / Combat / Terrain (snapshot DTOs — Initiative snapshot removed with the Initiative system, IGOUGO migration 2026-07-10); Data Config (version checksum).
**Godot APIs:** `FileAccess.Open()`, `FileAccess.GetAsText()`, `FileAccess.StoreString()`.
⚠️ **HIGH RISK (4.4):** All 14 `Store*` methods now return `bool`. **Every write call must check its return value** — silent failures produce corrupt saves. Prefer JSON serialization over `StoreVar` (binary Variant format is fragile across engine upgrades).

---

#### Scene Manager
**Owns:** Active-scene lifecycle; battle ↔ meta transition state machine; handoff payload between scenes.

**Exposes:**
```csharp
void LoadBattle(BattleSetup setup)
void LoadMeta(CampaignState state)
event Action<SceneKind> SceneChanged  // typed C# event, not a Godot signal
```
**Consumes:** Save/Load (state hydration on transition); Data Config (scene path table).
**Godot APIs:** `SceneTree.ChangeSceneToPacked(PackedScene)`, `ResourceLoader.LoadThreadedRequest()`, `Node.GetTree()`. Risk: LOW.

---

#### Data Config
**Owns:** Parsed, validated, immutable balance/config tables; schema version + checksum.

**Exposes:**
```csharp
TankClassDef GetTankClass(string id)
TerrainDef GetTerrain(string id)
// InitiativeConfig Initiative — REMOVED (IGOUGO migration 2026-07-10); first_mover lives in TurnConfig
CombatConfig Combat { get; }
TurnConfig Turn { get; }
AiConfig Ai { get; }
CrewConfig Crew { get; }
string Checksum { get; }
```
**Consumes:** Nothing (root dependency — everything reads from it).
**Godot APIs:** `FileAccess.GetAsText()` (read-only). Prefer `System.Text.Json` over `Godot.Json` for typed deserialization into def records (compile-time contract, no Variant boxing).

---

### CORE LAYER

#### Turn Structure
> **IGOUGO MIGRATION (2026-07-10):** No longer consumes an Initiative queue. Owns side-phase ordering
> directly via the data-driven `first_mover` parameter. The pipeline is: Side-Phases (Player/Enemy,
> ordered by `first_mover`) → Phase 1a Reaction Fire (after EACH side-phase) → End-of-Turn → New Round.
> See `design/gdd/turn-structure.md` for canonical rules.

**Owns:** Side-phase IGOUGO round pipeline state machine (Player/Enemy side-phases ordered by `first_mover` → Reaction Fire after each side-phase → End-of-Turn Effects → New Round); round counter; terrain tick *invocation* timing; status-effect lifecycle scheduling. Reaction Fire tiebreak: class order Light→Medium→Heavy, then ascending `deployment_index`.

**Exposes:**
```csharp
void AdvancePhase()
RoundPhase CurrentPhase { get; }
void StartRound()
TurnSnapshot CaptureState()
void RestoreState(TurnSnapshot s)
// Events (via Event Bus): RoundStarted, PhaseEntered, EndOfTurnTick, RoundEnded
```
**Consumes:** Combat (Reaction Fire + status effects); Terrain (tick invocation + Road→+1 Max Move / Hill high-ground / Forest HE-HEAT-block queries); Crew (Fighter Brotherhood tier → +1 Max Move); Data Config (`TurnConfig`, incl. `first_mover`); Event Bus. (No Initiative dependency — removed 2026-07-10.)
**Godot APIs:** **None in logic core (POCO state machine).** Timers for presentation live in the view layer via `SceneTreeTimer`, never inside the deterministic pipeline.

---

#### Initiative System — REMOVED (IGOUGO MIGRATION 2026-07-10)
> **This module no longer exists.** The per-unit Initiative system was removed in favor of parameterized
> side-based IGOUGO; `design/gdd/initiative.md` was deleted. There is no `RecalculateQueue`, no ordered
> initiative queue, no `ApplyTacticianReorder`, and no `InitiativeRecalculated` event. Turn order is set
> inside **Turn Structure** by the data-driven `first_mover` parameter. The `DeterministicTiebreak`
> Foundation primitive survives (used elsewhere); the `InitiativeConfig` config section is dropped.
> The former Tactician queue reorder became the "Overwatch Redirect" ability (owned by Turn Structure /
> crew-system.md). Retained here only as a tombstone so cross-references resolve.

---

#### Combat System
**Owns:** 4-step deterministic shot pipeline (axis check → ricochet → penetration → crit); push/displacement resolution; status-effect *content* (definitions, application rules, magnitudes).

**Exposes:**
```csharp
ShotResult ResolveShot(ShotRequest req)
bool ValidateFireAxis(HexCoord shooter, HexCoord target)
PushResult ResolvePush(int unitId, int axis, int force)
void ApplyStatusEffect(int unitId, StatusEffectId id)
// Events: ShotResolved, UnitDestroyed, StatusEffectApplied
```
**Consumes:** Hex Grid (`AxisBetween`, `ReflectAxis`, `CellsBetween`, `Line`); Deterministic RNG (`RollD6`); Terrain (cover/LOS state); Data Config (`CombatConfig` + tank-class tables); Event Bus.
**Godot APIs:** **None.** ⚠️ Push/displacement MUST be discrete hex-grid logic — NOT Jolt physics. Jolt (4.6 default) is floating-point, non-deterministic across platforms. Any physics-driven push destroys replay correctness.

---

#### Terrain System
**Owns:** Dual-layer per-hex state (Foundation + Cover); dynamic terrain tick pipeline (fire spread, destruction, smoke, flood); LOS blocking and cover values.

**Exposes:**
```csharp
TerrainCell GetCell(HexCoord c)
bool BlocksLineOfSight(HexCoord c)
int CoverValue(HexCoord c, int incomingAxis)
void Tick()    // invoked by Turn Structure Phase 4
TerrainSnapshot CaptureState()
void RestoreState(TerrainSnapshot s)
// Events: TerrainChanged, CellDestroyed, FireSpread
```
**Consumes:** Hex Grid (`Neighbor`, `Line`, adjacency); Deterministic RNG (`RollD6` for fire spread + minefield); Data Config (`GetTerrain`); Turn Structure (tick invocation); Event Bus.
**Godot APIs:** **None in state/tick logic.** TileMap representation lives in the view layer. ⚠️ View layer note: use `TileMapLayer`, not the deprecated `TileMap` node (deprecated since 4.3).

---

### FEATURE LAYER

#### Tank Class System
**Owns:** `TankClassDefinition` resources (stat blocks); Bastion passive state; Suppression AoE state; class-to-upgrade-slot-schema mapping.

**Exposes:**
```csharp
TankStatBlock GetStatBlock(TankClassId classId)
bool IsBastionActive(TankInstanceId unitId)
IReadOnlyList<HexCoord> GetSuppressionZone(TankInstanceId sourceId)
IReadOnlyList<UpgradeSlotType> GetAllowedSlots(TankClassId classId)
```
**Consumes:** Hex Grid (adjacency/AoE radius); Data Config (`GetTankClass`).
**Godot APIs:** `Resource` / `ResourceLoader.Load()` for `.tres` stat blocks; stable.

---

#### Garage & Supply
**Owns:** Tank pool (2–5 `TankInstance` records); supply economy state; trophy log; loss log; repair/replacement queue.

**Exposes:**
```csharp
IReadOnlyList<TankInstance> GetActiveTankPool()
bool TrySpendSupply(int cost, out int remaining)
void RegisterLoss(TankInstanceId id, BattleIndex battle, LossCause cause)
void RegisterTrophyCapture(EnemyTankRecord record)
int GetCurrentSupply()
// Signals (Godot, view-layer only): SupplyChanged, TankPoolChanged
```
**Consumes:** Tank Class System (`GetStatBlock`); Crew System (`GetCrewRecord`); Campaign Operations (supply income modifiers).
**Godot APIs:** `FileAccess` (persistence). ⚠️ HIGH RISK (4.4) — same `Store*`→`bool` rule applies.

---

#### Crew System
**Owns:** `CrewRecord` per individual (name, rank, condition counters, wound state); deterministic injury resolution table; rank XP accumulators; rank threshold constants.

**Exposes:**
```csharp
CrewRecord GetCrewRecord(CrewId id)
WoundOutcome ResolveInjury(int damageRoll, ArmorFacing facing, CrewSlot slot)
void ApplyConditionDelta(CrewId id, ConditionType type, int delta)
bool TryPromote(CrewId id, out int newRank)
IReadOnlyList<CrewRecord> GetCrewForTank(TankInstanceId tankId)
// Event: CrewStateChanged
```
**Consumes:** Garage & Supply (tank assignment); Campaign Operations (inter-battle rest modifier); Data Config (`CrewConfig`).
**Godot APIs:** `Resource` for `CrewRecord` serialization only.

---

#### Upgrades & Synergies
**Owns:** Per-tank slot state machine (`Locked/Unlocked/Chosen/Unavailable`); `UpgradeDefinition` resources; per-battle use counters; aura registry; synergy graph.

**Exposes:**
```csharp
bool TryEquipUpgrade(TankInstanceId tankId, UpgradeSlotId slot, UpgradeId upgradeId)
bool TryActivateUpgrade(TankInstanceId tankId, UpgradeSlotId slot)
IReadOnlyList<AuraEffect> GetActiveAuras(TankInstanceId affectedUnitId)
void ResetBattleCounters()
IReadOnlyList<SynergyEffect> GetActiveSynergies(TankInstanceId tankId)
// Event: UpgradeStateChanged
```
**Consumes:** Tank Class System (`GetAllowedSlots`); Garage & Supply (`TrySpendSupply`); Hex Grid (aura radius calculations).
**Godot APIs:** `Resource` / `ResourceLoader` for upgrade definitions; stable.

---

#### Campaign Operations
**Owns:** Operation state machine (`Pending/Active/Branching/Complete/Failed`); branch graph (DAG); inter-battle flow sequencer (5 steps + completion flags); global modifier registry; unlock log.

**Exposes:**
```csharp
OperationNode GetCurrentOperation()
IReadOnlyList<OperationNode> GetAvailableBranches()
bool TryAdvanceBranch(OperationNodeId targetId)
CampaignModifier[] GetActiveModifiers()
void CompleteInterBattleStep(InterBattleStepId stepId)
bool IsInterBattleFlowComplete()
// Events: OperationStateChanged, ModifierActivated
```
**Consumes:** Garage & Supply (`GetCurrentSupply`); Crew System (rank totals); Trophy/Loss logs.
**Godot APIs:** `FileAccess` (save). ⚠️ HIGH RISK (4.4) — same `Store*`→`bool` rule.

---

#### AI System
**Owns:** Personality weight vectors; utility score cache (per-turn, not persisted); Operational Goal FSM; action candidate list; 100ms wall-clock budget tracker.

**Exposes:**
```csharp
ActionSelection SelectAction(TankInstanceId aiTankId)  // ≤100ms (TR-ai-system-009)
GoalState GetCurrentGoal(TankInstanceId aiTankId)
float ScoreAction(TankInstanceId aiTankId, ActionCandidate candidate)
void SetPersonalityWeights(AiFactionId factionId, PersonalityWeightVector weights)
// Event: IntentSelected (TankInstanceId, ActionSelection, GoalState)
```
**Consumes:** Tank Class System (`GetStatBlock`); Hex Grid (movement range, LOS); Upgrades (`GetActiveAuras`); Turn Structure (AP remaining); Terrain (cover values); Data Config (`AiConfig`).
**Godot APIs:** None in logic core. If parallelism is needed for 100ms budget: use C# TPL (`Task.Run`) with **plain data structs only** — no `Godot.*` object reads inside the threaded loop.

---

### PRESENTATION LAYER

#### Battle HUD
> **IGOUGO MIGRATION (2026-07-10):** No initiative queue strip — the per-unit Initiative system was
> removed. Activation order within a side-phase is controller-chosen (free), so there is no computed
> queue to display. `UpdateInitiativeQueue` no longer applies.

**Owns:** MP pip row and the Action Token indicator (see `design/ux/hud.md` — the two currencies must not share a visual language, and a 0-MP unit must not read as finished); status effect icon set; round counter label; side-phase / first-mover indicator; dual-focus state for keyboard/gamepad and mouse/touch paths.

**Exposes:**
```csharp
void SetActiveTank(TankInstanceId id)
void UpdateApStrip(TankInstanceId id, int apRemaining, int apMax)
void UpdateStatusIcons(TankInstanceId id, StatusFlagSet flags)
// void UpdateInitiativeQueue(...) — REMOVED (IGOUGO migration 2026-07-10)
void SetRoundCounter(int round)
```
**Consumes:** Turn Structure (via Event Bus: `TurnStarted`, `ApSpent`, side-phase transitions); Combat (`StatusFlagsChanged`); Terrain (`TileHovered`). (No Initiative `QueueUpdated` — removed 2026-07-10.)
**Godot APIs:** `Control.GrabFocus()`, `Viewport.GuiGetFocusOwner()`, `HBoxContainer`, `Label`.
⚠️ **HIGH RISK (4.6 dual-focus):** `GuiGetFocusOwner()` returns only the keyboard/gamepad owner. Do not assume a single focus owner — handle both `FocusMode` paths explicitly.

---

#### Threat Ray Overlay
**Owns:** Ray draw state (6 axis rays from origin); dead-zone polygon list; armor-facing arc highlights; hex-to-world coordinate transform cache.

**Exposes:**
```csharp
void ShowOverlay(HexCoord originHex, TankInstanceId selectedTank)
void HideOverlay()
void RefreshArmorArcs(ArmorFacingData facingData)
```
**Consumes:** Tank Class System (`GetStatBlock` for arc color intensity); Hex Grid (axis directions, world-position transforms); Turn Structure (`SelectionChanged`).
**Godot APIs:** `Node2D._Draw()`, `CanvasItem.DrawLine()`, `CanvasItem.DrawPolygon()`, `CanvasItem.QueueRedraw()`.
⚠️ MEDIUM RISK: Confirm `DrawPolygon` argument order unchanged in 4.5–4.6 against reference docs.

---

#### Terrain Renderer
**Owns:** `VisualTileState` enum mapping `(FoundationType, CoverState)` pairs → asset keys; animation pool (fire + smoke `AnimatedSprite2D`); transition queue.

**Exposes:**
```csharp
void SetTileVisualState(HexCoord coord, FoundationType f, CoverState c)
void TriggerCoverTransition(HexCoord coord, CoverState from, CoverState to, float dur)
void PlayFireEffect(HexCoord coord)
void StopFireEffect(HexCoord coord)
// Signal: VisualTransitionComplete(HexCoord coord)
```
**Consumes:** Terrain (Event Bus: `CoverStateChanged`, `FireSpread`); Hex Grid (world positions).
**Godot APIs:** `TileMapLayer` (not `TileMap` — deprecated since 4.3), `AnimatedSprite2D`, `Tween`.
⚠️ HIGH RISK: Confirm `TileMapLayer.SetCell()` signature in 4.6 reference docs before implementation.

---

#### Campaign UI
**Owns:** Inter-battle flow screen stack (5 steps); garage screen state; upgrade selection state; victory/defeat screen; focus group definitions; touch target sizing enforcement (≥44×44dp).

**Exposes:**
```csharp
void ShowStep(InterBattleStepId stepId)
void HideAll()
// Signals: StepConfirmed, UpgradeEquipRequested, RepairRequested
```
**Consumes:** Campaign Operations (`GetCurrentOperation`, `GetAvailableBranches`); Garage & Supply; Upgrades & Synergies; Crew System.
**Godot APIs:** `Control.GrabFocus()`, `CanvasLayer`, `Control.CustomMinimumSize`, `DisplayServer.ScreenGetDpi()`.
⚠️ HIGH RISK (4.6 dual-focus): same rule as Battle HUD — explicit `FocusNeighbor*` configuration and `GrabFocus()` on screen activation.
⚠️ MEDIUM RISK: Verify `DisplayServer.ScreenGetDpi()` availability on target platforms in 4.6.

---

#### Intent Animation
**Owns:** Intent icon node (reposition per AI action); 0.5s flash timer; battle log ring buffer (capacity 5); "Why?" button state and text generator.

**Exposes:**
```csharp
void FlashIntent(TankInstanceId aiTankId, ActionSelection selection)
void AppendLogEntry(BattleLogEntry entry)
string GetWhyText(int logIndex)
// Signal: IntentFlashComplete(TankInstanceId id)  — Turn Structure waits for this before executing
```
**Consumes:** AI System (`IntentSelected` event); Turn Structure (`TurnEnded`).
**Godot APIs:** `AnimationPlayer.Play(StringName)`, `Sprite2D.GlobalPosition`, `SceneTreeTimer`, `Label.Text`.
⚠️ HIGH RISK (4.6): `AnimationPlayer.Play()` parameter is now `StringName`. Cache: `private static readonly StringName _flashAnim = new("flash");`

---

<!-- ============================================================ -->
<!-- SECTION 3: DATA FLOW                                         -->
<!-- (populated next phase)                                       -->
<!-- ============================================================ -->

## Data Flow

Four scenarios cover the complete data movement map for Iron Hex.

---

### Scenario 1 — Player Turn Execution (the core loop)

```
Player Input (tap/click hex)
  │
  ▼ Input Adapter (view layer) ─── validates intent ──→ ShotRequest | MoveRequest | PushRequest
  │                                                      (type-safe struct — no Variant)
  ▼
Turn Structure
  ├─ Validates BOTH budgets (rejects with InsufficientMp / NoActionTokenRemaining /
  │   TokenRestricted; difficult entry is the one exception — ADR-0006 §3)
  ├─ Records action in turn log
  └─ Dispatches to:
       │
       ├──▶ Combat System.ResolveShot(req)  [for shots]
       │        │
       │        ├─▶ Hex Grid.ValidateFireAxis, Line (LOS), CellsBetween
       │        ├─▶ Terrain.BlocksLineOfSight, CoverValue (along fire axis)
       │        ├─▶ Det. RNG.RollD6 (crit only — if triggered)
       │        └─▶ ShotResult { hit, damage, status_effects[], new_hp }
       │
       └──▶ Event Bus publishes:
                ShotResolved, StatusEffectApplied, UnitDestroyed (if applicable)
                      │
                      ▼
              Presentation layer (all driven by Event Bus, no direct calls):
                Battle HUD ─── updates MP pips + token indicator, status icons
                Terrain Renderer ─── spawns wreckage, fire animation if applicable
                Intent Animation ─── (AI only — see AI turn scenario)

Data ownership: Turn Structure owns both the MP deduction and the Action Token spend.
                Combat System owns damage application and HP transitions.
                Event Bus ensures presentation never calls into core.
```

---

### Scenario 2 — Reaction Fire + End-of-Turn (IGOUGO model, 2026-07-10)

> **IGOUGO MIGRATION (2026-07-10):** This scenario formerly showed an Initiative recalc at "Phase 4."
> That step is GONE — there is no initiative recompute anywhere. The round is now: side-phases (ordered
> by `first_mover`) → Reaction Fire after EACH side-phase → End-of-Turn Effects → New Round. New Round
> simply restores MP and the Action Token and (if `first_mover == alternating`) flips which side acts first — no scoring.

```
Reaction Fire — resolves after EACH side-phase (Phase 1a; twice per round):
  ┌─────────────────────────────────────────────────────────┐
  │ For the OTHER side's Ambush-state tanks, evaluate trigger │
  │ against movement during the side-phase that just ended.  │
  │ Resolution order: class (Light→Medium→Heavy), then        │
  │ ascending deployment_index (NOT initiative). Each shot    │
  │ delegates to Combat.ResolveShot. Ambush tanks → Idle.    │
  └─────────────────────────────────────────────────────────┘

End-of-Turn Effects (after the second side-phase's Reaction Fire):
  Sub-phase order (deterministic — this is the owned phase pipeline):
  ┌─────────────────────────────────────────────────────────┐
  │ 1. Combat: fire tick (burning tanks Active at phase start)│
  │ 2. Terrain.Tick()                                        │
  │      ├─ fire_spread: deterministic (burn turn 1, no roll)│
  │      ├─ building/smoke/rubble counters decrement        │
  │      ├─ flood wave advance (map-dependent)              │
  │      └─ publishes: TerrainChanged, FireSpread           │
  │ 3. Combat: status-effect lifetimes decrement            │
  │      Auto-detonation fires if Fire.burn_turn == 3       │
  │ 4. Victory check: evaluate all 4 win conditions         │
  │ 5. Turn-limit check: dead-tie → DeadTieMetricOrder chain │
  └─────────────────────────────────────────────────────────┘

New Round:
  ┌─────────────────────────────────────────────────────────┐
  │ Increment round counter; restore MP + token; if          │
  │ alternating, flip the first-mover side. NO initiative     │
  │ recompute — turn order is the first_mover parameter.     │
  └─────────────────────────────────────────────────────────┘

  Event Bus delivers results to Presentation:
    TerrainChanged → Terrain Renderer (tile visual update)
    BattleEnded    → Scene Manager (load inter-battle flow)
```

---

### Scenario 3 — Save / Load

```
SAVE (triggered after each inter-battle flow step completes):

  Campaign Operations ──▶ Save/Load.SaveCampaign(CampaignState)
    │
    ├─ CampaignState contains:
    │    Garage pool (tank instances + upgrade slots)
    │    Supply total
    │    Crew records (ranks, condition counters, wound states)
    │    Operation state (current op, branch flag, step completion flags)
    │    Unlock flags + active modifiers
    │    LossLog entries
    │
    ├─ If mid-battle save (quit during battle):
    │    + TurnSnapshot (phase, MP + token states, ambush locks)
    │    + TerrainSnapshot (full Foundation+Cover per-hex state)
    │    + Det.RNG.CurrentState (seed + draw counter)
    │
    └─▶ FileAccess.StoreString(json)  ─── check return bool (⚠️ HIGH RISK 4.4)
         Save fails silently if return == false → surface error to player

LOAD:

  Scene Manager ──▶ Save/Load.LoadCampaign(slot)
    │
    ├─ Data Config.Checksum validated against saved checksum
    │    (mismatch = balance data changed → warn player; do not silently corrupt)
    │
    ├─ All feature modules restored from snapshot DTOs (pure data, no engine calls)
    │
    └─ Det.RNG.Restore(saved_state) ── guarantees deterministic replay from restore point

Data ownership: Save/Load owns serialisation format and migration.
                No module writes directly to disk — all writes go through Save/Load.
```

---

### Scenario 4 — Initialisation Order

```
Modules must boot in dependency order. Parallel where noted.

  1. Data Config          ── loads all JSON balance files (root, no deps)
  2. Hex Grid             ── loads map topology from Data Config
  3. Deterministic RNG    ── seeds from save state OR new seed
  4. Event Bus            ── wires all cross-module subscriptions (no deps)
  5. Terrain System       ── hydrates from save OR map definition
                              (depends on Hex Grid + Data Config)
  6. ─── PARALLEL ────────────────────────────────────────────────
     Combat System, Turn Structure
     (each depends on Hex Grid + Data Config + Det. RNG; independent of each other)
     (Initiative System REMOVED 2026-07-10 — IGOUGO migration; no longer booted)
  7. ─── PARALLEL ────────────────────────────────────────────────
     Tank Class System, Garage & Supply, Crew System, Upgrades & Synergies,
     Campaign Operations
  8. AI System            ── last; consumes all systems above
  9. Presentation layer   ── subscribes to Event Bus; begins rendering
     (Battle HUD, Terrain Renderer, Threat Ray Overlay, etc.)

Rule: no module at step N may reference a module from step N+1 or later.
      Circular boot dependencies indicate a layering violation.
```

---

<!-- ============================================================ -->
<!-- SECTION 4: API BOUNDARIES                                    -->
<!-- (populated next phase)                                       -->
<!-- ============================================================ -->

## API Boundaries

Three contracts govern all cross-module communication. Violations at any of these
boundaries break either determinism or testability.

---

### Boundary 1 — Simulation ↔ Presentation (most critical)

**Rule**: No Core or Feature module may reference, call, or hold a reference to any
Presentation module. All simulation→presentation communication passes through the
Event Bus as plain C# struct events. Presentation subscribes; it is never called.

```csharp
// ✅ CORRECT — simulation publishes a plain event
EventBus.Publish(new ShotResolved { ShooterId = id, TargetId = t, Result = r });

// ❌ FORBIDDEN — simulation holding a Godot node reference
private BattleHud _hud;  // this field must NEVER exist in Combat, Turn, Init, Terrain, or AI
_hud.UpdateApStrip(id, ap);  // direct call from sim into presentation layer
```

**Why**: Any reference from simulation to a Godot node creates a dependency on the
scene tree, which prevents headless unit testing of combat resolution and breaks
deterministic replay (Godot nodes may have lifecycle state tied to the running scene).

**Invariants callers must respect**:
- Event structs are `readonly struct` — immutable after construction.
- Events are dispatched synchronously and in insertion order.
- No event handler may publish a new event during its own handler (prevents re-entrancy).

---

### Boundary 2 — Core/Feature → Foundation (determinism boundary)

**Rule**: The return types of all Foundation public APIs must be pure C# types —
no `Godot.Node`, no `Godot.Resource`, no `Godot.Vector`. Foundation is the
determinism anchor and must be headless-callable.

```csharp
// ✅ CORRECT — returns a pure C# struct
HexCoord Neighbor(HexCoord c, int axis) { ... }
int RollD6() { ... }

// ❌ FORBIDDEN — engine type leaks into Foundation
Godot.Vector2I Neighbor(Godot.Vector2I c, int axis) { ... }  // pulls engine into sim core
```

**Invariants**:
- `HexCoord` is a `readonly struct` — value semantics, stack-allocated, no GC pressure in tight loops.
- `RollD6()` is the ONLY RNG primitive. All randomness in the game traces to this single call.
- `Det.RNG.CurrentState` must be captured before every save and restored on every load.
  The sequence of `RollD6()` calls after restore must be bit-identical to the original sequence.

---

### Boundary 3 — Feature → Core (data ownership)

**Rule**: Feature modules may read Core state through snapshot DTOs. They must never
write directly to Core state. If a Feature module needs to affect Core (e.g., a crew
skill modifying a status effect), it does so by providing a modifier value that Core
applies on its next resolution step.

```csharp
// ✅ CORRECT — feature provides a modifier; Core applies it
// Crew System exposes:
bool CrewHasCoolheadedness(TankInstanceId id);
// Combat checks this flag when applying Suppression:
if (!CrewSystem.CrewHasCoolheadedness(unitId)) ApplyApPenalty(unitId, 1);

// ❌ FORBIDDEN — feature directly modifies Core state
CombatSystem._unitApMap[unitId] -= 1;  // bypasses Combat's invariant checking
```

**Invariants**:
- Core modules expose `CaptureState()` / `RestoreState()` for Save/Load.
  The snapshot type is a plain C# record — no Godot types.
- Feature modules may subscribe to Core events via Event Bus but may not inject callbacks.
- Campaign modifiers (Iron Limit, Fog of War, etc.) are enforced by the *owning* system
  reading from `CampaignOperations.GetActiveModifiers()` on each evaluation —
  modifiers are never pushed/injected into Core module state directly.

---

### Key Contract Signatures (C# reference)

```csharp
// Event Bus contract
record struct ShotResolved(int ShooterId, int TargetId, ShotResultData Result);
record struct UnitDestroyed(int UnitId, DestructionCause Cause, HexCoord Hex);
record struct TerrainChanged(HexCoord Coord, CoverState NewState);
record struct RoundStarted(int RoundNumber);
record struct BattleEnded(BattleEndReason Reason, int WinningSide);

// Hex Grid contract — all return pure C# types
readonly record struct HexCoord(int Q, int R, int S);
// Invariant enforced in constructor: Q + R + S == 0

// Combat shot pipeline entry point
readonly record struct ShotRequest(
    int ShooterId, HexCoord TargetHex, AmmoType Ammo, int? HunterPickedRow);
readonly record struct ShotResult(
    bool HitLanded, bool Penetrated, int DamageDealt,
    int FinalHp, bool IsDisabled, bool IsDestroyed, CritResult? Crit);

// AI turn entry point (must return within 100ms — TR-ai-system-009)
readonly record struct ActionSelection(
    ActionType Type, int SourceId, HexCoord TargetHex, AmmoType? Ammo);
```

---

<!-- ============================================================ -->
<!-- SECTION 5: ARCHITECTURE PRINCIPLES                           -->
<!-- (populated next phase)                                       -->
<!-- ============================================================ -->

## Architecture Principles

Five principles, derived from Iron Hex's design pillars and the 88 extracted
requirements, that govern every technical decision in this project.

**1. Determinism is the hard constraint.**
The simulation (Hex Grid, Det. RNG, Combat, Turn Structure, Terrain — Initiative removed 2026-07-10)
is a POCO library with zero `Godot.*` references. All randomness traces to a single
seeded `RollD6()`. Replay must be bit-identical across D3D12/Vulkan/platforms.
Any architecture decision that introduces floating-point physics, per-frame interpolation,
or engine-version-dependent behaviour into the simulation layer is rejected.

**2. Engine at the edges, pure C# at the core.**
Godot 4.6's APIs (Jolt, TileMapLayer, StringName, dual-focus, D3D12) are post-cutoff HIGH RISK
domains. Isolating them to the I/O boundary (Save/Load, Scene Manager, Presentation Layer)
means the LLM knowledge gap is confined to a small, explicitly-flagged surface area.
Reference `docs/engine-reference/godot/` before touching any Godot API in these layers.

**3. Events over calls for layer crossing.**
A Core or Feature module never holds a reference to a Presentation node.
All simulation→presentation communication flows through the typed C# Event Bus.
This makes the entire simulation headless-unit-testable without a running Godot instance.

**4. External data, no hardcoded values.**
All balance values, thresholds, timing parameters, and AI weights live in
`assets/data/` JSON files loaded by `DataConfig`. No C# source file may contain
a magic number that appears in any GDD. This enforces the Anti-Grind pillar's
design intent at the code level.

**5. Foundation first, feature last.**
The dependency graph is strictly layered: Foundation → Core → Feature → Presentation.
No upward calls. An ADR for a higher layer may not reference an API that doesn't
exist in the layer below it. Foundation ADRs (0001–0005) must reach Accepted status
before any Core code is written; Core ADRs (0006–0007) before Feature code; and so on.

---

<!-- ============================================================ -->
<!-- SECTION 6: ADR AUDIT                                         -->
<!-- (populated next phase)                                       -->
<!-- ============================================================ -->

## ADR Audit

**No ADRs exist yet** — `docs/architecture/` contains only the empty `tr-registry.yaml`.
All architectural decisions made in this document are *implicit* and need formal ADRs
written against them before coding begins.

| ADR | Engine Compat | Version Stamped | GDD Linkage | Conflicts | Valid |
|-----|--------------|-----------------|-------------|-----------|-------|
| (none) | — | — | — | — | — |

**Traceability Coverage:** 0 of 88 requirements have an ADR covering them.
All 88 TR-IDs are **gaps** requiring new ADRs. See Required ADRs below.

---

<!-- ============================================================ -->
<!-- SECTION 7: REQUIRED ADRs                                     -->
<!-- (populated next phase)                                       -->
<!-- ============================================================ -->

## Required ADRs

Grouped by layer — Foundation first. All Foundation and Core ADRs must be
**Accepted** before any coding begins.

---

### Foundation Layer — must write before any coding

**ADR-0001: Hex Coordinate System & Axis Convention**
Defines: `HexCoord` struct (cube coords), 6-axis numbering, `AxisBetween`, `ReflectAxis`,
world-space transform, and the "no Godot.Vector" rule.
Covers: TR-tank-classes-003/004/005, TR-combat-system-001/003, TR-turn-structure-008,
TR-terrain-008, TR-initiative-004.
→ Run: `/architecture-decision "Hex Coordinate System and Axis Convention"`

**ADR-0002: Deterministic Simulation Core Boundary**
Defines: The POCO boundary (zero `Godot.*` in Foundation/Core), Jolt isolation rule,
the Event Bus as the only crossing point, custom C# RNG (not `Godot.RandomNumberGenerator`),
and the platform-layer PCG/xoshiro algorithm choice.
Covers: TR-combat-system-005, TR-initiative-004, TR-terrain-005, TR-ai-system-004,
ALL determinism requirements.
→ Run: `/architecture-decision "Deterministic Simulation Core Boundary"`

**ADR-0003: Event Bus Architecture**
Defines: Typed C# struct events over Godot Signals for simulation, synchronous dispatch,
no re-entrancy, the canonical event type list, Godot signals confined to view layer only.
Covers: All cross-module communication requirements across every GDD.
→ Run: `/architecture-decision "Event Bus Architecture"`

**ADR-0004: Save/Load Serialization Format**
Defines: JSON over `Godot.StoreVar` binary, schema versioning, migration policy,
`FileAccess.Store*`→`bool` return-value checking (HIGH RISK 4.4), the `CampaignState`
envelope and its constituent snapshot types, RNG state inclusion.
Covers: TR-campaign-001/003/005/006, TR-garage-supply-006/007, all persistence TRs.
→ Run: `/architecture-decision "Save/Load Serialization Format"`

**ADR-0005: Data Config External Values Strategy**
Defines: All balance/config values live in `assets/data/` JSON files; `DataConfig`
as the typed loader; no hardcoded constants in C# source; `System.Text.Json` vs
`Godot.Json` decision; checksum on load.
Covers: TR-tank-classes-001, TR-terrain-016, TR-initiative-006, TR-combat-system-015,
TR-turn-structure-011, TR-ai-system-010, TR-crew-system-008.
→ Run: `/architecture-decision "External Data Config and Balance Values Strategy"`

---

### Core Layer — must write before implementing those systems

**ADR-0006: Turn Structure Phase Pipeline**
> **IGOUGO MIGRATION (2026-07-10):** No "initiative recalc" sub-step exists. The End-of-Turn sub-order
> is: fire tick → terrain tick → status decrements → victory check → turn-limit check. Turn order is the
> `first_mover` parameter, not a computed queue. See turn-structure.md and ADR-0006 (amended).
Defines: The side-phase IGOUGO sequence and the strict End-of-Turn sub-ordering
(fire tick → terrain tick → status decrements → victory check → turn-limit check),
the terrain-tick ownership split (Turn Structure invokes; Terrain owns rules),
status-effect lifecycle scheduling.
Covers: TR-turn-structure-001/009, TR-terrain-009, TR-combat-system-009.
→ Run: `/architecture-decision "Turn Structure Phase Pipeline"`

**ADR-0007: Combat Resolution Pipeline**
Defines: The 4-step pipeline (axis check → ricochet → penetration → crit),
the `ShotRequest`/`ShotResult` contracts, HP sentinel values (0=Disabled, −1=Destroyed),
the Hunter override hook, push weight comparison, and the Jolt-isolation reiteration
for push displacement.
Covers: TR-combat-system-001 through TR-combat-system-015, TR-tank-classes-010,
TR-terrain-015.
→ Run: `/architecture-decision "Combat Resolution Pipeline"`

---

### Feature Layer — write before implementing those systems (VS milestone)

**ADR-0008: AI Architecture and Performance Budget**
Defines: 3-layer AI (Personality → Utility Scoring → Operational Goal FSM), the
candidate pruning strategy to meet 100ms budget, C# TPL usage rules if parallelism
is needed, Veteran pattern tracker, and Fog-of-War filtered input.
Covers: TR-ai-system-001 through TR-ai-system-010.
→ Run: `/architecture-decision "AI Architecture and 100ms Performance Budget"`

**ADR-0009: Campaign Meta Persistence and State Machine**
Defines: The `CampaignState` data shape, the 5-step inter-battle flow sequencer,
branch irrevocability, unlock persistence (write immediately, not at campaign end),
modifier enforcement at system boundaries.
Covers: TR-campaign-001 through TR-campaign-008.
→ Run: `/architecture-decision "Campaign Meta Persistence and State Machine"`

---

### Presentation Layer — write before implementing those systems

**ADR-0010: Rendering and Overlay Architecture**
Defines: Compatibility renderer justification for PC+Mobile, the Threat Ray Overlay
approach (CanvasItem `_Draw()` vs shader), TileMapLayer for terrain, the D3D12+Vulkan
test matrix requirement, dual-focus system handling strategy.
Covers: Visual requirements from all 10 GDDs; gate-check concern from Art Director
(Visual Identity Anchor + renderer decision dependency).
→ Run: `/architecture-decision "Rendering and Overlay Architecture"`
⚠️ Note: **requires Visual Identity Anchor first** (see Open Questions).

---

### Defer to implementation (write when building those features)

- ADR-0011: Input and Platform Strategy (dual-focus, mobile touch targets, PC+gamepad)
- ADR-0012: Scene Management and Transition Strategy
- ADR-0013: Crew Rank Condition Tracking Implementation
- ADR-0014: Upgrade Slot State Machine and Synergy Graph

---

## Open Questions

| ID | Summary | Priority | Resolution Path |
|----|---------|----------|-----------------|
| QQ-01 | Visual Identity Anchor not yet authored — ADR-0010 (Rendering/Overlay) cannot be finalised without it | High | Run `/art-bible` or author a short Visual Identity Anchor before ADR-0010 |
| QQ-02 | AI search-space budget (100ms / 8 units / 3-turn horizon) is unvalidated — may require candidate pruning strategy or beam search | High | ADR-0008 should include a spike prototype before VS milestone (per TD gate concern) |
| QQ-03 | S-4 turn-limit dead-tie rule — current default is "player loss"; CD flagged this conflicts with "every loss is traceable to a decision" fantasy | Medium | Confirm or revise in ADR-0006 (Turn Structure); must lock before turn-structure implementation |
| QQ-04 | S-9 Tactician activation — current default is "early not additional"; open question flag remains | Low | Confirm in ADR-0006; can ride to Pre-Production validation |
| QQ-05 | HE AoE splash — whether adjacent armor is checked for AoE splash is flagged as an open question in combat-system.md | Medium | Resolve in ADR-0007 (Combat Resolution Pipeline) |
| QQ-06 | SPG minimum range — flagged as open question in both tank-classes.md and combat-system.md | Low | Resolve in ADR-0007; pick 1 (or "none" if SPG may fire at adjacent hex) |
| QQ-07 | Commander Ace "Intuition" vs the hidden-intention hook — reveals enemy movement vectors within r=2; CD elevated as #1 VS watchpoint | Low | No architecture decision needed now; validate in vertical slice playtest |
