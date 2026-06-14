# Cross-GDD Review Report — Iron Hex

**Date:** 2026-05-30
**GDDs Reviewed:** 10 system GDDs + game-concept + systems-index
**Mode:** full (consistency + design-theory + cross-system scenario)
**Registry:** `design/registry/entities.yaml` is empty — consistency relied on full GDD reads. Run `/consistency-check` afterward to populate it.

## Reading this report

Findings fall into two classes:

- **Authoring drift** — the 10 GDDs were generated in parallel from a single source wiki (Iron Hex internal GDD v3.0). Subagents introduced numeric/wording divergences that contradict each other and sometimes the source. These are mechanical fixes; one GDD usually already holds the correct, source-faithful value.
- **Source-inherent design tensions** — issues present in the original Iron Hex design (RNG vs. the Determinism pillar; the deterministic-kill combo). These need a creative-director *decision*, not just an edit.

Pillars: Determinism · Readability · Compactness · Depth Without Complexity · Anti-Grind.
Engine: not configured (`[TO BE CONFIGURED]`; reference dir pins Godot 4.6).

---

## Consistency Issues

### 🔴 Blocking

- **C-1 — Overkill formula defined two incompatible ways.** `tank-classes.md` (Overkill Check): `damage_dealt >= threshold`; `combat-system.md` §4.4: `excess_damage >= threshold`. Opposite results (Heavy HP4 hit for 5 → Destroyed vs Disabled). Source uses `excess ≥ threshold` → `tank-classes.md` drifted. Governs all capture/destroy logic.
- **C-2 — Medium AP/turn: 2 vs 3.** `tank-classes.md` stat block = 2 (source-correct); `turn-structure.md` rule 6 + tuning knob = 3. turn-structure is wrong.
- **C-3 — Anti-tank ditch stuck duration: 1 turn (`terrain.md`) vs 2 turns (`combat-system.md`).** Source: push→2 turns, ram→1 turn. Each GDD captured half.
- **C-4 — Penetration input range** in `combat-system.md` §4.1 capped at 1–10; actual range 4–11 base, 14 with APDS. Boundary validation rejects valid shots.
- **C-5 — HP input range** in `combat-system.md` §4.3 capped at 0–6; Heavy has 8 HP. Mishandles Heavies.
- **C-6 — "Track Upgrade" (+1 initiative)** in `initiative.md` references an upgrade absent from `upgrades-synergies.md` and `crew-system.md`. Orphaned modifier with no implementing system.
- **C-7 — Bastion misattributed.** `terrain.md` trench note calls Bastion a "crew ability"; it is a Tank-Classes class passive.
- **C-8 — Repair-cost formula vs its own worked example** in `garage-supply.md`: formula `hp×(1+surcharge)` → 24; sink/faucet note says 10. Balance analysis built on the wrong figure.
- **C-9 — Track/gun repair cost (−2) dual-owned** by `garage-supply.md` and `combat-system.md`. No single source of truth.
- **C-10 — Terrain tick phase** (fire/smoke/flood) is a reverse dependency `terrain.md` declares but `turn-structure.md` never acknowledges.
- **C-11 — Suppression area & ambush-block wording** diverge: `tank-classes.md` ("adjacent to impact hex" / "cannot execute ambush actions") vs `combat-system.md` ("adjacent to target" / "cannot declare Reaction Fire" + an open question that contradicts the resolved rule).

### ⚠️ Warnings

- Dependency asymmetries: `tank-classes`↔`initiative` direction inverted; AI↔Crew not reciprocal; systems-index Crew deps omit Combat/Turn-Structure/Initiative; combat↔turn-structure circularity only noted in systems-index.
- "Disoriented" (combat) vs "Disorientation" (initiative) status name drift.
- Orphaned HE-fire-threshold table row in `combat-system.md` §3.4 (no associated rule text).
- "Supply unit" battlefield entity referenced in `crew-system.md` injury rule, never defined in `garage-supply.md`.
- "Arc fire" referenced in `combat-system.md` edge case, undefined anywhere.
- "Charge" mislabeled as a crew skill in `upgrades-synergies.md` synergy matrix (it is a push action).
- Slot-2 unlock trigger ambiguity: "operation completed" (`upgrades-synergies.md`) vs "final-battle reward" (`campaign-operations.md`) — differ if the final battle is lost.
- Veteran −1 supply income (`campaign-operations.md`) has no override mechanism in `garage-supply.md`.

---

## Game Design Issues

### 🔴 Blocking

- **D-1 — Determinism pillar factually contradicted.** `game-concept.md` Pillar 1: *"the only randomness is a gated D6 crit table."* GDDs contain six RNG sources: D6 crit, minefield trigger, fire spread, HE ignition, **crew-injury D3**, **retreat-survival D3**. Worst case: a Veteran Ace kept alive a whole campaign can be lost to a die roll — exactly what the pillar forbids. *Source-inherent.* Creative-director call: rewrite the pillar to "no hit-roll RNG" + justify consequence-RNG, OR replace the D3 rolls with deterministic outcomes.
- **D-2 — Hunter + Sniper = guaranteed 2-turn kill, no stated counter.** `upgrades-synergies.md` synergy matrix documents it verbatim as "Deterministic 2-turn kill on any tank." Source-inherent feature; counterplay unspecified. See also S-8 (may be mechanically broken).
- **D-3 — Fortress Heavy + Coolheadedness** documented as *"closes the only reliable counter to a stationary Heavy"* (front armor 17–20, suppression-proof, allies free Reaction AP) with no surviving counter named. Non-interactive state on a compact map.
- **D-4 — No declared primary progression loop.** Supply, crew ranks, upgrade slots, and campaign unlocks each call themselves "primary/core" in their own intro. Player needs one answer to "what am I building toward."

### ⚠️ Warnings

- ~6 active decision-systems per turn — validate against Readability in MVP playtest.
- Light 3-AP flanking strength — watch win-rate.
- Annihilation-mode trophy-bonus incompatibility (30-second edit).
- Winning→supply→upgrades positive feedback unmitigated — watchpoint.
- **2-tank death spiral** likely unrecoverable in Op2+ — validate; consider Safety Net granting supply at 0.
- Crew-rank economy has no sink — watchpoint.
- Power valley at Op3 final battle; random enemy Slot 2 should be class-weighted.
- Veteran + Safe-path supply viability unstated.
- Minefield doubly violates Readability + Determinism — justify the exception.
- **Commander Ace "Intuition" partly dismantles the Unique Hook** (reveals enemy movement vectors — the hidden-intention layer the hook is built on). Creative-director flag.
- Chess (perfect info) vs poker (hidden ammo) dual identity unstated in game-concept.

---

## Cross-System Scenario Issues

Scenarios walked: ammo-detonation chain · end-of-turn ordering · multi-ambusher Reaction Fire · status stacking · trophy/overkill/retreat · synergy execution.

### 🔴 Blockers

- **S-1 — Crew death on ammo detonation:** "crew Killed" (`combat-system.md` §3.2) vs D3 roll (`crew-system.md`). Mutually exclusive for the same event. (Ties to D-1.)
- **S-2 — Chained-detonation final HP undefined** → capture-eligibility check (`hp==0`) may misfire on a hex that should be empty.
- **S-3 — KotH "hold" undefined for Disabled tanks.** A tank that burns to death on the objective on the winning turn: win or lose? Two defensible reads.
- **S-4 — Turn-limit + equal KotH hold = no tiebreaker/draw state.** Game end unresolvable.
- **S-5 — Later ambusher vs already-Disabled target:** turn-structure says "excess discarded"; combat-system says any shot is a finishing shot → Destroyed. Contradiction; affects wreckage type & trophy.
- **S-6 — Non-overkill sub-zero HP never normalized to 0** → Disabled HP field undefined; capture system may not see the tank.
- **S-7 — Retreat + enemy in deployment zone:** `turn-structure.md` grants capture; `garage-supply.md` §23 prohibits all capture on retreat. Direct contradiction.
- **S-8 — Hunter result selection vs active crit modifiers undefined.** "Pick Fire" (4) while target burning (+2) → 6 = Detonation. The flagship D-2 combo may not produce the intended result.
- **S-9 / S-10 — Tactician** (Commander Veteran): second-vs-early activation undefined (the GDD itself flags this as an open question); activating an Ambush-state tank → possible Phase-2 turn AND Phase-3 Reaction Fire (two turns/round).

### ⚠️ Warnings

- 6-tank chain detonation: no animation budget; ally self-wipe races Game-Over vs victory check.
- Observer Position + Fortress aura → uncapped Reaction shots (cost covered by aura).
- Dreadnought multi-kill → no per-turn cap (−2 AP to all enemies).
- Fire-spread threshold: `turn-structure.md` says "TBD in combat-system" but value lives in `terrain.md`. Ownership conflict; implementor lookup fails.
- Improved Bastion ally-armor aura has no slot in the `effective_armor` formula — silently ignored or needs undocumented extension.

### ℹ️ Info

- Chain-detonation equidistant tiebreak unspecified (animation order).
- KotH hold-turn counter increment timing vs fire-tick Disabled transition.
- Stunned has no initiative penalty unlike Suppression/Disoriented — undocumented asymmetry.
- SPG minimum-range open question duplicated in `tank-classes.md` and `combat-system.md`.
- Annihilation formula triggers on HP=0 (Disabled); `campaign-operations.md` implies HP=−1 (Destroyed) required.

---

## GDDs Flagged for Revision

| GDD | Key reasons | Priority |
|-----|-------------|----------|
| `combat-system.md` | C-1, C-4, C-5, C-11, S-1, S-5, S-6, S-8 | Blocking |
| `tank-classes.md` | C-1, C-2, Bastion timing, C-11 | Blocking |
| `turn-structure.md` | C-2, C-10, S-3, S-4, S-5, S-7, S-9/10 | Blocking |
| `terrain.md` | C-3, C-7, C-10, minefield pillar | Blocking |
| `garage-supply.md` | C-8, C-9, S-7, death-spiral | Blocking |
| `initiative.md` | C-6 (Track Upgrade orphan) | Blocking |
| `game-concept.md` | D-1 pillar text, D-4 primary loop, chess/poker | Blocking |
| `upgrades-synergies.md` | D-2, D-3, S-8, "Charge" mislabel, Slot-2 ambiguity | Blocking (design) |
| `crew-system.md` | D-1 (D3), S-1, S-9/10, no-sink, Intuition vs hook | Blocking (design) |
| `campaign-operations.md` | Veteran income override, Slot-2 trigger, power valley | Warning |
| `ai-system.md` | reciprocal Crew dependency | Warning |
| `systems-index.md` | Crew dependency map incomplete | Warning |

---

## Verdict: 🔴 FAIL

Hard contradictions (overkill formula, Medium AP, ditch duration, pen/HP ranges, retreat-capture) and undefined cross-system behaviors (KotH hold, chain-detonation HP, Tactician activation) must be resolved before `/create-architecture` — architecture would otherwise inherit divergent rules. Four design-level issues (D-1…D-4) need creative-director decisions; three are source-inherent.

The majority of blockers are authoring drift — single-source-of-truth fixes where one GDD already holds the source-faithful value. Most resolve in a focused per-GDD `/design-review` pass or a batched correction.

### Required before re-running / before architecture

1. Pick the authoritative value for each C-# contradiction (default to the source-faithful GDD noted above) and propagate.
2. Resolve undefined-behavior scenarios S-1…S-10 by adding explicit rules (KotH-hold definition, chain-detonation HP normalization, Tactician activation semantics, retreat-capture single rule).
3. Creative-director decision on D-1 (pillar text vs RNG), D-2/D-3 (degenerate combos), D-4 (primary loop).
4. Re-run `/review-all-gdds` (or `/consistency-check`) after corrections.

---

## Resolution Log — 2026-05-30 (same session)

### Consistency blockers (C-1…C-11) — RESOLVED
All 11 fixed using the source-faithful value as canonical, propagated to both sides:
C-1 overkill = `excess_damage ≥ threshold` (tank-classes corrected). C-2 Medium AP = 2 (turn-structure corrected). C-3 ditch = 2 turns (terrain defers to combat). C-4 pen range 4–14, C-5 HP range 0–8 (combat corrected). C-6 Track Upgrade kept, stale cross-ref fixed + open question logged. C-7 Bastion = class passive (terrain corrected). C-8 fire surcharge now flat (garage-supply formula matches its example = 10). C-9 repair costs owned by garage-supply (combat defers). C-10 Terrain reverse-dep added to turn-structure. C-11 Suppression canonical wording in both files; combat's contradicting open question deleted. Bundled: Bastion activation timing (end-of-turn model).

### Scenario blockers (S-1…S-10) — RESOLVED
Explicit rules added: S-1 ammo detonation kills crew instantly, no D3 (crew-system exception). S-2 chained detonation = full detonation, HP −1 (combat). S-3 only Active (HP>0) tanks hold objectives (turn-structure). S-4 turn-limit progress tiebreaker; dead tie → player loss **[OPEN QUESTION logged]**. S-5 Reaction Fire vs Disabled = finishing shot; removed-target ambusher doesn't fire (turn-structure + combat). S-6 sub-zero HP normalizes to 0 (combat). S-7 retreat deployment-zone capture exception (garage-supply matches turn-structure). S-8 Hunter overrides roll AND modifiers (upgrades + combat). S-9/S-10 Tactician = early (not additional) activation; can't target acted/ambushing tanks **[OPEN QUESTION logged]** (crew-system + turn-structure).

### Still open — require creative-director decision (D-1…D-4)
- **D-1** Determinism pillar text vs the remaining RNG sources (D6 crit, minefield, fire spread, HE ignition, crew-injury D3, retreat D3). Pillar wording in `game-concept.md` still reads "only randomness is D6 crit" — factually wrong.
- **D-2** Hunter + Sniper guaranteed 2-turn kill — counterplay still unspecified (now mechanically consistent, but balance unresolved).
- **D-3** Fortress Heavy + Coolheadedness — no surviving counter named.
- **D-4** No declared primary progression loop.

Plus the two flagged open questions (S-4 dead-tie rule, S-9 Tactician interpretation) await confirmation.

### Status after this session
- systems-index: MVP-core (turn-structure, combat, tank-classes, terrain, initiative) + garage-supply → **In Review** (all C/S blockers cleared).
- `upgrades-synergies`, `crew-system` remain **Needs Revision** (hold D-1/D-2/D-3).
- `game-concept` holds D-1/D-4 (not a row in the index).
- Verdict remains **FAIL** until D-1…D-4 are decided and a re-review confirms.

---

## Re-Review — 2026-05-30 (same session)

All C-, S-, and D- blockers verified resolved across both sides of each conflict. **Verdict moved FAIL → CONCERNS → (after polish) clean CONCERNS.**

### D-1…D-4 decisions applied
- **D-1**: Pillar 1 reframed to "no hit-roll RNG; gated consequence rolls allowed." Crew injury and retreat survival are now DETERMINISTIC (field control + cause / deployment zone) — no D3. Resolved the undefined "Supply unit" warning.
- **D-2**: Hunter cannot select the Ammo Detonation crit row (rows 1–5 only); the kill must be earned. "Guaranteed 2-turn kill on any tank" narratives revised to "sets up a kill."
- **D-3**: Fortress Heavy + Coolheadedness now lists four concrete surviving counters (objective clock, roof/rear arc, HE area denial, map-tempo cost).
- **D-4**: CREW declared the single primary progression loop; supply/upgrades/campaign reframed as support.

### New findings surfaced by remediation — all fixed (polish pass)
- **N-1** Initiative tiebreak ordering was `Light > SPG > Medium > Heavy` (wrong vs base values) → corrected to **Light > Medium > SPG > Heavy** (4 occurrences).
- **N-2** Slot 2+ loss scope aligned: a tank burned 2+ turns loses Slot 2/3 even if it survives (garage-supply is owner; upgrades-synergies now matches).
- **N-3** Added the missing reverse dependency (Combat reads ditch `stuck_turns` from Terrain) to terrain.md.
- **N-5** Crew rule softened: VICTORY recovers crew (wounded) regardless of wreck location; wreck-in-zone now matters only on RETREAT. Defeat still kills. Explicit edge case added.
- **N-4** Track-Upgrade split pointer remains a logged open question (low priority).

### Status
- systems-index: all 10 systems now **In Review** (no Needs Revision remaining).
- **No blocking issues remain.** Architecture (`/create-architecture`) is unblocked.

### Open items carried forward (non-blocking)
- **2 open questions** for confirmation: S-4 turn-limit dead-tie rule (currently: tie → player loss); S-9 Tactician (currently: early-not-additional activation).
- **9 design watchpoints** for playtest / creative-director (not paper-design blockers): cognitive load (~6 systems/turn), Light 3-AP flanking, 2-tank death-spiral recoverability, crew-rank sink, Op3 power valley, Veteran+Safe-path viability, minefield Readability exception, Commander Ace Intuition vs the hidden-intention hook, chess-vs-poker identity.

### Final verdict: **CONCERNS (no blockers)** — cleared for architecture; watchpoints to validate in prototype/vertical-slice.
