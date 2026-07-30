# Systems Index: Iron Hex

> **Status**: Draft
> **Created**: 2026-05-30
> **Last Updated**: 2026-07-29 (/review-all-gdds: **FAIL** — ~34 блокирующих находки после июльских правок push/terrain/trench, не пропагированных в зависимые GDD и реестр. Три корневых фикса: (1) единый упорядоченный spec forced-entry resolution в combat §3.6; (2) нумерованная таблица порядка Phase 2 с владельцами; (3) единственный владелец экономики выстрелов в turn-structure. Помечены Needs Revision: turn-structure, combat-system, terrain (владельцы корневых фиксов); остальные 6 остаются In Review и трекаются отчётом. Крупнейшие структурные находки: геометрическая ветка формул осталась без потребителя (Bastion и все cover-бонусы — no-op); окоп + Spaced Armor / body-block сжимают контрплей до 1–0 гексов и запирают all-Light отряд; все три crew Veteran-выбора нефункциональны; ammo restock не учтён в экономике; AI ни разу не сверялся с террейном и не имеет модели выбора снаряда. См. design/gdd/gdd-cross-review-2026-07-29.md. Прежняя запись 2026-07-12 ниже.)
>
> **Prior**: 2026-07-12 (/review-all-gdds: FAIL→CONCERNS — sole blocker C-RF1 "Reaction AP" contradiction RESOLVED same day by removing Reaction AP entirely (canon now matches the prototype): turn-structure reconciled + dependents updated in crew/combat/upgrades/ai. turn-structure back to In Review; advisory warnings remain (C-RF3 Overwatch Redirect → skills rework; C-RF4 escaped-RF; 3c APFSDS/Autoloader; 3d detonation-safety; 3e AI HE-combo). See design/gdd/gdd-cross-review-2026-07-12.md. Prior 2026-07-03: FAIL→CONCERNS — see gdd-cross-review-2026-07-03.md)
> **Source Concept**: design/gdd/game-concept.md

---

## Overview

Iron Hex is a deterministic turn-based hex tank tactics game. Its mechanical scope
divides into a **battle core** (turn structure, combat resolution, tank classes,
terrain) that delivers the moment-to-moment and short-term loop, and a
**campaign meta** layer (campaign/operations, garage & supply, crew, upgrades) that
delivers session-level and long-term progression. A three-layer **AI** system spans
both — it plays the battle core under the same fog the player faces. The battle core
must be designed and locked first because every meta system reads from it; the AI is
designed last because it consumes the rules of every other system.

---

## Systems Enumeration

| # | System Name | Category | Priority | Status | Design Doc | Depends On |
|---|-------------|----------|----------|--------|------------|------------|
| 1 | Turn Structure & Action Points | Core | MVP | Needs Revision | design/gdd/turn-structure.md | Combat, Tank Classes |
| 2 | Combat System | Gameplay | MVP | Needs Revision | design/gdd/combat-system.md | Tank Classes, Terrain |
| 3 | Tank Classes | Core | MVP | In Review | design/gdd/tank-classes.md | — |
| 4 | Terrain | Core | MVP | Needs Revision | design/gdd/terrain.md | — |
| 5 | Campaign & Operations | Meta | Vertical Slice | In Review | design/gdd/campaign-operations.md | Garage & Supply, AI |
| 6 | Garage & Supply | Economy | Vertical Slice | In Review | design/gdd/garage-supply.md | Tank Classes, Combat |
| 7 | Crew System | Progression | Alpha | In Review | design/gdd/crew-system.md | Garage & Supply, Upgrades |
| 8 | Upgrades & Synergies | Progression | Vertical Slice | In Review | design/gdd/upgrades-synergies.md | Tank Classes, Crew System |
| 9 | AI System | Gameplay | Vertical Slice | In Review | design/gdd/ai-system.md | All battle-core + Campaign |

> **Note (2026-07-10):** The Initiative system (formerly system #5) was removed in the IGOUGO turn-structure migration; turn order is now handled inside Turn Structure via side-phases + `first_mover`. Systems renumbered 10 → 9.
>
> **Note (2026-07-12, terrain Phase-1 sync):** `terrain.md` reconciled with the post-IGOUGO / 4-ammo combat model. Forest reworked to a **single `Forest` type**: **no armor** (geometry or gate), **no LOS block**, **no range penalty** — its only combat role is an **HE/HEAT travel screen** (HE detonates, HEAT fuzes on the canopy; kinetic **AP/APFSDS pass unaffected**). Burning forest is now **passable** (fire damage only via the Fire status on a unit that ends its turn on the hex — no adjacent-hex chip) and spreads as a **self-terminating wavefront** (firebreaks = non-flammable Foundation + Ash). Flood **no longer displaces** units (Stranded rule). Terrain ticks fixed to **Phase 2**. Vision and shot-LOS share one blocker set. Touches: terrain-system (major), combat-system (§3.4 forest interaction + dependency tables). **Deferred fixes flagged:** ai-system position heuristic (`+1 stand in forest` assumes cover) and upgrades Ghost forest-ambush flavor lose their basis under the no-cover/no-concealment forest — fix in their own passes. Recommend `/review-all-gdds` after Phase 2/3.
>
> **Note (2026-07-12, terrain Foundation-layer rework):** Foundation trimmed to **six types** — Solid, Road, Sand/Wasteland, Shallow water, Deep water, and a newly-**formalized Hill / Elevation** (was only a combat §3.1 concept + a tank-classes star-table row; now a real Foundation type with high-ground line-of-fire + flood-refuge). **Mud, Ford, Rocky removed.** New movement model: **no class is terrain-blocked except Deep water** (impassable to all); class identity is a **Light-scout discount** (Light 1 AP on Sand/Shallow/Hill vs 2 for M/H; +1 extra Max Move on Road). **Shallow water now passable to all** (Heavy barrier gone). **Flooding reworked**: rising front converts non-Hill low ground Shallow→Deep water; Hills never flood; "Stranded" rule (from the same-day Phase-1) is **void**. **Driver Off-road Master crew skill removed** (no terrain target left → skills rework). Touches: terrain-system (Foundation table, flooding, interactions, edge cases, ACs, open Qs), turn-structure (move table), combat-system (§3.1 Hill note), tank-classes (star table flagged non-authoritative + reconciliation note). **Latent flag:** two terrain taxonomies (terrain.md Foundation/Cover vs tank-classes star table) still need a merge pass. Terrain gameplay Phase 3 (dual-path cover readability, D3) still OPEN.
>
> **Note (2026-07-12, Cover-layer MVP trim):** the dynamic Cover layer was trimmed to a focused MVP set on gameplay/balance grounds. **Active:** None, Forest, Burning forest (fire state), Trench, Anti-tank ditch, Minefield, Smoke screen, Ash. **Deferred post-MVP (kept in git history, not deleted):** Bush, Building (intact/damaged) + destruction state machine, Cold rubble, Burning rubble, and terrain wreck-cover. **Wrecks now owned solely by combat-system's 2-turn wreck model** (resolves the prior terrain↔combat wreck overlap; terrain models no tanks-as-cover). Minefield crater → open ground (no rubble). **Trench is the only armor-granting cover**, which effectively resolves the D3 dual-path readability concern (nothing else to confuse it with; the geometry column is now trench-only). **Deferred building hooks flagged pending** (not rewritten — belong to their own passes): HE-wall destruction (combat-system §3.4, already a "planned ability"), Gunner-Destroyer crew skill (crew-system), game-concept "blow a wall" pillar example (flagged). Bush deferral makes the vision/concealment open-question moot for MVP. Touches: terrain-system (major), game-concept (pillar example flagged), systems-index. **D3 (dual-path cover) is CLOSED** (2026-07-12): Trench redefined to **+1 ArmorRank all faces, gate-only** (geometry component dropped) — no active MVP cover feeds the geometry path, so cover reads as one rule (*trench = +1 armor rank*). Trench also gained a commitment package: **hull-locked, 3-direction turret arc, directional entry (open side only), +1 weight vs push (still pushable)**. **Forest** is now **difficult terrain** (−1 Max Move/round, floor 1 hex). Touches: terrain-system, turn-structure (rotate hull/turret restrictions + forest Max Move), combat-system (reuses existing §3.6 trench push-weight modifier — no change needed).
>
> **Note (2026-07-12, Cover balance review):** numbers-grounded balance pass on the MVP Cover layer. Findings + resolutions: **(1)** a trenched Heavy (weight 4) is **push-immune to the base roster** — accepted as design (variant b); trench GDD wording corrected from "still pushable" to the weight-gap reality; counterplay to a trenched Heavy is now **rear/blind-arc + HEAT/APFSDS** (front is impenetrable even to HEAT; side only to Heavy HEAT; rear to Heavy AP) or a **Ram** upgrade. **(2)** Added **anti-stalemate constraints** (rear-3-hexes-reachable per trench, `max_trenches_per_map` cap, HEAT/APFSDS supply must suffice to dig out trenches). **(3)** Forest −1 Max Move is currently **null for Heavy** (Max Move 1 = floor) — kept intentionally; noted it will bite Heavy once per-class Max Move is retuned. **(4)** Burning-forest front (1 ring/turn) = Heavy Max Move (1) → Heavy can't outrun wildfire; level-design must give Heavies escape routes. Minefield lethality curve (Light 100% / Med 60% / Heavy 37%) and Light gaining least from the cover set (relies on smoke+speed) noted as intended.
>
> **Note (2026-07-10, rate-of-fire):** A per-activation shot cap (base **1**) was added to close the IGOUGO alpha-strike — a tank fires at most once per turn; Reaction Fire is exempt. HE's control→kill is now a *squad* combo (ally finishes), and the **Autoloader** upgrade is the sole way to fire twice/activation. Touches: turn-structure (rule 6a/13a), combat-system (§3.4 HE squad note), upgrades-synergies (Autoloader), tank-classes. Prototype validated (88/88 tests, runner deterministic).

> **Note (2026-07-30, action economy split — AP removed):** The unified **Action Point** budget is deleted. Movement, hull rotation and ammo switching are paid from **MP** (Light 3 / Medium 2 / Heavy 1 — the MP budget absorbs the former Max Move cap, so reach is unchanged); everything a tank *does* is paid from **one Action Token per activation** (Shoot / Ambush / Push / Extinguish / Field repair — the former shot cap, generalised, and now named `action_tokens_per_turn`). **Turret rotation is free and unlimited; hull rotation costs 1 MP**, which is where the turn's central trade-off now lives (driving auto-turns the hull, and squaring it up competes with distance). Status MP debuffs floor at **0**, not 1 — a pinned tank still shoots, so no floor is needed to preserve agency. Lethality is barely affected (every class could already shoot every turn by giving up one hex); the real shift is threat range `MP + Range` = 9/8/7, i.e. contact roughly one round earlier, with `min_deployment_separation` as the compensation knob. Touches **every** GDD plus `design/ux/*`, ADR-0006/0007, and all three registries. New invariant to hold: **no upgrade or crew skill may grant an unrestricted second Action Token** — only Shoot-only / Push-only / Ambush-only ones. **Recommend a `/review-all-gdds` pass and a `/architecture-review` pass to re-confirm cross-document consistency before these leave In Review.**

---

## Categories

| Category | Description | Iron Hex Systems |
|----------|-------------|------------------|
| **Core** | Foundation everything depends on | Turn Structure, Tank Classes, Terrain |
| **Gameplay** | The systems that make the game fun | Combat, AI |
| **Progression** | How the player grows over time | Crew System, Upgrades & Synergies |
| **Economy** | Resource creation and consumption | Garage & Supply |
| **Meta** | Systems structuring runs above a single battle | Campaign & Operations |

---

## Priority Tiers

| Tier | Definition | Target Milestone | Design Urgency |
|------|------------|------------------|----------------|
| **MVP** | Required for a single deterministic battle to be playable and fun | First playable prototype | Design FIRST |
| **Vertical Slice** | Required for one complete operation (3 battles) with meta | Vertical slice | Design SECOND |
| **Alpha** | Full mechanical scope incl. crew ranks and full AI | Alpha milestone | Design THIRD |
| **Full Vision** | Endings, unlocks, modifiers, Veteran mode, victory screen | Beta / Release | Design as needed |

---

## Dependency Map

### Foundation Layer (no dependencies)

1. **Tank Classes** — base stat blocks every other system reads from.
2. **Terrain** — two-layer board substrate; cover modifiers originate here (terrain re-homes to Turn Structure Max Move and Combat line-of-fire now that Initiative was removed).

### Core Layer (depends on foundation)

1. **Combat System** — depends on: Tank Classes (per-class armor/pen/damage), Terrain (cover stacking).
2. **Turn Structure** — depends on: Combat (what shots do, end-of-turn statuses), Tank Classes (AP budgets, Max Move). Side-phase order is self-owned (`first_mover`); the Initiative system was removed (IGOUGO).

### Feature Layer (depends on core)

1. **Garage & Supply** — depends on: Combat (overkill governs capturability), Tank Classes.
2. **Upgrades & Synergies** — depends on: Tank Classes (stats modified), Garage & Supply (supply costs/slot unlocks).
3. **Crew System** — depends on: Garage & Supply (crew live in garage), Upgrades (synergy multiplier).

### Presentation/Meta Layer (depends on features)

1. **Campaign & Operations** — depends on: Garage & Supply (rewards/income), AI (difficulty escalation).
2. **AI System** — depends on: all battle-core systems (it plays them) + Campaign (per-op personality mix).

---

## Recommended Design Order

| Order | System | Priority | Layer | Agent(s) | Est. Effort |
|-------|--------|----------|-------|----------|-------------|
| 1 | Tank Classes | MVP | Foundation | game-designer / systems-designer | M |
| 2 | Terrain | MVP | Foundation | game-designer / level-designer | M |
| 3 | Combat System | MVP | Core | systems-designer | L |
| 4 | Turn Structure | MVP | Core | game-designer | M |
| 5 | Garage & Supply | VS | Feature | economy-designer | M |
| 6 | Upgrades & Synergies | VS | Feature | systems-designer | L |
| 7 | Crew System | Alpha | Feature | systems-designer | M |
| 8 | Campaign & Operations | VS | Meta | game-designer / live-ops-designer | M |
| 9 | AI System | VS | Gameplay | ai-programmer / systems-designer | L |

---

## Circular Dependencies

- **Crew System ↔ Upgrades & Synergies**: most "signature" combos pair a crew skill
  with a specific upgrade; each references the other. *Resolution*: design as a paired
  set in the same design pass; the synergy matrix is the shared interface. Neither owns
  the other's values — the matrix declares the interaction.
- **(Removed) Initiative ↔ Combat**: this cycle no longer exists — the Initiative system was
  deleted (IGOUGO migration, 2026-07-10). Combat's Suppression status now applies a −1 AP tempo
  penalty instead of an initiative modifier; there is no turn-order system for it to feed. (The
  push "Disorientation" −1 AP re-home was later dropped 2026-07-12 — push no longer debuffs AP.)

---

## High-Risk Systems

| System | Risk Type | Risk Description | Mitigation |
|--------|-----------|-----------------|------------|
| AI System | Design | Honest AI under symmetric fog must be genuinely strong or the determinism pillar collapses | Prototype utility scoring early on the MVP battle core |
| Combat System | Technical | Deterministic axis raycast + ricochet reflection must be exact (no float drift) | Integer/hex-coordinate math; unit tests for every resolution step |
| Upgrades & Synergies | Scope/Design | 24 upgrades × crew skills = large interaction space prone to degenerate combos | Synergy/anti-synergy matrix reviewed via /review-all-gdds and /balance-check |
| Terrain | Technical | Dynamic terrain (fire spread, destruction, flooding) is stateful and order-sensitive | Define end-of-turn resolution order explicitly in Turn Structure |

---

## Progress Tracker

| Metric | Count |
|--------|-------|
| Total systems identified | 9 |
| Design docs started | 9 |
| Design docs reviewed | 0 |
| Design docs approved | 0 |
| MVP systems designed | 4/4 (draft) |
| Vertical Slice systems designed | 4/4 (draft) |

---

## Next Steps

- [ ] Review and approve this systems enumeration
- [ ] Run `/design-review` on each completed GDD
- [ ] Run `/review-all-gdds` for cross-system consistency
- [ ] Run `/gate-check pre-production` when MVP systems are approved
- [ ] Validate AI + Combat with `/prototype` before committing to Production
