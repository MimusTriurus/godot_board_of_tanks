# Crew System

> **Status**: Draft
> **Author**: systems-designer
> **Last Updated**: 2026-07-30
> **Last Verified**: 2026-07-30
> **Implements Pillar**: Depth Without Complexity / Anti-Grind

## Summary

The Crew System assigns three named crew members — Commander, Driver, Gunner — to each tank. Crew advance through four ranks by meeting specific combat conditions, not by accumulating time or XP, and their skills shape how each tank is played. Crew are the primary emotional anchors of the game: tanks burn, Veterans die, and campaigns are remembered by the people lost.

> **Quick reference** — Layer: `Feature` · Priority: `Alpha` · Key deps: `Garage & Supply, Upgrades`

---

## Overview

Every tank in Iron Hex carries exactly three crew members. Each crew slot (Commander, Driver, Gunner) is an independent progression axis with its own rank ladder. Ranks are unlocked by satisfying observable combat conditions — surviving suppression, crossing terrain types, landing ricochets — not by grinding time or generic XP. At Veteran rank the player chooses one of two skills; at Ace rank a signature ability activates. Crew live permanently on their assigned tank unless manually reassigned in the Garage. When a tank is destroyed, crew survival is resolved deterministically based on whether the player holds the field, how the tank was destroyed, and where the wreck lies — all factors within the player's control. Losing a Veteran or Ace costs a specific, chosen capability — a concrete sting that makes each casualty matter.

---

## Player Fantasy

Crew are the primary progression loop of the game — the emotional core around which every campaign is felt and remembered.

The player should feel like a commander who knows their crew by name and by habit. Promoting a crew member from Fighter to Veteran should feel like a small earned triumph. Choosing between Veteran A and Veteran B should create a genuine dilemma that reflects how the player has been using that tank. Watching an Ace crew member die should sting in a way that losing the tank itself does not.

The anti-fantasy is a loot-box or XP-grind feeling. No crew member should advance because the player farmed easy battles. Every rank-up should feel like the crew earned it under fire.

The Combat Brotherhood bonus should feel like a subtle recognition of loyalty — a reward for keeping the same three people together through hard campaigns — not a mandatory optimization target.

---

## Detailed Design

### Core Rules

#### Crew Composition

1. Each tank has exactly 3 crew slots: Commander, Driver, Gunner.
2. Each slot is filled by exactly one crew member at all times during a mission.
3. Crew members permanently belong to a specific tank. They may only be reassigned between missions, in the Garage.
4. Crew skills apply only to the tank they are currently assigned to.
5. If a crew member is wounded and sitting out, their slot is vacant for that mission. The tank still functions but loses all passives from that slot.

#### Ranks

There are 4 ranks. Rank 0 is the starting state; ranks 1–3 are unlocked by satisfying explicit conditions.

| Rank | Name | Unlock | Granted Ability |
|------|------|--------|-----------------|
| 0 | Recruit | Starting rank | None |
| 1 | Fighter | Condition met (automatic passive) | Passive unlocked automatically |
| 2 | Veteran | Condition met (player chooses) | Player picks 1 of 2 skills |
| 3 | Ace | Rare condition met (automatic) | Signature ability granted |

- Rank progression is strictly sequential: Recruit → Fighter → Veteran → Ace.
- A crew member cannot skip ranks.
- Fighter rank passives are always active once unlocked; they require no activation.
- Veteran skills are persistent once chosen; the choice is permanent for that crew member.
- Ace abilities are one-time-use per battle unless stated otherwise.

#### Commander Skill Tree — Information and Tempo

**Fighter** (unlock condition: survived 3 battles)
- Passive: View range +1 hex for this tank.

**Veteran** (unlock condition: survived under Suppression 3 times)
Choose one:
- **A — Coolheadedness**: Suppression does not remove MP from this tank. *(The ambush-block half of Suppression still applies — Coolheadedness protects movement, not posture. Note 2026-07-30: this skill lost some value in the AP → MP change, because Suppression no longer touches a tank's ability to act at all — it only denies ground. It is now a mobility skill, not a "keep functioning" skill.)*
- **B — Tactician (Overwatch Redirect)**: Once per battle, when this tank finishes its own activation, its controller may immediately re-trigger the Reaction Fire check of ONE allied tank in radius 3 that is currently in Ambush state — evaluating that ally's fire axis as it stands now, rather than waiting for the scheduled end-of-side-phase check. If the trigger condition is met, the ally fires immediately using its currently-locked ammo type; if not, nothing happens and the once-per-battle charge is still spent (a read, not a guarantee). This is a timing tool, not an ordering tool — under IGOUGO the controller already orders its own tanks freely, so the former queue-reorder ability was a no-op. See `design/gdd/turn-structure.md` Phase 1a.

**Ace** (unlock condition: 3 consecutive battles with zero losses in the squad)
- **Intuition**: At the start of this tank's turn, reveal enemy movement vectors within radius 2 (direction only, not final position).

Design notes:
- Coolheadedness suits Heavy tanks that absorb suppression intentionally.
- Tactician suits Medium tanks that coordinate flanking with allies.

#### Driver Skill Tree — Terrain as a Tool

**Fighter** (unlock condition: entered 3 different terrain types in a single campaign)
- Passive: Terrain **MP** surcharge reduced by 1 (minimum 1 MP per hex — the skill discounts the surcharge, it never makes movement free). In practice this gives the tank the Light's scout rate on drag Foundations (Sand / Shallow water / Hill: 2 MP → 1 MP). *(Re-homed 2026-07-30. This is a notable upgrade in value: a 1-MP Heavy with this passive can enter a drag Foundation for 1 MP as a normal move rather than depending on the difficult-entry guarantee, so it no longer arrives with its whole turn of movement spent.)*

**Veteran** (unlock condition: successfully escaped Reaction Fire 2 times)
Choose one:
- **A — Counter-maneuver**: Track Damaged critical effect is automatically ignored once per battle. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — but note that Track Damaged came *back* as a deterministic HE-side control status, now −1 MP floor 0, `combat-system.md` §3.2. This skill therefore has a valid target again and should be restated as "ignore one Track Damaged application per battle" in the pending skills rework — flagged, not yet ratified here.)**
- **B — Off-road Master**: Removes the terrain **MP** surcharge entirely for this tank (all drag Foundations cost 1 MP; forest's −1 MP penalty does not apply). ⚠️ **Conflict flag:** `terrain.md` records this skill as **removed on 2026-07-12** ("no target left; deferred to skills rework") because at that time Mud was gone and forest carried no movement cost. Forest *does* now carry −1 MP and drag Foundations cost 2 MP, so the skill has a target again — but the two documents currently disagree about whether it exists. Resolving that is the skills rework's job; the currency is corrected here so the text is not additionally wrong about MP.

**Ace** (unlock condition: crossed 4 different terrain types in a single battle)
- **Instinct**: Once per battle, after an action is declared and before execution, the tank may shift 1 hex for **0 MP and no Action Token**. This is the only reactive player ability in the turn-based system and the only means of dodging a mine. *(Because it is free in both currencies, it does not interact with the token economy at all — a tank that has already fired may still Instinct.)*

Design notes:
- Counter-maneuver suits Light tanks that rely on mobility and are most vulnerable to track crits. **(Track Damaged removed by CD-COMBAT-NO-CRIT; skill pending rework)**
- Off-road Master suits Medium tanks that operate across varied terrain.
- Instinct is unique: it is the sole mid-declaration reactive ability in the game.

#### Gunner Skill Tree — Shooting and Criticals

**Fighter** (unlock condition: fired 3 ricochet shots)
- Passive: Aim interface shows impact angle preview — direct, glancing, or ricochet — before confirming the shot.

**Veteran** (unlock condition: destroyed 5 enemy tanks)
Choose one:
- **A — Sniper**: Side shots roll on the D6 critical table (same trigger as rear shots; no additional modifier from Sniper itself). A Sniper side-shot **sets** the struck face's per-battle hit-face record bit after resolution (identical to any other shot), and **reads** the record before rolling — if that face was already struck this battle, the repeated-face +1 modifier (§3.1 Step 4 / §3.7) applies on top of the base crit roll, exactly as it would for any non-Sniper shot on an already-struck face. Sniper and the repeated-face modifier are independent and stack when both conditions are met. Breach state on the struck face (§3.9) composes independently and is unaffected by Sniper. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — D6 crit roll no longer exists; Sniper's side-shot crit trigger is removed; skill effect pending the skills rework)**
- **B — Destroyer**: HE rounds are guaranteed to destroy walls and building blocks on hit; destroyed terrain becomes rubble. **(Redundant since base HE now destroys walls/obstacles in the vertical slice — combat-system.md §3.4. Destroyer needs a differentiated benefit — e.g., wider demolition radius, destroy-through-to-the-hex-behind, or a bonus vs the resulting rubble — pending the skills rework.)**

**Ace** (unlock condition: used all 3 ammo types AND destroyed a tank in the same battle)
- **Killer**: When an ammo detonation crit triggers, it rolls on the D6 crit table against all enemies within radius 2 instead of radius 1. The 2-damage detonation effect remains radius 1. Friendly tanks are never hit by this splash. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — Ammo Detonation is now deterministic and does not roll on a D6 crit table; the "rolls on the D6 crit table" portion of Killer is removed; the radius-2 splash expansion vs radius-1 base may still be salvageable but the exact effect pending the skills rework)**

Design notes:
- Sniper suits tanks engaging at long range where side shots are accessible.
- Destroyer suits Medium tanks leading assaults through fortified positions.

#### Crew Injury and Death

**Crew loss is now fully deterministic — it is a function of whether you hold the field, whether you let the tank burn, and (on a retreat) where the wreck lies, all player decisions. No die roll determines a Veteran's fate. (Supersedes the former D3 injury roll.)**

When a tank is destroyed by causes **other than ammo detonation**, resolve ALL THREE crew members identically according to this table. Look up the single applicable row; no roll is made.

| Outcome | Condition | Result for each crew member |
|---------|-----------|----------------------------|
| **Victory** | Player **holds the field** at battle end AND tank was NOT on fire at destruction AND was NOT destroyed by push into deep water or cliff | **Light Wound** — misses the next 1 battle |
| **Victory (fire / catastrophic)** | Player **holds the field** at battle end AND (tank was on fire at destruction OR was destroyed by push into deep water or cliff) | **Heavy Wound** — misses the next 2 battles |
| **Defeat** | Player does **NOT hold the field** | **Killed** — permanently removed from the roster |
| **Retreat — wreck recoverable** | Player retreats AND the destroyed tank's final hex is inside the player's own deployment zone | **Light Wound** or **Heavy Wound** (same fire/catastrophic rule as victory rows above) |
| **Retreat — wreck abandoned** | Player retreats AND the destroyed tank's final hex is outside the player's own deployment zone | **Killed** — permanently removed from the roster |

"Holds the field" means the player's force controls the battle outcome at mission end (victory condition met). A tank destroyed early in a won battle still counts as field-held if the player ultimately wins — wreck location does **not** matter on a victory. Holding the field means you recover your people wherever they fell. The wreck-location check (`wreck_in_own_zone`) applies **only** on a retreat, not on a victory or a defeat.

Crew of a tank that was only **disabled** (HP = 0 but not destroyed) and subsequently recovered by a Supply unit are **Unhurt** — this behavior is unchanged.

Wounded crew members recover by sitting out the required number of battles. Recovery occurs in the Garage (see `design/gdd/garage-supply.md`). A wounded crew member's tank slot is vacant during recovery; the tank deploys without that crew member's passives.

> **EXCEPTION S-1 — Ammo Detonation**: When a tank is destroyed by an **actual** Ammo Detonation, ALL THREE crew are killed instantly. The deterministic table above does **not** apply, and this exception applies regardless of field control or tank location. **"Actual Ammo Detonation" means the detonation precondition in `design/gdd/combat-system.md` §3.10 was satisfied — i.e., the tank's rack was non-empty (`ap_remaining + he_remaining + heat_remaining + apfsds_remaining > 0`) at the moment of resolution.** A roll-6+, fire-Turn-3, or chain event on an **empty rack** is NOT a detonation (§3.10 degrades it to an ordinary Destroyed); such a kill does **not** invoke S-1 and routes all three crew through the STANDARD deterministic injury table above (priorities 2–7), exactly as any non-detonation destruction. S-1 fires only when an explosion physically occurred.

#### Combat Brotherhood

Brotherhood is a passive bonus granted when all three crew members of a single tank have served together on that tank for 5 or more battles.

Brotherhood is broken immediately if any crew member dies or is reassigned to a different tank.

Brotherhood bonuses are cumulative — higher tiers include all lower-tier bonuses.

| Brotherhood Tier | Required Crew Ranks (all three) | Bonus |
|------------------|----------------------------------|-------|
| Fighter Brotherhood | All three at Fighter or above | **+1 MP** for this tank (re-home of the former +1 Initiative, restated from "+1 Max Move" on 2026-07-30) |
| Veteran Brotherhood | All three at Veteran or above | **+1 Reaction Fire range** — this tank's ambush denial line reaches one hex farther (re-home of the former "Reaction Fire −1 AP", void after Reaction AP was removed 2026-07-12; provisional — confirm in balance/playtest) |
| Ace Brotherhood | At least one crew member at Ace | Once per campaign: reroll one critical result and keep the better of the two rolls **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — D6 crit roll no longer exists; Brotherhood Ace bonus has lost its effect; pending the skills rework)** |

#### Crew × Tank Role Recommendations

These are design-intent pairings, not hard restrictions.

| Tank Class | Commander | Driver | Gunner |
|------------|-----------|--------|--------|
| Light | Ace — Intuition (predict ambushes) | Veteran A Counter-maneuver or Ace Instinct | Veteran A Sniper (compensate weak gun) |
| Medium | Veteran B Tactician | Veteran B Off-road Master | Veteran B Destroyer |
| Heavy | Veteran A Coolheadedness | Fighter (Heavy rarely moves; Driver conditions are hard to meet) | Veteran A Sniper or Veteran B Destroyer |

---

### States and Transitions

#### Rank States

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Recruit | Starting state | Unlock condition for Fighter met | No skills active |
| Fighter | Fighter unlock condition met after battle resolution | Unlock condition for Veteran met | Fighter passive always active |
| Veteran | Veteran unlock condition met; player selects skill A or B | Unlock condition for Ace met | Fighter passive + chosen Veteran skill active |
| Ace | Ace unlock condition met | No further rank; permanent | Fighter passive + Veteran skill + Ace ability active |

#### Crew Health States

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Active | Default; crew member is healthy | Tank destroyed (deterministic resolution) | All skills and passives apply |
| Light Wound | Tank destroyed, player holds field (victory), tank not on fire, no catastrophic terrain death; OR player retreats and wreck is inside own deployment zone with same conditions | After 1 battle passes in reserve | Crew member absent from roster for 1 battle; slot vacant on tank |
| Heavy Wound | Tank destroyed, player holds field (victory), but tank was on fire at destruction or destroyed by push into deep water/cliff; OR player retreats, wreck is inside own deployment zone, but same fire/catastrophic conditions apply | After 2 battles pass in reserve | Crew member absent from roster for 2 battles; slot vacant on tank |
| Killed | Player loses (conventional defeat); OR player retreats and wreck is outside own deployment zone; OR **actual** ammo detonation (S-1; rack non-empty per combat-system.md §3.10). An empty-rack roll-6+/fire-Turn-3 kill is NOT a detonation and does NOT route here via S-1 — it follows the standard priorities. Wreck location is NOT consulted on a victory. | None — permanent | Crew member removed from roster permanently; skills lost |

#### Brotherhood State

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| No Brotherhood | Default; fewer than 5 shared battles, or composition changed | 5 battles met with unchanged composition | No bonus |
| Active Brotherhood | All three crew have 5+ battles together on this tank | Any crew member dies or is reassigned | Tier bonus applies based on crew ranks |
| Brotherhood Broken | Any crew member dies or is reassigned | New 5-battle streak established | Bonus removed immediately; counter resets to 0 |

---

### Interactions with Other Systems

**Upgrades (`design/gdd/upgrades-synergies.md`)**
Most crew skills are designed to pair with a specific upgrade. The Upgrades system is responsible for listing which upgrades synergize with which crew skills. The Crew System does not own upgrade definitions, but crew skills are incomplete without referencing their upgrade counterparts.

**Combat System (`design/gdd/combat-system.md`)**
- Sniper (Gunner Veteran A) modifies the crit roll mechanic: side shots trigger the D6 crit table. The Sniper shot both sets and reads the target's per-battle hit-face record (see `combat-system.md` §3.1 / §3.7): if the struck side face was already hit this battle, the repeated-face +1 applies on top of the Sniper roll; if not, Sniper alone triggers the roll with no modifier. Breach state on the struck face (§3.9) composes independently with both Sniper and the repeated-face modifier. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — the D6 crit table trigger for Sniper is removed; skill effect pending the skills rework)**
- Killer (Gunner Ace) modifies ammo detonation: splash radius increases to 2 hexes. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — Ammo Detonation no longer rolls D6 crit table; the "D6 crit table" portion of Killer's effect is removed; the radius expansion mechanic may be salvageable but pending the skills rework)**
- Destroyer (Gunner Veteran B) modifies HE interaction with terrain: guaranteed destruction of walls and blocks.
- Coolheadedness (Commander Veteran A) modifies the Suppression MP-removal rule (§3.2: −1 MP, floor 0, non-stacking). It does not touch the ambush-block half.
- The Combat System is responsible for implementing these rule overrides when the relevant crew skill is active. The Crew System is responsible for exposing skill active/inactive flags to the Combat System.

**Tank Classes (`design/gdd/tank-classes.md`)**
Tank class determines which terrain types are traversable and what base MP and gun stats a tank has. Crew skills modify these base values — **but never the Action Token count**, which is 1 for every tank and is not a crew-modifiable stat (`upgrades-synergies.md` Interactions; only upgrades may grant *restricted* bonus tokens, and no crew skill does). The Crew System does not change base stats — it applies deltas on top of them.

**Garage & Supply (`design/gdd/garage-supply.md`)**
- Crew live in the Garage between missions. Wound recovery is tracked there.
- Supply unit proximity at the moment of tank destruction determines which injury table is used.
- The Garage system is responsible for tracking battle-count-in-reserve for wound recovery and battle-count-together for Brotherhood.

**Turn Structure (`design/gdd/turn-structure.md`)**
- Tactician / Overwatch Redirect (Commander Veteran B) re-triggers a radius-3 ambushing ally's Reaction Fire check when this tank finishes its activation. Turn Structure owns Reaction Fire timing (Phase 1a) that this ability hooks into.
- Instinct (Driver Ace) allows a hex shift after action declaration and before execution. Turn Structure is responsible for the declaration/execution split that makes this possible.

**Initiative — removed (IGOUGO migration, 2026-07-10):** The per-unit Initiative system was deleted; the crew modifiers that fed it were re-homed:
- Fighter Brotherhood grants **+1 MP** (was +1 initiative, then +1 Max Move) — consumed by `turn-structure.md` MP Accounting.
- Tactician became **Overwatch Redirect** (Reaction Fire re-trigger; see Turn Structure above) — no queue reorder remains.
- Off-road Master now **removes the terrain MP surcharge** (was a forest initiative-penalty waiver) — a Driver mobility effect resolved against `terrain.md` movement costs. See the conflict flag on the skill itself: `terrain.md` records it as removed.

**AP → MP + Action Token (2026-07-30):** the unified AP budget was replaced by MP (movement and hull rotation) plus one Action Token (the turn's single deed) — see `turn-structure.md` Design History. Crew-side effects: every "AP" reference above and below is now MP; Coolheadedness protects MP only; Driver Fighter/Off-road Master act on MP surcharges; Instinct is free in both currencies. **No crew skill grants, restores, or protects an Action Token** — that is deliberate, so crew progression can never widen how many things a tank does per turn, only how far and how safely it moves.

---

## Formulas

### Rank Unlock Conditions

Rank unlock conditions are pass/fail threshold checks, not continuous calculations.

```
rank_unlocked = (condition_counter >= threshold)
```

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `condition_counter` | int | 0–unbounded | Running count of the tracked combat event for this crew member |
| `threshold` | int | 1–unbounded | Required count to unlock the rank (see table below) |
| `rank_unlocked` | bool | true/false | Whether the rank condition has been satisfied |

**Activation timing — deferred to the next battle (ruling 2026-07-03, cross-review S4).** A rank-unlock *condition* may become satisfied at any moment, including **mid-battle** (e.g., the Gunner Veteran "destroy 5 tanks" counter, or the Ace "used all 3 ammo types AND destroyed a tank in the same battle" condition, both of which can complete inside a single engagement). Regardless of when the condition completes, the **rank-up check and the resulting skill/passive activation are processed uniformly between battles**, at the inter-battle campaign step (`campaign-operations.md` Step 1, Battle Outcome). The newly granted rank, skill, or passive is **first usable in the NEXT battle** — never mid-battle and never mid-round. Consequences:
> - No skill or passive ever activates during the battle in which its condition was met. This keeps the round deterministic and avoids any mid-round mutation of MP / Reaction Fire timing (e.g., a newly-earned Tactician cannot use Overwatch Redirect the very round it was unlocked).
> - An Ace whose condition is *designed* to complete within one battle is therefore intentionally usable only from the following battle. This is the accepted trade-off for a clean, predictable activation model.
> - The condition counter still increments in real time during the battle; only the promotion's *effect* is deferred.

**Thresholds by crew slot and rank:**

| Crew Slot | Rank | Condition Tracked | Threshold |
|-----------|------|-------------------|-----------|
| Commander | Fighter | Battles survived | 3 |
| Commander | Veteran | Times survived under Suppression | 3 |
| Commander | Ace | Consecutive battles with zero squad losses | 3 |
| Driver | Fighter | Distinct terrain types entered (campaign total) | 3 |
| Driver | Veteran | Times escaped Reaction Fire | 2 |
| Driver | Ace | Distinct terrain types entered in a single battle | 4 |
| Gunner | Fighter | Ricochet shots fired | 3 |
| Gunner | Veteran | Enemy tanks destroyed | 5 |
| Gunner | Ace | Ammo types used AND tank destroyed in same battle (compound) | 1 of each |

**Output range**: Boolean. No clamping needed.

**Worked example — Commander Fighter:**
Commander has survived battles 1, 2, and 3. `condition_counter = 3`, `threshold = 3`. `3 >= 3` → `rank_unlocked = true`. Fighter passive (View range +1) activates immediately after battle 3 resolves.

**Worked example — Gunner Ace (compound condition):**
Gunner used only AP and HE this battle (`ammo_types_used = 2`). Ace requires all 3 ammo types used AND a tank destroyed in the same battle. `2 < 3` → condition not met. Next battle, Gunner uses AP, HE, and HEAT, and kills a tank. Both sub-conditions satisfied in the same battle → `rank_unlocked = true`.

---

### Crew Injury Resolution (Deterministic)

```
outcome = crew_injury(ammo_detonation, holds_field, is_retreat, destroyed_by_fire, catastrophic_terrain_death, wreck_in_own_zone)
```

All three crew members of a destroyed tank receive the same outcome; no per-member randomness.

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `ammo_detonation` | bool | true/false | An **actual** Ammo Detonation occurred — the precondition in `combat-system.md` §3.10 was satisfied (rack non-empty: `ap_remaining + he_remaining + heat_remaining + apfsds_remaining > 0`) at the moment of resolution. A roll-6+/fire-Turn-3/chain event on an **empty** rack sets this `false` (it is an ordinary Destroyed, not a detonation). S-1 exception — checked first. |
| `holds_field` | bool | true/false | Player wins the battle (victory condition met at mission end) |
| `is_retreat` | bool | true/false | Battle ended as a player retreat (neither victory nor conventional defeat) |
| `destroyed_by_fire` | bool | true/false | Tank was on fire at the moment of destruction |
| `catastrophic_terrain_death` | bool | true/false | Tank was destroyed by a push into deep water or off a cliff |
| `wreck_in_own_zone` | bool | true/false | The destroyed tank's final hex is inside the player's own deployment zone — **consulted only when `is_retreat = true`** |
| `outcome` | enum | {light_wound, heavy_wound, killed} | State applied to every crew member; no unhurt result from destruction (unhurt applies only to disabled/recovered tanks) |

**Resolution priority (evaluate top to bottom; first match wins):**

| Priority | Condition | Outcome |
|----------|-----------|---------|
| 1 | `ammo_detonation = true` (actual detonation — rack non-empty per §3.10) | killed (S-1, instant, no further checks) |
| 2 | `holds_field = true` AND `destroyed_by_fire = false` AND `catastrophic_terrain_death = false` | light_wound |
| 3 | `holds_field = true` AND (`destroyed_by_fire = true` OR `catastrophic_terrain_death = true`) | heavy_wound |
| 4 | `is_retreat = true` AND `wreck_in_own_zone = true` AND `destroyed_by_fire = false` AND `catastrophic_terrain_death = false` | light_wound |
| 5 | `is_retreat = true` AND `wreck_in_own_zone = true` AND (`destroyed_by_fire = true` OR `catastrophic_terrain_death = true`) | heavy_wound |
| 6 | `is_retreat = true` AND `wreck_in_own_zone = false` | killed (wreck abandoned) |
| 7 | `holds_field = false` AND `is_retreat = false` (conventional defeat) | killed |

Note: `wreck_in_own_zone` is only evaluated at priorities 4–6 (retreat branch). It is never read on a victory (priorities 2–3) or a conventional defeat (priority 7).

**Output range**: Discrete enum; no clamping. All 3 crew receive the same outcome simultaneously. No die roll at any step.

**Worked example — victory, clean kill:**
Player wins the battle. Tank was destroyed deep in enemy territory by a finishing AP shot (not on fire, not pushed off terrain, no ammo detonation). Priority 2 applies — `holds_field = true`, `destroyed_by_fire = false`, `catastrophic_terrain_death = false` → all three crew: `light_wound` (each misses 1 battle). Wreck location is irrelevant.

**Worked example — victory, tank was burning:**
Player wins the battle. Tank was set on fire turn 1 and destroyed by fire turn 2 (not ammo detonation). Priority 3 applies → all three crew: `heavy_wound` (each misses 2 battles).

**Worked example — retreat, wreck inside own zone:**
Player retreats. Destroyed tank's final hex is inside the player's own deployment zone. Tank was not on fire, no catastrophic terrain death. Priority 4 applies → all three crew: `light_wound`.

**Worked example — retreat, wreck outside own zone:**
Player retreats. Destroyed tank's final hex is in the middle of the map (outside own deployment zone). Priority 6 applies → all three crew: `killed`.

**Worked example — defeat:**
Player loses the battle (conventional defeat, not retreat). Priority 7 applies regardless of how or where the tank was destroyed → all three crew: `killed`.

---

### Combat Brotherhood Battle Counter

```
brotherhood_active = (shared_battle_count >= BROTHERHOOD_THRESHOLD) AND (composition_unchanged)
```

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `shared_battle_count` | int | 0–unbounded | Number of battles all three current crew have completed together on this specific tank |
| `BROTHERHOOD_THRESHOLD` | int | 5 (tunable) | Minimum shared battles required to activate Brotherhood |
| `composition_unchanged` | bool | true/false | True if no crew member has died or been reassigned since Brotherhood was last activated |
| `brotherhood_active` | bool | true/false | Whether Brotherhood bonuses currently apply |

**Output range**: Boolean.

**Worked example:**
Three crew members have completed 5 battles together. `shared_battle_count = 5`, `BROTHERHOOD_THRESHOLD = 5`, `composition_unchanged = true`. `5 >= 5 AND true` → `brotherhood_active = true`. All three are at Veteran rank → Fighter Brotherhood (+1 MP) and Veteran Brotherhood (+1 Reaction Fire range) both apply.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Veteran crew member is killed (total loss) | Crew member is permanently removed. The chosen Veteran skill is lost. A replacement crew member enters at Recruit rank. | Veteran loss is intentionally more costly than Recruit loss to create emotional weight around experienced crew. |
| Recruit crew member is killed | Crew member is permanently removed. No skills were active. Replacement enters at Recruit rank. | Recruits are replaceable; the game should not punish the player harshly for losing an untested crew member. |
| Wounded crew member's tank is deployed | Wounded crew member's slot is vacant for that mission. Tank deploys with 2 active crew. The vacant slot contributes no passives. | A tank should remain usable but impaired rather than being locked out entirely. |
| Brotherhood is broken by crew death | `shared_battle_count` resets to 0. Brotherhood bonuses are removed immediately. The surviving two crew members' counts do not carry over when a replacement joins. | Brotherhood is a bond among a specific trio, not a tank property. A new crew member must build trust from zero. |
| Brotherhood is broken by reassignment | Same as death: counter resets to 0 for the affected tank. The reassigned crew member's counter on the new tank also resets to 0. | Reassignment severs the bond on both ends. |
| Tank destroyed in a lost battle (conventional defeat) | All three crew are killed. Tank slot is empty. Player must acquire new crew (from Garage reserve or replacement pool). | Catastrophic total loss is possible and intentional; it is the direct cost of losing the field. |
| Tank destroyed in enemy territory but player wins | Crew are recovered (light wound normally; heavy wound if tank was on fire or destroyed by catastrophic terrain). They are NOT killed. | Holding the field means you recover your people wherever they fell — wreck location is irrelevant on a victory. |
| Wreck abandoned outside own deployment zone on retreat | All three crew are killed. | On a retreat the player cannot reach a wreck deep in enemy territory; the crew are lost with it. This applies on retreat only, never on victory. |
| Commander Ace condition (3 consecutive battles, zero squad losses) is in progress and the squad suffers a loss | Consecutive counter resets to 0. The Commander must restart the streak. | The condition tracks an unbroken streak, not a cumulative total. Any loss breaks it. |
| Driver Ace condition (4 terrain types in one battle) on a map with fewer than 4 traversable terrain types | The condition cannot be met on that map. No unlock is possible. | The condition is map-dependent. This is acceptable; Ace is a rare rank and not all crew will reach it in every campaign. |
| Gunner Ace: Killer ability splashes radius 2, but enemy is at exactly radius 2 and an allied tank is at radius 1.5 (i.e., adjacent hex is ambiguous) | Killer explicitly never hits allies regardless of position. Allied tanks in the splash area are immune. Only enemy units in radius 2 roll. | The rule "never hits allies" is absolute. No distance edge case overrides it. |
| Veteran skill already chosen; player wants to change it | Not permitted. Veteran skill choice is permanent. Player may reassign the crew member to a different tank but the skill does not change. | Permanence creates consequence and identity. Reversible choices reduce the emotional weight of the decision. |
| Tank destroyed mid-battle; surviving crew member had accumulated 4/5 Brotherhood battles | The wounded/surviving crew member retains their personal battle count. If they return and the composition is restored (replacement joins), the new trio starts at 0. | Brotherhood belongs to the specific trio, not the individual crew member. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| `design/gdd/combat-system.md` | Crew depends on Combat | Crew skills modify Suppression MP-removal and HE terrain destruction. **(crit-roll override hooks removed by CD-COMBAT-NO-CRIT 2026-06-17 — the D6 crit no longer exists; crit-dependent skills pending the skills rework.)** Combat must expose override hooks for the surviving rules. |
| `design/gdd/combat-system.md` | Combat depends on Crew | Combat reads active crew skill flags to determine which rule overrides apply for each tank. |
| `design/gdd/upgrades-synergies.md` | Crew depends on Upgrades | Crew skills are designed to pair with specific upgrades. Full crew skill value is only realized when the corresponding upgrade is equipped. |
| `design/gdd/tank-classes.md` | Crew depends on Tank Classes | Crew skills apply deltas on top of class base stats. Tank class determines what the crew skill modifies. |
| `design/gdd/garage-supply.md` | Crew depends on Garage & Supply | Wound recovery tracking and battle-count-together for Brotherhood live in the Garage system. |
| `design/gdd/turn-structure.md` | Crew depends on Turn Structure | (1) Overwatch Redirect (Tactician) and Instinct require Turn Structure to support Reaction Fire re-trigger timing (Phase 1a) and the declaration/execution split respectively. (2) **Battle-end signal contract:** Turn Structure is the authoritative source of `holds_field`, `is_retreat`, and (per destroyed tank) `wreck_in_own_zone`, which the crew-injury priority table (Formulas) consumes. The dead-tie chain (ADR-0006) resolves to a winner and sets `holds_field` accordingly (a dead-tie loss → `holds_field = false`, conventional-defeat branch). |

---

## Tuning Knobs

| Parameter | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|-------------------|-------------------|
| Commander Fighter threshold (battles survived) | 3 | 2–5 | Slower path to view range bonus; less early-game information advantage | Faster Fighter unlock; view range bonus available earlier |
| Commander Veteran threshold (suppression survivals) | 3 | 2–5 | Requires more deliberate suppression-tanking; slows Veteran unlock | Easier to unlock by accident; reduces sense of earned rank |
| Commander Ace threshold (consecutive no-loss battles) | 3 | 2–4 | Longer streak required; Ace rare in most campaigns | Ace more accessible; reduces prestige of Intuition ability |
| Driver Fighter threshold (terrain types in campaign) | 3 | 2–4 | Requires more map variety before passive; penalizes linear campaigns | Unlocks earlier; Driver passive available on simpler maps |
| Driver Veteran threshold (Reaction Fire escapes) | 2 | 1–4 | More Reaction Fire survivals needed; slows tactical Driver builds | Unlocks very early if player uses aggressive movement patterns |
| Driver Ace threshold (terrain types in one battle) | 4 | 3–5 | Requires actively hunting terrain in a single battle; may be impossible on small maps | Easier to unlock; reduces uniqueness of Instinct ability |
| Gunner Fighter threshold (ricochet shots) | 3 | 2–5 | Preview unlocks later; new players lack angle feedback longer | Preview unlocks very early; reduces learning curve but also reduces reward |
| Gunner Veteran threshold (tanks destroyed) | 5 | 3–8 | Slows Veteran unlock; Sniper/Destroyer remain late-campaign rewards | Faster unlock; Sniper available earlier, potentially too impactful early |
| Gunner Ace compound condition (all 3 ammo types + kill in one battle) | 1 occurrence | — (compound; cannot be simplified to a range) | N/A — condition is binary per-battle | N/A |
| Brotherhood threshold (shared battles) | 5 | 3–8 | Longer commitment required; Brotherhood is a late-campaign reward | Brotherhood activates earlier; reduces campaign length needed for full benefit |
| Tactician radius (ally Reaction Fire re-trigger) | 3 hexes | 2–5 | Larger coordination range; Overwatch Redirect reaches more allies | Smaller range; requires tighter formation play for the skill to function |
| Intuition radius (enemy movement vectors) | 2 hexes | 1–3 | More information; approaches reconnaissance dominance at 3+ | Less information; Intuition value decreases on larger maps |
| Killer splash radius (ammo detonation crit) | 2 hexes | 1–3 | Larger AoE; significantly stronger in dense formations | Reduces Killer differentiation from the base detonation rule |

---

## Acceptance Criteria

- [ ] Each tank correctly initializes with exactly 3 crew slots (Commander, Driver, Gunner) containing Recruit-rank crew members.
- [ ] Commander Fighter passive (View range +1) activates automatically after the 3rd battle survived, with no player action required.
- [ ] Commander Veteran unlock presents the player with a binary choice (Coolheadedness or Tactician); choice is saved and cannot be changed.
- [ ] Commander Ace (Intuition) reveals enemy movement vectors in radius 2 at the start of the tank's turn, showing direction only (not destination).
- [ ] Driver Fighter passive reduces the terrain MP surcharge by 1, to a minimum of 1 MP per hex; it never reduces the base 1 MP cost of a normal move.
- [ ] Driver Veteran A (Counter-maneuver) ignores one Track Damaged crit per battle automatically, without player input. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — Track Damaged status no longer exists; AC pending skills rework)**
- [ ] Driver Veteran B (Off-road Master) removes the terrain MP surcharge (drag Foundations cost 1 MP; forest's −1 MP does not apply). *(Blocked on the existence conflict with `terrain.md` — see the skill's conflict flag.)*
- [ ] Driver Ace (Instinct) allows exactly one free 1-hex shift per battle, triggered after action declaration and before execution; costs 0 MP and no Action Token, and remains available to a tank that has already spent its token.
- [ ] Gunner Fighter passive displays impact angle preview (direct/glancing/ricochet) on the aim interface before shot confirmation.
- [ ] Gunner Veteran A (Sniper) applies D6 crit table to side shots; no additional modifier from Sniper itself, but the repeated-face +1 modifier (`combat-system.md` §3.7) is applied when the struck side face was already hit this battle. The Sniper side-shot sets the face's hit-record bit after resolution (identical to any other penetrating shot). Breach state on the face (§3.9) is unaffected by Sniper and composes independently. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — D6 crit trigger removed; AC pending skills rework)**
- [ ] Gunner Veteran B (Destroyer) causes HE to always destroy walls and building blocks, leaving rubble; partial destruction does not occur.
- [ ] Gunner Ace (Killer) ammo-detonation splash radius expands to 2 hexes. **(crit removed by CD-COMBAT-NO-CRIT 2026-06-17 — the "D6 crit roll on radius-2 enemies" portion no longer exists; the radius-expansion mechanic may be salvageable but the AC is pending the skills rework.)**
- [ ] When a tank is destroyed (non-ammo-detonation), all 3 crew receive the same outcome with no die roll; outcome is determined by `holds_field`, `is_retreat`, `destroyed_by_fire`, `catastrophic_terrain_death`, and (retreat branch only) `wreck_in_own_zone`.
- [ ] Victory + tank not on fire + no catastrophic terrain death → all 3 crew receive light wound (miss 1 battle), regardless of where the wreck lies.
- [ ] Victory + tank was on fire at destruction or pushed into deep water/cliff → all 3 crew receive heavy wound (miss 2 battles), regardless of where the wreck lies.
- [ ] Tank destroyed in enemy territory but player wins → crew recovered (wounded per above rules), NOT killed. `wreck_in_own_zone` is not evaluated.
- [ ] Player loses (conventional defeat) → all 3 crew killed permanently; wreck location is not evaluated.
- [ ] Player retreats + wreck inside own deployment zone → crew receive light or heavy wound per fire/catastrophic rules (same as victory severity logic).
- [ ] Player retreats + wreck outside own deployment zone → all 3 crew killed permanently.
- [ ] Ammo detonation (S-1): when an **actual** Ammo Detonation occurs (rack non-empty per combat-system.md §3.10), all 3 crew are killed instantly regardless of field control or tank position; no other checks performed.
- [ ] Empty-rack kill is NOT S-1: a roll-6+, fire-Turn-3, or chain event on a tank whose rack is empty (`ap_remaining + he_remaining + heat_remaining + apfsds_remaining == 0`) does NOT invoke S-1; all 3 crew route through the standard deterministic injury table (priorities 2–7) per field control / retreat / wreck location.
- [ ] A disabled tank (HP = 0, not destroyed) whose crew is recovered via Supply unit results in all 3 crew unhurt.
- [ ] Wounded crew members do not appear on the tank roster during their recovery battles; their skill passives do not apply to the tank.
- [ ] Brotherhood activates only when all 3 current crew members have completed 5+ battles together on the same tank.
- [ ] Fighter Brotherhood grants +1 MP when all three crew are at Fighter rank or above and Brotherhood is active.
- [ ] No crew skill or Brotherhood tier grants, restores, or protects an Action Token; every crew effect acts on MP, range, information, or combat resolution only.
- [ ] Veteran Brotherhood grants +1 Reaction Fire range when all three crew are at Veteran rank or above and Brotherhood is active.
- [ ] Ace Brotherhood grants one-per-campaign crit reroll when at least one crew member is at Ace rank and Brotherhood is active.
- [ ] Brotherhood is removed immediately on crew death or reassignment; shared battle counter resets to 0 for the affected tank.
- [ ] Crew reassignment is only available in the Garage screen between missions; no reassignment is possible during a battle.
- [ ] No crew rank, skill selection, or Brotherhood state is hardcoded; all thresholds read from external configuration.
- [ ] All crew state changes (rank-up, wound, death, brotherhood) are logged to the session audit trail.

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Veteran skill pairing with upgrade | `design/gdd/upgrades-synergies.md` | Upgrade-to-crew-skill pairing table | Rule dependency |
| Sniper modifies crit roll for side shots | `design/gdd/combat-system.md` | D6 crit table (§3.7); repeated-face +1 modifier and hit-face record (§3.1 Step 4 / §3.7); breach composes independently (§3.9) — **(crit removed by CD-COMBAT-NO-CRIT; cross-reference pending skills rework)** | Rule dependency |
| Killer modifies ammo detonation splash radius | `design/gdd/combat-system.md` | Ammo detonation (§3.10); splash radius rule — **(crit removed by CD-COMBAT-NO-CRIT; D6 crit table portion of Killer removed; radius mechanic pending skills rework)** | Rule dependency |
| S-1 gated on actual detonation | `design/gdd/combat-system.md` | Detonation precondition `rack_empty` (§3.10) | Rule dependency |
| Destroyer modifies HE vs terrain | `design/gdd/combat-system.md` | HE terrain destruction rule | Rule dependency |
| Coolheadedness modifies Suppression MP removal | `design/gdd/combat-system.md` | Suppression MP-removal rule (§3.2) | Rule dependency |
| Crew skills apply to class base stats | `design/gdd/tank-classes.md` | Base MP, gun stats per class (the Action Token count is not crew-modifiable) | Data dependency |
| Wound recovery tracked in Garage | `design/gdd/garage-supply.md` | Crew wound state; recovery battle counter | State trigger |
| Brotherhood battle-count tracked in Garage | `design/gdd/garage-supply.md` | Shared battle counter per crew trio | Data dependency |
| Tactician / Overwatch Redirect re-triggers ally Reaction Fire | `design/gdd/turn-structure.md` | Reaction Fire re-trigger timing (Phase 1a) | Rule dependency |
| Instinct shifts after declaration | `design/gdd/turn-structure.md` | Declaration/execution split | Rule dependency |
| Off-road Master removes the terrain MP surcharge | `design/gdd/terrain.md` | Foundation MP costs (and the skill's contested existence — see conflict flag) | Rule dependency |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does the Gunner Fighter impact-angle preview affect enemy AI targeting decisions, or is it purely a player-facing UI element? | game-designer | — | — |
| Is there a maximum roster size for crew in reserve, or can the player accumulate unlimited wounded crew waiting for recovery? | game-designer | — | — |
| When Tactician is used, does the moved ally consume its normal activation or is this an additional activation? | game-designer | — | **SUPERSEDED (2026-07-10):** The queue-reorder Tactician was a no-op under IGOUGO free squad ordering and was redesigned to **Overwatch Redirect** (once/battle, on finishing this tank's activation, re-trigger a radius-3 ambushing ally's Reaction Fire check; charge spent even if the trigger is not met). See `design/gdd/turn-structure.md` Phase 1a + Commander Veteran B above. |
