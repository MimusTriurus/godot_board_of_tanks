# Tank Classes

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-05-30
> **Last Verified**: 2026-05-30
> **Implements Pillar**: Depth Without Complexity

## Summary

Iron Hex fields four tank classes — Light, Medium, Heavy, and SPG — each of which poses a distinct tactical question to the player rather than simply scaling power up or down. Each class has a fixed base stat block that defines its combat identity; per-class upgrades and crew skills layer onto these values without changing the class identity. The four classes are designed to be viable in different map conditions and squad compositions, with asymmetric strengths that create intransitive balance across the roster.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None`

---

## Overview

Tank classes are the foundational unit of play in Iron Hex. Before a match begins the player assembles a squad of three tanks, choosing from four classes: Light (Scout), Medium (Universal), Heavy (Anchor), and SPG (Sniper). Each class occupies a distinct tactical niche defined by its base stat block and one or two unique passive or active rules. The Light asks "how far can I reach?"; the Medium asks "what does this situation need right now?"; the Heavy asks "can I hold this ground?"; the SPG asks "can I eliminate the threat before it reaches me?" No single class answer dominates — each breaks down in conditions where another excels, and squad composition determines which questions the player must answer on a given map.

---

## Player Fantasy

**Light (Scout):** The player should feel nimble, dangerous, and slightly reckless — a knife that slips through gaps the enemy thought were sealed. The fantasy is the outmaneuver: using superior mobility to appear where the opponent cannot respond, taking the shot, and evaporating before retaliation. Correctly played, the Light player feels like they are three moves ahead. Incorrectly played, one fire crit collapses the fantasy in a single turn, reinforcing that speed is the only real protection.

**Medium (Universal):** The player should feel adaptive and competent — a generalist who reads the board and fills whatever gap the squad needs. The fantasy is resourcefulness: switching ammunition types for free while specialists pay a toll, closing flanks that opened, acting as the connective tissue between an anchor and a scout. The Medium player rarely has the most dramatic moments but consistently enables them. The satisfaction is tactical elegance, not spectacle.

**Heavy (Anchor):** The player should feel immovable — a wall that zones the map by its presence alone. The fantasy is dominance of a specific hex: enemies must either commit to cracking the Bastion head-on or spend precious AP routing around it. When the Heavy holds a chokepoint and Suppression chains fire to deny adjacent enemy AP, the player should feel the board bending around their position. The weakness — flanking — should feel like a genuine tactical triumph for the enemy, not a design oversight.

**SPG (Sniper):** The player should feel like a precision instrument operating at a different tempo than the rest of the battle. The fantasy is the long-range elimination: identifying a Heavy from six hexes away, rotating the entire hull to align the fire axis, and knowing with certainty that GunRank 3 matches the Heavy's ArmorRank 3 — rank_margin = 0, front penetration guaranteed. The SPG rewards positional pre-planning because rotating is costly. When the SPG is protected and well-positioned, the player feels like they are playing chess while opponents play checkers. When a Light reaches the flank, the paper-thin side armor (ArmorRank 1) converts that feeling instantly to vulnerability. Raw Penetration 11 communicates this dominance in the targeting panel's geometry view; the actual gate that makes it real is GunRank 3.

**Primary MDA Aesthetics:** Challenge (mastery of class-specific constraints) and Expression (squad composition as strategic identity).

---

## Detailed Design

### Core Rules

#### Shared Rules (All Classes)

1. Every tank belongs to exactly one class. Class cannot change during a match.
2. The base stat block for each class is fixed at match start. Upgrades and crew skills modify these values additively or multiplicatively as specified in `design/gdd/upgrades-synergies.md` and `design/gdd/crew-system.md`; they do not override the base values.
3. All four classes share the same AP-cost action menu with exceptions noted per class below. Unless a class rule explicitly waives a cost, the standard AP costs from `design/gdd/combat-system.md` apply.
4. A tank transitions to **Disabled** when its HP reaches exactly 0 (overkill threshold not met) — it remains on the map as a capturable wreck. A tank transitions to **Destroyed** (HP = −1) when overkill threshold is met, Ammo Detonation triggers (requires non-empty rack — see `design/gdd/combat-system.md` §3.10), a finishing shot is dealt, or it is pushed into a cliff/deep water. HP may reach −1 as the Destroyed sentinel; it cannot go below −1. See `design/gdd/combat-system.md` §3.2, §3.10, and §4.3 for the full three-state model.
5. Armor values are directional: Front (F), Side (S), and Rear (R). Attacks resolve against the armor face corresponding to the attacker's relative hex direction. Roof armor applies when attacked from above (e.g., indirect fire, certain terrain elevation interactions per `design/gdd/terrain.md`).
6. A shot hits if Penetration >= target Armor on the relevant face. If Penetration < target Armor, the shot is deflected and deals 0 damage. There is no partial penetration.
7. Overkill occurs when a single hit reduces the target's HP below 0 and the excess damage (damage_dealt minus hp_current) equals or exceeds the class's Overkill Threshold. Overkill triggers a bonus effect defined in `design/gdd/combat-system.md`.
8. Weight determines bridge and terrain traversal limits per `design/gdd/terrain.md`. Weight is a fixed class property and cannot be modified by upgrades.
9. Turret-equipped tanks (Light, Medium, Heavy) may rotate their firing arc independently of hull facing at standard AP cost. SPGs have no turret: rotating to aim requires rotating the entire chassis (hull rotation action), which costs AP per `design/gdd/combat-system.md`.
10. Range is the maximum number of hexes between attacker and target (inclusive of target hex, exclusive of attacker hex) for a direct-fire shot. SPG range is 6; all other classes range is 4. Shots beyond range are not permitted.
10a. **Max Move cap**: The number of hexes a tank may move in a single turn is hard-capped at its class **Max Move** value (Light 3, Medium 2, Heavy 1, SPG 2), regardless of how much AP it has available or spends on movement. AP is a *necessary* but not *sufficient* condition for movement — a tank with surplus AP may not exceed its Max Move cap by spending more AP on additional move actions. The cap is applied per turn and resets at the start of each of the tank's turns. The Track Damaged status reduces the effective Max Move cap by 1 (to a minimum of 0); other movement modifiers (terrain cost, pass-through) affect AP cost per hex, not the cap itself. A tank whose effective cap is 0 (e.g. Heavy with Track Damaged) cannot move that turn.

#### Light — Scout

11. The Light receives **3 AP per turn** (all other classes receive 2 AP per turn).
12. **Free Rotation**: The first rotation action taken by the Light each turn costs 0 AP. Subsequent rotations in the same turn cost standard AP.
13. **Pass-Through Move**: The Light may move through hexes occupied by friendly tanks without spending AP for those transited hexes. The Light cannot end its movement on a hex occupied by any unit. Pass-through move does not apply to enemy-occupied hexes.
14. The Light's low HP (3) and thin side/rear armor (2/1) mean that a single fire critical hit can reduce HP by 2, leaving the tank one hit from destruction. This is a deliberate fragility, not a bug.

#### Medium — Universal

15. **Free Ammo Switch**: When the Medium switches ammunition type, the action costs 0 AP. All other classes pay +1 AP to switch ammunition type (standard cost applies even if the base action costs 0 AP for that class).
16. The Medium has no unique passive or active ability beyond the free ammo switch. This is intentional; the Medium's advantage is flexibility, not a single power spike.

#### Heavy — Anchor

17. **Bastion (Passive)**: If the Heavy spends 0 AP on movement during turn N, Bastion (+3 Front Armor) is active from the end of turn N through all of turn N+1, until the Heavy next moves. Bastion applies only to the Front armor face; Side and Rear armor are unaffected.
    - Bastion activates at the end of the Heavy's turn when 0 movement AP were spent that turn. It remains active throughout the following turn until the Heavy spends any AP on a movement action, at which point Bastion deactivates immediately.
    - Bastion does not stack with itself from multiple turn cycles. The +3 bonus is flat and replaces the prior turn's bonus (net effect is always exactly +3 Front while stationary).
18. **Suppression (Active)**: Every shot fired by the Heavy — regardless of whether it penetrates or deals damage — applies a Suppression status to all enemy tanks adjacent to the impact hex (including the target hex itself). Suppression lasts 1 turn and imposes: the target loses 1 AP next turn AND cannot enter Ambush mode (and therefore cannot declare Reaction Fire); applied to all enemy tanks adjacent to the impact hex; lasts 1 turn. AP cannot be reduced below 1 by Suppression alone (minimum 1 AP).
    - Multiple Suppression applications to the same tank in the same turn do not stack; only one instance is active at a time, and the timer resets to the most recently applied instance.

#### SPG — Sniper

19. The SPG has **no turret**. Its fire axis is always aligned with its hull facing. To change the fire direction, the player must use a hull rotation action, which rotates the entire chassis. Hull rotation costs standard AP per `design/gdd/combat-system.md`.
20. The SPG has **Range 6**, the longest base range in the game. This is the only class with a range value other than 4.
21. The SPG's rear and side armor values (1 and 3 respectively) are the lowest in the game. Any penetrating hit from the side or rear by any class is likely to deal full damage.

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
- Provides: base stat values (HP, Armor F/S/R, Roof, Penetration, Damage, AP/turn, Range, Initiative, Overkill Threshold) as inputs to all combat resolution calculations.
- Receives: damage output after penetration check; overkill result; AP costs for actions.
- The Heavy's Suppression status is applied by this system's "shot resolved" event. Combat System is responsible for enforcing the -1 AP and ambush-block on affected units' next turn.

**Terrain System (`design/gdd/terrain.md`):**
- Provides: Weight class property; terrain traversal ratings per class (see Terrain x Class table in Formulas section). Heavy and SPG cannot enter water hexes.
- Receives: which hexes are accessible to which class; any terrain-sourced armor or movement modifiers.

**Initiative System (`design/gdd/initiative.md`):**
- Provides: Base Initiative value per class (Light 5, Medium 3, Heavy 1, SPG 2). These are the starting values for turn-order calculation.
- Receives: final initiative order for each turn.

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

| Stat | Light | Medium | Heavy | SPG |
|------|-------|--------|-------|-----|
| HP | 3 | 5 | 8 | 6 |
| Armor F | 4 | 7 | 12 | 9 |
| Armor S | 2 | 4 | 7 | 3 |
| Armor R | 1 | 2 | 3 | 1 |
| Roof Armor | 1 | 2 | 3 | 1 |
| Penetration | 4 | 6 | 9 | 11 |
| GunRank | 1 | 2 | 3 | 3 |
| ArmorRank | 1 | 2 | 3 | 1 |
| Damage | 2 | 3 | 5 | 4 |
| AP/turn | 3 | 2 | 2 | 2 |
| Max Move | 3 | 2 | 1 | 2 |
| Turret | Yes | Yes | Yes | No |
| Range | 4 | 4 | 4 | 6 |
| Base Initiative | 5 | 3 | 1 | 2 |
| Weight | 1 | 2 | 3 | 2 |
| Overkill Threshold | >=2 | >=3 | >=4 | >=3 |

**Unique values of note:** Light is the only class with 3 AP/turn and Base Initiative 5. SPG is the only class without a turret and with Range 6. The SPG is a **glass cannon** in rank terms: GunRank 3 (shared with Heavy — the highest rank, enabling the SPG to penetrate Heavy front armour at rank_margin = 3+0−3 = 0) paired with ArmorRank 1 (the lowest in the game, tied with Light), so any penetrating return fire is decisive. The SPG's "Heavy killer" fantasy is expressed through **rank reach**, not raw Penetration 11 — GunRank 3 is what allows front penetration of a Heavy; Penetration 11 is a geometry/range stat feeding Formula 4.1/4.2 ricochet behaviour only. GunRank and ArmorRank (both on a 1–3 per-class scale, single value per class — NOT per zone, NOT a 1–5 scale) feed Combat's canonical rank-margin penetration gate (`design/gdd/combat-system.md` Formula 4.2a); raw Penetration/armor face values feed the ricochet/glancing-angle geometry (Formula 4.2 / 4.1).

### Penetration Check

> **Canonical gate**: The authoritative penetration decision lives in Combat (`design/gdd/combat-system.md` Formula 4.2a) and uses the **rank margin** `rank_margin = gunRank + faceTier − armorRank_effective` (faceTier: front=0, side=1, rear=2); `rank_margin >= 0` penetrates. The SPG's Heavy-killing capability comes from GunRank 3 matching Heavy's ArmorRank 3 (margin = 3+0−3 = 0 → penetrates frontally) — not from raw Penetration 11, which feeds only the ricochet/glancing-angle geometry below. The raw pen-vs-armor comparison below is retained for that geometry only and is no longer the penetration decision on its own.

```
penetrates = (attacker.Penetration >= defender.Armor[face])
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| attacker.Penetration | int | 4–11 | Base stat block + upgrades | Attacker's penetration value (ricochet/glancing geometry input) |
| defender.Armor[face] | int | 1–15 | Base stat block + upgrades + Bastion | Defender's armor on the struck face (F/S/R/Roof) |
| attacker.GunRank | int | 1–3 | Base stat block + upgrades | Gun rank — input to Combat's canonical rank-margin gate (per-class single value: Light 1, Medium 2, Heavy 3, SPG 3) |
| defender.ArmorRank | int | 1–3 | Base stat block + upgrades | Armor rank — input to Combat's canonical rank-margin gate (per-class single value: Light 1, Medium 2, Heavy 3, SPG 1); NOT per-zone, NOT a 1–5 scale |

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
- Heavy at HP 4, hit for 5 damage → `damage_dealt (5) > hp_current (4)` → `excess_damage = 5 − 4 = 1` → `1 < 4` → **NOT overkill** → tank is Destroyed but capturable (no overkill bonus).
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

| Rating Dimension | Light | Medium | Heavy | SPG |
|-----------------|-------|--------|-------|-----|
| Mobility | 3 | 2 | 1 | 2 |
| Armor | 1 | 2 | 3 | 1 |
| Firepower | 1 | 2 | 3 | 2 |
| AP Economy | 3 | 2 | 2 | 2 |
| Initiative | 3 | 2 | 1 | 2 |
| Zone Control | 1 | 2 | 3 | 2 |

These are descriptive ratings for player communication (squad builder UI), not numeric inputs to any formula.

### Terrain Traversal Ratings (Stars; X = Impassable)

| Terrain Type | Light | Medium | Heavy | SPG |
|-------------|-------|--------|-------|-----|
| Field | 1 | 2 | 3 | 3 |
| Forest | 3 | 2 | 1 | 1 |
| Hill | 2 | 2 | 2 | 3 |
| City | 2 | 2 | 3 | 1 |
| Trench | 1 | 2 | 3 | 2 |
| Water | 2 | 2 | X | X |
| Rubble | 2 | 2 | 1 | 2 |

Higher star rating = better traversal efficiency (fewer AP or greater benefit). X = class cannot enter that terrain type. Heavy and SPG cannot enter water hexes. This table is consumed by `design/gdd/terrain.md` to resolve movement costs and restrictions.

### Recommended Squad Compositions

| Composition | Classes | Difficulty | Tactical Profile |
|------------|---------|------------|-----------------|
| Triple Medium | 3x Medium | Starter (Low) | Maximum flexibility; no hard counters but no dominant niche |
| Aggression-Anchor | 2x Light + 1x Heavy | Medium | Fast flanking pair supported by Bastion anchor |
| Classical Trio | 1x Light + 1x Medium + 1x Heavy | Medium | Full role coverage; standard strategic toolkit |
| Sniper-Shield-Escort | 1x SPG + 1x Heavy + 1x Light | Medium | Long-range elimination, chokepoint control, flank protection |
| Slow Zone | 2x Heavy + 1x Medium | High | Dual Bastion anchors; slow advance; punishes opponent overextension |
| Chaos Speed | 3x Light | High | Maximum AP and Initiative; collapses if any tank is destroyed early |

Unlockable preset compositions (Wedge, Armor, Ghost, Asymmetry, Custom) are detailed in `design/gdd/garage-supply.md`.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Light uses pass-through and ends on the exit hex of a friendly tank | The Light must declare a valid ending hex before the move is resolved. If no valid hex exists, the pass-through move is not permitted and an alternate action must be chosen. | Units cannot share hexes; the pass-through benefit is transit, not occupation. |
| Heavy moves 0 hexes because it has no valid move destination | Bastion activates normally. The trigger is AP spent on movement actions, not available moves. If the Heavy cannot move (blocked), Bastion is still active provided no move AP was spent. | Prevents penalizing the Heavy for being cornered. |
| Heavy is suppressed and has Bastion active simultaneously | Both effects apply independently. Suppressed Heavy has -1 AP on its next turn and ambush-block; Bastion status depends on whether the Heavy moved this turn, not whether it was suppressed. | Suppression and Bastion are orthogonal state machines with no interaction defined. |
| Multiple Heavies fire at the same target in the same turn; target is adjacent to both impact hexes | Suppression does not stack. Only one Suppression instance is active; the timer resets to the most recent application. The -1 AP penalty is applied once regardless of hit count. | Prevents AP denial from reaching 0 or below; preserves the 1 AP minimum guarantee. |
| SPG attempts to fire without rotating to face the target | The shot is not permitted. The SPG fire action requires the target to be within the hull's current fire arc. If the target is not in arc, the player must spend a hull rotation action first. | No-turret is a hard constraint, not a soft suggestion. |
| Light's free rotation is interrupted by loss of tank (destroyed mid-turn by reaction fire) | State is discarded with the tank. Free rotation is a per-turn state on the Light instance; destruction removes the instance. | Terminal state supersedes all other states. |
| Damage from a shot produces excess_damage exactly equal to a class's Overkill Threshold | Overkill triggers. The threshold condition is >= (greater than or equal to), so hitting the threshold exactly qualifies. | Consistent with the >= operator defined in the Overkill Check formula. |
| SPG is adjacent to an enemy when it fires (within Range 1) | The shot is valid if the target is in the SPG's fire arc. Range 6 is a maximum, not a minimum. The SPG has no minimum range restriction in base rules. | Minimum range is not a stated base rule; it may be introduced via upgrades if desired. |
| Heavy's Bastion is active and a Side or Rear shot is fired | Bastion provides no protection. Side armor remains 7; Rear armor remains 3. The +3 bonus applies only to the Front face. | Bastion is explicitly a front-armor buff; flanking is the intended counter-strategy. |
| Suppression applied to a tank with 1 AP | The suppressed tank operates with 1 AP next turn (minimum enforced). The -1 reduction is calculated but floored at 1. | Preserves agency; a tank can never be fully denied its turn by Suppression alone. |
| Medium switches ammo on the same turn it fires | Both actions are permitted. The Medium may switch ammunition (0 AP) and fire (standard AP cost) in the same turn, provided total AP spent does not exceed its AP/turn. | Free ammo switch is a cost waiver, not a restriction on sequencing. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| `design/gdd/combat-system.md` | This depends on Combat System | Consumes: action AP costs, penetration resolution rules, damage application, overkill bonus effects, ambush rules. Provides: base stat values used in all combat calculations. |
| `design/gdd/terrain.md` | Bidirectional | Provides: Terrain x Class traversal ratings table and Weight values. Receives: terrain movement cost modifiers applied to each class. |
| `design/gdd/initiative.md` | This depends on Initiative | Provides: Base Initiative values per class. Initiative system owns turn-order calculation. |
| `design/gdd/upgrades-synergies.md` | Upgrades depends on this | Provides: base stat block as the canonical starting values for all upgrade deltas. Upgrades system cannot create stat values; it only modifies values declared here. |
| `design/gdd/crew-system.md` | Crew depends on this | Provides: class identity for crew skill gating. Crew system accesses this to determine available skills per class. |
| `design/gdd/garage-supply.md` | Garage depends on this | Provides: class roster, stat summaries for squad builder display, and Recommended Squad Compositions table. Squad assembly is owned by Garage & Supply. |

---

## Tuning Knobs

All values in the Base Stat Block table are tuning knobs. They live in an external data file (path: `assets/data/tank_classes.json` or equivalent per engine). The values below highlight the highest-leverage knobs and their categories.

| Parameter | Class | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|-----------|-------|--------------|------------|----------|-------------------|-------------------|
| AP/turn | Light | 3 | 2–4 | Feel | More actions per turn; Light becomes harder to predict and counter | Light loses tempo advantage; may feel indistinct from Medium |
| Max Move | Light | 3 | 2–4 | Feel | Wider flanking reach per turn; harder to zone | Reduces pass-through value; Light easier to contain |
| Base Initiative | Light | 5 | 3–6 | Gate | Light acts earlier in turn order; more reactive power | Reduces the speed-identity of the Light |
| Base Initiative | Heavy | 1 | 1–2 | Gate | Heavy gets earlier turns; reduces tactical read-time for opponents | (Cannot go below 1) |
| Bastion Bonus (Front Armor) | Heavy | +3 | +2 to +5 | Curve | Stationary Heavy becomes harder to crack frontally; SPG loses parity | Bastion becomes less threatening; rush strategies increase in dominance |
| Heavy Front Armor (Base) | Heavy | 12 | 10–14 | Curve | Harder to penetrate without flanking; choke hold strengthens | SPG and coordinated fire become mandatory; diversity loss |
| Suppression AP Penalty | Heavy | -1 | -1 to -2 | Feel | Greater denial of enemy AP; adjacent tanks lose more tempo | At -2, approaches unfun lockout territory near Heavy chokepoints |
| SPG Penetration | SPG | 11 | 9–13 | Curve | Heavier classes become more vulnerable to SPG at range | SPG loses its "Heavy killer" identity |
| SPG GunRank | SPG | 3 | 2–4 | Curve | SPG clears more armour ranks via the canonical rank-margin gate | SPG loses penetration reach; reverts to a positional sniper only |
| SPG ArmorRank | SPG | 1 | 1–2 | Curve | SPG survives more return fire; erodes the glass-cannon identity | (Cannot go below 1) Reinforces the fragile-sniper fantasy |
| SPG Range | SPG | 6 | 5–7 | Gate | Larger safe zone for SPG; harder to close before it fires | Reduces SPG positional advantage; Light escort pressure increases |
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
| SPG Hull Rotation (for aim) | Full chassis rotation animation plays (distinct from turret rotation on other classes) | Mechanical chassis pivot sound | MVP |
| Class identity in squad builder | Each class has a distinct silhouette, color-coded class badge, and star-rating bars for Mobility/Armor/Firepower/AP/Initiative/Zone visible in the roster panel | None required | MVP |
| Terrain impassable for class (Heavy/SPG on water) | Hex highlighted in red/blocked state when those classes attempt to path through water | Error tone | MVP |

### UI Requirements (Squad Builder)

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Class name and role label (e.g., "Light — Scout") | Tank card in squad builder | Static | Always visible |
| Base stat block summary (HP, Armor F/S/R, Pen, Dmg, AP, Move, Init) | Expanded tank card or tooltip | Static | On card expand or hover |
| Star ratings (Mobility/Armor/Firepower/AP Economy/Initiative/Zone) | Tank card in squad builder | Static | Always visible |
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
| Base Initiative feeds turn-order calculation | `design/gdd/initiative.md` | Initiative calculation input | Data dependency |
| Terrain traversal ratings table | `design/gdd/terrain.md` | Terrain x Class traversal ratings | Data dependency |
| Weight limits terrain and bridge access | `design/gdd/terrain.md` | Weight-based traversal restriction | Rule dependency |
| Per-class upgrades layer onto base stats | `design/gdd/upgrades-synergies.md` | Upgrade delta application to base stat block | Ownership handoff |
| Crew skills are class-gated | `design/gdd/crew-system.md` | Class-gated crew skill availability | Rule dependency |
| Squad assembly and preset compositions | `design/gdd/garage-supply.md` | Squad builder and preset roster | Ownership handoff |

---

## Acceptance Criteria

### Functional Criteria

- [ ] All four classes are selectable in the squad builder and can be placed in any of three squad slots.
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
- [ ] SPG cannot fire without hull alignment to target; attempting an out-of-arc shot is rejected.
- [ ] SPG can fire at targets up to 6 hexes away; all other classes are limited to 4 hexes.
- [ ] Heavy and SPG cannot enter water hexes; all other classes can.
- [ ] Weight values for all classes match the stat block (Light 1, Medium 2, Heavy 3, SPG 2) and are read by the terrain system.
- [ ] No stat value in the Base Stat Block is hardcoded in implementation; all values are read from `assets/data/tank_classes.json` (or equivalent).

### Experiential Criteria (Playtesting)

- [ ] **Light feel:** Playtesters describe the Light as "fast" or "slippery" without being prompted. At least one playtester per session attempts a pass-through flanking maneuver unprompted by the third match.
- [ ] **Heavy feel:** Playtesters holding a chokepoint with a stationary Heavy describe the experience as "holding ground" or "zone control" rather than frustration at low speed.
- [ ] **SPG feel:** Playtesters with an escorted SPG describe the tension of hull rotation as meaningful rather than annoying; at least one per session comments on the satisfaction of a long-range Heavy kill.
- [ ] **Medium feel:** Playtesters do not describe the Medium as "boring" or "useless." The free ammo switch is noticed and used in at least 60% of matches where a Medium is fielded.
- [ ] **Class differentiation:** After two sessions, playtesters can articulate each class's role in their own words without reference to documentation.
- [ ] **Bastion clarity:** Playtesters understand that Bastion requires the Heavy to remain stationary without reading a tooltip in at least 75% of post-session surveys.
- [ ] **Suppression read:** Playtesters understand that a Heavy shot suppresses adjacent enemies (not just the target) after one observed instance, without requiring explanation.
- [ ] **No dominant composition:** In aggregate playtesting data across 20+ matches, no single squad composition wins >50% of matches against a diverse opponent pool.
- [ ] **SPG counterplay:** In at least 70% of matches where an SPG is present, the opposing player makes a deliberate flanking move toward the SPG rather than ignoring it.

### Performance Criteria

- [ ] Class stat lookup and state evaluation (Bastion check, Suppression application) complete within 1ms per tank per turn on target hardware.
- [ ] Squad builder with all four classes loaded renders within the frame budget defined in `CLAUDE.md` technical preferences.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does Suppression interact with the initiative system? (e.g., does a suppressed tank lose initiative for the following turn in addition to AP?) | game-designer | Before Initiative GDD is finalized | Pending |
| Is there a minimum range for SPG? (The base rules specify no minimum; some tactical games impose one to prevent abuse at point-blank.) | game-designer | Before combat-system.md is finalized | Pending |
| Should the Heavy's Bastion activate on turn 1 if the Heavy has not yet moved? (Rules as written: yes, if 0 move AP spent this turn.) | game-designer | Before playtesting begins | Pending |
| Do upgrades or crew skills have the ability to grant a turret to the SPG? (This would fundamentally change the class identity.) | upgrades-synergies author | Before upgrades-synergies.md is authored | Recommended: No — SPG turret-absence is a class pillar, not a tunable stat. |
