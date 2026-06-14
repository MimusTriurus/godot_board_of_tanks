# Architecture Review Report — Iron Hex

> **Date:** 2026-05-31 (re-run 5)
> **Engine:** Godot 4.6 · C# (.NET 9 — single `net9.0` / `net9.0-android`)
> **Mode:** `/architecture-review full`
> **GDDs Reviewed:** 10 · **ADRs Reviewed:** 13 (0001–0010, 0013, 0014, **0015 — new**)
> **Supersedes:** `architecture-review-2026-05-31-12adr.md` (preserved as a dated record)

---

## Verdict: CONCERNS (no blockers) — strongest result to date; architecture coverage is COMPLETE (0 gaps)

Advisory. There are **no blocking cross-ADR conflicts** and **no coverage gaps**. The new
ADR-0015 (Rendering/UI) closes the last requirement gap and promotes 4 presentation partials to
Covered. Remaining work to PASS the pre-production gate is lifecycle/polish, not architecture:

1. Fold the 6 ADR-0015 engine clarifications below (items 1–2 before its first Presentation story).
2. Flip ADRs 0001–0015 → **Accepted** (ADR-0005 config keystone first; Principle 5 blocks coding until Accepted).
3. Install GdUnit4 + 1 example determinism test (only outstanding pre-gate infra item).

---

## Traceability Summary

| | Covered | Partial | Gap | Total |
|---|---|---|---|---|
| Prior (12-ADR, re-run 4) | 118 (89%) | 14 (11%) | 1 (1%) | 133 |
| **This run (13-ADR, re-run 5)** | **123 (92%)** | **10 (8%)** | **0 (0%)** | **133** |

Registry stays **v2 / 133 entries** — 0 new, reworded, or deprecated TR-IDs.

### What ADR-0015 closed

| TR-ID | Requirement (short) | Prior | Now | Covering mechanism in ADR-0015 |
|-------|---------------------|-------|-----|--------------------------------|
| TR-upgrades-synergies-012 | Garage UI latency (open ≤100ms / select ≤50ms / confirm ≤200ms) | ❌ **Gap** | ✅ | Threaded portrait preload via `ResourceLoader.LoadThreadedRequest()` gated by `LoadThreadedGetStatus()`; never cold-loaded on `_Ready()`. Three budgets are a Done gate (validation criterion 3). |
| TR-combat-system-015 | Animation budgets decoupled from logic | ⚠️ | ✅ | Sim resolves instantly+synchronously and emits events; Presentation buffers in `Queue<SimEvent>` drained by a tween processor (`CreateTween()` + `await ToSignal`). Animation duration never feeds back to sim. |
| TR-ai-system-013 | Intent icon + Why? + battle log | ⚠️ | ✅ | L2 `_Draw`/HUD render the intent icon; Why? + log are Control panels reading event/log data (data side ADR-0008). |
| TR-ai-system-014 | Debug overlay (non-shipped) | ⚠️ | ✅ | Optional L2 overlay node toggled off in shipped builds (top-3 data side ADR-0008). |
| TR-campaign-operations-012 | Victory narrative renderer | ⚠️ | ✅ | Control-tree victory screen consumes `BattleEndedEvent` + campaign data (data side ADR-0009). |

**0 gaps remain.** The **10 remaining partials** are all non-presentation "mechanism-present"
partials (the governing ADR covers the mechanism; the un-enumerated nuance is data-driven/config).
None regressed; none is promotable by a presentation-layer ADR:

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

**No new TRs implied.** ADR-0015 is greenfield presentation against existing Foundation/Core
interfaces; it adds no upward dependency and no new simulation-side requirement. Accessibility
constraints (AccessKit, dual-focus, 44×44 dp, no-hover) originate from
`design/ux/accessibility-requirements.md` and platform notes — honored by the ADR, not new
GDD-derived registry requirements.

---

## Cross-ADR Conflicts

**No blocking conflicts.** ADR-0015 is a pure consumer: it subscribes `ISimulationEventBus`, reads
`IReadOnlyBoardQuery` / `IReadOnlyTerrainQuery`, owns **no** simulation state, defines/renames
**no** events, and its animation queue explicitly never feeds back into the sim (validation
criterion 5 asserts replay determinism). State ownership, integration contracts, event catalog,
and pattern (event-driven vs direct-call) all checked clean.

Two LOW/advisory documentation nits:

- **Nit-1 (advisory, dependency completeness):** ADR-0015 consumes `IReadOnlyBoardQuery`, which is
  defined in **ADR-0007** (`IronHex.Foundation`), but lists only ADR-0002/0003/0010/0005 in its
  Depends On. Add "Reads: ADR-0007 — `IReadOnlyBoardQuery`". Cosmetic; usage is read-only and matches.
- **Nit-2 (LOW, carried, pre-dates 0015):** ADR-0007 prose at line 662 still reads "26 total" and
  line 467 computes a combat-era subtotal of 21. Correct catalog total is **28** (confirmed in
  ADR-0003 lines 73/218). Fix when ADR-0007 is next edited.

### Event collision re-verification (carried RESOLVED)
- `struct ShotFiredEvent`: **zero** duplicate definitions across all ADRs.
- `enum CritEffect`: exactly **one** definition — `adr-0007:268`.
- ADR-0003 supersession notes present at lines 27 / 68 / 514; ADR-0007 §7 replacement table at lines 469–473.
- Catalog total **28** (adr-0003:73, breakdown :218; CI contract test asserts count == 28).
- ADR-0015 introduces no event → cannot reintroduce the collision. **No regression.**

---

## ADR Dependency Order (topological — no cycles)

```
0001 → 0002 → 0004 → 0005 → 0003 → 0010 → 0006 → 0007 → 0008 → 0009 → 0013 → 0014 → 0015
```

- **ADR-0015 hard deps:** ADR-0002 (sim core boundary) + ADR-0003 (event bus). Reads: ADR-0005
  (visual config), ADR-0007 (`IReadOnlyBoardQuery`), ADR-0010 (`IReadOnlyTerrainQuery`).
- **ADR-0015 is a pure sink** — nothing depends on it. Unwritten ADR-0011 (Input) / ADR-0012
  (Scene Management) would consume this layer contract later; neither carries exclusive TRs, so
  neither blocks. No cycles. No dependency on a non-existent or forbidden ADR.
- **All 13 ADRs still `Proposed`.** ADR-0015's hard deps 0002 + 0003 (and read-targets 0005/0007/0010)
  must reach Accepted before any Presentation story can leave the auto-blocked state.

---

## GDD Revision Flags

**No new flags.** ADR-0015's engine findings are internal-to-ADR concerns, not GDD-contradicting.
The TileMapLayer 90°-atlas-rotation fact overrides art-bible §8.D item 8 (already captured inside
ADR-0015), which is an art-bible note, not a systems-index GDD flag.

Carried (unchanged): Turn Structure systems-index status is `Needs Revision` (dead-tie rule
superseded by ADR-0006 §6 — GDD prose already synced in earlier sessions; the status flip is a
pending housekeeping item, unrelated to this run).

---

## Engine Compatibility (godot-specialist consultation)

**ADR-0015 engine verdict: CONCERNS — no FAIL, no blockers.** All 11 engine facts in ADR-0015
verified **CORRECT** against the version-pinned 4.6 reference docs:

| Fact | Verdict |
|------|---------|
| 5-layer CanvasLayer stack | Correct (diagram CanvasModulate placement nit — see item 1) |
| TileMapLayer 90°-only atlas rotation → 6 road frames | Correct for atlas tiles (4.6 added scene-tile free rotation — does not apply to atlas roads; see item 6) |
| CanvasModulate board tint; no Light2D | Correct (idiomatic for Compatibility renderer) |
| Shader Baker (4.5+) | Correct |
| Chamfer = StyleBoxTexture nine-slice (StyleBoxFlat has no chamfer) | Correct |
| 6-facing discrete sprites + shared desaturation ShaderMaterial | Correct (per-unit uniform caveat — see item 2) |
| AccessKit dual-focus (4.5+) | Correct (QA with real screen reader advised) |
| Threaded portrait preload via ResourceLoader.LoadThreadedRequest() | Correct (async poll advised — see item 4) |
| StringName for AnimationPlayer names | Correct — **required** in 4.6 |
| `Texture` (not `Texture2D`) shader sampler | Correct — required since 4.4 |
| `DuplicateDeep()` for deep resource clones | Correct — required since 4.5 |

**net9.0 / net9.0-android TFM confirmed engine-sound:** Godot 4.6 requires .NET 8 minimum; Android
15+ / Google Play requires .NET 9 for 16KB page alignment. Single `net9.0` satisfies non-Android
targets; `net9.0-android` covers the Android export. ADR-0015 is the first `Godot.NET.Sdk`
assembly (`IronHex.Presentation`) — see consistency item 5.

### Items to fold into ADR-0015 before Accepted (none blocking)

1. **(medium — real visual-bug risk)** Fix the CanvasModulate placement in the ASCII diagram. It
   shows L1-only, contradicting the prose (must tint L0–L3). Correct it to a board-group container
   node parenting L0–L3 with CanvasModulate as its child (must NOT parent the L4 HUD layer).
2. **(medium)** Resolve shared `ShaderMaterial` vs per-unit instance for **in-battle** desaturation:
   binary disabled/enabled → one shared material instance (batch preserved); progressive per-unit
   drain → per-instance material (batch breakage accepted that frame). Portrait drain is already
   correctly handled as a CPU-side `modulate` animation.
3. **(low)** Add active-Tween `Kill()` on `_ExitTree()` (not just queue `Clear()`) — a live tween
   finishing after teardown calls back into a freed node.
4. **(low)** Specify async/coroutine polling for `LoadThreadedGetStatus()` (`await ToSignal(...)`
   between polls), not a main-thread busy-wait, to protect the 60fps budget during battle→garage.
5. **(consistency)** Reference ADR-0004's net9 TFM resolution in Engine Compatibility / Dependencies;
   confirm `IronHex.Presentation.csproj` uses `net9.0` / `net9.0-android`.
6. **(nuance)** One sentence clarifying 4.6 scene-tile free-rotation does NOT apply to atlas-sourced
   road tiles — prevents a future dev from assuming arbitrary atlas-tile rotation is now free.

### Engine consistency flags (advisory)
- **Naming:** ADR-0002/0003/0010 use concrete `BattleRenderer`; ADR-0015 introduces interface
  `IBattlePresenter`. Unify as `BattleRenderer : IBattlePresenter` or note the unification.
- **AudioManager** is referenced by ADR-0010 as an event subscriber but has no defined place in the
  Presentation node hierarchy yet (gap, not conflict) — a future Presentation sub-system to define.
- **B-2 / B-6 (low):** L2 `_Draw()` should batch draw commands (single polyline over per-segment
  `DrawLine()`) and call `queue_redraw()` only on state change. `CanvasGroup` noted as a future
  optimization if draw calls ever creep up (current ~10–21 vs ≤1000 budget — ample headroom).
- Simulation-layer ADRs (0001, 0005–0010, 0013, 0014) confirmed engine-isolated (no rendering refs).

---

## Pre-Gate Checklist

| Item | State |
|------|-------|
| `tests/` scaffolded (unit/ integration/ smoke/ evidence/) | ✅ (scaffold only — no test files yet) |
| `.github/workflows/tests.yml` | ✅ |
| `design/ux/interaction-patterns.md` | ✅ (APPROVED) |
| `design/ux/accessibility-requirements.md` | ✅ (Approved, WCAG 2.1 AA) |
| **GdUnit4 installed + ≥1 example determinism test that runs** | ❌ **— sole outstanding pre-gate infra item** |

Do **not** offer `/gate-check pre-production` until GdUnit4 is installed and at least one example
test executes (the prior gate-check FAILed in part on this).

---

## Immediate Actions (highest impact first)

1. **Fold ADR-0015 items 1–2** (CanvasModulate diagram + ShaderMaterial resolution) — they carry
   real first-story bug risk.
2. **Install GdUnit4 (Godot AssetLib) + author 1 example determinism test** — last pre-gate blocker.
3. **Bulk-accept ADRs 0001–0015** — ADR-0005 (config keystone) first, then the dependency order
   above. Optionally fold the remaining ADR-0015 items 3–6 and Nits 1–2 in the same pass.

**Rerun trigger:** re-run `/architecture-review` after the bulk-accept (status flip) to confirm the
matrix is unchanged and all ADRs read `Accepted`, then run `/gate-check pre-production`.
