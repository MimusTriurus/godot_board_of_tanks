# Architecture Review Report — Iron Hex

> **Date:** 2026-05-31 (re-run 2 — 9 ADRs) · **Engine:** Godot 4.6 · C# (.NET 8+)
> **Mode:** `/architecture-review full` · **GDDs Reviewed:** 10 · **ADRs Reviewed:** 9 (all Status: **Proposed**)
> **Verdict:** **CONCERNS** — coverage rose 44% → **65%** as ADR-0008 (AI) and ADR-0009 (Campaign/Garage) closed the AI, Campaign, and Garage gap clusters. Two blockers carried from the earlier same-day run remain unresolved, and three Core/Feature ADRs are still unwritten.

> Supersedes `architecture-review-2026-05-31.md` (the earlier 7-ADR run), preserved for history.

---

## What changed since the prior run (earlier 2026-05-31, 7 ADRs)

The earlier run reviewed 7 ADRs: 59 ✅ / 39 ⚠️ / 35 ❌. Since then this session wrote **ADR-0008 (AI Decision System)** and **ADR-0009 (Campaign & Garage Persistence)**, and landed the prerequisite amendments those ADRs required: **ADR-0005** (`AiConfig`), **ADR-0006** (`EnumerateLegalActions` + `GetVisibleView` / `VisibleBattleView`), and **ADR-0004** (`profile.json` scope, `campaign.json` extension, `AtomicWrite`, four `[JsonSerializable]` entries). The TR registry (v2, 133 TRs) is unchanged — no re-extraction, all IDs stable, none deprecated.

---

## Traceability Summary

| Status | Prior run (7 ADRs) | **Now (9 ADRs)** | % |
|--------|--------------------|------------------|---|
| ✅ Covered | 59 | **87** | **65%** |
| ⚠️ Partial | 39 | **30** | 23% |
| ❌ Gap | 35 | **16** | 12% |
| **Total** | 133 | 133 | 100% |

### Per-System Coverage

| System | ✅ | ⚠️ | ❌ | Remaining cluster → needed ADR |
|--------|----|----|----|----|
| tank-classes | 10 | 2 | 0 | Bastion stance / per-class arc → refine ADR-0007 |
| terrain | 5 | 2 | **6** | dual-layer model, movement cost, 5 state machines, flooding, unit-coupling → **Terrain State Model ADR (unwritten)** |
| initiative | 5 | 4 | 0 | scoring-formula owner, perf budgets |
| combat-system | 15 | 1 | 0 | animation budgets → ADR-0010 |
| turn-structure | 14 | 2 | 0 | fog detail (ADR-0008), Garage consumer (ADR-0009) |
| garage-supply | **12** | 2 | **0** | was 2/6/6 → **ADR-0009 closed all 6 gaps** (008 lifecycle FSM + 013 upgrade-side remain partial) |
| crew-system | 2 | 6 | **5** | crew model, ranks, brotherhood → **ADR-0013 (unwritten)** |
| upgrades-synergies | 1 | 7 | **5** | slot state machine, gating, combat hooks, auras, emergent-synergy → **ADR-0014 (unwritten)**; supply/economy side now partial via ADR-0009 |
| campaign-operations | **11** | 2 | **0** | was 3/7/3 → **ADR-0009 closed all 3 gaps** (009 modifier-toggles + 012 victory-renderer partial) |
| ai-system | **12** | 2 | **0** | was 2/5/7 → **ADR-0008 closed all 7 gaps** (013 intent-icon + 014 debug-overlay render → ADR-0010) |

**ADR-0008 and ADR-0009 are high-quality and close their clusters.** The 16 remaining gaps concentrate in exactly three unwritten ADRs: **Terrain State Model** (the only Core-layer structural hole), **ADR-0013 Crew**, and **ADR-0014 Upgrades** — plus presentation TRs awaiting ADR-0010.

---

## Cross-ADR Conflicts

### 🔴 Conflict A — ADR-0003 ↔ ADR-0007: event catalog collision (CARRIED · BLOCKING · still unresolved)

Verified present in the current files:

| ADR-0003 (`adr-0003:99,110`) | ADR-0007 (`adr-0007:471,268`) | Problem |
|---|---|---|
| `ShotFiredEvent(AttackerId, TargetId, AttackerPos, TargetPos)` | `ShotFiredEvent(firer, target, axis, ammo, terminalStep)` | **Hard name collision** — two structs, same name, `IronHex.Foundation`, incompatible payloads → won't compile |
| `ShotResolvedEvent` | `ShotPenetratedEvent` | competing "shot result", no supersession stated |
| `CritAppliedEvent(…CritEffect)` | `CritRolledEvent(…critEffect)` | overlapping role |
| `CritEffect { TrackDisabled, GunDisabled, CrewInjured, AmmoExplosion, Fire, Immobilized }` | `CritEffect { None, Stunned, TrackDamaged, TurretLocked, Fire, GunDamaged, AmmoDetonation }` | **two conflicting `CritEffect` enums** |
| `UnitStatusChangedEvent(AddedFlags, RemovedFlags)` | `UnitStateChangedEvent`, `StatusEffectAppliedEvent/Cleared` | flag-diff vs per-effect+duration models |

Genuinely new and non-conflicting in ADR-0007: `ShotRicochetedEvent`, `FireTickEvent`, `PushResolvedEvent`, `AmmoUsedEvent`, `AmmoDetonationEvent`. ADR-0003's only supersession note (`adr-0003:27`) covers ADR-0002's stub — **not** ADR-0007.

- **Impact:** As written, the two ADRs cannot be implemented together — duplicate Foundation type names + two `CritEffect` enums. Undetected collision, not a managed supersession.
- **Resolution (recommended):** ADR-0007 explicitly **supersedes ADR-0003's combat-event subset** — adopt ADR-0007's richer payloads, delete the superseded ADR-0003 combat events + its `CritEffect`, point ADR-0003's catalog at ADR-0007 as the combat-event authority, and correct ADR-0007's "15 unchanged + 11 = 26" count (real total ≈ 15 − 5 + 11 = ~21). Exactly one `ShotFiredEvent` and one `CritEffect` must survive.

### 🟠 Conflict A′ — ADR-0003 catalog now incomplete (NEW this run · LOW · doc)

ADR-0008 introduces `AiActionChosenEvent`; ADR-0009 raises slot-unlock / garage-add events. **None are registered in ADR-0003's catalog.** No name collision (additions, not clashes), but when ADR-0003 is revised to resolve Conflict A it should either become the registry of *all* events or explicitly delegate combat events to ADR-0007 and list the AI/campaign additions.

### ⚠️ Conflict C — net8.0 ↔ net9.0 TFM (CARRIED · escalated to BLOCKING by engine specialist)

`adr-0001:18`, `adr-0002:379-380` scaffold `net8.0`; `adr-0004:48` mandates `.NET 9` for *all* `.csproj` (Android 15+ 16KB pages); ADR-0008/0009 footnote `net9.0-android` alongside `net8.0` desktop. **godot-specialist escalated this to BLOCKING for Android export** and recommends a single `net9.0` (+`net9.0-android`) across all assemblies (see Engine Findings).

### Minor — carried doc items
ADR-0002 §4 stub annotation (Conflict B, doc-only); `BattleOutcome` dead `Draw` enum value (trim when ADR-0003 revised); `architecture.md` §6 staleness (now 9 ADRs exist vs "0 of 88 covered").

---

## ADR Dependency Order — clean DAG, no cycles

```
Foundation:  ADR-0001 Hex
  └ ADR-0002 Determinism (req 0001)
      ├ ADR-0003 Event Bus   (req 0001,0002)   ← reconcile combat events w/ 0007 before Accept
      ├ ADR-0004 Save/Load   (req 0001,0002)   ← amended (profile.json / AtomicWrite / JsonSerializable) ✓
      └ ADR-0005 Data Config (req 0002)          ← amended (Turn/Combat/AiConfig) ✓; must Accept before 0006/0007
          └ ADR-0006 Turn Pipeline   (req 0001,0002,0003,0005)  ← amended (EnumerateLegalActions/GetVisibleView) ✓
              └ ADR-0007 Combat Pipeline (req 0001,0002,0003,0005,0006)
                  └ ADR-0008 AI       (req 0001,0002,0003,0005,0006,0007)
                      └ ADR-0009 Campaign/Garage (req 0001,0002,0003,0004,0005,0006,0008)
```

All upstream follow-up edits ADR-0008/0009 required are landed. No unresolved-dependency flags, no cycles. **All 9 ADRs are `Proposed`, none `Accepted`** → by project rule, no implementation may begin.

---

## GDD Revision Flags (Architecture → Design feedback)

| GDD | Assumption | Reality (ADR/engine) | Action |
|-----|-----------|----------------------|--------|
| turn-structure.md | "dead tie = player loss" | deterministic secondary-metric chain — ADR-0006 §6 | Revise GDD (systems-index already `Needs Revision`) |

No **new** engine-reality revision flags this run. Separately, ADR-0009 carries a **GDD↔GDD data reconcile** (not an engine flag): Op 2 Branch B supply = **+3** (campaign-operations.md) vs **+8** (garage-supply.md). The value is data-driven (`reward-table.json`), so the ADR is value-agnostic — but the **game-designer must reconcile both GDDs**. No systems-index status change is warranted (it is a value conflict, not an architecture contradiction).

---

## Engine Compatibility — godot-specialist verdict: PASS with CONCERNS

| Check | Result |
|--|--|
| ADRs with Engine Compatibility section | 9 / 9 ✅ |
| Engine version agreement | all Godot 4.6 ✅ |
| Post-cutoff API in Core (0008/0009) | None — POCO boundary holds ✅ |
| `OS.GetUserDataDir()` (0009) | unchanged 4.4–4.6 ✅ |
| Deprecated API references | none ✅ |
| TFM consistency | ❌ net8 vs net9 (Conflict C) |

### Engine Specialist Findings (godot-specialist, this run — ADR-0008/0009)

**BLOCKING:**
- **TFM** — standardize on a single `net9.0` desktop + `net9.0-android`. `.NET 9` is non-optional for Android 15+ (16KB pages, a confirmed 4.4→4.5 C# breaking change); a net8/net9 split adds multi-target overhead and a cross-platform `System.Text.Json`/IL2CPP serialization-determinism surface for no benefit. **Action:** amend ADR-0001/0002 scaffold steps `net8.0`→`net9.0`; record the decision in ADR-0004; move Presentation (Godot.NET.Sdk) to net9 too.

**Non-blocking → fold in as Verification items before Accepted:**
- **ADR-0008** `VisibleBattleView` must be a `readonly record struct` with **no reference-type fields pointing into live `BattleState`** — the off-thread `Task.Run` + `CallDeferred` pattern (correct for 4.6) is only race-free if the snapshot is immutable *by type*, not by convention.
- **ADR-0009** `AtomicWrite` temp file must be written **in the same directory as the target** (not a system temp dir) — otherwise `File.Move` degrades to copy+delete on Android tmpfs and loses atomicity.
- **ADR-0008** event-bus leak: resolve the "battle-scoped bus *or* explicit `Dispose`" into a **single mandatory path** (ADR-0003 lifecycle should settle it); if campaign-scoped, `Dispose` in a `finally` + a test asserting zero subscriptions post-battle.

**Confirmed correct (no change):** ADR-0008/0009 POCO + no-Godot claims; the off-thread `Task.Run`+`CallDeferred` threading pattern; IL2CPP GC spike gate (suggest the spike evaluate struct-of-arrays `BattleState` as the primary mitigation); `File.Move` rename atomicity on same-volume `user://` + `.bak` backstop (fsync caveat is slightly Windows-imprecise — an implementation comment, not a blocker).

---

## Architecture Document Coverage (`architecture.md`)

Carried staleness: §6 ADR Audit still reads "0 of 88 covered" (9 ADRs now exist); Event Bus / Save-Load module sketches superseded by ADR-0003/0004; Data-Flow Scenario 2 places initiative recompute in Phase 4 — ADR-0006 §4 corrects it to Phase 1. Recommend an `architecture.md` refresh once the ADR stack is Accepted.

---

## Verdict: CONCERNS

- **Why not PASS:** the ADR-0003 ↔ 0007 event collision is real and still undeclared; the net8/net9 TFM is now specialist-escalated to BLOCKING; three ADRs remain unwritten (Terrain State Model — a Core-layer hole — plus Crew and Upgrades); all 9 ADRs are still `Proposed`.
- **Why not FAIL:** no Foundation mechanism is broken; the event collision is a reconcilable supersession (same class as 0002→0003); AI, Campaign, Garage, Combat, and Turn pipelines are now near-complete and high-quality. The remaining gaps are planned ADRs, not oversights.

### Blocking Issues to Clear Before a Pre-Production Gate
1. **Reconcile ADR-0003 ↔ ADR-0007 event catalog** — one `ShotFiredEvent`, one `CritEffect`; correct the count; declare supersession; register the new AI/campaign events (Conflict A′).
2. **Resolve net8/net9 TFM** → single `net9.0` (engine-specialist BLOCKING). Amend ADR-0001/0002, record in ADR-0004.
3. **Write the Terrain State Model ADR** (only Core-layer gap).
4. **Write ADR-0013 (Crew) + ADR-0014 (Upgrades)** — Feature-layer gap clusters (10 gaps between them).
5. **Advance ADR-0001 → 0009 to Accepted** in DAG order (0005 before 0006/0007), folding in the 5 ADR-0007 specialist fixes + 3 new ADR-0008/0009 verification items.
6. **Sync turn-structure GDD** dead-tie rule; **game-designer reconciles** Op 2 Branch B supply (3 vs 8).

### Required ADRs (priority order)
1. **Terrain State Model** (new, Core) — terrain-001/002/003/005/008/010
2. **ADR-0013 Crew Rank/Condition/Brotherhood** — 5 crew gaps
3. **ADR-0014 Upgrade Slot State Machine + combat hooks** — 5 upgrade gaps
4. **ADR-0010 Rendering/Overlay** — presentation TRs (combat-015, ai-013/014, campaign-012, upgrades-012)

---

## Pre-Gate Checklist (Glob)

| Artifact | Status | Action |
|---|---|---|
| `tests/unit/`, `tests/integration/` | ❌ absent | run `/test-setup` |
| `.github/workflows/tests.yml` | ❌ absent | run `/test-setup` |
| `design/**/accessibility-requirements.md` | ❌ absent | run `/ux-design` |
| `design/**/interaction-patterns.md` | ❌ absent | run `/ux-design` |

`/gate-check pre-production` will not pass on this state and is not offered until the above exist and the blocking issues are cleared.

---

## Re-run Trigger
Re-run `/architecture-review` after the Terrain State Model ADR (next), ADR-0013, and ADR-0014 are written. When stories and tests exist, run `/architecture-review rtm` for the full GDD → ADR → Story → Test chain.
