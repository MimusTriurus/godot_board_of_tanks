# ADR-0008: AI Decision System

## Status
Accepted

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW — `AiPlanner` is a sealed POCO class in `IronHex.Core` with zero `using Godot;` imports. Post-cutoff engine changes (4.4–4.6) touch only Godot API surface, invisible to this assembly. Identical risk profile to ADR-0006/0007. |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | None. Beam search, utility scoring, the operational-goal FSM, and the `Pcg32` error roll are pure C# with no Godot API calls. |
| **Verification Required** | (1) Confirm all files in `src/Core/Ai/` have no `using Godot;` (extends CI grep from ADR-0001/0002). (2) Confirm the AI `Pcg32` stream is seeded `battleSeed ^ AI_SALT` and is a DISTINCT instance from the battle combat stream — forward projection must clone it, never advance the real one. (3) **Performance spike REQUIRED before Production**: validate `BattleState.DeepClone()` × beam-width × 3-turn horizon × 8 units completes within the 100 ms budget **on an Android device** (measure peak allocation AND IL2CPP GC pause time, not just a desktop profiler — see Risks). (4) Confirm `AiPlanner` reads only `VisibleBattleView`, never raw hidden `BattleState` fields. (5) Confirm the off-thread dispatch (see Risks: frame hitch) lives in **Presentation**, not in `TurnOrchestrator`/Core — all Core methods stay synchronous (`async_in_simulation` forbidden). (6) Android export requires the `net9.0-android` TFM (16 KB page support, Google Play Android 15+) alongside `net8.0` desktop. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (HexCoord for position/push scoring + distance), ADR-0002 (POCO boundary, `BattleState` deep-clone, `Pcg32`, synchronous pipeline), ADR-0003 (subscribes to Crew first-use + player-action events via `ISimulationEventBus`), ADR-0005 (`GameConfig.Ai` — personality weights, beam width, horizon, error rates, score tables), ADR-0006 (consumes `TurnOrchestrator.EnumerateLegalActions` + `VisibleBattleView` + AP economy; 1-turn inertia spends AP via `EndActiveTurn`/AP deduction), ADR-0007 (`CombatResolver.IsShotLegal` + `PredictShot` for side-effect-free attack scoring) |
| **Enables** | ADR-0009 (Campaign sets per-operation personality mix, difficulty tier, and escalation schedule on the planner) |
| **Blocks** | All AI implementation stories (utility scoring, operational-goal FSM, beam-search planner, Veteran pattern tracker, readability/"Why?" generation) cannot begin until this ADR is Accepted |
| **Ordering Note** | Requires **two upstream follow-up edits**: (1) ADR-0005 `GameConfig` must gain an expanded `AiConfig` section (beam width, planning horizon, horizon discount, error rates, component score tables, Commander push threshold, Veteran pattern threshold); (2) ADR-0006 `TurnOrchestrator` surface must expose `EnumerateLegalActions(unitId)` and a per-faction `VisibleBattleView` (fog-of-war partition, ADR-0006 TR-009). Both must land before ADR-0008 reaches Accepted. |

## Context

### Problem Statement

The ai-system GDD specifies a three-layer enemy AI: an immutable per-operation **Personality** weight vector, a per-action **Utility scoring** function `U = Σ(W × Score)`, and a 5-state **Operational Goal** machine with priority ordering and 1-turn inertia. The AI must plan 1–3 turns ahead (by difficulty), play under identical fog-of-war rules as the player, produce fully deterministic and reproducible decisions, and complete a full turn evaluation within **100 ms for 8 units at 3-turn horizon (Veteran)**.

ADR-0007 explicitly listed ADR-0008 as a downstream consumer of `CombatResolver.IsShotLegal` + `PredictShot`. But the AI's own class structure, where it lives, how it enumerates and scores the legal action set, **how multi-turn lookahead is performed deterministically** (the central architectural challenge — it must project future turns without mutating real `BattleState` or consuming the real RNG stream), and how the error-rate roll is sourced are all undefined.

The hardest sub-problem is the forward search: a naive full-width 3-turn projection over ~8 units explodes combinatorially and cannot meet 100 ms, and any wall-clock-based abort would make decisions hardware-dependent — directly violating the determinism pillar.

### Constraints

- **POCO boundary** (ADR-0002): `AiPlanner` lives in `IronHex.Core` — no `using Godot;`; headlessly unit-testable
- **Synchronous, no async** (ADR-0002 `async_in_simulation` forbidden): the entire search runs as a synchronous call graph — no Task/parallelism, even for the 100 ms budget
- **Deterministic RNG** (ADR-0002 `system_random_in_simulation` forbidden): the error-rate roll uses `Pcg32`, not `System.Random`
- **No direct state writes** (ADR-0007 `direct_unit_hp_write` forbidden): the AI reads unit state via accessors and `PredictShot`; forward projection mutates only a deep-cloned sandbox
- **Data-driven** (ADR-0005 `hardcoded_gameplay_values` forbidden): all weights, score tables, beam widths, horizons, and error rates load from `GameConfig.Ai` (TR-ai-007)
- **HexCoord positions** (ADR-0001 `non_hexcoord_position_types` forbidden): position/push/distance scoring uses `HexCoord`
- **Fog-of-war symmetry** (TR-ai-006): the AI consumes only fog-permitted data; ammo, Reaction AP, and pre-reveal crew/upgrades are excluded at the source
- **Hard performance budget**: 100 ms / 8 units / 3-turn horizon / Veteran — must be guaranteed, not best-effort

### Requirements

- Enumerate the full legal action set per unit per turn (from `TurnOrchestrator`) and score every candidate via component tables; select max `U`
- Three-layer architecture: immutable Personality weights → per-action Utility scoring → 5-state Operational Goal FSM with 1-turn inertia (costs 1 AP)
- Multi-turn forward projection (1/2/3-turn horizon by difficulty) that is deterministic and side-effect-free on real game state
- Error-rate roll (Recruit 20 % / Commander 5 % / Veteran 0 %) reproducible for replay
- Deterministic tie-break (higher `Score_att`, then index order — NO RNG)
- Veteran pattern tracker (≤3 patterns/battle, reset at operation start, no cross-operation learning)
- Readability outputs: per-action top-3 scored breakdown (debug), winning Operational Goal + dominant component for the "Why?" string, last-5 battle log
- Full AI decision state snapshot/restorable for save/load (ADR-0004)

## Decision

`AiPlanner` — a `sealed` POCO class in `IronHex.Core` — produces one `TurnAction` (or `EndTurnMode`) per AI decision point. It is constructed once per battle, injected with `GameConfig`, a **separate AI `Pcg32` stream**, the `CombatResolver` (for `PredictShot`), and `ISimulationEventBus` (for the Veteran tracker). It never writes unit state and never drives phases — `TurnOrchestrator` calls it during Phase 2 when the active unit is AI-controlled.

> **Name alignment**: ADR-0002's GDD table referenced a working name "AIPlanner in Core … uses Pcg32 for tie-breaking only." This ADR adopts `AiPlanner` as the canonical name and **clarifies the RNG note**: tie-breaks are fully deterministic (higher `Score_att`, then index order — no RNG); the AI `Pcg32` stream is used **only** for the error-rate roll.

### 1. Three-Layer Architecture

```csharp
namespace IronHex.Core;

public enum AiPersonality   { Aggressor, Tactician, Sniper, Defender }
public enum AiDifficulty    { Recruit, Commander, Veteran }
public enum OperationalGoal { Advance, Contest, Defend, Eliminate, Regroup }

// Layer 1 — Personality (immutable per operation; loaded from GameConfig.Ai)
public readonly record struct PersonalityWeights(
    float WPos, float WAtt, float WSur, float WObj, float WPush);
```

- **Layer 1 — Personality**: an immutable `PersonalityWeights` per unit, assigned at operation load by Campaign (ADR-0009) from `GameConfig.Ai`. Fixed for the whole battle → consistently readable.
- **Layer 2 — Utility scoring**: `U = WPos·Score_pos + WAtt·Score_att + WSur·Score_sur + WObj·Score_obj + WPush·Score_push`. Each component is a pure scorer (§3). The Attack scorer calls `CombatResolver.PredictShot` (side-effect-free, no RNG).
- **Layer 3 — Operational Goal FSM**: 5 states evaluated in priority order (REGROUP > ELIMINATE > DEFEND > CONTEST > ADVANCE) at the start of each AI turn. The active goal biases/filters the candidate set and supplies `Score_obj`. A state switch carries 1-turn inertia: the switching unit loses 1 AP (deducted via the `TurnOrchestrator` AP mechanism) and the switch is logged.

### 2. Beam-Search Forward Planner (deterministic, sandboxed)

The planner bounds the search branching factor to a constant **beam width** per difficulty, projecting forward with a **greedy opponent model**, over a **deep-cloned `BattleState` sandbox**. This guarantees the 100 ms budget deterministically — there is no wall-clock abort (which would be hardware-dependent and break replay).

```
PlanAction(view, unitId, difficulty):
  K       = config.Ai.BeamWidth[difficulty]        // e.g. Recruit=2, Commander=3, Veteran=4
  horizon = config.Ai.PlanningHorizon[difficulty]  // 1 / 2 / 3
  γ       = config.Ai.HorizonDiscount              // e.g. 0.7

  candidates = TurnOrchestrator.EnumerateLegalActions(unitId)   // read-only; fog-filtered
  candidates = FilterByOperationalGoal(candidates, currentGoal) // goal-based filtering
  scored     = candidates.Select(a => (a, Score1Ply(view, a)))

  if horizon == 1:
      best = ArgMaxDeterministic(scored)            // tie: higher Score_att, then index order
  else:
      beam = scored.OrderByDescending(s => s.U).Take(K)
      foreach (a, u1) in beam:
          sandbox    = view.ToBattleState().DeepClone()   // AI mutates freely; real state untouched
          sandboxRng = aiRng.Clone()                      // throwaway; real AI stream not advanced
          ApplyDeterministic(sandbox, a, sandboxRng)       // apply this action's deterministic outcome
          future     = ProjectForward(sandbox, sandboxRng, horizon - 1)  // opponent + allies play greedy-best
          total[a]   = u1 + γ * future
      best = ArgMaxDeterministic(total)

  // Error model — the ONLY use of the AI Pcg32 stream
  if config.Ai.ErrorRate[difficulty] > 0:
      if aiRng.NextFloat01() < config.Ai.ErrorRate[difficulty]:
          best = SecondBestDeterministic(...)

  return best.Action

ProjectForward(sandbox, rng, depth):
  if depth == 0: return EvaluateLeaf(sandbox)     // static eval of resulting position
  // Each side plays its greedy 1-ply best move (no nested beam — bounds cost)
  foreach unit in sandbox.TurnOrder:
      a = GreedyBest1Ply(sandbox, unit)
      ApplyDeterministic(sandbox, a, rng)
  return EvaluateLeaf(sandbox) + γ * ProjectForward(sandbox, rng, depth - 1)
```

**Why this bounds the budget**: the top-level branching is capped at `K`; forward plies use a single greedy move per unit (branching 1), so total node count is `K × horizon × units` — a constant independent of the true action-space size. `EnumerateLegalActions` is the only place that touches the full action set, once per ply.

### 3. Component Scorers

Each scorer is a pure function with no side effects and no RNG:

```csharp
public interface IActionScorer
{
    float Score(in VisibleBattleView view, in TurnAction action);
}
// Implementations (Core): PositionScorer, AttackScorer, SurvivalScorer, ObjectiveScorer, PushScorer
```

- `PositionScorer` / `SurvivalScorer`: sum the GDD Position-Score table entries for the destination hex/facing (Survival = same table, defensive framing). `Score_sur` is multiplied by `WSur=0.0` at Recruit → no effect (GDD).
- `AttackScorer`: calls `CombatResolver.PredictShot(view, candidate)` → uses `WillPenetrate`, `StruckZone`, `IsGuaranteedFire`, `CritTriggerActive` to sum the Attack-Score table. **No RNG** — uses deterministic prediction only.
- `ObjectiveScorer`: proximity/control benefit relative to the active `OperationalGoal` objective hex.
- `PushScorer`: sums the Push-Score table; **excludes** any push whose destination is smoke-obscured (GDD honest-asymmetry rule). At Recruit, `WPush=0.0` and push is disabled.

### 4. Fog-of-War Boundary

`AiPlanner` reads a per-faction **`VisibleBattleView`** supplied by `TurnOrchestrator` (ADR-0006 TR-009) — never the raw `BattleState` for hidden data. `VisibleBattleView` exposes visible unit positions, classes, HP, and visible status; it does **not** expose loaded ammo, Reaction AP / ambush posture, or pre-reveal crew skills / upgrades. This is the single enforcement point for information asymmetry (TR-ai-006).

### 5. AI RNG Stream (separate)

```csharp
// Seeded at battle start; distinct from the battle combat Pcg32.
var aiRng = new Pcg32(battleSeed ^ Ai.SaltConstant);
```

The AI stream is used **only** for the error-rate roll. It is deterministic for replay/save-load and never perturbs the combat stream's draw order. Forward projection clones it (`aiRng.Clone()`) so projection never advances the real AI stream. Tie-breaks use no RNG.

### 6. Veteran Pattern Tracker

Subscribes via `ISimulationEventBus` to Crew first-use events and player-action events. Maintains ≤3 pattern counters per battle (left-flank attacks, Reaction-Fire usage, chain-push setups). At counter > `config.Ai.VeteranPatternThreshold` (default 2) it modifies weights/placement per the GDD adaptation table. Counters **reset at operation start** — no cross-operation learning. Tracker state is part of `AiSnapshot`.

### 7. Readability Outputs

- **Debug top-3**: `PlanAction` can return (in debug builds) the top-3 scored actions with per-component breakdowns (acceptance criterion).
- **"Why?" string**: generated from the winning `OperationalGoal` + the dominant weighted component of the chosen action — a pure function, available for 100 % of actions.
- **Battle log**: the last 5 chosen actions; the planner emits an `AiActionChosenEvent` via the bus that Presentation records.

### Key Interfaces

```csharp
public sealed class AiPlanner
{
    public AiPlanner(GameConfig config, Pcg32 aiRng, CombatResolver combat, ISimulationEventBus bus);

    /// <summary>Choose one action for an AI-controlled unit during Phase 2. Side-effect-free on
    /// real BattleState (forward projection uses a deep-cloned sandbox). Raises AiActionChosenEvent.</summary>
    public AiDecision PlanAction(in VisibleBattleView view, int unitId, AiDifficulty difficulty);

    /// <summary>Decide how the AI unit ends its turn (end early / ambush / retreat).</summary>
    public EndTurnMode PlanEndTurn(in VisibleBattleView view, int unitId, AiDifficulty difficulty);

    /// <summary>Per-operation setup: assign personality + difficulty (called by Campaign, ADR-0009).</summary>
    public void ConfigureUnit(int unitId, AiPersonality personality, AiDifficulty difficulty);

    // Save/Load (ADR-0004): Veteran tracker counters + per-unit OperationalGoal states.
    public AiSnapshot CaptureState();
    public void RestoreState(in AiSnapshot snapshot);
}

public readonly record struct AiDecision(
    TurnAction      Action,
    OperationalGoal Goal,           // winning goal state (for the "Why?" string)
    string          DominantComponent,  // "Attack" | "Position" | ... (for "Why?")
    bool            WasErrorPick);  // true if the error-roll forced the second-best action

public readonly record struct AiSnapshot(
    int[]                UnitIds,
    OperationalGoal[]    Goals,         // per unit, parallel to UnitIds
    int[]                PatternCounters,
    /* aiRng state captured by value for deterministic replay */ ulong RngState0, ulong RngState1);
```

### Architecture Diagram

```
                         ISimulationEventBus (ADR-0003)
   Crew first-use / player-action events ──► AiPlanner.VeteranTracker
══════════════════ DETERMINISM BOUNDARY ══════════════════════════════════════
  IronHex.Core
  ┌──────────────────────────────────────────────────────────────────────────┐
  │  TurnOrchestrator (ADR-0006)                                              │
  │   Phase 2, active unit is AI → AiPlanner.PlanAction(view, unitId, diff)    │
  │   provides: EnumerateLegalActions(unitId), VisibleBattleView (fog)         │
  │   applies the returned TurnAction via TrySubmitAction / EndActiveTurn      │
  └───────────────┬──────────────────────────────────────────────────────────┘
                  │ returns AiDecision (read-only planning; no state writes)
                  ▼
  ┌──────────────────────────────────────────────────────────────────────────┐
  │  AiPlanner (sealed POCO)                                                  │
  │   L1 Personality weights (GameConfig.Ai)                                  │
  │   L2 Utility:  U = Σ Wₓ·Scoreₓ   ── IActionScorer ×5 (pure)              │
  │        AttackScorer ─► CombatResolver.PredictShot  (no RNG, no mutation)  │
  │   L3 OperationalGoal FSM (5 states, priority, 1-turn inertia = 1 AP)      │
  │   Beam search:  topK 1-ply → DeepClone(BattleState) sandbox →            │
  │                 greedy-opponent ProjectForward(horizon) → argmax          │
  │   error roll: aiRng.NextFloat01() < ErrorRate[diff]  (ONLY AI RNG use)   │
  │   tie-break: higher Score_att, then index order  (deterministic)          │
  └──────────────────────────────────────────────────────────────────────────┘
  IronHex.Foundation: HexCoord, Pcg32 (separate AI stream), VisibleBattleView,
                      PersonalityWeights, AiDecision, AiSnapshot
```

## Alternatives Considered

### Alternative 1: Beam search + greedy-opponent forward projection over a deep-cloned sandbox *(chosen)*

- **Description**: Top-K 1-ply candidates expanded; each projected forward to the horizon with both sides playing greedy 1-ply moves, over a deep-cloned `BattleState`.
- **Pros**: Branching bounded to a constant → 100 ms budget guaranteed deterministically; beam width and horizon are clean per-difficulty config knobs; reuses `CombatResolver.PredictShot`; no wall-clock dependency → replay-safe; the chosen action is fully traceable for the "Why?" string.
- **Cons**: Deep-cloning `BattleState` per beam node is the main cost/GC driver; greedy-opponent model may mis-predict a clever player (acceptable — the AI is meant to be beatable and readable).
- **Rejection Reason**: Not rejected — this is the decision.

### Alternative 2: 1-ply greedy utility + heuristic horizon adjustment

- **Description**: Score only immediate actions; approximate "planning horizon" by adding heuristic bonuses (e.g. "this hex is good in 2 turns").
- **Pros**: Cheapest; no state cloning; trivially within budget.
- **Cons**: Does not truly satisfy TR-ai-009 (forward state projection). The horizon difference between Commander and Veteran would be cosmetic, undermining the difficulty promise. Hard to make the "plans 3 turns ahead" claim honest.
- **Rejection Reason**: Fails the multi-turn-planning requirement that distinguishes the difficulty tiers.

### Alternative 3: Full-width enumeration + wall-clock time budget

- **Description**: Enumerate the full action set at every ply, abort at a 100 ms wall-clock deadline, return best-so-far.
- **Pros**: Simple; uses all available time.
- **Cons**: Wall-clock abort produces different decisions on different hardware / under different load → **violates the determinism pillar and breaks replay/save-load**. Worst-case branching is enormous even before the deadline.
- **Rejection Reason**: Non-deterministic; incompatible with the determinism pillar and the deterministic-replay requirement.

### Alternative 4: GOAP / Behavior Tree

- **Description**: Goal-Oriented Action Planning or a hand-authored behavior tree instead of numeric utility scoring.
- **Pros**: Industry-standard; designer-tunable trees.
- **Cons**: Does not match the GDD's explicit numeric utility model (personality weight vectors × component scores); the GDD's "Why?" explainability and per-action U-score traceability are awkward to produce from a behavior tree; would require rewriting the GDD.
- **Rejection Reason**: Mismatched with the designed three-layer utility architecture and its readability contract.

## Consequences

### Positive

- The 100 ms / 8-unit / 3-turn budget is bounded by construction (beam width × horizon × units), not by a fragile wall-clock cutoff
- Decisions are fully deterministic and reproducible: separate AI `Pcg32` stream, no-RNG tie-breaks, cloned-RNG projection → bit-identical replay
- The AI strictly reuses `CombatResolver.PredictShot` and `TurnOrchestrator.EnumerateLegalActions` — it never re-implements combat or turn rules, so it cannot drift from the real game's behaviour
- Fog-of-war asymmetry has a single enforcement point (`VisibleBattleView`) — easy to unit-test that the AI cannot read hidden data
- The chosen action is traceable to a winning goal + dominant component, satisfying the "Why?" and debug-top-3 readability requirements directly

### Negative

- **Requires expanding ADR-0005's `AiConfig`**: `BeamWidth[diff]`, `PlanningHorizon[diff]`, `HorizonDiscount`, `ErrorRate[diff]`, `CommanderPushThreshold`, `VeteranPatternThreshold`, and the Position/Attack/Push component score tables. Follow-up edit to ADR-0005 (parallels TurnConfig/CombatConfig).
- **Requires expanding ADR-0006's `TurnOrchestrator` surface**: `EnumerateLegalActions(unitId)` and a per-faction `VisibleBattleView`. These are implied by ADR-0006 but not in its explicit interface. Follow-up edit to ADR-0006.
- **`BattleState.DeepClone()` cost**: per-beam-node cloning is the dominant CPU/GC cost. Must be validated against the budget (spike). May force a struct-of-arrays `BattleState` layout or an object-pool for clones.

### Risks

- **Deep-clone perf blows the 100 ms budget**: *Mitigation*: bounded beam width (tunable down per difficulty); a documented Vertical-Slice fallback of `PlanningHorizon = 1` (no projection, no cloning) if the spike fails; consider pooled/arena-allocated clones. A dedicated performance spike story is REQUIRED before Production (GDD open question + architecture.md AI search-space spike).
- **Greedy-opponent model diverges from real player**: acceptable by design (AI is beatable/readable), but if projection systematically mis-evaluates, Veteran may feel weak. *Mitigation*: tune `HorizonDiscount`; the leaf evaluation reuses the same component scorers for consistency.
- **AI RNG stream accidentally shared with combat**: would couple AI errors to combat draw order and break replay. *Mitigation*: separate `Pcg32` seeded `battleSeed ^ AI_SALT`; verification item (2); projection uses `Clone()`.
- **Stray Godot reference in Core**: *Mitigation*: CI grep over `src/Core/Ai/` (ADR-0001/0002 pattern).
- **Non-deterministic ordering in `EnumerateLegalActions`**: if the legal-action enumeration order varies, beam selection and index-order tie-breaks become non-deterministic. *Mitigation*: ADR-0006 must guarantee a stable, documented enumeration order; integration test asserts identical decisions across runs with the same seed.
- **Main-thread frame hitch (engine-specialist concern)**: a 100 ms synchronous `PlanAction` running on the Godot main thread blows the 16.6 ms frame budget and visibly stutters. *Mitigation*: the off-thread dispatch is a **Presentation-layer responsibility** — Presentation runs the AI decision step on a background `Task.Run` thread and applies the returned `AiDecision` back on the main thread via `CallDeferred`. `AiPlanner` and `TurnOrchestrator` remain fully synchronous (no `async`/`Task` inside Core — `async_in_simulation` forbidden). The background thread reads an immutable `VisibleBattleView` snapshot, so there is no shared-state race.
- **IL2CPP / Android GC pressure from deep clones (engine-specialist concern)**: on IL2CPP the incremental GC is more conservative than desktop CoreCLR; many short-lived `BattleState` clones in the beam loop can defer collection and stutter a *later* frame. *Mitigation*: the required perf spike must measure on an Android device (allocation + GC pause), not just a desktop profiler; pool/arena-allocate `BattleState` clones if needed.
- **Event-bus subscription leak (engine-specialist concern)**: `AiPlanner` is per-battle and subscribes to `ISimulationEventBus` (pure C# delegate events — no Godot `queue_free` cleanup). A leaked subscription keeps a discarded planner alive firing into dead state. *Mitigation*: `AiPlanner` exposes a `Dispose()`/`Unsubscribe()` called at battle end, or the bus is scoped to the battle lifetime and discarded wholesale (consistent with ADR-0003 lifecycle rule).

## GDD Requirements Addressed

| GDD System | TR-ID | Requirement | How This ADR Addresses It |
|------------|-------|-------------|--------------------------|
| `ai-system.md` | TR-ai-system-001 | Three-layer AI: Personality vector, Utility scoring, 5-state Goal FSM with priority + 1-turn inertia | §1 + §3: `PersonalityWeights`, `IActionScorer` utility sum, `OperationalGoal` FSM (priority order, 1-AP inertia) |
| `ai-system.md` | TR-ai-system-002 | Each turn enumerates full legal action set and scores every candidate; selects max U | §2: `TurnOrchestrator.EnumerateLegalActions` → `Score1Ply` over all candidates → `ArgMaxDeterministic` |
| `ai-system.md` | TR-ai-system-003 | 100 ms budget at Veteran (8 units, 3-turn horizon) | §2 beam search: bounded branching (K × horizon × units); spike validation required (Verification item 3) |
| `ai-system.md` | TR-ai-system-004 | Fully deterministic; tie-break higher Score_att then index order; Veteran error 0 % | §2 + §5: deterministic argmax + tie-break (no RNG); error roll only when ErrorRate > 0 (Veteran = 0) |
| `ai-system.md` | TR-ai-system-005 | Difficulty scales by structure not stats — components, horizon, push, error rate | §2: `BeamWidth`, `PlanningHorizon`, `ErrorRate`, push threshold all keyed by `AiDifficulty` from config |
| `ai-system.md` | TR-ai-system-006 | AI consumes only fog-permitted data; same fog as player | §4: reads `VisibleBattleView` only; hidden data (ammo, Reaction AP, pre-reveal crew/upgrades) excluded at source |
| `ai-system.md` | TR-ai-system-007 | All weights/constants from external config; no hardcoded weights | §1/§3: `GameConfig.Ai` supplies all weights + score tables; `hardcoded_gameplay_values` forbidden |
| `ai-system.md` | TR-ai-system-008 | 1-turn inertia on state switch deducts exactly 1 AP via Turn Structure + logs | §1 L3: state switch spends 1 AP via `TurnOrchestrator` AP mechanism; emits log event |
| `ai-system.md` | TR-ai-system-009 | Multi-turn planning requires forward state projection (main cost driver) | §2: deep-cloned `BattleState` sandbox + greedy-opponent `ProjectForward` to horizon depth |
| `ai-system.md` | TR-ai-system-010 | Veteran tracks ≤3 patterns/battle, modifies weights/placement; reset per operation | §6: Veteran pattern tracker, threshold from config, counters reset at operation start |
| `ai-system.md` | TR-ai-system-011 | Campaign sets AI params per operation; AI does not modify Campaign (one-way) | §Interfaces `ConfigureUnit`; planner reads config, never writes Campaign state (ADR-0009) |
| `ai-system.md` | TR-ai-system-012 | AI listens to Crew first-use signals; reads Combat state for Attack scoring | §6 bus subscription; §3 `AttackScorer` → `CombatResolver.PredictShot` |
| `ai-system.md` | TR-ai-system-013 | Readability: intent icon, "Why?" from winning Goal + dominant component, last-5 log | §7: `AiDecision.Goal` + `DominantComponent` for "Why?"; `AiActionChosenEvent` for log/intent icon |

## Performance Implications

- **CPU**: Bounded by `BeamWidth × PlanningHorizon × Units` node expansions, each doing one `Score1Ply` pass. The dominant cost is `BattleState.DeepClone()` per beam node (≤ `K` clones per decision). Target: full 8-unit Veteran turn ≤ 100 ms — **must be validated by a spike** before Production.
- **Memory**: Each beam node holds one cloned `BattleState` (~5 KB per ADR-0002). Peak ≈ `K × horizon` live clones (a few tens of KB). Pooling recommended to limit GC churn on mobile.
- **Load Time**: Zero — pure code; weights load with `GameConfig`.
- **Network**: Not applicable (single-player).

## Migration Plan

No existing code. Greenfield. Implementation order:

1. Expand ADR-0005 `GameConfig.Ai` (`AiConfig`): personality weights per `AiPersonality`, `BeamWidth[diff]`, `PlanningHorizon[diff]`, `HorizonDiscount`, `ErrorRate[diff]`, `CommanderPushThreshold`, `VeteranPatternThreshold`, Position/Attack/Push score tables, AI seed salt. Update `ConfigLoader.Validate` (weights ≥ 0, error rates in [0,1], beam width ≥ 1).
2. Expand ADR-0006 `TurnOrchestrator`: add `EnumerateLegalActions(int unitId)` (stable, documented order) and `VisibleBattleView` per-faction fog partition.
3. Create `src/Foundation/Ai/` types: `PersonalityWeights`, `AiDecision`, `AiSnapshot`, `VisibleBattleView`, enums (`AiPersonality`, `AiDifficulty`, `OperationalGoal`).
4. Create `src/Core/Ai/` scorers: `IActionScorer` + `PositionScorer`, `AttackScorer`, `SurvivalScorer`, `ObjectiveScorer`, `PushScorer`.
5. Create `src/Core/Ai/OperationalGoalMachine.cs` — 5-state FSM, priority eval, 1-turn inertia.
6. Create `src/Core/Ai/AiPlanner.cs` — beam search, forward projection, error roll, Veteran tracker, "Why?" generation, snapshot/restore.
7. Wire `TurnOrchestrator` (ADR-0006): when the active Phase-2 unit is AI-controlled, call `AiPlanner.PlanAction` / `PlanEndTurn` and apply the result via `TrySubmitAction` / `EndActiveTurn`.
8. **Performance spike story** (BLOCKING before Production): measure `DeepClone × beam × horizon × 8 units` against 100 ms on target hardware; tune beam width or fall back to horizon=1 for Vertical Slice.
9. GdUnit4 headless tests: utility scoring per personality; deterministic tie-break; error-rate roll reproducibility (seeded); fog-of-war exclusion; FSM transitions + inertia AP cost; beam-search determinism (same seed → same decision); Veteran tracker threshold + per-operation reset; save/restore replay.

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| Same seed + same `VisibleBattleView` → `PlanAction` twice | Identical `AiDecision` (deterministic) |
| Veteran difficulty (error 0 %) | Always returns the max-U action; never the second-best |
| Recruit difficulty | `Score_sur` and `Score_push` contribute 0 to U (weights 0.0, verified) |
| Tie in U | Resolves by higher `Score_att`, then index order; no RNG draw occurs |
| AI cannot read hidden data | Unit test: `VisibleBattleView` exposes no ammo / Reaction AP / pre-reveal crew/upgrades |
| Push into smoke-obscured hex | Action excluded from candidate set at every difficulty |
| Operational-goal state switch | Exactly 1 AP deducted via `TurnOrchestrator`; logged |
| Beam search horizon=3, 8 units | Completes within 100 ms on target hardware (spike) |
| Forward projection | Real `BattleState` and battle `Pcg32` unchanged after `PlanAction` (sandbox + cloned RNG) |
| AI `Pcg32` stream | Distinct from combat stream; error roll reproducible across runs with same seed |
| Veteran pattern tracker | Fires adaptation at counter > 2; counters reset at operation start |
| ELIMINATE target destroyed before AI acts | State expires same turn; re-evaluates to next highest-priority goal |
| "Why?" generation | Non-empty, grammatical string for 100 % of actions |
| `RestoreState(CaptureState())` | Goals, pattern counters, and AI RNG state identical; replay bit-identical |
| `src/Core/Ai/` has no `using Godot;` | CI grep returns 0 matches |

## Related Decisions

- ADR-0001 — `HexCoord` for position/push/distance scoring
- ADR-0002 — POCO boundary, `BattleState` deep-clone, `Pcg32`; clarifies the ADR-0002 "AIPlanner uses Pcg32 for tie-breaking only" note (tie-breaks are deterministic; AI `Pcg32` is for the error roll)
- ADR-0003 — subscribes to Crew first-use + player-action events for the Veteran tracker; emits `AiActionChosenEvent`
- ADR-0005 — **must be extended with an expanded `AiConfig` section** before this ADR is Accepted
- ADR-0006 — **must expose `EnumerateLegalActions` + `VisibleBattleView`**; supplies the legal action set and fog partition; 1-turn inertia spends AP here
- ADR-0007 — `CombatResolver.IsShotLegal` + `PredictShot` power the Attack scorer with no side effects and no RNG
- ADR-0009 (Campaign) — sets per-operation personality mix, difficulty, and escalation on the planner (not yet written)
- `design/gdd/ai-system.md` — source rules; open questions on the 100 ms budget (spike), `Score_sur` table sharing, "Why?" localization, and Veteran save/load persistence carried forward
