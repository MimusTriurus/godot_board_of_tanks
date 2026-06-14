---
name: project-iron-hex
description: Iron Hex game concept — deterministic turn-based hex tank tactics. Key design pillar and all authored GDDs.
metadata:
  type: project
---

Iron Hex is a deterministic turn-based hex-grid tank tactics game. Core pillar is Determinism — no hit RNG; outcomes are functions of facing, distance, and armor zone. Only RNG is D6 crit table triggered by knowable conditions.

**GDDs authored as of 2026-05-30:**
- `design/gdd/combat-system.md` (Status: Draft)
- `design/gdd/campaign-operations.md` (Status: Draft) — 5-operation meta-layer, branch mechanics, inter-battle flow, ratings, persistent unlockables, Veteran difficulty, Game Over

**Key mechanical facts:**
- Four-step shot resolution: axis check → ricochet → penetration → crit roll
- Three projectile types: AP (ricochets, pen 6 medium base), HE (AoE, damage 4, always Concussion, no crit roll), HEAT (fixed pen 7, angle-immune, guaranteed Fire on side/rear)
- Three tank states: Active (HP>0), Disabled (HP=0, obstacle), Destroyed (HP=−1 or Ammo Detonation)
- Overkill thresholds: Light=2, Medium/SPG=3, Heavy=4 (excess damage to skip Disabled)
- Fire status: 3-turn countdown; Turn 3 auto-detonation if not extinguished
- Ammo Detonation: hex Empty, crew Killed, 2 splash damage adjacent, chain detonation possible
- Push system: weight-based (Light=1, Medium/SPG=2, Heavy=3); destination hex determines outcome

**Sibling GDDs cross-referenced (not yet authored as of 2026-05-30):**
- `design/gdd/tank-classes.md`
- `design/gdd/terrain.md`
- `design/gdd/turn-structure.md`
- `design/gdd/crew-system.md`
- `design/gdd/upgrades-synergies.md`

**Why:** Documenting for session continuity — combat system is the densest rules document and anchors all other GDDs.

**How to apply:** Use these facts when authoring sibling GDDs or reviewing cross-system consistency. Verify combat-system.md is still current before relying on specific values.
