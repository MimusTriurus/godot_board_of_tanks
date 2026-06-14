# Cross-GDD Review Report (Re-run) — Iron Hex

- **Date:** 2026-06-06 (second run, post-reconciliation)
- **GDDs reviewed:** 10 system GDDs + game-concept + systems-index
- **Mode:** full (consistency · design holism · cross-system scenario)
- **Trigger:** verification re-run after the combat-model reconciliation that resolved the prior FAIL (see `gdd-cross-review-2026-06-06.md`).

---

## Verdict: 🟡 CONCERNS

The reconciliation **succeeded**. All seven documented root causes of the prior FAIL are confirmed resolved across all 10 GDDs by three independent passes. One new contradiction (B-1, base Bastion gate-delta) and one residual (W-1, tank-classes HP clamp) were surfaced and **fixed during this run**. No blocking issues remain. Several advisory CONCERNS remain for playtest / a documentation pass; none block architecture.

---

## Prior FAIL root causes — confirmed RESOLVED

| Prior blocker | Status | Evidence |
|---|---|---|
| Rank scale diverged (1/3/5 / 1/2/4/3) & RPS broken | ✅ | GunRank 1/2/3/3, ArmorRank 1/2/3/1 consistent (tank-classes :133-135, combat :359-361, terrain :221). RPS closes: Light→Heavy rear `1+2−3=0`; SPG→Heavy front `3+0−3=0`. |
| Formula 4.2a dropped faceTier | ✅ | Restored everywhere (combat :352, :367-370). |
| Overmatch band absent | ✅ | 4.2b authored (combat :376-411), +2 cap CONSTRAINT, wired into §4.3 HP update + §4.4 overkill excess (`damage_applied`). |
| Breached armor absent | ✅ | §3.9 authored: gate-only, no-stack, per-face, UI-surfacing requirement, campaign lifecycle (combat :278-301; garage :61-63). |
| Two-state death (HP can't go below 0) | ✅ | Three-state Disabled(0)/Destroyed(−1) in tank-classes :46/:90-91 (Formulas residual fixed this run — see W-1). |
| Raw-number upgrades unmapped to gate; APDS false claim | ✅ | Upgrades expressed as ±rank deltas; APDS reworded to "+1 effective GunRank + glancing immunity" (upgrades :62-99, :97). |
| Op 2-B supply +8 vs +3 | ✅ | +3 in both campaign-operations :45 and garage-supply :41/:368. |
| Orphan initiative modifiers | ✅ | track_upgrade dropped; Suppression −1 declared in combat §3.2, Ambush +2 in turn-structure, Flanking +1 initiative-owned. |
| Max Move cap not enforced | ✅ | Enforced in turn-structure :48 (independent of AP; Track Damaged −1, min 0). |

---

## Fixed during this run

- 🔴→✅ **B-1 (consistency, new):** `terrain.md` treated the **base Bastion class passive** as a `+1 ArmorRank` gate delta (lines 98/223/226), contradicting `tank-classes.md` (which owns Bastion as `+3 raw geometry` only) and contradicting itself. Corrected: base Bastion is geometry-only; the `+1 ArmorRank` gate delta belongs to the **Improved Bastion upgrade**. The trench alone (gate +1 → Heavy front ArmorRank 4) still delivers the front-immune fortress; only an APDS-SPG (GunRank 4) cracks it at margin 0, and Improved Bastion + trench (→ 5) forces flanking. Geometry corrected to 18 (12+3+3).
- ⚠️→✅ **W-1 (consistency, residual):** `tank-classes.md` Formulas section said "hp_remaining clamped at 0 (cannot go negative)" — corrected to the three-state −1 sentinel, cross-referencing combat §4.3.

---

## Remaining CONCERNS (advisory — do not block architecture)

### Warnings
- ⚠️ **Breach campaign death-spiral (Anti-Grind / Pillar 5 risk).** Breach persists to the campaign save with no repair mechanic (CD-sanctioned; repair hook reserved/deferred). A Heavy whose front face is breached drops to effective ArmorRank 2 for the rest of the campaign, letting Mediums penetrate it frontally (`2+0−2=0`) — permanently degrading the anchor's core identity with no supply escape valve. Mitigations exist (Improved Bastion restores +1; trench; rear-facing). **Recommended before Vertical Slice:** add a reserved breach-repair-cost spec placeholder to garage-supply rule 16 so the deferred hook has something to implement from. (No cost invented here — CD ruled "do not cost repair now.") **Watch in playtest.**
- ⚠️ **Level-design constraint undocumented.** Improved Bastion + trench front-immunity's counterplay depends on map geometry. Add a rule (terrain.md or campaign-operations.md): every map containing a trench must provide at least one viable rear-arc approach or high-ground position within SPG range (≤6 hexes).
- ⚠️ **UI modifier decomposition.** The targeting panel must enumerate ArmorRank delta sources individually (base / trench / Improved Bastion / breach) so players can read the path to counterplay against a stacked front. Currently only the final `armorRank_effective` is specified.

### Info / balance watches (no change now)
- ℹ️ Recon-Light (GunRank 2) vs a breached Medium front = 2-shot threat; monitor for Light+Recon composition dominance if SPG+Medium routinely open breaches.
- ℹ️ SPG + APDS + Sniper + Hunter = highest single-shot side damage (6) + guaranteed Fire; APDS round count (2) is the natural limiter. Track all-SPG composition win rates.
- ℹ️ §3.9 Medium-vs-Heavy-side worked example omits the (correct) overmatch line `2+1−3=0 → +0`; cosmetic.
- ℹ️ Heavy Long Barrel → GunRank 4 has no current target above ArmorRank 3/4 (future-proofing + overmatch only); acknowledged.
- ℹ️ Housekeeping: mark the Suppression×initiative and SPG-minimum-range Open Questions as RESOLVED in tank-classes.md.
- ℹ️ Gunner Ace unlock (all-3-ammo + kill same battle) may be hard under Veteran + Iron Limit; consider relaxing to across-2-battles. Playtest.

---

## GDDs Flagged for Revision

| GDD | Reason | Type | Priority |
|-----|--------|------|----------|
| garage-supply.md | Add reserved breach-repair-cost spec placeholder (death-spiral mitigation) | Design (advisory) | Before Vertical Slice |
| terrain.md / campaign-operations.md | Document trench rear-arc/high-ground map constraint | Design (advisory) | Before Vertical Slice |
| combat-system.md | Targeting-panel ArmorRank modifier decomposition (UI spec) | Readability (advisory) | Before Vertical Slice |

No GDD has a blocking issue. The categorical penetration / overmatch / breach / death-state core is consistent and sound across all documents.

---

## Recommended Next

Architecture is unblocked. Proceed to `/gate-check` (Systems Design / Pre-Production) or resume `/vertical-slice`. Address the three advisory items during the next design pass; carry the two balance watches into playtest.
