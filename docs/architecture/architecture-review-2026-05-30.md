# Architecture Review Report — Iron Hex

> **Date:** 2026-05-30
> **Engine:** Godot 4.6 · C# (.NET 8+)
> **Mode:** `/architecture-review full`
> **GDDs Reviewed:** 10 · **ADRs Reviewed:** 5 (all Status: Proposed)
> **Verdict:** **CONCERNS** (advisory — no blocking conflicts; architecture foundationally sound but materially incomplete)

---

## Inputs Note

`docs/architecture/tr-registry.yaml` was **empty** at review time — it held `requirements: []`
and example comments only. The 88 TR-IDs referenced throughout `architecture.md` were never
persisted by `/create-architecture`. This review re-extracted **133 technical requirements**
from the 10 GDDs and registered them as the stable baseline (registry version 2). Future
reviews and `/create-stories` reference these IDs.

---

## Traceability Summary

| Status | Count | % |
|--------|-------|---|
| ✅ Covered (existing ADR addresses it) | 21 | 16% |
| ⚠️ Partial (mechanism present, behavioral rule needs an unwritten ADR) | 41 | 31% |
| ❌ Gap (no ADR) | 71 | 53% |
| **Total** | **133** | 100% |

**Interpretation:** The 5 written ADRs are all Foundation-layer and cross-cutting
(hex math, determinism boundary + PCG32 RNG, event bus, save/load, data-config). They
cover the *mechanisms* well. The 53% gap is almost entirely Core / Feature / Presentation
*behavioral* requirements that depend on ADR-0006 through ADR-0010 — listed as Required in
`architecture.md` but not yet written. This is an architecture that is foundationally sound
but incomplete by design, not one that is broken.

### Per-System Coverage

| System | ✅ | ⚠️ | ❌ | Primary uncovered cluster → needed ADR |
|--------|----|----|----|----------------------------------------|
| tank-classes | 3 | 2 | 7 | armor/pen/HP/overkill/AP/Bastion/Suppression → ADR-0007 / 0006 |
| terrain | 2 | 4 | 7 | dual-layer model, movement cost, state machines, flooding → (no Terrain ADR planned) |
| initiative | 2 | 5 | 2 | Tactician override, queue handoff → ADR-0006 |
| combat-system | 4 | 3 | 9 | 4-step pipeline, status, crit, push, detonation, preview → ADR-0007 |
| turn-structure | 1 | 5 | 10 | phases, AP, ambush, reaction fire, win conditions, Tactician → ADR-0006 |
| garage-supply | 2 | 5 | 7 | supply economy, repair, trophies, lifecycle → ADR-0009 / 0014 |
| crew-system | 2 | 5 | 6 | crew model, ranks, brotherhood → ADR-0013 |
| upgrades-synergies | 1 | 2 | 10 | slot gating/state machine, combat hooks, auras → ADR-0014 / 0007 |
| campaign-operations | 2 | 7 | 4 | state machine, branch flags, modifiers, turn-timer → ADR-0009 |
| ai-system | 2 | 3 | 9 | 3-layer AI, 100ms budget, fog, planning → ADR-0008 |

### Covered Requirements (the foundational wins)

- **ADR-0001 (Hex):** TR-tank-classes-001/009, TR-combat-system-002 — armor facing, axes, ricochet reflection geometry.
- **ADR-0002 (Determinism + PCG32):** TR-combat-system-003/014, TR-terrain-006, TR-initiative-004, TR-crew-system-004, TR-ai-system-004 — every "deterministic / single seeded RNG / integer math" requirement.
- **ADR-0004 (Save/Load):** TR-garage-supply-001.
- **ADR-0005 (Data Config):** TR-tank-classes-010, TR-terrain-011, TR-initiative-008, TR-combat-system-009, TR-turn-structure-015, TR-garage-supply-010, TR-crew-system-012, TR-upgrades-synergies-004, TR-campaign-operations-005/006, TR-ai-system-007 — every "data-driven / no hardcoded values" requirement.

### Structural Gap — Terrain has no dedicated ADR

`architecture.md`'s ADR-0006 covers only the terrain-tick *ordering* inside the Turn Structure
pipeline. The terrain **dual-layer state model** (TR-terrain-001/002), per-class movement cost
(003), and the five time-driven state machines (005, 008) have no architectural home.
**Recommend adding a "Terrain State Model" ADR to the Required list.**

---

## Cross-ADR Conflicts

### Conflict 1 — ADR-0002 ↔ ADR-0003: event catalog naming/signatures
- **Type:** Integration contract · **Severity:** LOW (documented supersession; stale code remains)
- ADR-0002 §4 shows a 5-event stub (`CombatResolvedEvent`, `TankDestroyedEvent`, `InitiativeResolvedEvent`, `TurnPhaseChangedEvent(TurnPhase)`). ADR-0003's canonical catalog renames these (`ShotResolvedEvent`, `UnitDestroyedEvent`, no `InitiativeResolvedEvent`) and redefines `TurnPhaseChangedEvent(int, TurnPhase, TurnPhase)`. ADR-0003 declares supersession, but ADR-0002's literal sample would produce duplicate/conflicting Foundation types if implemented verbatim.
- **Resolution:** Annotate ADR-0002 §4 "⚠️ Superseded by ADR-0003 — illustrative only" (ADR-0003 migration step 6 already calls for this).

### Conflict 2 — ADR-0001/0002 (net8.0) ↔ ADR-0004 (net9.0)
- **Type:** Engine/Platform version · **Severity:** CONCERN
- ADR-0001/0002 scaffold all assemblies at `net8.0`; ADR-0004 establishes Android 15+ requires `net9.0` (16KB page — confirmed `breaking-changes.md` 4.4→4.5).
- **Resolution options:** (1) single `net9.0` now (specialist-recommended; no net8.0-exclusive API in use); (2) multi-target `net8.0;net9.0` (unnecessary); (3) keep net8.0, defer Android, track TFM upgrade as a named prerequisite story. Decide before any ADR reaches Accepted.

### Doc-staleness (not a decision conflict) — `architecture.md` vs ADRs
`architecture.md` predates the ADRs ("No ADRs exist yet" §6) and sketches a generic
`Publish<TEvent>`/`Subscribe<TEvent>` bus that ADR-0003 explicitly rejects, plus `FileAccess.StoreString()`
writes that ADR-0004 supersedes with `System.IO.File`. Recommend updating `architecture.md`
§6 ADR Audit + the Event Bus / Save-Load module sketches to point at the now-written ADRs.

---

## ADR Dependency Order

Clean DAG — **no cycles.**

```
Foundation (no deps):
  1. ADR-0001  Hex Coordinate System
Depends on 0001:
  2. ADR-0002  Deterministic Sim Core Boundary  (requires 0001)
Depends on 0002 (0003 also on 0001):
  3. ADR-0003  Event Bus Architecture           (requires 0001, 0002)
  4. ADR-0004  Save/Load Serialization          (requires 0001, 0002)  ┐ parallel
  5. ADR-0005  Data Config Pipeline             (requires 0002)        ┘
```

⚠️ **All 5 ADRs are `Proposed`, none `Accepted`.** Per project rule ("stories referencing a
Proposed ADR are auto-blocked") and architecture principle 5 ("Foundation ADRs 0001–0005 must
reach Accepted before any Core code"), **no implementation can begin** until these are advanced
to Accepted in the order above.

---

## GDD Revision Flags

**None.** Every GDD engine assumption is consistent with verified Godot 4.6 behaviour. All
push/displacement mechanics (combat, terrain) specify grid-logical discrete resolution, not
physics — aligning exactly with ADR-0002's Jolt-isolation rule. No GDD relies on a contradicted
post-cutoff API. **No systems-index changes required.**

---

## Engine Compatibility

| Check | Result |
|-------|--------|
| ADRs with Engine Compatibility section | 5 / 5 ✅ |
| Engine version agreement | All Godot 4.6 ✅ |
| Deprecated API references | None ✅ |
| `FileAccess.Store*`→bool HIGH RISK (4.4) | Sidestepped — ADR-0004 uses `System.IO.File.WriteAllText` ✅ |
| Post-cutoff APIs verified | `FileAccess.GetFileAsString`/`FileExists`, `OS.GetUserDataDir` — unchanged 4.4–4.6 ✅ |
| Version (TFM) consistency | ❌ net8.0 vs net9.0 — see Conflict 2 |

### Engine Specialist Findings (godot-specialist) — verdict CONCERNS, no BLOCKING
- **[CONCERN] ADR-0005 export-preset gap:** `.gdignore` suppresses import sidecars but does NOT exempt `game-config.json` from needing an explicit `assets/data/*.json` entry in the export preset Include-Files filter. Without it, `FileAccess.GetFileAsString` returns empty in exported builds → hard crash. Orthogonal concerns; migration plan conflates them.
- **[CONCERN] ADR-0005 error-path conflation:** `FileAccess.GetFileAsString` returns `""` (not null, no throw) on read error of an existing file → loader reports "malformed" when the real cause is "unreadable." Add a code comment.
- **[CONCERN] Android net9.0** should be a tracked prerequisite story, not just a risk note. Single `net9.0` recommended over multi-targeting.
- **[ENHANCEMENT]** ADR-0004 should confirm `HexCoord`'s `Q,R,S` round-trip under the camelCase policy (→ `q,r,s`); no `[JsonConstructor]` needed for the record struct.

---

## Architecture Document Coverage (`architecture.md`)

- All 10 systems appear in the layer map and module ownership tables ✅
- Data-flow scenarios cover the 4 major cross-system flows ✅
- §6 ADR Audit says "No ADRs exist / 0 of 88 covered" — now stale (5 ADRs exist) ⚠️
- Module API sketches for Event Bus and Save/Load superseded by ADR-0003/0004 ⚠️

---

## Verdict: CONCERNS

No blocking cross-ADR conflicts. The 5 written ADRs are high-quality, internally consistent,
engine-accurate, and form a clean dependency DAG.

- **Why not PASS:** 53% of requirements (71/133) have no ADR — including the entire combat
  resolution pipeline (ADR-0007) and turn structure pipeline (ADR-0006), both Core-layer. All
  5 existing ADRs are still Proposed, so by the project's own rule no coding can start.
- **Why not FAIL:** Zero blocking conflicts; the foundational decisions are made, sound, and
  traceable. The gaps are the next planned ADRs, not oversights.

> **Gate impact:** A `/gate-check pre-production` will NOT pass on this state. At minimum,
> ADR-0006 (Turn Structure) and ADR-0007 (Combat) must be written and ADR-0001–0005 advanced
> to Accepted before the gate can clear.

### Blocking Issues to Clear Before a Pre-Production Gate
1. Write **ADR-0006 Turn Structure Phase Pipeline** (unblocks 10 turn-structure + several initiative/terrain TRs).
2. Write **ADR-0007 Combat Resolution Pipeline** (unblocks 9 combat + tank-class rule TRs).
3. Advance **ADR-0001 → 0005 to Accepted** (DAG order), folding in the 4 specialist CONCERN fixes first.
4. Resolve the **net8.0/net9.0 TFM decision** (Conflict 2).

### Required ADRs (priority order)
1. ADR-0006 Turn Structure Phase Pipeline — Core, highest fan-out
2. ADR-0007 Combat Resolution Pipeline — Core, heart of the game
3. Terrain State Model ADR (new — not currently planned) — Core
4. ADR-0008 AI Architecture & 100ms Budget (QQ-02 spike) — Feature
5. ADR-0009 Campaign Meta Persistence & State Machine — Feature

---

## Re-run Trigger

Re-run `/architecture-review` after each new ADR is written to verify coverage improves. When
stories and tests exist, run `/architecture-review rtm` for the full GDD → ADR → Story → Test chain.
