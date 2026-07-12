# Terrain System

> **Status**: In Review
> **Author**: game-designer
> **Last Updated**: 2026-07-12
> **Last Verified**: 2026-07-12
> **Implements Pillar**: Depth Without Complexity
> **Last Reconciled**: 2026-07-12 — Phase 1 sync with the post-IGOUGO / 4-ammo combat model. Forest reworked: **single `Forest` cover type** (Dense/Sparse collapsed), **no armor bonus** (neither geometry nor gate), **does not block LOS**; its role is now an **HE/HEAT travel screen** (kinetic AP/APFSDS pass; HE detonates and HEAT fuzes on the canopy) plus fire fuel. Burning forest is now **passable** (fire damage only on the burning hex, via the Fire status; no adjacent-hex chip) and spreads as a **self-terminating wavefront** (every burning hex ignites adjacent forest each turn until it turns to Ash; non-flammable Foundation and Ash act as firebreaks). Flood no longer displaces units (Stranded rule). Terrain ticks explicitly resolve in Turn Structure **Phase 2**. Vision and shot-LOS share one blocker set. **Foundation layer reworked (same day):** trimmed to six types — Solid, Road, Sand/Wasteland, Shallow water, Deep water, and a newly-formalized **Hill / Elevation** (high-ground line-of-fire + flood refuge). **Mud, Ford, and Rocky removed.** No class is terrain-blocked except Deep water (impassable to all); class movement identity is now a **Light-scout discount** (Light pays 1 AP on Sand/Shallow/Hill vs 2 for others; +1 extra Max Move on Road). Shallow water is passable to all classes. Flooding reworked: a rising front converts non-Hill low ground to Shallow → Deep water; Hills never flood; the Stranded rule is void. Driver Off-road Master crew skill removed (no target left; deferred to skills rework). Prior 2026-06-06 reconcile (geometry/gate cover split) still holds for the remaining cover types (Trench, Building damaged, Bush, Cold rubble).

## Summary

Terrain defines the physical and tactical properties of every hex on the battlefield. Each hex carries two independent layers — a permanent Foundation (ground type) and a dynamic Cover (destructible, burnable, or placed objects) — that together determine movement cost, armor bonus, line-of-sight blocking, and hazard damage. This layered model lets fire consume a forest without altering the ground underneath, preserving tactical legibility while supporting emergent battlefield transformation.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None`

---

## Overview

Every hex in Iron Hex is described by two independent layers that the player reads and manipulates throughout a match. The **Foundation layer** is set at map creation and never changes: it defines whether ground is solid, road, sandy, shallow or deep water, or elevated (a hill), controlling movement cost and whether a hex can be entered at all. The **Cover layer** is dynamic: forests burn to ash, buildings collapse through a two-step destruction sequence, smoke dissipates after two turns, and flooding advances as a rising front when a dam is destroyed. Tanks themselves can become improvised terrain when disabled or destroyed. The two layers interact — a flaming hex blocks fire-axis lines of sight regardless of the Foundation beneath it — but neither layer overwrites the other, keeping every terrain state deterministic and fully readable by an attentive player.

---

## Player Fantasy

The player should feel like a field commander who reads the land as a weapon. Forests are not scenery; they are HE/HEAT screens (explosive and shaped-charge rounds detonate on the canopy while kinetic penetrators punch through) and fire fuel that can be turned into an advancing, self-terminating wall of flame to deny a corridor. Buildings are not obstacles; they are fortresses that can be shelled into rubble and then rubble into burning cages. Water is not decoration; deep water is instantly fatal, shallow water is a free fire-extinguisher the nimble Light crosses for a single AP, and a burst dam turns the low ground into a rising drowning-field that spares only the hills. High ground is a weapon of its own: from a hill a gunner fires over the tanks in front to pick any target on the line.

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

> **Design model (reworked 2026-07-12):** the Foundation layer no longer **blocks** any class except via **Deep water** (impassable to all). Instead, movement identity is expressed as a **Light-scout discount**: the Light pays **1 AP** on every drag Foundation (Sand, Shallow water, Hill) where Medium/Heavy pay **2 AP**, and gets **+1 extra Max Move on Road**. No terrain punishes the Heavy specifically (the former Mud +2 and Shallow/Ford Heavy-barriers are removed). The result: any class can reach anywhere (bar Deep water), but the Light gets there faster — a clean "terrain-fluid scout" identity, with Medium/Heavy deliberately baseline (Medium's edge is the free ammo switch; the Heavy's is armor, not mobility).

| Foundation | Light AP | Medium AP | Heavy AP | Notes |
|---|---|---|---|---|
| Solid ground | 1 | 1 | 1 | Baseline. |
| Road | 1 | 1 | 1 | Paved surface. **+1 Max Move** for any unit on Road that round; **Light gains an additional +1 (total +2)** — the scout exploits roads best. Consumed by `design/gdd/turn-structure.md` Phase 1 Max Move rule. Non-flammable, non-floodable, no cover. |
| Sand / Wasteland | **1** | 2 | 2 | Off-road drag: Medium/Heavy pay +1; **Light pays 1 (scout discount)**. Non-flammable → firebreak. No cover from Foundation. (All classes are tracked — no wheeled split.) |
| Shallow water | **1** | 2 | 2 | Passable to **all classes** (the former Heavy-impassable barrier is removed). **Light pays 1 (scout discount)**. Entry **extinguishes active fire** on the entering tank at 0 additional AP. Non-flammable → firebreak. Produced by flooding (wave 1). |
| Deep water | X | X | X | **Impassable to all.** Any unit pushed into — or caught by advancing flood on — a Deep-water hex is **instantly destroyed**. Produced by flooding (wave 2). |
| Hill / Elevation | **1** | 2 | 2 | **High ground.** Grants the **high-ground line-of-fire** rule: a shot fired from a Hill may target *any* tank along the axis, not just the first blocker (owned by `combat-system.md` §3.1). Climb cost 2 AP (**Light pays 1**). Non-flammable → firebreak. **Never floods** — a dry island / refuge during flooding. No cover bonus by itself. |

**Cover layer — properties**

> **Penetration model note**: The "Geometry Armor Bonus" column feeds Formula 4.1/4.2 ricochet/glancing-angle geometry only (it raises the `armor_value` used in the pen_effective comparison that determines ricochet and glancing outcomes). It does **not** alter the rank-margin gate (Formula 4.2a). Terrain effects that harden the gate must be expressed as an **ArmorRank Gate Delta** (+1 ArmorRank to the occupant for Formula 4.2a). Heavy cover types (Trench, Building damaged) grant +1 ArmorRank (gate); all other cover types are geometry-only. See `design/gdd/combat-system.md` Formula 4.2a for the canonical penetration gate.

| Cover State | Geometry Armor Bonus (Formulas 4.1/4.2 only) | ArmorRank Gate Delta (Formula 4.2a) | Range Penalty Through | Blocks LOS | Passable | Hazard | Notes |
|---|---|---|---|---|---|---|---|
| None (open) | +0 all | +0 | 0 | No | Yes | None | Default. |
| Forest | +0 | +0 | 0 | No | Yes | None | Combustible. **HE/HEAT travel screen**: HE detonates (and ignites) on the canopy and HEAT fuzes on the trees, so neither reaches a target on the far side of a forest hex along the fire axis; **kinetic AP & APFSDS pass unaffected** (see `combat-system.md` §3.1). **Grants no armor** (neither ricochet/glancing geometry nor the gate) and **does not block LOS** — a unit in forest is fully visible and gains no cover. A single `Forest` cover type (the former Dense/Sparse split was collapsed 2026-07-12 once the armor and range-penalty differentiators were removed). |
| Bush | +1 side/rear only | +0 (geometry-only) | 0 | No | Yes | None | Non-flammable. Hides unit silhouette (intention fog). Raises ricochet/glancing armor_value on side/rear arcs only; does not harden the penetration gate. |
| Building (intact) | — | — | — | Full block | No | None | HE-destructible. AP shells cannot acquire a target behind an intact wall (full LOS block); the wall does not produce a penetration outcome — it is a shot-illegal state, not a ricochet. |
| Building (damaged) | +2 front (at wall face only) | +1 front (at wall face only) | Partial block | Partial | No | None | Grants +1 ArmorRank to the gate for shots into the wall face. Also raises geometry armor_value by +2 for ricochet/glancing. Next HE hit → cold rubble. Heavy Ram into wall → rubble + 1 dmg to unit behind. |
| Cold rubble | +2 side | +0 (geometry-only) | −1 | No | Yes (+1 AP) | None | Passable at +1 AP cost. Raises ricochet/glancing armor_value on side arcs; does not harden the penetration gate. |
| Burning rubble | +0 | +0 | — | Full block | Yes | Fire status on end-of-turn | **Passable** (aligned to the unified fire principle, 2026-07-12). Full LOS block (shots + spotting). Driving through is safe; a unit that **ends its turn** here gains the **Fire** status — no adjacent-hex chip. `burning_rubble_duration` (default 2) turns, then → cold rubble. Sources: HE on cold rubble, HE on disabled tank, fire-burned wood. NOT ammo detonation. |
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

---

### States and Transitions

#### Fire System State Machine

Ignition sources (all deterministic — no roll):
- A unit with **Fire** status standing on a flammable (forest) hex
- Ammo detonation on a flammable Cover hex
- An **HE shell detonating**, or a **HEAT round fuzing**, on a forest hex (both always ignite — this is the same canopy-detonation that makes forest an HE/HEAT screen; kinetic AP/APFSDS pass without igniting)

**Damage model (revised 2026-07-12):** a burning hex is now **passable** and deals **no adjacent-hex hazard**. Fire harms only a unit that **ends its turn on the burning hex** — that unit gains the **Fire** status (`combat-system.md` §3.4: −1 HP/turn, extinguished by entering shallow water). **Driving *through* a burning hex without ending on it is safe.** The former "−1 HP to all adjacent units" perimeter chip is removed; the burning hex's area denial is carried by its full LOS block plus the advancing wavefront.

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Flammable (forest) | Map placement or prior Cover state | Ignition or external removal | Normal `Forest` cover properties apply (HE/HEAT screen; no armor; no LOS block). |
| Burning (turn 0) | Any ignition source on a flammable hex | Automatic after 1 turn | **Passable.** **Full LOS block** — neither shots nor spotting cross a burning hex (shared blocker set, §1.4). A unit that ends its turn here gains the **Fire** status. At end of this turn: ignite every orthogonally-adjacent Flammable forest hex (they enter Burning turn 0 next turn). |
| Burning (turn 1) | Automatic from turn-0 burning | Automatic after 1 more turn | Same behavior. Ignites adjacent Flammable forest again at end of turn (already-burning / Ash / non-flammable hexes are unaffected, so the front advances exactly one ring per turn). |
| Burning (turn 2) | Automatic from turn-1 burning | Automatic after `fire_spread_turns` (default 2) | Same behavior. At end of this turn the original hex burns out → **Ash**. |
| Ash | Original hex burns out after `fire_spread_turns` | Permanent | Open ground. No cover. Not blocked. **Cannot reignite** — Ash is a firebreak. |

**Self-terminating wavefront:** each burning hex re-ignites its neighbors every turn until it turns to Ash, but Ash and non-flammable Foundation (Road, Sand/Wasteland, water) **never ignite**. The fire therefore advances as a one-ring-per-turn front through contiguous forest and dies when it reaches the forest boundary, a firebreak, or the trailing edge of its own Ash. The full burn footprint is deterministically computable from the initial ignition, forest layout, and `fire_spread_turns`.

Spread timing: all fire ticks (ignition of neighbors, burn-counter advance, burn-out → Ash) resolve in **Turn Structure Phase 2 (End-of-Turn Effects)** — there is no per-unit "owner's turn" under IGOUGO (`turn-structure.md` Phase 2 owns the ordering; Terrain owns the per-effect rules).

#### Building Destruction State Machine

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Building (intact) | Map placement | Direct HE hit (any), OR adjacent ammo detonation | Impassable. Full block. AP ricochets (no penetration). Gunner-Destroyer crew guarantees destruction on direct HE. |
| Building (damaged) | Direct HE hit on intact building | Second direct HE hit, OR Heavy Ram into wall | +2 front armor at wall face. Partial block. Next HE → cold rubble. Heavy Ram → rubble + 1 dmg to unit behind wall. |
| Cold rubble | HE on damaged building, OR adjacent ammo detonation on intact building (skips damaged) | Direct HE hit | Side cover +2. Range −1 through. Passable +1 AP. |
| Burning rubble | HE on cold rubble | `burning_rubble_duration` turns elapsed | No cover. **Full LOS block** (shots + spotting). **Passable** — driving through is safe; a unit that **ends its turn** here gains the **Fire** status (no adjacent-hex chip — unified fire principle, 2026-07-12). Source must be HE on cold rubble, HE on disabled tank, or fire-burned wood — NOT ammo detonation directly. |
| Cold rubble (post-burn) | Burning rubble duration expires | Permanent | Returns to cold rubble state. |

Adjacent ammo detonation on an intact building skips the Damaged state and lands directly in Cold rubble.

#### Flooding State Machine (specific maps only)

Flooding activates only on maps containing a destructible dam (HP 4). The dam is destroyed by 2 direct HE hits or 1 adjacent ammo detonation. Once destroyed, water advances outward from the dam as a **rising front** — one ring of hexes per turn — converting the low ground to water. **Hill / Elevation hexes never flood** (they stand above the waterline as dry refuges); every other non-Hill hex the front reaches is converted.

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Dam intact | Map start | 2 direct HE hits OR 1 adjacent ammo detonation | No flooding. Normal Foundation. |
| Flood front — Shallow (telegraph) | The advancing front reaches a non-Hill hex (one ring further from the dam each turn) | Automatic next turn → Deep | That hex becomes **Shallow water** (Light 1 AP / others 2; extinguishes fire). One-turn warning that Deep water is coming. Hill hexes in the ring are skipped and stay dry. |
| Flood front — Deep (lethal) | The turn after a hex became Shallow | Permanent | That hex becomes **Deep water** — impassable; any tank still on it is **instantly destroyed** (deep-water rule). |
| Front stabilized | The front reaches the map / flood-zone edge | Permanent | No further advance. Final state: Deep water across the flooded low ground, Shallow at the outermost (last-reached) ring, Hills dry throughout. |

The flooding state machine modifies Foundation layer states — the only mechanic that alters the Foundation layer at runtime. The modification is irreversible within a battle. `flood_wave_interval` (default 1 ring/turn) governs the front speed. **Tactical intent:** the instant the dam bursts, every tank on the low ground is on a countdown to reach a Hill or leave the zone before its hex turns to Deep water. The former "Stranded" rule is void — under the new all-class passability there is no shallow-water trap; the flood threat is now the lethal Deep-water conversion. This makes Hills the flood-map refuge and the dam a deliberate attack/defend objective.

---

### Interactions with Other Systems

**Combat System** (`design/gdd/combat-system.md`): Terrain feeds two distinct paths into combat resolution — they must not be confused:

1. **Geometry path (Formulas 4.1/4.2)**: The "Geometry Armor Bonus" values from the Cover table raise `armor_value` in the pen_effective comparison that governs ricochet and glancing-angle outcomes. This affects whether an AP round ricochets or scores a glancing hit, not whether it ultimately penetrates through the rank-margin gate.
2. **Rank-margin gate path (Formula 4.2a)**: Heavy cover types (Trench, Building damaged) grant +1 ArmorRank to the occupant's `armorRank_effective` for Formula 4.2a. This directly hardens the penetration gate. Light cover types (Bush, Cold rubble) have an ArmorRank Gate Delta of +0 — they influence ricochet/glancing geometry only. **Forest grants no cover at all** (neither geometry nor gate); it feeds combat solely as an HE/HEAT travel screen along the fire axis (kinetic AP/APFSDS pass).

AP shells cannot be declared against a target behind an intact building wall (full LOS block — not a penetration outcome). The **Fire** status (applied by burning rubble / burning forest to a unit ending its turn on the hex) deals HP damage directly, bypassing armor entirely (status damage is not a shot and does not pass through combat resolution). The combat system reads Cover state from the terrain layer at the moment of resolution. For the canonical penetration gate definition, see `design/gdd/combat-system.md` Formula 4.2a and the design note at Formula 4.2b regarding the ArmorRank delta principle.

**Turn Structure & Combat (Initiative system removed, 2026-07-10):** The per-unit Initiative system was deleted in the IGOUGO migration; terrain no longer feeds any turn-order score. The former terrain initiative modifiers are re-homed: **Road** grants **+1 Max Move** for units on it that round (consumed by `design/gdd/turn-structure.md` Phase 1 Max Move rule); **elevation / downhill (Hill)** feeds the **high-ground line-of-fire** rule — a shot from higher ground may target any tank on the axis, not just the first blocker (owned by `combat-system.md` §3.1); **forest** is an **HE/HEAT travel screen** — HE and HEAT do not pass through a forest hex along the fire axis (HE detonates, HEAT fuzes on the canopy) while kinetic **AP & APFSDS pass unaffected** (owned by `combat-system.md` §3.1). Forest grants no armor and no turn-order penalty.

**Tank Classes** (`design/gdd/tank-classes.md`): Foundation movement no longer blocks any class except **Deep water** (impassable to all). Movement identity is a **Light-scout discount** — the Light pays 1 AP where Medium/Heavy pay 2 on every drag Foundation (Sand, Shallow water, Hill) and gains +1 extra Max Move on Road. Medium/Heavy are deliberately baseline. Cover states interact with class-specific abilities: Heavy Bastion stacks with trench bonus; Ram pushes units into ditches or through walls; Light Smoke launcher generates smoke Cover.

**Turn Structure** (`design/gdd/turn-structure.md`): All terrain ticks (fire ignition/spread and burn-out, smoke dissipation, burning-rubble countdown, flood-wave advance) resolve in **Phase 2 — End-of-Turn Effects**, after both side-phases and before Phase 3 (new round). Turn Structure owns the phase ordering; Terrain owns the per-effect rules. Under IGOUGO there is no per-unit "owning-tank turn" for un-owned board terrain — every tick is a Phase-2 end-of-round event (`turn-structure.md` rule 15 / Phase 2, dependency table). A tank that extinguished its own Fire during its activation is no longer burning when Phase 2 resolves; independent fire spread to adjacent forest still occurs.

**Crew System** (`design/gdd/crew-system.md`): Several terrain interactions are gated on crew abilities. Commander-Fighter (view +1) reveals adjacent minefields. Driver Ace Instinct allows a 1-hex shift before minefield trigger. Gunner-Destroyer guarantees building destruction on a direct HE hit. Heavy Bastion stacks +3 onto the trench's +3 for a cumulative front armor bonus. *(The former Driver Off-road Master — "remove terrain AP movement penalty" — is removed 2026-07-12; with Mud gone, forest penalty-free, and terrain no longer class-gating movement, it had no target. Any replacement Driver skill is deferred to the skills rework — see `crew-system.md`.)*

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
| cover_geometry_bonus[arc] | int | 0–3 | Cover state table — "Geometry Armor Bonus" column (this doc) | Ricochet/glancing geometry bonus from active Cover. Applied per arc (e.g., trench +3 all faces, bush +1 side/rear, cold rubble +2 side). **Forest contributes 0** — it grants no armor. This value does NOT feed the rank-margin gate (Formula 4.2a). |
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
| range_penalty[hex] | int | 0–1 | Cover state table (this doc) | Penalty per intermediate hex on the fire axis that contains range-blocking Cover (**cold rubble −1**). **Forest contributes 0** — kinetic AP/APFSDS pass unaffected, and HE/HEAT do not pass forest at all (they detonate/fuze on the canopy, so there is no reduced-range shot through forest to penalize). Only Cover states with a range penalty contribute. |

**Expected output range**: 0 to base_range. Clamp at 0 — a shot with effective range 0 cannot reach any target.
**Edge case**: Smoke screen and burning rubble set LOS blocked = true, which means the shot cannot be taken at all (not a range penalty but a full block). The formula above applies only to non-blocking Cover states.

### AP Cost (Entering a Hex)

```
entry_ap = foundation_cost[class] + cover_cost[cover_state]
```

| Variable | Type | Range | Source | Description |
|---|---|---|---|---|
| foundation_cost[class] | int | 1–2 | Foundation table (this doc) | AP cost to enter this Foundation type for the unit's class. Light pays 1 on drag Foundation (Sand/Shallow/Hill) where Medium/Heavy pay 2. Deep water is impassable, represented as 99 (not enterable). |
| cover_cost[cover_state] | int | 0–1 | Cover state table (this doc) | Additional AP cost from Cover (cold rubble +1, disabled tank +1). Most Cover states add 0. |

**Expected output range**: 1 to 3 (normal entry). 99 = impassable (Deep water only).
**Edge case**: Shallow water is enterable by **all classes** (Light 1 AP, Medium/Heavy 2). Entry extinguishes any active fire **on the entering tank** at 0 additional AP — a side effect of entry, not an action. Deep water cannot be entered voluntarily; a unit pushed or flooded onto it is destroyed.

### Fire Spread (deterministic)

```
At the end of EACH of a burning hex's turns (turn 0 .. fire_spread_turns):
  every orthogonally-adjacent Flammable(forest) hex → enters Burning (turn 0) next turn.
  (Hexes that are already Burning, Ash, or non-flammable Foundation do not ignite.)
A burning hex advances its own burn counter each turn; at fire_spread_turns it → Ash.
```

No roll, no per-hex probability. Because already-burning / Ash / non-flammable hexes cannot re-ignite, the front advances exactly **one ring per turn** and the whole event is a **self-terminating wavefront**: it stops at the forest boundary, at any firebreak (Road, Sand, water), and behind itself as its own hexes turn to Ash. The full footprint is deterministically computable from the ignition hex, forest layout, and `fire_spread_turns` (full-determinism, replaces the former 50%-per-hex D6 spread). Bound wildfire via forest connectivity on the map and the `fire_spread_turns` knob.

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
| Fire spread to Sand/Wasteland (or any non-flammable Foundation) | Cannot ignite — non-flammable Foundation acts as a firebreak; deterministic spread skips it. | Foundation non-flammability is a property of the ground, not the Cover on it. |
| Ammo detonation on intact building | Skips Damaged state; becomes Cold rubble directly. | Ammo detonation is a mass-damage event, not a precision HE hit. |
| HE on cold rubble | Becomes Burning rubble (2-turn hazard). | Cold rubble contains combustible debris that HE can set alight. |
| Ammo detonation → Burning rubble? | No. Ammo detonation does NOT produce burning rubble; it produces an empty hex or cold rubble depending on source. | Burning rubble has a specific source list; ammo detonation skips it. |
| Smoke adjacent to fire | HE on adjacent hex reduces smoke duration by 1 (as stated). Fire spread reaching a smoke hex replaces smoke with Burning — the smoke is consumed by the fire. | Layering precedence: fire state overwrites smoke state. |
| Unit inside smoke when smoke dissipates | Unit is now on an open hex. No additional effect. | Smoke dissipation is a passive expiration, not a damaging event. |
| Fire reaches deep water edge | No spread into deep water (impassable, non-flammable). Fire stops at the shoreline. | Deep water does not have Cover or Foundation flammability. |
| Tank on a hex the flood front reaches | The hex becomes **Shallow water** this turn (passable, extinguishes fire — a one-turn warning), then **Deep water** next turn. A tank still on the hex when it converts to Deep water is **instantly destroyed**. The flood never displaces or teleports anyone; it only converts Foundation. | The Shallow-water turn is the telegraphed escape window: drive to a Hill (never floods) or out of the zone. Ignoring the warning is a lethal positional mistake, not an arbitrary punishment. |
| Tank on a Hill when the flood front passes | The Hill hex **never floods** — the tank is safe and dry regardless of how far the surrounding water rises. | Hills are the intended flood refuge; reaching one is the counterplay to a burst dam. |
| Building destroyed while unit is adjacent — cover bonus used this turn | Cover bonus applies at shot resolution time. If building transitions mid-turn before the shot resolves, use the state at resolution, not at shot declaration. | Determinism: state at resolution is always the canonical state. |
| Minefield on any passable Foundation | Mines can be placed on any passable Foundation (Solid, Road, Sand, Shallow water, Hill). Mines work normally regardless of Foundation type. | Minefield placement and triggering are independent of Foundation type. |
| Two cover sources on same hex (e.g., smoke placed on trench) | Both layers apply simultaneously. Smoke adds full LOS block; trench adds its geometry bonus (+3 to armor_value for Formulas 4.1/4.2) and its ArmorRank gate delta (+1 ArmorRank for Formula 4.2a) to the occupant. The unit inside gets both benefits — can fire out (trench has no shot penalty; smoke interior rule allows firing out). | Two-layer model is explicit: Cover states do not replace each other unless a state machine transition specifies it. |
| Burning rubble expires over any Foundation | Returns to cold rubble (Cover layer). The Foundation beneath is unchanged (Cover-layer transitions never modify Foundation — only flooding does). The hex is passable at +1 AP. | Two-layer independence: the Cover state machine cannot alter the ground type. |
| Chain ammo detonation loop | Each detonation checks adjacent units independently. There is no cap on chain length, but each unit detonates at most once per event chain. Track which units have already detonated to prevent infinite recursion. | Deterministic resolution requires an explicit visited-set for the chain. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|---|---|---|
| `design/gdd/combat-system.md` | Combat depends on Terrain | Terrain provides two distinct cover modifier types to combat resolution: (1) **Geometry armor bonuses** (Cover table "Geometry Armor Bonus" column) that feed Formula 4.1/4.2 ricochet/glancing-angle geometry as `armor_value`; (2) **ArmorRank gate deltas** (Cover table "ArmorRank Gate Delta" column) that adjust `armorRank_effective` in Formula 4.2a — only Trench (+1 all faces) and Building damaged (+1 front face) provide a non-zero gate delta. Terrain also provides: range_penalty values, the AP LOS-block rule for intact building walls, and push-destination properties: anti-tank ditch `stuck_turns` (2) causes a pushed unit to become stuck for 2 turns; cliff and deep-water destinations trigger instant-destroy; trench destination applies a push-weight modifier; minefield destination triggers minefield detonation. Data dependency. |
| `design/gdd/tank-classes.md` | Terrain depends on Tank Classes | Foundation movement-cost tables are keyed per class (Light, Medium, Heavy). Class identity is required to resolve entry AP cost and impassability. |
| `design/gdd/turn-structure.md` | Terrain depends on Turn Structure | Terrain ticks (fire spread, smoke countdown, burning-rubble countdown, flood advance) need a defined phase within the turn to execute. Terrain is a Rule dependency on turn-structure's phase ordering. |
| `design/gdd/crew-system.md` | Terrain depends on Crew System | Several terrain interactions are conditioned on crew abilities: Commander-Fighter mine detection, Driver Ace Instinct evasion, Gunner-Destroyer guaranteed building destruction, Heavy Bastion trench stack. (Driver Off-road Master removed 2026-07-12 — no terrain target remains; replacement deferred to skills rework.) |

---

## Tuning Knobs

All values below must reside in `assets/data/terrain.json` (or equivalent external data file). No terrain numeric values may be hardcoded in implementation.

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|---|---|---|---|---|---|
| `fire_spread_delay` | 0 (spreads from burn turn 0) | 0–1 | Feel | 0 = a hex ignites its neighbors the same turn it starts burning; the wavefront advances immediately. | 1 = a hex burns one turn before it starts igniting neighbors, giving units one more turn to clear the forest; the front advances slower. Deterministic — no probability. |
| `mine_damage` | 3 | 2–5 | Gate | Mines hit harder; entering a minefield is more punishing (and more likely to overkill→detonate). | Mines are a softer deterrent; minefields shape movement less. |
| `fire_spread_turns` | 2 (burn-out after turn 2) | 1–3 | Gate | Fire blocks fire axis longer; more sustained area denial. | Fire burns out faster; less area denial, lower punishment for late movement. |
| `burning_rubble_duration` | 2 turns | 1–3 | Gate | Longer full-LOS-block + fire-catch window; more sustained area denial. | Shorter window; burning rubble becomes a brief inconvenience. |
| `trench_armor_bonus` | +3 all faces | 2–4 | Curve | Trench becomes harder to defeat frontally; positional play is more dominant. | Trench is less decisive; units do not need to invest heavily in flanking trench occupants. |
| `smoke_duration` | 2 turns | 1–3 | Gate | Smoke provides longer denial windows; Light smoke-launcher becomes stronger. | Smoke is shorter-lived; tactical smoke use becomes more precise and less forgiving. |
| `flood_wave_interval` | 1 turn per wave | 1–2 | Gate | Longer interval gives players more time to react and reposition before flooding. | Faster flooding; dam destruction has more immediate and severe consequences. |
| `dam_hp` | 4 | 3–6 | Gate | Dam is harder to destroy; requires more deliberate investment from attacker. | Dam is more fragile; flooding is an easier-to-activate mechanic. |
| `bush_armor_bonus` | +1 side/rear | 1–2 | Curve | Bush becomes a more significant rear-arc protection. | Bush is minimal cover; silhouette fog is its primary value. |

---

## Acceptance Criteria

### Functional Criteria

- [ ] Each hex correctly stores and returns its Foundation state and Cover state as independent, non-overwriting values.
- [ ] Foundation states do not change during battle except via flooding mechanics on flood-enabled maps.
- [ ] Cover state transitions follow the state machine tables exactly: building intact → damaged → cold rubble → burning rubble → cold rubble; forest → burning (turn 0) → burning (turn 1) → burning (turn 2) → ash.
- [ ] Fire spreads **deterministically** as a self-terminating wavefront: at the end of each burning hex's turn, every adjacent Flammable(forest) hex enters Burning (turn 0); already-burning, Ash, and non-flammable Foundation hexes never ignite; the front advances one ring per turn and stops at forest boundaries, firebreaks (Road/Sand/water), and its own Ash. No roll.
- [ ] A burning hex is **passable**; driving through it without ending the turn there causes no fire. A unit that **ends its turn** on a burning hex gains the **Fire** status. No adjacent-hex hazard damage is applied.
- [ ] A burning hex is a **full LOS block** for both shooting and spotting; a `Forest` (non-burning) hex blocks neither and grants no armor.
- [ ] `Forest` cover grants **zero** armor (geometry and gate) and **zero** range penalty; it only screens HE/HEAT travel along the fire axis (kinetic AP/APFSDS pass).
- [ ] Flooding advances one ring per turn from the dam: a reached non-Hill hex becomes Shallow water, then Deep water the next turn. Hill hexes never flood. A tank on a hex when it converts to Deep water is instantly destroyed. Flood never displaces or teleports a unit.
- [ ] Foundation movement never blocks a class except Deep water (impassable to all). Light pays 1 AP on Sand / Shallow water / Hill where Medium and Heavy pay 2; Light gains +1 extra Max Move on Road (total +2).
- [ ] Hill grants the high-ground line-of-fire rule (a shot from a Hill may target any tank on the axis, not just the first blocker — per combat-system §3.1).
- [ ] Minefield entry deals a **deterministic** `mine_damage` (default 3) to the entering unit — no roll; an overkill of a live-rack tank triggers an Ammo Detonation (universal rule).
- [ ] After minefield detonation, the hex becomes cold rubble.
- [ ] Smoke full-blocks LOS for shooters outside; units inside can fire out. HE adjacent reduces duration by 1 turn.
- [ ] Disabled tank (HP = 0) blocks the hex (Light passes at +1 AP), provides side cover +2, and is pushable. Destroyed tank (HP = −1) becomes cold rubble, permanent.
- [ ] Ammo detonation leaves an empty hex, deals 2 damage to adjacent units, and can chain.
- [ ] Chain ammo detonation does not re-trigger units that have already detonated in the same chain.
- [ ] Deep water entry kills any unit instantly regardless of HP.
- [ ] Shallow water entry extinguishes the entering tank's active fire at 0 additional AP.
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
| Crew system ability — Gunner-Destroyer building guarantee | `design/gdd/crew-system.md` | Guaranteed destruction on direct HE | Rule dependency |
| Heavy Bastion class passive bonus | `design/gdd/tank-classes.md` | Bastion +3 front armor | Data dependency |
| Terrain ticks resolve within turn phases | `design/gdd/turn-structure.md` | Phase ordering for terrain tick execution | Rule dependency |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|---|---|---|---|
| At what point in the turn phase order do terrain ticks resolve (fire spread, smoke countdown, flood advance)? | game-designer + turn-structure author | — | ✅ RESOLVED (2026-07-12): all terrain ticks resolve in Turn Structure **Phase 2 (End-of-Turn Effects)**, after both side-phases, before Phase 3. No per-unit "owner's turn" under IGOUGO. See Interactions → Turn Structure. |
| How does flooding threaten units under the reworked Foundation layer (Shallow no longer blocks Heavy)? | game-designer | — | ✅ RESOLVED (2026-07-12): a rising front converts non-Hill low ground to Shallow water (1-turn telegraph) → **Deep water** (lethal). No displacement/teleport. Escape = reach a Hill (never floods) or leave the zone. The earlier "Stranded" rule is **void** (it depended on Heavy-impassable shallow water, now removed). See Flooding State Machine + Edge Cases. |
| Does burning-forest LOS block apply to both ranged shots AND spotting/detection, or only to ranged shots? | game-designer | — | ✅ RESOLVED (2026-07-12): **both.** Vision and shot-LOS share one blocker set — full-block terrain (burning hex, smoke, intact building, burning rubble) blocks both. Living forest blocks neither. |
| How is the "visible hex set" itself computed — view radius (per class?), and does anything short of a full LOS block reduce vision? Bush "silhouette / intention fog" and Commander-Fighter "view +1" both lean on an unspecified vision model. | game-designer + turn-structure author | Before AI/fog is implemented | ⚠️ OPEN — out of Terrain's scope. Terrain only specifies what *blocks* the shared LOS; the *range* and information-layer (concealment) model belongs in a Turn Structure / fog spec. Flagged 2026-07-12. |
