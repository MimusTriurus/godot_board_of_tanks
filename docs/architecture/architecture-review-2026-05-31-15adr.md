# Architecture Review Report — Iron Hex

> **Date:** 2026-05-31 (re-run 6 — 15 ADRs)
> **Engine:** Godot 4.6 · C# (.NET 9 — single `net9.0` / `net9.0-android`)
> **Mode:** `/architecture-review full`
> **GDDs Reviewed:** 10 · **ADRs Reviewed:** 15 (0001–0015)
> **Supersedes:** `architecture-review-2026-05-31-13adr.md` (preserved as a dated record)

---

## Verdict: PASS — architecture is complete, consistent, and engine-sound

This is the confirmation re-run the prior report's rerun-trigger called for. The three items
that held the last verdict to CONCERNS are all resolved:

1. ✅ **All 15 ADRs flipped `Proposed` → `Accepted`** (verified via grep — every `## Status`
   reads `Accepted`). Coding is unblocked per architecture principle 5.
2. ✅ **ADR-0015 engine fold-ins (items 1–6) all DONE**, plus the ADR-0007 catalog-count nit
   (now 28).
3. ✅ **ADR-0011 (Input) and ADR-0012 (Scene Management) folded into the matrix** — both
   written this session, both Accepted, both engine-verified by the godot-specialist.

The architecture itself meets every PASS criterion: all requirements covered, no blocking
conflicts, engine consistent. The one remaining work item (GdUnit4 install) is a **pre-gate
infrastructure** item, not an architecture defect — see the Pre-Gate Checklist and Handoff.

---

## Traceability Summary

| | Covered | Partial | Gap | Total |
|---|---|---|---|---|
| Prior (13-ADR, re-run 5) | 123 (92%) | 10 (8%) | 0 (0%) | 133 |
| **This run (15-ADR, re-run 6)** | **123 (92%)** | **10 (8%)** | **0 (0%)** | **133** |

Registry stays **v2 / 133 entries** — 0 new, reworded, or deprecated TR-IDs.

**ADR-0011 and ADR-0012 carry no exclusive TRs.** They are documentary architecture ADRs:
they describe *how* the POCO simulation is hosted off the scene tree and *how* screens swap,
against interfaces other ADRs already own. Coverage totals are therefore unchanged at
**123/10/0**.

### The 10 remaining partials (acceptable, mechanism-present)

None is promotable by a new ADR — the governing ADR covers the mechanism; the un-enumerated
nuance is data-driven config.

| TR-ID | Short requirement | Governing ADR |
|-------|-------------------|---------------|
| TR-tank-classes-006 | Bastion 2-turn state machine | ADR-0007 |
| TR-tank-classes-008 | Per-class range gating, SPG locked arc | ADR-0007 |
| TR-initiative-002 | Score = clamp(base + 8 modifiers) | ADR-0006 / 0005 |
| TR-initiative-003 | Cross-system modifier read, no writeback | ADR-0003 |
| TR-initiative-006 | Read-only cross-system snapshot per round | ADR-0002 |
| TR-initiative-009 | Recompute < 16ms, integer-only | ADR-0002 |
| TR-turn-structure-009 | Fog-of-war visibility partition | ADR-0006 / 0008 |
| TR-turn-structure-013 | Battle-end handoff to Garage | ADR-0006 / 0009 |
| TR-garage-supply-008 | Tank lifecycle 9-state FSM | ADR-0009 |
| TR-campaign-operations-009 | Campaign modifiers queryable toggles | ADR-0009 + consumers |

---

## Cross-ADR Conflicts

**No blocking conflicts.** All previously-flagged issues remain RESOLVED:

- 🟢 ADR-0003 ↔ ADR-0007 event-catalog collision — 28-event catalog canonical in ADR-0007 §7;
  zero duplicate `ShotFiredEvent` structs, single `CritEffect` enum (adr-0007:268).
- 🟢 net9.0 / net9.0-android TFM standardized across all three assemblies.
- 🟢 `[JsonSerializable]` per-branch registration checklist landed in ADR-0004 §4.
- 🟢 ADR-0007 catalog count corrected to 28 (line 662).
- 🟢 `BattleRenderer : IBattlePresenter` naming unified across ADR-0002/0003/0010/0015.

**ADR-0011 and ADR-0012 introduce no new conflicts.** Neither defines/renames an event, neither
claims simulation-state ownership, neither defines a competing integration contract. ADR-0012
hosts the services ADR-0011 owns (`IInputDeviceContext`, `IAccessibilitySettings`) via push-DI in
the `GameServices` bundle — coherent. The modal/transition input-lockout mechanism (recursive
`Control.mouse_filter` disable + `GrabFocus()`) is defined once in ADR-0011 and consumed by
ADR-0012's loading overlay — consistent, no duplication.

Remaining advisory nits (LOW, carried, non-blocking):
- 🟠 ADR-0003 stale prose lines 469–470 still name superseded `ShotResolvedEvent` /
  `CritAppliedEvent`; re-point when ADR-0003 is next edited.
- 🟠 Promote the `UnitStateSaveData` bit-layout (StatusFlags/CrewSkillFlags/UpgradeFlags) from
  inline comment to a dedicated table in ADR-0004.
- 🟠 ADR-0010 `TerrainTickResult` should be a `readonly record struct`.
- 🟠 AudioManager (ADR-0010 event subscriber) still has no defined place in the Presentation
  node hierarchy — a future Presentation sub-system, not a conflict.

---

## ADR Dependency Order (topological — no cycles)

```
0001 → 0002 → 0004 → 0005 → 0003 → 0010 → 0006 → 0007 → 0008 → 0009 → 0013 → 0014 → 0015 → 0011 → 0012
```

- **ADR-0011** depends on ADR-0006 (TurnOrchestrator intent sink), ADR-0001 (HexLayout
  screen↔hex), ADR-0015 (Control/render-layer stack), ADR-0003 (event bus turn/phase lifecycle)
  — all Accepted, all earlier in the order. ✅
- **ADR-0012** depends on ADR-0009 (CampaignDirector transition authority), ADR-0004
  (ISaveFileAdapter), ADR-0005 (GameConfig at boot), ADR-0003 (ISimulationEventBus), ADR-0015
  (in-scene render structure), **ADR-0011** (device context + modal lockout) — all Accepted. ✅
- The 0012 → 0011 edge is satisfied (both Accepted); **no cycle**. No ADR depends on a `Proposed`
  or non-existent ADR. All 15 resolve cleanly.

---

## GDD Revision Flags

**None — all GDD assumptions are consistent with verified engine behaviour.** ADR-0011 and
ADR-0012 are pure Presentation/lifecycle layers against existing Foundation/Core interfaces; they
add no upward dependency and contradict no GDD assumption.

Carried housekeeping (unchanged, unrelated to this run): Turn Structure systems-index status is
`Needs Revision` (dead-tie rule superseded by ADR-0006 §6; GDD prose already synced in an earlier
session — the status flip is a pending housekeeping item).

---

## Engine Compatibility (godot-specialist consultation — ADR-0011 & ADR-0012)

The two ADRs written this session had not yet been through a cross-ADR architecture-review engine
pass. The primary engine specialist verified both against the version-pinned Godot 4.6 reference
docs. **Both PASS.** Every engine fact CORRECT; no incorrect, deprecated, or non-existent API; no
anti-patterns.

### ADR-0011 — Input & Platform — PASS

| Engine fact | Verdict |
|-------------|---------|
| Dual-focus system (4.6 — mouse/touch focus separate from KB/gamepad) | Correct |
| `grab_focus()` affects keyboard/gamepad focus only (4.6) | Correct (Risk B4 mitigation exact) |
| AccessKit screen-reader on `Control` (4.5) | Correct |
| SDL3 gamepad driver (4.5/4.6, hotplug + OS mapping) | Correct |
| Recursive `Control.mouse_filter`/focus disable (4.5, stable 4.6) | Correct |
| `InputMap.ActionEraseEvents`/`AddEvent` only — no runtime `AddAction` | Correct |
| Touch-to-mouse emulation disabled | Correct |
| `_UnhandledInput`/`_GuiInput` (no `_Process` polling) | Correct |
| Dual-focus Theme requires two `StyleBox` slots | Correct (Risk noted) |
| `SubViewport.HandleInputLocally` if board under SubViewportContainer | NEEDS-QA (tracked, Risk B5) |

### ADR-0012 — Scene Management — PASS

| Engine fact | Verdict |
|-------------|---------|
| `ResourceLoader.LoadThreadedRequest` stable in 4.6 | Correct |
| `LoadThreadedGetStatus` progress = `Godot.Collections.Array`, `(float)progress[0]` | Correct |
| `LoadThreadedGet` retrieves loaded resource | Correct |
| `SceneTree.ChangeSceneToPacked` (not deprecated `ChangeSceneToFile`) | Correct |
| `ChangeSceneToPacked` defers old-scene free to next idle frame (1-frame double-resident) | Correct (mitigation sound) |
| Autoload persists across scene swap (child of `/root`) | Correct |
| Async `await ToSignal(..., ProcessFrame)` poll, not busy-wait | Correct |
| `async Task` coroutine (not `async void`), try/catch → `GD.PushError` | Correct |

### Items to fold in before the first Presentation story (none blocking, none require ADR revision before acceptance)

1. **C# event unsubscription (cross-ADR 0011↔0012).** `OnExit()` / the `IScreen` lifecycle
   contract must unsubscribe C# events (`IInputDeviceContext.DeviceChanged`,
   `IAccessibilitySettings.SettingsChanged`), not only Godot signals — a freed `Node`'s C# event
   subscribers are not auto-disconnected.
2. **Synchronous `_Ready()` constraint (ADR-0012).** The `IScreen` contract should state
   `_Ready()` must be synchronous (no `await` inside), so the one-`ProcessFrame` gate before
   `Initialize()` reliably guarantees `_Ready()` has completed.
3. **Board input lockout during transition (ADR-0012 Step 1).** The transition lock must also set
   `BattleInputController.InputEnabled = false` — recursive `mouse_filter` does not silence the
   non-`Control` `BoardInputTranslator`'s `_UnhandledInput`.
4. **(micro, ADR-0011)** Cache `InputMap` action names as `StringName` in `BattleInputController`
   / `BoardInputTranslator` hot paths to avoid per-event allocations.

### Engine consistency (advisory)
- Simulation-layer ADRs (0001, 0005–0010, 0013, 0014) confirmed engine-isolated (no rendering/
  scene refs).
- ADR-0012's `RequestTransition(ScreenId, object context)` uses untyped `object` for screen
  context (runtime-checked); acceptable trade-off — consider a sealed `ScreenContext` union if
  non-trivial-context screens grow beyond 3–4.

---

## Pre-Gate Checklist

| Item | State |
|------|-------|
| `tests/unit/` + `tests/integration/` scaffolded | ✅ (scaffold only — no test files yet) |
| `.github/workflows/tests.yml` | ✅ |
| `design/ux/interaction-patterns.md` | ✅ APPROVED |
| `design/ux/accessibility-requirements.md` | ✅ Approved (WCAG 2.1 AA) |
| **GdUnit4 installed + ≥1 example determinism test that runs** | ❌ **— sole outstanding pre-gate infra item** (`addons/` empty) |

Architecture verdict is PASS, but **do not run `/gate-check pre-production` until GdUnit4 is
installed and one example test executes** — that gate previously FAILed in part on this.

---

## Immediate Actions (highest impact first)

1. **Install GdUnit4 (Godot AssetLib) + author 1 example determinism test** — the last pre-gate
   blocker; everything else for the gate is green.
2. **Fold the 3 godot-specialist items (1–3 above) into the `IScreen` interface comment / ADR
   risk sections** — before the first Presentation implementation story, not before gate-check.
3. **Run `/gate-check pre-production`** once GdUnit4 is in.

**Rerun trigger:** re-run `/architecture-review` only if an ADR is added or a GDD requirement
changes — coverage and consistency are otherwise locked.
