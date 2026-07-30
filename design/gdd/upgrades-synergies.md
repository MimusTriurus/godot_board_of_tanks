# Upgrades & Synergies

> **Status**: Draft
> **Author**: systems-designer
> **Last Updated**: 2026-07-30
> **Last Verified**: 2026-07-30
> **Implements Pillar**: Depth Without Complexity

## Summary

Each tank earns three irreversible binary upgrade choices across a campaign, unlocked by operation milestones and supply expenditure. Upgrades reshape a tank's tactical role — they do not scale numbers multiplicatively. The synergy system emerges when crew abilities combine with upgrade choices to unlock new multi-step tactical sequences that no single element could produce alone.

> **Quick reference** — Layer: `Feature` · Priority: `Vertical Slice` · Key deps: `Tank Classes, Crew System`

## Overview

As tanks survive operations in Iron Hex, they unlock upgrade slots that present two mutually exclusive, permanently-committed choices (A or B). Slot 1 opens after Operation 1, Slot 2 after Operation 3, and Slot 3 — the Signature — after the individual tank has survived five battles. Each upgrade adjusts one or two stats or grants a single special ability; no upgrade doubles a tank's power. The design rule is a +20% shift in role, not a ×2 multiplier. The true amplification comes from crew: the right crew commander, driver, and gunner can transform an upgrade into a repeatable tactical sequence — a synergy that the upgrade alone could never produce.

## Player Fantasy

The player should feel like a veteran tank commander who has learned their machine's character over time. Choosing between Slot 1A and 1B is a statement of tactical identity — "this Light tank is a scout" or "this Light tank is a screen." Committing to a Signature should feel like the tank has earned a defining trait that the player has authored. When a synergy fires — Ghost entry into a forest, no Reaction Fire, smoke laid, side shot selected — the player should feel the satisfaction of a plan that clicked together from choices made three operations ago. The payoff is not random; it was constructed.

> **In service of the crew (primary loop — see `game-concept.md`).** Upgrades are a **support loop**, not a competing character arc. The tank's tactical identity is a *stage for its crew's story*: an upgrade choice shapes *how* a tank fights so that its named crew survive and advance (Fighter → Veteran → Ace). The emotional peak of a campaign is a kept Veteran/Ace crew, not the upgrade tree — Signatures make a tank memorable *because of who crews it*. This framing is deliberate so the two irreversible-choice systems (upgrades, crew ranks) reinforce one identity rather than competing for the player's attachment.

## Detailed Design

### Core Rules

**Slot Structure**

1. Each tank has exactly three upgrade slots: Slot 1, Slot 2, and Slot 3 (Signature).
2. Each slot offers exactly two options: A and B. The player must choose one.
3. All upgrade choices are irreversible. Once selected, the unchosen option is permanently unavailable for that tank.
4. Slots unlock sequentially — Slot 2 cannot be unlocked before Slot 1 is chosen; Slot 3 cannot be unlocked before Slot 2 is chosen.

**Unlock Conditions**

5. Slot 1 unlocks after Operation 1 (the tank has completed battle 3).
6. Slot 2 unlocks after Operation 3 (the tank has completed battle 9).
7. Slot 3 (Signature) unlocks when this specific tank has survived **7** battles (battles survived are tracked per tank, not per operation). *(Staggered from 5 to 7 per cross-review D4, 2026-07-03, so the Signature-unlock beat does not collide with the Crew "Brotherhood" milestone at 5 shared battles — the two prestige moments land separately rather than diluting each other.)*
8. "Survived" means the tank was not destroyed (burned out) during that battle. A tank that was damaged but recovered counts as surviving.

**Supply Costs**

9. Purchasing Slot 1 costs 3 supply.
10. Purchasing Slot 2 costs 4 supply.
11. Purchasing Slot 3 (Signature) costs 6 supply.
12. Supply is spent at the moment the upgrade is selected, not at unlock. A player may delay purchase after unlock conditions are met.
13. If the player cannot afford the supply cost at time of purchase, the upgrade cannot be selected until supply is available.

**Design Constraint (+20% Rule)**

14. No single upgrade doubles a core stat or grants more than one full extra action per turn in standard conditions.
15. Upgrades shift a tank's role along an existing axis (range, durability, mobility, information) by a bounded increment.

---

### Per-Class Upgrade Tables

#### Light Tank

| Slot | Option | Name | Effect |
|------|--------|------|--------|
| 1 | A | Recon Gun | +1 GunRank for this tank (gate-affecting: rank_margin uses GunRank 2 instead of 1). Range +1. Allows the Light to penetrate Medium front (2+0−2=0 → penetrates; base Light cannot: 1+0−2=−1 → ricochet). Raw pen value note: equivalent to approximately +2 pen in geometry terms, but the gate effect is the rank step. |
| 1 | B | Smoke Launcher | 1/battle: smoke an adjacent hex (**1 MP**, not the Action Token). Blocks fire axis 1 turn. *(Currency chosen 2026-07-30 to preserve the old cost: 1 AP of 3 never cost the Light its shot, and charging the token would both gut the upgrade and break the Ghost Ambush synergy, which needs Smoke **and** Ambush in one activation.)* |
| 2 | A | Forced Engine | **+1 MP (→4 total)**; **all hull rotations are free for this tank** (supersedes the class's free-*first*-rotation, Rule 12). Huge radius, hard to predict — and the one build that is never forced to choose between distance and armor angle. *(Resolved 2026-07-30: "free hull rotation" was ambiguous against the class waiver; reading it as unlimited is the one that gives the upgrade a distinct identity, and it is acceptable specifically on the Light, whose 4/2/1 armor is barely saved by angling anyway.)* |
| 2 | B | Low Silhouette | Raw geometry/cover bonus on side face (+1 to cover stack, non-gate — does not shift ArmorRank); enemy Reaction Fire range against this tank −1. This is a small defensive bonus that improves survivability without changing the rank-margin gate on the side face. |
| 3 (Sig) | A | Blitz | Once/battle: **+2 MP this turn (→5 MP total)** — a 5-hex dash, or 4 hexes arriving perfectly angled. **Rewritten 2026-07-30: the old payload no longer exists.** Blitz used to read "+1 AP (→4) — enables move 3 hexes AND fire in one turn", but under MP + Action Token a base Light *already* moves 3 and fires every turn, so the upgrade had become a no-op. +2 MP is the faithful re-home of its identity (a burst of speed), and it is deliberately larger than Forced Engine's permanent +1 because it fires once per battle. A more interesting alternative is flagged in Open Questions. |
| 3 (Sig) | B | Ghost | First forest entry per battle: Reaction Fire does not trigger. Guaranteed forest ambush approach. |

#### Medium Tank

| Slot | Option | Name | Effect |
|------|--------|------|--------|
| 1 | A | Composite Armor | +1 ArmorRank on front face (gate-affecting: armorRank_effective on front becomes 3 instead of 2; with the front faceTierBonus of −1, frontal penetration now requires GunRank ≥ 4 — nothing in the roster reaches it, so even a Heavy ricochets off the Composite Medium front: 3+(−1)−3 = −1). Side face: raw geometry/cover bonus (+1 to cover stack on side, non-gate — does not shift side ArmorRank). Favors holding position over maneuvering (a Light is already shut out frontally: 1+(−1)−3 = −3 → ricochet). Raw armor-value note: roughly +2 front / +1 side in legacy terms, but only the front rank step is gate-relevant. |
| 1 | B | Improved Optics | Reveals loaded ammo type and Reaction Fire status of all enemies within radius 3. Removes fog-of-intentions in that radius. |
| 2 | A | Expanded Magazine | +1 round of each ammo type; ammo switch grants +1 damage on that shot. |
| 2 | B | Rapid Fire | Once/battle: grants a **bonus Shoot-only Action Token** for that activation, so the tank fires twice; the second shot takes Pen −2 (overheat penalty). Same shape as the Autoloader's bonus token, but once per battle and with the penalty. |
| 3 (Sig) | A | Commander Tank | An ally within radius 2 gains **+1 MP** every 2 turns (alternating turns). Medium acts as a mobile squad hub. *(The aura moves ground, never firepower — every tank always has exactly one token, and no upgrade in this document hands out a general-purpose second one.)* |
| 3 (Sig) | B | Field Repair | Once/battle: spend the **Action Token** (and no movement this turn) to restore +2 HP. Statuses are not cleared; only HP is restored. *(Faithful port of the old 2 AP: for a 2-AP Medium that was the entire turn — no move, no shot — and token-plus-no-movement is the same total commitment.)* |

#### Heavy Tank

| Slot | Option | Name | Effect |
|------|--------|------|--------|
| 1 | A | Long Barrel | +1 GunRank for this tank (gate-affecting: rank_margin uses GunRank 4 instead of 3). Suppression radius extended to 2 hexes (from 1). Creates a large Zone of Control with Bastion. Raw pen note: equivalent to approximately +2 pen in geometry terms; the gate effect is the rank step, which does not change Heavy's penetration outcomes against the current class roster (GunRank 4 overshoots all existing ArmorRanks) but future-proofs against higher-ArmorRank targets and adds +1 to overmatch margin on all penetrating shots (see Formula 4.2b). |
| 1 | B | Spaced Armor | +1 ArmorRank on side face (gate-affecting: armorRank_effective on side becomes 4 instead of 3, so Medium side requires rank_margin = gunRank+1−4 ≥ 0, i.e. GunRank ≥ 3, meaning only Heavy can penetrate the side — Light and base Medium cannot). **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — the "first side critical result reduced by 1" half no longer applies; the +1 side-ArmorRank gate half stands; the crit-mitigation half is pending the upgrades/skills rework.)** Raw armor note: only the first point maps to a rank step. |
| 2 | A | Improved Bastion | +1 ArmorRank on front face while stationary in Bastion stance (gate-affecting: armorRank_effective on front becomes 4 instead of 3, so even a GunRank 3 gun cannot penetrate the Improved Bastion Heavy front: 3+0−4=−1 → ricochet). Raw armor note: equivalent to approximately +5 front armor in legacy terms; the gate effect is the rank step, which closes the front arc against all standard direct-fire classes. While stationary in Bastion, adjacent allies gain +1 armor on all faces (raw geometry/cover bonus for allies, non-gate). |
| 2 | B | Ram | Grants a **bonus Push-only Action Token** each activation, and any push by this Heavy shoves the target 1 hex away, advances the Heavy into the vacated hex (base push, combat-system.md §3.6) and deals **1 damage**. Also grants **+1 effective push weight**, so the Heavy can push a target of **equal** weight class — this is the home of the push-weight boost after the base "Charge push" action was removed (2026-07-12). No MP debuff to the target (push no longer disorients). *(Bonus-token shape added 2026-07-30: because push now spends the Action Token, an un-upgraded Heavy must choose between shoving and shooting. Ram is the designated release valve — it restores push-and-fire, and that restoration is now a large part of what the player is buying. Flagged as provisional in Open Questions; combat-system.md §3.6 carries the matching note.)* |
| 3 (Sig) | A | Fortress | While stationary, allies within radius 2 gain a **bonus Ambush-only Action Token** — normally declaring Ambush spends your one token, so the ally must choose between acting and overwatching; Fortress lets nearby allies do both. Re-home after Reaction AP was removed 2026-07-12, restated in token terms 2026-07-30; provisional — confirm in balance/playtest. |
| 3 (Sig) | B | Dreadnought | When any enemy is destroyed within radius 3, all remaining enemies suffer **−1 MP** on their next turn (floor 0, and it never touches their Action Token — same shape as Suppression, and it does **not** stack with Suppression or Track Damaged: the total MP debuff caps at −1, `combat-system.md` §3.2). |

---

### Summary Matrix

| Class | Slot 1A | Slot 1B | Slot 2A | Slot 2B | Sig A | Sig B |
|-------|---------|---------|---------|---------|-------|-------|
| Light | Recon Gun | Smoke Launcher | Forced Engine | Low Silhouette | Blitz | Ghost |
| Medium | Composite Armor | Improved Optics | Expanded Magazine | Rapid Fire | Commander Tank | Field Repair |
| Heavy | Long Barrel | Spaced Armor | Improved Bastion | Ram | Fortress | Dreadnought |

---

### Autoloader — the persistent second-shot upgrade (interaction with the one-token-per-turn economy)

> **Design context (2026-07-10, restated 2026-07-30).** The base action economy gives a tank **one Action Token per activation** (`action_tokens_per_turn = 1`, turn-structure.md rule 6a) — spendable on Shoot, Ambush, Push, Extinguish, or Field repair — which is what removes the IGOUGO alpha-strike. Firing twice in one activation is a **build reward**, and **Autoloader** is its canonical carrier — the upgrade turn-structure.md points to.

**Autoloader effect.** Grants the installed tank a **second Action Token that may only be spent on Shoot** (`autoloader_bonus_token = +1`). Unlike Rapid Fire (once/battle, below), Autoloader is **persistent** — the tank may fire twice on any of its turns for the rest of the campaign. Per ADR-0014 the effect is a flat delta **baked into the tank's combat state at battle setup** (it raises the token count; there is no runtime synergy graph).

Two consequences worth stating, because the restriction is the whole design:
- The bonus token is **Shoot-only**. It cannot be spent on Push, Extinguish, or Field repair — Autoloader is a *gun* upgrade, not a general "act twice" upgrade, and a general second token would let one tank douse a fire and still shoot, or shove and still shoot, which is exactly the economy the token model exists to hold.
- It **can** be spent on the second half of a fire-then-ambush: the base token fires and the bonus token pays for Ambush... **no** — Ambush is not Shoot, so the bonus token cannot pay for it. The legal ordering is the reverse: spend the **base** token on Ambush and the **bonus** token on a shot, which is how an Autoloader tank both fires on its own turn and holds a reaction (turn-structure.md rule 6a).
- It grants **no MP**. Firing has never cost MP and still doesn't, so an Autoloader tank's movement is unaffected — but it does need two shells in the rack.

**Relationship to Rapid Fire.** Rapid Fire (Medium Slot 2B) grants the same Shoot-only bonus token but **once per battle** and with **Pen −2** on the second shot; it is the cheap, limited path to a double-tap, and Autoloader is the expensive, permanent one. The two **do not stack past two shots per activation** — total shots are `min(2, 1 + autoloader_bonus_token + rapid_fire_token)`; with Autoloader installed, Rapid Fire's charge is redundant (both yield 2, and Autoloader's second shot is the better one since it takes no Pen penalty). This overlap is intentional (a limited early option that a Signature-tier permanent option later supersedes) and is flagged for the pending upgrades/crew rework to reconcile.

**Placement (OPEN — pending upgrades/crew rework).** Autoloader's exact slot and class assignment is deferred to the tracked upgrades/talents rework rather than displacing an existing binary A/B option here. Design intent: a **Signature-tier (Slot 3)** trait for a fire-rate-focused class (Medium or Light), because a permanent second Shoot token is a defining, campaign-long identity rather than an incremental bonus. Until placed, its **effect** above is canonical and referenced by turn-structure.md and the registries; only its slot coordinate is open.

---

### States and Transitions

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Locked | Tank created; slot has not yet met unlock condition | Unlock condition met AND supply cost paid | Slot is invisible or greyed out in Garage UI. Cannot be selected. |
| Unlocked — Pending | Unlock condition met (operation milestone or battle count); supply cost not yet paid OR player has not yet chosen | Player selects A or B and spends supply | Slot appears in Garage UI as a binary choice prompt. Upgrade effect is not active. |
| Chosen | Player selects A or B and supply cost is deducted | This state is permanent; no exit | Chosen upgrade is active on the tank. Unchosen option is removed from UI. Slot 3 only reachable from this state for the previous slot. |
| Unavailable — Burned (2+ turns) | Tank was on fire for 2 or more consecutive turns and was extinguished before the Turn-3 end-of-turn Ammo Detonation trigger (i.e. the fire was active for burn turns 1 and 2, then extinguished at any point up to and including the start of Turn 3 — before the end-of-turn detonation resolves). A tank extinguished in this window survives; one that is not extinguished by end of Turn 3 detonates (see combat-system.md §3.2 Fire Status). | N/A — burn damage is permanent | The tank permanently loses its Slot 2 and Slot 3 (Signature) upgrades — chosen or not — because the sustained fire damages the equipment, not merely the hull. Slot 1 is unaffected. Supply already spent on lost slots is not refunded. This rule is owned by garage-supply.md (repair-after-fire surcharge rules); see that GDD for the full economy implications. |
| Unavailable — Tank Destroyed | Tank was destroyed (burned out) before Slot 2 or Slot 3 was chosen | N/A — tank is lost | All unchosen slots are lost with the tank. Supply already spent on chosen upgrades is also lost (sunk cost). If the tank was on fire for 2+ turns before destruction, the burn-loss rule above is superseded — the tank and all its upgrades are simply gone. |

**Slot 3 Survival Counter**

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Counting | Tank has Slot 2 chosen and has survived fewer than 7 battles | Tank reaches 7 surviving battles | Counter increments after each battle in which the tank is not destroyed. UI shows progress (e.g., "3/7 battles survived"). |
| Signature Ready | Tank has survived 7 battles | Player selects and pays for Slot 3 | Slot 3 becomes Unlocked — Pending. |

---

### Interactions with Other Systems

**Tank Classes (design/gdd/tank-classes.md)**
Upgrade effects reference base stats defined in Tank Classes. Pen, armor, range, and **MP** values are sourced from the class data file. Upgrades apply additive deltas to those base values; they do not redefine them. **Action Tokens are the one exception:** the base count is 1 for every class and no upgrade raises it generally — upgrades may only add a *restricted* bonus token (Autoloader/Rapid Fire → Shoot-only, Ram → Push-only, Fortress → Ambush-only). Any future upgrade granting an unrestricted second token should be treated as a design error.

**Crew System (design/gdd/crew-system.md)**
Crew abilities are the second half of every synergy. An upgrade does not reference crew mechanically — it modifies tank stats or grants an ability. Crew abilities modify how those stats or abilities are used (pre-emption, MP generation, mobility). *(Crit-manipulation abilities are inert — the D6 crit was removed, CD-COMBAT-NO-CRIT; pending the skills rework.)* Synergies emerge from this combination; they are not hard-coded triggers.

**Combat System (design/gdd/combat-system.md)**
The following upgrade effects directly interact with combat rules: Suppression radius from Long Barrel uses combat's Suppression rule; Ram uses weight-class comparison from combat; Reaction Fire suppression from Ghost uses combat's Reaction Fire trigger.

**Garage & Supply (design/gdd/garage-supply.md)**
Supply costs for each slot are deducted through Garage. The Garage is responsible for displaying unlock status, presenting the A/B choice, and processing the supply transaction. This document defines the costs; Garage enforces them.

**Campaign & Operations (design/gdd/campaign-operations.md)**
Operation milestones (Op 1 = after battle 3, Op 3 = after battle 9) are tracked by Campaign. Campaign notifies the Garage when a tank's slot unlock condition is met. The battle-survival counter for Slot 3 is also tracked and reported by Campaign.

## Formulas

### Slot Unlock Gating

Slot 1 becomes available when all of the following are true:

```
slot_1_available = (operations_completed >= 1) AND (slot_1_chosen == false)
slot_1_purchasable = slot_1_available AND (supply >= 3)
```

Slot 2 becomes available when all of the following are true:

```
slot_2_available = (operations_completed >= 3) AND (slot_1_chosen == true) AND (slot_2_chosen == false)
slot_2_purchasable = slot_2_available AND (supply >= 4)
```

Slot 3 (Signature) becomes available when all of the following are true:

```
slot_3_available = (tank_battles_survived >= 7) AND (slot_2_chosen == true) AND (slot_3_chosen == false)
slot_3_purchasable = slot_3_available AND (supply >= 6)
```

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| operations_completed | int | 0–N | Number of operations this tank has participated in and completed |
| tank_battles_survived | int | 0–N | Number of individual battles in which this tank was not destroyed |
| slot_1_chosen | bool | true/false | Whether the player has committed to a Slot 1 upgrade |
| slot_2_chosen | bool | true/false | Whether the player has committed to a Slot 2 upgrade |
| slot_3_chosen | bool | true/false | Whether the player has committed to a Slot 3 upgrade |
| supply | int | 0–N | Current player supply in Garage |
| slot_N_available | bool | true/false | Whether Slot N can be shown as choosable in the Garage UI |
| slot_N_purchasable | bool | true/false | Whether the player can currently complete the purchase |

**Output range**: Boolean. No clamping required.

**Worked example**: After Operation 3 (battles_survived = 7 for this tank, slot_1 chosen, slot_2 chosen, supply = 5). `slot_3_available = (7 >= 7) AND (true) AND (false) = true`. `slot_3_purchasable = true AND (5 >= 6) = false`. The Signature slot is visible but greyed — player needs 1 more supply.

---

### Supply Cost Schedule

```
supply_cost(slot_number) = {3 if slot_number == 1, 4 if slot_number == 2, 6 if slot_number == 3}
```

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| slot_number | int | 1–3 | Which upgrade slot is being purchased |
| supply_cost | int | 3–6 | Supply deducted from player pool on purchase |

**Output range**: Discrete set {3, 4, 6}. No formula derivation — these are design constants exposed as tuning knobs.

**Worked example**: Purchasing Slot 2B (Rapid Fire on Medium). `supply_cost(2) = 4`. Player supply 7 → 3 after purchase.

---

### Synergy Multiplier Principle (Qualitative)

There is no numeric synergy multiplier formula. The design intent is:

> **An upgrade modifies one tactical parameter. A crew ability modifies how that parameter is accessed or triggered. Together, they enable a tactical sequence that neither enables alone.**

This principle is enforced during design review, not at runtime. The test is: "Does this combo create a new sequence of player actions, or does it merely add two numbers together?" If the answer is "adds numbers," it is not a synergy — it is simple stacking, which is acceptable but not the goal.

Documented synergy sequences are listed in the Interactions section and the synergy matrix below; they serve as design validation examples, not runtime triggers.

## Synergy Matrix

| Synergy Name | Components | Sequence Enabled |
|--------------|------------|-----------------|
| Strike Fist | Commander Tank (Medium Sig A) + Blitz (Light Sig A) | Medium grants the Light +1 MP. On the Blitz turn the Light holds **6 MP** (3 base + 1 aura + 2 Blitz) — a 6-hex run, or 5 hexes arriving squared up, and it still fires, because the shot was never on the movement budget. |
| Ghost Ambush | Smoke Launcher (Light Slot 1B) + Ghost (Light Sig B) | Light enters forest: no Reaction Fire (Ghost), and the −1 MP forest penalty lands after the entry so the approach always resolves. Smoke laid to conceal (1 MP — **not** the token, which is what keeps this synergy legal: the Light spends MP on smoke and still has its token free for Ambush). Ambush from the optimal axis. *(Driver Off-road Master was removed from this combo 2026-07-12 — the skill no longer exists.)* |
| Smoke Ambush | Smoke Launcher (Light Slot 1B) + any ambushing ally | Light lays smoke on a hex → blocks visibility → ally moves into ideal ambush position unseen. |
| Ram Domino | Ram (Heavy Slot 2B) | Heavy rams into a line of enemies → equal-weight push (Ram) → chain push downstream → last enemy pinned to terrain wall = 2 damage (no crit — CD-COMBAT-NO-CRIT). |
| Improved Bastion + Coolheadedness | Improved Bastion (Heavy Slot 2A) + Commander Veteran Coolheadedness | Suppression does not strip MP from the Commander → Bastion stance never resets. *(Note 2026-07-30: this combo is now weaker than it reads. Bastion keys on **hexes moved**, not MP spent, so a suppressed Heavy at 0 MP keeps Bastion up anyway — Suppression-into-reposition stopped being the counter it used to be, independently of Coolheadedness.)* Removes the most accessible counter to a stationary Heavy (Suppression-into-reposition). **Counters that remain:** (1) Objective-mode turn limits (King of the Hill, Supply Lines, Breakthrough) force the Heavy to leave the trench to contest — a stationary Fortress cedes the objective and the clock; standing still loses the mode. (2) The rear arc is still soft — a flanking Light using Smoke Launcher + Ghost to reach the rear arc unseen bypasses the front 17–20 armor entirely. (3) HE area denial — burning the trench surroundings with incendiary fire applies the −1 HP/turn fire tick (which ignores armor) and blocks the Heavy's fire axes, pressuring the immobile tank without requiring a direct front penetration. (4) Opportunity cost — a Fortress Heavy controls one zone but surrenders map tempo to the player's other two tanks. The stack is a deliberate high-investment anchor; it is not an uncounterable wall. |

## Archetype Builds (Reference)

These two builds demonstrate the synergy principle end-to-end. They are design validation examples, not prescribed loadouts.

**Ghost (Light)**
- Upgrades: Smoke Launcher (1B) / Low Silhouette (2B) / Ghost (Sig B)
- Crew: Commander Ace-Intuition, Driver Veteran-Off-road, Gunner Veteran-Sniper
- Sequence: Intuition reveals enemy vector → Driver Off-road negates forest init penalty → Ghost entry (no Reaction Fire) → Sniper side shot → Smoke Launcher covers retreat. Full ambush cycle, fully deterministic. *(The old "→ crit → player picks result" step is removed — CD-COMBAT-NO-CRIT; Sniper's crit effect is pending the skills rework.)*

**Fortress (Heavy)**
- Upgrades: Long Barrel (1A) / Improved Bastion (2A) / Fortress (Sig A)
- Crew: Commander Veteran-Coolheadedness, Driver Fighter, Gunner Fighter
- Sequence: Heavy takes hill → Bastion front 17 → Long Barrel Suppression radius 2 → Fortress lets allies overwatch without spending their shot → Coolheadedness prevents Suppression from breaking stance. Zone of control that cannot be dismantled through Suppression. This is a high-investment anchor, not an uncounterable wall — objective mode clocks, rear arc shots, HE fire denial, and map-tempo sacrifice by the other two tanks all remain live answers.

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Tank with Slot 1 chosen is destroyed before Slot 2 is unlocked | All supply spent on Slot 1 is lost. Tank and its upgrade are removed from the campaign. | Upgrades are bound to a specific tank hull. Sunk cost is intentional — it raises the stakes of losing a veteran tank. |
| Tank with Slot 2 chosen is destroyed; Slot 3 not yet chosen | Slots 1 and 2 are lost with the tank. The 7 supply already spent (3+4) is not refunded. | Same sunk-cost rule. The signature was never earned, so there is nothing to transfer. |
| Tank on fire for 2+ turns but extinguished before Turn-3 end-of-turn Ammo Detonation (tank survives) | The tank permanently loses its Slot 2 and Slot 3 (Signature) upgrades — whether or not they were already chosen — because the sustained burn damages the equipment irreparably. Slot 1 is retained. Supply spent on lost slots is not refunded. This is a survival-but-degraded outcome: the tank hull lives, but its advanced equipment is destroyed. Survivable window: fire extinguished on burn turn 1, burn turn 2, or at the start of burn turn 3 before the end-of-turn Ammo Detonation resolves (per combat-system.md §3.2). A tank that reaches end of burn turn 3 without extinguishing detonates and is Destroyed — the "survived" case does not apply. Ownership of this rule sits in garage-supply.md (repair-after-fire surcharge rules). | Burn duration is a meaningful combat consequence independent of hull survival. A tank that escapes destruction after a 2-turn fire is still tactically crippled at the Slot 2/3 level. This distinguishes "damaged but alive" from "intact." |
| Tank survives exactly 7 battles but Slot 2 has not been purchased | Slot 3 survival counter reads 7/7, but Slot 3 remains locked until Slot 2 is purchased first. | Sequential unlock is a hard gate. Survival counter can be satisfied early; the gate still enforces the sequence. |
| Player lacks supply to purchase a slot that is available | Slot shows as available (unlock condition met) but purchase button is disabled. Tank continues operating without the upgrade. | Supply scarcity is a design constraint. Delaying purchase is a valid choice. |
| Ghost + Reaction Fire triggered by a different mechanic on the same forest entry | Ghost suppresses only the standard Reaction Fire trigger on forest entry. Any other effect that is not Reaction Fire (e.g., a mine, an ability) still applies. | Ghost is narrowly scoped to the Reaction Fire rule specifically. |
| Field Repair used while the tank has an active status (e.g., Suppressed) | HP is restored by +2. Active statuses remain. Field Repair does not function as a status cleanse. | The upgrade text is explicit: "Statuses not cleared, only HP." This is a meaningful limitation. |
| Dreadnought triggers when the destroyed enemy is the last enemy on the board | The "−1 MP to remaining enemies" effect resolves against an empty set. No effect. Battle ends via normal win condition. | Zero-target effect is a no-op. |
| Dreadnought fires on an enemy that is already Suppressed or Track Damaged | The MP debuff does **not** stack: the target is at −1 MP total, not −2. Nothing else changes. | Matches the single non-stacking MP-debuff cap in `combat-system.md` §3.2, which exists so no amount of concentrated control fire can strip more than one turn of movement. |
| Ram used to push an enemy into a wall or the edge of the board | If the target hex is impassable (board edge, occupied hex), the push is **pinned** and resolves exactly as the base pinned push in `combat-system.md` §3.6: the target takes **2 damage**, the Heavy takes **−1 HP (recoil)**, **no MP debuff** (push no longer disorients), and neither tank moves. The Push-only bonus token is still spent. | Ram inflicts damage even when pinned; the advance is a positional bonus that terrain can negate. Damage/recoil values are owned by combat §3.6, not by this document. |
| Ram's Push-only token is unused on a turn with no adjacent enemy | It is simply forfeited at end of turn like any unspent token. It cannot be converted into a shot, a douse, or MP. | Restricted tokens are restricted in both directions; this is what stops "bonus token" upgrades from becoming general action economy. |
| Blitz used on a turn when the tank is also receiving the Commander Tank aura, and/or is on a Road | All MP sources are additive: 3 base + 2 Blitz + 1 aura + 1 Road (+1 more for the Light's Road bonus) — there is **no cap on MP**. What is capped is the Action Token count, which none of these touch. | MP inflation is self-limiting because the board is finite and every hex of overextension is an armor face turned the wrong way. Firepower, the thing that would be dangerous to inflate, is on a separate and hard-capped currency. |
| Anti-synergy: Forced Engine (Light 2A) + Commander Tactician | Tactician's ability requires allies to remain in close proximity. Forced Engine's +1 MP and free hull rotations actively incentivize the Light to range far from the group. Both upgrades function normally; the player simply loses the value of Tactician's bonus. This is a design-intended bad combination, not a bug. | Anti-synergies are part of the decision space. The rule is: do not invalidate either upgrade — simply document that their combination wastes one of them. |
| Anti-synergy: Improved Bastion (Heavy 2A) + Driver Ace Instinct | Instinct shifts the tank reactively, resetting the Bastion stance. The Heavy loses Bastion's front armor bonus until it re-enters stance. Fortress (Sig A) is also disrupted. Recommended: use Instinct only if the Heavy has Ram (2B), not Improved Bastion (2A). | Intended anti-synergy. Instinct is not wrong on a Heavy — it pairs with Ram. Pairing it with Bastion is a player error with clear consequences. |

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| design/gdd/tank-classes.md | This depends on Tank Classes | Base stats (Pen, armor, range, MP, weight class) that upgrades modify. The Action Token count (1, uniform) is NOT a modifiable base stat — see the note in Interactions |
| design/gdd/crew-system.md | This depends on Crew System | Crew ability names and effects referenced in synergy descriptions |
| design/gdd/combat-system.md | This depends on Combat System | Reaction Fire rules, Suppression rules, penetration/angle resolution, weight class push rules, deterministic damage-type effects (Fire, Ammo Detonation) — the D6 crit table was removed (CD-COMBAT-NO-CRIT) |
| design/gdd/garage-supply.md | This depends on Garage/Supply | Supply cost deduction, unlock UI, A/B choice presentation |
| design/gdd/campaign-operations.md | This depends on Campaign/Operations | Operation milestone tracking (Op 1, Op 3), per-tank battle-survival counter |
| design/gdd/tank-classes.md | Tank Classes depends on this | Tank Classes document should reference that upgrade deltas exist and point here |
| design/gdd/crew-system.md | Crew System depends on this | Crew System synergy examples reference specific upgrade names from this document |

## Tuning Knobs

| Parameter | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|-------------------|-------------------|
| Slot 1 supply cost | 3 | 2–5 | Later/riskier investment in early identity; some players skip | Earlier role definition; lower opportunity cost |
| Slot 2 supply cost | 4 | 3–6 | Mid-campaign upgrades become a meaningful sacrifice | Mid-game power spike arrives more easily |
| Slot 3 (Signature) supply cost | 6 | 4–8 | Signature is a luxury; many tanks may never have one | Signature becomes routine; loses prestige |
| Slot 1 unlock milestone | Op 1 (battle 3) | Op 1–Op 2 | Player plays longer with unupgraded tanks | Upgrades arrive before player understands base class |
| Slot 2 unlock milestone | Op 3 (battle 9) | Op 2–Op 4 | Longer commitment to Slot 1 identity | Mid-campaign swing arrives sooner |
| Slot 3 survival gate | 7 battles survived | 3–9 | Signature is rarer; more tanks lost before qualifying | Signature arrives quickly; reduces its earned-feel. Staggered to 7 (cross-review D4) to avoid colliding with the Crew Brotherhood milestone at 5 shared battles. |
| Light Recon Gun GunRank delta | +1 (GunRank 1 → 2) | +1 only (binary — rank steps are integer) | Light can now penetrate Medium front (2+0−2=0 → penetrates); disrupts class role boundaries | Light cannot penetrate anything above its natural class front face |
| Light Smoke Launcher uses per battle | 1 | 1–2 | More smoke = more repositioning cover for allies | Smoke becomes a luxury pick |
| Light Forced Engine MP total | 4 | 3–5 | Light is nearly uncatchable; map control dominant. Note the derived threat range goes to 10, above the `min_deployment_separation` of 9 — an upgraded Light can threaten from turn 1 of contact | Forced Engine feels marginal vs base |
| Light Ghost forest entry Reaction Fire immunity | 1/battle | 1 (binary) | N/A — currently binary | Removing entirely kills the Ghost archetype |
| Light Blitz MP bonus | +2 (→5 total) | +1 to +3 | A 6-hex reach with the Commander aura; the dash crosses most boards in one activation | At +1 it is indistinguishable from a Road tile and barely worth a Signature slot |
| Medium Composite Armor front ArmorRank delta | +1 (ArmorRank 2 → 3 on front face) | +1 only (binary — rank step) | Medium front now requires GunRank ≥ 3 to penetrate (Heavy only); Light and base-Recon Light cannot crack it | Marginal gate change; players may prefer Optics for information advantage |
| Medium Composite Armor side cover bonus | +1 cover stack on side (non-gate, geometry only) | +1 (binary, small) | N/A — a rank step on side would require a separate upgrade slot by convention | No side gate effect; pure geometry benefit |
| Medium Expanded Magazine extra rounds | +1 of each type | +1 to +2 | More ammo switching = more +1 dmg windows | Marginal; single ammo switch per engagement |
| Medium Rapid Fire second-shot Pen penalty | −2 | −1 to −3 | Second shot becomes very unlikely to pen; Rapid Fire niche narrows | Second shot is nearly as good as first; Rapid Fire dominant |
| Autoloader bonus token (`autoloader_bonus_token`) | +1 Shoot-only token (persistent) | +1 only (binary — two shots per activation is the ceiling) | N/A — a persistent third shot re-opens multi-shot alpha-strike and is out of design bounds | Removing it reverts the tank to one token; the second-shot build identity disappears |
| Restricted-token grants (Autoloader/Rapid Fire → Shoot, Ram → Push, Fortress → Ambush) | Restricted | Restricted only | N/A — **not a tunable**. Widening any of these to an unrestricted token collapses the one-deed-per-turn rule that replaced the AP economy and is out of design bounds | Same |
| Heavy Long Barrel GunRank delta | +1 (GunRank 3 → 4) | +1 only (binary) | Overmatch margin on all penetrating shots increases by +1 (Formula 4.2b); future-proofs against higher-ArmorRank targets; current classes all still penetrated at margin ≥ 0 regardless | No gate change against current class roster; effect is overmatch band and future-proofing |
| Heavy Long Barrel Suppression radius | 2 hexes | 1–3 | ZOC dominates large maps; may trivialize positioning | Long Barrel ZOC value disappears; becomes a pure overmatch upgrade |
| ~~Heavy Spaced Armor first-crit reduction~~ | ~~−1 to result~~ | — | crit removed (CD-COMBAT-NO-CRIT); knob inert pending the upgrades/skills rework | The crit-mitigation half of Spaced Armor no longer applies |
| Heavy Improved Bastion front ArmorRank delta | +1 (front ArmorRank 3→4 while stationary; gate-affecting) | +1 only (binary — rank step) | Stationary Heavy front impenetrable to all guns (max GunRank 3: 3+0−4=−1 → ricochet); raw geometry total ~17 still feeds Formula 4.1/4.2 | Improved Bastion barely distinguishable from standard Bastion |
| Heavy Ram damage | 1 | 1–2 | Ram becomes a meaningful damage source, not just positioning | Ram is a pure repositioning tool |

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| Slot unlocked (milestone reached) | Slot UI element activates; subtle pulse on tank in Garage | Unlock chime | High |
| A/B choice presented | Modal panel with two upgrade cards side by side; chosen option highlighted, unchosen greyed on select | Selection confirm sound | High |
| Upgrade purchased | Chosen upgrade card locks in; supply counter decrements; unchosen option disappears | Purchase confirm; supply spend sound | High |
| Upgrade active in battle | Upgrade name shown in tank info panel; ability-granting upgrades show usage count (e.g., "Blitz 1/1") | None required in battle | Medium |
| Signature earned (7 battles survived) | Distinct notification in post-battle screen: "[Tank name] has earned its Signature" | Fanfare distinct from standard unlock | High |
| Anti-synergy warning (optional UX) | Subtle tooltip or icon when a crew+upgrade pairing matches a known anti-synergy | None | Low |

## Game Feel

### Feel Reference

The upgrade commitment should feel like the first time a player in XCOM permanently assigns a soldier to a class specialization — a decision that feels significant because it is irreversible and because the player has already invested time in that unit. The unchosen path should briefly feel like a loss before the chosen path's potential becomes exciting. NOT the feel of a skill tree where choices can be undone or where all paths eventually converge.

### Input Responsiveness

| Action | Max Input-to-Response Latency (ms) | Frame Budget (at 60fps) | Notes |
|--------|-----------------------------------|------------------------|-------|
| Open upgrade panel | 100ms | 6 frames | Garage context, no combat urgency |
| Select A or B option | 50ms | 3 frames | Hover highlight must be instant |
| Confirm purchase | 200ms | 12 frames | Confirm animation plays; supply counter animates down |

### Animation Feel Targets

| Animation | Startup Frames | Active Frames | Recovery Frames | Feel Goal | Notes |
|-----------|---------------|--------------|----------------|-----------|-------|
| Upgrade card lock-in | 4 | 8 | 4 | Decisive, no take-backs | Unchosen card slides away |
| Supply counter decrement | 0 | 12 | 0 | Satisfying cost acknowledgment | Animate each supply unit individually if ≤6 |
| Signature unlock notification | 6 | 20 | 6 | Earned, momentous | Distinct from standard unlock |

### Impact Moments

| Impact Type | Duration (ms) | Effect Description | Configurable? |
|-------------|--------------|-------------------|---------------|
| Upgrade lock-in | 300ms | Card snaps to "chosen" position; unchosen dissolves | Yes |
| Signature earned | 500ms | Full notification banner; brief hold before auto-dismiss | Yes |

### Weight and Responsiveness Profile

- **Weight**: Deliberate. The A/B binary + irreversibility means each choice carries gravity. The UI should not rush the player.
- **Player control**: Total before confirmation; zero after. This is the design intent — the snap from "full control" to "permanent" is the feel target.
- **Snap quality**: Binary and final. The moment of confirmation should be crisp and unambiguous.
- **Acceleration model**: Not applicable to a menu system. The critical feel is the transition from the choice moment to the locked state.
- **Failure texture**: There is no failure in the UI sense — any choice is valid. The "failure" texture is narrative: a tank dying before the Signature is earned. That should feel like a genuine loss, not a system error.

### Feel Acceptance Criteria

- [ ] Playtesters describe upgrade choices as "meaningful" or "permanent" without being prompted.
- [ ] No playtester attempts to undo an upgrade choice more than once (UI makes permanence clear on first interaction).
- [ ] Signature unlock notification causes playtesters to pause and read it — it does not feel like routine UI noise.
- [ ] Confirmed synergy sequences (e.g., Ghost Ambush, Ram Domino) produce a "that worked perfectly" reaction, not a "lucky" reaction.

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Slot unlock status (locked/available/chosen) | Tank detail panel in Garage | On Garage open; after each battle | Always visible for owned tanks |
| Chosen upgrade name and effect summary | Tank detail panel in Garage | Static after choice | Slot in Chosen state |
| Supply cost of available slot | A/B choice modal | Static during selection | Slot in Unlocked — Pending state |
| Slot 3 survival counter (X/7 battles) | Tank detail panel in Garage | After each battle | Slot 2 chosen, Slot 3 not yet available |
| Upgrade active ability usage remaining (e.g., "Blitz 1/1") | In-battle tank info panel | On use | Upgrades with per-battle limited uses |
| Current supply total | Garage HUD | On supply change | Always visible in Garage |

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Base Pen, armor, range, MP per class | `design/gdd/tank-classes.md` | Per-class base stat values | Data dependency |
| Action Token economy (1 per activation; restricted bonus tokens only) | `design/gdd/turn-structure.md` | Rule 6a | Rule dependency |
| Crew ability names (Intuition, Sniper, Coolheadedness, Off-road Master, etc.) | `design/gdd/crew-system.md` | Named crew skill effects | Rule dependency |
| Reaction Fire trigger rules | `design/gdd/combat-system.md` | Reaction Fire trigger condition | Rule dependency |
| Suppression rules and MP strip | `design/gdd/combat-system.md` | Suppression effect on MP (−1, floor 0, non-stacking) — shared by Dreadnought | Rule dependency |
| Penetration gate and angle penalty | `design/gdd/combat-system.md` | Rank-margin gate (Formula 4.2a): rank_margin = gunRank + faceTierBonus − armorRank_effective ≥ 0 (faceTierBonus front −1/side 0/rear +1, AP only); glancing-angle penalty (Formula 4.1/4.2): raw pen geometry feeding the gate | Rule dependency |
| Deterministic damage-type effects | `design/gdd/combat-system.md` | Fire (HEAT side/rear), Ammo Detonation (overkill + live rack) — no D6 (CD-COMBAT-NO-CRIT) | Rule dependency |
| Weight class push rules | `design/gdd/combat-system.md` | Equal-weight-class push condition | Rule dependency |
| Supply pool and deduction | `design/gdd/garage-supply.md` | Supply resource value and deduction | Data dependency |
| Upgrade A/B choice presentation and purchase | `design/gdd/garage-supply.md` | Garage UI and transaction flow | Ownership handoff |
| Slot 2/3 loss on 2-turn fire (tank survives) | `design/gdd/garage-supply.md` | Repair-after-fire surcharge rules; authoritative owner of burn-loss economy | Rule ownership (garage-supply.md owns) |
| Operation milestone numbers (Op 1, Op 3) | `design/gdd/campaign-operations.md` | Operation completion events | State trigger |
| Per-tank battle-survival counter | `design/gdd/campaign-operations.md` | Battle survived tracking per tank hull | Data dependency |

## Acceptance Criteria

- [ ] Each of the three tank classes has exactly three upgrade slots, each with exactly two options; no more, no less.
- [ ] Slot 1 becomes selectable in the Garage UI after Operation 1 is completed and costs exactly 3 supply to confirm.
- [ ] Slot 2 becomes selectable after Operation 3 is completed and Slot 1 is chosen; costs exactly 4 supply.
- [ ] Slot 3 (Signature) becomes selectable only after the specific tank has survived 7 battles and Slot 2 is chosen; costs exactly 6 supply.
- [ ] Choosing upgrade A permanently removes upgrade B from the UI for that slot on that tank (and vice versa); no undo path exists.
- [ ] A tank that is destroyed during a battle loses all upgrade slots permanently; already-chosen upgrades are lost with the hull.
- [ ] A tank that was on fire for 2 or more turns but survives (extinguished or evacuated) permanently loses its Slot 2 and Slot 3 (Signature) upgrades — chosen or unchosen — whether or not the tank is destroyed. Slot 1 is retained. (Rule owned by garage-supply.md; see repair-after-fire surcharge rules.)
- [ ] The Slot 3 survival counter increments only for battles in which the specific tank was not destroyed; partial battle participation does not count if the tank was destroyed.
- [ ] Field Repair restores exactly +2 HP, spends the Action Token, and blocks movement for that activation; active statuses (Suppressed, etc.) remain on the tank after use.
- [ ] Ghost (Light Sig B) suppresses the Reaction Fire trigger on the first forest entry per battle only; subsequent forest entries in the same battle trigger Reaction Fire normally.
- [ ] Fortress (Heavy Sig A) grants allies within radius 2 an Ambush-only bonus token, only while the Heavy is stationary; movement by the Heavy removes the aura until it is stationary again. The bonus token is refused for Shoot, Push, Extinguish, and Field repair.
- [ ] Dreadnought (Heavy Sig B) applies −1 MP (floor 0) to all surviving enemies when any enemy is destroyed within radius 3; it never touches their Action Token; it does not stack with Suppression or Track Damaged (−1 total); destroying the last enemy produces no effect (empty target set, no error).
- [ ] Ram (Heavy Slot 2B) grants a Push-only bonus token so the Heavy can push and fire in one activation; the bonus token is refused for Shoot, Ambush, Extinguish, and Field repair, and is forfeited if unused.
- [ ] Ram (Heavy Slot 2B) pinned by an impassable back hex resolves as the base pinned push (combat §3.6): 2 damage to the target, −1 HP recoil to the Heavy, no MP debuff, no displacement — and the Push-only token is still spent.
- [ ] Smoke Launcher (Light Slot 1B) costs 1 MP and does **not** spend the Action Token; a Light may lay smoke and still declare Ambush in the same activation (the Ghost Ambush synergy).
- [ ] Blitz (Light Sig A) grants +2 MP once per battle; MP from Blitz, the Commander Tank aura, and Road stack additively with no cap; none of them grant a token or affect firing.
- [ ] No upgrade grants an unrestricted second Action Token; every bonus token in this document is restricted to exactly one action type and is refused for all others.
- [ ] All upgrade stat deltas are data-driven (external config); no upgrade values are hardcoded in implementation.
- [ ] The two archetype synergy sequences (Ghost Ambush, Fortress) can be reproduced in a controlled scenario without requiring any step that contradicts the rules in this document or its dependencies.
- [ ] No playtester can enter a state where a slot shows as "available" but its prerequisite slot has not been chosen.

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does the Slot 3 survival counter pause if the tank is in reserve (not deployed) for a battle? | game-designer | — | Unresolved |
| Should anti-synergy warnings in the Garage UI be shown to the player, or is discovery part of the design? | creative-director | — | Unresolved |
| Is "operation completed" defined as all battles in that operation finished, or the moment the last battle ends? | game-designer | — | Unresolved — affects exact Slot 1/2 unlock timing |
| Can supply costs for individual slots be per-class (e.g., Heavy Signature costs more than Light Signature), or must they be uniform? | game-designer | — | Currently uniform; per-class costs are a tuning option |
| **Blitz needs a real identity.** Its old payload ("+1 AP → move 3 and fire") became the base Light's default turn under MP + Action Token, so it was ported as +2 MP — which works, but is the same *kind* of effect as Forced Engine (permanent +1 MP) on the same class, one slot apart. | game-designer | Before Vertical Slice | Ported, not designed. The more interesting candidate: **once/battle, movement does not auto-rotate the hull this turn** — the Light slips sideways across the board keeping its facing, which speaks directly to the armor-angle trade-off that the MP economy made central, and is an effect nothing else in the game has. Costs one new rule. Recommend evaluating it against the +2 MP version in the first playtest that has upgrades. |
| **Is Ram's Push-only bonus token the right fix for push-and-fire?** Push now spends the Action Token, so an un-upgraded Heavy chooses between shoving and shooting; Ram restores both. | game-designer | Before Vertical Slice | Provisional (added 2026-07-30). It cleanly makes Ram feel like a real capability rather than a small damage rider, but it also means a chunk of Ram's value is now "undo a base-rule restriction", which is a slightly cheap way to sell an upgrade. Alternative: leave push token-exclusive for everyone and give Ram more damage instead. Matching note in `combat-system.md` §3.6. |
| **Do restricted bonus tokens read clearly to the player?** A tank can now hold up to two tokens with different legal actions (base = anything, bonus = Shoot only / Push only / Ambush only). | ux-designer | Before Vertical Slice | Open — the HUD needs to show *which* actions each held token can pay for, not just a count, or the player will try to douse a fire with an Autoloader token and be refused for reasons they cannot see. Feeds the `design/ux/hud.md` token-indicator work. |
