# Tank Classes

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-07-30
> **Last Verified**: 2026-07-30
> **Implements Pillar**: Depth Without Complexity

## Summary

Iron Hex fields three tank classes — Light, Medium, and Heavy — each of which poses a distinct tactical question to the player rather than simply scaling power up or down. Each class has a fixed base stat block that defines its combat identity; per-class upgrades and crew skills layer onto these values without changing the class identity. The three classes are designed to be viable in different map conditions and squad compositions, with asymmetric strengths that create intransitive balance across the roster.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None`

---

## Overview

Tank classes are the foundational unit of play in Iron Hex. Before a match begins the player assembles a squad of three tanks, choosing from three classes: Light (Scout), Medium (Universal), and Heavy (Anchor). Each class occupies a distinct tactical niche defined by its base stat block and one or two unique passive or active rules. The Light asks "how far can I reach?"; the Medium asks "what does this situation need right now?"; the Heavy asks "can I hold this ground?" No single class answer dominates — each breaks down in conditions where another excels, and squad composition determines which questions the player must answer on a given map.

---

## Player Fantasy

**Light (Scout):** The player should feel nimble, dangerous, and slightly reckless — a knife that slips through gaps the enemy thought were sealed. The fantasy is the outmaneuver: using superior mobility to appear where the opponent cannot respond, taking the shot, and evaporating before retaliation. Correctly played, the Light player feels like they are three moves ahead. Incorrectly played, one fire crit collapses the fantasy in a single turn, reinforcing that speed is the only real protection.

**Medium (Universal):** The player should feel adaptive and competent — a generalist who reads the board and fills whatever gap the squad needs. The fantasy is resourcefulness: switching ammunition types for free while specialists pay a toll, closing flanks that opened, acting as the connective tissue between an anchor and a scout. The Medium player rarely has the most dramatic moments but consistently enables them. The satisfaction is tactical elegance, not spectacle.

**Heavy (Anchor):** The player should feel immovable — a wall that zones the map by its presence alone. The fantasy is dominance of a specific hex: enemies must either commit to cracking the Bastion head-on or spend precious MP routing around it. When the Heavy holds a chokepoint and Suppression pins adjacent enemies in place, the player should feel the board bending around their position. The weakness — flanking — should feel like a genuine tactical triumph for the enemy, not a design oversight.

**Primary MDA Aesthetics:** Challenge (mastery of class-specific constraints) and Expression (squad composition as strategic identity).

---

## Detailed Design

### Core Rules

#### Shared Rules (All Classes)

1. Every tank belongs to exactly one class. Class cannot change during a match.
2. The base stat block for each class is fixed at match start. Upgrades and crew skills modify these values additively or multiplicatively as specified in `design/gdd/upgrades-synergies.md` and `design/gdd/crew-system.md`; they do not override the base values.
3. All three classes share the same two-currency action menu — **MP** for movement and hull rotation, one **Action Token** for the turn's single deed — with exceptions noted per class below. Unless a class rule explicitly waives a cost, the standard costs from the Action Cost Table (`design/gdd/turn-structure.md`) apply. *(The per-class AP/turn budget was removed 2026-07-30; see that document's Design History.)*
4. A tank transitions to **Disabled** when its HP reaches exactly 0 (overkill threshold not met) — it remains on the map as a capturable wreck. A tank transitions to **Destroyed** (HP = −1) when overkill threshold is met, Ammo Detonation triggers (requires non-empty rack — see `design/gdd/combat-system.md` §3.10), a finishing shot is dealt, or it is pushed into a cliff/deep water. HP may reach −1 as the Destroyed sentinel; it cannot go below −1. See `design/gdd/combat-system.md` §3.2, §3.10, and §4.3 for the full three-state model.
5. Armor values are directional: Front (F), Side (S), and Rear (R). Attacks resolve against the armor face corresponding to the attacker's relative hex direction.
6. A shot hits if Penetration >= target Armor on the relevant face. If Penetration < target Armor, the shot is deflected and deals 0 damage. There is no partial penetration.
7. Overkill occurs when a single hit reduces the target's HP below 0 and the excess damage (damage_dealt minus hp_current) equals or exceeds the class's Overkill Threshold. Overkill triggers a bonus effect defined in `design/gdd/combat-system.md`.
8. Weight determines bridge and terrain traversal limits per `design/gdd/terrain.md`. Weight is a fixed class property and cannot be modified by upgrades.
9. All classes have a turret and may rotate their firing arc independently of hull facing **for free and without limit** (`turn-structure.md` Action Cost Table). Rotating the *hull* — which is what changes armor exposure — costs 1 MP.
10. Range is the maximum number of hexes between attacker and target (inclusive of target hex, exclusive of attacker hex) for a direct-fire shot. All classes have range 6 (uniform; bench/feel tuning 2026-06-18 — widened from 4 so the flanking cycle has room to develop on the vertical-slice boards). Shots beyond range are not permitted.
10a. **MP budget** *(replaces the former Max Move cap, 2026-07-30)*: A tank's movement is governed by a single per-turn **MP** pool — Light 3, Medium 2, Heavy 1 — restored at the start of each round. MP pays for hexes of movement (1 per hex on flat ground, 2 on a difficult foundation, Light 1 — `terrain.md`), for hull rotation (1 per 60°), and for an ammo switch (1, Medium 0). There is no second cap on hexes moved: the budget *is* the cap. The former Max Move values were 3/2/1 and carry over unchanged as the MP values, so class reach is unaltered. Terrain modifiers (Road +1 MP, Forest −1 MP), the Light's pass-through discount, and status penalties (Suppression / Track Damaged −1 MP, floor 0) all act on this one pool. The difficult-entry guarantee (`turn-structure.md` rule 6) ensures a 1-MP Heavy can still enter a 2-MP hex as its first move.

#### Light — Scout

11. The Light receives **3 MP per turn** (Medium 2, Heavy 1) — the widest reach on the roster and the most spare MP for correcting its hull angle after a drive.
12. **Free Hull Rotation**: The first **hull** rotation the Light makes each turn costs 0 MP. Subsequent hull rotations in the same turn cost 1 MP each. *(Restated 2026-07-30: the rule formerly read "first rotation action"; turret traverse is now free for every class, so the waiver only has meaning on the hull. In practice this is the Light's ability to arrive somewhere **and** present the face it chooses — a 3-MP drive plus a free square-up.)*
13. **Pass-Through Move**: The Light may move through hexes occupied by friendly tanks without spending MP for those transited hexes. The Light cannot end its movement on a hex occupied by any unit. Pass-through move does not apply to enemy-occupied hexes.
14. The Light's low HP (3) and thin side/rear armor (2/1) mean that two Fire ticks (−1 HP/turn) can reduce HP by 2, leaving the tank one hit from destruction. This is a deliberate fragility, not a bug.

#### Medium — Universal

15. **Free Ammo Switch**: When the Medium switches ammunition type, the switch costs 0 MP. All other classes pay 1 MP to switch ammunition type. This waiver is worth strictly more after the 2026-07-30 economy change than before it: a Heavy holds only 1 MP, so loading a different shell now costs it its entire turn of movement, while the Medium re-arms and still drives its full 2 hexes.
16. The Medium has no unique passive or active ability beyond the free ammo switch. This is intentional; the Medium's advantage is flexibility, not a single power spike.

#### Heavy — Anchor

17. **Bastion (Passive)**: If the Heavy **moves 0 hexes** during turn N, Bastion (+3 Front Armor) is active from the end of turn N through all of turn N+1, until the Heavy next moves. Bastion applies only to the Front armor face; Side and Rear armor are unaffected.
    - Bastion activates at the end of the Heavy's turn when it moved no hexes that turn. It remains active throughout the following turn until the Heavy moves a hex, at which point Bastion deactivates immediately.
    - **Trigger is hexes moved, not MP spent** *(clarified 2026-07-30)*: MP now also pays for hull rotation and ammo switches, and neither breaks Bastion. A stationary Heavy may turn to face the threat, or load a different shell, and keep its +3 Front — which is exactly the fantasy (a dug-in gun re-aiming), and it preserves the pre-2026-07-30 behaviour where rotation was not a movement action.
    - Bastion does not stack with itself from multiple turn cycles. The +3 bonus is flat and replaces the prior turn's bonus (net effect is always exactly +3 Front while stationary).
18. **Suppression (Active)**: Every shot fired by the Heavy — regardless of whether it penetrates or deals damage — applies a Suppression status to all enemy tanks adjacent to the impact hex (including the target hex itself). Suppression lasts 1 turn and imposes: the target loses **1 MP** next turn AND cannot enter Ambush mode (and therefore cannot declare Reaction Fire); applied to all enemy tanks adjacent to the impact hex; lasts 1 turn. **The MP floor is 0** *(changed 2026-07-30, was a floor of 1 AP)*: a suppressed Heavy (1 MP) is pinned in place for the round. This is safe where the old floor was necessary, because Suppression **never touches the Action Token** — a fully suppressed tank still shoots. It denies ground, not agency.
    - Multiple Suppression applications to the same tank in the same turn do not stack; only one instance is active at a time, and the timer resets to the most recently applied instance.

### States and Transitions

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Bastion Active (Heavy only) | Heavy ends turn N having moved 0 hexes (hull rotation and ammo switch do not break it) | Heavy moves a hex during turn N+1 (deactivates immediately on that move) | Front Armor = base Front Armor + 3; active from end of turn N through turn N+1 until movement |
| Bastion Inactive (Heavy only) | Heavy moves at least one hex during a turn | Heavy ends a subsequent turn having moved 0 hexes | Front Armor = base Front Armor (12) |
| Suppressed | Hit by any Heavy shot while adjacent to (or at) the impact hex | Start of the suppressed tank's next turn after the turn it was suppressed | Target loses 1 MP next turn (floor 0) AND cannot enter Ambush mode (and therefore cannot declare Reaction Fire); the Action Token is untouched; lasts 1 turn |
| Free Hull Rotation Available (Light only) | Start of Light's turn | Light uses its first hull rotation | Next hull rotation this turn costs 0 MP |
| Free Hull Rotation Spent (Light only) | Light uses its first hull rotation | Start of Light's next turn | Subsequent hull rotations this turn cost 1 MP |
| Disabled | HP = 0 (overkill not met) | Receiving a finishing shot, being pushed into cliff/deep water, or Ammo Detonation (requires non-empty rack — see combat-system.md §3.10) | Immobile wreck; capturable; blocks hex; grants +2 side cover to adjacent tanks |
| Destroyed | HP = −1 (overkill met, Ammo Detonation [requires non-empty rack — see combat-system.md §3.10], finishing shot, or environmental push) | N/A (terminal state) | Tank removed from board (or leaves wreckage per ammo type); cannot act; not capturable |

### Interactions with Other Systems

**Combat System (`design/gdd/combat-system.md`):**
- Provides: base stat values (HP, Armor F/S/R, Penetration, Damage, MP/turn, Range, Overkill Threshold) as inputs to all combat resolution calculations.
- Receives: damage output after penetration check; overkill result; the MP and Action-Token costs of actions.
- The Heavy's Suppression status is applied by this system's "shot resolved" event. Combat System is responsible for enforcing the −1 MP (floor 0) and ambush-block on affected units' next turn.

**Terrain System (`design/gdd/terrain.md`):**
- Provides: Weight class property; terrain traversal ratings per class (see Terrain x Class table in Formulas section — non-authoritative, see the reconciliation banner there). **Deep water is impassable to all classes; no class is otherwise terrain-blocked** (`terrain.md` Foundation table, 2026-07-12 — the former Heavy water barrier is removed; class identity is now the Light MP discount). The barrier stays removed under the MP economy only because of the difficult-entry guarantee (`turn-structure.md` rule 6) — a 1-MP Heavy could otherwise never pay a 2-MP entry.
- Receives: which hexes are accessible to which class; any terrain-sourced armor or movement modifiers.

**Upgrades & Synergies (`design/gdd/upgrades-synergies.md`):**
- Receives: base stat block as the values that per-class upgrades modify. All upgrade effects are additive or multiplicative deltas on the values defined here.
- Provides: modified stat values during a match after upgrade application.

**Crew System (`design/gdd/crew-system.md`):**
- Receives: class identity to determine which crew skills are available. Crew skills are class-gated.
- Provides: crew skill bonuses that modify class stat values or add conditional abilities.

**Garage & Supply (`design/gdd/garage-supply.md`):**
- Receives: class roster and preset squad compositions (Wedge, Armor, Ghost, Asymmetry, Custom) are managed in this system.
- Provides: the squad of three tanks (with classes assigned) that enters a match.

---

## Formulas

### Base Stat Block

| Stat | Light | Medium | Heavy |
|------|-------|--------|-------|
| HP | 3 | 5 | 8 |
| Armor F | 4 | 7 | 12 |
| Armor S | 2 | 4 | 7 |
| Armor R | 1 | 2 | 3 |
| Penetration | 4 | 6 | 9 |
| GunRank | 1 | 2 | 3 |
| ArmorRank | 1 | 2 | 3 |
| Damage | 2 | 3 | 5 |
| MP/turn | 3 | 2 | 1 |
| Action Tokens/turn | 1 | 1 | 1 |
| Turret | Yes | Yes | Yes |
| Range | 6 | 6 | 6 |
| Weight | 1 | 2 | 3 |
| Overkill Threshold | >=2 | >=3 | >=4 |

**Unique values of note:** Light is the only class with 3 MP/turn (its speed identity rides entirely on MP, the free first hull rotation, and pass-through — the per-unit Initiative system was removed, and the AP budget was removed 2026-07-30; see turn-structure.md). **Every class holds exactly one Action Token**, so firepower per turn is flat across the roster: class differences are reach, armor angle, and gun quality — never how many things a tank does per turn. Note the derived stat **threat range = MP + Range**: Light 9, Medium 8, Heavy 7 — this is the number that governs how early contact happens and it feeds `min_deployment_separation`. Heavy has the highest GunRank (3) and ArmorRank (3): it front-penetrates lower classes but is itself frontally **AP-proof against the entire roster** — no gun out-ranks it, so a Heavy's front cannot be cracked head-on (Heavy-vs-Heavy front rank_margin = 3 + (−1) − 3 = −1 → ricochet) and a Heavy must be flanked. GunRank and ArmorRank (both on a 1–3 per-class scale, single value per class — NOT per zone, NOT a 1–5 scale) feed Combat's canonical rank-margin penetration gate (`design/gdd/combat-system.md` Formula 4.2a, AP only); raw Penetration/armor face values feed the ricochet/glancing-angle geometry (Formula 4.2 / 4.1).

### Penetration Check

> **Canonical gate**: The authoritative penetration decision lives in Combat (`design/gdd/combat-system.md` Formula 4.2a) and uses the **rank margin** `rank_margin = gunRank + faceTierBonus − armorRank_effective` (faceTierBonus: front −1, side 0, rear +1; **AP shells only**); `rank_margin >= 0` penetrates. The net rule: front penetrates only a strictly-higher rank, side an equal-or-higher rank, rear a gun at most one rank below — so a gun two ranks below (Light vs Heavy) cannot penetrate any face except a pre-breached rear. The raw pen-vs-armor comparison below is retained for ricochet/glancing-angle geometry only and is no longer the penetration decision on its own.

```
penetrates = (attacker.Penetration >= defender.Armor[face])
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| attacker.Penetration | int | 4–9 | Base stat block + upgrades | Attacker's penetration value (ricochet/glancing geometry input) |
| defender.Armor[face] | int | 1–15 | Base stat block + upgrades + Bastion | Defender's armor on the struck face (F/S/R) |
| attacker.GunRank | int | 1–3 | Base stat block + upgrades | Gun rank — input to Combat's canonical rank-margin gate (per-class single value: Light 1, Medium 2, Heavy 3) |
| defender.ArmorRank | int | 1–3 | Base stat block + upgrades | Armor rank — input to Combat's canonical rank-margin gate (per-class single value: Light 1, Medium 2, Heavy 3); NOT per-zone, NOT a 1–5 scale |

**Expected output:** boolean. If false, 0 damage is dealt. If true, proceed to damage step. The canonical gate is the rank-margin comparison; this raw comparison supplies ricochet/glancing geometry to it.

**Bastion modifier:** When Heavy has Bastion Active, defender.Armor[Front] = 12 + 3 = 15. All other faces are unaffected.

### Damage Application

```
hp_remaining = tank.HP - damage_dealt
damage_dealt = (penetrates ? attacker.Damage : 0)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| attacker.Damage | int | 2–5 | Base stat block + upgrades | Damage value if shot penetrates |
| tank.HP | int | 0–8 | Current HP tracked in match state | Tank's remaining hit points |

**Expected output range for hp_remaining:** −1 to 8. HP follows the three-state sentinel model (combat-system.md §4.3): HP > 0 = Active; HP = 0 = Disabled (capturable); HP = −1 = Destroyed (overkill threshold met / Ammo Detonation [requires non-empty rack — see combat-system.md §3.10] / finishing shot / environmental). HP does not go below −1.

### Overkill Check

Overkill is only evaluated when a shot would reduce the target's HP below 0 (i.e., `damage_dealt > hp_current`). In all other cases overkill does not trigger.

```
excess_damage = damage_dealt - hp_current   -- only evaluated when damage_dealt > hp_current
overkill = (excess_damage >= class.OverkillThreshold)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| damage_dealt | int | 1–5 | Damage formula output | Damage after penetration check (only reach this step if > 0) |
| hp_current | int | 1–8 | Current HP tracked in match state | Target's HP before this hit (must be ≥1 for the tank to still be alive) |
| excess_damage | int | 1–5 | Computed | Damage in excess of the target's remaining HP; only computed when `damage_dealt > hp_current` |
| class.OverkillThreshold | int | 2–4 | Base stat block | Minimum excess damage required to trigger overkill |

**Expected output:** boolean. Overkill bonus effect is defined in `design/gdd/combat-system.md`.

**Worked examples (Heavy, OverkillThreshold = 4):**
- Heavy at HP 4, hit for 5 damage → `damage_dealt (5) > hp_current (4)` → `excess_damage = 5 − 4 = 1` → `1 < 4` → **NOT overkill** → tank transitions to **Disabled** at `hp_current = 0` and is capturable (`combat-system.md` §3.2/§4.3 — a sub-threshold lethal hit never produces Destroyed; "Destroyed" is reserved for the overkill / detonation / Fire-Turn-3 / terrain-kill paths and is **not** capturable).
- Heavy at HP 1, hit for 5 damage → `damage_dealt (5) > hp_current (1)` → `excess_damage = 5 − 1 = 4` → `4 >= 4` → **Overkill** → tank is Destroyed with overkill bonus effect.
- Heavy at HP 6, hit for 5 damage → `damage_dealt (5) ≤ hp_current (6)` → overkill not evaluated; tank survives at HP 1.

### Suppression MP Reduction

```
suppressed_mp = max(0, tank.BaseMP - 1)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| tank.BaseMP | int | 1–3 | Base stat block (Light 3, Medium 2, Heavy 1) | MP the tank would have this turn before Suppression |

**Expected output range:** 0 (suppressed Heavy — pinned for the round) to 2 (suppressed Light). **The floor is 0, not 1** *(changed 2026-07-30)*: the old floor of 1 AP existed to guarantee the tank could still do *something* on its turn, and the Action Token now guarantees that structurally — Suppression never touches it. Suppression does not stack with Track Damaged; the total MP penalty caps at −1 (`combat-system.md` §3.2).

### Class Comparison (Relative Ratings, 1–3 Stars)

| Rating Dimension | Light | Medium | Heavy |
|-----------------|-------|--------|-------|
| Mobility | 3 | 2 | 1 |
| Armor | 1 | 2 | 3 |
| Firepower | 1 | 2 | 3 |
| Reach (MP + Range) | 3 | 2 | 1 |
| Hull Agility (spare MP for facing) | 3 | 2 | 1 |
| Zone Control | 1 | 2 | 3 |

These are descriptive ratings for player communication (squad builder UI), not numeric inputs to any formula.

### Terrain Traversal Ratings (Stars; X = Impassable)

| Terrain Type | Light | Medium | Heavy |
|-------------|-------|--------|-------|
| Field | 1 | 2 | 3 |
| Forest | 3 | 2 | 1 |
| Hill | 2 | 2 | 2 |
| City | 2 | 2 | 3 |
| Trench | 1 | 2 | 3 |
| Shallow water | 3 | 2 | 2 |
| Deep water | X | X | X |
| Rubble | 2 | 2 | 1 |

Higher star rating = better traversal efficiency (less MP or greater benefit). X = class cannot enter that terrain type.

> **⚠️ Reconciliation note (2026-07-12):** this qualitative star table predates the terrain Foundation rework and is **not authoritative** — `design/gdd/terrain.md` Foundation table is the canonical source for movement cost and passability. Under the rework: **only Deep water is impassable** (to all classes — Heavy can now enter shallow water); Mud, Ford, and Rocky were removed; Hill was formalized; the Light pays 1 MP on Sand/Shallow/Hill where others pay 2 (and a 1-MP Heavy relies on the difficult-entry guarantee, `turn-structure.md` rule 6, to enter them at all). This star table (with its distinct names Field/City/Rubble/Hill and its Forest/Trench movement entries that terrain.md treats as Cover) needs a dedicated reconciliation pass to merge the two terrain taxonomies. Flagged, not yet done.

### Recommended Squad Compositions

| Composition | Classes | Difficulty | Tactical Profile |
|------------|---------|------------|-----------------|
| Triple Medium | 3x Medium | Starter (Low) | Maximum flexibility; no hard counters but no dominant niche |
| Aggression-Anchor | 2x Light + 1x Heavy | Medium | Fast flanking pair supported by Bastion anchor |
| Classical Trio | 1x Light + 1x Medium + 1x Heavy | Medium | Full role coverage; standard strategic toolkit |
| Slow Zone | 2x Heavy + 1x Medium | High | Dual Bastion anchors; slow advance; punishes opponent overextension |
| Chaos Speed | 3x Light | High | Maximum MP and reach; collapses if any tank is destroyed early |

Unlockable preset compositions (Wedge, Armor, Ghost, Asymmetry, Custom) are detailed in `design/gdd/garage-supply.md`.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Light uses pass-through and ends on the exit hex of a friendly tank | The Light must declare a valid ending hex before the move is resolved. If no valid hex exists, the pass-through move is not permitted and an alternate action must be chosen. | Units cannot share hexes; the pass-through benefit is transit, not occupation. |
| Heavy moves 0 hexes because it has no valid move destination | Bastion activates normally. The trigger is hexes moved, not available moves. If the Heavy cannot move (blocked), Bastion is still active. | Prevents penalizing the Heavy for being cornered. |
| Heavy is suppressed and has Bastion active simultaneously | Both effects apply independently. The suppressed Heavy has 0 MP on its next turn (1 − 1, floor 0) and an ambush-block; Bastion status depends on whether the Heavy moved, not whether it was suppressed. Since 0 MP means it cannot move, Suppression in effect *guarantees* Bastion stays up. | Orthogonal state machines; the interaction happens to favour the defender, which is consistent with Bastion being a stationary bonus. |
| Multiple Heavies fire at the same target in the same turn; target is adjacent to both impact hexes | Suppression does not stack. Only one Suppression instance is active; the timer resets to the most recent application. The −1 MP penalty is applied once regardless of hit count. | Caps MP denial at −1 so no amount of concentrated Heavy fire can strip more than one turn of movement. |
| Light's free hull rotation is interrupted by loss of tank (destroyed mid-turn by reaction fire) | State is discarded with the tank. The free hull rotation is a per-turn state on the Light instance; destruction removes the instance. | Terminal state supersedes all other states. |
| Damage from a shot produces excess_damage exactly equal to a class's Overkill Threshold | Overkill triggers. The threshold condition is >= (greater than or equal to), so hitting the threshold exactly qualifies. | Consistent with the >= operator defined in the Overkill Check formula. |
| Heavy's Bastion is active and a Side or Rear shot is fired | Bastion provides no protection. Side armor remains 7; Rear armor remains 3. The +3 bonus applies only to the Front face. | Bastion is explicitly a front-armor buff; flanking is the intended counter-strategy. |
| Suppression applied to a Heavy (1 MP) | The Heavy operates with 0 MP next turn — it cannot move or rotate its hull. It still holds its Action Token and fires or ambushes normally. | Agency is preserved by the token, not by an MP floor; Suppression denies ground, not the turn. |
| Medium switches ammo on the same turn it fires | Both are permitted and never compete: the switch costs 0 MP for the Medium and firing costs the Action Token. A Light or Heavy pays 1 MP for the switch, which competes with movement but never with the shot. | Free ammo switch is a cost waiver, not a restriction on sequencing; and MP never gates firing. |
| Heavy (1 MP) switches ammo | The switch consumes its entire MP budget: the Heavy re-arms or repositions, never both. It still fires that turn. | This is the intended cost of the Heavy's 1 MP and the reason the Medium's free-switch waiver is valuable. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| `design/gdd/combat-system.md` | This depends on Combat System | Consumes: penetration resolution rules, damage application, overkill bonus effects, ambush rules, status MP penalties. Provides: base stat values used in all combat calculations. |
| `design/gdd/turn-structure.md` | Bidirectional | Provides: per-class MP budget and Action Token count. Consumes: the Action Cost Table, the MP accounting rules, and the difficult-entry guarantee (rule 6). |
| `design/gdd/terrain.md` | Bidirectional | Provides: Terrain x Class traversal ratings table and Weight values. Receives: terrain movement cost modifiers applied to each class. |
| `design/gdd/upgrades-synergies.md` | Upgrades depends on this | Provides: base stat block as the canonical starting values for all upgrade deltas. Upgrades system cannot create stat values; it only modifies values declared here. |
| `design/gdd/crew-system.md` | Crew depends on this | Provides: class identity for crew skill gating. Crew system accesses this to determine available skills per class. |
| `design/gdd/garage-supply.md` | Garage depends on this | Provides: class roster, stat summaries for squad builder display, and Recommended Squad Compositions table. Squad assembly is owned by Garage & Supply. |

---

## Tuning Knobs

All values in the Base Stat Block table are tuning knobs. They live in an external data file (path: `assets/data/tank_classes.json` or equivalent per engine). The values below highlight the highest-leverage knobs and their categories.

| Parameter | Class | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|-------|--------------|------------|----------|-------------------|-------------------|
| MP/turn | Light | 3 | 2–4 | Feel | Wider flanking reach and more spare MP for hull angle — NOT more shots: every class holds exactly 1 Action Token (turn-structure.md rule 6a), so MP is a reach/facing edge, never extra fire. Also raises Light threat range (`MP + 6`), which should push `min_deployment_separation` up in step | Light loses its reach identity; at 2 MP it is a Medium with pass-through |
| MP/turn | Heavy | 1 | 1–2 | Feel | At 2 MP the Heavy can move *and* fix its facing in one turn, which materially weakens the "must be flanked / must be pre-positioned" identity and the value of the Medium's free ammo switch | Below 1 the Heavy cannot move at all (invalid) |
| Bastion Bonus (Front Armor) | Heavy | +3 | +2 to +5 | Curve | Stationary Heavy becomes harder to crack frontally | Bastion becomes less threatening; rush strategies increase in dominance |
| Heavy Front Armor (Base) | Heavy | 12 | 10–14 | Curve | Harder to penetrate without flanking; choke hold strengthens | Coordinated fire becomes mandatory; diversity loss |
| Suppression MP Penalty | Heavy | −1 | −1 to −2 | Feel | Greater denial of enemy ground; at −2 a Medium is also pinned outright (its whole budget), which near a Heavy chokepoint reads as a lockout | At 0 Suppression is only the ambush-block |
| Light HP | Light | 3 | 3–4 | Curve | Light survives one more fire crit; reduces one-shot risk | At 2 HP, any penetrating hit from Heavy is lethal; too fragile |
| Overkill Threshold (Light) | Light | >=2 | >=2 to >=3 | Curve | Harder to overkill the Light; requires more concentrated fire | Light already at threshold; reducing further is not meaningful |
| Medium Penetration | Medium | 6 | 5–7 | Curve | Medium can crack Heavy side armor (7) more reliably | Medium loses threat against Heavy flank; specialist reads weaken |

All numeric values in `assets/data/tank_classes.json` must be exposed for runtime tuning. No class stat may be hardcoded.

---

## Visual/UI Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| Bastion Active (Heavy stationary) | Heavy hex outline pulses with a reinforced border indicator; Front armor value in inspect panel shows bolded/highlighted +3 | Low resonant hum on activation | MVP |
| Bastion Deactivated (Heavy moves) | Reinforced border indicator fades; armor value returns to base | Subtle deactivation click | MVP |
| Suppression Applied | Suppressed tank hex shows a suppression icon; the MP pip readout on the suppressed tank shows the reduced value with an indicator, and the Action Token indicator must stay visibly *unaffected* so the player reads "pinned, still dangerous" | Impact thud + suppression static crackle | MVP |
| Suppression Expires | Suppression icon fades from hex | Short clear tone | MVP |
| Light Free Hull Rotation Available | The hull-rotation control shows a "Free" label for the first use of the turn | None required | MVP |
| Light Pass-Through Move | Ghost path preview shows allied hexes as pass-through (different color from normal path) | None required | MVP |
| Class identity in squad builder | Each class has a distinct silhouette, color-coded class badge, and star-rating bars for Mobility/Armor/Firepower/Reach/Hull Agility/Zone visible in the roster panel | None required | MVP |
| Terrain impassable (any class on Deep water) | Hex highlighted in red/blocked state when any tank attempts to path through Deep water | Error tone | MVP |

### UI Requirements (Squad Builder)

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Class name and role label (e.g., "Light — Scout") | Tank card in squad builder | Static | Always visible |
| Base stat block summary (HP, Armor F/S/R, Pen, Dmg, MP, Range, threat range) | Expanded tank card or tooltip | Static | On card expand or hover |
| Star ratings (Mobility/Armor/Firepower/Reach/Hull Agility/Zone) | Tank card in squad builder | Static | Always visible |
| Unique ability description | Tank card in squad builder | Static | Always visible |
| Recommended compositions panel | Squad builder sidebar | Static | Always visible |
| Terrain traversal ratings per class | Tooltip or info tab in squad builder | Static | On demand |
| Weight value | Tooltip or info tab | Static | On demand |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Penetration check resolves against Armor face | `design/gdd/combat-system.md` | Penetration vs Armor resolution rule | Rule dependency |
| Overkill bonus effect | `design/gdd/combat-system.md` | Overkill bonus definition | Rule dependency |
| Costs for actions (move, hull/turret rotate, fire, ammo switch) | `design/gdd/turn-structure.md` | Action Cost Table (MP and Action Token) | Rule dependency |
| Status MP penalties (Suppression, Track Damaged) | `design/gdd/combat-system.md` | −1 MP, floor 0, non-stacking (§3.2) | Data dependency |
| Ambush actions and ambush-block | `design/gdd/combat-system.md` | Ambush rule and ambush-block status | Rule dependency |
| Terrain traversal ratings table | `design/gdd/terrain.md` | Terrain x Class traversal ratings | Data dependency |
| Weight limits terrain and bridge access | `design/gdd/terrain.md` | Weight-based traversal restriction | Rule dependency |
| Per-class upgrades layer onto base stats | `design/gdd/upgrades-synergies.md` | Upgrade delta application to base stat block | Ownership handoff |
| Crew skills are class-gated | `design/gdd/crew-system.md` | Class-gated crew skill availability | Rule dependency |
| Squad assembly and preset compositions | `design/gdd/garage-supply.md` | Squad builder and preset roster | Ownership handoff |

---

## Acceptance Criteria

### Functional Criteria

- [ ] All three classes are selectable in the squad builder and can be placed in any of three squad slots.
- [ ] Each class's base stat block matches the values in the Base Stat Block table exactly at match start (before any upgrades or crew skills apply).
- [ ] Light receives 3 MP at the start of each turn, Medium 2, Heavy 1; every class receives exactly 1 Action Token.
- [ ] Light's first **hull** rotation each turn costs 0 MP; all subsequent hull rotations cost 1 MP. Turret rotation is free for every class, always, and no class rule alters that.
- [ ] Light may move through ally-occupied hexes without MP cost for those hexes and cannot end movement on an occupied hex.
- [ ] Medium's ammo switch costs 0 MP; Light and Heavy pay 1 MP. No class pays a token for an ammo switch.
- [ ] Bastion activates at the end of any Heavy turn in which it moved 0 hexes, adding exactly +3 to Front Armor (not Side or Rear); the bonus is active from that moment through the entirety of the following turn.
- [ ] Bastion deactivates immediately when the Heavy moves a hex during the turn Bastion is active. Hull rotation and an ammo switch — both of which cost MP — do NOT deactivate it.
- [ ] Every Heavy shot applies Suppression to all enemies adjacent to or at the impact hex, regardless of penetration result.
- [ ] Suppression reduces the affected tank's MP by 1 on its next turn with a **floor of 0**, and never reduces or blocks its Action Token (a suppressed tank at 0 MP can still fire).
- [ ] Suppression prevents ambush actions on the affected tank's next turn.
- [ ] Multiple Suppression applications to the same tank in the same turn do not stack; only one instance is tracked; the MP penalty also does not stack with Track Damaged (−1 total).
- [ ] Deep water is impassable to every class; Shallow water is passable to every class (Light pays 1 MP to enter, Medium and Heavy pay 2 — a Heavy entering as its first move of the turn does so via the difficult-entry guarantee and ends with 0 MP).
- [ ] Weight values for all classes match the stat block (Light 1, Medium 2, Heavy 3) and are read by the terrain system.
- [ ] No stat value in the Base Stat Block is hardcoded in implementation; all values are read from `assets/data/tank_classes.json` (or equivalent).

### Experiential Criteria (Playtesting)

- [ ] **Light feel:** Playtesters describe the Light as "fast" or "slippery" without being prompted. At least one playtester per session attempts a pass-through flanking maneuver unprompted by the third match.
- [ ] **Heavy feel:** Playtesters holding a chokepoint with a stationary Heavy describe the experience as "holding ground" or "zone control" rather than frustration at low speed.
- [ ] **Medium feel:** Playtesters do not describe the Medium as "boring" or "useless." The free ammo switch is noticed and used in at least 60% of matches where a Medium is fielded.
- [ ] **Class differentiation:** After two sessions, playtesters can articulate each class's role in their own words without reference to documentation.
- [ ] **Light identity after the AP removal:** playtesters still describe the Light as meaningfully different from the Medium, and can name *what* the difference is (reach / arriving already angled / driving through allies). If the only answer is "it moves one more hex", the class has thinned out — see the Open Question below.
- [ ] **Bastion clarity:** Playtesters understand that Bastion requires the Heavy to remain stationary without reading a tooltip in at least 75% of post-session surveys.
- [ ] **Suppression read:** Playtesters understand that a Heavy shot suppresses adjacent enemies (not just the target) after one observed instance, without requiring explanation.
- [ ] **No dominant composition:** In aggregate playtesting data across 20+ matches, no single squad composition wins >50% of matches against a diverse opponent pool.

### Performance Criteria

- [ ] Class stat lookup and state evaluation (Bastion check, Suppression application) complete within 1ms per tank per turn on target hardware.
- [ ] Squad builder with all three classes loaded renders within the frame budget defined in `CLAUDE.md` technical preferences.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does Suppression interact with the initiative system? | game-designer | — | **RESOLVED (2026-07-10):** N/A — the Initiative system was removed (IGOUGO). Suppression's tempo cost is now −1 MP only (combat-system.md §3.2; restated from −1 AP on 2026-07-30). |
| Should the Heavy's Bastion activate on turn 1 if the Heavy has not yet moved? (Rules as written: yes, if it moved 0 hexes.) | game-designer | Before playtesting begins | Pending |
| Is the Light distinct enough from the Medium now that the 3-AP budget is gone? It is Medium +1 MP, +1 free hull rotation, and pass-through. | game-designer | Before Vertical Slice | Open — first watch the playtest criterion above. Cheapest lever is `mp_budget_light` 3 → 4, but that raises Light threat range to 10 and should push `min_deployment_separation` to 10 in step. A lever that does *not* touch pacing: give the Light a second free hull rotation, or make its pass-through also ignore wrecks. |
| Should the Heavy get an MP-free ammo switch, given that 1 MP makes any switch cost its whole turn of movement? | game-designer | Before Vertical Slice | Open — deliberately NOT granted, because the Medium's free-switch waiver is the Medium's whole identity and duplicating it on the Heavy erases that. Revisit only if playtest shows Heavies never switching shells at all. |
