# Architecture Review Report — Iron Hex

> **Date:** 2026-05-31 (re-run 3 — 10 ADRs, post-ADR-0010 + event-collision fix)
> **Engine:** Godot 4.6 · C# (.NET 8+)
> **Mode:** `/architecture-review full`
> **GDDs Reviewed:** 10 · **ADRs Reviewed:** 10 (ADR-0001 … ADR-0010, all `Proposed`)
> **Supersedes:** `architecture-review-2026-05-31-9adr.md` (preserved). This run adds ADR-0010 (Terrain State Model) and confirms the ADR-0003↔0007 event-collision resolution.

---

## Verdict: CONCERNS

The prior blocking conflict (ADR-0003 ↔ ADR-0007 event-catalog collision) is **resolved**, and ADR-0010 closes the entire Terrain cluster — the last Core-layer structural hole. The architecture is foundationally and Core-complete. One blocking item remains before any ADR can move to Accepted: the **net8/net9 TFM standardization**. The 10 remaining coverage gaps are confined to two unwritten Feature/Progression ADRs (Crew, Upgrades) plus an unwritten Presentation/UI (Rendering) ADR — expected at this stage.

---

## Traceability Summary

| | This run (10 ADR) | Prior run (9 ADR) | Δ |
|---|---|---|---|
| Total requirements | 133 | 133 | — |
| ✅ Covered | **95 (71%)** | 87 (65%) | **+8** |
| ⚠️ Partial | **28 (21%)** | 30 (23%) | −2 |
| ❌ Gap | **10 (8%)** | 16 (12%) | −6 |

Registry stays **v2** — no requirements added, reworded, or deprecated this run. All 133 IDs stable.

### Coverage delta — Terrain cluster closed (ADR-0010)

All 13 terrain TRs are now ✅. Eight rows changed:

| TR-ID | Requirement (short) | Was | Now | ADR |
|---|---|---|---|---|
| TR-terrain-001 | Dual independent layers (Foundation+Cover) | ❌ | ✅ | ADR-0010 |
| TR-terrain-002 | Two-layer stacking (armor add, LOS OR) | ❌ | ✅ | ADR-0010 |
| TR-terrain-003 | Per-class movement cost incl. Impassable | ❌ | ✅ | ADR-0010 + 0005 (`TerrainConfig.MovementCosts`) |
| TR-terrain-004 | Effective armor/range along fire axis | ⚠️ | ✅ | ADR-0010 (`IReadOnlyTerrainQuery`) + 0007 |
| TR-terrain-005 | Five time-driven state machines | ❌ | ✅ | ADR-0010 |
| TR-terrain-007 | LOS blocking hard shot-rejection | ⚠️ | ✅ | ADR-0010 (`BlocksLos`) + 0007 |
| TR-terrain-008 | Flooding mutates Foundation layer | ❌ | ✅ | ADR-0010 |
| TR-terrain-010 | Unit→terrain obstacle coupling | ❌ | ✅ | ADR-0010 |

The ADR-0005 `TerrainConfig` amendment (arc-aware `CoverBonuses`, per-class `MovementCosts`, `RangePenalties`, fire/rubble/mine/smoke/flood scalars) backs the data-driven half of terrain-003 and reinforces terrain-011.

### ⚠️ Matrix attribution correction (no count change)

The prior matrix anticipated **ADR-0010 = "Rendering/Overlay."** The ADR actually written is **Terrain State Model.** Five presentation TRs that were pointed at "ADR-0010" for their render half must be re-pointed to a still-**unwritten Rendering/UI ADR**:

| TR-ID | Status | Corrected "Needed ADR" |
|---|---|---|
| TR-combat-system-015 | ⚠️ | Rendering/UI ADR (decoupling via 0003/0007 already present) |
| TR-ai-system-013 | ⚠️ | Rendering/UI ADR (Why?/log data via ADR-0008) |
| TR-ai-system-014 | ⚠️ | Rendering/UI ADR (top-3 data via ADR-0008) |
| TR-campaign-operations-012 | ⚠️ | Rendering/UI ADR (context block via ADR-0009) |
| TR-upgrades-synergies-012 | ❌ | Rendering/UI ADR (Garage UI latency budgets) |

Status unchanged; only the pointer corrected. The Rendering/UI ADR is added to the Required-ADR list.

---

## Coverage Gaps (10 — all in unwritten ADRs)

No Foundation or Core gaps remain.

### ADR-0013 Crew Rank / Condition / Brotherhood (Feature) — 5 gaps
- ❌ TR-crew-system-001 — 3 independent crew slots, each its own rank ladder + counters
- ❌ TR-crew-system-002 — rank-up event counters vs thresholds
- ❌ TR-crew-system-003 — compound/streak conditions within a battle
- ❌ TR-crew-system-006 — additive deltas on base stats (never redefine base)
- ❌ TR-crew-system-009 — brotherhood per-trio derived bonus, resets on death/reassignment
  - *Suggested:* `/architecture-decision Crew Rank Condition Brotherhood` · Domain: Feature/Core · Engine Risk: LOW (POCO)

### ADR-0014 Upgrade Slot State Machine + combat hooks (Feature) — 4 gaps
- ❌ TR-upgrades-synergies-002 — boolean unlock gating + sequential prerequisite
- ❌ TR-upgrades-synergies-005 — slot state machine incl. burn-degradation
- ❌ TR-upgrades-synergies-007 — per-battle limited-use counters
- ❌ TR-upgrades-synergies-011 — emergent synergies, no runtime multiplier
  - *Suggested:* `/architecture-decision Upgrade Slot State Machine` · Domain: Feature · Engine Risk: LOW

### Rendering / UI ADR (Presentation) — 1 gap + 4 partials
- ❌ TR-upgrades-synergies-012 — Garage UI latency budgets (open ≤100ms, select ≤50ms, confirm ≤200ms)
- (plus the 4 ⚠️ presentation TRs listed in the attribution-correction table)
  - *Suggested:* `/architecture-decision Rendering and HUD Presentation` · Domain: Presentation · Engine Risk: MEDIUM (Godot Control/CanvasLayer, 60fps UI budgets, mobile touch targets)

---

## Cross-ADR Conflicts

### 🟢 RESOLVED — ADR-0003 ↔ ADR-0007 event-catalog collision
Was the sole prior BLOCKING conflict. Verified resolved in-file:
- ADR-0003 §Ordering Note (line 27), §Event Catalog (line 68), and Related Decisions (line 514) all declare **ADR-0007 §7 canonical** for the combat-event subset and explicitly supersede the originally-drafted events.
- No duplicate `ShotFiredEvent` payload struct or competing `CritEffect` enum remains in ADR-0003 — combat events appear only as comments/delegate handlers/`Raise*` referencing ADR-0007-defined types.
- ADR-0007 §7 carries the supersession table; total catalog = 28 events (10 base + 11 combat + 3 terrain + AiActionChosenEvent + SlotUnlockedEvent + GarageUnitAddedEvent).
- ADR-0010 terrain event renamed `TerrainCoverChangedEvent` → `TerrainStateChangedEvent` to match ADR-0003 naming (avoided a new collision).

### ⚠️ BLOCKING — net8.0 / net9.0 TFM mismatch
- **ADR-0001** §Verification Required and **ADR-0002** §Migration scaffold `IronHex.Foundation` / `IronHex.Core` as `net8.0`.
- **ADR-0004** / **ADR-0009** require `net9.0-android` for Android 15+ (16KB page support, Google Play deadline).
- **Engine specialist (godot-specialist): genuinely blocking for Android export.** A `net8.0` assembly will load on the .NET 9 runtime but loses 16KB page-alignment guarantees → Play Store rejection risk.
- **Resolution:** single `net9.0` TFM across all three assemblies (`IronHex.Foundation`, `IronHex.Core`, `IronHex.Presentation`). No multi-TFM needed — this is an application, not a distributed NuGet package. Requires ADR-0001/0002 scaffold amendment + a note in ADR-0004.

### 🟠 LOW — stale prose in ADR-0003 GDD-Requirements table
Lines 469-470 still name the superseded `ShotResolvedEvent` and `CritAppliedEvent(CritRow, CritEffect)` as the visual-playback mechanism. Re-point to ADR-0007 canonical names (`ShotResolvedEvent` → the 11-event set; `CritAppliedEvent` → `CritRolledEvent`) when ADR-0003 is next edited. Not a collision; documentation only.

---

## ADR Dependency Order

Clean DAG, no cycles:

```
Foundation:   ADR-0001 (HexCoord)
              ADR-0002 (Determinism/Core boundary)  ← requires 0001
Core base:    ADR-0003 (Event Bus)     ← requires 0001, 0002
              ADR-0004 (Save/Load)     ← requires 0002
              ADR-0005 (Data Config)   ← requires 0002
Core systems: ADR-0006 (Turn Structure)  ← requires 0001-0005
              ADR-0007 (Combat)          ← requires 0006 (+ 0005 CombatConfig)
              ADR-0008 (AI)              ← requires 0006, 0007 (+ 0005 AiConfig)
              ADR-0009 (Campaign/Garage) ← requires 0004, 0006
              ADR-0010 (Terrain)         ← requires 0001, 0002, 0003, 0005 (TerrainConfig)
```

**All 10 are `Proposed` → none implementable yet** (Architecture Principle 5: stories referencing a Proposed ADR are auto-blocked). **ADR-0005 must reach Accepted before 0006/0007/0008/0010** (all consume `GameConfig` sections). No unresolved dependency references; no cycles.

---

## Engine Compatibility (godot-specialist consultation)

| Item | Finding | Severity |
|---|---|---|
| C. TFM net8 vs net9-android | Genuine blocking inconsistency for Android; resolve to single `net9.0` | **BLOCKING** |
| B. Source-gen `Dictionary<string, CoverBonusEntry/MovementCostEntry>` | Works but transitive inclusion is generator-version-dependent under AOT; add explicit `[JsonSerializable(typeof(CoverBonusEntry))]` + `[JsonSerializable(typeof(MovementCostEntry))]` to `ConfigJsonContext` (ADR-0005 §5) | CONCERN (blocking-if-omitted on mobile) |
| A3. `TerrainTickResult` mutability | Declare `readonly record struct` (currently `record struct`) — `ImmutableArray` equality + struct-copy anti-pattern | CONCERN (clean-code) |
| D2. `TankClass` POCO boundary | Confirm `TankClass` is a Foundation type so `IReadOnlyTerrainQuery` carries no Godot dep; ensure ADR-0002 CI grep covers `src/Foundation/` | CONCERN (doc gap) |
| A1. `ImmutableArray<T>` AOT | AOT-safe on net8+; add explicit `System.Collections.Immutable` `.csproj` ref as guard | OK (guard) |
| A2. `Dictionary<HexCoord,int>` AOT hash | Safe — record-struct hash is expression-based, no reflection | OK |
| D1. `Console.Error.WriteLine` in Foundation `ConfigLoader` | Invisible on mobile but harmless (bootstrap `GD.PushError` is the real surface) | OK (minor) |

Pre-Accept engine actions for ADR-0005/0010: **B** (explicit `[JsonSerializable]` attrs) and the TFM resolution **C**. A3/D2 are clean-code/doc fixes.

---

## GDD Revision Flags

**None new** — all GDD assumptions remain consistent with verified Godot 4.6 behaviour. (systems-index `Turn Structure → Needs Revision` carries forward from the prior run — dead-tie rule superseded by ADR-0006 §6 — and is unrelated to this review.)

---

## Architecture Document Coverage

`docs/architecture/architecture.md` exists. All 10 systems from `systems-index.md` map to ADRs (Core fully covered; Crew/Upgrades/Rendering pending their ADRs). No orphaned architecture (no ADR exists without a GDD-backed requirement). architecture.md §6 (event catalog) remains stale vs the post-collision ADR-0003/0007 catalog — refresh when ADR-0003/0007 reach Accepted (carried doc-debt item).

---

## Pre-Gate Checklist

| Artifact | Status |
|---|---|
| `tests/unit/` and `tests/integration/` | ❌ — run `/test-setup` |
| `.github/workflows/tests.yml` | ❌ — run `/test-setup` |
| `design/accessibility-requirements.md` (or `design/ux/`) | ❌ — run `/ux-design` |
| `design/ux/interaction-patterns.md` | ❌ — run `/ux-design` |

`/gate-check pre-production` will not pass until the TFM is resolved, the three remaining ADRs are written and 0001-0010 are Accepted, and the pre-gate artifacts exist.

---

## Required ADRs (most foundational first)

1. **ADR-0013 Crew Rank / Condition / Brotherhood** (Feature) — 5 gaps.
2. **ADR-0014 Upgrade Slot State Machine + combat hooks** (Feature) — 4 gaps.
3. **Rendering / HUD Presentation ADR** (Presentation) — 1 gap + 4 partials.

## Immediate Actions

1. Resolve the **net8 → net9 TFM** (amend ADR-0001/0002; record in ADR-0004) — the only blocker to flipping 0001-0010 to Accepted.
2. Fold the two engine pre-Accept CONCERNS into ADR-0005 (explicit `[JsonSerializable]` attrs) and ADR-0010 (`readonly record struct`; `TankClass` boundary note).
3. Write ADR-0013 (Crew) in a fresh session, then ADR-0014, then the Rendering/UI ADR.
4. Re-run `/architecture-review` after each new ADR to verify coverage improves.
