# Combat System

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-07-30
> **Last Verified**: 2026-07-30
> **Implements Pillar**: Determinism

## Summary

The Iron Hex combat system resolves every shot through a fully deterministic four-step pipeline — axis alignment check, ricochet evaluation, penetration comparison, and damage/overkill resolution — with **no RNG of any kind**. Outcomes are entirely predictable from geometry, facing, and current HP, rewarding tactical positioning over luck. The only "special" outcome is a deterministic **Ammo Detonation**, which fires when a penetrating shot overkills a target whose ammo rack is non-empty.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Tank Classes, Terrain`
> **Last Reconciled**: 2026-06-17 — AP penetration matrix rework (CD-COMBAT-PENETRATION amend): faceTierBonus front −1 / side 0 / rear +1; front pens only a strictly-higher rank, rear pens one-below (Light cannot crack a Heavy except via a pre-breached rear); AP-only scope. SPG class removed from the game.

---

## Overview

Iron Hex combat is a fully deterministic, hex-grid gunnery system. Each shot travels along one of six fixed hex axes and resolves through four sequential steps: axis alignment check (which armor zone is struck), ricochet evaluation (angle-of-incidence for AP rounds), penetration comparison (projectile pen vs. zone armor value), and damage/overkill resolution (including a deterministic Ammo Detonation on an overkill of a still-loaded tank). There is **no RNG anywhere in combat** — shots either travel along a valid fire axis or they do not, and every consequence follows by rule. The four projectile types (AP, HE, HEAT, APFSDS) interact differently with armor angles and terrain. Tanks exist in one of three states (Active, Disabled, Destroyed) and accumulate status effects from combat events. Push mechanics resolve displacement between tanks using weight comparisons, with terrain at the destination hex determining the outcome. Every number in the system is data-driven; no balance value is hardcoded.

---

## Player Fantasy

The player should feel like a cold, calculating commander who reads the battlefield like a diagram. Combat in Iron Hex is not about reflexes or luck — it is about geometry. The satisfying moment is recognizing that an enemy's rear arc is exposed three hexes away, knowing with certainty that an AP round fired from that axis will penetrate — and that if it overkills a still-loaded tank it will cook off its ammo in a chain-threatening blast — and then executing that plan flawlessly. Because nothing is rolled, every outcome the player engineers is exactly the outcome they get; a detonation feels earned, not fortunate, because the player manufactured the overkill.

Secondarily, the player experiences the tension of a ticking clock around the Fire status: each burning turn is a countdown that can be defused (at the cost of the turn's Action Token — a shot not taken) or ignored (risking ammo detonation). This creates a known, communicable threat that both players can plan around, reinforcing the determinism pillar.

Target MDA aesthetics: **Challenge** (mastery of geometry and facing logic), **Discovery** (learning ricochet paths, dead zones, and overkill/detonation setups), **Fantasy** (commanding tanks with surgical precision).

---

## Detailed Design

### 3.1 Core Rules — Four-Step Shot Resolution

Every attack follows these four steps in strict sequence. A step that produces a terminal result (ricochet, no penetration) stops resolution immediately; subsequent steps are not evaluated.

**Step 1 — Axis Check**

1. The firing tank's barrel points along exactly one of the six hex axes of the firing hex. Shots travel only along hex axes; there is no free aiming.
2. Determine the target hex relative to the firing hex. If the target hex does not lie on the same hex axis as the barrel, the shot is illegal and cannot be declared. The player must rotate the hull or turret before firing.
3. Determine which armor zone of the target tank is struck based on the angle between the incoming axis and the target tank's facing direction. Zones are defined in Section 3.2.
4. Record the struck zone's armor value (per-class values in `design/gdd/tank-classes.md`).

**Step 2 — Ricochet Check (AP only; skip for HE, HEAT, and APFSDS)**

5. Compute the angle of incidence between the incoming axis and the struck armor face:
   - **Perpendicular (0°)**: direct hit — proceed to Step 3 with full penetration value.
   - **Glancing (~45°)**: proceed to Step 3 with penetration reduced by 40% (rounded down).
   - **Acute (>60°)**: ricochet — the projectile does not strike this tank. Reflect the projectile along the reflection axis (see Section 3.4 — Ricochet Mechanics) and re-evaluate Step 1 for any tank on the new axis. If no tank is on the reflection axis, the round is lost with no effect.
6. HE rounds: skip this step entirely; proceed directly to Step 3 (HE is a control shell — see §3.4).
7. HEAT and APFSDS rounds: skip the ricochet check — neither **ever ricochets** (a non-penetration is a dead stop; the shaped-charge jet is absorbed / the DU rod shatters, not deflected). Proceed to Step 3, where each resolves on the rank gate at **+1 gun rank** (`heat_pen_bonus` / `apfsds_pen_bonus`, Formula 4.2a). The struck face's `faceTierBonus` still applies — both penetrate one rank *deeper* on every face; they do **not** ignore the angle. On penetration, **HEAT sets Fire** (§3.4) and stops; **APFSDS passes through** to the tank behind (§3.4).

**Step 3 — Penetration Check**

> The canonical penetration decision uses the **rank-margin gate (Formula 4.2a)**: `rank_margin = gunRank + faceTierBonus − armorRank_effective ≥ 0` penetrates (faceTierBonus: front −1, side 0, rear +1; **AP shells only**). The raw pen-vs-armor comparison (Formula 4.2) is retained for ricochet/glancing-angle geometry only and feeds into 4.2a.

8. Compare the effective penetration value of the round against the struck zone's armor value:
   - **Effective penetration > armor value**: shell penetrates. Proceed to Step 4.
   - **Effective penetration = armor value**: shell penetrates. Proceed to Step 4.
   - **Effective penetration < armor value**: shell is stopped. No damage is dealt. Shot resolution ends.
9. On penetration, apply the round's base damage to the target tank's HP.
10. If the target HP drops to exactly 0, the tank transitions to Disabled state (see Section 3.2).
11. If the target HP drops below 0, evaluate the Overkill Rule (see Section 3.3).

> **APFSDS pass-through (over-penetration):** when an **APFSDS** round penetrates, its power does not decay — having defeated the entry plate it defeats the exit plate too and punches clean through, striking the **one** next living tank on the firing axis at **unchanged** gun rank (single pass — the carried hit cannot pass through or ricochet again). A detonation on the pierced tank does **not** stop the round. See §3.4 — Pass-Through Mechanics (APFSDS). AP, HE, and HEAT rounds never pass through.
>
> **HEAT fire-on-penetration:** when a **HEAT** round penetrates a target that survives as Active, it sets that tank on **Fire** (§3.4 — Fire on Penetration). HEAT does not pass through.

**Step 4 — Overkill & Ammo Detonation (deterministic; no roll)**

> There is **no critical-hit roll** (ruling CD-COMBAT-NO-CRIT, 2026-06-17). The D6 crit table and its trigger list are removed; combat carries no RNG. The only "special" outcome is a deterministic Ammo Detonation keyed off the overkill margin.

12. Evaluate the **Overkill Rule** (Section 3.3) on the damage just applied: if the excess damage past 0 meets the target's class threshold, the tank is **Destroyed**; a hit to exactly 0 (or a sub-threshold lethal hit) leaves it **Disabled** (capturable).
13. **Ammo Detonation** fires **if and only if** the shot **Destroyed the target by overkill** AND the target's ammo rack is **non-empty** (§3.10). It instant-destroys the tank, deals splash damage to every adjacent tank (allies included), and may chain. An overkill on an **empty** rack is an ordinary cold-wreck Destroyed — no splash, no chain. A Disabled (capturable) result never detonates.
14. **Deterministic on-hit status effects** apply with no roll. **HE** is a control shell (0 direct HP damage) whose effect is chosen by the **struck face**: **front → Ambush Blocked**, **side → Track Damaged** (−1 MP next round), **rear → Fire**. Any **Heavy** shot additionally applies **Suppression** to enemies adjacent to the impact hex. **HEAT** sets **Fire** on any penetration of a surviving target (its incendiary jet — see §3.4). **APFSDS applies no status** — its role is deep penetration + pass-through, not control (see §3.4).

> **Terrain line-of-fire rules (re-homed from the deleted Initiative system, 2026-07-10):**
> - **High ground (Hill / elevation).** Normally a shot resolves against the first living tank (or blocking Cover) along the fire axis. If the firing tank occupies a Hill / higher-elevation hex than its intended target, it fires *over* nearer units and may select **any** tank along the axis as the target — the high-ground line-of-fire rule (replaces the former downhill/hill +1 initiative bonus). It does not bypass **full LOS blocks** (smoke, burning hex, intact building) and, for HE/HEAT, does not bypass the forest screen. **Hill / Elevation is now a formal Foundation type** (`terrain.md` Foundation table, 2026-07-12): climb cost 2 MP (Light 1), non-flammable, never floods. Precise elevation-delta geometry (multi-level height deltas, if any) remains owned by `terrain.md`.
> - **Forest blocks HE and HEAT.** An **HE** or **HEAT** round whose axis passes *into or through* a forest hex before reaching its target is stopped by the treeline: the **HE** round detonates on the forest (igniting the forest — see `terrain.md` Fire), and the **HEAT** jet's fuze trips on the trees ("arms" early and loses power, also igniting the forest). Either way the round is wasted and never reaches the target. **Kinetic rounds (AP and APFSDS)** pass through forest **unaffected** — no penetration or range loss (forest grants no cover and imposes no range penalty; the finalized `Forest` type in `terrain.md`, 2026-07-12, removed the former per-hex range penalty). This gives forest an asymmetric defensive identity (an HE/HEAT screen, not kinetic cover) and is the replacement cost for the removed −1 forest initiative (CD condition C1). The forest terrain type is now specified in `terrain.md`; **prototype status:** the VS does not yet implement it, so HEAT arming-on-forest is not exercised there (implementation deferred, design resolved).

---

### 3.2 States and Transitions

#### Tank State Machine

| State | HP Condition | Combat Capability | Hex Status | Crew Status | Exit Condition |
|-------|-------------|------------------|------------|-------------|----------------|
| **Active** | HP > 0 | Full — can move, fire, push, react | Normal occupant | Aboard | Reaches HP 0 or HP −1 |
| **Disabled** | HP = 0 | None — immobile obstacle | Blocks hex; grants +2 side cover to adjacent tanks; Light tanks may pass through for +1 MP | Bailed out | Destroyed by finishing shot, overkill damage, or environmental destroy |
| **Destroyed** | HP = −1 | None | Wreckage — blocks axis and movement for 2 turns (killed while on Fire: burning wreckage; otherwise cold wreckage; **actual** Ammo Detonation: hex Empty) | Killed (only if an **actual** Ammo Detonation occurred — rack non-empty, see §3.10) or Safe (Bailed); an **empty-rack** overkill/fire-Turn-3 kill is NOT a detonation and routes crew through the standard crew path (crew-system.md S-1) | Wreckage clears after 2 turns |

**Transition rules:**

- **Active → Disabled**: Shot reduces HP to exactly 0, and Overkill threshold is NOT met.
- **Active → Destroyed**: Shot reduces HP below 0 AND Overkill threshold IS met (see Section 3.3) — and if the rack is non-empty this overkill **is** an Ammo Detonation (splash + chain, §3.7); OR Fire reaches Turn 3 without extinguish **(if the rack is empty, no auto-detonation fires — the burning tank instead dies by HP depletion as an ordinary Destroyed; see §3.10)**; OR push into cliff or deep water.
- **Disabled → Destroyed**: Receiving any **damaging** finishing shot (an AP or HEAT round — an ordinary shot, so it spends the shooter's Action Token); OR dying while on Fire (burning wreckage); OR pushed into cliff or deep water; OR receiving 2 splash damage from adjacent Ammo Detonation if overkill threshold met. **HE cannot finish a Disabled tank** — it deals 0 direct HP (§3.4); it can only re-apply a control status (moot on a Disabled tank). A Reaction Fire shot that resolves against an already-Disabled target Destroys it if it is AP/HEAT (cold wreckage); an HE ambush shot leaves it Disabled. See turn-structure.md Reaction Fire phase.

#### Status Effects

Status effects are distinct from the three-state model. A tank may have one or more active status effects while in the Active state.

| Status | Source | Effect | Duration | Stacking |
|--------|--------|--------|----------|---------|
| **Ambush Blocked** | HE **front** hit (control shell); no roll | Cannot enter Ambush mode next round (so cannot declare Reaction Fire) | 1 turn | Does not stack |
| **Track Damaged** | HE **side** hit (control shell); no roll | −1 MP next turn (floor 0) | 1 turn | Does not stack; the MP penalty does not stack with Suppression — caps at −1 total |
| **Suppression** | Any Heavy tank shot. Applies to all enemy tanks adjacent to the IMPACT HEX. | −1 MP next turn (floor 0) + cannot enter Ambush mode (and therefore cannot declare Reaction Fire) | 1 turn | Does not stack; the −1 MP does not stack with Track Damaged (caps at −1 total) || **Fire** | **HE rear** hit (control shell); **HEAT penetration** (any face, surviving target — CD-COMBAT-HEAT-REWORK); or push target into a burning hex | −1 HP/turn; auto-detonation on Turn 3 without extinguish (gated on non-empty rack, §3.10) | 1–3 turns | Does not stack; re-application resets the burn counter to Turn 1 |

> **Fire sources (CD-COMBAT-HE-CONTROL 2026-07-03 + CD-COMBAT-HEAT-REWORK 2026-07-10):** Fire is applied by an **HE rear hit** (directional control) OR by a **HEAT penetration** (any face, only if the target survives as Active — the shaped-charge incendiary jet). HE remains a control shell (0 direct HP): its struck face selects **Ambush Blocked** (front), **Track Damaged** (side), or **Fire** (rear). **HEAT now applies Fire on penetration** (it lost pass-through); **APFSDS applies no status** — it is the deep-penetration / pass-through shell (§3.4).
>
> **Track Damaged re-introduced with a NEW meaning:** the name formerly denoted a crit-roll result (removed by CD-COMBAT-NO-CRIT, along with **Stunned**, **Turret Locked**, and **Gun Damaged**, which remain removed). It now denotes the **deterministic HE-side control status — −1 MP next round, floor 0** (a transient debuff, **not** the old permanent −1-move-cap damage). *(Restated 2026-07-30: the penalty was −1 AP with a floor of 1 under the removed AP economy. Both MP debuffs now floor at 0 — a tank can be pinned in place, but its Action Token is never touched, so it always still shoots. Note the consequence for HE: a side hit on a Heavy (1 MP) immobilises it outright for the round, which makes HE-side a genuine zoning tool against the class it was previously weakest against.)* Because it is transient and no longer a repairable "damaged component", the garage supply-repair sink still lacks its former input — the garage repair economy needs a separate rework (see `garage-supply.md`).

#### Fire Status — Turn-by-Turn Progression

| Burn Turn | HP Loss | Auto-Event |
|-----------|---------|------------|
| Turn 1 | −1 HP | None; tank visible to all |
| Turn 2 | −1 HP | None |
| Turn 3 | −1 HP | Ammo Detonation at end of turn if not extinguished AND rack non-empty (§3.10); if the rack is Empty, no auto-detonation — Fire keeps ticking −1 HP/turn until the tank dies by depletion (ordinary Destroyed) or is extinguished |

**Extinguish options:**
- **Spend the Action Token** *(changed 2026-07-30, was 1 AP)*. This does **not** end the turn and does **not** block movement — a burning tank may drive its full MP and douse in the same activation. The trade is now the shot: dousing is the tank's one deed for the turn, so it cannot fire or set an ambush. Fire is the only multi-turn damage source, so this is its deterministic counter-play. **Balance note:** this is strictly more expensive than the old 1 AP, under which a Medium or Heavy could douse *and* fire by forgoing movement. It makes Fire meaningfully stronger; the trade-off is tracked as an Open Question in `turn-structure.md` and the candidate walk-back is "free but blocks movement" (Extinguish's pre-2026 shape).
- Enter shallow water: extinguishes immediately and **costs no token** — the move itself is the whole cost (the Foundation entry cost applies — Light 1 MP, Medium/Heavy 2, per `terrain.md`; a 1-MP Heavy enters via the difficult-entry guarantee, `turn-structure.md` rule 6, and ends with 0 MP). This is now the *only* way to clear Fire and still fire your gun, which gives water a sharp new tactical role. Shallow water is **passable to all classes**; the former Heavy barrier and the `Ford` Foundation type were both removed 2026-07-12. *(Planned — not in the vertical slice, which has no terrain.)*

---

### 3.3 Overkill Rule

When a shot reduces a tank's HP below 0, calculate the excess damage:

```
excess_damage = (round_base_damage) − (target_current_HP)
```

Compare `excess_damage` to the target's class threshold:

| Class | Overkill Threshold (excess ≥) |
|-------|-------------------------------|
| Light | 2 |
| Medium | 3 |
| Heavy | 4 |

- **Threshold met**: tank skips Disabled state entirely and transitions directly to Destroyed. Produces cold wreckage (or burning wreckage if the tank was on Fire when destroyed).
- **Threshold not met**: tank transitions to Disabled as normal.

**Design rationale**: Overkill thresholds make damage selection meaningful. To capture an enemy tank (Disabled state required), players must choose ammunition and attacker class that produces excess damage below the threshold. For example, to capture a Heavy at HP 2, fire with a Light tank (damage 2 → excess 0, no overkill → Disabled) rather than a Heavy tank (damage 5 → excess 3, meets threshold → Destroyed).

---

### 3.4 Projectile Types

> **Ruling — four distinct shell roles (CD-COMBAT-APFSDS + CD-COMBAT-HEAT-REWORK, 2026-07-10; extends CD-COMBAT-HE-CONTROL).** The shells no longer overlap on "damage + a rider effect". **AP** is the workhorse (ricochet + overmatch). **HEAT** is the shaped-charge armor-breaker (rank gate +1, never ricochets, **sets fire on penetration**, no pass-through). **HE** is the **control** shell (**0 direct HP**; struck face applies a status: front → Ambush Blocked, side → Track Damaged, rear → Fire). **APFSDS** is the fin-stabilized depleted-uranium kinetic penetrator (rank gate +1, never ricochets, **passes clean through** into the one tank behind — the over-penetration role formerly held by HEAT). This **supersedes** CD-COMBAT-HEAT-PASSTHROUGH (2026-07-03), which had assigned pass-through to HEAT. HE **wall/obstacle destruction is retained as a planned ability**. HEAT (and HE) arm/weaken when the fire axis crosses forest — **design resolved 2026-07-12** (see the Fire on Penetration → Forest interaction note in this section and `terrain.md`); implementation deferred until the forest terrain type is built.

| Property | AP | HE | HEAT | APFSDS |
|----------|----|----|------|--------|
| **Base penetration** | Rank gate (Formula 4.2a); raw pen 6 (Medium; per-class in Tank Classes) drives glancing/ricochet geometry | N/A — control shell, no penetration gate | Rank gate at **+1 gun rank** (`heat_pen_bonus`); one rank deeper than AP on every face | Rank gate at **+1 gun rank** (`apfsds_pen_bonus`); one rank deeper than AP on every face |
| **Base damage** | 3 (Medium; per-class) + overmatch band | **0** (no direct HP — applies a face-based status instead) | 3 + overmatch on the **AP margin** (the +1 lifts the gate, not the damage), floored at `heat_min_damage` = 1 | 3 + overmatch on the **AP margin** (the +1 lifts the gate, not the damage), floored at `heat_min_damage` = 1 |
| **Carry count** | 5 | 3 | 2 | 2 |
| **Ricochet rule** | Yes — acute >60° axis angle, **side hits only** (front/rear non-pen = dead stop) | No — lands on contact | No — a non-penetration is a dead stop (never ricochets) | No — a non-penetration is a dead stop (never ricochets) |
| **Pass-through** | No | No | **No** (removed 2026-07-10 — see HEAT rework) | **Yes** — a penetrating APFSDS round pierces the target and strikes the one next tank on-axis at unchanged power (single pass); see Pass-Through Mechanics below |
| **On-hit status** | None | **Directional (struck face):** front → Ambush Blocked; side → Track Damaged (−1 MP); rear → Fire | **Fire** on ANY penetration (the incendiary jet), applied only to a surviving (Active) target — see Status Effects (Fire) | None |
| **Crit trigger** | None — crit roll removed (CD-COMBAT-NO-CRIT) | None — crit roll removed | None — crit roll removed | None — crit roll removed |
| **Ammo switch cost** | Medium: free; all other classes: 1 MP per switch (never a token) | Same | Same | Same |
| **Special** | Ricochets along the reflection axis (side hits) — usable to strike around corners | Control shell: no direct HP; strips tempo / denies ambush / ignites by face. **Wall/obstacle destruction (in the vertical slice): HE — and only HE — destroys walls, buildings, and destructible cover on hit, turning them to rubble (see `terrain.md`). This is HE's unconditional niche: AP/HEAT/APFSDS cannot demolish terrain, so HE is the tool for opening fire axes, denying cover, and reshaping the board.** | Shaped charge: cracks armor AP ricochets off, then **ignites** the target | Kinetic long-rod: cracks armor AP ricochets off, then **skewers the tank directly behind** |

#### HE as a Squad-Combo Shell (interaction with the one-shot-per-turn cap)

> **Ruling — HE control→kill is a squad play, not a same-tank double-tap (2026-07-10, extends CD-COMBAT-HE-CONTROL).** With `action_tokens_per_turn = 1` (turn-structure.md rule 6a), a tank that fires HE has spent its single Action Token for the activation — it cannot then fire AP/HEAT/APFSDS to destroy the target it just marked. HE's "apply a control status, then destroy the softened/pinned target" pattern is therefore resolved **across the squad**, not within one tank: one tank fires HE to strip tempo (Track Damaged), deny a reaction (Ambush Blocked), or ignite (rear Fire), and an **ally destroys the marked target in the same side-phase** via free squad ordering (turn-structure.md Rule 3). This is a deliberate design consequence — HE is a *setup* shell whose payoff is a teammate's follow-up, which rewards coordinated activation order and makes HE a squad tool rather than a solo win-button. It does **not** get a cost discount or an exemption from the token economy; the Autoloader upgrade (which grants a second, Shoot-only token) is the only way a single tank can HE-then-kill in one activation.

#### Ricochet Mechanics (AP)

When an AP round ricochets (angle of incidence >60°):

1. The projectile does not damage the struck tank.
2. Reflect the projectile axis across the face that was struck. The new axis is the reflection axis.
3. The round now travels along the reflection axis from the bounce hex.
4. Re-evaluate Step 1 for any tank lying on that axis (armor zone, penetration, damage).
5. The reflected round retains its original full penetration value (the −40% glancing penalty does not apply to ricochets — only to glancing hits that do land).
6. Tactical application: AP can be bounced off a wall to strike an enemy's side or rear face that would otherwise not be on a valid fire axis.

#### Pass-Through Mechanics (APFSDS) — "сквозное пробитие"

Over-penetration is an **APFSDS-only** mechanic (AP keeps ricochet and never passes through; HEAT lost pass-through in the 2026-07-10 rework). When an APFSDS round penetrates its target:

1. The round deals its damage to the struck tank normally (base + overmatch on the AP margin, floored at `heat_min_damage` = 1).
2. Because the DU rod's power does not decay, the **exit plate** (the opposite face) is defeated too — the round punches clean through and continues along the firing axis.
3. It strikes the **one** next living tank on that axis, within remaining range, and resolves there as a fresh APFSDS hit at **unchanged** gun rank against that tank's own struck face and breaches.
4. **Single pass only**: the carried hit cannot pass through, ricochet, or chain a second time.
5. **Detonation does not stop the round**: if the pierced tank overkill-detonates (non-empty rack, §3.7), the round has already exited — it detonates that tank **and** continues to the tank behind (CD-COMBAT-APFSDS, variant 1).
6. If no living tank lies beyond on the axis (edge, LOS block, or empty), the round is simply spent.

Because APFSDS gates one rank deeper on every face, a same-armor tank directly behind the entry target is a guaranteed follow-through — a Heavy APFSDS round can crack a Heavy front that AP would ricochet off, then skewer the Heavy parked behind it. This reach is balanced by APFSDS's scarcity (carry 2). (Ruling CD-COMBAT-APFSDS, 2026-07-10; supersedes CD-COMBAT-HEAT-PASSTHROUGH.)

#### Fire on Penetration (HEAT)

A **HEAT** round that penetrates its target sets it on **Fire** (the shaped-charge incendiary jet) — CD-COMBAT-HEAT-REWORK, 2026-07-10:

1. Applied on **any** penetrating face (front/side/rear) — HEAT's incendiary effect is not directional (unlike HE's face-selected status).
2. The Fire status is the same one HE's rear hit applies (see Status Effects — Fire): −1 HP/turn, auto-detonation on Turn 3 if not extinguished (gated on a non-empty rack, §3.10). Re-application resets the burn to Turn 1; it does not stack.
3. Fire is applied only to a target that **survives the hit as Active** — a tank the same HEAT round Disables (HP → 0) or Destroys does not burn (a wreck has nothing to ignite). This is why HEAT's ignite is most valuable on high-HP targets it cannot one-shot.
4. HEAT does **not** pass through — the round stops at the tank it penetrated. Deep penetration + ignition is HEAT's identity; pass-through belongs to APFSDS.

**Forest interaction (RESOLVED 2026-07-12 — the forest terrain type now exists; see `terrain.md`):** a **HEAT** round whose fire axis crosses a forest hex **fuzes on the canopy** and does not reach a target on the far side — the shaped charge arms early on the trees. **HE** likewise detonates on the canopy. Both ignite the forest (terrain fire). **Kinetic AP and APFSDS pass forest unaffected** (no penetration or range loss). Forest therefore screens explosive/chemical rounds but not kinetic penetrators; it grants no armor and does not block line of sight. See `terrain.md` Cover table (`Forest`) and §3.1.

---

### 3.5 Armor Zones

Each tank faces one of six hex directions at all times. Armor zones are defined by the relationship between the incoming shot axis and the tank's facing direction. Base armor values are per-class (see `design/gdd/tank-classes.md`).

| Zone | Hexes Covered | Description |
|------|--------------|-------------|
| **Front** | 1 hex in the facing direction | The hex the hull faces directly |
| **Side** | 4 hexes (both flanks + the two oblique-rear directions) | One symmetric flank sector — left and right are the same armor face |
| **Rear** | 1 hex directly behind | The single hex directly opposite the facing direction |

The penetration **gate** uses exactly these three direct-fire faces — `faceTierBonus` Front = −1, Side = 0, Rear = +1 — and **Side is one symmetric sector**: a shot from the left flank and a shot from the right flank are mechanically identical (same armor rank, same gate). Armor is a *fire sector*, not a physical plate (ruling CD-COMBAT-FACE-MODEL).

**Left/right is tracked only for localized damage STATE, not for the gate.** Breached armor (§3.9) is recorded per *physical plate* — Front / Left / Right / Rear — so a hole punched in one flank does **not** weaken or "count as already-hit" the opposite, intact flank (ruling CD-COMBAT-BREACH-LOCALITY). This split affects breach bookkeeping only; the armor rank in the gate stays symmetric across both flanks.

**Dead zones**: The two hexes between any two adjacent fire axes cannot be targeted by a barrel pointed along either of those axes. A tank standing in an enemy's dead zone is safe from that enemy without requiring hull rotation on the enemy's part.

**Facing and exposure**: When a tank rotates its hull (costs 1 MP per 60°; the Light's first hull rotation each turn is free), its armor zone assignments update immediately. Turret rotation is independent of hull rotation at all times and is **free and unlimited** — only the hull costs anything, because only the hull changes which armor face is exposed. Note that *moving* also rotates the hull, automatically, to face the direction of travel: a tank that spends all its MP driving arrives presenting whatever face the path left pointing at the enemy, with nothing left to correct it. This is the primary armor-exposure decision in the game (`turn-structure.md` Action Cost Table).

---

### 3.6 Push Mechanics

#### Weight Table

| Class | Weight Value |
|-------|-------------|
| Light | 1 |
| Medium | 2 |
| Heavy | 3 |

#### Push Resolution

**Precondition to push**: `pusher_weight − target_weight ≥ 1`. If the precondition is not met, a push cannot be declared (unless a modifier raises effective weight — see Modifiers below).

Resolve the outcome based on the **target's back hex** (the hex directly behind the target in the direction of the push):

| Target Back Hex | Outcome |
|-----------------|---------|
| **Free (empty)** | Target displaced 1 hex; the pusher advances into the hex the target vacated. No AP debuff. |
| **Wall or obstacle** | Push pinned: target takes 2 damage; pusher takes −1 HP (recoil); nobody moves. (If the overkill rule is met by the 2 damage AND the target's rack is non-empty, an Ammo Detonation fires per §3.7) |
| **Lighter tank** | Chain push: the lighter tank is pushed in the same direction using the same resolution, resolving recursively until a terminal back hex is reached |
| **Equal or heavier tank** | Both pinned: front tank takes 2 damage; neither tank moves |
| **Cliff or deep water** | Target instantly Destroyed (any HP, any state); uncapturable; does not produce wreckage |
| **Anti-tank ditch** | Target stuck for 2 turns (cannot move or fire) |
| **Minefield** | Mine triggers immediately against the target |
| **Burning hex** | Target gains Fire status (deterministic) |

**Facing is unchanged by a push, and the pusher advances.** A push is a pure translation: the target moves 1 hex but keeps its facing (position and facing are independent fields), and **the pusher advances into the hex the target vacated** (also keeping its facing) — the two tanks stay adjacent, having each shifted one hex along the axis. A frontal push never re-orients the target to expose its own weak face *to the pusher* — it stays nose-on. Armor-exposure combos still emerge **geometrically**: the target's hex changed, so the angle from it to any *third* tank shifts, and a follow-up shot from an ally may now strike a different face — resolved by the same "struck face by actual geometry" rule as crossing reaction fire (§3.5). The pusher only advances when the target is actually **displaced** (free back hex or a chain that clears); a **pinned** push (wall / equal-or-heavier back hex) moves neither tank. A push inflicts **no AP debuff** — it is a repositioning tool, not a tempo-denial one.

**Push spends the Action Token** *(changed 2026-07-30, was 1 AP)*. Push is not a *shot* — it does not use a shell, it cannot ricochet, and it is not gated by range or fire axis — but it is a token action, so **a tank may no longer push and fire in the same activation** (under the AP economy it could, given spare AP). Pushing is a full commitment of the turn's deed, which is the reason it is a Heavy tool: the Heavy trades its shot for board control. The Ram upgrade is the designated release valve if this proves too stiff (`turn-structure.md` Open Questions).

#### Push Weight Modifiers

| Modifier | Effect | Condition |
|----------|--------|-----------|
| **Ram upgrade** (Heavy Slot 2B) | Effective pusher weight +1 — the Heavy out-pushes an **equal-weight** target | **This upgrade is where the +1-push-weight boost lives** now that the base "Charge push" action was removed (2026-07-12): out-pushing an equal/heavier tank is upgrade-gated, not an action any tank can take. Costs the Action Token (like any push); the Heavy advances into the vacated hex (base-push behavior, §3.6) and the ram deals **1 damage** to the target. **No MP debuff on the target** (push no longer disorients). *(2026-07-30 — candidate change under review: grant Ram a Push-only bonus token in the same shape as the Autoloader's Shoot-only token, restoring push-and-fire for the upgraded Heavy. Not yet ratified; see `turn-structure.md` Open Questions.)* Spec owned by `upgrades-synergies.md`. |
| **Terrain advantage** | Effective pusher weight +1 | Pusher is on a Hill hex; target is on a lower hex |
| **Trench** (defender) | Effective target weight +1 always | Passive; target is in a Trench terrain feature; costs the defender nothing |
| **Driver Ace Instinct** (defender) | Target escapes the push entirely | 1 use per battle; free 1-hex shift before push resolves; costs 0 AP |

#### Push and Ambush

- **Pushing an ambusher (breaking overwatch).** An ambusher is pushed under the normal precondition — **no weight bonus for being in Ambush**. If the push displaces it, the target **loses Ambush state** (its held shot is dropped, unfired) and the pusher advances into its vacated hex. Being pushed does **not** fire the ambusher's own held shot — a shove is not an enemy crossing its denial line. A pinned push (wall / equal-or-heavier back hex — no displacement) leaves Ambush intact.
- **Pushing an enemy into an ally's overwatch (push-into-overwatch).** If a push carries an enemy across the denial line of a *watching allied ambusher*, that ambusher's held reaction shot triggers at the crossing hex, by the crossing-fire rules (enemy-only, single interrupt). Resolution order: **resolve the displacement → test the destination hex for a denial-line crossing → fire the reaction at the crossing hex.** The struck face is the pushed tank's actual geometry at the crossing (facing unchanged by the push, per above). In a chain push, each displaced enemy is tested for a crossing independently; each watching ambusher still fires at most one held shot.

---

### 3.7 Ammo Detonation (deterministic)

> **Crit roll removed — CD-COMBAT-NO-CRIT (2026-06-17).** There is no D6, no crit table, and no crit modifiers. The only "special" outcome is a deterministic **Ammo Detonation**, evaluated at the end of Step 4.

**Trigger condition (all must be true):**
1. The shot **Destroyed the target by overkill** — excess damage ≥ the target's class overkill threshold (§3.3), setting HP to −1.
2. The target's ammo rack is **non-empty** at the moment of resolution (`rack_empty = false`, §3.10).

**Effect when triggered:**
- Instant Destroy: HP = −1, hex Empty (no wreckage).
- Crew Killed (S-1 instant-kill path, crew-system.md).
- 2 damage to **all** adjacent tanks (allies included).
- Chain detonation possible: each adjacent tank that receives lethal splash AND whose own rack is non-empty detonates identically (maintain a visited set; each tank detonates at most once per chain).

**Splash-damage resolution (bypasses the four-step pipeline).** Splash is a **direct HP-delta event**, not a shot: it has no attacking gun, no facing, and no penetration check, so it **skips Steps 1–3 entirely**. It is applied to the victim's current HP through the same single-writer damage authority (`CombatResolver`, ADR-0007) as any other damage — splash never writes HP directly. For each splashed tank, re-evaluate **only** the overkill threshold check (Formula 4.4) against its HP *after* the 2 splash damage:
> - **Survivor (HP > 0 after splash):** ordinary HP loss. No status, no Disabled/Destroyed transition. The reduced HP persists and is the baseline any later shot this battle is resolved against (no double-counting — splash is applied once, via the single writer).
> - **Reduced to exactly 0 / sub-threshold lethal:** Disabled (capturable), never detonates.
> - **Overkill (excess ≥ its class threshold) AND its rack non-empty:** chains (detonates identically, per above). Overkill on an **empty** rack → ordinary cold Destroyed, no further chain (§3.10).

**Degradation — empty rack:** If the overkill condition is met but `rack_empty = true`, there is no Ammo Detonation. The result is an **ordinary cold Destroyed**: HP = −1, normal COLD wreckage (hex blocked 2 turns, not Empty), NO splash, NO chain, crew on the **standard** deterministic crew-injury path (NOT S-1).

**Precise kill (HP exactly 0) or sub-threshold lethal hit → Disabled, never detonates.** A Disabled result is uncapturable only if a finishing shot or environmental push follows (§3.2).

---

### 3.8 Interactions with Other Systems

| System | Interaction |
|--------|-------------|
| **Tank Classes** (`design/gdd/tank-classes.md`) | Provides per-class armor zone values, base penetration, base damage, carry counts, weight values, and ammo switch costs. Combat resolution reads but does not write these values. |
| **Terrain** (`design/gdd/terrain.md`) | Provides cover stacking modifiers, forest HE/HEAT axis screen (HE detonates and HEAT fuzes on the canopy; kinetic AP/APFSDS pass unaffected — forest grants no cover and no LOS block), water hex type (shallow/deep — extinguish and push destination rules), cliff hex (push-to-cliff = instant Destroy), trench (push weight modifier), anti-tank ditch (push destination stall), minefield (push destination mine trigger), smoke (axis sight blocking — targets behind smoke cannot be acquired for direct fire). |
| **Crew System** (`design/gdd/crew-system.md`) | Gunner Sniper skill: side hit → rear-face targeting advantage (crit removed by CD-COMBAT-NO-CRIT; skill effect pending the skills rework). Gunner Destroyer skill: HE destroys walls. Gunner Killer skill: Ammo Detonation splash radius increases to 2 hexes. Driver Ace Instinct: 1-use escape from push. Supply deducted on Track Damaged or Gun Damaged repair: repair-cost input removed (Track/Gun Damaged statuses removed by CD-COMBAT-NO-CRIT); pending garage-economy rework. |
| **Upgrades & Synergies** (`design/gdd/upgrades-synergies.md`) | APDS upgrade: increases AP penetration. Long Barrel upgrade: increases penetration and/or range. Ram upgrade (Heavy Slot 2B): push modifier. Fortress upgrade: armor modifier. Hunter upgrade: crit interaction removed by CD-COMBAT-NO-CRIT; targeting effect pending the skills rework. |
| **Turn Structure** (`design/gdd/turn-structure.md`) | Reaction Fire window: Suppression/Ambush-Blocked prevent Ambush declaration. Ambush reserves the tank's held shot (turn-structure rule 13a) and locks the shell + fire axis; the reaction resolves as a normal shot but **at the enemy's crossing hex** with the target's facing while crossing (so a perpendicular crossing exposes the flank — Combat computes the struck face from that geometry, not the target's final facing). End-of-turn phase: Fire status HP ticks, burn counter advances, Turn 3 auto-detonation evaluates. |

---

### 3.9 Breached Armor

When a shot **penetrates** a face, that face becomes **Breached** for the remainder of the battle. Breach is tracked per-face on the target instance.

**Rules:**
1. **Effect**: A Breached face has `armorRank_effective = base ArmorRank − 1` for the rank-margin gate (Formula 4.2a). The −1 applies **only to the gate** — Formula 4.2b uses `base_armorRank` (pre-breach) for the overmatch damage band.
2. **Per-face, single −1, NO stacking**: A face that is Breached cannot be breached again to −2. This is a hard constraint, not a tuning knob. It is load-bearing: a Light must still ricochet a Breached Heavy front (`1+0−(3−1) = 1+0−2 = −1 → ricochet`), preserving class identity.
3. **Gate-only**: Breach reduces `armorRank_effective` only in Formula 4.2a. Formula 4.2b overmatch uses `base_armorRank` so that breach cannot amplify the damage band.
4. **Composes independently with overkill**: A Breached face reduces the gate independently of the overkill/detonation path. The two effects are orthogonal.

**Lifecycle (CD-COMBAT-BREACH condition 5):**
- Breach **persists to the campaign save** (ADR-0004 campaign scope). A face breached in a battle is still breached when that tank enters the next battle.
- Within a single battle, breach is permanent — there is no in-battle repair.
- **Garage repair — implemented (CD-review D2, 2026-07-03):** between battles the player may repair a breached face via the garage **Field Maintenance** action for a supply cost. The cost and rules are owned by `garage-supply.md` §16 (`breach_repair_cost` = 2 supply per face); Combat does not define or duplicate the cost here. Breach therefore persists across the campaign until repaired, rather than being irreversible.

**Worked examples:**
- **Light vs. Heavy front (Breached)**: `1 + 0 − (3−1) = 1 + 0 − 2 = −1` → ricochet. Light still cannot penetrate Breached Heavy front ✓ (class identity preserved).
- **Medium vs. Heavy side (Breached)**: `2 + 1 − (3−1) = 2 + 1 − 2 = 1` → penetrates. (Without breach: `2+1−3 = 0` → also penetrates, but now margin is wider, no overmatch change since band uses base rank.)

**UI-surfacing requirement:**
- Breached faces must be visually distinct in the **target overlay** (e.g., cracked-plate icon on the corresponding face arc).
- The **targeting panel** must compute penetration prediction from `armorRank_effective` (post-breach) and label the −1 as a named modifier: `"Breached (−1 ArmorRank)"` alongside any other active modifiers.
- This is a **Readability pillar** requirement — players must be able to see and understand the breach modifier before declaring a shot.

---

### 3.10 Ammo Rack & Detonation Precondition

An Ammo Detonation requires **live ammunition**. A detonation can fire only if the tank still has shells in its rack at the moment of resolution.

**Rack-empty definition:**

```
rack_empty = (ap_remaining + he_remaining + heat_remaining + apfsds_remaining == 0)
```

The four counts are the tank's remaining carried rounds. Carry counts are **uniform across all classes** (§3.3 / §3.4): AP 5 / HE 3 / HEAT 2 / APFSDS 2 at full charge (the Expanded Magazine upgrade adds +1 of each). Per-class depletion asymmetry is behavioural — Light fires more shots per battle (higher AP/turn), so it reaches an empty rack sooner than a Heavy carrying the same counts.

**Precondition (load-bearing — applies to ALL THREE detonation paths):**

Before any Ammo Detonation resolves, evaluate `rack_empty` at the **moment of resolution**. A detonation fires **only if `rack_empty = false`**. This precondition gates all three paths that produce an Ammo Detonation:

1. **Overkill kill** (excess damage ≥ class threshold, §3.3 / §3.7).
2. **Fire Turn-3 auto-detonation** (§3.2 Fire progression).
3. **Chain splash** (Edge Cases — chain detonation): each link in a chain must **independently** satisfy the precondition.

**Degradation table — what happens when `rack_empty = true`:**

| Detonation path | If rack non-empty | If rack EMPTY (degraded resolution) |
|-----------------|-------------------|--------------------------------------|
| **Overkill kill** (excess ≥ class threshold) | Full detonation: HP = −1, hex Empty, crew Killed (S-1), 2 splash to adjacent, chain possible | **Ordinary Destroyed**: HP = −1, normal COLD wreckage (not Empty), NO splash, NO chain, crew on STANDARD crew-injury path (NOT S-1) |
| **Fire Turn-3 auto-detonation** | Full detonation at end of Turn 3 | **No auto-detonation event fires.** Fire keeps ticking −1 HP/turn; the tank dies by depletion (ordinary Destroyed, cold wreckage, standard crew path) or is extinguished |
| **Chain splash** | Chained tank detonates fully (HP = −1, hex Empty, crew Killed, 2 splash, may chain further) | Chained empty-rack tank is simply **Destroyed** (cold wreckage, standard crew path); it produces NO splash, and the **chain stops at it** |

In every case the empty-rack outcome degrades **toward the less-catastrophic result** — the hex is preserved as cold wreckage rather than cleared, no shockwave propagates, and the crew get their deterministic injury roll instead of an instant kill.

**Chain interaction (precondition + visited-set):** Chain detonation already maintains a visited set so each tank detonates at most once (see Edge Cases). The precondition is layered on top: a chained tank that has been splashed and whose splash damage would meet its overkill threshold detonates **only if its own rack is non-empty**. If its rack is empty it is Destroyed without exploding and the chain terminates at that node. Each link is evaluated independently against its own `rack_empty`.

**Rationale:**

- **Ludonarrative consonance**: an empty rack has nothing to cook off. A tank that has fired its last shell detonating its (non-existent) ammunition would read as a rules artefact, not a physical event. Gating on live ammo makes the spectacle match the fiction.
- **Rewards the hidden-loadout poker layer**: ammo counts are the player's own knowable resource (their own counts are always on the HUD) and an opponent's hidden one (fog-of-war). Spending down a rack to "go safe" against detonation becomes a real, legible tactical decision that the existing systems already support — no new mechanic required.
- **Determinism intact (Pillar 1)**: the precondition only ever degrades an outcome *toward* the less-catastrophic, fully-deterministic Destroyed result. It never adds a roll and never creates a more violent outcome. The same `rack_empty` integer test resolves every case identically — it is a pure function of state at resolution time.
- **Capture loop preserved**: degradation to cold wreckage (not Empty hex) is consistent with the Disabled-vs-Destroyed capture economy; it removes the "hex erased as a resource" downside on a kill that was never going to be a true detonation.

**Readability note (Pillar 2):** This precondition introduces **no new detonation-prediction UI**. Readability is satisfied by the **existing ammo-count HUD** (`design/ux/hud.md`): the player always sees their own tanks' loaded-ammo type and carry counts (specced Must Show), so they can compute detonation consequences for their own tanks directly from visible counts. Enemy ammo counts remain **hidden under fog-of-war** — the shot-preview must **never** reveal hidden enemy ammo and must not promise or deny a detonation it cannot know. The preview reflects only information the player legitimately holds.

---

## Formulas

### 4.1 Effective Penetration (AP — Glancing Hit)

```
pen_effective = floor(pen_base * (1 - ricochet_penalty))
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `pen_effective` | int | 0 – pen_base | Calculated | Penetration value after angle penalty |
| `pen_base` | int | 4–14 (4–11 base by class; up to 14 with APDS upgrade) | Tank Classes data file | Base penetration for this tank class and ammo type |
| `ricochet_penalty` | float | 0.0 or 0.4 | Shot angle check | 0.0 for perpendicular; 0.40 for glancing (~45°) |

**Expected output range**: 0 (minimum, if base pen is 4 and glancing with heavy penalty) to 14 (maximum, APDS upgrade, no penalty).

**Example — Medium AP glancing hit**: `pen_base = 6`, `ricochet_penalty = 0.40` → `floor(6 * 0.60) = floor(3.6) = 3`.

**Example — Medium AP perpendicular hit**: `pen_base = 6`, `ricochet_penalty = 0.00` → `floor(6 * 1.00) = 6`.

**Edge case**: If `pen_effective = 0` and `armor_value = 0`, the shot penetrates (0 ≥ 0). This handles unarmed or zero-armor edge cases without division.

---

### 4.2 Penetration vs. Armor Check

> **Scoping note**: This raw pen-vs-armor comparison (plus the Formula 4.1 glancing-angle penalty) governs **ricochet/glancing-angle geometry only** — it is superseded as the penetration gate by Formula 4.2a (rank-margin gate). Formula 4.2a, which incorporates the faceTierBonus term (front −1, side 0, rear +1), is the canonical penetration gate. Formula 4.2 / 4.1 remain the authoritative model for ricochet/glancing-angle behaviour feeding into 4.2a.

```
penetrates = (pen_effective >= armor_value)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `pen_effective` | int | 0–14 (0–11 base by class; up to 14 with APDS upgrade) | Formula 4.1 output | Effective penetration after angle penalty |
| `armor_value` | int | 0–8 | Tank Classes data file (per zone per class) | Armor rating of the struck zone |
| `penetrates` | bool | true / false | Calculated | Whether the round penetrates |

**Expected output**: Boolean. No partial penetration — a round either penetrates fully or is stopped entirely.

---

### 4.2a Rank-Margin Penetration Gate (canonical)

The canonical penetration gate (**AP shells only** — HEAT bypasses it, HE detonates on contact) compares the firing tank's **GunRank** plus the struck **faceTierBonus** against the target's effective **ArmorRank** (base minus any breach modifier). The faceTierBonus is load-bearing — it makes the **front a hard wall** and the **rear the soft spot**, closing the Rock-Paper-Scissors cycle. An acute-angle shot ricochets per Step 2 and never reaches this gate; a glancing shot applies its pen-vs-armor geometry (Formula 4.1 / 4.2) first, and the result feeds into this gate.

```
rank_margin         = gunRank + faceTierBonus − armorRank_effective
faceTierBonus       = front −1, side 0, rear +1
armorRank_effective = base ArmorRank − 1  (if that face is Breached; see §3.9)
penetrates          = (rank_margin >= 0)
```

**Net rule:** a face is penetrated ⟺ `(gunRank − armorRank) ≥ {front +1, side 0, rear −1}`. Front penetrates only a **strictly higher** rank (a same-class shot ricochets head-on); Side penetrates an **equal-or-higher** rank; Rear penetrates a gun **at most one rank below**. A gun **two ranks below** (Light vs Heavy) penetrates **no** face — except a rear plate already **Breached** (−1), which the otherwise-blocked gun can then exploit.

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `gunRank` | int | 1–3 | Tank Classes data file (Light 1, Medium 2, Heavy 3) | Firing tank's gun rank (per-class single value, 1–3 scale) |
| `faceTierBonus` | int | −1, 0, or +1 | Struck armor zone | front = −1, side = 0, rear = +1 — front is the strong face, rear the weak one |
| `armorRank_effective` | int | 0–3 | Tank Classes data file (Light 1, Medium 2, Heavy 3) minus breach modifier | Target's per-class base ArmorRank minus 1 if the struck face is currently Breached (§3.9); NOT per zone, NOT a 1–5 scale |
| `rank_margin` | int | −3 to 4 | Calculated | Negative → ricochet (terminal, 0 dmg); ≥ 0 → penetrates |
| `penetrates` | bool | true / false | Calculated | Whether the round penetrates (canonical gate) |

**Output**: Boolean. `rank_margin < 0` → ricochet, shot resolution ends. `rank_margin >= 0` → penetrates, proceed to Step 4.

**RPS cycle verification (Heavy as pivot):**
- Light vs. Heavy **front**: `1 + (−1) − 3 = −3` → ricochet ✓ (Heavy resists Light frontally)
- Light vs. Heavy **side**: `1 + 0 − 3 = −2` → ricochet ✓
- Light vs. Heavy **rear**: `1 + 1 − 3 = −1` → ricochet ✓ (a Light's gun cannot crack a Heavy at all by AP)
- Light vs. Heavy **rear (Breached)**: `1 + 1 − (3−1) = 0` → penetrates ✓ (the only way a Light hurts a Heavy — a plate a teammate already breached)
- Medium vs. Heavy **rear**: `2 + 1 − 3 = 0` → penetrates ✓ (a Medium can flank a Heavy)
- Heavy vs. Heavy **front**: `3 + (−1) − 3 = −1` → ricochet ✓ (same class cannot pen front; the mirror is decided by flanking)

**Replaces Formula 4.2 as the penetration decision.** Formula 4.2 / 4.1 supply the ricochet and glancing-angle geometry that feeds this gate; the faceTierBonus term in this formula is the canonical encoding of facing advantage.

---

### 4.2b Overmatch Damage Band

When a shot penetrates (rank_margin ≥ 0), the damage it deals is augmented by an OvermatchBonus derived from how decisively the gun outranks the armour. The overmatch calculation uses the BASE ArmorRank (ignoring any breach modifier) — the breach modifier is a gate-only guard and must not double-count into the damage band.

```
overmatchMargin = gunRank + faceTierBonus − base_armorRank
damage_applied  = baseDamage + OvermatchBonus(overmatchMargin)
```

**OvermatchBonus table:**

| overmatchMargin | OvermatchBonus |
|-----------------|----------------|
| ≤ 0 | +0 |
| 1 | +1 |
| ≥ 2 | +2 (hard cap) |

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `gunRank` | int | 1–3 | Tank Classes data file | Firing tank's gun rank (same value as Formula 4.2a) |
| `faceTierBonus` | int | −1, 0, or +1 | Struck armor zone | front=−1, side=0, rear=+1 (same as Formula 4.2a) |
| `base_armorRank` | int | 1–3 | Tank Classes data file | Target's per-class base ArmorRank — does NOT subtract breach (breach is gate-only) |
| `overmatchMargin` | int | −3 to 3 | Calculated | How far the shot exceeds base armour; clamped to bonus table |
| `baseDamage` | int | 2–5 | Tank Classes / ammo type | Round's base damage before overmatch |
| `damage_applied` | int | 2–7 | Calculated | Final damage applied to target HP; bounded below by baseDamage, capped at baseDamage + 2 |

**Output range**: `damage_applied` ∈ [baseDamage, baseDamage + 2]. The +2 hard cap is a **constraint, not a tuning knob** — it protects the Disabled-vs-Destroyed capture loop (see §3.3). Raising the cap risks Heavy overkill thresholds being exceeded by classes that should produce Disabled results.

**Worked examples:**

- **Heavy (baseDmg 5) vs. Light front**: GunRank 3, faceTierBonus −1, base ArmorRank 1 → overmatchMargin = 3−1−1 = 1 → OvermatchBonus +1 → `damage_applied = 5 + 1 = 6`.
- **Heavy (baseDmg 5) vs. Light rear**: GunRank 3, faceTierBonus +1, base ArmorRank 1 → overmatchMargin = 3+1−1 = 3 → capped at ≥2 → OvermatchBonus +2 → `damage_applied = 5 + 2 = 7`.
- **Medium (baseDmg 3) vs. Heavy rear**: GunRank 2, faceTierBonus +1, base ArmorRank 3 → overmatchMargin = 2+1−3 = 0 → OvermatchBonus +0 → `damage_applied = 3 + 0 = 3`.
- **Light (baseDmg 2) vs. Light side**: GunRank 1, faceTierBonus 0, base ArmorRank 1 → overmatchMargin = 1+0−1 = 0 → OvermatchBonus +0 → `damage_applied = 2 + 0 = 2`. *(A Light vs. a Heavy rear is `1+1−3 = −1` → ricochet at the gate; it never reaches the damage band.)*

> **Design note — upgrade/terrain delta principle (deferred P1 upgrade pass):** Any upgrade or terrain effect that changes the penetration GATE must be expressed as a ±GunRank / ±ArmorRank / faceTierBonus-equivalent delta. Raw ±pen/±armor numbers feed ONLY the Formula 4.1/4.2 glancing/ricochet geometry, not the rank-margin gate or the overmatch band.

---

### 4.3 Post-Penetration Damage and HP Update

```
hp_new = hp_current - damage_applied
excess_damage = damage_applied - hp_current   (only evaluated if hp_new < 0)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `hp_current` | int | 0–8 (8 = Heavy base HP) | Tank instance | Current HP before this shot |
| `damage_applied` | int | 2–7 | Formula 4.2b output | Damage after overmatch bonus (baseDamage + OvermatchBonus); range 2–7 (baseDamage 2–5, bonus 0–2) |
| `hp_new` | int | −7 to 6 | Calculated | HP after damage; negative triggers overkill check |
| `excess_damage` | int | 0–7 | Calculated | Damage beyond HP=0; used in Formula 4.4 |

**Expected output**: `hp_new` in range −(damage_applied) to (hp_current). If `hp_new > 0` the tank remains Active. If `hp_new = 0` evaluate overkill (excess = 0, never meets threshold — tank goes Disabled). If `hp_new < 0` evaluate overkill with `excess_damage`.

**Worked example — Heavy (baseDmg 5) vs. Light front (OvermatchBonus +2)**: `damage_applied = 7`. Light HP 3 → `hp_new = 3 − 7 = −4`. `excess_damage = 7 − 3 = 4`. Overkill threshold for Light = 2; `4 >= 2` → Destroyed (Light overkilled).

**Worked example — Light (baseDmg 2) vs. Heavy rear (OvermatchBonus +0)**: `damage_applied = 2`. Heavy HP 8 → `hp_new = 8 − 2 = 6`. Tank remains Active.

**HP normalization rule (sub-zero sentinel):**

- If `hp_new < 0` AND the Overkill check is NOT met: set `hp_current = 0` and transition the tank to Disabled. HP is never stored as a negative value EXCEPT the sentinel −1, which means Destroyed (set only by overkill, ammo detonation, push into cliff/deep water, or a finishing shot).
- If `hp_new < 0` AND the Overkill check IS met: set `hp_current = −1` and transition the tank to Destroyed.
- Therefore a Disabled tank always has `hp_current` exactly `0`, which is what the garage capture-eligibility check reads. No Disabled tank may have `hp_current < 0`.

**Disabled/overkill write-order — Step 3 vs. Step 4 interaction:** The Disabled state transition (HP → 0, overkill threshold NOT met) is committed after Step 4 fully resolves. An Ammo Detonation (§3.7) arises only from an overkill, which by definition already Destroys the target — so a Disabled result (HP exactly 0, or a sub-threshold lethal hit) **never** triggers a Detonation and is always capturable. There is no Step 4 crit roll that could supersede a Disabled outcome.

---

### 4.4 Overkill Threshold Check

```
overkill = (excess_damage >= overkill_threshold[class])
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `excess_damage` | int | 0–7 | Formula 4.3 output | Damage applied (post-overmatch) beyond HP=0 |
| `overkill_threshold[class]` | int | 2, 3, or 4 | Tank Classes data file | Per-class threshold: Light=2, Medium=3, Heavy=4 |
| `overkill` | bool | true / false | Calculated | true → Destroyed; false → Disabled |

**Example — Light tank target (threshold 2), HP=1, struck by Medium AP (baseDmg 3, OvermatchBonus +0 at front)**:
`damage_applied = 3`. `excess_damage = 3 − 1 = 2`. `overkill = (2 >= 2) = true` → Destroyed.

**Example — Heavy tank target (threshold 4), HP=2, struck by Light AP rear (baseDmg 2, OvermatchBonus +0)**:
`damage_applied = 2`. `excess_damage = 2 − 2 = 0`. `overkill = (0 >= 4) = false` → Disabled.

**Example — Heavy tank target (threshold 4), HP=2, struck by Heavy AP front (baseDmg 5, overmatchMargin 3+0−3=0, OvermatchBonus +0)**:
`damage_applied = 5`. `excess_damage = 5 − 2 = 3`. `overkill = (3 >= 4) = false` → Disabled. (Heavy cannot overkill Heavy from the front with base damage alone.)

**Example — Heavy tank target (threshold 4), HP=1, struck by Heavy AP front (baseDmg 5, OvermatchBonus +0)**:
`damage_applied = 5`. `excess_damage = 5 − 1 = 4`. `overkill = (4 >= 4) = true` → Destroyed.

---

### 4.5 Critical Hit Roll — Modified D6

> *(Crit roll formula removed by CD-COMBAT-NO-CRIT.)* There is no D6 roll, no modifier sum, and no crit table. The Ammo Detonation outcome is now determined entirely by the overkill threshold check (Formula 4.4) and the rack-empty precondition (§3.10). See §3.7 for the deterministic detonation rules.

---

### 4.6 Ricochet Penetration (Reflected Round)

A ricocheted AP round retains full base penetration on its reflection axis. The −40% penalty (Formula 4.1) applies only to glancing hits that do strike a tank, not to the reflected projectile itself.

```
pen_reflected = pen_base   (no modifier)
```

This is intentional: a round that ricochets off a wall angle travels along a new axis and strikes a new face at whatever angle that axis presents, which is then evaluated as a fresh perpendicular or glancing check on the new target.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| **Ammo Detonation vs. fire-death on HP=0** | Ammo Detonation (overkill + non-empty rack, or Fire Turn 3 + non-empty rack): hex Empty; crew Killed (S-1); 2 splash damage adjacent; no wreckage. A tank that dies while on Fire produces burning wreckage (2 turns, blocks axis and movement); crew already bailed; no splash damage. | Two distinct destruction paths with meaningfully different outcomes. Ammo Detonation removes the hex as a resource; a fire-death produces a usable burning obstacle. |
| **Chain detonation** | If an adjacent tank receives 2 splash damage from an Ammo Detonation and that damage, combined with its current HP context, meets its class overkill threshold, that tank also detonates **ONLY if its own rack is non-empty (precondition §3.10)**. A chained detonation on a non-empty rack resolves IDENTICALLY to a primary ammo detonation — the chained tank's HP is set to −1 (Destroyed), its hex is cleared to Empty (no wreckage), its crew are killed (S-1), and it deals 2 splash damage to its own adjacent tanks, which may chain further. **If the chained tank's rack is EMPTY, it does NOT detonate: it is simply Destroyed (HP = −1, cold wreckage, NO splash, crew on the standard crew-injury path — NOT S-1), and the chain STOPS at it** (no further splash propagates from that node). Resolve chain detonations recursively; each tank detonates at most once per chain event (maintain a visited set). Because a chain-resolved tank ends at HP = −1, it is Destroyed (uncapturable), never Disabled. | Deterministic cascades; all triggers are knowable in advance from HP values and positions. The empty-rack precondition (§3.10) is applied per link so a spent tank breaks the chain rather than exploding nothing. |
| **Crit roll 6+ on an empty rack** | `rack_empty = (ap_remaining + he_remaining + heat_remaining + apfsds_remaining == 0) = true`. The 6+ does NOT produce an Ammo Detonation. It degrades to an **ordinary Destroyed**: HP = −1, normal COLD wreckage (hex blocked 2 turns, not Empty), NO splash, NO chain. Crew route through the STANDARD deterministic injury path (crew-system.md), NOT the S-1 instant-Killed exception. | A rack with no live ammunition has nothing to cook off (§3.10). Degrades toward the less-catastrophic, fully-deterministic outcome; Determinism intact. |
| **Fire Turn-3 on an empty rack** | `rack_empty = true` at the end of Turn 3. The Turn-3 auto-detonation event does NOT fire. Fire continues to tick −1 HP/turn; the tank dies by HP depletion as an ordinary Destroyed (cold wreckage, standard crew path), or is extinguished before depletion. | A burning empty tank is not carrying ammunition to detonate (§3.10). The Fire status still kills by attrition; only the explosive event is suppressed. |
| **Chain through an empty-rack neighbour** | A neighbour splashed for lethal damage whose own `rack_empty = true` is Destroyed (cold wreckage, standard crew path) but does NOT detonate, so it emits NO splash of its own and the chain TERMINATES at it. A non-empty neighbour further along is unreached unless an independent detonation reaches it. Each link is evaluated independently against its own rack state; reuse the visited set. | The precondition (§3.10) is checked per link. An empty tank is a fire-break in the cascade — a knowable, deterministic consequence of how the player or AI spent that tank's ammo. |
| **Ricochet into a wall (no target on reflection axis)** | Round is lost with no effect. No wall damage from AP ricochet. | AP does not destroy walls; only HE does. Tactical use is corner-bounce to rear arcs, not wall destruction. |
| **Ricochet off a wall hex** | The wall face acts as a reflective surface. Resolve reflection axis geometry identically to a tank-face ricochet, then evaluate the new axis for any tank. The wall itself is not damaged. | Consistent reflection model; wall material does not absorb AP. |
| **Suppression and Track Damaged simultaneously** | The MP penalty does **not** stack: −1 MP total (floor 0), not −2. Ambush is still blocked by Suppression. | Non-additive cap means no amount of concentrated control fire can strip more than one turn's worth of movement (the prototype's boolean form carries over: `mpDebuff = Suppressed \|\| TrackDamaged`). |
| **Fire status re-applied while already burning** | Burn counter resets to Turn 1. The HP tick remains active. The tank does not gain extra HP loss for the turn the fire is refreshed. | Prevents confusion about multi-turn fire interactions; simpler to implement and track. |
| **HE rear hit on an already-burning target** | Target remains burning; the burn counter is reset to Turn 1 (as per re-application rule). The HE round does not produce a second simultaneous Fire status. | One Fire status instance per tank. |
| **Push into burning hex** | Target gains Fire status (deterministic). If target already has Fire status, burn counter resets to Turn 1. | Consistent with re-application rule. |
| **Push chain — terminal tank has wall behind it** | The terminal tank in the chain takes 2 damage; pusher (the intermediate chain tank) takes −1 HP recoil; nobody moves. Intermediate tanks in the chain do not take damage unless the chain anchor tank's result explicitly deals damage to them. | Chain push resolves recursively; only the terminal collision deals recoil damage to the tank that initiated the final push. |
| **Simultaneous Ammo Detonation splashes** | Resolve all detonations that were triggered by the original shot first, then evaluate which adjacent tanks received splash damage. Process chain detonations in distance order (nearest first) to prevent double-counting. | Deterministic ordering prevents ambiguity in simultaneous detonation resolution. |
| **Pen_effective = 0 vs. armor_value = 0** | `penetrates = (0 >= 0) = true`. Shot penetrates. | Avoids a hardcoded special case for zero-armor targets; formula is consistent. |
| **HP = 0 tank pushed into cliff** | Disabled tank transitions to Destroyed; hex is cleared. The push resolution still proceeds even though the tank was already at HP=0. | A Disabled tank can be destroyed by environmental push; it is still physically on the map as an obstacle until destroyed. |
| **HE round vs. any target** | HE has no penetration gate and deals **0 direct HP** regardless of armor. It applies its face-based control status (front → Ambush Blocked, side → Track Damaged, rear → Fire) and nothing else. It cannot Disable, Destroy, or finish a tank by itself. | HE is a control shell (CD-COMBAT-HE-CONTROL); it trades all direct lethality for guaranteed, armor-agnostic tempo denial. |
| **Pushing an ambusher** | If the precondition is met, the ambusher is displaced (the pusher advancing into its vacated hex) and **loses Ambush** (held shot dropped, unfired). No weight bonus for being in Ambush. Being pushed never fires the ambusher's own held shot. A pinned (non-displacing) push leaves Ambush intact. | Push is a legitimate ambush-breaker; a shove is not an enemy crossing the ambusher's line, so its overwatch does not fire at the pusher. |
| **Push carries an enemy across an ally's denial line** | The watching allied ambusher fires its held reaction at the crossing (destination) hex; struck face by the pushed tank's actual geometry (facing unchanged). Order: displace → crossing check → reaction. | Reuses crossing-fire; push-into-overwatch is an intended combo. |
| **Chain push across an overwatch line** | Each displaced enemy in the chain is tested for a crossing independently. A given watching ambusher fires at most one held shot. | Consistent with the hold-your-shot single-interrupt model. |
| **Driver Ace Instinct used against a chain push** | The escape applies to the tank that has the ability. That tank escapes with a free 1-hex shift before the push resolves. Subsequent chain push logic evaluates the new hex state after the shift. | Instinct is individual to the tank; it does not halt the chain for other tanks. |

---

## Dependencies

| System | Direction | Nature of Dependency | Specific Elements |
|--------|-----------|---------------------|-------------------|
| `design/gdd/tank-classes.md` | Combat depends on Tank Classes | Data dependency | Per-class armor zone values, base pen, base damage, carry counts, weight values, ammo switch MP cost, MP budgets, HP values, overkill thresholds |
| `design/gdd/terrain.md` | Combat depends on Terrain | Data dependency + Rule dependency | Hill hex flag (terrain modifiers per terrain.md), forest HE/HEAT axis screen (kinetic AP/APFSDS pass), shallow/deep water (extinguish + movement), cliff hex (push → instant Destroy), trench (push weight modifier), anti-tank ditch (push stall duration), minefield (push destination trigger), smoke (axis sight-blocking), cover stacking modifiers |
| `design/gdd/turn-structure.md` | Combat depends on Turn Structure | Rule dependency + State trigger | Reaction Fire window and Ambush declaration rules, end-of-turn phase for Fire HP tick and burn counter; push-induced crossings trigger a held reaction (§3.6) |
| `design/gdd/crew-system.md` | Combat depends on Crew | Rule dependency | Gunner Sniper (side hit → rear crit), Gunner Destroyer (HE destroys walls), Gunner Killer (detonation splash radius +1), Driver Ace Instinct (push escape); supply cost deduction for permanent status repairs |
| `design/gdd/upgrades-synergies.md` | Combat depends on Upgrades | Data dependency + Rule dependency | APDS (pen modifier), Long Barrel (pen/range modifier), Ram (push weight rule), Fortress (armor modifier), Hunter (crit/targeting modifier — see upgrades GDD) |
| Turn Structure | Turn Structure depends on Combat | State trigger + Ownership handoff | Fire status burn counter and HP tick are owned by Combat, triggered by end-of-turn phase managed by Turn Structure |
| Terrain | Terrain depends on Combat | State trigger | HE rounds triggering wall destruction notify Terrain to update hex passability and axis-blocking state |

---

## Tuning Knobs

All values listed here must be stored in external data files under `assets/data/` and never hardcoded in source. The "Current Value" column reflects the design target at the time of this document.

### Feel Knobs (moment-to-moment experience)

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|----------|-------------------|-------------------|
| `ap_pen_base_medium` | 6 | 4–8 | Feel | Easier to penetrate most armor; reduces need for flanking | Requires flanking to be viable against many targets |
| `heat_pen_bonus` | +1 rank | 0–2 | Feel | HEAT gates deeper on every face; trivializes more armor tiers | HEAT approaches AP; its fire-on-pen matters less |
| `apfsds_pen_bonus` | +1 rank | 0–2 | Feel | APFSDS gates deeper on every face; pass-through follow-through more reliable | APFSDS approaches AP; pass-through follow-through rarer |
| `heat_min_damage` | 1 | 0–2 | Feel | Guarantees a bigger floor on a HEAT/APFSDS penetration | HEAT/APFSDS penetration can chip for very little |
| `ap_damage_base_medium` | 3 | 2–4 | Feel | Shorter TTK; fewer shots to disable | Longer TTK; more tactical turns before resolution |
| `heat_damage_base` | 3 | 2–4 | Feel | Higher HEAT/APFSDS damage; penetrations hit harder | Reduces HEAT/APFSDS utility vs. well-armored targets |

### Curve Knobs (progression and scaling)

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|----------|-------------------|-------------------|
| `ricochet_pen_penalty` | 0.40 (40%) | 0.25–0.55 | Curve | Glancing hits deal less damage; flanking more rewarding | Glancing hits approach direct hits; angle less meaningful |
| `overkill_threshold_light` | 2 | 1–3 | Curve | Harder to overkill Light tanks; more Disabled results | Easier to overkill Light tanks; fewer capture opportunities |
| `overkill_threshold_medium` | 3 | 2–4 | Curve | Harder to overkill Medium | Easier to overkill Medium |
| `overkill_threshold_heavy` | 4 | 3–5 | Curve | Very hard to overkill Heavy; Heavy almost always Disabled | Heavy more often Destroyed; reduce capture viability |
| `fire_hp_tick_per_turn` | 1 | 1–2 | Curve | Faster burn-down; extinguish pressure higher | Would require value of 0 to be non-functional; min=1 |
| `ammo_detonation_splash_damage` | 2 | 1–3 | Curve | Wider chain detonation risk; positioning more punishing | Chain detonation rare even with adjacent tanks |
| `push_recoil_damage_to_pusher` | 1 | 0–2 | Curve | Pushes into walls more costly for pusher | Pinned pushes have no cost to pusher |

### Gate Knobs (pacing and access)

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|----------|-------------------|-------------------|
| `fire_auto_detonate_turn` | 3 | 2–4 | Gate | More turns before mandatory detonation; more time to extinguish | Forced detonation sooner; extinguish window tighter |
| `extinguish_cost` | Action Token | Token / free-but-blocks-movement | Gate | Not a scalar — an enum of two shapes. **Token** (current, 2026-07-30): dousing costs the turn's shot, so Fire is a real threat and shallow water becomes the premium answer. **Free-but-blocks-movement** (the pre-2026-07-30 shape, minus its AP price): dousing is always affordable and Fire is much weaker | Same — see the Fire-balance Open Question in `turn-structure.md` |
| `ammo_carry_ap` | 5 | 4–7 | Gate | More AP shots per battle; dry-out arrives later, weakening §3.10 detonation-safe play and ammo-switching pressure | Fewer shots; dry-out (and §3.10 detonation-immunity) arrives sooner; ammo choice more critical. Floor 4: below this, AP shortage constrains play from round 1 rather than the back third |
| `ammo_carry_he` | 3 | 2–4 | Gate | More HE available; face-based control (ambush denial / track / fire) more accessible | HE scarcity; players save control shots for key moments |
| `ammo_carry_heat` | 2 | 1–3 | Gate | More HEAT available; deep-pen + fire-on-penetration more common | HEAT very scarce; reserved for critical penetrations |
| `ammo_carry_apfsds` | 2 | 1–3 | Gate | More APFSDS available; deep-pen + pass-through follow-through more common | APFSDS very scarce; reserved for skewer shots |
| `ammo_switch_cost_non_medium` | 1 MP | 0–2 MP | Gate | More costly to switch; pre-game loadout decision more locked in. At 2 MP only the Light can switch and still move at all, and the Heavy cannot switch except via the difficult-entry-style whole-budget spend | Free switching removes loadout strategy and erases the Medium's identity waiver |
| `push_chain_reaction_ap_cost` | — (void 2026-07-12) | — | — | VOID: the push-defense reserve was tied to the removed Reaction AP. A provisional re-key to an Ambush-stance weight bonus was itself dropped 2026-07-12 — push now **breaks** Ambush on displacement instead (§3.6). There was no AP to reserve, and after 2026-07-30 there is no AP at all | Same |
| `disabled_passthrough_cost_light` | +1 MP | 1–2 MP | Gate | Passing through a disabled tank more expensive; at 2 MP a 3-MP Light spends most of its turn on the transit | Light tanks pass through freely; positioning exploit risk |

> **Note — supply repair costs (CD-COMBAT-NO-CRIT)**: The Track Damaged and Gun Damaged statuses are REMOVED (they were crit-roll results). They no longer exist as combat outputs, so the garage supply-repair sink that consumed them (−2 each in `garage-supply.md`) has lost its input — the garage repair economy needs a separate rework (flagged in `garage-supply.md`).

### Constraints (NOT tunable)

The following values are design constraints that protect interlocking system invariants. They must NOT be exposed as tuning knobs in `assets/data/` or modified during balance passes without a full cross-GDD impact review.

| Constraint | Value | Protected Invariant |
|-----------|-------|---------------------|
| Overmatch damage cap | +2 maximum | Protects overkill-threshold-based Disabled/Destroyed split; raising cap risks classes that should produce Disabled (capturable) results crossing overkill thresholds |
| Breach ArmorRank modifier | −1 per face | A single −1 ensures Light still ricochets Breached Heavy front (`1+0−(3−1)=−1`); a −2 would break this |
| Breach stacking | No stacking (max −1 per face) | Same as above; stacking would collapse the class identity of Heavy vs. Light |
| Breach scope | Gate only (Formula 4.2a); Formula 4.2b uses base ArmorRank | Prevents breach from amplifying the damage band; keeps breach as a positional advantage rather than a damage multiplier |

---

## Acceptance Criteria

### Functional Criteria (does the system do the right thing?)

- [ ] **Axis check**: A shot declared along any of the six hex axes correctly identifies the struck armor zone on the target based on target facing. Invalid axes (off-grid) are rejected at declaration.
- [ ] **Ricochet — AP acute**: An AP round fired at an angle >60° to the struck face does not deal damage to the target tank and travels along the correct reflection axis.
- [ ] **Ricochet — AP glancing**: An AP round fired at ~45° applies exactly `floor(pen_base * 0.60)` effective penetration (not the base value).
- [ ] **Ricochet — HE/HEAT/APFSDS**: HE, HEAT, and APFSDS rounds never ricochet; they always resolve on the first tank contacted (HEAT/APFSDS non-penetration = dead stop).
- [ ] **Penetration gate (rank-margin, Formula 4.2a)**: A shot with `rank_margin = gunRank + faceTierBonus − armorRank_effective < 0` deals zero damage (ricochet). A shot with `rank_margin >= 0` penetrates and deals `damage_applied = baseDamage + OvermatchBonus(overmatchMargin)` (Formula 4.2b). The raw `pen_effective >= armor_value` check (Formula 4.2) is used only for ricochet/glancing-angle geometry, not as the penetration decision.
- [ ] **Overmatch damage band (Formula 4.2b)**: A penetrating shot where `overmatchMargin = gunRank + faceTierBonus − base_armorRank` is 0 deals exactly `baseDamage`; margin 1 deals `baseDamage + 1`; margin ≥ 2 deals `baseDamage + 2` (hard cap). The cap cannot be exceeded by any combination of rank values.
- [ ] **Breach — application**: A face that is penetrated is flagged Breached for the remainder of the battle and persists to campaign save.
- [ ] **Breach — gate effect**: A Breached face uses `armorRank_effective = base ArmorRank − 1` in Formula 4.2a. Light still ricochets a Breached Heavy front (`1+0−2 = −1 < 0`).
- [ ] **Breach — no stacking**: A second penetration on an already-Breached face does not reduce `armorRank_effective` below `base ArmorRank − 1`.
- [ ] **Breach — gate-only**: The −1 breach modifier does NOT apply to `base_armorRank` in Formula 4.2b; overmatch damage is unchanged by breach.
- [ ] **Breach — UI**: Breached faces show a distinct icon in the target overlay. The targeting panel labels the −1 as `"Breached (−1 ArmorRank)"` when computing penetration predictions.
- [ ] **Overkill vs Disabled write-order**: A shot to exactly HP 0 (or a sub-threshold lethal hit) → Disabled (capturable) and never detonates; an overkill (excess ≥ threshold) → Destroyed, and if the rack is non-empty that overkill IS an Ammo Detonation. No crit roll is involved.
- [ ] **Overkill — Light**: A shot dealing excess damage ≥ 2 against a Light tank produces a Destroyed result, not Disabled.
- [ ] **Overkill — Heavy**: A shot dealing excess damage ≥ 4 against a Heavy tank produces a Destroyed result; excess damage of 3 produces Disabled.
- [ ] **No crit roll**: No shot ever triggers a D6 or crit roll — combat is fully deterministic (CD-COMBAT-NO-CRIT).
- [ ] **Ammo Detonation — deterministic trigger**: A shot that overkills a target (excess ≥ class threshold → Destroyed) whose rack is non-empty fires an Ammo Detonation (splash + chain). A hit to exactly 0 / sub-threshold (Disabled) never detonates; an overkill on an empty rack is an ordinary cold Destroyed.
- [ ] **HEAT fire-on-penetration**: A HEAT round that penetrates a target which survives as Active sets it on **Fire** (any face; deterministic). It applies no other status, and does NOT pass through — it stops at the penetrated tank. A HEAT hit that Disables/Destroys the target sets no fire (a wreck cannot burn).
- [ ] **APFSDS no status**: An APFSDS round applies no status effect of any kind (deterministic).
- [ ] **APFSDS pass-through**: An APFSDS round that penetrates its target continues along the firing axis at unchanged gun rank and resolves against the one next living tank (single pass — it cannot pass through, ricochet, or chain again). A detonation on the pierced tank does not stop the round. If no tank lies beyond, the round is spent.
- [ ] **HE directional status**: An HE hit deals **0 direct HP** and applies a status by struck face — front → Ambush Blocked, side → Track Damaged (−1 MP next round, floor 0), rear → Fire (deterministic, no roll, no penetration gate).
- [ ] **HE no direct kill**: An HE round can never Disable, Destroy, or finish a tank by itself (0 direct HP).
- [ ] **Ammo Detonation — hex cleared**: Ammo Detonation produces a hex Empty result; no wreckage is placed; the hex is immediately passable.
- [ ] **Ammo Detonation — crew killed**: Crew of an **actual** detonated tank (rack non-empty per §3.10) are flagged Killed (not Bailed). An overkill or Fire-Turn-3 kill on an **empty** rack does NOT flag crew Killed via S-1 — those crew route through the standard crew-injury path (crew-system.md).
- [ ] **Ammo Detonation — splash and chain**: Two adjacent tanks each receive 2 damage from the same detonation. A chain detonation triggers if the splash damage meets the adjacent tank's overkill threshold against its current HP **AND that tank's rack is non-empty (§3.10)**.
- [ ] **Empty-rack precondition (§3.10)**: With `ap_remaining + he_remaining + heat_remaining + apfsds_remaining == 0`, an overkill kill degrades to an ordinary Destroyed (HP = −1, COLD wreckage not Empty hex, no splash, no chain, crew on standard path). The detonation does NOT fire.
- [ ] **Empty-rack Fire Turn-3**: A tank still burning at Turn 3 with an empty rack does NOT auto-detonate; it continues to lose 1 HP/turn and dies by depletion (ordinary Destroyed) unless extinguished.
- [ ] **Empty-rack chain break**: A neighbour splashed for lethal damage whose own rack is empty is Destroyed (cold wreckage, standard crew path) without detonating; it emits no splash and the chain terminates at it. Each chain link is evaluated against its own `rack_empty`.
- [ ] **HE cannot finish a Disabled tank**: An HE shot on a Disabled tank deals 0 HP and leaves it Disabled (it does not Destroy it or produce wreckage).
- [ ] **AP/HEAT/APFSDS kill on Disabled tank**: An AP, HEAT, or APFSDS finishing shot on a Disabled tank produces cold wreckage (blocks hex 2 turns); a tank that dies while on Fire produces burning wreckage.
- [ ] **Fire — burn tick**: A burning tank loses exactly 1 HP at the **Phase 2 fire tick** (turn-structure rule 14) of each round while Fire status is active. Under IGOUGO there is no per-unit "own turn" tick — every fire effect is a Phase-2 end-of-round event.
- [ ] **Fire — auto-detonation Turn 3**: A tank still burning at the **third Phase-2 fire tick** of its fire (not extinguished) triggers Ammo Detonation in that same Phase 2.
- [ ] **Extinguish — token cost, does not end turn, does not block movement**: Extinguishing spends the Action Token, clears Fire, does NOT end the turn, and does NOT block movement — the tank may still spend all its MP. It cannot fire or ambush that activation. It is offered only while the tank is burning.
- [ ] **Extinguish — shallow water free**: Entering a shallow water hex extinguishes Fire immediately with **no token cost** beyond the move itself (Light 1 MP, Medium/Heavy 2 MP entry); shallow water is passable to every class, and a 1-MP Heavy may enter it as its first move via the difficult-entry guarantee. A tank that douses this way may still fire that turn. *(Planned — not in the vertical slice.)*
- [ ] **Push precondition**: A push declaration is rejected if `pusher_weight − target_weight < 1` (after all modifiers).
- [ ] **Push — free back hex**: Target is displaced 1 hex and the pusher advances into the vacated hex; both keep their facing and neither takes an AP debuff (push inflicts no Disoriented/tempo penalty).
- [ ] **Push — wall back hex**: Target takes 2 damage; pusher takes −1 HP; neither moves.
- [ ] **Push — cliff/deep water**: Target transitions to Destroyed regardless of current HP or state.
- [ ] **Push — chain**: A push into a lighter tank behind the target initiates a recursive chain push resolving in order.
- [ ] **Suppression — no Ambush**: A suppressed tank cannot enter Ambush mode (and therefore cannot declare Reaction Fire) for 1 turn. Suppression applies to all enemy tanks adjacent to the impact hex of any Heavy tank shot.
- [ ] **Ammo switch cost**: Non-Medium classes pay 1 MP per ammo type switch; Medium switches for 0 MP. No class ever pays an Action Token to switch, and no class is ever prevented from firing by having switched.
- [ ] **Push spends the Action Token**: a tank that pushes cannot also fire or declare Ambush in the same activation; a tank that has fired cannot push. Push remains unaffected by range and fire axis.
- [ ] **Status MP debuffs floor at 0 and never touch the token**: a tank reduced to 0 MP by Suppression and/or Track Damaged still fires or ambushes normally; the two debuffs do not stack (−1 MP total).
- [ ] **Hull rotation costs 1 MP and turret rotation is free**: rotating the turret never consumes MP or the token, at any time, for any class; rotating the hull always costs 1 MP except the Light's first rotation each turn.
- [ ] **No hardcoded values**: All numeric values (pen, damage, armor, carry counts, thresholds, costs) are read from data files in `assets/data/`, not from source code literals.

### Experiential Criteria (does the system feel right?)

- [ ] **Determinism is legible**: In a five-player playtest, all players can correctly predict the outcome of a given shot (hit/no-hit, penetrate/bounce, crit-eligible/not) before it is resolved, given knowledge of facing and position.
- [ ] **Ricochet is discoverable**: At least one playtest player (without reading the rulebook) discovers and executes a tactical corner-bounce AP shot within the first three sessions.
- [ ] **Fire creates tension, not frustration**: Players with a burning tank report feeling urgency and having a clear decision (extinguish vs. move) rather than helplessness. Collected in post-session survey.
- [ ] **Overkill rule is understood**: Players learn to select lower-damage attackers to preserve capture opportunities within the first two sessions, without being explicitly told.
- [ ] **Crit results feel earned**: Players report crits feel like consequences of tactical decisions (exposing a rear arc, letting a tank burn) rather than luck, in post-session qualitative notes.
- [ ] **Push is a tactical option, not a dominant strategy**: In five sessions of balanced play, no single player wins more than 60% of games using push as their primary damage strategy without adaptation from opponents.

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| AP penetration | Shell impact flash on armor face; HP bar update | Sharp crack + ricochet-off metallic ping (no penetration) or dull thud (penetration) | MVP |
| AP ricochet | Spark trail along reflection axis | High-pitched metal deflect sound | MVP |
| HE detonation | Explosion sprite at target hex; AoE ring indicator | Explosion boom + secondary blast debris | MVP |
| HEAT penetration | Narrow jet flash + ignition flare on armor face | High-frequency jet burn sound | MVP |
| APFSDS penetration / pass-through | Kinetic spark + downrange through-streak | Sharp supersonic crack | MVP |
| Fire status applied | Flame sprite on tank; distinct color overlay | Crackling fire loop | MVP |
| Fire extinguish | Smoke puff animation | Hissing steam sound | MVP |
| Ammo Detonation | Large explosion replacing tank; hex cleared | Massive detonation; rumble | MVP |
| Push displaced | Tank slides one hex; dust trail | Grinding metal + impact thud | MVP |
| Push pinned — wall | Tank impact shake; sparks on wall face | Heavy crunch + recoil grunt | MVP |

---

## Game Feel

### Feel Reference

Target feel: **Panzer Corps / Battle Isle** hex combat for shot resolution legibility — outcomes are communicated cleanly and read as fair. For crit results: the moment of an Ammo Detonation should feel like **World of Tanks' ammo rack detonation** — a spectacular, consequential event that validates the tactical decision that led to it.

Anti-reference: NOT the dice-roll opacity of classic *Squad Leader* board game variants where the outcome feels arbitrary from the player's perspective.

### Input Responsiveness

Iron Hex is turn-based; input response latency is not a real-time concern. However, shot resolution animation must complete within a budget that maintains player engagement.

| Action | Max Resolution Animation Duration | Notes |
|--------|-----------------------------------|-------|
| Shot resolution (non-crit) | 1.5 seconds | Includes projectile travel + impact feedback |
| Shot resolution (crit) | 2.5 seconds | Includes crit result reveal |
| Ammo Detonation | 3.0 seconds | Full explosion + chain resolve |
| Push resolution | 1.5 seconds | Displacement animation + status apply |

### Weight and Responsiveness Profile

- **Weight**: Heavy and deliberate. Shot resolution is an event, not a click. Each resolved shot is the product of a planned tactical sequence.
- **Player control**: Maximum control at declaration time; none during resolution. The player makes all meaningful decisions before the shot travels.
- **Snap quality**: Crisp and binary — penetrates or it does not; detonation or it does not. No partial outcomes.
- **Failure texture**: When a shot bounces or fails to penetrate, the cause is visually legible (ricochet spark on correct face angle, no-pen thud on thick armor). Players should be able to say immediately why it failed.

### Feel Acceptance Criteria

- [ ] Players can narrate what just happened after watching a shot resolution animation, without reading a log.
- [ ] Ammo Detonation animations are described as "satisfying" or "dramatic" in playtest notes, not as "confusing" or "unfair."
- [ ] No playtest participant describes a ricochet outcome as "random" after three sessions.

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Target armor zone (highlighted) | Target hex overlay, facing-relative | On targeting cursor hover | During fire declaration |
| Effective penetration vs. armor | Targeting info panel | On targeting cursor hover | During fire declaration |
| Penetration outcome prediction | Targeting info panel ("Will penetrate / Will bounce") | On targeting cursor hover | During fire declaration |
| Active status effects | Tank info panel + icon stack above tank sprite | On status change | Always when tank is selected |
| Burn counter (Fire status) | Fire icon with turn count overlay | Each turn start | When tank has Fire status |
| Ammo Detonation alert | Center screen pop-up, 2 seconds | On detonation resolution | When an overkill detonation fires |
| Push outcome prediction | Push declaration overlay | On push declaration | During push declaration |
| Ammo carry counts | Tank action bar | On ammo use / switch | Always |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Per-class armor zone values | `design/gdd/tank-classes.md` | `armor_zone_values[class][zone]` | Data dependency |
| Per-class base penetration | `design/gdd/tank-classes.md` | `pen_base[class][ammo_type]` | Data dependency |
| Per-class base damage | `design/gdd/tank-classes.md` | `damage_base[class][ammo_type]` | Data dependency |
| Per-class HP | `design/gdd/tank-classes.md` | `hp_max[class]` | Data dependency |
| Per-class weight | `design/gdd/tank-classes.md` | `weight[class]` | Data dependency |
| Per-class overkill threshold | `design/gdd/tank-classes.md` | `overkill_threshold[class]` | Data dependency |
| Ammo carry counts (uniform across classes) | `design/gdd/combat-system.md` §3.3/§3.4 | `ammo_carry[ammo_type]` (AP 5 / HE 3 / HEAT 2 / APFSDS 2) | Self / data |
| Hill hex high-ground flag | `design/gdd/terrain.md` | Hill hex `is_high_ground` property | Data dependency |
| Forest HE/HEAT axis screen | `design/gdd/terrain.md` | Forest hex screens HE/HEAT along the fire axis; kinetic AP/APFSDS pass; no cover, no LOS block | Rule dependency |
| Shallow/deep water definition | `design/gdd/terrain.md` | Water hex `water_depth` classification | Rule dependency |
| Cliff hex instant-destroy rule | `design/gdd/terrain.md` | Cliff push destination rule | Rule dependency |
| Trench push weight modifier | `design/gdd/terrain.md` | Trench `push_weight_bonus` | Rule dependency |
| Anti-tank ditch stuck duration | `design/gdd/terrain.md` | Anti-tank ditch `stuck_turns` | Data dependency |
| Smoke axis sight blocking | `design/gdd/terrain.md` | Smoke hex `blocks_sight_axis` rule | Rule dependency |
| Reaction Fire / Ambush window | `design/gdd/turn-structure.md` | Ambush declaration rule | Rule dependency |
| End-of-turn fire spread phase | `design/gdd/turn-structure.md` | End-of-turn phase sequence | State trigger |
| High-ground line-of-fire | `design/gdd/terrain.md` | Hill `is_high_ground` elevation delta | Rule dependency |
| Gunner Sniper skill | `design/gdd/crew-system.md` | Sniper skill: side hit → rear crit | Rule dependency |
| Gunner Destroyer skill | `design/gdd/crew-system.md` | Destroyer skill: HE destroys walls | Rule dependency |
| Gunner Killer skill | `design/gdd/crew-system.md` | Killer skill: detonation splash radius | Rule dependency |
| Driver Ace Instinct | `design/gdd/crew-system.md` | Ace Instinct: push escape ability | Rule dependency |
| Supply cost for repairs | `design/gdd/crew-system.md` | Supply resource: `repair_supply_cost` | Data dependency |
| APDS upgrade pen modifier | `design/gdd/upgrades-synergies.md` | APDS `pen_modifier` | Data dependency |
| Long Barrel upgrade | `design/gdd/upgrades-synergies.md` | Long Barrel `pen_modifier`, `range_modifier` | Data dependency |
| Ram upgrade (Heavy Slot 2B) | `design/gdd/upgrades-synergies.md` | Ram: push equal-weight rule | Rule dependency |
| Fortress upgrade armor modifier | `design/gdd/upgrades-synergies.md` | Fortress `armor_modifier` | Data dependency |
| Hunter upgrade | `design/gdd/upgrades-synergies.md` | Hunter: crit/targeting modifier | Rule dependency |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does HE AoE deal full `he_damage_base` (4) to adjacent hexes, or a reduced splash value? | game-designer | — | **Superseded 2026-07-03 (CD-COMBAT-HE-CONTROL):** HE was repurposed into a control shell dealing **0 direct HP** — there is no HE AoE damage. HE wall/obstacle destruction remains a planned ability (open sub-question: does it hit a single blocker hex or a radius?). |
| Which is the canonical penetration gate — raw pen-vs-armor (Formula 4.2) or rank-margin (Formula 4.2a)? | game-designer | Before combat resolution is implemented | Resolved 2026-06-06: **Formula 4.2a (rank-margin) is the canonical gate.** Formula 4.2 / 4.1 are demoted to ricochet/glancing-angle geometry only, feeding into 4.2a. |
| Does the Cover modifier from Disabled tank (+2 side cover) stack with terrain cover? If so, what is the cap? | game-designer | Before terrain GDD is finalized | Pending |
