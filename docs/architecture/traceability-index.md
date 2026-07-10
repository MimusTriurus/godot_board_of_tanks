# Architecture Traceability Index — Iron Hex

> **Last Updated:** 2026-05-31 (re-run 6 — 15 ADRs; 0011 Input + 0012 Scene Mgmt folded in; verdict PASS)
> **Engine:** Godot 4.6 · C# (.NET 9 — single `net9.0` / `net9.0-android`)
> **Source:** `/architecture-review full` · TR baseline from `tr-registry.yaml` v2

## Coverage Summary

- Total requirements: **133**
- ✅ Covered: **123** (92%)
- ⚠️ Partial: **10** (8%)
- ❌ Gap: **0** (0%)

**Legend** — ✅ Covered: an existing ADR (0001–0010, 0013, 0014, 0015) substantively addresses the requirement.
⚠️ Partial: mechanism present, but the behavioral rule needs un-enumerated nuance / only partial coverage exists.
❌ Gap: no ADR addresses it.

**All 15 ADRs (0001–0015) are Status `Accepted`** (verified via grep, re-run 6). Coding is unblocked per architecture principle 5. **Architecture coverage is complete: 0 gaps** (ADR-0015 closed the last requirement gap `upgrades-012` and promoted the 4 presentation partials combat-015 / ai-013/014 / campaign-012 to ✅ Covered). The 10 remaining partials are non-presentation "mechanism-present" partials (governing ADR covers the mechanism; un-enumerated nuance is data-driven/config) — they do not require a new ADR. **ADR-0011 (Input) + ADR-0012 (Scene Management) carry no exclusive TRs** — documentary ADRs describing how the POCO sim is hosted off-tree and how screens swap; the 123/10/0 totals are unchanged. Both were engine-verified by the godot-specialist this run (PASS, all 4.6 API facts correct). **Re-run 6 verdict: PASS** — sole remaining pre-gate item is GdUnit4 install (infra, not architecture).

---

## Full Matrix

| TR-ID | System | Requirement (short) | ADR / Needed ADR | Status |
|-------|--------|---------------------|------------------|--------|
| TR-tank-classes-001 | tank-classes | Directional armor faces from hex direction | ADR-0001 | ✅ |
| TR-tank-classes-002 | tank-classes | Binary penetration threshold, 0 on deflect | ADR-0007 | ✅ |
| TR-tank-classes-003 | tank-classes | HP clamp 0..max, Destroyed terminal state | ADR-0007 | ✅ |
| TR-tank-classes-004 | tank-classes | Overkill excess-damage vs per-class threshold | ADR-0007 | ✅ |
| TR-tank-classes-005 | tank-classes | Per-class AP budgets + cost waivers | ADR-0006 | ✅ |
| TR-tank-classes-006 | tank-classes | Bastion 2-turn state machine | ADR-0007 | ⚠️ |
| TR-tank-classes-007 | tank-classes | Suppression AoE cross-system status | ADR-0007 | ✅ |
| TR-tank-classes-008 | tank-classes | Per-class range gating, SPG locked arc | ADR-0007 | ⚠️ |
| TR-tank-classes-009 | tank-classes | Hex neighbor/direction queries | ADR-0001 | ✅ |
| TR-tank-classes-010 | tank-classes | Stats from external data | ADR-0005 | ✅ |
| TR-tank-classes-011 | tank-classes | Shared mutable per-tank state, ownership | ADR-0007 | ✅ |
| TR-tank-classes-012 | tank-classes | Stat lookup < 1ms/tank/turn | ADR-0007 | ✅ |
| TR-terrain-001 | terrain | Dual independent layers (Foundation+Cover) | ADR-0010 | ✅ |
| TR-terrain-002 | terrain | Two-layer stacking rules (armor add, LOS OR) | ADR-0010 | ✅ |
| TR-terrain-003 | terrain | Per-class movement cost incl. Impassable | ADR-0010 / 0005 (MovementCosts) | ✅ |
| TR-terrain-004 | terrain | Effective armor/range along fire axis | ADR-0010 (IReadOnlyTerrainQuery) / 0007 | ✅ |
| TR-terrain-005 | terrain | Five time-driven terrain state machines | ADR-0010 | ✅ |
| TR-terrain-006 | terrain | Fire/minefield D6 via deterministic RNG | ADR-0002 / 0010 | ✅ |
| TR-terrain-007 | terrain | LOS blocking hard shot-rejection | ADR-0010 (BlocksLos) / 0007 | ✅ |
| TR-terrain-008 | terrain | Flooding mutates Foundation layer | ADR-0010 | ✅ |
| TR-terrain-009 | terrain | Chain detonation visited-set traversal | ADR-0007 | ✅ |
| TR-terrain-010 | terrain | Unit→terrain obstacle coupling | ADR-0010 | ✅ |
| TR-terrain-011 | terrain | Terrain values external | ADR-0005 | ✅ |
| TR-terrain-012 | terrain | State-at-resolution determinism | ADR-0006 | ✅ |
| TR-terrain-013 | terrain | Terrain tick phase slot in turn structure | ADR-0006 | ✅ |
| TR-initiative-001 | initiative | ~~Stateless per-round recompute~~ | — (initiative.md DELETED) | ❌ VOID (IGOUGO 2026-07-10) |
| TR-initiative-002 | initiative | ~~Score = clamp(base + modifiers, 0, cap)~~ — modifiers re-homed | — | ❌ VOID (IGOUGO) |
| TR-initiative-003 | initiative | ~~Cross-system modifier read, no writeback~~ | — | ❌ VOID (IGOUGO) |
| TR-initiative-004 | initiative | ~~Deterministic class-based tiebreak~~ — RF tiebreak now TR-turn-structure-008 | — | ❌ VOID (IGOUGO) |
| TR-initiative-005 | initiative | ~~Tactician queue override~~ — Tactician → Overwatch Redirect | — | ❌ VOID (IGOUGO) |
| TR-initiative-006 | initiative | ~~Read-only cross-system snapshot per round~~ | — | ❌ VOID (IGOUGO) |
| TR-initiative-007 | initiative | ~~Queue handoff to Turn Structure~~ | — | ❌ VOID (IGOUGO) |
| TR-initiative-008 | initiative | ~~Initiative values external~~ | — | ❌ VOID (IGOUGO) |
| TR-initiative-009 | initiative | ~~Recompute < 16ms, integer-only~~ | — | ❌ VOID (IGOUGO) |
| TR-combat-system-001 | combat-system | Strict 4-step shot pipeline | ADR-0007 | ✅ |
| TR-combat-system-002 | combat-system | Six fire axes geometry + reflection | ADR-0001 | ✅ |
| TR-combat-system-003 | combat-system | Single seedable D6, deterministic outcomes | ADR-0002 | ✅ |
| TR-combat-system-004 | combat-system | Active/Disabled/Destroyed state machine | ADR-0007 | ✅ |
| TR-combat-system-005 | combat-system | Concurrent status effects model | ADR-0007 | ✅ |
| TR-combat-system-006 | combat-system | HP sentinel (0=Disabled, -1=Destroyed) | ADR-0007 | ✅ |
| TR-combat-system-007 | combat-system | Recursive chain detonation, visited-set | ADR-0007 | ✅ |
| TR-combat-system-008 | combat-system | Weight-based recursive push (grid, not physics) | ADR-0007 | ✅ |
| TR-combat-system-009 | combat-system | Combat values external | ADR-0005 | ✅ |
| TR-combat-system-010 | combat-system | Read-not-write Tank Classes data | ADR-0007 | ✅ |
| TR-combat-system-011 | combat-system | Cross-system triggers/handoffs | ADR-0007 / 0003 | ✅ |
| TR-combat-system-012 | combat-system | Crit eligibility + per-face hit history | ADR-0007 | ✅ |
| TR-combat-system-013 | combat-system | Hunter crit-row override | ADR-0007 | ✅ |
| TR-combat-system-014 | combat-system | Integer-only math, pen ≥ armor pass | ADR-0002 / 0007 | ✅ |
| TR-combat-system-015 | combat-system | Animation budgets decoupled from logic | ADR-0015 (Queue<SimEvent> + tween processor) | ✅ |
| TR-combat-system-016 | combat-system | Side-effect-free preview mode | ADR-0007 | ✅ |
| TR-turn-structure-001 | turn-structure | Five strict sequential phases | ADR-0006 | ✅ |
| TR-turn-structure-002 | turn-structure | Init order fixed per round, skip destroyed | ADR-0006 | ✅ |
| TR-turn-structure-003 | turn-structure | Transactional AP budget enforcement | ADR-0006 | ✅ |
| TR-turn-structure-004 | turn-structure | Immediate synchronous resolution, no queue | ADR-0006 | ✅ |
| TR-turn-structure-005 | turn-structure | Per-tank turn-level state machine | ADR-0006 | ✅ |
| TR-turn-structure-006 | turn-structure | Ambush snapshot/lock + Reaction AP | ADR-0006 | ✅ |
| TR-turn-structure-007 | turn-structure | Enemy occupancy log for reaction triggers | ADR-0006 | ✅ |
| TR-turn-structure-008 | turn-structure | Reaction Fire fixed class order | ADR-0006 | ✅ |
| TR-turn-structure-009 | turn-structure | Fog-of-war visibility partition | ADR-0006 / 0008 | ⚠️ |
| TR-turn-structure-010 | turn-structure | Four win conditions every Phase 4 | ADR-0006 | ✅ |
| TR-turn-structure-011 | turn-structure | Data-driven turn limits + tie-break | ADR-0006 | ✅ |
| TR-turn-structure-012 | turn-structure | Retreat defer + zone-based recovery | ADR-0006 | ✅ |
| TR-turn-structure-013 | turn-structure | Battle-end handoff to Garage | ADR-0006 (producer) / 0009 (consumer) | ⚠️ |
| TR-turn-structure-014 | turn-structure | Phase 4 invokes terrain/combat ticks | ADR-0006 | ✅ |
| TR-turn-structure-015 | turn-structure | Turn values external | ADR-0005 | ✅ |
| TR-turn-structure-016 | turn-structure | Tactician mid-round queue reorder | ADR-0006 | ✅ |
| TR-garage-supply-001 | garage-supply | Garage state persists across campaigns | ADR-0004 | ✅ |
| TR-garage-supply-002 | garage-supply | Supply hard-clamped [0,15] | ADR-0009 | ✅ |
| TR-garage-supply-003 | garage-supply | Income on victory only, 5 sources | ADR-0009 | ✅ |
| TR-garage-supply-004 | garage-supply | Repair cost from combat outputs + fire tier | ADR-0009 (inputs from 0006/0007) | ✅ |
| TR-garage-supply-005 | garage-supply | Reserve healing tick + wound clear schedule | ADR-0009 | ✅ |
| TR-garage-supply-006 | garage-supply | Trophy capture eligibility | ADR-0009 (inputs from 0006/0007) | ✅ |
| TR-garage-supply-007 | garage-supply | Burn destroys Slot 2/3 before repair cost | ADR-0009 | ✅ |
| TR-garage-supply-008 | garage-supply | Tank lifecycle state machine | ADR-0009 (full 9-state FSM not enumerated) | ⚠️ |
| TR-garage-supply-009 | garage-supply | Loss log persists across campaigns | ADR-0009 / 0004 | ✅ |
| TR-garage-supply-010 | garage-supply | Economy values external | ADR-0005 | ✅ |
| TR-garage-supply-011 | garage-supply | Garage max mutable via campaign branch | ADR-0009 (ExpandSlots) | ✅ |
| TR-garage-supply-012 | garage-supply | Game Over at 0 tanks, no save-scum | ADR-0009 / 0004 | ✅ |
| TR-garage-supply-013 | garage-supply | Bidirectional Upgrades ownership handoff | ADR-0009 (garage side) / ADR-0014 (upgrade side) | ✅ |
| TR-garage-supply-014 | garage-supply | Trophy derived state, 1 RNG draw | ADR-0009 / 0002 | ✅ |
| TR-crew-system-001 | crew-system | 3 independent crew slots | ADR-0013 | ✅ |
| TR-crew-system-002 | crew-system | Rank-up event counters vs thresholds | ADR-0013 | ✅ |
| TR-crew-system-003 | crew-system | Compound/streak conditions | ADR-0013 | ✅ |
| TR-crew-system-004 | crew-system | Deterministic 7-priority injury table | ADR-0013 (§3) / 0002 | ✅ |
| TR-crew-system-005 | crew-system | Crew skill flags to Combat | ADR-0013 (§4/§5, consumed in 0007) | ✅ |
| TR-crew-system-006 | crew-system | Additive deltas on base stats | ADR-0013 | ✅ |
| TR-crew-system-007 | crew-system | Crew state persists + save/load | ADR-0013 (CrewState) / 0004 | ✅ |
| TR-crew-system-008 | crew-system | Veteran skill immutable persist | ADR-0013 (ChosenSkill) / 0004 | ✅ |
| TR-crew-system-009 | crew-system | Brotherhood derived bonus, resets on death | ADR-0013 | ✅ |
| TR-crew-system-010 | crew-system | Cross-system modifier delivery | ADR-0013 (§5) | ✅ |
| TR-crew-system-011 | crew-system | Tactician/Instinct queue + pipeline split | ADR-0006 (Tactician) / 0013 (Instinct) | ✅ |
| TR-crew-system-012 | crew-system | Crew thresholds external | ADR-0005 (CrewConfig) | ✅ |
| TR-crew-system-013 | crew-system | Crew changes to audit log | ADR-0013 (§6 CrewStateChangedEvent) / 0003 | ✅ |
| TR-upgrades-synergies-001 | upgrades-synergies | 3 immutable A/B slots | ADR-0014 | ✅ |
| TR-upgrades-synergies-002 | upgrades-synergies | Boolean unlock gating + prerequisite | ADR-0014 (§3) | ✅ |
| TR-upgrades-synergies-003 | upgrades-synergies | Supply transaction via Garage | ADR-0014 (flow) / 0009 (transaction) | ✅ |
| TR-upgrades-synergies-004 | upgrades-synergies | Additive deltas, data-driven | ADR-0005 | ✅ |
| TR-upgrades-synergies-005 | upgrades-synergies | Slot state machine + burn degrade | ADR-0014 | ✅ |
| TR-upgrades-synergies-006 | upgrades-synergies | Combat resolution hooks (APDS/Hunter/Ghost) | ADR-0014 (§4 flag bake) / 0007 | ✅ |
| TR-upgrades-synergies-007 | upgrades-synergies | Per-battle limited-use counters | ADR-0014 (§5 battle state) | ✅ |
| TR-upgrades-synergies-008 | upgrades-synergies | AP stacking + hard cap | ADR-0014 / 0006 | ✅ |
| TR-upgrades-synergies-009 | upgrades-synergies | Aura/radius hex queries | ADR-0014 (§6 IReadOnlyBoardQuery) / 0001 | ✅ |
| TR-upgrades-synergies-010 | upgrades-synergies | Cross-system milestone gating | ADR-0014 (gating) / 0009 (events) | ✅ |
| TR-upgrades-synergies-011 | upgrades-synergies | Emergent synergies, no runtime multiplier | ADR-0014 (§7) | ✅ |
| TR-upgrades-synergies-012 | upgrades-synergies | Garage UI latency budgets | ADR-0015 (threaded portrait preload) | ✅ |
| TR-upgrades-synergies-013 | upgrades-synergies | Burn-loss economy ownership split | ADR-0014 (ApplyBurnLoss) / 0009 (garage side) | ✅ |
| TR-campaign-operations-001 | campaign-operations | Top-level campaign state machine | ADR-0009 | ✅ |
| TR-campaign-operations-002 | campaign-operations | 5-step inter-battle sub-state machine | ADR-0009 | ✅ |
| TR-campaign-operations-003 | campaign-operations | Save at each step + resume | ADR-0009 / 0004 | ✅ |
| TR-campaign-operations-004 | campaign-operations | Irrevocable branch flag | ADR-0009 | ✅ |
| TR-campaign-operations-005 | campaign-operations | Difficulty table external | ADR-0005 | ✅ |
| TR-campaign-operations-006 | campaign-operations | Reward values external | ADR-0005 | ✅ |
| TR-campaign-operations-007 | campaign-operations | Cross-system writes/reads | ADR-0009 / 0003 | ✅ |
| TR-campaign-operations-008 | campaign-operations | Unlocks written immediately, persist | ADR-0009 / 0004 | ✅ |
| TR-campaign-operations-009 | campaign-operations | Campaign modifiers queryable toggles | ADR-0009 (storage) / consumers ADR-0007/0006/0013 | ⚠️ |
| TR-campaign-operations-010 | campaign-operations | Deterministic campaign rating | ADR-0009 / 0002 | ✅ |
| TR-campaign-operations-011 | campaign-operations | Game Over at 0 tanks, unlocks apply | ADR-0009 / 0004 | ✅ |
| TR-campaign-operations-012 | campaign-operations | Victory narrative context block | ADR-0009 (data) / ADR-0015 (renderer) | ✅ |
| TR-campaign-operations-013 | campaign-operations | Turn Timer 90s real-time countdown | ADR-0006 | ✅ |
| TR-ai-system-001 | ai-system | Three-layer AI architecture | ADR-0008 | ✅ |
| TR-ai-system-002 | ai-system | Enumerate + score full action set | ADR-0008 (via 0006 EnumerateLegalActions) | ✅ |
| TR-ai-system-003 | ai-system | 100ms AI turn budget (8 units, 3-turn) | ADR-0008 (spike required) | ✅ |
| TR-ai-system-004 | ai-system | Deterministic tie-breaks, 0% Veteran error | ADR-0008 / 0002 | ✅ |
| TR-ai-system-005 | ai-system | Difficulty by structure not stats | ADR-0008 | ✅ |
| TR-ai-system-006 | ai-system | Fog-of-war-permitted inputs only | ADR-0008 (VisibleBattleView) / 0006 | ✅ |
| TR-ai-system-007 | ai-system | AI weights external | ADR-0005 | ✅ |
| TR-ai-system-008 | ai-system | 1-turn inertia -1 AP via Turn mechanism | ADR-0008 / 0006 | ✅ |
| TR-ai-system-009 | ai-system | Multi-turn forward state projection | ADR-0008 (beam search + DeepClone) | ✅ |
| TR-ai-system-010 | ai-system | Veteran adaptation pattern tracker | ADR-0008 | ✅ |
| TR-ai-system-011 | ai-system | Per-op config one-way in from Campaign | ADR-0008 / 0009 | ✅ |
| TR-ai-system-012 | ai-system | Consume crew/combat signals | ADR-0008 / 0003 / 0007 | ✅ |
| TR-ai-system-013 | ai-system | Intent icon + Why? + battle log | ADR-0008 (Why?/log data) / ADR-0015 (icon render) | ✅ |
| TR-ai-system-014 | ai-system | Debug overlay (non-shipped) | ADR-0008 (top-3 data) / ADR-0015 (overlay UI) | ✅ |

---

## Known Gaps (suggested ADRs, most foundational first)

**None — architecture coverage is complete (0 gaps).** ADR-0015 (Rendering/UI), written this run,
closed the last requirement gap (`upgrades-012`) and promoted the 4 presentation partials
(combat-015, ai-013/014, campaign-012) to ✅ Covered.

Optionally, ADR-0011 (Input/Platform) + ADR-0012 (Scene Management) may still be authored per
architecture.md's planned numbering, but **no TRs map exclusively to them** — they are not coverage
blockers.

The 10 remaining partials are acceptable mechanism-present partials (governing ADR covers the
mechanism; flagged for un-enumerated nuance, which is data-driven/config) — they do not require a
new ADR.

## ADR Dependency Order (re-run 6 — topological, no cycles)

```
0001 → 0002 → 0004 → 0005 → 0003 → 0010 → 0006 → 0007 → 0008 → 0009 → 0013 → 0014 → 0015 → 0011 → 0012
```

- **ADR-0011** deps: 0006, 0001, 0015, 0003 — all Accepted, all earlier. ✅
- **ADR-0012** deps: 0009, 0004, 0005, 0003, 0015, **0011** — all Accepted; 0012→0011 edge satisfied, no cycle. ✅
- No ADR depends on a `Proposed` or non-existent ADR.

### ADR-0011/0012 godot-specialist fold-ins (re-run 6 — all ✅ DONE 2026-05-31, none blocking)

1. ✅ `OnExit()`/`IScreen` unsubscribe C# events (`IInputDeviceContext.DeviceChanged`,
   `IAccessibilitySettings.SettingsChanged`), not only Godot signals — `IScreen` contract +
   Step 2 + Risks in ADR-0012; Risk in ADR-0011 (cross-ADR 0011↔0012).
2. ✅ `IScreen` contract: `_Ready()` must be synchronous (no `await`) so the one-`ProcessFrame`
   gate before `Initialize()` holds — `IScreen` contract comment + new Risk in ADR-0012.
3. ✅ ADR-0012 transition lock (Step 1) also sets `BattleInputController.InputEnabled = false`
   — recursive `mouse_filter` doesn't silence the non-`Control` `BoardInputTranslator`.
4. ✅ (micro) Cache `InputMap` action names as `static readonly StringName` — Risk note in ADR-0011.

## Outstanding Cross-ADR Issues (see review report 2026-05-31-15adr)

- 🟢 **RESOLVED — ADR-0003 ↔ ADR-0007 event catalog collision.** ADR-0003 declares ADR-0007 §7 canonical for all combat events (supersession notes at lines 27/68/514); no duplicate `ShotFiredEvent` struct or competing `CritEffect` enum remains. Catalog = 28 events.
- 🟢 **RESOLVED 2026-05-31 — net8.0 / net9.0 TFM.** Standardized on a single `net9.0` across all three assemblies (`net9.0-android` for Presentation's Android export). ADR-0001 §Verification + ADR-0002 §Migration amended `net8.0`→`net9.0`; decision recorded in ADR-0004 §Engine Compatibility + Risks. ADR-0013/0014 stale "net8 for PC" phrasing corrected. **This was the sole blocker to flipping 0001-0014 → Accepted.**
- 🟢 **RESOLVED 2026-05-31 — `[JsonSerializable]` naming CONCERN.** ADR-0004 §4 deferred-note now carries an explicit per-branch registration checklist (Option A expand-DTOs vs Option B serialize-domain-records), naming `CrewState`/`TankCrew[]`/`CrewMember[]`/`ConditionCounters` (ADR-0013) and `UpgradeLoadout`/`[]`/`UpgradeSlot[]` (ADR-0014); `UpgradeEntry[]` is config-side (ConfigJsonContext). The schema *design* decision (DTO-mapping vs direct-serialize) remains a deferred dedicated pass, but the follow-up is no longer open-ended.
- 🟠 **Advisory** — promote the `UnitStateSaveData` bit-layout (StatusFlags/CrewSkillFlags/UpgradeFlags) from inline comment to a dedicated table in ADR-0004.
- 🟠 **LOW — ADR-0003 stale prose** — GDD-Requirements table (lines 469-470) still names superseded `ShotResolvedEvent` / `CritAppliedEvent`; re-point when ADR-0003 is next edited.
- 🟠 **CONCERN (engine, carried)** — ADR-0005 §5 `ConfigJsonContext` `[JsonSerializable]` for `CoverBonusEntry` + `MovementCostEntry` + `UpgradeEntry`/`[]` (✅ landed per ADR-0005 amendment); ADR-0010 `TerrainTickResult` should be `readonly record struct`.
- 🟠 **ADR-0015 fold-ins (re-run 5, CONCERNS — none blocking).** Before ADR-0015 reaches Accepted /
  its first Presentation story: (1) ✅ **DONE 2026-05-31** — CanvasModulate now a child of a single
  board `CanvasLayer` (L0–L3 z-ordered children), HUD on a separate canvas (diagram + §Decision prose
  + Risks mitigation corrected); (2) ✅ **DONE 2026-05-31** — board-unit desaturation declared binary
  (one shared `ShaderMaterial`); progressive crew-death greyscale confined to portrait CPU `modulate`,
  never board sprites;
  (3) ✅ **DONE 2026-05-31** — `Kill()` active Tween on `_ExitTree()` added to the Risks mitigation;
  (4) ✅ **DONE 2026-05-31** — async `ProcessFrame` polling for `LoadThreadedGetStatus()` (+ `Godot.Collections.Array` progress note) in §Garage UI Latency;
  (5) ✅ **DONE 2026-05-31** — ADR-0004 net9 TFM referenced in Engine Compatibility (`IronHex.Presentation.csproj` net9.0/net9.0-android);
  (6) ✅ **DONE 2026-05-31** — §Terrain note: 4.6 scene-tile free-rotation does NOT apply to atlas road tiles.
- 🟢 **RESOLVED 2026-05-31 — naming** — ADR-0015 now documents the concrete node as `BattleRenderer : Node, IBattlePresenter`, unifying with the `BattleRenderer` name in ADR-0002/0003/0010. (Open, minor: AudioManager — ADR-0010 subscriber — still has no defined place in the Presentation hierarchy; a future Presentation sub-system, not a conflict.)
- 🟢 **RESOLVED 2026-05-31 — ADR-0007 catalog count** — line 662 corrected "26 total" → **28** (10 base + 11 combat + 3 terrain + 1 AI + 2 campaign). Line 467 already read 21 combat-era / 28 full. ADR-0015 Depends On now cites "Reads: ADR-0007 (`IReadOnlyBoardQuery`)".

## Superseded Requirements

None. Registry baseline remains v2; no requirements deprecated or superseded this run.
