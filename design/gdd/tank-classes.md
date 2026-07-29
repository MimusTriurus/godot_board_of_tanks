# Tank Classes

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-05-30
> **Last Verified**: 2026-05-30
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

**Heavy (Anchor):** The player should feel immovable — a wall that zones the map by its presence alone. The fantasy is dominance of a specific hex: enemies must either commit to cracking the Bastion head-on or spend precious AP routing around it. When the Heavy holds a chokepoint and Suppression chains fire to deny adjacent enemy AP, the player should feel the board bending around their position. The weakness — flanking — should feel like a genuine tactical triumph for the enemy, not a design oversight.

**Primary MDA Aesthetics:** Challenge (mastery of class-specific constraints) and Expression (squad composition as strategic identity).

---

## Detailed Design

### Core Rules

#### Shared Rules (All Classes)

1. Every tank belongs to exactly one class. Class cannot change during a match.
2. The base stat block for each class is fixed at match start. Upgrades and crew skills modify these values additively or multiplicatively as specified in `design/gdd/upgrades-synergies.md` and `design/gdd/crew-system.md`; they do not override the base values.
3. All three classes share the same AP-cost action menu with exceptions noted per class below. Unless a class rule explicitly waives a cost, the standard AP costs from `design/gdd/combat-system.md` apply.
4. A tank transitions to **Disabled** when its HP reaches exactly 0 (overkill threshold not met) — it remains on the map as a capturable wreck. A tank transitions to **Destroyed** (HP = −1) when overkill threshold is met, Ammo Detonation triggers (requires non-empty rack — see `design/gdd/combat-system.md` §3.10), a finishing shot is dealt, or it is pushed into a cliff/deep water. HP may reach −1 as the Destroyed sentinel; it cannot go below −1. See `design/gdd/combat-system.md` §3.2, §3.10, and §4.3 for the full three-state model.
5. Armor values are directional: Front (F), Side (S), and Rear (R). Attacks resolve against the armor face corresponding to the attacker's relative hex direction.
6. A shot hits if Penetration >= target Armor on the relevant face. If Penetration < target Armor, the shot is deflected and deals 0 damage. There is no partial penetration.
7. Overkill occurs when a single hit reduces the target's HP below 0 and the excess damage (damage_dealt minus hp_current) equals or exceeds the class's Overkill Threshold. Overkill triggers a bonus effect defined in `design/gdd/combat-system.md`.
8. Weight determines bridge and terrain traversal limits per `design/gdd/terrain.md`. Weight is a fixed class property and cannot be modified by upgrades.
9. All classes have a turret and may rotate their firing arc independently of hull facing at standard AP cost.
10. Range is the maximum number of hexes between attacker and target (inclusive of target hex, exclusive of attacker hex) for a direct-fire shot. All classes have range 6 (uniform; bench/feel tuning 2026-06-18 — widened from 4 so the flanking cycle has room to develop on the vertical-slice boards). Shots beyond range are not permitted.
10a. **Max Move cap**: The number of hexes a tank may move in a single turn is hard-capped at its class **Max Move** value (Light 3, Medium 2, Heavy 1), regardless of how much AP it has available or spends on movement. AP is a *necessary* but not *sufficient* condition for movement — a tank with surplus AP may not exceed its Max Move cap by spending more AP on additional move actions. The cap is applied per turn and resets at the start of each of the tank's turns. Other movement modifiers (terrain cost, pass-through) affect AP cost per hex, not the cap itself. *(Note: the current Track Damaged status is an HE-side control effect that costs −1 AP, not a Max-Move reduction — see combat-system.md §3.2.)*

#### Light — Scout

11. The Light receives **3 AP per turn** (all other classes receive 2 AP per turn).
12. **Free Rotation**: The first rotation action taken by the Light each turn costs 0 AP. Subsequent rotations in the same turn cost standard AP.
13. **Pass-Through Move**: The Light may move through hexes occupied by friendly tanks without spending AP for those transited hexes. The Light cannot end its movement on a hex occupied by any unit. Pass-through move does not apply to enemy-occupied hexes.
14. The Light's low HP (3) and thin side/rear armor (2/1) mean that two Fire ticks (−1 HP/turn) can reduce HP by 2, leaving the tank one hit from destruction. This is a deliberate fragility, not a bug.

#### Medium — Universal

15. **Free Ammo Switch**: When the Medium switches ammunition type, the action costs 0 AP. All other classes pay +1 AP to switch ammunition type (standard cost applies even if the base action costs 0 AP for that class).
16. The Medium has no unique passive or active ability beyond the free ammo switch. This is intentional; the Medium's advantage is flexibility, not a single power spike.

#### Heavy — Anchor

17. **Bastion (Passive)**: If the Heavy spends 0 AP on movement during turn N, Bastion (+3 Front Armor) is active from the end of turn N through all of turn N+1, until the Heavy next moves. Bastion applies only to the Front armor face; Side and Rear armor are unaffected.
    - Bastion activates at the end of the Heavy's turn when 0 movement AP were spent that turn. It remains active throughout the following turn until the Heavy spends any AP on a movement action, at which point Bastion deactivates immediately.
    - Bastion does not stack with itself from multiple turn cycles. The +3 bonus is flat and replaces the prior turn's bonus (net effect is always exactly +3 Front while stationary).
18. **Suppression (Active)**: Every shot fired by the Heavy — regardless of whether it penetrates or deals damage — applies a Suppression status to all enemy tanks adjacent to the impact hex (including the target hex itself). Suppression lasts 1 turn and imposes: the target loses 1 AP next turn AND cannot enter Ambush mode (and therefore cannot declare Reaction Fire); applied to all enemy tanks adjacent to the impact hex; lasts 1 turn. AP cannot be reduced below 1 by Suppression alone (minimum 1 AP).
    - Multiple Suppression applications to the same tank in the same turn do not stack; only one instance is active at a time, and the timer resets to the most recently applied instance.

### States and Transitions

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Bastion Active (Heavy only) | Heavy ends turn N having spent 0 AP on movement | Heavy spends any AP on a movement action during turn N+1 (deactivates immediately on that action) | Front Armor = base Front Armor + 3; active from end of turn N through turn N+1 until movement |
| Bastion Inactive (Heavy only) | Heavy spends any AP on movement during a turn | Heavy ends a subsequent turn having spent 0 AP on movement | Front Armor = base Front Armor (12) |
| Suppressed | Hit by any Heavy shot while adjacent to (or at) the impact hex | Start of the suppressed tank's next turn after the turn it was suppressed | Target loses 1 AP next turn (min 1) AND cannot enter Ambush mode (and therefore cannot declare Reaction Fire); lasts 1 turn |
| Free Rotation Available (Light only) | Start of Light's turn | Light uses its first rotation action | Next rotation this turn costs 0 AP |
| Free Rotation Spent (Light only) | Light uses its first rotation action | Start of Light's next turn | Subsequent rotations this turn cost standard AP |
| Disabled | HP = 0 (overkill not met) | Receiving a finishing shot, being pushed into cliff/deep water, or Ammo Detonation (requires non-empty rack — see combat-system.md §3.10) | Immobile wreck; capturable; blocks hex; grants +2 side cover to adjacent tanks |
| Destroyed | HP = −1 (overkill met, Ammo Detonation [requires non-empty rack — see combat-system.md §3.10], finishing shot, or environmental push) | N/A (terminal state) | Tank removed from board (or leaves wreckage per ammo type); cannot act; not capturable |

### Interactions with Other Systems

**Combat System (`design/gdd/combat-system.md`):**
- Provides: base stat values (HP, Armor F/S/R, Penetration, Damage, AP/turn, Range, Overkill Threshold) as inputs to all combat resolution calculations.
- Receives: damage output after penetration check; overkill result; AP costs for actions.
- The Heavy's Suppression status is applied by this system's "shot resolved" event. Combat System is responsible for enforcing the -1 AP and ambush-block on affected units' next turn.

**Terrain System (`design/gdd/terrain.md`):**
- Provides: Weight class property; terrain traversal ratings per class (see Terrain x Class table in Formulas section — non-authoritative, see the reconciliation banner there). **Deep water is impassable to all classes; no class is otherwise terrain-blocked** (`terrain.md` Foundation table, 2026-07-12 — the former Heavy water barrier is removed; class identity is now the Light AP discount).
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
| AP/turn | 3 | 2 | 2 |
| Max Move | 3 | 2 | 1 |
| Turret | Yes | Yes | Yes |
| Range | 6 | 6 | 6 |
| Weight | 1 | 2 | 3 |
| Overkill Threshold | >=2 | >=3 | >=4 |

**Unique values of note:** Light is the only class with 3 AP/turn and Max Move 3 (its speed identity now rides entirely on AP + Max Move — the per-unit Initiative system was removed, see turn-structure.md). Heavy has the highest GunRank (3) and ArmorRank (3): it front-penetrates lower classes but is itself frontally **AP-proof against the entire roster** — no gun out-ranks it, so a Heavy's front cannot be cracked head-on (Heavy-vs-Heavy front rank_margin = 3 + (−1) − 3 = −1 → ricochet) and a Heavy must be flanked. GunRank and ArmorRank (both on a 1–3 per-class scale, single value per class — NOT per zone, NOT a 1–5 scale) feed Combat's canonical rank-margin penetration gate (`design/gdd/combat-system.md` Formula 4.2a, AP only); raw Penetration/armor face values feed the ricochet/glancing-angle geometry (Formula 4.2 / 4.1).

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

### Suppression AP Reduction

```
suppressed_ap = max(1, tank.BaseAP - 1)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| tank.BaseAP | int | 2–3 | Base stat block (or 2 for most classes, 3 for Light) | AP the tank would have this turn before Suppression |

**Expected output range:** 1 (minimum enforced) to 2 (Light suppressed). Suppression cannot reduce AP below 1.

### Class Comparison (Relative Ratings, 1–3 Stars)

| Rating Dimension | Light | Medium | Heavy |
|-----------------|-------|--------|-------|
| Mobility | 3 | 2 | 1 |
| Armor | 1 | 2 | 3 |
| Firepower | 1 | 2 | 3 |
| AP Economy | 3 | 2 | 2 |
| Tempo (AP + Move) | 3 | 2 | 1 |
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

Higher star rating = better traversal efficiency (fewer AP or greater benefit). X = class cannot enter that terrain type.

> **⚠️ Reconciliation note (2026-07-12):** this qualitative star table predates the terrain Foundation rework and is **not authoritative** — `design/gdd/terrain.md` Foundation table is the canonical source for movement cost and passability. Under the rework: **only Deep water is impassable** (to all classes — Heavy can now enter shallow water); Mud, Ford, and Rocky were removed; Hill was formalized; the Light pays 1 AP on Sand/Shallow/Hill where others pay 2. This star table (with its distinct names Field/City/Rubble/Hill and its Forest/Trench movement entries that terrain.md treats as Cover) needs a dedicated reconciliation pass to merge the two terrain taxonomies. Flagged, not yet done.

### Recommended Squad Compositions

| Composition | Classes | Difficulty | Tactical Profile |
|------------|---------|------------|-----------------|
| Triple Medium | 3x Medium | Starter (Low) | Maximum flexibility; no hard counters but no dominant niche |
| Aggression-Anchor | 2x Light + 1x Heavy | Medium | Fast flanking pair supported by Bastion anchor |
| Classical Trio | 1x Light + 1x Medium + 1x Heavy | Medium | Full role coverage; standard strategic toolkit |
| Slow Zone | 2x Heavy + 1x Medium | High | Dual Bastion anchors; slow advance; punishes opponent overextension |
| Chaos Speed | 3x Light | High | Maximum AP and Max Move; collapses if any tank is destroyed early |

Unlockable preset compositions (Wedge, Armor, Ghost, Asymmetry, Custom) are detailed in `design/gdd/garage-supply.md`.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Light uses pass-through and ends on the exit hex of a friendly tank | The Light must declare a valid ending hex before the move is resolved. If no valid hex exists, the pass-through move is not permitted and an alternate action must be chosen. | Units cannot share hexes; the pass-through benefit is transit, not occupation. |
| Heavy moves 0 hexes because it has no valid move destination | Bastion activates normally. The trigger is AP spent on movement actions, not available moves. If the Heavy cannot move (blocked), Bastion is still active provided no move AP was spent. | Prevents penalizing the Heavy for being cornered. |
| Heavy is suppressed and has Bastion active simultaneously | Both effects apply independently. Suppressed Heavy has -1 AP on its next turn and ambush-block; Bastion status depends on whether the Heavy moved this turn, not whether it was suppressed. | Suppression and Bastion are orthogonal state machines with no interaction defined. |
| Multiple Heavies fire at the same target in the same turn; target is adjacent to both impact hexes | Suppression does not stack. Only one Suppression instance is active; the timer resets to the most recent application. The -1 AP penalty is applied once regardless of hit count. | Prevents AP denial from reaching 0 or below; preserves the 1 AP minimum guarantee. |
| Light's free rotation is interrupted by loss of tank (destroyed mid-turn by reaction fire) | State is discarded with the tank. Free rotation is a per-turn state on the Light instance; destruction removes the instance. | Terminal state supersedes all other states. |
| Damage from a shot produces excess_damage exactly equal to a class's Overkill Threshold | Overkill triggers. The threshold condition is >= (greater than or equal to), so hitting the threshold exactly qualifies. | Consistent with the >= operator defined in the Overkill Check formula. |
| Heavy's Bastion is active and a Side or Rear shot is fired | Bastion provides no protection. Side armor remains 7; Rear armor remains 3. The +3 bonus applies only to the Front face. | Bastion is explicitly a front-armor buff; flanking is the intended counter-strategy. |
| Suppression applied to a tank with 1 AP | The suppressed tank operates with 1 AP next turn (minimum enforced). The -1 reduction is calculated but floored at 1. | Preserves agency; a tank can never be fully denied its turn by Suppression alone. |
| Medium switches ammo on the same turn it fires | Both actions are permitted. The Medium may switch ammunition (0 AP) and fire (standard AP cost) in the same turn, provided total AP spent does not exceed its AP/turn. | Free ammo switch is a cost waiver, not a restriction on sequencing. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| `design/gdd/combat-system.md` | This depends on Combat System | Consumes: action AP costs, penetration resolution rules, damage application, overkill bonus effects, ambush rules. Provides: base stat values used in all combat calculations. |
| `design/gdd/terrain.md` | Bidirectional | Provides: Terrain x Class traversal ratings table and Weight values. Receives: terrain movement cost modifiers applied to each class. |
| `design/gdd/upgrades-synergies.md` | Upgrades depends on this | Provides: base stat block as the canonical starting values for all upgrade deltas. Upgrades system cannot create stat values; it only modifies values declared here. |
| `design/gdd/crew-system.md` | Crew depends on this | Provides: class identity for crew skill gating. Crew system accesses this to determine available skills per class. |
| `design/gdd/garage-supply.md` | Garage depends on this | Provides: class roster, stat summaries for squad builder display, and Recommended Squad Compositions table. Squad assembly is owned by Garage & Supply. |

---

## Tuning Knobs

All values in the Base Stat Block table are tuning knobs. They live in an external data file (path: `assets/data/tank_classes.json` or equivalent per engine). The values below highlight the highest-leverage knobs and their categories.

| Parameter | Class | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|-------|--------------|------------|----------|-------------------|-------------------|
| AP/turn | Light | 3 | 2–4 | Feel | More actions per turn (move / rotate / reposition) — NOT more shots: the shot cap is 1/turn regardless of AP (turn-structure.md rule 6a), so the Light's 3 AP is a tempo/repositioning edge, not extra fire; Light becomes harder to predict and counter | Light loses tempo advantage; may feel indistinct from Medium |
| Max Move | Light | 3 | 2–4 | Feel | Wider flanking reach per turn; harder to zone | Reduces pass-through value; Light easier to contain |
| Bastion Bonus (Front Armor) | Heavy | +3 | +2 to +5 | Curve | Stationary Heavy becomes harder to crack frontally | Bastion becomes less threatening; rush strategies increase in dominance |
| Heavy Front Armor (Base) | Heavy | 12 | 10–14 | Curve | Harder to penetrate without flanking; choke hold strengthens | Coordinated fire becomes mandatory; diversity loss |
| Suppression AP Penalty | Heavy | -1 | -1 to -2 | Feel | Greater denial of enemy AP; adjacent tanks lose more tempo | At -2, approaches unfun lockout territory near Heavy chokepoints |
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
| Suppression Applied | Suppressed tank hex shows a suppression icon; AP display on suppressed tank shows reduced value with indicator | Impact thud + suppression static crackle | MVP |
| Suppression Expires | Suppression icon fades from hex | Short clear tone | MVP |
| Light Free Rotation Available | Rotation action in AP menu shows "Free" label for the first use | None required | MVP |
| Light Pass-Through Move | Ghost path preview shows allied hexes as pass-through (different color from normal path) | None required | MVP |
| Class identity in squad builder | Each class has a distinct silhouette, color-coded class badge, and star-rating bars for Mobility/Armor/Firepower/AP/Tempo/Zone visible in the roster panel | None required | MVP |
| Terrain impassable (any class on Deep water) | Hex highlighted in red/blocked state when any tank attempts to path through Deep water | Error tone | MVP |

### UI Requirements (Squad Builder)

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Class name and role label (e.g., "Light — Scout") | Tank card in squad builder | Static | Always visible |
| Base stat block summary (HP, Armor F/S/R, Pen, Dmg, AP, Move) | Expanded tank card or tooltip | Static | On card expand or hover |
| Star ratings (Mobility/Armor/Firepower/AP Economy/Tempo/Zone) | Tank card in squad builder | Static | Always visible |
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
| AP costs for actions (move, rotate, fire, ammo switch) | `design/gdd/combat-system.md` | Standard AP cost table | Rule dependency |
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
- [ ] Light receives 3 AP at the start of each turn; all other classes receive 2 AP.
- [ ] Light's first rotation each turn costs 0 AP; all subsequent rotations cost standard AP.
- [ ] Light may move through ally-occupied hexes without AP cost for those hexes and cannot end movement on an occupied hex.
- [ ] Medium's ammo switch action costs 0 AP; all other classes pay standard +1 AP for ammo switch.
- [ ] Bastion activates at the end of any Heavy turn in which 0 AP were spent on movement, adding exactly +3 to Front Armor (not Side or Rear); the bonus is active from that moment through the entirety of the following turn.
- [ ] Bastion deactivates immediately when the Heavy spends any AP on a movement action during the turn Bastion is active.
- [ ] Every Heavy shot applies Suppression to all enemies adjacent to or at the impact hex, regardless of penetration result.
- [ ] Suppression reduces the affected tank's AP by 1 on its next turn, with a floor of 1 AP.
- [ ] Suppression prevents ambush actions on the affected tank's next turn.
- [ ] Multiple Suppression applications to the same tank in the same turn do not stack; only one instance is tracked.
- [ ] Deep water is impassable to every class; Shallow water is passable to every class (Light pays 1 AP to enter, Medium and Heavy pay 2).
- [ ] Weight values for all classes match the stat block (Light 1, Medium 2, Heavy 3) and are read by the terrain system.
- [ ] No stat value in the Base Stat Block is hardcoded in implementation; all values are read from `assets/data/tank_classes.json` (or equivalent).

### Experiential Criteria (Playtesting)

- [ ] **Light feel:** Playtesters describe the Light as "fast" or "slippery" without being prompted. At least one playtester per session attempts a pass-through flanking maneuver unprompted by the third match.
- [ ] **Heavy feel:** Playtesters holding a chokepoint with a stationary Heavy describe the experience as "holding ground" or "zone control" rather than frustration at low speed.
- [ ] **Medium feel:** Playtesters do not describe the Medium as "boring" or "useless." The free ammo switch is noticed and used in at least 60% of matches where a Medium is fielded.
- [ ] **Class differentiation:** After two sessions, playtesters can articulate each class's role in their own words without reference to documentation.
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
| Does Suppression interact with the initiative system? | game-designer | — | **RESOLVED (2026-07-10):** N/A — the Initiative system was removed (IGOUGO). Suppression's tempo cost is now −1 AP only (combat-system.md §3.2). |
| Should the Heavy's Bastion activate on turn 1 if the Heavy has not yet moved? (Rules as written: yes, if 0 move AP spent this turn.) | game-designer | Before playtesting begins | Pending |
