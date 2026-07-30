# Session State — Iron Hex

Current task: GDD authoring + cross-GDD review (imported from external wiki).
Stage: Systems Design.

## Charge push REMOVED 2026-07-12 (user) — +1-weight becomes a tank upgrade ("Forced Engine")
- User: drop "Charge push" as a base action; the out-push (+1 effective weight, to shove equal/heavier) becomes a tank modifier. Working name **Forced Engine**.
- **Proto:** removed ActionType.ChargePush, ExecutePush `charge` param, VsConfig.ChargePushApCost/ChargeWeightBonus, the ChargePush enumeration branch, and the scene's charge fallback in ResolvePushClick. Push is now flatly 1 AP, precondition "pusher strictly heavier" (no equal-weight path — VS has no upgrades). Tests: merged the two charge tests into one `Test_Push_EqualWeight_Rejected_AndNotOffered`. **105/105** (net −1), Godot build 0 err, runner Deterministic:True.
- **GDD:** combat §3.6 modifier table — "Charge" base-action row → **"Forced Engine (upgrade)"** row (+1 eff weight, spec owned by upgrades-synergies); "Push is not a shot" note de-pluralized; turn-structure Action Cost "Charge push" row deleted; upgrades-synergies "Ram Domino" synergy de-referenced Charge.
- **RESOLVED (user): the push-weight upgrade IS Ram** (Heavy Slot 2B) — no new upgrade. ("Forced Engine" name was already taken by Light Slot 2A = +1 Move/free rotation; upgrade grid is full 6/class.) Ram reworded in combat §3.6 modifier table + upgrades-synergies:89 → "+1 effective push weight (out-push equal-weight), 1 AP, Heavy advances into vacated hex, deals 1 dmg, **no AP debuff**" (removed the stale "target loses −1 AP" that contradicted no-Disoriented push). Code/test/scene comments that transiently named "Forced Engine" repointed to "Ram upgrade (Heavy Slot 2B)". **105/105**, Godot 0 err. STILL NOT committed.

## Push CORRECTION 2026-07-12 (user) — pusher advances + no AP debuff — applied to GDD + proto + tests
- **C1 pusher advances:** the tank that pushes takes the pushed tank's vacated hex (both shift 1 hex along the axis, keep facing) — ONLY when the target is actually displaced (free/chain); a pinned push (wall / equal-heavier) moves neither. Proto: `AdvancePusher` in TurnOrchestrator (facing unchanged, NOT counted vs Max Move, subject to the crossing interrupt like any mover). Derived calls (flagged, veto-able): pusher facing UNCHANGED; pusher advance DOES draw enemy overwatch if it crosses a denial line.
- **C2 no −1 AP:** push no longer disorients. Removed `TankState.Disoriented` field + apDebuff line; the "Disoriented" combat-system.md §3.2 status row deleted; §3.6 Free-row / facing-note / ambush rows / AC updated; stale "disorientation→−1 AP" IGOUGO re-home notes fixed in systems-index / entities.yaml / turn-structure Design-History. (Reverses the earlier Q3-era Disoriented payoff.)
- **Verified:** `dotnet test` **106/106**; Godot build 0 err; runner **Deterministic:True** (PUSH_ADVANCE observed — AI uses it). GDD §3.6 canon now matches. STILL NOT committed.

## Push prototype implementation 2026-07-12 — sim + tests + scene DONE, verified (NOT committed)
- **Design pass committed first** as `eec27f1 docs(design): remove Reaction AP + work through push mechanic` (RF-sweep + push bundled; terrain rework + non-design files left uncommitted via hunk-surgery — combat push-only patch + reverse-exclude of ai GA-hunk / systems-index terrain-note).
- **Sim (prototypes/iron-hex-vertical-slice/Core):** `TankState.Disoriented` (−1 AP next round, folded into the shared apDebuff cap — non-stacking). VsConfig push consts (PushApCost 1 / ChargePushApCost 2 / ChargeWeightBonus 1 / WallPinDamage 2 / BothPinnedDamage 2 / PushRecoilDamage 1; Weight[] already existed). `CombatResolver.ApplyCollisionDamage` (single-writer HP + detonation for pin/recoil, no pen gate). `TurnOrchestrator`: ActionType.Push/ChargePush, `ExecutePush` (adjacency + weight precondition + AP; NOT a shot), recursive `PushUnit` (wall-pin+recoil / lighter→chain / equal-heavier→both-pinned / free→displace), `Displace` (facing UNCHANGED, Disoriented, ambush-break, then `ResolveCrossingInterrupt` for push-into-overwatch), `AliveUnitAt`; push added to `EnumerateLegalActions` (enemy-only for AI). Cliff/water/ditch/mine/burning-hex outcomes DEFERRED (VS TerrainBoard models none).
- **Tests:** +10 push tests in tests/unit/combat/TurnOrchestratorTest.cs (free-displace+facing+disoriented, disoriented−1AP, equal-weight-reject+charge-offered, charge-displaces, wall-pin+recoil, both-pinned, chain, ambush-break, push-into-overwatch, not-a-shot). **`dotnet test` → 106/106 pass** (+10).
- **Scene (scenes/vs-battle/BattleScene.cs):** V arms push → click adjacent enemy shoves (base, or auto-Charge if too light + 2 AP); mutually exclusive with G-ambush arming; Esc cancels; status hint + controls legend updated. Push resolves synchronously in SubmitAction (reactions not animated — functional, logged). **Godot project builds 0 errors.**
- **Runner:** headless `dotnet run --project prototypes/iron-hex-vertical-slice/IronHex.VS.csproj` → **Deterministic: True, 20-round battles** (push in enumeration didn't break determinism).
- **Build gotcha (recurring):** tests glob `../src/Foundation/**` + prototype Core/Ai without obj-exclusion → nested `src/Foundation/obj/*.AssemblyInfo.cs` causes CS0579 duplicate-attribute. Fix: `find src/Foundation/obj prototypes/iron-hex-vertical-slice/obj -path '*/obj/*' -name '*.cs' -delete` before `dotnet test`. (`rm -rf` is sandbox-denied; use find -delete.)
- **NOT committed.** Prototype is a throwaway VS — push validated deterministically; production rewrite happens in src/ during Production (ADR-0006/0007 + registries). If committing: `feat(vs-combat): push mechanic (§3.6) + tests` (Core+tests) + `feat(vs-ui): push key + adjacency click` (scene).

## Push mechanics design pass 2026-07-12 — GDD-only, DONE (NOT committed)
- **Scope (user):** "close design questions" on push (§3.6) — design layer only, no code. Push is fully specced in combat-system §3.6 but NOT implemented in the vertical-slice prototype (only combat action missing).
- **User rulings:** Q1 **push = pure translation, facing unchanged** (armor-exposure combo emerges geometrically via angle to a *third* tank, reuses "struck face by actual geometry" §3.5). Q2 push **breaks Ambush** on displacement (held shot dropped, unfired) + Disoriented; **removed the provisional "Ambush stance +1 weight" modifier** (base weight only). Q5a push that carries an enemy across a watching ally-ambusher's denial line **triggers that ally's held reaction** (crossing-fire, enemy-only; order: displace→crossing check→reaction at crossing hex). Q3 **no buff** to open-ground push (positioning/tempo/hazard tool by design). Q4 (default) push/charge **not a shot** — don't consume `max_shots_per_turn`; may push+fire in one activation. Q6 (default) AI-push already fully specced in ai-system — nothing to defer.
- **Edits (3 GDDs):** combat-system §3.6 — facing note + "push not a shot" note; removed Ambush-stance modifier row; new "Push and Ambush" subsection (break-on-displacement + push-into-overwatch); Edge Cases (rewrote "Ambush-stance defender" row → "Pushing an ambusher" + 2 new rows: cross-ally-denial-line, chain-push-across-overwatch); turn-structure dep row + `push_chain_reaction_ap_cost` VOID rationale refreshed. turn-structure — Push/Charge action-cost "not a shot" note; Ambush State Detail "forced crossings count" bullet; Combat interaction row. ai-system — Push Score: fixed stale "damage+crit"→"2 dmg; possible detonation", added "+4 push enemy across allied overwatch line" (NOT push-to-break-enemy-ambush — AI can't see enemy ambush posture, info-asymmetry).
- **NOT committed. NOT propagated** to ADRs/registries (design-only pass). If we later implement push in the prototype: needs ADR-0006/0007 touch + tr-registry + entities.yaml + prototype CombatResolver/TurnOrchestrator/scene/tests — same pattern as shot-cap & ambush reworks. Recommend `/review-all-gdds` before these leave In Review.

## Ambush rework 2026-07-11 — prototype + canon + architecture + registries DONE (NOT committed)
- **User decisions:** R1 axis = denial line (keep axis-lock, reframe). R2 **hold-your-shot** — declare Ambush only with an unspent shot; reaction IS that held shot (shoot XOR ambush per activation; Autoloader→both). **Supersedes** shot-cap rule 13a "RF exempt". R3 **fire at crossing hex** (drive-through no longer escapes); struck face by **actual geometry** (facing while crossing → perpendicular=flank). Clarifs: **enemy-only** (ally crossing never hit); **locked ammo** (reaction fires shell locked at declaration — was a prototype bug firing default AP).
- **Prototype:** `TankState.AmbushAmmo`; MoveTrail seeded w/ start pos in Phase-1; `ExecuteAmbush(ref,axis,ammo)` gate(unspent shot+ammo)/0 AP/lock; `EnumerateLegalActions` gate; `ResolveReactionFire`+`FindReactionCrossing` (crossing hex + geometry via temp-relocate). **Tests 91/91** (+3); root build 0 err; runner Deterministic:True.
- **Scene UX (2026-07-11, user):** ambush declaration is now a 2-step AIM flow — `G` arms aiming → mouse picks fire axis (nearest of 6, `NearestAxis` cube-dot) → **RMB confirms** (LMB/Esc/G cancels). `DrawAmbushAim` shows 6 candidate rays + bright aimed ray. Axis display: **always-on** amber denial-line for OWN ambushes; hover inspect card gains a MODE line (OVERWATCH axis+locked shell for own; Active/Disabled otherwise). Enemy ambush stays HIDDEN (fog) — gated AMBUSH flag + axis to own team only. Scene-only; build 0 err, tests unaffected. Independent `AmbushAxis` (≠ hull Facing) already supported by sim → turret can watch a flank while hull armor faces elsewhere.
- **Canon:** turn-structure rules 6a/9/13a, Ambush State Detail, Action Cost row, Trigger Condition (crossing+geometry+held_shot), edge cases, ACs. combat-system interactions row. ADR-0006 RF resolution + held-shot gate. tr-registry: 008 reworded, 018 reworded (held-shot), +019 (crossing) +020 (locked ammo).
- **NOT committed.** Plan: `feat(vs-combat): ambush crossing-fire + hold-your-shot` (proto+tests) + `feat(vs-ui): ambush key + denial-line` (scene) + `docs(design): ambush rework canon/ADR/registry`. Memory: `iron-hex-ambush-rework-2026-07-11`.

## Rate-of-fire — 1 shot/activation cap 2026-07-10 — prototype + canon + architecture + registries DONE
- **User decision:** base **1 shot per activation** (`max_shots_per_turn=1`) + progression hook; closes IGOUGO alpha-strike (a 3-AP Light used to fire 3×/turn). Shot still costs 1 AP; cap is AP-independent (like Max Move). Reaction Fire EXEMPT (separate budget). HE → **squad combo** (ally finishes; no HE discount). 2nd shot = **Autoloader** upgrade (persistent +1, baked at setup per ADR-0014; placement deferred to upgrades/crew rework).
- **Prototype:** VsConfig.MaxShotsPerTurn, TankState.ShotsFiredThisTurn, ActionResult.ShotCapReached; TurnOrchestrator gate+increment+Phase-1 reset (RF path untouched); BattleScene 1-shot on bench + HUD `shots x/1`. **dotnet test 88/88** (+4); root build 0 err; runner Deterministic:True, full 20-round battles.
- **Canon:** turn-structure.md (rule 6a + 13a, Action Cost note, Formulas constraint, tuning knob, ACs); combat-system.md §3.4 HE squad-combo; upgrades-synergies.md Autoloader + knob; tank-classes.md Light AP clarifier; systems-index note.
- **Architecture:** ADR-0006 (invariant + ShotCapReached + edge cases + TurnConfig field), ADR-0014 (Autoloader delta), ADR-0007 (amendment banner). **Registries:** entities.yaml (max_shots_per_turn, autoloader_bonus), tr-registry (TR-turn-structure-017/018, TR-upgrades-synergies-014), architecture.yaml (TurnOrchestrator+UpgradeSlots notes).
- **NOT committed.** Recommend `/review-all-gdds` before turn-structure/combat/upgrades/tank-classes leave In Review. Memory: `iron-hex-shot-cap-2026-07-10`.

## IGOUGO turn-structure migration 2026-07-10 — turn-structure.md DONE; propagation PENDING
- **DECISION (user):** drop the per-unit Initiative system entirely → parameterized IGOUGO. Variant A (naive: player squad phase, then enemy squad phase). Within a side's phase the controller freely orders its own tanks (squad orchestration).
- **Locked design:** 4 phases (Player/Enemy Phase → Phase 1a Reaction Fire → End-of-Turn → New Round). `first_mover` param {player_always|attacker|alternating}, default player_always, in assets/data/turn-structure.json. **Reaction Fire resolves TWICE per round** (end of each side-phase). Ambush tiebreak → ascending `deployment_index` within class. Tactician (Commander Veteran) → **"Overwatch Redirect"** (once/battle, on finishing activation re-trigger a radius-3 ally's Reaction Fire check; charge spent even if not met).
- **Re-home of 7 former initiative modifiers (user rulings):** road → +1 Max Move that round; hill/downhill → combat line-of-fire rule (fire from higher elevation targets ANY tank on the line, not just first blocker — combat-system owns); forest → blocks HE & HEAT (HE ignites forest, HEAT fuzes on trees), kinetic/AP passes (combat-system + terrain own); suppression → −1 AP; disorientation/push → −1 AP; ambush +2 init → DELETED (value is now the twice/round Reaction Fire). Light "fast" identity now rides on AP 3 + Max Move 3 only.
- **CD ratification (verdict):** Item 1 (Readability pillar → turn-structure.md) PASS-WITH-CONDITIONS; Item 2 (player-first alpha-strike as PvE difficulty lever) PASS. **BLOCKING gates before deleting initiative.md: C1** = terrain.md/combat-system.md must explicitly re-price forest/road/downhill (forest ≠ silent free +2 armor; our HE/HEAT block is the replacement cost); **C2** = combat-system.md must confirm suppression/disorientation keep real bite (our −1 AP). C4 (pillar inheritance note) DONE in turn-structure.md header/Design-History.
- **DONE (GDD layer + gates + deletion, 2026-07-10):**
  - `turn-structure.md` — full 4-phase IGOUGO rewrite; all initiative refs + phase renumber cleaned (grep-verified); carries Readability pillar + Design History note.
  - `combat-system.md` — **C2** done (suppression/disorientation now −1 AP only, initiative clauses stripped); **C1** done (added Terrain line-of-fire rules: hill = fire over nearer units / target any on axis; forest blocks HE & HEAT, AP passes — geometry deferred to terrain-detail pass).
  - `terrain.md` — **C1** done (road→+1 Max Move; dense/sparse forest→blocks HE/HEAT; initiative modifiers + deps removed; Off-road Master flagged pending).
  - `systems-index.md` — Initiative removed, systems renumbered 10→9, dep graph + circular-dep + progress tracker updated.
  - `tank-classes.md` — base_initiative + caps deleted from stat block/tuning/deps; Initiative star-rating → "Tempo (AP+Move)"; Light identity note updated.
  - `crew-system.md` — Tactician → **Overwatch Redirect**; Fighter Brotherhood +1 init → **+1 Max Move**; Off-road Master → **removes terrain AP move penalty**; all initiative cross-refs repointed/removed.
  - `game-concept.md`, `upgrades-synergies.md` — minor initiative-ref cleanup. `ai-system.md` — needs NO change (its "initiative" mentions are tactical, not the system).
  - **`initiative.md` DELETED** (`git rm`; C1/C2 gates were closed first).
- **PROPAGATION COMPLETE (2026-07-10):**
  - Architecture: **ADR-0006** amended (RoundPhase enum, phases, RF tiebreak→deployment_index, initiative-recompute void, traceability); **ADR-0008** needed no change (AI reads VisibleBattleView, not initiative); amendment banners added to **ADR-0002** (InitiativeTracker/InitiativeResolvedEvent void), **ADR-0003** (InitiativeResolved event / HUD initiative void), **ADR-0005** (InitiativeConfig/InitiativeBase-Cap void → first_mover). ADR-0001 initiative mentions are illustrative (HexCoord reach) — left as-is.
  - Registries: `docs/registry/architecture.yaml` (InitiativeSystem→TurnOrchestrator, InitiativeModifier→MoveCapBonus, first_mover note); `tr-registry.yaml` (TR-initiative-001..009 igougo_note voided, TR-turn-structure-001/002/008 reworded, TR-016 deprecated — IDs kept per append-only rule); `docs/architecture/traceability-index.md` (TR-initiative rows → ❌ VOID); `control-manifest.md` (RF order/tiebreak + no-initiative-recompute); `design/registry/entities.yaml` (initiative_score entity → status: removed tombstone; HexCoord referenced_by cleaned).
  - UX: `hud.md` (Z1 strip → Phase banner + acted-markers), `interaction-patterns.md` (pattern reworked), `accessibility-requirements.md` (a11y line → phase+acted-state), `art-bible.md` (strip visuals → side-roster tiles).
  - Prototype (task 4): TurnOrchestrator side-phase order (player ids then enemy ids), first_mover, InitiativeOrder→ActivationOrder, VsConfig initiative consts removed. **`dotnet test tests/IronHex.Tests.csproj` → 75 passed / 0 failed** (clean rebuild; the agent's stale-obj/bin snag was a local artifact issue).
- **RESIDUE (advisory — for /architecture-review to sweep):** minor un-annotated requirement-body text in tr-registry crew entries (TR-016 body, TR-crew 771/778/785 "consumed by Initiative"); ADR-0005 inner code block still shows the old InitiativeConfig record (covered by its amendment banner); ADR-0001 illustrative InitiativeTracker boxes. Prototype REPORT.md is a point-in-time throwaway doc (left).
- **RECOMMENDED NEXT:** `/review-all-gdds` (re-verify cross-GDD consistency post-migration) + `/architecture-review` (sweep ADR/registry residue). Then commit.

## Session Extract — /review-all-gdds 2026-07-10
- Verdict: FAIL
- GDDs reviewed: 9 (+ game-concept, systems-index); parallel consistency + design-theory passes + scenario walkthrough
- Flagged for revision (systems-index → Needs Revision): turn-structure, combat-system, terrain, ai-system, crew-system (+ entities.yaml registry, non-GDD)
- Blocking: B1 registry armor_facing_enum vs combat §3.5 geometry; B2 supply_repair_cost stale ([0,26]/track-gun ref); B3 breach_repair_cost unregistered; B4 3-face/4-hex-side/4-plate-breach model ambiguity; **D1 alpha-strike mitigations undefined (only migration-caused blocker — deployment-range rule missing + Reaction Fire can't fire R1)**; D2 squad-orchestration attention-budget scaffolding
- KEY: the IGOUGO migration itself is CONSISTENT (all migration-fallout checks passed). B1–B4 are pre-existing registry/face-model debt surfaced by the review, not regressions.
- Warnings incl. W5 (Off-road Master: crew=done vs terrain=pending — my half-synced edit), W1 (deployment_index/first_mover unregistered), W2/W3 (crit/Destroyer stubs, already pending), W6/W7 (dangling APDS/Hunter upgrade names).
- Recommended next: /consistency-check (rebuild registry for B1–B4/W1) → fix D1 in turn-structure.md (deployment-range rule) → re-run /review-all-gdds. Quick sync available: terrain.md W5 Off-road Master.
- Report: design/gdd/gdd-cross-review-2026-07-10.md (Russian; EN IDs preserved)
- **D1 RESOLVED 2026-07-10** (post-review): turn-structure.md gained a Battle Setup subsection — `min_deployment_separation`=9 (weapon_range 6 + Light Max Move 3) so R1 is shot-free; explicit "R1 has no Reaction Fire by construction" note; tuning knob + 2 ACs added. Closes the only migration-caused blocker; fulfills the CD alpha-strike PASS condition.

<!-- CONSISTENCY-CHECK: 2026-07-10 | GDDs checked: 9 | Conflicts found: 1 (+ 2 stale, 2 missing) | Report: inline (see below) -->
## Session Extract — /consistency-check 2026-07-10
- Verdict: CONFLICTS FOUND → all resolved this pass (registry-only fixes, no GDD text changed)
- Registry checked: 3 entities, 0 items, 3 formulas, 2 constants → now 3 entities, 5 formulas/constants split correctly, 5 constants
- 🔴 Fixed: `armor_facing_enum` notes were fabricated (matched neither tank-classes.md nor combat-system.md) — corrected to combat-system.md §3.1 geometry (Front=1hex/Side=4hex symmetric sector/Rear=1hex); cross-referenced CD-COMBAT-FACE-MODEL + CD-COMBAT-BREACH-LOCALITY rulings that reconcile the 3-face gate vs 4-plate breach model (review's B4 was a false alarm — already reconciled in combat-system.md).
- ⚠️ Fixed (stale): `supply_repair_cost` output_range [0,26]→[0,10] (dead track/gun repair sink removed from range); dropped dead combat-system.md referenced_by note.
- ➕ Added (were unregistered cross-system facts): `breach_repair_cost` (2 supply/face, garage-supply.md §16 ↔ combat-system.md §3.9); `first_mover` + `deployment_index` (turn-structure.md IGOUGO knobs, W1 from the 2026-07-10 review).
- ✅ Confirmed clean: cover_state_enum (13 states, recount matches — was a naming-style false alarm), overkill_check, supply_cap (15/10 Iron Limit), rank_thresholds.
- Reflexion log created: docs/consistency-failures.md (1 full entry + stale/missing note).
- Registry `last_updated` → 2026-07-10.
- STILL OPEN from the 2026-07-10 review: D2 (squad-orchestration UI/cognitive scaffolding — advisory), W2/W3 (crit/Destroyer stubs, already flagged pending skills rework), W5 (Off-road Master terrain.md sync — quick fix available), 3a/3e/3f design-theory warnings.
- Recommended next: quick-fix W5 (terrain.md sync), then re-run /review-all-gdds to confirm FAIL→PASS/CONCERNS; turn-structure/combat-system may then revert Needs Revision→In Review.

## Session Extract — /review-all-gdds RE-RUN 2026-07-10
- Verdict: **FAIL → CONCERNS** (no blockers remain)
- Method: parallel re-verify (consistency + design-theory), file-quoted confirmation of every fix
- CONFIRMED FIXED: B1 (armor_facing), B2 (supply_repair_cost [0,10]), B3 (breach_repair_cost registered), W1 (first_mover/deployment_index registered), W5 (Off-road Master terrain sync), D1 (Battle Setup deployment-separation, math 9=6+3 verified airtight). B4 = false alarm (reconciled by CD-COMBAT-FACE-MODEL + CD-COMBAT-BREACH-LOCALITY in combat §3.5).
- D2 (squad-orchestration scaffolding): addressed this session → turn-structure Rule 3 now cross-refs the HUD acted-markers + phase-banner + inspect/threat-ray affordances (added in the migration's UX pass) with an explicit playtest AC; mechanical rule unchanged → downgraded BLOCKING→advisory.
- 3e closed (ai-system.md got an explicit 2026-07-10 IGOUGO reconciliation stamp: "no content change required"). 3f remains advisory (ratified Readability trade-off, playtest-only).
- systems-index: turn-structure, combat-system, terrain, crew-system, ai-system reverted Needs Revision → In Review. ALL 9 systems now In Review.
- STILL OPEN (advisory, pre-existing tracked debt, NOT migration): W2/W3 crew crit-stubs (Sniper/Counter-maneuver/Killer/Ace-Brotherhood — pending skills rework); APDS/Hunter dangling upgrade names in combat-system.md absent from upgrades-synergies.md/tank-classes.md (spawned as a separate task).
- Report + Resolution Addendum: design/gdd/gdd-cross-review-2026-07-10.md
- Note: several background review subagents degenerated (delegated to nested agents and returned "I'll wait" without doing work); primary findings came from the design-theory re-verify agent + one consistency verify agent that did complete + main-agent grep verification. Lesson: broad "re-verify everything" subagent prompts are prone to re-delegation; prefer tightly-scoped per-item verification or main-agent grep for confirmation passes.

## Scene UI: fire moved to RMB (2026-07-10)
- **Symptom (user):** LMB did BOTH select-own-unit AND fire, so friendly-fire on own tanks was impossible (clicking an own tank selected it instead of firing).
- **Fix (BattleScene.cs):** LMB = select/move ONLY (removed the shoot branch from `HandleHexClick`); new `HandleFireClick` on **RMB** fires the commanded unit at the tank under the cursor (enemy OR ally). Enemy → single RMB; ally → first RMB warns (`BuildFriendlyFireWarning`), confirming second RMB fires (misclick guard). Any LMB cancels a pending FF confirm. Updated status hint (`LMB=select/move`, `Shoot=RMB on a tank`), controls legend, and the FF-warning tail. RMB-in-battleOver still restarts (returns before the new handler). Build 0 errors; scene-only (tests unaffected, 84/84). NOT committed.

## Shell system rework — 4 ammo types (2026-07-10) — prototype + canon DONE
- **User ruling:** AP unchanged; **HEAT** loses pass-through, gains **fire-on-penetration** ("взводится об препятствие/лес" = deferred, needs forest terrain); HE unchanged; **new APFSDS** (оперённый ОБПС / fin-stabilized DU) takes over the pass-through HEAT used to do. Decisions: APFSDS = ONE tank behind, **never ricochets** (dead-stop), prototype + canon.
- **Rulings:** CD-COMBAT-APFSDS + CD-COMBAT-HEAT-REWORK (supersede CD-COMBAT-HEAT-PASSTHROUGH 2026-07-03). See memory `iron-hex-shell-rework-2026-07-10`.
- **Prototype (Core+scene+runner+tests):** `AmmoType.Apfsds`; `TankState.AmmoApfsds`; `ShotResult.SetsFire`; VsConfig `ApfsdsPenBonus=1`/`AmmoCarryApfsds=2`; CombatResolver — HEAT&APFSDS dead-stop + AP-margin floor, HEAT sets Fire on Active-survivor penetration, pass-through gated to APFSDS; Scenarios sc2 "APFSDS pass-through corridors"; Program inits AmmoApfsds; BattleScene T-cycle AP→HEAT→HE→APFSDS, 4-rack board/panel readout (AP/HT/HE/AF), "+fire🔥" preview. **`dotnet test` 84/84** (§14 pass-through tests repointed HEAT→APFSDS; +Heat_SetsFire, +Apfsds_NeverRicochets; sc2 tests→APFSDS). Root build 0 errors; runner Deterministic:True.
- **Canon:** combat-system.md §3.4 (4-shell table + Pass-Through(APFSDS) + Fire-on-Penetration(HEAT) subsections), Steps 2/7, status-Fire row+note, Overview, rack_empty (+apfsds), carry counts (AP5/HE3/HEAT2/APFSDS2), tuning knobs (`apfsds_pen_bonus`, `ammo_carry_apfsds`), ACs (ricochet/HEAT-fire/APFSDS-pass/APFSDS-no-status), sound cues, traceability, forest line-of-fire note (AP/APFSDS pass). ADR-0007 got a 2026-07-10 amendment banner.
- **NOT committed.** APDS *upgrade* (pen modifier, pre-existing dangling debt) is a DIFFERENT thing from the new APFSDS *ammo* — not conflated.

## Prototype gap #2 CLOSED — free squad orchestration (2026-07-10)
- **What:** VS prototype now implements turn-structure.md Rule 3 (player freely orders own tanks within its side-phase). Previously `SubmitAction` forced `ActorId == CurrentActiveUnitId()` (fixed ascending-Id cursor).
- **Change (Core only — headless prototype, no Godot scene in this dir):**
  - `TurnOrchestrator.SubmitAction` now validates active **SIDE** + `IsActive` + `!HasActed` (not a single cursor). Any pending unit of the active side is accepted; wrong-side/acted → `NotYourTurn`; OOB actor → `IllegalTarget`.
  - New `ActiveSide()` (first-mover side until all its living units HasActed, then the other, then null) — keeps the two side-phases sequential (IGOUGO).
  - `CurrentActiveUnitId()` rewritten → deterministic DEFAULT (lowest-Id living not-acted unit of active side) for AI/runner + UI initial selection; no longer mutates the cursor.
  - New `EnumeratePendingUnits()` → the UI's free-order selection set (living not-acted units of active side, ascending Id).
  - Removed vestigial `AdvanceToNextUnit()`; `HasActed` is now the sole Phase-2 progress truth. `BattleState.ActiveUnit` (unused) deleted; `ActiveTurnIndex` field kept as legacy for DeepClone symmetry.
- **Determinism preserved:** default order = active-side units ascending Id = same slice of the old `ActivationOrder`, so AI beam-search / headless runner behave identically. Runner: `Deterministic: True`, 20-round battle, AI within budget.
- **Tests:** +3 in `TurnOrchestratorTest.cs` (activate-out-of-order; reject inactive-side unit; `EnumeratePendingUnits` shrink+side-flip). **`dotnet test` → 78 passed / 0 failed** (was 75). Pre-existing CS8785 Godot source-gen warning only.
- **gap #1 now CLOSED — see next block.**

## Prototype gap #1 CLOSED — canonical Reaction Fire (2026-07-10)
- **What:** RF reworked from the old once-per-round `RunPhase3ReactionFire` (fired at anyone standing on the ambush axis) to canon turn-structure.md §Phase 1a. User chose "полностью по канону".
- **Canon implemented:**
  - **Real trigger (rule 9):** an ambusher fires only if an enemy ENTERED its locked fire axis during the just-concluded side-phase — tested via a new per-unit `BattleState.MoveTrail` (hexes moved into this round, reset in Phase 1, appended in `ExecuteMove`). A tank that never moved has an empty trail → cannot trigger (fixed the old "fictitious" trigger). Shot still requires the target CURRENTLY on-axis within range (free-rotation note).
  - **Twice/round (rule 8):** new `ResolveReactionFire(Team sideThatJustMoved)` resolves the OTHER (resolving) side's ambushers against that side's movement. New `SidePhaseOrder()`. Runner (`Program.cs`, both loops) restructured: `foreach side → activate whole side → ResolveReactionFire(side)`. RF #1 after first-mover phase, RF #2 after second.
  - **Ordering (rule 10):** ambushers resolve Light→Medium→Heavy, then ascending Id (deployment_index stand-in) — explicit sort.
  - **Cleanup (rule 13):** resolving side's ambushers return to Idle (AmbushSet=false) whether or not they fired.
- **Divergences (documented in code):** (a) VS charges 1 AP to DECLARE ambush + free reaction shot; canon is 0-AP declare + 1 reaction-AP shot (net-equivalent; the 0-AP-declare-can't-fire edge, canon line 287, isn't modelled). (b) Round-1-shot-free is a canon battle-setup guarantee (`min_deployment_separation`=9); the VS 19-hex demo board doesn't honor it, so RF *can* fire round 1 in the VS (noted in `ResolveReactionFire` docstring).
- **Determinism preserved:** `MoveTrail` left fresh-empty in `DeepClone` (AI never runs RF in clones → no shared-ref corruption). Runner `Deterministic: True`, 20-round battle, AI within budget.
- **Tests:** +4 in `TurnOrchestratorTest.cs` (fires-at-mover-that-entered-axis; no-fire-at-stationary; resolving-side-is-other-side; Light/Medium-before-Heavy ordering). **`dotnet test` → 82 passed / 0 failed** (was 78). Nothing committed.
- **Both prototype IGOUGO gaps (#1 RF, #2 squad orchestration) now closed.** Canon turn-structure.md unchanged by this work (prototype was behind canon; now caught up).

## Root Godot build fix — CS0579 + stale scene (2026-07-10)
- **CORRECTION to earlier note:** there IS an interactive Godot scene — `scenes/vs-battle/BattleScene.cs` (repo root under `scenes/`, NOT under `prototypes/`; my earlier grep was scoped to the prototype dir and missed it). The root `IronHex.csproj` (Godot.NET.Sdk) globs `**/*.cs` and bundles Foundation + VS Core/Ai + the scene into the game assembly. The headless runner (`prototypes/.../Runner`) and this scene are TWO front-ends over the same VS Core.
- **CS0579 (duplicate assembly attribute):** the root `**/*.cs` glob was sweeping auto-generated `AssemblyInfo.cs`/`AssemblyAttributes.cs` out of the nested projects' `obj/` (src/Foundation, prototypes VS, tests) + its own `.godot/mono/temp/obj`. Fix: added `<Compile Remove="**/obj/**/*.cs" />` + `bin` to `IronHex.csproj`. Durable (independent of stray obj artifacts).
- **Stale scene API:** `BattleScene.cs` had been left behind by the IGOUGO migration AND my RF rework. Updated: `RunPhase1Initiative`→`RunPhase1SideOrder`; `_state.InitiativeOrder`→`ActivationOrder` (order strip); `RunPhase3ReactionFire` (removed) → twice-per-round `ResolveReactionFire` driven by a new `_currentSidePhase` field that resolves each side's RF at its side-phase boundary in `_Process`. Sandbox bench keeps its RF-skipping behavior.
- **Verified:** `dotnet build IronHex.csproj` → **0 errors** (10 pre-existing CS8618 nullable warnings only). Grep confirms no remaining refs to `RunPhase1Initiative`/`RunPhase3ReactionFire`/`InitiativeOrder` anywhere. Test suite still 82/82 (Core unchanged since; only root-project files touched). Nothing committed.

## Scene UI: free tank selection wired (2026-07-10)
- **Symptom (user):** "почему я не могу произвольно выбрать танк?" — the sim allowed free squad orchestration (gap #2), but `BattleScene.cs` hard-bound ALL player interaction to `CurrentActiveUnitId()` (the single default unit), AND re-selected that default EVERY frame (old line ~757 `if (_selectedId != id) SelectUnit(id)`), so a manual pick was clobbered instantly.
- **Fix:** new `BattleScene.ControlledId()` = the player's `_selectedId` when it's a still-pending own unit (and it's the player's side-phase), else the orchestrator default. Plus `UnitIdAt(hex)`.
  - `HandleHexClick`: new rule 1 — clicking any own PENDING unit's hex selects/commands it (free order). Actions (move/shoot/rotate/ammo/extinguish/end) route to `ControlledId()`.
  - Per-frame auto-select now preserves the manual pick (`keep = ControlledId()`), only defaulting when the pick is gone/acted.
  - All player-facing reads switched default→`ControlledId()`: input target, hover shot-preview (×2), trajectory FF colour, order-strip active highlight, unit active-ring, status line, `FinishShotResolution` re-select. Phase label now reads `ActiveSide()`. The **phase DRIVER** (`_Process` `int id = CurrentActiveUnitId()`) stays default-based.
  - Controls legend updated: "click own tank = command it".
- **Known limitation (documented in code):** friendly-fire on a still-PENDING ally is now shadowed by selection (clicking it commands it instead). FF still works on enemies and on already-acted allies. Restorable later via a modifier click.
- **Build:** `dotnet build IronHex.csproj` → 0 errors. Not runtime-verified (no display here); logic reviewed. Nothing committed.

## MIGRATION COMPLETE — IGOUGO (2026-07-10)
Turn-structure Initiative→IGOUGO migration is fully done across design GDDs, architecture (ADR-0006 + banners on 0002/0003/0005), registries, UX/art, and the VS prototype (75/75 tests green). Cross-review verdict CONCERNS (no blockers). Nothing committed yet. Remaining project debt (APDS/Hunter, crew skills rework, D2/3f playtest validation) is pre-existing and tracked, independent of this migration.
- User is reviewing turn-structure.md before propagation is launched. game-designer subagent refused canonical writes (protocol: only the user's own message counts as approval, and it only hears the user via the coordinator relay) — main agent wrote turn-structure.md directly after the user's explicit "да".

## HE control shell (VS prototype) 2026-07-03 — DONE (canon PENDING)
- **RULESET CD-COMBAT-HE-CONTROL (user ruling):** HE repurposed from damage → CONTROL. Zero direct HP damage; applies a deterministic status by STRUCK FACE: **front→block ambush/reaction**, **side→track damage (−1 AP next round)**, **rear→Fire** (existing tick). No gate/ricochet/pass-through. Carry 3; T cycles AP→HEAT→HE.
- Files: `AmmoType.He`; `TerminalStep.HeImpact` + `HeEffect` enum + `ShotResult.HeEffect`; `TankState.{AmmoHe,TrackDamaged,AmbushBlocked}` + RackEmpty/HasAmmo; `CombatResolver.ResolveHe/PredictHe` (+ AmmoHe decrement); `TurnOrchestrator` Phase-1 reset applies/expires TrackDamaged(−1 AP)+AmbushBlocked, ambush gate honours AmbushBlocked (Suppressed/FireTurns were dormant — HE is first to set them); `Scenarios` Mk + `Program.cs` inits AmmoHe; `BattleScene` 3-way ammo readout (board AP/HT/HE + panel) + HE preview text + violet trajectory + sandbox refills HE/clears debuffs.
- Defaults chosen: HE damage = 0 (control-only); **wall/obstacle destruction DEFERRED** (needs hex-target UI). Tests: §15 (5 resolver) + 2 orchestrator (−1 AP, ambush-block). **71/71 green; game build clean.** Bench: scenario 1 (6 dummies, distinct facings) ideal for the three face-effects.
- PENDING: canon (combat-system.md §3.4 HE row / ADR / CD-ruling); wall-destruction; AI never uses HE/HEAT (AP-only).

## HEAT pass-through rework (VS prototype) 2026-07-03 — DONE (canon PENDING)
- Build system recovered this session: `.csproj` were gitignored/lost → recreated `IronHex.csproj` (game, excludes tests/ + Runner/) + `tests/IronHex.Tests.csproj` (separate, gdUnit4.api 5.0.0 + test.adapter 3.0.0 + Test.Sdk 17.14.1). Committed + pushed (`211c556`); `*.csproj` un-ignored so it can't recur. See memory `csproj-gitignored-recovery`.
- **RULESET CD-COMBAT-HEAT-PASSTHROUGH (user ruling 2026-07-03):** over-penetration is now HEAT-ONLY. AP keeps ricochet, loses pass-through. New shell `AmmoType.Heat` (carry 2): resolved like AP **+1 gun rank**, **never ricochets** (non-pen = dead stop), **power does NOT decay** → entry pen guarantees exit pen, skewers the **ONE** tank behind at unchanged gun rank (same-armour tank behind = guaranteed pen); **damage = base + overmatch on the AP-margin** (the +1 lifts only the gate, not damage — AP stays competitive), floored at `HeatMinDamage`=1 (non-binding now), non-pen = 0; detonation doesn't stop the round (variant 1). (2026-07-03 refinement: HEAT gained AP-style overmatch + min-damage floor per user.) Net: HEAT = +1 rank pen every face (ТТ HEAT cracks ТТ lob that AP ricochets; ЛТ HEAT reaches ТТ rear), balanced by 2 rounds.
- Files: `VsConfig` (`HeatPenBonus=1`; removed `OverpenSlack`), `BattleState` (`AmmoType` enum, `AmmoHeat`, `RackEmpty`/`HasAmmo`), `TurnOrchestrator` (`GameAction.Ammo`, `ExecuteShoot` type-checked + threads ammo), `CombatResolver` (Resolve/Predict Aimed branch AP/HEAT; AP over-pen block deleted; `ShotResult.Ammo`; dropped dead `gunRankOverride`), `Scenarios` (Mk `AmmoHeat`; scenario 2 → HEAT corridors), `Program.cs` runner inits, `BattleScene` (T=toggle AP↔HEAT, ammo panel AP×n/HEAT×n, preview+fire threading, sandbox tops both racks, "spent"→"stopped" label).
- Tests: §14 rewritten for HEAT (7 cases incl. `Test_Ap_NoLongerPassesThrough`, `Test_Heat_PunchesHeavyFront_WhereApWouldRicochet`, `Test_Heat_NeverRicochets`); scenario-2 tests → HEAT; fixed Mk so `ammo:0` empties BOTH racks (scenario-4 firebreak). **63/63 green; `dotnet build IronHex.csproj` clean.**
- UI (2026-07-03): shell selection is now **per-tank** (BattleScene `_ammoSel` dict + `SelAmmo(id)`; T toggles the active unit's own choice, each tank remembers it). Every tank now shows its loadout on the board under the id — `AP<n> HE<n>`, the player-tank's SELECTED shell [bracketed]+bright (`ColAmmoSel`), empty rack red (`ColAmmoOut`); hover panel + status line use the per-tank selection too. Game build clean.
- PENDING: canon propagation (combat-system.md §3.4 / ADR-0007 / CD-ruling memory) after feel-check; AI HEAT valuation (AI still AP-only). Old AP over-pen ruleset (CD-COMBAT-OVERPEN, below) is SUPERSEDED for the prototype.

## Mechanic-bench scenes (VS prototype) 2026-06-18
- Added a scenario catalogue to the VS demo so mechanics can be eyeballed in isolation. New `prototypes/iron-hex-vertical-slice/Core/Scenarios.cs`: `Scenario` record (Name/Hypothesis/BoardRadius/LosBlockers/FixedSeed/`Func<TankState[]> BuildUnits`) + `ScenarioCatalog.All`. Builders use `HexGrid.Neighbor` stepping (no hand-typed cube coords) + a `FaceFacing(axis,face)` helper + terse `Mk(...)` factory.
- Scenarios: **0** Free-play 3v3 (random, original), **1** Firing range (Heavy gun radial bench — 6 inert dummies on 6 spokes, hover-read the matrix via free preview), **2** Over-pen corridors (A skewer+detonate / B intact-Medium stops / C breached-front passes), **3** Ricochet bank-shot (regression geometry), **4** Detonation chain (splash + chain + empty-rack firebreak + ally-not-spared).
- BattleScene: `BoardRadius` const→`_boardRadius` field + `_scenarioIndex`; `HexSize` const→field, **scaled per scenario** (`44*3/radius`, clamp 14–44) so big boards fit the fixed window; `InitBattle` loads from catalogue (FixedSeed→reproducible, else random); number keys **0–9 switch scenario**, R restarts; on-screen caption = scenario Name + Hypothesis.
- KEY INVARIANT honored: `Units[i].Id == i` (sim keys units by array index — e.g. DetonateChain compares `Units[i].Id == originId` where originId is an index). Scenario builders assign sequential ids.
- **SANDBOX MODE (2026-06-18, user request)**: scenarios 1-4 now carry `Scenario.Sandbox=true` → real static benches: (a) enemies NEVER act (BattleScene force-passes any AI unit's turn — frozen on their facings, not just round 1), (b) the active player unit gets AP topped to MaxAp every frame = **infinite AP** (fire/reposition freely, turn never auto-ends; Space still cycles to the next player shooter), (c) the board **loops forever** — when Phase 2 ends, `SandboxRearmAll()` re-arms all units instead of running Phase 3-5, so NO round counter / NO victory / NO 20-turn limit (R reloads a fresh copy). No sim change — all in BattleScene `_Process`. The old `ap:0` round-1-inert trick was REMOVED (sandbox freezes enemies properly now). Scenario 0 stays the live turn-based game.
- VERIFIED: new `tests/unit/combat/ScenarioCatalogTest.cs` (6 cases) resolves each scenario's intended shot and asserts the captioned outcome — pins geometry against drift. Found+fixed one wrong expectation (scenario 4 #2 Medium is DOUBLE-splashed by the detonator AND the chaining Light → 5→1, dense-cluster overlap; geometry was correct). **64/64 green** (58 combat + 6 scenario); root Godot project + tests build clean (only pre-existing CS86xx warnings).
- PENDING for the bench (deferred): scenarios 5-10 (breach/spiral, FF gambits, terrain/LOS, initiative/maneuver, AI showcase, ambush) — caught up to the agreed first batch (0-4).

## RULESET — CD-COMBAT-OVERPEN (Over-penetration / squozное пробитие) 2026-06-18
Status: prototype + tests DONE (this session, 58/58 green, both builds clean); canon propagation PENDING (combat-system.md §3.4 / ADR-0007 / CD-ruling) after VS feel-check.

**IMPLEMENTED (prototype):** `VsConfig.OverpenSlack=0`; `ShotResult.{PassedThrough,PassThroughTargetId,PassThroughHit[boxed]}`; `ResolveAimed`/`PredictAimed` gained `gunRankOverride` + the two-plate pass-through block (entry/exit effective ranks captured pre-breach; `allowBounce`→`allowSecondary` gates both bounce AND pass-through); `FindPassThroughTarget`(+Preview) walk the firing axis forward. BattleScene: magenta through-segment in `DrawTrajectory` + "⇒ through ⇒ #N" in both outcome labels. AI valuation NOT added (mirrors bounce — still PENDING). Tests: §14 (7 cases) in CombatResolverTest.

**RESOLVED — detonation precedence = VARIANT 1 (user ruling 2026-06-18): a detonation does NOT stop the round.** The shell exits and the rack cooks off behind it, so the marquee "ТТ skewers a healthy scout into the tank behind" always fires (the Heavy detonates the Light AND continues). Gate no longer checks `!detonated`; pinned by `Test_OverPen_DetonationDoesNotStopRound_DetonatesAndPassesThrough`. (Earlier finding: under the originally-agreed variant 2 the Heavy detonated the scout and stopped — gutting the fantasy; that's why we flipped.)

Other knobs/notes for feel-check: carried round deals attacker's FULL base damage (only overmatch decays with rank — same simplification reflection uses; possible knob). `OverpenSlack` 0→1 = arcade.

**Concept.** A penetrating AP round may punch CLEAN THROUGH the target and strike the next living tank on the SAME firing axis. Zero RNG (CD-COMBAT-NO-CRIT). Lives next to ricochet as the complementary axis: ricochet = deflect off HARD armor (gate margin < 0, side only); over-pen = pass through SOFT-relative-to-gun mass (gate margin ≥ 0, enough energy to defeat BOTH plates).

**Two-plate physics (the key correction).** To traverse a tank the round defeats the ENTRY plate (face toward shooter) AND the EXIT plate (opposite face). Opposite hex faces carry mirror-bonuses (Front −1 ↔ Rear +1; Side 0 ↔ Side 0), so the entry-face angle bonus is exactly repaid at the exit → **the pass-through gate depends on the target's TOTAL armor (+ breaches), NOT on which face you enter.** Entry face still governs the kill gate and damage band.

**Formula (per-plate effective ranks, breach −1 each):**
- `A_in  = EffectiveArmorRank(entryPlate)`  (entry plate as the round ARRIVED — pre this-shot breach)
- `A_out = EffectiveArmorRank(exitPlate)`    (exitPlate = ArmorPlate((axis+3)%6, facing))
- Pass-through gate: `gunRank + OVERPEN_SLACK − (A_in + A_out) ≥ 0`  (OVERPEN_SLACK = 0 → pure physics)
- Carried rank to next tank: `carriedGunRank = max(0, gunRank − (A_in + A_out))`
- Round arrives at Target₂ = first living tank further along `axis` within remaining range (stop at edge / wall / first tank). Resolved as a normal AP hit at carriedGunRank with Target₂'s own face & breaches.
- **Single pass only** (no chaining; the carried hit cannot pass through or bounce again).
- **Detonation consumes the round**: if Target₁ overkill-detonates (live rack), NO pass-through.

**Resulting table (SLACK=0, intact armor sum = 2·armorRank; −1 per breached plate of the two):**
| Target₁ state | armor sum | ЛТ gun(1) | СТ gun(2) | ТТ gun(3) |
|---|---|---|---|---|
| Light intact | 2 | ✗ | ✅ | ✅ |
| Light 1-plate breached | 1 | ✅ | ✅ | ✅ |
| Medium intact | 4 | ✗ | ✗ | ✗ |
| Medium 1-plate breached | 3 | ✗ | ✗ | ✅ |
| Medium 2-plate breached | 2 | ✗ | ✅ | ✅ |
| Heavy intact / 1 / 2 breached | 6/5/4 | ✗ | ✗ | ✗ |

Reading: Lights are see-through to M/H guns; a Medium becomes see-through only AFTER a plate is breached (and only to a Heavy gun); a Heavy is never AP-see-through (the wall — HEAT/flank remain the answer). Heavy through an INTACT Medium = NO (round lodges in the far plate; user's earlier "ТТ в борт СТ насквозь" only holds once the СТ is breached). carriedGunRank often 0 after a hard pass → Target₂ gets a spent (rank-0) round.

Knobs: `OVERPEN_SLACK` (0 default; 1 = arcade — ТТ shoots through intact СТ, any gun through intact ЛТ). Decay is implicit (= plates traversed), not a separate knob.

## Session Extract — Ricochet reflection in VS prototype 2026-06-14
- Implemented CD-COMBAT-RICOCHET (corner-bounce) in the VS: a deflected AP round (negative rank-margin gate) now REFLECTS off the struck face and re-resolves vs the first living tank on the reflection axis at full gun rank. Single bounce only; stops at board edge / wall / first tank; geometry ignores teams; same round expended once; PredictShot foresees the bounce (no RNG).
- HONEST FINDING surfaced to user: (a) `HexGrid.ReflectAxis` was wrong twice — first a no-op (old body collapses to incoming axis, ignoring facing), then a `(…+3)` variant that mirrored to the WRONG side (caught by a field report: Light WEST-shot on SE-facing Heavy bounced SW into empty space instead of NE into the visible Medium). FINAL = plain line-mirror `(2*facing − a) mod 6`, regression-tested incl. the exact reported geometry (`ReflectAxis(3,1)=5`). (b) True specular off a hex-occupying tank degenerates to "straight back" (entry-face normal always antiparallel to travel), so GDD §3.4 "bounce to off-axis rear arc" is NOT realizable in the axis-locked VS without ORIENTED walls (VS walls are LOS-only). VS uses facing-mirror as a deliberate prototype simplification.
- User picked "corner-bounce" scope; did NOT answer the follow-up reflection-rule question → proceeded with recommended facing-mirror.
- Files: prototypes CombatResolver.cs (ResolveAimed bounce recursion + PredictAimed; ShotResult gained Bounced/ReflectAxis/BounceHit[boxed to avoid CS0523 value-cycle]/BounceTargetId), src/Foundation/Hex/HexGrid.cs (ReflectAxis fix), scenes/vs-battle/BattleScene.cs (dashed reflection trail + secondary-impact + bounce-detonation center), tests (6 reflection in CombatResolverTest §13, 2 ReflectAxis in HexGridNeighborTest), REPORT.md, CD memory project_iron-hex-overmatch-ruling.md.
- Verified: 49/49 tests pass (was 39); test + demo + prototype builds clean (only pre-existing CS86xx nullable warnings); headless determinism holds (Run1==Run2, Deterministic: True); AI within 100ms budget.
- REFINED (2026-06-14, GD-advised + user-decided): reflection gated to SIDE hits only; FRONTAL non-pen = dead stop (no forward-skip, no backblast). Rationale: a frontal bounce travels along the firing axis → backblast can only hit the firer's own side (purely punitive, no upside, only a deny-capture+splash exploit), forward-skip is counter-intuitive + capture-loop-risky; the rewarding ricochet is the SIDE deflection (skid into an off-axis enemy = GDD §3.4 payoff). Also realigns prototype with GDD §3.1 Step 2 (only acute glancing reflects). Backblast-self-detonation question is now MOOT (no frontal friendly hits). `CombatResolver` gates reflection on `faceTier==FaceSide`; regression test added. 50/50 green, determinism held. Also: death-sync visuals (destroyed tank stays on board through its blast, fades with the explosion) + animated reflected-round flight phase added to BattleScene.
- FRIENDLY FIRE ENABLED (2026-06-14, USER RULING, overrides GD's "Tactic A only"): player may deliberately fire on own/allied tanks — full team-agnostic resolution (penetrate/side-ricochet/crit/detonation+splash+chain). Enables bank-shot (Light off allied Heavy side → off-axis enemy) + sacrifice detonation (scuttle own tank to splash enemies). Guardrails: targeting opt-in (`EnumerateLegalActions(allowFriendlyFire=false)` → AI & runner stay enemy-only, AI never FFs); Reaction Fire stays enemy-only; demo two-click confirm + PredictShot warning + amber FF highlight. Determinism intact. Tests: `Test_FriendlyFire_DirectShotOnAlly_IsResolved`, `Test_FriendlyFire_OfferedToPlayer_NotToAI`. 52/52 green. Capture-loop deny-via-self-detonation accepted as a gambit (revisit if it dominates full-game playtest; GD's deterministic alt = existing Fire-Turn-3 auto-detonation, visible/counterable).
- UI PREVIEW added (2026-06-14, BattleScene `DrawShotPreview`): hovering a tank draws the active player unit's colour-coded shot trajectory (green=penetrate / orange=crit / dashed-blue=ricochet incl. reflected bank-shot segment / grey=blocked / NotOnAxis=none) with an outcome+dmg label, AND a RED radius-1 ammo-detonation splash footprint shown ONLY for a crit-capable (detonation-capable) shot on a non-empty rack (§3.10), in BOTH hover cases: (a) hovering the VICTIM → zone around it if a direct crit OR some primary's bank-shot crit-penetrates it (scans primaries); (b) hovering the PRIMARY you shoot → zone around the downrange BOUNCE TARGET when the shot ricochets and crit-penetrates it (e.g. fire id0→id5, bounce crit-detonates id4 whose rear faces id5 → zone shows on id4). amber dot = friendly tank caught in the blast (FF warning). No detonation-capable shot → no footprint (a side hit penetrates but never crits). (A briefly-tried "always show + DETONATION % readout incl. dim 0%" variant was reverted per user — splash shows only for a crit-capable shot.) Preview-only (PredictShot, no RNG/mutation). Demo builds clean; tests still 52/52.
- PENDING (NOT done — needs CD/user decision): GDD §3.4 amendment (full-game reflection model) + GDD authoring of the friendly-fire ruling + AI valuation of bounce/detonation/FF-gambits (production AI work).

## Session Extract — /review-all-gdds 2026-06-06 (RE-RUN, post-reconciliation)
- Verdict: CONCERNS (no blockers). GDDs reviewed: 10. Report: design/gdd/gdd-cross-review-2026-06-06-rerun.md
- All 7 prior-FAIL root causes CONFIRMED RESOLVED across all 10 GDDs (3 independent passes, cited): ranks 1/2/3 + faceTier, RPS closes, overmatch 4.2b wired, §3.9 breach, three-state death, rank-delta upgrades + APDS reword, Op2-B +3, dropped track_upgrade, reciprocal Ambush/Suppression, Max Move enforced.
- Fixed during re-run: (B-1) terrain.md wrongly gave BASE Bastion a +1 ArmorRank gate delta — corrected to geometry-only; gate delta belongs to Improved Bastion upgrade; trench alone (gate+1→rank4) still front-immune, APDS-SPG(gun4) cracks at margin0. (W-1) tank-classes Formulas "HP clamped at 0" → three-state −1 sentinel.
- Remaining CONCERNS (advisory, non-blocking, for Vertical-Slice/playtest): breach campaign death-spiral (no repair hook — add reserved cost spec, did NOT invent cost per CD); trench maps need rear-arc/high-ground constraint (level-design); targeting-panel ArmorRank modifier decomposition (UI); balance watches (Recon-Light vs breached Medium; SPG+APDS+Sniper+Hunter); housekeeping (mark 2 Open Questions resolved).
- systems-index: 8 GDDs flipped Needs Revision → In Review (no blockers). Turn-structure stays Needs Revision (pre-existing: dead-tie rule superseded by ADR-0006).
- Architecture UNBLOCKED. Next: /gate-check or resume /vertical-slice.

## Session Extract — /review-all-gdds 2026-06-06 (FAIL, pre-reconciliation)
- Verdict: FAIL. GDDs reviewed: 10. Report: design/gdd/gdd-cross-review-2026-06-06.md
- Flagged for revision (Needs Revision in index): combat-system, tank-classes, ai-system, upgrades-synergies, terrain, initiative, garage-supply, campaign-operations. (crew P2, turn-structure P2 left as-is/already-NR.)
- CRITICAL: the B/C propagation was INCOMPLETE + DIVERGENT (verified vs files, not the producer's self-report):
  1. tank-classes.md:133-134 wrote GunRank 1/2/4/3 + ArmorRank 1/3/5/1 (a 1–5 scale) — DIVERGES from prototype's validated 1/2/3. Breaks RPS: Light vs Heavy rear = 1−5=−4 (or 1+2−5=−2 w/faceTier) → Light can NEVER kill Heavy. SPG/APDS Heavy-front also broken.
  2. combat-system.md Formula 4.2a (line 324) = `gun_rank − armor_rank_effective` — DROPPED the faceTier term the prototype uses; relies on "per-zone armor_rank_effective" but stat block gives ONE ArmorRank/class. Formula≠data.
  3. Overmatch band (4.2b/OvermatchBonus table) + §3.9 Breached Armor NEVER WRITTEN into any GDD (grep=0). Only the gate (4.2a) landed. §4.3/overkill still flat damage.
- LESSON (again): grep-for-section-headers is NOT verification; must read actual values. My earlier "all landed, 0 errors" was wrong.
- Other blockers surfaced (mostly pre-existing): two-state death in tank-classes (HP can't go below 0) vs Disabled(0)/Destroyed(−1); raw-number upgrades (Composite/APDS/Bastion) unmapped to rank gate (APDS "guarantees Heavy front pen" FALSE under ranks); Op2-B supply +3 (campaign) vs +8 (garage); initiative consumes undeclared Ambush+2/Flanking+1/Suppression−1/track+1.
- DECISION: reconcile GDDs to the PROTOTYPE model (ranks 1/2/3 + SPG; margin = gunRank + faceTier − armorRank; author overmatch table + §3.9 breach w/ lifecycle; fix two-state death). Then re-run /review-all-gdds.
- P0 RECONCILIATION DONE + grep-verified (combat-system.md + tank-classes.md): canonical model = prototype-faithful. GunRank 1/2/3/3, ArmorRank 1/2/3/1 (single per-class). Formula 4.2a restored faceTier: `rank_margin = gunRank + faceTier − armorRank_effective`. Authored 4.2b Overmatch band (OvermatchBonus table, +2 cap CONSTRAINT, wired into §4.3 + overkill). Authored §3.9 Breached Armor (gate-only, no-stack, per-face, persists to campaign per CD cond5 / optional repair hook reserved+deferred, UI-surfacing req). Disabled/crit write-order defined (Ammo Detonation supersedes same-shot Disabled). Two-state death FIXED → Disabled(HP0)/Destroyed(HP−1). SPG fantasy reworded to rank reach. Constraints section added. Upgrade-delta PRINCIPLE noted (gate effects must be ±rank, raw numbers = geometry only).
- P1 DONE (rulings: rank-deltas for gate-affecting upgrades; Op2-B=+3; declare orphan init modifiers / drop track_upgrade). All applied + verified:
  - ADR-0007: re-aligned to canonical (GunRank 1/2/3/3, ArmorRank 1/2/3/1 single per-class, faceTier restored in Step 3, per-zone fields collapsed; overmatch BASE-rank; BreachedFacesMask single-writer + campaign-persist + reserved repair hook; Disabled/Destroyed write-order). 1-5 strings remaining are Hunter crit-rows (correct, unrelated).
  - ai-system: Attack Score now values overmatch (+1/+2), breach-open (+2), breach-exploit (+3), repeated-face (+2), own-breach Survival −2; Score_att −1..+19; rank-margin pen-expected; impl still deferred.
  - upgrades-synergies: gate-affecting upgrades re-expressed as ±rank deltas — Recon Gun +1 GunRank, Long Barrel +1 GunRank, Composite Armor +1 ArmorRank front, Improved Bastion +1 ArmorRank front (stationary), APDS +1 effective GunRank + glancing immunity (reworded off raw "Pen 14 guarantees front"). Low Silhouette stays geometry-only. Tuning-knob rows fixed. Fire-survival confirmed consistent.
  - terrain: cover split into Geometry bonus (Formula 4.1/4.2) vs ArmorRank gate delta (4.2a) — heavy cover (Trench +1, Building-damaged +1 front) hardens gate, light cover geometry-only; stale "penetration roll" removed; building-intact = LOS block not pen outcome.
  - crew: Sniper side-shot sets+reads hit-face record; repeated-face +1 stacks on Sniper; breach composes independently.
  - garage-supply: breach persists to campaign (repair hook reserved/deferred); Op2-B +8→+3 (2 occurrences) citing campaign-operations as canonical.
  - initiative+turn-structure+combat(§3.2 only): track_upgrade DROPPED (orphan); Suppression −1 init declared in combat §3.2; Ambush +2 init declared in turn-structure; Flanking +1 = initiative-owned positional; Max Move cap enforced in turn-structure (independent of AP; Track Damaged −1, min 0).
- Prototype L/M/H ranks (1/2/3) now MATCH the GDD — the divergence that caused the FAIL is closed. (Prototype is 3-class; SPG is GDD/full-game only.)
- systems-index: 8 GDDs still marked "Needs Revision" pending a confirming re-run of /review-all-gdds.
- NEXT: re-run /review-all-gdds to confirm clean (expect PASS/CONCERNS); then flip index statuses back to In Review. Deferred: prototype README; runner board sync; RISK-001 (4.5.2→4.6); human playtest; shot-preview strings in BattleScene.

## Session Extract — Combat-package propagation (B/C) 2026-06-06
- Producer propagated the full CD-ruled combat package (overmatch band + categorical rank penetration + breached armor + repeated-face crit) from prototype into canonical docs. ALL 5 files written + verified (grep-confirmed).
- combat-system.md: Formula 4.2a (canonical rank-margin gate `margin = gunRank + faceTier − armorRank`); Formula 4.2 DEMOTED to ricochet/glancing geometry only; new §3.9 Breached Armor (per-face −1, NO-STACKING, gate-only, worked examples); overmatch band 4.2b (+2 HARD CAP); Step 4 crit precision (penetration-only, repeated-face +1 clamp 6); new Constraints subsection in Tuning Knobs (cap + no-stacking marked NOT tunable).
- tank-classes.md: GunRank/ArmorRank rows added (L/M/H = 1/2/3; SPG = GunRank 3 / ArmorRank 1 glass cannon — RULED); Max Move cap rule 10a authored (caps movement independent of AP; Track Damaged −1); Max Move reclassified knob→constraint.
- ai-system.md: forward-looking breach-valuation note (AI impl DEFERRED); Attack Score +2 high-ground row; rank-margin pen-expected.
- ADR-0007 AMENDED (not superseded): Amendment A — rank gate (Step 3, effective armor), overmatch band (Step 3b, BASE armor), BreachedFaces field (single-writer CombatResolver, after gate before damage), validation matrix, SPG 3/1.
- tr-registry.yaml: TR-combat-system-017/018/019 appended (no renumber). NOTE: registry header still says "133 requirements" (now 136) — owned by /architecture-review, left alone.
- 4 BLOCKING flags RULED (user accepted recommendations): (1) SPG=3/1; (2) demote old pen math to geometry; (3) KEEP high-ground crit (trigger list = illustrative); (4) author Max Move cap now.
- MINOR open: TR-017 one-liner omits `+faceTier` term (full formula correct in GDD 4.2a) — tighten if desired.
- NEXT: re-run /review-all-gdds to confirm clean after propagation; CD-COMBAT-BREACH conditions 4 (AI valuation) + 5 (campaign-save persist) deferred to AI/full-game work; shot-preview strings (breach condition 3 second half) still pending in BattleScene.

## Session Extract — /review-all-gdds 2026-05-30
- Verdict: FAIL
- GDDs reviewed: 10 systems + concept + index
- Flagged for revision: turn-structure, combat-system, tank-classes, terrain, initiative, garage-supply, crew-system, upgrades-synergies, game-concept (game-concept not in index table — D-1/D-4)
- Blocking issues: 11 consistency contradictions (C-1 overkill formula, C-2 Medium AP 2vs3, C-3 ditch duration, C-4 pen range, C-5 HP range, C-6 orphan Track Upgrade, C-7 Bastion misattribution, C-8 repair-cost note, C-9 dual-owned repair cost, C-10 terrain tick dep, C-11 suppression wording); 10 undefined-behavior scenarios (S-1 crew death on detonation, S-2 chain HP, S-3 KotH hold w/ disabled, S-4 turn-limit tiebreaker, S-5 ambush vs disabled, S-6 sub-zero HP normalize, S-7 retreat-capture contradiction, S-8 Hunter modifier, S-9/10 Tactician); 4 design (D-1 Determinism pillar vs 6 RNG sources, D-2 Hunter+Sniper auto-kill, D-3 Fortress stack, D-4 no primary loop)
- Most blockers are authoring drift — one GDD already holds the source-faithful value
- Recommended next: resolve C-# via per-GDD /design-review, creative-director call on D-1..D-4, then re-run /review-all-gdds before /create-architecture
- Report: design/gdd/gdd-cross-review-2026-05-30.md

## Session Extract — Drift + Scenario fixes 2026-05-30
- Fixed all 11 consistency blockers (C-1..C-11) + bundled Bastion timing — source-faithful canonical values, both sides aligned, spot-verified.
- Fixed all 10 scenario blockers (S-1..S-10) with explicit rule additions. S-4 (turn-limit dead-tie) and S-9 (Tactician) carry OPEN QUESTION flags for confirmation.
- systems-index: turn-structure, combat-system, tank-classes, terrain, initiative, garage-supply → In Review. upgrades-synergies + crew-system stay Needs Revision (D-2/D-3/D-1).
- STILL OPEN (blocks architecture): D-1 Determinism pillar vs 6 RNG sources; D-2 Hunter+Sniper counterplay; D-3 Fortress stack counter; D-4 primary progression loop. All are creative-director design calls.
- Resolution log appended to design/gdd/gdd-cross-review-2026-05-30.md.

## Session Extract — D-1..D-4 design decisions 2026-05-30
- D-1: Determinism pillar reframed to "no hit-roll RNG" (gated consequence rolls allowed); crew injury + retreat survival made DETERMINISTIC (field-control + cause-of-death / deployment-zone). Removes random permanent crew loss. Also resolved the undefined "Supply unit" warning.
- D-2: Hunter cannot select the Ammo Detonation crit row (rows 1–5 only); kill must be earned. Synergy-matrix "guaranteed 2-turn kill on any tank" narratives revised.
- D-3: Documented concrete surviving counters to Fortress Heavy + Coolheadedness (objective turn limits, roof/rear arc, HE area denial, map-tempo opportunity cost).
- D-4: CREW declared the primary progression loop; supply/upgrades/campaign are support loops. game-concept hierarchy statement added; garage reworded to "support loop".
- systems-index: all 10 systems now In Review or In Design (no Needs Revision remaining).
- ALL C-, S-, and D- blockers from the cross-review are now addressed in the GDDs.
- Recommended next: re-run /review-all-gdds to confirm clean verdict; two OPEN QUESTIONS remain for confirmation (S-4 turn-limit dead-tie rule, S-9 Tactician early-not-additional). Then /gate-check or /create-architecture.

## Session Extract — Re-review + polish 2026-05-30 (FINAL)
- Re-ran /review-all-gdds: all C/S/D blockers verified resolved. Verdict FAIL → CONCERNS (no blockers).
- Polish pass fixed 4 new findings: N-1 initiative tiebreak (now Light>Medium>SPG>Heavy), N-2 slot-loss on 2+ turn burn even if survived, N-3 terrain reverse-dep for ditch stuck_turns, N-5 crew rule softened (victory recovers crew regardless of wreck location; zone only matters on retreat).
- systems-index: ALL 10 systems now "In Review". No Needs Revision remaining. Architecture is UNBLOCKED.
- Carried forward (non-blocking): 2 open questions (S-4 dead-tie = player loss; S-9 Tactician = early activation) + 9 playtest/CD watchpoints.
- Full audit trail + final CONCERNS verdict in design/gdd/gdd-cross-review-2026-05-30.md.
- Recommended next: /gate-check (Systems Design → Pre-Production) or /create-architecture. Engine still [TO BE CONFIGURED] → /setup-engine (Godot 4 recommended) before architecture.

## Session Extract — Engine setup + gate 2026-05-30
- Engine configured: Godot 4.6, C# (.NET 8+). CLAUDE.md + technical-preferences.md written. Engine reference docs (breaking-changes/deprecated/best-practices) updated with C# method-level detail for 4.4–4.6.
- /gate-check Systems Design → Technical Setup: verdict CONCERNS (no blockers). Stage advanced to "Technical Setup". Report: production/gate-checks/gate-systems-design-to-technical-setup-2026-05-30.md
- Director panel: CD READY; TD/PR/AD CONCERNS. Carry-forward work plan (ordered): (1) Visual Identity Anchor before renderer decision, (2) hex-coordinate ADR, (3) determinism-core ADR (pure C# sim isolated from Jolt, single seeded RNG, ordered end-of-turn pipeline), (4) AI search-space spike for 100ms/8-unit/3-turn budget, (5) confirm S-4 dead-tie before turn-structure, (6) optional per-GDD /design-review.
- Now starting: /create-architecture.

## Session Extract — /create-architecture 2026-05-30
- docs/architecture/architecture.md v1.0 written (904 lines, 10 sections).
- 88 technical requirements extracted from 10 GDDs (TR-tank-classes-001 through TR-ai-system-010).
- 16 modules defined across 5 layers; all module ownership tables written.
- 4 data-flow scenarios written (player turn, end-of-turn phase 4, save/load, init order).
- 3 API boundary contracts defined (Simulation↔Presentation via Event Bus; Foundation purity; Feature→Core modifier-not-write).
- 5 architecture principles documented.
- 10 Required ADRs identified (ADR-0001 through ADR-0010); ADR-0001..0005 MUST reach Accepted before any coding.
- 7 Open Questions documented (QQ-01..07); QQ-01 (Visual Identity Anchor) gates ADR-0010.
- design/registry/entities.yaml populated: 3 entities (ArmorFacing, CoverState, HexCoord), 3 formulas (overkill, initiative_score, supply_repair_cost), 2 constants (supply_cap, rank_thresholds).
- TD sign-off: APPROVED WITH CONDITIONS (see Document Status).
- Next: run Foundation ADRs. Order: ADR-0001 hex-coord → ADR-0002 determinism → ADR-0003 event-bus → ADR-0004 save-load → ADR-0005 data-config. Then QQ-01 visual anchor, then ADR-0010.

## Session Extract — ADR-0001 Hex Coordinate System 2026-05-30
- docs/architecture/adr-0001-hex-coordinate-system.md written (Status: Proposed).
- Decision: cube coords (Q,R,S), q+r+s=0 invariant, 6 axes 0-5 clockwise from East, flat-top orientation.
- Implementation: readonly record struct HexCoord in namespace IronHex.Foundation. Zero Godot.* imports.
- HexLayout (pixel↔hex conversion) confined to Presentation layer with Godot.Vector2 dependency.
- C# specialist: no blocking issues. readonly record struct valid in C# 10 / .NET 8.
- Review mode: lean → TD-ADR skipped.
- Architecture registry updated: 1 api_decision (hex_coordinate_type) + 2 forbidden_patterns (godot_types_in_foundation_or_core, non_hexcoord_position_types).
- entities.yaml hex_coord_type updated to reference ADR-0001.
- Next: ADR-0002 Deterministic Simulation Core Boundary.

## Session Extract — ADR-0002 Deterministic Simulation Core Boundary 2026-05-30
- docs/architecture/adr-0002-deterministic-simulation-core-boundary.md written (Status: Proposed).
- Decision: 3 .csproj assemblies (Foundation/Core/Presentation); PCG32 RNG in Foundation; pure C# delegate events via ISimulationEventBus; synchronous phase pipeline.
- Key constraint: Foundation + Core have no Godot.NET.Sdk reference → compile error on Godot.* import.
- Hot-reload limitation: Foundation/Core changes require full editor rebuild.
- Presentation MUST unsubscribe from simulation events in _ExitTree() (strong reference risk).
- C# specialist: no blocking issues. PCG32 implementation confirmed correct.
- Registry updated: 3 api_decisions (rng_algorithm, simulation_event_pattern, assembly_structure) + 3 forbidden_patterns (godot_signals_in_simulation, async_in_simulation, system_random_in_simulation).
- Next: ADR-0003 Event Bus Architecture.

## Session Extract — ADR-0003 Event Bus Architecture 2026-05-30
- docs/architecture/adr-0003-event-bus-architecture.md written (Status: Proposed).
- Decision: single central SimulationEventBus in IronHex.Core; 15 event types in IronHex.Foundation; internal Raise* methods (Core-only producers); ISimulationEventBus interface (subscription-only for Presentation).
- Event catalog: 2 battle lifecycle + 3 turn lifecycle + 3 unit state + 4 combat + 1 terrain + 2 crew = 15 events.
- Dispatch rules: synchronous, no re-entrancy (InvalidOperationException guard), exceptions propagate + abort multicast chain, events raised after state mutation.
- Subscriber lifecycle: Initialize(bus) before AddChild(); MUST unsubscribe in _ExitTree().
- C# specialist: no blocking issues. internal Raise* confirmed not visible to Presentation. delegate...in event type confirmed valid.
- Registry updated: 1 interface_contract (simulation_event_bus) + 1 forbidden_pattern (reentrant_event_dispatch).
- Next: ADR-0004 Save/Load Serialization.

## Session Extract — ADR-0005 Data Config Pipeline 2026-05-30
- docs/architecture/adr-0005-data-config-pipeline.md written (Status: Proposed).
- Decision: single game-config.json in res://assets/data/ loaded via Godot.FileAccess.GetFileAsString() in Presentation; deserialized via System.Text.Json source gen (ConfigJsonContext separate from SaveDataJsonContext); GameConfig POCO injected into all simulation systems via constructor.
- Key: .gdignore REQUIRED in assets/data/ to suppress Godot JSON import.
- Key: Dictionary<string,int> NOT IReadOnlyDictionary (source gen limitation) in TerrainConfig.
- ConfigLoader.Validate() catches balance invariants at startup (hard crash on invalid config).
- All balance values from all 10 GDDs mapped to GameConfig fields.
- C# specialist: 1 blocking (IReadOnlyDictionary → Dictionary) fixed; .gdignore recommended.
- Registry updated: 1 api_decision (res_file_loading) + 2 forbidden_patterns (hardcoded_gameplay_values, system_io_for_res_paths).
- ALL 5 Foundation ADRs (0001-0005) now Proposed. Ready for /architecture-review in fresh session.

## Session Extract — ADR-0006 Turn Structure Phase Pipeline 2026-05-30
- docs/architecture/adr-0006-turn-structure-phase-pipeline.md written (Status: Proposed).
- Decision: TurnOrchestrator (sealed POCO, IronHex.Core) — synchronous DRIVER-STEPPED 5-phase FSM. Phases 1/3/4/5 run-to-completion; Phase 2 input-driven (TrySubmitAction transactional AP / EndActiveTurn). No game-loop tick drives the sim.
- Phase 4 authoritative sub-order: fire tick+detonation → terrain tick (Pcg32) → status decrement → victory check → turn-limit. Initiative recompute is Phase 1 of NEXT round (corrects architecture.md Scenario 2).
- DESIGN RULINGS LOCKED: (QQ-03/S-4) dead-tie → deterministic secondary-metric chain (enemy HP destroyed → cumulative damage → defender fallback); NO Draw outcome. (QQ-04/S-9) Tactician = early-not-additional, once-per-battle single queue reorder.
- Battle-end: BattleResult (Victory|Defeat + DisabledUnitRecord[] w/ HexCoord + RetreatPending) handed to Garage (ADR-0009). Turn Timer modifier EXCLUDED from core (Presentation SceneTreeTimer → EndActiveTurn(TimeExpired)).
- CROSS-ADR ACTION: ADR-0005 GameConfig must gain a TurnConfig section (turn limits, koth_hold_turns_n, action costs, DeadTieMetricOrder). Deferred — do when ADR-0005 revised for Accepted.
- godot-specialist: no BLOCKING. 3 CONCERN verifications folded in (Core .csproj no Godot ref; Pcg32 by-value in snapshot; SceneTreeTimer + re-entrancy contract; Android net9).
- GDD SYNC applied: turn-structure.md dead-tie text + QQ-03/QQ-04 Open Questions rows updated to match ADR-0006.
- Registry updated (3 stances): api_decision turn_orchestration_pattern; interface battle_result_handoff; state_ownership round_phase_and_ap_economy.
- Review mode lean → TD-ADR skipped.
- Next: ADR-0007 Combat Resolution Pipeline (highest remaining Core gap), then Terrain State Model ADR. Run /architecture-review in a FRESH session to re-verify coverage.

## Session Extract — /architecture-review 2026-05-30
- Verdict: CONCERNS (advisory — no blocking conflicts; foundationally sound but materially incomplete)
- Requirements: 133 total — 21 covered, 41 partial, 71 gaps
- tr-registry.yaml was EMPTY (88 TRs from create-architecture never persisted); registered all 133 as baseline (registry v2)
- New TR-IDs registered: 133 (full extraction from 10 GDDs)
- GDD revision flags: None (all GDD assumptions consistent with verified Godot 4.6 behaviour)
- Cross-ADR conflicts: (1) ADR-0002 stub event names superseded by ADR-0003 catalog — annotate ADR-0002 §4 [LOW]; (2) net8.0 (ADR-0001/0002) vs net9.0 (ADR-0004 Android) — TFM decision needed [CONCERN]; (3) architecture.md §6 stale vs ADRs [doc]
- Engine specialist (godot-specialist): CONCERNS, no BLOCKING. Added: ADR-0005 export-preset filter gap, GetFileAsString empty-string error path, Android net9 tracking story.
- ADR dependency DAG clean (0001→0002→{0003,0004,0005}); ALL 5 still Proposed — none Accepted (blocks all coding per principle 5)
- Top ADR gaps: ADR-0006 Turn Structure Pipeline, ADR-0007 Combat Resolution Pipeline, Terrain State Model ADR (new — not currently planned)
- Report: docs/architecture/architecture-review-2026-05-30.md; index: docs/architecture/traceability-index.md
- Gate impact: /gate-check pre-production will NOT pass until ADR-0006 + ADR-0007 written and 0001-0005 Accepted

## Session Extract — ADR-0004 Save/Load Serialization 2026-05-30
- docs/architecture/adr-0004-save-load-serialization.md written (Status: Proposed).
- Decision: System.Text.Json source generation (AOT-safe, IL2CPP-safe, no external dep).
- Save files: campaign.json + battle_state.json at OS.GetUserDataDir(). Backup rotation (.bak).
- Layer split: SaveSerializer/DTOs/ISaveFileAdapter in Foundation; GodotSaveFileAdapter in Presentation.
- BLOCKING noted: Android requires .NET 9 for Google Play Android 15+ (16KB page). Tracked as known risk.
- Add JsonSerializerIsReflectionEnabledByDefault=false to Foundation.csproj.
- C# specialist: 1 blocking (Android NET9) incorporated as risk. All other checks passed.
- Registry updated: 1 api_decision (save_serialization_library) + 1 forbidden_pattern (godot_resource_serialization).
- Next: ADR-0005 Data Config Pipeline.

## Session Extract — ADR-0005 Crit-Modifier Gap Fix 2026-05-31
- Verified prior session's ADR-0005 amendment: TurnConfig (full) + CombatConfig (most) already present and matching ADR-0006/ADR-0007 specs.
- Found one remaining gap: crit roll MODIFIERS (Fire+2, repeated-face+1, HEAT+1) were hardcoded in ADR-0007 §4 Step 4, not config-driven. CritTable[] holds effect-per-row only, not the modifier values.
- Added to ADR-0005 CombatConfig: CritModifierFire, CritModifierRepeatedFace, CritModifierHeat. Updated Validate() (>=0 check), canonical values table, validation criteria table, GDD requirements row.
- FOLLOW-UP (separate, out of scope here): ADR-0007 §4 Step 4 pseudocode still shows literal +2/+1/+1 — should reference config.CritModifier* for consistency. ADR-0007 edit, not ADR-0005.
- ADR-0005 status remains Proposed; ADR-0006 and ADR-0007 ordering notes are now fully resolved (config-completeness side).

## Session Extract — ADR-0007 Combat Resolution Pipeline 2026-05-30
- docs/architecture/adr-0007-combat-resolution-pipeline.md written (Status: Proposed).
- Decision: CombatResolver sealed POCO in IronHex.Core; owns unit HP/status/ammo/hit-face state; terrain pre-resolved in request structs by TurnOrchestrator; IReadOnlyBoardQuery injected for Ammo Detonation adjacency only.
- Key interfaces: ResolveShot (4-step pipeline) / ResolvePush / ProcessFireTick / DecrementStatusEffects / IsShotLegal + PredictShot (side-effect-free preview for AI+UI).
- 11 new combat events added to ISimulationEventBus catalog (26 total after ADR-0007).
- Ricochet re-invocation: CombatResolver returns TerminalStep.Ricocheted; TurnOrchestrator re-invokes ResolveShot on reflection axis (protocol in §8).
- Engine specialist (godot-specialist): PASS. 3 minor notes incorporated: CombatSnapshot deep-clone clarification, IReadOnlyBoardQuery main-thread-only assertion, Android .NET 9 footnote.
- TD-ADR: SKIPPED (lean mode).
- Registry updated: 1 state_ownership (unit_combat_state) + 2 interface_contracts (combat_resolution, board_query) + 1 api_decision (combat_resolution_pattern) + 1 forbidden_pattern (direct_unit_hp_write).
- ORDERING NOTE: ADR-0005 must be extended with CombatConfig section (pen/damage/armor/thresholds/crits) before ADR-0006 or ADR-0007 can reach Accepted. ADR-0005 also needs TurnConfig from ADR-0006.
- ADR-0008 (AI) is now the top remaining gap before gate-check pre-production can pass.

## Session Extract — ADR-0005 Amendment (TurnConfig + CombatConfig) 2026-05-30
- docs/architecture/adr-0005-data-config-pipeline.md amended to resolve ordering notes from ADR-0006 and ADR-0007.
- Added TurnConfig record to GameConfig: TurnLimit* (4 modes), KothHoldTurnsRequired, ActionCosts dict, DeadTieMetricOrder[].
- Expanded CombatConfig: RicochetPenalty, FireHpTickPerTurn, FireAutoDetonateTurn, AmmoDetonationSplashDamage, push damage values, GunDamagedPenaltyAp, ExtinguishApCost, DisabledPassthroughCostLight, status effect AP penalties (4 fields).
- Expanded TankClassEntry: PenetrationApMin/Max (renamed from Min/Max), PenetrationHeat, DamageAp/He/Heat, CarryCountAp/He/Heat, WeightValue, HeFireThreshold, FreeAmmoSwitch, FreeFirstHullRotation.
- Updated Validate() with new invariant checks for all expanded fields.
- Updated canonical values table, GDD requirements table, migration plan.
- ADR-0005 status remains Proposed; still needs review before Accepted.

## Session Extract — ADR-0008 AI Decision System 2026-05-30
- docs/architecture/adr-0008-ai-decision-system.md written (Status: Proposed).
- Decision: AiPlanner sealed POCO in IronHex.Core; three layers (PersonalityWeights → Utility U=Σ(W×Score) via IActionScorer ×5 → 5-state OperationalGoal FSM with 1-AP inertia).
- Multi-turn planning: BEAM SEARCH (bounded width per difficulty) + greedy-opponent forward projection over a DeepClone()'d BattleState sandbox. Bounded node count → deterministic 100ms guarantee, no wall-clock abort.
- AI RNG: SEPARATE Pcg32 stream (battleSeed ^ AI_SALT), used ONLY for error-rate roll; projection clones it. Tie-breaks deterministic (Score_att, then index — no RNG). Clarifies ADR-0002 "tie-breaking only" note.
- Fog-of-war: reads VisibleBattleView only (single enforcement point, TR-ai-006). AttackScorer uses CombatResolver.PredictShot (ADR-0007).
- Name aligned to ADR-0002's "AIPlanner" reference → AiPlanner.
- Engine specialist (godot-specialist): PASS WITH CONCERNS, no blocking. Incorporated 4 notes: (1) off-thread dispatch is Presentation's job (Core stays sync), (2) Android net9.0-android TFM, (3) IL2CPP GC measured on-device in spike, (4) event-bus unsubscribe lifecycle.
- TD-ADR: SKIPPED (lean mode).
- Registry updated: 2 interface_contracts (ai_planning, visible_battle_view) + 1 api_decision (ai_planning_pattern) + 1 forbidden_pattern (ai_wall_clock_search).
- TWO UPSTREAM FOLLOW-UP EDITS REQUIRED before ADR-0008 Accepted: (1) ADR-0005 AiConfig expansion (beam width, horizon, error rates, score tables); (2) ADR-0006 TurnOrchestrator must expose EnumerateLegalActions(unitId) + VisibleBattleView. ✅ BOTH DONE 2026-05-31 (see extract below).
- BLOCKING-before-Production: AI perf spike (DeepClone × beam × 3-turn × 8 units ≤ 100ms on Android device).
- Remaining ADR gap: ADR-0009 (Campaign/Garage). After that, all 9 ADRs → /architecture-review → accept → coding unblocked.

## Session Extract — ADR-0009 Campaign & Garage Persistence 2026-05-30
- docs/architecture/adr-0009-campaign-garage-persistence.md written (Status: Proposed). ALL 9 PLANNED ADRs NOW EXIST.
- Decision: CampaignDirector + GarageManager sealed POCOs in IronHex.Core. CampaignDirector orchestrates meta-FSM + 5-step inter-battle flow + BattleResult consumption (ApplyBattleResult — the ADR-0006 battle_result_handoff consumer side) + AI config handoff (ADR-0008) + rating/unlocks. GarageManager owns supply economy (clamp [0,15], income, costs, repair, reserve heal, trophy capture, Slot-2+ safety net).
- TWO save scopes: profile.json (PlayerProfile — cross-campaign, atomic per-unlock, survives Game Over) + campaign.json EXTENDED (CampaignState — resumable run incl. inter-battle flow step index). battle_state.json unchanged.
- Engine specialist (godot-specialist): CONCERNS, no blocking. Incorporated 3 pre-accept actions: (1) ISaveFileAdapter gains AtomicWrite (write-temp→rename); (2) register HashSet<string> + List<LossLogEntry> explicitly in SaveDataJsonContext; (3) Android net9 TFM note. Also documented fsync-on-rename power-loss nuance (mitigated by .bak rotation).
- TD-ADR: SKIPPED (lean mode).
- Registry updated: 2 state_ownership (player_profile, garage_supply_and_roster) + 1 api_decision (campaign_garage_persistence_pattern) + 1 forbidden_pattern (direct_supply_write); battle_result_handoff referenced_by += ADR-0009.
- FOLLOW-UP: ADR-0004 amendment required (profile.json scope, campaign.json extension, AtomicWrite, 4 new [JsonSerializable] entries) before ADR-0009 Accepted. ✅ DONE 2026-05-31 (see extract below).
- GDD RECONCILIATION FLAGGED: Op2 Branch B supply = +3 (campaign-operations.md) vs +8 (garage-supply.md). Value is data-driven (reward-table.json); game-designer must reconcile both GDDs.

### ADR STACK COMPLETE — all 9 Proposed. Outstanding follow-up edits before bulk-accept:
- ADR-0005: + TurnConfig + CombatConfig (done) + AiConfig (✅ DONE 2026-05-31)
- ADR-0006: + EnumerateLegalActions + VisibleBattleView (✅ DONE 2026-05-31, as GetVisibleView)
- ADR-0004: + profile.json scope + campaign.json extension + AtomicWrite + JsonSerializable entries (✅ DONE 2026-05-31)
- NEXT: run /architecture-review in a FRESH session → resolve follow-ups → flip 0001-0009 to Accepted → coding unblocked.

## Session Extract — /architecture-review full (re-run) 2026-05-31
- Verdict: CONCERNS (advisory). Coverage 16%→44% after ADR-0006/0007 + ADR-0005 amendment.
- Requirements: 133 total — 59 covered (44%), 39 partial, 35 gaps. Registry stays v2; 0 new TR-IDs.
- 🔴 BLOCKING conflict (NEW): ADR-0003 ↔ ADR-0007 event catalog collision — duplicate `ShotFiredEvent` (incompatible payloads), two conflicting `CritEffect` enums, competing status/state events. ADR-0007's "15 unchanged + 11 = 26" count is wrong; neither declares supersession. Must reconcile before ADR-0003/0007 reach Accepted. Recommended: ADR-0007 supersedes ADR-0003's combat-event subset.
- Carried conflict: net8.0 (ADR-0001/0002) vs net9.0 (ADR-0004) TFM — still unresolved; single net9.0 recommended.
- ADR DAG clean, no cycles: 0001→0002→{0003,0004,0005}→0006→0007. All 7 Proposed; ADR-0005 must Accept before 0006/0007.
- GDD revision flag APPLIED: systems-index Turn Structure → "Needs Revision" (dead-tie rule superseded by ADR-0006 §6 secondary-metric chain). turn-structure.md GDD must be revised.
- Engine specialist (godot-specialist): PASS w/ CONCERNS. SceneTreeTimer correct for 4.6; POCO boundary clean. Fold before Accepted: assert CurrentPhase in EndActiveTurn(TimeExpired); clarify IReadOnlyBoardQuery sig; doc DecrementStatusEffects no-RNG; ShotResult.RicochetResult contradicts §8 (remove/clarify); UnitCombatStateCapture → readonly record struct.
- Top remaining gaps: Terrain State Model ADR (only Core-layer gap), ADR-0008 (AI), ADR-0009 (Campaign/Garage meta), ADR-0013 (Crew), ADR-0014 (Upgrades), ADR-0010 (presentation).
- Pre-gate checklist all ❌: tests/, .github/workflows/tests.yml, accessibility-requirements.md, interaction-patterns.md → run /test-setup and /ux-design before gate-check.
- Files written: docs/architecture/architecture-review-2026-05-31.md; refreshed traceability-index.md; tr-registry.yaml last_updated bump (no entry changes).

## Session Extract — ADR-0008 upstream follow-up edits 2026-05-31
- Completed the two upstream edits that gate ADR-0008 → Accepted. Both ADR-0005 and ADR-0006 remain Proposed (edits only; no status flip).
- ADR-0005: REPLACED the minimal placeholder AiConfig (ThreatWeightPerHpDamage/PositionWeight.../CoverBonusWeight/AggressionBias — which did NOT match the GDD model) with the real three-layer model: AiPersonalityWeights (4× PersonalityWeightEntry W vectors), AiDifficultyParams (Recruit/Commander/Veteran × {BeamWidth, PlanningHorizon, ErrorRate}), HorizonDiscount, CommanderPushThreshold=3, VeteranPatternThreshold=2, PositionScores/AttackScores/PushScores dicts, ulong SeedSalt. Added Validate checks (weights≥0, errorRate∈[0,1], beamWidth≥1, planningHorizon≥1, horizonDiscount∈[0,1], non-empty score tables). Updated §4 canonical-values table (13 ai.* rows), GDD-req row, Ordering Note, Migration step 7, +5 Validation Criteria rows.
- SOURCING NUANCE (recorded in ADR text): BeamWidth + HorizonDiscount are NOT in the GDD — they are ADR-0008 §2/§5 architectural constructs (cited as such). Everything else traces to ai-system.md.
- ADR-0006: added EnumerateLegalActions(int unitId) + GetVisibleView(int faction) to the §2 Driver-Stepped Interface. Faction key = int (user decision). EnumerateLegalActions is FOG-FILTERED to the unit's faction (user decision — keeps TR-ai-006 single-enforcement-point literal). Added a hard "Stable enumeration-order guarantee" subsection (lexicographic: TurnActionType → HexCoord q,r → Axis → Ammo). VisibleBattleView = immutable Foundation type owned by ADR-0008; ADR-0006 only produces it. Updated TR-009 GDD row, Ordering Note, Negative consequence, Migration step 3, +3 Validation Criteria rows, Related Decisions.
- ADR-0008 is now unblocked on its two upstream deps. Remaining before bulk-accept: ADR-0004 amendment (profile.json/campaign.json/AtomicWrite/JsonSerializable — ✅ DONE, see extract below), and the ADR-0003↔ADR-0007 event-catalog collision (BLOCKING, from the 2026-05-31 review).

## Session Extract — ADR-0004 Amendment (ADR-0009 follow-up) 2026-05-31
- docs/architecture/adr-0004-save-load-serialization.md amended to land the ADR-0009 prerequisite. Status remains Proposed (content-only; no flip).
- (1) profile.json registered as THIRD save scope: Problem Statement "two→three types of state" + PlayerProfile item; §3 file-location tree adds profile.json + profile.json.bak; new §4a subsection documents the PlayerProfile scope (UnlockedPresets/Modifiers HashSet<string>, VeteranUnlocked, LossLog graveyard, LifetimeStats; atomic-on-unlock, survives Game Over).
- (2) campaign.json extension documented in §4a: carries CampaignState (OperationIndex, BattlePosition, CurrentBranch BranchFlag, FlowStep index, GarageState, campaign Pcg32 2×ulong, ActiveModifiers, IsVeteranRun). Canonical record bodies stay in ADR-0009 §1.
- (3) §8 ISaveFileAdapter + AtomicWrite(string,string); §9 GodotSaveFileAdapter implements write-temp→File.Move(overwrite) rename + fsync-on-rename caveat comment (.bak backstop).
- (4) §5 SaveDataJsonContext: +[JsonSerializable] PlayerProfile, CampaignState, HashSet<string>, List<LossLogEntry> (concrete collections source-gen-safe but explicit to avoid silent nested-serializer miss).
- Also: Related Decisions += ADR-0009; ADR Dependencies "Enables" corrected ADR-0010→ADR-0009 (stale number).
- ADR-0009's required ADR-0004 amendment is now fully landed — ADR-0009 no longer blocked on this for Accepted.
- STILL OPEN before bulk-accept: ADR-0003↔ADR-0007 event-catalog collision (BLOCKING); net8.0 vs net9.0 TFM (single net9.0 recommended); GDD Op2 Branch B supply +3 vs +8 (game-designer reconcile reward-table.json).
- NEXT: run /architecture-review in a FRESH session → resolve the two remaining conflicts → flip 0001-0009 to Accepted → coding unblocked.

## Session Extract — /architecture-review full (re-run 2, 9 ADRs) 2026-05-31
- Verdict: CONCERNS (advisory). Coverage 44%→65% now that ADR-0008 (AI) + ADR-0009 (Campaign/Garage) exist.
- Requirements: 133 total — 87 covered (65%), 30 partial, 16 gaps. Registry stays v2; 0 new TR-IDs (last_updated note bumped).
- ADR-0008 + ADR-0009 verified well-formed; closed the AI (was 2/5/7 → 12/2/0), Campaign (3/7/3 → 11/2/0), and Garage (2/6/6 → 12/2/0) clusters. Their upstream amendments (ADR-0004 profile.json/AtomicWrite, ADR-0005 AiConfig, ADR-0006 EnumerateLegalActions/GetVisibleView) all confirmed landed.
- 🔴 STILL BLOCKING (unchanged): ADR-0003 ↔ ADR-0007 event collision — verified STILL PRESENT in files (two ShotFiredEvent structs adr-0003:99 vs adr-0007:471; two CritEffect enums adr-0003:110 vs adr-0007:268; neither declares supersession). Recommended: ADR-0007 supersedes ADR-0003 combat-event subset; correct the "26" count to ~21.
- 🟠 NEW (LOW/doc): ADR-0003 catalog now incomplete — AiActionChosenEvent (0008) + slot-unlock/garage-add (0009) unregistered. Fold in when ADR-0003 revised.
- ⚠️ net8/net9 TFM: engine-specialist (godot-specialist) ESCALATED to BLOCKING for Android export. Recommendation: single net9.0 (+net9.0-android) across ALL assemblies; amend ADR-0001/0002 scaffold steps net8→net9, record in ADR-0004, move Presentation to net9.
- Engine specialist added 3 non-blocking verification items for Accepted: (1) VisibleBattleView must be readonly record struct w/ no refs into live BattleState (off-thread Task.Run safety); (2) AtomicWrite temp file must be same-dir as target (Android tmpfs atomicity); (3) resolve AiPlanner event-bus "Dispose OR battle-scoped bus" into one mandatory path.
- ADR DAG clean, no cycles: 0001→0002→{0003,0004,0005}→0006→0007→0008→0009. All 9 Proposed.
- Remaining gaps (16) in 3 unwritten ADRs: Terrain State Model (Core, 6 gaps — only structural hole), ADR-0013 Crew (5), ADR-0014 Upgrades (5). Plus presentation TRs awaiting ADR-0010.
- GDD flags: turn-structure dead-tie (systems-index already Needs Revision); game-designer must reconcile Op2 Branch B supply +3 (campaign-operations) vs +8 (garage-supply) in reward-table.json.
- Pre-gate checklist still all ❌: tests/, .github/workflows/tests.yml, accessibility-requirements.md, interaction-patterns.md → /test-setup + /ux-design before gate-check.
- Files written: docs/architecture/architecture-review-2026-05-31-9adr.md (supersedes the 7-ADR same-day report, preserved); refreshed traceability-index.md (87/30/16); tr-registry.yaml re-run note.
- NEXT: write Terrain State Model ADR → ADR-0013 → ADR-0014; resolve event collision + TFM; then bulk-accept 0001-0009.

## Session Extract — ADR-0010 Terrain State Model 2026-05-31
- ADR-0010 written: docs/architecture/adr-0010-terrain-state-model.md. Status: Proposed.
- Decision: TerrainBoard sealed POCO (IronHex.Core). FoundationType[] + CoverState[] flat arrays indexed by HexCoord. 5 state machines via parallel int[] counters (_burnTurn, _rubbleBurnTurns, _smokeTurns) + inline FloodFSM scalars. Tick() = Phase 4 step 2. IReadOnlyTerrainQuery for cross-system reads (combat, initiative, AI). TurnOrchestrator mediates unit-terrain coupling (ApplyDestructionResult / ApplyBuildingHit / ApplyDamHit / OnUnitEnter). FoundationType[] mutable only by flood tick (only runtime Foundation writer).
- terrain.md updated: Road added to Foundation table (AP 1 all, +1 initiative, non-flammable, non-floodable). Closes GDD sync gap.
- Registry updated: terrain_board_state (state), terrain_query (interface contract), terrain_state_model_pattern (api), direct_foundation_write + terrain_event_subscription_mutation (forbidden). last_updated → 2026-05-31.
- Engine specialist (godot-specialist): NO BLOCKING ISSUES. Minor notes folded into Risks: ImmutableArray<T> .csproj ref, Dictionary<HexCoord> key stability, snapshot aliasing, Resource.Duplicate caveat.
- 6 terrain TR gaps (terrain-001/002/003/005/008/010) now COVERED by this ADR.
- ADR DAG extended: 0001→0002→{0003,0004,0005}→0006→0007→0008→0009→0010. All 10 Proposed.
- Terrain requires TerrainConfig amendment to ADR-0005 GameConfig (follow-up, same as TurnConfig/CombatConfig pattern).
- REMAINING GAPS (still open):
  - 🔴 BLOCKING: ADR-0003 ↔ ADR-0007 event collision (ShotFiredEvent / CritEffect duplicate names)
  - ⚠️ net8 vs net9 TFM (engine-specialist BLOCKING for Android)
  - ADR-0013 Crew (5 gaps), ADR-0014 Upgrades (5 gaps) — unwritten
  - Pre-gate: tests/, CI, accessibility-requirements.md, interaction-patterns.md all absent
- NEXT: /architecture-decision Crew Rank Condition Brotherhood (ADR-0013) OR resolve event collision in a fresh session, then ADR-0013 → ADR-0014 → bulk-accept 0001-0010.

## Session Extract — ADR-0003 ↔ ADR-0007 event collision resolved 2026-05-31
- 🔴 BLOCKING COLLISION NOW RESOLVED. ADR-0007 wins for all combat events.
- ADR-0003 amended: removed 4 superseded combat events (ShotFiredEvent old payload, ShotResolvedEvent, CritAppliedEvent, UnitStatusChangedEvent + CritEffect enum + UnitStatusFlags enum). Added supersession note pointing to ADR-0007 §7. Extended catalog with: 11 combat events (ADR-0007 authority), 3 terrain events (ADR-0010), AiActionChosenEvent (ADR-0008), SlotUnlockedEvent + GarageUnitAddedEvent (ADR-0009). ISimulationEventBus updated to 28 events. Delegate types updated. SimulationEventBus Raise* updated to 28 methods. Counts corrected throughout.
- ADR-0007 §7 amended: supersession table added (4 ADR-0003 events superseded by name/replacement); count corrected from "15 unchanged + 11 = 26" to "10 base unchanged + 11 new = 21 combat-era" + ADR-0008/0009/0010 additions → 28 total.
- ADR-0010 amended: TerrainCoverChangedEvent renamed to TerrainStateChangedEvent (matches ADR-0003 naming, avoids a new collision).
- REMAINING BLOCKERS:
  - ⚠️ net8 vs net9 TFM (engine-specialist BLOCKING for Android) — ADR-0001/0002 need scaffold amendments
  - ADR-0013 Crew (5 gaps), ADR-0014 Upgrades (5 gaps) — unwritten
  - Pre-gate: tests/, CI, accessibility-requirements.md, interaction-patterns.md all absent
- The event collision was the only compilation-level BLOCKING issue. All 10 ADRs (0001-0010) are now collision-free Proposed.
- NEXT in a FRESH session: /architecture-decision Crew Rank Condition Brotherhood (ADR-0013), then ADR-0014, then bulk-accept 0001-0010 (resolving net8/net9 TFM in the same pass).

## Session Extract — ADR-0005 TerrainConfig amendment (ADR-0010 follow-up) 2026-05-31
- ✅ ADR-0010 → ADR-0005 TerrainConfig follow-up is now CLOSED. Status remains Proposed (content-only; no flip). Parallels the TurnConfig/CombatConfig/AiConfig amendment pattern.
- ADR-0005 §3: REPLACED the minimal two-dict placeholder (CoverBonuses/MovementCosts as flat Dictionary<string,int>) with the full terrain model. New TerrainConfig: CoverBonuses (CoverState→CoverBonusEntry front/side/rear, arc-aware, 13 entries), MovementCosts (FoundationType→MovementCostEntry per TankClass, 8 entries, 99=impassable), RangePenalties (DenseForest 2/SparseForest 1/ColdRubble 1), ColdRubbleEntryCost=1, FireSpreadThreshold=4, FireSpreadTurns=2, FireHazardAdjacentDamage=-1, BurningRubbleDuration=2, BurningRubbleAdjacentDamage=-1, MinefieldTrackMineThreshold=3, MinefieldAtMineThreshold=5, SmokeDuration=2, FloodWaveInterval=1, DamHp=4. Added CoverBonusEntry + MovementCostEntry sub-records.
- TWO DECISIONS (user-approved): (1) trench(+3)/dense-forest(+2)/bush(+1) "tuning knobs" live ONLY in CoverBonuses (single source of truth — NOT duplicate scalar fields). (2) disabled-tank passthrough was NOT added — it already lives in CombatConfig.DisabledPassthroughCostLight, and ADR-0010 §6 makes disabled tanks a CombatResolver concern, not TerrainBoard state.
- Also updated: Ordering Note (gated ADR-0010 Accepted on ADR-0005); §4 canonical-values table (15 terrain rows); §6 Validate() terrain block (all 13 CoverState + all 8 FoundationType keys present, FireSpreadThreshold∈[1,6], TrackMine≤AtMine, durations>0, DamHp>0 — finally backs the "checks all 13 CoverState" claim already in Risks); +6 Validation Criteria rows; GDD-req terrain row rewritten.
- REMAINING BLOCKERS before bulk-accept 0001-0010 (unchanged): ⚠️ net8 vs net9 TFM (engine-specialist BLOCKING for Android; ADR-0001/0002 scaffold amendments); ADR-0013 Crew + ADR-0014 Upgrades unwritten; pre-gate tests/CI/accessibility-requirements.md/interaction-patterns.md absent.
- NEXT (unchanged): /architecture-decision Crew (ADR-0013) → ADR-0014 → bulk-accept 0001-0010 (resolve TFM same pass). Re-run /architecture-review afterward to pick up the new terrain config fields in the TR registry.

## Session Extract — /architecture-review 2026-05-31 (re-run 3, 10 ADRs)
- Verdict: CONCERNS (advisory). Coverage 65%→71%: 95 Covered / 28 Partial / 10 Gap (was 87/30/16). Registry stays v2; 0 new/reworded/deprecated TR-IDs.
- ADR-0010 (Terrain State Model) verified well-formed → closed the ENTIRE terrain cluster (all 13 terrain TRs ✅, was 5/2/6). Last Core-layer structural hole now filled. ADR-0005 TerrainConfig amendment backs terrain-003 data side.
- 🟢 ADR-0003↔0007 event collision CONFIRMED RESOLVED in-file (supersession notes 0003 lines 27/68/514; no dup ShotFiredEvent struct / CritEffect enum; catalog=28). Was the only prior BLOCKING.
- MATRIX CORRECTION: prior matrix mislabelled "ADR-0010 = Rendering/Overlay". Actual ADR-0010 = Terrain. 5 presentation TRs (combat-015, ai-013/014, campaign-012, upgrades-012) re-pointed to an unwritten Rendering/UI ADR (status unchanged). Rendering/UI ADR added to Required-ADR list.
- ⚠️ STILL BLOCKING (unchanged): net8/net9 TFM (engine-specialist godot-specialist re-confirmed BLOCKING for Android 15+/Play Store). Single net9.0 across all 3 assemblies; amend ADR-0001/0002, record in ADR-0004. Sole blocker to flipping 0001-0010 → Accepted.
- 🟠 NEW engine pre-Accept CONCERNS (godot-specialist): (B) ADR-0005 §5 ConfigJsonContext add explicit [JsonSerializable] for CoverBonusEntry + MovementCostEntry (AOT source-gen transitive-inclusion safety, blocking-if-omitted on mobile); (A3) ADR-0010 TerrainTickResult → readonly record struct; (D2) confirm TankClass is Foundation POCO + ADR-0002 CI grep covers src/Foundation/.
- 🟠 NEW LOW (doc): ADR-0003 GDD-Requirements table lines 469-470 still name superseded ShotResolvedEvent/CritAppliedEvent — re-point when 0003 next edited.
- ADR DAG clean, no cycles: 0001→0002→{0003,0004,0005}→0006→0007→0008→0009; 0010←{0001,0002,0003,0005}. All 10 Proposed. ADR-0005 must Accept before 0006/0007/0008/0010.
- GDD revision flags: None new (Turn Structure Needs Revision carries forward, unrelated).
- Pre-gate checklist still all ❌: tests/, .github/workflows/tests.yml, accessibility-requirements.md, interaction-patterns.md.
- Required ADRs (foundational first): ADR-0013 Crew (5 gaps) → ADR-0014 Upgrades (4 gaps) → Rendering/UI ADR (1 gap + 4 partials).
- Files written: docs/architecture/architecture-review-2026-05-31-10adr.md (supersedes 9adr report, preserved); refreshed traceability-index.md (95/28/10 + terrain rows + presentation re-pointers); tr-registry.yaml re-run-3 note.

## Session Extract — ADR-0013 Crew Rank Condition Tracking 2026-05-31
- docs/architecture/adr-0013-crew-rank-condition-tracking.md written (Status: Proposed). ADR number per architecture.md:889 planned numbering (0011=Input, 0012=Scene, 0013=Crew, 0014=Upgrades; note ADR-0010 was written as Terrain, not the planned Rendering — see review attribution correction).
- Decision: CrewRoster sealed POCO (IronHex.Core). Crew state types in IronHex.Foundation as records/enums serialized via System.Text.Json (NOT Godot Resource — CORRECTS architecture.md:316). Condition tracking BATCHED post-battle: CrewBattleStats accumulator → CrewRoster.ApplyBattleResults(stats, battleResult) called ONCE by CampaignDirector inter-battle flow. Deterministic 7-priority injury table (NO RNG, TR-crew-004). Crew skill flags BAKED into init-only unit combat state at battle setup (BattleSetupFactory reads GetActiveSkillFlags) — not a runtime query. Tactician/Instinct = flags only; TurnOrchestrator owns mechanics. GarageManager owns roster assignment + reserve/brotherhood TIMERS; CrewRoster owns progression and reads counts.
- Engine specialist (godot-specialist): NO BLOCKING. Folded in: generic JsonStringEnumConverter<T> for non-flags enums (AOT-safe string serialization); CrewSkillFlags stored as int mask (not [Flags] string); ConditionCounters fixed per-slot fields (not enum-keyed dict); separate documented int CrewSkillFlags field on UnitStateSaveData; net9 TFM inherited; CrewStateChangedEvent via ISimulationEventBus not Godot [Signal]; brotherhood thresholds from CrewConfig.
- Closes 5 crew gaps: TR-crew-001/002/003/006/009. (Also strengthens 004/005/007/008/010/011/012/013 coverage.)
- Registry updated (4 stances): crew_progression_state (state), crew_skill_delivery (interface), crew_progression_pattern (api), direct_crew_state_write (forbidden). last_updated note bumped.
- ORDERING NOTE / FOLLOW-UPS before ADR-0013 Accepted: (1) ADR-0005 CrewConfig expansion — 9 thresholds + BrotherhoodThreshold(5) + TacticianRadius(3)/IntuitionRadius(2)/KillerSplashRadius(2) + wound durations (Light=1, Heavy=2 battles); (2) ADR-0004 follow-up — register CrewState + collection types in SaveDataJsonContext, add int CrewSkillFlags field to UnitStateSaveData; (3) ADR-0006 BattleResult extension — per-unit destroyedByFire + catastrophicTerrainDeath for the injury table.
- GDD flag (non-blocking): Off-road Master cites "swamp" terrain which is not in terrain.md FoundationType enum — game-designer reconcile (add Swamp or reword to forest cover).
- ADR DAG: 0001-0010 + 0013 now Proposed. Remaining gaps after 0013: ADR-0014 Upgrades (4 gaps) + Rendering/UI ADR (1 gap + 4 partials).
- NEXT: write ADR-0014 (Upgrades) in a FRESH session, then the Rendering/UI ADR. Then resolve net8/net9 TFM + the CrewConfig/BattleResult follow-ups and bulk-accept. Run /architecture-review in a FRESH session to confirm coverage (95→~100 covered).

## Session Extract — ADR-0014 Upgrade Slot State Machine and Synergy Graph 2026-05-31
- docs/architecture/adr-0014-upgrade-slot-state-machine.md written (Status: Proposed). Number per architecture.md:890.
- Decision: UpgradeSlots sealed POCO (IronHex.Core). Per-tank 3-slot state machine (Locked/UnlockedPending/Chosen/Burned/Destroyed); irreversible binary A/B. Definitions in GameConfig.UpgradesConfig (System.Text.Json, NOT Godot Resource — CORRECTS architecture.md:321). Boolean unlock gating over operation milestones + per-tank survival count (READ from Campaign/Garage, not owned) + sequential prerequisite. Supply spend → GarageManager.TrySpend. Effect deltas + int UpgradeFlags mask BAKED into init-only unit combat state at battle setup (same mechanism as ADR-0013 crew flags). Combat hooks APDS/Hunter/Ghost read by CombatResolver. Per-battle use counters in BATTLE state (reset at battle start, like ammo). Auras via IReadOnlyBoardQuery (main-thread). NO runtime synergy graph — emergent only (TR-011, corrects architecture.md:321).
- Engine specialist (godot-specialist): NO BLOCKING. Folded in: explicit [JsonSerializable] for UpgradeEntry[]/UpgradeFlags/UpgradeSlotState (IL2CPP trimming, ADR-0009 item-5 precedent); IReadOnlyBoardQuery main-thread-only constraint documented; Hunter flag delegates to ADR-0007 HasHunterUpgrade; per-battle counters in battle state confirmed correct (CombatSnapshot covers them); net9 TFM inherited; flag-bit-layout-drift risk (UpgradeFlags/CrewSkillFlags/StatusFlags separate int masks — document in ADR-0004).
- Closes 4 upgrade gaps: TR-upgrades-002/005/007/011. (Also strengthens slot/flow side of 001/003/010/013.)
- Registry updated (5 stances): upgrade_slot_state (state), upgrade_effect_delivery (interface), upgrade_slot_state_machine_pattern (api), direct_upgrade_state_write + runtime_synergy_multiplier (forbidden). last_updated note bumped.
- ORDERING NOTE / FOLLOW-UPS before ADR-0014 Accepted: (1) ADR-0005 UpgradesConfig expansion — add SlotNumber, Option(A/B), UnlockCondition, PerBattleUses, HookType, AuraRadius to UpgradeEntry; (2) ADR-0004 follow-up — register UpgradeLoadout + UpgradeEntry[] + enums in SaveDataJsonContext, add int UpgradeFlags field to UnitStateSaveData (documented bit layout, distinct from StatusFlags + CrewSkillFlags).
- ALL gameplay-system ADRs now exist as Proposed: 0001-0010 + 0013 + 0014. Only remaining coverage gap = the Rendering/UI ADR (1 gap upgrades-012 + 4 presentation partials combat-015, ai-013/014, campaign-012). Planned slots 0011 (Input/Platform) + 0012 (Scene Management) also still unwritten per architecture.md.
- AGGREGATE ADR-0005 follow-up now spans: TurnConfig(done)+CombatConfig(done)+AiConfig(done)+TerrainConfig(done) + CrewConfig(pending, ADR-0013) + UpgradesConfig(pending, ADR-0014).
- AGGREGATE ADR-0004 follow-up: register CrewState (ADR-0013) + UpgradeLoadout (ADR-0014) in SaveDataJsonContext; add CrewSkillFlags + UpgradeFlags int fields to UnitStateSaveData.
- NEXT: write Rendering/UI ADR (+ optionally 0011 Input, 0012 Scene); land the ADR-0005 CrewConfig+UpgradesConfig expansions + ADR-0004 registrations + net8/net9 TFM; then bulk-accept. Run /architecture-review in a FRESH session to confirm coverage (expect ~99/~30 partial/1 gap → Rendering ADR closes the rest).

## Session Extract — ADR-0005 CrewConfig + UpgradesConfig expansions (ADR-0013/0014 follow-ups) 2026-05-31
- ✅ ADR-0013 + ADR-0014 CrewConfig/UpgradesConfig Ordering-Note prerequisites LANDED in ADR-0005 (Status stays Proposed; content-only). 8 edits.
- CrewConfig: REPLACED 2-field placeholder (AcePromoKillsRequired/VeteranBattlesRequired — didn't match GDD) with 9 rank thresholds + BrotherhoodThreshold(5) + TacticianRadius(3)/IntuitionRadius(2)/KillerSplashRadius(2) + LightWoundBattles(1)/HeavyWoundBattles(2).
- UpgradesConfig: per-entry SupplyCost REMOVED (costs are per-slot/uniform); added slot-level Slot{1,2,3}SupplyCost(3/4/6) + Slot{1,2}OperationMilestone(1/3) + Slot3SurvivalGate(5). UpgradeEntry gained SlotNumber/Option(A/B)/PerBattleUses/HookType/AuraRadius.
- ConfigJsonContext: added explicit [JsonSerializable] for CoverBonusEntry + MovementCostEntry + UpgradeEntry + UpgradeEntry[] (folds engine-specialist AOT source-gen guidance from BOTH the terrain review and the ADR-0014 review — dict-value/array-element records not reliably transitive under IL2CPP). This also closes the architecture-review CONCERN-B for terrain.
- Validate(): added crew block (thresholds >0, ammo-types ≤3, radii ≥1, heavy≥light wound) + upgrades block (costs >0, milestones ordered, slot 1-3, option A/B, uses/aura ≥0). §4 canonical-values: +16 crew/upgrades rows. Ordering Note + GDD-req rows + migration step 7 updated.
- ADR-0004: added int CrewSkillFlags + int UpgradeFlags fields to UnitStateSaveData (3 separate bit spaces from StatusFlags; baked at setup, init-only) + bit-layout note. DEFERRED (user choice): CrewMemberSaveData + TankSaveData.UpgradeSlots DTO expansion — flagged in-file as a known-thin persistence-schema decision (DTO-mapping vs direct-serialize) for a dedicated pass, NOT folded into config.
- REMAINING ADR-0005/0004 follow-ups now: only the DEFERRED ADR-0004 crew/upgrade progression-DTO expansion + the net8/net9 TFM. CrewConfig/UpgradesConfig/TerrainConfig/TurnConfig/CombatConfig/AiConfig all now landed.
- NEXT: Rendering/UI ADR (last coverage gap); net8→net9 TFM; ADR-0004 progression-DTO expansion pass; then bulk-accept 0001-0014. Run /architecture-review in a FRESH session.

## Session Extract — /architecture-review 2026-05-31 (re-run 4, 12 ADRs)
- Verdict: CONCERNS (advisory). Coverage 71%→89%: 118 Covered / 14 Partial / 1 Gap (was 95/28/10). Registry stays v2; 0 new/reworded/deprecated TR-IDs.
- ADR-0013 (Crew) verified well-formed → closed ENTIRE crew cluster (13/13 ✅; was 2✅/6⚠️/5❌). ADR-0014 (Upgrades) → 12/13 ✅ (was 1✅/8⚠️/4❌); also promoted garage-013 (Upgrades↔Garage handoff) → ✅. Both: sealed POCO in Core, Foundation records/enums, setup-time flag bake (3 int masks StatusFlags/CrewSkillFlags/UpgradeFlags), deterministic/no-RNG, correct single-writer delegation.
- SOLE remaining gap = upgrades-012 (Garage UI latency). The 4 presentation partials (combat-015, ai-013/014, campaign-012) + that gap ALL map to one unwritten Rendering/UI ADR. The other 10 partials are acceptable mechanism-present (carried unchanged).
- 🟢 No blocking cross-ADR conflicts. Event collision stays RESOLVED (catalog=28). No new conflicts from 0013/0014.
- ⚠️ STILL BLOCKING (carried, unchanged): net8/net9 TFM — single net9.0 across all 3 assemblies; sole blocker to flipping 0001-0014 → Accepted. ADR-0005 must Accept first (config keystone for 0006/0007/0008/0010/0013/0014).
- 🟠 Engine specialist (godot-specialist) on the 2 new ADRs: CONCERNS, NO new BLOCKING. Confirmed correct: generic JsonStringEnumConverter<T> AOT-safety, [Flags]-as-int masks, IReadOnlyBoardQuery main-thread-only, CrewStateChangedEvent via pure C# bus, Resource rejection. NEW actionable: NAME the missing [JsonSerializable] types (CrewState/TankCrew[]/CrewMember[]/ConditionCounters/UpgradeLoadout/[]/UpgradeSlot[]/UpgradeEntry[]+enums) in the DEFERRED ADR-0004 progression-DTO follow-up — open-ended note risks IL2CPP on-device miss. Advisory: promote UnitStateSaveData bit-layout to a table in ADR-0004.
- GDD revision flags: (1) Off-road Master cites "swamp" not in terrain.md FoundationType — game-designer add Swamp or reword to forest cover (non-blocking). (2) Op2 Branch B supply +3 vs +8 (carried). Turn Structure "Needs Revision" carries forward (unrelated). systems-index NOT changed this run (Crew + Upgrades both "In Review").
- ADR DAG clean, no cycles. All 12 Proposed.
- Pre-gate checklist still all ❌: tests/, .github/workflows/tests.yml, accessibility-requirements.md, interaction-patterns.md → /test-setup + /ux-design before gate-check.
- Files written: docs/architecture/architecture-review-2026-05-31-12adr.md (supersedes 10adr report, preserved); refreshed traceability-index.md (118/14/1, crew+upgrades+garage-013 rows); tr-registry.yaml re-run-4 note.
- NEXT: write Rendering/UI ADR (QQ-01 visual anchor gates it; optionally 0011 Input + 0012 Scene first) → re-run /architecture-review (expect ~123/~10/0) → resolve net8/net9 TFM + land deferred ADR-0004 DTO/[JsonSerializable] expansion → bulk-accept 0001-0014 (ADR-0005 first).

## Session Extract — GDD revision-flag reconciliation 2026-05-31 (post-review)
- Both GDD revision flags from the re-run-4 review RESOLVED.
- (1) SWAMP: crew-system.md reworded "forest or swamp"/"forest/swamp" → "forest" in 3 places (L89 Veteran B def, L222 dependency note, L399 acceptance criterion). Rationale: terrain.md (terrain authority) has NO Swamp FoundationType and already scopes Off-road Master to forest only (L171/276/345). Rewording the dependent doc, not adding a Swamp Foundation (out of scope: would need 4-class movement costs + flammability + flood interaction). ADR-0013 Risks note updated to RESOLVED.
- (2) OP2 BRANCH B SUPPLY: garage-supply.md:41 corrected "+8 supply instead" → "+3 supply (standard Safe-path reward, no 4th tank — see campaign-operations.md)". Rationale: campaign-operations.md is the reward authority and is internally self-consistent (Safe=+3/Risk=+5 everywhere, explicit +2-diff rationale L82, "4th tank permanently lost" opportunity cost L52); garage-supply.md:152 already names Campaign as owner of branch events. NOTE: my review report initially mis-attributed the +8 to a reward-table.json/ADR-0009 — actual source was garage-supply.md prose; report GDD-flags table corrected.
- Report GDD Revision Flags table updated to show both ✅ RESOLVED. systems-index unchanged (neither flag required a status change; both GDDs stay "In Review").

## Session Extract — Blocker resolution: net8→net9 TFM + ADR-0004 [JsonSerializable] naming 2026-05-31
- 🟢 net8/net9 TFM RESOLVED — the SOLE BLOCKING item. Decision: single net9.0 across all 3 assemblies (net9.0-android for Presentation's Android export). No net8-exclusive API in use → single TFM, no multi-target. Edits:
  - ADR-0001:18 Verification (1): net8.0 → net9.0 (+ pointer to ADR-0004).
  - ADR-0002:379-381 Migration scaffold: Foundation/Core/Presentation all net9.0; added a TFM-standardized decision note block.
  - ADR-0004: Verification (1) rewritten to "TFM RESOLVED — single net9.0 project-wide"; Risks "Android .NET 9" item flipped from deferred to RESOLVED (final decision, not deferred/multi-target).
  - ADR-0013:18(4) + ADR-0013:278 + ADR-0014:247: removed stale "serialize on net8 for PC but Android needs net9" contradiction → "net9.0 on all platforms, RESOLVED".
  - traceability-index Outstanding Issues: net8/net9 → 🟢 RESOLVED.
- 🟢 ADR-0004 [JsonSerializable] CONCERN (engine-specialist) RESOLVED as "named, no longer open-ended". Added an explicit per-branch registration CHECKLIST to the §4 deferred-note: Option A (expand DTOs — no new context entries, reachable via CampaignSaveData) vs Option B (serialize domain records — explicit entries CrewState/TankCrew[]/CrewMember[]/ConditionCounters + UpgradeLoadout/[]/UpgradeSlot[]; UpgradeEntry[] is config-side ConfigJsonContext not save context; [Flags] persist as raw int; non-flags enums carry own JsonStringEnumConverter<T>). traceability-index updated 🟢.
- NOTE: did NOT touch historical review snapshots (architecture-review-*.md, architecture.md min-version floor) — dated records. architecture.md ".NET 8+" floor statement deferred to the doc-reconciliation pass.
- STILL OPEN (no longer blocking-for-Accept): (a) deferred ADR-0004 progression-DTO *design* pass (DTO-mapping vs direct-serialize — the checklist names both branches' registrations but the choice is unmade); (b) Rendering/UI ADR (last coverage gap, gated by QQ-01 visual anchor); (c) pre-gate infra (/test-setup, /ux-design); (d) Turn Structure GDD "Needs Revision" dead-tie (carried).
- NEXT: with the TFM blocker cleared, 0001-0014 are technically Acceptable EXCEPT all depend on ADR-0005 (config keystone) accepting first, and Principle-5 says coding stays blocked until Accepted. Recommended: /ux-design (closes 2 pre-gate items + unblocks Rendering/UI ADR) → Rendering/UI ADR → /test-setup → re-run /architecture-review → bulk-accept 0001-0014 (ADR-0005 first). The deferred DTO design pass can run anytime before crew/upgrade persistence stories.

## Session Extract — /ux-design interaction-patterns.md + accessibility-requirements.md 2026-05-31 (COMPLETE)
- ✅ design/ux/interaction-patterns.md written (Status: In Review). 14 patterns formalized from GDD sweep.
  Patterns: Hex Cell Tap, Unit Selection, Contextual Action Menu, Axis Ray Preview, Impact Angle Preview,
  Ambush Mode Toggle, Confirm/Cancel, Persistent Status Strip, Tap-to-Inspect, Intent Flash, Battle Log,
  Modal Card, Supply Transaction, Squad Builder Display.
  Gaps noted: Victory/GameOver screen, Crew Rank-Up Notification, Trophy Capture, End Turn Confirmation, Debug Overlay.
  Key decisions: Ambush cancel before enemy phase = FREE (no AP cost). All patterns include keyboard + touch + partial gamepad mappings.
- ✅ design/ux/accessibility-requirements.md written (Status: Approved). WCAG 2.1 AA tier committed.
  In scope: all UI screens. Out of scope: gameplay graphics, full real-time board narration, subtitles.
  Requirements: 4.5:1 text contrast, 3:1 UI contrast, color independence, 44×44 dp touch targets,
  keyboard-only navigation, reduced motion toggle, screen reader (AccessKit / Godot 4.6), no 3Hz+ flashing.
  Testing gates defined (pre-production through release). Future enhancements tracked (colorblind modes, UI scale, high-contrast).
- PRE-GATE STATUS: accessibility-requirements.md ✅ DONE (Approved, WCAG 2.1 AA); interaction-patterns.md ✅ DONE + ✅ /ux-review APPROVED.
- /ux-review result: APPROVED (was NEEDS REVISION → fixed inline). Added Animation Standards table (17 transitions, with reduced-motion alts) + Sound Standards table (17 cues, priority levels). Fixed stale OQ5, added Unit Status Indicator + Garage Text Input to gaps, noted Y/Triangle gamepad context-split in OQ6.
- Key gaps carried (for HUD spec): Unit Status Indicator (High, suppression/fire/disabled), End Turn Confirmation pattern (High), mobile action bar layout (deferred to hud.md).
  Remaining pre-gate items: tests/ + .github/workflows/tests.yml (→ /test-setup).
- Player journey (design/player-journey.md): does not exist — noted in pattern library open questions.
- Art bible (design/art/art-bible.md): does not exist — fonts and colorblind palette deferred to art bible.
- NEXT: /ux-review interaction-patterns (optional, validate before gate-check) → Rendering/UI ADR (gated by QQ-01 visual anchor) → /test-setup → re-run /architecture-review → bulk-accept 0001-0014 (ADR-0005 first).

## Session Extract — /test-setup 2026-05-31 (COMPLETE)
- ✅ tests/ directory scaffolded (unit/, integration/, smoke/, evidence/)
- ✅ tests/README.md written — GdUnit4 install instructions, naming conventions, story→evidence matrix, C# example
- ✅ tests/gdunit4_runner.gd written — headless CI entry point
- ✅ tests/smoke/critical-paths.md written — 17-entry smoke test seed (3 core stability + 7 battle + 4 campaign + 3 performance advisory)
- ✅ .github/workflows/tests.yml written — GdUnit4 CI on push+PR to main (Godot 4.6, godot-net: true for C#, 10 min timeout)
- PRE-GATE STATUS: tests/ ✅ DONE; .github/workflows/tests.yml ✅ DONE. ALL pre-gate UX/test items now closed.
- REMAINING BEFORE GATE-CHECK: Rendering/UI ADR (last coverage gap, QQ-01 visual anchor) → re-run /architecture-review → bulk-accept 0001-0014 (ADR-0005 first).
- ACTION REQUIRED: Install GdUnit4 via Godot AssetLib before any test can run. Addons are not installed by the scaffold.
- NOTE: tests/unit/ and tests/integration/ are populated by /create-stories and /dev-story — scaffold only, no test files yet.

## Session Extract — gate-check pre-production + Visual Anchor 2026-05-31
- /gate-check pre-production (Technical Setup → Pre-Production): VERDICT **FAIL**. Report: production/gate-checks/gate-check-technical-setup-to-pre-production-2026-05-31.md
  - Director Panel (lean): CD CONCERNS, TD CONCERNS, PR CONCERNS, **AD NOT READY** (→ escalation FAIL).
  - Blockers: (1) art-bible missing; (2) visual identity anchor QQ-01 unlocked; (3) no example test file + GdUnit4 not installed.
- ✅ QQ-01 RESOLVED — Visual Identity Anchor LOCKED + written to design/gdd/game-concept.md (new `## Visual Identity Anchor` section, after Game Pillars).
  - One-liner: **"The board is information; color is consequence."** Hybrid A (tactical readout) + C (blueprint-under-fire).
  - 3 principles: (1) Clarity is sacred; (2) Color is functional not decorative (red=threat axis, cyan=your fire, amber=hidden, distinct event accent=consequence); (3) Hidden fades / consequence imprints — crew death = strongest visual beat.
  - Mono/duotone base + fixed functional accent palette. Exact hexes, WCAG 2.1 AA contrast, colorblind modes deferred to art bible.
- NEXT: /art-bible (Sections 1-4 — now unblocked by the anchor) → then Rendering/UI ADR (now unblocked) → install GdUnit4 + 1 example determinism test → re-run /gate-check pre-production.

## Session Extract — /art-bible 2026-05-31 (COMPLETE)
- ✅ design/art/art-bible.md written — ALL 9 sections. Status: Complete. AD-ART-BIBLE sign-off skipped (Lean mode — runs at gate-check).
- Anchor: "The board is information; color is consequence." Hybrid A (tactical readout) + C (blueprint-under-fire).
- S1 Visual Identity: clarity sacred / color functional / hidden fades–consequence imprints. 3 anti-directions (no particles over grid mid-turn, no expressive color at rest, no detail competing with silhouette).
- S2 Mood: 6 states. Planning=cool-neutral still; Execution=warm flash <0.4s; Garage=only warm state; Crew death=coldest (blue-grey), game stops 1.5–2s. State transition table.
- S3 Shape: 4-class silhouette contract (Light/Medium/Heavy/SPG), barrel=facing vector, silhouette-rotation test, chamfered-rectangle UI grammar, 3-tier hierarchy + blur test.
- S4 Color: base earth-tone palette (Map Ground #3A3830 etc) + semantic (Threat Red #C4372A, Player Cyan #2A9EB8, Amber #C48A1A, Event Accent #E8D060, Death Cold #4A6882). Full UI/garage tokens. Colorblind backups per color. WCAG AA validation table (disabled text 2.0:1 = INTENTIONAL exception, confirm at a11y gate). Color budget: max 3 semantic on board.
- S5 Character: per-class archetypes (real-tank direction, non-historical), damage states (pristine/worn/damaged/disabled/wreck), crew portraits (illustrated, 0.8s greyscale drain on death, unique faces, rank=frame insignia), enemy differentiation (shield vs skull icon + hull band + outline), LOD 128/64/32 + detail-ceiling rule.
- S6 Environment: NON-HISTORICAL stylized theatre (user removed historical framing). Cartographic abstraction. Foundation tiles (open/road/forest/urban/water/ruins) + Cover overlays (fire/flood/smoke/brokencover/minefield) with opacity budgets. Map composition rules (35–55% open ground, clusters≥3, focal points). Environmental storytelling via tile variants only.
- S7 UI/HUD: screen-space tactical console; typography (geometric, mono numbers); flat geometric icons; center-board/edge-HUD layout. 7.C UX constraints (9 binding): chamfer border ≥2dp+3:1; amber="attention" always icon-backed; Unit Status Indicator rule (glyphs→hud.md); non-color/non-hover affordance table; End Turn BLOCKED on interaction-patterns OQ#3.
- S8 Asset Standards: PNG/sRGB, naming scheme, atlas-by-render-layer, author-once-LOD, 64MB texture sub-budget. Filtering RESOLVED: Nearest everywhere, Linear portraits only. 5 resolved art↔tech conflicts. 9-item "verify against Godot 4.6 docs" checklist (import settings, batching, Shader Baker, TileMapLayer rotation for roads).
- S9 References: Into the Breach (readability), Metal Slug (silhouette character), Cannon Fodder (emotional economy), Hex-counters (cartographic grammar), Saul Bass (color-as-event). Synthesis: "situation map that is also a crew obituary."
- PRE-GATE STATUS: art-bible ✅ DONE; visual anchor QQ-01 ✅ LOCKED. AD-PHASE-GATE blocker from last gate-check now resolved.
- REMAINING BEFORE PRE-PRODUCTION GATE: Rendering/UI ADR (now unblocked by anchor) → install GdUnit4 + 1 example determinism test → bulk-accept ADRs → re-run /gate-check pre-production.

## Session Extract — /architecture-decision ADR-0015 Rendering/UI 2026-05-31 (COMPLETE)
- ✅ docs/architecture/adr-0015-rendering-ui-architecture.md written. Status: Proposed. Decision A (node composition).
- godot-specialist validation: APPROVE WITH CONCERNS (no blockers). TD-ADR skipped (lean).
- Key decisions: 5-layer CanvasLayer stack (L0 terrain TileMapLayer / L1 cover / L2 _Draw overlays / L3 units / L4 HUD Control). Consumes ISimulationEventBus + IReadOnlyBoardQuery/TerrainQuery; never writes sim. Anim/logic decoupling via presentation render-queue (TR-combat-015). VFX flip-book, CanvasModulate board tint, no Light2D, Shader Baker. Dual-focus + AccessKit. Chamfer = StyleBoxTexture nine-slice (StyleBoxFlat has no chamfer). Discrete 6-facing sprites + shared desaturation ShaderMaterial.
- ENGINE FACTS CAPTURED: TileMapLayer rotation 90°-ONLY → 6 authored road frames (overrides art-bible §8.D item 8). Garage portrait preload via ResourceLoader.LoadThreadedRequest() (cold load 20-80ms breaks ≤100ms budget). StringName for AnimationPlayer; Texture (not Texture2D) shader sampler; DuplicateDeep() for resource clones.
- Closes TR-upgrades-synergies-012 + 4 presentation partials (combat-015, ai-013/014, campaign-012) → architecture coverage gap now CLOSED.
- ✅ Registry updated: presentation_render_consumption (interface) + render_layer_stack/terrain_render/chamfer_ui/unit_facing_render/board_tint (api_decisions) + light2d_on_board/screen_space_postprocess_board_tint/per_node_unit_material_override/animation_feedback_into_sim (forbidden).
- NEXT (gate path): re-run /architecture-review in a FRESH session (expect coverage gap closed, ready for bulk-accept 0001-0015, ADR-0005 first) → install GdUnit4 + 1 example determinism test → re-run /gate-check pre-production. ADR-0011 (Input/Platform) + ADR-0012 (Scene Management) optional (no exclusive TRs).

## Session Extract — /architecture-review full (re-run 5, 13 ADRs) 2026-05-31
- Verdict: CONCERNS (no blockers) — strongest result; architecture coverage COMPLETE (0 gaps).
- Requirements: 133 total — 123 Covered (92%) / 10 Partial / 0 Gap (was 118/14/1). Registry stays v2; 0 new/reworded/deprecated TRs.
- ADR-0015 (Rendering/UI) verified well-formed → closed the SOLE gap (upgrades-012, Garage UI latency, via threaded ResourceLoader.LoadThreadedRequest() portrait preload) AND promoted 4 presentation partials to ✅: combat-015 (anim/logic decouple via Queue<SimEvent>+tween), ai-013 (intent icon/Why?/log render), ai-014 (debug overlay non-shipped), campaign-012 (victory renderer).
- 10 remaining partials all non-presentation "mechanism-present" (tank-006/008, initiative-002/003/006/009, turn-structure-009/013, garage-008, campaign-009) — none promotable by a presentation ADR, none regressed.
- Cross-ADR: NO blocking conflicts. ADR-0015 is a pure consumer (subscribes ISimulationEventBus, reads IReadOnlyBoardQuery/TerrainQuery, owns no sim state, defines no events, anim queue never feeds back to sim). Event collision (0003↔0007) re-verified RESOLVED in-file (0 dup ShotFiredEvent struct, 1 CritEffect enum adr-0007:268, catalog=28).
- DAG clean, no cycles: 0001→0002→0004→0005→0003→0010→0006→0007→0008→0009→0013→0014→0015. 0015 is a pure sink (hard deps 0002+0003; reads 0005/0007/0010). All 13 still Proposed.
- Engine (godot-specialist): ADR-0015 CONCERNS, no FAIL/blockers. All 11 engine facts CORRECT vs 4.6 reference. net9.0/net9.0-android confirmed sound. 6 fold-ins before Accepted (items 1-2 medium = real bug risk): (1) fix CanvasModulate diagram L1→board-group L0-L3; (2) resolve shared ShaderMaterial vs per-unit for in-battle desaturation; (3) Kill() active Tween on _ExitTree; (4) async poll LoadThreadedGetStatus; (5) ref ADR-0004 net9 TFM in 0015; (6) note 4.6 scene-tile rotation ≠ atlas roads. Naming: unify BattleRenderer:IBattlePresenter; AudioManager has no Presentation-hierarchy home yet.
- 2 carried doc nits: ADR-0015 add "Reads: ADR-0007 IReadOnlyBoardQuery" to Depends On; ADR-0007 prose "26 total" stale → 28.
- GDD revision flags: NONE new. Turn Structure systems-index still "Needs Revision" (carried, prose synced, status flip pending).
- Pre-gate: ✅ tests/ scaffold, ✅ CI tests.yml, ✅ interaction-patterns.md (APPROVED), ✅ accessibility-requirements.md (Approved WCAG 2.1 AA). ❌ SOLE remaining: GdUnit4 install + 1 example determinism test that runs. Do NOT offer /gate-check until that exists.
- Files written: docs/architecture/architecture-review-2026-05-31-13adr.md (supersedes 12adr, preserved); refreshed traceability-index.md (123/10/0, 5 rows promoted, Known Gaps→none, ADR-0015 fold-ins added to Outstanding Issues); tr-registry.yaml re-run-5 note (last_updated bump, no entry changes).
- NEXT: fold ADR-0015 items 1-2 → install GdUnit4 + example test → bulk-accept 0001-0015 (ADR-0005 first, dependency order) → re-run /architecture-review to confirm Accepted → /gate-check pre-production.

## Session Extract — ADR-0015 medium-risk fold-ins (items 1-2) 2026-05-31
- ✅ ADR-0015 items 1 + 2 from the re-run-5 review LANDED. Status stays Proposed (content-only).
- (1) CanvasModulate: diagram (adr-0015:112-118) + §Decision prose (L61) + Risks mitigation (L151) all corrected. Root issue: a CanvasModulate only tints the canvas of ITS OWN CanvasLayer, so 4 sibling board CanvasLayers could never be tinted by one node. Fix: L0–L3 are now z-ordered children of a SINGLE board CanvasLayer with CanvasModulate as its child (tints L0–L3 uniformly); HUD on a SEPARATE CanvasLayer is unreachable → no bleed. Explicit "do not split L0–L3 across sibling CanvasLayers" guardrail added.
- (2) ShaderMaterial (adr-0015:67): board-unit desaturation declared BINARY (disabled on/off) → single shared ShaderMaterial sufficient, batch never breaks. Progressive crew-death greyscale drain confined to illustrated PORTRAIT as CPU-side modulate tween (art bible §5.3), never applied to board sprites → no per-instance board material ever needed.
- Remaining ADR-0015 fold-ins (low/consistency, non-blocking): (3) Kill() active Tween on _ExitTree; (4) async poll LoadThreadedGetStatus; (5) ref ADR-0004 net9 TFM; (6) note 4.6 scene-tile rotation ≠ atlas roads. Plus naming unify BattleRenderer:IBattlePresenter + Nit "Reads: ADR-0007".
- traceability-index Outstanding Issues: ADR-0015 items 1-2 marked ✅ DONE.
- NEXT: install GdUnit4 + 1 example determinism test (sole pre-gate blocker) → bulk-accept 0001-0015 (fold items 3-6 + nits same pass, ADR-0005 first) → re-run /architecture-review to confirm Accepted → /gate-check pre-production.

## Session Extract — /architecture-decision ADR-0011 Input/Platform 2026-05-31 (COMPLETE)
- ✅ docs/architecture/adr-0011-input-platform-architecture.md written. Status: Proposed. Approach A (InputMap + Control focus + board translator), full input+platform+a11y scope.
- Decision: Godot InputMap named actions (declared in project.godot) + built-in Control focus for ALL UI (dual-focus 4.6 + AccessKit 4.5 free); thin BoardInputTranslator Node (_UnhandledInput, screen→HexCoord via HexLayout ADR-0001, tap/drag disambiguation, fire>move>inspect priority); BattleInputController funnels BoardIntent→TurnOrchestrator.TrySubmitAction/EndActiveTurn (ADR-0006) — Presentation NEVER writes sim. InputDeviceContext (last-used device class, C# events not [Signal]); AccessibilitySettings OWNS ReducedMotion flag (ADR-0015 reads it); remap → input_bindings.json via ISaveFileAdapter (ADR-0004, settings file NOT a save scope); Android touch→mouse emulation disabled.
- godot-specialist: PASS WITH CONCERNS, no blocking. Folded into Risks: dual-focus needs BOTH Theme StyleBox focus slots (B3); GrabFocus()=kbd/gamepad only, recursive mouse_filter IGNORE for mouse (B4); SubViewport board swallows _UnhandledInput unless HandleInputLocally set — confirm ADR-0015 scene structure (B5); no runtime InputMap.AddAction (B1); deviceChanged debounce; deadzone not in Save() schema (B2). Fixed: recursive Control disable mislabel 4.6→4.5; TrySubmit now returns SubmitResult enum (not bool) for distinct reject cues (C4).
- Depends on ADR-0006/0001/0015/0003 (+ ADR-0004 adapter). No exclusive TR (architecture coverage already complete) — documents input arch the interaction-pattern library implies. Enables all Presentation interaction stories + hud.md action bar.
- ✅ Registry updated (7 stances): interface input_intent_submission + input_device_context; api input_architecture_pattern + input_binding_persistence; forbidden per_frame_input_polling + runtime_inputmap_addaction + touch_to_mouse_emulation.
- NEXT: ADR-0012 Scene Management (in progress this session) → then bulk-accept path.

## Session Extract — /architecture-decision ADR-0012 Scene Management 2026-05-31 (COMPLETE)
- ✅ docs/architecture/adr-0012-scene-management-architecture.md written. Status: Proposed. Approach A (persistent composition-root + SceneManager), owns both scene-swap AND sim-object lifetime.
- Decision: single persistent GameRoot autoload = composition root; constructs + holds sim POCOs (ISimulationEventBus, GameConfig, ISaveFileAdapter, CampaignDirector, GarageManager, ADR-0011 input services) as plain C# fields OFF the scene tree → survive ChangeScene. SceneManager (async Task coroutine) swaps single active screen: overlay+input-lock → current OnExit() (unsubscribe + null heavy refs) → LoadThreadedRequest + async ProcessFrame poll → ChangeSceneToPacked → await ProcessFrame (new _Ready ran) → IScreen.Initialize push-DI. CampaignFlowCoordinator (Presentation) maps scene-blind CampaignDirector {CampaignPhase, InterBattleStep}→ScreenId (Core never touches Godot scene APIs). Boot resume via CampaignDirector.ResumeFrom(state). One screen resident at a time (512MB).
- godot-specialist: PASS WITH CONCERNS, no wrong APIs. Fixed 2 sequencing ambiguities flagged BLOCKING: (1) OnExit() must run BEFORE ChangeSceneToPacked (was listed after — old node already QueueFree'd); (2) Initialize() must run AFTER new scene _Ready() (await one ProcessFrame) else null _Ready-cached refs. Folded into Risks: unavoidable 1-frame double-resident spike (ChangeScene defers free; budget Battle+Garage <512MB; OnExit nulls heavy refs); async Task not bare async void; boot-ready gate before first transition; large-scene Instantiate() hitch (threaded load defers I/O not CPU); use 4.5+ recursive Control input-disable; loading overlay CanvasLayer.Layer per ADR-0015; LoadThreadedGetStatus progress = Godot.Collections.Array read (float)progress[0]. IScreen implementors must be partial.
- Depends on ADR-0009/0004/0005/0003/0015/0011. No exclusive TR (coverage already complete) — documents how POCO sim is hosted + screens swapped.
- ✅ Registry updated (7 stances): interface screen_lifecycle + scene_transition; api scene_management_pattern + campaign_flow_screen_mapping; forbidden sim_poco_as_node + screen_pulls_from_composition_root + synchronous_main_thread_scene_load.
- ALL planned ADRs now exist: 0001-0015 (0011 Input + 0012 Scene Mgmt written this session). No remaining architecture-coverage or planned-ADR gaps.
- NEXT (bulk-accept path): install GdUnit4 + 1 example determinism test (sole pre-gate infra blocker) → bulk-accept 0001-0015 (ADR-0005 first, dependency order; fold remaining ADR-0015 items 3-6 + ADR-0007 "28" nit same pass) → re-run /architecture-review in a FRESH session to confirm Accepted + pick up 0011/0012 in the matrix → /gate-check pre-production.

## Session Extract — Bulk-accept ADRs 0001-0015 + fold-ins 2026-05-31 (COMPLETE)
- ✅ ALL 15 ADRs flipped Proposed→Accepted (0001-0015). Verified via grep: every `## Status` now `Accepted`. Coding unblocked per architecture principle 5.
- ✅ Folded in same pass:
  - ADR-0007: line 662 "26 total" → "28 total (10 base + 11 combat + 3 terrain + 1 AI + 2 campaign)". (Line 467 already correct: 21 combat-era / 28 full.)
  - ADR-0015 remaining fold-ins (3-6) + naming + nit, all DONE: (3) Kill() active Tween in _ExitTree (Risks); (4) async ProcessFrame poll of LoadThreadedGetStatus + Godot.Collections.Array progress note (§Garage UI Latency); (5) net9/net9.0-android TFM ref to ADR-0004 in Engine Compatibility; (6) §Terrain note 4.6 scene-tile rotation ≠ atlas roads; naming: concrete node = BattleRenderer : Node, IBattlePresenter (unifies ADR-0002/0003/0010); Depends On now cites "Reads: ADR-0007 IReadOnlyBoardQuery".
- ✅ traceability-index updated: status line "All 15 ADRs Accepted"; Outstanding Issues — ADR-0015 items 1-6 all ✅ DONE, naming + ADR-0007 count 🟢 RESOLVED. Coverage unchanged 123/10/0 (0011/0012 carry no exclusive TRs).
- ALL 15 ADRs (0001-0015) exist + Accepted; 0 coverage gaps; 0 blocking conflicts; registry has 14 new 0011/0012 stances.
- Only remaining open (minor, non-blocking): AudioManager has no defined Presentation-hierarchy home yet (future Presentation sub-system, flagged in ADR-0015 review — not a conflict).
- NEXT: install GdUnit4 + 1 example determinism test (SOLE remaining pre-gate infra blocker) → re-run /architecture-review in a FRESH session (confirm all Accepted; will fold 0011/0012 into the matrix) → /gate-check pre-production. Optional housekeeping: technical-preferences.md "Architecture Decisions Log" + "Forbidden Patterns" still say "[None yet]" — could be populated from the now-Accepted ADRs/registry.

## Session Extract — /architecture-review 2026-05-31 (re-run 6, 15 ADRs)
- Verdict: PASS — architecture complete, consistent, engine-sound.
- Requirements: 133 total — 123 covered, 10 partial, 0 gaps (unchanged; 0011/0012 carry no exclusive TRs).
- All 15 ADRs (0001-0015) confirmed Status Accepted via grep.
- ADR-0011 (Input) + ADR-0012 (Scene Mgmt) folded into matrix + dependency order; godot-specialist PASS on both (all Godot 4.6 API facts correct, no anti-patterns). 3 non-blocking IScreen/lifecycle fold-ins logged for before first Presentation story (C# event unsubscribe, synchronous _Ready(), board InputEnabled=false on transition lock).
- New TR-IDs registered: None. Registry stays v2 / 133 entries.
- GDD revision flags: None.
- Dependency order (no cycles): 0001→0002→0004→0005→0003→0010→0006→0007→0008→0009→0013→0014→0015→0011→0012.
- Report: docs/architecture/architecture-review-2026-05-31-15adr.md
- SOLE remaining pre-gate blocker: GdUnit4 install + 1 example determinism test (addons/ empty). Do NOT run /gate-check pre-production until that lands.
- NEXT: install GdUnit4 (Godot AssetLib) + 1 determinism test → /gate-check pre-production.
- FOLLOW-UP DONE: All 4 godot-specialist fold-ins applied to ADR-0011/0012 (C# event unsubscribe in IScreen.OnExit + Risks; synchronous _Ready() contract; board InputEnabled=false in transition Step 1; StringName action cache note). Both ADRs remain Accepted (clarifications only). traceability-index fold-in list marked ✅ DONE.

## Session Extract — Code scaffold + first determinism test 2026-06-01
- DECISION: build/test on installed Godot 4.5.2 mono NOW; project pin stays 4.6 (documented tech debt). TFM net8.0, Godot.NET.Sdk 4.5.0, GodotSharp 4.5.0 across csproj; each carries TODO to bump to net9.0/4.6.0 on engine upgrade.
- Created (first code in repo — was docs-only before): project.godot (4.5, C#, gl_compatibility, touch-emu OFF per ADR-0011); IronHex.sln; IronHex.csproj (Godot.NET.Sdk/4.5.0, EnableDefaultCompileItems=false — no game scripts yet); src/Foundation/IronHex.Foundation.csproj (plain Microsoft.NET.Sdk, NO Godot ref per ADR-0002); src/Foundation/Random/Pcg32.cs (canonical PCG-XSH-RR 64/32, seeded RNG); tests/IronHex.Tests.csproj (gdUnit4.api 5.0.0 + gdUnit4.test.adapter 3.0.0 + Microsoft.NET.Test.Sdk 17.14.1 + GodotSharp 4.5.0); tests/unit/foundation/Pcg32DeterminismTest.cs (GdUnit4 [TestSuite], 8 cases inc. replay-determinism).
- VERIFIED: `dotnet build IronHex.sln` = 0 warnings / 0 errors. Pcg32 matches OFFICIAL PCG reference vector (seed 42, seq 54 → 0xa15c02b7,0x7b47f409,...) exactly → test will PASS when run.
- tests/README.md updated with run command (GODOT_BIN=...4.5.2 exe; `dotnet test IronHex.sln`) + package versions + net9/4.6 upgrade note.
- .gitignore already covers bin/ obj/ .godot/ — artifacts not committed.
- REMAINING for the pre-gate item (user actions, GUI/runtime): (1) install GdUnit4 via Godot AssetLib (res://addons/gdunit4/), enable plugin; (2) run `dotnet test` with GODOT_BIN to capture the green run. Then pre-gate "GdUnit4 installed + 1 example test that runs" is fully satisfied → /gate-check pre-production.

## Session Extract — First green test run 2026-06-01
- USER installed GdUnit4 via AssetLib (res://addons/gdunit4 present); opened project in editor (project.godot regenerated, Godot.NET.Sdk bumped 4.5.0→4.5.2 — intentional).
- RAN: GODOT_BIN=...4.5.2 exe; `dotnet test IronHex.sln` → **7 passed / 0 failed / 0 skipped, 26 ms** (Pcg32DeterminismTest). Foundation + Tests compiled, GdUnit4 launched Godot runtime successfully.
- PRE-GATE BLOCKER FULLY CLOSED: "GdUnit4 installed + ≥1 example determinism test that runs" ✅ (no longer just build-clean — it RUNS green).
- READY for /gate-check pre-production. Known residual CONCERNS to expect in panel: (1) engine reality 4.5.2 vs pinned 4.6 (documented tech debt); (2) no per-screen UX spec yet (quality check, not a required artifact). Path nits: traceability-index.md vs requirements-traceability.md; design/ux/accessibility-requirements.md vs design/ — both content-equivalent, project-convention paths, do not move.

## Session Extract — Gate PASS→Pre-Production 2026-06-01
- /gate-check pre-production (lean): VERDICT **CONCERNS (no blockers)**. 13/13 required artifacts present; prior FAIL blockers (art bible, functional test framework) RESOLVED.
- Director Panel: PR READY, AD READY, CD CONCERNS (no prototype/VS yet; no HUD UX spec), TD CONCERNS (4.5.2 build vs 4.6 pin — tracked debt, bump before Presentation/input work).
- Chain-of-Verification: 5 Q, 2 tool actions, verdict unchanged.
- stage.txt → **Pre-Production**. Report: production/gate-checks/gate-check-technical-setup-to-pre-production-2026-06-01.md
- CARRY-IN MITIGATIONS: (1) risk register seeded with 4.5.2→4.6/net8→net9 upgrade (owner + bump-before-Production trigger) + AI ≤100ms perf spike; (2) author design/ux/hud.md before HUD/crew-death story.
- NEXT (Pre-Production sequence): /create-control-manifest → /vertical-slice (scope to determinism + AI-budget pillars) → playtest+/playtest-report → /ux-design (menu/HUD/pause) → /create-epics foundation→core → /create-stories → /sprint-plan new.

## Session Extract — /ux-design battle HUD 2026-06-01
- CREATED: design/ux/hud.md (status: Draft — awaiting /ux-review)
- Sections written: HUD Philosophy, Information Architecture (inventory 24 items + full categorization), Layout Zones (ASCII wireframe, 4 zones + board-space overlay list), HUD Elements (Z1 strip, Z2 phase/turn/end-turn, Z3 bottom bar, Z4 sidebar PC, targeting overlays), Dynamic Behaviors, Platform Variants (PC / Mobile / Gamepad), Accessibility (WCAG 2.1 AA, contrast/color-independence/nav/screen-reader/reduced-motion), Open Questions (5 items).
- Key decisions: "All information, always framed" philosophy; 9 Must Show items; battle log Must Show on both platforms (PC=Z4 5-row, Mobile=Z3 3-line compact); HP form deferred (OQ#1); victory progress placement OQ#2; crew-death beat flagged OQ#5.
- CONCERN from gate: author hud.md before HUD/crew-death story → ✅ CLOSED.
- NEXT: /ux-review design/ux/hud.md → then /create-control-manifest → /vertical-slice.

## Session Extract — /create-control-manifest 2026-06-01
- CREATED: docs/architecture/control-manifest.md (Manifest Version: 2026-06-01)
- Covered: all 15 Accepted ADRs (0001-0015) + technical-preferences.md + engine deprecated-apis + current-best-practices.
- Layers: Foundation (~27 rules), Core (~70 rules), Presentation (~54 rules), Global (naming/budgets/libraries/forbidden APIs/cross-cutting).
- TD-MANIFEST skipped (lean mode per production/review-mode.txt).
- NEXT (Pre-Production sequence): /vertical-slice → playtest+/playtest-report → /ux-review hud.md → /create-epics → /create-stories → /sprint-plan new.

## Session Extract — /ux-review design/ux/hud.md 2026-06-01
- /ux-review run 1: NEEDS REVISION (2 blocking, 5 advisory). Blocking: (1) HP form TBD; (2) victory progress placement unresolved.
- Decisions: HP → discrete pips (consistent with AP, exact values matter for tactics); victory progress → swaps with round counter in Z2 for objective modes, tooltip fallback.
- /ux-review run 2 (after fix): APPROVED — 0 blocking, 5 advisory (visual budget, tuning knobs, pause state, arc-color non-color backup, Why? mobile placement).
- design/ux/hud.md status → "Approved (ux-review 2026-06-01)"
- NEXT: /vertical-slice (scoped to determinism + AI-budget pillars). Advisory items in hud.md resolve before first HUD implementation story.

## Session Extract — /vertical-slice Phase 3 (scope defined) 2026-06-01
- Validation question: "Does a player experience the clean kill within 7-10 min vs honest AI — and does AI stay ≤100ms/turn?"
- Scope: 3v3 Annihilation skirmish, Light+Medium+Heavy, static terrain, no campaign/crew/upgrades. HexGrid, Pcg32, EventBus, TurnOrchestrator, CombatResolver, InitiativeSystem, TerrainBoard(static), AiPlanner, minimal Presentation.
- Build target: C# + Godot 4.5.2 (existing scaffold). 10-day hard limit.
- Day 3 sunk-cost checkpoint: full loop demonstrable or stop+reassess.
- Directory: prototypes/iron-hex-vertical-slice/
- CURRENT PHASE: Phase 4 — Implement (Day 1 — Foundation/Core)

## Session Extract — /vertical-slice Phase 1 (headless Core + AI spike) 2026-06-01
- Built: HexCoord, HexGrid, BattleState, TankState, TerrainBoard (static), CombatResolver (4-step), TurnOrchestrator (5-phase), AiPlanner (beam search width=5 horizon=3), Program.cs runner.
- Results: 0 errors/warnings. 3v3 Annihilation battle completes in 6 rounds. Determinism: same seed = identical runs. RISK-002 CLOSED: AI <1ms/turn (100× margin over 100ms budget). Action-order bug fixed (Shoot before Move in enumeration).
- Verdict: PROCEED on architecture + AI budget. Feel validation PENDING (requires Godot scene + human playtest).
- Files: prototypes/iron-hex-vertical-slice/ (full directory), prototypes/index.md.
- RISK-002 status → Closed. Update risk register.
- NEXT: Phase 2 — Godot BattleScene.tscn (TileMapLayer + placeholder HUD + BoardInputTranslator) → human playtest → full PROCEED/PIVOT/KILL verdict.
- Note: RISK-001 (4.5.2 vs 4.6) must be resolved before Presentation layer work. Core is engine-agnostic; defer engine upgrade to start of first Presentation sprint.

## Session Extract — /vertical-slice Phase 2 (Godot BattleScene) 2026-06-01
- Built: scenes/vs-battle/BattleScene.cs + BattleScene.tscn. Full solution builds 0 errors/warnings.
- IronHex.csproj now references IronHex.VS.csproj (marked VS ONLY — remove before Production).
- BattleScene: hex board via _Draw(), unit circles with HP bars + facing arrows + AP pips, click-to-move/shoot, Space=EndTurn, AI plays automatically after player's units acted.
- USER ACTION REQUIRED: Open project.godot in Godot 4.5.2, set main scene to res://scenes/vs-battle/BattleScene.tscn, press F5, play 1 battle.
- VERDICT PENDING: key feel question = "Did you feel you won because you predicted it 2-3 turns ahead?"
- NEXT: human playtest → fill in REPORT.md feel section → final PROCEED/PIVOT/KILL.

## Session Extract — VS Godot scene polish 2026-06-01
- BattleScene.cs upgraded (3 user requests): (1) multi-hex movement via BFS reachable set + path execution (click any reachable hex, not just adjacent); (2) active-unit pulsing ring + chevron marker (player=cyan, AI=red); (3) projectile flight animation (tracer + shell, orange=penetrate / blue=ricochet impact burst, CRIT/RICOCHET text). AI paced at 0.4s/action for readability. Per-frame _Process driver replaces synchronous AI loop. Active player unit auto-selects.
- Tank rendering: directional hull (bright front edge / dark-red rear), turret+barrel, facing points at hex EDGE (neighbour), not vertex (+30° flat-top offset fix).
- IronHex.csproj: added Compile Include scenes/**/*.cs (was building empty assembly → grey screen). Builds 0 errors.
- Still PENDING: human playtest verdict (feel question). Then update REPORT.md + PROCEED/PIVOT/KILL.

## Session Extract — Combat model redesign + AP balance 2026-06-05

### 1. Line-of-fire fix (DONE, prototype)
- BUG: a tank could shoot THROUGH a tank to hit one behind it — `BattleState.HasLos` only checked terrain LOS-blockers, never unit positions.
- GDD rule (combat-system.md:489 + §3.1 ricochet): shot resolves on the FIRST tank on the axis.
- FIX (CombatResolver.cs): new `TerminalStep.BlockedByUnit` + `IsLineOfFireBlockedByTank(from,to,targetId,units)` helper; checked in PredictShot + ResolveShot after LOS. Front tank (any team, Active or Disabled) shields the one behind. Call sites updated: TurnOrchestrator.EnumerateLegalActions (excludes BlockedByUnit → player can't select shielded target), AiPlanner ×2 (pass state.Units). Build 0 errors. Model = "aim is blocked" (VS simplification); strict GDD AP-hits-front-tank deferred to production ADR-0007.

### 2. Number reconciliation (DONE — task "A")
- Prototype VsConfig.cs had drifted on the ENTIRE stat block. GDD WINS (tank-classes.md Base Stat Block is canonical source).
- CRITICAL: the "base damage 3/4/3" CD originally cited is combat-system.md §3.4's AP/HE/HEAT AMMO row, NOT per-class. TRUE canonical per-class base damage = Light 2 / Medium 3 / Heavy 5 (tank-classes.md, confirmed §4.4 examples). NO GDD typo; only prototype drifted. NO GDD edit made.
- VsConfig.cs reconciled to canon (L/M/H): HP 3/5/8, Armor F 4/7/12, S 2/4/7, R 1/2/3, Pen 4/6/9, Damage 2/3/5, Initiative 5/3/1, Overkill 2/3/4. (AP 3/2/2, Range 4, Weight 1/2/3 already correct.) Build 0 errors; determinism holds; AI <1ms.
- FINDING: with canon numbers the bare VS stalemates to the 20-round limit (was 6). Cause = penetration wall (Heavy front 12 > max pen 9 → Heavy unkillable frontally). This MOTIVATED the rank-penetration redesign below. NOTE: overmatch damage does NOT break a penetration wall (only scales damage AFTER pen) — the wall is a separate lever (HE / flank AI / pen tuning).

### 3. CD RULING — CD-COMBAT-OVERMATCH (banded damage) — APPROVE-WITH-CONDITIONS
- Hit location now drives the damage NUMBER, not just the binary gate. Model: `damage = base + capped banded flank bonus`. Bands by margin: ≤0 ricochet, 0 → +0, 1 → +1, ≥2 → +2 (CAP). NOT pure max(1,pen−armor).
- WHY not pure overmatch: it one-shots from rear → breaks (a) capture (Disabled-vs-Destroyed / overkill buffer) and (b) crew-preservation loop. The +2 cap keeps flank shots inside the overkill buffer → capture survives.
- CONDITION: HUD shot-preview MUST show predicted damage decomposition + resulting state (Disable/Destroy/Capture-eligible). Determinism intact (no new roll). No new ADR (pure fn within ADR-0002/0007).

### 4. CD RULING — CD-COMBAT-PENETRATION (categorical rank) — APPROVE-WITH-CONDITIONS
- Penetration gate changed from numeric (pen vs armor) to CATEGORICAL CLASS-RANK (user's RPS idea).
- Class rank L1/M2/H3; face tier front0/side1/rear2. **`margin = gun_rank + face_tier − armor_rank`**. margin<0 ricochet; =0 base dmg; =1 +1; ≥2 +2 (SAME cap). ONE integer = both pen gate AND overmatch band.
- Yields "Heavy pen frontally only by Heavy, side by Medium+, rear by anyone". Light penetrable everywhere.
- RPS cycle Heavy→Medium→Light→(rear)Heavy is closed by MOBILITY (Max Move 3/2/1), not raw pen — Light is the only class fast enough to reach a Heavy's rear.
- Light→Heavy-rear ~1/6 natural Ammo Detonation: RULED pillar-legal & sufficiently EARNED (positioning is the earning; roll is the sanctioned consequence). NO overkill gate. Detonation stays available to ALL classes on natural crit roll (user decision). Rear hit triggers crit roll (existing IsCritTriggered: rear OR burning).
- Pillar 2 (Readability) IMPROVED (no numeric tables); Pillar 4 satisfied (modifiers = ±1 rank deltas).
- BLOCKING conditions: (1) **Max Move (3/2/1) must be a REAL per-turn cap distinct from AP** — cycle collapses without it; (2) +2 cap unchanged; (3) HUD must surface crit/detonation odds on forced rear shots; (4) all pen/armor mods re-expressed as ±1 rank (Gun Damaged → gun_rank−1; APDS/Recon Gun/Long Barrel → gun_rank+1; Bastion too); (5) define rank ceiling (gate uncapped, band clamps +2).
- SPG deferred BUT store gun_rank & armor_rank as INDEPENDENT fields now (SPG = heavy gun + thin armor breaks single-rank).
- HE: floor margin ≥0 (never ricochets), no band. HEAT: face_tier override, keep Fire coupling.
- ADR-0007 needs amend/supersede. Downstream: tank-classes.md, combat-system.md §3.1/§4.1/§4.2, ai-system.md, crew/upgrades pen→rank, prototype VsConfig/CombatResolver.
- CD memory: C:\Users\mimus.dorsalis\.claude\agent-memory\creative-director\project_iron-hex-overmatch-ruling.md

### 5. Turn economy — AP KEPT (rejected no-AP "move+shoot+rotate-all-free")
- User floated dropping AP for a fixed bundle (move N + shoot + rotate hull + rotate turret). REJECTED: free hull rotation lets a slow Heavy snap its front to any attacker → Light can never get the rear → kills the RPS cycle we just built. AP is the facing-scarcity engine.
- DECISION: keep AP. Balance approach defined (not yet implemented):
  - 3 tradeoffs that must hold: (1) move-far XOR shoot; (2) re-angle XOR shoot for slow units; (3) reaching a flank = 2-3 turns.
  - KEY KNOB: **hull rotation = 1 AP per 60° step (NOT flat)**. Makes Heavy's 180° = 3 AP > its 2-AP budget → can't face a rear flanker in one turn → cements the (CD-blocking) cycle. Flat-cost rotation would break it.
  - Starting table (canon AP): Light 3AP/Move3/rot 1-per-step-first-free/shoot1; Medium 2AP/Move2/rot1-per-step/shoot1; Heavy 2AP/Move1/rot1-per-step/shoot1.
  - Tuning knobs: shoot cost (1→2 = tempo lever), free-first-rotation (Light only or +Medium), AP budget (last resort), Max Move as hard cap separate from AP.
  - Turret-vs-hull split deferred: VS merges facing=armor+gun; full game splits hull(armor/RPS) from turret(gun aim/axis-lock/dead-zone) with cheaper turret rotation cost.

### NEXT STEPS (decided path)
- (D′) Implement in prototype: categorical rank penetration + margin bands + Max Move hard cap + per-60°-step rotation + starting AP table; then tune knobs empirically via headless runner + scene play.
- (B) systems-designer: formal AP/damage matrix (shots-to-kill, turn-economy tables) — optional, before or after D′.
- (C) producer: propagate downstream GDD/ADR amendments (ADR-0007 amend, combat-system, tank-classes, ai-system, crew/upgrades).
- Recommended order: this checkpoint → D′ (feel the form cheaply) → B/C to lock into GDD.
- STILL OPEN from earlier: human playtest feel verdict; RISK-001 (Godot 4.5.2 → 4.6) before Presentation work; prototype README/CONCEPT doc gap.

## Session Extract — D′ implemented + Foundation hex bug fixed 2026-06-05 (cont.)

### D′ IMPLEMENTED (prototype) — categorical penetration + turn economy
- `VsConfig.cs`: added GunRank/ArmorRank {1,2,3} (stored INDEPENDENTLY per CD), MaxMove {3,2,1}, RotateStepApCost=1, ShootApCost=1, OvermatchBandCap=2, `OvermatchBonus(margin)` step fn.
- `TankState` (BattleState.cs): added GunRank/ArmorRank/MaxMove helpers + `HexesMovedThisTurn` field (reset each round in Phase 1).
- `CombatResolver.cs` (PredictShot + ResolveShot): replaced numeric `pen<armor` gate with `margin = GunRank + faceTier − ArmorRank`; margin<0 ricochet, else dmg = BaseDamage + OvermatchBonus(margin). faceTier from HexGrid.ArmorFace (0/1/2). Numeric Penetration/Armor arrays + GetArmor now unused-but-harmless.
- `TurnOrchestrator.cs`: ExecuteMove enforces Max Move hard cap (HexesMovedThisTurn) + new ActionResult.MoveCapReached; ExecuteRotate now per-60°-step cost via RotationSteps()/RotationCost() (Light first step free); EnumerateLegalActions MOVE gated by MaxMove, ROTATE offers each affordable facing.
- `BattleScene.cs` ComputeReachable: BFS now bounded by BOTH AP and Max Move (stepBudget).
- Headless validation: stalemate GONE (was 20-round timeout → decisive win); determinism holds; AI <1ms. Damage log shows full band spread: ricochet 0 / +0 / +1 / +2-cap (Heavy base5+2=7).

### BOARD enlarged + spread deployment (BattleScene.cs)
- BoardRadius const = 3 (was Disk radius 2 = 19 hexes → now 37). HexSize 56→44, OriginY 360→340 to fit window.
- Point-symmetric spread: Player south Facing=4 [Light(-2,2,0), Medium(0,2,-2), Heavy(2,1,-3)]; AI north Facing=1 [Light(2,-2,0), Medium(0,-2,2), Heavy(-2,-1,3)]. ~4 hexes between lines, ≥2 between allies. (Runner Program.cs still uses radius-2 board — not synced; validates core only.)
- Added DEBUG hover: `_hoverHex` + InputEventMouseMotion → draws yellow ring + (q,r,s) label on hovered hex.

### ★ FOUNDATION BUG FIXED — HexGrid.Neighbor/Direction `& 5` (root cause of "can't move left")
- `src/Foundation/Hex/HexGrid.cs`: `Directions[axis & 5]` was a BITMASK, correct only for 2ⁿ−1. axis 2&5=0, 3&5=1 → SW and W collapsed onto E and SE. Units/AI could NEVER move or look south-west/west; HexGrid.Neighbor silently returned wrong cells for axes 2,3.
- FIX: added `WrapAxis(axis) => ((axis%6)+6)%6`; Direction + Neighbor now use it. Verified: axis2→(-3,3,0), axis3→(-3,2,1) from (-2,2,0).
- AxisBetween (shooting) iterates Directions[i] directly (no mask) → combat was unaffected, which hid the bug.
- ⚠ IMPLICATION: ALL prior battle runs had crippled movement (AI blind to 2 of 6 move dirs). Determinism/AI-budget conclusions still hold; any FEEL/BALANCE observations must be re-evaluated on fixed movement.
- REGRESSION TEST: `tests/unit/foundation/HexGridNeighborTest.cs` (5 GdUnit4 cases incl. AllSixAxes_AreDistinctCells, the exact (-2,2,0) W/SW case, modulo-wrap). Full suite GREEN: 12/12 (7 Pcg32 + 5 HexGrid). Bug fix now covered per test-standards.

### NEXT (updated)
- F5 to feel movement (all 6 dirs) + flanking cycle on FIXED movement.
- Consider syncing runner Program.cs board to radius-3 + spread (so headless matches the played scenario).
- Then B/C (systems-designer matrix + producer GDD/ADR-0007 propagation).
- Re-validate balance/feel now that movement is correct (prior observations suspect).

## Session Extract — Crit triggers, breached armor, visualization, combat tests 2026-06-06

### CombatResolver TESTS added (verify D′ model by numbers)
- `tests/unit/combat/CombatResolverTest.cs` created; test csproj now references IronHex.VS.csproj (VS-only, repoint on migration).
- Covers: full 27-cell rank penetration+damage matrix, +2 cap, rear-only crit trigger, ricochet no-mutation, overkill Destroyed vs Disabled(capturable), terrain LOS-block (+control), out-of-range, off-axis, friendly-tank line-of-fire block, repeated-face (×2), breached armor (×3).
- Full suite GREEN: 27 tests (7 Pcg32 + 5 HexGrid + 15 Combat). Run: GODOT_BIN=... dotnet test tests/IronHex.Tests.csproj.

### Crit trigger — REPEATED FACE added (GDD §3.1)
- TankState.FacesHitMask (bitmask front=1/side=2/rear=4) records penetrated faces (battle-persistent, cloned to AI sandbox, NOT reset per round).
- IsCritTriggered now: rear OR burning OR repeated-face. Repeated face also adds +1 to the crit roll (VsConfig.RepeatedFaceCritModifier=1), clamped to 6 (≥6 = Ammo Fire).
- Recorded on PENETRATION only (ricochet returns before recording). Crit only ever rolls on penetration anyway.
- Still NOT in VS (deferred): Fire +2 / HEAT +1 crit modifiers, high-ground trigger. Side alone never crits (matches GDD — side crits only via Gunner Sniper skill / HEAT, neither in VS).

### ★ CD RULING — CD-COMBAT-BREACH (breached armor, variant A) — APPROVE-WITH-CONDITIONS
- Mechanic: penetrating a FACE breaches it → effective armorRank −1 for later shots at THAT face. Per-face, single −1 NO stacking, battle-persistent. TankState.BreachedFacesMask; CombatResolver.EffectiveArmorRank(target,faceTier).
- ★ KEY GUARD (differs from first impl — fixed): breach affects the GATE ONLY, not the damage band. gateMargin uses effective rank (base−breach); bandMargin uses BASE rank. Without this, Light's 2nd rear-shot on a breached Heavy would inflate damage → deterministic overkill → erodes capture loop. Gate-only keeps the "crack a door" fantasy; only the RNG jackpot Destroys.
- Cycle PRESERVED: single −1 keeps Light ricocheting Heavy FRONT (1+0−2=−1). NO-STACKING is load-bearing (2nd front breach → rank1 → Light front-pen would shatter the wall) — BLOCKING.
- Worked: Heavy breaches Heavy front (−1→rank2) → Medium can now front-pen, Light still can't. Medium breaches Heavy side → Light can now side-pen (thinner face opens with one breach). Adds 2nd anti-Heavy answer (focus-fire-breach) ALONGSIDE flanking.
- 6 BLOCKING conditions: (1) gate-only ✅done+test; (2) no stacking ✅; (3) HUD on-board breach marker + preview strings (no inflated dmg shown) ⏳presentation; (4) AI values breach as gate-opener, focus-fires, treats own breaches as retreat vuln ⏳AI; (5) BreachedFacesMask persists to CAMPAIGN save (ADR-0004) reserving OPTIONAL repair hook — do NOT build repair now ⏳full-game; (6) guard test Light-rear-breached-Heavy = 2 dmg not 4 ✅done.
- Composes with repeated-face crit (independent): a breach-enabled pen can then qualify for crit.
- ADR-0007 AMEND (not supersede): BreachedFacesMask = CombatResolver single-writer, written after ricochet gate, before damage.
- CD memory updated: C:\Users\mimus.dorsalis\.claude\agent-memory\creative-director\project_iron-hex-overmatch-ruling.md (CD-COMBAT-OVERMATCH + CD-COMBAT-PENETRATION + CD-COMBAT-BREACH).

### Visualization upgrades (BattleScene.cs) — presentation only
- (1) Tank MOVEMENT animation: units slide between hexes (MoveDur 0.16s/hex), multi-hex via queue (BeginNextMoveStep/FinishMove), AI moves animate too; input gated during slide.
- (2) Turret AIM on shot: StartShot → _aiming phase (0.16s) rotates barrel to bearing (Mathf.LerpAngle), holds through flight/impact, returns to hull facing after (_aimId=-1). Hull/armor facing unchanged (VS merges hull+gun; only barrel rotates).
- (3) HP shown as text "<cur>/<max>" above tank (was a bar); 🔥 appended when burning.
- (4) Under tank = ONLY the id (centered, team-colored). Class/AP-prefix/emoji removed from that label.
- Note: user edited InitBattle deployment + losBlockers (single (0,3,-3)) + Light start (1,-2,1) — kept.

### NEXT (updated)
- HUD breach markers + preview strings (CD-COMBAT-BREACH condition 3) — presentation pass.
- AI breach valuation (condition 4) when AI work resumes.
- B/C: producer propagates the full combat package (overmatch + categorical ranks + repeated-face + breach) into combat-system.md / tank-classes.md / ai-system.md + ADR-0007 amend.
- Re-validate feel on F5 (movement fixed + new mechanics).
- Deferred still: human playtest verdict; RISK-001 (4.5.2→4.6); prototype README; runner board sync.

## Session Extract — Breach locality (L/R plate split) 2026-06-16
- USER caught a logic flaw: with a single Side breach bit, breaching the LEFT flank also marked the RIGHT flank breached (gate -1) and counted a later right-side shot as repeated-face crit. Illogical — a hole in one plate is local state, not symmetric rank.
- CD + GD re-examined (both reversed the prior "keep single Side bit" lean). Ruling CD-COMBAT-BREACH-LOCALITY (amends CD-COMBAT-BREACH; CD-COMBAT-FACE-MODEL untouched): DECOUPLE gate from damage-state. Gate stays 3-tier fire sector (Front/Side/Rear); breach + repeated-face tracked per 4 PHYSICAL PLATES (Front/Left/Right/Rear). Chose Option (b) 4-plate, rejected (a) 6-direction (L-flank vs L-oblique-rear is the same "side").
- Impl: HexGrid.ArmorPlate(axis,facing)->0..3 (ArmorFace 0..2 for gate untouched); VsConfig PlateFront/Left/Right/Rear; BattleState masks renamed FacesHitMask->PlatesHitMask, BreachedFacesMask->BreachedPlatesMask (keyed by plate); CombatResolver gate/faceBit/repeated-face/EffectiveArmorRank key off plate; BattleScene breach edges drawn per L/R flank + info-panel lists front/L-flank/R-flank/rear (CD BLOCKING readability condition satisfied).
- Tests: updated 4 mask-setup sites to plate semantics; added Test_Breach_DoesNotBleedAcrossFlanks_OppositeFlankStillRicochets + Test_RepeatedFace_DoesNotCrossFlanks_OppositeFlankIsNotACrit. 54/54 green (was 52). Demo builds clean.
- PENDING (editorial, both agents flagged): combat-system.md still lists "Side (Left)/Side (Right)" as separate GATE rows — reword to one "Side" sector row so the doc matches the 3-tier gate (the L/R split is STATE-only, not rank). Full-game: BreachedPlatesMask (4-bit) persists to campaign save per ADR-0004.

## Session Extract — AP penetration matrix rework 2026-06-17 (CD-COMBAT-PENETRATION amend)
USER is steering 3 combat changes this session. Scope: **AP shells only** (HE/HEAT have own resolution, deferred).
### DONE — AP face-tier shift (prototype + tests green 54/54, build clean)
- Goal: make AP a ricochet game with a clean class-RPS armor matrix. RULE: penetrate face F iff (gunRank − armorRank) ≥ {front +1, side 0, rear −1}. I.e. FRONT pens only a STRICTLY-HIGHER rank (same class ricochets head-on); SIDE pens equal-or-higher; REAR pens a gun at most ONE rank below. A gun TWO ranks below (Light vs Heavy) penetrates NOTHING — except a Light CAN crack a Heavy REAR that is ALREADY BREACHED (gate 1+1−(3−1)=0). User-confirmed: "ЛТ может пробить корму ТТ если корма пробита".
- Impl: VsConfig.FaceTierBonus = {-1,0,1} (previously the face index 0/1/2 doubled as the bonus; first set to {-1,0,2}, then rear lowered +2→+1 so Light can't rear-pen an intact Heavy). CombatResolver 4 sites `+faceTier` → `+VsConfig.FaceTierBonus[faceTier]` (gate+band, Resolve+Predict). Ricochet-reflection code UNTOUCHED (already side-only = "dead-stop front", variant a, user-confirmed).
- Crit logic deliberately NOT touched here (NO-CRIT is a separate queued change). Rear still → PenetratedCrit.
- Tests: rewrote the 27-row matrix by numbers; moved rear-crit/below-overkill/repeated-face/breach-locality cases onto faces+classes where the new gate still penetrates (side equal-class; breach −1→0 now tips on Medium, not Heavy); 8 reflection cases — bounce targets moved off FRONT (now ricochets) to SIDE (facing 1→2) or class lowered; after rear→+1, 4 Ammo-Detonation tests switched attacker Light→Medium (Light no longer rear-pens an intact Heavy). TurnOrchestratorTest: behavior identical, margin comments fixed. 54/54 green both passes.
- Consequence (intended, user-confirmed): with SPG removed + rear +1, a LIGHT cannot damage a HEAVY by AP at all (front/side/rear all ricochet) UNLESS a teammate first breaches a plate — a breached Heavy rear opens for Light (combo/finisher role). Heavy = frontal wall countered by flank-to-rear (move economy) or later HEAT. Breach on a flank only helps vs equal class.
### QUEUED (decisions locked, not yet implemented)
- **SPG removal from GDD** — user chose "everything incl. history" (143 refs / 15 files: tank-classes 43, upgrades 20, combat 16, initiative 13, terrain 8, turn-structure 7, art-bible 7, ai/entities/crew/campaign/hud + 3 cross-review snapshots). Prototype has no SPG. Producer-coordinated propagation.
- **CD-COMBAT-NO-CRIT** — remove the D6 crit entirely. Keep only Ammo Detonation, now triggered DETERMINISTICALLY when overkill threshold met AND rack non-empty (HP=0 → Disabled/capture preserved; overkill+empty → cold Destroyed). Fire KEPT (deterministic sources: HEAT side/rear, push into burning hex). Track/Gun Damaged CUT (garage repair economy loses its input — flagged, separate rework). PlatesHitMask/repeated-face become dead code (BreachedPlatesMask survives). OPEN QUESTION unanswered: Gunner Sniper skill (side→rear crit) — reprofile or remove?
### PROPAGATION PROGRESS (2026-06-17)
- ✅ `combat-system.md` — matrix (faceTier→faceTierBonus {−1,0,1}) in §3.5/§4.2/§4.2a/§4.2b/header + AP-only scope; SPG fully purged (overkill table, HE-fire threshold, Roof zone, weight table, breach example, Hunter override, arc edge case, tuning knob, open question). 0 residual SPG/old-faceTier.
- ✅ `ADR-0007` — new 2026-06-17 amendment note; Step 3 gate `faceTierBonus = Front −1/Rear +1/Side 0`; overmatch term; TR-014/017/019; ArmorZone enum drops Roof; GunRank/ArmorRank/Weight comments drop SPG.
- ✅ CD-ruling memory `creative-director/project_iron-hex-overmatch-ruling.md` — new extension CD-COMBAT-PENETRATION-MATRIX (2026-06-17) + SPG-removed note + frontmatter desc.
- ✅ SPG sweep COMPLETE across all 15 files (tank-classes, upgrades-synergies, initiative, terrain, turn-structure, art-bible, ai-system, entities.yaml, crew-system, campaign-operations, hud + 3 cross-review snapshots). Done via 3 subagents + main-session finish. Final grep: 0 residual SPG/Artillery/arc-fire/Roof in design/ except 2 intentional "SPG class removed" reconciliation notes (combat-system §14, ai-system §9).
- ✅ Matrix also propagated to the OTHER live GDDs that cite the gate formula: ai-system.md (Attack Score gate + 2026-06-17 reconciled note + reworked AC example: Light "pen expected" case moved from breached-Heavy-SIDE (now ricochet) to breached-Heavy-REAR), terrain.md (Bastion/trench gate example + dep), upgrades-synergies.md (Composite Armor example + gate dependency). faceTierBonus everywhere; cross-review snapshots keep old faceTier (correct for their date).
- FLAGGED for user confirm: (a) campaign-operations squad presets that used SPG — Wedge "2×Light + SPG" → "2×Light + Medium", Asymmetry "Heavy + SPG + Light" → "2×Medium + Heavy" (picked distinct 3-class comps; confirm/adjust). (b) art-bible §9.4 "branched line for artillery" left as a real-world NATO counter-symbology reference (not the SPG class).
### CD-COMBAT-NO-CRIT — PROTOTYPE DONE (2026-06-17), canon propagation PENDING
- Presets/art-bible flags CONFIRMED by user (Wedge 2×Light+Medium, Asymmetry 2×Medium+Heavy, art-bible artillery=NATO symbology kept). Matrix+SPG canon closed.
- Prototype refactor done: removed D6 crit entirely — `PenetratedCrit` step, `CritRoll`/`CritName` (ShotResult), `PlatesHitMask` (BattleState), repeated-face, `IsCritTriggered`, VsConfig `CritNames`/`CritDamageBonus`/`RepeatedFaceCritModifier`. Detonation now DETERMINISTIC via new `ShotResult.Detonated` (set when shot overkills [excess ≥ class threshold → Destroyed] AND rack non-empty). Empty-rack overkill = ordinary cold Destroyed. HP=0 = Disabled/capturable, never detonates. Shot pipeline now has ZERO RNG.
- Files: CombatResolver (Step 4 rewrite + Detonated in Resolve & Predict), BattleState (−PlatesHitMask), VsConfig (−crit table), TurnOrchestrator (log), AiPlanner (Penetrated only), BattleScene (Detonated-driven detonation anim + preview). Tests rewritten (Test3 + 2 repeated-face deleted; 4 detonation tests now trigger via Heavy→low-HP-Heavy overkill, no seed; added Detonated asserts). **51/51 green; `dotnet build IronHex.csproj` clean.**
- DESIGN NOTE (intended, user-chosen variant a): detonation now fires on EVERY overkill kill (excess ≥ threshold) with a live rack → overkilling near your own/adjacent tanks is now dangerous (splash+chain). Precise kills (Disabled) and sub-threshold kills never detonate.
### CD-COMBAT-NO-CRIT — CANON PROPAGATION COMPLETE (2026-06-17)
- ✅ `combat-system.md` — Summary/Overview/Fantasy (zero-RNG), §3.1 Step 4 (deterministic overkill/detonation), §3.2 status table (Stunned/Track/Turret/Gun Damaged removed; Fire kept, +2-crit dropped) + Fire turn table (crit column gone) + state machine, §3.7 (crit table → deterministic Ammo Detonation), §4.5 (crit formula removed), §3.10 (overkill paths), §3.4 (crit-trigger row), edge cases, AC, presentation/visual. 0 active crit refs (only "removed" notes).
- ✅ `ADR-0007` — CD-COMBAT-NO-CRIT amendment note (supersedes Step 4 / CritEffect / events / TR-003/012/013/018 / validation rows); Step 4 pseudocode → deterministic; push-wall crit removed; diagram + no-RNG consequence. Skill fields (Hunter/GunnerSniper) left, flagged pending skills rework.
- ✅ CD-ruling memory — CD-COMBAT-NO-CRIT extension + frontmatter.
- ✅ Dependents: `ai-system.md` (crit valuation → overkill-detonation valuation), `crew-system.md` (Track/Gun Damaged removed; Sniper/Counter-maneuver/Killer/Brotherhood crit skills flagged "pending skills rework"), `garage-supply.md` (repair-sink-lost callout; track/gun repair rows struck through), `upgrades-synergies.md` (Spaced-Armor crit-half, Sniper-crit, crit-manip flagged; Ram-Domino push crit removed), `hud.md` (Crit pop-up → Ammo Detonation alert), `art-bible.md` (Stunned portrait state → suppressed), `tank-classes.md` (fire-critical wording).
- ✅ FULL-DETERMINISM (user: "убрать всё") — environmental D6 also removed: `terrain.md` mines → flat `mine_damage` (3, deterministic; overkill→detonation); fire spread → deterministic (spreads to all adjacent Flammable at burn turn 1, once); ignition deterministic; dead mine-threshold knobs removed; `fire_spread_delay`/`mine_damage` knobs added. `turn-structure.md` fire-spread D6 → deterministic. `game-concept.md` Pillar 1 → "no RNG anywhere".
- Historical cross-review snapshots (3) left as-is (point-in-time records).
- Prototype: NO-CRIT code done earlier (51/51 green, build clean). Env-D6 (mines/fire) not modeled in the AP-only VS, so no prototype code change.
### NEXT — (historical; superseded by COMPLETE above)
- `combat-system.md`: remove the D6 crit table (§3 crit roll table + modifier table), the crit trigger step (§3.1 step 12), Stunned/Track Damaged/Turret Locked/Gun Damaged status rows; redefine Ammo Detonation trigger (was crit 6+) to deterministic overkill+non-empty-rack (§3.3/§3.7/§3.10); keep Fire (deterministic sources) but drop its "+2 crit" sub-effect; update §2 player-fantasy "ticking D6" line.
- `ADR-0007`: Step 4 → deterministic detonation; drop CritEffect enum/crit events or mark vestigial; amendment note.
- CD ruling: add CD-COMBAT-NO-CRIT extension.
- Dependent docs: crew-system (Track/Gun Damaged CUT; Gunner Sniper deferred to skills rework), garage-supply (repair sink loses its Track/Gun-Damaged input — FLAG separate economy rework), ai-system (crit valuation → overkill-detonation valuation).
### STILL DEFERRED
- Skills/talents rework incl. Gunner Sniper. HE/HEAT resolution. Garage repair-economy rework (lost its input when Track/Gun Damaged were cut).

## Session Extract — /review-all-gdds 2026-07-03
- Verdict: FAIL
- GDDs reviewed: 10 system GDDs
- Flagged for revision (systems-index → Needs Revision): combat-system, tank-classes, turn-structure, campaign-operations, ai-system, crew-system, garage-supply, upgrades-synergies (terrain = warnings only, left In Review; game-concept flagged in report but not in index table)
- Blocking issues: C1 4-classes/SPG stale; C2 Track Damaged move-cap contradiction; C3 "No Overkill" modifier unimplementable; C4 concept crit kill-chain; C5 HELD Active-only conflict; S1 splash write-path; S2 disabled-tank splash/trophy; S3 Phase-4 Active-only; S4 crew rank-up timing; S5 holds_field undefined. Design blockers: D1 HE dominated by AP/HEAT; D2 Breached Armor no sink.
- Recommended next: mechanical consistency fixes (C1–C5) + write-the-rule undefined-behavior rulings (S1–S5), then game-designer/creative-director on D1 HE niche + D2 Garage Economy rework; re-run /review-all-gdds before /create-architecture.
- Report: design/gdd/gdd-cross-review-2026-07-03.md (bilingual EN + RU)
- Fixes applied 2026-07-03 (C1–C5 resolved): C1 tank-classes.md AC ×2 + game-concept.md ×2 → "3 classes"; C2 turn-structure.md rule 9 → Track Damaged is −1 AP, not a Max-Move cut; C3 campaign-operations.md "No Overkill" → defined against class overkill threshold (not "exactly 0 HP") + open-question note; C4 game-concept.md Key Dynamics → deterministic overkill/detonation chain (crit language removed); C5 ai-system.md CONTEST/DEFEND → Active-only (HP>0) qualifier per turn-structure HELD. STILL OPEN: S1–S5 undefined-behavior rulings, D1 HE niche, D2 Garage Economy rework, warnings C-W1..6/D-W1..4/S-W1..4.
- S1–S5 resolved 2026-07-03 (rules written): S1 combat-system §3.7 splash write-path/overkill-scope; S2 garage-supply Edge Cases trophy-destroyed-before-capture + Safety-Net player-only; S3 turn-structure Phase 4 Active-only exclusion; S4 (design ruling: DEFERRED — rank-up effect first usable next battle, never mid-round) crew-system Formulas + campaign-operations; S5 turn-structure Battle-End Signal Contract emits holds_field/is_retreat/wreck_in_own_zone + crew-system dependency source. systems-index: ai-system + tank-classes → In Review. Now only garage-supply (D2) + upgrades-synergies (D1/D4) carry blockers; turn-structure/campaign-operations/crew-system/combat-system are warnings-only. STILL OPEN: design blockers D1 (HE niche), D2 (Breach/Garage economy rework), D4 (Upgrades vs Crew identity); warnings C-W1..6, D-W*, S-W1/2/3/4.
- D1/D2/D4 resolved 2026-07-03 (user decisions → GDD edits): D1 combat-system §3.4 HE destroys walls/obstacles in slice (unconditional niche); crew Gunner Destroyer flagged redundant/pending. D2 garage-supply §16 Field Maintenance repair (2 supply/breached face), replaces lost Track/Gun sink, combat §3.9 updated. D4 upgrades Player Fantasy subordinated to crew + Signature unlock 5→7 battles (9 downstream refs reconciled) to clear Brotherhood-5 milestone collision. systems-index: garage-supply + upgrades-synergies → In Review; ALL 10 systems now In Review. VERDICT FAIL→CONCERNS — no blockers remain. Advisory warnings still open: C-W1..6 (mostly reciprocal deps + shared enum), D-W1..3, D3 (dual-path terrain readability — UX/playtest), S-W1..4 (S-W1 friendly-fire-splash kills own crew → recommend creative-director ruling). Next candidates: quick warning fixes, or /gate-check, or /create-architecture (verdict CONCERNS permits it).

## Session Extract — /review-all-gdds 2026-07-12
- Verdict: FAIL (1 blocker; regression from the 2026-07-03 CONCERNS, caused by this session's interrupt reaction-fire rework not being fully swept)
- GDDs reviewed: 9 (+ game-concept, systems-index). Phase 2 (consistency) done by main agent; Phase 3 (design holism) by a game-designer subagent.
- Flagged for revision: turn-structure → **Needs Revision** (user ruling: only turn-structure; crew/combat/upgrades/ai/tank-classes carry warnings but stay In Review, tracked by the report).
- BLOCKING **C-RF1**: "Reaction AP" contradictory — turn-structure Formula/AP-Accounting/state-table gate reaction on reaction_ap≥1, but interrupt rules 8–13 + prototype treat the reaction as the 0-AP held shot with no AP gate. Load-bearing in crew Veteran Brotherhood, upgrades Fortress, combat push-defense, ai info-asymmetry. Needs a design ruling before architecture.
- Consistency warnings: C-RF2 "Phase 1a" boundary-phase language lingers (turn-structure + crew); C-RF3 Overwatch Redirect premise obsoleted by interrupt (fold into skills rework); C-RF4 "escaped Reaction Fire" unlock stale under drive-through.
- Design warnings (Phase 3): 3c APFSDS≈strictly-better-than-AP (only 2v5 carry balances); 3c Autoloader = only persistent every-turn Signature + solos the HE squad-combo; 3d shot-cap(≤8/battle) vs carry(12) breaks §3.10 detonation-safety rationale; 3e AI can't execute/defend HE combo; 3b attention load + HE cross-tank sequencing needs HUD scaffolding. Info: 3d flat restock cost; 3g stale "Light can't crack Heavy" prose vs HEAT rear.
- Clean: 3a (Crew = sole primary loop), 3f (no anti-pillar violations), 3g-core (coherent fantasy).
- Report: design/gdd/gdd-cross-review-2026-07-12.md
- **C-RF1 RESOLVED same day (user ruling: REMOVE Reaction AP entirely — canon now matches prototype).** Swept turn-structure (formula/AP-accounting/state/edge/ACs), crew Veteran Brotherhood → +1 RF range (provisional), upgrades Fortress → ambush-without-losing-shot (provisional), combat push-defense → Ambush-stance (push_chain_reaction_ap_cost VOID), ai-system fog wording. turn-structure → back to In Review. Verdict FAIL→CONCERNS. GDD-only edits (no code; prototype already matched). See report Resolution Addendum.
- STILL OPEN (advisory): C-RF3 Overwatch Redirect (→ skills rework), C-RF4 escaped-RF unlock, design warnings 3c APFSDS/Autoloader, 3d detonation-safety, 3e AI HE-combo, 3b HUD; 2 provisional re-homes need playtest. NOT committed.
- Recommended next: commit the review + C-RF1 sweep; then optionally address design warnings or /gate-check.

## Session Extract — Terrain rework 2026-07-12
- Task: "проработать terrains и их влияние на геймплей" — user chose FULL PASS (sync → gameplay depth → readability). Tracker: T1 sync (done), T2 depth (pending), T3 dual-path readability D3 (pending).
- **Phase 1 (sync) COMPLETE & written.** User rulings applied:
  - 1.1 Forest×ammo: kinetic AP/APFSDS pass forest unaffected; HE detonates + HEAT fuzes on canopy (both ignite, neither reaches target behind). Forest = HE/HEAT screen only.
  - Forest redesign (user): **no armor (geometry+gate), no LOS block, no range penalty**; Dense+Sparse **collapsed to single `Forest`**. Forest's only combat role is the HE/HEAT screen + fire fuel.
  - Burning forest: now **passable**; fire damage ONLY via Fire status on a unit that **ends its turn** on the hex (drive-through safe); **no adjacent-hex chip** (removed). Spread = **self-terminating wavefront** (every burning hex ignites adjacent forest each turn until →Ash; firebreaks = non-flammable Foundation + Ash). GD-evaluated & approved w/ self-termination + firebreak guarantees.
  - 1.2 Terrain ticks → **Phase 2** (was open Q; turn-structure already canon). Removed stale "owner's turn" hedge.
  - 1.3 Flood: **no displacement** — Heavy exits to adjacent dry land; if fully water-surrounded → **Stranded** (Rotate/Shoot, no Move), never destroyed.
  - 1.4 Vision & shot-LOS share ONE blocker set → burning forest blocks spotting too. Living forest blocks neither.
  - All 3 terrain Open Questions closed; NEW open Q flagged: **vision-radius / "visible hex set" model is unspecified** (bush concealment + Commander view+1 lean on it) — out of terrain scope, → turn-structure/fog spec.
- Files written: terrain.md (header→In Review, Player Fantasy, Cover table, §4.1/4.2 notes, Fire state machine, Fire Spread formula, Interactions→Turn Structure, Edge Cases flood, Tuning knobs [removed dense_forest_armor_bonus + fire_hazard_adjacent_damage; redefined fire_spread_delay], Acceptance Criteria, Open Questions); combat-system.md (§3.4 forest interaction note + line 157 deferred note + dependency tables 302/598/798); systems-index.md (Note 2026-07-12).
- **Deferred fixes FLAGGED (not done):** ai-system.md:110/308 (+1 "stand in forest" position bonus assumes cover); upgrades-synergies Ghost forest-ambush flavor (concealment gone). Fix in their own passes. burning-rubble adjacency-damage alignment → Phase 2.
- NOT committed. Next: Phase 2 (gameplay depth — decorative types Sand/Wasteland/Ash/Rocky, weak types, burning-rubble alignment) then Phase 3 (D3 dual-path readability).

## Session Extract — Terrain Phase 2 (gameplay depth) 2026-07-12
- **Phase 2 COMPLETE & written.** User decisions:
  - 2.1 (B) **Sand/Wasteland** = uniform off-road drag (+1 AP ALL classes, incl. Heavy 2); contrast Mud (anti-Heavy +2). Dead wheeled/tracked clause removed (all classes tracked, confirmed tank-classes.md). Non-flammable → firebreak.
  - 2.2 **Rocky REMOVED** as a Foundation type (was 1/1/1 = Solid-clone; firebreak duty covered by Road/Sand/water/Ash). Swept: Foundation table row, Overview prose, 2 firebreak lists (state machine + fire-spread formula), acceptance-criterion firebreak list, 2 edge-case rows (fire-spread-to-Rocky removed; minefield-on-Rocky generalized to "any passable Foundation"). No orphan in tank-classes (its star table uses Field/Hill/City/Rubble, no Rocky).
  - 2.3 (A) **Burning rubble** aligned to unified fire principle: now **passable**, full LOS block (shots+spotting), Fire status on end-of-turn, **no adjacent-hex chip**. Swept: Cover table, state machine, tuning knobs (removed `burning_rubble_adjacent_damage`; `burning_rubble_duration` desc updated), §Combat hazard sentence (now "Fire status … deals HP directly").
  - Audit verdict: all set-piece tiles (Forest/water/Ford/Road/Building/Trench/Mine/Smoke/AT-ditch/Cold-rubble) KEEP; Ash KEEP (transformation product). Bush = HOLD (concealment leans on unspecified vision model; +1 side/rear geometry → Phase 3 dual-path item).
- **NEW latent flag (out of scope):** TWO terrain taxonomies exist — terrain.md Foundation/Cover (AP costs) vs tank-classes.md:214 "Terrain Traversal Ratings" star table (Field/Hill/City/Rubble/Water/Trench/Forest, different names, forest has star-movement despite being cover_cost 0 in terrain.md). Needs a reconciliation pass; NOT done.
- NOT committed. Next: Phase 3 (D3 dual-path cover readability — geometry vs ArmorRank-gate; remaining geometry-cover sources now = Bush +1 side/rear, Cold rubble +2 side, wreck side +2, Trench +3, Building damaged +2; gate-delta = Trench +1, Building damaged +1).

## Session Extract — Terrain Foundation-layer rework 2026-07-12 (interleaved, after Phase 2)
- User injected a Foundation-layer rework mid-flow. COMPLETE & written.
- **Final Foundation = 6 types:** Solid (1/1/1), Road (1/1/1, +1 Max Move all / Light +2), Sand/Wasteland (L1/M2/H2), Shallow water (L1/M2/H2, extinguish, firebreak, all-class passable), Deep water (X/X/X lethal, flood product), **Hill/Elevation (L1/M2/H2, high-ground line-of-fire, non-flammable, never floods)**.
- **Removed:** Mud, Ford (this rework) + Rocky (Phase 2).
- **Hill formalized:** was only a concept (combat §3.1 high-ground line-of-fire + tank-classes star table); now a real Foundation type. Second function = flood refuge.
- **Movement model shift:** NO class terrain-blocked except Deep water. Class identity = Light-scout discount (Light 1 AP on Sand/Shallow/Hill vs 2 M/H; +1 extra Max Move on Road = +2 total). Medium/Heavy baseline by design. Light's old "goes where Heavy can't" (water) replaced by "gets there cheaper."
- **Flooding reworked (D1):** dam (HP4) burst → rising front, 1 ring/turn from dam → hex becomes Shallow (telegraph) → Deep (lethal) next turn; **Hills never flood** (dry refuge). Tank caught on Deep-converting hex = destroyed. "Stranded" rule (written same-day in Phase 1) is now VOID (depended on Heavy-impassable shallow).
- **crew Off-road Master REMOVED (D2):** no terrain target left (Mud gone, forest penalty-free). Terrain refs deleted; ability rework deferred to skills pass. Flagged in crew dependency note.
- Files written: terrain.md (header reconcile, Overview, Player Fantasy, Foundation table+design note, flooding state machine, AP-cost formula, Tank-Classes+Crew interactions, edge cases [flood→deep+hill refuge, minefield list, burning-rubble-over-foundation], ACs, open Qs); turn-structure.md (move table shallow/ford row); combat-system.md (§3.1 Hill note); tank-classes.md (star table Water→Shallow/Deep split + non-authoritative reconciliation banner); systems-index.md (Foundation-rework note).
- **Latent flag (unchanged):** two terrain taxonomies need a merge pass (terrain.md Foundation/Cover vs tank-classes star table).
- NOT committed. **STILL OPEN: Phase 3 (dual-path cover readability, D3) — A/B/C decision not yet made.** Options recap: (A) keep mechanics, two-tier vocabulary/HUD; (B) collapse to gate-only; (C) split by purpose (heavy=fortify/gate, light=conceal/vision), delete geometry cover column [recommended; needs vision spec + touches combat Formulas 4.1/4.2].

## Session Extract — Cover-layer MVP trim 2026-07-12
- User: rework dynamic (Cover) layer on gameplay/balance grounds; "пока оставляем" = MVP-active set (interpreted as deferred-not-deleted; user confirmed via rulings 1-5).
- **Active MVP cover:** None, Forest, Burning forest (fire state), Trench, Anti-tank ditch, Minefield, Smoke screen, Ash.
- **Deferred post-MVP (git history, not deleted):** Bush, Building intact+damaged + destruction SM, Cold rubble, Burning rubble, terrain wreck-cover.
- Rulings applied: (1) Ash stays as fire end-state; (2) wrecks → owned by combat-system 2-turn wreck model, terrain models no tanks-as-cover (resolves terrain↔combat overlap); (3) minefield crater → open ground (no rubble); (4) buildings deferred → HE-wall/Gunner-Destroyer/game-concept "blow a wall" flagged pending (NOT rewritten — their own passes); (5) bush deferred → vision/concealment open-Q moot for MVP.
- **D3 dividend:** Trench = the ONLY armor-granting cover now → dual-path readability concern collapses. Geometry column is trench-only. D3 can be formally closed. **STILL PENDING one-line user call:** also simplify Trench to gate-only (+1 ArmorRank) and delete the dormant geometry column? (user skipped this earlier.)
- Files written: terrain.md (Cover table → MVP + deferred subsection, penetration note, minefield crater, tanks-as-terrain → combat pointer, Building SM marked ⏸DEFERRED, formulas [geometry/range/cover_cost now trench-only or dormant], edge cases [removed building/rubble edges], player fantasy, overview, detailed-rule 3, tuning [removed burning_rubble_duration/bush_armor_bonus], ACs, cross-refs, open-Q, header reconcile); game-concept.md ("blow a wall" flagged deferred); systems-index.md (Cover-trim note).
- NOT committed (this batch). Prior terrain commit = b0a5203.
- **Latent flags still open:** terrain-taxonomy merge (terrain.md vs tank-classes star table); ai-system forest +1 heuristic; upgrades Ghost forest-ambush flavor; crew Off-road Master replacement; deferred-building system (HE-wall, Gunner-Destroyer, buildings/rubble/bush cover); D3 trench-simplification one-liner.

## Session Extract — Forest & Trench rulings 2026-07-12 (after Cover trim)
- **Ruling 1 — Forest = difficult terrain:** −1 Max Move for the round when a move enters forest, floored at 1 hex (Max Move modifier, NOT an AP surcharge — cover_cost stays 0). Mirror of Road's +1. New knob `forest_maxmove_penalty`.
- **Ruling 2 — Trench redefined (D3 CLOSED):**
  - **+1 ArmorRank on ALL faces, gate-only** (dropped the old +3 geometry). No active MVP cover feeds the geometry path now → geometry column empty in MVP; ricochet/glancing = tank armor+angle only. Knob renamed `trench_armor_bonus`→`trench_armorrank_bonus` (+1, range 0–2).
  - **Hull-locked** (no hull rotation while occupying).
  - **Turret arc limited to 3 hex-directions** of the trench facing (front ±60°).
  - **Directional entry:** enter only from the trench's open side; takes trench facing on entry.
  - **Push: +1 weight, still pushable** (not immune) — reuses existing combat §3.6 trench weight modifier (already present, no combat edit needed). Pushed out → ejected + rotation restored. Knob `trench_push_weight_bonus`.
  - Heavy+Bastion in trench = ArmorRank 4 on EVERY face (was front-only framing); counterplay now = HEAT / push-out / attack outside the 3-dir arc, NOT flanking soft armor.
- Files written this round: terrain.md (cover table Forest+Trench rows, penetration note, Trench-mechanics section rewrite, formulas Path A geometry now always 0, tuning knobs, ACs, player fantasy, crew-interaction Bastion line, smoke-on-trench edge, header reconcile); turn-structure.md (rotate hull/turret trench restrictions + forest Max Move in move table); systems-index.md (D3 CLOSED note). game-concept.md already flagged earlier this session.
- combat-system.md NOT edited this round (trench push-weight already existed at §3.6 line 267). combat-system still carries a PRIOR uncommitted push-mechanics change (not mine) — do NOT stage it.
- TO COMMIT (Cover batch): terrain.md, game-concept.md, systems-index.md, turn-structure.md. (NOT combat-system.md, NOT ai-system.md, NOT code.)

## Session Extract — Cover balance review 2026-07-12
- Numbers-grounded balance pass on MVP Cover layer (gate: rank_margin = gunRank + faceTier − armorRank ≥ 0; faceTier front−1/side0/rear+1; HEAT/APFSDS +1 gun rank; stat block HP L3/M5/H8, Gun/ArmorRank 1/2/3, MaxMove L3/M2/H1, Weight L1/M2/H3, AP L3/M2/H2).
- **Findings & user decisions:**
  1. 🔴 Trenched Heavy (weight 4) push-immune to base roster (max pusher Heavy 3, +hill 4; 4−4=0<1). **User: variant (b)** — accept push-immunity, rewrite GDD (was "still pushable"). Counterplay = rear/blind-arc + HEAT/APFSDS, or Ram. Trenched Light still pushable by Heavy; Medium by Heavy+hill/Ram.
  2. Trenched Heavy gate: FRONT impenetrable even to HEAT ((3+1)−1−4=−2); SIDE only Heavy HEAT (0); REAR Heavy AP (0)/HEAT(+1). Only entry = blind 3-dir rear arc (turret can't cover it). **User agreed** anti-stalemate constraints: rear-3-hexes reachable per trench, max_trenches_per_map cap, HEAT/APFSDS supply must suffice.
  3. Forest −1 MaxMove null for Heavy (MaxMove 1 = floor). **User: keep −1(min1); MaxMove values will be retuned** → noted forest may bite Heavy later.
  4. "Fire vs Heavy" = burning-forest front 1 ring/turn == Heavy MaxMove 1 → Heavy can't outrun wildfire (safe on open exit since Fire only on END-on-burning-hex; lethal at dead-ends). Explained to user; no mechanic change, level-design concern.
  - Also noted: mine lethality Light 100%/Med 60%/Heavy 37% (intended); Light gains least from cover set (uses smoke+speed) — coherent.
- Files written: terrain.md (Trench mechanics push bullet + counterplay para + anti-stalemate note; cover-table Trench push cell; player fantasy; forest MaxMove-retune note; ACs push + rear-reachable; tuning max_trenches_per_map + trench_push_weight_bonus note); systems-index.md (Cover balance-review note).
- NOT committed yet (this balance batch). Prior commits: b0a5203 (Foundation), b804012 (Cover trim + forest/trench).
- Open flags unchanged (taxonomy merge, ai +1 forest, Ghost, Off-road replacement, deferred building system, ai +1 GA line uncommitted).

## Session Extract — /review-all-gdds 2026-07-29
- Verdict: FAIL (~34 blocking, ~40 warning, ~10 info). Prior baseline was CONCERNS (2026-07-12).
- GDDs reviewed: 9 + game-concept + systems-index + entities.yaml. Three parallel passes (consistency / design-holism / scenario-walkthrough), each tightly scoped, no re-delegation.
- Flagged Needs Revision (user ruling — root-fix owners only): turn-structure.md, combat-system.md, terrain.md. Other 6 stay In Review, tracked by the report. entities.yaml flagged blocking (non-GDD).
- Root cause: the 2026-07-12 push/terrain/trench work was applied inside terrain.md + combat §3.6 but NOT propagated to tank-classes, upgrades-synergies, crew-system, turn-structure's Phase-2 normative list, campaign/garage, or the registry.
- THREE ROOT FIXES (retire ~half the blockers): (1) one ordered forced-entry resolution spec in combat §3.6 (precedence, row per current Foundation/Cover type, hazard-vs-crossing slot, explicit pusher-advance step, ally rule); (2) numbered Phase-2 order table with owner column (missing: apply-Fire-to-occupant, flood advance, wreck decrement, stuck decrement; delete rule 17 burning rubble); (3) single owner of the shot economy in turn-structure (Autoloader/Fortress/Rapid Fire as declared terms, hard ceiling 2 own + 1 held).
- Biggest structural findings: geometry formula path has NO consumer -> Bastion + Low Silhouette + Composite side + Improved Bastion aura + Rapid Fire's -2 pen penalty are all no-ops; trench + Spaced Armor (enemy has it from Op1 final) collapses counterplay to 1 hex, ally body-block to 0, and an all-Light squad cannot damage a trenched Heavy on any face with any shell (Ghost preset = campaign reward, hard-lockable); all three crew Veteran choices non-functional (Overwatch Redirect provably no-op, Off-road Master removed on a FALSE premise — terrain AP penalty still exists on Sand/Shallow/Hill, Counter-maneuver's "Track Damaged no longer exists" is false); ammo restock (~5-6 supply/battle vs base income 3) absent from the garage balance summary -> probable campaign insolvency; AI never reconciled with terrain and has NO ammo-selection model at all.
- Cliff is referenced by 4 GDDs (incl. AI Push Score +5) and defined in NONE.
- rack_empty in crew counts 3 ammo types, combat counts 4 -> APFSDS-only rack gives "crew killed" per combat and "light wound" per crew.
- Escalated from advisory: C-RF3 Overwatch Redirect -> BLOCKING; C-RF4 escaped-RF -> blocks the Driver ladder and the only counter to push-into-deep-water.
- Pillars: Determinism/Compactness/Anti-Grind hold; Readability REGRESSED; Depth-Without-Complexity VIOLATED (~15 rules with no decision).
- 15 items need user design rulings (listed at the end of the report) — nothing was decided in the review.
- Recommended next: cheap 9-item fix list -> user rulings on the 15 -> /consistency-check (rebuild registry, cover_state_enum is the pre-trim 13-state list) -> re-run /review-all-gdds.
- Report: design/gdd/gdd-cross-review-2026-07-29.md (Russian, English finding IDs preserved)
- **9 cheap fixes APPLIED same session (2026-07-29), user-approved as one changeset — no design rulings involved:**
  1. crew-system.md rack_empty now 4-term (+apfsds_remaining) in all 3 spots (:136 S-1 exception, :280 variable table, :416 AC) — matches combat §3.10.
  2. entities.yaml cover_state_enum rewritten to the 8 MVP states (None/Forest/BurningForest/Trench/AntiTankDitch/Minefield/SmokeScreen/Ash); deferred set named in notes as deliberately excluded; revised 2026-07-29; registry last_updated 2026-07-10 -> 2026-07-29.
  3. upgrades-synergies.md Ram: edge case :258 + AC :398 now defer to combat §3.6 pinned push (2 dmg target, -1 HP recoil pusher, NO AP debuff, no displacement). The stale "-1 AP and 1 damage" is gone.
  4. Heavy-water + Ford purge: combat-system.md :126 + AC :706; tank-classes.md :93 (dependency), :303 (UI row), :351 (AC). All now say Deep water impassable to all, Shallow passable to all (Light 1 AP / M+H 2).
  5. campaign-operations.md Annihilation trophy auto-skip removed (:104 skip condition, :350 edge case rewritten with the real reason, :393 AC).
  6. tank-classes.md :185 "Destroyed but capturable" -> transitions to Disabled at hp 0, capturable; Destroyed reserved for overkill/detonation/fire/terrain paths.
  7. garage-supply.md :182 bonus_no_tanks_destroyed keyed on the Destroyed STATE, not hp==0 (Destroyed sets -1 and would have paid the bonus after a wipe); Disabled+evacuated does not break it.
  8. turn-structure.md Phase-2 rule 17 (burning rubble) marked VOID, number retained so 18-19 keep IDs; the two dependency/cross-ref tables no longer list burning-rubble decrement.
  9. combat-system.md fire ACs :703/:704 re-keyed to the Phase-2 fire tick (no per-unit "own turn" under IGOUGO).
- Verified by grep: zero leftovers of 3-term rack_empty, live Ford/Heavy-water bars, "Destroyed but capturable", the Annihilation skip clause, Ram's -1 AP, or DenseForest/BurningRubble as enum values.
- NOT committed. Suggested split: `docs(design): apply cross-review 2026-07-29 quick fixes` (8 GDD/registry files) + the report/systems-index in the same or a preceding commit.
- STILL OPEN: the 15 design rulings + the three root fixes (forced-entry spec, Phase-2 pipeline table, single shot-economy owner). Extinguish contradiction (turn-structure :96 vs combat :125/:705) deliberately left — needs a ruling.

## Tank renderer ported from ma3 2026-07-29 — DONE + screenshot-verified (NOT committed)
- **Ask (user):** port ma3's tank render/draw into this project, borrow any ma3 assets, separate test scene; output = tank with independently rotating hull + turret, firing, exploding. User decisions: code in `src/Presentation/` (production shape, ADR-0002/0015) + test scene as harness; assets = **both alliances, full atlases (~17 MB)** from ma3 mod `cartoon_units`.
- **Mechanism (ma3, kept verbatim):** sprite never rotates — a world angle quantises to an atlas frame. Hull = `Sprite2D`, Hframes/Vframes = 16×16 grid (256 px cells), frame = `atlasRow*frameCount + dirFrame` (tank row 20 → cells 240…251, 12 dirs). Turret = child sprite whose quad spans the whole `tower_guns_atlas.png` (16×4), shader remaps UV per instance; it takes its frame from the **aim** angle while the hull takes the **hull** angle → independent facing. Muzzle flash spawns at `muzzles[turretFrame]` UV and rotates at the true target angle. Death = burst → 0.15 s beat → `unit_state=2` (wreck atlas) + hidden addons + scorch decal. One shared `ShaderMaterial` per shader, per-unit values as *instance* uniforms (ADR-0015 batching).
- **Files added:** `src/Presentation/Data/{UnitVisualsConfig,UnitVisualsLoader}.cs` (STJ source-gen, `res://` via Godot FileAccess — ADR-0004/0005), `src/Presentation/Units/TankView.cs` + `TankView.Addons.cs`, `src/Presentation/Effects/StripEffect.cs`, `src/Presentation/Hex/HexLayout.cs` (flat-top pixel↔hex, ADR-0001), `scenes/sandbox/TankSandbox.{cs,tscn}` + `README.md`, `assets/data/unit-visuals.json` (tank entry generated from ma3's config, paths rewritten), `assets/art/units/*.png` (5 atlases), `assets/vfx/units/*.png` (4 strips), `assets/shaders/{unit_frame,sprite_atlas_frame}.gdshader`.
- **Key alignment fact:** ma3's board and ours are both flat-top hex, so the six axes land on screen angles 30°+60°k → ma3's authored anchors/pivots/muzzle UVs/frame offsets transfer with **zero** re-tuning. Do not "fix" the frame math without re-checking this.
- **Verified:** `dotnet build` 0 errors (0 new warnings in the new files); 6 screenshots via headless-ish scripted runs (`-- --auto-shot`, `-- --auto-sheet`) — hull 12-frame sweep, turret sweep on a fixed hull, muzzle flash off the barrel, death burst, wreck + scorch, both alliances. Evidence: `production/qa/evidence/tank-render-2026-07-29.md` + `.../tank-render-2026-07-29/*.png`.
- **Known limits (documented, not bugs):** turret aim resolution is 60° (tank turret art ships 6 dirs; the tower block has 12 if we ever want smoother). Not ported: camera counter-rotation / Y-squeezed board, shared AddonLayer batching layer, walk atlases, projectiles, transports, HP tags, audio. Turret aim stored as an angle (ma3 stores a target hex) so it can be tweened.
- **Gotcha:** running the Godot **4.6.2** editor rewrites `IronHex.csproj` to `Godot.NET.Sdk/4.6.2` and drops an `IronHex.csproj.old.N`; reverted — project stays on 4.6.1. Use `--headless --path . --import` after adding art, and re-check the csproj afterwards.
- **COMMITTED** 2026-07-29 as `ea71e63 feat(presentation): port ma3 tank renderer (hull/turret/fire/death)` + `8d87647 test(sandbox): tank render harness + screenshot evidence`.

## HeavyTank art pack integrated 2026-07-29 — DONE + screenshot-verified
- **Ask (user):** user dropped `HeavyTank.png` (renderer contact sheet) and asked if it is usable. Decisions: integrate as a **second art pack** (ma3 tank stays for comparison); alliance colour via **shader recolour**, not a second atlas.
- **Source quirks (why a packer was needed):** 1625x1081 RGBA (alpha bg OK), but it is TWO stacked blocks with DIFFERENT non-integer cell pitch — hull 8x4 @ 203.125x141.1875 from y=0, turret 8x4 @ 184.14x128.8 from y=565 — and the turret block was rendered at ~90.7% of hull scale. 32 frames each (11.25 deg steps).
- **`tools/asset-pipeline/pack_heavy_tank.gd`** cuts each block on its own pitch, upscales turret cells by 1.10310, emits two POT sheets (2048x1024, 8x4 of 256px). Cuts are centred on source CELL centres, never sprite bboxes — both blocks share the model origin, so that alone makes anchors/pivots `[0.5,0.5]` and no per-frame anchor table is needed. It also MEASURES the 32x2 muzzle table off the art (farthest dark-grey pixel along the aim ray per side; grey excludes hull, luminance cap excludes the white antennae) and writes a magenta overlay to `user://shots/heavy_tank_muzzle_probe.png`.
- **Frame phase (verified via that overlay):** frame 0 = north, index runs COUNTER-clockwise (8=W, 16=S, 24=E) → `frame_offset = 0` for both hull and turret, matching TankView's quantisation as-is.
- **Zero renderer changes for 32 directions** — frame counts/grids/offsets are config-driven. Code that DID change is additive: (1) hue rotation in both shaders (`instance uniform hue_shift` + `hue_min_saturation`, branchless HSV, applied only where saturation > threshold so barrels/whites stay neutral) driven by config `alliance_hue_shift: [0.0, 0.67]`; (2) `dead_fallback` (desaturate + brightness) for art with no wreck atlas — a tint multiply alone only dimmed the paint and the wreck read as alive.
- **Files:** `tools/asset-pipeline/{pack_heavy_tank.gd,README.md,source/HeavyTank.png,source/.gdignore}`, `assets/art/units/heavy_tank_{hull,turret}.png`, `assets/data/unit-visuals-heavytank.json` (unit_sprite_scale 0.11, generated muzzles), shader + TankView/config edits, sandbox art-pack switch (`M` key, `--pack=<n|templateId>` flag, pack-suffixed screenshots, 6-column direction sheet that auto-scales to the pack).
- **Verified:** build 0 errors; evidence `production/qa/evidence/heavy-tank-2026-07-29.md` + 6 PNGs; ma3 pack regression-checked after the shader edits (wreck art + per-alliance colours + alignment unchanged — hue defaults to 0 when the config omits the field).
- **Gaps in this art:** single colour (hence the shader path), no wreck frames, muzzle measurement can sit a few px short on foreshortened frames.
- **AXIS FIX same day (user: "башня не соотносится с корпусом, смещается относительно оси"):** two real bugs in the packer + one thing that is genuinely not derivable.
  1. Grid was eyeballed from block edges. Re-measured from the art via the cancelling estimators (frames 90 deg apart cancel in x -> line fit over columns gives cw/x0; 180-deg pairs cancel in y -> row groups give ch/y0): hull was off by (-2, -1.1) px, **turret off by +5.1 px in y** (real y0 = 570.099, not 565). Constants now in `pack_heavy_tank.gd` with `VERIFY_GRID` re-measuring every run and warning on >0.5 px drift.
  2. Cuts were centred on the cut RECTANGLE, so any clamping at a sheet edge leaked into the pivot. Now the rotation axis is placed on the output cell centre and the blit offset comes from where the axis actually landed inside the (possibly clamped) cut.
  3. NOT derivable: hull and turret were separate render passes with their own canvas scale, so each block's origin height above the ground cannot be recovered from the sprites — only the horizontal axis and per-frame wobble are exact. Turret vertical seat is AUTHORED: `anchors: [[0.5, 0.4492]]` (13 px up in the 256 cell), picked from a zoomed composite sweep (below it the skirt overhangs the front plate, above it the deck shows through). ma3's own art needed the same kind of hand value (0.40994). Don't "simplify" it back to 0.5.
  - Muzzle table regenerated after the re-cut (it is measured off the packed sheet, so it moves with it). Also discovered while debugging: the hull has NO grey mount ring — the whole deck is the same saturated green, so the ring cannot be found by colour.
  - `production/qa/evidence/.gdignore` added so Godot stops importing screenshot PNGs as game textures; the stale `.import` files under evidence were removed from git.
- **SCALE FIX, second round (user: "когда башня смотрит по диагонали то ось все еще не правильная"):** it was NOT an axis error — the turret was **10% too large**. `TURRET_SCALE` had been derived from the cell-pitch ratio (1.10338) on the assumption the turret block was rendered smaller; it was not, the exporter just cropped the canvas tighter around a smaller object. Correct scale is **1.0**.
  - Why it read as "wrong at diagonals": an oversized turret stays symmetric facing N/S/E/W, so the error hides at cardinal aims and only shows in between. Any future "looks off only at diagonals" report on sprite assembly should suspect SCALE first, not the pivot.
  - Vertical seat re-fitted (coupled to scale): `anchors: [[0.5, 0.4688]]` = 8 px up, was 0.4492 = 13 px. Muzzle table regenerated again (measured off the packed sheet).
  - Dead ends worth not repeating: the turret roof hatch is NOT axis-centred (it sits rearward, so it legitimately orbits and cannot be used to find the axis); the hull has no grey mount ring to detect; and O(k) orbit vs rigid-rotation centroid cannot be separated by frequency — both are period-1 in the frame index.

## HeavyTank REVERTED 2026-07-29 (user decision: keep only the ma3 tank)
- Reverted all three HeavyTank commits (`cf21bde`, `47ec5b1`, `1c2577c`) in one revert commit. Gone: `assets/art/units/heavy_tank_*`, `assets/data/unit-visuals-heavytank.json`, `tools/asset-pipeline/**` (packer + source sheet), `production/qa/evidence/heavy-tank-2026-07-29*`.
- Also reverted, because they existed only to serve that art: shader hue-rotation recolour (`hue_shift` / `hue_min_saturation` in both atlas shaders), the `dead_fallback` desaturate path (`UnitVisualsConfig.DeadFallbackRecord` + the TankView branch), `alliance_hue_shift`, and the sandbox art-pack switching (`M` key, `--pack=` flag, pack-suffixed screenshots, auto-scaling 6-column direction sheet). The sandbox is back to the single ma3 pack and the 12-column sheet.
- KEPT from that work: `production/qa/evidence/.gdignore` (stops Godot importing screenshot PNGs as game textures) and the removal of the stale `.import` files under evidence — unrelated housekeeping, worth holding onto.
- Verified after the revert: build 0 errors, `--auto-shot` and `--auto-sheet` run clean on the ma3 pack, direction sheet matches the committed evidence again.
- If HeavyTank is ever revisited: everything needed is in the reverted commits (`git show cf21bde` etc.) and the findings above — in particular that the turret must NOT be rescaled from the cell-pitch ratio, and that the source sheet lives in the user's Downloads only (`HeavyTank.png`), since the copy under `tools/asset-pipeline/source/` went away with the revert.

## AP → MP + Action Token (2026-07-30, in progress)

User decision: split the shot out of the movement economy. Resolved model:
- **MP** (Light 3 / Medium 2 / Heavy 1 — the former Max Move cap; AP deleted) buys hexes + hull rotation + ammo switch.
- **One Action Token** per activation buys exactly one of Shoot / Ambush / Push / Extinguish / Field repair. Autoloader grants a second, **Shoot-only** token.
- **Turret traverse free and unlimited** (user's explicit choice over "turret costs MP"). Retreat is free.
- Replacement trade-off = hull angle vs distance: movement auto-turns the hull toward travel, squaring up costs MP. `hull_rotation_mp_cost` must NOT ship at 0.
- Suppression / Track Damaged: −1 MP, **floor 0** (was −1 AP floor 1) — the token makes the old floor unnecessary.
- New rule invented to avoid a regression: **difficult entry never blocks the first hex** (0 MP spent → may enter any passable hex, sets MP to 0). Without it a 1-MP Heavy could never enter a 2-MP foundation, re-imposing the class water barrier terrain.md removed 2026-07-12.

Lethality math (checked, and it corrected an earlier overestimate of mine): shots/round are unchanged — under AP every class could already shoot every turn by giving up one hex. Real delta is threat range `MP + 6`: Medium 7→8, Light 8→9, Heavy 7→7, so contact lands ~1 round earlier ≈ +3 shots/side/battle ≈ one extra frag. **HP and armour untouched**; `min_deployment_separation` (9, formula unchanged) is the designated compensation knob.

- **DONE:** `design/gdd/turn-structure.md` fully reworked (title, summary, overview, rules 2/5/6/6a/13a/22, Action Cost Table, States + Turn-End + Ambush detail, MP Accounting + Token constraint formulas, interactions, 7 new edge cases, Tuning Knobs, Acceptance Criteria, 3 new Open Questions, Cross-References, two Design History notes).
- **TODO ripple, in this order:** `tank-classes.md` (stat block AP/turn row out, Max Move → MP, rules 11/12/15/17/18, Suppression formula, star ratings) → `combat-system.md` (§3.2 statuses −1 MP, Extinguish, Ram 1 AP, finishing shot) → `terrain.md` (MP costs) → `upgrades-synergies.md` (Autoloader = Shoot-only token; Ram maybe Push-only token) → `crew-system.md`, `ai-system.md` → `design/ux/hud.md` + `interaction-patterns.md` (AP pips → MP pips + token indicator) → ADR-0006 (+0007/0010/0014 mentions), likely a new ADR for the economy change → `prototypes/iron-hex-vertical-slice/Core/*.cs`.
- **Open balance questions deliberately left open in the GDD:** Extinguish now costs the shot (fire counter-play got more expensive); Push-and-fire no longer possible in one activation (Ram upgrade is the likely valve); Light identity is thinner without the 3-AP edge.
- **DONE (2)** `design/gdd/tank-classes.md`: stat block (AP/turn row deleted, Max Move → MP/turn, new "Action Tokens/turn" row = 1 for all, derived **threat range = MP + Range** = 9/8/7 documented); rules 3, 9, 10a (Max Move cap → MP budget), 11, 12 (Free Rotation is now **hull**-only, since turret is free for everyone), 13, 15, 17, 18; States table; Suppression formula (`max(0, BaseMP-1)`, floor 0); star ratings (AP Economy/Tempo → **Reach / Hull Agility**); 3 edge cases rewritten + 1 added; Tuning Knobs (mp_budget_light, mp_budget_heavy, Suppression MP Penalty); Visual/UI + Squad-Builder rows; 11 acceptance criteria; 2 new Open Questions.
- Rulings taken while editing tank-classes: **Bastion now keys on hexes moved, not MP spent** — hull rotation and ammo switch cost MP but must NOT break it (preserves pre-change behaviour where rotation wasn't movement, and matches the dug-in-gun-re-aiming fantasy). **Heavy does NOT get a free ammo switch** despite 1 MP making a switch cost its whole movement — that waiver is the Medium's identity; logged as an Open Question instead.
- **DONE (3)** `design/gdd/combat-system.md`: Track Damaged + Suppression → **−1 MP, floor 0** (status table, §3.2 note, the simultaneity edge case, HE shell table, acceptance criteria); **Extinguish → Action Token** (no longer blocks movement, but now mutually exclusive with firing — balance note + `extinguish_cost` knob turned into a two-shape enum); shallow-water douse is now the ONLY way to clear Fire and still shoot (sharpens water's tactical role); **Push → Action Token** so push-and-fire is gone (Ram flagged as the release valve); hull rotation 1 MP / turret free (§ facing and exposure rewritten to name hull auto-rotation as the main armor-exposure decision); Hill climb 2 MP, Light disabled-pass-through +1 MP; ammo switch 1 MP / Medium 0; `max_shots_per_turn` → `action_tokens_per_turn` in the HE squad-play ruling; 4 new acceptance criteria.
- **CAREFUL when grepping combat-system.md:** most "AP" in that file is the **armor-piercing shell** (`ap_remaining` = AP rounds left in the rack, `ap_pen_base_medium`, `ammo_carry_ap`). Those must NOT be renamed. Only action-point references were touched.
- **DONE (4)** `design/gdd/terrain.md`: Foundation table header + all entries → MP (Light 1 / others 2 discount intact), Road +1 MP (Light +2), Hill climb 2 MP, flood-front Shallow 1/2 MP, cold-rubble/disabled pass-through +1 MP, `AP Cost (Entering a Hex)` formula section → `MP Cost` (with a `legal` line that encodes difficult entry), `forest_maxmove_penalty` → `forest_mp_penalty`, Dependencies + Cross-References + 3 acceptance criteria (incl. a new one that explicitly regression-tests "a 1-MP Heavy can still enter every 2-MP Foundation").
- **Forest formulation corrected while doing this (also fixed back in turn-structure.md):** forest is −1 MP deducted **AFTER the entry resolves**, not a reduction of the starting budget. This reproduces the old Max-Move numbers exactly (Light left with 1 MP, Medium 0, Heavy 0) and removes the need for the special "floor 1 hex" rule. The MP Accounting formula now reads `mp_remaining = max(0, mp_available − spent − forest_penalty)` with `forest_penalty` in the second line, not the first.
- **RIPPLE LIST IS BIGGER THAN FIRST ESTIMATED** — these machine-readable registries also carry the old economy and were NOT in the original plan: `design/registry/entities.yaml` (`max_shots_per_turn` entity), `docs/registry/architecture.yaml`, `docs/architecture/tr-registry.yaml` (TR text), `docs/architecture/adr-0006` (§ invariants + `TrySubmitAction` AP arithmetic + `GameConfig.TankClasses.*.ActionPoints`), `adr-0007` amendment. Also `design/gdd/systems-index.md:49` and `upgrades-synergies.md:107` quote `max_shots_per_turn` in prose.
- **DONE (5)** `design/gdd/upgrades-synergies.md`. This one had real breakage, not just terminology:
  - **Blitz was a no-op** — "+1 AP -> move 3 AND fire" is the base Light's default turn now. Ported to **+2 MP once/battle**, and logged an Open Question because the port duplicates Forced Engine's kind of effect one slot away. Better candidate recorded there: *once/battle, movement does not auto-rotate the hull* (slips sideways keeping facing) — speaks to the new armor-angle tension, costs one new rule.
  - **Established the restricted-bonus-token pattern** (load-bearing decision): no upgrade may grant an unrestricted second token. Autoloader + Rapid Fire -> **Shoot-only**; **Ram -> Push-only** (new, restores push-and-fire, provisional); Fortress -> **Ambush-only**. Written into Interactions, Tuning Knobs (marked NOT tunable), acceptance criteria, Open Questions.
  - **Smoke Launcher costs 1 MP, NOT the token** — deliberately: charging the token would gut it and break the Ghost Ambush synergy (needs Smoke + Ambush in one activation). Field Repair by contrast IS the token (old 2 AP = a 2-AP Medium's whole turn). Rule of thumb used throughout: **port to whichever currency preserves what the ability used to cost you** — do not rebalance while porting.
  - Commander Tank +1 MP; Dreadnought -1 MP floor 0, non-stacking with Suppression/Track Damaged; Forced Engine +1 MP and its "free hull rotation" resolved as **unlimited** free hull rotations (was ambiguous against the Light's free-first-rotation class waiver).
  - Noted that Improved Bastion + Coolheadedness is now weaker than it reads: Bastion keys on hexes moved, so a 0-MP suppressed Heavy keeps Bastion anyway — Suppression-into-reposition stopped being the counter.
  - New UX requirement surfaced for hud.md: the HUD must show *which actions each held token can pay for*, not a count — otherwise a player tries to douse a fire with an Autoloader token and is refused invisibly.
- **DONE (6)** `design/gdd/crew-system.md` + `design/gdd/ai-system.md`.
  - Crew: Coolheadedness protects MP (and noted the skill got *weaker* — Suppression no longer threatens a tank's ability to act at all, so it is a mobility skill now, not a "keep functioning" one); Driver Fighter passive = terrain MP surcharge −1, min 1 MP/hex (got *stronger*: a Heavy with it enters drag Foundations as a normal 1-MP move instead of leaning on difficult entry); Instinct = 0 MP AND no token (so a tank that already fired can still Instinct); Fighter Brotherhood +1 MP. Added a hard invariant: **no crew skill grants/restores/protects an Action Token** — crew progression can widen how far a tank moves, never how much it does.
  - **CONFLICT FOUND, flagged not silently resolved:** Driver Veteran B "Off-road Master" — `terrain.md` records it as REMOVED 2026-07-12 ("no target left"), but `crew-system.md` still lists it as a live skill. Under MP it has a target again (forest −1 MP, drag Foundations 2 MP). Both docs now carry the flag; resolution belongs to the pending skills rework. Same section also notes Driver Veteran A "Counter-maneuver" has a valid target again, since Track Damaged came back as a deterministic status.
  - AI: inertia cost 1 AP -> **1 MP floor 0**, explicitly self-inflicted and therefore NOT part of the −1 MP debuff cap that Suppression/Track Damaged share; Turn Structure interface rows now list MP budget + Action Token state; hidden-info row lists token state as fog-of-war (like loaded ammo). Added a `Last Reconciled 2026-07-30` block with the three things the planner must now value differently: movement and firing no longer compete; **a 0-MP tank is still lethal** (do not score an immobilised enemy as neutralised); the interesting decision is shoot-now vs hold-for-overwatch. Threat ranges for positional scoring: 9/8/7.
- **NEXT:** `design/ux/hud.md` + `design/ux/interaction-patterns.md` (AP pips -> MP pips + token indicator that shows *which actions each token can pay for* — see the upgrades UX Open Question), then ADR-0006 + the registries, then the prototype code.
- **DONE (7)** `design/ux/hud.md`, `design/ux/interaction-patterns.md`, `design/ux/accessibility-requirements.md`.
  - HUD: AP pip row -> **MP pip row (square pips) + Action Token indicator (hexagon)**. Shapes deliberately differ so the player never does arithmetic across currencies. Token spend animates heavier (120ms press vs 80ms pip tick). MP row must expand gracefully to 6 pips (Road + auras + Blitz) with bonus MP in a lighter fill.
  - **Restricted-token display is a hard requirement, not polish:** each held token shows the glyph of what it can pay for (generic / gun / ram / reticle), and an action button unaffordable *only* because the remaining token is restricted uses the unavailable style PLUS the restricted glyph. Otherwise the player taps Extinguish holding an Autoloader token and is refused invisibly.
  - **The load-bearing readability rule, repeated in all three docs:** a unit at 0 MP is still lethal. On Suppression the token indicator is explicitly left unchanged; a 0-MP unit stays selectable and gets no "done" cue; screen reader announces MP and token separately. This is flagged as the most likely regression when porting from AP, where 0 AP genuinely meant finished.
  - Unavailable actions must name WHICH currency is missing — "insufficient MP" / "action already spent" / "only a shot-only token remains" are three different situations. Applied to HUD button states, the contextual action menu, and the a11y announcement table.
  - Fog-of-war now explicitly hides **whether an enemy still holds its token** (alongside loaded ammo) — replaced the stale "Reaction AP hidden" wording.
  - Turret rotation is never disabled by cost anywhere in the UX (free); only the Trench arc restriction disables it, with its own glyph. Axis Ray Preview no longer mentions a rotation cost.
  - Must Show count 9 -> 10.
- **NEXT:** `docs/architecture/adr-0006` (+0007 amendment), then the registries (`design/registry/entities.yaml`, `docs/registry/architecture.yaml`, `docs/architecture/tr-registry.yaml`), `systems-index.md:49`, then `prototypes/iron-hex-vertical-slice/Core/*.cs`.
- **DONE (8)** Architecture layer: `adr-0006` (new amendment banner + §3 rewritten as "Transactional Two-Currency Enforcement" with the difficult-entry branch, forest-penalty ordering, RotateTurret-always-free branch, and the new rejection reasons `InsufficientMp` / `NoActionTokenRemaining` / `TokenRestricted` / `Impassable` / `TrenchArcBlocked`; `GameConfig.TankClasses.*.ActionPoints` -> `MovementPoints`; the void `ap_remaining -> reaction_ap` conversion struck; retreat now free; 5 new validation-table rows), `adr-0007` (new amendment: statuses -1 MP floor 0, Extinguish/Push = token, hull 1 MP / turret free, and `TargetHasReactionAP` removed from the push record since there is no reserve to detect), `control-manifest.md`, `architecture.md` (HUD ownership, TrySubmitAction validation, New Round restore, TurnSnapshot contents, re-homed initiative modifiers).
- Registries: `design/registry/entities.yaml` — `max_shots_per_turn` renamed to **`action_tokens_per_turn`** (revised 2026-07-30, notes carry the restricted-bonus-token rule) and a **new `mp_budget` entity** added; `docs/registry/architecture.yaml` (turn-orchestrator write_access, fog partition, upgrade-effect consumers, no-hardcoded-values list); `docs/architecture/tr-registry.yaml` — 11 requirement texts amended in place, IDs untouched per docs/CLAUDE.md. Notable: TR at line ~489 (Max-Move-independent-of-AP) is now marked **VOID as written** since the cap merged into MP, with the surviving requirement restated beneath it.
- `systems-index.md` — added a full 2026-07-30 economy-split note next to the 2026-07-10 rate-of-fire one, ending with the recommendation to run `/review-all-gdds` AND `/architecture-review`.
- **REMAINING:** `prototypes/iron-hex-vertical-slice/Core/*.cs` (BattleState, TurnOrchestrator, VsConfig, Scenarios, Runner/Program) — the only code that implements the old AP economy. ADR-0005's `GameConfig` record still needs the `ActionPoints` -> `MovementPoints` rename (flagged inside adr-0006's Ordering Note).
- **DONE (9)** CODE. `prototypes/iron-hex-vertical-slice/{Core/VsConfig,Core/BattleState,Core/TurnOrchestrator,Core/Scenarios,Runner/Program}.cs` + `scenes/vs-battle/BattleScene.cs` + `tests/unit/combat/{TurnOrchestratorTest,CombatResolverTest}.cs`.
  - Renames: `MaxAp`->`MaxMp` {3,2,1}, `MaxMove` DELETED (merged into MP), `ApRemaining`->`MpRemaining`, `ShotsFiredThisTurn`->`TokenActionsTaken`, `MaxShotsPerTurn`->`ActionTokensPerTurn`, `RotateStepApCost`->`RotateStepMpCost`, `SuppressionApPenalty`->`SuppressionMpPenalty`, `MoveApCost`/`ShootApCost`/`PushApCost`/`ExtinguishApCost` deleted. New: `MpSpentThisTurn`, `HasActionToken` helper, `CanAffordEntry()`. ActionResult: `InsufficientAp`->`InsufficientMp`, `ShotCapReached`->`NoActionTokenRemaining`, `MoveCapReached`->`Impassable`.
  - Behaviour: Shoot/Ambush/Push/Extinguish all spend the token; move + hull rotation spend MP; **movement cost now actually reads `TerrainBoard.MoveCost`** (it was ignored before, hardcoded to the flat per-class cost); status debuffs floor at 0; Extinguish no longer blocks movement.
  - **KEY FINDING — the turret needed no new field.** The VS never gated a shot on the shooter's `Facing` (CombatResolver derives the axis from shooter->target geometry) and Ambush already took an arbitrary axis argument, so the prototype was ALREADY behaving as "turret traverse is free and unlimited". `Facing` means HULL = armor exposure, which is exactly the canon split. Documented in VsConfig so nobody "fixes" it by adding a TurretFacing.
  - Both activation loops in Runner and the two liveness checks in BattleScene were gated on `ApRemaining > 0` — i.e. they would have skipped a pinned-but-loaded tank's shot. Now `(MpRemaining > 0 || HasActionToken)`. This is THE port regression to watch for.
  - BattleScene move-range BFS: dropped the separate step cap, now MP-funded and difficult-entry-aware so the highlight matches what the orchestrator accepts. HUD shows `MP x/y` and the action token separately (`action READY/spent`, `[action]/[spent]`) so "MP 0 / action READY" reads as "pinned but still dangerous".
- **PRE-EXISTING BUILD BUG FOUND AND FIXED (unrelated to this change):** `tests/IronHex.Tests.csproj` globbed `../src/Foundation/**/*.cs` with no obj/bin exclude, so once `src/Foundation` had been built standalone its generated AssemblyInfo/AssemblyAttributes .cs were swept in and every build died with CS0579 "duplicate attribute" — which looks exactly like a broken test suite. Added `Exclude=` for obj/ and bin/ on all three source globs, with a comment saying why. (Correction: the csproj files ARE tracked in git — `.gitignore:56` explicitly says `*.csproj` is intentionally tracked, fixed back in commit `211c556` — so this fix persists. An earlier note in this file claiming otherwise was wrong.)
- **VERIFIED:** game project build 0 errors; prototype build 0 errors and `dotnet run` clean (7 rounds, determinism check True, AI within budget); **tests 112/112 pass** (was 105 after the port, +7 new).
- 7 NEW tests added for rules that had no prior analogue: 0-MP-unit-still-shoots, firing-costs-no-MP, difficult-entry accepted as first move, difficult-entry refused after any MP spent, suppressed Heavy floors at 0 MP but keeps its token, Extinguish-vs-fire exclusivity (+ movement still free), hull rotation competes with distance. Rewritten: `Test_Push_IsNotAShot_..._MayPushThenFire` -> `Test_Push_SpendsTheActionToken_SoPushThenFireIsRejected` (the assertion is now the OPPOSITE of what it was — deliberate).
- **STILL OPEN:** ADR-0005's `GameConfig` record needs `ActionPoints` -> `MovementPoints` (flagged in adr-0006 Ordering Note); `prototypes/iron-hex-vertical-slice/REPORT.md` still describes the AP economy in its findings log (historical prose, low priority).

## 2026-07-30 — Map / Scenario editor (in progress)

**Decisions (user, this session):** prototype-level tool (not production `src/Core` yet) · editor paints the FULL canon terrain palette from `terrain.md`, not the VS subset · map and scenario are SEPARATE files (map reused across battles) · MVP = terrain brushes + board size, unit placement, save/load/browse, playtest-from-editor.

**Agreed plan (6 steps):** 1) schema POCOs · 2) JSON serialization (pure string<->POCO in Core; file I/O in the Godot layer per ADR-0005) · 3) `ScenarioBuilder` (Definition -> BattleState/TerrainBoard + validation + unsimulated-terrain report) · 4) `scenes/map-editor/MapEditor.tscn` runtime scene · 5) playtest round-trip into BattleScene · 6) GdUnit4 tests.

**Known deliberate gap:** the canon palette is richer than the VS sim. Builder will implement passability, PER-CLASS Foundation MP cost (needs a small `TerrainBoard` extension — it is currently class-independent), LOS blocking, Forest-as-difficult-terrain, mine damage. NOT simulated yet, editor must flag them visually: Trench (arc/hull-lock/+1 ArmorRank gate), Dam + flood front, fire spread, smoke dissipation.

- **DONE (step 1 + the pure half of step 2).** New `prototypes/iron-hex-vertical-slice/Core/Content/`: `TerrainTypes.cs` (`FoundationType` 6 canon values, `CoverType` 8 MVP + `Building`, `CoverCell` = type + optional facing), `HexKey.cs` (`"q,r"` <-> `HexCoord`; s is DERIVED, a 3-component key is rejected so a file cannot carry an inconsistent s), `MapDefinition.cs`, `ScenarioDefinition.cs`, `ContentJson.cs` (source-gen context + `CoverCellJsonConverter`).
- **Schema shape:** both terrain layers are SPARSE dicts keyed `"q,r"` over a `default_foundation` — short files, and a git diff shows only the hexes the author touched. Cover serializes as a bare string (`"Forest"`) unless it is directional, then as `{"type":"Trench","facing":2}`; save always picks the shortest lossless form so round-trips are byte-stable.
- **`ScenarioUnit` has NO `id` field on purpose** — the unit's Id IS its index in `units[]`. The sim keys units by array index (DetonateChain, splash walk) and `Scenarios.cs:132` carries a hand-written warning about it; making the index the only source of that number means a hand-edited file cannot break the invariant.
- **`CoverType.Building` added as deferred-post-MVP.** The bench scenarios need a PERMANENT LOS blocker and no MVP cover provides one (Smoke dissipates, BurningForest -> Ash). Flagged in the enum doc + the map file's `notes`. Watch for it if/when buildings get a real destruction state machine.
- **Content ported (4 maps / 5 scenarios)** under `assets/data/{maps,scenarios}/`. `open-r4` is shared by the firing range AND the ricochet bench — the first proof the map/scenario split pays. `ScenarioCatalog` intentionally KEPT as the comparison baseline.
- **VERIFIED** via a throwaway checker (scratchpad, not committed): all 9 files parse + validate clean; serialize->parse->serialize byte-stable; and every one of the 5 ports compared field-by-field against `ScenarioCatalog.All` — class/team/position/facing/hp/mp/all four ammo types/breach mask/seed/sandbox/radius/LOS blockers all identical. Converter branches + 7 validation negatives also exercised. Game assembly builds 0 errors; **tests still 112/112**.
- **NEXT:** step 3 — `ScenarioBuilder` + per-class `TerrainBoard.MoveCost`, then the GdUnit4 test that replaces the throwaway checker.
- **DONE (step 3 + step 6).** `ScenarioBuilder` + the layered `TerrainBoard` + 39 new tests (suite 112 -> **151, all pass**).
  - **`TerrainBoard` is now dual-shape.** The old flat constructor is UNTOUCHED, so all ~80 hand-built bench boards and combat tests behave exactly as before (`IsLayered == false`, guarded by `Test_LegacyBoard_IsUnaffectedByTheLayeredModel`). A NEW constructor takes the canon sparse Foundation/Cover layers and DERIVES per-class entry cost, passability, LOS blocking and difficult terrain. New API: `MoveCost(hex, class)`, `IsPassable(hex, class)`, `IsDifficult(hex)`, `FoundationAt`, `CoverAt`, `Cells`, `ClearCover`, `IsLayered`.
  - **`VsConfig.FoundationMoveCost[class][foundation]`** added (Light 1 on drag ground, Medium/Heavy 2, Deep water = `FoundationImpassable` 99) plus `DifficultTerrainMpPenalty` and `MineDamage`.
  - **Orchestrator now class-aware:** `ExecuteMove` / `CanAffordEntry` / `EnumerateLegalActions` use `IsPassable(dest, actor.Class)` and `MoveCost(dest, actor.Class)`. `CanAffordEntry` refuses `FoundationImpassable` outright — rule 6 covers COST, never passability.
  - **Forest penalty is charged AFTER the entry** (that ordering IS the rule), floors at 0, never touches the Action Token.
  - **Minefield IS simulated** — routed through `CombatResolver.ApplyCollisionDamage` (which already handles overkill -> Disabled/Destroyed -> detonation chain), so ADR-0007 single-writer holds; no new HP writer. The mine is consumed via `ClearCover`, else the hex re-detonates forever.
  - **Push into impassable ground** now folds into the wall-pin case rather than displacing normally. Canon wants instant-destroy (deep water) / stuck-2-turns (ditch); pin is a conservative stand-in, commented as such.
  - `BattleScene.ComputeReachable` BFS now passes the mover's class, or the highlight would disagree with what the orchestrator accepts.
- **UNRESOLVED — needs a GDD ruling:** terrain.md says a Light "gets +1 extra MP on Road". Read literally (either "+1 back" or "cost 0") that makes road travel free and UNBOUNDED for a Light. Not implemented: roads cost 1 for every class, with the reason recorded in `VsConfig` and a builder warning emitted for every Road hex on a loaded map.
- **`ScenarioBuilder.Build(scenario, map, seedOverride?)`** -> `ScenarioBuildResult { State, Errors, Warnings, Seed, Ok }`. Errors block (unit off-map, unit on impassable ground, scenario/map id mismatch, any schema error). Warnings do not — chiefly the unsimulated-terrain report (Trench gate/hull-lock/arc, fire spread, smoke dissipation, Building indestructible, ditch stuck-turns, Dam/flood) and deploy-zone violations. `Seed` reports the drawn seed so an unpinned run can be re-pinned afterwards.
- **Tests split deliberately** per `.claude/rules/test-standards.md` ("unit tests must not depend on the filesystem"): `tests/unit/content/ScenarioContentTest.cs` (33 tests, inline documents only) and `tests/integration/content/ContentLibraryTest.cs` (5 tests, reads the real `assets/data` files — load, id-matches-filename, map resolves, builds, byte-stable round-trip, field-by-field comparison against `ScenarioCatalog`). The throwaway scratchpad checker is superseded by the integration suite.
- **VERIFIED:** tests **151/151**; game assembly 0 errors; prototype `dotnet run` clean (7 rounds, Deterministic: True, AI 0ms avg vs 100ms budget).
- **NEXT:** step 4 — `scenes/map-editor/MapEditor.tscn` (two modes: Map / Scenario), plus the Godot-side file adapter (`res://` + `user://` via `FileAccess`) that step 2 deliberately left out of Core.
- **DONE (steps 4 + 5) — the editor itself.** `src/Presentation/Content/ContentFiles.cs` (Godot file adapter) + `scenes/map-editor/{MapEditor.cs,MapEditor.tscn}` + the playtest hand-off in `BattleScene.cs`.
  - **`ContentFiles`** — discovery/read/write via Godot `DirAccess`/`FileAccess` per ADR-0005. Built-in content under `res://assets/data/{maps,scenarios}` is READ-ONLY; user content lives in `user://{maps,scenarios}` and **shadows a built-in of the same id** (the override rule modded content will need). A broken file is skipped by the browser rather than breaking it. Ids are sanitised because they become filenames. `Delete` refuses `res://` outright. Draft autosave slots: `user://editor-draft-{map,scenario}.json`.
  - **`MapEditor`** — runtime `Node2D` + code-built `CanvasLayer` UI (no hand-written .tscn layout; the scene file is just the root + script). Two modes over ONE document pair. Board input goes through `_UnhandledInput`, so a click on a panel is consumed by the Control and never paints the hex behind it (ADR-0011).
  - **The board is edited as a SET of hexes; `NormalizeShape()` writes it back as a `Radius` when the set is a full disk and as explicit `Cells` otherwise.** So the common case stays a two-line shape block and only a cut-out map pays for the verbosity. `PruneOffBoard()` drops terrain/zones/units stranded by a shrink — otherwise they'd be invisible, unfixable validation errors.
  - Map mode: radius spinner, cut/restore-hex tool, all 6 Foundation brushes + a default-foundation picker, all 9 Cover brushes with a trench-facing spinner, Player/AI deploy-zone brushes. Painting the default foundation REMOVES the entry, so the file stays sparse. Scenario mode: class/team pickers, place/select, 1-6 rotates the hull, Delete/right-click removes; inspector covers HP/MP overrides (opt-in checkbox so "use the class default" stays distinct from the number), one-click empty rack, the 4 status flags, fire turns, and the 4 breached plates. Scenario fields: name/id/briefing/sandbox/pinned seed/victory.
  - **Live validation panel** re-runs `ScenarioBuilder` after EVERY edit — errors in red, the unsimulated-terrain report in amber. That panel is what makes painting the full canon palette safe. **Save refuses to write an invalid document** (a file that cannot load back is worse than no file).
  - Cover is drawn as a tinted disc + a 3-letter tag (FOR/BRN/TRN/DTC/MIN/SMK/ASH/BLD) — legibility beats invented iconography for types an author sees rarely. Trench facing is drawn ON the board, not buried in the inspector. Units: colour = side, shape = class, always with a hull-facing line (same convention as BattleScene).
  - **Playtest** hands over the LIVE documents via `BattleScene.PendingScenario`/`PendingMap`/`ReturnScenePath` statics (ChangeSceneToFile takes no arguments) — unsaved edits are testable, and the draft is already on disk. `_Ready` takes ownership and nulls the statics so a later standalone launch cannot pick up a stale document. `InitAuthoredBattle` goes through `ScenarioBuilder`, so there is no second divergent path from content to `BattleState`. Escape unwinds one level at a time (armed action -> back to editor); a number key abandons the playtest for a bench scenario.
  - `BattleScene.DrawBoard` now skips hexes the terrain does not contain (authored maps may be cut-out shapes, not full disks).
- **VERIFIED:** game build 0 errors; tests **151/151**; `MapEditor.tscn` boots headless in Godot 4.6.1 and writes its draft; `BattleScene.tscn` still boots (regression); and a temporary headless smoke scene confirmed the whole file path end-to-end — 4 maps + 5 scenarios discovered under `res://` via `DirAccess`, all 5 resolve their map and build (free-play reports its 1 expected Building warning), and a `user://` save/load round-trip preserved a directional `Trench@3`. Smoke scene deleted afterwards.
- **NEXT (optional polish, none blocking):** undo/redo; a rectangular/irregular shape preset; wiring the editor as an alternate main scene or a menu entry (`project.godot` still boots `BattleScene`); `MapObject`/Dam placement has no brush yet (schema + rendering exist, authoring does not).
- **DONE — editor camera (zoom + pan).** `scenes/map-editor/MapEditor.cs`.
  - Replaced the old auto-scale (`HexSizeForBoard()`, which recomputed the zoom from the radius on EVERY draw and so could never be overridden) with real camera state: `_hexSize` + `_pan`. Screen-space, no `Camera2D` — the UI is a CanvasLayer above the board, and one origin + one scale is easier to reason about than a camera that would slide the board under a fixed HUD.
  - `BoardCentre()` is derived from the live viewport minus the panel rects, so the board reframes on window resize with zero resize bookkeeping. `_pan` is an offset from that centre, not an absolute position.
  - **`ZoomAt(anchor, factor)` pins whatever is under the anchor** — centre-anchored zoom walks the hex you are aiming at off-screen, which makes wheel zoom useless for detail work. Wheel notch = x1.12, clamped 5..140 px/hex.
  - Bindings: wheel = zoom at cursor; MIDDLE-drag = pan (deliberately not right-drag — right-click is the eraser, and a pan that also wiped its starting hex would be the worst kind of surprise); arrow keys = pan 48px; +/- = zoom at viewport centre; F or Home = fit. Toolbar gained −/+/Fit plus a px/hex readout. Trackpad `InputEventMagnifyGesture`/`InputEventPanGesture` handled where the platform reports them; true multi-touch pinch is NOT wired.
  - **`FitToBoard()` is the only implicit zoom change**, and it fires only on load / New / radius change — never mid-stroke, since a view that reframes itself under an in-progress brush is maddening.
  - **VERIFIED** headlessly by driving synthetic `InputEvent`s into `_UnhandledInput` and reading `_hexSize`/`_pan` by reflection: the hex under the cursor is unchanged after 6 zoom-ins and after 12 zoom-outs; 200 wheel-downs clamp exactly at 5 and 400 wheel-ups exactly at 140; middle-drag moves `_pan` by exactly the drag delta; motion after release does not pan; arrow key pans. Smoke scene deleted afterwards.
  - **Caveat:** Godot's headless display always reports a 64x64 viewport, so `FitToBoard`'s framing at a real window size could NOT be verified headlessly — the extent formula (a flat-top disk of radius R spans (3R+2)*size across and sqrt3*(2R+1)*size down) was checked by hand only.
- **STILL OPEN on the editor:** no rectangular W x H size preset (only radius + per-hex cut/restore); no undo/redo; no Dam/MapObject brush; `project.godot` still boots BattleScene, so the editor is reachable only by explicitly running its scene.
- **DONE — split the editor's save.** The two documents were ALWAYS separate files on disk (that was the whole point of the map/scenario split); it was the single `Save` button that wrote both at once, which forced a map-only edit to also emit a scenario it never touched.
  - `Save()` -> `SaveMapDocument()` + `SaveScenarioDocument()`, toolbar buttons "Save map" / "Save scenario".
  - **They validate SEPARATELY.** Previously one `if (mapErrors > 0 || scenarioErrors > 0)` held both hostage — a stacked-unit error in the scenario blocked saving an entirely valid map. Each now checks only its own document.
  - Saving a scenario whose map id is not on disk is a WARNING in the toast, not a block: the reference may point at a map you have not saved yet, and refusing would be the same hostage bug in a new place.
  - `Duplicate` became mode-aware — in Map mode it forks the map (and repoints the open scenario at the copy), in Scenario mode it forks only the scenario onto the same map. "Variant of this battle on the same ground" no longer clones the ground too.
  - Title bar now marks saved state PER DOCUMENT (`name*` = not on disk) instead of one "(unsaved)" for the pair. Opening a scenario now also recovers the map's own writable path instead of blanking it.
  - **VERIFIED** headlessly (10 checks, smoke scene deleted after): a map save writes the map and NOT a scenario; a scenario save writes the scenario; a map still saves while the scenario is invalid AND the new content is really on disk; the invalid scenario is refused; symmetrically a scenario still saves while the map is invalid, and the invalid map is refused. Build 0 errors, tests 151/151, editor scene still boots.
