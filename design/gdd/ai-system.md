# AI System

> **Status**: Draft
> **Author**: systems-designer
> **Last Updated**: 2026-07-30
> **Last Verified**: 2026-07-30
> **Implements Pillar**: Determinism / Readability
> **Last Reconciled**: 2026-06-06 — Attack Score updated to canonical combat model: rank-margin gate (Formula 4.2a) with faceTier term, overmatch scoring (Formula 4.2b), breach exploitation / breach-opening, repeated-face crit bonus, own-breach Survival penalty
> **Last Reconciled**: 2026-06-17 — AP matrix rework: `faceTier` → `faceTierBonus` (front −1 / side 0 / rear +1, AP-only); front pens only a strictly-higher rank, Light cannot crack a Heavy except via a pre-breached rear. SPG class removed (Sniper personality no longer maps to SPG).
> **Last Reconciled**: 2026-06-17 (CD-COMBAT-NO-CRIT) — D6 crit roll removed from combat. Attack Score table updated: crit-roll/crit-chance bonus rows replaced with deterministic Overkill-Detonation valuation. "Rear hit → D6 crit", "Target on fire (crit roll +2)", "Firing from high ground (crit trigger)", "Repeated-face crit" rows removed. New rows: Overkill-Detonation opportunity and own-rack liability. KEEP rank-margin gate and faceTierBonus rows — not touched.
> **Last Reconciled**: 2026-07-10 (IGOUGO turn-structure migration) — reviewed against the removal of the per-unit Initiative system. The AI already consumes Turn Structure's legal-action list + AP budget + fog-of-war view + turn-execution pipeline (Interactions/Dependencies tables), never a per-unit initiative queue, so **no content change was required**: the AI plays its Enemy side-phase (ordering its own tanks freely) under the identical rules the player uses. Difficulty tuning remains valid; the only IGOUGO-specific note is that `first_mover` (default `player_always`) hands the player the first side-phase, which is an accepted PvE difficulty lever (see turn-structure.md Battle Setup + CD alpha-strike ruling). No per-unit initiative language exists anywhere in this document.

> **Last Reconciled**: 2026-07-30 (AP → MP + Action Token) — the AI consumes Turn Structure's legal-action list, so the split required no change to the planner's *structure*, but it does change what the planner must value. Three notes for implementation: (1) **movement and firing no longer compete**, so the old implicit trade-off "spend AP to close or to shoot" is gone — an AI tank should assume it can always shoot, and spend its MP purely on positioning and hull angle; (2) **a 0-MP tank is still lethal** — the planner must not score an immobilised (suppressed, hesitating, track-damaged) enemy as neutralised; (3) the scarce resource to reason about is now the **Action Token**, which means the interesting AI decision is *shoot now or hold for overwatch*, and enemy token state is **hidden** (fog-of-war) exactly like loaded ammo. Difficulty tuning is unaffected. Threat-range values used by positional scoring shift with MP: Light 9, Medium 8, Heavy 7 (`MP + Range`).

## Summary

The AI System governs all enemy tank decision-making in Iron Hex using a
three-layer architecture: a fixed Personality that shapes priorities, a
numeric Utility Scoring function that evaluates every possible action, and
an Operational Goal state machine that maintains a 2–3 turn plan. The AI
plays under identical rules to the player — no stat inflation, no fog
cheating — so every defeat is explainable.

> **Quick reference** — Layer: `Feature` · Priority: `Vertical Slice` · Key deps: `Turn Structure, Combat System, Campaign Operations, Tank Classes, Crew System`

---

## Overview

Enemy tanks in Iron Hex do not cheat. They operate under the same fog of
war, the same action-point economy, and the same damage tables as the
player. Each enemy tank has a permanent Personality (Aggressor, Tactician,
Sniper, or Defender) that sets its priority weights. Each turn, every
legal action is scored via the Utility function and the highest-scoring
action is executed. Overlaying both layers is an Operational Goal — a
short-horizon plan the AI holds for 2–3 turns before re-evaluating.
Difficulty is expressed through planning horizon, error rate, and which
personalities appear, not through inflated stats. Readability mechanisms
(intent icons, a "Why?" button, and a persistent battle log) ensure the
player can always understand what the AI did and why.

---

## Player Fantasy

The player should feel they are facing an honest, beatable, and
explainable opponent — a commander on the other side of the board who
makes the same kinds of decisions the player makes, only with different
priorities and blind spots.

Winning should feel earned: the player out-read the AI's personality,
exploited its weakness (the Aggressor's tunnel-vision, the Sniper's dead
zone, the Defender's radius constraint), or baited it into a trap by
withholding information the AI genuinely does not have (loaded ammo,
ambush posture, crew skills). Losing should feel instructive, not arbitrary:
the player made a positional mistake, misjudged the threat assessment, or
ceded initiative. The "Why?" button exists so the player can always
understand the mechanism of their defeat.

The AI should never feel like a puzzle with a memorised solution. At
Commander and Veteran difficulty, it reads patterns and adapts. But it
always telegraphs intent — the 0.5 s icon flash before execution means a
skilled player can see the plan taking shape and react. Readable opponents
are satisfying opponents.

---

## Detailed Design

### Core Rules

#### Three-Layer Architecture

The AI evaluates and acts in three nested layers each turn:

1. **Layer 1 — Personality** (permanent per operation): Sets the weight
   vector `[W_pos, W_att, W_sur, W_obj, W_push]` applied to all utility
   calculations. Personality is fixed at operation start and does not
   change during a battle, making each enemy tank consistently readable.

2. **Layer 2 — Utility Scoring** (per action, per turn): Every legal
   action available to the tank is evaluated with the formula
   `U = W_pos×Position + W_att×Attack + W_sur×Survival + W_obj×Objective + W_push×Push`.
   The action with the highest U is selected. At Recruit difficulty a
   20 % error rate causes the AI to occasionally pick the second-best
   action instead; at Commander 5 %; at Veteran 0 %.

3. **Layer 3 — Operational Goal** (2–3 turn state machine): The AI
   maintains a current goal state (ADVANCE, CONTEST, DEFEND, ELIMINATE,
   or REGROUP). This state biases action selection and filters the action
   set. State transitions carry 1-turn inertia (see Edge Cases).

#### Personality Definitions

| Personality | Priority | Readability / Counter | Push Behaviour | Weakness |
|-------------|----------|-----------------------|----------------|----------|
| **Aggressor** | Close distance; attack even from bad positions | Always advances — walks into ambushes | Actively seeks Ram setups | Ignores own armour; accepts poor positions |
| **Tactician** | Find best armour/damage trade-off; never side-on | Slow movement — pressure forces reactions | Rare; only if guaranteed favourable exchange | Slow to adapt to surprise manoeuvres; spends turns optimising angle |
| **Sniper** | Maximum range; target weakest; never within 2 hexes | Always retreats to rear — predictable corridor | Never | Dead zone: a Light with 3 MP closes the gap in 1 turn and still fires |
| **Defender** | Hold capture point or trench; never more than 2 hexes from objective | Stands still — most predictable; flanking works | Only to evict an enemy from the objective | Ignores all threats outside the zone |

#### Utility Score Component Tables

**Position Score** — evaluates the tank's resulting hex and facing after a
candidate action:

| Condition | Score Δ |
|-----------|---------|
| Stand front-on to nearest enemy | +3 |
| Stand in trench | +2 |
| Stand on hill | +2 |
| Stand in forest / bush | +1 |
| Side exposed to enemy | −2 |
| Rear exposed to enemy | −3 |
| Wall flush behind (pin risk) | −2 |
| Cliff behind (destruction risk) | −4 |

**Attack Score** — evaluates the quality of an attack action. "Penetration expected" is judged against Combat's canonical **rank-margin gate** (`design/gdd/combat-system.md` Formula 4.2a): the AI computes `rank_margin = gunRank + faceTierBonus − armorRank_effective` (faceTierBonus: front=−1, side=0, rear=+1, AP only; `armorRank_effective` = base ArmorRank − 1 if the struck face is Breached). A shot is "penetration expected" when `rank_margin ≥ 0`. Raw pen-vs-armor comparison is ricochet/glancing geometry only and is not the penetration decision.

> **CD-COMBAT-NO-CRIT (2026-06-17)**: The D6 crit roll is removed from combat. Combat is fully deterministic. The previous "Rear hit → D6 crit", "Target on fire (crit roll +2)", "Firing from high ground (Hill hex crit trigger)", and "Repeated-face crit" rows have been replaced with deterministic Overkill-Detonation valuation rows below. Rank-margin gate and faceTierBonus rows are unchanged.

| Condition | Score Δ |
|-----------|---------|
| Rear hit (penetration expected) | +5 |
| Side hit | +3 |
| Front hit (penetration expected per rank-margin gate, `rank_margin ≥ 0`) | +1 |
| Target at low HP (finisher opportunity) | +2 |
| **Overkill-Detonation opportunity**: target's rack is non-empty (observed or inferred) AND this shot is likely to OVERKILL (excess damage ≥ class threshold per `combat-system.md` §3.10) AND at least one enemy unit is within detonation splash radius (radius 1) of the target | +5 |
| **Own-rack liability**: this AI tank's own rack is non-empty AND this AI tank's current HP would be reduced to Overkill range by a likely incoming shot — the AI prioritises eliminating that threat or retreating to reduce incoming fire exposure | −3 (applied to Score_sur for actions that do not reduce the incoming threat) |
| **Overmatch bonus (overmatchMargin = 1)**: shot penetrates and `gunRank + faceTierBonus − base_armorRank = 1` → +1 expected damage | +1 |
| **Overmatch bonus (overmatchMargin ≥ 2)**: shot penetrates and margin ≥ 2 → +2 expected damage (hard cap) | +2 |
| **Breach exploitation**: struck face is already Breached (`armorRank_effective` = base−1) → rank_margin is 1 higher than un-Breached; shot that would ricochet un-Breached now penetrates | +3 |
| **Breach opening (this shot Breaches a new face)**: shot penetrates a face that is currently un-Breached → gates lower-GunRank allies into that face next turn (focus-fire value) | +2 |
| Ricochet risk (acute angle; `rank_margin < 0` after geometry) | −1 |

> **Attack Score valuation notes (AI-impl deferred):**
>
> *Breach exploitation (+3)*: The AI reads `armorRank_effective` from the visible target state. A Breached face converts a borderline ricochet into a guaranteed penetration, so the AI scores it above a plain side hit. The +3 is applied on top of the face-tier base score (rear/side/front row above), not instead of it.
>
> *Breach opening (+2)*: When this AI tank has a GunRank that allows it to penetrate an un-Breached face — and that face is currently un-Breached — firing at it scores +2 above the base face score because a successful penetration Breaches the face, allowing lower-GunRank allies to exploit it on future turns. This is a focus-fire value signal, not a damage bonus. The AI weights this more heavily when at least one lower-GunRank ally is active and within range of the target face (Veteran difficulty only: cross-tank synergy scoring — see Difficulty table).
>
> *Overkill-Detonation opportunity (+5)*: Ammo Detonation now fires **deterministically** when a penetrating shot OVERKILLs a target (excess damage ≥ class threshold, `combat-system.md` §3.10) whose rack is non-empty. The AI values this shot by: (1) estimating overkill likelihood from the overmatch margin vs the target's remaining HP, (2) checking whether the target's rack can be inferred as non-empty (Veteran only: rack-depletion tracking; Recruit/Commander treat rack as unknown and assume non-empty as the conservative estimate), and (3) confirming at least one enemy unit is within splash radius 1 of the target hex. All three conditions are required to apply the +5. This is the AI's highest single-shot premium: a detonation kills the target outright and splashes adjacent enemies. The AI should seek angular positions that maximise overkill margin on live-rack targets near enemy clusters.
>
> *Own-rack liability (−3 to Score_sur)*: When this AI tank's rack is non-empty AND its HP is low enough that an incoming shot could overkill it, the AI treats itself as a detonation risk. The −3 penalty is applied to Score_sur for candidate actions that do not reduce the incoming threat (i.e., do not create distance, cover, or destroy the threatening enemy). At REGROUP state this triggers a preference for rack-depleting shots (spend ammo to reduce own detonation risk) before retreating. Implemented in `Score_sur`, not `Score_att`; documented here for traceability. AI-impl is **deferred to Vertical Slice**.
>
> *Own-breach retreat weighting (Survival Score, not Attack Score)*: When one of the AI tank's own faces becomes Breached, the Survival Score for candidate actions that expose that face to enemy fire is penalised by −2 (stacks with the existing "rear/side exposed" rows). At REGROUP state, this triggers a re-evaluation of facing to angle the Breached face away from the nearest threat. This Survival-side effect is documented here for traceability; it is implemented in `Score_sur`, not `Score_att`. AI-impl of own-breach retreat angle logic is **deferred to Vertical Slice**.

**Push Score** — evaluates a push/ram action on a target hex:

| Condition | Score Δ |
|-----------|---------|
| Push target into cliff (destruction) | +5 |
| Push target into wall / rubble (2 dmg; possible detonation if overkill) | +4 |
| Push enemy across an allied overwatch line (triggers ally's held reaction) | +4 |
| Push enemy off a capture point | +3 |
| Chain push: 2+ enemies in line, +2 per additional enemy | +2 each |
| Basic push onto free hex | +1 |
| Push opens an ally's side to enemy fire | −2 |
| Push into smoke (destination unknown) | 0 (AI never executes) |

#### Personality Weight Tables

Weights are non-negative and sum to 1.0 per personality. They are applied
directly to the component scores in the utility formula.

| Weight Parameter | Aggressor | Tactician | Sniper | Defender |
|-----------------|-----------|-----------|--------|----------|
| W_pos (Position) | 0.1 | 0.4 | 0.3 | 0.2 |
| W_att (Attack) | 0.5 | 0.3 | 0.4 | 0.2 |
| W_sur (Survival) | 0.1 | 0.3 | 0.2 | 0.3 |
| W_obj (Objective) | 0.1 | 0.1 | 0.0 | 0.5 |
| W_push (Push) | 0.2 | 0.1 | 0.0 | 0.1 |
| **Sum** | **1.0** | **1.0** | **0.9\*** | **1.1\*** |

> \* Sniper W_obj = 0.0 and Defender W_obj = 0.5 cause sums of 0.9 and 1.1
> respectively — these match the source design exactly and represent
> intentional de-emphasis of objective and push objectives for those roles.
> Implementors should note that U values are relative rankings, not
> probabilities; normalisation is not required.

#### Difficulty Levels

| Parameter | Recruit | Commander | Veteran |
|-----------|---------|-----------|---------|
| Components scored | Position + Attack only | All 5 parameters | All 5 + cross-tank synergies |
| Planning horizon | 1 turn | 2 turns | 3 turns |
| Push usage | Disabled | If Push score > 3 | Actively hunts chain combos |
| Error rate | 20 % (picks suboptimal) | 5 % | 0 % |
| Personalities used | Aggressor + Defender | All 4 | All 4 + adapts to player style |
| Feel | Logical; no combos | Pressures positionally; surprises with Ram | Reads player patterns |

#### Campaign Difficulty Escalation

| Operation | Personalities Active | Difficulty Range | Design Intent |
|-----------|---------------------|-----------------|---------------|
| Op 1 — Breakthrough | Aggressor only | Recruit | Enemies walk straight in; teaches positioning and ambushes |
| Op 2 — City | Aggressor + Defender | Recruit → Commander (final battle) | Defender holds points; Aggressor flanks |
| Op 3 — Crossing | Tactician + Defender | Commander | Tactician seeks front-on angle — hard to flank cleanly |
| Op 4 — Encirclement | All four | Commander → Veteran | AI begins using Push actively |
| Op 5 — Final | All four, adaptive | Veteran | Full enemy upgrades; Veterans in crew |

#### Information Asymmetry

The AI operates under the same fog of war as the player. The table below
defines exactly what the AI can and cannot observe:

| Information | AI Can See? | Design Consequence |
|-------------|-------------|-------------------|
| Player tank position | Yes | AI can navigate toward or away |
| Player tank class | Yes | AI can infer approximate capability |
| Player tank HP | Yes | AI can prioritise low-HP targets |
| Player tank status (fire, suppressed, etc.) | Yes | AI uses status in Attack score |
| Loaded ammo type | No | AI cannot predict penetration outcome |
| Ambush posture (held-shot overwatch) | No | AI walks into Reaction Fire traps |
| Crew skills | No (until visibly triggered) | Player can deny information by not using skills |
| Upgrades | No (until visibly triggered) | Player can surprise AI with first use |

#### Readability Mechanisms

Three mechanisms ensure player comprehension without breaking immersion:

1. **Intent Animation**: Before an AI action executes, an icon flashes
   above the tank for 0.5 s: ⚔ attack, → move, ⚡ push, ⚠ ambush/hold.
   The player has a moment to register what is about to happen.

2. **"Why?" Button**: After the AI completes its turn, the player may
   inspect any enemy action and receive a plain-language explanation
   (e.g., "Heavy entered trench — defending central point"). This is
   generated from the winning Operational Goal state and the dominant
   scoring component.

3. **Battle Log**: The last 5 AI actions are displayed in the UI at all
   times. Patterns are visible; the player can adapt.

---

### States and Transitions

The AI maintains one active Operational Goal state per tank. State
transitions are evaluated at the start of each AI turn, after all
visibility checks resolve. A transition carries 1-turn inertia (see Edge
Cases — Commander Hesitation).

| State | Activation Condition | Priority | Behaviour |
|-------|---------------------|----------|-----------|
| **ADVANCE** | Default at battle start; uncaptured points exist on map | Lowest | Move toward nearest uncaptured objective hex |
| **CONTEST** | An **active (HP > 0)** enemy (player) tank currently occupies a capture point (per `turn-structure.md` HELD definition — Disabled/Destroyed tanks neither hold nor contest a point) | Above ADVANCE | Move toward and engage the contesting tank; prioritise eviction over destruction |
| **DEFEND** | This tank's faction holds 2 or more capture points with **active (HP > 0)** tanks (per `turn-structure.md` HELD definition) | Above ADVANCE | Hold current position; do not move more than 2 hexes from nearest held point |
| **ELIMINATE** | A friendly allied tank is burning or at HP ≤ 30 % | Above CONTEST | Target the specific enemy responsible; pursue until target is destroyed or state expires |
| **REGROUP** | This tank's own HP < 30 %, or 2+ allied tanks are destroyed | Highest | Retreat toward cover; maximise Survival score; do not attack unless forced |

**Transition rules:**

- States are ordered by priority (REGROUP > ELIMINATE > DEFEND > CONTEST > ADVANCE).
- Each turn, the AI evaluates all activation conditions in priority order.
  The highest-priority satisfied condition sets the active state.
- If the active state changes, the 1-turn inertia rule applies (see Edge Cases).
- ELIMINATE expires when the target tank is destroyed or leaves the map.
- DEFEND and CONTEST can be active simultaneously; DEFEND takes lower
  priority and the tank behaves as CONTEST.

---

### Interactions with Other Systems

| Interaction | Data In | Data Out | Owner |
|-------------|---------|----------|-------|
| Turn Structure | MP budget, Action Token state, legal action list for this turn | Selected action, facing, target hex | AI System consumes Turn Structure output |
| Combat System | Attack score inputs (hit location, HP, status effects, fire state) | Attack component score fed into U | AI System reads Combat state; Combat executes the chosen attack |
| Fog of War (Turn Structure) | Visible hex set, enemy positions, enemy class, enemy HP | Invisible data (ammo, whether the token is still unspent, crew skills) excluded from AI inputs | Turn Structure enforces visibility; AI only receives what is visible |
| Campaign Operations | Per-operation personality mix, difficulty tier, operation index | Active personality set, error rate, planning horizon | Campaign sets AI parameters at operation load; AI does not modify Campaign state |
| Tank Classes | Class identity of each enemy unit | Personality assignment guidance (Sniper suited to Light; Defender suited to Heavy) | Tank Classes defines class roles; AI System maps roles to personalities |
| Crew System | Crew skill triggers (visible to AI only after first use) | AI updates its mental model of player capability post-observation | Crew System fires signals; AI System listens and updates player-pattern tracker |

---

## Formulas

### Utility Score (U)

```
U = W_pos × Score_pos + W_att × Score_att + W_sur × Score_sur
      + W_obj × Score_obj + W_push × Score_push
```

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| U | float | unbounded (typically −15 to +20) | Total utility score for a candidate action; AI selects the action with the highest U |
| W_pos | float | 0.0–1.0 | Position weight; set by Personality table |
| W_att | float | 0.0–1.0 | Attack weight; set by Personality table |
| W_sur | float | 0.0–1.0 | Survival weight; set by Personality table |
| W_obj | float | 0.0–1.0 | Objective weight; set by Personality table |
| W_push | float | 0.0–1.0 | Push weight; set by Personality table |
| Score_pos | float | −4 to +7 | Positional quality of the destination hex and facing (sum of applicable Position Score table entries) |
| Score_att | float | −1 to +18 | Attack quality of the candidate attack action (sum of applicable Attack Score table entries); 0 if action is not an attack. "Penetration expected" is judged against Combat's canonical rank-margin gate (Formula 4.2a). Theoretical max ~+18: rear hit (+5) + low HP (+2) + overkill-detonation opportunity (+5) + overmatch ≥2 (+2) + breach exploitation (+3) + breach opening (+2) − 1 ricochet penalty if geometry is marginal; face-tier rows are mutually exclusive; overkill-detonation requires all three sub-conditions |
| Score_sur | float | −4 to +7 | Mirror of Score_pos evaluated from a defensive perspective; positive values indicate cover, negative indicate exposure. At Recruit difficulty this component is set to 0 |
| Score_obj | float | 0 to +5 | Proximity and control benefit relative to the active Operational Goal hex; 0 if no objective is relevant to this action |
| Score_push | float | −2 to +5 | Push quality (sum of applicable Push Score table entries); 0 if action is not a push; set to 0 at Recruit difficulty |

**Output range**: Unbounded in theory; in practice the realistic range is
approximately −15 (worst reachable position, self-exposing move, no
tactical value) to ~+25 (rear overkill-detonation shot on a low-HP live-rack
target near an enemy cluster with overmatch, Breached face, from an Aggressor).
U values are used only for relative ranking within a single AI turn; they are
not persisted or compared across turns.

**Worked example — Aggressor attacks a low-HP tank from the side:**

- Personality: Aggressor → W_pos=0.1, W_att=0.5, W_sur=0.1, W_obj=0.1, W_push=0.2
- Candidate action: advance 2 hexes, fire at an enemy Heavy at low HP from the side
- Score_pos: stands in forest (+1), side exposed to a second enemy (−2) → −1
- Score_att: side hit (+3) + low-HP finisher (+2) → +5
- Score_sur: side exposed (−2), no cover → −2
- Score_obj: not near any objective → 0
- Score_push: not a push → 0

```
U = 0.1×(−1) + 0.5×(5) + 0.1×(−2) + 0.1×(0) + 0.2×(0)
  = −0.1 + 2.5 − 0.2 + 0 + 0
  = 2.2
```

This score would be compared against all other legal actions that turn.
A purely defensive move to a trench might score 0.8; the Aggressor
chooses 2.2 and accepts the exposed flank.

---

### Survival Score (Score_sur)

The Survival component reuses the Position Score table evaluated from a
threat-minimisation perspective (i.e., how safe is this hex, ignoring
offensive value):

```
Score_sur = Σ (applicable Position Score entries for the destination hex,
               evaluated as defensive quality)
```

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| Score_sur | float | −4 to +7 | Sum of position-table entries that apply to the destination hex from a survivability standpoint; uses the same table as Score_pos but is assessed independently |

**Worked example**: Moving into a trench (+2) on a hill (+2) with no
exposed flanks → Score_sur = +4.

---

### Veteran Anti-Pattern Adaptation

At Veteran difficulty the AI tracks up to 3 player behaviour patterns per
battle and modifies weights accordingly:

| Detected Pattern | Trigger Threshold | AI Response |
|-----------------|-------------------|-------------|
| Attacks predominantly from left flank | counter > 2 | Place a Defender unit to cover the left flank |
| Frequent Reaction Fire usage | counter > 2 | Reduce W_push by 0.1; avoid hexes identified as Reaction zones |
| Chain push attempts (player lines up tanks) | counter > 2 | Avoid positioning friendly tanks in a straight line |

**Note**: Pattern counters reset at operation start. The AI does not carry
learning across operations — each operation begins without prior knowledge
of the player's style.

---

## Edge Cases

| Scenario | Expected Behaviour | Rationale |
|----------|-------------------|-----------|
| **1-turn inertia ("Commander Hesitation")** — AI switches Operational Goal state mid-turn | The switching tank loses **1 MP** this turn (floor 0) — a "hesitation" cost paid in ground, never in firepower: the tank keeps its Action Token and still shoots, so hesitation makes the AI slower to commit, not harmless. It is **self-inflicted and therefore does not participate in the −1 MP debuff cap** that Suppression and Track Damaged share (`combat-system.md` §3.2): a suppressed AI tank that also hesitates can reach 0 MP from two separate sources. The new state is active for the remainder of the turn and all subsequent turns. | Prevents the AI from instantly reacting to information revealed mid-turn (e.g., a crew skill firing). Makes AI intent legible: if the player sees a Tactician pivoting, they know it cost something. |
| **AI push into smoke** | AI never executes a push whose destination hex is obscured by smoke. The Push Score entry for smoke is 0 and the action is excluded from the candidate set entirely. | The AI does not know what is in the smoke (a cliff, an ally, empty air). Honest information asymmetry — the player can use smoke to neutralise push threats. |
| **Reaction Fire ambush** — AI moves into a hex covered by a player ambush axis | AI executes the move normally; Reaction Fire resolves per Turn Structure rules (interrupt at the crossing). The AI did not know the player was holding a shot in ambush posture. | AI cannot see ambush posture / held-shot status. This is an intentional information-asymmetry exploit for the player. The AI "learns" nothing from triggering Reaction Fire within the same battle. |
| **Loaded ammo unknown** — AI attacks a tank where penetration is uncertain | AI uses the base Attack Score table without ammo-type adjustment. If the attack ricochets due to ammo type, this is an unexpected outcome for the AI (and instructive for the player). | Honest play. The AI is not omniscient about loadout. Ammo choice becomes a deception layer. |
| **Detonation trigger unknown — rack state hidden** — AI considers whether a shot will trigger an Ammo Detonation | Ammo Detonation fires **deterministically** when a penetrating shot OVERKILLs a target whose rack is non-empty (combat-system.md §3.10). A target's rack count is hidden ammo (fog-of-war). The AI may treat a target as "detonation-safe" (rack empty) **ONLY** via OBSERVED rack depletion — e.g. a Veteran-tier AI tracking that the target has fired all visible shots this battle. Recruit and Commander tiers do NOT infer rack state; they treat the rack as non-empty (conservative) and apply the Overkill-Detonation Attack Score bonus when the other two sub-conditions are met. The AI never reads the hidden ammo counter directly. Conversely, when evaluating its own-rack liability, Recruit and Commander assume their own rack is non-empty (because they know their own state). | Rack contents are hidden under fog-of-war for enemy observation. The only legitimate path to a detonation-safety read on an enemy is observation; only Veteran tier pays this attention cost. The AI always knows its own rack state honestly. Preserves information asymmetry — the player can spend down their own rack to go detonation-safe and the AI correctly stops scoring the Overkill-Detonation bonus on that target once the rack is observed empty. |
| **Crew skill triggers for the first time** | AI adds the observed capability to its player-pattern tracker (Veteran only). At Recruit/Commander, AI takes no action; the skill resolves normally. | Crew skills are invisible until used. On first use, the AI now knows they exist. At Veteran, it adapts; at lower difficulties, it does not. |
| **ELIMINATE target destroyed by player before AI acts** | ELIMINATE state expires immediately at start of AI turn when target is confirmed destroyed. AI re-evaluates all activation conditions and transitions to next highest-priority satisfied state. | Prevents AI from pursuing a ghost target. State machine re-evaluation is cheap and runs every turn start anyway. |
| **All capture points held by AI faction** | DEFEND activates; ADVANCE and CONTEST cannot activate (no uncaptured points exist; no enemy is contesting). AI holds formation within 2 hexes of nearest held point. | Defender tanks become a static wall. Intended — the player must break the formation to contest. |
| **W_sur = 0.0 at Recruit (Survival excluded)** | Score_sur is computed but multiplied by 0.0; it has no effect on U. AI ignores survivability. | Recruit AI makes positional mistakes — a teaching tool for new players learning why armour facing matters. |
| **Push score threshold not met at Commander** | At Commander, Push is only used if Score_push > 3. If the best push scores ≤ 3, the push action is excluded from consideration even if it is the highest overall U. | Prevents weak/marginal pushes from being selected. The threshold is a tuning knob (see Tuning Knobs). |
| **Tie in U scores** | When two actions share the same U value, the AI selects the action with the higher Score_att component. If still tied, the action is selected by index order (deterministic). | Ties must resolve deterministically for the game's determinism pillar. Index-order tiebreak is implementation-predictable. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| `design/gdd/turn-structure.md` | AI System depends on Turn Structure | Provides the legal action list, MP budget, Action Token state, fog-of-war visibility set, and turn execution pipeline that the AI consumes each turn |
| `design/gdd/combat-system.md` | AI System depends on Combat System | Attack Score inputs (hit location probabilities, status effects, HP values) are Combat System outputs; the AI reads these to evaluate Score_att |
| `design/gdd/campaign-operations.md` | Campaign depends on AI System | Campaign sets per-operation personality mix, difficulty tier, and escalation schedule; AI System reads these at operation load |
| `design/gdd/tank-classes.md` | AI System depends on Tank Classes | Class definitions inform personality assignment; AI System maps class roles to appropriate personalities |
| `design/gdd/crew-system.md` | AI System depends on Crew System | Crew skill trigger signals inform the Veteran pattern tracker; AI System listens for first-use events |
| Turn Structure (fog of war) | AI System depends on Turn Structure | Visibility enforcement — AI only receives data that the fog-of-war rules permit; this is the enforcement boundary for information asymmetry |

---

## Tuning Knobs

| Parameter | Current Value | Safe Range | Effect of Increase | Effect of Decrease |
|-----------|--------------|------------|-------------------|-------------------|
| W_pos (per personality) | See weight table | 0.0–0.8 | AI prioritises safe hexes and cover more heavily | AI ignores position; accepts exposed flanks freely |
| W_att (per personality) | See weight table | 0.0–0.8 | AI focuses fire aggressively; may sacrifice position for shots | AI avoids engaging; becomes passive |
| W_sur (per personality) | See weight table | 0.0–0.8 | AI retreats and hides excessively | AI ignores self-preservation; kamikaze behaviour |
| W_obj (per personality) | See weight table | 0.0–0.8 | AI fixates on objectives; ignores threats | AI ignores capture points entirely |
| W_push (per personality) | See weight table | 0.0–0.5 | AI pushes every turn, including marginal setups | AI never initiates pushes |
| Error rate — Recruit | 20 % | 10–35 % | AI behaves more randomly; less threatening | AI at Recruit becomes nearly as sharp as Commander |
| Error rate — Commander | 5 % | 2–15 % | Occasional surprises; keeps mid-difficulty from feeling solved | Commander behaves as Veteran |
| Error rate — Veteran | 0 % | 0 % only | N/A — Veteran is the ceiling; introducing error undermines the difficulty promise | N/A |
| Commander Push threshold | Score_push > 3 | 1–5 | AI pushes less often (must find a very good setup) | AI pushes on nearly any positive push score |
| Planning horizon — Recruit | 1 turn | 1 turn only | N/A — 1 is the minimum; increasing breaks Recruit identity | N/A |
| Planning horizon — Commander | 2 turns | 2–3 turns | AI plans further ahead; harder to predict | AI plans only 1 turn ahead; similar to Recruit |
| Planning horizon — Veteran | 3 turns | 2–4 turns | AI anticipates 4-turn sequences; very hard to outmanoeuvre | AI reads player less effectively |
| Inertia cost | 1 MP | 0–2 MP | State switching is more costly; AI commits longer. At 2 MP a switching Medium is immobilised and a Heavy doubly so — the tell becomes very loud | AI can switch states freely with no cost; removes hesitation tell |
| Veteran pattern trigger threshold | counter > 2 | 1–4 | AI adapts to player habits faster | AI adapts more slowly; Veteran feels less intelligent |
| Intent icon duration | 0.5 s | 0.2–1.0 s | More time to read intent; easier at the cost of pacing | Less readable; harder for new players |
| Battle log length | 5 actions | 3–8 | More history visible; easier pattern recognition | Less visible history; player must remember more |
| REGROUP HP threshold | 30 % | 20–40 % | AI retreats earlier; more survivable but less aggressive | AI fights to near-death before retreating |
| ELIMINATE HP threshold (ally trigger) | 30 % | 20–50 % | AI prioritises allies more aggressively | AI rarely enters ELIMINATE state |
| Overmatch Attack Score bonus (margin 1) | +1 | 0–2 | AI values modest overmatch more; will angle for side shots to gain margin | AI treats margin-1 and margin-0 shots identically |
| Overmatch Attack Score bonus (margin ≥ 2) | +2 | 1–3 | AI aggressively seeks high-margin positions (rear/side on Light) | AI ignores overmatch; does not seek damage-amplifying angles |
| Overkill-Detonation Attack Score bonus | +5 | 3–7 | AI aggressively seeks overkill shots on live-rack targets near enemy clusters; dominant driver on dense maps | AI never specifically seeks detonation opportunities; treats all overkill shots the same |
| Own-rack liability Survival penalty | −3 | −1 to −5 | AI retreats/angles more aggressively when it is a detonation risk to itself | AI ignores own-rack status; kamikaze tendency in low-HP Aggressor builds |
| Breach exploitation Attack Score bonus | +3 | 2–4 | AI prioritises Breached faces very highly; may sacrifice position | AI treats Breached and un-Breached faces identically |
| Breach opening Attack Score bonus | +2 | 1–3 | AI values opening Breached faces for allies more; acts as enabler | AI ignores focus-fire gate-opening value; attacks for own damage only |
| Own-Breached-face Survival penalty | −2 | −1 to −4 | AI avoids exposing Breached faces more strongly; retreats sooner | AI ignores Breached face exposure; does not angle away |

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| Intent icon flash (pre-action) | Icon (⚔ / → / ⚡ / ⚠) above tank, 0.5 s, fades out | Subtle UI chime | Must-have |
| "Why?" button activated | Tooltip/panel with plain-language explanation | None required | Must-have |
| Battle log update | Log panel animates in new entry; oldest scrolls out | None required | Should-have |
| Commander Hesitation (state switch) | Brief pause in tank animation; small "!" indicator | Optional: short hesitation sound | Should-have |
| Veteran adaptation triggered | No visual (intentional — AI should not telegraph adaptation) | None | N/A |

---

## Game Feel

### Feel Reference

The AI should feel like a competent tabletop wargame opponent — one who
is playing the same game you are, reads the board honestly, and whose
mistakes are legible as mistakes. Reference: the opponent AI in
"Into the Breach" — decisions are transparent enough that the player can
predict and pre-empt them, which makes outsmarting the AI feel earned.
Anti-reference: RTS rubber-banding AI that adjusts stats secretly — any
loss to that AI feels unfair because the opponent was not playing the
same game.

### Input Responsiveness

Not applicable — this system produces AI decisions, not player input
responses. The intent icon display latency (0.5 s) is the relevant
timing target; see Visual/Audio Requirements.

### Animation Feel Targets

Intent icon flash is the only AI-system animation. Target: appears
within 1 frame of the AI action being selected; displays for 0.5 s;
fades over 2 frames. This is a presentation detail owned by the UI
system but specified here as a readability requirement.

### Weight and Responsiveness Profile

The AI should feel deliberate and consistent. Each personality has a
predictable decision texture: the Aggressor always presses forward, the
Sniper always backs away. This consistency is the readability contract.
Players who have learned a personality should be able to predict its
behaviour 80 % of the time at Commander difficulty.

### Feel Acceptance Criteria

- [ ] Playtesters can correctly identify the personality of an enemy tank
      after observing 3 turns of behaviour, without being told
- [ ] After a defeat, playtesters can articulate what mistake they made
      (positional, threat-assessment, or initiative) without needing the
      "Why?" button
- [ ] The "Why?" button explanation is understood by playtesters on first
      read without additional context
- [ ] No playtester describes the AI as "cheating", "random", or "unfair"
      in exit survey

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Intent icon | Above acting tank | Once per AI action, 0.5 s pre-execution | Always during AI turn |
| "Why?" explanation | Tooltip panel, bottom of screen | On demand | After AI turn completes; expires at start of next AI turn |
| Battle log (last 5 AI actions) | Persistent side panel | After each AI action completes | Always visible during battle |
| Active Operational Goal (debug) | Debug overlay only | Real-time | Debug/QA builds only; not shipped |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| AI uses the same turn flow and two-currency economy | `design/gdd/turn-structure.md` | MP budget, Action Token economy, action legality, fog-of-war visibility rules | Rule dependency |
| Attack Score inputs derived from Combat state | `design/gdd/combat-system.md` | Hit location rules, status effects (fire, suppression), HP values | Data dependency |
| "Penetration expected" judged via canonical rank-margin gate | `design/gdd/combat-system.md` | Formula 4.2a: `rank_margin = gunRank + faceTierBonus − armorRank_effective ≥ 0`; faceTierBonus front=−1/side=0/rear=+1 (AP only) | Rule dependency |
| Overmatch damage band feeds Attack Score bonus rows | `design/gdd/combat-system.md` | Formula 4.2b: `overmatchMargin = gunRank + faceTierBonus − base_armorRank`; OvermatchBonus 0/+1/+2 | Rule dependency |
| Breached face state (`armorRank_effective`) read for penetration and breach-opening scoring | `design/gdd/combat-system.md` | §3.9 Breached Armor: per-face −1 effective ArmorRank, gate-only, no-stack, persists to campaign save | State dependency |
| Overkill-Detonation precondition (rack non-empty, overkill excess ≥ class threshold) read for Attack Score detonation bonus row | `design/gdd/combat-system.md` | §3.10 Ammo Detonation: deterministic on penetrating overkill of live-rack target; empty-rack overkill = ordinary Destroyed | Rule dependency |
| Fog of war enforced identically for AI and player | `design/gdd/turn-structure.md` | Fog-of-war symmetry rule | Rule dependency |
| Inertia cost deducts MP | `design/gdd/turn-structure.md` | MP deduction mechanism (floor 0) | Rule dependency |
| Per-operation personality mix and escalation | `design/gdd/campaign-operations.md` | Operation personality assignments, difficulty tiers | Data dependency |
| Personality-to-class role mapping | `design/gdd/tank-classes.md` | Class role definitions (Light, Heavy, Medium) | Rule dependency |
| Crew skill first-use triggers Veteran tracker | `design/gdd/crew-system.md` | Crew skill activation signal | State trigger |
| Reaction Fire triggered when AI moves into ambush hex | `design/gdd/turn-structure.md` | Reaction Fire / held-token mechanic (rule 13a) | State trigger |

---

## Acceptance Criteria

- [ ] Every AI action during a turn can be traced to a winning U score; the
      debug overlay displays the top-3 scored actions and their component
      breakdowns
- [ ] Every defeat is explainable: the "Why?" button produces a non-empty,
      grammatically correct explanation for 100 % of AI actions
- [ ] Personality behaviour matches the weight table: in a 10-turn
      simulation, Aggressor moves toward enemies in ≥ 80 % of turns;
      Sniper maintains range ≥ 2 hexes in ≥ 90 % of turns
- [ ] **Penetration gate (rank-margin)**: AI uses `rank_margin = gunRank + faceTierBonus − armorRank_effective` as the penetration predicate; unit tests confirm a Light (GunRank 1) AI scores "ricochet risk" against an un-Breached Heavy front (`1+(−1)−3 = −3`) and "penetration expected" against a Breached Heavy rear (`1+1−(3−1) = 0`)
- [ ] **Overmatch scoring**: Attack Score for a shot with overmatchMargin 0 equals the face-tier base rows only; margin 1 adds +1; margin ≥ 2 adds +2 (verified in unit tests with boundary inputs)
- [ ] **Breach exploitation**: AI assigns +3 to a shot targeting an already-Breached face (in addition to face-tier base score); verified by constructing a scenario where breach-exploitation score exceeds a non-Breached side-hit score
- [ ] **Breach opening**: AI assigns +2 bonus when its shot would Breach a currently un-Breached face; this bonus is present for all difficulty levels
- [ ] **Overkill-Detonation scoring**: AI assigns +5 Attack Score bonus only when all three sub-conditions are simultaneously true: (a) target rack is non-empty (inferred or assumed), (b) overkill is likely given overmatch margin vs target HP, (c) at least one enemy unit is within splash radius 1 of the target hex; bonus is not applied when any sub-condition fails (verified by constructing scenarios where exactly one sub-condition is absent)
- [ ] **Own-breach Survival penalty**: Score_sur for a move that exposes the AI tank's Breached face to an enemy threat is −2 lower than the equivalent move exposing an un-Breached face (integration test: Breached rear exposed → Score_sur penalty stacks correctly)
- [ ] AI never pushes into a smoke-obscured hex under any difficulty setting
- [ ] 1-turn inertia cost deducts exactly 1 MP (floor 0) from the switching tank,
      never touches its Action Token, and is recorded in the battle log
- [ ] The AI plans against both currencies independently: it never treats MP as
      able to buy a shot, never treats an unspent token as able to buy movement,
      and correctly values a 0-MP tank as still lethal
- [ ] At Recruit difficulty, Score_sur and Score_push contribute 0 to U
      (weight multiplication verified in unit tests)
- [ ] At Veteran difficulty, error rate is 0 %: AI always selects the
      action with the highest U (verified with deterministic seed tests)
- [ ] Veteran pattern tracker fires adaptation at counter > 2, not before
- [ ] AI observes identical fog-of-war rules as the player: unit tests
      confirm AI cannot read ammo type, ambush posture, crew skills
      (pre-reveal), or upgrades (pre-reveal)
- [ ] All 5 Operational Goal states activate and transition correctly in
      integration tests covering each activation condition
- [ ] ELIMINATE state expires within the same turn the target is confirmed
      destroyed
- [ ] Performance: full AI turn evaluation (all tanks, all candidate
      actions) completes within 100 ms on target hardware at Veteran
      difficulty with 8 AI units
- [ ] No hardcoded weight values in implementation — all weights load from
      external data config
- [ ] Intent icon displays within 1 frame of AI action selection and
      persists for 0.5 s (±1 frame)
- [ ] Battle log displays the last 5 AI actions and updates correctly after
      each action

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|-----------|
| Should Score_sur share the exact same table as Score_pos or have its own modified table? | systems-designer / game-designer | Before Vertical Slice | Source material implies the same table; confirm no defensive-specific modifiers are needed |
| Does the "Why?" button need localisation support at Vertical Slice, or is English-only acceptable? | producer / game-designer | Before Vertical Slice | Affects UI implementation scope |
| Should Veteran adaptation persist across save/load within an operation? | game-designer | Before Alpha | Affects save-state serialisation scope |
| Is the 100 ms performance budget achievable with 8 units at 3-turn planning horizon? | technical-director | Before Vertical Slice implementation | May require pruning the candidate action set |
| Можно ли авто-тюнить веса/таблицы очков/пороги `GameConfig.Ai` офлайн через генетический алгоритм (headless self-play + фитнес), вместо ручной балансировки? | technical-director / tools-programmer / game-designer | Before Production balance pass (post-VS) | GA — **только офлайн-инструмент дизайн-тайма**: эволюционирует значения `game-config.json` против фитнеса (win-rate против baseline-ботов + разделимость тиров сложности + читаемость). **Не** метод принятия решений в рантайме — рантайм-AI остаётся детерминированным beam-search из ADR-0008 (GA-ход недетерминистичен и необъясним → ломает столп Readability + кнопку «Почему?»). Предусловие: headless batch-sim harness + набор baseline-оппонентов. Выход — данные (ADR-0005), Core-код не трогается. Заготовка: `production/epics/ai-tooling/story-draft-ga-config-tuning.md`. |
