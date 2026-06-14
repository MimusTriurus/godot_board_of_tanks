# Architecture Review Report — Iron Hex

> **Date:** 2026-05-31 · **Engine:** Godot 4.6 · C# (.NET 8+)
> **Mode:** `/architecture-review full` (re-run) · **GDDs Reviewed:** 10 · **ADRs Reviewed:** 7 (all Status: **Proposed**)
> **Verdict:** **CONCERNS** — coverage rose from 16% → 44%; no Foundation mechanism broken, but one undetected cross-ADR type collision must be resolved before ADR-0003 / ADR-0007 reach Accepted.

---

## What changed since the prior review (2026-05-30)

The prior run (5 ADRs) was 21 ✅ / 41 ⚠️ / 71 ❌. Since then this session wrote **ADR-0006 (Turn Structure Phase Pipeline)** and **ADR-0007 (Combat Resolution Pipeline)**, and **amended ADR-0005** with the `TurnConfig` + `CombatConfig` sections both new ADRs required (resolving both ordering notes). The TR registry (v2, 133 TRs from 10 GDDs) is unchanged — no requirements re-extracted, all IDs stable, no new or deprecated entries.

---

## Traceability Summary

| Status | Prior (5 ADRs) | **Now (7 ADRs)** | % |
|--------|----------------|------------------|---|
| ✅ Covered | 21 | **59** | 44% |
| ⚠️ Partial | 41 | **39** | 29% |
| ❌ Gap | 71 | **35** | 26% |
| **Total** | 133 | 133 | 100% |

### Per-System Coverage

| System | ✅ | ⚠️ | ❌ | Remaining cluster → needed ADR |
|--------|----|----|----|----|
| tank-classes | 10 | 2 | 0 | Bastion stance, per-class range / SPG-arc → refine ADR-0007 |
| terrain | 5 | 2 | **6** | dual-layer model, movement cost, 5 state machines, flooding, unit-coupling → **Terrain State Model ADR (unwritten)** |
| initiative | 5 | 4 | 0 | scoring-formula owner (InitiativeTracker), perf budgets |
| combat-system | 15 | 1 | 0 | animation budgets only → ADR-0010 |
| turn-structure | 14 | 2 | 0 | fog-partition detail → ADR-0008; Garage consumer → ADR-0009 |
| garage-supply | 2 | 6 | 6 | economy / repair / trophy / lifecycle → ADR-0009 |
| crew-system | 2 | 6 | 5 | crew model, ranks, brotherhood → ADR-0013 |
| upgrades-synergies | 1 | 4 | 8 | slot state machine, gating, auras → ADR-0014 |
| campaign-operations | 3 | 7 | 3 | state machine, branch flags, narrative → ADR-0009 / 0010 |
| ai-system | 2 | 5 | 7 | 3-layer AI, 100ms budget, planning → ADR-0008 |

**Combat (15/16) and Turn Structure (14/16) are now near-complete.** The 35 gaps cluster in five unwritten ADRs: Terrain State Model (Core — the only structural concern), ADR-0008 (AI), ADR-0009 (Campaign/Garage meta), ADR-0013 (Crew), ADR-0014 (Upgrades), plus presentation TRs awaiting ADR-0010.

---

## Cross-ADR Conflicts

### 🔴 Conflict A — ADR-0003 ↔ ADR-0007: event catalog collision (NEW · BLOCKING for those two ADRs)

- **Type:** Integration contract / data-type collision
- ADR-0003 is the declared *canonical* event catalog (15 events). ADR-0007 states "existing 15 events are **unchanged**; +11 new = 26 total." **That accounting is wrong** — ADR-0007 redefines events ADR-0003 already owns, and neither declares supersession of the other:

| ADR-0003 (canonical) | ADR-0007 (claims "new") | Problem |
|---|---|---|
| `ShotFiredEvent(AttackerId, TargetId, AttackerPos, TargetPos)` | `ShotFiredEvent(firer, target, axis, ammo, terminalStep)` | **Hard name collision** — two `ShotFiredEvent` structs in `IronHex.Foundation`, incompatible payloads → will not compile |
| `ShotResolvedEvent(...)` | `ShotPenetratedEvent(...)` | Competing "shot result" events; no supersession stated |
| `CritAppliedEvent(TargetId, CritRow, Effect)` | `CritRolledEvent(target, rawRoll, modifiedRoll, critEffect)` | Overlapping role |
| `CritEffect { TrackDisabled, GunDisabled, CrewInjured, AmmoExplosion, Fire, Immobilized }` | `CritEffect { None, Stunned, TrackDamaged, TurretLocked, Fire, GunDamaged, AmmoDetonation }` | **Two conflicting `CritEffect` enums** |
| `UnitDestroyedEvent`, `UnitStatusChangedEvent(AddedFlags, RemovedFlags)` | `UnitStateChangedEvent(old/newState, old/newHp)`, `StatusEffectAppliedEvent` / `StatusEffectClearedEvent` | Competing state/status models (flag-diff vs per-effect+duration) |

  Genuinely new and non-conflicting: `ShotRicochetedEvent`, `FireTickEvent`, `PushResolvedEvent`, `AmmoUsedEvent`, `AmmoDetonationEvent`.
- **Impact:** As written, both ADRs cannot be implemented together — duplicate Foundation type names and two `CritEffect` enums. Unlike Conflict B, this is an **undetected** collision, not a managed supersession.
- **Resolution options:**
  1. *(recommended)* ADR-0007 explicitly **supersedes ADR-0003's combat-event subset** (same pattern ADR-0003 used on ADR-0002's stub): adopt ADR-0007's richer payloads, delete the superseded ADR-0003 combat events + its `CritEffect` enum, update ADR-0003's catalog to reference ADR-0007 as the combat-event authority, and re-state the real total (≈ 15 − 5 superseded + 11 = ~21, not 26).
  2. Keep ADR-0003 names canonical; ADR-0007 renames its events/payloads and reuses ADR-0003's `CritEffect`.
- Either way, exactly one `ShotFiredEvent` and one `CritEffect` must survive, and ADR-0007's event count must be corrected.

### ⚠️ Conflict B — ADR-0002 ↔ ADR-0003: event stub supersession (carried, LOW)

Documented supersession; ADR-0003 migration step 6 already calls for annotating ADR-0002 §4 as illustrative. Outstanding as a doc edit only.

### ⚠️ Conflict C — ADR-0001/0002 (net8.0) ↔ ADR-0004 (net9.0): TFM (carried, CONCERN)

Still unresolved. ADR-0001/0002 scaffold `net8.0`; ADR-0004 mandates `net9.0` project-wide for Android 15+ (16KB pages). ADR-0006/0007 both footnote it. Engine specialist re-confirms: **must be settled before any ADR reaches Accepted** — single `net9.0` recommended.

### Minor — `BattleOutcome` enum
ADR-0003's `BattleEndedEvent` enum carries `Draw | TurnLimitReached`; ADR-0006 §6/§8 produces only `Victory | Defeat` and notes `Draw` stays unused. Dead enum values, not a conflict — trim when ADR-0003 is revised.

---

## ADR Dependency Order — clean DAG, no cycles

```
Foundation:        ADR-0001 Hex
  └ ADR-0002 Determinism (req 0001)
      ├ ADR-0003 Event Bus      (req 0001,0002)   ← reconcile combat events w/ 0007 before Accept
      ├ ADR-0004 Save/Load      (req 0001,0002)
      └ ADR-0005 Data Config    (req 0002)         ← must Accept before 0006/0007
          └ ADR-0006 Turn Pipeline   (req 0001,0002,0003,0005)
              └ ADR-0007 Combat Pipeline (req 0001,0002,0003,0005,0006)
```

⚠️ **All 7 ADRs are `Proposed`, none `Accepted`** → by project rule, no implementation may begin.

---

## GDD Revision Flags (Architecture → Design feedback)

ADR-0006 §6 **supersedes a turn-structure GDD rule**: the GDD's *"dead tie = player loss"* is replaced by a deterministic secondary-metric chain (`EnemyHpDestroyed → CumulativeDamage → DefenderHoldsField`). ADR-0006 itself flags "GDD sync required."

| GDD | Assumption | Reality (from ADR/engine-reference) | Action |
|-----|-----------|--------------------------------------|--------|
| turn-structure.md | "dead tie = player loss" | Deterministic secondary-metric chain — ADR-0006 §6 | Revise GDD |

**Applied this run:** `design/gdd/systems-index.md` Turn Structure status updated `In Review` → `Needs Revision` (2026-05-31).

ADR-0007 also notes an **open GDD question** — HE AoE splash value (full vs reduced `he_damage_base`) — an unresolved design question, not a contradiction; no status change for combat-system.md.

---

## Engine Compatibility — godot-specialist verdict: PASS with CONCERNS

| Check | Result |
|--|--|
| ADRs with Engine Compatibility section | 7 / 7 ✅ |
| Engine version agreement | All Godot 4.6 ✅ |
| `SceneTreeTimer` / `CreateTimer()` (ADR-0006) | Unchanged 4.4–4.6, usage correct ✅ |
| POCO boundary, no post-cutoff API in core | ✅ both ADRs |
| Deprecated API references | None ✅ |
| TFM consistency | ❌ net8.0 vs net9.0 (Conflict C) |

### Engine Specialist Findings (godot-specialist)
CONCERNS to fold in before Accepted:
1. **Assert** `CurrentPhase == TankTurns` inside `EndActiveTurn(TimeExpired)` — don't rely only on the Presentation re-entrancy gate (ADR-0006 §8).
2. `IReadOnlyBoardQuery.GetUnitsAtAdjacentHexes(HexCoord, int[])` signature is ambiguous — clarify input vs return semantics (ADR-0007 migration step 2).
3. Document `DecrementStatusEffects` as no-RNG / deterministic (ADR-0007 §2).
4. **`ShotResult.RicochetResult` field contradicts §8** — the resolver does not recurse the reflection axis, so the field is always null on `Ricocheted`. Remove it, or document that only `TurnOrchestrator` populates it before returning a compound result.
5. Declare `UnitCombatStateCapture` a `readonly record struct` so value-copy intent is type-enforced (ADR-0007 snapshot risk).

CONFIRMs: SceneTreeTimer correct for 4.6; POCO boundary makes all 4.4–4.6 breaking changes out of scope for Core/Foundation; off-thread Node-access risk correctly mitigated; `PredictShot` no-RNG structural guard valid; ADR-0006's Phase-1 initiative-recompute correction of `architecture.md` is accurate.

---

## Architecture Document Coverage (`architecture.md`)

Carried staleness: §6 ADR Audit still reads "0 of 88 covered" (7 ADRs now exist); Event Bus / Save-Load module sketches superseded by ADR-0003/0004; Data-Flow Scenario 2 places initiative recompute in Phase 4 — ADR-0006 §4 corrects it to Phase 1. Recommend an `architecture.md` refresh pass.

---

## Verdict: CONCERNS

- **Why not PASS:** 35 gaps remain (Terrain State Model is a Core-layer structural hole; AI / Campaign / Crew / Upgrades ADRs unwritten); the ADR-0003 ↔ 0007 event collision is real and currently undetected; net8/net9 unresolved; all ADRs still Proposed.
- **Why not FAIL:** No Foundation mechanism is broken; the event collision is a reconcilable supersession (same class as 0002 → 0003); Combat + Turn pipelines are now high-quality and near-complete. The remaining gaps are planned ADRs, not oversights.

### Blocking Issues to Clear Before a Pre-Production Gate
1. **Reconcile ADR-0003 ↔ ADR-0007 event catalog** (one `ShotFiredEvent`, one `CritEffect`; correct the count; declare supersession).
2. Resolve **net8.0 / net9.0 TFM** (Conflict C) — single `net9.0` recommended.
3. Write the **Terrain State Model ADR** (only Core-layer gap remaining).
4. Advance **ADR-0001 → 0007 to Accepted** in DAG order (0005 before 0006/0007), folding in the 5 specialist fixes.
5. **Sync turn-structure GDD** dead-tie rule (systems-index already flagged Needs Revision).

### Required ADRs (priority order)
1. **Terrain State Model** (new, Core) — unblocks terrain-001/002/003/005/008/010
2. **ADR-0008 AI Architecture & 100ms Budget** — 7 AI gaps (QQ-02 spike)
3. **ADR-0009 Campaign Meta Persistence & State Machine** — Garage economy + Campaign meta
4. **ADR-0013 Crew Rank/Condition** + **ADR-0014 Upgrade Slot State Machine** — Feature layer
5. **ADR-0010 Rendering/Overlay** — presentation TRs (combat-015, ai-013/014, campaign-012, upgrades-012)

---

## Pre-Gate Checklist (Glob results)

| Artifact | Status | Action |
|---|---|---|
| `tests/unit/`, `tests/integration/` | ❌ absent | run `/test-setup` |
| `.github/workflows/tests.yml` | ❌ absent | run `/test-setup` |
| `design/**/accessibility-requirements.md` | ❌ absent | run `/ux-design` |
| `design/**/interaction-patterns.md` | ❌ absent | run `/ux-design` |

`/gate-check pre-production` will not pass on this state and is not offered until the above exist and the blocking issues are cleared.

---

## Re-run Trigger
Re-run `/architecture-review` after each new ADR is written (Terrain State Model next) to verify coverage improves. When stories and tests exist, run `/architecture-review rtm` for the full GDD → ADR → Story → Test chain.
