# Game Concept: Iron Hex

*Created: 2026-05-30*
*Status: Draft*
*Source: Iron Hex Team internal GDD v3.0 (2026-05-25), imported from external wiki*

---

## Elevator Pitch

> It's a deterministic turn-based tank tactics game where you maneuver a 3-tank
> squad across a compact hex grid to out-position and out-think an honest AI — every
> loss is a positional mistake, never a dice roll.

Test passed: a newcomer understands in 10 seconds — "small hex maps, tanks, no luck, outsmart the enemy."

---

## Core Identity

| Aspect | Detail |
| ---- | ---- |
| **Genre** | Turn-based tactics (hex-grid) + roguelite campaign meta |
| **Platform** | PC + Mobile (cross-platform) |
| **Target Audience** | Tactics fans who value mastery over RNG (see Player Profile) |
| **Player Count** | Single-player (campaign + skirmish) |
| **Session Length** | 7–12 min (skirmish battle); 2.5–4 hr (full campaign) |
| **Monetization** | Premium (no live monetization in scope) |
| **Estimated Scope** | Medium (3–9 months) |
| **Comparable Titles** | Into the Breach, Hoplite, Advance Wars, BattleTech (HBS) |

---

## Core Fantasy

You are a tank commander who wins through **perfect reading of the board**, not
firepower. The fantasy is the clean kill that you saw three turns ahead: you rotated
to bait a flank, baited the enemy into a dead zone, and dropped a side shot that you
*knew* would land because the system has no hidden dice. Mastery is legible — when you
win, you know exactly why, and when you lose, you can point at the hex where you went
wrong. No other tactics game promises that every defeat is teachable.

---

## Unique Hook

It's like Into the Breach, **AND ALSO** it is fully deterministic with no intent
telegraphs — shots travel only along the 6 hex axes (threat zones are *rays*, not
circles), and the enemy hides its intentions exactly like you do. The poker element
lives in hidden ammo loadouts and ambush declarations, not in dice.

The hook affects gameplay directly: because fire is axis-locked, **dead zones** (safe
positions between two enemy fire axes) are a core spatial concept that no
free-aiming tactics game can express.

---

## Player Experience Analysis (MDA Framework)

### Target Aesthetics (What the player FEELS)

| Aesthetic | Priority | How We Deliver It |
| ---- | ---- | ---- |
| **Challenge** (mastery) | 1 | Deterministic resolution; every loss traceable to a decision |
| **Discovery** (systems) | 2 | Emergent terrain (fire spread, destruction, flooding), synergy combos |
| **Expression** (build variety) | 3 | Per-class upgrade trees, crew skill trees, squad composition |
| **Narrative** (drama) | 4 | Adaptive campaign endings, roll of honor, named crew you grow attached to |
| **Fantasy** (role-play) | 5 | Commanding a persistent squad of named tanks and crew |
| **Sensation** | 6 | Readable hex VFX, impact feedback, intent animations |
| **Fellowship** | N/A | Single-player only |
| **Submission** | N/A | The game demands active thought, not relaxation |

### Key Dynamics (Emergent player behaviors)

- Players bait enemies into ambush axes by exposing a "safe-looking" flank.
- Players reshape the battlefield mid-fight (burn a forest to block a fire axis; burst a dam to flood the low ground). *(Wall-blowing / destructible buildings are deferred post-MVP — see `terrain.md` Deferred cover types; the MVP battlefield-reshaping fantasy rests on forest fire and flooding.)*
- Players manage a squad-rotation economy — resting wounded tanks, fielding fresh ones.
- Players chase deterministic kill chains (e.g., maneuver for a rear/side penetration → overkill a still-loaded tank → deterministic Ammo Detonation splashes and can chain to adjacent tanks). The detonation is engineered by positioning and overkill, never rolled.
- Players deliberately *under*-kill (overkill rule) to capture enemy tanks as trophies.

### Core Mechanics (Systems we build)

1. Axis-locked **fully deterministic** combat with armor zones and ricochet — **no RNG anywhere**: no to-hit / to-penetrate rolls, no crit roll (removed — CD-COMBAT-NO-CRIT), and no environmental D6 (mines and fire resolve deterministically). The only "special" outcome is a deterministic Ammo Detonation on an overkill of a still-loaded tank. Crew survival and tank recovery are deterministic.
2. Action-point turn structure with hidden-intention ambush (Reaction Fire).
3. Two-layer dynamic terrain (permanent Foundation + changeable Cover).
4. Persistent campaign meta: garage, supply economy, crew ranks, upgrade slots.
5. Three-layer honest AI (personality → utility scoring → operational goals).

---

## Player Motivation Profile

### Primary Psychological Needs Served

| Need | How This Game Satisfies It | Strength |
| ---- | ---- | ---- |
| **Competence** | Deterministic system makes skill growth visible and unambiguous | Core |
| **Autonomy** | Squad composition, upgrade/crew branches, risk vs. safe campaign paths | Core |
| **Relatedness** | Emotional attachment to named, persistent crew (à la Darkest Dungeon) | Supporting |

### Player Type Appeal (Bartle Taxonomy)

- [x] **Achievers** — campaign ratings (Guard/Commander/Survival), persistent unlocks, no-loss runs
- [x] **Explorers** — deep synergy/anti-synergy space, emergent terrain interactions
- [ ] **Socializers** — N/A (single-player)
- [x] **Killers/Competitors** — mastery vs. an honest AI; Veteran adaptive difficulty as the "ranked" ceiling

### Flow State Design

- **Onboarding curve**: Op 1 uses Aggressor-only Recruit AI that walks straight into ambushes — teaches positioning safely.
- **Difficulty scaling**: AI escalates per operation (Recruit → Commander → Veteran) via smarter planning, not bigger numbers.
- **Feedback clarity**: "Why?" button explains each AI action; battle log shows last 5 enemy moves; impact angle previews.
- **Recovery from failure**: 7–12 min battles; finite campaign; supply cap prevents grind-recovery — failure pushes a new run, not a slog.

---

## Core Loop

### Moment-to-Moment (30 seconds)
Spend a tank's Action Points: move along a hex axis, rotate hull/turret to manage armor
exposure, choose ammo, and either fire or bank AP into an ambush. Read the threat rays.

### Short-Term (5–15 minutes)
One battle: resolve a win condition (King of the Hill, Breakthrough, Supply Lines, or
Annihilation) within a hard 6–8 turn limit, deciding the fire-distribution and
positioning puzzle.

### Session-Level (30–120 minutes)
An operation (~3 battles): Battle 1 → Risk/Safe branch → Final Battle, plus the
between-battle flow (trophies, mission select, squad formation, repair/upgrade).

### Long-Term Progression
A full campaign (5 operations / ~14–15 battles): grow crew ranks, unlock upgrade slots,
expand the garage to 5 tanks, reach an adaptive narrative ending — then unlock presets,
modifiers, and Veteran difficulty for a *different* (not easier) next run.

**PRIMARY progression loop: CREW.** Keeping named crew alive and advancing them through
ranks (Fighter → Veteran → Ace) is what the player is ultimately building toward and what
a campaign is remembered by. The other long-term systems are SUPPORT loops that feed it:
Supply is the economy you spend to keep crew-bearing tanks alive; Upgrades shape each
tank's tactical identity in service of crew survival and effectiveness; Campaign unlocks
expand options across runs. When two progression systems compete for the player's
attention, crew preservation is the intended priority.

### Retention Hooks
- **Curiosity**: locked squad presets, campaign modifiers, alternate endings.
- **Investment**: named persistent tanks and Veteran/Ace crew you don't want to lose.
- **Mastery**: Veteran difficulty's pattern-adapting AI; no-crew-loss Guard rating.

---

## Game Pillars

### Pillar 1: Determinism — no hit-roll RNG; outcomes follow from position, facing, and armor
There is NO randomness in combat at all. Shot outcomes are fully computable. The D6
critical-hit table has been REMOVED (CD-COMBAT-NO-CRIT) and the environmental D6 rolls
(mine trigger, fire spread/ignition) are likewise gone — mines and fire resolve
deterministically. The only "special" outcome is a deterministic **Ammo Detonation**,
which fires when a penetrating shot overkills a still-loaded tank — an engineered
consequence, not a roll. Crew survival and tank recovery are DETERMINISTIC
(resolved by field control and how the tank died), so a kept Veteran is never lost to a
die roll.

*Design test*: If a proposed mechanic introduces a to-HIT or to-PENETRATE roll, the pillar rejects it.

### Pillar 2: Readability
Shots travel along hex axes; threat zones are rays, not circles. The board state is
legible enough to plan three turns ahead.

*Design test*: If a feature hides positional information that would make a loss feel unfair, cut or telegraph it.

### Pillar 3: Compactness
9×9–11×11 hex maps, 3 tanks per side, 6–8 turn limits. Small enough to hold the whole board in your head.

*Design test*: If a system needs bigger maps or more units to work, redesign it to fit the compact frame.

### Pillar 4: Depth Without Complexity
Each mechanic adds *decisions*, not *rules*. Layers (terrain, crew, upgrades) interact rather than stack arbitrary numbers.

*Design test*: If a mechanic adds rules a player must memorize without creating a new decision, reject it.

### Pillar 5: Anti-Grind
Finite campaign, supply cap of 15, upgrades are +20% not ×2. You cannot farm your way out of a mistake.

*Design test*: If a feature rewards repetition over decision quality, reject it.

### Anti-Pillars (What This Game Is NOT)

- **NOT a dice-driven tactics game**: hit RNG would betray Determinism and make losses feel unfair.
- **NOT a grind/gacha progression game**: power-scaling upgrades and farmable resources break Anti-Grind.
- **NOT a sprawling grand-strategy sim**: large armies and large maps break Compactness and Readability.
- **NOT a free-aim shooter**: free aiming destroys axis-locked threat rays and dead zones.

---

## Visual Identity Anchor

> ### **"The board is information; color is consequence."**

Direction: a hybrid of "Commander's Tactical Readout" (clean data-viz clarity) and
"Blueprint Under Fire" (a diegetic schematic that comes alive only on meaningful
events). At rest, the board reads as a restrained tactical schematic; saturated color,
detail, and motion appear only where there is gameplay meaning. Drama is "ink hitting
the page." This anchor exists to serve **Pillar 2 (Readability)** without going cold —
the emotional crew-attrition layer is delivered by the *force of consequence*, not by a
warm representational diorama.

**Supporting Principles (these are visual tests):**

1. **Clarity is sacred.** Armor faces, facing, hexes, and threat rays must read
   instantly and identically on PC and mobile (≥44×44 dp targets, no hover-only
   interactions). *Test:* if an element decorates but slows the instant reading of
   threat, push it to the background or cut it.
2. **Color is functional, never decorative.** Saturated color is reserved for
   information — **red** = enemy fire axis / threat, **cyan** = your fire & control,
   **amber** = hidden / ambush, plus a distinct **event accent** = consequence. The
   resting state is a muted mono/duotone. *Test:* if a color accent does not encode
   gameplay information, it has no right to be saturated.
3. **Hidden fades; consequence imprints.** Hidden information (loadout, ambush, fog of
   war) is shown ghosted/faded as tension. Significant events (a shot, a crit, fire
   spread, and above all the **death of a named crew member**) receive unique visual
   punctuation. Crew death is the single strongest visual beat in the game — the
   Darkest Dungeon emotional layer is delivered by impact, not by a warm diorama.

**Mood:** calm analytical precision, punctuated by sharp, weighty consequence. Chess-like
stillness plus a sudden strike.

**Shape Language:** geometric; technical line-art plus flat fills; clean tank silhouettes
with unambiguous facing; light 2.5D used only to convey elevation/cover (information),
never for realism.

**Color Philosophy:** a restrained mono/duotone base (blueprint / wargame-counter feel)
plus a fixed functional accent palette. Exact hex values, WCAG 2.1 AA contrast, and
colorblind modes are specified in the art bible (where they were deferred).

---

## Inspiration and References

| Reference | What We Take From It | What We Do Differently | Why It Matters |
| ---- | ---- | ---- | ---- |
| Into the Breach | Determinism, compact maps | No intent telegraphs — intentions are hidden | Validates compact deterministic tactics sells |
| Hoplite | Facing as a core mechanic | Facing drives armor zones + axis-locked fire | Proves facing carries depth |
| Frozen Synapse | Hidden intentions / planning tension | Hidden ammo + ambush rather than simultaneous turns | Source of the "poker" layer |
| BattleTech (HBS) | Sector crits, status effects | Crits gated behind positional triggers, not RNG spam | Status depth without randomness |
| Advance Wars | Point capture, readable unit classes | 3 classes each pose a *different question*, not a power tier | Readable, distinct roles |

**Non-game inspirations**: tabletop wargaming (hex-and-counter), chess (perfect information planning), Darkest Dungeon's emotional roster attrition.

---

## Target Player Profile

| Attribute | Detail |
| ---- | ---- |
| **Age range** | 18–40 |
| **Gaming experience** | Mid-core to hardcore |
| **Time availability** | Short weeknight sessions (one battle) + longer weekend campaign runs |
| **Platform preference** | PC primary, mobile for short sessions |
| **Current games they play** | Into the Breach, Advance Wars, BattleTech, Slay the Spire |
| **What they're looking for** | A tactics game where skill is decisive and losses are fair |
| **What would turn them away** | Hidden RNG, grind walls, bloated rules, pay-to-win |

---

## Technical Considerations

| Consideration | Assessment |
| ---- | ---- |
| **Recommended Engine** | Godot 4 — 2D/2.5D hex tactics, cross-platform PC+mobile, lightweight scope fits well |
| **Key Technical Challenges** | Hex grid math + axis raycasting; deterministic resolution (no float drift); honest AI utility scoring with 1–3 turn planning; dynamic terrain state |
| **Art Style** | Stylized 2D / 2.5D top-down (readability over realism) |
| **Art Pipeline Complexity** | Medium (custom 2D tanks, hex tiles, terrain states, VFX for fire/destruction) |
| **Audio Needs** | Moderate (impact feedback, ambient, light adaptive cues) |
| **Networking** | None |
| **Content Volume** | 5 operations, ~5 unique maps + variants, 3 classes, 24 upgrades, 3 crew trees, 4 AI personalities |
| **Procedural Systems** | None core — maps are authored; some battle-variant selection |

---

## Risks and Open Questions

### Design Risks
- Determinism + hidden ambush could feel solvable/repetitive if maps are too few.
- Overkill/trophy capture math may be fiddly for players to compute under a turn timer.

### Technical Risks
- Honest AI must be genuinely good under the same fog — weak AI undermines the whole pillar.
- Deterministic resolution across PC and mobile must be bit-stable if any replay/log feature is added.

### Market Risks
- Deterministic tactics is a proven but niche space; discovery depends on the hook landing.

### Scope Risks
- 10 interlocking systems (combat, terrain, crew, upgrades, campaign, AI) — meta-systems could balloon past the battle core.

### Open Questions
- Is skirmish mode shipping at MVP, or campaign-only first? (Affects content order.)
- Exact engine confirmation pending `/setup-engine`.

---

## MVP Definition

**Core hypothesis**: "A fully deterministic, axis-locked hex tank battle is fun and
tactically deep enough to sustain 7–12 minute sessions."

**Required for MVP**:
1. Turn structure (IGOUGO side-phases + `first_mover` + AP + ambush/Reaction Fire).
2. Deterministic combat (armor zones, ricochet, projectile types, overkill→Ammo Detonation, tank states) — no D6 / no RNG.
3. The 4 tank classes with base stat blocks.
4. Foundation + Cover terrain with cover bonuses and basic dynamic fire.

**Explicitly NOT in MVP** (defer):
- Full campaign meta (operations/branches), garage/supply economy, crew ranks, upgrade trees.
- The three-layer AI (MVP can ship a reduced Recruit-only AI).

### Scope Tiers

| Tier | Content | Features | Timeline |
| ---- | ---- | ---- | ---- |
| **MVP** | 1–2 skirmish maps | Battle core (turn, combat, classes, terrain) | TBD |
| **Vertical Slice** | One full operation (3 battles) | Battle core + garage/supply + basic upgrades + Recruit/Commander AI | TBD |
| **Alpha** | All 5 operations rough | All systems present incl. crew + full AI | TBD |
| **Full Vision** | All maps, endings, unlocks | Crew Aces, signatures, modifiers, Veteran mode, victory screen | TBD |

---

## Next Steps

- [ ] Get concept approval from creative-director (`/design-review design/gdd/game-concept.md`)
- [ ] Confirm engine in CLAUDE.md (`/setup-engine` — Godot 4 recommended)
- [ ] Validate the 10 system GDDs (`/review-all-gdds`)
- [ ] Prototype the deterministic battle core (`/prototype`) before committing to Production
- [ ] Build a vertical slice of one operation (`/vertical-slice`)
