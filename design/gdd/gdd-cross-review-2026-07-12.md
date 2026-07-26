# Cross-GDD Review Report — 2026-07-12

**GDDs Reviewed:** 9 system GDDs + game-concept.md + systems-index.md
**Systems Covered:** Turn Structure, Combat, Tank Classes, Terrain, Campaign & Operations, Garage & Supply, Crew, Upgrades & Synergies, AI
**Pillars source:** game-concept.md (no separate game-pillars.md)
**Verdict:** **FAIL** — 1 blocking consistency issue (C-RF1). All other findings are Warning/Info.

## Scope

Since the 2026-07-03 review (verdict CONCERNS, all blockers resolved), the only
changes are this session's mechanical/timing work:

- 1-shot-per-activation cap (`max_shots_per_turn = 1`) + **Autoloader** upgrade (+1)
- HE reframed as a **squad-combo** control shell (control→kill across two tanks)
- 4-ammo roster (AP / HEAT / HE / APFSDS)
- Ambush / Reaction-Fire rework → **interrupt** model (fires the instant an enemy
  crosses the locked axis; the mover continues after taking the hit; one-round
  commitment). Unified 2026-07-12 as the single reaction-fire model.

The 2026-07-03 D1/D2/D4 resolutions and general architecture are **not**
re-litigated. Every finding below is either newly introduced by the above
changes or a holistic issue visible only across all 9 GDDs.

**Root cause of all consistency findings:** the interrupt/held-shot rework was
applied to `turn-structure.md` rules 8–13 but not swept through the rest of that
doc or its dependents (crew-system, combat-system, upgrades-synergies, ai-system).

---

## Consistency Issues

### Blocking

**🔴 C-RF1 — "Reaction AP" is internally contradictory and 5 systems depend on it.**
`turn-structure.md` still gates the reaction on `reaction_ap >= 1`:
- Formula block (`### Reaction Fire Trigger Condition`, ~L202)
- AP Accounting (~L195)
- State table, Ambush row (~L127)
- Ambush State Detail (~L143)
- Edge case "Ambush with 0 remaining AP" (~L312)

…but the rewritten interrupt rules 8–13 describe the reaction as *only* the 0-AP
held shot fired at the crossing hex — no AP gate — which matches the prototype
(ambush costs 0 AP; `ResolveAmbushReaction` neither checks nor spends AP). So
canon contradicts itself (rules vs formula/accounting), and the concept is
load-bearing elsewhere:
- `crew-system.md:149` Veteran Brotherhood — "Reaction Fire costs 1 AP less"
- `upgrades-synergies.md:90` Fortress — "without spending their own Reaction AP"
- `combat-system.md:266,588` push-defense — "Reaction AP → +1 effective target weight"
- `ai-system.md:211,369` — information-asymmetry ("AI cannot see Reaction AP status")

**Resolution needed (design ruling):** does the interrupt/held-shot reaction
still require Reaction AP ≥ 1, or does the held shot alone define it? Then
reconcile turn-structure.md internally and update the four dependent systems.
Architecture must not begin until the reaction economy is single-valued.

### Warnings

**⚠️ C-RF2 — "Phase 1a" survives as a discrete scheduled boundary-phase.**
Contradicts the interrupt rewrite (rules 8–13 = no boundary). Occurrences:
`turn-structure.md` state table (L127 "End of Phase 1a"), Ambush detail
(L141 "free turret rotation during Phase 1a"), Fire Axis Definition (L218),
edge cases (L312/313), AC (L376); `crew-system.md` L215/220/242/443. Mostly
terminology; reconcile to "interrupt at crossing / expiry at end of opposing phase."

**⚠️ C-RF3 — Tactician "Overwatch Redirect" premise is obsoleted.**
`turn-structure.md:147` + `crew-system.md` (owner): the ability re-triggers an
ally's reaction "immediately rather than waiting for the scheduled Phase 1a
check" — but interrupt reactions already fire immediately at the crossing, so
there is nothing to accelerate. Needs a new identity (e.g., re-arm a spent/expired
ambush, extend an ally's axis, or grant a bonus reaction). Veteran-tier (Alpha);
folds into the already-deferred skills rework.

**⚠️ C-RF4 — "Escaped Reaction Fire" semantics under drive-through.**
Driver Veteran unlock = "escaped Reaction Fire 2 times" (`crew-system.md:86,254,382`).
Under the new drive-through model a tank does not "escape" by crossing — it takes
the hit and continues. Redefine the unlock condition (survived a reaction? crossed
a covered axis and lived?).

---

## Game-Design Holism

### Warnings

**⚠️ 3c — APFSDS is near-strictly-better than AP per shot.**
`combat-system.md` §3.1 Step 2 / §3.4: APFSDS never ricochets (dead-stop, no
glance penalty), gates +1 rank deeper than AP on every face, deals the same base
damage as AP, and passes through to a second tank. AP retains only the
corner-bounce ricochet trick and carry count (5 vs 2). For any direct penetration
attempt, a rational player prefers APFSDS. Intended scarcity-balance, but AP is
effectively the utility/backup shell rather than a coequal loadout-poker option.
Recommend a trade-off beyond scarcity, or document as accepted.

**⚠️ 3c — Autoloader dominates the Signature slot and collapses HE's squad identity.**
`upgrades-synergies.md` Autoloader is the only *persistent every-turn* Signature
(+1 shot for the rest of the campaign) vs five once/battle rivals — categorically
stronger over a multi-turn battle. It also lets one tank solo the HE control→kill
combo that `combat-system.md` §3.4 deliberately built to require squad coordination
("with the Autoloader's second shot it can do both"). Finish the deferred
placement decision with an explicit power comparison against the other five
Signatures.

**⚠️ 3d — Shot cap breaks §3.10's ammo-detonation-safety rationale.**
Total carry = AP5 + HE3 + HEAT2 + APFSDS2 = 12 rounds; battles cap at 6–8 rounds;
`max_shots_per_turn = 1` → a non-Autoloader tank fires ≤8 shots per battle. 8 < 12,
so it cannot reach `rack_empty` by ordinary firing — invalidating §3.10's "spend
down your rack to go detonation-safe" tactical claim (reachable only by Autoloader
tanks). Reconcile: raise turn limits, lower total carry, or narrow the claim.

**⚠️ 3e — AI cannot execute or defend the HE squad-combo.**
`ai-system.md` Attack Score has no component for "apply HE control this turn, ally
finishes next," and no defensive "this ally was HE-marked, retreat it" logic. Not
cheating (Determinism/Readability pillar is about no hidden dice, not matched
skill), but a genuine capability asymmetry. Add HE-combo scoring (attacker) +
marked-ally survival penalty (defender) at Commander/Veteran, or document that
counterplay is intentionally left to positioning.

**⚠️ 3b — Attention-budget load + new HE cross-tank sequencing.**
A single activation now juggles ≥8 concurrently-relevant systems (AP, Max-Move
cap, shot cap, 4 ammo types with distinct rules, ambush declaration, 5 status
effects, per-face Breach, two terrain modifier paths) — and the HE squad-combo
adds a cross-tank ordering layer with no HUD scaffolding specced. Recommend
`design/ux/hud.md` coverage for shot-cap-remaining and HE-combo target marking
before Vertical Slice.

### Info

**ℹ️ 3d — Flat ammo restock cost ignores per-type scarcity.**
`garage-supply.md` `ammo_restock_cost` (1 per 2 rounds) doesn't distinguish
abundant AP (carry 5) from the scarce+stronger APFSDS/HEAT (carry 2). Minor tuning
pass alongside the 3c APFSDS finding.

**ℹ️ 3g — Stale RPS prose vs HEAT.**
`tank-classes.md` and `ai-system.md` state (unqualified) that a Light cannot crack
a Heavy without a pre-breach. Light HEAT vs Heavy rear = (1+1)+1−3 = 0 → penetrates,
no breach needed. Add a one-line caveat in both RPS write-ups
("…by AP; HEAT/APFSDS reopen the rear angle, see combat-system.md §3.1").

### Clean

- **3a Progression loop competition** — Crew is the sole declared PRIMARY loop;
  Upgrades/Garage/Campaign self-describe as SUPPORT. Signature-slot stagger (7
  battles) avoids the Crew Brotherhood 5-battle collision. No new competition.
- **3f Pillar alignment** — no new anti-pillar violations; Depth-Without-Complexity
  under continued (pre-accepted) pressure from the ammo-type exception list.
- **3g Player-fantasy coherence (core)** — consistent identity across systems.

---

## GDDs Flagged for Revision

| GDD | Reason | Type | Priority |
|-----|--------|------|----------|
| turn-structure.md | C-RF1 Reaction AP contradiction (root); C-RF2 Phase-1a language; C-RF3 Overwatch premise; 3d shot-cap-vs-carry rationale; 3b attention/HUD | Consistency + Design | **Blocking** |
| crew-system.md | C-RF1 Veteran Brotherhood; C-RF3 Overwatch Redirect; C-RF4 escaped-RF unlock | Consistency | Warning |
| combat-system.md | C-RF1 push Reaction-AP; 3c APFSDS balance; 3d §3.10 rationale; 3g RPS prose; 3b HE-combo HUD | Consistency + Design | Warning |
| upgrades-synergies.md | C-RF1 Fortress; 3c Autoloader dominance | Consistency + Design | Warning |
| ai-system.md | C-RF1 Reaction-AP asymmetry; 3e HE-combo scoring; 3g RPS prose | Consistency + Design | Warning |
| tank-classes.md | 3g RPS prose (HEAT reopens Light→Heavy-rear) | Design | Info |

Per the user's ruling this pass, only **turn-structure.md** is marked
`Needs Revision` in the systems index (root of the blocker); the rest remain
`In Review` and are tracked by this report until C-RF1 is resolved.

---

## Required Actions Before Re-Running

1. **Resolve C-RF1 (blocking):** rule whether the interrupt/held-shot reaction
   costs/needs Reaction AP. Reconcile turn-structure.md (rules ↔ formula ↔ AP
   Accounting ↔ state table) and update crew-system, upgrades-synergies,
   combat-system, ai-system to match.
2. Sweep C-RF2 "Phase 1a" terminology; redefine C-RF4 "escaped Reaction Fire";
   flag C-RF3 Overwatch Redirect for the skills rework.
3. Address design warnings (3c APFSDS, 3c Autoloader, 3d detonation-safety,
   3e AI HE-combo) or document them as accepted.
4. Re-run `/review-all-gdds` to confirm FAIL → PASS/CONCERNS.

---

## Resolution Addendum — 2026-07-12 (same day)

**C-RF1 RESOLVED — verdict FAIL → CONCERNS.** User ruling: **remove Reaction AP
entirely** — the interrupt reaction is defined solely by the held shot (0 AP,
no AP gate), which also makes canon match the already-shipped prototype.

Edits applied:
- **turn-structure.md** — deleted the "Reaction AP on Ambush" block; removed
  `reaction_ap` from the trigger formula + variable table; state table, Turn-End
  Options, Ambush State Detail, Action Cost row, the 0-AP edge case, and two ACs
  reworded to "held shot is the only cost, no AP." Swept most C-RF2 "Phase 1a
  boundary" wording in the same passes (the "Phase 1a" *label* is kept, now
  framed as the interrupt).
- **crew-system.md** — Veteran Brotherhood "Reaction Fire −1 AP" → **+1 Reaction
  Fire range** (provisional); Formulas example + AC updated.
- **upgrades-synergies.md** — Fortress "allies react without spending Reaction AP"
  → **allies may hold an ambush without giving up their turn's shot** (provisional);
  synergy example + AC updated.
- **combat-system.md** — push-defense "Reaction AP → +1 weight" re-keyed to
  **Ambush stance** (dug-in); `push_chain_reaction_ap_cost` knob marked VOID.
- **ai-system.md** — fog-of-war "cannot see Reaction AP" → "cannot see ambush
  posture / held-shot status" (3 spots).

**Still open (advisory, not blocking):** C-RF2 residual "Phase 1a" label;
C-RF3 Overwatch Redirect premise (→ skills rework); C-RF4 "escaped Reaction Fire"
unlock; design warnings 3c (APFSDS balance, Autoloader dominance), 3d
(detonation-safety rationale), 3e (AI HE-combo), 3b (HUD scaffolding); info 3d/3g.
The two provisional re-homes (Veteran Brotherhood range, Fortress shot-refund)
need a balance/playtest confirmation.
