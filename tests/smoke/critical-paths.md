# Smoke Test: Critical Paths — Iron Hex

**Purpose**: Run these checks in under 15 minutes before any QA hand-off.
**Run via**: `/smoke-check` (reads this file)
**Gate**: All BLOCKING items must pass; Advisory items are noted but do not block.
**Update**: Add entries as each new system is implemented.

---

## Core Stability (always run — update as engine is wired up)

| # | Check | Type | System | Added |
|---|---|---|---|---|
| 1 | Game launches to main menu without crash | BLOCKING | Engine | Scaffolding |
| 2 | New game / session can be started | BLOCKING | Engine | Scaffolding |
| 3 | Game exits cleanly without crash | BLOCKING | Engine | Scaffolding |

---

## Battle Core (add when combat system is implemented)

| # | Check | Type | System | Added |
|---|---|---|---|---|
| 4 | A battle loads with a valid hex map and 3+3 units | BLOCKING | Battle Map | — |
| 5 | Player can select a friendly unit (Unit Selection pattern) | BLOCKING | Turn Structure | — |
| 6 | Player can move a unit to a valid hex | BLOCKING | Turn Structure | — |
| 7 | Player can fire at an enemy unit — shot resolves deterministically | BLOCKING | Combat | — |
| 8 | Enemy AI takes its turn without hanging or crashing | BLOCKING | AI System | — |
| 9 | Battle ends on victory condition (Annihilation, KotH, etc.) | BLOCKING | Turn Structure | — |
| 10 | Battle ends on defeat (all friendly tanks disabled/destroyed) | BLOCKING | Turn Structure | — |

---

## Campaign / Garage (add when meta-systems are implemented)

| # | Check | Type | System | Added |
|---|---|---|---|---|
| 11 | Inter-battle flow completes (trophies → mission select → squad formation → battle) | BLOCKING | Campaign | — |
| 12 | Supply spend (repair) deducts correct amount and persists | BLOCKING | Garage / Supply | — |
| 13 | Campaign save completes without error | BLOCKING | Save/Load | — |
| 14 | Campaign load restores correct state (supply, crew, upgrades) | BLOCKING | Save/Load | — |

---

## Performance (advisory — check on target hardware)

| # | Check | Type | Notes |
|---|---|---|---|
| 15 | No visible frame drops during a full battle (60 fps target) | Advisory | Test on minimum spec hardware |
| 16 | No memory growth over a 10-minute session | Advisory | Godot memory monitor |
| 17 | AI turn resolves in ≤ 100 ms per unit on minimum spec Android | Advisory | Perf spike required pre-release |

---

## How to Add a New Entry

When a new system is implemented, add a row to the appropriate table:
- Set **Type** to BLOCKING (logic/data correctness) or Advisory (feel/performance)
- Set **System** to the owning GDD system name
- Set **Added** to the sprint or story ID

Remove placeholder `—` rows only after the system is implemented.
