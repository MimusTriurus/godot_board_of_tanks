# Story DRAFT: GA-based offline tuning of GameConfig.Ai

> **Epic**: AI Tooling (NOT YET CREATED — run /create-epics tools)
> **Status**: Draft — Icebox (pre-epic; not implementation-ready)
> **Layer**: Tools (build/balance pipeline — NOT Core/Foundation/Presentation)
> **Type**: Logic (tool) → Config/Data (output)
> **Estimate**: TBD (needs spike scoping)
> **Last Updated**: 2026-07-12 (stub created)

## Why this is a Draft, not a Ready story

This idea has no home epic, no TR-ID, and no governing ADR yet. It CANNOT
pass /story-readiness as-is. Before it becomes a real story:
1. A `tools` / `ai-tooling` epic must exist (/create-epics).
2. A headless batch-sim harness must exist (prereq below) — likely its own story.
3. An ADR may be warranted for the offline tuning pipeline (extends ADR-0005
   data-config; references ADR-0008 determinism/readability constraints).

## Context

**Origin**: Design discussion 2026-07-12 — evaluated GPU brute-force and
genetic algorithms for AI. Runtime GA was rejected (non-deterministic,
unexplainable → breaks Readability pillar + "Why?"). Offline GA for *tuning
config data* was identified as the one legitimate, valuable use.

**GDD**: `design/gdd/ai-system.md` (Open Questions — GA offline tuning row)
**Constraining ADRs**:
- ADR-0008 (AI Decision System) — HARD CONSTRAINT: runtime decision-making
  stays the deterministic beam-search. This tool NEVER runs in the sim and
  NEVER changes how a move is chosen at runtime. It only produces data.
- ADR-0005 (Data Config Pipeline) — output MUST be a valid `game-config.json`
  passing `ConfigLoader.Validate()`; the tool writes data, not code.

## Goal

A headless, offline tool that evolves `GameConfig.Ai` parameters
(personality weight vectors, component score tables, thresholds, per-difficulty
beam/horizon/error) against a fitness function, to reduce hand-tuning effort
and surface non-obvious balance points.

## Prerequisites (blocking)

- [ ] Headless batch-simulation harness: run N full battles from a seed set
      with two configs, collect outcomes — deterministic, no Godot. (Likely a
      separate story; reuses the Core sim POCOs directly.)
- [ ] A fixed set of baseline opponent configs + representative maps/scenarios
      to measure a candidate config against.
- [ ] Agreed fitness function (see Open design questions).

## Scope (when promoted)

- Genome = the tunable subset of `GameConfig.Ai` (bounded to each knob's
  documented Safe Range in ai-system.md Tuning Knobs).
- Fitness = weighted blend of: win-rate vs baseline bots (target band, NOT
  maximise — AI must stay beatable), difficulty-tier separability
  (Recruit < Commander < Veteran win-rate ordering holds), and a readability
  proxy (e.g. personality-behaviour AC still passes: Aggressor advances >=80%,
  Sniper keeps range >=90%).
- Determinism: the GA itself uses its own seeded RNG; every fitness eval is a
  seeded deterministic batch (no wall-clock, no threads inside the sim).
- Output: candidate `game-config.json` diffs for human review — the designer
  approves; the GA never auto-commits balance.

## Out of Scope (explicit)

- Any runtime use of GA. Runtime AI = ADR-0008 beam-search, unchanged.
- GPU/GLSL compute (rejected — determinism + Compatibility-renderer + Core
  purity blockers; see 2026-07-12 discussion).
- Cross-operation / online learning (Veteran tracker stays <=3 patterns,
  per-battle, per ADR-0008 section 6).

## Open design questions

- Fitness weighting between win-rate band vs readability vs tier-separability?
- Does auto-tuning risk producing "correct but unreadable" personalities that
  pass numbers but fail the feel ACs? (Readability must be a hard fitness gate,
  not a soft term.)
- GA vs simpler alternatives (grid/CMA-ES/random search) — is GA even the best
  optimiser here, or just the one that prompted the idea? Spike should compare.

## Next step to promote

Run /create-epics for a tools/ai-tooling epic, then /create-stories against it;
this file becomes the seed for the real story (+ a harness story + possibly an ADR).
