# Architecture Review Report — Iron Hex

> **Date:** 2026-05-31 (re-run 4 — 12 ADRs, post-ADR-0013 Crew + ADR-0014 Upgrades)
> **Engine:** Godot 4.6 · C# (.NET 8→9)
> **GDDs Reviewed:** 10 systems + concept + index
> **ADRs Reviewed:** 12 (ADR-0001–0010, 0013, 0014 — all Status `Proposed`)
> **Mode:** `/architecture-review full`
> **Supersedes:** `architecture-review-2026-05-31-10adr.md` (preserved); prior report covered 10 ADRs.

---

## Traceability Summary

| | Prior (re-run 3, 10 ADRs) | **This run (12 ADRs)** | Δ |
|---|---|---|---|
| Total requirements | 133 | **133** | — |
| ✅ Covered | 95 (71%) | **118 (89%)** | +23 |
| ⚠️ Partial | 28 (21%) | **14 (11%)** | −14 |
| ❌ Gap | 10 (8%) | **1 (1%)** | −9 |

Registry stays v2 — no requirements added, reworded, or deprecated this run. All 133 IDs stable.

### What closed this run

- **ADR-0013 (Crew Rank Condition Tracking)** closed the **entire Crew cluster**: all 13 crew TRs now ✅
  (5 gaps `TR-crew-001/002/003/006/009` + 6 partials `005/007/008/010/011/013` promoted; `004` via ADR-0002 and `012` via ADR-0005 already covered). Verified well-formed: `CrewRoster` sealed POCO in `IronHex.Core`; Foundation record/enum types; batched post-battle `ApplyBattleResults`; deterministic 7-priority injury table (no RNG); skill flags baked into init-only combat state at setup; correct ownership delegation to `GarageManager`/`CampaignDirector` (ADR-0009).
- **ADR-0014 (Upgrade Slot State Machine)** closed the Upgrades cluster to 12/13 ✅
  (4 gaps `TR-upgrades-002/005/007/011` + 7 partials `001/003/006/008/009/010/013` promoted). Also promoted `TR-garage-supply-013` (Upgrades↔Garage handoff) to ✅. Verified well-formed: `UpgradeSlots` sealed POCO; per-tank 5-state slot machine; pure boolean unlock gating; supply via `GarageManager.TrySpend`; effect deltas + `int UpgradeFlags` baked at setup; per-battle use counters in battle state (like ammo); auras via main-thread `IReadOnlyBoardQuery`; **no runtime synergy graph** (emergent only — TR-011). Corrects architecture.md:321.

---

## Coverage Gaps (no ADR exists)

| Status | Requirement | Suggested ADR | Domain | Engine Risk |
|---|---|---|---|---|
| ❌ | `TR-upgrades-synergies-012` — Garage UI input-latency budgets (open ≤100ms, select ≤50ms, confirm ≤200ms) | **Rendering/UI ADR** | Presentation | LOW |

**One gap.** It is presentation-layer, not Core/Foundation. The architecture's simulation core is structurally complete.

### Partials (14) — none are coverage holes

**Presentation-dependent (4)** — close only when the Rendering/UI ADR is written:

| TR | Requirement | Needed ADR |
|---|---|---|
| `TR-combat-system-015` | Animation budgets decoupled from logic | Rendering/UI ADR |
| `TR-campaign-operations-012` | Victory-narrative renderer | Rendering/UI ADR (data side ADR-0009) |
| `TR-ai-system-013` | Intent icon + "Why?" render | Rendering/UI ADR (data side ADR-0008) |
| `TR-ai-system-014` | Debug overlay UI (non-shipped) | Rendering/UI ADR (data side ADR-0008) |

**Acceptable mechanism-present partials (10)** — the governing ADR covers the mechanism; flagged ⚠️ for un-enumerated nuance, not absence. Carried unchanged from prior runs:
`TR-tank-classes-006` (Bastion FSM), `TR-tank-classes-008` (SPG locked arc), `TR-initiative-002/003/006/009` (scoring/snapshot/perf detail under ADR-0002/0003/0005/0006), `TR-turn-structure-009` (fog partition, 0006/0008), `TR-turn-structure-013` (battle-end handoff, 0006 producer/0009 consumer), `TR-garage-supply-008` (9-state lifecycle FSM not enumerated in 0009), `TR-campaign-operations-009` (modifier toggle consumers across 0007/0006/0013).

> **Every remaining gap and presentation-partial collapses onto a single unwritten ADR: Rendering/UI.**

---

## Cross-ADR Conflicts

🟢 **None blocking.**

- **RESOLVED (carried):** ADR-0003 ↔ ADR-0007 event-catalog collision remains resolved in-file — ADR-0003 declares ADR-0007 §7 canonical for combat events (supersession notes at 0003 lines 27/68/514); no duplicate `ShotFiredEvent` struct or competing `CritEffect` enum; catalog = 28 events. ADR-0010 terrain event is `TerrainStateChangedEvent`.
- **No new conflicts from ADR-0013/0014.** Both reuse the ADR-0007 init-only setup-bake pattern with **three independent `int` masks** on `UnitStateSaveData` — `StatusFlags` / `CrewSkillFlags` / `UpgradeFlags`. These occupy separate bit spaces (never OR-ed together); this is a documented design seam, not a state-ownership conflict. Supply and unit-state writes are correctly delegated (no `direct_supply_write` / `direct_unit_hp_write` violations).

---

## ADR Dependency Order (topologically sorted — no cycles)

```
Foundation (no deps):
  1. ADR-0001  Hex Coordinate System
  2. ADR-0002  Deterministic Simulation Core Boundary       (requires 0001)

Core / data keystone (require 0002):
  3. ADR-0003  Event Bus Architecture
  4. ADR-0004  Save/Load Serialization
  5. ADR-0005  Data Config Pipeline                          ← config keystone

Pipeline (linear):
  6. ADR-0006  Turn Structure Phase Pipeline                 (requires 0005)
  7. ADR-0007  Combat Resolution Pipeline                    (requires 0006)
  8. ADR-0008  AI Decision System                            (requires 0006, 0007)
  9. ADR-0009  Campaign & Garage Persistence                 (requires 0004, 0006)

Feature / state (cross-cutting):
 10. ADR-0010  Terrain State Model         (requires 0001, 0002, 0003, 0005)
 11. ADR-0013  Crew Rank Condition Tracking (requires 0002, 0004, 0005, 0009)
 12. ADR-0014  Upgrade Slot State Machine   (requires 0005, 0006, 0007, 0009, 0013)
```

- **All 12 ADRs are Status `Proposed`** — none Accepted. Per Architecture Principle 5, **no implementation story can begin** until the dependency-relevant ADRs are Accepted.
- ⚠️ **`ADR-0005` is the config keystone** — must reach Accepted before 0006/0007/0008/0010/0013/0014 (all depend on `GameConfig` sections that were amended for them: TurnConfig/CombatConfig/AiConfig/TerrainConfig/CrewConfig/UpgradesConfig).
- DAG clean — no unresolved dependencies on non-existent ADRs, no cycles.

---

## Engine Compatibility Issues

**Engine:** Godot 4.6. **ADRs with Engine Compatibility section:** 12 / 12.

### Engine Audit + Specialist Findings (godot-specialist consult on the two new ADRs)

| Check | Result |
|---|---|
| net8.0 vs net9.0 TFM | ⚠️ **BLOCKING (carried)** |
| Generic `JsonStringEnumConverter<T>` AOT/IL2CPP safety | ✅ Confirmed correct |
| `[Flags]` enums stored as raw `int` masks (not string) | ✅ Confirmed correct |
| Explicit `[JsonSerializable]` for new DTO/collection/enum types | 🟠 CONCERN — must be named (see below) |
| Three `int` bitmasks on `UnitStateSaveData` | ✅ No Godot/C# concern; advisory below |
| `IReadOnlyBoardQuery` aura lookups main-thread-only | ✅ Confirmed correct for 4.6 |
| `CrewStateChangedEvent` via pure C# `ISimulationEventBus` (not `[Signal]`) | ✅ Consistent with determinism boundary |
| Godot `Resource` rejected in both ADRs | ✅ No residual risk (corrects architecture.md:316/321) |
| Godot 4.6 post-cutoff API surface in 0013/0014 | ✅ None (pure Foundation/Core) |

- ⚠️ **BLOCKING — net8.0 / net9.0 TFM mismatch** (ADR-0001/0002 scaffold `net8.0` vs ADR-0004/0009 `net9.0-android`). Engine-specialist re-confirms blocking for Android 15+/Play Store (16 KB page size). **Standardize on a single `net9.0`(+`net9.0-android`) across all three assemblies**; amend ADR-0001/0002 scaffold steps, record in ADR-0004. This is the **sole blocker to flipping 0001–0014 → Accepted.** ADR-0013/0014 correctly inherit this requirement.
- 🟠 **CONCERN (new, pre-Accept) — name the missing `[JsonSerializable]` types.** The ADR-0004 §5 `SaveDataJsonContext` deferred follow-up is currently open-ended. It must explicitly list: `CrewState`, `TankCrew[]`, `CrewMember[]`, `ConditionCounters` (ADR-0013); `UpgradeLoadout`, `UpgradeLoadout[]`, `UpgradeSlot[]`, `UpgradeEntry[]` and nested enums (ADR-0014). Under IL2CPP with `JsonSerializerIsReflectionEnabledByDefault=false`, a missing registration surfaces at first on-device use, not at build time.
- 🟠 **Advisory** — promote the `UnitStateSaveData` bit-layout from an inline code comment to a dedicated table in ADR-0004 (survives future context loss; guards against a 4th mask colliding).

---

## GDD Revision Flags (Architecture → Design Feedback)

Both flags from this run were **RESOLVED 2026-05-31** (post-review reconciliation):

| GDD | Assumption | Reality | Resolution |
|---|---|---|---|
| crew-system.md | Off-road Master skill cited "forest **or swamp**" terrain | `terrain.md` `FoundationType` enum has no Swamp (only DenseForest / SparseForest cover); terrain.md already scoped the skill to forest only | ✅ crew-system.md reworded to "forest" (3 occurrences) — matches terrain.md, the terrain authority. No Swamp Foundation added. |
| garage-supply.md | Op2 Branch B (Safe) reward stated as "+8 supply instead" | campaign-operations.md (reward authority) gives every Safe path +3 / Risk +5, with explicit "+2 difference" rationale and "4th tank permanently lost" opportunity cost; garage-supply.md:152 already names Campaign as owner of branch events | ✅ garage-supply.md:41 corrected to "+3 supply (standard Safe-path reward, no 4th tank — see campaign-operations.md)". |

*systems-index Turn Structure remains "Needs Revision" (dead-tie rule superseded by ADR-0006 §6) — carried forward from a prior run, unrelated to this run's ADRs. No new systems-index revision required by ADR-0013/0014 (both Crew and Upgrades are "In Review").*

*systems-index Turn Structure remains "Needs Revision" (dead-tie rule superseded by ADR-0006 §6) — carried forward from a prior run, unrelated to this run's ADRs. No new systems-index revision required by ADR-0013/0014 (both Crew and Upgrades are "In Review").*

---

## Architecture Document Coverage

`docs/architecture/architecture.md` (v1.0) predates ADR-0010/0013/0014 and contains two errors the new ADRs explicitly correct:
- **architecture.md:316** — proposes a Godot `Resource` for `CrewRecord` → corrected by ADR-0013 (Foundation POCO, `System.Text.Json`).
- **architecture.md:321** — proposes Godot `Resource` `UpgradeDefinition`s + a runtime "synergy graph" → corrected by ADR-0014 (`UpgradesConfig` data; emergent synergies, no runtime graph).

architecture.md should be reconciled with the accepted ADR set before Production (doc-level, non-blocking). The planned ADR slots 0011 (Input/Platform) and 0012 (Scene Management) named in architecture.md remain unwritten; neither blocks the current coverage (no TRs map exclusively to them).

---

## Verdict: **CONCERNS** (advisory)

The architecture is **foundationally complete and internally consistent**: 89% of requirements covered, zero blocking cross-ADR conflicts, and the single remaining gap plus all four presentation-partials attributable to one unwritten Rendering/UI ADR. The simulation core (Foundation + Core layers) has no structural holes.

**Not PASS because:**
1. **net8/net9 TFM** is a blocker to *Accepting* the ADR set (Android export).
2. The **Rendering/UI ADR is unwritten** (1 gap + 4 presentation partials).
3. All 12 ADRs remain **Proposed** — blocks all coding per Principle 5.
4. Pre-gate infrastructure absent (tests, CI, accessibility, interaction patterns).

The verdict is advisory — the user decides whether to proceed.

### Blocking issues for Accepted / gate-check (not for this review's verdict)
- Resolve net8/net9 TFM → single `net9.0` across all assemblies (amend ADR-0001/0002, record ADR-0004).
- Land the deferred ADR-0004 progression-DTO expansion (name the `[JsonSerializable]` types per the engine concern above).
- Flip ADR-0001–0014 to Accepted (ADR-0005 first as config keystone).

---

## Required ADRs (prioritised, most foundational first)

1. **Rendering / UI ADR** (Presentation) — closes the last gap (`upgrades-012`) and 4 presentation partials (combat-015, ai-013/014, campaign-012). Gated by visual-identity anchor (QQ-01). Optionally precede with **ADR-0011 (Input/Platform)** and **ADR-0012 (Scene Management)** per architecture.md's planned numbering.

After the Rendering/UI ADR, the only non-presentation work remaining is the carry-forward mechanism-present partials (acceptable for gate) and the bulk-accept pass.

---

## Pre-Gate Checklist (Glob-verified)

| Artifact | State | Required action |
|---|---|---|
| `tests/unit/` + `tests/integration/` | ❌ absent | run `/test-setup` |
| `.github/workflows/tests.yml` | ❌ absent | run `/test-setup` |
| `design/accessibility-requirements.md` | ❌ absent | run `/ux-design` |
| `design/ux/interaction-patterns.md` | ❌ absent | run `/ux-design` |

`/gate-check pre-production` must **not** be attempted until all four exist.

## Rerun Trigger

Re-run `/architecture-review` after the Rendering/UI ADR is written (expect ~122–123 covered, presentation partials → ✅) and after the net8/net9 TFM + ADR-0004 DTO follow-up land — then bulk-accept 0001–0014.
