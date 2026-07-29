# Garage & Supply System

> **Status**: Draft
> **Author**: economy-designer
> **Last Updated**: 2026-05-30
> **Last Verified**: 2026-05-30
> **Implements Pillar**: Anti-Grind

## Summary

The Garage & Supply system governs how the player maintains a pool of 2–5 tanks between battles, spends a capped supply resource to repair and upgrade them, and captures or replaces lost tanks. Supply is hard-capped at 15 points, making grinding impossible and forcing deliberate decisions about which tanks to heal, rest, or sacrifice. It is the economic layer of Iron Hex — a SUPPORT loop whose purpose is to keep crew-bearing tanks alive and fielded. (The primary progression loop is the Crew System; see game-concept.md.)

> **Quick reference** — Layer: `Feature` · Priority: `Vertical Slice` · Key deps: `Tank Classes`, `Combat`

---

## Overview

Between each battle the player manages a garage of 3–5 tanks. Only three tanks deploy per mission; the remainder sit in reserve, healing HP and clearing crew wounds for free over one or two battle cycles. Supply — a hard-capped currency that never exceeds 15 points — funds full repairs, status fixes, ammo restocks, upgrades, class changes, and tank replacement. Earning supply requires winning battles under optional performance conditions; losing or retreating yields nothing. The supply ceiling and the free-healing reserve together eliminate grind: the player can never accumulate a safety stockpile, so every supply point is a meaningful choice, and rest rotation is always the cheapest path when time allows.

---

## Player Fantasy

The player should feel like a beleaguered field commander who knows every vehicle by name and must make hard calls under resource pressure. Sending a battered tank into battle because supply ran out — or gambling that it will survive long enough to rest next cycle — should carry real emotional weight. Capturing a trophy tank should feel like a windfall that briefly eases pressure without removing it. The supply cap communicates that the war doesn't wait: there is never a safe "grind for supplies" option, only the next mission and whatever is in the garage right now. Victories under difficult conditions should feel earned, not bought.

---

## Detailed Design

### Core Rules

#### Garage Pool

1. The garage holds between 2 and 5 tanks at all times (2 is the minimum during loss recovery; 5 is the hard cap).
2. Every battle deploys exactly 3 tanks. An empty deployment slot is a real disadvantage — it is never filled with a dummy unit.
3. Campaign 1 begins with a fixed composition of 3 tanks: one Light, one Medium, one Heavy (the Classic preset). This starting set teaches all three archetypes before the player may customise.
4. From the second campaign onward the player chooses from unlocked starting presets: Classic, Wedge, Armor, Ghost, Asymmetry, or Custom (compositions defined in `design/gdd/campaign-operations.md`).
5. Garage size expands through campaign branch choices:
   - Campaign start: 3 tanks.
   - After Op 2 — Branch A: receive a 4th tank. Branch B: +3 supply (standard Safe-path reward, no 4th tank — see `design/gdd/campaign-operations.md` for the canonical operation reward table).
   - After Op 3 (hard path) — Branch A: receive a 5th tank.
   - Hard cap: 5 tanks. No further expansion is possible.
6. When a tank is lost in battle it is removed from the garage permanently. The player may replace it by spending supply (see Costs) or by capturing a trophy. Running with fewer than 3 tanks is permitted but intentionally disadvantageous.

#### Reserve Healing

7. Any tank not deployed in a battle is in reserve for that battle cycle.
8. Reserve for 1 battle cycle: +2 HP restored free; light crew wounds clear.
9. Reserve for 2 consecutive battle cycles: +4 HP restored free; heavy crew wounds clear.
10. Reserve healing caps at the tank's base HP — it cannot exceed maximum HP.
11. Crew wounds do not heal from supply repair; only reserve time clears them.

#### Supply Repair

12. A player may spend supply at any time outside of battle to repair a tank to full HP at a cost of −1 supply per HP missing.
13. Repairing a burned tank incurs a surcharge on top of the per-HP cost (see Repair-After-Fire rules below).
14. Supply repair has no effect on crew wounds.

#### Breached Armor — Inter-Battle Persistence

15. A face that is Breached during battle (see `design/gdd/combat-system.md` §3.9) persists to the campaign save. The −1 effective ArmorRank penalty on that face carries into every subsequent battle for the remainder of the campaign.
16. **Field Maintenance (garage repair action) — implemented (ruling 2026-07-03, cross-review D2).** In the garage between battles, the player may repair a Breached face by spending supply: **`breach_repair_cost` = 2 supply per breached face** (flat, per face). Repairing restores that face's ArmorRank to normal (removes the −1 penalty) and clears the breach from the campaign save. Multiple faces on the same tank are repaired independently at 2 supply each. This is the unified inter-battle maintenance sink and also **replaces the Track/Gun-Damaged repair sink that CD-COMBAT-NO-CRIT removed** (cross-review D-W4). Breach is no longer permanent-by-default: it persists until the player either pays to repair it or chooses to leave it (a real supply-vs-armor trade-off, in keeping with the Anti-Grind pillar). If the player never repairs, the −1 penalty still carries forward, so leaving breaches unrepaired remains a meaningful (recoverable) consequence rather than an irreversible one.

#### Supply Economy — Income

15. Income is earned only on victory. Defeat or retreat yields 0 supply.
16. Base victory income: +3 supply.
17. Bonus conditions (each is independent and cumulative):
    - Capture all map control points: +1 supply.
    - No friendly tanks destroyed during the battle: +2 supply.
    - Win in 4 turns or fewer: +1 supply.
    - Scrap a captured trophy tank (destroy it after capture rather than keeping it): +1 supply.
18. Maximum income from a single battle: +7 supply (base 3 + all four bonuses).

#### Supply Economy — Costs

19. All costs are paid in supply points. No cost may be paid in partial supply; all costs are integers.
> **NOTE (CD-COMBAT-NO-CRIT, 2026-06-17; updated CD-COMBAT-HE-CONTROL, 2026-07-03):** The **Track Damaged** and **Gun Damaged** statuses were removed from combat (they were D6 crit-roll results; the crit roll is gone — see `combat-system.md`). Their repair actions (−2 supply each) were the supply economy's **only mid-campaign repair sink for combat damage other than HP**. **Track Damaged has since returned (2026-07-03) — but as a TRANSIENT HE-side −1-AP status that expires on its own next round, NOT a persistent repairable component.** So it is still **not** a garage repair sink; **Gun Damaged remains removed entirely.** With that input still gone, the repair-and-supply economy needs a **separate rework** (e.g. new deterministic damage states to repair, or re-pointing the sink). NOT redesigned here — flagged so the loss of a supply sink is not silently shipped. Every `track_repair_cost` / `gun_repair_cost` reference in this document (the two struck-through cost rows below, the Repair-Cost formula, its variable rows, and the tuning knobs) is **dead** and retained only for traceability until that rework lands.

20. Cost table:

    | Action | Supply Cost |
    |--------|-------------|
    | Repair HP | −1 per HP missing |
    | ~~Repair track status~~ | ~~−2~~ — see NOTE below |
    | ~~Repair gun status~~ | ~~−2~~ — see NOTE below |
    | Restock ammo | −1 per 2 rounds |
    | Upgrade Slot 1 | −3 |
    | Upgrade Slot 2 | −4 |
    | Upgrade Slot 3 (Signature) | −6 |
    | Replace tank (same class) | −4 |
    | Change tank class (once per campaign) | −6 |
    | Add extra tank when garage has fewer than 5 | −8 |

#### Repair-After-Fire Surcharges

21. If a tank was on fire for exactly 1 turn before being extinguished or destroyed: HP repair for that tank costs +1 supply above the normal per-HP rate for that repair action.
22. If a tank was on fire for 2 or more turns: HP repair costs +2 supply above normal, AND any Slot 2 or Slot 3 upgrade the tank held is permanently lost and cannot be restored by any means.

#### Trophy Capture

23. Trophy capture is available on victory. On RETREAT, capture is forfeited (the opponent holds the field) WITH ONE EXCEPTION: a disabled enemy tank (HP = 0) located inside the retreating player's OWN deployment zone at the moment retreat resolves may still be captured. This single exception is intentional and does not reopen the farm-by-retreat exploit, because the enemy tank must already be disabled and sitting in the player's own zone. See `turn-structure.md` retreat mechanics.
24. At battle end, any enemy tank at HP = 0 may be either captured or scrapped (destroyed for +1 supply).
25. Own tanks at HP = 0 are evacuated automatically to the garage — the player does not need to choose this.
26. A captured trophy tank enters the garage with the following properties:
    - HP: equal to HP at battle end (0 — requires supply repair before deployment).
    - Upgrades: Slot 1 upgrade is preserved if the original tank had one; Slot 2 and Slot 3 upgrades are lost.
    - Crew: empty — the player must assign crew from their roster before the tank can deploy.
    - Name: factory default (can be renamed in the garage interface).
    - Hull trait: one random positive-or-neutral hull trait is assigned on capture.
27. The number of captures permitted per battle equals the number of free slots in the garage at battle end. A garage of 4 active tanks has 1 free slot; a full garage of 5 allows no captures.

#### Safety Net — Lost Slot 2+ Upgrade

28. If the player lost a tank that held a Slot 2 or higher upgrade (through destruction, fire burn-out, or any other cause), the next tank to enter the garage by any means — purchase or trophy — receives Slot 1 unlocked for free, representing a battle-tested machine sent from reserves.
29. This benefit applies once per loss event and does not stack.

#### Loss Log (Graveyard)

30. Every tank destroyed is recorded permanently in the loss log, persisting across campaigns.
31. The loss log is mechanically inert — it has no gameplay effect.
32. Each entry records: tank name, class, battles survived, kill count, mission where lost, cause of loss (overkill / detonation / water / fire / not evacuated), crew survivors and crew killed, and a description of the last shot.

#### Squad Composition and Mission Planning

33. The player sees the mission description — including visible enemy composition signals — before forming the deployment squad of 3.
34. Choosing which 3 tanks to bring from the garage is the primary pre-battle tactical decision.
35. A tank in reserve at partial HP (e.g., 2/8) is a valid reason to leave it out; reserve healing is the zero-cost alternative to supply repair when the mission can be completed without that tank.

---

### States and Transitions

Tank lifecycle states within the garage and battle systems:

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| **Active — Full HP** | Tank created, repaired to full, or reserve-healed to full | Deployed; takes damage | Available for deployment; no healing tick needed |
| **Active — Damaged** | Takes HP damage in battle or ends battle below max HP | Repaired via supply; reserve-healed to full | Available for deployment; accrues reserve heal each skipped battle |
| **Reserve — Healing** | Not selected for deployment when battle begins | Deployed in a subsequent battle | Gains +2 HP per battle skipped (cap: base HP); clears wounds per schedule |
| **Deployed — In Battle** | Selected in squad of 3 when mission launches | Battle ends (victory, defeat, or retreat) | Active in combat; no healing; wounded crew sits out the slot |
| **Deployed — Disabled (HP 0)** | HP reaches 0 during battle | Battle ends | Awaits battle outcome: evacuation if own tank; capture/scrap choice if enemy |
| **Evacuated** | Own tank reaches HP 0; battle ends | Repaired with supply or reserve-healed | Returns to garage at HP 0; does not auto-repair |
| **Trophy — Uncleaned** | Enemy tank captured at battle end | Crew assigned; HP repaired | Sits in garage; cannot deploy until crew is assigned |
| **Trophy — Ready** | Crew assigned to captured tank | Deployed or further upgraded | Deployable but may still need HP repair |
| **Destroyed (Permanent)** | Tank is scrapped by player choice; or tank at HP 0 not captured; or all-tanks-lost Game Over | Never | Recorded in loss log; removed from garage permanently |

---

### Interactions with Other Systems

| System | Interaction | Data Flow |
|--------|-------------|-----------|
| **Combat System** | Determines HP loss, fire duration, and whether a kill was overkill (overkill = not capturable) | Combat outputs: HP remaining, fire_turns, overkill flag → Garage reads these at battle end. (Track Damaged / Gun Damaged are no longer persistent battle-end outputs — see NOTE under Supply Economy — Costs.) |
| **Tank Classes** | Each class has a base HP value that caps reserve healing and sets the per-HP repair cost scale | Tank Classes provides base_hp per class → Garage uses it as the healing cap and repair denominator |
| **Crew System** | Reserve healing clears crew wounds; supply repair does not; deployed wounded crew empties a battle slot | Crew provides wound_severity per crew member → Garage applies wound-clear rules on reserve tick |
| **Upgrades & Synergies** | Supply costs for Slot 1/2/3 are defined here; fire burn-out destroys Slot 2+ | Garage spends supply and triggers slot-unlock; Upgrades system owns slot contents |
| **Campaign Operations** | Garage size expansion gates are campaign branch events; campaign end reads garage state for final statistics | Campaign sends expand_garage event → Garage increments max_size; Garage reports final tank roster to Campaign for statistics screen |
| **Turn Structure** | Retreat preserves active tanks and forfeits capture rights with one exception: a disabled enemy tank (HP = 0) in the retreating player's own deployment zone at retreat resolution may still be captured | Turn Structure signals battle_end_type and retreat_zone_disabled_enemies list → Garage uses these to enable, block, or partially enable the capture phase |

---

## Formulas

### Supply Income Sum

Calculated at battle end on victory only.

```
supply_earned = base_victory
              + bonus_capture_all_points
              + bonus_no_tanks_destroyed
              + bonus_win_in_4_turns
              + bonus_trophy_scrapped
```

| Variable | Type | Value | Condition |
|----------|------|-------|-----------|
| base_victory | int | 3 | Battle outcome = victory |
| bonus_capture_all_points | int | 0 or 1 | All map control points held at battle end |
| bonus_no_tanks_destroyed | int | 0 or 2 | Zero friendly tanks entered the **Destroyed** state during the entire battle. Read the state, **not** `hp_current == 0`: an overkilled, detonated or terrain-killed tank skips Disabled entirely and sets `hp_current = −1` (`combat-system.md` §4.3), so an HP-equality test would pay this bonus after a total wipe. A friendly tank that was merely **Disabled** and auto-evacuated (rule 27) does **not** break the bonus — it was not lost. |
| bonus_win_in_4_turns | int | 0 or 1 | Battle resolved in ≤ 4 turns |
| bonus_trophy_scrapped | int | 0 or 1 | Player scrapped at least one captured trophy rather than keeping it |

**Expected output range**: 0 (defeat/retreat) to 7 (victory + all four bonuses)

**Sink/faucet note**: Maximum single-battle income is 7. Minimum repair cost for a single heavily damaged tank (e.g., 8 HP missing, burned 2+ turns) is 10 supply (8 HP × 1 + fire surcharge 2). This ensures that catastrophic battles cannot be fully recovered from in a single income cycle — the cap enforces consequence.

---

### Supply Cap Clamp

Applied after every supply transaction (income or cost).

```
supply_current = clamp(supply_current + delta, 0, SUPPLY_CAP)
```

| Variable | Type | Value | Description |
|----------|------|-------|-------------|
| supply_current | int | 0–15 | Player's current supply before transaction |
| delta | int | any integer | Positive = income; negative = cost |
| SUPPLY_CAP | int | 15 | Hard maximum; cannot be exceeded by any means |

**Expected output range**: 0 to 15.

**Anti-grind enforcement**: Supply cannot accumulate beyond 15. Income above the cap is lost. This makes grinding — repeatedly playing easy battles to stockpile resources — pointless: the ceiling prevents any buffer from forming.

---

### Repair Cost

Calculated per repair action on a single tank.

```
repair_cost = (hp_missing * hp_repair_cost_per_hp) + fire_surcharge_flat
            # + track_repair_cost + gun_repair_cost  ← DEAD (see NOTE): no repairable status exists
```

Where:

```
fire_surcharge_flat = 0   if fire_turns = 0
fire_surcharge_flat = 1   if fire_turns = 1
fire_surcharge_flat = 2   if fire_turns >= 2
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| hp_missing | int | 0 to base_hp | Combat output | HP below maximum at repair time |
| hp_repair_cost_per_hp | int | 1 | Constant | Supply cost per HP repaired (always 1) |
| fire_turns | int | 0, 1, ≥2 | Combat output | How many turns the tank burned |
| fire_surcharge_flat | int | 0, 1, or 2 | Derived | Flat one-time surcharge if tank burned; not multiplied by HP |
| ~~track_repair_cost~~ | ~~int~~ | ~~0 or 2~~ | — | **DEAD** (see NOTE): Track Damaged is transient, not repairable |
| ~~gun_repair_cost~~ | ~~int~~ | ~~0 or 2~~ | — | **DEAD** (see NOTE): Gun Damaged removed |

**Expected output range**: 0 (undamaged, unburned tank) to base_hp + 2 (fully depleted HP, burned 2+ turns).

**Worked example**: Tank with 8 HP missing, burned 2+ turns: (8 × 1) + 2 = 10 supply.

**Note**: HP repair (and its fire surcharge) is currently the only repair action in this formula. Status repairs are dead pending the repair-economy rework (see NOTE under Supply Economy — Costs).

---

### Reserve Heal Tick

Applied to each tank in reserve at the start of each battle it skips.

```
hp_after_reserve = min(hp_current + RESERVE_HEAL_PER_CYCLE, base_hp)
```

| Variable | Type | Value | Description |
|----------|------|-------|-------------|
| hp_current | int | 0 to base_hp | Tank's HP when reserve tick applies |
| RESERVE_HEAL_PER_CYCLE | int | 2 | Free HP restored per skipped battle |
| base_hp | int | class-defined | Maximum HP for this tank class |

**Expected output range**: 0 to base_hp (capped at maximum).

**Crew wound clearing schedule**: Light wound clears after 1 reserve cycle. Heavy wound clears after 2 consecutive reserve cycles. Crew wound state is tracked independently by the Crew System; reserve clearing is triggered by this system.

---

### Capture Slot Availability

```
captures_available = max(0, GARAGE_MAX_SIZE - garage_active_count)
```

| Variable | Type | Range | Description |
|----------|------|-------|-------------|
| GARAGE_MAX_SIZE | int | 3–5 | Current garage capacity (branch-expanded) |
| garage_active_count | int | 0–5 | Number of tanks in garage at battle end, before captures |
| captures_available | int | 0–2 | Maximum captures that can be taken this battle |

**Note**: If garage_active_count equals GARAGE_MAX_SIZE, captures_available = 0 and the player may only scrap eligible enemy tanks.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| **Running short — 1 tank lost from a squad of 3** | Player enters next battle with 2 deployed tanks; 1 slot empty. Trophy next battle fully restores if successful. Reserve healing applies to surviving tanks. | Deliberate punishment for attrition; recoverable in one battle with good play |
| **Running short — 2 tanks lost from a squad of 3** | Player enters next battle with 1 deployed tank. Very hard. Trophy is the only free restoration path (no supply cost). | Extreme pressure scenario; trophy capture is the only way to avoid supply drain |
| **All tanks lost — Game Over** | Campaign ends immediately. All unlock progress (presets, campaign branches unlocked) is retained. Loss is permanent for that campaign run. | Total loss is a real outcome; progress is preserved to encourage new runs |
| **Capture attempt when garage is full** | Capture UI does not offer capture option for eligible enemy tanks; only scrap is available. Player cannot exceed GARAGE_MAX_SIZE. | Hard cap enforced at UI layer; no exceptions |
| **Disabled enemy trophy destroyed by adjacent Ammo Detonation splash before battle end** | Only enemy tanks at HP = 0 (Disabled) at battle end are capturable (Rule 24). A Disabled enemy that a later splash transitions to Destroyed (HP = −1, `combat-system.md` §3.9) is simply no longer in the capturable set — no special-casing, no error. It never entered the garage, so it does **not** appear in the player Loss Log and does **not** trigger the Slot 2+ Safety Net. | The trophy set is computed from surviving Disabled enemies at battle end; a trophy that evaporates mid-battle just isn't in it. `captures_available` (Rule 27) is unaffected — it counts free garage slots, not candidates. |
| **Safety Net scope — whose losses count** | The Slot 2+ Safety Net (Rule 28) fires only when the **player's own** tank is lost (destroyed, burned out, or otherwise removed from the player's garage). Enemy tanks — including a would-be trophy destroyed before capture — never trigger it; they were never in the player's garage. | Prevents an enemy loss from granting the player a free Slot 1. |
| **Lost a tank with Slot 2+ upgrade** | Next tank to enter the garage (by any route) receives Slot 1 unlocked for free. This fires once and does not stack with additional losses. | Prevents the player from being locked out of upgrade progression after a high-value loss |
| **Repair-after-fire on Slot 2+ tank burned 2+ turns** | Slot 2 and Slot 3 upgrades are destroyed permanently before repair cost is calculated. Repair cost still includes the flat +2 surcharge. | Fire is a hard punisher for extended burning; upgrade loss cannot be avoided by timing the repair |
| **Supply income would exceed cap of 15** | Excess income is discarded; supply is set to 15. No carryover or banking mechanic exists. | Core anti-grind constraint; cannot be circumvented through any bonus stacking |
| **Trophy tank captured at HP 0 — can it deploy immediately?** | No. Trophy enters garage at HP 0 and requires supply repair before deployment, unless the safety-net Slot 1 free unlock applies. Crew must also be assigned. | Trophy is a windfall but never free — it still consumes supply or at minimum requires crew assignment time |
| **Retreat — can trophies be taken?** | Generally no — retreat forfeits all capture rights. Exception: a disabled enemy tank (HP = 0) already inside the retreating player's own deployment zone at the moment retreat resolves may still be captured. All other enemy tanks cannot be captured on retreat. Retreating friendly tanks return to the garage intact. | The exception is intentional (see turn-structure.md); it does not reopen the farm-by-retreat exploit because the enemy tank must be disabled and pre-positioned in the player's own zone before retreat is called. |
| **Reserve tank at exactly 0 HP (evacuated, not repaired)** | Reserve heal still ticks (+2 HP per cycle). If base HP is 6, after 1 cycle the tank has 2 HP. It remains undeployable only if the player chooses to deploy it; no system blocks deployment at low HP. | Evacuation + reserve is a zero-supply path to partial recovery; the player trades time for supply |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| Combat System | This depends on Combat | Needs HP remaining, fire_turns, overkill flag, and status damage flags at battle end to calculate repair costs and capture eligibility |
| Tank Classes | This depends on Tank Classes | Needs base_hp per class as the healing cap and repair denominator |
| Crew System | This depends on Crew System | Triggers wound-clear events on reserve cycles; needs wound_severity to determine 1-cycle vs 2-cycle clear |
| Upgrades & Synergies | Bidirectional | This spends supply to unlock upgrade slots; Upgrades owns slot contents; this destroys Slot 2+ on 2+ turn burn |
| Campaign Operations | Campaign depends on this | Campaign triggers garage expansion events; reads garage roster for final statistics and loss log display |
| Turn Structure | This depends on Turn Structure | Reads battle_end_type (victory / defeat / retreat) to determine whether capture phase is available and whether income is awarded |

---

## Tuning Knobs

### Supply Faucet Knobs

| Parameter | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|-------------------|-------------------|
| SUPPLY_CAP | 15 | 10–20 | More buffer; reduces pressure between difficult missions; risks enabling grind if too high | Less buffer; punishes consecutive battles more harshly; risks unwinnable states |
| base_victory_income | 3 | 2–5 | Faster repair cadence; reduces strategic tension | Slower repair; increases risk of resource starvation |
| bonus_no_tanks_destroyed | 2 | 1–3 | Strongly rewards loss-free play; widens gap between skilled and struggling players | Lower incentive for preservation; players take more risks |
| bonus_capture_all_points | 1 | 1–2 | Minor; rewards objective focus | Below 1 makes the bonus feel insignificant |
| bonus_win_in_4_turns | 1 | 1–2 | Encourages aggressive, fast play | Below 1 removes incentive for speed |
| bonus_trophy_scrapped | 1 | 1–2 | Rewards scrap-over-capture decision; useful when garage is full | Removing it makes a full garage a purely negative state |

**Faucet ceiling analysis**: A player who wins every battle with all bonuses earns 7 supply/battle. Supply cap is 15. After a 0-supply start, cap is reached in ~3 battles. This means the cap is always reachable before a campaign ends and the constraint is active throughout, not just early-game.

### Supply Sink Knobs

| Parameter | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|-------------------|-------------------|
| hp_repair_cost | 1 per HP | 1–2 | Heavier supply drain for damaged tanks; emphasises reserve rotation | Below 1 makes supply repair near-free; removes faucet tension |
| ~~track_repair_cost~~ | ~~2~~ | — | **DEAD** (see NOTE): Track Damaged is transient, not repairable — pending repair-economy rework | — |
| ~~gun_repair_cost~~ | ~~2~~ | — | **DEAD** (see NOTE): Gun Damaged removed — pending repair-economy rework | — |
| ammo_restock_cost | 1 per 2 rounds | 1 per 1–3 rounds | Denominator decrease = more expensive per shot | Denominator increase = ammo nearly free |
| upgrade_slot1_cost | 3 | 2–4 | Slows early upgrade access | Too low makes Slot 1 trivial; removes pacing gate |
| upgrade_slot2_cost | 4 | 3–6 | Mid-tier upgrade pressure | Below 3 collapses the cost gap between tiers |
| upgrade_slot3_cost | 6 | 5–8 | Signature upgrades remain rare and meaningful | Below 5 risks Slot 3 becoming routine |
| tank_replace_same_class | 4 | 3–6 | Higher replacement cost increases emotional weight of losses | Below 3 makes losses trivially recoverable |
| tank_class_change | 6 | 5–8 | Once-per-campaign gate; higher cost = more commitment to original composition | Below 5 risks feeling like a free undo |
| extra_tank_purchase | 8 | 6–10 | Garage expansion is a major spend; high cost ensures it is a considered choice | Below 6 makes expansion routine; removes Op 2 Branch B tension |
| fire_surcharge_1turn | +1 flat | 0–2 | Flat one-time surcharge for single-turn fire | 0 removes fire as an economic punisher |
| fire_surcharge_2plus_turns | +2 flat | 1–3 | Flat one-time severe surcharge; paired with Slot 2+ destruction | Below 1 weakens fire as a threat type |

### Reserve Healing Knobs

| Parameter | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|-------------------|-------------------|
| RESERVE_HEAL_PER_CYCLE | 2 HP | 1–3 | Faster zero-cost recovery; reduces supply pressure; may reduce rotation incentive | Slower free heal; increases reliance on supply repair |
| light_wound_clear_cycles | 1 | 1–2 | No effect at 1; increasing delays recovery | Below 1 is instantaneous — removes crew wound as a factor |
| heavy_wound_clear_cycles | 2 | 2–3 | Longer recovery for heavy wounds; increases crew management pressure | Below 2 collapses the wound tier distinction |

**Sink/faucet balance summary**: At the designed values, a player who wins every battle and sustains moderate damage will have approximately 6–8 supply available before each mission after routine repairs. This is enough for incremental upgrades or one emergency replacement — but not both. The gap between income ceiling (7/battle) and major upgrade chains (3+4+6 = 13 for full Slot 1/2/3 on one tank) ensures that upgrade investment requires consecutive strong performances, not a single good battle.

---

## Acceptance Criteria

### Economy Integrity
- [ ] Supply never exceeds 15 by any combination of income bonuses
- [ ] Supply never goes below 0 (all costs are blocked if supply is insufficient; no negative supply state)
- [ ] Defeat and retreat yield exactly 0 supply income
- [ ] All five income sources are calculated correctly and independently at battle end
- [ ] Bonus conditions do not double-count (e.g., scrapping two trophies still yields only +1 bonus)

### Garage Pool
- [ ] Exactly 3 tanks are deployed per battle; any fewer means an empty slot is reported to the UI as a disadvantage state
- [ ] Garage hard cap of 5 is enforced; no capture or purchase can add a 6th tank
- [ ] Garage starts at 3 tanks in Campaign 1 with the Classic (Light + Medium + Heavy) composition
- [ ] Op 2 Branch A adds the 4th tank; Branch B adds +3 supply with no tank added (canonical value per `design/gdd/campaign-operations.md`)

### Reserve Healing
- [ ] A tank that skips 1 battle gains exactly +2 HP, capped at base HP
- [ ] A tank that skips 2 consecutive battles gains exactly +4 HP total, capped at base HP
- [ ] Light crew wounds clear after 1 reserve cycle; heavy crew wounds clear after 2 consecutive reserve cycles
- [ ] Supply repair does not clear crew wounds under any circumstance

### Trophy Capture
- [ ] Capture phase is unavailable on defeat; on retreat it is unavailable EXCEPT for enemy tanks at HP = 0 that are located inside the retreating player's own deployment zone at the moment retreat resolves (see turn-structure.md)
- [ ] Capture count is limited to free garage slots; the UI does not offer captures beyond this limit
- [ ] Trophy enters garage at HP 0, with Slot 1 preserved and Slot 2+ removed
- [ ] Scrapping a trophy (not keeping it) adds exactly +1 supply before the cap clamp is applied

### Repair-After-Fire
- [ ] A tank burned for exactly 1 turn incurs a flat +1 supply surcharge on repair (not per HP); no upgrade loss
- [ ] A tank burned for 2+ turns incurs a flat +2 supply surcharge on repair (not per HP) AND loses all Slot 2 and Slot 3 upgrades before repair is processed
- [ ] Upgrade loss from 2+ turn burn triggers the Slot 2+ safety net for the next tank

### Safety Net
- [ ] When a tank with Slot 2+ exits the garage (by destruction, burn-out, or any cause), the next tank to enter by any means receives Slot 1 unlocked for free
- [ ] The safety net fires at most once per loss event and does not stack with simultaneous losses

### Loss Log
- [ ] Every permanently destroyed tank generates a loss log entry with all required fields
- [ ] Loss log entries persist across campaigns
- [ ] Loss log has no effect on any gameplay calculation

### Game Over
- [ ] Game Over triggers when garage_active_count reaches 0 (all tanks destroyed in the same battle)
- [ ] On Game Over, unlock progress (presets, branch choices) is preserved for future runs
- [ ] No mid-battle save-scumming path allows recovery from a total wipe that the game has already registered

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Overkill kills are not capturable | `design/gdd/combat-system.md` | Overkill flag — determines capture eligibility of enemy tanks | Rule dependency |
| Retreat forfeits capture rights | `design/gdd/turn-structure.md` | Battle end type (victory / defeat / retreat) state | State trigger |
| Base HP per tank class | `design/gdd/tank-classes.md` | base_hp value per class — sets repair denominator and reserve heal cap | Data dependency |
| Crew wound severity and clearing | `design/gdd/crew-system.md` | wound_severity classification (light/heavy) and clear trigger | Rule dependency |
| Upgrade slot contents and effects | `design/gdd/upgrades-synergies.md` | Slot 1 / Slot 2 / Slot 3 upgrade definitions — fire burn-out destroys Slot 2+ | Ownership handoff |
| Garage expansion events | `design/gdd/campaign-operations.md` | Op 2 and Op 3 branch choices that expand garage size | State trigger |
| Starting composition presets | `design/gdd/campaign-operations.md` | Named presets: Classic, Wedge, Armor, Ghost, Asymmetry, Custom | Data dependency |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does the +3 supply from Op 2 Branch B apply the cap clamp immediately, or is it an exception that can push supply above 15? | economy-designer | Before Vertical Slice implementation | Currently assumed: cap clamp applies; excess is lost |
| Should the loss log be accessible during an active campaign (e.g., in the garage UI) or only visible on the campaign end screen? | game-designer | Before UI implementation | Not resolved |
| Is the "once per campaign" class change tracked per individual tank or per garage as a whole? | game-designer | Before Vertical Slice implementation | Not resolved |
