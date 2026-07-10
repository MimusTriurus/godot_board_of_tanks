# Terrain System

> **Status**: Draft
> **Author**: game-designer
> **Last Updated**: 2026-06-06
> **Last Verified**: 2026-06-06
> **Implements Pillar**: Depth Without Complexity
> **Last Reconciled**: 2026-06-06 — cover bonuses split into geometry path (Formulas 4.1/4.2) and ArmorRank gate path (Formula 4.2a); heavy cover (Trench, Building damaged) grants +1 ArmorRank gate delta; light cover (forest, bush, cold rubble) is geometry-only; stale "penetration roll" / raw armor framing removed throughout

## Summary

Terrain defines the physical and tactical properties of every hex on the battlefield. Each hex carries two independent layers — a permanent Foundation (ground type) and a dynamic Cover (destructible, burnable, or placed objects) — that together determine movement cost, armor bonus, line-of-sight blocking, and hazard damage. This layered model lets fire consume a forest without altering the mud underneath, preserving tactical legibility while supporting emergent battlefield transformation.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None`

---

## Overview

Every hex in Iron Hex is described by two independent layers that the player reads and manipulates throughout a match. The **Foundation layer** is set at map creation and never changes: it defines whether ground is solid, muddy, rocky, water, or a ford, controlling which tank classes can enter and at what AP cost. The **Cover layer** is dynamic: forests burn to ash, buildings collapse through a two-step destruction sequence, smoke dissipates after two turns, and flooding advances in three wave-fronts when a dam is destroyed. Tanks themselves can become improvised terrain when disabled or destroyed. The two layers interact — a flaming hex blocks fire-axis lines of sight regardless of the Foundation beneath it — but neither layer overwrites the other, keeping every terrain state deterministic and fully readable by an attentive player.

---

## Player Fantasy

The player should feel like a field commander who reads the land as a weapon. Forests are not scenery; they are concealment, fire fuel, and retreat corridors that can be denied. Buildings are not obstacles; they are fortresses that can be shelled into rubble and then rubble into burning cages. Water is not decoration; it is a class-stratifying barrier and a free fire-extinguisher for Light tanks bold enough to drive through it.

The primary MDA aesthetic is **Challenge** (mastering the terrain state machine to gain positional advantage) layered with **Discovery** (noticing non-obvious interactions: flooding cuts off a Heavy's retreat, burning forest blocks an enemy's fire axis for exactly two turns, a disabled tank provides side cover that outlasts the battle). The secondary aesthetic is **Fantasy** — the heavy tank locked inside a trench behind intact rubble, front armor at 20, is a power-trip moment the system is explicitly designed to enable and then challenge.

Terrain should never feel arbitrary. Every modifier is visible, its duration is known, and its source is traceable. Players lose to terrain because they did not think ahead, not because the system surprised them.

---

## Detailed Design

### Core Rules

**Two-layer model**

1. Every hex has exactly one Foundation state and exactly one Cover state at all times.
2. Foundation states are permanent for the duration of the battle; they cannot be changed by any mechanic.
3. Cover states are dynamic; they change via fire spread, building destruction, flooding, tank destruction, and ability use.
4. When computing a hex's properties (movement cost, armor bonus, blocking, hazard), the properties of both layers are applied simultaneously. Where layers define the same property, they stack (armor bonuses add; blocking is OR — if either layer blocks, the hex blocks).

**Foundation layer — movement costs and properties**

| Foundation | Light AP | Medium AP | Heavy AP | Notes |
|---|---|---|---|---|
| Solid ground | 1 | 1 | 1 | Baseline. |
| Mud / Off-road | 2 | 2 | 3 | Heavy pays +2 instead of +1. |
| Sand / Wasteland | 2 (tracked) | 2 (tracked) | 2 (tracked) | Tracked units only pay +1 AP; wheeled units pay +1. Non-flammable. No cover from Foundation. |
| Rocky | 1 | 1 | 1 | Non-flammable, non-floodable. |
| Shallow water | 2 | 3 | Impassable | Entry extinguishes active fire on the hex at 0 additional AP cost. |
| Deep water | Impassable | Impassable | Impassable | Any unit pushed into deep water is instantly destroyed. |
| Ford | 2 | 2 | 2 | Strategic chokepoint. A stationary Heavy tank blocks the ford; only Light-class units may pass a blocked ford (+1 AP). Entry extinguishes fire at 0 AP. |
| Road | 1 | 1 | 1 | Paved surface. **+1 Max Move** for units on Road that round (re-home of the former road initiative bonus; consumed by `design/gdd/turn-structure.md` Phase 1 Max Move rule). Non-flammable, non-floodable. No cover bonus. |

**Cover layer — properties**

> **Penetration model note**: The "Geometry Armor Bonus" column feeds Formula 4.1/4.2 ricochet/glancing-angle geometry only (it raises the `armor_value` used in the pen_effective comparison that determines ricochet and glancing outcomes). It does **not** alter the rank-margin gate (Formula 4.2a). Terrain effects that harden the gate must be expressed as an **ArmorRank Gate Delta** (+1 ArmorRank to the occupant for Formula 4.2a). Heavy cover types (Trench, Building damaged) grant +1 ArmorRank (gate); all other cover types are geometry-only. See `design/gdd/combat-system.md` Formula 4.2a for the canonical penetration gate.

| Cover State | Geometry Armor Bonus (Formulas 4.1/4.2 only) | ArmorRank Gate Delta (Formula 4.2a) | Range Penalty Through | Blocks LOS | Passable | Hazard | Notes |
|---|---|---|---|---|---|---|---|
| None (open) | +0 all | +0 | 0 | No | Yes | None | Default. |
| Dense forest | +2 all faces | +0 (geometry-only) | −2 | No | Yes | None | Combustible. **Blocks HE & HEAT along the fire axis** (HE detonates/ignites it, HEAT fuzes on trees; kinetic AP passes — see `combat-system.md` §3.1). Raises ricochet/glancing armor_value; does not harden the penetration gate. |
| Sparse forest | +1 all faces | +0 (geometry-only) | −1 | No | Yes | None | Combustible. **Blocks HE & HEAT along the fire axis** (kinetic AP passes — see `combat-system.md` §3.1). Raises ricochet/glancing armor_value; does not harden the penetration gate. |
| Bush | +1 side/rear only | +0 (geometry-only) | 0 | No | Yes | None | Non-flammable. Hides unit silhouette (intention fog). Raises ricochet/glancing armor_value on side/rear arcs only; does not harden the penetration gate. |
| Building (intact) | — | — | — | Full block | No | None | HE-destructible. AP shells cannot acquire a target behind an intact wall (full LOS block); the wall does not produce a penetration outcome — it is a shot-illegal state, not a ricochet. |
| Building (damaged) | +2 front (at wall face only) | +1 front (at wall face only) | Partial block | Partial | No | None | Grants +1 ArmorRank to the gate for shots into the wall face. Also raises geometry armor_value by +2 for ricochet/glancing. Next HE hit → cold rubble. Heavy Ram into wall → rubble + 1 dmg to unit behind. |
| Cold rubble | +2 side | +0 (geometry-only) | −1 | No | Yes (+1 AP) | None | Passable at +1 AP cost. Raises ricochet/glancing armor_value on side arcs; does not harden the penetration gate. |
| Burning rubble | +0 | +0 | — | Full block | No | −1 HP/turn adjacent | 2-turn duration, then becomes cold rubble. Sources: HE on disabled tank, fire-burned wood. NOT ammo detonation. |
| Trench | +3 all faces | +1 all faces | 0 | No | Yes | None | Grants +1 ArmorRank to the gate (Formula 4.2a) for all arcs while occupying the trench. Also raises geometry armor_value by +3 for ricochet/glancing. Cover applies only to the unit occupying the trench. Unit fires out with no shot penalty. Starting terrain on most maps. |
| Anti-tank ditch | — | — | — | No | No | Impassable | Impassable under normal movement. A tank pushed/rammed into it is stuck 2 turns (cannot move or fire) — push outcome owned by Combat System (see combat-system.md push resolution). |
| Minefield | +0 | +0 | 0 | No | Yes (triggers) | See trigger table | Visually identical to ground until triggered or detected. |
| Smoke screen | +0 | +0 | — | Full block (2-turn) | Yes | None | Tank inside can fire out through smoke. HE detonating adjacent reduces duration by 1 turn. |
| Ash | +0 | +0 | 0 | No | Yes | None | Burned-out forest. Permanent. Cannot reignite. |

**Minefield trigger resolution**

When a unit enters a minefield hex (unless Driver Ace Instinct dodges), the mine detonates **deterministically** (no roll): the entering tank takes **`mine_damage` (default 3) damage**. If that overkills a tank whose ammo rack is non-empty, it triggers an Ammo Detonation per the universal overkill rule (`combat-system.md` §3.7). The hex then becomes cold rubble (crater); the minefield Cover state is removed.

*(Full-determinism, 2026-06-17: the former D6 severity table — false-alarm / Track-Damaged-crit / AT / shaped-charge — is replaced by one flat damage value. The D6 crit table and the Track Damaged status were removed (CD-COMBAT-NO-CRIT); the environmental mine roll is removed too. `mine_damage` is the tuning knob.)*

Commander-Fighter crew ability (view +1) reveals all mines in adjacent hexes at turn start.
Driver Ace Instinct allows a 1-hex shift before trigger resolution, potentially exiting the minefield hex before the mine detonates.

**Trench interaction with Heavy + Bastion**

A Heavy tank with the Heavy's Bastion class passive (see tank-classes.md) inside a trench accumulates two independent layers of protection:

- **Rank-margin gate (Formula 4.2a)**: Trench grants +1 ArmorRank (gate delta). The base **Bastion class passive does NOT affect the gate** — it is a raw geometry bonus only (see tank-classes.md; only the *Improved Bastion* upgrade grants a +1 ArmorRank gate delta). Heavy base ArmorRank is 3. Effective ArmorRank for the gate = 3 + 1 (trench) = 4 on the front arc. A Heavy front is already AP-proof to the whole roster un-trenched (front faceTierBonus −1, so the strongest gun reaches only `gunRank + (−1) = 3 − 1 = 2`, and `2 − 3 = −1` → ricochet); the trench (and *Improved Bastion*, +1 more while stationary) only deepens that wall. Flanking to the side or rear is the only AP answer (HEAT, which bypasses the gate, is the future frontal answer).
- **Ricochet/glancing geometry (Formulas 4.1/4.2)**: The geometry armor_value for the trench front arc is base armor 12 + geometry bonus 3 (trench) + geometry bonus 3 (Bastion passive) = 18. Even if the gate were passed, this geometry armor_value further suppresses any pen_effective value in the system.

This state is immobile and predictable. Flanking maneuvers that reach the trench's side hexes expose the Heavy's side arc where the trench grants only its normal per-arc bonus (+1 ArmorRank gate, +3 geometry) and Bastion applies its own per-arc rule (see tank-classes.md).

**Smoke screen generation**

Smoke screens are generated by:
- Light-class Slot 1B (Smoke launcher ability)
- Mortar shell (specific ability)

Duration: 2 turns from placement. A shooter outside the smoke cannot draw line of sight through it. A unit inside the smoke can fire outward normally. HE detonating on a hex adjacent to the smoke reduces its remaining duration by 1 turn (minimum 0 — smoke dissipates immediately if reduced to 0).

**Tanks as dynamic terrain**

| Tank State | Hex Effect |
|---|---|
| Disabled (HP = 0) | Remains on hex until battle end. Blocks like an obstacle (Light passes at +1 AP). Provides side cover +2. Pushable by Ram ability. |
| Destroyed (HP = −1) | Becomes cold rubble, permanent. Passable at +1 AP. Side cover +2. |
| Ammo detonation | Hex becomes empty (no wreckage). Deals 2 damage to all adjacent units. Chain detonation possible if another ammunition-carrying unit is adjacent and fails its detonation check. |

A Heavy tank standing on a ford blocks the ford. Only Light-class units may pass while the Heavy occupies it.

---

### States and Transitions

#### Fire System State Machine

Ignition sources (all deterministic — no roll):
- A unit with **Fire** status standing on a flammable hex
- Ammo detonation on a flammable Cover hex
- An **HE shell detonating on a dry/flammable forest hex** (always ignites)

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Flammable (forest) | Map placement or prior Cover state | Ignition or external removal | Normal forest Cover properties apply. |
| Burning (turn 0) | Any ignition source on a flammable hex | Automatic after 1 turn | Hex impassable. Blocks fire axis (LOS blocked). −1 HP to all adjacent units each turn. |
| Burning (turn 1) | Automatic from turn-0 burning | Automatic after 1 more turn | Same hazard behavior. **Deterministic spread:** at end of this turn, fire spreads to ALL adjacent Flammable hexes (each enters Burning turn 0). This is the single spread tick — a hex spreads exactly once. |
| Burning (turn 2) | Automatic from turn-1 burning | Automatic after 1 more turn | Same hazard behavior. No further spread. At end of this turn, original hex burns out → Ash. |
| Ash | Original hex burns out at end of turn 2 | Permanent | Open ground. No cover. Not blocked. Cannot reignite. |

Spread timing: deterministic spread resolves at the end of the burning hex's owner's turn (or at end of round for non-owned terrain — implementation detail for turn-structure integration).

#### Building Destruction State Machine

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Building (intact) | Map placement | Direct HE hit (any), OR adjacent ammo detonation | Impassable. Full block. AP ricochets (no penetration). Gunner-Destroyer crew guarantees destruction on direct HE. |
| Building (damaged) | Direct HE hit on intact building | Second direct HE hit, OR Heavy Ram into wall | +2 front armor at wall face. Partial block. Next HE → cold rubble. Heavy Ram → rubble + 1 dmg to unit behind wall. |
| Cold rubble | HE on damaged building, OR adjacent ammo detonation on intact building (skips damaged) | Direct HE hit | Side cover +2. Range −1 through. Passable +1 AP. |
| Burning rubble | HE on cold rubble | 2 turns elapsed | No cover. Full block. Impassable. −1 HP adjacent per turn. Source must be HE on cold rubble, HE on disabled tank, or fire-burned wood — NOT ammo detonation directly. |
| Cold rubble (post-burn) | Burning rubble duration expires | Permanent | Returns to cold rubble state. |

Adjacent ammo detonation on an intact building skips the Damaged state and lands directly in Cold rubble.

#### Flooding State Machine (specific maps only)

Flooding activates only on maps containing a destructible dam (HP 4). The dam is destroyed by 2 direct HE hits or 1 adjacent ammo detonation.

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Dam intact | Map start | 2 direct HE hits OR 1 adjacent ammo detonation | No flooding. Normal Foundation for adjacent hexes. |
| Flood wave 1 | Turn 1 after dam destruction | Automatic at turn 2 | Adjacent hexes (1-row radius) become Mud (+1 AP all classes). |
| Flood wave 2 | Turn 2 after dam destruction | Automatic at turn 3 | Same hexes become Shallow water (Heavy impassable). |
| Flood wave 3 (stable) | Turn 3 after dam destruction | Permanent (rest of battle) | Stabilized. Foundation states remain at Shallow water for affected hexes. |

The flooding state machine modifies Foundation layer states — this is the only mechanic in the system that alters the Foundation layer at runtime. The modification is irreversible within a battle.

---

### Interactions with Other Systems

**Combat System** (`design/gdd/combat-system.md`): Terrain feeds two distinct paths into combat resolution — they must not be confused:

1. **Geometry path (Formulas 4.1/4.2)**: The "Geometry Armor Bonus" values from the Cover table raise `armor_value` in the pen_effective comparison that governs ricochet and glancing-angle outcomes. This affects whether an AP round ricochets or scores a glancing hit, not whether it ultimately penetrates through the rank-margin gate.
2. **Rank-margin gate path (Formula 4.2a)**: Heavy cover types (Trench, Building damaged) grant +1 ArmorRank to the occupant's `armorRank_effective` for Formula 4.2a. This directly hardens the penetration gate. Light cover types (Dense/Sparse forest, Bush, Cold rubble) have an ArmorRank Gate Delta of +0 — they influence ricochet/glancing geometry only.

AP shells cannot be declared against a target behind an intact building wall (full LOS block — not a penetration outcome). Burning rubble and fire hazard deal HP damage directly, bypassing armor entirely (hazard damage is not a shot and does not pass through combat resolution). The combat system reads Cover state from the terrain layer at the moment of resolution. For the canonical penetration gate definition, see `design/gdd/combat-system.md` Formula 4.2a and the design note at Formula 4.2b regarding the ArmorRank delta principle.

**Turn Structure & Combat (Initiative system removed, 2026-07-10):** The per-unit Initiative system was deleted in the IGOUGO migration; terrain no longer feeds any turn-order score. The former terrain initiative modifiers are re-homed: **Road** grants **+1 Max Move** for units on it that round (consumed by `design/gdd/turn-structure.md` Phase 1 Max Move rule); **elevation / downhill (Hill)** feeds the **high-ground line-of-fire** rule — a shot from higher ground may target any tank on the axis, not just the first blocker (owned by `combat-system.md` §3.1); **dense/sparse forest** now **blocks HE & HEAT** along the fire axis while kinetic AP passes (owned by `combat-system.md` §3.1). Forest no longer imposes any turn-order penalty.

**Tank Classes** (`design/gdd/tank-classes.md`): Foundation movement costs are class-gated (Heavy cannot enter Shallow water or Deep water; Light moves through at reduced cost). Cover states interact with class-specific abilities: Heavy Bastion stacks with trench bonus; Ram pushes units into ditches or through walls; Light Smoke launcher generates smoke Cover.

**Turn Structure** (`design/gdd/turn-structure.md`): Terrain ticks (fire spread, smoke dissipation, flood advance, burning rubble countdown) resolve at a defined point in the turn sequence. The exact tick timing (start of round, end of round, or end of the owning unit's activation) must be specified here once turn-structure defines its phase order. Fire spread and building-destruction hazard damage are applied before or after movement/shooting as directed by turn-structure.

**Crew System** (`design/gdd/crew-system.md`): Several terrain interactions are gated on crew abilities. Commander-Fighter (view +1) reveals adjacent minefields. Driver Ace Instinct allows a 1-hex shift before minefield trigger. Driver Off-road Master (re-homed 2026-07-10 after the Initiative removal — see `crew-system.md`) removes the terrain AP movement penalty for this tank on off-road/mud/forest hexes. Gunner-Destroyer guarantees building destruction on a direct HE hit. Heavy Bastion stacks +3 onto the trench's +3 for a cumulative front armor bonus.

---

## Formulas

### Cover Effect on Penetration — Two Paths

Terrain cover feeds combat resolution through two distinct formulas. These paths are independent and must not be conflated.

#### Path A — Geometry Armor Value (Formulas 4.1/4.2 — ricochet/glancing geometry)

```
geometry_armor_value[arc] = base_armor[arc] + cover_geometry_bonus[arc] + crew_geometry_bonus[arc]
```

This value is used as `armor_value` in Formula 4.2 (`penetrates = pen_effective >= armor_value`) solely to determine whether an AP round ricochets (angle >60°) or scores a glancing hit. It is the input to the ricochet/glancing geometry that feeds into Formula 4.2a.

| Variable | Type | Range | Source | Description |
|---|---|---|---|---|
| base_armor[arc] | int | 4–12 | tank-classes.md | Tank's base raw armor value for the arc being hit (front, side, rear). |
| cover_geometry_bonus[arc] | int | 0–3 | Cover state table — "Geometry Armor Bonus" column (this doc) | Ricochet/glancing geometry bonus from active Cover. Applied per arc (e.g., trench +3 all faces, bush +1 side/rear, dense forest +2 all). This value does NOT feed the rank-margin gate (Formula 4.2a). |
| crew_geometry_bonus[arc] | int | 0–3 | crew-system.md | Crew ability raw armor bonus (e.g., Bastion +3 front) for geometry purposes. |

**Expected output range**: 0 to 20 (Heavy front + trench geometry +3 + Bastion geometry +3 = 12 + 3 + 3 = 20).
**Edge case**: If the defender is in a trench but the shot originates from a flanking hex, cover_geometry_bonus[arc] is 0 for that arc — trench bonus applies per-arc based on attack direction, not as a blanket bonus.

#### Path B — ArmorRank Gate Delta (Formula 4.2a — rank-margin penetration gate)

```
armorRank_effective[arc] = base_armorRank + cover_armorRank_delta[arc] + crew_armorRank_delta[arc] − breach_modifier
```

This value is `armorRank_effective` in Formula 4.2a (`rank_margin = gunRank + faceTierBonus − armorRank_effective ≥ 0`). It is the canonical penetration gate. See `design/gdd/combat-system.md` Formula 4.2a.

| Variable | Type | Range | Source | Description |
|---|---|---|---|---|
| base_armorRank | int | 1–3 | tank-classes.md | Tank's per-class ArmorRank (Light 1, Medium 2, Heavy 3). Not per-zone; a single class-level integer. |
| cover_armorRank_delta[arc] | int | 0 or +1 | Cover state table — "ArmorRank Gate Delta" column (this doc) | +1 for heavy cover types (Trench all faces, Building damaged front face only); +0 for all other cover. Only heavy cover types harden the gate. |
| crew_armorRank_delta[arc] | int | 0 or +1 | upgrades-synergies.md / crew-system.md | ArmorRank gate delta from upgrades or crew abilities (e.g., the *Improved Bastion* upgrade grants +1 ArmorRank front while stationary). The base Heavy Bastion passive does NOT contribute here — it is geometry-only. Currently 0 unless such an upgrade/ability is equipped. |
| breach_modifier | int | 0 or −1 | Combat System §3.9 | −1 if the struck face is currently Breached; 0 otherwise. |

**Expected output range**: 0 to 4 from terrain alone (Heavy base 3 + trench +1 = 4 on front arc). The *Improved Bastion* upgrade can add a further +1 (→ 5) in combat resolution; the base Bastion passive contributes only geometry, not a gate delta.
**Edge case**: cover_armorRank_delta[arc] is directional — the trench grants +1 ArmorRank only on arcs where a shot can reach the occupant from outside the trench. A shot from a flanking hex uses that arc's delta, not the front delta.

### Effective Range (Attacker Shooting Through Cover)

```
effective_range = base_range - sum(range_penalty[hex] for each hex on fire_axis)
```

| Variable | Type | Range | Source | Description |
|---|---|---|---|---|
| base_range | int | Defined per gun | tank-classes.md | Maximum range in hexes for this weapon. |
| range_penalty[hex] | int | 0–2 | Cover state table (this doc) | Penalty per intermediate hex on the fire axis that contains range-blocking Cover (dense forest −2, sparse forest −1, cold rubble −1). Only Cover states with a range penalty contribute. |

**Expected output range**: 0 to base_range. Clamp at 0 — a shot with effective range 0 cannot reach any target.
**Edge case**: Smoke screen and burning rubble set LOS blocked = true, which means the shot cannot be taken at all (not a range penalty but a full block). The formula above applies only to non-blocking Cover states.

### AP Cost (Entering a Hex)

```
entry_ap = foundation_cost[class] + cover_cost[cover_state]
```

| Variable | Type | Range | Source | Description |
|---|---|---|---|---|
| foundation_cost[class] | int | 1–3 | Foundation table (this doc) | AP cost to enter this Foundation type for the unit's class. Impassable is represented as 99 (not enterable). |
| cover_cost[cover_state] | int | 0–1 | Cover state table (this doc) | Additional AP cost from Cover (cold rubble +1, disabled tank +1). Most Cover states add 0. |

**Expected output range**: 1 to 4 (normal entry). 99 = impassable.
**Edge case**: Shallow water entry for eligible classes sets foundation_cost to the shallow-water value AND extinguishes any active fire on that hex at 0 additional AP. The fire-extinguishing is a side effect of entry, not an action.

### Fire Spread (deterministic)

```
At the end of a hex's Burning turn 1:
  every orthogonally-adjacent Flammable hex → enters Burning (turn 0).
A hex spreads exactly once (at its turn 1); it does not spread again on turn 2.
```

No roll, no per-hex probability — next turn's fire footprint is fully computable (full-determinism, replaces the former 50%-per-hex D6 spread). Because spread is now certain, bound wildfire via forest layout and the `fire_spread_delay` knob.

### Minefield Trigger Resolution (deterministic)

```
On entry (unless Driver Ace Instinct dodges):
  entering unit takes mine_damage (default 3).   // no roll
  overkill of a live-rack tank → Ammo Detonation (universal rule, combat-system §3.7).
  hex → cold rubble; minefield Cover removed.
```

Driver Ace Instinct: if triggered, unit shifts 1 hex before trigger resolution. If the shift exits the minefield hex, no detonation occurs.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|---|---|---|
| Unit pushed into Deep water | Instant destroy, regardless of HP or armor. | Deep water is categorically fatal — preserves tactical weight of the terrain type. |
| Fire spread to Rocky Foundation | Fire cannot ignite Rocky hexes (non-flammable Foundation). Deterministic spread skips Rocky hexes. | Foundation non-flammability is a property of the ground, not the Cover on it. |
| Fire spread to Sand/Wasteland | Cannot ignite — non-flammable. | Same rule as Rocky. |
| Ammo detonation on intact building | Skips Damaged state; becomes Cold rubble directly. | Ammo detonation is a mass-damage event, not a precision HE hit. |
| HE on cold rubble | Becomes Burning rubble (2-turn hazard). | Cold rubble contains combustible debris that HE can set alight. |
| Ammo detonation → Burning rubble? | No. Ammo detonation does NOT produce burning rubble; it produces an empty hex or cold rubble depending on source. | Burning rubble has a specific source list; ammo detonation skips it. |
| Smoke adjacent to fire | HE on adjacent hex reduces smoke duration by 1 (as stated). Fire spread reaching a smoke hex replaces smoke with Burning — the smoke is consumed by the fire. | Layering precedence: fire state overwrites smoke state. |
| Unit inside smoke when smoke dissipates | Unit is now on an open hex. No additional effect. | Smoke dissipation is a passive expiration, not a damaging event. |
| Fire reaches deep water edge | No spread into deep water (impassable, non-flammable). Fire stops at the shoreline. | Deep water does not have Cover or Foundation flammability. |
| Heavy on ford when flood wave 2 arrives | Flood changes Foundation to Shallow water. Heavy is now on an impassable Foundation. Game must resolve: Heavy is displaced to the nearest passable hex (pushed by flood). | Flood arrival forcing a displacement is the intended tactical threat of flooding. Exact push-resolution order defers to turn-structure tick timing. |
| Building destroyed while unit is adjacent — cover bonus used this turn | Cover bonus applies at shot resolution time. If building transitions mid-turn before the shot resolves, use the state at resolution, not at shot declaration. | Determinism: state at resolution is always the canonical state. |
| Minefield on Rocky Foundation | Mines can be placed on any passable Foundation. Rocky is passable. Mines work normally. | Foundation non-flammability does not affect minefield placement or triggering. |
| Two cover sources on same hex (e.g., smoke placed on trench) | Both layers apply simultaneously. Smoke adds full LOS block; trench adds its geometry bonus (+3 to armor_value for Formulas 4.1/4.2) and its ArmorRank gate delta (+1 ArmorRank for Formula 4.2a) to the occupant. The unit inside gets both benefits — can fire out (trench has no shot penalty; smoke interior rule allows firing out). | Two-layer model is explicit: Cover states do not replace each other unless a state machine transition specifies it. |
| Burning rubble expires on a ford | Returns to cold rubble (cover layer). Foundation remains ford. The hex is passable at +1 AP and the ford's strategic properties (blockable by Heavy) are restored. | Foundation layer is never modified by Cover-layer transitions except flooding. |
| Chain ammo detonation loop | Each detonation checks adjacent units independently. There is no cap on chain length, but each unit detonates at most once per event chain. Track which units have already detonated to prevent infinite recursion. | Deterministic resolution requires an explicit visited-set for the chain. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|---|---|---|
| `design/gdd/combat-system.md` | Combat depends on Terrain | Terrain provides two distinct cover modifier types to combat resolution: (1) **Geometry armor bonuses** (Cover table "Geometry Armor Bonus" column) that feed Formula 4.1/4.2 ricochet/glancing-angle geometry as `armor_value`; (2) **ArmorRank gate deltas** (Cover table "ArmorRank Gate Delta" column) that adjust `armorRank_effective` in Formula 4.2a — only Trench (+1 all faces) and Building damaged (+1 front face) provide a non-zero gate delta. Terrain also provides: range_penalty values, the AP LOS-block rule for intact building walls, and push-destination properties: anti-tank ditch `stuck_turns` (2) causes a pushed unit to become stuck for 2 turns; cliff and deep-water destinations trigger instant-destroy; trench destination applies a push-weight modifier; minefield destination triggers minefield detonation. Data dependency. |
| `design/gdd/tank-classes.md` | Terrain depends on Tank Classes | Foundation movement-cost tables are keyed per class (Light, Medium, Heavy). Class identity is required to resolve entry AP cost and impassability. |
| `design/gdd/turn-structure.md` | Terrain depends on Turn Structure | Terrain ticks (fire spread, smoke countdown, burning-rubble countdown, flood advance) need a defined phase within the turn to execute. Terrain is a Rule dependency on turn-structure's phase ordering. |
| `design/gdd/crew-system.md` | Terrain depends on Crew System | Several terrain interactions are conditioned on crew abilities: Commander-Fighter mine detection, Driver Ace Instinct evasion, Driver Off-road Master removes terrain AP movement penalty, Gunner-Destroyer guaranteed building destruction, Heavy Bastion trench stack. |

---

## Tuning Knobs

All values below must reside in `assets/data/terrain.json` (or equivalent external data file). No terrain numeric values may be hardcoded in implementation.

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|---|---|---|---|---|---|
| `fire_spread_delay` | spread at burn turn 1 | turn 1–2 | Feel | Spread sooner (turn 1) = faster, more aggressive deterministic wildfire; forest becomes higher-risk. | Spread later (turn 2) = slower, more containable; forest is more reliable cover. Deterministic — no probability. |
| `mine_damage` | 3 | 2–5 | Gate | Mines hit harder; entering a minefield is more punishing (and more likely to overkill→detonate). | Mines are a softer deterrent; minefields shape movement less. |
| `fire_spread_turns` | 2 (burn-out after turn 2) | 1–3 | Gate | Fire blocks fire axis longer; more sustained area denial. | Fire burns out faster; less area denial, lower punishment for late movement. |
| `burning_rubble_duration` | 2 turns | 1–3 | Gate | Longer hazard window; more punishment for adjacent units. | Shorter window; burning rubble becomes a brief inconvenience. |
| `burning_rubble_adjacent_damage` | −1 HP/turn | 1–2 | Curve | Higher attrition pressure on adjacent units; incentivizes disengaging from rubble. | Lower pressure; burning rubble is more of a positioning cost than a damage source. |
| `fire_hazard_adjacent_damage` | −1 HP/turn | 1–2 | Curve | Burning hexes are more dangerous; units caught adjacent take more attrition. | Units can stay adjacent longer without significant HP loss. |
| `trench_armor_bonus` | +3 all faces | 2–4 | Curve | Trench becomes harder to defeat frontally; positional play is more dominant. | Trench is less decisive; units do not need to invest heavily in flanking trench occupants. |
| `smoke_duration` | 2 turns | 1–3 | Gate | Smoke provides longer denial windows; Light smoke-launcher becomes stronger. | Smoke is shorter-lived; tactical smoke use becomes more precise and less forgiving. |
| `flood_wave_interval` | 1 turn per wave | 1–2 | Gate | Longer interval gives players more time to react and reposition before flooding. | Faster flooding; dam destruction has more immediate and severe consequences. |
| `dam_hp` | 4 | 3–6 | Gate | Dam is harder to destroy; requires more deliberate investment from attacker. | Dam is more fragile; flooding is an easier-to-activate mechanic. |
| `dense_forest_armor_bonus` | +2 all faces | 1–3 | Curve | Forest is more protective; forces heavier investment in suppression before assault. | Forest is less meaningful as concealment-vs-exposure trade-off. |
| `bush_armor_bonus` | +1 side/rear | 1–2 | Curve | Bush becomes a more significant rear-arc protection. | Bush is minimal cover; silhouette fog is its primary value. |

---

## Acceptance Criteria

### Functional Criteria

- [ ] Each hex correctly stores and returns its Foundation state and Cover state as independent, non-overwriting values.
- [ ] Foundation states do not change during battle except via flooding mechanics on flood-enabled maps.
- [ ] Cover state transitions follow the state machine tables exactly: building intact → damaged → cold rubble → burning rubble → cold rubble; forest → burning (turn 0) → burning (turn 1) → burning (turn 2) → ash.
- [ ] Fire spreads **deterministically**: at the end of a hex's burn turn 1, every adjacent Flammable hex enters Burning (turn 0); a hex spreads exactly once. No roll.
- [ ] Flood advances exactly one wave per turn after dam destruction, reaching stability at turn 3.
- [ ] Minefield entry deals a **deterministic** `mine_damage` (default 3) to the entering unit — no roll; an overkill of a live-rack tank triggers an Ammo Detonation (universal rule).
- [ ] After minefield detonation, the hex becomes cold rubble.
- [ ] Smoke full-blocks LOS for shooters outside; units inside can fire out. HE adjacent reduces duration by 1 turn.
- [ ] Disabled tank (HP = 0) blocks the hex (Light passes at +1 AP), provides side cover +2, and is pushable. Destroyed tank (HP = −1) becomes cold rubble, permanent.
- [ ] Ammo detonation leaves an empty hex, deals 2 damage to adjacent units, and can chain.
- [ ] Chain ammo detonation does not re-trigger units that have already detonated in the same chain.
- [ ] Deep water entry kills any unit instantly regardless of HP.
- [ ] Shallow water and ford entry extinguish active fire at 0 additional AP.
- [ ] Heavy on a ford blocks it; only Light-class passes (at +1 AP).
- [ ] All numeric values are read from external data files; no terrain constants are hardcoded.

### Experiential Criteria

- [ ] In playtesting, players correctly predict fire spread behavior after observing one full fire event (no rulebook lookup required on second encounter).
- [ ] Players voluntarily use burning-forest denial as a tactical tool within the first five sessions, without being prompted by a tutorial.
- [ ] The Heavy + trench + Bastion front-immune state is recognized as a legitimate power position by opponents, who attempt to flank rather than frontally attack — indicating the design communicates its logic correctly.
- [ ] No playtester uses the phrase "I didn't know that was there" in reference to a terrain hazard other than a minefield. Minefields are the single intentionally-hidden terrain element; all others should be readable on screen.
- [ ] Flooding feels like a strategic event players can react to, not an arbitrary punishment — at least one player per session attempts to destroy or protect the dam as a deliberate objective.
- [ ] Smoke use by Light tanks is attempted by players within the first three sessions without instruction, indicating the smoke-as-tool fantasy is communicated visually.

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|---|---|---|---|
| Cover geometry bonus feeds ricochet/glancing geometry | `design/gdd/combat-system.md` | "Geometry Armor Bonus" from Cover table → `armor_value` in Formulas 4.1/4.2 (ricochet/glancing only; not the penetration gate) | Data dependency |
| Cover ArmorRank gate delta hardens penetration gate | `design/gdd/combat-system.md` | "ArmorRank Gate Delta" from Cover table → `armorRank_effective` in Formula 4.2a (Trench +1, Building damaged +1 front only) | Rule dependency |
| Intact building wall blocks AP acquisition (LOS block, not penetration outcome) | `design/gdd/combat-system.md` | AP shot declaration illegal when target is behind intact building wall (full LOS block state) | Rule dependency |
| Hazard damage bypasses armor | `design/gdd/combat-system.md` | HP damage application path (direct, non-shot) | Rule dependency |
| Road → Max Move; forest → HE/HEAT block; hill → line-of-fire | `design/gdd/turn-structure.md`, `design/gdd/combat-system.md` | Re-homed terrain modifiers (Initiative system removed) | Rule dependency |
| Foundation AP costs keyed per class | `design/gdd/tank-classes.md` | Class identity (Light, Medium, Heavy) and base stats | Rule dependency |
| Heavy + Bastion trench armor stack | `design/gdd/tank-classes.md` | Heavy class base front armor value (12) | Data dependency |
| Crew system ability — Commander-Fighter mine detection | `design/gdd/crew-system.md` | Commander-Fighter view +1 radius rule | Rule dependency |
| Crew system ability — Driver Ace Instinct minefield evasion | `design/gdd/crew-system.md` | Driver Ace Instinct 1-hex pre-trigger shift | Rule dependency |
| Crew system ability — Driver Off-road Master | `design/gdd/crew-system.md` | Removes terrain AP movement penalty on off-road/mud/forest hexes | Rule dependency |
| Crew system ability — Gunner-Destroyer building guarantee | `design/gdd/crew-system.md` | Guaranteed destruction on direct HE | Rule dependency |
| Heavy Bastion class passive bonus | `design/gdd/tank-classes.md` | Bastion +3 front armor | Data dependency |
| Terrain ticks resolve within turn phases | `design/gdd/turn-structure.md` | Phase ordering for terrain tick execution | Rule dependency |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|---|---|---|---|
| At what point in the turn phase order do terrain ticks resolve (fire spread, smoke countdown, flood advance)? | game-designer + turn-structure author | Before turn-structure.md is approved | Depends on turn-structure.md phase definition. |
| Is the flood displacement rule (Heavy pushed off a newly-impassable hex) a push to nearest passable, or does it trigger as a "death" event if no adjacent passable hex exists? | game-designer | Before flooding is implemented | Likely nearest-passable, but edge cases at map edges need explicit ruling. |
| Does burning forest fire axis block apply to both ranged shots AND spotting/detection, or only to ranged shots? | game-designer | Before combat-system.md is finalized | Source material says "blocks fire axis" — ambiguous whether detection is included. |
