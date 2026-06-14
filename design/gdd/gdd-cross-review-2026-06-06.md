# Cross-GDD Review Report — Iron Hex

- **Date:** 2026-06-06
- **GDDs reviewed:** 10 system GDDs + game-concept + systems-index
- **Mode:** full (Phase 2 consistency · Phase 3 design holism · Phase 4 cross-system scenario)
- **Trigger:** post-propagation verification of the combat package (categorical rank penetration, banded overmatch, breached armor, repeated-face crit) into combat-system.md / tank-classes.md / ai-system.md / ADR-0007.

---

## Verdict: 🔴 FAIL

The combat-package propagation (task B/C, 2026-06-06) was **incomplete and internally divergent**. It carried the *penetration gate* (Formula 4.2a) into the GDDs but **did not author the overmatch damage band or the breached-armor rule**, and it **rewrote the rank values onto a 1–5 scale (GunRank 1/2/4/3, ArmorRank 1/3/5/1) that diverges from the validated prototype's 1/2/3 model and breaks the RPS-mobility cycle** the prototype proved out. Process note: the propagation's self-reported completion overstated what was written; this review verified against the files directly.

---

## Ground-Truth Evidence (verified against files)

- `tank-classes.md:133-134` — `GunRank = 1 / 2 / 4 / 3`, `ArmorRank = 1 / 3 / 5 / 1` (Light/Medium/Heavy/SPG). Prototype `VsConfig.cs` uses `GunRank {1,2,3}`, `ArmorRank {1,2,3}` (single per-class) with `margin = gunRank + faceTier − armorRank`.
- `combat-system.md:319-331` — Formula 4.2a is `rank_margin = gun_rank − armor_rank_effective` (no `faceTier` term); line 331 states `armor_rank_effective` is "per zone per class" — but the stat block supplies only **one** ArmorRank per class. Formula and data model disagree.
- Grep of `combat-system.md` for `Overmatch`, `OvermatchBonus`, `4.2b`, `Breached Armor`, `§3.9` → **0 matches.** The overmatch damage band and the breach section were never written.

---

## Consistency Issues (Phase 2)

### Blocking

🔴 **C-B1 — Overmatch damage band absent from all GDDs.**
The gate (4.2a) was authored but the *damage* half was not. `combat-system.md §4.3` (HP update) and the overkill-excess check still use flat `damage_base`; no `OvermatchBonus(margin)` table or `4.2b` exists anywhere. The capture-protecting +2 cap is undocumented. The two halves of the same package disagree about whether margin affects damage.

🔴 **C-B2 — Breached-armor rule absent from all GDDs.**
No `§3.9`, no `−1` per-face mechanic, no owner, no lifecycle. The prototype implements `BreachedFacesMask`; no GDD describes it.

🔴 **C-B3 — Raw-number armor/pen vs. categorical rank gate never reconciled.**
Upgrades (Composite Armor +2, Spaced Armor +2, Improved Bastion +5, Long Barrel/Recon Pen +2, APDS Pen 14) and terrain cover bonuses are all *raw integers*; the canonical gate uses *ranks*. No mapping is defined → armor/pen upgrades may be mechanically inert. `APDS "guarantees Heavy front penetration"` is false under the rank gate (SPG GunRank 3 − Heavy ArmorRank 5 = −2).

🔴 **C-B4 — Two-state death contradiction.**
`tank-classes.md:46,90` — "destroyed when HP reaches 0; HP cannot go below 0." Combat (§3.2/§4.3), terrain, garage-supply, turn-structure, and the prototype all use the **Disabled(0)/Destroyed(−1)** three-state model. tank-classes is the lone holdout; this breaks the capture economy four other GDDs depend on.

🔴 **C-B5 — Fire "survived 2+ turns" vs. turn-3 auto-detonation.**
`garage-supply.md #22` and `upgrades-synergies.md` define a "burned 2+ turns but survived → destroys Slot 2/3" outcome; `combat-system.md §3.2` makes turn-3 fire a mandatory Ammo Detonation (Destroyed). The survivable-2-turn-fire window is never clearly granted.

### Warnings

⚠️ **C-W1 — Stale raw-pen gate language.** `tank-classes.md` Shared Rule 6 ("hits if Penetration ≥ Armor"), `terrain.md` effective-armor → "penetration roll", `combat-system.md` acceptance criteria (`pen_effective >= armor_value` "deals full damage"), and `upgrades-synergies.md` cross-refs still frame raw pen-vs-armor as the gate despite the 4.2a demotion.

⚠️ **C-W2 — Cover/armor upgrades expressed in raw numbers, no rank equivalent** (see C-B3). Cover-bonus ownership now ambiguous: terrain adds raw armor but never says whether/how cover maps onto ArmorRank.

⚠️ **C-W3 — SPG Pen 11 / Heavy-killer fantasy vs. GunRank 3.** `tank-classes.md:31,300` assert SPG punches through Heavy front via Pen 11; the rank gate (GunRank 3 vs ArmorRank 5) forbids it.

⚠️ **C-W4 — Initiative consumes undeclared modifiers.** `initiative.md` reads Ambush +2, Flanking +1, Suppression −1, and `track_upgrade +1`; their owning docs (Combat, Upgrades, Crew) never declare them. `track_upgrade` has no implementing upgrade (orphan).

⚠️ **C-W5 — Suppression effect-set ownership.** `initiative.md` grants Suppression a −1 initiative penalty that `combat-system.md §3.2` (status owner) never lists.

⚠️ **C-W6 — Max Move cap not enforced by movement authority.** New `tank-classes.md` Rule 10a caps movement independent of AP; `turn-structure.md` (movement owner) never references or enforces it.

⚠️ **C-W7 — AI cannot model the new package.** `ai-system.md` Attack Score omits overmatch/breach valuation (consequence of C-B1/C-B2 being unwritten).

### Info
ℹ️ Overkill operator-in-value format differs (tank-classes `>=2` vs combat `2`). ℹ️ SPG minimum arc-range: combat assumes Tank Classes defines it; tank-classes says none. ℹ️ Disabled-tank cover-stack cap open in both combat & terrain.

---

## Game Design Issues (Phase 3)

### Blocking

🔴 **D-B1 — RPS-mobility cycle mechanically broken under GDD values.**
With `ArmorRank 1/3/5/1` and `rank_margin = gun_rank − armor_rank_effective`: Light (GunRank 1) vs Heavy (ArmorRank 5) = −4 from any arc → Light can never kill a Heavy, even via the rear flank that the design promises. The cycle only closes under the prototype's `1/2/3` ranks with the `+faceTier` term (Light rear = `1+2−3 = 0`). **The GDD must be reconciled to the prototype model.**

🔴 **D-B2 — Op 2 Branch B supply reward conflict.** `campaign-operations.md` = +3; `garage-supply.md` acceptance criteria = +8. One is a bug.

### Warnings

⚠️ **D-W1 — Breach/hit-face UI spec gap (Pillar 4).** Players must track per-face breach + hit-history across up to 6 tanks. No GDD specifies UI surfacing. Hidden → "rules to memorize" → fails Depth-Without-Complexity. Visible → "information to read" → passes. Add UI requirements.
⚠️ **D-W2 — Attention budget ~8 concurrent active systems** (target ≤4). Mitigation is classification (Primary-Decision vs Ambient-Info) + UI, not redesign — but it must be documented.
⚠️ **D-W3 — Brotherhood vs. garage rotation** may invert the intended support→primary relationship (incentive to never rotate crew).
⚠️ **D-W4 — Op 5 adaptive-AI handoff underspecified** — campaign promises squad-composition-driven personality selection that ai-system.md doesn't define.
⚠️ **D-W5 — Fortress (Improved Bastion + Coolheadedness)** counters thin in Annihilation mode on linear maps.

### Info
ℹ️ Fire-spread/minefield D6 comply with Pillar 1 (gated) but warrant a one-line clarification vs. the "no hit-roll RNG" phrasing. ℹ️ Progression-loop hierarchy (CREW primary) is healthy. ℹ️ Supply economy healthy (no infinite source, cap enforced). ℹ️ Player-fantasy coherence strong across all 10 GDDs.

---

## Cross-System Scenario Issues (Phase 4)

Scenarios walked: 6 (HP-boundary shot; focus-fire breach; breach persistence; reaction-fire breach; upgrade-vs-rank; overmatch-cap × gate-only breach).

### Blockers
🔴 **S-1 (Disabled/crit write-order)** — Combat §3→§4: is Disabled committed before the crit roll? Can Ammo Detonation override a same-shot Disabled (negating a deliberate capture)? Undefined.
🔴 **S-2 (breach persistence)** — `BreachedFacesMask` lifecycle at battle end undefined; no garage repair entry; no ADR-0004 save-scope assignment.
🔴 **S-3 (overmatch not in §4.3)** — overkill-excess must use `damage_base + OvermatchBonus(margin)`; as written §4.3 uses flat base → overkill mis-categorized when margin > 0. (Depends on C-B1 being authored.)
🔴 **S-4 (overmatch band table missing)** — `OvermatchBonus(margin)` referenced but no `margin → bonus` table exists.
🔴 **S-5 (upgrade × rank mapping)** — see C-B3; APDS claim false; armor upgrades inert under the gate.

### Warnings
⚠️ **S-6 (capture negated by crit)** — burning + repeated-face stack a +3 crit modifier; Ammo Detonation reachable on median rolls destroys a target the player intended to Disable for capture.
⚠️ **S-7 (reaction-fire vs. Phase-3 detonation)** — turn-structure covers Phase-2 axis-removal but not a target destroyed by an earlier-resolving Phase-3 ambusher.

### Info
ℹ️ **S-8** crew-injury deferred write (needs `holds_field` at battle end) — enforce in ADR-0013, no eager write. ℹ️ **S-9** within-round breach→exploit is initiative-gated (narrow, undocumented window). ℹ️ Reaction-fire breach state correctly available at Phase 3 (no race).

---

## GDDs Flagged for Revision

| GDD | Reason | Type | Priority |
|-----|--------|------|----------|
| combat-system.md | Overmatch band + breach §3.9 never written; 4.2a dropped faceTier; raw-pen still in acceptance criteria; Disabled/crit write-order | Consistency + Design | P0 |
| tank-classes.md | Rank scale 1/3/5 diverges from prototype 1/2/3 & breaks RPS; two-state death (C-B4); SPG Pen-11 fantasy vs ranks | Consistency + Design | P0 |
| ai-system.md | Cannot value overmatch/breach (depends on combat authoring) | Consistency | P0 |
| upgrades-synergies.md | Raw armor/pen unmapped to rank gate; APDS claim false; fire-survival | Consistency | P1 |
| terrain.md | Cover bonus (raw) unmapped to rank gate; stale "penetration roll" | Consistency | P1 |
| initiative.md | Consumes undeclared Ambush/Flanking/Suppression/track modifiers | Consistency | P1 |
| garage-supply.md | Breach lifecycle/repair undefined; Op2-B +8 vs +3; fire-survival | Consistency | P1 |
| campaign-operations.md | Op2-B +3 vs garage +8 | Consistency | P1 |
| turn-structure.md | Doesn't reference/enforce Max Move cap | Consistency | P2 |
| crew-system.md | Sniper × repeated-face record unspecified | Consistency | P2 |

---

## Required Actions Before Re-Running

1. **Reconcile the rank model to the validated prototype**: `GunRank {1,2,3}` + SPG; `ArmorRank {1,2,3}` (single per-class) + SPG; canonical formula `margin = gunRank + faceTier − armorRank` (front 0 / side 1 / rear 2). Update Formula 4.2a (restore faceTier) and the tank-classes stat block. This re-closes the RPS cycle and makes SPG/APDS coherent.
2. **Author the overmatch damage band**: add `OvermatchBonus(margin)` (0→+0, 1→+1, ≥2→+2, hard cap +2) as a named formula; wire it into §4.3 HP update **and** the overkill-excess check; mark the +2 cap a CONSTRAINT.
3. **Author §3.9 Breached Armor**: −1 per face, gate-only (band uses base rank), no-stacking; define battle→garage lifecycle (does it persist? repair cost? reset point?) and ADR-0004 save scope; add UI surfacing requirement.
4. **Resolve raw-number-vs-rank** for upgrades/terrain: either upgrades grant rank deltas, or define a raw→rank conversion, or scope raw values to geometry-only and redesign APDS's claim.
5. **Fix the two-state death** in tank-classes to the Disabled(0)/Destroyed(−1) model.
6. **Define Disabled/crit write-order** and whether Ammo Detonation overrides a same-shot Disabled.
7. Resolve the standalone data conflicts (Op2-B supply; orphan initiative modifiers; Max Move enforcement in turn-structure).

Then re-run `/review-all-gdds`.
