# Systems Index: Iron Hex

> **Status**: Draft
> **Created**: 2026-05-30
> **Last Updated**: 2026-05-31 (Turn Structure → Needs Revision: dead-tie rule superseded by ADR-0006 §6)
> **Source Concept**: design/gdd/game-concept.md

---

## Overview

Iron Hex is a deterministic turn-based hex tank tactics game. Its mechanical scope
divides into a **battle core** (turn structure, combat resolution, tank classes,
terrain, initiative) that delivers the moment-to-moment and short-term loop, and a
**campaign meta** layer (campaign/operations, garage & supply, crew, upgrades) that
delivers session-level and long-term progression. A three-layer **AI** system spans
both — it plays the battle core under the same fog the player faces. The battle core
must be designed and locked first because every meta system reads from it; the AI is
designed last because it consumes the rules of every other system.

---

## Systems Enumeration

| # | System Name | Category | Priority | Status | Design Doc | Depends On |
|---|-------------|----------|----------|--------|------------|------------|
| 1 | Turn Structure & Action Points | Core | MVP | Needs Revision | design/gdd/turn-structure.md | Initiative, Combat |
| 2 | Combat System | Gameplay | MVP | In Review | design/gdd/combat-system.md | Tank Classes, Terrain |
| 3 | Tank Classes | Core | MVP | In Review | design/gdd/tank-classes.md | — |
| 4 | Terrain | Core | MVP | In Review | design/gdd/terrain.md | — |
| 5 | Initiative | Core | MVP | In Review | design/gdd/initiative.md | Tank Classes, Terrain |
| 6 | Campaign & Operations | Meta | Vertical Slice | In Review | design/gdd/campaign-operations.md | Garage & Supply, AI |
| 7 | Garage & Supply | Economy | Vertical Slice | In Review | design/gdd/garage-supply.md | Tank Classes, Combat |
| 8 | Crew System | Progression | Alpha | In Review | design/gdd/crew-system.md | Garage & Supply, Upgrades |
| 9 | Upgrades & Synergies | Progression | Vertical Slice | In Review | design/gdd/upgrades-synergies.md | Tank Classes, Crew System |
| 10 | AI System | Gameplay | Vertical Slice | In Review | design/gdd/ai-system.md | All battle-core + Campaign |

---

## Categories

| Category | Description | Iron Hex Systems |
|----------|-------------|------------------|
| **Core** | Foundation everything depends on | Turn Structure, Tank Classes, Terrain, Initiative |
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
2. **Terrain** — two-layer board substrate; cover and initiative modifiers originate here.

### Core Layer (depends on foundation)

1. **Initiative** — depends on: Tank Classes (base values/caps), Terrain (modifiers).
2. **Combat System** — depends on: Tank Classes (per-class armor/pen/damage), Terrain (cover stacking).
3. **Turn Structure** — depends on: Initiative (round order), Combat (what shots do, end-of-turn statuses).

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
| 3 | Initiative | MVP | Core | systems-designer | S |
| 4 | Combat System | MVP | Core | systems-designer | L |
| 5 | Turn Structure | MVP | Core | game-designer | M |
| 6 | Garage & Supply | VS | Feature | economy-designer | M |
| 7 | Upgrades & Synergies | VS | Feature | systems-designer | L |
| 8 | Crew System | Alpha | Feature | systems-designer | M |
| 9 | Campaign & Operations | VS | Meta | game-designer / live-ops-designer | M |
| 10 | AI System | VS | Gameplay | ai-programmer / systems-designer | L |

---

## Circular Dependencies

- **Crew System ↔ Upgrades & Synergies**: most "signature" combos pair a crew skill
  with a specific upgrade; each references the other. *Resolution*: design as a paired
  set in the same design pass; the synergy matrix is the shared interface. Neither owns
  the other's values — the matrix declares the interaction.
- **Initiative ↔ Combat (via statuses)**: Combat emits Suppression/Disorientation that
  modify Initiative; Initiative orders the round in which Combat resolves. *Resolution*:
  status effects are owned by Combat as data; Initiative consumes them read-only each round.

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
| Total systems identified | 10 |
| Design docs started | 10 |
| Design docs reviewed | 0 |
| Design docs approved | 0 |
| MVP systems designed | 5/5 (draft) |
| Vertical Slice systems designed | 4/4 (draft) |

---

## Next Steps

- [ ] Review and approve this systems enumeration
- [ ] Run `/design-review` on each completed GDD
- [ ] Run `/review-all-gdds` for cross-system consistency
- [ ] Run `/gate-check pre-production` when MVP systems are approved
- [ ] Validate AI + Combat with `/prototype` before committing to Production
