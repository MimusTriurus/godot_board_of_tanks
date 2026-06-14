# Gate Check: Technical Setup → Pre-Production

> **Date:** 2026-06-01
> **Checked by:** gate-check skill
> **Review mode:** lean (Director Panel active)
> **Project:** Iron Hex (Godot 4.6 pinned · C#)
> **Verdict:** **CONCERNS** (no blockers — clear to advance)
> **Supersedes:** `gate-check-technical-setup-to-pre-production-2026-05-31.md` (prior FAIL — blockers now resolved)

---

## Verdict: CONCERNS (no blockers)

Every required artifact is present. The two prior FAIL blockers are resolved:
- **Art bible** — now complete at `design/art/art-bible.md` (all 9 sections).
- **Functional test framework** — GdUnit4 installed; first C# determinism test **runs green**
  (`dotnet test IronHex.sln` → 7/7 passed, `Pcg32DeterminismTest`).

The two remaining CONCERNS are forward-looking Pre-Production work (per-screen UX specs) or
tracked tech debt with a clear mitigation (Godot 4.5.2 build vs pinned 4.6). No director returned
NOT READY; no hard blocker remains. The verdict is advisory; the user elected to advance.

---

## Required Artifacts: 13 / 13 present

| Artifact | State | Notes |
|---|---|---|
| Engine chosen | ✅ | Godot 4.6 (CLAUDE.md, not `[CHOOSE]`) |
| Technical preferences configured | ✅ | naming, perf budgets, testing populated |
| Art bible §1–4 | ✅ | `design/art/art-bible.md` — all 9 sections (~119KB) |
| ≥3 Foundation ADRs | ✅ | 15 ADRs (0001–0015), all Accepted |
| Engine reference docs | ✅ | `docs/engine-reference/godot/` |
| `tests/unit/` + `tests/integration/` | ✅ | present |
| CI/CD test workflow | ✅ | `.github/workflows/tests.yml` |
| ≥1 example test (framework functional) | ✅ | `tests/unit/foundation/Pcg32DeterminismTest.cs` — 7 cases, **7/7 pass** via GdUnit4 5.0.0 |
| Master architecture doc | ✅ | `docs/architecture/architecture.md` (904 lines) |
| Architecture traceability index | ✅ | `traceability-index.md` (gate names `requirements-traceability.md`; content-equivalent) |
| `/architecture-review` run | ✅ | `architecture-review-2026-05-31-15adr.md` — verdict PASS |
| Accessibility requirements | ✅ | `design/ux/accessibility-requirements.md` (WCAG 2.1 AA) — project-convention path |
| `design/ux/interaction-patterns.md` | ✅ | APPROVED |

## Quality Checks: 9 / 11 pass, 2 CONCERNS

| Check | State | Notes |
|---|---|---|
| ADRs cover rendering / input / state mgmt | ✅ | ADR-0015 / 0011 / 0012 |
| Naming conventions + performance budgets | ✅ | 60fps / 16.6ms / 512MB |
| Accessibility tier defined | ✅ | WCAG 2.1 AA |
| ≥1 per-screen UX spec started | 🟡 CONCERN | only patterns + accessibility; no HUD/menu spec (Pre-Production work) |
| All ADRs have Engine Compatibility section | ✅ | 15/15 |
| All ADRs have GDD Requirements Addressed | ✅ | 15/15 |
| No deprecated-API references in ADRs | ✅ | audit clean |
| HIGH RISK engine domains addressed | ✅ | per architecture review |
| Zero Foundation-layer traceability gaps | ✅ | 0 gaps total (123/10/0) |
| ADR circular-dependency check | ✅ | no cycles (topological order verified) |
| All ADRs agree on engine version | ✅ | all 4.6 |
| Engine reality (build vs pin) | 🟡 CONCERN | building on Godot 4.5.2 mono; pin is 4.6 — tracked tech debt |

## Director Panel Assessment

**Creative Director: CONCERNS** — Vision is strong and coherent; pillars falsifiable, cross-GDD
escalations (D-1..D-4) resolved and propagated, art/concept tonally aligned. Non-blocking: no
prototype/vertical-slice yet validates that a fully deterministic ~6-decision turn is *fun*; no
per-screen UX spec for the crew-attrition emotional beat. Scope the vertical slice to test
cognitive-load + the "Intuition vs hidden-intention hook" watchpoint; author `design/ux/hud.md`
before the crew-death beat is built.

**Technical Director: CONCERNS** — Architecture sound: 15 Accepted ADRs, no cycles, review PASS
(123/133 covered, zero Foundation gaps), clean deprecated-API audit, working CI proven by the green
test. Foundation csproj is correctly engine-agnostic, so the first-built layer is unaffected by the
engine gap. Single material concern: 4.5.2-vs-4.6 version drift (Jolt default, ADR-0011 dual-focus,
D3D12, glow rework are 4.6-specific). Acceptable as tracked debt *for now* — but do not let the
upgrade slip past the start of Presentation/input work, or input/rendering gets validated against
the wrong engine. Recommended condition before exiting Foundation: bump to a real 4.6 mono build, or
log a hard milestone for the 4.6/net9.0 upgrade ahead of the first ADR-0011/0015 story.

**Producer: READY** — Sequencing sound; control-manifest → vertical-slice → playtest → UX → epics →
stories → sprint front-loads the riskiest unknowns (AI ≤100ms spike, determinism boundary) before
estimates are committed. First Pre-Production action: stand up a risk register seeded with the
4.5.2/4.6 divergence (owner + "bump-before-Production" trigger) and the AI-perf spike.

**Art Director: READY** — Art bible production-grade; §1–4 exceed the bar (exact hex palette,
per-class silhouette contracts with measurable tests, per-state mood profiles). Watch items:
co-author the battle HUD spec (bible §7 → screen layout) before any HUD story; define the VFX
timing/handoff for the `#E8D060` Event Accent + "Death Cold" beat early.

Panel rule applied: two CONCERNS, zero NOT READY → verdict floor is CONCERNS.

## Chain-of-Verification

5 questions checked; 2 tool actions (re-verified `Pcg32DeterminismTest.cs` has 7 real `[TestCase]`
methods; re-verified `architecture.md` has substantive sectioned content, not a placeholder header).
Confirmed no required artifact is missing and no FAIL condition was softened into a CONCERN.
**Verdict unchanged: CONCERNS.**

## Carry-In Mitigations (for Pre-Production)

1. **Risk register** — seed with (a) Godot 4.5.2 → 4.6 / net8.0 → net9.0 upgrade, owner assigned,
   "bump-before-Production" / "bump-before-first-ADR-0011-or-0015-story" trigger; (b) AI turn
   evaluation ≤100ms spike (DeepClone × beam × 3-turn × 8 units).
2. **UX** — author `design/ux/hud.md` (battle HUD) co-owned by art-director + ux-designer before any
   HUD/crew-death implementation story.

## Next Phase Sequence (Pre-Production)

1. `/create-control-manifest` — extract layer rules from Accepted ADRs (required before epics)
2. `/vertical-slice` — build the vertical slice FIRST, scoped to determinism + AI-budget pillars
3. Playtest → `/playtest-report` (≥1 session to pass the Pre-Production gate; 3+ recommended)
4. `/ux-design [screen]` — main menu, battle HUD, pause menu
5. `/create-epics layer:foundation` → `layer:core` → `/create-stories [epic]`
6. `/sprint-plan new`
