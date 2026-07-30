# ADR-0006: Turn Structure Phase Pipeline

## Status
Accepted — **Amended 2026-07-10 (IGOUGO migration)**, **Amended 2026-07-30 (AP → MP + Action Token)**

> **Amendment 2026-07-30 — Action Points removed; split into MP + one Action Token.** The unified per-class **AP budget is deleted**. Movement, hull rotation and ammo switching are paid from **MP** (Light 3 / Medium 2 / Heavy 1 — the former Max Move values, which the MP budget absorbs); everything a tank *does* — Shoot, Ambush, Push, Extinguish, Field repair — is paid from **one Action Token per activation** (the former shot cap, generalised). **Turret rotation is free and unlimited.** The two budgets are independent and never convert in either direction. Implementation-visible consequences: `GameConfig.TankClasses.*.ActionPoints` → `MovementPoints`; `max_shots_per_turn` → `action_tokens_per_turn`; rejection reasons `InsufficientAp`/`ShotCapReached` → `InsufficientMp`/`NoActionTokenRemaining`/`TokenRestricted`/`Impassable`/`TrenchArcBlocked`; a new **difficult-entry** acceptance branch (rule 6) is required or a 1-MP Heavy can never enter a 2-MP foundation; status MP penalties floor at **0** (was an AP floor of 1) because the token guarantees the unit can still act. The canonical model is `design/gdd/turn-structure.md` §Core Rules 5/6/6a and its Design History note. See also the matching amendment in ADR-0007 and the ADR-0014 note on restricted bonus tokens.

> **Amendment 2026-07-10 — Initiative removed, IGOUGO adopted.** The per-unit **Initiative** phase/system referenced throughout this ADR has been **removed**. Turn order is now **parameterized IGOUGO**: each round runs a Player side-phase and an Enemy side-phase (order set by the data-driven `first_mover` ∈ {`player_always`, `attacker`, `alternating`}, default `player_always`); within a side's phase the controller freely orders its own tanks (no computed queue). The canonical model is `design/gdd/turn-structure.md`: **four** phases — Side Phases → Phase 1a Reaction Fire (resolves after EACH side-phase, i.e. twice/round) → End-of-Turn → New Round. Consequences for this ADR: the `RoundPhase` enum drops `Initiative`; `Initiative.RecalculateQueue` and all "consume the ordered queue" language are void; the Reaction Fire class-order tie-break is now ascending `deployment_index` (not initiative); the Tactician queue-reorder (TR-016) is replaced by **Overwatch Redirect** (re-trigger a radius-3 ambushing ally's Reaction Fire check). This banner supersedes the inline initiative content below; the GDD is authoritative. (Also corrects the stale `SPG`/4-class Reaction-Fire order to Light → Medium → Heavy.)

## Date
2026-05-30

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Godot 4.6 |
| **Domain** | Core |
| **Knowledge Risk** | LOW (for the logic core) — `TurnOrchestrator` is pure C# in `IronHex.Core` with zero `Godot.*` imports; post-cutoff engine changes (4.4–4.6) touch only Godot API surface and are invisible to this assembly |
| **References Consulted** | `docs/engine-reference/godot/VERSION.md`, `docs/engine-reference/godot/breaking-changes.md`, `docs/engine-reference/godot/deprecated-apis.md` |
| **Post-Cutoff APIs Used** | None in the simulation core. Presentation-side only: the optional campaign "Turn Timer" modifier uses `SceneTree.CreateTimer()` (`SceneTreeTimer`) — unchanged in 4.4–4.6 — and is explicitly excluded from the deterministic core (see Decision §8). |
| **Verification Required** | (1) Confirm `src/Core/IronHex.Core.csproj` has no `Godot.NET.Sdk` / `GodotSharp` reference (reiterates ADR-0002). (2) Confirm `Pcg32` state is captured **by value** in `TurnSnapshot` (it is a `readonly struct` per ADR-0002 — verify the snapshot field is not a reference). (3) If Android is a target, the `.NET 9` TFM requirement (ADR-0004) applies project-wide. (4) Verify the Presentation Turn-Timer adapter gates its `EndActiveTurn(TimeExpired)` call against re-entrancy (do not call while the orchestrator is mid-phase-chain). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (HexCoord — fire axis, occupancy log, deployment-zone membership), ADR-0002 (POCO boundary, synchronous pipeline, `Pcg32`, `BattleState`), ADR-0003 (raises `TurnStarted`/`TurnPhaseChanged`/`TurnEnded`/`BattleEnded` via `ISimulationEventBus`), ADR-0005 (MP budgets + turn-limit/action-cost values via `GameConfig`) |
| **Enables** | ADR-0007 (Combat Resolution — invoked by Phase 2 shots, Phase 3 reaction fire, Phase 4 fire ticks), ADR-0008 (AI — consumes Phase 2 rules and the MP / Action-Token mechanism), ADR-0009 (Campaign — receives the battle-end handoff) |
| **Blocks** | All turn-structure implementation stories; reaction-fire, ambush, win-condition, and retreat stories cannot begin until this ADR is Accepted |
| **Ordering Note** | Requires a **`TurnConfig` section to be added to ADR-0005's `GameConfig`** (turn limits per mode, `koth_hold_turns_n`, action costs, `action_tokens_per_turn`, `hull_rotation_mp_cost`, dead-tie metric ordering). ADR-0005's current `GameConfig` record omits this. Track as a follow-up edit to ADR-0005 before either reaches Accepted. Separately, this ADR's Driver-Stepped Interface (§2) was extended on 2026-05-31 to expose `EnumerateLegalActions(int unitId)` (stable order) and `GetVisibleView(int faction)` (immutable fog partition) for ADR-0008; both must land before ADR-0008 reaches Accepted. |

## Context

### Problem Statement
Every round of Iron Hex resolves through five sequential phases (Initiative → Tank Turns → Reaction Fire → End-of-Turn Effects → New Round). The turn-structure GDD specifies the rules of each phase, the per-class MP economy plus the one-Action-Token-per-activation rule, ambush/reaction-fire commitment, four win conditions with hard turn limits, and a deterministic retreat/recovery handoff to the Garage. ADR-0002 already mandated that this pipeline be **synchronous, ordered, single-RNG-stream** — but it deliberately left the *content* of the pipeline to this module ADR.

Without a formal pipeline ADR: phase ordering drifts (especially the Phase 4 sub-order, which is order-sensitive — fire ticks, terrain spread, status decrement, and victory check must not interleave), two-currency enforcement becomes inconsistent, the ambush trigger's "entry event vs current presence" subtlety gets implemented wrong, and the battle-end contract to Garage is undefined. This ADR defines the orchestrator's architecture, its phase contracts, and how it crosses to other systems.

### Constraints
- **POCO boundary** (ADR-0002): `TurnOrchestrator` lives in `IronHex.Core` — no `using Godot;`; headlessly unit-testable
- **Synchronous, no async** (ADR-0002 `async_in_simulation` forbidden): all phase transitions are a synchronous call graph
- **Single RNG stream** (ADR-0002): Phase 4 fire-spread D6 consumes the one battle `Pcg32` in a fixed order
- **Events not calls** (ADR-0003): the orchestrator raises turn events via the bus; it never references a Presentation node
- **Data-driven** (ADR-0005 `hardcoded_gameplay_values` forbidden): MP budgets, turn limits, action costs, `koth_hold_turns_n`, and dead-tie metric ordering all load from `GameConfig`
- **HexCoord positions** (ADR-0001 `non_hexcoord_position_types` forbidden): fire axis, occupancy log, and deployment-zone tests use `HexCoord`
- **Player input mid-phase**: Phase 2 must pause for player/AI action input — the orchestrator cannot run-to-completion through Phase 2

### Requirements
- Execute five phases in strict order; no phase begins before the previous fully resolves
- Initiative order fixed for the round; destroyed tanks skipped; no mid-round reorder (except the Tactician early-activation)
- Transactional two-currency enforcement: `mp_remaining >= 0` invariant and a separate Action-Token invariant; an unaffordable action is rejected with no state mutation, and the rejection reason names which currency was missing
- **Per-activation Action Token** (turn-structure.md rule 6a; shot cap added 2026-07-10, generalised to the token economy 2026-07-30): a token action (Shoot / Ambush / Push / Extinguish / FieldRepair) is rejected with no mutation once no matching token remains — `Reason=NoActionTokenRemaining`, or `Reason=TokenRestricted` when the only remaining token is a restricted bonus token for a different action. Rejection is independent of `mp_remaining`. The base count is a uniform `1`; restricted bonus tokens (+1 Shoot-only from Autoloader/Rapid Fire, +1 Push-only from Ram, +1 Ambush-only from Fortress) are flat deltas baked into the unit's combat state by ADR-0014. The counter lives in **battle state**, is reset at Phase 3 (round start), and is **not** incremented by Reaction Fire (the token was already spent at Ambush declaration). This is the primary IGOUGO alpha-strike safeguard.
- Ambush snapshots ammo + fire-axis at declaration; declaring **spends the Action Token** to reserve the shot (Ambush = defer the shot; a tank cannot fire this turn and also ambush without the Autoloader's Shoot-only bonus token, or Fortress's Ambush-only one — turn-structure rule 13a)
- **Reaction Fire is an INTERRUPT (timing revised 2026-07-12):** it triggers **the moment** an enemy MOVES INTO a hex on a locked axis (in range + LOS) — resolved mid-movement, per step, not in a deferred end-of-side-phase pass. The shot resolves at that crossing hex using the target's position + facing at that step (so the struck face is the real crossing geometry). **A surviving mover then continues its remaining path** (drive-through is a conscious risk, not a stop); a destroyed/disabled mover halts. Allies never trigger and are never hit.
- When several ambushers cover the same crossing hex they fire Light → Medium → Heavy, tie-broken by ascending `deployment_index` (lower first), each at most once. An ambush that fires is spent immediately; an ambush never crossed **expires at the end of the opposing side's phase** (one-round commitment, no standing overwatch).
- **Single implementation (unified 2026-07-12):** the interrupt model is the ONLY reaction-fire path. Primitives: `FindCoveringAmbushers(moverId)` (enemy ambushers covering the mover's current hex, class-ordered) and `ResolveAmbushReaction(ambusher, target)` (locked shell, spends the ambush). `ResolveCrossingInterrupt(moverId)` bundles them for non-animated callers (headless runner, tests); the interactive scene interleaves the same primitives with per-shot animation and resumes the mover's path on survival. `ExpireAmbushes(side)` clears un-fired ambushes at the boundary. The old batched `ResolveReactionFire`/`FindReactionCrossing` (trail scan at the side-phase boundary) has been **removed** — no more scene↔sim divergence. The headless AI never declares ambush, so the runner never fires a reaction (it only calls `ExpireAmbushes`), but the model is uniform.
- Four win conditions evaluated every Phase 4; hard turn limit checked after; dead-tie resolved by a deterministic, traceable secondary metric
- Retreat defers battle-end by one round; disabled-tank recovery is deterministic by deployment-zone membership
- Battle-end hands off outcome + Retreat-Pending + Disabled records (with `HexCoord` + trophy eligibility) to Garage
- Full turn state is snapshot/restorable for save/load (ADR-0004), including `Pcg32` state

## Decision

`TurnOrchestrator` — a `sealed` POCO class in `IronHex.Core` — owns the round pipeline as a **synchronous, driver-stepped state machine**. It is constructed once per battle, injected with `GameConfig`, the `Pcg32` instance, the `SimulationEventBus`, and read access to the other Core systems (Initiative, Combat, Terrain). It is never a `GodotObject`.

### 1. Phase State Machine

```csharp
namespace IronHex.Core;

// AMENDED 2026-07-10 (IGOUGO): Initiative phase removed. Phase 1 is now a pair of side-phases
// (Player, Enemy) ordered by first_mover; Reaction Fire resolves after EACH side-phase.
public enum RoundPhase { SidePhase, ReactionFire, EndOfTurn, NewRound }
// (was: { Initiative, TankTurns, ReactionFire, EndOfTurn, NewRound })
```

The five phases resolve in strict order. **Phases 1, 3, 4, 5 run to completion synchronously** when triggered. **Phase 2 (TankTurns) is input-driven**: the orchestrator stops and waits for the active unit's action commands, advancing to the next unit only when the current unit's turn ends. After an active unit ends its turn, the orchestrator either advances to the next unit in the queue (still Phase 2) or, if the queue is exhausted, auto-runs Phases 3 → 4 → 5 → 1 to completion and stops at the first active unit of the new round (or at a `BattleEnded`).

### 2. Driver-Stepped Interface (no game-loop tick drives the sim)

The Presentation input adapter calls these methods; nothing polls the orchestrator per frame.

```csharp
public sealed class TurnOrchestrator
{
    public RoundPhase CurrentPhase { get; private set; }
    public int RoundNumber { get; private set; }
    public int? ActiveUnitId { get; private set; }   // set only during TankTurns

    public void StartBattle(in BattleSetup setup);   // seeds Pcg32, runs Phase 1 of round 1, stops at first active unit

    // Phase 2 command intake (transactional)
    public ActionResult TrySubmitAction(in TurnAction action);
    public void EndActiveTurn(EndTurnMode mode);      // advances to next unit, or auto-runs P3→P4→P5→P1

    // ── AI consumption surface (added 2026-05-31 for ADR-0008) ──────────
    /// <summary>The full legal action set for one unit this turn, fog-filtered to
    /// that unit's faction visibility (no candidate exposes hidden ammo / Action-Token state /
    /// pre-reveal crew/upgrade state). Enumeration order is STABLE and documented
    /// (see "Stable enumeration-order guarantee" below) — ADR-0008 beam selection and
    /// its index-order tie-break depend on it.</summary>
    public IReadOnlyList<TurnAction> EnumerateLegalActions(int unitId);

    /// <summary>Per-faction fog-of-war partition (TR-009). An immutable value snapshot —
    /// safe to read from a background AI thread without locking — exposing only
    /// fog-permitted data (positions, classes, HP, visible status) and never hidden
    /// data (loaded ammo, Action-Token state / ambush posture, pre-reveal crew skills/upgrades).
    /// Defined in IronHex.Foundation and owned by ADR-0008; ADR-0006 only produces it.</summary>
    public VisibleBattleView GetVisibleView(int faction);

    // Crew Tactician early-activation (once per battle — see §7)
    public bool TryUseTactician(int tacticianUnitId, int targetAllyUnitId);

    // Save/Load (ADR-0004)
    public TurnSnapshot CaptureState();
    public void RestoreState(in TurnSnapshot snapshot);
}

public readonly record struct TurnAction(
    TurnActionType Type, int UnitId, HexCoord? TargetHex, int? Axis, AmmoType? Ammo);

public enum TurnActionType { Move, RotateHull, RotateTurret, Shoot, Push, ChargePush, Extinguish, EnterWater, FieldRepair }

public readonly record struct ActionResult(bool Accepted, int ApRemaining, ActionRejectReason Reason);
public enum ActionRejectReason { None, InsufficientAp, IllegalTarget, OutOfRange, WrongPhase, NotActiveUnit, ShotCapReached }

public enum EndTurnMode { SpendRemaining, EndEarly, Ambush, Retreat, TimeExpired }
```

`TimeExpired` is the entry point used by the optional campaign Turn-Timer modifier (§8); the core treats it like `EndEarly`. The 90s countdown itself lives in Presentation and never enters the core.

**Stable enumeration-order guarantee (ADR-0008 dependency).** `EnumerateLegalActions` returns candidates in a fixed, deterministic order that is independent of run, hardware, or hash-set iteration. The canonical order is lexicographic over:

1. `TurnActionType` (enum declaration order: Move, RotateHull, RotateTurret, Shoot, Push, ChargePush, Extinguish, EnterWater, FieldRepair)
2. `TargetHex` in axial coordinates — `q` ascending, then `r` ascending (null sorts first)
3. `Axis` ascending (null sorts first)
4. `Ammo` in enum order (null sorts first)

This stability is a **hard contract**, not an implementation convenience: ADR-0008's beam selection (`OrderByDescending(U).Take(K)` on a stable input) and its "higher `Score_att`, then index order" tie-break are non-deterministic without it, which would break deterministic replay and save/load. An integration test asserts identical enumeration (and therefore identical AI decisions) across runs with the same seed.

`EnumerateLegalActions(unitId)` is **fog-filtered to the unit's faction**: it never returns an action whose legality or target depends on data the faction cannot see. This keeps fog-of-war enforcement on a single surface — the same partition exposed by `GetVisibleView` — so ADR-0008's "single enforcement point (TR-ai-006)" claim holds literally. `VisibleBattleView` is an immutable value snapshot holding no live `BattleState` references; ADR-0008 deep-clones it (`view.ToBattleState().DeepClone()`) for sandbox projection, and Presentation reads it from a background thread (see ADR-0008 frame-hitch mitigation) without locking.

### 3. Transactional Two-Currency Enforcement (MP + Action Token)

> **Amended 2026-07-30 (AP → MP + Action Token).** The unified AP budget is removed. `TrySubmitAction` now validates against **two independent budgets** that never convert into one another. See `turn-structure.md` Design History for the design rationale.

```
mp_available  = max(0, mp_budget + road_bonus − status_penalty)      status floor is 0, not 1
mp_remaining  = max(0, mp_available − Σ mp_cost(moves+hull_rotations) − forest_penalty)
                                                                     invariant: mp_remaining >= 0
tokens_spent  ≤ 1 + Σ restricted_bonus_tokens                        invariant: token economy (RF exempt)
```

`TrySubmitAction` is **side-effect-free on rejection**. Validation is a two-branch dispatch on the action's currency:

- **MP actions** (Move, RotateHull, SwitchAmmo): compute `mp_cost` from `TurnConfig` action costs + `terrain.md` foundation costs, with class waivers from `tank-classes` (Medium free ammo switch, Light free **first hull** rotation). If `mp_cost > mp_remaining` return `Accepted=false, Reason=InsufficientMp` with **no state mutation**.
  - **Difficult-entry exception** (turn-structure rule 6): if `mp_spent_this_activation == 0`, a Move into a *passable* hex is accepted regardless of cost and sets `mp_remaining = 0`. Deep water is impassable and is still rejected (`Reason=Impassable`). Without this branch a 1-MP Heavy could never enter a 2-MP foundation.
  - **Forest penalty ordering matters:** `forest_penalty` is subtracted *after* the entry is applied, not from `mp_available` before it. Applying it first makes the entry itself unaffordable for a 1-MP Heavy.
- **RotateTurret**: **always accepted** (cost 0, unlimited) unless blocked by the Trench arc restriction (`Reason=TrenchArcBlocked`). It touches neither budget.
- **Token actions** (Shoot, Ambush, Push, Extinguish, FieldRepair): if no token remains, reject with `Reason=NoActionTokenRemaining` — **regardless of `mp_remaining`**. If a token remains but is a *restricted* bonus token whose permitted action does not match, reject with `Reason=TokenRestricted` and report the permitted action so Presentation can explain the refusal (ADR-0015 / `hud.md` requires the reason, not just the refusal).

`mp_budget` per class comes from `GameConfig.TankClasses.*.MovementPoints` (ADR-0005 — **renamed from `ActionPoints`**; ADR-0005's `GameConfig` record must be updated in the same change). The base token count is a uniform `1` and is **not** a per-class config value; restricted bonus tokens are flat deltas baked into the unit's combat state at battle setup by ADR-0014 (Autoloader/Rapid Fire → Shoot-only, Ram → Push-only, Fortress → Ambush-only).

**Invariant worth asserting in tests:** no code path may convert MP into a token action or a token into movement. A unit at `mp_remaining == 0` with an unspent token must still enumerate every token action as legal.

### 4. Phase 4 — Deterministic Sub-Order (this ADR is authoritative)

The end-of-turn pipeline is order-sensitive. The canonical sub-order is:

```
Phase 4 — End-of-Turn Effects
  1. Combat fire effects   — each burning tank takes fire damage; burn-counter++;
                             auto-detonation if burn_turn == 3 (chain via Combat, ADR-0007);
                             may transition units Disabled/Destroyed
  2. Terrain tick          — fire spread (Pcg32 D6 per adjacent flammable hex, fixed iteration order),
                             smoke counter−−, burning-rubble counter−−, flood-wave advance
                             (invoked by Turn; per-effect RULES owned by Terrain)
  3. Status decrement      — status-effect lifetimes decrement (Combat-owned content)
  4. Victory check         — evaluate all 4 win conditions; first true ends the battle
  5. Turn-limit check      — if round_counter > turn_limit_for_mode and no winner, resolve by progress (§6)
```

**~~Initiative recomputation is Phase 1 of the next round~~ — VOID (IGOUGO, 2026-07-10).** There is no initiative to recompute. New Round simply restores MP and the Action Token and returns to the side-phases; if `first_mover = alternating` the first-acting side flips. `architecture.md` Data-Flow Scenario 2 (initiative recalc) is likewise void and should be updated to the IGOUGO model.

### 5. Ambush & Reaction Fire (Phases 2–3)

- **Declaration (Phase 2)**: `EndActiveTurn(Ambush)` requires an unspent (or Ambush-permitted) Action Token, **spends it**, and snapshots `ammo_locked` and `fire_axis_locked` (a `HexCoord` ray from turret facing at declaration). ~~converts `ap_remaining` → `reaction_ap`~~ — **VOID**: Reaction AP was removed 2026-07-12 and AP itself 2026-07-30. There is no reserve; the spent token *is* the held shot, and leftover `mp_remaining` is forfeited and irrelevant to whether the reaction fires.
- **Occupancy log**: during Phase 2 the orchestrator records `enemy_in_fire_axis_this_round` per ambusher — the trigger is the **entry event**, not current presence at Phase 3.
- **Resolution (Phase 1a, after each side-phase)**: ambushers fire in fixed class order **Light → Medium → Heavy**, tie-broken by ascending `deployment_index` (lower first). Each shot **re-validates the target at resolution time**: if the triggering enemy was removed from the locked axis (destroyed/pushed/displaced) the ambusher does not fire and the token spent at declaration is simply wasted; if the target is now Disabled, the shot resolves as a finishing shot (Disabled → Destroyed, per ADR-0007). Trigger evaluated against the locked axis; shot resolved against current (post-free-rotation) axis. Shot resolution delegates to Combat.

### 6. Win Conditions, Turn Limit & Dead-Tie

Four win conditions (KotH consecutive-hold, Breakthrough line-cross, Supply Lines capture ownership, Annihilation) are evaluated every Phase 4 step 4; "held" requires an **Active (HP>0)** occupant at the check instant. Turn limits per mode (`6/7/8`) come from `TurnConfig`. On limit reached with no winner, resolve by win-condition progress.

**Dead-tie resolution (supersedes the GDD's "player loss" ruling):** when progress is exactly equal, break the tie by a **deterministic, traceable secondary-metric chain**, defined in `TurnConfig.DeadTieMetricOrder`:
1. Greater total enemy HP destroyed wins
2. else greater cumulative damage dealt wins
3. else (all metrics equal) defender (AI) holds the field — the documented final fallback

This makes the outcome traceable to in-battle performance (resolving CD concern QQ-03 / S-4: "every loss is traceable to a decision"), rather than an arbitrary defender-favored loss. The battle outcome remains `Victory` or `Defeat` — no `Draw` outcome is introduced, so the Turn → Garage contract is unchanged.

### 7. Tactician Early-Activation (Crew, QQ-04 / S-9)

`TryUseTactician` performs a **single in-round queue reorder** with a once-per-battle guard: remove one **not-yet-acted, non-ambushing** ally from its later queue position and insert it immediately after the Tactician's tank. This is an **early activation, not an additional one** — the moved ally still acts exactly once this round. Rejects (returns `false`) if: the ally has already acted, the ally is in Ambush, or the Tactician charge is spent.

### 8. Battle-End Handoff & Turn-Timer Exclusion

On a win condition / turn-limit resolution / retreat resolution, the orchestrator raises `BattleEndedEvent` and produces a `BattleResult` for Garage (ADR-0009):

```csharp
public readonly record struct BattleResult(
    BattleOutcome Outcome,                 // Victory | Defeat (Retreat resolves to one of these)
    int FinalRound,
    IReadOnlyList<DisabledUnitRecord> DisabledUnits,   // UnitId, HexCoord, OwnerFaction, TrophyEligible
    IReadOnlyList<int> RetreatPendingUnitIds);
```

Retreat (`EndActiveTurn(Retreat)`) is **free in both currencies** (amended 2026-07-30 — it cost 1 AP), flags Retreat-Pending, and defers battle-end by exactly one round. Disabled-tank recovery is deterministic: `recovered = disabled.Hex ∈ player_deployment_zone` (a `HexCoord` set test); Active tanks always recovered.

**Turn Timer exclusion:** the optional campaign "Turn Timer" modifier (90s real-time per-tank) is a **Presentation concern**. The core orchestrator never reads wall-clock time. Presentation owns a `SceneTreeTimer` (`GetTree().CreateTimer(90.0)`); on timeout it calls `EndActiveTurn(TimeExpired)`. The Presentation adapter must gate this call so it never fires while the orchestrator is mid-phase-chain.

### Architecture Diagram

```
Presentation (IronHex.Presentation — Godot)
  InputAdapter ──TrySubmitAction / EndActiveTurn──┐
  TurnTimer (SceneTreeTimer, optional) ──TimeExpired──┤   (no wall-clock enters the core)
══════════════ DETERMINISM BOUNDARY ════════════════│═══════════════════════════
  IronHex.Core                                       ▼
  ┌─────────────────────────────────────────────────────────────────────┐
  │  TurnOrchestrator (sealed POCO)                                      │
  │   RoundPhase FSM: SidePhase(Player/Enemy)→ReactionFire→EndOfTurn→NewRound│
  │   • P1: side-phases by first_mover; controller freely orders own tanks│
  │   • P2: input-driven MP + token economy; ambush decl. + occupancy log │
  │   • P3: reaction fire (class order, re-validate) → Combat.ResolveShot │
  │   • P4: fire tick → terrain tick (Pcg32) → status−− → victory → limit │
  │   • P5: round++, MP + token restore → back to P1                     │
  │   raises TurnStarted/TurnPhaseChanged/TurnEnded/BattleEnded (bus)    │
  └───────────┬─────────────────────────────┬───────────────────────────┘
        reads │ Combat, Terrain              │ consumes GameConfig.TurnConfig (incl. first_mover) + TankClasses
              ▼                               ▼
  IronHex.Foundation: HexCoord, Pcg32, event payloads, TurnSnapshot
```

## Alternatives Considered

### Alternative 1: Synchronous explicit phase state machine, driver-stepped *(chosen)*
- **Description**: `TurnOrchestrator` holds an explicit `RoundPhase`; Phases 1/3/4/5 run to completion; Phase 2 yields to external command intake.
- **Pros**: Deterministic, headless-testable, aligns with ADR-0002; explicit phase order is auditable; save/restore is a trivial snapshot of the FSM state.
- **Cons**: The orchestrator surface has several entry methods; the "auto-run subsequent phases after the last unit acts" logic needs careful boundary handling.
- **Rejection Reason**: Not rejected — this is the decision.

### Alternative 2: Coroutine / async phase driver
- **Description**: Model the round as an `async` method that `await`s player input between actions.
- **Pros**: Reads top-to-bottom as a linear script; no explicit FSM state.
- **Cons**: Introduces `async/await` into the simulation core. Execution order across awaits is scheduler-dependent; save/load mid-await is intractable.
- **Rejection Reason**: Violates the registered forbidden pattern `async_in_simulation` (ADR-0002). Non-deterministic and non-snapshottable.

### Alternative 3: Event-driven phase auto-advance
- **Description**: Each phase completion raises an event; a listener triggers the next phase.
- **Pros**: Loose coupling; phases are independent handlers.
- **Cons**: Re-entrancy risk (a phase-complete handler raising the next phase during dispatch) — directly hits the `reentrant_event_dispatch` guard (ADR-0003). Ordering becomes implicit and hard to audit; a dropped/duplicated event corrupts the round silently.
- **Rejection Reason**: Conflicts with the ADR-0003 re-entrancy policy and makes the deterministic ordering implicit rather than explicit.

## Consequences

### Positive
- Phase ordering — especially the order-sensitive Phase 4 sub-pipeline — is explicit, single-sourced, and unit-testable headlessly
- Transactional two-currency enforcement gives a clean, side-effect-free validation point that Presentation can also use for previews — and because rejection reasons name the missing currency, the HUD can explain a refusal before the tap (`hud.md` requires this)
- Dead-tie resolution is now deterministic and traceable, resolving a Creative Director concern without adding a `Draw` outcome to downstream contracts
- The driver-stepped model keeps wall-clock time entirely out of the deterministic core; replay and save/load remain bit-identical
- Battle-end produces one well-defined `BattleResult` record for the Garage handoff — no scattered cross-system writes

### Negative
- **Requires extending ADR-0005's `GameConfig`** with a `TurnConfig` section (turn limits, `koth_hold_turns_n`, action costs, `DeadTieMetricOrder`). This is a follow-up edit to ADR-0005 and a `game-config.json` schema addition.
- **Supersedes a GDD rule**: the turn-structure GDD's "dead tie = player loss" must be updated to the secondary-metric chain (GDD sync required).
- The orchestrator's surface (multiple step methods + the auto-advance boundary) is more complex than a single `RunRound()` call — justified by the Phase 2 input requirement.
- **Adds an AI consumption surface** — `EnumerateLegalActions(int unitId)` (with a hard stable-ordering contract) and `GetVisibleView(int faction)` (immutable fog partition). The stable-order guarantee binds the orchestrator to a deterministic enumeration it must not casually change, since ADR-0008's determinism depends on it.

### Risks
- **Phase 2 auto-advance boundary bug**: incorrectly auto-running Phase 3 before the last unit truly ended, or failing to stop at the next active unit. *Mitigation*: GdUnit4 tests asserting `CurrentPhase`/`ActiveUnitId` after each `EndActiveTurn` across a full round, including destroyed-unit skips.
- **Pcg32 snapshot by reference**: if `TurnSnapshot` captured a reference to a live `Pcg32`, restore would not freeze RNG state. *Mitigation*: `Pcg32` is a `readonly struct` (ADR-0002); `TurnSnapshot` stores it by value — covered by a save/restore replay test.
- **Turn-Timer re-entrancy**: a `TimeExpired` call arriving mid-phase-chain. *Mitigation*: Presentation adapter gates the call; document the contract; the orchestrator may also assert it is in `TankTurns` when `TimeExpired` arrives.
- **Stray Godot reference in Core**: a `<ProjectReference>` to the Godot SDK would silently allow Godot calls. *Mitigation*: CI grep (ADR-0001/0002) + verify `IronHex.Core.csproj` has no Godot SDK reference.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `turn-structure.md` | Five strict sequential phases (TR-turn-structure-001) | `RoundPhase` FSM; P1/3/4/5 run-to-completion, P2 input-driven; no phase begins before prior resolves |
| `turn-structure.md` | Side-phase activation, destroyed skipped (TR-002) | AMENDED (IGOUGO): no computed queue — controller freely orders its own side's tanks; each acts once; destroyed units are never in the activation pool |
| `turn-structure.md` | Transactional two-currency enforcement, mp_remaining ≥ 0 + one Action Token (TR-003) | `TrySubmitAction` rejects unaffordable actions with no mutation and a currency-specific reason; MP budgets from `GameConfig.TankClasses.*.MovementPoints` |
| `turn-structure.md` | Immediate synchronous resolution, no queuing (TR-004) | Each action applied synchronously on accept before next command |
| `turn-structure.md` | Per-tank turn-level state machine (TR-005) | `EndTurnMode` + turn-state tracked distinct from HP state |
| `turn-structure.md` | Ambush snapshot/lock + held shot (TR-006) | `EndActiveTurn(Ambush)` spends the Action Token and locks ammo + `HexCoord` fire-axis; no AP/reaction reserve exists |
| `turn-structure.md` | Enemy occupancy log for reaction triggers (TR-007) | Per-round `enemy_in_fire_axis_this_round` log; trigger is the entry event |
| `turn-structure.md` | Reaction Fire fixed class order + revalidation (TR-008) | Light→Medium→Heavy, `deployment_index` tie-break, target re-validated at resolution; **interrupt timing** — fires the moment an enemy crosses, mover continues if it survives (revised 2026-07-12) |
| `turn-structure.md` | Fog-of-war visibility partition (TR-009) | `GetVisibleView(int faction)` returns an immutable per-faction `VisibleBattleView`; `EnumerateLegalActions(unitId)` is fog-filtered to the unit's faction. Single enforcement surface; AI consumes both (ADR-0008) |
| `turn-structure.md` | Four win conditions every Phase 4 (TR-010) | Victory check sub-step 4; Active-only "held" rule |
| `turn-structure.md` | Data-driven turn limits + dead-tie (TR-011) | `TurnConfig` limits; deterministic secondary-metric tie-break |
| `turn-structure.md` | Retreat defer + zone recovery (TR-012) | `EndActiveTurn(Retreat)` defers one round; `HexCoord` deployment-zone recovery test |
| `turn-structure.md` | Battle-end handoff to Garage (TR-013) | `BattleResult` record (outcome + disabled/retreat records with HexCoord + trophy eligibility) |
| `turn-structure.md` | Phase 4 invokes terrain/combat ticks (TR-014) | Phase 4 sub-order invokes Combat fire + Terrain tick; Turn owns ordering, others own rules |
| `turn-structure.md` | Turn values external (TR-015) | All values from `TurnConfig` in `GameConfig` |
| `turn-structure.md` | Tactician → Overwatch Redirect (TR-016, AMENDED) | AMENDED (IGOUGO): no queue reorder. `TryUseOverwatchRedirect` — once-per-battle, on finishing this tank's activation, re-triggers a radius-3 ambushing ally's Reaction Fire check |
| `crew-system.md` | Overwatch Redirect / Instinct pipeline split (TR-crew-system-011) | Overwatch Redirect hooks Reaction Fire timing (Phase 1a); Instinct's declaration/execution split deferred to ADR-0013/0007 |
| ~~`initiative.md`~~ | ~~Queue handoff (TR-initiative-007)~~ | **VOID (IGOUGO, 2026-07-10):** the Initiative system/GDD was deleted; there is no ordered queue to hand off |

## Performance Implications
- **CPU**: The orchestrator is integer/branch logic. A full round for 3–8 tanks is well under the 16.6 ms frame budget; phases run between frames on player input, not per-frame. Phase 4 fire-spread is O(burning-hexes × 6) Pcg32 draws.
- **Memory**: `TurnOrchestrator` holds FSM scalars + the per-round occupancy log (a few `HexCoord` sets) — negligible. `TurnSnapshot` is one record allocated at save time.
- **Load Time**: Zero — pure code.
- **Network**: Not applicable (single-player).

## Migration Plan
No existing code. Greenfield. Implementation order:
1. Add `TurnConfig` (turn limits, `koth_hold_turns_n`, action costs, `DeadTieMetricOrder`) to `GameConfig` (edit ADR-0005 + `game-config.json` + `ConfigLoader.Validate`)
2. Create `src/Core/Turn/RoundPhase.cs`, `TurnAction.cs`, `EndTurnMode.cs`, `BattleResult.cs`
3. Create `src/Core/Turn/TurnOrchestrator.cs` — phase FSM, MP + Action-Token enforcement, ambush log, Phase 4 sub-pipeline, win/turn-limit/dead-tie, Tactician, battle-end handoff, plus the AI surface (`EnumerateLegalActions` with the stable canonical order, `GetVisibleView` producing an immutable fog partition for ADR-0008)
4. Create `src/Foundation/Persistence/TurnSnapshot` DTO (ADR-0004 context) — `Pcg32` by value
5. Wire `RaiseTurnStarted/TurnPhaseChanged/TurnEnded/BattleEnded` through the bus
6. Presentation: input adapter calling `TrySubmitAction`/`EndActiveTurn`; optional `SceneTreeTimer` Turn-Timer adapter
7. GdUnit4 headless tests: phase ordering, MP rejection, token rejection (incl. restricted-token mismatch), difficult-entry acceptance, 0-MP-unit-still-acts, ambush entry-event trigger, reaction-fire order + revalidation, dead-tie metric chain, retreat recovery, save/restore replay

## Validation Criteria

| Test | Expected Result |
|------|----------------|
| Five phases resolve in order; no phase starts before prior completes | Headless FSM test passes |
| Move/RotateHull with `mp_cost > mp_remaining` (and MP already spent) | Rejected; MP + state unchanged (`Accepted=false, InsufficientMp`) |
| Move with `mp_cost > mp_remaining` but `mp_spent_this_activation == 0`, hex passable | **Accepted**; `mp_remaining` set to 0 (difficult entry, rule 6). Deep water still rejected (`Impassable`) |
| RotateTurret at any point, any remaining budgets | Accepted (free, unlimited) unless the unit is in a Trench and the target direction is outside its 3-direction arc (`TrenchArcBlocked`) |
| Token action with `mp_remaining == 0` but token unspent | **Accepted** — the currencies are independent; a pinned unit still shoots |
| Token action while holding only a restricted bonus token for a different action | Rejected; state unchanged (`Accepted=false, TokenRestricted`, permitted action reported) |
| Second Shoot with the token already spent, MP remaining | Rejected; state unchanged (`Accepted=false, NoActionTokenRemaining`) — the token economy, not MP, blocks it |
| Reaction Fire shot by an ambusher who already fired its turn-shot | Allowed — RF does not read/increment `shots_fired_this_turn` |
| Tank destroyed mid-round | Acting queue order unchanged; destroyed unit skipped |
| Ambush: enemy enters axis Phase 2, leaves before Phase 3 | Ambusher does NOT fire; reaction_ap wasted |
| Ambush: enemy enters axis, still present | Ambusher fires; resolution order Light→Medium→SPG→Heavy |
| Two ambushers, first disables target | Second resolves as finishing shot (Disabled→Destroyed) |
| Turn limit reached, progress tied on primary | Resolves by enemy-HP-destroyed, then damage dealt, then defender |
| Tactician on already-acted / ambushing ally | Returns `false`; queue unchanged |
| Tactician valid use | Ally moved to act after Tactician; acts exactly once; charge spent |
| Retreat declared | Battle ends exactly one round later; disabled recovery by deployment zone |
| `RestoreState(CaptureState())` mid-round | Identical phase, queue, MP, token state (incl. restricted bonus tokens), ambush, RNG state; replay bit-identical |
| `EnumerateLegalActions(unitId)` called twice, same state | Identical ordered sequence (stable canonical order); AI decisions reproducible |
| `EnumerateLegalActions(unitId)` for an enemy faction unit | No candidate references hidden data (ammo / Action-Token state / pre-reveal crew/upgrades) |
| `GetVisibleView(faction)` | Immutable snapshot; exposes only positions/classes/HP/visible-status; no hidden fields |
| `IronHex.Core` compiled in isolation | No GodotSharp reference; `dotnet test` headless passes |

## Related Decisions
- ADR-0001 — `HexCoord` for fire axis, occupancy log, deployment-zone membership
- ADR-0002 — synchronous pipeline, `Pcg32`, POCO boundary that this orchestrator obeys
- ADR-0003 — raises `TurnStarted`/`TurnPhaseChanged`/`TurnEnded`/`BattleEnded`; note `BattleOutcome.Draw` remains unused under the current dead-tie ruling
- ADR-0005 — **must be extended with a `TurnConfig` section** (turn limits, action costs, dead-tie metric order)
- ADR-0007 (Combat Resolution) — invoked by Phase 2 shots, Phase 3 reaction fire, Phase 4 fire ticks (not yet written)
- ADR-0008 (AI Decision System) — consumes `EnumerateLegalActions(unitId)` (stable order) and `GetVisibleView(faction)` (immutable fog partition) added to §2; depends on the stable-ordering guarantee for deterministic planning
- ADR-0009 (Campaign) — consumes the `BattleResult` handoff (not yet written)
- `design/gdd/turn-structure.md` — source rules; its "dead tie = player loss" line is superseded by §6 (GDD sync required)
- `architecture.md` Data-Flow Scenario 2 — should be corrected: initiative recompute is Phase 1, not Phase 4
