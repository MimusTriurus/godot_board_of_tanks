# Combat System

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-05-30
> **Last Verified**: 2026-05-30
> **Implements Pillar**: Determinism

## Summary

The Iron Hex combat system resolves every shot through a four-step deterministic pipeline — axis alignment check, ricochet evaluation, penetration comparison, and conditional critical-hit roll — with no hit-roll RNG. Outcomes are fully predictable from geometry and facing, rewarding tactical positioning over luck. The only randomness is a D6 critical-hit table triggered only by specific, knowable conditions.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Tank Classes, Terrain`
> **Last Reconciled**: 2026-06-06 — prototype-faithful model restored (faceTier term, Formula 4.2b, §3.9 breach)

---

## Overview

Iron Hex combat is a fully deterministic, hex-grid gunnery system. Each shot travels along one of six fixed hex axes and resolves through four sequential steps: axis alignment check (which armor zone is struck), ricochet evaluation (angle-of-incidence for AP rounds), penetration comparison (projectile pen vs. zone armor value), and a conditional D6 critical-hit roll. There is no RNG for whether a shell hits — shots either travel along a valid fire axis or they do not. The three projectile types (AP, HE, HEAT) interact differently with armor angles and terrain. Tanks exist in one of three states (Active, Disabled, Destroyed) and accumulate status effects from combat events. Push mechanics resolve displacement between tanks using weight comparisons, with terrain at the destination hex determining the outcome. Every number in the system is data-driven; no balance value is hardcoded.

---

## Player Fantasy

The player should feel like a cold, calculating commander who reads the battlefield like a diagram. Combat in Iron Hex is not about reflexes or luck — it is about geometry. The satisfying moment is recognizing that an enemy's rear arc is exposed three hexes away, knowing with certainty that an AP round fired from that axis will penetrate and likely trigger a crit roll, and then executing that plan flawlessly. When a crit lands it feels earned, not fortunate, because the player manufactured the conditions.

Secondarily, the player experiences the tension of a ticking clock around the Fire status: each burning turn is a countdown that can be defused (at positional cost) or ignored (risking ammo detonation). This creates a known, communicable threat that both players can plan around, reinforcing the determinism pillar.

Target MDA aesthetics: **Challenge** (mastery of geometry and facing logic), **Discovery** (learning ricochet paths, dead zones, and crit triggers), **Fantasy** (commanding tanks with surgical precision).

---

## Detailed Design

### 3.1 Core Rules — Four-Step Shot Resolution

Every attack follows these four steps in strict sequence. A step that produces a terminal result (ricochet, no penetration) stops resolution immediately; subsequent steps are not evaluated.

**Step 1 — Axis Check**

1. The firing tank's barrel points along exactly one of the six hex axes of the firing hex. Shots travel only along hex axes; there is no free aiming.
2. Determine the target hex relative to the firing hex. If the target hex does not lie on the same hex axis as the barrel, the shot is illegal and cannot be declared. The player must rotate the hull or turret before firing.
3. Determine which armor zone of the target tank is struck based on the angle between the incoming axis and the target tank's facing direction. Zones are defined in Section 3.2.
4. Record the struck zone's armor value (per-class values in `design/gdd/tank-classes.md`).

**Step 2 — Ricochet Check (AP only; skip for HE and HEAT)**

5. Compute the angle of incidence between the incoming axis and the struck armor face:
   - **Perpendicular (0°)**: direct hit — proceed to Step 3 with full penetration value.
   - **Glancing (~45°)**: proceed to Step 3 with penetration reduced by 40% (rounded down).
   - **Acute (>60°)**: ricochet — the projectile does not strike this tank. Reflect the projectile along the reflection axis (see Section 3.4 — Ricochet Mechanics) and re-evaluate Step 1 for any tank on the new axis. If no tank is on the reflection axis, the round is lost with no effect.
6. HE rounds: skip this step entirely; proceed directly to Step 3.
7. HEAT rounds: skip this step entirely; proceed directly to Step 3. HEAT penetrates regardless of angle.

**Step 3 — Penetration Check**

> The canonical penetration decision uses the **rank-margin gate (Formula 4.2a)**: `rank_margin = gunRank + faceTier − armorRank_effective ≥ 0` penetrates (faceTier: front=0, side=1, rear=2). The raw pen-vs-armor comparison (Formula 4.2) is retained for ricochet/glancing-angle geometry only and feeds into 4.2a.

8. Compare the effective penetration value of the round against the struck zone's armor value:
   - **Effective penetration > armor value**: shell penetrates. Proceed to Step 4.
   - **Effective penetration = armor value**: shell penetrates. Proceed to Step 4.
   - **Effective penetration < armor value**: shell is stopped. No damage is dealt. Shot resolution ends.
9. On penetration, apply the round's base damage to the target tank's HP.
10. If the target HP drops to exactly 0, the tank transitions to Disabled state (see Section 3.2).
11. If the target HP drops below 0, evaluate the Overkill Rule (see Section 3.3).

**Step 4 — Critical Hit Roll (conditional)**

12. A D6 is rolled if and only if at least one of the following triggers is active for this shot. This list is illustrative of the canonical trigger conditions, not an exhaustive enumeration — crew skills and upgrades may add further triggers (e.g. Gunner Sniper side→rear override):
    - The shot struck the **Rear** armor face.
    - The target tank is currently in the **Fire** status.
    - This shot is a **repeat hit on a face already struck this battle** for this target (the "second hit on the same face" trigger): the target's per-battle hit-face record already had this face set *before* this shot resolved.
    - The shot was fired **from high ground** (a Hill hex).
    - The round type is **HEAT** (+1 modifier to the roll, does not itself trigger a roll).
    - HE rounds **never** trigger a D6 roll; they always apply Concussion (−1 AP next turn) on hit, with no roll.
13. If multiple triggers apply, all additive modifiers are summed and applied to a single D6 roll (not multiple rolls).
14. Resolve the result using the Critical Hit Table (Section 3.5).

---

### 3.2 States and Transitions

#### Tank State Machine

| State | HP Condition | Combat Capability | Hex Status | Crew Status | Exit Condition |
|-------|-------------|------------------|------------|-------------|----------------|
| **Active** | HP > 0 | Full — can move, fire, push, react | Normal occupant | Aboard | Reaches HP 0 or HP −1 |
| **Disabled** | HP = 0 | None — immobile obstacle | Blocks hex; grants +2 side cover to adjacent tanks; Light tanks may pass through for +1 AP | Bailed out | Destroyed by finishing shot, overkill damage, or environmental destroy |
| **Destroyed** | HP = −1 | None | Wreckage — blocks axis and movement for 2 turns (HE kill: burning wreckage; otherwise cold wreckage; **actual** Ammo Detonation: hex Empty) | Killed (only if an **actual** Ammo Detonation occurred — rack non-empty, see §3.10) or Safe (Bailed); an **empty-rack** roll-6+/fire-Turn-3 kill is NOT a detonation and routes crew through the standard crew path (crew-system.md S-1) | Wreckage clears after 2 turns |

**Transition rules:**

- **Active → Disabled**: Shot reduces HP to exactly 0, and Overkill threshold is NOT met.
- **Active → Destroyed**: Shot reduces HP to −1 or more below 0 AND Overkill threshold IS met (see Section 3.3); OR Ammo Detonation triggers **(requires a non-empty rack — see §3.10)**; OR Fire reaches Turn 3 without extinguish **(if the rack is empty, no auto-detonation fires — the burning tank instead dies by HP depletion as an ordinary Destroyed; see §3.10)**; OR push into cliff or deep water.
- **Disabled → Destroyed**: Receiving any finishing shot (any tank, 1 AP); OR pushed into cliff or deep water; OR receiving HE finishing shot (produces burning wreckage instead of cold); OR receiving 2 splash damage from adjacent Ammo Detonation if overkill threshold met. This finishing-shot rule also governs a Reaction Fire shot that resolves against an already-Disabled target: the shot Destroys it, producing wreckage matching the ammo type locked at ambush declaration (HE → burning wreckage; AP/HEAT → cold wreckage). See turn-structure.md Reaction Fire phase.

#### Status Effects

Status effects are distinct from the three-state model. A tank may have one or more active status effects while in the Active state.

| Status | Source | Effect | Duration | Stacking |
|--------|--------|--------|----------|---------|
| **Concussion** | Any HE hit; no roll required | −1 AP next turn | 1 turn | Does not stack; refresh duration if re-applied |
| **Suppression** | Any Heavy tank shot. Effect: −1 AP next turn AND cannot enter Ambush mode (so cannot declare Reaction Fire) AND −1 initiative at the start of the next round's Phase 1 recalculation. Applies to all enemy tanks adjacent to the IMPACT HEX. The −1 initiative side-effect is consumed by `design/gdd/initiative.md` (`suppression` modifier); it is declared here as the owning status. | −1 AP next turn + cannot enter Ambush mode (and therefore cannot declare Reaction Fire) + −1 initiative next round (consumed by initiative.md) | 1 turn | Does not stack |
| **Disoriented** | Receiving a push | −1 AP next turn + initiative −1 for the turn | 1 turn | Does not stack |
| **Stunned** | Crit roll result 1 | −1 AP next turn | 1 turn | Does not stack |
| **Track Damaged** | Crit roll result 2 | Maximum movement range −1 hex | Permanent until repaired (cost: −2 supply) | Permanent; cannot be re-applied if already active |
| **Turret Locked** | Crit roll result 3 | Cannot rotate turret independently; aim only via hull rotation (1 AP per 60°, changes armor exposure) | 1 turn | Does not stack |
| **Fire** | Crit roll result 4; guaranteed on HEAT penetrating side or rear; push target into burning hex | −1 HP/turn; next hit against this tank rolls +2 on crit table; auto-detonation on Turn 3 without extinguish | 1–3 turns | Does not stack; re-application resets the burn counter to Turn 1 |
| **Gun Damaged** | Crit roll result 5 | Penetration −3; HEAT selection disabled | Permanent until repaired (cost: −2 supply) | Permanent; cannot be re-applied if already active |

#### Fire Status — Turn-by-Turn Progression

| Burn Turn | HP Loss | Crit Modifier Applied to Hits | Auto-Event |
|-----------|---------|-------------------------------|------------|
| Turn 1 | −1 HP | +2 to any incoming crit roll | None; tank visible to all |
| Turn 2 | −1 HP | +2 to any incoming crit roll | None |
| Turn 3 | −1 HP | +2 to any incoming crit roll | Ammo Detonation (same as Roll 6+) at end of turn if not extinguished AND rack non-empty (§3.10); if the rack is Empty, no auto-detonation — Fire keeps ticking −1 HP/turn until the tank dies by depletion (ordinary Destroyed) or is extinguished |

**Extinguish options:**
- Spend 1 AP + cannot move this turn (position predictable).
- Enter shallow water or ford: extinguishes immediately and FREE; water movement penalty applies; Heavy and SPG cannot enter shallow water.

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
| SPG | 3 |
| Heavy | 4 |

- **Threshold met**: tank skips Disabled state entirely and transitions directly to Destroyed. Produces cold wreckage (or burning wreckage if the killing shot was HE).
- **Threshold not met**: tank transitions to Disabled as normal.

**Design rationale**: Overkill thresholds make damage selection meaningful. To capture an enemy tank (Disabled state required), players must choose ammunition and attacker class that produces excess damage below the threshold. For example, to capture a Heavy at HP 2, fire with a Light tank (damage 2 → excess 0, no overkill → Disabled) rather than a Heavy tank (damage 5 → excess 3, meets threshold → Destroyed).

---

### 3.4 Projectile Types

| Property | AP | HE | HEAT |
|----------|----|----|------|
| **Base penetration** | 6 (Medium base; per-class in Tank Classes) | 0 | Fixed 7 |
| **Base damage** | 3 | 4 | 3 |
| **Carry count** | 5 | 3 | 2 |
| **Ricochet rule** | Yes — by axis angle (acute >60°) | No — detonates on contact | No — penetrates regardless of angle |
| **Angle modifier** | −40% pen at ~45°; zero pen (ricochet) at >60° | N/A | N/A |
| **On-hit status** | None | Concussion (−1 AP next turn, always, no roll) | None from round itself |
| **Crit trigger** | Rear face, burning target, repeated face (face already struck this battle), high ground (illustrative, not exhaustive) | No roll; always Concussion | Roll + 1 on front penetration; guaranteed Fire on side/rear penetration |
| **Ammo switch cost** | Medium: free; all other classes: +1 AP per switch | Same | Same |
| **HE fire threshold (HP ≤)** | N/A | Light ≤1, Medium ≤2, Heavy ≤4, SPG ≤3 | N/A |
| **Special** | Ricochets along reflection axis — usable to strike around corners | Area damage; destroys walls; creates burning wreckage on HP=0 kills | Guaranteed Fire on side/rear penetration |

#### Ricochet Mechanics (AP)

When an AP round ricochets (angle of incidence >60°):

1. The projectile does not damage the struck tank.
2. Reflect the projectile axis across the face that was struck. The new axis is the reflection axis.
3. The round now travels along the reflection axis from the bounce hex.
4. Re-evaluate Step 1 for any tank lying on that axis (armor zone, penetration, crits).
5. The reflected round retains its original full penetration value (the −40% glancing penalty does not apply to ricochets — only to glancing hits that do land).
6. Tactical application: AP can be bounced off a wall to strike an enemy's side or rear face that would otherwise not be on a valid fire axis.

---

### 3.5 Armor Zones

Each tank faces one of six hex directions at all times. Armor zones are defined by the relationship between the incoming shot axis and the tank's facing direction. Base armor values are per-class (see `design/gdd/tank-classes.md`).

| Zone | Hexes Covered | Description |
|------|--------------|-------------|
| **Front** | 1 hex in the facing direction | The hex the hull faces directly |
| **Side** | 4 hexes (both flanks + the two oblique-rear directions) | One symmetric flank sector — left and right are the same armor face |
| **Rear** | 1 hex directly behind | The single hex directly opposite the facing direction |
| **Roof** | Top (arc) | Used by Artillery/SPG arc fire; not reachable by direct-fire classes |

The penetration **gate** uses exactly these three direct-fire faces — `faceTier` Front = 0, Side = 1, Rear = 2 — and **Side is one symmetric sector**: a shot from the left flank and a shot from the right flank are mechanically identical (same armor rank, same gate). Armor is a *fire sector*, not a physical plate (ruling CD-COMBAT-FACE-MODEL).

**Left/right is tracked only for localized damage STATE, not for the gate.** Breached armor (§3.9) and the repeated-face crit trigger (§Step 4) are recorded per *physical plate* — Front / Left / Right / Rear — so a hole punched in one flank does **not** weaken or "count as already-hit" the opposite, intact flank (ruling CD-COMBAT-BREACH-LOCALITY). This split affects breach/crit bookkeeping only; the armor rank in the gate stays symmetric across both flanks.

**Dead zones**: The two hexes between any two adjacent fire axes cannot be targeted by a barrel pointed along either of those axes. A tank standing in an enemy's dead zone is safe from that enemy without requiring hull rotation on the enemy's part.

**Facing and exposure**: When a tank rotates its hull (costs 1 AP per 60°, or 1 AP per hex face), its armor zone assignments update immediately. Turret rotation is independent of hull rotation (if the Turret Locked status is not active). When Turret Locked, the turret moves with the hull; hull rotation changes armor exposure.

---

### 3.6 Push Mechanics

#### Weight Table

| Class | Weight Value |
|-------|-------------|
| Light | 1 |
| Medium | 2 |
| SPG | 2 |
| Heavy | 3 |

#### Push Resolution

**Precondition to push**: `pusher_weight − target_weight ≥ 1`. If the precondition is not met, a push cannot be declared (unless a modifier raises effective weight — see Modifiers below).

Resolve the outcome based on the **target's back hex** (the hex directly behind the target in the direction of the push):

| Target Back Hex | Outcome |
|-----------------|---------|
| **Free (empty)** | Target displaced 1 hex; target gains Disoriented (−1 AP next turn, initiative −1) |
| **Wall or obstacle** | Push pinned: target takes 2 damage + D6 crit roll; pusher takes −1 HP (recoil); nobody moves |
| **Lighter tank** | Chain push: the lighter tank is pushed in the same direction using the same resolution, resolving recursively until a terminal back hex is reached |
| **Equal or heavier tank** | Both pinned: front tank takes 2 damage; neither tank moves |
| **Cliff or deep water** | Target instantly Destroyed (any HP, any state); uncapturable; does not produce wreckage |
| **Anti-tank ditch** | Target stuck for 2 turns (cannot move or fire) |
| **Minefield** | Mine triggers immediately against the target |
| **Burning hex** | Target gains Fire status (no crit roll required) |

#### Push Weight Modifiers

| Modifier | Effect | Condition |
|----------|--------|-----------|
| **Charge** | Effective pusher weight +1 | Pusher declares move toward target then push in the same turn; costs 2 AP total |
| **Ram upgrade** (Heavy Slot 2B) | Pusher always pushes equal-weight targets | Upgrade must be equipped; costs −1 AP + 1 damage to target on success |
| **Terrain advantage** | Effective pusher weight +1 | Pusher is on a Hill hex; target is on a lower hex |
| **Reaction AP** (defender) | Effective target weight +1 | Target has reserved 1 AP for reaction; declared before push resolves |
| **Trench** (defender) | Effective target weight +1 always | Passive; target is in a Trench terrain feature; no AP cost |
| **Driver Ace Instinct** (defender) | Target escapes the push entirely | 1 use per battle; free 1-hex shift before push resolves; costs 0 AP |

---

### 3.7 Critical Hit Table

Roll D6. Apply all additive modifiers before looking up the result. On a modified result ≥ 6, treat as 6+ (Ammo Detonation).

| Roll (after modifiers) | Result | Effect | Duration |
|------------------------|--------|--------|----------|
| 1 | **Stunned** | −1 AP next turn | 1 turn |
| 2 | **Track Damaged** | Maximum movement range −1 hex | Permanent (repair: −2 supply) |
| 3 | **Turret Locked** | Cannot rotate turret independently; aim via hull rotation only (1 AP per 60°, changes armor exposure) | 1 turn |
| 4 | **Fire** | −1 HP/turn; next incoming hit rolls +2 on crit; auto-detonation Turn 3 without extinguish | 1–3 turns |
| 5 | **Gun Damaged** | Penetration −3; HEAT selection disabled | Permanent (repair: −2 supply) |
| 6+ | **Ammo Detonation** | **Requires a non-empty rack (§3.10).** If `rack_empty = false`: Instant Destroy (HP = −1); hex Empty (no wreckage); crew Killed; 2 damage to all adjacent tanks (allies included); chain detonation possible. If `rack_empty = true`: the roll-6+ degrades to an **ordinary Destroyed** — HP = −1, normal COLD wreckage (not Empty), NO splash, NO chain, crew on the STANDARD crew-injury path (crew-system.md), NOT the S-1 instant-Killed exception. | Instant |

#### Crit Roll Modifier Table

| Trigger | Modifier |
|---------|----------|
| Shot struck Rear face | Roll D6 (base trigger) |
| Target has Fire status | +2 to roll |
| Second hit on same face this battle | +1 to roll |
| Shot fired from Hill hex (high ground) | Roll D6 (base trigger; no modifier) |
| HEAT round | +1 to roll |
| HE round | No roll; Concussion always applied |

All active modifiers are summed and applied to a single D6 roll.

---

### 3.8 Interactions with Other Systems

| System | Interaction |
|--------|-------------|
| **Tank Classes** (`design/gdd/tank-classes.md`) | Provides per-class armor zone values, base penetration, base damage, carry counts, weight values, and ammo switch costs. Combat resolution reads but does not write these values. |
| **Terrain** (`design/gdd/terrain.md`) | Provides cover stacking modifiers, Hill hex flag (high-ground crit trigger), forest axis blocking (shots along blocked axes cannot travel through forest hexes), water hex type (shallow/deep — extinguish and push destination rules), cliff hex (push-to-cliff = instant Destroy), trench (push weight modifier), anti-tank ditch (push destination stall), minefield (push destination mine trigger), smoke (axis sight blocking — targets behind smoke cannot be acquired for direct fire). |
| **Crew System** (`design/gdd/crew-system.md`) | Gunner Sniper skill: side-hit generates rear-face crit roll. Gunner Destroyer skill: HE destroys walls. Gunner Killer skill: Ammo Detonation splash radius increases to 2 hexes. Driver Ace Instinct: 1-use escape from push. Supplies deducted on Track Damaged or Gun Damaged repair. |
| **Upgrades & Synergies** (`design/gdd/upgrades-synergies.md`) | APDS upgrade: increases AP penetration. Long Barrel upgrade: increases penetration and/or range. Ram upgrade (Heavy Slot 2B): push modifier. Fortress upgrade: armor modifier. Hunter upgrade: interacts with crit or targeting rules (see upgrades GDD). |
| **Turn Structure** (`design/gdd/turn-structure.md`) | Reaction Fire window: the Suppression status prevents Ambush (reaction fire) declaration. Ambush reservation (1 AP held): triggers before the current step of the attacker's action. End-of-turn phase: Fire status HP ticks, burn counter advances, Turn 3 auto-detonation evaluates. Initiative order: Disoriented status applies −1 initiative. |

---

### 3.9 Breached Armor

When a shot **penetrates** a face, that face becomes **Breached** for the remainder of the battle. Breach is tracked per-face on the target instance.

**Rules:**
1. **Effect**: A Breached face has `armorRank_effective = base ArmorRank − 1` for the rank-margin gate (Formula 4.2a). The −1 applies **only to the gate** — Formula 4.2b uses `base_armorRank` (pre-breach) for the overmatch damage band.
2. **Per-face, single −1, NO stacking**: A face that is Breached cannot be breached again to −2. This is a hard constraint, not a tuning knob. It is load-bearing: a Light must still ricochet a Breached Heavy front (`1+0−(3−1) = 1+0−2 = −1 → ricochet`), preserving class identity.
3. **Gate-only**: Breach reduces `armorRank_effective` only in Formula 4.2a. Formula 4.2b overmatch uses `base_armorRank` so that breach cannot amplify the damage band.
4. **Composes independently with crit**: A Breached face can independently trigger the "repeated hit on same face" crit condition (§3.1 Step 4). The two effects are orthogonal.

**Lifecycle (CD-COMBAT-BREACH condition 5):**
- Breach **persists to the campaign save** (ADR-0004 campaign scope). A face breached in a battle is still breached when that tank enters the next battle.
- Within a single battle, breach is permanent — there is no in-battle repair.
- A **garage repair hook is reserved but deferred**: the repair mechanic, its supply cost, and any UI for it are explicitly not designed in this pass. The hook exists as a named slot in `GarageManager` to be filled in a future pass. Do not add repair cost values here.

**Worked examples:**
- **Light vs. Heavy front (Breached)**: `1 + 0 − (3−1) = 1 + 0 − 2 = −1` → ricochet. Light still cannot penetrate Breached Heavy front ✓ (class identity preserved).
- **SPG vs. Heavy front (Breached)**: `3 + 0 − (3−1) = 3 + 0 − 2 = 1` → penetrates (margin 1). SPG gains a modest overmatch bonus from the breach: overmatchMargin uses base ArmorRank → `3+0−3 = 0` → OvermatchBonus +0. No damage amplification from breach itself.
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
rack_empty = (ap_remaining + he_remaining + heat_remaining == 0)
```

The three counts are the tank's remaining carried rounds. Carry counts are **uniform across all classes** (§3.3 / §3.4): AP 5 / HE 3 / HEAT 2 at full charge (the Expanded Magazine upgrade adds +1 of each). Per-class depletion asymmetry is behavioural — Light fires more shots per battle (higher AP/turn), so it reaches an empty rack sooner than a Heavy carrying the same counts.

**Precondition (load-bearing — applies to ALL THREE detonation paths):**

Before any Ammo Detonation resolves, evaluate `rack_empty` at the **moment of resolution**. A detonation fires **only if `rack_empty = false`**. This precondition gates all three paths that produce an Ammo Detonation:

1. **Crit roll 6+** (§3.7 critical-hit table).
2. **Fire Turn-3 auto-detonation** (§3.2 Fire progression).
3. **Chain splash** (Edge Cases — chain detonation): each link in a chain must **independently** satisfy the precondition.

**Degradation table — what happens when `rack_empty = true`:**

| Detonation path | If rack non-empty | If rack EMPTY (degraded resolution) |
|-----------------|-------------------|--------------------------------------|
| **Crit roll 6+** | Full detonation: HP = −1, hex Empty, crew Killed (S-1), 2 splash to adjacent, chain possible | **Ordinary Destroyed**: HP = −1, normal COLD wreckage (not Empty), NO splash, NO chain, crew on STANDARD crew-injury path (NOT S-1) |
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

> **Scoping note**: This raw pen-vs-armor comparison (plus the Formula 4.1 glancing-angle penalty) governs **ricochet/glancing-angle geometry only** — it is superseded as the penetration gate by Formula 4.2a (rank-margin gate). Formula 4.2a, which incorporates the faceTier term (front=0, side=1, rear=2), is the canonical penetration gate. Formula 4.2 / 4.1 remain the authoritative model for ricochet/glancing-angle behaviour feeding into 4.2a.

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

The canonical penetration gate compares the firing tank's **GunRank** plus the struck **faceTier** against the target's effective **ArmorRank** (base minus any breach modifier). The faceTier term is load-bearing — it is what allows the same gun to penetrate a flanked or rear-presented armour class that it cannot crack frontally, closing the Rock-Paper-Scissors cycle. An acute-angle shot ricochets per Step 2 and never reaches this gate; a glancing shot applies its pen-vs-armor geometry (Formula 4.1 / 4.2) first, and the result feeds into this gate.

```
rank_margin        = gunRank + faceTier − armorRank_effective
armorRank_effective = base ArmorRank − 1  (if that face is Breached; see §3.9)
penetrates         = (rank_margin >= 0)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `gunRank` | int | 1–3 | Tank Classes data file (Light 1, Medium 2, Heavy 3, SPG 3) | Firing tank's gun rank (per-class single value, 1–3 scale) |
| `faceTier` | int | 0, 1, or 2 | Struck armor zone | front = 0, side = 1, rear = 2 — encodes the geometric advantage of flanking |
| `armorRank_effective` | int | 0–3 | Tank Classes data file (Light 1, Medium 2, Heavy 3, SPG 1) minus breach modifier | Target's per-class base ArmorRank minus 1 if the struck face is currently Breached (§3.9); NOT per zone, NOT a 1–5 scale |
| `rank_margin` | int | −3 to 5 | Calculated | Negative → ricochet (terminal, 0 dmg); ≥ 0 → penetrates |
| `penetrates` | bool | true / false | Calculated | Whether the round penetrates (canonical gate) |

**Output**: Boolean. `rank_margin < 0` → ricochet, shot resolution ends. `rank_margin >= 0` → penetrates, proceed to Step 4.

**RPS cycle verification (Heavy as pivot):**
- Light vs. Heavy **front**: `1 + 0 − 3 = −2` → ricochet ✓ (Heavy resists Light frontally)
- Light vs. Heavy **rear**: `1 + 2 − 3 = 0` → penetrates ✓ (Light can kill Heavy from behind — flanking fantasy)
- SPG vs. Heavy **front**: `3 + 0 − 3 = 0` → penetrates ✓ (SPG is the Heavy-killer via rank reach, not raw pen)

**Replaces Formula 4.2 as the penetration decision.** Formula 4.2 / 4.1 supply the ricochet and glancing-angle geometry that feeds this gate; the faceTier term in this formula is the canonical encoding of facing advantage.

---

### 4.2b Overmatch Damage Band

When a shot penetrates (rank_margin ≥ 0), the damage it deals is augmented by an OvermatchBonus derived from how decisively the gun outranks the armour. The overmatch calculation uses the BASE ArmorRank (ignoring any breach modifier) — the breach modifier is a gate-only guard and must not double-count into the damage band.

```
overmatchMargin = gunRank + faceTier − base_armorRank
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
| `faceTier` | int | 0, 1, or 2 | Struck armor zone | front=0, side=1, rear=2 (same as Formula 4.2a) |
| `base_armorRank` | int | 1–3 | Tank Classes data file | Target's per-class base ArmorRank — does NOT subtract breach (breach is gate-only) |
| `overmatchMargin` | int | −2 to 4 | Calculated | How far the shot exceeds base armour; clamped to bonus table |
| `baseDamage` | int | 2–5 | Tank Classes / ammo type | Round's base damage before overmatch |
| `damage_applied` | int | 2–7 | Calculated | Final damage applied to target HP; bounded below by baseDamage, capped at baseDamage + 2 |

**Output range**: `damage_applied` ∈ [baseDamage, baseDamage + 2]. The +2 hard cap is a **constraint, not a tuning knob** — it protects the Disabled-vs-Destroyed capture loop (see §3.3). Raising the cap risks Heavy overkill thresholds being exceeded by classes that should produce Disabled results.

**Worked examples:**

- **Heavy (baseDmg 5) vs. Light front**: GunRank 3, faceTier 0, base ArmorRank 1 → overmatchMargin = 3+0−1 = 2 → OvermatchBonus +2 → `damage_applied = 5 + 2 = 7`.
- **Light (baseDmg 2) vs. Heavy rear**: GunRank 1, faceTier 2, base ArmorRank 3 → overmatchMargin = 1+2−3 = 0 → OvermatchBonus +0 → `damage_applied = 2 + 0 = 2`.
- **SPG (baseDmg 4) vs. Heavy front**: GunRank 3, faceTier 0, base ArmorRank 3 → overmatchMargin = 3+0−3 = 0 → OvermatchBonus +0 → `damage_applied = 4 + 0 = 4`.
- **SPG (baseDmg 4) vs. Light rear**: GunRank 3, faceTier 2, base ArmorRank 1 → overmatchMargin = 3+2−1 = 4 → capped at ≥2 → OvermatchBonus +2 → `damage_applied = 4 + 2 = 6`.

> **Design note — upgrade/terrain delta principle (deferred P1 upgrade pass):** Any upgrade or terrain effect that changes the penetration GATE must be expressed as a ±GunRank / ±ArmorRank / faceTier-equivalent delta. Raw ±pen/±armor numbers feed ONLY the Formula 4.1/4.2 glancing/ricochet geometry, not the rank-margin gate or the overmatch band.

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

**Disabled/crit write-order — Step 3 vs. Step 4 interaction:** The Disabled state transition (HP → 0, overkill not met) is committed AFTER Step 4 fully resolves. If Step 4 produces an Ammo Detonation result (roll 6+) on a target that Step 3 would set to Disabled, the Ammo Detonation result supersedes — the tank is Destroyed (HP = −1, hex Empty), and the opportunity to capture is lost. No other Step 4 result can supersede the Disabled transition.

---

### 4.4 Overkill Threshold Check

```
overkill = (excess_damage >= overkill_threshold[class])
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `excess_damage` | int | 0–7 | Formula 4.3 output | Damage applied (post-overmatch) beyond HP=0 |
| `overkill_threshold[class]` | int | 2, 3, or 4 | Tank Classes data file | Per-class threshold: Light=2, Medium=3, SPG=3, Heavy=4 |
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

```
crit_result = clamp(d6_roll + modifier_sum, 1, 99)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `d6_roll` | int | 1–6 | RNG (only RNG source in the system) | Raw D6 result |
| `modifier_sum` | int | 0–3 (typical; no defined cap) | Active trigger conditions | Sum of all active crit roll modifiers (Fire status +2, repeated face +1, HEAT +1) |
| `crit_result` | int | 1–99 | Calculated | Final table lookup value; any result ≥ 6 resolves as Ammo Detonation |

**Expected output range**: 1 (minimum, best case for defender) to 9 (worst case: d6=6 + Fire+2 + HEAT+1). Any value ≥ 6 is treated as Ammo Detonation.

**Note**: The `clamp(min=1)` ensures that a negative modifier (if any future design adds one) cannot produce a result below 1. No modifier in the current design reduces the roll below the raw d6 result.

**OVERRIDE — SPG "Hunter" Signature**: When the firing SPG has the Hunter upgrade and the shot scores a penetrating crit, the player SELECTS the final crit-table row directly. The D6 roll and ALL crit modifiers (Fire status +2, HEAT +1, repeated-face +1, high-ground, etc.) are ignored for that shot — the selected row IS the result. This is what makes Hunter kill-chains deterministic.

**EXCEPTION**: Hunter CANNOT select row 6+ (Ammo Detonation). The instant-destroy result must be earned conventionally (a natural roll reaching 6+, fire reaching turn-3 auto-detonation, or an overkill shot). Hunter may select rows 1–5 (Stun, Track Damaged, Turret Locked, Fire, Gun Damaged) only.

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
| **Ammo Detonation vs. HE kill on HP=0** | Ammo Detonation (roll 6+, fire Turn 3): hex Empty; crew Killed; 2 splash damage adjacent; no wreckage. HE shot on HP=0 disabled tank: burning wreckage (2 turns, blocks axis and movement); crew already bailed; no splash damage. | Two distinct destruction paths with meaningfully different outcomes. Ammo Detonation removes the hex as a resource; HE kill produces a usable obstacle. |
| **Chain detonation** | If an adjacent tank receives 2 splash damage from an Ammo Detonation and that damage, combined with its current HP context, meets its class overkill threshold, that tank also detonates **ONLY if its own rack is non-empty (precondition §3.10)**. A chained detonation on a non-empty rack resolves IDENTICALLY to a primary ammo detonation — the chained tank's HP is set to −1 (Destroyed), its hex is cleared to Empty (no wreckage), its crew are killed (S-1), and it deals 2 splash damage to its own adjacent tanks, which may chain further. **If the chained tank's rack is EMPTY, it does NOT detonate: it is simply Destroyed (HP = −1, cold wreckage, NO splash, crew on the standard crew-injury path — NOT S-1), and the chain STOPS at it** (no further splash propagates from that node). Resolve chain detonations recursively; each tank detonates at most once per chain event (maintain a visited set). Because a chain-resolved tank ends at HP = −1, it is Destroyed (uncapturable), never Disabled. | Deterministic cascades; all triggers are knowable in advance from HP values and positions. The empty-rack precondition (§3.10) is applied per link so a spent tank breaks the chain rather than exploding nothing. |
| **Crit roll 6+ on an empty rack** | `rack_empty = (ap_remaining + he_remaining + heat_remaining == 0) = true`. The 6+ does NOT produce an Ammo Detonation. It degrades to an **ordinary Destroyed**: HP = −1, normal COLD wreckage (hex blocked 2 turns, not Empty), NO splash, NO chain. Crew route through the STANDARD deterministic injury path (crew-system.md), NOT the S-1 instant-Killed exception. | A rack with no live ammunition has nothing to cook off (§3.10). Degrades toward the less-catastrophic, fully-deterministic outcome; Determinism intact. |
| **Fire Turn-3 on an empty rack** | `rack_empty = true` at the end of Turn 3. The Turn-3 auto-detonation event does NOT fire. Fire continues to tick −1 HP/turn; the tank dies by HP depletion as an ordinary Destroyed (cold wreckage, standard crew path), or is extinguished before depletion. | A burning empty tank is not carrying ammunition to detonate (§3.10). The Fire status still kills by attrition; only the explosive event is suppressed. |
| **Chain through an empty-rack neighbour** | A neighbour splashed for lethal damage whose own `rack_empty = true` is Destroyed (cold wreckage, standard crew path) but does NOT detonate, so it emits NO splash of its own and the chain TERMINATES at it. A non-empty neighbour further along is unreached unless an independent detonation reaches it. Each link is evaluated independently against its own rack state; reuse the visited set. | The precondition (§3.10) is checked per link. An empty tank is a fire-break in the cascade — a knowable, deterministic consequence of how the player or AI spent that tank's ammo. |
| **Ricochet into a wall (no target on reflection axis)** | Round is lost with no effect. No wall damage from AP ricochet. | AP does not destroy walls; only HE does. Tactical use is corner-bounce to rear arcs, not wall destruction. |
| **Ricochet off a wall hex** | The wall face acts as a reflective surface. Resolve reflection axis geometry identically to a tank-face ricochet, then evaluate the new axis for any tank. The wall itself is not damaged. | Consistent reflection model; wall material does not absorb AP. |
| **Two status effects with overlapping AP penalty (e.g., Stunned + Concussion)** | Each status effect's AP penalty is applied independently and additively. A tank with both Stunned (−1 AP) and Concussion (−1 AP) has a total of −2 AP for that turn. | Status effects are a flat AP-penalty model; stacking multiple sources is intentional. |
| **Suppression and Concussion simultaneously** | Both apply: −1 AP from Suppression + −1 AP from Concussion = −2 AP total; Ambush also blocked. | Additive model; Heavy fire paired with HE fire produces meaningful combined suppression. |
| **Fire status re-applied while already burning** | Burn counter resets to Turn 1. HP tick and +2 crit modifier remain active. The tank does not gain extra HP loss for the turn the fire is refreshed. | Prevents confusion about multi-turn fire interactions; simpler to implement and track. |
| **HEAT guaranteed Fire on side/rear penetration — target already burning** | Target remains burning; burn counter is reset to Turn 1 (as per re-application rule). The HEAT round does not produce a second simultaneous Fire status. | One Fire status instance per tank. |
| **Push into burning hex** | Target gains Fire status (no crit roll). If target already has Fire status, burn counter resets to Turn 1. | Consistent with re-application rule. |
| **Push chain — terminal tank has wall behind it** | The terminal tank in the chain takes 2 damage + D6 crit; pusher (the intermediate chain tank) takes −1 HP recoil; nobody moves. Intermediate tanks in the chain do not take damage unless the chain anchor tank's result explicitly deals damage to them. | Chain push resolves recursively; only the terminal collision deals recoil damage to the tank that initiated the final push. |
| **Simultaneous Ammo Detonation splashes** | Resolve all detonations that were triggered by the original shot first, then evaluate which adjacent tanks received splash damage. Process chain detonations in distance order (nearest first) to prevent double-counting. | Deterministic ordering prevents ambiguity in simultaneous detonation resolution. |
| **Pen_effective = 0 vs. armor_value = 0** | `penetrates = (0 >= 0) = true`. Shot penetrates. | Avoids a hardcoded special case for zero-armor targets; formula is consistent. |
| **Track Damaged applied twice** | Second application is silently ignored; the permanent Track Damaged status is already present. No additional effect. The supply repair cost remains −2 regardless of how many times the status was triggered. | Permanent statuses cannot stack — implementation should treat them as boolean flags, not counters. |
| **Gun Damaged applied twice** | Same as Track Damaged — second application ignored. | Same rationale. |
| **HP = 0 tank pushed into cliff** | Disabled tank transitions to Destroyed; hex is cleared. The push resolution still proceeds even though the tank was already at HP=0. | A Disabled tank can be destroyed by environmental push; it is still physically on the map as an obstacle until destroyed. |
| **SPG fires arc into its own hex** | Illegal declaration; arc fire requires a minimum range. Implementation must enforce minimum arc range at declaration time (value defined in Tank Classes GDD). | SPGs cannot self-fire. |
| **HE round vs. zero-armor target** | HE has penetration 0; armor check is `0 >= armor_value`. If target armor > 0, HE does not penetrate and deals no direct damage. HE AoE affects all adjacent hexes regardless of penetration on the primary hex. | HE penetration check applies only to the direct target; area damage is a separate resolution step not gated by armor. |
| **Reaction AP declared, push still resolves** | Reaction AP increases effective target weight by 1. If this meets or exceeds the push precondition threshold, the push is cancelled entirely before resolving. If the precondition is still met (pusher still heavier), the push proceeds against the weight-modified target. | Reaction AP is a counter-push defense, not a guaranteed block. |
| **Driver Ace Instinct used against a chain push** | The escape applies to the tank that has the ability. That tank escapes with a free 1-hex shift before the push resolves. Subsequent chain push logic evaluates the new hex state after the shift. | Instinct is individual to the tank; it does not halt the chain for other tanks. |

---

## Dependencies

| System | Direction | Nature of Dependency | Specific Elements |
|--------|-----------|---------------------|-------------------|
| `design/gdd/tank-classes.md` | Combat depends on Tank Classes | Data dependency | Per-class armor zone values, base pen, base damage, carry counts, weight values, ammo switch AP cost, HP values, overkill thresholds |
| `design/gdd/terrain.md` | Combat depends on Terrain | Data dependency + Rule dependency | Hill hex flag (high-ground crit trigger), forest axis-blocking, shallow/deep water (extinguish + movement), cliff hex (push → instant Destroy), trench (push weight modifier), anti-tank ditch (push stall duration), minefield (push destination trigger), smoke (axis sight-blocking), cover stacking modifiers |
| `design/gdd/turn-structure.md` | Combat depends on Turn Structure | Rule dependency + State trigger | Reaction Fire window and Ambush declaration rules, end-of-turn phase for Fire HP tick and burn counter, initiative order for Disoriented effect |
| `design/gdd/crew-system.md` | Combat depends on Crew | Rule dependency | Gunner Sniper (side hit → rear crit), Gunner Destroyer (HE destroys walls), Gunner Killer (detonation splash radius +1), Driver Ace Instinct (push escape); supply cost deduction for permanent status repairs |
| `design/gdd/upgrades-synergies.md` | Combat depends on Upgrades | Data dependency + Rule dependency | APDS (pen modifier), Long Barrel (pen/range modifier), Ram (push weight rule), Fortress (armor modifier), Hunter (crit/targeting modifier — see upgrades GDD) |
| Turn Structure | Turn Structure depends on Combat | State trigger + Ownership handoff | Fire status burn counter and HP tick are owned by Combat, triggered by end-of-turn phase managed by Turn Structure; initiative values modified by Disoriented status are passed to Turn Structure |
| Terrain | Terrain depends on Combat | State trigger | HE rounds triggering wall destruction notify Terrain to update hex passability and axis-blocking state |

---

## Tuning Knobs

All values listed here must be stored in external data files under `assets/data/` and never hardcoded in source. The "Current Value" column reflects the design target at the time of this document.

### Feel Knobs (moment-to-moment experience)

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|----------|-------------------|-------------------|
| `ap_pen_base_medium` | 6 | 4–8 | Feel | Easier to penetrate most armor; reduces need for flanking | Requires flanking to be viable against many targets |
| `heat_pen_fixed` | 7 | 5–9 | Feel | HEAT trivializes more armor tiers | HEAT less reliable vs. high-armor classes |
| `he_damage_base` | 4 | 3–5 | Feel | HE more lethal; AoE pressure increases | HE less threatening; suppression-only role |
| `ap_damage_base_medium` | 3 | 2–4 | Feel | Shorter TTK; fewer shots to disable | Longer TTK; more tactical turns before resolution |
| `heat_damage_base` | 3 | 2–4 | Feel | Same as AP damage; HEAT is a high-pen variant | Reduces HEAT utility vs. well-armored targets |

### Curve Knobs (progression and scaling)

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|----------|-------------------|-------------------|
| `ricochet_pen_penalty` | 0.40 (40%) | 0.25–0.55 | Curve | Glancing hits deal less damage; flanking more rewarding | Glancing hits approach direct hits; angle less meaningful |
| `overkill_threshold_light` | 2 | 1–3 | Curve | Harder to overkill Light tanks; more Disabled results | Easier to overkill Light tanks; fewer capture opportunities |
| `overkill_threshold_medium_spg` | 3 | 2–4 | Curve | Harder to overkill Medium/SPG | Easier to overkill Medium/SPG |
| `overkill_threshold_heavy` | 4 | 3–5 | Curve | Very hard to overkill Heavy; Heavy almost always Disabled | Heavy more often Destroyed; reduce capture viability |
| `fire_hp_tick_per_turn` | 1 | 1–2 | Curve | Faster burn-down; extinguish pressure higher | Would require value of 0 to be non-functional; min=1 |
| `ammo_detonation_splash_damage` | 2 | 1–3 | Curve | Wider chain detonation risk; positioning more punishing | Chain detonation rare even with adjacent tanks |
| `push_recoil_damage_to_pusher` | 1 | 0–2 | Curve | Pushes into walls more costly for pusher | Pinned pushes have no cost to pusher |

### Gate Knobs (pacing and access)

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|----------|-------------------|-------------------|
| `fire_auto_detonate_turn` | 3 | 2–4 | Gate | More turns before mandatory detonation; more time to extinguish | Forced detonation sooner; extinguish window tighter |
| `extinguish_ap_cost` | 1 | 1–2 | Gate | Extinguishing more AP-expensive; rarely done mid-combat | Extinguishing cheaper; less tension around Fire status |
| `ammo_carry_ap` | 5 | 4–7 | Gate | More AP shots per battle; dry-out arrives later, weakening §3.10 detonation-safe play and ammo-switching pressure | Fewer shots; dry-out (and §3.10 detonation-immunity) arrives sooner; ammo choice more critical. Floor 4: below this, AP shortage constrains play from round 1 rather than the back third |
| `ammo_carry_he` | 3 | 2–4 | Gate | More HE available; suppression and wall-destruction more accessible | HE scarcity; players save HE for key moments |
| `ammo_carry_heat` | 2 | 1–3 | Gate | More HEAT available; guaranteed Fire on side/rear more common | HEAT very scarce; reserved for critical penetrations |
| `ammo_switch_cost_non_medium` | 1 AP | 0–2 AP | Gate | More costly to switch; pre-game loadout decision more locked in | Free switching removes loadout strategy |
| `push_chain_reaction_ap_cost` | 1 AP reserved | 1 | Gate | This is a fixed-design mechanic; value is not independently tunable | Same |
| `disabled_passthrough_cost_light` | +1 AP | 1–2 AP | Gate | Passing through disabled tank more expensive | Light tanks pass through freely; positioning exploit risk |

> **Note — supply repair costs**: Track/Gun status-repair supply costs are owned by `garage-supply.md` (currently −2 each); this system only defines that the Track Damaged and Gun Damaged crits are permanent until repaired.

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
- [ ] **Ricochet — HE/HEAT**: HE and HEAT rounds never ricochet; they always resolve on the first tank contacted.
- [ ] **Penetration gate (rank-margin, Formula 4.2a)**: A shot with `rank_margin = gunRank + faceTier − armorRank_effective < 0` deals zero damage (ricochet). A shot with `rank_margin >= 0` penetrates and deals `damage_applied = baseDamage + OvermatchBonus(overmatchMargin)` (Formula 4.2b). The raw `pen_effective >= armor_value` check (Formula 4.2) is used only for ricochet/glancing-angle geometry, not as the penetration decision.
- [ ] **Overmatch damage band (Formula 4.2b)**: A penetrating shot where `overmatchMargin = gunRank + faceTier − base_armorRank` is 0 deals exactly `baseDamage`; margin 1 deals `baseDamage + 1`; margin ≥ 2 deals `baseDamage + 2` (hard cap). The cap cannot be exceeded by any combination of rank values.
- [ ] **Breach — application**: A face that is penetrated is flagged Breached for the remainder of the battle and persists to campaign save.
- [ ] **Breach — gate effect**: A Breached face uses `armorRank_effective = base ArmorRank − 1` in Formula 4.2a. Light still ricochets a Breached Heavy front (`1+0−2 = −1 < 0`).
- [ ] **Breach — no stacking**: A second penetration on an already-Breached face does not reduce `armorRank_effective` below `base ArmorRank − 1`.
- [ ] **Breach — gate-only**: The −1 breach modifier does NOT apply to `base_armorRank` in Formula 4.2b; overmatch damage is unchanged by breach.
- [ ] **Breach — UI**: Breached faces show a distinct icon in the target overlay. The targeting panel labels the −1 as `"Breached (−1 ArmorRank)"` when computing penetration predictions.
- [ ] **Step 3/4 write-order**: If a shot would set HP = 0 (Disabled) AND Step 4 rolls Ammo Detonation (6+), the Ammo Detonation result supersedes — tank is Destroyed (HP = −1), not Disabled.
- [ ] **Overkill — Light**: A shot dealing excess damage ≥ 2 against a Light tank produces a Destroyed result, not Disabled.
- [ ] **Overkill — Heavy**: A shot dealing excess damage ≥ 4 against a Heavy tank produces a Destroyed result; excess damage of 3 produces Disabled.
- [ ] **Crit trigger — none**: A perpendicular AP hit on a non-burning front face of a tank that has not been hit on that face before and is not fired from high ground does NOT roll a D6.
- [ ] **Crit trigger — rear**: An AP hit on the Rear face always rolls a D6.
- [ ] **Crit roll — Fire status**: A D6 roll against a burning tank adds exactly +2 to the result.
- [ ] **Crit roll — HEAT front**: A HEAT round penetrating the front face adds exactly +1 to the roll.
- [ ] **Crit roll — HEAT side/rear**: A HEAT round penetrating a side or rear face applies Fire status to the target without a D6 roll.
- [ ] **HE Concussion**: Any HE hit that penetrates (pen = 0 vs. armor ≤ 0) applies Concussion (−1 AP) to the target. No D6 is rolled.
- [ ] **HE AoE**: HE damage applies to all hexes adjacent to the target hex, not only the primary hex. Adjacent tank armor is not checked for AoE (area splash bypasses armor).
- [ ] **Ammo Detonation — hex cleared**: Ammo Detonation produces a hex Empty result; no wreckage is placed; the hex is immediately passable.
- [ ] **Ammo Detonation — crew killed**: Crew of an **actual** detonated tank (rack non-empty per §3.10) are flagged Killed (not Bailed). A roll-6+ or Fire-Turn-3 kill on an **empty** rack does NOT flag crew Killed via S-1 — those crew route through the standard crew-injury path (crew-system.md).
- [ ] **Ammo Detonation — splash and chain**: Two adjacent tanks each receive 2 damage from the same detonation. A chain detonation triggers if the splash damage meets the adjacent tank's overkill threshold against its current HP **AND that tank's rack is non-empty (§3.10)**.
- [ ] **Empty-rack precondition (§3.10)**: With `ap_remaining + he_remaining + heat_remaining == 0`, a crit roll 6+ degrades to an ordinary Destroyed (HP = −1, COLD wreckage not Empty hex, no splash, no chain, crew on standard path). The detonation does NOT fire.
- [ ] **Empty-rack Fire Turn-3**: A tank still burning at Turn 3 with an empty rack does NOT auto-detonate; it continues to lose 1 HP/turn and dies by depletion (ordinary Destroyed) unless extinguished.
- [ ] **Empty-rack chain break**: A neighbour splashed for lethal damage whose own rack is empty is Destroyed (cold wreckage, standard crew path) without detonating; it emits no splash and the chain terminates at it. Each chain link is evaluated against its own `rack_empty`.
- [ ] **HE kill on Disabled tank**: An HE finishing shot on a Disabled tank produces burning wreckage (blocks hex 2 turns), not an empty hex.
- [ ] **AP kill on Disabled tank**: An AP finishing shot on a Disabled tank produces cold wreckage (blocks hex 2 turns).
- [ ] **Fire — burn tick**: A burning tank loses exactly 1 HP at the start of each of its turns while Fire status is active.
- [ ] **Fire — auto-detonation Turn 3**: A tank still burning at the start of Turn 3 of its fire (not extinguished) triggers Ammo Detonation at end of that turn.
- [ ] **Extinguish — AP cost and movement**: Extinguishing costs 1 AP and prevents the tank from moving that turn.
- [ ] **Extinguish — shallow water free**: Entering a shallow water or ford hex extinguishes Fire immediately with no AP cost.
- [ ] **Push precondition**: A push declaration is rejected if `pusher_weight − target_weight < 1` (after all modifiers).
- [ ] **Push — free back hex**: Displaced target gains Disoriented status. Pusher does not gain Disoriented.
- [ ] **Push — wall back hex**: Target takes 2 damage + D6 crit; pusher takes −1 HP; neither moves.
- [ ] **Push — cliff/deep water**: Target transitions to Destroyed regardless of current HP or state.
- [ ] **Push — chain**: A push into a lighter tank behind the target initiates a recursive chain push resolving in order.
- [ ] **Turret Locked**: A tank with Turret Locked cannot rotate its turret independently; barrel direction changes only when hull rotates (1 AP per 60°).
- [ ] **Track Damaged**: A tank with Track Damaged has its maximum hex movement reduced by 1.
- [ ] **Suppression — no Ambush**: A suppressed tank cannot enter Ambush mode (and therefore cannot declare Reaction Fire) for 1 turn. Suppression applies to all enemy tanks adjacent to the impact hex of any Heavy tank shot.
- [ ] **Ammo switch cost**: Non-Medium classes pay +1 AP per ammo type switch; Medium switches for free.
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
| HEAT penetration | Narrow jet flash on armor face | High-frequency jet burn sound | MVP |
| Fire status applied | Flame sprite on tank; distinct color overlay | Crackling fire loop | MVP |
| Fire extinguish | Smoke puff animation | Hissing steam sound | MVP |
| Ammo Detonation | Large explosion replacing tank; hex cleared | Massive detonation; rumble | MVP |
| Push displaced | Tank slides one hex; dust trail | Grinding metal + impact thud | MVP |
| Push pinned — wall | Tank impact shake; sparks on wall face | Heavy crunch + recoil grunt | MVP |
| Critical hit — Track Damaged | Track break particle | Metallic snap + grinding | MVP |
| Critical hit — Turret Locked | Turret ring jam indicator | Mechanical jam click | MVP |
| Critical hit — Gun Damaged | Gun barrel smoke + droop indicator | Metallic groan | MVP |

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
| Crit roll result | Center screen pop-up, 2 seconds | On crit resolution | When crit roll triggers |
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
| Ammo carry counts (uniform across classes) | `design/gdd/combat-system.md` §3.3/§3.4 | `ammo_carry[ammo_type]` (AP 5 / HE 3 / HEAT 2) | Self / data |
| Hill hex high-ground flag | `design/gdd/terrain.md` | Hill hex `is_high_ground` property | Data dependency |
| Forest axis blocking | `design/gdd/terrain.md` | Forest hex `blocks_fire_axis` rule | Rule dependency |
| Shallow/deep water definition | `design/gdd/terrain.md` | Water hex `water_depth` classification | Rule dependency |
| Cliff hex instant-destroy rule | `design/gdd/terrain.md` | Cliff push destination rule | Rule dependency |
| Trench push weight modifier | `design/gdd/terrain.md` | Trench `push_weight_bonus` | Rule dependency |
| Anti-tank ditch stuck duration | `design/gdd/terrain.md` | Anti-tank ditch `stuck_turns` | Data dependency |
| Smoke axis sight blocking | `design/gdd/terrain.md` | Smoke hex `blocks_sight_axis` rule | Rule dependency |
| Reaction Fire / Ambush window | `design/gdd/turn-structure.md` | Ambush declaration rule | Rule dependency |
| End-of-turn fire spread phase | `design/gdd/turn-structure.md` | End-of-turn phase sequence | State trigger |
| Initiative order | `design/gdd/turn-structure.md` | Initiative value field | Ownership handoff |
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
| Does HE AoE deal full `he_damage_base` (4) to adjacent hexes, or a reduced splash value? Source material does not specify. | game-designer | Before systems-designer implements HE resolution | Pending |
| Which is the canonical penetration gate — raw pen-vs-armor (Formula 4.2) or rank-margin (Formula 4.2a)? | game-designer | Before combat resolution is implemented | Resolved 2026-06-06: **Formula 4.2a (rank-margin) is the canonical gate.** Formula 4.2 / 4.1 are demoted to ricochet/glancing-angle geometry only, feeding into 4.2a. |
| What is the minimum arc range for SPG fire? Source material does not specify a minimum. | game-designer | Before tank-classes GDD is finalized | Pending |
| Does the Cover modifier from Disabled tank (+2 side cover) stack with terrain cover? If so, what is the cap? | game-designer | Before terrain GDD is finalized | Pending |
