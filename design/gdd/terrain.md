# Terrain System

> **Status**: In Review
> **Author**: game-designer
> **Last Updated**: 2026-07-30
> **Last Verified**: 2026-07-30
> **Implements Pillar**: Depth Without Complexity
> **Last Reconciled**: 2026-07-12 — Phase 1 sync with the post-IGOUGO / 4-ammo combat model. Forest reworked: **single `Forest` cover type** (Dense/Sparse collapsed), **no armor bonus** (neither geometry nor gate), **does not block LOS**; its role is now an **HE/HEAT travel screen** (kinetic AP/APFSDS pass; HE detonates and HEAT fuzes on the canopy) plus fire fuel. Burning forest is now **passable** (fire damage only on the burning hex, via the Fire status; no adjacent-hex chip) and spreads as a **self-terminating wavefront** (every burning hex ignites adjacent forest each turn until it turns to Ash; non-flammable Foundation and Ash act as firebreaks). Flood no longer displaces units (Stranded rule). Terrain ticks explicitly resolve in Turn Structure **Phase 2**. Vision and shot-LOS share one blocker set. **Foundation layer reworked (same day):** trimmed to six types — Solid, Road, Sand/Wasteland, Shallow water, Deep water, and a newly-formalized **Hill / Elevation** (high-ground line-of-fire + flood refuge). **Mud, Ford, and Rocky removed.** No class is terrain-blocked except Deep water (impassable to all); class movement identity is now a **Light-scout discount** (Light pays 1 MP on Sand/Shallow/Hill vs 2 for others; +1 extra MP on Road). Shallow water is passable to all classes. Flooding reworked: a rising front converts non-Hill low ground to Shallow → Deep water; Hills never flood; the Stranded rule is void. Driver Off-road Master crew skill removed (no target left; deferred to skills rework). **Cover layer trimmed to an MVP set (same day):** active = None, Forest, Burning forest (fire state), Trench, Anti-tank ditch, Minefield, Smoke screen, Ash. **Deferred post-MVP:** Bush, Building (intact/damaged) + destruction state machine, Cold rubble, Burning rubble, and terrain wreck-cover (tanks-as-cover → now owned by combat-system's 2-turn wreck model). **Trench is the only armor-granting cover**, which collapses the dual-path (D3) readability problem to a single rule. Deferred building hooks flagged pending: HE-wall destruction + Gunner-Destroyer (combat/crew), game-concept "blow a wall". **Forest & Trench rulings (same day):** Forest is now **difficult terrain** (−1 MP for the activation, applied after entry so the entry itself is always affordable — restated from "−1 Max Move/round, floor 1 hex" when the AP/Max-Move economy was replaced by MP on 2026-07-30). **Trench redefined** — **+1 ArmorRank on all faces (gate only, no geometry — D3 formally closed)**, but the occupant is **hull-locked**, has a **3-direction turret arc** along the trench's facing, may be **entered only from the trench's open side** (directional), and is **+1 weight vs push** (harder to shove, not immune). Touches turn-structure (rotate hull/turret + forest MP) and reuses the existing combat §3.6 trench push-weight modifier.

## Summary

Terrain defines the physical and tactical properties of every hex on the battlefield. Each hex carries two independent layers — a permanent Foundation (ground type) and a dynamic Cover (destructible, burnable, or placed objects) — that together determine movement cost, armor bonus, line-of-sight blocking, and hazard damage. This layered model lets fire consume a forest without altering the ground underneath, preserving tactical legibility while supporting emergent battlefield transformation.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None`

---

## Overview

Every hex in Iron Hex is described by two independent layers that the player reads and manipulates throughout a match. The **Foundation layer** is set at map creation and never changes: it defines whether ground is solid, road, sandy, shallow or deep water, or elevated (a hill), controlling movement cost and whether a hex can be entered at all. The **Cover layer** is dynamic: forests burn to ash, smoke dissipates after two turns, and flooding advances as a rising front when a dam is destroyed. (A larger destructible palette — buildings, rubble, bush — is deferred post-MVP; see *Deferred cover types*.) Tanks themselves can become improvised terrain when disabled or destroyed. The two layers interact — a flaming hex blocks fire-axis lines of sight regardless of the Foundation beneath it — but neither layer overwrites the other, keeping every terrain state deterministic and fully readable by an attentive player.

---

## Player Fantasy

The player should feel like a field commander who reads the land as a weapon. Forests are not scenery; they are HE/HEAT screens (explosive and shaped-charge rounds detonate on the canopy while kinetic penetrators punch through) and fire fuel that can be turned into an advancing, self-terminating wall of flame to deny a corridor. Water is not decoration; deep water is instantly fatal, shallow water is a free fire-extinguisher the nimble Light crosses for a single MP — and the only way to douse a fire and still fire your gun, and a burst dam turns the low ground into a rising drowning-field that spares only the hills. High ground is a weapon of its own: from a hill a gunner fires over the tanks in front to pick any target on the line. And the trench is the anchor's throne — the one piece of ground that hardens armor, where a dug-in Heavy dares the enemy to find a flank.

The primary MDA aesthetic is **Challenge** (mastering the terrain state machine to gain positional advantage) layered with **Discovery** (noticing non-obvious interactions: flooding cuts off a Heavy's retreat, burning forest blocks an enemy's fire axis for exactly two turns, a hilltop turns a gunner into a sniper who fires over the crowd). The secondary aesthetic is **Fantasy** — the dug-in Heavy in a trench, **ArmorRank 4 on every face and AP-proof from all sides**, is a power-trip moment the system enables and then balances by commitment: the tank is **hull-locked with a fixed 3-direction field of fire**, so the answer is not to out-armor it but to slip into its **blind rear arc** (where its frozen turret cannot follow) and open it with **HEAT/APFSDS** — or, for the players who invested in it, dislodge it with a **Ram**. *(A larger destructible-terrain palette — buildings shelled to rubble, wreck cover, bush concealment — is deferred post-MVP; the MVP fantasy rests on forest/fire, water/flood, high ground, and the trench.)*

Terrain should never feel arbitrary. Every modifier is visible, its duration is known, and its source is traceable. Players lose to terrain because they did not think ahead, not because the system surprised them.

---

## Detailed Design

### Core Rules

**Two-layer model**

1. Every hex has exactly one Foundation state and exactly one Cover state at all times.
2. Foundation states are permanent for the duration of the battle; they cannot be changed by any mechanic.
3. Cover states are dynamic; they change via fire spread/ignition, smoke placement and dissipation, flooding, and ability use. (Building destruction and rubble transitions are deferred post-MVP.)
4. When computing a hex's properties (movement cost, armor bonus, blocking, hazard), the properties of both layers are applied simultaneously. Where layers define the same property, they stack (armor bonuses add; blocking is OR — if either layer blocks, the hex blocks).

**Foundation layer — movement costs and properties**

> **Design model (reworked 2026-07-12):** the Foundation layer no longer **blocks** any class except via **Deep water** (impassable to all). Instead, movement identity is expressed as a **Light-scout discount**: the Light pays **1 MP** on every drag Foundation (Sand, Shallow water, Hill) where Medium/Heavy pay **2 MP**, and gets **+1 extra MP on Road**. *(Currency restated 2026-07-30: AP was replaced by MP, which also absorbed the Max Move cap. A 2-MP entry now exceeds the Heavy's entire 1-MP budget, so drag Foundations remain reachable for the Heavy only through the **difficult-entry guarantee** — `turn-structure.md` rule 6: a tank that has spent no MP yet may enter any passable hex regardless of cost, ending at 0 MP. Without that rule the 2-MP costs below would silently re-impose the class terrain barrier this rework removed.)* No terrain punishes the Heavy specifically (the former Mud +2 and Shallow/Ford Heavy-barriers are removed). The result: any class can reach anywhere (bar Deep water), but the Light gets there faster — a clean "terrain-fluid scout" identity, with Medium/Heavy deliberately baseline (Medium's edge is the free ammo switch; the Heavy's is armor, not mobility).

| Foundation | Light MP | Medium MP | Heavy MP | Notes |
|---|---|---|---|---|
| Solid ground | 1 | 1 | 1 | Baseline. |
| Road | 1 | 1 | 1 | Paved surface. **+1 MP** for any unit on Road that round; **Light gains an additional +1 (total +2)** — the scout exploits roads best. Consumed by `design/gdd/turn-structure.md` MP Accounting (`road_bonus`). Non-flammable, non-floodable, no cover. |
| Sand / Wasteland | **1** | 2 | 2 | Off-road drag: Medium/Heavy pay +1; **Light pays 1 (scout discount)**. A 1-MP Heavy enters via difficult entry (rule 6) and ends its movement there. Non-flammable → firebreak. No cover from Foundation. (All classes are tracked — no wheeled split.) |
| Shallow water | **1** | 2 | 2 | Passable to **all classes** (the former Heavy-impassable barrier is removed). **Light pays 1 (scout discount)**; a 1-MP Heavy enters via difficult entry (rule 6). Entry **extinguishes active fire** on the entering tank at no extra cost and **without spending the Action Token** — since 2026-07-30 this is the only way to clear Fire and still fire the gun. Non-flammable → firebreak. Produced by flooding (wave 1). |
| Deep water | X | X | X | **Impassable to all**, and the difficult-entry guarantee does not apply (it covers only *passable* hexes). Any unit pushed into — or caught by advancing flood on — a Deep-water hex is **instantly destroyed**. Produced by flooding (wave 2). |
| Hill / Elevation | **1** | 2 | 2 | **High ground.** Grants the **high-ground line-of-fire** rule: a shot fired from a Hill may target *any* tank along the axis, not just the first blocker (owned by `combat-system.md` §3.1). Climb cost 2 MP (**Light pays 1**; a 1-MP Heavy climbs via difficult entry and arrives with no movement left). Non-flammable → firebreak. **Never floods** — a dry island / refuge during flooding. No cover bonus by itself. |

**Cover layer — properties**

> **Penetration model note (MVP, 2026-07-12 — D3 RESOLVED):** among the MVP cover set, **only Trench grants armor, and it is gate-only: +1 ArmorRank (Formula 4.2a) on all faces**, to the occupant. **No active cover feeds the geometry path** (Formulas 4.1/4.2) — the Geometry column is empty across the whole MVP set. This closes the dual-path readability concern (D3): terrain cover reads as a single rule, *trench = +1 armor rank*, and ricochet/glancing geometry is now purely a function of the tank's own armor and angle (no terrain term). The Geometry column is retained only for the deferred cover types (Bush/Cold rubble/Building damaged) if they return. See `design/gdd/combat-system.md` Formula 4.2a for the canonical penetration gate.

The **MVP cover set** (2026-07-12 gameplay/balance trim) is deliberately small — each type carries a distinct, legible role:

| Cover State | Geometry Armor Bonus (Formulas 4.1/4.2 only) | ArmorRank Gate Delta (Formula 4.2a) | Range Penalty Through | Blocks LOS | Passable | Hazard | Notes |
|---|---|---|---|---|---|---|---|
| None (open) | +0 | +0 | 0 | No | Yes | None | Default. |
| Forest | +0 | +0 | 0 | No | Yes | None | Combustible. **HE/HEAT travel screen**: HE detonates (and ignites) on the canopy and HEAT fuzes on the trees, so neither reaches a target on the far side of a forest hex along the fire axis; **kinetic AP & APFSDS pass unaffected** (see `combat-system.md` §3.1). **Grants no armor** and **does not block LOS** — a unit in forest is fully visible and gains no cover. **Difficult terrain: −1 MP for the activation** when a unit's move enters forest. The penalty is applied **after** the entry resolves, so the forest hex itself is always affordable and every class can always advance at least that one hex (the negative mirror of Road's +1; it is *not* a surcharge on the entry cost, which stays 1 MP). Worked examples: a 3-MP Light entering forest is left with 1 MP (2 hexes of movement total); a 2-MP Medium is left with 0 (1 hex); a 1-MP Heavy is left with 0 (1 hex — the penalty is absorbed by the floor of 0 and costs it nothing it had). *(Restated 2026-07-30 from "−1 Max Move for the round, floor 1 hex". The after-entry formulation reproduces the old numbers exactly for all three classes while removing the need for a special floor rule. Note the penalty still does not bite the Heavy, whose 1 MP is already the minimum; that remains intentional.)* Ignites → *Burning forest* (fire state machine). |
| Trench | +0 | +1 all faces | 0 | No | Yes | None | **The only armor-granting cover** — **+1 ArmorRank (gate, Formula 4.2a) on all faces** to the occupant, and **nothing else** (no geometry bonus; this is the D3 resolution — trench = one clean "+1 armor rank"). **Directional & locking:** the trench has a fixed facing; a tank may **enter only from the trench's open side** and takes the trench's facing on entry. **Hull cannot rotate** while occupying. The **turret may aim only within the 3 hex-directions of the trench facing** (the front ±60° arc) — a fixed frontal field of fire; targets outside that arc cannot be engaged without leaving the trench. **Push:** the occupant is **+1 weight** vs push — pushability is weight-gap dependent: a trenched **Light** is still pushable by a Heavy, a trenched **Medium** only by a Heavy from high ground (or a Ram), and a trenched **Heavy** is **effectively unpushable by the base roster** (needs a Ram/weight upgrade). Being pushed out ejects it and restores rotation. Occupant only. Starting terrain on most maps. |
| Anti-tank ditch | — | — | — | No | No | Impassable | Impassable under normal movement. A tank pushed/rammed into it is stuck 2 turns (cannot move or fire) — push outcome owned by Combat System (see combat-system.md push resolution). Pure barrier + push-trap; no armor. |
| Minefield | +0 | +0 | 0 | No | Yes (triggers) | See trigger table | Visually identical to ground until triggered or detected. Hidden deterministic threat that shapes movement. |
| Smoke screen | +0 | +0 | — | Full block (2-turn) | Yes | None | **Full LOS block** (shots + spotting) for 2 turns. Tank inside can fire out. HE detonating adjacent reduces duration by 1 turn. Mobile denial tool (Light-generated). |
| Ash | +0 | +0 | 0 | No | Yes | None | Burned-out forest. Permanent open ground. **Cannot reignite → firebreak.** The end-state of a forest fire. |

*Burning forest* is not a Cover-table row — it is a fire state on a `Forest` hex (see the Fire System State Machine): passable, full LOS block, Fire-on-end-of-turn, self-terminating wavefront.

**Deferred cover types (post-MVP — kept for later, removed from the active model 2026-07-12):**

| Deferred type | Former role | Why deferred |
|---|---|---|
| Bush | +1 side/rear geometry + silhouette concealment | Concealment leaned on an unspecified vision model; light geometry cover added dual-path noise for little value. |
| Building (intact / damaged) | Full LOS-block fortress → shelled to rubble; damaged gave +1 gate front | Destructible-building system (+ its HE-wall / Gunner-Destroyer hooks) is a larger feature deferred past MVP. |
| Cold rubble | +2 side geometry, passable +1 MP | Product of building destruction / destroyed tanks — deferred with buildings and the wreck-cover model. |
| Burning rubble | Temporary fire wall (Fire-on-end) | Product of rubble/buildings; deferred with them. Forest fire covers the "wall of fire" role for MVP. |

*Full historical specs for the deferred types are preserved in git history (pre-2026-07-12 `terrain.md`) and will be re-authored when their parent features (destructible buildings, wreck-cover, vision/concealment) are scheduled.*

**Minefield trigger resolution**

When a unit enters a minefield hex (unless Driver Ace Instinct dodges), the mine detonates **deterministically** (no roll): the entering tank takes **`mine_damage` (default 3) damage**. If that overkills a tank whose ammo rack is non-empty, it triggers an Ammo Detonation per the universal overkill rule (`combat-system.md` §3.7). The hex then becomes **open ground** (the minefield Cover state is simply removed — no crater/rubble cover, since cold rubble is deferred post-MVP).

*(Full-determinism, 2026-06-17: the former D6 severity table — false-alarm / Track-Damaged-crit / AT / shaped-charge — is replaced by one flat damage value. The D6 crit table and the Track Damaged status were removed (CD-COMBAT-NO-CRIT); the environmental mine roll is removed too. `mine_damage` is the tuning knob.)*

Commander-Fighter crew ability (view +1) reveals all mines in adjacent hexes at turn start.
Driver Ace Instinct allows a 1-hex shift before trigger resolution, potentially exiting the minefield hex before the mine detonates.

**Trench mechanics**

A trench is a **directional, locking** fortification. A tank occupying it gains **+1 ArmorRank on all faces** (Formula 4.2a gate — no geometry component) and accepts three constraints:

- **Directional entry & hull lock.** The trench has a fixed facing. A tank may enter **only from the trench's open side**, assumes the trench facing on entry, and **cannot rotate its hull** while occupying. To re-orient the hull it must leave the trench.
- **Limited turret arc.** The turret may aim only within the **3 hex-directions of the trench facing** (the front ±60° arc). Targets on the other three directions cannot be engaged from the trench.
- **Push resistance (weight-gap dependent).** The occupant counts as **+1 weight** for push resolution (`combat-system.md` §3.6, precondition `pusher_w − target_w ≥ 1`). This is **not** uniform "still pushable" — it scales with the weight gap:
  - Trenched **Light** (weight 2): still pushable by a Heavy (3 − 2 = 1 ✓).
  - Trenched **Medium** (weight 3): pushable only by a Heavy from high ground (hill +1 → 4 − 3 = 1 ✓) or a weight-boosting upgrade; a bare Heavy cannot (3 − 3 = 0).
  - Trenched **Heavy** (weight 4): **effectively unpushable by the base roster** — the strongest pusher is a Heavy at 3 (4 with hill), and 4 − 4 = 0 < 1. Only a weight-boosting upgrade (e.g., **Ram**) can dislodge it.
  Being pushed out removes the tank from the trench and restores rotation. **Design ruling (variant b, 2026-07-12):** a trenched Heavy is accepted as push-immune to the base roster; its counterplay is therefore **not** "push it out" but **reaching its blind rear arc + HEAT** (see below) or a Ram upgrade.

**Heavy + Bastion in a trench:** Heavy base ArmorRank is 3; the trench adds +1 → **ArmorRank 4 on every face** while occupying. (The base Bastion class passive is geometry-only and does not touch the gate — see tank-classes.md; only the *Improved Bastion* upgrade adds a further +1 gate delta, while stationary.) A Heavy front is already AP-proof un-trenched (front faceTierBonus −1: the strongest gun reaches gunRank + (−1) = 2, and 2 − 3 = −1 → ricochet); the trench extends that rank-4 wall to the **side and rear** as well. Concretely, against a trenched Heavy (ArmorRank 4):
- **Front:** impenetrable to everything — even Heavy **HEAT/APFSDS** ((3+1) − 1 − 4 = −2 → no).
- **Side:** AP-immune to all; only **Heavy HEAT/APFSDS** cracks it ((3+1) − 0 − 4 = 0 → pens).
- **Rear:** **Heavy AP** just gets through (3 + 1 − 4 = 0), and HEAT/APFSDS comfortably (+1 margin).

So the **only** counterplay to a trenched Heavy is to reach its **rear/side arc — which is exactly its blind 3-direction zone** (its turret can't traverse there) — and hit it with HEAT/APFSDS (or Heavy AP into the rear), **or** dislodge it with a **Ram** upgrade. It **cannot** be reliably "pushed out" by the base roster (weight 4; see push rule above) and cannot be out-armored frontally.

> **⚠️ Anti-stalemate design constraints (balance, 2026-07-12).** Because a trenched Heavy is push-immune to the base roster and front/side AP-immune, an unreachable rear turns it into an un-crackable turtle. To keep the counterplay live, maps and supply MUST satisfy:
> 1. **Rear reachability** — every trench's three rear/blind hexes must be physically approachable by an attacker on that map (no trench backed flush against a map edge / impassable wall that denies all rear access).
> 2. **Trench budget** — cap trenches per map (recommend a small `max_trenches_per_map`), so the defense can't tile a mutually-rear-covering trench line.
> 3. **HEAT/APFSDS supply** — cracking trenched Heavies leans on HEAT/APFSDS (carry 2 each); scenario/garage design must ensure the attacker can actually field enough shaped-charge/kinetic rounds to dig out the trenches present.

This state is powerful but **fully static and committed**: no hull rotation, a fixed 3-direction firing arc, and an entry approachable from only one side. A trench's facing is therefore a deliberate map-design / placement decision — orienting it is how a defender chooses which approaches it dominates and which flanks it leaves blind.

**Smoke screen generation**

Smoke screens are generated by:
- Light-class Slot 1B (Smoke launcher ability)
- Mortar shell (specific ability)

Duration: 2 turns from placement. A shooter outside the smoke cannot draw line of sight through it. A unit inside the smoke can fire outward normally. HE detonating on a hex adjacent to the smoke reduces its remaining duration by 1 turn (minimum 0 — smoke dissipates immediately if reduced to 0).

**Tanks as dynamic terrain — owned by Combat System (2026-07-12).** The wreck model is authoritative in `combat-system.md` (§3.2 / §3.10), not here. In brief: a **Destroyed** tank produces **wreckage that blocks the axis and movement for 2 turns, then clears** (cold wreckage; **burning** wreckage if killed while on Fire; an **Ammo Detonation** instead clears the hex to *Empty*). A **Disabled** (HP 0, capturable) tank sits on its hex as a blocking obstacle until captured/recovered. **Wrecks grant no armor cover** — the former terrain rule (disabled/destroyed = +2 side cover, permanent cold rubble) is **removed**; it duplicated and contradicted the combat wreck model (permanent vs 2-turn, cover vs no-cover). Terrain no longer models tanks-as-cover. (Cold-rubble-as-cover returns only if the deferred rubble/wreck-cover system is scheduled.)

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

#### Building Destruction State Machine — ⏸ DEFERRED (post-MVP)

> **Deferred 2026-07-12.** Buildings, cold rubble, and burning rubble are not in the MVP cover set. The state machine below is **preserved for the post-MVP destructible-building feature** but is **inactive** — no MVP map uses buildings, and the HE-wall / Gunner-Destroyer hooks that drive it are flagged pending in `combat-system.md` and `crew-system.md`. Re-activate together with the building feature. (Original transitions retained for reference.)

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Building (intact) | Map placement | Direct HE hit (any), OR adjacent ammo detonation | Impassable. Full block. AP ricochets (no penetration). Gunner-Destroyer crew guarantees destruction on direct HE. |
| Building (damaged) | Direct HE hit on intact building | Second direct HE hit, OR Heavy Ram into wall | +2 front armor at wall face. Partial block. Next HE → cold rubble. Heavy Ram → rubble + 1 dmg to unit behind wall. |
| Cold rubble | HE on damaged building, OR adjacent ammo detonation on intact building (skips damaged) | Direct HE hit | Side cover +2. Range −1 through. Passable +1 MP. |
| Burning rubble | HE on cold rubble | `burning_rubble_duration` turns elapsed | No cover. Full LOS block. Passable; Fire status on end-of-turn. |
| Cold rubble (post-burn) | Burning rubble duration expires | Permanent | Returns to cold rubble state. |

Adjacent ammo detonation on an intact building skips the Damaged state and lands directly in Cold rubble.

#### Flooding State Machine (specific maps only)

Flooding activates only on maps containing a destructible dam (HP 4). The dam is destroyed by 2 direct HE hits or 1 adjacent ammo detonation. Once destroyed, water advances outward from the dam as a **rising front** — one ring of hexes per turn — converting the low ground to water. **Hill / Elevation hexes never flood** (they stand above the waterline as dry refuges); every other non-Hill hex the front reaches is converted.

| State | Entry Condition | Exit Condition | Behavior |
|---|---|---|---|
| Dam intact | Map start | 2 direct HE hits OR 1 adjacent ammo detonation | No flooding. Normal Foundation. |
| Flood front — Shallow (telegraph) | The advancing front reaches a non-Hill hex (one ring further from the dam each turn) | Automatic next turn → Deep | That hex becomes **Shallow water** (Light 1 MP / others 2; extinguishes fire). One-turn warning that Deep water is coming. Hill hexes in the ring are skipped and stay dry. |
| Flood front — Deep (lethal) | The turn after a hex became Shallow | Permanent | That hex becomes **Deep water** — impassable; any tank still on it is **instantly destroyed** (deep-water rule). |
| Front stabilized | The front reaches the map / flood-zone edge | Permanent | No further advance. Final state: Deep water across the flooded low ground, Shallow at the outermost (last-reached) ring, Hills dry throughout. |

The flooding state machine modifies Foundation layer states — the only mechanic that alters the Foundation layer at runtime. The modification is irreversible within a battle. `flood_wave_interval` (default 1 ring/turn) governs the front speed. **Tactical intent:** the instant the dam bursts, every tank on the low ground is on a countdown to reach a Hill or leave the zone before its hex turns to Deep water. The former "Stranded" rule is void — under the new all-class passability there is no shallow-water trap; the flood threat is now the lethal Deep-water conversion. This makes Hills the flood-map refuge and the dam a deliberate attack/defend objective.

---

### Interactions with Other Systems

**Combat System** (`design/gdd/combat-system.md`): Terrain feeds two distinct paths into combat resolution — they must not be confused:

1. **Geometry path (Formulas 4.1/4.2)**: The "Geometry Armor Bonus" values from the Cover table raise `armor_value` in the pen_effective comparison that governs ricochet and glancing-angle outcomes. This affects whether an AP round ricochets or scores a glancing hit, not whether it ultimately penetrates through the rank-margin gate.
2. **Rank-margin gate path (Formula 4.2a)**: in the MVP cover set, **only Trench** grants a gate delta (+1 ArmorRank all faces to the occupant). Every other active cover grants +0. **Forest grants no cover at all**; it feeds combat solely as an HE/HEAT travel screen along the fire axis (kinetic AP/APFSDS pass). (The former Building-damaged gate delta and Bush/Cold-rubble geometry cover are deferred post-MVP.)

Shots cannot be declared through a full-LOS-block hex (smoke screen, burning hex) — a shared vision/shot blocker, not a penetration outcome. The **Fire** status (applied by a burning forest hex to a unit ending its turn on it) deals HP damage directly, bypassing armor entirely (status damage is not a shot and does not pass through combat resolution). The combat system reads Cover state from the terrain layer at the moment of resolution. For the canonical penetration gate definition, see `design/gdd/combat-system.md` Formula 4.2a and the design note at Formula 4.2b regarding the ArmorRank delta principle.

**Turn Structure & Combat (Initiative system removed, 2026-07-10):** The per-unit Initiative system was deleted in the IGOUGO migration; terrain no longer feeds any turn-order score. The former terrain initiative modifiers are re-homed: **Road** grants **+1 MP** for units on it that round (consumed by `design/gdd/turn-structure.md` MP Accounting as `road_bonus`); **elevation / downhill (Hill)** feeds the **high-ground line-of-fire** rule — a shot from higher ground may target any tank on the axis, not just the first blocker (owned by `combat-system.md` §3.1); **forest** is an **HE/HEAT travel screen** — HE and HEAT do not pass through a forest hex along the fire axis (HE detonates, HEAT fuzes on the canopy) while kinetic **AP & APFSDS pass unaffected** (owned by `combat-system.md` §3.1). Forest grants no armor and no turn-order penalty.

**Tank Classes** (`design/gdd/tank-classes.md`): Foundation movement no longer blocks any class except **Deep water** (impassable to all). Movement identity is a **Light-scout discount** — the Light pays 1 MP where Medium/Heavy pay 2 on every drag Foundation (Sand, Shallow water, Hill) and gains +1 extra MP on Road. Medium/Heavy are deliberately baseline; the 1-MP Heavy reaches drag Foundations only through the difficult-entry guarantee (`turn-structure.md` rule 6). Cover states interact with class-specific abilities: Heavy Bastion stacks with trench bonus; Ram pushes units into ditches or through walls; Light Smoke launcher generates smoke Cover.

**Turn Structure** (`design/gdd/turn-structure.md`): All terrain ticks (fire ignition/spread and burn-out, smoke dissipation, burning-rubble countdown, flood-wave advance) resolve in **Phase 2 — End-of-Turn Effects**, after both side-phases and before Phase 3 (new round). Turn Structure owns the phase ordering; Terrain owns the per-effect rules. Under IGOUGO there is no per-unit "owning-tank turn" for un-owned board terrain — every tick is a Phase-2 end-of-round event (`turn-structure.md` rule 15 / Phase 2, dependency table). A tank that extinguished its own Fire during its activation is no longer burning when Phase 2 resolves; independent fire spread to adjacent forest still occurs.

**Crew System** (`design/gdd/crew-system.md`): Several terrain interactions are gated on crew abilities. Commander-Fighter (view +1) reveals adjacent minefields. Driver Ace Instinct allows a 1-hex shift before minefield trigger. Heavy Bastion (a geometry bonus) stacks with the trench's **+1 ArmorRank (gate, all faces)** — a Bastion Heavy in a trench sits at ArmorRank 4 on every face. *(Gunner-Destroyer's guaranteed building destruction has no MVP target — buildings are deferred; flag pending. The former Driver Off-road Master — "remove the terrain movement-cost penalty" — is removed 2026-07-12; with Mud gone, forest penalty-free, and terrain no longer class-gating movement, it had no target. Any replacement Driver skill is deferred to the skills rework — see `crew-system.md`.)*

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
| cover_geometry_bonus[arc] | int | 0 | Cover state table — "Geometry Armor Bonus" column (this doc) | **No active MVP cover feeds the geometry path** — Trench is now gate-only (+1 ArmorRank), and no other active cover grants armor. This term is **0 for all MVP terrain**; ricochet/glancing geometry is a function of the tank's own armor + angle + crew only. (Deferred Bush/Cold rubble/Building damaged would repopulate it.) Never feeds the rank-margin gate (Formula 4.2a). |
| crew_geometry_bonus[arc] | int | 0–3 | crew-system.md | Crew ability raw armor bonus (e.g., Bastion +3 front) for geometry purposes. |

**Expected output range**: 0 to 15 (Heavy front 12 + Bastion geometry +3 = 15; no terrain contributes geometry in MVP).
**Edge case**: The trench no longer contributes to this geometry term at all (it is gate-only, +1 ArmorRank on every face via Formula 4.2a). So a trenched defender's ricochet/glancing geometry equals its own armor + crew, identical from every attack direction; the trench's protection lives entirely in the rank gate (Path B).

#### Path B — ArmorRank Gate Delta (Formula 4.2a — rank-margin penetration gate)

```
armorRank_effective[arc] = base_armorRank + cover_armorRank_delta[arc] + crew_armorRank_delta[arc] − breach_modifier
```

This value is `armorRank_effective` in Formula 4.2a (`rank_margin = gunRank + faceTierBonus − armorRank_effective ≥ 0`). It is the canonical penetration gate. See `design/gdd/combat-system.md` Formula 4.2a.

| Variable | Type | Range | Source | Description |
|---|---|---|---|---|
| base_armorRank | int | 1–3 | tank-classes.md | Tank's per-class ArmorRank (Light 1, Medium 2, Heavy 3). Not per-zone; a single class-level integer. |
| cover_armorRank_delta[arc] | int | 0 or +1 | Cover state table — "ArmorRank Gate Delta" column (this doc) | +1 for **Trench** (all faces) — the only MVP gate-hardening cover; +0 for all other active cover. (Building-damaged front +1 is deferred post-MVP.) |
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
| range_penalty[hex] | int | 0 | Cover state table (this doc) | Penalty per intermediate hex on the fire axis that contains range-blocking Cover. **No MVP cover imposes a range penalty** — the only former source (cold rubble −1) is deferred post-MVP, so this term is currently always 0. Retained for when deferred cover returns. |

**Expected output range**: 0 to base_range. Clamp at 0 — a shot with effective range 0 cannot reach any target.
**Edge case**: Smoke screen and a burning hex set LOS blocked = true, which means the shot cannot be taken at all (not a range penalty but a full block). The formula above applies only to non-blocking Cover states.

### MP Cost (Entering a Hex)

```
entry_mp = foundation_cost[class] + cover_cost[cover_state]
legal    = (entry_mp <= mp_remaining) OR (mp_spent_this_activation == 0 AND entry_mp < 99)
```

| Variable | Type | Range | Source | Description |
|---|---|---|---|---|
| foundation_cost[class] | int | 1–2 | Foundation table (this doc) | MP cost to enter this Foundation type for the unit's class. Light pays 1 on drag Foundation (Sand/Shallow/Hill) where Medium/Heavy pay 2. Deep water is impassable, represented as 99 (not enterable). |
| cover_cost[cover_state] | int | 0 | Cover state table (this doc) | Additional MP cost from Cover. **No MVP cover adds MP** — the former sources (cold rubble +1, disabled-tank +1) are deferred post-MVP, so this term is currently always 0. Anti-tank ditch is impassable (not an MP surcharge). Retained for when deferred cover returns. |
| mp_spent_this_activation | int | 0–4 | turn-structure.md | Feeds the **difficult-entry guarantee** (rule 6): with 0 MP spent, any entry under 99 is legal regardless of cost and sets `mp_remaining = 0` |

**Expected output range**: 1 to 3 (normal entry). 99 = impassable (Deep water only) — and 99 is never rescued by difficult entry, which applies only to passable hexes.
**Edge case**: Shallow water is enterable by **all classes** (Light 1 MP, Medium/Heavy 2 — the 1-MP Heavy via difficult entry). Entry extinguishes any active fire **on the entering tank** at no additional MP and **without spending the Action Token** — a side effect of entry, not an action, which is what makes it the only douse that leaves the gun free. Deep water cannot be entered voluntarily; a unit pushed or flooded onto it is destroyed.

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
  hex → open ground; minefield Cover removed (no crater — cold rubble deferred).
```

Driver Ace Instinct: if triggered, unit shifts 1 hex before trigger resolution. If the shift exits the minefield hex, no detonation occurs.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|---|---|---|
| Unit pushed into Deep water | Instant destroy, regardless of HP or armor. | Deep water is categorically fatal — preserves tactical weight of the terrain type. |
| Fire spread to Sand/Wasteland (or any non-flammable Foundation) | Cannot ignite — non-flammable Foundation acts as a firebreak; deterministic spread skips it. | Foundation non-flammability is a property of the ground, not the Cover on it. |
| Smoke adjacent to fire | HE on adjacent hex reduces smoke duration by 1 (as stated). Fire spread reaching a smoke hex over a `Forest` foundation replaces smoke with Burning — the smoke is consumed by the fire. | Layering precedence: fire state overwrites smoke state. |
| Unit inside smoke when smoke dissipates | Unit is now on an open hex. No additional effect. | Smoke dissipation is a passive expiration, not a damaging event. |
| Fire reaches deep water edge | No spread into deep water (impassable, non-flammable). Fire stops at the shoreline. | Deep water does not have Cover or Foundation flammability. |
| Tank on a hex the flood front reaches | The hex becomes **Shallow water** this turn (passable, extinguishes fire — a one-turn warning), then **Deep water** next turn. A tank still on the hex when it converts to Deep water is **instantly destroyed**. The flood never displaces or teleports anyone; it only converts Foundation. | The Shallow-water turn is the telegraphed escape window: drive to a Hill (never floods) or out of the zone. Ignoring the warning is a lethal positional mistake, not an arbitrary punishment. |
| Tank on a Hill when the flood front passes | The Hill hex **never floods** — the tank is safe and dry regardless of how far the surrounding water rises. | Hills are the intended flood refuge; reaching one is the counterplay to a burst dam. |
| Minefield on any passable Foundation | Mines can be placed on any passable Foundation (Solid, Road, Sand, Shallow water, Hill). Mines work normally regardless of Foundation type. | Minefield placement and triggering are independent of Foundation type. |
| Two cover sources on same hex (e.g., smoke placed on trench) | Both layers apply simultaneously. Smoke adds a full LOS block; the trench adds **+1 ArmorRank (gate, all faces)** to the occupant. The unit inside gets both — it may fire out (smoke interior rule) **but only within the trench's 3-direction turret arc** (the trench's hull-lock / arc constraints still apply under the smoke). | Two-layer model is explicit: Cover states stack and do not replace each other unless a state-machine transition specifies it. |
| Chain ammo detonation loop | Each detonation checks adjacent units independently. There is no cap on chain length, but each unit detonates at most once per event chain. Track which units have already detonated to prevent infinite recursion. | Deterministic resolution requires an explicit visited-set for the chain. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|---|---|---|
| `design/gdd/combat-system.md` | Combat depends on Terrain | Terrain provides two distinct cover modifier types to combat resolution: (1) **Geometry armor bonuses** (Cover table "Geometry Armor Bonus" column) that feed Formula 4.1/4.2 ricochet/glancing-angle geometry as `armor_value`; (2) **ArmorRank gate deltas** (Cover table "ArmorRank Gate Delta" column) that adjust `armorRank_effective` in Formula 4.2a — only Trench (+1 all faces) and Building damaged (+1 front face) provide a non-zero gate delta. Terrain also provides: range_penalty values, the AP LOS-block rule for intact building walls, and push-destination properties: anti-tank ditch `stuck_turns` (2) causes a pushed unit to become stuck for 2 turns; cliff and deep-water destinations trigger instant-destroy; trench destination applies a push-weight modifier; minefield destination triggers minefield detonation. Data dependency. |
| `design/gdd/tank-classes.md` | Terrain depends on Tank Classes | Foundation movement-cost tables are keyed per class (Light, Medium, Heavy). Class identity is required to resolve entry MP cost and impassability, and the per-class MP budget (3/2/1) determines whether a 2-MP entry needs the difficult-entry guarantee. |
| `design/gdd/turn-structure.md` | Terrain depends on Turn Structure | Terrain ticks (fire spread, smoke countdown, burning-rubble countdown, flood advance) need a defined phase within the turn to execute. Terrain is a Rule dependency on turn-structure's phase ordering. |
| `design/gdd/crew-system.md` | Terrain depends on Crew System | Active MVP interactions: Commander-Fighter mine detection, Driver Ace Instinct minefield evasion, Heavy Bastion trench stack. **Deferred with buildings:** Gunner-Destroyer (guaranteed building destruction) has no MVP target — flag pending the deferred destructible-building system. (Driver Off-road Master removed 2026-07-12 — no terrain target remains; replacement deferred to skills rework.) |

---

## Tuning Knobs

All values below must reside in `assets/data/terrain.json` (or equivalent external data file). No terrain numeric values may be hardcoded in implementation.

| Parameter | Current Value | Safe Range | Category | Effect of Increase | Effect of Decrease |
|---|---|---|---|---|---|
| `fire_spread_delay` | 0 (spreads from burn turn 0) | 0–1 | Feel | 0 = a hex ignites its neighbors the same turn it starts burning; the wavefront advances immediately. | 1 = a hex burns one turn before it starts igniting neighbors, giving units one more turn to clear the forest; the front advances slower. Deterministic — no probability. |
| `mine_damage` | 3 | 2–5 | Gate | Mines hit harder; entering a minefield is more punishing (and more likely to overkill→detonate). | Mines are a softer deterrent; minefields shape movement less. |
| `fire_spread_turns` | 2 (burn-out after turn 2) | 1–3 | Gate | Fire blocks fire axis longer; more sustained area denial. | Fire burns out faster; less area denial, lower punishment for late movement. |
| `trench_armorrank_bonus` | +1 ArmorRank, all faces (gate) | 0–2 | Gate | +2 makes a trenched tank almost universally AP-proof; positional turtling dominates. | 0 removes the trench's defensive value entirely (leaves only its lock/arc constraints). |
| `forest_mp_penalty` | −1 MP for the activation (applied after entry) | 0 to −2 | Curve | Deeper penalty makes forest a stronger movement-denial zone. At −2 a Light entering forest is stopped dead on the entry hex, which turns forest into a near-total movement block for the whole roster | 0 removes forest's movement drag; forest is then purely an HE/HEAT screen. |
| `trench_push_weight_bonus` | +1 weight (push resist) | 0–2 | Curve | +2 makes a trenched heavy effectively unpushable; the lock-in is near-permanent. | 0 lets a trench occupant be pushed out as easily as open ground. (At the current +1 a trenched Heavy is already push-immune to the base roster — variant b.) |
| `max_trenches_per_map` | scenario-set (recommend small) | per-map | Gate | More trenches → stronger, potentially stalling defensive lines. | Fewer trenches → defense must choose which approach to fortify; anti-stalemate lever. |
| `smoke_duration` | 2 turns | 1–3 | Gate | Smoke provides longer denial windows; Light smoke-launcher becomes stronger. | Smoke is shorter-lived; tactical smoke use becomes more precise and less forgiving. |
| `flood_wave_interval` | 1 turn per wave | 1–2 | Gate | Longer interval gives players more time to react and reposition before flooding. | Faster flooding; dam destruction has more immediate and severe consequences. |
| `dam_hp` | 4 | 3–6 | Gate | Dam is harder to destroy; requires more deliberate investment from attacker. | Dam is more fragile; flooding is an easier-to-activate mechanic. |

*(Deferred knobs, removed from the MVP set 2026-07-12 with their cover types: `burning_rubble_duration`, `bush_armor_bonus`, `dense_forest_armor_bonus`. Restore when the deferred cover returns.)*

---

## Acceptance Criteria

### Functional Criteria

- [ ] Each hex correctly stores and returns its Foundation state and Cover state as independent, non-overwriting values.
- [ ] Foundation states do not change during battle except via flooding mechanics on flood-enabled maps.
- [ ] Cover state transitions follow the state machine tables exactly: forest → burning (turn 0) → burning (turn 1) → burning (turn 2) → ash. (Building/rubble transitions are deferred post-MVP.)
- [ ] Fire spreads **deterministically** as a self-terminating wavefront: at the end of each burning hex's turn, every adjacent Flammable(forest) hex enters Burning (turn 0); already-burning, Ash, and non-flammable Foundation hexes never ignite; the front advances one ring per turn and stops at forest boundaries, firebreaks (Road/Sand/water), and its own Ash. No roll.
- [ ] A burning hex is **passable**; driving through it without ending the turn there causes no fire. A unit that **ends its turn** on a burning hex gains the **Fire** status. No adjacent-hex hazard damage is applied.
- [ ] A burning hex is a **full LOS block** for both shooting and spotting; a `Forest` (non-burning) hex blocks neither and grants no armor.
- [ ] `Forest` cover grants **zero** armor (geometry and gate) and **zero** range penalty; it only screens HE/HEAT travel along the fire axis (kinetic AP/APFSDS pass).
- [ ] Moving into `Forest` applies **−1 MP for that activation**, deducted after the entry resolves so the unit can always advance at least that 1 hex; it is an MP modifier (mirrors Road's +1), not a surcharge on the entry cost. Verified per class: Light ends with 1 MP, Medium 0, Heavy 0.
- [ ] Trench grants **+1 ArmorRank on all faces** (gate only, no geometry) to its occupant, and **only** its occupant.
- [ ] A tank in a trench **cannot rotate its hull**, may aim its **turret only within the 3 hex-directions of the trench facing**, and can be **entered only from the trench's open side** (the trench is directional).
- [ ] A trench occupant is **+1 weight** for push resolution (weight-gap dependent): a trenched Light is pushable by a Heavy; a trenched Medium only by a Heavy from high ground or a Ram; a trenched **Heavy is not pushable by the base roster** (weight 4 — needs a Ram/weight upgrade). Being pushed out ejects it and restores rotation.
- [ ] Each trench on a map has all three of its rear/blind hexes physically reachable by an attacker (anti-stalemate level-design constraint); trench count per map is capped.
- [ ] Flooding advances one ring per turn from the dam: a reached non-Hill hex becomes Shallow water, then Deep water the next turn. Hill hexes never flood. A tank on a hex when it converts to Deep water is instantly destroyed. Flood never displaces or teleports a unit.
- [ ] Foundation movement never blocks a class except Deep water (impassable to all). Light pays 1 MP on Sand / Shallow water / Hill where Medium and Heavy pay 2; Light gains +1 extra MP on Road (total +2).
- [ ] A Heavy (1 MP) can enter every 2-MP Foundation as its first move of an activation and ends that move with 0 MP; the same attempt after any MP has been spent is refused. Deep water is refused in both cases. *(This is the terrain-side check that the MP economy did not re-impose the removed class barrier.)*
- [ ] Hill grants the high-ground line-of-fire rule (a shot from a Hill may target any tank on the axis, not just the first blocker — per combat-system §3.1).
- [ ] Minefield entry deals a **deterministic** `mine_damage` (default 3) to the entering unit — no roll; an overkill of a live-rack tank triggers an Ammo Detonation (universal rule).
- [ ] After minefield detonation, the hex becomes open ground (mine removed; no crater/rubble cover).
- [ ] Smoke full-blocks LOS for shooters outside; units inside can fire out. HE adjacent reduces duration by 1 turn.
- [ ] Wrecks are owned by Combat System (§3.2/§3.10): Destroyed tanks block the axis/movement for 2 turns then clear; wrecks grant no armor cover (the former terrain wreck-cover rule is removed). Terrain models no tanks-as-cover in MVP.
- [ ] Ammo detonation leaves an empty hex, deals 2 damage to adjacent units, and can chain.
- [ ] Chain ammo detonation does not re-trigger units that have already detonated in the same chain.
- [ ] Deep water entry kills any unit instantly regardless of HP.
- [ ] Shallow water entry extinguishes the entering tank's active fire at 0 additional MP and without spending its Action Token; the tank may still fire that activation.
- [ ] All numeric values are read from external data files; no terrain constants are hardcoded.

### Experiential Criteria

- [ ] In playtesting, players correctly predict fire spread behavior after observing one full fire event (no rulebook lookup required on second encounter).
- [ ] Players voluntarily use burning-forest denial as a tactical tool within the first five sessions, without being prompted by a tutorial.
- [ ] The Heavy-in-trench (ArmorRank 4 all faces, hull-locked, fixed 3-direction arc) is recognized as a legitimate power position AND as a commitment — opponents respond by pushing it out, using HEAT, or attacking from outside its firing arc rather than trying to out-armor it, indicating the tradeoff reads correctly.
- [ ] No playtester uses the phrase "I didn't know that was there" in reference to a terrain hazard other than a minefield. Minefields are the single intentionally-hidden terrain element; all others should be readable on screen.
- [ ] Flooding feels like a strategic event players can react to, not an arbitrary punishment — at least one player per session attempts to destroy or protect the dam as a deliberate objective.
- [ ] Smoke use by Light tanks is attempted by players within the first three sessions without instruction, indicating the smoke-as-tool fantasy is communicated visually.

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|---|---|---|---|
| Cover geometry bonus feeds ricochet/glancing geometry | `design/gdd/combat-system.md` | "Geometry Armor Bonus" from Cover table → `armor_value` in Formulas 4.1/4.2 (ricochet/glancing only; not the penetration gate) | Data dependency |
| Cover ArmorRank gate delta hardens penetration gate | `design/gdd/combat-system.md` | "ArmorRank Gate Delta" from Cover table → `armorRank_effective` in Formula 4.2a (**Trench +1 all faces — the only MVP gate cover**; Building-damaged deferred) | Rule dependency |
| Smoke / burning-hex full LOS block | `design/gdd/combat-system.md` | Shot declaration illegal through a full-LOS-block hex (smoke, burning); shared vision/shot blocker set | Rule dependency |
| Hazard damage bypasses armor | `design/gdd/combat-system.md` | HP damage application path (direct, non-shot) | Rule dependency |
| Road → +1 MP; forest → −1 MP + HE/HEAT block; hill → line-of-fire | `design/gdd/turn-structure.md`, `design/gdd/combat-system.md` | Re-homed terrain modifiers (Initiative system removed) | Rule dependency |
| Foundation MP costs keyed per class | `design/gdd/tank-classes.md` | Class identity (Light, Medium, Heavy), base stats, per-class MP budget | Rule dependency |
| Difficult-entry guarantee (a 1-MP Heavy can still enter a 2-MP hex) | `design/gdd/turn-structure.md` | Rule 6 | Rule dependency |
| Heavy + Bastion trench armor stack | `design/gdd/tank-classes.md` | Heavy class base front armor value (12) | Data dependency |
| Crew system ability — Commander-Fighter mine detection | `design/gdd/crew-system.md` | Commander-Fighter view +1 radius rule | Rule dependency |
| Crew system ability — Driver Ace Instinct minefield evasion | `design/gdd/crew-system.md` | Driver Ace Instinct 1-hex pre-trigger shift | Rule dependency |
| Heavy Bastion class passive bonus | `design/gdd/tank-classes.md` | Bastion +3 front armor | Data dependency |
| Terrain ticks resolve within turn phases | `design/gdd/turn-structure.md` | Phase ordering for terrain tick execution | Rule dependency |

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|---|---|---|---|
| At what point in the turn phase order do terrain ticks resolve (fire spread, smoke countdown, flood advance)? | game-designer + turn-structure author | — | ✅ RESOLVED (2026-07-12): all terrain ticks resolve in Turn Structure **Phase 2 (End-of-Turn Effects)**, after both side-phases, before Phase 3. No per-unit "owner's turn" under IGOUGO. See Interactions → Turn Structure. |
| How does flooding threaten units under the reworked Foundation layer (Shallow no longer blocks Heavy)? | game-designer | — | ✅ RESOLVED (2026-07-12): a rising front converts non-Hill low ground to Shallow water (1-turn telegraph) → **Deep water** (lethal). No displacement/teleport. Escape = reach a Hill (never floods) or leave the zone. The earlier "Stranded" rule is **void** (it depended on Heavy-impassable shallow water, now removed). See Flooding State Machine + Edge Cases. |
| Does burning-forest LOS block apply to both ranged shots AND spotting/detection, or only to ranged shots? | game-designer | — | ✅ RESOLVED (2026-07-12): **both.** Vision and shot-LOS share one blocker set — MVP full-block terrain (burning hex, smoke screen) blocks both. Living forest blocks neither. (Intact building was also a full block but is deferred post-MVP.) |
| How is the "visible hex set" itself computed — view radius (per class?), and does anything short of a full LOS block reduce vision? Bush "silhouette / intention fog" and Commander-Fighter "view +1" both lean on an unspecified vision model. | game-designer + turn-structure author | Before AI/fog is implemented | ⚠️ OPEN — out of Terrain's scope. Terrain only specifies what *blocks* the shared LOS; the *range* and information-layer (concealment) model belongs in a Turn Structure / fog spec. Flagged 2026-07-12. |
