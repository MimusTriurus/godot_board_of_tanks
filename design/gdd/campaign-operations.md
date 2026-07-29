# Campaign & Operations

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-05-30
> **Last Verified**: 2026-05-30
> **Implements Pillar**: Anti-Grind

## Summary

Campaign Operations is the meta-layer that structures Iron Hex's 14–15 battles into a coherent 2.5–4 hour narrative arc across five themed operations. Each operation presents a mandatory opening battle, a branched second battle (Risk vs. Safe), and a climactic final battle. The system rewards meaningful decisions — which path to risk, which crew to field, how to spend scarce supply — rather than repetitive grinding, and resolves in a single sitting.

> **Quick reference** — Layer: `Feature` · Priority: `Vertical Slice` · Key deps: `Garage & Supply, AI System`

---

## Overview

A campaign consists of five operations, each built around a distinct terrain theme and escalating AI difficulty. Operations 1 through 4 follow a three-battle arc: Battle 1 (mandatory, introduces the operation's mechanics), Battle 2 (a branch choice between a harder Risk path and an easier Safe path), and Battle 3 (the final battle, always the toughest engagement in the operation). Operation 5 has no branch; it is a single climactic engagement against the enemy command HQ. Between every battle a short inter-battle flow guides the player through outcome review, optional trophy capture, mission selection, squad formation, and preparation — auto-skipping any step where no action is possible. The campaign ends either in victory (Operation 5 complete) or Game Over (garage fully depleted). All unlocks — squad presets, campaign modifiers, Veteran difficulty — persist across runs, so each new campaign is a different experience rather than an easier one.

---

## Player Fantasy

The player should feel like a grizzled tank commander making consequential decisions under scarcity. Every supply point spent on repairs is one fewer for ammunition; every trophy tank recovered could save a crew's life in Operation 4; every branch choice carries genuine weight because the Risk path's unique rewards are sometimes irreplaceable. Victory should feel earned — not through grinding for power, but through reading the enemy, managing losses, and making the right call at the right moment.

The primary MDA aesthetic is **Challenge** (testing strategic skill against mounting pressure) layered with **Narrative** (the surviving crew roster tells a personal story that is different every run). Secondary aesthetics are **Discovery** (unlockables expand the option space rather than power, rewarding curiosity across runs) and **Expression** (squad composition, modifier selection, and branch choices compose a playstyle signature).

---

## Detailed Design

### Core Rules

#### 5-Operation Structure

1. The campaign always consists of exactly 5 operations played in sequence.
2. Each operation has a designated theme that determines the map pool, terrain modifiers, and enemy doctrine.
3. The garage grows as the campaign progresses: starts at 3 slots, gains a fourth slot as a potential reward in Operation 2 Path A, and a fifth slot as a potential reward in Operation 3 Path A. Players who take the Safe path in both operations remain at 3 slots for the entire campaign.
4. AI difficulty escalates per the operation schedule; it cannot be reduced by player action.

| Op | Name | Theme | Garage Slots | Branch A (Risk) | Branch B (Safe) | Final Battle Reward |
|----|------|-------|-------------|-----------------|-----------------|---------------------|
| 1 | Breakthrough | Open field | 3 | +5 supply, Slot 1 unlocked | +3 supply, Slot 1 unlocked | +6 supply, narrative card |
| 2 | City | Ruins | 3 → 4 (Path A) | +5 supply, 4th tank acquired | +3 supply only | +6 supply, narrative card |
| 3 | Crossing | River + dam | 4 → 5 (Path A) | +5 supply, 5th tank, dam mechanic | +3 supply only | +6 supply, narrative card |
| 4 | Encirclement | Mixed terrain | 4–5 | +5 supply, crew skill promotion | +3 supply, crew skill promotion | +6 supply, narrative card |
| 5 | Final | Command HQ | as-is at Op 5 start | — | — | Narrative ending, adaptive victory screen |

**Notes on the table:**
- "Slot 1 unlocked" in Op 1 means the upgrade slot on player tanks is made available for the first time; both paths grant this.
- The 4th tank (Op 2 Path A) and 5th tank (Op 3 Path A) are permanently lost if the player chooses the Safe path in those operations; there is no way to acquire them later.
- Op 4 crew skill promotions occur on both paths, differentiating by supply income rather than unlock type.
- Op 5 has no branch; the player commits to the final battle directly from Step 4 (Squad Formation).

#### Difficulty Escalation

AI difficulty escalates by operation and battle position within each operation:

| Operation | Battle 1 | Battle 2 (Branch) | Battle 3 (Final) |
|-----------|----------|-------------------|------------------|
| Op 1 | Recruit | Path A: Recruit+1 / Path B: Recruit | Recruit+ |
| Op 2 | Recruit→Commander | Path A: Commander / Path B: Recruit→Commander | Commander |
| Op 3 | Commander | Path A: Commander+ / Path B: Commander | Commander |
| Op 4 | Commander→Veteran | Path A: Veteran / Path B: Commander→Veteran | Veteran |
| Op 5 | Veteran (adaptive) | — | Veteran (adaptive) |

"Adaptive" in Op 5 means the AI reads the player's surviving squad composition and adjusts tactics accordingly; it does not change the AI difficulty tier, only the AI personality selection (see AI System).

#### Branch Mechanics

The branch choice is presented at Mission Selection (Step 3 of the inter-battle flow). Both options are shown simultaneously with intel: map preview, estimated enemy strength, and listed rewards. The player clicks one option to lock in. The choice is irrevocable once confirmed.

| Parameter | Path 2A — Risk | Path 2B — Safe |
|-----------|----------------|----------------|
| Difficulty | +1 tier above Battle 1 | Same tier as Battle 1 |
| Map | New, unfamiliar map | Same map layout as Battle 1 |
| Supply reward on victory | +5 | +3 |
| Unique bonus reward | Tank / crew skill / upgrade slot (varies by operation) | Supply only |
| AI personality pool | Harder personality set | Same as Battle 1 |

The +2 supply difference between paths (5 vs. 3) compounds across multiple operations if the player consistently takes Path A, creating a meaningful resource advantage that partially compensates for higher losses.

#### Final Battle Rules

Every Operation 1–4 concludes with a final battle. Rules that always apply:

1. AI difficulty is Commander or above — always at least one tier above the operation's Battle 1 difficulty.
2. The map is unique to this operation's final battle. It does not appear in any other context.
3. All enemy tanks arrive with Slot 1 upgrades equipped.
4. One randomly selected enemy tank has a random Slot 2 upgrade in addition to Slot 1.
5. The engagement mode is the hardest mode available for that operation (see Turn Structure GDD for mode definitions).
6. Victory reward is always +6 supply plus a narrative card plus the unlock of the next upgrade slot tier for player tanks.

Operation 5's final battle has one additional rule: one enemy tank carries a Slot 3 (Signature) upgrade on Veteran difficulty (see Veteran Difficulty section). On standard difficulty, Op 5 enemy tanks follow the same Slot 1 / random Slot 2 rules as operations 1–4.

#### Mission Flow

The inter-battle flow executes in strict order after every battle, including the final battle of each operation. Steps auto-skip when their condition is met. Each step is described precisely below:

| Step | Screen Name | Player Actions | Auto-Skips When | Locked-In? |
|------|-------------|---------------|-----------------|-----------|
| 1 | Battle Outcome | View result, supply gained, crew wound notifications | Never — always shown | No decisions to lock |
| 2 | Field Trophies | Capture or destroy HP=0 enemy tanks to acquire them or gain supply bonus | No HP=0 enemies exist, OR garage is full | Capture is irrevocable; destruction cannot be undone |
| 3 | Mission Selection | Choose between two mission options with intel display | Never — always shown (Op 5 final battle: skip after victory, show ending) | Choice locks on click |
| 4 | Squad Formation | Select 3 tanks from garage, assign crew to tank seats | Garage contains exactly 3 tanks | Formation draft until player clicks "Next" |
| 5 | Preparation | Spend supply on repairs, ammo reload, upgrade installation | Never — always shown | Each action irrevocable when confirmed; all actions irrevocable when "To Battle" is pressed |

**Point of no return**: Pressing "To Battle" in Step 5 commits the player's formation and consumables for the next battle. State is saved at this point and at the end of every step. If the player quits during the flow, the game resumes from the last completed step.

**Back-step policy**: Limited back-step is permitted. The player may return to the previous step provided no irreversible action has been taken in the current step. Once a capture (Step 2), branch selection (Step 3), or any supply expenditure (Step 5) is confirmed, back-stepping past that point is disabled.

**Step 3 behavior on Op 5 final battle approach**: After Op 4's final battle, Step 3 shows the single Op 5 mission (no branch). After Op 5's final battle, the mission-complete screen goes directly to the Victory Screen, bypassing Steps 2–5.

#### Victory Screen

The Victory Screen is shown after Op 5's final battle if the garage is not empty. It consists of five scrollable blocks, displayed in order:

| Block | Name | Contents |
|-------|------|----------|
| 1 | Adaptive Narrative | A paragraph of text. Content shifts based on: crew losses suffered during the campaign, surviving crew ranks at campaign end, and the composition of the player's squad in the final battle. Names used are the actual crew names from the player's campaign. |
| 2 | Survivors | One tank card per surviving tank in the garage. Each card shows the tank's name, class, and crew roster. Empty crew seats are visually marked to indicate fallen crew. |
| 3 | Roll of Honor | One card per crew member killed during the campaign. Each card lists: rank at death, kill count, the operation and battle where they were lost, and cause of death (e.g., "Ammo Detonation, Op 3 Battle 2"). Replaced by a single line reading "No crew losses" if the campaign was clean. |
| 4 | Campaign Statistics | Battles played / won / lost / retreated; total enemies destroyed; total ricochets; total detonations; total pushes; named tanks present in the final battle; crew member ranks at campaign end. |
| 5 | Unlocks and Buttons | Lists all unlockables opened during this campaign run. Buttons: "New Campaign", "Skirmish", "Main Menu". |

#### Ratings

A rating is assigned at campaign completion and displayed on the Victory Screen:

| Rating | Stars | Condition |
|--------|-------|-----------|
| Guard | ★★★ | Zero crew losses AND all named tanks survived to the final battle |
| Commander | ★★☆ | Some crew losses occurred BUT all named tanks reached the final battle |
| Survival | ★☆☆ | Campaign won with heavy crew losses OR incomplete squad in the final battle |

"Named tanks" means tanks that were assigned a name at any point during the campaign. Trophy tanks that were never named do not count toward the Guard or Commander rating conditions.

#### Persistent Unlockables

Unlockables expand the option space for future campaigns. They do not increase starting power. A second campaign is different, not easier.

**Squad Presets** (determine the starting 3-tank composition for a new campaign):

| Preset Name | Composition | Unlock Condition |
|-------------|-------------|-----------------|
| Classic | Light + Medium + Heavy | Always available (Campaign 1 is locked to this preset) |
| Wedge | 2× Light + Medium | Complete Operation 2 (either path) |
| Armor | Medium + 2× Heavy | Complete Operation 3 (either path) |
| Ghost | 3× Light | Win any campaign (any rating) |
| Asymmetry | 2× Medium + Heavy | Win any campaign with Guard rating (★★★) |
| Custom | Any 3 classes | First campaign win (any rating) |

**Campaign Modifiers** — Optional constraints applied before starting a new campaign. A maximum of 3 modifiers may be active simultaneously. Modifiers are organized into three families:

*Restrictions:*
| Modifier | Rule | Unlock Condition |
|----------|------|-----------------|
| No Overkill | No killing shot may meet its target's class overkill threshold — every kill must be a Disabled (sub-threshold) result, never a Destroyed/Ammo-Detonation result. Enforced against the overkill rule (`combat-system.md` §3.3, registry `overkill_check`): excess damage must stay below the class threshold (Light 2 / Medium 3 / Heavy 4). | Win any campaign without any crew losses |
| Single Ammo Type | Only one ammo type (player's choice at campaign start) may be loaded into any tank for the entire campaign | Win a campaign using only one ammo type |
| No Reserve | All 3 deployed tanks must participate in every battle; no bench substitutions | Win a campaign without ever substituting a tank between battles |
| No Trophies | Trophy capture is disabled for the entire campaign | Complete any campaign without capturing any trophies |

*Pressure:*
| Modifier | Rule | Unlock Condition |
|----------|------|-----------------|
| Iron Limit | Supply cap reduced from 15 to 10 | Win a campaign at the supply cap at Op 5 start |
| Reinforced Enemy | Enemy tanks have Slot 1 upgrades from Battle 1 of Op 1 onward | Win a campaign on Veteran difficulty |
| Fog of War | Enemy positions are hidden beyond 3 hexes from any friendly tank | Complete a campaign without any crew losses on Commander difficulty or above |
| No Retreat | Retreat is disabled for the entire campaign | Win a campaign without retreating from any battle |
| Turn Timer | Each tank has 90 seconds to complete its turn; time expiry ends the turn immediately | Win a campaign on Veteran difficulty with Guard rating |

*Rule Changes:*
| Modifier | Rule | Unlock Condition |
|----------|------|-----------------|
| Trophies-Enemies | Captured trophy tanks may occasionally act against the player (sabotage event, one per campaign) | Capture 3 or more trophy tanks in a single campaign |
| Crew Permadeath | Crew wounds do not resolve between battles; a wounded crew member is permanently dead | Win a campaign with no garage losses |
| Random Upgrades | Upgrade choices are randomized; player cannot select which upgrade to install | Win a campaign using at least one upgrade on every tank |
| Armored Enemy | All enemy tanks receive +2 armor on all facing zones | Win a campaign on Veteran difficulty |

**Veteran Difficulty** — A separate ruleset unlocked by completing any campaign, win or Game Over. It is not a modifier and does not count toward the 3-modifier cap.

| Parameter | Standard | Veteran |
|-----------|----------|---------|
| Starting AI difficulty | Recruit (Op 1) | Commander (Op 1), Veteran from Op 3 |
| Enemy upgrades at start | None until Op 2+ | Slot 1 on all enemies from Battle 1 |
| Enemy upgrades mid-campaign | Slot 1 all / Slot 2 one (Op 3+) | Slot 1 all from start / Slot 2 some from Op 2 |
| Supply income (base victory) | +3 | +2 |
| Trophy tank upgrade | None | Trophy tanks arrive with a random Slot 1 |
| Op 5 final battle | Slot 1 all / Slot 2 one | Slot 1 all / Slot 2 some / Slot 3 (Signature) on one |
| Difficulty mechanism | Standard AI escalation | Smarter AI + supply scarcity; no stat inflation |

Veteran difficulty is harder through AI quality and resource pressure, not inflated numbers. Enemy HP, armor, and damage values are identical to standard.

#### Game Over

Game Over triggers when the garage is fully empty — all tanks have been Destroyed (HP = −1 or Ammo Detonation) with no survivors remaining. A dedicated Game Over screen is shown. It is not a failure screen; it is a campaign-end screen.

Game Over screen contents:
1. Brief statement that the campaign is complete.
2. All unlocks earned during this run (same logic as Victory Screen Block 5 — unlocks still apply).
3. Veteran difficulty unlock notification if this was the player's first run (win or loss).
4. Buttons: "New Campaign", "Skirmish", "Main Menu".

Unlocks persist across all runs. A player who reaches Game Over in Op 3 still unlocks anything they earned up to that point (e.g., Wedge preset from completing Op 2).

---

### States and Transitions

The campaign-level state machine governs flow from campaign start to end.

#### Operation-Level State Machine

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| `CAMPAIGN_START` | Player begins a new campaign | Immediately transitions to `INTER_BATTLE_FLOW` for Op 1 Battle 1 | Applies squad preset, initializes supply and garage |
| `INTER_BATTLE_FLOW` | Previous battle resolved (or campaign start) | Player presses "To Battle" in Step 5 | Executes Steps 1–5 in order, auto-skipping as applicable |
| `BATTLE` | Player presses "To Battle" | Battle resolves (Victory, Defeat, or Retreat) | Hands control to Turn Structure system; campaign system waits for resolution signal |
| `BRANCH_PENDING` | Op 1–4 Battle 1 completes | Player selects branch at Step 3 | Sub-state of `INTER_BATTLE_FLOW`; both options presented with intel |
| `OPERATION_END` | Op 1–4 Battle 3 completes | All inter-battle flow steps resolve | Awards final battle reward, increments operation counter |
| `CAMPAIGN_VICTORY` | Op 5 battle completes with garage not empty | Player selects any Victory Screen button | Displays Victory Screen, calculates rating, processes unlocks |
| `GAME_OVER` | Any battle resolves with garage empty | Player selects any Game Over screen button | Displays Game Over screen, processes unlocks |

#### Branch Selection Flow

```
Battle 1 completes
    → INTER_BATTLE_FLOW Step 1 (Battle Outcome)
    → INTER_BATTLE_FLOW Step 2 (Field Trophies, or auto-skip)
    → INTER_BATTLE_FLOW Step 3 (Mission Selection — both paths shown)
        → Player selects Path A → Branch flag = RISK locked
        → Player selects Path B → Branch flag = SAFE locked
    → INTER_BATTLE_FLOW Step 4 (Squad Formation)
    → INTER_BATTLE_FLOW Step 5 (Preparation)
    → BATTLE (Path A or Path B map loaded per branch flag)
```

#### Mission Flow Step State Machine

Each step within `INTER_BATTLE_FLOW` follows this pattern:

| State | Entry | Exit | Back-Step Permitted? |
|-------|-------|------|---------------------|
| `STEP_1_OUTCOME` | Flow begins | Player dismisses outcome screen | No (no decisions) |
| `STEP_2_TROPHIES` | Step 1 exits | Player confirms or auto-skips | No — once a capture or destruction is confirmed |
| `STEP_3_SELECTION` | Step 2 exits | Player clicks a mission option | No — once option is clicked |
| `STEP_4_FORMATION` | Step 3 exits | Player clicks "Next" | Yes — until "Next" is clicked |
| `STEP_5_PREPARATION` | Step 4 exits | Player clicks "To Battle" | Yes — until any supply expenditure is confirmed |

---

### Interactions with Other Systems

**Garage & Supply System**: The campaign system reads garage slot count and supply total. It writes supply increments (battle rewards, branch bonuses) and garage changes (trophy acquisition, tank addition from branch rewards) back to Garage & Supply. The campaign system does not own supply arithmetic — it passes reward values to Garage & Supply for execution.

**AI System**: The campaign system passes the current operation number, battle position (1/2/3), and branch selection (Risk/Safe/None) to the AI System before each battle loads. The AI System uses this to select an AI personality and difficulty tier from its per-operation pool. For Op 5 adaptive difficulty, the campaign system also passes the player's surviving squad composition.

**Crew System**: Crew rank-ups are processed by the Crew System between battles. The campaign system triggers the rank-up check event after Step 1 (Battle Outcome) resolves. **This is the sole activation point (ruling 2026-07-03, cross-review S4): even when a rank-unlock condition completes mid-battle (e.g., an Ace condition satisfiable within a single battle), the promotion and its skill/passive take effect only from the NEXT battle — never mid-battle or mid-round.** See `crew-system.md` Formulas → "Activation timing." The campaign system reads crew wound status from the Crew System for display in Step 1 and for rating calculation at campaign end.

**Upgrades & Synergies**: The campaign system gates upgrade slot availability by operation milestone. Slot 1 is gated behind Op 1 completion; subsequent slot tiers unlock with Final Battle rewards from Op 2–4. The campaign system writes the slot unlock event to Upgrades & Synergies; the Upgrades system manages what is equippable.

**Turn Structure**: The campaign system delegates all within-battle logic to Turn Structure. The only signals the campaign system receives from Turn Structure are: VICTORY, DEFEAT, or RETREAT. It does not read mid-battle state.

**Victory Screen / Narrative**: The campaign system assembles the narrative context block (crew losses, surviving roster, final composition) and passes it to the Victory Screen renderer. It does not own narrative text generation logic.

---

## Formulas

### Operation-to-Difficulty Mapping

The AI difficulty tier for each battle is determined by a lookup, not a formula. The lookup table is the authoritative source:

```
battle_difficulty = DIFFICULTY_TABLE[operation_index][battle_position][branch_flag]
```

| Variable | Type | Range | Source |
|----------|------|-------|--------|
| `operation_index` | int | 1–5 | Campaign state |
| `battle_position` | int | 1, 2, 3 | Current battle counter within operation |
| `branch_flag` | enum | RISK, SAFE, NONE | Player selection at Step 3; NONE for Battle 1 and Battle 3 |

The full lookup table is defined in `assets/data/campaign/difficulty-table.json`. No interpolation occurs between tiers — tier transitions are discrete.

### Branch Reward Values

```
supply_reward = BRANCH_SUPPLY[branch_flag]
```

| Variable | Type | Range | Source |
|----------|------|-------|--------|
| `branch_flag` | enum | RISK, SAFE | Player selection |
| `BRANCH_SUPPLY[RISK]` | int | 5 (tunable) | `assets/data/campaign/reward-table.json` |
| `BRANCH_SUPPLY[SAFE]` | int | 3 (tunable) | `assets/data/campaign/reward-table.json` |

**Expected output range**: 3 to 5 supply per branch battle victory.

The unique bonus reward (tank, crew skill, upgrade slot) for Path A is defined per operation in `assets/data/campaign/reward-table.json` as a typed reward object, not a supply value. It is awarded by the campaign system triggering the appropriate system event (garage add, crew skill apply, slot unlock).

### Final Battle Supply Reward

```
final_supply_reward = FINAL_BATTLE_SUPPLY  -- constant per operation
```

| Variable | Type | Value | Source |
|----------|------|-------|--------|
| `FINAL_BATTLE_SUPPLY` | int | 6 | `assets/data/campaign/reward-table.json` |

**Expected output range**: Always 6. No scaling.

### Campaign Rating Conditions

Rating is calculated once at campaign end from three boolean signals:

```
if (crew_losses == 0 AND all_named_tanks_survived):
    rating = GUARD       -- ★★★
elif (all_named_tanks_survived):
    rating = COMMANDER   -- ★★☆
else:
    rating = SURVIVAL    -- ★☆☆
```

| Variable | Type | Source |
|----------|------|--------|
| `crew_losses` | int | Crew System: total crew members killed across campaign |
| `all_named_tanks_survived` | bool | Garage state: all tanks with assigned names present at campaign end |

**Note**: `all_named_tanks_survived` evaluates to `true` if no tanks were ever named (edge case; see Edge Cases).

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Op 5 has no branch — Step 3 shows only one option | Step 3 shows a single mission card with no second option. The "Mission Selection" header is still displayed. No branch flag is set; Op 5 uses NONE throughout. | Op 5 is a linear climax; the single-option display communicates finality without breaking the flow UI. |
| Player quits during inter-battle flow | State is saved at the end of each completed step. On reload, flow resumes from the last completed step. If quit occurred mid-step before any irreversible action, the step restarts. | Ensures no progress loss and no way to exploit quit-reload to undo captures or supply spends already confirmed. |
| Game Over occurs after an unlock is earned in the same run | Unlocks are written to persistent storage at the moment they are earned, not at campaign end. Game Over screen displays them. They are available in the next campaign. | Prevents the frustrating outcome of earning an unlock and then losing it to a late-game wipe. |
| Player chooses Safe path in both Op 2 and Op 3 — garage never grows beyond 3 | Step 4 (Squad Formation) auto-skips because garage equals the 3-tank deployment requirement. The player deploys all 3 every battle. | Intentional tradeoff: safe path means no bench flexibility. Document this clearly in UI intel. |
| Player's second campaign with all unlocks available | Unlockables expand variety, not difficulty. A second campaign on standard difficulty with a Custom preset is not easier than the first — the same AI escalation, supply pressure, and tactical decisions apply. The difference is the starting composition. | Core to the Anti-Grind pillar. Progress is knowledge and options, not power. |
| Player reaches Op 5 with fewer than 3 tanks in the garage | Game Over is triggered before Op 5 begins. If the garage drops to 0 during Op 5's battle, normal Game Over rules apply. If the garage has 1 or 2 tanks at Op 5 start, the player proceeds but Step 4 auto-skips with the remaining tanks auto-deployed. | Allows underdog scenarios to reach the finale rather than ending on a technicality. |
| All named tanks are lost but player wins Op 5 | Rating is SURVIVAL (★☆☆). The Victory Screen Survivors block shows an empty tank section or only unnamed trophy tanks. The Adaptive Narrative reflects the loss of all original crew. | The rating system tracks named tanks specifically so anonymous trophy acquisitions do not trivially achieve Guard or Commander. |
| Player wins Op 5 with no named tanks ever assigned | `all_named_tanks_survived` evaluates to `true` by vacuous truth (no named tanks to lose). Rating defaults to GUARD if crew_losses == 0, else COMMANDER. | Edge case from never naming tanks. The player has technically met all stated conditions. This is an acceptable quirk and may be patched if it proves exploitable in playtesting. |
| Veteran difficulty + 3 active modifiers | Veteran difficulty is a separate ruleset and does not count toward the 3-modifier cap. A player may run Veteran + 3 modifiers simultaneously. | Veteran is a difficulty tier, not a restriction modifier. The cap applies only to the optional modifier system. |
| Trophy capture in Annihilation mode | **Step 2 runs normally.** The Annihilation win condition is `enemy_tanks_with_hp_gt_0 == 0` (`turn-structure.md`), and a Disabled tank sits at exactly `hp_current = 0` (`combat-system.md` §4.3), so it **satisfies** the condition while remaining capturable — Annihilation routinely ends with capturable enemies on the board. | Corrected 2026-07-29: the former auto-skip rested on a false premise ("all enemies are Destroyed, not Disabled") and silently discarded every trophy an Annihilation battle produced. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| Garage & Supply (`design/gdd/garage-supply.md`) | Bidirectional | Campaign reads garage size and supply total; writes supply increments, garage slot expansions, and trophy tank additions |
| AI System (`design/gdd/ai-system.md`) | Campaign depends on AI | Campaign passes operation index, battle position, and branch flag; AI System selects personality and difficulty tier |
| Crew System (`design/gdd/crew-system.md`) | Bidirectional | Campaign triggers post-battle rank-up check; reads crew wound count for rating and narrative; Crew System writes wound and death events that campaign monitors |
| Upgrades & Synergies (`design/gdd/upgrades-synergies.md`) | Campaign depends on Upgrades | Campaign writes slot unlock events gated on operation milestones; Upgrades system manages equippability |
| Turn Structure (`design/gdd/turn-structure.md`) | Campaign depends on Turn Structure | Campaign receives VICTORY / DEFEAT / RETREAT signal; all within-battle logic is owned by Turn Structure |
| Victory Screen / Narrative renderer | Campaign depends on renderer | Campaign assembles and passes the narrative context block (losses, survivors, statistics); renderer owns display and text generation |

---

## Tuning Knobs

| Parameter | Category | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|----------|--------------|------------|-------------------|-------------------|
| Battles per operation (Battle 1 + Branch + Final) | Gate | 3 | 2–4 | Longer operations, more supply income per operation cycle | Faster pacing, less time to recover losses within an operation |
| Branch supply reward — Path A (Risk) | Curve | +5 | +4 to +7 | Risk path becomes more supply-dominant; reduces pressure to manage Safe path math | Risk path less rewarding relative to effort; may discourage Risk selection |
| Branch supply reward — Path B (Safe) | Curve | +3 | +2 to +4 | Safe path approaches Risk supply reward; reduces meaningful differentiation | Safe path more punishing; pushes all players toward Risk regardless of skill |
| Supply differential (Path A minus Path B) | Curve | +2 | +1 to +4 | Greater reward for risk-taking; amplifies snowball on victory or scarcity on loss | Smaller incentive to take Risk; both paths feel equivalent |
| Final battle supply reward | Curve | +6 | +4 to +8 | More recovery supply after hardest battle; reduces punishment for losses | Less recovery; Op N+1 starts with more pressure |
| AI difficulty escalation rate (ops per tier) | Gate | See difficulty table | Flatten or steepen per `difficulty-table.json` | Later operations feel easier; more room to recover | Earlier operations feel harder; less time to learn systems |
| Garage max slots (full unlock) | Gate | 5 (Path A both ops) | 3–5 | More bench options; reduces single-tank loss impact | Less squad flexibility; heavier loss impact per tank |
| Campaign modifier cap (max active simultaneously) | Gate | 3 | 1–5 | More extreme challenge combinations possible | Limits modifier stacking; simpler per-run identity |
| Veteran supply income (base victory) | Curve | +2 | +1 to +3 | Veteran feels less punishing economically | Veteran becomes more supply-starved; may cause deterministic loss spirals |
| Op 5 Veteran Slot 3 count (number of enemies with Signature upgrades) | Feel | 1 | 1–2 | Increases Op 5 threat ceiling | Reduces unique encounter feel; Slot 3 becomes less special |

---

## Acceptance Criteria

### Functional Criteria

- [ ] A campaign of exactly 5 operations completes in 14–15 total battles when the player wins all battles, takes all branches, and does not retreat.
- [ ] Operation 5 presents no branch at Step 3 — exactly one mission card is shown.
- [ ] Branch selection at Step 3 is irreversible: the back button does not allow re-selecting the other path after clicking.
- [ ] Path A in Op 2 adds a 4th tank slot to the garage; Path B does not. This is verifiable by inspecting garage state after Step 1 of the next flow.
- [ ] Path A in Op 3 adds a 5th tank slot to the garage; Path B does not.
- [ ] Field Trophies (Step 2) auto-skips when: (a) no HP=0 enemies exist, (b) the garage is full. Battle mode is **not** a skip condition — an Annihilation victory with Disabled enemies on the board still offers capture.
- [ ] Squad Formation (Step 4) auto-skips when the garage contains exactly 3 tanks.
- [ ] Pressing "To Battle" triggers a save before the battle scene loads. Reloading from this save begins the battle, not the preparation screen.
- [ ] Quitting mid-flow after a capture (Step 2) resumes at Step 3 with the capture preserved — it cannot be undone via quit-reload.
- [ ] Game Over triggers immediately when the last tank in the garage is Destroyed during a battle.
- [ ] All unlocks earned before Game Over persist to the next campaign and appear in the unlock browser.
- [ ] Veteran difficulty is available in the new campaign screen after any campaign completion, win or Game Over.
- [ ] Campaign rating is calculated correctly: Guard requires zero crew losses AND all named tanks surviving. One named tank lost = maximum Commander. Heavy losses = Survival.
- [ ] The difficulty escalation follows the table in `assets/data/campaign/difficulty-table.json` exactly — no hardcoded difficulty values in campaign logic.
- [ ] Supply rewards are read from `assets/data/campaign/reward-table.json` — no hardcoded reward values in campaign logic.

### Experiential Criteria

- [ ] **Playtest signal — Anti-Grind**: Playtesters describe the campaign as "tense" or "strategic" rather than "tedious" or "repetitive" when surveyed after a first run.
- [ ] **Playtest signal — Branch weight**: When asked post-session, at least 70% of playtesters recall their Op 2 and Op 3 branch choices and can articulate why they chose them. This indicates the choice felt meaningful rather than arbitrary.
- [ ] **Playtest signal — Victory Screen resonance**: At least 60% of playtesters who reach the Victory Screen spend more than 30 seconds on it without being prompted. The Roll of Honor and Adaptive Narrative blocks should generate dwell time organically.
- [ ] **Playtest signal — Loss acceptance**: Playtesters who reach Game Over in Op 3 or later do not report the experience as "unfair" — they identify a specific decision that contributed to the loss. This indicates the failure system is readable.
- [ ] **Playtest signal — Replayability**: Playtesters who complete one campaign voluntarily describe plans to try a different squad preset or branch path in a second run.
- [ ] **Pacing signal**: A first-time player completes a campaign (win or Game Over) in 2.5–4 hours on a standard first run without external guidance.

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Branch supply rewards feed garage supply pool | `design/gdd/garage-supply.md` | Supply total and supply cap (15 standard, 10 Iron Limit) | Data dependency |
| Garage slot expansion via Path A rewards | `design/gdd/garage-supply.md` | Garage slot count and tank acquisition events | State trigger |
| Trophy tank capture in Step 2 | `design/gdd/garage-supply.md` | Trophy capture rules and garage-full condition | Rule dependency |
| AI personality and difficulty tier per battle | `design/gdd/ai-system.md` | Per-operation personality pool and difficulty tier lookup | Data dependency |
| Crew wound status and rank-up trigger | `design/gdd/crew-system.md` | Wound resolution, rank-up event, crew death event | State trigger |
| Crew skill promotion reward (Op 4 both paths) | `design/gdd/crew-system.md` | Crew skill promotion mechanic | Ownership handoff |
| Upgrade slot unlock gated on operation milestones | `design/gdd/upgrades-synergies.md` | Slot tier availability and unlock event contract | State trigger |
| VICTORY / DEFEAT / RETREAT signals | `design/gdd/turn-structure.md` | Battle resolution signal and win condition definitions | State trigger |
| Annihilation mode (auto-skip Field Trophies) | `design/gdd/turn-structure.md` | Annihilation mode definition and win condition | Rule dependency |
| Overkill modifier references exact HP calculation | `design/gdd/combat-system.md` | Overkill threshold values per tank class | Rule dependency |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does Op 5 adaptive AI change the enemy roster composition (tank classes present) or only tactics/personality? | AI System lead | Before AI System GDD authoring | Pending |
| Should the "No Overkill" modifier unlock condition be "win without any crew losses" or something else? Source is ambiguous on exact unlock trigger. (Rule wording resolved 2026-07-03 per cross-review C3: now defined against the class overkill threshold, not "exactly 0 HP".) | Game Designer | Before Veteran/Modifier playtesting | Pending |
| Is the "vacuous truth" Guard rating for players who never name any tank an acceptable edge case, or should it be patched to require at least one named tank? | Game Designer | First playtest review | Pending |
