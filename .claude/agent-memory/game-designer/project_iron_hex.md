---
name: project-iron-hex
description: Iron Hex game concept — deterministic turn-based hex tank tactics. Current mechanical state, GDD set, and open cross-system risks as of 2026-07-10 IGOUGO migration.
metadata:
  type: project
---

Iron Hex is a deterministic turn-based hex-grid tank tactics game, PvE campaign of ~14-15 battles across 5 operations, 3-tank squads. Godot 4.6/C#. Core pillars: Determinism, Readability, Compactness, Depth Without Complexity, Anti-Grind (see `design/gdd/game-concept.md`).

**Full GDD set (all 9 systems, all "In Review" as of 2026-07-03 cross-review):**
`game-concept.md`, `systems-index.md`, `turn-structure.md`, `combat-system.md`, `tank-classes.md`, `terrain.md`, `garage-supply.md`, `campaign-operations.md`, `upgrades-synergies.md`, `crew-system.md`, `ai-system.md`. Initiative system (formerly a 10th GDD) was deleted 2026-07-10.

**Current mechanical state (post-2026-07-10 IGOUGO migration — supersedes anything about per-unit Initiative or a D6 crit table):**
- **No D6 crit table anywhere** (CD-COMBAT-NO-CRIT, 2026-06-17). Combat is 4-step: axis check → ricochet (AP only) → rank-margin penetration gate (Formula 4.2a) → overkill/deterministic Ammo Detonation. SPG class was removed entirely.
- **Penetration is a rank-margin gate**, not raw pen-vs-armor: `rank_margin = gunRank + faceTierBonus − armorRank_effective ≥ 0` (faceTierBonus front −1/side 0/rear +1, AP-only). Front penetrates only strictly-higher rank; rear penetrates one-below; Light can never crack Heavy except via a pre-breached rear.
- **HE and HEAT swapped roles** (2026-07-03): HE is now a 0-damage **control shell** (front→Ambush Blocked, side→Track Damaged, rear→Fire) and destroys walls/obstacles. HEAT is the **deep-penetration pass-through** shell (+1 gunRank gate, pierces to the next tank on-axis, no status).
- **Breach** (§3.9 combat-system.md): penetrating a face marks it Breached (−1 ArmorRank, gate-only, no stack), persists to campaign save, repairable via garage Field Maintenance (2 supply/face) — this is also the de facto replacement for the dead Track/Gun-Damaged repair sink.
- **Turn structure is now parameterized IGOUGO**, not per-unit Initiative: Player Phase then Enemy Phase (order set by `first_mover`, default `player_always`); within a side, controller freely orders its own 3 tanks ("squad orchestration"); Reaction Fire resolves twice/round (once after each side-phase). Terrain's old initiative modifiers re-homed: Road→+1 Max Move, Forest→blocks HE/HEAT axis (not AP), Hill→high-ground line-of-fire (target any tank on axis).
- Range is uniform 6 for all classes (widened from 4, 2026-06-18).

**Known open/unresolved items as of last review (2026-07-10 holistic pass):**
- Several crew/upgrade skills are explicitly "pending the skills rework" because they referenced the deleted crit table (Sniper, Killer, Destroyer's differentiation, Spaced Armor's crit half, Ace Brotherhood reroll).
- **Alpha-strike concern (flagged BLOCKING in 2026-07-10 holistic review):** `player_always` first_mover + twice-per-round Reaction Fire is claimed to be mitigated by "deployment range" — but no GDD actually defines a deployment-range rule, and Reaction Fire structurally cannot fire on Round 1 (no enemy has had a turn yet to set ambush). The mitigation is asserted in `turn-structure.md`'s Design History note but not implemented in rule text.
- **Squad orchestration attention-budget concern (flagged BLOCKING same review):** freely ordering 3 tanks per side-phase adds a new decision layer with no stated UI/scaffolding treatment anywhere, on top of an already-dense per-turn system count (AP, Max Move cap, facing, ammo, terrain's two penetration paths, status effects, Breach).
- AI system (`ai-system.md`) difficulty tuning was last reconciled 2026-06-17, predating the IGOUGO migration — has not been re-validated against the new first-mover agency shift.
- Terrain-tempo layer (forest/hill) may be flattened post-re-home: situational single-clause bonuses replacing what was a continuous per-round initiative bonus.

**Why:** IGOUGO is a very recent (2026-07-10), fast-moving change that touched turn-structure, combat, terrain, tank-classes, and crew-system simultaneously. Memory needs to track the *current* rule state, not the 2026-05-30 initial-draft state, to avoid citing dead mechanics (D6 crit, SPG class, per-unit Initiative) in future reviews.

**How to apply:** Before citing any specific combat/turn-order mechanic, verify against current file state — this doc reflects the 2026-07-10 snapshot. If asked to re-review post-fixes, check whether the alpha-strike and squad-orchestration BLOCKING items were addressed.
