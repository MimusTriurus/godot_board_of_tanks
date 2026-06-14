# Turn Structure & Action Points

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-05-30
> **Last Verified**: 2026-05-30
> **Implements Pillar**: Readability

## Summary

Turn Structure defines how each round of Iron Hex resolves: tanks act once per round in initiative order, spending Action Points (AP) on movement, rotation, shooting, and special actions, then a Reaction Fire phase resolves ambush commits, followed by end-of-turn effects. The system creates tactical depth through AP economy — every action is a trade-off — and psychological pressure through hidden intentions rather than hidden positions.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Initiative, Combat`

---

## Overview

Each round of Iron Hex proceeds through five sequential phases. During Tank Turns (Phase 2), each tank acts once in initiative order, spending a class-determined AP budget on a small, legible set of actions: movement, rotation, shooting, pushing, and utility. A tank may end its turn early by entering Ambush mode, converting remaining AP into Reaction AP held in reserve. In the Reaction Fire phase (Phase 3), ambushing tanks fire if an enemy entered their designated fire axis during this round. End-of-turn effects then resolve (fire, smoke, objective checks), and a new round begins with AP and initiative restored. The design deliberately withholds enemy intent (remaining AP, loaded ammo, ambush status) while keeping all positions, classes, and HP visible, producing a poker-like inference layer on top of deterministic hex movement.

---

## Player Fantasy

The player should feel like a field commander making timed, committed decisions under fog of incomplete information. Every AP spent is a small bet: move one more hex and risk an exposed flank, or stop here and set an ambush you may never use. When an ambush fires at exactly the right moment it should feel like a read — a reward for anticipating enemy behavior. When a carefully loaded HEAT round fires at a light tank that wandered into axis, it should sting as a lesson in commitment cost. Turn limits transform the endgame into a ticking countdown that forces aggression and prevents analysis-paralysis. The dominant MDA aesthetics served are **Challenge** (tight AP trade-offs), **Fantasy** (commanding steel behemoths), and **Discovery** (learning opponent behavior through inference).

---

## Detailed Design

### Core Rules — The Five Round Phases

The following five phases resolve in strict sequential order. No phase begins until the previous phase is fully resolved.

**Phase 1 — Initiative Resolution**

1. Compute initiative order for all tanks on the board (see `design/gdd/initiative.md` for the full formula).
2. Produce an ordered list: the tank with the highest initiative value acts first.
3. The order is fixed for the entire round and does not change if a tank is destroyed mid-round.
4. Destroyed tanks are removed from the acting queue; their turn is skipped.

**Phase 2 — Tank Turns**

5. The first tank in the initiative order becomes the Active Tank.
6. The Active Tank has an AP budget determined by its class (Light: 3 AP, Medium: 2 AP with free ammo switch, Heavy: 2 AP, SPG: 2 AP — see `design/gdd/tank-classes.md` for authoritative class values).
7. The Active Tank may spend AP on any number of actions from the Action Cost Table (see below), in any order, until AP is exhausted or the player ends the turn.
8. Each action is resolved immediately and deterministically when declared — there is no queuing.
9. **Max Move cap.** A tank may not move more hexes in a single turn than its class Max Move value, regardless of available AP. AP is still spent for each hex moved; the cap limits total hexes moved, not AP expenditure. Class Max Move values (canonical source: `design/gdd/tank-classes.md` Rule 10a): Light 3, Medium 2, Heavy 1, SPG 2. If the tank has the Track Damaged status, its Max Move cap is reduced by 1 (minimum 0) — a Track Damaged Heavy cannot move at all. AP budget and Max Move cap are independent constraints; both apply simultaneously.
10. The Active Tank ends its turn in one of three ways (see States and Transitions).
11. The next tank in initiative order becomes the Active Tank. Repeat until all tanks have acted.

**Phase 3 — Reaction Fire Phase**

11. All tanks currently in Ambush state evaluate their trigger condition simultaneously.
12. If an enemy tank entered the ambushing tank's fire axis at any point during Phase 2 of this round, the ambushing tank may fire.
13. If multiple tanks are in Ambush state, they resolve in the following fixed order: Light → Medium → SPG → Heavy.
14. Within the same class, resolve in initiative order (lowest initiative acts first within class — earliest-set ambush has priority).
15. Each Reaction Fire shot is resolved using the same rules as a normal shot (see `design/gdd/combat-system.md`).
16. Turret rotation during Reaction Fire is free (the cost is bundled with the shot).
17. After Reaction Fire resolves, all Ambush state tanks return to Idle state regardless of whether they fired.

**Phase 4 — End-of-Turn Effects**

18. Fire effects tick: each tank on fire takes damage (value defined in combat-system.md).
19. Fire spread: roll D6 for each hex adjacent to a burning hex; on a result of [threshold TBD in combat-system.md], spread fire to that hex.
20. Decrement all smoke counters by 1; remove smoke tokens that reach 0.
21. Decrement all burning rubble counters by 1; convert burning rubble tokens at 0 to plain rubble.
22. Victory check: evaluate all active win conditions (see Win Conditions table below).
23. If a win condition is met, the battle ends before Phase 5.

**Phase 5 — New Round**

24. Increment the round counter by 1.
25. Check the hard turn limit for the active game mode; if round counter exceeds limit, resolve turn-limit loss (see Formulas).
26. Restore all surviving tanks to their full class AP budget.
27. Return to Phase 1 and recompute initiative order.

---

### Action Cost Table

| Action | AP Cost | Notes |
|--------|---------|-------|
| Move 1 hex | 1 | Hull auto-rotates to face the new hex; strafing is not possible |
| Rotate hull 60° | 1 | Changes armor exposure facing and fire axis |
| Rotate turret 60° (no shot) | 1 | Aim-only; changes fire axis without changing hull armor exposure |
| Rotate turret with shot | 0 | Aiming is bundled with the shot; only the shot's 1 AP is spent |
| Shoot | 1 | Ammo switch costs +1 AP additional (exception: Medium, free) |
| Ambush mode | 0 | Ends the active turn; converts remaining AP to Reaction AP |
| Push (frontal) | 1 | Requires weight class ≥ target +1; pushes adjacent target along view axis |
| Charge push | 2 | Move toward target + push; effective weight is treated as +1 for the push |
| Extinguish fire | 1 | Tank cannot move this turn (movement actions are blocked after use) |
| Enter shallow water / ford | 1–2 | Cost depends on terrain depth; immediately extinguishes any fire on the tank |
| Field repair (Medium only, upgrade required) | 2 | Restores +2 HP; tank cannot move this turn |

---

### Win Conditions

| Mode | Win Condition | Hard Turn Limit |
|------|--------------|----------------|
| King of the Hill | Hold the center hex for N consecutive turns | 8 rounds |
| Breakthrough | Move at least 1 tank past the enemy deployment line | 7 rounds |
| Supply Lines | Capture 3 of 5 capture points | 6 rounds |
| Annihilation | Destroy all enemy tanks | 8 rounds |

Hard turn limits create pressure and prevent stalling. When the turn limit is reached without a winner, the player who is behind on the win condition loses.

**"HELD" Definition (King of the Hill and Supply Lines):** A hex is HELD by a side only if an ACTIVE (HP > 0) friendly tank occupies it at the moment of the Phase 4 victory check. Disabled (HP = 0) and Destroyed tanks do NOT hold an objective — a tank that is disabled or destroyed (including by a fire tick) on a given turn breaks the hold, and the consecutive-hold counter resets. The hold counter increments only on turns where the victory check finds an Active friendly tank on the hex. The same Active-only rule applies to Supply Lines capture point ownership: a capture point is held only when an Active friendly tank occupies it at the Phase 4 victory check; a Disabled tank on a capture point does not retain or transfer ownership.

---

### States and Transitions

A tank's turn-level state tracks how it is participating in the current round.

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| Idle | Start of round (AP restored) | Tank begins its active turn | Waiting in initiative queue; not yet acted |
| Active | Tank's position reached in initiative order | Turn ends (any end-turn option) | Can spend AP on actions |
| Turn-Ended | Player spends remaining AP or explicitly ends turn | Start of next round | No further actions this round; Reaction Fire ineligible |
| Ambush | Player declares Ambush mode (0 AP cost) while Active | End of Phase 3 (always exits) | Remaining AP converted to Reaction AP; ineligible for Phase 2 actions; eligible for Phase 3 fire |
| Retreat-Pending | Player declares retreat (1 AP cost) | Battle ends one round later | Tank is marked; guaranteed garage return if HP > 0 |
| Disabled | HP reaches 0 at any point | Battle end or capture | Cannot act; recovered on retreat only if inside the player's own deployment zone at the moment retreat resolves, otherwise lost; capturable if inside owner's deployment zone |

**Turn-End Options (while Active):**

- **Spend remaining AP**: Spend AP on additional actions until exhausted, then state → Turn-Ended.
- **End turn early**: Declare end-of-turn voluntarily; remaining AP is lost; state → Turn-Ended.
- **Enter Ambush mode**: Declare ambush (0 AP cost); remaining AP converts to Reaction AP; state → Ambush.
- **Declare retreat (1 AP)**: Spends 1 AP; flags the battle for end-next-round resolution; state → Retreat-Pending, then → Turn-Ended.

**Ambush State Detail:**

- Ammo type is locked at the moment ambush is declared. It cannot be changed during the Reaction Fire phase.
- Reaction AP equals the AP remaining when ambush was declared (minimum 0).
- Reaction AP is not a separate pool that costs more; it is a rename of unspent AP that can only be spent via Reaction Fire.
- If no enemy enters the fire axis during Phase 2, all Reaction AP is wasted and the state exits at end of Phase 3.
- **Initiative cross-reference**: A tank in Ambush state at the start of the following round's Phase 1 recalculation receives +2 to its initiative score for that round (consumed by `design/gdd/initiative.md` — see its `ambush` modifier). This modifier is declared here as the owning state; initiative.md is the consumer.

**Tactician Ability (Commander Veteran — see crew-system.md):** Once per battle, the Tactician's controller may move ONE allied tank that has NOT yet acted this round to act immediately after the Tactician's tank. This is an EARLY activation, NOT an additional activation — the moved ally still acts only once this round. Constraints: (1) Tactician CANNOT target an ally that has already acted this round. (2) Tactician CANNOT target a tank that has entered Ambush mode (an ambushing tank has already ended its turn). (3) The moved ally is removed from its later queue position and inserted immediately after the current (Tactician's) tank in the initiative order for this round.

> [OPEN QUESTION — confirm early-not-additional interpretation; alternative interpretations (e.g., +1 activation per battle) would significantly change balance. Owner: game-designer.]

---

### Interactions with Other Systems

| System | Interaction |
|--------|-------------|
| Initiative (`design/gdd/initiative.md`) | Provides the ordered tank list consumed by Phase 1. Turn Structure reads the list and does not reorder it. |
| Combat System (`design/gdd/combat-system.md`) | Shot resolution (Shoot action and Reaction Fire) delegates to Combat. Turn Structure passes: shooter, target, ammo type, turret facing. Combat returns: hit/miss, damage dealt, status effects applied. End-of-turn fire and spread are defined in Combat and triggered by Turn Structure in Phase 4. |
| Tank Classes (`design/gdd/tank-classes.md`) | Defines per-class AP budget, weight class, and class-specific action availability (Medium free ammo switch, Medium field repair upgrade). Turn Structure reads class data at round start. |
| AI System (`design/gdd/ai-system.md`) | AI opponents execute turns under the identical Phase 2 rules. AP budget, action costs, and ambush commitment are not special-cased for AI. Fog-of-war restrictions (hidden ammo, hidden Reaction AP) apply equally. |
| Garage & Supply (`design/gdd/garage-supply.md`) | Retreat and Disabled outcomes (trophy rights, deployment-zone-based recovery) feed into the post-battle garage phase. Turn Structure flags Retreat-Pending and Disabled states; Garage resolves the economic consequences. |

---

## Formulas

### AP Accounting

```
ap_remaining = ap_budget - sum(ap_cost_of_each_action_taken)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| ap_budget | int | 2–3 | tank-classes.md | Class AP budget restored at Phase 5 |
| ap_cost_of_each_action_taken | int | 0–2 per action | Action Cost Table | Cumulative cost of all actions taken this turn |
| ap_remaining | int | 0–3 | calculated | AP available for further actions; cannot go negative |

**Constraint**: `ap_remaining >= 0` at all times. An action may only be declared if `ap_cost <= ap_remaining`. If a player attempts an action with insufficient AP, it is rejected and the turn state is unchanged.

**Reaction AP on Ambush**:
```
reaction_ap = ap_remaining at moment ambush is declared
```
Reaction AP is consumed by the Reaction Fire shot (1 AP for the shot; turret rotation is free). If `reaction_ap < 1`, ambush can still be declared but the tank cannot fire during Phase 3 (it holds position and wastes the state).

---

### Reaction Fire Trigger Condition

```
reaction_fires = (enemy_in_fire_axis_this_round == true) AND (tank_state == Ambush) AND (reaction_ap >= 1)
```

| Variable | Type | Values | Source | Description |
|----------|------|--------|--------|-------------|
| enemy_in_fire_axis_this_round | bool | true/false | Phase 2 movement log | True if any enemy tank occupied a hex inside the ambushing tank's fire axis at any point during Phase 2 |
| tank_state | enum | Ambush / other | turn state machine | Tank must be in Ambush state |
| reaction_ap | int | 0–3 | ap_remaining at ambush declaration | Must have at least 1 AP to fire |

**Fire Axis Definition**: The set of hexes in a straight line extending from the ambushing tank's turret facing direction. The axis extends to the edge of the map or until blocked by impassable terrain. The axis is fixed at the moment ambush is declared (turret facing at declaration time, regardless of free rotation during Phase 3).

**Note**: Free turret rotation during Phase 3 adjusts the shot direction but does NOT retroactively change whether the trigger condition was met. The trigger is evaluated against the axis at declaration time; the shot is resolved against the current (rotated) axis.

---

### Turn Limit and Win Condition Check

```
turn_limit_exceeded = (round_counter > turn_limit_for_mode)
```

| Variable | Type | Values | Source | Description |
|----------|------|--------|--------|-------------|
| round_counter | int | 1–N | incremented each Phase 5 | Current round number |
| turn_limit_for_mode | int | 6, 7, or 8 | Win Conditions Table / assets/data/ | Hard limit for the active game mode |

Evaluated at Phase 4 step 22 (after effect resolution, before Phase 5). If `turn_limit_exceeded == true` and no win condition has been met, resolve by win-condition PROGRESS:

- **King of the Hill** → higher consecutive-hold count wins
- **Supply Lines** → more capture points currently held wins
- **Breakthrough** → tank furthest past the enemy deployment line wins
- **Annihilation** → more enemy tanks destroyed wins

If progress is exactly TIED on the primary win-condition metric, the battle is resolved by a **deterministic secondary-metric chain** (ADR-0006 §6), so that the outcome always traces to in-battle performance rather than an arbitrary default:

1. **Greater total enemy HP destroyed** wins.
2. Else **greater cumulative damage dealt** wins.
3. Else (all metrics exactly equal) the **defender (AI) holds the field** — the documented final fallback.

The loser earns no victory rewards and no trophies, and tanks evacuate as in a retreat (Active tanks guaranteed home; Disabled tanks recovered only if inside the player's own deployment zone, else lost). The metric ordering is data-driven (`turn_limit` / `DeadTieMetricOrder` in `assets/data/`). This supersedes the earlier "dead tie = player loss" ruling.

> **RESOLVED (ADR-0006, 2026-05-30):** dead-tie now resolves by deterministic secondary metric (enemy HP destroyed → cumulative damage dealt → defender fallback), not a flat player loss — addresses the "every loss is traceable to a decision" pillar.

**Win condition checks (Phase 4, step 22):**

```
-- King of the Hill
koth_win = (center_hex_held_by_player AND consecutive_hold_turns >= koth_n_turns)

-- Breakthrough
breakthrough_win = (any_player_tank_in_hp > 0 AND tank_hex_y > enemy_deployment_line_y)

-- Supply Lines
supply_win = (player_controlled_capture_points >= 3)

-- Annihilation
annihilation_win = (enemy_tanks_with_hp_gt_0 == 0)
```

All four checks are evaluated every Phase 4. The first condition that evaluates to true ends the battle in that player's favor.

---

### Retreat Resolution

```
recovered = (disabled_tank.hex in player_deployment_zone)
  true  → tank recovered (returns to garage)
  false → tank lost (removed from garage roster)
```

Active (HP > 0) tanks are always recovered on retreat; their fate is not contingent on position.

| Variable | Type | Values | Description |
|----------|------|--------|-------------|
| disabled_tank.hex | hex coordinate | any board hex | The hex the disabled tank occupies at the moment retreat resolves |
| player_deployment_zone | set of hex coordinates | varies by map | The set of hexes defined as the retreating player's deployment zone for this battle |
| recovered | bool | true/false | Deterministic outcome; no die roll |

Trophy rights: the opponent controls the field at battle end and claims any disabled tank (HP = 0) not inside the retreating player's own deployment zone at the moment retreat resolves. Exception: a disabled enemy tank inside the retreating player's deployment zone is capturable by the retreating player.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Tank enters Ambush with 0 remaining AP | Ambush state is entered; `reaction_ap = 0`; tank cannot fire in Phase 3; Reaction AP is "wasted" trivially | Declaring Ambush with 0 AP is a no-op but is not illegal — prevents needing to block the action |
| Ambush declared but no enemy enters fire axis | Phase 3 exits without firing; all Reaction AP wasted; tank returns to Idle at next round | Core design intent: commitment cost of ambush |
| Ambush declared with HEAT loaded; only a Light tank enters axis | Reaction Fire fires (trigger condition met); HEAT resolves against the Light tank per combat rules | Wasted ammo is a deliberate poker element; no override |
| Multiple ambushers cover the same hex; first shot kills or disables the entering tank | Remaining ambushers in the queue still evaluate: `enemy_in_fire_axis_this_round` was true when the tank entered. If a later ambusher's target is already Disabled when its Reaction Fire resolves, the shot applies as a FINISHING SHOT (see combat-system.md Disabled→Destroyed), Destroying the tank and producing wreckage matching the ammo locked at ambush. If an ambusher's only triggering enemy was removed from its fire axis (destroyed, pushed, or displaced) before its Reaction Fire resolves, that ambusher does NOT fire and its Reaction AP is wasted. Resolution order (Light → Medium → SPG → Heavy) determines which ambusher lands the Disabled→Destroyed transition. | The trigger is the entry event, not the current presence; distinguishing Disabled from Destroyed matters for wreckage and trophy resolution |
| Two tanks simultaneously meet ambush ordering tie (same class, same initiative) | Initiative order within class is used as the tiebreaker; lower initiative fires first | Consistent with Phase 1 ordering; no true simultaneous resolution |
| Retreat declared on last surviving tank | Retreat-Pending is flagged; battle does not end immediately; plays one more round per normal rules; disabled tank recovery is determined by deployment zone position at battle end | Prevents exploit: opponent cannot farm trophies by killing retreating tanks and then triggering end-condition |
| Retreat declared; a disabled enemy tank is inside the retreating player's deployment zone | Retreating player captures that tank; it does not go to the opponent | Exception clause prevents the farm-by-retreat exploit from both directions |
| Player attempts an action that would bring `ap_remaining` below 0 | Action is rejected; AP and state are unchanged; player must choose a different action or end their turn | AP cannot go negative under any circumstances |
| Fire spread D6 triggers on the same hex as a tank attempting to Extinguish fire in Phase 4 | Extinguish is a Phase 2 action; fire spread is a Phase 4 effect. A tank that successfully extinguished fire in Phase 2 is no longer on fire when Phase 4 resolves. Fire spread to an adjacent hex is independent and may still occur | Phase ordering resolves the ambiguity; no simultaneity |
| Field repair (Medium) used; tank already at max HP | Repair resolves; HP is clamped to max HP; 2 AP spent with no net benefit | No special blocking rule needed; waste is the player's problem |
| Tank is in Retreat-Pending state when destroyed by Reaction Fire | Tank transitions to Disabled; recovery determined by deployment zone position at battle end; no guaranteed return | Retreat guarantee (unconditional recovery) applies only to Active (HP > 0) tanks at battle end |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| `design/gdd/initiative.md` | This depends on Initiative | Consumes the ordered tank list produced by Phase 1; does not recompute order internally |
| `design/gdd/combat-system.md` | This depends on Combat | Delegates all shot resolution and fire/smoke effect rules to Combat; receives damage and status effect results |
| `design/gdd/tank-classes.md` | This depends on Tank Classes | Reads per-class AP budget, weight class for push eligibility, and class-specific action unlocks at round start |
| `design/gdd/ai-system.md` | AI depends on this | AI executes turns through the same Phase 2 rules; Turn Structure is the authority; AI is a consumer |
| `design/gdd/garage-supply.md` | Garage depends on this | Receives Retreat-Pending flags and Disabled tank records to resolve post-battle economy |
| `design/gdd/terrain.md` | Turn Structure depends on Terrain | Terrain tick effects (fire spread, smoke/burning-rubble counter decrement, flood advance) resolve in Phase 4 end-of-turn effects; Turn Structure owns the phase ordering, Terrain owns the per-effect rules — State trigger |

---

## Tuning Knobs

All values listed here must live in `assets/data/turn-structure.json` (or equivalent data file). No value in this table may be hardcoded in implementation.

| Parameter | Category | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|----------|--------------|------------|-------------------|--------------------|
| `ap_budget_light` | Curve | 3 | 2–4 | Light tanks gain more flexibility; harder to pin down | Light tanks become more committed; easier to read |
| `ap_budget_medium` | Curve | 2 | 2–3 | Medium tanks can do more per turn; class identity blurs toward Light | Medium turns feel tight; repair and shoot rarely combine |
| `ap_budget_heavy` | Curve | 2 | 1–3 | Heavies can reposition and shoot; reduces need to pre-position | Heavies are nearly stationary; purely defensive use |
| `ap_budget_spg` | Curve | 2 | 1–3 | SPGs gain mobility; reduces artillery dependency on positioning | SPGs are immobile; high-value but very punishable |
| `turn_limit_koth` | Gate | 8 | 5–12 | More time; positional games; slower pressure | Faster decisive action; more desperate early rushes |
| `turn_limit_breakthrough` | Gate | 7 | 4–10 | More time to execute flanks | Forces immediate aggression |
| `turn_limit_supply` | Gate | 6 | 4–9 | More time to contest capture points | Very fast games; first mover advantage increases |
| `turn_limit_annihilation` | Gate | 8 | 5–15 | Longer attritional battles | Hard limit rarely reached in balanced fights; mostly safety valve |
| `koth_hold_turns_n` | Gate | TBD (design/gdd/combat-system.md) | 1–5 | Harder to win by capping; promotes contesting | Single-turn hold wins; reduces need to defend |
| `reaction_fire_order` | Feel | Light → Medium → SPG → Heavy | Fixed (ordering only) | N/A — this is a sequence, not a scalar | N/A |

---

## Acceptance Criteria

### Functional Criteria

- [ ] All five round phases resolve in the correct sequential order with no phase executing before the previous completes.
- [ ] AP budget per class matches `tank-classes.md` authoritative values; no hardcoded AP values exist in turn-structure implementation files.
- [ ] `ap_remaining` never goes below 0; any action that would cause a negative remainder is rejected without side effects.
- [ ] Ambush state correctly converts remaining AP to Reaction AP and locks ammo type at the declaration frame.
- [ ] Reaction Fire trigger evaluates correctly: fires when and only when `enemy_in_fire_axis_this_round == true AND tank_state == Ambush AND reaction_ap >= 1`.
- [ ] Reaction Fire resolution order within Phase 3 matches: Light → Medium → SPG → Heavy; within the same class, lower initiative fires first.
- [ ] All four win conditions evaluate every Phase 4 after effects resolve; first satisfied condition ends the battle immediately.
- [ ] Hard turn limits per mode match the Win Conditions table; `turn_limit_exceeded` is checked at Phase 4 step 22 before Phase 5.
- [ ] Retreat mechanic spends 1 AP, flags Retreat-Pending state, and defers battle-end by exactly one round.
- [ ] On retreat, each disabled (HP = 0) tank is recovered if and only if its hex is inside the player's own deployment zone at the moment retreat resolves; otherwise it is lost. Active (HP > 0) tanks are always recovered. Outcomes are deterministic (no die roll) and fed to the Garage system.
- [ ] Enemy disabled tank inside retreating player's deployment zone is correctly flagged as capturable by the retreating player, not the opponent.
- [ ] AI tanks execute Phase 2 turns using identical rules with no special-casing.
- [ ] All tuning knob values load from `assets/data/` at runtime; changing the data file without recompiling produces correct changed behavior.

### Experiential Criteria (Playtest Validation)

- [ ] Players can correctly infer what actions an opponent took from observable state changes (position, facing, HP) without needing hidden information — the "Readability" pillar is satisfied.
- [ ] Players report that AP trade-offs feel meaningful: in post-session interviews, at least 50% of players mention a specific turn where they had to choose between two desirable actions.
- [ ] Ambush commits produce memorable moments (unexpected shots or wasted HEAT) that players discuss after the session.
- [ ] Turn limit pressure is felt by both players: at least one player per session acknowledges the turn counter influenced their strategy in the final 2 rounds.
- [ ] No player session results in a stalemate caused by both players turtling past the turn limit without being forced into decisive action — if this occurs, reduce the relevant turn limit.
- [ ] Retreat decisions feel weighty: players report uncertainty about whether to retreat or press on, indicating that disabled tanks outside the deployment zone will be lost — a real positional cost.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| What is the exact value of `koth_hold_turns_n`? | game-designer | Before Vertical Slice | Depends on map size and typical tank speed; prototype playtesting required |
| Should simultaneous tie within the same class in Reaction Fire use initiative order (lower first) or a coin flip? | game-designer | Before MVP | Current ruling: lower initiative (earlier-declared ambush) fires first; validate in playtest |
| Fire spread D6 threshold — what number triggers spread? | combat-system (combat-system.md) | Before MVP | Defined in combat-system.md; cross-reference when authored |
| Can a tank in Retreat-Pending state declare Ambush on the final round? | game-designer | Before MVP | Logically valid under current rules; confirm no exploit vector |
| Dead tie at turn limit: should it favor the defender (current ruling: player loses) or produce a true draw with partial rewards? | game-designer | Before MVP | ✅ RESOLVED (ADR-0006): deterministic secondary-metric chain — enemy HP destroyed → cumulative damage dealt → defender fallback. No `Draw` outcome introduced. |
| Tactician queue move: is "early activation, not additional" the correct interpretation, or does it grant a bonus activation? | game-designer | Before Vertical Slice | ✅ RESOLVED (ADR-0006): early activation, not additional. Single once-per-battle in-round queue reorder; moved ally acts exactly once. |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Phase 1 initiative order | `design/gdd/initiative.md` | Ordered tank list output | Data dependency |
| Shot resolution (Shoot action, Reaction Fire) | `design/gdd/combat-system.md` | Shot resolution rules, damage output | Rule dependency |
| Fire tick damage and spread D6 | `design/gdd/combat-system.md` | End-of-turn fire effect values | Data dependency |
| Per-class AP budget | `design/gdd/tank-classes.md` | `ap_budget` per class | Data dependency |
| Medium free ammo switch | `design/gdd/tank-classes.md` | Medium class ammo-switch cost exception | Rule dependency |
| Medium field repair upgrade | `design/gdd/tank-classes.md` | Field repair action availability | Rule dependency |
| Weight class for push eligibility | `design/gdd/tank-classes.md` | Weight class values | Rule dependency |
| AI turn execution | `design/gdd/ai-system.md` | AI consumes Phase 2 rules unchanged | State trigger |
| Post-battle trophy and deployment-zone recovery | `design/gdd/garage-supply.md` | Disabled/Retreat-Pending state flags and hex positions consumed | Ownership handoff |
| Phase 4 terrain tick effects | `design/gdd/terrain.md` | Fire spread, smoke counter decrement, burning-rubble counter decrement, flood advance — all resolve in Phase 4 | State trigger |
