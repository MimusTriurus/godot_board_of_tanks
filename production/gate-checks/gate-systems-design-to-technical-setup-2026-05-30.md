# Gate Check: Systems Design → Technical Setup

**Date**: 2026-05-30
**Checked by**: /gate-check skill
**Review mode**: lean (all four phase-gate directors ran)
**Verdict**: 🟡 CONCERNS — cleared to advance; concerns are Technical Setup work items, not entry blockers
**Stage updated**: Systems Design → Technical Setup

---

## Required Artifacts: 3/3 present

- [x] `design/gdd/systems-index.md` — 10 systems enumerated, MVP tier defined, dependency map + recommended design order + high-risk table
- [x] All MVP-tier GDDs exist (turn-structure, combat-system, tank-classes, terrain, initiative) — all 10 system GDDs at 8/8 required sections
- [x] Cross-GDD review report — `design/gdd/gdd-cross-review-2026-05-30.md`, final verdict CONCERNS (not FAIL)

## Quality Checks

- [x] `/review-all-gdds` verdict is not FAIL
- [x] All cross-GDD consistency issues resolved (C-1..C-11), scenario gaps resolved (S-1..S-10), design decisions made (D-1..D-4); 2 open questions + 9 watchpoints accepted/deferred
- [x] MVP priority tier defined; system dependencies mapped
- [?] Individual `/design-review` per MVP GDD not formally run — mitigated by verified 8/8 section compliance + holistic review with remediation (CONCERN, non-blocking)

## Director Panel

| Director | Verdict | Key feedback |
|---|---|---|
| Creative | READY | Pillars faithful; core fantasy preserved (D-1 deterministic-survival fix verified in source). Confirm S-4 dead-tie before architecture; elevate Commander-Ace-Intuition vs hidden-intention hook as #1 vertical-slice watchpoint. |
| Technical | CONCERNS | Engine sound; GDDs concrete enough for ADRs. Sequence hex-coordinate ADR → determinism-core ADR first. Run AI search-space spike (100ms / 8-unit / 3-turn) before VS. Translate Godot 4.6 risks (Jolt isolation from sim, D3D12 test matrix, C# StringName/signal verification) into control-manifest constraints. |
| Producer | CONCERNS | MVP (5-system battle core) correctly scoped; meta layer correctly deferred. Determinism = ADR #1. Hold scope at tier gates — defer Alpha commitment (crew ranks, full AI, Veteran mode) until velocity measured. Build deterministic replay/log into the test harness so watchpoints are reconstructable. |
| Art | CONCERNS | No Visual Identity Anchor exists (`design/art/` empty; none in game-concept.md). Author a short anchor BEFORE the renderer decision (Compatibility vs Forward+ depends on 2D-screen-space vs world-space overlays; ~13 terrain cover states × mobile legibility). Full art bible can wait for Pre-Production. |

Escalation: 3× CONCERNS, 0× NOT READY → Panel verdict CONCERNS.

## Chain-of-Verification

5 questions checked — verdict unchanged (CONCERNS).
- [TOOL ACTION] TD's "gate combat ADR on C-1/C-4/C-5" concern is ALREADY SATISFIED — tank-classes.md uses `excess_damage >= threshold` (line 178); combat HP range 0–8, pen range 4–14. Fixed earlier this session; director read the report's superseded FAIL section. Sub-concern retired.
- [TOOL ACTION] AD's "no Visual Identity Anchor" claim CONFIRMED — design/art/ empty, no anchor in game-concept.md. Concern stands.
- No director returned NOT READY; no required artifact hard-missing; cross-review is CONCERNS not FAIL → no elevation to FAIL. Genuine concerns present → no downgrade to PASS.

## Carry-Forward Work Plan for Technical Setup (ordered)

1. **Visual Identity Anchor** (Art Director) — short doc: aesthetic register (Advance Wars-flat vs BattleTech-textured), overlays 2D screen-space vs 3D world-space, minimum mobile hex size, terrain/tank-state color language. Gates the renderer ADR.
2. **Hex-coordinate + axis convention ADR** (TD) — the substrate every system reads; write first.
3. **Determinism-core ADR** (TD/PR) — pure C# simulation isolated from Jolt/floats; single seeded RNG stream; ordered end-of-turn phase pipeline (fire tick → burn counter → turn-3 detonation → terrain spread/flood).
4. **AI search-strategy spike** (TD) — retire the 100ms planning-budget unknown before vertical slice.
5. **Confirm S-4 dead-tie rule** before turn-structure architecture (CD).
6. *(Optional)* run `/design-review` per MVP GDD to close the formal per-GDD review gap.

## Recommended Next Step

`/create-architecture` — produces the master architecture blueprint and the Required ADR list, from which the hex-coordinate and determinism-core ADRs flow.
