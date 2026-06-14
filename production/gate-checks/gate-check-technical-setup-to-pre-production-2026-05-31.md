# Gate Check: Technical Setup → Pre-Production

> **Date:** 2026-05-31
> **Checked by:** gate-check skill
> **Review mode:** lean (default)
> **Project:** Iron Hex (Godot 4.6 · C#)
> **Verdict:** **FAIL**

---

## Required Artifacts: 9 / 12 present

| Artifact | State | Notes |
|---|---|---|
| Engine chosen | ✅ | Godot 4.6 (CLAUDE.md, not `[CHOOSE]`) |
| Technical preferences configured | ✅ | naming, perf budgets, testing populated |
| **Art bible `design/art/art-bible.md` (Sections 1–4)** | ❌ **MISSING** | no `design/art/` directory exists |
| ≥3 ADRs covering Foundation | ✅ | 12 ADRs (event-bus 0003, save/load 0004, sim-core 0002, …) |
| Engine reference docs | ✅ | `docs/engine-reference/godot/` complete |
| `tests/unit/` + `tests/integration/` | ✅ | exist (scaffold) |
| CI/CD test workflow | ✅ | `.github/workflows/tests.yml` |
| **At least one example test file** | ❌ **MISSING** | only `.gitkeep`, runner, markdown; GdUnit4 addon not installed — framework unproven |
| Master architecture doc | ✅ | `docs/architecture/architecture.md` |
| Traceability index | ✅ | present as `traceability-index.md` (gate names `requirements-traceability.md` — content equivalent) |
| `/architecture-review` run | ✅ | latest: `architecture-review-2026-05-31-12adr.md` |
| Accessibility requirements | ✅ | `design/ux/accessibility-requirements.md` (WCAG 2.1 AA) — relocated from `design/` |
| Interaction patterns | ✅ | `design/ux/interaction-patterns.md` |

## Quality Checks

| Check | State | Notes |
|---|---|---|
| Naming conventions + performance budgets | ✅ | |
| Accessibility tier defined | ✅ | WCAG 2.1 AA |
| All ADRs have Engine Compatibility sections | ✅ | 12/12 per review |
| No deprecated-API usage in ADRs | ✅ | audit clean |
| ADR circular-dependency check | ✅ | no cycles — DAG clean |
| Foundation-layer traceability gaps | ✅ | zero (the 1 gap `upgrades-012` is Presentation) |
| MVP priority tier defined | ✅ | systems-index.md |
| Architecture covers rendering / input / state mgmt | ⚠️ | Rendering/UI ADR, Input/Platform (0011), Scene Mgmt (0012) all unwritten |
| At least one screen's UX spec started | ⚠️ | no main-menu/HUD spec (only accessibility + interaction-patterns) |
| Latest `/architecture-review` verdict | ⚠️ | CONCERNS, not clean |
| ADR statuses | note | all 12 still Proposed — not blocking *this* gate; required Accepted at *next* gate |

## Director Panel Assessment

- **Creative Director — CONCERNS.** Design corpus is pillar-faithful, core fantasy intact. The Readability pillar most depends on visual execution, and the visual anchor (QQ-01) is unresolved → no art bible means the most visually-dependent pillar has no execution spec. No HUD/screen UX spec is a secondary concern.
- **Technical Director — CONCERNS.** Architecture sound enough to enter Pre-Production. Determinism boundary is the right spine; HIGH-risk Godot 4.6 domains contained to Presentation. Track: net8/net9 doc-sync discrepancy, unvalidated AI 100ms budget (QQ-02), no test + GdUnit4 not installed, stale `architecture.md:316/321`.
- **Producer — CONCERNS.** Sequence can hold, but 4 inputs feed early Pre-Prod steps: ADRs still Proposed (control-manifest needs Accepted ADRs), no Rendering/UI ADR + no art bible (vertical slice has no render target), GdUnit4 not installed, solo-dev meta-layer scope risk.
- **Art Director — NOT READY** (escalation trigger). Blocker 1: art bible does not exist (Sections 1–4 required). Blocker 2: visual identity anchor (QQ-01) unlocked — `game-concept.md` has no Visual Identity Anchor section (confirmed). Past its latest responsible moment. Blocker 3: Rendering/UI ADR, fonts, colorblind palette all blocked downstream.

## Blockers

1. **Art bible missing** (`design/art/art-bible.md`, Sections 1–4) — required gate artifact + Art Director NOT READY blocker. Run `/art-bible`. Gated on locking the visual identity anchor first.
2. **Visual identity anchor (QQ-01) not locked** — `game-concept.md` has no Visual Identity Anchor section. Must be decided before the art bible and the Rendering/UI ADR.
3. **No example test file** — framework unproven; GdUnit4 addon not installed. Write one real determinism test (e.g. `RollD6` replay) and install GdUnit4 via AssetLib.

## Recommendations (not blocking this gate)

- Write the **Rendering/UI ADR** (closes last coverage gap + 4 presentation partials) — gated on QQ-01.
- Start at least one **screen UX spec** (main menu or core HUD).
- Reconcile the **net8/net9 doc-sync discrepancy** and stale `architecture.md:316/321` (these block ADR Accept at the *next* gate, not Pre-Production entry).
- Bulk-accept ADRs (0005 first) during early Pre-Production — required before the control manifest is authoritative.

## Chain-of-Verification

5 questions checked (2 via tool action: re-grepped `game-concept.md` for a Visual Identity Anchor section → none; re-scanned repo for test files → none) — **verdict unchanged**.

## Verdict: FAIL

Two required artifacts missing (art bible, example test file); Art Director NOT READY (escalation → minimum FAIL). Architecture and design foundations are strong (3/4 directors ready-with-concerns); the gate fails on **visual identity** — the anchor is unlocked and the art bible doesn't exist, blocking the art bible → Rendering/UI ADR → vertical-slice-look chain. Resolvable, not a deep design problem.

**Minimal path to PASS:**
1. Lock the visual identity anchor (one session) → then `/art-bible` (Sections 1–4).
2. Install GdUnit4 + write one real example test to prove the framework runs.
3. Re-run `/gate-check pre-production`.
