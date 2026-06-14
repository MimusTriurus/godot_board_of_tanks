# Initiative System

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-05-30
> **Last Verified**: 2026-05-30
> **Implements Pillar**: Readability — every modifier is visible, the turn order strip is always current, and a player can always explain why their tank acts when it does.

## Summary

The Initiative system determines the order in which tanks take turns within each round. Each tank's initiative score is recalculated at the start of every round from its class base value plus terrain, positional, and status modifiers, capped by class. Because terrain is an initiative tool, the turn-order strip becomes a live tactical signal rather than a fixed queue.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Tank Classes, Terrain`

---

## Overview

At the start of every round Iron Hex assigns each tank an initiative score. Scores are computed fresh each round — they are not carried over — so the act of moving into a forest, taking a road, or being suppressed immediately reshapes who fires first. A light tank's speed advantage is real but not absolute: a medium on a road can match a forest-sheltered light tank, and stacking situational modifiers can flip turn order in tight moments. Class caps prevent mathematically impossible catch-ups (a Heavy can never reach Light-tier initiative) while keeping the calculations transparent enough that a player can reconstruct any tank's score in their head.

---

## Player Fantasy

The player should feel like a commander reading a battlefield in real time. When the turn-order strip updates, the reaction should be "of course — they took the road" or "smart, they're hiding in that forest but they'll move later." Initiative is not a hidden number that happens to the player; it is a legible consequence of every positioning decision made last turn.

Target MDA aesthetics: **Challenge** (outmanoeuvring the opponent through terrain use) and **Discovery** (learning that modifier stacking can flip turn order opens new tactical lines). Secondary aesthetic: **Expression** — skilled players develop distinctive terrain-exploitation patterns that become a recognisable style.

The counterpart feeling: frustration arises when a player cannot understand why they moved after the opponent. The class cap and the visible modifier table exist entirely to prevent that frustration. Every modifier has a named source; no initiative change should ever be a surprise.

---

## Detailed Design

### Core Rules

1. **Round-start recalculation.** At the beginning of every round, before any tank acts, each tank's initiative score is recalculated from scratch using the formula in Section 4. Scores from the previous round are discarded.

2. **Descending turn order.** Tanks act in descending initiative order (highest score goes first). The full ordered list is displayed in the turn-order strip throughout the round and does not change mid-round once set.

3. **Class base values.** Each tank class has a fixed base initiative that cannot be altered by modifiers:

   | Class  | Base Initiative |
   |--------|----------------|
   | Light  | 5              |
   | Medium | 3              |
   | Heavy  | 1              |
   | SPG    | 2              |

4. **Additive modifiers.** All applicable modifiers are summed and added to the class base. The modifier table (see Section 4) lists every valid modifier, its value, and its source condition.

5. **Class cap enforcement.** After modifiers are summed, the result is clamped to the class cap. A tank's initiative score can never exceed its class cap regardless of how many positive modifiers apply simultaneously.

   | Class  | Cap |
   |--------|-----|
   | Light  | 7   |
   | Medium | 4   |
   | Heavy  | 3   |
   | SPG    | 3   |

6. **Tiebreaker.** When two tanks share identical initiative scores after clamping, the tank with the higher base initiative wins the tiebreak. This means: Light (base 5) beats Medium (base 3) beats SPG (base 2) beats Heavy (base 1).

   Full tiebreak priority (descending): Light > Medium > SPG > Heavy.

   Rationale: using the base value as the tiebreaker makes class identity load-bearing even when modifiers close the gap, reinforcing the archetype hierarchy without requiring a separate hidden roll.

7. **Tactician exception.** A tank with an active Tactician ability (Commander Veteran crew perk) may be reordered once per battle after initiative scores are set. This is an override applied after the scored queue is finalized; it does not change any tank's numeric score.

8. **No partial modifiers.** Modifiers are integer values only. No fractional initiative exists. All intermediate calculations round to the nearest integer if a future formula extension introduces floating-point values; current modifiers are all whole numbers.

### States and Transitions

Initiative is a stateless recalculation, not a state machine. However the conditions that feed modifiers do have states tracked by other systems:

| Condition | Owning System | Effect on Initiative | Duration |
|-----------|--------------|---------------------|----------|
| On road tile | Terrain | +1 | While occupying or entering the tile this round |
| Moving downhill from hill | Terrain | +1 | Round in which the move ends on a lower elevation tile |
| Inside forest tile | Terrain | −1 | While occupying the tile |
| Ambush active (Reaction Fire round) | Turn Structure (Ambush state; see turn-structure.md — that doc declares this modifier as a reciprocal cross-reference) | +2 | Round in which the tank is in Ambush state and its Reaction Fire round is active |
| Flanking position (positional, initiative-owned) | Initiative System (self-contained) | +1 | Round in which this tank's attacking position targets a side or rear face; evaluated from position data, no external system |
| Suppression status applied | Combat System (combat-system.md §3.2 declares the −1 initiative side-effect reciprocally) | −1 | Round(s) while suppression status is active |
| Disorientation status applied (push) | Combat | −1 | Round in which push/disorientation is applied |

### Interactions with Other Systems

**Tank Classes** — provides base initiative values and class caps. Initiative is a read-only consumer of class data; it does not write back to Tank Classes.

**Terrain** — provides tile-type and elevation data per tank position. Initiative queries terrain state once per round at the recalculation step. Terrain does not call into Initiative.

**Combat System** — provides Suppression and Disorientation status flags, Ambush designation, and Flanking declaration. Combat writes status flags; Initiative reads them during recalculation.

**Turn Structure** — consumes the sorted initiative queue produced by this system. Turn Structure does not compute order; it executes the order Initiative produces.

**Crew System** — provides the Tactician ability flag (Commander Veteran). Initiative reads this flag; it does not modify crew state.

**UI / Turn-Order Strip** — receives the computed queue for display. The strip is updated once per round after recalculation; it is a presentation consumer only.

---

## Formulas

### Initiative Score Calculation

```
initiative_score = clamp(base_initiative + modifier_sum, 0, class_cap)
```

Where:

```
modifier_sum = road + downhill + forest + ambush + flanking + suppression + disorientation
```

**Variable table:**

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `base_initiative` | int | 1–5 | Tank Classes GDD | Fixed value per class: Light=5, Medium=3, Heavy=1, SPG=2 |
| `road` | int | 0 or +1 | Terrain System | +1 if tank is on or entering a Road tile this round |
| `downhill` | int | 0 or +1 | Terrain System | +1 if tank moved downhill from a Hill tile this round |
| `forest` | int | 0 or −1 | Terrain System | −1 if tank is inside a Forest tile this round |
| `ambush` | int | 0 or +2 | Turn Structure (Ambush state — see turn-structure.md §Ambush State Detail) | +2 if this tank entered Ambush mode and its Reaction Fire round is active; sourced from turn-structure.md Ambush state, which declares this modifier (see cross-reference) |
| `flanking` | int | 0 or +1 | Initiative System (positional, self-contained) | +1 if the tank is in a flanking position (attacking a side or rear face from a hex not on the target's front arc) at round start; evaluated by Initiative from position data only — reads no external system |
| `suppression` | int | 0 or −1 | Combat System (Suppression status — see combat-system.md §3.2) | −1 if the tank has an active Suppression status; the Suppression status is owned and applied by combat-system.md, which declares this initiative side-effect (see cross-reference) |
| `disorientation` | int | 0 or −1 | Combat System | −1 if the tank has an active Disorientation (push) status |
| `class_cap` | int | 3–7 | Tank Classes GDD | Maximum allowed initiative per class: Light=7, Medium=4, Heavy=3, SPG=3 |
| `initiative_score` | int | 0–7 | Output | Final clamped initiative score used for turn ordering |

**Expected output range:** 0 (theoretical minimum if all negative modifiers stack and base is 1) to 7 (Light tank at cap). In practice, minimum without unusual stacking is 0 (Heavy with suppression + disorientation: 1 − 1 − 1 = −1, clamped to 0).

**Example calculations:**

- Medium on a road: 3 + 1 (road) = 4. Cap = 4. Score = **4**.
- Light in a forest: 5 − 1 (forest) = 4. Cap = 7. Score = **4**. Tiebreak: Light wins.
- Heavy with ambush + road: 1 + 2 + 1 = 4. Cap = 3. Score = **3** (capped).
- SPG suppressed + disoriented: 2 − 1 − 1 = 0. Score = **0**.
- Light with all positive modifiers (road + downhill + ambush + flanking): 5 + 1 + 1 + 2 + 1 = 10. Cap = 7. Score = **7** (capped).

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| Two tanks share identical initiative score | Resolve by base initiative (Light > Medium > SPG > Heavy). If same class, treat as simultaneous — player with priority token (e.g., attacker) acts first. | Deterministic resolution without hidden rolls preserves readability. |
| Both tanks are same class with equal score | Attacker (or, if neither is attacker, the player whose turn marker is currently active) resolves first. This should be extremely rare. | Needs a defined fallback; attacker priority is the simplest consistent rule. |
| Modifier_sum would push score below 0 | Clamp to 0. A tank always has a minimum initiative of 0 and is placed at the end of the turn order. | Negative initiative has no logical meaning; 0 means "last." |
| Heavy with enough positive modifiers tries to match Light | Score is hard-capped at 3. The cap is absolute and cannot be bypassed by any modifier combination. | Preserves class identity; a Heavy should never move before a Light. |
| Tactician reorder applied after scoring ties | The Tactician reorder is an override applied to the sorted queue position, not to the score. Two tanks with equal score are sorted by tiebreak first; Tactician then moves the target tank to the desired queue slot regardless of ties. | Score and queue position are separate; Tactician operates on the queue. |
| Tank is both Suppressed and Disoriented simultaneously | Both penalties apply: −1 (suppression) + −1 (disorientation) = −2 to modifier_sum. They are independent flags from different sources and stack additively. | Each status has a distinct source; there is no mutual exclusion rule. |
| Road and Forest tile overlap (edge tile) | Apply whichever modifier belongs to the tile type the tank's center-point occupies. If ambiguous (split straddle), Forest takes precedence (penalty over bonus for contested reads). | Forest disadvantage being conservative discourages players from claiming road bonus while under forest cover. |
| Tank moves downhill on a round it also enters a forest | Both modifiers apply independently: +1 (downhill) and −1 (forest) = net 0. | Modifiers are positional facts; movement history and current position are evaluated separately. |
| Ambush and Flanking active simultaneously | Both apply: +2 (ambush) + +1 (flanking) = +3. Both conditions are distinct and can co-occur. | No design restriction on their co-occurrence exists; additive stacking is intended. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| Tank Classes | Initiative depends on Tank Classes | Reads base initiative values and class caps per tank — Rule dependency |
| Terrain | Initiative depends on Terrain | Reads tile type and elevation at each tank position every round — Data dependency |
| Combat System | Initiative depends on Combat | Reads Suppression status and Disorientation status — State trigger |
| Turn Structure | Bidirectional | Consumes the sorted initiative queue (ownership handoff); provides Ambush state flag (+2 modifier) read at round start — State trigger |
| Crew System | Initiative depends on Crew | Reads Tactician ability flag per tank — Data dependency |
| Turn Structure | Turn Structure depends on Initiative | Consumes the sorted initiative queue to execute round turns — Ownership handoff |
| UI / Turn-Order Strip | UI depends on Initiative | Receives the final scored queue for display after each round recalculation — Data dependency |

---

## Tuning Knobs

All values live in `assets/data/balance/initiative.json`. No initiative constant may be hardcoded in source.

| Parameter | Current Value | Category | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|--------------|----------|------------|-------------------|--------------------|-----------|
| `base_light` | 5 | Curve | 4–6 | Light tanks gain larger initiative lead; class differentiation widens | Light advantage shrinks; class gap narrows | Sets the ceiling for the fastest class |
| `base_medium` | 3 | Curve | 2–4 | Mediums approach Light speed; generalist value rises | Mediums fall closer to Heavy; penalises generalist role | Midpoint of the class hierarchy |
| `base_heavy` | 1 | Curve | 1–2 | Heavies become less predictably last; tanking role slightly stronger | No room to decrease below 1 (minimum) | Sets the floor for the slowest class |
| `base_spg` | 2 | Curve | 1–3 | SPGs can more reliably act before Mediums | SPGs are consistently last; artillery role weakened | SPG should act after most attackers but before Heavies |
| `cap_light` | 7 | Gate | 6–8 | More room for Light to stack bonuses | Light modifier ceiling tightens; stacking becomes less rewarding | Headroom of 2 above base lets two bonuses land meaningfully |
| `cap_medium` | 4 | Gate | 3–5 | Medium can benefit more from terrain stacking | Medium can only gain 1 point above base | Cap = base + 1 means exactly one positive modifier pays off |
| `cap_heavy` | 3 | Gate | 2–3 | Heavy gains more upside from bonuses | Heavy cannot improve at all (cap = base + 2, reducing to base + 1) | Prevents Heavy from ever threatening higher-class turns |
| `cap_spg` | 3 | Gate | 2–4 | SPG can surpass Medium via stacking | SPG upside disappears | SPG at cap 3 can reach Medium territory only with two bonuses |
| `mod_road` | +1 | Feel | +1 to +2 | Roads become a stronger tactical draw | Road advantage disappears | Reward for sacrificing cover should be readable but not dominant |
| `mod_downhill` | +1 | Feel | +1 to +2 | Downhill movement becomes a primary tactic | Elevation play offers no speed return | Bonus pairs with crit downhill to make high ground worth contesting |
| `mod_forest` | −1 | Feel | −1 to −2 | Forest defensive trade-off becomes harsher | Forest is nearly neutral; +2 armor for free | Trade-off must feel real; −1 is the minimum deterrent |
| `mod_ambush` | +2 | Feel | +1 to +3 | Reaction Fire becomes dominant in turn order | Ambush incentive weakens | Ambush should reliably push the tank to early-turn action |
| `mod_flanking` | +1 | Feel | +1 | Flanking pressure increases | Flanking offers no timing reward | Small reward for positional skill; should not overpower base class order |
| `mod_suppression` | −1 | Feel | −1 to −2 | Suppression becomes more punishing | Suppression has no timing effect | Should change tempo reliably; −1 guarantees one position drop in close fields |
| `mod_disorientation` | −1 | Feel | −1 to −2 | Push mechanic has stronger tempo swing | Push has no initiative consequence | Consistent with suppression; both punish reactive positioning |

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| Initiative recalculation complete | Turn-order strip refreshes with new order; any position changes animate as sliding tiles | Soft "order locked" chime | MVP |
| Tank moves up in order vs. last round | Its tile in the strip briefly highlights in a positive color (e.g., green tint) | None required | Alpha |
| Tank moves down in order vs. last round | Its tile in the strip briefly highlights in a negative color (e.g., red tint) | None required | Alpha |
| Modifier tooltip (hover on strip tile) | Show modifier breakdown table (base + each active modifier = total) | None | MVP |
| Class cap reached (score was clamped) | Display a small cap indicator on the strip tile | None | Alpha |
| Tactician reorder triggered | Dragged tile animates to new slot; brief flash on affected tile | Short ability-activation sound | Full Vision |

---

## Game Feel

### Feel Reference

The turn-order strip should feel like a Chess clock display crossed with a poker hand reveal — players see the order before the round begins and can react to it emotionally ("I go before them, good") without uncertainty. The closest reference is the Speed stat display in Final Fantasy Tactics: before any turn resolves you can see the full CT queue, so positioning decisions feel like moves you made, not luck. The strip should NOT feel like a random roll result that happens to you.

### Input Responsiveness

Initiative is computed at round start, not on direct player input. There is no per-action latency target. The recalculation must complete before the turn-order strip animates.

| Action | Max Input-to-Response Latency (ms) | Frame Budget (at 60fps) | Notes |
|--------|-----------------------------------|------------------------|-------|
| Round-start initiative compute | 16ms | 1 frame | Pure integer arithmetic; must not stall frame |
| Strip animation start after compute | 100ms | 6 frames | Small delay makes the update feel deliberate |
| Modifier tooltip open on hover | 50ms | 3 frames | Instant reads feel responsive |

### Animation Feel Targets

| Animation | Startup Frames | Active Frames | Recovery Frames | Feel Goal |
|-----------|---------------|--------------|----------------|-----------|
| Strip tile slide (position change) | 0 | 8–12 | 0 | Smooth, not snappy — communicates consequence, not urgency |
| Highlight flash (up/down) | 0 | 6 | 4 | Quick read, does not distract from gameplay |

### Impact Moments

Initiative has no direct combat impact moments. The turn-order strip update is a planning beat, not a reaction beat.

### Weight and Responsiveness Profile

- **Weight**: Light — initiative is information, not action. The strip update should feel like turning over a card, not landing a hit.
- **Player control**: High — the player fully controls every modifier (they chose the terrain, the upgrade, the attack type). The strip reflects their decisions back at them.
- **Snap quality**: The strip settles into the new order cleanly. No floaty easing.
- **Failure texture**: If a player's tank drops in order because they moved into a forest, the read should be "I chose that" rather than "the game punished me." The modifier tooltip must always explain the change.

### Feel Acceptance Criteria

- [ ] Playtesters can explain any tank's initiative score by looking at the strip tooltip without consulting documentation.
- [ ] No playtester describes the turn order as "random" or "confusing."
- [ ] Strip animation completes before the first tank's action begins; no race between strip update and action execution.

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Full turn order (all tanks, sorted) | Turn-order strip (persistent HUD element) | Once per round at recalculation | Always visible during round |
| Per-tank modifier breakdown | Tooltip on strip tile hover | On demand | Available throughout the round |
| Class cap indicator | Badge on strip tile | Once per round | Only when the tank's score was clamped |
| Initiative score (numeric) | Inside each strip tile | Once per round | Always visible |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| Base initiative values per class | `design/gdd/tank-classes.md` | `base_initiative` per class (Light=5, Medium=3, Heavy=1, SPG=2) | Data dependency |
| Class initiative caps | `design/gdd/tank-classes.md` | `initiative_cap` per class (Light=7, Medium=4, Heavy=3, SPG=3) | Rule dependency |
| Road and Forest tile types, elevation data | `design/gdd/terrain.md` | Tile type enum, elevation differential | Data dependency |
| Suppression status flag | `design/gdd/combat-system.md` | Suppression status definition, duration, and −1 initiative side-effect (declared reciprocally in combat-system.md §3.2) | State trigger |
| Disorientation status flag (push) | `design/gdd/combat-system.md` | Disorientation (push) status definition | State trigger |
| Ambush / Reaction Fire state | `design/gdd/turn-structure.md` | Ambush state and the +2 initiative modifier it grants (declared reciprocally in turn-structure.md §Ambush State Detail) | State trigger |
| Flanking position | Initiative-owned (positional, self-contained) | Evaluated from position/facing data at round start; reads no external system | Internal rule |
| Tactician ability (once-per-battle reorder) | `design/gdd/crew-system.md` | Commander Veteran perk — Tactician ability | Rule dependency |
| Turn order consumed by round execution | `design/gdd/turn-structure.md` | Sorted initiative queue handoff | Ownership handoff |

---

## Acceptance Criteria

**Functional:**

- [ ] Each tank's initiative score is recalculated at round start and the prior round's score is not carried forward.
- [ ] All seven modifier conditions (road, downhill, forest, ambush, flanking, suppression, disorientation) are applied correctly and independently.
- [ ] Class cap is applied after modifier summation; no tank's score ever exceeds its class cap.
- [ ] Scores below 0 are clamped to 0.
- [ ] Tiebreak resolves deterministically by class base value in all cases (Light > Medium > SPG > Heavy).
- [ ] Same-class tiebreak resolves by attacker-priority rule without error or hang.
- [ ] Tactician reorder operates on queue position, not on score, and does not corrupt the sorted queue.
- [ ] Suppression and Disorientation stack additively (−2 combined) when both are active simultaneously.
- [ ] No initiative value is hardcoded in source; all modifier and base values are read from `assets/data/balance/initiative.json`.
- [ ] Recalculation completes within 1 frame (16ms) on target hardware.

**Experiential (playtest-validated):**

- [ ] After 30 minutes of play, a new player can correctly predict the turn order of a 4-tank round without being told — they read the terrain and status icons to reconstruct the queue.
- [ ] Players verbally articulate terrain as an initiative tool during play ("I'm going to the road to go first" or "they'll be slow in that forest").
- [ ] No playtester describes turn order as random, unfair, or opaque in exit survey.
- [ ] Modifier tooltip is consulted by at least 60% of playtesters during their first session (signals it is discoverable and legible).
- [ ] Tactical trade-off (forest: −1 initiative / +2 armor) is understood and used deliberately by median playtester within 3 rounds of encountering it.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Does "entering a road tile" grant +1 even if the tank does not end its move on the road (pass-through)? | game-designer | Before implementation | Unresolved — recommend: only award if the tank ends its movement on the tile this round, for clarity. |
| Should the Tactician reorder be visible to both players before the round begins, or revealed only when used? | game-designer | Before UI pass | Unresolved — visibility affects bluff potential. |
| Is the "downhill" bonus triggered by any elevation decrease, or only from a tile tagged as Hill? | game-designer + level-designer | Before Terrain GDD lock | Unresolved — recommend: Hill-tagged tile only, to keep the trigger legible on the map. |
| Track Upgrade initiative modifier (+1) has no implementing upgrade in `upgrades-synergies.md` or `crew-system.md`. Decide whether to add a Track upgrade to the garage/upgrade system or remove this modifier. | game-designer | Before implementation | ✅ RESOLVED (2026-06-06): modifier dropped. No upgrade implementing this +1 exists; the `track_upgrade` variable has been removed from the formula, variable table, tuning knobs, and all cross-references. If a Track/mobility upgrade is added in a future pass, re-introduce the modifier then. |
