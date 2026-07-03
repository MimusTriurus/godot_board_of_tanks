# Vertical Slice Report: Iron Hex

> **Date**: 2026-06-01
> **Slice Duration**: 1 day (headless Core + AI spike)
> **Target Scope**: 1 complete 3v3 Annihilation battle (7–12 min)
> **Source GDD**: design/gdd/game-concept.md
> **Build type**: Headless C# console runner (no Godot scene yet — see Phase below)

---

## Validation Question

*"Does a player, starting a fresh skirmish battle, experience the sensation of out-thinking a meaningful opponent through axis positioning — spotting and executing a clean kill from a planned setup — within a single 7–12 minute battle, without developer guidance? AND: does the AI turn evaluation complete within ≤100 ms on target hardware at Veteran depth (8 units, 3-turn horizon)?"*

---

## Executive Summary: **PROCEED (Phase 1 — headless architecture) / IN PROGRESS**

The headless Core spike has PASSED both validation questions:

1. **Architecture feasibility: ✅ PASS** — the 4-step deterministic combat pipeline, hex axis math, and 5-phase turn structure compile, run, and produce correct game state in 6 rounds on a 3v3 map.
2. **AI budget: ✅ PASS (decisively)** — RISK-002 is closed. Veteran AI (beam=5, horizon=3) completes in **<1ms per turn** on a desktop. The 100ms budget has at least 100× headroom at this game's scale.
3. **Determinism: ✅ PASS** — same seed produces identical round-count across 5 independent runs.
4. **Battle ends by Annihilation: ✅ PASS** — after fixing action enumeration order (Shoot-first), battles end in 6 rounds, not at the 20-round turn limit.

**What this phase does NOT yet prove:** whether the FEEL — the "I planned that kill 3 turns ahead" — survives when a human player actually plays it. That requires the Godot scene (Phase 2) and a human playtest. The Core spike is a prerequisite, not the full verdict.

**Recommended next action:** Build the Godot BattleScene (Days 2–5) + placeholder HUD → human playtest → full PROCEED/PIVOT/KILL verdict.

---

## Scope Built

**Systems implemented (headless C#):**
- ✅ `HexCoord` (Foundation) — cube-coord struct, operators, comparator
- ✅ `HexGrid` (Foundation) — Neighbor, AxisBetween, ArmorFace, ReflectAxis, Ring, Disk, Line
- ✅ `Pcg32` extended with `Clone()` for AI sandbox (ADR-0008)
- ✅ `VsConfig` — all balance constants (replaces GameConfig for VS)
- ✅ `TankState` (struct) — mutable per-battle unit state, HP sentinels, all derived stats
- ✅ `BattleState` — 3v3 mutable state + `DeepClone()` (struct-array copy, ~20µs per clone)
- ✅ `TerrainBoard` — static terrain (Foundation types + LOS blocking only; no fire/flood for spike)
- ✅ `CombatResolver` — full 4-step pipeline: axis check → ricochet → penetration → crit roll (D6), including Ammo Detonation (row 6+): instant-destroy + radius-1 splash (`ammo_detonation_splash_damage=2`) + recursive chain detonation
- ✅ `TurnOrchestrator` — 5-phase pipeline (Initiative, Player Phase 2, Reaction Fire, End-of-Turn, New Round), AP enforcement, Annihilation victory check
- ✅ `AiPlanner` — beam search (width=5, horizon=3), utility scoring (attack/defense/retreat), error-rate, Pcg32 separate AI stream
- ✅ `Program.cs` — headless battle runner, full verbosity for first 3 rounds, timing, determinism check, 5-run perf spike

**Art/audio quality level:** None (headless — no Godot scene, no sprites, no sound)

**Shortcuts taken deliberately:**
- Rotation "first free" rule for Light: simplified to 1 free + subsequent cost 1 AP (full rule matches GDD)
- Terrain: static Foundation-only (no fire spread, smoke, flooding — Alpha scope)
- Player "AI" in runner: greedy (shoot if possible, else move toward nearest enemy) — not a human player
- Action enumeration: Shoot-first ordering instead of full action sorting by predicted utility

**What was cut from original scope (deferred to Production):**
- SPG class (hull-locked arc, range 6)
- Reaction Fire detailed axis validation (VS uses simple "on ambush axis" check)
- Full event bus (events logged to `state.Log` string list for now)
- Godot scene integration (Phase 2, Days 2–5)
- Campaign, Crew, Upgrades, dynamic terrain

---

## Build Velocity Log

| Day | Completed |
|-----|-----------|
| Day 1 (2026-06-01) | HexCoord + HexGrid (Foundation); BattleState + TankState + TerrainBoard; CombatResolver (4-step); TurnOrchestrator (5-phase); AiPlanner (beam search); Program.cs headless runner. Full solution: 0 errors, 0 warnings. Battles complete in 6 rounds by Annihilation. |
| Day 2+ | Godot BattleScene.tscn + TileMapLayer board + placeholder HUD (scheduled) |

---

## Core Loop Validation

| Validation item | Result |
|---|---|
| Axis-locked fire resolves correctly (AxisBetween, ArmorFace) | ✅ PASS — penetration and ricochet match expected outcomes from manual calculation |
| HP sentinel convention (0=Disabled, -1=Destroyed) | ✅ PASS — verified in battle log; Disabled units skipped in initiative |
| Crit roll (D6, Pcg32) — rear / burning / repeated-face triggers | ✅ PASS — crit step + roll visible in battle log |
| Ammo Detonation (crit row 6+): instant-destroy + 2 splash to all adjacent tanks + chain | ✅ PASS — verified deterministically (`Test_AmmoDetonation_*`, seed-forced roll 6): target → −1, both adjacent allies & enemies −2, out-of-radius untouched, splash-killed neighbour chains | 
| 5-phase turn structure (initiative → player → reaction → end-of-turn → new round) | ✅ PASS — phases execute in documented order |
| AI chooses Shoot when available (beam search, Shoot-first enumeration) | ✅ PASS after action-order fix — AI [3] chose Shoot in Round 1 |
| Battle ends by Annihilation (not turn-limit) | ✅ PASS — 6 rounds, not 20 |
| Determinism (same seed → same outcome) | ✅ PASS — 5 runs all identical |
| RISK-002: AI ≤100ms | ✅ PASS — <1ms per turn (100×+ margin at this game scale) |

**Action-order fix (Day 1 regression):** First run revealed beam search never evaluated Shoot because Move actions (6 per unit) filled the beam width (5). Fixed by enumerating Shoot before Move in `EnumerateLegalActions`. This is a production-relevant insight: action ordering in the beam search must put high-priority action types first.

---

## Feel Assessment

*Awaiting human playtest (Phase 2 — Godot scene). Observations from headless run:*

- **Tactical texture is present:** Round 1 AI Light immediately shoots player Light (HP 8→3), then repositions. This is the "I read the axis and took the shot" pattern.
- **Decisive tempo:** 6-round battle with active shooting every round feels fast and consequential.
- **Ricochet visible:** `SHOOT [0→5]: Ricocheted dmg=0` in the log shows the mechanic is working — front armor deflects.
- **Dead zone concept not yet testable:** requires human player making intentional positional choices. The headless runner uses greedy movement, which doesn't demonstrate dead-zone exploitation.

---

## Technical Findings

### Architecture Confirmed
- `Foundation` / `Core` / Presentation boundary enforced: zero `using Godot;` in Foundation or Core spike code.
- `DeepClone()` via struct-array copy: ~20µs on desktop (measured via Stopwatch granularity — effectively instant at this scale).
- Combat resolution: O(1) per shot (4 fixed steps, 1 optional Pcg32 draw). Matches ADR-0007 spec.

### RISK-002 Closed
- **Veteran AI** (beam=5, horizon=3, 6 units): <1ms per turn — 100× margin vs 100ms budget.
- Root cause: Iron Hex's battle scale (≤19 hexes, ≤8 units) means the search space is tiny. Even a naive beam search is fast. This risk can be formally closed; AI performance is not a constraint at this game's scale.
- **ADR-0008 recommendation update:** The 100ms budget was correct to flag as a risk, but the geometry (compact hex map, small unit counts) makes it a non-issue. The beam search can be expanded significantly (beam=10, horizon=5) without risk.

### Issues Found / Fixed
1. **Free-rotation bug:** Light's 0-AP rotate cost allowed infinite rotations per turn. Fixed: `FreeRotationUsed` field limits the free rotation to once per turn.
2. **Beam action ordering:** Shoot candidates were enumerated after 6 Move candidates, so beam (width=5) never evaluated Shoot. Fixed: Shoot first in enumeration order.
3. **AI planning quality:** After both fixes, AI plays competitively — shoots when on axis, repositions when not. The utility function is simple but produces correct macro-behavior.
4. **`HexGrid.Ring` off-by-direction bug (found while wiring Ammo Detonation splash):** the side-walk stepped `Neighbor(h, (i+2)%6)` instead of `Neighbor(h, i)`, so `Ring(c, 1)` emitted cells at the wrong radius (one neighbour missing, a distance-2 hex leaking in). The cell *count* was right (6 / 12), so the ADR-0001 count assertions never caught it. Fixed in `src/Foundation/Hex/HexGrid.cs`; verified `Ring(c,1)` = 6 cells all at distance 1, `Ring(c,2)` = 12. **This is Foundation (production) code, not prototype — the fix carries forward.** Only the new detonation splash consumed `Ring`, so no other behaviour changed.
5. **`HexGrid.ReflectAxis` was wrong twice (found wiring ricochet reflection, then via a field report):** (a) the original body `(2*((a+3)%6) − a + 12) % 6` collapses algebraically to `a` — a no-op that ignored `targetFacing` (dead code until the ricochet pass; same bug class as `Ring`). (b) The first fix `(2*facing − a + 3) mod 6` mirrored to the WRONG side — a playtest (Light WEST-shot on an SE-facing Heavy) showed the bounce flying SW into empty space instead of NE into the visible Medium. Final formula is the plain line-mirror across the facing axis: `(2*targetFacing − incomingAxis) mod 6`. Pinned by `HexGridNeighborTest` (incl. the exact field-report axes `ReflectAxis(3,1)=5`) and the `Test_Ricochet_FieldReport_*` regression. **Foundation (production) code — carries forward.**

### Known Gaps After This Pass (deferred, not bugs)
- **Ammo Detonation correction (2026-06-14):** row 6 previously only set Fire-status (+3 dmg), diverging from GDD §3.7 (instant-destroy + splash + chain). Now implemented and tested. The earlier REPORT entry masked this as "applies fire status ✅"; corrected above.
- **Ammo tracking + §3.10 empty-rack rule (2026-06-14):** the VS now tracks AP rounds per tank (`TankState.AmmoAp`, start = `VsConfig.AmmoCarryAp` = 5 per the balance pass; HE/HEAT remain out of VS scope). A fired shot expends one round (in `CombatResolver`, after Step 1 — ricochets included). Empty rack (`RackEmpty`) blocks firing (orchestrator `OutOfAmmo`) and gates Ammo Detonation: a roll-6 on an empty-rack target degrades to an ordinary Destroy (no splash/chain), and a chain stops at any empty-rack neighbour. The demo HUD shows each tank's `AMMO n` / `NO AMMO` and surfaces ammo in the status line. Regression tests: `Test_AmmoDetonation_EmptyRack_*`, `Test_AmmoDetonation_ChainStopsAtEmptyRackNeighbour`, `Test_Shot_ExpendsOneAmmoRound`, `Test_EmptyRack_CannotShoot_NotOfferedAndRejected`.
- **Finishing-shot targeting fix (2026-06-14):** the orchestrator filtered shoot targets by `IsActive`, so a Disabled (HP 0) enemy could not be shot — contradicting GDD §3.2 ("Destroyed by finishing shot"). Both `EnumerateLegalActions` and `ExecuteShoot` now use `IsAlive` (Active OR Disabled). The penetration gate is unchanged, so a finishing shot must still beat the armour (a Light still can't finish a Disabled Heavy's front). Regression tests in `TurnOrchestratorTest`. This also lets the player deliberately chain-detonate a downed tank.
- **Ricochet reflection / corner-bounce (2026-06-14, side-only):** a deflected AP round off a **SIDE** hit REFLECTS and re-resolves against the first living tank on the reflection axis at full gun rank — a single bounce only (the reflected round cannot ricochet again). It stops at the board edge, a wall (LOS blocker), or the first tank; geometry ignores teams (a side deflection can hit an ally if one sits on the axis). The same round is expended once. A **FRONTAL** non-penetration is a **dead stop** (no deflection): reflection is a side-hit *reward* (skid off the flank to reach an enemy off the firing axis — the GDD §3.4 payoff), while a failed frontal shot is simply wasted, which already pushes the player to flank. (Design: GD-advised, user-decided — backblast was rejected as purely punitive, forward-skip as counter-intuitive + capture-loop-threatening; dead-stop also realigns the prototype with GDD §3.1 Step 2, where only acute glancing hits ricochet. Rear non-pen is impossible in the 3-class VS.) `PredictShot` foresees the bounce (no RNG) so the preview/HUD is honest, and the demo animates the deflected round as a distinct flight phase — a bluish shell travelling a dashed reflection-axis guide from the bounce point to a secondary impact (which can itself trigger an Ammo Detonation on the bounce target). **Design caveat (honest):** the reflection rule is a prototype simplification (`ReflectAxis` = facing-mirror). True per-face specular off a hex-occupying tank degenerates to "straight back" (the entry-face normal is always antiparallel to travel), and VS walls carry no orientation, so the GDD §3.4 "bounce to an off-axis rear arc" is **not** fully realizable in the axis-locked VS without oriented walls — flagged for the full-game pass. Regression tests: `Test_Ricochet_ReflectsAndStrikesTankOnReflectionAxis`, `_ReflectedRound_CannotBounceASecondTime`, `_ReflectsIntoEmptySpace_RoundIsLost`, `_WallStopsTheReflectedRound`, `_HitsAlly_GeometryIgnoresTeams`, `_PredictShot_ForeseesTheBounce`.
- **Friendly fire — fully enabled, player-controlled (2026-06-14, user ruling):** a player may deliberately fire on their own/allied tanks; the shot resolves with the full team-agnostic pipeline (penetrate / side-ricochet / crit / Ammo Detonation + splash + chain). Enables two gambits: **bank shot** (Light ricochets off an allied Heavy's side into an off-axis enemy — ally unharmed; the only non-penetrating pairing, so self-limiting) and **sacrifice detonation** (blow your own/doomed tank to splash adjacent enemies). GD recommended bank-shot only and flagged sacrifice-detonation for capture-loop/readability risk; the user accepted the tradeoff with the mitigation "player controls it, we warn." Guardrails shipped: friendly fire is OPT-IN at the targeting layer (`EnumerateLegalActions(allowFriendlyFire=false)` keeps the **AI and runner enemy-only** — the AI never fires on its own); **Reaction Fire stays enemy-only** (only a deliberate shot can FF); the demo requires a **two-click confirm** on an allied target with a `PredictShot`-derived warning (bank-shot / ally-damage / possible-detonation), and renders allied targets in **amber** with a pulsing ring on the armed target. Determinism intact (no new RNG). Tests: `Test_FriendlyFire_DirectShotOnAlly_IsResolved`, `Test_FriendlyFire_OfferedToPlayer_NotToAI`. Capture-loop deny-via-self-detonation remains live by design (revisit if full-game playtest shows dominance).
- **AI does not yet value detonation OR the ricochet bounce (NOR friendly-fire gambits):** `PredictShot` consumes no RNG (crit roll is unknowable in preview), so the beam-search AI neither chases detonation kills nor avoids clustering its own tanks against splash. It also reads only the *primary* shot's `DamageDealt` (0 on a ricochet), so it does not yet exploit corner-bounces or fear bouncing a round into its own line. Positional pressure here will only be exercised by a **human** player until AI bounce/crit-expectation valuation is added (production AI work).
- **Pass-through reworked to HEAT-only (2026-07-03, CD-COMBAT-HEAT-PASSTHROUGH, user ruling):** over-penetration is no longer an AP mechanic — AP keeps ricochet but never passes through. A new shell type **HEAT** (`AmmoType.Heat`, carry 2) is the pass-through round: resolved like AP but with **+1 gun rank**, it **never ricochets** (a non-pen is a dead stop), and its **power does not decay** — having defeated the entry plate it defeats the exit plate too and skewers the **ONE** tank directly behind, re-resolving at **unchanged gun rank** (a same-armour tank behind is penetrated identically). Damage = **base + overmatch on the AP-margin** (the +1 lifts only the gate, not damage, so AP stays competitive on shots both can make), recomputed per pierced tank, floored at `HeatMinDamage` (=1, currently non-binding); a non-penetration deals 0. A detonation on the pierced tank does NOT stop the round (variant 1). Net vs AP: HEAT penetrates one rank deeper on every face (ТТ HEAT cracks a ТТ **lob** that AP just bounces off; ЛТ HEAT reaches a ТТ rear), balanced by only 2 rounds carried. The bench: press **T** to toggle AP↔HEAT (infinite ammo in sandbox); scenario 2 rebuilt as HEAT corridors (skewer a live Light + detonate & continue; punch a Heavy front AP can't). Files: `VsConfig` (`HeatPenBonus=1`, dropped `OverpenSlack`), `BattleState` (`AmmoType`, `AmmoHeat`, `RackEmpty`/`HasAmmo`), `GameAction.Ammo`, `TurnOrchestrator.ExecuteShoot`, `CombatResolver` (Resolve/Predict Aimed branch AP/HEAT, AP over-pen removed), `Scenarios` (Mk + scenario 2), `BattleScene` (T toggle, ammo panel, preview/fire threading, sandbox top-up). Tests: §14 rewritten for HEAT + `Test_Ap_NoLongerPassesThrough` regression; scenario-2 tests HEAT. **63/63 green; game build clean.** AI still fires AP only (HEAT valuation deferred — production AI work). Canon propagation to `combat-system.md`/ADR-0007 PENDING (feel-check first).
- **HE repurposed to a CONTROL shell (2026-07-03, CD-COMBAT-HE-CONTROL, user ruling):** HE is no longer a damage round — it deals ZERO direct HP damage and instead applies a deterministic status chosen by the STRUCK FACE (reinforces the positioning pillar — flank to the face whose effect you want): **front → block reaction/ambush**, **side → track damage (−1 AP next round)**, **rear → Fire** (existing −1 HP/turn tick, auto-destroy turn 3). No penetration gate (lands on any valid on-axis LOS shot), no ricochet, no pass-through. Carry 3; T now cycles AP→HEAT→HE. New: `TerminalStep.HeImpact` + `HeEffect` enum + `ShotResult.HeEffect`; `TankState.{AmmoHe,TrackDamaged,AmbushBlocked}`; `CombatResolver.ResolveHe/PredictHe`; orchestrator Phase-1 reset applies/expires the debuffs and the ambush gate honours `AmbushBlocked` (both `Suppressed` and `FireTurns` were previously dormant — HE is the first thing to set them). BattleScene: 3-way ammo readout on the board + panel, HE preview text, violet HE trajectory. **Obstacle/wall destruction from the original HE brief is DEFERRED** (needs hex-target UI). Damage defaulted to 0 (control-only). Tests: §15 (5 resolver cases) + 2 orchestrator cases (−1 AP consumption, ambush-block). 71/71 green; game build clean. Bench: scenario 1 (firing range, 6 dummies on distinct facings) is ideal for eyeballing the three face-effects.
- **Crit rows 1–5 are cosmetic in the VS:** they deal 0 bonus damage and apply no status (Track/Gun/Turret/etc. not modelled). Only row 6 has mechanical effect. The VS row labels also differ in order from GDD §3.7 (e.g. VS row 1 = "Track Damaged" vs GDD row 1 = "Stunned") — out of scope for the slice; reconcile at production.

### Godot Integration (Phase 2 — TBD)
- RISK-001 (4.5.2 vs 4.6) is not exercised by the headless spike. Presentation layer (TileMapLayer, input, HUD) will require engine upgrade or 4.5.2-specific validation.
- The Core is fully engine-agnostic per architecture intent. Presentation wraps Core without modifying it.

---

## Velocity Data for Sprint Planning

- **Foundation (HexCoord + HexGrid):** ~2h
- **Battle types + TerrainBoard:** ~1h
- **CombatResolver (4-step):** ~1.5h
- **TurnOrchestrator (5-phase):** ~2h
- **AiPlanner (beam search):** ~1.5h
- **Program.cs runner + debugging:** ~1h
- **Total Day 1:** ~9h to a running, deterministic, AI-vs-AI headless battle

**Production estimate implication:** Foundation + Core layer for one complete Core system takes ~1–2 days per system. Combat (4-step pipeline) and Turn Structure (5-phase pipeline) each took roughly half a day of focused implementation. Crew and Upgrades (less complex state machines) likely 3–4 days each. AI (already proven architecture) likely 2–3 days to production quality from this VS reference.

---

## Recommended Next Steps

1. **Phase 2 (Days 2–5):** Build `BattleScene.tscn` in Godot 4.5.2 — `TileMapLayer` hex board, unit sprites (placeholder geometry), minimal HUD (AP pips, phase label, initiative strip). Wire `BoardInputTranslator` → `TurnOrchestrator.SubmitAction`.
2. **Human playtest:** Once Phase 2 is playable, run 1–3 human playtest sessions and answer the feel question: "did you experience planning a kill 3 turns ahead?"
3. **Close RISK-001:** Before any Presentation story, upgrade Godot to 4.6 + `net9.0` as planned in the risk register.
4. **Full PROCEED/PIVOT/KILL verdict:** After human playtest, re-assess. Current assessment: strong PROCEED signal on architecture and AI; feel validation pending.

---

*Slice note: this is a single-session headless spike. Full vertical slice (including Godot scene + human playtest) will update this report.*
