# Risk Register — Iron Hex

> **Owner:** producer
> **Created:** 2026-06-01 (Pre-Production entry — seeded from the Technical Setup → Pre-Production gate)
> **Cadence:** reviewed at each sprint start and each phase gate
> **Scoring:** Likelihood (L) × Impact (I), each 1–5 → Score (max 25). Bands: 1–6 Low · 7–14 Medium · 15–25 High

---

## Active Risks

### RISK-001 — Engine version drift (building on Godot 4.5.2, pinned to 4.6)

| Field | Value |
|-------|-------|
| **Category** | Technical |
| **Owner** | technical-director |
| **Likelihood** | 4 |
| **Impact** | 4 |
| **Score** | **16 — High** |
| **Status** | Open |
| **Raised by** | TD-PHASE-GATE + PR-PHASE-GATE (gate 2026-06-01) |

**Description.** The project is pinned to Godot 4.6 across CLAUDE.md, all 15 ADRs, and the CI
workflow, but the only installed engine is Godot **4.5.2 mono**, and the entire C# scaffold
(`project.godot`, `IronHex.csproj`, `GodotSharp`) targets 4.5.2 / net8.0. Several accepted ADR
facts are genuinely 4.6-specific: Jolt physics default, ADR-0011 dual-focus input, D3D12 default
backend, glow rework (ADR-0015).

**Consequence if unmanaged.** Input/rendering/physics work would be validated against the wrong
engine, then re-validated on the 4.6 upgrade → rework, plus possible silent behavioural divergence.

**Mitigation / trigger.** Foundation (engine-agnostic POCO + Pcg32) is unaffected, so Foundation
sprints can proceed now. **Hard trigger — bump to Godot 4.6 mono + `Godot.NET.Sdk` 4.6.0 + net9.0
BEFORE the first Presentation/input story (first ADR-0011 or ADR-0015 story) is picked up.** Each
`.csproj` already carries a `TODO` marking the upgrade points. Must be resolved before exiting the
Foundation layer / before Production.

**Review:** revisit at the start of the first sprint that schedules Presentation/input work.

---

### RISK-002 — AI turn evaluation may exceed the 100 ms budget

| Field | Value |
|-------|-------|
| **Category** | Technical / Design |
| **Owner** | technical-director + ai-programmer |
| **Likelihood** | 3 |
| **Impact** | 4 |
| **Score** | **12 — Medium** |
| **Status** | **🟢 CLOSED** (2026-06-01) |
| **Raised by** | PR-PHASE-GATE (gate 2026-06-01); originates from ADR-0008 |

**Description.** ADR-0008 budgets a full AI turn at ≤100 ms on target hardware (Veteran: 8 units,
3-turn horizon). The cost driver is forward state projection: `DeepClone` × beam search × 3-turn
horizon × 8 units. This is the project's #1 high-risk system per `systems-index.md`.

**Resolution (2026-06-01).** Vertical slice headless spike measured Veteran AI (beam=5, horizon=3,
6 units on a 19-hex map) at **<1 ms per turn** — more than 100× under the 100 ms budget. Root
cause of low cost: Iron Hex's compact hex geometry (≤19 hexes, ≤8 units) means the search space
is tiny. DeepClone is a struct-array copy (~20µs). The beam search can be expanded significantly
(beam=10, horizon=5) without risk. ADR-0008's 100ms budget is confirmed correct but extremely
conservative for this game's scale. RISK is formally closed.

**Learning for production:** Action enumeration order in beam search matters — Shoot must be
enumerated before Move or the beam (width=5) never evaluates shooting (Move fills all 5 slots).
Fixed in VS; production `AiPlanner` must preserve Shoot-first enumeration order.

---

## Watchlist (lower priority — monitor, not yet actioned)

| ID | Risk | Cat. | L | I | Score | Note |
|----|------|------|---|---|-------|------|
| RISK-W1 | Core loop fun unproven (no prototype/VS yet) | Design | 3 | 4 | 12 | Retired by the vertical-slice playtest (CD-PHASE-GATE) |
| RISK-W2 | Upgrade × crew interaction space → degenerate combos | Design | 3 | 3 | 9 | Mitigated by emergent-only synergy (ADR-0014) + `/balance-check` |
| RISK-W3 | Battle HUD layout undefined for crew-death emotional beat | UX/Art | 2 | 3 | 6 | Closing now via `/ux-design` → `design/ux/hud.md` |

---

## Closed / Retired

| ID | Risk | Closed | How |
|----|------|--------|-----|
| RISK-002 | AI turn evaluation ≤100 ms | 2026-06-01 | VS headless spike: <1ms/turn, 100× margin. Closed. |
